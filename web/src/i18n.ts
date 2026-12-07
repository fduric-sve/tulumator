/**
 * English. The game is written in Croatian; when a room is set to English, every text that reaches the page (ours and
 * the server's alike) is translated on its way into the DOM: text nodes and the placeholder, title and aria-label
 * attributes. The questions themselves come from content/en and are English already.
 *
 * ponytail: texts are matched by their Croatian wording, so a player who types exactly "Dalje" as an answer sees
 * "Next". If that ever matters, give the texts keys and translate where they are written instead.
 */
type Lang = 'hr' | 'en'

/** Whole texts. Leading and trailing spaces and punctuation of the original are kept by translate(). */
const EXACT: Record<string, string> = {
  // The name
  Tulumator: 'Partynator',
  // Menu
  'Nasumične igre. Ti biraš koliko igara i koliko rundi.': 'Random games. You choose how many games and how many rounds.',
  'Sam složi koje će se igre igrati.': 'Put together the games yourself.',
  'Odaberi jednu igru i odmah je igraj.': 'Pick one game and play it right away.',
  'Sat, duljina igara, bodovi, supermoći i zvuk.': 'Clock, game length, points, superpowers and sound.',
  Postavke: 'Settings',
  'Makni iz sobe': 'Remove from the room',
  Makni: 'Remove',
  'Prekini igru': 'End the game',
  'Sigurno? Dodirni opet': 'Sure? Tap again',
  'Stranica se ne otvara? Mobitel mora biti na istom Wi-Fi-ju, a Windows vatrozid mora dopustiti igru na privatnim mrežama.':
    'Page will not open? The phone must be on the same Wi-Fi, and Windows Firewall must allow the game on private networks.',
  oko: 'about',
  Igra: 'Game',
  niz: 'streak',
  'bodovi ×': 'points ×',
  'Još jednom, iste igre': 'Once more, same games',
  'Hitovi večeri': 'Hits of the night',
  'Samo zabava': 'Just for fun',
  'S finalom': 'With the finale',
  'Bez finala': 'No finale',
  ', u timovima': ', in teams',
  Dodaci: 'Extras',
  'Sve isključeno': 'All off',
  'Za ekipu koja igru već zna. Svaki dodatak donosi još nešto na što treba paziti.': 'For a crowd that already knows the game. Each extra adds one more thing to keep track of.',
  Natrag: 'Back',
  Promiješaj: 'Shuffle',
  'Pokreni (': 'Start (',
  'Broj igara': 'Games',
  'Rundi po igri': 'Rounds per game',
  'kako igra kaže': 'as the game says',
  'Još nema igrača': 'No players yet',
  'Igre možeš razgledati. Pokrenuti se mogu čim se netko spoji mobitelom.': 'Have a look around. Games can start as soon as somebody joins on a phone.',
  'Jedna igra': 'One game',
  'Klikni igru i ona odmah kreće': 'Click a game and it starts right away',
  '. Bodovi ostaju za sljedeću igru.': '. Points carry over to the next game.',
  Redom: 'Line-up',
  'Izbaci iz partyja': 'Take out of the party',
  'Klikni igre koje želiš, s bilo koje police, pa „Pokreni”.': 'Click the games you want, from any shelf, then “Start”.',
  ' Klik na igru je izbacuje.': ' Click a game to take it out.',
  ' Igra koja nema toliko pitanja traje kraće.': ' A game with fewer questions than that ends sooner.',
  'Skeniraj ili otvori': 'Scan or open',
  'Kod sobe': 'Room code',
  'Soba ': 'Room ',
  'Zadnji party: ': 'Last party: ',
  'Igrača: ': 'Players: ',
  'Čekamo prve igrače…': 'Waiting for the first players…',
  kapetan: 'captain',
  'u parovima': 'in pairs',
  'Party igre': 'Party games',
  'U parovima': 'In pairs',
  // Settings
  Tempo: 'Pace',
  Bodovi: 'Points',
  'Tijek partyja': 'Party flow',
  Zvuk: 'Sound',
  Izazovi: 'Dares',
  Jezik: 'Language',
  'Sat: ': 'Clock: ',
  ', igre: ': ', games: ',
  ' od 4 uključeno': ' of 4 on',
  ', s glazbom': ', with music',
  ', bez glazbe': ', no music',
  'Ugrađeni izazovi': 'Built-in dares',
  ' vlastitih': ' of your own',
  Sat: 'Clock',
  'Koliko vremena ima svako pitanje.': 'How much time every question gets.',
  'Duljina igara': 'Game length',
  'Koliko pitanja ima jedna igra.': 'How many questions a game has.',
  Opušteno: 'Relaxed',
  Normalno: 'Normal',
  Brzo: 'Fast',
  Kratko: 'Short',
  Dugo: 'Long',
  Glasnoća: 'Volume',
  'Zvukovi igre na TV-u.': 'The sounds of the game on the TV.',
  isključen: 'off',
  Glazba: 'Music',
  'Melodija u izborniku i tiha podloga dok sat teče.': 'A tune in the menu and a quiet bed while the clock runs.',
  'Igra se na bodove': 'Play for points',
  'Bez toga nema tablica, samo zabava.': 'Without it there are no tables, just fun.',
  'Bodovi na mobitelu': 'Points on the phone',
  'Svatko vidi svoje bodove na mobitelu.': 'Everybody sees their own points on their phone.',
  'Supermoći i oklade': 'Superpowers and bets',
  '50:50, dvostruki bodovi, krađa i oklade.': '50:50, double points, stealing and bets.',
  'Ulog na kraju': 'Final wager',
  'Prije zadnjeg pitanja ulažeš do pola bodova.': 'Before the last question you stake up to half your points.',
  'Brzo finale': 'Quick-fire finale',
  'Deset kratkih pitanja za dvostruke bodove.': 'Ten short questions for double points.',
  'Glasanje za igru': 'Vote for the game',
  'Svaki drugi put sljedeću igru biraju svi.': 'Every other time everybody votes for the next game.',
  'Brzi prsti': 'Fast fingers',
  'Uz tablicu: tko prvi dodirne gumb, dobiva 100.': 'With the table: first to tap the button gets 100.',
  'Timski party': 'Team party',
  'Bodovi tima su prosjek njegovih igrača.': 'A team scores the average of its players.',
  'Izazovi za zadnjeg': 'Dares for last place',
  'Svaki u svom retku. Prazno: ugrađeni izazovi.': 'One per line. Empty: the built-in dares.',
  'npr. Sljedeću igru igraj stojeći.': 'e.g. Play the next game standing up.',
  'Jezik igre': 'Language of the game',
  'Mijenja jezik ekrana i pitanja. Nekoliko igara postoji samo na hrvatskom.': 'Screens and questions. A few games exist only in Croatian.',
  // Host controls
  'Kontrole voditelja': 'Host controls',
  'Bodovi na nulu': 'Reset points',
  'Završi korak': 'End this step',
  'Natrag u izbornik': 'Back to the menu',
  Dalje: 'Next',
  Nastavi: 'Resume',
  Pauza: 'Pause',
  'Preskoči pitanje': 'Skip question',
  'Bodovi ±': 'Points ±',
  'Sigurno? Klikni opet': 'Sure? Click again',
  'Resetiraj igru': 'Reset the game',
  'Cijeli zaslon': 'Full screen',
  'Ručna korekcija bodova': 'Adjust points by hand',
  Zatvori: 'Close',
  'Veza je prekinuta, spajam se ponovno…': 'Connection lost, reconnecting…',
  // During a game, on the TV
  Igrači: 'Players',
  bodovi: 'points',
  'Izazov za: ': 'Dare for: ',
  'Konačna tablica': 'Final table',
  'SAD! Dodirni gumb na mobitelu!': 'NOW! Tap the button on your phone!',
  'osvojio bodove': 'scored',
  'bez bodova': 'no points',
  'odgovor je stigao': 'answer is in',
  'čekamo odgovor': 'waiting for the answer',
  krađa: 'steal',
  oklada: 'bet',
  pobjednik: 'winner',
  'Klikni za zvuk': 'Click for sound',
  'Razmak ili Enter': 'Space or Enter',
  'Tipka P': 'P key',
  'Tipka T': 'T key',
  'Preokreti između igara': 'Twists between games',
  'Nakon tablice karta mijenja pravila sljedeće igre.': 'After the table a card changes the rules of the next game.',
  'Preokret: ': 'Twist: ',
  'Igra bez TV-a': 'Play without a TV',
  'Pitanja se vide i na mobitelu.': 'The questions show on the phones too.',
  'Težina pitanja': 'Question difficulty',
  'Vrijedi za kvizove koji imaju označenu težinu.': 'Applies to quizzes whose questions are marked by difficulty.',
  Miješano: 'Mixed',
  Lakše: 'Easier',
  Teže: 'Harder',
  'Zajednički cilj': 'Common goal',
  'Ako ekipa zajedno skupi dovoljno bodova u igri, svi dobivaju bonus.': 'If the company scores enough points together in a game, everybody gets a bonus.',
  // Settings: own questions
  'Moja pitanja': 'My questions',
  'Dolaze prva na red': 'Asked first',
  'Učitavam…': 'Loading…',
  'Odaberi igru lijevo. Vlastita pitanja dolaze prva na red.': 'Pick a game on the left. Your own questions are asked first.',
  'Vlastita pitanja dolaze prva na red.': 'Your own questions are asked first.',
  Pitanje: 'Question',
  'Točan odgovor': 'Right answer',
  Pojam: 'Word',
  'Priznaje se i': 'Also accepted',
  'Odvoji zarezom.': 'Separate with commas.',
  Jedinica: 'Unit',
  'npr. km, kg, godina': 'e.g. km, kg, years',
  '+ opcija': '+ option',
  '− opcija': '− option',
  Spremi: 'Save',
  'Spremi izmjenu': 'Save the change',
  'Nije spremljeno.': 'Not saved.',
  'Još nema vlastitih pitanja.': 'No questions of your own yet.',
  Uredi: 'Edit',
  'Obriši': 'Delete',
  'Sigurno?': 'Sure?',
  'Spremi sliku': 'Save picture',
  'Dalje samo od sebe': 'Move on by itself',
  'Otkrivanje i tablica idu dalje bez klika.': 'Reveals and tables move on without a click.',
  'Isključeno': 'Off',
  'Svi mogu pritisnuti Dalje': 'Everybody can press Next',
  'Inače samo kapetan i laptop.': 'Otherwise only the captain and the laptop.',
  'Nije upisan': 'Not set',
  'Ime mreže': 'Network name',
  'Gosti se spoje skeniranjem koda na TV-u.': 'Guests connect by scanning the code on the TV.',
  Lozinka: 'Password',
  'Prazno: mreža bez lozinke.': 'Empty: a network without a password.',
  '1. Spoji se na Wi-Fi': '1. Join the Wi-Fi',
  '2. Uđi u igru': '2. Join the game',
  'QR kod za Wi-Fi': 'QR code for the Wi-Fi',
  'Postavi za kapetana': 'Make captain',
  'Nastavi party': 'Resume the party',
  'Brza večer': 'Quick night',
  'Samo kviz': 'Quiz only',
  'Za upoznavanje': 'Icebreakers',
  'Najbolje za toliko igrača': 'Best with this many players',
  Razigravanje: 'Tie-break',
  navija: 'fans',
  // Every screen
  'Spajanje…': 'Connecting…',
  'Ne mogu se spojiti. Pokušavam ponovno…': 'Cannot connect. Trying again…',
  'Osvježi': 'Reload',
  // Phone
  'Kod sobe s TV-a': 'Room code from the TV',
  'Drugi kod sobe': 'Another room code',
  'Vraćaš se u igru?': 'Coming back to the game?',
  'Razigravanje: gledaj TV': 'Tie-break: watch the TV',
  'Podijeli rezultat': 'Share the result',
  Slikaj: 'Take a photo',
  Ponovi: 'Retake',
  'Slika nije prihvaćena.': 'The photo was not accepted.',
  'Prikaži ekran': 'Show the screen',
  '· publika': '· audience',
  Pokreni: 'Start',
  Odustani: 'Cancel',
  uzmi: 'take',
  'Potvrdi redoslijed': 'Confirm the order',
  bodova: 'points',
  'Tvoje ime': 'Your name',
  'Uđi u igru': 'Join the game',
  'Nešto je pošlo po zlu.': 'Something went wrong.',
  'Nema veze sa serverom.': 'No connection to the server.',
  'Kupi supermoć': 'Buy a superpower',
  'Bodovi ×2': 'Points ×2',
  Krađa: 'Steal',
  'Odgovor zaprimljen. Čekamo ostale…': 'Answer received. Waiting for the others…',
  'Odgovor zaprimljen': 'Answer received',
  'Čekamo ostale…': 'Waiting for the others…',
  'Bravo!': 'Well done!',
  'Ovaj put ništa': 'Nothing this time',
  'Izazov za tebe': 'A dare for you',
  'Gledaj TV': 'Watch the TV',
  'Tvoj lik': 'Your character',
  'Tvoj tim za igre u parovima': 'Your team for the games in pairs',
  prazno: 'empty',
  'Ti si kapetan: odaberi igru': 'You are the captain: pick a game',
  'Šest nasumičnih igara, bodovi se zbrajaju': 'Six random games, points add up',
  'Igru bira kapetan ili netko za laptopom. Gledaj TV.': 'The captain or somebody at the laptop picks the game. Watch the TV.',
  'Brzi prsti: ': 'Fast fingers: ',
  'Prerano! Ovaj put si ispao iz brzih prstiju.': 'Too early! You are out of fast fingers this time.',
  'SAD!': 'NOW!',
  'Brzi prsti: čekaj znak…': 'Fast fingers: wait for the signal…',
  'Oklada: ': 'Bet: ',
  ' odgovara ': ' answers ',
  točno: 'right',
  krivo: 'wrong',
  ' ili −': ' or −',
  'Oklada na drugog igrača': 'Bet on another player',
  'Hoće li odgovoriti točno ili krivo? Promašena oklada stoji ': 'Will they answer right or wrong? A lost bet costs ',
  'točno +': 'right +',
  'krivo +': 'wrong +',
  'Ta se slika ne može učitati. Probaj drugu.': 'That picture cannot be loaded. Try another.',
  'Promijeni svoju sliku': 'Change your picture',
  'Ili učitaj svoju sliku': 'Or upload your own picture',
  Reakcije: 'Reactions',
  'Za koga navijaš na ovom pitanju?': 'Who are you rooting for on this question?',
  'Gledaš kao publika': 'You are watching as the audience',
  'Ako osvoji bodove, i ti dobivaš 100.': 'If they score, you get 100 too.',
  'Soba je puna, pa si u publici. Na svakom pitanju biraš za koga navijaš.': 'The room is full, so you are in the audience. On every question you pick who you root for.',
  // Phone inputs
  'Odgovor nije prihvaćen.': 'The answer was not accepted.',
  Odgovor: 'Answer',
  Pošalji: 'Send',
  Broj: 'Number',
  Manje: 'Less',
  Više: 'Higher',
  Niže: 'Lower',
  Vrijednost: 'Value',
  LAŽ: 'LIE',
  'laž?': 'lie?',
  'Učitavam kartu…': 'Loading the map…',
  'Smanji kartu': 'Zoom out',
  'Povećaj kartu': 'Zoom in',
  'Povećaj oko svoje oznake za točniji dodir': 'Zoom in around your pin for a more exact tap',
  'Najveće povećanje': 'Fully zoomed in',
  'Dodirni otprilike, pa povećaj': 'Tap roughly, then zoom in',
  Potvrdi: 'Confirm',
  'Dodirni kartu': 'Tap the map',
  Boja: 'Colour',
  gumica: 'eraser',
  boja: 'colour',
  'Obriši sve': 'Clear all',
  'Put nije prihvaćen.': 'The path was not accepted.',
  'Obriši put': 'Clear the path',
  'Vrati jedan': 'Undo one',
  // From the server: the room
  'Odgovor je već poslan.': 'The answer has already been sent.',
  'Neispravan odgovor.': 'Not a valid answer.',
  'To ime je već zauzeto.': 'That name is taken.',
  'Soba je puna.': 'The room is full.',
  'Soba ne postoji.': 'There is no such room.',
  'Nisi u igri.': 'You are not in the game.',
  'Trebaju barem dva tima': 'At least two teams are needed',
  'Vrijeme je isteklo.': 'Time is up.',
  'Vrijeme je isteklo': 'Time is up',
  'Sad nije tvoj red.': 'It is not your turn now.',
  'Najbrži prst': 'Fastest finger',
  'Vruća ruka': 'Hot hand',
  'Kockar večeri': 'Gambler of the night',
  'Lopov večeri': 'Thief of the night',
  'Udar večeri': 'Hit of the night',
  'Glasaj za sljedeću igru': 'Vote for the next game',
  'Zadnji si: izaberi sljedeću igru': 'You are last: pick the next game',
  'Koliko ulažeš?': 'How much do you stake?',
  Glasanje: 'Vote',
  'Zadnji bira': 'Last place picks',
  'Svi glasaju za sljedeću igru': 'Everybody votes for the next game',
  'Finale s ulogom': 'Finale with a wager',
  'Zadnje pitanje! Uloži do pola svojih bodova.': 'Last question! Stake up to half of your points.',
  'Točan odgovor udvostručuje ulog, a krivi ga odnosi.': 'A right answer doubles the stake, a wrong one takes it away.',
  // The built-in dares
  'Sljedeću igru odgovaraj lijevom rukom (ljevaci desnom).': 'Answer the next game with your left hand (lefties with the right).',
  'Do sljedeće tablice govori samo šapatom.': 'Until the next table, only whisper.',
  'Sljedeću igru igraj stojeći.': 'Play the next game standing up.',
  'Prije svakog odgovora glasno reci „lako!”.': 'Before every answer say “easy!” out loud.',
  'Nazdravi pobjedniku ove igre.': 'Raise a toast to the winner of this game.',
  'Do sljedeće tablice svakome se obraćaj s „šefe”.': 'Until the next table call everybody “boss”.',
  'Sljedeću igru drži mobitel naopako.': 'Hold your phone upside down for the next game.',
  'Otpjevaj refren pjesme koju odabere vodeći.': 'Sing the chorus of a song the leader picks.',
  'Napravi deset čučnjeva prije sljedeće igre.': 'Do ten squats before the next game.',
  'Do sljedeće tablice ne smiješ reći „ne”.': 'Until the next table you must not say “no”.',
  // From the server: the games
  'Upiši odgovor.': 'Type an answer.',
  'Nije to. Pokušaj opet.': 'Not that. Try again.',
  'Što ih povezuje?': 'What connects them?',
  'Bez pogotka': 'No hit',
  'Koristi samo zadana slova, svako koliko ga ima.': 'Use only the given letters, each as often as it appears.',
  'Tu riječ već imaš.': 'You already have that word.',
  'Dosta je, čekaj kraj.': 'That will do, wait for the end.',
  'ne vrijedi': 'not valid',
  'Nitko nije složio nijednu riječ.': 'Nobody made a single word.',
  'Nije riječ? Klikni je na laptopu i bodovi se poništavaju. Riječ koju je našao samo jedan vrijedi dvostruko.': 'Not a word? Click it on the laptop and its points go. A word only one player found counts double.',
  'Ponovi niz istim redom': 'Repeat the sequence in the same order',
  'Još gledaj TV.': 'Keep watching the TV.',
  'Ponovi cijeli niz.': 'Repeat the whole sequence.',
  'Zapamti niz!': 'Remember the sequence!',
  'Ovo je bio niz': 'This was the sequence',
  'Ponovi niz na mobitelu': 'Repeat the sequence on your phone',
  'Bez odgovora': 'No answer',
  'Cijeli niz!': 'The whole sequence!',
  'Upiši broj.': 'Type a number.',
  'Broj je izvan raspona.': 'The number is out of range.',
  'u sridu!': 'bullseye!',
  'Upisuj jedan po jedan': 'Type them one by one',
  'Nije na popisu.': 'Not on the list.',
  'To već imaš.': 'You already have that.',
  'Dodirni mjesto na karti.': 'Tap the place on the map.',
  'Što se crta?': 'What is being drawn?',
  'Ti crtaš.': 'You are drawing.',
  'Za crtanje trebaju barem dva igrača.': 'Drawing needs at least two players.',
  'Točno!': 'Correct!',
  Točno: 'Correct',
  Netočno: 'Wrong',
  'Dodiruj redom, od prvog do zadnjeg': 'Tap in order, from first to last',
  'Poredaj sve stavke.': 'Put all the items in order.',
  'Sve na mjestu!': 'All in place!',
  'Odgovori iskreno (anonimno je)': 'Answer honestly (it is anonymous)',
  'Tko je to napisao?': 'Who wrote that?',
  'Nitko nije ništa napisao.': 'Nobody wrote anything.',
  'Dvije istine i jedna laž o tebi': 'Two truths and one lie about you',
  'Upiši sve tri tvrdnje.': 'Type all three statements.',
  'Označi koja je tvrdnja laž.': 'Mark which statement is the lie.',
  'Što je laž?': 'What is the lie?',
  'Koja je tvrdnja laž?': 'Which statement is the lie?',
  laž: 'lie',
  istina: 'truth',
  'Sve laži na jednom mjestu': 'All the lies in one place',
  'Upiši opis.': 'Type a description.',
  'Koji je to film?': 'Which film is it?',
  'Svatko je na mobitelu dobio svoj film.': 'Everybody got a film of their own on their phone.',
  'Opišite ga što lošije, ali tako da ga ostali ipak mogu pogoditi.': 'Describe it as badly as you can, but so the others can still guess it.',
  'Koji je ovo film?': 'Which film is this?',
  'Tko je što opisivao': 'Who described what',
  'Da, ja sam najbliže': 'Yes, I am the closest',
  'Ne, netko je bliže': 'No, somebody is closer',
  'Jesi li baš ti najbliže? Pogledaj odgovore na TV-u.': 'Are you the closest one? Look at the answers on the TV.',
  'Tko je najbliže? Svatko na mobitelu kaže misli li da je to baš on.': 'Who is the closest? Everybody says on their phone whether they think it is them.',
  'Tko je najdalje od točnog odgovora?': 'Who is furthest from the right answer?',
  'Tko je najviše promašio? Glasajte na mobitelu.': 'Who missed by the most? Vote on your phones.',
  'Upiši riječ.': 'Type a word.',
  'isto: pola bodova': 'same: half the points',
  jedinstveno: 'unique',
  'Odgovaraj i ti: svaki točan odgovor nosi 100 bodova.': 'You answer too: every right answer is worth 100 points.',
  'Nitko se nije sjetio riječi.': 'Nobody came up with a word.',
  'Riječ koja ne vrijedi: klikni je na laptopu i bodovi se poništavaju.': 'A word that does not count: click it on the laptop and its points go.',
  'Bez riječi': 'No word',
  'Riječ ne vrijedi': 'The word does not count',
  'Samo ti!': 'Only you!',
  'Netko je napisao isto': 'Somebody wrote the same',
  'Pola bodova.': 'Half the points.',
  'Povuci prstom od 1 do zadnjeg broja, kroz svako polje': 'Drag your finger from 1 to the last number, through every cell',
  'Put još nije dobar: mora proći kroz svako polje i brojeve redom.': 'The path is not right yet: it must pass through every cell and the numbers in order.',
  'Spoji brojeve redom i prođi kroz svako polje.': 'Join the numbers in order and pass through every cell.',
  riješeno: 'solved',
  'Nitko nije stigao do kraja. Ovo je jedno od rješenja.': 'Nobody got to the end. This is one of the solutions.',
  'Riješeno!': 'Solved!',
  'Rješenje je na TV-u.': 'The solution is on the TV.',
  'Nitko ne ispada. ': 'Nobody is out. ',
  'Izvan igre si, ali skupljaš male bodove.': 'You are out, but you still collect small points.',
  'Ispadaš!': 'You are out!',
  'Još si u igri!': 'You are still in!',
  'više ili niže?': 'higher or lower?',
  'Niz kreće ispočetka.': 'The streak starts over.',
  'Tko pobjeđuje u dvoboju?': 'Who wins the duel?',
  'Za dvoboj trebaju barem dva igrača.': 'A duel needs at least two players.',
  'Tko pobjeđuje? Ostali se klade na mobitelu.': 'Who wins? The others bet on their phones.',
  'Neriješeno!': 'A draw!',
  Neriješeno: 'A draw',
  'Pobjeda u dvoboju!': 'You won the duel!',
  'Poraz u dvoboju': 'You lost the duel',
  'Dodiruj redom: prvo onaj tko najviše': 'Tap in order: first whoever is the most',
  'Poredaj sve igrače.': 'Put all the players in order.',
  'Za ovu igru trebaju barem tri igrača.': 'This game needs at least three players.',
  'Za ovu igru trebaju barem dva igrača.': 'This game needs at least two players.',
  'Poredajte cijelu ekipu na mobitelu, i sebe.': 'Rank the whole gang on your phone, yourself included.',
  'Ovako vas je poredala ekipa.': 'This is how the gang ranked you.',
  'Koji je crtež najbolji? Pogledaj TV.': 'Which drawing is the best? Look at the TV.',
  'Sad se crta.': 'Drawing time.',
  'Crtajte na mobitelu. Kad vrijeme istekne, glasa se za najbolji crtež.': 'Draw on your phones. When time is up, you vote for the best drawing.',
  'Nitko nije ništa nacrtao.': 'Nobody drew anything.',
  'Ovaj put bez glasova': 'No votes this time',
  'Dvostruki bodovi': 'Double points',
  'U sljedećoj igri svaki bod vrijedi dvostruko.': 'In the next game every point counts double.',
  'Brzi sat': 'Fast clock',
  'U sljedećoj igri svaki sat traje 30 % kraće.': 'In the next game every clock is 30% shorter.',
  'Vodeći upravo daje 500 bodova zadnjem na tablici.': 'The leader hands 500 points to last place right now.',
  'Uteg za vodećeg': 'A weight for the leader',
  'Tko vodi na početku sljedeće igre, u njoj osvaja upola manje bodova.': 'Whoever leads when the next game starts scores half as much in it.',
  Naslijepo: 'Blind',
  'U sljedećoj igri nitko ne vidi bodove sve do tablice.': 'In the next game nobody sees the points until the table.',
  'Slikajte mobitelom. Kad svi pošalju sliku ili vrijeme istekne, glasa se za najbolju.': 'Take a photo with your phone. When everybody has sent one, or time is up, you vote for the best.',
  'Koja je slika najbolja?': 'Which photo is the best?',
  'Nitko nije poslao sliku.': 'Nobody sent a photo.',
  'Pošalji sliku.': 'Send a photo.',
  'Sad se ne slika.': 'This is not the time for photos.',
  'Ova igra ne prima vlastita pitanja.': 'This game does not take questions of your own.',
  'Tog pitanja više nema.': 'That question is gone.',
  'Ova igra već ima previše vlastitih pitanja.': 'This game already has too many questions of your own.',
  'Ti si varalica': 'You are the impostor',
  'Tko je varalica?': 'Who is the impostor?',
  'Uhvatili su te. Koji je bio tajni pojam?': 'They caught you. What was the secret word?',
  'Sad se samo priča.': 'Now you just talk.',
  'Za Varalicu trebaju barem tri igrača.': 'The impostor game needs at least three players.',
  'Tajni pojam je na mobitelima. Jedan od vas ga ne vidi.': 'The secret word is on your phones. One of you cannot see it.',
  'Svatko redom kaže jednu riječ povezanu s pojmom. Varalica se mora uklopiti. Kad ste gotovi, stisnite „Dalje” i glasajte.': 'In turn, everybody says one word linked to the secret word. The impostor has to blend in. When you are done, press “Next” and vote.',
  'Glasajte na mobitelu.': 'Vote on your phones.',
  'Zadnja šansa: ako pogodi tajni pojam, ipak dobiva bodove.': 'Last chance: guessing the secret word still earns points.',
  'Ali pojam je pogođen.': 'But the word was guessed.',
  'Pojam nije pogođen.': 'The word was not guessed.',
  'Nisu te uhvatili!': 'They did not catch you!',
  'Uhvatili su te, ali znaš pojam': 'They caught you, but you know the word',
  'Uhvatili su te': 'They caught you',
  'Pogodak!': 'Got it!',
  Krivo: 'Wrong',
  'Tvoja riječ': 'Your word',
  Preskoči: 'Skip',
  'Nije to, probaj opet.': 'Not that, try again.',
  'Za ovu igru trebaju timovi.': 'This game needs teams.',
  'Kraj kruga': 'End of the round',
  'S većinom si!': 'You are with the majority!',
  'Ovaj put si u manjini': 'You are in the minority this time',
  Jesam: 'I have',
  Nisam: 'I have not',
  'Samo iskreno. Ostali to još ne vide.': 'Be honest. The others cannot see it yet.',
  'Koliko nas je to napravilo?': 'How many of us have done it?',
  'Jesi li? Odgovori iskreno na mobitelu.': 'Have you? Answer honestly on your phone.',
  'Koliko vas je to napravilo? Procijenite na mobitelu.': 'How many of you have done it? Estimate on your phones.',
  'Točno u broj!': 'Spot on!',
  'Blizu!': 'Close!',
  'Upiši kratak trag.': 'Type a short clue.',
  // What the test bots say
  'Bio sam na Mjesecu': 'I have been to the Moon',
  'Volim pizzu': 'I love pizza',
  'Imam tri mačke': 'I have three cats',
  '„trag”': '“clue”',
  'otprilike tu': 'about here',
  'nema traga': 'no clue',
  'Trag je jedna riječ.': 'A clue is one word.',
  'Trag ne smije biti riječ s ploče.': 'The clue must not be a word from the board.',
  'Trag ne smije sadržavati brojke.': 'The clue must not contain digits.',
  'Opis ne smije sadržavati naslov.': 'The description must not contain the title.',
  'Neriješeno: nema većine, nitko ne dobiva bodove.': 'A tie: no majority, nobody scores.',
  'nitko nije pogodio': 'nobody guessed it',
  'Po jedan iz svakog tima na mobitelu vidi tri riječi svog tima i piše jedan trag.': 'One player from each team sees their team’s three words on the phone and writes one clue.',
  'Ostali iz tima biraju tri riječi na koje se trag odnosi.': 'The rest of the team pick the three words the clue points to.',
  'Napiši uvjerljivu laž': 'Write a convincing lie',
  'Što je istina?': 'What is the truth?',
  'To je točan odgovor! Napiši nešto drugo.': 'That is the right answer! Write something else.',
  'Svatko na mobitelu piše lažan odgovor koji zvuči kao pravi.': 'Everybody writes a fake answer on their phone that sounds like the real one.',
  'To je bila laž': 'That was a lie',
  'Napiši ono što će napisati i ostali': 'Write what the others will write too',
  'klikni odgovor s kojim ga spajaš': 'click the answer you merge it with',
  'Nema dva ista odgovora, nitko ne dobiva bodove.': 'No two answers match, nobody scores.',
  'U većini si!': 'You are in the majority!',
  'Nisi u većini': 'You are not in the majority',
  'Napiši natpis': 'Write a caption',
  'Koji je najbolji?': 'Which one is the best?',
  'Upiši natpis.': 'Type a caption.',
}

