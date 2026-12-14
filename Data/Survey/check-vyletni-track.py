"""Check the archived Výletní tie against the shipped 3D terrain, not the atlas alone."""
import argparse
import math
from pathlib import Path
import re
from runpy import run_path
from xml.etree import ElementTree as ET

import numpy as np
import shapely as sh
from shapely import LineString, Point, Polygon

from slope import SLOPE, read
from north import RES

Tile = run_path(str(Path(__file__).with_name('check-north.py')))['Tile']
SOURCE = Path(__file__).resolve().parents[2] / 'District/Assets/Scripts/VyletniTrack.cs'


def layers(tile, lo, hi):
    groups = [tri[((tri.min(axis=1) <= hi) & (tri.max(axis=1) >= lo)).all(axis=1)] for tri in tile.layers]
    return [sh.union_all(sh.polygons(g)) for g in groups]


def route_source(osm):
    _, ways, _ = read(SLOPE)
    code = SOURCE.read_text()
    nodes = re.findall(r'Track(?:Mouth|PathEnd)=new\(([\d.]+)f,([\d.]+)f\)', code)
    a, b = np.array(nodes, dtype=float)
    assert np.array_equal([a, b], ways[55971411][1][:2])
    assert ways[55971411][0] == 'track' and ways[55971387][0] == 'footway'
    assert a.tolist() in ways[33886571][1] and np.array_equal(b, ways[55971387][1][0])
    if osm:
        raw = {int(w.attrib['id']): w for w in ET.parse(osm).findall('way')}
        def refs(i):
            return [int(n.attrib['ref']) for n in raw[i].findall('nd')]
        def tags(i):
            return {n.attrib['k']: n.attrib['v'] for n in raw[i].findall('tag')}
        assert refs(55971411)[:2] == [702552432, 702552433]
        assert 702552432 in refs(33886571) and refs(55971387)[0] == 702552433
        assert tags(55971411) == {'highway': 'track', 'tracktype': 'grade3'}
        assert tags(33886571).get('surface') == 'asphalt' and 'surface' not in tags(55971387)
    radii = [float(re.search(r'Track'+p+r'Half=([\d.]+)f', code)[1]) for p in ('Mouth', 'Middle', 'Path')]
    axis = b-a
    side = np.array([axis[1], -axis[0]]) / math.hypot(*axis)
    left, right = zip(*[(p-r*side, p+r*side) for p,r in zip((a, (a+b)/2, b), radii)])
    return a, b, Polygon(list(left)+list(reversed(right)))


def stage(res=RES, osm=None):
    a, b, track = route_source(osm)
    assert track.is_valid and not track.exterior.is_ccw
    tile = Tile('Slope', res)
    road, paving, parking, grass = layers(tile, [225,564], [249,591])
    soil = grass.intersection(track)
    assert soil.geom_type == 'Polygon' and soil.is_valid and round(soil.area, 3) == 17.591
    assert soil.intersection(road.union(paving).union(parking)).area < 1e-6
    assert soil.distance(parking) > 10, 'paint got into real parking'
    assert soil.boundary.intersection(road.buffer(.0003)).length > 2.0
    assert soil.boundary.intersection(paving.buffer(.0003)).length > 1.8
    center = LineString([a,b]); surfaces = road.union(paving).union(soil)
    assert center.difference(surfaces.buffer(.0003)).length < .0003
    assert abs(center.intersection(soil).length-8.822)<.001
    assert tile.surface(a) == 137 and tile.surface(b) == 54, 'stock map still has distinct road and path'
    curb = sh.union_all(sh.linestrings(tile.curbs)).intersection(track)
    assert 1.98 < curb.length < 2.05, 'same existing uncut curb passes the strip'
    assert min(soil.distance(p) for ring in tile.parcels.values() for p in ring)>64
    tree_clear=min(soil.distance(Point(*p)) for p in tile.trees)
    assert tree_clear>12, tree_clear
    print(f'PASS: {center.length:.3f}m surveyed first segment; {soil.area:.4f}m² grass-only dressing; '
          f'{curb.length:.3f}m curb kept; ground touches both unchanged surfaces.')
    return tile,soil


def read_mesh(name):
    dtype=np.dtype([('kind','<i4'),('tris',[('xyz','<f4',(3,)),('ink','<i4')],(3,))])
    mesh=np.fromfile(name,dtype=dtype)
    assert len(mesh)>100
    return mesh


def emitted(tile, soil, before, after):
    old,new=map(read_mesh,(before,after))
    assert not (old['kind']==26).any()
    mats=(1,3)
    assert np.array_equal(old[np.isin(old['kind'],mats)],new[np.isin(new['kind'],mats)])
    xyz=new['tris']['xyz']
    ground=xyz[:, :, [0,2]].astype(float)
    planes=xyz[:, :, 1]
    expect=np.array([tile.height(point) for point in ground.reshape(-1,2)]).reshape(planes.shape)+.1
    assert abs(planes-expect).max()<.00006
    def area_group(m,kind):
        polys=sh.polygons(m['tris']['xyz'][m['kind']==kind][:,:,[0,2]].astype(float))
        assert sh.is_valid(polys).all(), 'degenerate figure emitted'
        return polys,sh.union_all(polys)
    g1,g2=area_group(old,9)[1],area_group(new,9)[1]
    dirt,joined=area_group(new,26)
    assert len(dirt)==26
    assert joined.symmetric_difference(soil).area<.0015
    assert g2.intersection(joined).area<.0004
    assert g1.symmetric_difference(g2.union(joined)).area<.0015
    assert abs(sh.area(dirt).sum()-joined.area)<.00015
    print(f'PASS: {len(dirt)} emitted soil triangles on stock DMR plane; road/paving vertices and colors byte-equal; '
          f'{g1.symmetric_difference(g2.union(joined)).area:.6f} m² maximum changed coverage.')


if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--resources',type=Path,default=RES)
    parser.add_argument('--raw-osm',type=Path,help='optional archived svah.osm, with original node identities and tags')
    parser.add_argument('--emitted-mesh',type=Path,nargs=2,metavar=('BASE_TRIANGLES','DRESSED_TRIANGLES'))
    args=parser.parse_args()
    tile,soil=stage(args.resources,args.raw_osm)
    if args.emitted_mesh:emitted(tile,soil,*args.emitted_mesh)
