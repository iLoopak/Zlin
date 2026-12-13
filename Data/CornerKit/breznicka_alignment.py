"""One metric frame for the Březnická cycle surface, curb cuts and paint.

Adapt the mapped apron to the two already-baked road edges, rather than
moving those roads. Keep the existing path boundaries beyond the flare.
"""

from math import ceil

WEST_JOIN, EAST_JOIN = 110.741, 142.501
WEST_MOUTH, EAST_MOUTH = 117.17, 137.89
WEST_OLD_Z, EAST_OLD_Z = -13.2515, -14.1224
WEST_MOUTH_Z, EAST_MOUTH_Z = -15.21, -15.34
LANE_SLOPE = (EAST_MOUTH_Z-WEST_MOUTH_Z)/(EAST_MOUTH-WEST_MOUTH)
MARK_OFFSET = .687
MARK_HALF = .152

def blend(x, a, b, y0, y1, m0, m1):
    t = (x-a)/(b-a)
    return ((1-t)*(1-t)*(1+2*t)*y0 + t*t*(3-2*t)*y1 +
            (b-a)*t*(1-t)*((1-t)*m0-t*m1))

def middle(x):
    if x < WEST_MOUTH:
        return blend(x,WEST_JOIN,WEST_MOUTH,WEST_OLD_Z,WEST_MOUTH_Z,.1323,LANE_SLOPE)
    if x > EAST_MOUTH:
        return blend(x,EAST_MOUTH,EAST_JOIN,EAST_MOUTH_Z,EAST_OLD_Z,LANE_SLOPE,-.23054)
    return WEST_MOUTH_Z + (x-WEST_MOUTH)*LANE_SLOPE

def bank_flare(x):
    t = min(1,max(0,(x-WEST_JOIN)/4.2)) if x < WEST_MOUTH else (
        min(1,max(0,(EAST_JOIN-x)/3.2)) if x > EAST_MOUTH else 1)
    return t*t*(3-2*t)

def halfwidth(x):
    return .7675 + .149*bank_flare(x)

def stations(a,b,step=.24):
    cuts = [a,*[v for v in (WEST_MOUTH,EAST_MOUTH) if a<v<b],b]
    for u,v in zip(cuts,cuts[1:]):
        n = max(1,ceil((v-u)/step))
        for i in range(n):
            yield u+(v-u)*i/n
    yield b

def strip(a,b,north,south):
    xs = list(stations(a,b))
    return [(x,middle(x)+north(x)) for x in xs]+[(x,middle(x)-south(x)) for x in reversed(xs)]

def apron_poly(a,b):
    # The documented shared hard apron has no slot of exposed grass between
    # its light footway and the dark cycle strip. Make just that tapered infill.
    return strip(a,b,lambda x:halfwidth(x)+.18+.26*bank_flare(x),
                 lambda x:halfwidth(x)+.10)

def gate_poly(a,b):
    return strip(a,b,lambda x:halfwidth(x)+.079,lambda x:halfwidth(x)+.079)
