using System.Text.Json;
using Trivia.Content;
using Trivia.Game;
using static Trivia.Tests.Kit;

namespace Trivia.Tests;

/// <summary>Games one after another with the table after each, picks by last place, bets and the shop, "Dalje" on the phone, and the ordering game.</summary>
public class CategoryTests
{
    static readonly IRoundType Choice = new QuizRound("choice", requireOptions: true);

    static QuestionDef[] Questions(string prefix, int count) =>
        [.. Enumerable.Range(1, count).Select(i => Q(new { id = $"{prefix}{i}", prompt = $"{prefix}{i}?", answer = "B", options = new[] { "A", "B", "C", "D" } }))];

    static Round[] ThreeCategories(int questions = 2) =>
    [
        GameOf(Choice, "a", Questions("a", questions)).In("Geografija"),
        GameOf(Choice, "b", Questions("b", questions)).In("Film i glazba"),
        GameOf(Choice, "c", Questions("c", questions)).In("Sport"),
    ];

    static Room NewRoom(Round[] library, GameConfig? config = null, int seed = 1)
    {
        var room = new Room("TEST", library, new ScoringConfig(), random: new Random(seed));
        if (config != null) Assert.True(room.Configure(config with { Playlist = config.Playlist ?? room.Config.Playlist }));
        return room;
    }

    static Player Joined(Room room, string name)
    {
        var player = room.Join(name).Player!;
        player.ConnectionId = $"conn-{name}";
        return player;
    }

    /// <summary>Plays to the end; the first player answers B (correct) the moment a question opens. Returns the phases seen.</summary>
    static List<string> PlayOut(Room room, Action<double>? onPhase = null)
    {
        var seen = new List<string> { room.Phase };
        var last = At(0);
        for (var t = 1; room.Phase != Phases.FinalResults; t++)
        {
            Assert.True(t < 200, "state machine does not terminate");
            var now = At(t * 100);
            if (room.Phase == "Question") Assert.Null(room.Submit(room.Players[0], J(1), last)); // the only player: this ends the step
            else if (room.Deadline != null) room.Tick(now);
            else room.Next(now);
            last = now;
            seen.Add(room.Phase);
            onPhase?.Invoke(t * 100);
        }
        return seen;
    }

    // ---- one game after another, the table after each, last place picks the next ----

    [Fact]
    public void A_party_can_set_how_many_questions_every_game_has()
    {
        var room = NewRoom(ThreeCategories(4));
        Joined(room, "Ana");
        Assert.True(room.Play(["a", "b"], At(0), rounds: 1));
        Assert.Equal(["RoundIntro", "Question", "Reveal", "Scoreboard", "RoundIntro", "Question", "Reveal", "FinalResults"], PlayOut(room));
    }

    [Fact]
    public void Every_game_ends_with_the_table_and_last_place_picks_the_next_one()
    {
        var room = NewRoom(ThreeCategories());
        Joined(room, "Ana");
        Assert.True(room.Start(At(0)));

        Assert.Equal(
        [
            "RoundIntro", "Question", "Reveal", "Question", "Reveal", "Scoreboard", // the first game is the first one picked
            "RoundPick", "RoundIntro", "Question", "Reveal", "Question", "Reveal", "Scoreboard",
            "RoundIntro", "Question", "Reveal", "Question", "Reveal", "FinalResults", // one game left: nothing to pick
        ], PlayOut(room));
    }

    [Fact]
    public void Scoreboard_gains_cover_the_whole_game()
    {
        var room = NewRoom(ThreeCategories());
        Joined(room, "Ana");
        room.Start(At(0));
        var boards = new List<(int Gain, int Score)>();
        PlayOut(room, t =>
        {
            if (room.Phase is not (Phases.Scoreboard or Phases.FinalResults)) return;
            var ana = View(room, t).GetProperty("Players")[0];
            boards.Add((ana.GetProperty("Gain").GetInt32(), ana.GetProperty("Score").GetInt32()));
        });

        // From the third right answer in a row each one brings 200 more, and Ana (alone, so also last) picked game two
        // herself and plays it for 1.2 times the points. The last game is not picked by anybody: it is the only one left.
        Assert.Equal([(2000, 2000), (2880, 4880), (2400, 7280)], boards);
    }

