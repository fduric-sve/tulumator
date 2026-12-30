import type { ReactNode } from 'react'

/*
 * Everything here is drawn in a 200 x 200 box, inside a group that already carries the ink outline (see Drawing in art.tsx),
 * so a shape only says what it is filled with, and a detail without an outline says stroke="none".
 */
const INK = '#17130f'
const RED = '#e5322d'
const YELLOW = '#ffd23f'
const BLUE = '#3aa7e8'
const GREEN = '#58c552'
const CREAM = '#fff3d6'
const STEEL = '#d7dde8'
const WOOD = '#d08a45'
const ORANGE = '#ff9a3d'
const PINK = '#ff7ac6'
const DARK = '#4a3f63'

const T = ({ x, y, size, fill = INK, children }: { x: number; y: number; size: number; fill?: string; children: string }) => (
  <text x={x} y={y} fontSize={size} fill={fill} stroke="none" textAnchor="middle" fontFamily="Rubik, sans-serif" fontWeight="900">
    {children}
  </text>
)

/** What a game is about, as one object: it stands on the game's tile, in its intro and over its questions. */
export const OBJECTS: Record<string, ReactNode> = {
  // Letter tiles that changed places.
  anagram: <><g transform="rotate(-14 58 126)"><rect x="18" y="86" width="76" height="80" rx="12" fill={CREAM} /><T x={56} y={146} size={58}>B</T></g><g transform="rotate(12 142 122)"><rect x="106" y="84" width="76" height="80" rx="12" fill={YELLOW} /><T x={144} y={144} size={58}>C</T></g><g transform="rotate(-5 100 54)"><rect x="62" y="12" width="76" height="80" rx="12" fill={ORANGE} /><T x={100} y={72} size={58}>A</T></g></>,
  // A clapperboard.
  'bad-movie-descriptions': <><rect x="22" y="78" width="156" height="104" rx="12" fill={DARK} /><path d="M22 78h156v26H22z" fill="#fff" /><path d="M52 78l-16 26M90 78l-16 26M128 78l-16 26M166 78l-16 26" strokeWidth="13" /><g transform="rotate(-14 24 74)"><path d="M22 46h156v28H22z" fill="#fff" /><path d="M42 46l16 28M80 46l16 28M118 46l16 28M154 46l16 28" strokeWidth="13" /></g><path d="M44 128h70M44 152h44" stroke="#fff" strokeWidth="9" /></>,
  // A cassette with the tape out.
  'bad-song-descriptions': <><path d="M66 158c-6 34 34 34 40 14s34-14 28 14" stroke={WOOD} strokeWidth="7" /><rect x="16" y="42" width="168" height="116" rx="16" fill={YELLOW} /><rect x="36" y="60" width="128" height="62" rx="10" fill={CREAM} /><path d="M36 74h128" stroke={RED} strokeWidth="10" /><circle cx="68" cy="98" r="15" fill="#fff" /><circle cx="132" cy="98" r="15" fill="#fff" /><path d="M54 158l8-20h76l8 20" fill={ORANGE} /></>,
  // Two cards.
  bluff: <><g transform="rotate(-16 70 110)"><rect x="24" y="36" width="96" height="136" rx="14" fill="#fff" /><path d="M72 74c-8-16-32-10-30 8 2 16 20 26 30 38 10-12 28-22 30-38 2-18-22-24-30-8z" fill={RED} stroke="none" /></g><g transform="rotate(12 130 110)"><rect x="82" y="40" width="96" height="136" rx="14" fill={CREAM} /><path d="M130 72c-12 18-34 24-34 42 0 16 18 20 28 10l-6 20h24l-6-20c10 10 28 6 28-10 0-18-22-24-34-42z" fill={INK} stroke="none" /></g></>,
  // A globe with a pin in it.
  capitals: <><path d="M60 188h80M100 186v-18" strokeWidth="13" /><circle cx="100" cy="94" r="74" fill={BLUE} /><path d="M44 62q20-34 50-32 10 14-8 24t-6 26q-16 14-36-18zM118 84q30-14 50 4 4 34-20 56-14-2-14-22t-16-38zM62 126q18-4 26 12t-6 26q-20-8-20-38z" fill={GREEN} stroke="none" /><circle cx="100" cy="94" r="74" /><path d="M128 74a24 24 0 0 0-48 0c0 20 24 42 24 42s24-22 24-42z" fill={RED} strokeWidth="7" /><circle cx="104" cy="74" r="8" fill="#fff" stroke="none" /></>,
  // A page with lines blacked out.
  'censored-wikipedia': <><path d="M36 14h94l34 34v138H36z" fill="#fff" /><path d="M130 14v34h34z" fill={STEEL} /><path d="M58 74h50M58 128h30M58 156h66" stroke="#9aa3b5" strokeWidth="9" /><path d="M60 101h82M112 128h30" strokeWidth="19" strokeLinecap="butt" /></>,
  'classic-quiz': <><path d="M52 68c0-68 100-66 100-4 0 40-40 40-40 68" strokeWidth="50" /><path d="M52 68c0-68 100-66 100-4 0 40-40 40-40 68" stroke={YELLOW} strokeWidth="33" /><circle cx="112" cy="172" r="21" fill={YELLOW} /></>,
  // Two links of a chain.
  clues: <g transform="rotate(-38 100 100)"><rect x="8" y="66" width="106" height="68" rx="34" strokeWidth="32" /><rect x="8" y="66" width="106" height="68" rx="34" stroke={YELLOW} strokeWidth="16" /><rect x="86" y="66" width="106" height="68" rx="34" strokeWidth="32" /><rect x="86" y="66" width="106" height="68" rx="34" stroke={BLUE} strokeWidth="16" /><path d="M80 134h20" strokeWidth="32" strokeLinecap="butt" /><path d="M76 134h28" stroke={YELLOW} strokeWidth="16" strokeLinecap="butt" /></g>,
  // A key.
  codes: <g transform="rotate(42 100 100)"><path d="M88 96h24v92H88zM112 134h26v18h-26zM112 164h20v18h-20z" fill={YELLOW} /><circle cx="100" cy="54" r="48" fill={YELLOW} /><circle cx="100" cy="46" r="18" fill={ORANGE} /></g>,
  // A cinema ticket.
  'croatian-titles': <g transform="rotate(-14 100 100)"><path d="M10 54h180v28a18 18 0 0 0 0 36v28H10v-28a18 18 0 0 0 0-36z" fill={YELLOW} /><path d="M136 60v80" strokeWidth="6" strokeDasharray="4 14" /><path d="M74 72l9 18 20 3-14 14 3 20-18-9-18 9 3-20-14-14 20-3z" fill={RED} strokeWidth="6" /></g>,
  // A reel of film.
  'describe-badly': <><path d="M100 176h86" strokeWidth="22" /><path d="M100 176h86" stroke={DARK} strokeWidth="8" /><circle cx="96" cy="98" r="80" fill={STEEL} />{[0, 72, 144, 216, 288].map(a => <circle key={a} cx="96" cy="52" r="18" fill={DARK} strokeWidth="6" transform={`rotate(${a} 96 98)`} />)}<circle cx="96" cy="98" r="9" fill={INK} /></>,
  // A target with a dart in it.
  'did-i-win': <><circle cx="90" cy="110" r="78" fill="#fff" /><circle cx="90" cy="110" r="54" fill={RED} /><circle cx="90" cy="110" r="29" fill="#fff" /><circle cx="90" cy="110" r="8" fill={INK} /><path d="M92 108l62-62" strokeWidth="10" /><path d="M148 52V24l24-20 4 20 20 4-20 24z" fill={YELLOW} /></>,
  // A pencil.
  'draw-best': <g transform="rotate(28 100 100)"><path d="M66 24q34-20 68 0v22H66z" fill={PINK} /><path d="M66 46h68v92H66z" fill={YELLOW} /><path d="M66 42h68v16H66z" fill={STEEL} /><path d="M66 138h68l-34 58z" fill="#ffe2b0" /><path d="M89 178h22l-11 18z" fill={INK} /><path d="M88 66v64M112 66v64" stroke="#d98e00" strokeWidth="5" /></g>,
  // A palette and a brush.
  draw: <><path d="M96 44c54 0 88 28 88 66 0 26-22 32-42 28-18-4-26 8-20 22 6 16-6 28-28 28-48 0-82-32-82-72s34-72 84-72z" fill={WOOD} /><circle cx="52" cy="94" r="14" fill={RED} strokeWidth="6" /><circle cx="94" cy="74" r="14" fill={YELLOW} strokeWidth="6" /><circle cx="140" cy="92" r="14" fill={BLUE} strokeWidth="6" /><circle cx="50" cy="136" r="14" fill="#fff" strokeWidth="6" /><path d="M90 136l64-94" strokeWidth="22" /><path d="M90 136l64-94" stroke={PINK} strokeWidth="8" /><path d="M150 50l14-42q26 14 8 54z" fill={CREAM} /></>,
  // Crossed swords.
  duel: <>{[1, -1].map(s => <g key={s} transform={`matrix(${s} 0 0 1 ${s > 0 ? 0 : 200} 0) rotate(45 100 100)`}><path d="M86 128V20l14-24 14 24v108z" fill={STEEL} /><path d="M100 20v96" stroke="#9aa3b5" strokeWidth="5" /><path d="M66 128h68v16H66z" fill={YELLOW} /><path d="M90 144h20v40H90z" fill={s > 0 ? RED : BLUE} /><circle cx="100" cy="192" r="11" fill={YELLOW} /></g>)}</>,
  // A bomb.
  elimination: <><path d="M128 52c8-30 34-34 44-18" strokeWidth="18" /><path d="M128 52c8-30 34-34 44-18" stroke={CREAM} strokeWidth="6" /><path d="M176 4l5 18 18-4-12 15 12 14-18-2-7 17-8-16-18 2 11-14-10-15 19 3z" fill={YELLOW} strokeWidth="6" /><circle cx="88" cy="118" r="70" fill={DARK} /><path d="M106 40l36 24-14 22-38-24z" fill={STEEL} /><path d="M42 112q4-28 28-36" stroke="#fff" strokeWidth="11" /></>,
  // A piece of a puzzle.
  'emoji-rebus': <path d="M28 62h44c-14-20-4-44 18-44s32 24 18 44h44v44c20-14 42-4 42 18s-22 32-42 18v46h-46c14-20 4-40-16-40s-30 20-16 40H28z" fill={BLUE} />,
  // A jar of sweets: how many?
  estimate: <><path d="M44 60h112q18 12 18 34v72q0 22-22 22H48q-22 0-22-22V94q0-22 18-34z" fill="#e6f6fb" /><g strokeWidth="6"><circle cx="56" cy="164" r="17" fill={YELLOW} /><circle cx="92" cy="166" r="17" fill={BLUE} /><circle cx="130" cy="164" r="17" fill={PINK} /><circle cx="74" cy="136" r="17" fill={GREEN} /><circle cx="112" cy="136" r="17" fill={ORANGE} /><circle cx="146" cy="134" r="16" fill={YELLOW} /><circle cx="94" cy="108" r="17" fill={PINK} /></g><rect x="38" y="24" width="124" height="36" rx="10" fill={YELLOW} /><path d="M44 92v26" stroke="#fff" strokeWidth="9" /></>,
  // A megaphone.
  explain: <g transform="rotate(-14 100 100)"><path d="M58 128l14 56h28l-10-52z" fill={DARK} /><path d="M22 74h50l78-46v138l-78-34H22q-12-2-12-14V88q0-12 12-14z" fill={YELLOW} /><path d="M72 74v58" /><ellipse cx="150" cy="97" rx="18" ry="69" fill={ORANGE} /><path d="M184 70l12-8M188 98h12M184 126l12 8" strokeWidth="9" /></g>,
  // A stopwatch.
  finale: <><path d="M84 8h32v28H84zM146 40l16-16 18 18-16 16z" fill={YELLOW} /><circle cx="100" cy="112" r="78" fill={YELLOW} /><circle cx="100" cy="112" r="56" fill="#fff" /><path d="M100 112V56a56 56 0 0 1 48 84z" fill={RED} strokeWidth="6" /><path d="M100 112V70" strokeWidth="10" /><circle cx="100" cy="112" r="8" fill={INK} /></>,
  flags: <><path d="M42 16v172" strokeWidth="20" /><path d="M42 16v172" stroke={WOOD} strokeWidth="6" /><path d="M50 26q36-20 70 0t66 0v88q-32 20-66 0t-70 0z" fill="#fff" /><path d="M50 26q36-20 70 0t66 0v29q-32 20-66 0t-70 0z" fill={RED} stroke="none" /><path d="M50 85q36-20 70 0t66 0v29q-32 20-66 0t-70 0z" fill="#2a5fc4" stroke="none" /><path d="M50 26q36-20 70 0t66 0v88q-32 20-66 0t-70 0z" /><path d="M99 46h36v34q-18 18-36 0z" fill="#fff" strokeWidth="5" /><path d="M99 46h12v12H99zM123 46h12v12h-12zM111 58h12v12h-12zM99 70h12v13q-7-1-12-4zM123 70h12v10q-5 3-12 4z" fill={RED} stroke="none" /></>,
  // A calendar.
  'guess-year': <><rect x="22" y="30" width="156" height="154" rx="18" fill="#fff" /><path d="M22 76V48q0-18 18-18h120q18 0 18 18v28z" fill={RED} /><path d="M62 14v34M138 14v34" strokeWidth="18" /><path d="M62 14v34M138 14v34" stroke={STEEL} strokeWidth="6" /><T x={100} y={152} size={62}>19?</T></>,
  // A brain.
  herd: <><path d="M96 30c-16-18-46-10-48 12-22 2-32 26-20 42-16 16-10 42 10 48 2 26 34 38 58 22zM104 30c16-18 46-10 48 12 22 2 32 26 20 42 16 16 10 42-10 48-2 26-34 38-58 22z" fill={PINK} /><path d="M74 58q-20 0-18 20M52 104q22-4 26 16M126 58q20 0 18 20M148 104q-22-4-26 16" strokeWidth="7" /><path d="M88 160h24v26H88z" fill={PINK} /></>,
  // Up and down.
  'higher-lower': <><path d="M60 16l48 58H82v86H38V74H12z" fill={GREEN} /><path d="M140 188l-48-58h26V44h44v86h26z" fill={RED} /></>,
  // A spy's hat and glasses.
  impostor: <><path d="M46 94l12-62q6-18 26-10 16 8 32 0 20-8 26 10l12 62z" fill={WOOD} /><path d="M50 78h100l4 20H46z" fill={RED} /><path d="M10 104q0-14 18-14h144q18 0 18 14 0 16-90 16t-90-16z" fill={WOOD} /><circle cx="60" cy="156" r="27" fill="#fff" /><circle cx="140" cy="156" r="27" fill="#fff" /><path d="M86 150q14-10 28 0" /><path d="M46 156q2-12 12-14M126 156q2-12 12-14" stroke={BLUE} strokeWidth="7" /></>,
  // A toy block.
  letter: <><path d="M14 62l88-40 84 34-86 42z" fill={YELLOW} /><path d="M14 62l86 36v92l-86-40z" fill={BLUE} /><path d="M186 56l-86 42v92l86-46z" fill={GREEN} /><g transform="matrix(.92 .39 0 1 57 128)"><T x={0} y={24} size={66} fill="#fff">A</T></g><g transform="matrix(.9 -.46 0 1 143 122)"><T x={0} y={24} size={66} fill="#fff">B</T></g></>,
  // A clipboard.
  list: <><rect x="30" y="28" width="140" height="162" rx="16" fill={WOOD} /><path d="M46 46h108v128H46z" fill="#fff" /><path d="M72 18h56v34H72z" fill={STEEL} /><path d="M60 82l8 8 14-16M60 114l8 8 14-16M60 146l8 8 14-16" stroke="#2f9d3a" strokeWidth="9" /><path d="M100 84h38M100 116h38M100 148h24" strokeWidth="9" /></>,
  // A folded map.
  map: <><path d="M12 52l56-24 64 24 56-24v126l-56 24-64-24-56 24z" fill="#bfe8a8" /><path d="M68 28l64 24v126l-64-24z" fill="#8fd3f4" /><path d="M30 142q20-34 50-24t44-10" stroke={CREAM} strokeWidth="9" strokeDasharray="12 14" /><path d="M172 58a30 30 0 0 0-60 0c0 26 30 54 30 54s30-28 30-54z" fill={RED} /><circle cx="142" cy="58" r="10" fill="#fff" stroke="none" /></>,
  // Four lights to repeat.
  memory: <><circle cx="100" cy="100" r="90" fill={DARK} /><path d="M92 92V28a72 72 0 0 0-64 64z" fill={GREEN} /><path d="M108 92V28a72 72 0 0 1 64 64z" fill={RED} /><path d="M92 108v64a72 72 0 0 1-64-64z" fill={YELLOW} /><path d="M108 108v64a72 72 0 0 0 64-64z" fill={BLUE} /><circle cx="100" cy="100" r="25" fill={CREAM} /></>,
  // A mime's white glove.
  mime: <>{[8, 0].map(w => <path key={w} d="M62 98L46 38M88 90l-4-68M114 92l10-64M136 106l26-48M62 128L30 104" stroke={w ? INK : '#fff'} strokeWidth={w ? 40 : 24} />)}<path d="M50 104q46-26 98 0-2 32-22 50H74q-20-18-24-50z" fill="#fff" stroke="none" /><path d="M46 122q8 22 28 34M150 112q-6 28-24 44" /><rect x="62" y="154" width="76" height="32" rx="12" fill={RED} /><path d="M84 112v18M100 110v20M116 112v18" strokeWidth="6" /></>,
  // A joystick.
  mini: <><path d="M100 122V70" strokeWidth="28" /><path d="M100 122V70" stroke={STEEL} strokeWidth="12" /><circle cx="100" cy="46" r="34" fill={BLUE} /><path d="M84 38q4-12 16-12" stroke="#fff" strokeWidth="8" /><path d="M34 118h132l22 68H12z" fill={YELLOW} /><path d="M76 118q24 14 48 0" /><circle cx="60" cy="156" r="13" fill={GREEN} strokeWidth="6" /><circle cx="140" cy="156" r="13" fill={PINK} strokeWidth="6" /></>,
  // An eye.
  'mini-eye': <><path d="M8 100q92-108 184 0-92 108-184 0z" fill="#fff" /><circle cx="100" cy="100" r="44" fill={GREEN} /><circle cx="100" cy="100" r="21" fill={INK} /><circle cx="114" cy="84" r="9" fill="#fff" stroke="none" /></>,
  // A temple.
  'history-quiz': <><path d="M100 16l86 48v18H14V64z" fill={CREAM} /><circle cx="100" cy="56" r="9" fill={ORANGE} strokeWidth="6" /><path d="M32 82h26v74H32zM87 82h26v74H87zM142 82h26v74h-26z" fill="#fff" /><path d="M20 156h160v14h12v18H8v-18h12z" fill={CREAM} /></>,
  // A flask.
  'science-quiz': <><path d="M78 20v54L24 158q-14 28 18 28h116q32 0 18-28l-54-84V20z" fill="#e6f6fb" /><path d="M55 116h90l28 44q8 20-14 20H41q-22 0-14-20z" fill={GREEN} stroke="none" /><path d="M78 20v54L24 158q-14 28 18 28h116q32 0 18-28l-54-84V20" /><path d="M66 18h68" strokeWidth="18" /><g fill="#d6f7c8" strokeWidth="5"><circle cx="82" cy="146" r="11" /><circle cx="118" cy="160" r="8" /><circle cx="112" cy="128" r="7" /></g></>,
  // A football.
  'sport-quiz': <><circle cx="100" cy="100" r="86" fill="#fff" /><path d="M100 64l36 26-14 42H78L64 90z" fill={INK} /><path d="M100 64V32M136 90l32-10M122 132l20 28M78 132l-20 28M64 90L32 80" /><path d="M76 18l24 15 24-15M176 60l-8 21 16 22M158 160l-19-2-10 24M42 160l19-2 10 24M24 60l8 21-16 22" fill={INK} /></>,
  // A phone being shaken.
  'mini-motion': <><g transform="rotate(16 100 100)"><rect x="58" y="18" width="84" height="164" rx="16" fill={DARK} /><rect x="68" y="38" width="64" height="112" rx="6" fill={BLUE} /><circle cx="100" cy="166" r="7" fill={CREAM} strokeWidth="5" /></g><path d="M34 62q-20 34-8 74M14 78q-8 22-2 42M166 138q20-34 8-74M186 122q8-22 2-42" strokeWidth="9" /></>,
  // A microphone.
  'music-quiz': <g transform="rotate(16 100 100)"><path d="M76 104h48l-10 88H86z" fill={DARK} /><circle cx="100" cy="62" r="54" fill={STEEL} /><path d="M56 40q44 30 88 0M52 80q48-30 96 0M100 10v98M74 18q-14 44 0 84M126 18q14 44 0 84" stroke="#7f8aa3" strokeWidth="4" /><circle cx="100" cy="62" r="54" /><path d="M60 102h80v20H60z" fill={YELLOW} /><circle cx="100" cy="146" r="7" fill={RED} stroke="none" /></g>,
  // A glass of beer.
  'never-have-i': <><path d="M140 84h22q22 0 22 22v28q0 22-22 22h-22" strokeWidth="30" /><path d="M140 84h22q22 0 22 22v28q0 22-22 22h-22" stroke="#dff4fb" strokeWidth="14" /><path d="M32 62h112v112q0 14-14 14H46q-14 0-14-14z" fill={ORANGE} /><path d="M62 96v64M88 96v64M114 96v64" stroke={CREAM} strokeWidth="9" /><path d="M36 80a24 24 0 0 1-4-46 30 30 0 0 1 50-10 30 30 0 0 1 48 10 24 24 0 0 1 14 44c-14 8-24-2-34-2s-10 24-24 24-10-20-24-20-16 6-26 0z" fill="#fff" /></>,
  // A cracked star.
  'one-star-review': <><path d="M100 10l28 58 62 8-46 44 12 64-56-32-56 32 12-64L10 76l62-8z" fill={YELLOW} /><path d="M100 10l-8 44 20 22-22 24 14 22" strokeWidth="7" /></>,
  // Rings from the largest to the smallest.
  order: <><path d="M100 176V16" strokeWidth="24" /><path d="M100 176V16" stroke={WOOD} strokeWidth="9" /><rect x="70" y="34" width="60" height="32" rx="16" fill={YELLOW} /><rect x="54" y="70" width="92" height="34" rx="17" fill={GREEN} /><rect x="36" y="108" width="128" height="34" rx="17" fill={BLUE} /><rect x="18" y="146" width="164" height="38" rx="19" fill={ORANGE} /></>,
  // A country cut out of paper, nameless.
  outlines: <><path d="M54 26l38 14 40-20 46 30-10 42 20 34-38 44-44-10-42 26-46-34 12-40-20-40z" fill={GREEN} /><path d="M66 50l28 8 38-18 24 18" stroke="#fff" strokeWidth="6" strokeDasharray="10 12" /><T x={102} y={146} size={88} fill="#fff">?</T></>,
  // A line that has to reach the end.
  path: <><rect x="14" y="14" width="172" height="172" rx="24" fill={CREAM} /><path d="M50 50h92v48H58v50h84" stroke={BLUE} strokeWidth="21" /><circle cx="50" cy="50" r="16" fill={YELLOW} /><circle cx="148" cy="148" r="16" fill={RED} /></>,
  // A camera.
  photo: <><path d="M66 60l12-26h44l12 26z" fill={YELLOW} /><rect x="18" y="58" width="164" height="116" rx="22" fill={YELLOW} /><path d="M22 92h156v28H22z" fill={ORANGE} stroke="none" /><rect x="18" y="58" width="164" height="116" rx="22" /><rect x="146" y="70" width="22" height="14" rx="5" fill="#fff" strokeWidth="5" /><circle cx="100" cy="118" r="44" fill="#fff" /><circle cx="100" cy="118" r="26" fill="#2a4d8f" strokeWidth="6" /><circle cx="110" cy="108" r="8" fill="#fff" stroke="none" /></>,
  // A calculator.
  'quick-math': <><rect x="34" y="12" width="132" height="176" rx="20" fill={BLUE} /><rect x="52" y="30" width="96" height="42" rx="8" fill="#d9f2c4" /><T x={122} y={63} size={34}>42</T><g strokeWidth="6">{[0, 1, 2].flatMap(c => [0, 1, 2].map(r => <rect key={`${c}${r}`} x={52 + c * 35} y={86 + r * 30} width="26" height="21" rx="6" fill={c === 2 ? ORANGE : '#fff'} />))}</g></>,
  // A podium.
  'rank-us': <><path d="M100 6l9 18 20 3-14 14 3 20-18-9-18 9 3-20-14-14 20-3z" fill={YELLOW} strokeWidth="6" /><path d="M10 112h60v74H10z" fill={STEEL} /><path d="M130 130h60v56h-60z" fill={ORANGE} /><path d="M70 76h60v110H70z" fill={YELLOW} /><T x={100} y={138} size={50}>1</T><T x={40} y={164} size={40}>2</T><T x={160} y={172} size={36}>3</T></>,
  // Yes and no.
  'true-false': <><path d="M62 104v82M138 118v68" strokeWidth="20" /><path d="M62 104v82M138 118v68" stroke={WOOD} strokeWidth="6" /><circle cx="138" cy="104" r="50" fill={RED} /><path d="M120 86l36 36M156 86l-36 36" strokeWidth="14" stroke="#fff" /><circle cx="62" cy="66" r="52" fill={GREEN} /><path d="M40 68l16 17 28-34" strokeWidth="14" stroke="#fff" /></>,
  // Three cups and a ball.
  'two-truths': <><g fill={RED}><path d="M22 126h52l14 60H8z" /><path d="M126 126h52l14 60h-80z" /></g><circle cx="100" cy="166" r="20" fill={BLUE} /><g transform="rotate(-14 100 66)"><path d="M74 26h52l14 64H60z" fill={RED} /><path d="M66 68h68" stroke="#fff" strokeWidth="9" /></g><path d="M22 164h52M126 164h52" stroke="#fff" strokeWidth="9" /></>,
  // A dial.
  wavelength: <><path d="M8 148a92 92 0 0 1 184 0z" fill={CREAM} /><g strokeWidth="6"><path d="M100 148L24 148a76 76 0 0 1 22-54z" fill={RED} /><path d="M100 148L46 94a76 76 0 0 1 54-22z" fill={ORANGE} /><path d="M100 148V72a76 76 0 0 1 54 22z" fill={YELLOW} /><path d="M100 148l54-54a76 76 0 0 1 22 54z" fill={GREEN} /></g><path d="M100 148l30-66" strokeWidth="13" /><rect x="8" y="142" width="184" height="36" rx="14" fill={DARK} /><circle cx="100" cy="148" r="16" fill="#fff" /></>,
  // A hand that points somebody out.
  'who-of-us': <><path d="M50 188l-12-52V26q0-18 19-18t19 18v66q4-14 20-14 15 0 18 14 5-12 19-12 14 0 17 14 5-9 17-9 15 0 15 18v35q0 32-22 50z" fill={YELLOW} /><path d="M76 92v22M114 92v22M150 94v20" strokeWidth="7" /><path d="M38 128q30-10 58 8 20 14 2 26-16 6-34-8" fill={YELLOW} /></>,
  // A quotation.
  'who-said-it': <><path d="M34 22h132q22 0 22 22v78q0 22-22 22H98l-44 42v-42H34q-22 0-22-22V44q0-22 22-22z" fill="#fff" /><g fill={ORANGE} strokeWidth="6"><path d="M88 58v34q0 24-28 28v-16q10-4 10-14H50V58zM150 58v34q0 24-28 28v-16q10-4 10-14h-20V58z" /></g></>,
  // A letter without a sender.
  'whose-answer': <><path d="M44 14h112v110H44z" fill="#fff" /><T x={100} y={84} size={76} fill={RED}>?</T><path d="M14 78l86 60 86-60v108H14z" fill={CREAM} /><path d="M14 186l64-62M186 186l-64-62" /></>,
  // A signpost.
  'would-you-rather': <><path d="M100 18v172" strokeWidth="28" /><path d="M100 18v172" stroke={WOOD} strokeWidth="12" /><path d="M40 34h116l32 25-32 25H40z" fill={YELLOW} /><path d="M160 98H44l-32 25 32 25h116z" fill={BLUE} /><path d="M62 59h62M138 123H76" strokeWidth="9" /></>,
  // Two heads, one thought.
  telepathy: <><path d="M22 188v-34q-14-14-12-40 4-34 38-34 32 0 36 30l8 22-10 4v18q0 8-10 8H62v26z" fill={PINK} /><path d="M178 188v-34q14-14 12-40-4-34-38-34-32 0-36 30l-8 22 10 4v18q0 8 10 8h10v26z" fill={BLUE} /><path d="M104 8L78 46h20l-8 32 34-42h-20l10-28z" fill={YELLOW} /><path d="M52 60q2-18 14-28M148 60q-2-18-14-28" strokeWidth="7" strokeDasharray="1 15" /></>,
  // A heart in two halves of a puzzle.
  partner: <><path d="M100 178C44 142 12 110 12 70c0-28 20-48 46-48 18 0 32 8 42 24v28a16 16 0 1 1 0 32v24z" fill={RED} /><path d="M100 178c56-36 88-68 88-108 0-28-20-48-46-48-18 0-32 8-42 24v28a16 16 0 1 1 0 32z" fill={PINK} /></>,
  // A maze with the way out.
  maze: <><rect x="14" y="14" width="172" height="172" rx="22" fill={CREAM} /><path d="M56 186V98h46M56 56h88v88M102 144v42M102 98h0M144 144h-42" strokeWidth="11" /><circle cx="36" cy="160" r="12" fill={RED} strokeWidth="6" /><path d="M164 22l5 10 11 2-8 8 2 11-10-5-10 5 2-11-8-8 11-2z" fill={YELLOW} strokeWidth="5" /></>,
  // Sticks with a clock on them.
  bomb: <><path d="M126 44q4-28 30-26 22 2 22 24" /><path d="M178 34l4 12 12 2-10 8 4 12-10-6-10 6 3-12-9-8 12-2z" fill={YELLOW} strokeWidth="5" /><rect x="18" y="44" width="44" height="144" rx="14" fill={RED} /><rect x="62" y="44" width="44" height="144" rx="14" fill={RED} /><rect x="106" y="44" width="44" height="144" rx="14" fill={RED} /><path d="M12 74h144M12 164h144" stroke={DARK} strokeWidth="14" /><rect x="30" y="90" width="108" height="56" rx="12" fill={INK} /><T x={84} y={131} size={36} fill="#7dff9b">0:07</T></>,
  // Somebody says it, a pencil does it.
  dictate: <><path d="M20 14h116q14 0 14 14v52q0 14-14 14H78l-30 28V94H20Q6 94 6 80V28q0-14 14-14z" fill="#fff" /><circle cx="42" cy="54" r="14" fill={BLUE} strokeWidth="6" /><path d="M66 68l16-28 16 28z" fill={YELLOW} strokeWidth="6" /><path d="M112 42h22v24h-22z" fill={RED} strokeWidth="6" /><g transform="rotate(42 134 142)"><path d="M118 82h32v74l-16 30-16-30z" fill={ORANGE} /><path d="M118 82h32v18h-32z" fill={PINK} /><path d="M118 156h32l-16 30z" fill={CREAM} /></g><path d="M20 184q18-20 34-4t36-4" strokeWidth="9" /></>,
  // A bird that knows the tune but not the words.
  hum: <><path d="M20 118q0-54 56-60 48-4 64 36l42 10-38 18q-4 50-60 52-64 0-64-56z" fill={YELLOW} /><path d="M52 122q30-22 56 2-10 28-34 28-20 0-22-30z" fill={ORANGE} /><circle cx="112" cy="90" r="7" fill={INK} stroke="none" /><path d="M66 174v18M92 174v18" /><path d="M150 62V20l34-8v40" /><ellipse cx="140" cy="62" rx="12" ry="9" fill={INK} /><ellipse cx="174" cy="53" rx="12" ry="9" fill={INK} /></>,
  // A mouth taped shut.
  taboo: <><circle cx="100" cy="100" r="86" fill={YELLOW} /><path d="M58 76q10-12 22 0M120 76q10-12 22 0" /><g transform="rotate(-7 100 128)"><rect x="42" y="108" width="116" height="40" rx="8" fill={RED} /><path d="M66 118l20 20M86 118l-20 20M114 118l20 20M134 118l-20 20" stroke="#fff" strokeWidth="8" /></g></>,
  // One list, two pencils.
  'list-teams': <><rect x="42" y="14" width="116" height="150" rx="14" fill="#fff" /><path d="M66 46h68M66 74h68M66 102h40" strokeWidth="9" /><g transform="rotate(-38 54 146)"><path d="M40 96h28v64l-14 28-14-28z" fill={BLUE} transform="rotate(180 54 142)" /></g><g transform="rotate(38 146 146)"><path d="M132 96h28v64l-14 28-14-28z" fill={RED} transform="rotate(180 146 142)" /></g></>,
}

