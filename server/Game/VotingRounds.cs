using System.Text.Json;
using Trivia.Content;

namespace Trivia.Game;

// Games where players write the content and then vote. Nobody can ever vote for their own entry.

/// <summary>
/// Bluff: everyone writes a convincing lie, then picks the truth among all lies.
/// Finding the truth scores, and so does every player who falls for your lie. Identical lies are merged.
/// </summary>
public class BluffRound : IRoundType
{
    const string Collect = "Collecting", Vote = "Voting";

    /// <summary>One line on the ballot; no authors means it is the true answer.</summary>
    sealed record Entry(string Text, List<string> Authors);

    public string Id => "bluff";
    public string? OwnForm => "text";
    public int Par => 500;
    public int MinPlayers => 3;

    public IEnumerable<string> Validate(QuestionDef q)
    {
        if (string.IsNullOrWhiteSpace(q.Prompt)) yield return "nedostaje \"prompt\"";
        if (string.IsNullOrWhiteSpace(q.Answer)) yield return "nedostaje \"answer\"";
    }

    public IReadOnlyList<Step> Steps(QuestionContext ctx) => [new(Collect, ctx.Round.TimeLimitSeconds), new(Vote, ctx.Round.TimeLimitSeconds)];

    /// <summary>The truth and all lies in an order that stays fixed once voting starts.</summary>
    static List<Entry> Ballot(QuestionContext ctx) => ctx.Once("ballot", () =>
    {
        var lies = ctx.For(Collect)
            .GroupBy(s => TextMatch.Key(s.Value.Value.GetString()!))
            .Select(g => new Entry(g.First().Value.Value.GetString()!.Trim().ToUpperInvariant(), [.. g.Select(s => s.Key)]));
        // All in capitals: the truth must not stand out by being the only one typed neatly.
        return ctx.Shuffle(lies.Append(new Entry(ctx.Question.Answer!.Trim().ToUpperInvariant(), [])));
    });

    static List<Entry> BallotFor(QuestionContext ctx, string playerId) => [.. Ballot(ctx).Where(e => !e.Authors.Contains(playerId))];

    static Entry? Picked(QuestionContext ctx, string voterId) =>
        ctx.For(Vote).TryGetValue(voterId, out var vote) ? BallotFor(ctx, voterId)[vote.Value.GetInt32()] : null;

    public InputSpec? Input(QuestionContext ctx, Player player) => ctx.Step switch
    {
        Collect => new InputSpec("text") { Label = "Napiši uvjerljivu laž" },
        Vote => new InputSpec("vote") { Options = [.. BallotFor(ctx, player.Id).Select(e => e.Text)], Label = "Što je istina?", Seed = ctx.SeedFor(player) },
        _ => null,
    };

    public string? Reject(QuestionContext ctx, Player player, JsonElement value)
    {
        if (ctx.Step == Vote) return value.AsIndex(BallotFor(ctx, player.Id).Count) == null ? "Neispravan odgovor." : null;
        if (value.AsText() is not { Length: <= 100 } text) return "Upiši odgovor.";
        return TextMatch.Matches(text, ctx.Question) ? "To je točan odgovor! Napiši nešto drugo." : null;
    }

    public Dictionary<string, int> Score(QuestionContext ctx)
    {
        var result = new Dictionary<string, int>();
        foreach (var voter in ctx.For(Vote).Keys)
        {
            var entry = Picked(ctx, voter)!;
            if (entry.Authors.Count == 0) result[voter] = result.GetValueOrDefault(voter) + ctx.Scoring.BluffFound;
            foreach (var author in entry.Authors) result[author] = result.GetValueOrDefault(author) + ctx.Scoring.BluffFooled;
        }
        return result;
    }

    public HostQuestion HostView(QuestionContext ctx)
    {
        var view = HostQuestion.For(ctx);
        if (ctx.Step == Collect) view.Note = "Svatko na mobitelu piše lažan odgovor koji zvuči kao pravi.";
        else
            view.Options = [.. Ballot(ctx).Select(entry => !ctx.Revealed
                ? new OptionView(entry.Text)
                : new OptionView(
                    entry.Text,
                    entry.Authors.Count == 0 ? "correct" : "wrong",
                    [.. ctx.For(Vote).Keys.Where(voter => Picked(ctx, voter) == entry)],
                    entry.Authors.Count == 0 ? "istina" : $"laž: {string.Join(", ", entry.Authors.Select(ctx.Name))}"))];
        return view;
    }

    /// <summary>Right means having picked the truth; points for a lie that fooled somebody do not make a wrong pick right.</summary>
    public bool IsCorrect(QuestionContext ctx, Player player, int gain) => Picked(ctx, player.Id) is { Authors.Count: 0 };

