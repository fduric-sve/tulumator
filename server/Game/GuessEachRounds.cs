using System.Text.Json;
using Trivia.Content;

namespace Trivia.Game;

/// <summary>
/// Shape shared by games where everyone first writes something and then the group goes through the
/// entries one by one: Collecting → for each entry (Guess#i → Show#i) → Reveal with a summary.
/// A game may leave the Show steps out and keep everything for the summary.
/// The author of an entry sits out its guess. Entries of players who wrote nothing are simply skipped.
/// </summary>
public abstract class GuessEachRound : IRoundType
{
    protected const string Collect = "Collecting";
    const int GuessSeconds = 25;

    public abstract string Id { get; }

    public virtual IEnumerable<string> Validate(QuestionDef q)
    {
        if (string.IsNullOrWhiteSpace(q.Prompt)) yield return "nedostaje \"prompt\"";
    }

    public virtual int MaxQuestions(RoundDef round) => round.Questions.Count;
    public virtual int MinPlayers => 1;
    public virtual string? OwnForm => null;
    public int Par => 600; // several guesses per question
    /// <summary>Whether each entry is resolved on the TV right after its guesses; otherwise all of them wait for the summary.</summary>
    protected virtual bool ShowEach => true;

    public IReadOnlyList<Step> Steps(QuestionContext ctx)
    {
        var steps = new List<Step> { new(Collect, ctx.Round.TimeLimitSeconds) };
        if (ctx.Step == "") return steps; // nothing written yet
        for (var i = 0; i < Authors(ctx).Count; i++)
        {
            steps.Add(new($"Guess#{i}", GuessSeconds));
            if (ShowEach) steps.Add(new($"Show#{i}"));
        }
        return steps;
    }

    /// <summary>Players who wrote something, in the order their entries come up. Fixed when Collecting ends.</summary>
    protected static List<string> Authors(QuestionContext ctx) => ctx.Once("authors", () => ctx.Shuffle(ctx.For(Collect).Keys));

    /// <summary>For "Guess#2" or "Show#2": the kind of step and the index of the entry it is about.</summary>
    static (string Kind, int Index) Current(QuestionContext ctx) =>
        ctx.Step.Split('#') is [var kind, var index] ? (kind, int.Parse(index)) : (ctx.Step, -1);

    protected static JsonElement Entry(QuestionContext ctx, string author) => ctx.For(Collect)[author].Value;

    public InputSpec? Input(QuestionContext ctx, Player player) => Current(ctx) switch
    {
        (Collect, _) => CollectInput(ctx, player),
        ("Guess", var i) when Authors(ctx)[i] != player.Id => GuessInput(ctx, i, player),
        _ => null,
    };

    public string? Reject(QuestionContext ctx, Player player, JsonElement value) =>
        Current(ctx) is ("Guess", var i) ? RejectGuess(ctx, i, player, value) : RejectEntry(ctx, player, value);

    public Dictionary<string, int> Score(QuestionContext ctx)
    {
        var result = new Dictionary<string, int>();
        foreach (var (i, author) in Authors(ctx).Index())
        {
            var guesses = ctx.For($"Guess#{i}");
            var right = guesses.Where(g => IsRight(ctx, i, g.Key, g.Value)).ToList();
            foreach (var guess in right) result[guess.Key] = result.GetValueOrDefault(guess.Key) + GuesserPoints(ctx, guess.Value);
            var authorPoints = AuthorPoints(ctx, right.Count, guesses.Count - right.Count);
            if (authorPoints != 0) result[author] = result.GetValueOrDefault(author) + authorPoints;
        }
        return result;
    }

    public HostQuestion HostView(QuestionContext ctx) => Current(ctx) switch
    {
        (Collect, _) => CollectView(ctx),
        ("Guess", var i) => EntryView(ctx, i, shown: false),
        ("Show", var i) => EntryView(ctx, i, shown: true),
        _ => SummaryView(ctx),
    };

    public virtual bool HostAction(QuestionContext ctx, JsonElement action) => false;
    public virtual JsonElement? BotAnswer(QuestionContext ctx, Player bot, Random rng) => null;

