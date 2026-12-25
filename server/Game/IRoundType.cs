using System.Text.Json;
using System.Text.Json.Serialization;
using Trivia.Content;

namespace Trivia.Game;

/// <summary>
/// One mini-game mechanic. The core runs every question as: the module's steps → Reveal → Scoreboard.
/// To add a game: implement this and add it to <see cref="RoundTypes.All"/>. Nothing in the core changes.
/// </summary>
public interface IRoundType
{
    /// <summary>Matches "roundType" in content files.</summary>
    string Id { get; }

    /// <summary>Content problems for one question (shown at startup).</summary>
    IEnumerable<string> Validate(QuestionDef question);

    /// <summary>Fewest players the game makes sense with.</summary>
    int MinPlayers => 1;

    /// <summary>How many questions of this game one evening can use (some games use several entries per question).</summary>
    int MaxQuestions(RoundDef round) => round.Questions.Count;

    /// <summary>
    /// The steps of the current question, in order. Asked again after every step, so later steps may depend
    /// on what players submitted (e.g. one voting step per written answer). <see cref="QuestionContext.Step"/> is "" on the first call.
    /// </summary>
    IReadOnlyList<Step> Steps(QuestionContext ctx);

    /// <summary>What this player's phone asks for in the current step; null = watch the TV.</summary>
    InputSpec? Input(QuestionContext ctx, Player player);

    /// <summary>Why a submitted value is not acceptable (shown on the phone), or null to accept it.</summary>
    string? Reject(QuestionContext ctx, Player player, JsonElement value);

    /// <summary>Points earned on this question, by player id. Must be repeatable: it runs again after host corrections.</summary>
    Dictionary<string, int> Score(QuestionContext ctx);

    /// <summary>What the TV shows. Must not give the answer away before the module wants it shown.</summary>
    HostQuestion HostView(QuestionContext ctx);

    /// <summary>What one phone shows at Reveal; null = a generic message based on points won.</summary>
    PlayerReveal? PlayerView(QuestionContext ctx, Player player) => null;

    /// <summary>A click on the host screen (payload comes from <see cref="AnswerView.Action"/>). Returns whether anything changed.</summary>
    bool HostAction(QuestionContext ctx, JsonElement action) => false;

    /// <summary>Indices of wrong options, if this question can use the 50:50 joker.</summary>
    IReadOnlyList<int>? WrongOptions(QuestionContext ctx) => null;

    /// <summary>
    /// Whether this game counts towards a player's streak. Games where everybody scores something (how close, how many)
    /// have no wrong answer, so they neither grow a streak nor break it. Where it counts, <see cref="IsCorrect"/> decides.
    /// </summary>
    bool Streaks => true;

    /// <summary>Whether the others may bet on a player here and the final wager applies: there must be a way to get it wrong.</summary>
    bool Bets => Streaks;

    /// <summary>Whether a player "got it right", for the final wager and the streak.</summary>
    bool IsCorrect(QuestionContext ctx, Player player, int gain) => gain > 0;

    /// <summary>Something a player wrote or drew on this question that the others liked, for the look back at the end; null = nothing.</summary>
    Highlight? Highlight(QuestionContext ctx) => null;

    /// <summary>A dev-mode bot's answer; null = a generic random one for the input type.</summary>
    JsonElement? BotAnswer(QuestionContext ctx, Player bot, Random rng) => null;

    /// <summary>
    /// Which form the host fills in to add a question of their own: "choice" (prompt, options, answer), "text" (prompt, answer,
    /// accepted), "number" (prompt, numeric answer, unit), "prompt" (prompt only) or "word" (answer only). Null = this game
    /// takes none (its questions need fields no form has).
    /// </summary>
    string? OwnForm => null;

    /// <summary>Whether an accepted answer stands: it is known to be right, or it was measured. Otherwise a player may take it back while the step runs.</summary>
    bool Final => false;

    /// <summary>What a typical good answer pays per player and question, for the team goal.</summary>
    int Par => 400;
}

public static class RoundTypes
{
    public static readonly IReadOnlyList<IRoundType> All =
    [
        new QuizRound("choice", requireOptions: true),
        new QuizRound("text-guess"),
        new EstimateRound(),
        new BluffRound(),
        new WhoOfUsRound(),
        new HerdRound(),
        new WhoseAnswerRound(),
        new TwoTruthsRound(),
        new DescribeRound(),
        new CaptionRound(),
        new EliminationRound(),
        new HigherLowerRound(),
        new DuelRound(),
        new ListRound(),
        new MapRound(),
        new DrawRound(),
        new OrderRound(),
        new ImpostorRound(),
        new ExplainRound(),
        new MajorityRound(),
        new NeverRound(),
        new ScaleRound(),
        new CodesRound(),
        new RankRound(),
        new GalleryRound(),
        new ClaimRound(),
        new WorstRound(),
        new LetterRound(),
        new PathRound(),
        new CluesRound(),
        new WordsRound(),
        new MemoryRound(),
        new PhotoRound(),
        new MiniRound(),
        new TelepathyRound(),
        new PartnerRound(),
        new MazeRound(),
        new BombRound(),
        new DictateRound(),
    ];
}

