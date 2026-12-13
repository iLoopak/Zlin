# Lidé pod jednadvacítkou

## Bílý kůň · obrazový klíč k Ranní a Odvozu

[Osm ilustrací proti modelům](Checks/Visuals/Obsazeni.jpg) · [Vojta zezadu, za běhu a z herní výšky](Checks/Visuals/Vojta.jpg) · [Postavy a jejich historie](Narrative/04-Cast.md)

![Portréty vlevo, 3D modely vpravo a osm siluet](Checks/Visuals/Obsazeni.jpg)

**Tři vzdálenosti.** Z chodníku musí stačit obrys a jedna světlá nebo barevná plocha. U dveří má fungovat střih, účes a postoj. Až v portrétu přichází na řadu výraz, věk a detaily obličeje. Silueta musí obstát i zezadu, bez jmenovky a bez barevného svitu.

**Vojta Zapletal.** Bývalý jezdec rally teď vozí zásilky. Přes pravé rameno se mu stáčí světlá látková zatáčka z rozpisu: *vracák*. Je na přední i zadní straně prošitého petrolejového popruhu, ne na brašně. Ta zůstává u beder, asi 28 × 21 cm, na papírový notes. Kapuce se pod popruhem skládá. Obnošené okrové plátno, tmavý denim, hnědé boty. Krátká rozcuchaná pěšinka, těžší obočí, šedomodré oči a strniště; spíš unavený než hrozivý.

| Jméno | Z dálky | Zblízka |
| --- | --- | --- |
| Žanka | Vysoký měděný drdol, světlá zástěra přes tmavou košili | Tužka ve vlasech, pihy, pohled stranou a jeden koutek nahoře |
| Jindra | Námořnická čepice a široká ramena v modré bundě | Šedý knír, přimhouřené oči, brýle na šňůrce |
| Patrik | Vysoká postava, rezavá kapuce nad zelenou vestou | Hranaté obroučky, pramen do čela, zvednuté vnitřní konce obočí |
| Dagmar | Hladká stříbrná linie vlasů, dlouhý velbloudí kabát | Zvednutá brada, žebrovaný rolák, rukavice |
| Vlasta | Oblak světlých kudrn, vínový kabát | Kulaté brýle, vzorovaný šátek, světlá mašle na levé klopě |
| Bařina | Široké sako a vínová kravata | Sčesané vlasy, růžové tváře a společenský úsměv |
| Hradil | Hranatá hlava, krátký šedý sestřih a černý stoják | Neutrální ústa, úzké oči, zip až k bradě |

**Dialog.** Pevnou předlohou je [atlas](District/Assets/Resources/BilyKunCast.png) osmi původních fiktivních portrétů, vytvořených generováním obrazu pro tuto hru. Vždy ramena a obličej, šikmé světlo, matný povrch a v pozadí tmavé průmyslové okno. [CastDialogue.cs](District/Assets/Scripts/CastDialogue.cs) čte atlas po řádcích zleva nahoře. „ŽANKA · TELEFON“ i „ŽANKA / HLASOVKA“ používají tutéž tvář. Cizí jméno, rekvizita nebo nedostupný atlas dostane jen kresbu okna. Pod šířkou 926 má přednost text. Neodhalovat identitu dřív, než ji zná hráč.

**Modely.** [Vojta](District/Assets/Scripts/Vojta.cs) a jeho [bunda](District/Assets/Scripts/VojtaShell.cs), [ostatní tváře](District/Assets/Scripts/CastHeads.cs), [střihy, brašna a obsazení](District/Assets/Scripts/CastTailor.cs) používají stejnou kostru jako chodci. [CastMesh](District/Assets/Scripts/CastMesh.cs) pracuje v milimetrech a při stavbě ukládá pozice v metrech. Barva je ve vrcholech. Ilustrace se nepromítá na geometrii. Hlava se natáčí s kostrou, mimika není animovaná. Nenasazovat detailní modely jako náhodný dav. Samotná dostupnost modelu také není pokyn přidat jeho postavu na ulici.

**Ověření.** Oba listy nahoře jsou studiové rendery geometrie z C# v Blenderu, nikoli snímky z Unity. Po sestavení macOS verze spusť `./check.command people-lineup 1440 540 -lineup`. V `Checks/people-lineup` porovnej `principals.png` a `principals-back.png` s předlohou, `vojta.png` s detailem obličeje a `lineup.png`, `back.png`, `courier.png`, `seating.png` s chodci a interiérem. Zkontroluj okraje ramen, oba konce popruhu a při běhu mezeru mezi rukou a brašnou. V reálné scéně zvlášť projdi střídání řečníků, anonymní text a zúžení okna.

---

## Archiv předchozí verze

Cesty v Checks označují místní pracovní záznamy, v repozitáři jsou jen vybrané aktuální výstupy.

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

### Vojta: nový střih

Při běžném spuštění hry dostane Vojta nový model. Pro srovnání nebo návrat k původnímu vzhledu spusť po buildu z kořene projektu:

```sh
open -n ./Build/Zlin-Rain.app --args -vojta-legacy
```

Dřívější `-vojta-fit` dál odpovídá novému modelu. Pokud zadáš oba přepínače, má přednost `-vojta-legacy`. Volba vzhledu nemění uloženou hru.

[Střih a brašna](District/Assets/Scripts/VojtaAtelier.cs) vycházejí z téže kostry. Prošitý polstrovaný popruh drží světlý vracák z obou stran. V podpaží a v ohybu lokte je měkký překryv. [Denim, boty a prsty](District/Assets/Scripts/VojtaStride.cs) nemění opěrné body chodidel. Vojtova [hlava](District/Assets/Scripts/Vojta.cs) má variantu s tvarovaným boltcem bez přilepených obloučků a s vlasovým podkladem odvozeným z lebky. Žádné externí modely ani další materiály.

Srovnání po novém sestavení (vždy tentýž úhel a rozlišení v páru):

```sh
./check.command fit-base 1440 833 -lineup -vojta-legacy -batchmode
./check.command fit-detail 1440 833 -lineup -batchmode
./check.command fit-street 1440 833 -lineup -street-cast -batchmode
./check.command fit-walk-base 1440 833 -castCheck -atmoTime 12:40 -atmoWeather dry -atmoWet 0 -vojta-legacy -batchmode
./check.command fit-walk 1440 833 -castCheck -atmoTime 12:40 -atmoWeather dry -atmoWet 0 -batchmode
```

Ve `vojta.png` porovnat spánek, linii vlasů, výraz a dosednutí popruhu na rameno. Ve `spawn.png` a `run.png` hodnotit čitelnost světlé zatáčky a pohyb prstů podél brašny, ne obličej. Ve `principals-back.png` zkontrolovat lem kapuce a měřítko brašny. `-street-cast` vynutí herní geometrii i pod studiovou kamerou.
