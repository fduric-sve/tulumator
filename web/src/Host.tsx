import QRCode from 'qrcode'
import { useEffect, useRef, useState, type CSSProperties, type ReactNode } from 'react'
import type { HubConnection } from '@microsoft/signalr'
import { Buddy, Crown, Face, Mark, useRoom, wall } from './art'
import { Confetti } from './confetti'
import { bodovi, igre, language } from './i18n'
import { savedVoice, saveVoice, Says, speak, useNarrator, useVoices } from './narrator'
import { OwnQuestions } from './own'
import { store, useAutoLeft, useHold, useHub, useRemaining } from './hub'
import { Midnight } from './midnight'
import { deal, pool, PRESETS, suits, type Preset } from './party'
import { keepResult } from './picture'
import { Still } from './draw'
import { QuestionView } from './QuestionView'
import { music, ownSounds, setVolume, sounds, useAudioLocked } from './sound'
import type { GameConfig, LobbyInfo, MenuItem, PlayerInfo, Snapshot } from './types'

const MAX_PARTY = 12
const MAX_ROUNDS = 10

const TEAMS = 'ABCD'

type HostInfo = { code: string; hostToken: string; lanAddress: string | null; publicAddress: string | null; devMode: boolean }
type Send = (method: string, ...args: unknown[]) => void

const STORAGE_KEY = 'trivia:host'
const MAX_PLAYERS = 8
const CORE_PHASES = ['Lobby', 'RoundPick', 'RoundIntro', 'Wager', 'Reveal', 'Scoreboard', 'FinalResults']
const BETWEEN_GAMES = ['RoundPick', 'Scoreboard', 'FinalResults']
const JOKER_BADGES: Record<string, string> = { fifty: '50:50', double: '×2', steal: 'krađa', bet: 'oklada' }

