# Tulumator

Party igre i kviz za 2 do 8 igrača u istoj sobi. Laptop spojen na TV je host ekran, a mobiteli su kontroleri.
Specifikacija je u [SPEC.md](SPEC.md), stanje razvoja u [PROGRESS.md](PROGRESS.md).

## Pokretanje

Treba: .NET SDK s runtimeom 10 i Node.js 20 ili noviji.

```
npm start
```

To builda frontend i pokreće server na portu 5000. Zatim:

1. Na laptopu otvori <http://localhost:5000/host>.
2. Igrači skeniraju QR kod s TV-a i upišu ime.
3. Klikni igru u izborniku, ili uključi **Party mode** i odaberi ih više.

Ostale naredbe:

| Naredba | Što radi |
|---|---|
| `npm run dev` | Isto kao `npm start`, ali s botovima: u lobbyju se pojavi gumb **+ Bot**. Botovi odgovaraju nasumično, unutar nekoliko sekundi. |
| `npm test` | Unit testovi. |
| `npm --prefix web run dev` | Frontend s hot reloadom na portu 5173. Server mora već raditi na 5000. |

### Ako se mobiteli ne mogu spojiti

- **Windows vatrozid:** pri prvom pokretanju dopusti pristup za privatne mreže.
- **Kriva adresa u QR kodu** (npr. zbog VPN-a): otvori host ekran preko prave adrese laptopa,
  `http://<IP-laptopa>:5000/host`. QR tada koristi tu adresu.
- **Mreža ne dopušta vezu među uređajima** (gostinjski Wi-Fi): koristi tunel ili cloud, vidi niže.

### Mobitel i gašenje ekrana

Ekran mobitela ostaje upaljen samo preko HTTPS-a (Screen Wake Lock API). Preko `http://192.168.x.x`
to ne radi. Ako mobitel zaspi ili se stranica osvježi, igrač se sam vraća u igru s istim bodovima.

## Glavni izbornik

Kad nitko ne igra, TV prikazuje veliki naslov, igrače i četiri izbora; desno su QR kod i kod sobe.

- **Remix party:** aplikacija nasumično odabere igre koje sada mogu krenuti. Na ekranu biraš **broj igara** (1 do 12)
  i **rundi po igri** (1 do 10, ili „kako igra kaže”); igra koja nema toliko pitanja traje kraće. „Promiješaj” daje
  novi izbor, klik na igru je izbacuje, „Pokreni” kreće. Kapetan (prvi spojeni igrač) može pokrenuti Remix party sa
  šest igara i sa svog mobitela.
- **Custom party:** sam slažeš party. Igre su na policama (Party igre, U parovima, pa kategorije); klikni koje želiš,
  s bilo koje police, pa „Pokreni”.
- **Single party:** odaberi jednu igru i ona odmah kreće. Završi svojom tablicom i vrati se u izbornik, a bodovi ostaju
  i zbrajaju se sa sljedećom igrom („Bodovi na nulu” ih briše). Kapetan to može i na mobitelu.
- **Postavke:** sat (opušteno, normalno, brzo), duljina igara, igra li se na bodove, vide li se vlastiti bodovi na
  mobitelu, supermoći i oklade, finale s ulogom, glasnoća.

U mixu i customu party kreće od nule i bodovi se zbrajaju kroz sve igre.

**U parovima:** svatko na mobitelu odabere tim (A do D). Igra kreće kad su svi u timu, postoje barem dva tima i
nijedan tim nema samo jednog igrača; kod neparnog broja jedan tim ima troje.

Nova igra je obična datoteka u `content/`. Polje `"category"` određuje policu; `"mode": "solo"` stavlja je među
Party igre, a `"mode": "pairs"` među igre u parovima.

## Tijek party moda

