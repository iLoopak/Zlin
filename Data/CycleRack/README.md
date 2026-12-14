# Stojany na kola

Původní dvojice stojí ve výklenku východně od jižního výstupku muzea.
Všech pět míst je fiktivních. Dvojice obručí sdílí jeden ocelový práh.
Petrolejové kolo má přímou horní trubku a zadní nosič, medové nízký nástup,
zvednutá řídítka, blatníky a košík. Všechny tvary i barvy vznikly pro hru.

`InstituteSquare` načte jeden ZCK1 přes `Forms.AppendKit`. Teprve po úspěšném
načtení přidá pevnou překážku 4,00 × 0,64 m se středem X 160,35 a Z 216,28.
Export už obsahuje výšku [severního dílu](../Survey/North.md) plus 10 cm
jako `Ground`. Každé kolo se naklání jako celek podle výšek pod plášti.
Při změně terénu je třeba export obnovit.

## Další stanoviště

[`CycleRacks.cs`](../../District/Assets/Scripts/CycleRacks.cs) skládá čtyři
další kusy ze stejných vrcholů. Každý dostane vlastní renderer. Prázdné
místo má kolizi jen podél ocelového prahu, obsazené i přes šířku řídítek.

| Místo ve hře | X / Z v metrech | Obsazení | Trojúhelníky |
| --- | --- | --- | ---: |
| UTB, severní strana | 258 / 242,35 | cihlové kolo s košíkem | 4 210 |
| Kongresové centrum, jižní výklenek | 461,7 / −128,63 | šalvějové a vínové kolo proti sobě | 7 128 |
| Sad Svobody, okraj plochy u zámku | 506,7 / 214,15 | modré kolo s nosičem | 3 722 |
| Kino, západní strana | 815,15 / 180 | prázdný stojan | 804 |

Při novém exportu zachovat pořadí stojan, přímý rám, nízký nástup.
`check.py` hlídá rozsahy vrcholů a indexů pro každou část, velikost
souboru a volné místo na [severu](../Survey/North.md) i v
[centru](../Survey/Centre.md). Po změně topologie upravit i rozsahy
v `RackAt`. Kola se otáčejí podle rozdílu sklonů mezi původní a novou
dvojicí dotykových bodů. Výšky patek se přepočítávají samostatně.

## Obnova a kontrola

Příkazy se spouštějí z kořene repozitáře. Pro export stačí Blender 4.5.17.
Kontroly používají Python s knihovnami z [podkladů centra](../Survey/Centre.md).

```sh
blender -b -t 2 --factory-startup --python-exit-code 1 --python Data/CycleRack/bake.py -- --preview
python3 Data/CycleRack/check.py
python3 Data/Furniture/audit.py
python3 Data/Survey/check-north.py
python3 Data/Survey/check-centre.py
python3 Data/Survey/check-joins.py
python3 Data/CornerKit/check.py
```

Bez `-- --preview` vznikne jen herní soubor. Volba pro Blender uloží do
`Build/CycleRack/` pracovní scénu původního stojanu u budovy 14 a páry `before` / `after` ze stejné kamery.
`eye` má výšku očí 1,62 m nad chodníkem. `play` a `close` vycházejí z
`Follow.cs` pro stojící postavu v (161,11, 208,30), svislé zorné pole 38°,
nulové otočení hráčovy kamery a přiblížení 1,00 a 0,63. Pro měřítko slouží
přímo trojúhelníky z `North.bytes` a výřez fasády podle `SurveyBlock.cs`.
Náhled používá vlastní denní světlo a vynechává provoz, postavy a další
vybavení ulice. Vzhled v Unity vyžaduje samostatnou kontrolu.
