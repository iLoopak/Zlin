> Výchozí hra: spojka je po ověření nativní trasy zapnutá. `-brezWalkOriginal` ji dočasně vypíná. Vozovka Březnické se nemění.

# Březnická · západní pěší spojka

První jihozápadní výplň mezi dvěma skutečnými pěšími vstupy, nikoli nová
silnice ani otevření okolí památníku. **745,1 m² hratelně** uvnitř rámu,
**7 696 m² zpracovaného terénu** včetně nehratelného okolí a náhrady
několika místních travnatých buněk pod skutečnou dlažbou.

- Od západního chodníku [766490247](https://www.openstreetmap.org/way/766490247)
  přes společný uzel do dlážděné pěší/cyklo cesty
  [1457495665](https://www.openstreetmap.org/way/1457495665), zpět
  k původnímu městu přes [1031937684](https://www.openstreetmap.org/way/1031937684).
  Obě cyklostezky jsou v OSM zároveň označeny `foot=designated`.
  Původní hratelné vstupy jsou přibližně X −28,28 / Z −22 a
  X 86 / Z −43,15. Vyznačeny jen skutečné pěšiny, ne uzavřený park.
- Linie [162583794](https://www.openstreetmap.org/way/162583794) je
  pokračující třípruhová Březnická. Neprodlužuje se řízení aut k hraně
  atlasu a nevytváří se umělá slepá silnice. Bez úprav kolejí, vody,
  památníku, sochy u X 99 / Z −35, dopravy, domů nebo původní vozovky.
  Další odbočky na jihozápad se zatím neotevírají.
- Lokální podklad doplňuje chybějící obdélník X −48…60 / Z −108…−40.
  Na východ od X 60 až po X 84 se překreslí jen buňky pod pěšinou.
  Výšky stávajícího východního podkladu zůstávají stejné. Na severním
  a východním řezu jsou přesně stejné hodnoty původního Site.
  Materiál dlážděných částí odpovídá `surface=sett`, u netagované
  pěšiny není konkrétní dlažba tvrzením o skutečnosti. Šířka na
  spojích vychází z existujících herních sítí. Šest orientačních
  korun je odvozeno z rozdílu DMP–DMR mimo trasu, ne zaměření stromů.
- Původní výškové vzorky mimo nový výřez, sítě vozovky, kolize a soubory
  `Site.bytes`, `North.bytes`, `Centre.bytes` a `Slope.bytes` zůstávají
  bitově shodné. Změněný hash Site nebo neplatný nový balíček vrátí
  obě původní hranice, žádný částečný přepis atlasu.

## Zdroj a licence

Výřez 14. 12. 2026: © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright)
z [mapového API](https://api.openstreetmap.org/api/0.6/map?bbox=17.6570731,49.2209244,17.6603655,49.2229147).
`breznicka-walk.json.gz` a `BreznickaWalk.bytes` jsou odvozenou
databází pod [ODbL 1.0](https://opendatacommons.org/licenses/odbl/1-0/).
Uloženy jsou jen nutné tvary a veřejné popisné vlastnosti bez adres,
editorských metadat a fotografií.

© ČÚZK [DMR 5G](https://ags.cuzk.gov.cz/arcgis2/rest/services/dmr5g/ImageServer) /
[DMP 1G](https://ags.cuzk.gov.cz/arcgis2/rest/services/dmp1g/ImageServer)
[CC BY 4.0](https://creativecommons.org/licenses/by/4.0/).
ExportImage, `bbox=1965575,6312434,1965944,6312767`,
`bboxSR=imageSR=3857`, `size=369,333`, `format=tiff`, `pixelType=F32`,
`interpolation=RSP_BilinearInterpolation`. Zachován jen odvozený
výškopis po 4 m a šest orientačních bodů korun.
Původní terén: [Site – odvození a oba zdroje](../Survey/README.md#zdroje-práva-a-opakování).
Žádné rastrové mapy ani textury z Mapy.com.

## Opakování a kontrola

Python, Shapely 2.1, NumPy, Pillow a pyproj:

~~~sh
python3 Data/Adjacent/breznicka_walk.py --verify
python3 Data/Adjacent/check-breznicka-walk.py
~~~

Pro obnovu použij `breznicka_walk.py --source DIR` se soubory
`sw.osm`, `sw-dmr5g.tif` a `sw-dmp.tif`; výroba z uložených podkladů
funguje bez sítě. Spoje zapečené dlažby na Z −40 a X 84 vycházejí
4,318 m a 6,324 m na obou stranách s nulovou měřenou mezerou.
34 severních a 18 východních vzorků se shoduje po bitech.
Zkouška skutečné chůze začíná na starém chodníku před hranicí,
ale za stávajícím mobiliářem; oběma směry přechází stejná napojení.

Na Macu, z kořene herního repozitáře:

~~~sh
./build.command
./check.command brez-walk-pred 1440 833 -fast -brezWalkProof -brezWalkBase
./check.command brez-walk 1440 833 -fast -brezWalkProof
~~~

Shodné záběry: `01-zapadni-styk`, `02-oblouk-na-svahu`,
`03-vychodni-navrat`. `-brezWalkOriginal` a `-classicMap`
ponechají spojku zavřenou. Offline C# kontrola používá zástupná
Unity API; diagnostický render ověřuje povrchy a styk sítí,
ne nativní světlo, stíny nebo čas snímku.

## Pokládka v ostrém oblouku

Dlažba věrně navazuje na osy existujících ramen; není to změna
zaměřeného půdorysu. Uzel X 56,6124 / Z −92,2548 odděluje
přímé západní řady a východní oblouk (R 46,77 m), který plynule
přejde do tečny. Rozměr 600 × 400 mm je stejný na obou ramenech.
Délka každé soustředné řady vychází z jejího poloměru, takže se
kostky uvnitř oblouku nemačkají a jejich líc se na vnější straně
nerozpíná. Směr se v ostrém uzlu změní v pokosu širokém 320 mm,
ne plynulým zkroucením dlaždic. Vzhled pokládky je autorský,
nikoli tvrzení o přesném rozměru reálných kamenů.

Pouze dvě dlažební vrstvy tohoto výřezu dostanou vlastní příznak
v existujícím shaderu. Vrcholy, výškopis, atlas i kolize jsou
stejné. Jiný platný balíček si kvůli bezpečnosti ponechá starou
pokládku; neplatná data nadále vypínají celý výřez. Ostatní
kámen a chodníky nejsou dotčené.

Stejná kamera a stejný terén, levá varianta se starou pokládkou:

~~~sh
./build.command
./check.command brez-pavers-before 1440 833 -fast -brezWalkProof -brezWalkPavingDetail -brezWalkWorldStone
./check.command brez-pavers-after 1440 833 -fast -brezWalkProof -brezWalkPavingDetail
~~~

Podstatná dvojice je `02-oblouk-na-svahu`; detail používá stejné
přiblížení tohoto záběru v obou variantách. Oba průchody i ostatní kamery
následují stejně. Pro porovnání dálky spusť tytéž příkazy bez
`-brezWalkPavingDetail`.
