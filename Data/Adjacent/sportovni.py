"""Independent Sportovní cul-de-sac using the established local EPSG:3857 frame."""
from argparse import ArgumentParser
from hashlib import sha256
from pathlib import Path
import math
import struct
import tempfile

import north
import numpy as np
from PIL import Image
from shapely import contains_xy, get_parts, orient_polygons, union_all
from shapely.ops import substring
from slunecna import SOURCE as SLUNECNA, OLD, PLAY, RES, read, unpack, box, Point, Polygon, LineString
from okruzni import S2, area_layers
from centre import layers_for, prepare, write, city_buildings

HERE = Path(__file__).resolve().parent
SURVEY = HERE/'sportovni-survey.json.gz'
APRON = box(668,1196,728,1280)
CHART = (640,1086,710,1272)
MAIN = 112286291
CAR_PARK = 767336396
CLOSED_SPUR = 38749266
STAIR = 66310912
FAR_PATH = 66310954
ROLL = 766720236
HOME = 55976047
ORNAMENT = 630681253
BEFORE = union_all((OLD,PLAY,S2))
# No map opening past the stadium service walk, no further track beyond.
# The opening has real 4 m source coverage on both sides of each transit.
FOOT = Polygon([(640,1088),(675,1088),(683,1110),(688,1139),(701,1174),
                (707,1207),(705,1223),(699,1248),(680,1268),(640,1268)])
DELTA = FOOT.difference(BEFORE)
OLD_TILE = ('Slope','Slunecna')
BBOX = (1965860,6314720,1966096,6314960)


def gather(folder, final):
    dm,dp=[folder/('upper-'+n+'.tif') for n in ('dmr5g','dmp')]
    for file in (dm,dp):
        with Image.open(file) as im:
            assert im.mode=='F' and im.size==(236,240)
            assert im.tag_v2[33550][:2]==(1.,1.)
            assert im.tag_v2[33922][3:5]==(1965860.,6314960.)
            hh=np.asarray(im)
            assert np.isfinite(hh).all() and (hh>210).all() and (hh<360).all()
    prepare(folder,'upper',(BBOX[0],BBOX[3]),final,APRON,(ROLL,))
    relief,ways,pts=read(final)
    doc=north.ET.parse(folder/'upper.osm')
    wanted={MAIN,CAR_PARK,CLOSED_SPUR,STAIR,FAR_PATH,ROLL,ORNAMENT,1544863567,286859732}
    tags={int(w.get('id')):north.tags(w)for w in doc.findall('way')if int(w.get('id'))in wanted}
    assert set(tags)==wanted
    def save_tags(keys):
        return {k:{tag:tags[k][tag]for tag in keylist if tag in tags[k]}for k,keylist in keys.items()}
    pts['source']={
        'images':[sha256(f.read_bytes()).hexdigest()for f in (dm,dp)],
        'osm_sha256':sha256((folder/'upper.osm').read_bytes()).hexdigest(),
        'tags':save_tags({
            MAIN:('name','width','surface','lane_markings','oneway','access','motor_vehicle'),
            CLOSED_SPUR:('service','access','motor_vehicle'),
            CAR_PARK:('amenity','access','motor_vehicle'),
            STAIR:('step_count','ramp','handrail','surface'),
        })
    }
    # Keep a way only when its link connects into the new apron, not an
    # unrelated ring from the wider download box. The earlier parent ways
    # remain unchanged in their original sources.
    # DMP points are a sparse indication of crowns, not trunk measurements.
    world=union_all([g.buffer(3.2) for *_,g in city_buildings(ways,APRON)]+[
        *(union_all(group).buffer(2.4)for group in layers_for(ways,APRON)),
        LineString(ways[ROLL][1]).buffer(5.5),FOOT.boundary.buffer(2.1)])
    free=APRON.buffer(-5).difference(world)
    xs,zs=np.meshgrid(np.arange(674,719,2),np.arange(1202,1276,2))
    keep=contains_xy(free,xs,zs)
    xs,zs=xs[keep],zs[keep]
    prj=north.Transformer.from_crs(4326,3857,always_xy=True)
    e,n=prj.transform(*north.gps(xs,zs))
    ix,iy=(np.asarray(e)-BBOX[0]).astype(int),(BBOX[3]-np.asarray(n)).astype(int)
    a,b=[np.asarray(Image.open(path),dtype=np.float32)for path in (dm,dp)]
    crowns=[]
    for i in np.argsort(-(b-a)[iy,ix],kind='stable'):
        x,z=int(xs[i]),int(zs[i])
        if (b-a)[iy[i],ix[i]]<4.2 or len(crowns)==6:break
        if all((x-u)**2+(z-v)**2>13**2 for u,v in crowns):crowns.append([x,z])
    pts['canopy']=crowns
    write(final,[relief,ways,pts])


