"""Read the actual Castle canopy bytes used by Unity, not the baker's buffers."""
import gzip
import struct
from collections import Counter
import numpy as np
from castle_canopy import PACK, ROOTS, Tile, allowed

TYP=np.dtype([('pos','<i2',(3,)),('normal','i1',(3,)),('uv','<u2',(2,)),('tint','u1',(4,))])

def parts(path=PACK):
    raw=gzip.decompress(path.read_bytes())
    cursor=0
    def read(fmt):
        nonlocal cursor
        codec=struct.Struct('<'+fmt)
        out=codec.unpack_from(raw,cursor)
        cursor+=codec.size
        return out
    mark,n=read('4si')
    assert mark==b'ZK01' and n==9
    roots=[read('2f') for _ in range(n)]
    cells={}
    for _ in range(read('i')[0]):
        pt=read('2i')
        assert pt in ((15,5),(16,5)) and pt not in cells
        content=[]
        for _lod in range(2):
            nv,ni=read('2i')
            assert 0<nv<35501 and ni>0 and ni%3==0
            v=np.frombuffer(raw,TYP,nv,cursor)
            cursor+=nv*TYP.itemsize
            f=np.frombuffer(raw,'<u2',ni,cursor).reshape(-1,3)
            cursor+=2*ni
            assert np.max(f)<nv
            content.append((v,f))
        cells[pt]=content
    assert cursor==len(raw) and len(cells)==2
    return roots,cells

def check():
    roots,cells=parts()
    actual=Tile()
    assert roots==[r[:2]for r in ROOTS] and set(roots)<=set(actual.trees)
    assert all(not allowed(actual,x,z) and actual.surface(x,z)==27 for x,z in roots)
    counts=Counter(r[2] for r in ROOTS)
    assert counts=={'spreading':5,'upright':4}
    tallies=np.zeros((2,2),dtype='int')
    min_leaf=999.
    low_r=0.
    furthest_lod_change=0.
    for (a,b),levels in cells.items():
        extents=[]
        selected=[(x,z) for x,z in roots if int(x/32)==a and int(z/32)==b]
        for j,(v,f) in enumerate(levels):
            d=v['pos'].astype(float)/512.
            n=v['normal'].astype(float)/127.
            normal=np.einsum('ij,ij->i',n,n)
            assert all(.96001<=s<=1.03999 for s in normal)
            assert np.all(np.abs(d[:,[0,2]])<23)
            assert d[:,1].min()>-9.49 and d[:,1].max()<5.99
            tri=d[f]
            assert np.min(np.linalg.norm(np.cross(tri[:,1]-tri[:,0],tri[:,2]-tri[:,0]),axis=1))>0.
            indices=np.unique(f)
            p=d[indices]+np.array([a*32+16,0,b*32+16])
            colors=v['tint'][indices]
            wood,leaves=p[colors[:,3]==0],p[colors[:,3]>0]
            assert len(wood)>2150 and len(leaves)>2900
            assert set(colors[:,3])-{0,132,180,228}==set()
            for x,z in selected:
                grade=actual.height(x,z)
                dist=np.linalg.norm(wood[:,[0,2]]-np.array([x,z]),axis=1)
                inside=wood[dist<=.41]
                signed=inside[:,1]-grade
                assert len(inside)>68 and abs(signed.min()+.11)<.009
                lows=dist[(dist<.80)&(wood[:,1]<grade+.21)]
                assert len(lows)>=8 and max(lows)<.321, (j,x,z,len(lows),max(lows))
                low_r=max(low_r,max(lows))
            floor=lambda x,z: actual.height(x,z)
            min_leaf=min(min_leaf,float(min(y-floor(x,z)for x,y,z in leaves)))
            extents.append(np.asarray((d.min(axis=0),d.max(axis=0))))
            tallies[j]+=(len(f),len(v))
        furthest_lod_change=max(furthest_lod_change,float(np.max(np.abs(extents[1]-extents[0]))))
    assert min_leaf>=2.55 and furthest_lod_change<.22, (min_leaf,furthest_lod_change)
    assert 35000<=tallies[0,0]<=43500 and tallies[0,1]<52500
    assert 11500<=tallies[1,0]<=14500 and tallies[1,1]<19000
    print(f'9 exact pre-existing roots, same survey and lawn zones; near {tuple(map(int,tallies[0]))}, mid {tuple(map(int,tallies[1]))} [tris,verts].')
    print(f'Lowest leaf above local grade {min_leaf:.3f}m. Low trunk reach ≤{low_r:.3f}m; near/mid extents differ ≤{furthest_lod_change:.3f}m.')
    print('PASS: boundaries, UV/wind classes, no degenerate triangles, root ends touch DMR, no additional trees.')

if __name__=='__main__':check()
