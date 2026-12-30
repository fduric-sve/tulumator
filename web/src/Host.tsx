import QRCode from 'qrcode'
import { useEffect, useRef, useState, type CSSProperties, type ReactNode } from 'react'
import type { HubConnection } from '@microsoft/signalr'
import { Buddy, Crown, Face, Mark, tint } from './art'
import { Confetti } from './confetti'
import { bodovi, igre, language } from './i18n'
import { OwnQuestions } from './own'
import { store, useAutoLeft, useHold, useHub, useRemaining } from './hub'
import { Midnight } from './midnight'
import { deal, pool, PRESETS, suits, type Preset } from './party'
import { keepResult } from './picture'
import { Still } from './draw'
import { QuestionView } from './QuestionView'
import { music, ownSounds, setVolume, sounds, useAudioLocked } from './sound'
import type { GameConfig, LobbyInfo, MenuItem, PlayerInfo, Snapshot } from './types'

const MAX_PARTY = 12 // as many tiles as the menu shows at once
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
  // What the lineup shows: until the answer is out, the points from before it.
  const points = (p: PlayerInfo) => (held ? p.score - (p.gain ?? 0) : p.score)
  const top = Math.max(...players.map(points))
  // The leader on top; equal points keep the order in which they joined.
  const standings = snap.showPoints ? [...players].sort((a, b) => points(b) - points(a)) : players

  return (
    <div className="host">
      {phase === 'Lobby' ? (
        <Lobby snap={snap} info={info} send={send} conn={conn} rehearse={() => setRehearsal(Date.now() + 15_000)} />
      ) : (
        <>
          {/* Score bug: where the evening is, what is being asked for, and the clock. */}
          <header className="bug">
            {round && !BETWEEN_GAMES.includes(phase) ? (
              <>
                {/* A mini-game between two games belongs to neither: no shelf and no question counter. */}
                {round.interlude ? (
                  <span>Mini-igra</span>
                ) : (
                  <>
                    <span>{round.category}</span>
                    <span>
                      {round.title}
                      {phase !== 'RoundIntro' && !round.tiebreak && ` ${round.questionIndex + 1}/${round.questionCount}`}
                    </span>
                  </>
                )}
                {round.multiplier > 1 && <span className="hot">bodovi ×{round.multiplier}</span>}
                {snap.twist && <span className="hot">{snap.twist.title}</span>}
              </>
            ) : (
              <span>Tulumator</span>
            )}
            {question?.title && <span>{question.title}</span>}
            {timed && <Clock snap={snap} />}
          </header>

          <main>
            {phase === 'RoundIntro' && round && (
              <div className="intro">
                <Buddy of={round.id} />
                <div>
                  <h1>{round.title}</h1>
                  {round.tiebreak ? (
                    <p className="meta">Razigravanje</p>
                  ) : (
                    <p className="meta">
                      Igra {round.gameIndex + 1}/{round.gameCount}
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
            {question?.prompt && round && phase !== 'RoundPick' && <OnAir snap={snap} of={round.id} held={held} />}
            {question && <QuestionView key={`${round?.index}-${round?.questionIndex}`} q={question} snap={snap} conn={conn} standing={standing} act={action => send('HostAction', action)} />}
            {inStep && phase !== 'Ready' && question && !onScreen(question) && <Crowd snap={snap} />}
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
            {phase === 'Scoreboard' && <Board players={players} title={`Tablica nakon igre ${round?.title ?? ''}`} />}
            {phase === 'FinalResults' && recap && (
              <div className="board hits">
                <h1>Hitovi večeri</h1>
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
            {phase === 'FinalResults' && !recap && <Board players={players} title="Konačna tablica" final />}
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

          {/* The players stay on air with their points; the dot fills when the answer is in, and the leader is lit. */}
          {phase !== 'Scoreboard' && phase !== 'FinalResults' && (
            <aside className="lineup" style={{ '--n': players.length } as CSSProperties}>
              <p>
                Igrači{snap.audience > 0 && ` · publika ${snap.audience}`} <span>{snap.showPoints ? 'bodovi' : `soba ${snap.code}`}</span>
              </p>
              {/* What everybody is playing for together in this game: a bar that fills. */}
              {snap.goal && (
                <>
                  <p className={snap.goal.done ? 'goal done' : 'goal'}>
                    {snap.goal.done ? `Cilj ispunjen! +${snap.goal.bonus} svima` : 'Zajednički cilj'}
                    {!snap.goal.done && (
                      <strong>
                        {snap.goal.reached} / {snap.goal.target}
                      </strong>
                    )}
                  </p>
                  <i className="goalbar">
                    <i style={{ width: `${Math.min(100, (100 * snap.goal.reached) / (snap.goal.target || 1))}%` }} />
                  </i>
                </>
              )}
              {/* The rows stay put in the page and slide to their place, so an overtaking is seen. */}
              {players.map((p, i) => {
                const reveal = phase === 'Reveal' && !held
                const lit = reveal ? (p.gain ?? 0) > 0 : p.answered
                const marked = reveal || p.answered || p.waiting
                return (
                  <div key={p.id} style={{ transform: `translateY(calc((var(--row) + 1cqh) * ${standings.indexOf(p) - i}))` }} className={`${p.connected ? '' : 'offline'} ${marked ? (lit ? 'in' : 'out') : ''} ${snap.showPoints && points(p) > 0 && points(p) === top ? 'lead' : ''}`}>
                    <Face avatar={p.avatar} color={p.color} photo={p.photo} mood={!reveal || !p.gain ? undefined : p.gain > 0 ? 'win' : 'low'} />
                    {/* The name on a line of its own, so the badges under it never push it out. */}
                    <span>
                      <i className={p.name.length > 8 ? 'long' : ''}>{p.name}</i>
                      {(p.jokers.length > 0 || p.streak >= 3 || p.fans > 0) && (
                        <small>
                          {p.jokers.map(j => (
                            <em key={j}>{JOKER_BADGES[j]}</em>
                          ))}
                          {!held && p.streak >= 3 && <em className="hot">niz {p.streak}</em>}
                          {p.fans > 0 && <em className="fans">navija {p.fans}</em>}
                        </small>
                      )}
                    </span>
                    {snap.showPoints && (
                      <u>
                        {reveal && !!p.gain && <small className={p.gain < 0 ? 'loss' : ''}>{p.gain > 0 ? `+${p.gain}` : p.gain}</small>}
                        <CountUp value={points(p)} />
                      </u>
                    )}
                    {marked && <b aria-label={reveal ? (lit ? 'osvojio bodove' : 'bez bodova') : lit ? 'odgovor je stigao' : 'čekamo odgovor'} />}
                  </div>
                )
              })}
            </aside>
          )}
        </>
      )}

      {/* The way back in for a phone that dropped out: the same address, the same name. */}
      {phase !== 'Lobby' && (
        <div className="rejoin">
          <Qr url={joinUrl(info, snap.code)} />
          <span>
            Soba <b>{snap.code}</b>
          </span>
        </div>
      )}

      <nav className="controls" aria-label="Kontrole voditelja">
        {phase === 'Lobby' ? (
          <>
            {players.some(p => p.score !== 0) && <button onClick={() => send('ClearScores')}>Bodovi na nulu</button>}
          </>
        ) : (
          <button className="primary" title="Razmak ili Enter" disabled={snap.paused} onClick={next}>
            {timed ? 'Završi korak' : phase === 'FinalResults' || (phase === 'Scoreboard' && snap.single) ? 'Natrag u izbornik' : 'Dalje'}
            <AutoLeft snap={snap} />
          </button>
        )}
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
        {phase !== 'Lobby' && <button onClick={() => setPanel(panel === 'adjust' ? null : 'adjust')}>Bodovi ±</button>}
        {phase !== 'Lobby' && phase !== 'FinalResults' && (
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
        <button onClick={() => (document.fullscreenElement ? document.exitFullscreen() : document.documentElement.requestFullscreen())}>Cijeli zaslon</button>
        {info.devMode && (
          <button disabled={players.length >= MAX_PLAYERS} onClick={() => send('AddBot')}>
            + Bot
          </button>
        )}
      </nav>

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

/** Whether a step has something of its own to look at under the question. */
const onScreen = (q: NonNullable<Snapshot['question']>) => !!(q.options || q.answers?.length || q.image || q.map || q.strokes || q.grid || q.gallery || q.race || q.flash)

/** While everybody writes or draws on the phone: who is still at it (and sweating in the last seconds) and who is done. */
function Crowd({ snap }: { snap: Snapshot }) {
  const remaining = useRemaining(snap)
  const low = remaining != null && remaining <= 5000
  const busy = snap.players.filter(p => p.answered || p.waiting)
  return (
    <div className="crowd" aria-hidden>
      {/* Nobody hands in a drawing, it just runs until time is up: then everybody is at it. */}
      {(busy.length ? busy : snap.players).map(p => (
          <span key={p.id} className={p.answered ? 'done' : ''}>
            <Face avatar={p.avatar} color={p.color} photo={p.photo} mood={p.answered ? 'win' : low ? 'low' : undefined} />
            <i>{p.answered ? '✓' : '…'}</i>
            <b>{p.name}</b>
          </span>
        ))}
    </div>
  )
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

/** The game's object over the question card: nervous in the last five seconds, hops at the reveal. */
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

const MODES = [
  ['mix', 'Remix party', 'Nasumične igre. Ti biraš koliko igara i koliko rundi.'],
  ['custom', 'Custom party', 'Sam složi koje će se igre igrati.'],
  ['single', 'Single party', 'Odaberi jednu igru i odmah je igraj.'],
  ['options', 'Postavke', 'Sat, duljina igara, bodovi, supermoći i zvuk.'],
] as const
type View = 'home' | 'mix' | 'custom' | 'single' | 'options'

/** The main menu: four choices under the title, and behind three of them the games to pick from. */
function Lobby({ snap, info, send, conn, rehearse }: { snap: Snapshot; info: HostInfo; send: Send; conn: HubConnection | null; rehearse: () => void }) {
  const [view, setView] = useState<View>('home')
  // The games of the party being put together, in order (mix and custom).
  const [picked, setPicked] = useState<string[]>([])
  // The game under the pointer is explained in the strip below the tiles.
  const [hover, setHover] = useState<string | null>(null)
  const [tab, setTab] = useState('')
  // Remix party: questions in every game; 0 leaves each game its own length.
  const [rounds, setRounds] = useState(0)
  const origin = joinOrigin(info)
  const url = joinUrl(info, snap.code)
  const leader = snap.players.find(p => p.leader)
  const wifi = snap.lobby?.config.wifiName
  const menu = snap.menu ?? []
  const partyProblem = snap.lobby?.partyProblem
  const shown = menu.find(g => g.id === hover)
  // One tab per shelf: the two party shelves, then the quiz categories.
  const groups = [...new Set(menu.map(g => g.group))]
  const group = groups.includes(tab) ? tab : (groups[0] ?? '')
  const title = (id: string) => menu.find(g => g.id === id)?.title

  // Remix party: what the games are drawn from (see party.ts).
  const [preset, setPreset] = useState<Preset>('mix')
  const mostGames = Math.min(MAX_PARTY, pool(menu, preset).length)
  /** Deals a party of that many games: the ones kept stay, the rest are drawn at random. */
  const dealt = (count: number, keep: string[] = [], from = preset) => setPicked(deal(menu, Math.min(count, MAX_PARTY), snap.players.length, from, keep))
  const shuffle = () => dealt(picked.length || PRESETS[preset].games)
  /** A preset sets what is dealt and where the two dials stand; they can be turned afterwards. */
  const choose = (next: Preset) => {
    setPreset(next)
    setRounds(PRESETS[next].rounds)
    dealt(PRESETS[next].games, [], next)
  }
  const open = (mode: (typeof MODES)[number][0]) => {
    if (mode === 'mix') dealt(PRESETS[preset].games)
    else setPicked([])
    setTab('') // every choice opens on the first shelf
    setView(mode)
  }
  const start = (ids: string[]) => {
    send('Play', ids, view === 'mix' ? rounds : 0)
    setView('home')
    setPicked([])
  }
  // Nobody in the room yet: the games are there to look at, not to start.
  const empty = snap.players.length === 0
  const click = (id: string) => {
    if (view === 'single') empty || start([id])
    else setPicked(picked.includes(id) ? picked.filter(x => x !== id) : [...picked, id])
  }
  // Roughly how long the party being put together takes: every question with its reveal, plus the intro and the table
  // of each game, plus the finale.
  const minutes = Math.max(
    1,
    Math.round(
      picked.reduce((sum, id) => {
        const game = menu.find(g => g.id === id)
        return game ? sum + (view === 'mix' && rounds > 0 ? rounds : game.questions) * game.questionSeconds + 45 : sum
      }, picked.length > 1 && snap.lobby?.config.finale ? 150 : 0) / 60,
    ),
  )
  const tiles = view === 'mix' ? picked.map(id => menu.find(g => g.id === id)).filter(g => g != null) : menu.filter(g => g.group === group)

  return (
    <main className="lobby">
      <section className="menu">
        {view === 'home' ? (
          <>
            <div className="hero">
              <h1>Tulumator</h1>
              <Crew snap={snap} send={send} />
            </div>
            <div className="modes">
              {/* A party the server was restarted in the middle of: one click picks it up where it stopped. */}
              {snap.lobby?.resume && (
                <button className="mode resume" onClick={() => send('Resume')}>
                  <Mark of="mode-single" />
                  <b>Nastavi party</b>
                  <span>{`još ${igre(snap.lobby.resume.games)}`}</span>
                </button>
              )}
              {MODES.map(([mode, name, about]) => (
                <button key={mode} className="mode" style={tint(`mode-${mode}`)} onClick={() => open(mode)}>
                  <Mark of={`mode-${mode}`} />
                  <b>{name}</b>
                  <span>{about}</span>
                </button>
              ))}
            </div>
          </>
        ) : view === 'options' ? (
          <>
            <div className="subhead">
              <button onClick={() => setView('home')}>Natrag</button>
              <h1>Postavke</h1>
            </div>
            {snap.lobby && <Setup lobby={snap.lobby} send={send} conn={conn} rehearse={rehearse} />}
          </>
        ) : (
          <>
            <div className="subhead">
              <button onClick={() => setView('home')}>Natrag</button>
              <h1>{MODES.find(m => m[0] === view)![1]}</h1>
              {view === 'mix' && <button onClick={shuffle}>Promiješaj</button>}
              {view !== 'single' && picked.length > 0 && <span className="eta">oko {minutes} min</span>}
              {view !== 'single' && (
                <button className="go" disabled={picked.length === 0 || !!partyProblem || empty} onClick={() => start(picked)}>
                  Pokreni ({picked.length})
                </button>
              )}
            </div>
            {view === 'mix' && (
              <div className="dials">
                <span className="presets" role="group">
                  {(Object.keys(PRESETS) as Preset[]).map(key => (
                    <button key={key} className={key === preset ? 'on' : ''} aria-pressed={key === preset} onClick={() => choose(key)}>
                      {PRESETS[key].name}
                    </button>
                  ))}
                </span>
                <Dial label="Broj igara" value={picked.length} min={1} max={mostGames} set={n => dealt(n, picked)} />
                <Dial label="Rundi po igri" value={rounds} min={0} max={MAX_ROUNDS} zero="kako igra kaže" set={setRounds} />
              </div>
            )}
            {/* Picking games: the shelves down the left, each with the mark of its category, and its games beside. */}
            <div className={view === 'mix' ? 'deck' : 'deck picker'}>
            {view !== 'mix' && (
              <div className="shelves" role="tablist">
                {groups.map(name => {
                  const count = picked.filter(id => menu.find(g => g.id === id)?.group === name).length
                  return (
                    <button key={name} role="tab" aria-selected={name === group} className={name === group ? 'on' : ''} style={tint(name, name)} onClick={() => setTab(name)}>
                      <span className="chip">
                        <Mark of={name} group={name} />
                      </span>
                      <span>{name}</span>
                      {count > 0 && <i>{count}</i>}
                    </button>
                  )
                })}
              </div>
            )}
            <div className="tiles">
              {tiles.map(g => {
                const place = view === 'single' ? -1 : picked.indexOf(g.id)
                return (
                  <button
                    key={g.id}
                    className={`tile ${place >= 0 ? 'on' : ''}`}
                    style={tint(g.id, g.group)}
                    disabled={!!g.problem}
                    onClick={() => click(g.id)}
                    onMouseEnter={() => setHover(g.id)}
                    onMouseLeave={() => setHover(null)}
                    onFocus={() => setHover(g.id)}
                    onBlur={() => setHover(null)}
                  >
                    <Buddy of={g.id} />
                    {place >= 0 && <i>{place + 1}</i>}
                    {g.problem ? (
                      <small>{g.problem}</small>
                    ) : (
                      <span className="tags">
                        {/* Where the game says how many it is best with: a warning when tonight's company is not that. */}
                        {view !== 'mix' && best(g) && (
                          <u className={suits(g, snap.players.length) ? '' : 'warn'} title="Najbolje za toliko igrača">
                            {best(g)}
                          </u>
                        )}
                        {g.mode === 'pairs' && <em>u parovima</em>}
                      </span>
                    )}
                    <b>{g.title}</b>
                  </button>
                )
              })}
            </div>
            </div>
            <div className="sheet info">
              {shown ? (
                <>
                  <h2>{shown.title}</h2>
                  <p>{shown.intro}</p>
                </>
              ) : empty ? (
                <>
                  <h2>Još nema igrača</h2>
                  <p>Igre možeš razgledati. Pokrenuti se mogu čim se netko spoji mobitelom.</p>
                </>
              ) : view === 'single' ? (
                <>
                  <h2>Jedna igra</h2>
                  <p>Klikni igru i ona odmah kreće{leader ? `. ${leader.name} kao kapetan to može i na mobitelu` : ''}. Bodovi ostaju za sljedeću igru.</p>
                </>
              ) : view === 'custom' && picked.length > 0 && !partyProblem ? (
                <>
                  {/* The party so far, in playing order; a click throws a game out. */}
                  <h2>Redom</h2>
                  <ol className="order">
                    {picked.map((id, i) => (
                      <li key={id}>
                        <button style={tint(id, menu.find(g => g.id === id)?.group)} title="Izbaci iz partyja" onClick={() => click(id)}>
                          <i>{i + 1}</i>
                          <span>{title(id)}</span>
                        </button>
                      </li>
                    ))}
                  </ol>
                </>
              ) : (
                <>
                  <h2>Party</h2>
                  <p>
                    {partyProblem
                      ? `Timski party još ne može krenuti: ${partyProblem}. Timovi se biraju na mobitelu.`
                      : picked.length
                      ? `Prva je ${title(picked[0])}, a svaku sljedeću bira tko je zadnji. Bodovi kreću od nule i zbrajaju se.`
                      : 'Klikni igre koje želiš, s bilo koje police, pa „Pokreni”.'}
                    {view === 'mix' && picked.length > 0 && ' Klik na igru je izbacuje.'}
                    {view === 'mix' && rounds > 0 && ' Igra koja nema toliko pitanja traje kraće.'}
                  </p>
                </>
              )}
            </div>
          </>
        )}
      </section>
      <aside className={wifi ? 'sheet door wifi' : 'sheet door'}>
        {/* With the home network set up, the door has two steps: onto the Wi-Fi, then into the game. */}
        {wifi && (
          <div className="net">
            <Qr url={wifiCode(wifi, snap.lobby?.config.wifiPassword)} alt="QR kod za Wi-Fi" />
            <p>
              <b>1. Spoji se na Wi-Fi</b>
              <span>{wifi}</span>
            </p>
          </div>
        )}
        {wifi && (
          <p>
            <b>2. Uđi u igru</b>
          </p>
        )}
        <Qr url={url} />
        {!wifi && <p>Skeniraj ili otvori</p>}
        <p className={info.publicAddress ? 'url long' : 'url'}>{origin.replace(/^https?:\/\//, '')}/play</p>
        {!wifi && <p>Kod sobe</p>}
        <p className="code">{snap.code}</p>
        {/* An empty room shows how to get in instead of who won last time: there is room for one of the two. */}
        {!wifi && !empty && snap.lobby?.hall?.last && (
          <p className="hall">
            Zadnji party: <b>{snap.lobby.hall.last.winner}</b>
            {snap.lobby.hall.wins[0] && ` · najviše pobjeda: ${snap.lobby.hall.wins.map(w => `${w.name} ${w.wins}`).join(', ')}`}
          </p>
        )}
        {!wifi && info.publicAddress && <p className="help">Radi s bilo koje mreže, i s mobilnim podacima.</p>}
        {!wifi && empty && !info.publicAddress && <p className="help">Stranica se ne otvara? Mobitel mora biti na istom Wi-Fi-ju, a Windows vatrozid mora dopustiti igru na privatnim mrežama.</p>}
        <p className="plan">
          Igrača: {snap.players.length}/{MAX_PLAYERS}
          {snap.audience > 0 && ` · publika: ${snap.audience}`}
        </p>
      </aside>
    </main>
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

/** Who is in the room, with their faces, teams and points. Everybody carries a small button that takes them out again. */
function Crew({ snap, send }: { snap: Snapshot; send: Send }) {
  return (
    <div className="crew">
      {snap.players.map(p => (
        <span key={p.id} className={p.connected ? '' : 'offline'}>
          <Face avatar={p.avatar} color={p.color} photo={p.photo} />
          {p.name}
          {p.score !== 0 && <b>{p.score}</b>}
          {p.leader && <em>kapetan</em>}
          {p.team != null && <em>Tim {TEAMS[p.team]}</em>}
          {!p.leader && !p.isBot && (
            <button className="cap" aria-label={`Kapetan: ${p.name}`} title="Postavi za kapetana" onClick={() => send('SetLeader', p.id)}>
              K
            </button>
          )}
          <button aria-label={`Makni ${p.name}`} title="Makni iz sobe" onClick={() => send('RemovePlayer', p.id)}>
            ×
          </button>
        </span>
      ))}
      {snap.players.length === 0 && <span className="wait">Čekamo prve igrače…</span>}
    </div>
  )
}

/**
 * Settings, as a page of the menu: the topics down the left as big bars, each saying how things stand, and the topic
 * that is open on the right.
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
  // Every topic: its colour, its name, and how things stand there right now.
  const topics: [string, string, string, ReactNode][] = [
    ['pace', '#e0218a', 'Tempo', <>Sat: {SPEED[config.speed]}, igre: {LENGTH[config.length]}</>],
    ['points', '#0a8fd6', 'Bodovi', config.scores ? 'Igra se na bodove' : 'Samo zabava'],
    ['flow', '#087f55', 'Tijek partyja', <>{config.finale ? 'S finalom' : 'Bez finala'}{config.teams && ', u timovima'}</>],
    ['extras', '#c2255c', 'Dodaci', on(extras) ? <>{on(extras)} od 4 uključeno</> : 'Sve isključeno'],
    ['sound', '#3b3350', 'Zvuk', <>{config.volume ? `${config.volume} %` : 'isključen'}{config.music ? ', s glazbom' : ', bez glazbe'}</>],
    ['dares', '#e8590c', 'Izazovi', dares ? <>{dares} vlastitih</> : 'Ugrađeni izazovi'],
    ['own', '#2643e9', 'Moja pitanja', 'Dolaze prva na red'],
    ['wifi', '#0e9488', 'Wi-Fi', config.wifiName || 'Nije upisan'],
    ['lang', '#7a3ff2', 'Jezik', english ? 'English' : 'Hrvatski'],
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
        {topics.map(([id, color, name, state]) => (
          <button key={id} role="tab" aria-selected={tab === id} className={tab === id ? 'on' : ''} style={{ '--c': color } as CSSProperties} onClick={() => setTab(id)}>
            <b>{name}</b>
            <small>{state}</small>
          </button>
        ))}
      </nav>
      <section key={tab} className="sheet" role="tabpanel">
        <h2>{topics.find(topic => topic[0] === tab)![2]}</h2>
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

function Board({ players, title, final }: { players: PlayerInfo[]; title: string; final?: boolean }) {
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
      <h1>{title}</h1>
      <ol style={{ '--n': players.length, height: `calc(var(--row) * ${players.length})` } as CSSProperties}>
        {players.map(p => {
          const place = order.indexOf(p)
          return (
            <li key={p.id} className={final && rank(p) === 1 ? 'winner' : ''} style={{ transform: `translateY(calc(var(--row) * ${place}))` }}>
              <span className="rank">{rank(p)}.</span>
              <span className="lane">
                <span className="bar" style={{ background: p.color, width: `${25 + (75 * Math.max(0, shown(p))) / top}%` }}>
                  {final && rank(p) === 1 && settled && <Crown />}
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
