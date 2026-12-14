"""Blender A/B renderer for posed production-mesh dumps, not Unity captures."""
import argparse
from pathlib import Path
import math
import struct
import sys
import bpy
import numpy as np
from mathutils import Vector

parser=argparse.ArgumentParser()
parser.add_argument('dump_dir',type=Path)
parser.add_argument('output',type=Path)
parser.add_argument('--views',default='portrait,profile,apron,walk,back,cafe')
parser.add_argument('--samples',default=12,type=int)
parser.add_argument('--matte-proof',action='store_true',help='Direct game-style light with a neutral backdrop')
parser.add_argument('--cafe-proof',action='store_true',help='Approximate the Ranní counter branch of Dusk.shader')
parser.add_argument('--res',default=100,type=int,help='Scale proof pixels; keep 100 for gameplay calibration')
args=parser.parse_args(sys.argv[sys.argv.index('--')+1:])
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
sc.render.engine='CYCLES';sc.cycles.samples=args.samples
sc.cycles.use_denoising=False
sc.cycles.max_bounces=4
sc.world=bpy.data.worlds.new('Faded blue studio wall');sc.world.use_nodes=True
sc.world.node_tree.nodes['Background'].inputs[0].default_value=(.092,.133,.16,1)
sc.world.node_tree.nodes['Background'].inputs[1].default_value=.44
sc.view_settings.view_transform='AgX';sc.view_settings.look='AgX - Medium High Contrast'
sc.view_settings.exposure=-.08
if args.matte_proof or args.cafe_proof:
    sc.cycles.max_bounces=2
    sc.view_settings.view_transform='Standard'
    sc.view_settings.look='None'
    sc.view_settings.exposure=0
sc.render.image_settings.file_format='PNG'
sc.render.resolution_percentage=args.res

