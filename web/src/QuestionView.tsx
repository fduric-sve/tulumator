import type { HubConnection } from '@microsoft/signalr'
import { lazy, Suspense, useEffect, useState, type CSSProperties } from 'react'
import { Face } from './art'
import { Sketch, Still } from './draw'
import { useRemaining } from './hub'
import { Race, ReadyCount } from './mini'
import { PathGrid } from './path'
import type { HostQuestion, Snapshot } from './types'

const WorldMap = lazy(() => import('./map'))

/**
 * Everything the TV can show for a question. Games fill in the parts they need on the server
 * (HostQuestion), so a new game usually needs no code here.
 */
export function QuestionView({ q, snap, act, conn, standing = null }: { q: HostQuestion; snap: Snapshot; act: (action: unknown) => void; conn: HubConnection | null; standing?: number | null }) {
  // The suspense at a reveal (useHold): wrong answers drop one by one, those that nobody picked first, and the rest waits.
  const held = standing != null
  const dropped = !held ? [] : q.options!
    .map((option, i) => ({ i, wrong: option.state === 'wrong', picks: option.players?.length ?? 0 }))
    .filter(option => option.wrong)
    .sort((a, b) => a.picks - b.picks || ((a.i * 7) % 5) - ((b.i * 7) % 5))
    .slice(0, -standing || undefined)
    .map(option => option.i)
  const chips = (ids: string[] | null) =>
    ids?.map(id => {
      const player = snap.players.find(p => p.id === id)
      return (
        player && (
          <span key={id} className="pick" style={{ background: player.color }}>
            {player.name}
          </span>
        )
      )
    })
  const length = q.prompt?.length ?? 0
  const visual = !!(q.image || q.map || q.strokes || q.grid)
  const color = (id: string) => snap.players.find(p => p.id === id)?.color ?? '#fff'
  const many = (q.options?.length ?? 0) > 4
  // Once it is known who picked what, the colour of an answer runs as far as its share of the votes.
  const votes = q.options?.reduce((sum, option) => sum + (option.players?.length ?? 0), 0) ?? 0
  const wordy = q.options?.some(option => option.text.length > 46)
  const result = held ? null : (
    <>
      {q.answer && <p className="answer">{q.answer}</p>}
      {q.answers && (
        <div className={`answers ${q.answers.length > 8 ? 'many' : ''}`}>
          {q.answers.map((answer, i) => (
            <button key={i} className={`ans ${answer.state ?? ''}`} disabled={answer.action == null} onClick={() => act(answer.action)}>
              <span>{answer.text}</span>
              {chips(answer.players)}
              {answer.note && <small>{answer.note}</small>}
            </button>
          ))}
        </div>
      )}
    </>
  )

  return (
    <>
      {q.prompt && <h1 className={`prompt ${length > 220 ? 'tiny' : length > (q.options ? 70 : 100) || visual || many ? 'small' : ''}`}>{q.prompt}</h1>}
      {visual && (
        <div className="stage">
          {q.image && <Picture q={q} snap={snap} />}
          {q.map && (
            <div className="picture">
              <Suspense fallback={null}>
                <WorldMap bounds={q.map.bounds} target={q.map.target} pins={q.map.pins?.map(pin => ({ ...pin, color: color(pin.player), name: snap.players.find(p => p.id === pin.player)?.name }))} />
              </Suspense>
            </div>
          )}
          {q.strokes && <Sketch strokes={q.strokes} conn={conn} />}
          {q.grid && (
            <div className="picture">
              <PathGrid size={q.grid.size} marks={q.grid.marks} path={q.grid.path} />
            </div>
          )}
          <div className="beside">{result}</div>
        </div>
      )}
      {q.flash && <Flash key={String(q.flash.playing)} flash={q.flash} ms={q.flash.playing ? ((snap.durationMs ?? 8000) * 0.8) / q.flash.items.length : 0} />}
      {q.race ? <Race race={q.race} snap={snap} conn={conn} /> : snap.phase === 'Ready' && <ReadyCount snap={snap} />}
      {q.gallery && (
        <div className="gallery" style={{ '--n': Math.min(4, q.gallery.length) } as CSSProperties}>
          {q.gallery.map(item => (
            <figure key={item.label} className={item.state ?? ''}>
              {item.image ? <img className="sketch" src={item.image} alt="" /> : <Still strokes={item.strokes ?? []} />}
              <figcaption>
                <b>{item.label}</b>
                {item.name && <span>{item.name}</span>}
                {chips(item.players)}
              </figcaption>
            </figure>
          ))}
        </div>
      )}
      {q.options && (
        <div className={`options ${visual || many ? 'compact' : ''} ${votes ? 'voted' : ''} ${wordy ? 'wordy' : ''}`}>
          {q.options.map((option, i) => (
            <div
              key={i}
              className={`option c${i % 6} ${held ? (dropped.includes(i) ? 'wrong' : 'held') : (option.state ?? '')}`}
              style={{ '--w': `${(100 * (option.players?.length ?? 0)) / (votes || 1)}%`, ...(option.color && { '--c': option.color }) } as CSSProperties}
            >
              {/* No letters: every phone has its own order, so "it is B" would mean something else on each. The colours match. */}
              <span className="letter">{option.label ?? (option.state === 'correct' && !held && !option.color ? '✓' : null)}</span>
              <span className="text">
                {option.text}
                {!held && option.note && <small>{option.note}</small>}
              </span>
              <span className="picks">
                {snap.players
                  .filter(p => option.players?.includes(p.id))
                  .map(p => (
                    <Face key={p.id} avatar={p.avatar} color={p.color} photo={p.photo} />
                  ))}
              </span>
            </div>
          ))}
        </div>
      )}
      {!visual && result}
      {q.note && !held && <p className="note">{q.note}</p>}
      {/* Always there under a set of options, so the bars do not move when the fun fact arrives. */}
      {(q.funFact || q.options) && <p className="funfact">{!held && q.funFact}</p>}
    </>
  )
}

