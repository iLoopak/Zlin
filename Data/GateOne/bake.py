"""Brána 1. Blender XY = Unity XZ, Z up. Stamps use the parcel frame in metres."""
import sys
from argparse import ArgumentParser
from math import sin, cos, radians, pi
from pathlib import Path

import bpy
import bmesh

DATA = Path(__file__).resolve().parents[1]
sys.path[:0] = [str(DATA/"GateOne"),str(DATA/'CornerKit'), str(DATA/'DepartmentArt')]
from kit import Part, Site, RESOURCES, METAL, STONE, ROOF, GLASS, BRICK, export
from reception import signage

# Formed ivory concrete, bottle blue, baked enamel and a line of oxidising brass.
ALABASTER = (0xdeceae, STONE, 0)
SOCK = (0x686460, 0, 0)
SILL = (0xada593, STONE, 0)
CAST = (0x384849, METAL, 0)
LIP = (0x96a7a4, METAL, 0)
BRASS = (0xc19150, METAL, .075)
SLATE = (0x1e363d, METAL, 0)
STEEL = (0x527275, METAL, 0)
LACQUER = (0xa53926, METAL, 0)
SEAL = (0x762d23, METAL, 0)
GLINT = (0xffe6bc, 0, .7)
BULB = (0xffca80, 0, 1.88)
OAK = (0xae7044, 10, .09)
LINEN = (0xf9dfaa, 0, .20)


def panel(b, ink, x, y, z, width, height, rake=0):
    """Single visible face; -Y normal, positive rake leans towards sky."""
    l, r = x-width/2, x+width/2
    low, high = z-height/2, z+height/2
    b.face(ink, (l,y-rake/2,low),(r,y-rake/2,low),(r,y+rake/2,high),(l,y+rake/2,high))


def text(b, font, ink, word, size, x, y, z, tilt=0):
    a = radians(tilt)
    label=signage(font,ink,word,word,size,b.at(x,y,z),(b.c,b.s,0),
                  (-b.s*sin(a), b.c*sin(a),cos(a)))
    # The tessellator can leave tiny side-facing slivers along a perfectly
    # straight glyph edge when moving into the survey's absolute coordinates.
    bm=bmesh.new()
    bm.from_mesh(label.data)
    slivers=[f for f in bm.faces if f.calc_area()<1e-6 and abs(f.normal.y)<.94]
    if slivers:
        bmesh.ops.delete(bm,geom=slivers,context='FACES')
        bm.to_mesh(label.data)
        label.data.update()
    bm.free()
    return label


def badge(b, font, centre, h, width):
    """Turned numeral, enamel insert. Each ring has a separate bevel."""
    last = None
    for radius,y,tone in ((1,-.076,SLATE),(1,-.183,CAST),(.964,-.217,BRASS),
                          (.91,-.217,ALABASTER),(.87,-.196,SEAL),(.84,-.196,LACQUER)):
        ring = [(centre+width*radius*cos(j*pi/18),y,h+width*radius*sin(j*pi/18)) for j in range(36)]
        if last:
            for j in range(36):
                b.face(tone,last[j-1],last[j],ring[j],ring[j-1])
        last = ring
    b.face(LACQUER,*last)
    return text(b,font,GLINT,'1',width*1.76,centre,-.213,h+.016)


