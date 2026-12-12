"""Blender-authored infill at Pod Kaštany; all dimensions in the existing Zlín frame."""
from argparse import ArgumentParser
from pathlib import Path
from math import hypot, sin, cos, pi, tau
import sys
import random

sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'CornerKit'))
sys.path.insert(0,str(Path(__file__).resolve().parent))
from kit import RESOURCES, Part, export, rgb, ROAD, STONE, ROOF, METAL, PAINT
from crossings import paving
from struct import Struct

WOOD, GRASS = 10, 9
ORIGIN, AXIS = (589,136), (.965,.26)
PAVILION=1419589455

class Centre:
    def __init__(self):
        # Consume the exact asset used in the client: no Blender-specific
        # projection or relative elevation datum to maintain.
        with (RESOURCES/'Centre.bytes').open('rb') as f:
            def read(pattern):
                s=Struct('<'+pattern)
                return s.unpack(f.read(s.size))
            def points():
                return list(Struct('<ff').iter_unpack(f.read(8*read('i')[0])))
            magic,self.x0,self.z0,x1,z1=read('4s4i')
            assert magic==b'ZL01'
            w,h=(x1-self.x0)//4+1,(z1-self.z0)//4+1
            self.grid=[read(str(w)+'f') for _ in range(h)]
            self.parcels=[]
            for _ in range(read('i')[0]):
                key,top,stories=read('ifi')
                self.parcels.append((key,top,stories,points(),points()))
            self.ground=[points() for _ in range(4)]
            self.curbs=points();self.trees=points();self.benches=points()
            self.offset=read('ii');self.size=read('ii');self.chart=f.read()
            assert len(self.chart)==self.size[0]*self.size[1]

    def grade(self,x,z):
        u,v=(x-self.x0)/4,(z-self.z0)/4
        i,j=int(u),int(v)
        u-=i;v-=j
        a,b=self.grid[j][i+1],self.grid[j+1][i]
        return (self.grid[j][i]*(1-u-v)+a*u+b*v if u+v<=1 else
                self.grid[j+1][i+1]*(u+v-1)+a*(1-v)+b*(1-u))

    def surface(self,x,z):
        return self.chart[int((x-self.offset[0])*2)+self.size[0]*int((z-self.offset[1])*2)]

def drape(b,site):
    b.points={(x,z,y+site.grade(x,z)):i for (x,z,y),i in b.points.items()}
    return b.finish()

