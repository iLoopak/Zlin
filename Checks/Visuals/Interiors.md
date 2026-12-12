# Hala 21 a Tržnice · návštěvy přímo z ulice

Jsou to **fiktivní herní interiéry v původních půdorysech**, nikoli dokumentace dnešní dispozice, rekonstrukce tržnice ani slib veřejného přístupu do historické kanceláře. Ranní a ostatní vstupy se nemění.

- **Hala 21.** Jižní vstup z předpolí u číslic. Malá technická výstava: otevřený model kanceláře ve výtahu, mosazné rozvody potrubní pošty, pryžová podlaha a přiznané sloupy. Vstup na jihu i techniku budovy popisuje [Zlínský architektonický manuál](https://zam.zlin.eu/en/object/43-administrative-building-no-21); historii výtahu a vybavení potvrzuje [Muzeum jihovýchodní Moravy](https://www.muzeum-zlin.cz/21-budova-stranka). Expoziční pult, jeho rozměry a poloha jsou naše vlastní.
- **Tržnice.** Dnešní obchodní pasáž: z původního herního vstupu z náměstí se jde přes krátké zádveří do **55,35 m dlouhé podélné haly** s výlohami po obou stranách. Úpravy oděvů, zdravá výživa a klíče mají odlišné vybavení. V provozovně klíčů je přístupný malý pult s razítkem. Popis sítě prodejen, jižního přístavku a rastru 6,15 m má [Zlínský architektonický manuál](https://zam.zlin.eu/objekt/12-trznice), obchody se zdravou výživou potvrzuje [Turistické informační centrum](https://visitzlin.eu/trziste). [Baťův region](https://batuvregion.cz/mista/namesti-prace) popisuje přístup od náměstí a podchodu. Názvy jsou typy fiktivních provozoven, nikoli seznam nájemců nebo přesné rozložení. Druhý veřejný vchod do stejné pasáže není doložený, proto je stejný volný vstup i výstup.

Obrys na začátku čteme ze stávajícího `Site.bytes`, viz licence a geodata v [Práce](../../Data/Survey/Prace.md). Veškerý nový inventář, barvy a textury jsou z vlastních procedurálních primitiv. Žádné cizí fotografie, asset pack ani přidaná závislost. Propojené s městským pasem (klávesa J na místě): `tower21-service` na (43.080, 46.036) a `trznice-stall` na (243.797, −37.550) s popiskem **Tržnice · klíče**. Identifikátor zůstává stejný, aby se dřívější otisk neztratil. Nevyžadují zahájenou misi, nepřidávají peníze ani nepoužívají E/F z příběhu.

## Reprodukce na Macu

Ze stejného buildu (Unity 6000.3) použij nové výstupní složky:

```sh
./build.command
for venue in 21 trznice; do
  ./check.command "navsteva-$venue-den" 1280 720 -interiorCheck "$venue" -atmoTime 12 -atmoWeather dry -atmoWet 0 -batchmode
  ./check.command "navsteva-$venue-dest" 1280 720 -interiorCheck "$venue" -atmoTime 20:05 -atmoWeather rain -atmoWet 1 -batchmode
done
grep -E 'INTERIOR|CHECK FAIL|ROUTE PASS' Checks/navsteva-*/player.log
```

Ověř vstup, práh ve výšce chodníku, propojení obou stran haly a čitelný obraz při otáčení kamery. `01-pruchod` ukazuje celý objekt, `02-prah` přístup od ulice. V hale 21 následují `03-u-razitka` a `04-otoceni`. V tržnici zkontroluj `03-rozcesti`, opačné pohledy `04-pasaz-zapad` a `05-pasaz-vychod`, `06-u-klicu`, `07-otoceni` a návrat ven `08-venku`. Počáteční pozice testu je na předpolí; dále se používají pouze ovládací vstupy. Zkontroluj, že déšť padá venku, ale ne v zádveří, na vzdáleném konci pasáže nebo u pultu, a že světla i štítky provozoven jsou čitelné. Parametr `-batchmode` snímá jen kameru URP, nikoli HUD; pro ověření nápovědy J, popisků a hráčovy šipky poběž bez něj. Nepřidávej `-nographics`. V normální hře je možné při otevřeném řezu volně vycházet i se vracet: bez teleportu, načítání a časového omezení.

Pro regresi spusť `-walkEast`, `-castCheck`, `-storyCheck` a `-mission` podle příslušných kontrol. `-kitBench -referenceDistrict` drží původní uzavřené fasády a parcelní překážky. V normálním režimu změna obrysu v podkladech, která nechá otvor mimo ověřený jižní líc, vstup nepovolí. Ověř v denní i deštivé jízdě, že úprava není průjezdný tunel, ani ve zbytku původní budovy.

## Limity a kontrola mimo Unity

- Modely jsou dávkované podle interiéru a zvlášť podle průhledných výloh. Dál než 35 m od vnitřku se vybavení nevykresluje. Městská silueta se vrací po krátkém doznění řezu, obrys překážky se v průběhu animace nemění.
- Kontrola s náhradami UnityEngine pustila obě pěší trasy v 90 Hz: největší změna výšky chodidla mezi dvěma kroky simulace byla 7,4 mm v hale a 5,5 mm v tržnici. Test obdélníkových stop všech šesti typů vozů zamítl příjezd do mezery. Po 30 testovacích paprscích ve výšce hráče prošlo skutečnými modely dveří bez zásahu; šikmé stěny po stranách zůstaly pevné. Bez simulace všech okolních chodců, Apple Metal a skutečných časů snímků.
- Zarovnaná i pootočená krytá místa sdílejí jedno pole shaderu (nejvýše 32; šikmý obrys se počítá v ose stavby). Do pole před kreslením vybíráme jen boxy zasahující do záběru; střecha zde znamená i viditelný řez, kdy ochrana před deštěm sahá nad horní hranu. Lokální překlad HLSL s náhradami URP potvrzuje obě větve, ne rychlost na cílovém GPU.
