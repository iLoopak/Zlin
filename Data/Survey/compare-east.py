"""One projection shared by both CUZK footprints, game and local OSM."""
from extension import *
out=base.parent.parent/'Checks/Extension'
frame=out.parent/'extension-plan/extended.png'
W,H=1374,885
def px(x,z):return round((x+124)*3),round((145-z)*3)
def plate(path,transform,scale):
 x0,y0=transform(-124,145)
 u,v=transform(-124+1/3,145);r,s=transform(-124,145-1/3)
 return Image.open(path).convert('RGBA').transform((W,H),Image.Transform.AFFINE,tuple(k*scale for k in (u-x0,r-x0,x0,v-y0,s-y0,y0)),Image.Resampling.BICUBIC)
root=out/'orthophoto.jpg'
if Path('/tmp/zlinortho.jpg').exists() and Path('/tmp/prace.jpg').exists():
 aerial=plate('/tmp/zlinortho.jpg',uv,5)
 aerial.alpha_composite(plate('/tmp/prace.jpg',merc,5))
 aerial.convert('RGB').save(root,quality=95)
if not frame.exists():quit()
reference=Image.open(root)
game=Image.open(frame).convert('RGB')
assert game.size==(916,590)
game=game.resize((W,H),Image.Resampling.LANCZOS)
def font(size):return ImageFont.truetype('/System/Library/Fonts/Supplemental/Arial Bold.ttf',size)
def render(image,caption):
 canvas=Image.new('RGB',(W,1030),'#0c1a28')
 mask=Image.new('L',(W,H),0)
 shape=lambda p:[px(*v) for v in p.exterior.coords]
 ImageDraw.Draw(mask).polygon(shape(expanded),255)
 canvas.paste(image,(0,0),mask)
 d=ImageDraw.Draw(canvas)
 d.line(shape(expanded),'#48f1cf',5)
 d.line([px(200,145),px(200,-22),px(86,-22)],'#ffc15d',6)
 for k,x,z in [('1',253,108),('2',203.9,68),('3',208,5),('4',260,-36),('5',274,-111),('6',207.4,84)]:
  u,v=px(x,z);d.ellipse((u-15,v-15,u+15,v+15),'#102133','#ffffff',2);d.text((u,v),k,'white',font(19),anchor='mm')
 for i,(tag,col) in enumerate([(caption,'white'),('NOVÁ HRANICE   /   X 334, Z −150','#48f1cf'),('PŮVODNÍ OKRAJ   /   X 200, Z −22','#ffc15d')]):
  d.text((32,542+43*i),tag,col,font(23))
 for j,t in enumerate(['1   Dům kultury','2   Průchod budovou 1','3   Podchod','4   Tržnice','5   Obchodní dům','6   Desátá × J. A. Bati']):
  d.text((31+j//3*304,697+j%3*36),t,'#d7e6ea',font(21))
 d.line((32,830,182,830),'white',4);d.text((196,829),'50 m','white',font(20),anchor='lm')
 d.polygon([(493,805),(467,846),(466,830),(452,828)],'white');d.text((503,800),'N','white',font(18))
 d.text((32,911),'ZLÍN     /     SVIT    →    NÁMĚSTÍ PRÁCE                                            3 px/m    •    12. 12. 2026','white',font(25))
 d.text((32,965),'© ČÚZK, Ortofoto ČR a výškopis   /   CC BY 4.0      •      © OpenStreetMap contributors   /   ODbL','#bcced8',font(20))
 return canvas
a=render(reference,'01    ORTOFOTO ČR')
b=render(game,'02    UNITY   /   MACOS')
a.save(out/'map.jpg',quality=95);b.save(out/'game.png')
sheet=Image.new('RGB',(W*2+10,1030),'#455b62');sheet.paste(a);sheet.paste(b,(W+10,0));sheet.save(out/'comparison.jpg',quality=94)
