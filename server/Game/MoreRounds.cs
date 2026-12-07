using System.Text.Json;
using Trivia.Content;

namespace Trivia.Game;

/// <summary>
/// "Rank the gang": everybody puts all the players in order for the prompt ("who would survive longest…").
/// The group's order is the average of all of them; a player scores for every place where they agree with it.
/// Question: "prompt".
/// </summary>
public class RankRound : IRoundType
{
    const string Rank = "Rank";

    public string Id => "rank";
    public bool Streaks => false;
    public int MinPlayers => 3;

    public IEnumerable<string> Validate(QuestionDef q)
    {
        if (string.IsNullOrWhiteSpace(q.Prompt)) yield return "nedostaje \"prompt\"";
    }

    public IReadOnlyList<Step> Steps(QuestionContext ctx) => ctx.Players.Count < MinPlayers ? [] : [new(Rank, ctx.Round.TimeLimitSeconds)];

    public InputSpec? Input(QuestionContext ctx, Player player) =>
        new InputSpec("order") { Options = [.. ctx.Players.Select(p => p.Name)], Label = "Dodiruj redom: prvo onaj tko najviše" };

    /// <summary>A submitted order: every player's index exactly once.</summary>
    static List<int>? Picks(JsonElement value, int count)
    {
        if (value.ValueKind != JsonValueKind.Array) return null;
        var picks = value.EnumerateArray().Select(v => v.AsIndex(count)).OfType<int>().ToList();
        return picks.Count == count && picks.Distinct().Count() == count ? picks : null;
    }

    public string? Reject(QuestionContext ctx, Player player, JsonElement value) =>
        Picks(value, ctx.Players.Count) == null ? "Poredaj sve igrače." : null;

    static List<List<int>> Orders(QuestionContext ctx) => [.. ctx.For(Rank).Values.Select(s => Picks(s.Value, ctx.Players.Count)).OfType<List<int>>()];

    /// <summary>The group's order: players by the sum of the places they were given (ties: as they joined).</summary>
    static List<int> Consensus(QuestionContext ctx)
    {
        var orders = Orders(ctx);
        return [.. Enumerable.Range(0, ctx.Players.Count).OrderBy(i => orders.Sum(o => o.IndexOf(i))).ThenBy(i => i)];
    }

    static int Hits(QuestionContext ctx, Submission submission)
    {
        var consensus = Consensus(ctx);
        return Picks(submission.Value, consensus.Count)?.Where((pick, place) => consensus[place] == pick).Count() ?? 0;
    }

    public Dictionary<string, int> Score(QuestionContext ctx) =>
        Orders(ctx).Count < 2 ? [] : ctx.For(Rank)
            .Select(s => (s.Key, Points: ctx.Scoring.Correct * Hits(ctx, s.Value) / ctx.Players.Count))
            .Where(s => s.Points > 0)
            .ToDictionary(s => s.Key, s => s.Points);

    public HostQuestion HostView(QuestionContext ctx)
    {
        var view = HostQuestion.For(ctx);
        if (ctx.Players.Count < MinPlayers) view.Note = "Za ovu igru trebaju barem tri igrača.";
        else if (!ctx.Revealed) view.Note = "Poredajte cijelu ekipu na mobitelu, i sebe.";
        else
        {
            view.Options = [.. Consensus(ctx).Select((i, place) => new OptionView(ctx.Players[i].Name, Label: $"{place + 1}"))];
            view.Answers = [.. ctx.For(Rank).Select(s => new AnswerView($"{Hits(ctx, s.Value)}/{ctx.Players.Count}", [s.Key]))];
            view.Note = "Ovako vas je poredala ekipa.";
        }
        return view;
    }

    public PlayerReveal? PlayerView(QuestionContext ctx, Player player) =>
        ctx.For(Rank).TryGetValue(player.Id, out var submission)
            ? new($"S ekipom se slažeš na {Hits(ctx, submission)} od {ctx.Players.Count} mjesta", Tone: Hits(ctx, submission) > 0 ? "good" : null)
            : new("Bez odgovora");

    public JsonElement? BotAnswer(QuestionContext ctx, Player bot, Random rng) =>
        JsonSerializer.SerializeToElement(Enumerable.Range(0, ctx.Players.Count).OrderBy(_ => rng.Next()).ToArray());
}

/// <summary>One drawing in the gallery on the TV. Name and voters are filled in only at Reveal.</summary>
public record GalleryItem(string Label, object Strokes, string? Name = null, List<string>? Players = null, string? State = null);

