# Zlín ve dne · `-vibrantCity`

Volitelná světelná varianta, ne filtr přes obraz. Světlá obloha přisvěcuje stinné
fasády, slunce zůstává teplé, shader odlišuje cihlu a zeleň. Za jasného dne
začíná vzdušný opar nejdále v 51 m místo 41 m. Konec náběhu zůstává na 104 m,
dohled kamery se nemění. Tato změna vzdálenosti neplatí při dešti, v noci
ani za svítání. Hluboká noc zachovává původní světlo a materiály.

Bez přepínače platí původní start. S přepínačem se úvodní hodiny nastaví
na 14:30, nezasahuje se do počasí ani mokra vozovky. `-atmoTime`, uložení
a hodiny mise mají přednost. `-atmoOff` vypíná i tuto variantu.

## Stejné záběry přes macOS player

Po sestavení (`./build.command`) spustit v kořeni projektu. Oba průchody musí
mít shodný čas, počasí a mokro. Vyžadují vykreslování, tedy bez `-nographics`.

```sh
pair() {
    ./check.command "$1-a" 1440 833 -cityLightCheck -atmoTime "$2" -atmoWeather "$3" -atmoWet "$4" -atmoPause -batchmode &&
    ./check.command "$1-b" 1440 833 -cityLightCheck -atmoTime "$2" -atmoWeather "$3" -atmoWet "$4" -atmoPause -batchmode -vibrantCity
}
pair svetlo-den 14:30 dry 0
pair svetlo-rano 05:46 dry 1
pair svetlo-dest 14:30 rain 1
pair svetlo-noc 01:00 rain 1
./mission.command svetlo-ranni 1440 833 -storyCheck -vibrantCity -batchmode
```

Porovnat `Checks/svetlo-*-{a,b}/01-bati.png` (obloha a střední vzdálenost),
`02-kavarna.png` (výlohy, čitelnost ve stínu) a `03-vila.png` (zeleň a fasáda).
V `player.log` hledat položky `CITY LIGHT` a `ROUTE PASS`; při jasném dni
má být ve variantě B `haze=51.00/0.264`, při dešti v obou `26.00/0.520`.
V testu mise musí zůstat `RANNI PASS`, čas svítání řídí hra. Snímky nejsou
důkaz průchodnosti mise ani automatický test výtvarné kvality.
