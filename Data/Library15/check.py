"""Check packed geometry, grade and routes against the same North tile used by SurveyBlock."""
import gzip
import json
from pathlib import Path
import sys
from struct import unpack_from
import numpy as np
from shapely import LineString, MultiPoint, Polygon, box, distance, polygons, union_all

DATA = Path(__file__).resolve().parents[1]
sys.path.insert(0,str(DATA/'Shopfronts'))
from lot import Edge, Tile, RES

tile = Tile('North',extras=True)
wall = Edge(tile,55729309,0)
top,levels,ring,_ = tile.lots[55729309]
assert levels==6 and abs(top-16.1)<.01 and abs(wall.floor+10.6509)<.01
assert np.allclose(ring[:2],[(199.0991,275.8602),(106.606,276.8916)],rtol=0,atol=.001)
pitch = wall.width/round(wall.width/6.15)
axis = 6.5*pitch
grade = wall.grade(axis)
print(f'Bay axis {wall.xy(axis)}, grade {grade:.4f}, platform {grade+.1:.4f}')
# SurveyBlock clips one low window. The next sill and the header must not touch.
storey = (top-wall.floor-.61)/levels
visible = []
for k in range(levels):
    y = top-.49-(k+.5)*storey
    half = min(.36*storey,y-grade-.31)
    if half>=.295:
        visible.append((k,y-half-.055,y+half))
assert visible[-1][0]==4 and visible[-1][2]<-1.35<visible[-2][1]

raw = (RES/'LibraryEntry.bytes').read_bytes()
magic,n,m = unpack_from('<4sii',raw)
assert magic==b'ZCK1' and len(raw)==12+32*n+4*m<160000 and m%3==0 and 0<m<=5400
v = np.frombuffer(raw,'<3f4, <3f4, 4u1, <f4',n,12)
tri = np.frombuffer(raw,'<u4',m,12+32*n).reshape(-1,3)
assert tri.max()<n and len(np.unique(tri))==n
xyz,norm = v['f0'].astype(float),v['f1']
assert np.isfinite(xyz).all() and np.allclose(np.linalg.norm(norm,axis=1),1,atol=.0002)
assert set(v['f2'][:,3])=={0,2,3,8,13} and not np.any(v['f3'])
a,b,c = xyz[tri].transpose(1,0,2)
assert (np.einsum('ij,ij->i',np.cross(b-a,c-a),norm[tri[:,0]])>1e-10).all()
x,y,z = xyz.T
u,d = wall.uv(x,z)
assert abs(u-axis).max()<pitch/2-.159 and -.401<d.min() and d.max()<.18
assert -5.50<y.min()<-5.46 and -1.35<y.max()<-1.33
# Project the mesh onto the opening. Neither a seam through the shell nor
# a gap under the skirt should become visible from the plaza.
projected = polygons(np.stack((u-axis,y),axis=1)[tri])
cover = union_all(projected[abs(norm[tri[:,0],2])>.9])
assert cover.covers(box(-pitch/2+.17,-5.46,pitch/2-.17,-1.35))
for du in np.linspace(-pitch/2+.17,pitch/2-.17,101):
    assert -5.46<wall.grade(axis+du,.062)+.1<-4.46
print(f'LibraryEntry: {n} vertices, {m//3} tris, {len(raw)} bytes, projection {d.max():.3f} m')

hull = MultiPoint(xyz[:,[0,2]]).convex_hull
assert Polygon(ring).buffer(.226).covers(hull)
ways = json.loads(gzip.decompress((DATA/'Survey/north.json.gz').read_bytes()))[1]
paths = [LineString(line) for kind,line in ways.values()
         if kind in ('footway','path','pedestrian','steps','cycleway')]
road,paving = [polygons(np.array(layer).reshape(-1,3,2)) for layer in tile.layers[:2]]
# Protect the complete swept width of a 37 cm radius walker on the adjacent axis.
path = LineString(ways['1270201706'][1]).intersection(box(155,274,163,276))
assert path.length>7.9 and union_all(paving[distance(path,paving)<.38]).covers(path.buffer(.37))
for label,obj,minimum in [
        ('walking/cycle axis',paths,.37),('road',road,1.08),
        ('plaza crowd',box(113.5,252,182.5,263.8),.37),
        ('rack at 14',box(158.35,215.96,162.35,216.60),.37),
        ('bench envelopes',[box(a-1,b-.31,a+1,b+.31) for a,b in tile.seats],.37)]:
    gap = distance(hull,obj).min()
    print(f'{label} clearance {gap:.3f} m')
    assert gap>minimum
