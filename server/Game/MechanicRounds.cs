using System.Text.Json;
using Trivia.Content;

namespace Trivia.Game;

// Phase 4 mechanics that are whole rounds. The host switches them on by adding them to the evening's playlist.

/// <summary>
/// Elimination: a wrong answer (or none) knocks you out for the rest of the round. Knocked-out players keep
/// answering for small points, and whoever is still standing after the last question gets a bonus.
/// If everyone still standing misses, nobody is knocked out, so there is always a survivor.
/// </summary>
public class EliminationRound() : QuizRound("elimination", requireOptions: true)
{
    static HashSet<string> Out(QuestionContext ctx) => ctx.RoundOnce("out", () => new HashSet<string>());

    /// <summary>Who was out when this question started. Scoring starts from here so it can safely run twice.</summary>
    static HashSet<string> OutBefore(QuestionContext ctx) => ctx.Once("outBefore", () => new HashSet<string>(Out(ctx)));

    public override IReadOnlyList<Step> Steps(QuestionContext ctx)
    {
        OutBefore(ctx);
        return base.Steps(ctx);
    }

    public override Dictionary<string, int> Score(QuestionContext ctx)
    {
        var before = OutBefore(ctx);
        var result = new Dictionary<string, int>();
        var fallen = new List<string>();
        foreach (var player in ctx.Players)
        {
            var correct = Correct(ctx, player.Id);
            if (before.Contains(player.Id))
            {
                if (correct) result[player.Id] = ctx.Scoring.EliminatedCorrect;
            }
            else if (correct) result[player.Id] = Scoring.Speed(ctx.Scoring, ctx.For(Question)[player.Id].RemainingFraction);
            else fallen.Add(player.Id);
        }

        var standing = ctx.Players.Select(p => p.Id).Except(before).ToList();
        if (fallen.Count == standing.Count) fallen.Clear(); // everyone missed: nobody goes
        var outNow = Out(ctx);
        outNow.Clear();
        outNow.UnionWith(before.Concat(fallen));

        if (ctx.LastQuestion)
            foreach (var survivor in standing.Except(fallen))
                result[survivor] = result.GetValueOrDefault(survivor) + ctx.Scoring.SurvivorBonus;
        return result;
    }

    public override HostQuestion HostView(QuestionContext ctx)
    {
        var view = base.HostView(ctx);
        var before = OutBefore(ctx);
        string Names(IEnumerable<string> ids) => string.Join(", ", ids.Select(ctx.Name));
        if (!ctx.Revealed) view.Note = $"U igri: {Names(ctx.Players.Select(p => p.Id).Except(before))}";
        else
        {
            var fallen = Out(ctx).Except(before).ToList();
            var standing = ctx.Players.Select(p => p.Id).Except(Out(ctx));
            view.Note = (fallen.Count > 0 ? $"Ispadaju: {Names(fallen)}. " : "Nitko ne ispada. ")
                + (ctx.LastQuestion ? $"Preživjeli s bonusom: {Names(standing)}" : $"Još u igri: {Names(standing)}");
        }
        return view;
    }

    public override PlayerReveal? PlayerView(QuestionContext ctx, Player player)
    {
        var answer = $"Točan odgovor: {ctx.Question.Answer}";
        if (OutBefore(ctx).Contains(player.Id))
            return Correct(ctx, player.Id) ? new("Točno!", "Izvan igre si, ali skupljaš male bodove.", "good") : new("Netočno", answer, "bad");
        return Out(ctx).Contains(player.Id) ? new("Ispadaš!", answer, "bad") : new("Još si u igri!", Tone: "good");
    }
}

/// <summary>
/// Higher or lower: is B's value higher or lower than A's? Each correct answer in a row is worth more than the one before;
/// a miss ends the streak. Question fields: a, aValue, b, bValue, optional unit; "prompt" names what is compared.
/// </summary>
public class HigherLowerRound : IRoundType
{
    const string Question = "Question";
    static readonly string[] Choices = ["Više", "Niže"];

