# S3a · Po Okružní k trojúhelníku Středové

Krátké **navazující** otevření již vymodelované veřejné vozovky z S2.
Nejde o připojení celé Středové ani novou asfaltku skrz centrální park.
Auto z dnešní Okružní pokračuje **189 m** ke světelnému rozvětvení
a může se vrátit po pravé straně. Ke krátkému návratu navíc slouží
**105,7 m** skutečného trojúhelníku, ve směru jeho jednosměrky. Úplná
kontrolní jízda od překryvu se S2 a zpátky má **486,6 m** včetně obou
pruhů, nájezdů a oblouků uvnitř skutečné vozovky.

| Napojení | Zdroj | Přesné údaje |
| --- | --- | --- |
| S2 → Okružní | [180091722](https://www.openstreetmap.org/way/180091722) | X = 900 / Z = 1044,078; OSM 2 pruhy nahoru, 1 zpět. |
| Hlavní rozvětvení | [288610100](https://www.openstreetmap.org/node/288610100) | X = 1050,725 / Z = 1156,357; pravá větev je skutečná Středová 65625160. Ještě ne průjezdná dál. |
| Severní nájezd | [290670366](https://www.openstreetmap.org/way/290670366) k uzlu [800430918](https://www.openstreetmap.org/node/800430918) | Pokračování Okružní a levý vjezd do horní obytné větve; bez otevření dalšího severního sjezdu. |
| Jednosměrka | [65645004](https://www.openstreetmap.org/way/65645004) | **Od** 800430918 **k** [288610213](https://www.openstreetmap.org/node/288610213), bez pruhového značení. |
| Návrat | [286858504](https://www.openstreetmap.org/way/286858504) → 290670366 | Jižní směr přes [2905363758](https://www.openstreetmap.org/node/2905363758), mimo střed trojúhelníku. |

Pět zarovnaných přechodů ze zdroje, nikoli nová kruhová křižovatka:
[800430992](https://www.openstreetmap.org/node/800430992),
[388170103](https://www.openstreetmap.org/node/388170103),
[800431029](https://www.openstreetmap.org/node/800431029),
[800431011](https://www.openstreetmap.org/node/800431011) a
[800431066](https://www.openstreetmap.org/node/800431066).
Na 800431029 je skutečný atribut zebra, na 388170103 je doložená
hmatová dlažba. Kde nejsou přesné pruhy, odpovídají značky a sloupky
hernímu ztvárnění skutečných os, ne zaměření polohy sloupků nebo
skutečnému řízení v reálném čase. V ulici hlásíme jízdu v protisměru
krátkým upozorněním, ne neviditelnou překážkou nebo poškozením auta.

**Dál pěšky:** parková cesta přes přechod 388170103 a dlouhá trasa
do [Vršavy](Forest.md). Trolejbus 9 zůstává na dosavadní trase,
zastávkách i dojezdu; nemění se pravidla zástavby nebo terénu, otevřený
není ani celý obytný vnitroblok. Vozovka má uzavřené pokračování až do
dalšího skutečného návazného bloku.

## Data a test

Přebráno ze zdrojového [OSM výřezu](https://api.openstreetmap.org/api/0.6/map?bbox=17.659800,49.233300,17.700500,49.252000)
z 13. 12. 2026, © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright)
([ODbL](https://opendatacommons.org/licenses/odbl/1-0/)), a ze stávajícího
výškového modelu © ČÚZK [DMR 5G](https://ags.cuzk.gov.cz/arcgis2/rest/services/dmr5g/ImageServer) /
[CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Tato vrstva
nemění ani nekopíruje data terénu. Soubor StredovaDrive.bytes obsahuje dvě
půlmetrová pole vzdáleností od hran skutečných asfaltových a pěších
ploch, překryv do mapy 208 × 184 pixelů, vyříznuté malé značky a
testovací trasu. Předchozí mapy/terén zůstávají bajtově identické.
Okraj se zjišťuje čtením čtyř vzorků pole; žádný nový collider na
každou buňku. Fyzika a běžný grip se nemění.

~~~sh
PYTHONPATH=Data/Survey:Data/Adjacent python3 Data/Adjacent/stredova_road.py
PYTHONPATH=Data/Survey:Data/Adjacent python3 Data/Adjacent/check_stredova_road.py
./build.command
./check.command stredova 1440 833 -stredovaProof -batchmode
./check.command stredova-base 1440 833 -stredovaProof -stredovaBase -batchmode
./check.command stredova-foot 1440 833 -vrsavaProof -batchmode
./check.command stredova-line9 1440 833 -svahy -hillActivity -batchmode
~~~

Cílový test začíná crossoverem na staré straně švu a dál mu dává jen
běžné řízení a plyn. Ověří oba směry vjezdu, chráněný ostrov, nájezd
na všech pět přechodů a návrat jednosměrkou bez kontaktu. Během
mechanického testu se nehýbe okolní provoz. K porovnání snímků jsou tři
stejné kamery, včetně obou stran švu. Zachovaný nášlap je potřeba
ověřit samostatně na celé pěší trase i na lince 9.
