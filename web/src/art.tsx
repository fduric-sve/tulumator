import type { CSSProperties, ReactNode } from 'react'

// Marks are drawn in a 48 x 48 box with currentColor. Keys are game ids (with the game's own colour) and quiz category names.
const ART: Record<string, [color: string, mark: ReactNode]> = {
  quiz: ['#e5322d', <><circle cx="24" cy="24" r="20" fill="none" stroke="currentColor" strokeWidth="5" /><path d="M24 4v40M6.7 14l34.6 20M6.7 34l34.6-20" stroke="currentColor" strokeWidth="4" /></>],
  bluff: ['#7a3ff2', <><circle cx="17" cy="24" r="14" fill="currentColor" /><circle cx="31" cy="24" r="14" fill="none" stroke="currentColor" strokeWidth="5" /></>],
  'describe-badly': ['#e8590c', <><rect x="5" y="8" width="16" height="20" rx="3" fill="currentColor" /><rect x="27" y="8" width="16" height="20" rx="3" fill="currentColor" /><path d="M5 28l8 12V28zM27 28l8 12V28z" fill="currentColor" /></>],
  draw: ['#00a36c', <path d="M5 34c8-28 12 14 19-4s8-24 19-8" fill="none" stroke="currentColor" strokeWidth="6" strokeLinecap="round" />],
  herd: ['#0a8fd6', <><circle cx="24" cy="12" r="9" fill="currentColor" /><circle cx="11" cy="34" r="9" fill="currentColor" /><circle cx="37" cy="34" r="9" fill="currentColor" /></>],
  impostor: ['#3b3350', <><circle cx="9" cy="24" r="7" fill="currentColor" /><circle cx="24" cy="24" r="7" fill="currentColor" /><rect x="33" y="17" width="14" height="14" fill="currentColor" /></>],
  'meme-caption': ['#e0218a', <><rect x="5" y="6" width="38" height="36" fill="none" stroke="currentColor" strokeWidth="5" /><rect x="11" y="29" width="26" height="7" fill="currentColor" /></>],
  'two-truths': ['#ffc21a', <><rect x="5" y="7" width="38" height="8" fill="currentColor" /><rect x="5" y="20" width="38" height="8" fill="currentColor" /><rect x="5" y="33" width="20" height="8" fill="currentColor" /></>],
  'who-of-us': ['#0e9488', <path d="M6 24h26M22 10l14 14-14 14" fill="none" stroke="currentColor" strokeWidth="7" strokeLinecap="square" />],
  'whose-answer': ['#8b5a2b', <path d="M5 7h38v26H22l-10 9v-9H5z" fill="currentColor" />],
  explain: ['#ff3d5a', <><path d="M5 18h10L31 6v36L15 30H5z" fill="currentColor" /><path d="M37 15c4 5 4 13 0 18" fill="none" stroke="currentColor" strokeWidth="5" strokeLinecap="round" /></>],
  'would-you-rather': ['#e0218a', <path d="M24 44V26M24 26L8 10M24 26l16-16M8 22V10h12M40 22V10H28" fill="none" stroke="currentColor" strokeWidth="6" strokeLinecap="round" strokeLinejoin="round" />],
  'never-have-i': ['#ffc21a', <><circle cx="24" cy="24" r="19" fill="none" stroke="currentColor" strokeWidth="6" /><path d="M11 11l26 26" stroke="currentColor" strokeWidth="6" strokeLinecap="round" /></>],
  wavelength: ['#0a8fd6', <><path d="M5 34a19 19 0 0 1 38 0" fill="none" stroke="currentColor" strokeWidth="6" strokeLinecap="round" /><path d="M24 34l9-15" stroke="currentColor" strokeWidth="6" strokeLinecap="round" /><circle cx="24" cy="34" r="5" fill="currentColor" /></>],
  codes: ['#00a36c', <>{[8, 24, 40].flatMap(x => [8, 24, 40].map(y => <rect key={`${x}-${y}`} x={x - 6} y={y - 6} width="12" height="12" rx="3" fill="currentColor" opacity={x === y ? 1 : 0.55} />))}</>],
  // The four choices of the main menu.
  'mode-mix': ['#e0218a', <><rect x="6" y="6" width="36" height="36" rx="7" fill="currentColor" /><circle cx="16" cy="16" r="4" fill="var(--c)" /><circle cx="32" cy="32" r="4" fill="var(--c)" /><circle cx="24" cy="24" r="4" fill="var(--c)" /></>],
  'mode-custom': ['#0a8fd6', <><rect x="5" y="7" width="26" height="8" rx="2" fill="currentColor" /><rect x="5" y="20" width="26" height="8" rx="2" fill="currentColor" /><rect x="5" y="33" width="26" height="8" rx="2" fill="currentColor" /><path d="M36 11l3 3 6-7M36 24l3 3 6-7" fill="none" stroke="currentColor" strokeWidth="3.5" strokeLinecap="round" strokeLinejoin="round" /></>],
  'mode-single': ['#087f55', <path d="M12 6l28 18-28 18z" fill="currentColor" stroke="currentColor" strokeWidth="4" strokeLinejoin="round" />],
  'mode-options': ['#3b3350', <>{[0, 45, 90, 135, 180, 225, 270, 315].map(a => <rect key={a} x="19.5" y="2" width="9" height="11" rx="2.5" fill="currentColor" transform={`rotate(${a} 24 24)`} />)}<circle cx="24" cy="24" r="11.5" fill="none" stroke="currentColor" strokeWidth="8" /></>],
  mime: ['#2643e9', <path d="M24 3l5 14 15-3-10 11 10 11-15-3-5 14-5-14-15 3 10-11L4 14l15 3z" fill="currentColor" />],

  // The two party shelves, for the rail of shelves in the menu.
  'Party igre': ['#e0218a', <path d="M24 3l5 14 15-3-10 11 10 11-15-3-5 14-5-14-15 3 10-11L4 14l15 3z" fill="currentColor" />],
  'U parovima': ['#0a8fd6', <><circle cx="15" cy="15" r="9" fill="currentColor" /><circle cx="33" cy="15" r="9" fill="currentColor" /><path d="M2 44c0-22 26-22 26 0zM20 44c0-22 26-22 26 0z" fill="currentColor" /></>],
  'Opće znanje': ['#e5322d', <><path d="M16 17c0-11 16-11 16 0 0 7-8 6-8 14" fill="none" stroke="currentColor" strokeWidth="6" strokeLinecap="round" /><circle cx="24" cy="41" r="4" fill="currentColor" /></>],
  Geografija: ['#1f9d5f', <><circle cx="24" cy="24" r="19" fill="none" stroke="currentColor" strokeWidth="5" /><path d="M5 24h38M24 5c-9 10-9 28 0 38M24 5c9 10 9 28 0 38" fill="none" stroke="currentColor" strokeWidth="4" /></>],
  Povijest: ['#ffc21a', <path d="M10 5h28M10 43h28M13 5c0 12 9 13 11 19-2 6-11 7-11 19M35 5c0 12-9 13-11 19 2 6 11 7 11 19" fill="none" stroke="currentColor" strokeWidth="5" strokeLinecap="round" />],
  'Film i serije': ['#e8590c', <><path d="M5 20h38v22H5z" fill="currentColor" /><path d="M5 15L41 5l2 8L7 23z" fill="currentColor" /></>],
  Glazba: ['#e0218a', <><path d="M18 36V8l22-4v28" fill="none" stroke="currentColor" strokeWidth="5" strokeLinejoin="round" /><circle cx="12" cy="36" r="7" fill="currentColor" /><circle cx="34" cy="32" r="7" fill="currentColor" /></>],
  'Znanost i priroda': ['#0e9488', <><path d="M19 5h10M21 5v13L8 40c-1 2 0 4 3 4h26c3 0 4-2 3-4L27 18V5" fill="none" stroke="currentColor" strokeWidth="5" strokeLinejoin="round" /><path d="M13 34h22l4 8H9z" fill="currentColor" /></>],
  Sport: ['#0a8fd6', <><circle cx="24" cy="24" r="19" fill="none" stroke="currentColor" strokeWidth="5" /><path d="M24 14l10 7-4 12H18l-4-12z" fill="currentColor" /></>],
  Slike: ['#7a3ff2', <><rect x="5" y="8" width="38" height="32" rx="3" fill="none" stroke="currentColor" strokeWidth="5" /><path d="M9 36l11-13 8 9 5-5 7 9z" fill="currentColor" /><circle cx="33" cy="17" r="4" fill="currentColor" /></>],
  // A light bulb.
  Logika: ['#00a36c', <><path d="M24 4a14 14 0 0 0-8 25v6h16v-6a14 14 0 0 0-8-25z" fill="currentColor" /><path d="M17 41h14" stroke="currentColor" strokeWidth="5" strokeLinecap="round" /></>],
  'Internet i riječi': ['#2643e9', <path d="M9 5l28 20-13 2 8 15-6 3-8-15-9 9z" fill="currentColor" />],
}

