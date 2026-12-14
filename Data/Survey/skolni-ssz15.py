"""Original SSZ 15 layout. No copied pixels, priority signs, road or pavement rebake."""
import argparse
import hashlib
import json
from math import floor,ceil
from pathlib import Path
from runpy import run_path
from struct import pack,unpack_from

import numpy as np
import shapely as sh
from shapely import LineString,Point,Polygon,box
from centre import CENTRE,read
from north import RES
from skolni import profile

Tile = run_path(str(Path(__file__).with_name('check-north.py')))['Tile']
CONFIG = Path(__file__).with_name('skolni-ssz15.json')
SOURCE = Path(__file__).resolve().parents[2] / 'District/Assets/Scripts/SkolniSignalArt.cs'
PAINT,LIFT = 11,.123


def site(resources):
    p=json.loads(CONFIG.read_text());_,ways,_=read(CENTRE)
    t=Tile('Centre', resources)
    bounds=box(547,-111,593,-79);lo,hi=np.array(bounds.bounds).reshape(2,2)
    layers=[sh.union_all(sh.polygons(v[((v.min(axis=1)<=hi)&(v.max(axis=1)>=lo)).all(axis=1)])).intersection(bounds) for v in t.layers]
    road=layers[0]
    cx=[profile(road,ways,i)for i in p['crossings']]
    a,b=[c.middle for c in cx];along=(b-a)/np.linalg.norm(b-a);left=np.array([-along[1],along[0]])
    assert ways[p['arterial']][2]==3 and len(cx)==2
    for c in cx:assert abs(np.dot(c.across,along))>.999, 'zebra bars must follow the lane direction'
    return p,ways,t,layers,cx,a,along,left


def markers(p,road,cx,origin,along,left):
    receiver=road.buffer(-.095)
    h=p['width_from_existing_aperture']/2
    for i,c in enumerate(cx):
        n=p['zebra_bars_per_crossing'];b=p['zebra_bar_width']/2
        for j,q in enumerate(np.linspace(c.south+.43,c.north-.43,n)):
            core=c.shape(-h,q-b,h,q+b)
            yield ('zebra',i,j,core.intersection(receiver),0xe5e1d3 if j%4 else 0xeae5d8)
    def poly(s0,s1,q0,q1):
        return Polygon([tuple(origin+s*along+q*left) for s,q in ((s0,q0),(s1,q0),(s1,q1),(s0,q1))]).intersection(receiver)
    b=p['west_stop_station']; half=p['west_stop_width']/2
    stop=poly(b-half,b+half,-5.7,5.7)
    assert 8.6<stop.area/(2*half)<9.55
    yield ('stop',0,0,stop,0xe9e5d7)
    for i,q in enumerate(p['west_lane_lines']):
        yield ('lane',0,i,poly(*p['lane_span'],q-.062,q+.062),0xd6d2c7)


def mounts(p,ways,t,layers,cx,along):
    win=box(545,-116,598,-78)
    other=[(i,LineString(d[1]))for i,d in ways.items() if d[0] in ('footway','pedestrian','path','cycleway') and LineString(d[1]).intersects(win)]
    towers=[poly for lots in t.parcels.values()for poly in lots if poly.intersects(win)]
    vegetation=[Point(*node)for node in t.trees if win.covers(Point(*node))]
    result=[]
    for fitting in p['mounts']:
        c=cx[fitting['crossing']];side=fitting['end'];end=c.south if side<0 else c.north
        u=fitting['offset_road'];q=end+side*fitting['setback'];pt=np.array(c.local(u,q));w=Point(pt)
        near=np.array(c.local(0,q));look=np.array(c.local(0,c.north if side<0 else c.south))-pt
        look/=np.linalg.norm(look);reach=near-pt;reach/=np.linalg.norm(reach)
        foot=min(w.distance(l)for k,l in other)
        road=layers[0].distance(w);tree=min((w.distance(g)for g in vegetation),default=100)
        parcel=min((w.distance(g)for g in towers),default=100)
        assert road>.50 and foot>1.18 and parcel>1 and tree>1.25,(fitting['side'],road,foot,parcel,tree)
        assert not layers[2].covers(w) and (layers[1].covers(w) or layers[3].covers(w)),fitting
        assert sum((np.array(c.local(0,c.north if side<0 else c.south))-pt)*look)>10
        result.append((fitting['side'],*pt,*look,*reach,fitting['vehicle']))
        print(f"{fitting['side']}: off asphalt {road:.2f}m, closest existing mapped path axis {foot:.2f}m, tree {tree:.2f}m")
    return result


