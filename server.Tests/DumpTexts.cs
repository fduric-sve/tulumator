using System.Text.Json;
using Trivia.Content;
using Trivia.Game;
using static Trivia.Tests.Kit;

namespace Trivia.Tests;

/// <summary>
/// Not a check of its own: with DUMP_TEXTS set to a file, plays every English game with bots and writes down every
/// text the TV and a phone were sent, so paket/check-ui-en.cjs can look for Croatian that the page would not translate.
/// </summary>
public class DumpTexts
{
    [Fact]
    public void Every_text_an_English_room_sends()
    {
        if (Environment.GetEnvironmentVariable("DUMP_TEXTS") is not { Length: > 0 } file) return;
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (!Directory.Exists(Path.Combine(root!.FullName, "content"))) root = root.Parent;
        var content = Path.Combine(root.FullName, "content");
        var (library, _) = ContentLoader.Load(Path.Combine(content, "en"), RoundTypes.All, Path.Combine(content, "media"));

        var texts = new HashSet<string>();
        void Collect(JsonElement e)
        {
            if (e.ValueKind == JsonValueKind.String) texts.Add(e.GetString()!);
            else if (e.ValueKind == JsonValueKind.Array) foreach (var item in e.EnumerateArray()) Collect(item);
            else if (e.ValueKind == JsonValueKind.Object) foreach (var property in e.EnumerateObject()) Collect(property.Value);
        }

        foreach (var seed in new[] { 3, 4, 5 })
        {
            var room = new Room("TEST", library, new ScoringConfig(), random: new Random(seed));
            for (var i = 0; i < 6; i++) room.AddBot();
            room.Configure(room.Config with { Playlist = [.. library.Select(g => new PlaylistItem(g.Def.Id, 2))], Jokers = true, VoteNext = true, Mini = true, FinalWager = true });
            Assert.True(room.Start(At(0)));
            var now = At(0);
            for (var i = 0; room.Phase != Phases.FinalResults; i++)
            {
                Assert.True(i < 20000, $"stuck in {room.Phase}");
                Collect(JsonSerializer.SerializeToElement(room.Snapshot(now)));
                foreach (var player in room.Players.Take(2)) Collect(JsonSerializer.SerializeToElement(room.Snapshot(now, player)));
                if (room.NextWake is { } wake) room.Tick(now = wake);
                else room.Next(now);
            }
            Collect(JsonSerializer.SerializeToElement(room.Snapshot(now)));
        }
        File.WriteAllLines(file, texts.Select(t => JsonSerializer.Serialize(t)));
    }
}