1. Prva igra je ona koju si prvu odabrao.
2. Nakon svake igre dolazi **tablica s bodovima**.
3. Uz tablicu zadnji dobiva **izazov** za sljedeću igru (npr. „odgovaraj lijevom rukom”).
4. Sljedeću igru bira **tko je zadnji** na tablici, na svom mobitelu, između najviše četiri preostale igre, i u njoj
   mu bodovi vrijede **više**: ×1,2 za drugu igru večeri, pa ravnomjerno do ×2 za zadnju igru koja se bira. Ako ne odabere u 20 sekundi, igra se prva ponuđena.
5. Na konačnoj tablici pobjednik dobiva krunu, a party se upisuje u dvoranu slavnih (`data/hall.json`): izbornik
   pokazuje tko je pobijedio zadnji put i tko ima najviše pobjeda.

## Supermoći, oklade i trgovina

Bodovi su uvijek vidljivi na TV-u, u popisu igrača. Uz njih (ako su uključene u postavkama):

- **Supermoći:** svatko počinje s po jednom: 50:50 (makne dva kriva odgovora), Bodovi ×2 i Krađa (uzme 300 bodova
  igraču kojeg odabereš). Koriste se na mobitelu dok sat teče, prije vlastitog odgovora.
- **Oklada:** dok sat teče, na mobitelu se možeš kladiti da će drugi igrač odgovoriti točno ili krivo. Isplata ovisi
  o tome gdje taj igrač stoji: „točno” na vodećeg nosi 100, na zadnjeg 400, a za „krivo” obrnuto. Promašena oklada
  stoji 200. Jedna oklada po pitanju.
- **Niz:** od trećeg točnog odgovora zaredom, svaki donosi 200 više. Niz se vidi uz ime na TV-u. Računa se samo potpuno
  točan odgovor (kod redanja: sve na svom mjestu). Igre u kojima nema krivog odgovora (karta, procjena, nabrajanje,
  valna duljina, Poredaj ekipu, Najbolji crtež) niz ne povećavaju i ne prekidaju.
- **Gornja granica:** jedno pitanje može dati najviše 1500 bodova prije množitelja, da nijedna igra ne odluči večer.
- **Trgovina:** potrošenu supermoć možeš kupiti natrag bodovima između pitanja (50:50 za 300, Krađa za 400,
  Bodovi ×2 za 500). Možeš imati najviše jednu od svake.

## Ako netko ispadne iz igre

- Mobitel pamti igrača: dovoljno je ponovno otvoriti istu adresu u **istom pregledniku** i igra se nastavlja.
- Ako to ne uspije (drugi preglednik, QR čitač koji otvara svoj prozor, anonimni način): skeniraj **mali QR kod u donjem
  desnom kutu TV-a** i upiši **isto ime**. Dok je taj igrač odspojen, isto ime ga vraća u igru s njegovim bodovima.
  Ime igrača koji je spojen i dalje je zauzeto.
- Mobitel usred igre pita prije zatvaranja stranice (gdje preglednik to dopušta; iPhone to uglavnom ne radi).
- Ako se **poslužitelj** ugasi ili ponovno pokrene, soba nestaje i svi ulaze ispočetka.

## Pitanja koja se ne ponavljaju

Postavljena pitanja pamte se u `data/used.json`, i nakon gašenja poslužitelja. Igra kreće ispočetka tek kad su sva
njezina pitanja postavljena. Obriši tu datoteku ako želiš da se sve opet može pojaviti.

## Što party još ima

Sve se uključuje i isključuje u **Postavkama**.

- **Brzo finale:** svaki party završava igrom „Brzo finale” (`content/finale.json`): kratka pitanja, osam sekundi,
  dvostruki bodovi. Nije u izborniku i ne može se odabrati kao sljedeća igra.
- **Glasanje za sljedeću igru:** svaki drugi put sljedeću igru ne bira zadnji, nego svi glasaju između tri ponuđene
  (treba barem troje igrača). Neriješeno se izvlači.
