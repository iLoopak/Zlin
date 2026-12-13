"""Vila Tomáše Bati, Čepkov. Original exterior model for the Zlín playtest.

All authored lengths are metres. Local (u,v) = east along the long garden face,
north into the hill. Vertical zero sits just above the apron. Blender evaluates
the meshes; Unity consumes those same triangles, not a second approximation.
"""
from pathlib import Path
from math import cos, sin, sqrt, pi, hypot, ceil
from random import Random
from struct import unpack
import sys
import bpy

sys.path.append(str(Path(__file__).resolve().parents[1] / 'CornerKit'))
from kit import Part, STONE, METAL, GLASS, BRICK, RESOURCES, export, mix

P = (252.133, 706.1407)  # southwestern corner of way 55971402
C, S = cos(-.1725), sin(-.1725)
DATUM = -10.51
WALL = (0xe7d5b3, STONE, 0)
LIME = (0xf9eed8, STONE, 0)
WARM = (0xe4cba2, STONE, 0)
PLINTH = (0xc3ac8f, STONE, 0)
MORTAR = (0x968575, STONE, 0)
FIRED = (0xa85d47, BRICK, 0)
PIER = (0xad644b, BRICK, 0)
BRONZE = (0x4a3830, METAL, 0)
IRON = (0x2d3536, METAL, 0)
TIN = 0x72685a
ZINC = 0x938e7d
WOOD = (0x965c37, 10, 0)
BRASS = (0xd49d54, METAL, .05)
FRAME = 0xf6f1e4
SHADE = 0x988b78
REEDED = 0xc3b79d
PANE = (0x455b67, 13, .012)
SKY = (0x536677, 13, .018)
GOLD = (0xb0987c, 13, .59)
LIGHT = (0xffe6bc, 0, 1.15)


def world(u, v):
    return P[0] + C*u - S*v, P[1] + S*u + C*v


class Frame(Part):
    """Oriented wall or roof, with its façade facing local -Y."""
    def __init__(self, name, start=(0, 0), end=(1, 0)):
        a, b = world(*start), world(*end)
        super().__init__(name, a, (b[0]-a[0], b[1]-a[1]))
        self.width = hypot(b[0]-a[0], b[1]-a[1])

    def at(self, x, y, z):
        return super().at(x, y, DATUM+z)

    def panel(self, ink, x0, x1, h0, h1, y=0):
        assert x1 > x0 and h1 > h0, (self.name,x0,x1,h0,h1)
        self.face(ink, (x0,y,h0), (x1,y,h0), (x1,y,h1), (x0,y,h1))

    def line(self, ink, a, b, d=.02):
        # Angular handrail/purlin, open at both welded ends.
        x, y, z = (j-i for i, j in zip(a,b))
        norm, r = hypot(x,y,z), hypot(x,y)
        u,v = (-y*d/r,x*d/r) if r else (d,0)
        i,j,k = -v*z/norm, u*z/norm, (x*v-y*u)/norm
        def ring(p):
            x0,y0,z0=p
            return [(x0+s*u+t*i,y0+s*v+t*j,z0+t*k) for s,t in ((1,1),(-1,1),(-1,-1),(1,-1))]
        left, right = ring(a),ring(b)
        for t in range(4):
            self.face(ink,left[t-1],left[t],right[t],right[t-1])


def surround(b,x,w,y,z,h,ink,lift=.04):
    # A thin raised surround with mitred planes and an actual return.
    outer,inner=x-w/2,x+w/2
    for side in (-1,1):
        j=x+side*w/2
        b.panel(ink,j-.062,j+.062,z-.06,z+h+.062,y-lift)
    # Chamfered returns tie the light surround to the plaster, even from the side.
    def ring(x0,x1,h0,h1,d):
        return [(x0,d,h0),(x1,d,h0),(x1,d,h1),(x0,d,h1)]
    f=ring(outer-.062,inner+.062,z-.059,z+h+.061,y-lift)
    r=ring(outer-.078,inner+.078,z-.074,z+h+.076,y+.004)
    for k in range(4):b.face(ink,r[k-1],r[k],f[k],f[k-1])
    b.panel(ink,outer+.062,inner-.062,z-.059,z+.055,y-lift)
    b.panel(ink,outer+.062,inner-.062,z+h-.057,z+h+.061,y-lift)