    public string Id => "higher-lower";
    public int Par => 250;

    public IEnumerable<string> Validate(QuestionDef q)
    {
        if (string.IsNullOrWhiteSpace(q.Prompt)) yield return "nedostaje \"prompt\" (što se uspoređuje)";
        if (q.Text("a") == null || q.Text("b") == null) yield return "nedostaju \"a\" i \"b\" (nazivi stvari koje se uspoređuju)";
        if (q.Number("aValue") is not { } a || q.Number("bValue") is not { } b) yield return "nedostaju brojevi \"aValue\" i \"bValue\"";
        else if (a == b) yield return "\"aValue\" i \"bValue\" ne smiju biti jednaki";
    }

    public IReadOnlyList<Step> Steps(QuestionContext ctx)
    {
        StreaksBefore(ctx);
        return [new(Question, ctx.Round.TimeLimitSeconds)];
    }

    static Dictionary<string, int> Streaks(QuestionContext ctx) => ctx.RoundOnce("streaks", () => new Dictionary<string, int>());
    static Dictionary<string, int> StreaksBefore(QuestionContext ctx) => ctx.Once("streaksBefore", () => new Dictionary<string, int>(Streaks(ctx)));

    static int CorrectIndex(QuestionDef q) => q.Number("bValue") > q.Number("aValue") ? 0 : 1;
    static bool Correct(QuestionContext ctx, string playerId) =>
        ctx.For(Question).TryGetValue(playerId, out var s) && s.Value.GetInt32() == CorrectIndex(ctx.Question);

    public InputSpec? Input(QuestionContext ctx, Player player) => new InputSpec("choice") { Options = Choices };

    public string? Reject(QuestionContext ctx, Player player, JsonElement value) => value.AsIndex(2) == null ? "Neispravan odgovor." : null;

    public Dictionary<string, int> Score(QuestionContext ctx)
    {
        var before = StreaksBefore(ctx);
        var streaks = Streaks(ctx);
        var result = new Dictionary<string, int>();
        foreach (var player in ctx.Players)
        {
            streaks[player.Id] = Correct(ctx, player.Id) ? before.GetValueOrDefault(player.Id) + 1 : 0;
            if (streaks[player.Id] > 0) result[player.Id] = ctx.Scoring.StreakFirst + (streaks[player.Id] - 1) * ctx.Scoring.StreakStep;
        }
        return result;
    }

    public HostQuestion HostView(QuestionContext ctx)
    {
        var q = ctx.Question;
        var unit = q.Text("unit");
        var answers = ctx.For(Question);
        return new HostQuestion
        {
            // What is compared leads the question: bare numbers under a place name say nothing.
            Prompt = $"{q.Prompt}\n{q.Text("a")}: {TextMatch.Format(q.Number("aValue")!.Value, unit)}\n{q.Text("b")}: {(ctx.Revealed ? TextMatch.Format(q.Number("bValue")!.Value, unit) : "više ili niže?")}",
            Image = q.Image,
            Options = [.. Choices.Select((choice, i) => ctx.Revealed
                ? new OptionView(choice, i == CorrectIndex(q) ? "correct" : "wrong", [.. answers.Where(s => s.Value.Value.GetInt32() == i).Select(s => s.Key)])
                : new OptionView(choice))],
            FunFact = ctx.Revealed ? q.FunFact : null,
        };
    }

    public PlayerReveal? PlayerView(QuestionContext ctx, Player player) =>
        Correct(ctx, player.Id) ? new("Točno!", $"Niz: {Streaks(ctx).GetValueOrDefault(player.Id)}", "good") : new("Netočno", "Niz kreće ispočetka.", "bad");
}

