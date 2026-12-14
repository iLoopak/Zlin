"""Independent check of the shipped ZCK1 meshes against the packed survey."""
from math import cos, sin
from pathlib import Path
from runpy import run_path
from struct import unpack_from
import sys
import numpy as np
from shapely.geometry import LineString, Point, Polygon
from shapely.ops import unary_union

SURVEY=Path(__file__).resolve().parents[1]/'Survey'
sys.path.insert(0,str(SURVEY))
from slope import read, SLOPE, xy, RES
Tile=run_path(str(SURVEY/'check-centre.py'))['Tile']
ORIGIN=np.array((252.133,706.1407))
C,S=cos(-.1725),sin(-.1725)
FRAME=np.array(((C,S),(-S,C)))
DATUM=-10.51
WAY=55971402


def kit(name):
    data=(RES/(name+'.bytes')).read_bytes()
    magic,n,c=unpack_from('<4sii',data)
    assert magic==b'ZCK1' and 0<n<65000 and c>0 and c%3==0 and len(data)==12+32*n+4*c
    v=np.frombuffer(data,dtype=[('p',('<f4',3)),('normal',('<f4',3)),('rgbk','4u1'),('glow','<f4')],
                    offset=12,count=n)
    ids=np.frombuffer(data,dtype='<u4',offset=12+32*n).reshape(-1,3)
    assert ids.max()<n and np.unique(ids).size==n
    pos,norm=v['p'].astype(float),v['normal'].astype(float)
    assert np.isfinite(pos).all() and (np.linalg.norm(pos,axis=1)<1000).all()
    assert np.allclose(np.linalg.norm(norm,axis=1),1.,atol=.0002)
    assert v['rgbk'][:,3].max()<=18 and 0<=v['glow'].min()<=v['glow'].max()<=16
    a,b,c=pos[ids].transpose(1,0,2)
    cross=np.cross(b-a,c-a)
    assert (np.einsum('ij,ij->i',cross,norm[ids[:,0]])>0).all(), 'degenerate or reversed facet'
    # Convert packed Unity coordinates to the local architectural plan.
    local=np.column_stack(((pos[:,[0,2]]-ORIGIN)@FRAME.T,pos[:,1]-DATUM))
    print('%s: %d vertices / %d triangles, h=%.2f…%.2f m'%
          (name,n,len(ids),min(local[:,2]),max(local[:,2])))
    return local[ids],v['rgbk'][ids[:,0],3]


def check():
    _,ways,_=read(SLOPE)
    tile=Tile('Slope')
    lot=tile.parcels[WAY][0]
    pin=Point(xy(17.6578863,49.2292963))  # Gahurova 292, OSM node 1880747797
    assert [k for k,ps in tile.parcels.items() if any(p.contains(pin)for p in ps)]==[WAY]
    assert 398<lot.area<400 and lot.hausdorff_distance(Polygon(ways[WAY][1]))<.13
    print('Gahurova 292: OSM %d under address node, %.3f m²'%(WAY,lot.area))
    body,kinds=kit('BataVilla')
    shade,_=kit('BataArbour')
    # Rendered ground-storey masonry section, not just the asset pivot.
    legs=[]
    for t in body[(kinds==3)|(kinds==2)]:
        if t[:,2].min()>=.6 or t[:,2].max()<=.6:continue
        cuts=[]
        for a,b in zip(t,np.roll(t,-1,axis=0)):
            if (a[2]<.6)!=(b[2]<.6):
                cuts.append((a[:2]+(b[:2]-a[:2])*(.6-a[2])/(b[2]-a[2]))@FRAME+ORIGIN)
        if len(cuts)==2 and lot.boundary.distance(LineString(cuts))<.2:
            legs.append(LineString(cuts))
    contour=unary_union(legs)
    delta=max(contour.distance(lot.boundary.interpolate(i,normalized=True)) for i in np.linspace(0,1,1600))
    assert delta<.86,delta  # middle of door openings is not masonry
    assert lot.boundary.difference(contour.buffer(.13)).length<5
    print('Rendered stone & brick follow %.2f of %.2f m within 13 cm (openings excepted)'%
          (lot.length-lot.boundary.difference(contour.buffer(.13)).length,lot.length))
    assert body[:,:,2].max()>17 and shade[:,:,2].min()>3.3
    assert {2,3,5,6,8,10}<=set(kinds)
    # World-space interlock with existing paved OSM 33878428 and grade.
    drive=LineString(ways[33878428][1])
    points=np.array([[u,-2.36]for u in np.linspace(-4.4,26.2,155)])@FRAME+ORIGIN
    offset=max(drive.distance(Point(p))for p in points)
    print('Aisle centre vs. original drive: max offset %.3f m'%offset)
    assert offset<.1
    # Geometric portal width at player height. Collider sweeps also run via -bataVilla.
    solid=body[(body[:,:,2].max(axis=1)>.38)&(body[:,:,2].min(axis=1)<2.64)]
    clearance=np.maximum(solid[:,:,1].min(axis=1)+2.36,-2.36-solid[:,:,1].max(axis=1))
    relevant=(solid[:,:,0].max(axis=1)>-6)&(solid[:,:,0].min(axis=1)<30)
    assert clearance[relevant].min()>1.01,clearance[relevant].min()
    print('Minimum one-side clearance at the arcade: %.3f m'%clearance[relevant].min())
    slabs=body[(kinds==3)&(body[:,:,2].max(axis=1)<.27)&(np.ptp(body[:,:,2],axis=1)<.09)]
    aprons=slabs[(slabs[:,:,1].min(axis=1)<-1.73)&(slabs[:,:,1].max(axis=1)>-3.34)]
    assert len(aprons)>125
    offsets=[a[2]+DATUM-tile.height(a[:2]@FRAME+ORIGIN)-.1 for a in aprons.reshape(-1,3)]
    assert np.allclose(offsets,.026,atol=.001)
    print('PASS: address, masonry, profile, two open pavilions and terrain fit')


if __name__=='__main__':check()
