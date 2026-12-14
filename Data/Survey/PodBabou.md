# Pod Babou 73/2 – záliv, obruba, návazný chodník

**Jediná strana, směr vzhůru:** [pasport DSZO 73](https://www.dszo.cz/komunikace/?page=zastavky&pasport=73), záložka 73/2, fotografie 1. 12. 2025 10:10:46. Na snímku je světlá nástupní vozovka v úrovni jízdního pruhu; za jedinou vnější obrubou je souvislý šedý chodník. Fotka je pouze ověřovací reference, žádné její pixely, loga ani reklamy v klientu. Není z ní možné vyčíst stavební rozměry ani ověřit dnešní podobu středního ostrůvku. Protisměr 73/1 (fotografie 10:07:07), ostrůvek, zeleň mimo nástupiště a průběh samotné komunikace se nemění.

Podkladem jsou uložená data [OSM](https://www.openstreetmap.org/copyright) (ODbL): vzestupná větev K Pasekám [40531956](https://www.openstreetmap.org/way/40531956), chodník [180091729](https://www.openstreetmap.org/way/180091729), označník [388305569](https://www.openstreetmap.org/node/388305569). V herních metrech je kolmý průmět označníku na osu `(90.949, 985.603)` a původní označník zůstává `(97.308, 982.213)`. Záliv přidává 2,91 m v plné šíři na vnější straně původní vozovky, s oblým náběhem a výběhem po témže svahu. Poloha je podložená; šířka a oba náběhy jsou herní geometrie, ne geodetické zaměření.

- Původní obrubník byl mezi zálivem a jízdním pruhem; teď je jen na skutečném vnějším okraji. Asfalt a světlý beton jsou různé části téže sítě, ne překryté desky. Za zvýšenou hranou je chodník a úzký tlumený varovný pás. Žádný nový přechod.
- DMR © ČÚZK [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) určuje přesně stejné výšky před, uvnitř i po změně. Mění se jen rozdělení ploch do místní obruby, dláždění a zálivu. `SlopeDetail.bytes` (terénní most, trasy i obě polohy zastávky) beze změny. Maska `PB01` je z téže geometrie jako triangulace.
- Trolejbus na stávající herní lince 9 se do zálivu odkloní jen při průjezdu kolem 73/2, dveře sedí vedle obruby. Sedm sekund stání a ostatní zastávky stejné, trolej zůstává na původní větvi; po zavření dveří trolejbus ještě před výjezdem dá přednost souběžnému proudu stejného směru. Ostatní vozidla, protisměr a jejich kolizní obálky se nemění. Nejde o nový jízdní řád DSZO ani o rozšíření hratelných hranic.

## Ověření

```sh
python3 Data/Survey/slope.py
python3 Data/Survey/check-pod-babou.py
# Volitelně --baseline adresář se Slope.bytes a SlopeDetail.bytes z 251fc8d
python3 Data/Survey/check-slope.py
python3 Data/Survey/check-joins.py
python3 Data/Survey/check-transit.py
./build.command
./check.command pod-babou 1440 833 -podBabouCheck -atmoTime 12:40 -atmoPause -atmoWeather dry -atmoWet 0 -batchmode
./check.command pod-merge 1440 833 -podBabouCheck -podMergeSweep -batchmode
./check.command pod-babou-rain 1440 833 -podBabouCheck -atmoTime 18:50 -atmoPause -atmoWeather rain -atmoWet 1 -batchmode
./check.command line9 1440 833 -passengerCheck -passengerAprons -batchmode
./check.command svahy 1280 720 -svahy -batchmode
```

Místní nativní průjezd kontroluje původní označník, okraj vnější obruby, obálku trolejbusu po 25 cm, výstup i nástup cestujících během jednoho stání, průchozí chodník a odjezd osobního auta do původního pruhu. Snímky: `01-najezd`, `02-vystup`, `03-nastup`, `04-chodnik`, `05-prujezd`.

Dříve se při nájezdu dodávky v podélném odstupu asi 55 m v okamžiku příjezdu do zastávky vozidla zaklínila bez překryvu. Trolejbus zastavila kolizní zkouška prostoru, který při vytočení zabírá záď, dodávku hlavní kontrola odstupu. `-podMergeSweep` testuje původní záliv bez dopravy i s dodávkou v 49 počátečních polohách a 12 pomalejších variantách; test očekává pro oba průjezd za výběh bez překryvu, vystoupení, nastoupení a stejné sedmisekundové stání. Nově se může prodloužit jen čekání se zavřenými dveřmi, dokud je mezera v hlavním pruhu malá.