- **Brzi prsti:** dok je tablica na TV-u, na mobitelima je gumb koji se „otvori” nakon nekoliko sekundi. Tko ga prvi
  dodirne dobiva 100 bodova; tko dirne prerano, ispada.
- **Nagrade:** uz konačnu tablicu dijele se titule iz statistike večeri: Najbrži prst, Vruća ruka (najdulji niz),
  Kockar večeri (najviše oklada), Lopov večeri (najviše ukradenih bodova) i Udar večeri (najviše bodova na jednom pitanju).
- **Vlastiti izazovi:** u postavkama upiši svoje izazove za zadnjeg, svaki u svom retku. Prazno polje = ugrađeni izazovi.
- **Timski party:** svi na mobitelu odaberu tim; bodovi tima su prosjek bodova njegovih igrača i timovi imaju svoju
  tablicu iznad igrača. U dvoranu slavnih upisuje se tim.
- **Glazba:** melodija u izborniku i tiha podloga dok sat teče. Sintetizirana je (nema audio datoteka).

## Nove igre

- **Najbolji crtež** (`draw-best.json`): svi crtaju isti pojam na mobitelu, crteži vise na TV-u bez imena, glasa se za
  najbolji (ne za svoj). Svaki glas nosi 300 bodova. Treba barem troje.
- **Poredaj ekipu** (`rank-us.json`): svatko poreda sve igrače („tko bi najdulje preživio na pustom otoku”). Poredak
  ekipe je prosjek svih; bodove nosi svako mjesto na kojem se slažeš s ekipom. Treba barem troje.

## Logika i još tri igre

Polica **Logika** (miješa se s kvizom u Remix i Custom partyju kao i sve ostalo):

- **Spoji put** (`path.json`): mreža s brojevima. Jednom crtom, prstom na mobitelu, spoji brojeve redom od 1 do
  zadnjeg tako da prođeš kroz svako polje. Zagonetku poslužitelj svaki put složi iznova, pa se ne ponavlja; datoteka
  samo kaže koliko je velika (`size` 3 do 7) i koliko brojeva ima (`dots`). Rješenja može biti više i svako vrijedi.
- **Niz brojeva** (`sequence.json`): koji broj nastavlja niz.
- **Brza matematika** (`quick-math.json`): računanje napamet na vrijeme.
- **Anagram** (`anagram.json`): izmiješana slova, upiši riječ.
- **Što ih povezuje?** (`clues.json`): tragovi dolaze jedan po jedan, svatko upisuje što ih povezuje. Krivi pokušaj se
  odbija pa se može pogađati dalje. Pogodak na prvom tragu nosi 1000, a svaki sljedeći trag 150 manje.
- **Zapamti niz** (`memory.json`): četiri polja u boji zasvijetle jedno za drugim na TV-u, pa niz ponoviš na mobitelu.
  Svaki je niz dulji od prethodnog (od 3 do 10). Cijeli točan niz nosi pune bodove s brzinom, a djelomičan po 50
  za svako točno polje do prve greške.

Nove igre s brojevima i riječima:

- **Kategorija i slovo** (`letter.json`, Party igre): kategorija i nasumično slovo, svatko upiše riječ. Riječ koju
  nitko drugi nije napisao nosi pune bodove, ista riječ pola. Riječ koja ne vrijedi voditelj poništi klikom na nju
  na laptopu (drugi klik je vraća).
- **Jesam li najbliže?** (`did-i-win.json`, Opće znanje): procjena broja, pa uz sve odgovore na TV-u svatko kaže
  misli li da je baš on najbliže. Točna procjena sebe nosi dodatnih 300.

