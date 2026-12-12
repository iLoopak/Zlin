"""Reproject licensed CUZK references into local metric axes. No image is shipped in Unity."""
from osm import *
from PIL import Image,ImageDraw,ImageFont
import json
out=base.parent.parent/'Checks/Survey'
proj=Transformer.from_crs(4326,3857,always_xy=True)
def uv(x,z):
 e,n=proj.transform(*gps(x,z))
 return e-1965350,6313115-n
def ref(img,px=6):
 x0,y0=uv(-124,145)
 x1,y1=uv(-124+1/px,145)
 x2,y2=uv(-124,145-1/px)
 return img.transform((238*px,167*px),Image.Transform.AFFINE,tuple(v*img.width/660 for v in (x1-x0,x2-x0,x0,y1-y0,y2-y0,y0)),Image.Resampling.BICUBIC)
def pix(x,z):return ((x+124)*6,(145-z)*6)
def surface(id):
 img=Image.open('/tmp/zlin'+id+'.tif')
 return lambda x,z:round(img.getpixel(tuple(map(int,uv(x,z)))),1)
if __name__=='__main__':
 img=ref(Image.open('/tmp/zlinortho.jpg'))
 img.save(out/'ortho.jpg',quality=97)
 draw=ImageDraw.Draw(img,'RGBA')
 for i in range(-120,146,10):
  for a,b in [((i,-22),(i,145)),((-124,i),(114,i))]:draw.line([pix(*a),pix(*b)],fill=(100,255,255,95))
  for x,z in [(i,140),(i,0),(-120,i),(0,i)]:
   draw.text(pix(x,z),str(i),fill='white',stroke_width=1,stroke_fill='black',anchor='mm')
 img.save('/tmp/zlinGrid.jpg',quality=95)
 for id in ('dmr5g','dmp1g','dmp'):
  sample=surface(id)
  print(id,[(p,sample(*p)) for p in [(0,0),(-95,3),(100,7),(-10,50),(20,50),(43,62),(50,110),(5,85),(0,138),(-80,110),(-75,54)]])
 for i in [34334173,227337152,55729298,55729300,55729303,290670360,40870393,69244377,1054798062]:
  ps,t=ways[i];print(i,[pt(p) for p in ps if -132<p[0]<120])
if __name__=='__main__':
 # Existing 660 m Web Mercator frame also covers the extended district.
 w=4
 x0,y0=uv(-124,145);x1,y1=uv(-124+1/w,145);x2,y2=uv(-124,145-1/w)
 Image.open('/tmp/zlinortho.jpg').transform((324*w,167*w),Image.Transform.AFFINE,tuple(v*5 for v in (x1-x0,x2-x0,x0,y1-y0,y2-y0,y0)),Image.Resampling.BICUBIC).save(out/'district-reference.jpg',quality=97)
