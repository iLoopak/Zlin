"""Lightweight DMR apron visible only from Building 21's terrace."""
import argparse
import gzip
import json
from pathlib import Path
from struct import pack
from xml.etree import ElementTree as ET
from PIL import Image
from pyproj import Transformer
from shapely import contains_xy, union_all, orient_polygons
from shapely.geometry import Polygon, Point, LineString, box
import numpy as np
from runpy import run_path
from osm import xy,gps

DATA=Path(__file__).resolve().parent
RES=DATA.parents[1]/'District'/'Assets'/'Resources'
DERIVED=DATA/'tower-vista.json.gz'
# No triangles overlap the original Site, North or Centre. Grid is aligned
# on the existing -144/-176 outer extent, not the playable limits.
BOXES=((-520,-520,-144,528),(-144,-520,592,-176))

def sample(folder):
    lib=run_path(str(DATA/'check-north.py'))
    Tile=lib['Tile']
    site,north,city,slope=[Tile(x)for x in ('Site','North','Centre','Slope')]
    raw=Image.open(folder/'terasa-dmr5g.tif')
    assert raw.size==(1116,1125)
    dmr=np.array(raw)
    proj=Transformer.from_crs(4326,3857,always_xy=True)
    survey=box(-520,-520,592,528).difference(box(-144,-176,592,528))
    def elevation(x,z):
        e,n=proj.transform(*gps(x,z))
        y=float(dmr[int((6313888-n)/2),int((e-1964600)/2)])
        assert 140<y<390
        return y-227
    def rim(tile,x,z):
        # Exact samples at the existing boundary, including the final row/column.
        return tile.terrain[(z-tile.z0)//4,(x-tile.x0)//4]
    def height(x,z):
        if x==-144 and z>=-176:
            return rim(site if z<148 else north if z<348 else slope,x,z)
        if z==-176 and x>=-144:
            return rim(site if x<336 else city,x,z)
        return elevation(x,z)
    xml=ET.parse(folder/'terasa.osm')
    nodes={n.get('id'):xy(float(n.get('lon')),float(n.get('lat'))) for n in xml.findall('node')}
    forests=[];parks=[];town=[];roads=[];waters=[];buildings=[]
    for way in xml.findall('way'):
        t={n.get('k'):n.get('v') for n in way.findall('tag')}
        cat=None
        if t.get('natural') in ('wood','scrub') or t.get('landuse')=='forest':cat=forests
        elif t.get('landuse') in ('grass','meadow','orchard') or t.get('leisure') in ('park','pitch','recreation_ground'):cat=parks
        elif t.get('landuse') in ('industrial','retail','commercial','residential'):cat=town
        elif t.get('natural')=='water':cat=waters
        elif t.get('highway') in ('primary','secondary','tertiary','trunk','residential','service','unclassified'):cat=roads
        elif t.get('building'):cat=buildings
        else:continue
        points=[nodes[n.get('ref')]for n in way.findall('nd')]
        if len(points)<2:continue
        if cat is roads:
            line=LineString(points)
            if line.intersects(survey):roads.append(line.buffer(4.6 if t.get('highway') in ('primary','secondary') else 2.7))
            continue
        if len(points)<4:continue
        poly=Polygon(points).buffer(0)
        if poly.is_empty or not poly.intersects(survey):continue
        if cat is buildings:
            if poly.area<27 or poly.centroid.distance(Point(42,59))>490 or not survey.contains(poly.buffer(.5)):
                continue
            hull=orient_polygons(poly.convex_hull.simplify(.46),exterior_cw=True)
            if hull.geom_type!='Polygon':continue
            try:levels=int(t.get('building:levels',''))
            except ValueError:levels=0
            rise=max(2.6,min(17.5,levels*3.1)) if levels>0 else 3.2 if t.get('building') in ('garage','shed','roof') else 5.8
            distance=poly.centroid.distance(Point(42,59))
            buildings.append((distance,str(way.get('id')),[[round(x,2),round(z,2)]for x,z in hull.exterior.coords[:-1]],rise))
        else:
            cat.append(poly)
    grids=[]
    for x0,z0,x1,z1 in BOXES:
        layers=[union_all(g) for g in (forests,parks,town,roads,waters)]
        grid=[]
        for z in range(z0,z1+1,8):
            grid.extend(round(height(x,z)*100)for x in range(x0,x1+1,8))
        xx,zz=np.meshgrid(np.arange(x0+4,x1,8),np.arange(z0+4,z1,8))
        col=np.zeros_like(xx,dtype='uint8')
        for i,union in enumerate(layers,1):
            col[contains_xy(union,xx,zz)]=i
        grids.append([x0,z0,x1,z1,grid,col.ravel().tolist()])
    result=[grids,sorted(buildings)[:164]]
    # These are uncopied contour samples, source IDs, and broad land-cover
    # codes. No original TIFF/OSM attributes or photograph enters the game.
    DERIVED.write_bytes(gzip.compress(json.dumps(result,separators=(',',':')).encode(),mtime=0))

def generate():
    grids,houses=json.loads(gzip.decompress(DERIVED.read_bytes()))
    with (RES/'TowerVista.bytes').open('wb') as f:
        def write(p,*data):f.write(pack('<'+p,*data))
        write('4sB',b'ZTV1',len(grids))
        for x0,z0,x1,z1,h,mat in grids:
            write('4h',x0,z0,x1,z1)
            write('%dh'%len(h),*h)
            f.write(bytes(mat))
        write('H',len(houses))
        for _,id,pts,h in houses:
            write('BHB',len(pts),round(h*100),int(id)%3)
            for x,z in pts:write('ff',x,z)

if __name__=='__main__':
    p=argparse.ArgumentParser()
    p.add_argument('--source',type=Path)
    folder=p.parse_args().source
    if folder:sample(folder)
    generate()
