using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Trivia.Content;
using Trivia.Game;
using static Trivia.Tests.Kit;

namespace Trivia.Tests;

/// <summary>Mini-games of skill: the phones measure, the server ranks; and one is played after every table of a party.</summary>
public class MiniTests
{
    static readonly MiniRound Mini = new();
    static readonly QuizRound Choice = new("choice", requireOptions: true);

    static QuestionDef M(string kind, int seconds = 10, double? target = null) => Q(new { id = kind, kind, prompt = $"Igra {kind}", seconds, target });

    static JsonElement Input(Room room, Player player, double at) => View(room, at, player).GetProperty("Input");
    static List<JsonElement> Lanes(Room room, double at) => [.. View(room, at).GetProperty("Question").GetProperty("Race").GetProperty("Lanes").EnumerateArray()];
    static double? Value(JsonElement lane) => lane.GetProperty("Value").ValueKind == JsonValueKind.Null ? null : lane.GetProperty("Value").GetDouble();

    [Fact]
    public void Content_names_a_kind_and_a_play_time()
    {
        Assert.Empty(Mini.Validate(M("tap")));
        Assert.Empty(Mini.Validate(M("timing", target: 7)));
        Assert.NotEmpty(Mini.Validate(M("juggle")));
        Assert.NotEmpty(Mini.Validate(M("tap", seconds: 4)));
        Assert.NotEmpty(Mini.Validate(M("tap", seconds: 31)));
        Assert.NotEmpty(Mini.Validate(M("timing", target: 0.5)));
        Assert.NotEmpty(Mini.Validate(Q(new { id = "x", kind = "tap", seconds = 10 }))); // no name
        IRoundType type = Mini;
        Assert.Equal((2, false, false, 200, null), (type.MinPlayers, type.Streaks, type.Bets, type.Par, type.OwnForm));
    }

    [Fact]
    public void Everybody_starts_together_reports_as_they_go_and_is_ranked_at_the_end()
    {
        var (room, p) = Play([GameOf(Mini, "m", M("tap"))], config: new GameConfig(null) { Speed = 2 }); // the fast clock does not touch a mini-game
        Assert.Equal(("Ready", At(4)), (room.Phase, room.Deadline!.Value));
        var ready = Input(room, p[0], 1);
        Assert.Equal(("mini", "tap", true), (ready.GetProperty("Type").GetString(), ready.GetProperty("Kind").GetString(), ready.GetProperty("Passive").GetBoolean()));
        Assert.Equal(ready.GetProperty("Seed").GetInt32(), Input(room, p[1], 1).GetProperty("Seed").GetInt32());
        Assert.NotEmpty(ready.GetProperty("Label").GetString()!);
        Assert.False(room.Progress(p[0], 3, false, At(1))); // not yet
        Assert.False(room.Tick(At(3)));
        Assert.True(room.Tick(At(4)));

        Assert.Equal(("Play", At(14)), (room.Phase, room.Deadline!.Value));
        Assert.False(Input(room, p[0], 4).TryGetProperty("Passive", out _));
        Assert.False(room.UseJoker(p[0], "double"));
        Assert.False(room.Bet(p[0], p[1].Id, true));
        Assert.True(room.Progress(p[0], 10, false, At(5)));
        Assert.False(room.Progress(p[0], 11, false, At(5.05))); // at most one every 80 ms
        Assert.True(room.Progress(p[0], 12, false, At(5.1)));
        Assert.True(room.Progress(p[2], 5, false, At(5.1)));
        var race = View(room, 6).GetProperty("Question").GetProperty("Race");
        Assert.Equal(("tap", false, false), (race.GetProperty("Kind").GetString(), race.GetProperty("LowerWins").GetBoolean(), race.GetProperty("Hidden").GetBoolean()));
        Assert.Equal([12, null, 5], Lanes(room, 6).Select(Value));

        Assert.True(room.Progress(p[0], 43, true, At(13)));
        Assert.False(room.Progress(p[0], 99, true, At(13.5))); // done is done
        Assert.True(room.Progress(p[1], 43, true, At(13.5)));
        Assert.Equal("Play", room.Phase); // Mia is still at it
        Assert.False(room.Progress(p[2], 50, false, At(14))); // too late: her last number in time stands
        room.Tick(At(14));

        Assert.Equal(Phases.Reveal, room.Phase);
        Assert.Equal([400, 400, 150], p.Select(x => x.Score)); // two share first place; Mia is third
        Assert.Equal([1, 1, 3], Lanes(room, 15).Select(l => l.GetProperty("Place").GetInt32()));
        var mine = View(room, 15, p[0]).GetProperty("Reveal");
        Assert.Equal(("1. mjesto", "43 dodira", "good"), (mine.GetProperty("Title").GetString(), mine.GetProperty("Text").GetString(), mine.GetProperty("Tone").GetString()));
        Assert.Equal("5 dodira", View(room, 15, p[2]).GetProperty("Reveal").GetProperty("Text").GetString());
    }

