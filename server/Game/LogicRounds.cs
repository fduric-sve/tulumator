using System.Text.Json;
using Trivia.Content;

namespace Trivia.Game;

/// <summary>
/// "Did I win?": guess a number, then, with everybody's guesses on the TV, say whether you think yours is the
/// closest. Points for closeness as in <see cref="EstimateRound"/>, plus a bonus for judging yourself right.
/// </summary>
public class ClaimRound : EstimateRound, IRoundType
{
    const string Claim = "Claim";
    // Saying "no" is right most of the time in a big group, so it pays little; a "yes" that holds is the brave call.
    const int ClaimSeconds = 15, YesBonus = 500, NoBonus = 100;
    static readonly string[] Choices = ["Da, ja sam najbliže", "Ne, netko je bliže"];

    public override string Id => "claim";
    public int MinPlayers => 2;

    public override IReadOnlyList<Step> Steps(QuestionContext ctx) => [new(Question, ctx.Round.TimeLimitSeconds), new(Claim, ClaimSeconds)];

    public override InputSpec? Input(QuestionContext ctx, Player player) =>
        ctx.Step != Claim ? base.Input(ctx, player)
        : ctx.For(Question).ContainsKey(player.Id) ? new InputSpec("choice") { Options = Choices, Label = "Jesi li baš ti najbliže? Pogledaj odgovore na TV-u." }
        : null;

    public override string? Reject(QuestionContext ctx, Player player, JsonElement value) =>
        ctx.Step != Claim ? base.Reject(ctx, player, value) : value.AsIndex(2) == null ? "Neispravan odgovor." : null;

    /// <summary>Players who judged their own guess right: said yes and are closest, or said no and are not.</summary>
    static List<(string Id, int Bonus)> JudgedRight(QuestionContext ctx) =>
        [.. ctx.For(Claim).Where(c => ctx.Player(c.Key) is { } player && (c.Value.Value.GetInt32() == 0) == Closest(ctx, player))
            .Select(c => (c.Key, c.Value.Value.GetInt32() == 0 ? YesBonus : NoBonus))];

    public override Dictionary<string, int> Score(QuestionContext ctx)
    {
        var result = base.Score(ctx);
        foreach (var (id, bonus) in JudgedRight(ctx)) result[id] = result.GetValueOrDefault(id) + bonus;
        return result;
    }

    public override HostQuestion HostView(QuestionContext ctx)
    {
        var view = base.HostView(ctx);
        if (ctx.Step == Claim)
        {
            view.Answers = Guesses(ctx);
            view.Note = "Tko je najbliže? Svatko na mobitelu kaže misli li da je to baš on.";
        }
        else if (ctx.Revealed && JudgedRight(ctx) is { Count: > 0 } right)
            view.Note = $"Sebe su dobro procijenili: {string.Join(", ", right.Select(r => $"{ctx.Name(r.Id)} (+{r.Bonus})"))}";
        return view;
    }
}

/// <summary>
/// "Who is furthest off?": guess a number, then, with everybody's guesses on the TV, vote for the player you think
/// missed by the most. Points for closeness as in <see cref="EstimateRound"/>, plus a bonus for spotting the worst guess.
/// </summary>
public class WorstRound : EstimateRound, IRoundType
{
    const string Vote = "Vote";
    const int VoteSeconds = 20, SpotBonus = 400;

    public override string Id => "worst";
    public int MinPlayers => 3;

    public override IReadOnlyList<Step> Steps(QuestionContext ctx) =>
        ctx.Step != "" && ctx.For(Question).Count < 3
            ? [new(Question, ctx.Round.TimeLimitSeconds)] // too few guesses to vote on
            : [new(Question, ctx.Round.TimeLimitSeconds), new(Vote, VoteSeconds)];

    /// <summary>Whom this player may vote for: everybody else who guessed, in joining order.</summary>
    static List<Player> Candidates(QuestionContext ctx, Player voter) =>
        [.. ctx.Players.Where(p => p != voter && ctx.For(Question).ContainsKey(p.Id))];