def material(title,roughness,specular):
    m=bpy.data.materials.new(title);m.use_nodes=True
    nd=m.node_tree.nodes
    a=nd.new('ShaderNodeVertexColor');a.layer_name='Pigment'
    p=nd.get('Principled BSDF');p.inputs['Roughness'].default_value=roughness
    p.inputs['Specular IOR Level'].default_value=specular
    m.node_tree.links.new(a.outputs['Color'],p.inputs['Base Color'])
    trans=nd.new('ShaderNodeBsdfTransparent')
    mix=nd.new('ShaderNodeMixShader')
    geo=nd.new('ShaderNodeNewGeometry')
    m.node_tree.links.new(geo.outputs['Backfacing'],mix.inputs[0])
    m.node_tree.links.new(p.outputs[0],mix.inputs[1]);m.node_tree.links.new(trans.outputs[0],mix.inputs[2])
    m.node_tree.links.new(mix.outputs[0],nd.get('Material Output').inputs[0])
    if args.matte_proof or args.cafe_proof:
        ln=m.node_tree.links
        def put(sock,val):
            if isinstance(val,(float,int,tuple)):sock.default_value=val
            else:ln.new(val,sock)
        def scalar(op,u,v):
            n=nd.new('ShaderNodeMath');n.operation=op
            put(n.inputs[0],u);put(n.inputs[1],v)
            return n.outputs[0]
        def vec(op,u,v):
            n=nd.new('ShaderNodeVectorMath');n.operation=op
            put(n.inputs[0],u);put(n.inputs[3] if op=='SCALE' else n.inputs[1],v)
            return n.outputs[1 if op=='DOT_PRODUCT' else 0]
        normal=geo.outputs['Normal']
        base=a.outputs['Color']
        facing=scalar('MAXIMUM',vec('DOT_PRODUCT',normal,(-.37,.64,.677)),0)
        bounce=scalar('MAXIMUM',vec('DOT_PRODUCT',normal,(.72,.35,.60)),0)
        incidence=scalar('MAXIMUM',0,scalar('MULTIPLY',-1,vec('DOT_PRODUCT',normal,geo.outputs['Incoming'])))
        rim=scalar('POWER',scalar('SUBTRACT',1,incidence),3)
        skin=title.startswith('Soft skin')
        hair=title.startswith('Copper fibre')
        hemi=(.64,.58,.55) if skin else (.55,.60,.66)
        light=vec('ADD',hemi,vec('SCALE',(.66,.59,.52),facing))
        light=vec('ADD',light,vec('SCALE',(.16,.19,.24),bounce))
        edge=(.012,.006,.003) if hair else (.021,.025,.038)
        rgb=vec('ADD',vec('MULTIPLY',base,light),vec('SCALE',edge,rim))
        if hair:
            rgb=vec('ADD',rgb,vec('SCALE',base,scalar('ADD',.09,scalar('MULTIPLY',.13,rim))))
        if args.cafe_proof:
            # Dusk.shader at the server’s real local origin (16,.146,-10.65)
            # modulo 4 m. Neutral fine/aggregate and no atmosphere/grading.
            # Blender coordinates are (game X, game Z, game Y) here.
            def sat(x):return scalar('MINIMUM',1,scalar('MAXIMUM',0,x))
            def plus(u,v):return scalar('ADD',u,v)
            def prod(u,v):return scalar('MULTIPLY',u,v)
            def dot(u,v):return vec('DOT_PRODUCT',u,v)
            def scale(u,v):return vec('SCALE',u,v)
            def add(u,v):return vec('ADD',u,v)
            def unary(op,x):
                node=nd.new('ShaderNodeVectorMath');node.operation=op
                put(node.inputs[0],x);return node.outputs[0]
            p=geo.outputs['Position']
            # Shift onto the nearest pool of light.
            offset=vec('SUBTRACT',(2,.35,2.394),p)
            lamps=vec('SUBTRACT',scale(unary('FRACTION',scale(add(offset,(2,2,2)),.25)),4),(2,2,2))
            lamps=vec('MULTIPLY',lamps,(1,1,0))
            ray=unary('NORMALIZE',add(lamps,vec('MULTIPLY',offset,(0,0,1))))
            nl=sat(dot(normal,ray))
            hot=scalar('POWER',math.e,prod(dot(lamps,lamps),-.53))
            fill=prod(plus(.52,prod(1.02,hot)),plus(.8,prod(.23,dot(normal,(0,0,1)))))
            lamp=scale((1,.57,.275),prod(fill,plus(.59,prod(.69,nl))))
            refl=vec('REFLECT',scale(ray,-1.),normal)
            spec=scalar('POWER',sat(dot(geo.outputs['Incoming'],refl)),14 if hair else 26)
            rim=scalar('POWER',scalar('SUBTRACT',1,sat(dot(geo.outputs['Incoming'],normal))),3)
            matte=title.startswith('Matte')
            sheen=scale((1,.54,.24) if hair else (1,.58,.21),prod(.044 if hair else .19 if matte or skin else .43,spec))
            rgb=scale(add(vec('MULTIPLY',base,lamp),sheen),.95)
            if matte or skin:
                rgb=add(rgb,vec('MULTIPLY',base,(.092,.10,.138)))
            if matte:
                rgb=add(scale(rgb,.995),add(scale(base,plus(.09,prod(.18,rim))),scale((.047,.051,.07),rim)))
            if skin:
                rgb=add(rgb,add(vec('MULTIPLY',base,(.19,.132,.093)),scale((.046,.046,.046),rim)))
            if hair:
                soft=scalar('POWER',scalar('SUBTRACT',1,sat(dot(geo.outputs['Incoming'],normal))),2.6)
                rgb=add(rgb,vec('MULTIPLY',base,(.089,.078,.073)))
                rgb=add(rgb,add(scale(base,plus(.09,prod(.13,soft))),scale((.012,.006,.003),soft)))
        lit=nd.new('ShaderNodeEmission')
        ln.new(rgb,lit.inputs[0]);ln.new(lit.outputs[0],mix.inputs[1])
    return m

mats=[material('Matte garment and copper tresses',.82,.22),material('Soft skin',.69,.27),
      material('Aged brass and wood',.70,.29), material('Copper fibre',.94,.085)]

