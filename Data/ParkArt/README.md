# Park Komenského | živá zeleň v herním parku

Úsek pod třídou Tomáše Bati, od západního oblouku pěšin po rozvětvení
u východního vstupu. **54** již existujících bodů korun z Centre.bytes
má nové neprůhledné kmeny, zužující se větve a tvarované nepravidelné
koruny. Čtyři siluety od nízkého otevřeného javoru po úzký habr, různé
větvení, zadní prosvit a několik barevných proměn listu. Jde o výtvarnou
interpretaci, ne tvrzení o přesném druhu/počtu stromů v parku.

Místo neprůhledných koulí tvoří listy až dvě skutečně zalomené plochy;
jde o pevnou geometrii bez natáčení na kameru. Průsvitná místa se z hloubky
i stínů vyřezávají, aby světlo mezi větvemi prošlo. Mírný větrný pohyb
dělá shader pouze na jemných výhonech a trávě, bez aktualizace objektů
na CPU. Pásy nižších trav, semeníků a odrostků mají v mapě šestnáct
konkrétních těžišť. Světlé průhledy a místa u laviček zůstávají volná;
nové zemní listí a rostliny jsou uvnitř původních trávníků. Kmeny mají
původní zábrany, registrace výhledu a stávající posloupnost RNG. Žádné
dlaždice terénu, nový průchod, silnice, chodník nebo bariéra se nepřidává.

## Podklady a licence

- [Leaf Set 005](https://ambientcg.com/view?id=LeafSet005) a
  [Leaf Set 027](https://ambientcg.com/view?id=LeafSet027) © ambientCG,
  [licence CC0](https://docs.ambientcg.com/license/). Z původních Color/Opacity
  map (1K JPG) jsou výřezy jednotlivých listů seskládány do odlišných výhonů
  a smíšeného opadu v jednom atlasu 1024². Tráva a semeníky jsou vytvořené
  lokálně. Archivům odpovídají SHA-256:
  `ac5ceba2e80cae4b829e02dbc61eac0fdf1b538e804b3f73bf9493375ee72d86` (005),
  `d11ec35227d921e422b69279a12b94dfbe65d2f168511d472fc97e530d961f0e` (027).
- [Tree Bark 03](https://polyhaven.com/a/tree_bark_03) © Rob Tuytel / Poly Haven,
  [licence CC0](https://polyhaven.com/license). Jeden převzorkovaný difuzní
  snímek 256² s omezenou barevností, původní SHA-256
  `2b48c669a1787d708b1c10b3c726fddf9007099d5eb8873e316d388a8079a12b`.
- Souřadnice, půdorysy, výšky a travnaté polygony vychází ze stávajícího
  výřezu [Centra](../Survey/Centre.md): © OpenStreetMap contributors,
  [ODbL 1.0](https://opendatacommons.org/licenses/odbl/1-0/), © ČÚZK DMR 5G
  a DMP [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Tytéž volně
  dostupné podklady jsou potřeba k případnému rozšíření plochy i botanické sady.
- Zdrojové archivy, fotografie z ulice, další PBR mapy a pracovní render
  nejsou součástí herních dat.

## Technika a ověření

```sh
python3 Data/ParkArt/bake.py
python3 Data/ParkArt/check.py
# Jen pokud se mění textura: původní JPG dvojice od ambientCG a 1K JPG bark v této složce
python3 Data/ParkArt/atlas.py Build/Park/Cc0
./build.command
./check.command park-a 1440 833 -parkProof -parkArtBase -atmoTime 12:40 -atmoWeather dry -atmoWet 0 -batchmode
./check.command park-b 1440 833 -parkProof -atmoTime 12:40 -atmoWeather dry -atmoWet 0 -batchmode
./check.command park-centre 1440 833 -centre -atmoTime 18:50 -atmoWeather dry -atmoWet 1 -batchmode
```

Ověření přesných herních dat: 15 samostatně ořezávaných 32m skupin, 113 394
trojúhelníků / 155 099 vrcholů včetně podrostu a opadu; nejedná se o
počet vykreslený v jednom záběru. Původní generace těchto stromů se
vykreslování již neúčastní. Kvantizované vrcholy jsou s krokem asi 2 mm,
normály rekonstruované z 8bitových složek. Gzip s mřížkou zabírá 1 999 917
bajtů. Formát `ZG01` je malý a kontrolovaný; při chybě atlasu, shaderu
nebo zdroje geometrií zůstane celá původní vegetace. Každá skupina používá
týž materiál, indexy se vejdou do 16 bitů, shader je bez průhledného řazení a
samostatných aktualizací stovek rostlin. Není to doklad FPS; k němu je třeba
běh na cílovém hardwaru.

`check.py` hlídá prostorové meze, navázání na existující kmeny, normály,
indexy, rozsah vrcholů na travnatých polygonech a 126,4 m původního chodníku.
`-parkProof` musí dokončit stejný pěší průchod v obou verzích. Záběry
`01-alej`, `02-krizeni`, `03-pod-korunami` a `04-lavicky` používají běžnou herní kameru.
Poslední stanoviště (543,2; 65,0) je z polohy, kterou hráč ukázal na mapě,
ne kopie okamžiku nehody; lavičky zůstaly beze změny.
Vizuálně zkontrolovat několik různých siluet, žádné obdélníkové stíny,
žádné nízké listy nad chodníkem a průchozí křižování. Příznak `-parkArtBase`
nevypíná vegetaci v běžné hře; vyžaduje `-streetTest`. Import `.NET`
fixture ověřuje celý stejný serializovaný balík, kapacity a nedělený
fallback s neplatným podkladem. Render v Blenderu s porovnatelnou kamerou
nenahrazuje kompilaci Unity shaderu ani měření Metal GPU.
