# Party trivia igra: specifikacija

Ovo je specifikacija browser igre za druženje. Radi se u fazama. Implementiraj samo fazu koju korisnik zatraži, a ostatak dokumenta koristi kao kontekst da arhitektura od početka podržava kasnije faze.

## 1. Što gradimo

Party igra u stilu Jackboxa za 2 do 8 igrača (tipično 6) koji sjede u istoj sobi.

- **Host ekran** je otvoren na laptopu spojenom na TV. Prikazuje lobby, pitanja, timer, otkrivanje odgovora i ljestvicu.
- **Igrači** se spajaju mobitelom: skeniraju QR kod s TV-a, upišu ime i mobitel im postaje kontroler.
- Igra se sastoji od više **rundi**. Svaka runda je jedna mini-igra (npr. klasični kviz, blef, loše opisan film) s nekoliko pitanja.
- Cijelo sučelje je na **hrvatskom**. Kod, imena varijabli i komentari su na engleskom.

## 2. Tehnologija

- **Backend:** ASP.NET Core (aktualna LTS verzija) sa SignalR-om.
- **Frontend:** React, TypeScript i Vite. Jedna aplikacija s dvije rute: `/host` i `/play`.
- **Deploy:** backend poslužuje buildani frontend kao statičke datoteke, tako da je sve jedan servis.
- **Stanje:** samo u memoriji servera. Nema baze, nema registracije ni prijave.
- **Sadržaj:** pitanja su u JSON datotekama u mapi `content/`, a slike u `content/media/`.

## 3. Arhitektonska pravila

Ova pravila vrijede od prve faze.

1. **Server je jedini izvor istine.** Klijenti šalju samo namjere (`SubmitAnswer`, `StartGame`, `NextStep`), a server svima šalje novo stanje. Klijenti ne računaju bodove ni vrijeme.
2. **Igra je automat stanja:** `Lobby → RoundIntro → Question → Reveal → Scoreboard → (sljedeće pitanje ili runda) → FinalResults`. Neke igre imaju dodatna stanja (npr. `Collecting` i `Voting` kod blefa).
3. **Timer mjeri server.** Klijentu se šalje vrijeme završetka, a on samo crta odbrojavanje. Odgovor koji stigne nakon isteka se odbija.
4. **Točan odgovor se ne šalje na mobitele prije stanja `Reveal`.** Igrači ga ne smiju moći vidjeti u mrežnom prometu.
5. **Ponovno spajanje je obavezno.** Igrač pri prvom ulasku dobiva `playerId` i tajni token koji se spremaju u `localStorage`. Ako se veza prekine (zaključan ekran, osvježena stranica), igrač se s tim tokenom vraća na isto mjesto s istim bodovima. Isto vrijedi za host ekran.
6. **Mobitel ne smije zaspati.** Na `/play` koristi Screen Wake Lock API tamo gdje je podržan.
7. **Svaka mini-igra je modul** koji implementira zajedničko sučelje (npr. `IRoundType`): koja stanja ima, koji unos traži od igrača, kako boduje i što šalje host ekranu. Nova igra ne smije tražiti izmjene u jezgri.
8. **Tipovi unosa su ponovno iskoristive komponente** na mobitelu: `choice` (2 do 6 gumba), `text`, `number`, `slider`, `vote` (izbor igrača ili tuđeg odgovora). Kasnije dolaze `map` i `draw`.
9. **Host uvijek ima kontrolu:** gumbi za sljedeći korak, pauzu, preskakanje pitanja i ručnu korekciju bodova pojedinog igrača.

## 4. Soba i lobby

- Host otvara `/host` i dobiva sobu s kodom od 4 slova.
- TV prikazuje QR kod koji vodi na `/play?room=KOD`, sam kod i popis spojenih igrača.
- Igrač upisuje ime (jedinstveno u sobi, najviše 12 znakova) i dobiva boju ili avatar.
- Host u lobbyju slaže **popis rundi**: bira koje mini-igre idu, kojim redom i s koliko pitanja. Postoji i gumb "Preporučeni raspored".
- Tko se spoji nakon početka igre ulazi s 0 bodova.

## 5. Bodovanje

Vrijednosti drži u jednoj konfiguracijskoj datoteci da se lako mijenjaju.

- **Točan izbor ili tekst:** 500 bodova i do 500 dodatnih za brzinu, linearno prema preostalom vremenu.
- **Procjena i godina:** bodovi po poretku blizine (1000, 700, 500, 300, 200, 100). Točan pogodak nosi dodatnih 300.
- **Blef:** 1000 za pronalazak točnog odgovora i 500 za svakog igrača koji izabere tvoj lažni.
- **Igre s glasanjem:** 300 bodova po dobivenom glasu.
- Kasnije runde mogu imati množitelj bodova (npr. zadnja runda vrijedi dvostruko).

## 6. Usporedba tekstualnih odgovora

