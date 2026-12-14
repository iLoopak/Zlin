"""Kavárna Ranní | bespoke storefront and cutaway in the existing tenancy's local metres.

Blender (x,y,z) here = local Unity (x,z,height). +y faces the street; the viewer
sees *decreasing* x towards the right. Neither mesh encodes collision or routes.
"""
from argparse import ArgumentParser
from math import cos, sin, pi
from pathlib import Path
import sys

import bpy

DATA = Path(__file__).resolve().parents[1]
sys.path[:0] = [str(DATA / 'CornerKit'), str(DATA / 'DepartmentArt')]
from kit import Part, RESOURCES, METAL, STONE, GLASS, export
from reception import signage

PETROL = (0x164844, METAL, 0)
PATINA = (0x3f736d, METAL, 0)
IRON = (0x26373a, METAL, 0)
BRASS = (0xcb934d, METAL, .1)
COPPER = (0x99512e, METAL, 0)
ALU = (0x9bada7, METAL, 0)
STONE_LIP = (0xd9c7a6, STONE, 0)
BASE = (0x776b5e, STONE, 0)
ENAMEL = (0x10332f, METAL, 0)
PEARL = (0xffe6af, 0, .74)
SUN = (0xffac43, 0, .59)
MILK = (0xffd69a, 0, 1.8)


def panel(b, tone, x, y, h, width, height):
    """Flush graphic, normal +Y, no hidden second solid or transparent decal."""
    l, r, a, c = x - width/2, x + width/2, h - height/2, h + height/2
    b.face(tone, (r,y,a), (l,y,a), (l,y,c), (r,y,c))


def collar(b, x, h, sections, count=32):
    """Turned circular bezel viewed from the street; depth runs along +Y."""
    prev = None
    for y, r, tone in sections:
        row = [(x-r*cos(i*2*pi/count), y, h+r*sin(i*2*pi/count)) for i in range(count)]
        if prev is not None:
            for i in range(count):
                b.face(tone, prev[i-1], prev[i], row[i], row[i-1])
        prev = row
    b.face(tone, *row)


def sunrise(b, x, y, h, r):
    # The half-disc is repeated at different scales on enamel, menu and framed print.
    b.face(SUN, *((x-r*cos(i*pi/16), y, h+r*sin(i*pi/16)) for i in range(17)))
    for i in range(9):
        a = (i+.5)*pi/9
        b.face(PEARL, *((x-r*d*cos(t), y, h+r*d*sin(t))
                        for t,d in [(a-.049,1.21),(a-.041,1.75),(a+.041,1.75),(a+.049,1.21)]))
    for j,w in enumerate((3.36, 2.67, 1.79)):
        panel(b, BRASS, x, y, h-r*(.22+.29*j), w*r, .121*r)


