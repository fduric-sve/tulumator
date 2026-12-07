import { bodovi, language, translate } from './i18n'

// The final table as a picture to keep: 1080 x 1350, drawn with the app's own fonts and colours.

type Result = {
  players: { name: string; color: string; score: number }[]
  awards?: { title: string; player: string; color: string }[] | null
  teams?: { name: string; score: number; members: string[] }[] | null
}

const INK = '#17130f'
const CARD = '#fff3d6'
const SOFT = '#f8e2ae'
const ACCENT = '#f7b500'
const W = 1080
const H = 1350
// A canvas is not part of the page, so what is written on it is translated here.
const say = (text: string) => (language() === 'en' ? translate(text) : text)

function draw({ players, awards, teams }: Result): HTMLCanvasElement {
  const canvas = document.createElement('canvas')
  canvas.width = W
  canvas.height = H
  const c = canvas.getContext('2d')!
  const text = (value: string, x: number, y: number, font: string, color = INK, align: CanvasTextAlign = 'left', width?: number) => {
    c.font = font
    c.fillStyle = color
    c.textAlign = align
    c.fillText(value, x, y, width)
  }
  const box = (x: number, y: number, w: number, h: number, r: number, color: string) => {
    c.fillStyle = color
    c.beginPath()
    c.roundRect(x, y, w, h, r)
    c.fill()
  }

  c.fillStyle = '#0f8b8d'
  c.fillRect(0, 0, W, H)
  c.textBaseline = 'middle'
  text(say('Tulumator'), W / 2 + 8, 128, "130px 'Bagel Fat One', Rubik, sans-serif", INK, 'center')
  text(say('Tulumator'), W / 2, 120, "130px 'Bagel Fat One', Rubik, sans-serif", CARD, 'center')
  text(new Date().toLocaleDateString(language() === 'en' ? 'en-GB' : 'hr-HR'), W / 2, 222, '500 34px Rubik, sans-serif', CARD, 'center')

  // Underneath the table: the teams in one line each, then the titles of the evening.
  const lines = [
    ...(teams ?? []).map(t => `${say(t.name)}: ${t.score} (${t.members.join(', ')})`),
    ...(awards ?? []).slice(0, 5).map(a => `${say(a.title)}: ${a.player}`),
  ]
  const top = 270
  const bottom = H - 50 - lines.length * 50
  const order = [...players].sort((a, b) => b.score - a.score)
  const row = Math.min(104, Math.floor((bottom - top - 40) / Math.max(1, order.length)))
  box(48, top + 8, W - 80, order.length * row + 40, 36, INK) // the hard shadow
  box(40, top, W - 80, order.length * row + 40, 36, CARD)
  order.forEach((p, i) => {
    const y = top + 20 + i * row
    const middle = y + row / 2
    const first = p.score === order[0].score
    const font = `900 ${Math.round(row * 0.42)}px Rubik, sans-serif`
    box(60, y + 5, W - 120, row - 10, 26, first ? ACCENT : SOFT)
    text(`${1 + order.filter(o => o.score > p.score).length}.`, 84, middle, font)
    c.fillStyle = p.color
    c.strokeStyle = INK
    c.lineWidth = 5
    c.beginPath()
    c.arc(190, middle, row * 0.27, 0, Math.PI * 2)
    c.fill()
    c.stroke()
    if (first) {
      // The crown, sitting on the winner's colour.
      const s = row * 0.011
      c.save()
      c.translate(190 - 32 * s, middle - row * 0.27 - 34 * s)
      c.scale(s, s)
      c.fillStyle = ACCENT
      c.lineWidth = 4
      c.lineJoin = 'round'
      const crown = new Path2D('M4 40L2 10l16 14L32 2l14 22 16-14-2 30z')
      c.fill(crown)
      c.stroke(crown)
      c.restore()
    }
    text(p.name, 250, middle, font, INK, 'left', 500)
    text(String(p.score), W - 90, middle, font, INK, 'right')
  })
  lines.forEach((line, i) => text(line, W / 2, bottom + 40 + i * 50, '700 32px Rubik, sans-serif', CARD, 'center', W - 100))
  return canvas
}

/**
 * A photo from the phone, upright (EXIF) and shrunk onto a canvas: `max` on its longer side, or cropped to a square
 * of exactly `max` (the avatar).
 */
export async function photoCanvas(file: Blob, max: number, square = false): Promise<HTMLCanvasElement> {
  const image = await createImageBitmap(file, { imageOrientation: 'from-image' }) // a portrait photo stays upright
  const side = Math.min(image.width, image.height)
  const [w, h] = square ? [side, side] : [image.width, image.height]
  const scale = square ? max / side : Math.min(1, max / Math.max(w, h))
  const canvas = document.createElement('canvas')
  canvas.width = Math.round(w * scale)
  canvas.height = Math.round(h * scale)
  canvas.getContext('2d')!.drawImage(image, (image.width - w) / 2, (image.height - h) / 2, w, h, 0, 0, canvas.width, canvas.height)
  image.close()
  return canvas
}

/** The canvas as a JPEG of at most `bytes`: the quality steps down until it fits. */
export async function jpegUnder(canvas: HTMLCanvasElement, bytes: number): Promise<Blob | null> {
  let blob: Blob | null = null
  for (const quality of [0.85, 0.75, 0.65, 0.55, 0.45, 0.35, 0.25]) {
    blob = await new Promise<Blob | null>(done => canvas.toBlob(done, 'image/jpeg', quality))
    if (blob && blob.size <= bytes) return blob
  }
  return blob && blob.size <= bytes ? blob : null
}

/**
 * Makes the picture of the final table. A phone hands it to the share sheet where the browser can share a file
 * (that takes HTTPS); everywhere else, and always on the TV, it is saved as a PNG.
 */
export async function keepResult(result: Result, share: boolean) {
  await Promise.all([document.fonts.load('900 40px Rubik'), document.fonts.load("130px 'Bagel Fat One'")]).catch(() => {})
  const blob = await new Promise<Blob | null>(done => draw(result).toBlob(done, 'image/png'))
  if (!blob) return
  const file = new File([blob], 'tulumator.png', { type: 'image/png' })
  if (share && navigator.canShare?.({ files: [file] })) {
    const best = [...result.players].sort((a, b) => b.score - a.score)[0]
    // Closing the share sheet without sharing is not an error.
    await navigator.share({ files: [file], title: say('Tulumator'), text: best ? `${best.name}: ${say(bodovi(best.score))}` : undefined }).catch(() => {})
    return
  }
  const link = document.createElement('a')
  link.href = URL.createObjectURL(blob)
  link.download = file.name
  link.click()
  setTimeout(() => URL.revokeObjectURL(link.href), 1000)
}
