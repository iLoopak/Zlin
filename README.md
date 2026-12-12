# Zlín · pod jednadvacítkou

**Spuštění na Macu** — otevři [Build/Zlin-Rain.app](Build/Zlin-Rain.app). Pokud ještě běží původní Zlin.app, použij [Hrat.command](Hrat.command) pro samostatné okno nové verze. Aplikace běží lokálně bez sítě a bez Unity Hubu. Vznikla v Unity 6000.3.29f1 s URP 17.3.0 pro macOS. Podpis je lokální, aplikace není notarizovaná pro distribuci.

| Na nohou | V autě |
| --- | --- |
| WASD pohyb podle obrazovky | W plyn, S brzdění a zpátečka |
| Shift běh | A / D zatáčení, mezerník ruční brzda |
| E nastoupit, vzít rozvoz u pultu, předat balík | E vystoupit po zastavení |
| P pauza a hlasitost zvuku | P pauza a hlasitost zvuku |
| Esc ukončit (v pauze ji zavře) | Esc ukončit |

**Kamera** — drž pravé tlačítko a táhni myší vodorovně, případně drž šipku vlevo nebo vpravo. Kolečko mění přiblížení. R plynule vrátí původní úhel i vzdálenost. Pěší pohyb se otáčí s pohledem, řízení auta zůstává vztažené k vozu. Mapka drží původní orientaci čtvrti. H přepíná nápovědu, která se na začátku ukáže na pár sekund.

Od kavárny jdi doleva a dolů k červenému crossoveru. Vyjeď ze stání, zatoč vlevo do uličky mezi auty a na jejím konci doprava k třídě Tomáše Bati. Po třídě jeď doprava směrem k Atlasu. Další pravé odbočení vede zpátky na parkoviště. Bílá šipka je hráč, zlatý bod kavárna a červený bod auto. Vstup do Ranní je otevřený, projdi mezi dveřmi. Pokud není místo na vystoupení, popojeď.

## Poslední rozvoz • mise, Pozornost a zvuk

**Mise** — v Ranní dojdi k pultu a stiskni E. Barista ti dá balík pro vrátného budovy 12 na J. A. Bati. Nasedni do jednoho ze dvou služebních aut Ranní se světelnou cedulí na střeše, tyrkysově na mapce. Kompakt je hbitý a ostře zatáčí. Kombi je stabilnější, pomaleji zrychluje a víc se klouže. Na J. A. Bati zaparkuj na volném místě přímo před vchodem do budovy 12, vystup a dones balík vrátnému ve dveřích. Cíl ukazuje značka nad scénou a mapka. Když je mimo obraz, ukazuje k němu šipka na okraji.

Čas je jen bonus, mise kvůli němu nikdy neskončí. Výsledek hodnotí zvlášť čas doručení a stav vozu. Pod 48 s jsou tři hvězdy, pod 75 s dvě. Stav vozu se ukáže vpravo dole po nárazu nebo poškození. Když auto skončí na odpis, dones balík pěšky. Na výsledkové obrazovce R spustí rozvoz znovu od pultu s opravenými auty, E vrátí volnou jízdu. Před misí i po ní se dá volně chodit a jezdit. Mise jde zrušit nebo začít znovu v pauze.

**Pozornost** — smyšlené dvoustupňové měřítko vlevo nahoře. Roste při bezohledných nárazech do provozu, chodců a s menší vahou do zaparkovaných aut. Na prvním stupni si tě někdo všimne. Na druhém přijede v běžném provozu nejbližší ulicí hlídka, projede kolem a jednou krátce houkne. Pronásledování, zbraně ani zatýkání ve hře nejsou. Klidná jízda pod 45 km/h nebo chůze měřítko po 12 a 8 sekundách sníží. Hlídka pak odjede z mapy.

