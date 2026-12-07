using System.Security.Cryptography;
using System.Text.Json;
using Trivia.Content;

namespace Trivia.Game;

public static class Phases
{
    public const string Lobby = "Lobby";
    public const string RoundPick = "RoundPick";
    public const string Wheel = "Wheel";
    public const string RoundIntro = "RoundIntro";
    public const string Wager = "Wager";
    public const string Reveal = "Reveal";
    public const string Scoreboard = "Scoreboard";
    public const string FinalResults = "FinalResults";

    /// <summary>Anything else is a step of the current game module.</summary>
    public static bool IsCore(string phase) =>
        phase is Lobby or RoundPick or Wheel or RoundIntro or Wager or Reveal or Scoreboard or FinalResults;
}

public class Player
{
    public required string Id { get; init; }
    public required string Token { get; init; }
    public required string Name { get; init; }
    public required string Color { get; init; }
    public bool IsBot { get; init; }
    public int Score { get; set; }
    public string? ConnectionId { get; set; }
    public bool Connected => IsBot || ConnectionId != null;
    /// <summary>Jokers this player has not used yet.</summary>
    public HashSet<string> Jokers { get; } = [];
    /// <summary>Team for the games played in pairs (0 to 3), picked on the phone in the menu.</summary>
    public int? Team { get; set; }
    public string? TeamName => Team is { } team ? $"Tim {"ABCD"[team]}" : null;
    /// <summary>Which face the player wears on the TV (picked on the phone in the menu).</summary>
    public int Avatar { get; set; }
    /// <summary>The player's own picture (a small JPEG), worn instead of the face. Kept in memory only.</summary>
    public byte[]? Photo { get; set; }
    /// <summary>Goes up with every new picture, so screens fetch it again.</summary>
    public int PhotoVersion { get; set; }
    /// <summary>Questions in a row this player has scored on.</summary>
    public int Streak { get; set; }
}

/// <summary>Somebody watching when the room is full: cheers for a player on each question and sends reactions.</summary>
public class Spectator
{
    public required string Id { get; init; }
    public required string Token { get; init; }
    public required string Name { get; init; }
    public string? ConnectionId { get; set; }
    public int Score { get; set; }
    /// <summary>The player cheered for on the current question.</summary>
    public string? Pick { get; set; }
}

/// <summary>How a finished party ended, for the hall of fame.</summary>
public record PartyResult(List<(string Name, int Score)> Standings);

public record PlaylistItem(string Id, int Questions, int Multiplier = 1);

/// <summary>
/// What the host sets up: the default playlist and which game-wide mechanics are on.
/// LastPicks and GamesPerCategory are no longer used: the player in last place always picks the next game.
/// </summary>
public record GameConfig(List<PlaylistItem>? Playlist, bool Jokers = true, bool LastPicks = false, bool FinalWager = false, int GamesPerCategory = 0)
{
    /// <summary>"hr" or "en": which games are played and which language the screens speak.</summary>
    public string Language { get; init; } = "hr";
    /// <summary>Clock: 0 relaxed, 1 normal, 2 fast. Length (questions per game): 0 short, 1 normal, 2 long.</summary>
    public int Speed { get; init; } = 1;
    public int Length { get; init; } = 1;
    /// <summary>Off = just for fun: no tables, and the evening ends back in the menu.</summary>
    public bool Scores { get; init; } = true;
    /// <summary>Whether phones show their own points during a game, or only on the tables.</summary>
    public bool PhonePoints { get; init; } = true;
    /// <summary>Sound on every screen, 0 to 100.</summary>
    public int Volume { get; init; } = 100;
    /// <summary>Background music on the TV: a tune in the menu and a pulse while the clock runs.</summary>
    public bool Music { get; init; } // off until somebody turns it on in the settings
    /// <summary>A party ends with the quick-fire finale for double points.</summary>
    public bool Finale { get; init; } = true;
    /// <summary>A party is played in teams: a team's points are the average of its players.</summary>
    public bool Teams { get; init; }
    /// <summary>Every other "next game" is voted on by everybody instead of picked by last place.</summary>
    public bool VoteNext { get; init; } = true;
    /// <summary>A reflex mini-game on the phones while the table is on the TV.</summary>
    public bool Mini { get; init; } = true;
    /// <summary>The host's own challenges for last place; empty = the built-in ones.</summary>
    public List<string>? Challenges { get; init; }
}

/// <summary>
/// One game room and its state machine:
/// Lobby → per game: [RoundPick: last place picks the next game] → RoundIntro → per question: [Wager] → (module steps) → Reveal
/// → Scoreboard after the game's last question → … → FinalResults.
/// Not thread-safe and has no clock of its own: callers lock the room and pass the current time.
/// </summary>
public class Room(string code, IReadOnlyList<Round> croatian, ScoringConfig scoring, IReadOnlyList<string>? recommended = null, Random? random = null, int gamesPerCategory = 0, HashSet<string>? used = null, IReadOnlyList<Round>? english = null)
{
    /// <summary>The games in the language the room is set to. The English ones share ids with the Croatian ones.</summary>
    IReadOnlyList<Round> library => Config?.Language == "en" && english is { Count: > 0 } ? english : croatian;

    public const int MaxPlayers = 8, MaxAudience = 30, Avatars = 12;
    static readonly string[] Challenges =
    [
        "Sljedeću igru odgovaraj lijevom rukom (ljevaci desnom).",
        "Do sljedeće tablice govori samo šapatom.",
        "Sljedeću igru igraj stojeći.",
        "Prije svakog odgovora glasno reci „lako!”.",
        "Nazdravi pobjedniku ove igre.",
        "Do sljedeće tablice svakome se obraćaj s „šefe”.",
        "Sljedeću igru drži mobitel naopako.",
        "Otpjevaj refren pjesme koju odabere vodeći.",
        "Napravi deset čučnjeva prije sljedeće igre.",
        "Do sljedeće tablice ne smiješ reći „ne”.",
    ];
    const int MaxNameLength = 12, PickSeconds = 20, WheelSeconds = 9, WagerSeconds = 25, WagerStep = 50, MaxStrokes = 4000;
    const string Fifty = "fifty", Double = "double", Steal = "steal";
    /// <summary>What a used superpower costs to buy back between questions.</summary>
    static readonly Dictionary<string, int> Prices = new() { [Fifty] = 300, [Double] = 500, [Steal] = 400 };
    /// <summary>A bet on another player: betting on a wrong answer pays more than betting on a right one.</summary>
    const int BetStake = 200, BetLow = 100, BetHigh = 400;
    const int MiniBonus = 100;

    /// <summary>What a player did over the party, for the awards on the final screen.</summary>
    sealed class Tally
    {
        public int First, BestStreak, Bets, Stolen, BestGain;
    }

    readonly Dictionary<string, Tally> tallies = [];
    /// <summary>What the players wrote and drew tonight that the others liked best, for the look back at the end.</summary>
    readonly List<Highlight> highlights = [];
    // The next game by vote: who voted for which offer.
    readonly Dictionary<string, int> pickVotes = [];
    bool voting;
    int picks;
    // The reflex mini-game during the table: when the button opens, who was first, who jumped the gun.
    DateTimeOffset? miniAt;
    Player? miniWinner;
    readonly HashSet<string> miniOut = [];

    bool TeamParty => Config.Teams && !single;

    public const string Quiz = "quiz"; // menu id of the quiz: the playlist set up in the settings
    static readonly double[] SpeedFactor = [1.4, 1, 0.7], LengthFactor = [0.6, 1, 1.5];
    const string AlreadySent = "Odgovor je već poslan.", Invalid = "Neispravan odgovor.";

