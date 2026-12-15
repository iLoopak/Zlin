"""Independent seam and route audit of the Sportovní runtime package."""
from math import hypot
from runpy import run_path
import re
import struct
import numpy as np
from shapely import contains_xy
from shapely.ops import substring
from shapely import union_all

from sportovni import (APRON, BEFORE, CHART, DELTA, FOOT, MAIN, OLD_TILE, RES,
                       assembled, area_layers, Point, Polygon, LineString, box,
                       unpack, unpack_local, STAIR, CAR_PARK, CLOSED_SPUR, soft_bend)

ROOT=RES.parents[2]
Tile=run_path(str(ROOT/'Data/Survey/check-north.py'))['Tile']


def check():
    new=unpack_local(RES/'SportovniApron.bytes',RES)
    west,south=[unpack(k) for k in OLD_TILE]
    e,s,n=new[:2],west[:2],south[:2]
    assert np.array_equal(e[1][:,0],s[1][(1196-348)//4:1+(1280-348)//4,-1])
    assert np.array_equal(e[1][0],n[1][-1,:e[1].shape[1]])
    seams=[(west,LineString([(668,1196),(668,1280)])),
           (south,LineString([(668,1196),(728,1196)]))]
    for before,seam in seams:
        gaps=[]
        for l,r in zip(area_layers([before],seam.buffer(.45)),area_layers([new],seam.buffer(.45))):
            a,b=l.intersection(seam),r.intersection(seam)
            gap=a.symmetric_difference(b).length
            assert gap<.001,gap
            gaps.append((round(a.length,4),round(b.length,4),round(gap*1000,3)))
        print('seam',seam.bounds,'[before m, new m, gap mm]',gaps)

    raw=(RES/'SportovniPlay.bytes').read_bytes()
    sig,x,z,w,h=struct.unpack_from('<4s4i',raw)
    assert sig==b'ZSP1' and (x,z,x+w/2,z+h/2)==CHART
    codes=np.frombuffer(raw,'u1',w*h,20).reshape(h,w)
    yy,xx=np.mgrid[z:z+h/2:.5,x:x+w/2:.5]
    assert not np.any((codes!=0)&~contains_xy(DELTA.buffer(.76,join_style='mitre'),xx,yy))
    assert DELTA.bounds==(646.0,1090.,707.0,1268.) and 8653<DELTA.area<8655
    i=20+w*h
    def points():
        nonlocal i
        n,=struct.unpack_from('<i',raw,i)
        ring=np.frombuffer(raw,'<f4',n*2,i+4).reshape(-1,2).astype(float)
        i+=4+n*8
        return ring
    outline,drive,shell=[Polygon(points())for _ in range(3)]
    assert outline.symmetric_difference(FOOT).area<.002
    i+=4
    roof=[Polygon(q)for q in points().reshape(-1,3,2)]
    assert i==len(raw) and union_all(roof).symmetric_difference(shell).area<.0001

    chart=area_layers([west,south,new], box(629,1087,711,1270))
    _,_,_,layers,_,_,axis,_,source=assembled()
    curve=soft_bend(axis)
    offset=curve.hausdorff_distance(axis)
    assert .12<offset<.50
    print(f'Only the inner bend is rounded ({offset:.3f} m maximum from OSM axis).')
    old=assembled(rounding=False)[3][0]
    bend=layers[0].symmetric_difference(old)
    assert bend.difference(box(683,1217,701,1249).buffer(.001)).area<1e-7
    # For surfaces, measure allowable gain/loss as point-to-filled-area
    # distance. Comparing perimeter vertices would treat the far side of
    # a taper / covered kerb notch as an artificial shoulder displacement.
    def covered(r):
        return layers[0].difference(old.buffer(r,quad_segs=12)).area<1e-7 and \
               old.difference(layers[0].buffer(r,quad_segs=12)).area<1e-7
    lo,hi=0.,.49
    assert covered(hi), 'Asphalt changed by more than the permitted half metre.'
    assert old.buffer(-.40).difference(layers[0]).area<1e-7
    while hi-lo>.001:
        mid=(lo+hi)*.5
        if covered(mid):hi=mid
        else:lo=mid
    print(f'Only {bend.area:.2f} m² of the bend changes material; surface envelope <= {hi:.3f} m.')
    closed=Point(693.15,1197.55)
    assert closed.distance(LineString(source[CLOSED_SPUR][1]))<3 and not drive.covers(closed)
    lot=Polygon(source[CAR_PARK][1])
    assert drive.intersection(lot).area>.98*lot.area
    assert drive.intersection(FOOT.difference(BEFORE)).difference(chart[0].union(chart[2]).buffer(.024)).area<.010
    assert drive.distance(Point(646.3464,1263.9977))<.001
    assert not outline.covers(Point(679,1273)), 'Far park route is not opened.'
    collision=union_all([g for t in (west,south,new)for _,_,_,g in t[2]]+
                        [Point(x,z).buffer(.25)for t in (west,south,new)for x,z in t[5]])
    tiles=[Tile(q)for q in ('Slope','Slunecna','SportovniApron')]
    def grade(x,z):
        return tiles[0 if x<=668 else 1 if z<=1196 else 2].height((x,z))
    proof=(ROOT/'District/Assets/Scripts/SportovniProof.cs').read_text()
    for name in ('sportDriveProof','sportWestProof','sportStepProof'):
        raw=proof.split('V[] '+name+'={',1)[1].split('};',1)[0].replace('f','')
        route=LineString([(float(a),float(b))for a,b in re.findall(r'new\(([\d.]+),([\d.]+)\)',raw)])
        rad=1.07 if name=='sportDriveProof' else .34
        area=drive if name=='sportDriveProof' else BEFORE.union(FOOT)
        surface=chart[0].union(chart[2]) if name=='sportDriveProof' else chart[0].union(chart[1])
        assert area.buffer(.001).covers(route.buffer(rad,cap_style='flat')),name
        assert collision.distance(route)>rad
        core=route.intersection(box(629.006,1091,702,1268))
        # Paved material coverage of the centreline; same paving is actually
        # run across the seam with real wheel/torso radii by SportovniFrames.
        missing=core.difference(surface.buffer(.03)).length
        assert missing<.09,(name,missing)
        heights=[];count=1+int(route.length/.14)
        for t in np.linspace(0,route.length,count+1):
            heights.append(grade(*route.interpolate(t).coords[0]))
        grade_max=max(abs(np.diff(heights)))/(route.length/count)
        assert grade_max<(.13 if name=='sportDriveProof' else .40)
        print(f'{name}: {route.length:.1f} m, max grade {grade_max:.1%}, fixed-object clearance {collision.distance(route):.2f}m')

    # Source says nine risers; exact heights are authored, not surveyed.
    # This samples the supported stone profile and every approach on DMR.
    a=np.array([668.4523,1255.6344]);b=np.array([672.9123,1265.0006])
    t=(b-a)/np.linalg.norm(b-a);n=np.array([t[1],-t[0]])
    def cross(s,v):return grade(*(a+s*t+v*n))+.112
    maxima=[]
    for j in range(3):
        side=(j-1)*1.16
        profile=[cross(s,side)+.026 for s in np.linspace(4.96,9.14,10)]
        rise=-np.diff(profile)
        assert np.min(rise)>.020 and np.max(rise)<.18,rise
        maxima.append(float(np.max(rise)))
    print('stair: 9 risers, maximum',round(max(maxima)*100,1),'cm; source provides count, not tread dimensions')
    print('PASS: overlapping grade bytes are bit-identical; Sportovní is a dead end, foot-only steps, no false shortcut.')


if __name__=='__main__':check()
