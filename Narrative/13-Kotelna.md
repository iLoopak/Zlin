# 4.1 · KOTELNA — výdejní dvůr

**Hratelný výřez.** V městském plánu (**M**) je Kotelna na Svitu západně od Myčky. K červeným sloupkům dojdi pěšky a stiskni **L**. Dokončená Noční služební mění první repliku, ale není podmínkou. Přeskočitelný živý záběr zblízka ukáže pohyb bílé přepravky. Nemění polohu hráče ani přeskočením nespustí úkol.

1. Postav se ke značce BÍLÁ. Když přepravka projede pod lampu, vezmi ji přes **E**. Další kolo vždy přijede. **F** ji přidrží v dosahu, ale zvedneš ji sám. Čekání nezhoršuje výsledek.
2. Dones ji Ivě. Převezme původní doklady a sama s nimi přejde dozadu, zatímco se zavře vlhká spodní ulička. Zbytek výdeje se neodehrává u stolu: jdeš k viditelným regálům a vybereš si, co opravdu uneseš.
3. Velká bedna se sbírkou z jednoho domu zpomalí krok a vyžaduje široký ochoz. Menší se vejde i na lávku a zachová přehledy více adres. Chceš-li změnit výběr, vrať bednu do jejího regálu. Iva u východu převezme odlišný materiál a v obou případech zůstává hlavní spis v suchu. Žanka sama nabízí prostor v Ranní, neodemyká trasu za hráče.

Jde o fiktivní, se svolením přístupný dvůr a stylizovaný pohyblivý výdej, ne o popis skutečné kotelny či obsluhy zařízení. Hratelná verze nepoužívá tunely, skutečné provozy ani ochranu areálu. Větší koncept zůstává v příběhové bibli. **Backspace** vrátí původní polohu; po dokončení pokračuješ veřejnou stranou výdeje. Počasí, hodiny, běžné kolize a soubory uložení se nemění. Zůstane jen odehraná větev po dobu stejného spuštění.

`./mission.command kotelna 1440 833 -kotelnaCheck` ověří oba náklady a průchody, špatné načasování, pomoc, samovolný konec i přeskočení úvodu, zrušení a návrat do ulic. Úspěch značí `KOTELNA PASS`. Pro dávkovou kontrolu s grafikou použij navíc `-batchmode` (bez `-nographics`). Snímky: `k00-vydej-live`, `k10-pas-0`, `k20-proluka-0`, `k30-doklady-0/1`. Dávkový režim nezachycuje textové rozhraní.
