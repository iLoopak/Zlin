"""Recreate just the connected KUC courtyard mask from the shipped survey; never write the tile."""
from collections import defaultdict, deque
from pathlib import Path
import argparse
import re
from hashlib import sha256
import struct
import math
import sys
CENTRE='53867dc69fbeca2423a023c58a34aa1022ef8e8adf3b7012ac6d98e2909a473d'
MASK='a96f0079846454a8492ad476571afbcda6d9baff8fada47bff53a3bd2baeb48b'
ROUTE=[(410.4,-137.46),(415.3,-137.5),(430,-138),(461,-138),(461.2,-149)]
def cut(b,fmt,p):
    return struct.unpack_from('<'+fmt,b,p),p+struct.calcsize('<'+fmt)

class Tile:
    def __init__(self,data):
        def read(fmt):
            nonlocal p
            a,p=cut(data,fmt,p)
            return a
        def points():
            nonlocal p
            n,=read('i'); end=p+n*8
            rows=tuple(struct.iter_unpack('<ff',memoryview(data)[p:end]))
            assert len(rows)==n
            p=end
            return rows
        p=0
        signature,self.x0,self.z0,self.x1,self.z1=read('4s4i')
        assert signature==b'ZL01'
        w=1+(self.x1-self.x0)//4; h=1+(self.z1-self.z0)//4
        self.heights=read(f'{w*h}f');self.width=w
        self.parcels=[]
        n,=read('i')
        for _ in range(n):
            key,top,stories=read('ifi')
            self.parcels.append((key,top,stories,points(),points()))
        self.layers=[]
        for _ in range(4):
            q=points()
            assert len(q)%3==0
            self.layers.append([q[i:i+3] for i in range(0,len(q),3)])
        self.curbs=points();self.trees=points();self.benches=points()
        x,z,w,h=read('4i')
        self.chart=(x,z,w,h,data[p:])
        assert len(data)-p==w*h, (len(data)-p,w*h)
    def grade(self,pos):
        x,z=pos
        x=(x-self.x0)*.25;z=(z-self.z0)*.25
        i,j=int(x),int(z);u,v=x-i,z-j
        w=self.width;g=self.heights
        a,b,c,d=g[j*w+i],g[j*w+i+1],g[(j+1)*w+i],g[(j+1)*w+i+1]
        return a*(1-u-v)+b*u+c*v if u+v<=1 else d*(u+v-1)+b*(1-v)+c*(1-u)
    def surface(self,pos):
        x,z,w,h,chart=self.chart
        return chart[int((pos[1]-z)*2)*w+int((pos[0]-x)*2)]
def cmp(a,b,c):
    return (b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0])
def area(poly):
    # The translated form avoids cancellation at large eastings.
    return .5*sum(cmp(poly[0],poly[i],poly[i+1]) for i in range(1,len(poly)-1)) if poly else 0
def inside(p,poly):
    # Local world coordinates, not geography lat/lon.
    x,z=p
    return sum((a[1]>z)!=(b[1]>z) and x<(b[0]-a[0])*(z-a[1])/(b[1]-a[1])+a[0]
               for a,b in zip(poly,poly[1:]+poly[:1]))%2!=0
def centre(t):
    return tuple(sum(co[i] for co in t)/3 for i in (0,1))
def bbox(t):
    x,z=zip(*t)
    return min(x),min(z),max(x),max(z)
def edge_key(a,b):
    return tuple(sorted((tuple(round(x,4) for x in a),tuple(round(x,4) for x in b))))
def segment(p,a,b):
    x,z=p;dx,dz=b[0]-a[0],b[1]-a[1]; norm=dx*dx+dz*dz
    v=0 if norm==0 else max(0,min(1,((x-a[0])*dx+(z-a[1])*dz)/norm))
    return math.hypot(x-a[0]-v*dx,z-a[1]-v*dz)
def distance(p,poly):
    return 0 if inside(p,poly) else min(segment(p,a,b) for a,b in zip(poly,poly[1:]+poly[:1]))
def overlap(subject,clip):
    sign=1 if area(clip)>0 else -1
    r=list(subject)
    for a,b in zip(clip,clip[1:]+clip[:1]):
        poly=r;r=[]
        if not poly:break
        q=poly[-1]; qd=sign*cmp(a,b,q)
        for p in poly:
            pd=sign*cmp(a,b,p)
            if (qd>=0)!=(pd>=0):
                t=qd/(qd-pd)
                r.append((q[0]+(p[0]-q[0])*t,q[1]+(p[1]-q[1])*t))
            if pd>=0:r.append(p)
            q,qd=p,pd
    return abs(area(r))
