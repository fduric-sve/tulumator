namespace Trivia.Game;

/// <summary>All point values, bound from the "Scoring" section of appsettings.json.</summary>
public class ScoringConfig
{
    // Correct choice or text.
    public int Correct { get; set; } = 500;
    public int SpeedBonusMax { get; set; } = 500;

    // Estimates, years, map: points by closeness rank.
    public int[] ProximityRanks { get; set; } = [1000, 700, 500, 300, 200, 100];
    public int ExactBonus { get; set; } = 300;
    public double MapExactKm { get; set; } = 25;

    // Player-written games.
    public int BluffFound { get; set; } = 1000;
    public int BluffFooled { get; set; } = 500;
    public int Vote { get; set; } = 300;
    public int Herd { get; set; } = 500;
    public int ListItem { get; set; } = 100;
    public int DrawPerGuess { get; set; } = 200;

    // Game-wide mechanics.
    public double StealFraction { get; set; } = 0.2; // no longer used: stealing takes a fixed amount
    /// <summary>What "Krađa" moves from the chosen player to the thief.</summary>
    public int StealAmount { get; set; } = 300;
    /// <summary>The most a single question can give one player before multipliers, so no one game decides an evening.</summary>
    public int MaxPerQuestion { get; set; } = 1500;
    /// <summary>Bonus from the third right answer in a row on, per answer.</summary>
    public int StreakBonus { get; set; } = 200;
    /// <summary>What a spectator gets when the player they cheered for scores.</summary>
    public int AudiencePick { get; set; } = 100;
    public double WagerMaxFraction { get; set; } = 0.5;
    public int DuelWin { get; set; } = 1000;
    public int DuelBet { get; set; } = 300;
    public int EliminatedCorrect { get; set; } = 100;
    public int SurvivorBonus { get; set; } = 500;
    public int StreakStep { get; set; } = 100;
}

public static class Scoring
{
    /// <summary>
    /// Points for a correct answer: base plus a bonus linear in the time that was left (0..1).
    /// A typed answer gets half the bonus, so knowing it counts for more than typing fast.
    /// </summary>
    public static int Speed(ScoringConfig config, double remainingFraction, bool typed = false) =>
        config.Correct + (int)Math.Round(config.SpeedBonusMax * (typed ? 0.5 : 1) * Math.Clamp(remainingFraction, 0, 1));

    /// <summary>
    /// Points by closeness: the closest answer gets the first rank value and so on; equal distances share a rank.
    /// Anything within <paramref name="exactWithin"/> also gets the exact bonus.
    /// </summary>
    public static Dictionary<string, int> Proximity(ScoringConfig config, IReadOnlyDictionary<string, double> distances, double exactWithin = 0)
    {
        var result = new Dictionary<string, int>();
        foreach (var (id, distance) in distances)
        {
            var rank = distances.Values.Count(other => other < distance);
            var points = rank < config.ProximityRanks.Length ? config.ProximityRanks[rank] : 0;
            result[id] = points + (distance <= exactWithin ? config.ExactBonus : 0);
        }
        return result;
    }
}
