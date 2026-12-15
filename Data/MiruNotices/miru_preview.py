"""Street-furniture A/B on the game's survey and installed canopy/paving kits."""
from pathlib import Path
import math
import struct
import bpy
from mathutils import Vector
from kit import Part, RESOURCES, METAL, rgb
from market_preview import context

# Decode the exact original player asset. Parapet boxes and trees in
# market_preview.context are visual context only, as on the MarketArt card.
def installed(name):
    raw=(RESOURCES/(name+'.bytes')).read_bytes()
    kind,n,count=struct.unpack_from('<4sii',raw)
    assert kind==b'ZCK1'
    v=[struct.unpack_from('<6f4Bf',raw,12+i*32) for i in range(n)]
    idx=struct.unpack_from(f'<{count}i',raw,12+n*32)
    b=Part('Installed '+name)
    for i in range(0,count,3):
        q=[v[j] for j in reversed(idx[i:i+3])]
        a=q[0];ink=(a[6]<<16|a[7]<<8|a[8],a[9],a[10])
        b.face(ink,*[(x[0],x[2],x[1]) for x in q])
    return b.finish()


def municipal_context(site):
    old=context(site)
    old.hide_render=True
    for name in ('MarketCanopy','MarketWalk','MarketRoofs'):
        installed(name)


def bin_preview(site, BIN):
    # Same body scale and wood/metal layout as BuildMiruBin, no photo image.
    p=Part('Wooden-slat bin | preview',BIN,(.848,-.530))
    g=site.grade(*BIN)+.10
    p.box((0x353d3c,METAL,0),-.176,.176,-.149,.149,g+.015,g+.72)
    for s in (-1,1):
        for i in range(-4,5):
            x=i*.0415
            z=s*.154
            p.box((0xb08b60 if i%3==0 else 0xa5845b,10,0),
                  x-.0185,x+.0185,z-.009,z+.009,g+.121,g+.693)
        for i in range(-3,4):
            x=s*.193
            z=i*.0412
            p.box((0x9b7b52 if i%2==0 else 0xb49369,10,0),
                  x-.01,x+.01,z-.019,z+.019,g+.121,g+.693)
    p.box((0x2d3b3e,METAL,0),-.207,.207,-.1725,.1725,g+.674,g+.758)
    p.box((0x536161,METAL,0),-.191,.191,-.156,.156,g+.742,g+.802)
    p.box((0x212c2f,METAL,0),-.165,.165,-.0865,.0865,g+.803,g+.812)
    return p.finish()


def lamp_preview(site, LAMP):
    p=Part('Ordinary pedestal lamp | preview',LAMP)
    g=site.grade(*LAMP)
    pole=(0x323d43,METAL,0);grey=(0x838981,METAL,0)
    p.lathe(pole,0,0,((g+.1,.146),(g+.264,.135),(g+.83,.116),(g+4.08,.054),
                     (g+4.32,.219)),14)
    p.lathe(grey,0,0,((g+4.32,.232),(g+4.38,.232)),16)
    p.lathe((0xffcf88,0,0),0,0,((g+4.36,.139),(g+4.47,.238),(g+4.62,.251),(g+4.75,.175)),20)
    p.lathe(pole,0,0,((g+4.749,.306),(g+4.826,.280),(g+4.959,.067)),16)
    return p.finish()


def render(site, parts, out, bin_site, lamp_site):
    out.mkdir(parents=True,exist_ok=True)
    municipal_context(site)
    additions=(*parts,bin_preview(site,bin_site),lamp_preview(site,lamp_site))
    scene=bpy.context.scene
    scene.render.engine='CYCLES';scene.cycles.samples=64
    scene.cycles.use_denoising=False;scene.cycles.max_bounces=4
    scene.render.threads_mode='FIXED';scene.render.threads=7
    scene.render.resolution_x=1184;scene.render.resolution_y=752;scene.render.resolution_percentage=100
    scene.render.image_settings.file_format='PNG';scene.render.image_settings.color_mode='RGB'
    scene.view_settings.view_transform='AgX';scene.view_settings.exposure=.33
    world=bpy.data.worlds.new('Dry regional daylight')
    scene.world=world;world.use_nodes=True
    world.node_tree.nodes.get('Background').inputs[0].default_value=(.51,.68,.85,1)
    world.node_tree.nodes.get('Background').inputs[1].default_value=.47
    bpy.ops.object.light_add(type='SUN')
    sun=bpy.context.object
    sun.rotation_euler=Vector((.44,-.54,-.74)).to_track_quat('-Z','Y').to_euler()
    sun.data.angle=math.radians(4);sun.data.energy=2.8
    sun.data.color=(1,.955,.866)
    for mat in bpy.data.materials:
        if 'color' not in mat:continue
        color=tuple((v/255)**2.2 for v in rgb(mat['color']))
        mat.use_nodes=True
        bs=mat.node_tree.nodes.get('Principled BSDF')
        bs.inputs['Base Color'].default_value=(*color,1)
        bs.inputs['Roughness'].default_value=.52 if mat['kind']==METAL else .84
        bs.inputs['Metallic'].default_value=.28 if mat['kind']==METAL else 0
    bpy.ops.object.camera_add()
    cam=scene.camera=bpy.context.object;cam.data.sensor_fit='VERTICAL';cam.data.angle_y=math.radians(51)
    x,z=572.2,162.6
    cam.location=(x,z,site.grade(x,z)+1.98)
    target=Vector((572.2,153.5,site.grade(572.2,153.5)+2.42))
    cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler()
    for suffix,on in [('A',False),('B',True)]:
        for obj in additions:obj.hide_render=not on
        scene.render.filepath=str(out/('Miru-Street-Furniture-'+suffix+'.png'))
        bpy.ops.render.render(write_still=True)
