"""Generate local, review-only vegetation; no surveyed positions or Unity mutations."""
from argparse import ArgumentParser
import gzip
import hashlib
import json
from math import cos, hypot, pi, sin, sqrt
from pathlib import Path
from random import Random
from struct import Struct
import sys

from atlas import bake as bake_atlas

HERE=Path(__file__).resolve().parent
RESOURCES=HERE.parents[1]/'District/Assets/Resources'
sys.path.insert(0,str(HERE.parent/'ParkArt'))
from bake import Grove, UV, UP, GOLDEN, add, sub, mul, mix, cross, dot, unit

HEADER=Struct('<4sH')
MESH=Struct('<2i')
INDICES=Struct('<3H')
# Exact existing Park vertex record: xyz at 512 units/m, normal snorm8,
# UV unorm16, RGB paint tint + alpha branch/wind mode. No world anchoring.
LOD=('near','mid')
R=pi/180
O=(0.,0.,0.)
SEASONS={'léto':(1.0,1.0,1.0),'září':(1.06,1.0,.91),'podzim':(1.13,.91,.77)}

# Archetypes, not named trees newly present on the Zlín survey. Trees and
# shrubs use the same material and both asset LODs have the exact same root.
PLANS={
    'alejova-lipa': ('tree','Upright lime',831,(.87,1.12),25,'Vzdušné svislé větvení. Do aleje jen za průchozím profilem.'),
    'parkovy-dub': ('tree','Spreading oak',610,(.94,1.14),28,'Těžká ramena a mezery mezi patry. Do volného parku, mimo obrubník.'),
    'krajova-briza': ('tree','Multi-stem birch',314,(.83,1.17),25,'Světlé tenké kmeny. Přechod mezi lesem a loukou.'),
    'volny-ker': ('shrub','Informal leaf shrub',323,(.80,1.17),12,'Nepravidelný opadavý objem; za pěším profilem.'),
    'kvetouci-ker': ('shrub','Scattered blossom shrub',694,(.84,1.15),13,'Pár trsů drobných květů, ne souvislá bílá vrstva.'),
    'nizka-obruba': ('shrub','Low border shrub',914,(.83,1.17),12,'Nízké podélné patro, ne překážka před výlohou ani u dveří.'),
    'kratky-trs': ('understory','Short verge fescue',542,(.72,1.21),7,'Několik jemných trsů, ne stejnoměrný koberec.'),
    'kulaty-podrost': ('understory','Round-leaved ground cover',209,(.72,1.24),7,'Nízký podrost do polostínu, nikoli doprostřed stávající pěšiny.'),
    'lesni-kaprad': ('understory','Low woodland fern',972,(.73,1.17),8,'Několik různě dlouhých složených listů u lesní hrany.'),
    'dub-koreny': ('root','Oak root flare add-on',77,(.94,1.14),18,'Volitelná pata parkového dubu na stejném otočení a měřítku. Jen v půdě na trávníku.'),
}
BARK_COLUMNS=(.0,1/3,2/3)


def yaw(a,y=0.):
    return cos(a),y,sin(a)


def along(p,t):
    f=max(0,min(len(p)-1.000001,t*(len(p)-1)))
    i=int(f)
    return mix(p[i],p[i+1],f-i)


def tonal(i,k):
    return tuple(max(0,min(255,round(x*k))) for x in i)


