# Nádvoří Kongresového a Univerzitního centra

Úzká oprava povrchu v `93679c0`. Mezi dvěma oblými stavbami má být souvislá pěší dlažba, ne velké jednolité travnaté pole. Oprava navazuje na již použitý světle šedý `Stone` (0xb6aca8) okolo plochy: stejné natočení dlaždic, rastr, spáry a střídání odstínů jako na okolním chodníku, nikoli nová plocha asfaltu.

## Rozlišení reálných ploch

- [Oficiální snímek Univerzity Tomáše Bati publikovaný v červnu 2018](https://zpravy.utb.cz/2018/06/08/univerzita-tomase-bati-patri-k-nejlepsim-svetovym-skolam-3-tisicileti/), [detail fotografie UC3](https://zpravy.utb.cz/wp-content/uploads/2018/06/UC3-1080x675.jpg), a [městský podklad o veřejném prostoru, s. 30](https://www.zlin.eu/file/6265fceb0b4f0000b300c8c7#page=30) ukazují dlážděný prostor mezi Kongresovým centrem a rektorátem. Dokládají funkci a typ povrchu, ne přesný výrobek, rozměr kamene ani čas pořízení univerzitního snímku.
- [Zlínský architektonický manuál – Gahurův prospekt](https://zam.zlin.eu/objekt/15-gahuruv-prospekt) dokumentuje opravdový zelený pás jako samostatný celek. Neslučuji s ním dvůr u dvou budov.
- [Pěší polygon OSM 768737632](https://www.openstreetmap.org/way/768737632) v [existujícím výřezu Centre](Centre.md) vymezuje sousední pruh navigace, ale nezahrnul celý zpevněný prostor. V tomto místě původní vrstvy vykreslily nezakrytou plochu jako trávu. Průchod a rampa [40671844](https://www.openstreetmap.org/way/40671844) se nijak nepřekreslují. Snímky slouží jen ke kontrole, žádné jejich pixely ani textury nejsou v modelu.

## Přesný rozsah

- `Centre.bytes` SHA-256 `53867dc69fbeca2423a023c58a34aa1022ef8e8adf3b7012ac6d98e2909a473d`. Z 45 467 trojúhelníků trávy vybrán jediný hranově souvislý ostrov, jehož vnitřním bodem je `(431.03,-139.14)` ([OSM 992670809](https://www.openstreetmap.org/node/992670809)).
- 237 trojúhelníků, plocha 989,6834 m², X=410,62045…445,29330, Z=−160,30507…−108,05378. Hash seřazených nulových indexů jako LE int32: `a96f0079846454a8492ad476571afbcda6d9baff8fada47bff53a3bd2baeb48b`. Žádný plošný překryv se silnicí, sousední dlažbou ani parkováním.
- Mění se pouze příznak materiálu a barva stávajících trojúhelníků. Při nesouhlasícím otisku podkladů, referenčním režimu nebo přepínači `-kucForecourtOriginal` zůstane původní povrch. Žádné nové vrcholy, materiály, renderery, mapová či kolizní data, úpravy terénu, dveří, rampy, fontány, mobiliáře, textů, navigace nebo vedlejšího prospektu. Sémantická vrstva mapy (a chování navázané na ni) je úmyslně beze změny.

## Ověření

```sh
python3 Data/Survey/check-kuc-forecourt.py
./build.command
./check.command kuc-pred 1440 833 -civicVisualCheck -kucForecourtOriginal -atmoTime 12:40 -atmoWeather dry -atmoWet 0 -batchmode
./check.command kuc-po 1440 833 -civicVisualCheck -atmoTime 12:40 -atmoWeather dry -atmoWet 0 -batchmode
```

Stávající kontrola pořídí stejný pohled přes předprostor a snímek z vyvýšené kamery. Nově ověřuje i průchod se stávajícím `Solid()` od dlážděného napojení `(410.4,-137.46)` přes `(415.3,-137.5),(430,-138),(461,-138)` k `(461.2,-149)` u U13. Délka podle souřadnic je 61,61 m, nejmenší zjištěný odstup od balených překážek je 2,81 m, max. podélný sklon 7,58 %. `-civicVisualCheck` má hlásit 0 nebo 237 přemapovaných tváří a projít v obou režimech. Předchozí kamera i mapa beze změny.

Kontrola Pythonem staví masku přímo z hran, čte skutečnou DMR výšku a testuje překryvy a trasu z dat. Izolovaný .NET test spustil skutečný čteč a výměnu materiálu, sestavil herní modely obou budov a prošel trasu se zástupnými Unity API. A/B dump má bitově shodné souřadnice, sítě budov a balené statické kolize; změnilo se přesně 237 dvojic tag/barva. Negativní test stejné délky souboru s jediným měněným bajtem nechal dvůr původní. Obrázky jsou srovnání v Blenderu nad těmito exportovanými herními sítěmi, nikoli nové screenshoty Unity. Nativní Unity/Metal, dynamický provoz a přesná podoba shaderu zde nejsou znovu otestované.
