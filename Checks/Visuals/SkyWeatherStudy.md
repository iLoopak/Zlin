# Bílý kůň · Obloha nad městem

Obloha je při běžném startu desktopové hry zapnutá. Přepínač `-skyWeatherBaseline` slouží jen k porovnání s původním pozadím. Nedotýká se terénu, kamery, expozice, světel, mlhy u země ani samotného deště. Přebírá hodinový cyklus, oblačnost a srážky existujícího AtmosphereDirectoru. Nad horizontem doplní pozvolnou modrou, světlý závoj, dvě pomalu putující vrstvy mraků a tlumený rozptyl kolem směru slunce. Za deště zůstanou studené šedé vrstvy, v suché noci jen tmavé nebe a drobné hvězdy. Žádné paprsky přes budovy, světelné pruhy přes obrazovku ani globální přepal.

Letadlo je **fiktivní drobný bod ve výšce**, ne letový provoz ani objekt hry. Jeden deterministický kandidát na čtyři herní dny, jen za dostatečně světlé a viditelné oblohy; zakryjí ho mraky i popředí. Bod přeletí za nanejvýš 64 sekund při základním tempu času. Stopa se rozšiřuje a rozplyne nejpozději po 124 sekundách od začátku. Návrat hodin nebo stejný save vybere stejný obraz; žádný dotaz na externí provoz a žádný zásah do generátoru náhod hry.

## Spuštění a kontrola

Po sestavení aktuální aplikace z kořene projektu:

```sh
open -n "$PWD/Build/Zlin-Rain.app" --args -batchmode -screen-width 1440 -screen-height 833 -skyWeatherProof -streetTest "$PWD/Build/SkyWeatherProof" -logFile "$PWD/Build/SkyWeatherProof.log"
```

Test nad Okružní ukládá devět snímků se stejnou kamerou: výchozí/studie za dne, tři fáze stopy, výchozí/studie za deště a výchozí/studie v noci. Za deště a v noci se bod ani vynuceným testem nezobrazí. Při ručním hraní není potřeba žádný přepínač. Při natáčení kamery má být obloha pevná vůči světu, nikoli přilepená na obraz. Zkontrolujte výstup na reálném GPU a snímkování, nejen náhled z cloudu.

## Rozhraní pro vzdálenou kulisu

Základní studie má jeden trojúhelník na zadní hloubkové rovině, po neprůhledném světě a před průhlednými materiály, pouze pro hru a perspektivní hlavní kameru. Nepřidává vedlejší kameru, render texturu, kolize ani objekty do scény. Volitelná kulisa `-skyline` má přednost a základní průchod studie se tam nevykreslí. Obloha i tak připraví data pro kompozici pod siluetou kopců. Při běžném startu se vzdálená zástavba nezapíná.

Po importu URP Core může vlastní skybox načíst `Assets/Atmosphere/Shaders/SkyWeather.hlsl`. `SkyWeatherActive()` vede přes původní větev bez změn, pokud je vypnuto. `SkyWeatherColor(normalizedWorldDirection, linearCameraClear)` vrací lineární barvu pozadí. Pomocný `SkyWeatherWorldRay(ndc)` používá skutečnou inverzní projekci a ignoruje posun kamery. Pro společnou kompozici má pomocná kamera kulisy kreslit alpha=0 jen ve volném pozadí, alpha=1 v blízkém terénu, alpha=1−off na vnějším okraji; pokud RGB terénu už doznívá proti původní obloze, přičítá se rozdíl nové proti původní obloze vážený nezakrytým podílem, nikoli celá nová obloha. Existující volitelná kulisa sdílí tutéž oblohu, aniž by se zapínala sama.

## Podklady a ověření

- Vlastní procedurální ShaderLab/HLSL a 256×256 bezešvé lineární RGB pole hustot (zdroj `bake-sky-weather.py` vedle poznámky, NumPy/Pillow, seed 301296). Bez fotek a cizích assetů. 3 vzorky jedné mipmapované textury na pixel oblohy, nejvýš ~342 KiB GPU i při RGBA32 bez komprese. Jde o výtvarnou aproximaci, ne plnohodnotnou volumetriku.
- Repozitář Unity 6000.3.29f1 / URP 17.3. Pro návrh použit [návod Unity k URP shaderům](https://docs.unity.cn/Manual/urp/writing-shaders-urp-basic-unlit-structure.html) a pravidla správy C# a Unity metadat z [komunitní dovednosti](https://github.com/gamedev-skills/awesome-gamedev-agent-skills/blob/main/skills/unity/unity-csharp-scripting/SKILL.md), bez instalace externích skriptů.
- V cloudu proběhlo C# 9/.NET 8 ověření modelu a volání driveru proti testovací náhradě služeb Unity, vypnutí, chybějících dat, noční a dešťové větve, determinismu a zachování živých dat pro skybox. Součástí projektu jsou EditMode testy časování.
- Náhled vypočetl stejný fragmentový obsah, syntakticky převedený do GLSL, v Mesa EGL/llvmpipe. Kontrolní běh zachoval 563 779 platných pixelů syntetického popředí po bajtech; obloha se měnila jen za nimi. Denní kompozice na skutečném referenčním snímku Okružní mění jen jednobarevnou oblohu, terén ani objekty nepřegenerovává. **Unity import, Metal a výkonnost ve hře tím nejsou potvrzené.**
