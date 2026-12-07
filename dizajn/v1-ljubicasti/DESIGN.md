---
name: Party večer
description: A living-room party game night on a purple ground with white rounded cards, on a TV screen and a phone controller.
colors:
  bg: "#6a2fd0"
  deco: "#8a58e6"
  header-pill: "#8a5be0"
  tab-hover: "#9a6bf0"
  card: "#ffffff"
  ink: "#241046"
  soft: "#f1eafe"
  line: "#d9cdf5"
  muted: "#6b5a8a"
  accent: "#ffd23f"
  good: "#22c58b"
  bad: "#c2143f"
  shade: "#2a0f66"
  c0: "#ff4d5e"
  c1: "#3d8bff"
  c2: "#ffb42e"
  c3: "#22c58b"
  c4: "#a66bff"
  c5: "#ff8a1f"
  reveal-wrong: "#cbbcf2"
  reveal-wrong-letter: "#b3a0e6"
  gain: "#0f8f61"
  gain-list: "#0a7a52"
  map-land: "#9a7fe6"
  tile-disabled-mix: "#4a3a78"
  game-quiz: "#e5322d"
  game-bluff: "#7a3ff2"
  game-describe-badly: "#e8590c"
  game-draw: "#00a36c"
  game-herd: "#0a8fd6"
  game-impostor: "#3b3350"
  game-meme-caption: "#e0218a"
  game-two-truths: "#ffc21a"
  game-who-of-us: "#0e9488"
  game-whose-answer: "#8b5a2b"
  game-explain: "#ff3d5a"
  game-mime: "#2643e9"
  player-1: "#ff5d73"
  player-2: "#5b8cff"
  player-3: "#ffd23f"
  player-4: "#3ddc97"
  player-5: "#b57bff"
  player-6: "#ff9a3d"
  player-7: "#2ec4f1"
  player-8: "#ff7ac6"
typography:
  hero:
    fontFamily: "'Figtree', system-ui, sans-serif"
    fontSize: "15vh"
    fontWeight: 900
    lineHeight: 0.9
    letterSpacing: "-0.03em"
  display:
    fontFamily: "'Figtree', system-ui, sans-serif"
    fontSize: "10vh"
    fontWeight: 900
    lineHeight: 0.98
    letterSpacing: "-0.02em"
  headline:
    fontFamily: "'Figtree', system-ui, sans-serif"
    fontSize: "6.2vh"
    fontWeight: 900
    lineHeight: 1.06
    letterSpacing: "-0.01em"
  title:
    fontFamily: "'Figtree', system-ui, sans-serif"
    fontSize: "4.6vh"
    fontWeight: 900
    letterSpacing: "-0.02em"
  answer:
    fontFamily: "'Figtree', system-ui, sans-serif"
    fontSize: "4.8vh"
    fontWeight: 900
    lineHeight: 1.05
  row:
    fontFamily: "'Figtree', system-ui, sans-serif"
    fontSize: "3.3vh"
    fontWeight: 900
  clock:
    fontFamily: "'Figtree', system-ui, sans-serif"
    fontSize: "4.6vh"
    fontWeight: 900
    fontFeature: "tnum"
  label:
    fontFamily: "'Figtree', system-ui, sans-serif"
    fontSize: "3vh"
    fontWeight: 700
  body:
    fontFamily: "'Figtree', system-ui, sans-serif"
    fontSize: "2.6vh"
    fontWeight: 500
    lineHeight: 1.2
  phone-display:
    fontFamily: "'Figtree', system-ui, sans-serif"
    fontSize: "2.8rem"
    fontWeight: 900
    lineHeight: 1
    letterSpacing: "-0.02em"
  phone-choice:
    fontFamily: "'Figtree', system-ui, sans-serif"
    fontSize: "1.5rem"
    fontWeight: 900
    lineHeight: 1.05
  phone-label:
    fontFamily: "'Figtree', system-ui, sans-serif"
    fontSize: "1.3rem"
    fontWeight: 900
    lineHeight: 1.1
  phone-body:
    fontFamily: "'Figtree', system-ui, sans-serif"
    fontSize: "1.3rem"
    fontWeight: 500
  operator:
    fontFamily: "'Figtree', system-ui, sans-serif"
    fontSize: "15px"
    fontWeight: 700
rounded:
  pill: "999px"
  option: "7.5vh"
  sheet: "4vh"
  tile: "3.4vh"
  frame: "3vh"
  row: "2.2vh"
  phone-choice: "34px"
  phone-body: "28px"
  panel: "22px"
  phone-status: "20px"
  field: "18px"
  section: "16px"
spacing:
  tv-pad-top: "4.5vh"
  tv-pad-x: "3.4vw"
  tv-pad-bottom: "8.5vh"
  tv-row-gap: "3vh"
  tv-column-gap: "2.4vw"
  tv-stack-gap: "2.4vh"
  tv-lineup-width: "26vw"
  tv-door-width: "25vw"
  phone-pad: "14px"
  phone-gap: "12px"
  phone-choice-gap: "10px"