Maknute i spojene igre (2. 12. 2026.): datoteke maknutih igara su u `content/maknuto/` i ne učitavaju se; igra se
vraća premještanjem datoteke natrag u `content/`. Tamo su igre sa slikama koje još nemaju prave slike (Natpis za meme,
Meme: završi izreku, Meme: iz kojeg je filma, Poster bez naslova, Slika koja se otkriva), Završi slogan, Riječi iz slova
i izvorne datoteke igara čija su pitanja prelivena u druge: Tko je najdalje? (u Jesam li najbliže?), Sportska godina
i Godina pjesme (u Pogodi godinu), Više ili niže: priroda (u Više ili niže), Mit ili istina i Prava ili lažna vijest
(u Točno ili netočno), Nabroji: sport (u Nabroji što više) te tri igre poretka (u novu igru Poredaj, `order.json`).

## Lik, reakcije i publika

- **Lik:** svatko u izborniku na mobitelu odabere jedno od dvanaest lica ili učita svoju sliku (iz galerije ili kamerom).
  Slika se na mobitelu izreže u kvadrat i smanji, a na TV-u je u krugu u boji igrača. Čuva se samo u memoriji servera
  dok soba traje; odabirom nacrtanog lica slika se skida.
- **Reakcije:** dok ne odgovaraš, na mobitelu je red od šest emojija koji polete preko TV-a s tvojim imenom.
- **Publika:** kad je soba puna (osam igrača), sljedeći koji uđu postaju gledatelji (do trideset). Na svakom pitanju
  biraju za koga navijaju i dobivaju 100 bodova ako taj igrač osvoji bodove; mogu slati i reakcije.

## Vođenje igre

**Dalje na mobitelu.** Prvi igrač koji uđe u sobu je kapetan i vodi igru (u lobbyju na TV-u ima oznaku K). Na njegovu se
mobitelu pojavljuje gumb **Pokreni igru**, a zatim **Dalje** kad god igra čeka voditelja, pa nitko ne mora do laptopa.
Ako mu se mobitel odspoji, gumb prelazi na sljedećeg igrača. Kontrole na laptopu i dalje rade.

Kontrole su na dnu host ekrana:

- **Dalje / Završi korak:** sljedeći korak. Koraci s timerom završavaju i sami, kad vrijeme istekne ili kad svi odgovore.
- **Pauza**, **Preskoči pitanje** (bez bodova) i **Bodovi ±** (ručna korekcija po igraču).
- **Resetiraj igru:** prekida igru u bilo kojem trenutku i vraća sve u lobby. Igrači ostaju u sobi, bodovi se brišu.
  Traži dva klika, da se ne dogodi slučajno.
- **Klik na upisani odgovor** nakon otkrivanja: kod tekstualnih igara priznaje ili poništava odgovor,
  a u igri "Misli kao ekipa" spaja dva odgovora (klikni jedan pa drugi). Bodovi se odmah preračunaju.

U **Postavkama** se uključuju i **Supermoći i oklade** te **Finale s ulogom** (prije zadnjeg pitanja svatko ulaže
do pola svojih bodova).

## Igranje preko interneta (HTTPS)

**Tunel s laptopa, besplatno.** Server radi lokalno, a tunel mu daje javni HTTPS URL:

```
npm start
cloudflared tunnel --url http://localhost:5000
```

Host ekran otvori preko URL-a koji tunel ispiše (`https://….trycloudflare.com/host`), da QR vodi na njega.

**Cloud.** `Dockerfile` pakira sve u jedan servis koji sluša na portu 8080. Primjer za Fly.io:

```
fly launch --region fra --ha=false
```

Bitno je da radi **točno jedna instanca**, jer je stanje igre u memoriji. Restart ili novi deploy
briše sobe koje su u tijeku. Nova pitanja i slike ulaze u image, pa dodavanje sadržaja znači novi deploy.

## Dodavanje pitanja

Pitanja su u mapi `content/`, jedna JSON datoteka po igri, a slike u `content/media/`. Server pri
pokretanju provjerava sve datoteke. Ako nešto ne valja, ispiše koju datoteku i koje pitanje treba
popraviti i ne pokrene se.

