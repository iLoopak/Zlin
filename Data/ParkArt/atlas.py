"""Pack only the actual game pixels derived from the downloaded CC0 originals."""
from argparse import ArgumentParser
from math import cos,sin,pi
from pathlib import Path
from random import Random
from PIL import Image,ImageDraw,ImageEnhance,ImageOps
from survey import RES

N=256
WIDTH=N*4
OS=2

def png(color,opacity):
    image=Image.open(color).convert('RGBA')
    mask=Image.open(opacity).convert('L').point(lambda p: max(0,min(255,round((p-24)*255/212))))
    image.putalpha(mask)
    return image

def leaf(src,crop,width,ang,warm=0):
    src=src.crop(crop)
    h=max(3,round(width*src.height/src.width))
    src=src.resize((width,h),Image.Resampling.LANCZOS)
    if warm:
        alpha=src.getchannel('A')
        # Preserve photographed detail, but shift early turning leaves by chroma.
        altered=ImageOps.colorize(ImageOps.grayscale(src), '#392c15', '#cfb873' if warm>.45 else '#cebb6d')
        altered.putalpha(alpha)
        src=Image.blend(src,altered,warm)
    return src.rotate(ang,Image.Resampling.BICUBIC,expand=True)

def stamp(image,layer,x,y):
    image.alpha_composite(layer,(round(x-layer.width/2),round(y-layer.height/2)))

def bake(srcdir):
    atlas=Image.new('RGBA',(WIDTH,WIDTH),(80,94,43,0))
    def put(tile,s):
        atlas.paste(s.resize((N,N),Image.Resampling.LANCZOS),((tile%4)*N,(3-tile//4)*N))
    green=png(*(srcdir/f'LeafSet005_1K-JPG_{f}.jpg' for f in ('Color','Opacity')))
    maple=png(*(srcdir/f'LeafSet027_1K-JPG_{f}.jpg' for f in ('Color','Opacity')))
    g=[(442,35,691,420),(764,28,1014,442)]
    m=[(a*341+7,b*341+7,(a+1)*341-7,(b+1)*341-7) for b in range(3) for a in range(3)]
    def spray(tile,way):
        rng=Random(17041+tile*3847)
        s=Image.new('RGBA',(OS*N,OS*N),(80,94,43,0))
        dr=ImageDraw.Draw(s)
        # One arched stem seen through the spray. The vertex anchor sits at its foot.
        broad=way in ('russet','amber')
        leaves=14 if broad else 19
        start,top=.893,.196
        bend=rng.uniform(-.165,.155)
        def curve(t):
            xx=.5+bend*sin(t*pi/2)
            yy=start+(top-start)*t
            return xx*N*OS,yy*N*OS
        dr.line([curve(a/8) for a in range(9)],fill=(109,82,42,255),width=4)
        for j in range(leaves):
            t=.11+.87*(j+.45)/leaves
            x,y=curve(t)
            side=-1 if j%2 else 1
            r=(.825+.125*rng.random())*(.55+.45*sin(pi*t))*(.99 if not broad else .90)
            span=N*OS*.29*r
            q=(x+side*span,y-N*OS*rng.uniform(.028,.151))
            dr.line((x,y,*q),fill=(113,88,46,255),width=2)
            a=-side*rng.uniform(21,101) if j+1<leaves else rng.uniform(-12,12)
            if way=='russet':
                pic=leaf(maple,m[[0,2,3,7,8][j%5]],round(N*OS*r*.36),a)
            elif way=='amber':
                pic=leaf(maple,m[[0,1,4,5,6][j%5]],round(N*OS*r*.35),a)
            else:
                pic=leaf(green,g[j%2],round(N*OS*r*.27),a,rng.uniform(.25,.68) if way=='bronze' else 0)
            stamp(s,pic,q[0],q[1])
        put(tile,s)
    for t in range(12):
        spray(t,('green','bronze','amber','russet')[t//3])

    for tile in (12,13):
        # Original grass/seed plants. A 2× raster with a crisp botanical outline;
        # white noise/rubber rectangles are not used in alpha.
        rng=Random(tile+1615)
        s=Image.new('RGBA',(OS*N,OS*N),(91,112,59,0))
        d=ImageDraw.Draw(s)
        for n in range(36 if tile==12 else 27):
            x0=OS*N*rng.uniform(.24,.76)
            y0=OS*N*rng.uniform(.855,.92)
            dx=OS*N*rng.uniform(-.22,.22)
            dy=-OS*N*rng.uniform(.20,.75)
            w=OS*N*rng.uniform(.008,.025)*(1.3 if tile==13 else 1)
            brightness=rng.randint(80,145)
            col=(round(brightness*.85)+9,brightness,round(brightness*.48)+9,255)
            left,right=[],[]
            for k in range(9):
                t=k/8
                x=x0+dx*t**1.65;y=y0+dy*t
                span=w*max(0,1-t)**.81
                left.append((x-span,y));right.append((x+span,y))
            d.polygon(left+right[::-1],fill=col)
            if tile==13 and n%5==1:
                d.line([(x0+dx*(i/8)**1.65,y0+dy*i/8) for i in range(9)],fill=(159,132,72,255),width=3)
                for k in range(5):
                    t=.74+.053*k;x=x0+dx*t**1.65;y=y0+dy*t
                    d.ellipse((x-8+k,y-4,x+7-k,y+4),fill=(181,148,80,255))
        put(tile,s)
    # Fallen leaves in two dissimilar sparse groups. No rectangle underlay.
    for tile in (14,15):
        rng=Random(9222+tile)
        s=Image.new('RGBA',(OS*N,OS*N),(144,109,66,0))
        for j in range(23):
            xi=rng.uniform(.09,.91)*N*OS
            yi=rng.uniform(.09,.91)*N*OS
            if (xi/(N*OS)-.5)**2+(yi/(N*OS)-.5)**2>.215:continue
            base=maple if j%3 else green
            box=m[rng.randrange(9)] if j%3 else g[rng.randrange(2)]
            stamp(s,leaf(base,box,round(N*OS*rng.uniform(.046,.124)),rng.randrange(-180,180),rng.uniform(.13,.62)),xi,yi)
        put(tile,s)
    atlas.save(RES/'ParkLeaves.png',optimize=True)
    b=Image.open(srcdir/'tree_bark_03_diff_1k.jpg').convert('RGB').resize((256,256),Image.Resampling.LANCZOS)
    ImageEnhance.Color(b).enhance(.58).save(RES/'ParkBark.jpg',quality=91,subsampling=0,optimize=True)

if __name__=='__main__':
    args=ArgumentParser()
    args.add_argument('source',type=Path)
    bake(args.parse_args().source)
