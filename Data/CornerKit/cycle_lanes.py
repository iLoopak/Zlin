"""Small, surveyed segregated cycle approaches at Březnická.

The nearby footways/road are unchanged. Keep this art on the exact Site
receiver triangles; a rectangular strip on a chart pixel can spill on grass.
"""
from math import hypot, sin, cos, pi
from kit import Part, STONE, PAINT, mix

# Two approaches at OSM crossing nodes 493786495 / 430249745.
# Source references and date limits are in Checks/Visuals/Breznicka.md.
WEST = ((73.20, -17.610), (103.249, -13.731), (110.741, -12.740), (118.82, -12.703))
EAST = ((137.28, -13.261), (142.501, -13.611), (151.194, -15.615), (166.91, -20.357))
WEST_CROSS, EAST_CROSS = WEST[1][0], EAST[2][0]
CYCLE, SETT, BED = 0x757675, 0xaaa39a, 0x8c867f
CYCLE_OUTER, DIVIDER = -1.279, .256
PALE = (0xe2dfd2, PAINT, 0)
STOPWHITE = (0xe6e1d4, PAINT, 0)


def cross(a, b, q):
    return (b[0]-a[0])*(q[1]-a[1]) - (b[1]-a[1])*(q[0]-a[0])


def clip(poly, receiver):
    """Intersection of a small convex decal with a single receiver triangle."""
    direction = 1 if cross(*receiver) > 0 else -1
    for a, b in zip(receiver[-1:]+receiver[:-1], receiver):
        if not poly:
            return []
        nxt = []
        p = poly[-1]
        s = direction * cross(a, b, p)
        for q in poly:
            t = direction * cross(a, b, q)
            if (s >= 0) != (t >= 0):
                nxt.append(mix(p, q, s/(s-t)))
            if t >= 0:
                nxt.append(q)
            p, s = q, t
        poly = nxt
    return poly


def receivers(site, layer, bounds):
    x0,z0,x1,z1 = bounds
    pts = site.ground[layer]
    for i in range(0, len(pts), 3):
        q = pts[i:i+3]
        x,z = zip(*q)
        if max(x) >= x0 and min(x) <= x1 and max(z) >= z0 and min(z) <= z1:
            yield q


class Patch:
    def __init__(self, site, name, layer, bounds):
        self.site = site
        self.part = Part(name)
        self.refs = list(receivers(site, layer, bounds))

    def face(self, ink, *poly):
        # The receiver triangles already split the four-metre DMR cells.
        # Emitting straight from the intersection also preserves surface
        # plane at the kerb, including chamfered transitions.
        x,z,_ = zip(*poly)
        x0,x1,z0,z1 = min(x),max(x),min(z),max(z)
        for tri in self.refs:
            u,v = zip(*tri)
            if max(u) < x0 or min(u) > x1 or max(v) < z0 or min(v) > z1:
                continue
            inside = clip(poly,tri)
            if len(inside) < 3:
                continue
            a = inside[0]
            for p,q in zip(inside[1:],inside[2:]):
                det = cross(a,p,q)
                if abs(det) < 0.000002:
                    continue
                points = (a,p,q) if det > 0 else (a,q,p)
                self.part.face(ink, *((x,z,self.site.grade(x,z)+lift) for x,z,lift in points))


def line(part, ink, a, b, width, lift):
    x,z = b[0]-a[0], b[1]-a[1]
    k = width*.5/hypot(x,z)
    u,v = -z*k,x*k
    part.face(ink, (a[0]+u,a[1]+v,lift), (a[0]-u,a[1]-v,lift),
                   (b[0]-u,b[1]-v,lift), (b[0]+u,b[1]+v,lift))


