# Vozový park Zlína

Výchozím zdrojem byl [web Dopravní společnosti Zlín–Otrokovice](https://www.dszo.cz/) a [fotogalerie dopravce](https://www.dszo.cz/zabava/fotogalerie/). Následující denní snímky pravidelného provedení posloužily k vizuálnímu porovnání. V projektu nejsou jejich kopie ani textury z fotografií.

## Škoda 26Tr Solaris

- [Čelo a boční pohledy na vozy při uvedení do provozu](https://www.busportal.cz/images/stories/2013/10838_z0.jpg) v [článku Busportalu o premiéře typu ve Zlíně](https://www.busportal.cz/clanek/na-linkach-dszo-ve-zline-premiera-noveho-typu-trolejbusu-skoda-26-tr-solaris-10838).
- [Vůz 272, foto DSZO](https://www.busportal.cz/images/stories/2023/19466_trolejbus-skoda-26tr-foto-dszo.JPG) u [článku o zlínské trakci](https://www.busportal.cz/clanek/odbornici-na-menirny-a-trakcni-vedeni-z-dopravnich-podniku-jednaji-ve-zline-19466). Na herním voze je zkrácené označení 55 Otrokovice.

## Škoda 27Tr Solaris

- [Čelo, pravý bok a dveře vozu 451 na lince 6](https://www.bus-bild.de/1200/dszo-27tr-451-am-06juli-173831.jpg).
- [Levý bok vozu 457 na lince 2](https://www.bus-bild.de/1200/dszo-27tr-457-am-06juli-173832.jpg) ze [série snímků DSZO](https://www.bus-bild.de/name/galerie/kategorie/europa~tschechien-betriebe~dszo-dopravn-spole-nost-zln-otrokovice-sro.html). Herní varianta má čtyři dvojité dveře, tři nápravy a čelní panel 6 Kocanda.

U obou vychází z fotek výška modrého spodního pásu, navazující žlutá plocha, tmavá souvislá okna, žlutý horní lem i kryty střešních zařízení. Na přídi je mezi modrým nárazníkem a žlutou maskou světlý pás světel. Barevné hodnoty i tvary jsou vizuální aproximace. Zadní partie a horní plochy střech, včetně chlazení, jsou stylizované, bez přesného výkresu. Logo DSZO je vynechané. Čísla a cíle označují modely, ve hře oba jezdí po stejné existující ulici bez jízdního řádu.

## Soubory a licence

- [Solaris.cs](District/Assets/Scripts/Solaris.cs) generuje karoserie, měch, kloub a dvojici sběračů. Sběrače míří přímo na dvojici vodičů na lomené ose ulice.
- [Fleet.cs](District/Assets/Scripts/Fleet.cs) obsahuje šest profilů, obě palety a sdílené modelování náprav. [World.cs](District/Assets/Scripts/World.cs) sestavuje provoz a [Lots.cs](District/Assets/Scripts/Lots.cs) osazuje parkoviště. Jednotkou je metr, těžiště půdorysu je v počátku u vozovky, předek míří podél lokální +Z.
- [Geometry.cs](District/Assets/Scripts/Geometry.cs) vytváří společné sítě ze sekcí, [Dusk.shader](District/Assets/Resources/Dusk.shader) řeší povrchy. [Catalogue.cs](District/Assets/Scripts/Catalogue.cs) používá stejné generátory v samostatném testovacím osvětlení.
- Trolejbusy nepřebírají cizí modely, fonty ani textury. Mapy asfaltu a cihel pro město jsou [z Poly Haven pod CC0](Checks/Visuals/SurfaceMaterials.md). Vestavěné součásti Unity a URP zůstávají pod příslušnými licencemi Unity. Mapová data © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL 1.0, s [podrobnostmi k výřezu](Data/README.md).


# Předlohy zlínské architektury

Pro rešerši budov a veřejného prostoru začínej u [Zlínského architektonického manuálu](https://zam.zlin.eu/objekt). U modelu uváděj konkrétní záznam, období předlohy a zřetelné odchylky od reality. Historické fotografie pomáhají s původním členěním; aktuální stav ověř ze současného zdroje a polohu samostatně proti otevřeným zeměměřickým datům. Nevkládej referenční fotografie, textury z nich, přesné kopie chráněných plastik ani skutečná loga bez potřebných práv.

- [Velké kino](https://zam.zlin.eu/objekt/11-velke-kino): návaznost na náměstí Práce a proporce původní haly. Nejdřív návaznost vstupu na dnešní pěší přístup, pak umístění modulu.
- [Radnice](https://zam.zlin.eu/objekt/5-radnice): arkády a členění radnice a okolí náměstí Míru.
- [Novosadův dům](https://zam.zlin.eu/objekt/176-obchodni-a-obytny-dum-frantiska-novosada): konkrétní parter a horní okna pro Bartošovu; ověř správnou parcelu v řadě domů.
- [Tovární areál](https://zam.zlin.eu/stezka/3-tovarni-areal) a [modul 6,15 × 6,15 m](https://zam.zlin.eu/file/3739-modul-6-15#page=1): výrobní haly a rytmus výplní podle konkrétní stavby, ne jeden vzor na všechny objekty.
