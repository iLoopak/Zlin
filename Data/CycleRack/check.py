"""Read the deployed mesh and collision footprint against the shipping North tile."""
import gzip
from itertools import combinations
import json
from pathlib import Path
import re
from struct import unpack_from
import sys

import numpy as np
from shapely import LineString, Point, Polygon, box, distance, linestrings, polygons, union_all

DATA = Path(__file__).resolve().parents[1]
sys.path.insert(0,str(DATA/'Shopfronts'))
from lot import Tile, RES

site = Tile('North',extras=True)
src = RES.parent/'Scripts'
north = (src/'North.cs').read_text()
assert north.count('InstallCycleRacks();')==1
family = (src/'CycleRacks.cs').read_text()
assert family.count('AppendKit("CycleRack",source)')==1
placement = re.search(r'Block\(([^)]+)\)',family)
x,z,width,depth = map(float,placement[1].replace('f','').split(','))
stand = box(x-width/2,z-depth/2,x+width/2,z+depth/2)

raw = (RES/'CycleRack.bytes').read_bytes()
sig,n,count = unpack_from('<4sii',raw)
assert sig==b'ZCK1' and 0<n<65000 and 0<count<=24000 and count%3==0
assert len(raw)==12+32*n+4*count
v = np.frombuffer(raw,'<3f4, <3f4, 4u1, <f4',n,12)
pos,norm,ink = v['f0'].astype(float),v['f1'],v['f2']
tris = np.frombuffer(raw,'<u4',count,12+32*n).reshape(-1,3)
assert tris.max()<n and len(np.unique(tris))==n
assert np.isfinite(pos).all() and np.allclose(np.linalg.norm(norm,axis=1),1,atol=.0002)
assert set(ink[:,3])=={0,8} and not np.any(v['f3'])
a,b,c = pos[tris].transpose(1,0,2)
cross = np.cross(b-a,c-a)
assert (np.einsum('ij,ij->i',cross,norm[tris[:,0]])>1e-10).all()
assert np.all(abs(pos[:,0]-x)<=width/2) and np.all(abs(pos[:,2]-z)<=depth/2)
assert np.unique(np.floor(pos[:,[0,2]]/64),axis=0).shape[0]==1
height = np.array([y-site.grade(u,w)-.1 for u,y,w in pos])
assert height.min()>-.006 and 1.08<height.max()<1.2
tyre = (ink[:,:3]==[0x24,0x26,0x32]).all(axis=1)
for dx in (-1.605,-.525,.525,1.605):
    wheel = tyre & (height<.75) & (abs(pos[:,0]-x-dx)<.39) & (abs(pos[:,2]-z)<.03)
    assert abs(height[wheel].min())<.002 and .697<height[wheel].max()<.703
    assert .698<np.ptp(pos[wheel,0])<.702
    # Each spoke spans the open annulus from hub to rim, with three sides.
    hub = (pos[wheel,:2].max(axis=0)+pos[wheel,:2].min(axis=0))/2
    radii = np.linalg.norm(pos[:,:2]-hub,axis=1)[tris]
    spokes = (radii.min(axis=1)<.035) & (abs(radii.max(axis=1)-.297)<.008)
    assert spokes.sum()==16*6
for dx in (-1.425,-.705,.705,1.425):
    foot = (abs(pos[:,0]-x-dx)<.09) & (abs(pos[:,2]-z-.153)<.09)
    assert -.006<height[foot].min()<0
print(f'CycleRack: {n} vertices, {count//3} tris, {len(raw)} bytes, 1 tile, four tyres and four bases grounded')

def gap(name, features, required):
    clearance = distance(stand,features).min()
    assert clearance>required,(name,clearance)
    print(f'{name}: {clearance:.3f} m from block (required > {required} m)')

road,paving,parking,grass = [polygons(np.array(layer).reshape(-1,3,2)) for layer in site.layers]
assert union_all(paving[distance(stand,paving)<.01]).covers(stand)
gap('building incl. allowance for projecting sills',[Polygon(p[2]) for p in site.lots.values()],.226)
gap('road',road,1.05)
gap('parking',parking,1.05)
gap('kerb',linestrings(np.array(site.curb).reshape(-1,2,2)),.09)
gap('grass',grass,0)
gap('trees and seats',[box(u-1,w-.31,u+1,w+.31) for u,w in site.trees+site.seats],.37)

# Protect the full 1.34 m half-width in north.py plus a pedestrian radius.
_,ways,_ = json.loads(gzip.decompress((DATA/'Survey/north.json.gz').read_bytes()))
paths = [LineString(coords) for kind,coords in ways.values()
         if kind in ('footway','pedestrian','steps','path','cycleway')]
gap('nearest mapped walking or cycling axis',paths,1.34+.37)
gap('entrance approach',LineString(ways['1270201707'][1]),1.34+.37)
gap('platform axis',LineString([(97,249.6),(207,249.6)]),.37)
gap('platform crowd envelope',box(148-34.5,257.9-5.9,148+34.5,257.9+5.9),.37)
loop = (src/'NorthCheck.cs').read_text().split('factoryLoop={')[1].split('};')[0]
points = [tuple(map(float,p.replace('f','').split(','))) for p in re.findall(r'new\(([^)]+)\)',loop)]
gap('NorthCheck drive',LineString(points),1.05)
print('PASS: full static footprint on North paving and clear of routes')