class Plot(Grove):
    def twig(self,path,radii,sides,column,ink,tint=1.,caps=True):
        # UV bark columns correspond to the one shared FloraBark; avoid the
        # neighbouring subtype at the physical seam. V wraps vertically.
        first=len(self.vertices)
        self.tube(path,radii,sides,[tonal(ink,tint*(.94+.06*j/max(1,len(path)-2))) for j in range(len(path)-1)],1.)
        for k in range(first,len(self.vertices)):
            p=self.vertices[k]
            self.vertices[k]=(*p[:6],BARK_COLUMNS[column]+(.007+.986*p[6])/3,p[7],*p[8:])
        if not caps:
            return
        for invert,at,axis,r in ((-1,path[0],sub(path[1],path[0]),radii[0]),(1,path[-1],sub(path[-1],path[-2]),radii[-1])):
            axis=unit(axis)
            u=unit(cross(axis,(.91,.03,-.33)));v=unit(cross(u,axis))
            n=mul(axis,invert)
            for i in range(sides):
                t=2*pi*i/sides
                q=2*pi*(i+1)/sides
                a,b=(add(at,mul(add(mul(u,cos(f)),mul(v,sin(f))),r)) for f in (t,q))
                if dot(n,cross(sub(a,at),sub(b,at)))<0:a,b=b,a
                start=len(self.vertices)
                s=.166+BARK_COLUMNS[column]
                self.vertices.extend((*x,*n,s,t,*tonal(ink,tint*.87),0) for x,t in ((at,.02),(a,.09),(b,.06)))
                self.indices.extend((start,start+1,start+2))

    def leaves(self,spec,near,boost=1.):
        p,axis,width,length,slot,seed,tint=spec
        start=len(self.vertices)
        self.spray(p,axis,width*boost,length*(1 if near else 1.07),slot,Random(seed),
                   bend=.093 if near else .076,base_mode=106,top_mode=230)
        for k in range(start,len(self.vertices)):
            v=self.vertices[k]
            self.vertices[k]=(*v[:8],*tonal(v[8:11],tint),v[11])

    def encoded(self):
        # 2 mm quantization for branch/tip silhouettes. Remove individual
        # degenerate faces *after quantization*, and strip unreferenced vertices.
        by_record={};records=[];remap=[]
        for x,y,z,nx,ny,nz,u,v,r,g,b,a in self.vertices:
            record=UV.pack(*(round(t*512) for t in (x,y,z)),*(round(t*127) for t in (nx,ny,nz)),
                           round(u*65535),round((v%1 if a==0 else v)*65535),r,g,b,a)
            idx=by_record.setdefault(record,len(records))
            if idx==len(records):records.append(record)
            remap.append(idx)
        pts=[UV.unpack(k)[:3] for k in records]
        tri=[]
        for ix in range(0,len(self.indices),3):
            a,b,c=[remap[i] for i in self.indices[ix:ix+3]]
            if any(cross(sub(pts[b],pts[a]),sub(pts[c],pts[a]))):tri.append((a,b,c))
        used=sorted({i for face in tri for i in face})
        assert len(used)<65536
        layout={i:j for j,i in enumerate(used)}
        raw=MESH.pack(len(used),3*len(tri))+b''.join(records[i] for i in used)+b''.join(
            INDICES.pack(*(layout[i] for i in f)) for f in tri)
        points=[pts[i] for i in used]
        box=[[round(fn(p[d] for p in points)/512,4) for d in range(3)] for fn in (min,max)]
        alpha=sum(UV.unpack(records[i])[-1]>0 for i in used)
        return raw,{'vertices':len(used),'triangles':len(tri),'bounds':box,'foliage_vertices':alpha}


def stalk(p,q,bend,t=.53):
    middle=mix(p,q,t)
    return (p,add(middle,bend),q)


def taper(r,count,curve=1.26):
    return tuple(r*(.10+.90*(1-i/(count-1))**curve) for i in range(count))


# The few fixed takeoff points and asymmetric limbs below determine the
# silhouettes. Small seeded differences only within each shoot, not crown blobs.
LIME=(
    (-94,.34,.82,.62, .087),(47,.38,.98,.69,-.135),(152,.44,.89,.73,.11),
    (-35,.51,.88,.79,.092),(91,.54,.73,.80,-.08),(-146,.57,.79,.87,.10),
    (12,.61,.88,.89,.09),(169,.675,.57,.93,-.175),(-71,.72,.56,.95,.08),
    (108,.79,.39,.99,-.1),(-16,.84,.34,1.007,.1),
)
OAK=(
    (-19,.23,.96,.53,.26),(122,.30,1.0,.57,-.19),(-143,.34,.87,.56,.3),
    (48,.38,.91,.68,-.11),(-84,.43,.98,.72,.16),(153,.49,.79,.76,-.22),
    (5,.55,.72,.84,-.23),(84,.58,.66,.90,.09),(-129,.63,.64,.92,.19),
    (-42,.69,.50,.96,-.13),(138,.73,.35,1.0,.17),
)


