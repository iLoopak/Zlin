# Čepkov 24/2 – výjezd od centra na Jižní Svahy

**Rozhodnutí z průzkumu:** protisměr Pod Babou 73/1 má podle [pasportu 73](https://www.dszo.cz/komunikace/?page=zastavky&pasport=73) (1. 12. 2025, 10:07:07 a 10:07:42) odlišný světlý povrch a režim sdílené cesty. Má však i ve hře souvislý nástup od obruby. Nedává smysl zrcadlit naproti řešení 73/2. U Zámku je odlišný projekt a Z106 se touto změnou nedotýkáme.

**Opraveno jen 24/2:** [město Zlín a DSZO, 14. 9. 2017](https://www.zlin.eu/tiskove-zpravy/docasny-posun-zastavky-cepkov-a-prace-silnicaru-v-gahurove-ulici-6238) jednoznačně dokumentují, že záliv v Gahurově existoval a obnovoval se právě ve směru z centra na Jižní Svahy. [Pasport 24/2](https://www.dszo.cz/komunikace/?page=zastavky&pasport=24), fotografie 31. 7. 2008 18:10:31: světlejší vozovka navazuje na zvýšenou hranu, za ní šedý chodník, jednoduché zábradlí a otevřený přístřešek. [ŠJů, 26. 4. 2016, Wikimedia Commons, CC BY 4.0](https://commons.wikimedia.org/wiki/File:Zl%C3%ADn,_Gahurova,_zast%C3%A1vka_%C4%8Cepkov,_autobus.jpg) je nezávislý starší pohled. Snímky jsou typová reference, nikoli geodetické zaměření povrchu po rekonstrukci; žádné jejich pixely, reklamy ani osobní údaje nejsou v klientu.

U původní osy [OSM 26343082](https://www.openstreetmap.org/way/26343082) (364.290, 586.192) končí hratelná vozovka v příčném řezu u označníku zhruba 6,3 m od osy. [Označník 388305572](https://www.openstreetmap.org/node/388305572) je 12,5 m od osy a nezměnil polohu. Model před opravou nazýval nástupištěm celý pruh za 6,3 m, včetně místa, kam má zajíždět trolejbus. Dále ve směru jízdy mezi jeho krátkým původním nástupištěm a [skutečným chodníkem 55971401](https://www.openstreetmap.org/way/55971401) zůstávala tráva. Nový záliv se odvíjí od skutečně proměnlivého okraje vozovky a má herní šířku do 2,96 m navíc. Světlá plocha je v úrovni vozovky; zvýšená obruba je jen vnější. Navazující pěší plocha se překrývá se stávajícím chodníkem a neprodlužuje nástupiště ke schodišti. Nemění se protisměr 24/1, terén, schody, přechody, souřadnice zastávek, Baťova vila, Z106, počasí ani již hotová 73/2.

Herní trolejbus má jen místní plynulý odklon na 24/2 se stejnou dobou stání a návratem do staré trasy. Osa, trolej, průjezd ostatních vozidel a pořadí zastávek zůstávají. Nejde o nový jízdní řád ani přesnou rekonstrukci návěstí. Data © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL 1.0; výšky © ČÚZK DMR 5G, CC BY 4.0.

## Kontroly

```sh
python3 Data/Survey/slope.py
python3 Data/Survey/check-cepkov-bay.py
# --baseline může ukázat na podklady před Čepkovem, ale už s Pod Babou 73/2
python3 Data/Survey/check-pod-babou.py
python3 Data/Survey/check-slope.py
python3 Data/Survey/check-joins.py
python3 Data/Survey/check-transit.py
./build.command
./check.command cepkov 1440 833 -passengerCheck -passengerAprons -cepkovBayCheck -atmoTime 12:40 -atmoPause -atmoWeather dry -atmoWet 0 -batchmode
./check.command cepkov-dest 1440 833 -passengerCheck -passengerAprons -cepkovBayCheck -atmoTime 18:50 -atmoPause -atmoWeather rain -atmoWet 1 -batchmode
./check.command pod-babou 1440 833 -podBabouCheck -batchmode
./check.command svahy 1280 720 -svahy -batchmode
```

Ve složce ověření jsou záběry `cepkov-1-queue`, `cepkov-2-exit`, `cepkov-3-board` `cepkov-4-closed` a `cepkov-5-navrat`. Test vyžaduje bezpečné vystoupení a nastoupení v původním sedmisekundovém stání a běžný odjezd až po úplný návrat do původního pruhu. Na ostatních pěti zastávkách a při blokaci stojánku zůstávají dosavadní očekávání.
