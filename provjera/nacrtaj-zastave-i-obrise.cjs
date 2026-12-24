// Draws more flags and country outlines as SVG and adds their questions (Croatian and English). Run from the project root.
// Nothing is downloaded: flags are simple shapes written here, outlines come from the world map already bundled with the game.
const fs = require('fs');
const path = require('path');
const root = process.cwd();
const media = path.join(root, 'content/media');
const mod = name => require(path.join(root, 'web/node_modules', name));

// ---------- flags ----------
const frame = (w, h) => `<rect width="${w}" height="${h}" fill="none" stroke="#0004" stroke-width="4"/>`;
const svg = (body, w = 600, h = 400) => `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${w} ${h}">${body}${frame(w, h)}</svg>\n`;
const rect = (x, y, w, h, fill) => `<rect x="${x}" y="${y}" width="${w}" height="${h}" fill="${fill}"/>`;
/** Stripes side by side (vertical) or stacked (horizontal); ratios default to equal. */
function stripes(colors, vertical, ratios, box = [0, 0, 600, 400]) {
  const [x0, y0, w, h] = box;
  ratios = ratios ?? colors.map(() => 1);
  const total = ratios.reduce((a, b) => a + b, 0);
  let at = 0;
  return colors.map((c, i) => {
    const size = ((vertical ? w : h) * ratios[i]) / total;
    const r = vertical ? rect(x0 + at, y0, size + 0.5, h, c) : rect(x0, y0 + at, w, size + 0.5, c);
    at += size;
    return r;
  }).join('');
}
const h = (...colors) => svg(stripes(colors, false));
const v = (...colors) => svg(stripes(colors, true));
const nordic = (field, cross, inner) =>
  svg(rect(0, 0, 600, 400, field) + rect(160, 0, 80, 400, cross) + rect(0, 160, 600, 80, cross) + (inner ? rect(180, 0, 40, 400, inner) + rect(0, 180, 600, 40, inner) : ''));
const disc = (cx, cy, r, fill) => `<circle cx="${cx}" cy="${cy}" r="${r}" fill="${fill}"/>`;

