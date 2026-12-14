"""Matched Blender interpretation of C# facades, survey and deployed fixture kits.

Requires the private C# dump, including a b.log from -centreEdgesCheck. Any geometry
not present in the capture is represented only by a blank original parcel envelope.
Not a Unity camera or a frame taken from Google/Mapy.
"""
import argparse
from pathlib import Path
from math import cos,sin,pi,tan,radians
from struct import iter_unpack,unpack_from
import sys
import bpy
from mathutils import Vector

sys.path.insert(0,str(Path(__file__).resolve().parent))
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'Shopfronts'))
from lot import Tile, RES
ROOT=Path(__file__).resolve().parents[2]
out=ROOT/'Build'/'EdgeStudy'/'Renders'
out.mkdir(parents=True,exist_ok=True)
parser=argparse.ArgumentParser()
parser.add_argument('--capture',type=Path,required=True,help='directory containing B-side C# primitive sweeps and b.log')
parser.add_argument('--draft',action='store_true')
parser.add_argument('--after-only',action='store_true',help='render B only for supplemental compositions')
parser.add_argument('views',nargs='*')
args=parser.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
book=Tile('Centre',True)
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
sc.render.engine='CYCLES'
sc.cycles.samples=5 if args.draft else 24
sc.cycles.max_bounces=4
sc.cycles.transparent_max_bounces=20
sc.cycles.use_denoising=False
sc.cycles.seed=1938
sc.view_settings.view_transform='AgX'
sc.view_settings.look='AgX - Medium High Contrast'
sc.view_settings.exposure=.14
sc.render.resolution_x=1120
sc.render.resolution_y=700
sc.render.resolution_percentage=70 if args.draft else 100
sc.render.image_settings.file_format='PNG'
sc.world=bpy.data.worlds.new('Centrum · povrch a mobiliář')
sc.world.use_nodes=True
sky=sc.world.node_tree.nodes.get('Background')
sky.inputs['Color'].default_value=(.691,.812,1.0,1)
sky.inputs['Strength'].default_value=.88
# A gradient only for the studio backdrop. The lighting stays the same on A/B.
tree=sc.world.node_tree;link=tree.links.new;node=tree.nodes.new
skyline=node('ShaderNodeBackground');ramp=node('ShaderNodeValToRGB')
coords=node('ShaderNodeTexCoord');split=node('ShaderNodeSeparateXYZ')
ramp.color_ramp.elements[0].color=(.764,.879,1.0,1)
ramp.color_ramp.elements[1].position=.72
ramp.color_ramp.elements[1].color=(.139,.377,.782,1)
link(coords.outputs['Generated'],split.inputs[0]);link(split.outputs['Z'],ramp.inputs[0])
link(ramp.outputs[0],skyline.inputs['Color'])
camera_ray=node('ShaderNodeLightPath');blend=node('ShaderNodeMixShader')
link(camera_ray.outputs['Is Camera Ray'],blend.inputs[0]);link(sky.outputs[0],blend.inputs[1])
link(skyline.outputs[0],blend.inputs[2])
link(blend.outputs[0],tree.nodes['World Output'].inputs['Surface'])
bpy.ops.object.light_add(type='SUN')
sun=bpy.context.object
sun.data.energy=2.38
sun.data.color=(1,.974,.907)
sun.data.angle=.079
sun.rotation_euler=Vector((.68,.64,-.83)).to_track_quat('-Z','Y').to_euler()
bpy.ops.object.camera_add()
sc.camera=cam=bpy.context.object
cam.data.sensor_fit='VERTICAL'
cam.data.clip_start=.075;cam.data.clip_end=170
cache={}

