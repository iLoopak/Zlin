"""Reveal a bounded existing Čepkov riverbank block, never rebake the survey.

Uses the archived OSM way sample and the exact existing ČÚZK ground resource.
Run from any directory: python Data/Survey/cepkov-river.py [--check]
"""
import argparse
import hashlib
import json
import math
from pathlib import Path
from runpy import run_path
import struct
import numpy as np
import shapely as s
from shapely import LineString, Point, Polygon, box
from north import RES
from slope import read, SLOPE, RIVER, TRACKS, bridge_x

HERE=Path(__file__).parent
BASE_HASH='5fafa07410b6dec5b30b4ed6dc344f34021df814f04afa51149e657a516ccba5'
SRC=HERE/'cepkov-river-survey.json'
OUT=RES/'CepkovRiverBank.bytes'

def geometry():
    way={int(i):v for i,v in json.loads(SRC.read_text())['ways'].items()}
    pack=RES/'Slope.bytes'
    assert hashlib.sha256(pack.read_bytes()).hexdigest()==BASE_HASH,'recheck the bank against the updated ground'
    tile=run_path(str(HERE/'check-north.py'))['Tile']('Slope')
    _,old,_=read(SLOPE)
    def coords(i,section):
        data=way[i];t=data['tags']
        assert data['xy']==old[i][1] and t.get('foot')!='no' and t.get('access') not in ('no','private')
        assert t.get('bridge')!='yes' and t.get('layer','0')=='0'
        return data['xy'][section]
    assert way[882236608]['tags']['foot']=='designated'
    west=coords(882236608,slice(0,6))
    east=coords(55971387,slice(1,4))
    link=coords(1299077828,slice(None))
    street=coords(33886571,slice(6,12))
    assert link[0]==west[0] and link[-1]==east[-1] and link[1] in street
    # The north side of the pocket is solely an overlap into the existing
    # open hill. The straight closing edge is never drawn as a new way.
    route=[west,east,link]
    pocket=Polygon(west+east+link[-2:0:-1])
    assert pocket.is_valid and not pocket.is_empty
    hull=pocket.buffer(2.4,quad_segs=3)
    layers=[]
    lo,hi=np.array(hull.bounds).reshape(2,2)
    for tri in tile.layers:
        hit=((tri.min(axis=1)<=hi)&(tri.max(axis=1)>=lo)).all(axis=1)
        layers.append(s.union_all(s.polygons(tri[hit])))
    # Playable land covers actual public routes and mapped park/verges, not
    # the parking lot or unnamed gaps. The rest of the small atlas frame
    # is only geographical context, with the original no-drive boundary.
    parks=s.union_all([Polygon(way[i]['xy']).buffer(0) for i in (58907112,769050559,771084116)])
    roads=LineString(street).buffer(2.6,quad_segs=4).intersection(layers[0])
    sidewalks=s.union_all([LineString(a).buffer(1.48,quad_segs=4)for a in route])
    shape=hull.intersection(s.union_all([parks.intersection(layers[3]),roads,sidewalks])).difference(layers[2])
    assert shape.is_valid and shape.geom_type=='Polygon' and not shape.is_empty
    assert shape.bounds[1]>500 and shape.bounds[2]<365 and shape.bounds[3]<564
    new=shape.intersection(box(200,490,370,552));lo,hi=new.bounds[:2],new.bounds[2:]
    river=Polygon(old[RIVER][1]).buffer(0)
    rail=s.union_all([LineString(old[i][1])for i in TRACKS])
    deck=LineString([(bridge_x(z),z)for z in (330,544)]).buffer(10.15)
    lots=s.union_all([p for parcels in tile.parcels.values()for p in parcels])
    assert river.distance(new)>7.5 and rail.distance(new)>78 and deck.distance(new)>5.3
    assert lots.distance(new)>35 and shape.intersection(layers[2]).area<.01,(lots.distance(new),shape.intersection(layers[2]).area)
    for name,p in [('riverside',west),('old hill approach',east),('connection',link)]:
        axis=LineString(p)
        assert axis.buffer(.36).difference(shape).area<.001, name
        assert axis.buffer(.36).difference(layers[0].union(layers[1])).area<.01, name
        count=math.ceil(axis.length/.25)
        pts=[axis.interpolate(i/count,normalized=True).coords[0]for i in range(count+1)]
        h=[tile.height(p)for p in pts]
        slope=max(abs(np.diff(h)))*count/axis.length
        assert slope<.18,(name,slope)
        print(f'{name}: {axis.length:.2f}m, {count+1} physical grade samples, max longitudinal slope {100*slope:.2f}%')
    print(f'{new.area:.2f} m² new foot-only ground; water/rail/deck/parcel clearances ' +
          ', '.join(f'{new.distance(q):.2f}m' for q in (river,rail,deck,lots)))
    return tile,shape,hull,layers,route,river,deck

def block(tile,shape,hull,layers):
    # Atlas writes are an overlay on the old blank cells only, derived
    # from the same existing triangle classes. Keep the 0.5m plan grid.
    x,z,x1,z1=(math.floor(v)if i<2 else math.ceil(v)for i,v in enumerate(hull.bounds))
    w,h=(x1-x)*2,(z1-z)*2
    xx,zz=np.meshgrid(x+.25+.5*np.arange(w),z+.25+.5*np.arange(h))
    safe=s.contains_xy(hull,xx,zz)
    patch=np.zeros((h,w),np.uint8)
    for g,c in zip(layers,(137,54,56,27)):
        patch[safe&s.contains_xy(g,xx,zz)]=c
    assert set(np.unique(patch))=={0,27,54,56,137}
    # Outline of the accessible envelope, not a fictional road or fence.
    outline=s.contains_xy(shape.boundary.buffer(.35),xx,zz)&safe&(patch==27)
    patch[outline]=213
    rings=[shape.exterior,*shape.interiors]
    assert 1<=len(rings)<=8 and sum(len(r.coords)-1 for r in rings)<256
    data=bytearray(struct.pack('<4s5i', b'ZCB1',x,z,w,h,len(rings)))
    for ring in rings:
        points=list(ring.coords)[:-1]
        data.extend(struct.pack('<i',len(points)))
        for p in points: data.extend(struct.pack('<2f',*p))
    data.extend(patch.tobytes())
    count=(patch!=0).sum()
    print(f'Atlas derived region X/Z {x},{z}, {w}×{h} chart cells, {count} context cells; {len(data)} bytes.')
    return data

if __name__=='__main__':
    args=argparse.ArgumentParser();args.add_argument('--check',action='store_true');flags=args.parse_args()
    t,shape,hull,layers,*_=geometry();data=block(t,shape,hull,layers)
    if flags.check: assert OUT.read_bytes()==data, 'asset differs from the checked source'
    else: OUT.write_bytes(data)
