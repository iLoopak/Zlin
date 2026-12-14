# Severní cíp Sadu Svobody · Vodní a Bartošova

Malé doplnění uvnitř dosavadního obdélníku: terén mezi centrem a tratí už
existuje a plan ho jen skrýval za hranicí `Z=328`. Pilot nezasahuje na západní
rameno u mostu. Tam se propojuje schodiště/podchod [67028096](https://www.openstreetmap.org/way/67028096)
ve vrstvě −1 s pěšinou [67026068](https://www.openstreetmap.org/way/67026068)
u mostovky; jeho výškové uspořádání se nemění. Žádné otevření podél trati.

## Existující místa a vstupy

- V sadu zůstávají skutečné dvě pěší větve [1234971255](https://www.openstreetmap.org/way/1234971255)
  a [37976991](https://www.openstreetmap.org/way/37976991), napojené na
  jednom společném uzlu v `(518,24; 337,71)`. Mezi nimi je 51,18 m původní
  dlažby (největší podélný spád 12,34 %). Pokračování [65655734](https://www.openstreetmap.org/way/65655734)
  je otevřeno jen k místu doloženého přecházení Bartošovy, nikoli odtud dál
  k trati. Na povrch se nekreslí nová zebra.
- Doložená jízdní spojnice má 148,16 m: Vodní [25773565](https://www.openstreetmap.org/way/25773565),
  [988825058](https://www.openstreetmap.org/way/988825058), [1101461903](https://www.openstreetmap.org/way/1101461903)
  a **jen jižní část ve směru** [988825057](https://www.openstreetmap.org/way/988825057)
  mezi uzly `9139530994` a `808120115`, odkud pokračuje [Bartošova](https://www.openstreetmap.org/way/38196814).
  Leží na stávajícím asfaltu bez přerušení. V nově otevřeném pásu se neukazuje
  domnělá jednosměrná cesta nazpět ani neotvírá celý kruh, vedlejší výjezdy,
  závora nebo soukromé parkoviště.
- Pěší obrys odkrývá 1 544 m² dříve nepřístupné, již modelované čtvrti;
  původní vozovka v nové části obrysu zabírá cca 578 m². Zdrojové výšky
  ve společném řádku `Z=348` jsou bitově shodné. Nejmenší naměřená šířka
  vozovky po ověřené ose je 5,18 m, největší podélný spád 9,0 %.

Žádné změny povrchů, DMR, překážek, scén, půdorysů ani tras vozidel/NPC.
Ve stejném atlasu se odhalí stávající třídy bez starého okraje přes nové
vstupy. U Vodní se také vrátí klasifikace skutečného asfaltu v krátkém
překryvu původních listů, kde atlas chybně kreslil trávu. Hra tím žádnou
vozovku nepřekládá ani neotvírá pro auta. `-centreNorthWedge` odemkne pěší část a atlas, ale jízdní hranici
nemění. Jízdní pokus v doloženém směru vůz na úzkém lomu Vodní u `(492,17;
357,60)` zastavil. Rozšíření hráčské oblasti ani simulace vozu se kvůli
němu nemění; před otevřením auta je nutná samostatná kontrola skutečného
napojení. Výchozí hra, referenční režim nebo neplatný prostředek drží
původní hranice.

## Zdroj a reprodukce

© [přispěvatelé OpenStreetMap](https://www.openstreetmap.org/copyright), ODbL 1.0;
ČÚZK DMR 5G ze stávajících [Centre](Centre.md) a [Slope](Slope.md). Minimální
zdroj ukládá OSM ID uzlů/cest, veřejné značky a místní souřadnice z původních
archivů; bez fotografií a dalších osobních metadat. Pilot je vázaný hashem
na oba ověřené terény.

```sh
python3 Data/Survey/centre-north.py --check
python3 Data/Survey/check-centre.py
python3 Data/Survey/check-joins.py
python3 Data/Survey/check-gahurova.py
./build.command
./check.command centrum-sever-a 1440 833 -centreNorthCheck -atmoTime 12 -atmoWeather dry -atmoWet 0 -atmoPause -batchmode
./check.command centrum-sever-b 1440 833 -centreNorthCheck -centreNorthWedge -atmoTime 12 -atmoWeather dry -atmoWet 0 -atmoPause -batchmode
```

A ověřuje uzavřený původní plánek. B vede skutečným pohybem přes park oběma
směry, bez zpřístupnění silnice pro auta. Pilot se zapíná samostatně;
bez příznaku je chování nezměněné.
