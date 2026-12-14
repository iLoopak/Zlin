"""A drivable loop on *existing* asphalt, not a second S3 terrain tile.

--source accepts the Vršava OSM extract (Forest.md) used for the foot layer.
Road/sidewalk masks are then derived from the exact published triangles.
"""
import argparse
import gzip
import json
from itertools import pairwise
from math import ceil
from pathlib import Path
import struct
import numpy as np
from shapely import (
    constrained_delaunay_triangles, contains_xy, distance, get_parts, normalize,
    orient_polygons, points as coordinates, polygons, set_precision, union_all,
)
from shapely.geometry import LineString, Point, Polygon, box
from shapely.ops import linemerge, substring

from forest import RES, read_osm, make, RESTRICT
from slunecna import unpack

HERE=Path(__file__).resolve().parent
SURVEY=HERE/'stredova-drive-source.json.gz'
CONTENT=RES/'StredovaDrive.bytes'
# A shared node graph, in ascending route order. 65645004 is one-way
# from the top of Okružní back toward the two-way spur 286858504.
MAIN=180091722
NORTH=290670366
ONEWAY=65645004
BACK=286858504
LOWER=65625160
SIGNAL=288610100
RETURN=2905363758
ENTER=800430918
FORK=288610213
CROSSINGS = {
    800430992:(MAIN,(766726757,)),
    388170103:(LOWER,(33878417,788743486)),
    800431029:(NORTH,(286856356,)),
    800431011:(ONEWAY,(286856356,)),
    800431066:(BACK,(286856357,)),
}
LIMITS=box(880,1016,1086,1194)
CHART=(880,1016,208,184) # source world origin + pixels, one texel/metre
SLICE=.5 # half-metre SDF lattice, 1/16m stored precision
# Fit a forward path through the surveyed kerb envelopes. Each row is
# approach/exit distance, right offset, then tangent control lengths.
# These alter the proof driver's line only, never the road or the turns.
FILLETS=(
    (9.997,9.991,1.508,.815,4.434,4.965),
    (9.996,9.999,.849,.855,3.641,3.643),
    (8.146,8.139,.651,.650,4.175,4.144),
)
LANE_MARK=0
ZEBRA_MARK=1
TILE_MARK=2

def parse_forest():
    """Only material planes from the installed package, never replace it."""
    with (RES/'VrsavaTrail.bytes').open('rb') as f:
        def read(fmt):return struct.Struct('<'+fmt).unpack(f.read(struct.calcsize('<'+fmt)))
        def n():
            return read('i')[0]
        def points():
            return np.frombuffer(f.read(n()*8),'<f4').astype(float).reshape(-1,2)
        magic,x0,z0,x1,z1=read('4s4i')
        assert magic==b'ZF01'
        w,h=(x1-x0)//4+1,(z1-z0)//4+1
        f.seek(w*h*4,1) # cached height rows are not changed
        for _ in range(n()):read('qf');points()
        points() # existing line-9 runout
        for _ in range(n()):points()
        terrain=[]
        for _ in range(n()):
            x,z=read('2i');f.read(64*64)
            mesh=[points().reshape(-1,3,2)for _ in range(8)]
            if box(x,z,x+64,z+64).intersects(LIMITS):
                terrain.append(mesh)
            for _ in range(n()):read('3fifi')
            for _ in range(n()):read('qifi');points();points()
        assert f.read()==b''
        return terrain

def plane(tiles,window):
    # Union of actual painted-ground triangles. Quantise sub-mm noise
    # only; this does not change vertex data in any existing Unity asset.
    a,b,c,d=window.bounds
    soup=[]
    for src in tiles:
        ok=(src[:,:,0].min(axis=1)<=c)&(src[:,:,0].max(axis=1)>=a)&(
            src[:,:,1].min(axis=1)<=d)&(src[:,:,1].max(axis=1)>=b)
        geoms=polygons(src[ok])
        if len(geoms):soup.extend(set_precision(geoms,.002))
    return union_all(soup).intersection(window).buffer(0)

def existing_surface():
    forest=parse_forest()
    prior=[unpack(n)for n in ('Slope','Slunecna','SlunecnaRunout','OkruzniVista')]
    road=plane([t[3][0]for t in prior]+[t[6]for t in forest],LIMITS)
    foot=plane([t[3][1]for t in prior]+[t[k]for t in forest for k in (4,5)],LIMITS)
    assert road.is_valid and foot.is_valid
    return road,foot