    /// <summary>The lie that fooled most players.</summary>
    public Highlight? Highlight(QuestionContext ctx)
    {
        int Fooled(Entry entry) => ctx.For(Vote).Keys.Count(voter => Picked(ctx, voter) == entry);
        var best = Ballot(ctx).Where(e => e.Authors.Count > 0).MaxBy(Fooled);
        return best != null && Fooled(best) > 0
            ? new(ctx.Question.Prompt ?? "", string.Join(", ", best.Authors.Select(ctx.Name)), best.Text, null, Fooled(best))
            : null;
    }

    public PlayerReveal? PlayerView(QuestionContext ctx, Player player) =>
        Picked(ctx, player.Id) is not { } entry ? null
        : entry.Authors.Count == 0 ? new("Pogodak!", Tone: "good")
        : new("To je bila laž", $"Točan odgovor: {ctx.Question.Answer}", "bad");
}

/// <summary>"Who of us would most likely…": vote for a player; every vote received scores.</summary>
public class WhoOfUsRound : IRoundType
{
    const string Vote = "Voting";

    public string Id => "who-of-us";
    public string? OwnForm => "prompt";
    public int Par => 250; // one vote per player
    public int MinPlayers => 3;
    public bool Streaks => false;

    public IEnumerable<string> Validate(QuestionDef q)
    {
        if (string.IsNullOrWhiteSpace(q.Prompt)) yield return "nedostaje \"prompt\"";
    }

    public IReadOnlyList<Step> Steps(QuestionContext ctx) => [new(Vote, ctx.Round.TimeLimitSeconds)];

    /// <summary>Everyone but the voter, frozen on first use so a late joiner cannot shift the buttons.</summary>
    static List<Player> Candidates(QuestionContext ctx, string voterId) =>
        ctx.Once($"candidates:{voterId}", () => ctx.Players.Where(p => p.Id != voterId).ToList());

    static ILookup<string, string> Votes(QuestionContext ctx) =>
        ctx.For(Vote).ToLookup(v => Candidates(ctx, v.Key)[v.Value.Value.GetInt32()].Id, v => v.Key);

    public InputSpec? Input(QuestionContext ctx, Player player)
    {
        var candidates = Candidates(ctx, player.Id);
        return candidates.Count == 0 ? null : new InputSpec("vote") { Options = [.. candidates.Select(p => p.Name)], Colors = [.. candidates.Select(p => p.Color)] };
    }

    public string? Reject(QuestionContext ctx, Player player, JsonElement value) =>
        value.AsIndex(Candidates(ctx, player.Id).Count) == null ? "Neispravan odgovor." : null;

    public Dictionary<string, int> Score(QuestionContext ctx) => Votes(ctx).ToDictionary(g => g.Key, g => g.Count() * ctx.Scoring.Vote);

    public HostQuestion HostView(QuestionContext ctx)
    {
        var view = HostQuestion.For(ctx);
        if (!ctx.Revealed) return view;
        var votes = Votes(ctx);
        var most = ctx.Players.Max(p => votes[p.Id].Count());
        view.Options = [.. ctx.Players
            .OrderByDescending(p => votes[p.Id].Count())
            .Select(p => new OptionView(p.Name, most > 0 && votes[p.Id].Count() == most ? "correct" : null, [.. votes[p.Id]], $"glasova: {votes[p.Id].Count()}", p.Color))];
        return view;
    }
}

/// <summary>
/// "Think like the group": everyone answers an open question; those in the largest group of matching answers score.
/// The host can merge two answers that mean the same by clicking one and then the other.
/// </summary>
public class HerdRound : IRoundType
{
    const string Collect = "Collecting";

    sealed record Group(string Key, string Text, List<string> Members);

    public string Id => "herd";
    public string? OwnForm => "prompt";
    public int Par => 200;
    public int MinPlayers => 2;

    public IEnumerable<string> Validate(QuestionDef q)
    {
        if (string.IsNullOrWhiteSpace(q.Prompt)) yield return "nedostaje \"prompt\"";
    }

    public IReadOnlyList<Step> Steps(QuestionContext ctx) => [new(Collect, ctx.Round.TimeLimitSeconds)];

    public InputSpec? Input(QuestionContext ctx, Player player) => new InputSpec("text") { Label = "Napiši ono što će napisati i ostali" };

    public string? Reject(QuestionContext ctx, Player player, JsonElement value) => value.AsText() is { Length: <= 100 } ? null : "Upiši odgovor.";

    static Dictionary<string, string> Merges(QuestionContext ctx) => ctx.Once("merges", () => new Dictionary<string, string>());

    static string Canonical(QuestionContext ctx, string key)
    {
        while (Merges(ctx).TryGetValue(key, out var parent)) key = parent;
        return key;
    }

    static List<Group> Groups(QuestionContext ctx) =>
    [
        .. ctx.For(Collect)
            .GroupBy(s => Canonical(ctx, TextMatch.Key(s.Value.Value.GetString()!)))
            .Select(g => new Group(g.Key, g.First().Value.Value.GetString()!, [.. g.Select(s => s.Key)]))
            .OrderByDescending(g => g.Members.Count),
    ];

