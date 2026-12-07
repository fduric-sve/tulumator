import { HubConnectionBuilder, HubConnectionState, type HubConnection } from '@microsoft/signalr'
import { useEffect, useMemo, useRef, useState } from 'react'
import type { Snapshot } from './types'
import { setLang } from './i18n'

/**
 * One SignalR connection that reconnects forever (locked phones, refreshed pages, flaky Wi-Fi).
 * `attach` runs after every (re)connect and re-identifies this client to the server with its
 * stored token; it returns false when there is nothing to resume.
 */
export function useHub(attach: (conn: HubConnection) => Promise<boolean>) {
  const [conn, setConn] = useState<HubConnection | null>(null)
  const [snap, setSnap] = useState<Snapshot | null>(null)
  const [online, setOnline] = useState(false)
  const attachRef = useRef(attach)
  attachRef.current = attach

  useEffect(() => {
    const c = new HubConnectionBuilder()
      .withUrl('/hub')
      .withAutomaticReconnect({ nextRetryDelayInMilliseconds: ctx => Math.min(500 * 2 ** ctx.previousRetryCount, 4000) })
      .build()
    let stopped = false

    const up = async () => {
      try {
        if (!(await attachRef.current(c))) setSnap(null)
        setOnline(true)
      } catch {
        // Connection dropped mid-attach; the next reconnect runs this again.
      }
    }
    const start = async () => {
      while (!stopped) {
        try {
          await c.start()
          await up()
          return
        } catch {
          await new Promise(resolve => setTimeout(resolve, 1500))
        }
      }
    }
    // A phone coming back from sleep may have missed updates on a socket that still looks open.
    const onVisible = () => {
      if (document.visibilityState === 'visible' && c.state === HubConnectionState.Connected) up()
    }

    c.on('state', (state: Snapshot | null) => {
      if (state?.lang) setLang(state.lang) // the room decides the language of every screen in it
      setSnap(state)
    })
    c.onreconnecting(() => setOnline(false))
    c.onreconnected(up)
    document.addEventListener('visibilitychange', onVisible)
    setConn(c)
    start()
    return () => {
      stopped = true
      document.removeEventListener('visibilitychange', onVisible)
      c.stop()
    }
  }, [])

  return { conn, snap, online }
}

/** Whether the mini-game's button is open yet. Like the clock, the server's time is translated to this device's. */
export function useMiniOpen(snap: Snapshot): boolean {
  const at = useMemo(() => (snap.mini ? Date.now() + snap.mini.openAt - snap.serverNow : null), [snap])
  const [, redraw] = useState(0)
  useEffect(() => {
    if (at == null) return
    const id = setTimeout(() => redraw(n => n + 1), Math.max(0, at - Date.now()) + 20)
    return () => clearTimeout(id)
  }, [at])
  return at != null && Date.now() >= at
}

/** Milliseconds left in the current timed step, or null. The server keeps the time; this only draws it. */
export function useRemaining(snap: Snapshot): number | null {
  // Translate the server's deadline to this device's clock, so a wrong phone clock does not matter.
  const endsAt = useMemo(() => (snap.deadline == null ? null : Date.now() + snap.deadline - snap.serverNow), [snap])
  const [, redraw] = useState(0)
  const running = endsAt != null && !snap.paused

  useEffect(() => {
    if (!running) return
    const id = setInterval(() => redraw(n => n + 1), 100)
    return () => clearInterval(id)
  }, [running])

  if (endsAt == null) return null
  return Math.max(0, snap.paused ? snap.deadline! - snap.serverNow : endsAt - Date.now())
}
