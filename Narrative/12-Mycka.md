# 3.3 · MYČKA — příloha, která v knize nebyla

**Hratelný kompaktní výřez.** Přístup máš **Y** u servisního boxu v prostoru mezi budovami 14 a 15 ve Svitu. **Z** funguje jako náhradní fyzická klávesa pro prohozené rozložení. Bod je na mapě (**M**). Myčka na Barumku tematicky navazuje. Barumka ale není podmínkou. Tohle je fiktivní, se svolením přístupné předávací místo se složkami ze zavřené myčky, ne označení skutečného podniku nebo události na Svitu. Původní záměr rozlehlejšího Malenovického areálu zůstává mimo tento výřez.

## Tři různé činnosti

1. **Vynést čistopis na světlo.** Od vjezdu dovnitř a doleva k regálu. Vojta nese desky podél uzavřené dráhy, k viditelné zelené lampě. Na stole zbyl otlak ze svázaných listů. Nepopisujeme otevírání cizích prostor ani obsluhu mycího stroje.
2. **Přiřadit přílohu.** Vyber jeden ze tří listů (**1–3**) a posuň jej v pracovní desce (**A/D** nebo šipky). Horní otlak zůstává na místě; dolní dvojice rysek se pohybuje s listem. Řešení poznáš i bez zvuku nebo barvy. **E** ověří oba body, chybná volba nic nemaže. **F** pomůže, **Backspace** od stolu ustoupí. Při správném přiložení se stůl okamžitě zavře. Současně se zastaví válce, sjede tmavá clona nad vyhrazenou dráhou a na druhé straně se rozsvítí jantar. Jdeš pro kopii kolem strojů, ne přes ně.
3. **Ukázat kopii, ne ji zničit.** Potvrzený řádek DÁRKY uvádí 29. říjen u stejného jména po osm let. Patrik čeká u vjezdu. Pokud mu list ukážeš jako prvnímu, zjistí, že čistopis mířil přímo na něj, a chce mluvit s matkou. Druhá cesta vede k telefonu, kde Jindra přizná částku a trvá na osobním setkání u Jednadvacítky. Proto musíš po volbě opravdu dojít k odlišnému místu a projít odpovídajícím výstupem. V obou případech zůstává originál v evidenci a Vojta má potvrzenou kopii.

V každé větvi se Noční služební otevře jinou vzpomínkou na předání. Dá se začít i samostatně: bez Myčky se situace v prvních větách vysvětlí. Nenutíme správnou volbu, není časový limit ani boj. **Backspace** mimo srovnávací stůl zruší vzpomínku; dokončení i zrušení vrací stejnou polohu a hodinu. Pouze dokončená volba přežije do další epizody v téže relaci. Souborové uložení i volný provoz se nemění.

## Ověření

Po sestavení spusť `open -n Build/Zlin-Rain.app --args -mycka` a u boxu **Y**. Kamera je hned nad průchodem, i když ještě nestihla vyhnout okolním budovám. Zachová směr ovládání a po vstupu nebo ukončení během půl sekundy naváže na běžný pohled.

Kontrola `./mission.command mycka 1440 833 -myckaCheck` ověří první snímek po spuštění a stisku **Y**, přístup pěšky, otočení kamery a návrat do běžného pohledu. Vojta i dveře musejí být v záběru a pohled na ně nesmí protínat zaměřené budovy 14 a 15. Test rozehraje také obě větve, omyl i pomoc při srovnání, přerušení a návrat, zkontroluje rozdílnou repliku v Noční a zapíše `MYCKA PASS`. Snímky `w00-entry`, `w01-walk-in`, `w10-rubbing`, `w20-wash`, `w40-curtain` a `w30-first-reader` kontrolují čitelnost, nikoli délku ručního průchodu. `Tools/StoryLab` ověřuje celý model voleb i všech devět kombinací listu a posunu.
