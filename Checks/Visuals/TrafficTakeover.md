# Převzetí běžného vozu ve volné jízdě

Bez nového přepínače nebo ovládání. **E** nabízí akci u prázdných vozů i u právě stojícího či pomalu popojíždějícího běžného auta na straně řidiče. Druhé **E** potvrdí stále dostupnou nabídku. Řidič vykročí ze dveří stejným pohybem jako Vojta při vystoupení a ustoupí do ověřeného volného prostoru. Není-li místo, původní řidič a auto zůstanou beze změny. Trolejbusy, hlídky a příběhová vozidla do této možnosti nevstupují.

- Prázdný vůz bez svědka nehlásí nic; prázdný vůz před svědkem zvyšuje pozornost.
- U obsazeného auta pozornost stoupne i bez dalšího svědka. Vidí-li převzetí samostatný chodec, spustí se stávající odpočet do příjezdu jedné hlídky. Požadavek se neopakuje při návratu do téhož auta.
- Pod hráčskou kontrolu přechází stejná karoserie se stávajícím poškozením, koly, polohou a tvarem. Jakmile začne rozvoz, herní reset vrátí původní provoz. Když je místo zrovna plné, vrácení počká.

Po sestavení běžného přehrávače:

```sh
./mission.command TrafficTakeover 1440 833 -trafficTakeoverCheck -vibrantCity -atmoTime 14:30 -atmoWeather dry -atmoWet 0 -batchmode
./mission.command ParkedCars 1440 833 -carCheck -batchmode
```

Obě sady mají zakončit `MISSION PASS`. První prochází běžným tlačítkem E u zaparkovaného a obsazeného auta, testuje odjetí před potvrzením, neprůchozí dveře, zachování aktivního vozu a kamery, svědka za překážkou, odpočet, pokles pozornosti a návrat každého originálního vozu právě jednou. Druhá zachovává kontrolu starých stání a jejich obnovy. Pro kontrolu pocitu ve hře lze v běžné volné jízdě zkusit čekající civilní vůz u semaforu na Březnické a vlastním autem pak zastavit a vystoupit.