def opening(b,x,w,z,h,bars,light=PANE,mode='double'):
    left,right=x-w/2,x+w/2
    recess=.205
    depth=.014
    a,c=z,z+h
    # Solid masonry returns and an angled sill. An open recess, not a dark decal.
    b.face(REEDED,(left,0,a),(left,recess,a),(left,recess,c),(left,0,c))
    b.face(REEDED,(right,recess,a),(right,0,a),(right,0,c),(right,recess,c))
    b.face(SHADE,(left,recess,c),(right,recess,c),(right,0,c),(left,0,c))
    b.face(LIME,(left,-.082,a),(right,-.082,a),(right,recess,a+.023),(left,recess,a+.023))
    if mode=='oak':
        b.panel(WOOD,left,right,a,c,recess)
        b.box(BRONZE,left-.04,right+.04,-.11,.12,a-.03,a+.012)
        for u in (-1,1):
            t=x+u*w*.246
            k=w*.185
            if bars:
                b.panel(SKY,t-k,t+k,a+.38,c-.22,.191)
                for side in (-1,1):
                    p=t+k*side
                    b.panel(BRASS,p-.024,p+.024,a+.36,c-.196,.172)
            else:
                for s in range(-2,3):
                    p=t+w*.086*s
                    b.panel(0x613720,p-.008,p+.008,a+.12,c-.15,.19)
            b.box(BRASS,x+u*.077-.016,x+u*.077+.016,.101,.201,a+1.08,a+1.26)
        b.panel(0x5b3b2b,x-.018,x+.018,a,c,.188)
        surround(b,x,w,0,z,h,FRAME,.025)
        return
    b.panel(light,left,right,a,c,recess)
    # Contrasting recessed rails and a full row of skylight bars over paired casements.
    lintel=z+h*(.723 if mode=='door' else .643)
    if mode=='door':
        b.panel(FRAME,left,right,a,a+.26,.148)
    if mode=='cross':
        lintel=z+h*.472
    b.panel(0x887967,left,right,lintel-.08,lintel+.053,.167)
    for t in (left+.037,right-.037):
        b.panel(FRAME,t-.037,t+.037,a,c,.142)
    b.panel(FRAME,left,right,lintel-.045,lintel+.055,.118)
    b.panel(0xdacdb8,left,right,a,a+.071,.128)
    b.panel(0xece8d9,left,right,c-.076,c,.14)
    for j in range(1,bars):
        k=left+w*j/bars
        b.panel(FRAME,k-.033,k+.033,a,lintel,.133)
    for j in range(1,bars*(3 if mode=='double' else 1)):
        k=left+w*j/(bars*(3 if mode=='double' else 1))
        b.panel(FRAME,k-.018,k+.018,lintel+.04,c-.074,.154)
    if mode=='rose':
        t=lintel+.48
        for j in range(4):
            p=j*pi/2
            b.line(FRAME,(x+.33*cos(p),.143,t+.33*sin(p)),(x-.33*sin(p),.143,t+.33*cos(p)),.016)
    surround(b,x,w,0,z,h,LIME,.036)
    b.box(FRAME,left-.11,right+.11,-.15,.011,a-.106,a-.052)
    b.panel(SHADE,left-.08,right+.08,a-.132,a-.105,-.01)


def wall(b,low,high,windows=(),tone=WALL):
    last=0
    for x,w,z,h,*detail in windows:
        l,r=x-w/2,x+w/2
        b.panel(tone,last,l,low,high)
        b.panel(tone,l,r,low,z)
        b.panel(tone,l,r,z+h,high)
        opening(b,x,w,z,h,*detail)
        last=r
    b.panel(tone,last,b.width,low,high)


def elevation(name,a,b,lower=(),upper=(),material=WALL,full=True,sole=-.84):
    m=Frame(name,a,b)
    wall(m,sole,4.0,lower,material)
    if material==WALL:
        last=0
        for x,w,z,h,*detail in lower:
            if z>=.24:continue
            m.panel(PLINTH,last,x-w/2,-.86,.165,-.014)
            m.panel(REEDED,last,x-w/2,.15,.227,-.02)
            last=x+w/2
        m.panel(PLINTH,last,m.width,-.86,.165,-.014)
        m.panel(REEDED,last,m.width,.15,.227,-.02)
    if full:
        wall(m,4.0,8.07,upper)
        m.panel(WARM,0,m.width,7.77,8.09,-.004)
    return m.finish()


def room(x,w=1.16,bars=2,pane=PANE):
    return (x,w,4.88,1.96,bars,pane,'double' if bars<=2 else 'broad')


def tall(x,w=1.83,bars=3,pane=SKY):
    return (x,w,.98,2.0,bars,pane,'broad')


