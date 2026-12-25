import { useEffect, useRef, useState, useSyncExternalStore } from 'react'
import { store } from './hub'
import { language } from './i18n'
import { duck } from './sound'
import { spoken } from './spoken'
import type { Snapshot } from './types'

/*
 * The commentator: reads the questions out loud and comments on how the evening is going, with the browser's own speech
 * (speechSynthesis), so nothing is downloaded or paid for. Without a voice for the room's language the comments are only
 * written on the screen.
 */

type Lines = Record<'hello' | 'joined' | 'answer' | 'gang' | 'nobody' | 'all' | 'one' | 'streak' | 'close' | 'lead' | 'tied' | 'last' | 'winner' | 'winners', string[]>
// Nobody's gender is known, so a line never needs one, and names always stand in the nominative.
const HR: Lines = {
  hello: ['Dobra večer! Skenirajte kod i uđite.', 'Mikrofon radi. Tko igra?'],
  joined: ['{a} je tu. Dobra večer!', 'Stiže i {a}!', '{a} ulazi u igru. Sad je ozbiljno.', 'Pljesak, molim: {a}!'],
  answer: ['Točan odgovor je: {a}.', 'Točno je: {a}.', 'A odgovor je: {a}.'],
  gang: ['Ekipa kaže: {a}.', 'Presuda ekipe: {a}.'],
  nobody: ['Nitko! Pravimo se da ovo pitanje nije ni bilo.', 'Tišina u publici. Nitko nije znao.', 'Nula bodova za sve. Barem ste složni.', 'Nitko. Ovo ćemo izrezati u montaži.'],
  all: ['Svi! Tko to šapće?', 'Svi do jednoga. Prelagano.', 'Puni pogodak cijele ekipe. Bravo!'],
  one: ['Samo {a}! Ostali, natrag u školu.', '{a} spašava čast ekipe.', 'Jedino {a}. Svaka čast!'],
  streak: ['{a} ne staje: {n} zaredom!', 'Pazite na niz: {a}, već {n}!', '{n} zaredom. {a} je večeras u formi.'],
  close: ['Vodi {a}, ali {b} diše za vrat!', '{a} pa {b}, a razlika je sitna. Ovo će boljeti.'],
  lead: ['Na vrhu je {a}. Ima li itko plan?', '{a} vodi i ne osvrće se.'],
  tied: ['{a} i {b} dijele prvo mjesto. Netko mora popustiti!'],
  last: ['{a} čuva začelje, ali večer je duga.', 'Zasad na dnu: {a}. Glavu gore!'],
  winner: ['To je to! Pobjeda večeri ide na ime: {a}!', '{a} odnosi večer. Čestitke!'],
  winners: ['Jedna večer, dvije krune: {a} i {b} dijele pobjedu!'],
}
const EN: Lines = {
  hello: ['Good evening! Scan the code and come in.', 'The microphone works. Who is playing?'],
  joined: ['{a} is here. Good evening!', 'And here comes {a}!', '{a} joins the game. Now it is serious.', 'A round of applause, please: {a}!'],
  answer: ['The right answer is: {a}.', 'It is: {a}.', 'And the answer is: {a}.'],
  gang: ['The gang says: {a}.', 'The verdict of the gang: {a}.'],
  nobody: ['Nobody! Let us pretend that question never happened.', 'Silence in the audience. Nobody knew.', 'Zero for everybody. At least you agree.', 'Nobody. We will cut this in the edit.'],
  all: ['Everybody! Who is whispering?', 'Every single one. Too easy.', 'A full house. Bravo!'],
  one: ['Only {a}! The rest of you, back to school.', '{a} saves the honour of the gang.', 'Just {a}. Respect!'],
  streak: ['{a} will not stop: {n} in a row!', 'Mind the streak: {a}, already {n}!', '{n} in a row. {a} is on form tonight.'],
  close: ['{a} leads, but {b} is right behind!', '{a}, then {b}, and hardly anything between them. This will hurt.'],
  lead: ['{a} is on top. Does anybody have a plan?', '{a} leads and does not look back.'],
  tied: ['{a} and {b} share first place. Somebody has to give!'],
  last: ['{a} is guarding the rear, but the night is long.', 'At the bottom for now: {a}. Chin up!'],
  winner: ['That is it! The winner of the evening: {a}!', '{a} takes the evening. Congratulations!'],
  winners: ['One evening, two crowns: {a} and {b} share the victory!'],
}