```json
{
  "roundType": "text-guess",
  "id": "bad-movie-descriptions",
  "category": "Film i serije",
  "title": "Loše opisan film",
  "intro": "Pogodi film iz najgoreg mogućeg opisa.",
  "timeLimitSeconds": 30,
  "questions": [
    {
      "id": "bmd-001",
      "prompt": "Čovjek tri sata baca nakit u vulkan.",
      "image": null,
      "answer": "Gospodar prstenova",
      "accepted": ["lotr", "lord of the rings"],
      "options": null,
      "funFact": null
    }
  ]
}
```

Polja koja vrijede za svaku datoteku:

| Polje | Značenje |
|---|---|
| `roundType` | Mehanika igre, vidi tablicu niže. |
| `id` | Jedinstvena oznaka igre, odnosno pitanja unutar datoteke. |
| `category` | Kategorija u kojoj se igra pojavljuje. Nova kategorija nastaje čim je upišeš u neku datoteku. Bez ovog polja igra ide u "Razno". |
| `title`, `intro` | Naslov i kratko objašnjenje na TV-u prije runde. |
| `timeLimitSeconds` | Vrijeme za jedan korak (odgovor, pisanje, glasanje). |
| `defaultQuestions` | Neobavezno: koliko pitanja lobby predlaže (inače 5). |
| `image` | Neobavezno: datoteka iz `content/media/`. Prikazuje se na TV-u u svim igrama. |
| `funFact` | Neobavezno: prikazuje se nakon otkrivanja odgovora. |
| `placeholder` | `true` označava probno pitanje koje treba zamijeniti. Vlastitim pitanjima to polje ne treba. |

**Sva pitanja koja dolaze s igrom su probna.** Zamijeni ih svojima i sam provjeri činjenice.

### Mehanike (`roundType`)

| `roundType` | Kako se igra | Polja pitanja |
|---|---|---|
| `choice` | Izbor jednog od 2 do 6 odgovora, bodovi za brzinu. | `prompt`, `options`, `answer` (jednak jednom od `options`) |
| `text-guess` | Slobodan upis. Ako pitanje ima `options`, igra se kao izbor. | `prompt`, `answer`, `accepted` (popis priznatih varijanti) |
| `estimate` | Upis broja; bodove nose najbliži. S `min` i `max` na mobitelu je klizač. | `prompt`, `answer` (broj), neobavezno `min`, `max`, `step`, `unit` |
| `bluff` | Svi pišu laž, pa među svim odgovorima traže istinu. | `prompt`, `answer`, `accepted` |
| `who-of-us` | Glasanje za igrača. | `prompt` |
| `herd` | Bodove dobivaju oni koji napišu isto što i većina. | `prompt` |
| `whose-answer` | Anonimni odgovori, zatim se pogađa autor svakoga. | `prompt` |
| `two-truths` | Tri tvrdnje o sebi, ostali traže lažnu. | `prompt` |
| `describe-badly` | Svatko dobije naslov i opiše ga loše, ostali pogađaju. | `answer` (naslov), `accepted`. Jedno pitanje troši po jedan naslov za svakog igrača. |
| `caption` | Svi pišu natpis, pa se glasa za najbolji. | `prompt` i/ili `image` |
| `duel` | Dvoje vodećih odgovara na tri pitanja, ostali se klade. | kao `choice`. Jedno pitanje troši tri unosa iz datoteke. |
| `elimination` | Krivi odgovor izbacuje iz runde, preživjeli dobivaju bonus. | kao `choice` |
| `higher-lower` | Ima li B više ili niže od A? Pogoci u nizu vrijede sve više. | `prompt` (što se uspoređuje), `a`, `aValue`, `b`, `bValue`, neobavezno `unit` |
| `list` | Nabroji što više u zadanom vremenu. | `prompt`, `items`: popis odgovora; odgovor može biti i popis varijanti, npr. `["Bosna i Hercegovina", "BiH"]` |
| `map` | Dodir mjesta na karti; bodove nose najbliži. | `prompt`, `answer` (naziv), `lat`, `lng`. Neobavezno `bounds` `[zapad, jug, istok, sjever]`, na pitanju ili na cijeloj igri. |
| `draw` | Jedan igrač crta pojam, ostali pogađaju. Crtači se izmjenjuju. | `answer` (pojam), `accepted` |
| `order` | Stavke treba poredati dodirom na mobitelu. Boduje se svaka stavka na pravom mjestu. | `prompt`, `items`: 3 do 6 stavki točnim redom. Neobavezno `values`: što se uz svaku stavku prikaže nakon otkrivanja (npr. godina). |

