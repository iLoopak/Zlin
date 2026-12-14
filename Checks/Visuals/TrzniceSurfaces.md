# Tržnice • práh a podélná pasáž

Dotažení existujícího interiéru v půdorysu 33903934, nikoli nová budova nebo venkovní trh Pod Kaštany. Skutečné měřítko, polohy a herní dispozice zůstávají z [původní návštěvy](Interiors.md). Materiály, díly i malé informační prvky jsou původní herní návrh, ne zaměření současného interiéru ani názvy skutečných nájemců.

- **Vstup:** spádovaná žula, mosazné dělítko a zapuštěná škrabací rohož. Od deště tmavne jen žula před rohoží. Namísto dalšího koberce nebo nalepené textury švy přímo spojují jednotlivé díly v ploše.
- **Zádveří:** dvě opravené barvy jediné směsi terrazza, měděné lišty, omyvatelné glazované spodky, servisní dvířka a rám s papíry za sklem. Původní průchozí prostor zůstává volný. Nízký informační nosník má obě šipky a vlastní spodní svítidlo.
- **Chodba:** stejný okraj zádveří vede až na T-rozcestí. Po stranách dlouhé chodby navazuje zelenošedý pás. Spáry se opakují po modulu budovy, ne jako vzor šumu. Přes běžnou kameru se přestanou kreslit jemné štěpiny než začnou blikat. Podlahy obchodů zachovávají původní barvy.

Nové podlahové části nahrazují staré. Tři oblasti mají dohromady 724,46 m²; ve vzorkování byl jejich povrch nejvýše 6,7 mm od původní herní výšky. Krok fyziky na prahu zůstal nejvýše 5,5 mm. Zůstává stejný půdorys překážek, stín deště, interiérový řez, průchod do klíčnictví i souřadnice razítka. Bez nových rendererů, textur, dynamických světel či jiných zdrojů; interiér samotný přidal čistých 1900 trojúhelníků, odlesk vkládají dvě úzce podmíněné větve původního Dusk.

## Při integraci

```sh
./build.command
./check.command trznice-pred 1440 833 -interiorCheck trznice -marketFabricBaseline -atmoTime 12 -atmoWeather dry -atmoWet 0 -batchmode
./check.command trznice-po 1440 833 -interiorCheck trznice -atmoTime 12 -atmoWeather dry -atmoWet 0 -batchmode
./check.command trznice-dest 1440 833 -interiorCheck trznice -atmoTime 20:05 -atmoWeather rain -atmoWet 1 -batchmode
```

Porovnej prahové plechy a rovinu rohože (`02-prah`), odbočení (`03-rozcesti`) a čitelnost obou stran (`04-pasaz-zapad`, `05-pasaz-vychod`, `07-otoceni`). Ze srážek nesmí nic dopadat do otevřeného řezu; zkontroluj také návrat původní fasády při `08-venku`. U každé série očekáváme `ROUTE PASS – Tržnice`. Přepínač pro staré díly je dostupný jen spolu s testovacím režimem a nemění ostatní interiéry.

Kontroly v cloudu: základní a testovací stará geometrie shodné po bajtu; staré i nové kolizní obrysy shodné po bajtu; shoda všech 29 původních podmínek průchodu v izolovaném .NET 8 testu s náhradami Unity API. Nové větve shaderu přeloženy s aktivním i neaktivním počasím pomocí shaderc a náhrad URP. Blenderový náhled z těchže souřadnic je srovnání materiálů a geometrie, ne snímek Unity. Funkčnost Metal, vizuální výsledek odlesků a dojem za přímého ovládání musí potvrdit nativní sestavení.

### Vzor pro další přístup

Začít obrysem a průchozí šířkou, pojmenovat materiál u každé hrany a nový díl připojit k původní výšce. Další přirozené kandidáty mimo stejný práh: podlaha a přiznaná elektroinstalace staršího servisního vstupu budovy 21, štěrk ubíhající do žlábku u průmyslových vrat budovy 12 a odlišné nutné opravy dlažby u jižních výloh Desáté. Každý vstup dostane vlastní materiálový důvod a jen pár čitelných detailů; neopakovat industriální špínu na všech motivech.
