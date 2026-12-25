// Mirrors Room.Snapshot on the server. The server is the source of truth; clients only render this.

export type PlayerInfo = {
  id: string
  name: string
  color: string
  score: number
  connected: boolean
  isBot: boolean
  /** Whether the host may take this player out right now: anybody in the menu, later only somebody who dropped out, between games. */
  removable: boolean
  answered: boolean
  waiting: boolean
  gain: number | null
  jokers: string[]
  /** The player whose phone has the "Dalje" button. */
  leader: boolean
  /** Team for the games in pairs: 0 to 3, or null. */
  team: number | null
  /** Which face the player wears (0 to 11). */
  avatar: number
  /** Address of the player's own picture, worn instead of the face; null when there is none. */
  photo: string | null
  /** Questions in a row with points. */
  streak: number
  /** Spectators cheering for this player on this question. */
  fans: number
}

export type InputSpec = {
  type: string // choice | vote | text | number | slider | truths | map | draw | order | word | path | pads | maze | bomb | manual | sketch
  /** Big text for this player only (the "word" input). */
  text?: string
  options?: string[]
  colors?: string[]
  disabled?: number[]
  label?: string
  entries?: string[]
  min?: number
  max?: number
  step?: number
  unit?: string
  bounds?: number[]
  /** Path puzzle: cells per side, and the numbered cells in order. */
  size?: number
  cells?: number[]
  passive?: boolean
  /** Blind maze: the cell the dot is in and the one it has to reach; `cells` are then the ways out of every cell. */
  at?: number
  goal?: number
  /** A picture to describe (the "sketch" input). */
  strokes?: Stroke[]
  /** Pictures that go with the options (a vote between photos). */
  images?: string[]
  /** The "mini" input: which game (tap | catch | timing | reaction | shake | still | tilt) and what it needs. */
  kind?: string
  /** timing: the seconds to stop the watch at. */
  target?: number
  /** reaction: milliseconds after the start of the step when the signal comes. */
  delay?: number
  /** The same targets and the same wind on every phone. */
  seed?: number
}

/** Generic TV payload (HostQuestion on the server): render whichever parts are set. */
export type HostQuestion = {
  title: string | null
  prompt: string | null
  image: string | null
  effect: string | null
  cover: { x: number; y: number; w: number; h: number } | null
  options: { text: string; state: string | null; players: string[] | null; note: string | null; color: string | null; label: string | null }[] | null
  answer: string | null
  answers: { text: string; players: string[] | null; state: string | null; note: string | null; action: unknown }[] | null
  note: string | null
  funFact: string | null
  map: MapData | null
  strokes: Stroke[] | null
  /** Coloured pads: lit one after another while playing, otherwise the whole sequence in a row. */
  flash: { items: number[]; colors: string[]; playing: boolean } | null
  /** A path puzzle; path is the solution, shown at Reveal. */
  grid: { size: number; marks: number[]; path: number[] | null } | null
  /** Several drawings side by side; name and voters come at Reveal. */
  /** A mini-game as a race: a lane per player with the value their phone reports; places come at Reveal. */
  race?: { kind: string; lowerWins: boolean; hidden: boolean; max?: number | null; lanes: { id: string; name: string; color: string; value: number | null; done: boolean; place: number | null }[] } | null
  gallery: { label: string; strokes?: Stroke[] | null; image?: string | null; name: string | null; players: string[] | null; state: string | null }[] | null
}

export type MapData = {
  bounds: number[] | null
  target: { lat: number; lng: number } | null
  pins: { player: string; lat: number; lng: number }[] | null
}

/** A batch of drawing points: x, y pairs in 0..1. `start` begins a new line, `clear` wipes the canvas, `color` is the pen (white erases). */
export type Stroke = { pts?: number[]; start?: boolean; clear?: boolean; color?: string }

export type PlaylistItem = { id: string; questions: number; multiplier: number }
export type GameConfig = {
  /** "hr" or "en". */
  language: string
  playlist: PlaylistItem[]
  jokers: boolean
  finalWager: boolean
  /** 0 relaxed, 1 normal, 2 fast. */
  speed: number
  /** 0 short, 1 normal, 2 long. */
  length: number
  scores: boolean
  phonePoints: boolean
  volume: number
  music: boolean
  /** The commentator reads the questions out loud and comments. */
  narrator?: boolean
  /** The QR code leads over the internet when the game has an address there. */
  internet?: boolean
  /** Count down to midnight on New Year's Eve. */
  midnight?: boolean
  /** A party ends with the quick-fire finale. */
  finale: boolean
  /** A party is played in teams. */
  teams: boolean
  /** Every other next game is voted on. */
  voteNext: boolean
  /** A short game on the phones after every table. */
  mini: boolean
  /** The host's own challenges for last place; empty = the built-in ones. */
  challenges: string[] | null
  /** Seconds after which a reveal or a table moves on by itself; 0 = somebody has to press. */
  autoNext?: number
  /** Every phone may move the game on, not only the captain's. */
  anyoneNext?: boolean
  /** The home network, shown as a QR code next to the game's. */
  wifiName?: string | null
  wifiPassword?: string | null
  /** A card after every table changes the rules of the next game. */
  twists?: boolean
  /** No shared screen: the phones show the question too. */
  noTv?: boolean
  /** Which questions the quizzes ask: 0 mixed, 1 easier, 2 harder. */
  difficulty?: number
  /** The whole company plays for a bonus together. */
  teamGoal?: boolean
}
/** A card in the main menu. mode: quiz | solo | pairs | mini. group: its category. problem: why it cannot start right now. */
export type MenuItem = {
  id: string
  title: string
  intro: string | null
  mode: string
  group: string
  problem: string | null
  /** How many questions it gets tonight, and roughly how long one of them takes with its reveal. */
  questions: number
  questionSeconds: number
  /** How many players the game is at its best with; null where it does not matter. */
  bestMin?: number | null
  bestMax?: number | null
}
export type LobbyInfo = {
  config: GameConfig
  /** Who won the last party and who has won most often. */
  hall: { last: { date: string; winner: string } | null; wins: { name: string; wins: number }[]; parties: number } | null
  /** Why a party cannot start right now (teams missing in a party in teams). */
  partyProblem: string | null
  /** A party cut short by a restart of the server that can be picked up again, and how many games it has left. */
  resume?: { games: number } | null
}

