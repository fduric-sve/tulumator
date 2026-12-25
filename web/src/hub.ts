import { HubConnectionBuilder, HubConnectionState, type HubConnection } from '@microsoft/signalr'
import { useEffect, useMemo, useRef, useState } from 'react'
import { flushSync } from 'react-dom'
import type { Snapshot } from './types'
import { setLang } from './i18n'

/** localStorage that never throws (private windows, blocked storage): the game then simply does not remember. */
export const store = {
  get(key: string): string | null {
    try {
      return localStorage.getItem(key)
    } catch {
      return null
    }
  },
  set(key: string, value: string) {
    try {
      localStorage.setItem(key, value)
    } catch {
      // not remembered
    }
  },
  remove(key: string) {
    try {
      localStorage.removeItem(key)
    } catch {
      // nothing to forget
    }
  },
}

// The games played on the map. Its chunk is big, so it is fetched while the game's intro is on, not when the clock runs.
// ponytail: by id, because the snapshot does not say what a game is played with; a map game under a new id still
// works, it just loads the map when its first question arrives.
const MAP_GAMES = ['map']

/**
 * One SignalR connection that reconnects forever (locked phones, refreshed pages, flaky Wi-Fi).
 * `attach` runs after every (re)connect and re-identifies this client to the server with its
 * stored token; it returns false when there is nothing to resume.
 * `trouble` is true while connecting keeps failing, so the screen can say more than "connecting".
 */
export function useHub(attach: (conn: HubConnection) => Promise<boolean>) {
  const [conn, setConn] = useState<HubConnection | null>(null)
  const [snap, setSnap] = useState<Snapshot | null>(null)
  const [online, setOnline] = useState(false)
  const [trouble, setTrouble] = useState(false)
  const attachRef = useRef(attach)
  attachRef.current = attach
  const phase = useRef<string | undefined>(undefined)

  useEffect(() => {
    const c = new HubConnectionBuilder()
      .withUrl('/hub')
      .withAutomaticReconnect({ nextRetryDelayInMilliseconds: ctx => Math.min(500 * 2 ** ctx.previousRetryCount, 4000) })
      .build()
    // Matches the server's keep-alive in Program.cs, so a dead socket is noticed in seconds.
    c.serverTimeoutInMilliseconds = 8000
    c.keepAliveIntervalInMilliseconds = 3000
    let stopped = false
    let busy = false

    // Attaching is also the test that the connection really works: an answer has to come back within a few seconds.
    const check = async () => {
      let timer: ReturnType<typeof setTimeout> | undefined
      const late = new Promise<never>((_, reject) => (timer = setTimeout(() => reject(new Error('no answer')), 4000)))
      try {
        if (!(await Promise.race([attachRef.current(c), late]))) setSnap(null)
      } finally {
        clearTimeout(timer)
      }
      setOnline(true)
      setTrouble(false)
    }
    // Connects (if need be) and attaches, again and again until it works. A connection that is open but does not
    // answer (a phone back from sleep with a dead socket) is closed and opened anew.
    const run = async () => {
      if (busy) return
      busy = true
      while (!stopped) {
        try {
          if (c.state === HubConnectionState.Disconnected) await c.start()
          await check()
          break
        } catch {
          if (stopped) break
          setOnline(false)
          setTrouble(true)
          await c.stop().catch(() => {})
          await new Promise(resolve => setTimeout(resolve, 1500))
        }
      }
      busy = false
    }
    // A phone coming back from sleep may have missed updates on a socket that still looks open.
    const onVisible = () => {
      if (document.visibilityState === 'visible' && c.state === HubConnectionState.Connected) run()
    }

    c.on('state', (state: Snapshot | null) => {
      if (state?.lang) setLang(state.lang) // the room decides the language of every screen in it
      if (state?.phase === 'RoundIntro' && MAP_GAMES.includes(state.round?.id ?? '')) void import('./map')
      // From the menu into a game its drawing flies into the introduction (the same view-transition-name on both).
      const enters = phase.current === 'Lobby' && state?.phase === 'RoundIntro' && state.role === 'host'
      phase.current = state?.phase
      if (enters && document.startViewTransition && document.visibilityState === 'visible') document.startViewTransition(() => flushSync(() => setSnap(state)))
      else setSnap(state)
    })
    c.onreconnecting(() => setOnline(false))
    c.onreconnected(run)
    document.addEventListener('visibilitychange', onVisible)
    setConn(c)
    run()
    return () => {
      stopped = true
      document.removeEventListener('visibilitychange', onVisible)
      c.stop()
    }
  }, [])

  return { conn, snap, online, trouble }
}

const HOLD_LAST = 1100 // Room.HoldLast: how long the last answers stand before the right one lights up

/**
 * The suspense at a reveal: how many wrong answers are still standing, or null when everything may be shown.
 * `skipped` is the holdUntil that somebody did not want to wait for.
 */
export function useHold(snap: Snapshot | null, skipped?: number | null): number | null {
  const until = snap?.holdUntil ?? null
  const endsAt = useMemo(() => (until == null ? 0 : Date.now() + until - snap!.serverNow), [until])
  const step = snap?.holdStepMs || 600
  const left = until === skipped ? 0 : endsAt - Date.now()
  const [, redraw] = useState(0)
  useEffect(() => {
    if (left <= 0) return
    const id = setTimeout(() => redraw(n => n + 1), (left > HOLD_LAST ? (left - HOLD_LAST) % step || step : left) + 10)
    return () => clearTimeout(id)
  })
  return left <= 0 ? null : Math.max(0, Math.ceil((left - HOLD_LAST) / step))
}

/** Milliseconds left in the current timed step, or null. The server keeps the time; this only draws it. */
export const useRemaining = (snap: Snapshot) => useUntil(snap, snap.deadline)
/** Milliseconds until the game moves on by itself, or null when it waits for somebody. */
export const useAutoLeft = (snap: Snapshot) => useUntil(snap, snap.autoAt ?? null)

function useUntil(snap: Snapshot, at: number | null): number | null {
  // Translate the server's time to this device's clock, so a wrong phone clock does not matter.
  const endsAt = useMemo(() => (at == null ? null : Date.now() + at - snap.serverNow), [snap])
  const [, redraw] = useState(0)
  const running = endsAt != null && !snap.paused

  useEffect(() => {
    if (!running) return
    const id = setInterval(() => redraw(n => n + 1), 100)
    return () => clearInterval(id)
  }, [running])

  if (endsAt == null) return null
  return Math.max(0, snap.paused ? at! - snap.serverNow : endsAt - Date.now())
}
