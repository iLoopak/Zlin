# Štefánikova × Školní · dva pěší přechody

U Univerzitního centra vedou dvě skutečná pěší křížení přes Štefánikovu. V předchozím herním podkladu už byly pěší osy i asfalt, ale přes čtyři nástupy pokračovala plná obruba a na vozovce nebyla žádná značka. Úprava otevírá jen tyto nástupy, na kraje dává nízké varovné a vodicí dlaždice a každý přechod značí pěti pruhy na asfaltu. Chodník plynule navazuje na stávající povrch, místo aby končil za druhou čárou obrubníku. Mezi dvěma dlažbami na jižní straně zůstal jehlovitý zbytek trávy dlouhý necelých 13 m při ploše 0,72 m². Uzavíráme jen tento výpočetní šev u [pěší spojky 1054214404](https://www.openstreetmap.org/way/1054214404), ne okolní záhony. Materiály zůstávají střídmé: šedá dlažba, asfalt a jediný barevný varovný pás.

## Podklad a omezení

- [OSM 256572441](https://www.openstreetmap.org/way/256572441) a [85567857](https://www.openstreetmap.org/way/85567857), oba protínají osu [40430015](https://www.openstreetmap.org/way/40430015). Odvozená data z místního výřezu v `centre.json.gz`; [© OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL 1.0.
- Statutární město Zlín, [C2X, přechod Štefánikova × Školní, 15b](https://www.zlin.eu/file/6a434e5c7678e4d9810bdb3e), červen 2026, str. 1–2. Dokument u Univerzitního centra dokládá oba přechody. Pracuje s plánem dočasných omezení, takže z něj nekopírujeme provizorní přechod, kužely, režim nebo umístění světel.
- ŠJů, [Štefánikova, zastávka Školní](https://commons.wikimedia.org/wiki/File:Zl%C3%ADn,_%C5%A0tef%C3%A1nikova,_zast%C3%A1vka_%C5%A0koln%C3%AD.jpg), 5. 3. 2024, Wikimedia Commons, [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Referenční dlažba a hrana u ulice, nikoli zdroj textur. Tón a šířka varovných dlaždic jsou vizuální interpretace pro hru, ne nová práce města.
- Výška přebírá existující [DMR 5G ČÚZK](../../Data/Survey/Centre.md). Výšky povrchu, asfalt, půdorysy, kolize a osy aut zůstávají stejné. Bake mění jen čtyři části obrub a uzavřený 0,72m² šev. Ten se do surové mapy promítá jen tam, kde obsahuje střed jejího půlmetrového vzorku, bez překreslení zbytku mapy. Značky a varovné pásy patří do malého zapečeného vizuálního kitu. Hra zde nerekonstruuje skutečné semafory.

## Reprodukce

```sh
python3 Data/Survey/centre.py
python3 Data/Survey/check-skolni.py
python3 Data/Survey/check-centre.py
./check.command skolni-po 1440 833 -centre -skolniFrames -atmoTime 12 -atmoWeather dry -atmoWet 0 -batchmode
```

`check-skolni.py --baseline PATH` přijímá adresář s odpovídajícím původním `Centre.bytes`. Ověří stejný asfalt, DMR, kolize parcel, stromy i lavičky. Současně změří jediný doplněný šev, jeho lokální změny v atlasu a čtyři zrušené úseky obrub. Deset pruhů leží na skutečných asfaltových trojúhelnících; jednotlivé dlaždice zůstávají jen na dlažbě.

Nativní režim má zachytit `skolni-01.png` a `skolni-02.png`, samostatně projít pěší kontrolní úseky a pak standardní okruh Centrem. `ŠKOLNÍ raw chart` prochází ještě před smazáním surových bajtů. Srovnávací Blenderové obrázky jsou geometrické náhledy stejným objektivem v každém páru (bez postav a Unity materiálů), nikoli screenshoty hotové hry.
