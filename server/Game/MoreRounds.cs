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
    public string? OwnForm => "prompt";
    public int Par => 200;
    public bool Streaks => false;
    public int MinPlayers => 3;

    public IEnumerable<string> Validate(QuestionDef q)
    {
        if (string.IsNullOrWhiteSpace(q.Prompt)) yield return "nedostaje \"prompt\"";
    }

    /// <summary>The players to put in order, fixed when the question starts: somebody joining halfway must not void the orders already sent.</summary>
    static List<Player> Ranked(QuestionContext ctx) => ctx.Once("ranked", () => ctx.Players.ToList());

    public IReadOnlyList<Step> Steps(QuestionContext ctx) => Ranked(ctx).Count < MinPlayers ? [] : [new(Rank, ctx.Round.TimeLimitSeconds)];

    public InputSpec? Input(QuestionContext ctx, Player player) =>
        new InputSpec("order") { Options = [.. Ranked(ctx).Select(p => p.Name)], Label = "Dodiruj redom: prvo onaj tko najviše" };

    /// <summary>A submitted order: every player's index exactly once.</summary>
    static List<int>? Picks(JsonElement value, int count)
    {
        if (value.ValueKind != JsonValueKind.Array) return null;
        var picks = value.EnumerateArray().Select(v => v.AsIndex(count)).OfType<int>().ToList();
        return picks.Count == count && picks.Distinct().Count() == count ? picks : null;
    }

    public string? Reject(QuestionContext ctx, Player player, JsonElement value) =>
        Picks(value, Ranked(ctx).Count) == null ? "Poredaj sve igrače." : null;

    static List<List<int>> Orders(QuestionContext ctx) => [.. ctx.For(Rank).Values.Select(s => Picks(s.Value, Ranked(ctx).Count)).OfType<List<int>>()];

    /// <summary>The group's order: players by the sum of the places they were given (ties: as they joined).</summary>
    static List<int> Consensus(QuestionContext ctx)
    {
        var orders = Orders(ctx);
        return [.. Enumerable.Range(0, Ranked(ctx).Count).OrderBy(i => orders.Sum(o => o.IndexOf(i))).ThenBy(i => i)];
    }

    static int Hits(QuestionContext ctx, Submission submission)
    {
        var consensus = Consensus(ctx);
        return Picks(submission.Value, consensus.Count)?.Where((pick, place) => consensus[place] == pick).Count() ?? 0;
    }

    public Dictionary<string, int> Score(QuestionContext ctx) =>
        Orders(ctx).Count < 2 ? [] : ctx.For(Rank)
            .Select(s => (s.Key, Points: ctx.Scoring.Correct * Hits(ctx, s.Value) / Ranked(ctx).Count))
            .Where(s => s.Points > 0)
            .ToDictionary(s => s.Key, s => s.Points);

    public HostQuestion HostView(QuestionContext ctx)
    {
        var view = HostQuestion.For(ctx);
        if (Ranked(ctx).Count < MinPlayers) view.Note = "Za ovu igru trebaju barem tri igrača.";
        else if (!ctx.Revealed) view.Note = "Poredajte cijelu ekipu na mobitelu, i sebe.";
        else
        {
            view.Options = [.. Consensus(ctx).Select((i, place) => new OptionView(Ranked(ctx)[i].Name, Label: $"{place + 1}"))];
            view.Answers = [.. ctx.For(Rank).Select(s => new AnswerView($"{Hits(ctx, s.Value)}/{Ranked(ctx).Count}", [s.Key]))];
            view.Note = "Ovako vas je poredala ekipa.";
        }
        return view;
    }

    public PlayerReveal? PlayerView(QuestionContext ctx, Player player) =>
        ctx.For(Rank).TryGetValue(player.Id, out var submission)
            ? new($"S ekipom se slažeš na {Hits(ctx, submission)} od {Ranked(ctx).Count} mjesta", Tone: Hits(ctx, submission) > 0 ? "good" : null)
            : new("Bez odgovora");

    public JsonElement? BotAnswer(QuestionContext ctx, Player bot, Random rng) =>
        JsonSerializer.SerializeToElement(Enumerable.Range(0, Ranked(ctx).Count).OrderBy(_ => rng.Next()).ToArray());
}

/// <summary>One drawing in the gallery on the TV. Name and voters are filled in only at Reveal.</summary>
/// <summary>One entry in the gallery on the TV: a drawing (Strokes) or a photo (Image). Name and voters are filled in only at Reveal.</summary>
public record GalleryItem(string Label, object? Strokes, string? Name = null, List<string>? Players = null, string? State = null, string? Image = null);

/// <summary>
/// "Best drawing": everybody draws the same thing on their phone at once, then the drawings hang side by side
/// on the TV without names and everybody votes for the best one (not their own). Question: "prompt" (what to draw).
/// </summary>
public class GalleryRound : IRoundType
{
    const string Draw = "Draw", Vote = "Vote";
    public const int VoteSeconds = 25, PerVote = 300;

    public string Id => "gallery";
    public string? OwnForm => "prompt";
    public int Par => 250; // one vote per player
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

/// <summary>
/// "Photo challenge": everybody takes a picture of the same thing with their phone, then the pictures hang side by side on
/// the TV without names and everybody votes for the best one (not their own). Question: "prompt" (what to shoot).
/// The picture itself comes in over HTTP and is kept by the room; here it is only its address (see <see cref="Room.SubmitPhoto"/>).
/// </summary>
public class PhotoRound : IRoundType
{
    const string Shoot = "Shoot", Vote = "Vote";

