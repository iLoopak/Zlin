# Sportovní · slepá ulice nad I. segmentem

První ucelený díl severně od Slunečné uvnitř původního rámu atlasu:
**8 654,3 m²**, X = 646–707 / Z = 1090–1268 v místních metrech hry.
Překryv o 2 m na jižním okraji slouží poloměru postavy, nepřemalovává
původní dlažbu u I. segmentu. Nejde o otevření celého sportoviště.

- [Sportovní 112286291](https://www.openstreetmap.org/way/112286291)
  je slepá a bez vodorovných čar. Průběh z OSM je zachovaný; tři vrcholy oblouku jsou zaoblené s odchylkou pod 0,5 m. Navazuje na již
  hratelnou ulici na X = 646 u Z = 1112,64 a končí u skutečného
  parkoviště [767336396](https://www.openstreetmap.org/way/767336396).
  Za jižní hranou nového podkladu se šířka plynule mění z již
  vykreslených 5,2 m na mapovaných 4,2 m; před výjezdem do staré
  dlaždice je zase původní šířka. V okrajových šesti metrech se šířka
  nemění. Zpáteční okruh nevzniká. Odbočka
  [38749266](https://www.openstreetmap.org/way/38749266) je vidět,
  ale nezvětšuje volantem dostupnou plochu. Oba směry kontroly
  jsou samostatné rozjezdy, ne otočení při jedné jízdě.
- Na západ je průchozí trasa
  [286859733](https://www.openstreetmap.org/way/286859733) →
  [1543175590](https://www.openstreetmap.org/way/1543175590) →
  [449766977](https://www.openstreetmap.org/way/449766977) i zpět,
  přes společný uzel, bez domýšlené zebry.
  U obratu jsou skutečné
  [schody 66310912](https://www.openstreetmap.org/way/66310912).
  Mají devět stupňů a zábradlí podle atributů OSM. Konkrétní
  proporce, odstín a úprava hran jsou herní, ne zaměření detailu
  schodiště. Výška kroku vychází ze stejného profilu jako síť.
  Není otevřený celý severní chodník 66310954.
- Jeden rozdělený obytný plášť 55976047 se vykreslí jako jeden celek
  ze stejného půdorysu. Jeho původní kolizní obrysy zůstávají.
  Členění oken, oplechování a barva omítky jsou autorské, ne kopie
  cizí fotografie. Dlaždice přidává jeden malý objekt 630681253 a
  dvě orientační koruny z DMP, žádné nové značky nebo provoz.

## Původ dat

Výřez stažen 14. 12. 2026. © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright)
z [mapového API](https://api.openstreetmap.org/api/0.6/map?bbox=17.65969,49.23431,17.66170,49.23570).
Odvozená databáze v `sportovni-survey.json.gz`, `SportovniApron.bytes`,
`SportovniPlay.bytes` je pod [ODbL 1.0](https://opendatacommons.org/licenses/odbl/1-0/).
Jsou tu jen vybrané veřejné vlastnosti a tvary, nikoli uživatelské
údaje, adresní metadata, surové OSM XML nebo fotografie.
Starší část se opírá také o archivovaná data [Svahů](../Survey/Slope.md#původ-dat).

© ČÚZK [DMR 5G](https://ags.cuzk.gov.cz/arcgis2/rest/services/dmr5g/ImageServer) a
[DMP 1G](https://ags.cuzk.gov.cz/arcgis2/rest/services/dmp1g/ImageServer),
[CC BY 4.0](https://creativecommons.org/licenses/by/4.0/).
`exportImage`: `bbox=1965860,6314720,1966096,6314960`,
`bboxSR=imageSR=3857`, `size=236,240`, `format=tiff`, `pixelType=F32`,
`interpolation=RSP_BilinearInterpolation`. Zachována odvozená mřížka
po 4 m a orientační body korun, nikoli GeoTIFFy v klientu.
Originální otisky vstupů jsou v `sportovni-survey.json.gz`.
Čerstvé vzorky v obou stycích se po kvantování shodovaly se starými,
v souborech zůstávají přesně původní hodnoty (22 vzorků na západě +
16 na jihu včetně společného rohu). Původní dlaždice beze změny.

## Ověření a návrat

S Pythonem, Shapely 2.1, pyproj, NumPy a Pillow:

~~~sh
python3 Data/Adjacent/sportovni.py --verify
python3 Data/Adjacent/check-sportovni.py
python3 Data/Adjacent/check-slunecna.py
python3 Data/Adjacent/check-okruzni.py
~~~

Při obnově zdrojů: `sportovni.py --source DIR` se soubory
`upper.osm`, `upper-dmr5g.tif`, `upper-dmp.tif`. Pro běžný přepočet
bez sítě stačí `sportovni.py` bez parametrů. Průřezy asfaltu, dlažby
a parkování na X = 668 a Z = 1196 se liší nejvýše o 0,732 mm; porovnává
se průnik původních a nových uložených trojúhelníků s hranou, nikoli
jen předpokládaná šířka silnice. Dál po svahu směrem ke hřišti nejsou
plochy označené za připravené. Přístup aut je navázaný na asfalt
a skutečné parkoviště, ne na zelený blok atlasu.

Z kořene herního repozitáře na Macu:

~~~sh
./build.command
./check.command sportovni-pred 1440 833 -fast -sportovniProof -sportovniBase
./check.command sportovni 1440 833 -fast -sportovniProof
./check.command sportovni-s1 1440 833 -fast -slunecnaProof
./check.command sportovni-s2 1440 833 -fast -okruzniProof
~~~

Soukromá zkouška bez validních S1/S2 a obou malých balíčků ponechá
původní mapu. Příznak `-sportovniBase` se uplatní jen v režimu
`-streetTest` a ponechá původní zobrazení i hranici. Původní
testy, měření průchodů a zkouška obou automobilových směrů byly
spuštěny na C# herní simulaci se zástupnými Unity API.
Před zveřejněním porovnat tři shodné záběry z příkazů výše,
zejména světlo/shadery, reálné schody a pohyb postavy. Výkon
a skutečný obraz Unity z této offline kontroly nevyvozovat.