// The quiz games' own marks, so that no two tiles in the menu carry the same one. A game that is not listed here
// (one added later) carries the mark of its category.
const MARKS: Record<string, ReactNode> = {
  'classic-quiz': ART['Opće znanje'][1],
  'history-quiz': ART['Povijest'][1],
  'bad-movie-descriptions': ART['Film i serije'][1],
  'music-quiz': ART['Glazba'][1],
  'science-quiz': ART['Znanost i priroda'][1],
  'sport-quiz': ART['Sport'][1],
  'reveal-image': ART['Slike'][1],
  'map-world': ART['Geografija'][1],
  flags: <><path d="M9 4v42" stroke="currentColor" strokeWidth="5" strokeLinecap="round" /><path d="M11 7h30l-8 10 8 10H11z" fill="currentColor" /></>,
  map: <><path d="M24 45S8 28 8 17a16 16 0 0 1 32 0c0 11-16 28-16 28z" fill="currentColor" /><circle cx="24" cy="17" r="6" fill="var(--c)" /></>,
  'higher-lower': <path d="M14 42V8M4 18L14 6l10 12M34 6v34M24 30l10 12 10-12" fill="none" stroke="currentColor" strokeWidth="6" strokeLinecap="round" strokeLinejoin="round" />,
  duel: <path d="M7 7l34 34M41 7L7 41M7 7h9M7 7v9M41 7h-9M41 7v9" fill="none" stroke="currentColor" strokeWidth="6" strokeLinecap="round" />,
  elimination: <><circle cx="24" cy="24" r="19" fill="none" stroke="currentColor" strokeWidth="5" /><path d="M15 15l18 18M33 15L15 33" stroke="currentColor" strokeWidth="6" strokeLinecap="round" /></>,
  // A ruler.
  estimate: <g transform="rotate(-45 24 24)"><rect x="1" y="15" width="46" height="18" rx="3" fill="currentColor" /><path d="M9 15v8M17 15v11M25 15v8M33 15v11M41 15v8" stroke="var(--c)" strokeWidth="3" /></g>,
  // Headphones.
  'bad-song-descriptions': <><path d="M9 30v-6a15 15 0 0 1 30 0v6" fill="none" stroke="currentColor" strokeWidth="5" /><rect x="4" y="27" width="11" height="16" rx="4" fill="currentColor" /><rect x="33" y="27" width="11" height="16" rx="4" fill="currentColor" /></>,
  // A skyline.
  capitals: <><rect x="4" y="24" width="11" height="20" fill="currentColor" /><rect x="18" y="12" width="12" height="32" fill="currentColor" /><rect x="33" y="19" width="11" height="25" fill="currentColor" /><path d="M24 12V4" stroke="currentColor" strokeWidth="4" strokeLinecap="round" /></>,
  // Lines of text, one blacked out.
  'censored-wikipedia': <><path d="M5 9h38M5 39h26" stroke="currentColor" strokeWidth="5" strokeLinecap="round" /><rect x="5" y="17" width="38" height="14" rx="2" fill="currentColor" /></>,
  // The chequered shield.
  'croatian-titles': <><path d="M7 5h34v20c0 10-8 15-17 19C15 40 7 35 7 25z" fill="none" stroke="currentColor" strokeWidth="4" strokeLinejoin="round" /><path d="M9 7h15v14H9zM24 21h15v6c0 2-1 5-2 7H24z" fill="currentColor" /></>,
  'emoji-rebus': <><circle cx="24" cy="24" r="20" fill="currentColor" /><circle cx="17" cy="19" r="3.5" fill="var(--c)" /><circle cx="31" cy="19" r="3.5" fill="var(--c)" /><path d="M14 28q10 11 20 0" fill="none" stroke="var(--c)" strokeWidth="4" strokeLinecap="round" /></>,
  // Quotation marks.
  'finish-slogan': <><circle cx="13" cy="19" r="9" fill="currentColor" /><path d="M4 19c0 12 5 19 14 22l-2-17z" fill="currentColor" /><circle cx="35" cy="19" r="9" fill="currentColor" /><path d="M26 19c0 12 5 19 14 22l-2-17z" fill="currentColor" /></>,
  // Peaks.
  'geo-higher-lower': <path d="M2 42L17 10l8 15 6-9 15 26z" fill="currentColor" stroke="currentColor" strokeWidth="2" strokeLinejoin="round" />,
  // A compass.
  'geo-order': <><circle cx="24" cy="24" r="19" fill="none" stroke="currentColor" strokeWidth="5" /><path d="M31 17l-4 12-10 2 4-12z" fill="currentColor" /></>,
  // A magnifying glass.
  'google-autocomplete': <><circle cx="20" cy="20" r="13" fill="none" stroke="currentColor" strokeWidth="6" /><path d="M30 30l13 13" stroke="currentColor" strokeWidth="7" strokeLinecap="round" /></>,
  // A calendar.
  'guess-year': <><rect x="5" y="9" width="38" height="34" rx="5" fill="none" stroke="currentColor" strokeWidth="5" /><path d="M5 12h38v10H5z" fill="currentColor" /><path d="M15 4v8M33 4v8" stroke="currentColor" strokeWidth="5" strokeLinecap="round" /><rect x="12" y="28" width="8" height="8" fill="currentColor" /></>,
  // A temple.
  'history-myths': <><path d="M24 3L4 14h40z" fill="currentColor" /><path d="M11 18v19M24 18v19M37 18v19" stroke="currentColor" strokeWidth="6" /><rect x="4" y="38" width="40" height="6" fill="currentColor" /></>,
  // A clock.
  'history-order': <><circle cx="24" cy="24" r="19" fill="none" stroke="currentColor" strokeWidth="5" /><path d="M24 12v12l9 6" fill="none" stroke="currentColor" strokeWidth="5" strokeLinecap="round" strokeLinejoin="round" /></>,
  list: <><circle cx="8" cy="10" r="4" fill="currentColor" /><circle cx="8" cy="24" r="4" fill="currentColor" /><circle cx="8" cy="38" r="4" fill="currentColor" /><path d="M19 10h24M19 24h24M19 38h24" stroke="currentColor" strokeWidth="6" strokeLinecap="round" /></>,
  // A speech bubble that trails off.
  'meme-finish': <><path d="M5 7h38v26H22l-10 9v-9H5z" fill="none" stroke="currentColor" strokeWidth="5" strokeLinejoin="round" /><circle cx="15" cy="20" r="3" fill="currentColor" /><circle cx="24" cy="20" r="3" fill="currentColor" /><circle cx="33" cy="20" r="3" fill="currentColor" /></>,
  // A film camera.
  'meme-which-film': <><circle cx="11" cy="11" r="7" fill="currentColor" /><circle cx="26" cy="11" r="7" fill="currentColor" /><rect x="3" y="20" width="29" height="22" rx="4" fill="currentColor" /><path d="M32 30l13-8v18z" fill="currentColor" /></>,
  'one-star-review': <path d="M24 3l6.5 13.5 14.5 2-10.5 10.3L37 43.5l-13-7-13 7 2.5-14.7L3 18.5l14.5-2z" fill="currentColor" />,
  // A dotted border.
  outlines: <path d="M13 9l16-5 13 11-3 17-14 11-16-8-4-15z" fill="none" stroke="currentColor" strokeWidth="5" strokeDasharray="7 5" strokeLinejoin="round" />,
  // A poster with its title missing.
  'poster-no-title': <><rect x="8" y="3" width="32" height="42" rx="3" fill="currentColor" /><circle cx="24" cy="18" r="8" fill="var(--c)" /><rect x="14" y="33" width="20" height="6" fill="var(--c)" /></>,
  // A newspaper.
  'real-or-fake-news': <><rect x="5" y="6" width="38" height="36" rx="3" fill="none" stroke="currentColor" strokeWidth="5" /><rect x="11" y="12" width="26" height="8" fill="currentColor" /><rect x="11" y="25" width="10" height="11" fill="currentColor" /><path d="M26 27h11M26 34h11" stroke="currentColor" strokeWidth="4" /></>,
  // An atom.
  'science-estimate': <><ellipse cx="24" cy="24" rx="21" ry="8" fill="none" stroke="currentColor" strokeWidth="4" transform="rotate(45 24 24)" /><ellipse cx="24" cy="24" rx="21" ry="8" fill="none" stroke="currentColor" strokeWidth="4" transform="rotate(-45 24 24)" /><circle cx="24" cy="24" r="5" fill="currentColor" /></>,
  // A thermometer.
  'science-higher-lower': <><path d="M24 6v24" stroke="currentColor" strokeWidth="11" strokeLinecap="round" /><circle cx="24" cy="36" r="10" fill="currentColor" /><path d="M24 14v20" stroke="var(--c)" strokeWidth="4" strokeLinecap="round" /><circle cx="24" cy="36" r="5" fill="var(--c)" /></>,
  // Bars from the shortest to the tallest.
  'science-order': <><rect x="5" y="28" width="10" height="16" rx="2" fill="currentColor" /><rect x="19" y="17" width="10" height="27" rx="2" fill="currentColor" /><rect x="33" y="5" width="10" height="39" rx="2" fill="currentColor" /></>,
  order: <><rect x="5" y="28" width="10" height="16" rx="2" fill="currentColor" /><rect x="19" y="17" width="10" height="27" rx="2" fill="currentColor" /><rect x="33" y="5" width="10" height="39" rx="2" fill="currentColor" /></>,
  // A record.
  'song-year': <><circle cx="24" cy="24" r="21" fill="currentColor" /><circle cx="24" cy="24" r="8" fill="var(--c)" /><circle cx="24" cy="24" r="2.5" fill="currentColor" /><path d="M10 24a14 14 0 0 1 14-14" fill="none" stroke="var(--c)" strokeWidth="2.5" strokeLinecap="round" /></>,
  // A medal.
  'sport-list': <><path d="M13 3l11 17L35 3" fill="none" stroke="currentColor" strokeWidth="6" strokeLinejoin="round" /><circle cx="24" cy="33" r="12" fill="currentColor" /></>,
  // A cup.
  'sport-year': <><path d="M13 5h22v12a11 11 0 0 1-22 0z" fill="currentColor" /><path d="M13 9H6c0 8 4 12 10 13M35 9h7c0 8-4 12-10 13" fill="none" stroke="currentColor" strokeWidth="4" /><path d="M24 27v9" stroke="currentColor" strokeWidth="6" /><rect x="13" y="36" width="22" height="7" rx="2" fill="currentColor" /></>,
  'true-false': <path d="M3 25l7 8 12-16M29 14l15 16M44 14L29 30" fill="none" stroke="currentColor" strokeWidth="6" strokeLinecap="round" strokeLinejoin="round" />,
  // Somebody saying something.
  'who-said-it': <><circle cx="15" cy="17" r="9" fill="currentColor" /><path d="M1 44c0-17 28-17 28 0z" fill="currentColor" /><path d="M29 4h16v13h-7l-6 5v-5h-3z" fill="currentColor" /></>,
  // An easel.
  'draw-best': <><rect x="7" y="4" width="34" height="25" rx="3" fill="currentColor" /><path d="M16 29l-6 15M32 29l6 15M24 29v11" stroke="currentColor" strokeWidth="5" strokeLinecap="round" /><path d="M13 22l7-9 6 6 4-4 6 7z" fill="var(--c)" /></>,
  // A podium.
  'rank-us': <><rect x="3" y="25" width="13" height="19" fill="currentColor" /><rect x="17.5" y="12" width="13" height="32" fill="currentColor" /><rect x="32" y="31" width="13" height="13" fill="currentColor" /><circle cx="24" cy="5" r="4" fill="currentColor" /></>,
  // A letter on a card.
  letter: <><rect x="6" y="5" width="36" height="38" rx="6" fill="none" stroke="currentColor" strokeWidth="5" /><path d="M16 35l8-22 8 22M19 28h10" fill="none" stroke="currentColor" strokeWidth="5" strokeLinecap="round" strokeLinejoin="round" /></>,
  // One line through the dots.
  path: <><path d="M9 9h30v15H9v15h30" fill="none" stroke="currentColor" strokeWidth="6" strokeLinecap="round" strokeLinejoin="round" /><circle cx="9" cy="9" r="6" fill="currentColor" /><circle cx="39" cy="39" r="6" fill="currentColor" /></>,
  // Steps that grow.
  sequence: <><circle cx="8" cy="36" r="4" fill="currentColor" /><circle cx="19" cy="30" r="5" fill="currentColor" /><circle cx="32" cy="21" r="7" fill="currentColor" /><path d="M41 4v10M36 9h10" stroke="currentColor" strokeWidth="4" strokeLinecap="round" /></>,
  // Plus, minus, times, equals.
  'quick-math': <path d="M5 13h14M12 6v14M29 13h14M7 29l10 10M17 29L7 39M29 30h14M29 38h14" fill="none" stroke="currentColor" strokeWidth="5" strokeLinecap="round" />,
  // Letters swapping places.
  anagram: <><rect x="4" y="6" width="17" height="17" rx="4" fill="currentColor" /><rect x="27" y="25" width="17" height="17" rx="4" fill="currentColor" /><path d="M27 10h10v8M21 38H11v-8" fill="none" stroke="currentColor" strokeWidth="4" strokeLinecap="round" strokeLinejoin="round" /><path d="M33 15l4 4 4-4M15 33l-4-4-4 4" fill="none" stroke="currentColor" strokeWidth="4" strokeLinecap="round" strokeLinejoin="round" /></>,
  // A target with a question.
  'did-i-win': <><circle cx="24" cy="24" r="19" fill="none" stroke="currentColor" strokeWidth="5" /><circle cx="24" cy="24" r="9" fill="none" stroke="currentColor" strokeWidth="5" /><circle cx="24" cy="24" r="2.5" fill="currentColor" /></>,
  // A target and an arrow that missed it.
  'worst-guess': <><circle cx="15" cy="30" r="12" fill="none" stroke="currentColor" strokeWidth="5" /><circle cx="15" cy="30" r="3" fill="currentColor" /><path d="M30 18L44 4M36 4h8v8" fill="none" stroke="currentColor" strokeWidth="5" strokeLinecap="round" strokeLinejoin="round" /></>,
  // Things joined to one point.
  clues: <><path d="M24 24L8 9M24 24l16-15M24 24L8 40M24 24l16 16" fill="none" stroke="currentColor" strokeWidth="4" strokeLinecap="round" /><circle cx="24" cy="24" r="8" fill="currentColor" /><circle cx="8" cy="9" r="5" fill="currentColor" /><circle cx="40" cy="9" r="5" fill="currentColor" /><circle cx="8" cy="40" r="5" fill="currentColor" /><circle cx="40" cy="40" r="5" fill="currentColor" /></>,
  // Letter tiles.
  words: <><rect x="3" y="14" width="13" height="20" rx="3" fill="currentColor" /><rect x="18" y="8" width="13" height="20" rx="3" fill="currentColor" /><rect x="33" y="16" width="13" height="20" rx="3" fill="currentColor" /><path d="M6 42h36" stroke="currentColor" strokeWidth="4" strokeLinecap="round" /></>,
  // Four pads, one lit.
  memory: <><rect x="5" y="5" width="17" height="17" rx="5" fill="currentColor" /><rect x="26" y="5" width="17" height="17" rx="5" fill="none" stroke="currentColor" strokeWidth="4" /><rect x="5" y="26" width="17" height="17" rx="5" fill="none" stroke="currentColor" strokeWidth="4" /><rect x="26" y="26" width="17" height="17" rx="5" fill="none" stroke="currentColor" strokeWidth="4" /></>,
  // A microphone.
  // A star: the mini-games between the games.
  mini: <path d="M24 3l6.5 13.5 14.5 2-10.5 10.3L37 43.5l-13-7-13 7 2.5-14.7L3 18.5l14.5-2z" fill="currentColor" />,
  // A camera.
  photo: <><path d="M4 14h9l4-6h14l4 6h9v27H4z" fill="currentColor" /><circle cx="24" cy="27" r="8" fill="var(--c)" /></>,
  'who-sings': <><rect x="16" y="3" width="16" height="25" rx="8" fill="currentColor" /><path d="M9 22a15 15 0 0 0 30 0M24 37v8M15 45h18" fill="none" stroke="currentColor" strokeWidth="5" strokeLinecap="round" /></>,
}

