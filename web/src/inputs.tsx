import { lazy, Suspense, useEffect, useMemo, useRef, useState, type FC, type FormEvent } from 'react'
import { MiniInput } from './mini'
import { jpegUnder, photoCanvas } from './picture'
import { DrawInput } from './draw'
import { PathInput } from './path'
import { BombInput, ManualInput, MazeInput, SketchInput } from './team'
import type { InputSpec, SubmitResult } from './types'

// Reusable phone inputs, looked up by InputSpec.type. Games pick one; they never bring their own.

export type InputProps = {
  spec: InputSpec
  submit: (value: unknown) => Promise<SubmitResult>
  /** Live side channel for the drawing input. */
  stroke?: (batch: unknown) => void
  /** Sends a picture (the "photo" input): it goes over HTTP, not through the hub. */
  photo?: (jpeg: Blob) => Promise<SubmitResult>
  /** A mini-game's running value, and at the end its result (the "mini" input). */
  progress?: (value: number, done: boolean) => void
  /** The step's clock as the server sent it, for inputs that keep time themselves. */
  clock?: { deadline: number | null; serverNow: number; durationMs: number | null }
  /** What the player already sent in this step, so a refreshed page shows it again. */
  sent?: unknown
  /** What the player sent and then took back, to start from it again. */
  draft?: unknown
}

/**
 * The options in this phone's own order, so that nobody can copy a neighbour by position. Two options stay as they are.
 * Turned, not shuffled: with four options, eight players in a row (seed + 0 to 7) get eight different orders, and any
 * four of them that share a direction have every option in a different place.
 */
function orderOf({ options, seed }: InputSpec): number[] {
  const n = options!.length
  const plain = options!.map((_, i) => i)
  if (seed == null || n < 3) return plain
  const turned = plain.map(i => (i + seed) % n)
  return Math.floor(seed / n) % 2 ? turned.reverse() : turned
}

/** Sends a value once; exposes the server's refusal so the player can try again. */
function useSend(submit: InputProps['submit']) {
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const send = async (value: unknown) => {
    setBusy(true)
    setError('')
    const result = await submit(value).catch((): SubmitResult => ({ ok: false, error: 'Nema veze sa serverom.' }))
    setBusy(false)
    if (!result.ok) setError(result.error ?? 'Odgovor nije prihvaćen.')
    return result.ok
  }
  return { busy, error, send }
}

/** Big buttons: `choice` for answers (with the colour each has on the TV), `vote` for players or other people's answers. */
function ChoiceInput({ spec, submit, sent }: InputProps) {
  const [picked, setPicked] = useState<number | null>(typeof sent === 'number' ? sent : null)
  const { error, send } = useSend(submit)
  const order = orderOf(spec)
  useEffect(() => void (sent == null && setPicked(null)), [sent]) // taken back
  const pick = async (index: number) => {
    setPicked(index)
    if (!(await send(index))) setPicked(null)
  }
  const vote = spec.type === 'vote'
  return (
    <div className="choices">
      {order.map(i => {
        const removed = spec.disabled?.includes(i)
        return (
          <button
            key={i}
            className={`choice c${i % 6} ${spec.colors ? 'colored' : ''} ${picked === null ? '' : picked === i ? 'picked' : 'dim'} ${removed ? 'removed' : ''}`}
            style={spec.colors ? ({ '--c': spec.colors[i] } as React.CSSProperties) : undefined}
            disabled={picked !== null || removed}
            onClick={() => pick(i)}
          >
            {!vote && <span className="letter" />}
            {spec.images?.[i] && <img className="thumb" src={spec.images[i]} alt="" />}
            <span>{spec.options![i]}</span>
          </button>
        )
      })}
      {error && <p className="error">{error}</p>}
    </div>
  )
}

/** Free text. When `entries` is present the step takes many answers and lists the accepted ones. */
function TextInput({ spec, submit, draft }: InputProps) {
  const [text, setText] = useState(typeof draft === 'string' ? draft : '')
  const { busy, error, send } = useSend(submit)
  const field = useRef<HTMLInputElement>(null)
  const go = async (e: FormEvent) => {
    e.preventDefault()
    if (await send(text)) setText('')
    field.current?.focus() // a step that takes many answers: the keyboard stays up for the next one
  }
  return (
    <form className="entry" onSubmit={go}>
      <input ref={field} value={text} onChange={e => setText(e.target.value)} maxLength={100} autoComplete="off" autoFocus enterKeyHint="send" aria-label="Odgovor" />
      {error && <p className="error">{error}</p>}
      {/* The tap must not take the focus (and with it the keyboard) away from the field. */}
      <button className="big" disabled={busy || !text.trim()} onMouseDown={e => e.preventDefault()}>
        Pošalji
      </button>
      {spec.entries && (
        <ul className="entries">
          {spec.entries.map(entry => (
            <li key={entry}>{entry}</li>
          ))}
        </ul>
      )}
    </form>
  )
}

