using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Trivia.Content;
using Trivia.Game;
using static Trivia.Tests.Kit;

namespace Trivia.Tests;

/// <summary>One test per "smoother evening" feature: auto-advance, dropped players, phone controls, more time, restarts, how-to, tie-break.</summary>
public class PlayFeatureTests : IDisposable
{
    readonly string dir = Directory.CreateTempSubdirectory("trivia-data").FullName;
    public void Dispose() => Directory.Delete(dir, recursive: true);

    static readonly QuizRound Choice = new("choice", requireOptions: true);
    static readonly QuizRound TextGuess = new("text-guess");

    static QuestionDef[] Questions(string prefix, int count) =>
        [.. Enumerable.Range(1, count).Select(i => Q(new { id = $"{prefix}{i}", prompt = $"{prefix}{i}?", answer = "B", options = new[] { "A", "B", "C", "D" } }))];

    static Round Game(string id, int questions, string? mode = null) =>
        GameOf(Choice, id, Questions(id, questions)) is var game ? game with { Def = game.Def with { Mode = mode, DefaultQuestions = questions } } : null!;

    static GameConfig With(Func<GameConfig, GameConfig> change) => change(new GameConfig(null));

    // ---- 0. the suspense before the right answer ----

    [Fact]
    public void Screens_are_told_how_long_to_keep_the_right_answer()
    {
        static long? Hold(JsonElement view) => view.GetProperty("HoldUntil") is { ValueKind: JsonValueKind.Number } at ? at.GetInt64() - view.GetProperty("ServerNow").GetInt64() : null;
        var (room, p) = Play([Game("a", 1), Game("b", 1)], players: 2, config: With(c => c with { AutoNext = 5 }));
        Assert.Null(Hold(View(room, 0)));
        foreach (var player in p) room.Submit(player, J(1), At(1));
        Assert.Equal(Phases.Reveal, room.Phase);
        // Three wrong answers drop, then the last moment; the wait before the next screen starts after it.
        var hold = 3 * Room.HoldStep + Room.HoldLast;
        Assert.Equal((long)(1000 * hold), Hold(View(room, 1)));
        Assert.Equal((long)(1000 * hold), Hold(View(room, 1, p[0])));
        Assert.Equal(At(1 + hold + 5), room.NextWake);
        Assert.Null(Hold(View(room, 1 + hold))); // a phone that comes back later sees the answer at once

        var typed = Play([GameOf(TextGuess, "t", Q(new { id = "t1", prompt = "?", answer = "Pariz" }))], players: 1);
        typed.Room.Submit(typed.Players[0], J("Pariz"), At(1));
        Assert.Null(Hold(View(typed.Room, 1))); // nothing to drop
    }

    [Fact]
    public void A_phone_that_drops_out_does_not_end_the_drawing_for_everybody()
    {
        var (room, p) = Play(new GalleryRound(), [Q(new { id = "g1", prompt = "mačka" })]);
        Assert.Equal("Draw", room.Phase);
        p[0].ConnectionId = null;
        room.Dropped(At(1));
        room.Tick(At(10));
        Assert.Equal("Draw", room.Phase);
    }

    [Fact]
    public void The_internet_address_is_read_from_what_cloudflared_writes()
    {
        Assert.Equal("https://calm-red-fox.trycloudflare.com", Tunnel.Find("2026-12-24T12:00:00Z INF |  https://calm-red-fox.trycloudflare.com   |"));
        Assert.Null(Tunnel.Find("ERR failed to request quick Tunnel: Post \"https://api.trycloudflare.com/tunnel\": no such host"));
    }

    // ---- 1. auto-advance ----

