using System.Text.Json;
using Trivia.Content;

namespace Trivia.Game;

// Phase 6 extras. Each is independent of the others.

/// <summary>
/// Name as many as you can: players type answers one at a time until the clock runs out and see at once
/// whether each one counts. Question field "items": a list of answers, each a string or a list of accepted spellings.
/// </summary>
public class ListRound : IRoundType
{
    const string Listing = "Listing";

    public string Id => "list";
    public int Par => 500;
    public bool Streaks => false;

    public IEnumerable<string> Validate(QuestionDef q)
    {
        if (string.IsNullOrWhiteSpace(q.Prompt)) yield return "nedostaje \"prompt\"";
        if (Items(q).Count == 0) yield return "nedostaje \"items\" (popis točnih odgovora)";
    }

    /// <summary>Every accepted answer with its spellings; the first spelling is the one shown.</summary>
    static List<List<string>> Items(QuestionDef q) =>
        q.Raw("items") is not { ValueKind: JsonValueKind.Array } items ? []
        : [.. items.EnumerateArray()
            .Select(item => item.ValueKind == JsonValueKind.Array
                ? item.EnumerateArray().Select(s => s.AsText()).OfType<string>().ToList()
                : item.AsText() is { } single ? [single] : [])
            .Where(spellings => spellings.Count > 0)];

    /// <summary>Indices of the items each player has found so far.</summary>
    static Dictionary<string, List<int>> Found(QuestionContext ctx) => ctx.Once("found", () => new Dictionary<string, List<int>>());
    static List<int> FoundBy(QuestionContext ctx, string playerId) => Found(ctx).GetValueOrDefault(playerId) ?? [];
    /// <summary>What counts as this player's list: in teams ("mode": "pairs") it is shared.</summary>
    static List<int> ListOf(QuestionContext ctx, Player player) =>
        !ctx.Round.IsPairs || Teams.Index(ctx, player) is var team && team < 0 ? FoundBy(ctx, player.Id)
        : [.. Teams.Of(ctx)[team].SelectMany(p => FoundBy(ctx, p.Id))];

    public IReadOnlyList<Step> Steps(QuestionContext ctx) => [new(Listing, ctx.Round.TimeLimitSeconds, Multi: true)];

    public InputSpec? Input(QuestionContext ctx, Player player)
    {
        var items = Items(ctx.Question);
        return new InputSpec("text") { Label = ctx.Round.IsPairs ? "Popis je zajednički: podijelite se!" : "Upisuj jedan po jedan", Entries = [.. ListOf(ctx, player).Select(i => items[i][0])] };
    }

    /// <summary>The step takes many answers, so an accepted one is recorded here rather than by the core.</summary>
    public string? Reject(QuestionContext ctx, Player player, JsonElement value)
    {
        if (value.AsText() is not { Length: <= 100 } text) return "Upiši odgovor.";
        // An exact spelling wins over a near one, so "Austrija" is not taken for a typo of "Australija".
        var (items, key) = (Items(ctx.Question), TextMatch.Key(text));
        var index = items.FindIndex(spellings => spellings.Any(s => TextMatch.Key(s) == key));
        if (index < 0) index = items.FindIndex(spellings => TextMatch.Matches(text, spellings));
        if (index < 0) return "Nije na popisu.";
        if (ListOf(ctx, player).Contains(index)) return ctx.Round.IsPairs ? "To već imate." : "To već imaš.";
        if (!Found(ctx).TryGetValue(player.Id, out var mine)) Found(ctx)[player.Id] = mine = [];
        mine.Add(index);
        return null;
    }

    public Dictionary<string, int> Score(QuestionContext ctx) =>
        ctx.Players.Where(p => ListOf(ctx, p).Count > 0).ToDictionary(p => p.Id, p => ListOf(ctx, p).Count * ctx.Scoring.ListItem);