/** Which mark a game carries: its own, or its category's. */
function markOf(id: string, group: string): ReactNode {
  return ART[id]?.[1] ?? MARKS[id] ?? (ART[group] ?? ART.quiz)[1]
}

// Every game in the box, in a fixed order: a game's place in this list decides its colour and how its character looks,
// so no two characters are the same. A game that is not listed yet gets its looks from its name.
const GAMES = [
  'classic-quiz', 'bluff', 'flags', 'bad-movie-descriptions', 'music-quiz', 'science-quiz', 'sport-quiz', 'history-quiz',
  'draw', 'map-world', 'impostor', 'who-sings', 'estimate', 'meme-caption', 'explain', 'true-false',
  'herd', 'capitals', 'emoji-rebus', 'guess-year', 'mime', 'higher-lower', 'two-truths', 'outlines',
  'who-of-us', 'croatian-titles', 'song-year', 'science-estimate', 'whose-answer', 'duel', 'map', 'who-said-it',
  'describe-badly', 'elimination', 'geo-order', 'bad-song-descriptions', 'history-myths', 'science-order', 'sport-list', 'list',
  'reveal-image', 'geo-higher-lower', 'history-order', 'science-higher-lower', 'sport-year', 'poster-no-title', 'meme-finish', 'meme-which-film',
  'censored-wikipedia', 'finish-slogan', 'google-autocomplete', 'one-star-review', 'real-or-fake-news',
  'would-you-rather', 'never-have-i', 'wavelength', 'codes',
  'draw-best', 'rank-us', 'finale',
  'clues', 'words', 'memory', 'letter', 'path', 'sequence', 'quick-math', 'anagram', 'did-i-win', 'worst-guess', 'order',
  'photo', 'mini',
]
const PALETTE = ['#e5322d', '#7a3ff2', '#0a8fd6', '#e8590c', '#00a36c', '#e0218a', '#ffc21a', '#2643e9', '#0e9488', '#8b5a2b', '#ff3d5a', '#3b3350']
const LIGHT = ['#ffc21a'] // light enough that what sits on it is ink rather than white

