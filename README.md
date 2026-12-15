# Zlín · pod jednadvacítkou

Hratelný výřez Zlína od Atlasu a budovy 21 přes Desátou k náměstí Práce, Tržnici a Obchodnímu domu. Unity 6000.3.29f1, URP 17.3.0, macOS Apple Silicon.

[Příběh a postavy](Narrative/README.md) · [Detaily města z Blenderu](Data/CornerKit/README.md) · [Kontrola ve hře](Checks/Visuals/Atlas.md) · [Starší měření](Checks/Visuals/README.md)

Zdrojová verze neobsahuje všechny novější snímky a videa. Původní záznamy zůstaly na Macu; jde o kontroly samostatných větví, nikoli o důkaz ověření této integrace.

Pouliční osvětlení se zapíná podle výšky slunce. Ve hře je 55 nižších lamp pro chodce a 72 silničních svítidel, z toho 11 na trolejových stožárech. Čtrnáct pozic pochází z místního výřezu OSM. Ostatní polohy a typy svítidel jsou výtvarné odhady. [Modely a umístění](District/Assets/Scripts/StreetFixtures.cs) využívají stávající světelnou mapu a materiály města. Starší záznam jízdy a profil výkonu zachycují verzi před doplněním lamp.

[Starší galerie rozšíření](Checks/Extension/index.html) · [Porovnání s ortofotem](Checks/Extension/comparison.jpg) · [Přechod bývalého okraje, 6 s](Checks/Extension/crossing.mp4) · [Zdroje, přesnost a opakování testů](Data/Survey/Prace.md)

**Spuštění po stažení zdrojů** — otevři složku District v Unity, načti scénu [Zlin.unity](District/Assets/Scenes/Zlin.unity) a spusť Play. Pro samostatnou aplikaci na Macu použij v editoru District → Build Mac nebo při zavřeném editoru a nainstalovaném Unity CLI spusť `./build.command`. Poté otevři [Hrat.command](Hrat.command). Hotová aplikace v `Build/Zlin-Rain.app` běží offline. Build a lokální cache se na GitHub neukládají. Aplikace je lokálně podepsaná, bez notarizace.

| Na nohou | V autě |
| --- | --- |
| WASD pohyb podle obrazovky | W plyn, S brzdění a zpátečka |
| Shift běh | A / D zatáčení, mezerník ruční brzda |
| E nastoupit, vzít rozvoz u pultu, předat balík | E vystoupit po zastavení |
| F u pultu: Ranní · G: Odvoz | M městský plán |
| P / Esc pauza a nastavení | P / Esc pauza a nastavení |
| Esc zpět v menu nebo na mapě | Esc zpět v menu nebo na mapě |

**SVIT** má Vojta od začátku v pouzdře. Pěšky venku mimo mise ho klávesou **V** vytáhneš a dalším stiskem zase schováš. Při vstupu do auta či budovy, spuštění mise, otevření mapy nebo pauze ho schová sám. Jde o světelnou pistoli: mimo samostatnou hru na terče (**K**) je jen rekvizitou. Po načtení hry zůstane v pouzdře.

## Noční dispečink
Po spuštění stiskni libovolnou klávesu nebo klikni. Menu u živého pohledu na Jednadvacítku ovládáš myší, šipkami, W/S nebo tabulátorem; Enter potvrdí a Esc se vrací. **P / Esc** zastaví rozehranou hru, **Pokračovat ve hře** ji pustí. Z hlavního menu **Pokračovat** otevírá nejnovější platný záznam, **Načíst hru** nabízí všechny tři. **Nastavení** má čtyři nezávislé hlasitosti, režim okna/celé plochy, chvění kamery a přehled ovládání. Volby se ukládají lokálně; režim okna se uplatní v samostatné aplikaci.

Pokud se pěší kamera při vzdáleném ovládání netočí, spusť stejný build s argumentem `-remoteMouse` (na Macu `open -n "/cesta/Zlin-Rain.app" --args -remoteMouse`). V tomto režimu kurzor zůstává volný a rozhled ovládáš přetažením pravým tlačítkem uvnitř okna. I bez myši fungují **← / →** a **R** vrátí kameru za Vojtu.

