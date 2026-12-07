import QRCode from 'qrcode'
import { useEffect, useState, type CSSProperties } from 'react'
import type { HubConnection } from '@microsoft/signalr'
import { Buddy, Crown, Face, Mark, tint } from './art'
import { useHub, useMiniOpen, useRemaining } from './hub'
import { QuestionView } from './QuestionView'
import { music, setVolume, sounds } from './sound'
import type { GameConfig, LobbyInfo, PlayerInfo, Snapshot } from './types'

/** How many games a random party gets. */
const PARTY_SIZE = 6
const MAX_PARTY = 12 // as many tiles as the menu shows at once
const MAX_ROUNDS = 10

const TEAMS = 'ABCD'

type HostInfo = { code: string; hostToken: string; lanAddress: string | null; devMode: boolean }
type Send = (method: string, ...args: unknown[]) => void

const STORAGE_KEY = 'trivia:host'
const MAX_PLAYERS = 8
const CORE_PHASES = ['Lobby', 'RoundPick', 'RoundIntro', 'Wager', 'Reveal', 'Scoreboard', 'FinalResults']
const BETWEEN_GAMES = ['RoundPick', 'Scoreboard', 'FinalResults']
const JOKER_BADGES: Record<string, string> = { fifty: '50:50', double: '×2', steal: 'krađa', bet: 'oklada' }

