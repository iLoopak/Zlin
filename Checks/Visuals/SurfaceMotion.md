# Povrchy, chůze a kabina DSZO

## Co se porovnává

Tento záznam popisuje původní procedurální průchod. Pozdější úpravu asfaltu, dlažby a fasád včetně zdrojů textur najdeš v [Městských površích](SurfaceMaterials.md).

Vlastní procedurální materiály a geometrie, bez přidaných externích textur, modelů či služeb. Vše vzniká z existujících dat hry.

- **Dusk:** rozdíly ve výpalu cihel, lem u spár, po dešti tmavší sokl a savé okraje dlažby; rámy stíní uvnitř oken. Jemné vzory se tlumí podle velikosti pixelu. Kresba na pohyblivých objektech je v jejich souřadnicích, zatímco odraz výloh se po laku pohybuje. Je to aproximace, nikoli odraz konkrétní scény. Jeden další interpolátor, žádná nová textura ani kamera.
- **Solaris:** v čele obou variant je jedno sedadlo řidiče vlevo (lokální −X, vpřed +Z), ruce na volantu, palubní deska a průhledné čelní i boční sklo. Čtyři trojúhelníky ve zvláštním vykreslení se sdíleným materiálem. Za dalšími okny zůstávají levnější mělké profily cestujících, ne samostatné pohyblivé postavy.
- **Steps:** chodidlo se při došlapu na chvíli opře o bod ve světě. Pánev vychází z dosahu obou nohou, bota se překlápí přes patu a špičku. Vyrovnání při zatáčení je omezené; při prudké změně směru, přesunu nebo velkém výpadku snímku se uvolní. Řízení, kolize, poloha kořene a fáze zvuků kroků se nemění.

## Ověření v Unity na Macu

Porovnej **dva oddělené buildy**: základ `e0a1e83` a změnu povrchů. `-referenceDistrict` původní shader, postavy ani kabinu nevrací. Použij stejné rozlišení, FXAA, zoom a počasí v obou buildech. Výchozí FXAA starého buildu přepínač ignoruje. V každém čistém checkoutu spusť:

```sh
./build.command
./check.command povrchy-den 1280 720 -kitBench -edgeAA fxaa -atmoTime 12 -atmoWeather dry -atmoWet 0
./check.command povrchy-vecer 1280 720 -kitBench -edgeAA fxaa -atmoTime 20:05 -atmoWeather dry -atmoWet 1
./check.command krok 1280 720 -castCheck -edgeAA fxaa -atmoTime 12 -atmoWeather dry -atmoWet 0
./check.command ulice 1280 720 -atlasRoute -edgeAA fxaa -atmoTime 20:05 -atmoWeather dry -atmoWet 1
```

1. Porovnej PNG v odpovídajících složkách `Checks/` v měřítku 1:1, zejména Tower21, AtlasBays, Desata a Ranni; zkontroluj také `ROUTE PASS` a medián/P95 jednotlivých míst podle [Atlasu](Atlas.md). Nepřičítej změny časů z kombinovaného buildu jen materiálům.
2. Za chůze, v běhu, při zastavení a obratem na rampě kavárny zkontroluj paty, došlap, dotykové stíny a případné škubnutí kolen. Pro souvislou sekvenci nahraď `-castCheck` volbou `-recordCast` v nové složce. Vyzkoušej i chůzi menší postavy, prudké otočení a vstup do podchodu.
3. V běžné hře obkruž stojící krátký i článkový trolejbus. Porovnej zepředu a zleva polohu téže osoby za volantem. Na 1× zkontroluj čitelnost linky, čela a cestujících. Za jízdy nesmí zrno plavat po směru ulice. Zkus déšť i noc, zkontroluj kresbu materiálů a světla.

## Rozsah kontroly mimo Unity

Předběžná kontrola obou variant shaderu s náhradami URP a numerická simulace chůze ve 30/60/90 Hz s náhradami UnityEngine nejsou testem Metal ani měřením FPS. V geometrii bez textových cedulí a měkkých stínů, včetně kol a nového skla, klesl orientační počet trojúhelníků krátké verze z 30 536 na 25 580 a dlouhé ze 46 156 na 38 680. Správnou průhlednost, stíny a cenu vykreslování ověř v přehrávači.
