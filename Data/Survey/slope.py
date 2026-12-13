"""Jižní Svahy: the Gahurova bridge is a deck, not the river-bed height."""
import argparse
import struct
from pathlib import Path
import numpy as np
from PIL import Image
from shapely import contains_xy, get_parts, union_all
from centre import (prepare,write,read,city_buildings,layers_for,CENTRE,
                    NORTH,CITY,base,Point,LineString,Polygon,box,bake,raster)
from gahurova import travnik
import pod_babou,cepkov_bay
from joins import boarding_aprons,kerb_frontage,flush_crossings
from north import triangles,RES,ET,xy,tags,Transformer,gps

EDGE=box(-144,348,668,1412)
SLOPE=base/'svah.json.gz'
NORTH_CAP=1388
BRIDGE=26343081
RIVER=207287637
WALL=109623631
TRACKS=(405274143,65619440,65619439,65619445,65619448,65619524)
AXIS=(26343081,26343082,33888257,40496278,40531957,949677519,40531956,
      40494288,38709060,224804668,290670365,180091726,180091722)
DOWN=(27742640,180091712,40531958,162876994)
SHELTERS=(1220000551,1220000554,1220000555)
WATER_FOOT=(1293380785,1293380786)

def line(ways,ids):
    ps=list(ways[ids[0]][1])
    for i in ids[1:]:
        assert ps[-1]==ways[i][1][0],i
        ps+=ways[i][1][1:]
    return LineString(ps)

def bridge_x(z):
    return 384.9-(z-343.3)*.029

def gather(folder):
    origin=(1964600,6315120)
    prepare(folder,'svah',origin,SLOPE,EDGE,(RIVER,WALL,*TRACKS))
    relief,ways,pts=read(SLOPE)
    # Do not keep irrelevant parts of long OSM ways beyond this projection.
    ways[RIVER][1]=list(Polygon(ways[RIVER][1]).buffer(0).intersection(EDGE).exterior.coords)
    for i in TRACKS:
        ways[i][1]=list(LineString(ways[i][1]).intersection(EDGE).coords)
    doc=ET.parse(folder/'svah.osm')
    pts['stops']={}
    for node in doc.findall('node'):
        if tags(node).get('highway')!='bus_stop':continue
        pos=xy(float(node.get('lon')),float(node.get('lat')))
        if EDGE.contains(Point(pos)):pts['stops'][node.get('id')]=[round(v,3)for v in pos]
    dmr,dmp=[np.array(Image.open(folder/('svah-'+s+'.tif'))) for s in ('dmr5g','dmp')]
    proj=Transformer.from_crs(4326,3857,always_xy=True)
    def ixz(x,z):
        e,n=proj.transform(*gps(x,z))
        return (origin[1]-np.asarray(n)).astype('int32'),(np.asarray(e)-origin[0]).astype('int32')
    def deck(z):
        k=ixz(bridge_x(z)+np.arange(-5,5.1,.5),np.full(21,z))
        return round(float(np.median(dmp[k])),2)
    pts['deck']=[[z,deck(z)]for z in range(336,537,8)]
    # Coarse DMP crowns, only outside parcel/yard boundaries and travel paths.
    # Maxima at cables above roads do not become obstacle trees.
    obstacles=[g.buffer(4) for _,_,_,g in city_buildings(ways,EDGE)]
    obstacles += [Point(p).buffer(4)for p in pts['tree']+pts['bench']]
    free=box(-137,563,659,1406).difference(union_all(obstacles+[
        union_all(group).buffer(2.1)for group in layers_for(ways,EDGE)]))
    xx,zz=np.meshgrid(np.arange(-137,659,2),np.arange(563,1406,2))
    mask=contains_xy(free,xx,zz)
    xs,zs=xx[mask],zz[mask]
    k=ixz(xs,zs)
    h=dmp[k]-dmr[k]
    crowns=[]
    for i in np.argsort(h)[::-1]:
        if h[i]<6 or len(crowns)>660:break
        x,z=int(xs[i]),int(zs[i])
        if all((x-q)**2+(z-v)**2>213 for q,v in crowns):crowns.append([x,z])
    pts['canopy']=crowns
    write(SLOPE,[relief,ways,pts])

def landing(ways):
    """Continue both deck kerbs into the survey, not the tile boundary.

    The DMP deck ends at z=544; the mapped approach has already turned by
    then. Ease the carriageway back onto 26343082 before its next bend.
    Preserve the original axes for traffic/line 9. Both pavements are
    proper clipped walking surfaces, rather than paint over the verge.
    """
    def approach(way,radius,offset,half,end):
        target=LineString(ways[way][1]).buffer(radius,quad_segs=5)
        def section(z):
            left=target.intersection(LineString([(350,z),(420,z)]))
            assert left.geom_type=='LineString' and not left.is_empty
            return left.bounds[0],left.bounds[2]
        finish=section(end)
        prev=section(end-.1)
        # Hermite interpolation: same tangent *and* position at each end.
        def side(index):
            dx=offset+(-half if index==0 else half)
            a,b=bridge_x(544)+dx,finish[index]
            run=end-544
            m=-.029*run
            n=(b-prev[index])*10*run
            points=[(bridge_x(520)+dx,520)]
            for dz in range(0,run+1,2):
                t=dz/run
                x=a+(b-a)*t*t*(3-2*t)+t*(1-t)*((1-t)*m-t*n)
                points.append((x,544+dz))
            return points
        return Polygon(side(0)+side(1)[::-1]).union(
            target.difference(box(350,500,420,end)))
    return (approach(26343082,6.3,0,6.42,562),
            [approach(55971412,1.4,-8.17,1.75,558),
             approach(55971401,1.4,8.17,1.75,558)])

