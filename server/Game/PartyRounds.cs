using System.Text.Json;
using Trivia.Content;

namespace Trivia.Game;

/// <summary>
/// Impostor: everybody sees the secret word on the phone except one player, who only knows its category.
/// They talk in the room, then vote. A caught impostor may still guess the word. Question: "prompt" = category, "answer" = the word.
/// </summary>
public class ImpostorRound : IRoundType
{
    const string Talk = "Talk", Vote = "Vote", Guess = "Guess";

    public string Id => "impostor";
    public string? OwnForm => "text";
    public int Par => 300;
    public int MinPlayers => 3;

    public IEnumerable<string> Validate(QuestionDef q)
    {
        if (string.IsNullOrWhiteSpace(q.Prompt)) yield return "nedostaje \"prompt\" (kategorija pojma)";
        if (string.IsNullOrWhiteSpace(q.Answer)) yield return "nedostaje \"answer\" (tajni pojam)";
    }

    /// <summary>Drawn among the connected players who have not been it yet in this game; once everybody has, the round starts over.</summary>
    static string Impostor(QuestionContext ctx) => ctx.Once("impostor", () =>
    {
        var been = ctx.RoundOnce("been", () => new HashSet<string>());
        var able = ctx.Players.Where(p => p.Connected).DefaultIfEmpty(ctx.Players[0]).ToList();
        if (able.All(p => been.Contains(p.Id))) been.Clear();
        var pool = able.Where(p => !been.Contains(p.Id)).ToList();
        var impostor = pool[ctx.Rng().Next(pool.Count)].Id;
        been.Add(impostor);
        return impostor;
    });

    static List<Player> Others(QuestionContext ctx, string playerId) => [.. ctx.Players.Where(p => p.Id != playerId)];

    /// <summary>Voter id → the player they accused.</summary>
    static Dictionary<string, string> Votes(QuestionContext ctx) =>
        ctx.For(Vote).ToDictionary(v => v.Key, v => Others(ctx, v.Key)[v.Value.Value.GetInt32()].Id);

    /// <summary>Caught only by a clear majority: a tie lets the impostor off.</summary>
    static bool Caught(QuestionContext ctx)
    {
        var tally = Votes(ctx).Values.GroupBy(id => id).OrderByDescending(g => g.Count()).ToList();
        return tally.Count > 0 && tally[0].Key == Impostor(ctx) && (tally.Count == 1 || tally[0].Count() > tally[1].Count());
    }

    static bool Guessed(QuestionContext ctx) =>
        ctx.For(Guess).TryGetValue(Impostor(ctx), out var guess) && TextMatch.Matches(guess.Value.GetString()!, ctx.Question);

    public IReadOnlyList<Step> Steps(QuestionContext ctx)
    {
        if (ctx.Players.Count < MinPlayers) return [];
        var steps = new List<Step> { new(Talk), new(Vote, ctx.Round.TimeLimitSeconds) };
        if (Caught(ctx)) steps.Add(new(Guess, ctx.Round.TimeLimitSeconds));
        return steps;
    }

    public InputSpec? Input(QuestionContext ctx, Player player)
    {
        var impostor = player.Id == Impostor(ctx);
        var others = Others(ctx, player.Id);
        return ctx.Step switch
        {
            Talk => new InputSpec("word")
            {
                Label = $"Kategorija: {ctx.Question.Prompt}",
                Text = impostor ? "Ti si varalica" : ctx.Question.Answer,
                Passive = true,
            },
            Vote => new InputSpec("vote") { Options = [.. others.Select(p => p.Name)], Colors = [.. others.Select(p => p.Color)], Label = "Tko je varalica?" },
            Guess when impostor => new InputSpec("text") { Label = "Uhvatili su te. Koji je bio tajni pojam?" },
            _ => null,
        };
    }

    public string? Reject(QuestionContext ctx, Player player, JsonElement value) => ctx.Step switch
    {
        Vote => value.AsIndex(ctx.Players.Count - 1) == null ? "Neispravan odgovor." : null,
        Guess => value.AsText() is { Length: <= 100 } ? null : "Upiši odgovor.",
        _ => "Sad se samo priča.",
    };

    public Dictionary<string, int> Score(QuestionContext ctx)
    {
        var impostor = Impostor(ctx);
        // Pointing at the impostor pays more when the group actually catches them.
        var caught = Caught(ctx);
        var result = Votes(ctx).Where(v => v.Value == impostor).ToDictionary(v => v.Key, _ => caught ? ctx.Scoring.Correct : ctx.Scoring.Vote);
        if (!caught) result[impostor] = ctx.Scoring.BluffFound;
        else if (Guessed(ctx)) result[impostor] = ctx.Scoring.BluffFooled;
        return result;
    }

