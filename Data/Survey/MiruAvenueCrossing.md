# Náměstí Míru: pěší přechod přes třídu Tomáše Bati

Původní prozatímní zebra označovaná v `CentreStreets` jako X=760 nevedla k nástupu na žádné straně. Na tomto místě má třída podle otevřeného ortofota souvislé pruhy a podél nich vedou dvě oddělené stezky. Přechod leží přibližně o 26 m dál k východu. Navazuje přes stávající pěší osu [OSM 55781219](https://www.openstreetmap.org/way/55781219), [288608883](https://www.openstreetmap.org/node/288608883) přesně v (783,2429; 67,7368), na [pěší část náměstí](https://www.openstreetmap.org/way/37997544), [sdílenou severní stezku](https://www.openstreetmap.org/way/356709162) a [jižní chodník](https://www.openstreetmap.org/way/256572443). Nejde o dvojici přechodů Školní poblíž X649/671; tu tento výřez nemění.

- Deset krátkých pruhů podél vozovky, jedna souvislá stopčára ve směru stávajícího jednosměrného vjezdu z východu, dvě čárky pokreslení ve stejném místě odstraněny. Kompozici potvrzuje otevřené ortofoto ČÚZK [v rámci Centre](Centre.md), geometrie je ručně přizpůsobena existujícímu hernímu povrchu. Žádné pixely z něj nejsou součástí herních aktiv. © ČÚZK, CC BY 4.0; © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL 1.0.
- Dva zdrojově podložené hmatové pásy jsou v existující dlažbě. Stávající osmi úsekům obruby poklesne jen vykreslená hrana v 2,56m hrdle, volné jádro 2,04 m; původní terén, atlas, fyzické překážky, cesta a směr vozidel zůstávají. Žádné nové sloupky ani docházka přes ulici pro kola, žádné ovládání světel.
- Archivní uzel je tlačítkový světelný přechod. V testovaném okruhu 32 m v herní simulaci je sedm existujících motorových aktérů z východu na západ (čtyři trolejbusy včetně kloubového, tři auta). Nulový protisměr a žádný pěší NPC v tomto lokálním vzorku z 98. Funkční přechod pro NPC vyžaduje zvláštní práci na trase, čekání a vyklizení; tato úprava nic takového nenaznačuje imitovanými LED.

## Kontroly

Kód přechod aktivuje, jen když nový asset i kontrolní body terénu a obě obruby dosud sedí. `-miruZebraBaseline` ponechá staré vizuální značení. Výstup generátoru: 120 trojúhelníků přizpůsobených sklonu DMR, 17,46 m² značek uvnitř asfaltu s osmicentimetrovou nebo větší rezervou. Tři pěší trajektorie (poloměr 42 cm) po 36,77 m, 1 134 ověřených umístění pod C#, výchozí a finální výsledky shodné. Shodné jsou také obrysy všech 3 316 vzorkovaných místních poloh motorových aktérů včetně zadního dílu kloubového vozu a registrace všech 2 229 překážek. Kontroly bez grafiky nenahrazují nativní záběr.

```sh
python3 Data/Survey/miru-zebra.py --check
python3 Data/Survey/check-centre.py
./build.command
./check.command miru-zebra-a 1440 833 -miruZebraProof -miruZebraBaseline -atmoTime 12:40 -atmoWeather dry -atmoWet 0 -atmoPause -batchmode
./check.command miru-zebra-b 1440 833 -miruZebraProof -atmoTime 12:40 -atmoWeather dry -atmoWet 0 -atmoPause -batchmode
./check.command miru-zebra-mokro 1440 833 -miruZebraProof -atmoTime 19:10 -atmoWeather rain -atmoWet 1 -atmoPause -batchmode
```

Porovnat `01-miru-prijezd` (čitelnost malby/stopčáry), `02-miru-oba-nastupy` (návaznost na obou koncích; žádná třetí malba) a `03-puvodni-zebra-pryc` (beze změny průběžných pruhů mimo nový přechod). V mokru bez mihotání malby, bez rozsvícených semaforů. Nativní záběr zatím neověřen.