# AppendKit remaps in first-use order. Preserve three disjoint draw ranges.
assert (n,count,len(raw))==(20244,21384,733356)
assert np.all(np.diff(np.unique(tris,return_index=True)[1])>0)
ranges = [(0,2331,0,2412),(2331,10610,2412,11166),(10610,n,11166,count)]
for lo,hi,start,end in ranges:
    assert np.array_equal(np.unique(tris.ravel()[start:end]),np.arange(lo,hi))
    if lo:
        assert f'Bike({lo},{hi},{start},{end},' in family
assert pos[:2331,2].min()>z+.06 and pos[2331:10610,0].max()<x<pos[10610:,0].min()

def drive(filename, field):
    route = (src/filename).read_text().split(field+'={')[1].split('};')[0]
    return LineString([tuple(map(float,p.replace('f','').split(',')))
                       for p in re.findall(r'new\(([^)]+)\)',route)])

def obstacles(tile, region):
    ways = json.loads(gzip.decompress((DATA/'Survey'/f'{region}.json.gz').read_bytes()))[1]
    # Area polygons are the aprons themselves. Preserve every linear path,
    # including cycleways, steps and the entry corridors into the cinema.
    routes = [LineString(coords) for kind,coords,*meta in ways.values()
              if kind in ('footway','pedestrian','steps','path','cycleway','platform','corridor')
              and (not meta or not meta[1])]
    road,paving,parking = [polygons(np.array(layer).reshape(-1,3,2)) for layer in tile.layers[:3]]
    return paving, {
        'path':(routes,1.4+.37), 'road':(road,1.08), 'parking':(parking,1.08),
        'kerb':(linestrings(np.array(tile.curb).reshape(-1,2,2)),.095),
        'parcel':([Polygon(lot[2]) for lot in tile.lots.values()],.95),
        'seats/trees':([box(u-1,w-.31,u+1,w+.31) for u,w in tile.trees+tile.seats],.37),
        'drive':([drive('NorthCheck.cs','factoryLoop'),drive('CentreCheck.cs','centreLoop')],1.08),
        'crowd':([box(u-w/2,v-d/2,u+w/2,v+d/2) for u,v,w,d in
                  [(260,245,39,2.1),(148,257.9,69,11.8),(746,191,16,19),
                   (792,193,12,15),(495,119,24,1.7)]],.37),
        'event':(box(730,170,786,215),1.08)
    }

centre = Tile('Centre',extras=True)
tiles = {'UTB':site,'Kongresové centrum':centre,'Sad Svobody':centre,'Kino':centre}
checks = {site:obstacles(site,'north'),centre:obstacles(centre,'centre')}
placements = re.findall(r'Place\("([^"]+)",([^)]*)\);',family)
assert len(placements)==4 and set(dict(placements))==set(tiles)
anchors = [Point(x,z)]
paints = {0x207579,0xd79540}
total = 0
for name,args in placements:
    u,w,turn,diamond,step = args.split(',')
    u,w = float(u.rstrip('f')),float(w.rstrip('f'))
    turn,diamond,step = int(turn),int(diamond,0),int(step,0)
    assert turn in (0,1,2)
    assert min(distance(Point(u,w),anchors))>90
    anchors.append(Point(u,w))
    for color in (diamond,step):
        if color:
            assert color not in paints
            paints.add(color)
    tile = tiles[name]
    paving,limits = checks[tile]
    # Test the entire enclosing rectangle, including unused space in single bays.
    area = box(u-2,w-.32,u+2,w+.32) if turn!=1 else box(u-.32,w-2,u+.32,w+2)
    assert union_all(paving[distance(area,paving)<.01]).covers(area),name
    gaps = {}
    for key,(items,minimum) in limits.items():
        gaps[key] = distance(area,items).min()
        assert gaps[key]>minimum,(name,key,gaps[key])
    # Wheel contacts are a metre apart. Check the grade along each bicycle
    # against the straight line joining its contacts, including tyre overhang.
    for offset,paint in [(-1.065,diamond),(1.065,step)]:
        if not paint:
            continue
        def grade(q):
            a = q+(-offset if diamond and step else offset)
            return tile.grade(u+a*(1-turn),w-(a if turn==1 else 0))
        left,right = grade(-.54),grade(.54)
        assert abs(right-left)<.06
        assert max(abs(grade(q)-(left+(right-left)*(q+.54)/1.08))
                   for q in np.linspace(-.9,.9,41))<.01
    tris_here = sum((last-first)//3 for (_,_,first,last),used in zip(ranges,(True,diamond,step)) if used)
    total += tris_here
    print(f'{name}: {tris_here} tris, path {gaps["path"]:.2f} m, road {gaps["road"]:.2f} m, crowd {gaps["crowd"]:.2f} m')
assert total==15864 and len(paints)==6
# A solid parcel intervenes even on the shortest ground-level sightline.
walls = [Polygon(lot[2]) for tile in checks for lot in tile.lots.values()]
for a,b in combinations(anchors,2):
    line = LineString([a,b])
    assert any(line.intersection(wall).length>2 for wall in walls),(a,b)
print('PASS: five separate sites, four additional bicycles, one packed mesh')
