using System.Text.Json;
using Trivia.Content;

namespace Trivia.Game;

/// <summary>
/// "What connects them?": clues come up one at a time and everybody types what they have in common.
/// A wrong guess is turned away, so players keep trying; the earlier the clue you got it on, the more it pays.
/// Question: "clues" (3 to 6, the hardest first), "answer" and optional "accepted".
/// </summary>
public class CluesRound : IRoundType
{
    const int First = 1000, Drop = 150, Least = 300;

    public string Id => "clues";
    public bool Final => true;

    static List<string> Clues(QuestionDef q) =>
        q.Raw("clues") is { ValueKind: JsonValueKind.Array } list ? [.. list.EnumerateArray().Select(c => c.AsText()).OfType<string>()] : [];

    public IEnumerable<string> Validate(QuestionDef q)
    {
        if (Clues(q).Count is < 3 or > 6) yield return "\"clues\" mora imati 3 do 6 tragova";
        if (string.IsNullOrWhiteSpace(q.Answer)) yield return "nedostaje \"answer\" (što ih povezuje)";
    }

    static string Key(int clue) => $"Clue#{clue}";
    /// <summary>Which clue is the newest one on the screen (0 = the first); at Reveal, the last one.</summary>
    static int Shown(QuestionContext ctx) => ctx.Step.Split('#') is [_, var index] ? int.Parse(index) : Clues(ctx.Question).Count - 1;
    static int Points(int clue) => Math.Max(Least, First - Drop * clue);

    /// <summary>Player id → the clue they got it on.</summary>
    static Dictionary<string, int> Solved(QuestionContext ctx) =>
        Enumerable.Range(0, Clues(ctx.Question).Count).SelectMany(i => ctx.For(Key(i)).Keys.Select(id => (id, i))).ToDictionary(x => x.id, x => x.i);

    /// <summary>One step per clue; once everybody connected has it, the clues still to come are skipped.</summary>
    public IReadOnlyList<Step> Steps(QuestionContext ctx)
    {
        var count = Clues(ctx.Question).Count;
        if (ctx.Step != "" && ctx.Players.Where(p => p.Connected).All(p => Solved(ctx).ContainsKey(p.Id))) count = Shown(ctx) + 1;
        return [.. Enumerable.Range(0, count).Select(i => new Step(Key(i), ctx.Round.TimeLimitSeconds))];
    }

    public InputSpec? Input(QuestionContext ctx, Player player) =>
        Solved(ctx).ContainsKey(player.Id) ? null : new InputSpec("text") { Label = $"Što ih povezuje? Trag {Shown(ctx) + 1} od {Clues(ctx.Question).Count}" };

    public string? Reject(QuestionContext ctx, Player player, JsonElement value) =>
        value.AsText() is not { Length: <= 100 } guess ? "Upiši odgovor."
        : TextMatch.Matches(guess, ctx.Question) ? null
        : "Nije to. Pokušaj opet.";

    public Dictionary<string, int> Score(QuestionContext ctx) => Solved(ctx).ToDictionary(s => s.Key, s => Points(s.Value));

    public HostQuestion HostView(QuestionContext ctx)
    {
        var clues = Clues(ctx.Question);
        var shown = Shown(ctx);
        var view = new HostQuestion
        {
            Prompt = "Što ih povezuje?",
            Options = [.. clues.Take(shown + 1).Select((clue, i) => new OptionView(clue, Label: $"{i + 1}"))],
        };
        if (!ctx.Revealed)
        {
            view.Note = $"Trag {shown + 1} od {clues.Count}. Sada vrijedi {Points(shown)} bodova.";
            return view;
        }
        view.Answer = ctx.Question.Answer;
        view.Answers = [.. Solved(ctx).OrderBy(s => s.Value).Select(s => new AnswerView($"na tragu {s.Value + 1}", [s.Key], "good", $"+{Points(s.Value)}"))];
        view.FunFact = ctx.Question.FunFact;
        return view;
    }

    public PlayerReveal? PlayerView(QuestionContext ctx, Player player) =>
        Solved(ctx).TryGetValue(player.Id, out var clue)
            ? new($"Pogodak na tragu {clue + 1}", ctx.Question.Answer, "good")
            : new("Bez pogotka", $"Veza: {ctx.Question.Answer}", "bad");

    public JsonElement? BotAnswer(QuestionContext ctx, Player bot, Random rng) =>
        rng.Next(3) == 0 ? JsonSerializer.SerializeToElement(ctx.Question.Answer) : null;
}

/// <summary>
/// "Words from letters": a handful of letters and a minute; everybody types as many words as they can make from them,
/// using each letter no more often than it is there. Longer words pay more, and a word nobody else found pays double.
/// There is no dictionary: the host strikes out what is not a word. Question: "letters" (a word to take the letters from).
/// </summary>
public class WordsRound : IRoundType
{
    const string Writing = "Writing";
    const int MinLength = 3, PerLetter = 100, MaxWords = 40;

    public string Id => "words";
    public bool Streaks => false;

