# Ze Svitu na náměstí Míru

Druhý, samostatný krok po [Svitu](North.md). Výřez zahrnuje propojení **Vavrečkova – Gahurova**, pěší přístup ke **tržišti Pod kaštany**, **zámku** a **náměstí Míru** a jižní návrat přes **Štefánikovu – Osvoboditelů – třídu Tomáše Bati**. Trasa testu je herní kontrolní okruh, ne tvrzení o trase Barum Czech Rally Zlín. Prostory před radnicí záměrně nemají fiktivní silnici. Pro budoucí program na náměstí je otevřenější plocha jižně od řady stromů v okolí (767, 175); před osazením vždy prověřit pěší koridory včetně sv. Floriána a Donáta a ověřit konkrétní ročník u pořadatele.

## Geometrie, ne kopie ulic podle dojmu

- Hratelné X do 906, Z od −169 od X=336, Z do 328, v původním rámci podle [osm.py](osm.py). Přibývá 284 246 m², celkem 476 290 m² včetně obrysů budov. Nový podklad začíná na svislé hranici buněk X=336. Všech 132 výšek je totožných se západní stranou. Západní binární podklady zůstávají nezměněné; původní pozadí se u řezů nevykresluje dvakrát. Mapa je stále 2 px/m.
- Přibylo 226 půdorysů (včetně níže uvedeného přístupného kiosku), 117 bodů stromů, 89 laviček. Dalších 217 korun v parcích je **odhad**, ne přesná pozice kmene: lokální maxima rozdílu DMP a DMR mimo zastavěné a pochozí plochy, s rozestupy. Předpokládané výšky střech jsou mediány DMP nad půdorysy, dolní limit u svahu 2,55 m nad nejvyšším rohem. Pokud měření neodpovídá ani nízké stavbě, použije se počet podlaží OSM nebo přízemní náhrada (příznak v datech). Zohledněny jsou také nadstavba divadla, štít radnice a věž kostela podle vyšších vzorků.
- Šířky vycházejí z počtu pruhů, jinak z typu komunikace. Zatáčky, dopravní značení, lampy, šířka přechodů, mobiliář, fasády, střechy, obchody a jejich využití jsou stylizace. [Městská turistická prezentace](https://visitzlin.eu/verejne-stavby) popisuje nárožní věž radnice, [KC Zlín](https://kc-zlin.cz/24857-o-budove) páteř střechy. U zámku je dvůr naznačen na střeše; nepřístupný průchod zůstává uzavřený. Plán nové [revitalizace sadu](https://www.zlin.eu/revitalizace-sadu-svobody-ve-zline-0) není převzatý jako již existující stav.
- Proudy na obou hlavních třídách a z J. A. Bati už nekončí na staré hranici mapy. Jde o herní provoz, ne rekonstrukci jízdních řádů nebo všech pravidel. Původní cíl 14|15 zůstává přístupný. Nové vozovky využívají stejnou fyziku, ne automatické přesuny.

## Volný vstup

**Tisk pod kaštany** je smyšlená dílna v půdorysu 70679826. Od jihu přes (522,55; 128,65) do (521,8; 131). Obě boční zdi, zadní zeď, obě části průčelí, stůl, sazebnice a lis mají otočené kolizní obrysy. Jen tady se původní plná parcela nahrazuje dílčími obrysy. Odhalení střechy používá mechanismus zastávek; kamera přechází do bližšího pohledu. Vstup nemění stav kavárny ani příběhu.

Nezávislé rozhraní: `partial void RegisterDiscovery(string key, V position, string label)`, klíč `centrum.kastany.tisk`. Bez implementace je volání vynecháno, bez nároků na odměnu či ukládání. Opakovaná registrace v téže instanci je blokovaná. Další možné místo: modelovaná pokladna u jižní hrany 33903889 nebo malá vstupní galerie 33891034, **až po ověření skutečného přístupu**. Do té doby zůstávají zavřené.

## Data

Stav stažení 12. 12. 2026, nikoli datum snímkování.

- © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), [výřez OSM API](https://api.openstreetmap.org/api/0.6/map?bbox=17.660,49.222,17.672,49.229). Odvozená databáze v `centre.json.gz` a `Centre.bytes` je dostupná pod [ODbL 1.0](https://opendatacommons.org/licenses/odbl/1-0/). Žádná jména uživatelů OSM, adresy ani historie editací. Hranice náměstí z relace 1061402, zámek 123916.
- © ČÚZK, [DMR 5G](https://ags.cuzk.gov.cz/arcgis2/rest/services/dmr5g/ImageServer) a [DMP](https://ags.cuzk.gov.cz/arcgis2/rest/services/dmp/ImageServer), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). EPSG:3857, bbox 1965940,6312600,1967140,6313740, TIFF F32 1200 × 1140. Mřížka DMR po 4 m, nulová výška 227 m Bpv, DMP pro odhad staveb a korun. Žádné cizí obrázky ve hře.

## Reprodukce a testy

Python 3.12 se Shapely 2.2, NumPy, Pillow a pyproj. Obnovu z nového zdroje lze spustit s `--source DIR` (centrum.osm, centrum-dmr5g.tif, centrum-dmp.tif). Bez parametru se regeneruje z odvozených dat offline.

```sh
python3 Data/Survey/centre.py
python3 Data/Survey/check-centre.py
./build.command
./check.command centrum 1280 720 -centre
```

Ověření serializovaných dat: 83 165 trojúhelníků, plocha terénu 312 304 m² i s pozadím, kontrola cest po 0,25 m, nejvyšší vzorkovaný sklon jízdního okruhu 7,9 %. Pod .NET 8 bez grafiky se skutečnou simulací a zástupnými Unity API: 93 tras bez statického konfliktu, 1 239,6 m dlouhý okruh projetý za 143,3 s bez nárazu; vstup do tiskárny za 2,2 s, opětovný výstup a boční kolize. Průchod a jízda mají oddělené výchozí pozice. Prošly také north, link, route, south, mission a ranni. Hra v Unity, snímky střechy/rozhraní ani výkon na cílovém Macu se tím nenahrazují.
