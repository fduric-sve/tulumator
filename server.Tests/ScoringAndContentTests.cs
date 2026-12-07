using Trivia.Content;
using Trivia.Game;

namespace Trivia.Tests;

public class ScoringTests
{
    [Theory]
    [InlineData(1.0, 1000)]
    [InlineData(0.5, 750)]
    [InlineData(0.25, 625)]
    [InlineData(0.0, 500)]
    [InlineData(1.7, 1000)] // clamped
    [InlineData(-0.2, 500)] // clamped
    public void Speed_bonus_is_linear_in_remaining_time(double remainingFraction, int expected) =>
        Assert.Equal(expected, Scoring.Speed(new ScoringConfig(), remainingFraction));

    [Fact]
    public void Values_come_from_config()
    {
        Assert.Equal(250, Scoring.Speed(new ScoringConfig { Correct = 100, SpeedBonusMax = 300 }, 0.5));
        Assert.Equal(175, Scoring.Speed(new ScoringConfig { Correct = 100, SpeedBonusMax = 300 }, 0.5, typed: true)); // a typed answer: half the bonus
    }
}

public class ContentTests : IDisposable
{
    readonly string dir = Directory.CreateTempSubdirectory("trivia-content").FullName;

    public void Dispose() => Directory.Delete(dir, recursive: true);

    (List<Round> Rounds, List<string> Errors) Load(params (string File, string Json)[] files)
    {
        foreach (var (file, json) in files) File.WriteAllText(Path.Combine(dir, file), json);
        return ContentLoader.Load(dir, RoundTypes.All);
    }

    const string Valid = """
        {
          "roundType": "choice", "id": "quiz", "title": "Kviz", "intro": null, "timeLimitSeconds": 20,
          "questions": [
            { "id": "q1", "prompt": "Pitanje?", "image": null, "answer": "B", "accepted": null, "options": ["A", "B"], "funFact": null, "placeholder": true }
          ]
        }
        """;

    [Fact]
    public void Valid_file_loads()
    {
        var (rounds, errors) = Load(("quiz.json", Valid));

        Assert.Empty(errors);
        var round = Assert.Single(rounds);
        Assert.Equal("Kviz", round.Def.Title);
        Assert.IsType<QuizRound>(round.Type);
        Assert.True(round.Def.Questions[0].Placeholder);
    }

    [Fact]
    public void Errors_name_the_file_the_question_and_the_field()
    {
        var (rounds, errors) = Load(("broken.json", """
            {
              "roundType": "choice", "id": "quiz", "title": "", "timeLimitSeconds": 0,
              "questions": [
                { "id": "q1", "prompt": "Pitanje?", "answer": "X", "options": ["A", "B"] },
                { "id": "q1", "prompt": "", "answer": "A", "options": ["A"] },
                { "prompt": "Bez id-a?", "options": ["A", "B"] }
              ]
            }
            """));

        Assert.Empty(rounds);
        Assert.All(errors, e => Assert.StartsWith("broken.json: ", e));
        Assert.Contains(errors, e => e.Contains("\"title\""));
        Assert.Contains(errors, e => e.Contains("\"timeLimitSeconds\""));
        Assert.Contains(errors, e => e.Contains("pitanje \"q1\"") && e.Contains("\"answer\" mora biti jednak"));
        Assert.Contains(errors, e => e.Contains("pitanje \"q1\"") && e.Contains("ponavlja"));
        Assert.Contains(errors, e => e.Contains("pitanje \"q1\"") && e.Contains("\"prompt\""));
        Assert.Contains(errors, e => e.Contains("pitanje \"q1\"") && e.Contains("2 do 6"));
        Assert.Contains(errors, e => e.Contains("pitanje #3") && e.Contains("\"id\""));
        Assert.Contains(errors, e => e.Contains("pitanje #3") && e.Contains("\"answer\""));
    }

    [Fact]
    public void Bad_json_unknown_type_and_duplicate_ids_are_reported_per_file()
    {
        var (rounds, errors) = Load(
            ("a.json", Valid),
            ("b.json", Valid),
            ("c.json", "{ not json"),
            ("d.json", Valid.Replace("\"choice\"", "\"karaoke\"").Replace("\"quiz\"", "\"other\"")));

        Assert.Single(rounds);
        Assert.Contains(errors, e => e.StartsWith("b.json: ") && e.Contains("već koristi"));
        Assert.Contains(errors, e => e.StartsWith("c.json: ") && e.Contains("neispravan JSON"));
        Assert.Contains(errors, e => e.StartsWith("d.json: ") && e.Contains("karaoke"));
    }

    [Fact]
    public void Missing_or_empty_folder_is_an_error()
    {
        Assert.NotEmpty(Load().Errors);
        Assert.NotEmpty(ContentLoader.Load(Path.Combine(dir, "nope"), RoundTypes.All).Errors);
    }

    [Fact]
    public void Shipped_content_is_valid()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root != null && !Directory.Exists(Path.Combine(root.FullName, "content"))) root = root.Parent;
        Assert.NotNull(root);

        var (rounds, errors) = ContentLoader.Load(Path.Combine(root.FullName, "content"), RoundTypes.All);

        Assert.Empty(errors);
        Assert.NotEmpty(rounds);
    }
}