def front_wings(b):
    # Original blocked red-brick end walls (x 5.74..8 and 23..24.495) remain.
    for left,right in ((5.74,7.99),(23.01,24.495)):
        b.box(BASE, left,right, -8.97,-8.895, .02,.46)
        b.profile(STONE_LIP, left,right, ((-8.99,.436),(-8.842,.436),(-8.842,.496),(-8.99,.554)))
        b.box(IRON, left,right, -8.985,-8.823, 4.99,5.123)
        b.box(STONE_LIP, left,right, -8.982,-8.736, 5.108,5.244)
        edge = left+.06 if left < 8 else right-.06
        b.box(STONE_LIP, edge-.081,edge+.081, -8.99,-8.87, .46,5.12)
        # Cast-iron downpipes, boot and jointed copper collector.
        x = right-.134 if left < 8 else left+.149
        b.lathe(PATINA,x,-8.881,((.121,.075),(.641,.075),(.677,.053),(4.728,.053),
                                 (4.812,.119),(4.972,.119),(4.996,.128)),10)
        for h in (.63,1.99,3.54,4.939):
            b.lathe(BRASS,x,-8.881,((h-.029,.086 if h<4 else .129),(h+.029,.086 if h<4 else .129)),10)

    # Sun above a recessed pastry display on the exposed eastern return.
    x = 6.812
    b.box(BASE, x-.877,x+.877, -8.98,-8.882, 2.58,4.697)
    b.box(ENAMEL, x-.826,x+.826, -8.939,-8.837, 2.625,4.651)
    for h in (2.78,4.488):
        panel(b, BRASS, x,-8.823,h,1.312,.027)
    collar(b,x,3.625,((-8.84,.77,IRON),(-8.756,.77,COPPER),(-8.712,.734,BRASS),
                     (-8.712,.696,PEARL),(-8.734,.671,ENAMEL)))
    sunrise(b,x,-8.721,3.522,.344)
    # Shelves, paper-wrapped loaves and a folded cloth valance.
    b.box(IRON,x-.824,x+.824,-8.98,-8.855,.64,2.472)
    panel(b,(0x6a4830,0,.26), x,-8.841,1.545,1.456,1.62)
    for sign in (-1,1):
        a=x+sign*.777
        b.box(PETROL,a-.048,a+.048,-8.903,-8.762,.663,2.459)
    for i,h in enumerate((.807,1.34,1.875)):
        b.box(BRASS,x-.738,x+.738,-8.907,-8.736,h-.078,h-.017)
        b.box(MILK,x-.671,x+.671,-8.821,-8.764,h+.401,h+.433)
        for j in range(4-i):
            u=x-.526+i*.154+j*.355
            b.lathe((0xb0784d,0,.1),u,-8.802,((h,.101),(h+.19,.115),(h+.249,.079),
                                               (h+.275,.093),(h+.295,.066)),6)
            panel(b,0xefd1a2,u,-8.682,h+.142,.111,.088)
    for i in (-1,1):
        a=x+i*.253
        b.box(IRON,a-.024,a+.024,-8.76,-8.657,.723,2.381)
    b.profile(PETROL,x-.905,x+.905,((-8.98,2.451),(-8.555,2.31),(-8.555,2.408),(-8.98,2.56)))
    b.box(BRASS,x-.915,x+.915,-8.575,-8.531,2.298,2.344)
    b.profile(STONE_LIP,x-.91,x+.91,((-8.99,.581),(-8.626,.581),(-8.639,.692),(-8.99,.747)))
    # An air intake is set into the narrower western return.
    b.box(IRON,23.338,24.253,-8.978,-8.839,1.363,4.291)
    for j in range(13):
        h=1.478+j*.209
        b.profile(PATINA,23.389,24.205,((-8.866,h+.071),(-8.74,h-.04),(-8.74,h),(-8.866,h+.119)))
    b.box(STONE_LIP,23.295,24.294,-8.985,-8.667,1.302,1.387)


def canvas(b,x):
    """Tensioned cloth in five tangents, bound edge and die-cut scalloped skirt."""
    for side in (-1,1):
        u=x+side*1.556
        b.box(PETROL,u-.052,u+.052,-8.898,-8.678,2.189,3.089)
        b.profile(BRASS,u-.031,u+.031,((-8.745,2.219),(-7.811,2.579),(-7.841,2.642),(-8.745,2.292)))
        b.profile(IRON,u-.035,u+.035,((-8.74,3.014),(-7.81,2.542),(-7.81,2.601),(-8.74,3.071)))
    b.box(IRON,x-1.719,x+1.719,-8.87,-8.661,3.051,3.182)
    b.box(BRASS,x-1.734,x+1.734,-8.769,-8.581,3.164,3.211)
    b.box(COPPER,x-1.714,x+1.714,-7.849,-7.782,2.546,2.597)
    for i in range(17):
        u0=x-1.699+i*.2
        u1=u0+.2
        tone = (0xf9daa1,0,.096) if i%4==0 else (0x175956 if i%4==2 else 0x20665f,0,.029)
        slope = [(-8.723,3.151),(-8.453,3.066),(-8.156,2.94),
                 (-7.943,2.813),(-7.81,2.682),(-7.764,2.559)]
        for p,q in zip(slope,slope[1:]):
            b.face(tone,(u0,*p),(u1,*p),(u1,*q),(u0,*q))
            b.face(tone, *((u,d,h-.016) for u,(d,h) in [(u0,q),(u1,q),(u1,p),(u0,p)]))
        edge = [(u0+.2*t,-7.764,2.415-.073*sin(pi*t)) for t in (0,.25,.5,.75,1)]
        b.face(tone, (u1,-7.764,2.56), *reversed(edge), (u0,-7.764,2.56))
        for p,q in zip(edge,edge[1:]):
            b.face(BRASS,q,p,(p[0],p[1],p[2]+.019),(q[0],q[1],q[2]+.019))
    for side in (-1,1):
        x1=x+side*1.7
        pts=[(x1,*p) for p in slope]+[(x1,-8.729,2.992)]
        b.face(PETROL,*(reversed(pts) if side==1 else pts))


