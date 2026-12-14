"""Audit baked Pod Babou 73/2 geometry. Optional --baseline compares exact old tile."""
import argparse
import struct
from pathlib import Path
from runpy import run_path
import numpy as np
from shapely import union_all
from shapely.geometry import LineString, Point, Polygon
from slope import RES, SLOPE, read
import pod_babou

Tile=run_path(str(Path(__file__).with_name('check-north.py')))['Tile']
ORIGIN=np.array((90.949,985.603))
FRONT=np.array((.4701,.8826))
OUT=np.array((.8826,-.4701))


def station(u,n):
    return ORIGIN+u*FRONT+n*OUT


def rings():
    with (RES/'PodBabou.bytes').open('rb') as f:
        assert f.read(4)==b'PB01'
        def ring():
            n,=struct.unpack('<i',f.read(4))
            assert 3<=n<=500
            p=Polygon(np.frombuffer(f.read(n*8),dtype='<f4').reshape(n,2))
            assert p.is_valid
            return p
        bay,tactile=ring(),ring()
        assert not f.read(1)
        return bay,tactile


def surfaces(tile,bound):
    lo,hi=np.array(bound.bounds).reshape(2,2)
    result=[]
    for tris in tile.layers:
        relevant=tris[np.all(tris.min(axis=1)<=hi,axis=1)&np.all(tris.max(axis=1)>=lo,axis=1)]
        parts=[Polygon(t) for t in relevant if Polygon(t).area>1e-8]
        result.append(union_all(parts).intersection(bound))
    return result


def curb_lines(tile,bound):
    return union_all([LineString(pair) for pair in tile.curbs
        if np.linalg.norm(pair.mean(axis=0)-ORIGIN)<48]).intersection(bound)


def check(baseline):
    tile=Tile('Slope')
    tile.coverage()
    bay,tactile=rings()
    # Restrict the precise polygon audit to the surveyed location. The parts
    # are read from the serialized Unity mesh, not rebuilt from the inputs.
    bound=Polygon([station(u,n) for u,n in ((-40,-18),(32,-18),(32,13),(-40,13))])
    asphalt,walk,parking,grass=surfaces(tile,bound)
    curb=curb_lines(tile,bound)
    assert 95<bay.area<140 and 4<tactile.area<6
    assert bay.difference(asphalt.buffer(.002)).area<.002
    assert tactile.difference(walk.buffer(.002)).area<.002
    assert bay.intersection(walk).area<.006
    # Nothing rises within the flush bay. Its usable curb runs behind the
    # whole bay, tapering to the previous curb at either end.
    assert curb.intersection(bay.buffer(-.012)).length<.007
    edge=LineString([station(-13,6.06),station(7,6.06)])
    assert edge.intersection(curb.buffer(.24)).length>19.95
    track=LineString([station(-12.2,7.77),station(8,7.77)])
    assert walk.buffer(.004).covers(track.buffer(.36))
    roads=LineString([station(-17,1.42),station(-9,4.52),station(6.6,4.52),station(25,1.42)])
    assert asphalt.buffer(.004).covers(roads.buffer(.99))
    assert track.distance(bay)>.99
    assert not curb.intersects(track.buffer(.36)) and not curb.intersects(roads.buffer(.99))
    for u in np.linspace(-12.5,8,83):
        assert tile.surface(station(u,4.55))==137 and tile.surface(station(u,7.77))==54
    _,_,pts=read(SLOPE)
    flag=pts['stops'][str(388305569)]
    assert np.linalg.norm(np.array(flag)-pod_babou.FLAG)<.00015 and tile.surface(flag)==54
    print(f'73/2: {bay.area:.2f} m² new road surface, {tactile.area:.2f} m² inset, '
          'one external kerb, connected path, no new crossing')
    if baseline:
        old=Tile('Slope',baseline)
        assert np.array_equal(old.terrain,tile.terrain)
        assert old.parcels==tile.parcels
        assert np.array_equal(old.trees,tile.trees) and np.array_equal(old.benches,tile.benches)
        assert (baseline/'SlopeDetail.bytes').read_bytes()==(RES/'SlopeDetail.bytes').read_bytes()
        yy,xx=np.nonzero(old.chart!=tile.chart)
        assert len(xx)>200
        world=np.c_[xx/2+tile.offset[0],yy/2+tile.offset[1]]
        # Pixel rounding can touch the raster immediately adjacent to the
        # physical patch. Neither the opposing flag nor the median is inside.
        assert ((world-ORIGIN)@OUT).min()>2.65
        assert ((world-ORIGIN)@FRONT).min()>-35.35 and ((world-ORIGIN)@FRONT).max()<26.35
        assert old.surface(pts['stops'][str(388305570)])==tile.surface(pts['stops'][str(388305570)])
        oldasphalt,oldwalk,oldparking,oldgrass=surfaces(old,bound)
        assert oldasphalt.difference(asphalt.buffer(.002)).area<.002
        assert asphalt.difference(oldasphalt.union(bay).buffer(.002)).area<.002
        assert oldparking.symmetric_difference(parking).area<.015
        oldcurb=curb_lines(old,bound)
        assert oldcurb.difference(curb.buffer(.003)).difference(bay.buffer(.012)).length<.012
        print(f'{len(xx)} local chart pixels changed; no grade, object, centre island, or 73/1 change')
    print('PASS: Pod Babou mesh, chart, curb, and pavement')


if __name__=='__main__':
    args=argparse.ArgumentParser(description=__doc__)
    args.add_argument('--baseline',type=Path)
    check(args.parse_args().baseline)
