"""Cross-section audit of the actual Unity triangles and 50 cm player chart.

python3 Data/Survey/check-joins.py [--resources OTHER/Assets/Resources]
The optional path allows running this exact check against an older build's
inputs. Drive/foot collision tests stay in the native player, not a simulator.
"""
import argparse
from pathlib import Path
from runpy import run_path
import numpy as np
from shapely import LineString, box, get_parts, line_merge, polygons, union_all
from north import RES

Tile=run_path(str(Path(__file__).with_name('check-north.py')))['Tile']
# (tile A, tile B, normal component, station, start, end). This is the
# runtime cut in Survey.cs, not the overlapping baked extents of Site.
CUTS=[
    ('Site','North',1,148,-124,336),
    ('Site','Centre',0,336,-150,148),
    ('North','Centre',0,336,148,328),
    ('Slope','Slunecna',0,668,780,1196), # camera apron only
]
# z=348 is *under* the bridge, not a road to be joined through the
# railway; check the shared heights there plus both elevated approaches.
UNDER=[('North','Slope',1,348,-144,336),('Centre','Slope',1,348,336,668)]

def surface(tile,material,window):
    key='CRSPTG' if len(tile.layers)==6 else 'RPTG'
    v=tile.layers[key.index(material)]
    lo,hi=np.array(window.bounds).reshape(2,2)
    hit=((v.min(axis=1)<=hi)&(v.max(axis=1)>=lo)).all(axis=1)
    return union_all(polygons(v[hit]))

def section(tile,axis,at,lo,hi):
    line=LineString([(at,x) if axis==0 else (x,at) for x in (lo,hi)])
    cuts=[]
    for material in 'RPTG':
        clipped=surface(tile,material,line).intersection(line)
        for part in get_parts(line_merge(clipped)):
            if part.length<.0005:continue
            u,v=part.bounds[1-axis],part.bounds[3-axis]
            cuts.append((u,v,material))
    cuts.sort()
    assert abs(sum(v-u for u,v,_ in cuts)-(hi-lo))<.003,'missing surface at cut'
    return cuts

