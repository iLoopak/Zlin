"""Audit the packaged road rather than the cooker plan JSON."""
from math import floor
import struct
import numpy as np
from shapely import contains_xy
from shapely.geometry import LineString, Point
from stredova_road import CONTENT, CROSSINGS, existing_surface

def inspect():
    with CONTENT.open('rb') as f:
        def take(fmt):return struct.unpack('<'+fmt,f.read(struct.calcsize('<'+fmt)))
        def points():
            n=take('i')[0]
            assert 0<=n<=10000
            return np.frombuffer(f.read(n*8),dtype='<f4').reshape(n,2)
        magic,x0,z0,w,h=take('4s4i')
        assert (magic,x0,z0,w,h)==(b'ZJ01',880,1016,417,369)
        drive,walk=(np.frombuffer(f.read(h*w),np.uint8).astype(float).reshape(h,w) for _ in range(2))
        mapping=np.frombuffer(f.read((h//2)*(w//2)),np.uint8)
        marks=[points().reshape(-1,3,2)for _ in range(3)]
        poles=[take('i4f')for _ in range(take('i')[0])]
        crossings=[take('q4f')for _ in range(take('i')[0])]
        one,back,north,route=[points()for _ in range(4)]
        assert f.read()==b''
    assert set(mapping)=={0,54,137}
    def edge(grid,x,z):
        x,z=(x-x0)*2,(z-z0)*2
        if not(0<=x<w-1 and 0<=z<h-1):return -999
        a,b=floor(x),floor(z)
        tx,tz=x-a,z-b
        return float((grid[b,a]*(1-tx)*(1-tz)+grid[b,a+1]*tx*(1-tz)+grid[b+1,a]*(1-tx)*tz+grid[b+1,a+1]*tx*tz-128)/16-.04)
    def dr(x,z):return edge(drive,x,z)
    def wk(x,z):return edge(walk,x,z)
    route_len=LineString(route).length
    assert 480<route_len<490 and route[0,0]<900 and route[-1,0]<900 and route[:,0].max()>1068
    assert max(np.linalg.norm(np.diff(route,axis=0),axis=-1))<.50
    assert dr(898.3,1040.3)>.65 and dr(899.9,1047.4)>.65 and dr(915.3,1054.9)>1
    assert dr(1065.426,1141.829)<-3 and wk(1065.426,1141.829)<0 # original forest corridor, not this road's mask
    assert dr(1057.1,1172.4)<-.3 and dr(1080.5,1188.9)<-.3 and dr(1011.16,1074.75)<-.2
    assert (one[0]>one[-1]).tolist()==[True,False] and all(np.abs(one[0]-[1073.6185,1180.9133])<.001)
    assert np.linalg.norm(np.round(back[0],3)-one[-1])<.005
    road,foot=existing_surface()
    assert {i for i,*_ in crossings}==set(CROSSINGS)
    for ident,ax,az,bx,bz in crossings:
        g=LineString([(ax,az),(bx,bz)])
        p=np.array([g.interpolate(s,normalized=True).coords[0] for s in np.linspace(.035,.965,13)])
        assert np.all(contains_xy(road.buffer(.015),p[:,0],p[:,1]))
        if ident!=388170103:assert min(wk(x,z) for x,z in p)>.19,(ident,p)
    assert len(marks[2])>=4
    for k,data in enumerate(marks):
        assert len(data)>0
        poly=road.buffer(.016) if k<2 else foot.difference(road).buffer(.016)
        assert np.all(contains_xy(poly,data[:,:,0],data[:,:,1]))
    assert len(poles)>=9
    for kind,x,z,fx,fz in poles:
        assert dr(x,z)<-.39 and Point(x,z).distance(road)>.4
        assert abs(fx*fx+fz*fz-1)<.015
    assert not np.any((drive>=130)&(walk<129))
    print(f'PASS: {route_len:.1f} m verified path with legal return, {len(crossings)} source crossings, {len(poles)} posts, no forest or private lane aperture.')
    print('PASS: existing asphalt contains all painted markings; tactile marks are on the walking side.')

if __name__=='__main__':
    inspect()
