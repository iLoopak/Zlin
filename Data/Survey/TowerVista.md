# Dotažení pohledu z budovy 21

Původní terasa měla nad severním okrajem střechy jednolitý šedý pás. Šikmý horní paprsek běžné kamery je vysoko: terén pod ním leží dál než původní 170metrová ořezávací vzdálenost. Nová mez 440 m platí **pouze na otevřené terase**; v kabině, v archivu i venku ulicemi se používá původní hodnota kamery. Výška kamery, poloha terasy, kolize a mlha na ulici se nemění.

Na severu a východě se dál od terasy zobrazí už existující model. Západní a jižní okraj je doplněn lehkým osmimetrovým výškopisem. Všechny staré vrcholy na rozhraní se zachovají, žádné původní trojúhelníky se nepřekrývají. Přidává jednoduchou kresbu povrchů a 156 nízkodetailních obrysů domů; modul v klientu váží 37 824 bajtů před rozbalením do meshe a rozděluje dlaždice na 96metrové skupiny. Obrysy jsou odvozené od OSM, výšky jsou vizuální odhad z počtu pater, ne geodeticky přesné. Nejde o nový herní prostor: žádné kolize, chodníky, provoz, mapa, nápovědy, záznamy, stěhování kamery nebo nový způsob opuštění terasy. Na ulici se kulisa nevykresluje.

## Zdroje

- [Územní plán města](https://www.zlin.eu/file/6265fa580b4f0000b300ad81#page=20) popisuje terasu 21 jako místo panoramatických průhledů i terén údolí Dřevnice.
- © ČÚZK, [DMR 5G](https://ags.cuzk.gov.cz/arcgis2/rest/services/dmr5g/ImageServer), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). [Výřez 1 116 × 1 125, TIFF F32, EPSG:3857](https://ags.cuzk.gov.cz/arcgis2/rest/services/dmr5g/ImageServer/exportImage?bbox=1964600,6311638,1966832,6313888&bboxSR=3857&imageSR=3857&size=1116,1125&format=tiff&pixelType=F32&interpolation=RSP_BilinearInterpolation&f=image). Hodnoty se převzorkují v místní projekci a ukládají v centimetrech nad společnou nulou 227 m Bpv.
- © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), [výřez OSM](https://api.openstreetmap.org/api/0.6/map?bbox=17.6482,49.2161,17.6684,49.2296). Odvozená databáze `tower-vista.json.gz` / `TowerVista.bytes` je dostupná pod [ODbL 1.0](https://opendatacommons.org/licenses/odbl/1-0/). Původní soubory se neukládají do hry; načteno 12. 12. 2026.

## Kontrola

```sh
python3 Data/Survey/tower-vista.py
python3 Data/Survey/check-tower-vista.py
./build.command
./check.command 21-vista-old 1440 900 -towerCheck -vistaBaseline
./check.command 21-vista-new 1440 900 -towerCheck
```

Zdrojová obnova je volitelně `tower-vista.py --source DIR`, kde je TIFF jako `terasa-dmr5g.tif` a OSM XML jako `terasa.osm`. Přesný styk rozbalených hran ověřen z 182 vzorků. Modelový horní paprsek z terasy se střetne s terénem po 325/278/263/308 m pro čtyři směry (S/V/J/Z), všechny mimo starý limit 170 m. V .NET 8 bez grafiky ověřeno použití skutečných dat, vytvoření 100 meshových skupin, přepnutí 170 → 440 → 170 a otevření po návratu bez nadbytečné duplikace. Nativní zkouška zachytí tentýž záběr `05-terasa`, jižní pohled ze stejného místa `05b-terasa-jih` a návrat na ulici; kontrola materiálu a nákladů na snímek čeká na Unity.