type Rule = [RegExp, (m: string[]) => string]
const T = (s: string) => translate(s)
const points = (n: string) => `${n} ${Math.abs(+n) === 1 ? 'point' : 'points'}`
// The verb of the games where one player explains or acts: it comes with the game, in the game's language.
const VERBS: Record<string, string> = { objašnjava: 'explains', glumi: 'acts out' }
const VERB = '(objašnjava|glumi|explains|acts out)'

/** A number of points in Croatian: 1 bod, 2 boda, 5 bodova (and 21 bod, 22 boda, 11 bodova). */
export const bodovi = (n: number) => plural(n, 'bod', 'boda', 'bodova')
/** A number of games: 1 igra, 2 igre, 5 igara. */
export const igre = (n: number) => plural(n, 'igra', 'igre', 'igara')

function plural(n: number, one: string, few: string, many: string): string {
  const ones = Math.abs(n) % 10
  const teen = Math.abs(n) % 100 > 10 && Math.abs(n) % 100 < 20
  return `${n} ${ones === 1 && !teen ? one : ones >= 2 && ones <= 4 && !teen ? few : many}`
}

/** Texts with something inside them: a name, a number, an answer. The captures are translated in turn where it helps. */
const RULES: Rule[] = [
  // Client
  [/^Tablica nakon igre (.*)$/, m => `Table after ${m[1]}`],
  [/^Soba (\w+)$/, m => `Room ${m[1]}`],
  [/^soba (\w+)$/, m => `room ${m[1]}`],
  [/^ · publika (\d+)$/, m => ` · audience ${m[1]}`],
  [/^ · publika: (\d+)$/, m => ` · audience: ${m[1]}`],
  [/^ · najviše pobjeda: (.*)$/, m => ` · most wins: ${m[1]}`],
  [/^(.+) je bio najbrži: \+(\d+)$/, m => `${m[1]} was the fastest: +${m[2]}`],
  [/^Čekaj znak… tko prvi dodirne gumb na mobitelu, dobiva (\d+)\. Tko dirne prerano, ispada\.$/, m => `Wait for the signal… first to tap the button on their phone gets ${m[1]}. Tap too early and you are out.`],
  [/^\. (.+) kao kapetan to može i na mobitelu$/, m => `. ${m[1]}, as captain, can do it from the phone too`],
  [/^Timski party još ne može krenuti: (.*)\. Timovi se biraju na mobitelu\.$/, m => `The team party cannot start yet: ${T(m[1])}. Teams are picked on the phones.`],
  [/^Prva je (.*), a svaku sljedeću bira tko je zadnji\. Bodovi kreću od nule i zbrajaju se\.$/, m => `${m[1]} comes first, and whoever is last picks each next one. Points start from zero and add up.`],
  [/^(.+): manje$/, m => `${T(m[1])}: less`],
  [/^(.+): više$/, m => `${T(m[1])}: more`],
  [/^Makni (.+)$/, m => `Remove ${m[1]}`],
  [/^Tim ([A-D])$/, m => `Team ${m[1]}`],
  [/^Tim $/, () => 'Team '],
  [/^Pitanje (\d+)\/(\d+)$/, m => `Question ${m[1]}/${m[2]}`],
  [/^Ti si birao: u ovoj igri tvoji bodovi vrijede ×(.+)!$/, m => `Your pick: in this game your points count ×${m[1].replace(',', '.')}!`],
  [/^(.+) · pripremi se…$/, m => `${m[1]} · get ready…`],
  [/^(\d+)\. mjesto$/, m => `${ordinal(+m[1])} place`],
  [/^([+-]?\d+) bod(?:a|ova)?$/, m => points(m[1])],
  [/^Od koga uzimaš (\d+) bod(?:a|ova)?\?$/, m => `Who do you take ${points(m[1])} from?`],
  [/^Pokreni (.+)\?$/, m => `Start ${m[1]}?`],
  [/^još (\d+) ig(?:ra|re|ara)$/, m => `${m[1]} ${m[1] === '1' ? 'game' : 'games'} to go`],
  [/^Kapetan: (.+)$/, m => `Captain: ${m[1]}`],
  [/^Cilj ispunjen! \+(\d+) svima$/, m => `Goal reached! +${m[1]} for everybody`],
  [/^Cilj: (\d+) \/ (\d+)$/, m => `Goal: ${m[1]} / ${m[2]}`],
  [/^Zajednički cilj: (\d+) bod(?:a|ova)?$/, m => `Common goal: ${points(m[1])}`],
  [/^Opcija (\d)$/, m => `Option ${m[1]}`],
  [/^Točna je opcija (\d)$/, m => `Option ${m[1]} is the right one`],
  [/^do (\d+)$/, m => `up to ${m[1]}`],
  [/^Polja: (\d+)\/(\d+)$/, m => `Cells: ${m[1]}/${m[2]}`],
  [/^niz (\d+)$/, m => `streak ${m[1]}`],
  [/^ · bodovi ×(\d+)$/, m => ` · points ×${m[1]}`],
  [/^ · (.+) je birao i igra za bodove ×([\d,]+)$/, m => ` · ${m[1]} picked it and plays for points ×${m[2].replace(',', '.')}`],
  [/^Kraj igre · (-?\d+) bod(?:a|ova)?$/, m => `Game over · ${points(m[1])}`],
  [/^lik (\d+)$/, m => `character ${m[1]}`],
  [/^Navijaš za: (.+)$/, m => `Rooting for: ${m[1]}`],
  [/^Tvrdnja (\d)$/, m => `Statement ${m[1]}`],
  [/^polje (\d+)$/, m => `pad ${m[1]}`],
  [/^uneseno (\d+) od (\d+)$/, m => `${m[1]} of ${m[2]} entered`],
  [/^QR kod za (.+)$/, m => `QR code for ${m[1]}`],
  // Server: the room
  [/^Ime mora imati 1 do (\d+) znakova\.$/, m => `A name has 1 to ${m[1]} characters.`],
  [/^Tim još nije odabrao: (.+)$/, m => `Still without a team: ${m[1]}`],
  [/^Tim ([A-D]) ima samo jednog igrača$/, m => `Team ${m[1]} has only one player`],
  [/^Treba barem (\d+) igrača$/, m => `Needs at least ${m[1]} players`],
  [/^Tim ([A-D]) \((.+)\)$/, m => `Team ${m[1]} (${m[2]})`],
  [/^prvi do bodova (\d+) puta$/, m => `first to score ${m[1]} times`],
  [/^niz od (\d+) pitanja s bodovima$/, m => `${m[1]} scoring questions in a row`],
  [/^oklada: (-?\d+)$/, m => `bets: ${m[1]}`],
  [/^ukradeno bodova: (\d+)$/, m => `points stolen: ${m[1]}`],
  [/^(\d+) bodova na jednom pitanju$/, m => `${m[1]} points on one question`],
  [/^(.+) bira sljedeću igru$/, m => `${m[1]} picks the next game`],
  [/^Bot kaže (\d+)$/, m => `Bot says ${m[1]}`],
  // Server: the games
  [/^Što ih povezuje\? Trag (\d+) od (\d+)$/, m => `What connects them? Clue ${m[1]} of ${m[2]}`],
  [/^Trag (\d+) od (\d+)\. Sada vrijedi (\d+) bodova\.$/, m => `Clue ${m[1]} of ${m[2]}. Worth ${m[3]} points now.`],
  [/^na tragu (\d+)$/, m => `on clue ${m[1]}`],
  [/^Pogodak na tragu (\d+)$/, m => `Got it on clue ${m[1]}`],
  [/^Veza: (.*)$/, m => `The link: ${m[1]}`],
  [/^Slova: (.*)$/, m => `Letters: ${m[1]}`],
  [/^Barem (\d+) slova\.$/, m => `At least ${m[1]} letters.`],
  [/^Složi što više riječi\n([\s\S]*)$/, m => `Make as many words as you can\n${m[1]}`],
  [/^Riječi: (\d+)$/, m => `Words: ${m[1]}`],
  [/^Točno do (\d+)\. od (\d+)$/, m => `Right up to ${m[1]} of ${m[2]}`],
  [/^promašaj (.+)$/, m => `off by ${m[1]}`],
  [/^Točan odgovor: ([\s\S]*)$/, m => `Correct answer: ${m[1]}`],
  [/^Tvoj odgovor: (.*)$/, m => `Your answer: ${m[1]}`],
  [/^Pogođeno: (\d+) od (\d+)$/, m => `Found: ${m[1]} of ${m[2]}`],
  [/^Promašaj: (.+)$/, m => `Off by: ${m[1]}`],
  [/^Nacrtaj: (.*)$/, m => `Draw: ${m[1]}`],
  [/^Crta: (.+)$/, m => `Drawing: ${m[1]}`],
  [/^Pogodilo ih je: (\d+)$/, m => `Guessed by: ${m[1]}`],
  [/^Pojam: (.*)$/, m => `The word: ${m[1]}`],
  [/^Na mjestu: (\d+) od (\d+)$/, m => `In place: ${m[1]} of ${m[2]}`],
  [/^(.+): dvije istine i jedna laž$/, m => `${m[1]}: two truths and a lie`],
  [/^Opiši što lošije: (.*)$/, m => `Describe as badly as you can: ${m[1]}`],
  [/^Opis: (.+)$/, m => `Described by: ${m[1]}`],
  [/^Sebe su dobro procijenili: (.*)$/, m => `Judged themselves right: ${m[1]}`],
  [/^pogodili: (.*)$/, m => `guessed by: ${m[1]}`],
  [/^Izjednačeno na vrhu: (.*)\. Odlučuje jedno pitanje: tko prvi točno odgovori\.$/, m => `Tied at the top: ${m[1]}. One question decides: the first right answer wins.`],
  [/^Najgori promašaj su prepoznali \(\+(\d+)\): (.*)$/, m => `Spotted the worst miss (+${m[1]}): ${m[2]}`],
  [/^(.*) na slovo (\S+)$/, m => `${m[1]} starting with ${m[2]}`],
  [/^Riječ mora početi slovom (\S+)\.$/, m => `The word must start with ${m[1]}.`],
  [/^U igri: (.*)$/, m => `In the game: ${m[1]}`],
  [/^Ispadaju: (.*)\. $/, m => `Out: ${m[1]}. `],
  [/^Preživjeli s bonusom: (.*)$/, m => `Survivors with a bonus: ${m[1]}`],
  [/^Još u igri: (.*)$/, m => `Still in: ${m[1]}`],
  [/^Niz: (\d+)$/, m => `Streak: ${m[1]}`],
  [/^Dvoboj · (.*)$/, m => `Duel · ${m[1]}`],
  [/^Pobjeda: (.+)!$/, m => `Winner: ${m[1]}!`],
  [/^Pobjeda: (.+)$/, m => `Winner: ${m[1]}`],
  [/^S ekipom se slažeš na (\d+) od (\d+) mjesta$/, m => `You agree with the gang on ${m[1]} of ${m[2]} places`],
  [/^Crtež ([A-Z])$/, m => `Drawing ${m[1]}`],
  [/^Slika ([A-Z])$/, m => `Photo ${m[1]}`],
  [/^Slikaj: (.*)$/, m => `Take a photo: ${m[1]}`],
  [/^Svi slikaju: (.*)$/, m => `Everybody shoots: ${m[1]}`],
  [/^Glasova za tvoju sliku: (\d+)$/, m => `Votes for your photo: ${m[1]}`],
  [/^Pitanje nije potpuno: (.*)$/, m => `The question is not complete: ${m[1]}`],
  [/^Svi crtaju: (.*)$/, m => `Everybody draws: ${m[1]}`],
  [/^Glasova za tvoj crtež: (\d+)$/, m => `Votes for your drawing: ${m[1]}`],
  [/^Kategorija: (.*)$/, m => `Category: ${m[1]}`],
  [/^Varalica je (.+), i uhvaćena je$/, m => `The impostor is ${m[1]}, and got caught`],
  [/^Varalica je (.+), i nije uhvaćena!$/, m => `The impostor is ${m[1]}, and got away!`],
  [/^Varalica je (.+)!$/, m => `The impostor is ${m[1]}!`],
  [/^Varalica: (.+)$/, m => `Impostor: ${m[1]}`],
  // "Što Ana objašnjava?": only with the verb of one of those games, so that no other question is taken for it.
  [new RegExp(`^Što (.+) ${VERB}[?]$`), m => `${m[1]} ${VERBS[m[2]] ?? m[2]}. What is it?`],
  [new RegExp(`^(.+) ${VERB}, pogađa: (.*)$`), m => `${m[1]} ${VERBS[m[2]] ?? m[2]}; guessing: ${m[3]}`],
  [/^Na redu je Tim ([A-D])\. Riječi stižu na mobitel čim krenete: stisnite „Dalje”\.$/, m => `Team ${m[1]} is up. The words arrive on the phone as soon as you start: press “Next”.`],
  [/^Tim ([A-D]): pogođeno (\d+)$/, m => `Team ${m[1]}: ${m[2]} guessed`],
  [/^Tim ([A-D]): (\d+)$/, m => `Team ${m[1]}: ${m[2]}`],
  [/^Jesam: (\d+)$/, m => `I have: ${m[1]}`],
  [/^Napravilo nas je: (\d+)$/, m => `Of us, it was: ${m[1]}`],
  [/^Meta je (\d+)\. (.*)\. Napiši trag koji vodi baš tamo\.$/, m => `The target is ${m[1]}. ${m[2]}. Write a clue that leads right there.`],
  [/^Trag: „(.*)”\. Gdje je meta\? Namjestite klizač\.$/, m => `Clue: “${T(m[1])}”. Where is the target? Set the slider.`],
  [/^Trag: „(.*)”\. Odaberi (\d)\. riječ od (\d)\.$/, m => `Clue: “${T(m[1])}”. Pick word ${m[2]} of ${m[3]}.`],
  [/^Trag: „(.*)”\. (0 = .*)$/, m => `Clue: “${T(m[1])}”. ${m[2]}`],
  [/^Trag: „(.*)”$/, m => `Clue: “${T(m[1])}”`],
  [/^Trag daje (.+)$/, m => `${m[1]} gives the clue`],
  [/^(.+) vidi metu na skali od 0 do 100 i smišlja trag\.$/, m => `${m[1]} sees the target on a scale from 0 to 100 and thinks of a clue.`],
  [/^Meta: (\d+)$/, m => `Target: ${m[1]}`],
  [/^Vaše riječi: (.*)\. Napiši JEDNU riječ koja ih povezuje\.$/, m => `Your words: ${m[1]}. Write ONE word that connects them.`],
  [/^laž: (.*)$/, m => `lie: ${m[1]}`],
  [/^glasova: (\d+)$/, m => `votes: ${m[1]}`],
  [/^([\s\S]*): više ili niže\?$/, m => `${m[1]}: higher or lower?`],
  [/^Ispadaju: (.*)\. Još u igri: (.*)$/, m => `Out: ${m[1]}. Still in: ${m[2]}`],
  [/^Ispadaju: (.*)\. Preživjeli s bonusom: (.*)$/, m => `Out: ${m[1]}. Survivors with a bonus: ${m[2]}`],
  [/^Nitko ne ispada\. Još u igri: (.*)$/, m => `Nobody is out. Still in: ${m[1]}`],
  [/^Nitko ne ispada\. Preživjeli s bonusom: (.*)$/, m => `Nobody is out. Survivors with a bonus: ${m[1]}`],
  // The teams' clues in a row, joined with a middle dot: each is translated by itself.
  [/^(Tim [A-D]: „.*?”) · (.+)$/, m => `${T(m[1])} · ${T(m[2])}`],
  [/^Tim ([A-D]): „(.*)”$/, m => `Team ${m[1]}: “${T(m[2])}”`],
  [/^Tim ([A-D]): (.*)$/, m => `Team ${m[1]}: ${m[2]}`],
  [/^(„?)Bot kaže (\d+)(”?)$/, m => `${m[1]}Bot says ${m[2]}${m[3]}`],
]

