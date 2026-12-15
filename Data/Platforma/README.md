# Nízké sedáky na platformě 14|15

[Produktový list správce 14|15](https://www.14-15.cz/wcd/docs/produktove-listy/platforma.pdf#page=1)
uvádí exteriérové sedáky 1 × 1 m na venkovní platformě mezi budovami 14 a 15.
To potvrzuje typ a měřítko, ne stálé rozmístění, výrobce, výšku ani
konkrétní detail. Geometrie, zaoblení, prkna, šrouby i zapuštěná ocelová
podnož jsou autorské. Bez převzatých fotografií, panoramat, log či textur.
Dva odstíny jsou pro hru: medově olejované dřevo a matný kouřový odstín.

Tři kusy tvoří malou klidovou sestavu při jižní straně herního
meziprostoru (tedy při severní fasádě muzea). Jsou ručně usazené na rovné
dlažbě v X/Z 164,85/243,45; 167,33/243,45 a 166,11/245,71, nikoli
deklarované skutečné souřadnice. Mezi přední dvojicí je 1,48 m.
V herní mřížce DMR se stopy nemění výškově: všechny leží na −4,60 m
v lokálním datu. Sedák má v místním herním měřítku asi 33 cm nad dlažbou.

Instalace vyžaduje obě platné sady geometrie, nezastavěnou dlažbu, výškový
rozptyl nejvýše 3,5 cm a volný okolní prostor. Při neúspěchu se neosadí
ani nedokončená sestava, ani neviditelné stěny. Jedna dávka meshů, jedna
dávka lokálních stínů a přesně jeden kolizní obrys na kus. Jde o volně stojící modulární
vybavení, ne součást dlažby. V tomto herním kroku je statické, bez
pohybové a sedací mechaniky. Starší lavičky, příjezdy,
stojan na kola, fasády, vstupy, dopravník ani dlažba se nemění.

Podklad: stejný [severní díl](../Survey/North.md) jako v běžné hře,
© [OpenStreetMap contributors](https://www.openstreetmap.org/copyright)
(ODbL 1.0); © ČÚZK DMR 5G (CC BY 4.0). Střed platformy, osa 110m
kontrolního průchodu, trasa davu a přístup k nástupištím zůstávají volné.

## Příkazy

Z kořene repozitáře, Blender 4.3.2:

```sh
blender -b --factory-startup --python-exit-code 1 -t 2 -P Data/Platforma/bake.py -- Build/Platforma/Platforma.blend
python3 Data/Platforma/verify.py
python3 Data/Survey/check-north.py
```

Nativní kontrola stejným playerem, který se používá pro test hry:

```sh
./build.command
./check.command platforma-a 1440 900 -platformSeatsCheck -platformSeatsBase -atmoTime 12:40 -atmoPause -atmoWeather dry -atmoWet 0 -batchmode
./check.command platforma-b 1440 900 -platformSeatsCheck -atmoTime 12:40 -atmoPause -atmoWeather dry -atmoWet 0 -batchmode
./check.command platforma-sever 1440 900 -north -batchmode
./check.command platforma-kola 1440 900 -cycleRacksProof -batchmode
```

Srovnání v Blenderu používá původní terén a síť fasád generovanou přímo
herním `SurveyBlock`, stejně jako údaje o kameře a umístění z herní
kontroly. Zakládá se na stejném výřezu, zorném poli a světle pro A/B.
`study.py --capture DIR` očekává export primitiv `street-<parcel>.txt`
a `b.log` s řádky `PLATFORMA frame` a `PLATFORMA piece`. Nativní příkazy
výše fungují bez zachycených primitiv. Blender diagnostika má vlastní
světlo a materiály; netvrdí, že jde o nativní záznam Unity, ani nezahrnuje
veškerý provoz či postavy.
