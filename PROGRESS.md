# Stanje razvoja

Zadnje ažuriranje: 7. 12. 2026. Svih šest faza je implementirano, a nakon njih i nadogradnja s kategorijama.

## Sažetak

| Faza | Stanje | Testovi |
|---|---|---|
| 1. Jezgra i klasični kviz | gotovo | prolaze |
| 2. Tipovi unosa i tekstualne igre | gotovo | prolaze |
| 3. Igre u kojima sadržaj pišu igrači | gotovo | prolaze |
| 4. Mehanike preko cijele igre | gotovo | prolaze |
| 5. Slike | gotovo | prolaze |
| 6. Dodaci | gotovo | prolaze |

`npm test`: 96 od 96. Sadržaj: 50 igara (17 mehanika) u 10 kategorija, 25 testnih slika, 15 zastava i 12 obrisa država.

## Kino, kategorije i komentator (25. 12. 2026., grana `ispeglano`)

- **Izgled:** vlasnik je odabrao izbornik „Kino A” i pitanja „Kino D” (`dizajn/kino-prijedlozi.html`); opis je u `DESIGN.md`.
  Likovi igara i gostiju su isti.
- **Izbornik:** remix, custom i single party su sada jedan ekran. Igra se pokrene odmah ili se doda u večer.
- **Kategorije:** osam, svaka igra u jednoj, redoslijed je stalan. „Party igre” i „Ekipa” su razdijeljene na Koliko se znamo i
  Blef i mašta.
- **Komentator** čita pitanja i komentira (`web/src/narrator.tsx`, `spoken.ts`; provjera `paket/check-spoken.mjs`).
- **Mobitel:** nakon otkrivanja i uz tablicu vide se prva tri mjesta i vlastiti redak.

Nije provjereno: pravi TV i mobiteli, Edgeovi online glasovi. Paket u `dist/` je i dalje star.

## Osam novih igara u parovima (25. 12. 2026., grana `ispeglano`)

- Telepatija, Poznaješ li partnera?, Slijepi labirint, Bomba i Crtaj po uputama su nove mehanike (`server/Game/TeamRounds.cs`,
  `web/src/team.tsx`). Pjevušilica i Zabranjene riječi su `explain`, a Nabrojite zajedno je `list` sa zajedničkim popisom.
- Korak s više odgovora sada završi i prije isteka vremena ako nitko više nema što upisati (svi izašli iz labirinta).
- Ispravljeno usput: u Objasni riječ i Pantomimi poslužitelj više ne bi prihvatio pogodak igrača koji nije u timu na redu.
- Testovi: `server.Tests/TeamTests.cs`. Isprobano u pregledniku s četiri i šest igrača; ne na pravim mobitelima.

## Peglanje izgleda pred Novu godinu (24. 12. 2026.)

Na zahtjev vlasnika pregledana je cijela igra; popravljeno je samo ono što je bilo neispravno ili teško čitljivo.

- **Hrvatska slova u naslovima:** naslovni font nema č, š, ž, đ (dolazila su iz drugog fonta), a kod ć je kvačica sjedala na
  sljedeće slovo („sljedecú”). Sada postoje prava slova u istom stilu (`paket/slova-hr.py`).
- **Konfete** na konačnoj tablici su prave (`web/src/confetti.tsx`): dva topa, boje igrača, gotovo za oko sedam sekundi.
- **TV:** veći odgovori; imena uz odgovor se više ne režu i imaju obrub (zeleno ime na zelenom se nije vidjelo); duga imena
  stanu u popis igrača; lica se vide na trakama tablice; do šest igara u Remixu ima velike pločice.

Provjereno u pregledniku s osam igrača: jedan cijeli party (Klasični kviz, Karta, Zastave, Blef, finale; prije ispravaka) i djelomično Zapamti
niz, Najbolji crtež, Mini-igre, Poredaj (nakon njih); svih 853 pitanja s ponuđenim odgovorima stane i s osam imena na jednom odgovoru.
Nije provjereno: pravi TV i mobiteli, engleski, ostale igre. Paket u `dist/` je i dalje star.

## Novi likovi, ponoć i više pitanja (24. 12. 2026.)

- **Likovi:** igre su predmeti bez lica, igrači su gosti s licem (`web/src/objects.tsx`, prijedlozi u
  `dizajn/likovi-prijedlozi.html`).
- **Ponoć** (`web/src/midnight.tsx`), **napeto otkrivanje** (`HoldUntil` u stanju sobe) i **živ ekran** dok ekipa crta i piše.
- **Glazba:** četiri CC0 pjesme, u petlji, uključene od početka.
- **Ispravak:** ako je u Najboljem crtežu nekome ispao mobitel, crtanje bi svima završilo nakon pet sekundi. Sad traje do kraja.
- **Bilo koja mreža:** `Tulumator.exe` sam otvori internetsku adresu preko `cloudflared` (`server/Tunnel.cs`), a bez interneta
  ostaje na Wi-Fi-ju.

## Nakon prve probe (24. 12. 2026.)

- **Manje igara, manje polica:** 51 → 46 igara u izborniku i 11 → 8 polica (popis spojenih i maknutih je u README-u).
- **Mini-igre** imaju svoju policu i sedam novih vrsta: strelice, brojevi redom, uljez, lažljive boje, nišan, semafor i novčići.
- **Više vremena za čitanje:** 10 s prije igara na pokret, 7 s prije novih; uputa je velika na mobitelu i TV-u.
- **Povuci odgovor** i **drugačiji redoslijed odgovora** na svakom mobitelu. QR kod je proziran.
- Nije isprobano na pravim mobitelima: osjetljivost semafora i novčića je procijenjena, potez prstom provjeren samo mišem.
- **Pitanja:** 485 novih, na hrvatskom i engleskom, među njima cijela 2026. (SP, Eurovizija, Oscari, Artemis II) i novogodišnji
  običaji. Izvori i postupak: `provjera/nova-pitanja.md`.

## Ispravci nakon pregleda cijele aplikacije (7. 12. 2026.)

Vlasnik je nakon pregleda tražio „ispravi sve”. Projekt je od sada u gitu; stanje prije ispravaka je commit `aeee9e7`.

- **Bodovanje:** ljestvica bodova po blizini više se ne udvostručuje pri učitavanju postavki (7. i 8. najbliži dobivali su
  kao 1. i 2.); Radije bih ne plaća neriješeno; Asocijacije broje različite pogođene riječi tima; Dvoboj 0:0 ne plaća
  nikoga, a ostali igrači odgovaraju za 100 bodova; Blef, Tko od nas, Čiji je odgovor i Loše opiši sam traže troje.
- **Pravila:** supermoći samo u prvom koraku pitanja; oklade i ulog samo gdje se može pogriješiti; Jesam li najbliže?
  („Da” 500, „Ne” 100); Više ili niže kreće od 300; Ispadanje daje 250 ispalima; Varalica se izmjenjuje; Čiji je odgovor
  otkriva sve autore na kraju; Loše opiši sam plaća autora samo kad pogodi dio igrača; Objasni riječ i Asocijacije
  preskaču odspojene.
- **Upis teksta:** zamjena susjednih slova je jedna greška, kratki odgovori moraju biti točni, Nabroji prvo traži točan pojam.
- **Mobitel:** provjera veze nakon buđenja, kraći rokovi veze (3 s / 10 s), vidljivo „ne mogu se spojiti”, tipkovnica ne
  prekriva „Pošalji”, nema osvježavanja povlačenjem, Spoji put prati brze poteze, crtanje prati jedan prst, potvrda prije
  pokretanja igre s kapetanova mobitela.
- **TV:** „Klikni za zvuk” dok je zvuk zaključan, osam igrača stane iznad malog QR koda, upute su krem umjesto žute,
  riječi se ne lome usred riječi, prečaci Razmak/Enter i P, stranica za grešku s „Osvježi”.
