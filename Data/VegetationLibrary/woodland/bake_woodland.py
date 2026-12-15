"""Install only the selected ZV01 shapes on two existing F1 tile anchors."""
from argparse import ArgumentParser
import gzip
from hashlib import sha256
import json
from math import cos, hypot, radians, sin, sqrt
from pathlib import Path
from struct import Struct

HERE=Path(__file__).resolve().parent
from f1_survey import CELL, Forest, RESOURCES, SOURCE, TRACK_ID

PLAN=HERE/'plan.json'
EXPORTS=HERE.parent/'exports'
HEADER=Struct('<4sB')
ANCHOR=Struct('<2i3fifif')
LOD=('near','mid')
MESH=Struct('<2i')
UV=Struct('<3h3b2H4B')
INDICES=Struct('<3H')
SIZE=Struct('<I')
RUN_BAKE='VrsavaFlora.bytes'
TEXTURES={'FloraBark.jpg':'VrsavaFloraBark.jpg','FloraLeaves.png':'VrsavaFloraLeaves.png'}
SETBACK=.80
PLANT_HEIGHT_LIMIT=.51
NEAREST_STEM=.85


def local_flora(path):
    out={}
    with gzip.open(path,'rb') as f:
        kind,count=Struct('<4sH').unpack(f.read(6))
        assert kind==b'ZV01' and count==10
        for _ in range(count):
            name=f.read(f.read(1)[0]).decode('ascii')
            assert name not in out
            out[name]={}
            for lod in LOD:
                data=f.read(SIZE.unpack(f.read(4))[0])
                n,k=MESH.unpack_from(data)
                tail=8+n*UV.size
                assert len(data)==tail+k*2 and k%3==0
                out[name][lod]=(list(UV.iter_unpack(data[8:tail])),list(INDICES.iter_unpack(data[tail:])))
        assert f.read(1)==b''
    return out


def pin(path):
    return sha256(path.read_bytes()).hexdigest()


def encode(row):
    x,y,z,nx,ny,nz,u,v,r,g,b,a=row
    modifier=sqrt(nx*nx+ny*ny+nz*nz)
    return tuple(round(t*512) for t in (x,y,z))+tuple(round(t/modifier*127) for t in (nx,ny,nz))+(u,v,r,g,b,a)


def is_stock(tile, root):
    return tuple(t for t in tile.trees if hypot(t.x-root[0],t.z-root[1])<.002)


def place(asset, geom, origin, scale, angle, local_root, floor_map, kind):
    """Align root and tufts to actual triangulated ground; keep trunks plumb."""
    grade, _=floor_map.height(origin)
    h0=floor_map.height(local_root)[0]
    c,s=cos(radians(angle)),sin(radians(angle))
    vertices,faces=geom
    xy=lambda x,z:(x*c+z*s,z*c-x*s)
    points=[]
    for x,y,z,nx,ny,nz,u,v,r,g,b,a in vertices:
        dx,dz=xy(x*scale/512,z*scale/512)
        n1,n3=xy(nx,nz)
        px,pz=origin[0]+dx,origin[1]+dz
        here,normal=floor_map.height((px,pz))
        if kind in ('roots','pocket'):
            # Grade only the soil-level pieces; normals follow the
            # local triangle's slope (inverse-transpose of vertical shear).
            n1-=normal[0]*ny;n3-=normal[1]*ny
            h=here+scale*y/512-(.018 if kind=='roots' else .021)
        else:
            h=grade+scale*y/512-(.065 if asset=='krajova-briza' else .05)
        if a:
            # Early summer forest, not bright lawn. Keep alpha/mode intact.
            r,g,b=round(r*.96),round(g*.985),round(b*.97)
        points.append((px-local_root[0],h-h0,pz-local_root[1],n1,ny,n3,u,v,r,g,b,a))
    return points,faces


def packed(rows, faces):
    return b''.join([MESH.pack(len(rows),len(faces)*3),
                     *(UV.pack(*q) for q in rows),
                     *(INDICES.pack(*f) for f in faces)])


