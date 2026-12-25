using System.Text.Json;
using Trivia.Content;

namespace Trivia.Game;

/// <summary>What every game in teams needs: who plays with whom, and whose turn it is to be the one with the special role.</summary>
static class Teams
{
    public const string Missing = "Za ovu igru trebaju timovi.";

    public static List<List<Player>> Of(QuestionContext ctx) => ctx.Once("teams", () =>
        ctx.Players.Where(p => p.Team != null).GroupBy(p => p.Team).OrderBy(g => g.Key).Select(g => g.ToList()).Where(t => t.Count >= 2).ToList());

    /// <summary>The player's team as an index into <see cref="Of"/>, or -1.</summary>
    public static int Index(QuestionContext ctx, Player player) => Of(ctx).FindIndex(members => members.Contains(player));

    /// <summary>Teammates take turns from question to question; whoever is not connected is passed over.</summary>
    public static Player Turn(QuestionContext ctx, int team) => ctx.Once($"turn:{team}", () =>
    {
        var able = Of(ctx)[team].Where(p => p.Connected).DefaultIfEmpty(Of(ctx)[team][0]).ToList();
        return able[ctx.QuestionIndex % able.Count];
    });

    /// <summary>Everybody in a team gets what the team earned.</summary>
    public static Dictionary<string, int> Points(QuestionContext ctx, Func<int, int> earned) =>
        Of(ctx).SelectMany((members, team) => members.Select(p => (p.Id, Points: earned(team))))
            .Where(g => g.Points > 0)
            .ToDictionary(g => g.Id, g => g.Points);

    /// <summary>"Tim A: Ana, Ivo"</summary>
    public static string Title(QuestionContext ctx, int team) => $"{Of(ctx)[team][0].TeamName}: {Names(Of(ctx)[team])}";
    public static string Names(IEnumerable<Player> players) => string.Join(", ", players.Select(p => p.Name));

    /// <summary>Time to read one's role before the clock starts.</summary>
    public static readonly Step Ready = new("Ready", 9, Fixed: true);
    public static InputSpec Role(string text) => new("mini") { Label = text, Passive = true };
}

/// <summary>
/// Telepathy: teammates write a word for the same prompt without talking, hoping it is the same one. Whoever missed sees
/// both words and tries again to meet halfway, up to three times. Question: "prompt".
/// </summary>
public class TelepathyRound : IRoundType
{
    static readonly int[] Pays = [600, 400, 200]; // by the try in which the words met

    public string Id => "telepathy";
    public string? OwnForm => "prompt";
    public int MinPlayers => 4;

    public IEnumerable<string> Validate(QuestionDef q)
    {
        if (string.IsNullOrWhiteSpace(q.Prompt)) yield return "nedostaje \"prompt\"";
    }

    static string Key(int attempt) => $"Word#{attempt}";
    static int Attempt(QuestionContext ctx) => ctx.Step.Split('#') is ["Word", var n] ? int.Parse(n) : ctx.Step == "" ? -1 : Pays.Length;

    static List<string> Words(QuestionContext ctx, int team, int attempt) =>
        [.. Teams.Of(ctx)[team].Where(p => ctx.For(Key(attempt)).ContainsKey(p.Id)).Select(p => ctx.For(Key(attempt))[p.Id].Value.AsText()!)];

    static bool Same(string a, string b) => TextMatch.Matches(a, [b]) || TextMatch.Matches(b, [a]);

    /// <summary>The try in which two teammates wrote the same word, or -1. The running one does not count before it ends.</summary>
    static int Met(QuestionContext ctx, int team, int upTo) =>
        Enumerable.Range(0, Math.Clamp(upTo, 0, Pays.Length)).FirstOrDefault(k =>
        {
            var words = Words(ctx, team, k);
            return words.Where((word, i) => words.Skip(i + 1).Any(other => Same(word, other))).Any();
        }, -1);

    public IReadOnlyList<Step> Steps(QuestionContext ctx)
    {
        if (Teams.Of(ctx).Count == 0) return [];
        var steps = new List<Step> { new(Key(0), ctx.Round.TimeLimitSeconds) };
        // One more try while somebody has not met; asked at the end of a step, so the step just played counts.
        for (var k = 1; k < Pays.Length && Attempt(ctx) >= k - 1 && Teams.Of(ctx).Where((_, team) => Met(ctx, team, k) < 0).Any(); k++)
            steps.Add(new(Key(k), ctx.Round.TimeLimitSeconds));
        return steps;
    }

    public InputSpec? Input(QuestionContext ctx, Player player)
    {
        var (team, attempt) = (Teams.Index(ctx, player), Attempt(ctx));
        if (team < 0 || attempt < 0 || attempt >= Pays.Length || Met(ctx, team, attempt) >= 0) return null;
        return new InputSpec("text")
        {
            Label = attempt == 0 ? "Napišite istu riječ, bez dogovora!"
                : Words(ctx, team, attempt - 1) is { Count: > 0 } last ? $"Bilo je: {string.Join(" / ", last)}. Nađite se na pola puta!"
                : "Nađite se na istoj riječi!",
        };
    }