export default function Host() {
  const [info, setInfo] = useState<HostInfo | null>(null)
  const [panel, setPanel] = useState<'adjust' | null>(null)
  // Resetting throws the whole game away, so it takes two clicks: the first one only arms the button for a few seconds.
  const [armed, setArmed] = useState(false)
  // The final screen has a second page: what the players wrote and drew that the others liked best.
  const [recap, setRecap] = useState(false)
  useEffect(() => {
    if (!armed) return
    const id = setTimeout(() => setArmed(false), 4000)
    return () => clearTimeout(id)
  }, [armed])
  const { conn, snap, online, trouble } = useHub(async c => {
    let saved: { code: string; hostToken: string } | null = null
    try {
      saved = JSON.parse(store.get(STORAGE_KEY) ?? 'null')
    } catch {
      // unreadable: a new room
    }
    const room =
      (saved && (await c.invoke<HostInfo | null>('RejoinHost', saved.code, saved.hostToken))) ||
      (await c.invoke<HostInfo>('CreateRoom'))
    store.set(STORAGE_KEY, JSON.stringify({ code: room.code, hostToken: room.hostToken }))
    setInfo(room)
    return true
  })
  // The internet address comes some seconds after the start, and may be lost on the way.
  useEffect(() => {
    if (!conn || !online) return
    const id = setInterval(() => {
      conn
        .invoke<Pick<HostInfo, 'lanAddress' | 'publicAddress'>>('Address')
        .then(now => setInfo(was => (was && (was.publicAddress !== now.publicAddress || was.lanAddress !== now.lanAddress) ? { ...was, ...now } : was)))
        .catch(() => {})
    }, 4000)
    return () => clearInterval(id)
  }, [conn, online])
  const silent = useAudioLocked()
  // The suspense at a reveal; "Dalje" in the middle of it shows the answer at once.
  const [skipped, setSkipped] = useState<number | null>(null)
  const standing = useHold(snap, skipped)
  const held = standing != null
  const narrator = useNarrator(snap, held, silent)
  // The category that is open in the menu; its colour is the colour of the screen.
  const [chosen, setShelf] = useState('')
  const shelf = snap?.menu?.some(g => g.group === chosen) ? chosen : (snap?.menu?.[0]?.group ?? '')
  useRoom(!snap || snap.phase === 'FinalResults' ? null : snap.phase === 'Lobby' ? shelf : snap.round?.category)
  const resting = useResting()
  const [rehearsal, setRehearsal] = useState<number | null>(null)
  const next = () => (held ? setSkipped(snap!.holdUntil!) : void conn?.invoke('NextStep').catch(console.error))

  // Keys for whoever sits at the laptop (or holds a presenter's clicker): Space or Enter moves on, P pauses, T adds time.
  // Never while typing, and never in the menu, where they belong to whatever has the focus.
  const keys = useRef((_: KeyboardEvent) => {})
  keys.current = e => {
    if (!snap || snap.phase === 'Lobby' || e.repeat || e.ctrlKey || e.metaKey || e.altKey) return
    if (e.target instanceof HTMLInputElement || e.target instanceof HTMLTextAreaElement) return
    const key = e.key.toLowerCase()
    const onward = key === ' ' || key === 'enter'
    if (!onward && key !== 'p' && key !== 't') return
    // A button clicked earlier still has the focus and would be pressed by the same key: take the focus off it.
    e.preventDefault()
    if (document.activeElement instanceof HTMLElement) document.activeElement.blur()
    if (onward) snap.paused || next()
    else if (key === 'p') (snap.deadline != null || snap.autoAt != null || snap.paused) && void conn?.invoke('Pause').catch(console.error)
    else snap.deadline != null && !snap.paused && void conn?.invoke('AddTime').catch(console.error)
  }
  useEffect(ownSounds, [])
  useEffect(() => {
    const press = (e: KeyboardEvent) => keys.current(e)
    window.addEventListener('keydown', press)
    return () => window.removeEventListener('keydown', press)
  }, [])

  // Load the round's images while its intro is on screen, so no timer ever waits for a download.
  const images = snap?.round?.images?.join('|') ?? ''
  useEffect(() => {
    for (const image of images ? images.split('|') : []) new Image().src = `/media/${image}`
  }, [images])

  const volume = snap?.volume
  useEffect(() => setVolume((volume ?? 100) / 100), [volume])

  // Music: in the menu, while a question's clock runs and at the final table.
  const tune = !snap?.music ? null : snap.phase === 'Lobby' ? 'menu' : snap.deadline != null && !snap.paused && !CORE_PHASES.includes(snap.phase) ? 'clock' : snap.phase === 'FinalResults' ? 'final' : null
  useEffect(() => music(tune), [tune])
  useEffect(() => () => music(null), [])

  const phaseNow = snap?.phase
  useEffect(() => setRecap(false), [phaseNow])
  useEffect(() => {
    if (!phaseNow || phaseNow === 'Lobby' || phaseNow === 'RoundIntro') return
    if (phaseNow === 'Reveal') held || sounds.reveal()
    else if (phaseNow === 'RoundPick') sounds.pick()
    else if (phaseNow === 'Scoreboard') sounds.board()
    else if (phaseNow === 'FinalResults') sounds.fanfare()
    else sounds.start()
  }, [phaseNow, held])
  useEffect(() => {
    if (standing != null) sounds.drop()
  }, [standing])

  if (!snap || !info) return <div className="splash">{trouble ? 'Ne mogu se spojiti. Pokušavam ponovno…' : 'Spajanje…'}</div>

  const send: Send = (method, ...args) => void conn?.invoke(method, ...args).catch(console.error)
  const { phase, players, round, question } = snap
  const timed = snap.deadline != null
  const inStep = !CORE_PHASES.includes(phase)
  // In a race and in the tables everybody has a row already.
  const lineup = phase !== 'Scoreboard' && phase !== 'FinalResults' && !question?.race
  // What the lineup shows: until the answer is out, the points from before it.
  const points = (p: PlayerInfo) => (held ? p.score - (p.gain ?? 0) : p.score)
  const top = Math.max(...players.map(points))

  const title = phase === 'FinalResults' ? (recap ? 'Hitovi večeri' : 'Konačna tablica') : phase === 'Scoreboard' && round ? `Tablica nakon igre ${round.title}` : null
  const inGame = round && !BETWEEN_GAMES.includes(phase)

  return (
    <div className="host">
      {phase === 'Lobby' ? (
        <Lobby snap={snap} info={info} send={send} conn={conn} rehearse={() => setRehearsal(Date.now() + 15_000)} shelf={shelf} setShelf={setShelf} says={narrator.on && <Says {...narrator} />} />
      ) : (
        <>
          {/* What is on, how far it is, what is special about it, and the clock. */}
          <header className="bug">
            {inGame && phase !== 'RoundIntro' && (
              <div className="tile" style={{ '--c': wall(round.category) } as CSSProperties}>
                <OnAir snap={snap} of={round.id} held={held} />
              </div>
            )}
            <h1>{title ?? (!inGame || phase === 'RoundIntro' ? 'Tulumator' : round.interlude ? 'Mini-igra' : round.title)}</h1>
            {/* A mini-game between two games belongs to neither: no question counter. */}
            {inGame && phase !== 'RoundIntro' && !round.tiebreak && !round.interlude && (
              <span className="of">
                {round.questionIndex + 1}/{round.questionCount}
              </span>
            )}
            {question?.title && <span className="of">{question.title}</span>}
            {inGame && round.multiplier > 1 && <span className="chip hot">bodovi ×{round.multiplier}</span>}
            {inGame && snap.twist && <span className="chip hot">{snap.twist.title}</span>}
            {/* What everybody is playing for together in this game: a bar that fills. */}
            {snap.goal && phase !== 'Scoreboard' && phase !== 'RoundIntro' && (
              <span className={snap.goal.done ? 'chip goal done' : 'chip goal'}>
                <i style={{ width: `${Math.min(100, (100 * snap.goal.reached) / (snap.goal.target || 1))}%` }} />
                <b>{snap.goal.done ? `Cilj ispunjen! +${snap.goal.bonus} svima` : `Cilj: ${snap.goal.reached} / ${snap.goal.target}`}</b>
              </span>
            )}
            <span className="gap" />
            {timed && <Clock snap={snap} />}
            {/* The way back in for a phone that dropped out: the same address, the same name. */}
            <div className="rejoin">
              <span>
                Soba <b>{snap.code}</b>
                {snap.audience > 0 && `publika ${snap.audience}`}
              </span>
              <Qr url={joinUrl(info, snap.code)} />
            </div>
          </header>

          <main>
            {phase === 'RoundIntro' && round && (
              <div className="hero intro">
                {/* The drawing that was in the menu flies over here. */}
                <div className="huge" style={{ viewTransitionName: `game-${round.id}` }}>
                  <Buddy of={round.id} />
                </div>
                <div>
                  <h1 className={size(round.title)}>{round.title}</h1>
                  {round.tiebreak ? (
                    <p className="meta">Razigravanje</p>
                  ) : (
                    <p className="meta">
                      {round.gameCount > 1 && (
                        <>
                          Igra {round.gameIndex + 1}/{round.gameCount}
                        </>
                      )}
                      {round.multiplier > 1 && ` · bodovi ×${round.multiplier}`}
                      {round.booster && ` · ${round.booster} je birao i igra za bodove ×${round.boost.toLocaleString('hr')}`}
                    </p>
                  )}
                  {round.intro && <p className="about">{round.intro}</p>}
                  {/* What is different about this game tonight: the twist drawn after the last table, the common goal. */}
                  {snap.twist && (
                    <p className="about">
                      <b>Preokret: {snap.twist.title}.</b> {snap.twist.text}
                    </p>
                  )}
                  {snap.goal && <p className="meta">{`Zajednički cilj: ${bodovi(snap.goal.target)}`}</p>}
                  {/* How it is played, in a few steps. */}
                  {round.howTo && (
                    <ol className="how">
                      {round.howTo.slice(0, 4).map(step => (
                        <li key={step}>{step}</li>
                      ))}
                    </ol>
                  )}
                </div>
              </div>
            )}
            {question && <QuestionView key={`${round?.index}-${round?.questionIndex}`} q={question} snap={snap} conn={conn} standing={standing} act={action => send('HostAction', action)} />}
            {snap.challenge && (
              <p className="dare">
                <b>Izazov za: {snap.challenge.player}</b> {snap.challenge.text}
              </p>
            )}
            {/* With the table: the twist for the next game and how the common goal ended, side by side in one row. */}
            {phase === 'Scoreboard' && (snap.twist || snap.goal) && (
              <div className="strips">
                {snap.twist && (
                  <p className="dare twist">
                    <b>Preokret: {snap.twist.title}</b> {snap.twist.text}
                  </p>
                )}
                {snap.goal && (
                  <p className={`dare goalstrip ${snap.goal.done ? 'done' : ''}`}>
                    <b>Zajednički cilj</b> {snap.goal.done ? `Cilj ispunjen! +${snap.goal.bonus} svima` : `${snap.goal.reached} / ${snap.goal.target}`}
                  </p>
                )}
              </div>
            )}
            {(phase === 'Scoreboard' || phase === 'FinalResults') && snap.teams && (
              <p className="teamrow">
                {snap.teams.map((t, i) => (
                  <span key={t.team} className={phase === 'FinalResults' && i === 0 ? 'win' : ''}>
                    {phase === 'FinalResults' && i === 0 && <Crown />}
                    <b>{t.name}</b>
                    <u>{t.score}</u>
                    <small>{t.members.join(', ')}</small>
                  </span>
                ))}
              </p>
            )}
            {phase === 'Scoreboard' && <Board players={players} />}
            {phase === 'FinalResults' && recap && (
              <div className="hits">
                <div className="gallery" style={{ '--n': snap.highlights!.length } as CSSProperties}>
                  {snap.highlights!.map((hit, i) => (
                    <figure key={i}>
                      {hit.image ? <img className="sketch" src={hit.image} alt="" /> : hit.strokes ? <Still strokes={hit.strokes} /> : <blockquote>„{hit.text}”</blockquote>}
                      <figcaption>
                        <span>{hit.player}</span>
                        <small>{hit.title}</small>
                      </figcaption>
                    </figure>
                  ))}
                </div>
              </div>
            )}
            {phase === 'FinalResults' && !recap && (
              <div className="finale">
                {top > 0 && <Champion players={players} />}
                <Board players={players} final />
              </div>
            )}
            {phase === 'FinalResults' && !recap && !!snap.awards?.length && (
              <div className="awards">
                {snap.awards.map(a => (
                  <div key={a.title} style={{ '--c': a.color } as CSSProperties}>
                    <b>{a.title}</b>
                    <span>{a.player}</span>
                    <small>{a.text}</small>
                  </div>
                ))}
              </div>
            )}
          </main>

          {/* The commentator, and everybody with their points. The tables and the races show the players themselves. */}
          {(narrator.on || lineup) && (
            <aside className="booth">
              {narrator.on && <Says {...narrator} />}
              {lineup && (
                <div className="lead" style={{ '--n': players.length } as CSSProperties}>
                  {players.map(p => {
                    const reveal = phase === 'Reveal' && !held
                    const lit = reveal ? (p.gain ?? 0) > 0 : p.answered
                    const marked = reveal || p.answered || p.waiting
                    return (
                      <div key={p.id} className={`${p.connected ? '' : 'offline'} ${marked ? (lit ? 'in' : 'out') : ''} ${snap.showPoints && points(p) > 0 && points(p) === top ? 'top' : ''}`}>
                        <span className="who">
                          <Face avatar={p.avatar} color={p.color} photo={p.photo} mood={!reveal || !p.gain ? undefined : p.gain > 0 ? 'win' : 'low'} />
                          {marked && lit && <b role="img" aria-label={reveal ? 'osvojio bodove' : 'odgovor je stigao'}>✓</b>}
                        </span>
                        {snap.showPoints && (
                          <span className="pts">
                            {reveal && !!p.gain && <strong className={p.gain < 0 ? 'loss' : ''}>{p.gain > 0 ? `+${p.gain}` : p.gain}</strong>}
                            <u>
                              <CountUp value={points(p)} />
                            </u>
                          </span>
                        )}
                        <i>{p.name}</i>
                        {(p.jokers.length > 0 || p.streak >= 3 || p.fans > 0) && (
                          <small>
                            {!held && p.streak >= 3 && <em className="hot">niz {p.streak}</em>}
                            {p.fans > 0 && <em className="fans">navija {p.fans}</em>}
                            {p.jokers.map(j => (
                              <em key={j}>{JOKER_BADGES[j]}</em>
                            ))}
                          </small>
                        )}
                      </div>
                    )
                  })}
                </div>
              )}
            </aside>
          )}
        </>
      )}

      {phase !== 'Lobby' && (
        <nav className={resting ? 'controls resting' : 'controls'} aria-label="Kontrole voditelja">
          <button className="primary" title="Razmak ili Enter" disabled={snap.paused} onClick={next}>
            {timed ? 'Završi korak' : phase === 'FinalResults' || (phase === 'Scoreboard' && snap.single) ? 'Natrag u izbornik' : 'Dalje'}
            <AutoLeft snap={snap} />
          </button>
        {phase === 'FinalResults' && <button onClick={() => send('Again')}>Još jednom, iste igre</button>}
        {phase === 'FinalResults' && !!snap.highlights?.length && <button onClick={() => setRecap(!recap)}>{recap ? 'Konačna tablica' : 'Hitovi večeri'}</button>}
        {/* Whenever something is running, a clock or the wait before the game moves on by itself, it can be stopped. */}
        {(timed || snap.autoAt != null || snap.paused) && (
          <button title="Tipka P" onClick={() => send('Pause')}>
            {snap.paused ? 'Nastavi' : 'Pauza'}
          </button>
        )}
        {timed && !snap.paused && (
          <button title="Tipka T" onClick={() => send('AddTime')}>
            +15 s
          </button>
        )}
        {phase === 'FinalResults' && <button onClick={() => void keepResult(snap, false)}>Spremi sliku</button>}
        {(inStep || phase === 'Wager') && <button onClick={() => send('Skip')}>Preskoči pitanje</button>}
        <button onClick={() => setPanel(panel === 'adjust' ? null : 'adjust')}>Bodovi ±</button>
        {phase !== 'FinalResults' && (
          <button
            className={armed ? 'danger' : ''}
            onClick={() => {
              if (armed) send('Reset')
              setArmed(!armed)
            }}
          >
            {armed ? 'Sigurno? Klikni opet' : 'Resetiraj igru'}
          </button>
        )}
        {/* Hides the browser around the game; Esc brings it back. */}
        <button onClick={fullscreen}>Cijeli zaslon</button>
        </nav>
      )}

      {panel === 'adjust' && phase !== 'Lobby' && (
        <div className="panel adjust" role="dialog" aria-label="Ručna korekcija bodova">
          {players.map(p => (
            <div key={p.id}>
              <span className="dot" style={{ background: p.color }} />
              <span className="name">{p.name}</span>
              <b>{p.score}</b>
              <button onClick={() => send('AdjustScore', p.id, -100)}>−100</button>
              <button onClick={() => send('AdjustScore', p.id, 100)}>+100</button>
              {p.removable && <button onClick={() => send('RemovePlayer', p.id)}>Makni</button>}
            </div>
          ))}
          <button onClick={() => setPanel(null)}>Zatvori</button>
        </div>
      )}

      {phase === 'FinalResults' && <Confetti colors={players.map(p => p.color)} />}
      <Reactions conn={conn} />
      <AutoBar snap={snap} />
      {snap.paused && <div className="overlay">Pauza</div>}
      <Midnight snap={snap} send={send} rehearsal={rehearsal} done={() => (setRehearsal(null), music(tune))} />
      {!online && <div className="toast">Veza je prekinuta, spajam se ponovno…</div>}
      {/* The browser plays nothing until somebody has clicked or pressed a key on this page. */}
      {silent && snap.volume > 0 && <div className="mute">Klikni za zvuk</div>}
    </div>
  )
}