function NumberInput({ spec, submit, draft }: InputProps) {
  const [text, setText] = useState(typeof draft === 'number' ? String(draft).replace('.', ',') : '')
  const { busy, error, send } = useSend(submit)
  const value = Number(text.replace(',', '.'))
  return (
    <form
      className="entry"
      onSubmit={e => {
        e.preventDefault()
        send(value)
      }}
    >
      <div className="with-unit">
        <input value={text} onChange={e => setText(e.target.value)} inputMode="decimal" autoComplete="off" autoFocus aria-label="Broj" />
        {spec.unit && <span>{spec.unit}</span>}
      </div>
      {error && <p className="error">{error}</p>}
      <button className="big" disabled={busy || !text.trim() || !Number.isFinite(value)}>
        Pošalji
      </button>
    </form>
  )
}

function SliderInput({ spec, submit, draft }: InputProps) {
  const min = spec.min ?? 0
  const max = spec.max ?? 100
  const step = spec.step ?? 1
  // Start in the middle, except for "how much" sliders that start from nothing.
  const [value, setValue] = useState(typeof draft === 'number' ? draft : min === 0 ? 0 : min + Math.round((max - min) / 2 / step) * step)
  const { busy, error, send } = useSend(submit)
  const nudge = (by: number) => setValue(v => Math.min(max, Math.max(min, v + by)))
  return (
    <div className="entry">
      <div className="slider-value">
        {value} {spec.unit}
      </div>
      <div className="slider-row">
        <button className="nudge" onClick={() => nudge(-step)} aria-label="Manje">
          −
        </button>
        <input type="range" min={min} max={max} step={step} value={value} onChange={e => setValue(Number(e.target.value))} aria-label="Vrijednost" />
        <button className="nudge" onClick={() => nudge(step)} aria-label="Više">
          +
        </button>
      </div>
      <div className="slider-ends">
        <span>{min}</span>
        <span>{max}</span>
      </div>
      {error && <p className="error">{error}</p>}
      <button className="big" disabled={busy} onClick={() => send(value)}>
        Potvrdi
      </button>
    </div>
  )
}

/** Three statements about yourself, one marked as the lie. */
function TruthsInput({ submit, draft }: InputProps) {
  const before = draft as { statements: string[]; lie: number } | undefined
  const [statements, setStatements] = useState(before?.statements ?? ['', '', ''])
  const [lie, setLie] = useState<number | null>(before?.lie ?? null)
  const { busy, error, send } = useSend(submit)
  return (
    <form
      className="entry truths"
      onSubmit={e => {
        e.preventDefault()
        send({ statements, lie })
      }}
    >
      {statements.map((statement, i) => (
        <div key={i} className={lie === i ? 'lie' : ''}>
          <input
            value={statement}
            onChange={e => setStatements(statements.map((s, j) => (j === i ? e.target.value : s)))}
            maxLength={80}
            autoComplete="off"
            placeholder={`Tvrdnja ${i + 1}`}
            aria-label={`Tvrdnja ${i + 1}`}
          />
          <button type="button" onClick={() => setLie(i)} aria-pressed={lie === i}>
            {lie === i ? 'LAŽ' : 'laž?'}
          </button>
        </div>
      ))}
      {error && <p className="error">{error}</p>}
      <button className="big" disabled={busy || lie === null || statements.some(s => !s.trim())}>
        Pošalji
      </button>
    </form>
  )
}

/** Tap the items first to last; tap a numbered one to take it back. */
function OrderInput({ spec, submit, draft }: InputProps) {
  const [order, setOrder] = useState<number[]>(Array.isArray(draft) ? draft : [])
  const shown = orderOf(spec)
  const { busy, error, send } = useSend(submit)
  const toggle = (i: number) => setOrder(o => (o.includes(i) ? o.filter(x => x !== i) : [...o, i]))
  return (
    <div className="choices">
      {shown.map(i => {
        const place = order.indexOf(i)
        return (
          <button key={i} className={`choice c${i % 6} ${place < 0 ? '' : 'placed'}`} onClick={() => toggle(i)}>
            <span className="letter">{place < 0 ? '' : place + 1}</span>
            <span>{spec.options![i]}</span>
          </button>
        )
      })}
      {error && <p className="error">{error}</p>}
      <button className="big" disabled={busy || order.length !== spec.options!.length} onClick={() => send(order)}>
        Potvrdi redoslijed
      </button>
    </div>
  )
}

/** A secret word for this player only, with the words they may not say and optional buttons under it (e.g. skip). */
function WordInput({ spec, submit }: InputProps) {
  const { busy, error, send } = useSend(submit)
  return (
    <div className="entry word">
      <p>{spec.text}</p>
      {spec.entries && (
        <ul className="banned" aria-label="Zabranjene riječi">
          {spec.entries.map(word => (
            <li key={word}>{word}</li>
          ))}
        </ul>
      )}
      {error && <p className="error">{error}</p>}
      {spec.options?.map((option, i) => (
        <button key={i} className="big quiet" disabled={busy} onClick={() => send(i)}>
          {option}
        </button>
      ))}
    </div>
  )
}