def material(ink):
    if ink in cache:return cache[ink]
    col,k,g=ink
    tint=tuple(((col>>sh&255)/255.)**2.2 for sh in (16,8,0))
    mat=bpy.data.materials.new(str(ink))
    cache[ink]=mat
    mat.use_nodes=True
    shader=mat.node_tree.nodes['Principled BSDF']
    shader.inputs['Base Color'].default_value=(*tint,1)
    shader.inputs['Roughness'].default_value=.34 if k in (5,8,13) else .83
    if k==8:shader.inputs['Metallic'].default_value=.23
    if k in (5,13):shader.inputs['Metallic'].default_value=.34
    if g>.2:
        shader.inputs['Emission Color'].default_value=(*tint,1)
        shader.inputs['Emission Strength'].default_value=g*.09
    if k==3 and col==0xb6aca8:
        # District/Dusk paving uses 60×40 cm stones on this part of the map.
        tree=mat.node_tree;link=tree.links.new;node=tree.nodes.new
        tc=node('ShaderNodeTexCoord');brick=node('ShaderNodeTexBrick')
        link(tc.outputs['Object'],brick.inputs['Vector']);link(brick.outputs['Color'],shader.inputs['Base Color'])
        brick.offset=0
        brick.inputs['Scale'].default_value=1
        brick.inputs['Brick Width'].default_value=.60
        brick.inputs['Row Height'].default_value=.40
        brick.inputs['Mortar Size'].default_value=.007
        brick.inputs['Color1'].default_value=(*tuple(x*.923 for x in tint),1)
        brick.inputs['Color2'].default_value=(*tuple(x*.827 for x in tint),1)
        brick.inputs['Mortar'].default_value=(.235,.20,.182,1)
    if k==2:
        tree=mat.node_tree;link=tree.links.new;node=tree.nodes.new
        tc=node('ShaderNodeTexCoord');axes=node('ShaderNodeSeparateXYZ')
        brick=node('ShaderNodeTexBrick');mix=node('ShaderNodeCombineXYZ');rot=node('ShaderNodeMath')
        rot.operation='ADD'
        link(tc.outputs['Object'],axes.inputs[0]);link(axes.outputs['X'],rot.inputs[0])
        link(axes.outputs['Y'],rot.inputs[1]);link(rot.outputs[0],mix.inputs['X']);link(axes.outputs['Z'],mix.inputs['Y'])
        link(mix.outputs[0],brick.inputs['Vector']);link(brick.outputs['Color'],shader.inputs['Base Color'])
        brick.inputs['Scale'].default_value=1
        brick.inputs['Brick Width'].default_value=.30
        brick.inputs['Row Height'].default_value=.084
        brick.inputs['Mortar Size'].default_value=.007
        brick.inputs['Color1'].default_value=(*tint,1)
        brick.inputs['Color2'].default_value=(*tuple(x*.89 for x in tint),1)
        brick.inputs['Mortar'].default_value=(.192,.143,.111,1)
    # Match the game shader’s single-sided meshes. This is diagnostic, not URP.
    tree=mat.node_tree;link=tree.links.new;node=tree.nodes.new
    geom=node('ShaderNodeNewGeometry');trans=node('ShaderNodeBsdfTransparent')
    mix=node('ShaderNodeMixShader')
    link(geom.outputs['Backfacing'],mix.inputs[0])
    link(shader.outputs[0],mix.inputs[1]);link(trans.outputs[0],mix.inputs[2])
    link(mix.outputs[0],tree.nodes['Material Output'].inputs['Surface'])
    return mat

def object_mesh(name,vertices,faces,keys):
    m=bpy.data.meshes.new(name)
    m.from_pydata(vertices,[],faces)
    m.update()
    obj=bpy.data.objects.new(name,m)
    sc.collection.objects.link(obj)
    used={}
    for p,key in zip(m.polygons,keys):
        if key not in used:
            used[key]=len(used);m.materials.append(material(key))
        p.material_index=used[key]
    return obj

def pos(x,h,z):return x,z,h
def pack(name,at=None):
    data=(RES/(name+'.bytes')).read_bytes()
    magic,n,c=unpack_from('<4sii',data)
    assert magic==b'ZCK1' and len(data)==12+n*32+4*c
    vs=list(iter_unpack('<6fBBBBf',data[12:12+32*n]))
    faces=[tri[::-1] for tri in iter_unpack('<3i',data[12+32*n:])]
    colors=[(r<<16|g<<8|b,k,f) for *_,r,g,b,k,f in vs]
    if at:
        px,ground,pz,yaw=at
        a=radians(yaw);C,S=cos(a),sin(a)
        points=[(px+x*C+z*S,pz-x*S+z*C,ground+h)for x,h,z,*_ in vs]
    else:
        points=[(x,z,h) for x,h,z,*_ in vs]
    return object_mesh(name,points,faces,[colors[f[0]] for f in faces])

def baseline(path):
    vertices,faces,keys=[],[],[]
    def add(pts,faces0,col,k=0,g=0):
        i=len(vertices)
        vertices.extend(pts);faces.extend(tuple(i+j for j in f) for f in faces0)
        keys.extend([(int(col),int(k),g)]*len(faces0))
    for line in path.read_text().splitlines():
        p=line.split()
        if p[0] in ('T','F'):
            n=3 if p[0]=='T' else 4
            add([pos(*map(float,p[1+3*j:4+3*j])) for j in range(n)],
                [tuple(reversed(range(n)))],*map(float,p[1+3*n:]))
        if p[0]=='B':
            x,y,z,w,h,d,col,k,g,angle,taper,shift=map(float,p[1:])
            a=radians(angle);C,S=cos(a),sin(a)
            points=[]
            for level in (0,1):
                for i,j in ((-.5,-.5),(.5,-.5),(.5,.5),(-.5,.5)):
                    u=w*i*(taper if level else 1);v=d*j*(taper if level else 1)+shift*level
                    points.append(pos(x+u*C+v*S,y+(level-.5)*h,z-u*S+v*C))
            add(points,((3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)),col,k,g)
        if p[0]=='O':
            x,y,z,rx,ry,rz,col,k,glow,*_=map(float,p[1:])
            n,rings=12,8
            pts=[]
            for i in range(rings+1):
                lat=(i/rings-.5)*pi
                for j in range(n):
                    lon=j/n*2*pi
                    pts.append((x+rx*cos(lat)*cos(lon),z+rz*cos(lat)*sin(lon),y+ry*sin(lat)))
            facets=[(i*n+j,i*n+(j+1)%n,(i+1)*n+(j+1)%n,(i+1)*n+j)for i in range(rings)for j in range(n)]
            add(pts,facets,col,k,glow)
        if p[0]=='R':
            a,b=Vector(pos(*map(float,p[1:4]))),Vector(pos(*map(float,p[4:7])))
            if (b-a).length<.001:continue
            r,col=map(float,p[7:9]);sides=int(float(p[10])) if len(p)>10 else 8
            ratio=float(p[11])if len(p)>11 else 1
            q=(b-a).to_track_quat('Z','Y')
            points=[tuple(P+q@Vector((scale*r*cos(k*2*pi/sides),scale*r*sin(k*2*pi/sides),0)))
                    for P,scale in ((a,1),(b,ratio)) for k in range(sides)]
            ring=[(i,(i+1)%sides,(i+1)%sides+sides,i+sides) for i in range(sides)]
            add(points,[*ring,tuple(range(sides,2*sides))],col)
    return object_mesh(path.stem,vertices,faces,keys)

