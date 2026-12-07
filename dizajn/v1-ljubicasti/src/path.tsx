import { useRef, useState, type PointerEvent } from 'react'
import type { InputProps } from './inputs'

/** A path puzzle: a square grid, numbered dots, and the line drawn so far. Cells are numbered row by row. */
export function PathGrid({ size, marks, path, onCell }: { size: number; marks: number[]; path?: number[] | null; onCell?: (cell: number, start: boolean) => void }) {
  const svg = useRef<SVGSVGElement>(null)
  const drawing = useRef(false)
  const x = (cell: number) => (cell % size) + 0.5
  const y = (cell: number) => Math.floor(cell / size) + 0.5
  const cellAt = (e: PointerEvent) => {
    const box = svg.current!.getBoundingClientRect()
    const column = Math.floor(((e.clientX - box.left) / box.width) * size)
    const row = Math.floor(((e.clientY - box.top) / box.height) * size)
    return column < 0 || row < 0 || column >= size || row >= size ? null : row * size + column
  }
  const touch = (e: PointerEvent, start: boolean) => {
    const cell = cellAt(e)
    if (cell != null) onCell?.(cell, start)
  }
  const line = path ?? []

  return (
    <svg
      ref={svg}
      className="pathgrid"
      viewBox={`0 0 ${size} ${size}`}
      onPointerDown={e => {
        if (!onCell) return
        e.currentTarget.setPointerCapture(e.pointerId)
        drawing.current = true
        touch(e, true)
      }}
      onPointerMove={e => drawing.current && touch(e, false)}
      onPointerUp={() => (drawing.current = false)}
      onPointerCancel={() => (drawing.current = false)}
    >
      {Array.from({ length: size * size }, (_, cell) => (
        <rect key={cell} className={line.includes(cell) ? 'cell on' : 'cell'} x={(cell % size) + 0.04} y={Math.floor(cell / size) + 0.04} width={0.92} height={0.92} rx={0.14} />
      ))}
      {line.length > 1 && <polyline className="line" points={line.map(cell => `${x(cell)},${y(cell)}`).join(' ')} />}
      {marks.map((cell, i) => (
        <g key={cell}>
          <circle className="dot" cx={x(cell)} cy={y(cell)} r={0.32} />
          <text x={x(cell)} y={y(cell)} dy="0.13" fontSize={0.36} textAnchor="middle">
            {i + 1}
          </text>
        </g>
      ))}
    </svg>
  )
}

/** Phone: drag from 1 through every cell to the last number. Going back over the line takes it back. */
export function PathInput({ spec, submit }: InputProps) {
  const size = spec.size!
  const marks = spec.cells!
  const [path, setPath] = useState<number[]>([])
  const [error, setError] = useState('')
  const sending = useRef(false)

  const send = async (full: number[]) => {
    if (sending.current) return
    sending.current = true
    const result = await submit(full).catch(() => ({ ok: false, error: 'Nema veze sa serverom.' }))
    sending.current = false
    if (!result.ok) setError(result.error ?? 'Put nije prihvaćen.')
  }

  const onCell = (cell: number, start: boolean) => {
    setPath(now => {
      const at = now.indexOf(cell)
      const last = now[now.length - 1]
      let next = now
      if (now.length === 0) next = cell === marks[0] ? [cell] : now
      // Touching the line again takes it back to that cell: one step while dragging, anywhere with a fresh touch.
      else if (at >= 0) next = start || at === now.length - 2 ? now.slice(0, at + 1) : now
      else {
        const near = Math.abs((cell % size) - (last % size)) + Math.abs(Math.floor(cell / size) - Math.floor(last / size)) === 1
        // The numbers have to come in order: only the next one may be entered.
        const due = marks.find(mark => !now.includes(mark))
        if (near && (!marks.includes(cell) || cell === due)) next = [...now, cell]
      }
      if (next !== now) {
        setError('')
        if (next.length === size * size && next[next.length - 1] === marks[marks.length - 1]) void send(next)
      }
      return next
    })
  }

  return (
    <div className="entry path-entry">
      <PathGrid size={size} marks={marks} path={path} onCell={onCell} />
      <p className={error ? 'error' : 'hint'}>{error || `Polja: ${path.length}/${size * size}`}</p>
      <button className="big quiet" onClick={() => setPath([])}>
        Obriši put
      </button>
    </div>
  )
}
