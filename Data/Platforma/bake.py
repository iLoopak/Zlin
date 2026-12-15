"""Model original backless timber seats around a recessed steel pedestal."""
from math import cos, pi, sin
from pathlib import Path
import sys

import bpy

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'CornerKit'))
from kit import Part, export, METAL


def wood(h): return h, 10, 0
def steel(h): return h, METAL, 0

def chamfer_rect(w, d, c):
    return [(-w + c, -d), (w - c, -d), (w, -d + c), (w, d - c),
            (w - c, d), (-w + c, d), (-w, d - c), (-w, -d + c)]

def stack(mesh, profiles, cap_bottom, cap_top):
    rings = [[(x, z, y) for x, z in chamfer_rect(w, d, c)] for y, w, d, c, _ in profiles]
    mesh.face(cap_bottom, *reversed(rings[0]))
    for i, (a, b) in enumerate(zip(rings, rings[1:]), 1):
        for j in range(len(a)):
            mesh.face(profiles[i][4], a[j-1], a[j], b[j], b[j-1])
    mesh.face(cap_top, *rings[-1])

def plank(mesh, z, half, finish, endgrain, shade):
    rings = []
    for y, w, d, chamfer in (
        (.318, .495, half-.003, .005), (.329, .5, half, .008),
        (.417, .5, half, .008), (.430, .493, half-.004, .012)
    ):
        rings.append([(x, z+q, y) for x, q in chamfer_rect(w, d, chamfer)])
    mesh.face(shade, *reversed(rings[0]))
    for i, (a, b) in enumerate(zip(rings, rings[1:])):
        for j in range(len(a)):
            # Exposed, slightly darker end grain and a lower eased lip.
            ink = endgrain if j in (3,7) else shade if i==0 else finish
            mesh.face(ink, a[j-1], a[j], b[j], b[j-1])
    mesh.face(finish, *rings[-1])

def screw(mesh, x, z, shade):
    upper = [(x + cos(i*pi/4)*.009, z + sin(i*pi/4)*.009, .4308) for i in range(8)]
    mesh.face(steel(shade), *upper)

def module(name, boards, offset, side, base):
    part = Part(name)
    dark, coat, shoulder = [steel(k) for k in base]
    stack(part, (
        (.074, .315, .314, .042, dark), (.111, .348, .348, .043, dark),
        (.205, .353, .353, .042, coat), (.282, .373, .373, .043, coat),
        (.302, .363, .363, .052, shoulder)
    ), dark, shoulder)
    for x in (-.233, .233):
        for z in (-.257, .257):
            part.box(dark, x-.055, x+.055, z-.059, z+.059, .069, .089)
    # Concealed rails support the overhang and connect top to base.
    for z in (-.245, .245):
        part.box(shoulder, -.422, .422, z-.025, z+.025, .294, .324)
    count = len(boards)
    spacing = 1/count
    # Keep >7 mm air at each groove, including the eased corners.
    for i, tint in enumerate(boards):
        z = (i+.5)*spacing-.5
        half = spacing*.5 if i in (0,count-1) else spacing*.5-.004
        if i==0:z-=.002;half-=.002
        if i==count-1:z+=.002;half-=.002
        plank(part, z, half, wood(tint), wood(side), wood(offset))
        if i in (0,count-1,count//2):
            for x in (-.408, .408):screw(part,x,z,base[0])
    return part.finish()


bpy.ops.wm.read_factory_settings(use_empty=True)
for resource, name, boards, offset, side, base in (
    ('PlatformSeatOchre', 'Platforma • naolejované dřevo',
     [0xa16f47,0xad8153,0xba8a5a,0xb98551,0xb78757,0xa9754d,0xaf8055],
     0x806044, 0x9a6f4a, (0x323837,0x444745,0x51534c)),
    ('PlatformSeatSmoke', 'Platforma • matný kouřový odstín',
     [0x887155,0x927c5d,0x99805f,0x9a8162,0x907658,0x917958,0x927b60,0x9a8061],
     0x6a5945, 0x806952, (0x343936,0x414844,0x555951))
):
    export(resource, [module(name, boards, offset, side, base)])
if '--' in sys.argv and sys.argv.index('--') < len(sys.argv)-1:
    path=Path(sys.argv[sys.argv.index('--')+1]).resolve()
    path.parent.mkdir(exist_ok=True,parents=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(path))