    static readonly string[] Colors =
        ["#ff5d73", "#5b8cff", "#ffd23f", "#3ddc97", "#b57bff", "#ff9a3d", "#2ec4f1", "#ff7ac6"];

    /// <summary>A playlist entry being played: the game, tonight's questions, and the module's round memory.</summary>
    sealed record ActiveRound(Round Source, RoundDef Def, int Multiplier)
    {
        /// <summary>Id of the player who picked this game from last place: their points in it are multiplied by Boost.</summary>
        public string? Booster { get; init; }
        public double Boost { get; init; } = 1;
        public Dictionary<string, object> State { get; } = [];
        public IRoundType Type => Source.Type;
    }

    readonly Random rng = random ?? Random.Shared;
    readonly List<ActiveRound> rounds = [];
    /// <summary>Questions already asked ("game/question"). The service shares one set between rooms and keeps it on disk.</summary>
    readonly HashSet<string> usedQuestions = used ?? [];
    HashSet<string>? streakHits;               // who "got it right" on the question being revealed; null where streaks do not count
    readonly List<(DateTimeOffset At, Player Bot)> botPlan = [];
    readonly Dictionary<string, HashSet<string>> activeJokers = []; // player id → jokers played on this question
    readonly Dictionary<string, int> wagers = [];
    readonly Dictionary<string, (string Target, bool Right, int Win)> bets = []; // bettor id → who they bet on, on what, and what it pays
    readonly Dictionary<string, string> steals = []; // thief id → who they steal from
    HashSet<string> hits = [];                 // who scored on the question being revealed
    bool single;                               // one game from the menu: ends at its table and goes back to the menu, points kept
    (Player Player, string Text)? challenge;   // what last place has to do, shown with the table

    public List<Spectator> Audience { get; } = [];
    /// <summary>Set when a party ends; the service takes it for the hall of fame.</summary>
    public PartyResult? Finished { get; set; }
    /// <summary>The hall of fame, shown in the menu (filled in by the service).</summary>
    public object? Hall { get; set; }
    int roundIndex, questionIndex, stepIndex;
    IReadOnlyList<Step> steps = [];
    QuestionContext? ctx;
    TimeSpan stepDuration;
    DateTimeOffset? pausedAt;
    Dictionary<string, int>? gains;
    Player? picker;
    List<int> offers = [];
    List<PlaylistItem> playing = [];       // the games picked in the menu
    readonly List<string> categories = []; // ids of the games not played yet tonight
    int categoryCount;                     // how many games tonight has
    Dictionary<string, int> categoryBase = []; // scores when the current game began

    public string Code => code;
    public string HostToken { get; } = NewToken();
    public List<Player> Players { get; } = [];
    public HashSet<string> HostConnections { get; } = [];
    public string Phase { get; private set; } = Phases.Lobby;
    // A new room starts simple: last place picks, challenges and the finale. Superpowers, bets, the vote and the mini-game
    // are extras the host turns on in the settings.
    public GameConfig Config { get; private set; } = new(Recommended(croatian, recommended), Jokers: false, GamesPerCategory: gamesPerCategory) { VoteNext = false, Mini = false };

    /// <summary>End of the current timed step; null when the host moves the game on. Frozen while paused.</summary>
    public DateTimeOffset? Deadline { get; private set; }
    public bool Paused => pausedAt != null;

    /// <summary>When <see cref="Tick"/> next has something to do.</summary>
    public DateTimeOffset? NextWake =>
        Deadline is { } deadline && !Paused ? botPlan.Select(b => b.At).Append(deadline).Min() : null;

    ActiveRound Current => rounds[roundIndex];
    bool InModuleStep => ctx != null && !Phases.IsCore(Phase);
    bool IsLastInCategory => roundIndex + 1 == rounds.Count && questionIndex + 1 == Current.Def.Questions.Count;
    bool IsLastQuestion => IsLastInCategory && categories.Count == 0;
    Round Game(string id) => library.First(r => r.Def.Id == id);

    /// <summary>The player whose phone can move the game on: the first human still connected.</summary>
    Player? Leader => Players.FirstOrDefault(p => !p.IsBot && p.Connected);

    // ---- lobby ----

    public (Player? Player, string? Error) Join(string name, bool isBot = false)
    {
        name = name.Trim();
        if (name.Length is 0 or > MaxNameLength) return (null, $"Ime mora imati 1 do {MaxNameLength} znakova.");
        // Somebody who dropped out (closed the page, another browser) comes back by entering the same name.
        if (Players.FirstOrDefault(p => p.Name.Equals(name, StringComparison.CurrentCultureIgnoreCase)) is { } known)
            return known.IsBot || known.Connected ? (null, "To ime je već zauzeto.") : (known, null);
        if (Players.Count >= MaxPlayers) return (null, "Soba je puna.");

        var player = new Player
        {
            Id = NewToken()[..8],
            Token = NewToken(),
            Name = name,
            Color = Colors.First(c => Players.All(p => p.Color != c)),
            IsBot = isBot,
            // Bots pair up by themselves, so a game in pairs can be tried without eight phones.
            Team = isBot ? Enumerable.Range(0, 4).First(t => Players.Count(p => p.Team == t) < 2) : null,
            Avatar = Players.Count % Avatars,
        };
        if (Phase != Phases.Lobby && Config.Jokers) player.Jokers.UnionWith([Fifty, Double, Steal]);
        Players.Add(player);
        return (player, null);
    }

    /// <summary>Joins as a spectator (used when the room is full).</summary>
    public (Spectator? Spectator, string? Error) JoinAudience(string name)
    {
        name = name.Trim();
        if (name.Length is 0 or > MaxNameLength) return (null, $"Ime mora imati 1 do {MaxNameLength} znakova.");
        if (Audience.Count >= MaxAudience) return (null, "Soba je puna.");
        var spectator = new Spectator { Id = NewToken()[..8], Token = NewToken(), Name = name };
        Audience.Add(spectator);
        return (spectator, null);
    }

    /// <summary>A spectator cheers for one player on this question; they score if that player does.</summary>
    public bool Cheer(Spectator spectator, string playerId)
    {
        if (!InModuleStep || Deadline == null || Paused || spectator.Pick != null || Players.All(p => p.Id != playerId)) return false;
        spectator.Pick = playerId;
        return true;
    }

    /// <summary>Picks one of the drawn faces; that also takes off an uploaded picture.</summary>
    public bool SetAvatar(Player player, int avatar)
    {
        if (avatar < 0 || avatar >= Avatars) return false;
        player.Avatar = avatar;
        player.Photo = null;
        return true;
    }

    public const int MaxPhotoBytes = 24_000;

    /// <summary>Wears an uploaded picture. The phone has already cropped and shrunk it; anything that is not a small JPEG is refused.</summary>
    public bool SetPhoto(Player player, byte[] jpeg)
    {
        if (jpeg.Length is < 4 or > MaxPhotoBytes || jpeg[0] != 0xFF || jpeg[1] != 0xD8) return false;
        player.Photo = jpeg;
        player.PhotoVersion++;
        return true;
    }

    /// <summary>Where a screen gets a player's picture from; null when they wear a drawn face.</summary>
    string? PhotoUrl(Player p) => p.Photo == null ? null : $"/avatar/{Code}/{p.Id}?v={p.PhotoVersion}";

    /// <summary>Wipes everybody's points in the menu, to start an evening afresh.</summary>
    public bool ClearScores()
    {
        if (Phase != Phases.Lobby) return false;
        Players.ForEach(p => p.Score = 0);
        return true;
    }