**Uložení** je ruční. V pauze vyber **Uložit hru**, stojíš-li venku na volném místě, pěšky, bez rozpracované mise, okruhu, terčů nebo policejní pozornosti. Zapisuje se poloha, natočení, hodina dne a dohraný výsledek Ranní včetně rozhodnutí o obálce a nalezených stop. Nezapisují se vozidla, počasí, rozehrané rozhovory, časy misí ani pohyb provozu. Razítka a osobní rekordy pasu zůstávají uložené zvlášť. Načtení z pauzy po potvrzení otevře čistou scénu. Když uložené místo blokuje terén nebo provoz, objevíš se u Ranní; soubor se tím nezmění.

Záznamy jsou v uživatelské složce perzistence Unity pod `Dispecink/smena-{1,2,3}.zls`. Obsah je verzovaný, omezený a kontrolovaný otiskem. Nelze načíst poškozený nebo nekompatibilní slot, ostatní fungují dál. Každé přepsání vyžaduje potvrzení, zachovává přesné původní bajty v samostatném `.bak` a zapisuje atomicky. Nová hra ani odchod do menu sloty nemažou.

`./check.command dispecink 1440 833 -fast -shellCheck` projde studený start, výběr, nastavení, pauzu, uložení, poškozený slot a skutečné načtení scény. Zaznamená snímky rozhraní v běžném okně a vypíše `SHELL PASS`; interní test má vlastní adresář a nemění skutečná uložení ani nastavení. Batch bez okna zachytí jen kameru. `dotnet run --project Tools/DispatchLab` ověří formát, bezpečné přepsání a příběhovou paměť bez Unity.

**Kamera** — drž pravé tlačítko a táhni myší vodorovně, případně drž šipku vlevo nebo vpravo. Kolečko mění přiblížení. R plynule vrátí původní úhel i vzdálenost. Pěší pohyb se otáčí s pohledem, řízení auta zůstává vztažené k vozu. Při přiblížení se kamera sklopí blíž k ulici. Mapka drží orientaci čtvrti, zlatá šipka v pravém horním rohu ukazuje zeměpisný sever. **M** otevře městský plán, **H** přepíná nápovědu a **F9** skryje nebo ukáže celé rozhraní. Při prohlížení mapy provoz pokračuje.

Hra začíná po dešti za soumraku, čas a přeháňky se mění. Rychlou zkoušku konkrétního světla umožňují parametry aplikace. Například `open -n Build/Zlin-Rain.app --args -atmoTime 23 -atmoWeather rain -atmoWet 1 -atmoPause` spustí noční déšť a zastaví posun hodin. Pro suché poledne použij `-atmoTime 12 -atmoWeather dry -atmoWet 0 -atmoPause`.

**Rozšíření mapy** — bez přepínačů jsou otevřené dvě obytné ulice pod Slunečnou, pěší spojky u Čepkova, severní cíp Sadu Svobody i Sportovní. Výletní má doplněnou část štěrkové stezky a Gahurův prospekt zapuštěný chodník. Na Obchodním domě jsou nové fasády a zahrádky; dál jsou osazené Kongresové centrum, U13 a vstup knihovny v budově 15. Vršava používá původní trasu se dvěma novými modely vegetace.

Pro porovnání vrací `-classicMap` první tři výřezy; zvlášť fungují `-sportovniBase`, `-prospektOriginal`, `-vyletniOriginal`, `-departmentOriginal`, `-vrsavaFloraOriginal` a `-dagmar-original`.

**Volitelný test výhledu na Jižních Svazích:** `-skyline` zapne při pěším pohledu na jih pouze vzdálené pozadí; mapa se nezvětšuje. [Rozsah a ověření](Data/Skyline/README.md).

Od kavárny jdi doleva a dolů k červenému crossoveru. Vyjeď ze stání, zatoč vlevo do uličky mezi auty a na jejím konci doprava k třídě Tomáše Bati. Po třídě jeď doprava směrem k Atlasu. Další pravé odbočení vede zpátky na parkoviště. Bílá šipka je hráč, zlatý bod kavárna a červený bod auto. Vstup do Ranní je otevřený, projdi mezi dveřmi. Pokud není místo na vystoupení, popojeď.

## Bílý kůň • kam za příběhem?