const WorldMap = lazy(() => import('./map'))

/** Tap a place on the map, then confirm. */
function MapInput({ spec, submit, draft }: InputProps) {
  const [pick, setPick] = useState<{ lat: number; lng: number } | null>((draft as { lat: number; lng: number } | undefined) ?? null)
  // The whole frame is tiny on a phone: tap roughly, zoom in around the tap, tap again exactly.
  const [zoom, setZoom] = useState(1)
  const { busy, error, send } = useSend(submit)
  return (
    <div className="entry map-entry">
      <Suspense fallback={<p className="hint">Učitavam kartu…</p>}>
        <WorldMap bounds={spec.bounds} pick={pick} onPick={setPick} zoom={zoom} />
      </Suspense>
      <div className="zoom">
        <button aria-label="Smanji kartu" disabled={zoom <= 1} onClick={() => setZoom(zoom / 2)}>
          −
        </button>
        <span>{pick ? (zoom < 16 ? 'Povećaj oko svoje oznake za točniji dodir' : 'Najveće povećanje') : 'Dodirni otprilike, pa povećaj'}</span>
        <button aria-label="Povećaj kartu" disabled={zoom >= 16} onClick={() => setZoom(zoom * 2)}>
          +
        </button>
      </div>
      {error && <p className="error">{error}</p>}
      <button className="big" disabled={busy || !pick} onClick={() => send(pick)}>
        {pick ? 'Potvrdi' : 'Dodirni kartu'}
      </button>
    </div>
  )
}

/** Coloured pads: tap the sequence back; it goes off by itself when it is as long as the one shown. */
function PadsInput({ spec, submit }: InputProps) {
  const [taps, setTaps] = useState<number[]>([])
  const { busy, error, send } = useSend(submit)
  const length = spec.max ?? 4
  const tap = (pad: number) => {
    if (busy || taps.length >= length) return
    const next = [...taps, pad]
    setTaps(next)
    if (next.length === length) void send(next)
  }
  return (
    <div className="entry pads-entry">
      <div className="pads">
        {spec.colors!.map((color, pad) => (
          <button key={pad} style={{ background: color }} aria-label={`polje ${pad + 1}`} onPointerDown={() => tap(pad)} />
        ))}
      </div>
      <div className="taps" aria-label={`uneseno ${taps.length} od ${length}`}>
        {Array.from({ length }, (_, i) => (
          <i key={i} style={i < taps.length ? { background: spec.colors![taps[i]] } : undefined} />
        ))}
      </div>
      {error && <p className="error">{error}</p>}
      <button className="big quiet" disabled={busy || taps.length === 0} onClick={() => setTaps(taps.slice(0, -1))}>
        Vrati jedan
      </button>
    </div>
  )
}

/** A photo taken on the spot: the camera opens from a file field (that works over plain HTTP), then look, and send or retake. */
function PhotoInput({ photo }: InputProps) {
  const [shot, setShot] = useState<File | null>(null)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const preview = useMemo(() => shot && URL.createObjectURL(shot), [shot])
  useEffect(() => () => void (preview && URL.revokeObjectURL(preview)), [preview])
  const send = async () => {
    setBusy(true)
    setError('')
    // 960 px on the long side and under 190 KB: plenty for a TV, and quick over any Wi-Fi.
    const jpeg = await photoCanvas(shot!, 960).then(canvas => jpegUnder(canvas, 190_000), () => null)
    const result: SubmitResult = jpeg && photo ? await photo(jpeg) : { ok: false, error: 'Ta se slika ne može učitati. Probaj drugu.' }
    setBusy(false)
    if (!result.ok) setError(result.error ?? 'Slika nije prihvaćena.')
  }
  const camera = (
    <input
      type="file"
      accept="image/*"
      capture="environment"
      onChange={e => {
        setShot(e.target.files?.[0] ?? shot)
        setError('')
        e.target.value = ''
      }}
    />
  )
  return (
    <div className="entry photo-entry">
      {preview && <img className="shot" src={preview} alt="" />}
      {error && <p className="error">{error}</p>}
      {shot ? (
        <>
          <button className="big" disabled={busy} onClick={send}>
            Pošalji
          </button>
          <label className="big quiet upload">Ponovi{camera}</label>
        </>
      ) : (
        <label className="big upload shoot">Slikaj{camera}</label>
      )}
    </div>
  )
}

export const inputs: Record<string, FC<InputProps>> = {
  photo: PhotoInput,
  mini: MiniInput,
  choice: ChoiceInput,
  vote: ChoiceInput,
  text: TextInput,
  number: NumberInput,
  slider: SliderInput,
  truths: TruthsInput,
  map: MapInput,
  draw: DrawInput,
  order: OrderInput,
  word: WordInput,
  path: PathInput,
  pads: PadsInput,
  maze: MazeInput,
  bomb: BombInput,
  manual: ManualInput,
  sketch: SketchInput,
}