def bridge(font):
    # All parts of the overhead span live inside the original _Arch cutout.
    b = Part('Spojka • fald, strop a světlík')
    b.box((0xa4553e,BRICK,0),202.05,206.95,61.74,74.46,1.33,4.27)
    b.box(ALABASTER,202.02,206.98,61.59,74.61,4.25,4.486)
    b.box((0x686d72,ROOF,0),202.09,206.91,61.62,74.58,4.47,4.53)
    for x in (202.64,203.58,204.52,205.46,206.4):
        b.box(LIP,x-.026,x+.026,61.67,74.53,4.515,4.571)
    for y in (63,66.4,69.8,73.2):
        b.box(CAST,202.21,206.79,y-.141,y+.141,1.204,1.336)
        b.box(BULB,203.45,205.55,y-.068,y+.068,1.183,1.211)
    yield b.finish()

    for front,direction in ((61.54,1),(74.56,-1)):
        b = Part('Průchod • smalt, rozeta a čtyři dělená okna',(204.5,front),(direction,0))
        b.box(SLATE,-2.36,2.36,-.03,.22,2.17,4.16)
        for i in range(-2,2):
            x = i*1.112+.556
            warm = (i==-1 if direction<0 else i==1)
            tone = (0xffb875,GLASS,.37) if warm else (0x587381,GLASS,.04)
            panel(b,tone,x,-.044,3.2,1.084,1.77)
            if i==-2 and direction>0:
                panel(b,0x948778,x,-.051,3.562,1.086,.362)
                for j in range(3):
                    panel(b,0xb6ab8e,x,-.065,3.462+.097*j,1.079,.054)
            b.box(LIP,x-.592,x-.52,-.128,-.02,2.32,4.14)
        b.box(LIP,2.188,2.264,-.128,-.02,2.32,4.14)
        b.box(LIP,-2.214,2.214,-.109,-.02,3.692,3.768)
        b.profile(SLATE,-2.419,2.419,((-.335,1.315),(.29,1.315),(.29,2.37),(-.143,2.293)))
        b.profile(ALABASTER,-2.418,2.418,((-.38,1.332),(-.31,1.332),(-.31,1.453),(-.38,1.453)))
        b.profile(BRASS,-2.418,2.418,((-.197,2.231),(.18,2.24),(.18,2.39),(-.197,2.296)))
        yield text(b,font,GLINT,'B R Á N A',.608,0,-.268,1.842,11)
        for sign in (-1,1):
            for j in range(3):
                panel(b,BRASS,sign*(1.696+.064*j),-.311+.033*j,1.688+.14*j,.63+.128*j,.051,.01)
            # Structural strip lamps at the outside of each door reveal.
            b.box(CAST,sign*2.35-.083,sign*2.35+.083,-.198,.25,2.295,4.29)
        b.box(STEEL,-2.428,2.428,-.23,.14,4.15,4.289)
        b.box(ALABASTER,-2.442,2.442,-.26,.11,4.28,4.39)
        yield badge(b,font,0,3.221,.891)
        yield b.finish()


def shoe(b,x,h,size,leather,sole):
    """A shoe last in shallow relief; inset welt, cap, heel and two stitches."""
    profile = ((-.52,.03),(-.47,.128),(-.315,.17),(-.23,.35),(-.194,.47),
               (.17,.446),(.202,.28),(.376,.187),(.529,.16),(.579,.097),(.556,.028))
    # Front is -Y. Extrude thirteen centimetres at most; no glass quad over the shoe.
    front = [(x+size*a,-.156,h+size*z) for a,z in reversed(profile)]
    rear = [(a,-.096,z) for a,_,z in front]
    b.face(leather,*front)
    for j in range(len(front)):
        b.face(leather,front[j-1],rear[j-1],rear[j],front[j])
    b.box(sole,x-.527*size,x+.553*size,-.163,-.088,h-.015,h+.053*size)
    panel(b,0xf2daac,x,-.169,h+.061*size,1.04*size,.022)
    panel(b,0xa27b4f,x-.026*size,-.165,h+.414*size,.328*size,.037)
    for j in range(2):
        panel(b,LINEN,x+(.141+.045*j)*size,-.167,h+(.321-.064*j)*size,.125*size,.021)


def paper(b,x,h,width,height,tone,variant):
    """Folded page or screen print, not repeating placeholder text."""
    panel(b,tone,x,-.115,h,width,height)
    pale, dark = 0xffe3b2,0x243b3d
    u,v = width*.5,height*.5
    panel(b,dark,x,-.129,h+.672*v,1.62*u,.27*v)
    if variant%2:
        for i in range(3):
            panel(b,pale,x+u*(.46*i-.5),-.14,h-v*.39,u*.344,v*(.995-.181*i))
    else:
        b.face(pale,(x-.83*u,-.138,h-.78*v),(x+.83*u,-.138,h-.65*v),
               (x+.83*u,-.138,h+.39*v),(x-.83*u,-.138,h-.37*v))
        panel(b,dark,x,-.143,h-.52*v,u*1.16,v*.089)


