"""Fit the two real Školní/Štefánikova foot crossings to the Centre bake.

This is static art, not a reconstruction of municipal signalling. See
Checks/Visuals/Skolni.md for OSM, survey and dated visual references.
"""
from math import floor, ceil
from struct import pack
from dataclasses import dataclass

import numpy as np
from shapely import (LineString, Point, Polygon, box, get_parts, line_merge,
                     constrained_delaunay_triangles, orient_polygons)
from north import RES

WAYS = (256572441, 85567857)
PAINT, STONE = 11, 3
ROAD_EDGE = .10
PAD_LIFT = .111
PAINT_LIFT = .122


@dataclass(frozen=True)
class Crossing:
    key: int
    middle: np.ndarray
    along: np.ndarray
    across: np.ndarray
    south: float
    north: float

    def local(self, over, along):
        return tuple(self.middle+over*self.across+along*self.along)

    def shape(self, u,v,w,t):
        return Polygon([self.local(x,z) for x,z in [(u,v),(w,v),(w,t),(u,t)]])


def profile(roads,ways,key):
    coords=np.array(ways[key][1])
    # Middle node is shared with the actual OSM carriageway, not the
    # centre guessed from a moving vehicle or reading a chart pixel.
    assert len(coords)==3 and coords[1].tolist() in ways[40430015][1], key
    a,m,b=coords
    f=(b-a)/np.linalg.norm(b-a)
    n=np.array([-f[1],f[0]])
    start,end=tuple(m-f*12),tuple(m+f*12)
    hit=get_parts(line_merge(LineString([start,end]).intersection(roads)))
    hit=[g for g in hit if g.geom_type=='LineString' and g.distance(Point(m))<1e-5]
    assert len(hit)==1 and 8.6<hit[0].length<10.5, (key,hit)
    edges=sorted(float(np.dot(np.array(q)-m,f)) for q in (hit[0].coords[0],hit[0].coords[-1]))
    assert edges[0]< -3.4<3.4<edges[1]
    return Crossing(key,m,f,n,*edges)


def seat(ways,roads,curbs):
    """Open the four mouths without changing the existing paved receivers."""
    crosses=[profile(roads,ways,k) for k in WAYS]
    for c in crosses:
        # Keep the seam fitted to the actual edge across the full width,
        # without touching the old service streets or changing traffic.
        aperture=c.shape(-1.77,c.south-1.6,1.77,c.north+1.6)
        curbs=curbs.difference(aperture)
    return crosses,curbs


def paving_seam(layers):
    # The two surveyed sidewalk links overlap almost all the way. Their
    # inferred equal-width buffers leave a 12 m needle inside the pavers,
    # not a lawn outside. Require the exact small enclosed component so
    # a real bed cannot be deleted after a future change in the survey.
    window=box(566.6,-105.3,580.0,-99.4)
    hard=layers[0].union(layers[1]).union(layers[2])
    holes=[g for g in get_parts(window.difference(hard)) if .61<g.area<.84
           and not g.intersects(window.boundary) and g.buffer(-.095).is_empty]
    assert len(holes)==1, "Školní: expected one narrow enclosed paving seam"
    seam=holes[0]
    layers[1]=layers[1].union(seam)
    return seam


def seat_seam_on_chart(chart,seam,offset):
    # Keep every distant raster pixel. Re-drawing a long rounded polygon
    # for a sub-pixel seam can otherwise re-align unrelated scanlines.
    x0,z0=offset
    a,b,c,d=seam.bounds
    for v in range(floor((b-z0)*2),ceil((d-z0)*2)):
        for u in range(floor((a-x0)*2),ceil((c-x0)*2)):
            sample=Point(x0+(u+.5)/2,z0+(v+.5)/2)
            if chart.getpixel((u,v))==27 and seam.covers(sample):
                chart.putpixel((u,v),54)


