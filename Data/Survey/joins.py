"""Cross-tile width and apron contracts in the common Svit metric frame.

These are not overlays. Both bakes clip the same source features to their own
height triangles. Changes belong to the *way* (or forecourt), not a tile edge.
"""
from shapely import LineString, Polygon, box
from osm import ways

# Approaches with measured widths from Site and survey-default widths in town.
# The terminal service loop also crosses the north seam.
EAST_APPROACHES = {51732363:11.2, 40430022:13.2, 25773552:6}
TERMINAL_LOOP = 38705968
LOOP_WIDTH = 5.5
YARD_LANE = 86096842
SERVICE_WIDTH = 4.1
SVIT_DRIVES = {**EAST_APPROACHES, TERMINAL_LOOP:LOOP_WIDTH,
               67145144:SERVICE_WIDTH, YARD_LANE:SERVICE_WIDTH}

def forecourts():
    # The same two aprons continue below the old z=145 plan limit. The
    # short flight on the 23. building and the path north of 13. building
    # have a centreline outside the adjacent cut, but their widths cross it.
    walks = [box(1,146.5,87,151),
             Polygon([(202,108),(214,108),(214,148),(210,155),
                      (210,190),(198,190),(198,148),(202,140)])]
    walks += [LineString(ways[i][0]).buffer(1.34,quad_segs=5)
              for i in (86096832,86096833,86096841,86096845,769030100)]
    parking = [Polygon(ways[i][0]).buffer(0) for i in (766515750,55729302,33903924)]
    parking.append(box(-5,145,4,191))
    # Two footways touch the z=148 seam almost tangentially. Extend
    # their street side across both bakes, tapering into the depot lawn.
    walks.extend([box(193.95,123.7,196,192.05),
                  Polygon([(305.15,130),(309,130),(309,150.9),
                           (307.6,151.8),(306.7,152.4),(305.45,154.6),
                           (305.2,155.25)])])
    return walks,parking

def town_lanes(ways):
    """Match the measured western apertures, then taper over about 30 m.

    Keep the survey axes and do not widen the rest of each street. Build
    the extra edge strip before triangle cutting/curb extraction so all
    three of rendering, path surface and curb details agree.
    """
    from math import hypot
    from shapely import Point, union_all
    defaults = {51732363:9.45, 40430022:12.9, 25773552:5.2}
    for way,width in EAST_APPROACHES.items():
        def radius(x):
            t=max(0,min(1,(x-340)/32))
            return .5*(width+(defaults[way]-width)*t*t*(3-2*t))
        points=ways[way][1]
        parts=[]
        for (x,z),(u,v) in zip(points,points[1:]):
            if max(x,u)<328 or min(x,u)>372:continue
            length=hypot(u-x,v-z)
            nx,nz=(v-z)/length,(x-u)/length
            cuts=[0,1]+[(q-x)/(u-x) for q in range(340,373,4)
                        if min(x,u)<q<max(x,u)]
            samples=[(x+(u-x)*t,z+(v-z)*t)for t in sorted(cuts)]
            parts.append(Polygon([(a+nx*radius(a),b+nz*radius(a))for a,b in samples]+
                                 [(a-nx*radius(a),b-nz*radius(a))for a,b in reversed(samples)]))
            parts.extend(Point(a,b).buffer(radius(a),quad_segs=6) for a,b in [(x,z),(u,v)])
        yield union_all(parts).intersection(box(328,-176,372,90))

def south_landing():
    # The eastern sidewalk turns onto 67026068 before the service road
    # crosses. Follow the corner, keeping paving up to the face of the deck.
    return [Polygon([(375.85,326),(375.37,330),(375.15,336),
                     (379,336),(378.96,328),(378.55,324)]),
            Polygon([(391.40,330),(391.40,336),(396.5,336),
                     (398.1,331),(400.8,328),(402,325.2),
                     (399,326.65),(396.1,328.45),(394.8,329.10)])]


