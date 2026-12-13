"""Measure the exact packaged S2 tile/road joins and the four control routes."""
from math import ceil
from runpy import run_path
import re
import struct
import numpy as np
from shapely import contains_xy
from okruzni import (RES, MASK, S2, S1, VISTA, FULL, RESTORE, WALL,
                     area_layers, box, Point, LineString, Polygon, union_all, unpack)
from check_okruzni_pitch import verify_pitch

ROOT=RES.parents[2]
Tile=run_path(str(ROOT/'Data/Survey/check-north.py'))['Tile']

def read_path(name):
    txt=(ROOT/'District/Assets/Scripts/OkruzniProof.cs').read_text()
    txt=txt.split('V[] '+name+'={',1)[1].split('};',1)[0].replace('f','')
    return LineString([(float(x),float(z)) for x,z in re.findall(
                    r'new\(\s*(-?[\d.]+),\s*(-?[\d.]+)\)',txt)])

def use_packed():
    data=(RES/'OkruzniPlay.bytes').read_bytes()
    sig,x,z,w,h=struct.unpack_from('<4s4i',data)
    assert sig==b'ZO01' and (x,z,x+w/2,z+h/2)==MASK
    off=20+w*h
    chart=np.frombuffer(data,dtype='u1',offset=20,count=w*h).reshape(h,w)
    count=struct.unpack_from('<i',data,off)[0];off+=4
    def points():
        nonlocal off
        n=struct.unpack_from('<i',data,off)[0];off+=4
        a=np.frombuffer(data,dtype='<f4',count=2*n,offset=off).reshape(-1,2).astype(float);off+=8*n
        return a
    welded={}
    for _ in range(count):
        i,y,f=struct.unpack_from('<ifi',data,off);off+=12
        g=Polygon(points())
        t=points().reshape(-1,3,2)
        assert i in RESTORE and i not in welded and 40<y<88 and 1<=f<=9 and g.is_valid
        passed=union_all([Polygon(x) for x in t])
        assert abs(sum(Polygon(x).area for x in t)-g.area)<.02
        assert passed.symmetric_difference(g).area<.009
        welded[i]=(g,y)
    field,wall,lamps,bins,racks,axis=(points() for _ in range(6))
    assert off==len(data) and set(welded)==set(RESTORE)
    return chart,welded,field,wall,lamps,bins,racks,axis

def main():
    west,apron,east=(Tile(n) for n in ('Slunecna','SlunecnaRunout','OkruzniVista'))
    w,a,v=(unpack(n) for n in ('Slunecna','SlunecnaRunout','OkruzniVista'))
    assert np.array_equal(east.terrain[:,0],west.terrain[(864-780)//4:(1168-780)//4+1,-1])
    assert np.array_equal(east.terrain[12:63,:30],apron.terrain)
    gArea=0
    for layer in east.layers:
        u=union_all([Polygon(t) for t in layer])
        assert u.difference(VISTA.buffer(.00002)).area<.002
        gArea+=u.area
    assert abs(gArea-VISTA.area)<.055,(gArea,VISTA.area)
    print(f'Notched vista exact {gArea:.1f} m²; no overlap with the S1 apron or changed terrain samples.')

    seams=(
        ('new skirt / west Z864–912',w,LineString(((808,864),(808,912)))),
        ('new skirt / west Z1112–1168',w,LineString(((808,1112),(808,1168)))),
        ('existing S1 / east X924',a,LineString(((924,912),(924,1112)))),
        ('existing S1 / south Z912',a,LineString(((808,912),(924,912)))),
        ('existing S1 / north Z1112',a,LineString(((808,1112),(924,1112)))),
    )
    for name,old,join in seams:
        c=join.buffer(.16,cap_style='flat')
        A,B=area_layers([old],c),area_layers([v],c)
        parts=[]
        for k,category in enumerate(('asphalt','footpath','parking')):
            d=A[k].intersection(join).symmetric_difference(B[k].intersection(join)).length
            parts.append(f'{category} {d:.3f}')
            assert d<.026,(name,category,d)
        print(name+': '+', '.join(parts)+' m unmatched.')

    chart,welded,field,wall,lamps,bins,racks,axis=use_packed()
    verify_pitch(field,west,apron,east)
    az=LineString(axis)
    whole=box(774,884,900,1082).union(S1)
    building=union_all([site[0] for site in welded.values()]+
        [plot[-1] for state in (w,a,v) for plot in state[2] if plot[0] not in RESTORE])
    blockers=building.union(Polygon(field).boundary.buffer(.082)).union(LineString(wall).buffer(.198))
    road,foot,park=area_layers((w,a,v),box(752,920,1068,1159))
    print('Welded survey parcels',len(welded),'and main court area',round(welded[RESTORE[0]][0].area,1),'m².')
    print('Playable area increment',round(whole.difference(S1).area),'m².')
    for name,lane in (
        ('okruzniSouthWalk',False),('okruzniNorthWalk',False),
        ('okruzniEastDrive',True),('okruzniWestDrive',True)):
        r=1.04 if lane else .34
        way=read_path(name)
        region=way.buffer(r,cap_style='flat')
        assert whole.covers(region)
        assert way.distance(blockers)>=r,(name,way.distance(blockers))
        combined=(road if lane else foot.union(road).union(park)).buffer(.018)
        assert combined.covers(region), (name,round(region.difference(combined).area,3))
        if not lane:
            # Consecutive metres spent on a mapped minor access spur are
            # fine, but no walking route is led across the through lanes.
            assert way.distance(az)>5
        samples=[way.interpolate(i/ceil(way.length/.25),normalized=True).coords[0]
                 for i in range(ceil(way.length/.25)+1)]
        grade=np.array([(west if x<808 else apron).height((x,z)) for x,z in samples])
        slopePct=100*max(abs(np.diff(grade)))/(way.length/(len(samples)-1))
        assert slopePct<20,(name,slopePct)
        for x,z in samples:
            if x<MASK[0]+1:continue # same pixels verified in S1
            color=chart[int((z-MASK[1])*2),int((x-MASK[0])*2)]
            assert color in ((137,) if lane else (54,137,56)),(name,color,x,z)
        print(f'{name}: {way.length:.1f}m, max slope {slopePct:.1f}%, clearance {way.distance(blockers):.2f}m')
    route=[(910.8,1046.38)]
    for i in range(5,len(axis)):
        dir=axis[min(i+1,len(axis)-1)]-axis[i-1]
        dir=dir/np.linalg.norm(dir)
        route.append(tuple(axis[i]+2.37*np.array((dir[1],-dir[0]))))
    tail=LineString(route)
    assert road.buffer(.020).covers(tail.buffer(1.09,cap_style='flat')),tail.difference(road)
    assert route[-1][0]-S2.bounds[2]>146
    print(f'Off-screen service extends {tail.length:.1f} m on exact carriageway, last X={route[-1][0]:.1f}.')
    print('PASS: identical old grade, five true sutures, T-intersections and two independent walks.')

if __name__=='__main__':main()
