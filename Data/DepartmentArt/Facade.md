# Obchodní dům, náměstí Práce · sever od Tržnice

Volitelná srovnávací varianta `-departmentFacade` na `7e57ef0`. Mění pouze vnější plášť OSM 33903936. Bez přepínače nebo při změně vstupní hrany, půdorysu, výšky či prahu zůstane dosavadní dům. Odlišné od `-departmentArtBase`, který řeší jen pult Informací.

## Co bylo vidět na místě

- [F. L. Gahura, ZAM](https://zam.zlin.eu/architekt/4-frantisek-lydie-gahura), [Magazín Zlín 11/2018, s. 10](https://www.zlin.eu/file/6265ef8e0b4f0000b30035f7#page=10) a [městský průvodce, s. 14](https://visitzlin.eu/file/6888e81487dc841eee091884#page=14): dole dvě výrazně prosklené úrovně, nahoře se pásy zužují. Proti původnímu domu jde o novodobou podobu s ustoupeným skleněným patrem a vráceným názvem.
- [ŠJů, 6. 3. 2024, Wikimedia Commons](https://commons.wikimedia.org/wiki/File:Zl%C3%ADn,_obchodn%C3%AD_d%C5%AFm.jpg), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/): severní průčelí, 13 polí po čtyřech světlech, dvě krajní markýzy po čtyřech polích, volný střed, tři velmi úzké řady pásových oken nad čtyřmi širšími.
- [Palickap, 4. 1. 2020, Wikimedia Commons](https://commons.wikimedia.org/wiki/File:Zl%C3%ADn,_Prior_(2).jpg), [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/): tři pole na krátkém čele hlavní hmoty, pět polí zadního křídla, svislé plné pásy a štěrbiny na bocích, otevřený rám v koruně. Stav z této strany se od roku 2020 mohl změnit.
- [Provozovatel, znovuotevření 9. 11. 2018](https://www.obchodnidumzlin.cz/obchodni-dum-zlin-se-otevrel-verejnosti/) a [orientace vchodů](https://www.obchodnidumzlin.cz/uzavreni-vchodu/). Dvě obchodní úrovně, nad nimi kanceláře, výše hotel a wellness. Ve hře jde projít od Tržnice, ne od parkoviště na jihu ani od Velkého kina na západě. Tyto průchody nejsou ve stávající kolizní obálce: záměrně jsem je nevydával za další hratelné dveře.

### Odkud je schod střechy

Stávající herní [půdorys 33903936](https://www.openstreetmap.org/way/33903936) v `Site.bytes`, © [přispěvatelé OpenStreetMap](https://www.openstreetmap.org/copyright), ODbL 1.0, má severní stranu 80,23 m, hlavní hmotu do hloubky přibližně 18,8 m a jižní vystouplé křídlo do 33,52 m. Srovnání s [výřezem DMP, © ČÚZK](https://ags.cuzk.gov.cz/arcgis2/rest/services/dmp/ImageServer/exportImage?bbox=1966070,6312640,1966230,6312740&bboxSR=3857&imageSR=3857&size=160,100&format=tiff&pixelType=F32&interpolation=RSP_NearestNeighbor&f=image), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/), odečteno 14. 12. 2026 (nikoli datum náletu). Vzorky F32 nejbližšího pixelu v rastru 160 × 100 EPSG:3857; osy v metrech od vrcholu 0 podél hrany 0→1 a kolmo dovnitř. Od výšek je odečteno 227 m jako v podkladu hry.

| Vzorky po 1 m včetně mezí | Hloubka | Počet | Medián vzhledem k nule hry |
| --- | --- | ---: | ---: |
| x 1 až 78 | 1 až 2 | 156 | 39,68 m |
| x 10 až 69 | 6 až 13 | 480 | 44,16 m |
| x 29 až 51 | 21 až 28 | 184 | 44,23 m |

Horní hladinu **44,20 m** ponechávám, ale obvodová římsa je **o 4,50 m níž**. Nové prosklení tedy není patro navíc nad původním maximem. Odskoky, členění zasklení, tloušťky, jihozápadní část, výlohy a charakter barev jsou odhady, nikoli stavební zaměření. Předlohy sloužily pouze pro srovnání; v kódu ani v meshi nejsou jejich fotografie, textury nebo loga. Kresba písmen i neznačkové výlohy jsou vlastní. Každý průhled je výtvarná zkratka, nikoli nový přístupný interiér.

## Zapojení a rozpočet

[DepartmentFacade.cs](../../District/Assets/Scripts/DepartmentFacade.cs) generuje geometrii do původního `Forms` ještě před jeho uzavřením v [Landmark.cs](../../District/Assets/Scripts/Landmark.cs). Původní `LandmarkEntry`, kolize a odkrytí interiéru zůstávají. Se střechou se skryje i celý nápis. Mezi osou středního pole a průchodem je rozdíl 1,36 m; cedule VSTUP proto sleduje skutečný průchod, ne rastr.

| Plášť při načtení zblízka i ze střední vzdálenosti | Vrcholy | Trojúhelníky | Samostatné texty |
| --- | ---: | ---: | ---: |
| Původní | 86 802 | 43 398 | 2 navíc |
| Nový | 30 922 | 15 458 | 0 |

Jde o skutečná čísla z indexů sítě venkovního pláště, ne včetně vybavení uvnitř; žádný nový renderer, materiál ani samostatný vzdálený LOD. Rozdíl −64,4 % trojúhelníků není měřením FPS. Žádné obrácené čelo nápisu, 0 trojúhelníků pod 1e−8 m², shodných posledních 288 vrcholů 12 dílů původního vstupu. Ani jeden trojúhelník pláště svým ohraničením nezasáhl kontrolní jádro 1,47 × 2,44 m v průchodu širokém 1,51 m. Práh (279,498; 5,886; −104,823), 24 stupňů na galerii (+4,22 m). Vyšší kanceláře, hotel a wellness zůstávají nepřístupné, označené v patře.

Ve zkušebním běhu .NET 8 bez grafiky prošel scénář `-departmentCheck` s novým i starým pláštěm včetně vstupu, schodů, galerie, odchodu a návratu do kavárny. Nový plášť prošel také s původním pultem. Stejné souřadnice zastávek, kontrolní součet parcel, 405 rozhodnutí o rozsvícení a pro použitý testovací seed 8 světelných stop. Bez přepínače bitově shodný buffer pláště jako před změnou. Použity skutečné C# generátory domu, půdorys, přijímací pult, schody a logika místnosti, ale zástupné Unity API, RNG, pohybový ovladač a dvě testovací šířky aut. Není to nativní zkouška Unity.

## Nativní A/B po sestavení na Macu

```sh
./build.command
./check.command od-pred 1440 810 -departmentCheck -atmoTime 12:40 -atmoWeather dry -atmoWet 0 -batchmode
./check.command od-po 1440 810 -departmentCheck -departmentFacade -atmoTime 12:40 -atmoWeather dry -atmoWet 0 -batchmode
```

Porovnat `01-severni-vstup`, `02-obchodni-hala` a `06-navrat` v obou složkách `Checks`. Při požadavku na nový plášť test odmítne tichý návrat k původním dvěma nápisům. V běžné hře s přepínačem ještě zkontrolovat změnu kamery v prahu, čitelnost z Tržnice, odlesky a noční déšť. Srovnávací rendery z Blenderu vycházejí z obou skutečných sítí vsazených do výřezu terénu, ale bez mobiliáře, sousedních budov, interiéru a postav; náhražka světla, skla a původních textů není snímkem Unity/Metal.

Pozdější vizuální doplnění: [přístřešky, výlohy a terasy](Terraces.md).
