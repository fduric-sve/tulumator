import { Fragment, useEffect, useState, type FormEvent, type ReactNode } from 'react'
import { AVATARS, Face, Mark, tint } from './art'
import { useHub, useMiniOpen, useRemaining } from './hub'
import { inputs } from './inputs'
import { setVolume, sounds } from './sound'
import { REACTIONS, type AudienceSnapshot, type Snapshot, type SubmitResult } from './types'

const JOKERS: [string, string][] = [
  ['fifty', '50:50'],
  ['double', 'Bodovi ×2'],
  ['steal', 'Krađa'],
]

export default function Play() {
  const code = (new URLSearchParams(location.search).get('room') ?? '').trim().toUpperCase()
  return code ? <Room code={code} /> : <CodeForm />
}

function CodeForm() {
  const [code, setCode] = useState('')
  const go = (e: FormEvent) => {
    e.preventDefault()
    location.search = `?room=${encodeURIComponent(code.trim().toUpperCase())}`
  }
  return (
    <form className="phone form" onSubmit={go}>
      <h1>Tulumator</h1>
      <label>
        Kod sobe s TV-a
        <input
          className="code"
          value={code}
          onChange={e => setCode(e.target.value)}
          maxLength={4}
          autoCapitalize="characters"
          autoComplete="off"
          autoFocus
        />
      </label>
      <button className="big" disabled={code.trim().length !== 4}>
        Dalje
      </button>
    </form>
  )
}

function Room({ code }: { code: string }) {
  const storageKey = `trivia:player:${code}`
  const [name, setName] = useState('')
  const [error, setError] = useState('')
  const { conn, snap, online } = useHub(async c => {
    const token = localStorage.getItem(storageKey)
    if (!token) return false
    if (await c.invoke<boolean>('Rejoin', code, token)) return true
    localStorage.removeItem(storageKey) // room is gone (e.g. the server restarted)
    return false
  })
  useWakeLock()
  const volume = snap?.volume
  useEffect(() => setVolume((volume ?? 100) / 100), [volume])

  // A sound and a buzz when the answer is revealed. (The join tap is what lets the browser play audio.)
  const revealed = snap?.phase === 'Reveal'
  useEffect(() => {
    if (!revealed || !snap) return
    const gain = snap.players.find(p => p.id === snap.meId)?.gain ?? 0
    if (gain > 0) sounds.good()
    else if (snap.reveal?.tone === 'bad' || gain < 0) sounds.bad()
    navigator.vibrate?.(gain > 0 ? 80 : [60, 60, 60])
  }, [revealed])

  // Leaving the page in the middle of a game asks first (where the browser allows a page to ask).
  const playing = !!snap && snap.phase !== 'Lobby' && snap.phase !== 'FinalResults'
  useEffect(() => {
    if (!playing) return
    const ask = (e: BeforeUnloadEvent) => e.preventDefault()
    window.addEventListener('beforeunload', ask)
    return () => window.removeEventListener('beforeunload', ask)
  }, [playing])

  const join = async (e: FormEvent) => {
    e.preventDefault()
    try {
      const result = await conn!.invoke<{ token?: string; error?: string }>('Join', code, name)
      if (result.token) localStorage.setItem(storageKey, result.token)
      else setError(result.error ?? 'Nešto je pošlo po zlu.')
    } catch {
      setError('Nema veze sa serverom.')
    }
  }

  if (!snap) {
    if (!online) return <div className="splash">Spajanje…</div>
    return (
      <form className="phone form" onSubmit={join}>
        <h1>Soba {code}</h1>
        <label>
          Tvoje ime
          <input
            value={name}
            onChange={e => {
              setName(e.target.value)
              setError('')
            }}
            maxLength={12}
            autoComplete="off"
            autoFocus
          />
        </label>
        {error && (
          <p className="error" role="alert">
            {error}
          </p>
        )}
        <button className="big" disabled={!name.trim()}>
          Uđi u igru
        </button>
      </form>
    )
  }

  const send = (method: string, ...args: unknown[]) => void conn!.invoke(method, ...args).catch(console.error)
  if (snap.role === 'audience') return <Watching snap={snap as unknown as AudienceSnapshot} send={send} online={online} />
  const me = snap.players.find(p => p.id === snap.meId)!
  const rank = 1 + snap.players.filter(p => p.score > me.score).length // equal points share a place

  return (
    <div className="phone">
      <header>
        <Face avatar={me.avatar} color={me.color} photo={me.photo} />
        <span>{me.name}</span>
        {snap.showPoints && snap.phase !== 'Lobby' && <b>{me.score}</b>}
      </header>
      <div className="body">
        {snap.phase === 'Lobby' && <PhoneMenu snap={snap} send={send} />}
        {screen(
          snap,
          rank,
          value => conn!.invoke<SubmitResult>('SubmitAnswer', value),
          stroke => void conn!.send('Stroke', stroke).catch(console.error),
          send,
        )}
        {snap.shop && Object.keys(snap.shop).length > 0 && (
          <div className="shop">
            <span>Kupi supermoć</span>
            {JOKERS.filter(([kind]) => kind in snap.shop!).map(([kind, label]) => (
              <button key={kind} disabled={me.score < snap.shop![kind]} onClick={() => send('Buy', kind)}>
                {label}
                <b>{snap.shop![kind]}</b>
              </button>
            ))}
          </div>
        )}
        {snap.phase !== 'Lobby' && (!snap.input || me.answered) && <ReactBar send={send} />}
        {snap.next && (
          <NextButton
            key={`${snap.phase}-${snap.round?.index}-${snap.round?.questionIndex}`}
            label={snap.next}
            go={() => void conn!.invoke('PlayerNext').catch(console.error)}
          />
        )}
      </div>
      {snap.paused && <div className="overlay">Pauza</div>}
      {!online && <div className="toast">Veza je prekinuta, spajam se ponovno…</div>}
    </div>
  )
}

