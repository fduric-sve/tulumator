using System.Text.Json;
using Trivia.Content;
using Trivia.Game;

namespace Trivia.Tests;

public class RoomTests
{
    static readonly DateTimeOffset T0 = new(2026, 1, 1, 20, 0, 0, TimeSpan.Zero);
    static readonly ScoringConfig Config = new();

    static DateTimeOffset At(double seconds) => T0.AddSeconds(seconds);
    static JsonElement Pick(int index) => JsonSerializer.SerializeToElement(index);
    static string Json(object snapshot) => JsonSerializer.Serialize(snapshot);

    static QuestionDef Question(string id) =>
        new(id, $"Pitanje {id}?", null, "tajna-točno", null, ["krivo-a", "tajna-točno", "krivo-c", "krivo-d"], "zanimljivost");

    static Room NewRoom(int roundCount = 1, int questionsPerRound = 2)
    {
        var rounds = Enumerable.Range(1, roundCount)
            .Select(r => new Round(
                new RoundDef("choice", $"r{r}", $"Runda {r}", null, 20, [.. Enumerable.Range(1, questionsPerRound).Select(q => Question($"r{r}q{q}"))]),
                new QuizRound("choice", requireOptions: true)))
            .ToList();
        return new Room("TEST", rounds, Config, random: new Random(1));
    }

    static (Room Room, Player Ana, Player Ivo) RoomInQuestion()
    {
        var room = NewRoom();
        var ana = room.Join("Ana").Player!;
        var ivo = room.Join("Ivo").Player!;
        ana.ConnectionId = "c1";
        ivo.ConnectionId = "c2";
        Assert.True(room.Start(At(0)));
        Assert.True(room.Next(At(0)));
        Assert.Equal("Question", room.Phase);
        return (room, ana, ivo);
    }

    [Fact]
    public void Full_game_walks_through_every_state()
    {
        var room = NewRoom(roundCount: 2, questionsPerRound: 2);
        var ana = room.Join("Ana").Player!;
        ana.ConnectionId = "c1";
        Assert.Equal(Phases.Lobby, room.Phase);
        Assert.False(room.Next(At(0))); // the lobby only reacts to StartGame

        room.Start(At(0));
        var seen = new List<string> { room.Phase };
        for (var t = 1; room.Phase != Phases.FinalResults; t++)
        {
            if (room.Phase == "Question") room.Tick(At(t * 100)); // time runs out
            else room.Next(At(t * 100));
            seen.Add(room.Phase);
            Assert.True(t < 50, "state machine does not terminate");
        }

        Assert.Equal(
        [
            "RoundIntro", "Question", "Reveal", "Question", "Reveal", "Scoreboard", // the table comes after every game
            "RoundIntro", "Question", "Reveal", "Question", "Reveal", "FinalResults",
        ], seen);
    }

    [Fact]
    public void Cannot_start_without_players()
    {
        var room = NewRoom();
        Assert.False(room.Start(At(0)));
        Assert.Equal(Phases.Lobby, room.Phase);
    }

    [Fact]
    public void Question_ends_when_everyone_has_answered_and_scores_by_speed()
    {
        var (room, ana, ivo) = RoomInQuestion();

        Assert.Null(room.Submit(ana, Pick(1), At(5)));  // correct, 15 of 20 s left
        Assert.Equal("Question", room.Phase);
        Assert.Null(room.Submit(ivo, Pick(0), At(10))); // wrong

        Assert.Equal(Phases.Reveal, room.Phase);
        Assert.Equal(875, ana.Score);
        Assert.Equal(0, ivo.Score);
    }

    [Fact]
    public void Question_ends_when_time_runs_out()
    {
        var (room, ana, _) = RoomInQuestion();
        room.Submit(ana, Pick(1), At(10));

        Assert.False(room.Tick(At(19.9)));
        Assert.Equal("Question", room.Phase);
        Assert.True(room.Tick(At(20)));
        Assert.Equal(Phases.Reveal, room.Phase);
        Assert.Equal(750, ana.Score);
    }