    public HostQuestion HostView(QuestionContext ctx)
    {
        var view = HostQuestion.For(ctx);
        if (!ctx.Revealed)
        {
            view.Note = string.Join(" · ", ctx.Round.IsPairs
                ? Teams.Of(ctx).Select((members, team) => $"{Teams.Title(ctx, team)} {ListOf(ctx, members[0]).Count}")
                : ctx.Players.Select(p => $"{p.Name} {FoundBy(ctx, p.Id).Count}"));
            return view;
        }
        view.Answers = [.. Items(ctx.Question).Select((spellings, i) =>
        {
            var finders = ctx.Players.Where(p => FoundBy(ctx, p.Id).Contains(i)).Select(p => p.Id).ToList();
            return new AnswerView(spellings[0], finders, finders.Count > 0 ? "good" : "bad");
        })];
        return view;
    }

    public PlayerReveal? PlayerView(QuestionContext ctx, Player player) =>
        new($"Pogođeno: {ListOf(ctx, player).Count} od {Items(ctx.Question).Count}", Tone: ListOf(ctx, player).Count > 0 ? "good" : null);

    public JsonElement? BotAnswer(QuestionContext ctx, Player bot, Random rng)
    {
        var items = Items(ctx.Question);
        return JsonSerializer.SerializeToElement(items[rng.Next(items.Count)][0]);
    }
}

/// <summary>
/// Map: tap where the place is; the closest taps score. Question fields "lat" and "lng";
/// optional "bounds" [west, south, east, north] on the question or the round frames the map.
/// </summary>
public class MapRound : IRoundType
{
    const string Question = "Question";

    public string Id => "map";
    public int Par => 450;
    public bool Streaks => false;
    public bool Bets => true; // "closest" can be bet on

    public IEnumerable<string> Validate(QuestionDef q)
    {
        if (string.IsNullOrWhiteSpace(q.Prompt)) yield return "nedostaje \"prompt\"";
        if (string.IsNullOrWhiteSpace(q.Answer)) yield return "nedostaje \"answer\" (naziv mjesta)";
        if (q.Number("lat") is not (>= -90 and <= 90) || q.Number("lng") is not (>= -180 and <= 180))
            yield return "nedostaju koordinate \"lat\" i \"lng\"";
        if (q.Raw("bounds") is { } bounds && ParseBounds(bounds) == null)
            yield return "\"bounds\" mora biti [zapad, jug, istok, sjever]";
    }

    static double[]? ParseBounds(JsonElement? value)
    {
        if (value is not { ValueKind: JsonValueKind.Array } array || array.GetArrayLength() != 4) return null;
        if (array.EnumerateArray().Any(n => n.ValueKind != JsonValueKind.Number)) return null;
        var b = array.EnumerateArray().Select(n => n.GetDouble()).ToArray();
        return b[0] < b[2] && b[1] < b[3] ? b : null;
    }

    static double[]? Bounds(QuestionContext ctx) => ParseBounds(ctx.Question.Raw("bounds")) ?? ParseBounds(ctx.Round.Raw("bounds"));

    public IReadOnlyList<Step> Steps(QuestionContext ctx) => [new(Question, ctx.Round.TimeLimitSeconds)];

    public InputSpec? Input(QuestionContext ctx, Player player) => new InputSpec("map") { Bounds = Bounds(ctx) };

    public string? Reject(QuestionContext ctx, Player player, JsonElement value) =>
        Point(value) is { Lat: >= -90 and <= 90, Lng: >= -180 and <= 180 } ? null : "Dodirni mjesto na karti.";

    static (double Lat, double Lng)? Point(JsonElement value) =>
        value.Prop("lat") is { ValueKind: JsonValueKind.Number } lat && value.Prop("lng") is { ValueKind: JsonValueKind.Number } lng
            ? (lat.GetDouble(), lng.GetDouble())
            : null;

