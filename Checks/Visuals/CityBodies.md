# Civilní karoserie: pilot `-cityBodies`

Bez parametru se používá původní vozový park. S parametrem se mění jen běžný
hatchback (0), sedan (1) a dodávka (4) v obou městských barvách. Ostatní profily
a speciální laky zůstávají na svých stávajících modelech. Není třeba přepínat
scénu ani zasahovat do uložené hry. Přepínač se načte při spuštění.

## Původ a výroba

Všechny tři karoserie jsou nové vlastní modely, bez stažených podkladů, cizích
textur, značek nebo log. Geometrie, materiálová pole i výrobní postup jsou
v `Data/CityCars/bake.py`. Rozměry se čtou z `Fleet.cs`, jednotlivé sady kol
pocházejí z projektového `Coachwork.Wheels`. Blender není závislostí hry.

```sh
blender -b -t 2 --factory-startup --python-exit-code 1 --python Data/CityCars/bake.py
python3 Data/CityCars/check.py
```

Ověřeno s Blenderem 4.3.2. Připojením `-- --save` lze navíc uložit pracovní
scénu do `Build/CityCars.blend`. Zdrojovým souborem zůstává skript. Kontrola
běží i bez Blenderu, ověřuje formát, měřítko, mezery kolem kol, normály, směry
stěn, osazení světel, oddělení žebříku, velikost i rozpočet trojúhelníků.

## Sestavení

- Pro každý profil se při prvním použití načte jednou soubor ze složky
  `Resources`. Nesouhlasí-li formát nebo referenční rozměry, hra ohlásí
  varování a vrátí se na původní model. Změnu rozměrů řeš novým exportem.
- Malý vůz má tmavou střechu s přesahem vzadu, sedan samostatný kufr a střešní
  okno, dodávka žebra, větrání, boční posuvné dveře a podle laku i žebřík.
  Průhledy do kabin jsou stylizované ve stávajícím materiálu hry.
- Zachováno: poloha a poloměr obou náprav, čtyři samostatné skupiny světel,
  původní kontaktní stín, sestavení stojícího i pojízdného auta. Žádné nové
  komponenty, samostatné materiály, chod za snímek ani změny jízdního modelu.
- Formát ZCV1 je little-endian. Hlavička `<4sI8f8I`: signatura, profil,
  poloviční šířka a délka, zadní a přední náprava, poloměr, výška, spodní
  hrana oken, poloha čelního skla, šest výlučných konců rozsahů vrcholů
  (tělo, levé a pravé přední světlo, levé a pravé zadní světlo, nosič),
  počet indexů základní a celé karoserie. Vrcholy `<6h5B`: poloha v desetinách
  mm, normála krát 32767, RGB (ff00ff = aktuální lak), materiál, intenzita
  krát 64. Následují 16bitové indexy, nejprve karoserie, pak nosič.

## Rozpočet

Měřeno z C# sestavení včetně kol, bez společného nezměněného kontaktního stínu.
U pojízdné verze je počet součtem karoserie a dvou párů kol. Každý pár zůstává
na vlastním kloubu. Stojící verze slučuje kola do karoserie.

| Profil | Původní vrcholy / trojúhelníky | Pilot vrcholy / trojúhelníky | Velikost zdroje |
|---|---:|---:|---:|
| Hatchback | 24 720 / 13 208 | 11 261 / 10 444 | 158 813 B |
| Sedan | 24 960 / 13 328 | 11 365 / 10 548 | 159 925 B |
| Dodávka | 24 888 / 13 396 | 11 454 / 10 584 | 175 414 B |
| Dodávka s nosičem | 25 224 / 13 564 | 12 270 / 10 992 | ve stejném souboru |

Celkem 494 152 B před kompresí. Počet renderovacích objektů na vůz se nemění:
stojící 2, pojízdný 4 včetně stínu. Nejde o měření GPU ani draw calls.

## Nativní přejímka po sestavení přehrávače

```sh
./check.command city-before 1440 833 -fleet
./check.command city-after 1440 833 -fleet -cityBodies
./drive.command -bodyWearCheck -cityBodies
./drive.command -parkedWearCheck -cityBodies
./check.command city-transfer 1280 720 -rideTransferCheck -cityBodies
open -n Build/Zlin-Rain.app --args -cityBodies -atmoTime 12 -atmoWeather dry -atmoWet 0 -atmoPause
open -n Build/Zlin-Rain.app --args -cityBodies -atmoTime 23 -atmoWeather rain -atmoWet 1 -atmoPause
```

Porovnej `fleet.png` v obou výstupech. V logu nesmí být návrat na původní model
(`Using the original shell`). V živé ulici zkontroluj přesah střech, oba laky,
otáčení kol a kontakt se zemí, odlesky skel a rozlišení zhasnutých a rozsvícených
světel i ze standardní kamery. Vzhled v Blenderu nenahrazuje kontrolu v Unity.
