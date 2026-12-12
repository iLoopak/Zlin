# Pod Kaštany: výtvarné dotažení přechodu od trhu k zastávce

Lokální vizuální výměna ve stejném výřezu, nikoli nová čtvrť nebo změna dopravy. Neupravuje Barumku, průchod tiskárnou, povolené trasy ani hranice kolizí.

- **Zastávka Náměstí Míru:** stejný 26 × 2,16 m přístřešek, nyní s průřezem lemů, odvodněním, dřevěnými lamelami, zavěšenými svítidly, párem přiznaných nosných spojů a čitelnými smaltovanými tabulemi. Obě původní podpěry, jejich kolize a registrovaný střešní kryt jsou stejné. Nový shader používá stávající okolní osvětlení, stín od slunce a smáčení; přístřešek s postavou pod ním mizí jako jediný mesh. Žádné samostatné světelné zdroje, nové textury ani kopie cizích fotografií. Světelné skvrny pod střechou jsou ve sdíleném poli stávajících lamp.
- **Chodník:** žulové desky, pás podél obruby, odtokové mřížky, spojky mezi trhem a zastávkou a orientační hmatová hrana. Trojúhelníky dlažby sledují přesně výšky buněk, včetně diagonály; nejvyšší prvek je 48 mm nad základní kresbou povrchu. Kontrola ověřuje, že nepronikají do jízdního pruhu ani do fasády. Bez nových pevných překážek.
- **Sousední pavilon (OSM 1419589455):** nový plechový lem, zrnitý okraj a nízká zelená střecha uvnitř původního půdorysu a bez úprav okolních stěn. Není to kopie konkrétní skladby střechy.

[Fakta o projektu od ellement architects](https://ellement.cz/prispevek/detail/144-revitalizace-trziste-pod-kastany-) potvrzují žulovou dlažbu, retenční zelené střechy, oddělení od třídy T. Bati a otevřené pohledy na zámek; [město Zlín](https://www.zlin.eu/tiskove-zpravy/zastavka-namesti-miru-se-vrati-na-puvodni-stanoviste-6391) potvrzuje návrat na původní stanoviště s větším krytým přístřeškem. Rozměry jsou záměrně z existující hry; detaily, odlesky, nápis a rozvrh dlažby jsou původní herní modely, nikoli zaměření architektury. Polohy a nadmořské výšky jsou z existujícího `Centre.bytes`, © OpenStreetMap contributors (ODbL 1.0), DMR 5G/DMP © ČÚZK (CC BY 4.0). Nápisy používají existující přibalený Barlow Condensed.

## Reprodukce a kontrola

```sh
blender -b --factory-startup --python-exit-code 1 --python Data/MarketArt/market.py -- \
  --blend Build/MarketArt/Pod-kastany.blend --preview Build/MarketArt
python3 Data/MarketArt/check.py
./build.command
./check.command market-before 1440 900 -marketProbe -marketBaseline
./check.command market-after 1440 900 -marketProbe
```

Offline výstup v Blenderu 4.3.2 používá dvojice shodných optik a poloh odpovídajících běžné pěší kameře. Okolní domy a stromy jsou referenční hmoty z herního výřezu, materiály jsou náhledy pro Cycles; **není to snímek Unity**. Příznak `-marketBaseline` při nativní zkoušce vrací původní přístřešek, nepřidá nové desky ani střechu. Přepnout denní a deštivý večerní záběr se stejnou kamerou; nakonec projít přímo pod přístřešek a zkontrolovat zmizení celé střechy. Zdrojový `.blend` se vytváří na vyžádání, do repa patří pouze parametrické modely a validované bajty, dohromady 8 608 trojúhelníků / 899,5 kB.

Bez grafiky v .NET 8: původní i nové modely načteny stejným čtečem ZCK1. Obě varianty mají stejný otisk všech kolizních souřadnic, 2 091 překážek, 563 půdorysů. Okruh centra v obou případech prošel za přesně stejných 13 247 kroků testu a s nulou konfliktů mezi statickými překážkami a trasami 94 aktérů. Metal/URP shader a skrývání při pohybu je ještě třeba ověřit v nativním klientu.
