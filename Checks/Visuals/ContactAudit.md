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
