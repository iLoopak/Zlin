"""One fixed double stand at 14. Blender X,Y,Z = district X,Z,height in metres."""
import sys
from math import cos, sin, pi, tau, atan
from pathlib import Path
import bpy
from mathutils import Vector

HERE = Path(__file__).resolve().parent
sys.path[:0] = [str(HERE), str(HERE.parent/'CornerKit'), str(HERE.parent/'Shopfronts')]
from kit import Part, export, METAL
from lot import Tile

X, Z = 160.35, 216.28
R = .35
TYRE = 0x242632
RIM = (0xb4bab6, METAL, 0)
STEEL = (0x666f74, METAL, 0)
DARK = (0x313943, METAL, 0)
PETROL = (0x207579, METAL, 0)
HONEY = (0xd79540, METAL, 0)
LEATHER = 0x713e2c
RACK = (0x566967, METAL, 0)


def tube(b, ink, radius, *points, n=7, caps=True):
    """Sweep circular sections with a shared mitre at each bend."""
    path = list(map(Vector, points))
    edges = [(q-p).normalized() for p,q in zip(path,path[1:])]
    u = edges[0].orthogonal().normalized()
    for i,p in enumerate(path):
        t = (edges[max(0,i-1)] + edges[min(i,len(edges)-1)]).normalized()
        v = t.cross(u).normalized()
        u = v.cross(t)
        ring = [tuple(p+radius*(u*cos(tau*j/n)+v*sin(tau*j/n))) for j in range(n)]
        if i:
            for j in range(n):
                b.face(ink, prev[j-1],prev[j],ring[j],ring[j-1])
        elif caps:
            b.face(ink,*reversed(ring))
        prev = ring
    if caps:
        b.face(ink,*ring)


def wheel(b, x, step):
    # The black crown, sidewalls and bright rim share one closed radial profile.
    side = 0xc49966 if step else 0x42464a
    section = [(.293,-.012,RIM),(.311,-.017,side),(.319,-.024,side),
               (.334,-.026,TYRE),(R,-.012,TYRE),(R,.012,TYRE),
               (.334,.026,side),(.319,.024,side),(.311,.017,RIM),(.293,.012,STEEL)]
    def point(r,y,a):
        return x+r*cos(a),y,R+r*sin(a)
    for i in range(33):
        row = [point(r,y,tau*(i%32)/32) for r,y,_ in section]
        if i:
            for j in range(len(row)):
                b.face(section[j-1][2],prev[j-1],prev[j],row[j],row[j-1])
        prev = row
    tube(b,STEEL,.031,(x,-.065,R),(x,.065,R),n=10)
    for i in range(16):
        a = tau*i/16 + pi/32
        s = (-1)**i
        tube(b,DARK,.0052,point(.022,.032*s,a+s*.78),point(.297,0,a),n=3,caps=False)
    # Rolled mudguards, with a pair of wire stays.
    if step:
        a0,a1 = (.54,3.32) if x<0 else (-.11,2.58)
        for i in range(15):
            a = a0+(a1-a0)*i/14
            row = [point(r,y,a) for r,y in ((.37,-.032),(.38,-.026),(.38,.026),(.37,.032))]
            if i:
                for j in range(4):
                    b.face(HONEY,prev[j-1],prev[j],row[j],row[j-1])
            else:
                b.face(HONEY,*reversed(row))
            prev = row
        b.face(HONEY,*row)
        for s in (-1,1):
            tube(b,STEEL,.005,(x,.051*s,R),point(.376,.029*s,a1-.08 if x<0 else a0+.17),n=4)


def saddle(b, h, leather):
    # A pinched nose, broad rear and a welt below the cushion.
    outline = [(-.14,-.055),(-.10,-.087),(-.04,-.086),(.055,-.033),
               (.122,-.025),(.138,0),(.122,.025),(.055,.033),(-.04,.086),
               (-.10,.087),(-.14,.055),(-.15,0)]
    for scale,dz,ink in ((.8,-.055,DARK),(1,-.027,DARK),(.99,0,leather),(.82,.012,leather)):
        row = [(-.235+x*scale,y*scale,h+dz) for x,y in outline]
        if dz==-.055:
            b.face(ink,*reversed(row))
        else:
            for j in range(len(row)):
                b.face(ink,prev[j-1],prev[j],row[j],row[j-1])
        prev = row
    b.face(leather,*row)


def basket(b):
    def hoop(z,x,y):
        return [(.57+i*x,j*y,z) for i,j in ((-1,-1),(1,-1),(1,1),(-1,1))]
    bottom,top = hoop(.795,.122,.138),hoop(.995,.158,.185)
    b.box(DARK,.447,.693,-.14,.14,.785,.799)
    for row in (top,hoop(.88,.138,.158)):
        for p,q in zip(row[-1:]+row,row):
            tube(b,DARK,.009,p,q,n=5)
    for j in range(4):
        for i in range(5):
            def bar(row):
                return Vector(row[j-1]).lerp(Vector(row[j]),i/5)
            tube(b,DARK,.005,bar(bottom),bar(top),n=4,caps=False)
    for s in (-1,1):
        tube(b,STEEL,.009,(.54,.06*s,R),(.58,.12*s,.79))
    tube(b,DARK,.014,(.32,0,.826),(.46,0,.795))


