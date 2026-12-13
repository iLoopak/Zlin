"""Independent acceptance check of the actual game assets. No Blender/Unity required."""
from pathlib import Path
from math import hypot
import re
from struct import unpack_from, iter_unpack

root=Path(__file__).resolve().parents[2]/'District/Assets'
fleet=(root/'Scripts/Fleet.cs').read_text()
stations=re.findall(r'new\("[^"]+",([^\)]*)\)',fleet.split('Body[] profiles={')[1].split('};')[0])

for style,name in [(0,'CityHatch'),(1,'CitySedan'),(4,'CityVan')]:
    raw=(root/'Resources'/(name+'.bytes')).read_bytes()
    signature,index,*table=unpack_from('<4sI8f8I',raw)
    assert signature==b'ZCV1' and index==style
    l,w,belt,height,_,_,_,cowl,rear,front,r,_=map(float,stations[style].replace('f','').split(','))
    assert all(abs(a-b)<1e-6 for a,b in zip(table,[w,l,rear,front,r,height,belt,cowl]))
    *ends,normalIndices,allIndices=table[8:]
    n=ends[-1]
    assert 0<ends[0]<ends[1]<ends[2]<ends[3]<ends[4]<=n<9000
    assert (ends[4]<n)==(normalIndices<allIndices)==(style==4)
    assert len(raw)==72+17*n+2*allIndices and len(raw)<220000
    assert 0<normalIndices<=allIndices<=27000 and normalIndices%3==allIndices%3==0
    vertices=list(iter_unpack('<6h5B',raw[72:72+17*n]))
    points=[(x/10000,y/10000,z/10000) for x,y,z,*_ in vertices]
    assert all(abs(x)<=w+.22 and abs(z)<=l+.056 and 0<=y<=height+.42 for x,y,z in points)
    assert all(abs(hypot(*v[3:6])/32767-1)<.001 for v in vertices)
    assert all(v[-2] in (0,12,19,20) for v in vertices)
    assert any(v[6:10]==(255,0,255,12) for v in vertices)
    assert all(v[-1]==0 for v in vertices[:ends[0]]+vertices[ends[4]:])
    for bank,(lo,hi) in enumerate(zip(ends[:4],ends[1:5])):
        side=1 if bank%2 else -1
        end=1 if bank<2 else -1
        assert all(x*side>0 and z*end>.72*l and y<belt for x,y,z in points[lo:hi])
        assert max(v[-1] for v in vertices[lo:hi])==round(64*(3.2 if end==1 else 3))
    # No panel intrudes into the original four tyre envelopes. A downturned
    # edge at the sill is only expected outside the swept radius.
    for axle in rear,front:
        for sign in (-1,1):
            gap=min(hypot(z-axle,y-r)-r for x,y,z in points if x*sign>=w-.193)
            assert .022<=gap<=.055,(name,axle,sign,gap)
    seen=set()
    for i,tri in enumerate(iter_unpack('<3H',raw[72+17*n:])):
        assert len(set(tri))==3
        assert all(0<=idx<ends[4] if i*3<normalIndices else ends[4]<=idx<n for idx in tri)
        seen.update(tri)
        a,b,c=(points[j] for j in tri)
        dx,dy,dz=(b[j]-a[j] for j in range(3))
        ex,ey,ez=(c[j]-a[j] for j in range(3))
        cross=(dy*ez-dz*ey,dz*ex-dx*ez,dx*ey-dy*ex)
        assert hypot(*cross)>1e-9,(name,i,'collapsed triangle')
        mean=[sum(vertices[j][k+3] for j in tri)/3/32767 for k in range(3)]
        assert sum(u*v for u,v in zip(cross,mean))>0,(name,i,'inverted winding')
    assert len(seen)==n
    print(f'{name}: {ends[4]}/{n} vertices, {normalIndices//3}/{allIndices//3} triangles, {len(raw)} bytes')