- **Sadržaj:** 106 ponovljenih pitanja maknuto (HR; ista u EN), izmišljene vijesti prepisane u pune rečenice, položaj
  točnog odgovora izjednačen u šest kvizova, anagrami s dva rješenja, Pogodi godinu (rasponi klizača, polica Opće znanje),
  Google nastavak je sada igra tipa „Misli kao ekipa” među Party igrama, oznaka `placeholder` je maknuta.
- **Ostalo:** fontovi samo latinični (CSS 170 → 50 kB), sažimanje odgovora poslužitelja, karta se učitava za uvoda igre.

Provjereno: testovi 162/162, `node paket/check-content.cjs` (0 grešaka), `node paket/check-en.cjs`, provjera engleskog
sučelja; u pregledniku Blef s osam igrača, Dvoboj i Čiji je odgovor do kraja, čip za zvuk, prečaci. Nije provjereno:
ništa na pravom mobitelu ni TV-u (tipkovnica, buđenje, zvuk na iPhoneu, povlačenje na Androidu, crtanje, Spoji put).

Naknadno, isti dan, na zahtjev vlasnika: mobitel pokazuje poslani odgovor (`Sent` u stanju); kapetan može prekinuti
igru s mobitela (`PlayerReset`); odspojeni igrač može se maknuti između igara („Makni” u prozoru Bodovi ±, `Removable`);
iz starog kviz-rasporeda maknuto je sve što nitko ne koristi (`GamesPerCategory`, `RecommendedPlaylist`, `LastPicks`,
`StartGame`, kolo). `Room.Start` i `Config.Playlist` ostaju kao način na koji testovi slažu igre. Mehanike `caption`,
`words` i `worst` ostaju jer se njihove igre vraćaju premještanjem datoteke iz `content/maknuto`. Testovi 165/165;
sva tri dodatka provjerena u pregledniku. Paket `dist/Tulumator` je ponovno složen.

## Mini-igre (grana `mini-igre`, 7. 12. 2026.)

Vlasnik je tražio mini-igre u stilu Mario Partyja, po mogućnosti s pokretom mobitela. Radi se na grani `mini-igre`;
`main` i paket u `dist/` ostaju verzija bez njih.

- Mobitel sam mjeri (dodire, vrijeme, pokret) i javlja broj; poslužitelj samo rangira (`MiniRound`, hub `Progress`).
- Sedam vrsta: tap, catch, timing, reaction (na dodir) te shake, still, tilt (na pokret). Sadržaj: `content/mini.json`.
- Igra se kao zasebna igra „Mini-igre” i, uz prekidač u Dodacima, kao kratka igra nakon svake tablice. Stari „Brzi
  prsti” uz tablicu su maknuti; zamjenjuje ih vrsta reaction.
- Igre na pokret biraju se samo kad su svi spojeni mobiteli potvrdili senzore (gumb „Uključi igre na pokret” u
  izborniku na mobitelu); senzori rade samo preko HTTPS-a. Stranica `/senzori` pokazuje što mobitel daje.
- Pauza i „+15 s” ne rade dok mini-igra traje, jer mobiteli mjere po svom satu.

Provjereno: testovi 191/191; u pregledniku četiri mini-igre na dodir do tablice, odbrojavanje i utrka na TV-u,
mini-igra između dviju igara u partyju, stranica `/senzori`. Na pravim mobitelima (8. 12. 2026., preko HTTPS tunela):
senzori rade i na iOS-u i na Androidu. Nije provjereno: same igre na pokret, pa su osjetljivost trešnje, mirovanja i
brzina kuglice nagađanje.

## Šest dodataka (7. 12. 2026.)

Vlasnik je s popisa prijedloga odabrao: Foto-izazov, preokrete, uređivač vlastitih pitanja, igru bez TV-a, težinu
pitanja i „svi protiv igre”. Opis je u README-u, odjeljak „Dodaci koje sam uključuješ”. Sve što mijenja tijek večeri
je isključeno dok se ne uključi.

- Poslužitelj: `PhotoRound` (slika stiže preko `POST /photo/{soba}`, ne kroz hub), preokreti vezani uz igru koja se
  igra, `IRoundType.OwnForm` i `Par`, vlastita pitanja u `data/own` (`OwnPath`), `question` u stanju mobitela kad je
  `NoTv`, `level` na pitanjima, zajednički cilj.
- Stranice: `web/src/own.tsx` (uređivač), unos „photo”, umanjeni TV na mobitelu.
- Sadržaj: `photo.json` (50 zadataka, HR i EN), `level` na 1460 pitanja u 25 kvizova.

Odluke koje sam donio sam: „svi protiv igre” je zajednički cilj uz svaku igru, ne posebna igra; vlastita pitanja nemaju
težinu; cilj i par po vrsti igre su procjena; uređivač ne podržava igre čija pitanja traže više od pet jednostavnih
polja (karta, poredaj, više ili niže, nabroji…); dok je uređivač otvoren, QR stupac se sklanja da forma ima mjesta.

Provjereno: testovi 183/183, provjere sadržaja i engleskog sučelja; u pregledniku uređivač (spremanje, brisanje),
Foto-izazov od slikanja do tablice, karta preokreta i zajednički cilj na tablici, igra bez TV-a na mobitelu 360×640.
Nije provjereno: kamera na pravom mobitelu, učinak svakog preokreta na ekranu (samo testovi), težina u igri, crtanje
uživo bez TV-a, tablica s osam igrača uz izazov, preokret, cilj i Brze prste odjednom (tekst je tada vjerojatno presitan).

## Četiri para igara spojena: 54 → 50 (7. 12. 2026.)

Na zahtjev vlasnika: Više ili niže + geografija, Procjena + znanost, Misli kao ekipa + Google nastavak, Karta Europe +
svijeta (sada „Karta”). Nijedno pitanje nije izgubljeno (3957 HR, 3840 EN). Popis je u README-u. Polica Geografija ima
četiri igre, Znanost i priroda jednu (Znanstveni kviz), Internet i riječi dvije. Testovi 175/175, obje provjere sadržaja
prolaze. Nije odigrano u pregledniku: Karta s pitanjima iz oba područja.

## Da večer teče sama (7. 12. 2026.)

Vlasnik je tražio svih petnaest prijedloga za lakše igranje. Popis je u README-u, odjeljak „Da večer teče sama”.

- Poslužitelj: `autoAt` (automatsko Dalje, odvojeno od `Deadline`), `Room.Dropped` i pet sekundi počeka, `AnyoneNext`,
  `SetLeader`, `AddTime`, `Who`, postavke i sobe na disku (`SettingsPath`, `RoomsPath`; `Room.Export/Restore/Resume`),
  `howTo`/`bestMin`/`bestMax` u datotekama igara, razigravanje (jedno pitanje iz finala, +1 bod).
- Stranice: `web/src/party.ts` (jedno dijeljenje igara za TV i mobitel), `web/src/picture.ts` (slika rezultata),
  vlastiti zvukovi u `sound.ts`.
- Sadržaj: upute za sve 54 igre (HR) i 52 (EN); preporučeni broj igrača za 21 igru.

Odluke koje sam donio sam: pravu glazbu nisam dodavao (datoteke bira vlasnik), samo podršku za nju; botovi se ne
spremaju u sobu na disku; bodovi igre koja je bila u tijeku kad se poslužitelj ugasio se gube i igra kreće ispočetka;
probnog pitanja prije igre nema, samo upute.

Provjereno: testovi 175/175, provjere sadržaja i engleskog sučelja; u pregledniku postavke, vrata s Wi-Fi kodom, Remix
s gotovim izborima, oznake broja igrača, uvod s uputama na TV-u i mobitelu, automatsko Dalje, gašenje poslužitelja
usred partyja i povratak, povratak imenom, nepostojeća soba. Nije provjereno: ništa na pravom mobitelu (vibracija,
dijeljenje slike, skeniranje Wi-Fi koda), vlastiti zvukovi (nema datoteka), razigravanje na ekranu (samo test).

## Dorade za glatku večer (3. 12. 2026.)

Vlasnik je tražio sve s popisa prijedloga. Napravljeno:

