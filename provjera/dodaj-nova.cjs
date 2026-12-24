// Puts the checked questions of nova-pitanja.txt into the game, in Croatian and English, and adds capitals, flags and map
// places. Capitals are compared with Wikidata, places get their coordinates from Wikipedia, flags come from the
// flag-icons collection (MIT). What the game already has is skipped, so it can be run again. Run from the project root.
const fs = require('fs');
const read = f => JSON.parse(fs.readFileSync(f, 'utf8'));
const files = fs.readdirSync('content').filter(f => f.endsWith('.json'));
const games = {}, english = {};
const last = {};
for (const f of files) {
  games[f] = read('content/' + f);
  if (fs.existsSync('content/en/' + f)) english[f] = read('content/en/' + f);
  for (const q of games[f].questions ?? []) { const [, p, n] = /^(.*?)-?(\d+)$/.exec(q.id); last[p] = Math.max(last[p] ?? 0, +n); }
}
const added = {};
function add(game, prefix, hr, en, same) {
  const f = game + '.json';
  if (games[f].questions.some(q => (same ? same(q) : q.prompt === hr.prompt))) return;
  const id = `${prefix}-${String((last[prefix] = (last[prefix] ?? 0) + 1)).padStart(3, '0')}`;
  games[f].questions.push({ id, ...hr });
  english[f].questions.push({ id, ...en });
  added[game] = (added[game] ?? 0) + 1;
}
const turn = (options, i) => options.map((_, k) => options[(k + 4 - (i % 4)) % 4]);
const base = (prompt, answer, more) => ({ prompt, image: null, answer, accepted: null, options: null, funFact: null, ...more });
const ua = { headers: { 'User-Agent': 'quiz-fact-check/1.0' } };

// ---------- quiz questions ----------
const PREFIX = { 'classic-quiz': 'cq', 'history-quiz': 'hq', 'science-quiz': 'sq', 'sport-quiz': 'sp', 'music-quiz': 'mq', duel: 'du', elimination: 'el', finale: 'fi', 'true-false': 'tf', 'guess-year': 'gy' };
const seen = {};
for (const line of fs.readFileSync('provjera/nova-pitanja.txt', 'utf8').split('\n').filter(l => l.trim() && !l.startsWith('#'))) {
  const f = line.split('|');
  const [game, level, hr, hrOptions, en, enOptions] = f, [factHr, factEn] = f.slice(-2).map(x => x.trim());
  const a = hrOptions.split(';'), b = enOptions === '=' ? a : enOptions.split(';');
  if (game === 'guess-year') {
    const range = { min: +a[1], max: +a[2] };
    add(game, 'gy', base(hr, a[0], { funFact: factHr || null, ...range }), base(en, a[0], { funFact: factEn || null, ...range }));
    continue;
  }
  const i = (seen[game] = (seen[game] ?? -1) + 1);
  const pair = game === 'true-false' ? [['Točno', 'Netočno'], ['True', 'False']] : [turn(a, i), turn(b, i)];
  const grade = game === 'finale' ? {} : { level: +level }; // the finale is easy throughout and carries no levels
  add(game, PREFIX[game], base(hr, a[0], { options: pair[0], funFact: factHr || null, ...grade }), base(en, b[0], { options: pair[1], funFact: factEn || null, ...grade }));
}