- Prije usporedbe normaliziraj tekst: mala slova, bez dijakritike (č, ć, š, ž, đ), bez interpunkcije i višestrukih razmaka.
- Svako pitanje ima popis prihvaćenih odgovora (`accepted`), npr. "Gospodar prstenova", "LOTR", "Lord of the Rings".
- Dopusti male tipfelere: Levenshtein udaljenost do 2 za odgovore dulje od 6 znakova, a do 1 za kraće.
- Na ekranu `Reveal` host vidi sve upisane odgovore i može jednim klikom nekome priznati ili poništiti odgovor.

## 7. Format sadržaja

Jedna JSON datoteka po mini-igri, npr. `content/bad-movie-descriptions.json`:

```json
{
  "roundType": "text-guess",
  "id": "bad-movie-descriptions",
  "title": "Loše opisan film",
  "intro": "Pogodi film iz najgoreg mogućeg opisa.",
  "timeLimitSeconds": 30,
  "questions": [
    {
      "id": "bmd-001",
      "prompt": "Čovjek tri sata baca nakit u vulkan.",
      "image": null,
      "answer": "Gospodar prstenova",
      "accepted": ["gospodar prstenova", "lotr", "lord of the rings"],
      "options": null,
      "funFact": null
    }
  ]
}
```

- Ako `options` postoji, pitanje se igra kao izbor, a inače kao slobodan unos.
- Polje `image` je putanja unutar `content/media/` i postoji u shemi od prve faze, iako se slike prikazuju tek u fazi 5.
- Server pri pokretanju validira sve datoteke i jasno ispisuje greške (koja datoteka, koje pitanje, što nedostaje).
- Za svaku igru napiši 5 primjera pitanja na hrvatskom da se igra može testirati. Označi ih s `"placeholder": true`, jer će ih korisnik zamijeniti vlastitima i činjenice mora sam provjeriti.

## 8. Faze

Na kraju svake faze: pokreni testove, ažuriraj `PROGRESS.md` (što je gotovo, što nije, poznati problemi) i stani. Ne počinji sljedeću fazu bez zahtjeva.

### Faza 1: jezgra i klasični kviz

- Struktura projekta, build i skripta za lokalno pokretanje jednom naredbom.
- Soba, lobby, QR kod, ulazak igrača, ponovno spajanje (pravila 3.5 i 3.6).
- Automat stanja i sučelje za module mini-igara.
- Tip unosa `choice` i mini-igra **Klasični kviz** (4 odgovora, bodovi za brzinu).
- Host ekran: pitanje, timer, tko je već odgovorio, otkrivanje odgovora, ljestvica, završni poredak.
- Host kontrole iz pravila 3.9.
- Učitavanje i validacija JSON sadržaja.
- Unit testovi za bodovanje i automat stanja.
- Razvojni način rada s lažnim igračima (botovi koji nasumično odgovaraju), da se igra može testirati bez 6 mobitela.

**Gotovo je kad:** se s laptopa i dva mobitela na istoj mreži može odigrati cijela runda kviza, a igrač koji usred pitanja osvježi stranicu ostane u igri s istim bodovima.

### Faza 2: tipovi unosa i tekstualne igre

- Tipovi unosa `text`, `number`, `slider`.
- Usporedba tekstualnih odgovora iz poglavlja 6, s unit testovima.
- Slaganje popisa rundi u lobbyju (poglavlje 4).
- Mini-igre, koje se uglavnom razlikuju samo po sadržaju i tipu unosa:
  - **Točno/netočno brzinska:** niz tvrdnji po 5 sekundi.
  - **Procjena:** upis broja, boduje se blizina.
  - **Pogodi godinu:** slajder, boduje se blizina.
  - **Loše opisan film:** pogodi film iz banalnog opisa radnje.
  - **Hrvatski prijevod naslova:** prikazan je hrvatski naslov, pogađa se originalni.
  - **Tko je to rekao:** citat i ponuđene osobe ili likovi.
  - **Završi slogan:** dopuni slogan iz reklame.
  - **Emoji rebus:** film, serija ili pjesma opisani emojijima.
  - **Prava ili lažna vijest:** bizaran naslov, igrač bira je li stvaran.
  - **Recenzija s jednom zvjezdicom:** pogodi o čemu je ogorčena recenzija.
  - **Google nastavak:** pogodi najčešći nastavak pretrage.
  - **Cenzurirana Wikipedia:** uvod članka sa zacrnjenim riječima, pogodi pojam.

**Gotovo je kad:** host može složiti večer od bilo koje kombinacije ovih igara i odigrati je do kraja.

### Faza 3: igre u kojima sadržaj pišu igrači

Ove igre trebaju dodatna stanja `Collecting` (svi pišu) i `Voting` (svi glasaju), te tip unosa `vote`. Igrač nikad ne može glasati za vlastiti odgovor.