    /// <summary>Adds a bot under the first free "Bot N" name (a removed bot leaves its number free).</summary>
    public bool AddBot() =>
        Join($"Bot {Enumerable.Range(1, MaxPlayers).First(n => Players.All(p => p.Name != $"Bot {n}"))}", isBot: true).Player != null;

    /// <summary>Takes a player or a bot out of the room and returns them. Only in the menu: a game in progress counts on its players.</summary>
    public Player? Remove(string playerId)
    {
        if (Phase != Phases.Lobby || Players.FirstOrDefault(p => p.Id == playerId) is not { } player) return null;
        Players.Remove(player);
        return player;
    }

    public bool Configure(GameConfig config)
    {
        if (Phase != Phases.Lobby) return false;
        Config = Config with { Language = config.Language == "en" && english is { Count: > 0 } ? "en" : "hr" };
        var playlist = (config.Playlist ?? [])
            .Where(item => item != null && library.Any(r => r.Def.Id == item.Id))
            .Take(200)
            .Select(item =>
            {
                var game = library.First(r => r.Def.Id == item.Id);
                return new PlaylistItem(item.Id, Math.Clamp(item.Questions, 1, game.Type.MaxQuestions(game.Def)), Math.Clamp(item.Multiplier, 1, 3));
            })
            .ToList();
        Config = config with
        {
            Playlist = playlist,
            Language = Config.Language,
            GamesPerCategory = Math.Clamp(config.GamesPerCategory, 0, 20),
            Speed = Math.Clamp(config.Speed, 0, 2),
            Length = Math.Clamp(config.Length, 0, 2),
            Volume = Math.Clamp(config.Volume, 0, 100),
            Challenges = [.. (config.Challenges ?? []).Select(c => c?.Trim() ?? "").Where(c => c.Length is > 0 and <= 120).Take(30)],
        };
        return true;
    }

    /// <summary>The reflex mini-game: the first tap after the button opens wins; a tap before it is out.</summary>
    public bool Tap(Player player, DateTimeOffset now)
    {
        if (Phase != Phases.Scoreboard || miniAt is not { } at || miniWinner != null || miniOut.Contains(player.Id)) return false;
        if (now < at) miniOut.Add(player.Id);
        else
        {
            miniWinner = player;
            player.Score += MiniBonus;
        }
        return true;
    }

    /// <summary>A player picks a team in the menu (0 to 3), or leaves it with anything else.</summary>
    public bool SetTeam(Player player, int team)
    {
        if (Phase != Phases.Lobby) return false;
        player.Team = team is >= 0 and < 4 ? team : null;
        return true;
    }

    /// <summary>Why a game in pairs cannot start yet, or null when the teams are fine.</summary>
    string? TeamsProblem()
    {
        if (Players.Where(p => p.Team == null).ToList() is { Count: > 0 } free)
            return $"Tim još nije odabrao: {string.Join(", ", free.Select(p => p.Name))}";
        var teams = Players.GroupBy(p => p.Team).ToList();
        if (teams.Count < 2) return "Trebaju barem dva tima";
        return teams.FirstOrDefault(t => t.Count() < 2) is { } alone ? $"{alone.First().TeamName} ima samo jednog igrača" : null;
    }

    string? Problem(Round game) =>
        Players.Count < game.Type.MinPlayers ? $"Treba barem {game.Type.MinPlayers} igrača"
        : game.Def.IsPairs ? TeamsProblem()
        : null;

    /// <summary>How many questions a game gets tonight: what was asked for, stretched by the "length" setting.</summary>
    int QuestionsIn(Round game, int wanted) => Math.Clamp((int)Math.Round(wanted * LengthFactor[Config.Length]), 1, game.Type.MaxQuestions(game.Def));

    /// <summary>
    /// Roughly how long one question takes with the reveal, for the "about N minutes" in the menu.
    /// ponytail: a guess from the clock alone; games where everybody's entry gets its own turn are counted per player.
    /// </summary>
    int QuestionSeconds(Round game) =>
        (int)(game.Def.TimeLimitSeconds * SpeedFactor[Config.Speed] * (game.Type is GuessEachRound ? 1 + 0.6 * Math.Max(Players.Count, 3) : 1.2)) + 20;

    static int DefaultQuestions(Round game) => Math.Clamp(game.Def.DefaultQuestions ?? 5, 1, game.Type.MaxQuestions(game.Def));

    static List<PlaylistItem> Recommended(IReadOnlyList<Round> library, IReadOnlyList<string>? ids)
    {
        var games = (ids ?? []).Select(id => library.FirstOrDefault(r => r.Def.Id == id)).OfType<Round>().ToList();
        if (games.Count == 0) games = [.. library.Where(r => r.Def.IsQuiz)];
        return [.. games.Select(game => new PlaylistItem(game.Def.Id, DefaultQuestions(game)))];
    }

    // ---- host intents ----

    /// <summary>Starts the quiz as set up in the settings.</summary>
    public bool Start(DateTimeOffset now) => Begin(Config.Playlist ?? [], false, now);

    /// <summary>Questions in every game of the party being played, when the host set that; 0 leaves each game its own length.</summary>
    int roundsEach;

    /// <summary>Starts what was picked in the menu: one game, or several (party mode) with points carried through.</summary>
    public bool Play(IReadOnlyList<string> ids, DateTimeOffset now, int rounds = 0)
    {
        var games = (ids ?? []).Distinct().Take(30).SelectMany(id => library.Where(g => g.Def.Id == id && !g.Def.IsFinale)).ToList();
        var playlist = games.Select(g => new PlaylistItem(g.Def.Id, DefaultQuestions(g))).ToList();
        // A party closes with the quick-fire finale, for double points.
        if (games.Count > 1 && Config.Finale && library.FirstOrDefault(g => g.Def.IsFinale) is { } finale)
            playlist.Add(new PlaylistItem(finale.Def.Id, DefaultQuestions(finale), 2));
        return Begin(playlist, games.Count == 1, now, rounds);
    }

    /// <summary>Why a party cannot start right now (a party in teams needs everybody in a team), or null.</summary>
    string? PartyProblem => Config.Teams ? TeamsProblem() : null;

    /// <summary>A party starts everybody from zero; a single game adds to the points already on the board.</summary>
    bool Begin(List<PlaylistItem> playlist, bool oneGame, DateTimeOffset now, int each = 0)
    {
        if (Phase != Phases.Lobby || Players.Count == 0 || playlist.Count == 0) return false;
        if (playlist.Any(item => Problem(Game(item.Id)) != null)) return false;
        if (!oneGame && PartyProblem != null) return false;
        roundsEach = Math.Clamp(each, 0, 20);
        tallies.Clear();
        highlights.Clear();
        picks = 0;
        miniAt = null;
        playing = playlist;
        single = oneGame;
        if (!single) Players.ForEach(p => p.Score = 0);
        Players.ForEach(p => p.Streak = 0);
        challenge = null;
        rounds.Clear();
        categories.Clear();
        categories.AddRange(playlist.Select(item => item.Id).Distinct());
        categoryCount = categories.Count;
        foreach (var player in Players)
        {
            player.Jokers.Clear();
            if (Config.Jokers) player.Jokers.UnionWith([Fifty, Double, Steal]);
        }
        BeginCategory(now);
        return true;
    }

    /// <summary>"Dalje" on the leader's phone, so nobody has to walk to the laptop. Only where the game waits for the host.</summary>
    public bool PlayerNext(Player player, DateTimeOffset now)
    {
        if (player != Leader || Deadline != null || Phase == Phases.FinalResults) return false;
        return Phase == Phases.Lobby ? Start(now) : Next(now);
    }

