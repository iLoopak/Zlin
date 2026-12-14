"""One-off district cut. Python 3, Shapely 2.2, Pillow and pyproj."""
from align import *
import sys
sys.path.insert(0,str(base.parent/'CornerKit'))
from breznicka_alignment import apron_poly, gate_poly, WEST_JOIN, EAST_JOIN

from joins import SVIT_DRIVES,forecourts,stefanikova,prace_frontage,kerb_frontage,boarding_aprons
from shapely import constrained_delaunay_triangles as cdt,union_all,get_parts,segmentize,orient_polygons
import struct
# Sampled DMR in metres Bpv, including a narrow background lip.
grid=json.loads((base/'east-relief.json').read_text())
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
  x,z=i*4-144,j*4-176
  h-=227
  for x0,x1,z0,z1,y in [(-22,-2,36,49,2.4),(36,55,20,40,4.21)]:
   h+=(y-h)*ramp(12,1,max(0,x0-x,x-x1,z0-z,z-z1))
  write('f',h)
# heights expressed relative to 227 Bpv
# The surveyed foot route 58761619 passes through the frontage at the
# level of the two plazas, not through the underground north/south
# slot nearer Tomáš Bati. Match both jambs of the existing opening.
gate_cut=box(202.1,57,206.9,78)
gate_walk=Polygon([(201.98,60.61),(207.02,60.61),(206.9,61.17),
                   (206.9,75.15),(207.1,75.74),(201.89,75.74),
                   (202.1,75.15),(202.1,61.17)])
tops={34334173:64,227337152:7.7,55729298:12.9,741216199:12.35,55729303:35.8,55729300:17.2,55729301:15,55729305:13,593826361:16,37977005:9.2,55729307:12.7,55729281:2.7,55729297:4.2,770879978:14,55729288:15,55729289:14,38070208:22,71289004:7.4,67145110:6,67145103:2.6,33903934:13.9,33903936:44.2,36994962:23.8,463269983:5.8,463269987:12.9}
write('i',len(tops)+1)
for id,top in tops.items():
 poly=orient_polygons(Polygon(ways[id][0]),exterior_cw=True).simplify(.05)
 if id==37977005:poly=poly.intersection(box(100,50,190,80)) # south part is landscaped above parking
 # Open the mapped public passage under building 1.
 if id==55729297:poly=poly.difference(gate_cut)
 for body in get_parts(poly):
  write('if',id,top);points(body.exterior.coords[:-1]);points(list(tris(body)))
def way(i):return LineString(ways[i][0])
def band(ps,w):return LineString(ps).buffer(w/2,quad_segs=5)
def widths(samples):return Polygon([(x,z+up) for x,z,up,dn in samples]+[(x,z-dn) for x,z,up,dn in reversed(samples)])
# Measured edges are asymmetric, notably east of the second access.
ave=widths([(-164,13,6.6,6.7),(-116,5.6,6.7,6.5),(-91.5,2.8,6.9,6.6),(-79,1.6,7,6.6),(-59,.5,7.3,7),(-30,-.7,7.7,7.1),(.4,.4,7.6,9.3),(54,2.9,7.6,12.1),(102,7,11,14),(128.1,9.3,10,14)])
area=expanded
approach,refuge=stefanikova()
roads=[ave,way(173464690).buffer(9),way(40430020).buffer(7.1),way(9627420).buffer(5.5),way(40870769).buffer(3),approach]
for id,w in [(290670360,7.1),(38290903,7.1),(38749355,7),(38287837,6),(40870393,5.7),(1054798062,5.9),(1054798061,5.6),(69244377,5.4),(1566622927,5.5),(766515754,5.2),(659401810,4.7)]:
 roads.append(way(id).buffer(w/2,quad_segs=6))
for id,w in [(38303987,3.8),(171514080,6.1),(1460037156,4),(1460037157,6.2),(1460037159,4),(1333562670,7.4),(38290904,7),(67145175,5.6),(172893650,5.6*2),(984608339,11.0),(40652245,6.5),(1566622933,5.5),(162583794,11.8),(40671298,5.4),(1419585561,5),(1419585562,5.7),(1054210875,5.5),(1054210873,5),(1054210874,5),(1056208971,5.5),(1205856279,4.6),(40652656,6.2),(74277188,4.8),(767652770,5.8)]:
 roads.append(way(id).buffer(w/2,quad_segs=6))