    /// <summary>Members of the largest groups; a group of one is not a group.</summary>
    static HashSet<string> Winners(QuestionContext ctx)
    {
        var groups = Groups(ctx);
        var largest = groups.Count == 0 ? 0 : groups[0].Members.Count;
        return largest < 2 ? [] : [.. groups.Where(g => g.Members.Count == largest).SelectMany(g => g.Members)];
    }

    public Dictionary<string, int> Score(QuestionContext ctx) => Winners(ctx).ToDictionary(id => id, _ => ctx.Scoring.Herd);

    public HostQuestion HostView(QuestionContext ctx)
    {
        var view = HostQuestion.For(ctx);
        if (!ctx.Revealed) return view;
        var winners = Winners(ctx);
        var picked = ctx.State.GetValueOrDefault("pick") as string;
        view.Answers = [.. Groups(ctx).Select(g => new AnswerView(
            g.Text,
            g.Members,
            winners.Contains(g.Members[0]) ? "good" : null,
            g.Key == picked ? "klikni odgovor s kojim ga spajaš" : null,
            new { merge = g.Key }))];
        if (winners.Count == 0) view.Note = "Nema dva ista odgovora, nitko ne dobiva bodove.";
        return view;
    }

    public PlayerReveal? PlayerView(QuestionContext ctx, Player player) =>
        Winners(ctx).Contains(player.Id) ? new("U većini si!", Tone: "good") : new("Nisi u većini");

    /// <summary>First click picks an answer, the second merges it into the clicked one.</summary>
    public bool HostAction(QuestionContext ctx, JsonElement action)
    {
        if (!ctx.Revealed || action.Prop("merge")?.AsText() is not { } key) return false;
        key = Canonical(ctx, key);
        if (ctx.State.GetValueOrDefault("pick") is not string picked) ctx.State["pick"] = key;
        else
        {
            ctx.State.Remove("pick");
            if (Canonical(ctx, picked) != key) Merges(ctx)[Canonical(ctx, picked)] = key;
        }
        return true;
    }
}

/// <summary>Everyone writes an entry for the prompt (e.g. a caption for a picture), then votes for the best one.</summary>
public class CaptionRound : IRoundType
{
    const string Collect = "Collecting", Vote = "Voting";

    public string Id => "caption";
    public string? OwnForm => "prompt";
    public int Par => 250;
    public bool Streaks => false;

    public IEnumerable<string> Validate(QuestionDef q)
    {
        if (string.IsNullOrWhiteSpace(q.Prompt) && q.Image == null) yield return "nedostaje \"prompt\" ili \"image\"";
    }

    public IReadOnlyList<Step> Steps(QuestionContext ctx) => [new(Collect, ctx.Round.TimeLimitSeconds), new(Vote, ctx.Round.TimeLimitSeconds)];

    /// <summary>Authors in the order their entries are shown.</summary>
    static List<string> Authors(QuestionContext ctx) => ctx.Once("authors", () => ctx.Shuffle(ctx.For(Collect).Keys));
    static string Text(QuestionContext ctx, string author) => ctx.For(Collect)[author].Value.GetString()!;
    static List<string> ChoicesFor(QuestionContext ctx, string voterId) => [.. Authors(ctx).Where(a => a != voterId)];
    static ILookup<string, string> Votes(QuestionContext ctx) =>
        ctx.For(Vote).ToLookup(v => ChoicesFor(ctx, v.Key)[v.Value.Value.GetInt32()], v => v.Key);

    public InputSpec? Input(QuestionContext ctx, Player player)
    {
        if (ctx.Step == Collect) return new InputSpec("text") { Label = "Napiši natpis" };
        if (ctx.Step != Vote || ChoicesFor(ctx, player.Id) is not { Count: > 0 } choices) return null;
        return new InputSpec("vote") { Options = [.. choices.Select(a => Text(ctx, a))], Label = "Koji je najbolji?", Seed = ctx.SeedFor(player) };
    }

    public string? Reject(QuestionContext ctx, Player player, JsonElement value)
    {
        if (ctx.Step == Vote) return value.AsIndex(ChoicesFor(ctx, player.Id).Count) == null ? "Neispravan odgovor." : null;
        return value.AsText() is { Length: <= 100 } ? null : "Upiši natpis.";
    }

    public Dictionary<string, int> Score(QuestionContext ctx) => Votes(ctx).ToDictionary(g => g.Key, g => g.Count() * ctx.Scoring.Vote);

    public HostQuestion HostView(QuestionContext ctx)
    {
        var view = HostQuestion.For(ctx);
        if (ctx.Step == Collect) return view;
        var votes = Votes(ctx);
        var most = Authors(ctx).Select(a => votes[a].Count()).DefaultIfEmpty().Max();
        view.Answers = [.. Authors(ctx).Select(author => !ctx.Revealed
            ? new AnswerView(Text(ctx, author))
            : new AnswerView(Text(ctx, author), [author], most > 0 && votes[author].Count() == most ? "good" : null, $"glasova: {votes[author].Count()}"))];
        return view;
    }
}
