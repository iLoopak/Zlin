"""Northbound Čepkov 24/2. Keep the signed walk and cut one actual passenger-side bay."""
import math
from shapely import get_parts
from shapely.geometry import LineString, Point, Polygon
from pod_babou import ramp, write_rings

ROAD=26343082
WALK=55971401
FLAG=(375.637,591.419)


def build(ways,road,walk):
    axis=LineString(ways[ROAD][1])
    path=LineString(ways[WALK][1])
    s0=axis.project(Point(FLAG))
    assert 12.35<axis.distance(Point(FLAG))<12.66

    def section(u):
        s=s0+u
        p=axis.interpolate(s)
        a,b=axis.interpolate(s-1.42),axis.interpolate(s+1.42)
        d=math.hypot(b.x-a.x,b.y-a.y)
        return p.x,p.y,(b.y-a.y)/d,(a.x-b.x)/d

    def draw(row,n):
        x,z,nx,nz=row
        return x+nx*n,z+nz*n

    def lane_end(row):
        x,z,nx,nz=row
        cross=LineString([draw(row,-.20),draw(row,11.)])
        edge=[(ex-x)*nx+(ez-z)*nz for g in get_parts(road.intersection(cross))
              if g.geom_type=='LineString' and g.distance(Point(x,z))<.003
              for ex,ez in g.coords]
        assert edge and 5.68<max(edge)<8.05, (row,edge)
        return max(edge)

    def e(u,row):
        return lane_end(row)+2.96*ramp(-34,-20,u)*ramp(27,8,u)

    def band(lo,hi,inward,outward,step=.49):
        count=math.ceil((hi-lo)/step)
        rows=[(lo+i*(hi-lo)/count,section(lo+i*(hi-lo)/count)) for i in range(count+1)]
        return Polygon([draw(r,inward(u,r)) for u,r in rows]+
                       [draw(r,outward(u,r)) for u,r in reversed(rows)]).buffer(0)

    raw=band(-34,27,lambda _,r:lane_end(r)-.16,e)
    bay=raw.difference(road)
    if bay.geom_type=='MultiPolygon':
        largest=max(bay.geoms,key=lambda p:p.area)
        assert bay.area-largest.area<.10, (bay.area,largest.area)
        bay=largest
    assert bay.geom_type=='Polygon' and bay.is_valid and not bay.interiors and 105<bay.area<165
    joined=road.union(raw)

    def rear(u,r):
        x,z,nx,nz=r
        cut=path.intersection(LineString([draw(r,8.),draw(r,21.)]))
        fit=[(p.x-x)*nx+(p.y-z)*nz for p in get_parts(cut) if p.geom_type=='Point' and not p.is_empty]
        assert fit and 11.6<min(fit)<16., (u,fit)
        # Overlap the signed path rather than stopping against a grass lip.
        # Keep its route, and preserve the original rise to the stairs.
        return min(fit)+.36

    def lead(u,r):
        # The street side of the platform narrows into the real walk at
        # both ends, rather than producing a square slash across the verge.
        loose=rear(u,r)-.52
        t=ramp(-27,-19,u)*ramp(16,9,u)
        return loose+t*(e(u,r)-.10-loose)

    apron=band(-27,16,lead,rear)
    assert apron.intersection(walk).area>45
    assert apron.difference(joined).area<235
    return joined,walk.union(apron),bay,apron


def write(path,bay):
    write_rings(path,b'CB01',bay)
