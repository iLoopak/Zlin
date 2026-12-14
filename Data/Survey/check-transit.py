"""Audit the street props against the retained OSM passenger-platform snapshot."""
import csv
import math
import re
from collections import Counter
from pathlib import Path

here = Path(__file__).parent
records = list(csv.DictReader((here / "transit-platforms.csv").open(encoding="utf-8")))
code = (here.parents[1] / "District/Assets/Scripts/TransitStops.cs").read_text(encoding="utf-8")
script = {k: (n, float(x), float(z), float(a))
          for n, k, x, z, a in re.findall(
              r'new\("([^"]+)","([\d/]+)",(-?[\d.]+)f?,(-?[\d.]+)f?,(-?[\d.]+)f?,(?:true|false)\)', code)}
h = math.atan(.4)
s, c = math.sin(h), math.cos(h)
assert len(records) == len(script) == 13
assert len({r["osm_node"] for r in records}) == 13
assert Counter(r["name"] for r in records)["Náměstí Míru"] == 1
for row in records:
    k = row["pasport"]
    n, x, z, a = script[k]
    assert n == row["name"] and row["osm_role"] == "platform"
    e = (float(row["lon"]) - 17.658) * 72800
    n2 = (float(row["lat"]) - 49.223) * 111200
    dx = x - (14 + e * c + n2 * s)
    dz = z - (59 - e * s + n2 * c)
    assert math.hypot(dx, dz) < .02, (k, "projection", dx, dz)
    th = math.radians(a)
    v = (x - float(row["road_x"]), z - float(row["road_z"]))
    right = v[0] * math.cos(th) - v[1] * math.sin(th)
    assert 4.0 < right < 13.0, (k, "wrong passenger side", right)
    print(f'{k:>5}  {n:<15}  {x:>7.2f}, {z:>7.2f}  curb side {right:04.1f} m from road axis')
assert len(re.findall(r'^        CoverStop\(', code, re.M)) == 11
assert sorted(Counter(r["name"] for r in records).values()) == [1, 2, 2, 2, 2, 2, 2]
print("PASS: 13 passenger points, surveyed projection and shoulder; 11 modeled covers")
