"""Read the actual baked foot layer, not a second geometry export."""
import gzip
from itertools import pairwise
import json
from pathlib import Path
import struct
import numpy as np
from shapely import contains_xy, intersects_xy, linestrings, polygons, prepare, union_all
from shapely.geometry import LineString, Point, Polygon, box
from slunecna import RES, unpack

p=Path(__file__).with_name('forest-survey.json.gz')
relief,s,_=json.loads(gzip.decompress(p.read_bytes()))

def parts(v):
    return union_all([Polygon(x,h)for x,h in v])

with (RES/'VrsavaTrail.bytes').open('rb') as f:
    def read(q):
        return struct.Struct('<'+q).unpack(f.read(struct.calcsize('<'+q)))
    def coords():
        return np.frombuffer(f.read(read('i')[0]*8),'<f4').astype(float).reshape(-1,2)
    mark,*bd=read('4s4i')
    assert mark==b'ZF01' and bd==s['bounds']
    x0,z0,x1,z1=bd
    w,n=(x1-x0)//4+1,(z1-z0)//4+1
    g=np.frombuffer(f.read(w*n*4),'<f4').reshape(n,w)
    assert np.array_equal(g,np.array(relief,dtype='<f4'))
    legs=[]
    for _ in range(read('i')[0]):
        i,r=read('qf')
        pp=coords()
        legs.append((i,r,pp))
    bus=LineString(coords())
    closed=union_all([Polygon(coords())for _ in range(read('i')[0])])
    tiles,all_tri,tree,lot={},0,[],set()
    soup=[]
    creek=[];asphalt=[];landing={4:[],5:[]}
    for _ in range(read('i')[0]):
        x,z=read('2i')
        assert (x,z) not in tiles and x%64==0 and z%64==0
        tex=np.frombuffer(f.read(4096),'u1').reshape(64,64)
        layers=[]
        for i in range(8):
            m=coords().reshape(-1,3,2)
            assert np.all(m[:,:,0]>=x-.003) and np.all(m[:,:,0]<=x+64+.003)
            assert np.all(m[:,:,1]>=z-.003) and np.all(m[:,:,1]<=z+64+.003)
            cross = (m[:,1,0]-m[:,0,0])*(m[:,2,1]-m[:,0,1])-(m[:,1,1]-m[:,0,1])*(m[:,2,0]-m[:,0,0])
            assert (cross<.00025).all() # clockwise toward Unity sky, with tiny float slack
            nondeg=m[np.abs(cross)>.00002]
            layers.append(nondeg)
            if i==7:creek.extend(nondeg)
            if (x,z)==(1024,1152) and i in landing:landing[i].extend(nondeg)
            if i==6 and 2560<=x<=2660 and 1216<=z<=1280:asphalt.extend(nondeg)
            all_tri+=len(m)
        soup.extend(layers)
        for _ in range(read('i')[0]):
            tx,tz,h,k,seed,hit=read('3fifi')
            assert x<=tx<=x+64 and z<=tz<=z+64 and 3.6<h<16.4
            tree.append((tx,tz,h,hit))
        for _ in range(read('i')[0]):
            key,k,h,lv=read('qifi')
            r,ts=coords(),coords()
            assert len(ts)%3==0 and len(r)>=3 and 0<=k<=2 and 1<=lv<=15
            assert key not in lot,key
            lot.add(key)
        tiles[x,z]=tex
    assert f.read()==b''

assert len(legs)==len(s['axis'])==21
for (i,w0,p0),(j,a,b,pp) in zip(legs,s['axis']):
    assert i==j and np.allclose(p0,pp,rtol=0,atol=.0002)
for a,b in pairwise(legs):
    # Shared packed endpoint and same real OSM node, not merely touching buffers.
    m,j=a[0],b[0]
    spec={i:(n0,n1)for i,n0,n1,_ in s['axis']}
    assert spec[m][1]==spec[j][0]
    assert np.array_equal(a[-1][-1],b[-1][0])
