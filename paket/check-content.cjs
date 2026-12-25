// Checks the shape of the questions beyond what the server checks at startup: node paket/check-content.cjs
// Errors (exit code 1) are things that are wrong; warnings are things worth a look. It reads content/ and content/en/,
// never content/maknuto/. Facts are not checked here.
const fs = require('fs');
const errors = [], warnings = [];
const SMALL_ON_PURPOSE = ['memory', 'path', 'mini', 'mini-eye', 'mini-motion', 'maze', 'bomb', 'list-teams']; // the server builds these puzzles itself, the file only sets sizes; list-teams plays the questions of list
const YEAR = new Date().getFullYear();

const load = dir => fs.readdirSync(dir).filter(f => f.endsWith('.json')).sort().map(f => {
  try { return { file: f, name: f.slice(0, -5), def: JSON.parse(fs.readFileSync(`${dir}/${f}`, 'utf8')) }; }
  catch (e) { errors.push(`${dir}/${f}: invalid JSON (${e.message})`); return null; }
}).filter(Boolean);

// The server's comparison key: lower case, no diacritics, punctuation or spaces.
const key = text => String(text ?? '').toLowerCase().replace(/đ/g, 'd').normalize('NFD').replace(/[^\p{L}\p{N}]/gu, '');
const letters = text => [...String(text).toUpperCase()].filter(c => /\p{L}/u.test(c)).sort().join('');
const number = text => /^-?\d+([.,]\d+)?$/.test(String(text ?? '').trim()) ? Number(String(text).trim().replace(',', '.')) : null;
// "1769.", "oko 1450.", "438. pr. Kr.", "c. 2560 BC": a year or plain number, otherwise null (units are not compared).
function plain(value) {
  const m = /^(?:oko |c\. |about |AD )?(\d{1,4})\.?( pr\. Kr\.| BC)?$/.exec(String(value).trim());
  if (m) return m[2] ? -Number(m[1]) : Number(m[1]);
  return number(value);
}
const isSlider = q => typeof q.min === 'number' && typeof q.max === 'number';
const isTyped = (def, q) => ['text-guess', 'bluff', 'clues', 'draw', 'describe-badly', 'explain', 'impostor'].includes(def.roundType) && !q.options && typeof q.answer === 'string';

function checkLanguage(dir, games) {
  const ids = new Map(), prompts = new Map(), pairs = new Map();
  for (const { file, name, def } of games) {
    const at = `${dir}/${file}`;
    if (def.id !== name) errors.push(`${at}: game id "${def.id}" is not the file name`);
    // The steps shown on the TV and the phones before the game, and the group size the game is best at.
    if (!Array.isArray(def.howTo) || def.howTo.length < 1 || def.howTo.length > 4) errors.push(`${at}: "howTo" must have 1 to 4 steps`);
    else for (const step of def.howTo) if (typeof step !== 'string' || !step.trim() || step.length > 90) errors.push(`${at}: a "howTo" step is empty or longer than 90 characters`);
    for (const k of ['bestMin', 'bestMax']) if (k in def && !(Number.isInteger(def[k]) && def[k] >= 1)) errors.push(`${at}: "${k}" must be a whole number of players`);
    if (def.bestMin > def.bestMax) errors.push(`${at}: "bestMin" is larger than "bestMax"`);
    const questions = def.questions || [];
    if (questions.length < 25 && !SMALL_ON_PURPOSE.includes(name)) warnings.push(`${at}: only ${questions.length} questions`);

    // Difficulty: 1 easy, 2 medium, 3 hard. A game either tags all its questions or none.
    const tagged = questions.filter(q => 'level' in q).length;
    if (tagged && tagged < questions.length) warnings.push(`${at}: ${questions.length - tagged} of ${questions.length} questions have no "level"`);
    const positions = [];
    // A slider range shared by many questions gives nothing away, wherever the answer falls in it.
    const shared = new Map();
    for (const q of questions) if (isSlider(q)) shared.set(q.min + '-' + q.max, (shared.get(q.min + '-' + q.max) || 0) + 1);
    for (const q of questions) {
      const where = `${at} ${q.id}`;
      if (ids.has(q.id) && ids.get(q.id) !== file) errors.push(`${where}: id is also used in ${ids.get(q.id)}`);
      ids.set(q.id, file);
      if (def.roundType === 'mini') {
        if (!['tap', 'catch', 'timing', 'reaction', 'arrows', 'numbers', 'odd', 'colors', 'aim', 'shake', 'still', 'tilt', 'lights', 'collect'].includes(q.kind)) errors.push(`${where}: unknown "kind" ${q.kind}`);
        if (!(typeof q.seconds === 'number' && q.seconds >= 5 && q.seconds <= 30)) errors.push(`${where}: "seconds" must be 5 to 30`);
        if ('target' in q && !(typeof q.target === 'number' && q.target > 0)) errors.push(`${where}: "target" must be a positive number`);
      }
      if ('level' in q && ![1, 2, 3].includes(q.level)) errors.push(`${where}: "level" must be 1, 2 or 3`);

      if (Array.isArray(q.options)) {
        if (new Set(q.options.map(o => String(o).trim().toLowerCase())).size !== q.options.length) errors.push(`${where}: the same option twice`);
        if (typeof q.answer === 'string' && q.options.length > 2) positions.push(q.options.indexOf(q.answer));
      }
      if (def.roundType === 'order' && Array.isArray(q.values)) {
        const values = q.values.map(plain);
        if (values.every(v => v !== null)) {
          const up = values.every((v, i) => i === 0 || values[i - 1] <= v), down = values.every((v, i) => i === 0 || values[i - 1] >= v);
          if (!up && !down) errors.push(`${where}: "values" are not in order (${q.values.join(', ')})`);
        }
      }
      if (isSlider(q) && number(q.answer) !== null) {
        const answer = number(q.answer), share = (answer - q.min) / (q.max - q.min);
        if (answer <= q.min || answer >= q.max) errors.push(`${where}: the answer ${q.answer} is at the end of the slider (${q.min} to ${q.max})`);
        else if (Math.abs(share - 0.5) <= 0.03 && shared.get(q.min + '-' + q.max) < 5) warnings.push(`${where}: the answer ${q.answer} is in the middle of the slider (${q.min} to ${q.max})`);
        if (q.max >= 2000 && q.max < YEAR) warnings.push(`${where}: the slider ends in ${q.max}, before this year`);
      }
      if (name === 'anagram' && letters(q.prompt) !== letters(q.answer)) errors.push(`${where}: "${q.prompt}" does not have the letters of "${q.answer}"`);
      if (isTyped(def, q) && q.answer.length > 25 && !(q.accepted || []).length) warnings.push(`${where}: "${q.answer}" is long to type and has nothing in "accepted"`);

      if (def.roundType === 'higher-lower') {
        const pair = [key(q.a), key(q.b)].sort().join('|') + '|' + (q.unit || key(q.prompt));
        if (pairs.has(pair)) warnings.push(`${where}: the same pair as ${pairs.get(pair)}`);
        else pairs.set(pair, `${file} ${q.id}`);
      } else if (q.prompt && !['path', 'impostor', 'majority', 'telepathy'].includes(def.roundType) && !q.image) {
        const p = key(q.prompt);
        if (p.length > 12 && prompts.has(p) && prompts.get(p).file !== file) warnings.push(`${where}: the same question as ${prompts.get(p).file} ${prompts.get(p).id}`);
        else if (p.length > 12) prompts.set(p, { file, id: q.id });
      }
    }
    if (positions.length >= 20) {
      const size = Math.max(...questions.map(q => (q.options || []).length));
      for (let i = 0; i < size; i++) {
        const share = positions.filter(p => p === i).length / positions.length;
        if (share < 0.15 || share > 0.35) warnings.push(`${at}: the right answer is option ${i + 1} in ${Math.round(share * 100)} % of the questions`);
      }
    }
  }
}