// code, drawing, Croatian answer and three wrong options, the same in English.
// Wrong options never include a flag that looks the same without its emblem (Monaco for Indonesia, Chad for Romania…).
const FLAGS = [
  ['fr', v('#0055A4', '#FFFFFF', '#EF4135'), ['Francuska', 'Italija', 'Nizozemska', 'Rusija'], ['France', 'Italy', 'Netherlands', 'Russia']],
  ['it', v('#009246', '#FFFFFF', '#CE2B37'), ['Italija', 'Irska', 'Mađarska', 'Meksiko'], ['Italy', 'Ireland', 'Hungary', 'Mexico']],
  ['de', h('#000000', '#DD0000', '#FFCE00'), ['Njemačka', 'Belgija', 'Austrija', 'Litva'], ['Germany', 'Belgium', 'Austria', 'Lithuania']],
  ['be', v('#000000', '#FDDA24', '#EF3340'), ['Belgija', 'Njemačka', 'Rumunjska', 'Uganda'], ['Belgium', 'Germany', 'Romania', 'Uganda']],
  ['nl', h('#AE1C28', '#FFFFFF', '#21468B'), ['Nizozemska', 'Rusija', 'Francuska', 'Slovačka'], ['Netherlands', 'Russia', 'France', 'Slovakia']],
  ['ru', h('#FFFFFF', '#0039A6', '#D52B1E'), ['Rusija', 'Nizozemska', 'Slovenija', 'Srbija'], ['Russia', 'Netherlands', 'Slovenia', 'Serbia']],
  ['bg', h('#FFFFFF', '#00966E', '#D62612'), ['Bugarska', 'Mađarska', 'Italija', 'Iran'], ['Bulgaria', 'Hungary', 'Italy', 'Iran']],
  ['ro', v('#002B7F', '#FCD116', '#CE1126'), ['Rumunjska', 'Belgija', 'Kolumbija', 'Moldavija'], ['Romania', 'Belgium', 'Colombia', 'Moldova']],
  ['at', h('#ED2939', '#FFFFFF', '#ED2939'), ['Austrija', 'Latvija', 'Poljska', 'Danska'], ['Austria', 'Latvia', 'Poland', 'Denmark']],
  ['pl', h('#FFFFFF', '#DC143C'), ['Poljska', 'Indonezija', 'Monako', 'Austrija'], ['Poland', 'Indonesia', 'Monaco', 'Austria']],
  ['ua', h('#0057B7', '#FFD700'), ['Ukrajina', 'Švedska', 'Kazahstan', 'Palau'], ['Ukraine', 'Sweden', 'Kazakhstan', 'Palau']],
  ['se', nordic('#006AA7', '#FECC00'), ['Švedska', 'Finska', 'Norveška', 'Danska'], ['Sweden', 'Finland', 'Norway', 'Denmark']],
  ['fi', nordic('#FFFFFF', '#003580'), ['Finska', 'Švedska', 'Island', 'Grčka'], ['Finland', 'Sweden', 'Iceland', 'Greece']],
  ['dk', nordic('#C8102E', '#FFFFFF'), ['Danska', 'Norveška', 'Švicarska', 'Austrija'], ['Denmark', 'Norway', 'Switzerland', 'Austria']],
  ['no', nordic('#BA0C2F', '#FFFFFF', '#00205B'), ['Norveška', 'Island', 'Danska', 'Finska'], ['Norway', 'Iceland', 'Denmark', 'Finland']],
  ['ch', svg(rect(0, 0, 400, 400, '#DA291C') + rect(162.5, 75, 75, 250, '#FFFFFF') + rect(75, 162.5, 250, 75, '#FFFFFF'), 400, 400), ['Švicarska', 'Danska', 'Tonga', 'Gruzija'], ['Switzerland', 'Denmark', 'Tonga', 'Georgia']],
  ['jp', svg(rect(0, 0, 600, 400, '#FFFFFF') + disc(300, 200, 120, '#BC002D')), ['Japan', 'Bangladeš', 'Južna Koreja', 'Palau'], ['Japan', 'Bangladesh', 'South Korea', 'Palau']],
  ['id', h('#CE1126', '#FFFFFF'), ['Indonezija', 'Poljska', 'Austrija', 'Singapur'], ['Indonesia', 'Poland', 'Austria', 'Singapore']],
  ['ng', v('#008751', '#FFFFFF', '#008751'), ['Nigerija', 'Irska', 'Obala Bjelokosti', 'Pakistan'], ['Nigeria', 'Ireland', 'Ivory Coast', 'Pakistan']],
  ['co', svg(stripes(['#FCD116', '#003893', '#CE1126'], false, [2, 1, 1])), ['Kolumbija', 'Venezuela', 'Rumunjska', 'Litva'], ['Colombia', 'Venezuela', 'Romania', 'Lithuania']],
  ['ye', h('#CE1126', '#FFFFFF', '#000000'), ['Jemen', 'Egipat', 'Sirija', 'Irak'], ['Yemen', 'Egypt', 'Syria', 'Iraq']],
  ['sl', h('#1EB53A', '#FFFFFF', '#0072C6'), ['Sijera Leone', 'Gabon', 'Lesoto', 'Uzbekistan'], ['Sierra Leone', 'Gabon', 'Lesotho', 'Uzbekistan']],
  ['lv', svg(stripes(['#9E3039', '#FFFFFF', '#9E3039'], false, [2, 1, 2])), ['Latvija', 'Austrija', 'Poljska', 'Katar'], ['Latvia', 'Austria', 'Poland', 'Qatar']],
  ['pe', v('#D91023', '#FFFFFF', '#D91023'), ['Peru', 'Kanada', 'Austrija', 'Malta'], ['Peru', 'Canada', 'Austria', 'Malta']],
  ['mg', svg(rect(0, 0, 200, 400, '#FFFFFF') + stripes(['#FC3D32', '#007E3A'], false, null, [200, 0, 400, 400])), ['Madagaskar', 'Benin', 'Bjelorusija', 'Oman'], ['Madagascar', 'Benin', 'Belarus', 'Oman']],
  ['ae', svg(stripes(['#00732F', '#FFFFFF', '#000000'], false, null, [150, 0, 450, 400]) + rect(0, 0, 150, 400, '#FF0000')), ['Ujedinjeni Arapski Emirati', 'Kuvajt', 'Jordan', 'Sudan'], ['United Arab Emirates', 'Kuwait', 'Jordan', 'Sudan']],
  ['gr', svg(stripes(['#0D5EAF', '#FFFFFF', '#0D5EAF', '#FFFFFF', '#0D5EAF', '#FFFFFF', '#0D5EAF', '#FFFFFF', '#0D5EAF'], false)
    + rect(0, 0, 222.2, 222.2, '#0D5EAF') + rect(88.9, 0, 44.4, 222.2, '#FFFFFF') + rect(0, 88.9, 222.2, 44.4, '#FFFFFF')), ['Grčka', 'Urugvaj', 'Finska', 'Izrael'], ['Greece', 'Uruguay', 'Finland', 'Israel']],
  ['gn', v('#CE1126', '#FCD116', '#009460'), ['Gvineja', 'Mali', 'Senegal', 'Kamerun'], ['Guinea', 'Mali', 'Senegal', 'Cameroon']],
  ['ci', v('#F77F00', '#FFFFFF', '#009E60'), ['Obala Bjelokosti', 'Irska', 'Indija', 'Niger'], ['Ivory Coast', 'Ireland', 'India', 'Niger']],
  ['cr', svg(stripes(['#002B7F', '#FFFFFF', '#CE1126', '#FFFFFF', '#002B7F'], false, [1, 1, 2, 1, 1])), ['Kostarika', 'Tajland', 'Sjeverna Koreja', 'Kuba'], ['Costa Rica', 'Thailand', 'North Korea', 'Cuba']],
  ['gm', svg(stripes(['#CE1126', '#FFFFFF', '#0C1C8C', '#FFFFFF', '#3A7728'], false, [6, 1, 4, 1, 6])), ['Gambija', 'Kenija', 'Malavi', 'Sijera Leone'], ['Gambia', 'Kenya', 'Malawi', 'Sierra Leone']],
  ['la', svg(stripes(['#CE1126', '#002868', '#CE1126'], false, [1, 2, 1]) + disc(300, 200, 80, '#FFFFFF')), ['Laos', 'Tajland', 'Kambodža', 'Mjanmar'], ['Laos', 'Thailand', 'Cambodia', 'Myanmar']],
  ['pw', svg(rect(0, 0, 600, 400, '#4AADD6') + disc(262, 200, 120, '#FFDE00')), ['Palau', 'Japan', 'Bangladeš', 'Kazahstan'], ['Palau', 'Japan', 'Bangladesh', 'Kazakhstan']],
];

