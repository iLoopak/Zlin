# Příběhový průchod · první dvě směny

- **Nová hra** otevře záběr na Svit, nezaplacenou účtenku a Žanku
  (7,5 s v běžící scéně, žádný videosoubor). Mezerník nebo klik přeskočí
  pouze film. Pauza ho zastaví. První dialog a mise Ranní zůstanou.
- **Ranní** se hraje v kavárně, u skutečné linky 6 a na Dvacáté.
  Koláče je možné donést pěšky nebo dovézt. Zmeškaný trolejbus není
  prohra. Backspace vrátí do města bez zapsání nedokončené mise.
- Po uzavření směny zůstává Vojta v kavárně. **M** ukáže další stopu
  **Odvoz**, u východního vjezdu na parkoviště u Ranní. Je možné ji
  odebrat Enterem nebo vybrat jinou, aniž se něco zahájí. Na místě na
  nohou spouští **G** obvyklé tři jízdy Odvozu a svázaný dialog,
  tentokrát s Žankou na telefonu. Po uzavření Odvozu vede stopa na
  náměstí Míru ke hratelné Barumce; dál navazuje Myčka, Noční služební
  a Kotelna, podle toho, co hráč už dokončil.
- **Volná jízda** zůstává přímý vstup ven před Ranní, bez filmu a bez
  automatické značky. Tam fungují původní volitelné starty F/G u pultu.
  Dialogy, vedlejší hra i ruční průzkum mapy nevyžadují plnění po řadě.
- Ukládají se jen dokončené výsledky a poloha ve volné jízdě venku.
  Pokračovat a Načíst hru nikdy nepřehrávají úvod. Starý formát pozic
  zůstává čitelný; známý dokončený Ranní nabídne Odvoz, neznámé výsledky
  jiné mise se nevymýšlejí. Nevzniká automatické přepsání jiné pozice.

## Kontrola v sestavení

`./check.command journey 1280 720 -journeyCheck`: vstup ze skutečného
menu, přirozený konec i přeskočení filmu, normální Ranní, odchyt
další stopy na plánu, chůze bez startu, zahájení Odvozu na místě,
jeho tři jízdy, uložení a Pokračovat z nově načtené scény. Snímky
`j01` až `j09` píše kontrola do výstupní složky, skutečné hráčské pozice
ani nastavení nečte a nemění.

První kapitola stále jde ověřit samostatně přes `-storyCheck`, Odvoz
přes `-odvozCheck`, zkratky mapy `-mission -storyGuideCheck`,
menu a sloty `-shellCheck`. Binární kompatibilita pozic:
`dotnet run --project Tools/DispatchLab`.
