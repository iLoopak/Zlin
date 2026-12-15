# Štefánikova × Osvoboditelů (15a) · západní přechod

Vracíme jediný plně dosažitelný přechod na tomto uzlu: na západní příjezd Štefánikovy. Deset pruhů má podélnou orientaci ve směru aut a je oříznuto na skutečnou herní vozovku. Příčná čára má 40 cm a leží asi 4,6 m před středem přechodu. Dvě kolidující procedurální čárky zmizely; sousední pruhy a lampy zůstaly. Šest původních úseků obruby je rozděleno jen uvnitř dvou hrdlel o délce 2,72 m, střední mezera v každém je 2,16 m. Oba nástupy mají nízký varovný pás ve stávající dlažbě. Žádné přemalování chodníků na vozovku, rebake podkladu, změna výšek, nový fyzický obrubník, AI nebo řadič.

Podklady:

- [Oznámení města a výkres projektu 15a](https://www.zlin.eu/file/6aa7b426ffa21612d4013322) dokládá řízený uzel. Dočasné značení, stavební prvky ani cyklus nejsou podklad pro hru.
- OSM [75099008](https://www.openstreetmap.org/node/75099008), [65655689](https://www.openstreetmap.org/way/65655689), [800476121](https://www.openstreetmap.org/node/800476121), příjezd [984608338](https://www.openstreetmap.org/way/984608338). Starší ortofoto ČÚZK podle [dat výřezu Centre](Centre.md) potvrzuje západní zebru i příčnou čáru; konkrétní rozměry jsou fit na šířku ve hře, ne geodetická dokumentace. Žádné pixely leteckého snímku nebo výkresu nejsou v assetu. © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL 1.0; © ČÚZK Ortofoto ČR a DMR 5G, CC BY 4.0.

## Proč jen jedna zebra, bez semaforu

Archiv rozlišuje třípruhový příjezd ze západu, třípruhový jednosměrný odjezd na sever [9627826](https://www.openstreetmap.org/way/9627826), dvousměrnou Štefánikovu na východě [25773556](https://www.openstreetmap.org/way/25773556) a dvousměrnou Osvoboditelů na jihu [892405762](https://www.openstreetmap.org/way/892405762). Na severním rameni nebyla doložena zebra; na východním a jižním je skutečná, ale ve hře jejich jižní nástupy leží mimo dosah. Východní úplný spojovací bod chodníku [206387710](https://www.openstreetmap.org/way/206387710) je Z −170,16, přes 1,15 m za jižní hranicí Z −169; jižní střed [800476112](https://www.openstreetmap.org/node/800476112) je Z −176,17, o 7,17 m mimo. Na jižní straně zůstává platný off-map dojezd trolejbusu. Nepřidávat zdánlivě funkční přechod do nehratelného svahu.

Samostatná kontrola skutečného `Agent.At` (0,12 m parametru): **5** aut ze západu na východ stejnou stopou, **1** linka 9 a **3** auta z jihu na sever přes dvě různá data dráhy, **0** dalších směrů a **0/98** pěších aktérů v okruhu 37 m. Jde o výchozí běh bez skriptované mise. Pěší zaměření není přidání NPC ani změna jejich přednosti. Před světly je nutné dokreslit a fyzicky ověřit východní i jižní pokračování (včetně otočky jen mimo záběr); poté zvlášť doplnit průjezdy a čekání chodců, přidělit pruhy a otestovat jejich vyklizení. Pásy na západě žádnou takovou změnu neslibují.

## Ověření

```sh
python3 Data/Survey/osvoboditelu-west.py --check
python3 Data/Survey/check-centre.py
./build.command
./check.command osvo-a 1440 833 -osvWestProof -osvWestBaseline -atmoTime 12:40 -atmoWeather dry -atmoWet 0 -atmoPause -batchmode
./check.command osvo-b 1440 833 -osvWestProof -atmoTime 12:40 -atmoWeather dry -atmoWet 0 -atmoPause -batchmode
./check.command osvo-mokro 1440 833 -osvWestProof -atmoTime 19:10 -atmoWeather rain -atmoWet 1 -atmoPause -batchmode
```

Porovnat identické záběry `01-west-ridic`, `02-west-chodec`, `03-west-volna-chuze`: žádné čáry na dlažbě nebo trávě a žádné blikání vzhledem k terénu, volný vjezd, jasná vazba obou stran na stávající chodník. Standardně je oprava zapnutá; `-osvWestBaseline` vrátí současně starou obrubu i značení. Pokud se přemístí obruby nebo změní kterýkoli z 16 výškových vzorků či je mesh nečitelný, hra nechá původní stav. Testuje se celé 20,3 m dlouhé propojení po třech stopách s poloměrem 42 cm; C# A/B má v obou případech stejné počty 120 NPC / 2 229 překážek / 145 stání. 125 trojúhelníků přesně na sdílených výškových rovinách, 18,96 m² malby uvnitř asfaltu. Nativní Unity záběr je samostatná kontrola, nikoli výsledek simulace bez grafiky.
