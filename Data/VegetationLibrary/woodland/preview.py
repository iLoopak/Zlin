"""Blender A/B of the exact F1 ground and installed meshes; not Unity shading."""
from argparse import ArgumentParser
import gzip
from math import cos, floor, hypot, pi, radians, sin
from pathlib import Path
from random import Random
import sys
import bpy
from mathutils import Vector
sys.path.insert(0,str(Path(__file__).resolve().parent))

from f1_survey import Forest, RESOURCES
from bake_woodland import ANCHOR, HEADER, INDICES, LOD, MESH, RUN_BAKE, UV
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from showcase import camera, from_bake, paint_material


f=Forest()
WORLD=(2164.,1524.,114.)
PATCHES=[(2165.6779785,1542.1309814),(2158.4279785,1497.5059814)]


def lifted(p,height=0.):
    return p[0],p[1],f.height(p)[0]+.10+height


def point(pos):
    return tuple(a-b for a,b in zip(pos,WORLD))


def rgb(color):
    def linear(channel):
        c=((color>>channel)&255)/255.
        return c/12.92 if c<=.04045 else ((c+.055)/1.055)**2.4
    return tuple(linear(c) for c in (16,8,0))


def tint(name):
    mat=bpy.data.materials.new(name);mat.use_nodes=True
    nd=mat.node_tree.nodes
    surface=nd.get('Principled BSDF')
    n=nd.new('ShaderNodeVertexColor');n.layer_name='F1 Color'
    mat.node_tree.links.new(n.outputs['Color'],surface.inputs['Base Color'])
    surface.inputs['Roughness'].default_value=.92
    return mat


material=tint('F1 vertex tint · reconstruction')


def color_mix(a,b,u):
    u=max(0.,min(1.,u))
    return sum(round(((a>>q)&255)*(1-u)+((b>>q)&255)*u)<<q for q in (16,8,0))


def grain(x,z,k):
    return .5+.31*sin((x+.78*z)*k)*cos((z-x*.32)*k*.8)+.15*sin(x*k*.61-z*k*1.83)


def color(k,p):
    x,z=p
    large,small=grain(x,z,.11),grain(x,z,.74)
    if k==1:return color_mix(0x4c493b,0x626046,.65*large+.35*small)
    if k==2:return color_mix(0x66573e,0x887557,.57*large+.43*small)
    if k==3:return color_mix(0x697341,0x76814d,.70*large+.30*small)
    low,high={4:(0xaba091,0xc3b9a2),5:(0x64645b,0x79796d),6:(0x494850,0x56545a),
              7:(0x395756,0x58777a)}.get(k,(0x777152,0x777152))
    return color_mix(low,high,large)


class SceneMesh:
    def __init__(self):
        self.p=[];self.faces=[];self.color=[]
    def add(self,ps,faces,paint):
        n=len(self.p)
        self.p.extend(point(p) for p in ps)
        self.faces.extend(tuple(n+i for i in face) for face in faces)
        self.color.extend((*rgb(c),1.) for c in paint)
    def finish(self,name,smooth=False):
        mesh=bpy.data.meshes.new(name)
        mesh.from_pydata(self.p,[],self.faces);mesh.update()
        for fac in mesh.polygons:fac.use_smooth=smooth
        c=mesh.color_attributes.new(name='F1 Color',type='FLOAT_COLOR',domain='POINT')
        c.data.foreach_set('color',[q for row in self.color for q in row])
        ob=bpy.data.objects.new(name,mesh);bpy.context.scene.collection.objects.link(ob)
        mesh.materials.append(material)
        return ob


def stalk(g,a,b,r,c,ratio=.4,sides=7):
    a,b=Vector(a),Vector(b)
    d=(b-a).normalized()
    u=d.cross(Vector((1,0,0) if abs(d.z)>.9 else (0,0,1))).normalized()*r
    v=d.cross(u)
    rings=[vec+size*(cos(2*pi*i/sides)*u+sin(2*pi*i/sides)*v)
           for vec,size in ((a,1),(b,ratio)) for i in range(sides)]
    faces=[(i,(i+1)%sides,(i+1)%sides+sides,i+sides) for i in range(sides)]
    faces.extend((tuple(reversed(range(sides))),tuple(range(sides,sides*2))))
    g.add(rings,faces,[c]*len(rings))


