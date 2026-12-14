---
name: zlin-architecture
description: Model and review Bílý kůň's Zlín buildings, façades and architectural entrances. Use when adding or replacing landmark geometry, building kits or a surveyed building's art hook, not for routes, traffic or character assets.
---

# Architektura Bílého koně

1. **Identifikuj dům a období.** Najdi konkrétní objekt ve
   [ZAM](https://zam.zlin.eu/objekt) a příslušnou stopu v
   [References.md](../../../References.md). ZAM a původní plány vysvětlují
   hmotu, základní rytmus a historický stav. Dnešní vstup, parter a přístavby
   ověř ze současného zdroje. Půdorys kotvi ke správnému OSM objektu a
   terén k ČÚZK DMR; DMP je pomůcka k výšce střechy, ne výkres. Když se zdroje
   liší, označ interpretaci; nedoplňuj nejistý detail jako zaměřený.
2. **Použij nejmenší vhodný modul.** Nejdřív silueta, podlaží, rytmus
   a správný vstup z herní kamery. U doloženého baťovského skeletu vycházej
   z 6,15 × 6,15 m mezi sloupy; v mapě použij skutečnou délku pole. Nevnucuj
   ho vilám, obytným domkům ani současným stavbám. Pro opakované stěny použij
   existující `Forms`/`Elevation`, členění na sokl–pole–atika a paletu
   `District/Dusk`. Měň poměr materiálů, hloubku otvorů a římsy podle předlohy,
   ne jednou cihlovou texturu na celý blok. Ponech konkrétní odlišující znaky
   (třeba střešní nosníky KC a dvojici křídel U13); sdílej techniku, ne fasádu.
3. **Zasaď vzhled do stávající mapy.** Pro celé unikátní skořepiny navazuj
   na `TownBuildings` po registraci parcely a spotřebě původní náhody.
   Pro jeden vložený modul postupuj podle `SurveyBlock` / `Forms.AppendKit`
   jako u knihovny 15; chybí-li data nebo nesedí-li kotvy, zachovej původní dům
   i okno. Neměň trasu, výšku podkladu, kolizi, světelné body ani vstup do
   interiéru v PR čistě o vzhledu. Průchod a zaměření jsou jiná práce.
   Použij vlastní geometrii a schválené herní materiály. Nevkládej cizí fotky,
   jejich výřezy do textur, skutečná loga ani kopie plastik.
4. **Zapiš změnu a ukaž ji z herní výšky.** Přidej či aktualizuj případ v
   [registru](../../../Data/Architecture/README.md), uveď rozpočet blízké/vzdálené
   verze nebo důvod, proč druhá verze není přínos. Posuzuj vstup, napojení na
   chodník, siluetu a přeskok detailu ve stejném A/B záběru. Vyzkoušej běžné
   spuštění hry a suchý den i noc; Blender a výpočet sítí označ samostatně.
   Když Unity neběželo, nezaměňuj to za nativní ověření. Do stejného PR dej
   doklad, kód či mesh, metadata a výsledek kontroly registru.
