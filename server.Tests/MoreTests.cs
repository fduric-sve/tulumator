using System.Text.Json;
using Trivia.Content;
using Trivia.Game;
using static Trivia.Tests.Kit;

namespace Trivia.Tests;

/// <summary>The finale, voting for the next game, the mini-game, awards, teams, personal questions and the two new games.</summary>
public class MoreTests
{
    static readonly IRoundType Choice = new QuizRound("choice", requireOptions: true);

    static QuestionDef[] Questions(string prefix, int count) =>
        [.. Enumerable.Range(1, count).Select(i => Q(new { id = $"{prefix}{i}", prompt = $"{prefix}{i}?", answer = "B", options = new[] { "A", "B", "C", "D" } }))];

    static Round Game(string id, int questions = 1, string? mode = null) =>
        GameOf(Choice, id, Questions(id, questions)) is var game ? game with { Def = game.Def with { Mode = mode } } : null!;

    static (Room Room, Player[] Players) Party(Round[] library, string[] ids, int players = 3, GameConfig? config = null)
    {
        var room = new Room("TEST", library, new ScoringConfig(), random: new Random(1));
        var joined = new[] { "Ana", "Ivo", "Mia", "Luka" }.Take(players).Select(name =>
        {
            var player = room.Join(name).Player!;
            player.ConnectionId = $"conn-{name}";
            return player;
        }).ToArray();
        if (config != null) Assert.True(room.Configure(config with { Playlist = room.Config.Playlist }));
        else Assert.True(room.Configure(room.Config with { Jokers = true, VoteNext = true, Mini = true })); // these tests play with the extras on
        Assert.True(room.Play(ids, At(0)));
        return (room, joined);
    }

    /// <summary>Plays the current game to its table: everybody listed answers B (right) at once.</summary>
    static void PlayGame(Room room, Player[] right, ref double t)
    {
        // A question is answered the moment it opens, so everybody gets full speed points.
        while (room.Phase != Phases.Scoreboard && room.Phase != Phases.FinalResults)
        {
            Assert.True(t < 5000, "does not reach a table");
            if (room.Phase != "Question") room.Next(At(t));
            else
            {
                foreach (var player in right) room.Submit(player, J(1), At(t));
                room.Tick(At(t + 30));
                t += 31;
            }
        }
    }

    [Fact]
    public void A_party_ends_with_the_finale_for_double_points_and_it_is_never_on_offer()
    {
        var (room, p) = Party([Game("a"), Game("b"), Game("c"), Game("finale", 2, "finale")], ["a", "b", "c"]);
        Assert.DoesNotContain("finale", View(MenuRoom(), 0).GetProperty("Menu").EnumerateArray().Select(g => g.GetProperty("Id").GetString()));

        var t = 0.0;
        var played = new List<string>();
        while (room.Phase != Phases.FinalResults)
        {
            if (room.Phase == Phases.RoundPick)
                Assert.DoesNotContain("Igra finale", View(room, t).GetProperty("Question").GetProperty("Options").EnumerateArray().Select(o => o.GetProperty("Text").GetString()));
            if (room.Phase == Phases.RoundIntro) played.Add(View(room, t).GetProperty("Round").GetProperty("Id").GetString()!);
            if (room.Phase == Phases.Scoreboard || room.Phase == Phases.RoundPick) room.Next(At(t));
            else PlayGame(room, [p[0]], ref t);
            t += 1;
        }
        Assert.Equal(4, played.Count);
        Assert.Equal("finale", played[^1]);
        // Three games of one question at 1000 (the third already carries the streak bonus), then two finale questions doubled.
        Assert.Equal(1000 + 1000 + 1200 + 2 * (2000 + 200), p[0].Score);

        static Room MenuRoom()
        {
            var room = new Room("MENU", [Game("a"), Game("finale", 2, "finale")], new ScoringConfig());
            room.Join("Ana");
            return room;
        }
    }

