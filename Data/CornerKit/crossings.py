"""Small pedestrian treatments, fitted to the angled approaches in Site.bytes."""
from math import floor, ceil
from kit import Part, mix, PAINT


def split(polys, axis, plane):
    """Split top faces at DEM cell boundaries, including the diagonal."""
    result = []
    for vertices in polys:
        low, high = [], []
        a, t = vertices[-1], axis(*vertices[-1][:2]) - plane
        for b in vertices:
            u = axis(*b[:2]) - plane
            if (t < 0 < u) or (u < 0 < t):
                q = mix(a, b, t/(t-u))
                low.append(q)
                high.append(q)
            if u <= 0:
                low.append(b)
            if u >= 0:
                high.append(b)
            a, t = b, u
        result.extend(p for p in (low, high) if len(p) >= 3)
    return result


def paving(site, b, ink, quad):
    """A top face parallel to the actual playable ground, not a tilted flat stamp."""
    pieces = [quad]
    for axis in (lambda x,y:x, lambda x,y:y, lambda x,y:x+y):
        coords = [axis(x, y) for x, y, h in quad]
        for j in range(floor(min(coords)/4)+1, ceil(max(coords)/4)):
            pieces = split(pieces, axis, 4*j)
    for poly in pieces:
        vs = [(x, y, site.grade(x, y) + lift) for x,y,lift in poly]
        a = vs[0]
        for u, v in zip(vs[1:], vs[2:]):
            det = (u[0]-a[0])*(v[1]-a[1]) - (u[1]-a[1])*(v[0]-a[0])
            if abs(det) < 1e-6:
                continue
            b.face(ink, a, *( (u,v) if det>0 else (v,u) ))


def landing(site, b, edge, offset):
    """Shallow apron, chamfered lip, clay warning tiles and ribbed guide strip."""
    def point(u, v, h):
        x, y = mix(*edge, v)
        return x + u*offset[0], y + u*offset[1], h

    def slab(color, u, r, v, s, h, top=None):
        k = h if top is None else top
        paving(site, b, color, (point(u,v,h), point(r,v,k), point(r,s,k), point(u,s,h)))

    # Expansion gaps between individual stone units, nose sloping toward the lane.
    slab(0x696159, 0, 1.98, 0, 1, .106)
    for i in range(4):
        v, s = i*.25+.003, (i+1)*.25-.003
        slab(0xbab4a2, .008, .08, v, s, .108, .131)
        slab(0xe4ddca, .08, .24, v, s, .131)
    for i in range(8):
        v, s = i/8+.003, (i+1)/8-.003
        slab(0xbd6241 if i%3 else 0xc97452, .26, .713, v, s, .12)
        for j in range(2):
            # Two raised ceramic ridges on every warning tile.
            t = v + j*.06
            slab(0xe49d73, .282, .687, t+.014, t+.036, .121, .139)
            slab(0xbd7655, .282, .687, t+.036, t+.045, .139, .121)
    for i in range(3):
        a = .73 + .418*i
        for j, (v, s) in enumerate(((0,.365),(.365,.635),(.635,1))):
            slab(0xb15b3c if j==1 else (0xbfb5a7 if (i+j)%2 else 0xb4aea4),
                 a, a+.401, v+.004, s-.004, .115)
        for j in range(4):
            t = .392 + j*.058
            slab(0xda875e, a+.01, a+.39, t, t+.023, .133)


def crossing(site, name, west, east, count, apron=None):
    """Corresponding end points are on the two verges. Preserve the walking route."""
    b = Part(name)
    for j in range(count):
        u, r = (j+.25)/count, (j+.75)/count
        # A subtle change in paint at the wheel tracks without cutting the crossing.
        for start, end, color in [(0, .35, 0xe9e5d7), (.35,.68,0xdedbcf), (.68,1,0xe7e1d3)]:
            v, s = mix(*west, start), mix(*east, start)
            w, t = mix(*west, end), mix(*east, end)
            quad = [mix(v,s,u), mix(v,s,r), mix(w,t,r), mix(w,t,u)]
            paving(site, b, (color,PAINT,0), [(x,y,.121) for x,y in quad])
    if apron:
        landing(site, b, west, (-1, -apron))
        landing(site, b, east, (1, apron))
    return b.finish()


def approaches(site, atlas):
    # Match the actual curb opening, even where the road meets the footway at an angle.
    if atlas:
        yield crossing(site, 'Atlas | approach', ((-93.34,15.58),(-92.793,18.3)),
                       ((-87.40,15.22),(-86.96,17.74)), 8, -.128)
        return
    yield crossing(site, 'J. A. Bati | Dvacátá', ((101.99,93.65),(101.94,96.32)),
                   ((108.99,93.79),(108.945,96.39)), 9, .017)
    # OSM: crossing across the cycleway, NOT across třída Tomáše Bati.
    yield crossing(site, 'Březnická | shared path', ((104.51,-14.87),(102.12,-15.17)),
                   ((104.17,-12.20),(101.78,-12.50)), 4)
    # Two halves of one crossing. Stay clear of the existing centre line and outer curbs.
    b = Part('Březnická | landings')
    # Step back from the two fixed signal posts at (118,-13.6) and (139.9,-12.1).
    landing(site, b, ((118.04,-13.33),(118.69,-11.72)), (-1, .19))
    landing(site, b, ((137.98,-14.02),(139.12,-12.22)), (1, -.245))
    yield b.finish()
    yield crossing(site, 'Březnická | west', ((118.21,-14.03),(119.04,-11.52)),
                   ((127.52,-14.03),(128.81,-11.52)), 12)
    yield crossing(site, 'Březnická | east', ((128.12,-14.03),(129.54,-11.52)),
                   ((137.61,-14.03),(139.13,-11.52)), 12)
