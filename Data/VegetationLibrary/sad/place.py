"""Place the existing lime family and shade plants in Sad Svobody, no asset lookup over the network."""
from argparse import ArgumentParser
import gzip, hashlib, json, math, struct, sys
from pathlib import Path
from shapely import union_all
from shapely.geometry import Polygon, Point, MultiPoint, LineString, box
HERE=Path(__file__).resolve().parent
SYS=HERE.parent
sys.path.insert(0,str(SYS))
from build import Plot, PLANS, tree
sys.path.insert(0,str(SYS.parent/'ParkArt'))
from survey import RES, Tile
sys.path.insert(0,str(SYS/'woodland'))
from bake_woodland import local_flora, UV, MESH, INDICES

PLAN=HERE/'plan.json'
RESOURCE=RES/'SadCatalog.bytes'
ROOT=RES/'Centre.bytes'
LODS=('near','mid')
R=math.pi/180
WIND=.18
WALK=((482,175.826),(500,178.668),(506.134,179.646),(509.851,177.609),
      (514.317,176.756),(530.109,176.052),(546.777,175.306))
sha=lambda p: hashlib.sha256(p.read_bytes()).hexdigest()

def anchors(tile,area):
    a=box(*area).buffer(10)
    ground=[]
    for layer in tile.surfaces:
        triangles=[]
        for i in range(0,len(layer),3):
            p=layer[i:i+3]
            if not (a.bounds[0]<=max(x for x,z in p) and a.bounds[2]>=min(x for x,z in p) and
                    a.bounds[1]<=max(z for x,z in p) and a.bounds[3]>=min(z for x,z in p)):continue
            t=Polygon(p)
            if t.is_valid and t.area>1e-10:triangles.append(t)
        ground.append(union_all(triangles))
    paved=union_all(ground[:3])
    hard=[Polygon(ring).buffer(0) for i,h,b,ring,t in tile.parcels if len(ring)>3 and Polygon(ring).bounds and
          a.intersects(Polygon(ring))]
    kerbs=[LineString((u,v)) for u,v in zip(tile.curbs[::2],tile.curbs[1::2]) if u!=v and a.intersects(LineString((u,v)))]
    return ground[-1],paved,union_all(hard),union_all(kerbs)

def local_wanted(root,profile,lod):
    # A stable socket-derived seed picks one individual. The generator's
    # local Random never runs in Unity and never alters the scene's RNG.
    x,z=root
    seed=((int(x)*73856093)^(int(z)*19349663)^PLANS['alejova-lipa'][2])&0xffffffff
    plot=Plot()
    custom={**profile, 'arms':{int(k):v for k,v in profile['arms'].items()}}
    tree(plot,'alejova-lipa',seed,lod=='near',lime_shape=custom)
    raw,info=plot.encoded()
    n,k=MESH.unpack_from(raw)
    offset=8+n*UV.size
    return (list(UV.iter_unpack(raw[8:offset])),list(INDICES.iter_unpack(raw[offset:]))),seed

def place(tile,geom,socket,p,scale,yaw,ground):
    x,z=p
    ox,oz=socket
    grade=tile.height(ox,oz)
    c,s=math.cos(yaw*R),math.sin(yaw*R)
    roots=[]
    for px,py,pz,nx,ny,nz,u,v,r,g,b,a in geom[0]:
        wx=x+(px*c+pz*s)*scale/512
        wz=z+(pz*c-px*s)*scale/512
        # The 10 cm render lift is added by Unity at the socket. Keep
        # stems vertical; simple soil-cover grass patches follow the slope.
        h=tile.height(wx,wz) if ground else grade
        wy=h+py*scale/512-(.100 if ground else .086)
        nx,nz=nx*c+nz*s,nz*c-nx*s
        l=math.hypot(nx,ny,nz)
        roots.append((round((wx-ox)*512),round((wy-grade)*512),round((wz-oz)*512),
                       round(nx*127/l),round(ny*127/l),round(nz*127/l),u,v,r,g,b,a))
    # The placement rotation is another quantization boundary. Drop tiny
    # collapsed tip triangles before writing or checking the final stream.
    def keep(face):
        a,b,c=(roots[j][:3] for j in face)
        x,y,z=(b[j]-a[j] for j in range(3));u,v,w=(c[j]-a[j] for j in range(3))
        return y*w-z*v or z*u-x*w or x*v-y*u
    faces=[f for f in geom[1] if keep(f)]
    used=sorted({i for f in faces for i in f})
    layout={a:i for i,a in enumerate(used)}
    return [roots[j] for j in used],[tuple(layout[j] for j in f) for f in faces]

def pack(rows,faces):
    return MESH.pack(len(rows),len(faces)*3)+b''.join(UV.pack(*v) for v in rows)+b''.join(INDICES.pack(*f) for f in faces)