    [Fact]
    public void Every_other_next_game_is_voted_on_by_everybody()
    {
        var (room, p) = Party([Game("a"), Game("b"), Game("c"), Game("d"), Game("e")], ["a", "b", "c", "d", "e"]);
        var t = 0.0;
        PlayGame(room, [p[0]], ref t);
        room.Next(At(t));
        Assert.Equal(Phases.RoundPick, room.Phase); // the first pick: last place alone
        Assert.Equal(JsonValueKind.Null, View(room, t, p[0]).GetProperty("Input").ValueKind);
        Assert.Null(room.Submit(p[2], J(0), At(t)));

        PlayGame(room, [p[0]], ref t);
        room.Next(At(t));
        Assert.Equal(Phases.RoundPick, room.Phase); // the second: a vote between three
        var offers = View(room, t, p[0]).GetProperty("Input").GetProperty("Options").EnumerateArray().Select(o => o.GetString()).ToList();
        Assert.Equal(3, offers.Count);
        Assert.Null(room.Submit(p[0], J(2), At(t)));
        Assert.Equal("Odgovor je već poslan.", room.Submit(p[0], J(1), At(t)));
        Assert.Null(room.Submit(p[1], J(2), At(t)));
        Assert.Equal(Phases.RoundPick, room.Phase);
        Assert.Null(room.Submit(p[2], J(0), At(t)));
        Assert.Equal(Phases.RoundIntro, room.Phase);
        var round = View(room, t).GetProperty("Round");
        Assert.Equal(offers[2], round.GetProperty("Title").GetString());
        Assert.Equal(JsonValueKind.Null, round.GetProperty("Booster").ValueKind); // nobody plays a voted game for double
    }

    [Fact]
    public void The_first_tap_after_the_button_opens_wins_the_mini_game()
    {
        var (room, p) = Party([Game("a"), Game("b")], ["a", "b"]);
        var t = 0.0;
        PlayGame(room, [p[0]], ref t);
        var opens = View(room, t).GetProperty("Mini").GetProperty("OpenAt").GetInt64() - View(room, t).GetProperty("ServerNow").GetInt64();
        Assert.InRange(opens, 4000, 9000);

        Assert.True(room.Tap(p[1], At(t + 1))); // too early: out
        Assert.True(View(room, t + 1, p[1]).GetProperty("Mini").GetProperty("Out").GetBoolean());
        Assert.False(room.Tap(p[1], At(t + 10)));
        Assert.True(room.Tap(p[2], At(t + 10)));
        Assert.False(room.Tap(p[0], At(t + 11)));
        Assert.Equal(100, p[2].Score);
        Assert.Equal("Mia", View(room, t + 11).GetProperty("Mini").GetProperty("Winner").GetString());
    }

    [Fact]
    public void The_final_screen_hands_out_awards_and_a_party_in_teams_has_a_team_table()
    {
        var library = new[] { Game("a", 3), Game("b", 1) };
        var room = new Room("TEST", library, new ScoringConfig(), random: new Random(1));
        var p = new[] { "Ana", "Ivo", "Mia", "Luka" }.Select(name => room.Join(name).Player!).ToArray();
        foreach (var player in p) player.ConnectionId = "c-" + player.Name;
        Assert.True(room.Configure(room.Config with { Teams = true }));
        Assert.False(room.Play(["a", "b"], At(0))); // nobody is in a team yet
        Assert.NotNull(View(room, 0).GetProperty("Lobby").GetProperty("PartyProblem").GetString());
        for (var i = 0; i < 4; i++) room.SetTeam(p[i], i / 2);
        Assert.True(room.Play(["a", "b"], At(0)));

        var t = 0.0;
        PlayGame(room, [p[0], p[2]], ref t);
        Assert.Equal(["Tim A", "Tim B"], View(room, t).GetProperty("Teams").EnumerateArray().Select(x => x.GetProperty("Name").GetString()).Order());
        room.Next(At(t));
        PlayGame(room, [p[0]], ref t);
        Assert.Equal(Phases.FinalResults, room.Phase);

        var awards = View(room, t).GetProperty("Awards").EnumerateArray().ToDictionary(a => a.GetProperty("Title").GetString()!, a => a.GetProperty("Player").GetString());
        Assert.Equal("Ana", awards["Najbrži prst"]);
        Assert.Equal("Ana", awards["Vruća ruka"]);
        Assert.DoesNotContain("Lopov večeri", awards.Keys);
        Assert.StartsWith("Tim A (Ana, Ivo)", room.Finished!.Standings[0].Name);
    }

