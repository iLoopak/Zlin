"""One-off district cut. Python 3, Shapely 2.2, Pillow and pyproj."""
from align import *
from shapely import constrained_delaunay_triangles as cdt,union_all,get_parts,segmentize,orient_polygons
import struct
# Sampled DMR in metres Bpv, including a narrow background lip.
relief=base/'relief.json'
if not relief.exists() or len(json.loads(relief.read_text())[0])!=93:
 d=surface('dmr5g')
 relief.write_text(json.dumps([[d(min(210,x,206+(z+40)//3),z) for x in range(-144,225,4)] for z in range(-40,165,4)]))
grid=json.loads(relief.read_text())
out=base.parent.parent/'District/Assets/Resources/Site.bytes'
f=out.open('wb')
def write(fmt,*args): f.write(struct.pack('<'+fmt,*args))
def points(ps):
 write('i',len(ps))
 for p in ps:write('ff',*p)
def tris(poly):
 for tri in get_parts(cdt(poly)):
  yield from orient_polygons(tri,exterior_cw=True).exterior.coords[:-1]
def ramp(lo,hi,x):return min(1,max(0,(x-lo)/(hi-lo)))
for j,row in enumerate(grid):
 for i,h in enumerate(row):
  x,z=i*4-144,j*4-40
  h-=227
  for x0,x1,z0,z1,y in [(-22,-2,36,49,2.4),(36,55,20,40,4.21)]:
   h+=(y-h)*ramp(12,1,max(0,x0-x,x-x1,z0-z,z-z1))
  write('f',h)
# heights expressed relative to 227 Bpv
tops={34334173:64,227337152:7.7,55729298:12.9,741216199:12.35,55729303:35.8,55729300:17.2,55729301:15,55729305:13,593826361:16,37977005:9.2,55729307:12.7,55729281:2.7,55729297:4.2,770879978:14,55729288:15,55729289:14,38070208:22}
write('i',len(tops))
for id,top in tops.items():
 poly=orient_polygons(Polygon(ways[id][0]),exterior_cw=True).simplify(.05)
 if id==37977005:poly=poly.intersection(box(100,50,190,80)) # south part is landscaped above parking
 write('if',id,top);points(poly.exterior.coords[:-1]);points(list(tris(poly)))
def way(i):return LineString(ways[i][0])
def band(ps,w):return LineString(ps).buffer(w/2,quad_segs=5)
def widths(samples):return Polygon([(x,z+up) for x,z,up,dn in samples]+[(x,z-dn) for x,z,up,dn in reversed(samples)])
# Measured edges are asymmetric, notably east of the second access.
ave=widths([(-164,13,6.6,6.7),(-116,5.6,6.7,6.5),(-91.5,2.8,6.9,6.6),(-79,1.6,7,6.6),(-59,.5,7.3,7),(-30,-.7,7.7,7.1),(.4,.4,7.6,9.3),(54,2.9,7.6,12.1),(102,7,11,14),(128.1,9.3,10,14)])
area=box(-124,-22,200,145)
roads=[ave,way(173464690).buffer(9),way(40430020).buffer(7.1),way(9627420).buffer(5.5),way(40870769).buffer(3),Polygon([(100,2),(117,-8),(122,-18),(136,-17),(144,-4),(185,1),(163,6),(128,17)])]
for id,w in [(290670360,7.1),(38290903,7.1),(38749355,7),(38287837,6),(40870393,5.7),(1054798062,5.9),(1054798061,5.6),(69244377,5.4),(1566622927,5.5),(766515754,5.2),(659401810,4.7),(659401811,4.7)]:
 roads.append(way(id).buffer(w/2,quad_segs=6))
roads+=[Polygon([(-98,9),(-94,12),(-93,15),(-88,15),(-87,12),(-82,9),(-82,6),(-98,6)]),Polygon([(-7,7),(-3,10),(-2.8,14),(3,14),(3,10),(7,7)])]
walk=[way(i).buffer(1.34 if t['highway']!='path' else .74,quad_segs=5) for i,(ps,t) in ways.items() if t.get('highway') in ('path','footway','steps','pedestrian','cycleway') and way(i).intersects(area)]
walk+=[box(184,36,221,61),box(111,93,196,105),box(106,74,193,78),box(-22.8,30.7,-2.1,41),band([(-12,23),(-12,37)],3.3),band([(1.2,24),(1.2,85)],3.4),box(4,38,86,41),box(31,22.8,71,26.1),box(42,14,49,28),box(-111,42,-25,46),box(-121,93,85,96),box(-97,95,-23,102),box(34,93,58,98),box(-119,72.8,110,75.6),box(85.9,69,101,80),box(-118,44,-109,80),box(-106,64,-84,75),band([(-109,41),(-91,19)],2.2),band([(22,24),(21,39)],1.9)]
parking=[box(*r) for r in [(111,87,192,93),(-88,20,-55,31),(-87,24,-57,43),(-48,15,-9,20),(-48,25,-14,31),(-10,24,-3,31),(6,17,20,23),(-105,74,-55,83),(-114,89,-1,94),(-1,87,83,93),(6,126,82,141),(6,138,101,147),(-99,121,-16,130),(58,74,85,80),(6,73,28,80),(-85,63,-29,75)]]
island=Polygon([(79,3),(81,4.6),(99,6.6),(101,6.1),(101,.4),(99,.1),(81,2.1)])
square=Polygon([(35,40),(35,34),(37,30),(37,19),(54,19),(54,29),(56,34),(56,40)])
layers=[union_all([island,Polygon([(140,11),(143,13),(205,20),(207,10)]),Polygon([(132,-3),(136,-8),(142,-4)])]),union_all(roads),square,union_all(walk),union_all(parking)]
# Clip each surface to the two planes of each height cell. No hidden flat second ground.
import shapely
bound=box(-144,-40,224,164)
surfaces=[]
for layer in layers:
 surfaces.append(bound.intersection(layer));bound=bound.difference(layer)
surfaces.append(bound)
cells=[]
for x in range(-144,224,4):
 for z in range(-40,164,4):
  a,b=(x+4,z),(x,z+4)
  cells.extend([Polygon([(x,z),a,b]),Polygon([(x+4,z+4),b,a])])
for layer in surfaces:
 pieces=get_parts(shapely.intersection(cells,layer))
 points([v for p in pieces if p.area>1e-6 for v in tris(p)])
# Avoid curbs at access crossings and flush platforms.
edges=layers[1].boundary.difference(union_all([box(-96,15,-85,18.3),box(-5,11,5,14),box(99,93,112,97),box(86,76,91,89),box(-122,16,30,50),box(-130,73,100,98),box(-130,100,100,150)]))
points([p for g in get_parts(segmentize(edges,1.1)) for a,b in zip(g.coords,g.coords[1:]) for p in (a,b)])
for key,value in [('natural','tree'),('amenity','bench'),('highway','street_lamp'),('power','catenary_mast')]:
 points([nodes[int(n.get('id'))] for n in doc.findall('node') if tags(n).get(key)==value and area.contains(Point(nodes[int(n.get('id'))]))])
f.close()