// ---------- capitals: country code, level, "of" in Croatian, capital, also accepted ----------
const CAPITALS = `MA 2 Maroka;Rabat|DZ 3 Alžira;Alžir;Alger|TN 2 Tunisa;Tunis|LY 3 Libije;Tripoli|SD 3 Sudana;Kartum;Khartoum|SO 3 Somalije;Mogadishu;Mogadiš|UG 3 Ugande;Kampala|RW 3 Ruande;Kigali|ZM 3 Zambije;Lusaka|ZW 3 Zimbabvea;Harare|AO 3 Angole;Luanda|MZ 3 Mozambika;Maputo|NA 3 Namibije;Windhoek|BW 3 Bocvane;Gaborone|MG 3 Madagaskara;Antananarivo|CI 3 Obale Bjelokosti;Yamoussoukro|ML 3 Malija;Bamako|CD 3 DR Konga;Kinshasa;Kinšasa|IQ 1 Iraka;Bagdad|SY 1 Sirije;Damask|QA 2 Katara;Doha|OM 3 Omana;Muskat;Muscat|YE 3 Jemena;Sana;Sanaa|AF 2 Afganistana;Kabul|BD 3 Bangladeša;Dhaka;Daka|MM 3 Mjanmara;Naypyidaw;Nay Pyi Taw|LA 3 Laosa;Vientiane;Vijentijan|KH 3 Kambodže;Phnom Penh;Pnom Pen|MY 2 Malezije;Kuala Lumpur|KG 3 Kirgistana;Biškek|TM 3 Turkmenistana;Ašgabat|TJ 3 Tadžikistana;Dušanbe|KP 2 Sjeverne Koreje;Pjongjang;Pyongyang|FJ 3 Fidžija;Suva|PG 3 Papue Nove Gvineje;Port Moresby|JM 2 Jamajke;Kingston|CR 3 Kostarike;San José;San Jose|HN 3 Hondurasa;Tegucigalpa|NI 3 Nikaragve;Managua|PY 3 Paragvaja;Asunción;Asuncion|DO 3 Dominikanske Republike;Santo Domingo|HT 3 Haitija;Port-au-Prince|BS 3 Bahama;Nassau|BB 3 Barbadosa;Bridgetown|SE 1 Švedske;Stockholm|RO 1 Rumunjske;Bukurešt|UA 1 Ukrajine;Kijev|NL 1 Nizozemske;Amsterdam`;
// ---------- flags: code, level, three wrong ones ----------
const FLAGS = `ca1 pe at dk|us1 lr my au|gb1 au nz is|br1 pt bo jm|ar2 uy gr sv|au2 nz gb fj|nz3 au fj gb|za2 ke ma jm|kr2 jp kp cn|in2 ne ie lk|cn1 vn tr ma|tr1 tn pk az|il1 fi gr ar|pt2 es it hu|es1 pt be co|mx2 it hu ir|cu3 pr do pa|cl3 cz us pa|pk2 tr dz sa|sa2 pk ir iq|eg3 iq sy ye|ma2 tn vn tr|tn3 tr dz ma|ke3 ug mw za|np2 bt in lk|lb2 cy il jo|al1 me rs xk|mk1 cn me kg|me2 al es md|rs2 si sk hr|ba1 si rs eu|si2 sk ru rs|sk2 si cz ru|by3 ua ge lv|md3 ro ad co|ge2 gb ch rs|cy2 xk gr mt|mt3 pl cz mc|va2 sm ad be|sm3 si va ad|ad3 md ro es|kz3 ua uz pw|lk3 bt bd in|vn2 cn ma so|ph3 cz cu cl|my3 us id lr|sg3 id mc tr|jm2 za gy tz|gh3 et cm bo|et3 gh ml bo|sn3 ml gn cm|uy3 ar gr cl|pa3 cl cu do|so3 fm vn tv|kw3 ae jo ps|mr3 dz pk sa|kh3 th la mm|bt3 lk np mn`;
const NAMES = { hr: { us: 'SAD', za: 'Južna Afrika', mm: 'Mjanmar', ps: 'Palestina', xk: 'Kosovo', gb: 'Ujedinjeno Kraljevstvo', eu: 'Europska unija', cd: 'DR Kongo', va: 'Vatikan' }, en: { us: 'USA', mm: 'Myanmar', ps: 'Palestine', tr: 'Turkey', cz: 'Czechia', va: 'Vatican City', cd: 'DR Congo', ba: 'Bosnia and Herzegovina', ci: 'Ivory Coast' } };
const region = Object.fromEntries(['hr', 'en'].map(l => [l, new Intl.DisplayNames(l, { type: 'region' })]));
const name = (l, code) => NAMES[l][code.toLowerCase()] ?? region[l].of(code.toUpperCase());
// ---------- places: Wikipedia article ; Croatian ; English ; e = map of Europe ; sg/pl ----------
const PLACES = `Stonehenge;Stonehenge;;e|Loch Ness;jezero Loch Ness;Loch Ness;e|Ibiza;otok Ibiza;Ibiza;e|Monaco;Monako;Monaco;e|San Marino;San Marino;;e|Salzburg;Salzburg;;e|Innsbruck;Innsbruck;;e|Frankfurt;Frankfurt;;e|Cologne;Köln;Cologne;e|Geneva;Ženeva;Geneva;e|Nice;Nica;Nice;e|Bordeaux;Bordeaux;;e|Lyon;Lyon;;e|Pisa;Pisa;;e|Florence;Firenca;Florence;e|Turin;Torino;Turin;e|Palermo;Palermo;;e|Bari;Bari;;e|Málaga;Málaga;;e|Valencia;Valencia;;e|Bilbao;Bilbao;;e|Manchester;Manchester;;e|Glasgow;Glasgow;;e|Belfast;Belfast;;e|Bergen;Bergen;;e|Gothenburg;Göteborg;Gothenburg;e|Tallinn;Tallinn;;e|Lviv;Lavov;Lviv;e|Odesa;Odesa;;e|Varna, Bulgaria;Varna;;e|Skopje;Skoplje;Skopje;e|Tirana;Tirana;;e|Ohrid;Ohrid;;e|Korčula;otok Korčula;Korčula;e|Varaždin;Varaždin;;e|Šibenik;Šibenik;;e|Rovinj;Rovinj;;e|Međugorje;Međugorje;;e|Banja Luka;Banja Luka;;e|Novi Sad;Novi Sad;;e|Maribor;Maribor;;e|Corfu;otok Krf;Corfu;e|Rhodes;otok Rodos;Rhodes;e|Nordkapp;Nordkapp;;e|Las Vegas;Las Vegas;;|Houston;Houston;;|Boston;Boston;;|New Orleans;New Orleans;;|Montreal;Montreal;;|Cancún;Cancún;;|Kingston, Jamaica;Kingston;;|Quito;Quito;;|Caracas;Caracas;;|Montevideo;Montevideo;;|La Paz;La Paz;;|Angel Falls;Anđeoski slap;Angel Falls;|Marrakesh;Marrakech;;|Khartoum;Kartum;Khartoum;|Accra;Akra;Accra;|Luanda;Luanda;;|Zanzibar;otok Zanzibar;Zanzibar;|Mauritius;otok Mauricijus;Mauritius;|Seychelles;Sejšeli;Seychelles;;p|Maldives;Maldivi;Maldives;;p|Goa;Goa;;|Colombo;Colombo;;|Phuket Province;Phuket;;|Kuala Lumpur;Kuala Lumpur;;|Osaka;Osaka;;|Taipei;Taipei;;|Tashkent;Taškent;Tashkent;|Baghdad;Bagdad;Baghdad;|Doha;Doha;;|Mecca;Meka;Mecca;|Petra;Petra;;|Angkor Wat;Angkor Wat;;|Uluru;Uluru;;|Darwin, Northern Territory;Darwin;;|Bora Bora;otok Bora Bora;Bora Bora;|Yellowstone National Park;Yellowstone;;|Mount Fuji;planina Fuji;Mount Fuji;|Panama City;Ciudad de Panamá;Panama City;|Stanley, Falkland Islands;Stanley na Falklandima;Stanley in the Falklands;`;

