# Atlas a navazující ulice · ověření v přehrávači Unity

[Zdroj geometrie a její obnova v Blenderu](../../Data/CornerKit/README.md) · [Podklady a rozsah mapy](../../Data/Survey/Prace.md)

Spusť `./build.command` v kořeni projektu na Macu. Pro porovnání stačí **jediný build**. V obou bězích zůstávají stejné materiály, počasí, provoz a kamera. `-referenceDistrict` funguje jen v testu: použije původní procedurální průčelí, přechody, signalizaci a místní světla bez nových detailů. Nesimuluje starší verzi celé hry. Při chybějícím či neplatném balíčku hra zachová původní geometrii příslušného místa; test nové varianty takový stav odmítne.

## Snímky a časy

Zvol dosud nepoužité názvy složek. Zavři ostatní náročné aplikace a během běhu neměň velikost okna ani zobrazení HUD.

```sh
./check.command den-A 1280 720 -kitBench -referenceDistrict -atmoTime 12 -atmoWeather dry -atmoWet 0
./check.command den-B 1280 720 -kitBench -atmoTime 12 -atmoWeather dry -atmoWet 0
./check.command vecer-A 1280 720 -kitBench -referenceDistrict -atmoTime 20:05 -atmoWeather dry -atmoWet 1
./check.command vecer-B 1280 720 -kitBench -atmoTime 20:05 -atmoWeather dry -atmoWet 1
```

Výstup je v `Checks/<název>/`. Ověř v `player.log` shodný řádek `DEVICE`, u A `reference=True Atlas=False district=False`, u B `reference=False Atlas=True district=True` a nakonec `ROUTE PASS`. Večer je mokro po dešti, žádné právě padající kapky. Každé z 12 míst má PNG a samostatný TXT s 240 intervaly v milisekundách po 60 snímcích zahřátí. Porovnej medián a P95 u stejných míst. Měření zahrnuje čekání na limit FPS, nikoli izolovaný čas GPU. Snímky se pořizují až po měření.

| Snímky | Co ověřit |
|---|---|
| AtlasBays, AtlasCrossing | Napojení čtyř západních polí, svislé hrany, sokl, hloubka skla, večerní světlo. Žádné zdvojené pruhy, reliéf ani blikající plochy. |
| Tower21, Ranni, Factory22 | Čitelné postavy a vstup, odkrytá kavárna, rozdíly v rastru spodních oken. |
| Desata, Street12, Signals | Přechod, běžná ulice u budovy 12 a stínítka semaforů u Březnické. |
| Prace, Trznice, Obchod, ObchodOrbit | Přehled v okolí náměstí, výlohy a římsy bez prolínání. Jen poslední záběr otáčí běžnou herní kameru k severnímu průčelí Obchodního domu; zoom je všude 1×. |

## Souvislá trasa přes přechod

```sh
./check.command trasa-A 1280 720 -atlasRoute -referenceDistrict -atmoTime 20:05 -atmoWeather dry -atmoWet 1
./check.command trasa-B 1280 720 -atlasRoute -atmoTime 20:05 -atmoWeather dry -atmoWet 1
diff <(grep '^ATLAS frame=' Checks/trasa-A/player.log) <(grep '^ATLAS frame=' Checks/trasa-B/player.log)
```

Před prvním snímkem se nastaví výchozí pozice hráče a zaparkovaného vozu. Potom test posílá pouze herní vstupy: pěšky přes přechod, nastoupit, projet stejným přechodem, odbočit do parkovací uličky, zastavit a vystoupit. Trasa nepřemisťuje hráče mezi záběry a nevypíná provoz. Oba běhy mají deset kontrolních snímků, `diff` v zsh nebo bashi má být prázdný a oba protokoly musí končit výsledkem `ROUTE PASS – Atlas`. Nejde o zkoušku fyzické klávesnice.

Pro plný záznam nahraď `-atlasRoute` přepínačem `-recordAtlas` a použij novou složku. Každý běh ukládá 750 PNG, takže předem zkontroluj volné místo. Například pro upravenou scénu:

```sh
./check.command film-B 1280 720 -recordAtlas -atmoTime 20:05 -atmoWeather dry -atmoWet 1
ffmpeg -framerate 30 -start_number 0 -i Checks/film-B/atlas%04d.png -frames:v 750 -c:v libx264 -crf 18 -pix_fmt yuv420p -movflags +faststart Checks/film-B/atlas.mp4
```

Výsledkem má být 25 sekund bez střihů a zvuku (tři simulační kroky za snímek). Při nahrávání se vynucuje 30 snímků za sekundu herního času; výkon měř odděleně přes `-kitBench`.

**Bez okna na Macu:** přidej `-batchmode` na konec příkazu. Přehrávač vyžaduje aktivní grafické zařízení, tedy bez `-nographics`. V tomto režimu v každém snímku explicitně žádá URP o vykreslení stejné herní kamery do textury, bez překryvu IMGUI (HUD, mapa a nápověda). Rozměry cíle udává řádek `CAPTURE offscreen`; nemíchej takové měření s oknem. Černý výstup je chyba, nikoli úspěšný test.