def marquee(b,font):
    # Canted, rounded porcelain fascia: readable even from the elevated camera.
    angle=pi*.137
    def at(x,h,d=0):
        return 10.82-x, -8.145-h*sin(angle)+d*cos(angle), 3.141+h*cos(angle)+d*sin(angle)
    b.profile(IRON,9.72,11.948,((-8.941,2.778),(-8.015,2.778),(-8.349,3.436),(-8.941,3.352)))
    b.box(BRASS,9.69,11.986,-8.896,-8.018,2.744,2.79)
    b.box(MILK,10.067,11.913,-8.416,-8.302,2.731,2.753)
    prev=None
    for r,depth,tone in ((.148,-.103,0), (.148,.037,COPPER),
                         (.121,.072,BRASS), (.093,.072,PEARL), (.064,.046,ENAMEL)):
        row=[at(sx*1.117+r*cos((j+k/4)*pi/2), sy*.248+r*sin((j+k/4)*pi/2),depth)
             for j,(sx,sy) in enumerate(((1,1),(-1,1),(-1,-1),(1,-1))) for k in range(5)]
        if prev is not None:
            for i in range(len(row)):
                b.face(tone,prev[i-1],prev[i],row[i],row[i-1])
        else:
            b.face(IRON,*reversed(row))
        prev=row
    b.face(ENAMEL,*row)
    # Small hardware shadows beneath the contrasting handrail and keyed door reveals.
    for s in (-1,1):
        u = 11+s*.981
        b.box(PETROL,u-.059,u+.059,-8.861,-8.753,.192,2.809)
        b.box(BRASS,u-.022,u+.022,-8.765,-8.73,.218,2.742)
        v = 11+s*1.116
        b.box(IRON,v-.156,v+.156,-8.882,-8.697,1.85,2.575)
        b.box(BRASS,v-.133,v+.133,-8.712,-8.523,2.122,2.206)
        b.lathe(MILK,v,-8.514,((1.973,.091),(2.018,.128),(2.419,.128),(2.448,.097)),12)
        for h in (1.986,2.412):
            b.lathe(PETROL,v,-8.514,((h-.064,.152),(h,.158),(h+.043,.105)),12)
        for k in (-1,1):
            b.box(BRASS,v+k*.102-.013,v+k*.102+.013,-8.447,-8.412,2.01,2.389)
        b.box(BRASS,8.905+s*.69,8.945+s*.69,-8.879,-8.739,.683,2.677)
    # Etched glass and small enamel address plaque between the planter and lamp.
    b.box(PETROL,8.302,9.552,-8.91,-8.758,.79,2.665)
    panel(b,(0x365450,0,.13),8.928,-8.745,1.734,1.083,1.617)
    for i,w in enumerate((.56,.814,.719,.821,.438)):
        panel(b,PEARL,8.928,-8.724,1.963-.143*i,w,.044)
    sunrise(b,8.928,-8.717,2.208,.114)
    b.box(IRON,10.118,11.882,-8.847,-8.365,.179,.19)
    for k in range(11):
        u=10.198+k*.16
        b.box(BRASS,u-.016,u+.016,-8.822,-8.389,.189,.196)
    return signage(font, (0xffe6bc,0,1.19), 'Lit porcelain lettering', 'R A N N Í',
                   .668, at(0,-.013,.065), (-1.213,0,0), (0,-sin(angle),cos(angle)))


