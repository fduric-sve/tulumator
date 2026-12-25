import { useEffect, useState, type CSSProperties } from 'react'
import { Still } from './draw'
import type { InputProps } from './inputs'
import type { Stroke } from './types'

// Phone inputs of the games in teams, where one teammate has what the other one needs.

/** The ways on, in the order of the server's bits: up, right, down, left. */
const WAYS = [
  ['Gore', 0, -1],
  ['Desno', 1, 0],
  ['Dolje', 0, 1],
  ['Lijevo', -1, 0],
] as const

/** Blind maze. With `cells` this is the guide's phone: walls and the dot. Without them it is the driver's: the dot and four arrows. */
export function MazeInput({ spec, submit }: InputProps) {
  const size = spec.size!
  const [bump, setBump] = useState<{ way: number; n: number } | null>(null)
  const x = (cell: number) => (cell % size) + 0.5
  const y = (cell: number) => Math.floor(cell / size) + 0.5
  const go = async (way: number) => {
    const { ok } = await submit(way).catch(() => ({ ok: false }))
    setBump(ok ? null : now => ({ way, n: (now?.n ?? 0) + 1 }))
    if (!ok) navigator.vibrate?.(70)
  }
  useEffect(() => {
    if (!bump) return
    const id = setTimeout(() => setBump(null), 700)
    return () => clearTimeout(id)
  }, [bump])
  // A wall is drawn on the side of a cell that has no way out.
  const walls = spec.cells?.flatMap((open, cell) =>
    WAYS.map(([, dx, dy], way) => {
      if (open & (1 << way)) return ''
      const [cx, cy] = [x(cell) + dx / 2, y(cell) + dy / 2]
      return `M${cx - dy / 2} ${cy - dx / 2}L${cx + dy / 2} ${cy + dx / 2}`
    }),
  )
  return (
    <div className="entry maze-entry">
      <svg key={bump?.n ?? 0} className={bump ? 'maze bump' : 'maze'} viewBox={`-0.1 -0.1 ${size + 0.2} ${size + 0.2}`} style={bump ? ({ '--x': WAYS[bump.way][1], '--y': WAYS[bump.way][2] } as CSSProperties) : undefined}>
        {Array.from({ length: size * size }, (_, cell) => (
          <circle key={cell} className="spot" cx={x(cell)} cy={y(cell)} r={0.07} />
        ))}
        {walls && <path className="walls" d={walls.join('')} />}
        <path className="goal" transform={`translate(${x(spec.goal!)} ${y(spec.goal!)}) scale(0.0165)`} d="M0 -21l6.5 13.5 14.5 2-10.5 10.3L13 19.5l-13-7-13 7 2.5-14.7L-21 -5.5l14.5-2z" />
        <circle className="you" cx={x(spec.at!)} cy={y(spec.at!)} r={0.3} />
      </svg>
      {!spec.cells && (
        <div className="steer">
          {WAYS.map(([name], way) => (
            <button key={name} aria-label={name} className={bump?.way === way ? 'wall' : ''} onPointerDown={() => void go(way)}>
              <svg viewBox="0 0 48 48" style={{ transform: `rotate(${way * 90}deg)` }} aria-hidden>
                <path d="M24 40V10M10 23L24 9l14 14" />
              </svg>
            </button>
          ))}
          <b aria-live="polite">{bump && 'Zid!'}</b>
        </div>
      )}
    </div>
  )
}

/** The bomb: wires to cut, or a display and keys. A touch brings the next part, so nothing stays picked. */
export function BombInput({ spec, submit }: InputProps) {
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const touch = async (i: number) => {
    setBusy(true)
    const result = await submit(i).catch(() => ({ ok: false, error: 'Nema veze sa serverom.' }))
    setBusy(false)
    setError(result.ok ? '' : (result.error ?? ''))
    if (!result.ok) navigator.vibrate?.([80, 60, 80])
  }
  return (
    <div className="entry bomb-entry">
      {spec.kind === 'number' && (
        <p className="display">
          {spec.text}
          <i style={{ background: spec.colors![0] }} aria-label="lampica" />
        </p>
      )}
      <div className={spec.kind}>
        {spec.options!.map((option, i) => (
          <button key={i} disabled={busy} style={spec.kind === 'wires' ? ({ '--c': spec.colors![i] } as CSSProperties) : undefined} onClick={() => touch(i)}>
            {spec.kind === 'wires' ? <><b>{i + 1}</b><i /><span>{option}</span></> : option}
          </button>
        ))}
      </div>
      <p className={error ? 'error' : 'hint'}>{error || { wires: 'Koju žicu režeš?', symbols: 'Koji znak pritišćeš?' }[spec.kind!] || 'Koji broj pritišćeš?'}</p>
    </div>
  )
}

/** The bomb's manual, for the teammate without the bomb. */
export function ManualInput({ spec }: InputProps) {
  const symbols = spec.kind === 'symbols'
  return (
    <div className="entry manual-entry">
      <p>{symbols ? 'Pritisnite znak koji je na ovom popisu prvi:' : spec.kind === 'wires' ? 'Vrijedi prvo pravilo koje odgovara:' : 'Što tražite, ovisi o boji lampice:'}</p>
      <ol className={symbols ? 'signs' : ''}>
        {spec.entries!.map(line => (
          <li key={line}>{line}</li>
        ))}
      </ol>
    </div>
  )
}

/** A picture to describe to the teammate who draws it. */
export function SketchInput({ spec }: InputProps) {
  return (
    <div className="entry draw-entry">
      <div className="easel">
        <Still strokes={spec.strokes as Stroke[]} />
      </div>
    </div>
  )
}