    public override InputSpec? Input(QuestionContext ctx, Player player)
    {
        if (ctx.Step != Vote) return base.Input(ctx, player);
        var others = Candidates(ctx, player);
        return others.Count == 0 ? null : new InputSpec("vote")
        {
            Options = [.. others.Select(p => $"{p.Name}: {TextMatch.Format(ctx.For(Question)[p.Id].Value.GetDouble(), ctx.Question.Text("unit"))}")],
            Colors = [.. others.Select(p => p.Color)],
            Label = "Tko je najdalje od točnog odgovora?",
        };
    }

    public override string? Reject(QuestionContext ctx, Player player, JsonElement value) =>
        ctx.Step != Vote ? base.Reject(ctx, player, value) : value.AsIndex(Candidates(ctx, player).Count) == null ? "Neispravan odgovor." : null;

    /// <summary>Voters whose pick is the furthest off among the players they could choose from.</summary>
    static List<string> Spotted(QuestionContext ctx)
    {
        var distances = Distances(ctx);
        return [.. ctx.For(Vote).Where(v =>
        {
            var others = Candidates(ctx, ctx.Player(v.Key)!);
            return distances[others[v.Value.Value.GetInt32()].Id] == others.Max(p => distances[p.Id]);
        }).Select(v => v.Key)];
    }

    public override Dictionary<string, int> Score(QuestionContext ctx)
    {
        var result = base.Score(ctx);
        foreach (var id in Spotted(ctx)) result[id] = result.GetValueOrDefault(id) + SpotBonus;
        return result;
    }

    public override HostQuestion HostView(QuestionContext ctx)
    {
        var view = base.HostView(ctx);
        if (ctx.Step == Vote)
        {
            view.Answers = Guesses(ctx);
            view.Note = "Tko je najviše promašio? Glasajte na mobitelu.";
        }
        else if (ctx.Revealed && Spotted(ctx) is { Count: > 0 } spotted)
            view.Note = $"Najgori promašaj su prepoznali (+{SpotBonus}): {string.Join(", ", spotted.Select(ctx.Name))}";
        return view;
    }
}

/// <summary>
/// "Category and letter": a category comes up with a random letter and everybody types a word that fits.
/// A word nobody else wrote pays in full, a shared one half. The host can strike out a word that does not count.
/// Question: "prompt" (the category).
/// </summary>
public class LetterRound : IRoundType
{
    const string Write = "Write";
    // Letters that plenty of Croatian words start with.
    const string Letters = "ABCDGIJKLMNOPRSTVZ";

    public string Id => "letter";
    public string? OwnForm => "prompt";
    public int MinPlayers => 2;

    public IEnumerable<string> Validate(QuestionDef q)
    {
        if (string.IsNullOrWhiteSpace(q.Prompt)) yield return "nedostaje \"prompt\" (kategorija)";
    }

    static char Letter(QuestionContext ctx) => ctx.Once("letter", () => Letters[ctx.Rng().Next(Letters.Length)]);
    static string Task(QuestionContext ctx) => $"{ctx.Question.Prompt} na slovo {Letter(ctx)}";
    static HashSet<string> Struck(QuestionContext ctx) => ctx.Once("struck", () => new HashSet<string>());

    public IReadOnlyList<Step> Steps(QuestionContext ctx) => [new(Write, ctx.Round.TimeLimitSeconds)];

    public InputSpec? Input(QuestionContext ctx, Player player) => new InputSpec("text") { Label = Task(ctx) };

    public string? Reject(QuestionContext ctx, Player player, JsonElement value) =>
        value.AsText() is not { Length: <= 40 } word ? "Upiši riječ."
        : !TextMatch.Key(word).StartsWith(char.ToLowerInvariant(Letter(ctx))) ? $"Riječ mora početi slovom {Letter(ctx)}."
        : null;

    /// <summary>The words as written, grouped by what they come down to (case and diacritics aside).</summary>
    static List<IGrouping<string, KeyValuePair<string, Submission>>> Words(QuestionContext ctx) =>
        [.. ctx.For(Write).GroupBy(w => TextMatch.Key(w.Value.Value.GetString()!))];

