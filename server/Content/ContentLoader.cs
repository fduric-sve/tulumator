using System.Text.Json;
using System.Text.Json.Serialization;
using Trivia.Game;

namespace Trivia.Content;

public record RoundDef(
    string RoundType,
    string Id,
    string Title,
    string? Intro,
    int TimeLimitSeconds,
    List<QuestionDef> Questions)
{
    /// <summary>How many questions the lobby suggests for this game (default 5).</summary>
    public int? DefaultQuestions { get; init; }

    /// <summary>The part of the menu this game belongs to (e.g. "Geografija"), whatever its mechanic.</summary>
    public string? Category { get; init; }

    /// <summary>Where the game lives in the main menu: "quiz" (default; part of the quiz), "solo" (everyone for themselves) or "pairs" (teams).</summary>
    public string? Mode { get; init; }
    [JsonIgnore] public bool IsQuiz => Mode is null or "quiz";
    [JsonIgnore] public bool IsPairs => Mode == "pairs";
    /// <summary>The quick-fire game that closes every party; it is not in the menu.</summary>
    [JsonIgnore] public bool IsFinale => Mode == "finale";
    /// <summary>Games of skill played on the phone, whichever mechanic they use; a random party takes only a few.</summary>
    [JsonIgnore] public bool IsMini => RoundType is "mini" or "memory" or "path";
    [JsonIgnore] public string Group => IsFinale ? "Finale" : string.IsNullOrWhiteSpace(Category) ? "Razno" : Category.Trim();
    /// <summary>The order of the categories in the menu; one that is not listed comes after these.</summary>
    static readonly string[] Shelves =
    [
        "Koliko se znamo", "Blef i mašta", "Mini-igre", "Opće znanje", "Film i glazba", "Geografija", "Logika i riječi", "U timovima",
        "The gang", "Bluff & imagination", "Mini-games", "General knowledge", "Film & music", "Geography", "Logic & words", "In teams",
    ];
    [JsonIgnore] public int ShelfOrder => Array.IndexOf(Shelves, Group) is >= 0 and var place ? place : Shelves.Length;

    /// <summary>The id of another game with the same mechanic whose questions this one plays (its own list is then empty).</summary>
    public string? QuestionsFrom { get; init; }

    /// <summary>The rules in one to four short lines, shown with the intro.</summary>
    public List<string>? HowTo { get; init; }
    /// <summary>How many players the game is at its best with, for the menu.</summary>
    public int? BestMin { get; init; }
    public int? BestMax { get; init; }

    /// <summary>Fields only some games use (e.g. "effect", "bounds").</summary>
    [JsonExtensionData] public Dictionary<string, JsonElement>? Extra { get; init; }

    public string? Text(string key) => Extra.Text(key);
    public JsonElement? Raw(string key) => Extra.Raw(key);
}

public record QuestionDef(
    string Id,
    string? Prompt,
    string? Image,
    string? Answer,
    List<string>? Accepted,
    List<string>? Options,
    string? FunFact,
    bool Placeholder = false)
{
    /// <summary>How hard it is: 1 easy, 2 medium (also when not given), 3 hard.</summary>
    public int? Level { get; init; }
    /// <summary>A question the host wrote themselves (data/own); those are asked before the ones that came with the game.</summary>
    [JsonIgnore] public bool Own => Id?.StartsWith("own-") == true;

    /// <summary>Fields only some games use (e.g. "min", "max", "cover", "lat").</summary>
    [JsonExtensionData] public Dictionary<string, JsonElement>? Extra { get; init; }

    public string? Text(string key) => Extra.Text(key);
    public double? Number(string key) => Extra.Raw(key) is { ValueKind: JsonValueKind.Number } value ? value.GetDouble() : null;
    public JsonElement? Raw(string key) => Extra.Raw(key);
}

static class ExtraFields
{
    public static JsonElement? Raw(this Dictionary<string, JsonElement>? extra, string key) =>
        extra != null && extra.TryGetValue(key, out var value) && value.ValueKind != JsonValueKind.Null ? value : null;

    public static string? Text(this Dictionary<string, JsonElement>? extra, string key) =>
        extra.Raw(key) is { ValueKind: JsonValueKind.String } value ? value.GetString() : null;
}