    [Fact]
    public void Any_game_can_be_played_alone_and_the_menu_lists_them_all_by_shelf()
    {
        var room = NewRoom(ThreeCategories());
        Joined(room, "Ana");
        var menu = View(room, 0).GetProperty("Menu").EnumerateArray().Select(g => (g.GetProperty("Id").GetString(), g.GetProperty("Group").GetString())).ToList();
        Assert.Equal([("b", "Film i glazba"), ("a", "Geografija"), ("c", "Sport")], menu);

        // One game from the menu ends at its table and goes back to the menu; the points stay for the next game.
        var ana = room.Players[0];
        Assert.True(room.Play(["c"], At(0)));
        var seen = new List<string>();
        for (var t = 1; room.Phase != Phases.Lobby; t++)
        {
            Assert.True(t < 50, "does not come back to the menu");
            seen.Add(room.Phase);
            if (room.Phase == "Question") Assert.Null(room.Submit(ana, J(1), At(t * 100 - 100)));
            else room.Next(At(t * 100));
        }
        Assert.Equal(["RoundIntro", "Question", "Reveal", "Question", "Reveal", "Scoreboard"], seen);
        Assert.Equal(2000, ana.Score);

        Assert.True(room.Play(["a"], At(5000)));
        Assert.Equal(2000, ana.Score); // another single game: still there
        room.Reset();
        Assert.True(room.Play(["a", "b"], At(6000)));
        Assert.Equal(0, ana.Score); // a party starts from zero
    }

    [Fact]
    public void A_party_gives_last_place_a_challenge_and_more_points_in_the_game_they_pick()
    {
        var (room, p) = Play(ThreeCategories(1));
        room.Submit(p[0], J(1), At(0));
        room.Submit(p[1], J(1), At(5));
        room.Tick(At(20)); // Mia scores nothing and is last
        room.Next(At(21));
        Assert.Equal(Phases.Scoreboard, room.Phase);
        var dare = View(room, 22).GetProperty("Challenge");
        Assert.Equal("Mia", dare.GetProperty("Player").GetString());
        Assert.True(View(room, 22, p[2]).GetProperty("Challenge").GetProperty("Mine").GetBoolean());

        room.Next(At(22));
        Assert.Null(room.Submit(p[2], J(0), At(23))); // Mia picks
        Assert.Equal("Mia", View(room, 24).GetProperty("Round").GetProperty("Booster").GetString());
        room.Next(At(24));
        room.Submit(p[2], J(1), At(24)); // right, at full speed
        room.Submit(p[0], J(1), At(24));
        room.Tick(At(50));
        Assert.Equal(1200, p[2].Score); // the second game of the evening: times 1.2
        Assert.Equal(2000, p[0].Score); // 1000 + 1000, not multiplied
    }

    [Fact]
    public void A_full_room_takes_spectators_who_cheer_for_a_player()
    {
        var room = NewRoom(ThreeCategories());
        for (var i = 0; i < Room.MaxPlayers; i++) Joined(room, $"Igrač {i}");
        Assert.Null(room.Join("Deveti").Player);
        var fan = room.JoinAudience("Deveti").Spectator!;
        fan.ConnectionId = "conn-fan";

        Assert.True(room.Play(["a"], At(0)));
        room.Next(At(0));
        Assert.True(room.Cheer(fan, room.Players[0].Id));
        Assert.False(room.Cheer(fan, room.Players[1].Id)); // one pick per question
        Assert.Equal(1, View(room, 1).GetProperty("Players")[0].GetProperty("Fans").GetInt32());
        room.Submit(room.Players[0], J(1), At(1));
        room.Tick(At(30));

        Assert.Equal(100, fan.Score);
        var view = JsonDocument.Parse(JsonSerializer.Serialize(room.AudienceSnapshot(At(31), fan))).RootElement;
        Assert.Equal("audience", view.GetProperty("Role").GetString());
    }

