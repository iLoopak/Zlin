# Výlohy: Čepkov, K Pasekám a centrum

Šest vybraných budov, ne plošné rozmístění obchodů podle typu domu.
Hra přebírá skutečný půdorys a druh provozu. Nápisy, výtvarné motivy,
řez výlohou, osvětlení, zboží a pozice dveří jsou autorská interpretace.
Nejde o soupis dnešních nájemců ani o kopie firemních fasád. Do klienta
se neimportují jména provozovatelů, fotografie ani mapové dlaždice.

## Jak místa najít

Souřadnice jsou v herních metrech X/Z, bod 69 cm před zavřenými dveřmi.
Hrana je index v serializovaném obrysu od nuly, ne v původním XML.

| Místo | Podklad OSM: půdorys a typ | Sektor / hrana | X / Z |
| --- | --- | --- | --- |
| Dva sady, potraviny | [55729286](https://www.openstreetmap.org/way/55729286) supermarket | Slope / 6 | −46.86 / 678.34 |
| Banka s bankomatem | [33903920](https://www.openstreetmap.org/way/33903920), [banka](https://www.openstreetmap.org/node/6185749507), [bankomat](https://www.openstreetmap.org/node/3418008109) | Centre / 0 | 847.20 / 70.90 |
| Pekárna | [33903899](https://www.openstreetmap.org/way/33903899), [pekárna](https://www.openstreetmap.org/node/810141606) | Centre / 13 | 604.34 / 188.45 |
| Lékárna s výdejem za sklem | [55781162](https://www.openstreetmap.org/way/55781162), [lékárna](https://www.openstreetmap.org/node/6473949935) | Centre / 4 | 719.81 / 78.00 |
| Prádelna | [55972887](https://www.openstreetmap.org/way/55972887), [prádelna](https://www.openstreetmap.org/node/4417515156) | Slope / 4 | −19.91 / 829.51 |
| Nákupní pasáž | [36987659](https://www.openstreetmap.org/way/36987659) nákupní centrum | Slope / 7 | 501.75 / 571.01 a 505.88 / 594.38 |

**Dva sady.** Západní průčelí má 32,93 m. Vlevo při pohledu z parkoviště
je prosklené zádveří u zakončení pěší trasy 55971386, vpravo kryté vozíky.
Na regálech stojí stupňovité přepravky. Pohled z auta využívá mírně
skloněné štíty a střešní znamení. Provozní strany mají svody, rolety a
světlíky. Čáry stání a pásy pro pěší respektují parkoviště 55729294 a osy
55729295, 99467936, 103698025. Nejde o přidání fyzických aut ani o úpravu
jízdních pruhů. Nástupní plochy jsou v úrovni chodníku, bez nové překážky.

**Pasáž.** Jediné průčelí podél cest 55971422 a 59283665. Vnitřní body
cca 2,4–5 m od líce se promítají na výstavní panely, ne na sedm samostatných
vstupů. Vzdálenost podél hrany od jižního konce: sport 16,13 m
([13637852333](https://www.openstreetmap.org/node/13637852333)), oděvy
31,01 a 48,28 m ([11586556779](https://www.openstreetmap.org/node/11586556779),
[11586556778](https://www.openstreetmap.org/node/11586556778)), lékárna
76,37 m ([9946694384](https://www.openstreetmap.org/node/9946694384)), pro
mazlíčky 84,89 m ([11586556776](https://www.openstreetmap.org/node/11586556776)),
hračky 120,35 m ([4882412023](https://www.openstreetmap.org/node/4882412023)),
obuv 132,89 m ([13637909605](https://www.openstreetmap.org/node/13637909605)).
Vstupy a výlohy jsou scénografie. Všech šest budov zůstává uzavřených.

## Volitelná drogerie · Dlouhá 507

[Blender před a po, omezení a záběry pro Unity](../../Checks/Visuals/Dlouha507/README.md)

Přepínač `-dlouha507` mění pouze západní hranu 0 v Centre, dlouhou 14,897 m.
Půdorys [OSM 55819950](https://www.openstreetmap.org/way/55819950),
RÚIAN 4182464. [Bod 810141607](https://www.openstreetmap.org/node/810141607)
leží uvnitř parcely. [Podklad pro adresu a druh prodejny](https://www.rossmann.cz/obsah/prodejny/zlin)
slouží jen k určení provozu. Zavřené dveře uprostřed jsou výtvarná volba.
Bod 69 cm před nimi má X/Z 879,70 / 69,76.

Střecha má Y 4,50 m. Řez v Y 2,93 m nahradí tři nízké řady původních
oken a ponechá horní řadu. Vitríny sahají 73,5 cm do domu. V úrovni očí
vyčnívají nejdál madla o 16,6 cm. Neprůhledné sklo ze společného shaderu
leží za výrobky, přední rovinu naznačují příčky a odlesky. Model nepřidává
interiér, podlahu, chodník ani kolize. Export pouze této sady v Blenderu 4.5.17
ponechá původních šest balíků beze změny.

```sh
blender -t 2 -b --factory-startup --python-exit-code 1 --python Data/Shopfronts/bake.py -- --dlouha507-only --blend Build/Shopfronts/Dlouha507.blend
python3 -B Data/Shopfronts/check.py
```

## Rozšíření a kontrola

- Ověřit druh provozu i obrys. Nepřiřazovat značku, náhodnou nejbližší
  budovu ani obchod podle samotného typu stavby. Ověřit přilehlou cestu.
  Uvnitř obchodního centra neslibovat samostatný vchod z ulice.
- Osa u běží po hraně ve směru stávajícího prstence, kladné v ven, h je
  výška nad zvolenou základnou. Přenést rozměry a typ detailů do bake.py.
  Při změně geometrie aktualizovat také meze v check.py. Nová provozovna
  vyžaduje záznam v Shopfronts.cs, zkoušku dveří a vlastní záběr.
- Geometrie používá stávající formát ZCK1. Přidává se jen geometrie do rendereru
  parcely. Šest souborů má 3 406 444 bajtů, 93 077 vrcholů, 35 659
  trojúhelníků před odečtením nahrazených fasád. C# ověřuje identitu
  a koncové body hrany a výšku střechy s tolerancí 25 mm. Nesedící,
  chybějící či nečitelná sada ponechá původní dům. Kolize, navigace,
  parcely, náhodná posloupnost a horní podlaží zůstávají původní.
  Výjimkou je samostatný supermarket, jehož celý vnější plášť se mění
  ve stávající hranici. Původní střechu nekreslíme pod novou.
- Opakování z kořene repozitáře, Blender 4.3.2, bez síťových služeb.
  Přepínač pro uložení pracovního .blend je volitelný. Písma Barlow
  Condensed a IBM Plex Sans z Dispečinku se převádějí na geometrii.

```sh
blender -t 3 -b --factory-startup --python-exit-code 1 --python Data/Shopfronts/bake.py -- --blend Build/Shopfronts/obchody.blend
python3 -B Data/Shopfronts/check.py
./build.command
./check.command shop-a 1440 833 -shopCheck -shopBase -atmoTime 12:40 -atmoPause -atmoWeather dry -atmoWet 0 -batchmode
./check.command shop-b 1440 833 -shopCheck -atmoTime 12:40 -atmoPause -atmoWeather dry -atmoWet 0 -batchmode
./check.command shop-night 1440 833 -shopCheck -atmoTime 20:10 -atmoPause -atmoWeather rain -atmoWet 1 -batchmode
```

`check.py` nezávisle načte balíky, rozměry a normály, ověří průchodnou
výšku, servisní uličku a rozpočet. Ve hře kontrola očekává šest sad
(nula s -shopBase, pouze pro -streetTest), ověřuje průchod podél výloh,
dveře i pevnou parcelu za nimi, nástup a výstup na parkovišti a chůzi od
stání k potravinám. Zkušební body jsou samostatné starty běžné kamery,
nikoliv simulace celé trasy mezi obchody. Prohlédnout všech devět záběrů
za dne i za deště, zejména čitelnost na šikmých štítech a napojení prahů.

## Původ dat

Podklady [centrum](../Survey/Centre.md) a [Čepkov a svah](../Survey/Slope.md)
stažené 12. 12. 2026. Kategorie provozů a polohy výše: © [OpenStreetMap
contributors](https://www.openstreetmap.org/copyright), odvozená databáze
pod [ODbL 1.0](https://opendatacommons.org/licenses/odbl/1-0/). Výškové
podklady DMR 5G a DMP © ČÚZK, [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/);
použita stávající upravená herní mřížka.
