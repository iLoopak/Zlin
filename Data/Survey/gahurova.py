"""Two distinct Gahurova sites, in the local game X/Z metre frame.

Tunnel ways are omitted by the generic 2.5D importer. Keep the two original
portal pairs using the same OSM download as centre.py. No API in the build.
"""
from shapely import LineString,Polygon,union_all

# 65644991, footway, layer=-1, tunnel, lit, asphalt. Endpoints also
# retained by 37976993 and 65644994. Widths are an art choice.
W=(373.4099,262.8690)
E=(395.1824,264.7473)
HALF=1.45
TOP=253.76
FOOT=E[1]-HALF

def z_at(x):
    return min(E[1],W[1]+(x-W[0])*(E[1]-W[1])/(E[0]-W[0]))

def strip(x0,x1):
    return Polygon([(x0,z_at(x0)-HALF),(x0,z_at(x0)+HALF),
                    (x1,z_at(x1)+HALF),(x1,z_at(x1)-HALF)])

def passage(ways,relief,paths):
    assert tuple(ways[37976993][1][-1])==W and tuple(ways[65644994][1][0])==E
    assert ways[37289446][1]==[[397.3111,264.9139],[398.0088,253.76]]
    # Snap the coarse 4 m terrain at the three thresholds. The eastern
    # steps start at the footway to U Zámku. Do not disturb asphalt.
    for x,z,h in ((372,260,215.95),(372,264,215.95),(372,268,215.95),
                  (400,260,215.45),(400,264,215.45),(400,268,215.45),
                  (396,252,219.04),(396,256,219.04),
                  (400,252,219.04),(400,256,219.04)):
        relief[(z+176)//4][(x-336)//4]=h
    # The courtyard and stair rectangles are a separate tessellation
    # inside the paving stream. Unity replaces only those exact triangles
    # with the lower approaches, visible risers and side walls.
    west=strip(372,376)
    east=strip(E[0],400)
    step=Polygon([(398.0088-1.4,TOP),(397.41-1.4,FOOT),
                  (397.41+1.4,FOOT),(398.0088+1.4,TOP)])
    inset=union_all([west,east,step])
    # Lower apron north along the station, way 65645008. Unlike the
    # crossing, there is no traversable higher road directly above it.
    a=ways[1234971251][1][0]; b=ways[38705966][1][-1]
    assert a==[368.9361,267.8563] and b==[367.7846,336.368]
    paths.extend([LineString([a,b]).buffer(1.4,quad_segs=4),
                  Polygon([(370.0,260.5),(372,260.5),(372,264.6),
                           (370.5,266.4),(369.5,265.8)]),
                  LineString(ways[1234971252][1]).buffer(1.48),
                  LineString(ways[1191586023][1][:2]).buffer(1.49)])
    return inset

def travnik(ways,roads,paths,parking):
    # 38303995 is both amenity=parking *and* building=parking. The old
    # parking-wins import collapsed an 11 m structure into dark ground.
    # DMP median (0.7 m samples, footprint inset by 1 m): 225.402 m Bpv.
    garage=ways[38303995][1]
    ways[38303995]=['building',garage,225.4,3,0]
    # The service centreline ends *inside* the lot. Stop the through-road
    # material at its outer edge, no curb or circular cul-de-sac in a bay.
    lot=Polygon(ways[67026070][1])
    drive=LineString(ways[67026071][1][:3]).buffer(2.35)
    drive=drive.union(Polygon([(396.4,381.7),(401.6,382.1),(402.0,385.4),
                               (393.0,383.0),(393.0,379.8)]))
    garage_drive=LineString(ways[38303996][1]).buffer(2.15,cap_style='flat')
    # The courtyard on the ortho runs to the garage and the north
    # footway, not a 0.8 m strip of turf between two paved surfaces.
    p=ways[67026070][1]
    walk_north=ways[1299077827][1]
    court=union_all([lot,Polygon([p[3],p[2],garage[13],garage[0]]),
                     Polygon([p[4],p[3],garage[0],walk_north[-2],walk_north[-1]])])
    # West bus depot: miter to the walk, keep the genuine grass island
    # beyond the depot and the footway crossing under the northbound lane.
    depot=ways[86201099][1]
    side=ways[1191573487][1]
    parking.append(Polygon([depot[0],side[0],*side[1:4],
                            *ways[38196812][1][1::-1],*depot[4:0:-1]]).buffer(0))
    roads.extend([drive.difference(lot),garage_drive.difference(Polygon(garage))])
    # The walk to the south side reaches a side apron, not the middle
    # of the east-west manoeuvring aisle. Keep the original axis up to
    # its access to the parking area; the shared part uses court asphalt.
    walk=LineString(ways[67028097][1]).buffer(1.4).difference(court)
    paths.append(walk)
    parking.append(court)
    return court,Polygon(garage)