def house():
    # The long garden elevation is deliberately NOT symmetrical. The blind
    # wall on the right, off-axis door and three left lights identify the house.
    yield elevation('01 | Salón a dveře do zahrady',(0,0),(6.96,-.014),
                    [tall(2.94,3.14,4,GOLD),(6.14,1.34,.04,2.86,2,PANE,'oak')],
                    [room(1.71),room(3.51,1.17,2,SKY),room(5.31)])
    for name,p,q in (('02 | Arkýř vlevo',(6.96,-.014),(9.008,-1.106)),
                     ('03 | Arkýř vpravo',(12.784,-1.084),(14.532,-.033))):
        x=hypot(q[0]-p[0],q[1]-p[1])*.5
        yield elevation(name,p,q,[tall(x,1.42,2,SKY)],[room(x,1.39)])
    yield elevation('04 | Balkon',(9.008,-1.106),(12.784,-1.084),
                    [(1.89,1.84,.99,2.0,4,GOLD,'rose')],[(1.89,1.84,4.035,2.91,3,SKY,'door')])
    yield elevation('05 | Východní část zahradního průčelí',(14.532,-.033),(21.464,-.041),
                    [tall(3.79,3.14,4,PANE)])
    yield elevation('06 | Západní bok',(-.051,10.16),(0,0),
                    [tall(1.76),tall(5.09,2.38,4,PANE),tall(8.42,1.58,2)],
                    [room(1.99),room(5.1,1.55,2,GOLD),room(8.27)])
    yield elevation('07 | Severozápadní uskakující nároží',(.848,10.186),(-.051,10.16))
    yield elevation('08 | Knihovna',(.856,14.946),(.848,10.186),
                    [tall(2.33,1.73,3,GOLD)],[room(2.33)])
    yield elevation('09 | Zahradní křídlo',(7.909,14.946),(.856,14.946),
                    [tall(1.8),tall(5.17,1.8,3,GOLD)],[room(1.7),room(3.57),room(5.42)])
    yield elevation('10 | Chodba',(13.929,12.198),(11.306,12.252),
                    [(1.31,1.27,.1,2.72,0,PANE,'oak')],[room(1.31)])
    yield elevation('11 | Dvůr',(13.777,17.015),(13.929,12.198),
                    [tall(2.15,1.14,2)],[room(1.21,.85,1),room(3.23,.85,1)])
    yield elevation('12 | Kanceláře',(21.48,17.0),(13.777,17.015),
                    [tall(1.91,1.28,2),tall(5.49,2.32,4,PANE)],
                    [room(1.46),room(3.82),room(6.11)])
    yield elevation('13 | Předsíň',(26.227,16.99),(21.48,17.0),[tall(2.21)],full=False)
    yield elevation('14 | Nízký přístavek',(26.335,7.841),(26.227,16.99),
                    [tall(1.89,1.75,3,GOLD),tall(6.53,1.75)],full=False)
    yield elevation('15 | Zaloměné ostění',(24.161,7.834),(26.335,7.841),full=False)
    yield elevation('16 | Cihlový sokl',(24.222,-.475),(24.161,7.834),
                    [tall(1.94,1.55,3,GOLD),tall(6.24,1,2,PANE)],material=FIRED,full=False)
    yield elevation('17 | Hlavní vstup',(21.534,-.488),(24.222,-.475),
                    [(1.31,1.61,.12,2.84,0,PANE,'oak')],full=False)
    yield elevation('18 | Špaleta',(21.464,-.041),(21.534,-.488),full=False)
    b=Frame('19 | Balkón a schodiště na východě',(21.464,-.041),(21.48,17.0))
    wall(b,4.,8.09,[room(1.92),room(4.09), (7.07,1.17,4.079,2.86,1,SKY,'door'),
                   room(11.25,1.34,2,SKY),room(13.78,.53,1),room(14.69,.53,1)])
    b.box(MORTAR,0,8.11,-2.83,.07,3.91,4.041)
    b.box(BRONZE,-.05,8.14,-2.87,.13,4.04,4.09)
    yield b.finish()

    # Seven short chords follow the real cadastral drum. Coloured stair lights
    # face the retaining wall, with a quiet leaded motif on alternating panes.
    b=Frame('20 | Oblé schodiště')
    arc=((11.306,12.252),(11.246,13.346),(11.068,14.155),(10.62,14.79),
         (10.082,15.192),(9.16,15.376),(8.48,15.27),(7.909,14.946))
    for j,(p,q) in enumerate(zip(arc,arc[1:])):
        panel=Frame(f'Vitráže {j+1}',p,q)
        L=panel.width
        panel.panel(WALL,0,L,-.84,8.02)
        if j in (0,2,4,6):
            panel.panel(SHADE,L*.14,L*.86,1.71,6.45,-.02)
            for i in range(4):
                z=1.79+i*1.15
                panel.panel((0x8eabb0,GLASS,.2),L*.204,L*.795,z,z+1.062,-.033)
                panel.face((0xda915f if i%2 else 0x4e7778,GLASS,.19),
                           (.26*L,-.05,z+.53),(.5*L,-.05,z+.19),(.74*L,-.05,z+.53),(.5*L,-.05,z+.89))
        yield panel.finish()
    for p,q in zip(arc,arc[1:]):
        b.face(BRONZE,(*p,7.99),(*q,7.99),(*q,8.1),(*p,8.1))
        b.face(ZINC,(*p,8.1),(*q,8.1),(8.3,11.4,8.61))
    yield b.finish()