/// <summary>
/// "Best drawing": everybody draws the same thing on their phone at once, then the drawings hang side by side
/// on the TV without names and everybody votes for the best one (not their own). Question: "prompt" (what to draw).
/// </summary>
public class GalleryRound : IRoundType
{
    const string Draw = "Draw", Vote = "Vote";
    const int VoteSeconds = 25, PerVote = 300;

    public string Id => "gallery";
    public bool Streaks => false;
    public int MinPlayers => 3;

    public IEnumerable<string> Validate(QuestionDef q)
    {
        if (string.IsNullOrWhiteSpace(q.Prompt)) yield return "nedostaje \"prompt\" (što se crta)";
    }

    /// <summary>Where the core keeps what one player has drawn on this question.</summary>
    public static string StrokesKey(Player player) => $"strokes:{player.Id}";

    static IEnumerable<Player> Drew(QuestionContext ctx) => ctx.Players.Where(p => ctx.State.ContainsKey(StrokesKey(p)));

    /// <summary>The drawings in the order they hang on the TV. Fixed when voting starts.</summary>
    static List<Player> Entries(QuestionContext ctx) => ctx.Once("entries", () => ctx.Shuffle(Drew(ctx)));

    static List<Player> Candidates(QuestionContext ctx, Player voter) => [.. Entries(ctx).Where(p => p != voter)];
    static string Label(QuestionContext ctx, Player author) => $"{(char)('A' + Entries(ctx).IndexOf(author))}";

    public IReadOnlyList<Step> Steps(QuestionContext ctx) =>
        ctx.Players.Count < MinPlayers ? []
        : ctx.Step != "" && Drew(ctx).Count() < 2 ? [new(Draw, ctx.Round.TimeLimitSeconds)] // nothing to choose between
        : [new(Draw, ctx.Round.TimeLimitSeconds), new(Vote, VoteSeconds)];

    public InputSpec? Input(QuestionContext ctx, Player player) => ctx.Step switch
    {
        Draw => new InputSpec("draw") { Label = $"Nacrtaj: {ctx.Question.Prompt}", Passive = true },
        Vote when Candidates(ctx, player) is { Count: > 0 } others =>
            new InputSpec("vote") { Options = [.. others.Select(p => $"Crtež {Label(ctx, p)}")], Label = "Koji je crtež najbolji? Pogledaj TV." },
        _ => null,
    };

    public string? Reject(QuestionContext ctx, Player player, JsonElement value) =>
        ctx.Step != Vote ? "Sad se crta." : value.AsIndex(Candidates(ctx, player).Count) == null ? "Neispravan odgovor." : null;

    /// <summary>Author id → who voted for their drawing.</summary>
    static ILookup<string, string> Votes(QuestionContext ctx) =>
        ctx.For(Vote).ToLookup(v => Candidates(ctx, ctx.Player(v.Key)!)[v.Value.Value.GetInt32()].Id, v => v.Key);

    public Dictionary<string, int> Score(QuestionContext ctx) => Votes(ctx).ToDictionary(v => v.Key, v => v.Count() * PerVote);

    public HostQuestion HostView(QuestionContext ctx)
    {
        var view = new HostQuestion { Prompt = $"Svi crtaju: {ctx.Question.Prompt}" };
        if (ctx.Players.Count < MinPlayers) view.Note = "Za ovu igru trebaju barem tri igrača.";
        else if (ctx.Step == Draw) view.Note = "Crtajte na mobitelu. Kad vrijeme istekne, glasa se za najbolji crtež.";
        else
        {
            var votes = Votes(ctx);
            var most = votes.Select(v => v.Count()).DefaultIfEmpty(0).Max();
            view.Gallery = [.. Entries(ctx).Select(p => ctx.Revealed
                ? new GalleryItem(Label(ctx, p), ctx.State[StrokesKey(p)], p.Name, [.. votes[p.Id]], most > 0 && votes[p.Id].Count() == most ? "correct" : null)
                : new GalleryItem(Label(ctx, p), ctx.State[StrokesKey(p)]))];
            if (view.Gallery.Count == 0) view.Note = "Nitko nije ništa nacrtao.";
        }
        return view;
    }

    /// <summary>The drawing with most votes.</summary>
    public Highlight? Highlight(QuestionContext ctx) =>
        Votes(ctx).MaxBy(v => v.Count()) is { } best && ctx.Player(best.Key) is { } author
            ? new(ctx.Question.Prompt ?? "", author.Name, null, ctx.State[StrokesKey(author)], best.Count())
            : null;

    public PlayerReveal? PlayerView(QuestionContext ctx, Player player)
    {
        var votes = Votes(ctx)[player.Id].Count();
        return votes > 0 ? new($"Glasova za tvoj crtež: {votes}", Tone: "good") : new("Ovaj put bez glasova");
    }
}