const fullscreen = () => void (document.fullscreenElement ? document.exitFullscreen() : document.documentElement.requestFullscreen())

/** Whether the mouse has been still for a while: the controls then leave the TV to the game, like in a video player. */
function useResting() {
  const [resting, setResting] = useState(false)
  useEffect(() => {
    let id = setTimeout(() => setResting(true), 5000)
    const moved = () => {
      setResting(false)
      clearTimeout(id)
      id = setTimeout(() => setResting(true), 5000)
    }
    window.addEventListener('pointermove', moved)
    window.addEventListener('pointerdown', moved)
    return () => {
      clearTimeout(id)
      window.removeEventListener('pointermove', moved)
      window.removeEventListener('pointerdown', moved)
    }
  }, [])
  return resting
}

/** Seconds until the game moves on by itself, after the label of the button that would do it. */
function AutoLeft({ snap }: { snap: Snapshot }) {
  const left = useAutoLeft(snap)
  return left == null ? null : <> ({Math.ceil(left / 1000)})</>
}

/** The same wait for the sofa: a thin line along the bottom edge that runs out. */
function AutoBar({ snap }: { snap: Snapshot }) {
  const left = useAutoLeft(snap)
  const whole = useRef(0)
  if (left == null) {
    whole.current = 0
    return null
  }
  whole.current = Math.max(whole.current, left)
  return <i className="autobar" style={{ width: `${(100 * left) / (whole.current || 1)}%` }} />
}

