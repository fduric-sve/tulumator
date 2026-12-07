using System.Text.Json;
using Trivia.Game;
using static Trivia.Tests.Kit;

namespace Trivia.Tests;

public class PartyTests
{
    static Round Party(IRoundType type, string id, string mode, params string[] words) =>
        GameOf(type, id, [.. words.Select((w, i) => Q(new { id = $"{id}{i}", prompt = "Mjesto", answer = w }))]) is var game
            ? game with { Def = game.Def with { Mode = mode, DefaultQuestions = 1 } } : null!;

    static (Room Room, Player[] Players) Menu(Round[] library, int players)
    {
        var room = new Room("TEST", library, new ScoringConfig(), random: new Random(1));
        var joined = new[] { "Ana", "Ivo", "Mia", "Luka" }.Take(players).Select(name =>
        {
            var player = room.Join(name).Player!;
            player.ConnectionId = $"conn-{name}";
            return player;
        }).ToArray();
        return (room, joined);
    }

    static string? Text(Room room, Player p) =>
        View(room, 0, p).GetProperty("Input") is { ValueKind: JsonValueKind.Object } input && input.TryGetProperty("Text", out var text) ? text.GetString() : null;

    [Fact]
    public void Impostor_is_voted_out_but_scores_by_guessing_the_word()
    {
        var (room, p) = Menu([Party(new ImpostorRound(), "imp", "solo", "Kino")], 3);
        Assert.True(room.Play(["imp"], At(0)));
        Assert.True(room.Next(At(0))); // intro → talk
        Assert.Equal("Talk", room.Phase);

        var impostor = p.Single(x => Text(room, x) == "Ti si varalica");
        Assert.All(p.Where(x => x != impostor), x => Assert.Equal("Kino", Text(room, x)));
        Assert.DoesNotContain("Kino", View(room, 0).GetRawText()); // the TV never shows the word while they talk

        Assert.True(room.Next(At(1)));
        foreach (var voter in p)
        {
            var others = p.Where(x => x != voter).ToList();
            Assert.Null(room.Submit(voter, J(voter == impostor ? 0 : others.IndexOf(impostor)), At(2)));
        }
        Assert.Equal("Guess", room.Phase);
        Assert.Null(room.Submit(impostor, J("kino"), At(3)));

        Assert.Equal(Phases.Reveal, room.Phase);
        Assert.Equal(500, impostor.Score);
        Assert.All(p.Where(x => x != impostor), x => Assert.Equal(500, x.Score)); // caught: pointing at the impostor pays more
    }

    [Fact]
    public void Games_in_pairs_need_teams_and_score_for_the_whole_team()
    {
        var (room, p) = Menu([Party(new ExplainRound(), "exp", "pairs", "Burek", "Semafor", "Tramvaj")], 4);
        Assert.False(room.Play(["exp"], At(0))); // nobody has a team yet
        Assert.Contains("Tim još nije odabrao", View(room, 0).GetProperty("Menu")[0].GetProperty("Problem").GetString());

        for (var i = 0; i < 4; i++) Assert.True(room.SetTeam(p[i], i / 2));
        Assert.True(room.Play(["exp"], At(0)));
        Assert.True(room.Next(At(0))); // intro → team A gets ready
        Assert.True(room.Next(At(0))); // → team A's turn
        Assert.Equal("Turn#0", room.Phase);

        var word = Text(room, p[0])!; // Ana explains, Ivo guesses, team B watches
        Assert.Null(View(room, 0, p[2]).GetProperty("Input").GetString());
        Assert.NotNull(room.Submit(p[1], J("nešto drugo"), At(1)));
        Assert.Null(room.Submit(p[1], J(word.ToLowerInvariant()), At(2)));
        Assert.NotEqual(word, Text(room, p[0])); // next word
        Assert.Null(room.Submit(p[0], J(0), At(3))); // skip

        Assert.True(room.Tick(At(61))); // time is up → team B gets ready
        Assert.True(room.Next(At(61)));
        Assert.True(room.Tick(At(125)));
        Assert.Equal(Phases.Reveal, room.Phase);
        Assert.Equal([200, 200, 0, 0], p.Select(x => x.Score));
    }

    [Fact]
    public void Without_scores_the_evening_ends_back_in_the_menu()
    {
        var (room, p) = Menu([Party(new ImpostorRound(), "imp", "solo", "Kino")], 3);
        Assert.True(room.Configure(room.Config with { Scores = false }));
        Assert.True(room.Play(["imp"], At(0)));
        room.Next(At(0));
        room.Next(At(0));
        room.Tick(At(60)); // nobody votes → reveal
        Assert.Equal(Phases.Reveal, room.Phase);
        Assert.True(room.Next(At(61)));
        Assert.Equal(Phases.Lobby, room.Phase); // no table: straight back to the menu
    }
}
