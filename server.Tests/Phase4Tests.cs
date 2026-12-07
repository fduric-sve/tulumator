using System.Text.Json;
using Trivia.Content;
using Trivia.Game;
using static Trivia.Tests.Kit;

namespace Trivia.Tests;

/// <summary>Game-wide mechanics: jokers, last place picks, final wager, and the duel, elimination and higher/lower rounds.</summary>
public class Phase4Tests
{
    static readonly IRoundType Choice = new QuizRound("choice", requireOptions: true);

    static QuestionDef[] Questions(string prefix, int count, int options = 4) =>
        [.. Enumerable.Range(1, count).Select(i => Q(new { id = $"{prefix}{i}", prompt = $"{prefix}{i}?", answer = "B", options = new[] { "A", "B", "C", "D" }.Take(options).ToArray() }))];

    static JsonElement Me(Room room, Player player, double at = 1) => View(room, at, player);

    /// <summary>From Reveal to the first step of the next question.</summary>
    static void NextQuestion(Room room, double at)
    {
        Assert.Equal(Phases.Reveal, room.Phase);
        room.Next(At(at)); // next question (or its wager)
    }

    // ---- Jokers ----

    [Fact]
    public void Fifty_fifty_removes_two_wrong_options_for_that_player_only()
    {
        var (room, p) = Play([GameOf(Choice, "a", Questions("a", 2))], config: new GameConfig(null, Jokers: true));
        Assert.Equal("ready", Me(room, p[0]).GetProperty("Jokers").GetProperty("fifty").GetString());

        Assert.True(room.UseJoker(p[0], "fifty"));
        Assert.False(room.UseJoker(p[0], "fifty")); // once per game

        var removed = Me(room, p[0]).GetProperty("Input").GetProperty("Disabled").EnumerateArray().Select(d => d.GetInt32()).ToList();
        Assert.Equal(2, removed.Count);
        Assert.DoesNotContain(1, removed); // never the right answer
        Assert.False(Me(room, p[1]).GetProperty("Input").TryGetProperty("Disabled", out _));
        Assert.Equal(removed, Me(room, p[0], 5).GetProperty("Input").GetProperty("Disabled").EnumerateArray().Select(d => d.GetInt32())); // stable
        Assert.Equal("active", Me(room, p[0]).GetProperty("Jokers").GetProperty("fifty").GetString());

        Assert.NotNull(room.Submit(p[0], J(removed[0]), At(2)));
        Assert.Null(room.Submit(p[0], J(1), At(2)));
        Assert.False(room.UseJoker(p[0], "double")); // too late once you have answered

        room.Tick(At(20));
        NextQuestion(room, 21);
        Assert.Equal("used", Me(room, p[0], 22).GetProperty("Jokers").GetProperty("fifty").GetString());
    }

    [Fact]
    public void Double_doubles_your_points_and_steal_takes_a_fixed_amount_from_the_chosen_player()
    {
        var (room, p) = Play([GameOf(Choice, "a", Questions("a", 2))], config: new GameConfig(null, Jokers: true));

        Assert.True(room.UseJoker(p[0], "double"));
        room.Submit(p[0], J(1), At(0));
        room.Tick(At(20));
        Assert.Equal(2000, p[0].Score);
        Assert.Contains("double", View(room, 21).GetProperty("Players")[0].GetProperty("Jokers").EnumerateArray().Select(j => j.GetString()));

        NextQuestion(room, 100);
        Assert.False(room.UseJoker(p[2], "steal", p[2].Id)); // not from yourself
        Assert.True(room.UseJoker(p[2], "steal", p[0].Id));
        room.Submit(p[0], J(1), At(100));           // +1000, minus the 300 Mia takes
        room.Submit(p[2], J(0), At(100));           // wrong: only the loot
        room.Tick(At(120));

        Assert.Equal(2700, p[0].Score);
        Assert.Equal(300, p[2].Score);
    }

