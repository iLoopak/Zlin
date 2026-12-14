"""Read back the native resources and measure the old/new road and foot stitches."""
from pathlib import Path
from runpy import run_path
from math import hypot,ceil
import struct
import numpy as np
from shapely import LineString,Polygon,Point,box,union_all
from slunecna import PLAY,MASK,APRON,RES,LOTS,unpack
import re
root=RES.parents[2]
Tile=run_path(str(root/'Data/Survey/check-north.py'))['Tile']

def route(script,name):
    text=(root/'District/Assets/Scripts'/script).read_text()
    content=text.split('V[] '+name+'={',1)[1].split('};',1)[0].replace('f','')
    return [(float(x),float(z)) for x,z in re.findall(r'new\(\s*(-?[\d.]+),\s*(-?[\d.]+)\)',content)]

def check():
    slope,east,tail=(Tile(name) for name in ('Slope','Slunecna','SlunecnaRunout'))
    tail.coverage()
    def height(x,z):
        return (slope if x<668 else east if x<808 else tail).height((x,z))
    for a,b in ((slope,east),(east,tail)):
        j=(b.z0-a.z0)//4
        assert np.array_equal(a.terrain[j:j+len(b.terrain),-1],b.terrain[:,0]),(a.x1,b.x0)
    # Calculate cross-sections by the visible triangles, not by an idealized
    # axis or minimap texture. Treat adjacent on-grid intervals as one surface.
    for seam,z1,z2,lo,hi in ((668,964,1018,slope,east),(808,978,1035,east,tail)):
        for layer,label in enumerate(('road','footpath','parking')):
            bounds=(seam-.25,z1,seam+.25,z2)
            line=LineString(((seam,z1),(seam,z2)))
            def at(tile):
                near=box(*bounds)
                return union_all([g.intersection(near) for t in tile.layers[layer]
                       if max(t[:,0])>=bounds[0] and min(t[:,0])<=bounds[2]
                          and max(t[:,1])>=z1 and min(t[:,1])<=z2
                       for g in [Polygon(t)]])
            left,right=at(lo).intersection(line),at(hi).intersection(line)
            miss=left.symmetric_difference(right).length
            print(f'visible seam X={seam} {label}: {left.length:.3f}m / {right.length:.3f}m, unmatched {miss:.3f}m')
            assert miss<(.09 if label=='road' else .14),(seam,label,miss)

    b=(RES/'SlunecnaPlay.bytes').read_bytes()
    sig,x,z,w,h=struct.unpack_from('<4s4i',b)
    assert sig==b'ZP02' and (x,z)==MASK[:2]
    off=20+w*h
    chart=np.frombuffer(b,dtype='u1',offset=20,count=w*h).reshape(h,w)
    count=struct.unpack_from('<i',b,off)[0];off+=4
    assert count==3
    seen={}
    def pointList():
        nonlocal off
        n=struct.unpack_from('<i',b,off)[0];off+=4
        values=np.frombuffer(b,dtype='<f4',count=2*n,offset=off).reshape(-1,2).astype(float);off+=8*n
        return values
    for _ in range(count):
        k,top,n=struct.unpack_from('<ifi',b,off);off+=12
        g=Polygon(pointList());tris=[Polygon(t) for t in pointList().reshape(-1,3,2)]
        exact=union_all([g for t in (slope,east) for g in t.parcels.get(k,[])])
        assert g.is_valid and g.hausdorff_distance(exact)<.03
        assert abs(sum(t.area for t in tris)-g.area)<.015
        seen[k]=g
    assert set(seen)==set(LOTS) and off==len(b)
    blocks=union_all([g for t in (slope,east,tail) for key,records in t.parcels.items() if key not in (1220000556,1220000557) for g in records]
      +[box(x-.22,z-.22,x+.22,z+.22) for t in (slope,east) for x,z in t.trees]
      +[box(x-1,z-.305,x+1,z+.305) for t in (slope,east) for x,z in t.benches])
    def visible(t,layer,line):
        L,Z,R,Q=line.buffer(.8).bounds
        return union_all([Polygon(k) for k in t.layers[layer]
          if max(k[:,0])>=L and min(k[:,0])<=R and max(k[:,1])>=Z and min(k[:,1])<=Q])
    for name,file,layer,r in (
        ('slunecnaFoot','SlunecnaBlock.cs',1,.38),
        ('slunecnaDriveEast','SlunecnaProof.cs',0,1.04),
        ('slunecnaDriveWest','SlunecnaProof.cs',0,1.04)):
        line=LineString(route(file,name))
        both=union_all([visible(t,layer,line) for t in (slope,east)])
        # Sub-centimetre shared triangle rounding is not a gap across a road.
        assert both.buffer(.024).covers(line.buffer(r,cap_style='flat')),(name,line.difference(both.buffer(.024)).length)
        assert line.distance(blocks)>=r,(name,line.distance(blocks))
        samples=[line.interpolate(i/ceil(line.length/.20),normalized=True).coords[0] for i in range(ceil(line.length/.20)+1)]
        grade=np.array([height(*p) for p in samples])
        slopePct=100*max(abs(np.diff(grade)))/(line.length/(len(samples)-1))
        assert slopePct<(24 if layer==1 else 15),(name,slopePct)
        for X,Z in samples:
            if x+1<=X<=x+w*.5-1 and z+1<=Z<=z+h*.5-1:
                assert chart[int((Z-z)*2),int((X-x)*2)]==(54 if layer==1 else 137),(name,X,Z)
        print(f'{name}: {line.length:.1f}m, max slope {slopePct:.1f}%, clearance {line.distance(blocks):.2f}m')
    traffic=LineString(((747.3,986.4),(782.3,996.13),(831.1,1011.99),(875.3,1029.95),(910.8,1046.38)))
    road=union_all([visible(t,0,traffic) for t in (east,tail)])
    assert road.buffer(.024).covers(traffic.buffer(1.09,cap_style='flat'))
    assert traffic.coords[-1][0]-PLAY.bounds[2]>130
    print('PASS: shared packed terrain rows, unified footprints, painted map and actual surfaces; exterior trolley runout',round(traffic.length,1),'m')

if __name__=='__main__':check()
