"""Reclip the Castle forecourt tint, retaining each parent Stone face's plane."""
from argparse import ArgumentParser
import gzip, hashlib, json, struct, subprocess, sys
from pathlib import Path
from math import ceil, hypot
from shapely import constrained_delaunay_triangles, get_parts, union_all
from shapely.geometry import LineString, Point, Polygon
from shapely.geometry.polygon import orient

HERE=Path(__file__).resolve().parent
REPO=HERE.parents[1]
sys.path.insert(0,str(HERE.parent/'ParkArt'))
from survey import RES, Tile

RESOURCE=RES/'ZamekForecourt.bytes'
META=RES/'Centre.bytes'
SOURCE=HERE/'centre.json.gz'
PIN='53867dc69fbeca2423a023c58a34aa1022ef8e8adf3b7012ac6d98e2909a473d'
PLACE='766513169'
WALKS=('38286768','38286773','38286777')
HEADER=struct.Struct('<4s32sII')
ROW=struct.Struct('<IH')
TRI=struct.Struct('<B6f')

def features():
    # Normal worktree reads the recorded survey, not a network cache. A
    # sparse art-review checkout may load the same tracked file from git.
    b=SOURCE.read_bytes() if SOURCE.exists() else subprocess.check_output(
        ['git','show','HEAD:Data/Survey/centre.json.gz'],cwd=REPO)
    return json.loads(gzip.decompress(b))[1]

def triangle_points(p,src):
    den=(src[1][0]-src[0][0])*(src[2][1]-src[0][1])-(src[1][1]-src[0][1])*(src[2][0]-src[0][0])
    x,z=p[0]-src[0][0],p[1]-src[0][1]
    return ( ((src[2][1]-src[0][1])*x-(src[2][0]-src[0][0])*z)/den,
             ((src[1][0]-src[0][0])*z-(src[1][1]-src[0][1])*x)/den )

def restored(src,uv):return tuple(src[0][k]+(src[1][k]-src[0][k])*uv[0]+(src[2][k]-src[0][k])*uv[1] for k in (0,1))

def emit(poly,tri,ink):
    # Keep draw winding identical to the single triangle it replaces.
    ccw=Polygon(tri).exterior.is_ccw
    for p in get_parts(constrained_delaunay_triangles(poly)):
        if p.area<=1e-10:continue
        p=orient(p,1 if ccw else -1)
        uv=[v for q in list(p.exterior.coords)[:3] for v in triangle_points(q,tri)]
        raw=TRI.pack(ink,*uv)
        _,*decoded=TRI.unpack(raw)
        pts=[restored(tri,decoded[i:i+2]) for i in (0,2,4)]
        assert all(abs(q)<1.00001 for q in decoded)
        assert all(min(u,v)>-1e-5 and u+v<1.00001 for u,v in zip(decoded[::2],decoded[1::2]))
        assert Polygon(pts).area>1e-10 and Polygon(pts).exterior.is_ccw==ccw
        assert max(hypot(q[0]-v[0],q[1]-v[1]) for q,v in zip(pts,list(p.exterior.coords)[:3]))<1e-4
        yield raw, Polygon(pts)