    /// <summary>Great-circle distance in kilometres.</summary>
    public static double Km(double lat1, double lng1, double lat2, double lng2)
    {
        static double Rad(double degrees) => degrees * Math.PI / 180;
        var a = Math.Pow(Math.Sin(Rad(lat2 - lat1) / 2), 2)
            + Math.Cos(Rad(lat1)) * Math.Cos(Rad(lat2)) * Math.Pow(Math.Sin(Rad(lng2 - lng1) / 2), 2);
        return 6371 * 2 * Math.Asin(Math.Min(1, Math.Sqrt(a)));
    }

    static Dictionary<string, double> Distances(QuestionContext ctx)
    {
        var (lat, lng) = (ctx.Question.Number("lat")!.Value, ctx.Question.Number("lng")!.Value);
        return ctx.For(Question).ToDictionary(s => s.Key, s =>
        {
            var tap = Point(s.Value.Value)!.Value;
            return Math.Round(Km(lat, lng, tap.Lat, tap.Lng));
        });
    }

    static bool Closest(QuestionContext ctx, Player player)
    {
        var distances = Distances(ctx);
        return distances.TryGetValue(player.Id, out var mine) && mine == distances.Values.Min();
    }

    public Dictionary<string, int> Score(QuestionContext ctx) => Scoring.Proximity(ctx.Scoring, Distances(ctx), ctx.Scoring.MapExactKm);

    public HostQuestion HostView(QuestionContext ctx)
    {
        var view = HostQuestion.For(ctx);
        var q = ctx.Question;
        view.Map = new
        {
            Bounds = Bounds(ctx),
            Target = ctx.Revealed ? new { Lat = q.Number("lat"), Lng = q.Number("lng") } : null,
            Pins = ctx.Revealed
                ? ctx.For(Question).Select(s => new { Player = s.Key, Point(s.Value.Value)!.Value.Lat, Point(s.Value.Value)!.Value.Lng }).ToList()
                : null,
        };
        if (!ctx.Revealed) return view;
        var distances = Distances(ctx);
        view.Answer = q.Answer;
        view.Answers = [.. distances.OrderBy(d => d.Value).Select(d =>
            new AnswerView(TextMatch.Format(d.Value, "km"), [d.Key], d.Value == distances.Values.Min() ? "good" : null))];
        return view;
    }

    public PlayerReveal? PlayerView(QuestionContext ctx, Player player) =>
        Distances(ctx).TryGetValue(player.Id, out var km)
            ? new($"Promašaj: {TextMatch.Format(km, "km")}", ctx.Question.Answer, Closest(ctx, player) ? "good" : null)
            : new("Bez odgovora", ctx.Question.Answer);

    public bool IsCorrect(QuestionContext ctx, Player player, int gain) => Closest(ctx, player);
}

/// <summary>
/// Drawing: one player draws the word on their phone, live on the TV, while the others type guesses
/// (as many as they like). Players take turns drawing, one per question.
/// </summary>
public class DrawRound : IRoundType
{
    const string Drawing = "Drawing";

    public string Id => "draw";
    public bool Final => true;
    public string? OwnForm => "word";
    public int MinPlayers => 2;

    public IEnumerable<string> Validate(QuestionDef q)
    {
        if (string.IsNullOrWhiteSpace(q.Answer)) yield return "nedostaje \"answer\" (pojam koji se crta)";
    }

    /// <summary>Whose turn it is to draw; "" when there is nobody to draw for.</summary>
    static string Drawer(QuestionContext ctx) => ctx.Once("drawer", () =>
    {
        var able = ctx.Players.Where(p => p.Connected).ToList();
        return ctx.Players.Count < 2 || able.Count == 0 ? "" : able[ctx.QuestionIndex % able.Count].Id;
    });

    public IReadOnlyList<Step> Steps(QuestionContext ctx) => Drawer(ctx) == "" ? [] : [new(Drawing, ctx.Round.TimeLimitSeconds)];

    public InputSpec? Input(QuestionContext ctx, Player player) =>
        player.Id == Drawer(ctx)
            ? new InputSpec("draw") { Label = $"Nacrtaj: {ctx.Question.Answer}", Passive = true }
            : new InputSpec("text") { Label = "Što se crta?" };

