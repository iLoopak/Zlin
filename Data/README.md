# Zlín map data

**[Rozšíření k náměstí Práce](Survey/Prace.md)** · Původní verze u 21 · [Podklady a licence](Survey/README.md) · [Zdrojové souřadnice](Survey/anchors.csv) · [Porovnání](../Checks/Survey/index.html)

## Archive • original slice before the terrain update

© OpenStreetMap contributors, [ODbL 1.0](https://www.openstreetmap.org/copyright). The original XML in Zlin.osm.gz and the adapted layout data below are available under the [Open Database License](https://opendatacommons.org/licenses/odbl/1-0/).

[Source extract](https://api.openstreetmap.org/api/0.6/map?bbox=17.655,49.221,17.662,49.225) retrieved 2026-12-12. WGS84 bounds west 17.655, south 49.221, east 17.662, north 49.225. Coordinates in the working sketch use local metres from (17.658,49.223), with the factory grid rotated clockwise by atan(0.4). East and north deltas in degrees are scaled by 72800 and 111200 before rotation.

After rotation add (14,59) to get Unity (x,z). One horizontal Unity unit represents one metre. Rotation brings the factory grid close to the screen axes, so up is not true north. The original XML, the derived coordinate data here and the coordinate tables in Streets.cs and Lots.cs are available under ODbL 1.0.

| OSM way | Local coordinates in game metres | Treatment |
|---|---|---|
| 130294529, 40870395, 172129036 | třída Tomáše Bati via (-116.1,5.6), (-30.2,-0.7), (0.4,0.4), (54.2,2.9), (128.1,9.3) | surveyed polyline rounded to 0.1 m |
| 290670360 | J. A. Bati via (-115.7,86.2), (-4,85.5), (9.4,83.3), (105.9,83.3) | simplified collinear points |
| 38287837 | service way (5.9,136.7) to (105.5,138.6) | extended across the west lot |
| 38749355 | Dvacátá (105.9,83.3) to (105.5,138.6) | straightened to x=105.6 and extended south |
| 40870393, 1054798062 | access roads at (0.4,0.4), (-0.4,22), (-62.4,23.3), (-91.5,2.8) | simplified and connected through to the west and north |
| 34334173 | 21, front slab x=5.2…85.9, z=39.85…58.7, rear core x=29.8…55.1 to z=77.25 | squared slab, core and two short returns |
| 55729300 | Atlas slab x=-109.85…-29.15, z=45…65.45 | rear services simplified |
| 55729298 | 22, x=5.9…86.2, z=103.55…123.5 | squared slab |
| 55729303 | 32, x=-99.8…-5.9, z=101.1…121.1 | stepped east end, simplified west |
| 227337152 | x=-21.2…-2.4, z=39.8…65.1 | east edge set back to x=-5.7 for the connector |

This is a stylized flat district. The main surveyed distances have no gameplay compression. The western connector, through links across private lots, road widths, parking, footways, parks, fictional brick pavilion, café, peripheral blocks, transit operations, heights and details are art direction. No inference about real access or traffic rules should be made.

## Na sever k 14|15

[Podklady, hranice, licence, způsob průjezdu a ověření](Survey/North.md). V Unity se vedle Site.bytes načítá i North.bytes.