    protected abstract InputSpec? CollectInput(QuestionContext ctx, Player player);
    protected abstract string? RejectEntry(QuestionContext ctx, Player player, JsonElement value);
    protected abstract InputSpec GuessInput(QuestionContext ctx, int index, Player player);
    protected abstract string? RejectGuess(QuestionContext ctx, int index, Player player, JsonElement value);
    protected abstract bool IsRight(QuestionContext ctx, int index, string guesserId, Submission guess);
    protected abstract int GuesserPoints(QuestionContext ctx, Submission guess);
    protected abstract int AuthorPoints(QuestionContext ctx, int right, int wrong);
    protected virtual HostQuestion CollectView(QuestionContext ctx) => HostQuestion.For(ctx);
    protected abstract HostQuestion EntryView(QuestionContext ctx, int index, bool shown);
    protected abstract HostQuestion SummaryView(QuestionContext ctx);
}

/// <summary>Everyone answers a personal question anonymously; then, answer by answer, the others guess who wrote it.</summary>
public class WhoseAnswerRound : GuessEachRound
{
    public override string Id => "whose-answer";
    public override string? OwnForm => "prompt";
    public override int MinPlayers => 3;
    // Naming each author straight away would give the later entries away by elimination.
    protected override bool ShowEach => false;

    static List<Player> Candidates(QuestionContext ctx, string guesserId) =>
        ctx.Once($"candidates:{guesserId}", () => ctx.Players.Where(p => p.Id != guesserId).ToList());

    protected override InputSpec? CollectInput(QuestionContext ctx, Player player) => new InputSpec("text") { Label = "Odgovori iskreno (anonimno je)" };

    protected override string? RejectEntry(QuestionContext ctx, Player player, JsonElement value) =>
        value.AsText() is { Length: <= 100 } ? null : "Upiši odgovor.";

    protected override InputSpec GuessInput(QuestionContext ctx, int index, Player player)
    {
        var candidates = Candidates(ctx, player.Id);
        return new InputSpec("vote") { Options = [.. candidates.Select(p => p.Name)], Colors = [.. candidates.Select(p => p.Color)], Label = "Tko je to napisao?" };
    }

    protected override string? RejectGuess(QuestionContext ctx, int index, Player player, JsonElement value) =>
        value.AsIndex(Candidates(ctx, player.Id).Count) == null ? "Neispravan odgovor." : null;

    static string Guessed(QuestionContext ctx, string guesserId, Submission guess) => Candidates(ctx, guesserId)[guess.Value.GetInt32()].Id;

    protected override bool IsRight(QuestionContext ctx, int index, string guesserId, Submission guess) =>
        Guessed(ctx, guesserId, guess) == Authors(ctx)[index];

    protected override int GuesserPoints(QuestionContext ctx, Submission guess) => ctx.Scoring.Correct;
    protected override int AuthorPoints(QuestionContext ctx, int right, int wrong) => 0;

    protected override HostQuestion EntryView(QuestionContext ctx, int index, bool shown)
    {
        var author = Authors(ctx)[index];
        var view = new HostQuestion { Title = ctx.Question.Prompt, Prompt = $"„{Entry(ctx, author).GetString()}”" };
        if (!shown)
        {
            view.Note = "Tko je to napisao?";
            return view;
        }
        var guesses = ctx.For($"Guess#{index}").ToLookup(g => Guessed(ctx, g.Key, g.Value), g => g.Key);
        view.Options = [.. ctx.Players
            .Where(p => p.Id == author || guesses[p.Id].Any())
            .Select(p => new OptionView(p.Name, p.Id == author ? "correct" : "wrong", [.. guesses[p.Id]], Color: p.Color))];
        return view;
    }

    protected override HostQuestion SummaryView(QuestionContext ctx) => new()
    {
        Title = ctx.Question.Prompt,
        Answers = [.. Authors(ctx).Select((a, i) =>
        {
            var right = ctx.For($"Guess#{i}").Where(g => IsRight(ctx, i, g.Key, g.Value)).Select(g => ctx.Name(g.Key)).ToList();
            return new AnswerView(Entry(ctx, a).GetString()!, [a], Note: right.Count > 0 ? $"pogodili: {string.Join(", ", right)}" : "nitko nije pogodio");
        })],
        Note = Authors(ctx).Count == 0 ? "Nitko nije ništa napisao." : null,
    };
}

/// <summary>Everyone writes three statements about themselves and marks the lie; the others look for it.</summary>
public class TwoTruthsRound : GuessEachRound
{
    public override string Id => "two-truths";