const lately: string[] = []
/** One of the lines for this moment, not one of those heard lately, with the names filled in. */
function line(kind: keyof Lines, a = '', b = '', n = 0) {
  const all = (language() === 'en' ? EN : HR)[kind]
  const fresh = all.filter(text => !lately.includes(text))
  const text = (fresh.length ? fresh : all)[Math.floor(Math.random() * (fresh.length || all.length))]
  lately.push(text)
  if (lately.length > 12) lately.shift()
  return text.replaceAll('{a}', a).replaceAll('{b}', b).replaceAll('{n}', String(n))
}

/** Games whose question makes no sense read out loud: mixed-up letters and pictures made of emoji. */
const SILENT = ['anagram', 'emoji-rebus']
/** Games where the answer is what most of the company said, not a fact. */
const VERDICT = ['who-of-us', 'would-you-rather', 'herd']
/** Games about the company or made up by it: nobody "knew" or "did not know" there, so there is no judging. */
const OPINION = [...VERDICT, 'rank-us', 'never-have-i', 'two-truths', 'whose-answer', 'wavelength', 'bluff', 'impostor', 'describe-badly', 'draw-best', 'photo']

type Cue = { key: string; say: string[]; show?: string; delay?: number }

/** What this moment calls for, or null. `key` names the moment: the same key is never spoken twice. */
function cue(snap: Snapshot, held: boolean): { key: string; make: () => Omit<Cue, 'key'> } | null {
  const { phase, round, question, players } = snap
  const at = `${round?.index}-${round?.questionIndex}`
  if (snap.paused) return { key: `paused-${at}-${phase}`, make: () => ({ say: [] }) }
  if (phase === 'Lobby') return null // see useNarrator: there whoever comes in is greeted
  if (phase === 'RoundIntro' && round) return { key: `intro-${round.index}`, make: () => ({ say: [round.title, round.intro ?? ''] }) }
  if (phase === 'Reveal') {
    if (held) return { key: `held-${at}`, make: () => ({ say: [] }) }
    return {
      key: `reveal-${at}`,
      make: () => {
        const right = question?.options?.filter(option => option.state === 'correct') ?? []
        const answer = right.length === 1 ? right[0].text : question?.answer
        const winners = players.filter(p => (p.gain ?? 0) > 0)
        const hot = winners.filter(p => p.streak >= 3).sort((x, y) => y.streak - x.streak)[0]
        const quip =
          players.length < 2 || OPINION.includes(round?.id ?? '') ? undefined
          : !winners.length ? (answer ? line('nobody') : undefined)
          : hot && Math.random() < 0.6 ? line('streak', hot.name, '', hot.streak)
          : winners.length === 1 && players.length > 2 ? line('one', winners[0].name)
          : winners.length === players.length && answer ? line('all')
          : undefined
        return { say: [answer ? line(VERDICT.includes(round?.id ?? '') ? 'gang' : 'answer', answer) : '', quip ?? '', question?.funFact ?? ''], show: quip, delay: 900 }
      },
    }
  }
  if (phase === 'Scoreboard' || phase === 'FinalResults') {
    if (!snap.showPoints || players.length < 2) return null
    return {
      key: `${phase}-${round?.index}`,
      make: () => {
        const [a, b, ...rest] = [...players].sort((x, y) => y.score - x.score)
        if (a.score <= 0) return { say: [] } // nobody has anything yet
        const last = rest.at(-1)
        const first =
          phase === 'FinalResults' ? (a.score === b.score ? line('winners', a.name, b.name) : line('winner', a.name))
          : a.score === b.score ? line('tied', a.name, b.name)
          : a.score - b.score <= 300 ? line('close', a.name, b.name)
          : line('lead', a.name)
        const tail = phase === 'Scoreboard' && last && last.score < b.score ? line('last', last.name) : ''
        return { say: [first, tail], show: [first, tail].filter(Boolean).join(' '), delay: 1000 }
      },
    }
  }
  if (question?.prompt && !SILENT.includes(round?.id ?? '')) return { key: `ask-${at}-${phase}-${question.prompt}`, make: () => ({ say: [question.prompt!], delay: 350 }) }
  return { key: `step-${at}-${phase}`, make: () => ({ say: [] }) }
}

// ---------- the voice ----------

const speech = typeof speechSynthesis === 'undefined' ? null : speechSynthesis
const VOICE_KEY = 'trivia:voice'
const LANGUAGES = { hr: ['hr', 'bs', 'sr'], en: ['en'] }