    /// <summary>The leader picks from the menu on the phone.</summary>
    public bool PlayerPlay(Player player, IReadOnlyList<string> ids, DateTimeOffset now) => player == Leader && Play(ids, now);

    /// <summary>Picks tonight's questions: unused ones first, random, but kept in file order.</summary>
    List<QuestionDef> Sample(RoundDef def, int count)
    {
        string Key(QuestionDef q) => $"{def.Id}/{q.Id}";
        // Everything in this game has been asked: start it over.
        if (def.Questions.All(q => usedQuestions.Contains(Key(q)))) usedQuestions.ExceptWith(def.Questions.Select(Key));
        var picked = def.Questions
            .OrderBy(q => usedQuestions.Contains(Key(q)))
            .ThenBy(_ => rng.Next())
            .Take(count)
            .OrderBy(q => def.Questions.IndexOf(q))
            .ToList();
        usedQuestions.UnionWith(picked.Select(Key));
        return picked;
    }

    public bool Next(DateTimeOffset now)
    {
        if (Paused) return false;
        switch (Phase)
        {
            case Phases.Lobby:
                return false; // StartGame is its own intent
            case Phases.RoundPick:
                ResolvePick(0, now);
                break;
            case Phases.RoundIntro:
                BeginQuestion(now);
                break;
            case Phases.Wager:
                EnterStep(0, now);
                break;
            case Phases.Reveal:
                AfterQuestion(now);
                break;
            case Phases.Scoreboard:
                Advance(now);
                break;
            case Phases.FinalResults: // new game, same room and players
                Reset();
                break;
            default: // module step: host ends it (early if it is timed)
                EndStep(now);
                break;
        }
        return true;
    }

    /// <summary>From the final table: the same party once more, with new questions and everybody back at zero.</summary>
    public bool Again(DateTimeOffset now)
    {
        if (Phase != Phases.FinalResults) return false;
        var (games, each) = (playing, roundsEach);
        ToMenu();
        return Begin(games, false, now, each);
    }

    /// <summary>Abandons the game at any point, paused or not, and returns to the lobby: same room and players, scores back to zero.</summary>
    public bool Reset()
    {
        if (Phase == Phases.Lobby) return false;
        Players.ForEach(p => p.Score = 0);
        ToMenu();
        return true;
    }

    /// <summary>Back to the main menu with the points as they stand.</summary>
    void ToMenu()
    {
        StopTimer();
        activeJokers.Clear();
        wagers.Clear();
        bets.Clear();
        steals.Clear();
        gains = null;
        ctx = null;
        Phase = Phases.Lobby;
    }

    /// <summary>Drops the current question without awarding points.</summary>
    public bool Skip(DateTimeOffset now)
    {
        if (!InModuleStep && Phase != Phases.Wager) return false;
        foreach (var (playerId, jokers) in activeJokers) // unused jokers go back
            Players.FirstOrDefault(p => p.Id == playerId)?.Jokers.UnionWith(jokers);
        activeJokers.Clear();
        bets.Clear();
        steals.Clear();
        AfterQuestion(now);
        return true;
    }

    public bool TogglePause(DateTimeOffset now)
    {
        if (Deadline is not { } deadline) return false;
        if (pausedAt is { } at)
        {
            var pausedFor = now - at;
            Deadline = deadline + pausedFor;
            for (var i = 0; i < botPlan.Count; i++) botPlan[i] = (botPlan[i].At + pausedFor, botPlan[i].Bot);
            pausedAt = null;
        }
        else pausedAt = now;
        return true;
    }

    public bool AdjustScore(string playerId, int delta)
    {
        if (Players.FirstOrDefault(p => p.Id == playerId) is not { } player) return false;
        player.Score += delta;
        return true;
    }

    /// <summary>A click on the host screen that the current game understands (accept an answer, merge two…).</summary>
    public bool HostAction(JsonElement action)
    {
        if (ctx == null || (!InModuleStep && Phase != Phases.Reveal) || !Current.Type.HostAction(ctx, action)) return false;
        if (Phase == Phases.Reveal) ApplyGains();
        return true;
    }

    // ---- player intents ----

    /// <summary>Returns null when the answer is accepted, otherwise the reason to show on the phone.</summary>
    public string? Submit(Player player, JsonElement value, DateTimeOffset now)
    {
        if (Deadline is not { } deadline || Paused || now >= deadline) return "Vrijeme je isteklo.";
        if (InputFor(player) is not { } spec) return "Sad nije tvoj red.";
        if (spec.Disabled != null && value.AsInt() is { } disabled && spec.Disabled.Contains(disabled)) return Invalid;

        if (Phase == Phases.RoundPick)
        {
            if (value.AsIndex(offers.Count) is not { } offer) return Invalid;
            if (!voting) ResolvePick(offer, now);
            else
            {
                if (pickVotes.ContainsKey(player.Id)) return AlreadySent;
                pickVotes[player.Id] = offer;
                if (Players.Where(p => p.Connected).All(p => pickVotes.ContainsKey(p.Id))) ResolvePick(0, now);
            }
            return null;
        }
        if (Phase == Phases.Wager)
        {
            if (wagers.ContainsKey(player.Id)) return AlreadySent;
            if (value.AsInt() is not { } wager || wager < 0 || wager > MaxWager(player)) return Invalid;
            wagers[player.Id] = wager;
            if (Players.Where(p => p.Connected && MaxWager(p) > 0).All(p => wagers.ContainsKey(p.Id))) EnterStep(0, now);
            return null;
        }

        var type = Current.Type;
        var step = steps[stepIndex];
        if (!ctx!.Submissions.TryGetValue(step.Key, out var answers)) ctx.Submissions[step.Key] = answers = [];
        if (!step.Multi && answers.ContainsKey(player.Id)) return AlreadySent;
        if (type.Reject(ctx, player, value) is { } reason) return reason;
        if (step.Multi) return null; // the module keeps its own record and the step runs until time is up

        answers[player.Id] = new Submission(value.Clone(), (deadline - now) / stepDuration);
        if (Players.Where(p => p.Connected && type.Input(ctx, p) is { Passive: false }).All(p => answers.ContainsKey(p.Id)))
            EndStep(now);
        return null;
    }

    /// <summary>Plays a superpower on this question. "Krađa" takes a fixed amount from the chosen player (the leader when none is named).</summary>
    public bool UseJoker(Player player, string kind, string? targetId = null)
    {
        if (!Config.Jokers || !InModuleStep || Deadline == null || Paused || !player.Jokers.Contains(kind)) return false;
        if (Current.Type.Input(ctx!, player) is not { Passive: false } || Answered(player)) return false;
        if (kind == Fifty && Current.Type.WrongOptions(ctx!) == null) return false;
        if (kind == Steal)
        {
            var victim = Players.FirstOrDefault(p => p.Id == targetId) ?? Players.Where(p => p != player).MaxBy(p => p.Score);
            if (victim == null || victim == player) return false;
            steals[player.Id] = victim.Id;
        }
        player.Jokers.Remove(kind);
        if (!activeJokers.TryGetValue(player.Id, out var active)) activeJokers[player.Id] = active = [];
        active.Add(kind);
        return true;
    }

