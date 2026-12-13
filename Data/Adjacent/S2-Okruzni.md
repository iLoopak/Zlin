# S2 | Okružní a komunitní dvůr

Druhá položka z [navazujících bloků](Backlog.md), po S1 Slunečná. Neodpovídá
ještě Středové ani Budovatelské. Nyní se otevírá **24 236 m²** hratelného
sousedství po skutečné zatáčce. Po obou stranách Okružní zůstávají dvě
samostatné pěší trasy; jižní cyklostezka vede přes svůj skutečný uzel do
dvora, severní pěšina pokračuje k východu. Mezi nimi nepřidáváme přechod,
který ve výřezu mapy není. Auta využívají stávající třípruhový povrch, jen
přibývá směrové značení a skutečný dojezd linky 9 mimo dosah hráče.

- Členění východního dvora je autorské: nižší cihlové hmoty, hluboká
  ostění, kovové lemování, konzolový vstup, členitá světlá horní hmota
  se zinkovou krytinou a asymetrická prosklená lucerna. Vychází z místa,
  obrysu a typu zástavby, nikoliv z věrného modelu skutečné moderní
  sakrální architektury. Žádné skutečné sochy, hodiny, značky, mobiliář
  interiéru ani předstírané otevřené dveře. Průchodný je **venkovní** dvůr.
- Pět měřených obrysů včetně dvora je sešito bez zdvojených zdí nebo střech.
  Pás travin, prahové světlo, koše, stojany, hřiště s otevřeným plotem a
  několik nižších opěrných částí na skutečné křivce doplňují původní terén.
  Dva pěší obyvatelé obcházejí dvůr bez překračování hlavní vozovky.
  Stávající lavičky zůstaly na původní stopě a nepřepisujeme jejich fyziku.
- Nový **nehratelný** tvarovaný horizont kolem rozšířeného průjezdu má
  odlišný podklad, 21 nízkodetailních obrysů a 74 kandidátů korun
  odvozených z DMP, nikoli nových míst k návštěvě. Horní a dolní odřezky
  zakryjí původní pohledovou hranu. V ploše původního podkladu se
  nevykresluje dvojí vrstva a staré souřadnice terénu se nemění.
  Linka 9 končí kolem X = 1052,4 v pohledové části, zhruba 152 m za
  hratelným řezem X = 900; mimo výškové řádky Svahů se používá starý
  terénní řez. Není přidána nová zastávka ani kopie jízdního
  řádu. Slunečná, tarif a původní zastávky nejsou přemapovány.

## Zdrojová stopa a nezávislá reprodukce

