// Mirrors Room.Snapshot on the server. The server is the source of truth; clients only render this.

export type PlayerInfo = {
  id: string
  name: string
  color: string
  score: number
  connected: boolean
  isBot: boolean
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
  type: string // choice | vote | text | number | slider | truths | map | draw | order | word | path | pads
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
  gallery: { label: string; strokes: Stroke[]; name: string | null; players: string[] | null; state: string | null }[] | null
}

export type MapData = {
  bounds: number[] | null
  target: { lat: number; lng: number } | null
  pins: { player: string; lat: number; lng: number }[] | null
}

/** A batch of drawing points: x, y pairs in 0..1. `start` begins a new line, `clear` wipes the canvas, `color` is the pen (white erases). */
export type Stroke = { pts?: number[]; start?: boolean; clear?: boolean; color?: string }

export type PlaylistItem = { id: string; questions: number; multiplier: number }
/** playlist: the games in play; gamesPerCategory: how many of them each category plays (0 = all). */
export type GameConfig = {
  /** "hr" or "en". */
  language: string
  playlist: PlaylistItem[]
  jokers: boolean
  lastPicks: boolean
  finalWager: boolean
  gamesPerCategory: number
  /** 0 relaxed, 1 normal, 2 fast. */
  speed: number
  /** 0 short, 1 normal, 2 long. */
  length: number
  scores: boolean
  phonePoints: boolean
  volume: number
  music: boolean
  /** A party ends with the quick-fire finale. */
  finale: boolean
  /** A party is played in teams. */
  teams: boolean
  /** Every other next game is voted on. */
  voteNext: boolean
  /** The reflex mini-game during the table. */
  mini: boolean
  /** The host's own challenges for last place; empty = the built-in ones. */
  challenges: string[] | null
}
/** A card in the main menu. mode: quiz | solo | pairs. group: the shelf it sits on. problem: why it cannot start right now. */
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
}
export type LobbyInfo = {
  library: { id: string; title: string; category: string; max: number; default: number }[]
  config: GameConfig
  recommended: PlaylistItem[]
  /** Who won the last party and who has won most often. */
  hall: { last: { date: string; winner: string } | null; wins: { name: string; wins: number }[]; parties: number } | null
  /** Why a party cannot start right now (teams missing in a party in teams). */
  partyProblem: string | null
}

export type Snapshot = {
  role: 'host' | 'player' | 'audience'
  /** "hr" or "en": the language the room is set to. */
  lang?: string
  code: string
  phase: string // Lobby | RoundPick | Wheel | RoundIntro | Wager | <module step> | Reveal | Scoreboard | FinalResults
  paused: boolean
  serverNow: number
  deadline: number | null
  durationMs: number | null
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
  } | null
  question: HostQuestion | null // host only
  lobby: LobbyInfo | null // host only
  /** The main menu: on the TV and on the leader's phone, while nothing is being played. */
  menu: MenuItem[] | null
  volume: number
  /** Whether this screen may show points right now. */
  showPoints: boolean
  /** Label of the leader's "move on" button (that player's phone only). */
  next: string | null
  meId: string | null
  input: InputSpec | null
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
  /** The reflex mini-game during the table: when the button opens (server clock), who won, whether this phone tapped too early. */
  mini: { openAt: number; winner: string | null; out: boolean; bonus: number } | null
  /** The titles handed out with the final table. */
  awards: { title: string; player: string; color: string; text: string }[] | null
  /** The final screen's second page: what players wrote and drew that the others liked best (TV only). */
  highlights: { title: string; player: string; text: string | null; strokes: Stroke[] | null; votes: number }[] | null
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

export const LETTERS = 'ABCDEFGH'
