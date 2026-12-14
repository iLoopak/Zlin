# Gahurův prospekt · dolní park vedle Obchodního domu

Pozor na záměnu s ulicí **Gahurova**. Jde o park pod náměstím T. G. Masaryka, jehož dolní část v roce 2013 dokončila kancelář ellement. [Město Zlín](https://www.zlin.eu/revitalizace-gahurova-prospektu-2013), [ZAM](https://zam.zlin.eu/objekt/15-gahuruv-prospekt) a [autoři realizace](https://www.ellement.cz/reference/detail/28-revitalizace-spodni-asti-gahurova-prospektu-ve-zline) dokládají lité betonové pěšiny v modelované zeleni a sklocementové hrany; síť dvou X shrnuje [Visit Zlín](https://visitzlin.eu/gahuruv-prospekt). V dodané fotografii odhaduji pohled k širokému čelu Obchodního domu z delší severní diagonály. Při pohledu podél jižnějšího X by se zkrátila široká fasáda. Fotografie není měření výšek ani texturou.

## Co je skutečně zaměřeno

- OSM [771065860](https://www.openstreetmap.org/way/771065860) `surface=concrete`: západní ústí 4001667500 `(330.7789,−74.0711)` na stávajícím chodníku, střed křížení 7197758133 `(346.8184,−70.0793)` a východní ústí 7197758134 `(395.8884,−57.2147)`. Tři další diagonály [771065858](https://www.openstreetmap.org/way/771065858), [771065859](https://www.openstreetmap.org/way/771065859), [771065861](https://www.openstreetmap.org/way/771065861) neměníme. Číslované uzly jsou z archivního výřezu, stejná trasa je v `centre.json.gz`.
- Na 50,73m východním rameni je relativní výška okolního trávníku zhruba **+0,40 až +0,64 m** nad osou (DMP, příčné řezy kolem 3 m od osy, bez koncových přechodů). Hrany na ortofotu jsou od sebe přibližně **3,0–3,2 m**. Přesná výška, tloušťka obrub a spáry z rastru nevycházejí; konkrétní profil je konzervativní vizuální aproximace. Záměr neobsahuje autorský text ani kopírované fotografie.
- Základní 4m DMR ve hře zde už má skutečnou pěší osu a spád, ale v příčných řezech kreslí jen mělký příčný sklon. Podklad pod povrchem je před a po totožný. ČÚZK: veřejný archiv `centrum-ortho`, `centrum-dmr5g`, `centrum-dmp` z výřezu EPSG:3857 `1965940,6312600,1967140,6313740`, podle [pravidel dat a projekce](README.md). © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL 1.0; © ČÚZK DMR 5G/DMP/Ortofoto, CC BY 4.0. Zdrojové rastry nejsou součástí herních dat.

## Opt-in `-prospekt`

Jen 38,2m úsek východního ramene: 7,4–45,6 m od X, bez nového průchodu, široké úpravy parku nebo změny západního napojení. Obě ústí se přirozeně vrací do původního terénu. Vyšší travnaté boky, světlý litý beton a dvě nízké široké obruby se spárami, podélná hrana má odpovídající fyzickou kolizi. Povrch pěšiny zůstává u zaměřené nivelety (−5 cm v nejvýraznější části), travnaté boky maximálně +48 cm. Asfalt, parkoviště, jiná pěší ramena a fasádní terasa Obchodního domu jsou mimo zásah. Žádné nové osvětlení ani smyšlený vjezd.

`prospekt.py` dělí pouze existující trojúhelníky dlažby a trávy podle trojúhelníků výškového profilu. Úplná pokrytí se vymění v týchž Unity blocích bez druhé překrývající podlahy. Stejný výškový profil řídí render i fyzickou výšku. Pokud data chybí, jsou poškozena nebo už základní `Centre.bytes` neodpovídá, zůstane původní terén. Výchozí hra je bez vlajky nezměněná.

## Reprodukce

```sh
python3 Data/Survey/prospekt.py --check
./build.command
./check.command prospekt-a 1440 833 -prospektCheck -atmoTime 12 -atmoWeather dry -atmoWet 0 -atmoPause -batchmode
./check.command prospekt-b 1440 833 -prospektCheck -prospekt -atmoTime 12 -atmoWeather dry -atmoWet 0 -atmoPause -batchmode
./check.command prospekt-noc 1440 833 -prospektCheck -prospekt -atmoTime 22 -atmoWeather dry -atmoWet 0 -atmoPause -batchmode
```

`01-k-obchodnimu-domu`, `02-od-krizeni` a `03-nadhled-na-park` používají stejné kamery (nezávisle na novém sklonu). Vedle snímků test projde reálnou herní pěší simulací z původního západního napojení přes X k protějšímu chodníku a zpět. Zkontrolovat spojitou hranu, žádnou propadlou dlažbu, nepozměněný východní přechod a nepřerušené vedlejší pěšiny. Pro noc navíc čitelnost obou hran v existujícím světle a žádné nucené přeskočení krajnice.

Cloudový test: 171 původních povrchových trojúhelníků přešlo na 1 735 navazujících, 102,38 m² dlažby a 247,15 m² trávy. Žádný asfalt ani parkoviště v ploše úpravy. 43 274 vzorků: shodné jízdní hranice, žádná změna terénu mimo pás, 707 nově blokovaných bodů s poloměrem postavy náleží jen dvěma hranám. Pěší trasa prošla v obou režimech za 39,41 s. Bez skutečného nativního Unity renderu zatím nelze potvrdit světlo, materiál ani vzhled z uživatelovy kamery v noci.
