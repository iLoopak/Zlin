# Testovací přesun po mapě

Po sestavení spusť `open -n Build/Zlin-Rain.app --args -devMapWarp`.
Na titulní obrazovce zvol **Volná jízda**, stiskni **M**, klikni na číslo v mapě
nebo na název v kartě **Přesun po mapě**. Šipky nahoru/dolů a Enter dělají totéž.
S gamepadem v rozehrané směně otevírá stejný plán Select/View, vybírá D-pad,
potvrzuje A (spodní tlačítko) a zavírá B (pravé tlačítko). **Tab** přepíná mezi
běžnou a testovací mapou. **M** nebo **Esc** plán zavře bez přesunu.
Bez přesného parametru `-devMapWarp` je běžná hra beze změny.

Přesun je jen pro Vojtu, pěšky venku a mimo misi, aktivitu či policejní pozornost.
Před přesunem se ověří místo i krátký výstup ze stanoviště proti terénu, pevným
překážkám a aktuálnímu provozu. Když je cíl obsazený, Vojta zůstane stát a mapa
zůstane otevřená. Hra nic sama neukládá, nepřesouvá auta ani nepřepisuje průběh
směny. Vzhled lze porovnat se zmrazeným denním světlem, například připojením
`-atmoTime 12:45 -atmoPause -atmoWeather dry -atmoWet 0`.

| Cíl | Herní X, Z | Podklad ve stávající mapě |
| --- | --- | --- |
| Ranní | −7.70, 37.25 | venkovní pěší přístup ke dveřím, cíl `WalkCheck` |
| Svit · 14 / 15 | 162.00, 249.60 | pěší plošina `NorthCheck` |
| Náměstí Míru | 748.50, 194.70 | pěší střed náměstí vedle bodu `CentreCheck` |
| Sad Svobody | 521.00, 176.458 | zkoušený průchod podél zámku, `CastleCanopyProof` |
| Čepkov | 375.50, 588.0525 | pěší nástupní hrana 24/2, `CepkovBayCheck` |
| Jižní Svahy | 836.66, 976.82 | stávající jižní předprostor, `OkruzniProof` |
| Pohádkový les | 2021.4047, 1484.9047 | stezka v existujícím F1, jen pokud je skutečně načtená |

Kontrola běží přes skutečnou mapu a její akce. V běžném okně uloží obrázek mapy
a záběry po přesunech. S `-batchmode` snímá jen kameru (bez IMGUI). Pro nízkou
kameru přidej `-thirdPerson`. Pro kontrolu bez dostupného lesa přidej
`-vrsavaBase`; ostatních šest cílů zůstane. Bez `-devMapWarp` kontrola ověří,
že běžná mapa testovací přesun nenabízí a nechytá jeho vstupy.

```sh
./build.command
./check.command mapa-test 1440 833 -realtime -devMapWarpCheck -devMapWarp -atmoTime 12:45 -atmoPause -atmoWeather dry -atmoWet 0
./check.command mapa-bezna 1440 833 -realtime -devMapWarpCheck
```