def assembled(*,rounding=True):
    west,east=[unpack(k)for k in OLD_TILE]
    east_grid=east[1]
    west_grid=west[1]
    relief,fresh,pts=read(SURVEY)
    assert (len(relief),len(relief[0]))==(22,16)
    tags=pts['source']['tags']
    assert tags[str(MAIN)]=={'lane_markings':'no','name':'Sportovní','surface':'asphalt','width':'4.2'}
    assert tags[str(CLOSED_SPUR)]=={'service':'driveway'}
    assert tags[str(CAR_PARK)]['amenity']=='parking' and tags[str(CAR_PARK)].get('access') != 'private'
    assert tags[str(STAIR)]=={'step_count':'9','ramp':'yes','handrail':'yes','surface':'paving_stones'}
    _,w,_=read(SLUNECNA.with_name('svah.json.gz'))
    _,e,_=read(SLUNECNA)
    assert fresh[MAIN][1]==w[MAIN][1]==e[MAIN][1]
    atlas=e|w|fresh
    # Snap to the old float32 seam heights, after validating new samples.
    # The original Slope/Slunecna files remain byte-for-byte unchanged.
    for i in range(len(relief)):
        legacy=float(west_grid[(1196-348)//4+i,-1])+227
        assert abs(relief[i][0]-legacy)<.0001
        relief[i][0]=legacy
    for i in range(len(relief[0])):
        legacy=float(east_grid[-1,i])+227
        assert abs(relief[0][i]-legacy)<.0001
        relief[0][i]=legacy
    main=LineString(atlas[MAIN][1])
    fit=main_shape(main)
    roads,paths,parking=layers_for(atlas,APRON,skip=(MAIN,))
    road=union_all([fit,*roads]).simplify(.056)
    if rounding:
        inside=box(683,1217,701,1249)
        smooth=main_shape(main,rounding=True)
        # Bound both shoulder gains and losses; a sparse original corner
        # must not create an expanded bay when it is polished.
        def replace(base,candidate):
            keep=base.buffer(-.36,quad_segs=8)
            allowed=base.buffer(.36,quad_segs=8)
            clipped=candidate.intersection(allowed).union(keep).intersection(inside)
            return base.difference(inside).union(clipped)
        road=replace(road,union_all([smooth,*roads]).simplify(.056))
        fit=replace(fit,smooth)
    foot=union_all(paths).simplify(.056)
    parking=union_all(parking).simplify(.056)
    bounds=APRON.buffer(4)
    footprint=LineString(fresh[ROLL][1]).buffer(1.6,quad_segs=5)
    # This segment is merely a glimpse of the real mapped skating track.
    # It is kept in the parking texture family but never a driving surface.
    parking=parking.union(footprint).intersection(bounds)
    buildings=city_buildings(fresh,APRON)
    loaded={x[0]for t in (west,east)for x in t[2]}
    assert not {x[0]for x in buildings}.intersection(loaded)
    assert all(Polygon(fresh[i][1]).difference(APRON).area<.04 for i,*_ in buildings)
    assert ORNAMENT in {i for i,*_ in buildings}
    # Kerb lines belong only to their real lateral edges, never an apron cut.
    curb=road.boundary.intersection(APRON)
    return relief, fresh, pts, (road,foot,parking), buildings, curb, main, fit, atlas


def soft_bend(survey):
    """Round only three in-tile corners, never the seam or junction anchors."""
    pts=np.asarray(survey.coords,dtype=float)
    out=[pts[0]]
    for a,q,b in zip(pts,pts[1:],pts[2:]):
        if not (690.<=q[0]<=693. and 1224.<=q[1]<=1237.) and not (689.<=q[0]<690. and 1240.<q[1]<1244.):
            out.append(q)
            continue
        i,j=q-a,b-q
        u,v=i/np.linalg.norm(i),j/np.linalg.norm(j)
        d=min(2.25,.34*np.linalg.norm(i),.34*np.linalg.norm(j),1.06/max(.0001,np.linalg.norm(v-u)))
        start,end=q-d*u,q+d*v
        for t in np.linspace(0,1,25):
            out.append((1-t)**2*start+2*(1-t)*t*q+t*t*end)
    out.append(pts[-1])
    curve=LineString(out)
    assert curve.is_simple and curve.hausdorff_distance(survey)<.50, (curve.is_simple,curve.hausdorff_distance(survey))
    return curve


def main_shape(main,rounding=False):
    if rounding:main=soft_bend(main)
    # Old mesh was published with a 5.2m default. Preserve it for 6m
    # inside each seam, then smoothly approach the sourced 4.2m.
    q=main.intersection(LineString([(674,1196),(710,1196)]))
    v=main.intersection(LineString([(668,1220),(668,1270)]))
    a,b=main.project(q),main.project(v)
    pad,fade=6,12
    # Wedge the shoulder with a continuous radius in longitudinal space.
    # Do NOT modify the historical 5.2 m away from this apron.
    def radius(at):
        s=min(at-a-pad,b-pad-at)
        v=max(0.,min(s/fade,1.))
        return 2.6-.5*v*v*(3-2*v)
    cap_left=substring(main,0,a+pad).buffer(2.6,quad_segs=5)
    cap_right=substring(main,b-pad,main.length).buffer(2.6,quad_segs=5)
    steps=np.concatenate((np.linspace(a+pad,b-pad,math.ceil((b-a)*(2.5 if rounding else 1))+1),
                          [main.project(Point(x,z))for x,z in main.coords]))
    steps=sorted({x for x in steps if x>=a+pad-1e-8 and x<=b-pad+1e-8})
    strips=[]
    for lo,hi in zip(steps,steps[1:]):
        if hi-lo<.001:continue
        x,z=main.interpolate(lo).coords[0]
        u,v=main.interpolate(hi).coords[0]
        l=math.hypot(u-x,v-z)
        n,m=(v-z)/l,-(u-x)/l
        r,s=radius(lo),radius(hi)
        strips.append(Polygon([(x+r*n,z+r*m),(u+s*n,v+s*m),
                              (u-s*n,v-s*m),(x-r*n,z-r*m)]))
    joints=[main.project(Point(p))for p in main.coords]
    return union_all([cap_left,cap_right,*strips,
        *[main.interpolate(x).buffer(radius(x),quad_segs=5)
          for x in joints if a+pad<=x<=b-pad]])


def masks(package, target):
    relief,fresh,pts,layers,houses,kerb,main,fit,atlas=package
    x0,z0,x1,z1=CHART
    window=box(*CHART)
    old=[unpack(k) for k in OLD_TILE]
    new=unpack_local(target/'SportovniApron.bytes',target)
    # Use the *decoded physical* triangles on both sides.
    actual=area_layers([*old,new],window.buffer(2))
    buildings=[p for t in [*old,new]for p in t[2]if p[3].intersects(window)]
    weld=orient_polygons(Polygon(atlas[HOME][1]),exterior_cw=True)
    parts=[p for i,*_,p in buildings if i==HOME]
    assert len(parts)==2 and weld.symmetric_difference(union_all(parts)).area<1.6
    height=next(h for i,h,*_ in buildings if i==HOME)
    paint=[p for p in buildings if p[0]!=HOME]+[(HOME,height,3,weld)]
    area=BEFORE.union(FOOT)
    chart=north.raster(area,actual,paint,(x0,z0),(2*(x1-x0),2*(z1-z0)))
    zz,xx=np.mgrid[z0:z1:.5, x0:x1:.5]
    ink=np.where(contains_xy(DELTA.buffer(.76,join_style='mitre'),xx,zz),np.asarray(chart),np.uint8(0))

    # A rectangle of grass cannot become a new route for cars. The turning
    # area is real parking 767336396, connected to the genuine dead end.
    near=fit.intersection(box(633,1095,707,1270)).buffer(.024)
    lot=Polygon(atlas[CAR_PARK][1])
    paved=actual[0].union(actual[2])
    lane=near.union(lot.buffer(.09)).intersection(paved).buffer(.012)
    lane=max(get_parts(lane),key=lambda p:p.area).simplify(.018,preserve_topology=True)
    lane=max(get_parts(lane.intersection(paved.buffer(.010))),key=lambda p:p.area)
    lane=lane.simplify(.006,preserve_topology=True)
    assert not lane.interiors and lane.is_valid and FOOT.buffer(9).covers(lane)
    assert lane.covers(substring(main,main.project(Point(642,1102)),main.length))
    assert lane.distance(lot.centroid)<.01
    with (target/'SportovniPlay.bytes').open('wb') as f:
        def points(iterable):
            p=np.asarray(list(iterable),dtype='<f4')
            f.write(struct.pack('<i',len(p)))
            f.write(p.tobytes())
        f.write(struct.pack('<4s4i',b'ZSP1',x0,z0,ink.shape[1],ink.shape[0]))
        f.write(ink.tobytes())
        for poly in (FOOT,lane,weld):points(poly.exterior.coords[:-1])
        f.write(struct.pack('<f',height))
        points(north.triangles(weld))
    return area,lane,actual


def unpack_local(p, target):
    # Read a built (not yet installed) tile using the same offline decoder.
    import slunecna
    old=slunecna.RES
    try:
        slunecna.RES=target
        return unpack(p.stem)
    finally:
        slunecna.RES=old


def write_tiles(target):
    para=assembled()
    relief,fresh,pts,layers,houses,kerb,main,fit,atlas=para
    old=north.RES
    try:
        north.RES=target
        north.bake('SportovniApron',APRON,relief,houses,layers,kerb,pts['tree']+pts['canopy'],
                   pts['bench'],Image.new('L',(0,0)),(668,1196))
    finally:
        north.RES=old
    area,lane,actual=masks(para,target)
    print(f'Sportovní: +{DELTA.area:.1f} m², drivable asphalt/turnout {lane.area:.1f} m²; both original heights unchanged.')


if __name__=='__main__':
    args=ArgumentParser()
    args.add_argument('--source',type=Path)
    args.add_argument('--verify',action='store_true')
    ns=args.parse_args()
    if ns.source:
        assert not ns.verify
        gather(ns.source,SURVEY)
    if ns.verify:
        with tempfile.TemporaryDirectory() as d:
            target=Path(d)
            write_tiles(target)
            for name in ('SportovniApron','SportovniPlay'):
                assert (target/(name+'.bytes')).read_bytes()==(RES/(name+'.bytes')).read_bytes(),name
    else:
        write_tiles(RES)