**Řízení** — kompakt, kombi a crossover mají vlastní nastavení akcelerace, přilnavosti, ruční brzdy, citlivosti řízení, odolnosti a motoru. Hodnoty jsou v inspektoru komponenty District pod nadpisem Řízení. Lze je měnit i za běhu v editoru. Nárazy počítají relativní rychlost vůči jedoucím autům a odráží vůz podle normály kontaktu. Doprovází je zvuk, chvění kamery a poškození. Pod 45 % stavu se z kapoty kouří.

**Zvuk** — všechny zvuky i hudba se syntetizují při startu na pozadí z kódu ve složce [Audio](District/Assets/Scripts/Audio). Nejsou to nahrávky ani vzorky. [Seznam vrstev, postup, licence a co nahradit](Audio.md). Rádio hraje jen v autě a při nástupu i výstupu se plynule zesílí a ztiší. Znělka mise ho ztiší. Mezi ulicí a kavárnou přechází hluk ulice do tlumeného pozadí místnosti. V pauze jsou samostatné posuvníky Celkem, Hudba, Efekty a Prostředí. Nastavení se ukládá.

[Kontrola mise](Checks/Mission) · `./mission.command mission` přehraje v buildu celou misi třikrát. Druhý průchod jede kompaktem, třetí končí rozbitým kombi a doručením pěšky. Pak test vyzkouší volnou jízdu, Pozornost a hlídku. Vypíše MISSION PASS. Třetí argument `-record` uloží snímky a zvuk pro video.

## Aktualizovaný blok a cesta k centru

[Posuvné srovnání, ortofoto a pohledy na 21](Checks/Survey/index.html) · [Před a po](Checks/Survey/comparison.png) · [Souřadnice, zdroje, licence a odhady](Data/Survey/README.md)

K původním 238 × 167 metrům přibylo na východě 86 metrů. Pěšky to vezmi průchodem vedle kavárny na J. A. Bati a přes Dvacátou k budově 12. Podél hlavní třídy dojdeš k rozvětvení u Březnické. Trasa kolem mrakodrapu je pěší. Auto může projet skutečnými vjezdy na parkoviště, původní vymyšlené průjezdy zmizely.

V [macOS buildu](Build/Zlin-Rain.app) proběhl [test celé trasy](Checks/survey-route/player.log) a [zkouška postavy](Checks/survey-cast/player.log). Automat ovládá běžnou simulaci přes vstupy, bez přesouvání postavy. Ověřuje nástup, jízdu, zabrzdění, výstup, dva průchody kavárnou, pěší okruh přes J. A. Bati, Dvacátou a vyhlídku u 21, otočení kamery a návrat. Kontrola tras po 25 cm zohledňuje šířku, nemusí zachytit všechna vybočení karoserie. Všech 46 účastníků se posunulo přes 5 metrů. [Časování](Checks/survey-realtime/intervals-ms.txt) v 1280 × 720 na Apple M2 za úvodní úsek po první návrat z kavárny má medián 16,68 ms a 95. percentil 17,57 ms.

## Postavy • archiv z předchozí verze mapy

[Galerie před a po](Checks/People.html) · [Video z chůze a sprintu](Checks/locomotion.mp4) · [Postavy pod neutrálním světlem](Checks/people-lineup/lineup.png)

Hráče poznáš podle okrové bundy, složené kapuce a brašny přes rameno. Čtyři varianty chodců, obsluha a sedící hosté používají společnou kostru. [Zdrojové skripty, licence, výsledky a omezení](Characters.md) zahrnují i postup pro opakování kontroly.

## Projekt a kontrola

- Otevři v Unity složku District a scénu [Zlin.unity](District/Assets/Scenes/Zlin.unity). Město vzniká při spuštění ze skriptů v [Assets/Scripts](District/Assets/Scripts). Samostatný build spustíš přímo z Finderu.
- Se zdejším editorem a Unity CLI vytvoří nový build `./build.command`. Při zavřeném editoru trvá sestavení obvykle déle než spuštění hry.
- `./check.command avenue 1440 833` nebo `./check.command compact 1024 640` spouští kontrolní jízdu ve skutečném desktopovém buildu. Výstupy patří do složky Checks s názvem běhu. Čtvrtý argument `-fast` zapíná zrychlenou simulaci. Běžné spuštění přes Hrat.command žádný test nespouští.
- `./check.command catalogue 1440 833 -fleet` vykreslí samostatnou kontrolní plochu v Unity. Slouží pouze k porovnání modelů za neutrálního světla. Ve městě jsou všechna tato vozidla použita přímo.