def panel(name,pos,watts,size,color):
    bpy.ops.object.light_add(type='AREA',location=pos)
    o=bpy.context.object;o.name=name;o.data.energy=watts;o.data.shape='DISK'
    o.data.size=size;o.data.color=color
    o.rotation_euler=(Vector((0,0,1.33))-o.location).to_track_quat('-Z','Y').to_euler()
panel('North window',(-2.2,2.1,3.8),244,2.4,(1,.85,.67))
panel('Bounce',(2.7,2.3,1.7),102,2.9,(.77,.87,1))
panel('Rim',(.5,-2.16,2.8),156,2.2,(1,.79,.64))
panel('Top wash',(0,0,5),135,3,(.76,.83,1))

bpy.ops.mesh.primitive_plane_add(size=160,location=(0,0,-.015))
floor=bpy.context.object
fm=bpy.data.materials.new('Neutral grey studio floor');fm.diffuse_color=(.18,.22,.24,1);floor.data.materials.append(fm)
if args.matte_proof or args.cafe_proof:
    fm.use_nodes=True
    nd=fm.node_tree.nodes
    surface=nd.new('ShaderNodeEmission')
    surface.inputs[0].default_value=(.101,.129,.15,1)
    fm.node_tree.links.new(surface.outputs[0],nd.get('Material Output').inputs[0])
bpy.ops.object.camera_add()
cam=bpy.context.object;sc.camera=cam

def figure(path):
    p=[];ns=[];cs=[];fs=[];groups=[]
    with path.open('rb') as f:
        while head:=f.read(8):
            v,t=struct.unpack('<ii',head)
            arr=np.frombuffer(f.read(v*28),dtype=[('p','3f'),('n','3f'),('c','4u1')])
            ind=np.frombuffer(f.read(t*4),dtype='i4').reshape(-1,3)
            good=np.all(ind!=np.roll(ind,-1,axis=1),axis=1)
            ind=ind[good]
            kinds=arr['c'][ind[:,0],3]
            groups.extend(np.where(kinds==23,3,np.where(kinds==17,1,np.where((kinds==10)|(kinds==8),2,0))).tolist())
            fs.extend((ind[:,[0,2,1]]+len(p)).tolist())
            p.extend(arr['p'][:,[0,2,1]].tolist())
            ns.extend(arr['n'][:,[0,2,1]].tolist())
            rgb=arr['c'].astype('f')/255
            rgb[:,3]=1
            rgb[:,:3]=rgb[:,:3]**2 if args.cafe_proof else np.where(rgb[:,:3]<.04045,rgb[:,:3]/12.92,((rgb[:,:3]+.055)/1.055)**2.4)
            cs.extend(rgb.tolist())
    mesh=bpy.data.meshes.new(path.stem)
    mesh.from_pydata(p,[],fs);mesh.update()
    mesh.normals_split_custom_set_from_vertices(ns)
    mesh.polygons.foreach_set('use_smooth',np.ones(len(mesh.polygons),dtype=bool))
    mesh.polygons.foreach_set('material_index',np.array(groups,dtype='i'))
    layer=mesh.color_attributes.new(name='Pigment',type='FLOAT_COLOR',domain='POINT')
    layer.data.foreach_set('color',np.array(cs,dtype='f').ravel())
    obj=bpy.data.objects.new(path.stem,mesh);sc.collection.objects.link(obj)
    for m in mats:mesh.materials.append(m)
    return obj


def direction(heading,tilt):
    a=math.radians(heading);b=math.radians(tilt)
    return Vector((math.sin(a)*math.cos(b),math.cos(a)*math.cos(b),math.sin(b)))


