"""Measure the packed, traversable paving beneath building 1, not a Unity image."""
from argparse import ArgumentParser
import struct
from pathlib import Path
import numpy as np
from PIL import Image
from shapely import box, Polygon, LineString, union_all
ROOT=Path(__file__).resolve().parents[2]

def read(file):
    with open(file,'rb')as f:
        def fixed(fmt):return struct.unpack('<'+fmt,f.read(struct.calcsize('<'+fmt)))
        def p():
            count=fixed('i')[0]
            return np.frombuffer(f.read(count*8),dtype='<f4').reshape(-1,2).astype(float)
        g=np.frombuffer(f.read(4*129*90),dtype='<f4').reshape(90,129)
        lots={}
        for i in range(fixed('i')[0]):
            id,roof=fixed('if')
            ps,q=p(),p()
            lots.setdefault(id,[]).append(Polygon(ps))
        layers=[p().reshape(-1,3,2)for _ in range(6)]
        props=[p()for _ in range(5)]
        chart=Image.frombytes('RGBA',(960,636),f.read(960*636*4))
        assert not f.read(1)
    return g,lots,layers,props,chart

def surface(layers,kind,focus):
    a=layers[kind]
    x,z,u,v=focus.bounds
    near=(a[:,:,0].min(axis=1)<=u)&(a[:,:,0].max(axis=1)>=x)&(a[:,:,1].min(axis=1)<=v)&(a[:,:,1].max(axis=1)>=z)
    return union_all([Polygon(t).intersection(focus)for t in a[near]])

def main():
    parser=ArgumentParser()
    parser.add_argument('--base',type=Path,help='optional original Site.bytes to verify isolation')
    args=parser.parse_args()
    file=ROOT/'District/Assets/Resources/Site.bytes'
    after=read(file)
    g,lots,faces,props,chart=after
    aperture=box(202.12,59.15,206.88,77.0)
    pace=LineString(((204.5,58.4),(204.5,78.4)))
    allowed=surface(faces,3,pace.buffer(2.40))
    assert allowed.buffer(.006).covers(pace.buffer(1.95,cap_style='flat'))
    assert allowed.buffer(.006).covers(aperture)
    assert not any(shape.intersects(pace.buffer(2.125))for shape in lots[55729297])
    assert surface(faces,5,aperture).area<.001
    def mapAt(c,x,z):return c.getpixel((round((x+135)*2),round((z+161)*2)))[:3]
    assert all(mapAt(chart,204.5,z)==(0x36,0x52,0x59)for z in (60,64,68,72,76))
    print('Gate: 20.0 m paved rail-free pedestrian axis, ≥3.90 m paved envelope; matching chart, no turf in the portal.')
    if args.base:
        ground_before,old,layers,fixtures,original=read(args.base)
        assert np.array_equal(g,ground_before) and all(np.array_equal(a,b)for a,b in zip(props,fixtures))
        assert all([p.equals(q)for p,q in zip(lots[i],old[i])]==[True]*len(old[i])for i in old)
        footBefore=surface(layers,3,aperture)
        assert footBefore.area<.61*aperture.area
        # The tessellator may split adjacent triangles, but no walking
        # surfaces or grade coordinates elsewhere should have moved.
        patch=box(201.7,60.5,207.3,76.1)
        nearby=box(190,54,231,86)
        for k in range(6):
            a=surface(faces,k,nearby).difference(patch)
            b=surface(layers,k,nearby).difference(patch)
            assert a.symmetric_difference(b).area<.013,(k,a.symmetric_difference(b).area)
        for z in range(636):
            for x in range(960):
                if 201.7<=x/2-135<=207.3 and 57<=z/2-161<=78:continue
                assert chart.getpixel((x,z))==original.getpixel((x,z))
        print('Baseline comparison: all surveyed grades, fixtures, parcel shapes and chart outside the gate remain identical.')
if __name__=='__main__':main()
