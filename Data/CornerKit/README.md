# Detail Zlína z Blenderu

Spusť z kořene repozitáře. Pro kontrolu stačí Python 3, pro nové vygenerování Blender (ověřeno s 4.3.2). Bez knihoven navíc a bez stahování dat.

```sh
python3 Data/CornerKit/check.py
blender -b --factory-startup --python-exit-code 1 --python Data/CornerKit/build.py
python3 Data/CornerKit/check.py
git diff --exit-code -- District/Assets/Resources/CornerKit.bytes District/Assets/Resources/DistrictKit.bytes
```

Druhý příkaz přepíše oba soubory v Resources. Vstupem je stávající `Site.bytes`, po změně mapy znovu prověř usazení modulů. Poslední příkaz má být na čistém checkoutu bez výstupu, pokud používáš stejný Blender a nezměnily se podklady.

## Jak upravit model a prohlédnout výsledek

```sh
blender -b --factory-startup --python-exit-code 1 --python Data/CornerKit/build.py -- \
  --blend Checks/CornerKit/Zlin.blend --preview Checks/CornerKit
```

Volitelný `.blend` obsahuje 42 pojmenovaných objektů seskupených podle místa. Pro trvalé úpravy měň zdrojové profily a rozmístění v Pythonu. Exportér nečte ruční změny z dříve uloženého `.blend`. V Unity nejsou potřeba Blender ani Python.

- [atlas.py](atlas.py): čtyři západní pole jižního průčelí Atlasu (OSM 55729300). Skutečná ostění, přesah parapetů a římsy, tři okenní díly, světlíky, rolety, sokl s větráním a svod. Zbytek fasády včetně portálu zůstává v Unity. Za novými poli počítá model s podkladem zapuštěným o 0,50 m, na východě se napojuje na zachovaný pilíř.
- [crossings.py](crossings.py): přechody u Atlasu, Dvacáté a dvě části přechodu na Březnické. Čáry i dlažba se dělí na trojúhelnících výškopisu ze Survey.cs. Malba je 21 mm nad vozovkou; varovné pásy nestojí v jízdní dráze. Modely nemění kolize.
- [cycle_lanes.py](cycle_lanes.py): oddělené příjezdové cyklopruhy na obou stranách Březnické, dva krátké přechody přímo přes cyklostezku a sousední vodorovné značky na vozovce. Plochy klipuje na skutečné trojúhelníky herního podkladu; [doložení a trasa kontroly](../../Checks/Visuals/Breznicka.md).
- [roofs.py](roofs.py): pilové a sedlové světlíky, ventilátory a vzduchotechnika na deseti půdorysech. Nižší střechy Desáté a Domu kultury mají vybavení na hraně viditelné z ulice. Technika na vysokých budovách je pro nadhled, ze země ji většinou neuvidíš.

[preview.py](preview.py) vytváří sedm kontrolních záběrů a jeden detail v odstínech šedi (Cycles, 1440 × 832). Jsou to záběry **geometrie s pomocnými nečleněnými hmotami**, nikoli screenshoty hotové hry. Bez provozu, stromů, procedurálních detailů a shaderů Unity. Při porovnání v běžícím klientu nech kameru ustálit pěšky bez otáčení a pohybu. Výchozí rameno je 25,9 m, směr 13°, svislý zorný úhel 38°. Zohledněn je i režim plného zdvihu kvůli budově za postavou (03, 04); stromy mohou záběr ve hře ještě změnit.

| Záběr | Pozice postavy (Unity X, Z) | Co kontrolovat |
|---|---|---|
| 01, 06, 07 | (−98, 33), pro 07 (−98, 41) | Hloubka ostění, návaznost čtvrtého pole; 06 používá režim `-bench` |
| 02 | (−90.1, 16.7) | Malba končí u obruby, dlažba leží na chodníku |
| 03, 04 | (244, 71.9), (287, 125) | Střešní díly u spodního okraje obrazovky |
| 05 | (129, −12) | Obě poloviny přechodu respektují dělicí čáru |

Osmý záběr slouží ke kontrole celé sestavy Atlasu ze strany, nepoužívá herní kameru. [Kontrola ve hře](../../Checks/Visuals/Atlas.md).

## Přenos do Unity

[kit.py](kit.py) trianguluje výsledné meshe z Blenderu. Orientaci XYZ převádí na XZY, obrací pořadí vrcholů, sdílí shodné vrcholy včetně normál a materiálů. `CornerKit.bytes` nese Atlas a přilehlý přechod (5 301 trojúhelníků). `DistrictKit.bytes` nese zbytek (8 724). Pozice jsou již v metrech světa Unity, terén se na ně podruhé neaplikuje. Formát little-endian:

1. Čtyři ASCII bajty `ZCK1`, dva int32 (počet vrcholů, počet indexů).
2. Vrchol o 32 bajtech: šest float32 (pozice a normála), čtyři uint8 (R, G, B, kód materiálu Forms), float32 (svit).
3. Pole int32 indexů po trojicích.

[check.py](check.py) čte přímo exporty. Ověřuje meze, orientaci a plochu trojúhelníků, normály, použití vrcholů, vazbu na půdorysy střech, sklon povrchu i to, že pruhy nekončí v trávě. Neověřuje výkon, materiály a chování ve spuštěném klientu.

Půdorysy a reliéf vycházejí z [původního](../Survey/README.md) a [rozšířeného výřezu](../Survey/Prace.md). © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), [ODbL 1.0](https://opendatacommons.org/licenses/odbl/1-0/); © ČÚZK, Zeměměřický úřad, DMR 5G / DMP, [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Detaily fasád, přechodů a střech jsou výtvarný návrh, ne zaměření skutečného stavu.