    public HostQuestion HostView(QuestionContext ctx)
    {
        if (ctx.Players.Count < MinPlayers) return new HostQuestion { Prompt = "Za Varalicu trebaju barem tri igrača." };
        var name = ctx.Name(Impostor(ctx));
        var view = new HostQuestion { Title = $"Kategorija: {ctx.Question.Prompt}" };
        if (ctx.Step == Talk)
        {
            view.Prompt = "Tajni pojam je na mobitelima. Jedan od vas ga ne vidi.";
            view.Note = "Svatko redom kaže jednu riječ povezanu s pojmom. Varalica se mora uklopiti. Kad ste gotovi, stisnite „Dalje” i glasajte.";
            return view;
        }
        if (ctx.Step == Vote)
        {
            view.Prompt = "Tko je varalica?";
            view.Note = "Glasajte na mobitelu.";
            return view;
        }

        var votes = Votes(ctx).ToLookup(v => v.Value, v => v.Key);
        view.Options = [.. ctx.Players.Select(p => new OptionView(p.Name, p.Id == Impostor(ctx) ? "correct" : "wrong", [.. votes[p.Id]], Color: p.Color))];
        if (!ctx.Revealed)
        {
            view.Prompt = $"Varalica je {name}!";
            view.Note = "Zadnja šansa: ako pogodi tajni pojam, ipak dobiva bodove.";
            return view;
        }
        view.Prompt = Caught(ctx) ? $"Varalica je {name}, i uhvaćena je" : $"Varalica je {name}, i nije uhvaćena!";
        view.Answer = ctx.Question.Answer;
        if (Caught(ctx)) view.Note = Guessed(ctx) ? "Ali pojam je pogođen." : "Pojam nije pogođen.";
        return view;
    }

    public PlayerReveal? PlayerView(QuestionContext ctx, Player player)
    {
        var impostor = Impostor(ctx);
        if (player.Id == impostor)
            return !Caught(ctx) ? new("Nisu te uhvatili!", Tone: "good")
                : Guessed(ctx) ? new("Uhvatili su te, ali znaš pojam", Tone: "good")
                : new("Uhvatili su te", ctx.Question.Answer, "bad");
        var right = Votes(ctx).GetValueOrDefault(player.Id) == impostor;
        return new(right ? "Pogodak!" : "Krivo", $"Varalica: {ctx.Name(impostor)}", right ? "good" : "bad");
    }
}

/// <summary>
/// Explain the word (and mime, with "verb" set in the file): played in teams. One "question" is a lap in which every team
/// gets one turn: a teammate sees words on the phone, the others type what they think it is, and each hit scores for the team.
/// Every entry of the file is one word ("answer", with "accepted" spellings).
/// </summary>
public class ExplainRound : IRoundType
{
    const int MaxLaps = 5;

    public string Id => "explain";
    public string? OwnForm => "word";
    public int MinPlayers => 4;
    public int MaxQuestions(RoundDef round) => Math.Min(MaxLaps, round.Questions.Count);

    public IEnumerable<string> Validate(QuestionDef q)
    {
        if (string.IsNullOrWhiteSpace(q.Answer)) yield return "nedostaje \"answer\" (riječ)";
    }

    static List<List<Player>> Teams(QuestionContext ctx) => ctx.Once("teams", () =>
        ctx.Players.Where(p => p.Team != null).GroupBy(p => p.Team).OrderBy(g => g.Key).Select(g => g.ToList()).Where(t => t.Count >= 2).ToList());

    /// <summary>The turn being played or announced: ("Ready" | "Turn", team index).</summary>
    static (string Kind, int Team) Current(QuestionContext ctx) =>
        ctx.Step.Split('#') is [var kind, var index] ? (kind, int.Parse(index)) : (ctx.Step, -1);

    /// <summary>Teammates take turns explaining; whoever is not connected is passed over.</summary>
    static Player Explainer(QuestionContext ctx, int team) => ctx.Once($"explainer:{team}", () =>
    {
        var able = Teams(ctx)[team].Where(p => p.Connected).DefaultIfEmpty(Teams(ctx)[team][0]).ToList();
        return able[ctx.QuestionIndex % able.Count];
    });

