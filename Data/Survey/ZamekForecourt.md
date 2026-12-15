# Před zámkem · barva původního předprostoru

První úzký zásah pro stav z uživatelova leteckého snímku, před úplnou
revitalizací. Utlumená starorůžová plocha, kolem ní původní šedý pás
cest a čitelný oblouk záhonu. Není to nová vozovka, parkování, nová
etapa staveb podle projektu města ani úprava budovy samotné.

## Ověřená poloha

- Zámek je parcela OSM 33891034. Vchodové průčelí v referenci
  odpovídá rovné stěně před předprostorem 766513169 (ZL01 Centre);
  střed předsazené fasády X 498,208 / Z 205,081. Osa ven z průčelí
  má (X,Z) = (.982,.189), příčná stěna dlouhá v samotné předsazené
  části 20,11 m. Rozměry jsou z geometrie, ne z převodu pixelů v
  nakloněném snímku. [Zlínský architektonický manuál – Zámek](https://zam.zlin.eu/objekt/8-zamek).
- Plocha 954,71 m² z existujícího OSM 766513169 je v původním
  Centre jediný materiál šedého kamene. Půdorys už má oba obloukové
  výřezy odpovídající snímku: u fasády a na vzdáleném čele. Nevytváří
  se další záhon ani se nemění výplň výřezů; průsečíky a sítě jsou
  zachované.
- Pěší hrany 38286768, 38286773 a 38286777 ohraničují tento půdorys.
  Barva zůstává nejméně 1,42 m od každé z jejich střednic. Pěší pás
  na jejich druhé straně se nemění; model nepřidává hranu, schod,
  parkovací stání ani šedé pokračování skrz plochu zeleně.
- Na snímku je světlý členitý nízký objekt, slučitelný s původní
  novodobou kašnou evidovanou v [městském pasportu, s. 49](https://www.zlin.eu/file/6265f10b0b4f0000b3004646#page=49).
  Bez zaměřené polohy či fyziky ji tento kus nedoplňuje. Nádvoří
  a kolonáda zůstanou v původním stavu. [Radnice popisuje novou podobu](https://www.zlin.eu/tiskove-zpravy/zlin-zahajil-revitalizaci-sadu-svobody-6abf):
  jde o jinou etapu než ta na snímku.
- Zdrojové cesty a výšky: [stávající Centre OSM/ODbL a ČÚZK DMR 5G/CC BY](Centre.md#data).
  Žádný externí obraz v datech. Nová barva je výtvarný odhad, ne
  tvrzení o přesném druhu dlažby nebo povrchu.

## Samostatný vizuální režim

`-zamekForecourt` použije zbarvení jen na původním kameni. V průběžném
půdorysu 780,40 m² je `#bf9791`, zbytek používá původní
barvu a shader Stone. Z archivních X/Z trojúhelníků se vymění přesné
rovinné výseče: 170 rodičovských ploch → 484 dílů (314 navíc; komprimovaný soubor 3 983 B),
přitom 59 ploch dostane jen odstín. Všechny nové hrany se vyhodnotí
barycentricky v trojrozměrné rovině původní plochy, ne novým
dotazem do DMR. Nedochází k položení druhého průsvitného meshe
nad původní ani nevzniká nový mesh renderer, materiál či textura.

Trávník, plocha cesty, vyplnění mapy a orientace grafu, kolize,
auto, obchod i vstupní fasáda jsou beze změny. Tato studie může
běžet současně s výměnou tří lip; překryv neřeší, nejbližší kmen
je 5,27 m od okraje nové barvy a nejbližší lavička 8,66 m.
Při změně přesných dat Centre nebo při chybě archivu používá
hra stejně původní šedou.

## Kontroly

- Nezávislý bake: původní trojúhelníky zachovávají celé pokrytí i
  orientaci. Rozdíl součtu promítnutých ploch ohraničené zóny barvy
  po kvantování je kolem 0,0000043 m². Zdrojová plocha ani chart se
  nepřepisují. Výsledný archiv lze vždy reprodukovat z pracovního
  stavu Centre.
- Offline .NET: původní i nová verze prošly, při chybějících, rozbitých
  a neodpovídajících datech je výsledný mesh totožný s výchozím.
  597 průchodových vzorků na 111,10 m nezměněných chodníků.
  Blender používá přesná vyexportovaná herní data a stejné stanoviště
  A/B; okolí řeší jednodušeji, bez zkoušky v nativním Unity.
- Kontrolní cesta: původní tři hrany okolo dvou výřezů, zkouška ve hře
  jde tam i zpět bez změn fyziky. Při odpovídající build konfiguraci
  nativní test zachytí dvě shodná stanoviště (výzkumný nadhled a
  zvýšená herní kamera). Režimy: A bez nové barvy, B s ní.

```sh
python3 Data/Survey/zamek-forecourt.py --out /tmp/zamek-forecourt.bytes
cmp /tmp/zamek-forecourt.bytes District/Assets/Resources/ZamekForecourt.bytes
./build.command
./check.command zamek-apron-a 1440 833 -zamekForecourtProof -atmoTime 12:45 -atmoWeather dry -atmoWet 0 -atmoPause -batchmode
./check.command zamek-apron-b 1440 833 -zamekForecourtProof -zamekForecourt -atmoTime 12:45 -atmoWeather dry -atmoWet 0 -atmoPause -batchmode
open -n "$PWD/Build/Zlin-Rain.app" --args -zamekForecourt
```
