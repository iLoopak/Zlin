# Zlín · kontrola výtvarných úprav

[Porovnávací galerie na Macu](index.html) · [Naměřené hodnoty](mereni.txt) · [Jednotlivé snímky v ms](profil.csv) · [Průběh tras](trasy.txt)

V kořeni projektu spusť [Hrat.command](../../Hrat.command). Hra používá lokální aplikaci `Build/Zlin-Rain.app`. Z nově stažených zdrojů ji sestaví `./build.command`. Galerie `index.html` a video `jizda.mp4` potřebují původní místní média z Macu. Zdrojový balíček obsahuje stránku a textová měření, nikoli novější záběry.

Tyto výsledky jsou historické. Po spojení větví se změnil i provoz, zvuk a kamera. Pro nové porovnání použij [postup ke kontrolním jízdám](Atlas.md).

## Co se porovnávalo

Výchozí větev na revizi `d0b528d` měla jedinou denní dobu, mokrý soumrak. V původním sestavení proběhly trasy přes Březnickou, Atlas, Svit, J. A. Bati, Desátou, podchod a náměstí Práce k Obchodnímu domu. Nejslabší byly opakující se povrchy, prázdné střechy, rovnoměrné světlé výlohy a ztráta kontaktu se zemí při zvednutí kamery. Z původních obrazovek bylo k dispozici ovládání a malá mapa. V tomto základu nejsou další interiéry, samostatné hlavní menu, mise ani ukládání.

Pro srovnávací dvojice jsem do této verze nejprve doplnil měřicí průchod. Oba běhy používají původní parametry kamery, stejná stanoviště, stejný zoom, výchozí mokré povrchy a čas soumraku. Do benchmarku patří samostatné výchozí pozice. Souvislá jízda na videu vychází z běžného startu a používá nové chování herní kamery. Změny stanoviště v benchmarku se ve videu nepoužívají.

## Měření

Mac14,2 · Apple M2 · Metal · samostatný macOS Player Unity 6000.3.29f1 · URP 17.3.0 · okno 1280 × 720 · limit 60 FPS · vSyncCount 0. Měření běžela jednotlivě a bez nahrávání videa. Každé stanoviště má 60 zahřívacích a 240 měřených snímků se simulací dopravy a chodců. Benchmark simuluje dva kroky po 1/90 s na snímek, aby se udržela shodná fáze pohybu. Snímek obrazovky se pořizuje až po měření. Údaje z Time.unscaledDeltaTime zahrnují čekání na limit snímkové frekvence. Rychlost GPU bez omezení z nich nelze určit.

| Běh, 1 680 snímků | Průměr ms | Medián ms | P95 ms | Maximum ms | Unity alokováno / rezervováno, špička MiB |
|---|---:|---:|---:|---:|---:|
| Původní soumrak | 16,687 | 16,667 | 16,668 | 31,389 | 93,5 / 175,4 |
| Nový soumrak | 16,697 | 16,667 | 16,705 | 32,191 | 93,7 / 196,8 |
| Nové noční přeháňky | 16,789 | 16,667 | 17,316 | 30,834 | 94,8 / 196,8 |

Nejvyšší P95 v novém soumraku měl Svit 17,06 ms. V dešti byl nejnáročnější Atlas s trolejbusem při 17,57 ms. V každém běhu jeden interval přesáhl 25 ms. Paměť je maximum čítačů Unity Profiler GetTotalAllocatedMemoryLong a GetTotalReservedMemoryLong ve sledovaných snímcích. Rozsah nezahrnuje celkové RSS procesu, veškerou grafickou paměť ani špičku při spuštění. Pro jiný hardware jsem výkon neměřil. V původním projektu chybělo suché poledne a noční počasí, proto jsou pro ně jen nové snímky.

## Opakování v sestavené hře

Z kořene projektu spusť jednotlivě následující příkazy. První běh ponechá původní parametry kamery pro porovnání. Přepínač `-proof` používá nynější kameru, přidá detail bez HUD a místa mimo srovnávací sadu. `-streetTest` v těchto kontrolách zastaví hodiny. Pohyb deště, lidí a vozidel pokračuje.

