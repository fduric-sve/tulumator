using System.Text.Json;
using Trivia.Content;

namespace Trivia.Game;

/// <summary>
/// The workhorse: a question with one right answer. With "options" it is played as a choice, otherwise
/// as free text matched against "answer" and "accepted". Correct answers score base points plus speed.
/// Optional extras: "image", "cover" (hidden rectangle on the image), "effect": "blur" (image sharpens over time).
/// </summary>
public class QuizRound(string id, bool requireOptions = false) : IRoundType
{
    protected const string Question = "Question";

    public string Id => id;
    public string? OwnForm => requireOptions ? "choice" : "text";

    public virtual IEnumerable<string> Validate(QuestionDef q)
    {
        if (string.IsNullOrWhiteSpace(q.Prompt) && q.Image == null) yield return "nedostaje \"prompt\"";
        if (string.IsNullOrWhiteSpace(q.Answer)) yield return "nedostaje \"answer\"";
        else if (q.Options == null)
        {
            if (requireOptions) yield return "nedostaje \"options\"";
        }
        else if (q.Options.Count is < 2 or > 6) yield return "\"options\" mora imati 2 do 6 odgovora";
        else if (!q.Options.Contains(q.Answer)) yield return "\"answer\" mora biti jednak jednom od \"options\"";
        if (q.Raw("cover") is { } cover && new[] { "x", "y", "w", "h" }.Any(k => cover.Prop(k)?.ValueKind != JsonValueKind.Number))
            yield return "\"cover\" mora imati brojeve x, y, w i h (u postocima slike)";
    }

    public virtual IReadOnlyList<Step> Steps(QuestionContext ctx) => [new Step(Question, ctx.Round.TimeLimitSeconds)];

    public InputSpec Input(QuestionContext ctx, Player player) =>
        ctx.Question.Options is { } options ? new InputSpec("choice") { Options = options, Seed = ctx.SeedFor(player) } : new InputSpec("text");

    public string? Reject(QuestionContext ctx, Player player, JsonElement value)
    {
        if (ctx.Question.Options is { } options) return value.AsIndex(options.Count) == null ? "Neispravan odgovor." : null;
        return value.AsText() is { Length: <= 100 } ? null : "Upiši odgovor.";
    }

    /// <summary>Whether the player answered correctly, after any correction by the host.</summary>
    protected bool Correct(QuestionContext ctx, string playerId)
    {
        if (!ctx.For(Question).TryGetValue(playerId, out var submission)) return false;
        if (ctx.State.TryGetValue($"judge:{playerId}", out var judged)) return (bool)judged;
        return ctx.Question.Options is { } options
            ? submission.Value.GetInt32() == options.IndexOf(ctx.Question.Answer!)
            : TextMatch.Matches(submission.Value.GetString()!, ctx.Question);
    }

    /// <summary>Right means a right answer, whatever else a game built on this one pays for (a survivor's bonus).</summary>
    public bool IsCorrect(QuestionContext ctx, Player player, int gain) => Correct(ctx, player.Id);

    public virtual Dictionary<string, int> Score(QuestionContext ctx) =>
        ctx.For(Question)
            .Where(s => Correct(ctx, s.Key))
            .ToDictionary(s => s.Key, s => Scoring.Speed(ctx.Scoring, s.Value.RemainingFraction, typed: ctx.Question.Options == null));

    public virtual HostQuestion HostView(QuestionContext ctx)
    {
        var view = HostQuestion.For(ctx);
        var answers = ctx.For(Question);
        if (ctx.Question.Options is { } options)
        {
            var correct = options.IndexOf(ctx.Question.Answer!);
            view.Options = [.. options.Select((option, i) => ctx.Revealed
                ? new OptionView(option, i == correct ? "correct" : "wrong", [.. answers.Where(s => s.Value.Value.GetInt32() == i).Select(s => s.Key)])
                : new OptionView(option))];
        }
        else if (ctx.Revealed)
        {
            view.Answer = ctx.Question.Answer;
            // One card per player; clicking it flips the verdict (spec 6: host can accept or reject an answer).
            view.Answers = [.. answers.Select(s =>
            {
                var correct = Correct(ctx, s.Key);
                return new AnswerView(s.Value.Value.GetString()!, [s.Key], correct ? "good" : "bad", Action: new { player = s.Key, correct = !correct });
            })];
        }
        return view;
    }

    public virtual PlayerReveal? PlayerView(QuestionContext ctx, Player player)
    {
        if (!ctx.For(Question).ContainsKey(player.Id)) return new("Bez odgovora", $"Točan odgovor: {ctx.Question.Answer}");
        return Correct(ctx, player.Id) ? new("Točno!", Tone: "good") : new("Netočno", $"Točan odgovor: {ctx.Question.Answer}", "bad");
    }

    public bool HostAction(QuestionContext ctx, JsonElement action)
    {
        if (action.Prop("player")?.AsText() is not { } player || action.Prop("correct") is not { ValueKind: JsonValueKind.True or JsonValueKind.False } correct) return false;
        ctx.State[$"judge:{player}"] = correct.GetBoolean();
        return true;
    }

    public IReadOnlyList<int>? WrongOptions(QuestionContext ctx) =>
        ctx.Question.Options is { Count: >= 3 } options
            ? [.. Enumerable.Range(0, options.Count).Where(i => options[i] != ctx.Question.Answer)]
            : null;

    public JsonElement? BotAnswer(QuestionContext ctx, Player bot, Random rng) =>
        ctx.Question.Options == null && rng.Next(2) == 0 ? JsonSerializer.SerializeToElement(ctx.Question.Answer) : null;
}
