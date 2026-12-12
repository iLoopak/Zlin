"""Check the shipped Blender asset, not the procedural source. Stdlib only."""
from math import hypot,isfinite
from pathlib import Path
from struct import iter_unpack,unpack_from

p=Path(__file__).resolve().parents[2]/'District/Assets/Resources/DepartmentReception.bytes'
b=p.read_bytes()
sig,n,k=unpack_from('<4sii',b)
assert sig==b'ZCK1' and 3<=n<11000 and 3<=k<15000 and k%3==0
assert len(b)==12+32*n+4*k and len(b)<400000
v=list(iter_unpack('<ffffffBBBBf',b[12:12+32*n]))
floor=[];display=[];finishes=set()
for a in v:
    x,y,z,nx,ny,nz,r,g,u,kind,glow=a
    assert all(map(isfinite,(x,y,z,nx,ny,nz,glow)))
    assert abs(hypot(nx,ny,nz)-1)<.001
    assert kind in (0,8,10,11) and 0<=glow<=1.2
    finishes.add(kind)
    if z<6:
        assert -10.99<x<-8.21 and 4.89<z<5.73 and .004<=y<.040
        floor.append(a)
    else:
        # EXACT blocked desk: x=-9.6±2.1, z=7.72±.745.
        assert -11.7<x<-7.5 and 6.975<z<8.465 and .003<y<1.6,(x,y,z)
        display.append(a)
assert {0,8,10}<=finishes and len(floor)>100 and len(display)>2500
assert any(a[-1]>=1 for a in display) and any(.16<a[-1]<.18 for a in floor)
seen=set()
for i,j,h in iter_unpack('<iii',b[12+32*n:]):
    assert 0<=min(i,j,h) and max(i,j,h)<n
    seen.update((i,j,h))
    a,c,d=(v[i] for i in (i,j,h))
    assert a[3:]==c[3:]==d[3:]
    x,y,z=(c[t]-a[t]for t in range(3));u,r,t=(d[t]-a[t]for t in range(3))
    normal=(y*t-z*r,z*u-x*t,x*r-y*u)
    area=hypot(*normal)
    assert area>1e-8 and sum(i*j for i,j in zip(normal,a[3:6]))/area>.998
    assert min(a[2],c[2],d[2])>=6 or max(a[2],c[2],d[2])<6
assert len(seen)==n
print(f'PASS: {n} vertices, {k//3} triangles, {len(b)} bytes, correct surfaces; all furniture inside unchanged desk collision; local inlay <40 mm')