function screen(
  snap: Snapshot,
  rank: number,
  submit: (value: unknown) => Promise<SubmitResult>,
  stroke: (batch: unknown) => void,
  send: (method: string, ...args: unknown[]) => void,
): ReactNode {
  const { round, reveal, input } = snap
  const me = snap.players.find(p => p.id === snap.meId)!
  const gain = me.gain ?? 0

  // Something to do: show the input and nothing else.
  const Input = input && inputs[input.type]
  // After a tap on big buttons the choice stays on screen, lit, instead of being replaced by a message.
  const kept = me.answered && (input?.type === 'choice' || input?.type === 'vote')
  if (input && Input && (!me.answered || kept)) {
    return (
      <div className={`asking ${kept ? 'kept' : ''}`}>
        <div className="label">{kept ? 'Odgovor zaprimljen. Čekamo ostale…' : (input.label ?? (round ? `Pitanje ${round.questionIndex + 1}/${round.questionCount}` : ''))}</div>
        {snap.deadline != null && <TimeBar snap={snap} />}
        {/* Keyed per question and step so local input state never leaks into the next one. */}
        <Input key={`${round?.index}-${round?.questionIndex}-${snap.phase}`} spec={input} submit={submit} stroke={stroke} />
        {snap.jokers && !input.passive && !kept && <JokerBar snap={snap} send={send} />}
        {!input.passive && <Bets snap={snap} send={send} />}
      </div>
    )
  }

  switch (snap.phase) {
    case 'Lobby':
      return null // the menu: see PhoneMenu
    case 'RoundIntro':
      return <Status title={round!.title} text={round!.booster === me.name ? `Ti si birao: u ovoj igri tvoji bodovi vrijede ×${round!.boost.toLocaleString('hr')}!` : `${round!.category} · pripremi se…`} />
    case 'Reveal': {
      const points = !snap.showPoints ? null : gain > 0 ? `+${gain} bodova` : gain < 0 ? `${gain} bodova` : null
      const tone = (reveal?.tone as 'good' | 'bad' | null) ?? (gain > 0 ? 'good' : gain < 0 ? 'bad' : undefined)
      return (
        <Status
          tone={tone ?? undefined}
         
          title={reveal?.title ?? (gain > 0 ? 'Bravo!' : 'Ovaj put ništa')}
          text={[reveal?.text, points, me.streak >= 3 && `niz ${me.streak}`].filter(Boolean).join(' · ') || undefined}
        />
      )
    }
    case 'Scoreboard':
      return (
        <>
          {snap.challenge?.mine ? <Status title="Izazov za tebe" text={snap.challenge.text} /> : <Status title={`${rank}. mjesto`} text={`${me.score} bodova`} />}
          {snap.mini && <Tapper snap={snap} send={send} />}
        </>
      )
    case 'FinalResults':
      return <Status title={`${rank}. mjesto`} text={`Kraj igre · ${me.score} bodova`} />
  }
  if (me.answered) return <Status title="Odgovor zaprimljen" text="Čekamo ostale…" />
  return <Status title="Gledaj TV" />
}

