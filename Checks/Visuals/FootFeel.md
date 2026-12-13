# Vojta: došlap po zastavení

Běžná chůze se už neřídí tím, kolik simulačních kroků se zrovna vešlo
do vykresleného snímku. Chůze hráče vzorkuje skutečný posun po kolizích
při stávajícím kroku 90 Hz. Render používá poslední hotovou pózu.
Stejná torzní křivka, délka kroku, sklon podlahy a obsluha ruky se
vyhodnocují nad tímto vzorkem, nikoli novým odhadem rychlosti.

Po zastavení se podepřená bota neposouvá po povrchu při přechodu do
klidu. Pokud jsou obě nohy daleko od pohodlného postoje, Vojta je
přitáhne postupně, ne současně. Při dalším skutečném kroku se opora
ihned uvolní. Nástup do vozidla, samostatné pózy v příběhu a podlaha
uvnitř trolejbusu tento stav nepřebírají. Beze změny rychlostí,
kolizního prostoru, kamery, HUDu a dat mise. Chodci mají
původní postup. Původní ozvučení kroků dál čte fázi téže pózy.

## A/B ve stejném průchodu

```sh
./check.command footfeel 1280 720 -footFeelCheck
```

Dva průchody skutečným vchodem Ranní: chůze a přechod z chůze do sprintu.
Po uvolnění kláves Vojta doběhne přesně podle dosavadního pohybu.
Stejným vchodem se postava vrátí a zahne za roh. Kontrola projde
30/60/144 Hz i proměnlivý krok včetně 83ms snímku. Po každém 90 Hz kroku
porovná polohu a při doběhu úhrnný krok. Negativní test tlačí hráče do
zavřené části fasády vedle dveří, aby se kontrola nespoléhala jen na
volně průchozí prostor.

Log zvlášť uvádí rozsah interní rychlosti pózy a posun cílových kotníků
v kontaktu se zemí během doběhu. Neměří deformaci boty ani výkon GPU.
Páry snímků `01–02` (chůze) a `03–04` (sprint) používají stejnou
scénu, model, místo, kameru a simulační okamžik. Druhý záběr v každém
páru používá nový výpočet. Pro ruční porovnání celé hry lze samostatně
použít `-footFeelLegacy`; s automatickou kontrolou ho nekombinuj.

Cloud měření s reálným kódem kroku a procedurální pózy, bez Unity GPU:
při simulovaných 144 Hz chůze kolísala 3,070–3,620 m/s, nyní 3,350 m/s.
Při sprintu 5,864–6,916 m/s, nyní 6,397–6,400 m/s. Součet nechtěného
posunu nízkých cílových kotníků po zastavení klesl 32,44 → 0,57 cm
(chůze) a 10,33 → 0,30 cm (sprint); nejde o posun hráče ani o odhad FPS.