def prepare(raw):
    doc,p,ns,ways,lines=read_osm(raw)
    ids=(MAIN,NORTH,ONEWAY,BACK,LOWER)
    for i in ids:
        t=ways[i][1]
        assert t.get('surface')=='asphalt' and t.get('access') not in RESTRICT
        assert t.get('motor_vehicle') not in RESTRICT and t.get('service') not in ('driveway','parking_aisle')
        assert t.get('highway') in ('tertiary','residential')
        assert (t.get('oneway')=='yes')==(i==ONEWAY)
    assert ways[ONEWAY][0][0]==ENTER and ways[ONEWAY][0][-1]==FORK
    keys={SIGNAL,RETURN,ENTER,FORK}
    assert {SIGNAL}<=set(ways[MAIN][0])&set(ways[LOWER][0])&set(ways[NORTH][0])
    assert {RETURN}<=set(ways[NORTH][0])&set(ways[BACK][0])
    assert {ENTER}<=set(ways[NORTH][0])&set(ways[ONEWAY][0])
    assert {FORK}<=set(ways[ONEWAY][0])&set(ways[BACK][0])
    # Reject a changed source quietly instead of ignoring a turn relation.
    for rel in doc.findall('relation'):
        if rel.find('./tag[@k="type"][@v="restriction"]') is None:continue
        mentions={int(q.get('ref'))for q in rel.findall('member') if q.get('type')=='way'}
        if len(mentions&set(ids))>=2:
            raise ValueError(f'Check local turn restriction {rel.get("id")} manually.')
    out={
        'axes':[(i,list(lines[i].intersection(LIMITS.buffer(18)).coords),
                 ways[i][1].get('name',''),ways[i][1].get('oneway','no'),ways[i][1]['surface'])for i in ids],
        'junctions':[(i,p[i])for i in sorted(keys)],
        'crossings':[],
    }
    for i,(road,links) in CROSSINGS.items():
        t=ns[i]
        assert t.get('highway')=='crossing' and t.get('crossing')=='traffic_signals'
        assert i in ways[road][0]
        ped=linemerge([lines[j]for j in links])
        q=Point(p[i])
        assert ped.distance(q)<.001
        out['crossings'].append((i,road,links,p[i],t.get('tactile_paving')=='yes',t.get('crossing:markings',''),list(ped.coords)))
    blob=json.dumps(out,ensure_ascii=True,separators=(',',':'),sort_keys=True).encode()
    with gzip.GzipFile(SURVEY,'wb',mtime=0)as f:f.write(blob)

def trim(line,a,b):
    f=lambda p: p if isinstance(p,(int,float)) else line.project(Point(p))
    return substring(line,f(a),f(b))

def clean(poly):
    # Snap hundredths only on the navigability mask. Everything baked,
    # including shoulder material and all terrain cells, stays byte-exact.
    return orient_polygons(normalize(set_precision(poly.buffer(0),.005)),exterior_cw=True)

