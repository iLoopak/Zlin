"""Audit serialized resources, geometry and route lengths independently of Unity."""
from runpy import run_path
from pathlib import Path
import math
import numpy as np
from shapely import union_all
from shapely.geometry import LineString,Polygon,Point,box
from centre import CITY,CENTRE,read
import re
lib=run_path(str(Path(__file__).with_name('check-north.py')))
Tile,sweep=lib['Tile'],lib['sweep']

def route(script,name):
    text=(Path(__file__).parents[2]/'District/Assets/Scripts'/script).read_text()
    content=text.split('V[] '+name+'={',1)[1].split('};',1)[0].replace('f','')
    return [(float(x),float(z)) for x,z in re.findall(r'new\(\s*(-?[\d.]+),\s*(-?[\d.]+)\)',content)]

def check():
    site,north,tile=(Tile(name) for name in ('Site','North','Centre'))
    tile.coverage()
    assert np.array_equal(site.terrain[:81,120],tile.terrain[:81,0])
    assert np.array_equal(north.terrain[:,120],tile.terrain[81:,0])
    assert tile.offset==(333,-180) and tile.chart.shape==(1040,1168)
    _,ways,pts=read(CENTRE)
    print(len(tile.parcels),'unique parcels,',len(pts['canopy']),'estimated crowns')
    assert set(tile.parcels)>={70679826,33891034,33903889,40671845,36987654,44744902,33893999}
    for i in [70679826,33891034,33903889,40671845,36987654,44744902,33893999]:
        assert tile.parcels[i][0].hausdorff_distance(Polygon(ways[i][1]))<.13
    print('Playable extent %.0f m²'%CITY.area)
    assert tile.surface((746,188))==54
    assert tile.surface((521.8,131))==80
    assert tile.surface((334,80))!=213
    for z in (-11.95,53.8,163.5):
        assert (site if z<148 else north).surface((332,z))==tile.surface((338,z))==137,(z,tile.surface((338,z)))
    obstacles=union_all([p for t in (site,north,tile)for lot in t.parcels.values()for p in lot]+
                      [box(x-.22,z-.22,x+.22,z+.22)for x,z in tile.trees]+
                      [box(x-1,z-.305,x+1,z+.305)for x,z in tile.benches])
    def terrain(x,z):return tile if x>=336 else north if z>=148 else site
    def chart(x,z):return tile if x>=333 else north if z>=144 else site
    sweep('Centrum car loop',route('CentreCheck.cs','centreLoop'),1.08,8,terrain,obstacles,chart=chart)
    sweep('Vavrečkova – Gahurova',[(324,162.6),(390.5,168.7),(394.1,98.1),(396.4,69.6),(401.5,-36.4)],1.08,8,terrain,obstacles,chart=chart)
    sweep('Gahurova north',[(390.5,168.7),(387.8,251.3),(386.3,301.7),(385.5,323)],1.08,8,terrain,obstacles,chart=chart)
    print('PASS: Centre survey, landmarks, chart, grade and connections')

if __name__=='__main__':check()
