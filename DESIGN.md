# Dizajn: „Ambalaža”

Izgled od 23. 11. 2026. Prethodni (ljubičasti) izgled s njegovim opisom spremljen je u `dizajn/v1-ljubicasti/`.

## Ideja

Omot starih slatkiša: ravne, glasne boje, debela crna linija i tvrda sjena. Svaka površina je „naljepnica” na
obojenoj podlozi; naslovi su debelim slovima ispisani ravno na podlogu, bez kartice.

## Boje (`web/src/styles.css`, `:root`)

| Uloga | Vrijednost |
|---|---|
| Podloga u izborniku i na prijavi (`--room`) | `#e8412c` rajčica |
| Podloga tijekom igre (`--room`) | `#0f8b8d` tirkizna |
| Tinta: tekst, obrub, sjena (`--ink`) | `#17130f` |
| Naljepnica (`--card`) i redak unutar nje (`--soft`) | `#fff3d6`, `#f8e2ae` |
| Naglasak: sat, vodeći, glavna radnja (`--accent`) | `#f7b500` senf |
| Isticanje na krem podlozi (`--bg`) | `#0b7375` |
| Točno / krivo (`--good`, `--bad`) | `#4fd08a`, `#c9102e` |
| Odgovori A–F (`.c0`–`.c5`) | `#ff5a4a` `#6fc3ff` `#f7b500` `#4fd08a` `#ff9ab0` `#ff8a1f` |

Boje igara i polica ostaju u `web/src/art.tsx`. Podloga ima blage zrake (`repeating-conic-gradient`).

## Slova

- **Bagel Fat One** (`--display`): naslovi, pitanje na TV-u, kod sobe. Ima samo jednu debljinu, zato
  `font-synthesis: none`.
  Font nema č, š, ž i đ, a ć mu je neispravan: ta slova i „ složena su od njegovih oblika u `web/src/fonts/bagel-hr.woff2`
  (`paket/slova-hr.py`; licenca OFL je uz font).
- **Rubik** 500/700/900: sve ostalo. Oba fonta dolaze iz npm paketa `@fontsource/*`, pa rade bez interneta.

## Naljepnica

Obrub i sjena crtaju se kao `box-shadow`, da se ništa ne pomiče: `--pop` (TV, velike površine), `--pop-s` (TV, male)
i `--pop-px` (mobitel). Kutovi su zaobljeni pravokutnici (oko 2,4vh na TV-u, 16–20px na mobitelu); posve okrugli su
samo mali žetoni i slova odgovora. Odabrana pločica ima trostruki prsten tinta–senf–tinta.

## Pravila

- Tekst na obojenoj podlozi je krem (`--card`), s tvrdom sjenom u tinti kad je naslov.
- Nema mekih sjena, prijelaza boja ni prozirnih kartica.
- TV se mjeri u `vh`/`vw` i ne skrola; mobitel u `px`/`rem`.

## Likovi

- **Igre su predmeti, bez lica:** svaka igra ima svoj predmet (`OBJECTS` u `web/src/objects.tsx`), npr. boksačke
  rukavice, olovku ili kovčeg. Nova igra bez predmeta dobiva kocke.
- **Igrači su gosti s licem:** dvanaest stvari s tuluma (`GUESTS`: pizza, limun, sladoled, balon…) u krugu boje igrača.
  Lice ima raspoloženje: smije se kad dobije bodove, snuždi se kad ih izgubi.
- Isti crtež svugdje: ravne boje, debeli obris `#17130f`, bez prijelaza.
- Vatromet i konfeti (`web/src/confetti.tsx`) su isti kružići s obrisom.