/** The memory game's pads. While playing, one lights up at a time (ms each); afterwards the whole sequence stands in a row. */
function Flash({ flash, ms }: { flash: NonNullable<HostQuestion['flash']>; ms: number }) {
  const [at, setAt] = useState(-1)
  useEffect(() => {
    if (!flash.playing) return
    const started = Date.now() + 700 // a breath before the first one
    const id = setInterval(() => setAt(Math.floor((Date.now() - started) / ms)), 50)
    return () => clearInterval(id)
  }, [flash.playing, ms])
  if (!flash.playing)
    return (
      <div className="flash row">
        {flash.items.map((pad, i) => (
          <i key={i} style={{ background: flash.colors[pad] }}>
            {i + 1}
          </i>
        ))}
      </div>
    )
  // A lit pad fades out before its turn is over, and is a new element every turn, so the same pad twice in a row reads as two flashes.
  const lit = at >= 0 && at < flash.items.length ? flash.items[at] : -1
  return (
    <div className="flash">
      {flash.colors.map((color, pad) => (
        <i key={`${pad}-${pad === lit ? at : 'off'}`} className={pad === lit ? 'lit' : ''} style={{ '--c': color, animationDuration: `${ms * 0.85}ms` } as CSSProperties} />
      ))}
    </div>
  )
}

/** The question image, with the optional hidden rectangle and the blur that clears as time runs out. */
function Picture({ q, snap }: { q: HostQuestion; snap: Snapshot }) {
  const remaining = useRemaining(snap)
  const blur = q.effect === 'blur' && remaining != null && snap.durationMs ? 7 * (remaining / snap.durationMs) ** 1.5 : 0
  return (
    <div className="picture">
      <div className="frame">
        <img src={`/media/${q.image}`} alt="" style={blur ? { filter: `blur(${blur}cqh)` } : undefined} />
        {q.cover && (
          <i className="cover" style={{ left: `${q.cover.x}%`, top: `${q.cover.y}%`, width: `${q.cover.w}%`, height: `${q.cover.h}%` }} />
        )}
      </div>
    </div>
  )
}