export default function Host() {
  const [info, setInfo] = useState<HostInfo | null>(null)
  const [panel, setPanel] = useState<'setup' | 'adjust' | null>(null)
  // Resetting throws the whole game away, so it takes two clicks: the first one only arms the button for a few seconds.
  const [armed, setArmed] = useState(false)
  useEffect(() => {
    if (!armed) return
    const id = setTimeout(() => setArmed(false), 4000)
    return () => clearTimeout(id)
  }, [armed])
  const { conn, snap, online } = useHub(async c => {
    const saved = JSON.parse(localStorage.getItem(STORAGE_KEY) ?? 'null') as { code: string; hostToken: string } | null
    const room =
      (saved && (await c.invoke<HostInfo | null>('RejoinHost', saved.code, saved.hostToken))) ||
      (await c.invoke<HostInfo>('CreateRoom'))
    localStorage.setItem(STORAGE_KEY, JSON.stringify({ code: room.code, hostToken: room.hostToken }))
    setInfo(room)
    return true
  })

  // Load the round's images while its intro is on screen, so no timer ever waits for a download.
  const images = snap?.round?.images?.join('|') ?? ''
  useEffect(() => {
    for (const image of images ? images.split('|') : []) new Image().src = `/media/${image}`
  }, [images])

  const volume = snap?.volume
  useEffect(() => setVolume((volume ?? 100) / 100), [volume])

  // Music: a tune in the menu, a pulse while a question's clock runs.
  const tune = !snap?.music ? null : snap.phase === 'Lobby' ? 'menu' : snap.deadline != null && !snap.paused && !CORE_PHASES.includes(snap.phase) ? 'tension' : null
  useEffect(() => music(tune), [tune])
  useEffect(() => () => music(null), [])

  const phaseNow = snap?.phase
  useEffect(() => {
    if (!phaseNow || phaseNow === 'Lobby' || phaseNow === 'RoundIntro') return
    if (phaseNow === 'Reveal') sounds.reveal()
    else if (phaseNow === 'RoundPick') sounds.pick()
    else if (phaseNow === 'Scoreboard') sounds.board()
    else if (phaseNow === 'FinalResults') sounds.fanfare()
    else sounds.start()
  }, [phaseNow])

  if (!snap || !info) return <div className="splash">Spajanje…</div>

  const send: Send = (method, ...args) => void conn?.invoke(method, ...args).catch(console.error)
  const { phase, players, round, question } = snap
  const timed = snap.deadline != null
  const inStep = !CORE_PHASES.includes(phase)
  const top = Math.max(...players.map(p => p.score))

  return (
    <div className="host">
      {phase === 'Lobby' ? (
        <Lobby snap={snap} info={info} send={send} openSettings={() => setPanel('setup')} />
      ) : (
        <>
          {/* Score bug: where the evening is, what is being asked for, and the clock. */}
          <header className="bug">
            {round && !BETWEEN_GAMES.includes(phase) ? (
              <>
                <span>{round.category}</span>
                <span>
                  {round.title}
                  {phase !== 'RoundIntro' && ` ${round.questionIndex + 1}/${round.questionCount}`}
                </span>
                {round.multiplier > 1 && <span className="hot">bodovi ×{round.multiplier}</span>}
              </>
            ) : (
              <span>Party večer</span>
            )}
            {question?.title && <span>{question.title}</span>}
            {timed && <Clock snap={snap} />}
          </header>

          <main>
            {phase === 'RoundIntro' && round && (
              <div className="intro">
                <Buddy of={round.id} group={round.category} />
                <div>
                  <h1>{round.title}</h1>
                  <p className="meta">
                    Igra {round.gameIndex + 1}/{round.gameCount}
                    {round.multiplier > 1 && ` · bodovi ×${round.multiplier}`}
                    {round.booster && ` · ${round.booster} je birao i igra za bodove ×${round.boost.toLocaleString('hr')}`}
                  </p>
                  {round.intro && <p className="about">{round.intro}</p>}
                </div>
              </div>
            )}
            {question?.prompt && round && phase !== 'RoundPick' && <OnAir snap={snap} of={round.id} group={round.category} />}
            {question && <QuestionView key={`${round?.index}-${round?.questionIndex}`} q={question} snap={snap} conn={conn} act={action => send('HostAction', action)} />}
            {snap.challenge && (
              <p className="dare">
                <b>Izazov za: {snap.challenge.player}</b> {snap.challenge.text}
              </p>
            )}
            {phase === 'Scoreboard' && snap.mini && <MiniStrip snap={snap} />}
            {(phase === 'Scoreboard' || phase === 'FinalResults') && snap.teams && (
              <p className="teamrow">
                {snap.teams.map((t, i) => (
                  <span key={t.team} className={phase === 'FinalResults' && i === 0 ? 'win' : ''}>
                    {phase === 'FinalResults' && i === 0 && <Crown />}
                    <b>{t.name}</b>
                    <u>{t.score}</u>
                    <small>{t.members.join(', ')}</small>
                  </span>
                ))}
              </p>
            )}
            {phase === 'Scoreboard' && <Board players={players} title={`Tablica nakon igre ${round?.title ?? ''}`} />}
            {phase === 'FinalResults' && <Board players={players} title="Konačna tablica" final />}
            {phase === 'FinalResults' && !!snap.awards?.length && (
              <div className="awards">
                {snap.awards.map(a => (
                  <div key={a.title} style={{ '--c': a.color } as CSSProperties}>
                    <b>{a.title}</b>
                    <span>{a.player}</span>
                    <small>{a.text}</small>
                  </div>
                ))}
              </div>
            )}

          </main>

          {/* The players stay on air with their points; the dot fills when the answer is in, and the leader is lit. */}
          {phase !== 'Scoreboard' && phase !== 'FinalResults' && (
            <aside className="lineup" style={{ '--n': players.length } as CSSProperties}>
              <p>
                Igrači{snap.audience > 0 && ` · publika ${snap.audience}`} <span>{snap.showPoints ? 'bodovi' : `soba ${snap.code}`}</span>
              </p>
              {players.map(p => {
                const reveal = phase === 'Reveal'
                const lit = reveal ? (p.gain ?? 0) > 0 : p.answered
                const marked = reveal || p.answered || p.waiting
                return (
                  <div key={p.id} className={`${p.connected ? '' : 'offline'} ${marked ? (lit ? 'in' : 'out') : ''} ${snap.showPoints && p.score > 0 && p.score === top ? 'lead' : ''}`}>
                    <Face avatar={p.avatar} color={p.color} photo={p.photo} />
                    <span>
                      {p.name}
                      {p.jokers.map(j => (
                        <em key={j}>{JOKER_BADGES[j]}</em>
                      ))}
                      {p.streak >= 3 && <em className="hot">niz {p.streak}</em>}
                      {p.fans > 0 && <em className="fans">navija {p.fans}</em>}
                    </span>
                    {snap.showPoints && (
                      <u>
                        {reveal && !!p.gain && <small className={p.gain < 0 ? 'loss' : ''}>{p.gain > 0 ? `+${p.gain}` : p.gain}</small>}
                        {p.score}
                      </u>
                    )}
                    {marked && <b aria-label={reveal ? (lit ? 'osvojio bodove' : 'bez bodova') : lit ? 'odgovor je stigao' : 'čekamo odgovor'} />}
                  </div>
                )
              })}
            </aside>
          )}
        </>
      )}

      {/* The way back in for a phone that dropped out: the same address, the same name. */}
      {phase !== 'Lobby' && (
        <div className="rejoin">
          <Qr url={joinUrl(info, snap.code)} />
          <span>
            Soba <b>{snap.code}</b>
          </span>
        </div>
      )}

      <nav className="controls" aria-label="Kontrole voditelja">
        {phase === 'Lobby' ? (
          <>
            {players.some(p => p.score !== 0) && <button onClick={() => send('ClearScores')}>Bodovi na nulu</button>}
          </>
        ) : (
          <button className="primary" disabled={snap.paused} onClick={() => send('NextStep')}>
            {timed ? 'Završi korak' : phase === 'FinalResults' || (phase === 'Scoreboard' && snap.single) ? 'Natrag u izbornik' : 'Dalje'}
          </button>
        )}
        {timed && <button onClick={() => send('Pause')}>{snap.paused ? 'Nastavi' : 'Pauza'}</button>}
        {(inStep || phase === 'Wager') && <button onClick={() => send('Skip')}>Preskoči pitanje</button>}
        {phase !== 'Lobby' && <button onClick={() => setPanel(panel === 'adjust' ? null : 'adjust')}>Bodovi ±</button>}
        {phase !== 'Lobby' && phase !== 'FinalResults' && (
          <button
            className={armed ? 'danger' : ''}
            onClick={() => {
              if (armed) send('Reset')
              setArmed(!armed)
            }}
          >
            {armed ? 'Sigurno? Klikni opet' : 'Resetiraj igru'}
          </button>
        )}
        {info.devMode && (
          <button disabled={players.length >= MAX_PLAYERS} onClick={() => send('AddBot')}>
            + Bot
          </button>
        )}
      </nav>

      {panel === 'adjust' && phase !== 'Lobby' && (
        <div className="panel adjust" role="dialog" aria-label="Ručna korekcija bodova">
          {players.map(p => (
            <div key={p.id}>
              <span className="dot" style={{ background: p.color }} />
              <span className="name">{p.name}</span>
              <b>{p.score}</b>
              <button onClick={() => send('AdjustScore', p.id, -100)}>−100</button>
              <button onClick={() => send('AdjustScore', p.id, 100)}>+100</button>
            </div>
          ))}
          <button onClick={() => setPanel(null)}>Zatvori</button>
        </div>
      )}
      {panel === 'setup' && snap.lobby && <Setup lobby={snap.lobby} send={send} close={() => setPanel(null)} />}

      <Reactions conn={conn} />
      {snap.paused && <div className="overlay">Pauza</div>}
      {!online && <div className="toast">Veza je prekinuta, spajam se ponovno…</div>}
    </div>
  )
}

