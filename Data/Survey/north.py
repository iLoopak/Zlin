"""Derived map tiles. Keep the approved southern court and Site.bytes unchanged.

python3 Data/Survey/north.py [--source DIR]  # DIR: north.osm, svit-dmr5g.tif
"""
import argparse
import gzip
import json
import struct
from pathlib import Path
from joins import terminal_walk,kerb_frontage,forecourts,LOOP_WIDTH,TERMINAL_LOOP,SERVICE_WIDTH,YARD_LANE
import shapely
from shapely import (constrained_delaunay_triangles, get_parts, orient_polygons,
                     segmentize, union_all)
from PIL import Image, ImageDraw
from osm import base, ET, xy, gps, Point, LineString, Polygon, box, Transformer, tags

RES = base.parents[1] / 'District/Assets/Resources'
NORTH = base / 'north.json.gz'
EDGE = box(-144, 148, 368, 348)
# OSM objects, absolute roof altitude (median DMP, m Bpv), visually expressed decks.
TOPS = {
    55729299: (237.4,4), 55729282: (245.1,5), 55729304: (262.9,9),
    55729311: (245.9,7), 55729309: (243.1,6), 159978952: (238.9,4),
    766521946: (220.9,1), 766521947: (220.5,1), 1393914228: (223.8,1),
    1149600740: (223.9,1), 55729290: (245.0,5), 741227307: (235.9,4)
}

def source(xml, dmr, origin, dst, extent, more=()):
    """Project only geometry, selected non-personal tags and the 4m DMR grid."""
    doc = ET.parse(xml)
    x0,z0,x1,z1 = [int(i) for i in extent.bounds]
    proj = Transformer.from_crs(4326,3857,always_xy=True)
    heights = Image.open(dmr)
    def elevation(x,z):
        e,n = proj.transform(*gps(x,z))
        h = heights.getpixel((int(e-origin[0]),int(origin[1]-n)))
        assert 100<h<600
        return round(h,1)
    relief = [[elevation(x,z) for x in range(x0,x1+1,4)] for z in range(z0,z1+1,4)]
    nodes,points,ways = {},{'tree':[],'bench':[]},{}
    for node in doc.findall('node'):
        p = xy(float(node.get('lon')),float(node.get('lat')))
        nodes[node.get('id')] = [round(v,4) for v in p]
        t = tags(node)
        if extent.contains(Point(p)):
            for k,v in [('natural','tree'),('amenity','bench')]:
                if t.get(k)==v: points[v].append(nodes[node.get('id')])
    for way in doc.findall('way'):
        i = int(way.get('id'))
        t = tags(way)
        kind = t.get('highway')
        if t.get('building'): kind = 'building'
        if t.get('amenity')=='parking' and t.get('parking')!='underground': kind = 'parking'
        if i in more: kind = 'manual'
        if not kind or t.get('tunnel') or t.get('layer')=='-1': continue
        coords = [nodes[n.get('ref')] for n in way.findall('nd')]
        if len(coords)<2 or not LineString(coords).intersects(extent): continue
        ways[i] = (kind,coords)
    blob = json.dumps([relief,ways,points],separators=(',',':'),sort_keys=True).encode()
    with gzip.GzipFile(dst,'wb',mtime=0) as f: f.write(blob)

def triangles(poly):
    for g in get_parts(constrained_delaunay_triangles(poly)):
        if g.area>1e-7:
            yield from orient_polygons(g,exterior_cw=True).exterior.coords[:-1]

