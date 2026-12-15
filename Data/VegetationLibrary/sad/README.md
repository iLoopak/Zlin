# Sad Svobody · zkušební osazení vegetačního katalogu

Tři stávající kmeny na okraji trávníku u cesty před zámkem. Je to první
malý záběr z již hotové části parku, nikoli nová výsadba, rozšíření
hratelné mapy ani inventář skutečných druhů před zámkem. Výchozí hra se
nemění. Režim `-sadCatalog` nahradí jejich původní koule korunami téže
katalogové lípy a dvěma řídkými kapsami podrostu.

## Co už v projektu je

- **10** zdrojových exportů v `../exports`, každý blízko + střed: lípa
  `alejova-lipa`, dub `parkovy-dub`, bříza `krajova-briza`; `volny-ker`,
  `kvetouci-ker`, `nizka-obruba`; `kratky-trs`, `kulaty-podrost`,
  `lesni-kaprad`; jediná rozšiřující patka `dub-koreny` k dubu.
- **Vršava F1** 111734652 už montuje dvě katalogová místa. Bříza
  (2165,678 / 1542,131), vedle ní dva kapraďové trsy a oblý podrost;
  dub (2158,428 / 1497,506), jeho kořenový díl, jeden kapraďový trs a
  dva oblé podrosty. Jednotky jsou místní metry X/Z. Druhy a přesné
  polohy: [plán Vršavy](../woodland/plan.json). Vršava se touto změnou
  neupravuje.
- **Park Komenského** má jiný ZG01 archiv a 54 obsazených kmenů.
  **Starší studie Sad Svobody** má devět kmenů v ZK01 (dva LOD clustery)
  za samostatným `-castleTreeStudy`. Pokud jsou oba přepínače zadány
  současně, starší studie má přednost. Koruny nikdy neběží ve dvojici
  na jednom kmeni. U chybějících dat zůstává řádný výchozí režim.

## Co se osadilo

| Existující X/Z | Profil lípy | Výška včetně koruny | Šířka × hloubka s rezervou větrování | Nízký profil od hrany dlažby |
| --- | --- | ---: | ---: | ---: |
| 499 / 173 | Vyšší, jemně do strany, výše rozložené větve | 10,52 m | 6,13 × 6,17 m | 3,65 m |
| 510 / 184 | Nižší, silnější pata, zvednutá boční vidlice a mezera v koruně | 8,50 m | 6,03 × 5,64 m | 2,76 m |
| 518 / 189 | Střední, protisměrný kmen a rozeklané horní patro | 9,52 m | 6,37 × 6,59 m | 3,41 m |

Mění se skutečný průběh kmene, tloušťka paty a větví, nasazení
kosterních větví i otvory v koruně, nejen otočení. Původní profil
lípy se nepřepisuje. Stabilní seed je funkcí přesného X/Z starého
bodu a seedu katalogového druhu. Pro oba LODy je stejný. Západní
kapsa má oblý podrost a jeden trs, severovýchodní u nízké lípy
má nízký lem, oblý podrost a jeden trs. Třetí lípa zůstává v trávě.
Pět položených spodních modelů je převzato přímo ze stávajícího
katalogu, maximální výška 58 cm, minimální odstup 2,72 m před
dlažbou. Dolní okraj živé koruny alespoň 3,17 m ve všech úrovních.
Měřeno z výsledné kvantované geometrie, s 18 cm vodorovnou rezervou.

Tříbodový pilot nemění dlažbu, terén, návaznost 65,71 m stávající
cesty, průchod, žádný collider ani stávající pořadí registrace
a náhodných volání. Pozice v `plan.json` jsou z `Centre.bytes`
(ZL01), nikoli z fotografie. ČÚZK DMR 5G a geometrie OSM už
převzaté projektem, podklady viz [References](../../../References.md).
Orientační lokalita [Sad Svobody v ZAM](https://zam.zlin.eu/objekt/364-sad-svobody).
Kůra i vykrojené listy sdílejí existující importy z Vršavy přes
`ParkCanopy`, se stejnou .42 alpha-cutout a větrováním.
[Zdroj a CC0 licence atlasu](../README.md#geometrie-materiál-a-původ).
Žádné nové fotografie, textury ani externí modely.

## Rozpočet a ověření

- `SadCatalog.bytes` (248 227 B) obsahuje jen 3 celé lokální skupiny
  s 2 úrovněmi: 11 201 / 4 577 trojúhelníků dohromady. Žádné nové
  textury. Jeden sdílený materiál, až 3 současné mesh renderery
  (jeden na skupinu a render pass; stín a hloubka jsou samostatné
  passy). Pro vzdálenost se používá vlastní velikost skupiny a
  39 % výšky obrazu; prostřední úroveň zůstává do běžného cullingu.
  Není to FPS benchmark.
- `place.py` potřebuje Pillow, shapely a pyproj kvůli importům
  stávajících maker. Ověří přesný hash Centre i zdrojových exportů,
  dosavadní povrchy a 355 vzorků cesty, obálky
  kmenů/listů/podrostu vůči trávě, dlažbě, parcelám a existujícím
  objektům, degenerace kvantovaných ploch i kapacitu LOD.
- ZSC1 je stálý gzip: header, 32 B SHA256 Centre, čítač 3,
  pak záznamy lokální (X, Z, nezměněný grade) a dvě úrovně na bod.
  Payload používá přesný parser `ReadFloraMesh` z Vršavy.
  Před vytvořením rendererů se ověří každý záznam. Neplatný/stará
  data se nepoužijí a přežije původní vegetace.
- .NET 8 + omezená náhrada Unity API: prošel skutečný loader,
  elementární export a registrační smyčka Centre v sedmi režimech:
  A, B, priorita staršího režimu, chybějící archiv, rozbitý gzip,
  jiná mapa, změněný grade v místě kořene. Všechny režimy zachovaly
  334 záznamů kmenů, bloků a kontaktů a 48 642 instrumentovaných
  náhodných volání. Počet volání je z testovací RNG, ne z měření
  Unity. Blender srovnává skutečné meshe a shodnou polohu kamery,
  s neutrálním okolím a jiným světlem než hra. To není engine capture.
- Mac/Unity, výkon shaderu, živý střih LOD, vítr a stíny ve hře
  čekají na nativní kontrolu. Přepínač pro srovnání v běžném buildu
  je záměrný, nepřidávat do menu hráče.

```sh
python3 Data/VegetationLibrary/sad/place.py --out /tmp/zlin-sad-catalog.bytes
cmp /tmp/zlin-sad-catalog.bytes District/Assets/Resources/SadCatalog.bytes
./build.command
./check.command sad-katalog-a 1440 833 -parkProof -castleTreeProof -sadCatalogProof -atmoTime 12:45 -atmoPause -atmoWeather dry -atmoWet 0 -batchmode
./check.command sad-katalog-b 1440 833 -parkProof -castleTreeProof -sadCatalogProof -sadCatalog -atmoTime 12:45 -atmoPause -atmoWeather dry -atmoWet 0 -batchmode
./check.command sad-katalog-mid 1440 833 -parkProof -castleTreeProof -sadCatalogProof -sadCatalog -sadCatalogForceMid -atmoTime 12:45 -atmoPause -atmoWeather dry -atmoWet 0 -batchmode
open -n "$PWD/Build/Zlin-Rain.app" --args -sadCatalog
```
