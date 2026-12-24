import { useEffect, useState } from 'react'
import { Face } from './art'
import { Fireworks } from './confetti'
import { music, sounds } from './sound'
import type { Snapshot } from './types'

const SOON = 15 * 60 // seconds before midnight at which the TV starts to show how long is left
const LAST = 60 // and at which the countdown takes the whole screen

/**
 * New Year's Eve on the TV, by the laptop's clock: a small countdown for the last quarter of an hour, the whole screen for
 * the last minute (the game is paused), then fireworks until somebody presses a key. `rehearsal` is a midnight to try it with.
 */
export function Midnight({ snap, send, rehearsal, done }: { snap: Snapshot; send: (method: string) => void; rehearsal: number | null; done: () => void }) {
  const [year] = useState(() => new Date().getFullYear() + 1)
  const [seen, setSeen] = useState(false)
  const [paused, setPaused] = useState(false) // by us, so that we also let it go on
  const [, tick] = useState(0)
  const at = rehearsal ?? (snap.midnight && !seen ? new Date(year, 0, 1).getTime() : null)
  const left = at == null ? Infinity : Math.ceil((at - Date.now()) / 1000)
  const on = left <= LAST
  const now = left <= 0

  useEffect(() => {
    const id = setInterval(() => tick(n => n + 1), 200)
    return () => clearInterval(id)
  }, [])

  // Whatever is running waits, also something that a phone starts in the meantime.
  const running = (snap.deadline != null || snap.autoAt != null) && !snap.paused
  useEffect(() => {
    if (!on || !running) return
    setPaused(true)
    send('Pause')
  }, [on, running])

  useEffect(() => {
    if (left > 0 && left <= 10) sounds.beat()
  }, [left])
  useEffect(() => {
    if (now) music('midnight')
  }, [now])

  const close = () => {
    if (!now) return
    if (paused && snap.paused) send('Pause')
    setPaused(false)
    if (rehearsal == null) setSeen(true)
    done()
  }
  // Before anything else hears the key: Space would also move the game on.
  useEffect(() => {
    if (!on) return
    const press = (e: KeyboardEvent) => {
      if (![' ', 'Enter', 'Escape', 'p', 'P', 't', 'T'].includes(e.key)) return
      e.preventDefault()
      e.stopImmediatePropagation()
      if (!e.repeat) close()
    }
    window.addEventListener('keydown', press, true)
    return () => window.removeEventListener('keydown', press, true)
  })

  if (!on) return left <= SOON ? <div className="soon">{`Do ponoći ${Math.floor(left / 60)}:${String(left % 60).padStart(2, '0')}`}</div> : null

  const best = Math.max(0, ...snap.players.map(p => p.score))
  const leaders = snap.players.filter(p => best > 0 && p.score === best).map(p => p.name)
  return (
    <div className={`midnight ${now ? 'now' : left <= 10 ? 'last' : ''}`} onClick={close}>
      {now ? (
        <>
          <Fireworks colors={snap.players.map(p => p.color)} />
          <h1>{`Sretna ${year}.!`}</h1>
          <div className="faces">
            {snap.players.map(p => (
              <span key={p.id}>
                <Face avatar={p.avatar} color={p.color} photo={p.photo} mood="win" />
                {p.name}
              </span>
            ))}
          </div>
          {snap.showPoints && leaders.length > 0 && <p>{`Na vrhu u ponoć: ${leaders.join(', ')}`}</p>}
          <button>Nastavi</button>
        </>
      ) : (
        <>
          <p>{`Do ${year}. ostalo je još`}</p>
          <b key={left}>{left}</b>
        </>
      )}
    </div>
  )
}