type Look = { color: string; ink: boolean; body: number; eyes: number; hat: number; mark: ReactNode }

/** How a game looks everywhere: its colour and mark on tiles, and the body, eyes and headgear of its character. */
const SHELVES: Record<string, string> = {
  'General knowledge': 'Opće znanje', Geography: 'Geografija', History: 'Povijest', 'Film & TV': 'Film i serije', Music: 'Glazba',
  'Science & nature': 'Znanost i priroda', Pictures: 'Slike', Logic: 'Logika', 'Internet & words': 'Internet i riječi',
}

export function art(id: string, group = ''): Look {
  id = SHELVES[id] ?? id
  group = SHELVES[group] ?? group
  const listed = GAMES.indexOf(id)
  const i = listed >= 0 ? listed : [...id].reduce((sum, ch) => sum * 31 + ch.charCodeAt(0), 7) % 997
  const row = Math.floor(i / 8)
  const color = ART[id]?.[0] ?? PALETTE[i % PALETTE.length]
  return { color, ink: LIGHT.includes(color), body: i % 8, eyes: (i * 3 + row) % 4, hat: (i * 5 + row) % 8, mark: markOf(id, group) }
}

/** Inline style that hands a game's colour (--c) and what goes on it (--on) to a tile, a badge or the character. */
export const tint = (id: string, group = '') => {
  const { color, ink } = art(id, group)
  return { '--c': color, '--on': ink ? '#17130f' : '#fff', '--drop': ink ? '#fff8' : undefined } as CSSProperties
}

