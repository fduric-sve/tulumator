import { useSyncExternalStore } from 'react'

// Sounds are synthesized, so there are no audio files to ship. Browsers only allow audio after a tap, click or key;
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

// The owner's own sounds: optional files in content/media/sound. Each one that is there replaces the synthesized
// sound of its moment; the two loops are the music. They follow the same rule as everything else: silent until a gesture.
const OWN = ['menu', 'clock', 'reveal', 'board', 'final'] as const
const own: Partial<Record<(typeof OWN)[number], HTMLAudioElement>> = {}
let probed = false
/** Looks once for the optional sound files (the TV calls this; phones play none of them). */
export function ownSounds() {
  if (probed) return
  probed = true
  for (const name of OWN) {
    // Loading it is the test: a file that is missing (the server then answers with the page itself) never gets this far.
    const file = new Audio()
    file.preload = 'auto'
    file.addEventListener(
      'canplaythrough',
      () => {
        own[name] = file
        sync()
      },
      { once: true },
    )
    file.src = `/media/sound/${name}.mp3`
  }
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

// Background music, synthesized like everything else: a note sequence that repeats. 0 is a rest.
const TUNES = {
  // C, A minor, F, G: a light arpeggio for the menu.
  menu: { ms: 230, type: 'triangle' as OscillatorType, level: 0.035, notes: [262, 330, 392, 523, 392, 330, 262, 330, 220, 262, 330, 440, 330, 262, 220, 262, 175, 220, 262, 349, 262, 220, 175, 220, 196, 247, 294, 392, 294, 247, 196, 247] },
  // A low pulse while the clock runs.
  tension: { ms: 260, type: 'sine' as OscillatorType, level: 0.09, notes: [110, 0, 110, 131, 110, 0, 110, 98] },
}
const LOOPS = { menu: 'menu', tension: 'clock' } as const
let tune: keyof typeof TUNES | null = null
let loop: ReturnType<typeof setInterval> | undefined
let looping: HTMLAudioElement | null = null

/** Keeps the right music file playing (or none): called when the tune, the volume, the lock or the files change. */
function sync() {
  const wanted = tune && volume && !locked() ? (own[LOOPS[tune]] ?? null) : null
  if (looping && looping !== wanted) looping.pause()
  if (wanted) {
    if (looping !== wanted) wanted.currentTime = 0
    wanted.loop = true
    wanted.volume = volume
    if (wanted.paused) void wanted.play().catch(() => {})
  }
  looping = wanted
}

/** Starts a tune, or stops the music with null. */
export function music(next: keyof typeof TUNES | null) {
  if (next === tune) return
  tune = next
  clearInterval(loop)
  sync()
  if (!next) return
  const { ms, type, level, notes } = TUNES[next]
  let i = 0
  loop = setInterval(() => {
    const note = notes[i++ % notes.length]
    if (note && !own[LOOPS[next]]) play([note], (ms / 1000) * 0.9, type, level) // the owner's music plays instead
  }, ms)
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
  pop: () => play([988], 0.05, 'sine'),
  pick: () => play([392, 494, 587], 0.08),
  go: () => play([784, 1175], 0.07, 'square'),
  board: () => file('board') || play([330, 392, 494, 587], 0.07),
  fanfare: () => {
    if (file('final')) return
    play([523, 523, 523, 659, 784, 659, 784, 1047], 0.13)
    setTimeout(() => play([1047, 1319, 1568, 2093], 0.16), 1150)
  },
  good: () => play([659, 880], 0.12),
  bad: () => play([220, 165], 0.2, 'sawtooth'),
}
