using System.Globalization;
using System.Text.Json;
using Trivia.Content;

namespace Trivia.Game;

/// <summary>One lane of a race on the TV. Value is held back where watching it would give the game away; Place comes at Reveal.</summary>
public record RaceLane(string Id, string Name, string Color, double? Value, bool Done, int? Place);

/// <summary>A mini-game as the TV shows it: everybody side by side. Max: the number at the end of the lane; without one, the best so far.</summary>
public record RaceView(string Kind, bool LowerWins, bool Hidden, List<RaceLane> Lanes, int? Max = null);

/// <summary>
/// Mini-games of skill: the phone measures by itself (taps, time, motion) and reports a number, and the server only ranks.
/// Question: "kind" (one of Kinds), "prompt" (the mini-game's name), "seconds" (play time),
/// and for timing an optional "target" in seconds. Everybody starts together after a short "Ready" step.
/// </summary>
public class MiniRound : IRoundType
{
    const string Ready = "Ready", Play = "Play";
    const int TimingExtraSeconds = 6, ReactionSeconds = 10, FalseStart = 9999;
    const double DefaultTarget = 5;
    static readonly string[] SensorKinds = ["shake", "still", "tilt", "lights", "collect"]; // before Kinds, which is built from it
    static readonly string[] Kinds = ["tap", "catch", "timing", "reaction", "arrows", "numbers", "odd", "colors", "aim", .. SensorKinds];
    static readonly CultureInfo Croatian = CultureInfo.GetCultureInfo("hr-HR");

    public string Id => "mini";
    public int MinPlayers => 2;
    public bool Streaks => false;
    public bool Bets => false;
    public bool Final => true;
    public int Par => 200;

    /// <summary>Whether a question needs the phone's motion sensors.</summary>
    public static bool NeedsSensors(QuestionDef q) => SensorKinds.Contains(q.Text("kind"));

    /// <summary>Whether every connected human's phone has said its motion sensors work.</summary>
    public static bool EverybodyHasSensors(IEnumerable<Player> players) => players.Where(p => !p.IsBot && p.Connected).All(p => p.Sensors);

    public IEnumerable<string> Validate(QuestionDef q)
    {
        if (!Kinds.Contains(q.Text("kind"))) yield return $"\"kind\" mora biti jedno od: {string.Join(", ", Kinds)}";
        if (string.IsNullOrWhiteSpace(q.Prompt)) yield return "nedostaje \"prompt\" (ime mini-igre)";
        if (q.Number("seconds") is not (>= 5 and <= 30)) yield return "\"seconds\" mora biti od 5 do 30";
        if (q.Raw("target") != null && q.Number("target") is not (>= 1 and <= 20)) yield return "\"target\" mora biti od 1 do 20 (sekunde)";
    }

    /// <summary>
    /// The kind actually played, fixed when the question starts: a game that needs motion sensors is played as "tap"
    /// (for the same time) when not every phone in the room has them.
    /// </summary>
    static string Kind(QuestionContext ctx) => ctx.Once("kind", () =>
        NeedsSensors(ctx.Question) && !EverybodyHasSensors(ctx.Players) ? "tap" : ctx.Question.Text("kind")!);

    static bool LowerWins(string kind) => kind is "timing" or "reaction" or "still";
    /// <summary>Where seeing the others' numbers live would spoil it (or mean nothing), the TV gets them only at Reveal.</summary>
    static bool Hidden(string kind) => LowerWins(kind);
    /// <summary>Whether the numbers of the game being played are kept from the TV until Reveal.</summary>
    public static bool Hides(QuestionContext ctx) => Hidden(Kind(ctx));

    static double Target(QuestionContext ctx) => ctx.Question.Number("target") ?? DefaultTarget;
    /// <summary>Reaction: how long after the start the signal comes. The same for everybody.</summary>
    static int Delay(QuestionContext ctx) => ctx.Once("delay", () => ctx.Rng(1).Next(2000, 6001));

    /// <summary>Time to read what to do: longest where the phone also has to be picked up and moved.</summary>
    static int ReadySeconds(string kind) => kind is "tap" or "catch" or "timing" or "reaction" ? 4 : SensorKinds.Contains(kind) ? 10 : 7;

    static int PlaySeconds(QuestionContext ctx) => Kind(ctx) switch
    {
        "timing" => (int)Math.Ceiling(Target(ctx)) + TimingExtraSeconds,
        "reaction" => ReactionSeconds,
        _ => (int)ctx.Question.Number("seconds")!.Value,
    };

    static string Label(QuestionContext ctx) => Kind(ctx) switch
    {
        "tap" => "Dodiruj što brže možeš!",
        "catch" => "Dodirni svaku metu čim se pojavi.",
        "timing" => $"Dodirni točno kad prođe {TextMatch.Format(Target(ctx))} s. Sat se usput sakrije.",
        "reaction" => "Dodirni čim ekran pozeleni. Prerano se ne računa.",
        "shake" => "Tresi mobitel što jače možeš!",
        "still" => "Drži mobitel što mirnije.",
        "arrows" => "Povuci prstom kamo pokazuje strelica. Crvena strelica: povuci suprotno!",
        "numbers" => "Dodiruj brojeve redom, od 1 nadalje.",
        "odd" => "Dodirni polje druge boje. Promašaj odnosi bod.",
        "colors" => "Dodirni boju kojom je riječ obojena, a ne onu koja piše.",
        "aim" => "Pet puta zaustavi crtu što bliže sredini.",
        "lights" => "Zeleno: tresi mobitel! Crveno: stani, inače gubiš.",
        "collect" => "Naginji mobitel i skupljaj novčiće kuglicom.",
        _ => "Naginji mobitel i drži kuglicu u krugu.",
    };

