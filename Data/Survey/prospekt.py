"""Bake a constrained visual/physical terrain insert for the east arm of the lower Gahurův prospekt."""
import argparse
import hashlib
import json
from pathlib import Path
from runpy import run_path
import struct

import numpy as np
import shapely as sh
from shapely import LineString, Polygon, box
from centre import CENTRE, read
from north import RES

Tile = run_path(str(Path(__file__).with_name('check-north.py')))['Tile']
PROFILE = Path(__file__).with_name('prospekt-profile.json')


def geometry(resources):
    p = json.loads(PROFILE.read_text())
    _, ways, _ = read(CENTRE)
    a, b = np.array([p['hub'], p['east']]); axis = b-a
    length = np.linalg.norm(axis); forward = axis / length
    right = np.array([-forward[1],forward[0]])
    basis = np.stack((forward,right),axis=1)
    tag, positions, *_ = ways[p['way']]
    assert tag == 'footway' and positions[:2] == [p['east'],p['hub']]
    assert 50.72 < length < 50.74
    ss=np.array(p['stations']);qs=np.array(p['offsets'])
    grid=np.array(p['bank_strength'])[:,None]*np.array(p['height_deltas_at_full_bank'])
    assert len(ss)==len(grid) and len(qs)==len(grid[0]) and (np.diff(ss)>0).all() and (np.diff(qs)>0).all()
    assert np.all(grid[[0,-1],:]==0) and np.all(grid[:,[0,-1]]==0)
    assert ss[0]>7 and length-ss[-1]>5
    extent=box(ss[0],qs[0],ss[-1],qs[-1]);world=Polygon(np.array(extent.exterior.coords)@basis.T+a)
    for i in p['preserved_adjacent_ways']:
        kind,coords,*_=ways[i];g=LineString(coords)
        assert world.distance(g)> (2.6 if kind=='residential' else 1.4) ,(i,world.distance(g))
    tile=Tile('Centre',resources)
    return a,b,basis,ss,qs,grid,extent,world,tile


def triangles(p, basis, a):
    for g in sh.get_parts(p):
        if g.geom_type!='Polygon' or g.area<1e-10:continue
        ts=sh.get_parts(sh.constrained_delaunay_triangles(g))
        for tri in ts:
            if tri.area<2e-8:continue
            v=np.array(sh.orient_polygons(tri,exterior_cw=True).exterior.coords[0:3])
            yield v@basis.T+a


def bake(resources):
    a,b,basis,ss,qs,grid,extent,world,tile=geometry(resources)
    lo,hi=np.array(world.bounds).reshape(2,2)
    def cell(i,j):
        v0=(ss[i],qs[j]);v1=(ss[i+1],qs[j]);v2=(ss[i],qs[j+1]);v3=(ss[i+1],qs[j+1]);
        return Polygon([v0,v1,v2]),Polygon([v1,v2,v3])
    facets=[(j,g) for i in range(len(ss)-1) for j in range(len(qs)-1) for g in cell(i,j)]
    area={1:0.,3:0.};updates=[];worn=0;min_out=1
    for k,layer in enumerate(tile.layers):
        candidates=np.where(((layer.min(axis=1)<=hi)&(layer.max(axis=1)>=lo)).all(axis=1))[0]
        for idx in candidates:
            old=Polygon((layer[idx]-a)@basis)
            if old.area<2e-8:continue
            inside=old.intersection(extent)
            if inside.area<1e-8:continue
            assert k in area,(k,idx,inside.area)
            area[k]+=inside.area
            replacement=[(0,t)for t in triangles(old.difference(extent),basis,a)]
            parts=0.
            for j,g in facets:
                sub=inside.intersection(g)
                if sub.area<1e-8:continue
                # The shape is still the packed paving footprint. Only its centre
                # between the retaining faces gets the cast concrete finish.
                kind=1 if k==1 and qs[j]>=-1.25 and qs[j+1]<=1.18 else 0
                if kind: worn+=sub.area
                parts+=sub.area
                replacement.extend((kind,t) for t in triangles(sub,basis,a))
            check_area=sum(Polygon(t).area for _,t in replacement)
            assert abs(parts-inside.area)<.00001 and abs(check_area-old.area)<.00002,(idx,k,parts,inside.area,check_area,old.area)
            updates.append((k,int(idx),replacement))
            min_out=min(min_out,min(Polygon(t.astype('<f4')).area for _,t in replacement))
    total=sum(len(v)for _,_,v in updates)
    assert len(updates)<300 and 800<total<4000, (len(updates),total)
    assert abs(sum(area.values())-extent.area)<.0005,(area,extent.area)
    assert 90<worn<94, worn
    assert min_out>1e-10,min_out
    buf=bytearray(b'ZGP1')
    buf.extend(hashlib.sha256((resources/'Centre.bytes').read_bytes()).digest())
    buf.extend(struct.pack('<4f2B',*a,*b,len(ss),len(qs)))
    for row in (ss,qs,grid.ravel()):buf.extend(np.asarray(row,dtype='<f4').tobytes())
    buf.extend(struct.pack('<H',len(updates)))
    for layer,i,tri in updates:
        buf.extend(struct.pack('<BIH',layer,i,len(tri)))
        for kind,verts in tri:
            buf.extend(struct.pack('<B',kind));buf.extend(verts.astype('<f4').tobytes())
    print(f'{len(updates)} packed surface faces → {total} plane-conforming faces; touched {area[1]:.3f}m² pavement, '
          f'{area[3]:.3f}m² grass; poured clear band {worn:.3f}m²; no road/parking or adjoining-way overlap')
    return bytes(buf)


if __name__=='__main__':
    opt=argparse.ArgumentParser(description=__doc__)
    opt.add_argument('--resources',type=Path,default=RES)
    opt.add_argument('--out',type=Path,default=RES/'Prospekt.bytes')
    opt.add_argument('--check',action='store_true')
    args=opt.parse_args();blob=bake(args.resources)
    if args.check:
        assert blob==args.out.read_bytes(), 'packed insert is not reproducible'
    else:
        args.out.write_bytes(blob)
    print(f'PASS: {len(blob)} bytes; SHA256 {hashlib.sha256(blob).hexdigest()}')
