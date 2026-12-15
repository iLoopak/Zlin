# Zlín · knihovna vegetace, první sada

Deset lokálních exportů k soukromé výtvarné revizi: tři stromy, tři
keře, tři skupiny podrostu a samostatný volitelný díl kořenů. Žádné
souřadnice z mapy, umístění do scény, kolize, změna základní hry,
nová nastavení ani soubory v Resources. Všechny počátky jsou v metrech,
osa **Y nahoru**, půda y = 0. Jde o výtvarné typy, ne o inventář konkrétních
jedinců ve Zlíně.

## Co vybrat a kam

| Export | V čem se liší | Blízko / střed, trojúh. |
| --- | --- | ---: |
| `alejova-lipa` | Jeden štíhlejší kmen, kompaktní zvednutá patra větví, tmavě zelená. Alej či náměstí; mimo svislý profil průchodu a trolejí. | 3 557 / 1 423 |
| `parkovy-dub` | Silné nerovnoměrné rozsochy, plochy koruny s mezerami, klidné olivové tóny. Solitér do parku s prostorem na širokou korunu. | 4 698 / 1 888 |
| `krajova-briza` | Tři světlé různě vysoké kmeny, jemné a lehce svěšené výhony, světlejší barvy. Okraj lesa, nikoli pravidelná řada. | 4 973 / 2 156 |
| `volny-ker` | Nepravidelný opadavý objem se vzdušným úpatím. Záhon mezi stromem a volným trávníkem. | 674 / 312 |
| `kvetouci-ker` | Nižší do šířky, drobné světle krémové skupinky květů mezi zelenými listy. Použít po jednotlivých skupinách, ne souvisle. | 728 / 336 |
| `nizka-obruba` | Dlouhý nízký zelený lem. Pouze za hranicí průchozí plochy, ideálně ne před výlohou či označníkem. | 721 / 336 |
| `kratky-trs` | Čtyři různě vztyčené krátké trsy pro sporadický okraj trávníku. | 48 / 32 |
| `kulaty-podrost` | Nízké skupiny širších listů do polostínu, mezi trsy a odhalenou zem. | 44 / 28 |
| `lesni-kaprad` | Krátké vějíře složených listů, které mají jiné proporce než tráva. Lesní okraj nebo polostín, ne městský obrubník. | 36 / 24 |
| `dub-koreny` | Tři přirozeně ubíhající nízké hřbety pouze k vybranému dubu. Není to další strom. | 300 / 108 |

Dubový kořenový díl má stejný počátek, měřítko a otočení jako dub a
překrývá jeho stávající patu; nevyžaduje kopii celé koruny. Viditelné
vrcholy pod 28 cm, konce zanořené, celá větev dosahuje nejvýš cca
1,5 m od počátku. Na vozovce ani chodníku ho nepoužívat. Na svažitém
místě kořeny zapustit nebo je vynechat, nepřizpůsobovat jim chodník,
neprotahovat je skrz obrubu. Model samotný kolize negeneruje.

Rozestupy vycházejí z obálky `bounds` v `FloraLocal.json` po změně
měřítka a otočení. Ponechat skutečné průhledy a bezpečnou výšku nad pěší
trasou. Kořenový bod osadit na zaměřenou zem; nedrapírovat podle terénu
celý kmen ani korunu. Ve skupinách střídat měřítko a otočení podle
`scale_range`, kresbu korun dále nemnožit náhodným rozhozem. Nízké
rostliny jen do existujícího trávníku/zeminy, ne do spár dlažby či
krytého průchodu. Několik konkrétních různých skupin je lepší než
stejná hustota na celé mapě.

## Geometrie, materiál a původ