    /// <summary>A bet that another player gets this question right, or wrong. One per question, placed while the clock runs.</summary>
    public bool Bet(Player player, string targetId, bool right)
    {
        if (!Config.Jokers || !InModuleStep || Deadline == null || Paused || bets.ContainsKey(player.Id)) return false;
        if (Players.FirstOrDefault(p => p.Id == targetId) is not { } target || target == player) return false;
        if (Current.Type.Input(ctx!, target) is not { Passive: false }) return false; // only on somebody who is answering
        bets[player.Id] = (targetId, right, BetPays(target, right));
        return true;
    }

    /// <summary>
    /// What a won bet pays, by where the target stands: "right" on the leader is the safe bet and pays least,
    /// "right" on last place pays most, and the other way round for "wrong".
    /// </summary>
    int BetPays(Player target, bool right)
    {
        var standing = Players.OrderByDescending(p => p.Score).ThenBy(Players.IndexOf).ToList().IndexOf(target);
        var share = Players.Count > 1 ? (double)standing / (Players.Count - 1) : 0; // 0 = leader, 1 = last
        return (int)Math.Round((BetLow + (BetHigh - BetLow) * (right ? share : 1 - share)) / 50) * 50;
    }

    /// <summary>Buys back a used superpower with points, between questions.</summary>
    public bool Buy(Player player, string kind)
    {
        if (!ShopOpen || !Prices.TryGetValue(kind, out var price) || player.Jokers.Contains(kind) || player.Score < price) return false;
        player.Score -= price;
        player.Jokers.Add(kind);
        return true;
    }

    bool ShopOpen => Config.Jokers && Phase is Phases.Reveal or Phases.Scoreboard or Phases.RoundIntro or Phases.RoundPick;

    /// <summary>A batch of drawing points from the player who is drawing. Returns whether to relay it to the TV.</summary>
    public bool Stroke(Player player, JsonElement stroke)
    {
        if (!InModuleStep || Paused || Current.Type.Input(ctx!, player)?.Type != "draw") return false;
        // One shared drawing, except where everybody draws their own.
        var strokes = ctx!.Once(Current.Type is GalleryRound ? GalleryRound.StrokesKey(player) : "strokes", () => new List<JsonElement>());
        if (strokes.Count >= MaxStrokes) return false;
        strokes.Add(stroke.Clone());
        return true;
    }

    // ---- clock ----

    /// <summary>Plays due bot answers and ends the step when its time is up. Returns whether anything changed.</summary>
    public bool Tick(DateTimeOffset now)
    {
        if (Deadline is not { } deadline || Paused) return false;
        var changed = false;
        foreach (var (_, bot) in botPlan.Where(b => b.At <= now).ToList())
        {
            if (Deadline != deadline) break; // a bot's answer ended the step
            botPlan.RemoveAll(b => b.Bot == bot);
            if (InputFor(bot) is not { } spec) continue;
            var answer = (InModuleStep ? Current.Type.BotAnswer(ctx!, bot, rng) : null) ?? RandomAnswer(spec);
            if (answer is { } value) changed |= Submit(bot, value, now) == null;
        }
        if (Deadline == deadline && now >= deadline)
        {
            if (Phase == Phases.RoundPick) Next(now);
            else if (Phase == Phases.Wager) EnterStep(0, now);
            else EndStep(now);
            changed = true;
        }
        return changed;
    }

    // ---- transitions ----

    void BeginCategory(DateTimeOffset now)
    {
        categoryBase = Players.ToDictionary(p => p.Id, p => p.Score);
        // The finale is never on offer: it waits for the end.
        var open = Enumerable.Range(0, categories.Count).Where(i => !Game(categories[i]).Def.IsFinale).ToList();
        if (rounds.Count > 0 && open.Count >= 2)
        {
            // Whoever is last picks the next game from up to four of those still to come; every other time everybody
            // votes between three instead. The first game is the first one picked in the menu.
            voting = Config.VoteNext && Players.Count > 2 && picks++ % 2 == 1;
            pickVotes.Clear();
            picker = voting ? null : Players.OrderBy(p => !p.Connected).ThenBy(p => p.Score).ThenByDescending(p => Players.IndexOf(p)).First();
            offers = [.. open.OrderBy(_ => rng.Next()).Take(voting ? 3 : 4).Order()];
            Phase = Phases.RoundPick;
            StartTimer(TimeSpan.FromSeconds(PickSeconds), now);
        }
        else EnterCategory(0, now);
    }

    void ResolvePick(int offer, DateTimeOffset now)
    {
        if (voting)
        {
            // The offer with most votes; a tie is drawn, and with no votes at all the first offer is played.
            var counts = pickVotes.Values.GroupBy(v => v).ToDictionary(g => g.Key, g => g.Count());
            var best = counts.Where(c => c.Value == counts.Values.Max()).Select(c => c.Key).Order().ToList();
            offer = best.Count == 0 ? 0 : best.Count == 1 ? best[0] : best[rng.Next(best.Count)];
        }
        EnterCategory(offers[offer], now, voting ? null : picker);
    }

    const double BoostLow = 1.2, BoostHigh = 2;

    /// <summary>
    /// What the picker's points are multiplied by: 1.2 for the second game of the evening, rising evenly to 2 for the
    /// last game that is picked. Early on a doubling would decide too much; late it is the way back in.
    /// </summary>
    double BoostNow()
    {
        var lastPick = playing.Count(item => !Game(item.Id).Def.IsFinale) - 2; // games played before the last pick
        var share = lastPick <= 1 ? 0 : Math.Clamp((rounds.Count - 1) / (double)(lastPick - 1), 0, 1);
        return Math.Round(BoostLow + (BoostHigh - BoostLow) * share, 1);
    }

    /// <summary>Lines up the next game and shows its intro. Whoever picked it from last place plays it for more points.</summary>
    void EnterCategory(int index, DateTimeOffset now, Player? pickedBy = null)
    {
        var name = categories[index];
        categories.RemoveAt(index);

        var items = playing.Where(item => item.Id == name).Take(1).ToList();
        roundIndex = rounds.Count;
        questionIndex = 0;
        foreach (var item in items)
        {
            var game = Game(item.Id);
            var count = roundsEach > 0 && !game.Def.IsFinale ? Math.Clamp(roundsEach, 1, game.Type.MaxQuestions(game.Def)) : QuestionsIn(game, item.Questions);
            rounds.Add(new ActiveRound(game, game.Def with { Questions = Sample(game.Def, count) }, item.Multiplier) { Booster = pickedBy?.Id, Boost = pickedBy == null ? 1 : BoostNow() });
        }

        StopTimer();
        Phase = Phases.RoundIntro;
    }

    /// <summary>Where a finished (or skipped) question leads: the scoreboard comes only at the end of a category.</summary>
    void AfterQuestion(DateTimeOffset now)
    {
        StopTimer();
        if (Phase == Phases.Reveal) // the question counted: streaks move on
        {
            if (streakHits != null)
                foreach (var player in Players) player.Streak = streakHits.Contains(player.Id) ? player.Streak + 1 : 0;
            Count();
        }
        if (IsLastQuestion && !Config.Scores) ToMenu(); // played for fun: straight back to the menu
        else if (IsLastQuestion && !single)
        {
            Phase = Phases.FinalResults;
            Finished = new PartyResult(TeamParty
                ? [.. TeamTable().Select(t => ($"{t.Name} ({string.Join(", ", t.Members)})", t.Score))]
                : [.. Players.OrderByDescending(p => p.Score).Select(p => (p.Name, p.Score))]);
        }
        else if (IsLastInCategory && Config.Scores)
        {
            Phase = Phases.Scoreboard;
            // In a party, last place draws a challenge for the next game.
            var last = Players.Where(p => p.Connected).OrderBy(p => p.Score).ThenByDescending(Players.IndexOf).FirstOrDefault();
            IReadOnlyList<string> dares = Config.Challenges is { Count: > 0 } own ? own : Challenges;
            challenge = !single && last != null && Players.Count > 1 ? (last, dares[rng.Next(dares.Count)]) : null;
            // While the table is up, a reflex mini-game on the phones: the button opens after a few seconds.
            miniAt = Config.Mini && !single && Players.Count > 1 ? now + TimeSpan.FromSeconds(4 + Random.Shared.NextDouble() * 5) : null;
            miniWinner = null;
            miniOut.Clear();
        }
        else Advance(now);
    }

