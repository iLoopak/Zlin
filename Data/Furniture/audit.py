"""Audit position sources for the street-furniture inventory, no dependencies."""
from collections import Counter
from pathlib import Path
from struct import Struct
import sys
import re

ROOT = Path(__file__).resolve().parents[2]
RES = ROOT / "District" / "Assets" / "Resources"
SRC = ROOT / "District" / "Assets" / "Scripts"
sys.path.insert(0, str(ROOT / "Data" / "ParkArt"))
from survey import Tile


def site_benches():
    # Site.bytes predates the ZL01 tiles. Skip its height grid, buildings,
    # six terrain layers, the curb and tree streams, then read the benches.
    with (RES / "Site.bytes").open("rb") as f:
        def count():
            return Struct("<i").unpack(f.read(4))[0]

        def points():
            return list(Struct("<ff").iter_unpack(f.read(count() * 8)))

        f.seek(90 * 129 * 4)
        for _ in range(count()):
            f.seek(8, 1)
            points()
            points()
        for _ in range(8):
            points()
        return points()


def audit():
    surveyed = {"Site": site_benches()}
    regions = re.findall(r'SurveyTile\("([^"]+)"\)', (SRC / "North.cs").read_text())
    assert len(set(regions)) == len(regions), "one source loaded twice"
    surveyed.update({region: Tile(region).benches for region in regions})
    assert {k: len(v) for k, v in surveyed.items()} == {
        "Site": 10, "North": 7, "Centre": 89, "Slope": 21, "Slunecna": 7
    }, "new bench sources or counts: verify, then update the inventory and runtime check"
    ranni = re.findall(r'Bench\((-?[0-9.]+),(-?[0-9.]+)\)', (SRC / "Streets.cs").read_text())
    assert len(ranni) == 1, "update the authored bench inventory"
    surveyed["Ranni"] = [tuple(map(float, p)) for p in ranni]
    pts = Counter(p for rows in surveyed.values() for p in rows)
    assert len(pts) == sum(map(len, surveyed.values())), "duplicate authored position"
    for src, points in surveyed.items():
        print(f"{src:10} {len(points):3}")
    # Future decor must not bypass the common model plus deduplicated hull.
    assert "RegisterBench(p,source)" in (SRC / "North.cs").read_text()
    assert "RegisterBench(p,LooseSite.Site)" in (SRC / "Survey.cs").read_text()
    assert "RegisterLoose(shelterSeat" in (SRC / "TransitStops.cs").read_text()
    assert "RegisterLoose(litterBin" in (SRC / "TransitStops.cs").read_text()
    print(f"PASS: {len(pts)} distinct wooden seating anchors, shared shelter and bin profiles.")


if __name__ == "__main__":
    audit()
