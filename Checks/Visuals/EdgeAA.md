# Hrany v pohybu: FXAA a SMAA High

Herní kamera už používala FXAA. Na desktopu a v editoru teď volí **SMAA High**. Jde o prostorové vyhlazení hran přes URP, nikoli doostření, rozmazání obrazu ani kombinování minulých snímků. Nevylučuje blikání drátů užších než pixel. Při `graphicsShaderLevel < 35` a ve výchozím nastavení mimo desktop zůstává FXAA.

- `-edgeAA fxaa` vrátí původní režim, např. při vysokém P95 na slabším stroji. `-edgeAA smaa` požádá o SMAA i mimo desktop, pokud projde kontrola shader levelu. Ta sama nezaručuje dostupnost všech variant v sestavení.
- Standalone používá PC_RPAsset s render scale 1 a MSAA 1 (bez vícenásobného vzorkování). Nastavení assetu, tonality a bloom se nemění. SMAA má proběhnout na obrazu kamery před vykreslením IMGUI. Může být dražší než FXAA; pro srovnání stačí **stejný build**.
- `-batchmode` používá URP SingleCameraRequest s jednovzorkovým cílem ARGB32 sRGB a hloubkou 24 bitů. Vyhlazení je na kameře, nikoli dodatečné zmenšení PNG. Tento výstup neobsahuje IMGUI a vyžaduje grafické zařízení. Nepřidávej `-nographics`. Ukázka modelu mimo Unity není důkazem fungování AA v přehrávači.

## Reprodukce na Macu

Pro každý pokus použij nové výstupní složky. Při stejném rozlišení, napájení a zatížení nech doběhnout následující příkazy z kořene repozitáře:

```sh
./build.command
for aa in fxaa smaa; do
  ./check.command "hrany-den-$aa" 1280 720 -kitBench -edgeAA "$aa" -atmoTime 12 -atmoWeather dry -atmoWet 0 -batchmode
  ./check.command "hrany-vecer-$aa" 1280 720 -kitBench -edgeAA "$aa" -atmoTime 20:05 -atmoWeather dry -atmoWet 1 -batchmode
  ./check.command "hrany-jizda-$aa" 1280 720 -atlasRoute -edgeAA "$aa" -atmoTime 20:05 -atmoWeather dry -atmoWet 1 -batchmode
done
grep -E 'AA camera configured|DEVICE|CAPTURE|PROFILE|ROUTE PASS' Checks/hrany-*/player.log
grep 'ATLAS frame=' Checks/hrany-jizda-*/player.log
```

1. Zkontroluj shodné zařízení, režimy `FXAA` a `SMAA High`, rozměry a `ROUTE PASS`. Porovnej stejná místa 1:1, zejména troleje, zábradlí, šikmé obrubníky, rámy a čitelnost cedulí. Srovnej i souřadnice na trase. V pohybu sleduj blikání, stabilitu tenkých linií a mokrých odlesků.
2. Log uvádí nastavení, nikoli důkaz vykreslení. Jestli jsou výsledky stejné, zkontroluj ve Frame Debuggeru průchody SMAA (detekce hran, váhy, spojení), postprocessing a dostupnost jeho shaderu i textur v buildu. Chybějící průchody nejsou úspěšný výsledek.
3. V `PROFILE` porovnej medián a P95 po jednotlivých místech (60 snímků zahřátí, 240 měřených intervalů). Jde o čas snímků včetně případného limitu FPS, ne izolovaný čas GPU. Při rozdílu zopakuj měření v opačném pořadí. Pro cenu průchodů použij GPU profiler na cílovém hardwaru.
4. V okně bez `-batchmode` porovnej oba režimy za jízdy ve skutečném herním rozlišení včetně popisků HUD, mapy i nápovědy. Při nečitelných obrysech nebo překročení rozpočtu použij `-edgeAA fxaa`. Vypnutí AA není nutné k návratu na původní vzhled.
