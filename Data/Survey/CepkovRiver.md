# Čepkov · pěší pokračování k Dřevnici

Studie `-cepkovRiver` doplňuje **první malý blok**, ne celý prázdný pás na
plánu. Tmavá šířka u Gahurovy není všude chybějící 3D terén. V pásu mezi
centrem a Čepkovem (`Z=328…552 m`) už `North`, `Centre` a `Slope` pokrývají
souvislý podklad západně od `X=668 m`. Plán ale ukazoval jen současný
hratelný most, řeku a trať. Východně od `X=668 m` v tomto pásu skutečně
chybí podklad; do něj tento pilot nevstupuje.

## Konkrétní průchod

- Vstup na horní pěšinu [55971387](https://www.openstreetmap.org/way/55971387)
  z již otevřeného Čepkova je u `(294,68; 560,24)`.
- Dole se pěšina spojí přes [1299077828](https://www.openstreetmap.org/way/1299077828)
  se stezkou [882236608](https://www.openstreetmap.org/way/882236608),
  označenou `foot=designated`. Skutečná křižovatka pěšin a ulice
  [Výletní](https://www.openstreetmap.org/way/33886571) má sdílený OSM uzel
  v `(357,35; 507,66)`. Nevzniká značená zebra ani nový most.
- Stezka vyústí zpět do Čepkova u `(257,98; 555,39)`. Průchod oběma
  směry má týž povrch jako dosavadní svět; mezi vstupem a výstupem je 205 m.
- Okolí cesty má asi 1 403 m² nově dostupné plochy jižně od hranice
  `Z=552 m`. Nejbližší voda je 7,72 m, trať 78,77 m, oblast výšky
  Gahurovova mostu 5,42 m a půdorys 41,19 m od obrysu nového úseku.
- Řidičský limit, provoz na Gahurově a přístup do dalších ulic se nemění.
  Naše pěší rozšíření nekříží vodu ani trať a neskáče mezi spodní a horní
  úrovní. Další skutečný most [33886569](https://www.openstreetmap.org/way/33886569)
  zůstává uzavřený, protože DMR pod ním není zaměřená mostovka.

Původní `Slope.bytes`, `SlopeDetail.bytes`, 3D objekty a diagram výšek
zůstávají beze změny. Vedlejší `CepkovRiverBank.bytes` obsahuje kontrolovaný
obrys pěšího úseku a třídy atlasu odvozené z existujících triangulovaných
povrchů. Ve starém atlasu se zapíší jen prázdné buňky a odstraní se jen
zastaralý okraj plánu v místě, kde už je cesta průchozí. Staré údaje o vodě,
trati a mostu se nepřekreslují. Výchozí hra i `-referenceDistrict` zachovají
původní obrys. Chybějící, vadný prostředek nebo jiný hash `Slope` pilot vypne.

## Zdroj a kontrola

© [přispěvatelé OpenStreetMap](https://www.openstreetmap.org/copyright), ODbL 1.0;
výšky ČÚZK DMR 5G použité ve stávajícím [výřezu Svahů](Slope.md).
`cepkov-river-survey.json` ukládá jen původní ID cest a tří okolních ploch,
souřadnice, vybrané veřejné popisné značky a SHA zdrojového OSM souboru.
Neobsahuje Mapy.com ani fotografické podklady.

```sh
python3 Data/Survey/cepkov-river.py --check  # stejný Python/Shapely jako Svahy
python3 Data/Survey/check-slope.py
python3 Data/Survey/check-joins.py
python3 Data/Survey/check-gahurova.py
./build.command
./check.command cepkov-reka-a 1440 833 -cepkovRiverCheck -atmoTime 12 -atmoWeather dry -atmoWet 0 -atmoPause -batchmode
./check.command cepkov-reka-b 1440 833 -cepkovRiverCheck -cepkovRiver -atmoTime 12 -atmoWeather dry -atmoWet 0 -atmoPause -batchmode
./check.command cepkov-most 1280 720 -svahy -cepkovRiver -batchmode
open -n Build/Zlin-Rain.app --args -cepkovRiver
```

A ověří uzavřený výchozí stav. B projde skutečnými pěšími kroky obě větve
oběma směry a hlídá původní most, vodu a jízdní hranici. Nativní snímky
`01-vstup-z-cepkova` až `05-zpet-v-cepkove` vzniknou po sestavení přehrávače.
V nezávislé C# kontrole byl načtený skutečný atlas porovnán bajtově, bez
shaderu Unity; nové kresby i přístup mají podklady v témže terénu. Tento
výsledek nenahrazuje vizuální schválení v nativním sestavení.
