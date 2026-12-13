"""Cook one connected OSM walking ribbon on ČÚZK DMR. No runtime download.

Refresh with --source DIR (forest.osm, dmr5g.tif, dmp1g.tif), otherwise use
the derived, de-identified survey in this directory. See Forest.md.
"""
import argparse
import gzip
import json
from collections import defaultdict
from itertools import pairwise
from math import floor, ceil, hypot, cos, sin
from pathlib import Path
import struct
import numpy as np
from PIL import Image
from shapely import (box, contains_xy, distance, get_parts, orient_polygons, points, union_all)
from shapely.geometry import LineString, Point, Polygon
from shapely.ops import polygonize

from slunecna import RES, unpack
from centre import write
from north import triangles, chunks, ET, tags, gps, xy, Transformer

HERE = Path(__file__).resolve().parent
SURVEY = HERE/'forest-survey.json.gz'
PACK = RES/'VrsavaTrail.bytes'
TILE = 64
OLD_TILES = ('Slope', 'Slunecna', 'SlunecnaRunout', 'OkruzniVista')
# Ordered sections; the IDs are actual shared OSM nodes, not guesses from
# proximity of line ends. Assumed cosmetic widths never create a new link.
LEGS = (
    (65655729,388170157,450194618), (65655678,450194618,388170153),
    (33878417,388170153,388170103), (788743486,388170103,840190172),
    (33878402,840190172,803771413), (66310955,803771413,392491663),
    (34225469,392491663,463177392), (38958606,463177392,463177400),
    (175852440,463177400,1864115183), (1098592860,1864115183,10058952130),
    (1098592848,10058952130,10058952131), (1098592849,10058952131,10058952135),
    (1098592850,10058952135,463177406), (506097330,463177406,1864115187),
    (506097331,1864115187,463177412), (58720633,463177412,727654346),
    (506097326,727654346,392491585), (506097327,392491585,727654145),
    (178943506,727654145,727683447), (58723862,727683447,727729863),
    (111734652,727729863,1272283903),
)
WALK = ('path','footway','cycleway','steps','pedestrian')
DRIVE = {'tertiary':8., 'secondary':8.6, 'unclassified':5., 'residential':4.8, 'service':3.3}
HARD = ('asphalt','concrete','concrete:plates','paving_stones','sett','paved')
RESTRICT = ('no','private','customers','permit','destination')
PARKS = {58711751,58711746}
MAIN_HOLLOWS = {26400,58721100}
ALL_OPS = 'forest ground dirt verge stones foot asphalt water'.split()
EARTH, WOOD, SOIL, GRASS, STONE, FOOT, ROAD, WATER = range(len(ALL_OPS))
WIDTH = {'path':1.32,'footway':2.,'cycleway':3.15,'steps':1.76,'pedestrian':3.8,'track':3.1}

def polygon(coords):
    return Polygon(coords).buffer(0) if len(coords)>=4 and coords[0]==coords[-1] else Polygon()

def linestr(seq):
    return LineString(seq)

def spec(t, oldjoin=False):
    h = t.get('highway')
    s = t.get('surface','')
    w = WIDTH.get(h,DRIVE.get(h,0))
    if h in DRIVE:
        try: count=int(t.get('lanes','0'))
        except ValueError: count=0
        if count>0:w=count*3.15
        elif oldjoin:w=6.5 if h in ('tertiary','secondary') else 4.1 if h=='service' else 5.2
    if oldjoin and h in WALK:w=1.6 if h=='path' else 2.8
    try:
        wx=float(t.get('width','0'))
        if not oldjoin and .6<=wx<=16:w=wx
    except ValueError:
        pass
    if h in DRIVE: return ROAD,w
    if h in WALK or h=='track':
        if s in HARD: return (FOOT if s in ('asphalt','concrete') else STONE), w
        if h in ('steps','cycleway'): return STONE,w
        return SOIL,w
    return None

def collision_radius(way_id):
    # An authored foot-only exploration envelope, not map access metadata.
    return 7.6 if way_id in (178943506,58723862,111734652) else 2.6