def approach(site, name, axis, centre, east):
    # The north side stays as the pale walking surface. East of the
    # split, the footway branches away, exposing the full cycle width.
    p = Patch(site, name, 3, (axis[0][0]-.05, min(z for x,z in axis)-1.4,
                            axis[-1][0]+.05, max(z for x,z in axis)+1.4))
    def at(x, side, lift):
        for (u,z),(v,t) in zip(axis,axis[1:]):
            if x <= v:
                return x, z+(t-z)*(x-u)/(v-u)+side, lift
        raise ValueError(f'Outside approach {name}: {x}')

    def quad(x,a,y,b,ink,lift):
        stops = [x]+[u for u,z in axis if x < u < y]+[y]
        for u,v in zip(stops,stops[1:]):
            p.face(ink,at(u,a,lift),at(v,a,lift),at(v,b,lift),at(u,b,lift))

    a,b = axis[0][0],axis[-1][0]
    split = 154.88 if east else b
    def border(x):
        if not east:
            return DIVIDER
        # The walking arm splits away here. Fan the material seam into
        # the existing edge rather than drawing a dark transverse step.
        t=max(0,min(1,(x-151.64)/(split-151.64)))
        return DIVIDER+(1.285-DIVIDER)*t*t*(3-2*t)

    quad(a,CYCLE_OUTER,b,DIVIDER,(CYCLE,STONE,0),.109)
    if east:
        for i in range(12):
            step=(split-151.64)/12
            u,v=151.64+i*step,151.64+(i+1)*step
            p.face((CYCLE,STONE,0),at(u,DIVIDER,.109),at(v,DIVIDER,.109),
                   at(v,border(v),.109),at(u,border(u),.109))
        quad(split,DIVIDER,b,1.285,(CYCLE,STONE,0),.109)

    def edge(u,v,lo,hi,ink,lift):
        stops = [u]+[x for x,z in axis if u < x < v]+[v]
        for x,y in zip(stops,stops[1:]):
            p.face(ink,at(x,border(x)+lo,lift),at(y,border(y)+lo,lift),
                       at(y,border(y)+hi,lift),at(x,border(x)+hi,lift))

    edge(a,min(split,151.64) if east else split,0,.187,(BED,STONE,0),.111)
    for i in range(int((split-a)/.19)+1):
        x,y = a+i*.19, min(a+i*.19+.172,split)
        if y-x > .016:
            tint = SETT if i%5 not in (0,3) else (0x918b84 if i%5==0 else 0xb7b0a6)
            edge(x,y,.009,.171,(tint,STONE,0),.115)

    # Reference shows two broad inserts only within the two-way cycle
    # strip. Their long edge follows the bikes; the footway on the other
    # side of the granitic separator remains unpainted.
    for low,high in ((-1.159,-.682),(-.415,.073)):
        quad(centre-.64,low,centre+.63,high,PALE,.122)

    # Opposing arrows and a recognizable bicycle, not a second zebra.
    for cx,side,d in ((centre-3.1,-.932,-1),(centre+2.55,-.226,1)):
        def draw(x,z): return at(cx+x*d,side+z*d,.123)[:2]
        line(p,PALE,draw(-.61,0),draw(.35,0),.081,.123)
        p.face(PALE,(*draw(.59,0),.123),(*draw(.21,.17),.123),(*draw(.21,-.17),.123))

        def bike(x,z): return draw(x-.99,z+.03)
        for u in (-.194,.198):
            for i in range(12):
                k,m = 2*pi*i/12,2*pi*(i+1)/12
                line(p,PALE,bike(u+.128*cos(k),.111*sin(k)),bike(u+.128*cos(m),.111*sin(m)),.034,.123)
        for (x,z),(q,r) in (((-.194,0),(-.080,.16)),((-.194,0),(.032,.025)),
                              ((-.08,.16),(.032,.025)),((-.08,.16),(.117,.162)),
                              ((.032,.025),(.117,.162)),((.117,.162),(.198,0)),
                              ((.090,.20),(.191,.20)),((-.138,.172),(-.048,.172))):
            line(p,PALE,bike(x,z),bike(q,r),.035,.124)
    return p.part.finish()


def lane_links(site):
    """Keep the big crossing/lights. Seat its adjacent two rows on asphalt."""
    p = Patch(site, 'Březnická | cycle carriageway', 1, (116.9,-16.45,138.6,-14.12))
    for j,z in enumerate((-14.61,-16.13)):
        # Don't draw a square over the landscaped tip. Fixed local fits:
        # x increases normally, the eastern curb of the southern row
        # lies further west. Margins leave the actual kerb face clear.
        a,b = (118.79,137.35) if j==0 else (118.58,136.43)
        n = round((b-a)/.937)
        for i in range(n+1):
            x = a+(b-a)*i/n
            p.face(STOPWHITE,(x-.205,z-.177,.121),(x+.205,z-.177,.121),
                             (x+.205,z+.177,.121),(x-.205,z+.177,.121))
    return p.part.finish()


def cycle_treatments(site):
    yield approach(site, 'Březnická | west segregated path', WEST, WEST_CROSS, False)
    yield approach(site, 'Březnická | east segregated path', EAST, EAST_CROSS, True)
    yield lane_links(site)
