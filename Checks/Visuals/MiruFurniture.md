# Náměstí Míru: výlep u zastávky

Samostatná zkouška, v základní hře je vypnutá. Přidej `-miruFurniture` pro
válec se čtyřmi různými plakáty, nízký stojánek kina, samostatný koš
s dřevěnými lamelami a jednu běžnou parkovou lampu. Plakáty jsou původní sazba
bez log. Žádné pixely z referencí nejsou součástí herních dat.

- [Soupis výlepových ploch DSZO](https://www.dszo.cz/reklama/?page=04-plakaty)
  dokládá kulatou plochu č. 11 u zastávky Náměstí Míru.
  [Mapa DSZO](https://www.dszo.cz/reklama/?page=mapa&object=plakaty) ji umisťuje
  na 49.2256603, 17.6646656. V herních souřadnicích je válec vzdálený 42 cm
  od bodu, směrem do původního trávníku. Od obruče u země k nejbližší
  dlážděné ploše zbývá 79 cm. Tvar čepice a barevnost válce jsou autorské.
- [Fotografie města z přestavby zastávky](https://www.zlin.eu/tiskove-zpravy/zastavka-namesti-miru-se-vrati-na-puvodni-stanoviste-6391)
  ukazuje typ lamp a lamelových košů. Koš, stojánek a přesný bod nové lampy jsou
  herní doplnění na stávajícím trávníku, ne další zaměřené prvky. Lampa přebírá
  model i osvětlení běžné pěší lampy. Existující lampa do 8 m má přednost;
  stávající stožáry, světla, označník, komunikace a trolejbusy se nemění.
- Pevný válec má kruhovou základnu 0,545 m. Nízký stojánek je také jen místní
  překážka, ne stěna přes průchod. Koš přebírá pohybový profil běžného koše.
  Když místo zabralo nové okolí nebo není načtený model, hra zachová původní
  stav místo přesunutí vybavení do cesty.

## Kontrola

`python3 Data/MiruNotices/check.py` prověří herní geometrii (ZCK1; přibližně
10,9 tis. trojúhelníků, 1,13 MB), rozměry kolizí a odstup všech doplňků od
ploch v aktuálním `Centre.bytes`. Modely a párový výřez vzniknou znovu pomocí:

```sh
blender -b --python-exit-code 61 --python Data/MiruNotices/build.py -- --preview /tmp/miru-preview
```

Dvojice A/B z Blenderu má stejný výřez, původní zaměřený terén a instalovanou
herní střechu s navazující dlažbou. Okolní bloky a stromy jsou zástupné, lampa
a koš používají náhled herních proporcí. Není to obraz z hráče v Unity.

Po sestavení aktuálního hráče na Macu:

```sh
./build.command
./check.command miru-a 1440 833 -miruFurnitureCheck -atmoTime 14:30 -atmoWeather dry -atmoWet 0 -atmoPause -batchmode
./check.command miru-b 1440 833 -miruFurnitureCheck -miruFurniture -atmoTime 14:30 -atmoWeather dry -atmoWet 0 -atmoPause -batchmode
./check.command miru-dest 1440 833 -miruFurnitureCheck -miruFurniture -atmoTime 19:30 -atmoWeather rain -atmoWet 1 -atmoPause -batchmode
./check.command miru-cestujici 1440 833 -passengerCheck -miruFurniture -batchmode
```

Čekej tři shodné pohledy A/B: zastávka → výlep, detail výlepu, pohled
z nástupiště na označník. `MÍRU check` musí mít platnou kruhovou základnu,
volný průchod u obou dveří, dvě trasy pěšky a 44 m volné silnice. Při poruše
test dá návratový kód 2. Běžné spuštění:
`open -n "$PWD/Build/Zlin-Rain.app" --args -miruFurniture`.

V oddělené Linuxové zkoušce C# prošel stejný kód s přepínačem i bez něj, včetně
skutečného prvního zastavení devítky: normální simulace, 7,00 s, oba přestupy
bez zásahu do dveří nebo jejich času. Osvětlení a Unity obraz tento běh
neověřuje; nativní snímky v suchu a večerním dešti mají zůstat samostatná kontrola.
