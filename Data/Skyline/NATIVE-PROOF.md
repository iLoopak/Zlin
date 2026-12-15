# Soukromá zkouška výkonu a plynulosti

Použij **release app se zprovozněným načítáním pilotu** (loader fix z nativního checkpointu 501707a). Tento doplněk na 8664236 nepřenáší fix parseru, barvy, geometrii, produkční nastavení projektu ani výchozí zapnutí. Příkazy se spouštějí na stroji s Unity a skutečnou plochou; v cloudu testujeme jen analýzu formátu, ne hardware.

## A/B výkon v normálním okně

Nech hru v popředí, stejně velké okno, stejné napájení/displej. Ostatní běžící Unity aplikace nejprve ukonči. V každém běhu A = původní pozadí, B = scénické pozadí, **v jednom procesu, tatáž kamera Okružní (788,5 / 982,29; 202° / 16°), suchý den, pevný čas**. Startovací předehřev A a B zvlášť, potom po každé změně nejméně 120 snímků a 2 s stabilizace, teprve nato 360 snímků. UV, rozměry kamery, osvětlení, limit snímků a ostření okna se nesmí změnit. Scéna a kamera skutečně renderují, ale simulace stojí a nesbírají se screenshoty. Časy tudíž ukazují stabilní cenu grafiky této scény, **ne** FPS celé hry za pohybu.

```sh
./build.command
tag="$(date '+%Y%m%d-%H%M%S')"
./check.command "skyline-cap-$tag" 1440 810 -skylineBench -atmoWeather dry -atmoWet 0 -atmoPause
./check.command "skyline-free-$tag" 1440 810 -skylineBench -skylineUncapped -atmoWeather dry -atmoWet 0 -atmoPause
./check.command "skyline-free-reverse-$tag" 1440 810 -skylineBench -skylineUncapped -skylineOrder BAAB -atmoWeather dry -atmoWet 0 -atmoPause
python3 Data/Skyline/native-proof.py bench "Checks/skyline-cap-$tag"
python3 Data/Skyline/native-proof.py bench "Checks/skyline-free-$tag"
python3 Data/Skyline/native-proof.py bench "Checks/skyline-free-reverse-$tag"
```

Ne `-batchmode`, ne Editor, ne nahrávání. První běh respektuje původní cíl 60 FPS a VSync nastavení; `-skylineUncapped` mění pouze aktuální testovací proces (VSync 0 / target −1). [Unity: VSync a target frame rate](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Application-targetFrameRate.html). Ani to nezaručuje odstranění rytmu macOS kompozitoru. Zaznamenává se skutečný čas mezi dvěma vstupy do Update, včetně čekání na prezentaci, OS apod. Plochých ~16,7 ms neznamená nulovou cenu. Hledej opakovatelný rozdíl mediánu i p95/p99 v obou pořadích; pokud znaménko přeskakuje nebo obě strany narazí na zobrazovací strop, náklad je tímto během nerozlišitelný.

Frame Timing Stats jsou v našem release buildu vypnuté. `-skylineFrameStats` nic nezapíná v projektu: pouze v buildu, který už statistiky poskytuje, vyčte jedinečné zpožděné údaje CPU/GPU. Jinak zůstanou v CSV prázdné ([Unity FrameTimingManager](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/FrameTimingManager.html)). Na přesný rozpad při prezentaci použij samostatný Metal System Trace/Xcode, ne převod `wall_ms` na GPU čas. Tato zkouška výrobu buildů, běžné nastavení ani ukládání uživatele nemění.

## Pěší handoff a pixely

```sh
./check.command "skyline-motion-$tag" 960 540 -skylineMotion -batchmode -atmoWeather dry -atmoWet 0 -atmoPause
python3 Data/Skyline/native-proof.py motion "Checks/skyline-motion-$tag" # Pillow
```

Test potřebuje grafické zařízení, ne `-nographics`, a novou výstupní složku. Dvě jízdy po již vymodelovaných **pěších** osách: nejprve z (598,01 / 989,19) přes západní hranu X=602 při pevném pohledu, potom z (778,54 / 986,5) k (805,81 / 974,97) za plynulého otáčení 140° → 278° přes obě úhlové meze. První pozici každé trasy zvolí test; potom chodí běžnými vstupy přes `Sim`, bez posunů postavy natvrdo. Pro každou kameru zachová všech 170 m, zkontroluje shodu paprsku, projekce pevného vzdáleného bodu (včetně jeho posunu při pohybu), rezervovanou masku, stabilní kameru/texturu a plynulý faktor přesahu. Vypnutá vrstva obnovuje původní clear flags/masku.

Záznam navíc pořídí **páry off/on ve zcela stejné poloze a čase**, u vstupu, uprostřed, u výstupu a mimo zónu. Validátor testuje stejnou kontrolu mimo, malou změnu jasu při pozvolném náběhu, čitelnou změnu uprostřed a nedotčený známý pás popředí. Neumí odhalit každý výtvarný šev ani špatně nasměrované konkrétní střechy; prohlédni původní snímky v pořadí podle CSV. RTT synchronní readback dělá jen tato zkouška, nikdy výkonový běh.

Bez nativního běhu netvrdíme, že plynulá chůze a pixelové dvojice už prošly. Srovnávací náhled z offline modelu je samostatný dřívější důkaz geometrie.
