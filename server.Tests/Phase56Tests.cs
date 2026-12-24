using System.Text.Json;
using Trivia.Content;
using Trivia.Game;
using static Trivia.Tests.Kit;

namespace Trivia.Tests;

/// <summary>Pictures (phase 5) and the extras: list, map, draw (phase 6).</summary>
public class Phase56Tests
{
    static readonly JsonSerializerOptions Loose = new() { PropertyNameCaseInsensitive = true };

    /// <summary>A game written the way a content file would be, so round-level extras ("effect", "bounds") are present.</summary>
    static Round File(IRoundType type, object def) => new(JsonSerializer.Deserialize<RoundDef>(JsonSerializer.Serialize(def), Loose)!, type);

    static JsonElement Question(Room room, double at) => View(room, at).GetProperty("Question");

    // ---- pictures ----

    [Fact]
    public void Picture_cover_and_blur_are_on_while_guessing_and_gone_at_reveal()
    {
        var game = File(new QuizRound("text-guess"), new
        {
            roundType = "text-guess", id = "memes", title = "Meme", timeLimitSeconds = 20, effect = "blur",
            questions = new[] { new { id = "m1", prompt = "Dovrši.", image = "meme.svg", answer = "dolazi", cover = new { x = 4, y = 75, w = 92, h = 17 } } },
        });
        var (room, p) = Play([game]);

        var guessing = Question(room, 1);
        Assert.Equal("meme.svg", guessing.GetProperty("Image").GetString());
        Assert.Equal("blur", guessing.GetProperty("Effect").GetString());
        Assert.Equal(75, guessing.GetProperty("Cover").GetProperty("y").GetInt32());
        Assert.Equal(["meme.svg"], View(room, 1).GetProperty("Round").GetProperty("Images").EnumerateArray().Select(i => i.GetString())); // for preloading
        Assert.Equal(JsonValueKind.Null, View(room, 1, p[0]).GetProperty("Round").GetProperty("Images").ValueKind);

        room.Tick(At(20));
        var revealed = Question(room, 21);
        Assert.Equal(JsonValueKind.Null, revealed.GetProperty("Cover").ValueKind);
        Assert.Equal(JsonValueKind.Null, revealed.GetProperty("Effect").ValueKind);
        Assert.Equal("meme.svg", revealed.GetProperty("Image").GetString());

        Assert.NotEmpty(new QuizRound("text-guess").Validate(Q(new { id = "x", prompt = "?", answer = "a", cover = new { x = 1, y = 2 } })));
    }

    // ---- list ----

    static readonly QuestionDef Planets = Q(new { id = "l1", prompt = "Nabroji.", items = new object[] { "Mars", "Venera", new[] { "Bosna i Hercegovina", "BiH" } } });

    [Fact]
    public void List_takes_many_answers_and_tells_the_player_about_each()
    {
        var (room, p) = Play(new ListRound(), [Planets], players: 2);

        Assert.Null(room.Submit(p[0], J("mars"), At(1)));
        Assert.Equal("To već imaš.", room.Submit(p[0], J("Mars!"), At(2)));
        Assert.Equal("Nije na popisu.", room.Submit(p[0], J("Pluton"), At(3)));
        Assert.Null(room.Submit(p[0], J("bih"), At(4)));
        Assert.Null(room.Submit(p[1], J("Venera"), At(5)));

        Assert.Equal("Listing", room.Phase); // everyone has answered, but the step runs for its full time
        var me = View(room, 6, p[0]);
        Assert.Equal(["Mars", "Bosna i Hercegovina"], me.GetProperty("Input").GetProperty("Entries").EnumerateArray().Select(e => e.GetString()));
        Assert.False(me.GetProperty("Players")[0].GetProperty("Answered").GetBoolean());
        Assert.Contains("Ana 2", Question(room, 6).GetProperty("Note").GetString());
        Assert.DoesNotContain("Venera", Question(room, 6).GetRawText()); // no answers on the TV yet

        room.Tick(At(20));
        Assert.Equal([200, 100], p.Select(x => x.Score));
        Assert.Equal(["good", "good", "good"], Question(room, 21).GetProperty("Answers").EnumerateArray().Select(a => a.GetProperty("State").GetString()));
        Assert.NotEmpty(new ListRound().Validate(Q(new { id = "x", prompt = "?" })));
    }

    // ---- map ----

