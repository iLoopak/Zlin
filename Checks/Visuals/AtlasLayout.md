# Uložení celého plánu města do okna

Karta příběhu dříve přepočítala výšku plánu podle prvního obdélníku
2 104 × 3 160, i když mapa už připojila širší Vršavu. Okno 1 902 × 1 077 px:
v logických souřadnicích měl běžný rozšířený plán výšku 1 413 a začínal
na Y −321; po opravě má výšku 612 a začíná na Y 80. Šířka i měřítko jsou
stejné. Korekce nemění obsah mapy ani orientaci či poměr stran mapových dat.

Běžný plán se vejde pod nadpis i nad popisek zdrojů. Karta příběhu
má místo na text a ovládání také při širokém, nízkém plánu. Logika minimapy,
měřítko chůze/jízdy, `M` / `Esc`, `Tab` a souřadnice testovacích cílů zůstaly.

## Ověření v okně

```sh
./build.command
./mission.command mapa-rozlozeni 1440 833 -storyGuideCheck
./check.command mapa-presun 1440 833 -realtime -devMapWarpCheck -devMapWarp
```

První test kontroluje celý rozsah a místo pro kartu/okraje v šesti
logických rozměrech. Otevři `g00-stopy-v-planu` a zkontroluj, zda je vidět
centrum i Vršava současně, bez překryvu se záhlavím. Druhý používá stejnou obsluhu
výběru jako při kliknutí, s čísly a řádky v atlasu. Používá-li vývojová větev vrstvy
F3/F4, zopakuj vizuální kontrolu s `-vrsavaNeighborhood -vrsavaQuarter`.
Při `-batchmode` se UI do obrázku nezachytí.

Offline test počítal přímo C# rozložení, projekci a bodové výběry s náhradou
`Rect`/`Vector2`, nikoli výsledek grafického vykreslování Unity.
