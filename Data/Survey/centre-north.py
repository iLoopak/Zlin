"""Bound the existing Vodní/Bartošova and Sad Svobody survey, no rebake."""
import argparse
import hashlib
import json
from pathlib import Path
from runpy import run_path
import struct
import math
import numpy as np
import shapely as s
from shapely import box,LineString,Polygon,Point
from north import RES
from slope import read,SLOPE,TRACKS,bridge_x,RIVER

HERE=Path(__file__).parent
OUT=RES/'CentreNorthWedge.bytes'
DIGESTS={'Centre':'53867dc69fbeca2423a023c58a34aa1022ef8e8adf3b7012ac6d98e2909a473d',
         'Slope':'5fafa07410b6dec5b30b4ed6dc344f34021df814f04afa51149e657a516ccba5'}
FOOT_ZONE=box(431,321,550,361)

def geometry():
    t=run_path(str(HERE/'check-north.py'))['Tile']
    for k,d in DIGESTS.items():
        assert hashlib.sha256((RES/(k+'.bytes')).read_bytes()).hexdigest()==d, 'recheck on updated terrain'
    data={name:t(name)for name in DIGESTS}
    way={int(i):v for i,v in json.loads((HERE/'centre-north-source.json').read_text())['ways'].items()}
    def chain(i,start=None,end=None,foot=False):
        w=way[i];q=w['tags'];ids=[n for n,_ in w['nodes']]
        assert not any(q.get(k) in ('no','private','permit')for k in ('access','foot'if foot else 'vehicle','foot'if foot else 'motor_vehicle'))
        assert q.get('layer','0')=='0' and q.get('bridge','no')=='no'
        assert q['highway']==('footway' if foot else 'residential')
        if not foot:assert q.get('oneway')=='yes' if i==988825057 else q.get('oneway')in (None,'no')
        a=ids.index(start) if start else 0;b=ids.index(end) if end else len(ids)-1
        assert a<=b
        return w['nodes'][a:b+1]
    def concatenate(*ways):
        p=ways[0].copy()
        for q in ways[1:]:
            assert p[-1][0]==q[0][0];p.extend(q[1:])
        return [xy for _,xy in p]
    drive=concatenate(chain(25773565,'446055513'),chain(988825058),chain(1101461903),
                      chain(988825057,'9139530994','808120115'),chain(38196814))
    walk=concatenate(chain(1234971255,foot=True),chain(37976991,foot=True))
    # The north park return is a second existing public path. No new lane
    # or entrance is implied behind the first real Bartošova crossing.
    fork=[p for _,p in reversed(chain(65655734,'388276978',foot=True))]
    assert fork[0]==walk[2] and fork[-1] in drive
    park=Polygon([p for _,p in way[33891035]['nodes']]).buffer(0)
    assert way[33891035]['tags']['leisure']=='park' and not way[33891035]['tags'].get('access')
    lo,hi=np.array((415,309,557,365)).reshape(2,2)
    layers=[]
    for m in range(4):
        surfaces=[]
        for t in data.values():
            tris=t.layers[m]; hit=((tris.min(axis=1)<=hi)&(tris.max(axis=1)>=lo)).all(axis=1)
            surfaces.append(s.union_all(s.polygons(tris[hit])))
        layers.append(s.union_all(surfaces))
    road,pave,parking,grass=layers
    axis=LineString(drive)
    # Do not open a vehicle corridor. This is only surveyed public asphalt
    # next to the park, for a bounded pedestrian envelope and atlas context.
    car=axis.buffer(2.44,quad_segs=5).intersection(road).intersection(FOOT_ZONE)
    assert car.geom_type=='Polygon' and car.is_valid and not car.interiors
    assert axis.intersection(box(435,328,550,361)).buffer(2.17).difference(car).area<.01
    park_plot=s.union_all([park.intersection(grass),LineString(walk).buffer(1.46,quad_segs=4).intersection(pave),
                           LineString(fork).buffer(1.46,quad_segs=4).intersection(pave.union(road))])
    foot=park_plot.union(car).intersection(FOOT_ZONE).difference(parking)
    foot=s.union_all([g for g in s.get_parts(foot) if g.area>1e-4])
    assert foot.is_valid
    # Limit patch to connected pieces already accessible across a physical
    # mouth. The layers inside the park are real, but not every island is
    # a travel path. Keep connected islands of lawn with the proven gate.
    pieces=[g for g in s.get_parts(foot) if g.intersection(box(431,321,550,327.5)).area>.08
               and g.intersection(box(431,328,550,361)).area>.08]
    foot=s.union_all(pieces)
    assert not foot.is_empty and all(g.is_valid for g in pieces)
    assert foot.intersection(car).area>car.area-.001
    wa=LineString(walk);new_walk=wa.intersection(box(431,327.8,550,361))
    assert new_walk.buffer(.36).difference(foot).area<.01
    region=s.union_all([g.buffer(1)for g in pieces]).intersection(FOOT_ZONE)
    _,old,_=read(SLOPE);rails=s.union_all([LineString(old[i][1])for i in TRACKS]);river=Polygon(old[RIVER][1]).buffer(0)
    deck=LineString([(bridge_x(z),z)for z in (330,544)]).buffer(10.15)
    lots=s.union_all([p for tile in data.values()for ps in tile.parcels.values()for p in ps])
    assert foot.distance(rails)>60 and foot.distance(deck)>30 and foot.distance(river)>75
    assert foot.distance(lots)>=.2,(foot.distance(lots),len(pieces))
    assert car.distance(lots)>4.3 and car.distance(rails)>63
    c,b=data['Centre'],data['Slope']; assert np.array_equal(c.terrain[-1,:84],b.terrain[0,120:])
    for n,line,r in [('Road Vodní → Bartošova',axis,2.),('Park path (both ways)',wa,.36),('Bartošova crossing',LineString(fork),.33)]:
        assert line.buffer(r).difference(road if r>=1 else pave.union(road)).area<.01,n
        count=math.ceil(line.length/.25);ps=[line.interpolate(i/count,normalized=True).coords[0]for i in range(count+1)]
        level=[data['Centre' if p[1]<348 else 'Slope'].height(p) for p in ps]
        slope=max(abs(np.diff(level)))*count/line.length; assert slope<.16,(n,slope)
        print(f'{n}: {line.length:.2f}m, {count+1} terrain probes, max longitudinal slope {100*slope:.2f}%')
    print(f'Total new foot area {foot.intersection(box(431,328,550,361)).area:.2f}m²; documented roadway envelope (cars remain locked) {car.intersection(box(431,328,550,361)).area:.2f}m². No grades rewritten.')
    return foot,car,region,layers,drive,walk,fork

