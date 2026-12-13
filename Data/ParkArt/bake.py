"""Model Park Komenského's walk from the real Centre tile, without re-draping trees."""
from collections import defaultdict, Counter
import gzip
from math import sin, cos, pi, sqrt, hypot, floor
from random import Random
from struct import Struct
from survey import RES, Tile

GOLDEN=pi*(3-sqrt(5))
UV=Struct('<3h3b2H4B')
I=Struct('<i')
CARD_GUTTER=3/1024


def add(a,b): return tuple(x+y for x,y in zip(a,b))
def sub(a,b): return tuple(x-y for x,y in zip(a,b))
def mul(a,k): return tuple(x*k for x in a)
def mix(a,b,t): return add(a,mul(sub(b,a),t))
def cross(a,b): return (a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0])
def dot(a,b): return sum(x*y for x,y in zip(a,b))
def unit(a): return mul(a,1/hypot(*a))
UP=(0,1,0)


class Grove:
    def __init__(self):
        self.vertices,self.indices=[],[]

    def quad(self,points,normals,uvs,color,modes):
        j=len(self.vertices)
        self.vertices.extend((*p,*n,*u,*color,m) for p,n,u,m in zip(points,normals,uvs,modes))
        a,b,c=points[:3]
        if dot(normals[0],cross(sub(b,a),sub(c,a)))<0:
            self.indices.extend(j+k for k in (0,2,1,0,3,2))
        else:
            self.indices.extend(j+k for k in (0,1,2,0,2,3))

    def tube(self,path,radii,sides,colors,wrap):
        """One tapered bark-covered, round limb, no endcaps between joints."""
        normals=[]; rings=[]; distance=0.
        for j,(p,r) in enumerate(zip(path,radii)):
            axis=unit(sub(path[min(j+1,len(path)-1)],path[max(j-1,0)]))
            u=unit(cross(axis,(.91,.03,-.33)))
            v=unit(cross(u,axis))
            if j: distance+=hypot(*sub(p,path[j-1]))
            rr=[]
            for k in range(sides+1):
                a=2*pi*(k%sides)/sides
                n=add(mul(u,cos(a)),mul(v,sin(a)))
                rr.append((add(p,mul(n,r*(1+.07*sin(3*a+.3*j)))),n,(min(1.0,wrap)*k/sides,distance*.06)))
            rings.append(rr)
        for j in range(len(rings)-1):
            t0,t1=rings[j:j+2]
            for k in range(sides):
                v=[t0[k],t0[k+1],t1[k+1],t1[k]]
                self.quad(*(list(z) for z in zip(*v)),colors[j],(0,0,0,0))

    def spray(self,p,spine,w,h,slot,rng,bend=.08,base_mode=142,top_mode=238):
        """A non-billboard cutout on a shallow folded leaf-shaped surface."""
        up=unit(spine)
        across=unit(cross(up,(0,.02,1) if abs(up[1])>.98 else UP))
        front=unit(cross(across,up))
        twist=rng.uniform(-1.18,1.18)
        across,front=add(mul(across,cos(twist)),mul(front,sin(twist))),add(mul(across,-sin(twist)),mul(front,cos(twist)))
        tone=rng.randint(182,251)
        tint=(tone,min(255,tone+3),max(0,tone-rng.randint(0,7)))
        U,V=(slot%4)*.25,(slot//4)*.25
        def row(t):
            sag=sin(t*pi)*h*bend-t*t*h*.038
            return [add(add(add(p,mul(up,(t-.102)*h)),mul(front,sag)),mul(across,w*k)) for k in (-.5,.5)]
        def uv(t):
            return [(U+CARD_GUTTER,V+CARD_GUTTER+t*(.25-2*CARD_GUTTER)),
                    (U+.25-CARD_GUTTER,V+CARD_GUTTER+t*(.25-2*CARD_GUTTER))]
        # Foliage normals gently favor the sky rather than rendering as flat same-colored paper.
        n=unit(add(mul(front,.62),mul(UP,.54 if front[1]>=0 else -.54)))
        mid=(base_mode+top_mode)//2
        for a,b,lo,hi in ((0,.53,base_mode,mid),(.53,1,mid,top_mode)):
            self.quad(row(a)+row(b)[::-1],[n]*4,uv(a)+uv(b)[::-1],tint,(lo,lo,hi,hi))

    def scatter(self,survey,x,z,scale,slot,rng):
        theta=rng.random()*2*pi
        c,s=cos(theta),sin(theta)
        points=[]
        for a,b in ((-.5,-.5),(-.5,.5),(.5,.5),(.5,-.5)):
            u,v=x+scale*(a*c+b*s),z+scale*(b*c-a*s)
            if not lawn(survey,u,v,.24):
                return False
            points.append((u,survey.height(u,v)+.119,v))
        U,V=(slot%4)*.25+CARD_GUTTER,(slot//4)*.25+CARD_GUTTER
        d=.25-2*CARD_GUTTER
        k=rng.randint(175,235)
        self.quad(points,[UP]*4,[(U,V),(U,V+d),(U+d,V+d),(U+d,V)],(k,k,max(0,k-8)),(1,)*4)
        return True

    def bytes(self,u,v):
        # Keep duplicate photo cards separable, but weld the identical rims
        # and two folded halves. Store local metre offsets at 1/512 m.
        tiles={}
        remap=[]
        for px,py,pz,nx,ny,nz,a,b,r,g,k,m in self.vertices:
            pack=UV.pack(round((px-32*u-16)*512),round(py*512),round((pz-32*v-16)*512),
                         *(round(n*127) for n in (nx,ny,nz)),round(a*65535),round(b*65535),r,g,k,m)
            remap.append(tiles.setdefault(pack,len(tiles)))
        assert len(tiles)<60000
        indices=Struct('<H')
        return I.pack(len(tiles))+I.pack(len(self.indices))+b''.join(tiles)+b''.join(indices.pack(remap[q]) for q in self.indices)



def lawn(tile,x,z,r=.35):
    return all(tile.surface(x+u,z+v)==27 for u,v in
               [(0,0),(r,0),(-r,0),(0,r),(0,-r),(.70*r,.70*r),(.70*r,-.70*r),(-.70*r,.70*r),(-.70*r,-.70*r)])


def allowed(t,x,z):
    return 426<x<609 and 46<z<69+.253*(x-400) and lawn(t,x,z,.30)


class Tree:
    def __init__(self,tile,g,x,z):
        self.g,self.x,self.z=g,x,z
        self.r=r=Random(int(x*16384)*97411+int(z*16384)*11003)
        self.grade=tile.height(x,z)
        self.rot=r.random()*2*pi
        d=r.random()
        # Continuous bands of limes, rounded maples, upright hornbeams and lighter birches.
        # These are silhouette families, not a claim about a tree inventory.
        self.kind=2 if z<66 and d>.51 else 3 if x>500 and d<.24 else 1 if d>.70 or x>570 and d>.48 else 0
        self.h=(8.86,8.35,9.42,8.23)[self.kind]*r.uniform(.81,1.12)
        self.rise=(3.0,2.95,2.78,2.94)[self.kind]*r.uniform(.93,1.09)
        self.width=(3.77,3.54,2.02,2.58)[self.kind]*r.uniform(.75,1.15)
        self.girth=r.uniform(.141,.188)*(1 if self.kind in (0,1) else .85)
        self.bark=(175,156,135) if self.kind==1 else (183,171,153) if self.kind==0 else (236,227,202) if self.kind==3 else (144,137,123)
        lean=r.uniform(.23,.52)
        self.spine=[(x+cos(self.rot)*lean*t*t,self.grade+self.h*t,z+sin(self.rot)*lean*t*t) for t in (0,.26,.43,.63,.82,1)]
        self.spine[0]=add(self.spine[0],(0,-.055,0))  # buttress touches, never floats
        self.spine[1]=add(self.spine[1],(0,.01,0))
        self.palette=(0,6,3,0)[self.kind]
        if self.kind==1 and d>.87:self.palette=9
        self.density=5 if self.kind==3 else 7

    def limb(self,p,q,k,main=False):
        a=mul(self.bark,1.0 if main else .92)
        self.g.tube([p,q],(k,k*.24),5,[tuple(map(int,a))],max(.072,k*5.4))

    def leafbank(self,center,direction,outer,r,slot):
        # The leaves grow *from* a shoot. Mostly oblique/horizontal sprays keep
        # a textured canopy from the raised game lens without facing it.
        theta=outer+self.r.uniform(-1.32,1.32)
        v=unit((cos(theta),r.uniform(-.27,.91),sin(theta)))
        length=r.uniform(.53,1.13) if self.kind==3 else r.uniform(.72,1.24)
        shift=mul(direction,r.uniform(.004,.25))
        p=add(center,shift)
        self.g.spray(p,v,length*(.59+r.random()*.5),length,slot,r)

    def mesh(self,terrain):
        r=self.r
        n=8 if self.kind in (0,1) else 9
        self.g.tube(self.spine,[self.girth*t for t in (1,.94,.79,.53,.29,.034)],
                    9,[self.bark]*5,.988)
        for i in range(n):
            t=i/(n-1)
            az=self.rot+GOLDEN*i+r.uniform(-.32,.37)
            spread=self.width*(sqrt(max(.10,1-((t-.27)/.78)**2)) if self.kind!=2 else (1-.61*t))
            reach=spread*r.uniform(.69,1.05)
            sx,sz=cos(az),sin(az)
            zmid=self.rise+(self.h-self.rise)*t*.73
            start=(self.x,self.grade+zmid,self.z)
            if i>=3:
                ln=(zmid/self.h)**2
                start=add(start,mul(sub(self.spine[-1],(self.x,self.grade+self.h,self.z)),ln))
            tip=(self.x+sx*reach,self.grade+self.rise+(self.h-self.rise)*(.36+.51*t)+r.uniform(-.34,.42),
                 self.z+sz*reach)
            ankle=(self.x+sx*reach*.48,self.grade+zmid+(tip[1]-start[1])*.51,self.z+sz*reach*.46)
            self.g.tube((start,ankle,tip),(self.girth*(.59-.33*t),self.girth*.284,self.girth*.078),
                        6,[self.bark]*2,max(.074,self.girth*1.35))
            for j in range(4):
                u=.33+.19*j
                at=mix(start,ankle,u*2) if u<.5 else mix(ankle,tip,(u-.5)*2)
                sign=1 if (i+j)%2==0 else -1
                side=az+sign*r.uniform(.48,1.52)
                ext=(.45+.19*(j%3))*r.uniform(.76,1.26)
                twig=add(at,(cos(side)*ext,r.uniform(.36,1.04),sin(side)*ext))
                self.limb(at,twig,self.girth*r.uniform(.13,.185))
                direction=unit(sub(twig,at))
                for k in range(self.density):
                    l=(k+.5)/self.density
                    q=mix(at,twig,.45+.6*l)
                    q=add(q,mul((sin(side),0,-cos(side)),r.uniform(-.21,.21)))
                    tone=self.palette+r.randrange(3)
                    if tone<3 and r.random()<.24:tone+=3
                    self.leafbank(q,direction,side+(k%2-.5)*.8,r,tone)
                for k in range(1):
                    self.leafbank(twig,(0,1,0),side+pi*k,r,self.palette+r.randrange(3))
                # Young leaf growth fills the inner gap to the leader, not the
                # pavement at the end of the branch. Keep low lateral shoots open.
                if i>=2 and j>=1:
                    tucked=add(mix(at,twig,.69),(0,r.uniform(.22,.39),0))
                    self.leafbank(tucked,direction,side+1.23,r,self.palette+r.randrange(3))
                    self.leafbank(tucked,direction,side-1.42,r,self.palette+r.randrange(3))
        # The cusp has its own upright shoots rather than a flat hairline.
        for j in range(13):
            aa=self.rot+GOLDEN*j
            loc=mix(self.spine[-2],self.spine[-1],r.uniform(.02,.96))
            self.leafbank(loc,(cos(aa),0,sin(aa)),aa,r,self.palette+r.randrange(3))
        for i in range(19):
            a=GOLDEN*i+r.random()*1.1
            q=r.uniform(.50,min(3.92,self.width+1))
            self.g.scatter(terrain,self.x+cos(a)*q,self.z+sin(a)*q,r.uniform(.53,.98),14+i%2,r)


# Broad sweeps with unmown deeper areas, not random uniform global scattering.
# (centre x/z, extents x/z, rotation). The audited grass mask still wins.
BEDS=(
    (432,62,7.0,2.8,.12), (450,66,8.6,3.25,.27),
    (465,73,9.3,2.55,.24),(479,71,7.4,2.9,.26),
    (490,62,8.1,3.5,.16),(489,82,9.9,3.0,.22),
    (508.9,84.8,11.1,2.83,.24),(503.2,68.4,6.6,3.45,.1),
    (524,82,4.0,7.24,-.05),(549,91,9.1,4.2,.27),
    (549,71.5,6.3,3.3,.55),(563,94.2,7.4,4.7,.25),
    (575,83,7.9,3.19,.47),(592,93,9.4,3.76,.36),
    (586,104,8.8,3.24,.19), (601,109,6.9,4.14,.36)
)


def groundcover(t,put):
    r=Random(139124)
    counts=Counter()
    for i,(x,z,a,b,ang) in enumerate(BEDS):
        cs,sn=cos(ang),sin(ang)
        density=round(a*b*2.7)
        for k in range(density):
            angle=k*GOLDEN
            d=sqrt((k+.03)/density)*r.uniform(.79,1.04)
            u,v=a*cos(angle)*d,b*sin(angle)*d
            xx,zz=x+u*cs-v*sn,z+u*sn+v*cs
            # Clear edge beside paths and benches, especially the central junction.
            if not lawn(t,xx,zz,1.18) or any(hypot(xx-q,zz-s)<1.9 for q,s in t.benches):
                continue
            if any(hypot(xx-q,zz-s)<.66 for q,s in t.trees):
                continue
            y=t.height(xx,zz)+.08
            m=put(xx,zz)
            if k%17==1 and d<.86:
                for j in range(12):
                    th=angle+GOLDEN*j
                    p=(xx+cos(th)*.037,y+.068+(.025*j),zz+sin(th)*.037)
                    m.spray(p,(cos(th)*.72,r.uniform(.65,1.05),sin(th)*.72),
                            r.uniform(.302,.482),r.uniform(.399,.689),(0 if i%2 else 3)+j%3,r,
                            base_mode=22,top_mode=106)
                counts['shrubs']+=1
            else:
                h=r.uniform(.235,.462) if k%7 else r.uniform(.37,.658)
                for j in range(3 if h>.43 else 2):
                    th=angle+j*pi*.61
                    m.spray((xx,y,zz),(cos(th)*.32,.97,sin(th)*.32),r.uniform(.287,.584),h,
                            12 if k%7>1 else 13,r,base_mode=8,top_mode=84)
                counts['grass']+=1
            if k%6==0:m.scatter(t,xx,zz,r.uniform(.39,1.13),14+k%2,r)
    return counts


def bake():
    t=Tile()
    tiles=defaultdict(Grove)
    def put(x,z):return tiles[floor(x/32),floor(z/32)]
    points=[p for p in t.trees if allowed(t,*p)]
    kinds=Counter()
    for x,z in points:
        o=Tree(t,put(x,z),x,z)
        o.mesh(t);kinds[o.kind]+=1
    counts=groundcover(t,put)
    with (RES/'ParkGrove.bytes').open('wb') as archive, gzip.GzipFile(filename='',mode='wb',fileobj=archive,mtime=0) as f:
        f.write(b'ZG01');f.write(I.pack(len(points)))
        for p in points:f.write(Struct('<ff').pack(*p))
        f.write(I.pack(len(tiles)))
        for (u,v),m in sorted(tiles.items()):
            assert len(m.vertices)<60000
            f.write(Struct('<ii').pack(u,v));f.write(m.bytes(u,v))
    print('Tree silhouettes',dict(kinds),'drifts',dict(counts))
    nv=sum(len(m.vertices) for m in tiles.values())
    nt=sum(len(m.indices)//3 for m in tiles.values())
    print(len(points),'trees;',len(tiles),'cells;',nv,'verts;',nt,'triangles;',int((RES/'ParkGrove.bytes').stat().st_size/1024),'KiB')

if __name__=='__main__':bake()
