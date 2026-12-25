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
3. Odaberi igru u izborniku i klikni „Igraj”, ili ih složi više u večer pa „Pokreni večer”.

Ostale naredbe:

| Naredba | Što radi |
|---|---|
| `npm run dev` | Isto kao `npm start`, ali s botovima: u lobbyju se pojavi gumb **+ Bot**. Botovi odgovaraju nasumično, unutar nekoliko sekundi. |
| `npm test` | Unit testovi. |
| `node paket/check-content.cjs` | Provjera pitanja: dupli id-jevi, ponovljena pitanja, razlike između hrvatske i engleske verzije. |
| `node paket/check-spoken.mjs` | Provjera da komentator može pročitati svako pitanje. |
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

Kad nitko ne igra, odabrana igra ispuni TV bojom svoje kategorije. Gore su kategorije, dolje ostale igre iste kategorije, a
dolje desno igrači, QR kod i kod sobe. Klik na lica otvara popis igrača (tim, kapetan, „Makni”, „Bodovi na nulu”).

- **Igraj** odmah pokreće odabranu igru. Ona završi svojom tablicom i vrati se u izbornik, a bodovi ostaju i zbrajaju se sa
  sljedećom („Bodovi na nulu” ih briše). Kapetan (prvi spojeni igrač) to može i na mobitelu.
- **Dodaj u večer** slaže party: igre dobiju redni broj, a „Pokreni večer” ih igra jednu za drugom. Party kreće od nule i bodovi
  se zbrajaju kroz sve igre.
- **Mix, Brza večer, Samo kviz, Za upoznavanje** izvuku igre umjesto tebe. Dva brojača mijenjaju **broj igara** (1 do 12) i
  **rundi po igri** (1 do 10 ili „auto”); igra koja nema toliko pitanja traje kraće. Za novi izbor klikni × pa opet na jedan od
  njih. Kapetan može pokrenuti Remix party sa šest igara i sa svog mobitela.
- Blijeda igra još ne može krenuti: uz nju piše što joj nedostaje. Igre za koje je igrača premalo ne prikazuju se.
- **Postavke** (zupčanik): sat, duljina igara, bodovi, supermoći i oklade, finale, zvuk i komentator, izazovi, vlastita
  pitanja, Wi-Fi, jezik.

Tijekom igre gumbi voditelja nestanu kad miš miruje pet sekundi; pomakni ga i vrate se. Razmak je uvijek „Dalje”.

**U parovima:** svatko na mobitelu odabere tim (A do D). Igra kreće kad su svi u timu, postoje barem dva tima i
nijedan tim nema samo jednog igrača; kod neparnog broja jedan tim ima troje.

Jedanaest je igara u parovima. U svima uloge idu ukrug, a svaki član tima dobije iste bodove:

- **Objasni riječ, Pantomima, Pjevušilica, Zabranjene riječi:** jedan objašnjava, glumi ili pjevuši, partner upisuje. Kod
  zabranjenih riječi protivnici na mobitelu vide što se ne smije reći.
- **Asocijacije u timovima:** jedna riječ kao trag za tri riječi s TV-a.
- **Telepatija:** oboje bez dogovora pišu istu riječ; tko se mimoiđe, ima još dva pokušaja za manje bodova.
- **Poznaješ li partnera?** Jedan odgovara o sebi, partner u isto vrijeme pogađa što je odabrao.
- **Slijepi labirint:** jedan vozi, a zidove vidi samo partner. Svi timovi imaju isti labirint, ali zrcaljen.
- **Bomba:** jedan ima bombu, partner upute. Treća pogreška i gotovo.
- **Crtaj po uputama:** jedan opisuje sliku, partner crta. Aplikacija izračuna sličnost, a za tri i više crteža se i glasa.
- **Nabrojite zajedno:** Nabroji što više, ali s jednim popisom za cijeli tim.

Nova igra je obična datoteka u `content/`. Polje `"category"` određuje kategoriju. Redoslijed kategorija je u `Shelves`
(`server/Content/ContentLoader.cs`): Koliko se znamo, Blef i mašta, Mini-igre, Opće znanje, Film i glazba, Geografija,
Logika i riječi, U timovima. Nova kategorija dolazi iza njih.

## Komentator

