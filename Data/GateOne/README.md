# Brána 1 · náměstí Práce

Pěší průchod **pod spojkou budovy 1** u Desáté, nikoli níže položený podchod pod vozovkou. Půdorys vychází z OSM 55729297 a průchod z 58761619. Smaltovaná jednička, prosklená spojka, boty na kopytech a výloha s tiskem jsou **výtvarná fikce**, ne rekonstrukce firem nebo jejich značek. Směrem do závodu zůstává uzamčená roleta a vývěska. Vchází se jen průchodem, výlohy nejsou nové dveře.

## Obnovit a prověřit

Z kořene repozitáře, bez stahování nových podkladů:

```sh
python3 Data/GateOne/check.py
blender -b --factory-startup --python-exit-code 1 --python Data/GateOne/bake.py -- --blend Build/GateOne/studio.blend
python3 Data/GateOne/check.py
git diff --exit-code -- District/Assets/Resources/GateOne.bytes
```

První kontrola čte přímo export bez Blenderu. Druhý příkaz ho přegeneruje (ověřeno s Blenderem 4.3.2); argumenty od `--` lze vynechat, pokud nechceš pracovní .blend. Edituj [bake.py](bake.py), nikoli výstupní .blend. [check.py](check.py) hlídá trojúhelníky, normály, profily ve čtyřech polích ostění, návaznost na výškopis a to, že při odklopení střechy nezůstane viset ani lišta. Výchozí půdorys ověří ještě `python3 Data/Survey/check-pracegate.py` a `python3 Data/Survey/check-pracepassage.py` (vyžadují balíčky ze Survey). Nejde o test Unity.

V novém buildu pro macOS lze na **stejných pozicích** porovnat staré a nové provedení, bez `-bench` či globálního vypnutí ostatních modelů:

```sh
./check.command brana-pred 1440 833 -pracePassageCheck -gateOneFrames -gateOneBase -atmoTime 12:40 -atmoWeather dry -atmoWet 0 -batchmode
./check.command brana-po 1440 833 -pracePassageCheck -gateOneFrames -atmoTime 12:40 -atmoWeather dry -atmoWet 0 -batchmode
./check.command brana-dest 1440 833 -pracePassageCheck -gateOneFrames -atmoTime 21:15 -atmoWeather rain -atmoWet 1 -batchmode
```

V `Checks/brana-*/player.log` zkontroluj řádek `GATE ONE installed` (před: False; po: True) a závěrečné `ROUTE PASS`. Záběry 01-jednicka (běžná vzdálenost), 02-vylohy (nejbližší zoom), 03-prah a 04-pruchod (odkrytí stropu), 05-zavod (pohled zpět) předcházejí standardní jízdě podchodem v obou směrech a pěší zkoušce bránou. Ve hře ověř čitelnost, odrazy, stín a v dešti zejména přechod pod krytou spojku. Testovací záběry nejsou nová herní kamera.

## Jak navázat jinde

1. Vyber konkrétní důvod, proč jsou dvě sousední plochy různé. Tady vede stopa výměny desek od svodu přes revizní víko ke stávající lampě. Na straně bez obchodů je jiná oprava. Žádné plošné zašpinění. Ve vstupu nepřidávej překážky; co potřebuje skutečnou kolizi nebo reakci na náraz, patří do systému městského vybavení, ne do tohoto modelu.
2. Vycházej z `Site` v [CornerKit](../CornerKit/README.md). [paving.py](paving.py) skládá záplaty podle vazby 60 × 40 cm z Dusk a rozděluje je přesně na hranách a úhlopříčkách čtyřmetrové sítě. Souřadnice jsou už ve výšce světa. Nepoužívej tuhle vazbu na otáčenou dlažbu náměstí, jinou mapovou síť ani most. Žulové pásy nechávají ve středu volný tah. Římsy, svody, záhyby plechu a mřížky fungují siluetou, ne další mapou šumu.
3. Připrav malý ZCK1 pro konkrétní úsek. [CornerKit.cs](../../District/Assets/Scripts/CornerKit.cs) ho načítá před oběma díly parcely. Až po validaci se v [Landmark.cs](../../District/Assets/Scripts/Landmark.cs) vynechají kolidující generická okna a sokly. Zachovej spotřebu generátoru náhodných čísel. [Prace.cs](../../District/Assets/Scripts/Prace.cs) vymění jen jeden původní mesh; při chybě zachová původní bránu a okna. Kolize, pohyb, DMR, mapa i pěší trasa zůstaly beze změny. Pole pouličních světel přidává lokální svit, u roštu a svodů tmavší podklad, [StreetLight.cs](../../District/Assets/Scripts/StreetLight.cs) krytí průchodu před deštěm. Žádný nový shader, světelný objekt ani renderer.
4. Další vhodné úseky: **Tržnice** (práh pasáže, různé stáří plátů, vývěska krejčové), **budova 12** (opotřebený roh expedice u vrátnice a vyměněný kanálek, bez zásahu do cíle mise), **druhá strana Desáté** (navázat výměnu obrub u vjezdu, nezdvojit existující vodicí pásy). U každého nejdřív porovnej identický normální herní pohled a projdi trasu. Nepřenášej mechanicky smalt ani výlohy.

## Původ

Patnáct vlastních objektů z Blenderu, 15 731 vrcholů, 5 901 trojúhelníků před odečtením nahrazených dílů. Používají stávající materiály a [Barlow Condensed Bold](../../District/Assets/Resources/Dispecink/barlow-condensed-OFL.txt) (SIL OFL 1.1). Nové fotografie ani textury nepřibyly. Půdorysy, trasa a reliéf ze [Survey](../Survey/Prace.md): © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), [ODbL 1.0](https://opendatacommons.org/licenses/odbl/1-0/); © ČÚZK, Zeměměřický úřad, DMR 5G / DMP, [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/).
