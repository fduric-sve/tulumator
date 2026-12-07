using System.Text.Json;
using Trivia.Content;
using Trivia.Game;
using static Trivia.Tests.Kit;

namespace Trivia.Tests;

/// <summary>Games where players write the content: Collecting and Voting steps, nobody votes for themselves.</summary>
public class Phase3Tests
{
    static List<string> Options(Room room, Player player, double at = 1) =>
        [.. View(room, at, player).GetProperty("Input").GetProperty("Options").EnumerateArray().Select(o => o.GetString()!)];

    static bool HasInput(Room room, Player player, double at = 1) => View(room, at, player).GetProperty("Input").ValueKind != JsonValueKind.Null;

    /// <summary>Submits the option with the given text from the player's own list.</summary>
    static void Pick(Room room, Player player, string option, double at)
    {
        var index = Options(room, player, at).IndexOf(option);
        Assert.True(index >= 0, $"{player.Name} has no option \"{option}\"");
        Assert.Null(room.Submit(player, J(index), At(at)));
    }

    // ---- Bluff ----

    static readonly QuestionDef Hard = Q(new { id = "b1", prompt = "Kako se zove strah od dugih riječi?", answer = "Hipopotomonstroseskvipedaliofobija" });

    [Theory]
    [InlineData(3)]
    [InlineData(6)]
    public void Bluff_merges_equal_lies_hides_your_own_and_scores_truth_and_fooling(int playerCount)
    {
        var (room, p) = Play(new BluffRound(), [Hard], playerCount);
        Assert.Equal("Collecting", room.Phase);

        Assert.NotNull(room.Submit(p[0], J("hipopotomonstroseskvipedaliofobija"), At(1))); // the truth: write something else
        Assert.Null(room.Submit(p[0], J("Dugofobija"), At(2)));
        Assert.Null(room.Submit(p[1], J("dugofobija!"), At(3)));                            // same lie as Ana
        Assert.DoesNotContain("Hipopoto", View(room, 3).GetRawText());                      // truth stays secret
        room.Tick(At(20));                                                                  // the rest never hand anything in

        Assert.Equal("Voting", room.Phase);
        Assert.Equal(2, View(room, 21).GetProperty("Question").GetProperty("Options").GetArrayLength()); // merged lie + truth
        Assert.Equal([Hard.Answer!.ToUpperInvariant()], Options(room, p[0], 21));           // own lie is not offered; everything is in capitals
        Assert.Equal(2, Options(room, p[2], 21).Count);

        Pick(room, p[0], Hard.Answer!.ToUpperInvariant(), 21);
        Pick(room, p[2], "DUGOFOBIJA", 22);
        room.Tick(At(40));

        Assert.Equal(Phases.Reveal, room.Phase);
        Assert.Equal(1000 + 500, p[0].Score); // found the truth, and Mia fell for the shared lie
        Assert.Equal(500, p[1].Score);
        Assert.Equal(0, p[2].Score);
        Assert.Contains("laž: Ana, Ivo", View(room, 41).GetRawText());
    }

    // ---- Who of us ----

    [Fact]
    public void Who_of_us_counts_votes_and_never_offers_yourself()
    {
        var (room, p) = Play(new WhoOfUsRound(), [Q(new { id = "w1", prompt = "Tko bi najvjerojatnije zakasnio na vlastito vjenčanje?" })], players: 4);
        Assert.DoesNotContain("Ana", Options(room, p[0]));
        Assert.Equal(3, Options(room, p[0]).Count);

        Pick(room, p[0], "Ivo", 1);
        Pick(room, p[1], "Mia", 2);
        Pick(room, p[2], "Ivo", 3);
        Pick(room, p[3], "Ivo", 4);

        Assert.Equal(Phases.Reveal, room.Phase);
        Assert.Equal([0, 900, 300, 0], p.Select(x => x.Score));
        var top = View(room, 5).GetProperty("Question").GetProperty("Options")[0];
        Assert.Equal("Ivo", top.GetProperty("Text").GetString());
        Assert.Equal(3, top.GetProperty("Players").GetArrayLength());
    }

    // ---- Herd ----

