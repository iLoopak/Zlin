# Přes dlaň · Barumka

Z kořene projektu se sadou .NET 8:

```sh
dotnet run -c Release --project Tools/AudioLab -- Build/audio --barumka
```

Vznikne osm původních zvuků, obě smyčky třikrát za sebou pro kontrolu švu a **Zlin-Pres-dlan-offline.wav**. Bez přepínače se spustí původní test celé banky. WAVy se do hry nekopírují. Zdrojem je kód v `District/Assets/Scripts/Audio`, ne nahrávka soutěže, lidí nebo hlasů.

**Poslech na sluchátkách.** Hudba pódia drží tři tóny v rytmu 3+3+2. Žanka je vyklepe do dlaně. Po otevření mikrofonu ve 3,4 s projede vůz 14 zleva a 27 zprava. Odposlech v 10,7 s stáhne náměstí; po návratu ve 13,04 s zůstane motiv o oktávu níž. Jde o krátký offline střih se zrychleným přechodem k zábraně, bez dialogu, ve volitelném pořadí poslechu. Nejde o záznam z Unity. Používá stejné PCM a hlasitostní křivky jako hra, panoramu, vzdálenosti a další provoz nereprodukuje přesně.

**Co se ověřuje.** Opakovaná souběžná syntéza musí dát bitově shodný výsledek, oba švy musí projít testem první i druhé diference. Test navíc hlídá rozpočet 4,5 MiB PCM, směr průjezdů, špičku před omezovačem, rozdíl mezi davem a odposlechem a přechody při 30/60/144 Hz (ztlumené efekty, pauza, konec uprostřed průjezdu, návrat do ulic).

**Ve hře.** Pouze aktivní vzpomínka řídí přes `SetRallyMix` tři prostorové hlasy: pódium patří pod Hudbu, dav pod Prostředí, oba vozy postupně sdílejí jeden kanál Efektů. Při odposlechu se pódium ani diváci nerestartují. Po odchodu nechává město prostor jen skutečně hrající odpovědi. Po změně poloh nebo časů v příběhu porovnej i `RallyPreview.cs` a vrcholy v `RallyLevels.Closest`. V Unity ručně ověř oba směry při otočení kamery, pauzu uprostřed průjezdu, oba přepínače stop, návrat i opakované spuštění.
