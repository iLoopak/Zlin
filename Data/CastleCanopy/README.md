# Sad Svobody | detail stromů pro novou stolní kameru

Výchozí model `TownTree` staví listy ze čtyř neprůhledných koulí.
Soukromý pilot nahrazuje výhradně devět jeho existujících stromů
na východním trávníku u zlínského zámku (X 489–538 / Z 160–189).
Nezměnil se počet, poloha ani velikost zábrany kmene. Původní
registrace stromu, otisky u země a celý sled náhodných čísel běží
stejně; nový je jen viditelný mesh. Park Komenského, Ranní,
Svit, vzdálená vegetace a terén se nemění.

- Pět širších starších a čtyři štíhlejší mladší siluety. Kmeny mají
  nepravidelné vyhnutí, kuželové větvení, na spodních patrných
  vidlicích zachovanou kresbu kůry a ve vrcholcích tenčí větvičky.
  Jednotlivé zalomené vějíře vyrůstají z větví ve skupinách s průhledy.
  Nejsou z koulí, billboardů otočených na kameru ani nových textur.
- Skutečné typy či rozměry konkrétních stromů nejsou podrobně
  zaměřené; veřejný park je vizuální kontext, stávající herní body
  dávají kotvy. Nejnižší nový list ve vzorku je 2,60 m nad lokálním
  terénem a nový kmen u kořenů sahá nejvýše 0,298 m od středu.
  Souvislý 65,71m chodník se nemění. Žádné nové listí na zemi.
- Dvě 32m buňky, každá jen jeden aktivní renderer. Blízká varianta
  má 41 576 trojúhelníků / 44 928 vrcholů dohromady. Střední má
  13 407 trojúhelníků / 17 225 vrcholů, rozdíl obalu nejvýše
  0,158 m. Mid drží siluetu i dál, nevypíná se skokově na horizontu.
  Až při `-castleTreeStudy` se načte společný materiál a obě varianty.
  Žádná nová vlákna, update skripty ani výpočty objektů za pochodu.
  Lod přepíná [Unity LODGroup](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/LODGroup.html)
  podle projekční velikosti (0,39 / 0,0, bez dvojího vykreslování
  při přechodu). Počet trojúhelníků není měření FPS.
- Vítr, výřez v hloubce i stínech a barvy za deště a šera používají
  tentýž shader `ParkCanopy` jako dosud. Stejné CC0 listy AmbientCG
  a kůra Poly Haven (původ a licence v [ParkArt](../ParkArt/README.md)).
  V pilota se nedostává žádná nová fotografie ani obrazová textura.

## Podklady

- [Oficiální Zlínský architektonický manuál: Sad Svobody](https://zam.zlin.eu/objekt/364-sad-svobody)
  a [městská evidence zeleně](https://www.zlin.eu/file/6265f10b0b4f0000b3004646#page=49)
  potvrzují zámecký park a soužití vyspělých korun s trávníky a mladší
  výsadbou. Nepřebírám plán budoucí přestavby ani skutečnou identitu
  jednotlivých stromů do hry.
- Geometrické kotvy a terén jsou stávající binární [data Centra](../Survey/Centre.md).
  © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright)
  (ODbL 1.0), © ČÚZK DMR 5G/DMP (CC BY 4.0). Chodník pro kontrolu
  [37289444](https://www.openstreetmap.org/way/37289444) →
  [38286768](https://www.openstreetmap.org/way/38286768) už existuje.
  Výpočet je offline, bez dalšího staženého obrázku nebo surového XML.
- `ZK01`: čtecí verze obou buněk nejdřív ověřuje přesných devět
  stávajících kořenů, velikost, indexy, konce archivu a společný materiál.
  Chybějící nebo poškozený pilot se projeví jako původní stromy.
  Výchozí režim nepoužívá nový kód renderování ani se nový balík nenačte.

## Nativní ověření

~~~sh
python3 Data/CastleCanopy/castle_canopy.py
python3 Data/CastleCanopy/check.py
./build.command
./check.command sad-stromy-a 1440 833 -parkProof -castleTreeProof -atmoTime 12:45 -atmoPause -atmoWeather dry -atmoWet 0 -batchmode
./check.command sad-stromy-b 1440 833 -parkProof -castleTreeProof -castleTreeStudy -atmoTime 12:45 -atmoPause -atmoWeather dry -atmoWet 0 -batchmode
./check.command sad-stromy-mid 1440 833 -parkProof -castleTreeProof -castleTreeStudy -castleTreeForceMid -atmoTime 12:45 -atmoWeather dry -atmoWet 0 -batchmode
./check.command sad-stromy-noc 1440 833 -parkProof -castleTreeProof -castleTreeStudy -atmoTime 21:40 -atmoWeather rain -atmoWet 1 -batchmode
open -n "$PWD/Build/Zlin-Rain.app" --args -castleTreeStudy
~~~

`01-kmen-shade` je 57° kamera u ramene, `02-trictvrtecni` a
`03-mlada-koruna` 57° vyšší stolní kamera. Kontrola přímo používá
jejich výchozí rameno, výšku i zkrácení s ohledem na překážky.
První běh stromy ponechá bez změny, druhý i Mid použijí přesně
stejné stanoviště. Zkontrolovat větvení z očí a rozdělené koruny
z vyššího pohledu, plynulý pohyb před/za hranou přepnutí LOD,
výřez stínu a čitelnost za šera.

Kontroly bez GPU: nezávislý audit skutečných zabalených vrcholů,
deterministické druhé pečení, devět stejných kolizních kmenů a
354 sond původního chodníku, skutečný řadič prošel 65,58 m tam
a 65,43 m zpět ve výchozím i zapnutém režimu. Při chybějícím či
neplatném zdroji zůstala celá původní vegetace. Přiložený Blender
render čte skutečnou kvantizovanou geometrii a shodnou projekci z
tohoto testu; mraky, materiálová odezva, světlo a směs původních
korun nejsou přesná pixelová kopie z Unity. Nativní běh, chování
LOD na cílovém hardwaru ani živou odezvu větru/stínů tato zkouška
nenahrazuje.
