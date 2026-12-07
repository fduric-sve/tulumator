import type { HubConnection } from '@microsoft/signalr'
import { useEffect, useRef, useState, type PointerEvent } from 'react'
import type { Stroke } from './types'

type Pen = { x: number; y: number } | null

const INK = '#17130f' // --ink
/** Pens on the phone; the last one is the paper's colour and works as an eraser. */
const PENS = [INK, '#e5322d', '#0a8fd6', '#00a36c', '#ffc21a', '#e0218a', '#8b5a2b', '#ffffff']

/** Draws batches of points (0..1 coordinates) onto a canvas and returns where the pen ended up. */
function paint(canvas: HTMLCanvasElement, batches: Stroke[], pen: Pen): Pen {
  const c = canvas.getContext('2d')!
  const { width, height } = canvas
  c.lineCap = c.lineJoin = 'round'
  for (const batch of batches) {
    c.strokeStyle = c.fillStyle = batch.color ?? INK
    c.lineWidth = (width / 110) * (batch.color === '#ffffff' ? 4 : 1) // the eraser is wide
    if (batch.clear) {
      c.clearRect(0, 0, width, height)
      pen = null
      continue
    }
    const points = batch.pts ?? []
    for (let i = 0; i < points.length; i += 2) {
      const x = points[i] * width
      const y = points[i + 1] * height
      c.beginPath()
      if (pen && !(batch.start && i === 0)) {
        c.moveTo(pen.x, pen.y)
        c.lineTo(x, y)
        c.stroke()
      } else {
        c.arc(x, y, c.lineWidth / 2, 0, Math.PI * 2) // a new line starts with a dot
        c.fill()
      }
      pen = { x, y }
    }
  }
  return pen
}

/** TV: the drawing so far (from the last state) plus every batch that arrives live. */
export function Sketch({ strokes, conn }: { strokes: Stroke[]; conn: HubConnection | null }) {
  const canvas = useRef<HTMLCanvasElement>(null)
  const pen = useRef<Pen>(null)

  useEffect(() => {
    pen.current = paint(canvas.current!, [{ clear: true }, ...strokes], null)
  }, [strokes])

  useEffect(() => {
    if (!conn) return
    const live = (batch: Stroke) => {
      if (canvas.current) pen.current = paint(canvas.current, [batch], pen.current)
    }
    conn.on('stroke', live)
    return () => conn.off('stroke', live)
  }, [conn])

  return (
    <div className="picture">
      <canvas ref={canvas} className="sketch" width={1200} height={900} />
    </div>
  )
}

/** A finished drawing, small (the gallery of the "best drawing" game). */
export function Still({ strokes }: { strokes: Stroke[] }) {
  const canvas = useRef<HTMLCanvasElement>(null)
  useEffect(() => {
    paint(canvas.current!, [{ clear: true }, ...strokes], null)
  }, [strokes])
  return <canvas ref={canvas} className="sketch" width={600} height={450} />
}

/** Phone: draw with a finger; points are sent to the TV in small batches while the finger moves. */
export function DrawInput({ stroke }: { stroke?: (batch: unknown) => void }) {
  const canvas = useRef<HTMLCanvasElement>(null)
  const pen = useRef<Pen>(null)
  const pending = useRef<Stroke>({ pts: [] })
  // One finger draws; a second one (or a palm) is ignored.
  const active = useRef<number | null>(null)
  const [color, setColor] = useState(INK)

  const flush = () => {
    if (pending.current.pts!.length) stroke?.({ ...pending.current, color })
    pending.current = { pts: [] }
  }
  useEffect(() => {
    const id = setInterval(flush, 60)
    return () => clearInterval(id)
  })
  // What was drawn in the last moment before the step ended still goes out.
  const last = useRef(flush)
  last.current = flush
  useEffect(() => () => last.current(), [])
  const lift = (e: PointerEvent) => {
    if (e.pointerId !== active.current) return
    active.current = null
    flush()
  }

  const add = (e: PointerEvent, start: boolean) => {
    const box = canvas.current!.getBoundingClientRect()
    const x = Math.round(((e.clientX - box.left) / box.width) * 1000) / 1000
    const y = Math.round(((e.clientY - box.top) / box.height) * 1000) / 1000
    if (start) {
      flush()
      pending.current.start = true
    }
    pending.current.pts!.push(x, y)
    pen.current = paint(canvas.current!, [{ pts: [x, y], start, color }], pen.current)
  }
  const clear = () => {
    flush()
    stroke?.({ clear: true })
    pen.current = paint(canvas.current!, [{ clear: true }], null)
  }

  return (
    <div className="entry draw-entry">
      <div className="pens" role="radiogroup" aria-label="Boja">
        {PENS.map(pen => (
          <button
            key={pen}
            role="radio"
            aria-checked={pen === color}
            aria-label={pen === '#ffffff' ? 'gumica' : 'boja'}
            className={pen === color ? 'on' : ''}
            style={{ background: pen }}
            onClick={() => {
              flush()
              setColor(pen)
            }}
          />
        ))}
      </div>
      {/* The easel takes the room that is left; the paper keeps its shape inside it. */}
      <div className="easel">
        <canvas
          ref={canvas}
          className="sketch"
          width={800}
          height={600}
          onPointerDown={e => {
            if (active.current != null) return
            e.currentTarget.setPointerCapture(e.pointerId)
            active.current = e.pointerId
            add(e, true)
          }}
          onPointerMove={e => e.pointerId === active.current && add(e, false)}
          onPointerUp={lift}
          onPointerCancel={lift}
        />
      </div>
      <button className="big quiet" onClick={clear}>
        Obriši sve
      </button>
    </div>
  )
}
