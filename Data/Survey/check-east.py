"""Small regression check on the packed geometry used by the macOS player."""
from osm import *
from PIL import Image
import struct
from hashlib import sha256
site=base.parent.parent/'District/Assets/Resources/Site.bytes'
f=site.open('rb')
def read(fmt):
 fmt='<'+fmt
 return struct.unpack(fmt,f.read(struct.calcsize(fmt)))
def part():
 n,=read('i')
 assert n>=0
 return list(struct.iter_unpack('<ff',f.read(n*8)))
heights=[read('129f') for _ in range(90)]
def ground(x,z):
 u,v=(x+144)/4,(z+176)/4
 i,j=int(u),int(v)
 u-=i;v-=j
 a,b=heights[j][i+1],heights[j+1][i]
 if u+v<=1:return heights[j][i]*(1-u-v)+a*u+b*v
 return heights[j+1][i+1]*(u+v-1)+a*(1-v)+b*(1-u)
buildings={}
for i in range(read('i')[0]):
 id,top=read('if')
 ring=Polygon(part());roof=part()
 assert ring.is_valid and top>0 and len(roof)%3==0,id
 buildings.setdefault(id,[]).append(ring)
for id in [71289004,67145110,33903934,33903936]:
 assert abs(Polygon(ways[id][0]).area-buildings[id][0].area)<3,id
assert not any(g.intersects(LineString([(204.45,56),(204.45,77)])) for g in buildings[55729297])
checks=[('J. A. Bati',200,84,1,0,1),('Desátá walk',200,94,1,0,3),('tř. T. Bati',200,21,1,0,1),('Štefánikova',200,5,1,0,1),('Březnická',124,-22,0,1,1)]
for layer in range(6):
 points=part()
 assert len(points)%3==0
 for name,x,z,dx,dz,kind in checks:
  if layer!=kind:continue
  nearby=[Polygon(points[i:i+3]) for i in range(0,len(points),3) if abs(points[i][0]-x)<10 and abs(points[i][1]-z)<10]
  for dist in (-2,-.01,0,.01,2):
   p=Point(x+dx*dist,z+dz*dist)
   assert any(g.distance(p)<.0001 for g in nearby),(name,dist)
  step=abs(ground(x+dx*.01,z+dz*.01)-ground(x-dx*.01,z-dz*.01))
  assert step<.01,(name,step)
  print(f'{name}: continuous over 4 m, Δh across 2 cm = {step*1000:.2f} mm')
for _ in range(5):part()
chart=Image.frombytes('RGBA',(960,636),f.read(960*636*4))
assert not f.read(1)
for x,z in [(280,-99),(330,138),(88,-144),(-121,143),(0,0)]:
 assert chart.getpixel(((x+135)*2,(z+161)*2))!=chart.getpixel((0,0))
print('Site.bytes',sha256(site.read_bytes()).hexdigest())
