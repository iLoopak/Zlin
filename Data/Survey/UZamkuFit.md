# U Zámku 112/2 – srovnání trolejbusu, bez stavby

## Co je doložené

- [Magazín Zlín, říjen 2008, str. 3](https://www.zlin.eu/file/6265f08c0b4f0000b30040b9#page=3) uvádí obnovu zastávkových zálivů a bezbariérových nástupišť v obou směrech U Zámku. [Pasport DSZO 112](https://www.dszo.cz/komunikace/?page=zastavky&pasport=112) je nadále uvádí jako bezbariérové. Jeho fotografie jsou z let 2010–2011: doloží typ nástupu a obrubu, nikoli odstín povrchu v roce 2026.
- [ŠJů, 6. 3. 2024, Wikimedia Commons, CC BY 4.0](https://commons.wikimedia.org/wiki/File:Zl%C3%ADn,_Gahurova,_zast%C3%A1vka_U_Z%C3%A1mku.jpg) ukazuje západní stranu **112/1**. Je to novější opora pro umístění a návaznost na chodník, ne pro současnou přesnou podobu protější plošiny **112/2**. Žádné fotografie ani jejich pixely nejsou použity ve hře.
- **112/1 zůstává:** model má dvě samostatná krytí a souvislý nástup k obrubě, napojený na [65655727](https://www.openstreetmap.org/way/65655727) a [67026069](https://www.openstreetmap.org/way/67026069). Hra na této straně nyní nemá zastavující protisměr linky 9. To není tvrzení o skutečném jízdním řádu.
- **Čepkov 24/1 zůstává:** [pasport 24/1](https://www.dszo.cz/komunikace/?page=zastavky&pasport=24) má snímky z 31. 7. 2008. Je na nich pěší cesta do zeleně za označníkem a obruba, ne podklad pro nové zrcadlení protějšího zálivu. [55971400](https://www.openstreetmap.org/way/55971400) potvrzuje vedení pěší cesty v uloženém průzkumu; v modelu je připojená k označníku i obrubě. [Zpráva z roku 2017](https://www.zlin.eu/tiskove-zpravy/docasny-posun-zastavky-cepkov-a-prace-silnicaru-v-gahurove-ulici-6238) se výslovně týká **opačného směru 24/2**. Nezakládáme podle ní 24/1 nový záliv ani novou linku.

U obou ponechaných stanovišť se v přehrávce nejbližší podélně srovnaná trasa stávajících osobních aut držela vozovky (u každého 1 032 kontrol obálky, žádný vzorek mimo asfalt). Střed jízdní stopy míjel označník přibližně o 8,1 m. To ověřuje průjezd existující hry, ne zastavení trolejbusu na této straně.

## Jediná změna

V **112/2** je už v mapě souvislý chodník a obruba [u vozovky 40430012](https://www.openstreetmap.org/way/40430012). Aktivní hra však zastavovala o 2,61 m od obruby, měřeno od prahu středních dveří. Trolejbus neměl dvojici pro nástup a výstup. Místní odklon těla o 2,20 m dává odstup 0,41 m, bez rozšíření vozovky, přesunu označníku či úpravy chodníku.

Herní čas i vzdálenost zastavení zůstávají stejné. Mění se pouze příčná poloha stávajícího vozu se sedmisekundovým stáním. Oba konce odklonu jsou hladké, místa −31 až +30 m jsou měřena od jeho původního staničení. Ve zbytku hry jsou původní trasa, linky, běžné pruhy a trolej beze změny. I předtím řidiči na společném pruhu případně čekali za stojícím vozem; žádný nový objízdný pruh nevzniká. Původní tři pěší přístupy do Z106 a jejich výšky se nemění. Cesta pod vozovkou je dál oddělená od jízdy nahoře.

## Ověření

Nezávislý test měří celý mírně přebývající hranatý obal vozu, ne jen osu. Minimální odstup 13 cm od hranice hratelného asfaltu, 78 cm od osy do protisměru a 1,97 m od obalů vstupů. Všechny tři původní pěší prahy Z106 souběžně ověřuje původní test. Modelové metry a odstupy jsou parametry hry, ne stavební zaměření Zlína.

```sh
python3 Data/Survey/check-uzamku-fit.py
./build.command
./check.command uzamku-fit 1440 833 -passengerCheck -passengerAprons -uZamkuFitCheck -cepkovBayCheck -atmoTime 12:40 -atmoPause -atmoWeather dry -atmoWet 0 -batchmode
./check.command gahurova 1440 833 -gahurovaCheck -batchmode
./check.command pod-babou 1440 833 -podBabouCheck -batchmode
./check.command svahy 1280 720 -svahy -batchmode
```

První nativní průjezd ověřuje nástup a výstup u 112/2, stejných 7 sekund, úplný návrat do původního pruhu a zbývajících pět zastávek. Záběry mají předponu `uzamku-`; poslední je po návratu do původní stopy. Pro Z106 je autoritativní stejný [samostatný test podchodu](Gahurova.md), žádná kamera ani asset se touto změnou neupravují.