faces_at={33903899:'ShopOven',33903920:'ShopBank',55781162:'ShopRemedy',55819950:'ShopDrogerie'}
rootmeshes={}
placed={}
cameras={}
source=args.capture.joinpath('b.log').read_text()
for line in source.splitlines():
    p=line.split()
    if p[:2]==['EDGE','frame']:
        cameras[p[2]]=tuple(map(float,p[3:]))
    elif p[:2]==['EDGE','placed']:
        _,_,site,kind,*values=p
        if kind=='EdgeBin':
            kit='EdgeBinSlate' if site=='banka' else 'EdgeBinPark'
        else:
            kit=kind
        placed.setdefault(site,[]).append((kit,tuple(map(float,values))))

def build_scene(site):
    key,own={
        'pecivo':(33903899,'ShopOven'),'banka':(33903920,'ShopBank'),
        'lekarna':(55781162,'ShopRemedy')
    }[site]
    X,Z=book.lots[key][2][0]
    near=lambda x,z:abs(x-X)<32 and abs(z-Z)<32
    result=[]
    colors=((0x494850,1),(0xb6aca8,3),(0x666677,1),(0x697341,9))
    for (col,k),layer in zip(colors,book.layers):
        vs=[]
        lo=.1
        for j in range(0,len(layer),3):
            if not any(near(*v) for v in layer[j:j+3]):continue
            local=list(layer[j:j+3])
            (x,z),(q,w),(y,h)=local
            if (q-x)*(h-z)-(w-z)*(y-x)<0:local=local[::-1]
            for x,z in local:vs.append(pos(x,book.grade(x,z)+lo,z))
        faces=[(j,j+1,j+2)for j in range(0,len(vs),3)]
        result.append(object_mesh('ČÚZK · terén',vs,faces,[(col,k,0)]*len(faces)))
    for k,(roof,levels,ring,tri) in book.lots.items():
        if not any(near(x,z)for x,z in ring) and k!=key:continue
        capture=args.capture/f'street-{k}.txt'
        if capture.is_file():
            result.append(baseline(capture))
            if k in faces_at: result.append(pack(faces_at[k]))
            continue
        vs=[];faces=[];keys=[]
        for i in range(0,len(tri),3):
            offset=len(vs)
            for x,z in tri[i:i+3]:vs.append(pos(x,roof,z))
            faces.append((offset,offset+2,offset+1));keys.append((0x686b63,4,0))
        for a,b in zip(ring,ring[1:]+ring[:1]):
            offset=len(vs)
            x0,z0=a;x1,z1=b
            vs.extend((pos(x0,book.grade(x0,z0)-.12,z0),pos(x1,book.grade(x1,z1)-.12,z1),pos(x1,roof,z1),pos(x0,roof,z0)))
            faces.append((offset,offset+3,offset+2,offset+1));keys.append((0x998e7e,3,0))
        result.append(object_mesh('Sousední půdorys',vs,faces,keys))
    return result,[pack(kit,at)for kit,at in placed.get(site,[])]

views=args.views or list(cameras)
for name in views:
    site=name.split('-')[0]
    if site not in rootmeshes:rootmeshes[site]=build_scene(site)
    x,h,z,u,v,w,fov=cameras[name]
    cam.location=pos(x,h,z)
    cam.rotation_euler=Vector((u-x,w-z,v-h)).to_track_quat('-Z','Y').to_euler()
    cam.data.lens=cam.data.sensor_height/(2*tan(radians(fov/2)))
    for k in (('B',) if args.after_only else ('A','B')):
        for n,(base,dressing) in rootmeshes.items():
            for o in base:o.hide_render=n!=site
            for o in dressing:o.hide_render=n!=site or k=='A'
        sc.render.filepath=str(out/f'{name}-{k}.png')
        bpy.ops.render.render(write_still=True)