let list: SpeechSynthesisVoice[] = []
const read = () => (list = speech?.getVoices() ?? [])
read()
/** The voices this browser has for the room's language, those of the language itself first and those on this computer before online ones. */
export function useVoices(): SpeechSynthesisVoice[] {
  const all = useSyncExternalStore(
    tell => {
      const changed = () => (read(), tell())
      speech?.addEventListener('voiceschanged', changed)
      return () => speech?.removeEventListener('voiceschanged', changed)
    },
    () => list,
  )
  const wanted = LANGUAGES[language()]
  const place = (v: SpeechSynthesisVoice) => wanted.indexOf(v.lang.slice(0, 2).toLowerCase())
  return all.filter(v => place(v) >= 0).sort((a, b) => place(a) - place(b) || Number(b.localService) - Number(a.localService))
}
export const savedVoice = () => store.get(`${VOICE_KEY}:${language()}`)
export const saveVoice = (name: string) => store.set(`${VOICE_KEY}:${language()}`, name)

let turn = 0
let waiting: ReturnType<typeof setTimeout> | undefined
let current: SpeechSynthesisUtterance[] = [] // kept, or the browser may throw them away before they end

export function hush() {
  turn++
  clearTimeout(waiting)
  current = []
  speech?.cancel()
  duck(false)
}

/** Says the parts one after another, instead of whatever was being said. `talking` hears when the voice starts and stops. */
export function speak(parts: string[], voice: SpeechSynthesisVoice | undefined, volume: number, talking: (on: boolean) => void, delay = 0) {
  hush()
  talking(false)
  // Sentence by sentence: Chrome cuts off a long text of an online voice after some fifteen seconds.
  const texts = parts.flatMap(part => spoken(part, language() === 'en').split(/(?<=[.!?…])\s+/)).filter(text => /[\p{L}\d]/u.test(text))
  if (!speech || !voice || !volume || !texts.length) return
  const mine = turn
  // Never right after cancel(): Chrome then drops the new text as well.
  waiting = setTimeout(() => {
    current = texts.map((text, i) => {
      const said = new SpeechSynthesisUtterance(text)
      said.voice = voice
      said.lang = voice.lang
      said.volume = volume
      said.rate = 1.05
      const stop = () => {
        if (mine !== turn || i < texts.length - 1) return
        duck(false)
        talking(false)
      }
      said.onstart = () => {
        if (mine !== turn) return
        duck(true)
        talking(true)
      }
      said.onend = said.onerror = stop
      return said
    })
    for (const said of current) speech.speak(said)
  }, Math.max(80, delay))
}

/** Follows the game and speaks. Returns what is written on the screen and whether the voice is speaking. */
export function useNarrator(snap: Snapshot | null, held: boolean, quiet: boolean) {
  const [show, setShow] = useState<string | null>(null)
  const [talking, setTalking] = useState(false)
  const voices = useVoices()
  const on = !!snap?.narrator
  const voice = voices.find(v => v.name === savedVoice()) ?? voices[0]
  const volume = quiet ? 0 : (snap?.volume ?? 0) / 100
  const say = (next: Omit<Cue, 'key'>) => {
    setShow(next.show ?? null)
    speak(next.say, voice, volume, setTalking, next.delay)
  }

  // Who was in the room when the menu was last drawn: only somebody new is greeted.
  const seen = useRef<string[] | null>(null)
  const names = snap?.players.map(p => p.id).join() ?? ''
  const lobby = snap?.phase === 'Lobby'
  useEffect(() => {
    if (!snap || !lobby || !on) return
    const fresh = snap.players.filter(p => seen.current && !seen.current.includes(p.id))
    if (fresh.length) {
      const text = line('joined', fresh.at(-1)!.name)
      say({ say: [text], show: text, delay: 200 })
    } else setShow(line('hello'))
    seen.current = snap.players.map(p => p.id)
  }, [names, lobby, on, language()])

  const now = snap && on ? cue(snap, held) : null
  const heard = useRef('') // the question so far: a clue that is added to it is read alone
  useEffect(() => {
    if (!now) return
    const next = now.make()
    if (now.key.startsWith('ask-')) {
      const whole = next.say[0]
      if (heard.current && whole.startsWith(heard.current)) next.say = [whole.slice(heard.current.length)]
      heard.current = whole
    } else heard.current = ''
    say(next)
  }, [now?.key])
  useEffect(() => {
    if (on) return
    hush()
    setShow(null)
    setTalking(false)
  }, [on])
  useEffect(() => hush, [])
  return { on, show, talking }
}

/** The sound of the voice, and what was just said. */
export function Says({ show, talking }: { show: string | null; talking: boolean }) {
  return (
    <div className="says">
      <span className={talking ? 'wave talking' : 'wave'} aria-hidden>
        {[...'12345678'].map(i => (
          <i key={i} />
        ))}
      </span>
      {show && (
        <p key={show} aria-live="polite">
          {show}
        </p>
      )}
    </div>
  )
}