def guard(b,points,h,lift=.91,pitch=.19,pale=False):
    for a,c in zip(points,points[1:]):
        n=ceil(hypot(a[0]-c[0],a[1]-c[1])/pitch)
        for t in (h+.062,h+lift*.78,h+lift):
            b.line(FRAME if pale else IRON,(*a,t),(*c,t),.024)
        for j in range(n):
            p=mix(a,c,j/n)
            b.line(FRAME if pale else BRONZE,(*p,h),(*p,h+lift),.027 if j==0 else .015)
    if points[0]!=points[-1]:b.line(BRONZE,(*points[-1],h),(*points[-1],h+lift),.027)


def detail():
    b=Frame('21 | Ocel a sklo')
    # Bowed wrought-iron balcony and brass lozenge (no logo).
    lip=[(10.89+1.29*cos(pi*j/10),-1.11-.88*sin(pi*j/10)) for j in range(11)]
    b.face(LIME,*[(x,y,4.015) for x,y in reversed(lip)])
    b.face(SHADE,*[(x,y,3.892) for x,y in lip])
    for a,c in zip(lip,lip[1:]):
        b.face(LIME,(*c,3.892),(*a,3.892),(*a,4.015),(*c,4.015))
    guard(b,lip,4.014)
    for k in (.30,.39):
        for j in range(16):
            p=j*pi/8
            g=lambda v:(10.89+1.37*k*cos(v),-2.013,4.491+k*sin(v))
            b.line(BRASS,g(p),g(p+pi/8),.017)
    for j in range(16):
        t=j*pi/8
        b.line(BRONZE,(10.89+.407*cos(t),-2.013,4.491+.3*sin(t)),
                      (10.89+.532*cos(t),-2.013,4.491+.39*sin(t)),.011)
    guard(b,[(21.47,.5),(23.81,.5),(23.81,7.53),(21.48,7.53)],4.085)
    # Off-centre glass visor, a folded metal edge and a pair of opal wall lamps.
    for j in range(4):
        x=4.82+.642*j
        p=(x,-.013,3.49); q=(x,-1.036,3.124)
        r=(x+.642,-1.036,3.124); t=(x+.642,-.013,3.49)
        b.face((0xa3b8ad,GLASS,.09),p,q,r,t)
        b.face(TIN,*[(u,v,h-.017) for u,v,h in (t,r,q,p)])
        b.line(IRON,p,q,.024); b.line(IRON,q,r,.032)
        if j==3:b.line(IRON,r,t,.024)
    for x in (4.82,7.20):
        b.line(BRONZE,(x,-.16,2.139),(x,-1.02,3.12),.026)
    for x,y in ((5.29,-.08),(6.93,-.117),(22.91,-.611)):
        z=3.27 if x>10 else 2.58
        b.lathe(BRONZE,x,y,[(z-.24,.046),(z,.046)],6)
        b.lathe(LIGHT,x,y,[(z-.112,.061),(z,.127),(z+.091,.094),(z+.12,.038)],8)
    for x,y,s in ((.42,-.124,-1),(20.95,-.14,-1),(-.11,9.52,1),(14.04,17.119,1),(24.3,.05,1)):
        high=3.946 if x>23 else 7.64
        b.lathe(BRONZE,x,y,[(-.33,.092),(.52,.092),(.61,.061),(high,.061)],8)
        b.line(BRONZE,(x,y,high-.04),(x,y+.58*s,high+.41),.055)
        for z in (.6,2.84,high-.24):
            b.lathe(TIN,x,y,[(z-.04,.087),(z+.04,.087)],8)
    yield b.finish()