    protected override InputSpec CollectInput(QuestionContext ctx, Player player) => new InputSpec("truths") { Label = "Dvije istine i jedna laž o tebi" };

    protected override string? RejectEntry(QuestionContext ctx, Player player, JsonElement value)
    {
        if (value.Prop("statements") is not { ValueKind: JsonValueKind.Array } statements || statements.GetArrayLength() != 3
            || statements.EnumerateArray().Any(s => s.AsText() is not { Length: <= 80 }))
            return "Upiši sve tri tvrdnje.";
        return value.Prop("lie")?.AsIndex(3) == null ? "Označi koja je tvrdnja laž." : null;
    }

    /// <summary>The author's statements in the order shown (shuffled, so the lie is not where they typed it).</summary>
    static List<(string Text, bool Lie)> Statements(QuestionContext ctx, int index) => ctx.Once($"statements:{index}", () =>
    {
        var entry = Entry(ctx, Authors(ctx)[index]);
        var lie = entry.GetProperty("lie").GetInt32();
        return ctx.Shuffle(entry.GetProperty("statements").EnumerateArray().Select((s, i) => (s.GetString()!.Trim(), i == lie)), salt: index + 1);
    });

    protected override InputSpec GuessInput(QuestionContext ctx, int index, Player player) =>
        new InputSpec("choice") { Options = [.. Statements(ctx, index).Select(s => s.Text)], Label = "Što je laž?", Seed = ctx.SeedFor(player) };

    protected override string? RejectGuess(QuestionContext ctx, int index, Player player, JsonElement value) =>
        value.AsIndex(3) == null ? "Neispravan odgovor." : null;

    protected override bool IsRight(QuestionContext ctx, int index, string guesserId, Submission guess) =>
        Statements(ctx, index)[guess.Value.GetInt32()].Lie;

    protected override int GuesserPoints(QuestionContext ctx, Submission guess) => ctx.Scoring.Correct;
    protected override int AuthorPoints(QuestionContext ctx, int right, int wrong) => wrong * ctx.Scoring.Vote;

    protected override HostQuestion EntryView(QuestionContext ctx, int index, bool shown)
    {
        var guesses = ctx.For($"Guess#{index}").ToLookup(g => g.Value.Value.GetInt32(), g => g.Key);
        return new HostQuestion
        {
            Title = $"{ctx.Name(Authors(ctx)[index])}: dvije istine i jedna laž",
            Prompt = shown ? null : "Koja je tvrdnja laž?",
            Options = [.. Statements(ctx, index).Select((s, i) => shown
                ? new OptionView(s.Text, s.Lie ? "correct" : "wrong", [.. guesses[i]], s.Lie ? "laž" : "istina")
                : new OptionView(s.Text))],
        };
    }

    protected override HostQuestion SummaryView(QuestionContext ctx) => new()
    {
        Title = "Sve laži na jednom mjestu",
        Answers = [.. Authors(ctx).Select((a, i) => new AnswerView(Statements(ctx, i).First(s => s.Lie).Text, [a]))],
        Note = Authors(ctx).Count == 0 ? "Nitko nije ništa napisao." : null,
    };
}

/// <summary>
/// Each player secretly gets a film title from the game's file and describes it badly;
/// then the others type which film each description is about.
/// </summary>
public class DescribeRound : GuessEachRound
{
    public override string Id => "describe-badly";
    public override string? OwnForm => "word";
    public override int MinPlayers => 3; // with one guesser the author could never earn

    public override IEnumerable<string> Validate(QuestionDef q)
    {
        if (string.IsNullOrWhiteSpace(q.Answer)) yield return "nedostaje \"answer\" (naslov koji igrač opisuje)";
    }

    // One question hands a different title to every player, so a file of N titles is good for N / 8 questions.
    public override int MaxQuestions(RoundDef round) => Math.Max(1, round.Questions.Count / Room.MaxPlayers);

    /// <summary>Which title each player got. Players who join mid-question get none and only guess.</summary>
    static Dictionary<string, QuestionDef> Titles(QuestionContext ctx) => ctx.Once("titles", () =>
    {
        // One shuffled deck for the whole game, a fresh handful of it per question, so no title comes up twice.
        var deck = ctx.RoundOnce("deck", () => ctx.Shuffle(ctx.Pool));
        return ctx.Players.Take(deck.Count).Select((player, i) => (player.Id, Title: deck[(ctx.QuestionIndex * Room.MaxPlayers + i) % deck.Count]))
            .ToDictionary(deal => deal.Id, deal => deal.Title);
    });