    public Dictionary<string, int> Score(QuestionContext ctx)
    {
        var result = new Dictionary<string, int>();
        foreach (var word in Words(ctx).Where(w => !Struck(ctx).Contains(w.Key)))
            foreach (var (playerId, submission) in word)
                result[playerId] = Scoring.Speed(ctx.Scoring, submission.RemainingFraction, typed: true) / (word.Count() > 1 ? 2 : 1);
        return result;
    }

    public HostQuestion HostView(QuestionContext ctx)
    {
        var view = new HostQuestion { Prompt = Task(ctx) };
        if (!ctx.Revealed) return view;
        view.Answers = [.. Words(ctx).Select(word => new AnswerView(
            word.First().Value.Value.GetString()!,
            [.. word.Select(w => w.Key)],
            Struck(ctx).Contains(word.Key) ? "bad" : word.Count() == 1 ? "good" : null,
            Struck(ctx).Contains(word.Key) ? "ne vrijedi" : word.Count() == 1 ? "jedinstveno" : "isto: pola bodova",
            new { strike = word.Key }))];
        view.Note = view.Answers.Count == 0 ? "Nitko se nije sjetio riječi." : "Riječ koja ne vrijedi: klikni je na laptopu i bodovi se poništavaju.";
        return view;
    }

    /// <summary>A click on a word strikes it out, or brings it back.</summary>
    public bool HostAction(QuestionContext ctx, JsonElement action)
    {
        if (!ctx.Revealed || action.Prop("strike")?.AsText() is not { } key || Words(ctx).All(w => w.Key != key)) return false;
        if (!Struck(ctx).Remove(key)) Struck(ctx).Add(key);
        return true;
    }

    public PlayerReveal? PlayerView(QuestionContext ctx, Player player)
    {
        if (!ctx.For(Write).TryGetValue(player.Id, out var mine)) return new("Bez riječi");
        var word = Words(ctx).First(w => w.Any(x => x.Key == player.Id));
        return Struck(ctx).Contains(word.Key) ? new("Riječ ne vrijedi", mine.Value.GetString(), "bad")
            : word.Count() == 1 ? new("Samo ti!", mine.Value.GetString(), "good")
            : new("Netko je napisao isto", "Pola bodova.");
    }

    public JsonElement? BotAnswer(QuestionContext ctx, Player bot, Random rng) =>
        JsonSerializer.SerializeToElement($"{Letter(ctx)}{(char)('a' + rng.Next(5))}bot");
}

/// <summary>What the TV and the phones draw for a path puzzle. Path is the solution, shown only at Reveal.</summary>
public record PathGrid(int Size, IReadOnlyList<int> Marks, IReadOnlyList<int>? Path = null);

/// <summary>
/// "Join the path": a square grid with numbered dots. Draw one line from 1 to the last number that passes the numbers
/// in order and goes through every cell exactly once. The puzzle is made up on the spot, so it never repeats.
/// Question: "size" (cells per side, 3 to 7) and "dots" (how many numbers, 2 to 9).
/// </summary>
public class PathRound : IRoundType
{
    const string Solve = "Solve";

    public string Id => "path";
    public bool Final => true;

    static int Size(QuestionDef q) => (int)(q.Number("size") ?? 5);
    static int Dots(QuestionDef q) => (int)(q.Number("dots") ?? 5);

    public IEnumerable<string> Validate(QuestionDef q)
    {
        if (Size(q) is < 3 or > 7) yield return "\"size\" mora biti od 3 do 7";
        if (Dots(q) is < 2 or > 9) yield return "\"dots\" mora biti od 2 do 9";
    }

    /// <summary>One path through every cell of an n x n grid, as cell indices (row * n + column).</summary>
    public static List<int> Generate(int n, Random rng)
    {
        while (true)
        {
            var path = new List<int> { rng.Next(n * n) };
            var seen = new bool[n * n];
            seen[path[0]] = true;
            var budget = 20_000; // a dead end deep in the search is cheaper to restart than to dig out of
            if (Extend()) return path;

            IEnumerable<int> Next(int cell)
            {
                var (row, column) = (cell / n, cell % n);
                if (row > 0) yield return cell - n;
                if (row < n - 1) yield return cell + n;
                if (column > 0) yield return cell - 1;
                if (column < n - 1) yield return cell + 1;
            }

            bool Extend()
            {
                if (path.Count == n * n) return true;
                if (--budget < 0) return false;
                // Cells with the fewest ways on come first (they are the ones that get cut off); ties are random.
                foreach (var cell in Next(path[^1]).Where(c => !seen[c]).OrderBy(c => Next(c).Count(x => !seen[x])).ThenBy(_ => rng.Next()).ToList())
                {
                    seen[cell] = true;
                    path.Add(cell);
                    if (Extend()) return true;
                    path.RemoveAt(path.Count - 1);
                    seen[cell] = false;
                }
                return false;
            }
        }
    }