def asset(foot,unused_road,region,layers):
    x,z,w,h=431,321,238,80
    xs,zs=np.meshgrid(x+.25+.5*np.arange(w),z+.25+.5*np.arange(h))
    allowed=s.contains_xy(region,xs,zs)
    patch=np.zeros((h,w),np.uint8)
    for poly,kind in zip(layers,(137,54,56,27)):
        patch[allowed&s.contains_xy(poly,xs,zs)]=kind
    border=s.contains_xy(foot.boundary.buffer(.35),xs,zs)&allowed&(patch==27)
    patch[border]=213
    buf=bytearray(struct.pack('<4s4i', b'ZCN1',x,z,w,h))
    rings=[r for p in s.get_parts(foot) for r in (p.exterior,*p.interiors)]
    assert 1<=len(rings)<=8 and sum(len(r.coords)-1 for r in rings)<256
    buf.extend(struct.pack('<i',len(rings)))
    for r in rings:
        xy=list(r.coords)[:-1];buf.extend(struct.pack('<i',len(xy)))
        for p in xy:buf.extend(struct.pack('<2f',*p))
    buf.extend(patch.tobytes())
    return buf

if __name__=='__main__':
    cli=argparse.ArgumentParser();cli.add_argument('--check',action='store_true');flags=cli.parse_args()
    ground=geometry();data=asset(*ground[:4]);print(len(data),'bytes; no geometry changed')
    if flags.check: assert OUT.read_bytes()==data
    else: OUT.write_bytes(data)
