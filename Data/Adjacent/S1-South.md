# Jižní Svahy · pod Slunečnou (S1-jih)

Souřadnice jsou v místních metrech hry (kladné Z k severu). Původní
obdélník atlasu má při dvou pixelech na metr X = −135…917, Z = −180…1400.
Není celý hratelný. Původní základ svahu sahá do X=646; [S1](S1-Slunecna.md)
a [S2](S2-Okruzni.md) otevírají výběžky až od Z=904, respektive Z=884.

**S1-jih** přidává 17 760 m² uvnitř rámu, nikoli novou čtvrť za ním.
Je to X=646…798, Z=784…904 minus již otevřené X=774…798, Z=884…904.
Překryv o 4 m směrem na sever ponechává prostor pro poloměr pohybu při
přechodu přes Z=904. Na západním okraji i na napojení S1/S2 je tentýž
povrch pro pěší a pro auta. Nepropojuj dvě slepé ulice novou silnicí.

- Dolní silnice OSM 26343164 končí v (762,25; 811,72). Horní rameno
  1547520904 → 26343166 končí v (731,42; 882,08). Na západ od X=646
  obě pokračují po starých skutečných osách.
- Západní chodníky 58902148 a 768263769 spojují mj. 109437428,
  109437377, 58902868, 109437464 a 58902863. Na sever se dá jít
  po 58902145 a 186927025, případně 33878421 a 33878419.
  Na strmých úsecích se používá stávající členitý povrch, ne nový
  hladký pás. Sklon odpovídá terénu ve hře, ne ověřené bezbariérovosti.
- Stavby 55609131 a 55976042 protíná řez X=668; namísto dělených
  průčelí se vykreslí vždy jedna skořápka podle uloženého obrysu OSM.
  Stejnou výtvarnou sadu mají sousední 55976043, 55976044 a 55976033.
  Odstíny, lodžie, členění oken, vstupní stříšky a vrata jsou výtvarný
  návrh, nikoli tvrzení o přesném využití či podobě konkrétního domu.
  Vstupy domů 55976042 a 55976043 míří proti sobě na oba konce
  pěšiny 58902861. Jsou to zavřené dveře bez interakce a interiéru.
  Každý původní kolizní obrys a průběh generátoru náhodných čísel
  zůstává; nové pláště další kolize nezakládají. Lavička u cesty
  (749,90; 866,61) má nově kolizi jako ostatní přístupné lavičky.

## Data a opakování

Podklady jsou už v repozitáři: [původ a vymezení podkladů](../Survey/Slope.md#původ-dat).
© [OpenStreetMap contributors](https://www.openstreetmap.org/copyright),
odvozená databáze `SvahySouth.bytes` pod [ODbL 1.0](https://opendatacommons.org/licenses/odbl/1-0/).
© ČÚZK DMR 5G a DMP, [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/).
Odvození: výřez kategorizovaných trojúhelníků `Slope.bytes` a
`Slunecna.bytes`, obrysy z `slunecna.json.gz`, výšky a počet podlaží
z původních zdrojů. Bez přenosu fotografií nebo cizích rastrových map.
Původní dlaždice, terénní mřížka a její souřadnice se nemění.
Nový soubor je řídká změna atlasu a pět obrysů s triangulací,
nikoli další podklad přes existující terén.

```sh
# Kontroly z kořene repozitáře. Pro novou přípravu spusť první příkaz bez --verify.
python3 Data/Adjacent/svahy_south.py --verify
python3 Data/Adjacent/check-svahy-south.py
python3 Data/Adjacent/check-slunecna.py
python3 Data/Adjacent/check-okruzni.py
```

Délky z kontrolních os: 135,7 a 98,5 m autem, 259,9 + 64,0 + 26,1 m
pěšky (každá jedním směrem). Na řezu X=668 shodné úseky silnice 14,630 m,
chodníků 5,402 m, parkování 1,850 m. Společný sloupec DMR je bitově shodný.
Stará zeď na mapě se vymění jen v nové ploše a půlmetrovém lemu.

## Přehrání v Unity

V běžném sestavení je blok aktivní při přítomnosti platných S1, S2
a `SvahySouth`. Chybějící nebo nesprávný formát znamená původní hranici.
Pro srovnávací běh s původním výřezem použij `-classicMap` (pouze Slunečnou vrátí `-streetTest -svahySouthBase`).
Během průchodu za hráče vydává povely herní simulace; jen počáteční
polohy nezávislých zkoušek jsou umístěny napevno.

```sh
./build.command
./check.command svahy-jih-pred 1440 833 -fast -svahySouthProof -svahySouthBase
./check.command svahy-jih 1440 833 -fast -svahySouthProof
./check.command svahy-jih-lavicky 1440 833 -fast -furnitureCheck -batchmode
./check.command svahy-jih-s1 1440 833 -fast -slunecnaProof
./check.command svahy-jih-s2 1440 833 -fast -okruzniProof
```

Na .NET 8 se zástupnými Unity API prošly všechny tři pěší
úseky tam i zpět, obě silnice v obou směrech bez nárazu, regresní
průchody S1 a S2 a kontrola mobiliáře (6/7 a 7/7 přístupných laviček
v dlaždici Slunecna). Není to obrazový test Unity. Nativní ověření kombinovaného Mac sestavení prošlo pro pěší trasy i obě
silnice a zachytilo stejné tři záběry přímo z hry.
