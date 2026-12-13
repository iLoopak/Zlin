"""Check the packed ground, kerb cuts, crossing art and semantic chart together."""
import argparse
from pathlib import Path
from runpy import run_path
from struct import iter_unpack, unpack_from
import numpy as np
from shapely import LineString, Point, Polygon, box, union_all
from centre import CENTRE,read
from skolni import WAYS, profile, PAINT_LIFT, ROAD_EDGE
from north import RES

FRAME=box(561,-108,591,-83)
joins=run_path(str(Path(__file__).with_name('check-joins.py')))
surface, Tile=joins['surface'], joins['Tile']


def check(baseline=None):
    tile=Tile('Centre')
    _,ways,_=read(CENTRE)
    road,paving=(surface(tile,mat,FRAME) for mat in 'RP')
    surrounds={i:profile(road,ways,i) for i in WAYS}
    curb=union_all([LineString(s).intersection(FRAME) for s in tile.curbs if FRAME.intersects(LineString(s))])
    trouble=union_all([lot for group in tile.parcels.values() for lot in group if FRAME.intersects(lot)])
    for c in surrounds.values():
        trace=LineString([c.local(0,c.south-1.11),c.local(0,c.north+1.11)])
        post=Point(c.local(0,0))
        assert road.covers(post) and tile.surface(post.coords[0])==137
        assert curb.distance(trace)>1.70 and trouble.distance(trace)>.38
        assert all(Point(p).distance(trace)>.60 for p in tile.trees)
        for end,s in ((c.south,-1),(c.north,1)):
            for u in (-.99,0,.99):
                for v in (.23,.66,1.08):
                    p=c.local(u,end+s*v)
                    assert paving.covers(Point(p)),(c.key,p)
            assert tile.surface(c.local(0,end+s*1.1))==54
        slopes=[tile.height(trace.interpolate(i/60,normalized=True).coords[0]) for i in range(61)]
        assert np.max(np.abs(np.diff(slopes)))*60/trace.length<.23
        print(f'{c.key}: {trace.length:.2f} m continuous, no curb across the walking line')

    buf=(RES/'SkolniCrossings.bytes').read_bytes()
    magic,n,length=unpack_from('<4sii',buf)
    assert magic==b'ZCK1' and len(buf)==12+n*32+4*length and length%3==0
    data=list(iter_unpack('<6fBBBBf',buf[12:12+32*n]))
    ink={c.key:[] for c in surrounds.values()}
    for indices in iter_unpack('<iii',buf[12+32*n:]):
        assert 0<=min(indices) and max(indices)<n
        a,b,c=(data[i] for i in indices)
        assert a[3:]==b[3:]==c[3:] and a[4]>.81 and a[9] in (3,11)
        tri=Polygon([(q[0],q[2]) for q in (a,b,c)])
        assert tri.area>1e-7
        mat=road if a[9]==11 else paving
        assert tri.difference(mat.buffer(.00015)).area<1e-7,indices
        for p in (a,b,c,tuple(np.mean(np.array([a,b,c])[:,:3],axis=0))):
            lift=p[1]-tile.height((p[0],p[2]))
            if a[9]==11:
                assert abs(lift-PAINT_LIFT)<1e-5, (indices,lift)
            else:
                assert .1109<lift<.1291
        if a[9]==11:
            w=min(surrounds,key=lambda k:Point(surrounds[k].middle).distance(tri.centroid))
            ink[w].append(tri)
            # The tiny float export tolerance cannot put paint in the verge.
            assert tri.distance(road.boundary)>ROAD_EDGE-.002
        else:
            assert tri.distance(curb)>.075
    for key,geoms in ink.items():
        coverage=union_all(geoms)
        gap=coverage.buffer(8e-5)
        assert len(gap.geoms)==5 and 15.8<coverage.area<17.0, (key,coverage.area)
    print(f'{length//3} bounded triangles, five stripes per crossing, no paint on path/kerb')

    if baseline:
        old=Tile('Centre',baseline)
        # Exact byte-level player heights/roads and unchanged buildings,
        # benches & pedestrians' obstructions. Only crossing pavement/chart
        # and the four local curb breaks are intended.
        assert np.array_equal(old.terrain,tile.terrain) and np.array_equal(old.layers[0],tile.layers[0])
        assert old.parcels==tile.parcels and np.array_equal(old.trees,tile.trees) and np.array_equal(old.benches,tile.benches)
        assert np.array_equal(old.layers[2],tile.layers[2])
        bounds=box(566.6,-105.3,580.,-99.4)
        old_p=surface(old,'P',FRAME).intersection(FRAME)
        new_p=paving.intersection(FRAME)
        delta=new_p.difference(old_p)
        assert .71<delta.area<.73 and delta.difference(bounds).area<.001
        assert old_p.difference(new_p).area<.001
        assert delta.intersection(surface(tile,'G',bounds)).area<.001
        yy,xx=np.where(old.chart!=tile.chart)
        assert len(xx)<6 and np.all(old.chart[yy,xx]==27) and np.all(tile.chart[yy,xx]==54)
        assert all(bounds.covers(Point(tile.offset[0]+x*.5+.25,tile.offset[1]+z*.5+.25)) for z,x in zip(yy,xx))
        old_curbs=union_all([LineString(s).intersection(FRAME) for s in old.curbs if FRAME.intersects(LineString(s))])
        diff=old_curbs.difference(curb.buffer(.0002))
        apertures=union_all([c.shape(-1.772,c.south-1.602,1.772,c.north+1.602) for c in surrounds.values()])
        assert 13.8<diff.length<14.8 and diff.difference(apertures).length<.008,(diff.length,diff.wkt)
        print(f'Unchanged vehicle ground and terrain; {delta.area:.3f} m² enclosed paver seam, {len(xx)} local chart pixels; {diff.length:.2f} m obsolete curb removed')


if __name__=='__main__':
    args=argparse.ArgumentParser()
    args.add_argument('--baseline',type=Path,help='directory containing original Centre.bytes')
    check(args.parse_args().baseline)