/// <summary>One entry in the look back at the end: what it answered, who made it, the text or the drawing, and how many it won over.</summary>
public record Highlight(string Title, string Player, string? Text, object? Strokes, int Votes, string? Image = null);

/// <summary>A game loaded from a content file, with its mechanic.</summary>
public record Round(RoundDef Def, IRoundType Type);

/// <summary>One step of a question. Seconds = 0 means the host moves on. Multi = players may submit repeatedly. Fixed = the clock is exact: no speed setting or card stretches or shortens it.</summary>
public record Step(string Key, int Seconds = 0, bool Multi = false, bool Fixed = false);

public record Submission(JsonElement Value, double RemainingFraction);

/// <summary>Describes a reusable phone input component: choice, vote, text, number, slider, truths, map, draw, order, word, maze, bomb, manual, sketch.</summary>
public record InputSpec(string Type)
{
    const JsonIgnoreCondition IfSet = JsonIgnoreCondition.WhenWritingNull;

    [JsonIgnore(Condition = IfSet)] public IReadOnlyList<string>? Options { get; init; }
    [JsonIgnore(Condition = IfSet)] public IReadOnlyList<string>? Colors { get; init; }
    /// <summary>Option indices that cannot be picked (50:50 joker).</summary>
    [JsonIgnore(Condition = IfSet)] public IReadOnlyList<int>? Disabled { get; init; }
    /// <summary>Short text above the input, e.g. a secret word only this player may see.</summary>
    [JsonIgnore(Condition = IfSet)] public string? Label { get; init; }
    /// <summary>Big text only this player may see ("word" input: a secret word, with Options as buttons under it).</summary>
    [JsonIgnore(Condition = IfSet)] public string? Text { get; init; }
    /// <summary>What this player has already entered, for inputs that take several answers.</summary>
    [JsonIgnore(Condition = IfSet)] public IReadOnlyList<string>? Entries { get; init; }
    /// <summary>A mini-game ("mini" input): which one, its target in seconds (timing), the delay in ms before the signal (reaction), and a seed so every phone makes the same targets. With Options, Seed is the player's own and says in which order they stand on the phone (answers still go by index).</summary>
    [JsonIgnore(Condition = IfSet)] public string? Kind { get; init; }
    [JsonIgnore(Condition = IfSet)] public double? Target { get; init; }
    [JsonIgnore(Condition = IfSet)] public int? Delay { get; init; }
    [JsonIgnore(Condition = IfSet)] public int? Seed { get; init; }
    /// <summary>A thumbnail url per option, where the options are pictures.</summary>
    [JsonIgnore(Condition = IfSet)] public IReadOnlyList<string>? Images { get; init; }
    [JsonIgnore(Condition = IfSet)] public double? Min { get; init; }
    [JsonIgnore(Condition = IfSet)] public double? Max { get; init; }
    [JsonIgnore(Condition = IfSet), JsonPropertyName("step")] public double? StepSize { get; init; }
    [JsonIgnore(Condition = IfSet)] public string? Unit { get; init; }
    /// <summary>Map frame: west, south, east, north.</summary>
    [JsonIgnore(Condition = IfSet)] public double[]? Bounds { get; init; }
    /// <summary>Path puzzle: cells per side, and the numbered cells in order (row * size + column).</summary>
    [JsonIgnore(Condition = IfSet)] public int? Size { get; init; }
    [JsonIgnore(Condition = IfSet)] public IReadOnlyList<int>? Cells { get; init; }
    /// <summary>Blind maze: where the dot is and where it has to go. Cells then holds, per cell, the ways out of it (see <see cref="MazeRound"/>).</summary>
    [JsonIgnore(Condition = IfSet)] public int? At { get; init; }
    [JsonIgnore(Condition = IfSet)] public int? Goal { get; init; }
    /// <summary>A picture only this player may see ("sketch" input), as strokes.</summary>
    [JsonIgnore(Condition = IfSet)] public object? Strokes { get; init; }
    /// <summary>The player takes part without ever "answering" (the drawer), so nobody waits for them.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool Passive { get; init; }
}

/// <summary>Generic TV payload. The frontend renders whichever parts are set, so most games need no frontend code.</summary>
public class HostQuestion
{
    public string? Title { get; set; }
    public string? Prompt { get; set; }
    public string? Image { get; set; }
    /// <summary>Image effect while guessing, e.g. "blur".</summary>
    public string? Effect { get; set; }
    /// <summary>Rectangle hiding part of the image: x, y, w, h in percent.</summary>
    public JsonElement? Cover { get; set; }
    public List<OptionView>? Options { get; set; }
    public string? Answer { get; set; }
    public List<AnswerView>? Answers { get; set; }
    public string? Note { get; set; }
    public string? FunFact { get; set; }
    public object? Map { get; set; }
    public object? Strokes { get; set; }
    /// <summary>Coloured pads that light up in a sequence (see <see cref="MemoryRound"/>).</summary>
    public FlashView? Flash { get; set; }
    /// <summary>A path puzzle (see <see cref="PathRound"/>).</summary>
    public PathGrid? Grid { get; set; }
    /// <summary>A mini-game: everybody's lane (see <see cref="MiniRound"/>).</summary>
    public RaceView? Race { get; set; }
    /// <summary>Several drawings side by side (the "best drawing" game).</summary>
    public List<GalleryItem>? Gallery { get; set; }

