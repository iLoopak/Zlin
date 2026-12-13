"""Audit baked Unity resources. Use -gahurovaCheck for movement/camera QA."""
from pathlib import Path
from runpy import run_path
import numpy as np
from shapely import LineString, Point, Polygon, box, polygons, union_all
from centre import read, CENTRE
from slope import SLOPE
from gahurova import passage, W, E, HALF, TOP, FOOT, z_at

joins=run_path(str(Path(__file__).with_name('check-joins.py')))
Tile,surface=joins['Tile'],joins['surface']
details=run_path(str(Path(__file__).with_name('check-slope.py')))['details']

def check():
    centre,slope=Tile('Centre'),Tile('Slope')
    # Reconstruct the aperture by the *runtime* centroid predicate, not
    # by pre-clipping to the expected boundary or checking the minimap.
    tris=centre.layers[1]
    x,z=tris.mean(axis=1).T
    stair_x=398.0088-.5988*np.clip((z-TOP)/(FOOT-TOP),0,1)
    stair=(z>=TOP)&(z<=FOOT)&(abs(x-stair_x)<1.4)
    hall=(x>=372)&(x<=400)&((x<376)|(x>E[0]))&(
        abs(z-E[1]-np.minimum(0,x-E[0])*(E[1]-W[1])/(E[0]-W[0]))<HALF)
    cut=union_all(polygons(tris[stair|hall]))
    relief,ways,_=read(CENTRE)
    inset=passage(ways,relief,[])
    gap=cut.symmetric_difference(inset).area
    assert gap<.002, gap
    assert len(list(cut.geoms))==2
    # No lift or unmodelled ledge at either landing or the stair top.
    for u in np.linspace(-1.35,1.35,33):
        for p,h in (((372,z_at(372)+u),-11.05),((400,E[1]+u),-11.55),
                    ((398.0088+u,TOP),-7.96)):
            assert abs(centre.height(p)-h)<.002,(p,centre.height(p))
    road=surface(centre,'R',box(373,250,403,271))
    assert cut.intersection(road).area<1e-6
    assert road.contains(box(382,252,392,270))
    clearance=min(centre.height((x,z_at(x))) - np.interp(x,[372,E[0]],[-11.05,-11.55])
                  for x in np.linspace(376,E[0],320))
    assert clearance>3.1,clearance
    # Both original approaches continue into the cutouts, not street ends.
    paving=surface(centre,'P',box(350,248,410,295))
    for walk in [[(361,262.23),(371,262.60),(374,262.90)],
                 [(398,250),(398,TOP),(397.41,E[1]),(406,E[1]-.3)],
                 [(368.6,290),(368.94,267.87),(370.25,264.70),(372.08,262.58)]]:
        assert LineString(walk).buffer(.48).difference(paving).area<.001,walk
    print('Gahurova: %.5f m² aperture error, 3 flush thresholds, upper deck gap ≥ %.2f m'%(gap,clearance))
    _,ways,_=read(SLOPE)
    window=box(354,348,425,395)
    veh=surface(slope,'R',window)
    parking=surface(slope,'T',window)
    curb=union_all([LineString(v) for v in slope.curbs if 360<v[0,0]<431 and 345<v[0,1]<404])
    assert 38303995 in slope.parcels
    garage=slope.parcels[38303995][0]
    assert garage.symmetric_difference(Polygon(ways[38303995][1]).simplify(.12)).area<.01
    service=LineString(ways[67026071][1])
    centreline=LineString(ways[67026071][1][2:]).buffer(.55,cap_style='flat')
    assert centreline.difference(parking).area<.05
    assert service.buffer(.88).difference(parking.union(veh)).area<.01
    assert service.distance(curb)>1.7,service.distance(curb)
    assert curb.intersection(box(375,369,391,392)).length>18
    assert LineString(ways[38196812][1]).buffer(1.82).difference(veh).area<.01
    assert Point(403.1,373.05).distance(parking)<.001
    deck=details()[0]
    depth=np.interp(368.4,*deck.T)-slope.height((388.17,368.4))
    assert depth>7 and slope.surface((388.17,368.4))==137
    print('Trávník: garage retained, service ends on court, no internal kerb, deck gap %.2f m'%depth)

if __name__=='__main__':check()
