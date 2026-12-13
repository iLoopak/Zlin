# Zastávky MHD: náměstí Práce, centrum a Jižní Svahy

Rozšíření má **13 nástupišť v sedmi zastávkách**. Jde o výtvarný a místopisný průchod, ne nový jízdní řád nebo rozšíření hratelných hranic. Polohy označníků bereme z uzlů OSM `public_transport=platform` na straně cestujících, nikoli z `stop_position` ve vozovce. Vlastní linka 9, její zastavovací parametry a příběhová „Zastávka u Jednadvacítky“ mají beze změny stejné herní vazby. Náměstí Práce je skutečná dvojice zastávek; nepleteme ji s příběhovou zastávkou.

| Název | Zdroj DSZO | Co model vyjadřuje |
|---|---|---|
| Náměstí Práce | [pasport 57](https://www.dszo.cz/komunikace/?page=zastavky&pasport=57), [linka 6](https://www.dszo.cz/jizdni-rady/?linka=6&typ=trolejbus) | Třída Tomáše Bati u 21 a protější nástupní prostor na Štefánikově. Ponechána dvě velká krytí z výchozí hry; doplněn široký označník a úzký sloupek na skutečných stranách. |
| Náměstí Míru | [pasport 56](https://www.dszo.cz/komunikace/?page=zastavky&pasport=56) | Jedno nástupiště na třídě Tomáše Bati; zůstává dříve vyrobená střecha a její přesný herní průchod u Tržnice. |
| U Zámku | [pasport 112](https://www.dszo.cz/komunikace/?page=zastavky&pasport=112), [městský manuál](https://www.zlin.eu/file/6603d548cafe496f562830c3#page=3) | Dva široké modré označníky na Gahurově a lehké otevřené přístřešky různé délky. Menší sousední krytí na západě není další zastávkou s vlastním označníkem. |
| Čepkov | [pasport 24](https://www.dszo.cz/komunikace/?page=zastavky&pasport=24) | Nástupiště od sebe nejsou jen naproti přes silnici; jsou výrazně posunutá podél ohybu. Široké modré označníky, samostatné rámové krytí podle půdorysů. |
| Pod Babou | [pasport 73 (fotky 12/2025)](https://www.dszo.cz/komunikace/?page=zastavky&pasport=73) | Dva úzké označníky, plochá pozinkovaná hrana, prosklené zadní stěny se svislými značkami a otevřený přístup z obou nástupišť. Na západě je poloha střechy odhadnutá od označníku z fotografií; OSM tam nemá samostatný polygon střechy. |
| Družstevní | [pasport 16](https://www.dszo.cz/komunikace/?page=zastavky&pasport=16) | Střecha, rám a lavice jen u (1); (2) má široký označník a koš, ne přístřešek. Ponechána poloha uzlu OSM z průzkumu; GPS pasportu (2) je o cca 28 m zpět podél téhož okraje komunikace. |
| Slunečná | [pasport 93](https://www.dszo.cz/komunikace/?page=zastavky&pasport=93) | Dvě nepřehlédnutelné dlouhé střechy odlišné délky na skutečných stranách. Jejich podepření a materiály jsou vlastní model, ne kopie stavby ani rekonstrukcí/graffiti města. |

[DSZO linka 9](https://www.dszo.cz/jr/bank2/trolejbusy/09b.pdf?d=1795686979) a [síť od 13. 12. 2026](https://www.dszo.cz/wp-content/uploads/2026/11/Schema_DSZO-bez-Zar%C3%A1m%C3%AD.pdf) potvrzují jména a řazení, ne rozměry. [Detail přestupů v centru](https://www.dszo.cz/wp-content/uploads/2026/11/DSZO-Nam%C4%9Bst%C3%AD-Pr%C3%A1ce.pdf) odděluje „horní“ a „spodní“ Náměstí Práce. Pasportní fotky jsou u některých zastávek historické; proto slouží jako typová reference, ne důkaz dnešního odstínu, reklam, mobiliáře na centimetr nebo definitivního stavu chystaných staveb. Obrázky, loga, reklamy, personální údaje ani jízdní řády v klientu nejsou.

## Souřadnice, půdorysy a licence

[CSV](transit-platforms.csv) má 13 OSM uzlů a nejbližší body jejich sousedních silničních os v herní projekci. Odečteno z výřezu [1](https://api.openstreetmap.org/api/0.6/map?bbox=17.648,49.224,17.665,49.237) a původního výřezu [centra](Centre.md), ověření 13. 12. 2026. Data © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), odvozená databáze [ODbL 1.0](https://opendatacommons.org/licenses/odbl/1-0/). Výšky navazují na stávající terén © ČÚZK, [DMR 5G](https://ags.cuzk.gov.cz/arcgis2/rest/services/dmr5g/ImageServer), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/).

Nahrazené střechy vycházejí z obdélníkového obalu OSM cest: **U Zámku** 1220000546–48; **Čepkov** 1220000549–51; **Pod Babou východ** 1220000554; **Družstevní (1)** 1220000555; **Slunečná** 1220000556–57. Nových je 11 povětrnostních/střešních objemů; tři centrální původní konstrukce zůstávají. Rozměry jsou odvozené ze zdrojového mapového obrysu, výška a rám jsou ručně laděné. Oprava k jemnější síti hry: pouze tam, kde stojka jinak stojí na asfaltu nebo v jiném objektu, smí označník ustoupit kolmo dozadu. Směr po silnici ani nástupní hranu neposouváme. Doprava se nadále řídí stávajícími trasami a jízdními pruhy.

## Ověření

```sh
python3 Data/Survey/check-transit.py
./build.command
./check.command zastavky 1440 833 -transitCheck -atmoTime 12:40 -atmoWeather dry -atmoWet 0 -batchmode
./check.command svahy 1280 720 -svahy -batchmode
```

První kontrola nezávisle přepočte projekci a stranu silničního koridoru z CSV. Druhá navíc kontroluje skutečně umístěné sloupky, přístup podél vozovky, unikátní střešní objekty, průhled při vstupu pod střechu a statické kolize 94 stávajících tras. Hratelný úsek končí za Slunečnou, nikoli až na Budovatelské nebo Středové.

## Pěší napojení

Nástupní plochy jsou součástí sítě chodníků, ne další vrstvou asfaltu. Jejich orientace vychází z nástupní hrany a polohy označníku; zpevnění pod střechami navazuje na obrysy z OSM. Nejde o zaměření přesné obvodové dlažby. Přístřešky otevřené po stranách ponechávají v mapě průchozí chodník. Poloha označníků ani šířka jízdních pruhů se tím nemění.

Po přepočtu podkladů spusťte `python3 Data/Survey/check-joins.py`. Kontroluje skutečnou síť trojúhelníků od obrubníku k místu nástupu po 50 cm, návaznost na chodník a kontrolní body v ponechaných trávnících. Průchod a průhlednost střech ověřuje až nativní test výše.
