"""Bake the real walk below Březnická without rebuilding Site or opening the highway."""
from argparse import ArgumentParser
from hashlib import sha256
from pathlib import Path
import gzip
import json
import struct
import numpy as np
from PIL import Image
from shapely import contains_xy, get_parts, orient_polygons, polygons, set_precision, union_all
from shapely.ops import substring
import north
from slunecna import RES, box, Point, Polygon, LineString

HERE=Path(__file__).resolve().parent
SURVEY=HERE/'breznicka-walk.json.gz'
OUT=RES/'BreznickaWalk.bytes'
LEFT,BOTTOM,RIGHT,TOP=-48,-108,84,-40
COLS,ROWS=(RIGHT-LEFT)//4,(TOP-BOTTOM)//4
WEST=box(LEFT,BOTTOM,60,TOP)
WALK_BOUNDS=(-44,-98,88,-18)
OLD=box(-124,-22,333,148).union(box(86,-150,333,-22))
KEYS=(766490247,1457495665,1031937684)
ROAD=162583794
COORDS=(1965575,6312434,1965944,6312767)
BASICS=('Site','North','Centre','Slope')


def site():
    raw=(RES/'Site.bytes').read_bytes()
    off=129*90*4
    h=np.frombuffer(raw,'<f4',count=129*90).reshape(90,129)
    def points():
        nonlocal off
        n,=struct.unpack_from('<i',raw,off)
        off+=4
        vec=np.frombuffer(raw,'<f4',count=2*n,offset=off).reshape(n,2).astype(float)
        off+=8*n
        return vec
    n,=struct.unpack_from('<i',raw,off)
    off+=4
    houses=[]
    for i in range(n):
        k,top=struct.unpack_from('<if',raw,off)
        off+=8
        houses.append((k,top,0,Polygon(points())))
        points()
    layers=[points().reshape(-1,3,2)for _ in range(6)]
    objects=[points()for _ in range(5)]
    return h,houses,layers,objects


def read_source(folder):
    tif=folder/'sw-dmr5g.tif'
    dmp=folder/'sw-dmp.tif'
    osm=folder/'sw.osm'
    def open_grid(p):
        with Image.open(p)as im:
            assert im.mode=='F' and im.size==(369,333)
            assert im.tag_v2[33550][:2]==(1.,1.) and im.tag_v2[33922][3:5]==(1965575.,6312767.)
            data=np.array(im)
            assert np.isfinite(data).all() and (data>200).all() and (data<330).all()
        return data
    bare,cover=open_grid(tif),open_grid(dmp)
    doc=north.ET.parse(osm)
    nodes={int(n.get('id')):n for n in doc.findall('node')}
    pts={i:tuple(round(q,4)for q in north.xy(float(n.get('lon')),float(n.get('lat'))))for i,n in nodes.items()}
    wanted=set(KEYS)|{ROAD}
    records={}
    for w in doc.findall('way'):
        i=int(w.get('id'))
        if i not in wanted:continue
        cfg=north.tags(w)
        records[str(i)]={
            'points':[pts[int(n.get('ref'))]for n in w.findall('nd')],
            'tags':{k:cfg[k] for k in ('highway','foot','surface','bridge','tunnel','layer','name','access')if k in cfg},
        }
    assert set(map(int,records))==wanted
    def cell(x,z):
        E,N=project.transform(*north.gps(x,z))
        return int(COORDS[3]-N),int(E-COORDS[0])
    project=north.Transformer.from_crs(4326,3857,always_xy=True)
    heights=[[round(float(bare[cell(x,z)]),1) for x in range(LEFT,61,4)] for z in range(BOTTOM,TOP+1,4)]
    surveyed=route_from(records)
    trees=[]
    for x in range(-56,57,2):
        for z in range(-102,-45,2):
            q=Point(x,z)
            if surveyed.distance(q)<5.4:continue
            i,j=cell(x,z)
            gap=float(cover[i,j]-bare[i,j])
            if 4.3<gap<10:
                trees.append((gap,x,z))
    crowns=[]
    for _,x,z in sorted(trees,reverse=True):
        if len(crowns)==7:break
        if all((x-u)**2+(z-v)**2>13**2 for u,v in crowns):crowns.append((x,z))
    data={
        'input':{f.name:sha256(f.read_bytes()).hexdigest()for f in (osm,tif,dmp)},
        'base':{name:sha256((RES/(name+'.bytes')).read_bytes()).hexdigest()for name in BASICS},
        'route':records,'groundBpv':heights,'estimatedDmpCrowns':crowns,
    }
    with gzip.GzipFile(SURVEY,'wb',mtime=0)as f:
        f.write(json.dumps(data,ensure_ascii=True,sort_keys=True,separators=(',',':')).encode())
    return data