const ordinal = (n: number) => `${n}${n % 10 === 1 && n !== 11 ? 'st' : n % 10 === 2 && n !== 12 ? 'nd' : n % 10 === 3 && n !== 13 ? 'rd' : 'th'}`

const cache = new Map<string, string>()
/** A Croatian text in English, or the text itself when there is nothing to say about it. */
export function translate(text: string): string {
  const known = cache.get(text)
  if (known != null) return known
  const [, lead, core, trail] = /^(\s*)([\s\S]*?)(\s*)$/.exec(text)!
  let out = EXACT[text] ?? (EXACT[core] != null ? lead + EXACT[core] + trail : null)
  if (out == null) {
    for (const [pattern, write] of RULES) {
      const m = pattern.exec(text) ?? pattern.exec(core)
      if (m) {
        out = m.input === text ? write(m) : lead + write(m) + trail
        break
      }
    }
  }
  out ??= text
  if (cache.size < 5000) cache.set(text, out)
  return out
}

let lang: Lang = 'hr'
export const language = () => lang
const ATTRIBUTES = ['placeholder', 'title', 'aria-label']
// What the page said in Croatian, so the language can be switched back, and what we wrote ourselves.
const original = new WeakMap<Node, string>()
const written = new WeakMap<Node, string>()

function show(node: Node) {
  const current = node.nodeValue ?? ''
  if (written.get(node) === current) return // our own translation coming back through the observer
  original.set(node, current)
  if (lang !== 'en') return
  const english = translate(current)
  if (english === current) return
  written.set(node, english)
  node.nodeValue = english
}

