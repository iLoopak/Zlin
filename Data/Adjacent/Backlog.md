# Deset navazujících bloků Zlína

**Toto je seřazený zásobník, ne seznam hotových míst.** Místní X/Z jsou
metry v současné projekci (59 m posun po ose Z, natočení arctan .4,
společná výšková nula 227 m Bpv). Rozsahy jsou pracovní zájmové plochy.
Konečnou hranici určí skutečný blok ulic, průchozí vstup a čtyřmetrová
DMR dlaždice. Plochy uvnitř již hratelného města se nedělají znovu.

## Jak končí dnešní hra

| Pásmo | Hratelná hranice | Už hotové pohledové okolí, nikoli nová plocha |
| --- | --- | --- |
| Svit západ | X = −124 m | Podklad Site/North do X = −144 m, některé půdorysy budov 41/44 řezem procházejí. |
| Centrum východ | X = 906 m; Z nejvýše 328 m | Centre do X = 932 m a Z = 348 m; Dlouhá zatáčí k východu a opouští hru u Z ≈ 150. |
| Jižní Svahy | X = 646 m a Z = 1 388 m | Slope do X = 668; Slunecna (X = 668…808, Z = 780…1 196) bez hráčského pohybu/minimapy. |
| Výhled z budovy 21 | Toto není výstup z hratelné mapy | TowerVista má vlastní oddělené pohledové pokrytí. |

**Kandidáti k nativnímu ověření:** [S1 Slunečná](S1-Slunecna.md),
[S2 tradiční zástavba a komunitní dvůr na Okružní](S2-Okruzni.md).
Právě změněné plochy jsou omezené: první X 646…778, druhá po X = 900.
S3 má oddělené části: průchozí [pěší návaznost na Vršavu](Forest.md)
v pracovním kandidátu a dosud neotevřené celé ulice a jízdní trasu.
Postup po jednotlivých dílech neznamená otevřít dvory nebo plánované
silnice. Stav je třeba zkontrolovat v konkrétním sestavení.

První postup **po Okružní**, pak pěší trasa parkem přes les k Horní Vršavě,
potom souvisle od východního vstupu centra a nakonec souvisle tovární areál. Nezkracovat cestu na Středovou ani
do Zálešné fiktivním zástavbovým přemostěním.

| Pořadí | Blok se společnou hranou / ověřený přístup | Jeden výrazný detail | Závislost při převzetí |
| --- | --- | --- | --- |
| 1 S1 | **Slunečná → první východní obytný blok**. Přímý dotyk hranice X = 646 na Okružní (`180091722`) u Z ≈ 976; pěšina `65655679` přes X = 668. Přibližně X 646…778, Z 904…1090. | Pružně se stáčející výjezd ve svahu a vrstvený vstup na terasu u bloku `55976048`, nikoli další tovární fasáda. | Využít výšky a povrch stávajícího Slope/Slunecna, otevřít přiměřený souvislý úsek. Prodloužit viditelný dojezd trolejbusu. |
| 2 S2 | **Obloukem k prvnímu sousednímu kostelu a k pokračování sídliště**. Hranice se S1 kolem X ≈ 778, následuje pěšina `175260384`, obsluha `175260387`, dále Okružní. Orientačně X 778…914, Z 923…1095. | Moderní geometrie a promodelovaný přístup stavby `46350322` (ne vymyšlená gotika), více skutečných výškových hladin. | Spojit s S1 bez dvojí renderované vrstvy; zjistit, jak pěšina chodí podél svahu a kde vstupují auta. |
| 3 S3 | **Navazující zatáčka Okružní po Větrnou a první připojení Středové**, parcely od X ≈ 914, Z ≈ 1047 k uzlu (1050,7; 1156,4). Trasa `180091722` → `290670366`, napojení `26343168` a `65625160`. | Otevření delšího výhledu na údolí mezi obytnými skupinami a echte chodce na trase k zastávce. | Celý mezilehlý blok před Středovou; Budovatelská začíná až od X ≈ 1105, není bezprostřední soused a není v této etapě. |
| 4 S4/F1 | **Centrální park a Podlesí → skutečné lesní stezky → Horní Vršava IV**. Pěší pokračování od společného uzlu S3 388170103 přes park a okraj Pohádkového lesa, dál po 178943506 → 58723862 → 111734652 k uzlu 1272283903. Oblast lesa je OSM 26400. | Otevřená stoupající hrana sídliště přechází do tmavšího lesa a prudkého sestupu k ústí Horní Vršavy IV. | Současný kandidát je pouze pěší. Další fáze může sešít veřejné ulice Podlesí a doplnit z Kocandy ověřený příjezd po stávající silnici, nikoli silnici skrz les nebo podle pouhé studie. |
| 5 E1 | **Za divadlem do Potoků**. Pokračování od X = 906 na třídě T. Bati `791157566` a příčná cesta `26342973`; první blok X ≈ 906…1038, Z ≈ −46…146. Parcela `77170744` již přímo za řezem. | Různorodý rohový parter a skutečná návaznost chodníku, dokončený obvod divadla `33893999` bez rozříznutého rohu. | Společný profil průřezu X=932, nepřekreslit staré dopravní pruhy a zachovat legální části všech stávajících tras i vedle řeky/potoka. |
| 6 E2 | **Dlouhá–Kvítková**, pokračování od hrany E1, přes `40430018` do `9627795`; východní odbočení `25773558` do `47807739`. Zhruba X 908…1093, Z 140…282. | Skutečná orientace parteru k Dlouhé a jemná změna rytmu fasád u rohu, přechod na obou koncích. | Auditovat styk s pěší Rašínovou (`33541111`): neměnit ji na fiktivní silnici. |
| 7 E3 | **Vodní a Santražiny u nábřeží**. Pokračování Dlouhé `791157005` → `290670358`, boční napojení `791157006` a `33903947`. Zhruba X 949…1220, Z 278…445. | Přechod z uliční fronty do nižšího říčního profilu; potok a voda jen v místech ověřených průsečíků. | Nová skutečná spojka přes hranici Z = 328 a společné hrany E2; nepřeskakovat na druhý břeh bez zaměřené mostovky. |
| 8 E4 | **Další bezprostřední blok mezi Santražinami a Lešetínem**, přes `26342976` a první nároží `26342984`; pracovní rozsah X ≈ 1130…1336, Z ≈ 232…345. Nahrazuje vzdálenější Zálešnou. | Zklidněná vedlejší ulice s menšími domy a odlišnými předzahrádkami. | Napojení přes skutečné konce ulic E3, ne vymyšlený průjezd přes stavební parcelu nebo přes potok. |
| 9 W1 | **Svitské budovy 41–44 přímo západně od současného řezu**, zhruba X −232…−124. Hranou prochází J. A. Bati `290670360`, Vavrečkova `38287828` a po jižní straně třída `130294529`. Objekty `55729283`, `55729288`, `55729289`, `55729290`. | Dvě tváře stejné továrny: nakládací vrata a horní řada oken ze dvora, předěl z ulice. | Stávající parcely už zasahují do starého výřezu. Sešít jejich půdorysy podle ID, ne postavit kopie. Nový západní DMR index, bezpečný update Chart. |
| 10 W2 | **Svitské budovy 51–54 a nejbližší čelní zástavba u zastávky Poliklinika**. X asi −345…−232, až po W1; objekty `55729292`, `55731185`, `55971372`, `55971367`, přístřešek `1219542627`, přímé pokračování Vavrečkovy a třídy `40533366`. | Čitelný uliční parter směrem k zastávce a odlišená vazba na 53. budovu s bočním křídlem. | Mají-li v reálu části areálu zásobování/soukromý přístup, neotevírat všechny zkratky. |