/** The reflex mini-game while the table is up: the phones get a button that opens after a few seconds. */
function MiniStrip({ snap }: { snap: Snapshot }) {
  const open = useMiniOpen(snap)
  const mini = snap.mini!
  useEffect(() => {
    if (open && !mini.winner) sounds.go()
  }, [open])
  return (
    <p className={`dare mini ${open && !mini.winner ? 'go' : ''}`}>
      <b>Brzi prsti</b>
      {mini.winner ? `${mini.winner} je bio najbrži: +${mini.bonus}` : open ? 'SAD! Dodirni gumb na mobitelu!' : `Čekaj znak… tko prvi dodirne gumb na mobitelu, dobiva ${mini.bonus}. Tko dirne prerano, ispada.`}
    </p>
  )
}

/** The character over the question card: nervous in the last five seconds, hops at the reveal. */
function OnAir({ snap, of, group }: { snap: Snapshot; of: string; group: string }) {
  const remaining = useRemaining(snap)
  const low = remaining != null && remaining <= 5000 && !snap.paused
  return <Buddy of={of} group={group} mood={snap.phase === 'Reveal' ? 'reveal' : low ? 'low' : undefined} />
}

/** Where phones join. The TV usually runs on localhost, which phones cannot reach, so point them at the laptop's LAN address. */
function joinOrigin(info: HostInfo) {
  const local = ['localhost', '127.0.0.1'].includes(location.hostname)
  return local && info.lanAddress ? `${location.protocol}//${info.lanAddress}${location.port ? `:${location.port}` : ''}` : location.origin
}
const joinUrl = (info: HostInfo, code: string) => `${joinOrigin(info)}/play?room=${code}`