Komentator naglas čita uvod, pitanja, točan odgovor i zanimljivost, a niz, usamljeni pogodak, tablicu i pobjednika
komentira. Ono što kaže piše dolje lijevo. Dok govori, glazba se stiša. Anagrame i emoji rebuse ne čita, a igre u kojima nema
točnog odgovora ne komentira.

- Uključuje se i isključuje u Postavkama, Zvuk. Ondje se bira i **glas**; izbor pamti preglednik na laptopu.
- Koristi govor samog preglednika, pa ništa ne treba instalirati. Bez glasa za jezik igre samo piše komentare.
- Glasovi s oznakom **Online** (Edge) zvuče prirodnije, ali tekst koji čitaju šalju Microsoftu ili Googleu. To uključuje i imena
  igrača. Bez tvog izbora uzima se glas s računala, ako postoji.
- Sat ne čeka da komentator završi čitanje.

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
  igraču kojeg odabereš). Koriste se na mobitelu dok sat teče, prije vlastitog odgovora i samo u prvom koraku pitanja u kojem odgovaraš
  (u igrama gdje se upisuje više odgovora, samo u prvoj polovici vremena), da se ne mogu odigrati kad je ishod već poznat.
- **Oklada:** dok sat teče, na mobitelu se možeš kladiti da će drugi igrač odgovoriti točno ili krivo. Isplata ovisi
  o tome gdje taj igrač stoji: „točno” na vodećeg nosi 100, na zadnjeg 400, a za „krivo” obrnuto. Promašena oklada
  stoji 200. Jedna oklada po pitanju. Oklada i finale s ulogom postoje samo u igrama u kojima se može pogriješiti
  (kviz, procjena, karta); u nabrajanju i glasanjima ih nema.
- **Niz:** od trećeg točnog odgovora zaredom, svaki donosi 200 više. Niz se vidi uz ime na TV-u. Računa se samo potpuno
  točan odgovor (kod redanja: sve na svom mjestu). Igre u kojima nema krivog odgovora (karta, procjena, nabrajanje,
  valna duljina, Poredaj ekipu, Najbolji crtež) niz ne povećavaju i ne prekidaju.
- **Gornja granica:** jedno pitanje može dati najviše 1500 bodova prije množitelja, da nijedna igra ne odluči večer.
- **Trgovina:** potrošenu supermoć možeš kupiti natrag bodovima između pitanja (50:50 za 300, Krađa za 400,
  Bodovi ×2 za 500). Možeš imati najviše jednu od svake.

## Ako netko ispadne iz igre

- Mobitel pamti igrača: dovoljno je ponovno otvoriti istu adresu u **istom pregledniku** i igra se nastavlja.
- Ako to ne uspije (drugi preglednik, QR čitač koji otvara svoj prozor, anonimni način): skeniraj **mali QR kod u gornjem
  desnom kutu TV-a** i upiši **isto ime**. Dok je taj igrač odspojen, isto ime ga vraća u igru s njegovim bodovima.
  Ime igrača koji je spojen i dalje je zauzeto.
- Mobitel usred igre pita prije zatvaranja stranice (gdje preglednik to dopušta; iPhone to uglavnom ne radi).
- Ako se **poslužitelj** ugasi ili ponovno pokrene, soba se vraća s bodovima (vidi „Da večer teče sama”).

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
- **Glazba** (Postavke, zvuk; uključena dok je ne ugasiš): pjesma u izborniku, tiha podloga dok sat teče, pjesma na
  završnoj tablici i u ponoć. Pjesme su CC0 s OpenGameArta; popis je u `content/media/sound/IZVORI.txt`.

## Nove igre

- **Najbolji crtež** (`draw-best.json`): svi crtaju isti pojam na mobitelu, crteži vise na TV-u bez imena, glasa se za
  najbolji (ne za svoj). Svaki glas nosi 300 bodova. Treba barem troje.
- **Foto-izazov** (`photo.json`): svatko mobitelom slika ono što se traži („najružniji predmet u sobi”), slike idu na TV bez
  imena, glasa se za najbolju (ne za svoju).
- **Poredaj ekipu** (`rank-us.json`): svatko poreda sve igrače („tko bi najdulje preživio na pustom otoku”). Poredak
  ekipe je prosjek svih; bodove nosi svako mjesto na kojem se slažeš s ekipom. Treba barem troje.

## Logika i još tri igre