public static class ContentLoader
{
    static readonly JsonSerializerOptions Json = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    /// <summary>Loads every *.json in the folder. Files with problems are reported in Errors and not loaded.</summary>
    public static (List<Round> Rounds, List<string> Errors) Load(string dir, IReadOnlyList<IRoundType> types, string? mediaDir = null)
    {
        var rounds = new List<Round>();
        var errors = new List<string>();
        if (!Directory.Exists(dir))
            return (rounds, [$"mapa sa sadržajem ne postoji: {dir}"]);

        foreach (var path in Directory.GetFiles(dir, "*.json").Order())
        {
            var file = Path.GetFileName(path);
            var before = errors.Count;
            void Err(string message) => errors.Add($"{file}: {message}");

            RoundDef? def = null;
            try { def = JsonSerializer.Deserialize<RoundDef>(File.ReadAllText(path), Json); }
            catch (JsonException e) { Err($"neispravan JSON ({e.Message})"); }
            if (def == null) { if (errors.Count == before) Err("datoteka je prazna"); continue; }

            var type = types.FirstOrDefault(t => t.Id == def.RoundType);
            if (string.IsNullOrWhiteSpace(def.RoundType)) Err("nedostaje \"roundType\"");
            else if (type == null) Err($"nepoznat \"roundType\": \"{def.RoundType}\" (podržani: {string.Join(", ", types.Select(t => t.Id))})");
            if (string.IsNullOrWhiteSpace(def.Id)) Err("nedostaje \"id\"");
            else if (rounds.Any(r => r.Def.Id == def.Id)) Err($"\"id\" \"{def.Id}\" već koristi druga datoteka");
            if (string.IsNullOrWhiteSpace(def.Title)) Err("nedostaje \"title\"");
            if (def.TimeLimitSeconds <= 0) Err("\"timeLimitSeconds\" mora biti veći od 0");
            if (def.Questions is not { Count: > 0 } && def.QuestionsFrom == null) Err("nedostaje \"questions\" ili je popis prazan");
            if (def.HowTo is { } howTo && (howTo.Count is < 1 or > 4 || howTo.Any(line => string.IsNullOrWhiteSpace(line) || line.Length > 90)))
                Err("\"howTo\" mora imati 1 do 4 retka, svaki do 90 znakova");
            if (def.BestMin < 1 || def.BestMax < 1 || def.BestMin > def.BestMax)
                Err("\"bestMin\" i \"bestMax\" moraju biti barem 1, a \"bestMin\" ne veći od \"bestMax\"");

            var seen = new HashSet<string>();
            foreach (var (i, q) in (def.Questions ?? []).Index())
            {
                var where = string.IsNullOrWhiteSpace(q?.Id) ? $"pitanje #{i + 1}" : $"pitanje \"{q.Id}\"";
                if (q == null) { Err($"{where}: prazno"); continue; }
                if (string.IsNullOrWhiteSpace(q.Id)) Err($"{where}: nedostaje \"id\"");
                else if (!seen.Add(q.Id)) Err($"{where}: \"id\" se ponavlja");
                if (q.Level is < 1 or > 3) Err($"{where}: \"level\" mora biti 1, 2 ili 3");
                if (q.Image != null && !File.Exists(Path.Combine(mediaDir ?? Path.Combine(dir, "media"), q.Image)))
                    Err($"{where}: slika \"{q.Image}\" ne postoji u mapi media");
                foreach (var problem in type?.Validate(q) ?? [])
                    Err($"{where}: {problem}");
            }

            if (errors.Count == before) rounds.Add(new Round(def, type!));
        }

        foreach (var round in rounds.Where(r => r.Def.QuestionsFrom != null).ToList())
        {
            var place = rounds.IndexOf(round);
            if (rounds.Find(r => r.Def.Id == round.Def.QuestionsFrom && r.Type == round.Type && r.Def.QuestionsFrom == null) is { } source)
                rounds[place] = round with { Def = round.Def with { Questions = source.Def.Questions } };
            else
            {
                errors.Add($"{round.Def.Id}: nema igre \"{round.Def.QuestionsFrom}\" s istim \"roundType\" (\"questionsFrom\")");
                rounds.RemoveAt(place);
            }
        }

        if (rounds.Count == 0 && errors.Count == 0)
            errors.Add($"u mapi {dir} nema nijedne .json datoteke");
        return (rounds, errors);
    }
}