/** The menu on a phone: everybody picks a team for the games in pairs, and the leader can start a game. */
function PhoneMenu({ snap, send }: { snap: Snapshot; send: (method: string, ...args: unknown[]) => void }) {
  const me = snap.players.find(p => p.id === snap.meId)!
  return (
    <div className="pmenu">
      <div className="label">Tvoj lik</div>
      <div className="faces" role="radiogroup" aria-label="Tvoj lik">
        {Array.from({ length: AVATARS }, (_, i) => (
          <button key={i} role="radio" aria-checked={!me.photo && me.avatar === i} aria-label={`lik ${i + 1}`} className={!me.photo && me.avatar === i ? 'on' : ''} onClick={() => send('SetAvatar', i)}>
            <Face avatar={i} color={me.color} />
          </button>
        ))}
      </div>
      <PhotoButton worn={!!me.photo} send={send} />
      <div className="label">Tvoj tim za igre u parovima</div>
      <div className="teams">
        {[...'ABCD'].map((letter, i) => (
          <button key={letter} className={me.team === i ? 'on' : ''} aria-pressed={me.team === i} onClick={() => send('SetTeam', me.team === i ? -1 : i)}>
            <b>Tim {letter}</b>
            <span>
              {snap.players
                .filter(p => p.team === i)
                .map(p => p.name)
                .join(', ') || 'prazno'}
            </span>
          </button>
        ))}
      </div>
      {snap.menu ? (
        <>
          <div className="label">Ti si kapetan: odaberi igru</div>
          <div className="games">
            <button
              className="mix"
              style={tint('mode-mix')}
              onClick={() => {
                const ready = snap.menu!.filter(g => !g.problem).map(g => g.id)
                for (let i = ready.length - 1; i > 0; i--) {
                  const j = Math.floor(Math.random() * (i + 1))
                  ;[ready[i], ready[j]] = [ready[j], ready[i]]
                }
                send('PlayerPlay', ready.slice(0, 6))
              }}
            >
              <Mark of="mode-mix" />
              <b>Remix party</b>
              <span>Šest nasumičnih igara, bodovi se zbrajaju</span>
            </button>
            {snap.menu.map((g, i) => (
              <Fragment key={g.id}>
                {g.group !== snap.menu![i - 1]?.group && <h2>{g.group}</h2>}
                <button disabled={!!g.problem} style={tint(g.id, g.group)} onClick={() => send('PlayerPlay', [g.id])}>
                  <Mark of={g.id} group={g.group} />
                  <b>{g.title}</b>
                  {g.problem && <span>{g.problem}</span>}
                </button>
              </Fragment>
            ))}
          </div>
        </>
      ) : (
        <p className="hint">Igru bira kapetan ili netko za laptopom. Gledaj TV.</p>
      )}
    </div>
  )
}

/** The reflex mini-game during the table: one big button. A tap before it opens puts you out. */
function Tapper({ snap, send }: { snap: Snapshot; send: (method: string, ...args: unknown[]) => void }) {
  const open = useMiniOpen(snap)
  const mini = snap.mini!
  if (mini.winner) return <p className="hint">Brzi prsti: {mini.winner} +{mini.bonus}</p>
  if (mini.out) return <p className="hint">Prerano! Ovaj put si ispao iz brzih prstiju.</p>
  return (
    <button className={`big tapper ${open ? 'go' : ''}`} onPointerDown={() => send('Tap')}>
      {open ? 'SAD!' : 'Brzi prsti: čekaj znak…'}
    </button>
  )
}

