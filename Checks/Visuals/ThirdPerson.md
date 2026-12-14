# Volná jízda: kamera za Vojtou

Volitelná verze pro desktop. Spouštěj **nově sestavenou** aplikaci z této větve, ne dřívější sestavení:

```sh
./build.command
open -n "$PWD/Build/Zlin-Rain.app" --args -thirdPerson
```

V menu vyber **Volná jízda**. Myš bez stisku otáčí výhled kolem Vojty, šipky doleva/doprava jej otáčejí vodorovně, kolečko mění odstup. **R** vrátí pohled za záda a původní vzdálenost. **WASD** je podle aktuálního pohledu, **Shift** běh, **E** nastoupit / vystoupit. Hra si nic nového neukládá. Bez přepínače platí původní kamera a pravé tlačítko.

Tahle varianta mění pouze volnou chůzi. Aktivní mise, samostatné aktivity, podchody, vyšší patra a auta mají původní pohled. Při těsném přitlačení k překážce kamera krátce přejde blíž k očím a skryje tělo. Ochrana používá kolizní půdorysy, ne výtvarnou geometrii: může se stáhnout i nad nízkým předmětem a nezachytí každý přesah římsy či větev. V Bráně 1 má strop vlastní ochranu: zůstane vidět, kamera se pod něj vejde i při maximálním odstupu a po výstupu se plynule vrátí.

## Kontrola v přehrávači na Macu

```sh
./check.command ThirdPerson 1440 833 -thirdPersonCheck -batchmode
```

Příkaz zapíná zkušební režim sám. Čekej `ROUTE PASS – third-person free roam` a pět záběrů v `Checks/ThirdPerson/`: výchozí postoj, rozběh po otočení, stažení u zdi, průchod skutečnými dveřmi a Bránu 1 při zvednuté kameře. Test ověří průchod Bránou 1 oběma směry i původní odkrytí stropu bez pohledu za zády. Kontroluje i předání původní kameře auta při nástupu a návrat po vystoupení. Bez okna není na snímcích HUD.

V okně navíc zkus M a Esc, pauzu, přepnutí do jiné aplikace, návrat, dialog u pultu, auto a spuštění z uložené pozice. Ověř uvolnění kurzoru při pauze a v mapě, žádné škubnutí myší po návratu, čitelné nápovědy u zdi a zachovaný původní pohled bez přepínače.

## Vyšší pohled pro srovnání

```sh
open -n "$PWD/Build/Zlin-Rain.app" --args -threeQuarter -vibrantCity
```

**Volná jízda** má v této variantě stejný pohyb i otáčení myší. Kamera začíná asi osm metrů za Vojtou, šikmo shora pod úhlem 30°. Vojta zůstává níž v záběru a je vidět víc ulice před ním. **R** vrací nastavení této varianty. Auta, podchody a mise používají stejný pohled jako předtím. Bez přepínače se ve hře nic nemění, bližší varianta zůstává pod `-thirdPerson`. Pokud zadáš oba přepínače, vybere se vyšší varianta.

Snímky se stejnou pozicí, natočením a hodinou dne:

```sh
./check.command ThreeQuarter 1440 833 -threeQuarterCheck -vibrantCity -atmoTime 14:30 -atmoPause -atmoWeather dry -atmoWet 0 -batchmode
```

V `Checks/ThreeQuarter/` jsou dvojice od kavárny (01/02), po chůzi k rohu (03/04), z pohledu na Březnickou (05/06) a ze stejného auta (07/08, pohled má zůstat stejný). V logu čekej `ROUTE PASS – three-quarter framing and same vehicle camera`. U rohu velký květináč rameno zkrátí. Test ověří, že kamera zastaví právě na jeho kolizním okraji, dál ukáže víc okolí než zblízka a při otočení do volného prostoru se plynule vysune. Mimo záběry ověří i běh po otočení, stažení u zdi kavárny, strop Brány 1 a návrat pěší kamery po vystoupení.