Ve volné jízdě otevři **M**. Karta **Stopy příběhu** ukáže, kde rozehrát další kapitolu a kterou klávesu stisknout na místě. Šipky **↑ / ↓** projdou všech šest kapitol. **Enter** označí vybranou stopu a zavře mapu; stejným postupem ji odebereš. **Esc** nebo **M** zavře plán bez změny značky. Značka tě jen směruje, nic nespouští. Kapitoly můžeš hrát v libovolném pořadí. Navigace se při spuštění aktivity uvolní a neukládá se.

`./mission.command guide 1440 833 -storyGuideCheck` ověří kartu, skutečné vstupy do všech šesti kapitol a uvolnění ovládání. `GUIDE PASS` značí úspěch. Pro ověření bez okna přidej `-batchmode` (bez `-nographics`); rozhraní se zachytí jen v okenním běhu.

## Bílý kůň • první epizoda Ranní

Vejdi do kavárny Ranní a u pultu stiskni **F**. Sedm a půl sekundy dlouhý úvod přeskočíš mezerníkem nebo **E**, první zpráva počká. V 5:46 máš první úkol: donést tátovi kafe k trolejbusu číslo 6. Pokud ti ujede, zkus další zastávku nebo mu po chvíli čekání zavolej přes **F**. Pak tě čeká objednávka pro Dvacátou. Když s kávou poběžíš nebo prudce zabrzdíš, může se rozlít. Přijdeš ale jen o část spropitného.

**E** obsluhuje rozhovory a předání. **F** ti umožní přečíst recept v kavárně nebo prozkoumat tabuli u stavby. **Mezerník** přeskočí rozhovor, ale neudělá rozhodnutí za tebe. Obálku můžeš vzít (**1**) nebo odmítnout (**2**). **Backspace** vrátí hru do volné jízdy. Rozhraní uloží dohraný výsledek Ranní až v ručním uložení ve volné jízdě; samotný rozhovor ani rozehranou epizodu neukládá.

## Bílý kůň • druhá epizoda Odvoz

U stejného pultu stiskni **G**. Není nutné předtím projít Ranní. Pokud ji dohraješ, Žanka si v téže hře pamatuje, co se stalo s obálkou. Na pozvání odpověz **1 / 2**. Potom najdi Vlastu před kavárnou, převezmi klíče a nastup do jejího auta (**E**). Dvěma stisky **E** posuň sedadlo. Jeď plynule. Když Vlasta požádá o přestávku, zkus jí na chvíli zastavit.

V cíli zastav a zaparkuj (**E**). Rysku Vlastina sedadla vrátíš přes **F**, Bařinovo SUV má paměť **2** pro řidiče a **1** pro majitele. Před převzetím klíčů od Patrikova kombi si můžeš přes **F** prohlédnout program Barumky. Sleduj zrcátko a zkus si všimnout, co je na třetím autě jiné.

**G** během jízdy nebo po havárii opakuje jen aktuální jízdu. **Backspace** ukončí směnu, **E** na závěrečném účtu vrátí volnou jízdu. [Delší verze Odvozu](Narrative/08-Script-Odvoz.md) a [další kapitoly](Narrative/03-Chapters.md) popisují i místa a scény, které na současné mapě nejsou.

## Bílý kůň • Barumka

Ve volné jízdě vystup na náměstí Míru, najdi program u stánku a stiskni **B**. Na velkém plánu (**M**) je stánek označený. Pro okamžité zkoušení spusť po sestavení `open -n Build/Zlin-Rain.app --args -barumka` a zmáčkni **B**. Odvoz není podmínkou; přečtený Patrikův program přidá úvodní repliku.

**E** vezme oranžový mikrofon. Můžeš jej odnést davem k přednímu stanovišti nebo obejít stánky k zadnímu stolu. **F** u Žanky umožní krátkou dobrovolnou výměnu před předáním. U pultu stiskni **E** pro dvě fiktivní ukázkové jízdy za zavřeným oplocením. Potom porovnej **1** vysílání a **2** odposlech. Obě stopy mají titulky. **E** otevře rozhodnutí, zda Patrikovi zavolat nebo napsat. **Backspace** kdykoli ukončí vzpomínku. Po dohrání i ukončení se vrátíš do stejného místa a času; nevzniká nový save ani záznam závodu.

Vše se odehrává v živém centru, ale trať, program na hřišti, účastníci i Rádio Dřevnice jsou fikce. Hraješ z pohledu diváka, ne závodníka. [Hratelný výřez a širší scénář](Narrative/09-Barumka.md).