/** For what has no object of its own: the last one picks, a game added later. */
export const DICE: ReactNode = <><g transform="rotate(-12 74 116)"><rect x="18" y="58" width="112" height="112" rx="24" fill="#fff" />{[[46, 86], [102, 86], [74, 114], [46, 142], [102, 142]].map(([x, y]) => <circle key={`${x}${y}`} cx={x} cy={y} r="11" fill={INK} stroke="none" />)}</g><g transform="rotate(16 142 66)"><rect x="100" y="24" width="82" height="82" rx="19" fill={RED} />{[[122, 46], [141, 65], [160, 84]].map(([x, y]) => <circle key={x} cx={x} cy={y} r="9" fill="#fff" stroke="none" />)}</g></>

export type Mood = 'low' | 'win'

/** Both eyes and the mouth: calm, worried or delighted. */
function Look({ x, y, r, my, w, mood }: { x: number; y: number; r: number; my: number; w: number; mood?: Mood }) {
  return (
    <>
      <g className="eyes">
        {[x, 200 - x].map(cx =>
          mood === 'win' ? (
            <path key={cx} d={`M${cx - r - 3} ${y + 4}q${r + 3} ${-r * 1.9} ${2 * r + 6} 0`} />
          ) : mood === 'low' ? (
            <g key={cx}>
              <circle cx={cx} cy={y} r={r + 5} fill="#fff" strokeWidth="6" />
              <circle cx={cx} cy={y} r={r * 0.45} fill={INK} stroke="none" />
            </g>
          ) : (
            <g key={cx} stroke="none">
              <ellipse cx={cx} cy={y} rx={r} ry={r * 1.15} fill={INK} />
              <circle cx={cx + r * 0.3} cy={y - r * 0.4} r={r * 0.36} fill="#fff" />
            </g>
          ),
        )}
      </g>
      {mood === 'win' ? (
        <path d={`M${100 - w} ${my - 3}h${2 * w}q-3 ${w * 1.5} ${-w} ${w * 1.5}t${-w} ${-w * 1.5}z`} fill="#8c1230" strokeWidth="6" />
      ) : (
        <path d={mood === 'low' ? `M${100 - w} ${my + 5}q${w / 2} -11 ${w} 0t${w} 0` : `M${100 - w} ${my}q${w} ${w * 0.95} ${2 * w} 0`} strokeWidth="7" />
      )}
    </>
  )
}

