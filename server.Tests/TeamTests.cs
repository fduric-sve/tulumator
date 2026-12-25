using System.Text.Json;
using Trivia.Content;
using Trivia.Game;
using static Trivia.Tests.Kit;

namespace Trivia.Tests;

/// <summary>The games in teams. Everywhere Ana and Ivo are team A, Mia and Luka team B; Ana and Mia have the special role first.</summary>
public class TeamTests
{
    static (Room Room, Player[] P) Started(IRoundType type, object question, int teams = 2, string? from = null)
    {
        var game = GameOf(type, "g", Q(question));
        game = game with { Def = game.Def with { Mode = "pairs", QuestionsFrom = from } };
        var room = new Room("TEST", [game], new ScoringConfig(), random: new Random(1));
        var p = new[] { "Ana", "Ivo", "Mia", "Luka", "Ema", "Jan" }.Take(teams * 2).Select(name =>
        {
            var player = room.Join(name).Player!;
            player.ConnectionId = $"conn-{name}";
            return player;
        }).ToArray();
        for (var i = 0; i < p.Length; i++) Assert.True(room.SetTeam(p[i], i / 2));
        Assert.True(room.Play(["g"], At(0)));
        Assert.True(room.Next(At(0)));
        if (room.Phase == "Ready") Assert.True(room.Tick(At(10)));
        return (room, p);
    }

    static JsonElement Input(Room room, Player player) => View(room, 11, player).GetProperty("Input");
    static bool Watches(Room room, Player player) => Input(room, player).ValueKind == JsonValueKind.Null;

    [Fact]
    public void Telepathy_pays_less_with_every_try_and_a_team_that_met_waits()
    {
        var (room, p) = Started(new TelepathyRound(), new { id = "1", prompt = "Nešto žuto" });
        Assert.Null(room.Submit(p[0], J("Sunce"), At(1)));
        Assert.Null(room.Submit(p[1], J("sunce "), At(1)));
        Assert.Null(room.Submit(p[2], J("banana"), At(1)));
        Assert.Null(room.Submit(p[3], J("limun"), At(1)));
        Assert.Equal("Word#1", room.Phase);
        Assert.True(Watches(room, p[0]));
        Assert.Contains("banana / limun", Input(room, p[2]).GetProperty("Label").GetString());
        Assert.NotNull(room.Submit(p[2], J("Limun"), At(2))); // what the partner said before may not be repeated
        Assert.Null(room.Submit(p[2], J("voće"), At(2)));
        Assert.Null(room.Submit(p[3], J("voce"), At(2)));
        Assert.Equal(Phases.Reveal, room.Phase); // everybody has met: no third try
        Assert.Equal([600, 600, 400, 400], p.Select(x => x.Score));
    }

    [Fact]
    public void Partner_scores_when_the_guess_is_what_the_other_one_answered()
    {
        var (room, p) = Started(new PartnerRound(), new { id = "1", prompt = "Čaj ili kava?", options = new[] { "Čaj", "Kava", "Ništa" } });
        Assert.Equal("Kako će odgovoriti Ana?", Input(room, p[1]).GetProperty("Label").GetString());
        Assert.Null(room.Submit(p[0], J(1), At(1)));
        Assert.DoesNotContain("conn", View(room, 1).GetProperty("Question").GetRawText());
        Assert.Null(room.Submit(p[1], J(1), At(1)));
        Assert.Null(room.Submit(p[2], J(0), At(1)));
        Assert.Null(room.Submit(p[3], J(2), At(1)));
        Assert.Equal([400, 400, 0, 0], p.Select(x => x.Score));
    }

