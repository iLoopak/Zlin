# Gahurova: dvě různé výškové situace

## U Zámku ↔ autobusové nádraží

V místních metrech X/Z začíná pěší podchod na (373,41; 262,87)
a končí na (395,18; 264,75). První kontrolní pozice auta je
(387,58; 261,76). Nejde o jízdní průjezd na náměstí Práce.

- V původním výřezu OpenStreetMap je [65644991](https://www.openstreetmap.org/way/65644991)
  osvětlený asfaltový pěší tunel ve vrstvě −1. Obecný importér záměrně
  vynechává tunely: povrchový pás přímo přes vozovku by zde byl chybou.
  [37289446](https://www.openstreetmap.org/way/37289446) ze strany
  U Zámku má 26 betonových stupňů s madlem, bez rampy.
- Západní napojení [65645008](https://www.openstreetmap.org/way/65645008)
  vede podél nádraží. Modeluje se jako dolní chodník až k hranici
  hratelného centra, nikoli celý zakrytý úsek podél nádraží.
- Šířka 2,90 m, rozdělení schodiště na 13 + 13, výšky prahů, obklad,
  zábradlí a světla jsou herní rekonstrukce, nikoli zaměření stavby.
  Obě ústí a schody mají vlastní hrany v triangulaci. Strop se odkrývá
  jen při chůzi dole. Z horní vozovky se hráč nepropadá a z chodby
  nenastoupí do auta stojícího o patro výš.

## Trávník pod mostem

Z druhé pozice (388,17; 368,40) je uliční terén asi 8,45 m **pod**
mostovkou. [67026071](https://www.openstreetmap.org/way/67026071)
je příjezd do [parkoviště](https://www.openstreetmap.org/way/67026070),
nikoli slepá ulice s obrubníkem uprostřed stání. [38303995](https://www.openstreetmap.org/way/38303995)
je v podkladu současně parkoviště a budova. Výška střechy je odhad
225,4 m Bpv z ČÚZK DMP (medián uvnitř půdorysu, odstup 1 m, krok 0,7 m).
Fasáda, rozmístění stání, aut a odstavených autobusů jsou výtvarné.
Dole je kulisa mimo hratelný koridor, ne nová odbočka z mostu.
Herní trasa trolejbusu, obě horní pěší hrany a profil mostovky zůstávají.

## Kontrola

Zdroj a licence: © [přispěvatelé OpenStreetMap](https://www.openstreetmap.org/copyright)
a ČÚZK, viz [Centrum](Centre.md) a [Svahy](Slope.md). Hodnoty z obou
tunelových cest se opírají o uzly zachované v navazujících cestách;
pro opakování není potřeba stahovat rastrová data.

- V prostředí pro průzkum: `python3 Data/Survey/centre.py`, potom
  `python3 Data/Survey/slope.py`. Skripty `check-gahurova.py`,
  `check-joins.py`, `check-centre.py`, `check-slope.py` a
  `check-transit.py` čtou výsledné prostředky přímo.
- V novém sestavení: `./check.command gahurova 1280 720 -gahurovaCheck`.
  První dvě kamery odpovídají výše uvedeným místům. Pak hráč od schodů
  běžnou chůzí dojde k nádraží, zpět přes východní práh a znovu po
  schodech nahoru. Kontrola ověří i kolizi s autem nad hlavou.
- Regrese: samostatné trasy `-svahy` a `-pracePassageCheck`.
