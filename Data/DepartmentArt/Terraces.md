# Obchodní dům · terasy

Navazuje na [úpravu pláště](Facade.md) v `c341f6c`. Prosklené terasy se zatím přidají jen s `-departmentFacade`; přepínač `-departmentTerraceBase` vrátí předchozí fasádu se dvěma krátkými stříškami, ne původní dům. Bez `-departmentFacade` se nezmění nic.

## Co jsme převzali z předloh

Čtyři uživatelské reference dodané 14. 12. 2026: snímek podélné terasy dává štíhlé tmavé sloupky, dřevěné stolky a květináče při okraji; druhý pohled ukazuje rohové prosklení proti větru; široký přízemní záběr a letecký pohled ukazují volný střed a střešní nápis na samostatném roštu nad ustoupeným sklem. Původ ani datum pořízení těchto čtyř obrázků zde nejsou doložené, druhý může zobrazovat návrh. V projektu nejsou jejich snímky, textury, loga, názvy podniků ani opsaná menu. Členění domu dále podpírají [datované veřejné předlohy](Facade.md).

- Od Tržnice jsou podél stěny dva prosklené pásy dlouhé 27,46 m a 26,45 m. Mezi nimi je volný předprostor vstupu a dvě malé skupiny venkovních stolů bez střechy. Hloubka 3,84 m je výtvarný odhad, ne stavební zaměření.
- Přístřešek se natáčí jen na vydlážděném západním rohu. Tam jsou nízké průhledné větrolamy, jinde přerušovaná řada tmavých kovových nádob. Žádné nové dveře ze strany, žádné sezení na stávajícím východním trávníku.
- Kavárnu, bistro a restauraci lze zblízka odlišit podle výloh a stolů, ne podle skutečných značek. Tři režimy výloh, 19 stolů, 50 židlí, 19 květináčů se stříhanou zelení a 24 štíhlých sloupků. Střechu tvoří 132 tabulí a tři skla větrolamu. Štíhlejší lem střešního patra a oddělený tmavý nápis reagují na celkový záběr; nemění hlavní výšku domu ani interiér.
- Nástupní pruh, parkování, ulice a zahloubená pěší trasa jsou beze změny. Vyšší kanceláře, hotel a wellness jsou stále pouze výtvarně naznačené.

## Kolize a rozpočet

Dva přidané rendery: jeden neprůhledný komplet a jedna várka tabulí se stávajícím materiálem `Glazing`. Při řezu domu zůstává venkovní vybavení viditelné (bez neviditelných kolizí). Bez nových fototextur, světel, shaderů, animačních aktualizací či závislostí; konstrukce je editovatelná v [DepartmentTerrace.cs](../../District/Assets/Scripts/DepartmentTerrace.cs). Dvojité stěny skla kvůli orientaci normál; v souboru `.blend` stačí jedna strana. Ochrana teras před deštěm se v této změně neimplementuje.

| Venkovní geometrie, zblízka i ze střední vzdálenosti | Vrcholy | Trojúhelníky |
| --- | ---: | ---: |
| Plášť s opravenými výlohami a střešním nápisem | 29 666 | 14 830 |
| Prostor teras, vybavení a modelované listy | 49 560 | 20 584 |
| Sklo | 1 080 | 540 |
| **Součet** | **80 306** | **35 954** |
| Původní plášť před oběma úpravami | 86 802 | 43 398 |

Zaznamenaných 41 původních polygonů kolizí bitově shodných, přidaných pouze 118 polygonů obrysů viditelného mobiliáře. Pruh na vnější straně markýzy zůstává průchozí i kolem již existující lampy. Ověřený příčný přístup šířky 6,72 m před vstupem, ne rozšíření původních 1,51 m ve dveřích; 288 vrcholů původního rámu je shodných. Bez degenerovaných trojúhelníků. Čísla sítí nejsou měřením snímkové frekvence.

## Srovnání

```sh
./build.command
./check.command od-pred-terasami 1440 810 -departmentCheck -departmentFacade -departmentTerraceBase -atmoTime 12:40 -atmoWeather dry -atmoWet 0 -batchmode
./check.command od-s-terasami 1440 810 -departmentCheck -departmentFacade -atmoTime 12:40 -atmoWeather dry -atmoWet 0 -batchmode
```

Druhý běh požaduje průchozí celý obrubníkový chodník, volnou zatáčku za skly a hlavní dveře; kontrola musí také narazit na viditelný květináč, sloupek a větrolam. Běžný test pokračuje vnitřkem, na ochoz a pak zpět do kavárny. V izolovaném běhu .NET 8 se skutečnými C# generátory, polygonovými kolizemi, geometrií stupňů a zástupným Unity/pohybem prošly varianty s terasou, bez ní, s původním pultem a úplně bez přepínače. Polohy míst na trase, náhodný seed (405 čtení) a 8 původních světelných stop v testu zůstaly shodné. Připočítaný průchod kolem původních lamp v headless kontrolovaně modeluje jejich stojící patky; neposuzuje pohybující se auta/chodce nebo novou pěší trasu jiné větve.

Srovnávací rendery jsou z Blenderu z výsledných herních sítí. Okolní stavby, postavy, auta a interiér nejsou v izolovaném výřezu. Chybí ještě kontrola průhlednosti skla, kamerového řezu, mokrých materiálů a výkonu v reálném sestavení Unity/Metal.
