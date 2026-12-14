# Zelený klín mezi Svitem a náměstím Práce

Soukromá zkouška `-svitVerge` pro už rozehraný výřez. Nejde o nové zelené
ostrůvky. V existujícím trávníku mezi oběma rameny u náměstí Práce navazuje
12 přerušovaných trsových úseků, 12 nízkých nepravidelně sesazených keřů
a šest srpků suchého listí pod stávajícími stromy. Průhledy pro řidiče,
přechody, vstupy, Ranní a okolí 14|15 zůstávají volné.

Listy, výhony, větvičky a štěpená stébla jsou vlastní geometrie bez fotografie
nebo nové textury. Výška do 52 cm. Nejde o plošný shader se špínou: zůstávají
prázdná místa mezi skupinami. Používají společný městský materiál Leaf, tudíž
přebírají původní den, noc, déšť a barevnost; nemají samostatné světlo,
stínový průchod ani světelnou mapu. Původní koruny, půda a povrchy se nemění.

## Audit a reprodukce

```sh
python3 Data/SvitVerge/bake.py --check
blender -b -t 6 --factory-startup --python-exit-code 1 \
    --python Data/SvitVerge/blender_preview.py -- /tmp/zlin-svit-verge-proof
```

Dvojice Blender obrázků mění pouze přítomnost nové geometrie. Trávník,
silnice a obruby jsou z existujícího `Site.bytes`; stromy a architektura
na pozadí tvoří zjednodušený kontext, nikoli snímek vykreslený Unity.

- 10 212 trojúhelníků a 17 731 sdílených vrcholů, 689 948 B v balíčku.
  Nanejvýš dva frustum-cullované meshe, stejný materiál jako město,
  bez kolizí, stínových casterů, instancí jednotlivých listů a práce ve
  snímkové smyčce. Nejde o měření FPS v Unity.
- Bake čte hotový herní průzkum: ověřuje plochu a ochranný odstup každého
  vrcholu, jeho barvu v plánu i hrany trojúhelníků. Nejbližší nový vrchol je
  1,62 m od zapečené dlažby či asfaltu. Nevzniká nic na dlažbě.
  Pro změny terénu spusť `--check` znovu; export nic nestahuje ze sítě.
- A/B v C# náhradě Unity čte stejný `Site.bytes` a prochází skutečnou
  validací kitu i stejným `CanWalk`/`CanDrive` v mřížce 703 vzorků.
  Obě varianty mají stejný podpis `e7ed5dc4` a počty překážek.
  Neověřuje to Metal, všechny manévry ani finální vzhled.

## Nativní A/B s Metalem

```sh
./build.command
ab() {
    ./check.command "$1-a" 1440 833 -svitVergeCheck -vibrantCity -atmoTime "$2" -atmoWeather "$3" -atmoWet "$4" -atmoPause -batchmode &&
    ./check.command "$1-b" 1440 833 -svitVergeCheck -vibrantCity -svitVerge -atmoTime "$2" -atmoWeather "$3" -atmoWet "$4" -atmoPause -batchmode
}
ab SvitTravaDen 14:30 dry 0
ab SvitTravaDest 14:30 rain 1
ab SvitTravaNoc 01:00 rain 1
```

`01-okraj.png` čte krajní trávu, `02-pod-korunami.png` keře a listí,
`03-paska.png` širší rozložení. V logu musí mít A a B stejný
`contact=` a obě `ROUTE PASS – Svit verge`, jen B má `art=True`.
Obvyklý kontakt ještě ověř `./check.command SvitTravaKontakt 1440 833 -contactCheck -svitVerge -batchmode`.

Ruční volná jízda na nové kameře:
`open -n "$PWD/Build/Zlin-Rain.app" --args -threeQuarter -vibrantCity -svitVerge`.
Bez `-svitVerge` se nezmění vzhled ani původní chování.
