# Zlínský zámek · portikus, čtyři křídla a mansarda

Samostatná výtvarná studie dosavadního představebního vzhledu. Zámek
s dvorem uprostřed, tři čitelné vizuální řady na vnějším plášti,
zelenošedý dvousklonný mansardový prstenec a nízká široká východní
balkonová podesta na sloupech. Starší generická červená plocha střechy
a kulisa přes dvůr jsou pryč pouze s přepínačem. Západní, užší balkon
a zjednodušené oblouky vnitřní arkády dotvářejí zadní a horní pohled.

## Co je doložené, co je výtvarná interpretace

- [ZAM: konkrétní objekt 8 — Zámek](https://zam.zlin.eu/objekt/8-zamek)
  a [historie od města Zlína](https://www.zlin.eu/zlinsky-zamek) potvrzují
  čtyřkřídlou stavbu, přestavbu Leopolda Bauera z let 1904–1905,
  mansardovou střechu a představené východní i západní balkony.
  Nepoužívá se baťovský modul mřížky do historické stavby.
- Letecký referenční pohled dodaný majitelem je hlavní podklad pro
  nízkou kolonádu východního vstupu, dvojici střešních očí, barevné
  rozlišení vrchních a spodních svahů a viditelnou horní řadu
  dvorních arkád. Západní, nikoli východní vstup je vidět v
  [archivní fotogalerii Kanceláře architekta (2023)](https://www.kamzlin.cz/aktuality/detail/sad-svobody-zlin-vyhlasil-soutez-pro-krajinare-a-architekty/).
  [Výměna oken uváděná městem (2023)](https://www.zlin.eu/tiskove-zpravy/zlinsky-zamek-meni-podobu-postupna-rekonstrukce-potrva-nekolik-let-63ff)
  je samostatná etapa; novela Sadu Svobody není vydávána za tento stav.
  Výtvarné tři pásy fasády + podkroví nejsou tvrzení o počtu všech
  provozních etáží. Rozměry sloupků, oken, profil střechy, komíny,
  odstín střechy i drobné ozdoby jsou vlastní herní stylizace.
- Vnější OSM půdorys [33891034](https://www.openstreetmap.org/way/33891034)
  má 18 bodů, 1 659,56 m² (lokální souřadnice) a existující referenci
  DMP 236,9 m Bpv. Východní projektující část portiku je v obrysu
  dlouhá 20,114 m. Od navazujícího zdiva vystupuje v půdorysu 3,49 m
  na jednom konci a 2,33 m na druhém. Střed hrany je X 498,208 / Z
  205,081; stěny a střecha se nekotví na vnější hranu této podesty.
- Dvůr je [OSM 33899660](https://www.openstreetmap.org/way/33899660):
  přesný základ 10 bodů, plocha 213,44 m², včetně zalomení na
  východní straně. Kontinuální 4 střešní díly se kolem něj setkávají
  ve společných hranách. Úroveň okapu a lomů je přibližná, nikoli
  geodetické měření ze snímku nebo kopie historického výkresu.
  [Zdroj výřezu Centre, ČÚZK a OSM](Centre.md#data).
- Renderery používají pouze vlastní geometrii a stávající herní
  materiál. Původní fotografie, plány, erb, logotyp ani označení
  podniků nejsou součástí výstupu.

## Herní zachování

Změna je vizuální a nezávislá na samostatné předzámecké dlažbě nebo
nových lípách. Plná původní parcela, stejná překážka, výška
terénu, duchové dveří, světla, registrace a náhoda zůstaly ve větvi
TownParcel; svět, navigační graf ani povrchy se nepřepisují. Podesta,
její schody a náznaky zavřených dveří zůstávají uvnitř dosavadního
půdorysu. Z pohledu shora je nádvoří skutečná dutina
střechy s vlastní výtvarnou výplní; **uvnitř se nehraje**.

Přepínač pro ověření je `-zamekShell`. Když nesedí skutečných 18
referenčních bodů, podklad nebo výšky, modul se vůbec nepřipojí.
Jedno sdílené dokončení z `District/Dusk`, jedna aktivní síť ve
výhledu pro daný pohled a pass. Ve střední/daleké verzi zůstává
zkosená střecha, průhled dvorem, sloupy a zábradlí; mizí malá ostění,
příčky, patky, ozdoby a lemování stojatých spojů. Velikost LOD bere
výšku průčelí 21,4 m místo maximální šířky půdorysu a spád je 24,5 %
obrazu. Nejde o měření snímkové frekvence.

## Kontroly a spuštění

- Offline .NET 8 se skutečným `TownParcel` a modelem, s malou náhradou
  Unity API: původní, nová, nesedící půdorys a jiná výška DMP.
  Původních 290 testovacích volání RNG, jeden záznam parcely a
  původní `Obstacle` v běžném A/B režimu beze změny. Dvě sondy do
  dvora a podesty zůstaly neprůchozí, obvodový chodník je průchozí.
- Přesný offline výstup modelu: **11 969 / 3 606 trojúhelníků**.
  Přízemní ozdoby a římsy nejvýš 24 cm přes obrys, nejméně 2,10 m
  od skutečné osy chodníku. Otvor dvora bez střechy je 213,44 m²
  u obou LOD; detailní plechová hrana přečnívá nad asi 8,79 m².
  Před a po v Blenderu ze stejného stanoviště, bez externích
  obrázků: stejný výtvarný předprostor a testovací terén v obou
  obrázcích. Není to screenshot Unity.
- Ještě zkusit nativní světlo ve dne/večer, stabilitu přepnutí LOD a
  západní/východní hranici obálky za pohybu. Check venkovního
  přístupu není návrhem na otevření dveří.

```sh
./build.command
./check.command zamek-shell-a 1440 833 -zamekShellProof -atmoTime 12:45 -atmoWeather dry -atmoWet 0 -atmoPause -batchmode
./check.command zamek-shell-b 1440 833 -zamekShellProof -zamekShell -atmoTime 12:45 -atmoWeather dry -atmoWet 0 -atmoPause -batchmode
./check.command zamek-shell-far 1440 833 -zamekShellProof -zamekShell -zamekShellForceFar -atmoTime 12:45 -atmoWeather dry -atmoWet 0 -atmoPause -batchmode
./check.command zamek-shell-night 1440 833 -zamekShellProof -zamekShell -atmoTime 21:15 -atmoWeather dry -atmoWet 0 -atmoPause -batchmode
open -n "$PWD/Build/Zlin-Rain.app" --args -zamekShell
```
