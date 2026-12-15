"""Blender review of the exported local meshes, no survey scene or textures from screenshots."""
from argparse import ArgumentParser
from math import radians
from pathlib import Path
import sys

import bpy
from mathutils import Vector

HERE=Path(__file__).resolve().parent
sys.path.insert(0,str(HERE))
from check import read

def paint_material(name,albedo,foliage,silhouette=False):
    m=bpy.data.materials.new(name)
    m.use_nodes=True
    nd=m.node_tree.nodes;lk=m.node_tree.links
    nd.clear()
    out=nd.new('ShaderNodeOutputMaterial')
    tex=nd.new('ShaderNodeTexImage');tex.image=albedo
    tex.extension='CLIP' if foliage else 'REPEAT'
    uv=nd.new('ShaderNodeUVMap');uv.uv_map='Cutout'
    if not foliage:
        repeat=nd.new('ShaderNodeVectorMath');repeat.operation='MULTIPLY';repeat.inputs[1].default_value=(1,11.333,1)
        lk.new(uv.outputs['UV'],repeat.inputs[0]);lk.new(repeat.outputs[0],tex.inputs['Vector'])
    else:
        lk.new(uv.outputs['UV'],tex.inputs['Vector'])
    if silhouette:
        finish=nd.new('ShaderNodeEmission')
        finish.inputs[0].default_value=(.014,.030,.023,1)
    else:
        finish=nd.new('ShaderNodeBsdfPrincipled')
        finish.inputs['Roughness'].default_value=.73 if foliage else .86
        finish.inputs['Specular IOR Level'].default_value=.23
        tint=nd.new('ShaderNodeVertexColor');tint.layer_name='Plant tint'
        multiply=nd.new('ShaderNodeMixRGB');multiply.blend_type='MULTIPLY';multiply.inputs[0].default_value=1
        factor=nd.new('ShaderNodeMixRGB')
        if foliage:
            factor.blend_type='MULTIPLY';factor.inputs[0].default_value=1
            factor.inputs[2].default_value=(1.41,1.41,1.41,1)
            lk.new(tint.outputs['Color'],factor.inputs[1])
        else:
            factor.blend_type='ADD';factor.inputs[0].default_value=1
            factor.inputs[2].default_value=(.65,.63,.60,0)
            lk.new(tint.outputs['Color'],factor.inputs[1])
        lk.new(tex.outputs['Color'],multiply.inputs[1]);lk.new(factor.outputs[0],multiply.inputs[2])
        lk.new(multiply.outputs[0],finish.inputs['Base Color'])
        if foliage:
            finish.inputs['Subsurface Weight'].default_value=.10
            finish.inputs['Subsurface Scale'].default_value=.055
    if foliage:
        # Same alpha .42 as the actual ParkCanopy colour/depth/shadow passes.
        # Cycles sees a transparent ray through openings, not a dark card.
        cut=nd.new('ShaderNodeMath');cut.operation='GREATER_THAN';cut.inputs[1].default_value=.42
        lk.new(tex.outputs['Alpha'],cut.inputs[0])
        transparent=nd.new('ShaderNodeBsdfTransparent')
        shade=nd.new('ShaderNodeMixShader')
        lk.new(cut.outputs[0],shade.inputs[0]);lk.new(transparent.outputs[0],shade.inputs[1]);lk.new(finish.outputs[0],shade.inputs[2])
        lk.new(shade.outputs[0],out.inputs[0])
    else:
        lk.new(finish.outputs[0],out.inputs[0])
    return m


