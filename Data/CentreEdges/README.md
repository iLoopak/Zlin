# Mobiliář u výloh centra

Není to nový průzkum skutečných košů ani přehled prodejen. Tři malé herní
kompozice používají **již ověřenou hranu** existující výlohy a dosavadní
povrch. Nezasahují do Dlouhé 507, kavárny, stojanu na kola u 14|15 ani biotopu.
Krabice nejsou bonusy ani vstupy, nic se nemění v příběhu či ukládání.

| Stávající průčelí | Co přibylo | Proč zde |
| --- | --- | --- |
| Pekárna · 33903899 | Nízká otevřená vratná přepravka a malý přelepený karton, oba bez potisku | Při bočním konci výlohy na existující dlažbě, mimo vstup a pěší pruh |
| Banka · 33903920 | Šedozelený plechový koš s krytou dvojitou štěrbinou | Na okraji mělkého předprostoru těsně u výlohy, mimo osu dveří |
| Lékárna · 55781162 | Olivový kulatý koš s průhledem do vnitřní vložky | Na okraji původní dlažby u konce výlohy, mimo vstup a hlavní pěší stopu |

Modely jsou autorské, bez obrazových podkladů, textur, převzaté grafiky,
nových názvů nebo značek. Tvar určuje ohyb plechu, zapuštěné víko, otvory
na ruce a skutečný spoj pásky. Barvy nejsou samostatná zrnitá vrstva; jemnou
změnu povrchu řeší materiály hry. Čtyři sady dohromady mají 1 214 trojúhelníků
a 116 088 B. Zůstávají v existujících dlaždicích mobilního mobiliáře.

Na normálním startu instalace vyžaduje, aby původní výloha skutečně prošla
kontrolou parcely a načtením dílu. Při chybě se nevloží celý příslušný shluk,
ne jen část. Před instalací se prověří vrstva atlasu pod středem a rohy obrysu,
rozptyl výšek, existující kolize, pěší pruhy a vozidlové trasy kolem obálky.
Po posunutí se dál používá stejný výpočet kontaktu, poškození, animace i
obnovení jako u ostatního mobiliáře. Pohyb má navíc prostorovou horní mez:
pokud se celý obrys nevejde do kapsy, její okraj nepřekročí. Nic se nerozsypává
do jízdního pruhu ani do vchodu. Pět původních přemístitelných košů,
lavičky a sedáky zůstávají stejné. U banky a lékárny je podklad v atlasu
vedený jako zeleň, nad ní ale leží původní dlažba exportovaná s výlohami.
Kontaktní kontrola nepředpokládá, že je na tom místě ve hře vidět tráva.

Půdorysy: © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright)
(ODbL 1.0); podklad výšek © ČÚZK, DMR 5G (CC BY 4.0).
Beze změny podkladů zeměpisná a licenční návaznost na
[Centrum](../Survey/Centre.md) a původní výlohy v `Data/Shopfronts/`.
Nové umístění a čtyři sady jsou stylizace, ne zaměření mobiliáře.

## Reprodukce a kontroly

Z kořene repozitáře, Blender 4.3.2:

```sh
blender -b --factory-startup --python-exit-code 1 -t 2 -P Data/CentreEdges/bake.py -- Build/EdgeStudy/StreetEdges.blend
python3 Data/CentreEdges/verify.py
```

Ověření přes běžný build a záznam z herního enginu:

```sh
./build.command
./check.command centre-edge-a 1440 900 -shopCheck -centreEdgesCheck -centreEdgesBaseline -atmoTime 12:40 -atmoPause -atmoWeather dry -atmoWet 0 -batchmode
./check.command centre-edge-b 1440 900 -shopCheck -centreEdgesCheck -atmoTime 12:40 -atmoPause -atmoWeather dry -atmoWet 0 -batchmode
./check.command centre-edge-loop 1440 900 -centre -batchmode
./check.command centre-edge-furniture 1440 900 -furnitureCheck -batchmode
```

`-centreEdgesBaseline` platí pouze v režimu kontroly `-streetTest`. V A/B
se nemění souřadnice kamery, cílový bod, zorný úhel ani stav dne/počasí.
Nízká kamera je asi 1,8 m nad geometrickým povrchem chodníku. Kontrola
všech tří přístupů musí zachovat původní neveřejnou zeď bezprostředně za
výlohou; neotevírají se žádné nové interiéry. Po snímcích ověřuje kontrola
B také lehký a silnější kontakt, bezpečný posun, kolizi v místě dopadu a dvojí
restart. Po původním okruhu se dá stále vstoupit do Tisku pod kaštany.
Renderer/macOS a obraz nativního sestavení nejsou ověřené místním
testem C# se zástupnými Unity API.

Blender WIP používá export z výpočtu průčelí (primitiva C#, původní
ZCK1 výlohy a herní terén) a stejné kamerové údaje na obou stranách.
`study.py --capture DIR` očekává soubory `street-<parcel>.txt` a `b.log`
s řádky `EDGE frame` a `EDGE placed` z pomocného záznamu. Bez tohoto
záznamu pro reprodukci A/B použijte nativní příkazy výše. Denní osvětlení
a materiály WIP jsou přiblížení pro srovnání, ne tvrzení o přesném
vykreslení v Unity; provoz a chodci v tomto záznamu nejsou.
