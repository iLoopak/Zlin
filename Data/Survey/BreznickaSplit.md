# Březnická · oddělený trojúhelník u přechodu

Jasný trojúhelník ve snímku `03-prechod` není chybějící sloupek ani nová dlažba. Je to třetí prvek ze skupiny ostrůvků v [bake.py](bake.py): `[(132,-3),(136,-8),(142,-4)]`. Plocha 23 m² má v `Site.bytes` 13 trojúhelníků a leží 1,70 m od nejbližší existující obruby. Jiný široký ostrůvek podél hlavní třídy s touto plochou nesouvisí.

Ortofoto ČÚZK ze [stejně promítnutého snímku v repozitáři](../../Checks/Extension/orthophoto.jpg) a [OSM dělený přechod](https://www.openstreetmap.org/node/430249756) potvrzují, že tento obrys leží na skutečném asfaltu východně od úzkého podélného ostrůvku. Jeho nejbližší okraj je asi **8,92 m** od společného bodu obou větví přechodu (X 128,30 / Z −12,66). Původní tvar byl přesazenou náhradou, ne druhý skutečný ostrůvek. Žádné pixely ortofota se nekopírují do hry. © ČÚZK Ortofoto ČR, CC BY 4.0; © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL 1.0.

Náprava přímo v herním vykreslení: přesně těchto 13 existujících ploch použije materiál a barvu bezprostředního asfaltu. Nemění se žádné pozice vrcholů, výšky, hrany chodníku, semafory, odlesky řízení, atlasové semantické vzorky ani kolize. Na zobrazené mapě se shodně opraví pouze 101 pixelů starého ostrůvku; surové indexy, které čtou ostatní kontroly, zůstávají. `Site.bytes` se záměrně neregeneruje: pěší spojka kontroluje jeho SHA a změna barvy jednoho fleku není důvod ji vyřadit. Pokud nová podkladová geometrie přesně nesedí, oprava se nepoužije.

```sh
./build.command
./check.command brez-split-a 1440 833 -signalCheck -brezSplitBase -atmoTime 12:40 -atmoWeather dry -atmoWet 0 -atmoPause -batchmode
./check.command brez-split-b 1440 833 -signalCheck -atmoTime 12:40 -atmoWeather dry -atmoWet 0 -atmoPause -batchmode
./check.command brez-split-mokro 1440 833 -signalCheck -atmoTime 21:10 -atmoWeather rain -atmoWet 1 -atmoPause -batchmode
```

Porovnat `03-prechod` a pro kontext i `05-Breznicka`. A/B bez grafiky: táž poloha a okruhy ve všech sedmi snímcích, 4 500 kroků v obou případech, na červené stejných 1 602/1 910 kroků a plynulý rozjezd na zelenou. Dva průchody s poloměrem 42 cm a všechny původní vzorky vozovky zůstávají. Reálný oddělovací nos je nezávislý art krok, bez automatického přidání fyzické překážky.