## Bílý kůň • Myčka

**Y** u servisního boxu mezi budovami 14 a 15 na Svitu, označeného v plánu (**M**). Přímo k boxu můžeš po sestavení přejít přes `open -n Build/Zlin-Rain.app --args -mycka`. Najdi a přines čistopis pod zelenou lampu, vyber správný list (**1–3**) a přilož dvě rysky (**A/D**). **E** ověří shodu, **F** pomůže. Pak obejdi mycí dráhu a vezmi kopii u jantarového světla. Volba prvního čtenáře změní, komu a kde list předáš i první reakci v Noční služební. Obě mise zůstávají volitelné. [Výřez a kontroly](Narrative/12-Mycka.md).

## Bílý kůň • Noční služební

Stiskni **N** u zastávky linky 6 u Jednadvacítky. Pro rychlý nástup po sestavení lze použít `open -n Build/Zlin-Rain.app --args -nocni` a pak **N**. Je to výřez pozdější kapitoly, ne podmínka předchozích epizod. Dohraná Barumka doplní úvod podle toho, jak jsi reagoval na Patrikův vzkaz.

Nastup (**E**), projdi jedoucím trolejbusem pro desky a vrať se uličkou ke kabině. Zvol, zda se zeptáš na Šťastného výšku nebo ukážeš fotku. Až vůz zastaví, potvrď u panelu **E** v barevném poli nebo svěř celý test Jindrovi (**F**). Nejde o skutečný postup obsluhy trolejbusu. U Atlasu vystup předními dveřmi, dojdi k předávacímu místu a zvol, jak chceš předat služební věci. Po dohrání pokračuješ pěšky u Atlasu. **Backspace** vrátí stejnou zastávku, odkud jsi vyjel. Žádné skutečné uložení se v rozehrané misi nemění.

## Bílý kůň • Kotelna

**L** u výdejního dvora na Svitu, označeného v plánu (**M**). Až bílá přepravka přijede k lampě, vezmi ji a dones Ivě. Po uzavření spodní uličky rozhoduje velikost další bedny, kudy projdeš. [Výřez a kontroly](Narrative/13-Kotelna.md).

## Poslední rozvoz • mise, Pozornost a zvuk

Nová hra začíná ve volné jízdě. Žádnou z misí nemusíš přijmout.

**Mise** — v Ranní dojdi k pultu a stiskni E. Barista ti dá balík pro vrátného budovy 12 na J. A. Bati. Nasedni do jednoho ze dvou služebních aut Ranní se světelnou cedulí na střeše, tyrkysově na mapce. Kompakt je hbitý a ostře zatáčí. Kombi je stabilnější, pomaleji zrychluje a víc se klouže. Na J. A. Bati zaparkuj na volném místě přímo před vchodem do budovy 12, vystup a dones balík vrátnému ve dveřích. Cíl ukazuje značka nad scénou a mapka. Když je mimo obraz, ukazuje k němu šipka na okraji.

Čas je jen bonus, mise kvůli němu nikdy neskončí. Výsledek hodnotí zvlášť čas doručení a stav vozu. Do 48 s včetně jsou tři hvězdy, do 75 s dvě. Stav vozu se ukáže vpravo dole po nárazu nebo poškození. Když auto skončí na odpis, dones balík pěšky. Na výsledkové obrazovce R spustí rozvoz znovu od pultu s opravenými auty, E vrátí volnou jízdu. Před misí i po ní se dá volně chodit a jezdit. Mise jde zrušit nebo začít znovu v pauze.

**Cizí auta ve volné jízdě** · U prázdného zaparkovaného vozu nebo u dveří řidiče běžného auta, které stojí či se jen pomalu posouvá, nabídne **E** převzetí. Druhý stisk **E** do 2,5 s ho potvrdí. Když auto popojede, odejdeš nebo řidič nemá kam vystoupit, převzetí neproběhne. Zůstane stejný vůz i jeho poškození. Vlastní, služební nebo už převzaté auto otevřeš jedním **E**. Trolejbusy, hlídky a příběhové postavy se tím nemění.

Bez svědka nepřitáhne prázdné auto pozornost. U obsazeného vozu řidič ustoupí a pozornost stoupne. Vidí-li převzetí také blízký chodec, hra naplánuje jednu hlídku se stejnou prodlevou jako u jiných incidentů.

