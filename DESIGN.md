# Dizajn: „Kino”

Izgled od 25. 12. 2026. Prethodni („Ambalaža”) je u povijesti gita, a ljubičasti u `dizajn/v1-ljubicasti/`. Prijedlozi između
kojih se biralo su u `dizajn/kino-prijedlozi.html`: izbornik je A, pitanja su D.

## Ideja

Taman ekran koji preuzme boju onoga što je na programu. U izborniku i u uvodu igra ispuni sliku: velik naslov lijevo, njezin
crtež desno, svjetlo u boji kategorije oko njega. Tijekom igre ista boja sjaji odozgo, pitanje je veliko i lijevo, a odgovori su
retci preko cijele širine. Kad stignu glasovi, boja retka naraste do njegova udjela, a točan pozeleni.

## Boje (`web/src/styles.css`, `:root`; kategorije u `WALLS`, `web/src/art.tsx`)

| Uloga | Vrijednost |
|---|---|
| Pozadina (`--night`), traka pri dnu (`--bar`) | `#15101f`, `#221a31` |
| Boja ekrana (`--room`) | boja kategorije; bez nje `#6a45c9` |
| Površina (`--fill`, `--fill-2`) | bijela s 8 i 15 % |
| Odabrano i glavna radnja | bijelo s tekstom `--dark` `#0b0c11` |
| Komentator, vrijeme, napredak (`--lilac`) | `#cdb4ff` |
| Točno / krivo (`--good`, `--bad`) | `#3ddc84`, `#ff5d73` |
| Vodeći, izazov, preokret (`--gold`) | `#ffc233` |
| Odgovori (`.c0`–`.c5`), isti na TV-u i mobitelu | `#ff5d73` `#4aa3ff` `#ffc233` `#3ddc84` `#c58bff` `#ff9a4d` |

## Slova

- **Bricolage Grotesque** 800 (`--display`), gusto složen: naslovi igara, pitanja, sat, kod sobe.
- **Onest** 500/600/700: odgovori i sve ostalo.
- **Rubik** 900: samo brojke i slova na crtežima. Sva tri su iz npm paketa, pa rade bez interneta.

## Pravila

- Obris imaju samo crteži. Ostalo su ravne, zaobljene plohe bez obruba i sjena.
- Najviše jedan bijeli gumb na ekranu: ono što se najčešće želi.
- TV se mjeri u `cqh`/`cqw` unutar kadra 16:9 i ne skrola; mobitel u `px`/`rem`.
- Traka pri dnu pripada komentatoru (val i rečenica) i igračima. U tablici i utrci igrači su već na ekranu, pa ih u traci nema.
- `prefers-reduced-motion` gasi njihanje, val i prijelaz iz izbornika u igru.
- Rečenice komentatora (`web/src/narrator.tsx`) ne otkrivaju ničiji rod, a imena su uvijek u nominativu.

## Likovi

- **Igre su predmeti, bez lica:** svaka igra ima svoj predmet (`OBJECTS` u `web/src/objects.tsx`), npr. boksačke
  rukavice, olovku ili kovčeg. Nova igra bez predmeta dobiva kocke.
- **Igrači su gosti s licem:** dvanaest stvari s tuluma (`GUESTS`: pizza, limun, sladoled, balon…) u krugu boje igrača.
  Lice ima raspoloženje: smije se kad dobije bodove, snuždi se kad ih izgubi.
- Isti crtež svugdje: ravne boje, debeli obris `#17130f`, bez prijelaza.
- Vatromet i konfeti (`web/src/confetti.tsx`) su isti kružići s obrisom.