def wall_prints(b):
    # Five connected views of the Zlín valley, cut in the same paper palette.
    for j in range(5):
        x=9.5+3*j
        panel(b, (0x214444,0,.08),x,-17.522,1.93,.954,1.072)
        if j==1:
            sunrise(b,x,-17.515,2.014,.221)
        for layer,col in enumerate((0xce8545,0x9a482c,0x443329)):
            y=-17.505+layer*.009
            def height(i):
                t=j*5+i
                return 1.945-.126*layer + .14*cos(t*.829+layer*.78)+.068*sin(t*.4+.61)
            for i in range(5):
                u=x-.474+i*.1896
                b.face(col,(u,y,height(i)),(u+.1896,y,height(i+1)),(u+.1896,y,1.397),(u,y,1.397))
        if j in (0,2,4):
            for i in range(3):
                u=x-.244+i*.243
                top=1.989+.18*((i+j)%3)
                panel(b,0xf2c178,u,-17.477,(top+1.58)*.5,.206,top-1.58)
                for k in range(3):
                    panel(b,0x483633,u,-17.466,top-.074-k*.102,.159,.059)
        elif j==3:
            collar(b,x-.106,2.186,((-17.515,.138,0),(-17.51,.138,PEARL)),16)


def details(b,font):
    # The chalkboard and pots are the only freestanding pieces. Their extents
    # already have gameplay blockers. Fit all hardware inside those footprints.
    b.lathe(BRASS,13.45,-8.085,((1.173,.069),(1.254,.064)),10)
    # Same slant as Forms.Box shift=-.158 across a height of .844.
    def board_y(h):
        return -7.8035-(h-.291)*.158/.844+.006
    for i,w in enumerate((.438,.337,.451,.235)):
        h=.659-i*.072
        panel(b,0xf7deab,13.45,board_y(h),h,w,.023)
    for x in (8.69,17.02):
        b.lathe(PATINA,x,-8.137,((.248,.286),(.319,.301),(.337,.292)),12)
        b.lathe(BRASS,x,-8.137,((.608,.332),(.646,.346)),18)
    # Spun shades hang on the same live bulbs and stay visible on roof cut.
    for x in (10,14,18,22):
        for y in (-11,-15):
            b.lathe(PETROL,x,y,((2.61,.297),(2.652,.303),(2.679,.247),
                                  (2.789,.124),(2.842,.071),(2.872,.068)),12)
            b.lathe(BRASS,x,y,((2.595,.297),(2.623,.305)),12)
            b.lathe(IRON,x,y,((3.216,.066),(3.259,.086),(3.287,.038)),8)
    return signage(font,PEARL,'Chalkboard','KÁVA',.214,(13.45,board_y(.901),.901),
                   (-1,0,0),(0,-.158/.844,1))


def street(font):
    b=Part('Ranní | persistent shopfront, apron and returns')
    front_wings(b)
    for x in (13.83,17.5,21.17):
        canvas(b,x)
        b.box(PETROL,x-1.679,x+1.679,-8.882,-8.696,.445,.589)
        b.profile(BRASS,x-1.692,x+1.692,((-8.849,.619),(-8.632,.607),(-8.632,.654),(-8.849,.679)))
        b.box(BRASS,x-1.658,x+1.658,-8.764,-8.708,2.008,2.046)
        # Brass safety bands on the shop windows, outside the actual glazing.
        for h in (1.141,1.201):
            panel(b,BRASS,x,-8.804,h,3.273,.021)
    for x in (8,15.67,19.33,23):
        b.box(BASE,x-.149,x+.149,-8.93,-8.754,.028,.494)
        b.box(BRASS,x-.151,x+.151,-8.854,-8.728,.47,.534)
        b.box(PETROL,x-.071,x+.071,-8.855,-8.769,.529,3.291)
        b.box(STONE_LIP,x-.164,x+.164,-8.902,-8.686,2.949,3.208)
    b.box(PETROL,7.928,23.086,-8.955,-8.737,3.225,3.378)
    b.box(BRASS,7.91,23.101,-8.972,-8.677,3.339,3.391)
    letters=marquee(b,font)
    wall_prints(b)
    chalk=details(b,font)
    return [b.finish(),letters,chalk]