/// <summary>
/// Duel: the two leaders answer a short series of questions while everyone else bets on the winner first
/// and then answers along for small points. Uses several entries of its file per question.
/// </summary>
public class DuelRound : IRoundType
{
    const string Betting = "Betting";
    const int QuestionsPerDuel = 3, BettingSeconds = 20, WatcherCorrect = 100;
    const string WatcherLabel = "Odgovaraj i ti: svaki točan odgovor nosi 100 bodova.";
    static readonly QuizRound Quiz = new("duel", requireOptions: true);

    public string Id => "duel";
    public int Par => 250; // two play for the prize, the rest for small points
    public int MinPlayers => 2;

    public IEnumerable<string> Validate(QuestionDef q) => Quiz.Validate(q);

    public int MaxQuestions(RoundDef round) => Math.Max(1, round.Questions.Count / QuestionsPerDuel);

    /// <summary>The two connected players with the most points when the duel starts; none when there are not two.</summary>
    static List<string> Duelists(QuestionContext ctx) => ctx.Once("duelists", () =>
        ctx.Players.Where(p => p.Connected).OrderByDescending(p => p.Score).Take(2).Select(p => p.Id).ToList() is { Count: 2 } two ? two : []);

    /// <summary>This duel's questions, dealt from one shuffled deck for the whole game so no duel repeats another's.</summary>
    static List<QuestionDef> Questions(QuestionContext ctx) => ctx.Once("questions", () =>
    {
        var deck = ctx.RoundOnce("deck", () => ctx.Shuffle(ctx.Pool));
        return Enumerable.Range(0, Math.Min(QuestionsPerDuel, deck.Count)).Select(i => deck[(ctx.QuestionIndex * QuestionsPerDuel + i) % deck.Count]).ToList();
    });

    static (string Kind, int Index) Current(QuestionContext ctx) =>
        ctx.Step.Split('#') is [var kind, var index] ? (kind, int.Parse(index)) : (ctx.Step, -1);

    public IReadOnlyList<Step> Steps(QuestionContext ctx)
    {
        var steps = new List<Step>();
        if (Duelists(ctx).Count < 2) return steps;
        if (ctx.Players.Count > 2) steps.Add(new(Betting, BettingSeconds));
        for (var i = 0; i < Questions(ctx).Count; i++)
        {
            steps.Add(new($"Q#{i}", ctx.Round.TimeLimitSeconds));
            steps.Add(new($"Show#{i}"));
        }
        return steps;
    }

    public InputSpec? Input(QuestionContext ctx, Player player)
    {
        var isDuelist = Duelists(ctx).Contains(player.Id);
        return Current(ctx) switch
        {
            (Betting, _) when !isDuelist => new InputSpec("vote")
            {
                Options = [.. Duelists(ctx).Select(ctx.Name)],
                Colors = [.. Duelists(ctx).Select(id => ctx.Player(id)?.Color ?? "#fff")],
                Label = "Tko pobjeđuje u dvoboju?",
            },
            ("Q", var i) => new InputSpec("choice") { Options = Questions(ctx)[i].Options, Seed = ctx.SeedFor(player), Label = isDuelist ? null : WatcherLabel },
            _ => null,
        };
    }

    public string? Reject(QuestionContext ctx, Player player, JsonElement value)
    {
        var count = Current(ctx) is ("Q", var i) ? Questions(ctx)[i].Options!.Count : 2;
        return value.AsIndex(count) == null ? "Neispravan odgovor." : null;
    }

    static bool Right(QuestionContext ctx, int index, Submission answer)
    {
        var q = Questions(ctx)[index];
        return answer.Value.GetInt32() == q.Options!.IndexOf(q.Answer!);
    }

    /// <summary>Correct answers in the first <paramref name="upTo"/> questions, and total speed as the tie-breaker.</summary>
    static (int Points, double Speed) Tally(QuestionContext ctx, string duelist, int upTo)
    {
        var right = Enumerable.Range(0, upTo)
            .Select(i => ctx.For($"Q#{i}").TryGetValue(duelist, out var answer) && Right(ctx, i, answer) ? answer : null)
            .OfType<Submission>()
            .ToList();
        return (right.Count, right.Sum(a => a.RemainingFraction));
    }