    /// <summary>Adds the question just played to everybody's tally for the awards.</summary>
    void Count()
    {
        if (ctx == null || gains == null) return;
        if (Current.Type.Highlight(ctx) is { } highlight) highlights.Add(highlight);
        // Fastest: whoever scored with most of the clock left.
        double Left(string id) => ctx.Submissions.Values.Where(s => s.ContainsKey(id)).Select(s => s[id].RemainingFraction).DefaultIfEmpty(0).Max();
        var fastest = hits.OrderByDescending(Left).FirstOrDefault();
        foreach (var player in Players)
        {
            if (!tallies.TryGetValue(player.Id, out var tally)) tallies[player.Id] = tally = new Tally();
            if (player.Id == fastest && Left(player.Id) > 0) tally.First++;
            tally.BestStreak = Math.Max(tally.BestStreak, player.Streak);
            if (bets.ContainsKey(player.Id)) tally.Bets++;
            if (steals.ContainsKey(player.Id) && activeJokers.GetValueOrDefault(player.Id)?.Contains(Steal) == true) tally.Stolen += scoring.StealAmount;
            tally.BestGain = Math.Max(tally.BestGain, gains.GetValueOrDefault(player.Id));
        }
    }

    /// <summary>The funny titles handed out with the final table: one per category, to whoever leads it.</summary>
    List<object> Awards()
    {
        (string Title, Func<Tally, int> Value, int AtLeast, Func<int, string> Text)[] kinds =
        [
            ("Najbrži prst", t => t.First, 1, n => $"prvi do bodova {n} puta"),
            ("Vruća ruka", t => t.BestStreak, 3, n => $"niz od {n} pitanja s bodovima"),
            ("Kockar večeri", t => t.Bets, 1, n => $"oklada: {n}"),
            ("Lopov večeri", t => t.Stolen, 1, n => $"ukradeno bodova: {n}"),
            ("Udar večeri", t => t.BestGain, 1, n => $"{n} bodova na jednom pitanju"),
        ];
        var result = new List<object>();
        foreach (var (title, value, atLeast, text) in kinds)
        {
            var best = Players.Where(p => tallies.ContainsKey(p.Id)).MaxBy(p => value(tallies[p.Id]));
            if (best != null && value(tallies[best.Id]) >= atLeast)
                result.Add(new { Title = title, Player = best.Name, best.Color, Text = text(value(tallies[best.Id])) });
        }
        return result;
    }

    /// <summary>The teams of a party in teams, best first. A team's points are the average of its players, so sizes do not matter.</summary>
    List<(int Team, string Name, int Score, List<string> Members)> TeamTable() =>
        [.. Players.Where(p => p.Team != null).GroupBy(p => p.Team!.Value)
            .Select(g => (g.Key, g.First().TeamName, (int)Math.Round(g.Average(p => p.Score)), g.Select(p => p.Name).ToList()))
            .OrderByDescending(t => t.Item3)];

    void BeginQuestion(DateTimeOffset now)
    {
        var round = Current;
        ctx = new QuestionContext
        {
            Round = round.Def,
            Pool = round.Source.Def.Questions,
            Question = round.Def.Questions[questionIndex],
            QuestionIndex = questionIndex,
            QuestionCount = round.Def.Questions.Count,
            Players = Players,
            Scoring = scoring,
            Seed = rng.Next(),
            RoundState = round.State,
        };
        gains = null;
        activeJokers.Clear();
        wagers.Clear();
        bets.Clear();
        steals.Clear();
        Audience.ForEach(s => s.Pick = null);
        steps = round.Type.Steps(ctx);

        if (steps.Count == 0) Reveal(); // nothing to play (e.g. a duel without two players)
        else if (Config.FinalWager && IsLastQuestion && Players.Any(p => MaxWager(p) > 0))
        {
            Phase = Phases.Wager;
            StartTimer(TimeSpan.FromSeconds(WagerSeconds), now);
        }
        else EnterStep(0, now);
    }

    void EnterStep(int index, DateTimeOffset now)
    {
        stepIndex = index;
        Phase = ctx!.Step = steps[index].Key;
        if (steps[index].Seconds > 0) StartTimer(TimeSpan.FromSeconds(steps[index].Seconds * SpeedFactor[Config.Speed]), now);
        else StopTimer();
    }

    void EndStep(DateTimeOffset now)
    {
        steps = Current.Type.Steps(ctx!); // later steps may depend on what was just submitted
        if (stepIndex + 1 < steps.Count) EnterStep(stepIndex + 1, now);
        else Reveal();
    }

    void Reveal()
    {
        StopTimer();
        Phase = ctx!.Step = Phases.Reveal;
        ctx.Revealed = true;
        ApplyGains();
        foreach (var spectator in Audience.Where(s => s.Pick != null && gains!.GetValueOrDefault(s.Pick!) > 0))
            spectator.Score += scoring.AudiencePick;
    }

    void Advance(DateTimeOffset now)
    {
        StopTimer();
        miniAt = null;
        gains = null;
        ctx = null;
        if (questionIndex + 1 < Current.Def.Questions.Count)
        {
            questionIndex++;
            BeginQuestion(now);
        }
        else if (roundIndex + 1 < rounds.Count)
        {
            roundIndex++;
            questionIndex = 0;
            Phase = Phases.RoundIntro;
        }
        else if (categories.Count > 0) BeginCategory(now);
        else if (single) ToMenu(); // one game from the menu: its table was the end
        else Phase = Phases.FinalResults;
    }

    void StartTimer(TimeSpan duration, DateTimeOffset now)
    {
        stepDuration = duration;
        Deadline = now + duration;
        pausedAt = null;
        botPlan.Clear();
        foreach (var bot in Players.Where(p => p.IsBot && InputFor(p) is { Passive: false }))
        {
            // Somewhere in the step, but never more than a few seconds in, so testing long steps stays quick.
            var share = rng.NextDouble();
            var delay = TimeSpan.FromSeconds(Math.Min(duration.TotalSeconds * (0.1 + 0.7 * share), 2 + 6 * share));
            botPlan.Add((now + delay, bot));
        }
    }

    void StopTimer()
    {
        Deadline = null;
        pausedAt = null;
        botPlan.Clear();
    }

    // ---- scoring ----

    /// <summary>(Re)computes this question's points and applies them. Safe to call again after a host correction.</summary>
    void ApplyGains()
    {
        if (gains != null)
            foreach (var player in Players) player.Score -= gains.GetValueOrDefault(player.Id);
        gains = ComputeGains();
        foreach (var player in Players) player.Score += gains.GetValueOrDefault(player.Id);
    }