    [Fact]
    public void The_game_moves_on_by_itself_when_the_host_asked_for_it()
    {
        var text = GameOf(TextGuess, "t", Q(new { id = "t1", prompt = "?", answer = "Pariz" }), Q(new { id = "t2", prompt = "?", answer = "Rim" }));
        var (room, p) = Play([text with { Def = text.Def with { DefaultQuestions = 2 } }], players: 2, config: With(c => c with { AutoNext = 5 }));
        Assert.Equal(At(20), room.NextWake); // while answers are open only the clock runs
        Assert.Equal(JsonValueKind.Null, View(room, 0).GetProperty("AutoAt").ValueKind);

        room.Submit(p[0], J("Pariz"), At(1));
        room.Submit(p[1], J("London"), At(1));
        Assert.Equal(Phases.Reveal, room.Phase);
        Assert.Null(room.Deadline); // not a deadline: nothing is open for answers
        Assert.Equal(At(6), room.NextWake);
        Assert.Equal(5000, View(room, 1, p[0]).GetProperty("AutoAt").GetInt64() - View(room, 1, p[0]).GetProperty("ServerNow").GetInt64());

        Assert.True(room.TogglePause(At(2))); // a pause freezes it
        Assert.False(room.Tick(At(100)));
        Assert.True(room.TogglePause(At(102)));
        Assert.Equal(At(106), room.NextWake);

        var flip = View(room, 103).GetProperty("Question").GetProperty("Answers").EnumerateArray().First().GetProperty("Action");
        Assert.True(room.HostAction(flip, At(104))); // the host is judging: the countdown starts over
        Assert.Equal(At(109), room.NextWake);
        Assert.False(room.Tick(At(108)));
        Assert.True(room.Tick(At(109)));
        Assert.Equal("Question", room.Phase); // the second question

        room.Submit(p[0], J("Rim"), At(110));
        room.Submit(p[1], J("Rim"), At(110));
        Assert.True(room.Next(At(111))); // a manual "Dalje" at the reveal…
        Assert.Equal(Phases.FinalResults, room.Phase);
        Assert.Null(room.NextWake); // …and the end waits for people
    }

    // ---- 2. nobody left to wait for ----

    [Fact]
    public void A_step_ends_when_the_only_one_it_waited_for_has_dropped_out()
    {
        var (room, p) = Play(Choice, Questions("q", 2));
        room.Submit(p[0], J(1), At(1));
        room.Submit(p[1], J(1), At(1));
        p[2].ConnectionId = null;
        room.Dropped(At(2));
        Assert.Equal(At(7), room.NextWake); // five seconds to come back
        Assert.False(room.Tick(At(6)));
        Assert.True(room.Tick(At(7)));
        Assert.Equal(Phases.Reveal, room.Phase);

        room.Next(At(8));
        room.Submit(p[0], J(1), At(9));
        p[1].ConnectionId = null;
        room.Dropped(At(10));
        p[1].ConnectionId = "conn-again"; // a blip: back within the grace period
        Assert.False(room.Tick(At(15)));
        Assert.Equal("Question", room.Phase);

        p[0].ConnectionId = p[1].ConnectionId = null; // every phone asleep: the game does not race on
        room.Dropped(At(16));
        Assert.False(room.Tick(At(21)));
        Assert.Equal("Question", room.Phase);
    }

    // ---- 3. who may move the game on ----

    [Fact]
    public void The_host_names_the_leader_and_can_let_everybody_press_next()
    {
        var (room, p) = Play(Choice, Questions("q", 2));
        foreach (var player in p) room.Submit(player, J(1), At(1));
        Assert.Equal(Phases.Reveal, room.Phase);
        Assert.Equal("Dalje", View(room, 2, p[0]).GetProperty("Next").GetString());
        Assert.False(View(room, 2, p[1]).GetProperty("Controls").GetBoolean());
        Assert.False(room.PlayerNext(p[1], At(2)));

        Assert.True(room.SetLeader(p[1].Id));
        Assert.True(View(room, 2, p[1]).GetProperty("Controls").GetBoolean());
        Assert.Equal(JsonValueKind.Null, View(room, 2, p[0]).GetProperty("Next").ValueKind);
        p[1].ConnectionId = null; // the named leader is away: the first connected player again
        Assert.Equal("Dalje", View(room, 2, p[0]).GetProperty("Next").GetString());
        p[1].ConnectionId = "conn-Ivo";
        Assert.True(room.PlayerNext(p[1], At(3)));
        Assert.False(room.PlayerPause(p[2], At(4)));
        Assert.True(room.PlayerPause(p[1], At(4)));

        var (open, q) = Play([GameOf(Choice, "g", Questions("q", 2))], config: With(c => c with { AnyoneNext = true }));
        Assert.True(open.PlayerPause(q[2], At(1)));
        Assert.True(open.PlayerPause(q[2], At(2)));
        foreach (var player in q) open.Submit(player, J(1), At(3));
        Assert.Equal("Dalje", View(open, 4, q[2]).GetProperty("Next").GetString());
        Assert.True(open.PlayerNext(q[2], At(4)));
        Assert.False(open.PlayerReset(q[2])); // abandoning the game stays with the leader
    }

