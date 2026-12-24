# Nova pitanja (24. 12. 2026.)

| Što | Izvor | Kako je provjereno |
|---|---|---|
| Kviz pitanja i godine (`nova-pitanja.txt`) | članak engleske Wikipedije naveden u svakom retku | `provjeri-nova.cjs` u članku traži dokaz; rečenice su pročitane jedna po jedna |
| Glavni gradovi | Wikidata (glavni grad države) | `dodaj-nova.cjs` dodaje samo ono što se poklapa |
| Zastave | flag-icons 7.2.3 (MIT) | pregledane na slici |
| Obrisi | karta svijeta koja je već u igri (Natural Earth) | pregledani na slici |
| Mjesta na karti | koordinate iz članka na Wikipediji | mjesta bez koordinata su preskočena |

- `node provjera/provjeri-nova.cjs --show` ispiše dokaz za svako pitanje i javlja slična pitanja koja igra već ima.
- `node provjera/dodaj-nova.cjs` doda u igru ono čega još nema, pa se smije pokrenuti opet.
- Izostavljeno jer izvor nije bio jasan ili je sporno: jestiv med iz grobnica, najprodavanija videoigra; obrisi Ukrajine,
  Cipra, Somalije i Maroka, koje ova karta crta drukčije nego što ih ljudi poznaju.
