# Slunečná → Okružní: dvě samostatně ověřitelné etapy

Zdrojový základ této vlny je `af53d726`. Nemění `Site`, `Slope`,
`Centre`, `North` ani původní `Slunecna.bytes`. Drží upravené nájezdy na
most, staré a nové pěší nástupy MHD, řízené zastavení linky 9 a dvě
nezávislé výškové vrstvy na náměstí Práce. Tady se přidávají jen
[S1 Slunečná](S1-Slunecna.md) a [S2 Okružní](S2-Okruzni.md).
Zbývajících sedm úseků je [plán](Backlog.md), nikoli součást buildu.

Opětovná příprava S1 současným kartografickým generátorem opravila
461 pixelů minimapy u už existujících chodníků. Seznam složených parcel
mimo obraz minimapy je byte-for-byte shodný. U vnější dlaždice se změnilo
pouze pořadí při uložení: všech 6 942 trojúhelníků, výškové vzorky,
obruby, parcely i seznam bodů laviček zůstaly stejné. Oba generátory
teď opakovaně dávají stejné bajty.

Původní lavičky se kreslí a testují přes stejný registr jako dřív.
Po otevření hranice má S1 sedm dříve nedosažitelných laviček a existující
sedátko pod střechou zastávky fyzickou kolizi. S2 zpřístupní dalších osm
měřených laviček, čtrnáct v dálce zůstane bez fyzických těles. Test
inventáře kontroluje přesné součty pro všechny tři stavy, pouze jednu
registraci na objekt a nulovou kolizi mimo hratelnou oblast. Nepřibyly
duplikované statické lavičky ani žádná zastávka.

## Hratelné ověření na Macu

```sh
./build.command
./check.command adjacent-old 1440 833 -slunecnaProof -slunecnaBase -atmoTime 12:40 -atmoWeather dry -atmoWet 0 -batchmode
./check.command adjacent-s1 1440 833 -slunecnaProof -okruzniBase -atmoTime 12:40 -atmoWeather dry -atmoWet 0 -batchmode
./check.command adjacent-s2-before 1440 833 -okruzniProof -okruzniBase -atmoTime 12:40 -atmoWeather dry -atmoWet 0 -batchmode
./check.command adjacent-s2 1440 833 -okruzniProof -atmoTime 12:40 -atmoWeather dry -atmoWet 0 -batchmode
./check.command adjacent-s2-rain 1440 833 -okruzniProof -atmoTime 18:50 -atmoWeather rain -atmoWet 1 -batchmode
./check.command adjacent-svahy 1280 720 -svahy -batchmode
./check.command adjacent-mhd 1440 833 -passengerCheck -batchmode
./check.command adjacent-mobiliar 1440 833 -furnitureCheck -batchmode
./check.command adjacent-prace 1440 833 -pracePassageCheck -batchmode
```

Porovnej `01-spoj` a `02-blok` u Slunečné, `01-prijezd`,
`02-vstup`, `03-nad-hristem` a `04-spoj-boku` u Okružní.
Potom ve standardním hráči vyjdi od zastávky Slunečná na východ:
starý okraj nesmí zastavit chůzi, chodník musí plynule navázat a
linie fasád nesmějí mít dvojitou střechu. Přes jižní pěšinu dojdi do
venkovního dvora; severní chodník má vlastní pokračování, neodbočuje
přes hlavní silnici. Oběma jízdními směry zkontroluj, že u staré hrany
nevystoupí kus trávy nebo hranatý obrubník. Počkej na bus, dokud
neodjede za ohyb: nesmí se obrátit v zorném poli ani vynechat obsluhu
Slunečné. Pronásledování a vjezdy do soukromých domů nejsou v této vlně.

Python ověřuje zabalené povrchy, průřezy, výšky a staré přechody.
Stejné herní skripty jízdy, pěšího pohybu, registrace mobiliáře a
nástupu/odjezdu MHD je možné spustit v .NET se zástupnými Unity API.
Tím nelze tvrdit, že jsme viděli výsledný render ani změřili snímkování;
porovnání hry na Metal je samostatný krok.