- **Izbacivanje igrača:** × uz svakog igrača u glavnom izborniku (ne samo uz botove). Mobitel izbačenog vraća se na
  upis imena. Usred igre se ne može: igra računa na svoje igrače.
- **Računalo ne spava:** poslužitelj na Windowsu traži da sustav i ekran ostanu budni dok radi (`SetThreadExecutionState`).
- **Mobiteli ne spavaju:** preko HTTP-a nema Wake Locka, pa se tamo vrti nevidljivi video u petlji (paket `nosleep.js`,
  MIT, dodan u `web/package.json`). Pokreće ga svaki dodir.
- **Jednostavan početak:** nova soba ima isključene supermoći i oklade, ulog na kraju, glasanje za igru i Brze prste.
  U Postavkama su pod novom temom „Dodaci”. Ostaje: zadnji bira igru, izazovi, finale, niz.
- **Bonus za brzinu** je za upisane odgovore prepolovljen (500 + do 250), da znanje vrijedi više od brzog tipkanja.
  Vrijedi za kviz s upisom; u crtanju i objašnjavanju brzina je i dalje sama igra.
- **Isti bodovi dijele mjesto** na tablicama i na mobitelu; na završnoj tablici krunu dobivaju svi prvi.
- **Procjena trajanja** uz „Pokreni” („oko 14 min”). Gruba je: računa se iz sata i broja pitanja.
- **„Još jednom, iste igre”** na završnom ekranu: isti party, nova pitanja, bodovi od nule.
- **Hitovi večeri:** druga stranica završnog ekrana s najboljim crtežima (Crtanje, Najbolji crtež) i lažima koje su
  prevarile najviše igrača (Blef). Gumb se vidi samo kad ima što pokazati.
- **Zastave i obrisi:** 33 nove zastave i 24 nova obrisa (sada 48 i 36). Crta ih
  `provjera/nacrtaj-zastave-i-obrise.cjs`: zastave su jednostavni oblici, obrisi dolaze iz karte svijeta koja je već u
  igri. Ništa nije preuzeto s interneta.
- **Pomoć na vratima:** dok je soba prazna, ispod QR koda piše što provjeriti ako se stranica ne otvara (Wi-Fi, vatrozid).
- **Engleski:** `paket/check-ui-en.cjs` odigra sve engleske igre s botovima i ispiše hrvatski tekst koji stranica ne bi
  prevela. Našao je i popravljeni su: „više ili niže?”, poruke Eliminacije, „Igra 1/6”, „niz”, „bodovi ×”, „+500 bodova”.

Odluke koje sam donio sam: što je „jednostavan početak” (gore); bonus se polovi, ne ukida; izbacivanje samo u
izborniku; prazna soba na vratima pokazuje pomoć umjesto dvorane slavnih (nema mjesta za oboje).

Ispravak ranije tvrdnje: karta na mobitelu već ima povećavanje (+ / −), a `PROCITAJ.txt` je vatrozid već spominjao.

Provjereno: testovi 126/126; u pregledniku izbacivanje i povratak igrača, Dodaci, procjena trajanja, cijeli party
(Varalica, Najbolji crtež, Zastave, finale) do završne tablice, Hitovi večeri, početni ekran na engleskom, izgled
svih novih zastava i obrisa. Nije provjereno: drži li video mobitele budnima (nema pravih mobitela), ostaje li
laptop budan (kod je jedan poziv Windowsu, nisam čekao da zaspi), „Još jednom” u pregledniku (samo test), izjednačeni
bodovi na ekranu (samo kod), hitovi s Blefom. Brojevi u engleskoj verziji i dalje koriste hrvatski zapis (238.397 km²).

## Provjera činjenica koje su označili prevoditelji (3. 12. 2026.)

Provjereno 25 označenih pitanja; pet na internetu (Vatikan, Prelog, Zaustavite Zemlju, Tek je 12 sati, Barbara Matić),
ostala po općem znanju. Nijedan odgovor nije bio kriv. Izmjene: sq-017 sada kaže da je Prelog gimnaziju završio u
Zagrebu (studirao je u Pragu); wg-007 (Vatikan, 49 ha) dobio je napomenu da se često navodi i 44 ha; iz engleske
verzije izbačeno je ws-042 (uzrečica Mladena Delića).

## Engleska verzija (Partynator) i nove Postavke (3. 12. 2026.)

- **Jezik** se bira u Postavkama (Hrvatski / English) i vrijedi za cijelu sobu: TV, mobitele i pitanja. Na engleskom
  se igra zove Partynator. Poslužitelj: `GameConfig.Language`, druga knjižnica igara iz `content/en`, `Lang` u stanju.
- **Sučelje** se prevodi u pregledniku (`web/src/i18n.ts`): svaki tekst koji dođe na stranicu, naš ili s poslužitelja,
  prevodi se po hrvatskom izvorniku (rječnik cijelih tekstova i pravila za tekstove s imenima i brojevima). Tekst koji
  nije u rječniku ostaje hrvatski.
- **Pitanja:** 52 od 54 igre prevedene su u `content/en` (iste datoteke, isti id-jevi pitanja). Prevodilo je osam
  pomoćnih agenata; `node paket/check-en.cjs` uspoređuje oblik prijevoda s izvornikom. Bez engleske verzije su
  Hrvatski prijevod naslova i Google nastavak. Izostavljeno je 8 pitanja koja imaju smisla samo na hrvatskom
  (7 domaćih pojmova u Varalici, 1 u Misli kao ekipa). Anagrami su nove engleske riječi, ne prijevodi.
- **Postavke** su po izboru vlasnika „Kategorije”: teme kao velike trake slijeva (Tempo, Bodovi, Tijek partyja, Zvuk,
  Izazovi, Jezik), svaka sa sažetkom stanja, a desno otvorena tema s velikim prekidačima.

Odluke koje sam donio sam: sučelje se prevodi u pregledniku umjesto da se svaki tekst na poslužitelju piše dvojezično;
QR kod u engleskoj sobi nosi `&lang=en` da mobitel i prije prijave bude na engleskom; pitanja o Hrvatskoj su prevedena,
ne izbačena.

Provjereno: testovi 123/123 (botovi odigraju svaku englesku igru); u pregledniku prebacivanje jezika, početni ekran,
Postavke, izbornik igara, jedno pitanje kviza i mobitel na engleskom. Nije provjereno: prijevodi pitanja nisu ručno
čitani; većina igara nije odigrana na engleskom, pa se u nekima može pojaviti hrvatski tekst koji rječnik ne pokriva;
činjenice koje su prevoditelji označili kao sumnjive nisu provjeravane.

## TV slika uvijek 16:9 i cijeli zaslon (3. 12. 2026.)

Vlasnik je prijavio da sadržaj ispada iz kartica kad prozor nije 16:9. TV ekran je sada najveći okvir 16:9 koji stane
u prozor (u sredini), a sve mjere na njemu su `cqh`/`cqw` umjesto `vh`/`vw`; mobitel se ne mijenja. Među kontrolama
voditelja je gumb „Cijeli zaslon” (Esc vraća). Provjereno u pregledniku na prozoru 1100x900 i 1900x700 te prijava na
mobitelu. Paket `dist/Tulumator` još nema ovu izmjenu (exe je bio upaljen pa se nije mogao složiti).

## Tulumator.exe (3. 12. 2026.)

`npm run package` (skripta `paket/pakiraj.js`) slaže `dist/Tulumator` i `dist/Tulumator.zip`: jedan Tulumator.exe (bez
instalacije .NET-a), uz njega `wwwroot`, `content`, `appsettings.json` i `PROCITAJ.txt`. Dvoklik pokreće igru i sam otvara
preglednik na /host (postavka `OpenBrowser` u appsettings.json paketa). Stari paket `dist/PartyVecer` je obrisan.
Provjereno: exe iz paketa poslužuje /host i slike. Nije provjereno: dvoklik iz Explorera, drugo računalo, mobiteli.

## Manje igara: 70 → 54 (2. 12. 2026.)