// ---------- outlines ----------
const topojson = mod('topojson-client');
const world = mod('world-atlas/countries-50m.json');
const countries = topojson.feature(world, world.objects.countries).features;

/** The country's shape on a 600 × 400 card. Far-off islands and territories are left out so the shape people know fills the card. */
function outline(id, near) {
  const country = countries.find(c => c.id === id);
  if (!country) throw new Error('no country ' + id);
  const polygons = country.geometry.type === 'Polygon' ? [country.geometry.coordinates] : country.geometry.coordinates;
  const box = ring => {
    const xs = ring.map(p => p[0]), ys = ring.map(p => p[1]);
    return [Math.min(...xs), Math.min(...ys), Math.max(...xs), Math.max(...ys)];
  };
  const boxes = polygons.map(p => box(p[0]));
  const size = b => (b[2] - b[0]) * (b[3] - b[1]);
  const main = boxes.reduce((a, b) => (size(b) > size(a) ? b : a));
  const centre = b => [(b[0] + b[2]) / 2, (b[1] + b[3]) / 2];
  const reach = near ?? Math.max(12, 0.75 * Math.hypot(main[2] - main[0], main[3] - main[1]));
  const kept = polygons.filter((_, i) => Math.hypot(centre(boxes[i])[0] - centre(main)[0], centre(boxes[i])[1] - centre(main)[1]) <= reach);

  const all = kept.flatMap(p => p[0]);
  const [west, south, east, north] = box(all);
  const squeeze = Math.cos((((south + north) / 2) * Math.PI) / 180);
  const width = (east - west) * squeeze, height = north - south;
  const scale = Math.min(520 / width, 320 / height);
  const x = lng => 300 + ((lng - west) * squeeze - width / 2) * scale;
  const y = lat => 200 + ((north - lat) - height / 2) * scale;
  const d = kept.map(p => p.map(ring => 'M' + ring.map(([lng, lat]) => `${x(lng).toFixed(1)},${y(lat).toFixed(1)}`).join('L') + 'Z').join('')).join('');
  return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 600 400"><rect width="600" height="400" fill="#20306f"/><path d="${d}" fill="#ffd23f" fill-rule="evenodd"/></svg>\n`;
}

