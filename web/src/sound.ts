import { useSyncExternalStore } from 'react'

// The effects are synthesized; only the music comes from files. Browsers only allow audio after a tap, click or key;
// until then these calls are silent, and nothing is scheduled (it would all play at once when the audio starts).

let audio: AudioContext | null = null
let volume = 1
const watchers = new Set<() => void>()
const locked = () => audio?.state !== 'running'

// Touch only counts as a gesture when the finger lifts, hence pointerup. The listeners stay: a phone suspends the
// audio again when the page goes to the background.
function unlock() {
  if (!locked()) return
  try {
    if (!audio) {
      audio = new AudioContext()
      audio.onstatechange = () => {
        watchers.forEach(tell => tell())
        sync()
      }
    }
    void audio.resume()
  } catch {
    // No audio on this device; the game works without it.
  }
}
addEventListener('pointerup', unlock)
addEventListener('keydown', unlock)

/** Whether the browser is still holding the sound back, waiting for a click. */
export const useAudioLocked = () =>
  useSyncExternalStore(tell => {
    watchers.add(tell)
    return () => watchers.delete(tell)
  }, locked)

/** 0 to 1, from the room's settings. */
export const setVolume = (value: number) => {
  volume = value
  sync()
}

// Files in content/media/sound (see IZVORI.txt there). `reveal` and `board` are optional and replace the synthesized sound
// of their moment; the rest is the music, each at a level that leaves room for the effects and the people. Everything
// follows the same rule: silent until a gesture.
const OWN = ['reveal', 'board'] as const
const own: Partial<Record<(typeof OWN)[number], HTMLAudioElement>> = {}
const LEVEL = { menu: 0.45, clock: 0.4, final: 0.5, midnight: 0.4 }
type Tune = keyof typeof LEVEL
const tracks: Partial<Record<Tune, AudioBuffer>> = {}
let probed = false
/** Looks once for the sound files (the TV calls this; phones play none of them). */
export function ownSounds() {
  if (probed) return
  probed = true
  for (const name of OWN) {
    // Loading it is the test: a file that is missing (the server then answers with the page itself) never gets this far.
    const file = new Audio()
    file.preload = 'auto'
    file.addEventListener('canplaythrough', () => (own[name] = file), { once: true })
    file.src = `/media/sound/${name}.mp3`
  }
  for (const name of Object.keys(LEVEL) as Tune[])
    // Decoded whole, because an audio element leaves a gap every time it loops. The same test: a page does not decode.
    void fetch(`/media/sound/${name}.mp3`)
      .then(answer => answer.arrayBuffer())
      .then(bytes => new OfflineAudioContext(2, 1, 44100).decodeAudioData(bytes))
      .then(track => {
        tracks[name] = track
        sync()
      })
      .catch(() => {})
}

/** Plays the owner's file for this moment, or says there is none. */
function file(name: (typeof OWN)[number]): boolean {
  const sound = own[name]
  if (!sound) return false
  if (volume && !locked()) {
    sound.currentTime = 0
    sound.volume = volume
    void sound.play().catch(() => {})
  }
  return true
}

function play(notes: number[], seconds: number, type: OscillatorType = 'triangle', level = 0.15) {
  if (!volume || !audio || locked()) return
  try {
    notes.forEach((frequency, i) => {
      const start = audio!.currentTime + i * seconds
      const oscillator = audio!.createOscillator()
      const gain = audio!.createGain()
      oscillator.type = type
      oscillator.frequency.value = frequency
      gain.gain.setValueAtTime(level * volume, start)
      gain.gain.exponentialRampToValueAtTime(0.001, start + seconds * 1.6)
      oscillator.connect(gain).connect(audio!.destination)
      oscillator.start(start)
      oscillator.stop(start + seconds * 1.6)
    })
  } catch {
    // No audio on this device; the game works without it.
  }
}