    [Fact]
    public void The_pickers_bonus_grows_from_one_point_two_to_double_through_the_evening()
    {
        // Six games: last place picks after games 1 and 3 (2 is a vote, and after 4 too), so the picks are the 2nd and 4th game.
        var library = "abcdef".Select(c => Game(c.ToString())).ToArray();
        var (room, p) = Party(library, ["a", "b", "c", "d", "e", "f"], config: new GameConfig(null) { VoteNext = false });
        var t = 0.0;
        var boosts = new List<double>();
        while (room.Phase != Phases.FinalResults)
        {
            if (room.Phase == Phases.RoundIntro && View(room, t).GetProperty("Round") is var round && round.GetProperty("Booster").ValueKind != JsonValueKind.Null)
                boosts.Add(round.GetProperty("Boost").GetDouble());
            if (room.Phase is Phases.Scoreboard or Phases.RoundPick) room.Next(At(t));
            else PlayGame(room, [p[0]], ref t);
        }
        Assert.Equal([1.2, 1.5, 1.7, 2.0], boosts);
    }

    [Fact]
    public void A_streak_needs_a_fully_right_answer_and_games_without_wrong_answers_leave_it_alone()
    {
        var items = new[] { "prvi", "drugi", "treći" };
        var order = GameOf(new OrderRound(), "o", Q(new { id = "o1", prompt = "Poredaj", items }), Q(new { id = "o2", prompt = "Poredaj opet", items }));
        var map = GameOf(new MapRound(), "m", Q(new { id = "m1", prompt = "Gdje je Zagreb?", answer = "Zagreb", lat = 45.8, lng = 16.0 }));
        var room = new Room("TEST", [order, map], new ScoringConfig(), random: new Random(1));
        var ana = room.Join("Ana").Player!;
        ana.ConnectionId = "conn-ana";
        int Streak(double at) => View(room, at).GetProperty("Players")[0].GetProperty("Streak").GetInt32();
        // The phone shows the items shuffled; this is the tap order that puts them right.
        int[] Right() => [.. items.Select(item => View(room, 1, ana).GetProperty("Input").GetProperty("Options").EnumerateArray().Select(o => o.GetString()).ToList().IndexOf(item))];

        Assert.True(room.Play(["o"], At(0)));
        room.Next(At(0));
        Assert.Null(room.Submit(ana, J(Right()), At(1)));
        Assert.Equal(1, Streak(2)); // all three in place
        room.Next(At(2));
        var right = Right();
        Assert.Null(room.Submit(ana, J(new[] { right[0], right[2], right[1] }), At(3)));
        Assert.True(ana.Score > 1000);  // one of three still pays
        Assert.Equal(0, Streak(4));     // but it is not a right answer
        room.Next(At(4));
        room.Next(At(5)); // the table, back to the menu

        // A map has no wrong answer: a streak neither grows nor breaks on it, and brings no bonus.
        int MapGain(int streak)
        {
            Assert.True(room.Play(["m"], At(10)));
            room.Next(At(10));
            ana.Streak = streak; // as if that many right answers came before, in the same evening
            var before = ana.Score;
            Assert.Null(room.Submit(ana, J(new { lat = 45.8, lng = 16.0 }), At(11)));
            Assert.Equal(streak, Streak(12));
            room.Next(At(12));
            room.Next(At(13));
            return ana.Score - before;
        }
        Assert.True(MapGain(0) > 0);
        Assert.Equal(MapGain(0), MapGain(2));
    }

    [Fact]
    public void The_hosts_own_challenges_replace_the_built_in_ones()
    {
        var (room, p) = Party([Game("a"), Game("b")], ["a", "b"], config: new GameConfig(null) { Challenges = ["  Popij čašu vode.  ", ""] });
        var t = 0.0;
        PlayGame(room, [p[0]], ref t);
        Assert.Equal("Popij čašu vode.", View(room, t).GetProperty("Challenge").GetProperty("Text").GetString());
    }

    [Fact]
    public void Rank_the_gang_scores_every_place_that_matches_the_groups_order()
    {
        var (room, p) = Play(new RankRound(), [Q(new { id = "r1", prompt = "Tko bi najdulje preživio?" })]);
        Assert.Equal("Poredaj sve igrače.", room.Submit(p[0], J(new[] { 0, 0, 1 }), At(1)));
        Assert.Null(room.Submit(p[0], J(new[] { 0, 1, 2 }), At(1)));
        Assert.Null(room.Submit(p[1], J(new[] { 0, 1, 2 }), At(1)));
        Assert.Null(room.Submit(p[2], J(new[] { 0, 2, 1 }), At(1))); // agrees only on first place
        Assert.Equal(Phases.Reveal, room.Phase);
        Assert.Equal([500, 500, 166], p.Select(x => x.Score));
        Assert.Equal(["Ana", "Ivo", "Mia"], View(room, 2).GetProperty("Question").GetProperty("Options").EnumerateArray().Select(o => o.GetProperty("Text").GetString()));
    }