Na zahtjev vlasnika maknute su i spojene igre s popisa iz analize; popis je u README-u. Ništa nije obrisano: datoteke
su u `content/maknuto/`. Prazna soba sada prikazuje sve igre (da se mogu razgledati), ali nijedna ne kreće bez igrača.

Odluke koje sam donio sam:
- Ostala je Jesam li najbliže? (radi i s dvoje), a pitanja igre Tko je najdalje? prelivena su u nju.
- Pogodi godinu ostaje na polici Povijest iako sada ima i sportska i glazbena pitanja.
- Točno ili netočno dobiva 10 sekundi po tvrdnji (prije 7), jer su povijesne tvrdnje i naslovi dulji.
- Nova igra Poredaj je u Općem znanju. Police Povijest i Sport sada imaju po malo igara, a polica Slike je prazna pa
  se ne prikazuje.
- Tipovi igara "caption", "words" i "worst" ostaju u kodu bez sadržaja.

Testovi 121/121.

## Tulumator, botovi, postavke (2. 12. 2026.)

- Igra se zove **Tulumator** (naslov, TV, mobitel, README). Mapa paketa `dist/PartyVecer` i stari nacrti nisu dirani.
- Bot se miče klikom na × uz njegovo ime na početnom ekranu (samo u izborniku, ne tijekom igre); `Room.RemoveBot`.
- Igre za koje u sobi nema dovoljno igrača više se ne šalju u izbornik (ni na TV ni na mobitel). Igre u parovima kojima
  fale timovi i dalje se vide, s napomenom.
- Postavke su stranica izbornika (kao Remix i Custom), s prekidačima i vidljivim objašnjenjima, a ne skočni prozor.

Testovi 121/121. U pregledniku provjereno: ime, micanje bota, stranica postavki, izbornik bez nedostupnih igara.

## Izbornik igara i animacije (2. 12. 2026.)

- Igre su „omoti”: boja igre s tiskanim uzorkom (pruge, točke, krug), ime debelim slovima i lik igre koji viri iz kuta;
  pločice su blago nakošene i na prelazak mišem lik iskoči. Vrijedi za Remix, Custom i Single.
- Police slijeva su krem naljepnice; otvorena polica je u svojoj boji i izvučena prema igrama.
- Redoslijed odabranih igara (Custom) preselio se u donju traku, koja na prelazak mišem i dalje opisuje igru.
- Animacije (sve u `styles.css`, odjeljak „Motion”): zrake u pozadini se polako okreću, naslov upada i njiše se,
  gumbi i pločice dolaze jedan za drugim, pritisak spušta naljepnicu na sjenu, lik pluta, sat pulsira u zadnjim
  sekundama, točan odgovor poskoči, konfeti na završnoj tablici; na mobitelu odgovori upadaju, a kriv odgovor zatrese.
  Sve se gasi uz `prefers-reduced-motion`.

Novo ime igre još nije odabrano (prijedlozi su dani vlasniku).
Nije pregledano: konfeti na završnoj tablici, animacije na pravom mobitelu i na sporijem laptopu.

## Novi izbornik igara (23. 11. 2026.)

Custom i Single party: police su u crnom stupcu slijeva (svaka sa znakom svoje kategorije), igre su „karte” u tri
stupca, a u Custom partyju ispod stoji redoslijed odabranih igara (klik izbacuje). Isti izbornik vrijedi za oba načina.

Ljudski likovi po kategorijama bili su napravljeni pa na zahtjev vlasnika uklonjeni (nisu mu se svidjeli); likovi igara
su opet obojeni oblici s očima iz prve verzije.

## Novi dizajn „Ambalaža” (23. 11. 2026.)

Vlasnik je tražio potpuno nov izgled i između tri prijedloga (`dizajn/prijedlozi.html`) odabrao „Ambalažu”.
Stari izgled je spremljen u `dizajn/v1-ljubicasti/` (cijeli `web/src`, `index.html`, stari `DESIGN.md`); vraća se
kopiranjem natrag i `npm install @fontsource/figtree` u `web/`.

- Promijenjen je `web/src/styles.css` (boje, obrubi, sjene, kutovi, slova); raspored i komponente su isti.
- Fontovi: `@fontsource/rubik` i `@fontsource/bagel-fat-one` umjesto `@fontsource/figtree`.
- Opis novog izgleda: `DESIGN.md`.

Odluke koje sam donio sam:
- Fontove sam dodao kao npm pakete (isto kao dosadašnji Figtree), da igra radi bez interneta.
- Pitanje na TV-u više nije u kartici, nego je ispisano ravno na podlozi.
- Pločice igara idu u pet stupaca (prije četiri), jer polica Party igre s 15 igara nije stala na ekran.
- Usput popravljeno: u Postavkama se nije vidjelo koja je opcija odabrana (Sat, Duljina igara).

U pregledniku provjereno: početni ekran, Remix, Single, Postavke, uvod u igru, pitanje, otkrivanje i tablica na TV-u;
prijava, izbornik i odgovaranje na mobitelu. Nije pregledano u novom izgledu: karta, crtanje i galerija, Spoji put,
Zapamti niz, unos teksta/broja/klizač, oklade i trgovina, završna tablica s nagradama i timovima, pravi mobitel.

## Još tri logičke igre (19. 11. 2026.)

Na zahtjev vlasnika, s popisa prijedloga: Što ih povezuje?, Riječi iz slova, Zapamti niz. U pregledniku provjereno:
Zapamti niz (niz očitan s TV-a i ponovljen na simuliranom mobitelu, uključujući isto polje dvaput zaredom) i Riječi iz
slova (odbijanje prekratke riječi i krivih slova, otkrivanje s bodovima).

- Tipovi igara u `server/Game/BrainRounds.cs`: `CluesRound` ("clues"), `WordsRound` ("words"), `MemoryRound` ("memory").
- Novi unos na mobitelu "pads" (`web/src/inputs.tsx`) i prikaz polja na TV-u (`Flash` u `web/src/QuestionView.tsx`).
- Sadržaj: `clues.json` (60 pitanja, pisano iz glave: provjera na internetu NIJE napravljena), `words.json` (50 riječi iz kojih se uzimaju slova),
  `memory.json` (samo duljine nizova; sam niz je svaki put nasumičan).

Odluke koje sam donio sam:
- **Riječi iz slova nemaju rječnik.** Hrvatski rječnik bi trebalo preuzeti s interneta, a to nije odobreno; zato
  računalo provjerava samo slova, a voditelj poništava ono što nije riječ.
- Riječ se uspoređuje bez dijakritike („c” vrijedi za „č”), da tipkanje na mobitelu ne smeta.
- Što ih povezuje?: pokušaja je neograničeno; tko pogodi, do kraja pitanja samo gleda.
- Zapamti niz: četiri boje (ne brojevi); trajanje prikaza ovisi o duljini niza i o postavci „Sat”.

Nije provjereno: Što ih povezuje? u pregledniku (samo test), Zapamti niz s nizom duljim od tri i na brzom satu,
sve tri na pravom mobitelu. Paket u `dist/` i dalje je stariji od ovih izmjena.

## Logika i tri igre po uzoru na kartaške party igre (19. 11. 2026.)

Na zahtjev vlasnika: tri igre s popisa koji je sam odabrao i „logičke igre” uz kviz. U pregledniku provjereno: polica
Logika, Spoji put (riješen povlačenjem na simuliranom mobitelu, rješenje na TV-u), Kategorija i slovo (poništavanje
riječi klikom).

- Novi tipovi igara u `server/Game/LogicRounds.cs`: `PathRound` ("path"), `LetterRound` ("letter"), `ClaimRound`
  ("claim") i `WorstRound` ("worst"); zadnja dva nasljeđuju `EstimateRound`.
- Novi unos na mobitelu "path" i crtež mreže za TV: `web/src/path.tsx`.
- Sadržaj: `letter.json` (60 kategorija), `path.json`, `sequence.json`, `quick-math.json`, `anagram.json`;
  nizove i račune generira skripta, pa su provjereno točni. `did-i-win.json` i `worst-guess.json` pisani su uz provjeru
  na internetu (Wikipedija i slični izvori).