components:
  sheet:
    backgroundColor: "{colors.card}"
    textColor: "{colors.ink}"
    rounded: "{rounded.sheet}"
  prompt:
    backgroundColor: "{colors.card}"
    textColor: "{colors.ink}"
    typography: "{typography.headline}"
    rounded: "{rounded.sheet}"
    padding: "4vh 3vw 4.6vh"
  option:
    backgroundColor: "{colors.card}"
    textColor: "{colors.ink}"
    typography: "{typography.answer}"
    rounded: "{rounded.option}"
    padding: "1.4vh 1.6vw"
    height: "15vh"
  option-letter:
    backgroundColor: "{colors.c0}"
    textColor: "{colors.ink}"
    rounded: "{rounded.pill}"
    size: "10.5vh"
  option-correct:
    backgroundColor: "{colors.good}"
    textColor: "{colors.ink}"
  option-wrong:
    backgroundColor: "{colors.reveal-wrong}"
    textColor: "{colors.muted}"
  option-wrong-letter:
    backgroundColor: "{colors.reveal-wrong-letter}"
    textColor: "{colors.muted}"
  bug-lead:
    backgroundColor: "{colors.card}"
    textColor: "{colors.bg}"
    typography: "{typography.label}"
    rounded: "{rounded.pill}"
    height: "6vh"
    padding: "0 1.6vw"
  bug-pill:
    backgroundColor: "{colors.header-pill}"
    textColor: "{colors.card}"
    typography: "{typography.label}"
    rounded: "{rounded.pill}"
    height: "6vh"
    padding: "0 1.6vw"
  bug-hot:
    backgroundColor: "{colors.accent}"
    textColor: "{colors.ink}"
  bug-clock:
    backgroundColor: "{colors.accent}"
    textColor: "{colors.ink}"
    typography: "{typography.clock}"
    rounded: "{rounded.pill}"
    height: "8vh"
  bug-clock-low:
    backgroundColor: "{colors.bad}"
    textColor: "{colors.card}"
  lineup:
    backgroundColor: "{colors.card}"
    textColor: "{colors.ink}"
    rounded: "{rounded.sheet}"
    width: "26vw"
    padding: "2.2vh 1.2vw"
  lineup-row:
    backgroundColor: "{colors.soft}"
    textColor: "{colors.ink}"
    typography: "{typography.row}"
    rounded: "{rounded.row}"
    height: "8.6vh"
  lineup-row-lead:
    backgroundColor: "{colors.accent}"
    textColor: "{colors.ink}"
  tile:
    backgroundColor: "{colors.game-quiz}"
    textColor: "{colors.card}"
    rounded: "{rounded.tile}"
  menu-choice:
    backgroundColor: "{colors.game-meme-caption}"
    textColor: "{colors.card}"
    rounded: "{rounded.sheet}"
    padding: "2vh 2vw"
  menu-go:
    backgroundColor: "{colors.accent}"
    textColor: "{colors.ink}"
    rounded: "{rounded.pill}"
    padding: "1.2vh 1.6vw"
  menu-go-disabled:
    backgroundColor: "{colors.header-pill}"
    textColor: "{colors.card}"
  board-row:
    backgroundColor: "{colors.soft}"
    textColor: "{colors.ink}"
    rounded: "{rounded.row}"
    height: "7.6vh"
  board-row-winner:
    backgroundColor: "{colors.accent}"
    textColor: "{colors.ink}"
  phone-choice:
    backgroundColor: "{colors.card}"
    textColor: "{colors.ink}"
    typography: "{typography.phone-choice}"
    rounded: "{rounded.phone-choice}"
    padding: "6px 16px"
  phone-choice-picked:
    backgroundColor: "{colors.bg}"
    textColor: "{colors.card}"
  button-primary:
    backgroundColor: "{colors.accent}"
    textColor: "{colors.ink}"
    typography: "{typography.phone-choice}"
    rounded: "{rounded.pill}"
    padding: "16px"
  button-primary-disabled:
    backgroundColor: "{colors.soft}"
    textColor: "{colors.muted}"
  button-quiet:
    backgroundColor: "{colors.soft}"
    textColor: "{colors.ink}"
  input-field:
    backgroundColor: "{colors.soft}"
    textColor: "{colors.ink}"
    rounded: "{rounded.field}"
    padding: "14px 18px"
  status-good:
    backgroundColor: "{colors.good}"
    textColor: "{colors.ink}"
    typography: "{typography.phone-display}"
    rounded: "{rounded.phone-status}"
    padding: "12px"
  operator-button:
    backgroundColor: "{colors.card}"
    textColor: "{colors.ink}"
    typography: "{typography.operator}"
    rounded: "{rounded.pill}"
    padding: "8px 16px"
  operator-button-hover:
    backgroundColor: "{colors.line}"
  operator-button-primary:
    backgroundColor: "{colors.accent}"
    textColor: "{colors.ink}"
  operator-button-danger:
    backgroundColor: "{colors.bad}"
    textColor: "{colors.card}"
---

# Design System: Party večer

## Overview

**Creative North Star: "Party večer"**

The app is a party room, not a programme. The ground is one saturated purple with a lighter diagonal band across it and a loose scatter of outline triangles, pluses, dots and squiggles. Everything the room reads sits on white cards with large radii and soft purple shadows. Every game owns a colour, a simple drawn mark and a character of its own: a drawn creature in the game's colour with its own body, eyes and headgear, holding up a sign with the game's mark. It peeks over the question card, looks around while the clock runs, looks worried and shakes in the last five seconds, and laughs and hops at the reveal. Players are drawn from the same parts: each picks one of twelve faces, worn in the player's own colour wherever that player appears.

Colour is spent in three ways. The purple and its lilac tints are the room. One yellow marks the thing to look at now: the clock, the leader, the selected item, the action to take. Identity colours (games, answers A to F, players) are full, flat fills that belong to one thing each. Type is one rounded-geometric sans, Figtree, in three weights and in sentence case throughout.

The TV is sized in viewport units so it reads from a sofa and never scrolls; the phone is one white card filling the screen, with big round targets for one hand. Motion is short: cards and pills rise into place in 0.3s, numbers change in place, and nothing makes the room wait between questions.

**Key Characteristics:**
- Purple ground (`--bg`) with a diagonal band and one composed scatter of shapes; white cards (`--card`) on top.
- Large radii everywhere: 4vh cards, 7.5vh answer pills, full pills for chips and buttons.
- Soft shadows tinted with the dark purple `--shade`; the main cards show a second translucent sheet underneath.
- One yellow accent (`--accent`) with dark ink text, for the clock, the leader, selection and the primary action.
- Every game has its own colour, mark and character; the character of the game on air reacts to the clock and the reveal. Every player has a face from the same parts, in the player's colour.
- Figtree at 500, 700 and 900, sentence case; TV in `vh`/`vw`, phone in `rem`/`px`, host controls in `px`.