Data a licence: © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright)
z výřezu [Jižních Svahů](https://api.openstreetmap.org/api/0.6/map?bbox=17.658658,49.230618,17.670009,49.237799),
[ODbL 1.0](https://opendatacommons.org/licenses/odbl/1-0/), a © ČÚZK
[DMR 5G](https://ags.cuzk.gov.cz/arcgis2/rest/services/dmr5g/ImageServer) /
[DMP 1G](https://ags.cuzk.gov.cz/arcgis2/rest/services/dmp1g/ImageServer),
[CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Odvozená
databáze je v `okruzni-survey.json.gz` a ve dvou vařených bytech, bez
původních fotografií, ortofot, licenčních klíčů nebo uživatelských
metadat. `--source DIR` používá soubory `svah.osm`, `dmr5g.tif` a
`dmp1g.tif`: exportImage `bbox=1966150,6314380,1966760,6315120`,
`bboxSR=imageSR=3857`, `size=610,740`, `format=tiff`, `pixelType=F32`.
Bodová a polygonová specifikace je obsažena v `okruzni.py`; běžný build
na síť nesahá. Podkladové artefakty pro engine jsou dohromady ~474 kB.

Obrysy: `46350322` pro hlavní parcelu, `55976051`, `55976030`,
`55976045`, `55976053` pro sešité domy; `58902150` hřiště,
`175260396` opěrná zeď. Příjezd `180091722`, severní pěšina `65655679`,
jižní pěší/cyklo propojení `65655729 → 175260384 → 175260386`,
plocha před budovou `769019974`. Pro umístění a druh stavby je
referencí také [město Zlín](https://zlin.eu/kostel-a-stredisko-mladeze-zlin-jizni-svahy-2003);
o vzhledu dveří, vnitřních prostorech ani autorství virtuální budovy
tento odkaz nic netvrdí.

## Povrch hřiště

Nativní záběr u jižního plotu odhalil prosvítání ostrůvků původního
terénu. Příčina nebyla ve světle: dlouhé trojúhelníky hřiště počítaly
jinou diagonálu než terén pod nimi. Ponecháváme původní 24 × 15
barevné pásy, každý rozdělený na 3 × 3 jemnějších buněk. Bílá linka
je přímo součástí tohoto povrchu. Po obvodu je tenký lem zapuštěný
do terénu, takže okraj nevypadá jako plovoucí deska. Nemění se
půdorys plotu, výška podloží, schůdnost ani jeden pixel terénního
balíčku.

`check-okruzni.py` zkouší skutečné průniky rovin horního povrchu a
terénu, včetně bodů uvnitř obou trojúhelníků a řezu po obvodu.
Původní povrch místy klesal 184 mm pod podklad; po opravě má v každém
takovém bodě odstup nejméně 21 mm a viditelný lem je vysoký
49–131 mm. Stejná kamera k porovnání je `03-nad-hristem.png`
při zapnutém S2, před opravou a po ní (referenční S2 vypnuté není
srovnáním této opravy).

## Kontrola před pokračováním do S3

```sh
python3 Data/Adjacent/okruzni.py
python3 Data/Adjacent/check-okruzni.py
./build.command
./check.command okruzni-a 1440 833 -okruzniProof -okruzniBase -atmoTime 12:40 -atmoWeather dry -atmoWet 0 -batchmode
./check.command okruzni-b 1440 833 -okruzniProof -atmoTime 12:40 -atmoWeather dry -atmoWet 0 -batchmode
./check.command okruzni-dest 1440 833 -okruzniProof -atmoTime 18:50 -atmoWeather rain -atmoWet 1 -batchmode
./check.command okruzni-svahy 1280 720 -svahy -atmoTime 18:50 -atmoWeather rain -atmoWet 1 -batchmode
```

Délky z finálních vařených dat: jižní přístup 96,9 m, severní 133,4 m,
jízda 137,9 m tam a 136,7 m zpátky. Na pěti styčných hranách shodné
výškové vzorky; nejhorší rozdíl průřezu X924 je 6 mm na asfaltu, ostatní
průřezy v milimetrovém zaokrouhlení shodné. Připojení nové pohledové
části je 57 056 m² bez překryvu. Tohle jsou metry herního modelu,
nikoli certifikované cestářské, dopravní nebo bezbariérové parametry.

Herní pravidla pohybu byla spuštěna v .NET 8 se zástupnými Unity API.
Oba pěší vstupy projity oběma směry, obě jízdy bez nárazu; S1 stejný
výsledek, celý most pěšky, výjezd i návrat po starém svahu a šesti
původních zastávek linky 9 bez kolize. **Unity/Metal snímky,
snímkování a odrazy za deště v této pracovní větvi stále vyžadují
nativní kontrolu.** Porovnat `01-prijezd` a `02-vstup`, hráčskou
polohu pod hřištěm `03-nad-hristem` a navázání na existující S1.
Pouštět s `-okruzniBase` jen pro úmyslnou referenci; bez volby je
chybějící dlaždice selhání. Nativně zkoumat zejména přerušení malby
vozovky, temnou plochu při orbitech u dvora, krajní zorné pole na X900
a stínování mimo vyhrazený světelný atlas. Takto podloženou další vlnou
je skutečná zatáčka k Větrné, nikoli přeskočená část sídliště.