(async () => {
  // capitals, compared with Wikidata
  const rows = CAPITALS.split('|').map(x => { const [head, ...rest] = x.split(';'); const [, code, level, of] = /^(\w\w) (\d) (.*)$/.exec(head); return { code, level: +level, of, capital: rest[0], also: rest.slice(1) }; });
  const sparql = `SELECT ?code ?hr ?en WHERE { VALUES ?code { ${rows.map(r => `"${r.code}"`).join(' ')} } ?c wdt:P297 ?code; wdt:P36 ?k. ?k rdfs:label ?en. FILTER(LANG(?en)="en") OPTIONAL { ?k rdfs:label ?hr. FILTER(LANG(?hr)="hr") } }`;
  const wd = await (await fetch('https://query.wikidata.org/sparql?' + new URLSearchParams({ query: sparql, format: 'json' }), ua)).json();
  const plain = t => t.normalize('NFD').replace(/\p{M}/gu, '').toLowerCase();
  for (const r of rows) {
    const found = wd.results.bindings.filter(b => b.code.value === r.code);
    const hit = found.find(b => [r.capital, ...r.also].some(x => [b.hr?.value, b.en.value].filter(Boolean).some(y => plain(x) === plain(y))));
    if (!hit) { console.log('CAPITAL', r.code, r.capital, '<> Wikidata', found.map(b => `${b.hr?.value}/${b.en.value}`).join(', ')); continue; }
    const en = hit.en.value;
    const also = (answer, list) => [...new Set(list.filter(x => x !== answer))];
    add('capitals', 'cp', base(`Koji je glavni grad ${r.of}?`, r.capital, { accepted: also(r.capital, [en, ...r.also]), level: r.level }), base(`What is the capital of ${/^(BS|DO|NL|CD|CI)$/.test(r.code) ? 'the ' : ''}${name('en', r.code)}?`.replace('the Ivory', 'Ivory'), en, { accepted: also(en, [r.capital, ...r.also]), level: r.level }));
  }
  // flags
  let i = 0;
  await Promise.all(FLAGS.split('|').map(async x => {
    const code = x.slice(0, 2), file = `content/media/flag-${code}.svg`;
    if (fs.existsSync(file)) return;
    const svg = await (await fetch(`https://cdn.jsdelivr.net/gh/lipis/flag-icons@7.2.3/flags/4x3/${code}.svg`, ua)).text();
    if (!svg.startsWith('<svg') || /<script|onload|href="http/i.test(svg)) throw new Error('strange flag ' + code);
    fs.writeFileSync(file, svg.replace(/<\/svg>\s*$/, '<rect width="640" height="480" fill="none" stroke="#000" stroke-opacity=".27" stroke-width="4"/></svg>\n'));
  }));
  for (const x of FLAGS.split('|')) {
    const codes = [x.slice(0, 2), ...x.slice(4).split(' ')], image = `flag-${codes[0]}.svg`, n = i++;
    const make = (l, prompt) => { const names = codes.map(c => name(l, c)); return base(prompt, names[0], { image, options: turn(names, n), level: +x[2] }); };
    add('flags', 'fl', make('hr', 'Čija je ovo zastava?'), make('en', 'Whose flag is this?'), q => q.image === image);
  }
  // places
  const places = PLACES.split('|').map(x => { const [page, hr, en, map, many] = x.split(';'); return { page, hr, en: en || hr, map, many }; });
  for (let k = 0; k < places.length; k += 50) {
    const batch = places.slice(k, k + 50);
    const a = await (await fetch('https://en.wikipedia.org/w/api.php', { method: 'POST', body: new URLSearchParams({ action: 'query', prop: 'coordinates', colimit: '500', redirects: '1', format: 'json', formatversion: '2', titles: batch.map(p => p.page).join('|') }), ...ua })).json();
    const moved = Object.fromEntries([...(a.query.normalized ?? []), ...(a.query.redirects ?? [])].map(m => [m.from, m.to]));
    for (const p of batch) {
      let t = p.page; while (moved[t] && moved[t] !== t) t = moved[t];
      const c = a.query.pages.find(q => q.title === t)?.coordinates?.[0];
      if (!c) { console.log('PLACE', p.page, 'has no coordinates'); continue; }
      const lat = +c.lat.toFixed(2), lng = +c.lon.toFixed(2);
      if (p.map && (lng < -11 || lng > 41 || lat < 34.5 || lat > 61.5)) { console.log('PLACE', p.page, 'is off the map of Europe', lat, lng); continue; }
      const more = { lat, lng, ...(p.map ? { bounds: [-12, 34, 42, 62] } : {}) };
      add('map', p.map ? 'mp' : 'mw', base(`Gdje ${p.many ? 'su' : 'je'} ${p.hr}?`, p.hr, more), base(`Where ${p.many ? 'are' : 'is'} ${p.many ? 'the ' : ''}${p.en}?`, p.en, more));
    }
  }
  for (const f of files) if (added[f.replace('.json', '')]) {
    fs.writeFileSync('content/' + f, JSON.stringify(games[f], null, 2) + '\n');
    fs.writeFileSync('content/en/' + f, JSON.stringify(english[f], null, 2) + '\n');
  }
  console.log('added', added, Object.values(added).reduce((a, b) => a + b, 0));
})();