## Zdroje a hranice jistoty

Ověřeno proti výřezům OSM API 13. 12. 2026; názvy, napojení a ID výše jsou
z těchto souborů, nejsou to přání podle jména čtvrti. © [OpenStreetMap
contributors](https://www.openstreetmap.org/copyright), odvozená databáze
[ODbL 1.0](https://opendatacommons.org/licenses/odbl/1-0/):
[východ](https://api.openstreetmap.org/api/0.6/map?bbox=17.666831,49.224231,17.676207,49.230109),
[svahy](https://api.openstreetmap.org/api/0.6/map?bbox=17.658658,49.230618,17.670009,49.237799),
[západ](https://api.openstreetmap.org/api/0.6/map?bbox=17.650292,49.219705,17.657893,49.224606).
V tomto soupisu není žádná nezměřená výška uvedena jako známá. Výšky a
styky prvního kroku čerpají ze [Svahů](../Survey/Slope.md) a
[Centra](../Survey/Centre.md): © ČÚZK [DMR 5G](https://ags.cuzk.gov.cz/arcgis2/rest/services/dmr5g/ImageServer)
a [DMP](https://ags.cuzk.gov.cz/arcgis2/rest/services/dmp/ImageServer),
[CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Nové díly
musí před pečením ověřit úplné pokrytí odpovídajícími výřezy. U vstupů
jsou výtvarné detaily interpretací; pravé polohy značek, otevírání
vchodů a stav budov není doložen každým půdorysem.

## Podmínka přijetí každé dávky

- Nejvýše 1–3 skutečně navazující bloky za dávku. Oddělit oznámení
  „auditováno“, „geometrie připravena“, „projeto v Unity“ a „vydáno“.
- Společný DMR řádek/triangulace, žádná zdvojená vozovka. Přímá
  návaznost průřezů asfaltu, obrub a chodníků na obě strany; existující
  trasy a dveře se nerozbijí. Pro novou cestu ověřit průchod a jízdu
  oběma směry, sklon a odstup od obrub než se mění kamera.
- Rozpoznatelná kompozice z běžného pohledu hry, jedna čitelná signatura
  s odpovídající hustotou fasád, porostu, mobiliáře a pohybu. Nepoužívat
  značky, tváře ani cizí obrázky. Scenérie mimo stopu hráče není hratelná
  a provoz se nesmí před kamerou přemístit skokem.
- Šetřit velikost balíčku, dlaždicové culling hranice a opakovatelnou
  geometrii. U každé nové plochy přiložit srovnatelný obrázek hry a
  kontrolu skutečného počtu/paměti/frametime, ne jen počet objektů v editoru.


**Dělení S3:** [S3a Okružní → jednosměrný návrat po Středové](S3-Stredova-Drive.md)
zpřístupňuje jen skutečný první silniční obvod a předává chodce do
existující trasy na Podlesí. Zbytek Středové, pokračování severně do
Okružní a dolní skutečný styk na Vršavě zůstávají samostatné kroky,
nikoli důvod znovu dláždit les nebo okolní chodníky.
