using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Trivia.Content;
using Trivia.Game;
using static Trivia.Tests.Kit;

namespace Trivia.Tests;

/// <summary>One test per feature: the photo game, twists, own questions, playing without a TV, difficulty, the team goal.</summary>
public class NewGameTests : IDisposable
{
    readonly string dir = Directory.CreateTempSubdirectory("trivia-new").FullName;
    public void Dispose() => Directory.Delete(dir, recursive: true);

    static readonly QuizRound Choice = new("choice", requireOptions: true);
    static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3, 4];

    static QuestionDef[] Questions(string prefix, int count) =>
        [.. Enumerable.Range(1, count).Select(i => Q(new { id = $"{prefix}{i}", prompt = $"{prefix}{i}?", answer = "B", options = new[] { "A", "B", "C", "D" } }))];

    static Round Game(string id, int questions) =>
        GameOf(Choice, id, Questions(id, questions)) is var game ? game with { Def = game.Def with { DefaultQuestions = questions } } : null!;

    static GameConfig With(Func<GameConfig, GameConfig> change) => change(new GameConfig(null, Jokers: false) { VoteNext = false, Mini = false });

    GameService Service(Round[] library) => new(
        null!, library, new EnglishContent([]), Options.Create(new ScoringConfig()),
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["SettingsPath"] = Path.Combine(dir, "settings.json"), ["RoomsPath"] = Path.Combine(dir, "rooms.json"), ["OwnPath"] = Path.Combine(dir, "own"),
            ["HallPath"] = Path.Combine(dir, "hall.json"), ["UsedPath"] = Path.Combine(dir, "used.json"),
        }).Build(),
        NullLogger<GameService>.Instance);

    // ---- 1. the photo game ----

    [Fact]
    public void Photo_challenge_takes_a_picture_from_everybody_and_votes_on_them_unnamed()
    {
        var (room, p) = Play(new PhotoRound(), [Q(new { id = "f1", prompt = "nešto crveno" })]);
        Assert.Equal("Shoot", room.Phase);
        var input = View(room, 1, p[0]).GetProperty("Input");
        Assert.Equal(("photo", "Slikaj: nešto crveno"), (input.GetProperty("Type").GetString(), input.GetProperty("Label").GetString()));

        Assert.NotNull(room.Submit(p[1], J("/photo/TEST/pogodak"), At(1))); // only a picture counts as an answer
        Assert.Null(room.SubmitPhoto(p[0], Jpeg, At(1)));
        Assert.NotNull(room.SubmitPhoto(p[0], Jpeg, At(2))); // one picture each
        var mine = View(room, 2, p[0]).GetProperty("Sent").GetString()!;
        Assert.StartsWith("/photo/TEST/", mine);
        Assert.Equal(Jpeg, room.Photo(mine.Split('/')[^1]));
        Assert.Null(room.SubmitPhoto(p[1], Jpeg, At(2)));
        Assert.Null(room.SubmitPhoto(p[2], Jpeg, At(2)));

        Assert.Equal("Vote", room.Phase); // everybody sent one: no need to wait for the clock
        var hung = View(room, 3).GetProperty("Question").GetProperty("Gallery").EnumerateArray().ToList();
        Assert.Equal(["A", "B", "C"], hung.Select(g => g.GetProperty("Label").GetString()));
        Assert.All(hung, g => Assert.Equal((JsonValueKind.Null, JsonValueKind.Null), (g.GetProperty("Name").ValueKind, g.GetProperty("Strokes").ValueKind)));
        Assert.Contains(mine, hung.Select(g => g.GetProperty("Image").GetString()));

        Assert.DoesNotContain(mine, View(room, 3, p[0]).GetProperty("Input").GetProperty("Images").EnumerateArray().Select(i => i.GetString())); // not your own
        foreach (var voter in p.Skip(1))
        {
            var images = View(room, 3, voter).GetProperty("Input").GetProperty("Images").EnumerateArray().Select(i => i.GetString()).ToList();
            Assert.Equal(2, images.Count);
            Assert.Null(room.Submit(voter, J(images.IndexOf(mine)), At(3)));
        }
        Assert.Null(room.Submit(p[0], J(0), At(3)));

        Assert.Equal(Phases.Reveal, room.Phase);
        Assert.Equal(600, p[0].Score);
        var best = View(room, 4).GetProperty("Question").GetProperty("Gallery").EnumerateArray().Single(g => g.GetProperty("Image").GetString() == mine);
        Assert.Equal(("Ana", "correct"), (best.GetProperty("Name").GetString(), best.GetProperty("State").GetString()));
        room.Next(At(5));
        Assert.Equal(mine, View(room, 5).GetProperty("Highlights")[0].GetProperty("Image").GetString());
    }

    [Fact]
    public void Photo_challenge_gives_bots_a_placeholder_picture()
    {
        var room = new Room("TEST", [GameOf(new PhotoRound(), "p", Q(new { id = "f1", prompt = "nešto crveno" }))], new ScoringConfig(), random: new Random(1));
        var ana = room.Join("Ana").Player!;
        ana.ConnectionId = "conn-Ana";
        Assert.True(room.AddBot() && room.AddBot());
        Assert.True(room.Start(At(0)) && room.Next(At(0)));
        room.Tick(At(15)); // the bots "take" theirs
        Assert.Equal("Shoot", room.Phase);
        Assert.Null(room.SubmitPhoto(ana, Jpeg, At(16)));
        Assert.Equal("Vote", room.Phase);
        Assert.Equal(3, View(room, 17).GetProperty("Question").GetProperty("Gallery").GetArrayLength());
    }

    [Fact]
    public void A_picture_posted_over_http_is_answered_with_a_status()
    {
        var service = Service([GameOf(new PhotoRound(), "p", Q(new { id = "f1", prompt = "nešto crveno" }))]);
        var room = service.Create();
        var ana = service.Act(room, (r, _) => r.Join("Ana").Player!);
        service.Act(room, (r, _) => r.Join("Ivo").Player != null && r.Join("Mia").Player != null);
        Assert.Equal(409, service.Photo(room.Code, ana.Token, Jpeg)); // no photo game running
        service.Act(room, (r, now) => r.Start(now) && r.Next(now));
        Assert.Equal("Shoot", room.Phase);

        Assert.Equal(400, service.Photo(room.Code, ana.Token, [1, 2, 3, 4, 5]));
        Assert.Equal(400, service.Photo(room.Code, ana.Token, [0xFF, 0xD8, .. new byte[Room.MaxPhotoGameBytes]]));
        Assert.Equal(404, service.Photo(room.Code, "nobody", Jpeg));
        Assert.Equal(404, service.Photo("XXXX", ana.Token, Jpeg));
        Assert.Equal(200, service.Photo(room.Code, ana.Token, Jpeg));
        Assert.Equal(409, service.Photo(room.Code, ana.Token, Jpeg)); // one each
        var sent = room.Export().Players.Count; // the room is still there and in one piece
        Assert.Equal(3, sent);
        Assert.Null(service.Photo(room.Code, "guess"));
    }

    // ---- 2. twists ----

    [Fact]
    public void A_twist_is_drawn_with_every_table_and_changes_the_next_game()
    {
        var seen = new HashSet<string>();
        for (var seed = 1; seed <= 60 && seen.Count < 5; seed++)
        {
            var (room, p) = Play([Game("a", 1), Game("b", 1), Game("c", 1)], players: 2, config: With(c => c with { Twists = true }), seed: seed);
            Assert.Equal(JsonValueKind.Null, View(room, 0).GetProperty("Twist").ValueKind); // none before the first game
            room.Submit(p[0], J(1), At(0));
            room.Submit(p[1], J(0), At(0));
            room.Next(At(1));
            Assert.Equal(Phases.Scoreboard, room.Phase);
            var title = View(room, 1, p[1]).GetProperty("Twist").GetProperty("Title").GetString()!;
            Assert.NotEmpty(View(room, 1).GetProperty("Twist").GetProperty("Text").GetString()!);
            seen.Add(title);
            Assert.Equal(title == "Robin Hood" ? [500, 500] : [1000, 0], p.Select(x => x.Score)); // Robin Hood acts at once

            room.Next(At(2)); // last place picks the next game
            Assert.Equal(Phases.RoundPick, room.Phase);
            room.Tick(At(30));
            Assert.Equal(title, View(room, 30).GetProperty("Twist").GetProperty("Title").GetString()); // still up on the intro
            room.Next(At(100));
            Assert.Equal("Question", room.Phase);
            Assert.Equal(title == "Brzi sat" ? At(114) : At(120), room.Deadline);

            var before = p[0].Score;
            room.Submit(p[0], J(1), At(100)); // Ana leads (or shares the lead) and did not pick this game
            room.Submit(p[1], J(0), At(100));
            Assert.Equal(Phases.Reveal, room.Phase);
            Assert.Equal(title switch { "Dvostruki bodovi" => 2000, "Uteg za vodećeg" => 500, _ => 1000 }, p[0].Score - before);
            var reveal = View(room, 101);
            Assert.Equal(title != "Naslijepo", reveal.GetProperty("ShowPoints").GetBoolean());
            Assert.Equal(title == "Naslijepo", reveal.GetProperty("Players")[0].GetProperty("Gain").ValueKind == JsonValueKind.Null);

            room.Next(At(102));
            Assert.Equal(Phases.Scoreboard, room.Phase);
            Assert.True(View(room, 102).GetProperty("ShowPoints").GetBoolean()); // the table shows everything again
            Assert.Equal(JsonValueKind.Object, View(room, 102).GetProperty("Twist").ValueKind); // and brings the next card
        }
        Assert.Equal(["Brzi sat", "Dvostruki bodovi", "Naslijepo", "Robin Hood", "Uteg za vodećeg"], seen.Order(StringComparer.Ordinal));

        var (plain, q) = Play([Game("a", 1), Game("b", 1)], players: 2, config: With(c => c)); // off unless the host turns it on
        plain.Submit(q[0], J(1), At(0));
        plain.Submit(q[1], J(0), At(0));
        plain.Next(At(1));
        Assert.Equal(JsonValueKind.Null, View(plain, 1).GetProperty("Twist").ValueKind);
    }

    // ---- 3. own questions ----

    [Fact]
    public void Own_questions_are_validated_saved_and_asked_first()
    {
        Round[] library =
        [
            Game("kviz", 3) is var quiz ? quiz with { Def = quiz.Def with { DefaultQuestions = 1 } } : null!,
            GameOf(new EstimateRound(), "broj", Q(new { id = "e1", prompt = "Koliko?", answer = "10" })),
            GameOf(new MapRound(), "karta", Q(new { id = "m1", prompt = "Gdje?", answer = "Zagreb", lat = 45.8, lng = 16.0 })),
        ];
        var service = Service(library);
        var games = J(service.OwnQuestions("hr")).GetProperty("games").EnumerateArray().ToList();
        Assert.Equal([("kviz", "choice"), ("broj", "number")], games.Select(g => (g.GetProperty("id").GetString()!, g.GetProperty("form").GetString()!)));

        var bad = J(service.SaveOwnQuestion("hr", "kviz", new("", "Glavni grad?", "Zagreb", ["Split", "Rijeka"], null, null) { Id = null }));
        Assert.False(bad.GetProperty("ok").GetBoolean()); // the answer is not among the options
        Assert.NotEmpty(bad.GetProperty("error").GetString()!);
        Assert.False(J(service.SaveOwnQuestion("hr", "karta", new(null, "Gdje?", "Split", null, null, null))).GetProperty("ok").GetBoolean());

        var saved = J(service.SaveOwnQuestion("hr", "kviz", new(null, " Glavni grad? ", "Zagreb", ["Split", "Zagreb"], null, null)));
        Assert.Equal((true, "own-1"), (saved.GetProperty("ok").GetBoolean(), saved.GetProperty("id").GetString()));
        Assert.True(J(service.SaveOwnQuestion("hr", "broj", new(null, "Koliko je sati?", "12", null, null, "h"))).GetProperty("ok").GetBoolean());
        Assert.True(J(service.SaveOwnQuestion("hr", "kviz", new("own-1", "Glavni grad Hrvatske?", "Zagreb", ["Split", "Zagreb"], null, null))).GetProperty("ok").GetBoolean()); // changed in place
        Assert.True(File.Exists(Path.Combine(dir, "own", "hr", "kviz.json")));

        // The next game started asks it, before the questions that came with the game.
        var room = service.Create();
        service.Act(room, (r, now) => r.Join("Ana").Player != null && r.Play(["kviz"], now) && r.Next(now));
        Assert.Equal("Glavni grad Hrvatske?", JsonSerializer.SerializeToElement(room.Snapshot(DateTimeOffset.UtcNow)).GetProperty("Question").GetProperty("Prompt").GetString());

        // After a restart it is read back from its file.
        var again = Service(library);
        again.LoadOwnQuestions();
        var kept = J(again.OwnQuestions("hr")).GetProperty("games").EnumerateArray().ToList();
        Assert.Equal("Glavni grad Hrvatske?", kept[0].GetProperty("questions")[0].GetProperty("prompt").GetString());
        Assert.Equal("h", kept[1].GetProperty("questions")[0].GetProperty("unit").GetString());
        Assert.True(again.DeleteOwnQuestion("hr", "kviz", "own-1"));
        Assert.False(again.DeleteOwnQuestion("hr", "kviz", "own-1"));
        Assert.Empty(J(again.OwnQuestions("hr")).GetProperty("games")[0].GetProperty("questions").EnumerateArray());
    }

    // ---- 4. without a TV ----

    [Fact]
    public void Without_a_tv_every_phone_gets_what_the_tv_would_show()
    {
        var (room, p) = Play([Game("a", 1)], config: With(c => c with { NoTv = true }));
        var phone = View(room, 1, p[1]);
        Assert.True(phone.GetProperty("NoTv").GetBoolean());
        Assert.Equal("a1?", phone.GetProperty("Question").GetProperty("Prompt").GetString());
        Assert.Equal(View(room, 1).GetProperty("Question").GetRawText(), phone.GetProperty("Question").GetRawText());

        var (usual, q) = Play([Game("a", 1)]);
        Assert.Equal(JsonValueKind.Null, View(usual, 1, q[1]).GetProperty("Question").ValueKind);
        Assert.False(View(usual, 1, q[1]).GetProperty("NoTv").GetBoolean());
    }

    // ---- 5. difficulty ----

    [Fact]
    public void Difficulty_prefers_its_levels_but_never_leaves_a_game_short()
    {
        var levels = new int?[] { 1, 1, null, 3, 3, 3 };
        Round Leveled(int questions) => GameOf(Choice, "g", [.. levels.Select((level, i) =>
            Q(new { id = $"q{i}", prompt = $"L{level ?? 2}-{i}", answer = "B", options = new[] { "A", "B" }, level }))]) is var game
            ? game with { Def = game.Def with { DefaultQuestions = questions } } : null!;

        List<int> Asked(int difficulty, int questions, int seed)
        {
            var (room, _) = Play([Leveled(questions)], players: 1, config: With(c => c with { Difficulty = difficulty }), seed: seed);
            var asked = new List<int>();
            for (var t = 100; room.Phase != Phases.FinalResults; t += 100)
            {
                if (room.Phase == "Question") asked.Add(View(room, t).GetProperty("Question").GetProperty("Prompt").GetString()![1] - '0');
                if (room.Deadline != null) room.Tick(At(t));
                else room.Next(At(t));
            }
            return asked;
        }

        for (var seed = 1; seed <= 10; seed++)
        {
            Assert.All(Asked(1, 3, seed), level => Assert.True(level <= 2)); // easier: levels 1 and 2 (no level counts as 2)
            Assert.All(Asked(2, 4, seed), level => Assert.True(level >= 2)); // harder: levels 2 and 3
        }
        Assert.Equal(5, Asked(1, 5, 1).Count); // more wanted than the easy ones: the rest come from the others
        Assert.Contains(3, Asked(1, 5, 1));

        File.WriteAllText(Path.Combine(dir, "g.json"), """
            { "roundType": "choice", "id": "g", "title": "Igra", "timeLimitSeconds": 20,
              "questions": [ { "id": "q1", "prompt": "?", "answer": "B", "options": ["A", "B"], "level": 4 } ] }
            """);
        Assert.Contains("level", Assert.Single(ContentLoader.Load(dir, RoundTypes.All).Errors));
    }

    // ---- 6. the team goal ----

    [Fact]
    public void A_team_goal_reached_together_pays_everybody_a_bonus()
    {
        var (room, p) = Play([Game("a", 2)], players: 2, config: With(c => c with { TeamGoal = true }));
        var goal = View(room, 0, p[0]).GetProperty("Goal");
        Assert.Equal((1600, 0, 300, false), (goal.GetProperty("Target").GetInt32(), goal.GetProperty("Reached").GetInt32(), goal.GetProperty("Bonus").GetInt32(), goal.GetProperty("Done").GetBoolean())); // 2 players × 2 questions × 400

        foreach (var player in p) room.Submit(player, J(1), At(0));
        goal = View(room, 1).GetProperty("Goal");
        Assert.Equal((2000, false), (goal.GetProperty("Reached").GetInt32(), goal.GetProperty("Done").GetBoolean())); // there already, but it is settled on the last question
        room.Next(At(2));
        foreach (var player in p) room.Submit(player, J(0), At(3));

        Assert.Equal(Phases.Reveal, room.Phase);
        Assert.True(View(room, 4).GetProperty("Goal").GetProperty("Done").GetBoolean());
        Assert.Equal([1300, 1300], p.Select(x => x.Score));

        var (missed, q) = Play([Game("a", 2)], players: 2, config: With(c => c with { TeamGoal = true }));
        missed.Submit(q[0], J(1), At(0));
        missed.Submit(q[1], J(0), At(0));
        missed.Next(At(1));
        foreach (var player in q) missed.Submit(player, J(0), At(2));
        Assert.False(View(missed, 3).GetProperty("Goal").GetProperty("Done").GetBoolean());
        Assert.Equal([1000, 0], q.Select(x => x.Score));

        var (off, _) = Play([Game("a", 1)], players: 2);
        Assert.Equal(JsonValueKind.Null, View(off, 0).GetProperty("Goal").ValueKind);
    }
}
