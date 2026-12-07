import { useRef, useState, type PointerEvent } from 'react'
import type { InputProps } from './inputs'

/** A path puzzle: a square grid, numbered dots, and the line drawn so far. Cells are numbered row by row. */
export function PathGrid({ size, marks, path, onCell }: { size: number; marks: number[]; path?: number[] | null; onCell?: (cell: number, start: boolean) => void }) {
  const svg = useRef<SVGSVGElement>(null)
  const drawing = useRef(false)
  const x = (cell: number) => (cell % size) + 0.5
  const y = (cell: number) => Math.floor(cell / size) + 0.5
  // Where the finger was last, in cells. A fast drag skips cells between two events, so the way from there to here
  // is walked in quarter-cell steps and every cell on it is reported.
  const from = useRef<{ x: number; y: number; cell: number | null }>({ x: 0, y: 0, cell: null })
  const touch = (e: PointerEvent, start: boolean) => {
    const box = svg.current!.getBoundingClientRect()
    const to = { x: ((e.clientX - box.left) / box.width) * size, y: ((e.clientY - box.top) / box.height) * size }
    if (start) from.current = { ...to, cell: null }
    const { x, y } = from.current
    const steps = Math.max(1, Math.ceil(Math.hypot(to.x - x, to.y - y) * 4))
    for (let i = 1; i <= steps; i++) {
      const column = Math.floor(x + ((to.x - x) * i) / steps)
      const row = Math.floor(y + ((to.y - y) * i) / steps)
      if (column < 0 || row < 0 || column >= size || row >= size) continue
      const cell = row * size + column
      if (cell === from.current.cell) continue
      from.current.cell = cell
      onCell?.(cell, start)
    }
    from.current.x = to.x
    from.current.y = to.y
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

  // One cell further along the rules, or the same path when the cell cannot be entered.
  const step = (now: number[], cell: number, start: boolean): number[] => {
    const at = now.indexOf(cell)
    const last = now[now.length - 1]
    if (now.length === 0) return cell === marks[0] ? [cell] : now
    // Touching the line again takes it back to that cell: one step while dragging, anywhere with a fresh touch.
    if (at >= 0) return start || at === now.length - 2 ? now.slice(0, at + 1) : now
    const near = Math.abs((cell % size) - (last % size)) + Math.abs(Math.floor(cell / size) - Math.floor(last / size)) === 1
    // The numbers have to come in order: only the next one may be entered.
    const due = marks.find(mark => !now.includes(mark))
    return near && (!marks.includes(cell) || cell === due) ? [...now, cell] : now
  }

  // Several cells can arrive within one touch event, so the path so far is kept in a ref as well as in state.
  const current = useRef<number[]>([])
  const set = (next: number[]) => {
    current.current = next
    setPath(next)
    setError('')
  }
  const onCell = (cell: number, start: boolean) => {
    const now = current.current
    let next = step(now, cell, start)
    const last = now[now.length - 1]
    // Cutting a corner lands on the cell diagonally across: go round through whichever neighbour the rules allow.
    if (next === now && !start && now.length > 0 && !now.includes(cell)) {
      const dx = (cell % size) - (last % size)
      const dy = Math.floor(cell / size) - Math.floor(last / size)
      if (Math.abs(dx) === 1 && Math.abs(dy) === 1)
        for (const via of [last + dx, last + dy * size]) {
          const round = now.includes(via) ? now : step(step(now, via, false), cell, false)
          if (round.length === now.length + 2) {
            next = round
            break
          }
        }
    }
    if (next === now) return
    set(next)
    if (next.length === size * size && next[next.length - 1] === marks[marks.length - 1]) void send(next)
  }

  return (
    <div className="entry path-entry">
      <PathGrid size={size} marks={marks} path={path} onCell={onCell} />
      <p className={error ? 'error' : 'hint'}>{error || `Polja: ${path.length}/${size * size}`}</p>
      <button className="big quiet" onClick={() => set([])}>
        Obriši put
      </button>
    </div>
  )
}
