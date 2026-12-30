// Deals many random parties from the real games: each has a plain quiz, no game twice, and what was kept stays.
// node paket/check-party.mjs
import fs from 'fs'
import assert from 'assert'
import { deal, pool, PRESETS } from '../web/src/party.ts'

const menu = fs.readdirSync('content').filter(f => f.endsWith('.json')).map(f => JSON.parse(fs.readFileSync(`content/${f}`, 'utf8').replace(/^\uFEFF/, '')))
  .filter(g => g.mode !== 'finale')
  .map(g => ({ ...g, mode: g.mode ?? 'quiz', group: ['mini', 'memory', 'path'].includes(g.roundType) ? 'Mini-igre' : g.category ?? '', questions: g.defaultQuestions ?? 5, questionSeconds: g.timeLimitSeconds + 8 }))
const QUIZZES = ['classic-quiz', 'sport-quiz', 'history-quiz', 'science-quiz', 'music-quiz']
for (const id of QUIZZES) assert(menu.some(g => g.id === id), `${id} is not in the menu`)
for (const preset of Object.keys(PRESETS))
  for (let i = 0; i < 4000; i++) {
    const count = 2 + (i % 11), keep = i % 3 ? [] : ['bluff', 'mime']
    const party = deal(menu, count, 1 + (i % 8), preset, keep)
    assert.equal(new Set(party).size, party.length)
    assert.equal(party.length, Math.max(keep.length, Math.min(count, new Set([...keep, ...pool(menu, preset).map(g => g.id)]).size)))
    assert.deepEqual(party.slice(0, keep.length), keep)
    if (preset !== 'social' && count > keep.length) assert(party.some(id => QUIZZES.includes(id)), `${preset}: no quiz in ${party}`)
  }
console.log('Svaki nasumični party ima kviz.')