def display(b,width,floor,role):
    # Windows are cases set into the original closed wall. There is no fake doorway.
    half = width/2-.224
    lo, hi = floor+.59,-.399
    b.box(SOCK,-half,half,-.105,.02,floor-.34,lo)
    b.box(CAST,-half,half,-.045,.009,lo,hi+.09)
    panel(b,(0x6a4834,0,.33) if role==0 else (0x345053,0,.24),0,-.058,(lo+hi)/2,
          2*half-.172,hi-lo-.14)
    b.profile(SILL,-half,half,((-.247,lo-.11),(.021,lo-.11),(.021,lo+.115),(-.247,lo+.057)))
    b.box(BRASS,-half,half,-.232,-.146,lo-.167,lo-.109)
    b.box(BULB,-half+.145,half-.145,-.143,-.052,hi-.128,hi-.077)
    for s in (-1,1):
        x=s*(half-.053)
        b.box(SLATE,x-.062,x+.062,-.213,-.026,lo+.032,hi+.025)
        panel(b,LIP,x,-.221,(hi+lo)/2,.046,hi-lo-.061)
    for x in (-half/3,half/3):
        b.box(CAST,x-.031,x+.031,-.221,-.156,lo+.031,hi-.014)
    b.box(CAST,-half,half,-.223,-.19,hi-.405,hi-.346)
    if role==0:
        # A pair of raised lasts and a third on the repair shelf.
        for j,(col,heel) in enumerate(((0xbc6436,0x2d2726),(0xfae2b9,0x53342c),(0x526c70,0xb08049))):
            x = (j-1)*half*2/3
            plinth = lo+.306+[0,.278,.099][j]
            b.box(OAK,x-.49,x+.49,-.19,-.069,plinth-.103,plinth)
            panel(b,0xe0b57a,x,-.192,plinth-.037,.974,.055)
            shoe(b,x,plinth+.02,.86 if j!=1 else .982,col,heel)
            panel(b,LINEN,x-.246,-.209,plinth-.168,.237,.108)
            # Small shoeboxes on the lower shelf, with one missing.
            for k in range(2 if j==1 else 1):
                u=x+.059+.145*k
                panel(b,0x8c3d26,u,-.113,lo+.169+.167*k,.46,.152)
                panel(b,0xe3aa70,u,-.155,lo+.219+.167*k,.49,.038)
    elif role==1:
        for j in range(3):
            for k in range(2):
                x=(j-1)*half*2/3 + (-.251 if k==0 else .251)
                h=lo+.477+(j==1)*.19+k*.035
                paper(b,x,h,.444,.579,(0xbf5340,0xdeb064,0xe7d2ab,0x87948c,0xc98552)[(2*j+k)%5],j+k)
                if j!=1:
                    paper(b,x+.037,h+.6,.396,.444,0xb98950 if k==1 else 0xc06342,k)
            b.box(OAK,(j-1)*half*2/3-.54,(j-1)*half*2/3+.54,-.205,-.074,
                  lo+.155+(j==1)*.19,lo+.22+(j==1)*.19)
    elif role==2:
        # The works side is quieter: opening times, posters and locked ticket shutter.
        for j in range(3):
            x=(j-1)*half*2/3
            if j<2:
                paper(b,x,lo+.854,.889,1.131 if j else .932,0x9c4333 if j else 0xd79c50,j)
            else:
                for k in range(3):
                    panel(b,LINEN,x,-.097,lo+.42+.37*k,.714,.314)
                    panel(b,0x465152,x,-.12,lo+.45+.37*k,.546,.061)
    else:
        for j in range(12):
            z=lo+.097+j*(hi-lo-.54)/12
            b.profile(STEEL,-half+.118,half-.118,((-.168,z),(-.098,z+.013),(-.069,z+.133),(-.107,z+.122)))
        b.box(CAST,-.18,.18,-.21,-.117,lo+.127,lo+.34)
        panel(b,BRASS,0,-.214,lo+.25,.217,.048)
    for j in range(2):
        y=-.176-j*.083
        b.box(BRASS,-half,half,y-.027,y+.027,hi+.007+j*.075,hi+.056+j*.075)


def hood(b,font,width,role):
    half=width/2-.062
    b.profile(CAST,-half,half,((-.798,-.37),(.016,-.301),(.026,.004),(-.798,-.132)))
    b.profile(LIP,-half-.018,half+.018,((-.847,-.163),(.009,-.017),(.016,.052),(-.847,-.102)))
    b.box(BULB,-half+.276,half-.276,-.719,-.582,-.405,-.351)
    for x in (-half+.142,half-.142):
        b.profile(CAST,x-.039,x+.039,((-.716,-.111),(-.597,-.106),(-.027,.641),(-.027,.72)))
    for i in range(-3,4):
        u=i*half*.248
        b.profile(STEEL,u-.03,u+.03,((-.802,-.141),(-.042,-.01),(-.042,.096),(-.802,-.053)))
    b.box(SLATE,-half,half,-.266,.018,-.117,.617)
    b.box(BRASS,-half,half,-.322,-.106,.618,.668)
    b.box(LIP,-half,half,-.339,-.094,.668,.714)
    if role>1:
        for j in (-1,0,1):
            panel(b,BRASS,0,-.27,.289+.109*j,1.271-abs(j)*.34,.04)
        return
    panel(b,LACQUER if role==0 else STEEL,0,-.284,.284,2*half-.102,.559)
    yield text(b,font,GLINT,('O B U V','T I S K')[role],.61,0,-.295,.28)
    for s in (-1,1):
        for j in range(2):
            panel(b,LINEN,s*1.416,-.295,.237+.083*j,.464,.036)


