"""Fit one painted crossing near náměstí Míru without rebaking Centre."""
import argparse
from math import ceil,floor
from pathlib import Path
from runpy import run_path
from struct import pack

import numpy as np
from shapely import (LineString, Polygon, box, constrained_delaunay_triangles,
                     get_parts, line_merge, linestrings, orient_polygons, union_all)
from centre import CENTRE,read
from north import RES

root=Path(__file__).resolve().parents[2]
audit=run_path(str(Path(__file__).with_name('check-joins.py')))
Tile,surface=audit['Tile'],audit['surface']
PAINT,STONE=11,3
KIND='MiruAvenueCrossing.bytes'

def fit(resources):
    tile=Tile('Centre',resources)
    _,ways,_=read(CENTRE)
    path=np.array(ways[55781219][1])
    o=path[1]
    arterial=np.array(ways[9626295][1])
    assert np.array_equal(arterial[4],o)
    onward=arterial[3]-o
    onward/=np.linalg.norm(onward)
    north=onward[::-1]*[-1,1]
    window=box(774,49,804,94)
    road=surface(tile,'R',window).intersection(window)
    walk=surface(tile,'P',window).intersection(window)
    kerb=union_all([k for k in linestrings(tile.curbs) if k.intersects(window)])
    feet=road.union(walk).buffer(.00015)
    npath=np.array(ways[37997544][1][0])
    spath=np.array(ways[256572443][1][3])
    core=np.array([path[0]+(npath-path[0])*.28,*path,path[-1]+(spath-path[-1])*.36])
    assert feet.covers(LineString(core).buffer(.42))
    for side in (-.49,.49):
        assert feet.covers(LineString(core+side*onward).buffer(.42))
    src=(root/'District/Assets/Scripts/MiruAvenueCrossing.cs').read_text()
    assert f'new({o[0]:.4f}f,{o[1]:.4f}f)' in src
    direction=",".join(f"{n:.8f}f".replace("0.",".",1) for n in onward)
    assert f'new({direction})' in src

    def shape(s0,s1,n0,n1):
        return Polygon([o+s*onward+n*north for s,n in ((s0,n0),(s1,n0),(s1,n1),(s0,n1))])
    widths=[]
    for side in (-1,1):
        cut=line_merge(kerb.intersection(shape(-1.28,1.28,*sorted((4.57*side,4.87*side)))))
        assert cut.geom_type=='LineString' and 2.55<cut.length<2.57
        widths.append(cut.length)
        # Clear landing both before and after the curb; no material rebake.
        assert feet.covers(shape(-1.02,1.02,*sorted((4.29*side,6.37*side))))
    hard=road.buffer(-.095)
    marks=[]
    for i,k in enumerate(np.linspace(-4.14,4.24,10)):
        g=shape(-2.10,.95,k-.225,k+.225)
        assert hard.covers(g)
        marks.append((g,.123,0xe9e5d7 if i%4==0 else 0xe6e1d3,PAINT))
    stop=shape(3.55,3.98,-4.33,4.36)
    assert hard.covers(stop)
    marks.append((stop,.123,0xe6e1d3,PAINT))
    assert min(stop.distance(g) for g,*_ in marks[:-1])>2.59
    paint=sum(g.area for g,*_ in marks)
    for side in (-1,1):
        def add(a,b,j,k,h,rgb):
            g=shape(a,b,*sorted((j*side,k*side)))
            assert walk.covers(g) and road.distance(g)>.14
            marks.append((g,h,rgb,STONE))
        add(-.91,.86,4.96,5.51,.115,0xa7725c)
        for i in range(7):
            s=-.865+.241*i
            add(s,s+.19,5.02,5.45,.123,0xb88570 if i%3 else 0xae7a66)
    print(f'MIRU ZEBRA: 10 lane-relative stripes and upstream stop bar, {paint:.2f}m² inside asphalt; '
          f'kerb treatment {widths[0]:.2f}/{widths[1]:.2f}m, three paved paths {LineString(core).length:.2f}m.')
    return tile,marks

def bake(resources):
    tile,marks=fit(resources)
    verts,faces={},[]
    for shape,lift,h,kind in marks:
        x,z,X,Z=shape.bounds
        for i in range(floor(x/4)*4,ceil(X/4)*4,4):
            for j in range(floor(z/4)*4,ceil(Z/4)*4,4):
                b,c=(i+4,j),(i,j+4)
                for cell in (Polygon([(i,j),b,c]),Polygon([(i+4,j+4),c,b])):
                    for patch in get_parts(shape.intersection(cell)):
                        if patch.geom_type!='Polygon' or patch.area<2e-6:continue
                        for tri in get_parts(constrained_delaunay_triangles(patch)):
                            if tri.area<2e-6:continue
                            p=np.array([(x,tile.height((x,z))+lift,z)
                                        for x,z in orient_polygons(tri,exterior_cw=True).exterior.coords[:-1]])
                            normal=np.cross(p[1]-p[0],p[2]-p[0])
                            normal/=np.linalg.norm(normal)
                            assert normal[1]>.95
                            for q in p:
                                key=pack('<6fBBBBf',*q,*normal,h>>16,h>>8&255,h&255,kind,0.)
                                faces.append(verts.setdefault(key,len(verts)))
    print(f'PASS: {len(faces)//3} upward, DMR-matched triangles; no new road, props or signals.')
    return pack('<4sii',b'ZCK1',len(verts),len(faces))+b''.join(verts)+pack(f'<{len(faces)}i',*faces)

if __name__=='__main__':
    args=argparse.ArgumentParser(description=__doc__)
    args.add_argument('--resources',type=Path,default=RES)
    args.add_argument('--out',type=Path,default=RES/KIND)
    args.add_argument('--check',action='store_true')
    a=args.parse_args()
    mesh=bake(a.resources)
    if a.check:
        assert mesh==a.out.read_bytes()
    else:
        a.out.write_bytes(mesh)
