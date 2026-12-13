# Březnická · přechody přes cyklostezku

Krátké pruhy v pravém dolním rohu záběru `04-kolona` nebyly omylem v poloze. V herních souřadnicích jde o uzel kolem (103,25; −13,73), [OSM 493786495](https://www.openstreetmap.org/node/493786495), kde pěší odbočka kříží dvousměrnou cyklostezku. Chybou byla podoba: čtyři stejně dlouhé bílé pruhy přes jednolitý světlý chodník. Západní místo má dva široké inserty v tmavém cyklistickém pásu, bílá kola a směrové šipky, a úzký dělicí pruh z drobných kostek. Stejná logika zachovává přechod na východě u [OSM 430249745](https://www.openstreetmap.org/node/430249745). Šířky a konce detailovaného úseku jsou přizpůsobené existujícímu hernímu povrchu.

## Podklady a hranice rekonstrukce

- ŠJů, [stezka a západní přístup k přechodu](https://commons.wikimedia.org/wiki/File:Zl%C3%ADn,_t%C5%99%C3%ADda_Tom%C3%A1%C5%A1e_Bati,_n%C3%A1m%C4%9Bst%C3%AD_Pr%C3%A1ce,_stezka,_p%C5%99echod_B%C5%99eznick%C3%A9.jpg), 3. 5. 2016, Wikimedia Commons, [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Je vidět dvojice obdélníků pouze přes cyklistický pás, dělicí kameny, šipky a kola.
- ŠJů, [přes Březnickou k Tržnici](https://commons.wikimedia.org/wiki/File:Zl%C3%ADn,_n%C3%A1m%C4%9Bst%C3%AD_Pr%C3%A1ce,_p%C5%99es_B%C5%99eznickou.jpg), 7. 3. 2024, Wikimedia Commons, CC BY 4.0. Potvrzuje oddělené vedení a vedlejší cyklistické značení přes vozovku. Ortofoto [ČÚZK](../../Data/Survey/README.md) potvrzuje také krátký východní přechod přes cyklostezku; ze snímku nepřebíráme texturu.
- Statutární město Zlín, [C2X č. 18, Březnická × tř. T. Bati](https://www.zlin.eu/file/68b56fb5b09dec992f0514fd), 2025, str. 1–2. I během prací zůstal pěší přechod, zatímco dělená cyklostezka měla dočasně končit před křižovatkou. Příloha je plán **dočasného** provozu; nepřejímáme jej jako stav po opravě nebo jako časování světel.
- [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL 1.0, cesty [356709573](https://www.openstreetmap.org/way/356709573), [1031937683](https://www.openstreetmap.org/way/1031937683), [356709572](https://www.openstreetmap.org/way/356709572), [36994957](https://www.openstreetmap.org/way/36994957) a [313049315](https://www.openstreetmap.org/way/313049315), z výřezu v repozitáři. Body křivek v metrech používají stejnou projekci jako `Site.bytes`. Fotografie sloužily k vizuálnímu ověření, žádné jejich pixely nejsou v assetu.

Oba okraje chodníku, jeho DMR, obruby, kolize, osy vozidel a hlavy světel se nemění. Velká zebra i její varovná dlažba zůstaly z původního kitu. Vedlejší dvojice řad na vozovce teď končí v hranicích asfaltu. Je to herní geometrie, ne snímek skutečného signalizačního režimu ani kompletní přestavba ostrůvku. Používá stávající materiály a dlaždice vykreslení; nepřidává nový shader, světla ani samostatný dynamický objekt.

## Ověření

```sh
blender -b --factory-startup --python-exit-code 1 --python Data/CornerKit/build.py
python3 Data/CornerKit/check.py
./check.command breznicka-po 1440 833 -signalCheck -atmoTime 12 -atmoWeather dry -atmoWet 0 -batchmode
```

První dva příkazy kontrolují skutečný export: tmavý pás a obě dvojice krátkých bílých pásů jen na zapečeném povrchu cyklostezky, drobné pruhy přes hlavní vozovku jen na asfaltu, a výšku uvnitř existujících triangulovaných ploch. Přiložený Blenderový pár je geometrická simulace se srovnatelnou hořejší kamerou, nikoli snímek z Unity ani kontrola shaderů Metal.

V nativním logu musí projít `SIGNALS raw chart` i celý `ROUTE PASS – Březnická`. První kontrola probíhá ještě před uvolněním surových bajtů mapy. Druhá používá normální provoz, ověřuje, že čela auta a trolejbusu stojí za vlastní příčnou čarou a že se oba po zelené rozjedou. `04-kolona.png` je reprodukce západního pohledu, `03-prechod.png` zobrazuje hlavní přechod a `05-Breznicka.png` jeho okolí. Porovnejte s odpovídajícími záběry z předchozího buildu za stejného počasí.