    [Fact]
    public void Best_drawing_keeps_everybodys_own_drawing_and_pays_per_vote()
    {
        var (room, p) = Play(new GalleryRound(), [Q(new { id = "g1", prompt = "mačka" })]);
        Assert.Equal("draw", View(room, 1, p[0]).GetProperty("Input").GetProperty("Type").GetString());
        Assert.True(room.Stroke(p[0], J(new { pts = new[] { 0.1, 0.1 } })));
        Assert.True(room.Stroke(p[1], J(new { pts = new[] { 0.5, 0.5 } })));
        room.Next(At(5)); // Mia drew nothing, so only two drawings hang
        Assert.Equal("Vote", room.Phase);
        var gallery = View(room, 6).GetProperty("Question").GetProperty("Gallery");
        Assert.Equal(2, gallery.GetArrayLength());
        Assert.Equal(JsonValueKind.Null, gallery[0].GetProperty("Name").ValueKind); // no names while voting

        Assert.Single(View(room, 6, p[0]).GetProperty("Input").GetProperty("Options").EnumerateArray()); // not your own
        Assert.Null(room.Submit(p[0], J(0), At(6))); // for Ivo
        Assert.Null(room.Submit(p[2], J(0), At(6))); // Mia picks the first one hanging
        Assert.Null(room.Submit(p[1], J(0), At(6))); // for Ana
        Assert.Equal(Phases.Reveal, room.Phase);
        Assert.Equal(900, p.Sum(x => x.Score));
        Assert.Equal(0, p[2].Score);
    }

    [Fact]
    public void A_path_puzzle_always_has_a_solution_and_only_a_real_one_is_accepted()
    {
        for (var size = 3; size <= 7; size++)
            for (var seed = 0; seed < 20; seed++)
            {
                var made = PathRound.Generate(size, new Random(seed));
                Assert.True(PathRound.Solves(made, size, [made[0], made[size], made[^1]]), $"size {size}, seed {seed}");
            }

        var (room, p) = Play(new PathRound(), [Q(new { id = "p1", size = 4, dots = 4 })]);
        var input = View(room, 1, p[0]).GetProperty("Input");
        Assert.Equal("path", input.GetProperty("Type").GetString());
        Assert.Equal(4, input.GetProperty("Cells").GetArrayLength());
        Assert.Equal(JsonValueKind.Null, View(room, 1).GetProperty("Question").GetProperty("Grid").GetProperty("Path").ValueKind); // no solution on the TV yet
        Assert.NotNull(room.Submit(p[0], J(Enumerable.Range(0, 16).ToArray()), At(1))); // row after row is not a path
        room.Next(At(2));
        var solution = View(room, 3).GetProperty("Question").GetProperty("Grid").GetProperty("Path").EnumerateArray().Select(c => c.GetInt32()).ToArray();
        Assert.Equal(16, solution.Distinct().Count());

        // The same puzzle again in a fresh room with the same seed: the solution is accepted and scores.
        var (again, q) = Play(new PathRound(), [Q(new { id = "p1", size = 4, dots = 4 })]);
        Assert.Null(again.Submit(q[0], J(solution), At(1)));
        again.Next(At(2));
        Assert.True(q[0].Score > 0);
    }

    [Fact]
    public void Did_i_win_pays_for_judging_your_own_guess_right()
    {
        var (room, p) = Play(new ClaimRound(), [Q(new { id = "c1", prompt = "Koliko?", answer = "100" })]);
        room.Submit(p[0], J(90), At(1));
        room.Submit(p[1], J(300), At(1));
        room.Submit(p[2], J(10), At(1));
        Assert.Equal("Claim", room.Phase);
        Assert.Equal(3, View(room, 2).GetProperty("Question").GetProperty("Answers").GetArrayLength()); // the guesses are on the TV
        room.Submit(p[0], J(0), At(2)); // Ana: yes, and she is
        room.Submit(p[1], J(0), At(2)); // Ivo: yes, but he is not
        room.Submit(p[2], J(1), At(2)); // Mia: no, and she is not
        Assert.Equal(Phases.Reveal, room.Phase);
        Assert.Equal([1000 + 500, 500, 700 + 100], p.Select(x => x.Score)); // a "yes" that holds pays 500, a right "no" 100
    }