def build():
    road,foot=existing_surface()
    survey=json.loads(gzip.decompress(SURVEY.read_bytes()))
    raw={i:LineString(ps)for i,ps,*_ in survey['axes']}
    nodes={i:p for i,p in survey['junctions']}
    main=raw[MAIN]
    start=main.intersection(LineString([(884,992),(884,1090)]))
    seam=main.intersection(LineString([(900,992),(900,1090)]))
    assert start.geom_type==seam.geom_type=='Point'
    main=trim(main,start.coords[0],nodes[SIGNAL])
    north=trim(raw[NORTH],nodes[SIGNAL],raw[NORTH].project(Point(nodes[ENTER]))+3.0)
    turn=raw[ONEWAY]
    spur=trim(raw[BACK],nodes[FORK],nodes[RETURN])
    approach=trim(raw[LOWER],nodes[SIGNAL],6.1)
    principal=[(MAIN,main,4.87),(NORTH,north,4.86),(ONEWAY,turn,2.77),(BACK,spur,2.77)]
    lane=union_all([g.buffer(r,cap_style='flat',quad_segs=5)for _,g,r in principal]+[
        approach.buffer(3.1,cap_style='flat',quad_segs=5),
        *[Point(nodes[k]).buffer(5.25 if k==SIGNAL else 3.45,quad_segs=7)for k in nodes]
    ])
    drive=clean(road.intersection(lane))
    core=drive.buffer(-.10)
    assert all(core.buffer(.01).covers(trim(g,.20,g.length-.20)) for _,g,_ in principal), 'A selected centreline is not on existing paved road.'
    assert drive.geom_type=='Polygon' and drive.area<3100 and drive.is_valid
    walk_hint=lane.buffer(8.7).intersection(LIMITS)
    walk=clean(foot.intersection(walk_hint).union(drive))
    assert walk.difference(road.union(foot)).area<.23
    crossings=[]
    for i,key,links,q,tactile,marking,ps in survey['crossings']:
        curve=LineString(ps)
        short=curve.intersection(road.intersection(Point(q).buffer(10.2)))
        stretches=[g for g in get_parts(short)if g.geom_type=='LineString' and g.length>2.25 and g.distance(Point(q))<.035]
        if len(stretches)!=1:raise ValueError((i,stretches))
        path=stretches[0]
        assert path.length<12.5
        crossings.append((i,tactile,marking,list(path.coords), list(curve.coords)))
    def rings(g):
        return [(list(p.exterior.coords)[:-1],[list(h.coords)[:-1] for h in p.interiors])
                for p in get_parts(g) if p.geom_type=='Polygon' and p.area>.15]
    support={
        'road':rings(drive),'walk':rings(walk),'asphalt':rings(road),'foot':rings(foot),
        'axisHeading':[(i,list(g.coords),w)for i,g,w in principal],
        'crossings':crossings,'seam':seam.coords[0],'endpoints':nodes,
        'lowerRoad':list(approach.coords),
    }
    forward=bake_turn_route(main,north,turn,spur,nodes)
    support['driveKeys']=forward.tolist()
    support['axes']=principal
    # The walkable branch is continuous modulo the previously published
    # park path. Don't open isolated pockets on the other side of a kerb.
    walk=max(get_parts(walk),key=lambda p:p.area)
    support['walk']=rings(walk)
    support.update(write_asset(road,foot,drive,walk,principal,crossings,forward,survey))
    del support['axes']
    dest=Path('Build/StredovaRoad')
    dest.mkdir(parents=True,exist_ok=True)
    (dest/'plan.json').write_text(json.dumps(support,ensure_ascii=False))
    print(f'S2 seam {seam.coords[0]} drive {drive.area:.1f} m², walk {walk.area:.1f} m², crossing widths {[round(LineString(p).length,2)for i,t,m,p,full in crossings]}')
    return support

def normal(v):
    return v / np.linalg.norm(v,axis=-1,keepdims=True)
def right(v):
    return np.stack((v[...,1],-v[...,0]),axis=-1)
def sample(line,dist):
    return np.asarray([line.interpolate(float(t)).coords[0] for t in dist])
def at(poly,q):
    return contains_xy(poly,q[...,0],q[...,1])
def variable_offset(line,ds,w):
    p=sample(line,ds)
    u=normal(sample(line,np.minimum(line.length,ds+1.55))-sample(line,np.maximum(0,ds-1.55)))
    return p+right(u)*np.broadcast_to(w,(len(ds),))[:,None]
def stations(a,b,step):
    return np.linspace(a,b,max(2,ceil((b-a)/step)+1))
def fillet(p,u,v,cfg):
    t0,t1,s0,s1,c0,c1=cfg
    a=p-u*t0+right(u)*s0
    d=p+v*t1+right(v)*s1
    t=np.linspace(0,1,71)[:,None]
    return (1-t)**3*a+3*(1-t)**2*t*(a+u*c0)+3*(1-t)*t*t*(d-v*c1)+t**3*d