Police **Logika i riječi** i **Mini-igre** (Spoji put, Zapamti niz):

- **Spoji put** (`path.json`): mreža s brojevima. Jednom crtom, prstom na mobitelu, spoji brojeve redom od 1 do
  zadnjeg tako da prođeš kroz svako polje. Zagonetku poslužitelj svaki put složi iznova, pa se ne ponavlja; datoteka
  samo kaže koliko je velika (`size` 3 do 7) i koliko brojeva ima (`dots`). Rješenja može biti više i svako vrijedi.
- **Brojke** (`quick-math.json`): računanje napamet i nastavljanje niza, na vrijeme.
- **Anagram** (`anagram.json`): izmiješana slova, upiši riječ.
- **Što ih povezuje?** (`clues.json`): tragovi dolaze jedan po jedan, svatko upisuje što ih povezuje. Krivi pokušaj se
  odbija pa se može pogađati dalje. Pogodak na prvom tragu nosi 1000, a svaki sljedeći trag 150 manje.
- **Zapamti niz** (`memory.json`): četiri polja u boji zasvijetle jedno za drugim na TV-u, pa niz ponoviš na mobitelu.
  Svaki je niz dulji od prethodnog (od 3 do 10). Cijeli točan niz nosi pune bodove s brzinom, a djelomičan po 50
  za svako točno polje do prve greške.

Nove igre s brojevima i riječima:

- **Kategorija i slovo** (`letter.json`, Logika i riječi): kategorija i nasumično slovo, svatko upiše riječ. Riječ koju
  nitko drugi nije napisao nosi pune bodove, ista riječ pola. Riječ koja ne vrijedi voditelj poništi klikom na nju
  na laptopu (drugi klik je vraća).
- **Jesam li najbliže?** (`did-i-win.json`, maknuta 24. 12. 2026.): procjena broja, pa uz sve odgovore na TV-u svatko kaže
  misli li da je baš on najbliže. Točna procjena sebe nosi dodatnih 300.

Maknute i spojene igre (2. 12. 2026.): datoteke maknutih igara su u `content/maknuto/` i ne učitavaju se; igra se
vraća premještanjem datoteke natrag u `content/`. Tamo su igre sa slikama koje još nemaju prave slike (Natpis za meme,
Meme: završi izreku, Meme: iz kojeg je filma, Poster bez naslova, Slika koja se otkriva), Završi slogan, Riječi iz slova
i izvorne datoteke igara čija su pitanja prelivena u druge: Tko je najdalje? (u Jesam li najbliže?), Sportska godina
i Godina pjesme (u Pogodi godinu), Više ili niže: priroda (u Više ili niže), Mit ili istina i Prava ili lažna vijest
(u Točno ili netočno), Nabroji: sport (u Nabroji što više) te tri igre poretka (u novu igru Poredaj, `order.json`).

Spojeno 7. 12. 2026. (iste igre s drugim pitanjima): Više ili niže: geografija u Više ili niže, Procjena: znanost u
Procjenu, Google nastavak u Misli kao ekipa (pitanja počinju s „Dovrši pretragu:”), Karta svijeta u Kartu (pitanja o
Europi nose svoj `bounds`). Stare datoteke su u `content/maknuto/` i `content/maknuto/en/`; ne vraćaj ih dok su im
pitanja u spojenoj igri, jer bi se id-jevi ponovili (`node paket/check-content.cjs` to javlja).

Spojeno 24. 12. 2026.: Povijesni, Sportski i Znanstveni kviz u Klasični kviz, Tko to pjeva u Glazbeni kviz, Niz brojeva u
Brojke (prije Brza matematika). Te datoteke ne vraćaj. Maknuti su Dvoboj (`duel.json`) i Jesam li najbliže? (`did-i-win.json`);
njihova pitanja nisu nigdje drugdje, pa se vraćaju premještanjem iz `content/maknuto/` (i `content/maknuto/en/`) u `content/`.

## Lik, reakcije i publika

- **Lik:** svatko u izborniku na mobitelu odabere jednog od dvanaest gostiju (pizza, limun, balon…) ili učita svoju sliku (iz galerije ili kamerom).
  Slika se na mobitelu izreže u kvadrat i smanji, a na TV-u je u krugu u boji igrača. Čuva se samo u memoriji servera
  dok soba traje; odabirom nacrtanog lica slika se skida.
