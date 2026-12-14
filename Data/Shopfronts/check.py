"""Read the six default ZCK1 meshes and optional Dlouhá 507 against shipping tiles."""
from math import hypot, isfinite
from pathlib import Path
import sys

from lot import Tile, Edge

sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'CornerKit'))
from kit import HEADER, VERTEX, INDEX, RESOURCES


def check(tile,way,edge,roof,a,b,name,triangle_budget):
    wall=Edge(tile,way,edge)
    for u,p in ((0,a),(wall.width,b)):
        x,z=wall.xy(u)
        assert hypot(x-p[0],z-p[1]) < .025, (name,p)
    assert abs(wall.top-roof) < .025
    raw=(RESOURCES/('Shop'+name+'.bytes')).read_bytes()
    sig,n,ix=HEADER.unpack_from(raw)
    end=HEADER.size+n*VERTEX.size
    assert sig==b'ZCK1' and end+INDEX.size*ix==len(raw) and ix%3==0
    assert 0<ix//3<=triangle_budget and 0<n<60000
    points=list(VERTEX.iter_unpack(raw[HEADER.size:end]))
    coords=[]
    for p in points:
        assert all(isfinite(q) for q in p)
        assert .999 < hypot(*p[3:6]) < 1.001 and p[9]<=18 and 0<=p[10]<=16
        assert hypot(*p[:3])<1000
        x,y,z=p[:3]
        u,v=wall.uv(x,z)
        h=y-tile.grade(x,z)
        coords.append((u,v,h))
        if name=='Drogerie':
            # Only edge zero. No apron, and no geometry over the retained windows.
            assert -.001<u<wall.width+.001 and -.736<v<.325 and -.6<y<2.971
            assert u>=-.001-.172*v  # angled party wall at the south end
            if y<2.38:
                assert v<.203
        elif name=='Orchard':
            # Includes the side and rear elevations, plus graded parking paint.
            assert -5.3<u<wall.width+1.4 and -70.3<v<24.0 and -1.7<h<8.9
            assert not (6.70<v<11.38), ('service aisle',p)
        else:
            assert -.004<u<wall.width+.004 and -1.35<v<(5.88 if name=='Gallery' else 3.32) and -2.02<h<6.56
            assert y<wall.top
    indices=[q for q, in INDEX.iter_unpack(raw[end:])]
    assert set(indices)==set(range(n))
    letters=[]
    for j in range(0,ix,3):
        tri=[points[k] for k in indices[j:j+3]]
        a,b,c=tri
        ax,ay,az=(b[k]-a[k] for k in range(3))
        bx,by,bz=(c[k]-a[k] for k in range(3))
        cross=(ay*bz-az*by, az*bx-ax*bz, ax*by-ay*bx)
        area=hypot(*cross)
        assert area>1e-10 and sum(i*k for i,k in zip(cross,a[3:6]))>.999*area,(name,j,tri)
        # Keep the street empty below a generous head height. The only other
        # geometry allowed here is grade-following horizontal paint or a mat.
        u,v,h=zip(*(coords[k] for k in indices[j:j+3]))
        if max(v)>.22:
            assert min(h)>2.38 or (max(h)<.21 and a[4]>.95),(name,j,u,v,h)
        if name=='Orchard' and a[6:9]==(255,240,204) and min(h)>3.6 and min(v)>.18:
            letters.extend(u)
        if name=='Drogerie' and min(v)>.32:
            assert a[6:9]==(255,239,209) and min(h)>2.49
            letters.extend(u)
    if name=='Orchard':
        assert max(letters)-min(letters)>18
    if name=='Drogerie':
        assert 2.7<max(letters)-min(letters)<3
    print(f'{name:10}: {way:8} {n:6} vertices {ix//3:6} triangles {len(raw):8} bytes')
    return len(raw)


def main():
    c,s=Tile('Centre'),Tile('Slope')
    assets=[
        (s,55729286,6,-6.4,(-52.247,651.058),(-45.069,683.195),'Orchard',20000),
        (c,33903920,0,14.7,(850.30,77.75),(846.07,70.31),'Bank',1540),
        (c,33903899,13,8.7,(604.04,182.86),(606.01,193.83),'Oven',3500),
        (c,55781162,4,13.7,(714.59,79.46),(724.5,75.26),'Remedy',2540),
        (s,55972887,4,-6.5,(-20.13,830.75),(-23.71,822.56),'Laundry',1650),
        (s,36987659,7,-5.6,(490.46,503.20),(516.91,652.82),'Gallery',8500),
    ]
    total=sum(check(*entry) for entry in assets)
    assert total<3_500_000
    optional=check(c,55819950,0,4.5,(876.776,62.876),(883.841,75.991),'Drogerie',2900)
    assert optional<250_000
    print(f'Shop checks PASS: 6 default kits, {total} bytes + {optional} optional')


if __name__=='__main__':
    main()