    // One shuffled deck for the whole game, so a word comes back only after all the others.
    static List<QuestionDef> Deck(QuestionContext ctx) => ctx.RoundOnce("deck", () => ctx.Shuffle(ctx.Pool));
    static int[] Cursor(QuestionContext ctx) => ctx.RoundOnce("cursor", () => new int[1]);
    static QuestionDef Word(QuestionContext ctx) => Deck(ctx)[Cursor(ctx)[0] % Deck(ctx).Count];

    /// <summary>Words each team got in this lap, by team index.</summary>
    static List<string> Hits(QuestionContext ctx, int team)
    {
        var hits = ctx.Once("hits", () => new Dictionary<int, List<string>>());
        if (!hits.TryGetValue(team, out var list)) hits[team] = list = [];
        return list;
    }

    static string Verb(QuestionContext ctx) => ctx.Round.Text("verb") ?? "objašnjava";

    public IReadOnlyList<Step> Steps(QuestionContext ctx) =>
        [.. Teams(ctx).SelectMany((_, i) => new Step[] { new($"Ready#{i}"), new($"Turn#{i}", ctx.Round.TimeLimitSeconds, Multi: true) })];

    public InputSpec? Input(QuestionContext ctx, Player player)
    {
        if (Current(ctx) is not ("Turn", var team) || !Teams(ctx)[team].Contains(player)) return null;
        var explainer = Explainer(ctx, team);
        return player == explainer
            ? new InputSpec("word") { Label = "Tvoja riječ", Text = Word(ctx).Answer, Options = ["Preskoči"], Passive = true }
            : new InputSpec("text") { Label = $"Što {explainer.Name} {Verb(ctx)}?", Entries = [.. Hits(ctx, team)] };
    }

    /// <summary>The turn takes many answers, so hits and skips are recorded here rather than by the core.</summary>
    public string? Reject(QuestionContext ctx, Player player, JsonElement value)
    {
        if (Current(ctx) is not ("Turn", var team)) return "Neispravan odgovor.";
        if (player != Explainer(ctx, team))
        {
            if (value.AsText() is not { Length: <= 100 } text) return "Upiši odgovor.";
            if (!TextMatch.Matches(text, Word(ctx))) return "Nije to, probaj opet.";
            Hits(ctx, team).Add(Word(ctx).Answer!);
        }
        Cursor(ctx)[0]++; // a hit or the explainer's skip: next word
        return null;
    }

    public Dictionary<string, int> Score(QuestionContext ctx) =>
        Teams(ctx).SelectMany((members, i) => members.Select(p => (p.Id, Points: Hits(ctx, i).Count * ctx.Scoring.DrawPerGuess)))
            .Where(g => g.Points > 0)
            .ToDictionary(g => g.Id, g => g.Points);

    public HostQuestion HostView(QuestionContext ctx)
    {
        var teams = Teams(ctx);
        if (teams.Count == 0) return new HostQuestion { Prompt = "Za ovu igru trebaju timovi." };
        if (ctx.Revealed)
            return new HostQuestion
            {
                Prompt = "Kraj kruga",
                Answers = [.. teams.Select((members, i) => new AnswerView($"{members[0].TeamName}: {Hits(ctx, i).Count}", [.. members.Select(p => p.Id)], Hits(ctx, i).Count > 0 ? "good" : null))],
            };

        var (kind, team) = Current(ctx);
        var explainer = Explainer(ctx, team);
        var guessers = string.Join(", ", teams[team].Where(p => p != explainer).Select(p => p.Name));
        var view = new HostQuestion { Title = teams[team][0].TeamName, Prompt = $"{explainer.Name} {Verb(ctx)}, pogađa: {guessers}" };
        if (kind == "Ready") view.Note = $"Na redu je {teams[team][0].TeamName}. Riječi stižu na mobitel čim krenete: stisnite „Dalje”.";
        else view.Answers = [.. Hits(ctx, team).Select(word => new AnswerView(word, State: "good"))];
        return view;
    }

    public PlayerReveal? PlayerView(QuestionContext ctx, Player player)
    {
        var team = Teams(ctx).FindIndex(members => members.Contains(player));
        return team < 0 ? null : new($"{player.TeamName}: pogođeno {Hits(ctx, team).Count}", Tone: Hits(ctx, team).Count > 0 ? "good" : null);
    }

    public JsonElement? BotAnswer(QuestionContext ctx, Player bot, Random rng) => JsonSerializer.SerializeToElement(Word(ctx).Answer);
}
