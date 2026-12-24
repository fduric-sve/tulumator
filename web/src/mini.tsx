import type { HubConnection } from '@microsoft/signalr'
import { useEffect, useMemo, useRef, useState, type CSSProperties } from 'react'
import { Face } from './art'
import { useRemaining } from './hub'
import type { InputProps } from './inputs'
import type { HostQuestion, Snapshot } from './types'

// Mini-games between the games. The phone measures by itself and reports a number (hub Progress); the server only
// ranks, so the network never decides who won. Each kind below is one small component.

// ---------- sensors ----------

const SENSORS = 'trivia:sensors'
let working = false
try {
  working = sessionStorage.getItem(SENSORS) === '1'
} catch {
  // no storage: asked again next time
}
/** Whether this phone has shown, in this session, that it gives motion data. */
export const sensorsWork = () => working

type Asking = { requestPermission?: () => Promise<string> }
const sources = () => [globalThis.DeviceMotionEvent, globalThis.DeviceOrientationEvent] as unknown as (Asking | undefined)[]
/** iOS hands out motion data only after a permission asked for from a tap. */
const mustAsk = () => sources().some(source => typeof source?.requestPermission === 'function')
async function permit(): Promise<boolean> {
  try {
    for (const source of sources()) if (typeof source?.requestPermission === 'function' && (await source.requestPermission()) !== 'granted') return false
  } catch {
    return false
  }
  return true
}
/** One real reading within a second and a half: a laptop also fires the event, with nothing in it. */
const moves = () =>
  new Promise<boolean>(done => {
    const stop = (ok: boolean) => {
      removeEventListener('devicemotion', on)
      clearTimeout(timer)
      done(ok)
    }
    const on = (e: DeviceMotionEvent) => e.accelerationIncludingGravity?.x != null && stop(true)
    const timer = setTimeout(() => stop(false), 1500)
    addEventListener('devicemotion', on)
  })
/** Finds out whether motion data arrives; `ask` also asks for the permission (only allowed from a tap). */
async function checkSensors(ask: boolean): Promise<boolean> {
  working = isSecureContext && (!ask || (await permit())) && (await moves())
  try {
    sessionStorage.setItem(SENSORS, working ? '1' : '0')
  } catch {
    // not remembered
  }
  return working
}

/** Adds up how much the acceleration changes from one reading to the next: the measure of shaking, and of keeping still. */
function meter(add: (change: number, e: DeviceMotionEvent) => void) {
  let last: number[] | null = null
  const on = (e: DeviceMotionEvent) => {
    const a = e.accelerationIncludingGravity
    if (a?.x == null) return
    const now = [a.x, a.y ?? 0, a.z ?? 0]
    add(last ? Math.abs(now[0] - last[0]) + Math.abs(now[1] - last[1]) + Math.abs(now[2] - last[2]) : 0, e)
    last = now
  }
  addEventListener('devicemotion', on)
  return () => removeEventListener('devicemotion', on)
}

/** In the phone's menu: turns the motion games on for this phone and tells the server whether it can play them. */
export function SensorButton({ send }: { send: (method: string, ...args: unknown[]) => void }) {
  const [state, setState] = useState<'ask' | 'busy' | 'ok' | 'no'>(working ? 'ok' : 'ask')
  const check = async (ask: boolean) => {
    setState('busy')
    const ok = await checkSensors(ask)
    // A silent first look that finds nothing says nothing: the button is still there to try.
    if (ok || ask) send('Sensors', ok)
    setState(ok ? 'ok' : ask ? 'no' : 'ask')
  }
  useEffect(() => {
    if (working) send('Sensors', true)
    else if (isSecureContext && !mustAsk()) void check(false) // Android gives the data without being asked
  }, [])
  if (state === 'ok') return <p className="hint">Pokret radi</p>
  return (
    <>
      <button className="big quiet upload" disabled={state === 'busy'} onClick={() => void check(true)}>
        Uključi igre na pokret
      </button>
      {state === 'no' && <p className="error">{isSecureContext ? 'Ovaj mobitel ne daje podatke o pokretu.' : 'Senzori rade samo preko HTTPS-a.'}</p>}
    </>
  )
}