- **Reakcije:** dok ne odgovaraš, na mobitelu je red od šest emojija koji polete preko TV-a s tvojim imenom.
- **Publika:** kad je soba puna (osam igrača), sljedeći koji uđu postaju gledatelji (do trideset). Na svakom pitanju
  biraju za koga navijaju i dobivaju 100 bodova ako taj igrač osvoji bodove; mogu slati i reakcije.

## Da večer teče sama

- **Dalje samo od sebe** (Postavke, Tempo): otkrivanje odgovora, uvod u igru i tablica idu dalje bez klika nakon 5, 8
  ili 12 sekundi. Na gumbu „Dalje” teče odbrojavanje; Pauza ga zaustavlja. Koraci u kojima ekipa razgovara ne idu sami.
- **Svi mogu pritisnuti Dalje** (Postavke, Tijek partyja): inače to mogu samo kapetan i laptop. Kapetana biraš i sam:
  slovo **K** uz igrača u izborniku.
- **Pauza i +15 s** su i na kapetanovu mobitelu (uz „svi mogu” na svima), a na laptopu tipke P i T. Jedan korak može
  dobiti najviše 60 sekundi dodatka.
- **Korak završi čim nema koga čekati:** ako zadnji igrač koji nije odgovorio ispadne, igra nakon pet sekundi ide dalje.
- **Povratak imenom:** tko je ispao, na upisu imena vidi „Vraćaš se u igru?” i svoje ime kao gumb.
- **Wi-Fi** (Postavke): upiši ime mreže i lozinku i TV uz kod igre pokazuje i QR kod za spajanje na Wi-Fi.
- **Upute:** uvod u svaku igru pokazuje dva do četiri kratka koraka, na TV-u i na mobitelu (polje `howTo` u datoteci igre).
- **Tvoj red:** mobitel zavibrira i bljesne kad igra čeka baš tebe (crtaš, objašnjavaš, biraš sljedeću igru).
- **Remix party** pazi na omjer: najviše pola kviza, najviše jedno crtanje i jedna igra u parovima na četiri igre, prvo
  igre koje odgovaraju broju igrača (`bestMin`, `bestMax`; oznaka „4+” na pločici). Gotovi izbori: Brza večer, Samo
  kviz, Za upoznavanje.
- **Razigravanje:** ako na kraju partyja dvoje ili više dijeli prvo mjesto, odlučuje jedno dodatno pitanje.
- **Slika rezultata:** „Spremi sliku” na TV-u i „Podijeli rezultat” na mobitelu.
- **Postavke i soba preživljavaju gašenje:** postavke se pamte u `data/settings.json`, a soba (igrači, bodovi, party u
  tijeku) u `data/rooms.json`. Nakon ponovnog pokretanja TV i mobiteli se sami vrate, a izbornik nudi „Nastavi party”;
  igra koja je bila u tijeku igra se ispočetka. U tim datotekama su i lozinka za Wi-Fi i ključevi igrača, u čitljivom obliku.
- **Vlastita glazba:** zamijeni `menu.mp3`, `clock.mp3`, `final.mp3` ili `midnight.mp3` u `content/media/sound/`; pjesme se
  vrte u krug. Možeš dodati i `reveal.mp3` i `board.mp3` (jedan kratki zvuk). Koje datoteke nema, taj je zvuk sintetiziran.
- **Napeto otkrivanje:** na pitanjima s ponuđenim odgovorima krivi otpadaju jedan po jedan, a bodovi se broje prema gore.
  Mobiteli čekaju TV. Razmak (Dalje) preskače čekanje.
- **Odbrojavanje do ponoći** (Postavke, Tijek partyja; uključeno): 15 minuta prije ponoći TV pokaže sat, zadnju minutu
  igra stane i odbrojava, a u ponoć ide vatromet i tko je tada na vrhu. „Isprobaj odbrojavanje” pokaže to odmah.
  Gleda sat na laptopu.

## Dodaci koje sam uključuješ

Sve je u Postavkama i isključeno dok ga ne uključiš.

- **Foto-izazov** (igra u kategoriji Blef i mašta): TV zada što slikati, svatko slika mobitelom, slike idu na TV bez imena i
  glasa se za najbolju tuđu. Slike ostaju samo u memoriji poslužitelja dok party traje. Zadaci su u `content/photo.json`.