    public string? Reject(QuestionContext ctx, Player player, JsonElement value)
    {
        if (value.AsText() is not { Length: <= 40 } text || TextMatch.Key(text) == "") return "Upiši jednu riječ.";
        // Without this both would simply write what the other one had before.
        var said = Enumerable.Range(0, Math.Max(0, Attempt(ctx))).SelectMany(k => Words(ctx, Teams.Index(ctx, player), k));
        return said.Any(word => TextMatch.Key(word) == TextMatch.Key(text)) ? "Ta je riječ već bila." : null;
    }

    public Dictionary<string, int> Score(QuestionContext ctx) =>
        Teams.Points(ctx, team => Met(ctx, team, Pays.Length) is >= 0 and var k ? Pays[k] : 0);

    public HostQuestion HostView(QuestionContext ctx)
    {
        if (Teams.Of(ctx).Count == 0) return new HostQuestion { Prompt = Teams.Missing };
        var view = HostQuestion.For(ctx);
        var attempt = Attempt(ctx);
        if (attempt <= 0) view.Note = "Bez razgovora! Svaki tim pokušava napisati istu riječ.";
        else view.Answers = [.. Teams.Of(ctx).Select((members, team) =>
        {
            var met = Met(ctx, team, attempt);
            // The words of the try that decided, or of the last one played.
            var shown = met >= 0 ? met : Enumerable.Range(0, attempt).LastOrDefault(k => ctx.Submissions.ContainsKey(Key(k)));
            var words = Words(ctx, team, shown);
            return new AnswerView($"{members[0].TeamName}: {(words.Count == 0 ? "–" : string.Join(" / ", words))}",
                State: met >= 0 ? "good" : ctx.Revealed ? "bad" : null, Note: met >= 0 ? $"{met + 1}. pokušaj" : null);
        })];
        if (attempt > 0 && !ctx.Revealed) view.Note = "Tko se nije našao, pokušava opet. Riječ ne smije biti već rečena.";
        return view;
    }

    public PlayerReveal? PlayerView(QuestionContext ctx, Player player) =>
        Teams.Index(ctx, player) is var team && team < 0 ? null
        : Met(ctx, team, Pays.Length) >= 0 ? new("Ista riječ!", Tone: "good")
        : new("Mimoišli ste se", Tone: "bad");

    public JsonElement? BotAnswer(QuestionContext ctx, Player bot, Random rng) => JsonSerializer.SerializeToElement($"Bot kaže {rng.Next(6)}");
}

/// <summary>
/// "Do you know your partner": one teammate answers about themselves, the others guess that answer. Roles change from
/// question to question. Question: "prompt" and "options"; there is no right one.
/// </summary>
public class PartnerRound : IRoundType
{
    const string Answer = "Answer";
    const int Pays = 400;

    public string Id => "partner";
    public int MinPlayers => 4;

    public IEnumerable<string> Validate(QuestionDef q)
    {
        if (string.IsNullOrWhiteSpace(q.Prompt)) yield return "nedostaje \"prompt\"";
        if (q.Options is not { Count: >= 2 and <= 6 }) yield return "\"options\" mora imati 2 do 6 odgovora";
    }

    static int? Picked(QuestionContext ctx, Player player) => ctx.For(Answer).TryGetValue(player.Id, out var pick) ? pick.Value.GetInt32() : null;

    /// <summary>Teammates who guessed what their partner answered about themselves.</summary>
    static List<Player> Right(QuestionContext ctx, int team)
    {
        var about = Teams.Turn(ctx, team);
        return Picked(ctx, about) is { } truth ? [.. Teams.Of(ctx)[team].Where(p => p != about && Picked(ctx, p) == truth)] : [];
    }

    public IReadOnlyList<Step> Steps(QuestionContext ctx) => Teams.Of(ctx).Count == 0 ? [] : [new(Answer, ctx.Round.TimeLimitSeconds)];

    public InputSpec? Input(QuestionContext ctx, Player player)
    {
        if (ctx.Step != Answer || Teams.Index(ctx, player) is var team && team < 0) return null;
        var about = Teams.Turn(ctx, team);
        return new InputSpec("choice")
        {
            Options = ctx.Question.Options,
            Seed = ctx.SeedFor(player),
            Label = player == about ? "Odgovori iskreno, o sebi" : $"Kako će odgovoriti {about.Name}?",
        };
    }

    public string? Reject(QuestionContext ctx, Player player, JsonElement value) =>
        value.AsIndex(ctx.Question.Options!.Count) == null ? "Neispravan odgovor." : null;

    public Dictionary<string, int> Score(QuestionContext ctx) =>
        Teams.Points(ctx, team => Pays * Right(ctx, team).Count / (Teams.Of(ctx)[team].Count - 1));

