from pathlib import Path
import math, gzip,xml.etree.ElementTree as ET
from shapely.geometry import Polygon,LineString,box,Point
from pyproj import Transformer
base=Path(__file__).parent
doc=ET.parse(gzip.open(base.parent/'Zlin.osm.gz'))
origin=(17.658,49.223)
a=math.atan(.4)
s,c=math.sin(a),math.cos(a)
def xy(lon,lat):
 e,n=(lon-origin[0])*72800,(lat-origin[1])*111200
 return 14+e*c+n*s,59-e*s+n*c
def gps(x,z):
 return origin[0]+((x-14)*c-(z-59)*s)/72800,origin[1]+((x-14)*s+(z-59)*c)/111200
area=box(-124,-22,114,145)
def tags(item):return {t.get('k'):t.get('v') for t in item.findall('tag')}
nodes={int(n.get('id')):xy(float(n.get('lon')),float(n.get('lat'))) for n in doc.findall('node')}
ways={int(w.get('id')):([nodes[int(n.get('ref'))] for n in w.findall('nd')],tags(w)) for w in doc.findall('way')}
def pt(p):return tuple(round(x,1) for x in p)
if __name__=='__main__':
 for id,(ps,t) in ways.items():
  g=LineString(ps)
  if not area.buffer(9).intersects(g):continue
  if t.get('building') or t.get('building:part') or t.get('highway') in ('primary','secondary','trunk','service','tertiary','unclassified','residential','busway','living_street'):
   print(id,t.get('building',t.get('building:part',t.get('highway'))),t.get('name',''),t.get('building:levels',''),t.get('lanes',''),pt(g.bounds))
 for n in doc.findall('node'):
  t=tags(n);p=nodes[int(n.get('id'))]
  if area.contains(Point(p)) and (t.get('entrance') or t.get('highway') in ['traffic_signals','crossing','bus_stop']):print(pt(p),t.get('entrance',t.get('highway')),t.get('crossing',''))
 print('ZAM:',xy(17.658390,49.2230756),xy(17.6578981,49.2239825))
 print(Transformer.from_crs(4326,3857,always_xy=True).transform(*origin))

# Supplemental ways share the same transform. De-duplicate seam nodes and ways by OSM ID.
east=ET.parse(gzip.open(base.parent/'Prace.osm.gz'))
baseArea=box(-124,-22,200,145)
expanded=box(-124,-22,334,145).union(box(86,-150,334,-22))
features={int(n.get('id')):n for n in doc.findall('node')}
features.update({int(n.get('id')):n for n in east.findall('node')})
nodes.update({i:xy(float(n.get('lon')),float(n.get('lat'))) for i,n in features.items()})
ways.update({int(w.get('id')):([nodes[int(n.get('ref'))] for n in w.findall('nd')],tags(w)) for w in east.findall('way')})