def evaluate(floor_map,plan,assets):
    lo,hi=plan['station']
    assert hi-lo==36.0 and TRACK_ID in floor_map.legs and plan['trail']==TRACK_ID
    plan_width=floor_map.legs[TRACK_ID][0]
    assert abs(plan_width-7.6)<.00001
    out=[]
    for patch in plan['tiles']:
        cell=tuple(patch['cell'])
        tile=floor_map.tiles[cell]
        old,=is_stock(tile,patch['stock_root'])
        origin=(old.x,old.z)
        parts=[]
        _,station,_=floor_map.project(origin)
        base=floor_map.height(origin)[0]
        assert lo<=station<=hi and floor_map.ink(origin)==27 and not old.hit
        assert floor_map.edge(origin)<-5
        name,scale,rot=patch['tree']
        parts.append((name,origin,scale,rot,'tree'))
        if root_flare:=patch.get('root_flare'):
            parts.append((root_flare,origin,scale,rot,'roots'))
        for typ,s,n,sz,yaw in patch['pocket']:
            assert lo<=s<=hi and typ in ('lesni-kaprad','kulaty-podrost')
            p=floor_map.along(s,n)
            assert floor_map.tile(p)==tile and floor_map.ink(p)==27
            local_stems=[t for ti in floor_map.tiles.values()
                         if abs(ti.x-tile.x)<=CELL and abs(ti.z-tile.z)<=CELL for t in ti.trees]
            assert min(hypot(t.x-p[0],t.z-p[1]) for t in local_stems)>NEAREST_STEM
            parts.append((typ,p,sz,yaw,'pocket'))
        baked={}
        for lod in LOD:
            byte_rows,triangles=[],[]
            stats={}
            for asset,point,scale,yaw,kind in parts:
                vertices,faces=place(asset,assets[asset][lod],point,scale,yaw,origin,floor_map,kind)
                points=[encode(v) for v in vertices] # validate what Unity will actually receive
                assert len(vertices)==len(points) and 0<len(faces)
                offset=len(byte_rows)
                byte_rows.extend(points)
                triangles.extend(tuple(j+offset for j in face) for face in faces)
                world=[(old.x+x/512,base+y/512,old.z+z/512) for x,y,z,*_ in points]
                planar=[(x,z) for x,_,z in world]
                nearest=min(floor_map.project(p)[0] for p in planar)
                clearance=min(-floor_map.edge(p) for p in planar)
                coverage=[floor_map.project(p)[1] for p in planar]
                y0,y1=min(y for _,y,_ in world)-base,max(y for _,y,_ in world)-base
                assert y0>-.68 and y1<13.2 and clearance>SETBACK
                # Ties to the full 7.6m walkable apron, not only the drawn ruts.
                # Roots, low plants and even crowns are kept outside that apron.
                if kind in ('roots','pocket'):
                    gy=[y-floor_map.height((x,z))[0] for x,y,z in world]
                    assert max(gy)<PLANT_HEIGHT_LIMIT and min(gy)<-.01 and max(gy)>.11
                    for x,_,z in world:
                        # Extents and not just the anchoring point must stay in the
                        # same existing duff/soil, including wind padding for plants.
                        assert floor_map.ink((x,z)) in (27,50)
                        assert lo<=floor_map.project((x,z))[1]<=hi
                    if kind=='roots':
                        assert max(gy)<.30 and any(hypot(x-old.x,z-old.z)<.28 and
                                                  y>floor_map.height((x,z))[0] for x,y,z in world)
                        assert all(y-floor_map.height((x,z))[0]<0 for x,y,z in world if
                                   hypot(x-old.x,z-old.z)>1.445*scale)
                else:
                    # Only natural crown spread may read a little beyond the
                    # station segment; the below-canopy trunk stays on its root.
                    assert min(coverage)>lo-2 and max(coverage)<hi+3.00
                    assert abs(y1-old.height)<1.02 and y0<-.07
                    socket=[(x,y,z) for x,y,z in world if y<base+.28]
                    assert any(y<floor_map.height((x,z))[0] for x,y,z in socket)
                    signed=[y-floor_map.height((x,z))[0] for x,y,z in world]
                    assert any(not points[f[0]][-1] and min(signed[i] for i in f)<-.045 and
                               max(signed[i] for i in f)>.18 and min(hypot(world[i][0]-old.x,
                               world[i][2]-old.z) for i in f)<.70 for f in faces)
                stats.setdefault(kind,[]).append((len(faces),round(nearest,3),round(clearance,3),
                         [round(min(coverage),3),round(max(coverage),3)]))
            assert 0<len(byte_rows)<8100 and 0<len(triangles)<5550
            assert lod!='mid' or len(triangles)<2300
            assert all(-32768<=q<=32767 for row in byte_rows for q in row[:3])
            assert max(max(f) for f in triangles)<len(byte_rows)
            assert all(len(set(f))==3 for f in triangles)
            print(f'{cell} {lod}: {len(triangles)} tris / {len(byte_rows)} vertices, {stats}')
            baked[lod]=(byte_rows,triangles)
        out.append((tile,old,base,baked))
    assert len(out)==2 and len({t.x for t,_,_,_ in out})==1 and         max(t.z for t,_,_,_ in out)-min(t.z for t,_,_,_ in out)==CELL
    return out


def run(output, verify):
    plan=json.loads(PLAN.read_text())
    assert pin(SOURCE)==plan['trail_sha256'], 'F1 changed. Re-survey the two specific sockets.'
    out=evaluate(Forest(),plan,local_flora(EXPORTS/'FloraLocal.bytes'))
    data=[HEADER.pack(b'ZW01',len(out))]
    for tile,tree,grade,lods in out:
        data.append(ANCHOR.pack(tile.x,tile.z,tree.x,tree.z,tree.height,tree.kind,tree.seed,tree.hit,grade))
        for lod in LOD:
            data.append(packed(*lods[lod]))
    generated={RUN_BAKE:gzip.compress(b''.join(data),compresslevel=9,mtime=0)}
    generated.update({dest:(EXPORTS/name).read_bytes() for name,dest in TEXTURES.items()})
    for n,contents in generated.items():
        dest=output/n
        if verify:
            assert dest.read_bytes()==contents, f'Runtime {n} differs from regenerated asset.'
        else:
            dest.write_bytes(contents)
        print(f'{n}: {len(contents)} bytes, SHA-256 {sha256(contents).hexdigest()}')
    return out


if __name__=='__main__':
    args=ArgumentParser(description=__doc__)
    args.add_argument('--out',type=Path,default=RESOURCES)
    args.add_argument('--verify',action='store_true')
    a=args.parse_args()
    run(a.out,a.verify)
