# Přes dlaň · Barumka

Z kořene projektu se sadou .NET 8:

```sh
dotnet run -c Release --project Tools/AudioLab -- Build/audio --barumka
```

Vznikne osm původních zvuků, obě smyčky třikrát za sebou pro kontrolu švu a **Zlin-Pres-dlan-offline.wav**. Bez přepínače se spustí původní test celé banky. WAVy se do hry nekopírují. Zdrojem je kód v `District/Assets/Scripts/Audio`, ne nahrávka soutěže, lidí nebo hlasů.

**Poslech na sluchátkách.** Hudba pódia drží tři tóny v rytmu 3+3+2. Žanka je vyklepe do dlaně. Po otevření mikrofonu ve 3,4 s projede vůz 14 zleva a 27 zprava. Odposlech v 10,7 s stáhne náměstí; po návratu ve 13,04 s zůstane motiv o oktávu níž. Jde o krátký offline střih se zrychleným přechodem k zábraně, bez dialogu, ve volitelném pořadí poslechu. Nejde o záznam z Unity. Používá stejné PCM a hlasitostní křivky jako hra, panoramu, vzdálenosti a další provoz nereprodukuje přesně.

**Co se ověřuje.** Opakovaná souběžná syntéza musí dát bitově shodný výsledek, oba švy musí projít testem první i druhé diference. Test navíc hlídá rozpočet 4,5 MiB PCM, směr průjezdů, špičku před omezovačem, rozdíl mezi davem a odposlechem a přechody při 30/60/144 Hz (ztlumené efekty, pauza, konec uprostřed průjezdu, návrat do ulic).

**Ve hře.** Pouze aktivní vzpomínka řídí přes `SetRallyMix` tři prostorové hlasy: pódium patří pod Hudbu, dav pod Prostředí, oba vozy postupně sdílejí jeden kanál Efektů. Při odposlechu se pódium ani diváci nerestartují. Po odchodu nechává město prostor jen skutečně hrající odpovědi. Po změně poloh nebo časů v příběhu porovnej i `RallyPreview.cs` a vrcholy v `RallyLevels.Closest`. V Unity ručně ověř oba směry při otočení kamery, pauzu uprostřed průjezdu, oba přepínače stop, návrat i opakované spuštění.

## Osm obálek · Noční služební

```sh
dotnet run -c Release --project Tools/AudioLab -- Build/audio --nocni
```

**Zlin-Osm-obalek-offline.wav** je krátká sluchátková skica, ne záznam z Unity. Po zavření dveří ustoupí ulice za sklem. Při výpadku zůstane déšť a tichý stěrač. Do návratu proudu nevstoupí hudba. Na konci zazní dva tlumené klavírní tóny; ve hře jen pokud zaznělo Jindrovo přiznání. Časy chůze a dialogu jsou v ukázce zkrácené. Jsou v ní jen syntetizované zvuky, bez hlasů a bez nahrávek dopravního podniku.

**Mix.** Mixové obálky se počítají z rychlosti a stavu původní scény, bez zásahu do fyziky nebo průběhu kapitoly. Podvozek sleduje vůz, kabina stáhne vnější zvuky a skla přidají déšť jen podle skutečné intenzity počasí. Tři lokální hlasy patří pod existující Efekty, Prostředí a Hudbu. Nic nepřepíná a neukládá počasí. Vozidlo/dveře zůstávají slyšitelné i za sucha. Před vyrobením smyček zůstává jednoduchý původní zvuk trakce. Pauza drží rozpracovaný zvuk, ukončení mise nepustí nový dozvuk.

**Ověření.** AudioLab používá identické PCM i mixové obálky, ověřuje obě smyčky, deterministickou paralelní syntézu, rozpočet 3,6 MiB, spektrální kontrast při výpadku, špičku před omezovačem a odchody/vratky při 30/60/144 Hz. Návrat po přeskočeném přiznání nesmí zahrát znělku. V běžícím klientu porovnej suchý/deštivý nástup, kabinu a návrat ven, pauzu v kabině a opakovaný nástup. V dešti je v kabině slyšet bližší vrstva skla, ve výpadku bez podvozku.

## Zlín · Zvuky ulice

```sh
dotnet run -c Release --project Tools/AudioLab -- Build/audio-ulice --ulice
```

Dva stejně hlasitě zasazené 11,9s průchody: **Zlin-Ulice-A-pred.wav** a **Zlin-Ulice-B-po.wav**. Ve stejných časech přijde škrtnutí o obrubník (0,64 s), lavička (2,05 s), plechový koš (3,52 s), tvrdý střet s pevnou překážkou (5 s), otevření dveří linky 9 (7,2 s) a výstraha se zavřením (od 9,35 s). Stejný podkres a pozice, bez dorovnání jednotlivých verzí omezovačem. Jde o offline sestřih skutečných PCM hry, nikoli odposlech z Unity.

**Výběr za jízdy.** Dostáváme přesný typ a bod kontaktu ze stávající fyziky. Sílu určuje pohyb do překážky, nikoli celková rychlost. Při šikmém škrtnutí přidává boční pohyb slabý třecí šustot za prvním klepnutím. Tlumená dřevěná lavice, déle znějící plech a hlubší pevná překážka mají vlastní barvy v obou silách nárazu. Stav předmětu, poškození, opakování téhož dotyku a reakce postav se nemění. Zvuky nejsou součástí žádné placené služby ani nahrávky.

**Dveře.** Viditelná posuvná křídla linky 9 mají krátké uvolnění při otevření a tlumený doraz 0,49 s po rozjezdu křídel při zavření. Animace přitom dojede za 0,51 s. Původní společný zvuk měl doraz až asi po 0,96 s i při *otevírání*. Chime před zavíráním, čekání na zastávkách, starší vozy i Noční služební jsou beze změny. Nové dvě stopy vycházejí z pozice předních dveří, ne ze středu vozu.

**Kontrola.** Laboratoř ověří vzorky jednotlivě a paralelně, barevné rozdíly, krátké dozvuky, sílu podle úhlu a rychlosti, časování těsně u dorazu a špičky v obou ukázkách. Rozpočet: 23 mono stop, 1,51 MiB PCM navíc. V běžící hře pak zkontroluj pomalé škrtnutí, oba materiály vybavení, pevný roh a jeden cyklus otevření/zavření linky 9 z chodníku, i otočením kamery. Pro ověření hry samé lze použít `-furnitureCheck`, `-pracePassageCheck` a `-passengerCheck -passengerAprons`; tyto geometrické zkoušky nenahrávají audio mix.
