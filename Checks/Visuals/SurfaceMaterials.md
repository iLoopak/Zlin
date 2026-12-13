# Městské povrchy • Dusk

[World.cs](../../District/Assets/Scripts/World.cs) při sestavení města jednou přiřadí čtyři mapy společnému materiálu [Dusk](../../District/Assets/Resources/Dusk.shader). Nevznikají další materiály, geometrie ani kamery. Barvy v meshi, značky povrchu, průjezdnost a zvuky kroků se nemění.

- Vozovka a parkovací pás mají značku `Road`. Barvu `494850` vozovky a `53515a` mostu odlišuje od světlejšího `666677` stání a vjezdů původní paleta, ne poloha na mapě. U stání je zrno hrubší, pojivo teplejší a odlesk oblohy slabší. Zdroje dávají jas zrna (2,1 m, na stání 2,7 m) a stopy opotřebení (30 m), ne hotové nasvícení. Nátěr přebírá jen zrno. Voda, světelné kužely a stíny zůstávají dynamické.
- Cihly mají vazbu 6 × 20 na 1,8 m (modul 300 × 90 mm). Textura sleduje rovinu zdi i mimo hlavní osy. Po čtyřech řadách mění fázi o celé cihly a dvojice řad; krok nemění mip. Barvu budovy dál určuje původní paleta. Normála ovlivňuje jen přímé světlo, déšť tmaví hlavně sokl.
- Dlažba je počítaná v metrech, bez další textury: 600 × 400 nebo 500 × 400 mm, spára 9 mm, zkosení 8 mm na každé straně. Za mokra voda tmaví i okraj dlaždice. Na svislých plochách a parapetech nejsou dlažební spáry; pásy střech mají vlastní spoje.

## Soubory a licence

[Surfaces](../../District/Assets/Resources/Surfaces) obsahuje původní JPG Poly Haven, 1024 × 1024, celkem 3 150 855 B. [Licence Poly Haven](https://polyhaven.com/license): [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/). Původní zdroje:

- [Clean Asphalt](https://polyhaven.com/a/clean_asphalt), Dimitrios Savva • [barva](https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/clean_asphalt/clean_asphalt_diff_1k.jpg)
- [Aerial Asphalt 01](https://polyhaven.com/a/aerial_asphalt_01), Rob Tuytel • [barva](https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/aerial_asphalt_01/aerial_asphalt_01_diff_1k.jpg)
- [Red Brick](https://polyhaven.com/a/red_brick), Rob Tuytel • [barva](https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/red_brick/red_brick_diff_1k.jpg) a [normála OpenGL](https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/red_brick/red_brick_nor_gl_1k.jpg)

Barvy se načítají jako sRGB, normála jako lineární data RGB bez převodu Unity na normal mapu. Všechny mapy mají mipmapy, opakování, trilineární filtr a anizotropii 4. Velikost v paměti závisí na formátu cílové platformy. SHA-256 zdrojů:

```text
28bfd71288b364f825e0feb750e487410422d80bf3c31d32da01cae3bf085b58  aerial_asphalt_01_diff_1k.jpg
ddf9224e9cfa3eb2998d9097e4cd34bd3630c85e0e6798e5a0a000415a684083  clean_asphalt_diff_1k.jpg
6dea3a2b5a3185ff48d299d182c405a9f787129d79677792db6de4afd81c47f6  red_brick_diff_1k.jpg
99bd2c60dfdb02b011cc3551bd9ab51d9b0be2807e3ba8f7a53c8a4c945b2f87  red_brick_nor_gl_1k.jpg
```

## Porovnání v přehrávači na Macu

Spusť stejné příkazy ve dvou samostatných checkoutech (základ `0b9fe2c` a nový shader). Přepínač `-referenceDistrict` původní shader neobnovuje.

```sh
./build.command
./check.command material-den 1440 833 -kitBench -edgeAA smaa -atmoTime 12 -atmoWeather dry -atmoWet 0
./check.command material-noc 1440 833 -kitBench -edgeAA smaa -atmoTime 23 -atmoWeather dry -atmoWet 0
./check.command material-dest 1440 833 -kitBench -edgeAA smaa -atmoTime 12 -atmoWeather rain -atmoWet 1
```

Zkontroluj `ROUTE PASS`, chybějící mapy, chyby kompilace, medián a P95. Srovnej v měřítku 1:1 AtlasBays (stání), Ranni a Factory22 (cihly a sokl), Desata (přechod) a Prace (dlažba). V běžné hře navíc projeď Zarámí kolem (672, 242). Stání má zůstat odlišitelné od průjezdního pruhu i večer, ale bez svítivě modrého pásu. Při pohybu kamery se nesmějí posouvat spáry ani zrno. Vykreslení izolovaných povrchů mimo Unity neověří import, Metal, stíny celé scény ani čas snímku.