    public HostQuestion HostView(QuestionContext ctx)
    {
        var teams = Teams.Of(ctx);
        if (teams.Count == 0) return new HostQuestion { Prompt = Teams.Missing };
        var view = HostQuestion.For(ctx);
        view.Options = [.. ctx.Question.Options!.Select((text, i) =>
            new OptionView(text, Players: ctx.Revealed ? [.. ctx.Players.Where(p => Picked(ctx, p) == i).Select(p => p.Id)] : null))];
        if (ctx.Revealed)
            view.Answers = [.. teams.Select((members, team) => new AnswerView(Teams.Title(ctx, team), State: Right(ctx, team).Count > 0 ? "good" : "bad"))];
        else view.Note = $"O sebi odgovaraju: {Teams.Names(teams.Select((_, team) => Teams.Turn(ctx, team)))}. Partneri pogađaju njihov odgovor.";
        return view;
    }

    public PlayerReveal? PlayerView(QuestionContext ctx, Player player)
    {
        if (Teams.Index(ctx, player) is var team && team < 0) return null;
        var about = Teams.Turn(ctx, team);
        var truth = Picked(ctx, about) is { } i ? $"{about.Name}: {ctx.Question.Options![i]}" : null;
        return Right(ctx, team).Count > 0 ? new("Dobro se znate!", truth, "good") : new("Još se upoznajete", truth, "bad");
    }
}

/// <summary>
/// Blind maze: one teammate steers a dot without seeing the walls, the others see them and give directions. All teams go at
/// once; every team has the same maze, mirrored, so the shouting of another team does not help. Question: "size" (cells per side).
/// </summary>
public class MazeRound : IRoundType
{
    const string Play = "Play";
    static readonly int[] Pays = [600, 500, 400, 300]; // by the order of arrival
    const int PaysOnTheWay = 200;

    public string Id => "maze";
    public int MinPlayers => 4;
    public bool Streaks => false;

    public IEnumerable<string> Validate(QuestionDef q)
    {
        if (q.Number("size") is not (>= 4 and <= 9)) yield return "\"size\" mora biti 4 do 9";
    }

    /// <summary>One team's maze. Open: per cell, a bit for every direction one can go (1 up, 2 right, 4 down, 8 left).</summary>
    public sealed class Maze(int size, int[] open, int start, int goal)
    {
        public int Size => size;
        public int[] Open => open;
        public int Goal => goal;
        public int At { get; private set; } = start;
        readonly int[] toGoal = Distances(size, open, goal);
        readonly int from = start;

        public bool Move(int direction)
        {
            if ((open[At] & 1 << direction) == 0) return false;
            At += Step(size, direction);
            return true;
        }

        /// <summary>How much of the way is behind, 0 to 100.</summary>
        public int Percent => Math.Max(0, 100 - 100 * toGoal[At] / toGoal[from]);
        /// <summary>The direction that leads to the exit.</summary>
        public int Hint => Enumerable.Range(0, 4).First(d => At == goal || (open[At] & 1 << d) != 0 && toGoal[At + Step(size, d)] < toGoal[At]);

        static int Step(int size, int direction) => direction switch { 0 => -size, 1 => 1, 2 => size, _ => -1 };

        static int[] Distances(int size, int[] open, int goal)
        {
            var far = new int[size * size];
            Array.Fill(far, -1);
            far[goal] = 0;
            var queue = new Queue<int>([goal]);
            while (queue.TryDequeue(out var cell))
                for (var d = 0; d < 4; d++)
                    if ((open[cell] & 1 << d) != 0 && far[cell + Step(size, d)] < 0)
                    {
                        far[cell + Step(size, d)] = far[cell] + 1;
                        queue.Enqueue(cell + Step(size, d));
                    }
            return far;
        }

        /// <summary>A maze with exactly one way between any two cells, from the bottom left to the top right, then mirrored.</summary>
        public static Maze Build(int size, Random rng, bool flipX, bool flipY)
        {
            var open = new int[size * size];
            var way = new Stack<int>([size * (size - 1)]);
            var seen = new HashSet<int>(way);
            while (way.TryPeek(out var cell))
            {
                var next = Enumerable.Range(0, 4).Where(d => Inside(cell, d) && !seen.Contains(cell + Step(size, d))).ToList();
                if (next.Count == 0) { way.Pop(); continue; }
                var direction = next[rng.Next(next.Count)];
                var to = cell + Step(size, direction);
                open[cell] |= 1 << direction;
                open[to] |= 1 << (direction + 2) % 4;
                seen.Add(to);
                way.Push(to);
            }

            var mirrored = new int[size * size];
            for (var cell = 0; cell < open.Length; cell++) mirrored[Mirror(cell)] = Turn(Turn(open[cell], flipX, 2, 8), flipY, 1, 4);
            return new Maze(size, mirrored, Mirror(size * (size - 1)), Mirror(size - 1));

            bool Inside(int cell, int d) => d switch { 0 => cell >= size, 1 => cell % size < size - 1, 2 => cell < size * (size - 1), _ => cell % size > 0 };
            int Mirror(int cell) => (flipY ? size - 1 - cell / size : cell / size) * size + (flipX ? size - 1 - cell % size : cell % size);
            static int Turn(int bits, bool flip, int a, int b) => !flip ? bits : bits & ~(a | b) | ((bits & a) != 0 ? b : 0) | ((bits & b) != 0 ? a : 0);
        }
    }