def roof_plane(b,a,c,d,e,tile=True):
    # Eave → ridge. Fold the clay into real, band-limited overlapping courses.
    # Unlike a tiled image, each row follows its own hip and reveals a lip.
    if not tile:
        b.face(ZINC,a,c,d,*(() if d==e else (e,)))
        # Straight standing seams stop where they meet a hip, rather
        # than fanning in towards a single point on a pyramidal roof.
        width=hypot(a[0]-c[0],a[1]-c[1])
        half=(width-hypot(d[0]-e[0],d[1]-e[1]))/2
        n=ceil(width/.56)
        rise=tuple(r-l for l,r in zip(mix(a,c,.5),mix(e,d,.5)))
        for j in range(1,n):
            p=mix(a,c,j/n)
            t=min(1.,width*min(j,n-j)/(half*n))
            q=tuple(k+t*u for k,u in zip(p,rise))
            b.line(TIN,p,q,.017)
        b.line(BRONZE,a,e,.034)
        return
    rows=ceil(hypot(*(t-s for s,t in zip(mix(a,c,.5),mix(e,d,.5))))/.344)
    rng=Random(int(9*a[0]+37*c[1]))
    for j in range(rows):
        l,r=mix(a,e,j/rows),mix(c,d,j/rows)
        t,q=mix(a,e,(j+1)/rows),mix(c,d,(j+1)/rows)
        lip=lambda p:(p[0],p[1],p[2]+.025)
        b.face(0x503b35,l,r,lip(r),lip(l))
        # Scalloped clay on the prominent south planes, longer batches
        # on the rear slopes. Baked relief, no aliased UV grid on the hips.
        close=a[1]<-.96 and c[1]<-.96
        count=max(1,ceil(hypot(l[0]-r[0],l[1]-r[1])/(.385 if close else 1.48)))
        for i in range(count):
            u,v=i/count,(i+1)/count
            ink=rng.choice((0x796054,0x826256,0x785b50,0x7d5e51,0x816458))
            A,D=mix(lip(l),lip(r),u),mix(lip(l),lip(r),v)
            if close:
                x,y,h=mix(A,D,.5)
                peak=(x,y,h+.027)
                b.face(ink,A,D,peak)  # exposed nose, facing the garden
                b.face(ink,A,peak,mix(t,q,u))
                b.face(ink,peak,D,mix(t,q,v))
                if j!=rows-1 or e!=d:b.face(ink,peak,mix(t,q,v),mix(t,q,u))
            else:
                b.face(ink,A,D,mix(t,q,v),*(() if j==rows-1 and e==d else (mix(t,q,u),)))
    # Raised edge caps; no high-frequency floating tile decals.
    b.line(0x654942,a,e,.083)


def hip(b,l,r,s,n,h,high,tile=True):
    m,M=min((r-l)/2,(n-s)/2),max((r-l)/2,(n-s)/2)
    a,c,d,e=(l,s,h),(r,s,h),(r,n,h),(l,n,h)
    if M-m<.001:
        A=B=D=E=((l+r)/2,(n+s)/2,high)
    else:
        A,B,D,E=(l+m,s+m,high),(r-m,s+m,high),(r-m,n-m,high),(l+m,n-m,high)
        if r-l>n-s:D,E=B,A
        else:B,D=A,E
    for p,q,u,v in ((a,c,B,A),(c,d,D,B),(d,e,E,D),(e,a,A,E)):
        roof_plane(b,p,q,u,v,tile)
        b.line(BRONZE,p,q,.057)
    if A!=D:b.line(0x76584e if tile else TIN,A,D,.084 if tile else .046)
    b.box(LIME,l+.021,r-.021,s+.021,n-.021,h-.196,h-.052)
    b.box(TIN,l,r,s,n,h-.057,h)