    /// <summary>The winner's id, or null when even speed cannot separate them.</summary>
    static string? Winner(QuestionContext ctx)
    {
        if (Duelists(ctx) is not [var first, var second]) return null;
        var (a, b) = (Tally(ctx, first, QuestionsPerDuel), Tally(ctx, second, QuestionsPerDuel));
        return a == b ? null : a.CompareTo(b) > 0 ? first : second;
    }

    public Dictionary<string, int> Score(QuestionContext ctx)
    {
        var result = new Dictionary<string, int>();
        var duelists = Duelists(ctx);
        if (duelists.Count < 2) return result;
        // Everybody else answers along: a flat amount per right answer, no speed bonus.
        foreach (var watcher in ctx.Players.Where(p => !duelists.Contains(p.Id)))
            if (Tally(ctx, watcher.Id, QuestionsPerDuel).Points is > 0 and var right) result[watcher.Id] = right * WatcherCorrect;
        if (Winner(ctx) is not { } winner)
        {
            // Level shares the prize, but a duel in which neither got anything right pays neither.
            if (Tally(ctx, duelists[0], QuestionsPerDuel).Points > 0)
                foreach (var duelist in duelists) result[duelist] = ctx.Scoring.DuelWin / 2;
            return result;
        }
        result[winner] = ctx.Scoring.DuelWin;
        foreach (var bet in ctx.For(Betting).Where(b => duelists[b.Value.Value.GetInt32()] == winner))
            result[bet.Key] = result.GetValueOrDefault(bet.Key) + ctx.Scoring.DuelBet;
        return result;
    }

    public HostQuestion HostView(QuestionContext ctx)
    {
        var duelists = Duelists(ctx);
        if (duelists.Count < 2) return new HostQuestion { Prompt = "Za dvoboj trebaju barem dva igrača." };

        var (kind, index) = Current(ctx);
        var played = kind switch { "Q" => index, "Show" => index + 1, Betting => 0, _ => QuestionsPerDuel };
        var view = new HostQuestion
        {
            Title = $"Dvoboj · {ctx.Name(duelists[0])} {Tally(ctx, duelists[0], played).Points} : {Tally(ctx, duelists[1], played).Points} {ctx.Name(duelists[1])}",
        };

        if (kind is "Q" or "Show")
        {
            var q = Questions(ctx)[index];
            var answers = ctx.For($"Q#{index}");
            view.Prompt = q.Prompt;
            view.Image = q.Image;
            view.Options = [.. q.Options!.Select((option, i) => kind == "Show"
                ? new OptionView(option, option == q.Answer ? "correct" : "wrong", [.. answers.Where(a => a.Value.Value.GetInt32() == i).Select(a => a.Key)])
                : new OptionView(option))];
            return view;
        }

        var bets = ctx.For(Betting).ToLookup(b => duelists[b.Value.Value.GetInt32()], b => b.Key);
        var winner = ctx.Revealed ? Winner(ctx) : null;
        view.Prompt = !ctx.Revealed ? "Tko pobjeđuje? Ostali se klade na mobitelu." : winner == null ? "Neriješeno!" : $"Pobjeda: {ctx.Name(winner)}!";
        view.Options = [.. duelists.Select(id => new OptionView(
            ctx.Name(id),
            ctx.Revealed && winner != null ? (id == winner ? "correct" : "wrong") : null,
            ctx.Revealed ? [.. bets[id]] : null,
            Color: ctx.Player(id)?.Color))];
        return view;
    }

    public PlayerReveal? PlayerView(QuestionContext ctx, Player player)
    {
        var winner = Winner(ctx);
        if (Duelists(ctx).Contains(player.Id))
            return winner == null ? new("Neriješeno") : winner == player.Id ? new("Pobjeda u dvoboju!", Tone: "good") : new("Poraz u dvoboju", Tone: "bad");
        return winner == null ? null : new($"Pobjeda: {ctx.Name(winner)}");
    }
}