    Dictionary<string, int> ComputeGains()
    {
        var raw = Current.Type.Score(ctx!);
        hits = [.. raw.Where(g => g.Value > 0).Select(g => g.Key)];
        // The streak asks for a right answer, not just for points: half an order put right does not keep it going.
        streakHits = Current.Type.Streaks
            ? [.. Players.Where(p => hits.Contains(p.Id) && Current.Type.IsCorrect(ctx!, p, raw.GetValueOrDefault(p.Id))).Select(p => p.Id)]
            : null;
        var result = raw.ToDictionary(g => g.Key, g => Math.Min(g.Value, scoring.MaxPerQuestion) * Current.Multiplier);

        // From the third question in a row a player scores on, each one brings a bonus.
        foreach (var player in Players.Where(p => streakHits?.Contains(p.Id) == true && p.Streak >= 2))
            result[player.Id] += scoring.StreakBonus;

        // Whoever picked this game from last place plays it for more points.
        if (Current.Booster is { } booster && result.GetValueOrDefault(booster) > 0) result[booster] = (int)Math.Round(result[booster] * Current.Boost);

        foreach (var (playerId, jokers) in activeJokers.Where(j => j.Value.Contains(Double)))
            result[playerId] = result.GetValueOrDefault(playerId) * 2;

        // Steal: a fixed amount moves from the chosen player to the thief.
        foreach (var (thiefId, victimId) in steals.Where(s => activeJokers.GetValueOrDefault(s.Key)?.Contains(Steal) == true))
        {
            result[victimId] = result.GetValueOrDefault(victimId) - scoring.StealAmount;
            result[thiefId] = result.GetValueOrDefault(thiefId) + scoring.StealAmount;
        }

        foreach (var (bettorId, (targetId, right, win)) in bets)
            if (Players.FirstOrDefault(p => p.Id == targetId) is { } target)
                result[bettorId] = result.GetValueOrDefault(bettorId)
                    + (Current.Type.IsCorrect(ctx!, target, raw.GetValueOrDefault(targetId)) == right ? win : -BetStake);

        foreach (var (playerId, wager) in wagers)
            if (Players.FirstOrDefault(p => p.Id == playerId) is { } player)
                result[playerId] = result.GetValueOrDefault(playerId)
                    + (Current.Type.IsCorrect(ctx!, player, raw.GetValueOrDefault(playerId)) ? wager : -wager);
        return result;
    }

    int MaxWager(Player player) => (int)(Math.Max(0, player.Score) * scoring.WagerMaxFraction) / WagerStep * WagerStep;

    // ---- inputs ----

    /// <summary>What a player's phone should ask for right now, including the core's own steps and jokers.</summary>
    InputSpec? InputFor(Player player)
    {
        if (Phase == Phases.RoundPick)
            return voting || player == picker
                ? new InputSpec("vote") { Options = [.. offers.Select(i => Game(categories[i]).Def.Title)], Label = voting ? "Glasaj za sljedeću igru" : "Zadnji si: izaberi sljedeću igru" }
                : null;
        if (Phase == Phases.Wager)
            return MaxWager(player) > 0
                ? new InputSpec("slider") { Min = 0, Max = MaxWager(player), StepSize = WagerStep, Unit = "bodova", Label = "Koliko ulažeš?" }
                : null;
        if (!InModuleStep || Current.Type.Input(ctx!, player) is not { } spec) return null;

        if (activeJokers.GetValueOrDefault(player.Id)?.Contains(Fifty) == true && Current.Type.WrongOptions(ctx!) is { } wrong)
        {
            var playerRng = new Random(ctx!.Seed ^ Players.IndexOf(player));
            spec = spec with { Disabled = [.. wrong.OrderBy(_ => playerRng.Next()).Take(2)] };
        }
        return spec;
    }

    bool Answered(Player player) =>
        Phase == Phases.Wager ? wagers.ContainsKey(player.Id)
        : Phase == Phases.RoundPick ? pickVotes.ContainsKey(player.Id)
        : InModuleStep && !steps[stepIndex].Multi && ctx!.For(Phase).ContainsKey(player.Id);

    JsonElement? RandomAnswer(InputSpec spec)
    {
        object? answer = spec.Type switch
        {
            "choice" or "vote" => Enumerable.Range(0, spec.Options!.Count).Where(i => spec.Disabled?.Contains(i) != true).OrderBy(_ => rng.Next()).First(),
            "text" => $"Bot kaže {rng.Next(100)}",
            "number" => rng.Next(1, 100),
            "slider" => spec.Min!.Value + (spec.StepSize ?? 1) * rng.Next((int)((spec.Max!.Value - spec.Min.Value) / (spec.StepSize ?? 1)) + 1),
            "truths" => new { statements = new[] { "Bio sam na Mjesecu", "Volim pizzu", "Imam tri mačke" }, lie = rng.Next(3) },
            "map" => new
            {
                lng = (spec.Bounds?[0] ?? -180) + rng.NextDouble() * ((spec.Bounds?[2] ?? 180) - (spec.Bounds?[0] ?? -180)),
                lat = (spec.Bounds?[1] ?? -60) + rng.NextDouble() * ((spec.Bounds?[3] ?? 75) - (spec.Bounds?[1] ?? -60)),
            },
            _ => null,
        };
        return answer == null ? null : JsonSerializer.SerializeToElement(answer);
    }

    // ---- views ----

    HostQuestion? HostQuestionNow() => Phase switch
    {
        Phases.RoundPick => new HostQuestion
        {
            Title = voting ? "Glasanje" : "Zadnji bira",
            Prompt = voting ? "Svi glasaju za sljedeću igru" : $"{picker!.Name} bira sljedeću igru",
            Options = [.. offers.Select((i, offer) => new OptionView(Game(categories[i]).Def.Title, Note: Game(categories[i]).Def.Group,
                Players: [.. pickVotes.Where(v => v.Value == offer).Select(v => v.Key)]))],
        },
        Phases.Wager => new HostQuestion
        {
            Title = "Finale s ulogom",
            Prompt = "Zadnje pitanje! Uloži do pola svojih bodova.",
            Note = "Točan odgovor udvostručuje ulog, a krivi ga odnosi.",
        },
        _ => InModuleStep || Phase == Phases.Reveal ? Current.Type.HostView(ctx!) : null,
    };

    /// <summary>
    /// Full state for the TV (me == null) or for one phone. Everything is materialized so it can be
    /// serialized after the room lock is released. Answers are only included once the module reveals them.
    /// </summary>
    public object Snapshot(DateTimeOffset now, Player? me = null)
    {
        var inGame = Phase is not (Phases.Lobby or Phases.FinalResults);
        var leader = Leader;
        var serverNow = now.ToUnixTimeMilliseconds();

