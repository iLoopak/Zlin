"""Playable first neighbour past Slunečná. No changes to the old Slope grid or meshes."""
from argparse import ArgumentParser
from pathlib import Path
import struct
import sys
import numpy as np
from PIL import Image
from shapely import box, Polygon, LineString, Point, orient_polygons, union_all

sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'Survey'))
from north import bake, raster, triangles, RES
from horizon import APRON as Existing, SOURCE, ORIGIN, prepare, read, city_buildings, layers_for

PLAY=box(646,904,778,1090)
OLD=box(-124,552,646,1388)
APRON=box(808,912,924,1112)
SRC=Path(__file__).with_name('slunecna-runout.json.gz')
MASK=(644,902,780,1092)
LOTS=(55976034,55976048,55976049)

def unpack(name):
    """Read the actual loaded 4 m terrain and triangulated surface categories."""
    with (RES/(name+'.bytes')).open('rb') as f:
        def read(fmt):
            s=struct.Struct('<'+fmt)
            return s.unpack(f.read(s.size))
        def points():
            count=read('i')[0]
            return np.frombuffer(f.read(count*8),dtype='<f4').reshape(-1,2).astype(float)
        sig,x0,z0,x1,z1=read('4s4i')
        assert sig==b'ZL01'
        w,h=(x1-x0)//4+1,(z1-z0)//4+1
        grade=np.frombuffer(f.read(w*h*4),dtype='<f4').reshape(h,w)
        parcels=[]
        for _ in range(read('i')[0]):
            key,top,levels=read('ifi')
            ring=points()
            points()
            parcels.append((key,top,levels,Polygon(ring)))
        layer=[points().reshape(-1,3,2) for _ in range(4)]
        curb,trees,benches=(points() for _ in range(3))
        return (x0,z0,x1,z1),grade,parcels,layer,curb,trees,benches

def draw_mask():
    # Build the minimap patch from *actual final visible polygons* instead of
    # compiling separate approximate chart paths. The old terrain itself is untouched.
    tiles=[unpack(name) for name in ('Slope','Slunecna')]
    x0,z0,x1,z1=MASK
    clip=box(*MASK)
    def near(tris):
        return ((tris[:,:,0].min(axis=1)<=x1)&(tris[:,:,0].max(axis=1)>=x0)&
                (tris[:,:,1].min(axis=1)<=z1)&(tris[:,:,1].max(axis=1)>=z0))
    surfaces=[union_all([Polygon(p).intersection(clip) for tile in tiles for p in tile[3][j][near(tile[3][j])]]) for j in range(3)]
    houses=[entry for tile in tiles for entry in tile[2] if entry[0] not in (1220000556,1220000557) and entry[-1].intersects(clip)]
    area=OLD.union(PLAY)
    W,H=(x1-x0)*2,(z1-z0)*2
    semantics=raster(area,surfaces,houses,(x0,z0),(W,H))
    # Exactly one new mask, plus a two metre old buffer to replace the old
    # chart border. The existing camera/level tests see the original asset.
    with (RES/'SlunecnaPlay.bytes').open('wb') as f:
        f.write(struct.pack('<4s4i',b'ZP02',x0,z0,W,H));f.write(semantics.tobytes())
        f.write(struct.pack('<i',len(LOTS)))
        for key in LOTS:
            parts=[q for q in houses if q[0]==key]
            # Homes 34 and 48 are bisected by x=668 in the old sources.
            # Weld only these selected complete footprints, leave others alone.
            union=union_all([q[3] for q in parts])
            ring=orient_polygons(union.simplify(.022,preserve_topology=True),exterior_cw=True)
            assert ring.geom_type=='Polygon' and union.hausdorff_distance(ring)<.028
            f.write(struct.pack('<ifi',*parts[0][:3]))
            for ps in (list(ring.exterior.coords)[:-1],list(triangles(ring))):
                f.write(struct.pack('<i',len(ps)))
                f.writelines(struct.pack('<2f',x,z) for x,z in ps)
    return surfaces


def runout():
    # Only off-map scenery for far cues and the trolleybus run-out. Build
    # common subgrade and get roof alias heights from the same existing seam.
    relief,ways,pts=read(SRC)
    old,previous,_=read(SOURCE)
    for j,row in enumerate(relief):
        row[0]=old[j+(912-780)//4][-1]
    ways={**ways,**previous}
    buildings=city_buildings(ways,APRON)
    layers=[union_all(group).simplify(.056) for group in layers_for(ways,APRON)]
    edges=layers[0].boundary.intersection(APRON)
    # Do not draw an artificial curb on a tile rectangle.
    edges=edges.difference(LineString([(808,912),(808,1112)]).buffer(.015))
    trees=[p for p in pts['tree'] if APRON.buffer(-.18).contains(Point(p))]
    benches=[p for p in pts['bench'] if APRON.buffer(-.18).contains(Point(p))]
    bake('SlunecnaRunout',APRON,relief,buildings,layers,edges,trees,benches,
         Image.new('L',(0,0)),(808,912))

if __name__=='__main__':
    p=ArgumentParser()
    p.add_argument('--source',type=Path,help='folder with svah.osm, svah-dmr5g.tif and svah-dmp.tif')
    args=p.parse_args()
    if args.source:prepare(args.source,'svah',ORIGIN,SRC,APRON)
    runout();draw_mask()