    [Fact]
    public void Herd_rewards_the_largest_group_and_host_can_merge_answers()
    {
        var (room, p) = Play(new HerdRound(), [Q(new { id = "h1", prompt = "Nabroji voće." })], players: 5);
        room.Submit(p[0], J("Jabuka"), At(1));
        room.Submit(p[1], J("jabuka!"), At(1));
        room.Submit(p[2], J("Kruška"), At(1));
        room.Submit(p[3], J("kruske"), At(1));  // different spelling: its own group until the host merges it
        room.Submit(p[4], J("Šljiva"), At(1));

        Assert.Equal(Phases.Reveal, room.Phase);
        Assert.Equal([500, 500, 0, 0, 0], p.Select(x => x.Score));

        var answers = View(room, 2).GetProperty("Question").GetProperty("Answers").EnumerateArray().ToList();
        Assert.True(room.HostAction(answers.Single(a => a.GetProperty("Text").GetString() == "kruske").GetProperty("Action")));
        Assert.True(room.HostAction(answers.Single(a => a.GetProperty("Text").GetString() == "Kruška").GetProperty("Action")));

        Assert.Equal([500, 500, 500, 500, 0], p.Select(x => x.Score)); // two groups of two now tie for largest
        Assert.Equal(3, View(room, 2).GetProperty("Question").GetProperty("Answers").GetArrayLength());
    }

    [Fact]
    public void Herd_gives_nothing_when_no_two_answers_match()
    {
        var (room, p) = Play(new HerdRound(), [Q(new { id = "h1", prompt = "?" })]);
        room.Submit(p[0], J("a"), At(1));
        room.Submit(p[1], J("b"), At(1));
        room.Tick(At(20));
        Assert.All(p, x => Assert.Equal(0, x.Score));
    }

    // ---- Whose answer ----

    [Fact]
    public void Whose_answer_goes_through_each_answer_and_skips_players_who_wrote_nothing()
    {
        var (room, p) = Play(new WhoseAnswerRound(), [Q(new { id = "wa", prompt = "Koja ti je najgora navika?" })]);
        room.Submit(p[0], J("Grickam nokte"), At(1));
        room.Submit(p[1], J("Kasnim"), At(2));
        room.Tick(At(20)); // Mia hands in nothing

        var seen = new List<string>();
        for (var t = 21; room.Phase != Phases.Reveal; t += 10)
        {
            Assert.True(t < 200, "the question never ends");
            var index = int.Parse(room.Phase.Split('#')[1]);
            if (room.Phase.StartsWith("Guess#"))
            {
                var text = View(room, t).GetProperty("Question").GetProperty("Prompt").GetString()!;
                var author = text.Contains("nokte") ? p[0] : p[1];
                seen.Add(author.Name);
                Assert.False(HasInput(room, author, t));                 // the author sits this one out
                Assert.DoesNotContain(author.Name, View(room, t).GetRawText().Split("\"Players\"")[0]); // and is not named on the TV yet
                foreach (var guesser in p.Where(x => x != author))
                {
                    Assert.DoesNotContain(guesser.Name, Options(room, guesser, t));
                    Pick(room, guesser, guesser == p[2] ? author.Name : p.First(x => x != author && x != guesser).Name, t);
                }
            }
            else
            {
                Assert.Null(room.Deadline); // Show: waits for the host
                Assert.Contains("correct", View(room, t).GetRawText());
                room.Next(At(t));
            }
        }

        Assert.Equal(["Ana", "Ivo"], seen.Order());
        Assert.Equal([0, 0, 1000], p.Select(x => x.Score)); // only Mia guessed right, twice
    }

    // ---- Two truths and a lie ----

    [Fact]
    public void Two_truths_scores_finding_the_lie_and_fooling_others()
    {
        var (room, p) = Play(new TwoTruthsRound(), [Q(new { id = "tt", prompt = "Dvije istine i jedna laž o tebi." })]);
        Assert.Equal("truths", View(room, 1, p[0]).GetProperty("Input").GetProperty("Type").GetString());

        Assert.NotNull(room.Submit(p[0], J(new { statements = new[] { "a", "", "c" }, lie = 0 }), At(1)));
        Assert.NotNull(room.Submit(p[0], J(new { statements = new[] { "a", "b", "c" } }), At(1)));
        Assert.Null(room.Submit(p[0], J(new { statements = new[] { "Imam psa", "Bio sam u Japanu", "Znam žonglirati" }, lie = 1 }), At(2)));
        room.Tick(At(20));

        Assert.Equal("Guess#0", room.Phase);
        Assert.False(HasInput(room, p[0], 21));
        Assert.Equal(3, Options(room, p[1], 21).Count);
        Pick(room, p[1], "Bio sam u Japanu", 21);
        Pick(room, p[2], "Imam psa", 22);

        Assert.Equal("Show#0", room.Phase);
        Assert.Contains("laž", View(room, 23).GetRawText());
        room.Next(At(23));

        Assert.Equal(Phases.Reveal, room.Phase);
        Assert.Equal([300, 500, 0], p.Select(x => x.Score)); // Ana fooled Mia; Ivo found the lie
    }