    [Fact]
    public void Late_repeated_and_invalid_answers_are_rejected()
    {
        var (room, ana, ivo) = RoomInQuestion();

        Assert.NotNull(room.Submit(ana, Pick(7), At(1)));                                   // no such option
        Assert.NotNull(room.Submit(ana, JsonSerializer.SerializeToElement("1"), At(1)));    // wrong type
        Assert.Null(room.Submit(ana, Pick(0), At(1)));
        Assert.NotNull(room.Submit(ana, Pick(1), At(2)));                                   // cannot change the answer
        Assert.NotNull(room.Submit(ivo, Pick(1), At(20)));                                  // deadline has passed

        room.Tick(At(20));
        Assert.Equal(0, ana.Score);
        Assert.Equal(0, ivo.Score);
        Assert.NotNull(room.Submit(ivo, Pick(1), At(21)));                                  // not an input step any more
    }

    [Fact]
    public void Disconnected_players_do_not_hold_up_the_question()
    {
        var (room, ana, ivo) = RoomInQuestion();
        ivo.ConnectionId = null;

        room.Submit(ana, Pick(1), At(5));

        Assert.Equal(Phases.Reveal, room.Phase);
    }

    [Fact]
    public void Pause_freezes_the_timer_and_blocks_answers()
    {
        var (room, ana, _) = RoomInQuestion();

        Assert.True(room.TogglePause(At(5)));
        Assert.NotNull(room.Submit(ana, Pick(1), At(6)));
        Assert.False(room.Tick(At(500)));
        Assert.False(room.Next(At(500)));
        Assert.Equal("Question", room.Phase);

        Assert.True(room.TogglePause(At(105))); // paused for 100 s
        Assert.Equal(At(120), room.Deadline);
        Assert.Null(room.Submit(ana, Pick(1), At(110))); // 10 of 20 s left
        room.Tick(At(120));
        Assert.Equal(750, ana.Score);
    }

    [Fact]
    public void Skip_moves_on_without_points()
    {
        var (room, ana, _) = RoomInQuestion();
        room.Submit(ana, Pick(1), At(1));

        Assert.True(room.Skip(At(2)));

        Assert.Equal("Question", room.Phase); // second question
        Assert.Equal(0, ana.Score);
        Assert.Contains("r1q2", Json(room.Snapshot(At(2))));
        Assert.True(room.Skip(At(3)));
        Assert.Equal(Phases.FinalResults, room.Phase);
        Assert.False(room.Skip(At(4)));
    }

    [Fact]
    public void Host_can_end_a_question_early_and_adjust_scores()
    {
        var (room, ana, ivo) = RoomInQuestion();
        room.Submit(ana, Pick(1), At(10));

        Assert.True(room.Next(At(11)));
        Assert.Equal(Phases.Reveal, room.Phase);
        Assert.True(room.AdjustScore(ivo.Id, 100));
        Assert.True(room.AdjustScore(ana.Id, -50));
        Assert.False(room.AdjustScore("nobody", 100));

        Assert.Equal(700, ana.Score);
        Assert.Equal(100, ivo.Score);
    }

    [Fact]
    public void Answer_is_not_sent_to_anyone_before_reveal()
    {
        var (room, ana, ivo) = RoomInQuestion();
        room.Submit(ana, Pick(1), At(5));

        var phone = JsonDocument.Parse(Json(room.Snapshot(At(6), ana))).RootElement;
        var tv = JsonDocument.Parse(Json(room.Snapshot(At(6)))).RootElement;

        Assert.Equal(JsonValueKind.Null, phone.GetProperty("Question").ValueKind);
        Assert.Equal(JsonValueKind.Null, phone.GetProperty("Reveal").ValueKind);
        Assert.Equal("choice", phone.GetProperty("Input").GetProperty("Type").GetString());
        Assert.All(tv.GetProperty("Question").GetProperty("Options").EnumerateArray(), o =>
        {
            Assert.Equal(JsonValueKind.Null, o.GetProperty("State").ValueKind);
            Assert.Equal(JsonValueKind.Null, o.GetProperty("Players").ValueKind);
        });
        Assert.DoesNotContain("zanimljivost", Json(room.Snapshot(At(6), ana)));
        Assert.DoesNotContain("zanimljivost", Json(room.Snapshot(At(6))));
        Assert.All(phone.GetProperty("Players").EnumerateArray(), p => Assert.Equal(JsonValueKind.Null, p.GetProperty("Gain").ValueKind));

        room.Submit(ivo, Pick(0), At(7));
        phone = JsonDocument.Parse(Json(room.Snapshot(At(8), ana))).RootElement;
        tv = JsonDocument.Parse(Json(room.Snapshot(At(8)))).RootElement;
        Assert.Equal("good", phone.GetProperty("Reveal").GetProperty("Tone").GetString());
        Assert.Equal("correct", tv.GetProperty("Question").GetProperty("Options")[1].GetProperty("State").GetString());
    }

