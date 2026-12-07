using System.Text.Json;
using Trivia.Content;
using Trivia.Game;
using static Trivia.Tests.Kit;

namespace Trivia.Tests;

public class TextMatchTests
{
    [Theory]
    [InlineData("  Čćšžđ,   RIJEČ!  ", "ccszd rijec")]
    [InlineData("L.O.T.R.", "lotr")]
    [InlineData("Spider-Man: Daleko od kuće", "spiderman daleko od kuce")]
    public void Normalize_strips_case_diacritics_punctuation_and_extra_spaces(string input, string expected) =>
        Assert.Equal(expected, TextMatch.Normalize(input));

    [Theory]
    [InlineData("Gospodar Prstenova!", true)]   // case and punctuation
    [InlineData("gospodar prstenva", true)]     // one typo in a long answer
    [InlineData("gospodra prstenva", false)]    // too many edits (a swap counts as two)
    [InlineData("LOTR", true)]                  // accepted alias
    [InlineData("lotl", true)]                  // one typo in a short answer
    [InlineData("lott r", true)]                // spacing does not matter
    [InlineData("loop", false)]
    [InlineData("gospodarprstenova", true)]
    [InlineData("", false)]
    [InlineData("?!", false)]
    public void Matches_accepted_answers_with_small_typos(string input, bool expected) =>
        Assert.Equal(expected, TextMatch.Matches(input, ["Gospodar prstenova", "LOTR", "Lord of the Rings"]));

    [Theory]
    [InlineData("1985", "1984", false)] // numbers must be exact
    [InlineData("at", "It", false)]     // so must very short answers
    [InlineData("it", "It", true)]
    [InlineData("šešir", "Sesir", true)]
    public void Matches_is_strict_where_a_typo_changes_the_meaning(string input, string answer, bool expected) =>
        Assert.Equal(expected, TextMatch.Matches(input, [answer]));

    [Theory]
    [InlineData("kitten", "sitting", 3)]
    [InlineData("", "abc", 3)]
    [InlineData("isto", "isto", 0)]
    public void Levenshtein_distance(string a, string b, int expected) => Assert.Equal(expected, TextMatch.Levenshtein(a, b));
}

public class TextGuessTests
{
    static readonly QuestionDef Movie = Q(new { id = "m1", prompt = "Čovjek baca nakit u vulkan.", answer = "Gospodar prstenova", accepted = new[] { "lotr" } });

    [Fact]
    public void Typed_answers_are_matched_and_scored_by_speed()
    {
        var (room, p) = Play(new QuizRound("text-guess"), [Movie]);
        Assert.Equal("text", View(room, 1, p[0]).GetProperty("Input").GetProperty("Type").GetString());

        Assert.Null(room.Submit(p[0], J("gospodar prstenva"), At(0)));
        Assert.Null(room.Submit(p[1], J("LOTR"), At(10)));
        Assert.NotNull(room.Submit(p[2], J("   "), At(11)));
        Assert.Null(room.Submit(p[2], J("Hobit"), At(12)));

        Assert.Equal(Phases.Reveal, room.Phase);
        Assert.Equal([750, 625, 0], p.Select(x => x.Score)); // typed: half the speed bonus
    }

    [Fact]
    public void Host_sees_every_answer_at_reveal_and_can_flip_a_verdict()
    {
        var (room, p) = Play(new QuizRound("text-guess"), [Movie]);
        room.Submit(p[0], J("LOTR"), At(0));
        room.Submit(p[1], J("Gospodar prstena 2"), At(10)); // too far off for the matcher
        Assert.DoesNotContain("Gospodar prstenova", View(room, 11).GetRawText());
        room.Tick(At(20));

        var answers = View(room, 21).GetProperty("Question").GetProperty("Answers").EnumerateArray().ToList();
        Assert.Equal(["LOTR", "Gospodar prstena 2"], answers.Select(a => a.GetProperty("Text").GetString()));
        Assert.Equal(["good", "bad"], answers.Select(a => a.GetProperty("State").GetString()));

        Assert.True(room.HostAction(answers[1].GetProperty("Action"))); // accept Ivo's answer
        Assert.Equal(625, p[1].Score);
        Assert.Equal("good", View(room, 21, p[1]).GetProperty("Reveal").GetProperty("Tone").GetString());

        var flipped = View(room, 21).GetProperty("Question").GetProperty("Answers")[0].GetProperty("Action");
        Assert.True(room.HostAction(flipped)); // and take Ana's away
        Assert.Equal(0, p[0].Score);
        Assert.True(room.HostAction(View(room, 21).GetProperty("Question").GetProperty("Answers")[0].GetProperty("Action")));
        Assert.Equal(750, p[0].Score); // flipping back restores exactly the same points
    }