# 659401811 is a below-grade tunnel through parcel 593826361,
# not a road terminating on the north edge of the above-ground tile.
for id,w in SVIT_DRIVES.items():
 roads.append(way(id).buffer(w/2,quad_segs=5))
roads+=[Polygon([(-98,9),(-94,12),(-93,15),(-88,15),(-87,12),(-82,9),(-82,6),(-98,6)]),Polygon([(-7,7),(-3,10),(-2.8,14),(3,14),(3,10),(7,7)])]
walk=[way(i).buffer(1.34 if t['highway']!='path' else .74,quad_segs=5) for i,(ps,t) in ways.items() if t.get('highway') in ('path','footway','steps','pedestrian','cycleway') and not t.get('tunnel') and way(i).intersects(area)]
walk.extend(Polygon(ways[i][0]).buffer(0) for i in [69244396,770690917,770691617,771068483])
walk.extend([box(194,90,302,96),box(211,94,300,104.7),box(186,75,305,81),box(221,-13,265,-3),box(190,43,265,59),Polygon([(219,-54),(310,-35),(317,-47),(222,-70)]),Polygon([(221,-76),(248,-80),(313,-110),(308,-125),(223,-99)])])
walk+=[box(184,36,221,61),box(111,93,196,105),box(106,74,193,78),box(-22.8,30.7,-2.1,41),band([(-12,23),(-12,37)],3.3),band([(1.2,24),(1.2,85)],3.4),box(4,38,86,41),box(31,22.8,71,26.1),box(42,14,49,28),box(-111,42,-25,46),box(-121,93,85,96),box(-97,95,-23,102),box(34,93,58,98),box(-119,72.8,110,75.6),box(85.9,69,101,80),box(-118,44,-109,80),box(-106,64,-84,75),band([(-109,41),(-91,19)],2.2),band([(22,24),(21,39)],1.9)]
parking=[box(*r) for r in [(210,87,301,93),(265,125,302,144),(251,-93,325,-54),(106,-124,171,-92),(111,87,192,93),(-88,20,-55,31),(-87,24,-57,43),(-48,15,-9,20),(-48,25,-14,31),(-10,24,-3,31),(6,17,20,23),(-105,74,-55,83),(-114,89,-1,94),(-1,87,83,93),(6,126,82,141),(6,138,101,148),(-99,121,-16,130),(58,74,85,80),(6,73,28,80),(-85,63,-29,75)]]
parking.extend([Polygon([(278,-86),(316,-101),(315,-112),(279,-94)]),Polygon([(248,-54),(317,-42),(327,-60),(263,-74),(248,-68)]),Polygon([(110,-88),(173,-103),(173,-127),(100,-112)])])
aprons,lots=forecourts()
walk.extend(aprons)
walk.append(prace_frontage())
walk.extend(boarding_aprons('Site',ways))
# Paired cycle crossing supported by the mapped crossing and surveyed
# approach photographs. Two small flares, not a new paved island.
brez_aprons=[Polygon(apron_poly(WEST_JOIN,119.25)),Polygon(apron_poly(135.84,EAST_JOIN))]

parking.extend(lots)
island=Polygon([(79,3),(81,4.6),(99,6.6),(101,6.1),(101,.4),(99,.1),(81,2.1)])
square=Polygon([(35,40),(35,34),(37,30),(37,19),(54,19),(54,29),(56,34),(56,40)])
layers=[union_all([island,refuge,Polygon([(132,-3),(136,-8),(142,-4)])]),union_all(roads),square,union_all(walk),union_all(parking)]
# Clip each surface to the two planes of each height cell. No hidden flat second ground.
import shapely
bound=box(-144,-40,368,180).union(box(60,-176,368,-40))
def slot(z0,z1,half=3):
 return Polygon([(207.36-.055*z+w,z) for z,w in [(z0,-half),(z0,half),(z1,half),(z1,-half)]])
bound=bound.difference(slot(-31,-11)).difference(slot(32,41))
trees=[nodes[int(n.get('id'))] for n in features.values() if tags(n).get('natural')=='tree']
layers[3]=kerb_frontage('Site',bound.intersection(box(-144,-176,336,148)),
                        layers[1],layers[3],layers[4],trees,[layers[0],layers[2]])