def upper_storey(b):
    # A true shadow gap: glass .21 m behind the sill; narrower upper casements.
    b.box((0xa44b33,0,0),7.968,23.032,-18.022,-8.972,3.349,5.235)
    b.box(IRON,7.925,23.075,-9.084,-8.727,3.39,3.457)
    for i in range(7):
        x=8.03+2.49*i
        b.profile(STONE_LIP,x-.084,x+.084,((-9.014,3.446),(-8.752,3.446),
                                            (-8.752,4.963),(-8.711,5.114),(-9.014,5.114)))
        b.box(BASE,x-.092,x+.092,-8.919,-8.744,3.45,3.622)
    for i in range(6):
        x=9.275+2.49*i
        b.box(IRON,x-1.153,x+1.153,-9.03,-8.888,3.67,4.989)
        # Bronze-steel reveals, alternating panes and occasional slatted blinds.
        for j in range(4):
            u=x-.8145+j*.543
            warm = (i,j) in ((0,1),(0,2),(3,0),(3,1),(5,3))
            ink = (0xe4ac68,GLASS,.879) if warm else ((0x405e6b,0x53707b,0x476776)[(i+j)%3],GLASS,.027)
            panel(b,ink,u,-8.871,4.174,.532,.826)
            # A reflected lower factory roof breaks up the continuous colour.
            h=3.958+.073*cos(i+j*1.76)
            b.face(0x33474c if not warm else 0x9d703f,
                   (u-.264,-8.864,h),(u+.264,-8.864,h+.068),
                   (u+.264,-8.864,3.752),(u-.264,-8.864,3.752))
            if (i,j) in ((2,2),(2,3),(4,0),(5,2)):
                for k in range(4 + j):
                    panel(b,0xb09d78,u,-8.837,4.538-k*.083,.531,.054)
            tilt = (i,j) in ((0,3),(2,1),(4,0),(4,1))
            if tilt:
                b.profile((0x8db0b2,METAL,.04),u-.266,u+.266,((-8.889,4.623),(-8.666,4.623),
                                                                (-8.842,4.932),(-8.889,4.932)))
                b.box(ALU,u-.267,u+.267,-8.768,-8.648,4.604,4.648)
            else:
                panel(b,(0x6f91a0,GLASS,.075),u,-8.869,4.777,.529,.298)
            if j < 3:
                b.box(ALU,u+.251,u+.292,-8.892,-8.8,3.729,4.97)
        for h in (3.716,4.592,4.95):
            b.box(ALU,x-1.129,x+1.129,-8.93,-8.805,h-.024,h+.024)
        for s in (-1,1):
            u=x+s*1.104
            b.box(PATINA,u-.036,u+.036,-8.948,-8.787,3.676,4.979)
        b.profile(STONE_LIP,x-1.153,x+1.153,((-9.02,3.602),(-8.643,3.602),(-8.643,3.685),(-9.02,3.744)))
        b.box(IRON,x-1.159,x+1.159,-8.871,-8.714,3.56,3.606)
    b.box(IRON,7.91,23.09,-9.19,-8.638,5.027,5.116)
    b.profile(STONE_LIP,7.872,23.128,((-9.2,5.09),(-8.654,5.09),(-8.513,5.179),(-8.513,5.266),(-9.2,5.266)))
    b.box(PATINA,7.854,23.146,-9.267,-8.485,5.264,5.325)
    b.box(IRON,7.968,23.032,-18.043,-8.605,5.188,5.305)
    # Standing-seam zinc trays. Folded seams are real silhouettes, not UV lines.
    for i in range(18):
        x=8.01+i*.832
        b.box((0x555f65 if i%3 else 0x515c63,METAL,0),x,x+.83,-18.022,-8.69,5.302,5.33)
        b.box((0x72817e,METAL,0),x,x+.032,-18.026,-8.716,5.321,5.367)
    b.box(IRON,7.94,23.061,-8.8,-8.553,5.283,5.451)
    b.box(PATINA,7.919,23.072,-8.829,-8.521,5.444,5.49)