    static Maze Of(QuestionContext ctx, int team) =>
        ctx.Once($"maze:{team}", () => Maze.Build((int)ctx.Question.Number("size")!.Value, ctx.Rng(), (team & 1) != 0, (team & 2) != 0));

    /// <summary>Teams that are out, in the order they got there.</summary>
    static List<int> Arrived(QuestionContext ctx) => ctx.Once("arrived", () => new List<int>());

    public IReadOnlyList<Step> Steps(QuestionContext ctx) =>
        Teams.Of(ctx).Count == 0 ? [] : [Teams.Ready, new(Play, ctx.Round.TimeLimitSeconds, Multi: true)];

    public InputSpec? Input(QuestionContext ctx, Player player)
    {
        if (Teams.Index(ctx, player) is var team && team < 0) return null;
        var driver = Teams.Turn(ctx, team);
        if (ctx.Step == Teams.Ready.Key)
            return Teams.Role(player == driver ? "Voziš naslijepo: zidove vidi samo tvoj tim. Slušaj upute!" : $"Vidiš zidove, a vozi {driver.Name}. Govori kamo!");
        if (ctx.Step != Play || Arrived(ctx).Contains(team)) return null;
        var maze = Of(ctx, team);
        return new InputSpec("maze")
        {
            Size = maze.Size,
            At = maze.At,
            Goal = maze.Goal,
            Cells = player == driver ? null : maze.Open, // the driver's phone never hears about the walls
            Passive = player != driver,
            Label = player == driver ? "Vozi do zvijezde" : $"Navodi: vozi {driver.Name}",
        };
    }

    /// <summary>The step takes many moves, so they are made here rather than recorded by the core.</summary>
    public string? Reject(QuestionContext ctx, Player player, JsonElement value)
    {
        var team = Teams.Index(ctx, player);
        if (value.AsIndex(4) is not { } direction || player != Teams.Turn(ctx, team)) return "Neispravan odgovor.";
        var maze = Of(ctx, team);
        if (!maze.Move(direction)) return "Zid!";
        if (maze.At == maze.Goal) Arrived(ctx).Add(team);
        return null;
    }

    public Dictionary<string, int> Score(QuestionContext ctx) => Teams.Points(ctx, team =>
        Arrived(ctx).IndexOf(team) is >= 0 and var place ? Pays[Math.Min(place, Pays.Length - 1)] : PaysOnTheWay * Of(ctx, team).Percent / 100);

    public HostQuestion HostView(QuestionContext ctx)
    {
        var teams = Teams.Of(ctx);
        if (teams.Count == 0) return new HostQuestion { Prompt = Teams.Missing };
        var view = new HostQuestion { Prompt = "Jedan vozi naslijepo, partner vidi zidove" };
        if (ctx.Step == Teams.Ready.Key) return view;
        if (!ctx.Revealed) view.Note = "Navodite glasom: gore, dolje, lijevo, desno!";
        // Places by arrival, then by how far the others got; level teams share one.
        int Rank(int team) => Arrived(ctx).IndexOf(team) is >= 0 and var place ? 1000 - place : Of(ctx, team).Percent;
        view.Race = new("maze", false, false, [.. teams.Select((_, team) =>
        {
            var driver = Teams.Turn(ctx, team);
            return new RaceLane(driver.Id, Teams.Title(ctx, team), driver.Color, Of(ctx, team).Percent, Arrived(ctx).Contains(team),
                ctx.Revealed && Of(ctx, team).Percent > 0 ? 1 + teams.Where((_, other) => Rank(other) > Rank(team)).Count() : null);
        })], 100);
        return view;
    }

    public PlayerReveal? PlayerView(QuestionContext ctx, Player player) =>
        Teams.Index(ctx, player) is var team && team < 0 ? null
        : Arrived(ctx).Contains(team) ? new("Vani ste!", Tone: "good")
        : new("Ostali ste u labirintu", $"Prošli ste {Of(ctx, team).Percent} % puta", "bad");

    public JsonElement? BotAnswer(QuestionContext ctx, Player bot, Random rng) => JsonSerializer.SerializeToElement(Of(ctx, Teams.Index(ctx, bot)).Hint);
}

/// <summary>
/// The bomb: one teammate has it on the phone, the others have the manual, and they may only talk. Every part has one right
/// touch; a wrong one is a strike and brings a new part, the third strike blows it up. Question: "parts" (how many to solve).
/// </summary>
public class BombRound : IRoundType
{
    const string Play = "Play";
    const int MaxStrikes = 3, PerPart = 100, Defused = 300;

    public string Id => "bomb";
    public int MinPlayers => 4;
    public bool Streaks => false;

    public IEnumerable<string> Validate(QuestionDef q)
    {
        if (q.Number("parts") is not (>= 2 and <= 8)) yield return "\"parts\" mora biti 2 do 8";
    }

