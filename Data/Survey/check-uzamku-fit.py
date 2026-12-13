"""Measure the 112/2 approach on the unchanged bake, not the minimap."""
import math
from pathlib import Path
import re
from runpy import run_path
import numpy as np
from shapely.geometry import LineString, Point, Polygon, box

suite=run_path(str(Path(__file__).with_name('check-gahurova.py')))
Tile,surface=suite['Tile'],suite['surface']
src=(Path(__file__).parents[2]/'District/Assets/Scripts/HillService.cs').read_text()


def c(name):
    return float(re.search(r'\bCastleFit'+name+r'=(-?[0-9.]+)f?\b',src)[1])


def unit(v):
    return v/np.linalg.norm(v)


def right(v):
    return v[[1,0]]*[1,-1]


def ramp(a,b,x):
    t=min(1.,max(0.,(x-a)/(b-a)))
    return t*t*(3-2*t)


def check():
    # Build exactly the local portion of the old published centerline
    # (before line 9 joins the hill data). Source coords and fit parameters
    # are read from the runtime instead of a separately maintained spline.
    rows=src.split('route.AddRange(new V[]{',1)[1].split('});',1)[0].replace('f','')
    route=LineString([(float(x),float(z)) for x,z in re.findall(r'new\((-?[0-9.]+),(-?[0-9.]+)\)',rows)])
    flags=src.split('var line=new HillLine(route.ToArray(),new V[]{',1)[1].split('});',1)[0].replace('f','')
    assert re.search(r'new\(397,245\.5\)',flags) and route.length>223
    marker=route.project(Point(397,245.5))-4.7
    tile=Tile('Centre')
    road=surface(tile,'R',box(373,194,402,294))
    walk=surface(tile,'P',box(373,205,408,286))
    def stock(q):
        return np.array(route.interpolate(marker+q).coords[0])
    def normal(q):
        return right(unit(stock(q+3.4)-stock(q-3.4)))
    def fit(q):
        side=c('Side')*ramp(c('Start'),c('FlatIn'),q)*ramp(c('End'),c('FlatOut'),q)
        return stock(q)+side*normal(q)
    def gap(door,side):
        return road.intersection(LineString([door,door+side*4])).length
    door_old=stock(0)+normal(0)*1.31
    front=unit(fit(3.4)-fit(-3.4))
    door_fit=fit(0)+right(front)*1.31
    old,new=gap(door_old,normal(0)),gap(door_fit,right(front))
    assert 2.4<old<2.8 and .24<new<.52,(old,new)
    # Use a slightly over-sized box, including both bumpers and corners.
    # This is intentionally more conservative than the BusModule octagon.
    # No wheel or body sweeps across the center paint into opposing traffic.
    edge,inner,mouth=999.,999.,999.
    east=box(395.1823,253.68,400.15,266.20)
    west=box(371.9,261.30,376.12,264.67)
    opened=east.union(west)
    for q in np.arange(c('Start')-2,c('End')+2.01,.25):
        d=unit(fit(q+3.4)-fit(q-3.4))
        shell=[fit(q)+right(d)*a+d*b for a,b in
               [(1.35,6.15),(1.35,-6.15),(-1.35,-6.15),(-1.35,6.15)]]
        poly=Polygon(shell)
        assert road.covers(poly),q
        edge=min(edge,poly.distance(road.boundary))
        mouth=min(mouth,poly.distance(opened))
        median=stock(q)-normal(q)*2.37
        inner=min(inner,min((p-median)@normal(q) for p in shell))
    assert edge>=.08 and mouth>=1.55 and inner>=.76,(edge,mouth,inner)
    alight=fit(0)+right(front)*3.23
    for side in (-1,1):
        assert walk.covers(Point(alight+front*(1.68*side)).buffer(.30))
    assert np.array_equal(fit(c('End')+1),stock(c('End')+1))
    print(f'U Zámku 112/2 door {old:.2f} → {new:.2f} m; full hull clearance {edge:.2f} m,'
          f' centre line {inner:.2f} m, entry outlines {mouth:.2f} m')
    suite['check']()
    print('PASS: unchanged 3 pedestrian mouths, legal 112/2 full-body approach and return')


if __name__=='__main__':check()