def bake_turn_route(main,north,turn,spur,nodes):
    m,u,o,s=[np.asarray(q.coords) for q in (main,north,turn,spur)]
    entry,fork,back=[np.asarray(nodes[k])for k in (ENTER,FORK,RETURN)]
    a=fillet(entry,normal(entry-u[-3]),normal(o[1]-entry),FILLETS[0])
    b=fillet(fork,normal(fork-o[-2]),normal(s[1]-fork),FILLETS[1])
    c=fillet(back,normal(back-s[-2]),normal(u[0]-back),FILLETS[2])
    def along(g,p): return g.project(Point(p))
    lower=linemerge([main,trim(north,0,along(north,a[0]))])
    assert lower.geom_type=='LineString'
    t=stations(4.5,lower.length-1.35,.70)
    # Enter the near lane then shift gradually to the left approach lane
    # before the one-way triangle. Return on the single downhill lane.
    out=variable_offset(lower,t,3.05-1.54*np.clip((t-(lower.length-46.0))/26.0,0,1))
    w=stations(along(turn,a[-1])+1.55,along(turn,b[0])-1.45,.64)
    one=variable_offset(turn,w,np.linspace(FILLETS[0][3],FILLETS[1][2],len(w)))
    w=stations(along(spur,b[-1])+1.6,along(spur,c[0])-1.6,.64)
    inward=variable_offset(spur,w,np.linspace(FILLETS[1][3],FILLETS[2][2],len(w)))
    down=LineString(list(north.coords)[1::-1]+list(main.coords)[-2::-1])
    w=stations(along(down,c[-1])+1.4,down.length-4.5,.75)
    return_leg=variable_offset(down,w,.651+2.42*np.clip((w-w[0]-2)/19,0,1))
    parts=[out,a,one,b,inward,c,return_leg]
    return sample(LineString(np.concatenate(parts)),stations(0,LineString(np.concatenate(parts)).length,.48))

def validate_route(g,drive):
    v=normal(np.r_[g[1:2]-g[:1],g[2:]-g[:-2],g[-1:]-g[-2:-1]])
    x=np.asarray([2.24,2.24,-2.24,-2.24,2.05,2.05,-2.05,-2.05])
    y=np.asarray([.86,-.86,.86,-.86,1.04,-1.04,1.04,-1.04])
    hull=g[:,None]+v[:,None]*x[None,:,None]+right(v)[:,None]*y[None,:,None]
    test=at(drive.buffer(-.084),hull)
    if not test.all():raise ValueError(f'Route hull off paved road at {g[~test.all(axis=1)]}')
    return LineString(g).length

def field(g,x,z):
    geom=coordinates(x.ravel(),z.ravel())
    d=distance(geom,g.boundary)
    inside=contains_xy(g,x,z).ravel()
    return np.uint8(np.clip(np.rint(np.where(inside,d,-d)*16)+128,0,255)).tobytes()

