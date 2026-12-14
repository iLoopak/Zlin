# Chodci v ulicích

Devět stávajících střihů pro běžný pouliční provoz má vlastní tváře, objemy oděvu a vrstvy. Náhodnost obsazení je stejná jako předtím: stejný výběr podle ID, stejné trasy, fáze kroku, výška a stavba postavy. Není přidaný žádný nový chodec ani objekt na mapě. Žanka, Vojta, mluvící postavy, cestující na zastávkách a komparz v interiérech nebo na rally zůstali beze změny. Deštník se pořád otevírá podle skutečného deště.

| Ukázkový ID | Jak se pozná z dálky | Co se mění v detailu |
| --- | --- | --- |
| 1 | Dlouhý vlněný kabát a diagonální šála | Užší čelist, měkčí brada, vlasy stažené pod čepicí |
| 5 | Krátký propínací svetr, světlý šál a plátěná taška | Stříbrné mikádo s pěšinkou, menší oči a výraznější líce |
| 2 | Vyšší postava, kulich a hranatý batoh | Širší mladší čelist, nižší obočí a sportovní boty |
| 6 | Štíhlejší silueta, kšilt a větrovka | Užší obličej, delší nos a úzké nohavice |
| 15 | Dvouřadý kabát, plochá čepice a těžké boty | Hranatější hlava, prošedivělý knír a užší oči |
| 3 | Širší trup v prošívané vestě přes svetr | Krátké vlasy, plnější líce a pracovní džíny |
| 4 | Kratší postava v parce s kapucí dole | Drdol, drobné náušnice a oblé lícní kosti |
| 7 | Kontrastní rukávy, malá brašna a sluchátka | Kudrny, širší obočí a streetové tenisky |
| 11 | Úzké sako, rovné nohavice a tmavé polobotky | Jemné obroučky, ustupující vlasová linie a delší brada |

Všechny tváře, vlasy a oděvy jsou vlastní geometrie s barvou ve vrcholech. Materiály se nemění, nevzniká zvláštní renderer ani nová textura. `-civilianClassic` slouží jen k pořízení přesně srovnatelného původního záběru.

## Nativní srovnání po buildu

```sh
./build.command
./check.command chodci-stari 1440 833 -lineup -street-lineup -civilianClassic -batchmode
./check.command chodci 1440 833 -lineup -street-lineup -batchmode
./check.command chodci-ulice 1440 833 -threeQuarterCheck -atmoTime 14:30 -atmoPause -atmoWeather dry -atmoWet 0 -batchmode
./check.command chodci-krok 1440 833 -footFeelCheck -batchmode
./mission.command chodci-provoz 1440 833 -trafficTakeoverCheck -batchmode
```

Sada `chodci` má oko ve výšce postav zepředu i zezadu a široký pohled ze vzdálenosti běžné při hraní (57°, 30° dolů, rameno 8,15 m), bez přidávání osob do hry. Na `chodci-ulice/04-corner-three-quarter.png` jsou běžní chodci u kavárny na skutečné trase. Pro ruční vizuální kontrolu projdi Volnou jízdu mezi kavárnou a Březnickou v suchu a v dešti, zvlášť došlapy a otevření deštníku. Lokální Blender A/B používá vrcholy, barvy a pózy z téhož kódu; ověřuje model, ne výkon ani barevný výstup Unity/Metal.

Kontrolní export pokryl prvních 170 ID, tj. i rezervu nad 98 běžnými chodci. Jejich původní konstrukční výška je přibližně 1,61–1,91 m; nové objemy trupu ve výšce kontaktu zůstávají uvnitř původních kolizních rozměrů. V devíti běžných střizích se před/po bitově shodlo 1 620 póz na svahu (kořen, hlava, ruce a obě chodidla). Porovnání zahrnulo i nezměněné meshe Vojty, Žanky, Jindry a komparzu. Simulace prošla existujícími testy obou pěších kamer, kroku, Ranní a převzetí vozidel. Skutečné snímky z herního enginu a jeho snímkovou frekvenci ověř ještě nativně.