def from_bake(data,label,material,origin,angle):
    v,face=data
    coords=[(t[0]/512,t[2]/512,t[1]/512) for t in v]
    fs=[(a,c,b) for a,b,c in face] # Unity local → Blender changes handedness.
    m=bpy.data.meshes.new(label)
    m.from_pydata(coords,[],fs)
    assert not m.validate(),label
    m.update()
    m.uv_layers.new(name='Cutout')
    m.color_attributes.new(name='Plant tint',type='FLOAT_COLOR',domain='POINT')
    normals=[Vector((t[3],t[5],t[4])).normalized() for t in v]
    for tri in m.polygons:
        tri.material_index=int(v[tri.vertices[0]][-1]!=0)
        tri.use_smooth=True
    m.normals_split_custom_set_from_vertices(normals)
    # RNA attributes can be invalidated when another CustomData layer is
    # allocated. Resolve them only after normals and face materials exist.
    uv=m.uv_layers['Cutout']
    tint=m.color_attributes['Plant tint']
    uv.data.foreach_set('uv',[f/65535 for loop in m.loops for f in v[loop.vertex_index][6:8]])
    tint.data.foreach_set('color',[q for row in v for q in (*(c*c/65025. for c in row[8:11]),1.)])
    o=bpy.data.objects.new(label,m)
    bpy.context.scene.collection.objects.link(o)
    for mat in material:m.materials.append(mat)
    o.location=origin;o.rotation_euler.z=radians(angle)
    o['source']='FloraLocal.bytes • compiled local metre mesh'
    return o


def shader(label,col):
    m=bpy.data.materials.new(label);m.diffuse_color=(*col,1.)
    m.use_nodes=True
    p=m.node_tree.nodes.get('Principled BSDF')
    p.inputs['Base Color'].default_value=m.diffuse_color
    p.inputs['Roughness'].default_value=.92
    return m


def cube(label,origin,dim,mat):
    bpy.ops.mesh.primitive_cube_add(size=1,location=origin)
    o=bpy.context.object;o.name=label;o.dimensions=dim
    o.data.materials.append(mat)
    return o


def camera(o,at,to,angle):
    o.data.type='PERSP';o.location=at
    o.rotation_euler=(Vector(to)-o.location).to_track_quat('-Z','Y').to_euler()
    o.data.sensor_fit='VERTICAL';o.data.angle_y=radians(angle);o.data.clip_end=160


def args():
    p=ArgumentParser()
    p.add_argument('--out',type=Path,required=True)
    p.add_argument('--in',type=Path,default=HERE/'exports',dest='directory')
    p.add_argument('--only',nargs='+',choices=['trees-eye','trees-quarter','understory','roots','near-silhouette','mid-silhouette'])
    p.add_argument('--blend',type=Path)
    return p.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])


