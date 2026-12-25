// Checks the English content against the Croatian original: node paket/check-en.cjs [file.json ...]
// Without arguments it checks every file in content/en. A translation keeps the shape of the original: the same keys,
// the same question ids (a question may be left out, never added), numbers and images untouched.
const fs = require('fs');
const files = process.argv.slice(2).length ? process.argv.slice(2) : fs.readdirSync('content/en').filter(f => f.endsWith('.json'));
const NEVER_TRANSLATED = ['id', 'roundType', 'image', 'images', 'timeLimitSeconds', 'defaultQuestions', 'placeholder', 'mode', 'questionsFrom', 'bestMin', 'bestMax'];
let bad = 0;
const croatian = /[čćšžđČĆŠŽĐ]/;

for (const file of files) {
  const problems = [];
  let hr, en;
  try { hr = JSON.parse(fs.readFileSync('content/' + file, 'utf8')); } catch { problems.push('no Croatian original'); }
  try { en = JSON.parse(fs.readFileSync('content/en/' + file, 'utf8')); } catch (e) { problems.push('invalid JSON: ' + e.message); }
  if (hr && en) {
    for (const key of Object.keys(hr)) if (!(key in en)) problems.push(`missing top-level "${key}"`);
    for (const key of NEVER_TRANSLATED) if (JSON.stringify(hr[key]) !== JSON.stringify(en[key])) problems.push(`"${key}" must stay as in the original`);
    const original = new Map(hr.questions.map(q => [q.id, q]));
    const seen = new Set();
    for (const q of en.questions || []) {
      const o = original.get(q.id);
      if (!o) { problems.push(`${q.id}: not in the original`); continue; }
      if (seen.has(q.id)) problems.push(`${q.id}: twice`);
      seen.add(q.id);
      for (const key of Object.keys(o)) {
        if (!(key in q)) { problems.push(`${q.id}: missing "${key}"`); continue; }
        const a = o[key], b = q[key];
        if (typeof a === 'number' && a !== b) problems.push(`${q.id}: number "${key}" changed`);
        if ((a === null) !== (b === null)) problems.push(`${q.id}: "${key}" is null on one side only`);
        if (Array.isArray(a) && key !== 'accepted' && (!Array.isArray(b) || a.length !== b.length)) problems.push(`${q.id}: "${key}" has a different length`);
        if (key === 'image' && a !== b) problems.push(`${q.id}: image changed`);
      }
      for (const key of Object.keys(q)) if (!(key in o)) problems.push(`${q.id}: extra "${key}"`);
      if (Array.isArray(q.options) && typeof q.answer === 'string' && !q.options.includes(q.answer)) problems.push(`${q.id}: answer is not one of the options`);
    }
    const left = hr.questions.length - seen.size;
    const text = JSON.stringify(en);
    const stray = (text.match(/"[^"]*[čćšžđČĆŠŽĐ][^"]*"/g) || []).length;
    console.log(`${problems.length ? 'FAIL' : 'ok  '} ${file}: ${seen.size}/${hr.questions.length} questions${left ? ` (${left} left out)` : ''}${croatian.test(text) ? `, ${stray} strings still have Croatian letters (fine for names)` : ''}`);
  } else console.log(`FAIL ${file}`);
  for (const p of problems.slice(0, 15)) console.log('     ' + p);
  if (problems.length > 15) console.log(`     ... and ${problems.length - 15} more`);
  bad += problems.length ? 1 : 0;
}
process.exit(bad ? 1 : 0);
