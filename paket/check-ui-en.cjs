// Looks for Croatian that an English room would show untranslated.
// 1. Texts the server sends: play every English game with bots and write them down
//      DUMP_TEXTS=<file> dotnet test server.Tests --filter DumpTexts
// 2. Texts written in the pages themselves: read from web/src/*.tsx.
// Each is run through the page's own translate(); what comes back unchanged and still looks Croatian is listed.
//   node paket/check-ui-en.cjs <file>
const fs = require('fs');
const path = require('path');
const { execSync } = require('child_process');
const os = require('os');

const root = path.join(__dirname, '..');
const out = fs.mkdtempSync(path.join(os.tmpdir(), 'i18n-'));
execSync(`npx tsc src/i18n.ts --outDir "${out}" --module commonjs --target es2022 --skipLibCheck --ignoreConfig`, { cwd: path.join(root, 'web'), stdio: 'inherit' });
const { translate } = require(path.join(out, 'i18n.js'));

// Words that give Croatian away where there are no č, ć, š, ž or đ. Names in the questions are not on it.
const WORDS = /(^|[^a-z])(je|su|se|za|na|od|do|ili|nije|još|sve|svi|tko|što|koji|koja|koje|igra|igre|igru|igrač|igrača|bodova|bodovi|odgovor|pitanje|tvoj|tvoja|ovaj|ovo|samo|nema|ima|bez|dalje|čekamo|vrijeme|krivo|točno|glasova|tim|riječ|napiši|upiši|odaberi|dodirni|pogodi|pogledaj)([^a-z]|$)/i;
const looksCroatian = s => /[čćšžđ]/i.test(s) || WORDS.test(s);

const texts = new Map(); // text → where it came from
const dump = process.argv[2];
if (dump) for (const line of fs.readFileSync(dump, 'utf8').split('\n').filter(Boolean)) texts.set(JSON.parse(line), 'server');
for (const file of fs.readdirSync(path.join(root, 'web/src')).filter(f => f.endsWith('.tsx'))) {
  const source = fs.readFileSync(path.join(root, 'web/src', file), 'utf8');
  // Text between tags, and quoted strings.
  for (const m of source.matchAll(/>([^<>{}\n]*[A-Za-zčćšžđ][^<>{}\n]*)</g)) texts.set(m[1].trim(), file);
  for (const m of source.matchAll(/(['"`])((?:(?!\1)[^\\\n])*)\1/g)) if (/ /.test(m[2]) || /[čćšžđ]/i.test(m[2])) texts.set(m[2], file);
}

// What the English content itself says (questions, answers, names) is not ours to translate.
const content = new Set();
const walk = value => {
  if (typeof value === 'string') content.add(value);
  else if (value && typeof value === 'object') Object.values(value).forEach(walk);
};
for (const file of fs.readdirSync(path.join(root, 'content/en')).filter(f => f.endsWith('.json'))) walk(JSON.parse(fs.readFileSync(path.join(root, 'content/en', file), 'utf8')));

let left = 0;
for (const [text, from] of texts) {
  if (!text || content.has(text) || /^[\w./#:?=&-]+$/.test(text)) continue; // ids, class names, addresses
  if (from === 'art.tsx' || from === 'narrator.tsx' || !looksCroatian(text)) continue; // art.tsx only names the shelves to pick their colours; narrator.tsx has its own English lines
  // A text with ${…} in it is tried with a name or a number in each hole, as the page would fill it.
  const filled = text.replace(/\$\{([^}]*)\}/g, (_, inside) => (/name|winner|booster|player|title/i.test(inside) && !/length|count|score/i.test(inside) ? 'Ana' : '3'));
  if (translate(filled) !== filled) continue;
  left++;
  console.log(`${from}: ${JSON.stringify(text)}`);
}
console.log(left ? `\n${left} texts would stay Croatian.` : 'Nothing Croatian left.');