    [Fact]
    public void Map_scores_by_distance_and_shows_pins_only_at_reveal()
    {
        var game = File(new MapRound(), new
        {
            roundType = "map", id = "map", title = "Karta", timeLimitSeconds = 20, bounds = new[] { -12, 34, 42, 62 },
            questions = new[] { new { id = "p1", prompt = "Gdje je Split?", answer = "Split", lat = 43.508, lng = 16.44 } },
        });
        var (room, p) = Play([game]);
        Assert.Equal(259, MapRound.Km(45.815, 15.982, 43.508, 16.44), tolerance: 3); // Zagreb–Split

        var input = View(room, 1, p[0]).GetProperty("Input");
        Assert.Equal("map", input.GetProperty("Type").GetString());
        Assert.Equal(-12, input.GetProperty("Bounds")[0].GetDouble());
        Assert.NotNull(room.Submit(p[0], J(new { lat = 120, lng = 0 }), At(1)));
        Assert.NotNull(room.Submit(p[0], J("Split"), At(1)));

        room.Submit(p[0], J(new { lat = 43.6, lng = 16.5 }), At(1));   // about 11 km off: within the exact radius
        room.Submit(p[1], J(new { lat = 45.815, lng = 15.982 }), At(1)); // Zagreb
        Assert.Equal(JsonValueKind.Null, Question(room, 2).GetProperty("Map").GetProperty("Pins").ValueKind);
        room.Submit(p[2], J(new { lat = 48.86, lng = 2.35 }), At(2));   // Paris

        Assert.Equal([1000 + 300, 700, 500], p.Select(x => x.Score));
        var map = Question(room, 3).GetProperty("Map");
        Assert.Equal(3, map.GetProperty("Pins").GetArrayLength());
        Assert.Equal(43.508, map.GetProperty("Target").GetProperty("Lat").GetDouble());
        Assert.NotEmpty(new MapRound().Validate(Q(new { id = "x", prompt = "?", answer = "X", lat = 43.5 })));
    }

    // ---- draw ----

    static QuestionDef[] Words() => [Q(new { id = "d1", answer = "Kuća" }), Q(new { id = "d2", answer = "Mačka" })];

    [Fact]
    public void Draw_gives_one_player_the_word_and_lets_the_others_keep_guessing()
    {
        var (room, p) = Play(new DrawRound(), Words());
        var drawer = View(room, 1, p[0]).GetProperty("Input");
        Assert.Equal("draw", drawer.GetProperty("Type").GetString());
        Assert.Contains("Kuća", drawer.GetProperty("Label").GetString());
        Assert.Equal("text", View(room, 1, p[1]).GetProperty("Input").GetProperty("Type").GetString());
        Assert.DoesNotContain("Kuća", View(room, 1, p[1]).GetRawText());
        Assert.DoesNotContain("Kuća", View(room, 1).GetRawText());
        Assert.False(View(room, 1).GetProperty("Players")[0].GetProperty("Waiting").GetBoolean()); // nobody waits for the drawer

        Assert.True(room.Stroke(p[0], J(new { start = true, pts = new[] { 0.1, 0.1, 0.2, 0.2 } })));
        Assert.False(room.Stroke(p[1], J(new { pts = new[] { 0.5, 0.5 } }))); // only the drawer draws
        Assert.Equal(1, Question(room, 2).GetProperty("Strokes").GetArrayLength());

        Assert.Equal("Nije to. Pokušaj opet.", room.Submit(p[1], J("zgrada"), At(2)));
        Assert.Null(room.Submit(p[1], J("kuca"), At(10))); // second try, half the time left
        Assert.NotNull(room.Submit(p[0], J("kuća"), At(10))); // the drawer cannot guess
        Assert.Equal("Drawing", room.Phase);
        Assert.Null(room.Submit(p[2], J("Kuća"), At(15)));

        Assert.Equal(Phases.Reveal, room.Phase); // every guesser has it
        Assert.Equal([400, 750, 625], p.Select(x => x.Score));
        Assert.Equal("Kuća", Question(room, 16).GetProperty("Answer").GetString());

        room.Next(At(20));
        Assert.Equal("draw", View(room, 22, p[1]).GetProperty("Input").GetProperty("Type").GetString()); // next player's turn
    }

    [Fact]
    public void Draw_needs_two_players()
    {
        var room = new Room("TEST", [GameOf(new DrawRound(), "g", Words())], new ScoringConfig());
        room.Join("Ana");
        Assert.False(room.Start(At(0))); // one player cannot start it
        room.Join("Ivo");
        Assert.True(room.Start(At(0)));
    }

    [Fact]
    public void Every_registered_game_type_can_be_played_through_by_bots()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (!Directory.Exists(Path.Combine(root!.FullName, "content"))) root = root.Parent;
        var (library, errors) = ContentLoader.Load(Path.Combine(root.FullName, "content"), RoundTypes.All);
        Assert.Empty(errors);
        // Every mechanic has content, except those whose games are set aside in content/maknuto.
        Assert.Equal(["caption", "claim", "duel", "words", "worst"], RoundTypes.All.Select(t => t.Id).Except(library.Select(g => g.Type.Id)).Order());

        var room = new Room("TEST", library, new ScoringConfig(), random: new Random(3));
        for (var i = 0; i < 6; i++) room.AddBot(); // an even number: bots pair up for the games in teams
        room.Configure(new GameConfig([.. library.Select(g => new PlaylistItem(g.Def.Id, 1))], Jokers: true, FinalWager: true));
        Assert.True(room.Start(At(0)));

        var now = At(0);
        for (var i = 0; room.Phase != Phases.FinalResults; i++)
        {
            Assert.True(i < 5000, $"stuck in {room.Phase}");
            _ = JsonSerializer.Serialize(room.Snapshot(now));
            foreach (var player in room.Players) _ = JsonSerializer.Serialize(room.Snapshot(now, player));
            if (room.NextWake is { } wake) room.Tick(now = wake);
            else room.Next(now);
        }
        Assert.Contains(room.Players, p => p.Score > 0);
    }
}
