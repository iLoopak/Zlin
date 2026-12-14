# Linka 9: výstup a nástup

Na stávající devítce se při stání fyzicky rozjíždějí obě křídla dveří.
Dřív se měnil jen stav zastávky a přehrál zvuk. Doba stání, znamení před
zavřením, trasa, jízdní rychlost i kolizní obálka zůstávají stejné.

Cestující nejprve nechá druhého vystoupit. Každý se pohybuje po své straně
stejného průchodu, za prahem přejde na místní sklon terénu. Přední dveře
u označníku zůstávají volné. Vystupující po odjezdu zůstane na nástupišti;
žádné mizení na chodníku. Jde o místní komparz, ne počítání lidí ve voze,
přepravu hráče nebo změnu příběhové šestky.

| Nástupiště ve směru jízdy | Dvojice výstup/nástup s dlažbou z 1ed7404 |
|---|---:|
| Náměstí Míru 56/1 | 2 |
| U Zámku 112/2 | 0 |
| Čepkov 24/2 | 0 |
| Pod Babou 73/2 | 1 |
| Družstevní 16/2 | 1 |
| Slunečná 93/2 | 2 |

U Zámku a na Čepkově mezi vozem a nástupištěm zbývá příliš široká část
vozovky. Dveře se otevřou, ale lidé tam nepřebíhají jízdní pruh. Se starší
mapou 8f026c0 vyhoví jen střední dveře na Míru a oboje na Slunečné. Místa
se ověřují nad aktuální mapou při načtení, ne za jízdy změnou polohy vozu.
Dvanáct připravených postav je horní mez na nové dlažbě. Mimo dosah kamery
nemají aktivní model ani krokovou animaci. Nejsou součástí 94 tras provozu.
Obsazený průchod při začátku výměny se přeskočí, nezdržuje ostatní dveře
ani trolejbus. Po zahájení má dvojice krátký pohyb bez dalšího přepočtu
překážek; při úmyslném vstupu do probíhající animace se lze s komparzem
překrýt. Dveře jsou pohyblivá křídla s tmavým pozadím, nikoli průchozí kabina.

## Nativní opakování

Po sestavení aktuálního hráče na Macu:

```sh
./check.command cestujici-den 1440 833 -passengerCheck -passengerAprons -atmoTime 12:40 -atmoWeather dry -atmoWet 0 -batchmode
./check.command cestujici-dest 1440 833 -passengerCheck -passengerAprons -atmoTime 18:20 -atmoWeather rain -atmoWet 1 -batchmode
```

Na původní mapě vynechat `-passengerAprons`; s ním test vyžaduje všech šest
dvojic na čtyřech nástupištích. Kamera u každé z dvojice Míru a Slunečná
zůstává při záběrech `1-queue`, `2-exit`, `3-board`, `4-closed` stejná.
Test nasadí vůz před každý existující bod zastavení, dál běží normální
simulace a kamera. Ověří posun křídel, polohu modelů vůči prahu, pořadí,
průchodnost, výměnu identity, délku stání i odjezd. Na Míru vše zopakuje
s Vojtou uprostřed průchodu a ještě jednou bez překážky. V logu má být
osm řádků `PASSENGERS run=` a závěrečné `ROUTE PASS`. Původní kontroly
`-transitCheck` a `-svahy` zůstaly samostatné a beze změn.
