# Zlín pod jednadvacítkou • podklady a odchylky

Stav projektu a přístup ke zdrojům 12. 12. 2026. [Porovnání včetně snímků z Unity](../../Checks/Survey/index.html) · [seznam bodů ve WGS84](anchors.csv) · [srovnání v jednom obrázku](../../Checks/Survey/comparison.png).

**Podle podkladů** jsou hlavní půdorysy, osy ulic a vjezdy, rozmístění řady stromů a terénní spád. **Odhad** zahrnuje hrany asfaltu, šířky cest, barevnost, členění pater, střešní techniku, polohy části dveří a dopravní vybavení. **Herní fikcí** je Ranní, její dveře, zařízení, postavy, volně průjezdná stání, dopravní režim a spoje. Nejde o navigaci ani o dokumentaci skutečné bezbariérovosti.

## Rozměry a registrace

- [Zdrojové OSM](../Zlin.osm.gz) má bbox západ, jih, východ, sever = 17.655, 49.221, 17.662, 49.225. Původní **hratelný** obdélník Unity X −124…114, Z −22…145 má 238 × 167 m. Jeho obal ve WGS84 je 17.6558012, 49.2218628, 17.6596886, 49.2240521.
- Po rozšíření k centru končí X na 200, ostatní tři hrany zůstaly. Plocha 324 × 167 m má obal 17.6558012, 49.2218628, 17.6607854, 49.2243393. Jednotlivé rohy jsou v CSV, obal je větší než pootočená hra. Severní hrana se neposunula. [Budova 23](https://zam.zlin.eu/objekt/48-budova-23) začíná podle OSM 55729299 až na Z 151,3, takže není ve scéně.
- Jeden metr na jednu jednotku. Původní lokální aproximace má E = (lon − 17.658) × 72800 a N = (lat − 49.223) × 111200. Úhel a = atan(0,4). X = 14 + E cos a + N sin a, Z = 59 − E sin a + N cos a. Zeměpisný sever míří 21,801° doprava od +Z. Unity (0,0) leží na 17.6581224 E, 49.2224606 N. Svislá nula odpovídá 227 m v použitém výškopisu. Jde o místní aproximaci, bez individuální změny měřítka bloků.
- Před úpravou geometrie vznikl [původní kolmý snímek](../../Checks/survey-before/plan.png). Oba snímky mají střed (−5, 61,5), 952 × 668 px, 4 px/m. Překryvy jsou přepočteny na 6 px/m. Kotvy A a B leží v napojení obou vjezdů u Atlasu a pod 21, C je ústí Dvacáté do J. A. Bati. Kontrola D je jižní vstup 21. Stejná transformace platí pro OSM i ortofoto, bez ručního natahování. Porovnávají se paty budov. Na leteckém snímku je patrný perspektivní posun střech hlavně u věže.
- V CSV jsou původní smyšlená místa označena old. Ve staré hře byly doplněny průjezdy k třídě v X −116, 0 a 105,6, silnice napříč severozápadním blokem a dva pavilony u třídy. Kraj domu 227337152 byl odsunut o cca 3,3 m. Tyto zásahy jsou odstraněné. Původní zákres viz [archivní tabulka](../README.md).

## Co se promítlo do geometrie

[Zlínský architektonický manuál](https://zam.zlin.eu/objekt/43-budova-21) a [popis města](https://www.zlin.eu/spravni-budova-firmy-baa-c-21-1937-38-0) uvádějí konstrukční modul 6,15 × 6,15 m a přibližně 80 × 20 m pro třítrakt. Na délku vychází 13 polí, 79,95 m. Mezi pilíři jsou v modelu tři okenní díly podle [čelní fotografie 395](https://zam.zlin.eu/data/photo/thumb/395_17cd43e00b.jpg). Uprostřed je předsazená stříška, v předprostoru číslo, pásy dlažby a záhony. [Severovýchodní pohled 392](https://zam.zlin.eu/data/photo/thumb/392_17cd43e00b.jpg) pomohl rozlišit předsazené jádro a prosklenou šachtu. [Pohled 394](https://zam.zlin.eu/data/photo/thumb/394_17cd43e00b.jpg) je kontrola koncových polí. Fotografie ZAM sloužily k vizuálnímu srovnání. Datum pořízení jsem neověřil.

Záměr z roku 1936 uváděl 77,5 m. OSM udává 76 m, část 1329034960 má 78 m. Pro hmotu jsem dal přednost vzorkům povrchu ČÚZK. Nad terénem u zadní strany cca 227 m vychází terasa cca 291 m, ustoupená část kolem 295 m a strojovny kolem 299 m. Špička modelu na 77,5 m od lokální nuly je odhad. Výška okenních pásů, neviditelné části střech a počet ventilátorů jsou interpretace. U 22 je samostatný jižní přístavek 741216199, u Atlasu členitý sever a strojovny. Pro 32 používám vyšší hmotu cca 39–40 m nad okolím. Výšky ostatních objektů jsou zaokrouhlené podle povrchu a počtu pater, fasády vedlejších budov jsou typové. U garáží 37977005 leží jižní část půdorysu pod zelení. Nadzemní objem zkracuji u Z 50 podle ortofota a skoku ve výškách povrchu.

Třída má podle úseku OSM 4, 5 a 6 pruhů. Hrany byly odečteny z ortofota vůči osám, u Atlasu cca 13,5 m, u druhého vjezdu cca 17 m, dál východně kolem 20 až 25 m včetně rozšíření. Šrafovaný klín přechází do ostrůvku. J. A. Bati je široká asi 7 m, chodníky typicky 2,7 m. Na přechodech u Atlasu a Dvacáté je obruba přerušená. Přesné výšky nájezdů ani rozlišení všech vodorovných značek nelze z podkladu potvrdit. Pruhy a ostrůvky u Březnické jsou zjednodušené, světla používají herní cyklus. [Západní a východní přechod přes dělenou cyklostezku](../../Checks/Visuals/Breznicka.md) je odlišený od velké zebry přes silnici. Vedení kopíruje průběh herního pruhu trolejbusu. Čtyři body stožárů, vybrané lampy, lavičky a stromy jsou z OSM, další závěsy, světla a koruny odhaduji. Ve hře se nedodržuje skutečný jízdní řád ani omezení vjezdů.

Na třídě je terén u X −95 přibližně 227,6 m, u X 0 přibližně 230,7 m a u X 100 přibližně 231,5 m. Používám triangulovanou síť po 4 m. Před vstupem 21 a v okolí kavárny je ručně vyrovnaná, nástupní plochy jsou plynulé. Chybí přesné schody, opěrné zdi a podzemní komunikace. Kavárna zabírá část reálného půdorysu 227337152. Poloha dveří v X −7,7 a Z 39,85 je navržená pro hru. Ostatní budovy mají uzavřený plášť.

## Zdroje, práva a opakování

- © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), [ODbL 1.0](https://opendatacommons.org/licenses/odbl/1-0/). [Výřez API](https://api.openstreetmap.org/api/0.6/map?bbox=17.655,49.221,17.662,49.225) z 12. 12. 2026. Odvozená databáze včetně Site.bytes a souřadnic je poskytována pod ODbL 1.0.
- © ČÚZK, Zeměměřický úřad, [Ortofoto ČR](https://geoportal.cuzk.gov.cz/Default.aspx?metadataID=CZ-CUZK-ORTOFOTO-R&mode=TextMeta&side=ortofoto), [DMR 5G](https://geoportal.cuzk.gov.cz/Default.aspx?metadataID=CZ-CUZK-DMR5G-ETRS89-V&mode=TextMeta&side=vyskopis) a modely povrchu [DMP](https://ags.cuzk.gov.cz/arcgis2/rest/services/dmp/ImageServer) a [DMP 1G](https://ags.cuzk.gov.cz/arcgis2/rest/services/dmp1g/ImageServer). [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Použil jsem výřez, převzorkování, místní projekci a projekční překryv. Přesný den snímkování této dlaždice není ověřen. Porovnání je k dostupným datům, bez místního měření.
- [WMS GetMap](https://ags.cuzk.gov.cz/arcgis1/services/ORTOFOTO/MapServer/WMSServer?SERVICE=WMS&VERSION=1.1.1&REQUEST=GetMap&LAYERS=0&STYLES=&SRS=EPSG:3857&BBOX=1965350,6312455,1966010,6313115&WIDTH=3300&HEIGHT=3300&FORMAT=image/jpeg). Pro výšky použita [služba DMR](https://ags.cuzk.gov.cz/arcgis2/rest/services/dmr5g/ImageServer/exportImage?bbox=1965350,6312455,1966010,6313115&bboxSR=3857&imageSR=3857&size=660,660&format=tiff&pixelType=F32&interpolation=RSP_BilinearInterpolation&f=image). Pro obě DMP stejný dotaz se změnou jména služby. Rastrové snímky nejsou herní textury. Vizuální reference nejsou přebalené do aplikace.
- V [městských datech](https://zlin.eu/otevrena-data) jsem otevřel [archiv](https://zlin.eu/file/62873e4c04da6c3b717842c1) se staršími cenovými mapami. Pro ulice jsem ho nepoužil. [Historický plán](https://www.zlin.eu/file/6265fc250b4f0000b300c015#page=4) ani [městský 3D prohlížeč](https://www.zlin.eu/3d) nejsou zdrojem geometrií nebo textur.
- Ze složky projektu spustit `python3 Data/Survey/bake.py` s Pythonem 3, Shapely 2.2, pyproj a Pillow. Vstupy jsou OSM a uložený vzorek relief.json s počátkem (−144, −40) po 4 m, řádky od jihu. Mimo herní hranici jsou poslední vzorky na jihovýchodě omezeny dosahem rastru. Pro běh hry není Python třeba. Pro nové stažení referencí očekává align.py soubory /tmp/zlinortho.jpg a /tmp/zlin{dmr5g,dmp,dmp1g}.tif. Po buildu spustit `./check.command survey-after 952 668 -site` a `python3 Data/Survey/compare.py`. Původní plán zůstává archivovaný.

### Předěly mapy a most

Po změně společných profilů v `joins.py` se z kořene repozitáře spouštějí `python3 Data/Survey/bake.py`, `north.py`, `centre.py` a `slope.py` (poslední tři také v `Data/Survey`). Vstupy jsou v repozitáři, bez přístupu k síti. Kontrola se stejnými závislostmi včetně NumPy:

```sh
python3 Data/Survey/check-joins.py
# porovnání s předchozími zdrojovými daty přehrávače
python3 Data/Survey/check-joins.py --resources /cesta/k/predchozimu/District/Assets/Resources
```

Test čte **zapečené trojúhelníky**, ne zdrojové osy ulic. Porovná pořadí a okraje jednotlivých materiálů v řezech 5 mm na každou stranu od X=336 a Z=148 a od okraje kulisy Slunečné (X=668), toleruje rozdíl 5 cm. Zvlášť ověří průběžnou šířku několika průjezdů, výškové vzorky na hranicích, napojení obou čel mostu a čtyři pěší přístupy v podkladu i na mapce. Na Z=348 **pod** mostem ověřuje výšky, nikoli spojitou vozovku přes kolejiště. Šířky a plynulá napojení nájezdů jsou herní aproximace. Trasy provozu a výškopis zůstávají ze stávajících podkladů.

Nativní kontrola po buildu na Macu (mimo hlavní okno, s grafikou Metal):
```sh
for oblast in centre north svahy; do
    out="$PWD/Checks/joins-$oblast"
    mkdir -p "$out"
    ./Build/Zlin-Rain.app/Contents/MacOS/Zlin -batchmode -muteaudio -streetTest "$out" \
      -screen-fullscreen 0 -screen-width 1440 -screen-height 832 "-$oblast" -joinFrames -logFile "$out/player.log" || exit 1
    grep ' PASS' "$out/player.log" || exit 1
done
```

`-centre -joinFrames` pořídí před obvyklou jízdou 11 pohledů z běžné kamery (obě krajnice, parkoviště, Svit a most). `-svahy` kromě jízdy a chůze kontroluje statické kolize po 25 cm včetně západního oblouku a odbočky na východ. Průchod testem sám nepotvrzuje vzhled všech ulic, záběry je třeba porovnat.

`-centre -joinPlay` pořídí jen tři reprodukční záběry z běžné kamery (Štefánikova, příjezd k parkovišti a Zarámí), bez HUD a bez standardního průjezdu. Test `check-joins.py` hlídá kromě rozhraní dlaždic i obě větve rozjezdu Štefánikovy po 25 cm, dlažbu vjezdů se společným uzlem chodníku a obslužné komunikace v Centru a na Svazích a průběžnost parkovacího pásu na Zarámí. Zakončení k uličce pro pěší a příjezd ke stáním jsou interpretací pro hru, nikoli novým zaměřením nebo pokynem pro skutečný provoz.