    [Fact]
    public void Every_maze_can_be_solved_and_the_driver_never_sees_the_walls()
    {
        for (var seed = 0; seed < 40; seed++)
        {
            var maze = MazeRound.Maze.Build(4 + seed % 6, new Random(seed), seed % 2 == 1, seed % 4 > 1);
            Assert.Equal(0, maze.Percent);
            var moves = 0;
            while (maze.At != maze.Goal)
            {
                Assert.True(maze.Move(maze.Hint), $"seed {seed}: a wall on the way out");
                Assert.True(++moves < 100);
            }
            Assert.Equal(100, maze.Percent);
        }

        var (room, p) = Started(new MazeRound(), new { id = "1", size = 5 });
        Assert.False(Input(room, p[0]).TryGetProperty("Cells", out _)); // Ana drives
        Assert.True(Input(room, p[1]).TryGetProperty("Cells", out _));
        Assert.All(Enumerable.Range(0, 4), d => Assert.Equal("Neispravan odgovor.", room.Submit(p[1], J(d), At(11)))); // the guide only talks

        void Drive(Player driver, Player guide)
        {
            var spec = Input(room, guide);
            var (size, open) = (spec.GetProperty("Size").GetInt32(), spec.GetProperty("Cells").EnumerateArray().Select(c => c.GetInt32()).ToArray());
            var maze = new MazeRound.Maze(size, open, spec.GetProperty("At").GetInt32(), spec.GetProperty("Goal").GetInt32());
            var wall = Enumerable.Range(0, 4).First(d => (open[maze.At] & 1 << d) == 0);
            Assert.Equal("Zid!", room.Submit(driver, J(wall), At(11)));
            while (maze.At != maze.Goal)
            {
                var way = maze.Hint;
                maze.Move(way);
                Assert.Null(room.Submit(driver, J(way), At(12)));
            }
        }
        Drive(p[2], p[3]);
        Assert.True(Watches(room, p[2]) && Watches(room, p[3]));
        Assert.Equal("Play", room.Phase);
        Drive(p[0], p[1]);
        Assert.Equal(Phases.Reveal, room.Phase); // everybody is out: nobody waits for the clock
        Assert.Equal([500, 500, 600, 600], p.Select(x => x.Score));
    }

    [Fact]
    public void Every_bomb_part_follows_its_own_manual()
    {
        for (var seed = 0; seed < 300; seed++)
        {
            var number = BombRound.Build("number", new Random(seed));
            Assert.Equal(4, number.Options.Distinct().Count());
            var symbols = BombRound.Build("symbols", new Random(seed));
            Assert.Equal(symbols.Options[symbols.Right], symbols.Manual.First(symbols.Options.Contains));

            var wires = BombRound.Build("wires", new Random(seed));
            var w = wires.Options;
            bool Is(string color, string form) => form.StartsWith(color[..^1]);
            var cut = wires.Manual.First(rule => rule.Split(' ') switch
            {
                ["Ako", "nema", var c, ..] => !w.Any(x => Is(x, c)),
                ["Ako", "je", "prva", "žica", var c, ..] => Is(w[0], c),
                ["Ako", "je", "zadnja", "žica", var c, ..] => Is(w[^1], c),
                ["Ako", "ima", "više", var a, "nego", var b, ..] => w.Count(x => Is(x, a)) > w.Count(x => Is(x, b)),
                _ => true,
            });
            Assert.Contains($"reži {wires.Right + 1}. žicu", cut);
        }
    }

    [Fact]
    public void Three_strikes_blow_the_bomb_up_and_a_solved_one_pays_extra()
    {
        var (room, p) = Started(new BombRound(), new { id = "1", parts = 2 });
        Assert.True(Input(room, p[1]).GetProperty("Passive").GetBoolean());
        Assert.False(Input(room, p[1]).TryGetProperty("Options", out _)); // the manual does not show the bomb

        Assert.NotNull(room.Submit(p[1], J(0), At(11)));

        // Tries touches until one is right; every wrong one brings a new part.
        var strikes = 0;
        while (room.Phase == "Play" && strikes < 3 && !Watches(room, p[0]))
            if (room.Submit(p[0], J(0), At(12)) != null) strikes++;
        Assert.True(Watches(room, p[0]) && Watches(room, p[1]));

        // Mia reads the display and Luka's manual says what to press; try all keys of a part at most three times.
        while (!Watches(room, p[2])) room.Submit(p[2], J(1), At(13));
        Assert.Equal(Phases.Reveal, room.Phase);
        Assert.All(p, x => Assert.Contains(x.Score, new[] { 0, 100, 500 }));
        Assert.Equal(p[0].Score, p[1].Score);
    }

