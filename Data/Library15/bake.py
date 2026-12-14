"""Public face of 15, one closed bay. Run with Blender in background mode."""
from math import cos, sin, pi
from pathlib import Path
import sys
import bpy

HERE = Path(__file__).resolve().parent
sys.path[:0] = [str(HERE.parent/'CornerKit'), str(HERE.parent/'Shopfronts')]
from kit import Part, export, BRICK, STONE, METAL, ROOT
from lot import Tile, Edge

# Local +u west, +v out towards 14. Absolute heights relative to level threshold.
edge = Edge(Tile('North'),55729309,0)
pitch = edge.width/15
axis = 6.5*pitch
origin = edge.xy(axis)
assert abs(origin[0]-159.019)<.002 and abs(origin[1]-276.307)<.002
sill = -4.46
head = -1.35-sill
half = pitch/2-.17
parts = []

def part(name):
    p = Part(name,origin,(edge.dx,edge.dz))
    parts.append(p)
    return p

def block(p,ink,u,w,v0,v1,lo,hi):
    p.box(ink,u-w/2,u+w/2,v0,v1,sill+lo,sill+hi)

# Finish 13 uses Dusk's continuous reflected street, without a second pane grid.
steel = (0xb7b9b1,METAL,0)
bright = (0xe2dfcf,METAL,0)
rail = (0x4c575c,METAL,0)
rubber = 0x222e35
glass = (0x3e5962,13,0)
light = (0x587481,13,0)
mark = 0xced4c6

def opening():
    p = part('15 • ostění a práh')
    # Seal against SurveyBlock's four surrounding panels. The base drops
    # below the easternmost grade, with a scribed stone facing above ground.
    block(p,rubber,0,2*half+.02,-.40,-.35,-1.03,head+.01)
    block(p,(0x6a6561,STONE,0),0,2*half,-.37,.018,-1.01,-.014)
    block(p,rail,0,5.55,-.33,.038,-.045,.025)
    def bottom(x):
        return edge.grade(axis+x,.062)+.06
    for i in range(-4,4):
        a,b = i*.69+.004,(i+1)*.69-.004
        p.face((0x918479,STONE,0),(a,.062,bottom(a)),(a,.062,sill-.05),
               (b,.062,sill-.05),(b,.062,bottom(b)))
    block(p,rail,0,5.54,.014,.067,-.063,-.022)
    clay = (0xc97856,BRICK,0)
    block(p,clay,0,2*half,-.34,.004,2.88,head)
    block(p,(0xd2c6af,STONE,0),0,2*half,-.26,.072,2.83,2.916)
    block(p,rubber,0,5.54,-.27,-.11,2.77,2.84)
    for s in (-1,1):
        block(p,clay,s*(half+2.754)/2,half-2.754,-.34,.008,-1,2.88)
        block(p,rail,s*2.744,.044,-.29,-.125,0,2.828)

def leaves():
    p = part('15 • boční křídla a nadsvětlík')
    block(p,rail,0,5.46,-.32,-.273,.02,2.81)
    for h,w in ((2.256,.089),(2.777,.07)):
        block(p,steel,0,5.46,-.214,-.132,h-w/2,h+w/2)
    for s in (-1,1):
        # Paired leaves flank the drum. The fanlight continues above it.
        block(p,steel,s*1.963,1.534,-.214,-.132,.018,.133)
        for u,w in ((2.687,.075),(1.953,.083),(1.227,.068),(.612,.055)):
            block(p,steel,s*u,w,-.22,-.137,2.29 if u<1 else .018,2.76)
        for u,w in ((2.33,.666),(1.577,.669),(.903,.556),(.302,.554)):
            block(p,light,s*u,w,-.23,-.202,2.28,2.75)
        for u,ink in ((1.588,glass),(2.323,light)):
            block(p,ink,s*u,.665,-.232,-.184,.114,2.223)
            for h in (.936,1.467):
                block(p,mark,s*u,.644,-.182,-.178,h,h+.026)
            handle = s*(1.858 if u<2 else 2.048)
            for h in (.79,1.26):
                block(p,rail,handle,.034,-.205,-.068,h,h+.033)
            p.lathe(bright,handle,-.061,[(sill+.757,.019),(sill+1.328,.019)],8)
    block(p,steel,0,.056,-.219,-.14,2.29,2.76)

def drum():
    p = part('15 • karusel')
    # Half-ellipse in plan. Compress the depth so the cap and threshold
    # both stay inside the projection of the surviving stone sills.
    def arc(i,w,d):
        a = i*pi/24
        return w*sin(a),-.195+d*cos(a)

    def skin(ink,start,end,lo,hi):
        a,b = start
        c,d = end
        p.face(ink,(a,b,sill+lo),(a,b,sill+hi),(c,d,sill+hi),(c,d,sill+lo))

    def band(ink,w,d,lo,hi):
        for i in range(-12,12):
            a,b = arc(i,w,d),arc(i+1,w,d)
            skin(ink,a,b,lo,hi)
            for h in (lo,hi):
                face = [(*q,sill+h) for q in (a,b,(b[0],-.299),(a[0],-.299))]
                p.face(ink,*(face if h==lo else reversed(face)))
        for s in (-1,1):
            skin(ink,(s*w,-.247+.052*s),(s*w,-.247-.052*s),lo,hi)

    band(rail,1.205,.327,-.02,.106)
    band(rubber,1.193,.319,2.075,2.122)
    band(steel,1.214,.357,2.122,2.327)
    band(bright,1.228,.37,2.327,2.355)
    # A shallow V picks out the two forward wings of the fixed rotor.
    def pane(j):
        if abs(j)>=6:
            return arc(j,1.177,.301)
        return 0,-.241

    stops = [*range(-12,-5),0,*range(6,13)]
    for i,j in zip(stops,stops[1:]):
        a,b = pane(i),pane(j)
        skin(light if i< -6 or i>=6 else glass if i<0 else (0x304450,13,0),a,b,.099,2.088)
        for h in (.936,1.467):
            skin(mark,(a[0],a[1]+.005),(b[0],b[1]+.005),h,h+.026)
    for i in (-6,0,6):
        x,v = pane(i)
        block(p,steel,x,.061,v-.036,v+.036,.085,2.09)
    for s in (-1,1):
        block(p,bright,s*1.175,.056,-.229,-.153,.086,2.106)
    block(p,rail,0,.174,.159,.178,2.18,2.247)

bpy.ops.wm.read_factory_settings(use_empty=True)
opening()
leaves()
drum()
objects = [p.finish() for p in parts]
export('LibraryEntry',objects)
if '--save' in sys.argv:
    out = ROOT/'Build'/'Library15'
    out.mkdir(parents=True,exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(out/'LibraryEntry.blend'))
