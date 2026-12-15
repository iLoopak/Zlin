# Štefánikova × Školní · světla a značení SSZ 15

Soukromý opt-in `-skolniTrafficArt`. Samostatná zkouška v už hratelném centru u Univerzitního centra, nikoli nová křižovatka nebo nový dopravní režim. Po vypnutí flagu hra použije původní materiály a mobiliář.

## Co je doložené

- Město Zlín, [SSZ 15b – Štefánikova × Osvoboditelů + Školní](https://www.zlin.eu/file/6a434e5c7678e4d9810bdb3e), červen 2026, str. 1–2: skutečné světelné řízení a přechody. Jde o výkres **přechodné** úpravy, není podkladem pro dočasné značky, skutečné rozmístění všech hlav ani jejich cyklus.
- [OSM 382799608](https://www.openstreetmap.org/node/382799608) označuje řízenou křižovatku; přechody [256572441](https://www.openstreetmap.org/way/256572441) a [85567857](https://www.openstreetmap.org/way/85567857) mají na společných bodech [800431036](https://www.openstreetmap.org/node/800431036) a [992670926](https://www.openstreetmap.org/node/992670926) `crossing=traffic_signals` a `button_operated=yes`. [40430015](https://www.openstreetmap.org/way/40430015) je jednosměrná třípruhá Štefánikova. Podkladem byl archivní výřez, ne odvození nových předností.
- Ortofoto ČÚZK (`centrum-ortho`, bbox `1965940,6312600,1967140,6313740` v EPSG:3857) potvrzuje pásy rovnoběžné se směrem aut, západní příčnou zastavovací čáru a podélné vedení tří pruhů. Čára vychází přibližně 3,2 m před středem západního přechodu. Polohy modelových sloupků jsou **herní aproximace** u doložených nástupů, nikoli geodetické polohy instalací. Přesná poloha stálých svislých značek nebyla ověřena, proto se nepřidává STOP, Dej přednost ani přikázaný směr.
- © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL 1.0; © ČÚZK Ortofoto a DMR 5G, CC BY 4.0. Stávající [výška a projekce](Centre.md). Žádné fotografie, loga, pixely ortofota nebo výkresu nešly do assetů.

## Varianta

Původních pět dlouhých pruhů na přechod bylo orientováno napříč dráhou aut. Obě zebry mají v alternativě deset krátkých pásů podél aut a jsou oříznuty na přesné zapečené asfaltové trojúhelníky. Šířka značení 3,24 m respektuje **stávající herní nástupy**, i když původní asfaltová značka na ortofotu místy působí širší. Společně s nimi pouze potvrzená stopčára a dvě krátké čáry vedení západních pruhů. Čtyři nástupy včetně všech 447 původních trojúhelníků dlažby a varovných dlaždic jsou převzaté beze změny. Bez zásahu do `Centre.bytes`, kerbů, kolizí nebo tvaru vozovky. Více než 9 cm odstup paint meshe od okraje asfaltu, po výškové síti +23 mm nad stávající rovinou povrchu; nevznikají překryvné pruhy.

Čtyři sloupky s původními modely skříní, stínítky, optikou a tlačítky. Dvě tříbarevné hlavy míří proti doložené jednosměrné západní příjezdové trase. Čtyři dvojbarevné hlavy míří k protilehlému čekajícímu chodci. Odstup každého sloupku od asfaltu 0,63–1,01 m, od nejbližší doložené pěší/cyklo osy 1,24–2,45 m; nejnižší patka má poloměr 0,112 m. Neblokuje osy ani průchozí pásy. Stávající průjezdy a logika se nemění.

**Bez fingovaného řízení:** fungující Březnická má vlastní řadič a stopy jiné křižovatky. Školní ho nedostane omylem. V normálním pohybu varianty optika nesvítí a tlačítka nic nespouštějí. Jen `-skolniSignalProof` zapne v prvních dvou záběrech ručně zvolený bezpečný párový stav pro kontrolu barev (červená pro auta/zelená pro chodce a naopak). Třetí ukazuje obyčejný stav v herní kameře. Nejde o nový program semaforů ani zásah do NPC.

## Ověření a návrat

```sh
python3 Data/Survey/skolni-ssz15.py --check
./build.command
./check.command skolni-ssz-a 1440 833 -skolniSignalProof -atmoTime 12 -atmoWeather dry -atmoWet 0 -atmoPause -batchmode
./check.command skolni-ssz-b 1440 833 -skolniSignalProof -skolniTrafficArt -atmoTime 12 -atmoWeather dry -atmoWet 0 -atmoPause -batchmode
./check.command skolni-ssz-soumrak 1440 833 -skolniSignalProof -skolniTrafficArt -atmoTime 18.5 -atmoWeather dry -atmoWet 0 -atmoPause -batchmode
```

Stejné A/B: `01-vjezd-a-pricna-cara` od výšky řidiče, `02-skolni-prechod-pesinde` ve výšce očí, `03-volna-jizda` z běžné kamery (s `-thirdPerson` lokálně pro variantu přes rameno). Kontrola projde oba původní pěší koridory po 0,42m kolizním poloměru, nasadí stejné body kamery, ohlásí [počty skutečných aktérů a pokrytí směrů](TrafficContinuity.md), nikoli počet bodů na trasách. Ověřit souvislost a čitelnost na fotografované šířce, nízký třpyt za šera a žádný sloup v chodníku/příjezdu. Pokud nový kit chybí, je neplatný nebo již nesouhlasí podklad pod sloupkem, obnoví se původní. Bez nativního Unity/Metal snímku nelze tvrdit skutečnou čitelnost za šera; nasvícení zůstává podmínkou zveřejnění.
