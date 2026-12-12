# Kontakty ve světě

Pro reprodukovatelné dvojice snímků z jednoho pohledu:
`./check.command kontakt 1440 833 -fast -contactFidelity -batchmode`.
Spusť pouze s grafickým zařízením. Když chceme porovnat konkrétní místo za pohybu,
spusť hru s `-contactOverlay`. Běžná hra nic nedokresluje.

Příznak `-contactFidelity` používá skutečný model a polohu ve scéně, ne
náhradní 2D kresbu. V každé sadě je snímek modelu, snímek téže kamery
s diagnostikou a `probes.csv`. Oranžová = pevný tvar ve výpočtu,
světle žlutá = hranice budovy/tvrdého vybavení, fialová = chodec,
tyrkysová = zdrojový průřez modelu nebo označení prahu. Modrá = volný
testovaný směr, červená = kde se sonda zastavila. Horní plocha se
nepovažuje za obyčejnou zem. Převislá lampa, deštník, sběrač ani stín
vozu nejsou celé pevné půdorysy.

Vzorkujeme tři úhly na vstupu, osm směrů k pevnému předmětu, pomalý i rychlý
nájezd s kolizním krokem hry. Hodnoty X/Z jsou metry; U/V je normalizovaná
poloha v obrazu (měřeno kamerou, nula dole). Řádky zdrojů odkazují na skript,
který model postavil. Jde o výběr skutečných míst, nikoli výrok o každém
domu ve městě. V této scéně je pevný/kloubový **trolejbus**, ne aktivní tramvaj.

## Druhá verze kontaktů

- **Auto:** všech šest typů ze stejného oblého profilu, včetně pokosu přídě/zádě.
  Šikmé stání v Práci už neblokují tři čtverce; zaparkované i převzaté auto
  používá stejný tvar. Například kombi kolem **(257.749, −59.565)** má 4,662 ×
  1,788 m bez nárazníků. Světlá kapsa vedle zkoseného rohu je průchozí.
- **Trolejbus:** přední a zadní díl kloubového vozu vycházejí ze stejných dvou
  tečen a čepu jako vykreslený vůz. Pevná část zahrnuje nárazníky a kola,
  nikoli přední zrcátka a sběrače. Krok kontaktu zahrnuje i otočení dlouhého
  článku. Nepřetržitý dotyk téhož tělesa nepočítá další ránu.
- **Chodec:** obrys sleduje ramena a hloubku trupu, nikoli velký společný
  kruh nebo deštník. Pěší se při čelním setkání pokusí vyhnout do skutečně
  volné strany. Stojí-li tam nábytek, zkusí druhou. Vůz při dotyku zabrzdí,
  pěší postavu neodhodí. Rozdílná výška patra nebo tunelu není kontakt.
- **Průchody:** ve směru středem zůstávají volné Ranní (−7.7, 39.85), hala 21
  (45.525, 39.833), Tržnice (243.735, −53.58) i Tisk pod kaštany
  (522.539, 128.727). Skutečná otevřená křídla a před vyčnívající
  zárubně mají vlastní malý tvar. Rampa podchodu respektuje vnitřní
  hranu madla, nikoli závěsné předměty v úrovni ulice.
- **Vybavení:** kruhový plášť sloupu v nízké výšce (5.65, 10.04) má skutečný
  poloměr 0,201 m; čelo svítidla je vysoko. Květináče odpovídají věnci,
  kruhový bazén (760.1, 118.4) skutečnému okraji 2,95 m.

`./check.command kontakty 1280 720 -fast -contactCheck` navíc automaticky
ověřuje průchozí kout zaparkovaného vozu, shodné tvary před/po převzetí,
vícesměrný krok kolem chodce, přímý i šikmý dotyk a nepřekrývání vrstev.
Neověřuje každou polohu končetiny, každý obrubník nebo každý prostor
na tisících metrů mapy.

### Trolejbus a člověk stojící vedle jeho dráhy

Samostatná změna pravidla předvídání, jen pro trolejbus a hráče. Běžné
předvídání fronty mezi vozidly a zastávky zůstávají. Dříve se vůz zastavil,
i když chodec nikdy nezasáhl jeho skutečný půdorys. Kontrola používá obě
části modelu a opravdu ušlou vzdálenost hráče, ne pokus o pohyb do zdi.
Počítá nejvýš 2,9 m dopředu, jen u hráče poblíž dráhy. Samotné zabránění
průniku nadále hlídá běžný pevný krok hry.

`-contactCheck` staví linku 9 na skutečné trase v centru přibližně
do (772.18, 75.36) s hráčem na (766.11, 76.01) a u Osvoboditelů do
(772.28, −168.38) s hráčem na (774.95, −162.81). Obě boční pozice
musí nechat trolejbus projet. Stejná sada ověřuje stojícího i právě
vstupujícího chodce v dráze a zásah zadního článku při zatáčení.