def raster(area,layers,buildings,offset,size):
    """Just the first channel is consumed by BakeChart and Surface."""
    chart = Image.new('L',size,16)
    pen = ImageDraw.Draw(chart)
    def line(r):
        return [(round((x-offset[0])*2),round((z-offset[1])*2)) for x,z in r.coords]
    def paint(geom,col):
        for p in get_parts(geom):
            if p.geom_type=='Polygon' and not p.is_empty:
                pen.polygon(line(p.exterior),col)
                for hole in p.interiors: pen.polygon(line(hole),27)
    paint(area,27)
    for layer,col in reversed(list(zip(layers,(137,54,56)))):
        mask = Image.new("L",size)
        # Nested islands must survive a later, enclosing polygon's hole.
        for p in sorted(get_parts(area.intersection(layer)),key=lambda g:g.envelope.area,reverse=True):
            if p.geom_type=='Polygon' and not p.is_empty:
                ImageDraw.Draw(mask).polygon(line(p.exterior),255)
                for hole in p.interiors: ImageDraw.Draw(mask).polygon(line(hole),0)
        chart.paste(col,(0,0,*size),mask)
    for _,_,_,poly in buildings: paint(poly.intersection(area),80)
    pen.line(line(area.exterior),213,2)
    return chart

def chunks(cells,surface):
    # Avoid overlaying every 4 m triangle with a whole district at once.
    # A full cell of overlap keeps all pre-clipped edges outside the cuts.
    for i in range(0,len(cells),1024):
        chunk=cells[i:i+1024]
        x,z,r,b=shapely.total_bounds(chunk)
        window=surface.intersection(box(x-4,z-4,r+4,b+4))
        yield from get_parts(shapely.intersection(chunk,window))

def bake(name,extent,relief,buildings,layers,curbs,trees,benches,chart,offset,paving_inset=None, road_inset=None):
    """Write all grade-clipped surfaces to the same triangulation used by Grade()."""
    x0,z0,x1,z1 = map(int,extent.bounds)
    cells = []
    for x in range(x0,x1,4):
        for z in range(z0,z1,4):
            a,b=(x+4,z),(x,z+4)
            cells.extend((Polygon([(x,z),a,b]), Polygon([(x+4,z+4),b,a])))
    with (RES/(name+'.bytes')).open('wb') as f:
        def write(fmt,*args): f.write(struct.pack('<'+fmt,*args))
        def points(iterable):
            ps = list(iterable)
            write('i',len(ps))
            for p in ps: write('ff',*p)
        write('4s4i',b'ZL01',x0,z0,x1,z1)
        for row in relief:
            for h in row: write('f',h-227)
        write('i',len(buildings))
        for i,top,levels,poly in buildings:
            write('ifi',i,top-227,levels)
            points(poly.exterior.coords[:-1]); points(triangles(poly))
        rest=extent
        for index,layer in enumerate([*layers,extent]):
            surface=rest.intersection(layer)
            rest=rest.difference(layer)
            # A grade-separated entry well shares chart semantics with its
            # pavements but must not share triangles across a vertical edge.
            patches=(surface,)
            inset=road_inset if index==0 else paving_inset if index==1 else None
            if inset is not None:
                assert inset.difference(surface).area<1e-5
                patches=surface.difference(inset),inset
            pieces=(g for patch in patches for g in chunks(cells,patch))
            points(q for part in pieces if part.area>1e-6 for q in triangles(part))
        points(p for g in get_parts(segmentize(curbs,1.1)) if g.geom_type=='LineString'
               for pair in zip(g.coords,g.coords[1:]) for p in pair)
        points(trees); points(benches)
        write('4i',*offset,*chart.size)
        f.write(chart.tobytes())
    print(name,len(buildings),'buildings',len(trees),'trees',len(benches),'benches',(RES/(name+'.bytes')).stat().st_size,'bytes')