```sh
./check.command vzorek 1280 720 -bench
./check.command dest 1280 720 -bench -atmoTime 23 -atmoWeather rain -atmoWet 1
./check.command soumrak 1440 810 -proof
./check.command den 1280 720 -proof -atmoTime 12 -atmoWeather dry -atmoWet 0
./check.command noc 1280 720 -proof -atmoTime 23 -atmoWeather rain -atmoWet 1
./check.command beh 1024 640 -castCheck
./check.command spojeni 1280 720 -link
./check.command pesky 1280 720 -walkEast -atmoTime 23 -atmoWeather rain -atmoWet 1
./check.command okruh 1280 720 -south
./check.command zaznam 1280 720 -film
ffmpeg -framerate 30 -i Checks/zaznam/route%04d.png -c:v libx264 -preset fast -crf 18 -maxrate 5700k -bufsize 9900k -pix_fmt yuv420p -movflags +faststart Checks/zaznam/jizda.mp4
```

Trasy řídil vestavěný test v desktopové aplikaci. Zadává stavy pohybu, řízení a interakce přímo herní simulaci. Video používá tři kroky simulace na snímek s kratšími kroky na kontrolních bodech. Je sestavené z průběžně uložených PNG, bez střihů a zvuku. Kontrolní režim nezapíná zvukový mix. Zkoušky nepokrývají fyzický vstup z klávesnice ani všechny kombinace natočení kamery a kolizí.

### Výsledky tras

- Plný okruh přes Březnickou a Atlas skončil zaparkováním v čase 105,0 s. Následoval výstup a dvě úspěšné návštěvy Ranní. Všech 72 účastníků provozu se posunulo přes 5 metrů. Kontrola statické průchodnosti po 25 cm nenašla konflikt.
- Přes J. A. Bati projel řízený vůz oběma směry. Na původní hranici u Desáté byly zaznamenány oba směry pohybu chodců i dopravy. Cesta v dešti k Obchodnímu domu a zpět přes podchod trvala 171,68 s simulace.
- V okně 1024 × 640 test prošel chůzí, přiblížením, prahem a návratem, během 6,4 m/s a zastavením. V oknech 1280 × 720 a 1440 × 810 byla zaznamenána mapa i nápověda.
- Nepřerušovaný záznam má 3 463 snímků při 30 snímcích za sekundu. Přechod do kavárny je vidět od času 1 min 49 s.

## Technika a viditelné kompromisy

- Sdílené sítě vozidel pro stání, samostatné otáčení náprav v provozu, doplňky střech, světlomety a jemnější pózování postav. Dveře jsou krátká vizuální animace. Karoserie nemá plně průchozí kabinu. U rychlého nástupu se může postava s autem krátce překrýt.
- Pole osvětlení, výšky, zastínění a odvodnění se sestavují z místní geometrie při startu. Simulované odrazy používají polohu lamp a směr světel. Na silnici se nezrcadlí přesné siluety okolních domů. Drobné vodiče a jemná zeleň mohou při pohybu lehce kmitat.
- Hra používá vlastní procedurální modely. Tvary lidí, cestující v trolejbusech, koruny stromů a vzdálené fasády zůstávají stylizované. Ranní je jediný otevřený interiér. U vysokých budov a v podchodu přechází kamera téměř do svislého pohledu.
- Převzatá lokální verze modulu Zlin.Atmosphere zahrnuje běhový kód, déšť a shaderové funkce z paralelní pracovní kopie zlin-day-night-weather-700b25. Zdrojová pracovní kopie zůstala nedotčená. Její ostatní změny, scénu a nástroje jsem neslučoval. Při pozdějším slučování porovnej verze modulu. Kryté prostory používají přibližné kvádry, především u šikmých okrajů zastávek nemusí déšť přesně sledovat střechu.
- Beze změny zůstávají zdrojová mapa, fyzické hranice, trasy a měřítko. Doplněné drobné vybavení je výtvarný odhad. Obrázek od uživatele sloužil jako vizuální vodítko. Žádné nové cizí modely ani fotografie nebyly použity jako textury. © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL 1.0, © ČÚZK, CC BY 4.0. [Podklady a licence](../../Data/Survey/Prace.md) · [Vozidla](../../References.md).