## Vozidla a výtvarné úpravy

Čtyři auta projíždějí po třídě, další tři po J. A. Bati. Šest typů karoserií se střídá také na parkovištích. U kavárny je k řízení červený crossover. Po třídě Tomáše Bati jedou také pevný 26Tr a kloubový 27Tr se samostatně vedenými sběrači. [Fotografické předlohy, modely a licence](References.md) jsou u projektu.

Zasunuté okenní pásy, vystupující ostění, římsy a markýzy jsou součástí 3D geometrie. Při přiblížení k Ranní se odkryje celý její strop. U vysokých uzavřených budov se pohled shora narovná. Mokrý asfalt používá prostorovou masku vody a směrové odlesky. Simulace nepočítá zrcadlový obraz celé scény.

## Kontrola předchozí úpravy města a vozidel

[Porovnání před a po v prohlížeči](Checks/Review/index.html) • [Snímky, postup a časy snímků](Checks/Review/Verification.md)

V desktopové aplikaci proběhly v reálném čase oba celé testy v okně 1440 × 833 a 1024 × 640. Skript ověřil jízdu okolo bloku, parkování, výstup, dva průchody kavárnou, přecházení ulice, pěší okruh a otáčení kamery. V obou bězích se všech 44 pohyblivých účastníků posunulo přes 5 metrů. Kontrola středu trasy s rezervou pro šířku po 25 cm nenašla střet s pevnou překážkou. Neprověřuje všechny krajní polohy zrcátek a karoserií ani libovolné způsoby zablokování provozu.

Zkontroloval jsem záběry z obou rozlišení, provoz a rozmístění dveří a náprav. Při běžném spuštění přes Hrat.command jsem vyzkoušel otáčení šipkou, posun kolečkem, pohyb po otočení, R, H a vstup do kavárny. Tažení se stisknutým pravým tlačítkem nebylo možné přímo nasimulovat. Na zachycených záběrech není původní tečkovaná díra ve střeše. Jemné chvění detailů mezi jednotlivými snímky nelze vyloučit. Medián zůstal na 16,67 ms, v obou nových bězích se na začátku chůze objevil krátký zásek.

## Původ a omezení

© [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL 1.0. [Zdroj, souřadnice, hranice výřezu a úpravy](Data/README.md) a [původní XML](Data/Zlin.osm.gz). Hlavní vzdálenosti jsou v metrech 1:1, osy jsou pootočené podle areálu. © ČÚZK, Ortofoto ČR a výškopis, CC BY 4.0. [Podrobné podklady a výjimky](Data/Survey/README.md). Podnik Ranní a jeho vstup jsou smyšlené. Značení ani provoz neodpovídají reálným předpisům.

Výtvarným podkladem je dodaný koncept. Modely, animace, materiály a syntetické zvuky vznikají lokálně z kódu. Hra používá vestavěné písmo a vykreslování Unity. Prototyp má pevné trasy, arkádové řízení a stylizované odlesky. Provoz před překážkou čeká, neplánuje objížďku. Řídit lze červený crossover a dvě služební auta Ranní. Přístupná je jen kavárna, k vrátnému budovy 12 se dojde jen ke dveřím.

### Technické poznámky

Unity CLI 1.0.1 sloužilo pro vytvoření projektu a lokální batch build. Konzultované podklady Unity CLI byly SKILL.md, editors-install.md, diagnostics-maintenance.md, common-workflows.md, projects-templates.md, auth-license-cloud.md a build-run-test.md. Kontrola dostupnosti aktualizací ohlásila novější verzi 1.3.0. CLI jsem neaktualizoval. Pro samotné hraní není potřeba.