    /// <summary>A one-pixel JPEG, for bots: they have no camera.</summary>
    public static readonly byte[] Placeholder = Convert.FromBase64String(
        "/9j/4AAQSkZJRgABAQEASABIAAD/2wBDAP//////////////////////////////////////////////////////////////////////////////////////wgALCAABAAEBAREA/8QAFBABAAAAAAAAAAAAAAAAAAAAAP/aAAgBAQABPxA=");

    public string Id => "photo";
    public bool Streaks => false;
    public int MinPlayers => 3;
    public string? OwnForm => "prompt";
    public int Par => 250; // one vote per player

    public IEnumerable<string> Validate(QuestionDef q)
    {
        if (string.IsNullOrWhiteSpace(q.Prompt)) yield return "nedostaje \"prompt\" (što se slika)";
    }

    /// <summary>Where the core puts the address of the picture one player took on this question.</summary>
    public static string PhotoKey(Player player) => $"photo:{player.Id}";

    static string? Url(QuestionContext ctx, Player player) => ctx.State.GetValueOrDefault(PhotoKey(player)) as string;

    /// <summary>The pictures in the order they hang on the TV. Fixed when voting starts.</summary>
    static List<Player> Entries(QuestionContext ctx) => ctx.Once("entries", () => ctx.Shuffle(ctx.Players.Where(p => ctx.For(Shoot).ContainsKey(p.Id))));

    static List<Player> Candidates(QuestionContext ctx, Player voter) => [.. Entries(ctx).Where(p => p != voter)];
    static string Label(QuestionContext ctx, Player author) => $"{(char)('A' + Entries(ctx).IndexOf(author))}";

    public IReadOnlyList<Step> Steps(QuestionContext ctx) =>
        ctx.Players.Count < MinPlayers ? []
        : ctx.Step != "" && ctx.For(Shoot).Count < 2 ? [new(Shoot, ctx.Round.TimeLimitSeconds)] // nothing to choose between
        : [new(Shoot, ctx.Round.TimeLimitSeconds), new(Vote, GalleryRound.VoteSeconds)];

    public InputSpec? Input(QuestionContext ctx, Player player) => ctx.Step switch
    {
        Shoot => new InputSpec("photo") { Label = $"Slikaj: {ctx.Question.Prompt}" },
        Vote when Candidates(ctx, player) is { Count: > 0 } others => new InputSpec("vote")
        {
            Options = [.. others.Select(p => $"Slika {Label(ctx, p)}")],
            Images = [.. others.Select(p => Url(ctx, p)!)],
            Label = "Koja je slika najbolja?",
        },
        _ => null,
    };

    /// <summary>In Shoot the only acceptable answer is the address the core has just filed this player's picture under.</summary>
    public string? Reject(QuestionContext ctx, Player player, JsonElement value) =>
        ctx.Step == Vote ? (value.AsIndex(Candidates(ctx, player).Count) == null ? "Neispravan odgovor." : null)
        : value.AsText() is { } url && url == Url(ctx, player) ? null
        : "Pošalji sliku.";

    /// <summary>Author id → who voted for their picture.</summary>
    static ILookup<string, string> Votes(QuestionContext ctx) =>
        ctx.For(Vote).ToLookup(v => Candidates(ctx, ctx.Player(v.Key)!)[v.Value.Value.GetInt32()].Id, v => v.Key);

    public Dictionary<string, int> Score(QuestionContext ctx) => Votes(ctx).ToDictionary(v => v.Key, v => v.Count() * GalleryRound.PerVote);

    public HostQuestion HostView(QuestionContext ctx)
    {
        var view = new HostQuestion { Prompt = $"Svi slikaju: {ctx.Question.Prompt}" };
        if (ctx.Players.Count < MinPlayers) view.Note = "Za ovu igru trebaju barem tri igrača.";
        else if (ctx.Step == Shoot) view.Note = "Slikajte mobitelom. Kad svi pošalju sliku ili vrijeme istekne, glasa se za najbolju.";
        else
        {
            var votes = Votes(ctx);
            var most = votes.Select(v => v.Count()).DefaultIfEmpty(0).Max();
            view.Gallery = [.. Entries(ctx).Select(p => ctx.Revealed
                ? new GalleryItem(Label(ctx, p), null, p.Name, [.. votes[p.Id]], most > 0 && votes[p.Id].Count() == most ? "correct" : null, Url(ctx, p))
                : new GalleryItem(Label(ctx, p), null, Image: Url(ctx, p)))];
            if (view.Gallery.Count == 0) view.Note = "Nitko nije poslao sliku.";
        }
        return view;
    }

    /// <summary>The picture with most votes.</summary>
    public Highlight? Highlight(QuestionContext ctx) =>
        Votes(ctx).MaxBy(v => v.Count()) is { } best && ctx.Player(best.Key) is { } author
            ? new(ctx.Question.Prompt ?? "", author.Name, null, null, best.Count(), Url(ctx, author))
            : null;

    public PlayerReveal? PlayerView(QuestionContext ctx, Player player)
    {
        var votes = Votes(ctx)[player.Id].Count();
        return votes > 0 ? new($"Glasova za tvoju sliku: {votes}", Tone: "good") : new("Ovaj put bez glasova");
    }
}