// What plays where a music file is missing: a note sequence that repeats. 0 is a rest.
const NOTES: Partial<Record<Tune, { ms: number; type: OscillatorType; level: number; notes: number[] }>> = {
  // C, A minor, F, G: a light arpeggio for the menu.
  menu: { ms: 230, type: 'triangle', level: 0.035, notes: [262, 330, 392, 523, 392, 330, 262, 330, 220, 262, 330, 440, 330, 262, 220, 262, 175, 220, 262, 349, 262, 220, 175, 220, 196, 247, 294, 392, 294, 247, 196, 247] },
  // A low pulse while the clock runs.
  clock: { ms: 260, type: 'sine', level: 0.09, notes: [110, 0, 110, 131, 110, 0, 110, 98] },
}
let tune: Tune | null = null
let loop: ReturnType<typeof setInterval> | undefined
let low = 1 // the music steps back while the commentator speaks
let playing: { name: Tune; source: AudioBufferSourceNode; gain: GainNode } | null = null

/** Keeps the right music file playing (or none): called when the tune, the volume, the lock or the files change. */
function sync() {
  if (!audio) return
  const wanted = tune && volume && !locked() && tracks[tune] ? tune : null
  if (playing && playing.name !== wanted) {
    playing.gain.gain.setTargetAtTime(0, audio.currentTime, 0.12)
    playing.source.stop(audio.currentTime + 0.6)
    playing = null
  }
  if (!wanted) return
  const level = LEVEL[wanted] * volume * low
  if (playing) return void playing.gain.gain.setTargetAtTime(level, audio.currentTime, 0.1)
  const source = audio.createBufferSource()
  const gain = audio.createGain()
  source.buffer = tracks[wanted]!
  source.loop = true
  gain.gain.setValueAtTime(level, audio.currentTime)
  source.connect(gain).connect(audio.destination)
  source.start()
  playing = { name: wanted, source, gain }
}

/** Turns the music down while somebody speaks, and up again. */
export function duck(on: boolean) {
  low = on ? 0.3 : 1
  sync()
}

/** Starts a tune, or stops the music with null. */
export function music(next: Tune | null) {
  if (next === tune) return
  tune = next
  clearInterval(loop)
  sync()
  const melody = next && NOTES[next]
  if (!melody) return
  const { ms, type, level, notes } = melody
  let i = 0
  loop = setInterval(() => {
    const note = notes[i++ % notes.length]
    if (note && !tracks[next]) play([note], (ms / 1000) * 0.9, type, level) // the file plays instead
  }, ms)
}

/** A firework far away: a burst of noise that dies down. */
function boom() {
  if (!volume || !audio || locked()) return
  const length = Math.floor(audio.sampleRate * 0.9)
  const noise = audio.createBuffer(1, length, audio.sampleRate)
  const data = noise.getChannelData(0)
  for (let i = 0; i < length; i++) data[i] = (Math.random() * 2 - 1) * (1 - i / length) ** 4
  const source = audio.createBufferSource()
  const filter = audio.createBiquadFilter()
  const gain = audio.createGain()
  source.buffer = noise
  filter.type = 'lowpass'
  filter.frequency.value = 300 + Math.random() * 500
  gain.gain.value = 0.35 * volume
  source.connect(filter).connect(gain).connect(audio.destination)
  source.start()
}

export const sounds = {
  tick: () => play([880], 0.06, 'square'),
  start: () => play([392, 523], 0.09),
  // A short roll on a low drum, then the chord.
  reveal: () => {
    if (file('reveal')) return
    play([98, 98, 98, 98, 98, 98, 98, 98], 0.05, 'square')
    setTimeout(() => play([523, 659, 784, 1047], 0.1), 430)
  },
  // A wrong answer drops out; the last seconds before midnight.
  drop: () => play([196, 131], 0.07, 'square', 0.1),
  beat: () => play([523], 0.18, 'square'),
  boom,
  pop: () => play([988], 0.05, 'sine'),
  pick: () => play([392, 494, 587], 0.08),
  go: () => play([784, 1175], 0.07, 'square'),
  board: () => file('board') || play([330, 392, 494, 587], 0.07),
  fanfare: () => {
    play([523, 523, 523, 659, 784, 659, 784, 1047], 0.13)
    setTimeout(() => play([1047, 1319, 1568, 2093], 0.16), 1150)
  },
  good: () => play([659, 880], 0.12),
  bad: () => play([220, 165], 0.2, 'sawtooth'),
}