// ISO number, Croatian answer and other accepted spellings, the same in English.
// Left out because this map draws them differently from what people know: Ukraine, Cyprus, Somalia, Morocco.
const OUTLINES = [
  ['380', 'Italija', [], 'Italy', []],
  ['392', 'Japan', [], 'Japan', []],
  ['356', 'Indija', [], 'India', []],
  ['152', 'Čile', [], 'Chile', []],
  ['578', 'Norveška', [], 'Norway', [], 9], // without Svalbard and Bear Island, which would halve the mainland
  ['752', 'Švedska', [], 'Sweden', []],
  ['826', 'Ujedinjeno Kraljevstvo', ['Velika Britanija', 'Britanija', 'UK'], 'United Kingdom', ['UK', 'Great Britain', 'Britain']],
  ['300', 'Grčka', [], 'Greece', []],
  ['724', 'Španjolska', [], 'Spain', []],
  ['250', 'Francuska', [], 'France', []],
  ['191', 'Hrvatska', [], 'Croatia', []],
  ['036', 'Australija', [], 'Australia', []],
  ['076', 'Brazil', [], 'Brazil', []],
  ['484', 'Meksiko', [], 'Mexico', []],
  ['818', 'Egipat', [], 'Egypt', []],
  ['352', 'Island', [], 'Iceland', []],
  ['450', 'Madagaskar', [], 'Madagascar', []],
  ['276', 'Njemačka', [], 'Germany', []],
  ['616', 'Poljska', [], 'Poland', []],
  ['124', 'Kanada', [], 'Canada', []],
  ['410', 'Južna Koreja', ['Koreja', 'J. Koreja', 'Republika Koreja'], 'South Korea', ['Korea', 'Republic of Korea']],
  ['144', 'Šri Lanka', [], 'Sri Lanka', []],
  ['604', 'Peru', [], 'Peru', []],
  ['496', 'Mongolija', [], 'Mongolia', []],
  ['840', 'Sjedinjene Američke Države', ['SAD', 'Amerika'], 'United States', ['USA', 'US', 'America'], 30], // without Alaska and the Aleutians
  ['156', 'Kina', [], 'China', []],
  ['710', 'Južnoafrička Republika', ['Južna Afrika', 'JAR'], 'South Africa', []],
  ['682', 'Saudijska Arabija', [], 'Saudi Arabia', []],
  ['364', 'Iran', [], 'Iran', []],
  ['208', 'Danska', [], 'Denmark', []],
  ['528', 'Nizozemska', ['Holandija'], 'Netherlands', ['Holland', 'The Netherlands']],
  ['756', 'Švicarska', [], 'Switzerland', []],
  ['056', 'Belgija', [], 'Belgium', []],
  ['203', 'Češka', ['Češka Republika'], 'Czechia', ['Czech Republic']],
  ['703', 'Slovačka', [], 'Slovakia', []],
  ['705', 'Slovenija', [], 'Slovenia', []],
  ['070', 'Bosna i Hercegovina', ['BiH', 'Bosna'], 'Bosnia and Herzegovina', ['Bosnia']],
  ['688', 'Srbija', [], 'Serbia', []],
  ['499', 'Crna Gora', [], 'Montenegro', []],
  ['008', 'Albanija', [], 'Albania', []],
  ['100', 'Bugarska', [], 'Bulgaria', []],
  ['170', 'Kolumbija', [], 'Colombia', []],
  ['862', 'Venezuela', [], 'Venezuela', []],
  ['068', 'Bolivija', [], 'Bolivia', []],
  ['434', 'Libija', [], 'Libya', []],
  ['404', 'Kenija', [], 'Kenya', []],
  ['566', 'Nigerija', [], 'Nigeria', []],
  ['360', 'Indonezija', [], 'Indonesia', []],
  ['608', 'Filipini', [], 'Philippines', ['The Philippines']],
  ['586', 'Pakistan', [], 'Pakistan', []],
  ['398', 'Kazahstan', [], 'Kazakhstan', []],
  ['233', 'Estonija', [], 'Estonia', []],
];