export function Mark({ of, group }: { of: string; group?: string }) {
  return (
    <svg className="mark" viewBox="0 0 48 48" aria-hidden>
      {art(of, group).mark}
    </svg>
  )
}

const INK = '#17130f'
// Eight bodies in a 200 x 200 box; the top is left free for headgear.
const BODIES = [
  'M100 40c44 0 72 30 72 74s-26 70-72 70-72-26-72-70 28-74 72-74z',
  'M54 42h92a26 26 0 0 1 26 26v90a26 26 0 0 1-26 26H54a26 26 0 0 1-26-26V68a26 26 0 0 1 26-26z',
  'M28 184v-72a72 72 0 0 1 144 0v72l-24-16-24 16-24-16-24 16-24-16z',
  'M100 36c36 0 60 42 60 86s-24 62-60 62-60-18-60-62 24-86 60-86z',
  'M30 110c0-42 32-68 70-68s70 26 70 68c6 42-24 74-70 74s-76-32-70-74z',
  'M100 38c10 0 18 6 24 16l48 94c10 20-4 36-24 36H52c-20 0-34-16-24-36l48-94c6-10 14-16 24-16z',
  'M100 40l60 32v70l-60 42-60-42V72z',
  'M58 184a40 40 0 0 1-14-76 46 46 0 0 1 88-22 40 40 0 0 1 28 74c-6 14-18 24-34 24z',
]
// Eyes: centre x, centre y, radius of the white. The pupil is drawn inside and wanders.
const EYES: [number, number, number][][] = [
  [[78, 100, 16], [122, 100, 16]],
  [[84, 102, 11], [116, 102, 11]],
  [[100, 100, 24]],
  [[76, 98, 18], [124, 104, 12]],
]
// Headgear, drawn over the top of the body.
const HATS: ReactNode[] = [
  null,
  <><path d="M62 52c8-26 68-26 76 0z" fill={INK} /><path d="M58 54h100" stroke={INK} strokeWidth="9" strokeLinecap="round" /></>,
  <><path d="M100 44V20" stroke={INK} strokeWidth="6" strokeLinecap="round" /><circle cx="100" cy="14" r="10" fill="#f7b500" stroke={INK} strokeWidth="5" /></>,
  <><path d="M72 46h56l-6-34H78z" fill={INK} /><path d="M58 46h84" stroke={INK} strokeWidth="9" strokeLinecap="round" /><path d="M77 34h46" stroke="#f7b500" strokeWidth="6" /></>,
  <path d="M84 46c-6-18 4-30 10-34 0 10 6 12 8 20 4-10 12-14 18-14-4 10 2 18-6 28z" fill={INK} />,
  <><path d="M62 60L54 24l24 22z" fill={INK} /><path d="M138 60l8-36-24 22z" fill={INK} /></>,
  <><path d="M70 30l30 14 30-14v26l-30-12-30 12z" fill="#f7b500" stroke={INK} strokeWidth="5" strokeLinejoin="round" /><circle cx="100" cy="44" r="7" fill={INK} /></>,
  <><ellipse cx="96" cy="42" rx="40" ry="14" fill={INK} /><path d="M118 32l14-14" stroke={INK} strokeWidth="6" strokeLinecap="round" /></>,
]

