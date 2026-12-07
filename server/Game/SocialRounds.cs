using System.Text.Json;
using Trivia.Content;

namespace Trivia.Game;

/// <summary>
/// "Would you rather": everybody picks one of the question's options; whoever is with the majority scores.
/// Question: "prompt" and two or more "options".
/// </summary>
public class MajorityRound : IRoundType
{
    const string Vote = "Vote";

    public string Id => "majority";
    public int Par => 200;
    public int MinPlayers => 2;

    public IEnumerable<string> Validate(QuestionDef q)
    {
        if (string.IsNullOrWhiteSpace(q.Prompt)) yield return "nedostaje \"prompt\"";
        if (q.Options is not { Count: >= 2 }) yield return "trebaju barem dvije opcije u \"options\"";
    }

    public IReadOnlyList<Step> Steps(QuestionContext ctx) => [new(Vote, ctx.Round.TimeLimitSeconds)];

    public InputSpec? Input(QuestionContext ctx, Player player) => new InputSpec("choice") { Options = ctx.Question.Options };

    public string? Reject(QuestionContext ctx, Player player, JsonElement value) =>
        value.AsIndex(ctx.Question.Options!.Count) == null ? "Neispravan odgovor." : null;

    static ILookup<int, string> Sides(QuestionContext ctx) => ctx.For(Vote).ToLookup(v => v.Value.Value.GetInt32(), v => v.Key);

    /// <summary>The option more players picked than any other; null when the top is shared, so a split pays nobody.</summary>
    static int? Winner(QuestionContext ctx)
    {
        var sides = Sides(ctx).OrderByDescending(s => s.Count()).ToList();
        return sides.Count > 0 && (sides.Count == 1 || sides[0].Count() > sides[1].Count()) ? sides[0].Key : null;
    }

    public Dictionary<string, int> Score(QuestionContext ctx) =>
        Winner(ctx) is { } winner ? Sides(ctx)[winner].ToDictionary(id => id, _ => ctx.Scoring.Herd) : [];

    public HostQuestion HostView(QuestionContext ctx)
    {
        var view = HostQuestion.For(ctx);
        var sides = Sides(ctx);
        var winner = Winner(ctx);
        view.Options = [.. ctx.Question.Options!.Select((option, i) => ctx.Revealed
            ? new OptionView(option, i == winner ? "correct" : "wrong", [.. sides[i]])
            : new OptionView(option))];
        if (ctx.Revealed && winner == null && ctx.For(Vote).Count > 0) view.Note = "Neriješeno: nema većine, nitko ne dobiva bodove.";
        return view;
    }

    public PlayerReveal? PlayerView(QuestionContext ctx, Player player) =>
        Score(ctx).ContainsKey(player.Id) ? new("S većinom si!", Tone: "good") : new("Ovaj put si u manjini");
}

/// <summary>
/// "Never have I ever": everybody secretly says whether they have done it, then guesses how many of the group have.
/// Question: "prompt" (the statement).
/// </summary>
public class NeverRound : IRoundType
{
    const string Confess = "Confess", Count = "Count";
    const int NearMiss = 200;

    public string Id => "never";
    public string? OwnForm => "prompt";
    public int Par => 200;
    public int MinPlayers => 3;

    public IEnumerable<string> Validate(QuestionDef q)
    {
        if (string.IsNullOrWhiteSpace(q.Prompt)) yield return "nedostaje \"prompt\" (tvrdnja)";
    }

    public IReadOnlyList<Step> Steps(QuestionContext ctx) =>
        [new(Confess, ctx.Round.TimeLimitSeconds), new(Count, ctx.Round.TimeLimitSeconds)];

    public InputSpec? Input(QuestionContext ctx, Player player) => ctx.Step switch
    {
        Confess => new InputSpec("choice") { Options = ["Jesam", "Nisam"], Label = "Samo iskreno. Ostali to još ne vide." },
        Count => new InputSpec("slider") { Min = 0, Max = ctx.Players.Count, StepSize = 1, Unit = "nas", Label = "Koliko nas je to napravilo?" },
        _ => null,
    };

    public string? Reject(QuestionContext ctx, Player player, JsonElement value) => ctx.Step switch
    {
        Confess => value.AsIndex(2) == null ? "Neispravan odgovor." : null,
        _ => value.AsInt() is { } n && n >= 0 && n <= ctx.Players.Count ? null : "Neispravan odgovor.",
    };

    static List<string> Did(QuestionContext ctx) => [.. ctx.For(Confess).Where(c => c.Value.Value.GetInt32() == 0).Select(c => c.Key)];

