# Volný mobiliář: původ, výjimky a ověření

Model dělí scénu na **volné kusy** a **pevné vybavení**. Volný kus je jediný
zdroj viditelného modelu i kolize. Silnější kontakt může posunout a převrátit
jen trefený kus, když za ním skutečně je místo. Jemný dotek je odlišný od
silnějšího; opakovaný stisk plynu proti stejnému kontaktu nesčítá nárazy.
Nová kolize je u nového modelu a zůstává na místě až do restartu směny/retry.
Postavy, zaparkované vozy a běžné pěší trasy mají přednost před pohybem kusu.

## Inventura

Počet u herní oblasti říká, že půdorys leží v aktivních hranicích, ne že lze
autem projet každou pěší cestou. Mimo herní obrys zůstává stejný model pouze
jako součást kulisy, bez neviditelné překážky a bez výpočtu pohybu.

| Zdroj | Model | Uvnitř herní oblasti | Celkem modelů |
|---|---|---:|---:|
| Site / Svit | Dřevěná lavička | 10 | 10 |
| North / 14·15 | Dřevěná lavička | 7 | 7 |
| Centre / střed i východ, včetně Parku Komenského | Dřevěná lavička | 87 | 89 |
| Slope / Jižní svahy a výhled nad Dřevnicí | Dřevěná lavička | 12 | 21 |
| Slunecna / vzdálená kulisa | Dřevěná lavička | 0 | 7 |
| Ranní před kavárnou | Ručně umístěná dřevěná lavička | 1 | 1 |
| TransitStops / venkovní samostatné sedáky na nohách | Laťkový sedák | 10 | 11 |
| Družstevní 16/2, Ranní, Komenského, 14·15, Pod Babou | Volný koš | 5 | 5 |
| **Celkem** | | **132** | **151** |

Dřevěné modely mají souřadnice z již zpracovaných podkladů
[Data/Survey](../Survey/README.md), © OpenStreetMap contributors (ODbL).
Jeden koš přebírá místo původně pevného koše u Družstevní. Zbylé čtyři
jsou výtvarný doplněk hry na ověřených volných místech, ne tvrzení o aktuálním
skutečném rozmístění odpadkových košů. Hra se nedotýká zdrojových mapových souborů.

Pevně spojené vybavení, například vestavěná sedadla v trolejbusu a exponát
v budově 21, se nemění. Totéž platí pro nábytek uvnitř misí, konstrukce
přístřešků, jejich podpory a skla, fasády, kašnu, kamenné/ocelové zábrany,
stromy a trakční podpory. Samostatný venkovní sedák nemá vazbu na přístřešek.
Ani silný kontakt ho nepřemístí skrz pevnou stěnu nebo do pěší trasy.
Dosavadní reakce samostatných lamp zůstává oddělená a nezměněná.

## Pravidlo pro nové bloky

Otevřený, volně stojící model patří do stejného registru jako současné
lavičky a koše: zdrojový bod s označením oblasti → `RegisterLoose` /
`RegisterBench` → jeden profil v `FurnitureProfiles` nebo
`LooseFurniture`. Nevkládat další ruční `Block` ani druhý mesh nad
stejným objektem. Nový typ přidat jen když vyžaduje odlišný tvar/pohyb;
doložit původ a přidat zkoušku lehkého kontaktu, převrácení i obnovy.
Nábytek pevně spojený s konstrukcí patří k dané konstrukci. Ruční polohu
uvést v `authoredBins` či v příslušném setu s původem a živou kontrolou
volného místa; nezdvojovat ji do mapových podkladů.

Stojící i usazené modely jsou v páru prostorových meshů (objem a stín).
Vlastní dvojici rendererů má jen právě animovaný kus. Usazené kolizní
tvary se hledají v nejbližších buňkách, ne ve všech dříve trefených
objektech po celé mapě. Jde o architektonický limit, ne o naměřené FPS.

## Regrese a snímky

- `python3 Data/Furniture/audit.py`: spočítá sedací body z binárních map,
  kontroluje původ a duplicity. Při rozšíření aktualizovat inventuru.
- `./check.command furniture 1440 833 -fast -furnitureCheck -furnitureFrames -batchmode`:
  registrace, slabý/silný (i za mokra), znovuobnovení, jiný kus a pevný
  kontrast, pěší i hlídková kolize. Navíc stejně zarámované snímky koše
  u Ranní před nárazem, po nárazu a po obnově.
- `./check.command park-props 1440 833 -fast -benchCheck -benchFrames -batchmode`:
  původní přesná lavička v Parku Komenského a její sousedka.
- `./check.command park-walk 1440 833 -fast -parkProof -batchmode`:
  běžná trasa parkem; `-transitCheck` ověřuje dosavadní zastávky.