    /// <summary>Wrong guesses are turned away so the player can keep trying; only the right one is kept.</summary>
    public string? Reject(QuestionContext ctx, Player player, JsonElement value)
    {
        if (player.Id == Drawer(ctx)) return "Ti crtaš.";
        if (value.AsText() is not { Length: <= 100 } guess) return "Upiši odgovor.";
        return TextMatch.Matches(guess, ctx.Question) ? null : "Nije to. Pokušaj opet.";
    }

    public Dictionary<string, int> Score(QuestionContext ctx)
    {
        var guessed = ctx.For(Drawing);
        var result = guessed.ToDictionary(g => g.Key, g => Scoring.Speed(ctx.Scoring, g.Value.RemainingFraction));
        if (guessed.Count > 0 && Drawer(ctx) != "") result[Drawer(ctx)] = guessed.Count * ctx.Scoring.DrawPerGuess;
        return result;
    }

    public HostQuestion HostView(QuestionContext ctx)
    {
        if (Drawer(ctx) == "") return new HostQuestion { Prompt = "Za crtanje trebaju barem dva igrača." };
        var view = new HostQuestion
        {
            Title = $"Crta: {ctx.Name(Drawer(ctx))}",
            Strokes = ctx.State.GetValueOrDefault("strokes") ?? Array.Empty<object>(),
        };
        if (!ctx.Revealed) return view;
        view.Answer = ctx.Question.Answer;
        view.Answers = [.. ctx.For(Drawing).Keys.Select(id => new AnswerView("pogodak", [id], "good"))];
        view.FunFact = ctx.Question.FunFact;
        return view;
    }

    /// <summary>A drawing somebody recognised.</summary>
    public Highlight? Highlight(QuestionContext ctx) =>
        ctx.For(Drawing).Count > 0 && ctx.State.TryGetValue("strokes", out var strokes)
            ? new(ctx.Question.Answer ?? "", ctx.Name(Drawer(ctx)), null, strokes, ctx.For(Drawing).Count)
            : null;

    public PlayerReveal? PlayerView(QuestionContext ctx, Player player)
    {
        var guessed = ctx.For(Drawing);
        if (player.Id == Drawer(ctx)) return new($"Pogodilo ih je: {guessed.Count}", Tone: guessed.Count > 0 ? "good" : null);
        return guessed.ContainsKey(player.Id) ? new("Točno!", Tone: "good") : new("Bez pogotka", $"Pojam: {ctx.Question.Answer}", "bad");
    }

    public JsonElement? BotAnswer(QuestionContext ctx, Player bot, Random rng) =>
        rng.Next(2) == 0 ? JsonSerializer.SerializeToElement(ctx.Question.Answer) : null;
}

/// <summary>
/// Put things in order: the phone shows the items shuffled and the player taps them first to last.
/// Question field "items": the items in the correct order (3 to 6); optional "values": what to show next to each at Reveal.
/// Points: those of a correct answer (with speed), scaled by the share of items in the right place.
/// </summary>
public class OrderRound : IRoundType
{
    const string Question = "Question";

    public string Id => "order";

    static List<string> Strings(QuestionDef q, string key) =>
        q.Raw(key) is { ValueKind: JsonValueKind.Array } list
            ? [.. list.EnumerateArray().Select(v => v.ValueKind == JsonValueKind.Number ? v.GetRawText() : v.AsText()).OfType<string>()]
            : [];

    static List<string> Items(QuestionDef q) => Strings(q, "items");

    public IEnumerable<string> Validate(QuestionDef q)
    {
        if (string.IsNullOrWhiteSpace(q.Prompt)) yield return "nedostaje \"prompt\"";
        var items = Items(q);
        if (items.Count is < 3 or > 6 || items.Distinct().Count() != items.Count)
            yield return "\"items\" mora imati 3 do 6 različitih stavki, točnim redom";
        if (q.Raw("values") != null && Strings(q, "values").Count != items.Count)
            yield return "\"values\" mora imati po jednu vrijednost za svaku stavku";
    }

