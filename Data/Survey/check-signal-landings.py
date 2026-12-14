"""Verify the bases, not just the 50 cm colour chart. Run from anywhere."""
from pathlib import Path
import re
from runpy import run_path
from struct import unpack_from

import numpy as np
from shapely import LineString, MultiPoint, Point, box, linestrings, polygons, union_all
from north import RES


def main():
    joins = run_path(str(Path(__file__).with_name('check-joins.py')))
    tile = joins['Tile']('Site')
    window = box(115, -17, 143, -11)
    road = joins['surface'](tile, 'R', window)
    paving = joins['surface'](tile, 'P', window)
    kerbs = union_all([s for s in linestrings(tile.curbs) if window.intersects(s)])
    # DistrictKit overlays the Site triangles; reject a pole anywhere on the
    # warning/guide panels (kind 0 here) or cycle lane (3), even if paved below.
    raw = (RES / 'DistrictKit.bytes').read_bytes()
    magic, n, k = unpack_from('<4sii', raw)
    assert magic == b'ZCK1' and len(raw) == 12 + n*32 + k*4 and k % 3 == 0
    data = np.frombuffer(raw, '<3f4,3f4,4u1,f4', count=n, offset=12)
    indices = np.frombuffer(raw, '<i4', offset=12+n*32).reshape(-1, 3)
    triangles = data['f0'][indices][:, :, [0, 2]]
    lo, hi = np.array(window.bounds).reshape(2, 2)
    hit = ((triangles.min(axis=1) <= hi) & (triangles.max(axis=1) >= lo)).all(axis=1)
    kinds = data['f2'][indices[:, 0], 3]
    assert set(kinds[hit]) == {0, 3, 11}
    cycle = union_all(polygons(triangles[hit & (kinds == 3)]))
    apron = union_all(polygons(triangles[hit & (kinds == 0)]))

    source = (RES.parent/'Scripts/SignalArt.cs').read_text()
    for side in ('West', 'East'):
        line, = [s for s in source.splitlines() if f'BrezWalk{side}=>' in s]
        post, wait = np.array(re.findall(r'-?\d+\.\d+(?=f)', line), float).reshape(2, 2)
        # 0.088 x 1.65 in StreetFixtures.Post, conservatively round outward.
        base = Point(post).buffer(.146, quad_segs=32)
        d = wait-post
        face = d/np.linalg.norm(d)
        normal = np.array([face[1], -face[0]])
        # Plan envelope of the two box plates and raised pad in SignalPost.
        corners = [(.0405,.116), (.1935,.116), (.235,.095), (.258,.061)]
        button = MultiPoint([post+face*z+sign*w*normal
                             for z, w in corners for sign in (-1, 1)]).convex_hull
        assert tile.surface(post) == tile.surface(wait) == 54, side
        assert paving.contains(base) and paving.contains(button), side
        assert base.distance(paving.boundary) > .05 and base.distance(apron) > .06, side
        for shape in (base, button):
            assert shape.disjoint(road) and shape.distance(kerbs) > .09, side
            assert shape.disjoint(apron) and shape.disjoint(cycle), side
        # The east pavement narrows. Keep a traversable strip between the
        # full hardware envelope and the cycle surface in both directions.
        route = ([(116, -12.35), (115, -12.25)] if side == 'West' else [
            (140.15, -13.02), (140.55, -12.92), (141, -12.79), (141.85, -12.66)])
        axis = LineString([wait] + route)
        assert paving.contains(axis) and axis.distance(paving.boundary) > .42, side
        assert min(axis.distance(g) for g in (base, button, cycle)) > .42, side
        assert .5 < button.distance(Point(wait)) < .7, side
        print(f'{side} clear: pavement edge {base.distance(paving.boundary):.3f} m, '
              f'apron {base.distance(apron):.3f} m, '
              f'button to waiting point {button.distance(Point(wait)):.3f} m')


if __name__ == '__main__':
    main()
