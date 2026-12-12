"""Registered comparison. Run after ./check.command survey-after 952 668 -site."""
from align import *
import csv
marks=[('A',-91.5,2.8,'Atlas / západní vjezd'),('B',.4,.4,'vjezd pod 21'),('C',105.9,83.3,'J. A. Bati × Dvacátá'),('D',45.4,39.8,'21 / přední vstup'),('E',-7.7,39.85,'herní kavárna')]
with (base/'anchors.csv').open('w') as f:
 w=csv.writer(f);w.writerow(['ref','name','x','z','lon','lat'])
 for id,x,z,t in marks+[('old',11,-9,'původní fiktivní kavárna'),('old',-116,5.6,'fiktivní křižovatka'),('old',105.6,7.4,'fiktivní křižovatka'),('old',-18.5,15.5,'fiktivní pavilon'),('old',-28.5,-20.25,'fiktivní budova 7'),('old',-5.7,39.8,'odsazený roh 227337152'),('old',-.2,85.5,'fiktivní průjezd k třídě'),('old',-115.7,86.2,'fiktivní jižní rameno'),('F',128.1,9.3,'Březnická / Štefánikova'),('G',105.5,138.6,'Dvacátá / parkování'),('origin',0,0,'Unity'),*[(k,x,z,'corner') for k,x,z in [('SW',-124,-22),('NW',-124,145),('SE',200,-22),('NE',200,145),('old_SE',114,-22),('old_NE',114,145)]],*[(str(i),*Polygon(ps).centroid.coords[0],t.get('name','')) for i,(ps,t) in ways.items() if 'building' in t and Polygon(ps).intersects(box(-124,-22,200,145))]]:
  w.writerow([id,t,round(x,2),round(z,2),*map(lambda n:round(n,7),gps(x,z))])
refmap=Image.open(out/'ortho.jpg')
def font(n):return ImageFont.truetype('/System/Library/Fonts/Supplemental/Arial Bold.ttf',n)
results=[]
for name,title in [('before','01   PŘED'),('after','02   PO')]:
 path=out.parent/('survey-'+name)/'plan.png'
 if not path.exists():continue
 assert Image.open(path).size==(952,668), 'Use ./check.command survey-after 952 668 -site'
 game=Image.open(path).convert('RGB').resize(refmap.size,Image.Resampling.LANCZOS)
 frame=Image.new('RGB',(1428,1118),'#101e2c')
 frame.paste(Image.blend(game,refmap,.31))
 d=ImageDraw.Draw(frame)
 for id,(ps,t) in ways.items():
  if 'building' in t:color='#7ff2ef'
  elif t.get('highway') in ('primary','service','residential'):color='#ffc463'
  else:continue
  d.line([pix(*p) for p in ps],color,2)
 for tag,x,z,_ in marks:
  x,y=pix(x,z);d.ellipse((x-15,y-15,x+15,y+15),'#132031','white',2)
  d.text((x,y),tag,font=font(18),anchor='mm')
 d.rectangle((19,21,163,116),'#101e2c')
 d.polygon([(139,29),(127,90),(117,77),(99,79)],'white')
 d.text((79,52),'N',font=font(20));d.line((32,102,152,102),'white',4);d.text((31,74),'20 m',font=font(16))
 d.rectangle((0,1002,1428,1118),'#101e2c')
 for x,y,t,col,n in [(25,1020,title,'white',25),(260,1022,'OSM  /  obrysy budov','#7ff2ef',20),(521,1022,'OSM  /  osy komunikací','#ffc463',20),(840,1022,'Unity  +  31 % ortofoto     •     238 × 167 m     •     6 px/m','white',20),(25,1071,'© ČÚZK, Ortofoto ČR  /  CC BY 4.0      •      © OpenStreetMap contributors  /  ODbL      •      A–C  křižovatky     D  vstup 21     E  návrh kavárny','#bfd1db',18)]:
  d.text((x,y),t,col,font=font(n))
 frame.save(out/(name+'.png'));results.append(frame)
if len(results)==2:
 both=Image.new('RGB',(2856,1118));both.paste(results[0]);both.paste(results[1],(1428,0));both.save(out/'comparison.png')
# Wider eastern extension shown in a separate plate, preserving registration above.
if len(results)==2:
 wide=Image.open(out.parent/'survey-after/east.png').convert('RGB')
 assert wide.size==(952,668)
 height=round(167*952/324)
 wide.crop((0,(668-height)//2,952,(668-height)//2+height)).save(out/'district.png')
