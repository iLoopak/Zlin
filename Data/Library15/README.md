# Budova 15 · knihovna z platformy

Jedno uzavřené pole v jižním průčelí. Hra má v tomto místě plný kolizní
obrys a nízké okno. Zůstává stejná překážka a stejný světelný otisk.
Modul nemá interiér, akci, animaci, nápis ani vlastní kolizi.

## Doložené údaje

- [Institut](https://www.14-15.cz/24865-pro-navstevniky) uvádí knihovnu v budově 15,
  galerii a muzeum ve 14. V podkladech OSM odpovídají objektům
  [55729309](https://www.openstreetmap.org/way/55729309) a
  [55729311](https://www.openstreetmap.org/way/55729311).
- [Knihovna](https://www.kfbz.cz/sluzby-pro-zrakove-znevyhodnene) rozlišuje hlavní
  vstup z platformy do 2. podlaží a spodní přístup od nádraží.
- Z [plánu platformy](https://www.14-15.cz/wcd/motives/pronajem/plan-platforma.pdf)
  vychází osa karuselu v devátém z patnácti polí od západu, vedlejší křídla
  po obou stranách a schody na východě. Průměr odpovídá přibližně 0,39 rozteče.
  Karusel potvrzuje i [zpráva za rok 2020, s. 14](https://www.14-15.cz/wcd/docs/2020_bi_vyrocni-zprava-za-rok-2020_scan.pdf#page=14).
  [Přehled platformy](https://www.14-15.cz/wcd/docs/produktove-listy/platforma.pdf)
  sloužil ke kontrole proporcí světlého rámování a pásů zdiva.

## Převod do hry

Všechny následující rozměry jsou herní. Na hraně 0 v North.bytes se pole
počítají od východu, index 6 od nuly. Délka hrany je 92,499 m, rozteč
6,167 m, osa X/Z 159,019 / 276,307. Odbočka chodníku při X 164,347 leží
východně od vstupu. Její uzel neurčuje osu dveří.

Mezi původními sloupy je 5,827 m. Od prahu Y −4,460 po styk se zdivem
Y −1,350 má modul 3,110 m, mezi cihlovými špaletami je 5,508 m.
Sklo bočních dveří ustupuje o 184 mm, hlavní plášť karuselu má šířku
2,428 m. Výšky, členění nadsvětlíku, barvy, madla, bezpečnostní pruhy a
kamenná podnož jsou autorské. Hloubka karuselu je záměrně zkrácená.
Nejzazší bod vystupuje 178 mm, původní parapety 226 mm. Terén v ose má
Y −4,717, dlažba −4,617, pod východní stojkou zhruba −5,13.
Původní spád i trasy zůstávají. Model obsahuje pouze vlastní geometrii
a materiály hry.

## Obnova

Z kořene repozitáře s Blenderem 4.5, NumPy a Shapely 2

```sh
blender -b --factory-startup --python-exit-code 1 --python Data/Library15/bake.py -- --save
python3 Data/Library15/check.py
```

Volba skriptu `--save` uloží pracovní tři sítě do `Build/Library15/LibraryEntry.blend`.
Hra čte `District/Assets/Resources/LibraryEntry.bytes` (ZCK1, 1 512 trojúhelníků).
Při nesouladu konců hrany, výšek nebo chybějícím modulu ponechá
`SurveyBlock` celé původní pole. Vše se slučuje do stávající sítě budovy.