    /// <summary>What the bomb shows (Text, Options with Colors) and what the manual says about it. Right is the option to touch.</summary>
    public sealed record Part(string Kind, string? Text, List<string> Options, List<string>? Colors, List<string> Manual, int Right);

    /// <summary>A colour as "crvena žica", "nema crvene žice" and "više crvenih nego…".</summary>
    static readonly (string One, string None, string Many, string Hex)[] Colors =
    [
        ("crvena", "crvene", "crvenih", "#ff5d73"), ("plava", "plave", "plavih", "#4aa3ff"), ("žuta", "žute", "žutih", "#ffc233"),
        ("zelena", "zelene", "zelenih", "#3ddc84"), ("bijela", "bijele", "bijelih", "#ffffff"),
    ];
    static readonly string[] Symbols = ["Ω", "Ψ", "Ж", "Щ", "§", "¶", "¿", "@", "&", "Ю", "Φ", "Σ", "#", "Δ", "Ξ", "€"];

    public static Part Build(string kind, Random rng) => kind switch { "wires" => Wires(rng), "symbols" => Keys(rng), _ => Number(rng) };

    static List<T> Pick<T>(IEnumerable<T> items, int count, Random rng) => [.. items.OrderBy(_ => rng.Next()).Take(count)];

    static Part Wires(Random rng)
    {
        var wires = Enumerable.Range(0, 4 + rng.Next(2)).Select(_ => rng.Next(Colors.Length)).ToList();
        var c = Pick(Enumerable.Range(0, Colors.Length), 5, rng);
        // Three rules with a condition and one without; the first that fits says what to cut.
        var rules = Pick(new (string Text, bool Fits)[]
        {
            ($"Ako nema {Colors[c[0]].None} žice", !wires.Contains(c[0])),
            ($"Ako je prva žica {Colors[c[1]].One}", wires[0] == c[1]),
            ($"Ako je zadnja žica {Colors[c[2]].One}", wires[^1] == c[2]),
            ($"Ako ima više {Colors[c[3]].Many} nego {Colors[c[4]].Many} žica", wires.Count(w => w == c[3]) > wires.Count(w => w == c[4])),
        }, 3, rng);
        var cuts = Pick(Enumerable.Range(0, 4), 4, rng);
        var first = rules.FindIndex(r => r.Fits);
        return new("wires", null, [.. wires.Select(w => Colors[w].One)], [.. wires.Select(w => Colors[w].Hex)],
            [.. rules.Select((r, i) => $"{r.Text}, reži {cuts[i] + 1}. žicu."), $"Inače reži {cuts[3] + 1}. žicu."], cuts[first < 0 ? 3 : first]);
    }

    static Part Keys(Random rng)
    {
        var list = Pick(Symbols, 7, rng);
        var keys = Pick(list, 4, rng);
        return new("symbols", null, keys, null, list, keys.IndexOf(list.First(keys.Contains)));
    }

    static Part Number(Random rng)
    {
        int high, low;
        do (high, low) = (rng.Next(2, 10), rng.Next(1, 9)); while (high <= low || high == 2 * low); // four different results
        var ways = Pick(new (string Text, int Result)[]
        {
            ("zbroj znamenki", high + low), ("razlika znamenki", high - low), ("veća znamenka", high), ("manja znamenka", low),
        }, 4, rng);
        var lamps = Pick(Colors, 4, rng);
        var lit = rng.Next(4);
        var options = Pick(ways.Select(w => w.Result), 4, rng);
        return new("number", rng.Next(2) == 0 ? $"{high}{low}" : $"{low}{high}", [.. options.Select(o => $"{o}")], [lamps[lit].Hex],
            [.. lamps.Select((lamp, i) => $"Lampica {lamp.One}: {ways[i].Text}")], options.IndexOf(ways[lit].Result));
    }

    sealed class Bomb { public int Solved, Strikes; }
    static Bomb Of(QuestionContext ctx, int team) => ctx.Once($"bomb:{team}", () => new Bomb());
    static int Parts(QuestionContext ctx) => (int)ctx.Question.Number("parts")!.Value;
    static bool Over(QuestionContext ctx, int team) => Of(ctx, team) is var bomb && (bomb.Solved == Parts(ctx) || bomb.Strikes == MaxStrikes);

    /// <summary>The part a team is working on. The kinds come in the same order for all teams, what is on them differs.</summary>
    static Part Current(QuestionContext ctx, int team)
    {
        var (solved, strikes) = (Of(ctx, team).Solved, Of(ctx, team).Strikes);
        var kinds = ctx.Once("kinds", () => ctx.Shuffle<string>(["wires", "symbols", "number"], 1));
        return ctx.Once($"part:{team}:{solved}:{strikes}", () => Build(kinds[solved % kinds.Count], ctx.Rng(1 + team * 100 + solved * 10 + strikes)));
    }

