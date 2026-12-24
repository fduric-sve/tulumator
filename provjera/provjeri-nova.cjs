// Checks nova-pitanja.txt before it goes into the game: the source article exists on Wikipedia and says what it is quoted
// for, the lines are whole, and nothing asks what the game already asks. Run from the project root:
//   node provjera/provjeri-nova.cjs [--show]     (--show prints the sentence that proves each answer)
const fs = require('fs');
const rows = fs.readFileSync('provjera/nova-pitanja.txt', 'utf8').split('\n').filter(l => l.trim() && !l.startsWith('#')).map((l, i) => {
  const f = l.split('|'); // the evidence may itself hold a |, so it is whatever is left between the article and the two facts
  const [game, level, hr, hrOptions, en, enOptions, page] = f, [factHr, factEn] = f.slice(-2).map(x => x.trim());
  return { n: i + 1, game, level: +level, hr, hrOptions, en, enOptions: enOptions === '=' ? hrOptions : enOptions, page, proof: f.slice(7, -2).join('|'), factHr, factEn, width: f.length };
});
const key = t => String(t ?? '').toLowerCase().replace(/đ/g, 'd').normalize('NFD').replace(/[^\p{L}\p{N} ]/gu, '');
const words = t => new Set(key(t).split(' ').filter(w => w.length > 3 && !/^(koj|kolik|kako|gdje|sto|drzav|svijet|najv|naziv|godin|zove|bila?o?$|jedn|imao?$)/.test(w)));
const old = fs.readdirSync('content').filter(f => f.endsWith('.json')).flatMap(f => (JSON.parse(fs.readFileSync('content/' + f)).questions || []).filter(q => q.prompt && q.answer).map(q => ({ f, id: q.id, p: q.prompt, a: q.answer })));
const alike = (a, b) => { const x = words(a), y = words(b); const both = [...x].filter(w => [...y].some(v => v.slice(0, 5) === w.slice(0, 5))).length; return Math.min(x.size, y.size) ? both / Math.min(x.size, y.size) : 0; };
const size = t => words(t).size;
rows.forEach((r, i) => {
  const right = r.hrOptions.split(';')[0], tf = r.game === 'true-false';
  if (r.width < 10) console.log(`FORM  ${r.n} ${r.hr}: ${r.width} fields`);
  if (!tf && r.game !== 'guess-year' && (r.hrOptions.split(';').length !== 4 || r.enOptions.split(';').length !== 4)) console.log(`FORM  ${r.n} ${r.hr}: not four options`);
  for (const o of [...old, ...rows.slice(0, i).map(q => ({ f: 'nova', id: q.n, p: q.hr, a: q.hrOptions.split(';')[0] }))]) {
    const same = key(o.a) === key(right);
    if ((same && !tf && alike(o.p, r.hr) >= 0.5) || (alike(o.p, r.hr) >= 0.8 && Math.min(size(o.p), size(r.hr)) >= 2)) console.log(`ISTO? ${r.n} ${r.game}: ${r.hr} [${right}]  <->  ${o.f} ${o.id}: ${o.p} [${o.a}]`);
  }
});
const pages = [...new Set(rows.map(r => r.page))], text = {};
const wait = ms => new Promise(r => setTimeout(r, ms));
// The articles come fifty at a time, one request after another, and stay in a cache, so Wikipedia is asked for each only once.
const cacheFile = require('path').join(require('os').tmpdir(), 'nova-pitanja-izvori.json');
const cache = fs.existsSync(cacheFile) ? JSON.parse(fs.readFileSync(cacheFile, 'utf8')) : {};
const plain = t => t.replace(/<ref[^>]*\/>|<ref[\s\S]*?<\/ref>|<!--[\s\S]*?-->/g, '').replace(/\[\[(?:[^\]|]*\|)?([^\]]*)\]\]/g, '$1').replace(/'{2,}|&nbsp;|\{\{(?:nbsp|snd)\}\}/g, m => (m[0] === "'" ? '' : ' ')).replace(/\{\{(?:convert|cvt)\|([\d.,]+)\|(\w+)[^}]*\}\}/g, '$1 $2');
async function ask(params) {
  for (let t = 0; t < 4; t++) {
    const r = await fetch('https://en.wikipedia.org/w/api.php', { method: 'POST', body: new URLSearchParams({ action: 'query', prop: 'revisions', rvprop: 'content', rvslots: 'main', redirects: '1', format: 'json', formatversion: '2', maxlag: '5', ...params }), headers: { 'User-Agent': 'quiz-fact-check/1.0' } });
    const body = await r.text();
    if (r.ok && body.startsWith('{')) return JSON.parse(body);
    await wait(1000 * (Number(r.headers.get('retry-after')) || 5));
  }
  throw new Error('Wikipedia does not answer; try again later (what has arrived is kept)');
}
async function load(titles) {
  const missing = titles.filter(t => cache[t] == null);
  for (let i = 0; i < missing.length; i += 50) {
    const batch = missing.slice(i, i + 50);
    for (let more = {}; more; ) {
      const answer = await ask({ titles: batch.join('|'), ...more });
      const moved = Object.fromEntries([...(answer.query?.normalized ?? []), ...(answer.query?.redirects ?? [])].map(m => [m.from, m.to]));
      const byTitle = Object.fromEntries((answer.query?.pages ?? []).map(q => [q.title, q.revisions?.[0].slots.main.content]));
      for (const t of batch) { let to = t; while (moved[to] && moved[to] !== to) to = moved[to]; if (byTitle[to]) cache[t] = plain(byTitle[to]); }
      more = answer.continue ?? null;
    }
    fs.writeFileSync(cacheFile, JSON.stringify(cache));
  }
  for (const t of titles) text[t] = cache[t] ?? '';
}
(async () => {
  await load(process.argv.includes('--pages') ? process.argv.slice(process.argv.indexOf('--pages') + 1) : pages);
  if (process.argv.includes('--pages')) return;
  let ok = 0;
  for (const r of rows) {
    const m = new RegExp(r.proof).exec(text[r.page]);
    if (!m) { console.log(`IZVOR ${r.n} ${r.game}: ${r.hr} [${r.hrOptions.split(';')[0]}] ${r.page} (${text[r.page].length} znakova) nema /${r.proof}/`); continue; }
    ok++;
    if (process.argv.includes('--show')) console.log(`${r.n} ${r.hr} [${r.hrOptions.split(';')[0]}] <- ${text[r.page].slice(Math.max(0, m.index - 70), m.index + 90).replace(/\s+/g, ' ')}`);
  }
  console.log(`${ok}/${rows.length} potvrđeno u izvoru, ${pages.length} članaka`);
})();