    /// <summary>Prompt and image of the current question; cover and effect until Reveal, fun fact after.</summary>
    public static HostQuestion For(QuestionContext ctx) => new()
    {
        Prompt = ctx.Question.Prompt,
        Image = ctx.Question.Image,
        Effect = ctx.Revealed ? null : ctx.Question.Text("effect") ?? ctx.Round.Text("effect"),
        Cover = ctx.Revealed ? null : ctx.Question.Raw("cover"),
        FunFact = ctx.Revealed ? ctx.Question.FunFact : null,
    };
}

/// <summary>A big answer card. State: "correct" | "wrong" | null. Players: ids shown on the card. Label: the badge, instead of the letter A, B, C…</summary>
public record OptionView(string Text, string? State = null, List<string>? Players = null, string? Note = null, string? Color = null, string? Label = null);

/// <summary>A typed answer. State: "good" | "bad" | null. Action: if set, the host can click it (see HostAction).</summary>
public record AnswerView(string Text, List<string>? Players = null, string? State = null, string? Note = null, object? Action = null);

/// <summary>Phone message at Reveal. Tone: "good" | "bad" | null.</summary>
public record PlayerReveal(string Title, string? Text = null, string? Tone = null);

/// <summary>Everything a module may look at or remember while one question is played.</summary>
public class QuestionContext
{
    static readonly Dictionary<string, Submission> None = [];

    /// <summary>The game as played tonight (only the questions picked for this evening).</summary>
    public required RoundDef Round { get; init; }
    /// <summary>Every question in the game's file, for games that use several entries per question.</summary>
    public required IReadOnlyList<QuestionDef> Pool { get; init; }
    public required QuestionDef Question { get; init; }
    public required int QuestionIndex { get; init; }
    public required int QuestionCount { get; init; }
    public required IReadOnlyList<Player> Players { get; init; }
    public required ScoringConfig Scoring { get; init; }
    /// <summary>Fixed for the question, so shuffles stay the same between calls.</summary>
    public required int Seed { get; init; }
    /// <summary>Module memory that lives for the whole round (e.g. who is eliminated).</summary>
    public required Dictionary<string, object> RoundState { get; init; }
    /// <summary>Module memory for this question.</summary>
    public Dictionary<string, object> State { get; } = [];
    /// <summary>Accepted answers: step key → player id → submission.</summary>
    public Dictionary<string, Dictionary<string, Submission>> Submissions { get; } = [];
    /// <summary>Key of the current step; "" before the first one, "Reveal" at Reveal.</summary>
    public string Step { get; set; } = "";
    public bool Revealed { get; set; }

    public bool LastQuestion => QuestionIndex + 1 == QuestionCount;
    public IReadOnlyDictionary<string, Submission> For(string step) => Submissions.GetValueOrDefault(step, None);
    public Player? Player(string id) => Players.FirstOrDefault(p => p.Id == id);
    public string Name(string id) => Player(id)?.Name ?? "?";
    public Random Rng(int salt = 0) => new(Seed + salt);
    /// <summary>Which order of the answers this player's phone shows. Neighbouring numbers are different orders (see useOrder on the phone), so players do not share one.</summary>
    public int SeedFor(Player player) => (Seed & 0xffff) + Players.TakeWhile(p => p != player).Count();
    public List<T> Shuffle<T>(IEnumerable<T> items, int salt = 0)
    {
        var rng = Rng(salt);
        return [.. items.OrderBy(_ => rng.Next())];
    }

    /// <summary>Per-question value created on first use.</summary>
    public T Once<T>(string key, Func<T> create) where T : notnull => Remember(State, key, create);
    /// <summary>Per-round value created on first use.</summary>
    public T RoundOnce<T>(string key, Func<T> create) where T : notnull => Remember(RoundState, key, create);

    static T Remember<T>(Dictionary<string, object> bag, string key, Func<T> create) where T : notnull
    {
        if (!bag.TryGetValue(key, out var value)) bag[key] = value = create();
        return (T)value;
    }
}

public static class JsonValues
{
    public static string? AsText(this JsonElement value) =>
        value.ValueKind == JsonValueKind.String && value.GetString()!.Trim() is { Length: > 0 } text ? text : null;

    public static int? AsInt(this JsonElement value) =>
        value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number) ? number : null;

    /// <summary>A valid index into a list of the given size, or null.</summary>
    public static int? AsIndex(this JsonElement value, int count) => value.AsInt() is { } i && i >= 0 && i < count ? i : null;

    public static JsonElement? Prop(this JsonElement value, string name) =>
        value.ValueKind == JsonValueKind.Object && value.TryGetProperty(name, out var prop) ? prop : null;
}