    public IReadOnlyList<Step> Steps(QuestionContext ctx) =>
        Teams.Of(ctx).Count == 0 ? [] : [Teams.Ready, new(Play, ctx.Round.TimeLimitSeconds, Multi: true)];

    public InputSpec? Input(QuestionContext ctx, Player player)
    {
        if (Teams.Index(ctx, player) is var team && team < 0) return null;
        var holder = Teams.Turn(ctx, team);
        if (ctx.Step == Teams.Ready.Key)
            return Teams.Role(player == holder ? "Bomba je kod tebe. Opiši što vidiš, upute ima tvoj tim!" : $"Imaš upute, a bomba je kod: {holder.Name}. Pitaj što se vidi!");
        if (ctx.Step != Play || Over(ctx, team)) return null;
        var (bomb, part) = (Of(ctx, team), Current(ctx, team));
        return player == holder
            ? new InputSpec("bomb") { Kind = part.Kind, Text = part.Text, Options = part.Options, Colors = part.Colors, Label = $"Dio {bomb.Solved + 1} od {Parts(ctx)} · pogreške: {bomb.Strikes} od {MaxStrikes}" }
            : new InputSpec("manual") { Kind = part.Kind, Entries = part.Manual, Passive = true, Label = $"Upute za dio {bomb.Solved + 1} od {Parts(ctx)}" };
    }

    /// <summary>The step takes many touches, so they are played here rather than recorded by the core.</summary>
    public string? Reject(QuestionContext ctx, Player player, JsonElement value)
    {
        var team = Teams.Index(ctx, player);
        if (player != Teams.Turn(ctx, team)) return "Neispravan odgovor.";
        var (bomb, part) = (Of(ctx, team), Current(ctx, team));
        if (value.AsIndex(part.Options.Count) is not { } touched) return "Neispravan odgovor.";
        if (touched == part.Right) bomb.Solved++;
        // The last strike is accepted, so that the core sees when nobody has anything left to do.
        else if (++bomb.Strikes < MaxStrikes) return "Krivo! Stiže novi dio.";
        return null;
    }

    public Dictionary<string, int> Score(QuestionContext ctx) =>
        Teams.Points(ctx, team => Of(ctx, team).Solved * PerPart + (Of(ctx, team).Solved == Parts(ctx) ? Defused : 0));

    public HostQuestion HostView(QuestionContext ctx)
    {
        var teams = Teams.Of(ctx);
        if (teams.Count == 0) return new HostQuestion { Prompt = Teams.Missing };
        var view = new HostQuestion { Prompt = "Jedan ima bombu, partner upute" };
        if (ctx.Step == Teams.Ready.Key) return view;
        var boom = teams.Where((_, team) => Of(ctx, team).Strikes == MaxStrikes).Select(members => members[0].TeamName).ToList();
        view.Note = boom.Count > 0 ? $"BUM! {string.Join(", ", boom)}" : ctx.Revealed ? null : "Smijete samo razgovarati. Tri pogreške i bomba eksplodira!";
        view.Race = new("bomb", false, false, [.. teams.Select((_, team) =>
        {
            var holder = Teams.Turn(ctx, team);
            return new RaceLane(holder.Id, Teams.Title(ctx, team), holder.Color, Of(ctx, team).Solved, Of(ctx, team).Solved == Parts(ctx),
                ctx.Revealed && Of(ctx, team).Solved > 0 ? 1 + teams.Where((_, other) => Of(ctx, other).Solved > Of(ctx, team).Solved).Count() : null);
        })], Parts(ctx));
        return view;
    }

    public PlayerReveal? PlayerView(QuestionContext ctx, Player player) =>
        Teams.Index(ctx, player) is var team && team < 0 ? null
        : Of(ctx, team).Solved == Parts(ctx) ? new("Bomba je deaktivirana!", Tone: "good")
        : new(Of(ctx, team).Strikes == MaxStrikes ? "BUM!" : "Vrijeme je isteklo", $"Riješeno: {Of(ctx, team).Solved} od {Parts(ctx)}", "bad");

    public JsonElement? BotAnswer(QuestionContext ctx, Player bot, Random rng) => JsonSerializer.SerializeToElement(Current(ctx, Teams.Index(ctx, bot)).Right);
}

/// <summary>
/// Drawing by dictation: one teammate draws a picture that only the others see and describe. The drawings are compared with
/// the original by the server, and with three or more of them everybody also votes for the best one that is not their own.
/// Question: "answer" (what it is) and "strokes" (its lines, each [x, y, x, y, …] in 0..1 on a 4:3 paper).
/// </summary>
public class DictateRound : IRoundType
{
    const string Draw = "Draw", Vote = "Vote";
    const int PaysForMatch = 400, PerVote = 100;

    public string Id => "dictate";
    public int MinPlayers => 4;
    public bool Streaks => false;

    public IEnumerable<string> Validate(QuestionDef q)
    {
        if (string.IsNullOrWhiteSpace(q.Answer)) yield return "nedostaje \"answer\" (što je na slici)";
        if (Lines(q) is not { Count: > 0 } lines || lines.Any(line => line.Length < 4 || line.Length % 2 != 0)) yield return "nedostaje \"strokes\" (crte slike)";
    }