// ---------- the phone ----------

type Game = { spec: InputProps['spec']; starts: number; ends: number; report: Report }
type Report = { set: (value: number) => void; finish: (value?: number) => void }

/**
 * Sends the running value about five times a second, and the last one (done) just before the step ends, so that it
 * arrives in time. `live` off: nothing is sent until the game calls finish itself (one measurement, or none).
 */
function useReport(progress: InputProps['progress'], ends: number, live: boolean): Report {
  const state = useRef({ value: 0, sent: -1, done: false })
  const finish = (value?: number) => {
    const s = state.current
    if (s.done) return
    if (value != null) s.value = value
    s.done = true
    progress?.(Math.round(s.value), true)
  }
  useEffect(() => {
    if (!live) return
    const id = setInterval(() => {
      const s = state.current
      if (s.done) return
      if (Date.now() >= ends - 400) return finish()
      if (s.value !== s.sent) progress?.(Math.round((s.sent = s.value)), false)
    }, 200)
    return () => clearInterval(id)
  }, [ends, live])
  return { set: value => !state.current.done && (state.current.value = value), finish }
}

/** Redraws a few times a second while something on screen depends on the time. */
function useTick(ms = 100) {
  const [, redraw] = useState(0)
  useEffect(() => {
    const id = setInterval(() => redraw(n => n + 1), ms)
    return () => clearInterval(id)
  }, [ms])
}

/** The same numbers on every phone from the same seed (mulberry32). */
function random(seed: number) {
  return () => {
    seed = (seed + 0x6d2b79f5) | 0
    let t = Math.imul(seed ^ (seed >>> 15), 1 | seed)
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296
  }
}

const seconds = (ms: number, digits: number) => `${(ms / 1000).toFixed(digits).replace('.', ',')} s`

/** Tap as fast as you can: every finger that comes down counts. */
function Tap({ report }: Game) {
  const [count, setCount] = useState(0)
  return (
    <button
      className="mini-pad"
      onPointerDown={() =>
        setCount(n => {
          report.set(n + 1)
          return n + 1
        })
      }
    >
      {count}
    </button>
  )
}

/** Targets pop up one at a time, in the same places on every phone; each waits a little under a second. */
function Catch({ spec, report }: Game) {
  const spots = useMemo(() => {
    const next = random(spec.seed ?? 1)
    return Array.from({ length: 400 }, () => [8 + next() * 68, 6 + next() * 70])
  }, [spec.seed])
  const [at, setAt] = useState(0)
  const [hits, setHits] = useState(0)
  useEffect(() => {
    const id = setTimeout(() => setAt(at + 1), 900)
    return () => clearTimeout(id)
  }, [at])
  const [left, top] = spots[at % spots.length]
  return (
    <div className="mini-field">
      <b>{hits}</b>
      <button
        key={at}
        aria-label="meta za dodir"
        style={{ left: `${left}%`, top: `${top}%` }}
        onPointerDown={() => {
          report.set(hits + 1)
          setHits(hits + 1)
          setAt(at + 1)
        }}
      />
    </div>
  )
}

/** A stopwatch that hides after three seconds: stop it as close to the target as you can. */
function Timing({ spec, starts, report }: Game) {
  useTick(50)
  const [stopped, setStopped] = useState<number | null>(null)
  const elapsed = Date.now() - starts
  return (
    <button
      className="mini-pad"
      disabled={stopped != null}
      onPointerDown={() => {
        const now = Date.now() - starts
        setStopped(now)
        report.finish(Math.abs(now - (spec.target ?? 0) * 1000))
      }}
    >
      <small>{stopped != null ? `Stao si na ${seconds(stopped, 2)}` : elapsed < 3000 ? seconds(Math.max(0, elapsed), 1) : '?'}</small>
      {stopped == null && 'STOP'}
    </button>
  )
}