def jamb(b,width,floor,role):
    # Downpipe returns fit within the depth of the existing sill. Two distinct
    # repairs: a cast boot vs. a newer galvanised sleeve.
    edge = width/2 * (-1 if role%2==0 else 1)
    tone = CAST if role in (0,3) else STEEL
    b.lathe(tone,edge,-.213,((floor+.185,.083),(floor+.692,.083),(floor+.733,.055),
                              (3.495,.055),(3.727,.123),(3.862,.123)),8)
    for h in (floor+.68,.97,3.791):
        radius=.128 if h>3 else .095
        b.lathe(BRASS if role==0 else LIP,edge,-.213,((h-.031,radius),(h+.031,radius)),8)
    b.box(SOCK,edge-.126,edge+.126,-.28,-.091,floor-.08,floor+.242)


def cases(site,font):
    found=0
    for key,roof,ring,_ in site.parcels:
        if key!=55729297: continue
        for a,p in zip(ring[-1:]+ring[:-1],ring):
            dx,dy=a[0]-p[0],a[1]-p[1]
            width=(dx*dx+dy*dy)**.5
            x,y=(a[0]+p[0])*.5,(a[1]+p[1])*.5
            if not (4<width<5 and abs(dx/width)>.99 and abs(x-204.5)<6): continue
            north=y>68
            role=2*int(north)+int((x>204.5)!=north)
            b=Part(('Obuv • kopyta','Tisk • čerstvé vydání','Vývěska • směny','Mříž • po zavření')[role],
                   (x,y),(dx,dy))
            floor=site.grade(x,y)
            display(b,width,floor,role)
            yield from hood(b,font,width,role)
            jamb(b,width,floor,role)
            yield b.finish()
            found+=1
    assert found==4, 'Measured wall bays have changed'