    static List<double[]>? Lines(QuestionDef q) =>
        q.Raw("strokes") is { ValueKind: JsonValueKind.Array } lines
            ? [.. lines.EnumerateArray().Select(line => line.ValueKind == JsonValueKind.Array ? line.EnumerateArray().Where(n => n.ValueKind == JsonValueKind.Number).Select(n => n.GetDouble()).ToArray() : [])]
            : null;

    /// <summary>The original in the form drawings have.</summary>
    static List<object> Original(QuestionContext ctx) => ctx.Once("original", () => Lines(ctx.Question)!.Select(line => (object)new { pts = line, start = true }).ToList());
    static List<JsonElement>? Drawing(QuestionContext ctx, int team) =>
        ctx.State.GetValueOrDefault(GalleryRound.StrokesKey(Teams.Turn(ctx, team))) as List<JsonElement>;

    /// <summary>Teams with something on the paper, in the order the drawings hang on the TV. Fixed when drawing ends.</summary>
    static List<int> Entries(QuestionContext ctx) =>
        ctx.Once("entries", () => ctx.Shuffle(Enumerable.Range(0, Teams.Of(ctx).Count).Where(team => Drawing(ctx, team) is { Count: > 0 })));
    static List<int> Candidates(QuestionContext ctx, Player voter) => [.. Entries(ctx).Where(team => team != Teams.Index(ctx, voter))];
    static string Label(QuestionContext ctx, int team) => $"{(char)('A' + Entries(ctx).IndexOf(team))}";

    public IReadOnlyList<Step> Steps(QuestionContext ctx)
    {
        if (Teams.Of(ctx).Count == 0) return [];
        // With two drawings everybody could only vote for the other team.
        var vote = ctx.Step == Draw && Enumerable.Range(0, Teams.Of(ctx).Count).Count(team => Drawing(ctx, team) is { Count: > 0 }) > 2 || ctx.Step == Vote;
        return vote ? [Teams.Ready, new(Draw, ctx.Round.TimeLimitSeconds), new(Vote, GalleryRound.VoteSeconds)] : [Teams.Ready, new(Draw, ctx.Round.TimeLimitSeconds)];
    }

    public InputSpec? Input(QuestionContext ctx, Player player)
    {
        var team = Teams.Index(ctx, player);
        if (ctx.Step == Vote)
            return Candidates(ctx, player) is { Count: > 0 } others ? new InputSpec("vote") { Options = [.. others.Select(t => $"Crtež {Label(ctx, t)}")], Label = "Koji je crtež najbliži originalu? Pogledaj TV." } : null;
        if (team < 0) return null;
        var drawer = Teams.Turn(ctx, team);
        if (ctx.Step == Teams.Ready.Key)
            return Teams.Role(player == drawer ? "Crtaš po uputama svog tima." : $"Vidiš sliku, a crta {drawer.Name}. Opisuj crte i oblike, ne i što je to!");
        if (ctx.Step != Draw) return null;
        return player == drawer
            ? new InputSpec("draw") { Label = "Crtaj što ti govore", Passive = true }
            : new InputSpec("sketch") { Strokes = Original(ctx), Label = $"Opisuj oblike, crta {drawer.Name}", Passive = true };
    }

    public string? Reject(QuestionContext ctx, Player player, JsonElement value) =>
        ctx.Step != Vote ? "Sad se crta." : value.AsIndex(Candidates(ctx, player).Count) == null ? "Neispravan odgovor." : null;

    static int Votes(QuestionContext ctx, int team) => ctx.For(Vote).Count(v => Candidates(ctx, ctx.Player(v.Key)!)[v.Value.Value.GetInt32()] == team);

    /// <summary>Likeness in percent. Asked only once the drawing is over.</summary>
    static int Match(QuestionContext ctx, int team) => (int)ctx.Once($"match:{team}", () => (object)Likeness(Points(Drawing(ctx, team) ?? []), Points(Lines(ctx.Question)!)));

    /// <summary>
    /// How alike two sets of points are, 0 to 100, wherever on the paper and however big they were drawn: the mean distance to
    /// the nearest point of the other one, the worse way round, so neither a missing nor an extra part goes unnoticed.
    /// ponytail: knows nothing of shapes, so two boxy things look alike to it (a house gets about half for a mug).
    /// </summary>
    public static int Likeness(List<(double X, double Y)> drawn, List<(double X, double Y)> original)
    {
        if (drawn.Count < 2) return 0;
        var (a, b) = (Fit(drawn), Fit(original));
        static double Off(List<(double X, double Y)> from, List<(double X, double Y)> to) =>
            from.Average(p => Math.Sqrt(to.Min(q => (p.X - q.X) * (p.X - q.X) + (p.Y - q.Y) * (p.Y - q.Y))));
        var off = Math.Max(Off(a, b), Off(b, a)) / 0.07;
        return (int)Math.Round(100 * Math.Exp(-off * off));

        // Centred and scaled to one; thinned, so that a long scribble costs no more than a drawing.
        static List<(double X, double Y)> Fit(List<(double X, double Y)> points)
        {
            var (left, right, top, bottom) = (points.Min(p => p.X), points.Max(p => p.X), points.Min(p => p.Y), points.Max(p => p.Y));
            var size = Math.Max(0.05, Math.Max(right - left, bottom - top));
            var every = 1 + points.Count / 600;
            return [.. points.Where((_, i) => i % every == 0).Select(p => ((p.X - (left + right) / 2) / size, (p.Y - (top + bottom) / 2) / size))];
        }
    }