    [Fact]
    public void The_step_ends_as_soon_as_everybody_is_done_and_no_report_means_no_result()
    {
        var (room, p) = Play(Mini, [M("catch")]);
        room.Tick(At(4));
        room.Progress(p[0], 7, true, At(6));
        room.Progress(p[1], 9, true, At(6));
        p[2].ConnectionId = null; // Mia's phone is gone: nobody connected is left to wait for…
        room.Dropped(At(6));
        room.Tick(At(11)); // …after the grace period
        Assert.Equal(Phases.Reveal, room.Phase);
        Assert.Equal([250, 400, 0], p.Select(x => x.Score));
        var last = Lanes(room, 12).Last();
        Assert.Equal(("Mia", JsonValueKind.Null), (last.GetProperty("Name").GetString(), last.GetProperty("Place").ValueKind));
        Assert.Equal("Bez rezultata", View(room, 12, p[2]).GetProperty("Reveal").GetProperty("Title").GetString());
        Assert.Equal("9 pogodaka", View(room, 12, p[1]).GetProperty("Reveal").GetProperty("Text").GetString());
    }

    [Fact]
    public void Reaction_and_timing_keep_their_numbers_off_the_tv_and_the_lower_one_wins()
    {
        var (room, p) = Play(Mini, [M("reaction"), M("timing", target: 7)]);
        var delay = Input(room, p[0], 1).GetProperty("Delay").GetInt32();
        Assert.InRange(delay, 2000, 6000);
        Assert.Equal(delay, Input(room, p[2], 1).GetProperty("Delay").GetInt32()); // the same signal for everybody
        room.Tick(At(4));
        Assert.Equal(At(14), room.Deadline); // ten seconds, whatever the file says
        Assert.True(room.HidesProgress);
        room.Progress(p[0], 312, true, At(8));
        Assert.All(Lanes(room, 9), lane => Assert.Null(Value(lane)));
        Assert.True(Lanes(room, 9)[0].GetProperty("Done").GetBoolean());
        room.Progress(p[1], 9999, true, At(8)); // jumped the gun
        room.Progress(p[2], 280, true, At(8));

        Assert.Equal(Phases.Reveal, room.Phase);
        Assert.Equal([250, 0, 400], p.Select(x => x.Score));
        Assert.Equal(["Mia", "Ana", "Ivo"], Lanes(room, 9).Select(l => l.GetProperty("Name").GetString()));
        Assert.Equal("312 ms", View(room, 9, p[0]).GetProperty("Reveal").GetProperty("Text").GetString());
        Assert.Equal("prerano!", View(room, 9, p[1]).GetProperty("Reveal").GetProperty("Text").GetString());

        room.Next(At(10));
        Assert.Equal(7, Input(room, p[0], 10).GetProperty("Target").GetDouble());
        room.Tick(At(14));
        Assert.Equal(At(14 + 7 + 6), room.Deadline); // the target and six seconds more
        room.Progress(p[0], 120, true, At(22));
        room.Tick(At(27));
        Assert.Equal("pogreška 0,12 s", View(room, 28, p[0]).GetProperty("Reveal").GetProperty("Text").GetString());
    }

    [Fact]
    public void Games_that_need_motion_sensors_wait_for_every_phone_to_have_them()
    {
        var (without, p) = Play(Mini, [M("shake", seconds: 8), M("tap")]);
        Assert.Equal("tap", Input(without, p[0], 1).GetProperty("Kind").GetString()); // played as tapping instead, for the same time
        without.Tick(At(4));
        Assert.Equal(At(12), without.Deadline);

        for (var seed = 1; seed <= 8; seed++) // and where there is a choice, it is not picked at all
        {
            var game = GameOf(Mini, "m", M("still"), M("tap"), M("tilt"));
            var (room, q) = Play([game with { Def = game.Def with { DefaultQuestions = 1 } }], seed: seed);
            Assert.Equal("Igra tap", View(room, 1).GetProperty("Question").GetProperty("Prompt").GetString());
        }

        var all = new Room("TEST", [GameOf(Mini, "m", M("shake"))], new ScoringConfig(), random: new Random(1));
        foreach (var name in new[] { "Ana", "Ivo" })
        {
            var player = all.Join(name).Player!;
            player.ConnectionId = name;
            Assert.True(all.SetSensors(player, true));
            Assert.False(all.SetSensors(player, true)); // not news
        }
        all.SetSensors(all.Players[1], false);
        Assert.False(all.Start(At(0))); // nothing but motion games, and one phone cannot play them
        all.SetSensors(all.Players[1], true);
        Assert.True(all.Start(At(0)) && all.Next(At(0)));
        Assert.Equal("shake", Input(all, all.Players[0], 1).GetProperty("Kind").GetString());
        Assert.Equal(At(10), all.Deadline); // longer to read what to do, with the phone still to be picked up
    }

