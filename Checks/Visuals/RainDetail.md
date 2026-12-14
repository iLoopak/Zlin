# Déšť · drobné dopady a mokrý povrch

Ustálený déšť na `aa40c05` i `3d7d0d0` dal v běžné herní kameře bílé kruhy po většině silnice a světlé pruhy u odtoků. Byla to kombinace dvou vrstev svítících kruhů plošně rozšířených na vzdálenost pixelu a ostrého odrazu oblohy od souvislé vrstvy vody. V úvodním mokrém soumraku bez padajícího deště kruhy nejsou.

- Padající déšť ztlumí odraz oblohy hlavně shora; pod nízkým úhlem zůstává čitelnější. Přímé světlo lamp a kužely světlometů zůstávají, drobné lesky lamp ve vodě se zmírní.
- Místo bílé kresby kapky krátce střídají světlou a tmavou hranu. Nejsilnější jsou ve stojící vodě, sotva patrné na dlažbě nebo na rovné vlhké vozovce. Vnější poloměr do 14 cm, jeden nepravidelně umístěný dopad na cca 0,32 m². Šířka zůstává fyzická: snímek integruje pokrytí v pixelu a efekt zmizí, když už nezobrazuje tvar.
- Přístřešky odstíní dopady. Po ustání deště zůstávají původní kaluže, mokré okraje dlažby i noční světla. Beze změny rychlosti sušení, časování, částic deště, zvuku, kamery a geometrie.

## Ověření v nativním buildu

Použij dva samostatné buildy, ze základu `3d7d0d0` a nové verze, se stejnou kamerou a AA:

```sh
./build.command
capture() {
  out="$PWD/Checks/$1"
  mkdir -p "$out"
  ./Build/Zlin-Rain.app/Contents/MacOS/Zlin -streetTest "$out" \
    -centre -joinPlay -screen-fullscreen 0 -screen-width 1440 -screen-height 833 \
    -atmoTime "$2" -atmoWeather "$3" -atmoWet 1 -logFile "$out/player.log"
}
capture detail-dest 12:40 rain
capture detail-noc 23 rain
capture detail-po-desti 20:05 dry
```

Porovnej `join-play-{1,2,3}.png`: třída Tomáše Bati u Štefánikovy, vjezdy v Centru, stání na Zarámí. `-joinPlay` je krátký režim pro snímky; končí po třetím záběru a nevypisuje `ROUTE PASS`. Spusť i normální hru (nebo živý kontrolní průjezd bez `-joinPlay`), abys viděl kapky v pohybu, odlesk u lamp a čistou hranici přístřešku. Ověř v plném rozlišení, že po dešti zůstává okraje kaluží čitelné a v dešti kapsy asfaltu nesvítí jako pěna.

Kontrola mimo Unity používá stejná data trojúhelníků a reliéfu výřezu Zarámí v obou verzích, oblačné světlo podle `AtmosphereLook`, náhradní ortografickou kameru a jednu umělou lampu pro ověření rozsahu odlesku. Nepoužívá herní zpracování obrazu, modely budov, auta ani přehrávač na Metal.

Naměřený 99. percentil lineárního jasu vozovky klesl z 0,349 na 0,086 za dne a z 0,146 na 0,104 v noci; v blízkém výřezu zůstává mezi fázemi deště měřitelný pohyb. Zcela suchý, mokrý bez deště, pod krytím a bez direktoru daly v kontrolovaných výřezech shodné výsledky. To je izolovaný test shaderu, nikoli údaj o FPS nebo závěr o kvalitě celé scény.
