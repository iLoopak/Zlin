# Jednadvacítka · tři hratelné výšky

Z původní haly se dá pěšky dojít do výtahu vpravo od hlavní uličky. Uvnitř stiskni **E**, potom **1** (hala), **2** (archiv) nebo **3** (terasa). E za jízdy pošle kabinu zpět na odjezdové patro. Dveře se otevřou až po srovnání podlah. Pauza jízdu pozastaví; rozehrané patro se do pozice směny neukládá. Uložit lze až po návratu ven.

- **Hala** a předpolí respektují stejný herní vstup a původní expozici včetně razítka.
- **Archiv** v druhém podlaží je vlastní herní dispozice o přibližně 28 × 14 m. Z výtahu lze dojít k velkému výkresu stavebního rastru; E otevře stručnou poznámku. Nezahajuje zakázku ani příběhovou misi.
- **Terasa** navazuje na jižní římsu a východní část střechy. U vyhlídky E zobrazí orientační poznámku. Zbytek střechy, nechráněný okraj a strojovny nejsou průchozí.

[Muzeum jihovýchodní Moravy](https://www.muzeum-zlin.cz/21-budova-stranka) popisuje veřejnou terasu v 16. podlaží, vyhlídku na náměstí Práce, výtahy a železobetonový rastr 6,15 × 6,15 m. Historii vstupu, konstrukce a terasy doplňuje [Zlínský architektonický manuál](https://zam.zlin.eu/en/object/43-administrative-building-no-21). Nejde o přesné půdorysy, skutečný výtahový přístup ani rekonstrukci archivů nebo běžného provozu. Výška terasy sleduje existující střechu hry (Y = 64,085 m v herním souřadném systému, ne nadmořská výška).

## Ve skutečném přehrávači

```sh
./build.command
./check.command 21-patra-den 1440 810 -towerCheck -atmoTime 12 -atmoWeather dry -atmoWet 0 -batchmode
./check.command 21-patra-dest 1440 810 -towerCheck -atmoTime 20:05 -atmoWeather rain -atmoWet 1 -batchmode
grep -E 'TOWER|CHECK FAIL|ROUTE PASS' Checks/21-patra-*/player.log
```

Test jde od chodníku do fyzické kabiny, ověří přerušení jízdy, výškový přechod s uzamčenou chůzí, archiv z obou stran, svislý záběr z kabiny, terasu a návrat stejnými dveřmi. Pokud zadaná data neodpovídají prostoru, zůstává dříve funkční přízemí. Ve scéně s vykreslováním zkontroluj body `02-archiv`, `03-archiv-z-opacne-strany`, `04-v-sachte` a `05-terasa`. Šachta nemá od kola či pohledu utrhnout kameru od postavy.

V dešti ověř viditelné kapky u `05-terasa` i `06-zpet-na-ulici`, ne nad archivem nebo uvnitř výtahu. V suché variantě nesmí být kapky nikde. `TOWER RAIN` loguje skutečnou výšku vykreslovacího prostoru; na terase musí obsahovat výšku postavy místo původního pásma kolem nuly. Clony pod střechou zůstávají stejné. Pro vyšší veřejnou ulici použij také `-svahy` v dešti; v samostatné laboratoři zůstává výchozí pevná rovina.

Zopakuj bez `-batchmode` a ručně proklikej výběr patra, E během cesty, pauzu a obě poznámky. `-batchmode` neukazuje HUD; nepoužívej `-nographics`. Pro regresi spouštěj také `-interiorCheck 21`, `-interiorCheck trznice`, `-castCheck`, `-storyCheck` a ověř menu uložení.

## Oddělení od města

Výtah mění pouze podporu a povolenou oblast ovládané postavy. Výšková mapa, běžné parcely, auta i ostatní chodci zůstávají na ulici. Archiv a terasa mají oddělené lokální hranice a vlastní překážky. Přechod mezi nimi je řízen polohou kabiny, ne projekcí postavy do mapy. Při zavírání, jízdě a otevírání se nedá vystoupit; i přerušená jízda končí srovnanou kabinou.

Předběžná kontrola skutečného kódu tras, geometrie a ovládacího stavu s náhradami UnityEngine prošla na 90 Hz v obou směrech včetně návratu. Nepotvrzuje vykreslení, HUD ani rychlost na Apple Metal.