    [Fact]
    public void Who_is_furthest_off_pays_for_spotting_the_worst_guess()
    {
        var (room, p) = Play(new WorstRound(), [Q(new { id = "w1", prompt = "Koliko?", answer = "100" })]);
        room.Submit(p[0], J(90), At(1));
        room.Submit(p[1], J(300), At(1));
        room.Submit(p[2], J(10), At(1));
        Assert.Equal("Vote", room.Phase);
        Assert.StartsWith("Ivo: 300", View(room, 2, p[0]).GetProperty("Input").GetProperty("Options")[0].GetString());
        room.Submit(p[0], J(0), At(2)); // Ana votes Ivo: right
        room.Submit(p[1], J(1), At(2)); // Ivo cannot vote himself; of Ana and Mia, Mia is further: right
        room.Submit(p[2], J(0), At(2)); // Mia votes Ana: wrong
        Assert.Equal(Phases.Reveal, room.Phase);
        Assert.Equal([1400, 900, 700], p.Select(x => x.Score));
    }

    [Fact]
    public void Category_and_letter_wants_the_letter_halves_shared_words_and_lets_the_host_strike_one()
    {
        var (room, p) = Play(new LetterRound(), [Q(new { id = "l1", prompt = "Grad" })]);
        var task = View(room, 0).GetProperty("Question").GetProperty("Prompt").GetString()!;
        var letter = task[^1];
        Assert.StartsWith("Grad na slovo ", task);
        Assert.NotNull(room.Submit(p[0], J("1grad"), At(0)));
        Assert.Null(room.Submit(p[0], J($"{letter}aaa"), At(0)));
        Assert.Null(room.Submit(p[1], J($"{char.ToLower(letter)}AAA"), At(0))); // the same word
        Assert.Null(room.Submit(p[2], J($"{letter}bbb"), At(0)));
        Assert.Equal(Phases.Reveal, room.Phase);
        Assert.Equal([375, 375, 750], p.Select(x => x.Score)); // typed: half the speed bonus

        var strike = View(room, 1).GetProperty("Question").GetProperty("Answers").EnumerateArray().Last().GetProperty("Action");
        Assert.True(room.HostAction(strike));
        Assert.Equal(0, p[2].Score);
        Assert.True(room.HostAction(strike)); // and back
        Assert.Equal(750, p[2].Score);
    }

    [Fact]
    public void What_connects_them_pays_less_with_every_clue_and_stops_when_everybody_has_it()
    {
        var q = Q(new { id = "c1", answer = "Dinamo", accepted = new[] { "Dinamo Zagreb" }, clues = new[] { "Plava", "Maksimir", "1911.", "Zagrebački klub" } });
        var (room, p) = Play(new CluesRound(), [q]);
        Assert.Equal("Clue#0", room.Phase);
        Assert.Single(View(room, 1).GetProperty("Question").GetProperty("Options").EnumerateArray()); // one clue so far
        Assert.Equal("Nije to. Pokušaj opet.", room.Submit(p[0], J("Hajduk"), At(1)));
        Assert.Null(room.Submit(p[0], J("dinamo zagreb"), At(2)));
        Assert.Equal(JsonValueKind.Null, View(room, 3, p[0]).GetProperty("Input").ValueKind); // done: just watches
        room.Tick(At(30));
        Assert.Equal("Clue#1", room.Phase);
        Assert.Equal(2, View(room, 31).GetProperty("Question").GetProperty("Options").GetArrayLength());
        Assert.Null(room.Submit(p[1], J("Dinamo"), At(31)));
        room.Tick(At(60));
        Assert.Equal("Clue#2", room.Phase);
        Assert.Null(room.Submit(p[2], J("Dinamo"), At(61))); // the last one: the fourth clue is never shown
        Assert.Equal(Phases.Reveal, room.Phase);
        Assert.Equal([1000, 850, 700], p.Select(x => x.Score));
    }

