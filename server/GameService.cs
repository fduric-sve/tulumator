using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Options;
using Trivia.Content;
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

    // The settings (everything in GameConfig but the playlist) are kept in a small file, so the Wi-Fi name and the
    // host's preferences are there again after a restart and in every new room.
    readonly string settingsPath = config.GetValue("SettingsPath", "../data/settings.json")!;
    readonly Lock settingsLock = new();
    GameConfig? settings;
    bool settingsRead;

    GameConfig? Settings()
    {
        lock (settingsLock)
        {
            if (settingsRead) return settings;
            settingsRead = true;
            try { settings = File.Exists(settingsPath) ? JsonSerializer.Deserialize<GameConfig>(File.ReadAllText(settingsPath)) : null; }
            catch (Exception e) when (e is IOException or JsonException) { logger.LogWarning(e, "Settings could not be read"); }
            return settings;
        }
    }

    /// <summary>The host changes the settings: the room takes them, and so will every room made after it.</summary>
    public bool Configure(Room room, GameConfig wanted)
    {
        if (!Act(room, (r, _) => r.Configure(wanted))) return false;
        lock (settingsLock)
        {
            lock (room) settings = room.Config with { Playlist = null };
            settingsRead = true;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(settingsPath))!);
                File.WriteAllText(settingsPath, JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true }));
            }
            catch (IOException e) { logger.LogWarning(e, "Settings could not be saved"); }
        }
        return true;
    }

    // Rooms are checkpointed at game boundaries, so a restarted server (a crash, a laptop that rebooted) brings the
    // room back in the menu with everybody's points, and phones rejoin with the tokens they already hold.
    readonly string roomsPath = config.GetValue("RoomsPath", "../data/rooms.json")!;
    readonly Lock roomsLock = new();
    readonly Dictionary<string, RoomCheckpoint> checkpoints = [];
    static readonly TimeSpan CheckpointsLast = TimeSpan.FromHours(12);

    /// <summary>Brings back the rooms checkpointed in the last twelve hours. Called once, at startup.</summary>
    public void RestoreRooms()
    {
        List<RoomCheckpoint> saved;
        try { saved = File.Exists(roomsPath) ? JsonSerializer.Deserialize<List<RoomCheckpoint>>(File.ReadAllText(roomsPath)) ?? [] : []; }
        catch (Exception e) when (e is IOException or JsonException) { logger.LogWarning(e, "Rooms could not be read"); return; }
        foreach (var checkpoint in saved.Where(c => c?.Code != null && c.Players != null && c.Config != null && DateTime.UtcNow - c.Saved < CheckpointsLast))
        {
            var room = NewRoom(checkpoint.Code);
            if (!Add(room)) continue;
            lock (room) room.Restore(checkpoint);
            lock (roomsLock) checkpoints[room.Code] = checkpoint;
            logger.LogInformation("Room {Code} restored with {Players} players", room.Code, checkpoint.Players.Count);
        }
    }

    /// <summary>Writes the room's checkpoint when it differs from the one on disk. Called under the room's lock.</summary>
    void Checkpoint(Room room)
    {
        var checkpoint = room.Export();
        if (checkpoint.Players.Count == 0) return; // nothing to lose yet
        lock (roomsLock)
        {
            if (checkpoints.TryGetValue(room.Code, out var last) && JsonSerializer.Serialize(last with { Saved = default }) == JsonSerializer.Serialize(checkpoint)) return;
            checkpoints[room.Code] = checkpoint with { Saved = DateTime.UtcNow };
            foreach (var old in checkpoints.Where(c => DateTime.UtcNow - c.Value.Saved >= CheckpointsLast).Select(c => c.Key).ToList()) checkpoints.Remove(old);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(roomsPath))!);
                File.WriteAllText(roomsPath, JsonSerializer.Serialize(checkpoints.Values));
            }
            catch (IOException e) { logger.LogWarning(e, "Rooms could not be saved"); }
        }
    }

    Room NewRoom(string code)
    {
        var room = new Room(code, hr, scoring.Value, used: Used(), english: en) { Hall = HallView() };
        if (Settings() is { } saved) room.Configure(saved with { Playlist = room.Config.Playlist });
        return room;
    }

    bool Add(Room room)
    {
        var timer = new Timer(_ =>
        {
            // An exception escaping a timer callback would take the whole server (and every room) down.
            try { Act(room, (r, now) => r.Tick(now)); }
            catch (Exception e) { logger.LogError(e, "Tick failed in room {Code}", room.Code); }
        });
        if (rooms.TryAdd(room.Code, (room, timer))) return true;
        timer.Dispose();
        return false;
    }

    public Room Create()
    {
        while (true)
        {
            var room = NewRoom(string.Concat(Enumerable.Range(0, 4).Select(_ => CodeLetters[Random.Shared.Next(CodeLetters.Length)])));
            if (Add(room)) return room;
        }
    }

    // ---- the host's own questions ----
    // Kept in one small file per language and game (data/own/hr/<game>.json) and added to that game's questions.
    // The libraries are arrays that every room reads: a change swaps one element for a new Round with a new question
    // list, which is atomic, so a room picking questions at that moment sees either the old game or the new one, whole.
    readonly Round[] hr = [.. rounds];
    readonly Round[] en = [.. english.Rounds];
    readonly string ownPath = config.GetValue("OwnPath", "../data/own")!;
    readonly Lock ownLock = new();
    const int MostOwnQuestions = 200;
    static readonly JsonSerializerOptions OwnJson = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault,
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>A question as the host's form sends it; which fields count depends on the game's form.</summary>
    public record OwnQuestion(string? Id, string? Prompt, string? Answer, List<string>? Options, List<string>? Accepted, string? Unit);

    Round[] Library(string? language) => language == "en" && en.Length > 0 ? en : hr;
    string OwnFile(Round[] library, Round game) => Path.Combine(ownPath, library == en ? "en" : "hr", $"{game.Def.Id}.json");

    /// <summary>The form for a game's own questions. A free-text quiz whose questions all come with options is filled in as a choice.</summary>
    static string? Form(Round game) =>
        game.Type is QuizRound && game.Type.OwnForm == "text" && game.Def.Questions.Where(q => !q.Own).All(q => q.Options != null) ? "choice" : game.Type.OwnForm;

    static Round WithOwn(Round game, IEnumerable<QuestionDef> own) =>
        game with { Def = game.Def with { Questions = [.. game.Def.Questions.Where(q => !q.Own), .. own] } };

    /// <summary>Adds the saved own questions to the games. Called once, at startup; a question that no longer fits its game is left out, with a warning.</summary>
    public void LoadOwnQuestions()
    {
        foreach (var library in new[] { hr, en })
            for (var i = 0; i < library.Length; i++)
            {
                var (game, file) = (library[i], OwnFile(library, library[i]));
                if (Form(game) == null || !File.Exists(file)) continue;
                try
                {
                    var own = new List<QuestionDef>();
                    foreach (var question in JsonSerializer.Deserialize<List<QuestionDef>>(File.ReadAllText(file), OwnJson) ?? [])
                        if (question is { Own: true } && own.All(q => q.Id != question.Id) && !game.Type.Validate(question).Any()) own.Add(question);
                        else logger.LogWarning("Own question {Id} in {File} is not valid and was left out", question?.Id, file);
                    library[i] = WithOwn(game, own);
                }
                catch (Exception e) when (e is IOException or JsonException) { logger.LogWarning(e, "Own questions in {File} could not be read", file); }
            }
    }

    /// <summary>Every game of the language that takes own questions, with the ones it has.</summary>
    public object OwnQuestions(string? language) => new
    {
        games = Library(language).Where(g => Form(g) != null).OrderBy(g => g.Def.ShelfOrder).Select(g => new
        {
            id = g.Def.Id,
            title = g.Def.Title,
            group = g.Def.Group,
            form = Form(g),
            questions = g.Def.Questions.Where(q => q.Own).Select(q => new { id = q.Id, prompt = q.Prompt, answer = q.Answer, options = q.Options, accepted = q.Accepted, unit = q.Text("unit") }).ToList(),
        }).ToList(),
    };

    /// <summary>The question as the game's file would hold it: only the fields its form has, trimmed.</summary>
    static QuestionDef Build(string form, string id, OwnQuestion q)
    {
        static string? Text(string? text, int most) => text?.Trim() is { Length: > 0 } trimmed ? trimmed[..Math.Min(trimmed.Length, most)] : null;
        static List<string>? Texts(List<string>? list, int most) => list?.Select(x => Text(x, 80)).OfType<string>().Take(most).ToList() is { Count: > 0 } kept ? kept : null;
        var question = new QuestionDef(
            id,
            form == "word" ? null : Text(q.Prompt, 200),
            null,
            form == "prompt" ? null : Text(q.Answer, 100),
            form == "text" ? Texts(q.Accepted, 10) : null,
            form == "choice" ? Texts(q.Options, 7) : null, // one more than a question may have, so too many are refused rather than cut
            null);
        return form == "number" && Text(q.Unit, 20) is { } unit ? question with { Extra = new() { ["unit"] = JsonSerializer.SerializeToElement(unit) } } : question;
    }

    /// <summary>Adds an own question (no id) or changes one. The next game started sees it; a game being played keeps its questions.</summary>
    public object SaveOwnQuestion(string? language, string? gameId, OwnQuestion? question)
    {
        static object Result(string? error, string? id = null) => new { ok = error == null, error, id };
        lock (ownLock)
        {
            var library = Library(language);
            var index = Array.FindIndex(library, g => g.Def.Id == gameId);
            if (question == null || index < 0 || Form(library[index]) is not { } form) return Result("Ova igra ne prima vlastita pitanja.");
            var own = library[index].Def.Questions.Where(q => q.Own).ToList();
            var at = own.FindIndex(q => q.Id == question.Id);
            if (question.Id != null && at < 0) return Result("Tog pitanja više nema.");
            if (at < 0 && own.Count >= MostOwnQuestions) return Result("Ova igra već ima previše vlastitih pitanja.");
            var id = question.Id ?? $"own-{own.Select(q => int.TryParse(q.Id[4..], out var n) ? n : 0).DefaultIfEmpty().Max() + 1}";
            var built = Build(form, id, question);
            if (library[index].Type.Validate(built).FirstOrDefault() is { } problem) return Result($"Pitanje nije potpuno: {problem}");
            if (at < 0) own.Add(built);
            else own[at] = built;
            StoreOwn(library, index, own);
            return Result(null, id);
        }
    }

    public bool DeleteOwnQuestion(string? language, string? gameId, string? id)
    {
        lock (ownLock)
        {
            var library = Library(language);
            var index = Array.FindIndex(library, g => g.Def.Id == gameId);
            if (index < 0) return false;
            var own = library[index].Def.Questions.Where(q => q.Own).ToList();
            if (own.RemoveAll(q => q.Id == id) == 0) return false;
            StoreOwn(library, index, own);
            return true;
        }
    }

    void StoreOwn(Round[] library, int index, List<QuestionDef> own)
    {
        var file = OwnFile(library, library[index]);
        library[index] = WithOwn(library[index], own);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file))!);
            File.WriteAllText(file, JsonSerializer.Serialize(own, OwnJson));
        }
        catch (IOException e) { logger.LogWarning(e, "Own questions could not be saved"); }
    }

    // ---- the photo game ----

    /// <summary>A picture a player took, as their answer in the photo game. Returns the HTTP status for the phone.</summary>
    public int Photo(string? code, string? token, byte[] jpeg)
    {
        if (jpeg.Length is < 4 or > Room.MaxPhotoGameBytes || jpeg[0] != 0xFF || jpeg[1] != 0xD8) return 400;
        if (Find(code) is not { } room) return 404;
        Player? player;
        lock (room) player = room.Players.FirstOrDefault(p => !p.IsBot && p.Token == token);
        if (player == null) return 404;
        return Act(room, (r, now) => r.SubmitPhoto(player, jpeg, now)) == null ? 200 : 409;
    }

    public byte[]? Photo(string? code, string id)
    {
        if (Find(code) is not { } room) return null;
        lock (room) return room.Photo(id);
    }

    /// <summary>Whether a room exists and which of its players are away right now.</summary>
    public object Who(string? code)
    {
        if (Find(code) is not { } room) return new { exists = false, away = Array.Empty<string>() };
        lock (room) return new { exists = true, away = room.Away.ToArray() };
    }

    public Room? Find(string? code) =>
        code != null && rooms.TryGetValue(code.Trim().ToUpperInvariant(), out var entry) ? entry.Room : null;

    /// <summary>Runs an action on the room under its lock, then broadcasts the new state and re-arms the timer.</summary>
    public T Act<T>(Room room, Func<Room, DateTimeOffset, T> action)
    {
        lock (room)
        {
            var now = DateTimeOffset.UtcNow;
            var inMenu = room.Phase == Phases.Lobby;
            var result = action(room, now);
            SaveUsed();
            // Game boundaries: the menu, the table after a game, the end, and the moment a game leaves the menu.
            if (room.AtBoundary || inMenu) Checkpoint(room);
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

    /// <summary>
    /// A number from a phone in a mini-game. While playing it goes straight to the TV (and without a TV to the other
    /// phones), without a full state broadcast; the final one is an answer like any other and is broadcast as such.
    /// </summary>
    public void Progress(Room room, Player player, double value, bool done)
    {
        if (done)
        {
            Act(room, (r, now) => r.Progress(player, value, true, now));
            return;
        }
        lock (room)
        {
            if (!room.Progress(player, value, false, DateTimeOffset.UtcNow)) return;
            var screens = room.HostConnections.Concat(room.Config.NoTv ? room.Players.Where(p => p != player).Select(p => p.ConnectionId).OfType<string>() : []).ToList();
            if (screens.Count > 0) _ = hub.Clients.Clients(screens).SendAsync("progress", new { id = player.Id, value = room.HidesProgress ? (double?)null : value }); // where watching would spoil it, only that they are at it
        }
    }

    /// <summary>Live drawing: stored by the room and passed straight to the TV, without a full state broadcast.</summary>
    public void Stroke(Room room, Player player, JsonElement stroke)
    {
        lock (room)
        {
            if (!room.Stroke(player, stroke)) return;
            // Without a TV the other phones show the drawing as it grows.
            var screens = room.HostConnections.Concat(room.Config.NoTv ? room.Players.Where(p => p != player).Select(p => p.ConnectionId).OfType<string>() : []).ToList();
            if (screens.Count > 0) _ = hub.Clients.Clients(screens).SendAsync("stroke", stroke);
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