Odluke koje sam donio sam:
- Igre su naše verzije mehanika (vlastiti nazivi, pitanja i izgled), ne kopije tuđih igara.
- Spoji put prihvaća svako ispravno rješenje, ne samo ono koje je poslužitelj zamislio.
- Kategorija i slovo: ispravnost riječi ne provjerava računalo nego voditelj (klik na riječ).
- Anagram: riječ s više mogućih rješenja prihvaća samo zadanu.
- Od logičkih igara napravljene su četiri; mini sudoku, pamćenje niza i slične nisu.

Nije provjereno: Jesam li najbliže? i Tko je najdalje? u pregledniku (samo testovi), Niz brojeva, Brza matematika i
Anagram u igri (koriste postojeće tipove), Spoji put na pravom mobitelu i na mreži 7 x 7.
Paket za kolegu u `dist/` je stariji od ovih izmjena i treba ga složiti ponovno.

## Povratak u igru i dorade pravila (16. 11. 2026.)

Na zahtjev vlasnika nakon probe s ekipom. `npm test`: 113 od 113. U pregledniku provjereno: mali QR kod tijekom
igre, povratak pod istim imenom iz „drugog preglednika”, zauzeto ime spojenog igrača.

- **Povratak u igru:** `Room.Join` s imenom odspojenog igrača vraća tog igrača (bodovi ostaju). Na mobitelu
  `beforeunload` pita prije izlaska usred igre. Na TV-u je tijekom igre mali QR kod sa šifrom sobe (dolje desno).
- **Crtanje:** Crtanje i Najbolji crtež imaju 40 sekundi (bilo 60).
- **Pitanja:** drugi krug pisanja sadržaja (otprilike dvostruko više po igri), i `data/used.json`: postavljena pitanja
  pamte se i nakon gašenja poslužitelja. Vjerojatan uzrok ponavljanja: svako novo pokretanje poslužitelja počinjalo je
  od nule, pa je iz 25 pitanja stalno izvlačilo ista.
- **Bonus onoga tko bira:** ×1,2 za drugu igru večeri, ravnomjerno do ×2 za zadnju igru koja se bira (`BoostNow`).
- **Niz:** broji se samo potpuno točan odgovor (`IsCorrect`), a igre bez krivog odgovora (`Streaks => false`: karta,
  procjena, nabrajanje, valna duljina, Poredaj ekipu, Najbolji crtež) niz ne diraju.

Odluke koje sam donio sam:
- Ime vraća samo **odspojenog** igrača; tko je spojen, ime mu je zaštićeno. Nema lozinke: među prijateljima dovoljno.
- Bonus ovisi o tome koliko je večer odmakla, ne o zaostatku: u partyju od tri igre jedino biranje nosi ×1,2.
- Novi sadržaj je opet pisan iz glave, bez provjere u izvorima.

Nije provjereno: mali QR kod uz osam igrača (popis igrača mogao bi doći blizu njega), upit pri izlasku na pravom
mobitelu, novi sadržaj u igri.

## Šest ispravaka nakon prve probe (16. 11. 2026.)

Na zahtjev vlasnika. `npm test`: 111 od 111; sve provjereno u pregledniku (TV 1600 x 900 i „mobitel” 390 x 800).

1. **Osobna pitanja su maknuta:** „O meni” na mobitelu, igra Upoznaj ekipu (`ProfileRound`, `about-me.json`) i sve što
   ih je nosilo. Niži odjeljci koji ih spominju opisuju stanje prije ovoga.
2. **Više ili niže:** što se uspoređuje sada je prvi red samog pitanja (prije je stajalo samo u maloj oznaci gore, pa
   je „Rijeka: 5” bilo bez smisla).
3. **Karta na mobitelu:** gumbi − i + povećavaju kartu do 16 puta oko mjesta koje si dodirnuo; dodirneš otprilike,
   povećaš, dodirneš točno.
4. **Točan odgovor na karti** je crvena oznaka (kao na kartama na internetu), nacrtana iznad strelica.
5. **Učitana slika igrača** bila je kvadratna u okruglom okviru: slika je naslijedila `overflow: visible` s lika pa
   se nije rezala na krug. Sada je `overflow: clip`.
6. **Supermoći ×2 i 50:50 nisu radile s mobitela:** mobitel je slao jedan argument, a metoda `UseJoker` prima dva,
   pa je poziv tiho propadao (Krađa je radila jer šalje i metu). Mobitel sada uvijek šalje oba.

Odluke koje sam donio sam: pomicanje povećane karte prstom nije dodano (karta se centrira na zadnji dodir).
Nije provjereno: karta na pravom mobitelu (samo simulirani dodir mišem).

## Deset dodataka za zabavniju igru (15. 11. 2026.)

Na zahtjev vlasnika („Napravi sve”). `npm test`: 112 od 112. U pregledniku (1600 x 900, dva „mobitela” i botovi)
provjereno: postavke, „O meni” na mobitelu, Najbolji crtež (crtanje, glasanje, otkrivanje), glasanje za sljedeću igru,
brzi prsti, timska tablica, konačna tablica s nagradama, cijeli Remix party do kraja s finalom.

Napravljeno:
1. **Sadržaj:** sve igre bez slika proširene su na otprilike 25 do 30 pitanja (popisi riječi na 120 i više). Pisano iz
   glave, bez provjere u izvorima; popis nesigurnih činjenica je niže.
2. **Pitanja o vama:** „O meni” na mobitelu + igra Upoznaj ekipu (`ProfileRound`).
3. **Glazba:** sintetizirana melodija u izborniku i podloga dok sat teče (`music` u `web/src/sound.ts`).
4. **Brzo finale:** `content/finale.json` (mode "finale"), dodaje se na kraj svakog partyja, bodovi x2.
5. **Nagrade** na konačnoj tablici (`Tally`, `Awards` u `Room.cs`).
6. **Vlastiti izazovi** u postavkama (`GameConfig.Challenges`).
7. **Timski party** (`GameConfig.Teams`): bodovi tima = prosjek igrača.
8. **Glasanje** za svaku drugu sljedeću igru (`GameConfig.VoteNext`).
9. **Brzi prsti** uz tablicu (`GameConfig.Mini`, `Room.Tap`).
10. **Nove igre:** Najbolji crtež (`GalleryRound`), Poredaj ekipu (`RankRound`), Upoznaj ekipu.

Odluke koje sam donio sam i što NIJE napravljeno:
- **Glazba je sintetizirana**, ne prava: prave pjesme traže audio datoteke koje ne smijem preuzimati. Nisam je čuo.
- **„Najveći lažljivac” nije među nagradama**: igre ne javljaju jezgri tko je koga prevario. Umjesto toga je „Udar večeri”.
- **„Lažni odgovor na sliku” nije nova igra**: Blef već prikazuje sliku ako pitanje ima polje `image`; fale samo slike.
- **Samo Upoznaj ekipu koristi odgovore iz „O meni”**; Tko od nas i Čiji je odgovor rade kao i prije.
- Igre sa slikama (zastave, obrisi, posteri, memovi, slika koja se otkriva) nisu proširene: trebaju datoteke.
- Timski party: prosjek umjesto zbroja, da tim od troje nema prednost. Pojedinačna tablica ostaje ispod timske.
- Glasanje traži barem troje igrača; za izglasanu igru nitko nema dvostruke bodove.
- Brzi prsti: vrijeme otvaranja šalje se mobitelu unaprijed, pa bi ga netko tehnički vješt mogao pročitati.
- Oznaka `placeholder` na pitanjima nije ujednačena (dio je false, dio true); ne utječe na igru.

Činjenice u koje su pisci sadržaja bili najmanje sigurni (vrijedi provjeriti):
- higher-lower/estimate: Rijeka 107964 i Osijek 96313 stanovnika, Mont Blanc 4806 m, Brač 395 i Hvar 300 km²,
  duljina obale 1777 km, Nil 6650 km, „Prijatelji” 236 epizoda.