const MODES = [
  ['mix', 'Remix party', 'Nasumične igre. Ti biraš koliko igara i koliko rundi.'],
  ['custom', 'Custom party', 'Sam složi koje će se igre igrati.'],
  ['single', 'Single party', 'Odaberi jednu igru i odmah je igraj.'],
  ['options', 'Postavke', 'Sat, duljina igara, bodovi, supermoći i zvuk.'],
] as const
type View = 'home' | 'mix' | 'custom' | 'single'

/** The main menu: four choices under the title, and behind three of them the games to pick from. */
function Lobby({ snap, info, send, openSettings }: { snap: Snapshot; info: HostInfo; send: Send; openSettings: () => void }) {
  const [view, setView] = useState<View>('home')
  // The games of the party being put together, in order (mix and custom).
  const [picked, setPicked] = useState<string[]>([])
  // The game under the pointer is explained in the strip below the tiles.
  const [hover, setHover] = useState<string | null>(null)
  const [tab, setTab] = useState('')
  // Remix party: questions in every game; 0 leaves each game its own length.
  const [rounds, setRounds] = useState(0)
  const origin = joinOrigin(info)
  const url = joinUrl(info, snap.code)
  const leader = snap.players.find(p => p.leader)
  const menu = snap.menu ?? []
  const partyProblem = snap.lobby?.partyProblem
  const shown = menu.find(g => g.id === hover)
  // One tab per shelf: the two party shelves, then the quiz categories.
  const groups = [...new Set(menu.map(g => g.group))]
  const group = groups.includes(tab) ? tab : (groups[0] ?? '')
  const title = (id: string) => menu.find(g => g.id === id)?.title

  const ready = menu.filter(g => !g.problem).map(g => g.id)
  const mostGames = Math.min(MAX_PARTY, ready.length)
  /** Deals a party of that many games: the ones kept stay, the rest are drawn at random. */
  const deal = (count: number, keep: string[] = []) => {
    const rest = ready.filter(id => !keep.includes(id))
    for (let i = rest.length - 1; i > 0; i--) {
      const j = Math.floor(Math.random() * (i + 1))
      ;[rest[i], rest[j]] = [rest[j], rest[i]]
    }
    setPicked([...keep, ...rest].slice(0, Math.max(1, Math.min(count, mostGames))))
  }
  const shuffle = () => deal(picked.length || PARTY_SIZE)
  const open = (mode: (typeof MODES)[number][0]) => {
    if (mode === 'options') return openSettings()
    if (mode === 'mix') deal(PARTY_SIZE)
    else setPicked([])
    setTab('') // every choice opens on the first shelf
    setView(mode)
  }
  const start = (ids: string[]) => {
    send('Play', ids, view === 'mix' ? rounds : 0)
    setView('home')
    setPicked([])
  }
  const click = (id: string) => {
    if (view === 'single') start([id])
    else setPicked(picked.includes(id) ? picked.filter(x => x !== id) : [...picked, id])
  }
  const tiles = view === 'mix' ? picked.map(id => menu.find(g => g.id === id)).filter(g => g != null) : menu.filter(g => g.group === group)

  return (
    <main className="lobby">
      <section className="menu">
        {view === 'home' ? (
          <>
            <div className="hero">
              <h1>Party večer</h1>
              <Crew snap={snap} />
            </div>
            <div className="modes">
              {MODES.map(([mode, name, about]) => (
                <button key={mode} className="mode" style={tint(`mode-${mode}`)} onClick={() => open(mode)}>
                  <Mark of={`mode-${mode}`} />
                  <b>{name}</b>
                  <span>{about}</span>
                </button>
              ))}
            </div>
          </>
        ) : (
          <>
            <div className="subhead">
              <button onClick={() => setView('home')}>Natrag</button>
              <h1>{MODES.find(m => m[0] === view)![1]}</h1>
              {view === 'mix' && <button onClick={shuffle}>Promiješaj</button>}
              {view !== 'single' && (
                <button className="go" disabled={picked.length === 0 || !!partyProblem} onClick={() => start(picked)}>
                  Pokreni ({picked.length})
                </button>
              )}
            </div>
            {view === 'mix' && (
              <div className="dials">
                <Dial label="Broj igara" value={picked.length} min={1} max={mostGames} set={n => deal(n, picked)} />
                <Dial label="Rundi po igri" value={rounds} min={0} max={MAX_ROUNDS} zero="kako igra kaže" set={setRounds} />
              </div>
            )}
            {view !== 'mix' && (
              <div className="tabs" role="tablist">
                {groups.map(name => {
                  const count = picked.filter(id => menu.find(g => g.id === id)?.group === name).length
                  return (
                    <button key={name} role="tab" aria-selected={name === group} className={name === group ? 'on' : ''} onClick={() => setTab(name)}>
                      {name}
                      {count > 0 && <i>{count}</i>}
                    </button>
                  )
                })}
              </div>
            )}
            <div className="tiles">
              {tiles.map(g => {
                const place = view === 'single' ? -1 : picked.indexOf(g.id)
                return (
                  <button
                    key={g.id}
                    className={`tile ${place >= 0 ? 'on' : ''}`}
                    style={tint(g.id, g.group)}
                    disabled={!!g.problem}
                    onClick={() => click(g.id)}
                    onMouseEnter={() => setHover(g.id)}
                    onMouseLeave={() => setHover(null)}
                    onFocus={() => setHover(g.id)}
                    onBlur={() => setHover(null)}
                  >
                    <Mark of={g.id} group={g.group} />
                    {place >= 0 && <i>{place + 1}</i>}
                    {g.problem ? <small>{g.problem}</small> : g.mode === 'pairs' && <em>u parovima</em>}
                    <b>{g.title}</b>
                  </button>
                )
              })}
            </div>
            <div className="sheet info">
              {shown ? (
                <>
                  <h2>{shown.title}</h2>
                  <p>{shown.intro}</p>
                </>
              ) : view === 'single' ? (
                <>
                  <h2>Jedna igra</h2>
                  <p>Klikni igru i ona odmah kreće{leader ? `. ${leader.name} kao kapetan to može i na mobitelu` : ''}. Bodovi ostaju za sljedeću igru.</p>
                </>
              ) : (
                <>
                  <h2>Party</h2>
                  <p>
                    {partyProblem
                      ? `Timski party još ne može krenuti: ${partyProblem}. Timovi se biraju na mobitelu.`
                      : picked.length
                      ? `Prva je ${title(picked[0])}, a svaku sljedeću bira tko je zadnji. Bodovi kreću od nule i zbrajaju se.`
                      : 'Klikni igre koje želiš, s bilo koje police, pa „Pokreni”.'}
                    {view === 'mix' && picked.length > 0 && ' Klik na igru je izbacuje.'}
                    {view === 'mix' && rounds > 0 && ' Igra koja nema toliko pitanja traje kraće.'}
                  </p>
                </>
              )}
            </div>
          </>
        )}
      </section>
      <aside className="sheet door">
        <Qr url={url} />
        <p>Skeniraj ili otvori</p>
        <p className="url">{origin.replace(/^https?:\/\//, '')}/play</p>
        <p>Kod sobe</p>
        <p className="code">{snap.code}</p>
        {snap.lobby?.hall?.last && (
          <p className="hall">
            Zadnji party: <b>{snap.lobby.hall.last.winner}</b>
            {snap.lobby.hall.wins[0] && ` · najviše pobjeda: ${snap.lobby.hall.wins.map(w => `${w.name} ${w.wins}`).join(', ')}`}
          </p>
        )}
        <p className="plan">
          Igrača: {snap.players.length}/{MAX_PLAYERS}
          {snap.audience > 0 && ` · publika: ${snap.audience}`}
        </p>
      </aside>
    </main>
  )
}

/** A number set with minus and plus. The lowest value can carry a word instead of the number. */
function Dial({ label, value, min, max, zero, set }: { label: string; value: number; min: number; max: number; zero?: string; set: (n: number) => void }) {
  return (
    <span className="dial">
      {label}
      <button aria-label={`${label}: manje`} disabled={value <= min} onClick={() => set(value - 1)}>
        −
      </button>
      <b aria-live="polite">{zero && value === min ? zero : value}</b>
      <button aria-label={`${label}: više`} disabled={value >= max} onClick={() => set(value + 1)}>
        +
      </button>
    </span>
  )
}

/** Who is in the room, with their faces, teams and points. */
function Crew({ snap }: { snap: Snapshot }) {
  return (
    <div className="crew">
      {snap.players.map(p => (
        <span key={p.id} className={p.connected ? '' : 'offline'}>
          <Face avatar={p.avatar} color={p.color} photo={p.photo} />
          {p.name}
          {p.score !== 0 && <b>{p.score}</b>}
          {p.leader && <em>kapetan</em>}
          {p.team != null && <em>Tim {TEAMS[p.team]}</em>}
        </span>
      ))}
      {snap.players.length === 0 && <span className="wait">Čekamo prve igrače…</span>}
    </div>
  )
}

/** Settings for every game: the clock, length, points, superpowers and sound. */
function Setup({ lobby, send, close }: { lobby: LobbyInfo; send: Send; close: () => void }) {
  const { config } = lobby
  const update = (patch: Partial<GameConfig>) => send('Configure', { ...config, ...patch })
  const toggles: [keyof GameConfig, string, string, boolean?][] = [
    ['scores', 'Igra se na bodove', 'Isključeno: nema tablica, igra se samo za zabavu'],
    ['phonePoints', 'Vlastiti bodovi na mobitelu', 'Isključeno: na mobitelu se bodovi vide tek na tablici', !config.scores],
    ['jokers', 'Supermoći i oklade', '50:50, dvostruki bodovi, krađa i oklade na druge igrače; potrošena supermoć kupuje se bodovima'],
    ['finalWager', 'Ulog na zadnjem pitanju', 'Prije zadnjeg pitanja svatko ulaže do pola bodova'],
    ['finale', 'Brzo finale', 'Party završava s deset kratkih pitanja za dvostruke bodove'],
    ['voteNext', 'Glasanje za sljedeću igru', 'Svaki drugi put sljedeću igru ne bira zadnji, nego svi glasaju između tri'],
    ['mini', 'Brzi prsti uz tablicu', 'Dok je tablica na TV-u, tko prvi dodirne gumb na mobitelu dobiva 100 bodova'],
    ['teams', 'Timski party', 'Party se igra u timovima: bodovi tima su prosjek njegovih igrača'],
    ['music', 'Glazba', 'Melodija u izborniku i tiha podloga dok sat teče'],
  ]
  return (
    <div className="panel setup" role="dialog" aria-label="Postavke">
      <header>
        <h2>Postavke</h2>
        <button className="primary" onClick={close}>
          Gotovo
        </button>
      </header>
      <div className="general">
        {(
          [
            ['speed', 'Sat', ['Opušteno', 'Normalno', 'Brzo']],
            ['length', 'Duljina igara', ['Kratko', 'Normalno', 'Dugo']],
          ] as const
        ).map(([key, label, names]) => (
          <span key={key} className="seg">
            {label}
            {names.map((name, i) => (
              <button key={name} className={config[key] === i ? 'on' : ''} aria-pressed={config[key] === i} onClick={() => update({ [key]: i })}>
                {name}
              </button>
            ))}
          </span>
        ))}
        {toggles.map(([key, label, hint, disabled]) => (
          <label key={key} title={hint}>
            <input type="checkbox" checked={config[key] as boolean} disabled={disabled} onChange={e => update({ [key]: e.target.checked })} />
            {label}
          </label>
        ))}
        <label>
          Zvuk
          <input type="range" min={0} max={100} step={10} value={config.volume} onChange={e => update({ volume: Number(e.target.value) })} />
          {config.volume ? `${config.volume} %` : 'isključen'}
        </label>
      </div>
      <label className="dares">
        Izazovi za zadnjeg, svaki u svom retku (prazno: ugrađeni izazovi)
        <textarea
          rows={5}
          maxLength={3000}
          defaultValue={(config.challenges ?? []).join('\n')}
          placeholder="npr. Sljedeću igru igraj stojeći."
          onBlur={e => update({ challenges: e.target.value.split('\n').map(line => line.trim()).filter(Boolean) })}
        />
      </label>
    </div>
  )
}

/** Emoji sent from the phones, flying up across the TV with the sender's name. */
function Reactions({ conn }: { conn: HubConnection | null }) {
  const [items, setItems] = useState<{ id: number; emoji: string; name: string; left: number }[]>([])
  useEffect(() => {
    if (!conn) return
    let next = 0
    const add = (reaction: { emoji: string; name: string }) => {
      const id = next++
      setItems(list => [...list.slice(-24), { id, emoji: reaction.emoji, name: reaction.name, left: 6 + Math.random() * 62 }])
      setTimeout(() => setItems(list => list.filter(item => item.id !== id)), 3200)
      sounds.pop()
    }
    conn.on('reaction', add)
    return () => conn.off('reaction', add)
  }, [conn])
  return (
    <div className="reactions" aria-hidden>
      {items.map(item => (
        <span key={item.id} style={{ left: `${item.left}%` }}>
          {item.emoji}
          <small>{item.name}</small>
        </span>
      ))}
    </div>
  )
}

function Qr({ url }: { url: string }) {
  const [src, setSrc] = useState('')
  useEffect(() => {
    QRCode.toDataURL(url, { margin: 1, width: 720 }).then(setSrc)
  }, [url])
  return src ? <img className="qr" src={src} alt={`QR kod za ${url}`} /> : <div className="qr" />
}

/** The match clock in the score bug. It changes in place; the last five seconds turn it red and tick. */
function Clock({ snap }: { snap: Snapshot }) {
  const seconds = Math.ceil((useRemaining(snap) ?? 0) / 1000)
  const paused = snap.paused
  useEffect(() => {
    if (seconds > 0 && seconds <= 5 && !paused) sounds.tick()
  }, [seconds, paused])
  return (
    <span className={`clock ${seconds <= 5 ? 'low' : ''}`}>
      {Math.floor(seconds / 60)}:{String(seconds % 60).padStart(2, '0')}
    </span>
  )
}

function Board({ players, title, final }: { players: PlayerInfo[]; title: string; final?: boolean }) {
  // Start from the standings before this question, then let the rows slide to where they are now.
  const [settled, setSettled] = useState(false)
  useEffect(() => {
    const id = setTimeout(() => setSettled(true), 900)
    return () => clearTimeout(id)
  }, [])
  const shown = (p: PlayerInfo) => (settled ? p.score : p.score - (p.gain ?? 0))
  const order = [...players].sort((a, b) => shown(b) - shown(a))
  const top = Math.max(1, ...players.map(shown))
  return (
    <div className="board">
      <h1>{title}</h1>
      <ol style={{ '--n': players.length, height: `calc(var(--row) * ${players.length})` } as CSSProperties}>
        {players.map(p => {
          const place = order.indexOf(p)
          return (
            <li key={p.id} className={final && place === 0 ? 'winner' : ''} style={{ transform: `translateY(calc(var(--row) * ${place}))` }}>
              <span className="rank">{place + 1}.</span>
              <span className="lane">
                <span className="bar" style={{ background: p.color, width: `${25 + (75 * Math.max(0, shown(p))) / top}%` }}>
                  {final && place === 0 && settled && <Crown />}
                  <Face avatar={p.avatar} color={p.color} photo={p.photo} />
                  {p.name}
                </span>
              </span>
              <span className={`gain ${(p.gain ?? 0) < 0 ? 'loss' : ''}`}>{p.gain ? (p.gain > 0 ? `+${p.gain}` : p.gain) : ''}</span>
              <span className="score">{shown(p)}</span>
            </li>
          )
        })}
      </ol>
    </div>
  )
}
