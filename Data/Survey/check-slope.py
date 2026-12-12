"""Cross-check the serialized bridge and ascent against retained source data."""
import math
import struct
from runpy import run_path
from pathlib import Path
import numpy as np
from shapely import union_all
from shapely.geometry import LineString,Polygon,Point,box
from slope import (read,SLOPE,AXIS,DOWN,CITY,EDGE,RES,line,bridge_x,NORTH_CAP)
lib=run_path(str(Path(__file__).with_name('check-centre.py')))
Tile,sweep=lib['Tile'],lib['sweep']

def details():
    with (RES/'SlopeDetail.bytes').open('rb') as f:
        def count():return struct.unpack('<i',f.read(4))[0]
        def points():return np.frombuffer(f.read(count()*8),dtype='<f4').reshape(-1,2).astype(float)
        assert f.read(4)==b'ZD01'
        deck=points();water=points();wall=points();tracks=[points() for i in range(count())]
        uphill,downhill,stops=points(),points(),points()
        assert len(water)%3==0 and len(tracks)==6 and len(stops)==8 and not f.read(1)
        return deck,water,wall,tracks,uphill,downhill,stops

def check():
    hill,centre,north=(Tile(name)for name in ('Slope','Centre','North'))
    hill.coverage()
    assert np.array_equal(north.terrain[-1,:120],hill.terrain[0,:120])
    assert np.array_equal(centre.terrain[-1,:84],hill.terrain[0,120:])
    assert hill.chart.shape==(2148,1606) and hill.offset==(-135,326)
    _,ways,points=read(SLOPE)
    deck,water,wall,tracks,up,down,stops=details()
    assert np.allclose(deck+[0,227],points['deck'],atol=.001)
    assert np.allclose(up[1:],np.array(line(ways,AXIS).intersection(EDGE).coords),atol=.0002)
    assert np.allclose(down,np.array(line(ways,DOWN).coords),atol=.0002)
    assert {46350320,36987659,55609608}<=set(hill.parcels)
    assert hill.surface((356,476))!=137 and hill.surface((381.5,470))==137
    assert hill.surface((389.2,482))==54
    assert np.interp(470,*deck.T)-hill.height((381.5,470))>11
    print('Deck minus DMR over Dřevnice: %.2f m'%(np.interp(470,*deck.T)-hill.height((381.5,470))))
    def outside(x,z):
        return not(552<=z<=NORTH_CAP and -124<=x<=646 or
                   312<=z<=570 and abs(x-bridge_x(z))<9.87 or CITY.contains(Point(x,z)))
    assert outside(456,456) and outside(362,459) and not outside(381.5,470)
    obs=union_all([g for v in hill.parcels.values()for g in v]+[Point(p).buffer(.25)for p in hill.trees]+
                  [box(x-1,z-.305,x+1,z+.305)for x,z in hill.benches]+[LineString(wall).buffer(.18)])
    ascent=LineString(up).intersection(box(-140,552,645,1400))
    sweep('Okružní ascent',ascent.coords,1.08,8,lambda x,z:hill,obs)
    sweep('K Pasekám descent',down,1.08,8,lambda x,z:hill,obs)
    low=min(hill.height(ascent.interpolate(i).coords[0]) for i in range(int(ascent.length)))
    high=hill.height((637.8,976.1))
    print('Rise from %.2f to %.2f m Bpv = %.2f m'%(227+low,227+high,high-low))
    assert 57<high-low<59
    for z in range(330,544):
        for dx in (-8.4,0,8.4):
            q=(bridge_x(z)+dx,z)
            assert not outside(*q) and hill.surface(q)in (54,137)
    print('PASS: topology, terrain, DMP bridge levels, divided climb, elevation and slope')

if __name__=='__main__':check()
