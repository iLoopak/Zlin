"""Regression test for the actual Unity resource, not just the generator input."""
import gzip
import json
import math
import struct
from pathlib import Path
import numpy as np
from shapely import union_all
from shapely.geometry import LineString,Polygon,Point,box
from north import base, RES, TOPS

class Tile:
    def __init__(self,name,resources=RES):
        with (resources/(name+'.bytes')).open('rb') as f:
            def read(fmt):
                return struct.unpack('<'+fmt,f.read(struct.calcsize('<'+fmt)))
            def points():
                n,=read('i')
                return np.frombuffer(f.read(n*8),dtype='<f4').reshape(-1,2).astype(float)
            self.parcels={}
            if name=='Site':
                self.x0,self.z0,self.x1,self.z1=-144,-176,368,180
            else:
                magic,self.x0,self.z0,self.x1,self.z1=read('4s4i')
                assert magic==b'ZL01'
            w,h=(self.x1-self.x0)//4+1,(self.z1-self.z0)//4+1
            self.terrain=np.frombuffer(f.read(w*h*4),dtype='<f4').reshape(h,w).astype(float)
            assert np.isfinite(self.terrain).all()
            for _ in range(read('i')[0]):
                i,top=read('if')
                if name!='Site': levels,=read('i')
                ring=Polygon(points())
                tris=points().reshape(-1,3,2)
                if name!='Site':
                    assert ring.is_valid and not ring.exterior.is_ccw
                    assert abs(sum(Polygon(t).area for t in tris)-ring.area)<.02
                self.parcels.setdefault(i,[]).append(ring)
            self.layers=[points().reshape(-1,3,2) for _ in range(6 if name=='Site' else 4)]
            self.curbs=points().reshape(-1,2,2)
            self.trees=points()
            self.benches=points()
            if name=='Site':
                self.poles=np.vstack([points(),points()])
                self.offset=(-135,-161)
                self.chart=np.frombuffer(f.read(),dtype='u1').reshape(636,960,4)[:,:,0]
            else:
                x,z,w,h=read('4i')
                self.offset=(x,z)
                self.chart=np.frombuffer(f.read(),dtype='u1').reshape(h,w)
    def height(self,p):
        x,z=p
        i,j=(x-self.x0)/4,(z-self.z0)/4
        a,b=math.floor(i),math.floor(j)
        u,v=i-a,j-b
        y=self.terrain[b:b+2,a:a+2]
        return y[0,0]*(1-u-v)+y[0,1]*u+y[1,0]*v if u+v<=1 else y[1,1]*(u+v-1)+y[0,1]*(1-v)+y[1,0]*(1-u)
    def surface(self,p):
        x,z=p
        return self.chart[int((z-self.offset[1])*2),int((x-self.offset[0])*2)]
    def coverage(self):
        full=np.vstack(self.layers)
        assert np.isfinite(full).all()
        a,b,c=full[:,0,:],full[:,1,:],full[:,2,:]
        area=((b-a)[:,1]*(c-a)[:,0]-(b-a)[:,0]*(c-a)[:,1])/2
        assert area.min()>-1e-5,area.min()
        assert abs(sum(area)-(self.x1-self.x0)*(self.z1-self.z0))<.1,sum(area)
        # Each triangle must sit on just one plane of a 4 m terrain cell.
        pos=(full-np.array([self.x0,self.z0]))/4
        cells=np.floor(pos.mean(axis=1))
        local=pos-cells[:,None,:]
        assert local.min()>-1e-4 and local.max()<1.0001
        diagonals=local.sum(axis=2)
        assert np.all((diagonals.max(axis=1)<1.0001)|(diagonals.min(axis=1)>.9999))
        print(len(full),'ground triangles; surface area %.1f m²'%sum(area))

def sweep(label,coords,radius,rate,terrain,obstacles,road=True,chart=None):
    path=LineString(coords)
    assert path.distance(obstacles)>=radius,(label,path.distance(obstacles))
    n=math.ceil(path.length/.25)
    samples=[path.interpolate(i/n,normalized=True).coords[0] for i in range(n+1)]
    heights=[terrain(*p).height(p) for p in samples]
    if road:
        misses=[p for p in samples if (chart or terrain)(*p).surface(p)!=137]
        assert not misses,(label,'road not present in chart',misses[:4])
    slope=max(abs(q) for q in np.diff(heights))/(path.length/n)
    print(f'{label}: {path.length:.1f} m; {path.length/rate:.1f} s at {rate} m/s; max sampled slope {100*slope:.1f}%; min axis clearance {path.distance(obstacles):.2f} m')
    assert slope<(.21 if road else .25)

def check():
    old=Tile('Site'); tile=Tile('North');tile.coverage()
    assert tile.offset==(-135,144) and tile.chart.shape==(392,960)
    assert np.array_equal(old.terrain[81],tile.terrain[0])
    assert np.all(tile.chart[2,25:930]!=213) and tile.surface((1,328))==213
    assert set(tile.parcels)==set(TOPS)|{21292203}
    _,ways,pts=json.loads(gzip.decompress((base/'north.json.gz').read_bytes()))
    for i in TOPS:
        assert tile.parcels[i][0].hausdorff_distance(Polygon(ways[str(i)][1]))<.06
    assert len(pts['tree'])==len(tile.trees)==23 and len(tile.benches)==7
    assert abs(box(-124,-22,334,328).union(box(86,-150,334,-22)).area-192044)<.01
    obstacles=union_all([p for t in (old,tile)for lot in t.parcels.values()for p in lot]+
                        [Point(x,z).buffer(.31)for x,z in np.vstack([tile.trees,old.trees,old.poles])]+
                        [box(x-1,z-.305,x+1,z+.305) for x,z in np.vstack([tile.benches,old.benches])])
    def terrain(x,z): return tile if z>=148 else old
    def chart(x,z): return tile if z>=144 else old
    def saved(i): return ways[str(i)][1]
    loop=[(207,133)]+saved(1329620599)+saved(38287832)+saved(290676784)+saved(38196816)+saved(290670372)+saved(38749355)[1:4]
    sweep('Desátá > Trávník > Dvacátá',loop,1.05,6.4,terrain,obstacles,chart=chart)
    sweep('Vavrečkova',saved(97117982)+saved(290670372)+saved(290670373),1.05,6.4,terrain,obstacles,chart=chart)
    sweep('14|15 on foot',[(97,249.6),(207,249.6)],.37,3.35,terrain,obstacles,False)
    sweep('Trávník > east',list(reversed(saved(38290904)))+saved(1333562671)[:3],1.05,6.4,terrain,obstacles,chart=chart)
    for x in (105.5,196.6,207,310.5):
        a,b=old.height((x,147.99)),tile.height((x,148.01))
        assert abs(a-b)<.005,(x,a,b)
        assert old.surface((x,143))==tile.surface((x,149))==137
    print('PASS: unchanged seam, four connections, chart, shells, grade, road and pedestrian alignments')

if __name__=='__main__': check()
