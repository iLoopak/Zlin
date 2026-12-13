"""Small reusable stone repairs following the existing Dusk bond and Site DMR."""
from math import floor, ceil, cos, sin, tau

from kit import Part, STONE, METAL


def cell_split(points):
    """Split convex faces at the real 4 m terrain triangle boundaries."""
    pieces=[points]
    for axis in (lambda x,y:x,lambda x,y:y,lambda x,y:x+y):
        values=[axis(*p) for p in points]
        for k in range(floor(min(values)/4)+1,ceil(max(values)/4)):
            cut=k*4
            out=[]
            for poly in pieces:
                distances=[axis(*p)-cut for p in poly]
                if min(distances)>-.0001 or max(distances)<.0001:
                    out.append(poly)
                    continue
                a,b=[],[]
                for j,q in enumerate(poly):
                    p=poly[j-1]
                    l,r=distances[j-1],distances[j]
                    if (l<-.0001 and r>.0001) or (l>.0001 and r<-.0001):
                        hit=tuple(m+(n-m)*l/(l-r) for m,n in zip(p,q))
                        a.append(hit)
                        b.append(hit)
                    if r<.0001:a.append(q)
                    if r>-.0001:b.append(q)
                out.extend((a,b))
            pieces=out
    return pieces


class Flags(Part):
    """Local setts and ironwork. Never offset or replace simulation surfaces."""
    def __init__(self,site,name):
        super().__init__(name)
        self.site=site

    def lay(self,tone,points,height=.112):
        for poly in cell_split(points):
            self.face(tone,*[(x,y,self.site.grade(x,y)+height) for x,y in poly])

    def rect(self,tone,x0,x1,y0,y1,height=.112):
        assert x1>x0 and y1>y0
        self.lay(tone,((x0,y0),(x1,y0),(x1,y1),(x0,y1)),height)

    def flags(self,tone,x,y,count=1):
        # Dusk: .60 x .40 m offset bond, half-length shift on odd courses.
        row=floor(y/.4)
        l=.6*floor(x/.6+.5*(row%2))-.30*(row%2)
        self.rect((tone,STONE,0),l,l+.6*count,row*.4,(row+1)*.4)

    def grating(self,x,y,width,depth,n):
        x0,x1,y0,y1=x-width/2,x+width/2,y-depth/2,y+depth/2
        self.rect((0x474843,METAL,0),x0,x1,y0,y1,.118)
        self.rect(0x282e2e,x0+.028,x1-.028,y0+.027,y1-.027,.123)
        for j in range(n):
            q=x0+.041+(width-.082)*(j+.5)/n
            self.rect((0x77756b if j%7!=2 else 0x806454,METAL,0),q-.018,q+.018,y0+.018,y1-.018,.129)

    def cleanout(self,x,y,r):
        for radius,tone,height in ((1.24,0x928779,.114),(1,0x363c3c,.12),(.892,0x666762,.125),
                                   (.351,0x394244,.131),(.264,0x797876,.135)):
            n=24 if radius>.4 else 8
            self.lay((tone,METAL,0),[(x+cos(i*tau/n)*r*radius,y+sin(i*tau/n)*r*radius) for i in range(n)],height)
        for i in range(12):
            self.lay(0x343e3e,[(x+cos(a*tau/12)*r*b,y+sin(a*tau/12)*r*b)
                             for a,b in ((i,.75),(i+.88,.75),(i+.68,.48),(i+.3,.48))],.13)

    def socket(self,x,y):
        # Flush with the flags if the corresponding post is later taken out.
        for r,tone,height in ((.26,0x938776,.114),(.211,0x404039,.12),(.164,0x807566,.126)):
            self.lay((tone,METAL,0),[(x+cos(i*tau/12)*r,y+sin(i*tau/12)*r) for i in range(12)],height)
        for dx in (-.122,.122):
            for dy in (-.122,.122):
                self.rect(0xb7af98,x+dx-.018,x+dx+.018,y+dy-.018,y+dy+.018,.129)

    def tree_grille(self,x,y):
        # There is already a tree in the square. No new plant or collider.
        self.rect((0x736d60,METAL,0),x-1,x+1,y-1,y+1,.116)
        self.rect(0x282e2d,x-.916,x+.916,y-.916,y+.916,.121)
        for sign in (-1,1):
            for i in range(-7,8):
                x0=x+.12*i
                gap=.304 if abs(i)<3 else .009
                a,b=sorted((y+sign*gap,y+sign*.91))
                self.rect((0x655f56 if i%6==0 else 0x535756,METAL,0),
                          x0-.038,x0+.038,a,b,.128)
        self.lay(0x47372b,[(x+cos(i*tau/14)*.356,y+sin(i*tau/14)*.356) for i in range(14)],.131)