    [Fact]
    public void A_question_with_options_is_played_as_a_choice_even_in_a_text_game()
    {
        var (room, p) = Play(new QuizRound("text-guess"), [Q(new { id = "c", prompt = "?", answer = "B", options = new[] { "A", "B" } })]);
        Assert.Equal("choice", View(room, 1, p[0]).GetProperty("Input").GetProperty("Type").GetString());
        Assert.NotNull(room.Submit(p[0], J("B"), At(1)));
        Assert.Null(room.Submit(p[0], J(1), At(1)));
    }
}

public class EstimateTests
{
    static readonly QuestionDef Year = Q(new { id = "y", prompt = "Koje je godine…?", answer = "1984", min = 1900, max = 2025 });
    static readonly QuestionDef Count = Q(new { id = "n", prompt = "Koliko…?", answer = "1500", unit = "km" });

    [Fact]
    public void Closest_answers_score_by_rank_and_exact_gets_a_bonus()
    {
        var (room, p) = Play(new EstimateRound(), [Count], players: 4);
        Assert.Equal("number", View(room, 1, p[0]).GetProperty("Input").GetProperty("Type").GetString());

        room.Submit(p[0], J(1500), At(1)); // exact
        room.Submit(p[1], J(1400), At(1)); // 100 off
        room.Submit(p[2], J(1600), At(1)); // 100 off: shares second place
        room.Submit(p[3], J(9000), At(1));

        Assert.Equal(Phases.Reveal, room.Phase);
        Assert.Equal([1300, 700, 700, 300], p.Select(x => x.Score));
        var question = View(room, 2).GetProperty("Question");
        Assert.Equal("1500 km", question.GetProperty("Answer").GetString());
        Assert.Equal("u sridu!", question.GetProperty("Answers")[0].GetProperty("Note").GetString());
    }

    [Fact]
    public void Min_and_max_turn_the_input_into_a_slider_and_bound_the_answer()
    {
        var (room, p) = Play(new EstimateRound(), [Year]);
        var input = View(room, 1, p[0]).GetProperty("Input");
        Assert.Equal("slider", input.GetProperty("Type").GetString());
        Assert.Equal(1900, input.GetProperty("Min").GetDouble());
        Assert.Equal(2025, input.GetProperty("Max").GetDouble());

        Assert.NotNull(room.Submit(p[0], J(1850), At(1)));
        Assert.NotNull(room.Submit(p[0], J("1984"), At(1)));
        Assert.Null(room.Submit(p[0], J(1990), At(1)));
    }

    [Fact]
    public void Answer_must_be_a_number_inside_the_range()
    {
        var round = new EstimateRound();
        Assert.Empty(round.Validate(Year));
        Assert.NotEmpty(round.Validate(Q(new { id = "x", prompt = "?", answer = "puno" })));
        Assert.NotEmpty(round.Validate(Q(new { id = "x", prompt = "?", answer = "1800", min = 1900, max = 2025 })));
    }
}

public class PlaylistTests
{
    static QuestionDef[] Questions(string prefix, int count) =>
        [.. Enumerable.Range(1, count).Select(i => Q(new { id = $"{prefix}{i}", prompt = $"{prefix}{i}?", answer = "A", options = new[] { "A", "B" } }))];

    static readonly IRoundType Choice = new QuizRound("choice", requireOptions: true);
    static Round[] Library() => [GameOf(Choice, "a", Questions("a", 8)), GameOf(Choice, "b", Questions("b", 3)), GameOf(Choice, "c", Questions("c", 2))];

    static List<string> RoundsPlayed(Room room)
    {
        var titles = new List<string>();
        for (var t = 1; room.Phase != Phases.FinalResults && t < 500; t++)
        {
            if (room.Phase == Phases.RoundIntro) titles.Add($"{View(room, t).GetProperty("Round").GetProperty("Title").GetString()} x{View(room, t).GetProperty("Round").GetProperty("QuestionCount").GetInt32()}");
            if (room.Deadline != null) room.Tick(At(t * 100)); else room.Next(At(t * 100));
        }
        return titles;
    }

    [Fact]
    public void Default_playlist_is_every_game_with_up_to_five_questions()
    {
        var room = new Room("TEST", Library(), new ScoringConfig());
        room.Join("Ana");
        var lobby = View(room, 0).GetProperty("Lobby");
        Assert.Equal(3, lobby.GetProperty("Library").GetArrayLength());
        room.Start(At(0));
        Assert.Equal(["Igra a x5", "Igra b x3", "Igra c x2"], RoundsPlayed(room));
    }

