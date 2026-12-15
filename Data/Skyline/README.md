# Jižní Svahy: město za hranou hratelného výřezu

**Soukromý opt-in pilot; nativní ověření čeká.** Pro pěší výhled na jih až jihozápad mezi Slunečnou a Okružní v široké kameře. Nevznikla nová hratelná oblast a nic se nezapíná bez `-skyline`.

## Co dělalo prázdný pás

Pouliční kamera má 170m vzdálenou rovinu, a to i nová vysoká 3/4 kamera (`District.Start`, `ThirdPerson.FollowShoulder`). `Dusk.shader` kolem 104 m pouze dokončuje náběh zabarvení do mlhy; není to neprůhledné oříznutí. Navíc za hranami dílčích městských výřezů už nejsou trojúhelníky. Proto by přidání vzdálenosti hlavní kameře buď nepomohlo, nebo jen přitížilo scéně. Východní `Slunecna` je malý pohledový výběžek, nikoli výhled do údolí. Samostatnou terasu 21 s dosavadními 440 m nechává pilot beze změny.

## Technika a rozpočet

- Požádá-li o to příznak, zvláštní optická vrstva `SkylineContext` zachytí nízký terén a hrubé hmoty střech z **téže polohy, směru, FOV a poměru stran** jako původní kamera. Žádné malované pozadí na nekonečnu: údolí i vrstvené svahy mají skutečnou paralaxu. Její jediný RenderTexture má nejvýš 640 × 360 px, bez MSAA, postprocessingu a stínů. Do podporovaného URP pořadí jde před hlavní kamerou ([Unity](https://docs.unity3d.com/6000.0/Documentation/Manual/urp/rendering-to-a-render-texture.html)); skládá se pouze jako její lokální obloha, po vykreslení neprůhledných blízkých objektů.
- Hlavní near/far a vlastní viditelnost světa zůstávají nedotčeny. Terén kulisy může vyplnit mezery od hloubky 96 m, **nikdy nepřekryje namalované popředí**. Hrubé budovy zaostávají za hranicí **170,01 m hloubky** přímo v shaderu, takže je nelze současně vidět jako kopii téhož blízkého domu. Bez kolizí, provozu, navigace, mapy, okluzních překážek a změn uložení.
- Plocha X −1120…1568/Z −1248…1184, krok 32 m; 36 prostorových skupin pro culling. **16 076 trojúhelníků celkem**, z toho 12 768 terénu, 3 308 z 280 hrubých střech různých orientací. Vrcholy sousedních skupin používají stejné vzorky výšky i normál, žádné svislé pláty na krajích. Objem binárních dat **36 941 B**, horní limit celého offscreen bufferu barvy a typického depth bufferu dohromady ~1,8 MiB před režiemi Unity. Není to změřené FPS; počet skutečně viditelných skupin zapisuje `-skylineCheck`.
- Mlha vlastní vzdálenosti přejímá živou barvu a množství ze scény. Na okraji terénu i před 2,44km mezí druhé kamery konstrukce přechází do dosavadní oblohy. Směr pohledu i okraj zóny mají plynulý přechod. Mimo zónu, za volantem, v interiéru, v menu, na terase a u alternativních kamer se druhé vykreslení neprovádí. Nic nemění barvy, stíny ani počasí samotného světa.

## Původ dat

- © **ČÚZK, Digitální model reliéfu ČR 5. generace**, [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). [Oficiální datový produkt](https://geoportal.cuzk.gov.cz/Default.aspx?lng=CZ&mapid=8&menu=302&metadataID=CZ-CUZK-DMR5G-V&mode=TextMeta&side=vyskopis) a [použitý export TIFF F32, EPSG:3857](https://ags.cuzk.gov.cz/arcgis2/rest/services/dmr5g/ImageServer/exportImage?bbox=1963276%2C6310156%2C1968724%2C6315344&bboxSR=3857&imageSR=3857&size=454%2C432&format=tiff&pixelType=F32&interpolation=RSP_BilinearInterpolation&f=image). Staženo 14. 12. 2026. SHA-256 zdrojového TIFF: `cda8128c7243ea5222363e39a428cc51726785a60b07870d9cdd08bf900e3737`. Pouze převzorkované a zaokrouhlené **hodnoty výšky**, s přechodem na existující herní dlaždice. Nula hry je 227 m Bpv.
- © **[OpenStreetMap contributors](https://www.openstreetmap.org/copyright)**, [ODbL 1.0](https://opendatacommons.org/licenses/odbl/1-0/). Z původních zdrojů repozitáře v `Data/Survey` a `Data/{Zlin,Prace}.osm.gz` pochází tvar shluků zástavby a částečně i kryt. Výstup `SlunecnaSkyline.bytes` je odvozená databáze pod ODbL 1.0; přiložený bake a připnuté zdroje umožňují vlastní vytvoření. Vzdálené obdélníkové objemy záměrně nerozlišují fasády, provozy, adresy ani značky. Žádná fotografie, Mapy, ortofoto ani texturové pixely.

## Ověření

```sh
# Standardní závislosti stávajících Data/Survey: numpy, Pillow, Shapely 2.1, pyproj.
python3 Data/Skyline/bake.py /cesta/skyline-dmr5g.tif
python3 Data/Skyline/preview.py --out /tmp/skyline-ab
python3 Data/Survey/check-slope.py
python3 Data/Survey/check-horizon.py
# Až v prostředí s nativním Unity 6000.3.29f1:
./build.command
./check.command skyline 1440 810 -skylineCheck -batchmode -atmoWeather dry -atmoWet 0 -atmoPause
open -n Build/Zlin-Rain.app --args -skyline -atmoTime 14:30 -atmoWeather dry
```

Porovnání bylo **offline z binárních dat hry, se zjednodušeným materiálem a popředím**, ne screenshot Unity. Úhly v herních souřadnicích: **Slunečná (641,40; 987,10)**, yaw 193°, sklon 30° jako výchozí vysoká kamera; **Okružní (788,50; 982,29)**, yaw 202°, sklon 16°, den a soumrak se stejnou kamerou. Nad terénem vepředu přibylo 6 560 / 38 957 / 38 339 px; 511 840 / 388 667 / 388 667 pixelů popředí zůstalo shodných. Negativní kontrola Březnická (111,60; 19,50) se nezměnila v jediném pixelu. Offline se hloubkově neobjevila žádná kulisová střecha před 170,01 m. Existing `check-slope.py` a `check-horizon.py` prošly bez úprav; dlaždice, stoupání, trasy i východní podklad zůstaly přesně stejné.

Před zapnutím ve výchozí větvi: potvrdit nativní kompilaci obou shaderů, že RT není přetočený na Metal/Windows, že nedochází ke svítící hraně mezi kulisou a okrajem mapy za deště, a porovnat frame timing na skutečném stroji. `-skylineCheck` má čtyři dvojice pořízené přímo z herní 3/4 kamery, kontroluje stejnou projekci, souběžný paprsek obou kamer, původní 170m mez, stav herních seznamů a nezměněný průchod. Nic se nerozšiřuje do dalších oblastí, dokud tento checkpoint neprojde.