def route_from(data):
    for i in KEYS:
        t=data[str(i)]['tags']
        assert not any(k in t for k in ['bridge','tunnel','layer'])
        assert t.get('access') not in ('private','no','customers')
        if i==KEYS[0]:assert t.get('highway')=='footway'
        else:assert t.get('highway')=='cycleway' and t.get('foot')=='designated' and t.get('surface')=='sett'
    a=data[str(KEYS[0])]['points']
    b=data[str(KEYS[1])]['points'][::-1]
    c=data[str(KEYS[2])]['points'][::-1]
    assert a[-1]==b[0] and b[-1]==c[0]
    return LineString(a+b[1:]+c[1:])


def select(soup,window):
    x,z,u,v=window.bounds
    good=soup[(soup[:,:,0].min(axis=1)<=u)&(soup[:,:,0].max(axis=1)>=x)&
              (soup[:,:,1].min(axis=1)<=v)&(soup[:,:,1].max(axis=1)>=z)]
    return union_all(set_precision(polygons(good),.001)).intersection(window)


def model(src):
    base,houses,layers,objects=site()
    assert all(sha256((RES/(k+'.bytes')).read_bytes()).hexdigest()==v for k,v in src['base'].items())
    route=route_from(src['route'])
    path=route.buffer(1.34,quad_segs=8,join_style='round')
    plan=substring(route,2.4,route.length-3.1)
    opening=plan.buffer(2.22,quad_segs=8).intersection(box(*WALK_BOUNDS))
    delta=opening.difference(OLD)
    assert opening.geom_type=='Polygon' and not opening.interiors
    assert 500<delta.area<970
    cells=np.empty((ROWS,COLS),dtype='u1')
    active=[]
    for j in range(ROWS):
        for i in range(COLS):
            x,z=LEFT+4*i,BOTTOM+4*j
            square=box(x,z,x+4,z+4)
            on=x<60 or path.intersects(square)
            cells[j,i]=int(on)
            if on:active.append(square)
    apron=union_all(active)
    assert apron.difference(WEST).area<460
    assert apron.distance(LineString(src['route'][str(ROAD)]['points']))>8
    # In the old visible part, preserve exact per-material geometry but
    # put the actual path where it was omitted in the palette/ground mesh.
    old=tuple(select(a,apron.buffer(7)) for a in layers)
    assert union_all([old[i] for i in (0,1,2,4)]).intersection(apron).area<.001
    assert not any(g.intersects(apron)for *_,g in houses)
    new_sett=union_all([LineString(src['route'][str(i)]['points']).buffer(1.34,quad_segs=8) for i in KEYS[1:]])
    join=Point(src['route'][str(KEYS[0])]['points'][-1])
    new_sett=new_sett.intersection(path).union(join.buffer(.7).intersection(path)).intersection(apron)
    # One quantised CSG partition: the legacy triangle soup was sampled
    # at 1 mm, so don't mix fixed-precision decisions with float clipping.
    outline=set_precision(apron,.001)
    settled=set_precision(new_sett,.001).intersection(outline)
    paved=union_all([old[3],set_precision(path,.001),settled]).intersection(outline)
    mats=(paved.difference(settled),settled,outline.difference(paved))
    assert abs(sum(g.area for g in mats)-apron.area)<.002
    # Copies the old height bits across both cut lines. In the actual missing
    # area use independent fresh 4 m DMR. Existing east cells are unchanged.
    heights=np.empty((ROWS+1,COLS+1),dtype='<f4')
    measured=np.asarray(src['groundBpv'],dtype=np.float64)-227
    for j in range(ROWS+1):
        for i in range(COLS+1):
            x,z=LEFT+4*i,BOTTOM+4*j
            legacy=base[(z+176)//4,(x+144)//4]
            heights[j,i]=legacy if (x>=60 or z==TOP) else measured[j,i]
            if x==60 or z==TOP and x<60:
                assert abs(float(legacy)-measured[j,i])<.24
    return base,route,opening,delta,cells,apron,old,mats,heights,active


def bake(src):
    base,route,opening,delta,cells,apron,old,mats,h,tiles=model(src)
    # Detect a new-face edge intruding into a legacy triangle. Old Site
    # vertices are clipped against the same 4 m cells, so no triangle is
    # ever partly removed by the runtime centroid predicate.
    for i in range(6):
        assert old[i].is_valid
    xx,zz=np.meshgrid(np.arange(WALK_BOUNDS[0],WALK_BOUNDS[2],.5),
                      np.arange(WALK_BOUNDS[1],WALK_BOUNDS[3],.5))
    area=OLD.intersection(box(*WALK_BOUNDS).buffer(4)).union(opening)
    mask=contains_xy(delta.buffer(.76,join_style='mitre'),xx,zz)
    walk=union_all([old[3],mats[0],mats[1]])
    red=north.raster(area,[old[1],walk,old[4]],[],WALK_BOUNDS[:2],(xx.shape[1],xx.shape[0]))
    ink=np.where(mask,np.asarray(red),np.uint8(0))
    def write_points(f,pts):
        rows=np.asarray(list(pts),dtype='<f4')
        f.write(struct.pack('<i',len(rows)))
        f.write(rows.tobytes())
    import io
    f=io.BytesIO()
    f.write(struct.pack('<4s8i',b'ZBW1',LEFT,BOTTOM,COLS,ROWS,*WALK_BOUNDS))
    f.write(bytes.fromhex(src['base']['Site']))
    f.write(h.tobytes())
    f.write(cells.tobytes())
    f.write(ink.tobytes())
    write_points(f,opening.exterior.coords[:-1])
    selected=list(route.coords)
    write_points(f,selected)
    crowns=[p for p in src['estimatedDmpCrowns'] if apron.covers(Point(p))]
    old=site()[3][1]
    assert all(Point(p).distance(route)>5.3 for p in crowns)
    assert all(Point(p).distance(Point(q))>3 for p in crowns for q in old)
    write_points(f,crowns)
    # Same diagonal as Grade(), no kink or disconnected overlay geometry.
    grade_cells=[]
    for square in tiles:
        x,z,u,v=square.bounds
        a,b=(u,z),(x,v)
        grade_cells.extend((Polygon([(x,z),a,b]),Polygon([(u,v),b,a])))
    for material in mats:
        p=(v for g in north.chunks(grade_cells,material)
             if g.area>1e-6 for v in north.triangles(g))
        write_points(f,p)
    data=f.getvalue()
    print(f'Březnická: {delta.area:.1f} m² playable / {apron.area:.0f} m² terrain, '
          f'{len(crowns)} estimated crowns, {len(data)} B / SHA-256 {sha256(data).hexdigest()}')
    return data


if __name__=='__main__':
    args=ArgumentParser()
    args.add_argument('--source',type=Path)
    args.add_argument('--verify',action='store_true')
    ns=args.parse_args()
    source=read_source(ns.source) if ns.source else json.loads(gzip.decompress(SURVEY.read_bytes()))
    data=bake(source)
    if ns.verify:assert data==OUT.read_bytes()
    else:OUT.write_bytes(data)
