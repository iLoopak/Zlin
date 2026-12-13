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
    if failures:raise SystemExit('FAIL: '+'; '.join(failures))
    print('PASS: shared grades, material boundaries, approach widths, deck and walks')

if __name__=='__main__':
    args=argparse.ArgumentParser()
    args.add_argument('--resources',type=Path,default=RES)
    check(args.parse_args().resources)