def tree(plot,name,seed,near,lime_shape=None):
    r=Random(seed)
    spec=[]
    if name=='alejova-lipa':
        h,span,tr,temp,column=8.4,1.89,.205,(204,193,170),0
        spine=[(x,h*t,z) for x,t,z in ((0,-.012,0),(.02,.08,.019),(.09,.27,.005),
                   (.15,.44,-.033),(.10,.60,-.075),(.156,.78,-.032),(.22,.91,.12),(.33,1.0,.096))]
        stem=[1.33,1.10,.85,.66,.52,.33,.182,.047]
        arms=LIME
        if lime_shape is not None:
            # One selected individual of the same species. Reuse the
            # original taper, spray atlas and near/mid branch profiles.
            # Displace from the surveyed root upward, never move the root.
            hs,ws,rs=lime_shape['proportion']
            lean_x,lean_z=lime_shape['lean']
            spine=[(x+lean_x*(max(0.,y/h)**1.57),y*hs,z+lean_z*(max(0.,y/h)**1.57))
                   for x,y,z in spine]
            h*=hs;span*=ws;tr*=rs
            changes=lime_shape.get('arms',{})
            adapted=[]
            for j,(az,st,reach,end,sag) in enumerate(LIME):
                if j==lime_shape.get('gap'):continue
                da,ds,scale,de=changes.get(j,(0.,0.,1.,0.))
                adapted.append((az+da,st+ds,reach*scale,end+de,sag))
            arms=tuple(adapted)
        spec.append((spine,stem,arms,h,span,tr,temp,column,0.0))
        pattern=(0,0,1,1,2,2,0,1)
    elif name=='parkovy-dub':
        h,span,tr,temp,column=9.7,3.8,.386,(173,165,148),1
        spine=[(x,h*t,z) for x,t,z in ((0,-.012,0),(-.012,.048,-.036),(-.079,.16,-.098),
                  (-.22,.29,-.10),(-.293,.46,.017),(-.19,.60,.122),(.034,.78,.28),(.11,.95,.34))]
        stem=[1.41,1.16,.94,.79,.67,.48,.221,.053]
        spec.append((spine,stem,OAK,h,span,tr,temp,column,0.0))
        pattern=(4,4,5,4,5,5,4,5)
    else:
        temp,column=(239,236,220),2
        for j,(sx,sz,h,w,tr,rot) in enumerate(((.055,-.05,7.23,1.54,.122,0.),
                                   (-.16,.053,6.43,1.18,.098,2.24),(.22,.156,5.63,1.13,.094,-.78))):
            direction=yaw(rot,.0)
            spine=[add((sx,h*t,sz),mul(direction,.88*t**1.54)) for t in (-.0,.09,.25,.44,.64,.83,1.)]
            spine[0]=(sx,-.09,sz)
            arms=tuple((a,st,reach,end,sag) for a,st,reach,end,sag in
                ((-101,.43,.95,.70,.31),(76,.50,.94,.76,-.21),(169,.61,.79,.83,.15),
                 (-26,.70,.69,.90,-.16),(117,.79,.55,.97,.15),(-142,.86,.38,1.0,.22)))
            spec.append((spine,(1.27,1.01,.79,.59,.35,.17,.041),arms,h,w,tr,temp,column,rot+j*.23))
        pattern=(8,8,2,8,1,2,8,8)

    big=name=='parkovy-dub';birch=name=='krajova-briza';min_leaf={'alejova-lipa':2.65,'parkovy-dub':2.62,'krajova-briza':2.35}[name]
    for trunk_index,(spine,stem,arms,h,span,tr,ink,column,rot) in enumerate(spec):
        group=list(range(len(spine))) if near else sorted({0,1,len(spine)//2-1,len(spine)//2+1,len(spine)-1})
        plot.twig([spine[j] for j in group],[tr*stem[j] for j in group],14 if near and big else 12 if near else 7,column,ink)
        for k,(az,z,reach,end,sag) in enumerate(arms):
            az=rot+az*R
            # Find the branch root by real y, not by vertebra index.
            sy=h*z
            start=next(mix(p,q,(sy-p[1])/(q[1]-p[1])) for p,q in zip(spine,spine[1:]) if p[1]<=sy<=q[1])
            rr=span*reach*r.uniform(.94,1.04)
            bend=r.uniform(-.135,.135)
            tip_y=h*end+r.uniform(-.109,.112)
            def elbow(t):
                heading=az+bend*sin(t*pi)
                y=sy+(tip_y-sy)*(.69*t+.31*t*t) - sin(t*pi)*abs(sag)*(1.56 if big else 1.13)
                return start[0]+rr*cos(heading)*t,y,start[2]+rr*sin(heading)*t
            retain=(0.,.20,.43,.66,.85,1.)
            limb=tuple(elbow(t) for t in retain)
            sub_limb=limb if near else tuple(limb[i] for i in (0,2,4,5))
            thick=tr*(.67-.043*k) if not birch else tr*(.56-.062*k)
            plot.twig(sub_limb,taper(thick,len(sub_limb)),10 if near and big else 8 if near else 5,column,ink,.91)
            banks=5 if big else 4 if not birch else 3
            for j in range(banks):
                t=.43+.515*j/(banks-1)
                p=elbow(t)
                tilt=(-1 if (j+k)%2 else 1)*r.uniform(.46,1.25)
                angle=az+tilt
                twig_span=r.uniform(.71,1.23)*(1.13 if big else .85 if birch else .99)*(1.10-j*.085)
                rise=r.uniform(.34,.63)*(1.1 if not birch else .62)
                q=add(p,mul(yaw(angle,rise-.25 if birch else rise),twig_span))
                b=mul(yaw(angle+pi/2,.27),twig_span*.18)
                twig=stalk(p,q,b)
                twig_width=thick*(.205-.023*j)
                simple=twig if near else (twig[0],twig[-1])
                plot.twig(simple,taper(twig_width,len(simple)),6 if near else 4,column,ink,.94,False)
                for l in range(8 if big else 7):
                    f=.17+.83*l/(7 if big else 6)
                    loc=along(twig,f)
                    side=-1 if l%2 else 1
                    pitch=r.uniform(-.53,.39) if birch else r.uniform(-.28,.65)
                    direction=yaw(angle+side*r.uniform(.24,1.75),pitch)
                    length=r.uniform(.61,1.13)*(1.13 if big else .79 if birch else 1.)
                    width=length*r.uniform(.68,1.19)
                    slot=pattern[(k*7+j*3+l*5+trunk_index)%len(pattern)]
                    seed0=r.getrandbits(30)
                    ink_scale=r.uniform(.83,1.06)*(1.04 if k<6 and big else 1.)
                    if near or l in (0,3,6,7) or birch and j%2==0 and l==4:
                        n0,i0=len(plot.vertices),len(plot.indices)
                        plot.leaves((loc,direction,width,length,slot,seed0,ink_scale),near,1 if near else 1.24)
                        if min(t[1] for t in plot.vertices[n0:]) < min_leaf:
                            del plot.vertices[n0:];del plot.indices[i0:]
        for j in range(22 if big else 18 if not birch else 11):
            a=j*GOLDEN+rot
            t=r.uniform(.68,1.)
            p=along(spine,t)
            axis=yaw(a,r.uniform(-.23,.86) if birch else r.uniform(.14,.83))
            length=r.uniform(.45,.94)*(1.05 if big else .80 if birch else 1.)
            slot=pattern[j%len(pattern)]
            seed0=r.getrandbits(30)
            if near or j%3!=1:
                plot.leaves((p,axis,length*.87,length,slot,seed0,.95+j%3*.045),near,1 if near else 1.12)


def shrub(plot,name,seed,near):
    r=Random(seed)
    cv={'volny-ker':(1.31,1.,.76,13),'kvetouci-ker':(.92,1.05,.82,14),'nizka-obruba':(.50,1.16,.54,14)}[name]
    h,rx,rz,n=cv
    low=name=='nizka-obruba'
    for k in range(n):
        a=k*GOLDEN+.32+r.uniform(-.3,.3)
        sx,sz=cos(a),sin(a)
        scale=r.uniform(.44,1.0)
        p=(sx*(.28 if low else .13)*rx,-.028,sz*.11*rz)
        q=(sx*scale*rx*.84,h*r.uniform(.50,.98)*(1.06 if k in (3,7) else .93),
           sz*rz*scale*.77)
        mid=stalk(p,q,(-sz*.15, -.034 if low else .07, sx*.124))
        width=r.uniform(.017,.036)*(1 if not low else .68)
        stem=mid if near else (mid[0],mid[-1])
        plot.twig(stem,taper(width,len(stem)),6 if near else 4,0,(159,152,119),.89,False)
        for j in range(7):
            t=.37+.63*(j/6)
            tip=along(mid,t)
            bend=r.uniform(.4,1.77)*(-1 if k+j<2 or j%2 else 1)
            pitch=r.uniform(-.46,.39) if low else r.uniform(-.28,.75)
            l=r.uniform(.25,.49)*(.86 if low else 1.)
            w=l*r.uniform(.84,1.42)
            tint=r.uniform(.76,1.10)
            axis=yaw(a+bend,pitch)
            slot=11 if name=='kvetouci-ker' and j in (3,5,6) and k%4!=3 else (0,0,1,2,0,1,2)[(k*5+j*3)%7]
            seed0=r.getrandbits(30)
            if near or j in (1,3,5,6):
                plot.leaves((tip,axis,w,l,slot,seed0,tint),near,1 if near else 1.15)


def cover(plot,name,seed,near):
    r=Random(seed)
    if name=='kratky-trs':
        bases=[(-.153,0,.033),(.022,.003,.021),(.145,-.013,-.089),(-.014,-.011,-.163)]
        slot=12
        for k,p in enumerate(bases):
            for j in range(3):
                a=k*GOLDEN+j*1.73
                length=(.184,.244,.146,.208)[k]*r.uniform(.83,1.16)
                axis=yaw(a,r.uniform(1.15,2.9))
                seed0=r.getrandbits(30)
                tint=r.uniform(.85,1.12)
                if near or j!=1:
                    plot.leaves((p,axis,length*.75,length,slot,seed0,tint),near,1 if near else 1.16)
    elif name=='kulaty-podrost':
        for k in range(11):
            a=k*GOLDEN+.61
            radial=.095+.062*sin(a*2)
            loc=mul(yaw(a,.16),radial)
            length=r.uniform(.167,.271)
            axis=yaw(a,r.uniform(.36,1.14))
            tint=r.uniform(.91,1.16)
            seed0=r.getrandbits(30)
            if near or k%3!=1:
                plot.leaves((loc,axis,length*.93,length,9,seed0,tint),near,1.0 if near else 1.11)
    else:
        for j,length in enumerate((.46,.59,.63,.37,.48,.61,.29,.45,.36)):
            a=j*GOLDEN+.12
            p=mul(yaw(a,0),.045)
            axis=yaw(a,(.32,.56,.72,.85,.49,.61,.31,.63,.54)[j])
            tint=r.uniform(.82,1.13)
            seed0=r.getrandbits(30)
            if near or j not in (2,6,7):
                plot.leaves((p,axis,length*.59,length,10,seed0,tint),near,1.0 if near else 1.13)



def exposed_roots(plot,key,seed,near):
    # The first ring intersects the exact oak trunk socket. Flattened
    # buried ends, not exposed spaghetti or a raised obstacle ring.
    for degrees,length,side,bend,ink in ((22,1.49,.195,.18,(173,165,148)),
                                        (161,1.30,.205,-.13,(161,150,130)),
                                        (283,1.17,.155,.091,(167,152,134))):
        theta=R*degrees
        t=(.0,.22,.47,.69,.86,1.) if near else (.0,.35,.72,1.)
        sides=10 if near else 6
        rings=[]
        for f in t:
            angle=theta+bend*sin(f*pi)
            radius=.22+(length-.22)*f
            cy=.112*(1-f)**1.43-.072*f*f
            center=(cos(angle)*radius,cy,sin(angle)*radius)
            width=.024+side*(1-f)**.82
            height=.021+side*.74*(1-f)**1.54
            normal=(-sin(angle),0,cos(angle))
            row=[]
            for j in range(sides+1):
                a=2*pi*(j%sides)/sides
                u,v=cos(a),sin(a)
                p=add(center,add(mul(normal,width*u),mul(UP,height*v)))
                n=unit(add(mul(normal,u/width),mul(UP,v/height)))
                row.append((p,n,(1/3+(.007+.986*j/sides)/3, radius*.06)))
            rings.append(row)
        for i in range(len(rings)-1):
            a,b=rings[i:i+2]
            for j in range(sides):
                v=[a[j],a[j+1],b[j+1],b[j]]
                plot.quad(*(list(z) for z in zip(*v)),tonal(ink,1-.08*i/(len(rings)-1)),(0,0,0,0))

def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def generate(directory):
    directory.mkdir(parents=True,exist_ok=True)
    bake_atlas(directory)
    mp={}
    pack=directory/'FloraLocal.bytes'
    with pack.open('wb') as archive,gzip.GzipFile(filename='',mode='wb',fileobj=archive,mtime=0) as writer:
        writer.write(HEADER.pack(b'ZV01',len(PLANS)))
        for key,(family,name,seed,scale,lod,habit) in PLANS.items():
            n=len(key)
            writer.write(bytes([n])+key.encode('ascii'))
            meshes={}
            for level in LOD:
                g=Plot()
                {'tree':tree,'shrub':shrub,'root':exposed_roots,'understory':cover}[family](g,key,seed,level=='near')
                raw,info=g.encoded()
                writer.write(Struct('<I').pack(len(raw)));writer.write(raw)
                meshes[level]=info
            print(f'{key:>18}: {meshes["near"]["triangles"]:>5} → {meshes["mid"]["triangles"]:>5} triangles')
            mp[key]={'family':family,'name':name,'seed':seed,'scale_range':scale,
                     'mid_distance_hint_metres':lod,'insertion':'X/Z at the central plant origin; y=local grade, Y up',
                     'habit':habit,'lod':meshes}
    files=['FloraLeaves.png','FloraBark.jpg','FloraLocal.bytes']
    doc={'format':'ZV01','shadow_cutoff':.42,'coordinate_convention':'Unity local X/Y(up)/Z metres',
         'season_tint_srgb':SEASONS,'assets':mp,'sha256':{k:digest(directory/k) for k in files},
         'cc0_source_sha256':{k:digest(RESOURCES/k) for k in ('ParkLeaves.png','ParkBark.jpg')}}
    (directory/'FloraLocal.json').write_text(json.dumps(doc,ensure_ascii=False,indent=2,sort_keys=True)+'\n',encoding='utf-8')


if __name__=='__main__':
    parser=ArgumentParser()
    parser.add_argument('--out',type=Path,default=HERE/'exports')
    generate(parser.parse_args().out)