    static List<(double X, double Y)> Points(List<double[]> lines)
    {
        var points = new List<(double, double)>();
        foreach (var line in lines)
            for (var i = 0; i + 1 < line.Length; i += 2)
                Walk(points, i == 0 ? null : (line[i - 2], line[i - 1]), (line[i], line[i + 1]));
        return points;
    }

    /// <summary>The ink left on the paper: batches from a phone, which may hold anything, so whatever is no number is passed over.</summary>
    static List<(double X, double Y)> Points(List<JsonElement> batches)
    {
        var points = new List<(double X, double Y)>();
        (double X, double Y)? pen = null;
        foreach (var batch in batches)
        {
            if (batch.Prop("clear") is { ValueKind: JsonValueKind.True }) { points.Clear(); pen = null; continue; }
            if (batch.Prop("start") is { ValueKind: JsonValueKind.True }) pen = null;
            if (batch.Prop("pts") is not { ValueKind: JsonValueKind.Array } pts) continue;
            var numbers = pts.EnumerateArray().Where(n => n.ValueKind == JsonValueKind.Number).Select(n => Math.Clamp(n.GetDouble(), 0, 1)).ToList();
            var eraser = batch.Prop("color") is { ValueKind: JsonValueKind.String } color && color.GetString() == "#ffffff";
            for (var i = 0; i + 1 < numbers.Count; i += 2)
            {
                var to = (X: numbers[i], Y: numbers[i + 1]);
                if (eraser) points.RemoveAll(p => Math.Abs(p.X - to.X * 4 / 3) < 0.03 && Math.Abs(p.Y - to.Y) < 0.03);
                else Walk(points, pen, to);
                pen = to;
            }
        }
        return points;
    }

    /// <summary>Points every fiftieth of the paper's height along a line, with the paper's 4:3 made square.</summary>
    static void Walk(List<(double X, double Y)> points, (double X, double Y)? from, (double X, double Y) to)
    {
        var (x, y) = from ?? to;
        var steps = Math.Max(1, (int)Math.Ceiling(Math.Sqrt(Math.Pow((to.X - x) * 4 / 3, 2) + Math.Pow(to.Y - y, 2)) / 0.02));
        for (var i = 1; i <= steps; i++) points.Add(((x + (to.X - x) * i / steps) * 4 / 3, y + (to.Y - y) * i / steps));
    }

    public Dictionary<string, int> Score(QuestionContext ctx) => Teams.Points(ctx, team => PaysForMatch * Match(ctx, team) / 100 + PerVote * Votes(ctx, team));

    public HostQuestion HostView(QuestionContext ctx)
    {
        if (Teams.Of(ctx).Count == 0) return new HostQuestion { Prompt = Teams.Missing };
        var view = new HostQuestion { Prompt = "Jedan opisuje sliku, partner je crta" };
        if (ctx.Step == Teams.Ready.Key) return view;
        if (ctx.Step == Draw)
        {
            view.Note = "Opisujte crte i oblike. Što je na slici, ne smije se reći!";
            return view;
        }
        view.Prompt = ctx.Revealed ? ctx.Question.Answer : "Koji je crtež najbliži originalu?";
        var best = Entries(ctx).Select(team => Match(ctx, team)).DefaultIfEmpty(0).Max();
        view.Gallery =
        [
            new("★", Original(ctx), "Original"),
            .. Entries(ctx).Select(team => ctx.Revealed
                ? new GalleryItem(Label(ctx, team), Drawing(ctx, team), $"{Teams.Of(ctx)[team][0].TeamName} · {Match(ctx, team)} %",
                    [.. ctx.For(Vote).Where(v => Candidates(ctx, ctx.Player(v.Key)!)[v.Value.Value.GetInt32()] == team).Select(v => v.Key)], best > 0 && Match(ctx, team) == best ? "correct" : null)
                : new GalleryItem(Label(ctx, team), Drawing(ctx, team))),
        ];
        if (Entries(ctx).Count == 0) view.Note = "Nitko nije ništa nacrtao.";
        return view;
    }

    public PlayerReveal? PlayerView(QuestionContext ctx, Player player) =>
        Teams.Index(ctx, player) is var team && team < 0 ? null
        : new($"Sličnost: {Match(ctx, team)} %", Votes(ctx, team) is > 0 and var votes ? $"glasova: {votes}" : null, Match(ctx, team) >= 50 ? "good" : null);
}