    static List<int> Solution(QuestionContext ctx) => ctx.Once("solution", () => Generate(Size(ctx.Question), ctx.Rng()));

    /// <summary>The numbered cells in order: the two ends of the solution and evenly spaced cells between them.</summary>
    static List<int> Marks(QuestionContext ctx) => ctx.Once("marks", () =>
    {
        var (path, dots) = (Solution(ctx), Dots(ctx.Question));
        return Enumerable.Range(0, dots).Select(i => path[(int)Math.Round(i * (path.Count - 1) / (double)(dots - 1))]).ToList();
    });

    /// <summary>Whether a drawn path solves the puzzle: every cell once, step by step, the numbers in order from first to last.</summary>
    public static bool Solves(IReadOnlyList<int> path, int n, IReadOnlyList<int> marks)
    {
        if (path.Count != n * n || path.Distinct().Count() != path.Count || path.Any(c => c < 0 || c >= n * n)) return false;
        for (var i = 1; i < path.Count; i++)
            if (Math.Abs(path[i] / n - path[i - 1] / n) + Math.Abs(path[i] % n - path[i - 1] % n) != 1) return false;
        var places = marks.Select(m => path.ToList().IndexOf(m)).ToList();
        return places[0] == 0 && places[^1] == path.Count - 1 && places.SequenceEqual(places.Order());
    }

    public IReadOnlyList<Step> Steps(QuestionContext ctx) => [new(Solve, ctx.Round.TimeLimitSeconds)];

    public InputSpec? Input(QuestionContext ctx, Player player) =>
        new InputSpec("path") { Size = Size(ctx.Question), Cells = Marks(ctx), Label = "Povuci prstom od 1 do zadnjeg broja, kroz svako polje" };

    /// <summary>A path that does not solve it is turned away, so the player can keep trying.</summary>
    public string? Reject(QuestionContext ctx, Player player, JsonElement value) =>
        value.ValueKind == JsonValueKind.Array && value.GetArrayLength() <= 64
        && Solves([.. value.EnumerateArray().Select(v => v.AsInt() ?? -1)], Size(ctx.Question), Marks(ctx))
            ? null
            : "Put još nije dobar: mora proći kroz svako polje i brojeve redom.";

    public Dictionary<string, int> Score(QuestionContext ctx) =>
        ctx.For(Solve).ToDictionary(s => s.Key, s => Scoring.Speed(ctx.Scoring, s.Value.RemainingFraction));

    public HostQuestion HostView(QuestionContext ctx)
    {
        var view = new HostQuestion
        {
            Prompt = ctx.Question.Prompt ?? "Spoji brojeve redom i prođi kroz svako polje.",
            Grid = new PathGrid(Size(ctx.Question), Marks(ctx), ctx.Revealed ? Solution(ctx) : null),
        };
        if (!ctx.Revealed) return view;
        view.Answers = [.. ctx.For(Solve).OrderByDescending(s => s.Value.RemainingFraction).Select(s => new AnswerView("riješeno", [s.Key], "good"))];
        if (view.Answers.Count == 0) view.Note = "Nitko nije stigao do kraja. Ovo je jedno od rješenja.";
        return view;
    }

    public PlayerReveal? PlayerView(QuestionContext ctx, Player player) =>
        ctx.For(Solve).ContainsKey(player.Id) ? new("Riješeno!", Tone: "good") : new("Vrijeme je isteklo", "Rješenje je na TV-u.", "bad");

    public JsonElement? BotAnswer(QuestionContext ctx, Player bot, Random rng) =>
        rng.Next(2) == 0 ? JsonSerializer.SerializeToElement(Solution(ctx)) : null;
}
