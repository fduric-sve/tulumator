# Provjera brojki (higher-lower, geo-higher-lower, science-higher-lower, estimate, science-estimate)

Datum provjere: 16. 11. 2026.

**Ukupno: provjereno 285 pitanja · ispravljeno 20 · obrisano 1 · bez zasebne web-potvrde 9 (ostavljena, vidi dolje).**

| Datoteka | Provjereno | Ispravljeno | Obrisano | Bez web-potvrde |
|---|---|---|---|---|
| higher-lower.json | 56 | 3 | 0 | 2 |
| geo-higher-lower.json | 66 | 9 | 0 | 0 |
| science-higher-lower.json | 58 | 4 | 1 | 1 |
| estimate.json | 50 | 3 | 0 | 3 |
| science-estimate.json | 55 | 1 | 0 | 3 |

Smjer (više/niže) nije bio pogrešan ni u jednom pitanju prema zapisanim vrijednostima; izmjene su ispravci vrijednosti, pretijesni parovi i parovi u kojima se izvori ne slažu.

## Izmjene

- higher-lower.json, hl-005: površina Slovenije 20271 → 20273 km² (usklađeno s geo datotekom i popisom) — https://en.wikipedia.org/wiki/List_of_countries_and_dependencies_by_area
- higher-lower.json, hl-008: Učka 1401 → 1396 m (1401 m je s kulom na vrhu) — https://hr.wikipedia.org/wiki/U%C4%8Dka
- higher-lower.json, hl-015: površina Hvara 300 → 297 km² (usklađeno s gh-009) — https://en.wikipedia.org/wiki/List_of_islands_of_Croatia
- geo-higher-lower.json, gh-002: prompt vezan uz „2023., procjena UN-a”; Nigerija 220 → 228 mil., Rusija 144 → 145 mil. — https://en.wikipedia.org/wiki/List_of_countries_by_population_(United_Nations)
- geo-higher-lower.json, gh-015: prompt (UN 2023.); Meksiko 129 → 130 mil. — isti izvor
- geo-higher-lower.json, gh-016: prompt (UN 2023.); Brazil 216 → 211 mil., Indonezija 277 → 281 mil. — isti izvor
- geo-higher-lower.json, gh-017: prompt (UN 2023.); Njemačka 84 → 85 mil., Egipat 112 → 115 mil. — isti izvor
- geo-higher-lower.json, gh-034: samo prompt (UN 2023.), vrijednosti potvrđene — isti izvor
- geo-higher-lower.json, gh-042: par Kanada/Poljska pretijesan i izvori se ne slažu oko smjera (UN: 39,3 prema 38,8 mil.); Poljska zamijenjena Australijom (26 mil.), Kanada 40 → 39 mil. — isti izvor
- geo-higher-lower.json, gh-050: prompt (UN 2023.); Vijetnam 99 → 100 mil., Turska 85 → 87 mil. — isti izvor
- geo-higher-lower.json, gh-056: prompt (UN 2023.); Bangladeš 172 → 171 mil. — isti izvor
- geo-higher-lower.json, gh-028: Ženevsko jezero (581) i Balaton (592 km²) preblizu; Ženevsko zamijenjeno Gardskim jezerom (370 km²) — https://en.wikipedia.org/wiki/List_of_largest_lakes_of_Europe
- science-higher-lower.json, sh-001: grenlandski morski pas 270 → 272 godine (donja granica procjene) — https://en.wikipedia.org/wiki/Greenland_shark
- science-higher-lower.json, sh-007: domaća mačka (48 km/h, nepotvrđena procjena, preblizu Boltu) zamijenjena gepardom (110 km/h) — https://en.wikipedia.org/wiki/Fastest_animals
- science-higher-lower.json, sh-024: prompt „Godina patenta” → „Godina odobrenja patenta”; Edisonova žarulja 1879 → 1880 (prijava 4. 11. 1879., patent odobren 27. 1. 1880.) — https://en.wikipedia.org/wiki/Incandescent_light_bulb
- science-higher-lower.json, sh-029: OBRISANO (noj 70 / lav 80 km/h) — izvori se ne slažu: noj pouzdano 61, nepotvrđeno do 97; lav 48–59, najviše 74 km/h — https://en.wikipedia.org/wiki/Fastest_animals
- science-higher-lower.json, sh-041: Saturn (10,44 m/s²) zamijenjen Jupiterom (24,79 m/s²) — NASA za Saturn navodi 9,0, što bi okrenulo smjer — https://nssdc.gsfc.nasa.gov/planetary/factsheet/ i https://en.wikipedia.org/wiki/Jupiter
- estimate.json, es-002: prompt vezan uz „stanje 2026.” (193 potvrđeno) — https://en.wikipedia.org/wiki/Member_states_of_the_United_Nations
- estimate.json, es-009: 1244 → 1246 (79 otoka, 525 otočića, 642 hridi i grebena, Hrvatski hidrografski institut) — https://en.wikipedia.org/wiki/List_of_islands_of_Croatia
- estimate.json, es-033: prompt vezan uz „stanje 2026.” (54 potvrđeno) — https://en.wikipedia.org/wiki/United_Nations_Regional_Groups
- science-estimate.json, se-053: 92 → 93 min (ophod ISS-a oko 92,9 min) — https://en.wikipedia.org/wiki/International_Space_Station

## Ostavljeno bez zasebne web-potvrde (nije obrisano — vlasnik odlučuje)

- higher-lower.json, hl-027 (nogomet 11 igrača; ragbi 15 potvrđen) i hl-053 (engleska abeceda 26 slova; hrvatska 30 potvrđena) — definicijske činjenice, potvrđena samo jedna strana.
- science-higher-lower.json, sh-045 (kokoš 41 °C) — nađen samo slab izvor (106 °F u nastavnom listiću).
- estimate.json, es-013 (64 polja), es-030 (52 karte), es-043 (18 rupa) — definicijske činjenice, nisu tražene.
- science-estimate.json, se-047 (212 °F), se-055 (8 bitova) — definicije; se-005 (100 000 otkucaja na dan) — potvrđeno samo računski (oko 72/min).

## Napomene uz potvrđena pitanja (bez izmjene)

- Izvori se razlikuju u iznosu, ali ne u smjeru: Sava 945/990 km, Drava 710–749 km, Laba 1094/1112 km, Volga 3531 km, Viktorijino jezero 59 940–68 800 km², Kaspijsko jezero 371 000–389 000 km², Mont Blanc 4806/4810 m, Sljeme 1033/1035 m, Velika Britanija 209 331/218 634 km².
- Tijesni, ali u izvorima jednoznačni parovi: hl-022 (Kip slobode 93 m / Big Ben 96 m), gh-040 (Rumunjska / UK, oko 2 %), gh-044 (DR Kongo / Alžir, 1,5 %), gh-014 (Argentina / Kazahstan, 2 %), gh-020 (Fuji 3776 / Teide 3715 m), sh-056 (dan na Zemlji 24 h / Marsu 24,6 h).
- sh-002: gepard 110 km/h je unutar često navođenog raspona (109–121), pouzdano izmjereno 104 km/h.
- es-040: Mala Kapela — 5780 m je južna cijev, sjeverna je 5821 m.
- es-006: Burj Khalifa 828 m je arhitektonska visina (do vrha 829,8 m).
- Promjeri planeta u datotekama su srednji (Mars 6779, Uran 50 724, Neptun 49 244 km); NASA-ina tablica navodi ekvatorske.
