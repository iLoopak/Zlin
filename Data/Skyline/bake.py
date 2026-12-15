"""Bake the bounded Jižní Svahy scenic layer, not a playable map tile."""
import argparse
import gzip
import json
import math
import struct
import sys
from pathlib import Path

import numpy as np
from PIL import Image

HERE = Path(__file__).resolve().parent
SURVEY = HERE.parent / 'Survey'
RES = HERE.parents[1] / 'District' / 'Assets' / 'Resources'
sys.path.insert(0, str(SURVEY))
from osm import gps, ways  # shared pinned OSM and local projection

X, Z, DX = -1120, -1248, 32
W, H = 85, 77
CHUNK = 14
HEADER = struct.Struct('<4s5hH')
ROOF = struct.Struct('<hhHHhHHB')


def ground_tile(name):
    """Use exactly the height grids currently present in the authored game."""
    with (RES / (name + '.bytes')).open('rb') as f:
        if name == 'Site':
            x, z, e, n = -144, -176, 368, 180
        else:
            magic, x, z, e, n = struct.unpack('<4s4i', f.read(20))
            assert magic == b'ZL01'
        w, h = (e-x)//4+1, (n-z)//4+1
        return x, z, np.frombuffer(f.read(w*h*4), '<f4').reshape(h, w)


def relief(tiff, xx, zz):
    im = Image.open(tiff)
    im.load()
    # Read the actual returned grid (ArcGIS can grow bbox to match aspect).
    _, _, _, x0, z1, _ = im.tag_v2[33922]
    dx, dz, _ = im.tag_v2[33550]
    lon, lat = gps(xx, zz)
    west = 6378137 * np.deg2rad(lon)
    north = 6378137 * np.arcsinh(np.tan(np.deg2rad(lat)))
    ix, iz = (west-x0)/dx-.5, (z1-north)/dz-.5
    i, j = np.floor(ix).astype(int), np.floor(iz).astype(int)
    a, b = ix-i, iz-j
    raw = np.asarray(im, dtype=float)
    assert i.min() >= 0 and j.min() >= 0 and i.max()+1 < raw.shape[1] and j.max()+1 < raw.shape[0]
    h = (1-b)*(raw[j,i]*(1-a)+raw[j,i+1]*a)+b*(raw[j+1,i]*(1-a)+raw[j+1,i+1]*a) - 227
    assert np.isfinite(h).all() and -30 < h.min() < 15 and 90 < h.max() < 260
    # Only anchor context samples at valid authored lattice nodes. Never
    # extend Grade()'s clamp, the old roadway, or its collision to new land.
    for name in ['Site', 'North', 'Centre', 'Slope', 'Slunecna', 'SlunecnaRunout', 'OkruzniVista']:
        x, z, grid = ground_tile(name)
        p, q = (xx-x)//4, (zz-z)//4
        m = (p >= 0) & (q >= 0) & (p < grid.shape[1]) & (q < grid.shape[0])
        h[m] = grid[q[m],p[m]]
    return h


def tiles():
    footprints = {}
    for _, i, coords, height in json.loads(gzip.decompress((SURVEY/'tower-vista.json.gz').read_bytes()))[1]:
        footprints[int(i)] = coords, None, height
    for i, (coords,tags) in ways.items():
        if not tags.get('building') or tags['building'] in ('roof','shed','garage'):
            continue
        try:
            rise = min(19, max(3.2, float(tags.get('building:levels','2'))*3.1))
        except ValueError:
            rise = 6.2
        footprints[i] = coords, None, rise
    for name in ['north', 'centre', 'svah', 'slunecna']:
        _, source, _ = json.loads(gzip.decompress((SURVEY/(name+'.json.gz')).read_bytes()))
        for i, val in source.items():
            kind, coords, *top = val
            if kind == 'building':
                elevation = top[0] - 227 if top and isinstance(top[0], (float, int)) and top[0] > 170 else None
                footprints[int(i)] = coords, elevation, footprints.get(int(i), (None,None,6.6))[2]
    return footprints


def sky_sample(arr,x,z):
    i,j = (x-X)/DX,(z-Z)/DX
    a,b = min(int(i),W-2),min(int(j),H-2)
    u,v = i-a,j-b
    h = arr[b:b+2,a:a+2]
    if u+v <= 1:
        return h[0,0]*(1-u-v)+h[0,1]*u+h[1,0]*v
    return h[1,1]*(u+v-1)+h[0,1]*(1-v)+h[1,0]*(1-u)


