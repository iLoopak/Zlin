# S1 | První blok za Slunečnou

První položka z [devíti](Backlog.md), nikoli celé Jižní Svahy. Ze
zastávky pokračuje skutečná Okružní a severní pěšina do první obytné
skupiny. Otevírá se **24 552 m²** dříve pouze pohledového svahu, X =
646…778, Z = 904…1090. Dříve nehratelný povrch nebyl prázdný: používá se
beze změny přiléhající část původního Slope/Slunecna, nevzniká nový
asfalt nebo chodník přes trávu. Dobře navazující trojúhelníky mají i
stejnou výšku. Minimapová úprava přepisuje starou hranu X=646 pouze
ve vymezeném obdélníku a malém lemu. Skutečné gesto jízdy/chůze
nepřepisuje souřadnice hráče.

- Tři obytné obrysy `55976034`, `55976048`, `55976049` mají vlastní
  tvarované fasády. První dva se předtím řezaly v X=668; nyní mají jeden
  souvislý obrys, stejný výškový odhad a jeden střešní plášť. Nové
  vrstvené obruby, odlišně zasklené lodžie, plastické zábradlí, rámy a
  čitelné portály jsou **autorská interpretace stylu**. Vstupy soukromých
  domů zůstávají uzavřené; nad rámec parcel nedoplňujeme fiktivní zkratku.
- Pět nízkých pásů trav je jen v bezpečných kapsách stávajících trávníků,
  ne nový typ terénu nebo překážek. Stávající lavičky, průchody i koruny
  zůstávají. Tři noví chodci používají prověřený okruh po zakreslených
  pěšinách. Bez posunu nebo výměny stávajících postav.
- Jezdec/trasa parkoviště nejsou vymyšlené na hraně mapy. Pojízdná
  osa jde oběma směry. Linka 9 projede i novým rozsahem a vrací se jen
  z pohledového vnějšího úseku, 132,8 m východně od hratelné hrany.
  Navazující dlaždice do X=924 má šest nízkodetailních obrysů domů,
  přirozeně pokračující silnici a reliéf. Zůstává kulisou; minimapa ani
  povolený pohyb se přes ni nerozšíří.

## Reprodukce

Načtené výřezy OSM a licenční informace v [zásobníku](Backlog.md).
© [OpenStreetMap contributors](https://www.openstreetmap.org/copyright)
(`slunecna-runout.json.gz`, `SlunecnaPlay.bytes` a
`SlunecnaRunout.bytes` odvozenou databází pod ODbL 1.0).
© ČÚZK DMR 5G a DMP, CC BY 4.0, stejné TIFF F32 a nulová výška jako
[stávající Svahy](../Survey/Slope.md#původ-dat); žádná ortofota ani cizí
značky. Poslední sloupec dřívější dlaždice se přenáší bitově shodně
do nového výřezu. Podklady pro běžný offline build jsou už v repozitáři;
výjimečná obnova používá `--source DIR` se `svah.osm`, `svah-dmr5g.tif`
a `svah-dmp.tif`. Nativní podklady k vykreslení mají dohromady
přibližně 296 kB.

```sh
python3 Data/Adjacent/slunecna.py
python3 Data/Adjacent/check-slunecna.py
./build.command
./check.command svah-a 1440 833 -slunecnaProof -slunecnaBase -atmoTime 12:40 -atmoWeather dry -atmoWet 0 -batchmode
./check.command svah-b 1440 833 -slunecnaProof -atmoTime 12:40 -atmoWeather dry -atmoWet 0 -batchmode
./check.command svah-regrese 1280 720 -svahy -atmoTime 18:50 -atmoWeather rain -atmoWet 1 -batchmode
```

Ověření přesných balíčků, nikoli nově odhadnutého povrchu: 6 942
trojúhelníků pohledové dlaždice, styk dvou výškových profilů bez jediné
změněné výšky; na X=668 rozdíl průřezu pěšiny 0,001 m a vozovky
0,000 m, na X=808 oba průřezy shodné po zaokrouhlení na milimetry.
Pěší trasa 132,3 m (max. 8,3 %), východní jízda 130,9 m (7,5 %),
západní 131,1 m (8,1 %). Nejde o měření veřejné bezbariérovosti mimo hru.

Zkouška skutečné herní simulace pod .NET 8 se zástupnými Unity API
prošla oběma směry pěšky i autem bez kontaktů. Starší test prošel most
za 72,7 s, obě původní jízdy (217,6 a 223,2 s) i všech šest zastavení
linky 9, rovněž bez kontaktů. Tato zkouška měří pravidla pohybu,
neprůchodnost, nikoli Unity snímkování či dopad shaderu. Před publikací
zkontrolovat shodné výřezy `01-spoj`, `02-blok`, `03-silnice` v běžné
herní kameře, odlehlý přechod do kulisy, živý provoz po celém novém
otevřeném úseku a kompletní mostovou regresi `-svahy`.
