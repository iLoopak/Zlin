"""Checks the shipped mesh/grade and route clearance without Unity or Blender."""
from math import hypot, isfinite, sqrt
from pathlib import Path
import re
from struct import Struct

from build import COLUMN, BOARD, BIN, LAMP, COLUMN_FOOT, BOARD_FOOT, Centre, RESOURCES
from kit import HEADER, VERTEX, INDEX

ROOT=Path(__file__).resolve().parents[2]


def distance_to_segment(p,a,b):
    v=b[0]-a[0],b[1]-a[1]
    d=(p[0]-a[0],p[1]-a[1])
    size=v[0]*v[0]+v[1]*v[1]
    run=max(0,min(1,(d[0]*v[0]+d[1]*v[1])/size)) if size else 0
    return hypot(d[0]-run*v[0],d[1]-run*v[1])


def off_pavement(p,site):
    def possibly_near(a,b,c):
        return min(a[0],b[0],c[0])-6<=p[0]<=max(a[0],b[0],c[0])+6 and \
               min(a[1],b[1],c[1])-6<=p[1]<=max(a[1],b[1],c[1])+6
    def side(a,b):
        return (b[0]-a[0])*(p[1]-a[1])-(b[1]-a[1])*(p[0]-a[0])
    least=float('inf')
    for layer in site.ground[:3]: # existing road, sidewalk, parking
        for a,b,c in zip(layer[::3],layer[1::3],layer[2::3]):
            if not possibly_near(a,b,c):
                continue
            signs=side(a,b),side(b,c),side(c,a)
            if abs(sum(signs))<1e-10: # degenerate original triangle
                continue
            if min(signs)>=0 or max(signs)<=0:
                return 0
            least=min(least,*(distance_to_segment(p,k,l) for k,l in [(a,b),(b,c),(c,a)]))
    return least


def main():
    site=Centre()
    data=(RESOURCES/'MiruNotices.bytes').read_bytes()
    magic,n,count=HEADER.unpack_from(data)
    assert magic==b'ZCK1' and 28_000<=n<=34_000 and 29_000<=count<=35_000 and count%3==0
    vertex_end=HEADER.size+n*VERTEX.size
    assert len(data)==vertex_end+count*INDEX.size and len(data)<1_250_000
    rows=list(VERTEX.iter_unpack(data[HEADER.size:vertex_end]))
    ids=[u[0] for u in INDEX.iter_unpack(data[vertex_end:])]
    assert all(0<=idx<n for idx in ids)
    assert len(set(ids))==n, 'dead asset vertices'
    mass=[set(),set()]
    for idx,(x,y,z,nx,ny,nz,*rest) in enumerate(rows):
        assert all(isfinite(v) for v in (x,y,z,nx,ny,nz,*rest))
        assert .98<=sqrt(nx*nx+ny*ny+nz*nz)<=1.02, idx
        dist=hypot(x-COLUMN[0],z-COLUMN[1]),hypot(x-BOARD[0],z-BOARD[1])
        q=0 if dist[0]<dist[1] else 1
        mass[q].add(idx)
        if q==0:
            floor=site.grade(*COLUMN)+.09
            assert floor-.13<=y<=floor+2.78 and dist[q] <= (.572 if y>floor+2.60 else COLUMN_FOOT), idx
        else:
            floor=site.grade(*BOARD)+.10
            assert floor-.05<=y<=floor+.92 and dist[q]<=BOARD_FOOT, idx
    assert 4000<len(mass[1])<8000
    assert all(len(set(ids[i:i+3]))==3 for i in range(0,len(ids),3))
    assert all(0==sum(idx in mass[1] for idx in ids[i:i+3])%3 for i in range(0,len(ids),3))

    cs=(ROOT/'District'/'Assets'/'Scripts'/'MiruFurniture.cs').read_text()
    for name,p,r in [('Column',COLUMN,COLUMN_FOOT),('Board',BOARD,BOARD_FOOT),
                     ('Bin',BIN,.33),('Lamp',LAMP,.23)]:
        m=re.search(r'Miru'+name+r'=new\(([.0-9]+)f?,\s*([.0-9]+)f?\)',cs)
        assert m and tuple(map(float,m.groups()))==p,(name,p)
        if name in ('Column','Board'):
            match=re.search(r'Miru'+name+r'Radius=([.0-9]+)f',cs)
            assert match and float(match.group(1))==r
        assert site.surface(*p)==27, name
        offset=off_pavement(p,site)
        assert offset>=r+.55, (name,p,offset)
        print(f'{name:>6}: {offset:.3f} m to surveyed paved surface, {offset-r:.3f} m beyond guarded site radius')
    print(f'MÍRU OK: {n} vertices, {count//3} triangles, {len(data):,} bytes; four unchanged lawn pockets')


if __name__=='__main__':
    main()