- geografija/znanost: duljine rijeka (Drava 749, Sava 990, Neretva 225 km), Ženevsko jezero 580 i Balaton 592 km²,
  broj kostiju novorođenčeta (oko 270), vrelište na Everestu 71 °C.
- film/glazba: „Zakon braće” i „Istjerivač đavola” (prijevodi naslova), „Đurđevdan” 1988., „Moja domovina” 1991.,
  „Milena” (Novi fosili), „Sve bi seke ljubile mornare” (Magazin), hrvatski tekst slogana Haribo, M&M's, Gillette,
  Calgon, Maybelline i BMW.
- google-autocomplete i one-star-review su izmišljeni (uvjerljivi, ali nisu stvarni podaci).
- blef: „mrkve su bile ljubičaste” i „kralj herc jedini bez brkova” su klimave tvrdnje.

Nije provjereno na ekranu: konačna tablica s osam igrača i svih pet nagrada (redovi tablice se tada smanjuju),
Poredaj ekipu i Upoznaj ekipu u pregledniku (samo testovi), pravi mobiteli, zvuk.

## Izbornik, peta dorada (15. 11. 2026.)

Na zahtjev vlasnika. `npm test`: 104 od 104; pregledano u pregledniku na 1600 x 900.

- Naslovnica: veći naslov, četiri izbora jedan ispod drugoga: Remix party, Custom party, Single party, Postavke (zupčanik).
- Remix party: bira se broj igara (1 do 12) i broj rundi po igri (1 do 10 ili „kako igra kaže”). Poslužitelj:
  `Play(ids, rounds)`; zadani broj rundi zaobilazi postavku „Duljina igara”.
- Kartice igara su iste veličine na svim policama (četiri u redu, fiksna visina); kratka polica ostavlja prazno.
- Igra koja ne može krenuti: naziv i obavijest zajedno u sredini kartice.
- Svaka igra ima svoj znak (45 kviz-igara dobilo je vlastiti; `MARKS` u `web/src/art.tsx`).

Odluke koje sam donio sam:
- Broj rundi vrijedi samo za Remix party; Custom i Single i dalje koriste „Duljinu igara” iz postavki.
- Najviše 12 igara u Remixu, jer toliko kartica stane na ekran.
- Igra s manje pitanja od zadanog broja rundi odigra sva koja ima (mnoge probne igre imaju samo pet pitanja).
- Kapetanov mobitel i dalje pokreće Remix sa šest igara i bez izbora rundi.

Nije provjereno: `DESIGN.md` nije osvježen za ovu doradu; ekrani uži od 16:9 (kartice imaju fiksnu visinu).

## Glavni izbornik s četiri izbora (15. 11. 2026.)

Vlasniku se izbornik s karticama svih igara nije svidio; predložio je veliki naslov, QR desno i izbore Party mix,
Party custom, Party single i Postavke. Napravljeno tako: tri izbora otvaraju svoj ekran s igrama i gumbom „Natrag”.
„Party mode”, „Nasumično” i „Postavke” više nisu u donjim kontrolama. Na kapetanovu mobitelu dodan je „Party mix”.
Provjereno u pregledniku: sva četiri izbora, miješanje, pokretanje jedne igre.

## Dorade pravila i dodaci (15. 11. 2026.)

Na zahtjev vlasnika: sve što sam predložio, osim pokvarenog telefona crtanjem. `npm test`: 103 od 103.

Dorađeno:
- Krađa uzima fiksnih 300 bodova igraču kojeg odabereš.
- Oklada se isplaćuje prema poretku igrača na kojeg se kladiš (100 do 400).
- Tko bira sljedeću igru sa zadnjeg mjesta, u njoj igra za dvostruke bodove.
- Jedno pitanje daje najviše 1500 bodova prije množitelja.
- Jedna igra iz izbornika završi svojom tablicom i vrati se u izbornik; bodovi ostaju. Party kreće od nule.

Dodano:
- Četiri igre: Radije bih, Nikad nisam, Na istoj valnoj duljini (party igre) i Asocijacije u timovima (u parovima).
- Lik igrača (dvanaest lica), reakcije s mobitela, niz točnih odgovora, izazov za zadnjeg, publika, dvorana slavnih.
- Zvuk: bubnjevi prije otkrivanja, duža fanfara, ton kad zadnji bira i kad stigne reakcija.

Odluke koje sam donio sam i što NIJE napravljeno:
- **Glazba u pozadini nije dodana.** Zvukovi su i dalje sintetizirani tonovi; prava glazba traži audio datoteke.
- **Lik se bira ili se učita vlastita slika** (dodano naknadno na pitanje vlasnika); crtanje lika nije napravljeno.
  Slika se smanji na mobitelu na 160 × 160 (JPEG, najviše 24 kB), poslužuje se s `/avatar/{soba}/{igrač}` i ne sprema se na disk.
- **Ujednačavanje bodova** je samo gornja granica po pitanju, a ne novo bodovanje svake igre.
- **Sadržaj je i dalje probni**, uključujući pitanja i riječi za četiri nove igre.
- Publika ne glasa u igrama, nego navija za jednog igrača po pitanju.
- Asocijacije: dvanaest riječi, svaki tim ima tri, trag je jedna riječ, tri biranja; 200 bodova timu po pogotku.
- Dvorana slavnih pamti samo partyje s barem dva igrača, po imenima (nema računa).

Nije provjereno na ekranu: Asocijacije u timovima (samo test s botovima), zabrinuti izraz lika, zvukovi (nisam ih čuo),
kupnja u trgovini, dvorana slavnih u izborniku nakon završenog partyja.

Usput ispravljeno: ranija provjera tipova ostavila je kompilirane `.js` datoteke u `web/src`, pa je izgradnja neko vrijeme
uzimala stari kod. Obrisane su; `npm run build` ih ne stvara.

## Zasebne igre, party mode i supermoći (15. 11. 2026.)

Na zahtjev vlasnika (devet točaka). `npm test`: 101 od 101.

- **Svaka igra je zasebna** (53 kartice po policama). „Kviz” kao jedna igra i kolo više ne postoje.
- **Party mode:** ručni odabir igara ili „Nasumično”; bodovi se zbrajaju; tablica nakon svake igre; sljedeću igru
  bira zadnji na tablici.
- **Supermoći su uključene** (prije su bile isključene u postavkama, pa se nisu vidjele). Dodane su oklade na druge
  igrače i trgovina u kojoj se potrošena supermoć kupuje bodovima.
- **Likovi:** svaka igra ima svoj lik (osam tijela, četiri vrste očiju, osam pokrivala za glavu, boja i znak igre),
  složen tako da se nijedna dva ne ponavljaju.
- **Karta:** strelice za pikado u boji igrača s imenom ispod; karta zauzima cijelu širinu.
- **Crtanje:** osam boja na mobitelu, zadnja je gumica.
- **Kruna** nad pobjednikom na konačnoj tablici.

Odluke koje sam donio sam:

- Likovi su kombinacije nacrtanih dijelova, a ne 53 posebna crteža.
- Oklada: +200 za „točno”, +400 za „krivo”, −200 za promašaj; ne troši se, ali je jedna po pitanju.
- Trgovina vraća samo potrošene supermoći (najviše jedna od svake), po cijeni 300, 400 i 500.
- Zadnji bira između najviše četiri preostale igre i ima 20 sekundi.
- Nasumični party ima šest igara.
- Iz postavki su maknuti izbor kategorija i igara za kviz, broj igara po kategoriji i „zadnji bira” (sada uvijek vrijedi).
  Broj pitanja po igri više se ne namješta po igri, samo postavkom „Duljina igara”.

Nije provjereno: pravi mobiteli i TV; trgovina je viđena, ali kupnja nije kliknuta u pregledniku (pokrivena je testom);
igre u parovima u party modu.

## Novi izgled: Party večer (15. 11. 2026.)

