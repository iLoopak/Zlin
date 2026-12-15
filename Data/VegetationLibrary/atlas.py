"""One rehearsal palette for all nine assets; no network and no street photographs."""
from math import atan2, cos, pi, sin
from pathlib import Path
from random import Random

from PIL import Image, ImageChops, ImageDraw, ImageOps

HERE=Path(__file__).resolve().parent
RES=HERE.parents[1]/'District/Assets/Resources'
N=256
OS=3


def mix(a,b,t):
    return tuple(round(x+(y-x)*t) for x,y in zip(a,b))


def leaf(canvas,p,q,width,colour,kind,rng):
    # Material comes from an original silhouette and vein pattern. Keeping
    # the edge and detail at three times resolution gives the cutoff a proper rim.
    px,py=p; dx,dy=q[0]-px,q[1]-py
    length=(dx*dx+dy*dy)**.5
    rx,ry=-dy/length,dx/length
    bend=rng.uniform(-.135,.135)
    def map_(t,w):
        w=(w+bend*sin(t*pi))*width
        return px+t*dx+rx*w,py+t*dy+ry*w
    steps=22 if kind in ('oak','birch') else 16
    outline=[]
    for i in range(steps+1):
        t=i/steps
        if not i or i==steps:
            w=0.
        elif kind=='oak':
            w=sin(pi*t)**.60*(.66+.23*cos(t*pi*10+.4))
        elif kind=='birch':
            w=(1-t)**.70*min(t*6,1)*(.97-.14*(i%2))
        elif kind=='fern':
            w=sin(pi*t)**.78*(1-.38*t)
        else:
            w=sin(pi*t)**.62*(.84+.13*t)
        outline.append((t,w))
    left=[map_(t,-w) for t,w in outline]
    right=[map_(t,w*.91) for t,w in outline]
    d=ImageDraw.Draw(canvas)
    lighter=mix(colour,(175,182,105),rng.uniform(.10,.19))
    shadow=mix(colour,(48,63,38),.29)
    spine=[map_(t,0) for t,_ in outline]
    d.polygon(left+right[::-1],fill=(*colour,255))
    d.polygon(spine+right[::-1],fill=(*shadow,255))
    d.line(spine[1:-1],fill=(*lighter,240),width=2 if length>36 else 1)
    if kind in ('oak','birch','round'):
        for j in range(2,7):
            t=j/8
            f=outline[round(t*steps)][1]
            for side in (-1,1):
                d.line((map_(t,0),map_(t+.065,side*f*.62)),fill=(*lighter,218),width=1)


