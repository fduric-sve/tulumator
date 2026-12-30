import type { MenuItem } from './types'

// Putting a random party together: the TV's Remix screen and the captain's phone deal from here.

export type Preset = 'mix' | 'quick' | 'quiz' | 'social'
/** The presets of the Remix screen: what the chip says, and what it sets the two dials to. */
export const PRESETS: Record<Preset, { name: string; games: number; rounds: number }> = {
  mix: { name: 'Mix', games: 6, rounds: 0 },
  quick: { name: 'Brza večer', games: 4, rounds: 3 },
  quiz: { name: 'Samo kviz', games: 6, rounds: 0 },
  social: { name: 'Za upoznavanje', games: 6, rounds: 0 },
}

/** The plain quizzes: a random party always has one of them. */
const QUIZZES = ['classic-quiz', 'sport-quiz', 'history-quiz', 'science-quiz', 'music-quiz']
const DRAWING = ['draw', 'draw-best', 'dictate']
const kind = (g: MenuItem) => (g.group === 'Mini-igre' ? 'mini' : g.mode === 'pairs' ? 'pairs' : g.mode === 'solo' ? 'social' : 'quiz')
const seconds = (g: MenuItem, rounds = g.questions) => Math.min(rounds, g.questions) * g.questionSeconds
/** Whether a game is at its best with this many players. A game that says nothing suits everybody. */
export const suits = (g: MenuItem, players: number) => players === 0 || ((g.bestMin == null || players >= g.bestMin) && (g.bestMax == null || players <= g.bestMax))

/** What a preset deals from. Games that cannot start right now (a problem) are never dealt. */
export function pool(menu: MenuItem[], preset: Preset): MenuItem[] {
  const ready = menu.filter(g => !g.problem)
  if (preset === 'quiz') return ready.filter(g => kind(g) === 'quiz')
  if (preset === 'social') return ready.filter(g => kind(g) === 'social')
  if (preset === 'quick') return ready.filter(g => seconds(g, PRESETS.quick.rounds) <= 180)
  return ready
}

/**
 * Deals a party of `count` games: the ones in `keep` stay, the rest are drawn at random with a sense of rhythm.
 * Not more than half of it quiz when there is anything else, at most one drawing game, one game in pairs and one of the mini-games per four
 * games, a short party (four games or fewer) gets at most one long game, and games that suit the number of players
 * come first. Each rule gives way, the softest first, when there are not enough games to keep it.
 * One of the plain quizzes is always in, except for getting to know each other or in a party of a single game.
 */
export function deal(menu: MenuItem[], count: number, players: number, preset: Preset = 'mix', keep: string[] = []): string[] {
  const kept = keep.map(id => menu.find(g => g.id === id)).filter(g => g != null)
  const rest = pool(menu, preset).filter(g => !keep.includes(g.id))
  for (let i = rest.length - 1; i > 0; i--) {
    const j = Math.floor(Math.random() * (i + 1))
    ;[rest[i], rest[j]] = [rest[j], rest[i]]
  }
  count = Math.max(1, Math.min(count, kept.length + rest.length))
  const party = kept.slice(0, count)
  const few = Math.max(1, Math.floor(count / 4))
  const mixed = [...kept, ...rest].some(g => kind(g) !== 'quiz')
  const long = (g: MenuItem) => seconds(g) > 240
  const have = (test: (g: MenuItem) => boolean) => party.filter(test).length

  const rhythm = (g: MenuItem) => (!mixed || kind(g) !== 'quiz' || have(x => kind(x) === 'quiz') < Math.ceil(count / 2)) && (count > 4 || !long(g) || have(long) < 1)
  const limits = (g: MenuItem) => (!DRAWING.includes(g.id) || have(x => DRAWING.includes(x.id)) < few) && (kind(g) !== 'pairs' || have(x => kind(x) === 'pairs') < few) && (kind(g) !== 'mini' || have(x => kind(x) === 'mini') < few)
  const passes: ((g: MenuItem) => boolean)[] = [
    g => suits(g, players) && rhythm(g) && limits(g),
    g => rhythm(g) && limits(g),
    limits,
    () => true,
  ]
  for (const fits of passes) for (const g of rest) if (party.length < count && !party.includes(g) && fits(g)) party.push(g)
  const quiz = rest.find(g => QUIZZES.includes(g.id))
  if (quiz && count > 1 && !have(g => QUIZZES.includes(g.id))) {
    // In place of another quiz game, so the balance stays; else of the last one dealt. What was kept is never taken out.
    const dealt = party.slice(kept.length)
    const out = dealt.find(g => kind(g) === 'quiz') ?? dealt.at(-1)
    if (out) party[party.indexOf(out)] = quiz
  }
  return party.map(x => x.id)
}