/** Red, then green after a wait only the server knew: the time from green to the tap is the result. A tap on red is out. */
function Reaction({ spec, starts, report }: Game) {
  const [green, setGreen] = useState<number | null>(null)
  const [result, setResult] = useState<number | null>(null)
  useEffect(() => {
    const id = setTimeout(() => setGreen(performance.now()), Math.max(0, starts + (spec.delay ?? 2000) - Date.now()))
    return () => clearTimeout(id)
  }, [starts, spec.delay])
  return (
    <button
      className={`mini-pad ${result != null ? '' : green != null ? 'go' : 'stop'}`}
      disabled={result != null}
      onPointerDown={() => {
        const ms = green == null ? 9999 : Math.round(performance.now() - green)
        setResult(ms)
        report.finish(ms)
      }}
    >
      {result != null ? (result >= 9999 ? 'Prerano!' : `${result} ms`) : green != null ? 'SAD!' : 'Čekaj…'}
    </button>
  )
}

/** Shake the phone (the number climbs), or keep it still (nothing to watch, so nobody can tune themselves). */
function Motion({ spec, report }: Game) {
  const still = spec.kind === 'still'
  const total = useRef(0)
  useTick(200)
  useEffect(
    () =>
      meter(change => {
        total.current += change
        // ponytail: keeping still adds up to very little, so it is reported ten times finer to keep players apart.
        report.set(total.current * (still ? 10 : 1))
      }),
    [],
  )
  return <div className="mini-pad idle">{still ? 'Ne miči se' : Math.round(total.current)}</div>
}

/** A ball steered by tilting the phone, pushed about by a wind that is the same for everybody: keep it in the circle. */
function Tilt({ spec, starts, ends, report }: Game) {
  const canvas = useRef<HTMLCanvasElement>(null)
  useEffect(() => {
    const next = random(spec.seed ?? 1)
    const wind = Array.from({ length: 4 }, () => [0.5 + next() * 1.5, next() * 6.28])
    const lean = { x: 0, y: 0 }
    const turn = (e: DeviceOrientationEvent) => {
      lean.x = Math.sin(((e.gamma ?? 0) * Math.PI) / 180)
      lean.y = Math.sin((Math.max(-90, Math.min(90, e.beta ?? 0)) * Math.PI) / 180)
    }
    addEventListener('deviceorientation', turn)
    const ball = { x: 0.5, y: -0.5, vx: 0, vy: 0 }
    const radius = 0.3
    let inside = 0
    let last = performance.now()
    let frame = 0
    const step = (now: number) => {
      const dt = Math.min(0.05, (now - last) / 1000)
      last = now
      const t = (Date.now() - starts) / 1000 // the wind keeps the game's time, so it blows the same on every phone
      // The wind: two slow waves on each axis.
      const wx = 0.5 * Math.sin(t * wind[0][0] + wind[0][1]) + 0.3 * Math.sin(t * wind[1][0] * 2 + wind[1][1])
      const wy = 0.5 * Math.sin(t * wind[2][0] + wind[2][1]) + 0.3 * Math.sin(t * wind[3][0] * 2 + wind[3][1])
      ball.vx = (ball.vx + (lean.x * 6 + wx) * dt) * 0.98
      ball.vy = (ball.vy + (lean.y * 6 + wy) * dt) * 0.98
      ball.x = Math.max(-1, Math.min(1, ball.x + ball.vx * dt))
      ball.y = Math.max(-1, Math.min(1, ball.y + ball.vy * dt))
      if (Math.abs(ball.x) === 1) ball.vx = 0
      if (Math.abs(ball.y) === 1) ball.vy = 0
      const home = Math.hypot(ball.x, ball.y) < radius
      if (home && Date.now() < ends - 400) report.set((inside += dt * 1000))
      const c = canvas.current?.getContext('2d')
      if (c) {
        const size = c.canvas.width
        const px = (v: number) => ((v + 1) / 2) * size
        c.clearRect(0, 0, size, size)
        c.lineWidth = size / 60
        c.strokeStyle = '#17130f'
        c.fillStyle = home ? '#4fd08a' : '#f8e2ae'
        c.beginPath()
        c.arc(size / 2, size / 2, (radius * size) / 2, 0, 6.3)
        c.fill()
        c.stroke()
        c.fillStyle = '#f7b500'
        c.beginPath()
        c.arc(px(ball.x), px(ball.y), size / 22, 0, 6.3)
        c.fill()
        c.stroke()
      }
      frame = requestAnimationFrame(step)
    }
    frame = requestAnimationFrame(step)
    return () => {
      cancelAnimationFrame(frame)
      removeEventListener('deviceorientation', turn)
    }
  }, [])
  return (
    <div className="easel">
      <canvas ref={canvas} className="mini-table" width={600} height={600} />
    </div>
  )
}