def massing(xx, zz, height):
    from shapely import contains_xy, union_all
    from shapely.geometry import Polygon
    close = []
    woods = []
    for coords, tags in ways.values():
        if (tags.get('natural') == 'wood' or tags.get('landuse') in ('forest', 'orchard')) and len(coords)>=4:
            woods.append(Polygon(coords).buffer(0))
    tree = contains_xy(union_all(woods), xx, zz) if woods else np.zeros(xx.shape)
    urban = np.zeros_like(height)
    for i,(coords,y,rise) in tiles().items():
        if len(coords)<4:
            continue
        parcel = Polygon(coords).buffer(0)
        if parcel.is_empty or parcel.area < 24:
            continue
        hull = parcel.minimum_rotated_rectangle
        if hull.geom_type!='Polygon':
            continue
        cx, cz = hull.centroid.coords[0]
        if not (-940 <= cx <= 1380 and -1000 <= cz <= 655):
            continue
        urban += min(2,parcel.area/120)*np.exp(-((xx-cx)**2+(zz-cz)**2)/4500)
        p=np.array(hull.exterior.coords[:4])
        e=np.roll(p,-1,axis=0)-p
        lengths=np.linalg.norm(e,axis=1)
        j=int(np.argmax(lengths))
        long,deep = lengths[j],lengths[(j+1)%4]
        if not (4<=long<=142 and 3.2<=deep<=60):
            continue
        angle=math.degrees(math.atan2(e[j,1],e[j,0]))
        angle=(angle+90)%180-90
        surface=sky_sample(height,cx,cz)
        if y is not None and 3.5 <= y-surface <= 26:
            rise=y-surface
        var=((i*2246822519) & 0xFFFF)/65535
        rise=max(3.2,min(22.5,rise))*(.97+.06*var)
        pitched=0 if long>=28 or deep>=17 or var<.21 else min(3.8,deep*(.16+.16*var))
        eave=max(3.0,rise-pitched*.75)
        # World-grounded rectangles, not architectural models. Packing in
        # decimetres and rounding angle deliberately loses parcel detail.
        record=(round(cx*10),round(cz*10),round(long*9.6),round(deep*9.5),round(angle*10),
                round(eave*10),round(pitched*10),((i*2654435761)>>11)%6)
        close.append((math.sqrt(parcel.area)*(.72+.56*var), i, record))
    occupancy={}
    roofs=[]
    for _, i, record in sorted(close, reverse=True):
        x,z,*_ = record
        group=x//640,z//640
        count=occupancy.get(group,0)
        if count >= 5:
            continue
        occupancy[group]=count+1
        roofs.append(record)
        if len(roofs)>=280:
            break

    def blend(rgb, to, w):
        return rgb*(1-w[:,:,None]) + np.array(to)*w[:,:,None]
    # Broad, continuous complementary layers, not a generated bitmap or
    # small noisy triangles. Dry fields and woods have different saturation.
    h = np.clip((height+4)/118,0,1)
    g = np.broadcast_to(np.array([132,144,104]),(*height.shape,3))
    ground = blend(g,[87,111,85],h**.87)
    gy,gx = np.gradient(height,DX)
    forest = np.clip(np.hypot(gx,gy)*.86 + tree*.46,0,.81)
    ground = blend(ground,[75,101,78],forest)
    ground = blend(ground,[143,136,119],np.clip(urban/4,0,.68))
    return np.round(ground).astype(np.uint8), sorted(roofs)


def bake(tiff, out):
    xx,zz = np.meshgrid(X+np.arange(W)*DX,Z+np.arange(H)*DX)
    height = relief(tiff,xx,zz)
    shade,roofs = massing(xx,zz,height)
    y = np.round(height*100).astype('<i2')
    assert len(roofs) > 160
    blob = bytearray(HEADER.pack(b'ZSK1', X, Z, DX, W, H, len(roofs)))
    for a,c in zip(y.flat,shade.reshape(-1,3)):
        blob.extend(struct.pack('<h3B', int(a), *c))
    for r in roofs:
        blob.extend(ROOF.pack(*r))
    out.write_bytes(blob)
    print(f'{len(blob)} bytes; {W}×{H} ground samples; {len(roofs)} distinct coarse roof masses')


if __name__ == '__main__':
    args=argparse.ArgumentParser()
    args.add_argument('tiff',type=Path)
    args.add_argument('--out',type=Path,default=RES/'SlunecnaSkyline.bytes')
    options=args.parse_args()
    bake(options.tiff,options.out)
