using System.Globalization;
using System.Text.Json;
using Trivia.Content;

namespace Trivia.Game;

/// <summary>
/// Guess a number; the closest answers score. With "min" and "max" the phone shows a slider
/// (e.g. guess the year), otherwise a number field. Optional "step" and "unit".
/// </summary>
public class EstimateRound : IRoundType
{
    protected const string Question = "Question";

    public virtual string Id => "estimate";
    public bool Streaks => false;
    public string? OwnForm => "number";
    public int Par => 450;
    public bool Bets => true; // "closest" can be bet on

    public IEnumerable<string> Validate(QuestionDef q)
    {
        if (string.IsNullOrWhiteSpace(q.Prompt) && q.Image == null) yield return "nedostaje \"prompt\"";
        if (Target(q) is not { } target) yield return "\"answer\" mora biti broj (npr. \"1984\")";
        else if ((q.Number("min"), q.Number("max")) is ({ } min, { } max) && (min >= max || target < min || target > max))
            yield return "\"answer\" mora biti između \"min\" i \"max\"";
    }

    public virtual IReadOnlyList<Step> Steps(QuestionContext ctx) => [new Step(Question, ctx.Round.TimeLimitSeconds)];

    public virtual InputSpec? Input(QuestionContext ctx, Player player)
    {
        var q = ctx.Question;
        return (q.Number("min"), q.Number("max")) is ({ } min, { } max)
            ? new InputSpec("slider") { Min = min, Max = max, StepSize = q.Number("step") ?? 1, Unit = q.Text("unit") }
            : new InputSpec("number") { Unit = q.Text("unit") };
    }

    public virtual string? Reject(QuestionContext ctx, Player player, JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.Number || !double.IsFinite(value.GetDouble())) return "Upiši broj.";
        var q = ctx.Question;
        return value.GetDouble() < (q.Number("min") ?? double.MinValue) || value.GetDouble() > (q.Number("max") ?? double.MaxValue)
            ? "Broj je izvan raspona."
            : null;
    }

    public virtual Dictionary<string, int> Score(QuestionContext ctx) => Scoring.Proximity(ctx.Scoring, Distances(ctx));

    /// <summary>Everybody's guesses with their names, smallest first, without saying which is right (for games that show them before the answer).</summary>
    protected static List<AnswerView> Guesses(QuestionContext ctx) =>
        [.. ctx.For(Question).OrderBy(s => s.Value.Value.GetDouble()).Select(s => new AnswerView(TextMatch.Format(s.Value.Value.GetDouble(), ctx.Question.Text("unit")), [s.Key]))];

    public virtual HostQuestion HostView(QuestionContext ctx)
    {
        var view = HostQuestion.For(ctx);
        if (!ctx.Revealed) return view;
        var unit = ctx.Question.Text("unit");
        var distances = Distances(ctx);
        view.Answer = TextMatch.Format(Target(ctx.Question)!.Value, unit);
        view.Answers = [.. distances.OrderBy(d => d.Value).Select(d => new AnswerView(
            TextMatch.Format(ctx.For(Question)[d.Key].Value.GetDouble(), unit),
            [d.Key],
            d.Value == distances.Values.Min() ? "good" : null,
            d.Value == 0 ? "u sridu!" : $"promašaj {TextMatch.Format(d.Value)}"))];
        return view;
    }

    public PlayerReveal? PlayerView(QuestionContext ctx, Player player)
    {
        var unit = ctx.Question.Text("unit");
        var answer = $"Točan odgovor: {TextMatch.Format(Target(ctx.Question)!.Value, unit)}";
        return ctx.For(Question).TryGetValue(player.Id, out var s)
            ? new($"Tvoj odgovor: {TextMatch.Format(s.Value.GetDouble(), unit)}", answer, Closest(ctx, player) ? "good" : null)
            : new("Bez odgovora", answer);
    }

    public bool IsCorrect(QuestionContext ctx, Player player, int gain) => Closest(ctx, player);

    public JsonElement? BotAnswer(QuestionContext ctx, Player bot, Random rng)
    {
        var q = ctx.Question;
        var (min, max) = (q.Number("min"), q.Number("max"));
        var target = Target(q)!.Value;
        var guess = min != null && max != null ? min.Value + rng.NextDouble() * (max.Value - min.Value) : target * (0.5 + rng.NextDouble());
        return JsonSerializer.SerializeToElement(Math.Round(guess));
    }

    static double? Target(QuestionDef q) =>
        double.TryParse(q.Answer?.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : null;

    protected static Dictionary<string, double> Distances(QuestionContext ctx)
    {
        var target = Target(ctx.Question)!.Value;
        return ctx.For(Question).ToDictionary(s => s.Key, s => Math.Abs(s.Value.Value.GetDouble() - target));
    }

    protected static bool Closest(QuestionContext ctx, Player player)
    {
        var distances = Distances(ctx);
        return distances.TryGetValue(player.Id, out var mine) && mine == distances.Values.Min();
    }
}
