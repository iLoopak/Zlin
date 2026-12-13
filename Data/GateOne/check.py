"""Read back the committed ZCK1. Python 3 only; no Blender or Unity needed."""
from collections import Counter
from hashlib import sha256
from math import hypot, isfinite
from pathlib import Path
import sys

sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'CornerKit'))
from kit import HEADER, VERTEX, INDEX, RESOURCES, Site, STONE


def area(a,b,c):
    x,y,z=(b[i]-a[i] for i in range(3))
    u,v,w=(c[i]-a[i] for i in range(3))
    return y*w-z*v,z*u-x*w,x*v-y*u


def check():
    site=Site()
    raw=(RESOURCES/'GateOne.bytes').read_bytes()
    sig,n,ix=HEADER.unpack_from(raw)
    end=HEADER.size+n*VERTEX.size
    assert sig==b'ZCK1' and ix%3==0 and end+INDEX.size*ix==len(raw)
    assert 0<ix//3<=7000 and 0<n<=18000
    verts=list(VERTEX.iter_unpack(raw[HEADER.size:end]))
    for p in verts:
        assert all(isfinite(q) for q in p)
        assert .999 < hypot(*p[3:6]) < 1.001 and p[9]<=18 and 0<=p[10]<=16
        assert 183<p[0]<224.2 and -3.75<p[1]<4.58 and 50<p[2]<76.41,p
    indices=[q for q, in INDEX.iter_unpack(raw[end:])]
    assert set(indices)==set(range(n))

    # These are precisely the four lower-storey cases suppressed in Landmark.cs.
    bays=[]
    for key,roof,ring,_ in site.parcels:
        if key!=55729297: continue
        for a,b in zip(ring[-1:]+ring[:-1],ring):
            dx,dy=b[0]-a[0],b[1]-a[1]
            width=hypot(dx,dy)
            x,z=(a[0]+b[0])/2,(a[1]+b[1])/2
            if 4<width<5 and abs(dx/width)>.99 and abs(x-204.5)<6:
                bays.append((x,z,dx/width,dy/width,width/2))
    assert len(bays)==4
    supported=set()
    ids=Counter()
    seen=set()
    walk=0
    low=100
    for j in range(0,ix,3):
        tri=[verts[t] for t in indices[j:j+3]]
        a=tri[0]
        cross=area(*tri)
        magnitude=hypot(*cross)
        assert magnitude>1e-10 and sum(i*k for i,k in zip(cross,a[3:6]))>.999*magnitude,(j,tri)
        key=tuple(sorted(q[:3] for q in tri))
        assert key not in seen,('coincident triangles',j)
        seen.add(key)
        x,h,z=zip(*(q[:3] for q in tri))
        # The arch cutout in Dusk must also remove the complete replacement
        # structure: no floating strip across the gate when viewed overhead.
        if min(x)<206.88 and max(x)>202.12 and min(z)<77 and max(z)>59.15:
            clearance=[u-site.grade(t,v)-.1 for t,u,v in zip(x,h,z)]
            if max(clearance)>.07:
                assert min(clearance)>3.8,('blocked pedestrian route',j)
                assert min(h)>1.17 and min(x)>201.99 and max(x)<207.01 and min(z)>61 and max(z)<75,j
                low=min(low,*clearance)
            else:
                assert min(clearance)>-.001,('buried threshold',j)
                walk+=1
        if a[6:9]==(255,230,188):
            # South faces -Z, works side +Z. This also catches mirrored text.
            assert (a[5] if a[2]>68 else -a[5])>.94
            ids['north' if a[2]>68 else 'south']+=1
        for px,ph,pz in zip(x,h,z):
            rel=ph-site.grade(px,pz)
            if .26<rel<2.35:
                # Shallow furnishings only: none outside the depth of the
                # existing ground floor sill / line of service pipe feet.
                for k,(cx,cz,tx,tz,half) in enumerate(bays):
                    along=(px-cx)*tx+(pz-cz)*tz
                    out=-(px-cx)*tz+(pz-cz)*tx
                    if abs(along)<half+.14 and -.05<out<.309:
                        supported.add(k)
                        break
                else:
                    raise AssertionError(('fixture outside support',px,ph,pz))
        if a[9]==STONE and a[4]>.95 and a[1]-site.grade(a[0],a[2])<.20:
            # At the midpoint as well as the vertices: don't bridge either
            # diagonal of the 4 m terrain cells with a flat slab.
            offsets=[u-site.grade(t,v) for t,u,v in zip(x,h,z)]
            assert .105<min(offsets) and max(offsets)<.12,(j,offsets)
            assert max(offsets)-min(offsets)<.00001
            assert abs(sum(h)/3-site.grade(sum(x)/3,sum(z)/3)-sum(offsets)/3)<.00001
    assert supported==set(range(4)) and walk>100 and 3.8<low<4.4
    assert ids['north']>40 and ids['south']>ids['north']
    print(f'GateOne: {n} vertices, {ix//3} tris; {walk} ground faces in the clear 4.76 m route, '
          f'≥{low:.2f} m overhead at mesh vertices; four fitted bays; both signs. SHA-256 {sha256(raw).hexdigest()}')


if __name__=='__main__':check()