def generate():
    relief,raw,points = json.loads(gzip.decompress(NORTH.read_bytes()))
    ways = {int(i):v for i,v in raw.items()}
    # Same seam as Site, including its rounding, even after a new DMR survey.
    relief[0] = json.loads((base/'east-relief.json').read_text())[81]
    # Traverse the platform at grade: interpolate between surveyed landings,
    # not across the DMR point cloud's abrupt risers at the two stair flights.
    for z in range(244,273,4):
        row=relief[(z-148)//4]
        for lo,hi in [(100,120),(184,204)]:
            a,b=(lo+144)//4,(hi+144)//4
            for i in range(a+1,b):
                row[i]=round(row[a]+(row[b]-row[a])*(i-a)/(b-a),2)
    def path(i): return LineString(ways[i][1])
    def poly(i): return Polygon(ways[i][1]).buffer(0)
    buildings = [(i,top,levels,orient_polygons(poly(i).simplify(.05),exterior_cw=True))
                 for i,(top,levels) in TOPS.items()]
    # Construction footprint, OSM relation 21292203: no ghost of the old warehouse.
    site = Polygon(ways[1548953263][1]+ways[1553206069][1])
    buildings.append((21292203,220.3,0,orient_polygons(site,exterior_cw=True)))
    # Widths in game metres. Link to old lanes exactly at z=148. No private east-west shortcut.
    widths = {38749355:7,38303987:3.8,1460037159:4,1329620599:4,38290904:7,
              38287828:6.4,97117982:6.4,290670372:6.4,290670373:6.4,
              38287832:4.7,38196816:6.5,290676784:6.3,96121024:6,1333562671:6,
              766515754:5.2,659401810:4.7,TERMINAL_LOOP:LOOP_WIDTH,YARD_LANE:SERVICE_WIDTH,55729306:4.5,
              766515765:4.0,261184535:4.4,766518854:4.4,38705967:4.5}
    roads=[]; paths=[]; parking=[]
    for i,(kind,coords) in ways.items():
        if i==96121216: parking.append(path(i).buffer(2.55));continue  # access=private
        if i in widths or kind in ('residential','service'):
            roads.append(path(i).buffer(widths.get(i,4.1 if kind=='service' else 5.2)/2,quad_segs=5))
        elif kind in ('path','footway','steps','pedestrian','cycleway'):
            paths.append(path(i).buffer(.74 if kind=='path' else 1.34,quad_segs=5))
        elif kind=='parking' and len(coords)>=4: parking.append(poly(i))
        elif kind=='platform': paths.append(poly(i))
    # Platforms, paved forecourts and widened junction aprons judged from the ortho.
    paths += [box(102,206,201,217),box(105,239,200,277),box(101,214,105,308),
              box(199,214,204,302),box(212,206,300,214),box(212,241,304,258),
              box(105,305,199,309),box(212,171,226,194),
              box(-109,204,-14,214),box(4,187,94,190),box(110,181,194,188),
              box(210,191,276,193),box(92,149,102,192)]
    parking += [site,box(222,262,366,347),box(224,156,301,191),
                box(0,320,186,345),box(112,189,193,192),box(-103,185,-20,197)]
    aprons,lots=forecourts()
    paths.extend(aprons)
    paths.append(terminal_walk())
    parking.extend(lots)
    # Connected T junctions; crosswalks are paint, not cuts in the road surface.
    roads += [Point(x,z).buffer(r,quad_segs=7) for x,z,r in
              [(106,197,4.4),(96.6,200,4.4),(206.8,196,3.8),(196.5,196,3.7),
               (197,318,3.65),(101,314,3.6),(320.6,162,4.1)]]
    layers = [union_all(group) for group in (roads,paths,parking)]
    layers[1]=kerb_frontage('North',box(-144,148,336,348),*layers,points['tree'])
    curbs = layers[0].boundary.intersection(EDGE).difference(
        union_all([box(110,186,192,207),box(103,308,194,321),box(222,258,368,348),
                   box(-8,202,99,320),box(21,193,81,199),box(-144,146,368,148.01)]))
    area = box(-124,-22,334,328)
    chart = raster(area,layers,buildings,(-135,144),(960,392))
    bake('North',EDGE,relief,buildings,layers,curbs,points['tree'],points['bench'],chart,(-135,144))

if __name__=='__main__':
    args=argparse.ArgumentParser()
    args.add_argument('--source',type=Path)
    folder=args.parse_args().source
    if folder:
        source(folder/'north.osm',folder/'svit-dmr5g.tif',(1965260,6313440),NORTH,EDGE,
               (1548953263,1553206069))
    generate()