    public Dictionary<string, int> Score(QuestionContext ctx)
    {
        var did = Did(ctx).Count;
        return ctx.For(Count)
            .Select(g => (g.Key, Off: Math.Abs(g.Value.Value.GetInt32() - did)))
            .Where(g => g.Off <= 1)
            .ToDictionary(g => g.Key, g => g.Off == 0 ? ctx.Scoring.Correct : NearMiss);
    }

    public HostQuestion HostView(QuestionContext ctx)
    {
        var view = HostQuestion.For(ctx);
        if (ctx.Step == Confess) view.Note = "Jesi li? Odgovori iskreno na mobitelu.";
        else if (!ctx.Revealed) view.Note = "Koliko vas je to napravilo? Procijenite na mobitelu.";
        else
        {
            var did = Did(ctx);
            var didNot = ctx.For(Confess).Keys.Except(did).ToList();
            view.Answer = $"Jesam: {did.Count}";
            view.Options = [new OptionView("Jesam", "correct", did), new OptionView("Nisam", null, didNot)];
        }
        return view;
    }

    public PlayerReveal? PlayerView(QuestionContext ctx, Player player)
    {
        var did = Did(ctx).Count;
        return Score(ctx).TryGetValue(player.Id, out var points)
            ? new(points == ctx.Scoring.Correct ? "Točno u broj!" : "Blizu!", $"Napravilo nas je: {did}", "good")
            : new($"Napravilo nas je: {did}");
    }
}

/// <summary>
/// "On the same wavelength": one player sees a target on a scale between two poles and gives a clue;
/// the others set a slider where they think the target is. Question: "left" and "right" (the poles).
/// </summary>
public class ScaleRound : IRoundType
{
    const string Clue = "Clue", Guess = "Guess";
    static readonly (int Within, int Points)[] Bands = [(5, 1000), (12, 600), (25, 300)];
    /// <summary>A clue may not carry a number: on a scale it would be the answer, on a board the cards' labels.</summary>
    public const string NoDigits = "Trag ne smije sadržavati brojke.";

    public string Id => "scale";
    public int Par => 300;
    public bool Streaks => false;
    public int MinPlayers => 2;

    public IEnumerable<string> Validate(QuestionDef q)
    {
        if (q.Text("left") == null || q.Text("right") == null) yield return "nedostaju \"left\" i \"right\" (krajevi skale)";
    }

    static Player Giver(QuestionContext ctx) => ctx.Once("giver", () =>
    {
        var pool = ctx.Players.Where(p => p.Connected).DefaultIfEmpty(ctx.Players[0]).ToList();
        return pool[ctx.QuestionIndex % pool.Count];
    });

    static int Target(QuestionContext ctx) => ctx.Once("target", () => (object)(5 + ctx.Rng().Next(91))) is int target ? target : 50;
    static string Poles(QuestionContext ctx) => $"0 = {ctx.Question.Text("left")}, 100 = {ctx.Question.Text("right")}";
    static string? ClueText(QuestionContext ctx) => ctx.For(Clue).Values.FirstOrDefault()?.Value.GetString();

    public IReadOnlyList<Step> Steps(QuestionContext ctx) =>
        ctx.Players.Count < MinPlayers ? [] : [new(Clue, ctx.Round.TimeLimitSeconds), new(Guess, ctx.Round.TimeLimitSeconds)];

    public InputSpec? Input(QuestionContext ctx, Player player)
    {
        var giver = player == Giver(ctx);
        return ctx.Step switch
        {
            Clue when giver => new InputSpec("text") { Label = $"Meta je {Target(ctx)}. {Poles(ctx)}. Napiši trag koji vodi baš tamo." },
            Guess when !giver => new InputSpec("slider") { Min = 0, Max = 100, StepSize = 1, Label = $"Trag: „{ClueText(ctx) ?? "nema traga"}”. {Poles(ctx)}" },
            _ => null,
        };
    }

    public string? Reject(QuestionContext ctx, Player player, JsonElement value) => ctx.Step switch
    {
        Clue => value.AsText() is not { Length: <= 60 } clue ? "Upiši kratak trag." : clue.Any(char.IsDigit) ? NoDigits : null,
        _ => value.AsInt() is >= 0 and <= 100 ? null : "Neispravan odgovor.",
    };

    static int Points(QuestionContext ctx, int guess)
    {
        var off = Math.Abs(guess - Target(ctx));
        return Bands.Where(b => off <= b.Within).Select(b => b.Points).FirstOrDefault();
    }

    public Dictionary<string, int> Score(QuestionContext ctx)
    {
        var result = ctx.For(Guess).ToDictionary(g => g.Key, g => Points(ctx, g.Value.Value.GetInt32()));
        // The clue was as good as the guesses it led to.
        if (result.Count > 0) result[Giver(ctx).Id] = (int)Math.Round(result.Values.Average() / 50) * 50;
        return result.Where(r => r.Value > 0).ToDictionary(r => r.Key, r => r.Value);
    }