- Modely jsou původní: kmeny tvoří zužované křivky, viditelné
  rozvětvení a pevné zalomené plochy s vykrojenými výhony. Žádný
  billboard otáčený za hráčem ani neprůhledné míče v koruně.
  Pro základní morfologii: [RHS – úzká lípa](https://www.rhs.org.uk/plants/51734/tilia-cordata-greenspire/details),
  [Woodland Trust – dub](https://www.woodlandtrust.org.uk/trees-woods-and-wildlife/british-trees/a-z-of-british-trees/english-oak),
  [Woodland Trust – bříza](https://www.woodlandtrust.org.uk/trees-woods-and-wildlife/british-trees/a-z-of-british-trees/silver-birch).
  Vlastní rozsochy a přizpůsobené měřítko; žádný obraz z těchto zdrojů nebo
  z mapové panoramy není v datech.
- Použitelná je stávající cesta `District/Park canopy`: neprůhledná kůra,
  neprůhledné vykrojené listy s cutoff .42, společný tvar ve stínu i v hloubce.
  Sdílený listový atlas `FloraLeaves.png` (1024²) vychází z již
  ověřené CC0 `ParkLeaves.png` a doplňuje původní výhony pro dub, břízu,
  květy, oblé listy a kapradí. `FloraBark.jpg` (768×256) zbavuje
  původní CC0 kůru jednolitého odstínu třemi sloupci a přidává vlastní
  tmavé lenticely do březové. Stávající atlasy a shader se nepřepisují.
  Viz [licence ParkArt](../ParkArt/README.md#podklady-a-licence) pro
  CC0 [Leaf Set 005](https://ambientcg.com/view?id=LeafSet005),
  [Leaf Set 027](https://ambientcg.com/view?id=LeafSet027) a
  [Tree Bark 03](https://polyhaven.com/a/tree_bark_03). SHA-256 zdrojů
  i výsledných souborů je v `FloraLocal.json`.
- Oba LODy sdílejí atlas, kmen a počátek. Při pozdějším osazení
  použít v daném snímku jednu úroveň, ne obě najednou; přepínat dle
  velikosti na obrazovce. Vzdálenost v JSON je jen výchozí podnět pro
  skutečnou herní kameru. Větrové odsazení už řeší shader; ponechat
  rezervu obálek aspoň 0,18 m. Nejde o měření FPS.
- Varianta ročního období není další mesh nebo atlas: přenásobit
  RGB listových vrcholů z `season_tint_srgb` v JSON; jejich A je
  režim pokrytí/větru a **nesmí se měnit**. Kůra má A=0 a netónuje se.
  Květ a lesní podrost jsou samostatné výtvarné typy pro příslušnou
  sezonu; nemají být v lednu automaticky obarvené na oranžovo.

### Výměnný soubor

`FloraLocal.bytes` je gzip s nulovým timestampem. Po rozbalení:
`<4sH>` marker `ZV01` a počet assetů, pro každé jméno jeden bajt
délky ASCII a jméno; poté čtyřbajtová délka a payload **near**, totéž
pro **mid**. Payload je přesně vrcholový/indexový záznam parkové
geometrie, avšak **bez světového offsetu nebo seznamu kmenů**:
`<2i>` počet vrcholů a indexů, `<3h3b2H4B>` na vrchol, následně
indexy uint16. Pozice 1/512 m, normály snorm8, UV unorm16, RGBA. Při
osazení předem ověřit hash archivu, jeho data a kapacity; nesměšovat
tento lokální formát s formátem celé mapové buňky `ZK01`. Žádný z
režimů v tomto commitu nezačne vytvářet renderery ve hře.

## Reprodukce a kontrola

```sh
python3 Data/VegetationLibrary/build.py
python3 Data/VegetationLibrary/check.py
blender -b --python-exit-code 64 --python Data/VegetationLibrary/showcase.py -- --out /tmp/vegetation-review
python3 Data/VegetationLibrary/check.py --proof /tmp/vegetation-review
# Volitelný, editovatelný ateliér s načtenými meshi a zabalenými texturami:
blender -b --python-exit-code 64 --python Data/VegetationLibrary/showcase.py -- --out /tmp/vegetation-review --only roots --blend /tmp/Zlin-vegetation-review.blend
```

Stavba a kontrola používají Python s Pillow. Blender načítá výhradně
výsledný binární export a atlas, nikoli rychlejší zástupný model.
Páruje náhled z očí a vyššího úhlu s detaily keřů, podrostu, paty dubu
a ortografickými siluetami near/mid. Ve shodné projekci mid zachová
82 % / 86 % / 82 % tmavé obrazové plochy koruny s kmenem, nejde o
výsledek přepínání nebo měření skutečného LOD v Unity. Vyvýšená kontrola
používá herní nominální 8,15 m rameno, 30° sklon a 57° objektiv, proto
mohou vysoké koruny přirozeně vycházet z rámu. Je to výtvarný ateliér mimo město,
ne screenshot Unity. Budoucí osazení musí zvlášť ověřit stíny,
střídání LOD a průchodnost ve skutečné herní scéně. Vizuální ani
výkonová zkouška v Unity v tomto kroku neproběhla.
