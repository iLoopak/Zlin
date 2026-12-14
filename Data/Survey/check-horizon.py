"""Read back the precomputed eastward vista, including its non-playable seam."""
from runpy import run_path
from pathlib import Path
import numpy as np
from shapely import union_all,LineString,Polygon
from horizon import APRON,SOURCE,read
lib=run_path(str(Path(__file__).with_name('check-north.py')))
Tile=lib['Tile']

def check():
    slope,east=Tile('Slope'),Tile('Slunecna')
    east.coverage()
    assert east.chart.shape==(0,0)
    assert (east.x0,east.z0,east.x1,east.z1)==APRON.bounds
    j=(east.z0-slope.z0)//4
    assert np.array_equal(east.terrain[:,0],slope.terrain[j:j+len(east.terrain),-1])
    _,ways,pts=read(SOURCE)
    road=LineString(ways[180091722][1]).intersection(APRON)
    mesh=union_all([Polygon(triangle) for triangle in east.layers[0]])
    assert road.length>140 and mesh.buffer(.02).covers(road)
    z=[east.height(road.interpolate(i).coords[0]) for i in range(1,int(road.length))]
    assert min(z)>41 and max(abs(np.diff(z)))<.26
    print('Slunečná: %d plots, %d crowns, %.1f m of Okružní outside the player edge, %.1f to %.1f m Bpv'%(
        len(east.parcels),len(east.trees),road.length,227+min(z),227+max(z)))
    print('PASS: visual apron, no chart overwrite, exact terrain seam, continuous street')

if __name__=='__main__':check()
