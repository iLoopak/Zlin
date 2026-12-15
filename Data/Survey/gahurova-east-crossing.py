"""Fit only the east crossing of SSZ 17a to existing Centre triangles."""
import argparse
from math import ceil,floor
from pathlib import Path
from runpy import run_path
from struct import pack

import numpy as np
from shapely import (LineString, Point, Polygon, box, constrained_delaunay_triangles, get_parts,
                     line_merge, linestrings, orient_polygons, union_all)
from centre import CENTRE,read
from north import RES

root=Path(__file__).resolve().parents[2]
audit=run_path(str(Path(__file__).with_name('check-joins.py')))
Tile,surface=audit['Tile'],audit['surface']
PAINT,STONE=11,3
KIND='GahurovaEastCrossing.bytes'


def fit(resources):
    tile=Tile('Centre',resources)
    _,ways,_=read(CENTRE)
    path=np.array(ways[451232356][1])
    o=path[1]
    assert list(o)==ways[172893651][1][1]
    bearing=np.array(ways[172893651][1][0])-o
    bearing/=np.linalg.norm(bearing)
    norm=np.array([-bearing[1],bearing[0]])
    window=box(401,59,431,96)
    road=surface(tile,'R',window).intersection(window)
    walk=surface(tile,'P',window).intersection(window)
    curb=union_all([edge for edge in linestrings(tile.curbs) if edge.intersects(window)])
    core=LineString([ways[310117713][1][-2],*path,ways[356709153][1][-2]])
    assert tile.surface(path[0])==tile.surface(path[-1])==54
    assert road.union(walk).buffer(.00015).covers(core.buffer(.42)), 'our crossing must lead to two paved landings'
    src=(root/'District/Assets/Scripts/GahurovaEastCrossing.cs').read_text()
    assert f'new({o[0]:.4f}f,{o[1]:.4f}f)' in src and f'new({bearing[0]:.8f}f,{bearing[1]:.8f}f)' in src

    def shape(s0,s1,n0,n1):
        return Polygon([o+s*bearing+n*norm for s,n in ((s0,n0),(s1,n0),(s1,n1),(s0,n1))])

    widths=[]
    for side in (-1,1):
        lo,hi=sorted((side*4.54,side*4.91))
        cut=line_merge(curb.intersection(shape(-1.36,1.36,lo,hi)))
        assert cut.geom_type=='LineString' and 2.71<cut.length<2.74,cut
        assert road.union(walk).buffer(.00015).covers(shape(-1.08,1.08,*sorted((side*4.31,side*6.18))))
        widths.append(cut.length)

    receiver=road.buffer(-.095)
    marks=[]
    for j,k in enumerate(np.linspace(-4.18,4.18,10)):
        segment=shape(-1.73,1.73,k-.227,k+.227).intersection(receiver)
        assert segment.geom_type=='Polygon' and segment.area>1.55
        marks.append((segment,.123,0xe6e1d3 if j%4 else 0xe9e5d7,PAINT))
    area=sum(g.area for g,*_ in marks)
    assert abs(union_all([g for g,*_ in marks]).area-area)<1e-8
    for side in (-1,1):
        def set_tactile(a,b,x,y,lift,ink):
            g=shape(a,b,*sorted((side*x,side*y)))
            assert walk.covers(g) and road.distance(g)>.14
            marks.append((g,lift,ink,STONE))
        set_tactile(-.99,.99,4.95,5.55,.113,0xa16854)
        for k in range(7):
            s=-.94+k*.268
            set_tactile(s,s+.229,5.00,5.49,.122,0xb47c65 if k%3 else 0xae745d)
    print(f'East crossing: drops {widths[0]:.2f}/{widths[1]:.2f}m, 10 lane-relative bars {area:.2f}m² inside asphalt; path already hard-surfaced.')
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
                        if patch.geom_type!='Polygon' or patch.area<2e-6:
                            continue
                        for tri in get_parts(constrained_delaunay_triangles(patch)):
                            if tri.area<2e-6:
                                continue
                            p=np.array([(x,tile.height((x,z))+lift,z)
                                        for x,z in orient_polygons(tri,exterior_cw=True).exterior.coords[:-1]])
                            normal=np.cross(p[1]-p[0],p[2]-p[0])
                            normal/=np.linalg.norm(normal)
                            assert normal[1]>.95
                            for q in p:
                                key=pack('<6fBBBBf',*q,*normal,h>>16,h>>8&255,h&255,kind,0.)
                                faces.append(verts.setdefault(key,len(verts)))
    print(f'PASS: {len(faces)//3} upward, DMR-matched triangles; no new stop line or signals.')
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