**Pozornost** · Nárazy zvyšují pozornost postupně. Krádež rovnou spustí druhý stupeň. Vlevo nahoře běží pětisekundový odpočet do výjezdu, pak se do provozu na jedné ze dvou hlavních ulic zapojí jedna hlídka. Neobjeví se přímo u hráče, nehoní ho a nezatýká. Další incident neodloží výjezd ani nepřidá druhou hlídku. Chůze nebo jízda pod 45 km/h postupně sníží pozornost, nejdřív po 12 a pak po 8 sekundách. Při pauze nebo rozhovoru odpočet stojí.

[Kontrola civilních aut](District/Assets/Scripts/StreetCarsCheck.cs) · `./mission.command cars 1440 833 -carCheck` ověří potvrzení, nastoupení, jízdu, výstup, společný odpočet pro dvě auta, hlídku a návrat k rozvozu. Test staví chodce k vybraným vozům a dál používá běžné ovládání. Úspěch značí `MISSION PASS`.

**Řízení** — kompakt, kombi a crossover mají vlastní nastavení akcelerace, přilnavosti, ruční brzdy, citlivosti řízení, odolnosti a motoru. Hodnoty jsou v inspektoru komponenty District pod nadpisem Řízení. Lze je měnit i za běhu v editoru. Nárazy počítají relativní rychlost vůči jedoucím autům a odráží vůz podle normály kontaktu. Doprovází je zvuk, chvění kamery a poškození. Pod 45 % stavu se z kapoty kouří.

**Zvuk** — všechny zvuky i hudba se syntetizují při startu na pozadí z kódu ve složce [Audio](District/Assets/Scripts/Audio). Nejsou to nahrávky ani vzorky. [Zdroj generátoru a kontrola signálu](Tools/AudioLab/Program.cs). Rádio hraje jen v autě a při nástupu i výstupu se plynule zesílí a ztiší. Znělka mise ho ztiší. Mezi ulicí a kavárnou přechází hluk ulice do tlumeného pozadí místnosti. V pauze jsou samostatné posuvníky Celkem, Hudba, Efekty a Prostředí. Nastavení se ukládá.

[Kontrola mise](District/Assets/Scripts/MissionCheck.cs) · `./mission.command mission` přehraje v buildu celou misi třikrát. Druhý průchod jede kompaktem, třetí končí rozbitým kombi a doručením pěšky. Pak test vyzkouší volnou jízdu, Pozornost a hlídku. Po úspěšném testu vypíše MISSION PASS. Čtvrtý argument `-record` uloží snímky a zvuk pro video.

## Zlínský pas • dobrovolné okruhy

Vejdi do Ranní a zastav se u **prvního stolku hned za dveřmi**, ne u pultu. **Tab** mění trasu, **J** ji spustí. Na obou místech dojdi ke značce pěšky a stiskni **J**. Pořadí je na tobě. Šipka doporučí bližší zastávku, na mapě (**M**) vidíš obě. Pro poslední otisk se vrať ke stejnému stolku a stiskni **J**. Odtud můžeš rovnou vyrazit znovu.

Čas tě nevyřadí. Do osobních rekordů se počítají jen okruhy bez nárazu, odděleně pěšky a s využitím auta. **Backspace** nebo začátek mise okruh ukončí. Razítka z jednotlivých míst sbíráš i mimo okruh; na mapě mají vyplněný střed. Sbírka a rekordy přežijí restart hry (místní PlayerPrefs `zlin.passport.v1.*`), rozběhnutý okruh ne. Razítka a stanoviště jsou herní, ne označení skutečných služeb.

`./mission.command pas 1440 833 -passportCheck` projde kratší okruh v obou směrech a zkontroluje přechod na rozvoz. Test má vlastní prázdnou sbírku v paměti, nečte ani nemění uložené rekordy.

## Zkušební dvůr • řízení a přilnavost

`./drive.command` otevře po sestavení hry samostatný cvičný dvůr bez chodců, provozu a misí. Projeď čtyři označené branky a zastav v tyrkysovém poli. **R** tě vrátí na start, **Tab** před jízdou přepne mokrý nebo suchý povrch a **Esc** dvůr zavře. Čas se zaznamená do osobního rekordu této relace jen při čisté jízdě; pro každý povrch zvlášť. Dvůr nepoužívá uložené pozice ani nedává herní odměny.