// ---------- write ----------
function add(file, prefix, make) {
  const game = JSON.parse(fs.readFileSync(file, 'utf8'));
  const have = new Set(game.questions.map(q => q.image));
  let next = Math.max(...game.questions.map(q => Number(q.id.split('-')[1]))) + 1;
  const start = next;
  for (const entry of make) {
    if (have.has(entry.image)) continue;
    game.questions.push({ id: `${prefix}-${String(next++).padStart(3, '0')}`, ...entry.question });
  }
  fs.writeFileSync(file, JSON.stringify(game, null, 2) + '\n');
  return next - start;
}
/** The right answer moves around the four places, the same way in both languages. */
const turn = (options, i) => options.map((_, k) => options[(k + 4 - (i % 4)) % 4]);

for (const [code, drawing] of FLAGS) fs.writeFileSync(path.join(media, `flag-${code}.svg`), drawing);
for (const [id, , , , , near] of OUTLINES) fs.writeFileSync(path.join(media, `outline-${id}.svg`), outline(id, near));

const flags = lang => FLAGS.map(([code, , hr, en], i) => {
  const names = lang === 'hr' ? hr : en;
  return { image: `flag-${code}.svg`, question: { prompt: lang === 'hr' ? 'Čija je ovo zastava?' : 'Whose flag is this?', image: `flag-${code}.svg`, answer: names[0], accepted: null, options: turn(names, i), funFact: null } };
});
const outlines = lang => OUTLINES.map(([id, hr, hrAlso, en, enAlso]) => ({
  image: `outline-${id}.svg`,
  question: { prompt: lang === 'hr' ? 'Koja je ovo država?' : 'Which country is this?', image: `outline-${id}.svg`, answer: lang === 'hr' ? hr : en, accepted: lang === 'hr' ? hrAlso : enAlso, options: null, funFact: null },
}));
console.log('flags hr', add('content/flags.json', 'fl', flags('hr')), 'en', add('content/en/flags.json', 'fl', flags('en')));
console.log('outlines hr', add('content/outlines.json', 'ou', outlines('hr')), 'en', add('content/en/outlines.json', 'ou', outlines('en')));
