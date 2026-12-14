# Od jednadvacítky k náměstí Práce

Podklady a testy z 12. 12. 2026. [Srovnání v jednom obrázku](../../Checks/Extension/comparison.jpg) · [Záznam ze hry](../../Checks/Extension/crossing.mp4) · [Podklady původní čtvrti](README.md)

## Hranice

Zůstává stejná scéna, původní počátek a přepočet v [osm.py](osm.py). Nula XZ je 17.6581224° E, 49.2224606° N. WGS84 (17.658, 49.223) leží na (14, 59). +Y je nahoru od referenční výšky 227 m. Sever je 21,801° vpravo od +Z. Jednotka je jeden metr. Výřez je pootočený podle továrny, zeměpisný obal tedy obsahuje i nehratelné části.

| Oblast | X v metrech | Z v metrech |
|---|---:|---:|
| Původní scéna | −124 až 200 | −22 až 145 |
| Prodloužení na východ | 200 až 334 | −22 až 145 |
| Jižní část náměstí | 86 až 334 | −150 až −22 |

Obal WGS84 má západ 17.6558012, jih 49.2214954, východ 17.6631474 a sever 49.2247868. Vnější plocha výřezu vzrostla z 54 108 na 108 230 m² včetně budov. U starých hranic nejsou přechody mezi scénami. Nový okraj vyznačuje okrová linka na minimapě a vzdálenost v metrech v HUD.

## Tři navazující části

