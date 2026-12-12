# Obchodní dům — two public floors

The existing exterior uses surveyed parcel 33903936. The [owner's reopening report](https://www.obchodnidumzlin.cz/obchodni-dum-zlin-se-otevrel-verejnosti/) identifies the two lowest floors as public retail, and the [entrance notice](https://www.obchodnidumzlin.cz/uzavreni-vchodu/) identifies the Tržnice-side (north) entrance. The modeled retail bays, gallery, stairs, décor and signs are fictional arrangements, not measured interiors. No actual tenant names, marks, plans or photos were used. Offices, hotel and wellness are signposted behind a closed passage rather than modeled as public floors.

Enter on foot from the north side facing Tržnice, around game x 279.5, z −104.8. The ground court has three separate generic retail bays, an inlaid floor and a long rising stair on the right. Follow its treads to the atrium gallery (4.22 m higher), seating, bistro counter and paper/design counter. Try **E** at the rail on the back of the open atrium. Return down the same stairs and out of the north door; no scene load, warp, hidden wall on the public approach, or new story condition.

```sh
./check.command obchodni-dum-den 1440 810 -departmentCheck -atmoTime 12:40 -atmoWeather clear -batchmode
./check.command obchodni-dum-dest 1440 810 -departmentCheck -atmoTime 20:05 -atmoWeather rain -atmoWet 1 -batchmode
```

Look for six observations (entrance, ground, stair, central atrium, reverse gallery shot, return) and `ROUTE PASS – department ground, stairs, mezzanine and north exit`. After setup the route uses walk keys, E and camera orbit, followed by one delivery retry from the gallery. Checks cover two collision angles for every drivable body, a low/upper walk with a continuous per-step height cap, physical deck edges/guardrails, furnishings, weather shelter on both levels, the closed high-rise wing, restored saves after the north exit, and a clean return to the café if a delivery is restarted from upstairs. Verify by eye the rain immediately outside but not indoors, and that the rail, player and upper floor are readable from both orbit views. Run `-towerCheck` and `-interiorCheck trznice` to check the other venues separately.

Floor selection applies only to a walking player in this venue. Lower floor uses the existing parcel/ramp; raised paths use local collision and stop at the guardrail and stair well. The full-height surveyed exterior stays in place except while cut for play. Street-grade movement, the pedestrian/traffic network, saves outside, and the external silhouette are unchanged.

Matched dressing check: compare `02-obchodni-hala` and `04-ochoz-nad-halou` at 1440 × 810. The former should show a warmer service island and enamel inlay separate from three different shop displays. The latter should show the contrast band, copper rail-side trim, planted troughs and information plaque without obscuring the actor by the atrium. Dressing uses the same geometry/material batches as the venue and no added realtime lights, physics shapes or interaction.

Preflight: .NET math stub checked real footprint and height samples from `Site.bytes`, exact local floor/parcel math and doorway, the actual route enumerator with a fixture controller, both store entrances to the gallery, and return. This is not a Unity render or a traffic verification. The commands above are the native proof.