def check_geometry(tile,p,mesh,grass,paved,hard,kerb,building_buffer,ground):
    origin,rows,tri=p,mesh[0],mesh[1]
    h0=tile.height(*origin)
    q=[(p[0]+x/512,h0+y/512+.10,p[1]+z/512,a) for x,y,z,*_,a in rows]
    low=[(x,z) for x,y,z,_ in q if y-tile.height(x,z)<2.36]
    shape=MultiPoint([(x,z) for x,y,z,_ in q]).convex_hull.buffer(WIND)
    safe_low=MultiPoint(low).convex_hull.buffer(WIND)
    assert grass.contains(safe_low),('not lawn',p,ground)
    margin=safe_low.distance(paved)
    assert margin>1.0 and safe_low.distance(hard)>1.0 and (kerb.is_empty or safe_low.distance(kerb)>1.2)
    assert (hard.is_empty or shape.distance(hard)>building_buffer)
    assert all(abs(v[0])<9720 and abs(v[2])<9720 for v in rows)
    # Check the emitted quantized arrays, not just unquantized source points.
    for a,b,c in tri:
        assert max(a,b,c)<len(q) and len({a,b,c})==3
        assert (rows[a][-1]!=0)==(rows[b][-1]!=0)==(rows[c][-1]!=0)
        A,B,C=[q[j][:3] for j in (a,b,c)]
        x,y,z=(B[j]-A[j] for j in range(3));u,v,w=(C[j]-A[j] for j in range(3))
        assert math.hypot(y*w-z*v,z*u-x*w,x*v-y*u)>1e-8,('collapsed face',p,ground)
    assert all(.9601<(nx*nx+ny*ny+nz*nz)/(127**2)<1.0399 for _,_,_,nx,ny,nz,*_ in rows)
    elev=[y-tile.height(x,z) for x,y,z,a in q]
    if ground:
        assert min(elev)<.008 and .14<max(elev)<.74
        assert all(not shape.intersects(Point(t).buffer(.38)) for t in tile.trees)
        assert all(not shape.intersects(Point(t).buffer(1.34)) for t in tile.benches)
        assert all(tile.surface(x,z)==27 for x,y,z,a in q)
    else:
        foliage=[d for d,v in zip(elev,q) if v[3]]
        assert min(foliage)>=2.38 and max(elev)<11.65
        assert min(elev)<-.071
        # The visible ground-line flare stays around the old .44m trunk square.
        assert max(math.hypot(x-p[0],z-p[1]) for (x,y,z,_),d in zip(q,elev) if d<.20)<.32
    return {'size':(round(shape.bounds[2]-shape.bounds[0],3),round(max(elev),3),round(shape.bounds[3]-shape.bounds[1],3)),
            'setback':round(margin,3),'canopy_path':round(shape.distance(paved),4),'cover_h':round(min(elev),3),
            'min_leaf':None if ground else round(min(foliage),3),'triangles':len(tri)}

def bake(output):
    plan=json.loads(PLAN.read_text())
    manifest=plan['resources'];exp=SYS/'exports'
    for k,path in [('Centre',ROOT),('FloraLocal',exp/'FloraLocal.bytes'),('FloraBark',exp/'FloraBark.jpg'),('FloraLeaves',exp/'FloraLeaves.png'),
                  ('FloraBark',RES/'VrsavaFloraBark.jpg'),('FloraLeaves',RES/'VrsavaFloraLeaves.png')]:
        assert sha(path)==manifest[k],f'{k} changed; require a new survey and verification'
    assets=local_flora(exp/'FloraLocal.bytes')
    tile=Tile()
    grass,paved,hard,kerbs=anchors(tile,plan['area'])
    # Calibrated to the same full 65.71 m path as the previous proof,
    # including the turn rather than just the drawn strip at the roots.
    walk=LineString(WALK);assert 65.70<walk.length<65.72
    for i in range(355):
        p=walk.interpolate(walk.length*i/354)
        assert tile.surface(p.x,p.y)==54
    prior= gzip.decompress((RES/'ParkGrove.bytes').read_bytes())
    marker,count=struct.unpack_from('<4sI',prior)
    assert marker==b'ZG01'
    existing=set(struct.iter_unpack('<2f',prior[8:8+8*count]))
    assert len(existing)==54
    # Real assembly imported by Unity: three true survey roots and two
    # mesh levels per socket, without modifying the source catalog.
    raw=b'ZSC1'+bytes.fromhex(manifest['Centre'])+bytes([len(plan['stock'])])
    total=[0,0]
    for p in plan['stock']:
        root=tuple(p['xz'])
        assert tile.trees.count(root)==1 and root not in existing and tile.surface(*root)==27
        raw+=struct.pack('<3f',*root,tile.height(*root))
        views=[]
        for k,lod in enumerate(LODS):
            source,seed=local_wanted(root,p['profile'],lod)
            whole=place(tile,source,root,root,1.,p['yaw'],False)
            details={'tree':check_geometry(tile,root,whole,grass,paved,hard,kerbs,.44,False)}
            points,faces=whole
            for name,x,z,scale,angle in p['ground']:
                np,nf=place(tile,assets[name][lod],root,(x,z),scale,angle,True)
                data=check_geometry(tile,root,(np,nf),grass,paved,hard,kerbs,.44,True)
                details.setdefault('ground',[]).append(data)
                offset=len(points);points+=np;faces.extend(tuple(idx+offset for idx in f) for f in nf)
            assert 0<len(points)<6600 and 0<len(faces)<(4350 if lod=='near' else 2100)
            raw+=pack(points,faces)
            total[k]+=len(faces)
            views.append(details)
        hs=[d['tree']['size'][1] for d in views]
        assert abs(hs[0]-hs[1])<.31
        print(root,seed,p['habit'],views,flush=True)
    assert total[0]<=12600 and total[1]<=6100
    payload=gzip.compress(raw,compresslevel=9,mtime=0)
    assert len(payload)<340000
    print('PASS',len(plan['stock']),'surveyed tree sockets; 5 companion plants; 0 added trees;',total,'triangle levels;',len(payload),'bytes')
    output.write_bytes(payload)

if __name__=='__main__':
    cli=ArgumentParser(description=__doc__)
    cli.add_argument('--out',type=Path,default=RESOURCE)
    bake(cli.parse_args().out)
