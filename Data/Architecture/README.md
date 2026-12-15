# Registr architektury

Tři skutečné vzory, ne tři nové generátory: [Kongresové centrum](manifests/kongresove-centrum.json)
(celá skořepina a samostatné LOD), [U13](manifests/utb-u13.json)
(sousední současná stavba na vlastní parcele) a [KFBZ 15](manifests/kfbz-15.json)
(výměna jediného pole ZCK1, bez dalšího rendereru). Techniku a materiály sdílej;
budova 14 není knihovna 15 a `U13` v centru není tovární budova 13.

## Jeden záznam na vizuální změnu

- Zkopíruj nejbližší příklad z `manifests/`. Název souboru je stabilní `id`.
  Přidej přesné období, odkaz na objekt nebo dokument, význam zdroje a poznámku
  co je stylizace. `parcel.osm_way` je OSM identifikátor objektu, nikoli číslo
  katastru. `parcel.survey` odkazuje na místní popis výřezu; změna zdrojové
  mapy sama o sobě nevyžaduje nový záznam. Revizi zvyš při úpravě záznamu.
- Nový C# kód a unity assety dávej do `District/Assets/Architecture/` nebo, jen
  je-li potřebuje `Resources.Load`, do `District/Assets/Resources/Architecture/`.
  `files` mapuje cestu na SHA-256. Zapiš i přidružená `.meta` (včetně složek),
  volitelně také zdrojový bake v `Data/`. Sdílený asset má jednoho vlastníka
  v registru; další využití odkaž v poznámce. Graf všech závislostí se nesleduje.
  Při přidání nebo výměně kitu se drž importu stávajících modelů.
- V `TownBuildings.cs` nebo `SurveyBlock.cs` označ pouze blok dotčeného
  vzhledového napojení komentáři `// ARCHITECTURE:BEGIN <id-sekce>` a
  `// ARCHITECTURE:END <id-sekce>` na vlastních řádcích; nevnořuj je.
  `hooks` mapuje identifikátor na SHA-256 obsahu mezi značkami. Je-li
  samostatný asset bez tohoto napojení (např. sdílený stavební modul), ponech
  `hooks` prázdné a způsob vložení popiš. Změny terénu, kolize či trasy
  dělej zvlášť. Pojmenuj ověřený fallback a odchylku od předlohy.
- `triangles` uvádí rozpočet/detail zaznamenaný pro daný asset, ne pro celou
  scénu. `far: null` potřebuje důvod (např. 1 512 trojúhelníků spojených do
  existující sítě). Po změně evidovaných souborů či hooku aktualizuj i `proof`:
  co se ověřilo, kde je porovnání a co ještě vyzkoušet v běžném buildu.

## Kontrola před PR

```sh
# Vypíše SHA současného souboru nebo vypsané sekce, nic nepřepisuje.
python3 Tools/Architecture/check.py --hash District/Assets/Scripts/CongressCentre.cs
python3 Tools/Architecture/check.py --hook kc-install

# Po přidání souborů do Gitu, místo HEAD použij skutečnou základnu PR, je-li jiná.
python3 Tools/Architecture/check.py --base HEAD
python3 -B -m unittest discover -s Tools/Architecture
```

Otisk textových souborů používá LF i při checkoutu s CRLF. Binární asset se
hashuje po bajtech. Stav PR kontroluje tvar záznamů, oddělené role zdrojů,
dostupnost souborů v repu, otisky, spárovaná metadata a kolizi jejich GUID se
zbytkem `District/Assets`, záznamy nových souborů ve dvou architektonických
složkách a výslovně označené bloky. U změněných záznamů porovná revizi a doklady
s cílem PR. Nepředpokládá, že je [GitHub kontrola](../../.github/workflows/architecture.yml)
povinná pro merge; to vyžaduje pravidlo v nastavení GitHubu.

CI neprochází web zdrojů, nepotvrzuje práva, estetiku, skutečný počet trojúhelníků
procedurálních meshů, kolizní obálku, záběry ani nativní Unity. Hodnota `pending`
je závazek k ruční kontrole, ne úspěšný test. Neregistrované starší budovy a
změny mimo vyznačené bloky a dvě složky nejsou plošně hlídané.

Pro test z herní kamery vycházej z postupu v konkrétním záznamu a
odkazované dokumentaci. U sousedů KC a U13 zkontroluj také společný pohled
a průchod mezi nimi; u knihovny posuzuj osu dveří z platformy, nikoli z věže.