/**
 * The character of a game. Every game has its own: one of eight bodies, four sets of eyes and eight kinds of headgear,
 * in the game's colour, holding a sign with the game's mark. It looks around while the clock runs, gets nervous in
 * the last seconds and laughs when the answer is revealed.
 */
export function Buddy({ of, group, mood }: { of: string; group?: string; mood?: 'low' | 'reveal' }) {
  const { body, eyes, hat, mark } = art(of, group)
  return <Figure className={`buddy ${mood ?? ''}`} style={tint(of, group)} body={body} eyes={eyes} hat={hat} sign={mark} />
}

export const AVATARS = 12

/** A player's face: the same parts as the game characters, in the player's own colour and without a sign. */
export function Face({ avatar, color, photo }: { avatar: number; color: string; photo?: string | null }) {
  // The player's own picture, in a ring of their colour.
  if (photo) return <img className="buddy face photo" style={{ '--c': color } as CSSProperties} src={photo} alt="" />
  return (
    <Figure
      className="buddy face"
      style={{ '--c': color } as CSSProperties}
      body={avatar % 8}
      eyes={(avatar * 3 + 1) % 4}
      hat={(avatar * 5 + 2 + Math.floor(avatar / 8) * 3) % 8}
    />
  )
}

function Figure({ className, style, body, eyes, hat, sign }: { className: string; style: CSSProperties; body: number; eyes: number; hat: number; sign?: ReactNode }) {
  return (
    <svg className={className} style={style} viewBox="0 0 200 200" aria-hidden>
      <path className="skin" d={BODIES[body]} strokeLinejoin="round" />
      {HATS[hat]}
      {EYES[eyes].map(([x, y, r], i) => (
        <g key={i}>
          <circle cx={x} cy={y} r={r} fill="#fff" />
          <circle className="pupil" cx={x} cy={y} r={r * 0.45} fill={INK} />
          <path className="brow" d={`M${x - r} ${y - r - 6}l${r * 2} ${i ? -8 : 8}`} stroke={INK} strokeWidth="6" strokeLinecap="round" />
        </g>
      ))}
      <path className="m-calm" d="M86 138q14 12 28 0" fill="none" stroke={INK} strokeWidth="6" strokeLinecap="round" />
      <circle className="m-low" cx="100" cy="142" r="9" fill={INK} />
      <path className="m-win" d="M76 132q24 34 48 0z" fill={INK} />
      {/* The sign a game's character holds up: the game's mark. */}
      {sign && (
        <g className="sign" transform="translate(138 8)">
          <rect x="0" y="0" width="58" height="58" rx="14" fill={INK} stroke="#fff" strokeWidth="5" />
          <svg x="11" y="11" width="36" height="36" viewBox="0 0 48 48" color="#fff">
            {sign}
          </svg>
        </g>
      )}
    </svg>
  )
}

/** The winner's crown on the final table. */
export function Crown() {
  return (
    <svg className="crown" viewBox="0 0 64 44" aria-label="pobjednik">
      <path d="M4 40L2 10l16 14L32 2l14 22 16-14-2 30z" fill="#f7b500" stroke={INK} strokeWidth="4" strokeLinejoin="round" />
      <circle cx="32" cy="30" r="4" fill={INK} />
    </svg>
  )
}
