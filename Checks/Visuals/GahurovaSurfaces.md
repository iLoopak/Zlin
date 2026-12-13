# Z106 · podchod U Zámku k autobusovému nádraží

Výtvarné dotažení stávajícího podchodu, nikoli nová trasa, schodiště nebo úprava mostu. [Východní a západní ústí i samostatné jižní schody](../../Data/Survey/Gahurova.md) zůstávají na původních místech.

- **Od nádraží.** Široké, téměř čtvercové desky s litinovým poklopem přecházejí přes štěrbinový žlab do asfaltu. Nad ústím jsou vidět spáry betonového překladu a na horní hraně jednoduché pozinkované šprušle. Boční betonové desky sledují skutečný sklon a oba terénní trojúhelníky. Jsou to povrchy stávajícího svahu, ne nové stěny přes chodník. Uvnitř zůstala stopa po dvou provozovnách: slepé ostění s roletou a světlé ostění s úzkou tabulí za rámem, bez nových otevřených dveří.
- **Od zámku.** Nízký tmavší obdélník místo modrého portálu, jedna světlá opravná výplň, kratší lem a oddělený krok schodů. Řídké ostružinové větvičky rostou jen v několika místech na stávajícím svahu. Nepřibyla žádná travní plocha ani živý plot v cestě.
- **Uvnitř.** Čištěný asfalt uprostřed, tmavší pás jen u stěn a odtoků. Spáry jsou v konkrétních montážních polích. Světlá starší a čistší opravná místa, závěsy a přiznané vedení svítidel; žádný plošný vzor rzi nebo graffiti. Tvar výškového řezu, obě původní kolizní hrany zábradlí a světlo zůstávají stejné.

**Výtvarné podklady:** [od nádraží](https://commons.wikimedia.org/wiki/File:Zl%C3%ADn,_podchod_u_autobusov%C3%A9ho_n%C3%A1dra%C5%BE%C3%AD_(01).jpg) · [od zámku](https://commons.wikimedia.org/wiki/File:Zl%C3%ADn,_podchod_u_autobusov%C3%A9ho_n%C3%A1dra%C5%BE%C3%AD_(02).jpg), ŠJů, Wikimedia Commons, 6. 3. 2024, [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). První snímek potvrzuje strukturu předpolí a obě boční provozovny, druhý užší ústí se svahem. Cihly, výplně, papírové cedulky, rámy a ostatní tvary jsou původní herní modely. Žádné pixely, loga nebo konkrétní malby z těch snímků nepřebíráme. Není to doklad současného stavu nebo dokončené rekonstrukce. Rozměry a geometrie průchodu zůstaly z herních OSM/ČÚZK podkladů uvedených v původním popisu.

## Kontrola na nativním buildu

```sh
./build.command
./check.command z106-pred 1440 833 -gahurovaCheck -gahurovaFabricFrames -gahurovaFabricBase -atmoTime 12 -atmoWeather dry -atmoWet 0 -batchmode
./check.command z106-po 1440 833 -gahurovaCheck -gahurovaFabricFrames -atmoTime 12 -atmoWeather dry -atmoWet 0 -batchmode
./check.command z106-dest 1440 833 -gahurovaCheck -gahurovaFabricFrames -atmoTime 19:45 -atmoWeather rain -atmoWet 1 -batchmode
```

Porovnej nové pevné testovací snímky `08-z106-nadrazi`, `09-z106-vychod`, `10-z106-chodba`, schody na `03`–`04` a horní vozovku na `01-gahurova`. Po třech doplňkových záběrech proběhne celý původní pěší test včetně auta přímo nad hráčem. Očekáváme `ROUTE PASS – GAHUROVA PASS` v každé sérii. Bez testovacího režimu nelze starý vzhled omylem zapnout. Nativně ještě ověřit čitelnost vrstev, mokré venkovní desky a zda kastování stínů v řezu nenakreslí tmavý pruh přes hráče.

Dlaždice pokryly 12,36 m² stávajícího nádražního chodníku bez přesahu. Severní i jižní křídlo má dohromady 18,34 m² bez zásahu do jízdních pruhů; desky leží 11 mm nad podkladem. Světlá výška pod stávajícími světly zůstává stejná (nejnižší vzorek 1,86 m). Výsledný mesh má 12 140 trojúhelníků místo 9 140. Nepřibyl renderer, další shader, textura ani dynamické světlo.

Cloudová kontrola volila původní a nový mesh po jednom C# výstupu, s naprosto shodnými referenčními daty; stávající dva půdorysy kolizí jsou po bajtu stejné. Izolovaná simulace v .NET 8 používá skutečný kód tras a náhrady Unity API. V obou variantách prošlo všech 26 schodů oběma směry, tři ústí a auto o úroveň výš; prošly i všech šest zastávek trasy Svahy a oba směry podchodem na náměstí Práce. Srovnávací Blender používá geometrii emitovanou přímo kódem hry a stejné kontrolní kamery, ale pouze náhradní světlo a zjednodušené okolní objemy. Nejde o snímek z Unity ani test Metal.
