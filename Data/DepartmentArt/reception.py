"""Blender furniture authored in the existing department room's local metre frame."""
from argparse import ArgumentParser
from math import cos,sin,pi
from pathlib import Path
import sys
import bpy
from mathutils import Matrix

sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'CornerKit'))
from kit import Part,RESOURCES,export,material,METAL,PAINT
WOOD=10
X,Z=-9.6,7.72
BODY=(0x48665b,METAL,0)
INK=(0x303d38,METAL,0)
BRASS=(0xb89453,METAL,.12)
LEAF=(0x638271,METAL,0)
OAK=(0xa47950,WOOD,0)
OCHRE=(0xbe8951,WOOD,0)
OAT=(0xd3c5a6,0,0)
SLATE=(0x455b52,0,0)
TERRACOTTA=(0xae684a,0,0)
WHITE=(0xe5dac2,0,.17)

def ring(w,d,r):
    n=5
    return tuple((sx*(w/2-r)+cos(pi*(j+i/n)/2)*r,
                  sz*(d/2-r)+sin(pi*(j+i/n)/2)*r)
                 for j,(sx,sz) in enumerate(((1,1),(-1,1),(-1,-1),(1,-1)))
                 for i in range(n+1))

def rounded(b,x,z,levels,tints):
    """Convex horizontal profiles, one material per bevel."""
    layers=[tuple((x+a,z+c,y) for a,c in ring(w,d,r)) for y,w,d,r in levels]
    b.face(tints[0],*reversed(layers[0]))
    for k,(a,c) in enumerate(zip(layers,layers[1:])):
        for j in range(len(a)):
            b.face(tints[k],a[j-1],a[j],c[j],c[j-1])
    b.face(tints[-1],*layers[-1])

def signage(font,ink,name,body,size,pos,ex=(1,0,0),ey=(0,1,0)):
    # Text tri-mesh, not a second renderer / sprite. Geometry follows its plate.
    q=bpy.data.curves.new(name,'FONT')
    q.body=body;q.font=font;q.size=size;q.align_x='CENTER';q.align_y='CENTER'
    q.resolution_u=2;q.render_resolution_u=2
    nx=(ex[1]*ey[2]-ex[2]*ey[1],ex[2]*ey[0]-ex[0]*ey[2],ex[0]*ey[1]-ex[1]*ey[0])
    matrix=Matrix(tuple(tuple(row) for row in zip(ex,ey,nx,pos))+((0,0,0,1),))
    o=bpy.data.objects.new(name,q);bpy.context.scene.collection.objects.link(o)
    mesh=bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    bpy.data.objects.remove(o,do_unlink=True)
    for v in mesh.vertices:v.co=matrix@v.co
    mesh.materials.append(material(ink));mesh.update()
    o=bpy.data.objects.new(name,mesh);bpy.context.scene.collection.objects.link(o)
    return o

