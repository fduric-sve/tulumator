using System.Text.Json;
using Trivia.Content;
using Trivia.Game;

namespace Trivia.Tests;

/// <summary>Shared helpers for game tests.</summary>
static class Kit
{
    static readonly JsonSerializerOptions Loose = new() { PropertyNameCaseInsensitive = true };
    // Keep č, ž and friends readable so tests can search the raw JSON for Croatian text.
    static readonly JsonSerializerOptions Readable = new() { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    static readonly DateTimeOffset T0 = new(2026, 1, 1, 20, 0, 0, TimeSpan.Zero);

    public static DateTimeOffset At(double seconds) => T0.AddSeconds(seconds);
    public static JsonElement J(object value) => JsonSerializer.SerializeToElement(value);

    /// <summary>A question written the way it would be in a content file, extra fields included.</summary>
    public static QuestionDef Q(object fields) => JsonSerializer.Deserialize<QuestionDef>(JsonSerializer.Serialize(fields), Loose)!;

    public static Round GameOf(IRoundType type, string id, params QuestionDef[] questions) =>
        new(new RoundDef(type.Id, id, $"Igra {id}", null, 20, [.. questions]), type);

    /// <summary>The same game filed under a category.</summary>
    public static Round In(this Round game, string category) => game with { Def = game.Def with { Category = category } };

    /// <summary>The room as the TV (or one phone) sees it.</summary>
    public static JsonElement View(Room room, double seconds, Player? me = null) =>
        JsonDocument.Parse(JsonSerializer.Serialize(room.Snapshot(At(seconds), me), Readable)).RootElement;

    /// <summary>A started room with connected players Ana, Ivo, Mia…, already in the first step of the first question.</summary>
    public static (Room Room, Player[] Players) Play(Round[] library, int players = 3, GameConfig? config = null, int seed = 1)
    {
        var room = new Room("TEST", library, new ScoringConfig(), random: new Random(seed));
        var joined = new[] { "Ana", "Ivo", "Mia", "Luka", "Ema", "Jan" }.Take(players).Select(name =>
        {
            var player = room.Join(name).Player!;
            player.ConnectionId = $"conn-{name}";
            return player;
        }).ToArray();
        // A config without a playlist keeps the default one and only switches mechanics on.
        if (config != null) Assert.True(room.Configure(config with { Playlist = config.Playlist ?? room.Config.Playlist }));
        else Assert.True(room.Configure(room.Config with { Jokers = true, VoteNext = true, Mini = true })); // these tests play with the extras on
        Assert.True(room.Start(At(0)));
        while (room.Phase == Phases.RoundIntro) Assert.True(room.Next(At(0)));
        return (room, joined);
    }

    public static (Room Room, Player[] Players) Play(IRoundType type, QuestionDef[] questions, int players = 3, int seed = 1) =>
        Play([GameOf(type, "g", questions)], players, seed: seed);
}
