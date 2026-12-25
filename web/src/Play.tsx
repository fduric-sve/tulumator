import type { HubConnection } from '@microsoft/signalr'
import { Fragment, useEffect, useRef, useState, type CSSProperties, type FormEvent, type ReactNode } from 'react'
import { Buddy, Face, useRoom, wall } from './art'
import { GUESTS } from './objects'
import { store, useAutoLeft, useHold, useHub, useRemaining } from './hub'
import { bodovi } from './i18n'
import { inputs } from './inputs'
import { SensorButton, sensorsWork } from './mini'
import { deal, PRESETS } from './party'
import { keepResult, photoCanvas } from './picture'
import { QuestionView } from './QuestionView'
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
  const { conn, snap, online, trouble } = useHub(async c => {
    const token = store.get(storageKey)
    if (!token) return false
    if (await c.invoke<boolean>('Rejoin', code, token)) {
      // The server forgets what a phone can do when its connection drops: say again that the motion games work here.
      if (sensorsWork()) void c.invoke('Sensors', true).catch(() => {})
      return true
    }
    store.remove(storageKey) // room is gone (e.g. the server restarted)
    return false
  })
  useWakeLock()
  useRoom(snap && snap.phase !== 'Lobby' && snap.phase !== 'FinalResults' ? snap.round?.category : null)
  const volume = snap?.volume
  useEffect(() => setVolume((volume ?? 100) / 100), [volume])

  const hold = useHold(snap)
  const held = hold != null
  // A sound and a buzz when the answer is revealed: for those who scored or got it wrong, not for a spectator or
  // somebody who had nothing to answer. (The first touch is what lets the browser play audio: see sound.ts.)
  const revealed = snap?.phase === 'Reveal' && !held
  useEffect(() => {
    if (!revealed || !snap || snap.role === 'audience') return
    const gain = snap.players.find(p => p.id === snap.meId)?.gain ?? 0
    if (gain > 0) {
      sounds.good()
      navigator.vibrate?.(80)
    } else if (snap.reveal?.tone === 'bad' || gain < 0) {
      sounds.bad()
      navigator.vibrate?.([60, 60, 60])
    }
  }, [revealed])

  // Leaving the page in the middle of a game asks first (where the browser allows a page to ask).
  const playing = !!snap && snap.phase !== 'Lobby' && snap.phase !== 'FinalResults'
  useEffect(() => {
    if (!playing) return
    const ask = (e: BeforeUnloadEvent) => e.preventDefault()
    window.addEventListener('beforeunload', ask)
    return () => window.removeEventListener('beforeunload', ask)
  }, [playing])

  const enter = async (as: string) => {
    try {
      const result = await conn!.invoke<{ token?: string; error?: string }>('Join', code, as)
      if (result.token) store.set(storageKey, result.token)
      else setError(result.error ?? 'Nešto je pošlo po zlu.')
    } catch {
      setError('Nema veze sa serverom.')
    }
  }
  const join = (e: FormEvent) => {
    e.preventDefault()
    void enter(name)
  }

  // At the door: is there such a room, and is anybody missing from it? Somebody who dropped out comes back with one
  // tap on their name. Asked again every time the door is shown (so also after a rejoin that failed).
  const [who, setWho] = useState<{ exists: boolean; away: string[] } | null>(null)
  const atDoor = online && !snap
  useEffect(() => {
    if (!atDoor || !conn) return
    let live = true
    conn.invoke<{ exists: boolean; away: string[] }>('Who', code).then(
      answer => live && setWho(answer),
      () => {}, // a server that cannot say: the door is the plain name form
    )
    return () => {
      live = false
    }
  }, [atDoor, conn])

  // My turn while the others wait (I describe, I draw, I pick the next game): a buzz and a flash, because by then
  // nobody is looking at their phone. Not on a question that everybody answers.
  const step = `${snap?.round?.index}-${snap?.round?.questionIndex}-${snap?.phase}`
  const asked = !!snap?.input && !snap.input.passive && !!snap.players.find(p => p.id === snap.meId)?.waiting
  const [flash, setFlash] = useState(0)
  const drafted = useRef<{ step: string; value: unknown } | null>(null)
  useEffect(() => {
    if (!asked || !snap?.players.some(p => p.id !== snap.meId && p.connected && !p.waiting)) return
    navigator.vibrate?.([120, 60, 120])
    setFlash(n => n + 1)
  }, [asked, step])

  if (!snap) {
    if (!online) return <div className="splash">{trouble ? 'Ne mogu se spojiti. Pokušavam ponovno…' : 'Spajanje…'}</div>
    if (who && !who.exists)
      return (
        <form className="phone form" onSubmit={e => e.preventDefault()}>
          <h1>Soba {code}</h1>
          <p className="error" role="alert">
            Soba ne postoji.
          </p>
          <a className="big" href="/play">
            Drugi kod sobe
          </a>
        </form>
      )
    return (
      <form className="phone form" onSubmit={join}>
        <h1>Soba {code}</h1>
        {!!who?.away.length && (
          <div className="back">
            Vraćaš se u igru?
            {who.away.map(away => (
              <button key={away} type="button" className="big quiet" onClick={() => void enter(away)}>
                {away}
              </button>
            ))}
          </div>
        )}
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
        {/* The way out of a room that is gone, or of a mistyped code. */}
        <a href="/play">Drugi kod sobe</a>
      </form>
    )
  }

  // The last thing sent in this step: an answer that is taken back is there to be corrected, not written again.
  const now = `${snap.round?.index}-${snap.round?.questionIndex}-${snap.phase}`
  if (snap.sent != null) drafted.current = { step: now, value: snap.sent }
  const draft = drafted.current?.step === now ? drafted.current.value : undefined
  const send = (method: string, ...args: unknown[]) => void conn!.invoke(method, ...args).catch(console.error)
  // A photo is too big for the hub: it goes up over HTTP, with the player's token to say whose it is.
  const photo = async (jpeg: Blob): Promise<SubmitResult> => {
    try {
      const answer = await fetch(`/photo/${code}`, { method: 'POST', headers: { 'X-Player-Token': store.get(storageKey) ?? '', 'Content-Type': 'image/jpeg' }, body: jpeg })
      if (answer.ok) return { ok: true }
      const why = (await answer.text().catch(() => '')).trim()
      return { ok: false, error: why && why.length < 120 && !/^[<{]/.test(why) ? why : null }
    } catch {
      return { ok: false, error: 'Nema veze sa serverom.' }
    }
  }
  // Whether the screen has room for the small TV next to what is being asked: yes with a field to type into or up
  // to three buttons, no with anything taller (then the small TV folds into a button that opens it full screen).
  const asking = !!snap.input && !snap.players.find(p => p.id === snap.meId)?.answered
  const roomy = !asking || ['text', 'number', 'slider', 'word'].includes(snap.input!.type) || (['choice', 'vote'].includes(snap.input!.type) && (snap.input!.options?.length ?? 0) <= 3)
  const playingMini = snap.input?.type === 'mini' && !snap.input.passive && !snap.players.find(p => p.id === snap.meId)?.answered
  if (snap.role === 'audience') return <Watching snap={snap as unknown as AudienceSnapshot} send={send} online={online} />
  const me = snap.players.find(p => p.id === snap.meId)!
  const rank = 1 + snap.players.filter(p => p.score > me.score).length // equal points share a place

  return (
    <div className={online ? 'phone' : 'phone off'}>
      <header>
        <Face avatar={me.avatar} color={me.color} photo={me.photo} />
        <span>{me.name}</span>
        {snap.showPoints && snap.phase !== 'Lobby' && <b>{held ? me.score - (me.gain ?? 0) : me.score}</b>}
      </header>
      <div className="body">
        {snap.phase === 'Lobby' && <PhoneMenu snap={snap} send={send} />}
        {/* No TV in the room: the question, and what the TV would show for it, are on the phone. */}
        {snap.noTv && snap.question && !OWN_SCREEN.includes(snap.input?.type ?? '') && <PocketTv key={`${snap.round?.index}-${snap.round?.questionIndex}`} snap={snap} conn={conn} folded={!roomy} standing={hold} />}
        {screen(
          snap,
          rank,
          value => conn!.invoke<SubmitResult>('SubmitAnswer', value),
          stroke => void conn!.send('Stroke', stroke).catch(console.error),
          send,
          photo,
          (value, done) => void conn!.send('Progress', value, done).catch(console.error),
          held,
          draft,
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
        {snap.next && !held && (
          <NextButton
            key={`${snap.phase}-${snap.round?.index}-${snap.round?.questionIndex}`}
            label={snap.next}
            snap={snap}
            go={() => void conn!.invoke('PlayerNext').catch(console.error)}
          />
        )}
        {/* A phone that may: stop the clock, or give everybody a little longer. Above the "Pauza" curtain, to end it. */}
        {/* Not while a mini-game is being played: there the whole screen is the game, and a stray thumb would stop it. */}
        {snap.controls && (snap.deadline != null || snap.autoAt != null || snap.paused) && (!playingMini || snap.paused) && (
          <div className="jokers ctl">
            <button onClick={() => send('PlayerPause')}>{snap.paused ? 'Nastavi' : 'Pauza'}</button>
            {!snap.paused && snap.deadline != null && <button onClick={() => send('PlayerAddTime')}>+15 s</button>}
          </div>
        )}
        {me.leader && snap.phase !== 'Lobby' && snap.phase !== 'FinalResults' && !playingMini && <AbortButton go={() => send('PlayerReset')} />}
      </div>
      {snap.paused && <div className="overlay">Pauza</div>}
      {!online && <div className="toast">Veza je prekinuta, spajam se ponovno…</div>}
      {flash > 0 && <i key={flash} className="turn" />}
    </div>
  )
}

function screen(
  snap: Snapshot,
  rank: number,
  submit: (value: unknown) => Promise<SubmitResult>,
  stroke: (batch: unknown) => void,
  send: (method: string, ...args: unknown[]) => void,
  photo: (jpeg: Blob) => Promise<SubmitResult>,
  progress: (value: number, done: boolean) => void,
  held: boolean,
  draft: unknown,
): ReactNode {
  const { round, reveal, input, twist, goal } = snap
  const twisted = twist && <p className="hint">Preokret: {twist.title}</p>
  const me = snap.players.find(p => p.id === snap.meId)!
  const gain = me.gain ?? 0

  // Something to do: show the input and nothing else.
  const Input = input && inputs[input.type]
  // After a tap on big buttons the choice stays on screen, lit, instead of being replaced by a message.
  const withdraw = snap.canWithdraw && (
    <button className="big quiet" onClick={() => send('Withdraw')}>
      Povuci odgovor
    </button>
  )
  const kept = me.answered && (input?.type === 'choice' || input?.type === 'vote')
  if (input && Input && (!me.answered || kept)) {
    return (
      <div className={`asking ${kept ? 'kept' : ''}`}>
        <div className="label">{kept ? 'Odgovor zaprimljen. Čekamo ostale…' : input.type === 'mini' && input.passive ? 'Pripremi se' : (input.label ?? (round?.tiebreak ? 'Razigravanje' : round ? `Pitanje ${round.questionIndex + 1}/${round.questionCount}` : ''))}</div>
        {snap.deadline != null && <TimeBar snap={snap} />}
        {/* Keyed per question and step so local input state never leaks into the next one. */}
        <Input key={`${round?.index}-${round?.questionIndex}-${snap.phase}`} spec={input} submit={submit} stroke={stroke} photo={photo} progress={progress} clock={snap} sent={snap.sent} draft={draft} />
        {kept && withdraw}
        {snap.jokers && !input.passive && !kept && input.type !== 'mini' && <JokerBar snap={snap} send={send} />}
        {!input.passive && input.type !== 'mini' && <Bets snap={snap} send={send} />}
      </div>
    )
  }

  switch (snap.phase) {
    case 'Lobby':
      return null // the menu: see PhoneMenu
    case 'RoundIntro': {
      const boosted = round!.booster === me.name ? `Ti si birao: u ovoj igri tvoji bodovi vrijede ×${round!.boost.toLocaleString('hr')}!` : null
      if (!round!.howTo?.length)
        return (
          <>
            <Status title={round!.title} text={boosted ?? (round!.tiebreak ? 'Razigravanje' : `${round!.category} · pripremi se…`)} />
            {twisted}
          </>
        )
      // How the game is played, the same steps as on the TV.
      return (
        <div className="status">
          <h1>{round!.title}</h1>
          {boosted && <p>{boosted}</p>}
          <ol className="how">
            {round!.howTo.slice(0, 4).map(line => (
              <li key={line}>{line}</li>
            ))}
          </ol>
          {twisted}
        </div>
      )
    }
    case 'Reveal': {
      if (held) return <Status title="Točan odgovor je…" />
      const points = !snap.showPoints || !gain ? null : (gain > 0 ? '+' : '') + bodovi(gain)
      // Each part is a text of its own, so each is translated by itself.
      const parts = [reveal?.text, points, me.streak >= 3 && `niz ${me.streak}`].filter(Boolean) as string[]
      const tone = (reveal?.tone as 'good' | 'bad' | null) ?? (gain > 0 ? 'good' : gain < 0 ? 'bad' : undefined)
      return (
        <>
          <Status
            face={<Face avatar={me.avatar} color={me.color} photo={me.photo} mood={gain > 0 ? 'win' : gain < 0 ? 'low' : undefined} />}
            tone={tone ?? undefined}
            title={reveal?.title ?? (gain > 0 ? 'Bravo!' : 'Ovaj put ništa')}
            text={parts.length ? parts.flatMap((part, i) => (i ? [' · ', part] : [part])) : undefined}
          />
          {/* What the whole company is playing for together in this game. */}
          {goal && <p className="hint">{goal.done ? `Cilj ispunjen! +${goal.bonus} svima` : `Cilj: ${goal.reached} / ${goal.target}`}</p>}
          {!snap.noTv && <Top snap={snap} />}
        </>
      )
    }
    case 'Scoreboard':
      return (
        <>
          {snap.challenge?.mine ? <Status title="Izazov za tebe" text={snap.challenge.text} /> : <Status title={`${rank}. mjesto`} text={bodovi(me.score)} />}
          <Top snap={snap} />
          {twisted}
        </>
      )
    case 'FinalResults':
      return (
        <>
          <Status title={`${rank}. mjesto`} text={`Kraj igre · ${bodovi(me.score)}`} />
          <button className="big quiet" onClick={() => void keepResult(snap, true)}>
            Podijeli rezultat
          </button>
        </>
      )
  }
  if (me.answered) {
    const own = typeof snap.sent === 'string' || typeof snap.sent === 'number' ? `Tvoj odgovor: ${snap.sent}` : 'Čekamo ostale…'
    return (
      <>
        <Status title="Odgovor zaprimljen" text={own} />
        {withdraw}
      </>
    )
  }
  return <Status title={round?.tiebreak ? 'Razigravanje: gledaj TV' : 'Gledaj TV'} />
}

/** Inputs that need the whole phone; what the TV would say meanwhile can wait. */
const OWN_SCREEN = ['maze', 'bomb', 'manual', 'sketch', 'word']

/**
 * The evening without a TV: the question as text, and whenever there is something to look at (a picture that is
 * still hidden, a map, a drawing, the answers at the reveal) the TV's own view of it in a small 16:9 frame.
 * A tap opens the frame over the whole screen, turned on its side; another tap closes it.
 */
function PocketTv({ snap, conn, folded, standing }: { snap: Snapshot; conn: HubConnection | null; folded: boolean; standing: number | null }) {
  const q = snap.question!
  const [full, setFull] = useState(false)
  const rich = !!(q.map || q.strokes || q.gallery || q.flash || q.grid || q.race || q.answers || q.answer || q.funFact || (q.image && (q.effect || q.cover)) || (snap.phase === 'Reveal' && q.options))
  return (
    <>
      {q.prompt && <p className="asked">{q.prompt}</p>}
      {q.note && <p className="hint">{q.note}</p>}
      {q.image && !rich && <img className="asked-image" src={`/media/${q.image}`} alt="" />}
      {rich &&
        (folded && !full ? (
          <button className="big quiet bet" onClick={() => setFull(true)}>
            Prikaži ekran
          </button>
        ) : (
          <div className={full ? 'pocket full' : 'pocket'} role="button" aria-label="Prikaži ekran" onClick={() => setFull(!full)}>
            <main>
              <QuestionView q={q} snap={snap} conn={conn} standing={standing} act={() => {}} />
            </main>
          </div>
        ))}
    </>
  )
}

/** The menu on a phone: everybody picks a team for the games in pairs, and the leader can start a game. */
function PhoneMenu({ snap, send }: { snap: Snapshot; send: (method: string, ...args: unknown[]) => void }) {
  const me = snap.players.find(p => p.id === snap.meId)!
  // A tap in a long list is easily a slip, and a game that has started cannot be called off from the phone: ask first.
  const [ask, setAsk] = useState<{ title: string; ids: string[] } | null>(null)
  if (ask)
    return (
      <div className="bets ask">
        <p className="label">{`Pokreni ${ask.title}?`}</p>
        <button
          className="big"
          onClick={() => {
            send('PlayerPlay', ask.ids)
            setAsk(null)
          }}
        >
          Pokreni
        </button>
        <button className="big quiet" onClick={() => setAsk(null)}>
          Odustani
        </button>
      </div>
    )
  return (
    <div className="pmenu">
      <div className="label">Tvoj lik</div>
      <div className="faces" role="radiogroup" aria-label="Tvoj lik">
        {GUESTS.map((_, i) => (
          <button key={i} role="radio" aria-checked={!me.photo && me.avatar === i} aria-label={GUESTS[i][0]} className={!me.photo && me.avatar === i ? 'on' : ''} onClick={() => send('SetAvatar', i)}>
            <Face avatar={i} color={me.color} />
          </button>
        ))}
      </div>
      <PhotoButton worn={!!me.photo} send={send} />
      <SensorButton send={send} />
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
              onClick={() => setAsk({ title: 'Remix party', ids: deal(snap.menu!, PRESETS.mix.games, snap.players.length) })}
            >
              <span className="pic">
                <Buddy of="" />
              </span>
              <b>Remix party</b>
              <span>Šest nasumičnih igara, bodovi se zbrajaju</span>
            </button>
            {snap.menu.map((g, i) => (
              <Fragment key={g.id}>
                {g.group !== snap.menu![i - 1]?.group && <h2 style={{ '--c': wall(g.group) } as CSSProperties}>{g.group}</h2>}
                <button disabled={!!g.problem} onClick={() => setAsk({ title: g.title, ids: [g.id] })}>
                  <span className="pic">
                    <Buddy of={g.id} />
                  </span>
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

/** The superpowers. "Krađa" asks whom to take from before it is played. */
function JokerBar({ snap, send }: { snap: Snapshot; send: (method: string, ...args: unknown[]) => void }) {
  const [stealing, setStealing] = useState(false)
  if (stealing)
    return (
      <div className="bets">
        <p>{`Od koga uzimaš ${bodovi(snap.stealAmount)}?`}</p>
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
      send('SetPhoto', (await photoCanvas(file, 160, true)).toDataURL('image/jpeg', 0.8))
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
    <div className={online ? 'phone' : 'phone off'}>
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

/** The top three of the table, and the owner of this phone when they are further down. */
function Top({ snap }: { snap: Snapshot }) {
  if (!snap.showPoints || snap.players.length < 2) return null
  const order = [...snap.players].sort((a, b) => b.score - a.score)
  return (
    <ol className="top3">
      {order
        .filter((p, i) => i < 3 || p.id === snap.meId)
        .map(p => (
          <li key={p.id} className={p.id === snap.meId ? 'me' : ''}>
            <Face avatar={p.avatar} color={p.color} photo={p.photo} />
            {p.name} <b>{p.score}</b>
          </li>
        ))}
    </ol>
  )
}

function Status({ title, text, tone, face }: { title: string; text?: ReactNode; tone?: 'good' | 'bad'; face?: ReactNode }) {
  return (
    <div className={`status ${tone ?? ''}`}>
      {face}
      <h1>{title}</h1>
      {text && <p>{text}</p>}
    </div>
  )
}

/** The leader's way out of a game without walking to the laptop. Two taps, so a stray thumb does not end the evening. */
function AbortButton({ go }: { go: () => void }) {
  const [armed, setArmed] = useState(false)
  useEffect(() => {
    if (!armed) return
    const id = setTimeout(() => setArmed(false), 4000)
    return () => clearTimeout(id)
  }, [armed])
  return (
    <button className="abort" onClick={() => (armed ? go() : setArmed(true))}>
      {armed ? 'Sigurno? Dodirni opet' : 'Prekini igru'}
    </button>
  )
}

/** "Dalje", on a phone that may press it. Armed a moment after it appears, so a double tap cannot skip two screens. */
function NextButton({ label, snap, go }: { label: string; snap: Snapshot; go: () => void }) {
  const [armed, setArmed] = useState(false)
  // When the game is about to move on by itself, the button counts the seconds down.
  const auto = useAutoLeft(snap)
  useEffect(() => {
    const id = setTimeout(() => setArmed(true), 700)
    return () => clearTimeout(id)
  }, [])
  return (
    <button className="big next" disabled={!armed} onClick={go}>
      {label}
      {auto != null && ` (${Math.ceil(auto / 1000)})`}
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
