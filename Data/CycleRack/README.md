# Stojan u budovy 14

Fiktivní detail ve výklenku východně od jižního výstupku muzea. Umístění
nevychází z evidence stojanů. Dvojice obručí sdílí jeden ocelový práh.
Petrolejové kolo má přímou horní trubku a zadní nosič, medové nízký nástup,
zvednutá řídítka, blatníky a košík. Všechny tvary i barvy vznikly pro hru.

`InstituteSquare` načte jeden ZCK1 přes `Forms.LoadKit`. Teprve po úspěšném
načtení přidá pevnou překážku 4,00 × 0,64 m se středem X 160,35 a Z 216,28.
Export už obsahuje výšku [severního dílu](../Survey/North.md) plus 10 cm
jako `Ground`. Každé kolo se naklání jako celek podle výšek pod plášti.
Při změně terénu je třeba export obnovit.

Z kořene repozitáře s Blenderem 4.5.17 a Pythonem s NumPy a Shapely 2.x

```sh
blender -b -t 2 --factory-startup --python-exit-code 1 --python Data/CycleRack/bake.py -- --preview
python3 Data/CycleRack/check.py
python3 Data/Furniture/audit.py
python3 Data/Survey/check-north.py
python3 Data/Survey/check-joins.py
python3 Data/CornerKit/check.py
```

Bez `-- --preview` vznikne jen herní soubor. Volba pro Blender uloží do
`Build/CycleRack/` pracovní scénu a páry `before` / `after` ze stejné kamery.
`eye` má výšku očí 1,62 m nad chodníkem. `play` a `close` vycházejí z
`Follow.cs` pro stojící postavu v (161,11, 208,30), svislé zorné pole 38°,
nulové otočení hráčovy kamery a přiblížení 1,00 a 0,63. Pro měřítko slouží
přímo trojúhelníky z `North.bytes` a výřez fasády podle `SurveyBlock.cs`.
Náhled používá vlastní denní světlo a vynechává provoz, postavy a další
vybavení ulice. Vzhled v Unity vyžaduje samostatnou kontrolu.