function visit(node: Node) {
  if (node.nodeType === Node.TEXT_NODE) return show(node)
  if (!(node instanceof Element) || node.tagName === 'SCRIPT' || node.tagName === 'STYLE') return
  for (const name of ATTRIBUTES) {
    const attribute = node.getAttributeNode(name)
    if (attribute) show(attribute)
  }
  node.childNodes.forEach(visit)
}

function restore(node: Node) {
  const back = (n: Node) => {
    const croatian = original.get(n)
    if (croatian != null && n.nodeValue !== croatian) n.nodeValue = croatian
    written.delete(n)
  }
  if (node.nodeType === Node.TEXT_NODE) return back(node)
  if (!(node instanceof Element)) return
  for (const name of ATTRIBUTES) {
    const attribute = node.getAttributeNode(name)
    if (attribute) back(attribute)
  }
  node.childNodes.forEach(restore)
}

/** Switches the language of everything on the page. Called with what the room says, on every update. */
export function setLang(next: string | null | undefined) {
  const wanted: Lang = next === 'en' ? 'en' : 'hr'
  if (wanted === lang) return
  lang = wanted
  try {
    localStorage.setItem('lang', lang)
  } catch {
    // private window: the language is simply asked for again next time
  }
  document.documentElement.lang = lang
  document.title = lang === 'en' ? 'Partynator' : 'Tulumator'
  if (lang === 'en') visit(document.body)
  else restore(document.body)
}

/** Starts translating. Before the room has spoken, a link with ?lang=en or the last language used decides. */
export function startI18n() {
  new MutationObserver(changes => {
    for (const change of changes) {
      if (change.type === 'childList') change.addedNodes.forEach(visit)
      else if (change.type === 'characterData') show(change.target)
      else if (change.attributeName && change.target instanceof Element) {
        const attribute = change.target.getAttributeNode(change.attributeName)
        if (attribute) show(attribute)
      }
    }
  }).observe(document.body, { subtree: true, childList: true, characterData: true, attributes: true, attributeFilter: ATTRIBUTES })
  let remembered: string | null = null
  try {
    remembered = localStorage.getItem('lang')
  } catch {
    // no storage
  }
  setLang(new URLSearchParams(location.search).get('lang') ?? remembered)
}
