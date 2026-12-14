"""Generate the actual opt-in Castle Park meshes, no network or new textures.

Use the original Park canopy UV/packing format for its unchanged URP material.
Only explicit pre-existing Centre roots are eligible. Branch frames and foliage
volumes form two hand-tuned shape families, not a reconstruction of given species.
"""
from collections import defaultdict
import gzip
from math import cos, floor, hypot, pi, sin
from pathlib import Path
from random import Random
import struct
import sys

sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'ParkArt'))
from survey import RES, Tile
from bake import Grove, add, cross, dot, mix, mul, sub, unit, GOLDEN, UP, allowed

PACK=RES/'CastleCanopy.bytes'
# x, z, kind, height, shoulder width, trunk radius, deliberately rotated crown.
# Heights, branching and width are game-scale art, not a named tree inventory.
ROOTS=(
    (489,160,'upright',7.9,2.10,.172,89),
    (499,160,'spreading',9.62,3.58,.203,40),
    (499,173,'spreading',10.15,3.84,.212,197),
    (510,184,'upright',8.4,2.23,.186,75),
    (518,189,'spreading',9.75,3.63,.202,135),
    (526,171,'spreading',8.42,3.36,.192,227),
    (531,163,'upright',7.0,1.87,.155,9),
    (536,172,'upright',8.02,2.10,.172,282),
    (538,189,'spreading',10.55,3.79,.216,26),
)
# azimuth, trunk takeoff, radial reach, terminal rise, and sag. Central gaps
# are composed at scaffold level. Late bifurcations go to one side, not into
# a repeating 360-degree frond arrangement.
ARMS={
    'spreading':(
        (-44,.30,.93,.59,.63),(111,.36,.91,.65,.44),(-138,.40,.87,.61,.58),
        (39,.43,.98,.70,.42),(174,.51,.73,.77,.32),(-79,.57,.67,.84,.30),
        (89,.65,.60,.94,.18),(-11,.71,.42,.99,.14),(-152,.71,.39,.91,.26),
    ),
    'upright':(
        (14,.38,.84,.72,.24),(-113,.42,.81,.76,.14),(126,.49,.93,.83,.16),
        (-40,.56,.77,.91,.09),(63,.65,.67,.96,.08),(-156,.72,.49,.96,.03),
        (8,.79,.43,1.0,.035),(118,.83,.31,.99,.025),
    ),
}

class StableGrove(Grove):
    def bytes(self,u,v):
        # Millimetre quantization can flatten the very last twig segment.
        # Remove those faces from the binary, not just from the preview.
        raw=super().bytes(u,v)
        nv,ni=struct.unpack_from('<2i',raw)
        off=8+nv*17
        verts=[struct.unpack_from('<3h',raw,8+i*17) for i in range(nv)]
        ids=[]
        for a,b,c in struct.iter_unpack('<3H',raw[off:]):
            if any(cross(sub(verts[b],verts[a]),sub(verts[c],verts[a]))):
                ids.append((a,b,c))
        return struct.pack('<2i',nv,3*len(ids))+raw[8:off]+b''.join(struct.pack('<3H',*f) for f in ids)


def radii(n,f):
    return [f(i/(n-1)) for i in range(n)]

def center(path,t):
    f=max(0.,min(len(path)-1.00001,t*(len(path)-1)))
    i=int(f)
    return mix(path[i],path[i+1],f-i)

def limb(g,p,r,s,tint,repeat):
    """Tapered tubes with a broad bark fork attachment and actual UV seams."""
    g.tube(p,r,s,[tint]*(len(p)-1),repeat)

def tint(k,j=0):
    return (184+j,177+j,161+j) if k=='spreading' else (202+j,202+j,184+j)

def cap(g,p,d,r,col):
    # Covers the eye-visible leader tips; zero-thickness holes don't reveal sky.
    n=unit(d)
    u=unit(cross(n,(1.,0.,.2)))
    v=unit(cross(n,u))
    for k in range(5):
        dirs=[add(mul(u,cos(2*pi*q/5)),mul(v,sin(2*pi*q/5))) for q in (k,k+1)]
        a,b=[add(p,mul(q,r)) for q in dirs]
        j=len(g.vertices)
        g.vertices.extend((*x,*n,s,t,*col,0) for x,s,t in ((p,.5,0.),(a,.59,.015),(b,.41,.015)))
        g.indices.extend(j+i for i in ((0,1,2) if dot(n,cross(sub(a,p),sub(b,p)))>=0 else (0,2,1)))

