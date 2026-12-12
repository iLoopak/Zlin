"""Serialized 4 m join and real triangle coverage from the terrace probe."""
from pathlib import Path
from struct import unpack,calcsize
from math import cos,sin,radians,tan
from runpy import run_path
import numpy as np
from shapely import union_all
from shapely.geometry import Polygon,box

ROOT=Path(__file__).resolve().parents[2]
RES=ROOT/'District'/'Assets'/'Resources'
Tile=run_path(str(Path(__file__).with_name('check-north.py')))['Tile']
GAP=(-144,-176,60,-40)

def read_vista():
    grids=[]
    with (RES/'TowerVista.bytes').open('rb') as f:
        def read(fmt):return unpack('<'+fmt,f.read(calcsize('<'+fmt)))
        assert read('4sB')==(b'ZTV2',3)
        for expected in ((-520,-520,-144,528,8),(-144,-520,592,-176,8),(*GAP,4)):
            x,z,r,b,step=read('4hB')
            assert (x,z,r,b,step)==expected
            w=(r-x)//step+1;h=(b-z)//step+1
            g=np.frombuffer(f.read(w*h*2),dtype='<i2').reshape(h,w)*.01
            kinds=set(f.read((w-1)*(h-1)))
            assert kinds<=set(range(6)) and len(kinds)>=2
            assert -25<g.min()<g.max()<76
            grids.append(((x,z,r,b,step),g))
        n,=read('H')
        assert 90<n<=172
        footprint=union_all([box(*rect[:4])for rect,_ in grids])
        for _ in range(n):
            num,y,k=read('BHB')
            ring=Polygon([read('ff')for _ in range(num)])
            assert not ring.exterior.is_ccw and ring.is_valid and ring.area>20
            assert 260<=y<=1750 and k<=2 and footprint.covers(ring)
        assert not f.read(1)
    return grids,n

