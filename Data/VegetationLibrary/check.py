"""Decode the compiled local assets and verify dimensions/alpha and review scope."""
from argparse import ArgumentParser
import gzip
import json
from math import hypot
from pathlib import Path
from random import Random
from struct import Struct

from PIL import Image

from build import HEADER, INDICES, LOD, MESH, PLANS, RESOURCES, UV, cross, sub, digest

HERE=Path(__file__).resolve().parent
LIMIT={'tree':(5300,2250),'shrub':(900,475),'understory':(75,55),'root':(390,150)}
LENGTH=Struct('<I')
ALPHA=107                    # ParkCanopy material _Cutoff .42
PARTS=('FloraLeaves.png','FloraBark.jpg','FloraLocal.bytes')


def mesh(data):
    n,c=MESH.unpack_from(data)
    assert 8+n*UV.size+c*2==len(data) and n<65000 and c%3==0
    vv=list(UV.iter_unpack(data[8:8+n*UV.size]))
    ff=list(INDICES.iter_unpack(data[8+n*UV.size:]))
    return vv,ff


def read(directory):
    out={}
    with gzip.open(directory/'FloraLocal.bytes','rb') as f:
        ident,n=HEADER.unpack(f.read(HEADER.size))
        assert ident==b'ZV01' and n==len(PLANS)
        for _ in range(n):
            key=f.read(f.read(1)[0]).decode('ascii')
            assert key not in out
            out[key]={}
            for lod in LOD:
                length=LENGTH.unpack(f.read(LENGTH.size))[0]
                out[key][lod]=mesh(f.read(length))
        assert not f.read(1)
    assert set(out)==set(PLANS)
    return out


def alpha_probe(atlas,v,face):
    uv=[v[k][6:8] for k in face]
    tile=lambda p:(int(p[0]/65535*4),int(p[1]/65535*4))
    assert tile(uv[0])==tile(uv[1])==tile(uv[2])
    bits=[]
    for i in (.11,.26,.41,.56,.71,.86):
        for j in (.09,.24,.39,.54,.69,.84):
            if i+j>.97:continue
            u,w=(round((uv[0][q]*(1-i-j)+uv[1][q]*i+uv[2][q]*j)*1023/65535) for q in (0,1))
            opacity=atlas[u,1023-w]
            bits.append(opacity>=ALPHA)
    return sum(bits),len(bits)-sum(bits)


def validate(directory):
    phase=read(directory)
    atlas=Image.open(directory/'FloraLeaves.png').convert('RGBA')
    assert atlas.size==(1024,1024)
    alpha=atlas.getchannel('A').load()
    bark=Image.open(directory/'FloraBark.jpg')
    assert bark.size==(768,256) and bark.mode=='RGB'
    manifest=json.loads((directory/'FloraLocal.json').read_text())
    for name in PARTS:assert manifest['sha256'][name]==digest(directory/name)
    for name in ('ParkLeaves.png','ParkBark.jpg'):
        assert manifest['cc0_source_sha256'][name]==digest(RESOURCES/name)
    shade=(RESOURCES/'ParkCanopy.shader').read_text()
    assert ('Cull Off' in shade and 'clip(map.a-_Cutoff)' in shade and 'ParkShadowFrag' in shade
           and 'Coverage(i);' in shade and 'CommonVertex(i)' in shade)
    assert '_Cutoff("Leaf coverage",Range(0,1))=.42' in shade
    total=0
    for name,data in phase.items():
        family=PLANS[name][0]
        sizes={}
        extents={}
        for i,k in enumerate(LOD):
            v,fs=data[k];sizes[k]=len(fs)
            pos=[p[:3] for p in v]
            assert min(len(v),len(fs))>0 and len(fs)<=LIMIT[family][i]
            assert len({j for f in fs for j in f})==len(v)
            assert all(.969<(x*x+y*y+z*z)/127**2<1.032 for _,_,_,x,y,z,*_ in v)
            assert all(len(set(f))==3 and any(cross(sub(pos[f[1]],pos[f[0]]),sub(pos[f[2]],pos[f[0]]))) for f in fs)
            bounds=[[round(fn(p[d] for p in pos)/512,4) for d in range(3)] for fn in (min,max)]
            extents[k]=bounds
            assert manifest['assets'][name]['lod'][k]['bounds']==bounds
            assert manifest['assets'][name]['lod'][k]['triangles']==len(fs)
            mask=[p[-1]>0 for p in v]
            assert sum(mask)==manifest['assets'][name]['lod'][k]['foliage_vertices']
            mixed=[f for f in fs if any(mask[j] for j in f)]
            assert all(all(mask[j] for j in f) for f in mixed)
            if family=='root':
                assert not mixed
                assert bounds[1][1]<.29 and bounds[0][1]<-.069
                assert any(hypot(x,z)<.28*512 and y>=0 for x,y,z in pos)
                assert all(y<0 for x,y,z in pos if hypot(x,z)>1.445*512)
            else:
                assert mixed
                sample=Random(813).sample(mixed,min(380,len(mixed)))
                coverage=[alpha_probe(alpha,v,f) for f in sample]
                frac=sum(x for x,_ in coverage)/sum(x+y for x,y in coverage)
                assert (.095 if family=='understory' else .12)<frac<.79,(name,k,frac)
                if family=='tree':
                    ground=[j for j in range(len(v)) if mask[j]]
                    assert min(v[j][1]/512 for j in ground)>2.30,(name,k)
                print(f'{name:>18} {k} {len(fs):>4} tris, cutoff {frac:.1%} opaque in sampled cards')
            total+=len(fs)
        ratio=sizes['mid']/sizes['near']
        assert ratio<(.46 if family=='tree' else .78),(name,ratio)
        dif=max(abs(a-b) for A,B in zip(extents['near'],extents['mid']) for a,b in zip(A,B))
        assert dif<(.42 if family=='tree' else .155), (name,dif)
    print(f'{len(phase)} local variants incl. oak add-on, {total:,} tris across both LODs (not simultaneous), '
          'validated signed axes, normals, cutout coverage, stock shader and atlas hash')


def silhouettes(directory):
    a,b=(Image.open(directory/f'flora-{tag}-silhouette.png').convert('L') for tag in LOD)
    assert a.size==b.size==(1440,810)
    masks=[i.point(lambda y:255 if y<105 else 0) for i in (a,b)]
    for m in masks:
        x0,y0,x1,y1=m.getbbox()
        assert 50<x0<x1<1390 and 30<y0<y1<780, 'cropped studio silhouette'
    for name,l,r in [('lípa',0,460),('dub',460,995),('bříza',995,1440)]:
        near,mid=(m.crop((l,0,r,810)).histogram()[255] for m in masks)
        assert .74<mid/near<.95,(name,near,mid)
        print(f'{name}: same-camera mid silhouette covers {mid/near:.1%} of near dark pixel area')


if __name__=='__main__':
    args=ArgumentParser()
    args.add_argument('--in',type=Path,dest='directory',default=HERE/'exports')
    args.add_argument('--proof',type=Path)
    opt=args.parse_args()
    validate(opt.directory)
    if opt.proof:
        silhouettes(opt.proof)