def stefanikova():
    """Fair the two diverging lanes before any surface or kerb is cut."""
    from math import cos,sin,pi
    east=LineString(ways[9627420][0]).buffer(5.5)
    west=LineString(ways[40430020][0]).buffer(7.1)
    def span(g,x):
        return g.intersection(LineString([(x,-20),(x,40)])).bounds[1::2]
    # The old (185,1) point doubled back under the surveyed southern edge.
    # Join at its tangent, with all vertices increasing in station.
    a,b=164,193
    y0=-4+(a-144)*5/41
    y1=span(east,b)[0]
    m,n=5/41,span(east,b+1)[0]-y1
    shoulder=[]
    for x in range(a,b+1):
        t=(x-a)/(b-a)
        y=y0+(y1-y0)*t*t*(3-2*t)+(b-a)*t*(1-t)*((1-t)*m-t*n)
        shoulder.append((x,y))
    approach=Polygon([(100,2),(117,-8),(122,-18),(136,-17),(144,-4),
                      *shoulder,(193,6),(163,6),(128,17)])
    # Keep both trolley masts in the refuge and both dashed lines outside.
    # Terminate on the two actual road boundaries with a rounded *grass*
    # nose. This is one continuous fork, not a slab laid over two streets.
    x=211
    lo,hi=span(east,x)[1],span(west,x)[0]
    r=(hi-lo)/2
    nose=[]
    for i in range(13):
        u=x-r*sin(i*pi/12)
        a,b=span(east,u)[1],span(west,u)[0]
        nose.append((u,(a+b)/2+(b-a)*.5*cos(i*pi/12)))
    refuge=Polygon([(139.25,10.18),(139.4,10.41),(140,10.56),(143,10.81),
                    (151,11.78),(163,13.15),(177,14.4),(188,15.10),
                    (193,15.35),(199,15.34),(204,15.09),(208,14.93),
                    *nose,(208,12.39),(204,12.10),(194,11.15),(182,10.68),
                    (165,10.05),(145,9.58),(140.8,9.57),(139.62,9.77)])
    return approach,refuge

def centre_corner(ways):
    """Continue the last residential bend into its narrower service drive.

    The paved pedestrian street proceeds south, while vehicles turn east.
    Do not silently extend the vehicle street into that pedestrian section.
    """
    from shapely import Point
    avenue=ways[33888259][1]
    drive=ways[67485766][1]
    assert avenue[-1]==drive[0]
    # Taper the approach; one swept outside arc instead of two round caps.
    centre=LineString(avenue)
    def edge(side):
        pts=list(centre.offset_curve(side*2.6,join_style='mitre').coords)
        pts[-1]=centre.offset_curve(side*2.05).coords[-1]
        return pts
    road=Polygon(edge(1)+edge(-1)[::-1])
    road=road.union(Point(avenue[0]).buffer(2.6,quad_segs=5))
    turn=LineString([avenue[-2],*drive]).buffer(2.05,cap_style='flat',quad_segs=6)
    # Eastern edge of the parking lot, from footway 766709269 across
    # service 67144365 to pedestrian street 1566622917.
    walk=[ways[766709269][1][0],ways[67144365][1][1],
          (599.4,204.95),(598.10,201.2),(597.83,199.63),
          (597.68,198.24),(598.07,197.12),(599,196.08),ways[1566622917][1][1]]
    # The east frontage flares toward the crossing; the northern end
    # runs into 766709270. At the south end both footways meet just below
    # the drive rather than leaving a round cap and a triangular lawn.
    apron=LineString(walk).buffer(1.87,quad_segs=5,cap_style='flat')
    apron=apron.union(Polygon([(596.88,196.02),(597.93,194.64),
        (598.1,194.20),(598.09,193.63),(597.56,190.5),(599.4,190.5),
        (600.62,191.62),(601.51,192.76),(602.11,193.13),(602.84,193.26),
        (603.68,193.15),(605.5,192.8),(606.45,199.63),(601.43,200.21),
        (597.3,198.24)]))
    apron=apron.union(Polygon([(602.2,199),(605.41,197),
        (609.57,205.21),(634.30,248.9),(636.07,250.76),
        (638.92,251.29),(638.7,254.82),(628.2,257.25),
        (607.4,212.50)]))
    return road.union(turn),walk,road,apron

