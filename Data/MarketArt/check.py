"""Validate actual shipped assets with Python only. No Unity/Blender dependency."""
from math import hypot,isfinite
from struct import iter_unpack,unpack_from
from market import Centre,RESOURCES,ORIGIN,AXIS,PAVILION

def contains(ring,x,z):
    a,b=ring[-1]
    result=False
    for c,d in ring:
        if (b>z)!=(d>z) and x<a+(z-b)*(c-a)/(d-b):
            result=not result
        a,b=c,d
    return result

def check(site,name):
    f=(RESOURCES/(name+'.bytes')).read_bytes()
    magic,n,k=unpack_from('<4sii',f)
    assert magic==b'ZCK1' and 3<=n<21000 and k>=3 and k%3==0
    assert len(f)==12+32*n+4*k and len(f)<760000
    va=list(iter_unpack('<ffffffBBBBf',f[12:12+32*n]))
    seen=set()
    exposures=set()
    kinds=set()
    scale=hypot(*AXIS)
    cos,sin=(x/scale for x in AXIS)
    _,top,_,ring,_=next(p for p in site.parcels if p[0]==PAVILION)
    roof=max(top,max(site.grade(x,z)for x,z in ring)+2.55)
    for i,j,l in iter_unpack('<iii',f[12+32*n:]):
        assert 0<=min(i,j,l)<=max(i,j,l)<n
        a,b,c=va[i],va[j],va[l]
        for x,y,z,nx,ny,nz,r,g,u,kind,glow in (a,b,c):
            assert all(map(isfinite,(x,y,z,nx,ny,nz,glow)))
            assert hypot(x,y,z)<1000 and abs(hypot(nx,ny,nz)-1)<.001
            assert kind in (0,3,4,8,9,10,11) and 0<=glow<=1
            kinds.add(kind)
        assert a[3:]==b[3:]==c[3:]
        seen.update((i,j,l))
        d,e,g=(b[t]-a[t]for t in range(3))
        p,q,r=(c[t]-a[t]for t in range(3))
        cross=(e*r-g*q,g*p-d*r,d*q-e*p)
        area=hypot(*cross)
        assert area>1e-8 and sum(u*v for u,v in zip(cross,a[3:6]))/area>.998
        for x,y,z in (*(v[:3]for v in (a,b,c)),tuple(sum(v[t]for v in (a,b,c))/3 for t in range(3))):
            h=y-site.grade(x,z)
            if name=='MarketCanopy':
                px,pz=x-ORIGIN[0],z-ORIGIN[1]
                axis,off=px*cos+pz*sin,-px*sin+pz*cos
                assert abs(axis)<13.001 and abs(off)<1.081
                assert 2.82<h<3.27,(axis,off,h)
                if a[-1]>=.7: exposures.add(round(axis))
            if name=='MarketWalk':
                assert a[4]>.85 and .104<h<.154,(x,z,h)
                assert site.surface(x,z) not in (80,137),(x,z,site.surface(x,z))
            if name=='MarketRoofs':
                assert contains(ring,x,z) and roof+.052<y<roof+.186,(x,z,y)
    assert n==len(seen)
    if name=='MarketCanopy':assert {0,4,8,9,10}<=kinds and len(exposures)>=10
    print(name,n,'vertices,',k//3,'triangles,',len(f),'bytes, material IDs',sorted(kinds))

if __name__=='__main__':
    site=Centre()
    for name in ('MarketCanopy','MarketWalk','MarketRoofs'):check(site,name)