def canopy(site):
    b=Part('Market | welded eaves and timber lining',ORIGIN,AXIS)
    steel=(0x536064,METAL,0); edge=(0x919592,METAL,0); zinc=(0xa6a489,METAL,0)
    # The roof stays inside the same 26 × 2.16 m shelter rectangle. The
    # lower and upper folds are actual geometry, not an arbitrary normal map.
    b.profile(steel,-13,13,((-1.08,2.966),(-1.026,2.918),(-.935,2.918),
                            (-.935,3.126),(-.981,3.173),(-1.05,3.173),(-1.08,3.145)))
    b.profile(steel,-13,13,((.884,2.916),(.994,2.916),(1.08,2.971),
                            (1.08,3.15),(1.025,3.204),(.92,3.204),(.884,3.173)))
    b.profile(edge,-13,13,((-1.079,3.133),(-1.035,3.136),(-1.025,3.166),(-1.063,3.159)))
    b.profile(edge,-13,13,((1.02,3.153),(1.079,3.143),(1.079,3.164),(1.02,3.192)))
    # Flat, low roof, gently draining toward the streetward gutter.
    b.profile((0x686b5c,ROOF,0),-12.965,12.965,((-.945,2.987),(.919,3.059),(.919,3.162),(-.945,3.091)))
    for x,s in [(-12.98,1),(12.98,-1)]:
        lo,hi=sorted((x,x+s*.083))
        b.box(edge,lo,hi,-1.03,1.04,2.949,3.156)
        b.box(steel,lo,hi,-.976,.956,2.903,2.952)
    for k in range(112):
        x=-12.855+k*.23
        tint=(0xaa855d,0xaf8b61,0xaf926d,0x927759,0x9c7d56)[(k*7+k//19)%5]
        if k%11!=3:
            b.profile((tint,WOOD,0),x,x+.18,
                      ((-.934,2.982),(.816,3.049),(.851,3.102),(-.934,3.035)))
    # Tension/support plate on the two existing posts, no new collision.
    for x in (-12.75,12.75):
        b.box(steel,x-.103,x+.103,.58,.81,2.875,3.117)
        for u in (-.062,.062):
            b.lathe(zinc,x+u,.737,((3.155,.015),(3.166,.021),(3.183,.02)),6)
    b.box((0x374443,METAL,0),-12.71,12.71,-.684,-.569,2.889,3.001)
    for k in range(8):
        x=-11.76+k*3.23
        b.box((0xdebc88,0,.88),x-.62,x+.62,-.651,-.60,2.881,2.895)
    # Segmented standing joints and patchy sedum (not a bright green plane).
    for k in range(13):
        x=-12.69+k*2.07
        b.box(zinc,x,x+.019,-.909,.913,3.085,3.18)
    rng=random.Random(75)
    for k in range(128):
        x=rng.uniform(-12.48,12.48);y=rng.uniform(-.524,.739)
        w=rng.uniform(.09,.31);l=rng.uniform(.28,.64)
        h=3.128+.069*y+rng.uniform(.016,.047)
        ring=[(x+l*cos(i*tau/5),y+w*sin(i*tau/5),h)for i in range(5)]
        b.face((rng.choice((0x626f53,0x77815c,0x828869,0x596956,0x6a764f)),GRASS,0),*ring)
    # Dark enamel destination plates with raised, Czech-capable letters.
    # Reuse the bundled Barlow font. This applies to the actual in-game mesh
    # and fades together with the canopy, not an always-visible floating label.
    for pos in (-8.26,8.26):
        b.box((0x263e49,METAL,0),pos-1.42,pos+1.42,-1.074,-1.017,2.911,3.124)
        b.box((0xc6a555,PAINT,0),pos-1.395,pos+1.395,-1.076,-1.074,2.922,2.935)
    frame=b
    import bpy
    from mathutils import Matrix
    from kit import material
    font=bpy.data.fonts.load(str(RESOURCES/'Dispecink'/'BarlowCondensed_700Bold.ttf'),check_existing=True)
    plates=[]
    for pos in (-8.26,8.26):
        curve=bpy.data.curves.new('Náměstí Míru','FONT')
        curve.body='NÁMĚSTÍ MÍRU';curve.font=font;curve.size=.198
        curve.align_x='CENTER';curve.align_y='CENTER';curve.resolution_u=3;curve.render_resolution_u=3
        origin=frame.at(pos,-1.078,3.028)
        basis=Matrix(((frame.c,0,frame.s,origin[0]),(frame.s,0,-frame.c,origin[1]),
                      (0,1,0,origin[2]),(0,0,0,1)))
        obj=bpy.data.objects.new('Market | enamel lettering',curve)
        bpy.context.scene.collection.objects.link(obj)
        mesh=bpy.data.meshes.new_from_object(obj.evaluated_get(bpy.context.evaluated_depsgraph_get()))
        bpy.data.objects.remove(obj,do_unlink=True)
        for v in mesh.vertices:
            q=basis@v.co;v.co=(q.x,q.y,q.z+site.grade(q.x,q.y))
        mesh.materials.append(material((0xe9dfc5,0,.19)))
        mesh.update()
        obj=bpy.data.objects.new('Market | raised destination letters',mesh)
        bpy.context.scene.collection.objects.link(obj)
        plates.append(obj)
    return [drape(b,site),*plates]

def walks(site):
    modules=[]
    for name,o,d,end,edges in [
        ('Platform',ORIGIN,AXIS,13.2,(-6.58,1.97)),
        ('Toward the square',(587.6,143.6),(1,.278),13.56,(-1.08,1.06)),
        ('Toward the market',(552,136.31),(1,.301),17.1,(-1.19,1.06))]:
        b=Part('Market | '+name)
        frame=Part(name, o,d)
        rng=random.Random(100+len(modules))
        def top(ink,x0,x1,y0,y1,low,high=None):
            h=low if high is None else high
            corners=[frame.at(x,y,k)for x,y,k in ((x0,y0,low),(x1,y0,low),(x1,y1,h),(x0,y1,h))]
            if any(site.surface(x,z) in (80,137) for x,z,_ in corners):
                raise ValueError(f'{name} artwork touches a wall or live road: {corners}')
            paving(site,b,ink,corners)
        lo,hi=edges
        top((0x555759,STONE,0),-end,end,lo,hi,.108)
        columns=int(2*end/.885);rows=int((hi-lo)/.52)
        chips=(0xb6aea1,0xaea698,0xa7a39c,0xb7b2aa,0xa9a096,0xc0b7ad)
        for j in range(rows):
            y=(hi-lo)/rows
            nodes=sorted((-end,end,*(-end+2*end*(i+(j%2)*.5)/columns for i in range(1,columns))))
            for x0,x1 in zip(nodes,nodes[1:]):
                top((rng.choice(chips),STONE,0),x0+.012,x1-.012,lo+j*y+.009,lo+(j+1)*y-.009,
                    .121+rng.random()*.003)
        if name=='Platform':
            # Real drain slot/grille geometry ensures the edge also reads
            # from an oblique street camera: no high curb collision.
            for j in range(16):
                x=-12.95+j*1.63
                top((0x535550,METAL,0),x,x+1.55,lo+.073,lo+.232,.128)
                for k in range(13):
                    a=x+.03+k*.115
                    top((0x929186,METAL,0),a,a+.066,lo+.08,lo+.227,.134)
            for k in range(29):
                x=-12.75+k*.9
                top((0xaa8860,STONE,0),x,x+.865,lo+.322,lo+.737,.137)
                for j in (0,1,2):
                    y=lo+.393+j*.107
                    top((0xb69b72,STONE,0),x+.041,x+.822,y,y+.034,.148)
        modules.append(b.finish())
    # Across the joint where the two paths meet, and two passages from
    # the platform into the market. Leave the hedge strips intact.
    b=Part('Market | aligned walk connections')
    market=Part('A',(552,136.31),(1,.301))
    square=Part('B',(587.6,143.6),(1,.278))
    platform=Part('C',ORIGIN,AXIS)
    from kit import mix
    def inlay(edge0,edge1,n,columns=4):
        for i in range(n):
            for j in range(columns):
                points=[]
                for u,v in ((i/n,j/columns),((i+1)/n,j/columns),
                            ((i+1)/n,(j+1)/columns),(i/n,(j+1)/columns)):
                    a=mix(*edge0,v);c=mix(*edge1,v)
                    x,z,_=mix(a,c,u)
                    if site.surface(x,z) in (137,80):
                        raise ValueError(f'path connection over obstacle {x:.2f} {z:.2f}')
                    points.append((x,z,.121))
                paving(site,b,((0xb4ada1,0xaaa79c,0xa9a197,0xc0baac)[(i+j*3)%4],STONE,0),points)
    inlay([market.at(17.1,v,0)for v in (-1.19,1.06)],
          [square.at(-13.56,v,0)for v in (-1.08,1.06)],7)
    for x in (-7.92,7.92):
        inlay([platform.at(x+v,1.97,0)for v in (-.98,.98)],
              [platform.at(x+v,6.42,0)for v in (-.98,.98)],6,4)
    modules.append(b.finish())
    return modules

def roof(site):
    _,top,_,ring,tris=next(p for p in site.parcels if p[0]==PAVILION)
    high=max(site.grade(x,z)for x,z in ring)
    top=max(top,high+2.55)  # TownBuildings.TownParcel exactly
    o=(sum(x for x,z in ring)/len(ring),sum(z for x,z in ring)/len(ring))
    b=Part('Market | weathered green roof')
    def at(p,h,f=1):
        return (*(a*f+w*(1-f)for a,w in zip(p,o)),top+h)
    # CCW roof panel and inward-folded coping, all within the solid parcel.
    r=list(reversed(ring))
    for a,c in zip(r,r[1:]+r[:1]):
        for d,e,h,j,ink in [(.999,.988,.06,.179,(0x92938a,METAL,0)),
                            (.988,.954,.179,.172,(0xa5a397,METAL,0)),
                            (.954,.943,.172,.074,(0x777e70,METAL,0)),
                            (.943,.882,.074,.073,(0xaca38e,STONE,0))]:
            b.face(ink,at(a,h,d),at(c,h,d),at(c,j,e),at(a,j,e))
    b.face((0x67684f,ROOF,0),*(at(p,.084,.886)for p in r))
    b.face((0x74805b,GRASS,0),*(at(p,.110,.861)for p in r))
    rng=random.Random(341)
    # Porous sediment/vegetation islands with low geometric break-up. Factor
    # the long footprint, not axis-aligned stripes through the roof edge.
    for k in range(260):
        edge=r[k%len(r)]
        q=r[(k+1)%len(r)]
        mix=rng.random()
        src=(edge[0]*mix+q[0]*(1-mix),edge[1]*mix+q[1]*(1-mix))
        x,z,h=at(src,rng.uniform(.116,.175),rng.uniform(.13,.74))
        a,l=rng.uniform(.2,.52),rng.uniform(.09,.25)
        b.face((rng.choice((0x809068,0x8e9265,0x6b7959,0x666d4e,0x857550)),GRASS,0),
               *((x+a*cos(i*tau/5),z+l*sin(i*tau/5),h)for i in range(5)))
    return b.finish()

def main():
    import bpy
    p=ArgumentParser()
    p.add_argument('--blend',type=Path)
    p.add_argument('--preview',type=Path)
    p.add_argument('--no-export',action='store_true')
    args=p.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
    bpy.ops.wm.read_factory_settings(use_empty=True)
    site=Centre()
    assets={'MarketCanopy':canopy(site),'MarketWalk':walks(site),'MarketRoofs':[roof(site)]}
    if not args.no_export:
        for name,models in assets.items():export(name,models)
    if args.blend:
        args.blend.parent.mkdir(parents=True,exist_ok=True)
        bpy.ops.wm.save_as_mainfile(filepath=str(args.blend.resolve()),compress=True)
    if args.preview:
        from market_preview import render
        render(site,[p for meshes in assets.values()for p in meshes],args.preview)

if __name__=='__main__':main()
