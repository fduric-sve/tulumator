using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Trivia.Content;
using Trivia.Game;
using static Trivia.Tests.Kit;

namespace Trivia.Tests;

/// <summary>One test per fix that came out of the review of the mini-games.</summary>
public class ReviewFixTests
{
    static readonly QuizRound Choice = new("choice", requireOptions: true);
    static readonly QuizRound TextGuess = new("text-guess");

    static QuestionDef[] Questions(string prefix, int count, int options = 4) =>
        [.. Enumerable.Range(1, count).Select(i => Q(new { id = $"{prefix}{i}", prompt = $"{prefix}{i}?", answer = "B", options = new[] { "A", "B", "C", "D" }.Take(options).ToArray() }))];

    static QuestionDef[] Words(int count) => [.. Enumerable.Range(1, count).Select(i => Q(new { id = $"w{i}", prompt = "Mjesto", answer = $"Riječ{(char)('a' + i)}" }))];

    /// <summary>A room still in the menu, so teams and connections can be set before the game starts.</summary>
    static (Room Room, Player[] Players) Lobby(IRoundType type, QuestionDef[] questions, int players)
    {
        var room = new Room("TEST", [GameOf(type, "g", questions)], new ScoringConfig(), random: new Random(1));
        var joined = new[] { "Ana", "Ivo", "Mia", "Luka", "Ema", "Jan" }.Take(players).Select(name =>
        {
            var player = room.Join(name).Player!;
            player.ConnectionId = $"conn-{name}";
            return player;
        }).ToArray();
        Assert.True(room.Configure(room.Config with { Jokers = true }));
        return (room, joined);
    }

    static void Begin(Room room)
    {
        Assert.True(room.Start(At(0)));
        while (room.Phase == Phases.RoundIntro) Assert.True(room.Next(At(0)));
    }

    static JsonElement Host(Room room, double at) => View(room, at).GetProperty("Question");
    static JsonElement Input(Room room, Player player, double at) => View(room, at, player).GetProperty("Input");
    static int Streak(Room room, Player player, double at) =>
        View(room, at).GetProperty("Players").EnumerateArray().Single(x => x.GetProperty("Id").GetString() == player.Id).GetProperty("Streak").GetInt32();

    // ---- A1 ----