V ulicích se řízení po uvolnění a při změně směru rychleji vrací ke středu, zatímco náběh prvního zatočení zůstává stejný. Na mokru auto o něco déle podrží výrazný smyk, ale běžný rozjezd a brzdění se nemění. Stav povrchu, brzdu a smyk ukazuje budík; mimo menu a interiéry se kamera nenápadně dívá do zatáčky. Volba pro omezení pohybu kamery tuto nápovědu vypne.

`./drive.command -driveFeelLegacy` přepne na původní ovládání pro přímé porovnání. `./drive.command -driveFeelCheck` spustí automatický A/B test pevných kroků, mokra a sucha, všech branek a kolize. Test běží samostatně bez renderingu a nemaže uloženou hru.

## Stopy po nárazu

Slabší ťuknutí na autě nezanechá stopu, významný náraz otře lak a silnější promáčkne zasažený plech nebo nárazník. Po silném nárazu do rohu zhasne konkrétní světlo; ostatní světla a stopa kolize zůstanou beze změny. Už existující ukazatel stavu a kouř pořád vycházejí ze stavu auta. Plechy se nezmění v novou překážku ani se nezmenší kolizní obrys.

Stopy patří konkrétnímu autu i po vystoupení. Na zaparkovaném autě jsou vidět hned a zůstanou i po převzetí. Oprava nebo nová směna je smaže; zkušební dvůr opraví vůz při **R**. Opakované poškození se projeví jen v místě dalšího nárazu. `./drive.command -bodyWearCheck` ověří práh oděrky, promáčknutí, oddělená světla, vlastní stav auta a návrat čisté karoserie. `./drive.command -parkedWearCheck` navíc projde skutečný náraz dvou vozů, opakování rozvozu a čisté převzetí dřív poškozeného vozu.

## Kudy na náměstí

Od kavárny projdi mezerou mezi domy na J. A. Bati. Zahni doprava k Desáté. U rohu Domu kultury přejdi přes ulici a projdi otvorem budovy 1. Pokračuj rovně do podchodu. Za Tržnicí se drž po levé straně náměstí až k bílé budově s nápisem Obchodní dům. Druhá cesta vede přes přechod na Březnické. Pouze Ranní má přístupný interiér.

Původní výřez 324 × 167 m pokračuje na východ o 134 m a v části u Březnické dalších 128 m na jih. Hranice na minimapě je okrová. [Původní porovnání u budovy 21](Checks/Survey/index.html) a [popis starší verze](Data/Survey/README.md) zůstávají pro srovnání.

## Starší kontrola rozšíření v macOS aplikaci

[Záznam kontrolních bodů](Checks/Extension/results.txt) · [Jízda u Desáté](Checks/Extension/driving.png) · [Podchod](Checks/Extension/underpass.png) · [Dům kultury](Checks/Extension/culture.png)

- Pěší cesta od výchozí pozice k Obchodnímu domu a zpět zabrala 171,68 s simulace. Test střídá chůzi a sprint.
- Z původního stání proběhla jízda na Březnickou za jižní hranici a zpět, parkování, výstup a dvě návštěvy kavárny. Samostatná jízda s počátečním stáním u budovy 12 ověřila oba směry na J. A. Bati přes X = 200. Stejnou hranici v obou směrech překročili chodci i vozidla.
- Kontrola po 25 cm nenašla na 72 trasách překážku v šířce účastníka. Všech 72 se posunulo přes 5 metrů. Nejde o kontrolu všech poloh karoserie při manévrování.
- Apple M2, okno 1280 × 720, limit 60 fps, stejná trasa od úvodu po první návrat z kavárny. Medián byl 16,67 ms před i po, 95. percentil 17,58 ms před a 16,89 ms po. Jeden běh každé verze, mimo měření studeného startu. Nejde o měření celé nové oblasti.

## Postavy

Hráče poznáš podle okrové bundy, složené kapuce a brašny přes rameno. Čtyři varianty chodců, obsluha a sedící hosté používají společnou kostru. [Zdrojové skripty, licence, výsledky a omezení](Characters.md) zahrnují i postup pro opakování kontroly.

## Projekt a kontrola