    public HostQuestion HostView(QuestionContext ctx)
    {
        if (ctx.Players.Count < MinPlayers) return new HostQuestion { Prompt = "Za ovu igru trebaju barem dva igrača." };
        var giver = Giver(ctx);
        var view = new HostQuestion { Title = $"Trag daje {giver.Name}", Prompt = $"{ctx.Question.Text("left")} ⟷ {ctx.Question.Text("right")}" };
        if (ctx.Step == Clue) view.Note = $"{giver.Name} vidi metu na skali od 0 do 100 i smišlja trag.";
        else if (!ctx.Revealed) view.Note = $"Trag: „{ClueText(ctx) ?? "nema traga"}”. Gdje je meta? Namjestite klizač.";
        else
        {
            view.Answer = $"Meta: {Target(ctx)}";
            view.Note = $"Trag: „{ClueText(ctx) ?? "nema traga"}”";
            view.Answers = [.. ctx.For(Guess)
                .OrderBy(g => Math.Abs(g.Value.Value.GetInt32() - Target(ctx)))
                .Select(g => new AnswerView(g.Value.Value.GetInt32().ToString(), [g.Key], Points(ctx, g.Value.Value.GetInt32()) > 0 ? "good" : null))];
        }
        return view;
    }

    public PlayerReveal? PlayerView(QuestionContext ctx, Player player) =>
        new($"Meta: {Target(ctx)}", Tone: Score(ctx).ContainsKey(player.Id) ? "good" : null);

    public JsonElement? BotAnswer(QuestionContext ctx, Player bot, Random rng) =>
        ctx.Step == Clue ? JsonSerializer.SerializeToElement("otprilike tu") : null;
}

/// <summary>
/// Associations in teams: twelve words are on the TV and each team secretly owns three of them. One teammate gives a
/// single-word clue, the others pick three words. Every entry of the file is one word ("answer").
/// </summary>
public class CodesRound : IRoundType
{
    const string Clue = "Clue";
    const int BoardSize = 12, PerTeam = 3, MaxBoards = 5, PerHit = 200;

    public string Id => "codes";
    public string? OwnForm => "word";
    public int Par => 300;
    public int MinPlayers => 4;
    public int MaxQuestions(RoundDef round) => Math.Clamp(round.Questions.Count / BoardSize, 1, MaxBoards);

    public IEnumerable<string> Validate(QuestionDef q)
    {
        if (string.IsNullOrWhiteSpace(q.Answer)) yield return "nedostaje \"answer\" (riječ)";
    }

    static List<List<Player>> Teams(QuestionContext ctx) => ctx.Once("teams", () =>
        ctx.Players.Where(p => p.Team != null).GroupBy(p => p.Team).OrderBy(g => g.Key).Select(g => g.ToList()).Where(t => t.Count >= 2).ToList());

    /// <summary>The twelve words on the TV; a different dozen for every board of the game.</summary>
    static List<string> Board(QuestionContext ctx) => ctx.Once("board", () =>
    {
        var deck = ctx.RoundOnce("deck", () => ctx.Shuffle(ctx.Pool.Select(q => q.Answer!).Distinct()));
        return Enumerable.Range(0, BoardSize).Select(i => deck[(ctx.QuestionIndex * BoardSize + i) % deck.Count]).ToList();
    });

    /// <summary>Indices on the board of the three words a team owns.</summary>
    static List<int> Targets(QuestionContext ctx, int team) =>
        ctx.Once("targets", () => ctx.Shuffle(Enumerable.Range(0, BoardSize), 1)).Skip(team * PerTeam).Take(PerTeam).ToList();

    static int TeamOf(QuestionContext ctx, Player player) => Teams(ctx).FindIndex(members => members.Contains(player));
    /// <summary>Teammates take turns giving the clue; whoever is not connected is passed over.</summary>
    static Player Giver(QuestionContext ctx, int team) => ctx.Once($"giver:{team}", () =>
    {
        var able = Teams(ctx)[team].Where(p => p.Connected).DefaultIfEmpty(Teams(ctx)[team][0]).ToList();
        return able[ctx.QuestionIndex % able.Count];
    });
    static string? ClueOf(QuestionContext ctx, int team) => ctx.For(Clue).TryGetValue(Giver(ctx, team).Id, out var clue) ? clue.Value.GetString() : null;