    [Fact]
    public void Reconnecting_player_keeps_place_and_score()
    {
        var (room, ana, ivo) = RoomInQuestion();
        room.Submit(ana, Pick(1), At(5));

        ana.ConnectionId = null; // phone locked or page refreshed
        var back = room.Players.Single(p => p.Token == ana.Token);
        back.ConnectionId = "c3";
        room.Submit(ivo, Pick(1), At(10));

        Assert.Same(ana, back);
        Assert.Equal(875, back.Score);
        var snapshot = JsonDocument.Parse(Json(room.Snapshot(At(11), back))).RootElement;
        Assert.Equal(ana.Id, snapshot.GetProperty("MeId").GetString());
        Assert.Equal(Phases.Reveal, snapshot.GetProperty("Phase").GetString());
    }

    [Fact]
    public void Join_enforces_name_rules_and_room_size()
    {
        var room = NewRoom();
        var ana = room.Join("  Ana ").Player!;
        Assert.Same(ana, room.Join("ana").Player);       // not connected: the same name is the way back in
        ana.ConnectionId = "conn-ana";
        Assert.Null(room.Join("ana").Player);            // connected: the name is taken, case-insensitive
        Assert.Null(room.Join("   ").Player);
        Assert.Null(room.Join("Trinaest znak").Player);  // 13 characters
        Assert.NotNull(room.Join("Dvanaest zna").Player); // 12 characters

        for (var i = 0; i < 6; i++) Assert.True(room.AddBot());
        Assert.Equal(Room.MaxPlayers, room.Players.Count);
        Assert.Null(room.Join("Deveti").Player);
        Assert.Equal(Room.MaxPlayers, room.Players.Select(p => p.Color).Distinct().Count());
    }

    [Fact]
    public void Late_joiner_starts_with_zero_and_can_play()
    {
        var (room, ana, ivo) = RoomInQuestion();
        room.Submit(ana, Pick(1), At(1));
        room.Submit(ivo, Pick(1), At(1));
        var late = room.Join("Kasni").Player!;
        late.ConnectionId = "c9";
        room.Next(At(40)); // second question

        Assert.Equal(0, late.Score);
        Assert.Null(room.Submit(late, Pick(1), At(40)));
        room.Tick(At(60));
        Assert.Equal(1000, late.Score);
    }

    [Fact]
    public void Bots_answer_on_their_own()
    {
        var room = NewRoom();
        room.AddBot();
        room.AddBot();
        room.Start(At(0));
        room.Next(At(0));

        Assert.NotNull(room.NextWake);
        Assert.True(room.NextWake < room.Deadline);
        Assert.True(room.Tick(At(19)));

        Assert.Equal(Phases.Reveal, room.Phase); // both bots answered, nobody else to wait for
    }

    [Fact]
    public void Host_can_reset_the_game_at_any_point_and_start_again()
    {
        var (room, ana, ivo) = RoomInQuestion();
        room.Submit(ana, Pick(1), At(1));
        room.Tick(At(30));
        Assert.Equal(1000 - 25, ana.Score);
        room.Next(At(31)); // second question, timer running
        room.TogglePause(At(32));

        Assert.True(room.Reset()); // works even while paused

        Assert.Equal(Phases.Lobby, room.Phase);
        Assert.Null(room.Deadline);
        Assert.False(room.Paused);
        Assert.Equal([0, 0], new[] { ana.Score, ivo.Score });
        Assert.Equal(2, room.Players.Count);
        Assert.False(room.Reset()); // nothing to reset in the lobby

        Assert.True(room.Start(At(40)));
        Assert.True(room.Next(At(40)));
        Assert.Equal("Question", room.Phase);
        Assert.Null(room.Submit(ana, Pick(1), At(40)));
    }

    [Fact]
    public void New_game_from_final_results_resets_scores()
    {
        var room = NewRoom(questionsPerRound: 1);
        var ana = room.Join("Ana").Player!;
        ana.ConnectionId = "c1";
        room.Start(At(0));
        room.Next(At(0));
        room.Submit(ana, Pick(1), At(0));
        room.Next(At(1));
        Assert.Equal(Phases.FinalResults, room.Phase);
        Assert.Equal(1000, ana.Score);

        room.Next(At(2));

        Assert.Equal(Phases.Lobby, room.Phase);
        Assert.Equal(0, ana.Score);
        Assert.Single(room.Players);
    }
}
