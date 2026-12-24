using System.Text.Json;
using Microsoft.AspNetCore.SignalR;
using Trivia.Game;

namespace Trivia;

/// <summary>Clients send intents here; the resulting state comes back through the "state" message.</summary>
public class GameHub(GameService game) : Hub
{
    Room? Room => Context.Items.TryGetValue("room", out var room) ? (Room?)room : null;
    Player? Player => Context.Items.TryGetValue("player", out var player) ? (Player?)player : null;
    Spectator? Spectator => Context.Items.TryGetValue("spectator", out var spectator) ? (Spectator?)spectator : null;
    bool IsHost => Context.Items.ContainsKey("host");

    // ---- host ----

    public object CreateRoom()
    {
        // Through the tunnel come guests. The game is opened on the laptop, so a guest cannot start rooms or change the settings.
        if (Tunnel.Address != null && Context.GetHttpContext()?.Request.Headers.ContainsKey("Cf-Connecting-Ip") == true)
            throw new HubException("Igra se otvara na laptopu.");
        return AttachHost(game.Create());
    }

    /// <summary>Where phones join. The TV asks every few seconds, because the internet address comes late and may go.</summary>
    public object Address() => new { lanAddress = GameService.LanAddress(), publicAddress = Room?.Config.Internet == true ? Tunnel.Address : null };

    public object? RejoinHost(string code, string hostToken) =>
        game.Find(code) is { } room && room.HostToken == hostToken ? AttachHost(room) : null;

    public void Play(string[] ids, int rounds) => HostAct((room, now) => room.Play(ids, now, rounds));
    public void NextStep() => HostAct((room, now) => room.Next(now));
    public void Pause() => HostAct((room, now) => room.TogglePause(now));
    public void AddTime() => HostAct((room, now) => room.AddTime(now));
    public void SetLeader(string playerId) => HostAct((room, _) => room.SetLeader(playerId));
    public void Resume() => HostAct((room, now) => room.Resume(now));
    public void Skip() => HostAct((room, now) => room.Skip(now));
    public void Reset() => HostAct((room, _) => room.Reset());
    public void ClearScores() => HostAct((room, _) => room.ClearScores());
    public void AdjustScore(string playerId, int delta) => HostAct((room, _) => room.AdjustScore(playerId, delta));

    public void Configure(GameConfig config)
    {
        if (IsHost && Room is { } room) game.Configure(room, config);
    }

    public void HostAction(JsonElement action) => HostAct((room, now) => room.HostAction(action, now));

    // The host's own questions, for the room's language.
    public object? OwnQuestions() => IsHost && Room is { } room ? game.OwnQuestions(room.Config.Language) : null;

    public object SaveOwnQuestion(string gameId, GameService.OwnQuestion question) =>
        IsHost && Room is { } room ? game.SaveOwnQuestion(room.Config.Language, gameId, question) : new { ok = false, error = "Nisi voditelj.", id = (string?)null };

    public bool DeleteOwnQuestion(string gameId, string id) => IsHost && Room is { } room && game.DeleteOwnQuestion(room.Config.Language, gameId, id);

    public void AddBot()
    {
        if (game.DevMode) HostAct((room, _) => room.AddBot());
    }

    public void Again() => HostAct((room, now) => room.Again(now));

    /// <summary>The host takes somebody out of the room in the menu (a bot, or a player who went home).</summary>
    public void RemovePlayer(string playerId)
    {
        Player? gone = null;
        HostAct((room, _) => (gone = room.Remove(playerId)) != null);
        // Their phone goes back to the door; the room no longer sends it anything.
        if (gone?.ConnectionId is { } connection) _ = Clients.Client(connection).SendAsync("state", (object?)null);
    }

    // ---- players ----

    /// <summary>Before joining: whether the room exists and which of its players are away, so somebody coming back can pick their name.</summary>
    public object Who(string code) => game.Who(code);

    public object Join(string code, string name)
    {
        if (game.Find(code) is not { } room) return new { error = "Soba ne postoji." };
        return game.Act(room, (r, _) =>
        {
            var (player, error) = r.Join(name ?? "");
            if (player != null)
            {
                AttachPlayer(r, player);
                return (object)new { token = player.Token };
            }
            if (r.Players.Count < Trivia.Game.Room.MaxPlayers) return new { error };
            // The room is full: come in as a spectator instead.
            var (spectator, full) = r.JoinAudience(name ?? "");
            if (spectator == null) return new { error = full };
            AttachSpectator(r, spectator);
            return new { token = spectator.Token };
        });
    }

    public bool Rejoin(string code, string token)
    {
        if (game.Find(code) is not { } room) return false;
        return game.Act(room, (r, _) =>
        {
            if (r.Players.FirstOrDefault(p => !p.IsBot && p.Token == token) is { } player) AttachPlayer(r, player);
            else if (r.Audience.FirstOrDefault(s => s.Token == token) is { } spectator) AttachSpectator(r, spectator);
            else return false;
            return true;
        });
    }

    /// <summary>Returns { ok } or { ok: false, error } with a message for the phone.</summary>
    public object SubmitAnswer(JsonElement value)
    {
        if (Room is not { } room || Player is not { } player) return new { ok = false, error = "Nisi u igri." };
        var error = game.Act(room, (r, now) => r.Submit(player, value, now));
        return new { ok = error == null, error };
    }