# Keep the calibrated site-wide grass cleanup intact; these measured
# flares are only its explicit, local cross-join to the old pavement.
layers[3]=layers[3].union(union_all(brez_aprons))
# Keep the already baked frontage and bring just the missing paving
# under Building 1 into its measured slot. Do not feed this patch into
# the general curb-generation or rasterize its new ring over other walks.
survey_walk=layers[3]
layers[3]=survey_walk.union(gate_walk)
# The extra length belongs only to the game's low-speed central lane.
# Apply it after the verified general frontage and boarding apron bake.
bound=bound.difference(slot(-45,-31,1.845))
surfaces=[]
for layer in layers:
 surfaces.append(bound.intersection(layer));bound=bound.difference(layer)
surfaces.append(bound)
cells=[]
for x in range(-144,368,4):
 for z in range(-176,180,4):
  if x<60 and z< -40:continue
  a,b=(x+4,z),(x,z+4)
  cells.extend([Polygon([(x,z),a,b]),Polygon([(x+4,z+4),b,a])])
for layer in surfaces:
 pieces=get_parts(shapely.intersection(cells,layer))
 points([v for p in pieces if p.area>1e-6 for v in tris(p)])
layers[3]=survey_walk
# Avoid curbs at access crossings and flush platforms.
edges=layers[1].difference(refuge).boundary.difference(union_all([box(203,92,212,97),box(115,-76,123,-68),box(265,79,269,90),box(-96,15,-85,18.3),box(-5,11,5,14),box(99,93,112,97),box(86,76,91,89),box(-122,16,30,50),box(-130,73,100,98),box(-130,100,100,150)]))
# Flush only the cycle approaches at the two asphalt mouths; retaining
# all other kerbs, zebra landings and vehicle lanes in the survey.
brez_gates=union_all([Polygon(gate_poly(116.17,119.02)),Polygon(gate_poly(135.64,138.5))])
edges=edges.difference(brez_gates)
points([p for g in get_parts(segmentize(edges,1.1)) for a,b in zip(g.coords,g.coords[1:]) for p in (a,b)])
for key,value in [('natural','tree'),('amenity','bench'),('highway','street_lamp'),('power','catenary_mast')]:
 points([nodes[int(n.get('id'))] for n in features.values() if tags(n).get(key)==value and area.contains(Point(nodes[int(n.get('id'))]))])
f.close()
# Raster chart sampled from the same clipped polygons. Sized for a single HUD draw.
chart=Image.new('RGB',(960,636),'#101c25')
pen=ImageDraw.Draw(chart)
def shape(g,col):
 for p in get_parts(g):
  if p.geom_type=='Polygon' and not p.is_empty:
   pen.polygon([(round((x+135)*2),round((z+161)*2)) for x,z in p.exterior.coords],col)
shape(area,'#1b3338')
for lay,col in [(layers[4],'#384d5a'),(layers[3],'#365259'),(layers[1],'#89a5ac'),(layers[0],'#324f50')]:
 # Preserve islands inside road rings
 mask=Image.new('L',chart.size)
 # An enclosed path in a larger ring (e.g. the café court) must be
 # drawn after the surrounding hole, irrespective of GEOS ordering.
 for poly in sorted(get_parts(lay.intersection(area)),key=lambda p:p.envelope.area,reverse=True):
  if poly.geom_type!='Polygon':continue
  for r,v in [(poly.exterior,255)]+[(r,0) for r in poly.interiors]:
   ImageDraw.Draw(mask).polygon([((x+135)*2,(z+161)*2) for x,z in r.coords],v)
 chart.paste(col,(0,0,*chart.size),mask)
gate_chart=chart.copy()
ImageDraw.Draw(gate_chart).polygon([((x+135)*2,(z+161)*2) for x,z in gate_walk.exterior.coords],'#365259')
for i in tops:shape(Polygon(ways[i][0]).intersection(area),'#506777' if i!=33903936 else '#a4664e')
gate_mask=Image.new('L',chart.size)
ImageDraw.Draw(gate_mask).polygon([((x+135)*2,(z+161)*2) for x,z in gate_cut.exterior.coords],255)
chart.paste(gate_chart,(0,0),gate_mask)
pen.line([((x+135)*2,(z+161)*2) for x,z in area.exterior.coords],'#d5a969',2)
with out.open('ab') as stream:stream.write(chart.convert('RGBA').tobytes())
