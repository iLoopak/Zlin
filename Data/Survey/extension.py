"""Supplement the 21 extract with directly contiguous OSM ways in the náměstí Práce area."""
from align import *

def merc(x,z):
 e,n=proj.transform(*gps(x,z))
 return e-1965620,6313230-n
def photo(x,z,w,h,scale):
 x0,y0=merc(x,z)
 return Image.open('/tmp/prace.jpg').transform((w*scale,h*scale),Image.Transform.AFFINE,(7.098/scale,2.839/scale,5*x0,-2.846/scale,7.116/scale,5*y0),Image.Resampling.BICUBIC)
def height(id):
 img=Image.open('/tmp/prace'+id+'.tif')
 return lambda x,z:round(img.getpixel(tuple(map(int,merc(x,z)))),1)
if __name__=='__main__':
 extra=ET.parse('/tmp/prace.osm')
 # Keep only map features, stripping unrelated POIs and edit metadata.
 xml=ET.Element('osm',version='0.6')
 keep=set()
 for w in extra.findall('way'):
  t=tags(w)
  if not (t.get('building') or t.get('highway')):continue
  keep.update(n.get('ref') for n in w.findall('nd'))
  xml.append(w)
 for n in extra.findall('node'):
  t=tags(n)
  if n.get('id') in keep or t.get('natural')=='tree' or t.get('power')=='catenary_mast' or t.get('amenity')=='bench' or t.get('highway') in ('crossing','street_lamp','traffic_signals'):xml.append(n)
 for k in xml:
  for name in ('user','uid','changeset'):k.attrib.pop(name,None)
  for tag in k.findall('tag'):
   if tag.get('k').startswith(('phone','website','email','contact')):k.remove(tag)
 with gzip.GzipFile(base.parent/'Prace.osm.gz','wb',mtime=0) as f:f.write(ET.tostring(xml))
 old=json.loads((base/'relief.json').read_text())
 d=height('dmr5g')
 def terrain(x,z):
  if -40<=z<=164 and x<=200:return old[(z+40)//4][(x+144)//4]
  if x<60:return old[max(0,min(51,(z+40)//4))][(x+144)//4]
  return d(x,z)
 (base/'east-relief.json').write_text(json.dumps([[terrain(x,z) for x in range(-144,369,4)] for z in range(-176,181,4)]))
 img=photo(94,161,256,336,3)
 draw=ImageDraw.Draw(img,'RGBA')
 for i in range(-170,360,10):
  x,y=(i-94)*3,(161-i)*3
  draw.line([(x,0),(x,1008)],fill=(100,255,255,105));draw.line([(0,y),(768,y)],fill=(100,255,255,105))
  for j in [3,485,985]:draw.text((x,j),str(i),stroke_width=1,stroke_fill='black')
  for j in [3,304,725]:draw.text((j,y),str(i),stroke_width=1,stroke_fill='black')
 img.save('/tmp/prace-grid.jpg',quality=96)