def generate():
    relief,ways,pts=read(SLOPE)
    # Survey seam. Heights below the bridge remain railway / water heights.
    relief[0]=read(NORTH)[0][-1][:120]+read(CENTRE)[0][-1][:84]
    assert len(relief[0])==204
    excluded=(67025866,1220197393,1421340791,*SHELTERS)
    river=Polygon(ways[RIVER][1]).buffer(0)
    roads,paths,parking=layers_for(ways,EDGE,skip=(BRIDGE,*WATER_FOOT,26343082,55971412,55971401,
        38303995,38303996,67026070,67026071,67028097))
    court,garage=travnik(ways,roads,paths,parking)
    buildings=city_buildings(ways,EDGE,excluded)
    approach,walks=landing(ways)
    roads.append(approach)
    paths.extend(walks)
    paths.extend(boarding_aprons('Slope',ways))
    axis=line(ways,AXIS).intersection(EDGE)
    down=line(ways,DOWN)
    # Draw terrain and the short independent elevated deck separately.
    layers=[union_all(group).simplify(.056) for group in (roads,paths,parking)]
    curbs=layers[0].boundary.intersection(EDGE).difference(box(-145,346,669,348.05))
    curbs=flush_crossings(ways,layers,curbs)
    curbs=curbs.difference(court.buffer(.12)).difference(garage.buffer(.12))
    layers[1]=kerb_frontage('Slope',box(-144,552,668,1412),*layers,pts['tree']+pts['canopy'])
    # Let the published verge/driveway rules finish unchanged. Redress just
    # the outer kerb that ceases to be a boundary when the new bay joins it.
    base_layers=layers[:]
    layers[0],layers[1],bay,tactile,apron=pod_babou.build(ways,layers[0],layers[1])
    layers[0],layers[1],cepkov,cepkov_apron=cepkov_bay.build(ways,layers[0],layers[1])
    bays=bay.union(cepkov)
    seam=bays.buffer(.003)
    curbs=curbs.difference(seam).union(layers[0].boundary.intersection(seam))
    upper=box(-124,552,646,NORTH_CAP)
    bridge=LineString([(bridge_x(z),z)for z in (312,570)]).buffer(9.87,cap_style='flat')
    # The west footway bends away before the old straight corridor
    # opened at 552. Include the fork on the plan as well as in ZoneEdge.
    fan=Polygon([(bridge_x(544+i)-9.87-i/8*(1.2+4.8*i/8),544+i)
                 for i in range(9)]+[(380,552),(380,544)])
    # The southern pavement turns off towards the residential road
    # before the old limit at 328. Assert the same wing in check-joins.
    corner=Polygon([(bridge_x(326)+9.87+8,326),(bridge_x(336)+9.87,336),
                    (390,336),(390,326)])
    shape=CITY.union(bridge).union(fan).union(upper).union(corner)
    primary=LineString([(bridge_x(z),z)for z in (298,544)])
    # TownParcel omits these open shelters. Keep the survey records
    # intact, but never paint their roofs as buildings on the walk layer.
    canopies=(1220000549,1220000550,1220000556,1220000557)
    enclosed=[p for p in buildings if p[0] not in canopies]
    def bake_chart(surfaces):
        return raster(shape,[surfaces[0].union(primary.buffer(6.42,cap_style='flat')),
            surfaces[1].union(bridge.intersection(box(360,326,400,544))).union(corner),
            surfaces[2]],enclosed,(-135,326),(1606,2148))
    # Preserve the existing quantized plan beyond the physical patch; a
    # union might otherwise change rounding on the same distant edge.
    from PIL import Image,ImageDraw
    def coords(g):return [(round((x+135)*2),round((z-326)*2))for x,z in g.coords]
    chart=bake_chart(base_layers)
    local=Image.new('L',chart.size)
    for p in get_parts(union_all((bays,apron,cepkov_apron)).buffer(.52)):
        ImageDraw.Draw(local).polygon(coords(p.exterior),255)
    chart.paste(bake_chart(layers),(0,0),local)
    # Render the two sides of the bridge, the precise Dřevnice polygon and
    # the rail bundle in the plan as context, not false connections.
    pen=ImageDraw.Draw(chart)
    for g in get_parts(river.difference(bridge.buffer(1))):
        pen.polygon(coords(g.exterior),88)
    for i in TRACKS:
        for g in get_parts(LineString(ways[i][1]).difference(bridge.buffer(1))):
            pen.line(coords(g),35,2)
    # Isolate north face of the bridge from private factory access on the plan.
    bake('Slope',EDGE,relief,buildings,layers,curbs,pts['tree']+pts['canopy'],pts['bench'],chart,(-135,326),
         paving_inset=tactile,road_inset=bays)
    pod_babou.write(RES/'PodBabou.bytes',bay,tactile)
    cepkov_bay.write(RES/'CepkovBay.bytes',cepkov)
    with (RES/'SlopeDetail.bytes').open('wb') as f:
        f.write(b'ZD01')
        def write_points(values):
            values=list(values)
            f.write(struct.pack('<i',len(values)))
            for p in values:f.write(struct.pack('<ff',*p))
        write_points([(z,h-227)for z,h in pts['deck']])
        write_points(triangles(river))
        write_points(ways[WALL][1])
        f.write(struct.pack('<i',len(TRACKS)))
        for i in TRACKS:write_points(ways[i][1])
        write_points([(384.9,343.3)]+list(axis.coords))
        write_points(down.coords)
        write_points([pts['stops'][str(i)]for i in (388305572,388305573,388305569,388305570,388259243,388259246,388259213,388259216)])

if __name__=='__main__':
    args=argparse.ArgumentParser()
    args.add_argument('--source',type=Path)
    folder=args.parse_args().source
    if folder:gather(folder)
    generate()