    [Fact]
    public void Jokers_need_the_option_a_suitable_question_and_are_refunded_on_skip()
    {
        var (off, p) = Play([GameOf(Choice, "a", Questions("a", 2))], config: new GameConfig(null, Jokers: false));
        Assert.False(off.UseJoker(p[0], "double"));
        Assert.Equal(JsonValueKind.Null, Me(off, p[0]).GetProperty("Jokers").ValueKind);

        var (room, q) = Play([GameOf(Choice, "a", Questions("a", 2, options: 2))], config: new GameConfig(null, Jokers: true));
        Assert.Equal("unavailable", Me(room, q[0]).GetProperty("Jokers").GetProperty("fifty").GetString());
        Assert.False(room.UseJoker(q[0], "fifty")); // true/false question: nothing to remove
        Assert.False(room.UseJoker(q[0], "nonsense"));

        Assert.True(room.UseJoker(q[0], "double"));
        room.Skip(At(1));
        Assert.Equal("ready", Me(room, q[0], 2).GetProperty("Jokers").GetProperty("double").GetString());
    }

    // ---- Final wager ----

    [Theory]
    [InlineData(1, 1000 + 1000 + 500)] // right: the stake comes back doubled
    [InlineData(0, 1000 - 500)]        // wrong: the stake is gone
    public void Final_wager_lets_players_stake_up_to_half_their_points(int lastAnswer, int expected)
    {
        var (room, p) = Play([GameOf(Choice, "a", Questions("a", 2))], config: new GameConfig(null, FinalWager: true));
        room.Submit(p[0], J(1), At(0));
        room.Tick(At(20));
        NextQuestion(room, 100);

        Assert.Equal(Phases.Wager, room.Phase);
        var input = Me(room, p[0], 101).GetProperty("Input");
        Assert.Equal("slider", input.GetProperty("Type").GetString());
        Assert.Equal(500, input.GetProperty("Max").GetDouble());
        Assert.Equal(JsonValueKind.Null, Me(room, p[1], 101).GetProperty("Input").ValueKind); // nothing to stake
        Assert.NotNull(room.Submit(p[0], J(600), At(101)));
        Assert.Null(room.Submit(p[0], J(500), At(102)));

        Assert.Equal("Question", room.Phase); // everyone who could has placed their stake
        room.Submit(p[0], J(lastAnswer), At(102));
        room.Tick(At(200));
        Assert.Equal(expected, p[0].Score);
        Assert.Equal(0, p[1].Score);
    }

    [Fact]
    public void Wager_is_skipped_when_nobody_has_points_and_times_out_to_no_stake()
    {
        var (broke, _) = Play([GameOf(Choice, "a", Questions("a", 1))], config: new GameConfig(null, FinalWager: true));
        Assert.Equal("Question", broke.Phase);

        var (room, p) = Play([GameOf(Choice, "a", Questions("a", 2))], config: new GameConfig(null, FinalWager: true));
        room.Submit(p[0], J(1), At(0));
        room.Tick(At(20));
        NextQuestion(room, 100);
        room.Tick(At(200)); // nobody stakes anything
        Assert.Equal("Question", room.Phase);
        room.Tick(At(300));
        Assert.Equal(1000, p[0].Score);
    }

    // ---- Elimination ----

    [Fact]
    public void Elimination_knocks_out_wrong_answers_pays_small_points_after_and_rewards_survivors()
    {
        var (room, p) = Play(new EliminationRound(), Questions("e", 3));

        room.Submit(p[0], J(1), At(0)); // right
        room.Submit(p[1], J(0), At(0)); // wrong: out
        room.Tick(At(20));              // Mia never answers: out
        Assert.Equal([1000, 0, 0], p.Select(x => x.Score));
        Assert.Contains("Ispadaju: Ivo, Mia", View(room, 21).GetProperty("Question").GetProperty("Note").GetString());

        NextQuestion(room, 100);
        Assert.Contains("U igri: Ana", View(room, 101).GetProperty("Question").GetProperty("Note").GetString());
        room.Submit(p[0], J(0), At(100)); // the last one standing misses: stays in
        room.Submit(p[1], J(1), At(100)); // out, but right: small points
        room.Tick(At(120));
        Assert.Equal([1000, 250, 0], p.Select(x => x.Score));
        Assert.Contains("Nitko ne ispada", View(room, 121).GetProperty("Question").GetProperty("Note").GetString());

        NextQuestion(room, 200);
        room.Submit(p[0], J(1), At(200));
        room.Tick(At(220));
        Assert.Equal([1000 + 1000 + 500, 250, 0], p.Select(x => x.Score)); // survivor bonus on the last question
    }