Vlasnik je nakon nekoliko krugova prijedloga odabrao smjer prema dva vlastita primjera: ljubičasta podloga, bijele
zaobljene kartice, lik uz pitanje. „Prijenos uživo” je zamijenjen u cijelosti (`web/src/styles.css`, novi `web/src/art.tsx`).

- Izbornik: pločice u boji igre, lijevo traka s igračima, desno QR kod kao cijeli stupac (izričit zahtjev).
- Pitanje: bijela kartica, odgovori kao pilule, lik kategorije ili igre viri iznad kartice i reagira.
- Bodovi su sada uvijek vidljivi na TV-u u popisu igrača (izričit zahtjev; poništava raniju odluku „bodovi tek nakon
  kategorije”). Tablica nakon kategorije ostaje.

Odluke koje sam donio sam:

- Lik je po igri i po kategoriji, ne po pitanju: pitanja nemaju sliku, a slike se ne skidaju s interneta.
- Slova na obojenim krugovima odgovora su tamna, a ne bijela, zbog čitljivosti na žutoj.
- Igre u parovima su na kraju izbornika; kad ne mogu krenuti, pločica je zasivljena i na njoj piše razlog.
- Na TV-u se bodovi vide uvijek kad se igra na bodove; postavka „Vlastiti bodovi na mobitelu” odnosi se samo na mobitele.

Nije provjereno: pravi TV i pravi mobiteli, igre s crtanjem i meme slikama u novom izgledu, postavke i panel za bodove
osim kratkog pogleda.

## Glavni izbornik i party igre (14. 11. 2026.)

Aplikacija više nije samo kviz. Lobby je postao glavni izbornik, a igre u kojima sadržaj pišu igrači izašle su iz
kviza i postale samostalne kartice. `npm test`: 100 od 100.

- Izbornik: svatko za sebe / u parovima, brza igra (klik) ili večer (više igara redom, zajednički bodovi).
- Timovi: igrači ih sami biraju na mobitelu (A do D). Botovi se sami slažu u parove.
- Nove igre: **Varalica** (tajni pojam, razgovor, glasanje, uhvaćena varalica još može pogoditi pojam),
  **Objasni riječ** i **Pantomima** (tim, sat, partner upisuje odgovor, igra ga sama provjerava).
- Postavke: sat, duljina, bodovi da/ne, vlastiti bodovi na mobitelu, glasnoća. Bez sadržaja 18+.

Odluke koje sam donio sam:

- U „večeri” se igre iz izbornika igraju redom kojim su kliknute; kolo se vrti samo među kategorijama Kviza.
- Večer se slaže samo na laptopu. Kapetan s mobitela pokreće jednu igru.
- U igrama u parovima svaki član tima dobije iste bodove (200 po pogođenoj riječi), pa tablica i dalje
  prikazuje igrače, ne timove.
- Preskakanje riječi nema kaznu ni ograničenje.
- Varalica je uhvaćena samo jasnom većinom glasova; izjednačeno znači da se provukla.
- Riječi i pojmovi za tri nove igre napisani su napamet, kao i ostatak sadržaja.

Nije provjereno: pravi mobiteli, pantomima s više od jednog pogađača, večer koja miješa Kviz i party igre
(pokriveno samo testom s botovima).

## Nadogradnja nakon faza: kategorije

Napravljeno na zahtjev nakon prvog isprobavanja.

- **Kategorije i kolo.** Svaka igra ima polje `category`. Večer ide kategoriju po kategoriju: kolo izabere kategoriju,
  iz nje se igra nekoliko igara, pa slijedi ljestvica. U lobbyju se biraju kategorije, igre i broj igara po kategoriji.
- **Ljestvica samo nakon kategorije.** Nakon pitanja se ide ravno na sljedeće. Ljestvica pokazuje bodove osvojene u kategoriji.
- **Dalje na mobitelu.** Prvi spojeni igrač vodi igru: na mobitelu ima **Pokreni igru** i **Dalje**.
- **Nova mehanika `order`** (Poredaj) i tip unosa `order`.
- **Teža pitanja** u svim igrama znanja i **20 novih igara**: Geografija (Karta svijeta, Zastave, Obris države, Glavni gradovi,
  Više ili niže, Poredaj), Povijest (Povijesni kviz, Što je bilo prije, Mit ili istina), Glazba (Tko to pjeva, Godina pjesme,
  Loše opisana pjesma, Glazbeni kviz), Znanost i priroda (kviz, procjena, više ili niže, poredaj), Sport (kviz, godina, nabroji).

Odluke koje vrijedi pregledati:

- Voditelj na mobitelu je prvi spojeni igrač, a ne svi. Gumba nema dok teče timer ni na završnom poretku (da slučajan dodir ne obriše rezultat).
- Kad ostane samo jedna kategorija, kolo se ne vrti.
- Kolo ide dalje samo, nakon 9 sekundi.
- "Zadnji bira" sada bira kategoriju (umjesto kola), a ne rundu.
- Zadano se iz svake kategorije igraju dvije nasumične igre (`GamesPerCategory` u `appsettings.json`).
- Redoslijed igara više se ne slaže ručno; određuje ga kolo.
- U igrama "Internet i riječi", "Slike" i "Ekipa" pitanja nisu mijenjana.
- Nije bilo jasno na koje se igre odnosi "igre o kojima smo pričali": u ovom projektu nema zapisa o igrama izvan specifikacije.
  Nove igre gore su moj izbor.

Provjereno u pregledniku: izbor kategorija, kolo, pokretanje i "Dalje" s mobitela, igra Poredaj na mobitelu i TV-u,
ljestvica nakon kategorije, izgled svih zastava i obrisa. Ostale nove igre prošle su samo automatski prolaz botova u testu.

## Novi izgled: Prijenos uživo

Izgled je izabran na stranici s prijedlozima (impeccable) i primijenjen na TV i mobitel.

- TV: u kutu traka s kategorijom, igrom i satom; odgovori su kosi natpisi; desno je postava igrača.
- Bodovi se na TV-u vide tek u tablici nakon kategorije. Tijekom pitanja postava pokazuje samo tko je odgovorio.
  Vlastite bodove igrač i dalje vidi na svom mobitelu.
- Emoji ikone su uklonjene; voditelj je u lobbyju označen slovom K (kapetan).
- Dodana je jedna ovisnost frontenda: `@fontsource/barlow-condensed` (font se poslužuje iz aplikacije).
- Staro sučelje je spremljeno u `.impeccable/backup/web-src-before-redesign/`. Projekt nema git, pa je to jedini povrat.

## Što nije provjereno

- **Pravi mobiteli.** Sve je isprobano samo u preglednicima na istom računalu, s prozorom veličine mobitela.
  Crtanje prstom, dodir karte, zvuk i vibracija na stvarnom uređaju nisu isprobani.
- **Dockerfile.** Na ovom računalu nema Dockera, pa image nije buildan ni pokrenut.
- **Deploy.** Ništa nije postavljeno na Fly.io; naredba u README-u nije isprobana.
- **Zvukovi.** Kod se izvršava bez grešaka, ali zvuk nitko nije čuo (provjera je bila automatska).
- **Činjenice u pitanjima.** Sva pitanja su probna (`"placeholder": true`), i stara i nova teža. Pisana su po sjećanju, bez provjere u izvorima.
  Odgovori u igri "Google nastavak" su nagađanje.

## Provjereno u pregledniku

Host ekran i igrači u odvojenim karticama, uz botove:

- cijela igra od lobbyja do završnog poretka, nova igra u istoj sobi, 8 igrača;
- osvježavanje stranice igrača i host ekrana usred pitanja (isti odgovor i bodovi);
- pauza, preskakanje, ručna korekcija bodova, slaganje rasporeda rundi;
- tekstualna igra s ručnim priznavanjem odgovora, klizač, upis broja, dvostruki bodovi po rundi;
- večer od 8 rundi s uključenim svim mehanikama: Blef, Tko od nas, Misli kao ekipa, Dvije istine i laž,
  Čiji je odgovor, Dvoboj, Ispadanje, Više ili niže, Zadnji bira, Finale s ulogom;
