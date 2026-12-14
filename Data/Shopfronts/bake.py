"""Blender, metric authored frontage kits. Blender X,Y,Z = game X,Z,height.
u runs left as seen from outside, +v is out into the street. No image decals.
"""
from argparse import ArgumentParser
from math import cos, sin, pi, radians
from pathlib import Path
import sys

import bpy

HERE = Path(__file__).resolve().parent
sys.path[:0] = [str(HERE), str(HERE.parent/'CornerKit'), str(HERE.parent/'DepartmentArt')]
from lot import Edge, Tile
from kit import Part, export, RESOURCES, METAL, ROOF, GLASS, PAINT, STONE, BRICK
from reception import signage

# Shared architecture is intentionally quiet. Different trades have different
# typography, construction details, palettes and silhouettes above the datum.
FRAME = (0x2d3b3d,METAL,0)
BLACK = (0x18202b,0,0)
ZINC = (0x889690,METAL,0)
ALU = (0xb7c0b9,METAL,0)
STONE_LIP = (0xccc6b5,STONE,0)
BASE = (0x655f59,STONE,0)
OAK = (0xb77b49,10,0)
HONEY = (0xe5b070,10,.065)
SILL = (0xebe1ca,METAL,.08)
MILK = (0xffe6bc,0,.91)
WARM = (0xffb665,0,1.08)
PANE = (0x344e59,GLASS,.024)
LIGHT = (0x597687,GLASS,.01)
PAPER = (0xfff0cc,0,.16)
SHADOW = (0x221f28,0,.03)

# The fruit motif is made from parted ovals, not a traced wordmark or logo.
DAMSON = (0x48273c,METAL,0)
PLUM = (0x75394b,METAL,0)
PEACH = (0xfb8651,0,.43)
PEEL = (0xf9bd68,0,.36)
LEAF = (0xb9c75e,0,.21)
SHELL = (0xd4cbb9,METAL,0)
CLEAN = (0xd5cdb8,PAINT,0)


class Wall(Part):
    def __init__(self, edge, name, datum):
        super().__init__(name,(edge.x,edge.z),(edge.dx,edge.dz))
        self.e, self.h, self.w = edge,datum,edge.width
        self.top = edge.top - datum
        self.word = []

    def at(self,x,y,z):
        return super().at(x,y,z+self.h)

    def g(self,u,v=0):
        return self.e.grade(u,v)-self.h

    def panel(self, ink, u,v,h, width,height):
        a,b = u+width/2,u-width/2
        y,z = h-height/2,h+height/2
        self.face(ink,(a,v,y),(b,v,y),(b,v,z),(a,v,z))

    def rect(self, ink, a,b,v, bottom,top):
        self.face(ink,(b,v,bottom),(a,v,bottom),(a,v,top),(b,v,top))

    def bar(self, ink, u,v,h, width,depth,height):
        self.box(ink,u-width/2,u+width/2,v-depth/2,v+depth/2,h-height/2,h+height/2)

    def label(self, ink, text, size, u,v,h, pitch=0, font='tall'):
        # Bake at object origin then rotate the vertices into the parcel. The
        # type always has its own face normal and remains clear above its plate.
        c,s = cos(radians(pitch)),sin(radians(pitch))
        o = signage(fonts[font],ink,text,text,size,(0,0,0))
        for p in o.data.vertices:
            a,b,_ = p.co
            p.co = self.at(u-a,v-s*b,h+c*b)
        o.data.update()
        self.word.append(o)

    def fascia(self,a,b,v,h,height,angle,ink,rim):
        s,c = sin(radians(angle)),cos(radians(angle))
        def yz(z,d=0):
            return v-s*z+c*d,h+c*z+s*d
        for half,back,front,k in [(height/2,-.146,-.01,rim),(height/2-.055,-.008,.02,ink)]:
            self.profile(k,a,b,[yz(-half,back),yz(-half,front),yz(half,front),yz(half,back)])

    def ellipse(self, ink, u,v,h, rx,ry, angle=0, pitch=0, n=14):
        s,c = sin(radians(pitch)),cos(radians(pitch))
        r = radians(angle)
        ps = []
        for i in range(n):
            x,y = rx*cos(i*2*pi/n),ry*sin(i*2*pi/n)
            a,b = cos(r)*x - sin(r)*y, sin(r)*x + cos(r)*y
            ps.append((u-a,v-s*b,h+c*b))
        self.face(ink,*ps)

    def parts(self):
        return [self.finish(),*self.word]


def fruit(b,u,v,h,r,pitch=0):
    """Split stone fruit: two different halves and a mint leaf."""
    c,s = cos(radians(pitch)),sin(radians(pitch))
    def half(k,x,y,d,w,a,angle):
        b.ellipse(k,u-x*r,v-y*r*s+d*c,h+y*r*c+d*s,w*r,a*r,angle,pitch)
    half(PEACH,-.25,-.13,.01,.42,.49,23)
    half(PEEL,.28,-.16,.025,.365,.442,-25)
    half(DAMSON,.242,-.142,.04,.143,.253,-25)
    half(LEAF,.154,.491,.024,.35,.135,24)


def racks(b,u,width,lo,n=4):
    # A row of nested shopping carts under cover, right up to (never through)
    # the parcel edge. Curved baskets, rubber handles, casters and wheel stops.
    for j in range(n):
        x=u+width*(j+.5)/n
        b.box(FRAME,x-.4,x+.4,-1.89,-.06,lo,lo+.045)
        for k in range(3):
            y=-1.52+k*.317
            for sign in (-1,1):
                q=x+sign*.214
                b.lathe(BLACK,q,y+.57,((lo+.047,.054),(lo+.139,.054)),6)
                b.box(ZINC,q-.024,q+.024,y-.21,y+.621,lo+.128,lo+.175)
                b.profile(ALU,q-.021,q+.021,((y+.22,lo+.17),(y+.28,lo+.17),(y+.649,lo+1),(y+.59,lo+1)))
                b.profile(ZINC,q-.016,q+.016,((y-.22,lo+.746),(y+.536,lo+.84),
                                               (y+.538,lo+.88),(y-.22,lo+.785)))
            b.bar(PLUM,x,y+.615,lo+.975,.558,.073,.064)
            b.box(ALU,x-.245,x+.245,y-.184,y+.477,lo+.452,lo+.487)
            if k==2:
                for i in range(-2,3):
                    b.bar(ALU,x+.108*i,y+.488,lo+.656,.025,.032,.372)
                for z in (.51,.649,.79):
                    b.bar(ALU,x,y+.489,lo+z,.48,.032,.022)