    [Fact]
    public void Last_place_picks_the_next_game_from_those_still_to_come()
    {
        var (room, p) = Play(ThreeCategories(1));
        room.Submit(p[0], J(1), At(0));
        room.Submit(p[1], J(1), At(5));
        room.Tick(At(20)); // Mia scores nothing and is last
        room.Next(At(21)); // Scoreboard
        room.Next(At(22));

        Assert.Equal(Phases.RoundPick, room.Phase);
        Assert.Contains("Mia", View(room, 23).GetProperty("Question").GetProperty("Prompt").GetString());
        Assert.Equal(JsonValueKind.Null, View(room, 23, p[0]).GetProperty("Input").ValueKind);
        var offers = View(room, 23, p[2]).GetProperty("Input").GetProperty("Options").EnumerateArray().Select(o => o.GetString()).ToList();
        Assert.Equal(2, offers.Count);
        Assert.NotNull(room.Submit(p[0], J(1), At(23)));

        Assert.Null(room.Submit(p[2], J(1), At(24)));
        Assert.Equal(Phases.RoundIntro, room.Phase);
        Assert.Equal(offers[1], View(room, 25).GetProperty("Round").GetProperty("Title").GetString());
    }

    [Fact]
    public void An_unanswered_pick_falls_back_to_the_first_offer()
    {
        var (room, p) = Play(ThreeCategories(1));
        room.Tick(At(20));
        room.Next(At(21));
        room.Next(At(22));
        Assert.Equal(Phases.RoundPick, room.Phase);
        var first = View(room, 23, p[2]).GetProperty("Input").GetProperty("Options")[0].GetString();

        room.Tick(At(100));

        Assert.Equal(Phases.RoundIntro, room.Phase);
        Assert.Equal(first, View(room, 102).GetProperty("Round").GetProperty("Title").GetString());
    }

    // ---- points at the centre: bets and the shop ----

    [Fact]
    public void A_bet_on_another_player_pays_or_costs_at_the_reveal()
    {
        var (room, p) = Play([GameOf(Choice, "a", Questions("a", 2))]);
        Assert.False(room.Bet(p[0], p[0].Id, true)); // not on yourself
        Assert.True(room.Bet(p[2], p[0].Id, false)); // Mia: Ana gets it wrong
        Assert.True(room.Bet(p[1], p[0].Id, true)); // Ivo: Ana gets it right
        Assert.False(room.Bet(p[1], p[2].Id, true)); // one bet per question
        Assert.Contains("bet", View(room, 1).GetProperty("Players")[1].GetProperty("Jokers").EnumerateArray().Select(j => j.GetString()));

        room.Submit(p[0], J(1), At(0)); // Ana is right, at full speed
        room.Tick(At(20));

        Assert.Equal(Phases.Reveal, room.Phase);
        Assert.Equal([1000, 100, -200], p.Select(x => x.Score)); // "right" on the leader is the safe bet and pays least
    }

    [Fact]
    public void A_used_superpower_can_be_bought_back_between_questions()
    {
        var (room, p) = Play([GameOf(Choice, "a", Questions("a", 2))]);
        Assert.True(room.UseJoker(p[0], "double"));
        Assert.False(room.Buy(p[0], "double")); // the shop is closed while the clock runs
        room.Submit(p[0], J(1), At(0));
        room.Tick(At(20));
        Assert.Equal(2000, p[0].Score);

        Assert.Equal(500, View(room, 21, p[0]).GetProperty("Shop").GetProperty("double").GetInt32());
        Assert.False(room.Buy(p[1], "double")); // Ivo still has his
        Assert.True(room.Buy(p[0], "double"));
        Assert.Equal(1500, p[0].Score);
        Assert.False(room.Buy(p[0], "double")); // one of each at a time

        room.Next(At(22));
        Assert.True(room.UseJoker(p[0], "double"));
    }

    // ---- "Dalje" on the phone ----

    [Fact]
    public void The_first_connected_player_can_start_and_move_the_game_on_from_the_phone()
    {
        var room = NewRoom([GameOf(Choice, "a", Questions("a", 2))]);
        var ana = Joined(room, "Ana");
        var ivo = Joined(room, "Ivo");
        string? Button(Player player, double at) => View(room, at, player).GetProperty("Next").GetString();

        Assert.Null(Button(ana, 0)); // in the menu the leader's phone lists the games instead
        Assert.Null(Button(ivo, 0));
        Assert.True(View(room, 0).GetProperty("Players")[0].GetProperty("Leader").GetBoolean());
        Assert.False(room.PlayerNext(ivo, At(0)));
        Assert.Equal(Phases.Lobby, room.Phase);

        Assert.False(room.PlayerNext(ana, At(0))); // the menu is where a game starts, not this button
        Assert.True(room.Start(At(0)));
        Assert.Equal(Phases.RoundIntro, room.Phase);
        Assert.Equal("Dalje", Button(ana, 1));
        Assert.True(room.PlayerNext(ana, At(1)));
        Assert.Equal("Question", room.Phase);

        Assert.Null(Button(ana, 2)); // a timer is running: nothing to press
        Assert.False(room.PlayerNext(ana, At(2)));
        Assert.Equal("Question", room.Phase);

        room.Tick(At(30));
        Assert.Equal(Phases.Reveal, room.Phase);
        ana.ConnectionId = null; // Ana's phone drops out: the next player takes over
        Assert.Equal("Dalje", Button(ivo, 31));
        Assert.True(room.PlayerNext(ivo, At(31)));
        Assert.Equal("Question", room.Phase);
    }