path=LineString(np.concatenate([legs[0][-1],*[a[-1][1:]for a in legs[1:]]]))
woods=parts(s['woods'])
forest=LineString(np.concatenate([legs[-3][-1],legs[-2][-1][1:],legs[-1][-1][1:]]))
old=[unpack(n) for n in ('Slope','Slunecna','SlunecnaRunout','OkruzniVista')]
oldShapes=union_all([box(*p[0])for p in old])
# Absolute triangle area = intended apron, within packed-float rounding.
# Check every packed triangle's centroid vs. old coverage, then exact
# overlap of the two domains at the contact corridor.
ss=np.concatenate(soup)
centres=ss.mean(axis=1)
assert not contains_xy(oldShapes.buffer(-.002),centres[:,0],centres[:,1]).any()
area=np.abs((ss[:,1,0]-ss[:,0,0])*(ss[:,2,1]-ss[:,0,1])-(ss[:,1,1]-ss[:,0,1])*(ss[:,2,0]-ss[:,0,0])).sum()*.5
apron=parts(s['apron'])
assert abs(area-apron.area)<.65
assert path.difference(oldShapes.union(apron)).length<.001
assert closed.distance(path)>.75
assert woods.intersection(LineString(legs[-1][-1])).length>560
assert path.distance(Point(bus.coords[-1]))>120
# DIBAVOD 408280001000: 1116027703/1116027701 cross the road only below
# grade. Test the final serialized material triangles, not just tags.
blue=union_all(polygons(np.asarray(creek)))
dry=union_all(polygons(np.asarray(asphalt)))
for p0 in (Point(2628.638,1252.055),Point(2636.041,1249.029)):
    assert blue.distance(p0)>.49 and dry.covers(p0),p0
visible=Point(2604.210,1305.600) # open stream: OSM 81892627
assert blue.covers(visible)
print('Culvert PASS: both Horní Vršava IV crossings are dry road; open 81892627 remains.')
stredova = {kind:union_all(polygons(m)) for kind,m in landing.items()}
for p0 in (Point(1074.1,1164.384),Point(1074.615,1164.54),Point(1074.9,1163.7)):
    assert stredova[4].covers(p0) and not stredova[5].covers(p0),p0
for p0 in (Point(1073.4,1164.7),Point(1073.6,1164.5)):
    assert stredova[5].covers(p0) and not stredova[4].covers(p0),p0
assert stredova[4].covers(Point(1072.58,1162.29))
print('Středová PASS: terminal cap no longer paints asphalt over pavers; real crossing stays.')
assert set(lot).isdisjoint(i for tile in old for i,*_ in tile[2])
for (a,b,c,d),oldG,*_ in old:
    u,v,bb,tt=max(a,x0),min(c,x1),max(b,z0),min(d,z1)
    if u>v or bb>tt:continue
    for z in range(bb,tt+1,4):
        for x in range(u,v+1,4):
            assert g[(z-z0)//4,(x-x0)//4]==oldG[(z-b)//4,(x-a)//4],(x,z)

def height(x,z):
    for (a,b,c,d),h,*_ in reversed(old):
        if a<=x<=c and b<=z<=d:
            return inter(h,x,z,a,b)
    return inter(g,x,z,x0,z0)

def inter(ss,x,z,x0,z0):
    u,v=(x-x0)*.25,(z-z0)*.25
    i,j=min(int(u),ss.shape[1]-2),min(int(v),ss.shape[0]-2)
    u,v=u-i,v-j
    a,b=ss[j,i+1],ss[j+1,i]
    return ss[j,i]*(1-u-v)+a*u+b*v if u+v<=1 else ss[j+1,i+1]*(u+v-1)+a*(1-v)+b*(1-u)

def ink(x,z):
    a,b=int(x)//64*64,int(z)//64*64
    t=tiles.get((a,b))
    return t[int(z)-b,int(x)-a] if t is not None else 0
pp=[path.interpolate(d) for d in np.arange(0,path.length,.36)]
h=np.array([height(p.x,p.y) for p in pp])
slope=np.abs(np.diff(h))/.36
assert np.max(slope)<.33
yy=[height(*p) for p in list(forest.coords)]
assert yy[0]-yy[-1]>88.2
assert not any(path.distance(Point(x,z))<1.6 for x,z,*_ in tree)
# Main chart is 1 m/pixel, drawn from the actual surveyed ground so ends
# have an attached navigable indication rather than an orphan map icon.
ink_miss=[p for p in pp if p.x>902 and not ink(p.x,p.y)]
assert len(ink_miss)<4 and len(ink_miss)*.36<1.5
assert max(np.abs(np.diff([height(*p.coords[0])for p in [bus.interpolate(d) for d in np.arange(0,bus.length,.4)]])))<.158
print(f'{path.length:.1f} m foot, {forest.length:.1f} m ground/track; low {h.min()+227:.1f}, high {h.max()+227:.1f} m Bpv, '
      f'max {100*np.max(slope):.1f}%; forest drop {yy[0]-yy[-1]:.1f} m')
print(f'{area:.1f} m² new surface, {len(tiles)} tiles, {all_tri} ground tris, {len(tree)} crowns, {len(lot)} new shells')
print(f'Runout {bus.length:.1f}m, wrap {path.distance(Point(bus.coords[-1])):.1f}m from trail; chart missed {len(ink_miss)} sampled points')
print('PASS: shared OSM nodes, legacy DMR rows, no duplicated ground, closure/woods, chart, grade and legal seams')
