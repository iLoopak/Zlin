# Dopravní uzly · pořadí prací

Jeden uzel po druhém. Zvlášť změna podkladů, zvlášť modely a značení, zvlášť změny pohybu. Po každé etapě stejný pohled ze hry, fyzická zkouška trasy a ověření proti poslednímu sestavení. Řízení je herní, nikoli rekonstrukce skutečných cyklů.

## Štefánikova × Školní (15b) · kontrola tras, řízení nezapínat

Podklad: [stávající studie](SkolniSSZ15.md), `centre.json.gz`, `skolni-ssz15.json`. Stav při `c2b780b`, bez scénářových jízd. V C# byly při kroku 0,1 parametru trasy ověřeny dráhy všech 120 vygenerovaných účastníků. Test `-skolniSignalProof` nyní vypisuje **počty aktérů**, nikoli počty bodů. Výřez je podél spojnice středů přechodů od −23 do +39 m od západního středu, 18 m na každou stranu. Přímost se hodnotí přes oba přechody s přesahem 10 m.

| Větev | Co se skutečně pohybuje |
| --- | --- |
| Ze západu na východ | 5 z 22 motorových aktérů, jedna společná stopa `row=0` → `ThroughCarZ` → `CentreEast`. Dřívějších 470 vzorků bylo 5 × 94 bodů. |
| Opačný směr | Žádný. [40430015](https://www.openstreetmap.org/way/40430015) je jednosměrná. Trolejbusy jedou jinudy. |
| Ze severu, z jihu, odbočení | Žádná další jízdní stopa. [26343008](https://www.openstreetmap.org/way/26343008) od severu je v podkladu pěší, u uzlu 382799608 není druhá motorová osa. Nepřidávat protisměr či zatáčení bez podkladu. |
| Obě zebry | Žádný z 98 pěších aktérů. Průchodnost obou tras s poloměrem 42 cm dokládá geometrická zkouška, nikoli pohyb chodců. |

Další překážka: v úseku západních vodicích čar (−13,5 až −3,43 m) je střed aut od bližší čáry pouze **39,6–40,2 cm**, proti poloviční šířce kolizního obrysu 90,4–104,2 cm. Auto tedy překrývá čáru. Změnu trajektorie nelze skrýt přemalováním doložených pruhů. `SignalMove` obsluhuje jen Březnickou. Školní nemá vlastní rezervaci přechodu, čekání nebo stav pro vyklizení; sloupky za `-skolniTrafficArt` v běžném pohybu dál nesvítí. Dva rozsvícené kontrolní záběry nejsou funkční signalizace.

**Podmínka další etapy:** nejprve samostatně usadit obrysy aut do průjezdného pruhu a ověřit plynulé napojení před a za úsekem bez skoku po mapě. Doplnit skutečné pěší vazby na oba přechody a konkrétní čekací body v obou směrech. Pro 15b buď vymezit samostatně průjezdný výjezd, nebo doložit návaznost na 15a. Až pak testovat vlastní herní řízení: nájezd před/na/za změnou, uvolnění obsazeného prostoru před konfliktní zelenou, pomalého chodce, kolonu přes více cyklů, zablokování a opětovné uvolnění výjezdu, pauzu a pokračování. Nezastavovat vozidla mimo oblast ani nebrat časový limit za důkaz prázdného přechodu.

## Další dvě místa · zatím bez úprav

Názvy a čísla dle [města Zlína, projekt C2X, 15a a 17a](https://www.zlin.eu/projekt-c2x-rekonstrukce-krizovatek-uzavirky-dopravni-omezeni); dočasné značení stavby nepřebírat. Souřadnice jsou v lokálním rámci [Centre](Centre.md), nikoli zeměpisná poloha. © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL 1.0; výšky © ČÚZK, CC BY 4.0.

1. **Štefánikova × Osvoboditelů (15a)** · čeká na audit výjezdů. Vstupy: X 771,65 / Z −160,31; cesty 9627826, 984608338, 25773556, 892405762. Odpovědnost: rozlišit skutečné nájezdy, odbočení a konec hratelného území (k jižní hranici jen asi 9 m). Vyzkoušet obrysy včetně konce vozidla u hranice, návaznost silnice, zastavovací čáry a nástupy. Hotovo po prokázání výjezdu za konfliktní plochu bez viditelného zmizení / otočení a průchodnosti všech zobrazovaných přechodů; při chybějícím podkladu zůstávají nedoložené směry bez řízení.
2. **tř. T. Bati × Gahurova (17a)** · čeká na 15a. Vstupy: X 396,45 / Z 69,63; cesty 27742638, 40430014, 51732363, 172893651. Odpovědnost: přiřadit pruhům správné čáry, svislé směry a výhled na hlavy, odlišit trolejbus a odbočující osu `FactoryGahurova`. Ověřit nájezdy po pruzích, průchod protilehlými nástupy, prostor kloubového vozu, průjezd linky 9 bez neplánovaného otevření dveří a uvolnění fronty. Hotovo po shodě jízdních stop s malbou, bez střetu s ostrůvkem či chodci a po porovnání v denní i večerní hře.
