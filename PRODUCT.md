# Product

<!-- impeccable:product-schema 1 -->

## Platform

web

## Users

A group of 2 to 8 friends (typically 6) in one living room, playing for fun. One of them set the game up and usually also plays.
Private use for the owner's own circle; not a public product. (Confirmed by the owner, 13 Nov 2026.)

## Product Purpose

A Jackbox-style party quiz for an evening at home. A laptop connected to the TV is the shared screen; everyone's phone is their controller.
Success is an evening that runs itself: nobody has to walk to the laptop, nobody is confused about what to do, and the room reacts to the TV.

## Positioning

The owner's own game with the owner's own questions: content lives in plain JSON files, in Croatian, about things this group knows and cares about.

## Operating Context

- **TV screen** (`/host`): read from about three metres, by several people at once, in a room that is usually dim. Shows the lobby with a QR code,
  the category wheel, questions, timers, reveals and the scoreboard. No scrolling, one question on screen at a time.
- **Phone** (`/play`): used with one hand, glanced at between looks at the TV. Shows only the input and a short label; the question text is on the TV.
- The evening goes category by category: a wheel picks the category, a few mini-games are played, then the scoreboard.
- The first player to join can move the game on from their phone.

## Capabilities and Constraints

- UI text is Croatian. Code, identifiers and comments are English.
- Every player has a colour that follows them through the whole game; answer options are colour-coded on both screens.
- The server is the source of truth; clients only render state. No accounts, no database.
- 17 game mechanics share one generic TV view and nine phone input types, so a new look must work for all of them, including pictures, a map and a drawing canvas.
- Phones on a home network use plain HTTP unless the game is tunnelled or hosted.

## Brand Commitments

- Name: "Tulumator" (until 2 Dec 2026: "Party večer"). No logo or other identity assets exist.
- The owner pinned the look on 15 Nov 2026 from two reference images and sketches: a purple ground with white rounded cards,
  scattered shapes, a character per game and category, and points always visible on the TV. It must feel like a party game and
  well made. This replaces the earlier objections to purple and to a playful tone.
- The owner is not yet sure about the colours; expect the palette to change.
- Must not add effects that slow the game down between questions.

## Evidence on Hand

- 54 games under `content/` (Croatian, with an English mirror in `content/en/`); the questions were fact-checked against online sources (notes in `provjera/`) but the owner should still read them through.
- Flags and country outlines in `content/media/` are drawn by script; the other images there are test cards the owner will replace.
- No photography, illustration or brand artwork exists.

## Product Principles

1. The TV is the stage; the phone is a prop. Attention belongs on the TV.
2. The game must never wait on the interface: transitions serve the pace of the evening.
3. Legible from the sofa beats clever.
4. The group's own content is the star; the frame should make their questions look good.
