# Strom v chodníku před kavárnou Ranní

Jde o [OSM strom 13061367862](https://www.openstreetmap.org/node/13061367862) v uloženém výřezu `Data/Zlin.osm.gz`, nikoli o náhodnou dekoraci. Ve scéně má kořen `(X 1.476335, Z 28.259296)`. Promítnutí do kamery ze snímku `04-corner-three-quarter.png` (1440 × 833) ho dává přibližně na pixel `(1020, 301)`, vpravo nad chodci. Druhý strom v trávě na snímku je samostatný (OSM 13061367864).

Herní chodník z `Site.bytes` je v řezu skrz strom 3,40 m široký (`X −0,50…2,90`). Strom, jeho stín, listí i kolize kmene zůstávají na stejném místě. Přibyla jen zapuštěná mřížka 0,90 × 0,90 m s úzkým lemem a otvorem pro kmen; nekolizní povrch kopíruje dlažbu i v místě hrany výškové sítě (`Z=28`). Mimo mříž zbývá 1,53 m volné dlažby na západní straně a 0,97 m na východě; s pochozí mříží vychází kolem kolize kmene 1,76 m a 1,20 m. Pěší trasa kolem stromu má dva stávající pruhy kolem `X=0,615` a `X=2,285`. Nejde o nové zaměření reality ani úpravu trasy či materiálu celé dlažby.

## Stejný snímek před a po

Na obou revizích použít stejný příkaz, jen jiné výstupní jméno (před úpravou `09a3d17`):

```sh
./build.command
./check.command RanniTree 1440 833 -threeQuarterCheck -vibrantCity -atmoTime 14:30 -atmoPause -atmoWeather dry -atmoWet 0 -batchmode
grep -E 'PLANTER|corner:|ROUTE PASS' Checks/RanniTree/player.log
```

Na `04-corner-three-quarter.png` má být vidět stejný strom a v jeho patě mříž. Záběr, lavičky, světla, polohy a pózy chodců, povrch a kolizní otisk mají zůstat stejné. Květináč, kterým zde kamera kontroluje zkrácení ramene na ~5,19 m v půdorysu (kamenný objekt u kavárny na `X=−5,39, Z=38,99`), je odlišný od tohoto stromu.

Oddělená kontrola stejné C# simulace nad `Site.bytes` (bez Unity GPU) porovnala pohyb před a po: všechny čtyři průchody hráče na obou stranách a v obou směrech mají shodnou stopu, stejně jako dva skuteční chodci na protisměrných trasách. Mříž je složena ze 74 trojúhelníků; 2 664 vzorků povrchu vychází 4–10 mm nad okolní dlažbou. Prošly také stávající kontroly `-threeQuarterCheck`, `-thirdPersonCheck`, kroku a nastupování do aut. Vzhled materiálu a stínu potvrzuje až nativní snímek.
