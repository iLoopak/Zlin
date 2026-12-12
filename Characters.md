# Lidé pod jednadvacítkou

Archiv předchozí verze. Cesty v Checks označují místní pracovní záznamy, v repozitáři jsou jen vybrané aktuální výstupy.

Porovnání před a po (`Checks/People.html`) · Pohyb ve hře (`Checks/locomotion.mp4`) · Neutrální světlo (`Checks/people-lineup/lineup.png`) · Záda a vybavení (`Checks/people-lineup/back.png`)

## Obsazení

Ve městě jsou všechny postavy ze sestavy. Zleva stojí hráč v okrové bundě se složenou kapucí, žena v dlouhém kabátě se šálou, chodec s batohem a čepicí, muž s plochou čepicí a dvouřadým kabátem a obsluha v zástěře. Vedle dvou sedících hostů je chodkyně s deštníkem. Třetí host v kavárně používá variantu muže s plochou čepicí. Na ulici se kombinují čtyři střihy, různé výšky, šířky postavy a palety. Kontrolní plocha používá stejné generátory i židle jako hra.

## Úpravy modelů

- [People.cs](District/Assets/Scripts/People.cs) sestavuje společnou kostru, bundu, obličej, ruce a boty. Jednotka je metr, základní výška je přibližně 1,81 m. Kořen je na zemi a místní +Z míří dopředu.
- [Actors.cs](District/Assets/Scripts/Actors.cs) určuje střihy a vrstvy oděvů, vlasy a doplňky. Deštník sleduje ruku a drží svislou osu.
- [Steps.cs](District/Assets/Scripts/Steps.cs) převádí skutečně uraženou vzdálenost na fázi kroku. Řeší úhel kolene podle cíle kotníku, zvedání boty, protisměrný pohyb paží, náklon v zatáčkách a přechod do klidu. Chodci mají různé počáteční fáze, délku kroku a dechový rytmus.
- [Seating.cs](District/Assets/Scripts/Seating.cs) umísťuje pánev k sedáku a ohýbá kolena i lokty. [Dusk.shader](District/Assets/Resources/Dusk.shader) využívá sdílený materiál města pro matnou látku, kůži a pleť. Pod tělem a botami jsou kontaktní stíny.
- Modely, střihy i pohyby vznikají lokálně z uvedeného C# kódu. Žádné převzaté modely, textury ani pohybové klipy nepřibyly. Původní [licence a zdroje](References.md) včetně dat © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright) platí dál. FFmpeg slouží pouze k vytvoření ukázkového MP4 a není součástí hry.

## Jak kontrolu zopakovat

Příkazy se spouštějí v kořeni projektu. Vyžadují sestavenou macOS aplikaci.

| Příkaz | Výstup |
|---|---|
| `./check.command people-after 1440 833 -castCheck` | Kontrolní snímky (`Checks/people-after/`) ze stejné trasy jako původní záběry (`Checks/people-before/`). |
| `./check.command people-lineup 1440 540 -lineup` | Sestava zepředu, zezadu a dva detaily. |
| `./check.command people-route 1440 833` | Kontrola celého okruhu (`Checks/people-route/player.log`) v reálném čase včetně auta, dvou návštěv kavárny a chodníků. |
| `./capture-cast.command` | Němá ukázka z herní kamery. Skript uloží 320 snímků do Checks/people-frames a pomocí místního FFmpegu je spojí do MP4 při 30 snímcích/s. Počítej s přibližně 500 MB pro pracovní snímky. |

[CastCheck.cs](District/Assets/Scripts/CastCheck.cs) simuluje tři běžné kroky po 1/90 s na snímek. Na začátku používá výchozí kameru, před vstupem přiblíží na existující maximum a na ulici pohled vrátí. Nemění polohu hráče ani kolize. Při srovnání protokolů se v devíti bodech shodovaly pozice, rychlosti, směr i stav uvnitř a venku. Běžná chůze dosáhla 3,35 m/s, sprint 6,4 m/s, po zastavení 0 m/s. Na snímcích jsem prohlédl otáčení, pohyb paží a bot, sezení u stolů, obsluhu a chodce pod lampami.

V desktopovém buildu 1440 × 833 prošla řízená zkouška nástupu, okruhu, parkování, výstupu, dvojího vstupu do kavárny a pěšího návratu. Všech 44 účastníků provozu urazilo alespoň pět metrů. Kontrola středů tras po 25 cm s rezervou pro šířku nenašla kontakt s pevnou překážkou. Časy snímků (`Checks/people-route/intervals-ms.txt`) za první část okruhu na Apple M2 měly medián 16,67 ms a 95. percentil 17,21 ms. Přetrvávají ojedinělé záseky, tři vzorky byly delší než 25 ms a nejdelší měl 149,69 ms.

## Meze

Kostra používá tvarované pohyblivé díly bez simulace látky a bez trvalého ukotvení nohy k terénu. Při prudkém obratu nebo na obrubníku může bota krátce sklouznout. Lem dlouhého kabátu, popruhy a lokty mohou při pohybu místy projít sousedním dílem. Deštník nepřidává kolizi. Při nejbližším pohledu na vchod na okamžik zakryje část postavy původní markýza. Nástup a výstup z auta je jako dřív okamžitý.