/** The superpowers. "Krađa" asks whom to take from before it is played. */
function JokerBar({ snap, send }: { snap: Snapshot; send: (method: string, ...args: unknown[]) => void }) {
  const [stealing, setStealing] = useState(false)
  if (stealing)
    return (
      <div className="bets">
        <p>Od koga uzimaš {snap.stealAmount} bodova?</p>
        {snap.players
          .filter(p => p.id !== snap.meId)
          .map(p => (
            <div key={p.id}>
              <b>{p.name}</b>
              <span>{p.score}</span>
              <button
                onClick={() => {
                  send('UseJoker', 'steal', p.id)
                  setStealing(false)
                }}
              >
                uzmi
              </button>
            </div>
          ))}
        <button className="big quiet" onClick={() => setStealing(false)}>
          Natrag
        </button>
      </div>
    )
  return (
    <div className="jokers">
      {JOKERS.map(([kind, label]) => (
        <button
          key={kind}
          className={snap.jokers![kind]}
          disabled={snap.jokers![kind] !== 'ready'}
          onClick={() => (kind === 'steal' ? setStealing(true) : send('UseJoker', kind, null))}
        >
          {label}
        </button>
      ))}
    </div>
  )
}

/** A bet on another player while the clock runs. What it pays depends on where that player stands. */
function Bets({ snap, send }: { snap: Snapshot; send: (method: string, ...args: unknown[]) => void }) {
  const [open, setOpen] = useState(false)
  const name = (id: string) => snap.players.find(p => p.id === id)?.name
  if (snap.myBet)
    return (
      <p className="hint">
        Oklada: {name(snap.myBet.target)} odgovara {snap.myBet.right ? 'točno' : 'krivo'} (+{snap.myBet.win} ili −{snap.betStake})
      </p>
    )
  if (!snap.canBet?.length) return null
  if (!open)
    return (
      <button className="big quiet bet" onClick={() => setOpen(true)}>
        Oklada na drugog igrača
      </button>
    )
  return (
    <div className="bets">
      <p>Hoće li odgovoriti točno ili krivo? Promašena oklada stoji {snap.betStake}.</p>
      {snap.canBet.map(bet => (
        <div key={bet.id}>
          <b>{name(bet.id)}</b>
          <button onClick={() => send('Bet', bet.id, true)}>točno +{bet.right}</button>
          <button onClick={() => send('Bet', bet.id, false)}>krivo +{bet.wrong}</button>
        </div>
      ))}
      <button className="big quiet" onClick={() => setOpen(false)}>
        Natrag
      </button>
    </div>
  )
}

/** Your own picture instead of a drawn face: cropped to a square and shrunk on the phone before it is sent. */
function PhotoButton({ worn, send }: { worn: boolean; send: (method: string, ...args: unknown[]) => void }) {
  const [error, setError] = useState('')
  const pick = async (file: File | undefined) => {
    if (!file) return
    setError('')
    try {
      const image = await createImageBitmap(file)
      const side = Math.min(image.width, image.height)
      const canvas = document.createElement('canvas')
      canvas.width = canvas.height = 160
      canvas.getContext('2d')!.drawImage(image, (image.width - side) / 2, (image.height - side) / 2, side, side, 0, 0, 160, 160)
      send('SetPhoto', canvas.toDataURL('image/jpeg', 0.8))
    } catch {
      setError('Ta se slika ne može učitati. Probaj drugu.')
    }
  }
  return (
    <>
      <label className="big quiet upload">
        {worn ? 'Promijeni svoju sliku' : 'Ili učitaj svoju sliku'}
        <input
          type="file"
          accept="image/*"
          onChange={e => {
            void pick(e.target.files?.[0])
            e.target.value = ''
          }}
        />
      </label>
      {error && <p className="error">{error}</p>}
    </>
  )
}