def elevations(a,b,axis,station,lo,hi):
    def row(tile):
        x=np.arange(lo,hi+1,4)
        z=np.full_like(x,station)
        if axis==0:x,z=z,x
        return tile.terrain[(z-tile.z0)//4,(x-tile.x0)//4]
    # Check every 4 m terrain vertex. All positions between them follow
    # the same straight tile edge on both sides.
    lo,hi=lo+(-lo)%4,hi-hi%4
    return np.array_equal(row(a),row(b))

def check_shopfronts(centre,ways,failures):
    """Both sides of the reported path: measure up to the actual walls."""
    from shapely import Point,distance,intersection,length,linestrings
    from shapely.ops import nearest_points
    path=LineString(ways[766709270][1][:12])
    walls=union_all([p for group in centre.parcels.values() for p in group if path.distance(p)<3])
    samples=[path.interpolate(d) for d in np.arange(.10,path.length,.25)]
    rays=linestrings([(p.coords[0],nearest_points(p,walls)[1].coords[0]) for p in samples])
    field=path.buffer(5)
    paving=surface(centre,'P',field)
    lawn=surface(centre,'G',field)
    if not np.all(length(rays)<2.5):failures.append("Centrum: no contiguous frontage")
    gap=max(length(intersection(rays,lawn)))
    other=max(length(rays)-length(intersection(rays,paving)))
    print(f'Centrum → Zarámí: {len(samples)} wall checks; max grass {gap:.3f} m, max unpaved {other:.3f} m')
    if other>.01:failures.append('Centrum → Zarámí: broken shopfront or driveway paving')

    # The inside shoulder must not jump at the drop kerb, even if a car
    # fits the centreline. Retain the drive and clearance to each entry.
    elbow=box(599,196,610,203)
    bend=surface(centre,'R',elbow).intersection(elbow)
    edge=[bend.intersection(LineString([(599,z),(610,z)])).bounds[2]
          for z in np.arange(196.9,202.9,.25)]
    jog=max(abs(np.diff(edge)))
    print(f'Centrum inside: max kerb motion per 25 cm {jog:.3f} m')
    if not np.isfinite(jog) or jog>.16:failures.append('Centrum: stepped inside kerb')
    lane=LineString(ways[33888259][1][-2:]).buffer(1.95)
    if not surface(centre,'R',lane).covers(lane):failures.append('Centrum: narrowed bend')
    axis=LineString(ways[67413450][1])
    curbs=linestrings(centre.curbs)
    if distance(curbs,LineString(ways[67485766][1])).min()<1.9:
        failures.append('Centrum: obstructed approach')
    for i in [67146343,67146348]:
        drive=ways[i][1]
        q=Point(drive[0])
        entry=axis.interpolate(axis.project(q))
        trace=LineString([entry.coords[0],*drive])
        if distance(curbs,trace).min()<1.8:failures.append(f'Zarámí: obstructed gate {i}')
        # A flush passage, not a severed asphalt stub on either side.
        walk=trace.difference(axis.buffer(2.68))
        if not paving.covers(walk):failures.append(f'Zarámí: road tooth at {i}')

def check_frontage(tiles,ways,failures):
    """Check selected reports against actual terrain, not nominal widths."""
    import csv
    from shapely import Point, intersection, length, linestrings, total_bounds
    from osm import base,xy

    def trace(name,tile,walk,road):
        path=LineString(walk)
        # Sample across the street-facing width at 25 cm stations. A
        # service mouth can legitimately be asphalt, but not raw grass.
        sides=[]
        for t in np.arange(0,path.length,.25):
            p=path.interpolate(t)
            q=road.interpolate(road.project(p))
            sides.append((p.coords[0],q.coords[0]))
        rays=linestrings(sides)
        field=surface(tile,'G',box(*total_bounds(rays)))
        gaps=length(intersection(rays,field))
        print(f'{name}: {len(sides)} approaches; worst grass gap {max(gaps):.3f} m')
        if max(gaps)>.01:failures.append(f'{name}: lawn wedges to kerb')

    site,centre=tiles['Site'],tiles['Centre']
    trace('Štefánikova south',site,[(178.1,-1.7),(214,-1.55),(264.9,-4.1)],
          LineString([(178,4),(265,1)]))
    trace('Centrum frontage',centre,ways[766709270][1][7:11],LineString(ways[33888259][1]))
    trace('Zarámí frontage',centre,ways[766709270][1][:5],LineString(ways[67413450][1]))
    # At the parking drive the paving must not project into the main road.
    bend=surface(centre,'R',box(594,199,617,218))
    edge=[]
    for z in np.arange(199.25,217.75,.25):
        line=LineString([(594,z),(617,z)])
        parts=get_parts(line_merge(bend.intersection(line)))
        edge.append(max(parts,key=lambda g:g.bounds[2]).bounds[0])
    jog=max(abs(np.diff(edge)))
    print(f'Centrum: {len(edge)} stations; max kerb motion per 25 cm {jog:.3f} m')
    if jog>.16:failures.append('Centrum: stepped kerb through driveway')
    flush=box(599.8,193.5,605,196)
    if surface(centre,'G',flush).intersection(flush).area>.005:
        failures.append('Centrum: broken connection to pedestrian street')

    # Source positions, not the artwork: test every half metre from 8 m
    # before the passenger flag to 2 m beyond it. Walk outward from the
    # road axis to the person standing just behind the flag.
    samples=0
    with (base/'transit-platforms.csv').open(encoding='utf-8') as f:
        stops=list(csv.DictReader(f))
    if len(stops)!=13:failures.append('Transit: expected 13 platforms')
    for rec in stops:
        k=rec['pasport']
        anchor=np.array(xy(float(rec['lon']),float(rec['lat'])))
        axis=np.array([float(rec['road_x']),float(rec['road_z'])])
        outward=anchor-axis
        outward/=np.linalg.norm(outward)
        tangent=np.array([-outward[1],outward[0]])
        offsets=np.arange(-8,2.1,.5)[:,None]*tangent
        start=axis+offsets
        end=anchor+offsets+outward*1.25
        rays=linestrings(np.stack((start,end),axis=1))
        tile=tiles['Slope' if anchor[1]>=348 else 'Site' if anchor[0]<336 else 'Centre']
        field=box(*total_bounds(rays))
        paving=surface(tile,'P',field)
        asphalt=surface(tile,'R',field)
        edge=Point(anchor+outward*1.25)
        if not paving.covers(edge) or tile.surface(edge.coords[0])!=54:
            failures.append(f'{k}: passenger point not on pavement')
        missing=max(length(intersection(rays,surface(tile,'G',field))))
        if missing>.01:failures.append(f'{k}: {missing:.2f} m grass at boarding edge')
        if min(length(intersection(rays,asphalt)))<1:
            failures.append(f'{k}: lost road at platform')
        samples+=len(rays)
    print(f'Transit: {len(stops)} platforms; {samples} transverse station probes')

    # Keep the western lawn, the fork divider, larger green areas in
    # Komenského and u náměstí Míru and the divided carriageway uphill.
    for name,points in [
        ('Site',[(161,-3),(213,13.8),(222,14.4),(202,30)]),
        ('Centre',[(437,63),(546,74),(541,85),(442,53),(733,118),(771,118),(594.5,194.7)]),
        ('Slope',[(86,985)])]:
        for p in points:
            grass=surface(tiles[name],'G',Point(p))
            if not grass.covers(Point(p)) or tiles[name].surface(p)!=27:
                failures.append(f'{name}: lost planted area at {p}')


def check(resources):
    tiles={k:Tile(k,resources) for k in ('Site','North','Centre','Slope','Slunecna')}
    failures=[]
    for a,b,axis,at,lo,hi in CUTS+UNDER:
        if not elevations(tiles[a],tiles[b],axis,at,lo,hi):
            failures.append(f'{a}/{b}: mismatched terrain heights')
    for a,b,axis,at,lo,hi in CUTS:
        left=section(tiles[a],axis,at-.005,lo,hi)
        right=section(tiles[b],axis,at+.005,lo,hi)
        print(f'{a}/{b}: {len(left)}/{len(right)} spans',end='; ')
        if [m for _,_,m in left]!=[m for _,_,m in right]:
            failures.append(f'{a}/{b}: material sequence mismatch')
            print('changes: ',[(m,n,round(max(u,s),2),round(min(v,t),2))
                               for u,v,m in left for s,t,n in right
                               if m!=n and min(v,t)-max(u,s)>.05])
        else:
            gap=max(max(abs(u-s),abs(v-t)) for (u,v,_),(s,t,_) in zip(left,right))
            print(f'max transition delta across 1 cm: {100*gap:.2f} cm')
            if gap>.05:failures.append(f'{a}/{b}: edge delta {gap:.3f} m')

    # A missing street on *both* sides would be falsely accepted by the
    # pairwise test above. Require a real strip along each named approach.
    def strip(label,route,radius,material,names):
        line=LineString(route)
        corridor=line.buffer(radius,cap_style='flat')
        mesh=union_all([surface(tiles[k],material,corridor).intersection(window)
                        for k,window in names])
        uncovered=corridor.difference(mesh.buffer(.0005)).area
        if uncovered>.001:failures.append(f'{label}: {uncovered:.3f} m² missing')
        print(f'{label}: {line.length:.1f} m × {2*radius:.2f} m; uncovered {uncovered:.3f} m²')
    east=[('Site',box(-144,-176,336,148)),('Centre',box(336,-176,932,348))]
    north=[('Site',box(-144,-176,336,148)),('North',box(-144,148,336,348))]
    for label,z,gradient,r in [('T. Bati',54.02,.261,5.30),('Štefánikova',-12.08,-.319,6.42)]:
        strip(label,[(x,z+gradient*(x-336)) for x in (326,346)],r,'R',east)
    strip('Jih',[(330,-132.9),(335.2,-133.53),(337.8,-134.31),(341.5,-135.92),(347,-139.5)],2.58,'R',east)
    strip('Parkoviště',[(334.53,133.53),(336.61,92.5)],1.9,'R',east)
    strip('Svit',[(59.67,149.25),(105.46,149.57)],1.96,'R',north)
    for x in (105.46,196.6,206.93,310.8):
        strip(f'Svit x={x}',[(x,144),(x,152)],1.30,'R',north)

    for name,z,direction in [('Centre',330,-1),('Slope',544,1)]:
        tile=tiles[name]
        x=384.9-(z-343.3)*.029
        cuts=section(tile,1,z+.005*direction,x-14,x+14)
        u,v,m=next(cut for cut in cuts if cut[0]<x<cut[1])
        mismatch=max(abs(u-(x-6.42)),abs(v-(x+6.42)))
        print(f'Gahurova z={z}: road ends {u:.3f}…{v:.3f}; deck edge delta {100*mismatch:.2f} cm')
        if m!='R' or mismatch>.05:failures.append(f'{name}: deck does not meet asphalt')
        for side in (-1,1):
            centre=x+side*8.17
            if not any(k=='P' and a<centre-1.6 and b>centre+1.6 for a,b,k in cuts):
                failures.append(f'{name}: disconnected deck pavement {side}')

    # Trace the footpaths beyond their mouths. The western one curves away
    # before the hill opens up; the eastern one turns around the junction.
    for name,points in [
        ('Centre',[(377,330),(377.2,324)]),
        ('Centre',[(393.5,330),(395,329.9),(397.5,329.5),(400,327.5),(402,325)]),
        ('Slope',[(370.91,544),(370.48,546),(369.41,548),(367.85,550),
                  (365.98,552),(363.96,554),(361.86,556),(360,558)]),
        ('Slope',[(387.25,544),(387.36,550),(388.25,558)])]:
        strip(f'{name} walk x={points[0][0]}',points,.43,'P',[(name,box(350,310,410,580))])
        path=LineString(points)
        for d in np.arange(0,path.length,.25):
            p=path.interpolate(d).coords[0]
            chart=tiles['Slope' if p[1]>=326 else 'Centre']
            if chart.surface(p)!=54:
                failures.append(f'{name}: walkway not on chart at {p} ({chart.surface(p)})')
                break
    # Player report 1. The lower hand-drawn wedge at x=185 used to create
    # a third strip of asphalt; the island cut diagonally across lane two.
    # Check every 25 cm station and both inside and outside edges.
    from shapely import Point, linestrings
    from joins import centre_corner,driveway_aprons
    from centre import CENTRE,read
    from slope import SLOPE
    fork=surface(tiles['Site'],'R',box(164,-3,216,32))
    edges=[]
    for x in np.arange(164.02,215.99,.25):
        rows=sorted([p.bounds[1::2] for p in get_parts(line_merge(fork.intersection(
            LineString([(x,-3),(x,32)])))) if p.length>.005])
        if len(rows)!=2:
            failures.append(f'Štefánikova: {len(rows)} lanes at x={x:.2f}');break
        edges.append([v for pair in rows for v in pair])
    if len(edges)>1:
        delta=np.max(np.abs(np.diff(edges,axis=0)))
        print(f'Štefánikova: {len(edges)} stations; max edge motion per 25 cm: {delta:.3f} m')
        if delta>.08:failures.append('Štefánikova: abrupt shoulder or island change')
    for x,z in [(142.07,10.01),(192.81,13.96)]:
        mast=Point(x,z).buffer(.12)
        if not surface(tiles['Site'],'C',mast).covers(mast):
            failures.append(f'Štefánikova: mast off refuge at {x}')
    strip('Štefánikova split',[(x,7.8-.03*(x-128)) for x in (145,216)],1.2,'R',east)
    strip('T. Bati split',[(x,9.3+.158*(x-128)) for x in (145,216)],.82,'R',east)

    # Player reports 2/3: traverse both sides of the short residential turn,
    # then the south side of Zarámí across its two actual service drives.
    city=[('Centre',box(570,170,730,270))]
    ways=read(CENTRE)[1]
    walk=centre_corner(ways)[1]
    strip('Centrum car park',walk,.62,'P',city)
    strip('Centrum frontage',ways[766709270][1][8:13],.72,'P',city)
    strip('Zarámí frontage',ways[766709270][1][:5],.72,'P',city)
    # Sample the usable part between the bay ends, not the terminal corner.
    from shapely.ops import substring
    axis=substring(LineString(ways[67413450][1][-3:]),2,84)
    strip('Zarámí parking',axis.offset_curve(3.76).coords,1.02,'T',city)
    curb=linestrings(tiles['Centre'].curbs)
    access=axis.offset_curve(2.6).buffer(.2)
    from shapely import intersects
    if intersects(curb,access).any():
        failures.append('Zarámí: curb sealing parking strip')

    # Cover every generated gate, including background ones without a chart.
    for name,data,extras in [('Centre',ways,[walk]),('Slope',read(SLOPE)[1],[])]:
        gates=list(driveway_aprons(data,extras))
        tile=tiles[name]
        curb=linestrings(tile.curbs)
        from shapely import distance
        if len(gates)<(14 if name=='Centre' else 18):
            failures.append(f'{name}: missing service gates')
        for q,_ in gates:
            pad=Point(q).buffer(.75)
            if not surface(tile,'P',pad).covers(pad) or distance(curb,Point(q)).min()<1.25:
                failures.append(f'{name}: unpaved or obstructed apron at {q}')
        print(f'{name}: checked {len(gates)} shared-node footway/service aprons')
    check_frontage(tiles,ways,failures)
    check_shopfronts(tiles["Centre"],ways,failures)
    if failures:raise SystemExit('FAIL: '+'; '.join(failures))
    print('PASS: shared grades, material boundaries, approach widths, deck and walks')

if __name__=='__main__':
    args=argparse.ArgumentParser()
    args.add_argument('--resources',type=Path,default=RES)
    check(args.parse_args().resources)