    /// <summary>Position on the phone → index of the item in the correct order.</summary>
    static List<int> Shuffled(QuestionContext ctx) => ctx.Once("shuffled", () =>
    {
        var order = ctx.Shuffle(Enumerable.Range(0, Items(ctx.Question).Count));
        if (order.SequenceEqual(order.Order())) order.Reverse(); // never show them already sorted
        return order;
    });

    /// <summary>A submitted order: every phone position exactly once.</summary>
    static List<int>? Picks(JsonElement value, int count)
    {
        if (value.ValueKind != JsonValueKind.Array) return null;
        var picks = value.EnumerateArray().Select(v => v.AsIndex(count)).OfType<int>().ToList();
        return picks.Count == count && picks.Distinct().Count() == count ? picks : null;
    }

    /// <summary>How many items the player put in the right place.</summary>
    static int Hits(QuestionContext ctx, Submission submission)
    {
        var shuffled = Shuffled(ctx);
        return Picks(submission.Value, shuffled.Count)!.Where((pick, place) => shuffled[pick] == place).Count();
    }

    public IReadOnlyList<Step> Steps(QuestionContext ctx) => [new(Question, ctx.Round.TimeLimitSeconds)];

    public InputSpec? Input(QuestionContext ctx, Player player)
    {
        var items = Items(ctx.Question);
        return new InputSpec("order") { Options = [.. Shuffled(ctx).Select(i => items[i])], Label = "Dodiruj redom, od prvog do zadnjeg", Seed = ctx.SeedFor(player) };
    }

    public string? Reject(QuestionContext ctx, Player player, JsonElement value) =>
        Picks(value, Items(ctx.Question).Count) == null ? "Poredaj sve stavke." : null;

    public Dictionary<string, int> Score(QuestionContext ctx)
    {
        var count = Items(ctx.Question).Count;
        return ctx.For(Question)
            .Select(s => (s.Key, Points: Scoring.Speed(ctx.Scoring, s.Value.RemainingFraction) * Hits(ctx, s.Value) / count))
            .Where(s => s.Points > 0)
            .ToDictionary(s => s.Key, s => s.Points);
    }

    public HostQuestion HostView(QuestionContext ctx)
    {
        var view = HostQuestion.For(ctx);
        var items = Items(ctx.Question);
        if (!ctx.Revealed)
        {
            view.Options = [.. Shuffled(ctx).Select(i => new OptionView(items[i]))];
            return view;
        }
        var values = Strings(ctx.Question, "values");
        view.Options = [.. items.Select((item, i) => new OptionView(item, "correct", Note: values.ElementAtOrDefault(i), Label: $"{i + 1}"))];
        view.Answers = [.. ctx.For(Question).Select(s =>
        {
            var hits = Hits(ctx, s.Value);
            return new AnswerView($"{hits}/{items.Count}", [s.Key], hits == items.Count ? "good" : hits == 0 ? "bad" : null);
        })];
        return view;
    }

    public PlayerReveal? PlayerView(QuestionContext ctx, Player player)
    {
        if (!ctx.For(Question).TryGetValue(player.Id, out var submission)) return new("Bez odgovora");
        var (hits, count) = (Hits(ctx, submission), Items(ctx.Question).Count);
        return hits == count ? new("Sve na mjestu!", Tone: "good") : new($"Na mjestu: {hits} od {count}", Tone: hits > 0 ? "good" : "bad");
    }

    public bool IsCorrect(QuestionContext ctx, Player player, int gain) =>
        ctx.For(Question).TryGetValue(player.Id, out var submission) && Hits(ctx, submission) == Items(ctx.Question).Count;

    public JsonElement? BotAnswer(QuestionContext ctx, Player bot, Random rng) =>
        JsonSerializer.SerializeToElement(Enumerable.Range(0, Items(ctx.Question).Count).OrderBy(_ => rng.Next()).ToArray());
}