def panels(tile,kind):
    rng=Random(81285+tile*247)
    ink={'oak':(85,106,52),'birch':(103,125,62),'fern':(77,107,48),
         'round':(82,112,62),'flower':(91,113,60)}[kind]
    s=Image.new('RGBA',(N*OS,N*OS),(*ink,0))
    d=ImageDraw.Draw(s)
    size=N*OS
    co=lambda x,y:(x*size,y*size)
    def spine(t):
        curve=(-.16 if tile%2 else .13)*sin(t*pi*.73)
        return co(.50+curve,.891-t*.715)
    if kind=='round':
        for k in range(9):
            c=.35+rng.random()*.32
            start=co(c,.882+rng.uniform(-.029,.025))
            end=co(c+rng.uniform(-.25,.25),.26+rng.random()*.42)
            stem=(*mix(ink,(93,80,40),.44),255)
            d.line((start,end),fill=stem,width=4)
            for az in (1.19,-.24,-1.52):
                angle=az+rng.uniform(-.26,.23)
                scale=size*rng.uniform(.09,.14)
                tip=end[0]+sin(angle)*scale,end[1]-cos(angle)*scale
                leaf(s,end,tip,scale*.33,mix(ink,(120,143,78),rng.random()*.57),'round',rng)
        return s

    d.line([spine(t/17) for t in range(18)],fill=(109,91,55,255),width=6)
    count={'oak':14,'birch':21,'fern':23,'flower':16}[kind]
    for j in range(count):
        t=.11+.87*j/count
        anchor=spine(t)
        side=-1 if j%2 else 1
        length=size*(.287 if kind=='oak' else .207 if kind=='fern' else .196)*(.65+.45*sin(pi*t))*rng.uniform(.79,1.14)
        if kind=='fern':
            length*=1.25*(.84+.24*sin(pi*t))*(1-.53*t)
        angle=side*rng.uniform(.80,1.27)
        if kind=='fern':angle=side*(1.15-.37*t)
        twig=anchor[0]+sin(angle)*length*.22,anchor[1]-cos(angle)*length*.22
        tip=anchor[0]+sin(angle)*length,anchor[1]-cos(angle)*length
        d.line((anchor,twig),fill=(124,108,58,255),width=3)
        colour=mix(ink,(151,152,83) if kind!='fern' else (111,141,55),rng.uniform(.03,.62))
        leaf(s,twig,tip,length*({'oak':.365,'birch':.24,'fern':.223,'flower':.24}[kind]),colour,kind,rng)
        if kind=='oak' and j in (3,6,9,10):
            # Two irregular sprays off this short lateral, no ornamental
            # equal-width fishbone on the silhouette side.
            lateral=(twig[0]+side*length*.38,twig[1]-length*.22)
            d.line((twig,lateral),fill=(114,98,57,255),width=3)
            for radius,turn in ((.60,-.29),(.74,.49)):
                aa=angle+turn*side
                tip2=lateral[0]+sin(aa)*length*radius,lateral[1]-cos(aa)*length*radius
                leaf(s,lateral,tip2,length*.235,mix(colour,(111,134,64),.25),'oak',rng)
        if kind=='flower' and (j in (5,8,11,13,15)):
            x,y=tip[0]-.023*side*size,tip[1]-.044*size
            d.line((twig,(x,y)),fill=(104,106,58,255),width=3)
            for b in range(22):
                angle=b*2.39996
                r=.045*size*(b/22)**.5
                q=x+cos(angle)*r,y+sin(angle)*r*.69
                for petal in range(4):
                    theta=petal*pi/2+b*.4
                    cx=q[0]+cos(theta)*5.1;cy=q[1]+sin(theta)*5.1
                    tint=(235,216,179) if (b+j+petal)%3 else (220,196,160)
                    d.ellipse((cx-5.7,cy-5.6,cx+5.75,cy+5.7),fill=(*tint,255))
                d.ellipse((q[0]-2.9,q[1]-2.9,q[0]+2.9,q[1]+2.9),fill=(183,147,65,255))
    return s


def bake(destination):
    leaves=Image.open(RES/'ParkLeaves.png').convert('RGBA')
    assert leaves.size==(4*N,4*N)
    for slot,shape in {4:'oak',5:'oak',8:'birch',9:'round',10:'fern',11:'flower'}.items():
        leaves.paste(panels(slot,shape).resize((N,N),Image.Resampling.LANCZOS),
                     ((slot%4)*N,(3-slot//4)*N))
    leaves.save(destination/'FloraLeaves.png',optimize=True)

    source=Image.open(RES/'ParkBark.jpg').convert('L').resize((N,N),Image.Resampling.LANCZOS)
    bark=Image.new('RGB',(N*3,N))
    bark.paste(ImageOps.colorize(source,(45,38,33),(125,109,91)),(0,0))
    bark.paste(ImageOps.colorize(source,(40,35,29),(111,92,70)),(N,0))
    rng=Random(10214)
    pale=ImageOps.colorize(source,(117,111,103),(224,220,199))
    lay=Image.new('RGBA',(N,N),(0,0,0,0))
    d=ImageDraw.Draw(lay)
    for j in range(44):
        x=rng.randint(8,247);y=rng.randint(4,251)
        w=rng.randint(2,19);h=rng.uniform(.45,2.1)
        d.polygon([(x-w,y),(x-w*.44,y-h),(x+w*.61,y-h*1.1),(x+w,y+.45),
                   (x-w*.24,y+h)],fill=(64,61,55,rng.randint(64,156)))
        if j%6==0:
            d.line((x-w*.49,y+2.7,x+w*.63,y+1.6),fill=(230,225,199,119),width=1)
    pale=Image.alpha_composite(pale.convert('RGBA'),lay).convert('RGB')
    bark.paste(pale,(2*N,0))
    bark.save(destination/'FloraBark.jpg',quality=92,optimize=True,subsampling=0)