def vestibule(b,a,z,lo,hi,frame,deep,trim):
    """Independent sliding-door leaves, second set, lit canopy and recessed mat."""
    mid=(a+z)/2
    b.box(BLACK,a,z,-deep-.12,-deep,lo-.31,hi)
    b.box(BASE,a,z,-deep,.009,lo-.36,lo)
    b.box(frame,a,z,-deep,.03,hi-.11,hi)
    for x in (a,z):
        b.bar(frame,x,-deep/2,(lo+hi)/2,.116,deep,hi-lo)
    b.box(BLACK,a+.34,z-.34,-deep+.18,-.125,lo,lo+.028)
    for y,k in ((-deep+.031,LIGHT),(-.082,PANE)):
        for i in range(4):
            w=(z-a)/4
            x=a+w*(i+.5)
            if y<-.2 or i in (0,3):
                b.panel(k,x,y,(lo+hi)/2,w-.023,hi-lo-.11)
            b.bar(trim,x,y+.034,lo+.963,w-.022,.022,.053)
            b.bar(ALU,x,y+.034,lo+.851,w-.055,.022,.019)
            b.bar(frame,x,y+.047,lo+.113,w-.019,.091,.164)
        for i in range(5):
            x=a+i*(z-a)/4
            b.bar(ALU if i==2 else frame,x,y+.039,(hi+lo)/2,.056,.091,hi-lo)
    b.box(frame,a-.099,z+.099,-.22,.119,hi-.144,hi+.09)
    b.bar(BLACK,mid,.134,hi-.04,.322,.11,.115)
    b.bar(trim,mid,.205,hi-.053,.083,.013,.024)
    b.box(MILK,a+.22,z-.22,-.92,-.816,hi-.154,hi-.115)
    b.box(ALU,a,z,-.112,.144,lo-.014,lo+.039)


