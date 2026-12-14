"""Town extension: python3 Data/Survey/centre.py [--source DIR]"""
import argparse
import gzip
import json
from pathlib import Path
from gahurova import passage
from skolni import paving_seam, seat_seam_on_chart, seat, write_detail
from joins import (boarding_aprons,kerb_frontage,terminal_walk,centre_corner,shopfronts,
                   flush_crossings,town_lanes,south_landing,TERMINAL_LOOP,LOOP_WIDTH)
import numpy as np
from PIL import Image
from shapely import contains_xy, get_parts, orient_polygons, union_all
from north import (NORTH, base, ET, tags, gps, Transformer, Point, LineString,
                   Polygon, box, bake, raster, source)

EDGE = box(336,-176,932,348)
CITY = box(-124,-22,906,328).union(box(86,-150,906,-22)).union(box(336,-169,906,-149))
CENTRE = base / 'centre.json.gz'
EXTRAS = (33891034,33899660,26343015,1566622921,62941121,33891036,38709013)
SHELTERS = (1220000545,1220000546,1220000547,1220000548,1052129133)

def write(path, data):
    blob=json.dumps(data,sort_keys=True,separators=(',',':')).encode()
    with gzip.GzipFile(path,'wb',mtime=0) as f:f.write(blob)

def read(path):
    relief,raw,points = json.loads(gzip.decompress(path.read_bytes()))
    return relief,{int(i):v for i,v in raw.items()},points

def prepare(folder, key, origin, dst, extent, more=()):
    """OSM feature/type and robust roof estimate from ČÚZK DMP minus DMR.
    Discard street names, addresses, user metadata, images and raw samples.
    """
    xml=folder/(key+'.osm')
    dmr=folder/(key+'-dmr5g.tif')
    source(xml,dmr,origin,dst,extent,more)
    doc=ET.parse(xml)
    kind={int(w.get('id')):tags(w) for w in doc.findall('way')}
    relief,ways,pts=read(dst)
    proj=Transformer.from_crs(4326,3857,always_xy=True)
    heights,roofs=[np.array(Image.open(im)) for im in (dmr,folder/(key+'-dmp.tif'))]
    def height(poly,levels):
        x,z,r,b=poly.bounds
        xs,zs=np.meshgrid(np.arange(x+.35,r,.7),np.arange(z+.35,b,.7))
        inside=contains_xy(poly,xs,zs)
        if not inside.any():
            xs,zs=map(np.array,zip(poly.representative_point().coords[0]))
        else:xs,zs=xs[inside],zs[inside]
        e,n=proj.transform(*gps(xs,zs))
        ix=(np.asarray(e)-origin[0]).astype('int32').clip(0,roofs.shape[1]-1)
        iy=(origin[1]-np.asarray(n)).astype('int32').clip(0,roofs.shape[0]-1)
        ground=float(np.median(heights[iy,ix]))
        top=float(np.median(roofs[iy,ix]))
        fallback=top-ground<2.8 or top-ground>80
        if fallback:top=ground+3.26*(levels or 1)
        return round(top,1),levels or min(15,max(1,round((top-ground)/3.45))),int(fallback)
    def integer(q):
        try:return int(q)
        except (ValueError,TypeError):return 0
    data={}
    for i,(tag,coords) in ways.items():
        t=kind[i]
        if tag=='building' or i==33891034:
            g=Polygon(coords).buffer(0).intersection(extent)
            if g.area<3:continue
            data[i]=[tag,coords, *height(g,integer(t.get('building:levels')))]
        else:
            data[i]=[tag,coords,integer(t.get('lanes')),int(t.get('area')=='yes'),int(t.get('access')=='private')]
    # Estimate additional park crowns only, not a survey of trunk locations.
    # Avoid buildings/walkways/benches; near-vertical DMP peaks sometimes
    # belong to a weather vane or line support rather than a tree.
    if key=='centrum':
        park=union_all([Polygon(data[33891036][1]),Polygon(data[38709013][1]),
                        box(405,154,550,324)])
        obstacles=[Polygon(coords).buffer(0).buffer(4)
                   for i,(tag,coords,*_) in data.items() if tag=='building' or i==33891034]
        obstacles += [Point(p).buffer(4) for p in pts['tree']+pts['bench']]
        free=park.difference(union_all(obstacles+[
            union_all(group).buffer(1.7) for group in layers_for(data,extent)]))
        xx,zz=np.meshgrid(np.arange(405,801),np.arange(-82,325))
        mask=contains_xy(free,xx,zz)
        xs,zs=xx[mask],zz[mask]
        e,n=proj.transform(*gps(xs,zs))
        ix=(np.asarray(e)-origin[0]).astype('int32')
        iy=(origin[1]-np.asarray(n)).astype('int32')
        h=roofs[iy,ix]-heights[iy,ix]
        crowns=[]
        for i in np.argsort(h)[::-1]:
            if h[i]<6:break
            x,z=int(xs[i]),int(zs[i])
            if all((x-q)**2+(z-v)**2>84 for q,v in crowns):
                crowns.append([x,z])
        pts['canopy']=crowns
    write(dst,[relief,data,pts])