def orb(g,x,z,y,w,l,h,c,rng,sides=9,rings=6):
    ps=[];faces=[]
    for j in range(rings+1):
        lat=(j/rings-.5)*pi
        for i in range(sides):
            lon=(i+.5*(j%2))*2*pi/sides
            r=1+rng.uniform(-.22,.22)
            ps.append((x+w*cos(lat)*sin(lon)*r,z+l*cos(lat)*cos(lon)*r,y+h*sin(lat)*r))
        if j==0:continue
        for i in range(sides):
            a=sides*(j-1)+i; b=sides*(j-1)+(i+1)%sides
            faces.extend(((a,a+sides,b+sides),(b+sides,b,a)))
    g.add(ps,faces,[c]*len(ps))


def old_tree(t,g):
    # Same fixed shape/palette formulas as VrsavaArt.TrailCrown.
    # Blender mesh smoothing, RN generator and shadows are not Unity's.
    p=(t.x,t.z)
    h=t.height;b=f.height(p)[0]+.08
    rng=Random(round(t.seed*10000))
    def pos(q,y):return q[0],q[1],b+y
    def shift(q,d,deg):
        a=radians(deg);return q[0]+sin(a)*d,q[1]+cos(a)*d
    bend=shift(p,h*(.025 if t.kind==2 else .098),t.seed*862)
    joint=tuple(a+(c-a)*.36 for a,c in zip(p,bend))
    stem=.12+h*.014
    bark=(0x72695a,0x52483d,0x5d493b)[t.kind]
    crown=color_mix(*((0x354c36,0x717e49),(0x5a5f39,0x948447),(0x2d483b,0x486454))[t.kind],t.seed)
    radius=h*(.143 if t.hit else .205 if t.kind==1 else .165)
    stalk(g,pos(p,0),pos(joint,h*.47),stem,bark,.61)
    if t.kind==2:
        for i in range(4):
            h0=h*(.30+(.82-.30)*i/3)
            q=tuple(a+(c-a)*h0/h for a,c in zip(p,bend))
            stalk(g,pos(q,h0),pos(bend,h*.98),radius*(1+(.59-1)*i/3),color_mix(crown,0x94a16a,.115*i),.083)
        return
    stalk(g,pos(joint,h*.47),pos(bend,h*.91),stem*.56,bark,.24,6)
    for layer in range(4):
        angle=t.seed*628+137*layer
        spread=(.35 if layer==3 else .76+.17*sin(angle))*radius
        limb=shift(bend,spread,angle)
        y=h*(.855 if layer==3 else .636+layer*.070)
        c=color_mix(crown,0xa9a365 if layer%2==0 else 0x556740,.10+.058*layer)
        stalk(g,pos(joint,h*.47),pos(limb,y),stem*(.52-.065*layer),bark,.27,5)
        orb(g,*limb,b+y,radius*(.64+.095*sin(angle)),radius*.57,h*.148,c,rng)
        if layer<3:
            fork=shift(limb,radius*(.26+.18*t.seed),angle+29)
            stalk(g,pos(limb,y-.16*h),pos(fork,y-.064*h),.24*stem,bark,.31,5)
            orb(g,*fork,b+y-.067*h,radius*.35,radius*.33,h*.079,color_mix(c,0x727748,.22),rng,8,4)


def decode_runtime():
    with gzip.open(RESOURCES/RUN_BAKE,'rb') as r:
        magic,n=HEADER.unpack(r.read(HEADER.size))
        assert magic==b'ZW01' and n==2
        for _ in range(n):
            _,_,x,z,*_,h=ANCHOR.unpack(r.read(ANCHOR.size))
            lods={}
            for level in LOD:
                nv,ni=MESH.unpack(r.read(MESH.size))
                lods[level]=list(UV.iter_unpack(r.read(nv*UV.size))),list(INDICES.iter_unpack(r.read(ni*2)))
            yield (x,z,h+.1),lods
        assert r.read(1)==b''