def old_nonpaint(path):
    buf=path.read_bytes();magic,n,m=unpack_from('<4sii',buf)
    assert magic==b'ZCK1' and len(buf)==12+n*32+m*4 and m%3==0
    v=[buf[12+i*32:12+(i+1)*32] for i in range(n)]
    faces=unpack_from(f'<{m}i',buf,12+n*32)
    for j in range(0,m,3):
        tri=[v[i] for i in faces[j:j+3]]
        if tri[0][27]!=PAINT:
            assert all(p[27]==tri[0][27] for p in tri)
            yield tri


def bake(resources):
    p,ways,t,layers,cx,a,along,left=site(resources);road=layers[0]
    anchors=mounts(p,ways,t,layers,cx,along)
    verts,idx={},[]
    def emit(records):
        idx.extend(verts.setdefault(x,len(verts))for x in records)
    keep=list(old_nonpaint(resources/'SkolniCrossings.bytes'))
    for tri in keep:emit(tri)
    groups=list(markers(p,road,cx,a,along,left));new=0
    def splits(shape):
        x,z,X,Z=shape.bounds
        for i in range(floor(x/4)*4,ceil(X/4)*4,4):
            for j in range(floor(z/4)*4,ceil(Z/4)*4,4):
                b=(i+4,j);c=(i,j+4)
                for face in (Polygon([(i,j),b,c]),Polygon([(i+4,j+4),c,b])):
                    for q in sh.get_parts(shape.intersection(face)):
                        if q.geom_type=='Polygon' and q.area>2e-6:
                            yield from sh.get_parts(sh.constrained_delaunay_triangles(q))
    marks=[]
    for role,which,num,g,ink in groups:
        marks.append(g)
        assert g.is_valid and g.area>.8,(role,which,num,g.area)
        assert g.difference(road).area<1e-8
        for v in splits(g):
            if v.area<3e-6:continue
            xyz=np.array([(x,t.height((x,z))+LIFT,z)for x,z in sh.orient_polygons(v,exterior_cw=True).exterior.coords[:-1]])
            n=np.cross(xyz[1]-xyz[0],xyz[2]-xyz[0]);n/=np.linalg.norm(n)
            assert n[1]>.8
            emit([pack('<6fBBBBf',*vertex,*n,ink>>16,ink>>8&255,ink&255,PAINT,0) for vertex in xyz]);new+=1
    assert abs(sum(v.area for v in marks)-sh.union_all(marks).area)<1e-6, 'overlapping markings'
    if SOURCE.exists():
        code=SOURCE.read_text()
        for label,x,z,dx,dz,bx,bz,motor in anchors:
            s=f'new({x:.4f}f,{z:.4f}f),new({dx:.5f}f,{dz:.5f}f),new({bx:.5f}f,{bz:.5f}f),{str(motor).lower()}'
            assert s in code,label+' mount must match tested geometry'
    else:
        for label,x,z,dx,dz,bx,bz,motor in anchors:
            print(f'new {label} new({x:.4f}f,{z:.4f}f),new({dx:.5f}f,{dz:.5f}f),new({bx:.5f}f,{bz:.5f}f),{str(motor).lower()}')
    print(f'PASS: retained {len(keep)} exact landing/tactile triangles; {new} conforming paint faces; {sum(v.area for v in marks):.2f}m² inside asphalt; 2×10 lane-aligned zebra bars, one stop line, two guide stripes.')
    return pack('<4sii',b'ZCK1',len(verts),len(idx))+b''.join(verts)+pack(f'<{len(idx)}i',*idx)


if __name__=='__main__':
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument('--resources',type=Path,default=RES)
    cli.add_argument('--out',type=Path,default=RES/'SkolniSSZPaint.bytes')
    cli.add_argument('--check',action='store_true')
    args=cli.parse_args();blob=bake(args.resources)
    if args.check:assert blob==args.out.read_bytes(),'nonreproducible SSZ 15 kit'
    else:args.out.write_bytes(blob)
    print(f'PASS: {len(blob)} bytes SHA-256 {hashlib.sha256(blob).hexdigest()}')