    [Fact]
    public void Host_chooses_games_order_and_question_counts()
    {
        var room = new Room("TEST", Library(), new ScoringConfig());
        room.Join("Ana");
        Assert.True(room.Configure(new GameConfig([new("c", 1), new("nema-me", 3), new("a", 99), new("b", 0)])));
        room.Start(At(0));
        Assert.False(room.Configure(new GameConfig([new("a", 1)]))); // locked once the game runs
        Assert.Equal(["Igra c x1", "Igra a x8", "Igra b x1"], RoundsPlayed(room));
    }

    [Fact]
    public void Recommended_playlist_comes_from_config_and_empty_playlist_cannot_start()
    {
        var room = new Room("TEST", Library(), new ScoringConfig(), recommended: ["c", "a", "x"]);
        room.Join("Ana");
        Assert.Equal(["c", "a"], room.Config.Playlist!.Select(i => i.Id));

        room.Configure(new GameConfig([]));
        Assert.False(room.Start(At(0)));
        room.Configure(new GameConfig(View(room, 0).GetProperty("Lobby").GetProperty("Recommended").Deserialize<List<PlaylistItem>>()));
        Assert.True(room.Start(At(0)));
    }

    [Fact]
    public void Round_multiplier_scales_points()
    {
        var (room, p) = Play(Library(), config: new GameConfig([new("b", 1, 2)]));
        room.Submit(p[0], J(0), At(0));
        room.Tick(At(20));
        Assert.Equal(2000, p[0].Score);
        Assert.Equal(2, View(room, 21).GetProperty("Round").GetProperty("Multiplier").GetInt32());
    }

    [Fact]
    public void A_new_game_in_the_same_room_prefers_questions_not_yet_seen()
    {
        var room = new Room("TEST", Library(), new ScoringConfig(), random: new Random(7));
        room.Join("Ana");
        room.Configure(new GameConfig([new("a", 4)]));
        var seen = new List<string>();
        for (var game = 0; game < 2; game++)
        {
            room.Start(At(0));
            for (var t = 1; room.Phase != Phases.FinalResults; t++)
            {
                if (room.Deadline != null)
                {
                    seen.Add(View(room, t).GetProperty("Question").GetProperty("Prompt").GetString()!);
                    room.Tick(At(t * 100));
                }
                else room.Next(At(t * 100));
            }
            room.Next(At(0)); // Nova igra
        }
        Assert.Equal(8, seen.Distinct().Count());
        Assert.Equal(seen.Take(4).Order(), seen.Take(4)); // kept in file order
    }
}

public class ContentExtrasTests : IDisposable
{
    readonly string dir = Directory.CreateTempSubdirectory("trivia-content").FullName;
    public void Dispose() => Directory.Delete(dir, recursive: true);

    [Fact]
    public void Extra_fields_reach_the_module_and_missing_images_are_reported()
    {
        Directory.CreateDirectory(Path.Combine(dir, "media"));
        File.WriteAllText(Path.Combine(dir, "media", "ima.svg"), "<svg/>");
        File.WriteAllText(Path.Combine(dir, "years.json"), """
            { "roundType": "estimate", "id": "years", "title": "Godine", "timeLimitSeconds": 20, "defaultQuestions": 1, "effect": "blur",
              "questions": [
                { "id": "y1", "prompt": "?", "answer": "1984", "min": 1900, "max": 2025, "unit": "god.", "image": "ima.svg" },
                { "id": "y2", "prompt": "?", "answer": "1991", "image": "nema.svg" } ] }
            """);

        var (rounds, errors) = ContentLoader.Load(dir, RoundTypes.All);

        var error = Assert.Single(errors);
        Assert.Contains("years.json: pitanje \"y2\"", error);
        Assert.Contains("nema.svg", error);

        File.Delete(Path.Combine(dir, "years.json"));
        File.WriteAllText(Path.Combine(dir, "ok.json"), """
            { "roundType": "estimate", "id": "years", "title": "Godine", "timeLimitSeconds": 20, "defaultQuestions": 1, "effect": "blur",
              "questions": [ { "id": "y1", "prompt": "?", "answer": "1984", "min": 1900, "max": 2025, "unit": "god.", "image": "ima.svg" } ] }
            """);
        (rounds, errors) = ContentLoader.Load(dir, RoundTypes.All);
        Assert.Empty(errors);
        var def = Assert.Single(rounds).Def;
        Assert.Equal(1, def.DefaultQuestions);
        Assert.Equal("blur", def.Text("effect"));
        Assert.Equal(1900, def.Questions[0].Number("min"));
        Assert.Equal("god.", def.Questions[0].Text("unit"));
    }
}
