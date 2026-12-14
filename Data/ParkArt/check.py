"""Audit the exact cooked binary and the native proof walk against Centre.bytes."""
from hashlib import sha256
from pathlib import Path
import gzip
from math import hypot,ceil
from struct import Struct
import sys
import re
from survey import RES, Tile,ROOT
from bake import allowed,UV,sub,cross,dot

def cooked(t):
    path=RES/'ParkGrove.bytes'
    payload=path.read_bytes()
    with gzip.open(path,'rb') as f:
        def read(fmt):
            s=Struct('<'+fmt)
            return s.unpack(f.read(s.size))
        assert f.read(4)==b'ZG01'
        count,=read('i')
        roots=[read('2f') for _ in range(count)]
        assert len(roots)==len(set(roots)) and 40<=len(roots)<=60
        assert set(roots)=={p for p in t.trees if allowed(t,*p)}
        cells=set()
        verts,tris,num=0,0,read('i')[0]
        for j in range(num):
            x,z,nv,ni=read('4i')
            assert 13<=x<=19 and 1<=z<=3 and 0<nv<60000 and 0<ni<120000 and ni%3==0
            assert (x,z) not in cells
            cells.add((x,z))
            points=[]
            for px,py,pz,nx,ny,nz,u,v,r,g,b,mode in UV.iter_unpack(f.read(nv*UV.size)):
                assert max(abs(px),abs(pz))/512<=23 and abs(py)/512<=28
                normal=(nx/127,ny/127,nz/127)
                assert .98<hypot(*normal)<1.02,(normal,j)
                point=(x*32+16+px/512,py/512,z*32+16+pz/512)
                h=point[1]-t.height(point[0],point[2])
                if 1<=mode<127 and t.surface(point[0],point[2])!=27:
                    raise AssertionError(('plant entered paving',point,mode))
                if h<2.40 and t.surface(point[0],point[2])!=27:
                    raise AssertionError(('low tree over route',point,mode))
                points.append((point,normal,mode))
            indices=set()
            for a,b,c in Struct('<3H').iter_unpack(f.read(ni*2)):
                assert max(a,b,c)<nv and len({a,b,c})==3,(x,z,a,b,c)
                indices.update((a,b,c))
                A,B,C=(points[k][0] for k in (a,b,c))
                m=points[a][2]
                assert (points[b][2]==0)==(points[c][2]==0)==(m==0)
                V=cross(sub(B,A),sub(C,A))
                assert hypot(*V)>1e-8, (A,B,C)
                # branch rings use smooth normals; ignore near-tangent sharp joins
                if m!=0:assert abs(dot(V,points[a][1]))>.31*hypot(*V), (A,B,C)
            assert len(indices)==nv, (x,z,nv,len(indices))
            verts+=nv;tris+=ni//3
        assert f.read()==b''
    assert len(cells)<=20 and verts<175000 and tris<120000 and len(payload)<2100000
    print(len(roots),'surveyed roots,',len(cells),'32 m cells,',verts,'vertices,',tris,'tris,',len(payload),'bytes')
    print(sha256(payload).hexdigest())
    return roots


def walk(t):
    s=(ROOT/'District/Assets/Scripts/ParkProof.cs').read_text().split('static readonly V[] parkWalk={',1)[1].split('};',1)[0].replace('f','')
    route=[(float(x),float(z)) for x,z in re.findall(r'new\(([\d.]+),([\d.]+)\)',s)]
    len_m=0;min_gap=100
    for (x,z),(q,p) in zip(route,route[1:]):
        d=hypot(q-x,p-z);len_m+=d;steps=ceil(d/.20)
        for j in range(steps+1):
            X=x+(q-x)*j/steps;Z=z+(p-z)*j/steps
            assert t.surface(X,Z)==54,(X,Z,t.surface(X,Z))
            gap=min(hypot(X-u,Z-v) for u,v in t.trees)
            assert gap>.705,(X,Z,'tree',gap)
            min_gap=min(gap,min(hypot(X-u,Z-v) for u,v in t.benches))
    print(f'PASS: {len_m:.1f} m existing paved route, nearest trunk/seat centre {min_gap:.2f} m')

if __name__=='__main__':
    t=Tile()
    cooked(t);walk(t)