    /// <summary>The letters to play with, lower case without diacritics, as they are compared.</summary>
    static string Letters(QuestionDef q) => TextMatch.Key(q.Text("letters") ?? "");

    public IEnumerable<string> Validate(QuestionDef q)
    {
        if (Letters(q).Length is < 5 or > 10) yield return "\"letters\" mora biti riječ od 5 do 10 slova";
    }

    /// <summary>The letters as they stand on the screens: shuffled, upper case, with their diacritics.</summary>
    static string Tiles(QuestionContext ctx) => ctx.Once("tiles", () =>
        string.Join(" ", ctx.Shuffle(ctx.Question.Text("letters")!.Trim().ToUpperInvariant().Where(char.IsLetter))));

    static Dictionary<string, List<string>> All(QuestionContext ctx) => ctx.Once("words", () => new Dictionary<string, List<string>>());
    static List<string> Of(QuestionContext ctx, string playerId) => All(ctx).GetValueOrDefault(playerId) ?? [];
    static HashSet<string> Struck(QuestionContext ctx) => ctx.Once("struck", () => new HashSet<string>());

    /// <summary>Whether a word can be laid out with the letters, each used at most as often as it is there.</summary>
    static bool Fits(string word, string letters)
    {
        var left = letters.ToList();
        return word.All(left.Remove);
    }

    public IReadOnlyList<Step> Steps(QuestionContext ctx) => [new(Writing, ctx.Round.TimeLimitSeconds, Multi: true)];

    public InputSpec? Input(QuestionContext ctx, Player player) =>
        new InputSpec("text") { Label = $"Slova: {Tiles(ctx)}", Entries = Of(ctx, player.Id) };

    /// <summary>The step takes many words, so an accepted one is recorded here rather than by the core.</summary>
    public string? Reject(QuestionContext ctx, Player player, JsonElement value)
    {
        if (value.AsText() is not { Length: <= 20 } text || TextMatch.Key(text) is not { Length: >= MinLength } word) return $"Barem {MinLength} slova.";
        if (!Fits(word, Letters(ctx.Question))) return "Koristi samo zadana slova, svako koliko ga ima.";
        if (!All(ctx).TryGetValue(player.Id, out var mine)) All(ctx)[player.Id] = mine = [];
        if (mine.Contains(word)) return "Tu riječ već imaš.";
        if (mine.Count >= MaxWords) return "Dosta je, čekaj kraj.";
        mine.Add(word);
        return null;
    }

    static int Finders(QuestionContext ctx, string word) => All(ctx).Values.Count(words => words.Contains(word));
    static int Points(QuestionContext ctx, string word) =>
        Struck(ctx).Contains(word) ? 0 : (word.Length - MinLength + 1) * PerLetter * (Finders(ctx, word) == 1 ? 2 : 1);

    public Dictionary<string, int> Score(QuestionContext ctx) =>
        All(ctx).Select(p => (p.Key, Points: p.Value.Sum(word => Points(ctx, word)))).Where(p => p.Points > 0).ToDictionary(p => p.Key, p => p.Points);

    public HostQuestion HostView(QuestionContext ctx)
    {
        var view = new HostQuestion { Prompt = $"Složi što više riječi\n{Tiles(ctx)}" };
        if (!ctx.Revealed)
        {
            view.Note = string.Join(" · ", ctx.Players.Select(p => $"{p.Name} {Of(ctx, p.Id).Count}"));
            return view;
        }
        view.Answers = [.. All(ctx).Values.SelectMany(words => words).Distinct().OrderByDescending(word => word.Length).ThenBy(word => word).Take(36)
            .Select(word => new AnswerView(
                word,
                [.. ctx.Players.Where(p => Of(ctx, p.Id).Contains(word)).Select(p => p.Id)],
                Struck(ctx).Contains(word) ? "bad" : Finders(ctx, word) == 1 ? "good" : null,
                Struck(ctx).Contains(word) ? "ne vrijedi" : $"+{Points(ctx, word)}",
                new { strike = word }))];
        view.Note = view.Answers.Count == 0 ? "Nitko nije složio nijednu riječ." : "Nije riječ? Klikni je na laptopu i bodovi se poništavaju. Riječ koju je našao samo jedan vrijedi dvostruko.";
        return view;
    }

    /// <summary>A click on a word strikes it out for everybody who wrote it, or brings it back.</summary>
    public bool HostAction(QuestionContext ctx, JsonElement action)
    {
        if (!ctx.Revealed || action.Prop("strike")?.AsText() is not { } word || Finders(ctx, word) == 0) return false;
        if (!Struck(ctx).Remove(word)) Struck(ctx).Add(word);
        return true;
    }

    public PlayerReveal? PlayerView(QuestionContext ctx, Player player) =>
        new($"Riječi: {Of(ctx, player.Id).Count(word => !Struck(ctx).Contains(word))}", Tone: Of(ctx, player.Id).Count > 0 ? "good" : null);