    static QuestionDef Title(QuestionContext ctx, int index) => Titles(ctx)[Authors(ctx)[index]];

    protected override InputSpec? CollectInput(QuestionContext ctx, Player player) =>
        Titles(ctx).TryGetValue(player.Id, out var title) ? new InputSpec("text") { Label = $"Opiši što lošije: {title.Answer}" } : null;

    protected override string? RejectEntry(QuestionContext ctx, Player player, JsonElement value)
    {
        if (value.AsText() is not { Length: <= 100 } text) return "Upiši opis.";
        // The title itself (or a spelling of it) as whole words in the description would be no description at all.
        var words = $" {TextMatch.Normalize(text)} ";
        return Titles(ctx).TryGetValue(player.Id, out var title)
            && ((string[])[title.Answer ?? "", .. title.Accepted ?? []]).Select(TextMatch.Normalize).Any(spelling => spelling.Length > 0 && words.Contains($" {spelling} "))
            ? "Opis ne smije sadržavati naslov."
            : null;
    }

    protected override InputSpec GuessInput(QuestionContext ctx, int index, Player player) => new InputSpec("text") { Label = "Koji je to film?" };

    protected override string? RejectGuess(QuestionContext ctx, int index, Player player, JsonElement value) =>
        value.AsText() is { Length: <= 100 } ? null : "Upiši odgovor.";

    protected override bool IsRight(QuestionContext ctx, int index, string guesserId, Submission guess) =>
        ctx.State.TryGetValue($"judge:{index}:{guesserId}", out var judged) ? (bool)judged : TextMatch.Matches(guess.Value.GetString()!, Title(ctx, index));

    protected override int GuesserPoints(QuestionContext ctx, Submission guess) => Scoring.Speed(ctx.Scoring, guess.RemainingFraction);
    // A description everybody gets was too plain and one nobody gets was no help: only the ones in between pay.
    protected override int AuthorPoints(QuestionContext ctx, int right, int wrong) => right > 0 && wrong > 0 ? right * ctx.Scoring.Vote : 0;

    protected override HostQuestion CollectView(QuestionContext ctx) => new()
    {
        Prompt = "Svatko je na mobitelu dobio svoj film.",
        Note = "Opišite ga što lošije, ali tako da ga ostali ipak mogu pogoditi.",
    };

    protected override HostQuestion EntryView(QuestionContext ctx, int index, bool shown)
    {
        var view = new HostQuestion { Title = "Koji je ovo film?", Prompt = $"„{Entry(ctx, Authors(ctx)[index]).GetString()}”" };
        if (!shown) return view;
        view.Answer = Title(ctx, index).Answer;
        view.Note = $"Opis: {ctx.Name(Authors(ctx)[index])}";
        // As in a text quiz, the host can flip a verdict with a click.
        view.Answers = [.. ctx.For($"Guess#{index}").Select(g =>
        {
            var right = IsRight(ctx, index, g.Key, g.Value);
            return new AnswerView(g.Value.Value.GetString()!, [g.Key], right ? "good" : "bad", Action: new { index, player = g.Key, correct = !right });
        })];
        return view;
    }

    protected override HostQuestion SummaryView(QuestionContext ctx) => new()
    {
        Title = "Tko je što opisivao",
        Answers = [.. Authors(ctx).Select((a, i) => new AnswerView(Title(ctx, i).Answer!, [a], Note: Entry(ctx, a).GetString()))],
        Note = Authors(ctx).Count == 0 ? "Nitko nije ništa napisao." : null,
    };

    public override bool HostAction(QuestionContext ctx, JsonElement action)
    {
        if (action.Prop("index")?.AsInt() is not { } index || action.Prop("player")?.AsText() is not { } player
            || action.Prop("correct") is not { ValueKind: JsonValueKind.True or JsonValueKind.False } correct) return false;
        ctx.State[$"judge:{index}:{player}"] = correct.GetBoolean();
        return true;
    }

    public override JsonElement? BotAnswer(QuestionContext ctx, Player bot, Random rng) =>
        ctx.Step.StartsWith("Guess#") && rng.Next(2) == 0
            ? JsonSerializer.SerializeToElement(Title(ctx, int.Parse(ctx.Step.Split('#')[1])).Answer)
            : null;
}