- Otevři v Unity složku District a scénu [Zlin.unity](District/Assets/Scenes/Zlin.unity). Město vzniká při spuštění ze skriptů v [Assets/Scripts](District/Assets/Scripts). Samostatný build spustíš přímo z Finderu.
- Se zdejším editorem a Unity CLI vytvoří nový build `./build.command`. Při zavřeném editoru trvá sestavení obvykle déle než spuštění hry.
- `./check.command avenue 1440 833` nebo `./check.command compact 1024 640` spouští kontrolní jízdu ve skutečném desktopovém buildu. Výstupy patří do složky Checks s názvem běhu. Čtvrtý argument `-fast` zapíná zrychlenou simulaci. Běžné spuštění přes Hrat.command žádný test nespouští.
- `./mission.command odvoz 1440 833 -odvozCheck` projde tři noční jízdy včetně opakování, volby u pultu a návratu do volné jízdy. Hledej `ODVOZ PASS`.
- `./mission.command ranni 1440 833 -storyCheck` projde úvod přes linku 6 až po volbu u MODULu, vrátí se k pultu a zkusí zahájit běžný rozvoz. Hledej `RANNI PASS`. Spusť samostatně `./mission.command rozvoz 1440 833` pro kontrolu obou vozů, opakování a hlídky. Samostatná zkouška rozhodnutí bez Unity: `dotnet run --project Tools/StoryLab`.
- `./mission.command mycka 1440 833 -myckaCheck` ověří fyzické trasy, srovnání obou rysek, pomoc, první příjemce a návrat do volné jízdy. Hledej `MYCKA PASS`.
- `./check.command catalogue 1440 833 -fleet` vykreslí samostatnou kontrolní plochu v Unity. Slouží pouze k porovnání modelů za neutrálního světla. Ve městě jsou všechna tato vozidla použita přímo.

## Vozidla a výtvarné úpravy

Pět aut projíždí po hlavním tahu a dalších pět po J. A. Bati a Trávníku. Šest typů karoserií se střídá také na parkovištích. U kavárny se dá řídit červený crossover, menší vůz Ranní a služební kombi. Po třídě Tomáše Bati jedou také pevný 26Tr a kloubový 27Tr se samostatně vedenými sběrači. [Fotografické předlohy, modely a licence](References.md) jsou u projektu.

Zasunuté okenní pásy, vystupující ostění, římsy a markýzy jsou součástí 3D geometrie. Při přiblížení k Ranní se odkryje celý její strop. U vysokých uzavřených budov se pohled shora narovná. Mokrý asfalt používá prostorovou masku vody a směrové odlesky. Simulace nepočítá zrcadlový obraz celé scény.

## Původ a omezení

© [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL 1.0. [Zdroj, souřadnice, hranice výřezu a úpravy](Data/README.md), [původní XML](Data/Zlin.osm.gz) a [doplněk pro náměstí Práce](Data/Prace.osm.gz). Hlavní vzdálenosti jsou v metrech 1:1, osy jsou pootočené podle areálu. © ČÚZK, Ortofoto ČR a výškopis, CC BY 4.0. [Podrobné podklady a výjimky](Data/Survey/Prace.md). Podnik Ranní a jeho vstup jsou smyšlené. Značení ani provoz neodpovídají reálným předpisům.

Výtvarným podkladem je dodaný koncept. Modely, animace, materiály a syntetické zvuky vznikají lokálně z kódu. Rozhraní Unity používá písma Barlow Condensed, IBM Plex Sans a DM Mono (SIL OFL 1.1; původ a licence jsou ve složce [Dispecink](District/Assets/Resources/Dispecink/)). Prototyp má pevné trasy, arkádové řízení a stylizované odlesky. Provoz před překážkou čeká, neplánuje objížďku. Řídit lze červený crossover a dvě služební auta Ranní. Přístupná je jen kavárna, k vrátnému budovy 12 se dojde jen ke dveřím.

### Technické poznámky

Unity CLI 1.0.1 sloužilo pro vytvoření projektu a lokální batch build. Konzultované podklady Unity CLI byly SKILL.md, editors-install.md, diagnostics-maintenance.md, common-workflows.md, projects-templates.md, auth-license-cloud.md a build-run-test.md. Kontrola dostupnosti aktualizací ohlásila novější verzi 1.3.0. CLI jsem neaktualizoval. Pro samotné hraní není potřeba.
