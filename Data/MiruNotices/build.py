"""Blender-authored civic notice furniture, built from original lettering and profiles."""
from argparse import ArgumentParser
from pathlib import Path
from math import ceil, cos, radians, sin, tau
import sys

HERE=Path(__file__).resolve().parent
sys.path[:0]=[str(HERE),str(HERE.parent/'CornerKit'),str(HERE.parent/'MarketArt')]
from kit import Part, RESOURCES, METAL, STONE, export
from market import Centre

# DSZO registry 11 projects to 574.4154, 153.4475. Shift 42 cm into the
# bounded lawn, not a reconstruction of a specific contemporary poster.
COLUMN=(574.18,153.80)
BOARD=(576.2,155.15)
BIN=(571.2,153)
LAMP=(568.25,154.1)
COLUMN_FOOT=.545
BOARD_FOOT=.29
GRAPHITE=0x394244
PETROL=0x344c50
ZINC=0x778484
PAPER=0xbeae91
FONTS=RESOURCES/'Dispecink'


def glyphs(body, bold, width, cap):
    """Tessellate the bundled OFL font in Blender; preserve accent holes."""
    import bpy
    font_file='BarlowCondensed_700Bold.ttf' if bold else 'DMMono_400Regular.ttf'
    font=bpy.data.fonts.load(str(FONTS/font_file),check_existing=True)
    curve=bpy.data.curves.new('Fictional copy','FONT')
    curve.body=body;curve.font=font;curve.size=1;curve.resolution_u=4
    obj=bpy.data.objects.new('Letter outlines',curve)
    bpy.context.scene.collection.objects.link(obj)
    bpy.context.view_layer.update()
    shape=bpy.data.meshes.new_from_object(obj.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    shape.calc_loop_triangles()
    x0,x1=min(v.co.x for v in shape.vertices),max(v.co.x for v in shape.vertices)
    y0,y1=min(v.co.y for v in shape.vertices),max(v.co.y for v in shape.vertices)
    scale=min(width/max(x1-x0,1e-4),cap/max(y1-y0,1e-4))
    data=[tuple(((shape.vertices[i].co.x-(x0+x1)/2)*scale,
                 (shape.vertices[i].co.y-(y0+y1)/2)*scale) for i in tri.vertices)
          for tri in shape.loop_triangles if tri.area*scale*scale>2e-8]
    bpy.data.meshes.remove(shape);bpy.data.objects.remove(obj,do_unlink=True)
    bpy.data.curves.remove(curve)
    return data


def lettering(part, place, color, body, u, v, width, cap, bold=True):
    for tri in glyphs(body,bold,width,cap):
        d=(tri[1][0]-tri[0][0])*(tri[2][1]-tri[0][1])-(tri[2][0]-tri[0][0])*(tri[1][1]-tri[0][1])
        part.face(color,*(place(u+x,v+y,.0018) for x,y in (tri if d>0 else reversed(tri))))


def flat(part, place, color, u0, u1, v0, v1, height=0, step=.039):
    count=max(1,ceil((u1-u0)/step))
    for k in range(count):
        a,b=[u0+(u1-u0)*i/count for i in (k,k+1)]
        part.face(color,place(a,v0,height),place(b,v0,height),place(b,v1,height),place(a,v1,height))


def disk(part, place, color, x, y, rx, ry, count=28):
    for k in range(count):
        a,b=tau*k/count,tau*(k+1)/count
        part.face(color,place(x,y,.002),place(x+rx*cos(a),y+ry*sin(a),.002),
                  place(x+rx*cos(b),y+ry*sin(b),.002))


def drum(site):
    ground=site.grade(*COLUMN)+.09
    p=Part('11 | civic notice drum',COLUMN)
    # A stone shoe, ribbed metal courses, drain lip and shallow rain cap.
    p.lathe((0x8e8a77,STONE,0),0,0,((ground-.12,.515),(ground+.19,.535),
            (ground+.24,.52),(ground+.285,.487)),48)
    p.lathe((GRAPHITE,METAL,0),0,0,((ground+.265,.472),(ground+.33,.504),
            (ground+.405,.495),(ground+.47,.481),(ground+2.55,.481),(ground+2.59,.496)),48)
    p.lathe((PAPER,0,0),0,0,((ground+.465,.483),(ground+2.516,.483)),48)
    p.lathe((PETROL,METAL,0),0,0,((ground+2.514,.502),(ground+2.554,.523),
            (ground+2.581,.523),(ground+2.635,.568),(ground+2.676,.568),
            (ground+2.712,.502),(ground+2.754,.354),(ground+2.771,.017)),48)
    for k in range(8):
        a=tau*k/8
        # Washers are at the low paper margin, not cartoon indicators.
        for side in (-1,1):
            t=site.grade(*COLUMN)+.425+side*.014
            p.face((ZINC,METAL,0),(.502*cos(a)-.009*sin(a),.502*sin(a)+.009*cos(a),t-.008),
                   (.502*cos(a)+.009*sin(a),.502*sin(a)-.009*cos(a),t-.008),
                   (.502*cos(a)+.009*sin(a),.502*sin(a)-.009*cos(a),t+.008),
                   (.502*cos(a)-.009*sin(a),.502*sin(a)+.009*cos(a),t+.008))
    return p.finish(),ground


def wraps(site,ground):
    p=Part('11 | original posters and overlaps',COLUMN)
    def map_at(theta, radius):
        def place(u,v,lift):
            a=theta+u/radius
            return (radius+lift)*cos(a),(radius+lift)*sin(a),ground+v
        return place
    sand,navy,wine,cream,ochre,bottle=(0xdfcda7,0x243b53,0x813e46,0xf0dfbb,0xb87a3d,0x3f665a)
    # Four panels, each with a distinct hierarchy and layout. Avoid actual ads,
    # brands, imitated type marks or pictures from the source photographs.
    scenes=[
        (-66,.490,.659,.785,2.206,navy,cream,ochre,'FILM','NA DVORKU','VE 20.30 • VOLNÝ VSTUP'),
        (26,.491,.648,.704,2.217,wine,sand,ochre,'NOČNÍ','ATELIÉR','OTEVŘENÉ DÍLNY'),
        (119,.492,.583,.91,2.271,cream,bottle,ochre,'BLEŠÍ','TRH','V SOBOTU • OD RÁNA'),
        (204,.490,.667,.632,2.179,bottle,cream,sand,'HUDBA','POD NEBEM','MALÝ KONCERT'),
    ]
    for j,(degrees,radius,width,lo,hi,base,text,accent,line1,line2,description) in enumerate(scenes):
        place=map_at(radians(degrees),radius)
        l=-width*.5;r=width*.5
        flat(p,place,0xaaa18c,l-.008,r+.008,lo-.016,hi+.011,0)
        flat(p,place,base,l,r,lo,hi,.0022)
        # Separate the print from the shell by only fractions of a cm.
        inside=lambda u,v,d:place(u,v,d+.0039)
        if j==0:
            flat(p,inside,text,l+.047,r-.047,hi-.222,hi-.217,.003)
            lettering(p,inside,text,line1,0,hi-.348,width-.075,.173)
            lettering(p,inside,text,line2,0,hi-.596,width-.071,.145)
            disk(p,inside,accent,0,lo+.446,.147,.147)
            flat(p,inside,base,-.106,.108,lo+.391,lo+.436,.009)
            flat(p,inside,text,-.185,.186,lo+.215,lo+.224,.009)
        elif j==1:
            flat(p,inside,text,l+.049,l+.065,lo+.19,hi-.108,.003)
            flat(p,inside,accent,l+.11,r-.035,lo+.32,lo+.83,.003)
            flat(p,inside,base,l+.155,r-.074,lo+.361,lo+.78,.009)
            flat(p,inside,accent,l+.145,r-.077,lo+.548,lo+.578,.012)
            lettering(p,inside,text,line1,.025,hi-.262,width-.165,.134)
            lettering(p,inside,text,line2,.025,hi-.438,width-.165,.121)
        elif j==2:
            lettering(p,inside,text,line1,0,hi-.287,width-.082,.197)
            lettering(p,inside,text,line2,0,hi-.566,width-.082,.207)
            flat(p,inside,accent,l+.05,r-.05,lo+.468,lo+.618,.004)
            flat(p,inside,text,l+.17,r-.166,lo+.501,lo+.581,.009)
        else:
            for k in range(7):
                flat(p,inside,accent,l+.04,r-.04,hi-.139-k*.05,hi-.13-k*.05,.004)
            lettering(p,inside,text,line1,0,lo+.717,width-.070,.174)
            lettering(p,inside,text,line2,0,lo+.48,width-.071,.138)
        lettering(p,inside,text,description,0,lo+.13,min(width-.073,.58),.035,bold=False)
        # An offset adhesive corner and dated older stock left visible below.
        flat(p,place,0xb8a17e,l+.004,l+.075,lo+.017,lo+.097,.0046)
    return p.finish()


def low_board(site):
    # Event-day H-style signlet behind the accessible thoroughfare.
    axis=(cos(radians(32)),sin(radians(32)))
    ground=site.grade(*BOARD)+.09
    a=Part('Infill | low event notice',BOARD,axis)
    for x in (-.185,.185):
        a.box((GRAPHITE,METAL,0),x-.025,x+.025,-.142,.142,ground-.015,ground+.036)
        a.box((GRAPHITE,METAL,0),x-.014,x+.014,-.017,.017,ground+.025,ground+.86)
    a.box((PETROL,METAL,0),-.223,.223,-.033,.033,ground+.355,ground+.896)
    for side in (-1,1):
        a.box((0xa98d62,0,0),-.203,.203,side*.037-.003,side*.037+.003,ground+.378,ground+.871)
        def face(u,v,d):return side*u,-side*(.041+d),ground+v
        flat(a,face,0xe2cc9c,-.185,.185,.418,.842,.001)
        lettering(a,face,0x283e45,'KINO',0,.727,.301,.118)
        lettering(a,face,0x394f52,'VENKU',0,.585,.306,.102)
        lettering(a,face,0x4c4840,'DNES • 20.30',0,.472,.313,.031,False)
    return a.finish()


def main():
    parser=ArgumentParser()
    parser.add_argument('--preview',type=Path)
    opt=parser.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
    import bpy
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
    site=Centre()
    pole,level=drum(site)
    parts=(pole,wraps(site,level),low_board(site))
    export('MiruNotices',parts)
    if opt.preview:
        from miru_preview import render
        render(site,parts,opt.preview,BIN,LAMP)


if __name__=='__main__':
    main()