    // ---- Describe badly ----

    static QuestionDef[] Films() => [.. new[] { "Titanic", "Matrix", "Shrek", "Rocky", "Alien", "Jaws" }.Select(t => Q(new { id = t, answer = t }))];

    [Fact]
    public void Describe_badly_gives_everyone_a_different_title_and_scores_guesses()
    {
        var (room, p) = Play(new DescribeRound(), Films());
        var titles = p.Select(x => View(room, 1, x).GetProperty("Input").GetProperty("Label").GetString()!.Split(": ")[1]).ToList();
        Assert.Equal(3, titles.Distinct().Count());
        Assert.DoesNotContain(titles[0], View(room, 1).GetRawText()); // the TV does not give titles away

        room.Submit(p[0], J("Opis jedan"), At(1));
        room.Tick(At(20));

        Assert.Equal("Guess#0", room.Phase);
        Assert.False(HasInput(room, p[0], 21));
        Assert.Null(room.Submit(p[1], J(titles[0].ToLowerInvariant()), At(20))); // right, at full time
        Assert.Null(room.Submit(p[2], J("nemam pojma"), At(21)));

        Assert.Equal("Show#0", room.Phase);
        Assert.Equal(titles[0], View(room, 22).GetProperty("Question").GetProperty("Answer").GetString());
        var wrong = View(room, 22).GetProperty("Question").GetProperty("Answers").EnumerateArray().Single(a => a.GetProperty("State").GetString() == "bad");
        Assert.True(room.HostAction(wrong.GetProperty("Action"))); // host accepts Mia's guess after all
        room.Next(At(23));

        Assert.Equal(Phases.Reveal, room.Phase);
        Assert.Equal(0, p[0].Score);    // everybody got it: too plain a description pays its author nothing
        Assert.Equal(1000, p[1].Score);
        Assert.True(p[2].Score is > 900 and < 1000);
    }

    [Fact]
    public void Describe_badly_uses_several_titles_per_question()
    {
        var round = new DescribeRound();
        Assert.Equal(1, round.MaxQuestions(GameOf(round, "d", Films()).Def));
        Assert.Equal(2, round.MaxQuestions(GameOf(round, "d", [.. Enumerable.Range(0, 16).Select(i => Q(new { id = $"f{i}", answer = $"Film {i}" }))]).Def));
        Assert.NotEmpty(round.Validate(Q(new { id = "x" })));
    }

    // ---- Shared behaviour ----

    [Fact]
    public void A_question_where_nobody_writes_anything_still_reaches_reveal()
    {
        foreach (IRoundType type in new IRoundType[] { new BluffRound(), new WhoseAnswerRound(), new TwoTruthsRound(), new DescribeRound(), new CaptionRound(), new HerdRound() })
        {
            var (room, p) = Play(type, [Q(new { id = "q", prompt = "?", answer = "Odgovor" })]);
            for (var t = 100; room.Phase != Phases.Reveal; t += 100)
            {
                Assert.True(t < 2000, $"{type.Id} never ends");
                if (room.Deadline != null) room.Tick(At(t)); else room.Next(At(t));
                _ = View(room, t);
                _ = View(room, t, p[0]);
            }
            Assert.All(p, x => Assert.Equal(0, x.Score));
        }
    }

    [Fact]
    public void Caption_votes_exclude_your_own_entry()
    {
        var (room, p) = Play(new CaptionRound(), [Q(new { id = "c", prompt = "Natpis za sliku" })]);
        room.Submit(p[0], J("Ponedjeljak ujutro"), At(1));
        room.Submit(p[1], J("Kad vidiš račun"), At(1));
        room.Submit(p[2], J("Ja na dijeti"), At(1));

        Assert.Equal("Voting", room.Phase);
        Assert.DoesNotContain("Ponedjeljak ujutro", Options(room, p[0], 2));
        Assert.DoesNotContain("Ana", View(room, 2).GetProperty("Question").GetRawText()); // anonymous while voting
        Pick(room, p[0], "Ja na dijeti", 2);
        Pick(room, p[1], "Ja na dijeti", 2);
        Pick(room, p[2], "Kad vidiš račun", 2);

        Assert.Equal([0, 300, 600], p.Select(x => x.Score));
    }
}
