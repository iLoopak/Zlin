# Dotažení pohledu z budovy 21

Původní terasa měla nad severním okrajem střechy jednolitý šedý pás. Šikmý horní paprsek běžné kamery je vysoko: terén pod ním leží dál než původní 170metrová ořezávací vzdálenost. Nová mez 440 m platí **pouze na otevřené terase**; v kabině, v archivu i venku ulicemi se používá původní hodnota kamery. Výška kamery, poloha terasy, kolize a mlha na ulici se nemění.

Na severu a východě se dál od terasy zobrazí už existující model. Západní a jižní okraj je doplněn lehkým osmimetrovým výškopisem. První nativní porovnání (12d9cee) potvrdilo sever, ale při pohledu na jih zůstala vpravo velká šedá plocha. Příčina: v původním výřezu v obdélníku **X −144…60 / Z −176…−40** existovaly hodnoty výšky, nikoli trojúhelníky povrchu. Delší dosah sám o sobě tento výřez nemohl vyplnit. Třetí pohledová dlaždice doplňuje jen chybějících **27 744 m²**, ze stejného výřezu ČÚZK, s přesnou 4 m hranou. Všechny původní vrcholy na rozhraní se zachovají, žádné původní trojúhelníky se nepřekrývají. Přechod barev má lokální tón stávající trávy a atmosférické zabarvení odpovídající počasí, bez další mlhy na stávajících ulicích.

Celá pohledová data mají 43 281 bajtů před rozbalením do meshe a 158 nízkodetailních obrysů domů. Modul rozděluje dlaždice na 96metrové skupiny. Obrysy jsou odvozené od OSM, výšky jsou vizuální odhad z počtu pater, ne geodeticky přesné. Nejde o nový herní prostor: žádné kolize, chodníky, provoz, mapa, nápovědy, záznamy, stěhování kamery nebo nový způsob opuštění terasy. Na ulici se kulisa nevykresluje.

## Zdroje

- [Územní plán města](https://www.zlin.eu/file/6265fa580b4f0000b300ad81#page=20) popisuje terasu 21 jako místo panoramatických průhledů i terén údolí Dřevnice.
- © ČÚZK, [DMR 5G](https://ags.cuzk.gov.cz/arcgis2/rest/services/dmr5g/ImageServer), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). [Výřez 1 116 × 1 125, TIFF F32, EPSG:3857](https://ags.cuzk.gov.cz/arcgis2/rest/services/dmr5g/ImageServer/exportImage?bbox=1964600,6311638,1966832,6313888&bboxSR=3857&imageSR=3857&size=1116,1125&format=tiff&pixelType=F32&interpolation=RSP_BilinearInterpolation&f=image). Hodnoty se převzorkují v místní projekci a ukládají v centimetrech nad společnou nulou 227 m Bpv.
- © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), [výřez OSM](https://api.openstreetmap.org/api/0.6/map?bbox=17.6482,49.2161,17.6684,49.2296). Odvozená databáze `tower-vista.json.gz` / `TowerVista.bytes` je dostupná pod [ODbL 1.0](https://opendatacommons.org/licenses/odbl/1-0/). Původní soubory se neukládají do hry; načteno 12. 12. 2026.

## Kontrola

```sh
python3 Data/Survey/tower-vista.py
python3 Data/Survey/check-tower-vista.py
./build.command
./check.command 21-south-join 1440 900 -towerCheck -atmoTime 20:05 -atmoWeather rain -atmoWet 1 -batchmode
```

Zdrojová obnova je volitelně `tower-vista.py --source DIR`, kde je TIFF jako `terasa-dmr5g.tif` a OSM XML jako `terasa.osm`. Přesný styk rozbalených hran ověřen z 226 vzorků. Ověření testuje **trojúhelníkový povrch**, nikoli průsečík s pomyslnou úplnou výškovou mapou. Pro bod obrazu `(0.59, 0.85)` na jižním záběru dříve nebyl průsečík, nyní existuje v souřadnicích **X 18,58 / Y 10,60 / Z −100,72** (183,2 m hloubky) v jednom z nových 3 468 trojúhelníků. Severní paprsek trefuje stejný stávající terén jako před opravou. Nativní zkouška požaduje průsečík reálného `Camera.ViewportPointToRay` se skutečně zapsaným trojúhelníkem.

Nativní porovnání se stejnou kamerou a počasím: `05-terasa` a `05b-terasa-jih` proti snímkům z 12d9cee (už delší dosah, ještě bez jižního obdélníku). Příznak `-vistaBaseline` slouží jinému účelu, porovnává proti původnímu 170m dosahu. `06-zpet-na-ulici` dokládá jeho obnovení po sjezdu.