- **Preokreti između igara** (Tijek partyja): uz tablicu se izvuče karta za sljedeću igru: Dvostruki bodovi, Brzi sat
  (svaki sat 30 % kraći), Robin Hood (vodeći daje 500 bodova zadnjem), Uteg za vodećeg (pola bodova) ili Naslijepo
  (bodovi se ne vide do tablice).
- **Zajednički cilj** (Bodovi): svaka igra ima cilj za cijelu ekipu, s trakom na TV-u. Tko ga skupi, svima donosi 300
  bodova (`TeamGoalBonus` u `appsettings.json`). Cilj se računa iz broja igrača, broja pitanja i vrste igre.
- **Težina pitanja** (Tempo): Miješano, Lakše ili Teže. Pitanja u kvizovima imaju oznaku `level` 1 do 3; postavka bira
  prvo pitanja tražene težine, a ostala tek kad ponestane. Oznake su procjena, ne mjerenje.
- **Igra bez TV-a** (Tijek partyja): pitanje se vidi i na mobitelu, a sve što je inače samo na TV-u (tko je što
  odgovorio, karta, crteži) u umanjenom ekranu koji se dodirom povećava. Sobu i dalje treba otvoriti na `/host`.
- **Moja pitanja** (Postavke): na laptopu upisuješ vlastita pitanja u igre koje imaju jednostavan oblik (izbor, upis,
  broj, samo pitanje, riječ). Otvaraju igru u kojoj jesu i pitaju se prije ostalih. Spremaju se u `data/own/`, odvojeno
  od `content/`, pa ih novi paket ne pregazi; najviše 200 po igri.

**Mini-igre** su u tri datoteke: Brzi prsti (`mini.json`), Oštro oko (`mini-eye.json`) i Na pokret (`mini-motion.json`). Vrste (`kind`):
`tap`, `catch`, `timing`, `reaction`, `arrows`, `numbers`, `odd`, `colors`, `aim`, `shake`, `still`, `tilt`, `lights`, `collect`.
Prije igre na pokret ima 10 sekundi za čitanje upute, prije ostalih 4 ili 7.

**Senzori.** Igre na pokret (`shake`, `still`, `tilt`, `lights`, `collect`) trebaju senzore mobitela, a preglednik ih daje samo kad je
igra otvorena preko HTTPS-a (tunel ili hosting, vidi niže). Dok ih svi ne uključe, Na pokret ne može krenuti, a u partyju se te igre preskaču. Stranica `/senzori` pokazuje
rade li senzori na pojedinom mobitelu.

## Vođenje igre

**Dalje na mobitelu.** Prvi igrač koji uđe u sobu je kapetan i vodi igru (u lobbyju na TV-u ima oznaku K). Na njegovu se
mobitelu pojavljuje gumb **Pokreni igru**, a zatim **Dalje** kad god igra čeka voditelja, pa nitko ne mora do laptopa.
Ako mu se mobitel odspoji, gumb prelazi na sljedećeg igrača. Kontrole na laptopu i dalje rade. Kapetan ima i
**Prekini igru** (dva dodira): vraća sve u izbornik, kao „Resetiraj igru” na laptopu.

Nakon poslanog odgovora mobitel pokazuje što si poslao („Tvoj odgovor: …”), i nakon osvježavanja stranice. **Povuci odgovor**
ga vraća dok sat teče i dok netko još nije odgovorio; brzina se tada računa po novom odgovoru. Nema ga u mini-igrama i tamo gdje
igra prima samo točan odgovor (Crtanje, Što ih povezuje?, Spoji put). Ponuđeni odgovori na svakom su mobitelu drugim redom, pa nemaju
slova; boja kruga ista je kao na TV-u.

Kontrole su na dnu host ekrana:

- **Dalje / Završi korak:** sljedeći korak. Koraci s timerom završavaju i sami, kad vrijeme istekne ili kad svi odgovore.
- **Pauza**, **Preskoči pitanje** (bez bodova) i **Bodovi ±** (ručna korekcija po igraču). U istom prozoru je i
  **Makni** uz igrača koji je ispao: radi između igara (uz tablicu, biranje i uvod sljedeće igre), ne usred pitanja.
