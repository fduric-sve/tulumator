/** A text as it should be heard: signs become words, what cannot be read goes. Empty when nothing is left to say. */
export function spoken(text: string, en: boolean): string {
  const times = text
    .replace(/(\d)\s*×\s*(?=\d)/g, en ? '$1 times ' : '$1 puta ')
    .replace(/(\d)\s*÷\s*(?=\d)/g, en ? '$1 divided by ' : '$1 podijeljeno s ')
  // Only in a sum: elsewhere "1914 – 1918" is a span of years, not a subtraction.
  const sum = !text.includes('=') ? times : times
    .replace(/(\d)\s*[x*]\s*(?=\d)/g, en ? '$1 times ' : '$1 puta ')
    .replace(/(\d)\s*[:/]\s*(?=\d)/g, en ? '$1 divided by ' : '$1 podijeljeno s ')
    .replace(/(\d)\s*[−–-]\s*(?=\d)/g, '$1 minus ')
    .replace(/(\d)\s*\+\s*(?=\d)/g, '$1 plus ')
    .replace(/\s*=\s*\?/g, '?')
  const said = sum
    .replace(/★[★☆]*/g, stars => (en ? `${stars.split('★').length - 1} star.` : `${stars.split('★').length - 1} zvjezdica.`))
    .replace(/[█▇■]+/g, en ? 'beep' : 'bip')
    .replace(/_{2,}/g, ', hm, ')
    .replace(/[\p{Extended_Pictographic}\p{Regional_Indicator}\u200d\ufe0f„”“"«»☆]/gu, ' ')
    .replace(/\s+/g, ' ')
    .trim()
  return /[\p{L}\d]/u.test(said) ? said : ''
}