def furniture(font):
    b=Part('Information | bent-metal kiosk', (X,Z))
    rounded(b,0,0,[(.004,3.55,1.08,.14),(.079,3.55,1.08,.14),(.114,3.94,1.254,.147),
                     (.146,4.06,1.314,.168),(.192,4.06,1.314,.168)],
            [INK,INK,BRASS,INK,BODY])
    rounded(b,0,0,[(.18,3.985,1.271,.173),(.829,3.985,1.271,.173),(.88,4.065,1.325,.168),
                     (.896,4.101,1.361,.169),(.958,4.101,1.373,.171),(.992,4.066,1.335,.156)],
            [BODY,BODY,BRASS,INK,OAK,OAT])
    # Wide enamel panels separated by true slots, not a texture stamped across.
    for side in (-1,1):
        for x,w in [(-1.26,.962),(-.176,1.12),(1.02,1.167)]:
            p=side*.642
            ink=LEAF if x<0 else INK
            b.box(ink,x-w/2,x+w/2,p-.014,p+.014,.245,.759)
            b.box(BRASS,x-w/2+.033,x+w/2-.033,p-.017,p+.017,.748,.764)
        # Recessed desk strip is visibly amber; doesn't cast a point light.
        b.box((0xf8c678,0,.99),-1.771,1.771,side*.661-.014,side*.661+.014,.848,.862)
    # Worktop compartments: a real shallow framed writing tray, visible
    # paper folios and a laminated display. No objects crossing an edge.
    rounded(b,-.975,.01,[(.992,1.43,.97,.072),(1.017,1.43,.97,.072),
                         (1.037,1.40,.942,.062)],[OAT,BRASS,SLATE])
    for j,(x,z,w,d,y,k) in enumerate([(-1.15,.095,.64,.608,1.061,WHITE),
                                   (-1.453,-.302,.316,.172,1.059,TERRACOTTA),
                                   (-.829,-.318,.31,.14,1.059,WHITE),
                                   (-.593,.283,.277,.188,1.059,OAK)]):
        rounded(b,x,z,[(y-.023,w,d,.019),(y,w,d,.019)],[k,k])
        if j==0:
            b.box(TERRACOTTA,x-w/2+.047,x+w/2-.045,z-.198,z-.174,y,y+.003)
            for k in range(3):
                depth=z-.102+k*.097
                b.box(SLATE,x-w/2+.076,x+w*.24-k*.052,depth,depth+.025,y,y+.003)
    # Small cast metal task lamp and booklet rack on the already blocked desk.
    b.lathe(BRASS,.023,.386,((.991,.117),(1.026,.117),(1.044,.088)),12)
    b.lathe(INK,.023,.386,((1.021,.031),(1.507,.028),(1.519,.024)),8)
    b.profile(BRASS,-.05,.222,((.31,1.486),(.43,1.486),(.425,1.526),(.316,1.526)))
    b.box((0xffdc9e,0,1.12),-.028,.204,.325,.418,1.477,1.49)
    b.box(OCHRE,.03,.458,-.49,-.25,.991,1.041)
    for i,(h,t) in enumerate(((1.19,LEAF),(1.271,TERRACOTTA),(1.237,OCHRE))):
        x=.067+i*.132
        b.box(t,x,x+.101,-.46,-.303,1.035,h)
        b.box(WHITE,x+.01,x+.09,-.462,-.454,h-.067,h-.046)

    # Real chamfer + two halves of the analog direction board.
    rounded(b,1.189,.028,[(.988,1.53,1.064,.103),(1.021,1.53,1.064,.103),
                           (1.05,1.496,1.03,.095),(1.066,1.455,.99,.086)],
            [INK,BRASS,OAT,INK])
    b.box((0x758277,0,0),.613,1.76,-.418,.454,1.066,1.08)
    for sx,lo,h in [(.667,.808,1.183),(.887,1.10,1.156),(1.332,1.724,1.172)]:
        b.box(OAT,sx,lo,-.015,.335,1.08,h)
    for i in range(7):
        x=1.135+.029*i
        b.box(BRASS,x,x+.03,.053,.296,1.082,1.089+.012*i)
    b.box(TERRACOTTA,.658,1.73,-.074,-.039,1.08,1.084)
    for x in (.574,1.804):
        for z in (-.442,.477):
            b.lathe(BRASS,x,z,((1.046,.018),(1.066,.018),(1.068,.011)),6)

    # Warm destination sign, canted enough to read from the gameplay lens.
    b.profile(INK,-.673,.57,((.29,1.095),(.507,1.095),(.48,1.433),(.436,1.473)))
    b.profile(BRASS,-.662,.559,((.285,1.098),(.315,1.098),(.45,1.466),(.433,1.468)))
    # Front and reverse viewpoints both see a useful label.
    pieces=[b.finish()]
    pieces.append(signage(font,WHITE,'Directory | floor index','INFORMACE',.173,(X-.044,Z+.354,1.284),
                          (1,0,0),(0,.369,.929)))
    pieces.append(signage(font,WHITE,'Directory | north-facing band','INFORMACE',.198,(X,Z+.612,1.0),(-1,0,0),(0,-1,0)))
    pieces.append(signage(font,INK,'Directory | ramp label','PLÁN DOMU',.164,(X+1.182,Z-.246,1.084)))
    # Top-readable contrast patch on the public-facing side of the existing
    # plinth. It is not a UI prompt and has no interaction or new collision.
    return pieces

def direction(font):
    # The existing entry ridge is elsewhere (z=RoomThroat). All marks begin
    # on the flat deck, never bridge the threshold or stair aperture.
    b=Part('Information | entry floor inlay')
    rounded(b,X,5.31,[(.008,2.77,.819,.087),(.023,2.77,.819,.087)],[OAK,BRASS])
    rounded(b,X,5.31,[(.023,2.704,.75,.062),(.036,2.704,.75,.062)],[INK,LEAF])
    for u in (-1.20,1.20):
        b.face(BRASS,(X+u-.026,5.034,.037),(X+u+.028,5.034,.037),
                     (X+u+.028,5.587,.037),(X+u-.026,5.587,.037))
    q=signage(font,WHITE,'Floor | information queue','INFORMACE',.346,(X,5.31,.039),(-1,0,0),(0,-1,0))
    return [b.finish(),q]

def main():
    parser=ArgumentParser()
    parser.add_argument('--blend',type=Path)
    args=parser.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
    bpy.ops.wm.read_factory_settings(use_empty=True)
    font=bpy.data.fonts.load(str(RESOURCES/'Dispecink'/'BarlowCondensed_700Bold.ttf'),check_existing=True)
    pieces=furniture(font)+direction(font)
    export('DepartmentReception',pieces)
    if args.blend:
        args.blend.parent.mkdir(parents=True,exist_ok=True)
        bpy.ops.wm.save_as_mainfile(filepath=str(args.blend.resolve()),compress=True)

if __name__=='__main__':main()