const hr = load('content'), en = fs.existsSync('content/en') ? load('content/en') : [];
checkLanguage('content', hr);
checkLanguage('content/en', en);

// The translation must agree with the original where a number or a position decides who is right.
for (const { file, def } of en) {
  const original = hr.find(g => g.file === file);
  if (!original) { errors.push(`content/en/${file}: no Croatian original`); continue; }
  for (const k of ['bestMin', 'bestMax']) if (original.def[k] !== def[k]) errors.push(`content/en/${file}: "${k}" is ${def[k]}, the original says ${original.def[k]}`);
  if ((original.def.howTo || []).length !== (def.howTo || []).length) errors.push(`content/en/${file}: "howTo" has ${(def.howTo || []).length} steps, the original has ${(original.def.howTo || []).length}`);
  const byId = new Map(original.def.questions.map(q => [q.id, q]));
  for (const q of def.questions) {
    const o = byId.get(q.id), where = `content/en/${file} ${q.id}`;
    if (!o) { errors.push(`${where}: not in the original`); continue; }
    if (number(o.answer) !== null && number(o.answer) !== number(q.answer)) errors.push(`${where}: answer ${q.answer}, the original says ${o.answer}`);
    for (const k of ['min', 'max', 'aValue', 'bValue', 'lat', 'lng', 'level', 'kind', 'seconds', 'target']) if (o[k] !== q[k]) errors.push(`${where}: "${k}" is ${q[k]}, the original says ${o[k]}`);
    if (Array.isArray(o.options) !== Array.isArray(q.options) || (o.options && o.options.length !== q.options.length)) errors.push(`${where}: a different number of options`);
    else if (o.options && typeof o.answer === 'string' && o.options.indexOf(o.answer) !== q.options.indexOf(q.answer)) errors.push(`${where}: the right answer is at another position than in the original`);
  }
}

for (const w of warnings) console.log('warn  ' + w);
for (const e of errors) console.log('ERROR ' + e);
const count = games => games.reduce((n, g) => n + (g.def.questions || []).length, 0);
console.log(`${hr.length} games and ${count(hr)} questions in content, ${en.length} and ${count(en)} in content/en: ${errors.length} errors, ${warnings.length} warnings`);
process.exit(errors.length ? 1 : 0);
