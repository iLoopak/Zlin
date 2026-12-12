"""Validate serialized silhouette data and representative shallow terrace rays."""
from pathlib import Path
from struct import unpack,calcsize
from math import cos,sin,radians
from runpy import run_path
import numpy as np
from shapely.geometry import Polygon,box

ROOT=Path(__file__).resolve().parents[2]
RES=ROOT/'District'/'Assets'/'Resources'
Tile=run_path(str(Path(__file__).with_name('check-north.py')))['Tile']

def check():
    site,north,city,slope=[Tile(n)for n in ('Site','North','Centre','Slope')]
    data=RES/'TowerVista.bytes'
    grids=[]
    with data.open('rb') as f:
        def read(fmt):return unpack('<'+fmt,f.read(calcsize('<'+fmt)))
        assert read('4sB')==(b'ZTV1',2)
        for rect in ((-520,-520,-144,528),(-144,-520,592,-176)):
            x,z,r,b=read('4h')
            assert (x,z,r,b)==rect
            w=(r-x)//8+1;h=(b-z)//8+1
            g=np.frombuffer(f.read(w*h*2),dtype='<i2').reshape(h,w)*.01
            kinds=set(f.read((w-1)*(h-1)))
            assert kinds<=set(range(6)) and len(kinds)>=2
            assert -25<g.min()<g.max()<76
            grids.append(((x,z,r,b),g))
        n,=read('H')
        assert 90<n<=164
        foot=box(*grids[0][0]).union(box(*grids[1][0]))
        for _ in range(n):
            num,y,k=read('BHB')
            ring=Polygon([read('ff')for _ in range(num)])
            assert not ring.exterior.is_ccw and ring.is_valid and ring.area>20
            assert 260<=y<=1750 and k<=2 and foot.covers(ring)
        assert not f.read(1)
    (_,west),(_,south)=grids
    def rim(tile,x,z):
        return tile.terrain[(z-tile.z0)//4,(x-tile.x0)//4]
    seams=[]
    # No height changes to the playable mesh. The C# builder adds the
    # midpoint on each joined edge, so 4 m source bends don't make cracks.
    for i,z in enumerate(range(-520,529,8)):
        if z< -176: assert abs(west[i,-1]-south[i,0])<.001
        else:
            tile=site if z<148 else north if z<348 else slope
            seams.append(abs(west[i,-1]-rim(tile,-144,z)))
    for i,x in enumerate(range(-144,593,8)):
        seams.append(abs(south[-1,i]-rim(site if x<336 else city,x,-176)))
    assert max(seams)<.005
    def height(x,z):
        if x>=-144 and z>=-176:
            tile=slope if z>=348 else city if x>=336 else north if z>=148 else site
            return tile.height((x,z)) if tile.x0<=x<tile.x1 and tile.z0<=z<tile.z1 else None
        for (u,v,r,b),g in grids:
            if u<=x<r and v<=z<b:
                i=(x-u)/8;j=(z-v)/8;a=int(i);b=int(j);i-=a;j-=b
                return (g[b,a]*(1-i-j)+g[b,a+1]*i+g[b+1,a]*j if i+j<=1 else
                        g[b+1,a+1]*(i+j-1)+g[b,a+1]*(1-j)+g[b+1,a]*(1-i))
        return None
    # Useful test of the former clipping failure: no roof or walls in this
    # analytic DEM test, just the centreline ray at the top of the player FOV.
    k=(1-.63)/.72
    tilt=25+19*k*k*(3-2*k)
    result=[]
    for bearing in (13,103,193,283):
        a,b=radians(tilt),radians(bearing)
        eye=62.0+.485+25.9*sin(a)
        px=21.4-25.9*sin(b)*cos(a);pz=48.2-25.9*cos(b)*cos(a)
        down=radians(tilt-19)
        for r in range(120,440):
            x=px+r*cos(down)*sin(b);z=pz+r*cos(down)*cos(b)
            h=height(x,z)
            if h is not None and h>=eye-r*sin(down):
                break
        assert 170<r<435,(bearing,r)
        result.append(r)
    print(f'{len(seams)} exact joined vertices; {n} non-playable outlines, {data.stat().st_size} bytes')
    print('Sample shallow ray returns terrain at %d/%d/%d/%d m (N/E/S/W); old 170 m clip lost all four'%tuple(result))
    print('PASS: relief seam, region, quantization and terrace visibility budget')

if __name__=='__main__':check()
