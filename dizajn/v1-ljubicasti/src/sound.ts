// Sounds are synthesized, so there are no audio files to ship. Browsers only allow audio after a tap or click;
// until then these calls are silent.

let audio: AudioContext | null = null
let volume = 1

/** 0 to 1, from the room's settings. */
export const setVolume = (value: number) => {
  volume = value
}

function play(notes: number[], seconds: number, type: OscillatorType = 'triangle', level = 0.15) {
  if (!volume) return
  try {
    audio ??= new AudioContext()
    if (audio.state === 'suspended') void audio.resume()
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
let tune: keyof typeof TUNES | null = null
let loop: ReturnType<typeof setInterval> | undefined

/** Starts a tune, or stops the music with null. */
export function music(next: keyof typeof TUNES | null) {
  if (next === tune) return
  tune = next
  clearInterval(loop)
  if (!next) return
  const { ms, type, level, notes } = TUNES[next]
  let i = 0
  loop = setInterval(() => {
    const note = notes[i++ % notes.length]
    if (note) play([note], (ms / 1000) * 0.9, type, level)
  }, ms)
}

export const sounds = {
  tick: () => play([880], 0.06, 'square'),
  start: () => play([392, 523], 0.09),
  // A short roll on a low drum, then the chord.
  reveal: () => {
    play([98, 98, 98, 98, 98, 98, 98, 98], 0.05, 'square')
    setTimeout(() => play([523, 659, 784, 1047], 0.1), 430)
  },
  pop: () => play([988], 0.05, 'sine'),
  pick: () => play([392, 494, 587], 0.08),
  go: () => play([784, 1175], 0.07, 'square'),
  board: () => play([330, 392, 494, 587], 0.07),
  fanfare: () => {
    play([523, 523, 523, 659, 784, 659, 784, 1047], 0.13)
    setTimeout(() => play([1047, 1319, 1568, 2093], 0.16), 1150)
  },
  good: () => play([659, 880], 0.12),
  bad: () => play([220, 165], 0.2, 'sawtooth'),
}
