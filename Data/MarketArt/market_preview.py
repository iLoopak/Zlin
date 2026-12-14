"""An offline A/B geometry proof, not a Unity image or a second game scene."""
from math import cos,sin,pi,tau,radians,tan
from random import Random
import bpy
from mathutils import Vector
from market import AXIS, ORIGIN, PAVILION, drape
from kit import Part, ROAD, STONE, ROOF, GLASS, METAL, PAINT, rgb
from crossings import paving

def context(site):
    ground=Part('Survey context | actual baked terrain')
    old=Part('Old shelter | same bounds',ORIGIN,AXIS)
    shared=Part('Context | posts and trolley wires',ORIGIN,AXIS)
    for layer,color,kind in zip(site.ground,[0x777981,0xb0a599,0x737478,0x7a8058],[ROAD,STONE,ROAD,9]):
        for i in range(0,len(layer),3):
            tri=layer[i:i+3]
            if any(485<x<669 and 79<z<217 for x,z in tri):
                ground.face((color,kind,0),*((x,z,site.grade(x,z)+.1)for x,z in reversed(tri)))
    houses=Part('Survey context | building shells')
    for key,top,n,ring,roof in site.parcels:
        if not any(485<x<669 and 72<z<217 for x,z in ring):
            continue
        low=min(site.grade(x,z)for x,z in ring)-1
        high=max(site.grade(x,z)for x,z in ring)+2.55
        top=max(top,high)
        col=0xbaa99a if n<3 else 0xc3b7a3
        if key in (PAVILION,70679826):col=0x88928a
        for i in range(0,len(roof),3):
            houses.face((0x737e79 if key==PAVILION else 0x7f685a,ROOF,0),
                        *((x,z,top)for x,z in reversed(roof[i:i+3])))
        for a,b in zip(ring,ring[1:]+ring[:1]):
            houses.face((col,STONE,0),(*b,low),(*a,low),(*a,top),(*b,top))
    old.box((0x858f97,METAL,0),-13,13,-1.08,1.08,2.94,3.16)
    for x in (-12.75,12.75):
        shared.lathe((0x525b5b,METAL,0),x,.7,((.1,.052),(2.99,.052)),8)
    for y in (-7.15,-7.95,-11.44,-12.24):
        shared.box((0x594e48,METAL,0),-64,58,y,y+.029,5.08,5.10)
    # Markings sampled from the same road axes as CentreStreets.Avenue.
    paint=Part('Survey context | marking flats')
    for x,z,d in [(a,127.6+(a-587.4)*.275,b)for a in range(515,600,7)for b in (-7.15,-3.95)]:
        quad=[(x,z+d,.121),(x+2.7,z+d+.739,.121),(x+2.7,z+d+.846,.121),(x,z+d+.107,.121)]
        if all(site.surface(x,z)==137 for x,z,_ in quad):
            paving(site,paint,(0xe2ddd0,PAINT,0),quad)
    paint.finish()
    ground.finish();houses.finish();drape(shared,site)
    rng=Random(344)
    # Approximate renderer-only vegetation using the same sample locations;
    # neither these proxy crowns nor the shells are part of the kit export.
    for i,(x,z) in enumerate(site.trees):
        if not (503<x<632 and 131<z<172):
            continue
        h=site.grade(x,z)+.1
        t=Part('Context | surveyed trees')
        t.lathe((0x53432c,10,0),x,z,((h,.18),(h+2.7,.123),(h+4.4,.064)),8)
        for k in range(5):
            a=k*tau/5+i
            color=rng.choice((0x667858,0x849161,0x637850,0x878a4e,0x5d7455))
            y0=h+4+(.76 if k>2 else 0)+rng.uniform(-.24,.34)
            rad=rng.uniform(1.02,1.54)
            t.lathe((color,9,0),x+1.18*cos(a),z+1.18*sin(a),
                  ((y0-1.6,.12),(y0-1.2,rad*.53),(y0-.43,rad),
                   (y0+.48,rad*.92),(y0+1.35,rad*.48),(y0+1.7,.09)),8)
        t.finish()
    return drape(old,site)