def data(tile,root):
    x,z,kind,h,w,rad,a=root
    base=tile.height(x,z)
    a=a*pi/180
    rng=Random(int(x*16384)*39971+int(z*16384)*19117)
    large=kind=='spreading'
    def p(t,side=0.,forward=0.):
        return (x+cos(a)*side+cos(a+pi/2)*forward,base+h*t,z+sin(a)*side+sin(a+pi/2)*forward)
    # Different pitch above the first fork, not a straight cone. Flare
    # remains centred on the unchanged stock trunk and occupies <.39 m.
    spine=[p(0),p(.035,.006),p(.13,.04),p(.28,.11,-.04),p(.43,.18,-.045),
           p(.60,.23,-.05),p(.77,.38,.14),p(.90,.52,.18),p(1.,.51,.19)]
    spine[0]=sub(spine[0],(0.,.11,0.))
    # Dimensional radial profile softened by first knots at old stock base.
    stem=[1.29,1.11,1.0,.83,.73,.54,.39,.205,.048]
    main=[]
    for k,(az,st,reach,end,sag) in enumerate(ARMS[kind]):
        theta=a+az*pi/180+rng.uniform(-.08,.08)
        rr=w*reach*rng.uniform(.91,1.055)
        # Interpolate by explicit vertical trunk stations, not by polygon index.
        for j in range(len(spine)-1):
            if spine[j][1]<=base+h*st<=spine[j+1][1]:
                sy=base+h*st
                start=mix(spine[j],spine[j+1],(sy-spine[j][1])/(spine[j+1][1]-spine[j][1]))
                break
        end_y=base+h*end + rng.uniform(-.13,.14)
        slope=end_y-start[1]
        bends=[]
        for t in (0.,.18,.39,.62,.82,1.):
            a0=theta+(.19 if k%2 else -.11)*sin(pi*t)
            r=rr*t
            sag0=sag*sin(pi*t)**1.4
            height=start[1]+slope*(.61*t+.39*t*t)-sag0
            bends.append((start[0]+cos(a0)*r,height,start[2]+sin(a0)*r))
        thick=rad*(.66-.032*k)
        branches=[]
        for j in range(5 if large else 4):
            t=.37+.13*j
            root0=center(bends,t)
            side=-1 if (k+j)%2 else 1
            azimuth=theta+side*rng.uniform(.37,1.35)
            ext=rng.uniform(.71,1.30)*(1. if large else .77)*(1.-.065*j)
            ytop=rng.uniform(.25,.68)*(1.4 if not large else 1.)
            high=add(root0,(cos(azimuth)*ext,ytop,sin(azimuth)*ext))
            knuckle=mix(root0,high,.56)
            knuckle=add(knuckle,(-sin(azimuth)*.17,ytop*.12,cos(azimuth)*.17))
            branch=(root0,knuckle,high)
            shoots=[]
            # Sprays are anchored continuously on actual tapering fork tubes.
            # Outer half has staggered grouped flights and small air holes,
            # as opposed to isotropic intersections of huge cards.
            for l in range(8):
                t0=.23+.10*l
                root1=center(branch,t0)
                c=(-1,1,1,-1,1,-1,-1,1)[l]
                yaw=azimuth+c*rng.uniform(.46,1.38)
                rise=rng.uniform(-.22,.55)+(.13 if not large else .0)
                dr=unit((cos(yaw),rise,sin(yaw)))
                length=rng.uniform(.61,1.15)*(1.09 if large else .96)
                width=length*rng.uniform(.78,1.26)
                palette=(0,1,2,0,2,1,0,1,2,0,3,4) if large else (0,1,2,0,2,1,0,0,2,4,0)
                slot=palette[(k*7+j*3+l*5)%len(palette)]
                seed=rng.getrandbits(30)
                shoots.append((root1,dr,width,length,slot,seed))
            # Finish with two uneven fans past the taper, not a ball.
            for l in range(2):
                dr=unit((cos(azimuth+l*.76),rng.uniform(.09,.37),sin(azimuth+l*.76)))
                shoots.append((high,dr,rng.uniform(.73,1.0),rng.uniform(.66,1.16),l,rng.getrandbits(30)))
            branches.append((branch,thick*(.205-.021*j),shoots))
        main.append((bends,thick,branches))
    # Small crown accents near the leader. No separate populated grass,
    # foliage coverage under 2.45 m, shadows retain old shader semantics.
    leader=[]
    for b in range(28 if large else 21):
        i=b*GOLDEN+a
        t=rng.uniform(.64,.99)
        root0=center(spine,t)
        dr=unit((cos(i),rng.uniform(.2,.8),sin(i)))
        leader.append((root0,dr,rng.uniform(.56,1.17),rng.uniform(.64,1.04),b%3,rng.getrandbits(30)))
    return spine,stem,main,leader