    [Fact]
    public void Scoring_from_the_real_appsettings_has_six_proximity_ranks_not_twelve()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(root!.FullName, "server", "appsettings.json"))) root = root.Parent;
        var section = new ConfigurationBuilder().AddJsonFile(Path.Combine(root.FullName, "server", "appsettings.json")).Build().GetSection("Scoring");

        Assert.Equal(new ScoringConfig().ProximityRanks, ScoringConfig.From(section).ProximityRanks);
        Assert.Equal(6, new ScoringConfig().ProximityRanks.Length);
        // The file tunes the values: its ranks replace the defaults.
        var tuned = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ProximityRanks:0"] = "900", ["Correct"] = "400" }).Build();
        Assert.Equal([900], ScoringConfig.From(tuned).ProximityRanks);
        Assert.Equal(400, ScoringConfig.From(tuned).Correct);
    }

    // ---- A2, A3 ----

    [Fact]
    public void List_takes_an_exact_spelling_before_a_near_one()
    {
        var (room, p) = Play(new ListRound(), [Q(new { id = "l", prompt = "Države", items = new[] { "Australija", "Austrija" } })]);
        Assert.Null(room.Submit(p[0], J("Austrija"), At(1)));
        Assert.Null(room.Submit(p[0], J("Australija"), At(2))); // not "already have it"
        room.Tick(At(30));
        Assert.Equal(200, p[0].Score);
    }

    [Theory]
    [InlineData("Pairz", "Pariz", true)]              // two neighbours swapped: one slip
    [InlineData("Irak", "Iran", false)]               // four letters: exact
    [InlineData("Australija", "Austrija", false)]     // eight letters: one slip, not two
    [InlineData("Australja", "Australija", true)]
    [InlineData("Beatles", "The Beatles", true)]      // a leading article does not matter
    [InlineData("the godfather", "Godfather", true)]
    [InlineData("Koreja", "Sjeverna Koreja", false)]  // but part of a name is not the name
    public void Text_match_forgives_slips_but_not_another_answer(string input, string answer, bool expected) =>
        Assert.Equal(expected, TextMatch.Matches(input, [answer]));

    // ---- A4 ----

    [Fact]
    public void Majority_pays_only_a_strict_plurality()
    {
        var q = Q(new { id = "m", prompt = "Radije?", options = new[] { "More", "Planine" } });
        var (split, a) = Play(new MajorityRound(), [q], players: 2);
        split.Submit(a[0], J(0), At(1));
        split.Submit(a[1], J(1), At(1));
        Assert.Equal(Phases.Reveal, split.Phase);
        Assert.Equal([0, 0], a.Select(x => x.Score));

        var (room, p) = Play(new MajorityRound(), [q]);
        room.Submit(p[0], J(0), At(1));
        room.Submit(p[1], J(0), At(1));
        room.Submit(p[2], J(1), At(1));
        Assert.Equal([500, 500, 0], p.Select(x => x.Score));
    }

    // ---- A5, A14, A17 (codes) ----

    [Fact]
    public void Codes_counts_a_found_word_once_skips_a_disconnected_giver_and_refuses_digits()
    {
        var (room, p) = Lobby(new CodesRound(), Words(12), 5);
        foreach (var (player, team) in p.Zip([0, 0, 0, 1, 1])) Assert.True(room.SetTeam(player, team));
        p[3].ConnectionId = null; // team B's first player is away: Ema gives its clue
        Begin(room);

        Assert.Equal("Clue", room.Phase);
        Assert.Equal(JsonValueKind.Null, Input(room, p[3], 1).ValueKind);
        Assert.Equal("text", Input(room, p[4], 1).GetProperty("Type").GetString());
        Assert.Equal("Trag ne smije sadržavati brojke.", room.Submit(p[0], J("2-7-11"), At(1)));
        var mine = Input(room, p[0], 1).GetProperty("Label").GetString()!.Split(": ")[1].Split(". ")[0].Split(", ");
        Assert.Null(room.Submit(p[0], J("veza"), At(1)));
        Assert.Null(room.Submit(p[4], J("trag"), At(1)));

        var board = Input(room, p[1], 2).GetProperty("Options").EnumerateArray().Select(o => o.GetString()!).ToList();
        for (var k = 0; k < 3; k++)
        {
            Assert.Equal($"Pick#{k}", room.Phase);
            // Both guessers of the team of three find the same word.
            Assert.Null(room.Submit(p[1], J(board.IndexOf(mine[k])), At(2 + k)));
            Assert.Null(room.Submit(p[2], J(board.IndexOf(mine[k])), At(2 + k)));
        }
        Assert.Equal(Phases.Reveal, room.Phase);
        Assert.Equal([600, 600, 600], p.Take(3).Select(x => x.Score)); // three words, not six hits
    }

    [Fact]
    public void Explain_passes_over_a_teammate_who_is_not_connected()
    {
        var (room, p) = Lobby(new ExplainRound(), Words(6), 4);
        foreach (var (player, team) in p.Zip([0, 0, 1, 1])) room.SetTeam(player, team);
        p[0].ConnectionId = null;
        Begin(room);
        Assert.Equal("Ready#0", room.Phase);
        Assert.StartsWith("Ivo ", Host(room, 1).GetProperty("Prompt").GetString());
    }

    [Fact]
    public void Scale_refuses_a_clue_with_a_number_in_it()
    {
        var (room, p) = Play(new ScaleRound(), [Q(new { id = "s", left = "Hladno", right = "Vruće" })]);
        Assert.Equal("Trag ne smije sadržavati brojke.", room.Submit(p[0], J("oko 73"), At(1)));
        Assert.Null(room.Submit(p[0], J("mlaka juha"), At(1)));
    }

    // ---- A6, A7, A13 (duel) ----

    [Fact]
    public void Duel_splits_the_prize_only_when_both_got_something_right()
    {
        var (room, p) = Play(new DuelRound(), Questions("d", 3), players: 2);
        for (var i = 0; i < 3; i++)
        {
            room.Submit(p[0], J(1), At(i * 10 + 1)); // both right, equally fast
            room.Submit(p[1], J(1), At(i * 10 + 1));
            room.Next(At(i * 10 + 1));
        }
        Assert.Equal(Phases.Reveal, room.Phase);
        Assert.Equal([500, 500], p.Select(x => x.Score));
    }

    [Fact]
    public void Duel_is_fought_by_connected_players_and_never_repeats_a_question_in_one_game()
    {
        var (room, p) = Lobby(new DuelRound(), Questions("d", 6), 3);
        p[0].ConnectionId = null; // first in line for the duel, but not in the room
        Begin(room);
        Assert.Equal("Betting", room.Phase);
        Assert.Contains("Ivo", Host(room, 1).GetProperty("Title").GetString());
        Assert.Contains("Mia", Host(room, 1).GetProperty("Title").GetString());

        var asked = new List<string>();
        for (var t = 100; room.Phase != Phases.Scoreboard && room.Phase != Phases.Lobby && room.Phase != Phases.FinalResults; t += 100)
        {
            Assert.True(t < 5000, "the game never ends");
            if (room.Phase.StartsWith("Q#")) asked.Add(Host(room, t).GetProperty("Prompt").GetString()!);
            if (room.Deadline != null) room.Tick(At(t));
            else room.Next(At(t));
        }
        Assert.Equal(6, asked.Count);
        Assert.Equal(6, asked.Distinct().Count());
    }

    // ---- A7, A17, author's bonus (describe badly) ----

    static QuestionDef[] Films(int count) => [.. Enumerable.Range(0, count).Select(i => Q(new { id = $"f{i}", answer = $"Film {(char)('A' + i)}" }))];

    static string Title(Room room, Player player, double at) => Input(room, player, at).GetProperty("Label").GetString()!.Split(": ")[1];

    [Fact]
    public void Describe_badly_deals_new_titles_on_every_question()
    {
        var (room, p) = Play(new DescribeRound(), Films(16));
        var first = p.Select(x => Title(room, x, 1)).ToList();
        room.Tick(At(30)); // nobody writes: straight to the reveal
        Assert.Equal(Phases.Reveal, room.Phase);
        room.Next(At(31));
        Assert.Equal("Collecting", room.Phase);
        var second = p.Select(x => Title(room, x, 32)).ToList();
        Assert.Empty(first.Intersect(second));
    }

    [Fact]
    public void Describe_badly_refuses_the_title_itself_and_pays_the_author_only_for_a_mixed_result()
    {
        var (room, p) = Play(new DescribeRound(), Films(8));
        var title = Title(room, p[0], 1);
        Assert.Equal("Opis ne smije sadržavati naslov.", room.Submit(p[0], J($"To je {title.ToLowerInvariant()}!"), At(1)));
        Assert.Null(room.Submit(p[0], J("Nešto se događa"), At(1)));
        room.Tick(At(30));

        Assert.Equal("Guess#0", room.Phase);
        room.Submit(p[1], J(title), At(31));
        room.Submit(p[2], J("nemam pojma"), At(31));
        room.Next(At(32));
        Assert.Equal(Phases.Reveal, room.Phase);
        Assert.Equal(300, p[0].Score); // one of two got it
    }

    // ---- Whose answer ----

    [Fact]
    public void Whose_answer_names_the_authors_only_in_the_summary()
    {
        var (room, p) = Play(new WhoseAnswerRound(), [Q(new { id = "wa", prompt = "Najgora navika?" })]);
        room.Submit(p[0], J("Grickam nokte"), At(1));
        room.Submit(p[1], J("Kasnim"), At(1));
        room.Submit(p[2], J("Hrčem"), At(1));

        for (var i = 0; i < 3; i++)
        {
            Assert.Equal($"Guess#{i}", room.Phase); // no "Show" step between the guesses
            Assert.DoesNotContain("\"correct\"", View(room, 2 + i).GetRawText());
            room.Tick(At(100 * (i + 1)));
        }
        Assert.Equal(Phases.Reveal, room.Phase);
        var answers = Host(room, 400).GetProperty("Answers").EnumerateArray().ToList();
        Assert.Equal(3, answers.Count);
        Assert.All(answers, a => Assert.Equal("nitko nije pogodio", a.GetProperty("Note").GetString()));
        Assert.All(answers, a => Assert.Equal(1, a.GetProperty("Players").GetArrayLength()));
    }

    // ---- A8, MinPlayers ----

    public static TheoryData<IRoundType, int> Minimums => new()
    {
        { new BluffRound(), 3 }, { new WhoOfUsRound(), 3 }, { new WhoseAnswerRound(), 3 },
        { new HerdRound(), 2 }, { new DrawRound(), 2 }, { new DuelRound(), 2 },
    };

    [Theory]
    [MemberData(nameof(Minimums))]
    public void Games_that_need_company_do_not_start_or_show_in_the_menu_without_it(IRoundType type, int needed)
    {
        var questions = Questions("q", 3);
        var (few, _) = Lobby(type, questions, needed - 1);
        Assert.Empty(View(few, 0).GetProperty("Menu").EnumerateArray());
        Assert.False(few.Start(At(0)));
        var (enough, _) = Lobby(type, questions, needed);
        Assert.Single(View(enough, 0).GetProperty("Menu").EnumerateArray());
        Assert.True(enough.Start(At(0)));
    }

    [Fact]
    public void Bluff_counts_as_right_only_for_whoever_picked_the_truth()
    {
        var (room, p) = Play(new BluffRound(), [Q(new { id = "b", prompt = "Strah od dugih riječi?", answer = "Istina" })]);
        room.Submit(p[0], J("laž jedan"), At(1));
        room.Submit(p[1], J("laž dva"), At(1));
        room.Tick(At(30));
        Assert.Equal("Voting", room.Phase);
        int Index(Player voter, string text) =>
            Input(room, voter, 31).GetProperty("Options").EnumerateArray().Select(o => o.GetString()).ToList().IndexOf(text);
        room.Submit(p[0], J(Index(p[0], "LAŽ DVA")), At(31));
        room.Submit(p[1], J(Index(p[1], "LAŽ JEDAN")), At(31)); // Ana fooled Ivo…
        room.Submit(p[2], J(Index(p[2], "ISTINA")), At(31));

        Assert.Equal(Phases.Reveal, room.Phase);
        Assert.Equal(500, p[0].Score);
        Assert.Equal(0, Streak(room, p[0], 32)); // …but picked a lie herself
        Assert.Equal(1, Streak(room, p[2], 32));
    }

    // ---- A9 ----

    [Fact]
    public void No_bets_and_no_final_wager_where_nobody_can_be_wrong()
    {
        var list = GameOf(new ListRound(), "l", Q(new { id = "l1", prompt = "?", items = new[] { "Jedan" } }), Q(new { id = "l2", prompt = "?", items = new[] { "Dva" } }));
        var (room, p) = Play([list with { Def = list.Def with { DefaultQuestions = 2 } }], config: new GameConfig(null, FinalWager: true));
        Assert.False(room.Bet(p[1], p[0].Id, true));
        Assert.Equal(JsonValueKind.Null, View(room, 1, p[1]).GetProperty("CanBet").ValueKind);
        room.Submit(p[0], J("jedan"), At(1));
        room.Tick(At(30));
        Assert.Equal(100, p[0].Score); // something to wager with
        room.Next(At(31));
        Assert.Equal("Listing", room.Phase); // the last question, and no wager before it

        Assert.False(((IRoundType)new WhoOfUsRound()).Streaks);
        Assert.False(((IRoundType)new CaptionRound()).Streaks);
    }

    // ---- A10 ----

    [Fact]
    public void Superpowers_are_for_the_first_step_only()
    {
        var (room, p) = Play(new BluffRound(), [Q(new { id = "b", prompt = "?", answer = "Istina" })]);
        Assert.Equal("ready", View(room, 1, p[0]).GetProperty("Jokers").GetProperty("double").GetString());
        foreach (var player in p) room.Submit(player, J($"laž {player.Name}"), At(1));
        Assert.Equal("Voting", room.Phase);
        Assert.False(room.UseJoker(p[0], "double"));
        Assert.False(room.UseJoker(p[0], "steal", p[1].Id));
        Assert.Equal("unavailable", View(room, 2, p[0]).GetProperty("Jokers").GetProperty("double").GetString());
    }

    [Fact]
    public void Superpowers_in_a_step_with_many_answers_are_for_its_first_half()
    {
        var (room, p) = Play(new ListRound(), [Q(new { id = "l", prompt = "?", items = new[] { "Jedan" } })]); // 20 seconds
        Assert.False(room.UseJoker(p[0], "double", now: At(11)));
        Assert.Equal("unavailable", View(room, 11, p[0]).GetProperty("Jokers").GetProperty("double").GetString());
        Assert.True(room.UseJoker(p[1], "double", now: At(9)));
    }

    // ---- A11 ----

    [Fact]
    public void Rank_keeps_the_orders_sent_before_somebody_joined()
    {
        var (room, p) = Play(new RankRound(), [Q(new { id = "r", prompt = "Tko bi najdulje preživio?" })]);
        Assert.Null(room.Submit(p[0], J(new[] { 0, 1, 2 }), At(1)));
        Assert.NotNull(room.Join("Luka").Player); // walks in halfway through
        Assert.Null(room.Submit(p[1], J(new[] { 0, 1, 2 }), At(2)));
        Assert.Null(room.Submit(p[2], J(new[] { 0, 1, 2 }), At(2)));
        Assert.Equal(Phases.Reveal, room.Phase);
        Assert.Equal([500, 500, 500], p.Select(x => x.Score));
    }

    // ---- A12 ----

    [Fact]
    public void A_survivors_bonus_does_not_make_a_wrong_answer_right()
    {
        var (room, p) = Play(new EliminationRound(), Questions("e", 1));
        foreach (var player in p) room.Submit(player, J(0), At(1)); // everybody misses: nobody goes, all "survive"
        Assert.Equal(Phases.Reveal, room.Phase);
        Assert.Equal([500, 500, 500], p.Select(x => x.Score));
        Assert.All(p, player => Assert.Equal(0, Streak(room, player, 2)));
    }

    // ---- A15 ----

    [Fact]
    public void Fifty_fifty_leaves_a_wrong_answer_next_to_the_right_one()
    {
        var (room, p) = Play(Choice, Questions("q", 1, options: 3));
        Assert.True(room.UseJoker(p[0], "fifty"));
        var disabled = Input(room, p[0], 1).GetProperty("Disabled").EnumerateArray().Select(d => d.GetInt32()).ToList();
        Assert.Single(disabled);
        Assert.NotEqual(1, disabled[0]); // "B" is the answer
    }

    // ---- A18 ----

    [Fact]
    public void Everybody_is_the_impostor_once_before_anybody_is_twice()
    {
        for (var seed = 1; seed <= 5; seed++)
        {
            var (room, p) = Play(new ImpostorRound(), [.. Enumerable.Range(0, 3).Select(i => Q(new { id = $"i{i}", prompt = "Mjesto", answer = "Kino" }))], seed: seed);
            var impostors = new List<string>();
            for (var i = 0; i < 3; i++)
            {
                Assert.Equal("Talk", room.Phase);
                impostors.Add(p.Single(x => Input(room, x, 0).GetProperty("Text").GetString() == "Ti si varalica").Name);
                room.Next(At(i * 100));       // → vote
                room.Tick(At(i * 100 + 50));  // nobody votes → reveal
                room.Next(At(i * 100 + 60));
                if (i < 2) Assert.True(room.Phase is "Talk", room.Phase);
            }
            Assert.Equal(3, impostors.Distinct().Count());
        }
    }

    // ---- A19, A20 ----

    [Fact]
    public void Memory_sequences_are_three_to_ten_long()
    {
        Assert.Empty(new MemoryRound().Validate(Q(new { id = "m", length = 10 })));
        Assert.NotEmpty(new MemoryRound().Validate(Q(new { id = "m", length = 11 })));
    }

    [Fact]
    public void Herd_answers_cannot_be_merged_before_they_are_shown()
    {
        var (room, p) = Play(new HerdRound(), [Q(new { id = "h", prompt = "Voće?" })]);
        room.Submit(p[0], J("jabuka"), At(1));
        Assert.False(room.HostAction(J(new { merge = "jabuka" })));
        room.Tick(At(30));
        Assert.True(room.HostAction(J(new { merge = "jabuka" })));
    }

    // ---- A23 ----

    [Fact]
    public void A_spectators_points_follow_the_hosts_correction()
    {
        var (room, p) = Play(TextGuess, [Q(new { id = "t", prompt = "Glavni grad Francuske?", answer = "Pariz" })]);
        var fan = room.JoinAudience("Navijač").Spectator!;
        Assert.True(room.Cheer(fan, p[0].Id));
        room.Submit(p[0], J("Grad svjetla"), At(1));
        room.Tick(At(30));
        Assert.Equal(0, fan.Score);

        JsonElement Flip() => Host(room, 31).GetProperty("Answers").EnumerateArray().Single().GetProperty("Action");
        Assert.True(room.HostAction(Flip())); // the host accepts it
        Assert.Equal(100, fan.Score);
        Assert.True(room.HostAction(Flip())); // and thinks again
        Assert.Equal(0, fan.Score);
    }

    // ---- additions after the fixes ----

    [Fact]
    public void The_phone_gets_its_own_answer_back()
    {
        var (room, p) = Play(Choice, Questions("q", 2));
        Assert.Equal(JsonValueKind.Null, View(room, 1, p[0]).GetProperty("Sent").ValueKind);
        Assert.Null(room.Submit(p[0], J(2), At(1)));
        Assert.Equal(2, View(room, 1, p[0]).GetProperty("Sent").GetInt32());
        Assert.Equal(JsonValueKind.Null, View(room, 1, p[1]).GetProperty("Sent").ValueKind); // nobody else's
    }

    [Fact]
    public void Only_the_leader_can_abandon_the_game_from_a_phone()
    {
        var (room, p) = Play(Choice, Questions("q", 2));
        Assert.False(room.PlayerReset(p[1]));
        Assert.NotEqual(Phases.Lobby, room.Phase);
        Assert.True(room.PlayerReset(p[0]));
        Assert.Equal(Phases.Lobby, room.Phase);
    }

    [Fact]
    public void Somebody_who_dropped_out_can_be_removed_between_games_only()
    {
        var (room, p) = Lobby(Choice, Questions("q", 1), 4);
        Assert.True(room.Start(At(0)));
        Assert.Equal(Phases.RoundIntro, room.Phase);
        Assert.Null(room.Remove(p[1].Id)); // still connected
        p[2].ConnectionId = p[3].ConnectionId = null;
        Assert.True(View(room, 0).GetProperty("Players")[2].GetProperty("Removable").GetBoolean());
        Assert.Equal(p[3], room.Remove(p[3].Id)); // the intro of a game: nothing counts on them yet
        Assert.True(room.Next(At(0))); // the question is on: the game counts on its players
        Assert.Null(room.Remove(p[2].Id));
        Assert.Equal(3, room.Players.Count);
    }
}
