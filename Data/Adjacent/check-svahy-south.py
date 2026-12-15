"""Audit S1 south against runtime meshes, not a conceptual map drawing."""
from pathlib import Path
from runpy import run_path
import re
import struct
import numpy as np
from shapely import contains_xy, union_all
from slunecna import RES, SOURCE, LineString, Point, Polygon, box, read, unpack
from okruzni import area_layers
from svahy_south import BEFORE, OPEN, DELTA, HOUSES, MASK, OUTPUT, bake_south

ROOT=RES.parents[2]
Tile=run_path(str(ROOT/'Data/Survey/check-north.py'))['Tile']


def read_overlay():
    data=OUTPUT.read_bytes()
    assert data==bake_south()
    header=struct.unpack_from('<4s4i',data)
    assert header==(b'ZS01',644,782,312,248)
    _,_,_,w,h=header
    chart=np.frombuffer(data,dtype='u1',count=w*h,offset=20).reshape(h,w)
    pos=20+w*h
    assert struct.unpack_from('<i',data,pos)==(len(HOUSES),)
    pos+=4
    _,ways,_=read(SOURCE)
    def points():
        nonlocal pos
        n,=struct.unpack_from('<i',data,pos)
        pos+=4
        result=np.frombuffer(data,dtype='<f4',count=2*n,offset=pos).reshape(-1,2).astype(float)
        pos+=n*8
        return result
    for i,expected in enumerate(HOUSES):
        key,height,levels=struct.unpack_from('<ifi',data,pos)
        pos+=12
        assert key==expected and levels==(1 if i==0 else 5) and 27<height<59
        ring=Polygon(points())
        roof=[Polygon(q) for q in points().reshape(-1,3,2)]
        assert ring.is_valid and not ring.exterior.is_ccw
        assert ring.hausdorff_distance(Polygon(ways[key][1]))<.0001
        assert all(not q.exterior.is_ccw and q.area>0 for q in roof)
        assert abs(ring.area-sum(q.area for q in roof))<.001
        assert ring.symmetric_difference(union_all(roof)).area<.001
    assert pos==len(data)
    return chart


def chart_at(slope,overlay):
    # Reconstruct the load order in GrowSurvey/FinishSlunecna/FinishOkruzni.
    x0,z0,x1,z1=(620,778,812,938)
    red=np.zeros(((z1-z0)*2,(x1-x0)*2),dtype='u1')
    def stamp(x,z,a):
        u,v=(x-x0)*2,(z-z0)*2
        w,h=min(red.shape[1],u+a.shape[1]),min(red.shape[0],v+a.shape[0])
        red[max(0,v):h,max(0,u):w]=a[max(0,-v):h-v,max(0,-u):w-u]
    stamp(*slope.offset,slope.chart)
    for name in ('SlunecnaPlay','OkruzniPlay'):
        raw=(RES/(name+'.bytes')).read_bytes()
        x,z,w,h=struct.unpack_from('<4i',raw,4)
        stamp(x,z,np.frombuffer(raw,dtype='u1',count=w*h,offset=20).reshape(h,w))
    before=red.copy()
    update=np.zeros_like(red)
    u,v=(MASK[0]-x0)*2,(MASK[1]-z0)*2
    update[v:v+overlay.shape[0],u:u+overlay.shape[1]]=overlay
    red[update!=0]=update[update!=0]
    zz,xx=np.mgrid[z0:z1:.5,x0:x1:.5]
    assert DELTA.area==17760 and DELTA.bounds==(646,784,798,904)
    assert not np.any((red!=before)&~contains_xy(DELTA.buffer(.76,join_style='mitre'),xx,zz))
    assert not np.any(np.isin(red,[0,16,213])&contains_xy(BEFORE.union(OPEN).buffer(-1.1),xx,zz))
    assert not np.any(np.isin(red,[27,54,56,80,137])&~contains_xy(BEFORE.union(OPEN).buffer(.01),xx,zz))
    return lambda x,z:red[int((z-z0)*2),int((x-x0)*2)]


def check():
    slope,east=Tile('Slope'),Tile('Slunecna')
    chart=chart_at(slope,read_overlay())
    j=(east.z0-slope.z0)//4
    assert np.array_equal(slope.terrain[j:j+len(east.terrain),-1],east.terrain[:,0])
    tiles=[unpack(k) for k in ('Slope','Slunecna')]
    seam=LineString([(668,784),(668,904)])
    layers=[area_layers([t],seam.buffer(.25)) for t in tiles]
    for label,a,b in zip(('road','walk','parking'),*layers):
        l,r=a.intersection(seam),b.intersection(seam)
        assert l.length>{'road':14.62,'walk':5.39,'parking':1.84}[label]
        assert l.symmetric_difference(r).length<.001
        print(f'{label} at X=668: {l.length:.3f} m on both sides, <1 mm difference')
    visible=area_layers(tiles,box(620,779,810,936))
    for t in (slope,east):
        assert np.isfinite(t.terrain).all()
    fixed=union_all([p for t in tiles for _,_,_,p in t[2]]+
                    [Point(x,z).buffer(.32) for t in tiles for x,z in t[5]]+
                    [box(x-1,z-.34,x+1,z+.34) for t in tiles for x,z in t[6]])
    # Both closed side doors sit on the modelled footway, not the lawn.
    _,ways,_=read(SOURCE)
    branch=LineString(ways[58902861][1])
    assert visible[1].covers(branch.buffer(.38,cap_style='flat')) and branch.distance(fixed)>.38
    for key,landing in [(55976042,branch.coords[-1]),(55976043,branch.coords[0])]:
        ring=Polygon(ways[key][1]).exterior.coords
        portals=[]
        for a,b in zip(ring,ring[1:]):
            edge=LineString([a,b])
            if edge.length<2.8:continue
            n=max(1,round(edge.length/3.58))
            for j in range(n):
                at=edge.interpolate((j+.5)/n,normalized=True)
                if at.distance(Point(landing))<1.85:portals.append(at)
        assert len(portals)==1 and portals[0].distance(visible[1])<.20
        print(f'{key}: one closed entrance at 58902861, threshold reaches footway')
    proof=(ROOT/'District/Assets/Scripts/SvahySouthProof.cs').read_text()
    for name,drive in [('southLower',True),('southUpper',True),('southWalk',False),
                       ('southLanding',False),('southSteps',False)]:
        raw=proof.split('V[] '+name+'={',1)[1].split('};',1)[0].replace('f','')
        line=LineString([(float(x),float(z)) for x,z in re.findall(r'new\(([\d.]+),([\d.]+)\)',raw)])
        radius=1.04 if drive else .38
        assert line.distance(fixed)>radius
        assert visible[0 if drive else 1].buffer(.025).covers(line.buffer(radius,cap_style='flat')),name
        samples=[line.interpolate(s).coords[0] for s in np.linspace(0,line.length,int(line.length/.15)+2)]
        bad=[(x,z) for x,z in samples if chart(x,z)!=(137 if drive else 54)]
        assert not bad,(name,bad[:4])
        heights=[(slope if x<=668 else east).height((x,z)) for x,z in samples]
        grade=max(abs(np.diff(heights)))*(len(samples)-1)/line.length
        # The two surveyed stair landings are deliberately steeper than roads.
        assert grade<(.11 if drive else .43)
        print(f'{name}: {line.length:.1f} m, max grade {grade:.1%}, centreline clearance {line.distance(fixed):.2f} m')
    print('PASS: 17,760 m² interior infill; no added ground mesh or false map connection.')


if __name__=='__main__':check()
