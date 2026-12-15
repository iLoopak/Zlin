# Kongresové centrum · 40671845

Západní pohled od Gahurovy: vlevo lomená stěna, k náměstí se otevírá tmavý oblouk foyer a za ním nízká restaurace se skleněnou kopulí. Restaurace je součástí tohoto domu, ne rektorátu (40671400).

## Model

- Vlastní geometrie v `CongressCentre.cs`, bez log, cizích textur či výřezů fotografií. Půdorys a výšky terénu z existujícího [Centre.bytes](Centre.md#data) (© přispěvatelé OpenStreetMap, ODbL 1.0; © ČÚZK, CC BY 4.0).
- [KC Zlín](https://kc-zlin.cz/24857-o-budove): podélná dvojice nosníků a příčná žebra podle rozsivky. [Statický návrh](https://events.scia.net/UC-pdf/Skala%26Vit-CongressCentre.pdf): střecha 70,5 × 42,3 m, vzepětí 7,5 m, hlavní oblouky Ø 610 mm. [Město](https://www.zlin.eu/kongresove-centrum-zlin-2010-0): panely z luxfer v ocelových rámech 2,7 × 2,7 m. [Popis stavebních částí](https://www.aedproject.cz/data/files/clanek__o_KUC_Zlin_Stavebnictvi_c0811.pdf).
- Střed střechy v herních souřadnicích X/Z (448,12; −98,62), dlouhá osa přibližně −43° od +X. Ohyby na hranu parcely, členění výplní a dveří, barvy a přesahy příhradoviny jsou herní interpretace. Nejde o stavební zaměření.
- Společný materiál `Forms.solid` / `District/Dusk`: světlá ocel #bdc8cf, hrany #e6e5df, sloupky #374853, tmavé sklo #233440, přízemí #475f69. Blízká varianta má spáry, madla a sekundární výztuhy, vzdálená zachovává vnější obrys. Vždy jeden renderer, bez prolínání a bez zániku v dálce uvnitř dosahu kamery.
- Přepnutí probíhá až po původní registraci parcely, překážky a pouličního osvětlení, takže nemění náhodný výběr na dalších domech. Změna kotev v novém průzkumu vrátí původní fasádu. Vchod není hratelný; dlažba před domem, pěší trasy, průchod k U13 i stojan kol zůstávají beze změny.

## Ověření

```sh
python3 Data/Survey/check-centre.py
./build.command
./check.command centrum 1440 833 -centre -atmoTime 12:40 -atmoPause -atmoWeather dry -atmoWet 0 -batchmode || grep 'CENTRE PASS' Checks/centrum/player.log
```

Porovnat `04-kongres` ze severu (436; −48) a ve volné chůzi od Gahurovy směrem k foyer (429; −119, azimut 35°) a přede dveřmi (451; −136, azimut 6°). Výchozí kamera 57° míří dolů, proto střechu ověřit i s kamerou zdviženou. Hlídat neporušenou cestu na jižní straně, přechod detailu a při jízdě proti slunci případné poblikávání drobných spár.