def lantern(b, left, n, y):
    """Barrel lights, riveted zinc aprons, vent stools and shaped rib end panels."""
    step=.937
    right=left+n*step
    b.box(IRON,left-.24,right+.24,y-1.971,y+1.971,5.321,5.382)
    b.box((0x8a8880,METAL,0),left-.142,right+.142,y-1.849,y+1.849,5.371,5.586)
    b.box(PATINA,left-.168,right+.168,y-1.892,y+1.892,5.577,5.652)
    profile=[(y+1.749*sin(k*pi/14),5.622+.83*cos(k*pi/14)) for k in range(-6,7,2)]
    for j in range(n):
        u=left+j*step
        for k,(p,q) in enumerate(zip(profile,profile[1:])):
            tone=(0x3c545d,0x527580,0x719ba3,0x91b3b0,0x638d95,0x3d5a62)[k]
            if j in (0,n-1) and k==4:
                tone=0x45646c
            b.face((tone,METAL,.032),(u,*p),(u+step,*p),(u+step,*q),(u,*q))
        b.box(IRON,u+.095,u+.85,y+1.844,y+1.858,5.405,5.542)
        b.box(ALU,u+.135,u+.796,y+1.851,y+1.875,5.469,5.496)
    for k in (0,2,4,6):
        d,h=profile[k]
        lo = 5.631 if k in (0,6) else h-.016
        b.box(PATINA,left-.091,right+.091,d-.041,d+.041,lo,h+.051)
    for i in range(n+1):
        x=left+i*step
        if i in (0,n):
            # Solid spandrel only at the two ends of the barrel.
            b.profile(IRON,x-.053,x+.053,[*reversed(profile),(y-1.713,5.62),(y+1.713,5.62)])
        outline=[(d,h+.065) for d,h in reversed(profile)]+[(d,h-.026) for d,h in profile]
        b.profile(ALU if i not in (0,n) else PATINA,x-.043,x+.043,outline)


def extractor(b):
    # The short barrel gives up its last bay to the coffee roaster's weather hood.
    x,y=21.514,-13.603
    b.box(IRON,x-1.024,x+1.024,y-1.058,y+1.058,5.323,5.429)
    b.box(BASE,x-.878,x+.878,y-.913,y+.913,5.427,5.791)
    b.box(PATINA,x-.937,x+.937,y-.962,y+.962,5.778,5.863)
    b.lathe(IRON,x,y,((5.861,.744),(5.986,.744),(6.057,.623),(6.37,.623)),24)
    for k in range(12):
        a=k*pi/6
        u=x+.614*cos(a)
        v=y+.614*sin(a)
        b.box(ALU,u-.026,u+.026,v-.026,v+.026,6.021,6.363)
    b.lathe(PATINA,x,y,((6.336,.853),(6.424,.862),(6.536,.724),(6.681,.278),(6.691,.033)),24)
    b.lathe(BRASS,x,y,((6.362,.873),(6.404,.873)),24)
    b.box(IRON,x-.253,x+.253,y-4.451,y-.857,5.372,5.664)
    for j in range(4):
        t=y-1.017-j*.972
        b.box(ALU,x-.273,x+.273,t-.049,t+.049,5.358,5.697)


def crown():
    b=Part('Ranní | upper studio and folded cornice • fade')
    upper_storey(b)
    lantern(b,8.65,6,-13.921)
    lantern(b,15.371,5,-13.921)
    extractor(b)
    return [b.finish()]


if __name__ == '__main__':
    args=ArgumentParser()
    args.add_argument('--blend',type=Path)
    opt=args.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
    bpy.ops.wm.read_factory_settings(use_empty=True)
    font=bpy.data.fonts.load(str(RESOURCES/'Dispecink'/'BarlowCondensed_700Bold.ttf'),check_existing=True)
    export('RanniStreet',street(font))
    export('RanniCrown',crown())
    if opt.blend:
        opt.blend.parent.mkdir(parents=True,exist_ok=True)
        bpy.ops.wm.save_as_mainfile(filepath=str(opt.blend.resolve()),compress=True)