    /// <summary>The player takes their answer back to send another one, while there is still time.</summary>
    public void Withdraw()
    {
        if (Room is { } room && Player is { } player) game.Act(room, (r, now) => r.Withdraw(player, now));
    }

    public void UseJoker(string kind, string? targetId = null)
    {
        if (Room is { } room && Player is { } player) game.Act(room, (r, now) => r.UseJoker(player, kind, targetId, now));
    }

    public void SetAvatar(int avatar)
    {
        if (Room is { } room && Player is { } player) game.Act(room, (r, _) => r.SetAvatar(player, avatar));
    }

    /// <summary>The player's own picture, as a JPEG data URL made on the phone.</summary>
    public bool SetPhoto(string dataUrl)
    {
        const string prefix = "data:image/jpeg;base64,";
        if (Room is not { } room || Player is not { } player || dataUrl == null || !dataUrl.StartsWith(prefix)) return false;
        var bytes = new byte[Trivia.Game.Room.MaxPhotoBytes + 1];
        if (!Convert.TryFromBase64String(dataUrl[prefix.Length..], bytes, out var length)) return false;
        return game.Act(room, (r, _) => r.SetPhoto(player, bytes[..length]));
    }

    /// <summary>A spectator cheers for a player on this question.</summary>
    public void Cheer(string playerId)
    {
        if (Room is { } room && Spectator is { } spectator) game.Act(room, (r, _) => r.Cheer(spectator, playerId));
    }

    /// <summary>An emoji that flies across the TV. Players and spectators, at most one every half second each.</summary>
    public void React(string emoji)
    {
        if (Room is not { } room || !GameService.Reactions.Contains(emoji)) return;
        var now = DateTimeOffset.UtcNow;
        if (Context.Items.TryGetValue("reacted", out var last) && now - (DateTimeOffset)last! < TimeSpan.FromMilliseconds(500)) return;
        Context.Items["reacted"] = now;
        if (Player is { } player) game.React(room, emoji, player.Name, player.Color);
        else if (Spectator is { } spectator) game.React(room, emoji, spectator.Name, "#ffffff");
    }

    public void Bet(string targetId, bool right)
    {
        if (Room is { } room && Player is { } player) game.Act(room, (r, _) => r.Bet(player, targetId, right));
    }

    public void Buy(string kind)
    {
        if (Room is { } room && Player is { } player) game.Act(room, (r, _) => r.Buy(player, kind));
    }

    public void PlayerNext()
    {
        if (Room is { } room && Player is { } player) game.Act(room, (r, now) => r.PlayerNext(player, now));
    }

    public void PlayerPause()
    {
        if (Room is { } room && Player is { } player) game.Act(room, (r, now) => r.PlayerPause(player, now));
    }

    public void PlayerAddTime()
    {
        if (Room is { } room && Player is { } player) game.Act(room, (r, now) => r.PlayerAddTime(player, now));
    }

    public void PlayerReset()
    {
        if (Room is { } room && Player is { } player) game.Act(room, (r, _) => r.PlayerReset(player));
    }

    public void PlayerPlay(string[] ids)
    {
        if (Room is { } room && Player is { } player) game.Act(room, (r, now) => r.PlayerPlay(player, ids, now));
    }

    public void SetTeam(int team)
    {
        if (Room is { } room && Player is { } player) game.Act(room, (r, _) => r.SetTeam(player, team));
    }

    /// <summary>A phone playing a mini-game reports its number as it goes, and says when it is done.</summary>
    public void Progress(double value, bool done)
    {
        if (Room is { } room && Player is { } player) game.Progress(room, player, value, done);
    }

    /// <summary>A phone says whether its motion sensors work, so games that need them are only played when everybody's do.</summary>
    public void Sensors(bool available)
    {
        if (Room is { } room && Player is { } player && player.Sensors != available) game.Act(room, (r, _) => r.SetSensors(player, available));
    }

    public void Stroke(JsonElement stroke)
    {
        if (Room is { } room && Player is { } player) game.Stroke(room, player, stroke);
    }

    // ---- plumbing ----

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        if (Room is { } room)
            game.Act(room, (r, now) =>
            {
                r.HostConnections.Remove(Context.ConnectionId);
                if (Player is { } player && player.ConnectionId == Context.ConnectionId)
                {
                    player.ConnectionId = null;
                    r.Dropped(now); // if they stay away, the step stops waiting for them
                }
                if (Spectator is { } spectator && spectator.ConnectionId == Context.ConnectionId) spectator.ConnectionId = null;
                return true;
            });
        return Task.CompletedTask;
    }

    object AttachHost(Room room)
    {
        Context.Items["room"] = room;
        Context.Items["host"] = true;
        game.Act(room, (r, _) => r.HostConnections.Add(Context.ConnectionId));
        return new { code = room.Code, hostToken = room.HostToken, lanAddress = GameService.LanAddress(), publicAddress = room.Config.Internet ? Tunnel.Address : null, devMode = game.DevMode };
    }

    void AttachPlayer(Room room, Player player)
    {
        Context.Items["room"] = room;
        Context.Items["player"] = player;
        player.ConnectionId = Context.ConnectionId;
    }

    void AttachSpectator(Room room, Spectator spectator)
    {
        Context.Items["room"] = room;
        Context.Items["spectator"] = spectator;
        spectator.ConnectionId = Context.ConnectionId;
    }

    void HostAct(Func<Room, DateTimeOffset, bool> action)
    {
        if (IsHost && Room is { } room) game.Act(room, action);
    }
}
