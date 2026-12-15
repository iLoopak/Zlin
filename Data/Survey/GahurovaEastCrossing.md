# tř. Tomáše Bati × Gahurova (17a) · východní přechod

Původní procedurální zebra byla přibližně **7,65 m** od skutečného přechodu a jednotlivé dlouhé pruhy kreslila napříč směrem aut. Nahrazuje ji deset krátkých pruhů podél vozovky, přesně kolem (X 416,3837 / Z 76,0189). Dvě původní podélné čárky zasahovaly do nové zebry; přes toto místo už nejdou. Dva nástupy mají nízký varovný pás ve stávající dlažbě a 2,16 m široké snížení původní obruby se dvěma krátkými přechodovými hranami. Celkem se částečně nahradí osm původních částí obruby v rámci dvou hrdlel dlouhých 2,72 m. Povrchy, výšky, fyzické překážky, svítidla i trasy jinak zůstávají. Nevýraznou stopčáru ve stínu nepřebíráme jako přesný podklad a neosazujeme neověřené dopravní značky.

## Podklady a hranice

- [Oznámení města a výkres projektu 17a](https://www.zlin.eu/file/6a2119fbd9617150700c5318) potvrzuje řízený uzel. Stavební schéma zachycuje přechodný stav a neurčuje herní časování.
- Východní přechod [OSM 451232356](https://www.openstreetmap.org/way/451232356) přes [701150590](https://www.openstreetmap.org/node/701150590) propojuje chodník [310117713](https://www.openstreetmap.org/way/310117713) na jihu a smíšenou stezku [356709153](https://www.openstreetmap.org/way/356709153) na severu. Poloha a orientace pruhů je čitelná i ve stínu na ortofotu ČÚZK podle [rozsahu Centre](Centre.md). Rozměry jsou fit na šířku ve hře, ne geodetická dokumentace.
- Všechny čtyři skutečné přechody mají archivní protějšek: [374,72 / 64,13](https://www.openstreetmap.org/way/1332911572) na západě, [394,91 / 90,88](https://www.openstreetmap.org/node/388276971) na severu, [396,95 / 55,40](https://www.openstreetmap.org/node/800430964) na jihu a výše zahrnutý východ. Ostatní tři zůstávají nezměněné. Osa východního jednosměrného příjezdu [172893651](https://www.openstreetmap.org/way/172893651) nevytváří další opačný jízdní směr, západní větev [51732363](https://www.openstreetmap.org/way/51732363) je odjezd.
- © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL 1.0; © ČÚZK Ortofoto ČR a DMR 5G, CC BY 4.0. Ve hře nejsou obrazové části výkresu, leteckého snímku nebo fotografie.

## Pohyb se nemění

Vzorky celých stávajících tras `Agent.At` (0,13 m parametru), průjezd příčnými branami na všech čtyřech ramenech a geometrické obrysy. Východ → západ **3** trolejbusy včetně kloubového, východ → sever **4** (linka 9 a 3 auta), sever → jih **8** aut, jih → sever **2** auta. Žádné jiné směry a **0/98** stávajících pěších aktérů v okruhu 35 m. Proto nepřidáváme světelný program ani řídicí stav, který by vypadal jako hotová křižovatka.

Samostatný průzkum skutečného obrysu přes zalomení: nejmenší odstup linky 9 od míst, kde snižujeme starou obrubu, je přibližně **0,20 m** v měřených vzorcích, pro běžný trolejbus **0,30 m**, pro zadní díl kloubového **0,32 m**. Starý průjezd linky 9 zároveň v jednom okamžiku zasahuje **6,14 m²** mimo asfalt, kde kolem (408,35 / 78,05) přestává navazovat vnitřní roh. Není to nová překážka ani opravená fyzika. Nejbližší existující zastavení linky 9 je 171 m od středu uzlu. Než přidáme sloupky či nové trasy, je třeba samostatně vyřešit přesah a ověřit zastavení, prostor zadní části, odbočení a čekání chodců, nikoli odhadovat nové přednosti.

## Ověření

```sh
python3 Data/Survey/gahurova-east-crossing.py --check
python3 Data/Survey/check-centre.py
./build.command
./check.command gah-east-a 1440 833 -gahEastProof -gahEastBaseline -atmoTime 12:40 -atmoWeather dry -atmoWet 0 -atmoPause -batchmode
./check.command gah-east-b 1440 833 -gahEastProof -atmoTime 12:40 -atmoWeather dry -atmoWet 0 -atmoPause -batchmode
./check.command gah-east-mokro 1440 833 -gahEastProof -atmoTime 19:10 -atmoWeather rain -atmoWet 1 -atmoPause -batchmode
```

Porovnat pohledy `01-vychod-prijezd`, `02-vychod-nastup`, `03-vychod-volna-chuze`: stejný tok ulice, napojení až 28 m na obě pojmenované stezky, žádná malba na trávě a žádné mihotání na asfaltu. Tři pěší trajektorie s poloměrem 42 cm a všechny počty dopravních aktérů procházejí A/B bez grafiky. 118 trojúhelníků se společnými terénními rovinami, 15,71 m² malby uvnitř asfaltu. `-gahEastBaseline` vrátí starý vzhled; pokud nesouhlasí poloha obou obrub, výška pod meshem nebo jeho soubor, hra ponechá předchozí stav. Nativní Unity záběr se kontroluje zvlášť.