def read_osm(f):
    r = ET.parse(f).getroot()
    nodes = {int(n.get('id')): tuple(round(x,4) for x in xy(float(n.get('lon')), float(n.get('lat'))))
             for n in r.findall('node')}
    n_tags = {int(n.get('id')): tags(n) for n in r.findall('node') if tags(n)}
    ways = {int(w.get('id')): ([int(n.get('ref')) for n in w.findall('nd')], tags(w)) for w in r.findall('way')}
    lines = {i: linestr([nodes[n] for n in ns]) for i,(ns,t) in ways.items() if len(ns)>1}
    return r,nodes,n_tags,ways,lines

def prepare(src, old):
    doc, nodes, n_tags, ways, lines = read_osm(src/'forest.osm')
    axes, legal = [], []
    for i,begin,end in LEGS:
        ns,t = ways[i]
        assert t.get('highway') in WALK+('track',) and t.get('foot') not in RESTRICT
        assert t.get('access') not in RESTRICT and t.get('area')!='yes' and t.get('tunnel')!='yes'
        a,b = ns.index(begin),ns.index(end)
        ps = [nodes[n] for n in (ns[a:b+1] if a<b else ns[b:a+1][::-1])]
        axes += [(i,begin,end,ps)]
        legal += [linestr(ps).buffer(collision_radius(i))]
    axis = linestr([p for j,(_,_,_,ps) in enumerate(axes) for p in (ps if j==0 else ps[1:])])
    # The old bus wrap was outside S2's camera, but inside the new
    # crossing's. Extend only the visual runout onto the real turn, with
    # an authored lane fillet and no new service/stop. The end sits below
    # the viewpoint more than 120 m from all foot routes.
    junction=np.array(nodes[ways[180091722][0][-1]])
    prev=np.array(nodes[ways[180091722][0][-2]])
    south=np.array([p for p in lines[65625160].coords if p[0]>=junction[0]-.003])
    if np.linalg.norm(south[0]-junction)>.01:south=south[::-1]
    incoming=junction-prev
    incoming=incoming/np.linalg.norm(incoming)
    outgoing=south[1]-junction
    outgoing=outgoing/np.linalg.norm(outgoing)
    right=lambda t:np.array((t[1],-t[0]))
    qa,qb=junction+2.37*right(incoming),junction+1.57*right(outgoing)
    mid=qa+incoming*np.linalg.solve(np.stack((incoming,-outgoing),axis=1),qb-qa)[0]
    start,thru=qa-7.5*incoming,qb+9.75*outgoing
    runout=[]
    for f in np.linspace(0,1,11):
        runout.append(tuple((1-f)**2*start+2*f*(1-f)*mid+f*f*thru))
    last=south[5]+.34*(south[6]-south[5])
    spine=[*south[2:6],last]
    for i,pt in enumerate(spine):
        dd=spine[min(i+1,len(spine)-1)]-(south[1] if i==0 else spine[i-1])
        runout.append(tuple(pt+1.57*right(dd/np.linalg.norm(dd))))
    tail=LineString(runout)
    drape=union_all([lines[i].buffer(w*.5+.17)for i,w in [(180091722,10.4),(65625160,4.8)]])
    assert drape.covers(tail) and axis.distance(Point(runout[-1]))>120
    vista = axis.buffer(114, quad_segs=12).union(tail.buffer(16,quad_segs=7))
    coverage = union_all([box(*s[0]) for s in old])
    apron = vista.difference(coverage)
    # DMR sampled on the original 4 m diagonal; legacy heights have precedence
    # right through the shared row. Raster is projected, not a local fake hill.
    x0,z0,x1,z1 = [int(f(v/4)*4) for f,v in zip((floor,floor,ceil,ceil),apron.bounds)]
    X,Z = np.meshgrid(np.arange(x0,x1+1,4),np.arange(z0,z1+1,4))
    tf = Transformer.from_crs(4326,3857,always_xy=True)

    def rasterio(path):
        image = Image.open(path)
        assert image.size==(1750,1250) and image.tag_v2[33922][3:5]==(1965700.,6316800.) and image.tag_v2[33550][:2]==(2.,2.)
        grid = np.asarray(image).astype(float)
        assert grid.min()>190 and grid.max()<500 and np.isfinite(grid).all()
        def sample(x,z):
            e,n = tf.transform(*gps(x,z))
            u,v = (e-1965700)*.5-.5, (6316800-n)*.5-.5
            assert np.min(u)>=0 and np.max(u)<1749 and np.min(v)>=0 and np.max(v)<1249
            a,b = np.floor(u).astype(int), np.floor(v).astype(int)
            u,v = u-a,v-b
            return (1-v)*((1-u)*grid[b,a]+u*grid[b,a+1])+v*((1-u)*grid[b+1,a]+u*grid[b+1,a+1])
        return sample

    terrain = rasterio(src/'dmr5g.tif')
    surface = rasterio(src/'dmp1g.tif')
    H = np.around(terrain(X,Z)-227,3)
    # Test independently against the actual packed old corner sample, not the
    # older raw raster. Retain all touching edges and the tile intersections.
    for (a,b,c,d), old_h, *_ in old:
        lo,hi,bot,top = max(x0,a), min(x1,c), max(z0,b), min(z1,d)
        if lo<=hi and bot<=top:
            H[(bot-z0)//4:(top-z0)//4+1,(lo-x0)//4:(hi-x0)//4+1] = old_h[(bot-b)//4:(top-b)//4+1,(lo-a)//4:(hi-a)//4+1]

    # Branch footprints are retained for context; nowhere does a visible
    # service/track become a playable road. Planned/construction highways
    # and old disconnected notes do not generate surfaces.
    layers = defaultdict(list)
    woods, ponds, lots, fences, solid = [], [], [], [], []
    old_ids = {d[0] for tile in old for d in tile[2]}
    road_rows = []
    for i,(_,t) in ways.items():
        g=lines.get(i)
        if g is None or not g.intersects(vista): continue
        coords = list(g.coords)
        if t.get('natural')=='wood' or t.get('landuse')=='forest':
            woods.append((i,polygon(coords)))
        if t.get('natural')=='water' or t.get('waterway') in ('riverbank','ditch','stream'):
            p = polygon(coords) if t.get('natural')=='water' or t.get('waterway')=='riverbank' else g.buffer(.48)
            underground=t.get('tunnel','no')!='no' or t.get('layer','0').strip().startswith('-')
            ponds.append((i,p,underground))
        if t.get('barrier') in ('fence','wall'):
            fences.append((i,g))
        if i in PARKS or t.get('amenity') in ('school','kindergarten') or t.get('leisure') in ('pitch','swimming_pool'):
            p=polygon(coords)
            # Playground/pool/school grounds are not unlocked by passing near
            # their perimeter; fenced private open spaces stay scenery.
            if i not in PARKS and not p.is_empty: solid.append((i,p))
        if t.get('access') in RESTRICT and t.get('area')=='yes':
            p=polygon(coords)
            if not p.is_empty: solid.append((i,p))
        if t.get('building') and t.get('building')!='roof' and i not in old_ids:
            p=polygon(coords)
            if p.is_empty or p.area<9 or not p.intersects(apron):continue
            for poly in get_parts(p.difference(coverage)):
                if poly.geom_type!='Polygon' or poly.area<9 or not apron.covers(poly):continue
                poly=orient_polygons(poly,exterior_cw=True)
                try:lv=int(float(t.get('building:levels','0')))
                except ValueError:lv=0
                rp=poly.representative_point()
                y=float(terrain(rp.x,rp.y))
                dm=float(surface(rp.x,rp.y))-y
                home=t.get('building') in ('house','detached','semidetached_house','residential')
                lv=min(15,max(1,lv or int(max(dm,3.)/3+.5)))
                ht=max(2.7,min(lv*3.25+3.1,max(dm,lv*2.85)))
                material = 0 if lv>5 else (1 if home else 2)
                lots.append((i,material,round(y-227+ht,3),lv,poly))
        h=t.get('highway')
        spec0=spec(t,oldjoin=g.intersects(coverage.boundary))
        if spec0 is None or t.get('tunnel')=='yes' or t.get('bridge')=='yes' or t.get('layer') not in (None,'0'):
            continue
        l,w=spec0
        # A grass path remains a walked stripe, not asphalt. Shapes are
        # authored widths, constrained by real survey centrelines.
        s = polygon(coords) if t.get('area')=='yes' else g.buffer(w*.5,quad_segs=4)
        if s.intersects(apron):
            layers[l].append(s)
            if l==ROAD: road_rows.append((i,h,t.get('surface',''),t.get('access','')))

    for rel in doc.findall('relation'):
        t=tags(rel)
        if t.get('natural')!='wood' and t.get('landuse')!='forest':continue
        ms=rel.findall('member')
        def assemble(role):
            return union_all(list(polygonize([lines[int(m.get('ref'))] for m in ms
                             if m.get('role')==role and int(m.get('ref')) in lines])))
        shape=assemble('outer').difference(assemble('inner'))
        if shape.intersects(vista):woods.append((int(rel.get('id')),shape))
    wood = union_all([p.intersection(vista) for _,p in woods if not p.is_empty])
    assert MAIN_HOLLOWS <= {i for i,p in woods if not p.is_empty}
    layer = {i: union_all(ds).intersection(apron) for i,ds in layers.items()}
    water = union_all([p for _,p,underground in ponds if not underground]).intersection(apron)
    # Reserve the same canopy slots from the original metadata for this
    # surgical surface correction: no replanting along the buried creek.
    riparian=union_all([p for _,p,_ in ponds]).intersection(apron)
    close = union_all(legal)
    # Restrict nearby off-trail polygons explicitly. A mapped public path
    # may brush a tagged park facility boundary but never enters its fenced
    # interior; fail the authoring step if the selected route actually does.
    solid0=union_all([p for _,p in solid if p.intersects(close)])
    fence0=union_all([p.buffer(.16,quad_segs=2) for _,p in fences if p.intersects(close)])
    denied=union_all((solid0, fence0, water)).intersection(close)
    assert axis.intersection(denied).length<.2, 'selected route unexpectedly in closed area'
    assert all(p.buffer(-.11).disjoint(axis) for _,_,_,_,p in lots), 'route pierces a building'
    play=close.difference(denied)
    shade=wood.buffer(.8).intersection(apron)
    plantFree=apron.difference(union_all([*(v.buffer(1.05) for v in layer.values()),
                                          *(p.buffer(1.4) for _,_,_,_,p in lots),riparian.buffer(1.7)]))
    rough=union_all([LineString(ps) for i,_,_,ps in axes if i in (178943506,58723862,111734652)])
    # Stratified jittered points with DMP plausibility, mixed ages and a
    # gradually thinned verge. Selection and size derive from coordinates
    # and the DSM, not an arbitrary global stream consumed by other blocks.
    rng=np.random.default_rng(945261)
    candidates=[]
    for kz in np.arange(z0+4,z1,7.2):
        for kx in np.arange(x0+4,x1,7.2):
            x,z=np.array((kx,kz))+rng.uniform(-1.75,1.75,2)
            if not apron.covers(Point(x,z)):continue
            candidates.append((x,z))
    xx,zz=np.transpose(np.array(candidates))
    mask=contains_xy(plantFree,xx,zz)
    xx,zz=xx[mask],zz[mask]
    heights=surface(xx,zz)-terrain(xx,zz)
    d=distance(rough,points(xx,zz))
    iswood=contains_xy(wood,xx,zz)
    p0=points(xx,zz)
    gap=distance(axis,p0)
    crowns=[]
    for x,z,h,g,q,inwood in zip(xx,zz,heights,gap,d,iswood):
        dense=inwood and q<42
        if g<2.25 or h<(2.15 if inwood else 5.3) or h>37: continue
        chance=(.81 if dense else .43) if inwood else (.38 if g<46 else .19)
        chance *= .74+.26*sin(x*.056+cos(z*.026))
        if rng.random()>chance: continue
        profile=int(rng.choice((0,1,2), p=(.62,.29,.09) if inwood else (.55,.33,.12)))
        canopy=float(np.clip(h*.78+rng.uniform(-1.1,1.3),3.7,16.3))
        # One collision cylinder at the depicted trunk, never at foliage
        # or on the path’s open walking body.
        crowns.append((round(x,3),round(z,3),round(canopy,2),profile,round(float(rng.random()),4),int(g<8.5)))

    def geom(p):
        return [(list(q.exterior.coords),[list(r.coords) for r in q.interiors])
                for q in get_parts(p) if q.geom_type=='Polygon' and q.area>1e-6]
    data = [
        H.tolist(),
        {'bounds':(x0,z0,x1,z1),'axis':axes,'apron':geom(apron),'play':geom(play),
         'closed':geom(denied),'runout':runout,'layers':[(i,geom(g)) for i,g in sorted(layer.items())],
         'woods':geom(shade),'woodIDs':sorted(int(i) for i,p in woods if not p.is_empty and p.intersects(vista)),
         'water':geom(water),'lots':[(i,v,h,n,geom(g)) for i,v,h,n,g in lots],
         'crowns':crowns,'mappedRoads':sorted(road_rows),
         'junctions': [(i,nodes[i]) for i in [388170103,840190172,727654145,727729863,1272283903]],
         'halfWidths': [(i,collision_radius(i)) for i,_,_,_ in axes],
         'featureNotes': {str(i):{k:ways[i][1].get(k,'') for k in ('highway','surface','tracktype','area','access','foot')}
                          for i,_,_,_ in axes}
        }, {}
    ]
    write(SURVEY, data)

def make(shape):
    return union_all([Polygon(p,h) for p,h in shape])

def tessellate(surface, g):
    if g.is_empty: return []
    cs=chunks(surface,g)
    return [p for q in cs if q.geom_type=='Polygon' and q.area>1e-6 for p in triangles(q)]

def trim_stredova_landing(layers):
    # OSM 286856356 is the asphalt crossing, not the paved park apron.
    # Its terminal point is shared with paved link 286856355. Intersect
    # only the cap beyond that point with the already surveyed paving.
    approach, end = (1064.0611, 1170.6039), (1074.0083, 1164.2656)
    s = LineString([approach, end])
    rounded = s.buffer(1.4, quad_segs=4)
    flat = s.buffer(1.4, quad_segs=4, cap_style='flat')
    cap = min(get_parts(rounded.difference(flat)), key=lambda g: g.distance(Point(end)))
    overlap = cap.intersection(layers[FOOT]).intersection(layers[STONE])
    # Do not silently relocate the intersection after an updated survey.
    assert 2.98 < cap.area < 3.03 and cap.difference(overlap).area < .001, \
        'Středová: review the paved park landing after the survey changed'
    layers[FOOT] = layers[FOOT].difference(overlap)


def pack():
    H, spec, _ = json.loads(gzip.decompress(SURVEY.read_bytes()))
    x0,z0,x1,z1=spec['bounds']
    grid=np.asarray(H,dtype='<f4')
    assert grid.shape==((z1-z0)//4+1,(x1-x0)//4+1)
    axes=spec['axis']
    axis=LineString([p for j,(_,_,_,ps) in enumerate(axes) for p in (ps if not j else ps[1:])])
    apron,play,closed,wood,water=map(make,[spec[k]for k in ('apron','play','closed','woods','water')])
    lots=[(i,v,h,n,g) for i,v,h,n,s in spec['lots'] for g in get_parts(make(s))]
    layers={**{int(i):make(g)for i,g in spec['layers']},WOOD:wood,WATER:water}
    trim_stredova_landing(layers)
    priority = WATER,ROAD,FOOT,STONE,SOIL,WOOD,GRASS
    remaining=apron
    partitions={}
    for i in priority:
        surface=remaining.intersection(layers.get(i,apron))
        partitions[i]=surface
        remaining=remaining.difference(surface)
    assert remaining.area<.012
    treeTiles=defaultdict(list)
    for x,z,h,profile,variant,collision in spec['crowns']:
        treeTiles[(floor(x/TILE)*TILE,floor(z/TILE)*TILE)].append((x,z,h,profile,variant,collision))
    lotTiles=defaultdict(list)
    for lot in lots:
        g=lot[-1];p=g.representative_point()
        lotTiles[(floor(p.x/TILE)*TILE,floor(p.y/TILE)*TILE)].append(lot)
    sections=[]
    # Piecewise-linear grid invariant at each diagonal and tile join.
    for P in range(floor(x0/TILE)*TILE,x1,TILE):
        for Q in range(floor(z0/TILE)*TILE,z1,TILE):
            b=box(P,Q,P+TILE,Q+TILE)
            area=apron.intersection(b)
            if area.area<.001:continue
            cells=[]
            for x in range(P,P+TILE,4):
                for z in range(Q,Q+TILE,4):
                    if not area.intersects(box(x,z,x+4,z+4)):continue
                    a,c=(x+4,z),(x,z+4)
                    cells.extend((Polygon([(x,z),a,c]),Polygon([(x+4,z+4),c,a])))
            tris={i:tessellate(cells, g.intersection(b)) for i,g in partitions.items() if g.intersects(b)}
            assert sum(len(v)for v in tris.values())<=21000
            chart=np.zeros((TILE,TILE),dtype='uint8')
            gx,gz=np.meshgrid(np.arange(P+.5,P+TILE),np.arange(Q+.5,Q+TILE))
            labels={ROAD:137,FOOT:54,STONE:54,SOIL:36,WOOD:27,GRASS:27,WATER:88}
            for i,g in partitions.items():
                m=contains_xy(g.intersection(b),gx,gz)
                chart[m]=labels[i]
            walk=contains_xy(play,gx,gz)
            # Color actual walk access, not all land in sight. The visually
            # rendered but inaccessible roads get a quiet grey hierarchy.
            chart[((chart==137)|(chart==54)|(chart==36))&~walk]=35
            chart[walk&(chart==27)]=50
            for lot in lotTiles[P,Q]:
                chart[contains_xy(lot[-1],gx,gz)]=80
            # Legacy sheet stays untouched; only add alpha where the route
            # crosses the old play boundary within its existing vista.
            chart[walk&(chart==0)&(gx>900)]=54
            sections.append((P,Q,chart,tris,treeTiles[P,Q],lotTiles[P,Q]))
    # Include chart-only sheets over the clipped old sightline at S2/S3.
    installed={(x,z)for x,z,*_ in sections}
    for P in range(floor(x0/TILE)*TILE,x1,TILE):
        for Q in range(floor(z0/TILE)*TILE,z1,TILE):
            b=box(P,Q,P+TILE,Q+TILE)
            if (P,Q) in installed or not play.intersects(b):continue
            gx,gz=np.meshgrid(np.arange(P+.5,P+TILE),np.arange(Q+.5,Q+TILE))
            m=contains_xy(play,gx,gz)&(gx>900)
            if not m.any():continue
            chart=np.zeros((TILE,TILE),dtype='uint8');chart[m]=54
            sections.append((P,Q,chart,{},[],[]))
    with PACK.open('wb') as f:
        def put(fmt,*v): f.write(struct.pack('<'+fmt,*v))
        def pts(ps):
            ps=list(ps);put('i',len(ps))
            for p in ps:put('2f',*p)
        put('4s4i',b'ZF01',x0,z0,x1,z1)
        f.write(grid.tobytes())
        put('i',len(axes))
        for way,_,_,ps in axes:
            put('qf',way,collision_radius(way));pts(ps)
        pts(spec['runout'])
        rings=[]
        for g in get_parts(closed):
            if g.is_empty or g.geom_type!='Polygon':continue
            g=g.simplify(.075)
            if g.area>.03: rings.append(g.exterior.coords[:-1])
        put('i',len(rings))
        for r in rings:pts(r)
        put('i',len(sections))
        for P,Q,chart,ts,crowns,lots0 in sorted(sections,key=lambda s:(s[0],s[1])):
            put('2i',P,Q);f.write(chart.tobytes())
            for i in range(len(ALL_OPS)):pts(ts.get(i,[]))
            put('i',len(crowns))
            for p in crowns:put('3fifi',*p)
            put('i',len(lots0))
            for id,kind,top,lv,g in lots0:
                put('qifi',id,kind,top,lv);pts(g.exterior.coords[:-1]);pts(triangles(g))
    print(f'{axis.length:,.2f}m, {apron.area:,.0f}m², {len(sections)} chunks, {sum(len(s[4])for s in sections)} crowns, '
          f'{sum(len(v)//3 for s in sections for v in s[3].values())} ground triangles, {PACK.stat().st_size:,} bytes.')

if __name__=='__main__':
    args=argparse.ArgumentParser()
    args.add_argument('--source',type=Path)
    folder=args.parse_args().source
    if folder:prepare(folder,[unpack(n) for n in OLD_TILES])
    pack()
