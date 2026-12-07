using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Options;
using Trivia.Game;

namespace Trivia;

/// <summary>Owns all rooms: creates them, serializes access, drives their timers and pushes state to clients.</summary>
/// <summary>The games in English (content/en), empty when there are none.</summary>
public record EnglishContent(IReadOnlyList<Round> Rounds);

public class GameService(IHubContext<GameHub> hub, IReadOnlyList<Round> rounds, EnglishContent english, IOptions<ScoringConfig> scoring, IConfiguration config, ILogger<GameService> logger)
{
    // Consonants only: no accidental words, no I/O/0/1 confusion.
    const string CodeLetters = "BCDFGHJKLMNPRSTVZ";

    // ponytail: rooms are never removed; fine for a party, add idle cleanup before running this as a long-lived public service.
    readonly ConcurrentDictionary<string, (Room Room, Timer Timer)> rooms = new();

    public static readonly string[] Reactions = ["😂", "👏", "😱", "🔥", "💩", "❤️"];

    public bool DevMode { get; } = config.GetValue<bool>("DevMode");

    // The hall of fame: one line per finished party, kept in a small JSON file so it survives a restart.
    readonly string hallPath = config.GetValue("HallPath", "../data/hall.json")!;
    readonly Lock hallLock = new();
    List<HallEntry>? hall;

    public record HallEntry(DateTime Date, string Winner, List<string> Players);

    List<HallEntry> LoadHall()
    {
        try { return File.Exists(hallPath) ? JsonSerializer.Deserialize<List<HallEntry>>(File.ReadAllText(hallPath)) ?? [] : []; }
        catch (Exception e) when (e is IOException or JsonException) { logger.LogWarning(e, "Hall of fame could not be read"); return []; }
    }

    /// <summary>Who won last time, and who has won most often.</summary>
    object HallView()
    {
        lock (hallLock)
        {
            hall ??= LoadHall();
            return new
            {
                Last = hall.LastOrDefault() is { } last ? new { last.Date, last.Winner } : null,
                Wins = hall.GroupBy(e => e.Winner).Select(g => new { Name = g.Key, Wins = g.Count() }).OrderByDescending(w => w.Wins).Take(5).ToList(),
                Parties = hall.Count,
            };
        }
    }

    void Record(PartyResult result)
    {
        if (result.Standings.Count < 2) return; // a party of one is not an evening
        lock (hallLock)
        {
            hall ??= LoadHall();
            hall.Add(new HallEntry(DateTime.Now, result.Standings[0].Name, [.. result.Standings.Select(s => s.Name)]));
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(hallPath))!);
                File.WriteAllText(hallPath, JsonSerializer.Serialize(hall, new JsonSerializerOptions { WriteIndented = true }));
            }
            catch (IOException e) { logger.LogWarning(e, "Hall of fame could not be saved"); }
        }
    }

    // Questions already asked, shared by every room and kept in a small file, so a new evening (or a restarted server)
    // does not start with the same questions again.
    // ponytail: one set for all rooms, guarded only by each room's own lock; fine for one party at a time.
    readonly string usedPath = config.GetValue("UsedPath", "../data/used.json")!;
    HashSet<string>? used;
    int usedSaved;

    HashSet<string> Used()
    {
        if (used != null) return used;
        try { used = File.Exists(usedPath) ? JsonSerializer.Deserialize<HashSet<string>>(File.ReadAllText(usedPath)) ?? [] : []; }
        catch (Exception e) when (e is IOException or JsonException) { logger.LogWarning(e, "Asked questions could not be read"); used = []; }
        usedSaved = used.Count;
        return used;
    }

    void SaveUsed()
    {
        if (used == null || used.Count == usedSaved) return;
        usedSaved = used.Count;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(usedPath))!);
            File.WriteAllText(usedPath, JsonSerializer.Serialize(used));
        }
        catch (IOException e) { logger.LogWarning(e, "Asked questions could not be saved"); }
    }

    public void React(Room room, string emoji, string name, string color)
    {
        lock (room)
        {
            if (room.HostConnections.Count > 0)
                _ = hub.Clients.Clients(room.HostConnections.ToList()).SendAsync("reaction", new { emoji, name, color });
        }
    }
    readonly string[] recommended = config.GetSection("RecommendedPlaylist").Get<string[]>() ?? [];
    readonly int gamesPerCategory = config.GetValue("GamesPerCategory", 2);

    public Room Create()
    {
        while (true)
        {
            var code = string.Concat(Enumerable.Range(0, 4).Select(_ => CodeLetters[Random.Shared.Next(CodeLetters.Length)]));
            var room = new Room(code, rounds, scoring.Value, recommended, gamesPerCategory: gamesPerCategory, used: Used(), english: english.Rounds) { Hall = HallView() };
            var timer = new Timer(_ =>
            {
                // An exception escaping a timer callback would take the whole server (and every room) down.
                try { Act(room, (r, now) => r.Tick(now)); }
                catch (Exception e) { logger.LogError(e, "Tick failed in room {Code}", room.Code); }
            });
            if (rooms.TryAdd(code, (room, timer))) return room;
            timer.Dispose();
        }
    }

    public Room? Find(string? code) =>
        code != null && rooms.TryGetValue(code.Trim().ToUpperInvariant(), out var entry) ? entry.Room : null;

    /// <summary>Runs an action on the room under its lock, then broadcasts the new state and re-arms the timer.</summary>
    public T Act<T>(Room room, Func<Room, DateTimeOffset, T> action)
    {
        lock (room)
        {
            var now = DateTimeOffset.UtcNow;
            var result = action(room, now);
            SaveUsed();
            if (room.Finished is { } finished)
            {
                room.Finished = null;
                Record(finished);
                room.Hall = HallView();
            }

            if (room.HostConnections.Count > 0)
                _ = hub.Clients.Clients(room.HostConnections.ToList()).SendAsync("state", room.Snapshot(now));
            foreach (var player in room.Players)
                if (player.ConnectionId != null)
                    _ = hub.Clients.Client(player.ConnectionId).SendAsync("state", room.Snapshot(now, player));
            foreach (var spectator in room.Audience)
                if (spectator.ConnectionId != null)
                    _ = hub.Clients.Client(spectator.ConnectionId).SendAsync("state", room.AudienceSnapshot(now, spectator));

            var due = room.NextWake is { } wake
                ? TimeSpan.FromMilliseconds(Math.Max(0, (wake - now).TotalMilliseconds) + 5)
                : Timeout.InfiniteTimeSpan;
            rooms[room.Code].Timer.Change(due, Timeout.InfiniteTimeSpan);
            return result;
        }
    }

    /// <summary>Live drawing: stored by the room and passed straight to the TV, without a full state broadcast.</summary>
    public void Stroke(Room room, Player player, JsonElement stroke)
    {
        lock (room)
        {
            if (room.Stroke(player, stroke) && room.HostConnections.Count > 0)
                _ = hub.Clients.Clients(room.HostConnections.ToList()).SendAsync("stroke", stroke);
        }
    }

    /// <summary>This machine's address on the local network, for the QR code when the host screen runs on localhost.</summary>
    public static string? LanAddress()
    {
        try
        {
            // Connecting a UDP socket sends nothing; it just makes the OS pick the outgoing interface.
            using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            socket.Connect("8.8.8.8", 65530);
            return (socket.LocalEndPoint as IPEndPoint)?.Address.ToString();
        }
        catch (SocketException)
        {
            return Dns.GetHostAddresses(Dns.GetHostName())
                .FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a))?.ToString();
        }
    }
}