- **Resetiraj igru:** prekida igru u bilo kojem trenutku i vraća sve u lobby. Igrači ostaju u sobi, bodovi se brišu.
  Traži dva klika, da se ne dogodi slučajno.
- **Klik na upisani odgovor** nakon otkrivanja: kod tekstualnih igara priznaje ili poništava odgovor,
  a u igri "Misli kao ekipa" spaja dva odgovora (klikni jedan pa drugi). Bodovi se odmah preračunaju.

U **Postavkama** se uključuju i **Supermoći i oklade** te **Finale s ulogom** (prije zadnjeg pitanja svatko ulaže
do pola svojih bodova).

## Igranje preko interneta (HTTPS)

**Paket (`Tulumator.exe`) to radi sam, besplatno.** Uz igru pokrene i `cloudflared.exe` (Cloudflare) i dobije privremenu
adresu `https://….trycloudflare.com`. TV ostaje na `localhost:5000/host`, a QR kod vodi na tu adresu. Bez interneta QR vodi na
adresu u kućnoj mreži. Isključuje se u Postavkama, Wi-Fi: „Igra preko interneta”. Adresa je pri svakom pokretanju
nova, a Cloudflare za nju ne jamči. Igra je pokaže tek kad se izvana stvarno otvara (od nekoliko sekundi do dvije minute); ako ne proradi, sama traži novu.

Uz `npm start` isto se dobije s putanjom do programa: `npm start -- --Tunnel=C:/putanja/cloudflared.exe`.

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
  "howTo": ["Pročitaj opis filma na TV-u.", "Upiši naslov filma; sitne tipfelere igra oprašta.", "Točan odgovor nosi bodove, a brži nosi više."],
  "bestMin": 3,
  "bestMax": 8,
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
| `howTo` | Upute u 1 do 4 kratka koraka (svaki najviše 90 znakova): što igrač radi na mobitelu i što nosi bodove. Prikazuju se na TV-u i mobitelima u uvodu igre. |
| `bestMin`, `bestMax` | Neobavezno: za koliko je igrača igra najbolja (nije strogo ograničenje; najmanji broj igrača određuje mehanika). Kvizovima koji rade s bilo koliko igrača ne treba. |
| `timeLimitSeconds` | Vrijeme za jedan korak (odgovor, pisanje, glasanje). |
| `defaultQuestions` | Neobavezno: koliko pitanja lobby predlaže (inače 5). |
| `image` | Neobavezno: datoteka iz `content/media/`. Prikazuje se na TV-u u svim igrama. |
| `funFact` | Neobavezno: prikazuje se nakon otkrivanja odgovora. |
| `level` | Neobavezno, po pitanju: težina 1 (lako), 2 (srednje) ili 3 (teško). Postavka težine daje prednost pitanjima odabranih razina. Ako je označavaš, označi sva pitanja u igri. |

