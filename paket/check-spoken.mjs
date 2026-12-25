// What the commentator reads out loud: node paket/check-spoken.mjs
// Signs must become words, and no question may leave a sign behind that a voice would spell out.
import assert from 'node:assert/strict'
import fs from 'node:fs'
import { spoken } from '../web/src/spoken.ts'

assert.equal(spoken('7 × 8 − 6 = ?', false), '7 puta 8 minus 6?')
assert.equal(spoken('12 : 4 + 1 = ?', true), '12 divided by 4 plus 1?')
assert.equal(spoken('Rat 1914 – 1918', false), 'Rat 1914 – 1918') // years, not a sum
assert.equal(spoken('★☆☆☆☆ „Dosadno.”', false), '1 zvjezdica. Dosadno.')
assert.equal(spoken('Grad ███ je glavni', false), 'Grad bip je glavni')
assert.equal(spoken('🎬🍿', false), '')

let read = 0
for (const [dir, en] of [['content', false], ['content/en', true]])
  for (const file of fs.readdirSync(dir).filter(f => f.endsWith('.json')))
    for (const q of JSON.parse(fs.readFileSync(`${dir}/${file}`, 'utf8')).questions ?? []) {
      if (typeof q.prompt !== 'string') continue
      const said = spoken(q.prompt, en)
      assert.doesNotMatch(said, /[█▇■★☆_×÷=<>{}[\]|\\^~#*]|undefined/, `${dir}/${file} ${q.id}: ${said}`)
      read++
    }
console.log(`${read} pitanja: komentator ih može pročitati.`)
