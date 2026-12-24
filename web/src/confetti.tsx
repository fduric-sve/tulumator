import { useEffect, useRef } from 'react'
import { sounds } from './sound'

const INK = '#17130f'
const PIECES = 90 // per cannon and salvo

/**
 * Confetti for the winner: two cannons from the bottom corners, twice, in the players' colours. Paper with an ink edge like
 * everything else on the TV; it tumbles down past the table and is gone in about seven seconds, so it never hides the result.
 */
export function Confetti({ colors }: { colors: string[] }) {
  const canvas = useRef<HTMLCanvasElement>(null)
  useEffect(() => {
    if (matchMedia('(prefers-reduced-motion: reduce)').matches) return
    const c = canvas.current!.getContext('2d')!
    // Measured in hundredths of the stage's height, like the rest of the TV.
    const box = canvas.current!.getBoundingClientRect()
    c.canvas.width = box.width
    c.canvas.height = box.height
    const unit = box.height / 100
    const wide = box.width / unit
    const paper = [...colors, '#f7b500', '#fff3d6']
    const pick = (from: number, to: number) => from + Math.random() * (to - from)
    const pieces = [0, 1100].flatMap(delay =>
      [-1, 1].flatMap(side =>
        Array.from({ length: PIECES }, () => ({
          delay: delay + pick(0, 160),
          x: side < 0 ? -2 : wide + 2,
          y: 102,
          vx: -side * pick(15, 250),
          vy: -pick(105, 215),
          w: pick(1.3, 2.6),
          h: pick(1, 1.8),
          round: Math.random() < 0.25,
          color: paper[Math.floor(Math.random() * paper.length)],
          turn: pick(0, 6.3),
          spin: pick(-5, 5),
          flip: pick(0, 6.3),
          flips: pick(5, 11),
        })),
      ),
    )
    const started = performance.now()
    let last = started
    let frame = 0
    const step = (now: number) => {
      const dt = Math.min(0.04, (now - last) / 1000)
      last = now
      c.clearRect(0, 0, c.canvas.width, c.canvas.height)
      c.lineWidth = 0.28 * unit
      c.strokeStyle = INK
      let left = false
      for (const p of pieces) {
        if (now - started < p.delay) left = true
        if (now - started < p.delay || p.y > 110) continue
        left = true
        // Thrown fast, then held up by the air: paper soon falls at an even pace, swaying as it turns over.
        p.vx *= 1 - 1.6 * dt
        p.vy = Math.min(26, p.vy + 190 * dt) * (p.vy < 0 ? 1 - 0.9 * dt : 1)
        p.turn += p.spin * dt
        p.flip += p.flips * dt
        p.x += (p.vx + 7 * Math.sin(p.flip * 0.6)) * dt
        p.y += p.vy * dt
        c.save()
        c.translate(p.x * unit, p.y * unit)
        c.rotate(p.turn)
        c.scale(1, Math.max(0.12, Math.abs(Math.cos(p.flip))))
        c.fillStyle = p.color
        c.beginPath()
        if (p.round) c.arc(0, 0, (p.h / 1.6) * unit, 0, 6.3)
        else c.rect((-p.w / 2) * unit, (-p.h / 2) * unit, p.w * unit, p.h * unit)
        c.fill()
        c.stroke()
        c.restore()
      }
      if (left) frame = requestAnimationFrame(step)
    }
    frame = requestAnimationFrame(step)
    return () => cancelAnimationFrame(frame)
  }, [])
  return <canvas ref={canvas} className="confetti" aria-hidden />
}

/** Fireworks for midnight: rockets that rise from the bottom edge and burst, for as long as the screen stands. */
export function Fireworks({ colors }: { colors: string[] }) {
  const canvas = useRef<HTMLCanvasElement>(null)
  useEffect(() => {
    if (matchMedia('(prefers-reduced-motion: reduce)').matches) return
    const c = canvas.current!.getContext('2d')!
    const box = canvas.current!.getBoundingClientRect()
    c.canvas.width = box.width
    c.canvas.height = box.height
    const unit = box.height / 100
    const wide = box.width / unit
    const paint = [...colors, '#f7b500', '#fff3d6', '#e5322d']
    const pick = (from: number, to: number) => from + Math.random() * (to - from)
    const one = () => paint[Math.floor(Math.random() * paint.length)]
    type Spark = { x: number; y: number; vx: number; vy: number; r: number; age: number; life: number; color: string }
    let rockets: { x: number; y: number; vx: number; vy: number; color: string }[] = []
    let sparks: Spark[] = []
    let wait = 0
    let last = performance.now()
    let frame = 0
    const step = (now: number) => {
      const dt = Math.min(0.04, (now - last) / 1000)
      last = now
      wait -= dt
      if (wait <= 0) {
        wait = pick(0.15, 0.55)
        rockets.push({ x: pick(0.08, 0.92) * wide, y: 102, vx: pick(-6, 6), vy: -pick(105, 142), color: one() })
      }
      c.clearRect(0, 0, c.canvas.width, c.canvas.height)
      c.strokeStyle = INK
      c.lineWidth = 0.3 * unit
      const dot = (x: number, y: number, r: number, color: string) => {
        c.fillStyle = color
        c.beginPath()
        c.arc(x * unit, y * unit, r * unit, 0, 6.3)
        c.fill()
        c.stroke()
      }
      rockets = rockets.filter(r => {
        r.vy += 72 * dt
        r.x += r.vx * dt
        r.y += r.vy * dt
        if (r.vy < -14) {
          dot(r.x, r.y, 1.3, r.color)
          return true
        }
        sounds.boom()
        const count = 44
        const second = one()
        const speed = pick(34, 62)
        for (let i = 0; i < count; i++) {
          const ring = i % 2 ? 1 : 0.55
          const angle = (i / count) * 6.283
          sparks.push({ x: r.x, y: r.y, vx: Math.cos(angle) * speed * ring, vy: Math.sin(angle) * speed * ring, r: pick(1.3, 2.2), age: 0, life: pick(1.3, 2.2), color: i % 2 ? r.color : second })
        }
        return false
      })
      sparks = sparks.filter(s => {
        s.age += dt
        s.vx *= 1 - 1.5 * dt
        s.vy = s.vy * (1 - 1.5 * dt) + 14 * dt
        s.x += s.vx * dt
        s.y += s.vy * dt
        if (s.age >= s.life) return false
        dot(s.x, s.y, s.r * (1 - (s.age / s.life) ** 3), s.color)
        return true
      })
      frame = requestAnimationFrame(step)
    }
    frame = requestAnimationFrame(step)
    return () => cancelAnimationFrame(frame)
  }, [])
  return <canvas ref={canvas} className="confetti" aria-hidden />
}