- joker za dvostruke bodove na mobitelu;
- meme s prekrivenim dijelom, slika koja se izoštrava, karta (dodir na mobitelu, pogoci na TV-u),
  crtanje (potezi s mobitela uživo na TV-u), Nabroji što više, Natpis za meme.

Jokeri 50:50 i krađa te klizač za ulog provjereni su samo unit testovima.

## Faza 1: jezgra i klasični kviz

- Soba s kodom od 4 slova, lobby, QR kod, ulazak igrača (jedinstveno ime do 12 znakova, boja, najviše 8).
- Ponovno spajanje igrača i host ekrana preko tokena u `localStorage`. Screen Wake Lock na `/play`.
- Automat stanja, sučelje `IRoundType`, timer na serveru, odbijanje kasnih odgovora.
- Točan odgovor se ne šalje prije otkrivanja (pokriveno testom).
- Host kontrole: Dalje, Pauza, Preskoči pitanje, Bodovi ±.
- Validacija sadržaja pri pokretanju, botovi u razvojnom načinu, `Dockerfile`.

## Faza 2: tipovi unosa i tekstualne igre

- Unosi `text`, `number`, `slider`. Usporedba teksta iz poglavlja 6.
- Na otkrivanju host vidi sve upisane odgovore i klikom priznaje ili poništava pojedini.
- Slaganje rasporeda u lobbyju: igre, redoslijed, broj pitanja, ×2 po rundi, Preporučeni raspored.
- Svih 12 igara. Koriste dvije mehanike: `choice`/`text-guess` i `estimate`.

## Faza 3: igre u kojima sadržaj pišu igrači

- Koraci `Collecting` i `Voting`, unosi `vote` i `truths`. Nitko ne može glasati za vlastiti odgovor.
- Blef, Tko od nas, Misli kao ekipa, Čiji je odgovor, Dvije istine i laž, Loše opiši sam.
- Tko ne preda odgovor na vrijeme jednostavno nema svoj unos; igra ide dalje (pokriveno testom za svaku igru).
- Testirano s 3 i sa 6 igrača.

## Faza 4: mehanike preko cijele igre

- Jokeri, Zadnji bira i Finale s ulogom uključuju se kvačicom u Rasporedu rundi.
- Dvoboj, Ispadanje i Više ili niže su runde koje se dodaju u raspored.

## Faza 5: slike

- Slike se poslužuju iz `content/media/` i učitavaju unaprijed, dok je na ekranu uvod runde.
- Validacija provjerava da svaka navedena slika postoji.
- Polje `image` radi u svim igrama. Testne slike su obojene SVG kartice s tekstom ili emojijem.
- Meme: završi izreku, Meme: iz kojeg je filma, Poster bez naslova, Slika koja se otkriva, Natpis za meme.

## Faza 6: dodaci

- Nabroji što više, Karta (unos `map`), Crtanje (unos `draw`).
- Zvukovi na TV-u (početak koraka, zadnjih 5 sekundi, otkrivanje, ljestvica, kraj) i na mobitelu (točno, krivo, uz vibraciju).
- Animirana ljestvica: kreće od poretka prije pitanja i redovi kliznu na nova mjesta.
- Deploy: `Dockerfile` i upute u README-u.

## Odluke gdje je specifikacija ostavila prostora

Radio sam sve faze u komadu, pa nisam stajao za potvrdu plana prije svake. Ovo su pretpostavke koje vrijedi pregledati.

**Opće**

- Nakon zadnjeg pitanja igre ide se iz otkrivanja ravno na završni poredak, bez ljestvice.
- Ako runda ima manje pitanja nego datoteka, pitanja se biraju nasumično, ali idu redom iz datoteke. Nova igra u istoj sobi prvo uzima još neviđena pitanja.
- Tko uđe usred pitanja može odmah odgovarati.
- Tipfeleri se ne toleriraju kod odgovora s brojkama ni kod odgovora od 3 znaka ili kraćih. Razmaci se pri usporedbi zanemaruju.

**Bodovi koje specifikacija ne navodi** (sve je u `appsettings.json`)

- Misli kao ekipa: 500 svakome u najvećoj grupi. Ako nema dva ista odgovora, nitko ne dobiva. Izjednačene najveće grupe dobivaju sve.
- Čiji je odgovor: 500 za točno pogođenog autora.
- Dvije istine i laž: 500 za pronađenu laž, autoru 300 za svakoga tko promaši.
- Loše opiši sam: pogađač dobiva bodove kao u kvizu (s brzinom), autor 300 za svaki pogodak.
- Natpis za meme: 300 po glasu.
- Nabroji što više: 100 po pojmu.
- Karta: bodovi po blizini kao kod procjene; bonus za pogodak unutar 25 km.
- Crtanje: pogađači kao u kvizu, crtač 200 za svakoga tko pogodi.
- Procjena, karta: isti promašaj dijeli isto mjesto i iste bodove.

**Faza 3**

- U igrama Čiji je odgovor, Dvije istine i laž i Loše opiši sam ide se unos po unos: pogađanje, pa prikaz rješenja (čeka host), i na kraju sažetak.
- Tko od nas: ne može se glasati za sebe.

**Faza 4**

- Dvoboj, Ispadanje i Više ili niže napravljeni su kao runde koje host dodaje u raspored, a ne kao kvačice.
- 50:50 radi samo na pitanjima s izborom i barem 3 odgovora. Jokeri se vraćaju ako host preskoči pitanje.
- Krađa uzima 20 % bodova koje je na tom pitanju osvojio igrač koji je vodio prije pitanja.
- Zadnji bira: bira se među najviše tri preostale runde iz hostova rasporeda, ne iz svih igara. Prva runda se ne bira. Bez izbora u 20 sekundi ide prva ponuđena.
- Finale s ulogom: ulog je do pola bodova, u koracima od 50. "Točno" znači da je igrač na tom pitanju osvojio bodove; kod procjene i karte da je bio najbliži.
- Dvoboj: igraju dvoje s najviše bodova, tri pitanja. Pobjednik dobiva 1000, tko se kladio na njega 300. Kod potpuno izjednačenog ishoda svaki dobiva 500.
- Ispadanje: i izostanak odgovora izbacuje. Ako pogriješe svi koji su još u igri, nitko ne ispada. Ispali dobivaju 100 za točan odgovor, a preživjeli 500 na zadnjem pitanju runde.
- Više ili niže: pogreška ne izbacuje igrača, nego mu niz kreće ispočetka. N-ti pogodak u nizu vrijedi N × 100.

**Faze 5 i 6**

- Tri od pet igara sa slikama su samo sadržaj nad mehanikom `text-guess` (uz `cover` ili `effect`).
- Karta je ugrađena u aplikaciju (granice država, bez interneta) i učitava se tek kad zatreba. Nema zumiranja; područje se zadaje poljem `bounds`.
- Zvukovi su sintetizirani, bez audio datoteka.

## Poznati problemi i ograničenja

- Wake Lock ne radi preko HTTP-a na lokalnoj mreži. Za to treba tunel ili cloud.
- QR kod koristi adresu mreže preko koje laptop izlazi na internet; s VPN-om to može biti kriva adresa (rješenje je u README-u).
- Preglednik pušta zvuk tek nakon klika. Ako se host ekran osvježi usred igre, zvuk se vraća s prvim klikom na kontrole.
- Ako crtač osvježi stranicu, njegovo platno na mobitelu je prazno (crtež na TV-u ostaje).
- Igre s pogađanjem autora traju dugo s puno igrača: s 8 igrača to je 8 krugova po pitanju.
- Sažeci s puno dugih odgovora mogu na TV-u zauzeti više od visine ekrana.
- Brzi uzastopni klikovi u panelu "Kategorije i igre" mogu se pregaziti ako veza kasni, jer svaki klik šalje cijelu postavu.
- Sobe se nikad ne brišu iz memorije. Za jednu večer je svejedno; prije stalnog javnog servisa treba dodati čišćenje.