def bake(out,proof=None):
    tile=Tile()
    way=features()
    clear=hashlib.sha256(META.read_bytes()).digest()
    assert clear.hex()==PIN
    plaza=Polygon(way[PLACE][1])
    assert plaza.is_valid and 954.7<plaza.area<954.72
    assert way[PLACE][0]=='pedestrian' and way[PLACE][3]==1
    sides=[LineString(way[key][1]) for key in WALKS]
    # The source area edge follows surveyed walking axes. Retain the full
    # 2.8 m Grey walkway where an axis runs tangent to the apron, plus
    # 6 cm clearance. Use a constant smoothly turned, subdued warm apron.
    gray=union_all([v.buffer(1.46,quad_segs=12) for v in sides])
    shape=plaza.buffer(-.63,quad_segs=12).difference(gray)
    shape=shape.buffer(-.22,quad_segs=12).buffer(.22,quad_segs=12)
    shape=shape.intersection(plaza).difference(gray).simplify(.035,preserve_topology=True)
    assert shape.geom_type=='Polygon' and not shape.interiors and shape.is_valid
    assert shape.distance(Polygon(way['33891034'][1]))>4.5
    assert all(shape.distance(q)>=1.418 for q in sides)
    assert 680<shape.area<900
    assert len(shape.exterior.coords)<115
    # Original turf cuts are not filled. No path/terrain or transport
    # semantics are written; verify also the closest existing tree/seat.
    assert min(shape.distance(Point(p)) for p in tile.trees)>2.0
    assert min(shape.distance(Point(p)) for p in tile.benches)>1.0
    for lines in sides:
        for i in range(ceil(lines.length/.20)+1):
            p=lines.interpolate(min(lines.length,i*.20))
            assert shape.distance(p)>1.418
    source=tile.surfaces[1]
    rect=shape.bounds
    rows=[];covered=[];grayarea=0;fragments=0;clean=0
    for i in range(0,len(source),3):
        part=source[i:i+3]
        if (min(p[0] for p in part)>rect[2] or max(p[0] for p in part)<rect[0]
                or min(p[1] for p in part)>rect[3] or max(p[1] for p in part)<rect[1]):continue
        before=Polygon(part)
        assert before.is_valid and before.area>0
        clay=before.intersection(shape)
        if clay.area<2e-8:continue
        # A tiny old face wholly inside the new color still uses the
        # original uncut triangle, avoiding single-face edits near seams.
        if abs(before.area-clay.area)<2e-8:
            records=[(TRI.pack(1,0,0,1,0,0,1),before)]
            clean+=1
        else:
            tail=before.difference(shape)
            records=list(emit(clay,part,1))+list(emit(tail,part,0))
            grayarea+=tail.area
        length=len(records)
        assert 0<length<28,(i//3,length)
        out_area=sum(p.area for _,p in records)
        assert abs(before.area-out_area)<2e-5,(i//3,before.area-out_area)
        assert sum(p.area for _,p in records)-union_all([p for _,p in records]).area<2e-5
        covered.extend(p for raw,p in records if raw[0]==1)
        fragments+=length
        rows.append(ROW.pack(i//3,length)+b''.join(raw for raw,_ in records))
    visual=union_all(covered)
    assert shape.symmetric_difference(visual).area<.002
    # Just one existing colour slot for the extra roughly two hundred
    # faces; unchanged groupings, stock opaque shader and draw calls.
    assert len(rows)<220 and fragments<520 and grayarea>0
    stream=HEADER.pack(b'ZFC1',clear,len(source),len(rows))+b''.join(rows)
    out.write_bytes(gzip.compress(stream,mtime=0,compresslevel=9))
    summary=dict(area=round(shape.area,4),foot_area=round(plaza.area,4),scope=list(rect),old=len(rows),
                 new=fragments,uncut=clean,surface_count=len(source),walk_margin=min(shape.distance(v) for v in sides),
                 nearest_tree=min(shape.distance(Point(p)) for p in tile.trees),
                 nearest_seat=min(shape.distance(Point(p)) for p in tile.benches),
                 old_walk_intersections=[p.intersection(plaza).length for p in sides],
                 symmetric_difference=shape.symmetric_difference(visual).area,sha=hashlib.sha256(out.read_bytes()).hexdigest(),
                 original_area=round(sum(Polygon(source[(i:=ROW.unpack_from(r)[0])*3:i*3+3]).area for r in rows),4))
    if proof:proof.write_text(json.dumps({'metrics':summary,'ring':list(shape.exterior.coords),
            'plaza':way[PLACE][1],'paths':[list(v.coords) for v in sides]},indent=2)+'\n')
    print(json.dumps(summary,indent=2))
if __name__=='__main__':
    cli=ArgumentParser(description=__doc__)
    cli.add_argument('--out',type=Path,default=RESOURCE)
    cli.add_argument('--proof',type=Path)
    a=cli.parse_args();bake(a.out,a.proof)