def main():
    a=args()
    a.out.mkdir(parents=True,exist_ok=True)
    data=read(a.directory)
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
    images=[bpy.data.images.load(str(a.directory/n),check_existing=True) for n in ('FloraBark.jpg','FloraLeaves.png')]
    regular=[paint_material('Bark / opaque',images[0],False),paint_material('Leaf / alpha cutoff',images[1],True)]
    black=[paint_material('Bark silhouette',images[0],False,True),paint_material('Leaf silhouette',images[1],True,True)]
    stone=shader('Dark stone band',(.105,.142,.144))
    grass=shader('Neutral lawn relight',(.17,.198,.107))
    loam=shader('Neutral review soil',(.193,.123,.072))
    tray=shader('Low group bed',(.18,.212,.126))

    tree_layout=[('alejova-lipa',(-9.4,.15,0),-12),('parkovy-dub',(0,-.22,0),3),
                 ('krajova-briza',(9.65,.5,0),-18)]
    trees=[from_bake(data[k]['near'],k,regular,p,h) for k,p,h in tree_layout]
    backdrop=cube('Trees / isolated test lawn',(0,0,-.085),(100,70,.15),grass)
    silhouettes={}
    for level in ('near','mid'):
        silhouettes[level]=[from_bake(data[k][level],f'{k} · {level}',black,p,h) for k,p,h in tree_layout]

    low_layout=[('volny-ker',(-2.51,.112,0),17),('kvetouci-ker',(0,.43,0),28),('nizka-obruba',(2.53,.125,0),-6),
               ('kratky-trs',(-2.37,-1.47,.007),-8),('kulaty-podrost',(0,-1.49,.008),6),('lesni-kaprad',(2.46,-1.45,.006),-10)]
    low=[from_bake(data[k]['near'],k,regular,p,h) for k,p,h in low_layout]
    low.append(cube('Understory / neutral bed',(0,-.7,-.062),(11,6.6,.12),tray))

    # Offset the same oak root socket for the artist A/B, use same angles.
    roots=[]
    for i,x in enumerate((-1.87,1.87)):
        p=(x,0,0)
        roots.append(from_bake(data['parkovy-dub']['near'],'Oak socket '+str(i),regular,p,9))
        if i:roots.append(from_bake(data['dub-koreny']['near'],'Oak • optional root extension',regular,p,9))
        roots.append(cube('Soil footing '+str(i),(x,0,-.07),(2.98,3.8,.136),loam))
    roots.append(cube('Root section / surround',(0,0,-.13),(22,18,.24),stone))

    scene=bpy.context.scene
    scene.render.engine='CYCLES';scene.cycles.samples=35
    scene.cycles.use_denoising=False;scene.cycles.max_bounces=4
    scene.cycles.transparent_max_bounces=16
    scene.render.threads_mode='FIXED';scene.render.threads=7
    scene.render.resolution_x=1440;scene.render.resolution_y=810;scene.render.resolution_percentage=100
    scene.render.image_settings.file_format='PNG';scene.render.image_settings.color_mode='RGB'
    scene.view_settings.view_transform='AgX';scene.view_settings.exposure=.21
    world=scene.world;world.use_nodes=True
    sky=world.node_tree.nodes.get('Background')
    bpy.ops.object.light_add(type='SUN')
    sun=bpy.context.object;sun.rotation_euler=Vector((.45,.60,-.79)).to_track_quat('-Z','Y').to_euler()
    sun.data.energy=2.78;sun.data.color=(1,.94,.81);sun.data.angle=radians(7)
    bpy.ops.object.camera_add()
    cam=bpy.context.object;scene.camera=cam

    all_=trees+[backdrop]+low+roots+silhouettes['near']+silhouettes['mid']
    def reveal(which):
        for o in all_:o.hide_render=o not in which
    shots=a.only or ['trees-eye','trees-quarter','understory','roots','near-silhouette','mid-silhouette']
    for shot in shots:
        sky.inputs[0].default_value=(.575,.68,.85,1);sky.inputs[1].default_value=.48
        scene.cycles.samples=35
        restore=[]
        if shot=='trees-eye':
            reveal(trees+[backdrop]);camera(cam,(.05,-25.5,1.74),(.05,0,4.38),34)
        elif shot=='trees-quarter':
            # Real default boom and lens from ThirdPerson.cs, used here on
            # an isolated studio stand (no city placement or player changes).
            from math import cos,sin
            lift=radians(30+7.5)
            eye=(.92,-11.-8.15*cos(lift),.1+1.23+8.15*sin(lift))
            look=(eye[0],eye[1]+cos(radians(30)),eye[2]-sin(radians(30)))
            reveal(trees+[backdrop]+low[:-1])
            # Put the small study samples within the foreground of this
            # specific lens, not in line with distant stems. Studio only.
            stages=((-4.34,-5.7),(.14,-6.9),(3.92,-5.86),
                    (-2.32,-8.5),(.48,-9.41),(3.23,-8.29))
            for o,(x,z) in zip(low,stages):
                restore.append((o,o.location.copy()))
                o.location.x=x;o.location.y=z
            camera(cam,eye,look,57)
        elif shot=='understory':
            reveal(low);camera(cam,(.16,-5.8,1.73),(.07,-.38,.54),43)
        elif shot=='roots':
            reveal(roots);camera(cam,(.06,-6.8,1.75),(0,-.09,.40),28)
        else:
            level=shot.split('-')[0]
            reveal(silhouettes[level]);scene.cycles.samples=18
            scene.view_settings.exposure=.21
            sky.inputs[0].default_value=(.86,.89,.87,1);sky.inputs[1].default_value=1.1
            cam.data.type='ORTHO';cam.data.sensor_fit='VERTICAL';cam.data.ortho_scale=17.4
            cam.location=(.05,-27,5.25)
            cam.rotation_euler=(Vector((.05,.05,5.25))-cam.location).to_track_quat('-Z','Y').to_euler()
        scene.render.filepath=str(a.out/('flora-'+shot+'.png'))
        bpy.ops.render.render(write_still=True)
        for o,position in restore:o.location=position

    if a.blend:
        reveal(trees+[backdrop])
        camera(cam,(.05,-25.5,1.74),(.05,0,4.38),34)
        for img in images:img.pack()
        bpy.ops.wm.save_as_mainfile(filepath=str(a.blend),compress=True)


if __name__=='__main__':main()