def write_asset(road,foot,drive,walk,principal,crossings,route,survey):
    length=validate_route(route,drive)
    _,main,_=principal[0]
    _,north,_=principal[1]
    _,one,_=principal[2]
    shapes=[[],[],[]]
    pole=[]
    cross_info=[]
    # Post hardware may have a narrow verge footing, but stays outside
    # the crossing envelope, any live carriageway, and unpaved open country.
    banks=foot.buffer(1.22).difference(road.buffer(.47)).intersection(walk.buffer(2.55))
    def surface_model(g):
        for p in get_parts(g):
            if p.geom_type=='Polygon' and p.area>.0002:
                for t in get_parts(constrained_delaunay_triangles(p)):
                    # Preserve Unity ground winding.
                    yield list(orient_polygons(t,exterior_cw=True).exterior.coords)[:3]
    def segment(a,b,w):
        t=right(normal(b-a))*w*.5
        return Polygon(np.stack((a+t,b+t,b-t,a-t)))
    def stamp(k,geom,target):
        shapes[k].extend(surface_model(geom.intersection(target)))
    def pad(loc,n,kind):
        pole.append((kind,loc,n))
    for ident,tactile,mark,clip,full in crossings:
        g=LineString(clip);h=LineString(full)
        a,b=map(np.asarray,(g.coords[0],g.coords[-1]))
        t=normal(b-a);dn=right(t)
        cross_info.append((ident,list(a),list(b)))
        # Only the tagged zebra gets repeated stripes. Other surveyed crossings
        # are represented by a quiet route marker/stop and a matching crossing head.
        if mark=='zebra':
            for fraction in np.linspace(.075,.925,max(3,round(g.length/.62))):
                p=sample(g,[g.length*fraction])[0]
                stamp(ZEBRA_MARK,segment(p-1.47*dn,p+1.47*dn,.365),road.buffer(-.055))
        else:
            for d in (-1.36,1.36):
                for f in stations(.39,g.length-.39,.92):
                    p=sample(g,[f])[0]+dn*d
                    stamp(ZEBRA_MARK,segment(p-t*.19,p+t*.19,.112),road.buffer(-.04))
        for end,o in ((a,-t),(b,t)):
            location=end+o*.62
            if tactile:
                stamp(TILE_MARK,segment(location-dn*.68,location+dn*.68,.55),foot.difference(road))
            # Both verge positions are evaluated against the surveyed non-road
            # geometry. No bollard grows in the bus lane or foot envelope.
            candidates=[location+dn*side+o*extra for side in (1.63,-1.63,2.00,-2.00,2.48,-2.48)
                        for extra in (.15,.45,.85,1.1)]
            for q in candidates:
                if at(banks,q) and not at(road.buffer(.52),q) and not at(h.buffer(1.21),q):
                    pad(q,-o,0 if not tactile else 1);break
    cross_cut=union_all([LineString(x[3]).buffer(2.52,cap_style='flat')for x in crossings])
    # Match the existing S2 three-lane finish through X914.4. The Středová
    # residential branches explicitly have no lane markings in OSM.
    arterial=linemerge([trim(main, main.project(Point(914.4,1051.29)),main.length),north])
    axial_gap=Point(main.coords[-1]).buffer(7.7)
    divider=road.buffer(-.05).difference(cross_cut.union(axial_gap))
    if arterial.geom_type!='LineString':raise ValueError('Main mark axes did not join.')
    for d,beg,end in ((-4.25,None,None),(-1.575,5.2,12.4),(1.575,3.35,8.8),(4.25,None,None)):
        ss=stations(0,arterial.length,.64)
        poly=variable_offset(arterial,ss,d)
        for i in range(len(ss)-1):
            t=ss[i]
            if beg is not None and t%end>beg:continue
            stamp(LANE_MARK,segment(poly[i],poly[i+1],.154 if abs(d)<2 else .114),divider)
    # One-way regulatory boards are gameplay representations, not claims
    # about the real signpost position (the direction is from surveyed OSM).
    for i,direction,kind in ((0,+1,2),(-1,-1,3)):
        xy=np.asarray(one.coords[i])
        unit=normal(np.asarray(one.coords[i+direction])-xy)
        for f in (4.4,6.0,7.3):
            loc=xy+unit*f
            choices=[loc+right(unit)*d for d in (3.15,-3.15,3.52,-3.52,3.9,-3.90)]
            for q in choices:
                if at(walk.buffer(.85),q) and not at(road.buffer(.5),q):
                    pad(q,-unit,kind);break
            else:continue
            break
    x0,z0,w,h=CHART
    mx,mz=np.meshgrid(x0+np.arange(w)+.5,z0+np.arange(h)+.5)
    red=contains_xy(drive,mx,mz)
    gray=contains_xy(walk,mx,mz)&~red
    maptex=np.where(mx<901,0,np.where(red,137,np.where(gray,54,0))).astype('u1')
    gw,gh=int(w/SLICE)+1,int(h/SLICE)+1
    X,Z=np.meshgrid(x0+np.arange(gw)*SLICE,z0+np.arange(gh)*SLICE)
    all_points=lambda items: np.asarray(items,dtype='<f4').reshape(-1,2)
    with CONTENT.open('wb') as f:
        def emit(fmt,*a):f.write(struct.pack('<'+fmt,*a))
        def coords(seq):
            a=all_points(seq);emit('i',len(a));f.write(a.tobytes())
        emit('4s4i',b'ZJ01',x0,z0,gw,gh)
        f.write(field(drive,X,Z));f.write(field(walk,X,Z));f.write(maptex.tobytes())
        for s in shapes:coords(s)
        emit('i',len(pole))
        for k,pos,face in pole:emit('i4f',k,*pos,*face)
        emit('i',len(cross_info))
        for i,a,b in cross_info:emit('q4f',i,*a,*b)
        coords(list(one.coords));coords(list(principal[3][1].coords));coords(list(north.coords));coords(route)
    print(f'{length:.1f} m verified rounded-body legal route, {len(route)} proof keys; {sum(map(len,shapes))} paint facets, {len(pole)} heads/signs, chart {w}x{h}')
    return {'fixtures':[(k,p.tolist(),f.tolist())for k,p,f in pole],
            'markGeometry':shapes,'routeLength':length}

if __name__=='__main__':
    p=argparse.ArgumentParser()
    p.add_argument('--source',type=Path)
    opt=p.parse_args()
    if opt.source:prepare(opt.source)
    build()