def shopfronts(ways,layers,curbs,through):
    """Continue footway 766709270 to the walls and over three short drives."""
    from math import cos,hypot,pi,sin
    from shapely import union_all
    # The unbroken inside frontage follows the surveyed path within 2.3 m.
    # Extend on the building side only; do not broaden across gardens,
    # displace the opposite parking strip, or change the carriageway.
    path=LineString(ways[766709270][1][:12])
    front=path.buffer(2.5,single_sided=True)
    half=SERVICE_WIDTH/2
    # Both Zarámí drives end against facades. Retain the drop kerb, but
    # return the walk to the street edge instead of leaving two disconnected
    # asphalt caps. Protect the full 5.2 m through street.
    street=LineString(ways[67413450][1]).buffer(2.6,quad_segs=5)
    gates=union_all([LineString(ways[i][1]).buffer(half+.08)
                     for i in (67146343,67146348)]).difference(street)
    # At the south elbow, fit the bevel to the lane edge. Cutting with
    # a constant-width stencil round the footway left an asphalt tooth.
    drive=ways[67485766][1]
    x,z=drive[0]
    dx,dz=drive[1][0]-x,drive[1][1]-z
    dist=hypot(dx,dz)
    def local(s,t):
        return x+(s*dx-t*dz)/dist,z+(s*dz+t*dx)/dist
    lip=LineString([local(0,half),local(dist,half)]).intersection(through).length
    assert half<lip<dist-1.6
    radius=.85
    arc=[local(lip-radius*(1-cos(t*pi/10)),-half+radius*(1-sin(t*pi/10)))
         for t in range(6)]
    entry=Polygon([local(lip,half),*arc,local(lip-radius,-3),
                   local(dist+3,-3),local(dist+3,3),local(lip,3)])
    # Local operation after district-wide simplification: no other
    # junctions or public routes are reprofiled.
    entry=entry.intersection(LineString(drive).buffer(half+.08))
    mask=gates.union(entry.difference(through))
    layers[1]=union_all([layers[1],front,layers[0].intersection(mask)])
    layers[0]=layers[0].difference(mask)
    return curbs.difference(mask.buffer(.10))

def driveway_aprons(ways,extra=()):
    """Identify *through* pavements across public service drives by shared
    surveyed nodes. No geometry inferred from mere 2-D overlaps, path ends,
    private access, major carriageways or a parallel service/footway pair.
    """
    from math import hypot
    from shapely import Point
    drives={}
    def direction(coords,j):
        a,b=coords[max(0,j-1)],coords[min(len(coords)-1,j+1)]
        x,y=b[0]-a[0],b[1]-a[1]
        length=hypot(x,y) or 1
        return x/length,y/length
    for kind,coords,lanes,area,private in ways.values():
        if kind!='service' or private or area or lanes:continue
        for j,q in enumerate(coords):
            drives.setdefault(tuple(q),[]).append((coords,direction(coords,j)))
    paths=[v for kind,v,_,area,_ in ways.values() if kind=='footway' and not area]
    for walk in [*paths,*extra]:
        for j,q in enumerate(walk[1:-1],1):
            if tuple(q) not in drives:continue
            axis=LineString(walk)
            point=Point(q)
            station=axis.project(point)
            if min(station,axis.length-station)<2.5:continue
            u,v=direction(walk,j)
            for drive,(x,y) in drives[tuple(q)]:
                if abs(x*v-y*u)<.82:continue
                # Delimit the gate only. Clip to the actual path afterwards.
                gate=point.buffer(3.85,quad_segs=6).intersection(
                    LineString(drive).buffer(2.12,quad_segs=5))
                yield q,gate.intersection(axis.buffer(1.95 if walk in extra else 1.48))

def flush_crossings(ways,layers,curbs,extra=(),mainline=None):
    from shapely import union_all
    gates=union_all([g for _,g in driveway_aprons(ways,extra)])
    # Work *before* cutting height triangles; keep the aprons flush instead
    # of generating a pair of curbs across every traversing service lane.
    paving=gates.intersection(layers[1])
    # A crossing near a T must never nibble into the through road.
    if mainline is not None:paving=paving.difference(mainline)
    layers[0]=layers[0].difference(paving)
    return curbs.difference(paving.buffer(.18,quad_segs=4))


def kerb_frontage(name,frame,road,walk,parking,trees,keep=()):
    """Reclaim *enclosed* strips of fallback lawn from the two hard edges.

    A road-only island, walk-only garden, mapped tree pit, or open lawn is
    never a missing sidewalk. Do this before clipping and rasterising, so
    a widened path is walkable and the chart, terrain and props agree.
    Spanning strips have named geometry in forecourts()/terminal_walk().
    """
    from shapely import MultiPoint, get_parts, union_all
    field=frame.difference(union_all([road,walk,parking,*keep]))
    roots=MultiPoint(trees)
    additions=[]
    for gap in get_parts(field):
        if gap.area<.0001 or gap.area>190 or len(gap.interiors):continue
        if gap.intersects(frame.boundary) or gap.distance(roots)<.30:continue
        # The whole component must be thin; never open/close a landscape
        # with a blanket buffer. A 2.5 m disc must not fit anywhere.
        if not gap.buffer(-1.25,quad_segs=6).is_empty:continue
        # Use the shared lengths, not proximity at a single corner.
        # Geometry may have been simplified/subtracted before this call.
        nearby=gap.envelope.buffer(.05,quad_segs=1)
        def facing(surface):
            return gap.boundary.intersection(
                surface.intersection(nearby).buffer(.002,quad_segs=2)).length
        a,b=facing(road),facing(walk)
        if min(a,b)<.16*gap.length:continue
        if a+b<.65*gap.length:continue
        additions.append(gap)
    print(f'{name}: {len(additions)} enclosed verge remnants → paving '
          f'({sum(g.area for g in additions):.1f} m²)')
    return union_all([walk,*additions])