- **Blef:** na teško pitanje svatko piše lažan odgovor. Zatim se prikažu svi lažni i jedan točan, izmiješani. Ako netko upiše točan odgovor, traži se da napiše drugi. Isti lažni odgovori se spajaju.
- **Tko od nas:** pitanje tipa "Tko bi najvjerojatnije...", glasa se za igrača. Na TV-u se prikaže raspodjela glasova.
- **Misli kao ekipa:** svi upisuju odgovor na otvoreno pitanje, a bodove dobivaju oni koji su napisali isto što i najveća grupa. Grupiranje koristi normalizaciju iz poglavlja 6, a host može ručno spojiti odgovore.
- **Čiji je odgovor:** svi anonimno odgovaraju na osobno pitanje, a zatim se za svaki odgovor pogađa tko ga je napisao.
- **Dvije istine i laž:** svatko upiše tri tvrdnje o sebi i označi lažnu, a ostali je traže.
- **Loše opiši sam:** svaki igrač dobije naslov filma i sam ga loše opiše, a ostali pogađaju.

**Gotovo je kad:** sve igre rade s 3 igrača i sa 6 igrača, uključujući slučaj kad netko ne preda odgovor na vrijeme.

### Faza 4: mehanike preko cijele igre

Svaku mehaniku host može uključiti ili isključiti u lobbyju.

- **Jokeri:** svaki igrač ima po jedan 50:50 (uklanja dva kriva odgovora), dvostruke bodove i krađu (uzima 20 % bodova osvojenih na tom pitanju od vodećeg). Aktiviraju se na mobitelu prije odgovora.
- **Zadnji bira:** igrač na dnu ljestvice na mobitelu bira sljedeću rundu između tri ponuđene.
- **Finale s ulogom:** prije zadnjeg pitanja svatko ulaže do 50 % svojih bodova. Točan odgovor ih udvostručuje, a kriv ih oduzima.
- **Dvoboj:** dva igrača odgovaraju na niz pitanja, a ostali se prije toga klade na pobjednika.
- **Ispadanje:** krivi odgovor izbacuje igrača iz runde. Ispali i dalje odgovaraju za male bodove, a zadnji preživjeli dobiva bonus.
- **Više ili niže:** usporedba dviju stvari po nekoj vrijednosti, igra se u nizu dok igrač ne pogriješi.

### Faza 5: slike

- Posluživanje slika iz `content/media/` i prikaz na host ekranu. Slike se učitavaju unaprijed, prije nego što krene timer.
- Validacija pri pokretanju provjerava da svaka referencirana slika postoji.
- **Ne preuzimaj slike s interneta.** Korisnik ih sam dodaje u mapu. Za testiranje generiraj obične obojene slike s tekstom.
- Mini-igre:
  - **Meme: završi izreku.** Slika memea s prekrivenim dijelom teksta. JSON sadrži koordinate pravokutnika koji se prekriva i uklanja na `Reveal`.
  - **Meme: iz kojeg je filma.** Meme kadar, pogađa se film ili serija.
  - **Poster bez naslova.** Korisnik sam priprema slike s uklonjenim naslovom.
  - **Slika koja se otkriva.** Slika kreće jako zamućena ili pikselizirana i izoštrava se kroz vrijeme. Raniji odgovor nosi više bodova.
  - **Natpis za meme.** Slika bez teksta, svi pišu natpis i glasa se za najbolji. Koristi stanja iz faze 3.
- Polje `image` počinje raditi i u svim igrama iz faze 2.

### Faza 6: dodaci (svaka stavka je neovisna)

- **Nabroji što više:** 30 sekundi, igrač tipka odgovore jedan po jedan i odmah vidi je li svaki prihvaćen.
- **Karta:** tip unosa `map`. Igrač tapne lokaciju, a TV prikaže sve odgovore i udaljenosti.
- **Crtanje:** tip unosa `draw`. Jedan igrač crta na mobitelu, potezi se uživo šalju na TV, a ostali tipkaju pogodak.
- **Zvukovi i animacije:** odbrojavanje, točan i kriv odgovor, animirana promjena poretka na ljestvici.
- **Deploy:** Dockerfile i kratke upute za postavljanje na jedan cloud servis s podrškom za WebSocket.

## 9. Izgled

- **Host ekran** je rađen za TV gledan s 3 metra: vrlo velik tekst, jak kontrast, najviše jedno pitanje i odgovori na ekranu, bez skrolanja.
- **Mobitel** se koristi jednom rukom: veliki gumbi preko cijele širine, bez skrolanja tijekom pitanja, jasna potvrda da je odgovor zaprimljen.
- Mobitel prikazuje samo unos i kratku oznaku pitanja. Puni tekst pitanja je na TV-u.
- Ton je zabavan i šaren, s jednom dosljednom paletom boja. Svaki igrač ima svoju boju koja ga prati kroz cijelu igru.

## 10. Kako raditi

- Prije svake faze napiši kratak plan i pričekaj potvrdu.
- Ako je nešto u specifikaciji nejasno ili proturječno, pitaj umjesto da pretpostaviš.
- Ne dodavaj funkcionalnosti koje nisu u fazi na kojoj radiš.
- `README.md` uvijek sadrži ažurne upute za pokretanje i za dodavanje novih pitanja.