def render(site, assets, out):
    out.mkdir(parents=True,exist_ok=True)
    old=context(site)
    scene=bpy.context.scene
    scene.render.engine='CYCLES'
    scene.cycles.samples=25
    scene.cycles.use_denoising=False
    scene.cycles.max_bounces=3
    scene.render.threads_mode='FIXED'
    scene.render.threads=10
    scene.render.resolution_x,scene.render.resolution_y=1184,704
    scene.render.resolution_percentage=100
    scene.render.image_settings.file_format='PNG'
    scene.render.image_settings.color_mode='RGB'
    scene.view_settings.view_transform='AgX'
    scene.world=bpy.data.worlds.new('Lighting proof')
    scene.world.use_nodes=True
    wb=scene.world.node_tree.nodes.get('Background')
    bpy.ops.object.light_add(type='SUN')
    sun=bpy.context.object
    sun.rotation_euler=Vector((.47,.66,-.61)).to_track_quat('-Z','Y').to_euler()
    sun.data.angle=radians(7)
    for mat in bpy.data.materials:
        if 'color' not in mat:continue
        color=tuple((v/255)**2.2 for v in rgb(mat['color']))
        k=mat['kind'];glow=mat['glow']
        mat.use_nodes=True
        nodes=mat.node_tree.nodes
        bs=nodes.get('Principled BSDF')
        bs.inputs['Base Color'].default_value=(*color,1)
        bs.inputs['Roughness'].default_value={ROAD:.46,STONE:.63,ROOF:.6,METAL:.44,GLASS:.22}.get(k,.76)
        bs.inputs['Metallic'].default_value=.38 if k==METAL else .02
        if glow:
            bs.inputs['Emission Color'].default_value=(*color,1)
        if k not in (0,GLASS,PAINT):
            links=mat.node_tree.links
            coords=nodes.new('ShaderNodeTexCoord')
            noise=nodes.new('ShaderNodeTexNoise')
            noise.inputs['Scale'].default_value=12 if k==ROAD else 20
            noise.inputs['Detail'].default_value=3
            links.new(coords.outputs['Object'],noise.inputs['Vector'])
            ramp=nodes.new('ShaderNodeValToRGB')
            ramp.color_ramp.elements[0].color=(*(v*.67 for v in color),1)
            ramp.color_ramp.elements[1].color=(*(v*1.17 for v in color),1)
            ramp.color_ramp.elements[0].position=.15
            ramp.color_ramp.elements[1].position=.86
            links.new(noise.outputs['Fac'],ramp.inputs['Fac'])
            links.new(ramp.outputs['Color'],bs.inputs['Base Color'])
            bump=nodes.new('ShaderNodeBump')
            bump.inputs['Strength'].default_value=.21
            bump.inputs['Distance'].default_value=.035
            links.new(noise.outputs['Fac'],bump.inputs['Height'])
            links.new(bump.outputs['Normal'],bs.inputs['Normal'])
    lights=[]
    for i in range(7):
        x,z=589+(i-3)*3.19*.965,136+(i-3)*3.19*.26
        bpy.ops.object.light_add(type='AREA',location=(x,z,site.grade(x,z)+2.831))
        lamp=bpy.context.object
        lamp.data.shape='DISK';lamp.data.size=.89;lamp.data.color=(1,.72,.44)
        lamp.data.energy=31
        lights.append(lamp)
    bpy.ops.object.camera_add()
    cam=scene.camera=bpy.context.object
    cam.data.sensor_fit='VERTICAL';cam.data.sensor_height=24
    cam.data.clip_end=170
    k=(1-.63)/.72
    pitch=radians(25+19*k*k*(3-2*k))
    cam.data.lens=12/tan(radians(19))

    def shot(name,x,z,orbit,after,dusk):
        a,b=pitch,radians(13+orbit)
        o=radians(orbit)
        fx=x-.76*cos(o)+2.62*sin(o);fz=z+.76*sin(o)+2.62*cos(o)
        point=Vector((fx,fz,site.grade(fx,fz)+.4))
        cam.location=point-25.9*Vector((sin(b)*cos(a),cos(b)*cos(a),-sin(a)))
        cam.rotation_euler=(pi*.5-a,0,-b)
        old.hide_render=after
        for mesh in assets:mesh.hide_render=not after
        wb.inputs['Color'].default_value=(.51,.64,.85,1) if dusk else (.76,.86,1,1)
        wb.inputs['Strength'].default_value=.3 if dusk else .52
        sun.data.energy=.65 if dusk else 2.45
        sun.data.color=(1,.73,.52) if dusk else (1,.94,.84)
        for lamp in lights:lamp.hide_render=not dusk or not after
        for mat in bpy.data.materials:
            if mat.get('glow',0):mat.node_tree.nodes.get('Principled BSDF').inputs['Emission Strength'].default_value=1.3 if dusk else .12
        scene.render.filepath=str(out/(name+'.png'))
        bpy.ops.render.render(write_still=True)

    for x in (False,True):
        shot('01-platform-'+('new' if x else 'old'),588,127.6,0,x,False)
        shot('02-path-'+('new' if x else 'old'),565.6,135.2,41,x,True)
    shot('03-platform-dusk',588,127.6,0,True,True)
    shot('03-platform-dusk-old',588,127.6,0,False,True)