def layers_for(ways, extent, skip=(), widths=None, join=None):
    roads=[];paths=[];parking=[]
    widths=widths or {}
    for i,(kind,coords,n,area,private) in ways.items():
        if i in skip:continue
        axis=LineString(coords)
        major=kind in ('primary','secondary','tertiary','trunk','primary_link','tertiary_link')
        if major or kind in ('residential','service','living_street','unclassified','busway') or i in widths:
            w=widths.get(i,n*3.15 if n else 6.5 if major else 4.1 if kind=='service' else 5.2)
            (parking if private else roads).append(axis.buffer(w/2,quad_segs=5))
        elif kind in ('footway','path','pedestrian','steps','cycleway','platform'):
            if area and len(coords)>3:paths.append(Polygon(coords).buffer(0))
            # Curves crossing x=336 use Site/North's walking widths.
            elif join is not None and axis.bounds[0]<=join+2 and axis.bounds[2]>=join-2:
                paths.append(axis.buffer(.74 if kind=='path' else 1.34,quad_segs=5))
            else:paths.append(axis.buffer(.8 if kind=='path' else 1.4,quad_segs=4))
        elif kind=='parking' and len(coords)>=4:
            parking.append(Polygon(coords).buffer(0))
    return roads,paths,parking

def city_buildings(ways,extent,skip=()):
    buildings=[]
    for i,(kind,coords,top,levels,fallback) in ways.items():
        if kind!='building' or i in skip:continue
        # The surrounding apron remains scenery and avoids chopping houses
        # at the playable edge. Clip only at the far edge of the survey.
        poly=Polygon(coords).buffer(0).intersection(extent).simplify(.12)
        for g in get_parts(poly):
            if g.area<3:continue
            # binary parcel format has one solid exterior per record
            buildings.append((i,top,levels,orient_polygons(Polygon(g.exterior),exterior_cw=True)))
    return buildings

def generate():
    relief,ways,points=read(CENTRE)
    northern=read(NORTH)[0]
    old=json.loads((base/'east-relief.json').read_text())
    for j,row in enumerate(relief):
        row[0]=(old[j] if j<81 else northern[j-81])[120]
    def poly(i):return Polygon(ways[i][1]).buffer(0)
    buildings=city_buildings(ways,EDGE,(766521946,*SHELTERS))
    # Castle exterior only. Interpret the recessed inner court in the roof mesh.
    castle=poly(33891034)
    buildings.append((33891034,*ways[33891034][2:4],orient_polygons(castle,exterior_cw=True)))
    roads,paths,parking=layers_for(ways,EDGE,skip=(33888259,67485766,37289446,37976993,65644994),join=336,widths={1333562671:6,40430022:12.9,TERMINAL_LOOP:LOOP_WIDTH})
    turn,walk,through,apron=centre_corner(ways)
    roads.append(turn)
    paths.extend([apron,terminal_walk()])
    paths.extend(boarding_aprons('Centre',ways))
    roads.extend(town_lanes(ways))
    # The eastern shoulder of 33888253 is 22 cm inside the bridge
    # kerb. Flare it into the service junction up to the exact deck face.
    roads.append(Polygon([(390,327),(393.8,327),(391.71,330),
                          (391.53,336),(390,336)]))
    paths.extend(south_landing())
    square=Polygon(ways[26343015][1]+ways[1566622921][1]).buffer(0)
    paths += [square,poly(62941121)]
    roads += [Point(x,z).buffer(r,quad_segs=6) for x,z,r in
              [(390.5,168.7,9.7),(396.4,69.6,10.5),(401.5,-36.4,8.5),
               (846,40.5,10),(771.6,-160.3,7)]]
    # Svit terminal continues to the north-east seam. Do not pave the park.
    parking.append(box(330,262,361,342))
    inset=passage(ways,relief,paths)
    layers=[union_all(group).simplify(.045) for group in (roads,paths,parking)]
    layers[1]=layers[1].union(inset)
    curbs=layers[0].boundary.intersection(EDGE).difference(box(335,-180,336.02,349))
    curbs=flush_crossings(ways,layers,curbs,[walk],through)
    layers[1]=kerb_frontage('Centre',EDGE,*layers,points['tree']+points['canopy'])
    curbs=shopfronts(ways,layers,curbs,through)
    # Dropped kerb at the start of the pedestrian-only street.
    curbs=curbs.difference(LineString(ways[1566622917][1]).buffer(1.55))
    # Zarámí: a continuous curb here cut off a mapped parking strip.
    curbs=curbs.difference(poly(66889143).buffer(.12))
    crossings,curbs=seat(ways,layers[0],curbs)
    offset=(333,-180)
    chart=raster(CITY,layers,buildings,offset,(1168,1040))
    seam=paving_seam(layers)
    seat_seam_on_chart(chart,seam,offset)
    bake('Centre',EDGE,relief,buildings,layers,curbs,points['tree']+points['canopy'],points['bench'],chart,offset,paving_inset=inset)
    write_detail(crossings,layers,relief,EDGE)

if __name__=='__main__':
    args=argparse.ArgumentParser()
    args.add_argument('--source',type=Path)
    folder=args.parse_args().source
    if folder:prepare(folder,'centrum',(1965940,6313740),CENTRE,EDGE,EXTRAS)
    generate()