def west(t,way,datum):
    b = Wall(Edge(t,way,6),'Dva sady | shopfront and loading return',datum)
    w,top=b.w,b.top
    # Solid site stays on the surveyed wall line, with a folded display recess
    # IN the lot. The little plinth follows the changing levels at this end.
    b.box(SHELL,0,w,-.42,0,3.54,top)
    b.box(FRAME,0,w,-.12,.084,3.37,3.63)
    b.box(DAMSON,.018,w-.018,-.015,.082,3.69,5.83)
    b.box(FRAME,0,w,-.05,.101,top-.134,top+.085)
    b.box(ZINC,-.032,w+.032,-.27,.138,top+.077,top+.137)
    for i in range(17):
        x=.26+(w-.52)*(i+.5)/17
        b.panel(PANE if i%4!=3 else LIGHT,x,.051,top-.66,1.768,.761)
        b.panel(ZINC,x,.073,top-.662,.041,.762)
        b.bar(SILL,x,.093,top-1.063,1.856,.173,.082)
    # Concealed fire door and ceramic finish on the south end wall.
    b.box(BASE,.001,2.18,-.27,.005,-1.6,3.51)
    b.box(STONE_LIP,.001,2.18,0,.046,.09,3.49)
    b.bar(FRAME,1.086,.041,1.27,1.286,.112,2.279)
    b.panel(ZINC,1.086,.108,1.254,1.117,2.116)
    b.panel(FRAME,1.095,.125,1.98,.85,.047)
    b.bar(ALU,1.412,.142,1.148,.227,.072,.054)
    b.panel(PLUM,1.086,.135,1.596,.623,.235)
    for i in range(5):
        h=.132+i*.049
        b.panel(BLACK,1.07,.121,.39+h,.943,.021)
    for u in (2.22,7.56,13.04,18.48,24.04,31.42,w-.1):
        b.box(FRAME,u-.115,u+.115,-.155,.071,-.72,3.68)
        b.box(OAK,u-.069,u+.069,.05,.101,.493,3.59)
        b.box(ZINC,u-.111,u+.111,.055,.107,.116,.478)
    # Trolley alcove on a sheltered slab, warmed by the fluorescent return.
    b.box(BASE,2.18,7.57,-1.99,.021,-1.66,.214)
    b.box(PANE,2.18,7.57,-1.95,-1.91,.197,3.46)
    for u in (2.20,7.52):
        b.bar(FRAME,u,-.92,1.76,.11,1.92,3.37)
    b.bar(MILK,4.827,-.74,3.31,4.24,.19,.087)
    racks(b,2.29,5.11,.214,5)
    b.bar(ZINC,4.87,.043,.66,5.32,.081,.075)
    b.bar(PLUM,4.87,.068,1.22,5.32,.092,.116)
    for u in (2.38,4.84,7.301):
        b.bar(ALU,u,.046,.723,.062,.086,1.099)
    for j in range(9):
        x=2.563+j*.577
        b.bar(OAK if j%3 else HONEY,x,.057,2.966,.535,.098,.709)
    b.bar(DAMSON,4.862,.117,2.87,2.51,.091,.518)
    b.label(PAPER,'VOZÍKY',.525,4.862,.183,2.854)
    # Three deep shop windows. Shelving is set back at different depths and
    # stepped like a greengrocer's stand. All opaque backstage geometry is local.
    for i,(l,r) in enumerate(((7.58,13.06),(13.06,18.49),(18.49,24.05))):
        x=(l+r)/2
        b.box(BASE,l+.01,r-.01,-1.54,.014,-1.6,.497)
        b.box(STONE_LIP,l+.01,r-.01,-.12,.162,.484,.577)
        b.box(BLACK,l+.01,r-.01,-1.54,-1.5,.51,3.456)
        b.box(FRAME,l+.01,r-.01,-1.54,0,3.34,3.46)
        for q in ((l,r) if i==0 else (r,)):
            b.bar(DAMSON,q,-.731,1.97,.086,1.526,2.845)
        b.panel((0x8e5e47,0,.19),x,-1.47,1.811,r-l-.281,2.414)
        for j in range(7):
            q=l+.235+j*(r-l-.47)/6
            b.bar(OAK,q,-1.42,1.943,.063,.078,2.616)
        b.bar(WARM,x,-.549,3.228,r-l-.647,.139,.078)
        for j in range(3):
            y=-.359-j*.275
            h=.623+j*.277
            b.bar(FRAME,x,y,h,r-l-.355,.407,.138)
            for k in range(5):
                q=x+.972*(k-2)
                b.bar(OAK if (i+k)%2 else HONEY,q,y,h+.148,.921,.386,.216)
                tint=(0xe9a64a,0x88a63d,0xc54230,0x988442,0xeca267,0xc57239)[(i+j+k//2)%6]
                for n in range(4):
                    b.lathe((tint,0,.12),q+.204*(n-1.5),y,
                            ((h+.247,.087),(h+.312+.024*((n*j+k)%3),.106),(h+.405,.037)),5)
                b.panel(PAPER,q,y+.203,h+.156,.158,.099)
        for j in (1,2,3):
            b.bar(ALU,l+(r-l)*j/4,.005,1.96,.053,.134,2.842)
        b.bar(FRAME,x,.032,2.736,r-l-.02,.12,.078)
        b.panel(LIGHT,x,-.084,3.065,r-l-.126,.524)
        b.bar(ALU,x,.048,1.10,r-l-.02,.051,.035)
        # Hanging poster in the right pane, at a different height per bay.
        q=l+.716 if i!=1 else r-.716
        h=2.18+i*.068
        b.bar((PLUM,DAMSON,FRAME)[i],q,-.211,h,.893,.049,.958)
        fruit(b,q,-.18,h+.034,.467)
        b.panel(PAPER,q,-.171,h-.353,.494,.032)
        for d in (-.32,.32):
            b.bar(ALU,q+d,-.213,(3.36+h+.456)/2,.016,.018,3.36-h-.456)
    # Entrance is at the NW end, beside the terminus of way 55971386.
    lo=b.g(28,.1)+.143
    vestibule(b,24.102,31.416,lo,3.218,FRAME,2.60,PEEL)
    b.box(DAMSON,24.054,w,-.41,.054,3.184,3.61)
    b.box(DAMSON,31.4,w-.017,-.36,0,-1.6,3.55)
    b.panel(PEEL,32.161,.043,2.012,1.083,1.646)
    fruit(b,32.152,.061,2.106,.618)
    b.panel(DAMSON,32.164,.093,1.524,.671,.075)
    # Folded metal eyebrows and sloped porcelain signs can be read from above.
    for a,z in ((.13,8.35),(8.44,23.61),(23.73,w-.076)):
        b.profile(FRAME,a,z,((-.136,3.369),(.741,3.247),(.741,3.406),(-.136,3.6)))
        b.bar(PEEL,(a+z)/2,.736,3.33,z-a,.056,.078)
        b.bar(MILK,(a+z)/2,.338,3.275,z-a-.51,.092,.069)
    for j in range(25):
        b.bar(PLUM,.166+j*.316,.123,4.717,.091,.185,1.801)
    for i in range(2):
        u=(4.042,28.131)[i]
        b.fascia(u-3.63,u+3.63,.346,4.763,1.942,24,DAMSON,PLUM)
        fruit(b,u+2.25,.408,4.792,1.05,24)
        b.label(PAPER,'DVA SADY',1.148,u-.96,.429,4.80,24)
    b.fascia(8.22,23.968,.543,4.746,2.254,29,DAMSON,PEACH)
    b.label(MILK,'P O T R A V I N Y',2.128,16.095,.64,4.787,29)
    for x in (8.534,23.629):
        b.ellipse(PEEL,x,.621,4.802,.097,.097,pitch=29)
    # No invisible blocker: every sill, rail and cart stays behind the 0.18m
    # inner safety strip. The only projecting items are high cantilevers.
    return b.parts()


def shell(t,way,datum):
    # The roof follows the exact triangulated parcel including the two indents.
    top,_,ring,tri = t.lots[way]
    roof=Part('Dva sady | standing seam cap')
    for j in range(0,len(tri),3):
        a,b,c=tri[j:j+3]
        if (b[0]-a[0])*(c[1]-a[1]) < (b[1]-a[1])*(c[0]-a[0]):
            b,c=c,b
        roof.face((0x71777b,ROOF,0),(*a,top),(*b,top),(*c,top))
    parts=[roof.finish()]
    for i in range(len(ring)):
        if i==6:
            continue
        b=Wall(Edge(t,way,i),'Dva sady | service wall %d'%i,datum)
        w,h=b.w,b.top
        b.rect(SHELL,0,w,0,-1.62,h)
        b.rect(BASE,0,w,.014,-.68,.64)
        b.rect(DAMSON,0,w,.027,3.54,4.231)
        b.bar(ZINC,w/2,.016,h+.031,w+.044,.232,.203)
        n=max(1,round(w/4.14))
        for j in range(n):
            x=(j+.5)*w/n
            b.bar(ALU,x,.051,2.1,.084,.093,3.003)
            if w>5:
                b.panel(FRAME,x,.077,5.575,w/n-.18,1.477)
                b.panel(PANE if j%5 else LIGHT,x,.115,5.614,w/n-.344,1.218)
                b.bar(ZINC,x,.134,5.624,.041,.045,1.278)
                b.bar(STONE_LIP,x,.087,4.835,w/n-.13,.202,.101)
                if j%4==1:
                    b.lathe(ZINC,x,.089,((.141,.089),(.823,.089),(.868,.066),(4.531,.066)),8)
                    b.bar(MILK,x,.155,3.511,.527,.145,.081)
        if i in (0,5):
            for x in ([7.4,11.44] if i==0 else [22.68,27.15]):
                b.box(FRAME,x-1.837,x+1.837,.075,.132,-.49,4.151)
                b.rect(ZINC,x-1.635,x+1.635,.146,.016,3.842)
                for k in range(10):
                    b.panel(FRAME,x,.155,.19+k*.375,3.22,.044)
                for j in (-1,0,1):
                    b.panel(PANE,x+j*.891,.163,2.169,.756,.284)
                b.bar(WARM,x,.164,4,.722,.151,.095)
        if i==5:
            b.fascia(w-19,w-1,.46,4.689,1.83,27,DAMSON,PEACH)
            fruit(b,w-3,.553,4.748,1.19,27)
            b.label(MILK,'DVA SADY',1.72,w-7.63,.559,4.737,27)
            b.label(PAPER,'POTRAVINY',1.052,w-14.413,.566,4.743,27)
        if i==7:
            b.fascia(1.46,15,.396,4.325,1.616,26,DAMSON,PEACH)
            fruit(b,12.76,.481,4.35,1.01,26)
            b.label(MILK,'POTRAVINY',1.787,6.828,.479,4.359,26)
        parts+=b.parts()
    # Long roof seen when driving past. Two daylight monitors, folded
    # flashings, ventilator covers and short walkways rather than a tiled villa.
    b=Wall(Edge(t,way,7),'Dva sady | vents and north light',datum)
    h=b.top
    for j in range(31):
        u=1.062+j*2.236
        b.bar(ZINC,u,-16.53,h+.019,.039,32.36,.041)
    for k in range(2):
        for j in range(4):
            x=9.57+j*14.34
            v=-9.523-k*12.656
            b.bar(FRAME,x,v,h+.119,12.748,3.752,.237)
            b.profile(ZINC,x-6.252,x+6.252,((v-1.746,h+.235),(v+1.746,h+.235),(v+.241,h+.994)))
            for n in range(7):
                u=x+(n-3)*1.748
                b.face(PANE if n%4 else LIGHT,(u-.836,v-1.724,h+.285),(u+.836,v-1.724,h+.285),
                       (u+.836,v+.204,h+1.014),(u-.836,v+.204,h+1.014))
            b.bar(ALU,x,v+.235,h+.996,12.673,.164,.082)
    for x in (4.322,10.412,56.835,61.893):
        b.bar(FRAME,x,-15.58,h+.151,4.186,2.923,.273)
        b.bar(ALU,x,-15.58,h+.54,3.945,2.751,.641)
        for q in (-.936,.936):
            b.lathe(FRAME,x+q,-15.58,((h+.859,.72),(h+.946,.777)),14)
            b.lathe(ZINC,x+q,-15.58,((h+.919,.137),(h+.993,.152)),10)
            for s in (-2,-1,0,1,2):
                b.bar(ZINC,x+q+s*.179,-15.58,h+.951,.042,1.458-.082*s*s,.015)
    # A south-facing folded crest is legible even as the driving camera
    # approaches almost parallel to the long vertical storefront.
    parts.extend(b.parts())
    b=Wall(Edge(t,way,5),'Dva sady | folded corner crest',datum)
    m=b.w-5.142
    y=-21.854
    h=b.top
    b.bar(FRAME,m,y,h+.09,8.05,3.363,.171)
    b.profile(DAMSON,m-3.98,m+3.98,((y-1.66,h+.137),(y+1.66,h+.137),
                                    (y+1.617,h+.236),(y-1.65,h+1.231)))
    b.fascia(m-3.97,m+3.97,y,h+.798,3.428,73.08,DAMSON,PEACH)
    fruit(b,m+2.436,y+.046,h+.919,1.671,73.08)
    b.label(PAPER,'DVA SADY',1.203,m-1.17,y+.026,h+.876,73.08)
    return parts+b.parts()


def landing(t,way,datum):
    b=Wall(Edge(t,way,6),'Dva sady | court',datum)
    # These are flat markings, not new streets or colliders. Their centres
    # fall strictly inside the parking surface on either side of the aisle.
    def patch(ink,a,c,d,f,lift=.138):
        ns=max(1,round((c-a)/.68));ds=max(1,round((f-d)/.68))
        def p(i,j):
            x=a+(c-a)*i/ns
            y=d+(f-d)*j/ds
            return x,y,b.g(x,y)+lift
        for i in range(ns):
            for j in range(ds):
                b.face(ink,p(i,j),p(i+1,j),p(i+1,j+1),p(i,j+1))
    patch((0xb6aca8,STONE,0),-.119,b.w+1.38,-.022,1.854,.137)
    patch((0x82766b,STONE,0),-.119,b.w+1.38,1.854,1.982,.143)
    patch(FRAME,25.85,29.957,.075,1.712,.171)
    for i in range(5):
        patch(ZINC,25.99,29.819,.286+i*.286,.319+i*.286,.184)
    # Drain slots and road-facing cast curb. No stripes on the service roads.
    for u in (3.63,9.006,18.555,25.509):
        patch(FRAME,u-.333,u+.333,2.01,2.32,.132)
        for k in range(5):
            patch(ZINC,u-.289+k*.126,u-.231+k*.126,2.046,2.291,.145)
    for d,f in ((11.563,16.597),(18.871,23.961)):
        for i in range(9):
            u=2.442+i*2.586
            patch(CLEAN,u-.052,u+.052,d,f)
        for i in range(8):
            u=2.442+i*2.586
            end=f-.18 if d<14 else d+.18
            patch(CLEAN,u+.051,u+2.535,end-.047,end+.047)
        for i in range(2):
            u=24.209+i*3.012
            patch(PEDESTRIAN,u-.071,u+.071,d,f)
        for i in range(7):
            x=24.378+.38*i
            patch(PEDESTRIAN,x,x+.135,d+.32,f-.32)
        patch(CLEAN,30.742,30.863,d,f)
    for i in range(4):
        u=2.728+i*5.874
        patch(CLEAN,u,u+.105,2.569,5.91)
        patch(CLEAN,u-.22,u+.32,5.845,5.93)
    for i in range(8):
        v=2.221+i*.553
        patch(CLEAN,26.268,29.577,v,v+.25)
    return b.parts()


PEDESTRIAN=(0xe8a95b,PAINT,0)


def bake(dlouha507_only=False):
    global fonts
    bpy.ops.wm.read_factory_settings(use_empty=True)
    fonts={key:bpy.data.fonts.load(str(RESOURCES/'Dispecink'/name)) for key,name in (
        ('tall','BarlowCondensed_700Bold.ttf'),('broad','IBMPlexSans_700Bold.ttf'))}
    if dlouha507_only:
        b=Wall(Edge(Tile('Centre'),55819950,0),'ShopDrogerie',0)
        drogerie(b)
        export(b.name,b.parts())
        return
    t=Tile('Slope')
    way=55729286
    datum=t.grade(*Edge(t,way,6).xy(27))
    export('ShopOrchard',west(t,way,datum)+shell(t,way,datum)+landing(t,way,datum))
    secondary(t,Tile('Centre'))


def apron(b,limits,doorways=()):
    """Fill just the residual gap to this lot's public path.

    Limits are (distance along the frontage, depth to that path). Interpolate
    between surveyed bends. Nothing crosses an aisle, curb or carriageway.
    Surface triangles sit above the terrain and have no collision volume.
    """
    granite=(0xb6aca8,STONE,0)
    def strip(tint,a,z,start,left,right,lift):
        nu=max(1,round((z-a)/1.16))
        nv=max(1,round((max(left,right)-start)/1.05))
        def point(i,j):
            x=a+(z-a)*i/nu
            y=start+(left+(right-left)*i/nu-start)*j/nv
            return x,y,b.g(x,y)+lift
        for i in range(nu):
            for j in range(nv):
                b.face(tint,point(i,j),point(i+1,j),point(i+1,j+1),point(i,j+1))
    for (a,l),(z,r) in zip(limits,limits[1:]):
        strip(granite,a,z,-.022,l,r,.136)
    for x,w,d in doorways:
        strip(FRAME,x-w,x+w,.036,d,d,.156)
        for k in range(1,6):
            v=.036+(d-.036)*k/6
            strip(ZINC,x-w+.038,x+w-.038,v,v+.025,v+.025,.169)


def casework(b,frame,height=3.52):
    """Reuse the original above the transom. Leave its footprint uncluttered."""
    b.box(BLACK,.021,b.w-.021,-1.34,-1.30,-1.6,height)
    b.box(FRAME,.018,b.w-.018,-1.315,.026,height-.55,height)
    for u in (.084,b.w-.084):
        b.box(frame,u-.084,u+.084,-1.329,.082,-1.6,height)
    b.box(ALU,.007,b.w-.007,-.103,.252,height-.122,height+.031)


def shopdoor(b,a,z,frame,tint):
    x=(a+z)/2
    g=max(b.g(a),b.g(z))+.073
    head=g+2.181
    b.box(BASE,a,z,-1.29,.047,-1.633,g)
    b.box(BLACK,a,z,-1.24,.081,head,3.226)
    b.bar(frame,x,-.066,(head+g)/2,z-a,.223,head-g)
    b.panel(PANE,x,.058,g+1.178,z-a-.159,1.869)
    b.panel(LIGHT,x,.071,g+1.834,z-a-.17,.541)
    b.bar(frame,x,.077,g+1.552,z-a-.085,.057,.073)
    b.bar(ALU,x,.067,g+.18,z-a-.162,.036,.122)
    b.panel(tint,x,.097,g+1.039,z-a-.135,.044)
    b.panel(SILL,x,.093,g+.929,z-a-.157,.024)
    b.bar(ALU,z-.219,.133,g+1.153,.049,.072,.624)
    b.bar(ALU,x,.084,g+.009,z-a-.039,.174,.059)
    b.panel(PAPER,x,.108,g+1.371,.341,.227)
    for j in range(3):
        b.panel(frame,x,.113,g+1.437-.068*j,.258-.037*(j%2),.027)
    b.bar(tint,x,.108,head+.185,z-a-.17,.093,.03)


def vitrine(b,a,z,frame,deep,sill,head=2.605):
    b.box(frame,a,z,-1.27,.039,-1.64,sill)
    b.box(STONE_LIP,a,z,-.75,.144,sill-.067,sill+.041)
    b.rect(deep,a,z,-1.218,sill,head)
    b.box(frame,a,z,-1.275,.034,head,3.041)
    for u in (a+.047,z-.047):
        b.bar(frame,u,-.531,(sill+head)/2,.094,1.223,head-sill+.05)
    b.bar(MILK,(a+z)/2,-.469,head-.027,z-a-.235,.139,.048)


def bank(b):
    fir=(0x143933,METAL,0)
    bronze=(0xaf794a,METAL,.08)
    gold=(0xffc882,METAL,.32)
    jade=(0x58edb6,0,1.21)
    casework(b,STONE_LIP)
    apron(b,[(0,1.08),(b.w,1.03)],[(7.49,.764,.855)])
    # Bronze flutes turn the corner into two tall, shaded bays. The cashpoint
    # sits at the projection of the separately mapped machine, not mid-parcel.
    for a,z in ((.17,2.073),(2.079,3.385),(4.919,6.59)):
        vitrine(b,a,z,fir,PANE,.545,2.75)
        count=round((z-a)/.257)
        for i in range(count):
            u=a+(i+.5)*(z-a)/count
            b.bar(bronze,u,-.199,1.665,.063,.364,2.144)
            b.panel(gold,u,-.012,1.665,.024,2.144)
        b.bar(ALU,(a+z)/2,.08,1.292,z-a-.21,.04,.038)
    shopdoor(b,6.59,b.w-.17,fir,gold)
    x=4.152
    b.bar(STONE_LIP,x,-.078,1.243,1.534,.202,3.254)
    b.bar(fir,x,.027,1.528,1.151,.093,1.981)
    b.bar(FRAME,x,.073,1.401,.892,.053,1.268)
    b.panel(BLACK,x-.067,.107,1.653,.578,.453)
    b.panel((0x507e77,GLASS,.245),x-.067,.118,1.669,.52,.318)
    b.panel(jade,x+.309,.108,1.578,.181,.028)
    b.bar(ZINC,x,.125,1.247,.805,.086,.129)
    b.panel(BLACK,x,.175,1.243,.597,.049)
    b.bar(ALU,x,.106,.875,.604,.044,.032)
    b.label(PAPER,'BANKOMAT',.264,x,.114,2.291)
    b.fascia(.139,b.w-.139,.368,3.129,.771,14,fir,bronze)
    b.label(PAPER,'B A N K A',.736,3.988,.415,3.145,14,'broad')
    for u in (1.095,7.435):
        for j in range(3):
            b.ellipse(gold,u,.394+j*.044,3.314-j*.183,.253,.057,0,14)


def oven(b):
    clay=(0xa5402a,0,.074)
    sienna=(0x5c3025,10,0)
    rye=(0x81482a,0,.137)
    crumb=(0xdf9551,0,.154)
    casework(b,sienna)
    shopdoor(b,4.677,6.436,sienna,PEEL)
    # Rows of standing baguettes, split loaves and handwritten price tickets
    # under a folded fabric awning. Nothing is placed on the public walk.
    for i,(l,r) in enumerate(((.168,4.677),(6.436,b.w-.168))):
        vitrine(b,l,r,sienna,(0x85482e,0,.18),.675,2.647)
        mid=(l+r)/2
        for j in range(13):
            b.panel(OAK,l+.169+.339*j,-1.192,1.667,.019,1.944)
        for j in range(3):
            u=mid+(j-1)*1.357
            b.bar(HONEY,u,-.641,.849,1.308,.728,.213)
            b.bar(OAK,u,-.47,.964,1.317,.467,.078)
            b.bar(PAPER,u-.143,-.221,.893,.311,.033,.151)
            b.panel(sienna,u-.148,-.197,.913,.208,.016)
            b.panel(sienna,u-.179,-.197,.858,.146,.016)
            if (i+j)%2:
                for k in range(4):
                    x=u-.456+.279*k
                    b.ellipse(rye,x,-.491,1.46,.136,.533,-12)
                    b.ellipse(crumb,x,-.452,1.46,.114,.522,-12)
                    for m in (-1,0,1):
                        b.ellipse(PEEL,x+m*.041,-.426,1.471+m*.213,.096,.036,17)
                for k in range(2):
                    b.bar(OAK,u,-.342,1.084+.139*k,1.291,.057,.111)
            else:
                for k in (0,1):
                    h=1.145+k*.436
                    if k:
                        b.bar(HONEY,u,-.72,h-.217,1.317,.563,.078)
                    for m in (-1,1):
                        x=u+m*.312
                        b.ellipse(rye,x,-.565,h,.306,.164)
                        b.ellipse(crumb,x,-.518,h+.041,.293,.154)
                        for q in (-1,0,1):
                            b.ellipse(PEEL,x+q*.113,-.485,h+.086,.028,.083,-31)
            b.bar(OAK,u+.671,-.108,1.666,.055,.217,1.931)
        b.bar(HONEY,mid,.014,2.22,r-l-.168,.116,.076)
    b.box(sienna,.039,b.w-.039,-.081,.177,2.62,3.484)
    for a,z in ((.141,4.596),(6.519,b.w-.141)):
        for i in range(13):
            k=clay if i%2==0 else SILL
            x=a+i*(z-a)/13
            y=x+(z-a)/13-.0014
            b.profile(k,x,y,[(.152,3.359),(1.095,2.967),(1.098,3.021),(.152,3.416)])
            b.rect(k,x,y,1.096,2.894,3.00)
            b.ellipse(k,(x+y)/2,1.103,2.906,(y-x)*.497,.065)
    b.fascia(3.229,7.891,1.128,3.192,.812,15,clay,HONEY)
    b.label(PAPER,'PEKÁRNA',.767,5.56,1.181,3.207,15,'broad')
    for u in (3.712,7.405):
        for j in range(3):
            for d in (-1,1):
                b.ellipse(PEEL,u+d*.069,1.217-.027*j,3.071+j*.112,.096,.038,-37*d,15)


def remedy(b):
    enamel=(0xe2ead4,METAL,.093)
    sage=(0x3e7561,METAL,0)
    mint=(0x8ddda5,0,.21)
    bottle=(0x976138,GLASS,0)
    casework(b,sage)
    apron(b,[(0,2.77),(b.w,2.77)],[(5.375,1.569,1.47)])
    for x,z in ((.169,3.476),(7.274,b.w-.171)):
        vitrine(b,x,z,sage,(0xb6d7bf,0,.173),.46)
        mid=(x+z)/2
        b.bar(enamel,mid,-.692,.758,z-x-.224,1.021,.504)
        for i in range(2):
            h=1.066+i*.491
            b.bar(sage,mid,-.651,h-.041,z-x-.296,.553,.074)
            for j in range(9):
                u=mid+(j-4)*.303
                if (i+j)%3:
                    tint=(enamel,SILL,LIGHT)[(j+i)%3]
                    b.bar(tint,u,-.596,h+.136,.219,.215,.274)
                    b.panel(sage,u,-.483,h+.184,.155,.066)
                else:
                    b.lathe(bottle,u,-.644,((h,.102),(h+.214,.102),(h+.249,.058),(h+.303,.058)),7)
                    b.bar(SILL,u,-.534,h+.12,.167,.022,.111)
        b.bar(ALU,mid,-.044,1.51,.06,.147,2.051)
        b.bar(ALU,mid,.005,2.189,z-x,.135,.048)
    vestibule(b,3.476,7.274,-.029,2.563,sage,1.103,mint)
    b.fascia(.101,b.w-.101,.334,3.023,.958,12,enamel,sage)
    b.label(sage,'L É K Á R N A',.812,5.393,.399,3.042,12,'broad')
    # A two-leaf sprig. No chain marks or medical emblems.
    for u in (1.065,b.w-1.065):
        b.ellipse(sage,u-.121,.396,3.071,.243,.132,-38,12)
        b.ellipse(sage,u+.153,.413,2.991,.22,.123,36,12)
        b.ellipse(mint,u,.445,2.907,.081,.073,0,12)


def laundry(b):
    cobalt=(0x235281,METAL,.033)
    pool=(0x57c2c6,0,.294)
    cloud=(0xeaf0ec,METAL,.054)
    casework(b,cobalt)
    apron(b,[(0,.785),(3.86,.824),(5.16,.969),(5.84,1.235),(6.31,1.631),
             (6.68,2.19),(6.846,2.725),(6.92,3.291),(b.w,3.291)])
    shopdoor(b,.17,1.901,cobalt,pool)
    vitrine(b,1.901,b.w-.169,cobalt,LIGHT,.057,2.38)
    for i in range(5):
        x=2.724+i*1.323
        # Round machine hatches in enamel bodies and a folded linen shelf.
        b.bar(FRAME,x,-.808,.675,1.142,.763,1.207)
        b.bar(cloud,x,-.383,.681,1.112,.139,1.183)
        b.panel(cobalt,x,-.306,1.152,.972,.169)
        b.panel(pool,x+.112,-.298,1.153,.247,.067)
        for j in range(4):
            b.panel(SILL,x-.33+j*.071,-.296,1.157,.041,.039)
        for j,(k,r) in enumerate(((ZINC,.423),(BLACK,.367),(PANE,.294))):
            b.ellipse(k,x,-.289+.021*j,.625,r,r,n=24)
        b.ellipse(pool,x-.015,-.228,.566,.237,.128,22)
        b.ellipse(LIGHT,x+.118,-.216,.791,.115,.039,-38)
        b.bar(ALU,x,-.744,1.405,1.213,.732,.111)
        for j in range(2+i%3):
            b.bar(SILL if j%2 else pool,x-.092,-.741,1.539+j*.112,.667,.43,.099)
        b.bar(cloud,x+.601,-.072,1.198,.066,.147,2.341)
    b.bar(cobalt,4.47,.055,2.948,b.w-.275,.23,.968)
    b.label(PAPER,'PRÁDELNA',1.004,4.447,.214,2.884,0,'broad')
    for u in (1.07,b.w-1.066):
        for j in range(3):
            b.ellipse(pool,u-.143*j,.202+.014*j,2.743+j*.191,.119-.018*j,.119-.018*j)
    b.box(cloud,.099,b.w-.099,.038,.849,2.313,2.407)
    b.box(pool,.099,b.w-.099,.762,.874,2.252,2.351)


def gallery(b):
    # This is ONE centre. Tenant points represent the trades in the adjacent
    # interior bays. Give them display cases, not spurious outdoor shop doors.
    cobalt=(0x23627c,METAL,.077)
    ash=(0x515e65,METAL,0)
    slate=(0x33404a,METAL,0)
    moss=(0x456655,METAL,.061)
    lilac=(0x685071,METAL,0)
    orange=(0xcb622c,METAL,.089)
    sites=((16.13,'SPORT',slate),(31.01,'ODĚVY',lilac),(48.28,'MÓDA',PLUM),
           (76.37,'LÉKÁRNA',moss),(84.89,'PRO MAZLÍČKY',orange),
           (120.35,'HRAČKY',cobalt),(132.89,'OBUV',DAMSON))
    casework(b,ash,6.04)
    apron(b,[(0,2.806),(8.26,1.288),(44.43,1.276),(61.18,5.864),
             (82.47,5.866),(97.49,1.218),(150,1.159),(b.w,1.136)],
             [(68.74,2.206,2.238),(92.475,2.232,1.843)])
    b.box(slate,.16,b.w-.161,-.49,.044,3.103,5.663)
    b.box(ALU,.199,b.w-.193,-.111,.22,4.724,4.839)
    b.box(ALU,.187,b.w-.167,-.136,.225,3.069,3.192)
    # Twin central door bays line up with the splay in the pedestrian apron.
    spans=((.168,66.1,24),(71.38,89.83,7),(95.12,b.w-.168,21))
    for a,z,count in spans:
        step=(z-a)/count
        b.box(BASE,a,z,-1.249,.055,-1.55,.238)
        b.box(ALU,a,z,-1.226,.114,.223,.326)
        for i in range(count):
            u=a+step*(i+.5)
            b.panel(ash if i%3 else FRAME,u,.068,5.255,step-.033,.806)
            b.bar(ash,u,-.433,1.772,step-.016,.194,2.899)
            b.panel(PANE if i%4 else LIGHT,u,-.329,1.743,step-.119,2.657)
            b.panel(slate,u,-.325,2.568,step-.122,.161)
            b.bar(ALU,u,.006,2.426,step-.077,.072,.097)
            b.bar(ash,u-step*.5,-.153,1.722,.102,.434,2.876)
            b.bar(ALU,u,-.025,1.068,step-.068,.079,.049)
    for left,right in ((66.1,71.38),(89.83,95.12)):
        x=(left+right)/2
        vestibule(b,left,right,.084,3.097,ash,1.12,PEEL)
        b.bar(orange,x,.098,4.309,right-left,.163,2.316)
        b.label(PAPER,'VSTUP',.749,x,.279,4.032,0,'broad')
        for side in (-1,1):
            b.bar(orange,x+side*2.744,.029,1.56,.199,.29,3.142)
        b.profile(ash,left-.38,right+.38,[(-.095,3.092),(2.214,2.972),(2.214,3.179),(-.095,3.305)])
        b.bar(WARM,x,2.196,3.104,right-left+.732,.135,.093)
    for i,(u,text,tint) in enumerate(sites):
        b.fascia(u-3.794,u+3.794,.491,3.986,1.434,12,tint,ALU)
        b.label(PAPER,text,.762 if len(text)>9 else 1.106,u,.563,4.004,12,'broad')
        # A low window installation: stacking plinths, upright posters and a
        # product silhouette matched to the category instead of stock logos.
        for j in (-1,0,1):
            x=u+2.196*j
            if j:
                b.bar(tint,x,-.227,1.457,1.608,.091,1.866)
                b.panel(SILL,x,-.164,1.787,1.327,.921)
                b.panel(PAPER,x,-.152,.853,1.006,.095)
                b.panel(PAPER,x,-.152,1.088,.697,.065)
                if i in (0,6):
                    b.ellipse(tint,x-.07,-.126,1.682,.508,.149)
                    b.ellipse(tint,x+.11,-.115,1.817,.244,.203,29)
                    b.panel(PEEL,x-.067,-.107,1.568,1.029,.046)
                elif i in (1,2):
                    b.panel(tint,x,-.123,1.736,.466,.609)
                    b.panel(tint,x,-.112,1.929,.817,.193)
                    b.ellipse(SILL,x,-.104,2.044,.122,.092)
                elif i==3:
                    b.ellipse(moss,x-.145,-.113,1.849,.296,.149,-44)
                    b.ellipse(moss,x+.153,-.131,1.683,.224,.128,28)
                elif i==4:
                    b.ellipse(tint,x,-.113,1.704,.247,.143)
                    for n in (-1,0,1):
                        b.ellipse(tint,x+n*.219,-.101,1.981-n*n*.075,.086,.119,-n*27)
                else:
                    for m in (-1,1):
                        b.panel(orange if m==-1 else tint,x+m*.171,-.125,1.626,.31,.288)
                    b.panel(moss,x,-.131,1.956,.297,.305)
            else:
                for n in range(4):
                    h=.261+.211*((i+n)%4)
                    b.bar(SILL if n%2 else tint,x+(n-1.5)*.371,-.149,.328+h/2,.345,.258,h)
    b.label(SILL,'P A S Á Ž',1.027,80.216,.149,5.384,0,'broad')


def drogerie(b):
    """Dlouhá 507. Shallow closed displays, no apron or floor outside the wall."""
    petrol=(0x19444e,METAL,0)
    sea=(0x387074,METAL,.02)
    copper=(0xe79560,METAL,.08)
    ivory=(0xffefd1,0,.24)
    jade=(0x80cec0,0,.11)
    clay=(0xd56f50,0,.12)
    blue=(0x305167,0,.06)
    mid=b.w/2
    # The low parcel leaves just 2.93 m under the retained window row.
    # Stop deep returns short of the oblique party wall at u=0.
    b.box(FRAME,0,b.w,0,.022,2.22,2.93)
    b.box(petrol,.014,b.w-.014,-.04,.179,2.285,2.92)
    b.box(copper,.03,b.w-.03,.172,.202,2.30,2.337)
    b.box(ZINC,.01,b.w-.01,.006,.274,2.911,2.96)
    b.fascia(mid-2.58,mid+2.58,.29,2.683,.574,0,petrol,FRAME)
    b.label(ivory,'D R O G E R I E',.583,mid,.324,2.676,0,'broad')
    for sign in (-1,1):
        x=mid+sign*4.97
        b.bar(copper,x,.184,2.608,3.98,.017,.024)
        b.bar(copper,x,.184,2.537,3.98,.017,.012)
    for u in (0,b.w-.25):
        b.box(STONE_LIP,u,u+.25,0,.115,-.59,2.285)
    b.box(FRAME,.16,b.w-.16,-.735,-.7,-.59,2.27)
    # Two fixed leaves. The kick plates meet the sloping ground, with
    # handles and contrast stripes proud of the dark panes.
    bottom=b.g(mid)+.103
    b.box(FRAME,mid-1.17,mid+1.17,-.14,.005,-.59,2.24)
    for sign in (-1,1):
        x=mid+sign*.523
        b.bar(sea,x,.018,1.135,1.036,.058,2.205)
        b.panel(PANE,x,.054,1.175,.924,1.93)
        b.panel(LIGHT,x,.061,1.961,.924,.355)
        b.bar(ZINC,x,.051,bottom+.079,.928,.034,.158)
        b.panel(ivory,x,.066,1.012,.924,.035)
        b.panel(copper,x,.067,1.076,.924,.015)
        u=mid+sign*.151
        for h in (.832,1.374):
            b.bar(FRAME,u,.092,h,.048,.095,.044)
        b.bar(SILL,u,.148,1.103,.038,.036,.596)
        b.bar(petrol,mid+sign*1.102,.021,1.10,.121,.192,2.31)

    def pump(u,h,tint,height):
        neck=h+height
        b.lathe(tint,u,-.276,((h,.079),(neck-.04,.079),(neck,.038)),8)
        b.bar(FRAME,u,-.276,neck+.028,.068,.071,.061)
        b.bar(SILL,u+.035,-.276,neck+.063,.138,.047,.021)
        b.panel(sea if tint==ivory else ivory,u,-.195,h+height*.46,.102,.083)

    def jar(u,h,tint):
        b.lathe(tint,u,-.252,((h,.101),(h+.114,.101)),8)
        b.lathe(SILL,u,-.252,((h+.114,.105),(h+.151,.105)),8)

    # A pair of stepped displays on each side. Glass is opaque in the
    # district shader, so put it behind the stock and frame the near plane.
    for u in (3.31,b.w-3.31):
        b.box(petrol,u-.049,u+.049,-.68,.112,-.59,2.24)
    bays=((.248,3.28),(3.34,mid-1.16),(mid+1.16,b.w-3.34),(b.w-3.28,b.w-.248))
    for i,(a,z) in enumerate(bays):
        x=(a+z)/2
        sill=.435 if i<2 else .33
        b.box(BASE,a,z,-.61,.045,-.59,sill)
        b.box(STONE_LIP,a,z,-.635,.135,sill-.067,sill)
        b.box(PANE,a,z,-.68,-.642,sill-.014,2.266)
        b.box(FRAME,a,z,-.68,.079,2.177,2.269)
        b.bar(MILK,x,-.289,2.168,z-a-.25,.089,.022)
        for u in (a+.032,z-.032):
            b.box(petrol,u-.032,u+.032,-.665,.089,sill,2.231)
        b.bar(sea,x,.047,1.94,z-a-.12,.089,.054)
        b.bar(sea,x,.044,(sill+2.178)/2,.054,.092,2.178-sill)
        b.panel(LIGHT,x,-.628,2.047,z-a-.149,.24)
        # Broken sky streaks on the front plane, clear of the merchandise.
        for offset,width,drop in ((.21,.062,.395),(.336,.023,.264)):
            edge=a+offset
            b.face((0x78949a,0,.03),(edge+drop*.52+width,.026,1.91-drop),
                   (edge+drop*.52,.026,1.91-drop),(edge,.026,1.91),(edge+width,.026,1.91))
        d=1 if i in (0,2) else -1
        warm=i in (1,2)
        card,ink=(0xe6b18b,clay) if warm else (0x8dbdb7,jade)
        u=x+d*.644
        # Round-ended colour card behind each featured group.
        arch=[(u+.477*cos(j*pi/12),-.607,1.241+.477*sin(j*pi/12)) for j in range(13)]
        b.face((card,0,.14),(u+.477,-.607,.52),(u-.477,-.607,.52),*reversed(arch))
        b.box(sea,a+.106,z-.106,-.57,-.085,sill,.674)
        b.bar(SILL,x,-.319,.689,z-a-.213,.491,.03)
        b.bar(HONEY,u,-.327,.847,1.014,.456,.286)
        for j,tint in enumerate((ink,ivory,blue) if warm else (ivory,blue,ink)):
            pump(u+(j-1)*.243,.99,tint,(.222,.305,.268)[(j+i)%3])
        v=x-d*.692
        b.bar(blue,v,-.316,.777,.966,.433,.146)
        for j in range(3):
            if warm:
                jar(v+(j-1)*.25,.85,(jade,ink,ivory)[j])
            else:
                h=(.252,.326,.301)[j]
                b.bar((ivory,clay,ivory)[j],v+(j-1)*.191,-.283,.85+h/2,.165,.161,h)
                b.panel(sea,v+(j-1)*.191,-.198,.944,.124,.038)
        if warm:
            jar(v,1.001,blue)


def secondary(slope,centre):
    for t,way,n,label,datum,artist in (
        (centre,33903920,0,'ShopBank',.02,bank),
        (centre,33903899,13,'ShopOven',-6.07,oven),
        (centre,55781162,4,'ShopRemedy',-1.48,remedy),
        (slope,55972887,4,'ShopLaundry',-10.28,laundry),
        (slope,36987659,7,'ShopGallery',-11.90,gallery)):
        b=Wall(Edge(t,way,n),label,datum)
        artist(b)
        export(label,b.parts())


if __name__=='__main__':
    args=ArgumentParser()
    args.add_argument('--dlouha507-only',action='store_true')
    args.add_argument('--blend',type=Path)
    opt=args.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
    bake(opt.dlouha507_only)
    if opt.blend:
        path=opt.blend.resolve()
        path.parent.mkdir(parents=True,exist_ok=True)
        bpy.ops.wm.save_as_mainfile(filepath=str(path),compress=True)