    [Fact]
    public void Words_from_letters_checks_the_letters_pays_by_length_and_doubles_what_only_one_found()
    {
        var (room, p) = Play(new WordsRound(), [Q(new { id = "w1", letters = "planina" })]);
        Assert.NotNull(room.Submit(p[0], J("pa"), At(1)));      // too short
        Assert.NotNull(room.Submit(p[0], J("papa"), At(1)));    // only one P
        Assert.Null(room.Submit(p[0], J("Plan"), At(1)));
        Assert.NotNull(room.Submit(p[0], J("plan"), At(1)));    // already has it
        Assert.Null(room.Submit(p[0], J("lana"), At(1)));
        Assert.Null(room.Submit(p[1], J("plan"), At(1)));
        Assert.Null(room.Submit(p[1], J("planina"), At(1)));
        Assert.Equal(["plan", "lana"], View(room, 2, p[0]).GetProperty("Input").GetProperty("Entries").EnumerateArray().Select(e => e.GetString()));
        room.Next(At(3));
        // plan (4 letters, both found it): 200 each; lana only Ana: 400; planina only Ivo: 5 * 100 * 2.
        Assert.Equal([600, 1200, 0], p.Select(x => x.Score));

        var strike = View(room, 4).GetProperty("Question").GetProperty("Answers")[0].GetProperty("Action"); // the longest word comes first
        Assert.True(room.HostAction(strike));
        Assert.Equal(200, p[1].Score);
    }

    [Fact]
    public void Remember_the_sequence_shows_it_then_takes_it_back_tap_by_tap()
    {
        var (room, p) = Play(new MemoryRound(), [Q(new { id = "m1", length = 4 })]);
        Assert.Equal("Watch", room.Phase);
        var shown = View(room, 1).GetProperty("Question").GetProperty("Flash");
        Assert.True(shown.GetProperty("Playing").GetBoolean());
        var sequence = shown.GetProperty("Items").EnumerateArray().Select(i => i.GetInt32()).ToArray();
        Assert.Equal(4, sequence.Length);
        Assert.Equal(JsonValueKind.Null, View(room, 1, p[0]).GetProperty("Input").ValueKind);

        room.Tick(At(30));
        Assert.Equal("Repeat", room.Phase);
        Assert.Equal(JsonValueKind.Null, View(room, 31).GetProperty("Question").GetProperty("Flash").ValueKind); // gone while they repeat it
        Assert.Equal("pads", View(room, 31, p[0]).GetProperty("Input").GetProperty("Type").GetString());
        Assert.NotNull(room.Submit(p[0], J(sequence.Take(2).ToArray()), At(31))); // not the whole of it
        Assert.Null(room.Submit(p[0], J(sequence), At(31)));
        var slip = sequence.ToArray();
        slip[2] = (slip[2] + 1) % 4;
        Assert.Null(room.Submit(p[1], J(slip), At(31)));
        Assert.Null(room.Submit(p[2], J(sequence.Select(x => (x + 1) % 4).ToArray()), At(31)));
        Assert.Equal(Phases.Reveal, room.Phase);
        Assert.Equal([975, 100, 0], p.Select(x => x.Score)); // a second into twenty; two right before the slip; none
    }

    [Fact]
    public void Bots_can_be_removed_in_the_menu_and_games_short_of_players_are_not_listed()
    {
        var room = new Room("TEST", [Game("a", 3), GameOf(new RankRound(), "imp", Q(new { id = "r1", text = "Tko najviše kasni?" }))], new ScoringConfig(), random: new Random(1));
        Assert.Equal(2, View(room, 0).GetProperty("Menu").GetArrayLength()); // nobody yet: everything is on show
        Assert.False(room.Play(["a"], At(0)));                               // but nothing starts
        var ana = room.Join("Ana").Player!;
        ana.ConnectionId = "c";
        Assert.True(room.AddBot());
        string[] Menu() => View(room, 0).GetProperty("Menu").EnumerateArray().Select(g => g.GetProperty("Id").GetString()!).ToArray();
        Assert.Equal(["a"], Menu()); // two in the room, this game needs three

        Assert.True(room.AddBot());
        Assert.Contains("imp", Menu());
        var first = room.Players.First(p => p.IsBot);
        Assert.NotNull(room.Remove(first.Id));
        Assert.Equal(["Ana", "Bot 2"], room.Players.Select(p => p.Name));
        Assert.True(room.AddBot());
        Assert.Contains(room.Players, p => p.Name == "Bot 1"); // the freed number is used again

        Assert.True(room.Play(["a"], At(0)));
        Assert.Null(room.Remove(room.Players.First(p => p.IsBot).Id)); // not during a game
    }