/** "3–6", "4+", "do 5": how many players a game is at its best with, or null when it does not say. */
const best = (g: MenuItem) =>
  g.bestMin != null && g.bestMax != null ? (g.bestMin === g.bestMax ? `${g.bestMin}` : `${g.bestMin}–${g.bestMax}`) : g.bestMin != null ? `${g.bestMin}+` : g.bestMax != null ? `do ${g.bestMax}` : null

/** What a phone's camera reads from a Wi-Fi QR code. The marks that structure it are escaped inside the values. */
function wifiCode(name: string, password: string | null | undefined) {
  const safe = (value: string) => value.replace(/([\\;,:"])/g, '\\$1')
  return password ? `WIFI:T:WPA;S:${safe(name)};P:${safe(password)};;` : `WIFI:T:nopass;S:${safe(name)};;`
}

/** Points that run up (or down) to their new value. */
function CountUp({ value }: { value: number }) {
  const [shown, setShown] = useState(value)
  const from = useRef(value)
  useEffect(() => {
    const start = from.current
    from.current = value
    if (start === value) return
    if (matchMedia('(prefers-reduced-motion: reduce)').matches) return setShown(value)
    const began = performance.now()
    let frame = requestAnimationFrame(function step(now) {
      const t = Math.min(1, Math.max(0, (now - began) / 800))
      setShown(Math.round(start + (value - start) * (1 - (1 - t) ** 3)))
      if (t < 1) frame = requestAnimationFrame(step)
    })
    return () => {
      cancelAnimationFrame(frame)
      setShown(value)
    }
  }, [value])
  return <>{shown}</>
}

/** The game's object in the header: nervous in the last five seconds, hops at the reveal. */
function OnAir({ snap, of, held }: { snap: Snapshot; of: string; held: boolean }) {
  const remaining = useRemaining(snap)
  const low = remaining != null && remaining <= 5000 && !snap.paused
  return <Buddy of={of} mood={held ? 'low' : snap.phase === 'Reveal' ? 'reveal' : low ? 'low' : undefined} />
}

/** Where phones join. The TV usually runs on localhost, which phones cannot reach: point them at the internet address, or without one at the laptop's LAN address. */
function joinOrigin(info: HostInfo) {
  const local = ['localhost', '127.0.0.1'].includes(location.hostname)
  if (info.publicAddress) return info.publicAddress
  return local && info.lanAddress ? `${location.protocol}//${info.lanAddress}${location.port ? `:${location.port}` : ''}` : location.origin
}
// The link says which language the room speaks, so a phone shows the right one before it has joined.
const joinUrl = (info: HostInfo, code: string) => `${joinOrigin(info)}/play?room=${code}${language() === 'en' ? '&lang=en' : ''}`

/** Long titles are set smaller. */
const size = (title: string) => (title.length > 16 ? 'longer' : title.length > 9 ? 'long' : '')

/**
 * The menu: the chosen game fills the screen with the colour of its category, and the rest of the category stands in a
 * row under it. A game is played at once or put into tonight's party, which can also be drawn at random (party.ts).
 */
function Lobby({ snap, info, send, conn, rehearse, shelf, setShelf, says }: { snap: Snapshot; info: HostInfo; send: Send; conn: HubConnection | null; rehearse: () => void; shelf: string; setShelf: (group: string) => void; says: ReactNode }) {
  const [settings, setSettings] = useState(false)
  // The games of the party being put together, in order.
  const [picked, setPicked] = useState<string[]>([])
  // The game that fills the screen.
  const [focus, setFocus] = useState('')
  // Questions in every game; 0 leaves each game its own length.
  const [rounds, setRounds] = useState(0)
  // What the last draw was made from (see party.ts); null once games were picked by hand.
  const [preset, setPreset] = useState<Preset | null>(null)
  const menu = snap.menu ?? []
  const groups = [...new Set(menu.map(g => g.group))]
  const row = menu.filter(g => g.group === shelf)
  const hero = row.find(g => g.id === focus) ?? row[0]
  const partyProblem = snap.lobby?.partyProblem
  // Nobody in the room yet: the games are there to look at, not to start.
  const empty = snap.players.length === 0
  // A game that can no longer start (somebody left) drops out by itself.
  const tonight = picked.filter(id => menu.some(g => g.id === id && !g.problem))
  const blocked = tonight.length > 1 && !!partyProblem

  const show = (id: string) => {
    setFocus(id)
    setShelf(menu.find(g => g.id === id)!.group)
  }
  /** Puts together a party of that many games: the ones kept stay, the rest are drawn at random. */
  const dealt = (count: number, keep: string[], from: Preset) => {
    const games = deal(menu, Math.min(count, MAX_PARTY), snap.players.length, from, keep)
    setPicked(games)
    return games
  }
  /** A preset draws a whole new party. */
  const choose = (next: Preset) => {
    setPreset(next)
    setRounds(PRESETS[next].rounds)
    const games = dealt(PRESETS[next].games, [], next)
    if (games.length) show(games[0])
    sounds.pick()
  }
  const toggle = (id: string) => {
    setPreset(null)
    setPicked(tonight.includes(id) ? tonight.filter(x => x !== id) : [...tonight, id].slice(0, MAX_PARTY))
    sounds.pop()
  }
  // Roughly how long tonight's party takes: every question with its reveal, plus the intro and the table of each game,
  // plus the finale.
  const minutes = Math.max(
    1,
    Math.round(
      tonight.reduce((sum, id) => {
        const game = menu.find(g => g.id === id)!
        return sum + (rounds > 0 ? rounds : game.questions) * game.questionSeconds + 45
      }, tonight.length > 1 && snap.lobby?.config.finale ? 150 : 0) / 60,
    ),
  )

  return (
    <main className="lobby">
      <header>
        <h1>Tulumator</h1>
        <nav className="shelves" aria-label="Kategorije">
          {settings ? (
            <button className="on" onClick={() => setSettings(false)}>
              Natrag
            </button>
          ) : (
            groups.map(name => (
              <button key={name} className={name === shelf ? 'on' : ''} aria-pressed={name === shelf} onClick={() => setShelf(name)}>
                {name}
              </button>
            ))
          )}
        </nav>
        {!settings && (
          <button className="round" aria-label="Postavke" title="Postavke" onClick={() => setSettings(true)}>
            <Mark of="mode-options" />
          </button>
        )}
        <button className="round" aria-label="Cijeli zaslon" title="Cijeli zaslon" onClick={fullscreen}>
          <svg className="mark" viewBox="0 0 48 48" aria-hidden>
            <path d="M6 18V6h12M30 6h12v12M42 30v12H30M18 42H6V30" fill="none" stroke="currentColor" strokeWidth="6" strokeLinecap="round" strokeLinejoin="round" />
          </svg>
        </button>
      </header>
      {settings
        ? snap.lobby && <Setup lobby={snap.lobby} send={send} conn={conn} rehearse={rehearse} />
        : hero && (
            <>
              {says}
              <div key={hero.id} className="huge" style={{ viewTransitionName: `game-${hero.id}` }}>
                <Buddy of={hero.id} />
              </div>
              <section key={`about-${hero.id}`} className="hero">
                <h2 className={size(hero.title)}>{hero.title}</h2>
                <p>
                  {hero.intro}
                  {hero.problem || empty ? <small>{empty ? 'Igra može krenuti čim netko uđe mobitelom.' : hero.problem}</small> : !suits(hero, snap.players.length) && <small>{`Najbolje za ${best(hero)} igrača`}</small>}
                </p>
                <button className={tonight.length ? 'pill' : 'pill main'} disabled={!!hero.problem || empty} onClick={() => send('Play', [hero.id], 0)}>
                  Igraj
                </button>
                <button className="pill" aria-pressed={tonight.includes(hero.id)} disabled={!!hero.problem} onClick={() => toggle(hero.id)}>
                  {tonight.includes(hero.id) ? 'Makni iz večeri' : 'Dodaj u večer'}
                </button>
              </section>
              <section className="evening" aria-label="Večeras">
                {tonight.length > 0 ? (
                  <>
                    <div className="list">
                      {tonight.map(id => (
                        <button key={id} title={menu.find(g => g.id === id)!.title} aria-label={menu.find(g => g.id === id)!.title} onClick={() => show(id)}>
                          <Buddy of={id} />
                        </button>
                      ))}
                    </div>
                    <span>{`${igre(tonight.length)}, oko ${minutes} min`}</span>
                    <Dial label="Igara" value={tonight.length} min={1} max={Math.max(tonight.length, Math.min(MAX_PARTY, pool(menu, preset ?? 'mix').length))} set={n => dealt(n, tonight, preset ?? 'mix')} />
                    <Dial label="Rundi" value={rounds} min={0} max={MAX_ROUNDS} zero="auto" set={setRounds} />
                    {blocked ? (
                      <span className="why">{`Još ne može krenuti: ${partyProblem}. Timovi se biraju na mobitelu.`}</span>
                    ) : (
                      <button className="pill main" disabled={empty} onClick={() => (send('Play', tonight, rounds), setPicked([]))}>
                        Pokreni večer
                      </button>
                    )}
                    <button className="round" aria-label="Isprazni večer" title="Isprazni večer" onClick={() => (setPicked([]), setPreset(null))}>
                      ×
                    </button>
                  </>
                ) : (
                  <>
                    {/* A party the server was restarted in the middle of: one click picks it up where it stopped. */}
                    {snap.lobby?.resume && (
                      <button className="pill main" onClick={() => send('Resume')}>
                        {`Nastavi party (još ${igre(snap.lobby.resume.games)})`}
                      </button>
                    )}
                    <span>Složi mi večer</span>
                    {(Object.keys(PRESETS) as Preset[]).map(key => (
                      <button key={key} className="pill" onClick={() => choose(key)}>
                        {PRESETS[key].name}
                      </button>
                    ))}
                  </>
                )}
              </section>
              <section className={`shelf-row ${row.length > 9 ? 'full' : ''}`} aria-label={shelf}>
                {row.map(g => (
                  <button key={g.id} className={`${g === hero ? 'on' : ''} ${g.problem ? 'off' : ''}`} aria-pressed={g === hero} onClick={() => setFocus(g.id)}>
                    <span style={g === hero ? undefined : { viewTransitionName: `game-${g.id}` }}>
                      <Buddy of={g.id} />
                    </span>
                    <b className={g.title.length > 15 ? 'long' : ''}>{g.title}</b>
                    {tonight.includes(g.id) && <i>{tonight.indexOf(g.id) + 1}</i>}
                    {!suits(g, snap.players.length) && <u title="Najbolje za toliko igrača">{best(g)}</u>}
                  </button>
                ))}
              </section>
              <Join snap={snap} info={info} send={send} />
            </>
          )}
    </main>
  )
}

/** The way in: everybody who is here, the code to scan and the code to type. */
function Join({ snap, info, send }: { snap: Snapshot; info: HostInfo; send: Send }) {
  const [open, setOpen] = useState(false)
  const config = snap.lobby?.config
  const wifi = config?.wifiName
  const last = snap.lobby?.hall?.last
  return (
    <aside className="join">
      {snap.players.length > 0 && (
        <button className="crowd" aria-expanded={open} aria-label="Igrači" title="Igrači" onClick={() => setOpen(!open)}>
          {snap.players.map(p => (
            <Face key={p.id} avatar={p.avatar} color={p.color} photo={p.photo} />
          ))}
        </button>
      )}
      {open && snap.players.length > 0 && <People snap={snap} send={send} close={() => setOpen(false)} />}
      <div className={wifi ? 'codes two' : 'codes'}>
        {/* With the home network set up there are two steps: onto the Wi-Fi, then into the game. */}
        {wifi && (
          <figure>
            <Qr url={wifiCode(wifi, config?.wifiPassword)} alt="QR kod za Wi-Fi" />
            <figcaption>
              <b>1. Wi-Fi</b>
              <span>{wifi}</span>
            </figcaption>
          </figure>
        )}
        <figure>
          <Qr url={joinUrl(info, snap.code)} />
          {wifi && (
            <figcaption>
              <b>2. Uđi u igru</b>
            </figcaption>
          )}
        </figure>
        <p className="how">
          {!wifi && 'Skeniraj i uđi'}
          <b className="code" title="Kod sobe">
            {snap.code}
          </b>
          <span className="url">{joinOrigin(info).replace(/^https?:\/\//, '')}/play</span>
        </p>
      </div>
      {/* An empty room shows how to get in instead of who won last time. */}
      {snap.players.length === 0 ? (
        <p className="help">
          {info.publicAddress ? 'Radi s bilo koje mreže, i s mobilnim podacima.' : 'Stranica se ne otvara? Mobitel mora biti na istom Wi-Fi-ju, a Windows vatrozid mora dopustiti igru na privatnim mrežama.'}
        </p>
      ) : (
        (last || snap.audience > 0) && (
          <p className="help">
            {last && (
              <>
                Zadnji party: <b>{last.winner}</b>
              </>
            )}
            {snap.audience > 0 && ` · publika: ${snap.audience}`}
          </p>
        )
      )}
      {info.devMode && snap.players.length < MAX_PLAYERS && (
        <button className="help" onClick={() => send('AddBot')}>
          + Bot
        </button>
      )}
    </aside>
  )
}

/** A number set with minus and plus. The lowest value can carry a word instead of the number. */
function Dial({ label, value, min, max, zero, set }: { label: string; value: number; min: number; max: number; zero?: string; set: (n: number) => void }) {
  return (
    <span className="dial">
      {label}
      <button aria-label={`${label}: manje`} disabled={value <= min} onClick={() => set(value - 1)}>
        −
      </button>
      <b aria-live="polite">{zero && value === min ? zero : value}</b>
      <button aria-label={`${label}: više`} disabled={value >= max} onClick={() => set(value + 1)}>
        +
      </button>
    </span>
  )
}

/** Everybody in the room, with what can be done about them. */
function People({ snap, send, close }: { snap: Snapshot; send: Send; close: () => void }) {
  return (
    <div className="people" role="dialog" aria-label="Igrači">
      <ol>
        {snap.players.map(p => (
          <li key={p.id} className={p.connected ? '' : 'offline'}>
            <Face avatar={p.avatar} color={p.color} photo={p.photo} />
            <span>{p.name}</span>
            {p.leader && <em>kapetan</em>}
            {p.team != null && <em title={`Tim ${TEAMS[p.team]}`}>{TEAMS[p.team]}</em>}
            {p.score !== 0 && <b>{p.score}</b>}
            {!p.leader && !p.isBot && (
              <button title="Postavi za kapetana" onClick={() => send('SetLeader', p.id)}>
                Kapetan
              </button>
            )}
            <button aria-label={`Makni ${p.name}`} title="Makni iz sobe" onClick={() => send('RemovePlayer', p.id)}>
              ×
            </button>
          </li>
        ))}
      </ol>
      <div>
        {snap.players.some(p => p.score !== 0) && (
          <button className="pill" onClick={() => send('ClearScores')}>
            Bodovi na nulu
          </button>
        )}
        <button className="pill" onClick={close}>
          Zatvori
        </button>
      </div>
    </div>
  )
}

/** Which voice the commentator has: what the browser on this computer offers for the language of the room. */
function Voices({ volume }: { volume: number }) {
  const voices = useVoices()
  const [name, setName] = useState(savedVoice)
  const chosen = voices.find(v => v.name === name) ?? voices[0]
  const hear = (voice: SpeechSynthesisVoice) => speak([language() === 'en' ? 'Good evening, and welcome to the show.' : 'Dobra večer i dobro došli. Počinjemo!'], voice, volume / 100, () => {})
  if (!chosen)
    return (
      <div className="row">
        <span>
          <b>Glas</b>
          <small>Ovaj preglednik nema glas za jezik igre, pa komentator samo piše. Otvori TV ekran u Microsoft Edgeu ili dodaj hrvatski govor u postavkama Windowsa.</small>
        </span>
      </div>
    )
  return (
    <div className="row">
      <span>
        <b>Glas</b>
        <small>Glas s oznakom Online zvuči prirodnije, ali tekst šalje Microsoftu ili Googleu.</small>
      </span>
      <select
        aria-label="Glas"
        value={chosen.name}
        onChange={e => {
          saveVoice(e.target.value)
          setName(e.target.value)
          hear(voices.find(v => v.name === e.target.value)!)
        }}
      >
        {voices.map(v => (
          <option key={v.name}>{v.name}</option>
        ))}
      </select>
      <button className="try" onClick={() => hear(chosen)}>
        Poslušaj
      </button>
    </div>
  )
}

/**
 * Settings, as a page of the menu: the topics down the left, each saying how things stand, and the topic that is open
 * on the right.
 */
function Setup({ lobby, send, conn, rehearse }: { lobby: LobbyInfo; send: Send; conn: HubConnection | null; rehearse: () => void }) {
  const { config } = lobby
  const [tab, setTab] = useState('pace')
  const update = (patch: Partial<GameConfig>) => send('Configure', { ...config, ...patch })
  const SPEED = ['Opušteno', 'Normalno', 'Brzo']
  const LENGTH = ['Kratko', 'Normalno', 'Dugo']
  type Toggle = [keyof GameConfig, string, string, boolean?]
  const points: Toggle[] = [
    ['scores', 'Igra se na bodove', 'Bez toga nema tablica, samo zabava.'],
    ['phonePoints', 'Bodovi na mobitelu', 'Svatko vidi svoje bodove na mobitelu.', !config.scores],
    ['teamGoal', 'Zajednički cilj', 'Ako ekipa zajedno skupi dovoljno bodova u igri, svi dobivaju bonus.', !config.scores],
  ]
  const flow: Toggle[] = [
    ['finale', 'Brzo finale', 'Deset kratkih pitanja za dvostruke bodove.'],
    ['teams', 'Timski party', 'Bodovi tima su prosjek njegovih igrača.'],
    ['anyoneNext', 'Svi mogu pritisnuti Dalje', 'Inače samo kapetan i laptop.'],
    ['twists', 'Preokreti između igara', 'Nakon tablice karta mijenja pravila sljedeće igre.'],
    ['noTv', 'Igra bez TV-a', 'Pitanja se vide i na mobitelu.'],
    ['midnight', 'Odbrojavanje do ponoći', 'Na Staru godinu TV odbrojava, a igra se pauzira.'],
  ]
  // Off in a new room, so a first evening has little to learn. Each adds something to keep track of.
  const extras: Toggle[] = [
    ['jokers', 'Supermoći i oklade', '50:50, dvostruki bodovi, krađa i oklade.'],
    ['finalWager', 'Ulog na kraju', 'Prije zadnjeg pitanja ulažeš do pola bodova.'],
    ['voteNext', 'Glasanje za igru', 'Svaki drugi put sljedeću igru biraju svi.'],
    ['mini', 'Mini-igre između igara', 'Nakon svake tablice kratka igra na mobitelima.'],
  ]
  const internet: Toggle = ['internet', 'Igra preko interneta', 'QR kod vodi na internetsku adresu. Isključi ako internet zapinje, a svi su na istom Wi-Fi-ju.']
  const on = (toggles: Toggle[]) => toggles.filter(([key]) => config[key]).length
  const dares = config.challenges?.length ?? 0
  const english = config.language === 'en'
  // Every topic: its name, and how things stand there right now.
  const topics: [string, string, ReactNode][] = [
    ['pace', 'Tempo', <>Sat: {SPEED[config.speed]}, igre: {LENGTH[config.length]}</>],
    ['points', 'Bodovi', config.scores ? 'Igra se na bodove' : 'Samo zabava'],
    ['flow', 'Tijek partyja', <>{config.finale ? 'S finalom' : 'Bez finala'}{config.teams && ', u timovima'}</>],
    ['extras', 'Dodaci', on(extras) ? <>{on(extras)} od 4 uključeno</> : 'Sve isključeno'],
    ['sound', 'Zvuk', <>{config.volume ? `${config.volume} %` : 'isključen'}{config.narrator ? ', komentator čita' : ', bez komentatora'}</>],
    ['dares', 'Izazovi', dares ? <>{dares} vlastitih</> : 'Ugrađeni izazovi'],
    ['own', 'Moja pitanja', 'Dolaze prva na red'],
    ['wifi', 'Wi-Fi', config.wifiName || 'Nije upisan'],
    ['lang', 'Jezik', english ? 'English' : 'Hrvatski'],
  ]
  /** A line of text that is saved when it is left, or with Enter. */
  const field = (key: 'wifiName' | 'wifiPassword', label: string, hint: string) => (
    <label className="row">
      <span>
        <b>{label}</b>
        <small>{hint}</small>
      </span>
      <input
        type="text"
        maxLength={63}
        autoComplete="off"
        spellCheck={false}
        defaultValue={config[key] ?? ''}
        onBlur={e => {
          const value = (key === 'wifiName' ? e.target.value.trim() : e.target.value) || null
          if (value !== (config[key] ?? null)) update({ [key]: value })
        }}
        onKeyDown={e => e.key === 'Enter' && e.currentTarget.blur()}
      />
    </label>
  )
  const pick = (key: 'speed' | 'length' | 'autoNext' | 'difficulty', label: string, hint: string, names: string[], values = names.map((_, i) => i)) => (
    <div className="row" role="group" aria-label={label}>
      <span>
        <b>{label}</b>
        <small>{hint}</small>
      </span>
      <span className="seg">
        {names.map((name, i) => (
          <button key={name} className={(config[key] ?? 0) === values[i] ? 'on' : ''} aria-pressed={(config[key] ?? 0) === values[i]} onClick={() => update({ [key]: values[i] })}>
            {name}
          </button>
        ))}
      </span>
    </div>
  )
  const toggle = ([key, label, hint, disabled]: Toggle) => (
    <button key={key} className="row" role="switch" aria-checked={!!config[key]} disabled={disabled} onClick={() => update({ [key]: !config[key] })}>
      <span>
        <b>{label}</b>
        <small>{hint}</small>
      </span>
      <i className="knob" />
    </button>
  )
  return (
    <div className="settings">
      <nav role="tablist">
        {topics.map(([id, name, state]) => (
          <button key={id} role="tab" aria-selected={tab === id} className={tab === id ? 'on' : ''} onClick={() => setTab(id)}>
            <b>{name}</b>
            <small>{state}</small>
          </button>
        ))}
      </nav>
      <section key={tab} className="sheet" role="tabpanel">
        <h2>{topics.find(topic => topic[0] === tab)![1]}</h2>
        {tab === 'pace' && (
          <>
            {pick('speed', 'Sat', 'Koliko vremena ima svako pitanje.', SPEED)}
            {pick('length', 'Duljina igara', 'Koliko pitanja ima jedna igra.', LENGTH)}
            {pick('difficulty', 'Težina pitanja', 'Vrijedi za kvizove koji imaju označenu težinu.', ['Miješano', 'Lakše', 'Teže'])}
            {pick('autoNext', 'Dalje samo od sebe', 'Otkrivanje i tablica idu dalje bez klika.', ['Isključeno', '5 s', '8 s', '12 s'], [0, 5, 8, 12])}
          </>
        )}
        {tab === 'points' && points.map(toggle)}
        {tab === 'flow' && (
          <>
            {flow.map(toggle)}
            <button className="try" onClick={rehearse}>
              Isprobaj odbrojavanje
            </button>
          </>
        )}
        {tab === 'extras' && (
          <>
            <p className="lead">Za ekipu koja igru već zna. Svaki dodatak donosi još nešto na što treba paziti.</p>
            {extras.map(toggle)}
          </>
        )}
        {tab === 'sound' && (
          <>
            <label className="row">
              <span>
                <b>Glasnoća</b>
                <small>Zvukovi igre na TV-u.</small>
              </span>
              <input type="range" min={0} max={100} step={10} value={config.volume} onChange={e => update({ volume: Number(e.target.value) })} />
              <em>{config.volume ? `${config.volume} %` : 'isključen'}</em>
            </label>
            {toggle(['music', 'Glazba', 'U izborniku, dok sat teče i na konačnoj tablici.'])}
            {toggle(['narrator', 'Komentator', 'Čita pitanja naglas i komentira igru.'])}
            {config.narrator && <Voices volume={config.volume} />}
          </>
        )}
        {tab === 'own' && <OwnQuestions conn={conn} />}
        {tab === 'dares' && (
          <label className="dares">
            <small>Svaki u svom retku. Prazno: ugrađeni izazovi.</small>
            <textarea
              maxLength={3000}
              defaultValue={(config.challenges ?? []).join('\n')}
              placeholder="npr. Sljedeću igru igraj stojeći."
              onBlur={e => update({ challenges: e.target.value.split('\n').map(line => line.trim()).filter(Boolean) })}
            />
          </label>
        )}
        {tab === 'wifi' && (
          <>
            {toggle(internet)}
            {field('wifiName', 'Ime mreže', 'Gosti se spoje skeniranjem koda na TV-u.')}
            {field('wifiPassword', 'Lozinka', 'Prazno: mreža bez lozinke.')}
          </>
        )}
        {tab === 'lang' && (
          <>
            <div className="row" role="group" aria-label="Jezik igre">
              <span>
                <b>Jezik igre</b>
                <small>Mijenja jezik ekrana i pitanja. Nekoliko igara postoji samo na hrvatskom.</small>
              </span>
              <span className="seg">
                {(
                  [
                    ['hr', 'Hrvatski'],
                    ['en', 'English'],
                  ] as const
                ).map(([code, name]) => (
                  <button key={code} lang={code} className={(english ? 'en' : 'hr') === code ? 'on' : ''} aria-pressed={(english ? 'en' : 'hr') === code} onClick={() => update({ language: code })}>
                    {name}
                  </button>
                ))}
              </span>
            </div>
          </>
        )}
      </section>
    </div>
  )
}

/** Emoji sent from the phones, flying up across the TV with the sender's name. */
function Reactions({ conn }: { conn: HubConnection | null }) {
  const [items, setItems] = useState<{ id: number; emoji: string; name: string; left: number }[]>([])
  useEffect(() => {
    if (!conn) return
    let next = 0
    const add = (reaction: { emoji: string; name: string }) => {
      const id = next++
      setItems(list => [...list.slice(-24), { id, emoji: reaction.emoji, name: reaction.name, left: 6 + Math.random() * 62 }])
      setTimeout(() => setItems(list => list.filter(item => item.id !== id)), 3200)
      sounds.pop()
    }
    conn.on('reaction', add)
    return () => conn.off('reaction', add)
  }, [conn])
  return (
    <div className="reactions" aria-hidden>
      {items.map(item => (
        <span key={item.id} style={{ left: `${item.left}%` }}>
          {item.emoji}
          <small>{item.name}</small>
        </span>
      ))}
    </div>
  )
}

function Qr({ url, alt }: { url: string; alt?: string }) {
  const [src, setSrc] = useState('')
  useEffect(() => {
    QRCode.toDataURL(url, { margin: 1, width: 720, color: { light: '#0000' } }).then(setSrc)
  }, [url])
  return src ? <img className="qr" src={src} alt={alt ?? `QR kod za ${url}`} /> : <div className="qr" />
}

/** The match clock in the score bug. It changes in place; the last five seconds turn it red and tick. */
function Clock({ snap }: { snap: Snapshot }) {
  const seconds = Math.ceil((useRemaining(snap) ?? 0) / 1000)
  const paused = snap.paused
  useEffect(() => {
    if (seconds > 0 && seconds <= 5 && !paused) sounds.tick()
  }, [seconds, paused])
  return (
    <span className={`clock ${seconds <= 5 ? 'low' : ''}`}>
      {Math.floor(seconds / 60)}:{String(seconds % 60).padStart(2, '0')}
    </span>
  )
}

/** The winner of the evening, or the winners: the face as big as it gets, under the crown. */
function Champion({ players }: { players: PlayerInfo[] }) {
  const best = Math.max(...players.map(p => p.score))
  const winners = players.filter(p => p.score === best).slice(0, 3)
  const names = winners.map(p => p.name).join(' i ')
  return (
    <div className="champion" style={{ '--n': winners.length, '--len': Math.max(8, names.length) } as CSSProperties}>
      <div className="faces">
        <Crown />
        {winners.map(p => (
          <Face key={p.id} avatar={p.avatar} color={p.color} photo={p.photo} mood="win" />
        ))}
      </div>
      <h2>{names}</h2>
      <p>{bodovi(best)}</p>
    </div>
  )
}

function Board({ players, final }: { players: PlayerInfo[]; final?: boolean }) {
  // Start from the standings before this question, then let the rows slide to where they are now.
  const [settled, setSettled] = useState(false)
  useEffect(() => {
    const id = setTimeout(() => setSettled(true), 900)
    return () => clearTimeout(id)
  }, [])
  const shown = (p: PlayerInfo) => (settled ? p.score : p.score - (p.gain ?? 0))
  const order = [...players].sort((a, b) => shown(b) - shown(a))
  // Equal points share a place: two players on 1200 are both second.
  const rank = (p: PlayerInfo) => 1 + players.filter(other => shown(other) > shown(p)).length
  const top = Math.max(1, ...players.map(shown))
  return (
    <div className="board">
      <ol style={{ '--n': players.length, height: `calc(var(--row) * ${players.length})` } as CSSProperties}>
        {players.map(p => {
          const place = order.indexOf(p)
          return (
            <li key={p.id} className={final && rank(p) === 1 ? 'winner' : ''} style={{ transform: `translateY(calc(var(--row) * ${place}))` }}>
              <span className="rank">{rank(p)}.</span>
              <span className="lane">
                <span className="bar" style={{ background: p.color, width: `${25 + (75 * Math.max(0, shown(p))) / top}%` }}>
                  <Face avatar={p.avatar} color={p.color} photo={p.photo} mood={final && settled && rank(p) === 1 ? 'win' : undefined} />
                  {p.name}
                </span>
              </span>
              <span className={`gain ${(p.gain ?? 0) < 0 ? 'loss' : ''}`}>{p.gain ? (p.gain > 0 ? `+${p.gain}` : p.gain) : ''}</span>
              <span className="score">
                <CountUp value={shown(p)} />
              </span>
            </li>
          )
        })}
      </ol>
    </div>
  )
}