        return new
        {
            Role = me == null ? "host" : "player",
            Lang = Config.Language,
            Code,
            Phase,
            Paused,
            ServerNow = serverNow,
            // While paused the deadline keeps its distance from ServerNow, so clients show a frozen countdown.
            Deadline = Deadline is { } deadline ? serverNow + (long)(deadline - (pausedAt ?? now)).TotalMilliseconds : (long?)null,
            DurationMs = Deadline != null ? (long)stepDuration.TotalMilliseconds : (long?)null,
            Players = Players.Select(p =>
            {
                var answered = Answered(p);
                return new
                {
                    p.Id,
                    p.Name,
                    p.Color,
                    p.Score,
                    p.Connected,
                    p.IsBot,
                    Answered = answered,
                    // Somebody the game is waiting for; players with nothing to do in this step are neither.
                    Waiting = Deadline != null && !answered && InputFor(p) is { Passive: false },
                    // At Reveal: points from this question. On the boards: points from the whole game.
                    Gain = Phase is Phases.Scoreboard or Phases.FinalResults ? p.Score - categoryBase.GetValueOrDefault(p.Id)
                        : Phase == Phases.Reveal && gains != null ? gains.GetValueOrDefault(p.Id)
                        : (int?)null,
                    Leader = p == leader,
                    p.Team,
                    p.Avatar,
                    Photo = PhotoUrl(p),
                    // Questions in a row with points; at the reveal it already counts the question just played.
                    Streak = Phase == Phases.Reveal && streakHits != null ? (streakHits.Contains(p.Id) ? p.Streak + 1 : 0) : p.Streak,
                    // Spectators cheering for this player on this question.
                    Fans = Audience.Count(s => s.Pick == p.Id),
                    // Superpowers played on this question, shown as badges on the TV; a bet counts as one.
                    Jokers = (activeJokers.GetValueOrDefault(p.Id) ?? []).Concat(bets.ContainsKey(p.Id) ? ["bet"] : []).ToList(),
                };
            }).ToList(),
            Round = inGame
                ? new
                {
                    Index = roundIndex,
                    Current.Def.Id,
                    Category = Current.Def.Group,
                    CategoryIndex = categoryCount - categories.Count - 1,
                    CategoryCount = categoryCount,
                    // Where tonight is: this is game GameIndex + 1 of GameCount.
                    GameIndex = categoryCount - categories.Count - 1,
                    GameCount = categoryCount,
                    Current.Def.Title,
                    Current.Def.Intro,
                    Current.Multiplier,
                    // Who picked this game from last place and plays it for double points.
                    Booster = Players.FirstOrDefault(p => p.Id == Current.Booster)?.Name,
                    Current.Boost,
                    QuestionIndex = questionIndex,
                    QuestionCount = Current.Def.Questions.Count,
                    // The TV preloads these during the intro, before any timer starts.
                    Images = me == null ? Current.Def.Questions.Select(q => q.Image).OfType<string>().ToList() : null,
                }
                : null,
            Question = me == null ? HostQuestionNow() : null,
            Lobby = me == null && Phase == Phases.Lobby
                ? new
                {
                    Library = library.Where(g => g.Def.IsQuiz).Select(g => new { g.Def.Id, g.Def.Title, Category = g.Def.CategoryName, Max = g.Type.MaxQuestions(g.Def), Default = DefaultQuestions(g) }).ToList(),
                    Config,
                    Recommended = Recommended(library, recommended),
                    Hall,
                    PartyProblem,
                }
                : null,
            // The main menu, for the TV and for the leader's phone. Games that need more players than are in the room are
            // left out; an empty room shows them all, to look around (none of them starts without players).
            // Problem: why a game that is listed cannot start right now (teams not chosen yet).
            Menu = Phase == Phases.Lobby && (me == null || me == leader)
                // Every game is its own card. The party shelves come first, then the quiz categories by name.
                ? library.Where(g => !g.Def.IsFinale && (Players.Count == 0 || Players.Count >= g.Type.MinPlayers)).OrderBy(g => g.Def.IsQuiz).ThenBy(g => g.Def.IsPairs).ThenBy(g => g.Def.IsQuiz ? g.Def.Group : "", StringComparer.CurrentCulture)
                    .Select(g => new { g.Def.Id, g.Def.Title, g.Def.Intro, Mode = g.Def.Mode ?? Quiz, g.Def.Group, Problem = Players.Count == 0 ? null : Problem(g), Questions = QuestionsIn(g, DefaultQuestions(g)), QuestionSeconds = QuestionSeconds(g) })
                    .ToList()
                : null,
            // What last place has to do in the next game (with the table, in a party).
            Challenge = Phase == Phases.Scoreboard && challenge is { } dare ? new { Player = dare.Player.Name, dare.Text, Mine = me == dare.Player } : null,
            Audience = Audience.Count(s => s.ConnectionId != null),
            Single = single,
            Config.Music,
            // The reflex mini-game during the table. OpenAt is on the server's clock, like Deadline.
            Mini = Phase == Phases.Scoreboard && miniAt is { } opens
                ? new { OpenAt = serverNow + (long)(opens - now).TotalMilliseconds, Winner = miniWinner?.Name, Out = me != null && miniOut.Contains(me.Id), Bonus = MiniBonus }
                : null,
            Awards = Phase == Phases.FinalResults ? Awards() : null,
            Highlights = me == null && Phase == Phases.FinalResults ? highlights.OrderByDescending(h => h.Votes).Take(4).ToList() : null,
            // A party in teams: the team table, best first.
            Teams = TeamParty && Phase != Phases.Lobby ? TeamTable().Select(t => new { t.Team, t.Name, t.Score, t.Members }).ToList() : null,
            Config.Volume,
            // Whether this screen may show points right now: the TV always does when the game is played for points.
            ShowPoints = Config.Scores && (me == null || Config.PhonePoints || Phase is Phases.Scoreboard or Phases.FinalResults),
            MeId = me?.Id,
            // Label of the "move on" button on the leader's phone; null for everybody else and while a timer runs.
            Next = me == null || me != leader || Deadline != null || Phase is Phases.FinalResults or Phases.Lobby ? null : "Dalje",
            Input = me != null ? InputFor(me) : null,
            Reveal = me != null && Phase == Phases.Reveal ? Current.Type.PlayerView(ctx!, me) : null,
            Jokers = me != null && Config.Jokers && inGame
                ? new[] { Fifty, Double, Steal }.ToDictionary(kind => kind, kind =>
                    activeJokers.GetValueOrDefault(me.Id)?.Contains(kind) == true ? "active"
                    : !me.Jokers.Contains(kind) ? "used"
                    : kind == Fifty && (!InModuleStep || Current.Type.WrongOptions(ctx!) == null) ? "unavailable"
                    : "ready")
                : null,
            // Superpowers this player has used up and may buy back right now, with their prices.
            Shop = me != null && ShopOpen ? Prices.Where(p => !me.Jokers.Contains(p.Key)).ToDictionary(p => p.Key, p => p.Value) : null,
            // Betting on another player: open while the clock runs and this player has not bet yet; MyBet is the bet placed.
            CanBet = me != null && Config.Jokers && InModuleStep && Deadline != null && !bets.ContainsKey(me.Id)
                ? Players.Where(p => p != me && Current.Type.Input(ctx!, p) is { Passive: false })
                    .Select(p => new { p.Id, Right = BetPays(p, true), Wrong = BetPays(p, false) }).ToList()
                : null,
            MyBet = me != null && bets.TryGetValue(me.Id, out var bet) ? new { bet.Target, bet.Right, bet.Win } : null,
            BetStake = BetStake,
            StealAmount = scoring.StealAmount,
        };
    }

    /// <summary>What a spectator's phone shows.</summary>
    public object AudienceSnapshot(DateTimeOffset now, Spectator me)
    {
        var serverNow = now.ToUnixTimeMilliseconds();
        return new
        {
            Role = "audience",
            Lang = Config.Language,
            Code,
            Phase,
            Paused,
            ServerNow = serverNow,
            Deadline = Deadline is { } deadline ? serverNow + (long)(deadline - (pausedAt ?? now)).TotalMilliseconds : (long?)null,
            DurationMs = Deadline != null ? (long)stepDuration.TotalMilliseconds : (long?)null,
            Players = Players.Select(p => new { p.Id, p.Name, p.Color, p.Score, p.Avatar, Photo = PhotoUrl(p) }).ToList(),
            Title = Phase is Phases.Lobby or Phases.FinalResults ? null : Current.Def.Title,
            me.Name,
            me.Score,
            me.Pick,
            CanPick = InModuleStep && Deadline != null && !Paused && me.Pick == null,
            Config.Volume,
        };
    }

    static string NewToken() => Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();
}