    // The clocks are exact: the phones measure against them.
    public IReadOnlyList<Step> Steps(QuestionContext ctx) => [new(Ready, ReadySeconds(Kind(ctx)), Fixed: true), new(Play, PlaySeconds(ctx), Fixed: true)];

    public InputSpec? Input(QuestionContext ctx, Player player) => new InputSpec("mini")
    {
        Kind = Kind(ctx),
        Target = Kind(ctx) == "timing" ? Target(ctx) : null,
        Delay = Kind(ctx) == "reaction" ? Delay(ctx) : null,
        Seed = ctx.Seed,
        Label = Label(ctx),
        Passive = ctx.Step != Play,
    };

    /// <summary>Player id → the latest number their phone reported.</summary>
    static Dictionary<string, double> Values(QuestionContext ctx) => ctx.Once("values", () => new Dictionary<string, double>());

    /// <summary>Takes a number a phone reports while playing. Returns whether it was one.</summary>
    public static bool Report(QuestionContext ctx, Player player, double value)
    {
        if (ctx.Step != Play || !double.IsFinite(value) || value < 0) return false;
        Values(ctx)[player.Id] = value;
        return true;
    }

    /// <summary>A phone that is done hands in its final number as its answer.</summary>
    public string? Reject(QuestionContext ctx, Player player, JsonElement value) =>
        value.ValueKind == JsonValueKind.Number && Report(ctx, player, value.GetDouble()) ? null : "Neispravan odgovor.";

    /// <summary>1 for the best number; equal numbers share a place; null without a result.</summary>
    static int? Place(QuestionContext ctx, string playerId)
    {
        var (values, lower) = (Values(ctx), LowerWins(Kind(ctx)));
        return values.TryGetValue(playerId, out var mine) ? 1 + values.Values.Count(other => lower ? other < mine : other > mine) : null;
    }

    static bool Counts(QuestionContext ctx, double value) => !(Kind(ctx) == "reaction" && value >= FalseStart);

    public Dictionary<string, int> Score(QuestionContext ctx)
    {
        var ranks = ctx.Scoring.MiniRanks;
        return Values(ctx).Where(v => Counts(ctx, v.Value) && ranks.Length > 0)
            .ToDictionary(v => v.Key, v => ranks[Math.Min(Place(ctx, v.Key)!.Value, ranks.Length) - 1]);
    }

    public HostQuestion HostView(QuestionContext ctx)
    {
        var view = new HostQuestion { Prompt = ctx.Question.Prompt, Note = ctx.Revealed ? null : Label(ctx) };
        if (ctx.Step == Ready) return view;
        var (kind, values, done) = (Kind(ctx), Values(ctx), ctx.For(Play));
        var show = ctx.Revealed || !Hidden(kind);
        view.Race = new RaceView(kind, LowerWins(kind), Hidden(kind),
        [
            .. ctx.Players
                .Select(p => new RaceLane(p.Id, p.Name, p.Color, show && values.TryGetValue(p.Id, out var value) ? value : null, done.ContainsKey(p.Id), ctx.Revealed ? Place(ctx, p.Id) : null))
                .OrderBy(lane => lane.Place ?? int.MaxValue),
        ]);
        return view;
    }

    static string Count(int n, string one, string few, string many) =>
        $"{n} {(n % 10 == 1 && n % 100 != 11 ? one : n % 10 is >= 2 and <= 4 && n % 100 is < 12 or > 14 ? few : many)}";

    /// <summary>The number in words, as the phone shows it at Reveal.</summary>
    static string Words(QuestionContext ctx, double value) => Kind(ctx) switch
    {
        "tap" => Count((int)value, "dodir", "dodira", "dodira"),
        "catch" => Count((int)value, "pogodak", "pogotka", "pogodaka"),
        "timing" => $"pogreška {(value / 1000).ToString("0.00", Croatian)} s",
        "reaction" => Counts(ctx, value) ? $"{(int)value} ms" : "prerano!",
        "shake" or "lights" => $"snaga {(int)value}",
        "arrows" or "numbers" or "odd" or "colors" => $"točnih: {(int)value}",
        "aim" => $"{(int)value} od 500",
        "collect" => $"novčića: {(int)value}",
        "still" => $"pomak {(int)value}",
        _ => $"{(value / 1000).ToString("0.0", Croatian)} s u krugu",
    };

    public PlayerReveal? PlayerView(QuestionContext ctx, Player player) =>
        Values(ctx).TryGetValue(player.Id, out var value)
            ? new($"{Place(ctx, player.Id)}. mjesto", Words(ctx, value), Place(ctx, player.Id) == 1 && Counts(ctx, value) ? "good" : null)
            : new("Bez rezultata");

    /// <summary>A bot's final number: something a person could have got.</summary>
    public JsonElement? BotAnswer(QuestionContext ctx, Player bot, Random rng)
    {
        var seconds = PlaySeconds(ctx);
        return JsonSerializer.SerializeToElement(Kind(ctx) switch
        {
            "tap" => seconds * rng.Next(4, 8),
            "catch" => seconds * rng.Next(1, 3),
            "timing" => rng.Next(50, 900),
            "reaction" => rng.Next(8) == 0 ? FalseStart : rng.Next(220, 600),
            "shake" => seconds * rng.Next(40, 120),
            "still" => seconds * rng.Next(2, 30),
            "arrows" or "numbers" or "odd" or "colors" => rng.Next(seconds / 2, seconds + 1),
            "aim" => rng.Next(150, 450),
            "lights" => seconds * rng.Next(15, 60),
            "collect" => rng.Next(2, seconds / 2 + 2),
            _ => seconds * rng.Next(300, 900),
        });
    }
}
