"""Cook the measured second neighbour; no changes to any original survey package."""
from argparse import ArgumentParser
from pathlib import Path
import struct
import numpy as np
from PIL import Image
from shapely import contains_xy, get_parts, orient_polygons, union_all
from slunecna import (RES, Existing, SRC as S1SRC, SOURCE as S1WEST, unpack,
                     OLD, PLAY as S1, APRON as S1VISTA, Point, LineString, box, Polygon,
                     prepare, read, bake, raster, triangles, layers_for, city_buildings)
from centre import write
from north import ET, tags, gps, xy, Transformer

HERE=Path(__file__).resolve().parent
SURVEY=HERE/'okruzni-survey.json.gz'
FULL=box(808,864,1072,1168)
VISTA=FULL.difference(S1VISTA)
WEST=Existing
S2=box(774,884,900,1082)
MASK=(772,882,902,1092)
CHURCH=46350322
PITCH=58902150
WALL=175260396
RESTORE=(CHURCH, 55976051, 55976030, 55976045, 55976053)
ORNAMENTS=('street_lamp','waste_basket','bicycle_parking')
# Public approach from the already modelled south-side path. The north path
# remains its own continuous route. No tagged crossing was found here.
COURT=(65655729,175260384,175260386)
NORTH_WALK=(65655679,)
MAIN=180091722
ORIGIN=(1966150,6315120)
MAX_BOUNDS=(610,740)

def source(folder):
    assert set(p.name for p in folder.iterdir()) >= {'svah.osm','dmr5g.tif','dmp1g.tif'}
    # Reuse the normal geometry/width preparation. Inputs are local aliases
    # rather than downloaded again: raw map + raw TIFFs never enter Git.
    from shutil import copyfile
    from tempfile import TemporaryDirectory
    with TemporaryDirectory() as tmp:
        tmp=Path(tmp)
        for manual,standard in [('svah.osm','svah.osm'),('dmr5g.tif','svah-dmr5g.tif'),
                                ('dmp1g.tif','svah-dmp.tif')]:
            copyfile(folder/manual,tmp/standard)
        prepare(tmp,'svah',ORIGIN,SURVEY,FULL)
    heights,ways,pts=read(SURVEY)
    osm=ET.parse(folder/'svah.osm')
    points={}
    ornaments={k:[] for k in ORNAMENTS}
    for node in osm.findall('node'):
        p=tuple(round(q,4) for q in xy(float(node.get('lon')),float(node.get('lat'))))
        points[node.get('id')]=p
        if not box(779,925,900,1058).contains(Point(p)):continue
        for label in ORNAMENTS:
            if label in tags(node).values():ornaments[label].append(p)
    extras={}
    for i in (PITCH,WALL):
        way=osm.find(f'way[@id="{i}"]')
        assert way is not None, i
        extras[str(i)]=[points[n.get('ref')] for n in way.findall('nd')]
    pts['extras'],pts['ornaments']=extras,ornaments
    proj=Transformer.from_crs(4326,3857,always_xy=True)
    ramps = [union_all(group).buffer(2.4) for group in layers_for(ways,FULL)]
    hard=[p.buffer(4.3) for _,_,_,p in city_buildings(ways,FULL)]+ramps
    hard.extend([Polygon(extras[str(PITCH)]).buffer(2), *(Point(p).buffer(3.4) for p in pts['tree']+pts['bench'])])
    free=VISTA.buffer(-3.9).difference(union_all(hard))
    xx,zz=np.meshgrid(np.arange(812,1072,2),np.arange(868,1168,2))
    match=contains_xy(free,xx,zz)
    x,z=xx[match],zz[match]
    px,py=proj.transform(*gps(x,z))
    ix,iy=(px-ORIGIN[0]).astype(int),(ORIGIN[1]-py).astype(int)
    ims=[Image.open(folder/(n+'.tif')) for n in ('dmr5g','dmp1g')]
    for im in ims:
        assert im.tag_v2[33922][3:5]==ORIGIN and im.tag_v2[33550][:2]==(1.,1.)
    dmr,dmp=map(np.array,ims)
    assert dmr.shape==dmp.shape==MAX_BOUNDS[::-1]
    assert (ix>=0).all() and (ix<dmr.shape[1]).all() and (iy>=0).all() and (iy<dmr.shape[0]).all()
    height=dmp[iy,ix]-dmr[iy,ix]
    crowns=[]
    for i in np.argsort(-height,kind='stable'):
        if height[i]<5.0 or len(crowns)>=74:break
        q=int(x[i]),int(z[i])
        if all((q[0]-p[0])**2+(q[1]-p[1])**2>147 for p in crowns):crowns.append(q)
    pts['canopy']=crowns
    # Derived coordinates, a smoothed grid and quantised roof bands only;
    # neither imagery nor OSM user or building owner metadata.
    write(SURVEY,[heights,ways,pts])