def leaf(g,tile,spec,near,wide=1.):
    at,dr,width,length,slot,seed=spec
    p0,i0=len(g.vertices),len(g.indices)
    g.spray(at,dr,width*wide,length*(1.025 if wide>1 else 1.),slot,Random(seed),
            bend=.13 if near else .08,base_mode=132,top_mode=228)
    # A sagged spray is not just lowered into the uneven lawn. Preserve
    # a real eye-height lane; do not slide the attachment off its branch.
    if min(y-tile.height(x,z) for x,y,z,*_ in g.vertices[p0:])<2.58:
        del g.vertices[p0:]
        del g.indices[i0:]

def tree(g,tile,root,near):
    _,_,kind,h,w,rad,_=root
    spine,stem,main,leader=data(tile,root)
    c=tint(kind)
    if near:
        limb(g,spine,[rad*r for r in stem],14,c,.977)
    else:
        ids=(0,1,3,4,6,8)
        limb(g,[spine[i] for i in ids],[rad*stem[i] for i in ids],8,c,.983)
    cap(g,spine[-1],sub(spine[-1],spine[-2]),rad*.047,c)
    for k,(frame,thick,banks) in enumerate(main):
        use=frame if near else [frame[i] for i in (0,2,4,5)]
        limb(g,use,radii(len(use),lambda t:thick*(.05+.95*(1-t)**1.29)),8 if near else 5,c,max(.08,thick*4.8))
        for index,(twig,r,sprays) in enumerate(banks):
            limb(g,twig if near else (twig[0],twig[-1]),(r,r*.41,r*.16) if near else (r,r*.24),
                 5 if near else 4,tint(kind,-5),max(.064,r*4.4))
            for j,shoot in enumerate(sprays):
                if near or j in (0,2,5,7,9):
                    leaf(g,tile,shoot,near,1.0 if near else 1.16)
                if near and j in (3,6):
                    # Tiny two-join secondary shoot: visible along a leaf fan
                    # at eye height, entirely absent from the mid mesh.
                    p,d,*_=shoot
                    q=add(p,mul(d,.21))
                    r1=add(q,mul(add(d,(0.,.22,0.)),.24))
                    limb(g,(p,q,r1),(.009,.0054,.002),4,tint(kind,-19),.064)
    for b,spec in enumerate(leader):
        if near or b%2==0:
            leaf(g,tile,spec,near,1.0 if near else 1.11)

def bake():
    tile=Tile()
    allowed_roots=set(tile.trees)
    groups=defaultdict(lambda:(StableGrove(),StableGrove()))
    for r in ROOTS:
        x,z,*_=r
        assert (x,z) in allowed_roots and tile.surface(x,z)==27 and not allowed(tile,x,z)
        gs=groups[floor(x/32),floor(z/32)]
        for idx,g in enumerate(gs):tree(g,tile,r,idx==0)
    with PACK.open('wb') as archive,gzip.GzipFile(filename='',mode='wb',fileobj=archive,mtime=0) as f:
        f.write(struct.pack('<4si',b'ZK01',len(ROOTS)))
        for x,z,*_ in ROOTS:f.write(struct.pack('<ff',x,z))
        f.write(struct.pack('<i',len(groups)))
        for (u,v),gs in sorted(groups.items()):
            f.write(struct.pack('<2i',u,v))
            for g in gs:f.write(g.bytes(u,v))
    counts=[[sum(len(gs[k].indices)//3 for gs in groups.values()),sum(len(gs[k].vertices) for gs in groups.values())] for k in range(2)]
    print(f'{len(ROOTS)} unchanged roots / {len(groups)} atlas cells. Raw [tris,verts] near/mid={counts}; {PACK.stat().st_size} B.')

if __name__=='__main__':bake()