Usporedba upisanog teksta ne gleda velika i mala slova, dijakritiku, interpunkciju ni razmake te
oprašta sitne tipfelere. Sve što želiš dodatno priznati (kratice, prijevode) stavi u `accepted`.

### Slike

- Slike stavi u `content/media/` i navedi ih u polju `image`. Ne preuzimaju se s interneta.
- **Prekriven dio slike** (meme s prekrivenim tekstom): pitanju dodaj
  `"cover": { "x": 4, "y": 75, "w": 92, "h": 17 }`. Vrijednosti su postoci širine i visine slike. Prekrivač nestaje pri otkrivanju odgovora.
- **Slika koja se izoštrava:** igri (ili pojedinom pitanju) dodaj `"effect": "blur"`.
- Zastave (`flag-*.svg`) i obrisi država (`outline-*.svg`) su nacrtani skriptom i mogu ostati. Ostale slike u mapi su obične testne kartice: zamijeni ih svojima.

## Izgled

Ljubičasta podloga s razbacanim oblicima, bijele zaobljene kartice sa sjenom i jedna žuta boja za sat, vodećeg igrača
i glavni gumb. Svaka igra ima svoju boju, znak i vlastiti lik; lik viri iznad pitanja, nervozan je
zadnjih pet sekundi i poskoči kad se otkrije odgovor. Popis igrača desno uvijek pokazuje bodove.

- Boje su na vrhu `web/src/styles.css` (`--bg`, `--accent` i ostale): cijela se paleta mijenja na tom jednom mjestu.
- Boje, znakovi i likovi igara su u `web/src/art.tsx`. Lik je složen od tijela, očiju i pokrivala za glavu prema mjestu igre na popisu `GAMES`; novu igru dopiši na kraj tog popisa da dobije lik koji nitko drugi nema.
- Pravila izgleda su u [DESIGN.md](DESIGN.md). Fontovi Rubik i Bagel Fat One dolaze s aplikacijom (paketi `@fontsource/rubik` i `@fontsource/bagel-fat-one`), pa rade i bez interneta.

## Bodovi

Sve vrijednosti su u `server/appsettings.json`, u sekciji `Scoring`. Ondje su i:

- `GamesPerCategory` i `RecommendedPlaylist`: više se ne koriste (ostale su iz vremena kad je kviz bio jedna igra s kolom).

## Struktura

```
server/            ASP.NET Core + SignalR; poslužuje i buildani frontend te slike
  Game/            Room (soba i automat stanja), IRoundType (sučelje mini-igara), moduli igara, bodovanje
  Content/         učitavanje i validacija sadržaja
server.Tests/      xUnit testovi
web/               React + TypeScript + Vite; /host je TV, /play je mobitel
content/           pitanja (JSON) i content/media/ za slike
```

Nova mini-igra je jedna klasa koja implementira `IRoundType` i upisana je u `RoundTypes.All`.
Na TV-u je prikazuje generički `QuestionView`, a na mobitelu postojeći tipovi unosa
(`choice`, `vote`, `text`, `number`, `slider`, `truths`, `map`, `draw`, `order`), pa frontend u pravilu ne treba dirati.