export type Snapshot = {
  role: 'host' | 'player' | 'audience'
  /** "hr" or "en": the language the room is set to. */
  lang?: string
  code: string
  phase: string // Lobby | RoundPick | RoundIntro | Wager | <module step> | Reveal | Scoreboard | FinalResults
  paused: boolean
  serverNow: number
  deadline: number | null
  durationMs: number | null
  /** The twist in force in this game (a card drawn after the last table); null when there is none. */
  twist?: { title: string; text: string } | null
  /** The company's common goal in this game: points to reach, points so far, what everybody gets, whether it is reached. */
  goal?: { target: number; reached: number; bonus: number; done: boolean } | null
  /** The evening is played without a shared screen. */
  noTv?: boolean
  /** When the game moves on by itself (server clock, like deadline); null when it waits for somebody. */
  autoAt?: number | null
  /** This phone may pause the game and add time (phone only). */
  controls?: boolean
  players: PlayerInfo[]
  round: {
    index: number
    /** Id of the game being played (its content file). */
    id: string
    category: string
    categoryIndex: number
    categoryCount: number
    gameIndex: number
    gameCount: number
    title: string
    intro: string | null
    multiplier: number
    /** Name of the player who picked this game from last place and plays it for double points. */
    booster: string | null
    /** What the booster's points are multiplied by in this game (1.2 to 2). */
    boost: number
    questionIndex: number
    questionCount: number
    images: string[] | null
    /** How the game is played, step by step, for the intro. */
    howTo?: string[] | null
    /** An extra question between players level on points. */
    tiebreak?: boolean
    /** A mini-game played between two games. */
    interlude?: boolean
  } | null
  question: HostQuestion | null // the TV, and the phones when there is no TV (noTv)
  lobby: LobbyInfo | null // host only
  /** The main menu: on the TV and on the leader's phone, while nothing is being played. */
  menu: MenuItem[] | null
  volume: number
  /** Whether this screen may show points right now. */
  showPoints: boolean
  /** Label of the "move on" button, on every phone that may press it. */
  next: string | null
  meId: string | null
  input: InputSpec | null
  /** What this player sent in the current step (phone only). */
  sent?: unknown
  /** Whether that answer can still be taken back (phone only). */
  canWithdraw?: boolean
  reveal: { title: string; text: string | null; tone: string | null } | null
  jokers: Record<string, 'ready' | 'active' | 'used' | 'unavailable'> | null
  /** Used-up superpowers this player may buy back right now, with their prices (phone only). */
  shop: Record<string, number> | null
  /** Ids of the players this player may bet on right now; null when betting is closed (phone only). */
  /** Players this player may bet on right now and what each bet pays; null when betting is closed (phone only). */
  canBet: { id: string; right: number; wrong: number }[] | null
  myBet: { target: string; right: boolean; win: number } | null
  betStake: number
  stealAmount: number
  /** What last place has to do in the next game (with the table, in a party). */
  challenge: { player: string; text: string; mine: boolean } | null
  /** Spectators connected. */
  audience: number
  /** One game from the menu: its table is the end and the points stay. */
  single: boolean
  music: boolean
  narrator?: boolean
  midnight?: boolean
  /** The suspense at a reveal: until then (server time) only the wrong answers drop, one every holdStepMs. */
  holdUntil?: number | null
  holdStepMs?: number
  /** The titles handed out with the final table. */
  awards: { title: string; player: string; color: string; text: string }[] | null
  /** The final screen's second page: what players wrote and drew that the others liked best (TV only). */
  highlights: { title: string; player: string; text: string | null; strokes: Stroke[] | null; image?: string | null; votes: number }[] | null
  /** A party in teams: the team table, best first. */
  teams: { team: number; name: string; score: number; members: string[] }[] | null
}

/** What a spectator's phone gets instead of a Snapshot. */
export type AudienceSnapshot = {
  role: 'audience'
  code: string
  phase: string
  paused: boolean
  players: { id: string; name: string; color: string; score: number; avatar: number; photo: string | null }[]
  title: string | null
  name: string
  score: number
  pick: string | null
  canPick: boolean
  volume: number
}

/** Emoji a phone can send flying across the TV (the server accepts only these). */
export const REACTIONS = ['😂', '👏', '😱', '🔥', '💩', '❤️']

export type SubmitResult = { ok: boolean; error?: string | null }