def studio():
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
    backdrop,changes,terrain=SceneMesh(),SceneMesh(),SceneMesh()
    for tile in f.tiles.values():
        u,v=tile.x,tile.z
        if not (2048<=u<=2240 and 1408<=v<=1600):continue
        for kind,verts in enumerate(tile.layers):
            for i in range(0,len(verts),3):
                triangle=verts[i:i+3]
                if not any(hypot(p[0]-2164,p[1]-1524)<83 for p in triangle):continue
                terrain.add([lifted(p) for p in triangle],[(2,1,0)],[color(kind,p) for p in triangle])
        for t in tile.trees:
            if hypot(t.x-2164,t.z-1524)>70:continue
            local=any(hypot(t.x-p[0],t.z-p[1])<.003 for p in PATCHES)
            old_tree(t,changes if local else backdrop)
    terrain.finish('F1 actual packed ground triangles')
    backdrop.finish('F1 other silhouettes · stock procedural approximation',True)
    base=changes.finish('F1 two replaced silhouettes · stock procedural approximation',True)
    bark,leaves=[bpy.data.images.load(str(RESOURCES/n),check_existing=True)
                 for n in ('VrsavaFloraBark.jpg','VrsavaFloraLeaves.png')]
    regular=[paint_material('Shared bark / opaque',bark,False),
             paint_material('Shared leaves / .42 cutout',leaves,True)]
    trial=[from_bake(meshes['near'],'F1 exact runtime ZW01',regular,point(origin),0)
           for origin,meshes in decode_runtime()]
    return base,trial


def photos():
    a=PATCHES[0];b=PATCHES[1]
    near=f.along(28)
    aim=(.82*a[0]+.18*near[0],.82*a[1]+.18*near[1])
    yield 'briza',lifted(f.along(17,-1.7),1.67),lifted(aim,3.38),40
    p=f.along(47,-4.6)
    # Nominal projected arm of the current in-game quarter rig. No C#
    # collision ray or actor in this reconstruction.
    vx,vy=b[0]-p[0],b[1]-p[1]
    length=hypot(vx,vy);dx,dy=vx/length,vy/length
    boom=cos(radians(37.5))*8.15
    eye=(p[0]+.92*dy-dx*boom,p[1]-.92*dx-dy*boom,f.height(p)[0]+1.33+sin(radians(37.5))*8.15)
    target=eye[0]+dx*cos(radians(30)),eye[1]+dy*cos(radians(30)),eye[2]-sin(radians(30))
    yield 'dub',eye,target,57
    p=f.along(48);length=hypot(p[0]-b[0],p[1]-b[1])
    eye=(b[0]+3.1*(p[0]-b[0])/length,b[1]+3.1*(p[1]-b[1])/length)
    yield 'koreni',lifted(eye,1.08),lifted(b,.28),34


def main():
    parser=ArgumentParser(description=__doc__)
    parser.add_argument('--out',type=Path,required=True)
    parser.add_argument('--only',nargs='+',choices=['briza','dub','koreni'])
    parser.add_argument('--size',type=int,default=1280)
    parser.add_argument('--samples',type=int,default=24)
    a=parser.parse_args(sys.argv[sys.argv.index('--')+1:])
    a.out.mkdir(parents=True,exist_ok=True)
    base,trial=studio()
    scene=bpy.context.scene
    scene.render.engine='CYCLES';scene.cycles.samples=a.samples
    scene.cycles.use_denoising=False;scene.cycles.max_bounces=4
    scene.cycles.transparent_max_bounces=14
    scene.render.threads_mode='FIXED';scene.render.threads=6
    scene.render.resolution_x=a.size;scene.render.resolution_y=round(a.size*.5625)
    scene.render.resolution_percentage=100
    scene.render.image_settings.file_format='JPEG'
    scene.render.image_settings.quality=93
    scene.view_settings.view_transform='AgX';scene.view_settings.exposure=.33
    world=scene.world;world.use_nodes=True
    sky=world.node_tree.nodes.get('Background')
    sky.inputs[0].default_value=(.62,.75,.93,1);sky.inputs[1].default_value=.65
    bpy.ops.object.light_add(type='SUN')
    sun=bpy.context.object;sun.rotation_euler=Vector((.45,.60,-.79)).to_track_quat('-Z','Y').to_euler()
    sun.data.energy=2.70;sun.data.color=(1,.94,.83);sun.data.angle=radians(7)
    bpy.ops.object.camera_add()
    cam=bpy.context.object;scene.camera=cam
    for name,eye,aim,fov in photos():
        if a.only and name not in a.only:continue
        camera(cam,point(eye),point(aim),fov)
        for enabled,variant in ((False,'A'),(True,'B')):
            base.hide_render=enabled
            for o in trial:o.hide_render=not enabled
            scene.render.filepath=str(a.out/f'{name}-{variant}.jpg')
            bpy.ops.render.render(write_still=True)


if __name__=='__main__':main()
