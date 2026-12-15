"""Local daylight proof. Only the three kit meshes change between matched frames."""
import bpy
from math import cos, sin, tan, radians
from mathutils import Vector
from kit import ROOT, Part, rgb, METAL
from lot import Edge


def context(site):
    ground = Part('North • ground')
    for layer,color in zip(site.layers,[0x494850,0xb6aca8,0x666677,0x697341]):
        for i in range(0,len(layer),3):
            tri = layer[i:i+3]
            if any(110<x<211 and 175<z<230 for x,z in tri):
                ground.face(color,*[(x,z,site.grade(x,z)+.1) for x,z in reversed(tri)])
    # North.cs parking row at Vavrečkova, for another metric reference.
    for i in range(29):
        x = 115+2.64*i
        for j in range(4):
            z = 203.5+(j-1.5)*1.185
            ground.face(0xcac1a3,*[(x+dx,z+dz,site.grade(x+dx,z+dz)+.137)
                                   for dx,dz in ((-.0375,-.593),(.0375,-.593),(.0375,.593),(-.0375,.593))])
    ground.finish()
    # SurveyBlock art bays, limited to the visible sides. Fixed unlit windows.
    key = 55729311
    top,levels,ring,_ = site.lots[key]
    for i,(x,z) in enumerate(ring):
        edge = Edge(site,key,i)
        if min(z,ring[(i+1)%len(ring)][1])>220:
            continue
        b = Part('14 • bay',(x,z),(edge.dx,edge.dz))
        pitch = edge.width/max(1,round(edge.width/6.15))
        rise = top-edge.floor
        storey = (rise-.61)/levels
        b.box(0xc97856,-.015,edge.width+.015,-.36,0,edge.floor-2,top)
        for j in range(round(edge.width/pitch)+1):
            u = j*pitch
            b.box(0xe1d4bb,u-.17,u+.17,-.077,.173,edge.floor-.06,top+.06)
            if j==0:
                continue
            foot = edge.grade(u-pitch/2)
            b.box(0x807569,u-pitch,u,-.002,.138,foot-.115,foot+.535)
            for k in range(levels):
                h = top-.49-(k+.5)*storey
                half = min(.36*storey,h-foot-.31)
                if half<.295:
                    continue
                a,c = u-pitch+.24,u-.24
                b.box(0x435768,a,c,-.013,.069,h-half,h+half)
                b.box(0xe1d4bb,a,c,.006,.226,h-half-.055,h-half+.055)
                b.box(0xe1d4bb,a,c,.035,.155,h+.38*half-.038,h+.38*half+.038)
                for l in range(1,4):
                    m = a+(c-a)*l/4
                    b.box(0xe1d4bb,m-.047,m+.047,.032,.152,h-half,h+half)
                if k>=levels-2:
                    b.box(0x323441,a,c,.018,.194,h+.94*half-.065,h+.94*half+.065)
        b.finish()


def render(site, parts, x, z):
    out = ROOT/'Build'/'CycleRack'
    out.mkdir(parents=True,exist_ok=True)
    context(site)
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 8
    scene.cycles.max_bounces = 2
    scene.cycles.use_denoising = True
    scene.render.resolution_percentage = 100
    scene.render.resolution_x,scene.render.resolution_y = 1920,1080
    scene.render.image_settings.file_format = 'PNG'
    scene.view_settings.view_transform = 'AgX'
    scene.view_settings.look = 'AgX - Medium High Contrast'
    scene.world = bpy.data.worlds.new('Sky')
    scene.world.color = (.61,.77,.96)
    bpy.ops.object.light_add(type='SUN')
    sun = bpy.context.object
    sun.data.energy = 4.1
    sun.data.color = (1,.87,.71)
    sun.data.angle = radians(3)
    sun.rotation_euler = Vector((-1,.78,-1.23)).to_track_quat('-Z','Y').to_euler()
    for mat in bpy.data.materials:
        if 'color' in mat:
            mat.diffuse_color = (*(pow(c/255,2.2) for c in rgb(mat['color'])),1)
            if mat['kind']==METAL:
                mat.metallic = .48
    bpy.ops.object.camera_add()
    cam = scene.camera = bpy.context.object
    cam.data.sensor_fit = 'VERTICAL'
    cam.data.sensor_height = 24

    def pair(name,eye,aim,fov):
        cam.location = eye
        cam.rotation_euler = (aim-eye).to_track_quat('-Z','Y').to_euler()
        cam.data.lens = 12/tan(radians(fov/2))
        for state in ('after','before'):
            for obj in parts:
                obj.hide_render = state=='before'
            if name=='eye' and state=='after':
                bpy.ops.wm.save_as_mainfile(filepath=str(out/'CycleRack.blend'))
            scene.render.filepath = str(out/f'{name}-{state}.png')
            bpy.ops.render.render(write_still=True)

    eye = Vector((x+.93,z-4.08,site.grade(x+.93,z-4.08)+1.72))
    pair('eye',eye,Vector((x,z,site.grade(x,z)+.64)),36)
    # Follow.cs stationary exterior on foot, zero orbit, clear boom.
    focus = Vector((x,210.92,site.grade(x,210.92)+.4))
    for name,zoom in [('play',1),('close',.63)]:
        u = (zoom-.63)/.72
        tilt = radians(25+19*u*u*(3-2*u))
        yaw = radians(13)
        forward = Vector((sin(yaw)*cos(tilt),cos(yaw)*cos(tilt),-sin(tilt)))
        pair(name,focus-25.9*zoom*forward,focus,38)