def island(tile):
    grass=tile.layers[3]
    assert len(grass)==45467
    seeds=[i for i,t in enumerate(grass) if inside((431.03,-139.14),t)]
    assert len(seeds)==1
    edge=defaultdict(list)
    for i,t in enumerate(grass):
        x0,z0,x1,z1=bbox(t)
        if x1<398 or z1< -171 or x0>454 or z0> -100:continue
        for a,b in zip(t,t[1:]+t[:1]):
            edge[edge_key(a,b)].append(i)
    reached=set(seeds); todo=deque(seeds)
    while todo:
        t=grass[todo.popleft()]
        for a,b in zip(t,t[1:]+t[:1]):
            for k in edge[edge_key(a,b)]:
                if k not in reached:
                    reached.add(k);todo.append(k)
    expected=sorted(reached)
    assert len(expected)==237
    total_area=sum(abs(area(grass[i])) for i in expected)
    print(f'Grass: {len(grass):,} faces; edge-connected mask: {len(reached)} faces, {total_area:.4f} m²; seed #{seeds[0]}.')
    assert abs(total_area-989.6834)<.00015
    packed=struct.pack(f'<{len(expected)}i',*expected)
    assert sha256(packed).hexdigest()==MASK
    envelope=(min(grass[i][j][0] for i in expected for j in range(3)),min(grass[i][j][1] for i in expected for j in range(3)),max(grass[i][j][0] for i in expected for j in range(3)),max(grass[i][j][1] for i in expected for j in range(3)))
    print('bounds',envelope)
    def overlaps(a,b):
        return a[0]<b[2] and a[1]<b[3] and a[2]>b[0] and a[3]>b[1]
    near=[[(t,bbox(t)) for t in layer if overlaps(bbox(t),envelope)] for layer in tile.layers[:3]]
    totals=[0.0]*3
    for i in expected:
        tr=grass[i];bb=bbox(tr)
        for k,items in enumerate(near):
            totals[k]+=sum(overlap(tr,t) for t,box in items if overlaps(bb,box))
    print('other layer overlap in m² (road, sett, parking):',totals)
    assert all(v<1e-7 for v in totals)
    return expected
def walk(tile,pts):
    parcels=[ring for _,_,_,ring,_ in tile.parcels if bbox(ring)[2]>399 and bbox(ring)[0]<480 and bbox(ring)[3]>-170 and bbox(ring)[1]<-97]
    prop=tuple(tile.trees)+tuple(tile.benches)
    seen=set()
    n=0
    min_clear=1e6
    max_grade=0
    L=0
    for a,b in zip(pts,pts[1:]):
        d=math.dist(a,b);L+=d
        N=math.ceil(d/.22);last=tile.grade(a)
        for j in range(N+1):
            t=j/N;x=a[0]+t*(b[0]-a[0]);z=a[1]+t*(b[1]-a[1])
            assert 336.38<=x<=905.62 and -168.62<=z<=327.62
            here=(x,z)
            h=tile.grade(here);n+=1
            if j:max_grade=max(max_grade,abs(h-last)/(d/N))
            last=h
            min_clear=min(min_clear, min(distance(here,r) for r in parcels),min(math.dist(here,p)-max(1.05 if p in tile.benches else .32,.21) for p in prop))
            seen.add(tile.surface(here))
    assert max_grade<.22 and min_clear>.38
    assert {tile.surface(pts[0]),tile.surface(pts[-1])}=={54}
    assert seen=={27,54}, seen
    print(f'Walk: {L:.2f} m, {n} samples, minimum static clearance {min_clear:.2f} m, maximum grade {100*max_grade:.2f}%.')

if __name__=='__main__':
    root=Path(__file__).resolve().parents[2]
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--resource',type=Path,default=root/'District/Assets/Resources/Centre.bytes',
                        help='Pinned compiled tile, or - for stdin. No regeneration is performed.')
    path=parser.parse_args().resource
    data=sys.stdin.buffer.read() if str(path)=='-' else path.read_bytes()
    assert sha256(data).hexdigest()==CENTRE,'Centre survey differs; re-audit the mask for a rebake.'
    tile=Tile(data)
    picked=island(tile)
    source=(root/'District/Assets/Scripts/KucForecourt.cs').read_text(encoding='utf-8')
    table=source.split('KucFaceRuns={',1)[1].split('};',1)[0]
    active=[i for a,b in re.findall(r'\((\d+),(\d+)\)',table) for i in range(int(a),int(b)+1)]
    assert active==picked, 'runtime mask differs from the edge-connected grass island'
    assert f'KucCentreSha="{CENTRE.upper()}"' in source
    walk(tile,ROUTE)
    print('PASS: unchanged survey, exact mask, no ground-layer overlap, existing paved approaches.')