    [Fact]
    public void Bots_hand_in_a_number_of_their_own()
    {
        var room = new Room("TEST", [GameOf(Mini, "m", M("tap"))], new ScoringConfig(), random: new Random(1));
        var ana = room.Join("Ana").Player!;
        ana.ConnectionId = "conn-Ana";
        Assert.True(room.AddBot());
        Assert.True(room.Start(At(0)) && room.Next(At(0)));
        room.Tick(At(4));
        room.Tick(At(13));
        Assert.Equal("Play", room.Phase);
        Assert.True(Value(Lanes(room, 13)[1]) > 0);
        Assert.True(room.Progress(ana, 1, true, At(13.5)));
        Assert.Equal(Phases.Reveal, room.Phase);
        Assert.Equal(400, room.Players[1].Score);
    }

    static Round Game(string id) => GameOf(Choice, id, Q(new { id = $"{id}1", prompt = "?", answer = "B", options = new[] { "A", "B" } }));
    static Round Minis(params string[] kinds) =>
        GameOf(Mini, "mini", [.. kinds.Select(k => M(k))]) is var game ? game with { Def = game.Def with { Mode = "solo" } } : null!;

    /// <summary>Plays the one question of a quiz game and goes on to its table.</summary>
    static void PlayToTable(Room room, Player[] p, ref double t)
    {
        while (room.Phase == Phases.RoundIntro) room.Next(At(t));
        if (room.Phase == Phases.RoundPick) room.Tick(At(t += 30));
        while (room.Phase == Phases.RoundIntro) room.Next(At(t));
        Assert.Equal("Question", room.Phase);
        room.Submit(p[0], J(1), At(t));
        room.Submit(p[1], J(0), At(t));
        room.Next(At(t += 1));
    }

    [Fact]
    public void A_party_plays_a_mini_game_after_every_table_but_the_last()
    {
        var (room, p) = Play([Game("a"), Game("b"), Game("c"), Minis("tap", "reaction")], players: 2);
        var (t, kinds) = (0.0, new List<string>());
        for (var game = 0; game < 2; game++)
        {
            PlayToTable(room, p, ref t);
            Assert.Equal(Phases.Scoreboard, room.Phase);
            Assert.False(View(room, t).GetProperty("Round").GetProperty("Interlude").GetBoolean());
            var index = View(room, t).GetProperty("Round").GetProperty("GameIndex").GetInt32();

            room.Next(At(t)); // "Dalje" at the table: straight into the mini-game, no intro
            Assert.Equal("Ready", room.Phase);
            var round = View(room, t).GetProperty("Round");
            Assert.True(round.GetProperty("Interlude").GetBoolean());
            Assert.Equal(index, round.GetProperty("GameIndex").GetInt32()); // not one of the evening's games
            kinds.Add(Input(room, p[0], t).GetProperty("Kind").GetString()!);
            room.Tick(At(t += 4));
            var before = p[1].Score;
            room.Progress(p[1], 300, true, At(t += 1));
            room.Progress(p[0], 500, true, At(t));
            Assert.Equal(Phases.Reveal, room.Phase);
            Assert.True(p[1].Score > before); // its points count
            room.Next(At(t += 1)); // and on to where the table was heading
            Assert.True(room.Phase is Phases.RoundPick or Phases.RoundIntro, room.Phase);
        }
        Assert.Equal(["reaction", "tap"], kinds.Order()); // no kind twice before all have been

        PlayToTable(room, p, ref t);
        Assert.Equal(Phases.FinalResults, room.Phase); // nothing after the last game
    }

    [Fact]
    public void No_mini_game_when_it_is_switched_off_or_a_single_game_is_played()
    {
        Round[] library = [Game("a"), Game("b"), Minis("tap")];
        var (off, p) = Play(library, players: 2, config: new GameConfig(null) { Mini = false });
        var t = 0.0;
        PlayToTable(off, p, ref t);
        off.Next(At(t));
        Assert.Equal(Phases.RoundIntro, off.Phase);

        var single = new Room("TEST", library, new ScoringConfig());
        var q = new[] { "Ana", "Ivo" }.Select(name => single.Join(name).Player!).ToArray();
        foreach (var player in q) player.ConnectionId = player.Name;
        single.Configure(single.Config with { Mini = true });
        Assert.True(single.Play(["a"], At(0)));
        PlayToTable(single, q, ref t);
        single.Next(At(t));
        Assert.Equal(Phases.Lobby, single.Phase);
    }

    [Fact]
    public void Mini_ranks_come_from_appsettings_once()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(root!.FullName, "server", "appsettings.json"))) root = root.Parent;
        var section = new ConfigurationBuilder().AddJsonFile(Path.Combine(root.FullName, "server", "appsettings.json")).Build().GetSection("Scoring");
        Assert.Equal([400, 250, 150, 100], ScoringConfig.From(section).MiniRanks);
        Assert.Equal([400, 250, 150, 100], new ScoringConfig().MiniRanks);
    }
}