def bicycle(site, step):
    sign = 1 if step else -1
    cx = X+sign*1.065
    b = Part('Medová • košík' if step else 'Petrolejová • nosič',(cx,Z),(sign,0))
    paint = HONEY if step else PETROL
    trim = LEATHER if step else TYRE
    for x in (-.54,.54):
        wheel(b,x,step)
    bb, seat, neck, crown = (-.095,0,.285),(-.214,0,.811),(.295,0,.887),(.35,0,.753)
    tube(b,paint,.022,bb,seat)
    tube(b,paint,.029,crown,neck)
    tube(b,RIM,.031,(.31,0,.85),(.305,0,.862))
    if step:
        tube(b,paint,.030,bb,(-.025,0,.333),(.019,0,.409),crown,n=9)
        tube(b,paint,.016,(-.137,0,.465),(.012,0,.485),(.093,0,.542),(.33,0,.80))
        basket(b)
    else:
        tube(b,paint,.024,bb,crown)
        tube(b,paint,.020,seat,(.314,0,.84))
        for s in (-1,1):
            tube(b,DARK,.011,(-.54,s*.057,R),(-.7,s*.063,.75),(-.33,s*.063,.75),(-.21,s*.02,.78))
            tube(b,DARK,.009,(-.54,s*.057,R),(-.405,s*.063,.75))
        for x in (-.69,-.55,-.4):
            tube(b,DARK,.01,(x,-.063,.75),(x,.063,.75))
        b.box(0xb83c2e,-.727,-.699,-.047,.047,.69,.75)
    for s in (-1,1):
        tube(b,paint,.014,(-.54,s*.055,R),(-.23,s*.048,.34),bb)
        tube(b,paint,.013,(-.54,s*.055,R),(-.31,s*.046,.695),seat)
        tube(b,paint,.017,(.54,s*.054,R),(.466,s*.051,.434),(.37,s*.051,.736),crown)
    h = .938 if step else .989
    tube(b,RIM,.016,(-.207,0,.79),(-.244,0,h-.032))
    saddle(b,h,trim)
    # Swept town bars versus a low, nearly straight bar.
    yoke = (.327,0,1.016) if step else (.383,0,.965)
    tube(b,RIM,.016,neck,(.279,0,yoke[2]-.028),yoke)
    for s in (-1,1):
        x,y,z = yoke
        end = (.19,.298*s,1.104) if step else (.347,.304*s,.985)
        grip = (.273,.216*s,1.094) if step else (.366,.195*s,.982)
        tube(b,RIM,.013,yoke,(x,.105*s,z),(x-.007,.156*s,grip[2]),grip,end)
        tube(b,trim,.021,grip,end)
        tube(b,DARK,.008,grip,(grip[0]+.053,s*.218,grip[2]-.024),(end[0]+.054,s*.291,end[2]-.032),n=5)
    tube(b,DARK,.038,(.345,0,.77),(.419,0,.784))
    tube(b,0xf6d8a4,.031,(.417,0,.784),(.429,0,.786))
    # Offset chain and cranks leave the rear wheel open.
    tube(b,DARK,.091,(-.095,-.078,.285),(-.095,-.055,.285),n=16)
    tube(b,STEEL,.069,(-.095,-.081,.285),(-.095,-.077,.285),n=14)
    tube(b,STEEL,.046,(-.54,-.076,R),(-.54,-.054,R),n=10)
    for s in (-1,1):
        tube(b,DARK,.007,(-.54,-.068,R+s*.043),(-.095,-.068,.285+s*.086),n=4)
        pedal = (-.095+s*.122,s*.092,.285+s*.103)
        tube(b,STEEL,.015,bb,(-.095,s*.092,.285),pedal)
        x,y,z = pedal
        b.box(TYRE,x-.049,x+.049,y-.055+s*.048,y+.055+s*.048,z-.016,z+.016)
    # A coated shackle loops the seat tube to the stand crossbar.
    tube(b,0x353239,.013,(-.235,-sign*.047,.597),(-.235,sign*.209,.597),
         (-.118,sign*.209,.483),(-.118,-sign*.047,.483),(-.235,-sign*.047,.597),n=6)
    # Pitch each complete bicycle rigidly between its tyre contacts.
    lo,hi = [site.grade(cx+sign*x,Z)+.1 for x in (-.54,.54)]
    a = atan((hi-lo)/1.08)
    b.points = {(cx+(x-cx)*cos(a)-sign*z*sin(a),y,
                 (lo+hi)/2+sign*(x-cx)*sin(a)+z*cos(a)):i for (x,y,z),i in b.points.items()}
    return b.finish()


def stand(site):
    b = Part('Stojan • 14',(X,Z+.153))
    b.box(RACK,-1.47,1.47,-.035,.035,.022,.073)
    for cx in (-1.065,1.065):
        for x in (cx-.36,cx+.36):
            b.lathe(STEEL,x,0,[(-.005,.086),(.017,.086),(.034,.061)])
        tube(b,RACK,.023,(cx-.36,0,.54),(cx+.36,0,.54))
        path = [(cx-.36,0,.06)]
        for s in (-1,1):
            for i in range(5):
                a = (pi/2 if s>0 else pi)-i*pi/8
                path.append((cx+s*.246+.114*cos(a),0,.682+.114*sin(a)))
        path.append((cx+.36,0,.06))
        tube(b,RACK,.029,*path,n=9)
        for s in (-1,1):
            tube(b,RIM,.031,(cx+s*.36,0,.605),(cx+s*.36,0,.65))
    b.points = {(x,y,z+.1+site.grade(x,y)):i for (x,y,z),i in b.points.items()}
    return b.finish()


bpy.ops.wm.read_factory_settings(use_empty=True)
north = Tile('North',extras=True)
parts = [stand(north),bicycle(north,False),bicycle(north,True)]
export('CycleRack',parts)
if '--preview' in sys.argv:
    from preview import render
    render(north,parts,X,Z)
