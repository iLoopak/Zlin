"""Bake original road paint and inset tactiles for only the west SSZ 15a crossing."""
import argparse
import hashlib
from math import ceil, floor
from pathlib import Path
from runpy import run_path
from struct import pack

import numpy as np
from shapely import (LineString, Point, Polygon, box, constrained_delaunay_triangles,
                     get_parts, line_merge, linestrings, orient_polygons, union_all)
from centre import CENTRE, read
from north import RES

root = Path(__file__).resolve().parents[2]
audit = run_path(str(Path(__file__).with_name('check-joins.py')))
Tile, surface = audit['Tile'], audit['surface']
PAINT, STONE = 11, 3
ROAD_MARGIN = .095
GAP, SHOULDER = 1.08, 1.36
NAME = 'OsvoboditeluWest.bytes'


def fit(resources):
    tile = Tile('Centre', resources)
    _, ways, _ = read(CENTRE)
    path = np.array(ways[65655689][1])
    o = path[3]
    assert list(o) == ways[984608338][1][-2]
    east = np.array(ways[984608338][1][-1])-o
    east /= np.linalg.norm(east)
    north = np.array([-east[1], east[0]])
    window = box(744, -170, 765, -141)
    road = surface(tile, 'R', window).intersection(window)
    walk = surface(tile, 'P', window).intersection(window)
    curbs = union_all([e for e in linestrings(tile.curbs) if e.intersects(window)])
    core = LineString(path)
    assert tile.surface(path[0]) == tile.surface(path[-1]) == 54
    assert road.union(walk).buffer(.00015).covers(core.buffer(.42)), 'signed route needs real paving'
    assert path[:, 1].min()-.42 > -169.
    src = (root/'District/Assets/Scripts/OsvoboditeluWest.cs').read_text()
    assert f'new({o[0]:.4f}f,{o[1]:.4f}f)' in src and f'new({east[0]:.8f}f,{east[1]:.8f}f)' in src

    def shape(s0, s1, n0, n1):
        return Polygon([o+s*east+n*north for s,n in ((s0,n0),(s1,n0),(s1,n1),(s0,n1))])

    widths = []
    for side in (-1, 1):
        lo, hi = sorted((side*4.57, side*4.88))
        cut = line_merge(curbs.intersection(shape(-SHOULDER, SHOULDER, lo, hi)))
        assert cut.geom_type == 'LineString' and 2.71 < cut.length < 2.73, cut
        assert road.union(walk).buffer(.00015).covers(shape(-GAP, GAP, *sorted((side*4.33,side*6.10))))
        widths.append(cut.length)

    receiver = road.buffer(-ROAD_MARGIN)
    marks = []
    for k,q in enumerate(np.linspace(-4.19, 4.23, 10)):
        zebra = shape(-1.68, 1.68, q-.227, q+.227).intersection(receiver)
        assert zebra.area > 1.49 and zebra.geom_type == 'Polygon'
        marks.append((zebra, .123, 0xe7e2d4 if k%4 else 0xece7db, PAINT))
    stop = shape(-4.83, -4.43, -5.4, 5.4).intersection(receiver)
    assert 9.18 < stop.area/.40 < 9.38
    marks.append((stop, .124, 0xe9e5d7, PAINT))
    paint_area = sum(g.area for g,*_ in marks)
    assert abs(paint_area-union_all([g for g,*_ in marks]).area) < 1e-8
    for side in (-1,1):
        def tactile(s0,s1,a,b,h,ink):
            patch = shape(s0,s1,*sorted((side*a,side*b)))
            assert walk.covers(patch) and road.distance(patch)>.15
            marks.append((patch,h,ink,STONE))
        # Seat 2 stops on the existing paved approach, with recessed brick
        # and a handful of broad raised rows that don't alias at play distance.
        tactile(-.99,.99,4.91,5.51,.112,0xa05f4d)
        for k in range(7):
            s = -.935+k*.267
            tactile(s,s+.23,4.955,5.465,.119,0xb68066 if k%3 else 0xae745e)
    print(f'PASS: two existing roads-to-pavement mouths {widths[0]:.2f}/{widths[1]:.2f}m, 10 bars + stop ({paint_area:.2f}m²), core clear for 0.42m radius.')
    return tile,marks


def bake(resources):
    tile,marks=fit(resources)
    index,faces={},[]
    for shape,lift,ink,kind in marks:
        x,z,X,Z = shape.bounds
        for i in range(floor(x/4)*4, ceil(X/4)*4,4):
            for j in range(floor(z/4)*4, ceil(Z/4)*4,4):
                b,c = (i+4,j),(i,j+4)
                for cell in (Polygon([(i,j),b,c]),Polygon([(i+4,j+4),c,b])):
                    for patch in get_parts(shape.intersection(cell)):
                        if patch.geom_type != 'Polygon' or patch.area < 3e-6:
                            continue
                        for tri in get_parts(constrained_delaunay_triangles(patch)):
                            if tri.area < 3e-6:
                                continue
                            p = np.array([(x,tile.height((x,z))+lift,z)
                                          for x,z in orient_polygons(tri,exterior_cw=True).exterior.coords[:-1]])
                            normal = np.cross(p[1]-p[0],p[2]-p[0])
                            normal /= np.linalg.norm(normal)
                            assert normal[1]>.95
                            for q in p:
                                record=pack('<6fBBBBf',*q,*normal,ink>>16,ink>>8&255,ink&255,kind,0.)
                                faces.append(index.setdefault(record,len(index)))
    print(f'PASS: {len(faces)//3} painted/stone triangles, checked normals and same DMR faces.')
    return pack('<4sii',b'ZCK1',len(index),len(faces))+b''.join(index)+pack(f'<{len(faces)}i',*faces)


if __name__ == '__main__':
    args=argparse.ArgumentParser(description=__doc__)
    args.add_argument('--resources',type=Path,default=RES)
    args.add_argument('--out',type=Path,default=RES/NAME)
    args.add_argument('--check',action='store_true')
    a=args.parse_args()
    mesh=bake(a.resources)
    if a.check:
        assert mesh==a.out.read_bytes(), 'west crossing mesh is not reproducible on this survey'
    else:
        a.out.write_bytes(mesh)
    print(hashlib.sha256(mesh).hexdigest())
