"""Original sub-metre props in the loose-furniture local coordinate frame."""
from math import cos, pi, sin
from pathlib import Path
import sys
import bpy
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'CornerKit'))
from kit import Part, export, METAL

def ink(rgb,k=METAL):return (rgb,k,0)

def chamfer(x,d,c):
    return [(-x+c,-d),(x-c,-d),(x,-d+c),(x,d-c),(x-c,d),(-x+c,d),(-x,d-c),(-x,-d+c)]

def band(p,k,z0,r0,z1,r1,palette):
    for i in range(len(r0)):
        a,b=r0[i-1],r0[i];c,d=r1[i-1],r1[i]
        p.face(ink(palette[i%len(palette)],k),(*a,z0),(*b,z0),(*d,z1),(*c,z1))

def barrel():
    p=Part('Městský koš • práškovaný olivový plech')
    n=20
    def rim(r):return [(r*cos(2*pi*i/n),r*sin(2*pi*i/n))for i in range(n)]
    def section(ya,ra,yb,rb,colors):
        band(p,METAL,ya,rim(ra),yb,rim(rb),colors)
    section(.064,.142,.112,.156,[0x303a37])
    section(.112,.156,.141,.184,[0x626e61,0x6a7665,0x647365])
    section(.141,.184,.582,.19,[0x54675b,0x586b5d,0x596c60,0x5b6d60,0x5d6e60])
    section(.582,.19,.624,.196,[0x768278,0x6f7e71])
    section(.624,.196,.644,.187,[0x39463d])
    section(.644,.187,.648,.173,[0x606f63])
    # Genuine throat with a dark inward liner, not a painted hole on a box.
    section(.648,.173,.446,.14,[0x25322b])
    p.face(ink(0x26302b,0),*[(*q,.446)for q in rim(.14)])
    for side in (-1,1):
        p.box(ink(0x67776c),side*.137-.019,side*.137+.019,-.046,.046,.618,.752)
    section(.746,.197,.765,.205,[0x536558,0x58695a])
    section(.765,.205,.790,.172,[0x6d7f72,0x718176])
    p.face(ink(0x707e72),*[(*q,.790)for q in rim(.172)])
    p.face(ink(0x33403b),*[(*q,.746)for q in reversed(rim(.197))])
    # Faded brushed fasteners and one rolled seam. No hazard graphics or brand.
    for j in range(3):
        q=Part(f'Plech koše · nýt {j}',direction=(cos(j*2.0),sin(j*2.0)))
        q.box(ink(0x8e998a),.184,.192,-.018,.018,.544,.565)
        q.finish()
    return p.finish()

def box_bin():
    p=Part('Městský koš • světle šedý kazetový')
    dark=ink(0x333e3e);rim=ink(0x697776);sheet=ink(0x88918b)
    p.box(dark,-.147,.147,-.129,.129,.072,.118)
    def step(y,a,d,c,y2,b,e,f,colors):
        band(p,METAL,y,chamfer(a,d,c),y2,chamfer(b,e,f),colors)
    step(.118,.157,.134,.025,.173,.193,.162,.024,[0x657472])
    step(.173,.193,.162,.024,.597,.205,.170,.026,[0x84918c,0x88938d,0x7d8c86])
    step(.597,.205,.170,.026,.635,.21,.172,.028,[0x5e6f69])
    # Recessed mouth on two faces; the inclined top sheds rain.
    for side in (-1,1):
        a,b=sorted([side*.165,side*.171])
        for x in (-.177,.177):p.box(sheet,x-.031,x+.031,a,b,.628,.729)
        p.box(dark,-.153,.153,*sorted([side*.106,side*.118]),.592,.744)
        p.box(rim,-.156,.156,*sorted([side*.116,side*.166]),.600,.636)
        p.box(ink(0x7f8e84),-.123,.123,*sorted([side*.163,side*.172]),.292,.449)
    for x in (-.195,.195):p.box(sheet,x-.011,x+.011,-.17,.17,.622,.732)
    step(.727,.21,.172,.028,.774,.18,.148,.037,[0x87938c,0x7b8b83])
    p.face(sheet,*[(*q,.774)for q in chamfer(.18,.148,.037)])
    p.face(rim,*[(*q,.727)for q in reversed(chamfer(.21,.172,.028))])
    return p.finish()

def crate():
    p=Part('Vrácená přepravka • šedo-modrá prolamovaná',direction=(0,-1))
    edge=ink(0x4a656a,0);base=ink(0x384f54,0);joint=ink(0x678185,0)
    p.box(base,-.258,.258,-.153,.153,.107,.127)
    for sign in (-1,1):
        a,b=sorted([sign*.128,sign*.166])
        p.box(base,-.277,.277,a,b,.074,.106)
        p.box(edge,-.275,.275,a,b,.116,.148)
        p.box(joint,-.282,.282,a,b,.274,.305)
        for x in (-.262,-.197,-.132,.132,.197,.262):
            p.box(edge,x-.013,x+.013,a,b,.148,.275)
        # Clear handle aperture centered under the rolled top lip.
        p.box(edge,-.121,.121,a,b,.146,.204)
        p.box(joint,-.121,.121,a,b,.242,.275)
        a,b=sorted([sign*.251,sign*.281])
        for z in (-.135,.135):p.box(edge,a,b,z-.025,z+.025,.112,.277)
        p.box(edge,a,b,-.151,.151,.117,.149)
        p.box(joint,a,b,-.164,.164,.273,.305)
        p.box(edge,a,b,-.089,.089,.147,.206)
    for z in (-.088,0,.088):p.box(joint,-.245,.245,z-.008,z+.008,.127,.135)
    return p.finish()

def carton():
    p=Part('Kraftový balík • bez potisku')
    card0=[0xbd996e,0xbe9c74,0xc4a275,0xb38d63,0xbd986f,0xa88460,0xc39c72,0xad875f]
    rim0,rim1=chamfer(.208,.142,.014),chamfer(.205,.141,.014)
    band(p,0,.079,rim0,.335,rim1,card0)
    p.face(ink(0xc3a17a,0),*[(*q,.335)for q in rim1])
    p.face(ink(0xa68561,0),*[(*q,.079)for q in reversed(rim0)])
    p.box(ink(0xd0b497,0),-.037,.031,-.138,.139,.3355,.338)
    # Kraft tape wraps physically over both ends. One unlabeled pulp patch.
    for sign in (-1,1):
        a,b=sorted([sign*.141,sign*.1428])
        p.box(ink(0xcbb496,0),-.037,.031,a,b,.261,.335)
    p.box(ink(0xd4c19e,0),.059,.155,-.061,.043,.3354,.3369)
    return p.finish()

bpy.ops.wm.read_factory_settings(use_empty=True)
for resource,build in [('EdgeBinPark',barrel),('EdgeBinSlate',box_bin),('EdgeCrate',crate),('EdgeCarton',carton)]:
    before=set(bpy.context.scene.objects)
    # Export all authored submeshes in this one fixture.
    build()
    export(resource,[o for o in bpy.context.scene.objects if o not in before])
if '--' in sys.argv and sys.argv.index('--') < len(sys.argv)-1:
    path=Path(sys.argv[sys.argv.index('--')+1]).resolve()
    path.parent.mkdir(exist_ok=True,parents=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(path))