    /// <summary>A bot lays out a few letters in the order they come; it is not much of a speller.</summary>
    public JsonElement? BotAnswer(QuestionContext ctx, Player bot, Random rng)
    {
        var letters = Letters(ctx.Question);
        var start = rng.Next(letters.Length - MinLength + 1);
        return JsonSerializer.SerializeToElement(letters.Substring(start, Math.Min(letters.Length - start, MinLength + rng.Next(3))));
    }
}

/// <summary>
/// "Remember the sequence": coloured pads light up one after another on the TV, then everybody repeats the
/// sequence on their phone. Question: "length" (how many flashes, 3 to 10).
/// </summary>
public class MemoryRound : IRoundType
{
    const string Watch = "Watch", Repeat = "Repeat";
    const int Pads = 4, PerHit = 100;
    static readonly string[] Colors = ["#e5322d", "#0a8fd6", "#ffc21a", "#00a36c"];

    public string Id => "memory";

    static int Length(QuestionDef q) => (int)(q.Number("length") ?? 4);

    public IEnumerable<string> Validate(QuestionDef q)
    {
        if (Length(q) is < 3 or > 10) yield return "\"length\" mora biti od 3 do 10";
    }

    static List<int> Sequence(QuestionContext ctx) => ctx.Once("sequence", () =>
    {
        var rng = ctx.Rng();
        return Enumerable.Range(0, Length(ctx.Question)).Select(_ => rng.Next(Pads)).ToList();
    });

    /// <summary>Watching takes about a second a flash; nobody does anything on the phone meanwhile.</summary>
    public IReadOnlyList<Step> Steps(QuestionContext ctx) =>
        [new(Watch, Length(ctx.Question) + 3), new(Repeat, ctx.Round.TimeLimitSeconds)];

    public InputSpec? Input(QuestionContext ctx, Player player) =>
        ctx.Step == Repeat ? new InputSpec("pads") { Colors = Colors, Max = Length(ctx.Question), Label = "Ponovi niz istim redom" } : null;

    static List<int>? Taps(JsonElement value) =>
        value.ValueKind == JsonValueKind.Array && value.GetArrayLength() <= 12 ? [.. value.EnumerateArray().Select(v => v.AsIndex(Pads) ?? -1)] : null;

    public string? Reject(QuestionContext ctx, Player player, JsonElement value) =>
        ctx.Step != Repeat ? "Još gledaj TV."
        : Taps(value) is { } taps && taps.Count == Length(ctx.Question) && !taps.Contains(-1) ? null
        : "Ponovi cijeli niz.";

    /// <summary>How many flashes from the start the player got right before the first slip.</summary>
    static int Hits(QuestionContext ctx, Submission submission) =>
        Taps(submission.Value)!.Zip(Sequence(ctx)).TakeWhile(pair => pair.First == pair.Second).Count();

    public Dictionary<string, int> Score(QuestionContext ctx) =>
        ctx.For(Repeat)
            .Select(s => (s.Key, Hits: Hits(ctx, s.Value), s.Value.RemainingFraction))
            .Select(s => (s.Key, Points: s.Hits == Length(ctx.Question) ? Scoring.Speed(ctx.Scoring, s.RemainingFraction) : s.Hits * PerHit / 2))
            .Where(s => s.Points > 0)
            .ToDictionary(s => s.Key, s => s.Points);

    public HostQuestion HostView(QuestionContext ctx)
    {
        var view = new HostQuestion { Prompt = ctx.Step == Watch ? "Zapamti niz!" : ctx.Revealed ? "Ovo je bio niz" : "Ponovi niz na mobitelu" };
        // The sequence is on the TV only while it is being shown, and again at the end.
        if (ctx.Step == Watch || ctx.Revealed) view.Flash = new FlashView(Sequence(ctx), Colors, ctx.Step == Watch);
        if (ctx.Revealed)
            view.Answers = [.. ctx.For(Repeat).Select(s =>
            {
                var hits = Hits(ctx, s.Value);
                return new AnswerView($"{hits}/{Length(ctx.Question)}", [s.Key], hits == Length(ctx.Question) ? "good" : null);
            })];
        return view;
    }

    public PlayerReveal? PlayerView(QuestionContext ctx, Player player)
    {
        if (!ctx.For(Repeat).TryGetValue(player.Id, out var submission)) return new("Bez odgovora");
        var (hits, length) = (Hits(ctx, submission), Length(ctx.Question));
        return hits == length ? new("Cijeli niz!", Tone: "good") : new($"Točno do {hits}. od {length}", Tone: "bad");
    }

    public bool IsCorrect(QuestionContext ctx, Player player, int gain) =>
        ctx.For(Repeat).TryGetValue(player.Id, out var submission) && Hits(ctx, submission) == Length(ctx.Question);

    public JsonElement? BotAnswer(QuestionContext ctx, Player bot, Random rng) =>
        JsonSerializer.SerializeToElement(Sequence(ctx).Select(pad => rng.Next(5) == 0 ? rng.Next(Pads) : pad).ToArray());
}

/// <summary>Coloured pads for the TV. Playing = light them up one after another now; otherwise show the whole sequence.</summary>
public record FlashView(IReadOnlyList<int> Items, IReadOnlyList<string> Colors, bool Playing);
