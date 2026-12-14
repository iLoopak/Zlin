# Hlasy na chodníku · pracovní verze

Chodec může reagovat, když opravdová jízda auta pokračuje po veřejném chodníku těsně kolem něj. Auto musí popojet alespoň 0,48 m s jádrem karoserie na chodníkové ploše a rychlostí nejméně 4,2 m/s. Přesah přes obrubník, stání, pomalý průjezd, vzdálený chodec nebo samotné sešlápnutí plynu nic neřeknou. Kandidáty bereme ze skutečně simulovaných chodců, na stejné výškové úrovni a bez překážky v krátkém prostoru mezi chodcem a stopou auta. Z jednoho souvislého setkání promluví nejbližší dostupný člověk. Mezi replikami jsou aspoň 4,5 s a stejný chodec má 16s odstup.

Zvuk jde z místa mluvčího a otáčí se se stejnou kamerou jako ostatní prostorový zvuk. U zobrazeného mluvčího je krátký čitelný titulek; žádný informační banner ani přepis příběhu. Titulky zůstávají i při ztlumených efektech. Pauza, plán, úvod, příběhová kapitola, interiér a řízené speciální scény reakce nepouštějí. Při vstupu do nich se probíhající replika ihned ukončí.

## Repliky a casting

[Lines.txt](../../District/Assets/Resources/CivilianVoice/Lines.txt) je současně index pro hru i nahrávací list. Šest běžných postřehů má lehce podrážděnou, ale civilní energii. Čtyři těsné situace jsou rychlejší a důraznější. „Ty seš magor?“ patří jen do druhé skupiny, ne k běžnému parkování. Texty jsou vlastní.

Pro finální záznam: aspoň dva dospělí, každý klidnou promluvu a ostřejší, kratší reakci. Místní civilní čeština, ne styl „divadelní dav“. Vyslovit tak, aby řádek šel pochopit i za šumem motoru. Neimitovat konkrétní osobu, herce ani moderátora. Nahrát suše zblízka bez dozvuku, monofonně, každou větu zvlášť. Ponechat stejné identifikátory `cv01` až `cv10`. WAV ideálně 22 050 Hz / 16 bit, bez luštění názvů nebo ticha na začátku. Prostor a hlasitost řeší hra, nepřidávat stereo ani ozvěnu do zdrojové stopy.

## Pracovní nahrávky a původ

Přiložených deset souborů jsou **syntetické pracovní repliky**, ne finální dabing. Vznikly offline s [Piper 1.4.0](https://pypi.org/project/piper-tts/1.4.0/) a veřejnou obecnou českou konfigurací [cs_CZ-jirka-medium, v1.0.0](https://huggingface.co/rhasspy/piper-voices/blob/v1.0.0/cs/cs_CZ/jirka/medium/MODEL_CARD). Distribuce modelu je označená MIT, modelová karta uvádí dataset CC0. Bez cílového hlasového vzoru, hlasového klonu na zakázku nebo odesílání replik do služby. Ve hře jsou jen výsledné krátké WAVy; váhy a Pythonová syntéza nejsou její závislost. Model i konfigurace stahované výhradně pro offline generování se ověřily proti [manifestu modelu](https://huggingface.co/rhasspy/piper-voices/blob/v1.0.0/voices.json).

```sh
# Volitelné offline přegenerování po místním zajištění Piperu, ffmpeg a modelu:
python3 Tools/CivilianVoice/bake-piper.py /path/to/cs_CZ-jirka-medium.onnx Build/guide-voices
# Bez Piperu, jen kontrola pravidel a audio souborů v repozitáři:
dotnet run -c Release --project Tools/CivilianVoice
```

Porovnej v klientu stejný průjezd jednou po vozovce a jednou podél chodníku s viditelným chodcem. Otoč kameru a poslechni jeho polohu vlevo/vpravo. Než věta dohraje, stiskni Esc: zvuk i titulek musí zhasnout. Měděný okraj mapy ani chodci v samostatných scénách nemají vyvolat varování.