def area_layers(tiles,clip):
    x0,z0,x1,z1=clip.bounds
    def near(tris):
        return ((tris[:,:,0].min(axis=1)<=x1)&(tris[:,:,0].max(axis=1)>=x0)&
                (tris[:,:,1].min(axis=1)<=z1)&(tris[:,:,1].max(axis=1)>=z0))
    return [union_all([Polygon(p).intersection(clip) for tile in tiles for p in tile[3][j][near(tile[3][j])]]) for j in range(3)]

def geometry():
    relief,ways,pts=read(SURVEY)
    old,previous,_=read(S1SRC)
    west,prevWest,_=read(S1WEST)
    assert len(relief)==77 and len(relief[0])==67
    # All edges against existing tiles use their exact row/column.
    # This includes the values inside the square notch over the S1 apron.
    for j in range(len(relief)):
        z=864+j*4
        relief[j][0]=west[(z-780)//4][-1]
        if 912<=z<=1112:
            for i,h in enumerate(old[(z-912)//4]):relief[j][i]=h
    primary={**ways,**prevWest,**previous}
    limits=FULL.union(WEST)
    buildings=city_buildings(primary,VISTA,RESTORE)
    shapes=city_buildings(primary,limits,skip=tuple(i for i,w in primary.items() if w[0]=='building' and i not in RESTORE))
    assert {q[0]for q in shapes}==set(RESTORE) and len(shapes)==len(RESTORE)
    layers=[union_all(group).simplify(.056) for group in layers_for(primary,VISTA)]
    curbs=layers[0].boundary.intersection(VISTA).difference(VISTA.boundary.buffer(.019))
    def separate(k):
        return [p for p in pts[k] if VISTA.buffer(-.19).contains(Point(p))]
    bake('OkruzniVista',VISTA,relief,buildings,layers,curbs,separate('tree')+pts['canopy'],separate('bench'),
         Image.new('L',(0,0)),(808,864))
    tiles=[unpack(n) for n in ('Slope','Slunecna','SlunecnaRunout','OkruzniVista')]
    x0,z0,x1,z1=MASK
    clip=box(*MASK)
    bounds=OLD.union(S1).union(S2)
    plotSources=[b for tile in tiles for b in tile[2] if b[0] not in RESTORE and b[-1].intersects(clip)]
    W,H=(x1-x0)*2,(z1-z0)*2
    chart=raster(bounds,area_layers(tiles,clip),plotSources+shapes,(x0,z0),(W,H))
    with (RES/'OkruzniPlay.bytes').open('wb') as f:
        def pack(fmt,*args):f.write(struct.pack('<'+fmt,*args))
        def points(seq):
            ps=list(seq);pack('i',len(ps))
            for x,z in ps:pack('2f',x,z)
        pack('4s4i',b'ZO01',x0,z0,W,H)
        f.write(chart.tobytes())
        pack('i',len(shapes))
        for i,roof,storeys,g in sorted(shapes):
            pack('ifi',i,roof-227.,storeys)
            points(g.exterior.coords[:-1]);points(triangles(g))
        # Mapped sports pitch, retaining wall, street lamps, baskets and racks.
        points(orient_polygons(Polygon(pts['extras'][str(PITCH)]),exterior_cw=True).exterior.coords[:-1])
        points(pts['extras'][str(WALL)])
        for k in ORNAMENTS:points(sorted(pts['ornaments'][k]))
        # Transit follows the exact road curve and holds its old lane offset.
        axis=[tuple(p) for p in primary[MAIN][1] if 746<=p[0]<=1051]
        assert len(axis)==13 and axis[0][0]<748 and axis[-1][1]<1160
        points(axis)
    return primary,pts,tiles

if __name__=='__main__':
    ap=ArgumentParser()
    ap.add_argument('--source',type=Path,help='folder with svah.osm, dmr5g.tif and dmp1g.tif')
    args=ap.parse_args()
    if args.source:source(args.source)
    geometry()