    [Fact]
    public void A_dictated_drawing_is_compared_with_the_original()
    {
        var house = new[] { new[] { 0.3, 0.5, 0.7, 0.5, 0.7, 0.9, 0.3, 0.9, 0.3, 0.5 }, [0.3, 0.5, 0.5, 0.2, 0.7, 0.5] };
        var (room, p) = Started(new DictateRound(), new { id = "1", answer = "Kuća", strokes = house });
        Assert.Equal("draw", Input(room, p[0]).GetProperty("Type").GetString());
        Assert.True(Input(room, p[1]).TryGetProperty("Strokes", out _));
        Assert.DoesNotContain("Kuća", View(room, 11).GetRawText() + View(room, 11, p[0]).GetRawText());
        Assert.False(room.Stroke(p[1], J(new { pts = house[0], start = true }))); // the one who describes does not draw

        // Ana draws the same house, smaller and in the corner; Mia one line, and a phone may send any rubbish.
        foreach (var line in house) Assert.True(room.Stroke(p[0], J(new { pts = line.Select(v => v / 2).ToArray(), start = true })));
        Assert.True(room.Stroke(p[2], J(new { pts = new object[] { "x", 0.1, 0.1, 0.9, 0.1 }, start = 3 })));
        Assert.True(room.Tick(At(200)));
        Assert.Equal(Phases.Reveal, room.Phase); // two drawings: no vote
        Assert.True(p[0].Score > 380, $"{p[0].Score}");
        Assert.True(p[2].Score < 150, $"{p[2].Score}");
        Assert.Equal(p[0].Score, p[1].Score);
    }

    [Fact]
    public void Three_dictated_drawings_are_voted_on_but_not_ones_own()
    {
        var (room, p) = Started(new DictateRound(), new { id = "1", answer = "Crta", strokes = new[] { new[] { 0.1, 0.5, 0.9, 0.5 } } }, teams: 3);
        foreach (var drawer in new[] { p[0], p[2], p[4] }) Assert.True(room.Stroke(drawer, J(new { pts = new[] { 0.1, 0.5, 0.9, 0.5 }, start = true })));
        Assert.True(room.Tick(At(200)));
        Assert.Equal("Vote", room.Phase);
        foreach (var voter in p) Assert.Null(room.Submit(voter, J(0), At(201)));
        Assert.Equal(Phases.Reveal, room.Phase);
        Assert.Equal(6 * 400 + 6 * 2 * 100, p.Sum(x => x.Score)); // six votes, each paying both teammates
    }

    [Fact]
    public void Teammates_share_one_list_and_everybody_else_keeps_their_own()
    {
        var question = new { id = "1", prompt = "Boje zastave", items = new[] { "crvena", "bijela", "plava" } };
        var (room, p) = Started(new ListRound(), question);
        Assert.Null(room.Submit(p[0], J("crvena"), At(1)));
        Assert.Equal("To već imate.", room.Submit(p[1], J("crvena"), At(1)));
        Assert.Null(room.Submit(p[1], J("plava"), At(1)));
        Assert.Null(room.Submit(p[2], J("crvena"), At(1))); // the other team has a list of its own
        Assert.Equal(["crvena", "plava"], Input(room, p[0]).GetProperty("Entries").EnumerateArray().Select(e => e.GetString()));
        Assert.True(room.Tick(At(60)));
        Assert.Equal(p[0].Score, p[1].Score);
        Assert.Equal(2 * p[2].Score, p[0].Score);
        Assert.Equal(p[2].Score, p[3].Score);
    }

    [Fact]
    public void The_others_see_the_forbidden_words_too()
    {
        var (room, p) = Started(new ExplainRound(), new { id = "1", answer = "More", banned = new[] { "voda", "plaža" } });
        Assert.True(room.Next(At(0)));
        Assert.All(new[] { p[0], p[2], p[3] }, x => Assert.Equal(2, Input(room, x).GetProperty("Entries").GetArrayLength()));
        Assert.DoesNotContain("More", View(room, 1, p[1]).GetRawText()); // the one who guesses must not
        Assert.NotNull(room.Submit(p[2], J("more"), At(1))); // watching is all the others may do
    }

    [Fact]
    public void A_game_can_play_the_questions_of_another_one()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (!Directory.Exists(Path.Combine(root!.FullName, "content"))) root = root.Parent;
        foreach (var dir in new[] { "content", "content/en" })
        {
            var (games, errors) = ContentLoader.Load(Path.Combine(root.FullName, dir), RoundTypes.All, Path.Combine(root.FullName, "content/media"));
            Assert.Empty(errors);
            Assert.Same(games.Single(g => g.Def.Id == "list").Def.Questions, games.Single(g => g.Def.Id == "list-teams").Def.Questions);
            Assert.All(games.Single(g => g.Def.Id == "taboo").Def.Questions, q => Assert.Equal(4, q.Raw("banned")!.Value.GetArrayLength()));
            Assert.Equal(11, games.Count(g => g.Def.IsPairs));
        }
    }
}