const KINDS: Record<string, [game: (props: Game) => React.ReactNode, live: boolean, sensors: boolean]> = {
  tap: [Tap, true, false],
  catch: [Catch, true, false],
  timing: [Timing, false, false],
  reaction: [Reaction, false, false],
  shake: [Motion, true, true],
  still: [Motion, true, true],
  tilt: [Tilt, true, true],
}

/**
 * The phone input "mini". In the "Ready" step (passive) it counts down; in "Play" it runs the game of its kind until
 * the step ends. Times are the server's, moved onto this phone's clock like every other countdown.
 */
export function MiniInput({ spec, clock, progress }: InputProps) {
  const ends = useMemo(() => Date.now() + (clock?.deadline ?? 0) - (clock?.serverNow ?? 0), [clock?.deadline, clock?.serverNow])
  const [Play, live, sensors] = KINDS[spec.kind ?? ''] ?? KINDS.tap
  const report = useReport(progress, ends, live && !spec.passive && !(sensors && !working))
  useTick(spec.passive ? 100 : 1000)
  if (spec.passive) return <div className="mini-pad idle count">{Math.max(1, Math.ceil((ends - Date.now()) / 1000))}</div>
  // Without working sensors there is no result at all: a silent zero would look like a very still (or very lazy) player.
  if (sensors && !working) return <div className="mini-pad idle">Nema senzora</div>
  return <Play spec={spec} starts={ends - (clock?.durationMs ?? 0)} ends={ends} report={report} />
}

// ---------- the TV ----------

type Race = NonNullable<HostQuestion['race']>

/** A result in words, by the kind of game. */
function worth(kind: string, value: number | null): string {
  if (value == null) return '–'
  if (kind === 'timing') return seconds(value, 2)
  if (kind === 'tilt') return seconds(value, 1)
  if (kind === 'reaction') return value >= 9999 ? 'prerano' : `${value} ms`
  return String(value)
}

/**
 * The race on the TV: a lane per player, moving with the values the phones report (hub "progress", live, like the
 * strokes of a drawing). Where watching would give the game away (hidden) a lane only says whether its player is done.
 * At the reveal the lanes stand in the order of their places.
 */
/** The big 3-2-1 on the TV before a mini-game starts (the server sends no race yet). */
export function ReadyCount({ snap }: { snap: Snapshot }) {
  const left = useRemaining(snap)
  return <p className="race-count">{Math.max(1, Math.ceil((left ?? 0) / 1000))}</p>
}

