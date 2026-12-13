# Vila Tomáše Bati · Gahurova 292, Zlín

Exteriér na Čepkově, nikoli vila Jana Antonína Bati. V `TownParcel` se nahrazuje jen [OSM 55971402](https://www.openstreetmap.org/way/55971402). Uvnitř tohoto obrysu leží [adresní bod 1880747797](https://www.openstreetmap.org/node/1880747797) (17,6578863° E, 49,2292963° N), ve hře X 266,34, Z 712,15. Původní půdorys o ploše 399 m² dál obstarává kolizi i minimapu. Žádné otevření interiéru.

## Stavba a okolí

- Zahradní průčelí: tři patrová okna nalevo, slepé pole vpravo, arkýř s oblým balkonem mezi nimi. Dveře mimo osu, skleněná stříška na vzpěrách, okenní špalety, příčle a samostatné parapety. Na východě pálená cihla pod terasou, nízký přístavek a vyšší komín. Vzadu zalomená křídla a oblouk schodiště.
- Rozpoznání shora: valby s přesahem, překládané řady krytiny, dvojice vikýřů a střešních oken, osmiboká vyhlídka s bílým zábradlím. Vchod do zahrady lemují dva zděné pavilony propojené bílou pergolou. Ve hře stojí na samostatných pilířích; při průchodu se horní část skryje.
- [Obslužná cesta 33878428](https://www.openstreetmap.org/way/33878428) vede v herních datech podél průčelí. Herní kompromis: nezvyšovat terasu přes tuto osu, zachovat průjezd oběma pavilony. Nejde o informaci, že se tudy smí či dá jezdit ve skutečnosti. Na východě navazuje příjezd na stávající odbočku; zachována je i původní opěrná zeď 109623631 na severu.
- Dva materiálové celky v existujícím formátu ZCK1. `BataVilla.bytes`: 61 959 vrcholů, 22 622 trojúhelníků. `BataArbour.bytes`: 3 732 vrcholů, 1 396 trojúhelníků. Oba se vejdou do 16bitových indexů. Samostatný objekt pergoly používá stávající `MarketShelter`, nikoliv nový shader. Chybí-li kterýkoliv balíček, zůstane celý původní dům. Ve scéně nevzniknou dvě fasády. Procedurální okna původního domu spotřebují stejnou sérii náhodných čísel jako dřív; jejich geometrie se nenahraje a jejich osvětlení ulic se neotiskne.

## Podklady a hranice věrnosti

- [Město Zlín](https://www.zlin.eu/vila-tomase-bati-1911), [Zlínský architektonický manuál](https://zam.zlin.eu/objekt/49-vila-tomase-bati), [Czech Film Commission](https://filmcommission.gov.cz/lokace/batova-vila-ve-zline/) – ověření identity a vizuální pozorování zahradní a východní fasády, příjezdu a vztahu k zahradě. Žádné převzaté snímky, materiály, loga nebo postavy. Nová vlastní výtvarná geometrie: [CC0](https://creativecommons.org/publicdomain/zero/1.0/), s výjimkou práv k níže uvedeným podkladům.
- Poloha, půdorys a komunikace: © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), [ODbL 1.0](https://opendatacommons.org/licenses/odbl/1-0/). Výšky a vodítko pro hmotu: © ČÚZK [DMR 5G](https://ags.cuzk.gov.cz/arcgis2/rest/services/dmr5g/ImageServer) a [DMP](https://ags.cuzk.gov.cz/arcgis2/rest/services/dmp/ImageServer), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). [Datová vrstva Čepkova](../Survey/Slope.md) se nemění. Základna modelu 216,49 m Bpv, počátek X 252,133, Z 706,1407; lokální osa u je vůči X skloněna o −0,1725 rad.
- Proporce oken, odstíny, členění zadních fasád a střech, zahradní detail, osazení pilířů a rozsvícená okna jsou autorská interpretace, nikoliv zaměření domu. Východní záhon má původní abstraktní dřevěný prvek, ne kopii sochy nebo portrét.

## Reprodukce

Z kořene repozitáře, Blender 4.3.2 a pythonové závislosti [vrstvy města](../Survey/Centre.md):

```sh
blender -b --factory-startup --python-exit-code 1 --python Data/BataVilla/bake.py
python3 Data/BataVilla/check.py
python3 Data/Survey/check-slope.py
```

Volitelné `-- --save /cesta/Vila.blend` na konci prvního příkazu zachová pojmenované objekty i ve scéně Blenderu. Kontrola načítá zabalené trojúhelníky a mapu nezávisle na generátoru: umístění adresy, skutečný řez zdivem v 0,6 m, normály, profily, odstup pilířů, osa průjezdu a výška dlažby.

V nativním buildu z kořene repozitáře:

```sh
./check.command vila-pred 1440 900 -svahy -bataVilla -bataBaseline -batchmode
./check.command vila-po   1440 900 -svahy -bataVilla               -batchmode
```

Čtyři běžné pohledy pěší kamery, pátý pouze kontrolní záběr pro srovnání střechy. Ve stejném testu běží průchod, přístup ke dveřím, obousměrný test průjezdného obrysu vozu po 20 cm v délce 39 m a kontrola skrytí/návratu pergoly. Kontrola obrysu není jízda autopilotem ani test výkonu.