def loft():
    b=Frame('22 | Valby')
    hip(b,-1,22.51,-1,11.1,8.118,12.284)
    hip(b,.094,9.04,6.51,15.78,8.053,10.96)
    hip(b,12.983,22.338,6.56,17.918,8.017,11.04)
    hip(b,20.82,26.99,7.27,17.58,4.136,4.879,False)
    # The shallow secondary hip over the canted bay sits on the main clay plane.
    front=[(6.7,-.99),(8.81,-2.015),(12.97,-2.015),(14.85,-.99)]
    cap=[(9.61,1.74,10.075),(12.028,1.74,10.075)]
    for j,(p,q) in enumerate(zip(front,front[1:])):
        roof_plane(b,(*p,8.141),(*q,8.141),cap[min(j,1)],cap[max(0,j-1)])
        b.face(LIME,(*p,7.918),(*q,7.918),(*q,8.112),(*p,8.112))
        b.line(BRONZE,(*p,8.109),(*q,8.109),.061)
    b.line(0x75554a,(*front[-1],8.141),cap[-1],.083)
    b.face(LIME,*[(x,y,7.918) for x,y in reversed(front)])
    for x,y,z0,z,w in ((13.51,3.96,9.58,13.25,.592),(21.9,16.09,3.82,13.053,.776),
                       (6.67,9.17,8.94,11.834,.58)):
        b.box(FIRED,x-w/2,x+w/2,y-.39,y+.39,z0,z)
        b.box(BRONZE,x-w/2-.043,x+w/2+.043,y-.442,y+.442,z-.158,z-.072)
        b.box(MORTAR,x-w/2-.08,x+w/2+.08,y-.477,y+.477,z-.072,z+.083)
        b.box(IRON,x-.16,x+.16,y-.177,y+.177,z+.083,z+.118)
    # Dormers with white, six-light coupled sashes set deep in zinc cheeks.
    for x in (5.961,15.91):
        b.box(TIN,x-1.115,x+1.115,-.452,2.604,8.452,9.808)
        b.box(IRON,x-1.29,x+1.29,-.688,2.833,9.83,9.92)
        b.box(0x867668,x-1.316,x+1.316,-.715,2.843,9.912,9.966)
        b.box(LIME,x-1.242,x+1.242,-.64,2.805,9.71,9.88)
        b.box(0x4d4641,x-1.11,x+1.11,-.591,.15,8.471,8.552)
        for j in (-1,1):
            t=x+j*.394
            b.panel(SKY,t-.362,t+.362,8.784,9.415,-.465)
            surround(b,t,.749,-.475,8.784,.634,FRAME,.012)
            for u in (-.122,.122):
                b.panel(FRAME,t+u-.015,t+u+.015,8.811,9.39,-.485)
            b.panel(FRAME,t-.364,t+.364,9.07,9.103,-.492)
    # Flashings of flush skylights follow the main eastern hip.
    for y in (3.77,6.47):
        def light(l,r,t,h,ink):
            v=lambda x,w:(x,w,8.118+(22.51-x)*4.166/6.05+h)
            b.face(ink,v(l,y-t),v(r,y-t),v(r,y+t),v(l,y+t))
        light(19.155,20.184,.494,.059,BRONZE)
        light(19.236,20.113,.416,.08,SKY)
    yield b.finish()

    b=Frame('23 | Vyhlídková věžička')
    x,y=10.881,5.045
    ring=[(x+1.48*cos(pi*(j+.5)/4),y+1.48*sin(pi*(j+.5)/4)) for j in range(8)]
    b.face(ZINC,*[(*p,13.021) for p in ring])
    for a,c in zip(ring,ring[1:]+ring[:1]):
        b.face(TIN,(*a,10.98),(*c,10.98),(*c,12.958),(*a,12.958))
        for h in (11.824,12.343,12.99):
            b.line(BRONZE,(*a,h),(*c,h),.033)
    guard(b,ring+ring[:1],13.021,.89,.147,True)
    b.box(FRAME,x-.622,x+.622,y-.635,y+.635,13.02,14.894)
    for j in (-1,1):
        for p,q in (((x-.487,y+j*.649),(x+.487,y+j*.649)),((x+j*.635,y-.48),(x+j*.635,y+.48))):
            a,c=(p,q) if ((p[0]<q[0])==(j<0)) else (q,p)
            b.face(PANE,(*a,14.267),(*c,14.267),(*c,14.714),(*a,14.714))
            b.line(FRAME,(*mix(p,q,.5),14.237),(*mix(p,q,.5),14.731),.027)
    b.box(LIME,x-.797,x+.797,y-.827,y+.827,14.806,14.94)
    b.box(BRONZE,x-.863,x+.863,y-.86,y+.86,14.93,15.017)
    b.lathe(BRONZE,x,y,[(15.017,.279),(15.177,.122),(15.33,.062),(15.55,.128),
                         (15.649,.051),(17.147,.017)],10)
    yield b.finish()