    [Fact]
    public void The_phone_cannot_wipe_the_final_results()
    {
        var (room, p) = Play(Choice, Questions("a", 1), players: 1);
        room.Tick(At(30));
        room.Next(At(31));
        Assert.Equal(Phases.FinalResults, room.Phase);

        Assert.False(room.PlayerNext(p[0], At(32)));
        Assert.Equal(JsonValueKind.Null, View(room, 32, p[0]).GetProperty("Next").ValueKind);
    }

    // ---- ordering game ----

    static readonly QuestionDef Sorted = Q(new { id = "o1", prompt = "Od najstarijeg", items = new[] { "Prvi", "Drugi", "Treći", "Četvrti" }, values = new[] { "1", "2", "3", "4" } });

    /// <summary>The phone positions to tap so the items come out in the given order.</summary>
    static JsonElement Tap(Room room, Player player, params string[] order)
    {
        var options = View(room, 1, player).GetProperty("Input").GetProperty("Options").EnumerateArray().Select(o => o.GetString()!).ToList();
        return J(order.Select(item => options.IndexOf(item)).ToArray());
    }

    [Fact]
    public void Order_scores_by_how_many_items_are_in_place()
    {
        var (room, p) = Play(new OrderRound(), [Sorted]);
        var input = View(room, 1, p[0]).GetProperty("Input");
        Assert.Equal("order", input.GetProperty("Type").GetString());
        var shown = input.GetProperty("Options").EnumerateArray().Select(o => o.GetString()).ToList();
        Assert.NotEqual(["Prvi", "Drugi", "Treći", "Četvrti"], shown); // never handed over already sorted
        Assert.DoesNotContain("\"1\"", View(room, 1).GetRawText()); // the values stay hidden until the reveal

        Assert.NotNull(room.Submit(p[0], J(new[] { 0, 1, 2 }), At(0))); // not all of them
        Assert.NotNull(room.Submit(p[0], J(new[] { 0, 0, 1, 2 }), At(0))); // one twice
        Assert.Null(room.Submit(p[0], Tap(room, p[0], "Prvi", "Drugi", "Treći", "Četvrti"), At(0)));
        Assert.Null(room.Submit(p[1], Tap(room, p[1], "Prvi", "Drugi", "Četvrti", "Treći"), At(0)));
        Assert.Null(room.Submit(p[2], Tap(room, p[2], "Četvrti", "Prvi", "Drugi", "Treći"), At(0)));

        Assert.Equal(Phases.Reveal, room.Phase);
        Assert.Equal([1000, 500, 0], p.Select(x => x.Score));
        var options = View(room, 2).GetProperty("Question").GetProperty("Options");
        Assert.Equal(["Prvi", "Drugi", "Treći", "Četvrti"], options.EnumerateArray().Select(o => o.GetProperty("Text").GetString()));
        Assert.Equal("3", options[2].GetProperty("Note").GetString());
        Assert.Equal("Sve na mjestu!", View(room, 2, p[0]).GetProperty("Reveal").GetProperty("Title").GetString());
    }

    [Fact]
    public void Order_content_needs_three_to_six_distinct_items()
    {
        var order = new OrderRound();
        Assert.Empty(order.Validate(Sorted));
        Assert.NotEmpty(order.Validate(Q(new { id = "x", prompt = "p", items = new[] { "A", "B" } })));
        Assert.NotEmpty(order.Validate(Q(new { id = "x", prompt = "p", items = new[] { "A", "B", "A" } })));
        Assert.NotEmpty(order.Validate(Q(new { id = "x", prompt = "p", items = new[] { "A", "B", "C" }, values = new[] { "1" } })));
    }
}