## Colors

A bright room palette: one purple and its lilac tints as the neutral family, white for surfaces, a dark aubergine for text, one yellow accent, and several sets of saturated identity colours used as flat fills.

**The palette is provisional.** The owner has said they are not yet sure about the colours. Expect it to change, and change it through the tokens in `:root` of `web/src/styles.css` rather than by restyling components. Some colours do not follow the tokens and have to be changed by hand at the same time: the background scatter has the `--deco` value written into its inline SVG (the `--deco` token itself is not referenced anywhere), the two reveal lilacs, the two points-gained greens, the 85% ink of the pause overlay, the translucent white and black used in shadows, the map land, the fill of the header pills and shelf tabs and the tab hover, the base colour mixed into an unavailable tile, the game colours and palette in `art.tsx`, the copies of ink and accent yellow written into the characters, the crown and `tint()` in `art.tsx` and into the darts in `map.tsx`, the pen colours in `draw.tsx`, and the player colours in `server/Game/Room.cs`.

### Primary
- **Party Purple** (`bg`, CSS `--bg`): the ground of both screens. On white it is also a text and fill colour: the lead pill's text, the room code, the game-count line on the intro card, the phone time bar, the picked phone choice, the selected team, the ring on the selected face, the points in a lobby player pill, the badge that counts cheering spectators, and the caret and native checkbox and slider tint.
- **Spotlight Yellow** (`accent`, CSS `--accent`): the clock, the multiplier pill, the leader's row in the player list, the winner's row and crown on the final table, the challenge strip for last place, the primary button on the phone and in the host controls, the "start" pill on the menu's party screens, the ring and order number on a tile picked for a party, the count on a shelf tab, the letter of a picked phone choice, an active joker, the score pill in the phone header, the map target, the rectangle hiding part of a picture, details on some characters' headgear, the focus ring and the text selection. Text on it is always ink. As a text colour it appears only on the purple ground (the note line under a question).

### Secondary
- **Answer colours A to F** (`c0` to `c5`, CSS `--c` set by `.c0` to `.c5`): the round letter of each answer, in that fixed order, on both screens, including the games offered on the "who picks the next game" screen. The letter on them is ink.
- **Game colours** (`game-quiz` … `game-mime`): a palette of twelve. The party games have their colour set explicitly in `art.tsx`; every other game takes one from the same twelve by its place in the fixed list of games there, so the colours cycle through the box. Used as the full fill of the game's tile, the body of its character, and the round mark holder in the phone menu. `tint(id, group)` in `art.tsx` hands each of these both the colour (`--c`) and what goes on it (`--on`): the mark and title are white on every game colour except the light yellow (`game-two-truths`), where they are ink. The four choices on the menu's front take colours from the same twelve (pink, blue, green and the dark slate) with marks of their own. Quiz categories have no colour of their own; a game that has no mark of its own, or of its kind, carries its category's mark.

### Tertiary
- **Player colours 1 to 8** (`player-1` … `player-8`): assigned by the server in join order and kept all evening. They appear as the body of the player's face (in the lobby pill, the player list, the table bar, the phone header and a spectator's pick buttons), the bar on the table, the chip showing who picked an answer, the dart on the map, and a whole answer when the options are players. Text on them is ink.
- **Right Green** (`good`, CSS `--good`): the correct answer pill, the answer shown beside a picture, the ring around an accepted answer, the filled dot of a player whose answer is in or who scored, and the phone status card when an answer is received or right. Text on it is ink. Points gained on the table use a darker green (`gain`) so the figure reads on lilac; the smaller gain beside the score in the player list at the reveal uses a deeper one still (`gain-list`), and ink on the leader's yellow row.
- **Signal Red** (`bad`, CSS `--bad`): the clock and the phone time bar in the last five seconds, a points loss, error text, the connection toast, the armed reset button, the "lie" toggle, the streak badge in the player list. Text on it is white.