    // ---- 4. more time ----

    [Fact]
    public void More_time_comes_in_quarters_of_a_minute_up_to_a_minute_a_step()
    {
        var (room, p) = Play(Choice, Questions("q", 2));
        Assert.False(room.PlayerAddTime(p[1], At(1))); // not the leader
        Assert.True(room.PlayerAddTime(p[0], At(1)));
        for (var i = 0; i < 3; i++) Assert.True(room.AddTime(At(1)));
        Assert.False(room.AddTime(At(1))); // a minute is the most
        Assert.Equal(At(80), room.Deadline);

        room.TogglePause(At(2));
        Assert.False(room.AddTime(At(2)));
        room.TogglePause(At(2));
        foreach (var player in p) room.Submit(player, J(1), At(2));
        Assert.All(p, player => Assert.InRange(player.Score, 500, 1000)); // the speed share never passes 1

        room.Next(At(3));
        Assert.Equal(At(23), room.Deadline); // a new step starts with its own allowance
        Assert.True(room.AddTime(At(4)));
    }

    // ---- 5. who is away ----

    [Fact]
    public void A_room_says_which_of_its_players_are_away()
    {
        var (room, p) = Play(Choice, Questions("q", 1));
        Assert.Empty(room.Away);
        p[1].ConnectionId = null;
        Assert.Equal(["Ivo"], room.Away);
    }

    // ---- 6 and 7 on disk: settings and rooms survive a restart ----