# Other than mesh inputs, base and candidate use the same optics and pose.
views={
    'dagmar':('stand',-9,-3,2.4,.431,(0,.02,1.435),(512,535)),
    'dagmar-side':('stand',73,6,2.4,.442,(0,.02,1.435),(426,492)),
    'dagmar-back':('stand',152,8,2.4,.58,(0,.02,1.394),(440,480)),
    'dagmar-mid':('stand',-35,12,2.4,.92,(0,.02,1.28),(452,585)),
    'dagmar-play':('stand',-36,37.5,8.15,None,(0,0,1.23),(1440,833)),
    'dagmar-body':('stand',18,12,2.4,1.86,(0,.02,.806),(320,530)),
    'body':('stand',-15,4,3.10,2.1,(0,0,.91),(505,810)),
    'fullback':('stand',156,18,3.10,2.1,(0,0,.91),(505,810)),
    'mid':('stand',-15,16,3.10,1.1,(0,0,1.29),(602,680)),
    'opposite':('stand',-84,4,2.72,.45,(0,.012,1.60),(530,590)),
    'frontal':('stand',0,4,2.72,.487,(0,.016,1.59),(612,640)),
    'portrait':('stand',-15,4,2.72,.487,(0,.016,1.59),(612,640)),
    'profile':('stand',78,4,2.72,.450,(0,-.012,1.60),(530,590)),
    'apron':('cafe40',-18,14,3.1,1.215,(0,0,1.23),(610,680)),
    'counter-hands':('intro612',-15,10,2.4,.558,(0,.24,1.085),(738,364)),
    'palm-side':('stand',-68,7,2.7,.295,(-.20,.045,.838),(402,460)),

    'after-hours':('evening',28,14,3.1,1.215,(0,0,1.23),(610,680)),
    'walk':('turn52',-15,34.8,25.9,None,(0,0,.92),(1440,833)),
    'side':('turn128',47,34.8,25.9,None,(0,0,.92),(1440,833)),
    'back':('stand',153,34.8,25.9,None,(0,0,.92),(1440,833)),
    'intro':('intro612',-13.6,8.35,1.976,None,(.011,.016,1.42),(1440,833)),
    'counter':('intro612',-11.65,7.28,1.97,None,(-.02,0,1.414),(1440,833)),
    'turn':('intro548',-13.05,7.19,1.98,None,(-.02,0,1.414),(1440,833)),
    'cafe':('cafe40',-15,68,20.8,None,(0,0,.92),(1440,833)),
}
args.output.mkdir(parents=True,exist_ok=True)
for name in args.views.split(','):
    pose,yaw,tilt,distance,scale,target,dim=views[name]
    obj=figure(args.dump_dir/(pose+'.bin'))
    target=Vector(target)
    cam.location=target+distance*direction(yaw,tilt)
    cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler()
    sc.render.resolution_x,sc.render.resolution_y=dim
    sc.render.use_border=not scale;sc.render.use_crop_to_border=not scale
    if scale:
        cam.data.type='ORTHO';cam.data.ortho_scale=scale
    else:
        cam.data.type='PERSP';cam.data.sensor_fit='VERTICAL'
        cam.data.lens=cam.data.sensor_height/(2*math.tan(math.radians(15 if name in ('intro','counter','turn') else 19)))
        sc.render.border_min_x=.435;sc.render.border_max_x=.565
        sc.render.border_min_y=.37;sc.render.border_max_y=.63
        if name in ('intro','counter','turn'):
            sc.render.border_min_x=.365;sc.render.border_max_x=.635
            sc.render.border_min_y=.387;sc.render.border_max_y=.845
        if name=='dagmar-play':
            # 3/4 desktop preset, neutral grade, no camera compression. Yaw the
            # actor around its pivot. The border is a 1:1 crop, not a zoom.
            cam.rotation_euler=(-direction(yaw,30)).to_track_quat('-Z','Y').to_euler()
            cam.location-=direction(yaw+90,0)*.92
            cam.data.lens=cam.data.sensor_height/(2*math.tan(math.radians(28.5)))
            sc.render.border_min_x=.35;sc.render.border_max_x=.54
            sc.render.border_min_y=.185;sc.render.border_max_y=.51
    sc.render.filepath=str((args.output/(name+'.png')).resolve())
    bpy.ops.render.render(write_still=True)
    mesh=obj.data;bpy.data.objects.remove(obj,do_unlink=True);bpy.data.meshes.remove(mesh)