class Grade:
    """The triangle split and height samples are identical to Survey.TerrainHeight."""
    def __init__(self):
        with (RESOURCES/'Slope.bytes').open('rb') as f:
            magic,self.x,self.z,e,n=unpack('<4s4i',f.read(20))
            assert magic==b'ZL01'
            w=(e-self.x)//4+1
            self.rows=[unpack(f'<{w}f',f.read(w*4)) for _ in range((n-self.z)//4+1)]

    def __call__(self,u,v):
        x,z=world(u,v)
        s,t=(x-self.x)/4,(z-self.z)/4
        i,j=int(s),int(t)
        s,t=s-i,t-j
        a,b=self.rows[j][i:i+2]
        c,d=self.rows[j+1][i:i+2]
        g=a*(1-s-t)+b*s+c*t if s+t<=1 else d*(s+t-1)+b*(1-t)+c*(1-s)
        return g+.10-DATUM


def terrace(grade):
    # The private drive crosses the arcade. Retain the playable walking plane
    # rather than making a high decorative plinth the player would walk through.
    b=Frame('24 | Dlažba a práh')
    def cover(l,r,s,n,ink,dx=1.046,dy=.935):
        nx,ny=ceil((r-l)/dx),ceil((n-s)/dy)
        row=[]
        for j in range(ny+1):
            last,row=row,[]
            y=s+(n-s)*j/ny
            for i in range(nx+1):
                x=l+(r-l)*i/nx
                row.append((x,y,grade(x,y)+.026))
                if i*j:
                    b.face(ink,last[i-1],last[i],row[i],row[i-1])
    cover(-4.543,26.341,-4.392,-4.12,(0x8e7965,STONE,0))
    cover(-4.543,26.341,-4.12,-.159,(0xb9a68c,STONE,0))
    cover(-4.543,26.341,-.159,.088,(0x93765f,STONE,0))
    # Same facing across the run-in from the east; curved hedge island
    # rather than leaving the service spur as a grey dead end in the lawn.
    paving=(0xb6ab92,STONE,0)
    cover(26.341,39.73,-4.392,-.159,paving)
    cover(26.341,39.73,-.159,.088,paving)
    cover(24.172,26.35,.088,7.832,paving)
    cover(26.35,39.73,7.832,14.95,paving,1.36,1.11)
    # Right half-ellipse and a narrow kerb. Leave the existing grass inside.
    prev=None
    for j in range(25):
        t=-pi/2+j*pi/24
        right=31.87+3.99*cos(t);v=3.96+3.872*sin(t)
        row=[]
        for i in range(7):
            x=right+(39.73-right)*i/6
            row.append((x,v,grade(x,v)+.026))
        if prev:
            for i in range(6):b.face(paving,prev[i],prev[i+1],row[i+1],row[i])
            b.line(MORTAR,prev[0],row[0],.041)
        prev=row
    # The low rail stands on the downhill pavement by the east annex.
    # Place the posts at grade, not at the higher ground-floor threshold.
    rail=[(26.364,8.22),(26.302,14.79)]
    guard(b,rail,min(grade(*point) for point in rail),.97,.379)
    # A shallow front edging, not a retaining wall across the access.
    for i in range(23):
        x=-.29+i*.97;l,r=x,x+.968
        z,w=grade(l,-4.395),grade(r,-4.395)
        b.face(MORTAR,(l,-4.395,z-.13),(r,-4.395,w-.13),(r,-4.395,w+.03),(l,-4.395,z+.03))
    for x,w,y in ((6.14,1.66,0),(22.91,2.1,-.48)):
        b.box(IRON,x-w/2,x+w/2,y-.733,y+.045,-.18,.065)
        for j in range(6):
            v=y-.68+.11*j
            b.box(TIN,x-w/2+.065,x+w/2-.065,v,v+.031,.063,.071)
    yield b.finish()

    b=Frame('25 | Sloupky a pavilony')
    # Solid pillars, not an invisible wall across either of the two arcades.
    for x in (3.20,8.29,13.38,18.47):
        b.box(PIER,x-.311,x+.311,-4.341,-3.719,-.685,3.91)
        b.box(MORTAR,x-.338,x+.338,-4.368,-3.692,-.697,.147)
        b.box(BRONZE,x-.33,x+.33,-4.36,-3.70,3.796,3.879)
        b.box(IRON,x-.344,x+.344,-4.37,-3.69,3.879,3.917)
    for x in (-4.051,-.74,22.422,25.733):
        for y in (-3.903,-.521):
            b.box(FIRED,x-.478,x+.478,y-.478,y+.478,-.66,3.56)
            b.box(MORTAR,x-.495,x+.495,y-.495,y+.495,-.672,.112)
    yield b.finish()


def shade():
    b=Frame('26 | Dva měděné pavilony')
    for x in (-2.3955,24.0775):
        b.box(FIRED,x-2.133,x+2.133,-4.381,-.043,3.492,4.059)
        b.box(LIME,x-2.15,x+2.15,-3.451,-.952,3.352,3.51)
        b.box(LIME,x-1.182,x+1.182,-4.394,-.029,3.357,3.535)
        hip(b,x-2.24,x+2.24,-4.483,.039,4.181,4.582,False)
        b.lathe(LIGHT,x,-2.262,[(3.379,.152),(3.497,.161)],10)
    yield b.finish()

    b=Frame('27 | Bílá pergola')
    for v in (-4.17,-3.884):
        b.box(0xc6b898,-.298,21.984,v-.056,v+.056,3.916,4.035)
    for j in range(44):
        x=-.042+j*.509
        b.profile(0xe4ddc9,x-.062,x+.062,[(-4.409,4.031),(-3.592,4.031),
            (-3.52,4.171),(-4.493,4.171)])
    yield b.finish()


def garden(grade):
    rng=Random(1911)
    b=Frame('28 | Tvarovaný zimostráz')
    # Low clipped crescent around a bed on the east approach. The foliage is soft.
    cx,cy=31.87,3.87
    def arc(t,r,h):
        x,y=cx+3.45*r*cos(t),cy+4.13*r*sin(t)
        return x,y,grade(x,y)+h
    prev=None
    for i in range(25):
        t=(-.43+i/24*.87)*pi
        row=[arc(t,k,h+rng.uniform(-.041,.041)) for k,h in
             ((.829,.035),(1.035,.037),(1.017,.61),(.977,.717),(.876,.72),(.829,.569))]
        if prev is not None:
            for j,color in enumerate((0x47472c,0x69743c,0x859247,0x94a356,0x84904d,0x586637)):
                b.face((color,6,0),row[j],row[(j+1)%6],prev[(j+1)%6],prev[j])
        if i==0:b.face((0x515e3a,6,0),*row)
        prev=row
    b.face((0x515e3a,6,0),*row[::-1])
    # A small abstract twist in patinated timber. No cast of real people.
    h=grade(cx,cy)
    b.box(MORTAR,cx-.38,cx+.38,cy-.38,cy+.38,h-.18,h+.25)
    b.lathe(IRON,cx,cy,[(h+.24,.211),(h+.39,.186)],8)
    prev=None
    for j in range(8):
        t=.42*j
        row=[(cx+.28*cos(t+k*pi/2),cy+.28*sin(t+k*pi/2),h+.34+.337*j) for k in range(4)]
        if prev:
            for k in range(4):b.face((0x754931 if k%2 else 0x905837,10,0),prev[k-1],prev[k],row[k],row[k-1])
        prev=row
    b.face(BRASS,*row)
    yield b.finish()

    b=Frame('29 | Podrost a záhony')
    def plant(x,y,r):
        z=grade(x,y)
        n=7
        prev=None
        for j,(d,h) in enumerate(((.48,-.076),(.99,.33),(.76,.67),(.29,.93))):
            row=[]
            for k in range(n):
                t=k*2*pi/n+.27*j
                w=r*d*rng.uniform(.85,1.21)
                row.append((x+cos(t)*w,y+sin(t)*w,z+r*(h+rng.uniform(-.14,.093))))
            if prev:
                colors=((0x445431,0x4c5728),(0x647639,0x718445),(0x819644,0x77934e))
                for k in range(n):
                    b.face((rng.choice(colors[j-1]),6,0),prev[k-1],prev[k],row[k],row[k-1])
            prev=row
        b.face((0x778437,6,0),*row)
    for x,y,r,n in [(cx-1.06,cy+1.66,.47,6),(cx-.81,cy-1.49,.62,6),
                    (cx+1.27,cy+.19,.44,3),(15.66,-.32,.236,4),(20.14,-.38,.29,5),(-1.168,7.19,.67,5),(-1.49,3.71,.89,4),
                    (3.23,16.18,.68,5),(21.89,18.51,.49,4),(27.243,14.61,.39,3)]:
        for i in range(n):
            t=2*pi*i/n
            u,v=x+r*cos(t),y+r*sin(t)
            plant(u,v,r*rng.uniform(.67,1.16))
            if i%2:continue
            for j in range(2):
                t0=t+.84*j
                p=u+.19*cos(t0);q=v+.19*sin(t0);h=grade(p,q)+r*(1.025+.26*rng.random())
                b.line(0x687341,(p,q,h-.5),(p,q,h),.011)
                b.lathe(rng.choice((0xc35642,0xeee4c6,0xd97552)),p,q,[(h,.031),(h+.071,.082)],5)
    yield b.finish()

    b=Frame('30 | Smrk u západní cesty')
    x,y=-5.34,-10.07
    z=grade(x,y)
    b.lathe((0x70604d,10,0),x,y,[(z-.36,.33),(z+.74,.212),(z+8.461,.079)],9)
    for n in range(9):
        r=2.706-.248*n
        h=z+1.29+n*1.173
        for j in range(9):
            a=n*2.39+j*2*pi/9
            def limb(t,d,w):
                return x+cos(t)*d*r,y+sin(t)*d*r,h+w
            left=limb(a-.38,.79,.42)
            right=limb(a+.38,.74,.36)
            tip=limb(a,rng.uniform(.873,1.205),rng.uniform(-.27,.14))
            p=limb(a,.41,1.078);q=limb(a,0,1.973)
            for tri in ((left,tip,p),(tip,right,p),(p,right,q),(q,left,p)):
                b.face((rng.choice((0x446148,0x3f5844,0x516844,0x435f45)),6,0),*tri)
            b.face((0x324436,6,0),tip,left,q,right)
            # Uneven terminal sprays break up the regular tier silhouette.
            for side in (-1,1):
                sprig=limb(a+side*.225,rng.uniform(.93,1.14),rng.uniform(-.234,.09))
                bud=limb(a+side*.138,.76,.53)
                blade=[left,sprig,bud] if side<0 else [bud,sprig,right]
                b.face((rng.choice((0x40593e,0x59744c,0x4e6b4d)),6,0),*blade)
                b.face((0x344c39,6,0),*([bud,sprig,tip] if side<0 else [tip,sprig,bud]))
    yield b.finish()


if __name__=='__main__':
    bpy.ops.wm.read_factory_settings(use_empty=True)
    grade=Grade()
    export('BataVilla',[*house(),*detail(),*loft(),*terrace(grade),*garden(grade)])
    export('BataArbour',list(shade()))
    if '--save' in sys.argv:
        bpy.ops.wm.save_as_mainfile(filepath=str(Path(sys.argv[sys.argv.index('--save')+1]).resolve()))