def markings(crosses,road,walk):
    # Intersect against actual material, not just against the road's
    # bounding rectangle. The .10 m verge gap keeps paint off the lip.
    for c in crosses:
        for i in range(-2,3):
            u=i*.638
            for z0,z1,ink in [
                (c.south+.07,c.south+2.25,0xe9e3d4),
                (c.south+2.25,c.north-2.25,0xdedacc),
                (c.north-2.25,c.north-.07,0xe9e3d4)]:
                q=c.shape(u-.177,z0,u+.177,z1)
                yield q.intersection(road.buffer(-ROAD_EDGE)),PAINT_LIFT,ink,PAINT
        for end,s in ((c.south,-1),(c.north,1)):
            def surface(x0,x1,z0,z1,h,ink):
                v0,v1=sorted((end+s*z0,end+s*z1))
                q=c.shape(x0,v0,x1,v1)
                return q.intersection(walk),h,ink,STONE
            yield surface(-1.67,1.67,.121,.68,PAD_LIFT,0xbab4a8)
            # Quiet chamfered granite and recessed tone at the join,
            # followed by brick warning tiles. Only the crossing width.
            for j in range(8):
                x=-1.613+j*.405
                yield surface(x,x+.390,.168,.577,.117,0xaa6249 if j%3 else 0xb46a51)
                for k in range(3):
                    yield surface(x+.018+k*.116,x+.079+k*.116,.219,.525,.129,0xc17b60)
            for i in range(3):
                start=.62+i*.268
                yield surface(-.228,.228,start,start+.25,.116,0x956356)
                for j in range(3):
                    yield surface(-.158+j*.121,-.113+j*.121,start+.02,start+.228,.126,0xbd816a)


def write_detail(crosses,layers,relief,terrain_extent,path=RES/'SkolniCrossings.bytes'):
    """Build the same upward triangles and world units as the existing ZCK1 kits."""
    terrain=np.asarray(relief,dtype=np.float64)-227
    x0,z0,*_=terrain_extent.bounds
    def grade(x,z):
        u,v=(x-x0)/4,(z-z0)/4
        i,j=int(u),int(v)
        u-=i
        v-=j
        a,b,c,d=terrain[j,i],terrain[j,i+1],terrain[j+1,i],terrain[j+1,i+1]
        return a*(1-u-v)+b*u+c*v if u+v<=1 else d*(u+v-1)+b*(1-v)+c*(1-u)
    def cell(q):
        x,z,u,v=q.bounds
        for a in range(floor(x/4)*4,ceil(u/4)*4,4):
            for b in range(floor(z/4)*4,ceil(v/4)*4,4):
                p,q1=(a+4,b),(a,b+4)
                for face in (Polygon([(a,b),p,q1]),Polygon([(a+4,b+4),q1,p])):
                    yield from get_parts(q.intersection(face))
    # Bound receiver work to this corner rather than an entire city mask.
    rect=box(561,-108,591,-83)
    road=layers[0].intersection(rect)
    walk=layers[1].intersection(rect).difference(layers[0])
    verts,idx={},[]
    for shape,lift,h,mat in markings(crosses,road,walk):
        if shape.is_empty:
            continue
        for polygon in cell(shape):
            if polygon.area<1e-6:
                continue
            for g in get_parts(constrained_delaunay_triangles(polygon)):
                if g.area<3e-6:
                    continue
                q=[(x,grade(x,z)+lift,z) for x,z in orient_polygons(g,exterior_cw=True).exterior.coords[:-1]]
                n=np.cross(np.subtract(q[1],q[0]),np.subtract(q[2],q[0]))
                n/=np.linalg.norm(n)
                assert n[1]>.8
                for p in q:
                    a=pack('<6fBBBBf',*p,*n,h>>16,h>>8&255,h&255,mat,0)
                    idx.append(verts.setdefault(a,len(verts)))
    path.write_bytes(pack('<4sii',b'ZCK1',len(verts),len(idx))+b''.join(verts)+pack(f'<{len(idx)}i',*idx))
    print(path.name,len(idx)//3,'road and paving triangles with measured slopes')
