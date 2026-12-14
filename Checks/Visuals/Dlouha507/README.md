# Bílý kůň · Dlouhá 507

Výchozí revize `b08693f16014c58b267e21616fa0c25a910af1a5`. Nová výloha je součástí běžného spuštění přes `Hrat.command`.
Původní fasádu lze zobrazit jen v kontrolním běhu přes `-dlouha507Baseline`.

## Blender 4.5.17 · porovnání geometrie

| Z chodníku, 1,65 m nad povrchem | Původní stav | S výlohou |
| --- | --- | --- |
| Čelně, svislý úhel 58° | [![Původní průčelí](front-before.jpg)](front-before.jpg) | [![Drogerie čelně](front-after.jpg)](front-after.jpg) |
| Šikmo ¾, svislý úhel 43° | [![Původní průčelí zešikma](angle-before.jpg)](angle-before.jpg) | [![Drogerie zešikma](angle-after.jpg)](angle-after.jpg) |

Obě dvojice používají stejné pozice, zamíření a světlo. Záběry vznikly
v Cycles ze sítí domu, části okolí a původních povrchů z herních dat.
Zelený pás mezi chodníkem a domem zůstává v obou stavech.
Vzdálené okolí, postavy a doprava v náhledech chybí. Materiály, osvětlení
a náhodný výběr rozsvícených oken jsou aproximace.

## Co prošlo mimo Unity

- `python3 -B Data/Shopfronts/check.py` ověřil všech šest běžných sad i novou
  geometrii ZCK1. Výloha má 6 175 vrcholů, 2 653 trojúhelníků a 229 448 bajtů.
- Místní test .NET s částí `SurveyTile`, kódem `TownParcel`, `DressTenant`
  a `AppendKit` použil skutečné balíky Centre a Slope. Načítání souborů,
  náhodná čísla a výstup sítě zastupovaly služby enginu. V původní zkoušce bez výlohy se vygenerovaná síť domu shodovala
  po bajtech s výchozí revizí. Totéž
  platilo při chybějící a poškozené sadě. Po zapnutí přibyla jediná sada,
  kontrolní součet ostatních zpracovaných sítí zůstal shodný.
- Test obrysu parcely prošel na 112 místech podél stěny včetně dveří.
  Úplnou kontrolu překážek a pohybu postavy ve hře tento test nepokrývá.

## Unity Player · připraveno k ověření

Oba pokusy přes `check.command` skončily kódem 127. V odděleném worktree
chyběl `Build/Zlin-Rain.app/Contents/MacOS/Zlin`. Kvůli probíhající nativní
kontrole kamery se další build nespouštěl. Vzhled v URP, herní kolize a
zachycení snímků v Playeru proto zůstávají neověřené.

Po sestavení této revize lze spustit z kořene projektu tyto dva běhy.

```sh
./check.command drogerie-507-a 1920 864 -shopCheck -dlouha507Frames -dlouha507Baseline -atmoTime 12:40 -atmoPause -atmoWeather dry -atmoWet 0 -batchmode
./check.command drogerie-507-b 1920 864 -shopCheck -dlouha507Frames -atmoTime 12:40 -atmoPause -atmoWeather dry -atmoWet 0 -batchmode
```

`-dlouha507Frames` vybírá pouze záběry a test přístupu. Používá pevné
pozice kamery z tabulky. Při porovnání musí zůstat ostatních šest výloh
aktivních, proto se vynechává `-shopBase`. V obou složkách pod `Checks/`
očekáváme `01-dlouha.png`, `02-dlouha-detail.png` a v logu `ROUTE PASS`.

[Zdroj modelu, podklady a licence](../../../Data/Shopfronts/README.md)