    // ---- Higher or lower ----

    [Fact]
    public void Higher_lower_pays_more_for_each_answer_in_a_row()
    {
        QuestionDef Pair(string id, int a, int b) => Q(new { id, prompt = "Broj stanovnika", a = "Zagreb", aValue = a, b = "Split", bValue = b });
        var (room, p) = Play(new HigherLowerRound(), [Pair("1", 10, 5), Pair("2", 5, 9), Pair("3", 5, 9)]);
        Assert.Contains("više ili niže?", View(room, 1).GetProperty("Question").GetProperty("Prompt").GetString());

        room.Submit(p[0], J(1), At(1)); // lower: right
        room.Submit(p[1], J(1), At(1));
        room.Tick(At(20));
        NextQuestion(room, 100);
        room.Submit(p[0], J(0), At(101)); // higher: right, second in a row
        room.Submit(p[1], J(1), At(101)); // wrong: streak over
        room.Tick(At(120));
        NextQuestion(room, 200);
        room.Submit(p[0], J(0), At(201));
        room.Submit(p[1], J(0), At(201));
        room.Tick(At(220));

        Assert.Equal(300 + 400 + 500 + 200, p[0].Score); // the third in a row also earns the streak bonus every game has
        Assert.Equal(300 + 0 + 300, p[1].Score);
        Assert.NotEmpty(new HigherLowerRound().Validate(Q(new { id = "x", prompt = "?", a = "A", b = "B", aValue = 1, bValue = 1 })));
    }

    // ---- Duel ----

    [Fact]
    public void Duel_pits_the_two_leaders_against_each_other_while_the_rest_bet()
    {
        var (room, p) = Play(new DuelRound(), Questions("d", 6), players: 4);

        Assert.Equal("Betting", room.Phase);
        Assert.Equal(JsonValueKind.Null, Me(room, p[0]).GetProperty("Input").ValueKind); // duelists do not bet
        Assert.Equal(["Ana", "Ivo"], Me(room, p[2]).GetProperty("Input").GetProperty("Options").EnumerateArray().Select(o => o.GetString()));
        room.Submit(p[2], J(0), At(1)); // Mia backs Ana
        room.Submit(p[3], J(1), At(1)); // Luka backs Ivo

        var t = 2;
        foreach (var (ana, ivo) in new[] { (1, 1), (1, 0), (0, 0) })
        {
            Assert.StartsWith("Q#", room.Phase);
            Assert.Equal("choice", Me(room, p[2], t).GetProperty("Input").GetProperty("Type").GetString()); // the others answer along
            room.Submit(p[0], J(ana), At(t));
            room.Submit(p[1], J(ivo), At(t));
            room.Submit(p[2], J(1), At(t)); // Mia: right every time
            room.Submit(p[3], J(0), At(t)); // Luka: wrong every time
            Assert.StartsWith("Show#", room.Phase);
            room.Next(At(t));
            t++;
        }

        Assert.Equal(Phases.Reveal, room.Phase);
        Assert.Equal([1000, 0, 300 + 3 * 100, 0], p.Select(x => x.Score)); // Mia: her bet, and 100 for each right answer
        Assert.Contains("Ana 2 : 1 Ivo", View(room, t).GetProperty("Question").GetProperty("Title").GetString());
        Assert.Contains("Pobjeda: Ana", View(room, t).GetProperty("Question").GetProperty("Prompt").GetString());
    }

    [Fact]
    public void Duel_with_two_players_has_no_betting_and_an_empty_duel_pays_nobody()
    {
        var (room, p) = Play(new DuelRound(), Questions("d", 3), players: 2);
        Assert.Equal("Q#0", room.Phase);
        for (var i = 0; i < 3; i++)
        {
            room.Tick(At(100 + i * 100)); // nobody answers
            room.Next(At(100 + i * 100));
        }
        Assert.Equal(Phases.Reveal, room.Phase);
        Assert.Equal([0, 0], p.Select(x => x.Score));
        Assert.Equal(2, new DuelRound().MaxQuestions(GameOf(new DuelRound(), "d", Questions("d", 6)).Def));
    }
}
