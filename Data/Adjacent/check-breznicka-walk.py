"""Check the packed mesh against unchanged Site planes, grades and player aperture."""
from hashlib import sha256
import gzip
import json
from pathlib import Path
import struct
import numpy as np
from shapely import contains_xy, polygons, set_precision, union_all
from shapely.ops import substring
from breznicka_walk import (SURVEY, OUT, RES, LEFT, BOTTOM, RIGHT, TOP, COLS, ROWS,
                           WALK_BOUNDS, OLD, KEYS, ROAD, site, model, route_from,
                           box, Point, Polygon, LineString, select)


def check():
    source=json.loads(gzip.decompress(SURVEY.read_bytes()))
    for name,expected in source['base'].items():
        assert sha256((RES/(name+'.bytes')).read_bytes()).hexdigest()==expected,name
    base,route,opening,delta,cells,apron,old,mats,grade,tiles=model(source)
    raw=OUT.read_bytes()
    sig,x,z,w,h,mx,mz,nx,nz=struct.unpack_from('<4s8i',raw)
    assert (sig,x,z,w,h,mx,mz,nx,nz)==(b'ZBW1',LEFT,BOTTOM,COLS,ROWS,*WALK_BOUNDS)
    assert raw[36:68].hex()==source['base']['Site']
    off=68
    packed=np.frombuffer(raw,'<f4',(COLS+1)*(ROWS+1),off).reshape(ROWS+1,COLS+1)
    off+=packed.nbytes
    assert np.array_equal(packed,grade)
    east=(60-LEFT)//4
    oldx=(LEFT+144)//4
    oldz=(BOTTOM+176)//4
    assert np.array_equal(packed[:,east:],base[oldz:oldz+ROWS+1,oldx+east:oldx+COLS+1])
    assert np.array_equal(packed[-1],base[oldz+ROWS,oldx:oldx+COLS+1])
    print(f'DMR: {COLS+1} north seam samples and {ROWS+1} east seam samples are bit-identical.')
    mask=np.frombuffer(raw,'u1',w*h,off).reshape(ROWS,COLS)
    assert np.array_equal(mask,cells)
    off+=mask.nbytes
    atlas=np.frombuffer(raw,'u1',(nx-mx)*(nz-mz)*4,off).reshape(2*(nz-mz),2*(nx-mx))
    off+=atlas.nbytes
    zz,xx=np.mgrid[mz:nz:.5,mx:nx:.5]
    assert not np.any((atlas!=0)&~contains_xy(delta.buffer(.76,join_style='mitre'),xx,zz))
    assert not np.any(np.isin(atlas,[0,16,213])&contains_xy(delta.buffer(-.80),xx,zz))
    def pts():
        nonlocal off
        n,=struct.unpack_from('<i',raw,off)
        off+=4
        a=np.frombuffer(raw,'<f4',count=2*n,offset=off).reshape(n,2).astype(float)
        off+=8*n
        return a
    bounds=Polygon(pts())
    axis=LineString(pts())
    assert bounds.symmetric_difference(opening).area<.001
    assert axis.hausdorff_distance(route)<.00001
    crowns=pts()
    decoded=[]
    for j in range(3):
        data=pts().reshape(-1,3,2)
        assert np.isfinite(data).all()
        shape=union_all(set_precision(polygons(data),.001))
        assert apron.buffer(.001).covers(shape)
        assert shape.symmetric_difference(mats[j]).area<.13
        decoded.append(shape)
    assert off==len(raw)
    assert union_all(decoded).symmetric_difference(apron).area<.03
    pavement=decoded[0].union(decoded[1])
    terrain,houses,soup,objects=site()
    # Site triangles may be removed by whole cell only; prove every
    # positive-area intersection belongs entirely to a replaced cell.
    for j,g in enumerate(soup):
        filter=(g[:,:,0].min(axis=1)<=RIGHT)&(g[:,:,0].max(axis=1)>=LEFT)&(
            g[:,:,1].min(axis=1)<=TOP)&(g[:,:,1].max(axis=1)>=BOTTOM)
        for t in polygons(g[filter]):
            i=t.intersection(apron).area
            assert i<.000002 or t.area-i<.000003,(j,i,t.area)
            if j==1:assert i<.000002
    # Same original width at the physical north and east (adjacent real
    # pavement), no filled artificial leg onto the Březnická carriageway.
    for dbg,line in [('z=-40',LineString([(-26,-40),(22,-40)])),
                     ('x=84',LineString([(84,-55),(84,-40)]))]:
        a=old[3].intersection(line)
        b=pavement.intersection(line)
        missing=a.symmetric_difference(b).length
        assert a.length>2.65 and missing<.014,(dbg,a.wkt,b.wkt,missing)
        print(f'{dbg}: old paved width {a.length:.3f}m, new {b.length:.3f}m; gap {1000*missing:.2f}mm.')
    whole=select(soup[3],box(-52,-104,114,-5)).difference(apron).union(pavement)
    proof=substring(axis,LineString(list(axis.coords)[:2]).length*.52,axis.length-LineString(list(axis.coords)[-2:]).length*.18)
    assert whole.buffer(.006).covers(proof.buffer(.40,cap_style='flat'))
    road=LineString(source['route'][str(ROAD)]['points'])
    assert bounds.distance(road)>14
    assert bounds.distance(Point(99,-35))>10
    assert not bounds.intersects(LineString([(85,-111),(100,-72)]))
    assert all(proof.distance(Point(p))>5.3 for p in crowns)
    assert all(proof.distance(g)>2 for *_,g in houses)
    def elevation(x,z):
        in_tile=LEFT<=x<60 and BOTTOM<=z<TOP
        A,B=(LEFT,BOTTOM)if in_tile else(-144,-176)
        T=packed if in_tile else base
        u,v=(x-A)*.25,(z-B)*.25
        i,j=int(u),int(v)
        u-=i;v-=j
        a,b=float(T[j,i+1]),float(T[j+1,i])
        return T[j,i]*(1-u-v)+a*u+b*v if u+v<=1 else T[j+1,i+1]*(u+v-1)+a*(1-v)+b*(1-u)
    n=1+int(proof.length/.19)
    values=[elevation(*proof.interpolate(t).coords[0]) for t in np.linspace(0,proof.length,n+1)]
    slope=max(abs(np.diff(values)))/(proof.length/n)
    assert slope<.24
    print(f'{proof.length:.1f}m actual walk, max grade {slope:.1%}, {delta.area:.1f}m² inside rectangle.')
    print('PASS: both legacy ties, tile seams, paved clearance, protected statue and highway.')


if __name__=='__main__':check()
