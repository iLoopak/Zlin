# Gahurova → Čepkov → Jižní Svahy

Třetí etapa po [Svitu](North.md) a [centru](Centre.md). Nejde o celé Jižní Svahy. Ze stávající Gahurovy se pokračuje po vyšší mostovce nad železnicí a Dřevnicí. Od Čepkova po rozdělených komunikacích K Pasekám přes Pod Babou a po Okružní do skutečné vratné zatáčky. Poté stále nahoru kolem Družstevní, I. segmentu a Slunečné. Zpět vede druhá vozovka. Kraj výřezu je za zastávkou Slunečná, nikoli u konečné Středová.

- Sousední příjezd do centra a jižní konec mostu jsou v původní projekci. Hranice severního pásma jsou X = −124…646 a Z = 552…1 388 m. Jediným otevřeným spojem přes řeku a koleje je koridor mostu (±9,87 m od osy). Okolí kolejí, zastávkové zázemí a další říční přechody jsou pouze pohledová plocha, aby se dalo na obou koncích spolehlivě rozeznat, kam jet. Lze projít po obou stranách mostu; kontrolní cesta používá východní chodník.
- Z OSM: silniční osy 26343081, 26343082, 33888257, 40496278, 40531957, 949677519, 40531956, 40494288, 38709060, 224804668, 290670365, 180091726 a 180091722. Rozdělený sjezd 27742640, 180091712, 40531958, 162876994. Pěší části mostu 1293380785 a 1293380786. Voda z obrysu 207287637, šest linií kolejí, opěrná zeď 109623631 nad Čepkovem. U samotného oblouku Okružní není potvrzená vysoká zeď, proto tam nebyla přidána.
- Měřený rozdíl stoupání po trase hraní je 57,75 m (nízký bod 213,23 m Bpv, u Slunečné přibližně 270,99 m Bpv). Jde o výpočet nad upravenou mřížkou DMR, ne geodetickou přesnost. Nejvyšší krátký vzorkovaný sklon jízdní osy 13,7 %, nikoli průměr celého stoupání. Na samotné mostovce má přednost medián DMP po 8 metrech z 21 příčných vzorků. Rozdíl od DMR nad korytem v Z=470 je přibližně 12,3 m. DMR pod mostem se nemaže. Svislá hrana s hladkým napojením má vlastní zábradlí a ohraničení. Model neumožňuje podjíždět pod mostem.
- 251 záznamů půdorysů, včetně zastávkových přístřešků. Dva na Slunečné hra nahradí otevřenými přístřešky místo pevných zdí. Počet 13 pater I. segmentu je atribut OSM; jeho ustupující lodžie jsou herní interpretace. [Dokument města](https://www.zlin.eu/file/633c191a6dc34631c732e8d3#page=10) dokládá vztah Čepkova, UTB a I. segmentu, ne aktuální stav všech chodníků. Ostatní atmosférické detaily, materiály, osazení podpěr, tvar zábradlí, vodočet a umístění světel, trolejí i parkových korun jsou autorské odhady. 661 orientačních pozic korun je vzorkováno z vyšších objektů DMP mimo domy a cesty s rozestupem nejméně 14,6 m. Dojem rozmanitosti čtvrtí nemá znamenat doslovné kopie jednotlivých soukromých domů.
- [Linka 9 DSZO](https://www.dszo.cz/jizdni-rady/?linka=9&typ=trolejbus) a její [zastávkový jízdní řád](https://www.dszo.cz/jr/workhtml.php?grafikon=eCxzLGw%3D&htmlfile=L2JhbmsxL3Ryb2xlamJ1c3kvMDlhXzAxLmh0bWw%3D) potvrzují posloupnost U Zámku – Čepkov – Pod Babou – Družstevní – Slunečná. Trolejové vedení slouží orientaci, nikoliv reprodukci grafikonu. Osm nástupišť nad mostem nyní využívá [polohy zastávek ověřené v pasportu DSZO a podle OSM](Transit.md).

## Původ dat

Staženo 12. 12. 2026; data mohou být starší. © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), [OSM API](https://api.openstreetmap.org/api/0.6/map?bbox=17.648,49.224,17.665,49.237). Odvozená databáze v `svah.json.gz`, `Slope.bytes`, `SlopeDetail.bytes` je dostupná pod [ODbL 1.0](https://opendatacommons.org/licenses/odbl/1-0/). © ČÚZK [DMR 5G](https://ags.cuzk.gov.cz/arcgis2/rest/services/dmr5g/ImageServer) a [DMP](https://ags.cuzk.gov.cz/arcgis2/rest/services/dmp/ImageServer), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). TIFF F32, EPSG:3857, bbox 1964600,6313020,1966512,6315120, 1912 × 2100. Terén po 4 m, překryvy končí na stejném řádku, původní nula 227 m Bpv. Bez převzatých rastrových podkladů v klientu.

## Ověření

Stejné pythonové závislosti jako v [centru](Centre.md). Obnova vstupů volitelně `slope.py --source DIR` se svah.osm, svah-dmr5g.tif, svah-dmp.tif. Všechny podklady pro běžný offline přepočet i spuštění zůstávají v repozitáři.

```sh
python3 Data/Survey/slope.py
python3 Data/Survey/check-slope.py
./build.command
./check.command svahy 1280 720 -svahy
```

Nezávislé čtení herního balíčku: 206 309 trojúhelníků, plocha 863 968 m² včetně pohledového okolí, přesný styk se dvěma sousedními dlaždicemi, polohy os, průjezdnost, obě strany Dřevnice a výškový profil. Zkouška bez grafiky nad reálnou simulací v .NET 8 se zástupnými Unity API: pěšky přes most 243,6 m za 72,7 s; nahoru 1 979,1 m za 217,4 s; dolů jinou vozovkou 1 999,0 m za 222,8 s; nula kontaktů. Jsou to tři samostatné starty s automatickým vstupem, ne jeden nepřerušený záznam. Nejde o měření výkonu či ověření kamery a materiálů na Macu.

## Linka 9, směr Středová

V rozšířené části jezdí jeden další dvanáctimetrový trolejbus. Sleduje úsek [OSM 3862529](https://www.openstreetmap.org/relation/3862529) od Osvoboditelů kolem náměstí Míru a U Zámku přes skutečný průběh Gahurovy a Okružní za Slunečnou. Dvě ulice před Gahurovou vycházejí z cest 9627826, 40430017, 9626295, 172893651; napojení na Gahurovu z cest 40430014, 451232359, 40430012, 666512923, 33888253. Poloha dveří se odvozuje od nejbližšího bodu jízdní osy u každého ze šesti označníků. Zastavení, zpoždění při blokaci, zvuk dveří a rozjezd mají stejná pravidla jako dřívější vozy. Na rozdíl od nich se devítka řídí uběhlou vzdáleností, aby po otočení v zatáčce neprohodila pořadí stanic.

Model, evidenční číslo, plynulé nájezdy, odsazení jízdního pruhu a doby stání jsou herní. Není to reprodukce jízdního řádu ani úplná smyčka. Po průjezdu mimo výřez se vůz vrací na začátek mimo mapu. Oba výjezdy pokračují za hranici pohybu, bez natažení sběračů při přesunu. Kontrola `-svahy` vyžaduje všech šest zastavení během průchodu, žádnou statickou překážku na trase a kontrolu výšky vozovky po 0,4 m. V testu .NET 8 bez grafiky projel 3 073,0 m včetně nehratelných výjezdů za 414,9 s. Při automatické zpáteční jízdě je čas s přidanou linkou 223,3 s; chodník i výjezd zůstaly beze změny. Vše bez kontaktů.

## Východní dohled u Slunečné

Na konci jízdy ve zkušebním sestavení zůstal napravo šedý okraj zobrazení. Přidaná dlaždice je **pouze pohledová**, bez dalšího přístupu hráče. Vyplňuje místní X = 668…808, Z = 780…1 196 m (58 240 m²); poslední hratelné X zůstává 646 m. Okružní pokračuje podle OSM 180091722 ještě 143,6 m přímo v tomto sousedním výřezu. Tudy odjíždí trolejbus na stejném povrchu jako zbytek silnice. Dál je vidět parková zeleň, 27 dalších obrysů domů, 50 odhadnutých korun a sedm laviček. Bez umělé zdi a bez přepsání minimapy.

Stejný výběr a licence dat jako výše (12. 12. 2026): © OpenStreetMap contributors, `slunecna.json.gz` a `Slunecna.bytes` jako odvozená databáze pod ODbL 1.0; terén DMR 5G a DMP © ČÚZK, CC BY 4.0. Opakování: `python3 Data/Survey/horizon.py` a `python3 Data/Survey/check-horizon.py` (volitelně předtím obnova vstupů přes `horizon.py --source DIR`, stejné vstupy jako `slope.py`). Kontrola 14 741 trojúhelníků, nulový přepis mapy, souvislá Okružní ve výšce 272,0…275,1 m Bpv a přesný styk všech 105 výškových vzorků. Ve `-svahy` porovnat nezměněný pohled `06-segment` s `06b-ke-slunecne` a `06c-segment-vychod`, pak stejné auto na konci výjezdu v `09-slunecna` a `09b-slunecna-vychod`. Je to standardní kamera hráče, ne jiné zorné pole ani zvětšený rozsah pohybu.

### Plynulé čelo východního chodníku u Čepkova

Na posledních 4 m mostovky (Z 540–544) se **jen vykreslená**
dlažba východního chodníku plynule sníží k navazující dlažbě.
Plocha je 14 m², šířka zůstává stejná. Síť se dělí na stejných
úhlopříčkách 4m buněk, jaké používají trojúhelníky podkladu.
Bez tohoto dělení sníženou dlažbou na několika místech prochází
terén. U samotného styku zůstává odstup 6 mm od nižší plochy.
Vyšší původní vrstva se tak opticky ztratí, neřeší se změnou průchodu.

Podklad, kolize, výšky pohybu, obruby, zábradlí, asfalt a ostatní
konce chodníků se nemění. Z výchozí hry přejdi přes severovýchodní
styk od X 387,25 / Z 546,3 směrem na jih a zpět přes Z 540. Porovnej
hrany těsně nad chodníkem a od silnice, ve dne i za deště.
Při pohybu kamery nesmí dlažba probleskovat nebo vypadnout do terénu.

```sh
./build.command
./check.command most-styk 1440 833 -centre -joinFrames -atmoTime 12 -atmoWeather dry -atmoWet 0 -atmoPause -batchmode
./check.command most-svahy 1440 833 -svahy -batchmode
```

Porovnej `join-08-deck-north`; `CENTRE PASS` je v logu prvního
scénáře. `check-joins.py` a `check-slope.py` mají projít beze změny.
