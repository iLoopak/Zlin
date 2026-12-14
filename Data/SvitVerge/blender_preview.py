"""Matched Blender preview, not a Unity capture or new backing art."""
import math
from pathlib import Path
import random
import sys

import bpy
from mathutils import Vector

sys.path.insert(0,str(Path(__file__).parent))
from bake import Survey,Geometry, rgb

OUT=Path(sys.argv[sys.argv.index('--')+1]) if '--' in sys.argv else Path('/tmp/zlin-svit-verge-proof')
OUT.mkdir(parents=True,exist_ok=True)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete(use_global=False)
s=Survey()
r=random.Random(28845)

def linear(x):
    t=x/255
    return t/12.92 if t<=.04045 else ((t+.055)/1.055)**2.4

def mat(name,color,rough=.95):
    m=bpy.data.materials.new(name)
    m.diffuse_color=(*[linear(x) for x in rgb(color)],1)
    m.use_nodes=True
    p=m.node_tree.nodes.get('Principled BSDF')
    p.inputs['Roughness'].default_value=rough
    p.inputs['Base Color'].default_value=m.diffuse_color
    return m

def fit(p):
    return p[0],p[2],p[1]

def mesh(name,verts,faces,material, shades=None):
    m=bpy.data.meshes.new(name)
    m.from_pydata([fit(v) for v in verts],[],faces);m.update()
    o=bpy.data.objects.new(name,m);bpy.context.scene.collection.objects.link(o)
    o.data.materials.append(material)
    if shades:
        layer=m.color_attributes.new(name='Planted colours',type='BYTE_COLOR',domain='CORNER')
        for loop,value in zip(layer.data,shades):
            loop.color_srgb=tuple(x/255 for x in value)+(1.0,)
    return o

# Shipped ground outlines, kerb intersections and DMR. Existing skyline and
# trees are footprint-scale contextual geometry, not stand-ins for the new kit.
palette=[0xafa092,0x535057,0xc0ad9d,0xb6aca8,0x67636a,0x697341]
for k,faces in enumerate(s.faces):
    verts=[]
    for i in range(0,len(faces),3):
        triangle=faces[i:i+3]
        if max(x for x,z in triangle)<223 or min(x for x,z in triangle)>353 or max(z for x,z in triangle)<-16 or min(z for x,z in triangle)>65:
            continue
        verts.extend(s.ground(p) for p in triangle)
    mesh('Existing terrain '+str(k),verts,[tuple(range(i,i+3)) for i in range(0,len(verts),3)],mat('Existing ground '+str(k),palette[k]))

curbs=[]
for p,q in zip(s.curbs[::2],s.curbs[1::2]):
    if min(p[0],q[0])<232 or max(p[0],q[0])>348 or max(p[1],q[1])>66 or min(p[1],q[1])<-10:
        continue
    l=math.dist(p,q)
    if l<.002:continue
    a,b=(q[1]-p[1])*.087/l,(p[0]-q[0])*.087/l
    pp=[(p[0]+a,p[1]+b),(p[0]-a,p[1]-b),(q[0]-a,q[1]-b),(q[0]+a,q[1]+b)]
    curbs.extend(s.ground(t,.144) for t in pp)
mesh('Kerbs',curbs,[tuple(range(i,i+4)) for i in range(0,len(curbs),4)],mat('Kerbs',0xb7af9c))

brick=mat('Context facade',0xa4755d)
lightstone=mat('Context roof',0x89857e)
for (_,roof),ring,tri in s.houses:
    if min(x for x,z in ring)>354 or max(x for x,z in ring)<218 or min(z for x,z in ring)>96 or max(z for x,z in ring)<-18:
        continue
    down=[s.ground(p,-.04) for p in ring]
    up=[(p[0],roof,p[1]) for p in ring]
    n=len(ring)
    mesh('Context building',down+up,[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)],brick)
    p=[(x,roof,z) for x,z in tri]
    mesh('Context roof',p,[tuple(range(i,i+3)) for i in range(0,len(p),3)],lightstone)

trunk=mat('Context bark',0x544137)
autumn=[mat('Context crown '+str(i),c) for i,c in enumerate((0x586b34,0x677a3d,0x4d653b,0x7d8243))]
EXISTING=((251,16),(266,25),(284,18),(294,26),(301,24),(311,31),(319,22),(307,15),(322,9),(328,17),(329,27),(333,32),(275,28))
for i,(x,z) in enumerate(EXISTING):
    h=r.uniform(3.55,5.63)
    floor=s.grade((x,z))
    bpy.ops.mesh.primitive_cone_add(vertices=8,radius1=.19,radius2=.091,depth=h,location=(x,z,floor+h*.50))
    bpy.context.object.data.materials.append(trunk)
    for j in range(5):
        d=(j+i*.37)*2.3999
        spread=.93 if j!=4 else .18
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2,radius=1,location=(x+math.cos(d)*spread,z+math.sin(d)*spread,floor+h*.85+j*.31))
        o=bpy.context.object
        o.scale=(r.uniform(1.09,1.56),r.uniform(1.07,1.61),r.uniform(1.05,1.61))
        o.data.materials.append(autumn[i%4])

# These are the exact triangles written to the game kit, with their vertex inks.
plants=Geometry(s);plants.grow()
finish=mat('Svit art · approved candidate only',0xffffff)
nodes=finish.node_tree.nodes
a=nodes.new('ShaderNodeVertexColor');a.layer_name='Planted colours'
finish.node_tree.links.new(a.outputs['Color'],nodes.get('Principled BSDF').inputs['Base Color'])
v=[];shade=[]
for face,_,colors,_ in plants.faces:
    v.extend(face);shade.extend(colors)
plant=mesh('Candidate mesh',v,[tuple(range(i,i+3)) for i in range(0,len(v),3)],finish,shade)

world=bpy.context.scene.world
world.use_nodes=True
world.node_tree.nodes.get('Background').inputs[0].default_value=(.51,.65,.82,1)
world.node_tree.nodes.get('Background').inputs[1].default_value=.45
bpy.ops.object.light_add(type='SUN')
sun=bpy.context.object;sun.rotation_euler=Vector((.45,.56,-.72)).to_track_quat('-Z','Y').to_euler()
sun.data.energy=2.7;sun.data.color=(1,.92,.79);sun.data.angle=math.radians(7)
bpy.ops.object.camera_add()
cam=bpy.context.object;scene=bpy.context.scene
scene.camera=cam
scene.render.engine='CYCLES';scene.cycles.samples=58
scene.cycles.use_denoising=False
scene.view_settings.view_transform='AgX'
scene.render.resolution_x=1120;scene.render.resolution_y=650;scene.render.resolution_percentage=100
scene.render.image_settings.file_format='PNG'
cam.data.type='PERSP';cam.data.clip_end=170
def shot(eye,aim,h,degree):
    cam.location=fit(s.ground(eye,h))
    cam.rotation_euler=(Vector(fit(s.ground(aim,.57)))-cam.location).to_track_quat('-Z','Y').to_euler()
    cam.data.sensor_fit='VERTICAL';cam.data.angle_y=math.radians(degree)
shot((278.65,17.4),(282.8,19.5),1.53,54)
for name,new in [('Svit-verge-A',False),('Svit-verge-B',True)]:
    plant.hide_render=not new
    scene.render.filepath=str(OUT/(name+'.png'))
    bpy.ops.render.render(write_still=True)
