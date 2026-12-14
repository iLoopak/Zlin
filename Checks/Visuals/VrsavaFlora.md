# Vršava · dva stromy na 36 m, soukromá studie

Pouze s parametrem `-vrsavaFlora`. Ve hře bez parametru zůstávají
stejné stromy i výpočet. Veřejný základ `7e57ef02ac17cb1ddcdc68736c8f980de8710da9`,
s původním výřezem F1 `VrsavaTrail.bytes` SHA-256
`a269b1eb6864fd689d98e4daaa6c6deb32591a2b8b8791632807eb40db6b9919`
(a bez závislosti na další etapě u Vršavy). Autorské exporty z
[knihovny vegetace](../../Data/VegetationLibrary/README.md), původní
`0fff0ebd2f580b84664388fda34a6eb4be74e755` (`e807d03` na tomto základu).

Na OSM ose `111734652` v již hratelném F1 je okno od 17 do 53 m.
Bříza se třemi kmeny používá starý bod (2165,678 / 1542,131), dub
se třemi nízkými kořenovými náběhy starý bod (2158,428 / 1497,506).
První je 13,75 m, druhý 19,34 m od osy. Jde o výtvarnou výměnu v
existujících pozicích, nikoli určení druhů v reálném lese. Koruna dubu
může přirozeně přečnívat podél osy asi o 2,24 m za konec výřezu; všechny
nové nízké prvky zůstávají uvnitř okna a mimo průchozí pás. Dvě kapsy
po třech kapradinách/nízkých okrouhlých listech jsou nepravidelné a
zdaleka netvoří souvislý obdélník. Jejich nejbližší vrchol je 1,72 m
**za hranou celého 7,6m pásu**, ne jen za kresbou vyjetých kolejí.
Od kořenů je k této hraně nejméně 10,27 m. Kmen je svislý,
drapírují se jen nízké kořenové náběhy a podrost do stávající
triangulace, včetně původního 10cm odsazení povrchu při vykreslení.
Konce kořenů jsou v půdě, nejvyšší hřbety jsou do 30 cm nad půdou.
Výběr s přesnými souřadnicemi je v [plánu studie](../../Data/VegetationLibrary/woodland/plan.json).

## Co se nemění

- Ani jeden kmen se nepřemisťuje, nepřidává jako fyzický objekt ani
  nemaže z geometrie kontaktů. Oba původní kandidáti jsou už mimo
  průchozí pás a mají `hit=false`; nesmí dostat nový kolizní válec.
  Nemění se cesty, průchodnost, výška terénu, mapa, voda ani silnice.
- Původní daleký mesh a počet stromů v každé buňce zůstávají.
  Nahrazují se jen dva stromy ve stávající blízké vrstvě. Původní
  tvary se z důvodu determinismu spočítají, ale nevykreslí. To zachová
  počet výtvarných náhodných vzorků pro pozdější původní stromy a drny.
- Skládají se dva úseky po jednom rendereru a vždy jen jeden jejich
  mesh. Při vzdálení od kamery přechod detail → střed po 33 m,
  opačně do 26 m, bez druhého souběžného průchodu. Podle stávajícího
  výběru lesních dlaždic (68/94 m od cíle) se oba meshe příslušného
  úseku zahodí a vrací se původní vzdálená vegetace. Součet nejvýš
  10 211 trojúhelníků poblíž / 4 308 ve střední úrovni při souběhu
  obou buněk. Je to rozpočet, ne změřené FPS; běžný snímek navíc může
  oříznout některé buňky i větve.
- Stejný shader `ParkCanopy` jako v parku: v barvě, hloubce a stínu
  stejná maska; stejný pohyb větru a navázání na déšť/tmu.
  V běžném běhu se nenačítají nové textury ani data. Při chybějících
  nebo neplatných datech, případně nepodporovaném shaderu, zůstávají
  původní stromy. Úplná ztráta F1 tento výřez neotevře.

## Zopakování

```sh
python3 Data/VegetationLibrary/check.py
python3 Data/VegetationLibrary/woodland/bake_woodland.py --verify
blender -b --python-exit-code 64 --python Data/VegetationLibrary/woodland/preview.py -- --out /tmp/vrsava-flora
```

Blender bere přímo trojúhelníky F1 a výsledné Unity `VrsavaFlora.bytes`.
Původní koruny rekonstruuje podle pravidel `TrailCrown`, nikoli ze
zachyceného renderu; jiný generátor drobné deformace a jiné světlo.
Na úrovni 3/4 je to nominální rameno hry bez Unity raycastu a postavy.
Nejde o herní screenshot, vizuální schválení URP ani GPU měření.

Přes skutečný spouštěč projektu na Macu (jen neveřejná kopie):

```sh
./build.command
./check.command vrsava-flora-a 1440 833 -vrsavaProof -vrsavaFloraFrames -atmoTime 14:30 -atmoWeather dry -atmoWet 0 -atmoPause -batchmode
./check.command vrsava-flora-b 1440 833 -vrsavaProof -vrsavaFloraFrames -vrsavaFlora -atmoTime 14:30 -atmoWeather dry -atmoWet 0 -atmoPause -batchmode
./check.command vrsava-flora-wet 1440 833 -vrsavaProof -vrsavaFloraFrames -vrsavaFlora -atmoTime 15:10 -atmoWeather rain -atmoWet 1 -atmoPause -batchmode
diff <(grep 'FLORA ROUTE signature=' Checks/vrsava-flora-a/player.log) <(grep 'FLORA ROUTE signature=' Checks/vrsava-flora-b/player.log)
open -n ./Build/Zlin-Rain.app --args -vrsavaFlora -devMapWarp
```

Fotky 07–09: bříza od cesty, dub z aktuální 3/4 kamery, kořeny zblízka.
V posledním příkazu lze po zahájení volné hry přes atlas `M` na
Pohádkový les. Dál sleduj pěší trasu k Vršavě až na kolejovou lesní
cestu (přibližně 161 m od atlasové přesmyčky; ne autem).

Ověření na cloudu: oba průchody C# po F1 dokončily 2,19 km tam i zpět;
v každém 1 504 základních kontrolních bodů a dalších 111 na výřezu,
0 průjezdů autem. Stejný podpis lokální průchodnosti, výšek a registru
kolizí A/B `a0c40997` v testovacím hostu. Samostatně zkoušeno chybějící
renderovací soubor, osm narušených vstupů a přepnutí, zahození i obnovení
meshů. Jsou to zkoušky C# s grafickými náhradami, ne běh Unity/Metal.
