# Hala 21 a Tržnice · návštěvy přímo z ulice

Jsou to **fiktivní herní interiéry v původních půdorysech**, nikoli dokumentace dnešní dispozice, rekonstrukce tržnice ani slib veřejného přístupu do historické kanceláře. Ranní a ostatní vstupy se nemění.

- **Hala 21.** Jižní vstup z předpolí u číslic. Malá technická výstava: otevřený model kanceláře ve výtahu, mosazné rozvody potrubní pošty, pryžová podlaha a přiznané sloupy. Vstup na jihu i techniku budovy popisuje [Zlínský architektonický manuál](https://zam.zlin.eu/en/object/43-administrative-building-no-21); historii výtahu a vybavení potvrzuje [Muzeum jihovýchodní Moravy](https://www.muzeum-zlin.cz/21-budova-stranka). Expoziční pult, jeho rozměry a poloha jsou naše vlastní.
- **Tržnice.** Západní z obou jižních bran v mapě hry. Široká průchozí ulička mezi plátěnými stánky, bedýnky zeleniny a zboží a kovová váha. Volně navazuje na modul betonového skeletu, který u tržnice z roku 1927 uvádí [město Zlín](https://www.zlin.eu/trznice-1927-0). Dnešní stánky, sortiment a interiér z těchto zdrojů neodvozujeme.

Obrys na začátku čteme ze stávajícího `Site.bytes`, viz licence a geodata v [Práce](../../Data/Survey/Prace.md). Veškerý nový inventář, barvy a textury jsou z vlastních procedurálních primitiv. Žádné cizí fotografie, asset pack ani přidaná závislost. Propojené s městským pasem (klávesa J na místě): `tower21-service` na (43.080, 46.036) a `trznice-stall` na (243.947, −47.079). Nevyžadují zahájenou misi, nepřidávají peníze ani nepoužívají E/F z příběhu.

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

Ověř vstup, práh ve výšce chodníku, exponát nebo prodejní pult, plynulé vrácení obvodových stěn venku a přijatelné čtení při otáčení kamery. `01-pruchod` ukazuje celý objekt, `02-prah` přístup od ulice, `03-u-razitka` a `04-otoceni` jsou protilehlé pohledy na stejný bod. Počáteční pozice testu je na předpolí; dále se používají pouze ovládací vstupy. Zkontroluj, že déšť padá venku i těsně za okraji šikmé markýzy, ale ne uvnitř, a že světla zůstávají čitelná i ve dne. Parametr `-batchmode` snímá jen kameru URP, nikoli HUD; pro ověření nápovědy J, popisků a hráčovy šipky poběž bez něj. Nepřidávej `-nographics`. V normální hře je možné při otevřeném řezu volně vycházet i se vracet: bez teleportu, načítání a časového omezení.

Pro regresi spusť `-walkEast`, `-castCheck`, `-storyCheck` a `-mission` podle příslušných kontrol. `-kitBench -referenceDistrict` drží původní uzavřené fasády a parcelní překážky. V normálním režimu změna obrysu v podkladech, která nechá otvor mimo ověřený jižní líc, vstup nepovolí. Ověř v denní i deštivé jízdě, že úprava není průjezdný tunel, ani ve zbytku původní budovy.

## Limity a kontrola mimo Unity

- Samostatné modely mají dohromady přibližně 9 100 trojúhelníků (hala 3 776, sklo 2, tržnice 5 304), bez textových popisků a měkkých skvrn světla. Za hranicí 35 m se nevykresluje samotné vybavení. Městská silueta se vrací okamžitě po krátkém doznění řezu, obrys překážky se v průběhu animace nemění.
- Kontrola s náhradami UnityEngine pustila obě pěší trasy v 90 Hz: největší změna výšky chodidla mezi dvěma kroky simulace byla 7,4 mm v hale a 5,5 mm v tržnici. Test obdélníkových stop všech šesti typů vozů zamítl příjezd do mezery. Po 30 testovacích paprscích ve výšce hráče prošlo skutečnými modely dveří bez zásahu; šikmé stěny po stranách zůstaly pevné. Bez simulace všech okolních chodců, Apple Metal a skutečných časů snímků.
- Zarovnaná i pootočená krytá místa sdílejí jedno pole shaderu (nejvýše 32; šikmý obrys se počítá v ose stavby). Do pole před kreslením vybíráme jen boxy zasahující do záběru; střecha zde znamená i viditelný řez, kdy ochrana před deštěm sahá nad horní hranu. Lokální překlad HLSL s náhradami URP potvrzuje obě větve, ne rychlost na cílovém GPU.