    GameService Service(Round[] library) => new(
        null!, library, new EnglishContent([]), Options.Create(new ScoringConfig()),
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["SettingsPath"] = Path.Combine(dir, "settings.json"), ["RoomsPath"] = Path.Combine(dir, "rooms.json"),
            ["HallPath"] = Path.Combine(dir, "hall.json"), ["UsedPath"] = Path.Combine(dir, "used.json"),
        }).Build(),
        NullLogger<GameService>.Instance);

    [Fact]
    public void Settings_and_rooms_come_back_after_a_restart()
    {
        Round[] library = [Game("a", 1)];
        var before = Service(library);
        var room = before.Create();
        var wanted = room.Config with { AutoNext = 99, AnyoneNext = true, WifiName = "  Kod bake  ", WifiPassword = new string('x', 80) };
        Assert.True(before.Configure(room, wanted));
        Assert.Equal(30, room.Config.AutoNext);
        Assert.Equal("Kod bake", room.Config.WifiName);
        Assert.Equal(64, room.Config.WifiPassword!.Length);
        var ana = before.Act(room, (r, _) => r.Join("Ana").Player!);
        before.Act(room, (r, _) => r.AdjustScore(ana.Id, 700));
        Assert.DoesNotContain("Kod bake", JsonSerializer.Serialize(room.Snapshot(At(0), ana))); // the Wi-Fi is for the TV only

        var after = Service(library);
        after.RestoreRooms();
        var back = after.Find(room.Code)!;
        Assert.Equal(room.HostToken, back.HostToken);
        Assert.Equal((ana.Token, 700, false), (back.Players[0].Token, back.Players[0].Score, back.Players[0].Connected));
        var fresh = after.Create(); // and a new room starts from the saved settings
        Assert.Equal(("Kod bake", 30, true), (fresh.Config.WifiName, fresh.Config.AutoNext, fresh.Config.AnyoneNext));
    }

    // ---- 7. checkpoint and resume ----

    [Fact]
    public void A_checkpointed_party_can_be_resumed_with_its_points()
    {
        Round[] library = [Game("a", 1), Game("b", 1), Game("c", 1)];
        var (room, p) = Play(library, players: 2);
        Assert.Equal(["a", "b", "c"], room.Export().Remaining); // the game being played is not finished yet
        room.Submit(p[0], J(1), At(0));
        room.Submit(p[1], J(0), At(0));
        room.Next(At(1));
        Assert.Equal(Phases.Scoreboard, room.Phase);
        Assert.True(room.AtBoundary);

        // To disk and back, as the service does it.
        var checkpoint = JsonSerializer.Deserialize<RoomCheckpoint>(JsonSerializer.Serialize(room.Export()))!;
        Assert.Equal(["b", "c"], checkpoint.Remaining);
        Assert.True(checkpoint.Party);

        var back = new Room("TEST", library, new ScoringConfig(), random: new Random(1));
        back.Restore(checkpoint);
        Assert.Equal(Phases.Lobby, back.Phase);
        Assert.Equal(room.HostToken, back.HostToken);
        Assert.Equal(p.Select(x => (x.Id, x.Token, x.Name, x.Score)), back.Players.Select(x => (x.Id, x.Token, x.Name, x.Score)));
        Assert.Equal(1000, back.Players[0].Score);
        Assert.Equal(2, View(back, 0).GetProperty("Lobby").GetProperty("Resume").GetProperty("Games").GetInt32());

        foreach (var player in back.Players) player.ConnectionId = "conn";
        Assert.True(back.Resume(At(10)));
        Assert.Equal(1000, back.Players[0].Score); // a party, but not from zero
        Assert.Equal(2, View(back, 10).GetProperty("Round").GetProperty("GameCount").GetInt32());
        Assert.False(back.Resume(At(11)));

        var other = new Room("TEST", library, new ScoringConfig());
        other.Restore(checkpoint);
        Assert.True(other.ClearScores()); // starting afresh drops the offer
        Assert.Equal(JsonValueKind.Null, View(other, 0).GetProperty("Lobby").GetProperty("Resume").ValueKind);
        Assert.False(other.Resume(At(0)));
    }

    // ---- 8. how to play ----

    [Fact]
    public void How_to_play_and_best_group_size_come_from_the_content_file()
    {
        string File_(string extra) => $$"""
            { "roundType": "choice", "id": "g", "title": "Igra", "timeLimitSeconds": 20, {{extra}}
              "questions": [ { "id": "q1", "prompt": "?", "answer": "B", "options": ["A", "B"] } ] }
            """;
        File.WriteAllText(Path.Combine(dir, "g.json"), File_("\"howTo\": [\"Odgovori brzo.\", \"\"], \"bestMin\": 5, \"bestMax\": 3,"));
        var (_, errors) = ContentLoader.Load(dir, RoundTypes.All);
        Assert.Equal(2, errors.Count);
        Assert.Contains("howTo", errors[0]);
        Assert.Contains("bestMin", errors[1]);

        File.WriteAllText(Path.Combine(dir, "g.json"), File_("\"howTo\": [\"Odgovori brzo.\", \"Brži dobiva više.\"], \"bestMin\": 3, \"bestMax\": 6,"));
        var (rounds, none) = ContentLoader.Load(dir, RoundTypes.All);
        Assert.Empty(none);

        var room = new Room("TEST", rounds, new ScoringConfig());
        room.Join("Ana");
        var card = View(room, 0).GetProperty("Menu")[0];
        Assert.Equal((3, 6), (card.GetProperty("BestMin").GetInt32(), card.GetProperty("BestMax").GetInt32()));
        Assert.True(room.Start(At(0)));
        var round = View(room, 0).GetProperty("Round");
        Assert.Equal(["Odgovori brzo.", "Brži dobiva više."], round.GetProperty("HowTo").EnumerateArray().Select(l => l.GetString()));
        Assert.False(round.GetProperty("Tiebreak").GetBoolean());
    }

    // ---- 9. tie-break ----

    [Fact]
    public void A_shared_first_place_is_settled_by_one_question_for_the_tied()
    {
        var (room, p) = Play([Game("a", 1), Game("f", 3, "finale")]);
        room.Submit(p[0], J(1), At(1));
        room.Submit(p[1], J(1), At(1)); // Ana and Ivo: equally right, equally fast
        room.Submit(p[2], J(0), At(1));
        room.Next(At(2));

        Assert.Equal(Phases.RoundIntro, room.Phase); // not the final table yet
        var round = View(room, 2).GetProperty("Round");
        Assert.True(round.GetProperty("Tiebreak").GetBoolean());
        Assert.Equal("Razigravanje", round.GetProperty("Title").GetString());
        room.Next(At(3));

        Assert.Equal(JsonValueKind.Null, View(room, 3, p[2]).GetProperty("Input").ValueKind); // Mia only watches
        Assert.NotNull(room.Submit(p[2], J(1), At(3)));
        Assert.False(room.UseJoker(p[0], "double"));
        Assert.False(room.Bet(p[2], p[0].Id, true));
        room.Submit(p[1], J(1), At(4));
        room.Submit(p[0], J(1), At(6)); // right too, but slower
        Assert.Equal(Phases.Reveal, room.Phase);
        Assert.Equal([975, 975 + 1, 0], p.Select(x => x.Score)); // one point settles it
        Assert.All(p, x => Assert.Equal(x == p[2] ? 0 : 1, x.Streak)); // streaks stay as the party left them

        room.Next(At(7));
        Assert.Equal(Phases.FinalResults, room.Phase);
        Assert.Equal("Ivo", room.Finished!.Standings[0].Name);
    }

    [Fact]
    public void A_tie_break_nobody_gets_right_leaves_the_tie_and_is_not_played_twice()
    {
        var (room, p) = Play([Game("a", 1), Game("f", 3, "finale")], players: 2);
        room.Tick(At(30)); // nobody answers: 0 : 0
        room.Next(At(31));
        Assert.Equal(Phases.RoundIntro, room.Phase);
        room.Next(At(32));
        room.Tick(At(100));
        room.Next(At(101));
        Assert.Equal(Phases.FinalResults, room.Phase);
        Assert.Equal([0, 0], p.Select(x => x.Score));

        // One game picked from the menu is not a party: it ends at its own table.
        var menu = new Room("TEST", [Game("a", 1), Game("f", 3, "finale")], new ScoringConfig());
        menu.Join("Ana").Player!.ConnectionId = "a";
        menu.Join("Ivo").Player!.ConnectionId = "b";
        Assert.True(menu.Play(["a"], At(0)));
        menu.Next(At(0));
        menu.Tick(At(30));
        menu.Next(At(31));
        Assert.Equal(Phases.Scoreboard, menu.Phase); // its own table, no tie-break
    }

    [Fact]
    public void An_answer_can_be_taken_back_until_everybody_has_one()
    {
        var (room, p) = Play(new QuizRound("choice", requireOptions: true), [Q(new { id = "a", prompt = "?", answer = "B", options = new[] { "A", "B", "C" } })]);
        Assert.False(room.Withdraw(p[0], At(1))); // nothing sent yet
        Assert.Null(room.Submit(p[0], J(0), At(1)));
        Assert.True(View(room, 1, p[0]).GetProperty("CanWithdraw").GetBoolean());
        Assert.Null(room.Submit(p[1], J(1), At(1)));
        Assert.True(room.Withdraw(p[0], At(2)));
        Assert.False(View(room, 2, p[0]).GetProperty("CanWithdraw").GetBoolean());
        Assert.Null(room.Submit(p[2], J(1), At(3)));
        Assert.Equal("Question", room.Phase); // Ana is being waited for again
        Assert.Null(room.Submit(p[0], J(1), At(4)));
        Assert.Equal(Phases.Reveal, room.Phase);
        Assert.True(p[0].Score > 0 && p[0].Score < p[1].Score); // right now, but paid by the time of the new answer
        Assert.False(room.Withdraw(p[0], At(5)));

        // Every phone shuffles the options in its own way; the seed stays the same for as long as the question does.
        var (other, q) = Play(new QuizRound("choice", requireOptions: true), [Q(new { id = "a", prompt = "?", answer = "B", options = new[] { "A", "B", "C" } })]);
        int Seed(Player x) => View(other, 1, x).GetProperty("Input").GetProperty("Seed").GetInt32();
        Assert.Equal(3, q.Select(Seed).Distinct().Count());
        Assert.Equal(Seed(q[0]), Seed(q[0]));

        var (photo, r) = Play(new PhotoRound(), [Q(new { id = "a", prompt = "Slikaj nešto" })]);
        foreach (var x in r) Assert.Null(photo.SubmitPhoto(x, PhotoRound.Placeholder, At(1)));
        var hung = View(photo, 2).GetProperty("Question").GetRawText();
        Assert.Null(photo.Submit(r[0], J(0), At(2)));
        Assert.True(photo.Withdraw(r[0], At(2)));
        Assert.Equal(hung, View(photo, 2).GetProperty("Question").GetRawText()); // the vote is taken back, not the picture

        var (draw, d) = Play(new DrawRound(), [Q(new { id = "a", answer = "mačka" })]);
        var guesser = d.First(x => draw.Submit(x, J("mačka"), At(1)) == null);
        Assert.False(draw.Withdraw(guesser, At(2))); // only the right word is ever taken there
    }
}