def verify_join(grids,scene):
    site,north,city,slope=scene
    (_,west),(_,south),(_,corner)=grids
    def rim(tile,x,z):return tile.terrain[(z-tile.z0)//4,(x-tile.x0)//4]
    seams=[]
    for i,z in enumerate(range(-520,529,8)):
        if z< -176: assert abs(west[i,-1]-south[i,0])<.001
        elif z< -40:
            assert abs(west[i,-1]-corner[(z+176)//4,0])<.001
        else:
            tile=site if z<148 else north if z<348 else slope
            seams.append(abs(west[i,-1]-rim(tile,-144,z)))
    for i,x in enumerate(range(-144,593,8)):
        if x<=60:assert abs(south[-1,i]-corner[0,(x+144)//4])<.001
        else:seams.append(abs(south[-1,i]-rim(site if x<336 else city,x,-176)))
    for i,x in enumerate(range(-144,61,4)):
        seams.append(abs(corner[-1,i]-rim(site,x,-40)))
    for i,z in enumerate(range(-176,-39,4)):
        seams.append(abs(corner[i,-1]-rim(site,60,z)))
    assert max(seams)<.005
    return seams

def ground_tile(tile):
    # Not the site's bounding rectangle: some cells were never rendered.
    xy=np.concatenate(tile.layers)
    x,z=xy.reshape(-1,2).T
    u0=(x-tile.x0)/4;v0=(z-tile.z0)/4
    i=np.minimum(u0.astype(int),tile.terrain.shape[1]-2)
    j=np.minimum(v0.astype(int),tile.terrain.shape[0]-2)
    u=u0-i;v=v0-j
    a,b,c,d=tile.terrain[j,i],tile.terrain[j,i+1],tile.terrain[j+1,i],tile.terrain[j+1,i+1]
    y=np.where(u+v<=1,a*(1-u-v)+b*u+c*v,d*(u+v-1)+b*(1-v)+c*(1-u))+.1
    return np.stack((x,y,z),axis=-1).reshape(-1,3,3)

def vista_tile(rect_grid):
    (x,z,r,b,step),g=rect_grid
    xx,zz=np.meshgrid(np.arange(x,r+1,step),np.arange(z,b+1,step))
    h=np.stack((xx,g+.1,zz),axis=-1)
    a=h[:-1,:-1].reshape(-1,3);b=h[1:,:-1].reshape(-1,3)
    c=h[:-1,1:].reshape(-1,3);d=h[1:,1:].reshape(-1,3)
    return np.concatenate((np.stack((a,b,c),axis=1),np.stack((b,d,c),axis=1)))

def rays(site,heading,sx=.59,sy=.85,aspect=1.6):
    ring=np.asarray(site.parcels[34334173][0].exterior.coords[:-1])
    for a,b in zip(np.roll(ring,1,axis=0),ring):
        d=b-a
        length=np.linalg.norm(d)
        if length>70 and d[0]<-.95*length:break
    else:raise ValueError('terrace footprint does not match')
    axis=-d/length
    p=(a+b)*.5+axis*24.67+np.array([-axis[1],axis[0]])*8.48
    k=(1-.63)/.72
    tilt=radians(25+19*k*k*(3-2*k))
    o=radians(heading-13);b=radians(heading)
    az=np.array([sin(b),0,cos(b)])
    f=cos(tilt)*az+np.array([0,-sin(tilt),0])
    right=np.array([cos(b),0,-sin(b)])
    up=sin(tilt)*az+np.array([0,cos(tilt),0])
    # Fixture 05b's settled Follow.cs, magnification=1, no lead, eyes
    # at the physical 64.085 m terrace + 0.006 m footing + 0.30 m.
    focus=np.array([p[0]-.76*cos(o)+2.62*sin(o),64.391,p[1]+.76*sin(o)+2.62*cos(o)])
    eye=focus-f*25.9
    d=f+tan(radians(19))*((2*sy-1)*up+aspect*(2*sx-1)*right)
    return eye,d                  # parameter is camera-forward depth

def hit(mesh,eye,d):
    e=mesh[:,1]-mesh[:,0];f=mesh[:,2]-mesh[:,0]
    h=np.cross(d,f);s=eye-mesh[:,0];q=np.cross(s,e)
    det=np.einsum('ij,ij->i',e,h)
    u=np.einsum('ij,ij->i',s,h);v=q@d;t=np.einsum('ij,ij->i',f,q)
    front=(det>1e-8)&(u>=0)&(v>=0)&(u+v<=det)&(t>0)&(t<440*det)
    hits=np.flatnonzero(front)
    if not len(hits):return None
    t=np.min(t[hits]/det[hits])
    return t,eye+d*t

def verify_views(scene,grids):
    site,north,city,slope=scene
    # Match the actual tile selection in Survey: no use of non-rendered
    # sites height cells, graphics-only passage holes are untouched.
    ground=ground_tile(site)
    ground=ground[(ground[:,:,0].min(axis=1)<336)&(ground[:,:,2].min(axis=1)<148)]
    prior=np.concatenate([ground,ground_tile(north),ground_tile(city),ground_tile(slope),
                           vista_tile(grids[0]),vista_tile(grids[1])])
    fill=vista_tile(grids[2])
    tri=fill[:,:,(0,2)]
    u,v=tri[:,1]-tri[:,0],tri[:,2]-tri[:,0]
    area=u[:,0]*v[:,1]-u[:,1]*v[:,0]
    assert np.all(area<0)
    assert abs(-area.sum()*.5-27744)<.001 and len(fill)==3468
    for heading in (13,193):
        eye,d=rays(site,heading)
        a,b=hit(prior,eye,d),hit(fill,eye,d)
        if heading==13:
            assert a is not None and b is None
            print('05-terasa (north): all prior geometry remains; sample depth %.1f m'%a[0])
        else:
            assert a is None and b is not None,(a,b)
            x,y,z=b[1]
            assert 10<x<28 and 6<y<16 and -111<z< -89,(x,y,z)
            print('05b-terasa-jih: was a gap; actual southwest triangle at (%.2f, %.2f, %.2f), depth %.1f m'%(x,y,z,b[0]))
    return prior,fill

def check():
    scene=[Tile(n)for n in ('Site','North','Centre','Slope')]
    grids,n=read_vista()
    seams=verify_join(grids,scene)
    verify_views(scene,grids)
    print(f'{len(seams)} exact joined vertices; {n} non-playable outlines, {(RES/"TowerVista.bytes").stat().st_size} bytes')
    print('PASS: topology, 4 m southwest fill and unchanged north probe')

if __name__=='__main__':check()