### Neutral
- **White** (`card`, CSS `--card`): every card, pill and field surface, and the selected shelf tab; text on the purple ground, on red and on game colours other than the light yellow.
- **Aubergine Ink** (`ink`, CSS `--ink`): all text on white, lilac, yellow, green, answer and player colours. As a fill: the small captain, team and joker badges, with white text, the sign a character holds, the characters' headgear, pupils, brows and mouths, the tip of a dart and the outline of the crown. At 85% it is the pause overlay.
- **Soft Lilac** (`soft`, CSS `--soft`): rows and chips inside a white card: player rows, table rows, lobby player pills, the player count, the sea on the map, phone menu buttons, the shop block, the rows of the bet and steal sheets, the face picker tiles and the reaction buttons, text fields inside the phone card, quiet and disabled buttons, the empty time-bar track, sections of the settings panel.
- **Line Lilac** (`line`, CSS `--line`): the 2.5px outline of an unpicked phone choice and of fields, the drawing canvas and the pen swatches, the empty answer dot in the player list, hover on host buttons, scrollbars.
- **Muted Plum** (`muted`, CSS `--muted`): supporting text on white and lilac: descriptions, ranks, units, hints, sub-lines, the player list header, shelf headings in the phone menu, disabled labels.
- **Shadow Purple** (`shade`, CSS `--shade`): the colour of every drop shadow. In CSS it is stored as the triplet `42 15 102` so it can be used as `rgb(var(--shade) / alpha)`.
- **Decoration Lilac** (`deco`, CSS `--deco`): the shapes scattered on the ground.
- **Header Pill Lilac** (`header-pill`): the opaque fill of the status pills after the first one, top left on the TV, of the unselected shelf tabs in the menu, and of the "start" pill while nothing is picked, with white text. A tab under the pointer is one step lighter (`tab-hover`).
- **Reveal lilacs** (`reveal-wrong`, `reveal-wrong-letter`): the fill of a wrong answer pill and of its letter at the reveal. Used nowhere else.
- **Map Land** (`map-land`): land on the map question on both screens, a mid lilac with white country borders, on a sea of soft lilac (`--soft`). Used nowhere else.
- **Unavailable tile base** (`tile-disabled-mix`): a dull purple that an unavailable game tile is mixed into (35% of the game's colour, 65% of this). Used nowhere else.

### Named Rules
**The Yellow Points Rule.** Yellow marks the one thing to look at or act on now: the clock, who is leading, what is selected, the action to take. It always carries ink text, and it is a text colour only on the purple ground.

**The Ink Or White Rule.** Text on white, lilac, yellow, green, an answer colour or a player colour is ink. Text on the purple ground, on red and on a game colour is white, except on the light yellow game colour, where the mark and title are ink.

**The Solid Reveal Rule.** At the reveal on the TV a wrong answer changes to solid lilac fills (pill `reveal-wrong`, letter `reveal-wrong-letter`, text muted, shadow removed) and the right one turns green. Wrong answers are not faded with opacity: a translucent pill would let the purple ground and its shapes show through.

**The One Colour Per Player Rule.** A player's colour is data set by the server and is used only as a flat fill that identifies that player. Do not tint or reassign it in the interface.

## Typography

**Display Font:** Figtree 900 (with system-ui, sans-serif)
**Body Font:** Figtree 500 and 700 (same stack)
**Label/Mono Font:** none; figures use Figtree with tabular numerals

**Character:** One friendly geometric sans doing everything. Weight 900 is the voice of the room: questions, answers, names, numbers. Weight 700 is the default for labels and controls. Weight 500 is for sentences that explain. The three weights are self-hosted from `@fontsource/figtree` (500, 700, 900); no other weight or style is loaded. Everything is sentence case; the only uppercase is the room-code field on the phone.

### Hierarchy
- **Hero** (900, 15vh, 0.9, -0.03em): the product name on the front of the main menu, white on the purple ground. Nowhere else.
- **Display** (900, 10vh, 0.98, -0.02em, balanced): the game title on the intro card. The room code is 12vh with 0.06em tracking; the pause word is 14vh; the name of a choice on the menu's front and the white heading of a menu screen are 6vh.
- **Headline** (900, 6.2vh, 1.06, -0.01em, balanced): the question. Steps down to 4.4vh for questions over 100 characters or with a picture, map or drawing, and to 3vh at weight 700 and 1.25 line height over 220 characters.
- **Title** (900, 4.6vh, -0.02em): the table heading, the game name in the lobby strip, the answer shown beside a picture.
- **Answer** (900, 4.8vh, 1.05): answer text and its letter; 3.1vh in the compact layout. A sub-line under an answer is 2.3vh, 700, muted.
- **Row** (900, 3.3vh): player names and points in the player list (the gain shown beside the points at the reveal is 0.62em, badges after a name 0.5em); table rows are 3.8vh; tile titles are 2.9vh.
- **Clock** (900, 4.6vh, tabular numerals): the countdown. Scores, gains and counters also use tabular numerals.
- **Label** (700, 3vh): the status pills top left (the first one is 900). Shelf tabs are 2.3vh, the selected one 900; the pills in a menu screen's header row are 2.6vh at 900. The player list header is 2.4vh in muted.
- **Body** (500, 2.4 to 3.4vh, 1.2 to 1.25, muted on white, white on the ground): game descriptions (3.4vh, capped at 44ch), the lobby strip text (2.6vh), the sentence under a menu choice (2.5vh), the fun fact (2.7vh, capped at 70ch), the labels in the join column (2.4vh), the hall-of-fame line there (2.1vh), the challenge strip (3.2vh, with its lead-in at 900).
- **Phone display** (900, 2.8rem, 1.0, -0.02em, balanced): the status headline. The join heading and the word to explain are 3.2rem; the slider value is 4rem.
- **Phone choice** (900, 1.5rem, 1.05): choice buttons, the primary button, the header name; choice letters are 1.6rem; typed text in a field is 1.6rem.
- **Phone label** (900, 1.3rem, 1.1): the one line above the input.
- **Phone body** (500, 1.3rem under a status headline, 0.95rem under a menu item; base 20px at 700): hints and supporting lines. Shelf headings in the phone menu are 1rem at 700, muted.
- **Operator** (700, 15px in the control strip, 16px in panels): the host's laptop controls. Panel titles are 26px and 18px at 900.

### Named Rules
**The Three Weights Rule.** 900 for what the room reads at a glance, 700 for labels and controls, 500 for explanatory sentences. No italic, no fourth weight.

**The Numbers Stay Put Rule.** Anything that counts (clock, points, gains, steppers, slider value) uses tabular numerals and changes in place.

## Layout

**TV.** A full-viewport grid that never scrolls: 4.5vh top, 3.4vw sides, 8.5vh bottom (the host's controls float in the bottom band), gaps of 3vh by 2.4vw. Two columns: the main area takes the remaining width and the player list is a 26vw card on the right, top-aligned, spanning both rows. The status pills and clock sit in the first row, left-aligned. In the main area the question card is at the top and the answer pills sit directly under it, one stack gap below; a picture, map or drawing, when there is one, fills the space between them; the intro card and the table are centred vertically instead. The stack gap is 2.4vh. Base size 2.8vh; every dimension is in `vh` or `vw`.

Answer pills sit in two columns with a 2vh by 1.2vw gap, at least 15vh tall; with a picture or more than four options they use the compact size (8.4vh, 3.1vh text). The player list sizes its rows as `min(8.6vh, 70vh / n)` and the table as `min(8.6vh, 58vh / n)`, so two to eight players always fit. A picture gives up width (58% maximum) once there is a result to show beside it; beside a picture the results stack as a column of equal-width rows (30vw maximum). A map takes the full width of the area, with its results in a wrapping row underneath. The table is as wide as the main area, capped at 150vh, and the player list is hidden while it is up.

**Main menu (lobby).** Takes over the whole grid as two columns: the menu and a 25vw join column. The front of the menu has two parts: the product name in hero type directly on the ground with the players as pills under it, and below it four large choices in a two by two grid (2vh by 1.1vw gap) that fill the remaining height: Party mix, Party custom, Party single and settings. The three party choices each open a screen of their own in the same column: a header row (a white "back" pill, the choice's name in white, and the actions at the right), then the shelf tabs (not on the mix screen), a four-column grid of game tiles in equal rows (2vh by 1.1vw gap), and a white strip that explains the game under the pointer. The join column is one full-height white card and stays put on every menu screen: the QR code at full column width, the address, the room code, and at the bottom the hall-of-fame line and the player count.

**Phone.** A full-height column (`100dvh`) that never scrolls: a header on the purple ground with the player's face, name and points, then one white card holding a label, the time bar and the input. 14px outer padding, 12px gaps, 16px inside the card, safe-area insets respected. Choices share the available height equally with 10px gaps; the primary button is full width at the bottom. Base size 20px. Two things may scroll: the phone's menu (face picker, team choice and, for the captain, the list of games under shelf headings) and the bet and steal sheets, which cover the card while they are open. Below the input the card can also carry the shop and the "next" button. The join form sits directly on the purple ground, centred, without the card.

**Host controls.** Fixed pixel sizes, centred at the bottom of the TV, independent of the `vh` scale. Panels float above them.

There are no breakpoints. The TV scales with the viewport; the phone is one fluid column.

## Elevation & Depth

Lifted. White surfaces float over the purple ground on soft, wide shadows tinted with `--shade`, never black. Inside a card depth is tonal: soft lilac rows on white. Three surfaces show a second sheet underneath: a translucent white edge with no blur directly below the card, which reads as a stack of two cards. Coloured, pressable things (tiles, the clock, the primary button) have a darker inner lip along the bottom edge that gives them thickness.

### Shadow Vocabulary
- **Card** (`box-shadow: 0 2.2vh 5vh rgb(var(--shade) / 0.5)`): every white card on the TV: player list, intro, table, join column, picture frame, map and drawing.
- **Second sheet** (`0 1.4vh 0 #ffffff59`, added to the card shadow): the question card and the lobby explanation strip on the TV; the phone card uses `0 16px 36px rgb(var(--shade) / 0.5), 0 10px 0 #ffffff59`.
- **Pill** (`box-shadow: 0 1.4vh 3vh rgb(var(--shade) / 0.4)`): answer pills, the answer beside a picture and the challenge strip. Smaller chips use `0 0.8vh 1.8vh rgb(var(--shade) / 0.35)`.
- **Tile** (`box-shadow: 0 1.6vh 3.2vh rgb(var(--shade) / 0.5), inset 0 -1vh 0 #00000033, inset 0 0.25vh 0 #ffffff59`): game tiles: drop shadow, dark bottom lip, light top edge. The four menu choices use the same shadow with a deeper lip (`inset 0 -1.2vh 0 #00000033`). The pills in a menu screen's header row float on `0 0.8vh 1.8vh rgb(var(--shade) / 0.4)`, and the yellow "start" pill adds a lip (`inset 0 -0.6vh 0 #00000026`).
- **Lip** (`inset 0 -0.8vh 0 #00000026` on the clock, `inset 0 -5px 0 #00000026` on the phone's primary button): thickness on yellow objects.
- **Drawn figures** (`filter: drop-shadow(0 1.4vh 1.6vh rgb(var(--shade) / 0.45))` on a character, `drop-shadow(0 0.6vh 0.6vh rgb(var(--shade) / 0.4))` on the crown): the same purple shadow following the drawn outline. Player faces carry no shadow.
- **Selected ring** (`box-shadow: 0 0 0 0.8vh var(--accent), 0 2.4vh 4vh rgb(var(--shade) / 0.6), inset 0 -1vh 0 #00000033`): a tile picked for a party. The selected pen swatch uses the same idea in purple with a white gap (`inset 0 0 0 2.5px var(--line), 0 0 0 3px var(--card), 0 0 0 6px var(--bg)`).
- **Outline** (`box-shadow: inset 0 0 0 2.5px var(--line)`): unpicked phone choices, fields inside the phone card, the drawing canvas on the phone. The accepted-answer ring is the same idea in green (`inset 0 0 0 0.5vh var(--good)`).
- **Host** (`0 6px 14px rgb(var(--shade) / 0.4)` on control buttons, `0 18px 44px rgb(var(--shade) / 0.6)` on panels, `0 10px 24px rgb(var(--shade) / 0.45)` on join-form fields).

### Named Rules
**The Purple Shadow Rule.** Drop shadows are `--shade` at 0.35 to 0.6 alpha, wide and soft. No black or grey drop shadows.

**The Second Sheet Rule.** The translucent white under-sheet belongs to the main card of a view: the question on the TV, the explanation strip in the lobby, the card on the phone. Rows, pills and secondary cards do not get one.

## Shapes

Everything is round. Cards and the four menu choices are 4vh, game tiles 3.4vh, picture frames 3vh, rows inside cards 2.2vh, answer pills 7.5vh, and chips, status pills, badges, buttons and bars are full pills (999px). On the phone the card is 28px, choices 34px, the status card 20px, fields and menu buttons 18px; host panels are 22px with 16px sections. Letters, dots, nudge buttons, pen swatches and the mark holders in the phone menu are circles. Form elements have their radius reset to zero globally and each styled control sets its own.

Borders are not used as lines. An outline is an inset ring (line lilac, or green for an accepted answer); separation inside a card is a lilac row on white with a gap.

The drawn vocabulary is small and flat. Marks are simple geometric figures in a 48 by 48 box, drawn in one colour (white on the game's colour, ink on the light yellow) with thick strokes of 4 to 7 units: a wheel, two overlapping circles, quote marks, a squiggle, three dots, a speech bubble, an arrow, and for kinds of quiz game a flag, a map pin, up and down arrows, a die, crossed swords and a crossed circle; newer party games add a fork in the road, a struck-through circle, a gauge and a grid of nine squares. Characters are drawn in a 200 by 200 box from three parts: one of eight flat bodies in the game's colour with softened corners (a blob, a rounded block, a ghost with a scalloped hem, an egg, a pebble, a rounded triangle, a hexagon, a cloud), one of four sets of eyes (two round, two small, one large, one uneven pair; white with ink pupils), and one of eight kinds of headgear in ink with occasional yellow details (none, a cap, an antenna, a top hat, a tuft, two ears, a bow, a beret). A game's place in the fixed list of games in `art.tsx` decides the combination, so each game has a character of its own. Player faces are the same figure without the sign: twelve fixed combinations of body, eyes and headgear, filled with the player's colour. A player may wear an uploaded picture instead; it is cropped to a circle with a thin ring in the player's colour. The mouth, brows and pupils are ink. The character holds up a sign at its top right: an ink rounded square with a white edge and the game's mark in white. The crown is the same language: a flat yellow shape with an ink outline. The background is one composed scatter of pluses, squiggles, outline triangles, outline circles and filled dots in `--deco`, with a 4px stroke, at mixed sizes and rotations. It is a single 1600 by 900 drawing that covers the viewport from its centre and never repeats, so a phone sees its middle strip. Above it lies a diagonal band of white at 7% (118 degrees, between 38% and 62%).

## Components

### Question card
The white card that carries the question: headline type, 4vh radius, the card shadow and the second sheet. It rises in over 0.3s. Line breaks in the question text are kept.

### Character
The signature. Every game has its own (see Shapes). It is 24vh on the intro card beside the game title, and 19vh, tilted 8 degrees, peeking over the top right of the question card (it is drawn behind the card, so only the top shows). It is not shown on the screen where a player picks the next game.
- **While the clock runs:** calm: a small curved smile, no brows, and the pupils drift on a 7s loop.
- **Last five seconds:** worried: slanted brows appear over the eyes, the mouth becomes a small round "o", and the whole character jitters (0.28s loop), unless the game is paused.
- **Reveal:** laughing: the mouth becomes a wide filled grin, and the character hops once (5vh up and back, 0.55s).
- It is decorative and hidden from assistive technology. It appears on the TV only.

### Player faces
A player's avatar: the character figure without a sign, in the player's colour, with the calm expression and wandering pupils, and no shadow. It is sized by its place (1.5em by default): 4vh in a lobby pill, 4.6vh in the player list, 5.4vh at the left end of a table bar, 40px in the phone header, 52px in place of the letter on a spectator's pick buttons. The phone menu has a picker: a six-column grid of the twelve faces on soft lilac tiles (16px radius); the selected tile is white with a 3px purple inner ring. Under the picker a quiet full-width button uploads a picture to wear instead; the picture is shown round, with a ring in the player's colour (0.12em), everywhere the face would be, and no tile is selected while it is worn.

### Answer pills (TV)
White pills in two columns, directly under the question card, at least 15vh tall with a 7.5vh radius, a round letter (10.5vh) in the answer's colour, ink letter, answer text in answer type.
- **Entrance:** each pill rises in over 0.3s, staggered 50ms, capped at 200ms from the fifth on.
- **Reveal, correct:** the pill turns green; its letter circle turns white.
- **Reveal, wrong:** solid lilac pill, deeper lilac letter, muted text, no shadow (the Solid Reveal Rule).
- **Who picked it:** chips at the right end: a pill in the player's colour with the name in ink, 2.2vh.
- **Compact:** 8.4vh pills, 3.1vh text, 6vh letters, used with a picture or more than four options.
- **Player options:** when an option is a player, the circle is that player's colour with no letter.

### Status pills and clock
A row of separate pills top left, 6vh tall, 3vh text. The first is white with purple 900 text (the shelf the game belongs to, or the product name between games); the following ones are an opaque light purple (`header-pill`) with white text (game and question count, a question title); a multiplier is a yellow pill with ink text. The clock is last: a taller yellow pill (8vh, at least 8.5vw) with ink 900 tabular figures and a bottom lip. It turns red with white figures for the last five seconds.

### Player list
A white card, 26vw wide, up for the whole game except while a table is shown. A muted header line (the title, and either "bodovi" or the room code). One soft lilac row per player: the player's face, the name, the points in tabular figures when the game is played for points, and a status dot. The status dot is a line-lilac ring while waiting and a solid green disc once the answer is in; at the reveal it is green for players who scored, and the points gained or lost on that question appear in small figures before the total, deep green for a gain and red for a loss (ink on the leader's row). The leader's row turns yellow. Badges after the name are small pills with white text: ink for superpowers held and a bet placed, red for a streak of three or more, purple for the number of spectators cheering for that player. A disconnected player's row drops to 45% opacity.

### Game tiles
The party screens of the main menu show game tiles: one shelf at a time on the custom and single screens, the drawn games on the mix screen. A tile is the game's full colour, laid out as two rows: the mark centred above (as tall as the space allows, 9.5vh at most) and the title below at 900, both white, or ink on the light yellow tile. Because the mark shrinks with the tile it never overlaps the name. A white pill top right marks a game played in pairs.
- **Hover / focus:** lifts 0.8vh over 0.15s, and the strip below the grid explains the game.
- **Picked for a party:** a 0.8vh yellow ring and a yellow circle top left with its order number. On the mix screen a click on a tile removes it from the draw; on the single screen a click starts the game.
- **Unavailable:** the fill is the game's colour mixed into a dull purple (`color-mix(in srgb, var(--c) 35%, #4a3a78)`), the title is white at 70%, the mark is hidden, and the reason sits across the top as a white chip (1.6vh radius) with ink text at 2.2vh.

### Shelf tabs
A wrapping row of pills on the purple ground between the header row and the tiles on the custom and single screens, one per shelf of games, 2.3vh text. Unselected tabs are the header-pill lilac with white text and lighten under the pointer; the selected tab is white with purple 900 text. On the custom screen a tab shows how many of its games are picked in a small yellow circle with an ink figure.

### Menu front
The product name in hero type, white, directly on the purple ground, with the players under it as soft lilac pills: face, name, the player's points in purple 900 once anybody has some, and ink badges with a word for the captain ("kapetan") and the team. Before anyone joins, one muted line stands in for the pills.

### Menu choices
Four large buttons in a two by two grid, built like game tiles at a bigger scale: a full colour from the game palette, 4vh radius, the tile shadow with a deeper lip, a 12vh mark at the left spanning both lines, the name at 6vh 900 and one sentence under it at 2.5vh 500, all white. They lift 0.8vh on hover and focus. The marks are a die for the mix, a checked list for custom, a play triangle for single and sliders for settings. The settings choice opens the settings panel; the other three open their screen.

### Menu screen header
The top row of a party screen, on the ground: a white "back" pill at the left, the choice's name in white at 6vh 900, and the actions pushed to the right as pills (2.6vh, 900, small purple shadow). "Shuffle" on the mix screen is white. "Start" with the count of picked games is yellow with a bottom lip on the mix and custom screens; while nothing is picked it is the header-pill lilac with white text at 70% and no shadow. This is the TV's primary action.

### Strip and join column
The strip pairs a title with one muted sentence. The join column stacks the QR code (2.4vh radius), a muted label, the address in ink 900, a muted label, the room code in purple at 12vh, and at the bottom a muted hall-of-fame line (2.1vh, names in ink 900) above the player count in a soft lilac box.

### Table
A white card with a title and one soft lilac row per player: muted rank, a pill-shaped bar in the player's colour whose width tracks the score (25% minimum) with the face and the name inside in ink, the gain in dark green (red for a loss), the total in ink. Rows shrink to fit eight players, re-rank by sliding vertically over 0.5s, and bars resize over the same time. On the final table the winner's row is yellow and, once the rows have settled, a small yellow crown with an ink outline (6vh wide, tilted 18 degrees) rises in over the left end of the winner's bar.

### Challenge strip
After a game in a party, a challenge for the player in last place: a yellow strip (3vh radius, pill shadow, at most 150vh wide) left-aligned above the table, with the player named in ink 900 and the challenge after it at 500. It rises in 0.9s after the table appears. On that player's phone it is the status card.

### Reactions
Emoji that players and spectators send from their phones. On the TV each one rises from below the bottom edge at a random horizontal position, 9vh tall, with the sender's name under it in a small white pill (2vh, ink 900), and flies off the top in about three seconds with a slight turn. They pass over everything except the pause overlay, take no pointer events and never hold the game up. On the phone they are a row of six soft lilac buttons (14px radius, 1.6rem) at the bottom of the card that shrink to 0.9 when pressed. This is the only place emoji appear, and they appear as what the players send, not as interface icons.

### Picking the next game
Between games in a party the player who picks sees no new component: the question card says who picks the next game, and the offered games are ordinary answer pills with letters. The character is absent on this screen.

### Results beside a question
The right answer is a green pill in title type. Collected answers are white pills (3vh) with a small shadow; an accepted one gets a green inner ring, a rejected one goes muted with the text struck through, and one the host can click turns soft lilac on hover. Beside a picture they stack as a column of equal-width rows (30vw maximum) with the text at the left and the figures at the right in tabular numerals. Under a map they run as a wrapping row, with the right answer as a smaller green pill (3.6vh) in line with them. A note line under the question is yellow 900 on the ground; the fun fact is white 500 on the ground and its space is reserved so the pills do not move when it arrives.

### Phone header and card
The header sits on the ground: the player's face (40px), the name in white 900, and the points in a yellow pill at the right. Below it one white card (28px radius, second sheet) holds everything else: the label, a 10px time bar (soft lilac track, purple fill, red in the last five seconds) and the input. Under the input the card can carry the shop, the bet button, the reaction row and the "next" button.

### Phone choices
White pills that share the card's height, outlined in line lilac, with a 52px round letter in the answer's colour.
- **Pressed:** scales to 0.98 for 80ms.
- **Picked / placed:** the pill turns purple with white text and its letter turns yellow; the others drop to 40% opacity. In ordering questions the letter circle shows the position.
- **After answering:** the choices stay on screen, no longer tappable, with the pick still purple and the others dimmed; the label above changes to say the answer was received and the jokers are hidden. A disabled choice keeps full opacity, so only the dimmed and removed states fade.
- **Removed by a joker:** 20% opacity, struck through.
- **Player options:** the whole pill is the player's colour, no outline, ink text.

### Buttons
- **Primary (phone):** a full-width yellow pill, ink 900, 16px padding, with a bottom lip.
- **Quiet / disabled:** soft lilac, no lip, full opacity; disabled text is muted. On the join form the disabled button is white at 25% with white text.
- **Small controls:** 48px round nudge buttons in soft lilac; joker pills in soft lilac, yellow when active; the bet button is a smaller quiet pill (10px padding, 1.1rem); the "lie" toggle turns red with white text; team buttons turn purple with white text when selected.
- **Host controls:** small white pills (8px 16px, 15px text) with a soft shadow; hover is line lilac; the primary one is yellow; the armed reset is red with white text. The strip rests at 75% opacity and comes to full on hover or focus so it does not compete with the game. Inside panels the buttons are soft lilac and the selected segment is yellow. In the main menu the strip carries only the score reset and the test-player button; starting a party and opening settings live in the menu itself.

### Inputs / Fields
- **Style:** inside the phone card, a soft lilac field with a line-lilac outline, 18px radius, ink 900 text at 1.6rem. On the join form the fields are white with a soft shadow instead, under white labels. The room-code field is centred, uppercase, with 0.25em tracking.
- **Focus:** the global 3px yellow outline, offset 3px.
- **Error:** a line of red text; on the join form it sits in a small white box.
- **Range and checkbox:** native controls tinted purple.

### Status card (phone)
What the phone shows when there is nothing to enter: a centred headline in phone-display type and one muted line. It fills green with ink text when the answer was right; when it was wrong only the headline turns red. After a typed, drawn or placed answer it reports that the answer was received; after a tap on a choice the choices stay on screen instead.

### Phone menu
The face picker with the picture upload under it, a two-column team picker and, for the captain, a list of games that starts with a "Party mix" entry (the die mark on its pink circle, title and line in ink) and continues grouped under small muted shelf headings: soft lilac buttons (18px radius) with a title and a muted line. A game row has the game's mark on a 44px circle of the game's colour (white, or ink on the light yellow). An unavailable game is muted with its reason in red.

### Shop and bets (phone)
Points at work. The shop is a soft lilac block (18px radius) at the bottom of the card with a muted heading and one white button per superpower (14px radius): its name, and its price in purple 900. A button the player cannot afford is disabled. The bet button opens a sheet that covers the whole card (white, 28px radius, may scroll): one muted sentence with the odds, a soft lilac row per player with the name and two white pill buttons for "right" and "wrong", and a quiet "back" button at the bottom. Once a bet is placed it is reported as one muted hint line. Stealing points uses the same sheet: one muted question, a row per other player with the name, the score in muted tabular figures and one white pill button.

### Spectator screen (phone)
Someone who joins a full room watches. The header has the name with "publika" and the spectator's points, without a face. The card asks whom to cheer for on each question, as ordinary choice pills with the player's face in place of the letter; otherwise it shows the status card. The reaction row is always at the bottom.

### Pictures, map and drawing
A picture sits in a white frame (3vh radius) at full available height; a hidden region is covered by a flat yellow rectangle, and a blur effect clears as time runs out. The map has a soft lilac sea and mid-lilac land with white borders and takes the full width on the TV; the target is a yellow disc ringed in ink, and each guess is a dart stuck in the map, with an ink tip and a shaft and flight in the player's colour, the player's name underneath in ink 900 with a white halo, and a dashed line in the player's colour to the target. On the phone the player's own dart is purple and has no name. The drawing surface is white on both screens. Above the canvas on the phone is a row of eight round pen swatches (up to 44px, outlined in line lilac): ink, red, blue, green, yellow, pink, brown and white, where white is the eraser and draws four times as wide. The selected swatch has a purple ring with a white gap.

### Overlay and toast
Pause covers everything with ink at 85% and one white word in display type. Connection loss is a red pill with white text at the top centre.

### Host panels
White floating panels (22px radius, 18px padding, a deep purple shadow) for settings and score correction, sized in pixels. Groups inside are soft lilac blocks with 16px radius; a switched-off category drops to 55% opacity.

## Do's and Don'ts

### Do:
- **Do** put anything the room reads on a white card or pill over the purple ground, with the card shadow in `--shade`. Only headings at display size, the fun fact and the yellow note are set directly on the ground, in white or yellow.
- **Do** change colours through the tokens in `:root`, and when a token changes, update the hand-written copies listed under Colors in the same pass.
- **Do** give a new game a place in the list of games in `art.tsx`; its place decides its colour and its character. Give it a mark of its own only if none of the existing kinds fits: one flat figure in the 48 by 48 box drawn with `currentColor`. If a new colour is too light for white, add it to the light list there so `tint()` puts ink on it.
- **Do** use yellow with ink text for the one thing to look at or act on, and red only for the last five seconds, losses, errors and destructive confirmation.
- **Do** show a wrong answer at the reveal with the solid lilac fills, and the right one in green.
- **Do** size anything on the TV in `vh` and `vw` from the 2.8vh base, and check it still fits without scrolling at eight players and six answers.
- **Do** bring new elements in with the existing rise (0.3s, `cubic-bezier(0.16, 1, 0.3, 1)`, 50ms stagger) and honour `prefers-reduced-motion`, which turns all animation and transitions off.
- **Do** use tabular numerals for anything that counts.
- **Do** show a player as their face in their colour wherever a player is named with room for it.
- **Do** keep the phone to one label, one input and one full-width yellow action inside the white card.

### Don't:
- **Don't** fade a wrong answer pill on the TV with opacity; the ground would show through it.
- **Don't** use black or grey drop shadows, or put the second sheet on rows, pills or secondary cards.
- **Don't** recolour, tint or reassign a player's colour.
- **Don't** put white text on yellow, green, an answer colour or a player colour, or ink text on the purple ground.
- **Don't** add a fourth weight, an italic or a second typeface, and don't set labels in uppercase.
- **Don't** draw borders as lines; use an inset ring or a lilac row with a gap.
- **Don't** add motion that makes the room wait: entrances stay at 0.3s, and the half-second table re-rank, the crown, the challenge strip and the character's hop are the only longer moves; reactions fly for about three seconds over the top without holding anything up.
- **Don't** build a second character system or give two games the same character; new figures, player faces included, use the existing bodies, eyes and headgear.
- **Don't** use emoji as icons or labels in the interface; they appear only as reactions the players send.