1. **Desátá a J. A. Bati.** Nová severní fronta s Domem kultury (OSM 71289004) a odbočením k Trávníku. Na Desáté se ulice dělí na jednosměrná ramena. Umístění stromů vychází také z bodů OSM. Poloha vstupní stříšky a nápisu je odhad. [Pohled přes křižovatku](../../Checks/Extension/culture.png)
2. **Budova 1 a předprostor zastávek.** Přibylo východní křídlo 67145110 a průchozí otvor podle 58761619 v západní části 55729297. Na trolejbusové ose pokračuje proud na západ po třídě Tomáše Bati. Auta jedou opačným směrem na Štefánikovu. Dvojice vodičů odpovídají trasám s údajem trolley_wire, včetně odbočení na Březnickou. Vstupy do podchodu odpovídají 33903931 a 256226938. Při chůzi dole se nad postavou odkryje pruh stropu. Horní vozovka zůstává průjezdná. [Řez podchodem](../../Checks/Extension/underpass.png)
3. **Tržnice a Obchodní dům.** Pěší plocha z polygonu 770690917, přilehlá ulice náměstí Práce a obslužné komunikace. Půdorysy 33903934 a 33903936 mají vlastní natočení. Bílá fasáda obchodního domu, dva vysoké prosklené pásy dole, zúžení oken ve vyšších patrech a nápis na atice vycházejí z [popisu rekonstrukce vlastníka](https://www.obchodnidumzlin.cz/zrekonstruovany-obchodni-dum-je-stavbou-roku-zlinskeho-kraje-2018/) a [fotografie obnovené fasády](https://www.turistika.cz/mista/zlin-nova-podoba-obchodniho-domu/detail). Fotografie sloužily pouze pro porovnání. [Záběr z Unity](../../Checks/Extension/store.png)

## Herní průjezd pod náměstím a průchod pod budovou 1

Jde o dvě místa. Severní ústí podchodu je v předpolí náměstí; průchod pod spojkou budovy 1 je samostatná pěší trasa mezi předprostory závodu. Průchod pod budovou dostal souvislou dlažbu v otvoru pod stávajícím nosníkem přesně v poloze pěší cesty OSM 58761619. Nosník, ostění a kolize budovy se nehýbaly. Minimapě odpovídá materiál uvnitř otvoru.

Podchod drží původní ústí podle OSM 33903931 a 256226938. Ve hře jde prostředkem projet civilním autem v obou směrech. K tomu je **jen ve hře** dolní pruh prodloužený o 14 m na jih, aby nenahradil dvě boční pěší schodiště nehratelnou čtyřmetrovou hranou. Stupně a původní pěší nástupy zůstávají průchozí. Členěná zídka, madla, odvodnění, nízký práh a osvětlení patří téže geometrii jako průjezd. Hra v nájezdu chrání úzký jízdní prostor postupným zbrzděním; nepřepne pozici vozu ani neotvírá novou scénu. Horní vozovka zůstává průjezdná a vozy pod ní neblokují provoz: vrstvy jsou rozlišené výškou podlahy, ne jen souřadnicemi mapy. Při jízdě pod silnicí kamera stejně jako při chůzi odřízne pruh stropu. Herní rampa není navigační údaj o skutečném místě.

Kontroly na nové sestavě:

```sh
python3 Data/Survey/check-pracegate.py
python3 Data/Survey/check-pracepassage.py
./check.command prace 1440 833 -pracePassageCheck -atmoTime 18:50 -atmoWeather rain -atmoWet 1 -batchmode
./check.command east-link 1280 720 -link -batchmode
```

První dvě kontroly vyhodnotí podlahy v zabalených datech, nikoli výsledek renderu. `-pracePassageCheck` použije obvyklé ovládání auta a chůze, ověří oba směry, nastoupení a vystoupení dole, skutečnou boční zábranu, oddělení od vrstvy ulice a průchod pod budovou 1. Uloží severní nájezd, dva pohledy pod vozovku, jižní nájezd a průchod pod budovou (v režimu batch bez HUD).

## Světelná křižovatka u náměstí Práce

Podklad pro třídu Tomáše Bati × Štefánikovu × Březnickou: [OSM 75081930](https://www.openstreetmap.org/node/75081930), příjezdy 172129036, 40430020, 173464690 a výjezd 9627420. Na jižním rameni je [řízený přechod s odděleným přejezdem pro kola](https://www.openstreetmap.org/node/430249756). Rozvržení čar a ostrůvků vychází také z [ortofota ČÚZK](../../Checks/Extension/orthophoto.jpg). Stávající dělená zebra zůstává, přibyly dvě řady značek pro přejezd. Rozměry, umístění stožárů, výběr značek i směrové šipky jsou přizpůsobené herní vozovce, nikoli zaměření skutečných značek. Všechny nové modely a piktogramy vznikají z geometrie hry, bez přidaných textur.

Jeden herní cyklus trvá 45 sekund simulace a neodpovídá časování ve městě. Hlavní směr, pěší fáze a Březnická dostávají zelenou zvlášť. Na světla reagují stávající průjezdné trasy aut na východ a trolejbusů na západ. Při zastavení před čárou trolejbus neotvírá dveře. Křižovatka nevytváří další odbočující vozy ani pěší trasu. Hráče, hlídku, linku 9 a scénářové jízdy neřídí. V úseku herního X 68–128 obchází trasa aut vyvýšený ostrůvek; vedení troleje, povrch a obruby se nemění.

Dva pěší sloupky stojí i celou patkou na dlažbě mimo obrubu, varovné pásy a cyklostezku. Chodec čte světlo naproti sobě. Žluté tlačítko míří na čekajícího na stejné straně; jde o model, ne o změnu řízení. `python3 Data/Survey/check-signal-landings.py` změří odstupy na trojúhelnících Site a DistrictKit včetně průchodu mezi východním sloupkem a cyklostezkou. Půlmetrová mapa sama nestačí.

Na sestavené hře:

```sh
./check.command semafory-den 1440 833 -signalCheck -atmoTime 12:40 -atmoWeather dry -atmoWet 0 -batchmode
./check.command semafory-noc 1440 833 -signalCheck -atmoTime 21:10 -atmoWeather rain -atmoWet 1 -batchmode
./check.command semafory-jih 1440 833 -south -atmoTime 12:40 -atmoWeather dry -atmoWet 0 -batchmode
./check.command semafory-jih-mokro 1440 833 -south -atmoTime 21:10 -atmoWeather rain -atmoWet 1 -batchmode
```

`-signalCheck` kontroluje 241 bodů jízdní osy proti povrchu, všech šest sloupků, průchod přechodem a přejezdem s poloměrem 42 cm a pak 4 500 kroků v běžném provozu: všech osm světelných okruhů, soulad jejich stavu s cyklem, stání auta a trolejbusu na červenou před čárou a rozjezd na zelenou. Přemisťuje jen pozorovatele pro sedm záběrů. `-south` ověřuje průjezd běžným řízením vozu.

## Přesnost a omezení

- Osy ulic, obrysy, hlavní průchody a místa zastávek vycházejí z OSM. Vjezdy, pásy zeleně, plochy stání a rozšíření u zastávek jsou interpretace ortofota. U Tržnice vychází střecha zhruba na 241 m, u Obchodního domu 271 m, u Domu kultury 234 m a vyšší nástavba přibližně 238 m podle ČÚZK DMP. Členění střech, detaily parterů, lampy a šířky jsou zjednodušené. Velké kino se na jižní hraně objevuje jen částečně.
- Povrch používá společnou výškovou síť po 4 m. Výškový profil vnitřku podchodu je odhad, původní jižní pěší trasy mají jednotlivé stupně. Modeluje se hlavní trasa mezi oběma stranami, nikoli všechny boční odbočky. Nejsou tu nové přístupné provozovny. Původní kavárna zůstává fiktivní.
- Jízdní směry jsou podkladem pro trasy provozu. Hra nevynucuje předpisy, neřeší sbíhání drátů ve výhybkách, průjezdnost každé zásobovací uličky ani přesnou kapacitu parkování. Počet a výběr zaparkovaných vozů jsou herní. Ulice pokračují vizuálně za kraj, herní pohyb tam končí. Snímek mapy ukazuje skutečnou hranici pohybu, včetně jižního výřezu ve tvaru L.
- Kontroly používají běžnou fyziku pohybu a vstupy simulačního kroku v aplikaci pro macOS. Jen test J. A. Bati staví při spuštění stejné auto do mezery u budovy 12. Druhá jízda vyjíždí z běžného stání před kavárnou. Logy ověřují postup po trase a průchod hranicí, nezaručují libovolné kombinace křižování nebo průjezd všech částí karoserie na centimetr přesně.

## Data a opakování

© [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), [ODbL 1.0](https://opendatacommons.org/licenses/odbl/1-0/). [Doplněk Prace.osm.gz](../Prace.osm.gz) je omezený výběr z [OSM API](https://api.openstreetmap.org/api/0.6/map?bbox=17.658,49.2205,17.6648,49.2255). S původním Zlin.osm.gz se slučuje podle identifikátorů. Odvozená databáze v Site.bytes je pod ODbL 1.0.

© ČÚZK, [Ortofoto ČR](https://geoportal.cuzk.gov.cz/Default.aspx?metadataID=CZ-CUZK-ORTOFOTO-R&mode=TextMeta&side=ortofoto), [DMR 5G](https://ags.cuzk.gov.cz/arcgis2/rest/services/dmr5g/ImageServer) a [DMP](https://ags.cuzk.gov.cz/arcgis2/rest/services/dmp/ImageServer), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Stažené 12. 12. 2026. Neznám přesné datum letu. Oba snímky v [porovnání](../../Checks/Extension/comparison.jpg) mají stejnou projekci a měřítko 3 px/m po převzorkování. Obrysy srovnávejte u paty budov, střechy jsou v leteckém snímku posunuté perspektivou.

Rozšíření používá [WMS výřez](https://ags.cuzk.gov.cz/arcgis1/services/ORTOFOTO/MapServer/WMSServer?SERVICE=WMS&VERSION=1.1.1&REQUEST=GetMap&LAYERS=0&STYLES=&SRS=EPSG:3857&BBOX=1965620,6312430,1966420,6313230&WIDTH=4000&HEIGHT=4000&FORMAT=image/jpeg) a exporty výšek v témže rozsahu EPSG:3857 o velikosti 800 × 800 pixelů. Podklady byly otočeny, oříznuty, sloučeny, převzorkovány a doplněny vysvětlivkami. Hra používá lokální geometrii bez stahování textur.

Pro sestavení stačí uložená data. Obnova z nich je možná příkazem `python3 Data/Survey/bake.py` s Pillow, pyproj a Shapely 2.2. Pro nový surový export jsou v [extension.py](extension.py) cesty v /tmp. Srovnání vytváří [compare-east.py](compare-east.py) z uložené ortofotomapy a nového snímku. Tato příprava není nutná pro hraní ani pro build Unity.

```sh
./build.command
./check.command extension-plan 916 590 -site
python3 Data/Survey/compare-east.py
./check.command east-link 1280 720 -link
./check.command east-south 1024 640 -south
./check.command east-record 1280 720 -recordEdge
ffmpeg -framerate 30 -i Checks/east-record/edge%04d.png -c:v libx264 -crf 17 -pix_fmt yuv420p -movflags +faststart -y Checks/Extension/crossing.mp4
./check.command east-final 1280 720 -realtime
```

Kontrola balíčku `python3 Data/Survey/check-east.py` prochází geometrii v Site.bytes, šířkovou návaznost na pěti vybraných místech, výškový rozdíl těsně přes původní hranici a pokrytí minimapou. [Výpis](../../Checks/Extension/results.txt) obsahuje jen relevantní řádky z Unity. Vygeneroval jej `python3 Data/Survey/report.py`. Pro původní měření byl na stejné sestavě spuštěn předchozí commit c567abf příkazem `./check.command extension-base 1280 720 -realtime`. U finálního běhu vede pěší část po návštěvách kavárny o několik metrů západněji kolem chodců na předpolí 21. Úsek měřený pro porovnání snímků zůstal stejný.
