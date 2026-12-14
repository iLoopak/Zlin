# Svit → Vavrečkova → 14|15

Stav podkladů 12. 12. 2026. **Nejde o nový projekt ani načtení scény**. V lokálních metrech podle [osm.py](osm.py) se hranice změnila z `Z=145` na `Z=328` mezi `X=-124…334`. Nové pásmo tedy přidává 83 814 m² včetně budov (+77,4 % oproti 108 230 m²). Obrys včetně původního náměstí Práce má 192 044 m². Hranice hratelného území není totožná s okrajem terénu: ten jde do Z=348. Navazující díly mohou původní hranici opět posunout.

## Jak projet a co je skutečné

1. **Od J. A. Bati podél budov 23 a 13.** Dvacátá vede kolem východního konce 23; Desátá má z jižní strany dvě oddělená ramena. Všechna tři navazují na starou mapu, stejně jako Trávník na východě. U komunikací jsou nové řady stání. Východní proud J. A. Bati už nekončí v hratelné zóně.
2. **Vavrečkova.** Od západu míjí staveniště a bývalý tovární areál. Východní úsek OSM 96121216 je značený jako soukromý, proto je na mapě odlišený jako obslužná plocha a hra z něj nedělá rychlou průjezdnou zkratku. Původní ortofoto a DMP zachycují i hmotu někdejší budovy 34. Podle aktuálnější [informace města o demolici](https://zlin.eu/tiskove-zpravy/fragment-34-budovy-v-batove-arealu-nebude-mozne-bezpecne-zachovat-6a9a) a OSM relace 21292203 je místo ve hře oploceným staveništěm.
3. **Okruh kolem 14|15.** Z Desáté doleva přes Trávník za knihovnou, zpět přes Dvacátou. Pěší osa mezi 14 a 15 propojuje obě strany přes platformu; [archiv investora](https://rop.14-15.cz/) potvrzuje platformu i dopravník. Předprostor UTB a pět viditelných ostrovů autobusového nádraží doplňují východní okraj. Střechy nad postavou se odkrývají, sloupky mají samostatnou kolizi.

Osy ulic, obrysy, veřejně označené stezky, orientace a přibližné pozice nástupišť, 23 stromů a 7 laviček jsou z OSM. DMR 5G se vzorkuje po 4 m. Nulová výška zůstává 227 m Bpv. Horní hrany 23 / 13 / 14 / 15 jsou odhadnuté z mediánu DMP na 237,4 / 245,1 / 245,9 / 243,1 m Bpv. Výšky nemusí přesně odpovídat atikám a technice na střeše. Na platformě vedou krátké herní rampy mezi skutečnými podestami místo skoků až 67,5 % ve vzorkované síti. Nemění se výšky vozovek. Průjezdy blokují skutečné půdorysy, nikoli velké obdélníky kolem nich.

**Interpretace:** šířky a nároží, zábrany a nátěry, dláždění, podoba ramp, jednotlivé sloupky nástupišť, detaily fasád a střech, nápisy, lampy a parkování. Nádraží je scenérie s pěším přístupem, ne simulátor jízdních řádů. Interiéry institucí a garáž pod platformou se nenačítají. Výřez zatím neobsahuje náměstí Míru a netvrdí, že modeluje oficiální závodní trasu.

## Data a licence

- © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), [ODbL 1.0](https://opendatacommons.org/licenses/odbl/1-0/). [Výřez OSM API](https://api.openstreetmap.org/api/0.6/map?bbox=17.654,49.223,17.662,49.227) převedený na lokální metry bez osobních metadat. Odvozená databáze v `north.json.gz` a `North.bytes` je dostupná pod ODbL 1.0.
- © ČÚZK, [DMR 5G](https://ags.cuzk.gov.cz/arcgis2/rest/services/dmr5g/ImageServer), [DMP](https://ags.cuzk.gov.cz/arcgis2/rest/services/dmp/ImageServer), [Ortofoto ČR](https://geoportal.cuzk.gov.cz/Default.aspx?metadataID=CZ-CUZK-ORTOFOTO-R&mode=TextMeta&side=ortofoto), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Podklady staženy 12. 12. 2026, nikoli nutně k tomuto dni pořízeny. EPSG:3857, bbox 1965260,6312740,1966160,6313440, DMR a DMP přes `exportImage` ve F32 TIFF 900 × 700, ortofoto přes WMS 3600 × 2800 pouze jako vizuální reference. Žádné letecké ani cizí herní textury se nedistribuují.
- Zůstává původní `Site.bytes`. Nad řezem Z=148 se původní pohledové pozadí odstraňuje. Řez leží na hranici buněk, 129 vzorků na styku se přesně shoduje. Horní pás plánu přepisuje starou hranu Z=145; indexy barev a 2 px/m zůstaly zachované.

## Reprodukce

Z kořene repozitáře s Pythonem 3.12, Shapely 2.2, NumPy, Pillow a pyproj:

```sh
python3 Data/Survey/north.py
python3 Data/Survey/check-north.py
./build.command
./check.command svit-north 1280 720 -north
```

Obnova z nových veřejných dat je volitelná: `python3 Data/Survey/north.py --source DIR`, kde DIR obsahuje `north.osm` a `svit-dmr5g.tif` v uvedených mezích. Pokud OSM změní ID, je nutná ruční kontrola; normální bake ani hra síť nepoužívají.

Kontrola balíčku čte zpět binární vrcholy, obrysy, výšky i mapu. Při prvním průchodu: 29 237 trojúhelníků, celková půdorysná plocha 102 400 m² včetně pozadí. Největší vzorkovaný sklon trasy přes Trávník 10 %, pěší platformy 20 %. Oddělená zkouška herního kódu pod .NET 8 s náhradami Unity API bez grafiky: 83 agentů bez bodového konfliktu se statickou geometrií; 110 m přes platformu za 32,9 s, přes 470 m kolem institutu autem za 74,2 s bez kolize. Dvě výchozí pozice testu jsou nastaveny jednotlivě; dál se používají skutečné `Sim`, `Drive`, vstup do vozu a fyzika. Nejde o měření výkonu, obrazové ověření ani důkaz pro všechny manévry. `-north` navíc v Unity zachytí šest poloh včetně aktuálního plánu.
