# Čepkov · chybějící spojka u Výletní

Volitelná úprava `-vyletniTrack` zobrazuje jen první úsek již zaměřené nezpevněné cesty. V půdorysu Slope je její 12,824m osa ve společných uzlech 702552432 `(233.9983,570.2622)` na skutečné asfaltové ulici [Výletní 33886571](https://www.openstreetmap.org/way/33886571) a 702552433 `(238.9831,582.0773)` na pěšině [55971387](https://www.openstreetmap.org/way/55971387). Z archivního OSM výřezu: spojka [55971411](https://www.openstreetmap.org/way/55971411) je `highway=track; tracktype=grade3`, bez samostatného tagu povrchu či šířky. Výletní má `surface=asphalt`. Pěšina nemá tag povrchu: navazuje na původní světlou dlažbu hry, neprohlašujeme ji za reálnou dlažbu.

Dříve se plocha cesty nepřevzala, protože generátor `layers_for()` nemá obecné pravidlo pro `track`. Úprava nespouští nový import celé kategorie ani nepokračuje ze společného uzlu na severozápad za původní návrh. Šířka asi 1,75–2,06 m a vzhled utlumené zhutněné zeminy jsou výtvarná interpretace `grade3`, nikoli zaměření povrchu. Mezi stávajícími okraji asfaltu a pěšiny je v ose vidět 8,822 m spojky. Ukončení původní obrubou je záměrné; nejde o vjezd, přechod nebo tvrzení o průjezdnosti či bezbariérovosti.

Překresluje se jen 17,591 m² původní travní vrstvy. Její trojúhelníky se rozdělí uvnitř původních rovin DMR a odevzdají do téhož meshe; vedlejší trávník, vlastní cesta, dlažba, asfalt, parkoviště 768594061/768594062 a nepřerušená obruba zůstávají. Žádné kolidery, jízdní okraje, NPC trasy, atlas nebo terén se nemění. Mapová kapsa podél Dřevnice není podmínkou.

## Ověření

S Pythonem a dosavadními závislostmi mapy (`numpy`, `Shapely >= 2.2`, `pyproj`, `Pillow`):

```sh
python3 Data/Survey/check-vyletni-track.py
```

Kontrola čte trojúhelníky z `Slope.bytes`, oba uzly proti uloženému `svah.json.gz`, přítomnost originální obruby a spojitost ke stávajícím povrchům. Volitelné `--raw-osm /cesta/svah.osm` projde i skutečné identifikátory uzlů a tagy. Cloudová kontrola skutečného emitovaného 3D povrchu: 26 nových trojúhelníků zeminy na existujících rovinách DMR, stejná geometrie i barvy asfaltu a pěšiny bit po bitu, nejvýš 0,00008 m² numerické změny v pokrytí. Atlas shodný. Otisk 159 souřadnic existující výšky, chůze a jízdní hranice se nezměnil.

Stejné nativní záběry z přeživší pěšiny, od silnice i v nadhledu:

```sh
./build.command
./check.command vyletni-a 1440 833 -vyletniTrackCheck -atmoTime 12 -atmoWeather dry -atmoWet 0 -atmoPause -batchmode
./check.command vyletni-b 1440 833 -vyletniTrackCheck -vyletniTrack -atmoTime 12 -atmoWeather dry -atmoWet 0 -atmoPause -batchmode
```

Pro mokré srovnání oba příkazy zopakovat s jinými výstupními názvy, `-atmoWeather rain -atmoWet 1`. Porovnat `01-ze-stezky-oko`, `02-od-vyletni-oko`, `03-obe-napojeni`: žádná mezera mezi zeminou a existujícími povrchy, obruba viditelná v obou režimech, zeleň a obě parkoviště nedotčené. Log A/B musí mít shodný otisk 159 bodů; A 0 trojúhelníků zeminy, B 26. Nativní Unity světlo, shader za deště a průchod se běžným hráčským ovládáním čekají na kontrolu.

Zdroje: © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL 1.0; © ČÚZK DMR 5G, CC BY 4.0, stejné zdroje a projekce jako ve [specifikaci průzkumu](README.md). Žádný nový přenos obrázků nebo dat z panoramatu.
