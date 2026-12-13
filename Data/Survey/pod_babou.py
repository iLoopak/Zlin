"""One boarding bay on K Pasekám: DSZO 73/2, ascending. See PodBabou.md.

Work in the local OSM station frame. The old carriageway stays authoritative
on the median side. Expand only its outer traffic edge beside the actual stop.
"""
import math
import struct
from shapely import set_precision
from shapely.geometry import LineString, Point, Polygon

ROAD=40531956
WALK=180091729
FLAG=(97.308,982.213)  # OSM platform 388305569, not the stop_position in the lane
HALF=3.15             # two 3.15 m lanes in layers_for()
FULL=6.06
LO,HI=-34.,25.
SS,SE=-16.,8.5


def ramp(a,b,x):
    t=max(0.,min(1.,(x-a)/(b-a)))
    return t*t*(3-2*t)


def build(ways,road,walk):
    axis=LineString(ways[ROAD][1])
    s0=axis.project(Point(FLAG))
    assert axis.distance(Point(FLAG))>7.1
    # From the survey axis (not from hand-placed triangles) take individual
    # cross sections, with converging Hermite shoulders at the two ends.
    def at(u,n):
        s=s0+u
        p=axis.interpolate(s)
        a,b=axis.interpolate(s-1.42),axis.interpolate(s+1.42)
        d=math.hypot(b.x-a.x,b.y-a.y)
        return p.x+n*(b.y-a.y)/d,p.y-n*(b.x-a.x)/d

    def edge(u):
        return HALF+(FULL-HALF)*ramp(LO,SS,u)*ramp(HI,SE,u)

    def strip(first,last,inner,outer,step=.55):
        n=math.ceil((last-first)/step)
        rows=[first+i*(last-first)/n for i in range(n+1)]
        return Polygon([at(u,inner(u)) for u in rows]+
                       [at(u,outer(u)) for u in reversed(rows)]).buffer(0)

    raw=strip(LO,HI,lambda u:HALF-.13,edge)
    # The taper joins an already simplified surveyed road. Use the actual
    # edge so the cut has no 4 cm wrong-colour slivers at the junction.
    bay=raw.difference(road)
    if bay.geom_type=='MultiPolygon':
        largest=max(bay.geoms,key=lambda p:p.area)
        assert bay.area-largest.area<.075, (bay.area,largest.area)
        bay=largest
    assert bay.geom_type=='Polygon' and bay.is_valid and not bay.interiors
    assert 95<bay.area<140 and bay.distance(road)<1e-5
    joined=road.union(raw)
    # The platform continuous with the existing signed footway. There is
    # still a verge away from the stop; do not extend the apron to the two
    # end-to-end tapers or across either traffic lane.
    def inset(u):return edge(u)-.095
    def back(u):return 7.30+1.62*ramp(-25,-14,u)*ramp(18,9,u)
    apron=strip(-25,18,inset,back)
    path=LineString(ways[WALK][1])
    assert apron.intersects(path.buffer(1.40))
    assert apron.intersection(walk).area>17
    # Restrained guidance band set back from the kerb, not an extra curb or
    # a zebra. It lies in the same draped Stone mesh as the platform.
    tactile=strip(-12.15,3.55,lambda u:edge(u)+.28,lambda u:edge(u)+.60)
    assert tactile.difference(walk.union(apron).difference(joined)).area<1e-5
    return joined,walk.union(apron),bay,tactile,apron


def write(path,bay,tactile):
    write_rings(path,b'PB01',bay,tactile)


def write_rings(path,magic,*rings):
    with path.open('wb') as f:
        f.write(magic)
        for p in rings:
            # World floats are accurate to about 0.06 mm here. Remove
            # sub-millimetre duplicate vertices before the f32 conversion.
            disk=set_precision(p,.0005)
            assert disk.geom_type=='Polygon' and not disk.interiors
            pts=list(disk.exterior.coords)[:-1]
            f.write(struct.pack('<i',len(pts)))
            for x,z in pts:
                f.write(struct.pack('<ff',x,z))
