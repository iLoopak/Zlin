"""Geometry proofs, not Unity captures. The survey is context and is never exported."""
from math import radians, sin, cos, tan
import bpy
from mathutils import Vector
from kit import Part, mix, rgb


def context(site):
    # Minimal ground and wall shells only, not a second version of the game's art.
    b = Part('Context | survey')
    for layer,color in zip(site.ground,[0xadadad,0x535353,0x969696,0xb0b0b0,0x777777,0x828282]):
        for i in range(0,len(layer),3):
            b.face(color,*[(x,y,site.grade(x,y)+.1) for x,y in reversed(layer[i:i+3])])
    for key,h,ring,roof in site.parcels:
        for i in range(0,len(roof),3):
            b.face(0x838383,*[(x,y,h) for x,y in reversed(roof[i:i+3])])
        p = ring[-1]
        for j,q in enumerate(ring):
            edge = q
            if key == 55729300 and j == 3:
                # The in-game shell is recessed half a metre here, not a flush decal.
                t = mix(p,q,9/13)
                b.face(0x9d9d9d,(*p,-9),(*t,-9),(*t,h),(*p,h))
                p,edge = (t[0],t[1]+.5),(q[0],q[1]+.5)
            b.face(0x9d9d9d,(*p,-9),(*edge,-9),(*edge,h),(*p,h))
            p = q
    b.finish()


def render(site, out):
    out.mkdir(parents=True,exist_ok=True)
    context(site)
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 8
    scene.cycles.use_denoising = False
    scene.cycles.max_bounces = 2
    scene.render.resolution_percentage = 100
    scene.render.resolution_x, scene.render.resolution_y = 1440,832
    scene.render.image_settings.file_format = 'PNG'
    scene.world = bpy.data.worlds.new('Sky')
    scene.world.color = (.54,.56,.58)
    bpy.ops.object.light_add(type='SUN')
    sun = bpy.context.object
    sun.data.energy = 3.8
    sun.data.angle = radians(6)
    sun.rotation_euler = Vector((1,.78,-1.45)).to_track_quat('-Z','Y').to_euler()
    bpy.ops.object.camera_add()
    cam = scene.camera = bpy.context.object
    cam.data.sensor_fit = 'VERTICAL'
    cam.data.sensor_height = 24
    cam.data.clip_end = 450
    # Value-only material pass makes recesses visible without emission or game shaders.
    for mat in bpy.data.materials:
        if 'color' in mat:
            r,g,b = rgb(mat['color'])
            v = ((.24*r+.64*g+.12*b)/255)**2
            mat.diffuse_color = (v,v,v,1)
            mat.roughness = .9
    k = (1-.63)/.72
    tilt = 25 + 19*k*k*(3-2*k)

    def frame(name, point, pitch, zoom, lift, azimuth):
        boom = zoom+lift
        cam.data.lens = 12/tan(radians(19))*boom/zoom
        a,b = radians(pitch),radians(azimuth)
        camera_forward = Vector((sin(b)*cos(a),cos(b)*cos(a),-sin(a)))
        cam.location = point-boom*camera_forward
        cam.rotation_euler = (radians(90)-a,0,-b)
        scene.render.filepath = str(out/(name+'.png'))
        bpy.ops.render.render(write_still=True)

    def shot(name, x, y, pitch=tilt, zoom=25.9, lift=0):
        point = Vector((x-.76,y+2.62,site.grade(x-.76,y+2.62)+.4))
        frame(name,point,pitch,zoom,lift,13)

    # Follow.cs, stable on foot, zero motion/rotation, no dynamic tree adjustment.
    shot('01-atlas',-98,33)
    shot('02-crossing',-90.1,16.7)
    # A building lies immediately behind the player here: full clearance mode.
    shot('03-desata',244,71.9,88,lift=64)
    shot('04-dum-kultury',287,125,88,lift=64)
    shot('05-breznicka',129,-12)
    shot('06-atlas-bench',-98,33,49,38.1)
    shot('07-atlas-foot',-98,41)

    # Additional close inspection of all four bays, NOT the gameplay camera.
    scene.cycles.samples = 24
    frame('08-atlas-blender-geometry', Vector((-97.1,45.12,8.75)), 16, 31.7, 0, 19)
