"""Read back the committed meshes; no Unity or Blender installation required."""
from hashlib import sha256
from math import hypot, isfinite
from pathlib import Path
import sys

sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'CornerKit'))
from kit import HEADER,VERTEX,INDEX,RESOURCES


def check(name,lim,box):
    raw=(RESOURCES/(name+'.bytes')).read_bytes()
    sig,n,ix=HEADER.unpack_from(raw)
    end=HEADER.size+n*VERTEX.size
    assert sig==b'ZCK1' and end+INDEX.size*ix==len(raw) and ix%3==0
    assert 0<ix//3<=lim and 0<n<=3*lim
    v=list(VERTEX.iter_unpack(raw[HEADER.size:end]))
    for p in v:
        assert all(isfinite(q) for q in p)
        assert .999 < hypot(*p[3:6]) < 1.001 and p[9]<=18 and 0<=p[10]<=16
        assert all(l<=c<=r for c,(l,r) in zip(p[:3],box)),p
    indices=[q for q, in INDEX.iter_unpack(raw[end:])]
    assert set(indices)==set(range(n))
    letters=[]
    for j in range(0,ix,3):
        tri=[v[k] for k in indices[j:j+3]]
        a,b,c=tri
        ax,ay,az=(b[k]-a[k] for k in range(3))
        bx,by,bz=(c[k]-a[k] for k in range(3))
        cross=(ay*bz-az*by, az*bx-ax*bz, ax*by-ay*bx)
        area=hypot(*cross)
        assert area>1e-10 and sum(i*k for i,k in zip(cross,a[3:6]))>.999*area,(j,tri)
        if name=='RanniStreet':
            # Solid doorway is 1.82 m wide. Only the low mat can cross the opening.
            x,h,z=zip(*(p[:3] for p in tri))
            overlaps=min(x)<11.91 and max(x)>10.09 and max(z)>-10.08 and min(z)<-7.37
            if overlaps:
                assert max(h)<.2 or min(h)>2.6,tri
            if a[6:9]==(255,230,188):
                assert a[5]>.87 and a[4]>.39 # blade faces the street and tilts up
                letters.extend(x)
    if name=='RanniStreet':
        assert 1.55<max(letters)-min(letters)<2.33
    print(name,n,'vertices',ix//3,'triangles',sha256(raw).hexdigest())


if __name__=='__main__':
    check('RanniStreet',9100,((5.68,24.53),(.01,5.26),(-17.54,-7.65)))
    check('RanniCrown',4500,((7.84,23.16),(3.34,6.70),(-18.06,-8.48)))