Pitanja koja dolaze s igrom provjerena su prema izvorima na internetu (bilješke su u mapi `provjera/`), ali ih svejedno
pročitaj prije igre: činjenice zastarijevaju, a dio odgovora ovisi o izvoru. `node paket/check-content.cjs` provjerava
oblik datoteka (iste oznake u dvije igre, ponovljene odgovore, raspored točnih odgovora, razlike između hrvatskog i engleskog).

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
| `claim` | Procjena broja, a zatim svatko kaže misli li da je baš on najbliže. | kao `estimate` |
| `clues` | Tragovi dolaze jedan po jedan; svatko upisuje što ih povezuje. | `clues`: 3 do 6 tragova, od najtežeg prema najlakšem; `answer`, `accepted` |
| `memory` | Polja zasvijetle jedno za drugim, a niz se ponavlja na mobitelu. | `length`: duljina niza, 3 do 12 |
| `path` | Jednom crtom spoji brojeve redom kroz svako polje mreže. Zagonetku slaže poslužitelj. | `size`: stranica mreže, 3 do 7; `dots`: koliko je brojeva, 2 do 9 |
| `letter` | Kategorija i nasumično slovo; svatko upiše svoju riječ. | `prompt` (kategorija) |
| `majority` | Glasanje između ponuđenih opcija; boduje se slaganje s većinom. | `prompt`, `options` (barem dvije) |
| `never` | Svatko potajno prizna je li to napravio, pa svi pogađaju koliko ih je. | `prompt` (tvrdnja) |
| `scale` | Jedan igrač vidi metu na skali između dva pojma i daje trag, ostali klizačem pogađaju gdje je. | `left`, `right` (krajevi skale) |
| `rank` | Svatko poreda sve igrače; boduje se slaganje s poretkom ekipe. | `prompt` |
| `mini` | Kratke igre refleksa na mobitelima; najbolji rezultat nosi najviše bodova. | `prompt` (ime mini-igre), `kind`: `tap`, `catch`, `timing`, `reaction`, `shake`, `still` ili `tilt`; `seconds`: trajanje, 5 do 30; `target`: ciljano vrijeme u sekundama, za `timing` |
| `photo` | Svi mobitelom slikaju zadano, slike idu na TV bez imena, pa se glasa za najbolju tuđu. | `prompt` (što se slika; na TV-u piše „Slikaj: …”) |
| `gallery` | Svi crtaju isto na mobitelu, pa se glasa za najbolji crtež. | `prompt` (što se crta) |
| `impostor` | Svi vide tajni pojam osim varalice; svatko kaže jednu riječ, pa se glasa tko blefira. | `prompt` (kategorija pojma), `answer` (tajni pojam), `accepted` |
| `explain` | U timovima: jedan objašnjava riječi s mobitela, suigrači upisuju što misle da jest. S `"verb": "glumi"` na razini igre to je pantomima, s `"pjevuši"` pjevušilica. | `answer` (riječ), `accepted`; `banned`: riječi koje se ne smiju reći. Svaki unos je jedna riječ. |
| `telepathy` | U timovima: svi pišu istu riječ na istu temu, do tri pokušaja. | `prompt` (tema) |
| `partner` | U timovima: jedan odgovara o sebi, ostali pogađaju njegov odgovor. | `prompt`, `options` (2 do 6; nema točnog) |
| `maze` | U timovima: vožnja kroz labirint naslijepo. Labirint slaže poslužitelj. | `size` (polja po stranici, 4 do 9) |
| `bomb` | U timovima: bomba i upute. Dijelove slaže poslužitelj. | `parts` (koliko ih treba riješiti, 2 do 8) |
| `dictate` | U timovima: crtanje po opisu. | `answer` (što je na slici), `strokes`: crte slike, svaka `[x, y, x, y, …]` od 0 do 1 na papiru 4:3 |
| `codes` | U timovima: dvanaest riječi je na TV-u, a jedan suigrač jednom riječju navodi na tri riječi svog tima. | `answer` (riječ). Svaki unos je jedna riječ; za jednu ploču treba ih dvanaest. |

Igra može igrati pitanja druge igre s istim `roundType`: umjesto pitanja ima `"questionsFrom": "<id>"` i prazan `questions`
(Nabrojite zajedno). `list` s `"mode": "pairs"` dijeli popis unutar tima.

Usporedba upisanog teksta ne gleda velika i mala slova, dijakritiku, interpunkciju ni razmake te
oprašta sitne tipfelere: jedno slovo u odgovorima od 5 do 8 slova, dva u duljima, a zamjena dvaju susjednih
slova broji se kao jedno. Odgovori do 4 slova moraju biti točni. Engleski član na početku (the, a, an) se zanemaruje. Sve što želiš dodatno priznati (kratice, prijevode) stavi u `accepted`.

### Slike

- Slike stavi u `content/media/` i navedi ih u polju `image`. Ne preuzimaju se s interneta.
- **Prekriven dio slike** (meme s prekrivenim tekstom): pitanju dodaj
  `"cover": { "x": 4, "y": 75, "w": 92, "h": 17 }`. Vrijednosti su postoci širine i visine slike. Prekrivač nestaje pri otkrivanju odgovora.
- **Slika koja se izoštrava:** igri (ili pojedinom pitanju) dodaj `"effect": "blur"`.
- Zastave (`flag-*.svg`) i obrisi država (`outline-*.svg`) su nacrtani skriptom i mogu ostati. Ostale slike u mapi su obične testne kartice: zamijeni ih svojima.

## Izgled

Pravila izgleda (boje, tipografija, likovi igara, pokret) su u [DESIGN.md](DESIGN.md). Opis izgleda se
više ne vodi ovdje, da ne zastari.

## Bodovi

Sve vrijednosti su u `server/appsettings.json`, u sekciji `Scoring`.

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