/** Emoji that fly across the TV. */
function ReactBar({ send }: { send: (method: string, ...args: unknown[]) => void }) {
  return (
    <div className="react" aria-label="Reakcije">
      {REACTIONS.map(emoji => (
        <button key={emoji} onClick={() => send('React', emoji)}>
          {emoji}
        </button>
      ))}
    </div>
  )
}

/** A spectator's phone: cheer for one player on each question and send reactions. */
function Watching({ snap, send, online }: { snap: AudienceSnapshot; send: (method: string, ...args: unknown[]) => void; online: boolean }) {
  const picked = snap.players.find(p => p.id === snap.pick)
  return (
    <div className="phone">
      <header>
        <span>{snap.name} · publika</span>
        <b>{snap.score}</b>
      </header>
      <div className="body">
        {snap.canPick ? (
          <>
            <div className="label">Za koga navijaš na ovom pitanju?</div>
            <div className="choices">
              {snap.players.map(p => (
                <button key={p.id} className="choice" onClick={() => send('Cheer', p.id)}>
                  <Face avatar={p.avatar} color={p.color} photo={p.photo} />
                  <span>{p.name}</span>
                </button>
              ))}
            </div>
          </>
        ) : (
          <Status
            title={picked ? `Navijaš za: ${picked.name}` : (snap.title ?? 'Gledaš kao publika')}
            text={picked ? 'Ako osvoji bodove, i ti dobivaš 100.' : 'Soba je puna, pa si u publici. Na svakom pitanju biraš za koga navijaš.'}
          />
        )}
        <ReactBar send={send} />
      </div>
      {snap.paused && <div className="overlay">Pauza</div>}
      {!online && <div className="toast">Veza je prekinuta, spajam se ponovno…</div>}
    </div>
  )
}

function Status({ title, text, tone }: { title: string; text?: string; tone?: 'good' | 'bad' }) {
  return (
    <div className={`status ${tone ?? ''}`}>
      <h1>{title}</h1>
      {text && <p>{text}</p>}
    </div>
  )
}

/** The leader's "Dalje". Armed a moment after it appears, so a double tap cannot skip two screens. */
function NextButton({ label, go }: { label: string; go: () => void }) {
  const [armed, setArmed] = useState(false)
  useEffect(() => {
    const id = setTimeout(() => setArmed(true), 700)
    return () => clearTimeout(id)
  }, [])
  return (
    <button className="big next" disabled={!armed} onClick={go}>
      {label}
    </button>
  )
}

function TimeBar({ snap }: { snap: Snapshot }) {
  const remaining = useRemaining(snap) ?? 0
  return (
    <div className={`track ${remaining <= 5000 ? 'low' : ''}`}>
      <i style={{ width: `${(100 * remaining) / (snap.durationMs ?? 1)}%` }} />
    </div>
  )
}

/**
 * Keeps the phone's screen on. Browsers offer the Screen Wake Lock API only over HTTPS or on localhost, and a party
 * runs over plain HTTP on the home network, so there a tiny silent video playing in a loop does the job (nosleep.js).
 * A video may only start from a touch, so every touch starts it again: that also covers coming back to the page.
 */
function useWakeLock() {
  useEffect(() => {
    if (!('wakeLock' in navigator)) {
      let stopped = false
      let touch = () => {}
      void import('nosleep.js').then(({ default: NoSleep }) => {
        if (stopped) return
        const awake = new NoSleep()
        touch = () => void awake.enable().catch(() => {})
        document.addEventListener('pointerdown', touch)
      })
      return () => {
        stopped = true
        document.removeEventListener('pointerdown', touch)
      }
    }
    // The lock is released whenever the page is hidden, so take it again each time it becomes visible.
    const acquire = () => {
      if (document.visibilityState === 'visible') navigator.wakeLock?.request('screen').catch(() => {})
    }
    acquire()
    document.addEventListener('visibilitychange', acquire)
    return () => document.removeEventListener('visibilitychange', acquire)
  }, [])
}
