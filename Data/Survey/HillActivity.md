# Živá cesta na Slunečnou

Západní chodník mostu, Čepkov, K Pasekám, Pod Babou, Okružní, Družstevní, I. segment a Slunečná mají dohromady 13 dalších pěších. Každý prochází svůj úsek tam i zpět. U obrátky se na chvíli zastaví, večer a v noci (21–6 h) na kratší dobu. Počet ani polohy lidí se při změně času nepřepínají. Cestující na nástupištích jsou samostatní.

Tři auta jedou nahoru, pět dolů. Pod Babou se vracejí po druhé vozovce, ne proti směru po trase trolejbusu. Obě trasy pokračují za hratelný okraj; návrat kamery ani vstup do budovy nevytváří nová auta. Dalších osm aut stojí po dvojicích na parkovištích. Nejde o nové dekorace: používají běžnou fyziku a stejná pravidla nastoupení jako ostatní zaparkovaná auta.

## Podklady

Herní hustota, časování i jednotlivá stání jsou autorská volba, nikoli dopravní průzkum. Osy vycházejí z [místního výřezu](svah.json.gz) a společných tras [svahu](slope.py). Pěší úseky jsou zkrácené nebo vyhlazené části cest 1293380785, 55971401, 33878424, 55971400, 1098999007, 180091729, 100849797, 659107387, 51750167, 33886558, 67304281, 67304299 a 67304252. Parkoviště: 38705962, 770869512, 369999553, 38749327. Data © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), [ODbL 1.0](https://opendatacommons.org/licenses/odbl/1-0/).

## Kontrola průjezdu

Po sestavení spusť obě varianty. Bez přepínače `-hillActivity` funguje původní kontrola `-svahy` beze změny.

```sh
./check.command kopec-den 1440 833 -svahy -hillActivity -atmoTime 12:40 -atmoWeather dry -atmoWet 0 -atmoPause -batchmode
./check.command kopec-noc 1440 833 -svahy -hillActivity -atmoTime 22:21 -atmoWeather rain -atmoWet 1 -atmoPause -batchmode
./check.command cestujici 1440 833 -passengerCheck -passengerAprons -batchmode
```

Každé tři kroky simulace měříme polohy v běžné kameře. Pro jednotlivce je třeba alespoň šest vzorků v řadě, tedy 0,2 s. Nezapočítáváme parkoviště, hráče ani zvláštní postavy nastupující do trolejbusu. V obou směrech musí být v záběru nejméně osm pěších a dva osobní vozy. Nejméně sedm z osmi čtvrtkilometrových úseků musí mít alespoň půl sekundy pohybu, celkově čekáme provoz v alespoň pětině vzorků a žádnou mezeru dlouhou 36 s či více.

Jde o projekci do kamery, nikoli důkaz, že postavu nezakryl strom nebo roh domu. Proto při stoupání ukládáme také `svahy-lide-N.png`, pokud byl chodec blízko středu záběru. Číslování odpovídá úsekům; nemusí vzniknout osm snímků. Zkontroluj je spolu se závěrečným pohledem u Slunečné.