export function Race({ race, snap, conn }: { race: Race; snap: Snapshot; conn: HubConnection | null }) {
  const [live, setLive] = useState<Record<string, number>>({})
  useEffect(() => setLive({}), [race]) // a new state from the server is the truth again
  useEffect(() => {
    if (!conn) return
    const on = (p: { id: string; value: number }) => setLive(now => ({ ...now, [p.id]: p.value }))
    conn.on('progress', on)
    return () => conn.off('progress', on)
  }, [conn])

  const value = (lane: Race['lanes'][number]) => live[lane.id] ?? lane.value
  const most = Math.max(1, ...race.lanes.map(lane => value(lane) ?? 0))
  const placed = race.lanes.some(lane => lane.place != null)
  // How far a lane's colour runs: with the number, or against it where the lowest number wins.
  const share = (v: number | null) => (v == null ? 0 : race.lowerWins ? 1 - Math.min(1, v / most) : Math.max(0, v) / most)
  const lanes = placed ? [...race.lanes].sort((a, b) => (a.place ?? 99) - (b.place ?? 99)) : race.lanes
  return (
    <div className="race" style={{ '--n': lanes.length } as CSSProperties}>
      {lanes.map(lane => {
        const player = snap.players.find(p => p.id === lane.id)
        const v = value(lane)
        return (
          <div key={lane.id} className={lane.place === 1 ? 'first' : ''}>
            <b>{lane.place != null ? `${lane.place}.` : lane.done ? '✓' : ''}</b>
            <span className="lane">
              <span className="bar" style={{ background: lane.color, width: race.hidden && !placed ? '32%' : `${32 + 68 * share(v)}%` }}>
                <Face avatar={player?.avatar ?? 0} color={lane.color} photo={player?.photo} />
                {lane.name}
              </span>
            </span>
            <u>{race.hidden && !placed ? '…' : worth(race.kind, v)}</u>
          </div>
        )
      })}
    </div>
  )
}

// ---------- /senzori: what this phone's sensors give, for trying real phones ----------

export function SensorPage() {
  const [granted, setGranted] = useState<boolean | null>(null)
  const seen = useRef({ events: 0, shake: 0, a: [0, 0, 0], r: [0, 0, 0], o: [0, 0, 0] })
  useTick(250)
  useEffect(() => {
    const turn = (e: DeviceOrientationEvent) => (seen.current.o = [e.alpha ?? 0, e.beta ?? 0, e.gamma ?? 0])
    addEventListener('deviceorientation', turn)
    const stop = meter((change, e) => {
      const s = seen.current
      s.events++
      s.shake += change
      s.a = [e.accelerationIncludingGravity?.x ?? 0, e.accelerationIncludingGravity?.y ?? 0, e.accelerationIncludingGravity?.z ?? 0]
      s.r = [e.rotationRate?.alpha ?? 0, e.rotationRate?.beta ?? 0, e.rotationRate?.gamma ?? 0]
    })
    return () => {
      stop()
      removeEventListener('deviceorientation', turn)
    }
  }, [])
  const s = seen.current
  const three = (values: number[]) => values.map(v => v.toFixed(1)).join('  ')
  return (
    <div className="phone">
      <div className="body sensors">
        <div className="label">Senzori</div>
        <p>
          Sigurna veza (HTTPS) <b>{isSecureContext ? '✓' : '✗'}</b>
        </p>
        <p>
          Dopuštenje <b>{!mustAsk() ? 'ne treba' : granted == null ? 'treba ga dati' : granted ? 'dano' : 'odbijeno'}</b>
        </p>
        {mustAsk() && (
          <button className="big" onClick={() => void permit().then(setGranted)}>
            Dopusti senzore
          </button>
        )}
        <p>
          Događaja <b>{s.events}</b>
        </p>
        <p>
          Ubrzanje <b>{three(s.a)}</b>
        </p>
        <p>
          Rotacija <b>{three(s.r)}</b>
        </p>
        <p>
          Orijentacija <b>{three(s.o)}</b>
        </p>
        <p>
          Mjera trešnje <b>{Math.round(s.shake)}</b>
        </p>
        <button className="big quiet" onClick={() => (seen.current.shake = 0)}>
          Na nulu
        </button>
      </div>
    </div>
  )
}
