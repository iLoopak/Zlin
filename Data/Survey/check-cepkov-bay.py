"""Audit the serialized 24/2 bay, unchanged stop geometry and continuous footpath."""
import argparse
import struct
from pathlib import Path
from runpy import run_path
import numpy as np
from shapely import union_all
from shapely.geometry import LineString, Point, Polygon
from slope import RES,SLOPE,read
import cepkov_bay

lib=run_path(str(Path(__file__).with_name('check-pod-babou.py')))
Tile,surfaces=lib['Tile'],lib['surfaces']
ORIGIN=np.array((364.290,586.192))
FRONT=np.array((-.41837,.90828))
OUT=np.array((.90828,.41837))


def at(u,n):
    return ORIGIN+u*FRONT+n*OUT


def ring():
    with (RES/'CepkovBay.bytes').open('rb') as f:
        assert f.read(4)==b'CB01'
        n,=struct.unpack('<i',f.read(4))
        assert 3<n<500
        p=Polygon(np.frombuffer(f.read(n*8),dtype='<f4').reshape(n,2))
        assert p.is_valid and not p.interiors and not f.read(1)
        return p


def check(baseline):
    tile=Tile('Slope')
    tile.coverage()
    bay=ring()
    bound=Polygon([at(u,n) for u,n in ((-40,-8),(31,-8),(31,20),(-40,20))])
    asphalt,walk,park,grass=surfaces(tile,bound)
    curb=union_all([LineString(pair) for pair in tile.curbs
        if np.linalg.norm(pair.mean(axis=0)-ORIGIN)<47]).intersection(bound)
    assert 105<bay.area<165
    assert bay.difference(asphalt.buffer(.002)).area<.002
    assert bay.intersection(walk).area<.007
    assert curb.intersection(bay.buffer(-.014)).length<.007
    walk_line=LineString([at(-11.5,10.96),at(7,10.96)])
    drive=LineString([at(-23,4.35),at(-12,7.36),at(-2,7.58),at(5,7.47),at(18,4.96),at(25,2.4)])
    assert walk.buffer(.004).covers(walk_line.buffer(.35))
    assert asphalt.buffer(.004).covers(drive.buffer(.99))
    assert curb.distance(walk_line)>.36 and curb.distance(drive)>.99
    _,ways,pts=read(SLOPE)
    flag=pts['stops'][str(388305572)]
    assert np.linalg.norm(np.array(flag)-cepkov_bay.FLAG)<.00015 and tile.surface(flag)==54
    path=LineString(ways[cepkov_bay.WALK][1])
    pf=path.project(Point(flag))
    assert walk.buffer(.006).covers(LineString([path.interpolate(pf+du).coords[0]
        for du in np.arange(-13,10,.35)]).buffer(.29))
    for u in np.linspace(-11.5,7,75):
        assert tile.surface(at(u,7.47))==137 and tile.surface(at(u,10.96))==54
    if baseline:
        old=Tile('Slope',baseline)
        assert np.array_equal(old.terrain,tile.terrain) and old.parcels==tile.parcels
        assert np.array_equal(old.trees,tile.trees) and np.array_equal(old.benches,tile.benches)
        for k in ('SlopeDetail.bytes','PodBabou.bytes'):
            assert (baseline/k).read_bytes()==(RES/k).read_bytes()
        yy,xx=np.nonzero(old.chart!=tile.chart)
        assert len(xx)>200
        xy=np.c_[xx/2+tile.offset[0],yy/2+tile.offset[1]]-ORIGIN
        axis=LineString(ways[cepkov_bay.ROAD][1])
        offsets=[]
        for x,z in xy+ORIGIN:
            where=Point(x,z)
            m=axis.project(where)
            pa,pb=axis.interpolate(m-.45),axis.interpolate(m+.45)
            centre=axis.interpolate(m)
            dx,dz=pb.x-pa.x,pb.y-pa.y
            offsets.append(((x-centre.x)*dz-(z-centre.y)*dx)/np.hypot(dx,dz))
        assert min(offsets)>5.45 and max(offsets)<16
        assert (xy@FRONT).min()>-37 and (xy@FRONT).max()<32
        assert old.surface(pts['stops'][str(388305573)])==tile.surface(pts['stops'][str(388305573)])
        before=surfaces(old,bound)
        assert before[0].difference(asphalt.buffer(.002)).area<.002
        assert asphalt.difference(before[0].union(bay).buffer(.002)).area<.002
        assert before[2].symmetric_difference(park).area<.01
        pod_area=Polygon(((55,943),(128,943),(128,1030),(55,1030)))
        for a,b in zip(surfaces(old,pod_area),surfaces(tile,pod_area)):
            assert a.symmetric_difference(b).area<.003
        print(f'{len(xx)} local chart pixels changed; unchanged grade, parcels, planted survey points, access and Pod Babou')
    print(f'PASS Čepkov 24/2: {bay.area:.2f} m² real vehicle surface, one external kerb, and continuous signed path')


if __name__=='__main__':
    args=argparse.ArgumentParser(description=__doc__)
    args.add_argument('--baseline',type=Path)
    check(args.parse_args().baseline)