def terminal_walk():
    # 766528258 follows the north side of 1333562671 to Gahurova.
    # Preserve the larger lawn west of the junction while running the
    # shared path right up to the kerb on *both* sides of x=336.
    return Polygon([(326.8,166.2),(327.5,167.3),(328.6,168.25),
                    (330,169.18),(334.16,169.37),(361.25,172.28),
                    (373.76,173.46),(374.35,167.39),(329.3,163.68)])


def prace_frontage():
    # A wider pedestrian area (771068483) and 313049316 lead into the
    # stop at Náměstí Práce. Extend only their street side, retaining the
    # western lawn, the underpass opening and the planted central divide.
    return Polygon([(176.81,-1.7),(176.85,-.56),(176.97,-.11),(177.21,.32),
                    (177.63,.69),(178.2,.92),(187,3.8),(203,3.6),(218,2.1),
                    (265,-1.98),(265,-4.5),(221,-4.5),(215,-2.36),
                    (202,-2.4),(177.1,-2.03)])

def boarding_aprons(tile,ways):
    """Boarding points and shelter side from the same sources as TransitStops.

    Approximate *passenger* area only. Never infer a new bus lane, move
    the axis or put a rigid plane over a sloped street. On the original
    three platforms the already modelled plazas/trees delimit the apron.
    The lower Práce apron is already part of prace_frontage().
    """
    import csv
    from math import hypot
    from osm import base,xy
    # Passenger-side positions and nearest points on the surveyed axis;
    # directions are local to the individual carriageway, not the route.
    roofs={
        'Site':{'57/1':()},
        'Centre':{'56/1':(),'112/1':(1220000547,1220000548),
                  '112/2':(1220000546,)},
        'Slope':{'24/1':(1220000551,),'24/2':(1220000549,1220000550),
                 '73/1':(),'73/2':(1220000554,),
                 '16/1':(1220000555,),'16/2':(),
                 '93/1':(1220000556,),'93/2':(1220000557,)},
    }[tile]
    # Offsets (along start, along end, back) for untraced passenger
    # areas. Stop 56/1 meets the existing sidewalk just before the tree;
    # 73/1 matches the photograph-derived shelter in TransitStops.
    limits={'57/1':(-14,3.5,8.2),'56/1':(-15,8,2.35),
            '73/1':(-12,3.35,4.13),'16/2':(-12,3.35,2.4)}
    with (base/'transit-platforms.csv').open(encoding='utf-8') as f:
        stops={row['pasport']:row for row in csv.DictReader(f)}
    for key,shelters in roofs.items():
        rec=stops[key]
        x,z=xy(float(rec['lon']),float(rec['lat']))
        nx,nz=x-float(rec['road_x']),z-float(rec['road_z'])
        width=hypot(nx,nz)
        assert 4<width<13
        nx,nz=nx/width,nz/width
        if shelters:
            points=[p for way in shelters for p in ways[way][1]]
            u=[(b-z)*nx-(a-x)*nz for a,b in points]
            v=[(a-x)*nx+(b-z)*nz for a,b in points]
            lo,hi,back=min(-12,min(u)-.55),max(3.35,max(u)+.55),max(v)+.38
        else:
            lo,hi,back=limits[key]
        # The existing asphalt takes priority, trimming the leading edge
        # of every platform to the actual curve of the local road.
        def at(a,b):return x-a*nz+b*nx,z+a*nx+b*nz
        yield Polygon([at(lo,-width+1),at(lo,back-.65),at(lo+.2,back-.2),
                       at(lo+.65,back),at(hi-.65,back),at(hi-.2,back-.2),
                       at(hi,back-.65),at(hi,-width+1)])