def walk(site):
    from paving import Flags
    b=Flags(site,'Žulové pásy • předpolí a průchod')
    paving=(0xb6aca8,STONE,0)
    # The survey already paves the through route. Meet the recesses of the
    # wings where the original grass polygon continues beneath their walls.
    # Close the narrow unpaved seam where the square meets the garage.
    # Do not extend these over the actual planting beds farther east.
    b.rect(paving,183.08,184.06,50.04,60.8,.107)
    for l,r,z in ((183.08,184.41,63.91),(184.41,191.94,62.31),(191.94,193.32,63.85),
                  (196.25,197.65,63.86),(197.65,202.10,62.1),(206.9,211.33,62.04),
                  (211.33,212.73,63.96),(215.62,217.07,64.09),(217.07,224.15,62.1)):
        b.rect(paving,l,r,60.8,z,.107)
    for l,r,z in ((183.4,191.52,74.28),(191.52,192.98,72.4),(196.04,197.46,72.49),
                  (197.46,202.1,74.18),(206.9,211.04,74.08),(211.04,212.26,72.2),
                  (215.32,216.46,72.23),(216.46,223.94,74.31)):
        b.rect(paving,l,r,z,75.2,.107)
    # A formerly trenched service run follows the downpipe. Match whole
    # replacement slabs to the actual bond rather than crossing their joints.
    for x,z,n,tone in ((198,61.32,1,0x988e86),(197.9,61.01,2,0xa2998c),
                       (197.97,60.52,1,0xaba197),(198.18,60.15,2,0xbfbab0),
                       (199.47,60.18,1,0xa19995),(199.88,59.81,2,0xbfb8af),
                       (200.93,59.79,1,0xcac1b2),(201.24,60.25,1,0xa59c91),
                       (200.63,59.47,1,0xa9a09a),(200.44,59.12,2,0xa69d96),
                       (200.54,58.65,1,0x99928a),(200.41,58.15,2,0xada39a),
                       (210.44,61.41,2,0xa09486),(210.73,61.0,1,0xbdb6a9),
                       (211.14,60.58,2,0xa79d91),(211.84,60.14,1,0xaca298),
                       (199.3,75.03,1,0xa5a39b),(199.44,75.48,2,0x9d9389),
                       (199.87,75.91,1,0xbbb5b0),(199.91,76.21,1,0x999793),
                       (209.28,74.88,3,0xb4a592),(209.92,75.44,1,0xa99e97)):
        b.flags(tone,x,z,n)
    # Bonded-in service run to the existing square lantern. A thin cast
    # socket is part of the ground, not the movable / breakable lamp.
    for x,z,n,tone in ((201.19,57.85,1,0xa69b8c),(201.43,57.45,1,0xbfb8ae),
                       (201.61,57.04,2,0xa69e95),(201.92,56.59,1,0xaea195),
                       (201.96,56.25,1,0x9b9088),(201.91,55.91,2,0xb4a49a),
                       (201.67,55.31,2,0x9e938a),
                       (191.24,56.95,2,0xafa397),(192.01,56.58,2,0xbfb4a6),
                       (191.67,57.25,2,0xb1a496),(192.76,57.23,1,0xa79d90)):
        b.flags(tone,x,z,n)
    for x,z in ((202,55.6),(222,56)):
        b.socket(x,z)
    # The measured tree on the left emerges through an iron grille.
    b.tree_grille(188.37,57.61)

    # A pair of stone bands is visible even under the bridge's overhead cut.
    # Broken joints follow the length of the walk, not the road markings.
    for s in (-1,1):
        x=204.5+1.714*s
        for i in range(19):
            z=60.4+i*.8
            tone=0x938776 if i in (0,3,15) else 0x897f75
            b.rect((tone,STONE,0),x-.195,x+.195,z+.006,z+.794,.115)
        b.rect((0xb4a187,METAL,0),x-.039,x+.039,60.41,75.59,.122)
        for z,sign in ((60.4,-1),(75.6,1)):
            for a,c,r in ((.196,.92,.19),(.995,1.58,.116)):
                x0=x+s*a
                x1=x+s*c
                y=z+sign*r/2
                b.rect((0x908578,STONE,0),min(x0,x1),max(x0,x1),y-r/2,y+r/2,.116)
    # Stone threshold at either lip, and one cast channel across the front apron.
    for z in (60.56,75.44):
        b.rect((0x9c9081,STONE,0),203.0,206,z-.137,z+.137,.115)
        b.rect((0xc9b78e,METAL,0),203.0,206,z-.036,z+.036,.123)
    for x in (202.98,204.50,206.02):
        b.grating(x,59.80,1.503,.201,18)
    for x in (197.95,211.06):
        b.grating(x,61.37,.437,.342,5)
    b.cleanout(200.77,58.33,.306)
    b.cleanout(199.97,76.09,.233)
    yield b.finish()

    # A few wind-carried leaves caught in the grille, one piece of folded newsprint.
    b=Part('Hrana roštu • listy a skládanka')
    for x,y,a in ((197.89,61.27,1.1),(202.46,59.78,-.44),(202.32,59.97,.23),
                  (206.54,59.85,-.54),(206.69,59.74,.94),(206.81,59.64,-.39),(211.14,61.44,.48)):
        q=site.grade(x,y)+.139
        def leaf(u,v,h):
            return x+cos(a)*u-sin(a)*v,y+sin(a)*u+cos(a)*v,q+h
        tip,stem,rib=leaf(-.099,0,0),leaf(.091,0,.002),leaf(0,0,.014)
        left,right=leaf(-.021,-.054,-.008),leaf(.016,.039,-.012)
        for tone,a,c in ((0xc38338,tip,left),(0xd79540,left,stem),(0x99432c,stem,right),(0xa85932,right,tip)):
            b.face(tone,a,c,rib)
    x,z=209.58,61.25
    g=site.grade(x,z)+.123
    b.face(0xdacdb2,(x,z,g),(x+.245,z-.083,g),(x+.304,z+.087,g+.019),(x+.061,z+.158,g+.018))
    b.face(0x998f75,(x+.061,z+.158,g+.018),(x+.304,z+.087,g+.019),
           (x+.341,z+.208,g),(x+.118,z+.239,g))
    b.face(0x724537,(x+.038,z+.047,g+.012),(x+.249,z-.021,g+.011),
           (x+.263,z+.031,g+.018),(x+.063,z+.089,g+.018))
    yield b.finish()


def main():
    parser=ArgumentParser()
    parser.add_argument('--blend',type=Path)
    args=parser.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
    bpy.ops.wm.read_factory_settings(use_empty=True)
    font=bpy.data.fonts.load(str(RESOURCES/'Dispecink'/'BarlowCondensed_700Bold.ttf'))
    site=Site()
    parts=[*bridge(font), *cases(site,font), *walk(site)]
    export('GateOne',parts)
    if args.blend:
        args.blend.parent.mkdir(parents=True,exist_ok=True)
        bpy.ops.wm.save_as_mainfile(filepath=str(args.blend.resolve()),compress=True)


if __name__=='__main__':main()
