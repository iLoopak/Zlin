"""S1-jih: recover an already surveyed hillside block, including two split roofs.

Offline only. Run from repository root with shapely >= 2.1, pyproj, Pillow, numpy.
"""
from io import BytesIO
import struct
from hashlib import sha256
import sys

import numpy as np
from shapely import contains_xy, orient_polygons, union_all
from slunecna import RES, OLD, PLAY, SOURCE, Polygon, box, read, unpack, triangles, raster
from okruzni import S2, area_layers

OUTPUT = RES/'SvahySouth.bytes'
BEFORE = union_all((OLD, PLAY, S2))
# Overlap both S1 and S2 so that character radius never sees a barrier at Z=904.
OPEN = box(646, 784, 798, 908)
DELTA = OPEN.difference(BEFORE)
MASK = (644, 782, 800, 906)
HOUSES = (55609131, 55976042, 55976043, 55976044, 55976033)


def bake_south():
    _, ways, _ = read(SOURCE)
    tiles = [unpack(k) for k in ('Slope', 'Slunecna')]
    assert tiles[0][0] == (-144, 348, 668, 1412)
    assert tiles[1][0] == (668, 780, 808, 1196)
    x0,z0,x1,z1 = MASK
    window = box(*MASK)
    plots = [p for t in tiles for p in t[2] if p[3].intersects(window)]
    layers = area_layers(tiles,window)
    # Use the original local OSM rings for both halves at x=668; clipping
    # simplified the west end of 55976042, leaving an internal 41 mm sliver.
    houses = []
    for key in HOUSES:
        records = [p for p in plots if p[0]==key]
        assert len(records)==(2 if key in (55609131,55976042) else 1)
        assert len({p[1:3] for p in records})==1
        surveyed = orient_polygons(Polygon(ways[key][1]),exterior_cw=True)
        old = union_all([p[-1] for p in records])
        assert surveyed.is_valid and surveyed.within(OPEN.buffer(2))
        assert old.symmetric_difference(surveyed).area<.60
        houses.append((*records[0][:3],surveyed))

    w,h = 2*(x1-x0),2*(z1-z0)
    chart = raster(BEFORE.union(OPEN),layers,
                   [p for p in plots if p[0] not in HOUSES]+houses,(x0,z0),(w,h))
    zz,xx = np.mgrid[z0:z1:.5, x0:x1:.5]
    # The old border line is two texels thick. Zero means 'do not write':
    # NOT the value of an unplayable or grassy cell in the original chart.
    paint = contains_xy(DELTA.buffer(.76,join_style='mitre'),xx,zz)
    ink = np.where(paint,np.asarray(chart),np.uint8(0))
    data = BytesIO()
    data.write(struct.pack('<4s4i',b'ZS01',x0,z0,w,h))
    data.write(ink.tobytes())
    data.write(struct.pack('<i',len(houses)))
    for key,roof,n,p in houses:
        data.write(struct.pack('<ifi',key,roof,n))
        for points in (list(p.exterior.coords)[:-1],list(triangles(p))):
            data.write(struct.pack('<i',len(points)))
            data.write(np.asarray(points,dtype='<f4').tobytes())
    return data.getvalue()


if __name__=='__main__':
    data = bake_south()
    if sys.argv[1:]==['--verify']:
        assert data==OUTPUT.read_bytes(), 'SvahySouth.bytes diverged from the two packed slopes'
    elif not sys.argv[1:]:
        OUTPUT.write_bytes(data)
    else:
        raise SystemExit('usage: python3 Data/Adjacent/svahy_south.py [--verify]')
    print(f'{OUTPUT.name}: +{DELTA.area:.0f} m², {len(data)} B, sha256 {sha256(data).hexdigest()}')