    /// <summary>Board indices this player has picked so far, in order.</summary>
    static List<int> Picks(QuestionContext ctx, string playerId) =>
        [.. Enumerable.Range(0, PerTeam).Select(k => ctx.For($"Pick#{k}").TryGetValue(playerId, out var pick) ? pick.Value.GetInt32() : -1).Where(i => i >= 0)];

    public IReadOnlyList<Step> Steps(QuestionContext ctx) =>
        Teams(ctx).Count == 0 ? []
        : [new(Clue, ctx.Round.TimeLimitSeconds), .. Enumerable.Range(0, PerTeam).Select(k => new Step($"Pick#{k}", Math.Max(10, ctx.Round.TimeLimitSeconds / 2)))];

    public InputSpec? Input(QuestionContext ctx, Player player)
    {
        var team = TeamOf(ctx, player);
        if (team < 0) return null;
        var giver = player == Giver(ctx, team);
        if (ctx.Step == Clue)
            return giver
                ? new InputSpec("text") { Label = $"Vaše riječi: {string.Join(", ", Targets(ctx, team).Select(i => Board(ctx)[i]))}. Napiši JEDNU riječ koja ih povezuje." }
                : null;
        if (giver || !ctx.Step.StartsWith("Pick#")) return null;
        return new InputSpec("vote")
        {
            Options = Board(ctx),
            Disabled = Picks(ctx, player.Id),
            Label = $"Trag: „{ClueOf(ctx, team) ?? "nema traga"}”. Odaberi {ctx.Step[^1] - '0' + 1}. riječ od {PerTeam}.",
        };
    }

    public string? Reject(QuestionContext ctx, Player player, JsonElement value)
    {
        if (ctx.Step != Clue)
            return value.AsIndex(BoardSize) is { } index && !Picks(ctx, player.Id).Contains(index) ? null : "Neispravan odgovor.";
        if (value.AsText() is not { Length: <= 30 } text || text.Contains(' ')) return "Trag je jedna riječ.";
        if (text.Any(char.IsDigit)) return ScaleRound.NoDigits;
        return Board(ctx).Any(word => TextMatch.Key(word) == TextMatch.Key(text)) ? "Trag ne smije biti riječ s ploče." : null;
    }

    /// <summary>How many of its three words the team found: a word counts once, however many teammates picked it.</summary>
    static int Hits(QuestionContext ctx, int team) =>
        Targets(ctx, team).Count(word => Teams(ctx)[team].Any(p => p != Giver(ctx, team) && Picks(ctx, p.Id).Contains(word)));

    public Dictionary<string, int> Score(QuestionContext ctx) =>
        Teams(ctx).SelectMany((members, team) => members.Select(p => (p.Id, Points: Hits(ctx, team) * PerHit)))
            .Where(g => g.Points > 0)
            .ToDictionary(g => g.Id, g => g.Points);

    public HostQuestion HostView(QuestionContext ctx)
    {
        var teams = Teams(ctx);
        if (teams.Count == 0) return new HostQuestion { Prompt = "Za ovu igru trebaju timovi." };
        var clues = string.Join(" · ", teams.Select((members, team) => $"{members[0].TeamName}: „{ClueOf(ctx, team) ?? "nema traga"}”"));
        var view = new HostQuestion
        {
            Prompt = ctx.Step == Clue
                ? "Po jedan iz svakog tima na mobitelu vidi tri riječi svog tima i piše jedan trag."
                : clues,
            Note = ctx.Revealed ? null : ctx.Step == Clue ? null : "Ostali iz tima biraju tri riječi na koje se trag odnosi.",
        };
        view.Options = [.. Board(ctx).Select((word, i) =>
        {
            if (!ctx.Revealed) return new OptionView(word, Label: $"{i + 1}");
            var owner = Enumerable.Range(0, teams.Count).FirstOrDefault(team => Targets(ctx, team).Contains(i), -1);
            var pickers = ctx.Players.Where(p => Picks(ctx, p.Id).Contains(i)).ToList();
            var found = owner >= 0 && pickers.Any(p => TeamOf(ctx, p) == owner);
            return new OptionView(word, found ? "correct" : owner >= 0 ? null : "wrong", [.. pickers.Select(p => p.Id)], owner >= 0 ? teams[owner][0].TeamName : null, Label: $"{i + 1}");
        })];
        return view;
    }

    public PlayerReveal? PlayerView(QuestionContext ctx, Player player)
    {
        var team = TeamOf(ctx, player);
        return team < 0 ? null : new($"{player.TeamName}: pogođeno {Hits(ctx, team)}", Tone: Hits(ctx, team) > 0 ? "good" : null);
    }

    public JsonElement? BotAnswer(QuestionContext ctx, Player bot, Random rng) =>
        ctx.Step == Clue ? JsonSerializer.SerializeToElement("trag") : null;
}