    [Fact]
    public void A_player_who_went_home_can_be_taken_out_in_the_menu()
    {
        var room = new Room("TEST", [Game("a", 3)], new ScoringConfig(), random: new Random(1));
        var ana = room.Join("Ana").Player!;
        room.Join("Iva");
        Assert.Same(ana, room.Remove(ana.Id));
        Assert.Equal(["Iva"], room.Players.Select(p => p.Name));
        Assert.Null(room.Remove(ana.Id)); // already gone
    }

    [Fact]
    public void A_new_room_starts_without_the_extras_and_a_finished_party_can_be_played_again()
    {
        var room = new Room("TEST", [Game("a", 6), Game("b", 6)], new ScoringConfig(), random: new Random(1));
        Assert.False(room.Config.Jokers);
        Assert.False(room.Config.VoteNext);
        Assert.False(room.Config.Mini);
        Assert.True(room.Config.Finale);

        for (var i = 0; i < 3; i++) room.AddBot();
        Assert.False(room.Again(At(0))); // nothing has been played yet
        Assert.True(room.Play(["a", "b"], At(0), 2));
        var now = At(0);
        void Finish()
        {
            for (var i = 0; room.Phase != Phases.FinalResults; i++)
            {
                Assert.True(i < 500, $"stuck in {room.Phase}");
                if (room.NextWake is { } wake) room.Tick(now = wake);
                else room.Next(now);
            }
        }
        Finish();
        Assert.True(room.Again(now));
        Assert.Equal(Phases.RoundIntro, room.Phase);
        Assert.All(room.Players, p => Assert.Equal(0, p.Score));
        Finish(); // the same two games run through once more
    }

    [Fact]
    public void A_room_set_to_English_plays_the_English_games_and_falls_back_without_them()
    {
        var english = new[] { Game("a", 3) with { Def = Game("a", 3).Def with { Title = "Game A" } } };
        var room = new Room("TEST", [Game("a", 3)], new ScoringConfig(), random: new Random(1), english: english);
        Assert.Equal("hr", View(room, 0).GetProperty("Lang").GetString());
        Assert.True(room.Configure(room.Config with { Language = "en" }));
        Assert.Equal("en", View(room, 0).GetProperty("Lang").GetString());
        Assert.Equal("Game A", View(room, 0).GetProperty("Menu")[0].GetProperty("Title").GetString());
        Assert.True(room.Configure(room.Config with { Language = "de" })); // anything else is Croatian
        Assert.Equal("Igra a", View(room, 0).GetProperty("Menu")[0].GetProperty("Title").GetString());

        var plain = new Room("TEST", [Game("a", 3)], new ScoringConfig(), random: new Random(1));
        Assert.True(plain.Configure(plain.Config with { Language = "en" }));
        Assert.Equal("hr", plain.Config.Language); // no English games: the room stays Croatian
    }

    [Fact]
    public void The_English_content_loads_cleanly_and_bots_can_play_every_game_in_it()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (!Directory.Exists(Path.Combine(root!.FullName, "content"))) root = root.Parent;
        var content = Path.Combine(root.FullName, "content");
        var (library, errors) = ContentLoader.Load(Path.Combine(content, "en"), RoundTypes.All, Path.Combine(content, "media"));
        Assert.Empty(errors);
        Assert.True(library.Count >= 45);

        var room = new Room("TEST", library, new ScoringConfig(), random: new Random(3));
        for (var i = 0; i < 6; i++) room.AddBot();
        room.Configure(new GameConfig([.. library.Select(g => new PlaylistItem(g.Def.Id, 1))]));
        Assert.True(room.Start(At(0)));
        var now = At(0);
        for (var i = 0; room.Phase != Phases.FinalResults; i++)
        {
            Assert.True(i < 5000, $"stuck in {room.Phase}");
            _ = JsonSerializer.Serialize(room.Snapshot(now));
            if (room.NextWake is { } wake) room.Tick(now = wake);
            else room.Next(now);
        }
    }
}