/** The players: twelve things from a party (Avatars in Room.cs), each with its name for a screen reader. */
export const GUESTS: [name: string, draw: (mood?: Mood) => ReactNode][] = [
  ['pizza', m => <><path d="M100 192L30 66q70-32 140 0z" fill="#ffc94d" /><path d="M22 64q78-46 156 0 4 18-12 20-66-28-132 0-16-2-12-20z" fill="#c97a35" /><g fill={RED} stroke="none"><circle cx="66" cy="92" r="11" /><circle cx="136" cy="92" r="12" /><circle cx="104" cy="166" r="9" /></g><Look x={82} y={114} r={9} my={130} w={14} mood={m} /></>],
  ['limun', m => <><path d="M100 40c4-16 18-24 38-22-2 18-16 28-38 26z" fill={GREEN} /><path d="M100 40c18 0 28 12 44 26 26 24 26 76 0 98-14 12-26 14-34 24q-10 6-20 0c-8-10-20-12-34-24-26-22-26-74 0-98 16-14 26-26 44-26z" fill="#ffe14d" /><g fill="#ffab4d" stroke="none"><circle cx="56" cy="130" r="10" /><circle cx="144" cy="130" r="10" /></g><Look x={72} y={106} r={12} my={128} w={20} mood={m} /></>],
  ['sladoled', m => <><path d="M52 110h96l-48 84z" fill="#e0a45c" /><path d="M78 120l36 46M122 120l-36 46" stroke="#a96a2b" strokeWidth="5" /><path d="M100 24c40 0 64 26 64 60 0 16 4 34-14 34-10 0-10-8-18-8s-10 14-22 14-12-14-22-14-12 10-24 8c-24-2-28-20-28-34 0-34 24-60 64-60z" fill="#ff9ec7" /><circle cx="100" cy="20" r="13" fill={RED} strokeWidth="7" /><Look x={76} y={72} r={11} my={88} w={15} mood={m} /></>],
  ['kokice', m => <><path d="M42 82a24 24 0 0 1 14-42 28 28 0 0 1 44-18 28 28 0 0 1 44 18 24 24 0 0 1 14 42z" fill="#fff6d8" /><path d="M34 78h132l-16 112H50z" fill="#fff" stroke="none" /><path d="M56 82h18l4 104H68zM126 82h18l-12 104h-10zM91 82h18v104H91z" fill={RED} stroke="none" /><path d="M34 78h132l-16 112H50z" /><ellipse cx="100" cy="126" rx="42" ry="32" fill="#fff" strokeWidth="6" /><Look x={82} y={120} r={9} my={134} w={13} mood={m} /></>],
  ['balon', m => <><path d="M100 172q-16 10 0 24" strokeWidth="6" /><path d="M100 14c42 0 64 32 64 70 0 40-34 76-64 82-30-6-64-42-64-82 0-38 22-70 64-70z" fill={RED} /><path d="M88 178l12-14 12 14z" fill={RED} strokeWidth="6" /><path d="M58 62q4-22 20-28" stroke="#ffb3ae" strokeWidth="9" /><Look x={76} y={88} r={12} my={112} w={18} mood={m} /></>],
  ['kaktus', m => <><path d="M50 112H36q-16-2-16-20V76M150 98h14q16-2 16-20V62" strokeWidth="32" /><path d="M50 112H36q-16-2-16-20V76M150 98h14q16-2 16-20V62" stroke="#3fae5a" strokeWidth="18" /><path d="M56 160V70a44 44 0 0 1 88 0v90z" fill="#3fae5a" /><path d="M46 146h108l-10 46H56z" fill="#d9683a" /><path d="M84 28q-8-16 8-14 8-14 16 0 16-2 8 14z" fill={PINK} strokeWidth="6" /><Look x={80} y={84} r={11} my={106} w={15} mood={m} /></>],
  ['disko kugla', m => <><path d="M100 28V4" /><circle cx="100" cy="108" r="80" fill="#c9d6ea" stroke="none" /><path d="M100 28q-52 80 0 160M100 28q52 80 0 160M24 80h152M22 138h156" stroke="#7f93b5" strokeWidth="4" /><circle cx="100" cy="108" r="80" /><Look x={72} y={104} r={11} my={146} w={20} mood={m} />{m !== 'low' && <><path d="M40 88h120v14q-4 28-28 28-22 0-28-24h-8q-6 24-28 24-24 0-28-28z" fill={INK} stroke="none" /><path d="M54 98h14M118 98h14" stroke="#fff" strokeWidth="6" /></>}</>],
  ['koktel', m => <><path d="M120 60L138 8h26" strokeWidth="18" /><path d="M120 60L138 8h26" stroke="#ff5d73" /><path d="M38 50h124l-16 140H54z" fill="#dff4fb" /><path d="M43 78h114l-12 108H55z" fill={ORANGE} stroke="none" /><path d="M38 50h124l-16 140H54z" /><circle cx="46" cy="50" r="26" fill="#ffe14d" /><path d="M46 32v36M28 50h36" stroke="#c98f00" strokeWidth="4" /><Look x={78} y={116} r={11} my={138} w={17} mood={m} /></>],
  ['krafna', m => <><circle cx="100" cy="108" r="80" fill="#e0a45c" /><path d="M100 36c46 0 72 32 70 70-2 18-14 14-20 26s-16 4-26 14-20 4-30 4-18-10-30-6-14-14-22-20-14-10-12-26c2-36 28-62 70-62z" fill={PINK} strokeWidth="7" /><ellipse cx="100" cy="66" rx="19" ry="12" fill={CREAM} strokeWidth="7" /><path d="M56 72l8-8M142 66l8 8M60 128l10 4M136 128l9-5M126 48l9 3" stroke="#fff" /><Look x={76} y={102} r={11} my={118} w={15} mood={m} /></>],
  ['burger', m => <><path d="M24 152h152q0 36-32 36H56q-32 0-32-36z" fill="#e39a45" /><path d="M20 134h160v18H20z" fill="#7a4524" /><path d="M18 116h164l-20 20-20-14-22 16-22-16-22 16-20-14-18 12z" fill={GREEN} strokeWidth="6" /><path d="M22 116c0-56 32-88 78-88s78 32 78 88z" fill="#f0ab55" /><path d="M72 48l8-4M104 42h9M136 56l7 5" stroke={CREAM} strokeWidth="7" /><Look x={74} y={82} r={11} my={96} w={14} mood={m} /></>],
  ['ananas', m => <><path d="M100 66Q58 60 46 30q24 0 36 12Q82 16 100 0q18 16 18 42 12-12 36-12-12 30-54 36z" fill="#3fae5a" /><path d="M100 60c36 0 56 28 56 66s-20 66-56 66-56-28-56-66 20-66 56-66z" fill={YELLOW} /><path d="M58 82l84 88M50 130l54 58M142 82l-84 88M150 130l-54 58" stroke="#e0a010" strokeWidth="5" /><path d="M100 60c36 0 56 28 56 66s-20 66-56 66-56-28-56-66 20-66 56-66z" /><Look x={78} y={118} r={12} my={140} w={17} mood={m} /></>],
  ['raketa', m => <><path d="M80 164q-10 20 20 34 30-14 20-34z" fill={ORANGE} /><path d="M58 112l-34 38v30l40-20zM142 112l34 38v30l-40-20z" fill={RED} /><path d="M100 4c32 22 46 54 46 92 0 28-6 50-14 70H68c-8-20-14-42-14-70 0-38 14-70 46-92z" fill="#fff" /><path d="M100 4c18 12 30 28 38 46H62c8-18 20-34 38-46z" fill={RED} /><Look x={80} y={92} r={11} my={114} w={15} mood={m} /></>],
]
