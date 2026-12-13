"""Static regression check of the shipped TextAssets; plain Python, no Blender."""
from math import hypot, isfinite
from struct import iter_unpack, unpack_from
from kit import PAINT, STONE, RESOURCES, Site
from cycle_lanes import WEST, EAST, WEST_CROSS, EAST_CROSS, CYCLE, SETT, BED, PALE, STOPWHITE, cross
from breznicka_alignment import (WEST_JOIN, EAST_JOIN, MARK_HALF, MARK_OFFSET,
                                 middle, stations)



def in_receiver(tri, x, z):
    # Float32 rounding at a cut seam can move the vertex by a few µm.
    d = [cross(a,b,(x,z)) for a,b in zip(tri[-1:]+tri[:-1],tri)]
    return min(d) >= -5e-5 or max(d) <= 5e-5


def local_faces(site, layer, limits):
    x0,z0,x1,z1 = limits
    g = site.ground[layer]
    return [g[i:i+3] for i in range(0,len(g),3)
            if all(x0 < x < x1 and z0 < z < z1 for x,z in g[i:i+3])
            or (min(x for x,z in g[i:i+3]) <= x1 and max(x for x,z in g[i:i+3]) >= x0
                and min(z for x,z in g[i:i+3]) <= z1 and max(z for x,z in g[i:i+3]) >= z0)]


def cycle_kind(vertex):
    x,y,z,nx,ny,nz,r,g,b,kind,_ = vertex
    colour = (r<<16)|(g<<8)|b
    if not (73.19 <= x <= 166.92 and -21.76 < z < -11.34 and ny > .70):
        return None
    if kind == STONE and colour in (CYCLE,SETT,BED,0x918b84,0xb7b0a6):
        return 'path'
    if kind == PAINT and colour == PALE[0]:
        return 'path'
    if kind == PAINT and colour == STOPWHITE[0]:
        return 'road'
    return None


def inspect_cycle_mesh(site, vertices, faces, path, road):
    from collections import Counter
    types, bars = Counter(), Counter()
    spans = {'west':[], 'east':[]}
    dark,mark_rows = [],[[],[]]
    for face in faces:
        points = [vertices[n] for n in face]
        where = cycle_kind(points[0])
        if where is None:
            continue
        mx,my,mz = (sum(p[i] for p in points)/3 for i in (0,1,2))
        mesh = path if where == 'path' else road
        types[where] += 1
        # Every vertex, edge midpoint and triangle centre has a proper
        # multilayer receiver. These samples exclude grassy slivers and
        # enforce grade both inside a cell and across the outer kerb.
        samples = [(mx,my,mz)] + [p[:3] for p in points] + [
            tuple((a[i]+b[i])*.5 for i in range(3)) for a,b in zip(points[-1:]+points[:-1],points)]
        for x,y,z in samples:
            assert any(in_receiver(tri,x,z) for tri in mesh), (where,x,z)
            assert .1088 < y-site.grade(x,z) < .1242, (where,y-site.grade(x,z))
        if where == 'road':
            error=max(abs(abs(z-middle(x))-MARK_OFFSET)-MARK_HALF for x,y,z in samples)
            assert error < .003, ('paint tangent leaves its stripe',error,points)
            assert all(116.98 < p[0] < 138.05 for p in points)
            mark_rows[int(mz>middle(mx))].extend(p[0] for p in points)
            continue
        axis,key,crossing = (WEST,'west',WEST_CROSS) if mx<120 else (EAST,'east',EAST_CROSS)
        if points[0][9] == STONE:
            spans[key].extend(p[0] for p in points)
            if points[0][6:9] == ((CYCLE>>16)&255,(CYCLE>>8)&255,CYCLE&255):
                dark.append([(x,z)for x,y,z,*_ in points])
            continue
        def lateral(x,z):
            (a,b),(c,d) = next((p,q) for p,q in zip(axis,axis[1:]) if x <= q[0]+1e-4)
            return z-(b+(d-b)*(x-a)/(c-a))
        assert all(-1.280 < lateral(x,z) < .252 for x,y,z,*_ in samples), (key,mx,mz)
        if abs(mx-crossing)<.64:
            v = lateral(mx,mz)
            i = 0 if -1.18 < v < -.681 else 1 if -.416 < v < .074 else None
            assert i is not None, ('paint over cycle centre gap or footway', key,mx,mz,v)
            bars[key,i] += 1
    assert types['road'] >= 80 and types['path'] >= 800 and len(bars) == 4 and min(bars.values()) >= 2
    for key,extent in [('west',(74,117)),('east',(141,165))]:
        assert min(spans[key]) < extent[0] and max(spans[key]) > extent[1]
    print(f'Březnická cycle seams: {types["path"]} fitted path triangles, {types["road"]} road inserts, 2+2 short bands; no paint on footway')
    prove_continuous(site, path, road, dark, mark_rows)


def hits(tris,x,z):
    return any(in_receiver(t,x,z) for t in tris)

def sample_route(points, spacing=.092):
    for (a,b),(c,d) in zip(points,points[1:]):
        n=max(1,int(hypot(a-c,b-d)/spacing)+1)
        for k in range(n):
            t=k/n
            yield a+t*(c-a),b+t*(d-b)
    yield points[-1]

def square_gap(p,a,b):
    dx,dz=b[0]-a[0],b[1]-a[1]
    u,v=p[0]-a[0],p[1]-a[1]
    t=max(0,min(1,(u*dx+v*dz)/(dx*dx+dz*dz)))
    return (u-t*dx)**2+(v-t*dz)**2

def prove_continuous(site, foot, road, dark, mark_rows):
    # Pack-to-pack proof on the real triangles, not the chart.
    curbs=[(a,b)for a,b in site.curbs if max(a[0],b[0])>111 and min(a[0],b[0])<144 and
            max(a[1],b[1])>-17.6 and min(a[1],b[1])<-13.5 and hypot(a[0]-b[0],a[1]-b[1])>.001]
    def mid(x):
        if x<WEST_JOIN:
            a,b=WEST[1:3]
        elif x>EAST_JOIN:
            a,b=EAST[1:3]
        else:
            return middle(x)
        return a[1]+(b[1]-a[1])*(x-a[0])/(b[0]-a[0])-.5115
    lanes,minimum = 0,100
    xs = list(stations(108,144.6,.096))
    for offset in (-.62,-.31,0,.31,.62):
        phases=[]
        previous=None
        for x in xs:
            z=mid(x)+offset
            p=x,z
            asphalt=hits(road,*p)
            if not asphalt:
                assert hits(foot,*p),('GRASS IN BIKE TRACE',p)
                assert hits(dark,*p),('DARK PATH ENDS BEFORE ROAD',p)
            if not phases or phases[-1]!=asphalt:phases.append(asphalt)
            grade=site.grade(*p)
            if previous is not None:assert abs(grade-previous)<.028,('step along bike trace',x,z)
            previous=grade
            if 114<x<139:
                clearance=min(square_gap(p,a,b) for a,b in curbs)**.5
                minimum=min(minimum,clearance)
                assert clearance>.111,('CURB IN BIKE TRACE',x,z,clearance)
            lanes+=1
        assert phases==[False,True,False],('disconnected receivers',offset,phases)
    for i,side in enumerate((-MARK_OFFSET,MARK_OFFSET)):
        supported=[x for x in xs if hits(road,x,mid(x)+side)]
        marks=sorted(mark_rows[i])
        assert supported and marks and marks[0]-supported[0]<1.08 and supported[-1]-marks[-1]<1.08
        assert max(b-a for a,b in zip(marks,marks[1:]))<.93
    # The short documented crossing bands lead from their real branches
    # onto the adjacent pale side of each combined path. Not road zebra.
    for a,b,c in (((101.33,-16.80),WEST[1],(103.7,-12.97)),
                  ((149.51,-18.54),EAST[2],(152.77,-12.52))):
        observed=[(x,z)for x,z in sample_route((a,b,c))]
        assert all(hits(foot,x,z) for x,z in observed), ('short branch disconnected',b)
        inside=[hits(dark,x,z)for x,z in observed]
        assert inside[0] is False and inside[-1] is False and any(inside),('short branch never crosses bicycle strip',b)
    print(f'PASS continuous Březnická: {lanes} packed samples over 36.6 m, 5 traces, minimum curb clearance {minimum:.3f}m; 2 connected short crosswalks. Two asphalt dash rows reach both mouths.')



def contains(ring, x, z):
    inside = False
    a, b = ring[-1]
    for c, d in ring:
        if (b > z) != (d > z) and x < a + (z-b)*(c-a)/(d-b):
            inside = not inside
        a, b = c, d
    return inside


def check(site, name, crossings, roofs):
    data = (RESOURCES / (name+'.bytes')).read_bytes()
    magic, n, k = unpack_from('<4sii', data)
    assert magic == b'ZCK1' and 0 < n < 65535 and k%3 == 0
    assert len(data) == 12+32*n+4*k
    vertices = list(iter_unpack('<ffffffBBBBf', data[12:12+32*n]))
    seen, seen_roofs, panes = set(), set(), set()
    # Ordinary zebra checks stay independent of the side cycle approaches.
    lanes = {}
    for u,v in crossings:
        g = site.ground[1]
        lanes[u,v] = [g[i:i+3] for i in range(0,len(g),3)
                      if abs(g[i][0]-u) < 17 and abs(g[i][1]-v) < 12]
    for x, y, z, nx, ny, nz, r, g, b, kind, glow in vertices:
        assert all(map(isfinite,(x,y,z,nx,ny,nz,glow)))
        assert -124 <= x <= 334 and -150 <= z <= 145 and -5 <= y <= 67
        assert z >= -22 or x >= 86
        assert abs(hypot(nx,ny,nz)-1) < .001
        assert kind in (0,2,3,4,8,11) and 0 <= glow <= 1
        # The visual mesh must not cut through the sloping road.
        near = [(a,b) for a,b in crossings if abs(a-x)<9.5 and abs(b-z)<2.8]
        if name == 'DistrictKit' and cycle_kind((x,y,z,nx,ny,nz,r,g,b,kind,glow)) is not None:
            continue
        if near:
            lift = y-site.grade(x,z)
            assert .105 < lift < .141 and ny > .70, (x,z,lift,ny)
            if kind == PAINT:
                assert abs(lift-.121) < .00001
                assert any(contains(tri,x,z) for tri in lanes[near[0]]), (x,z)
                seen.add(near[0])
        elif name == 'CornerKit' and z < 46:
            assert -110.1 < x < -84.99 and 44.4 < z < 45.6
            # At least one real warm recess in each of the four elevations of interest.
            if glow >= .5:
                panes.add(round(y))
        else:
            ids = [way for way,h,ring,_ in site.parcels if way in roofs
                   and h-.04 < y < h+1.5 and contains(ring,x,z)]
            assert len(ids)==1, ('unattached detail',x,y,z)
            seen_roofs.update(ids)
    assert seen == set(crossings) and seen_roofs == set(roofs)
    if name == 'CornerKit':
        assert len(panes) >= 4
    indices = set()
    faces = list(iter_unpack('<iii', data[12+32*n:]))
    for i, j, l in faces:
        assert 0 <= min(i,j,l) and max(i,j,l) < n
        indices.update((i,j,l))
        a,b,c = vertices[i],vertices[j],vertices[l]
        assert a[3:] == b[3:] == c[3:], 'mixed normals/materials'
        if a[9] == PAINT and cycle_kind(a) is None:
            x,y,z = ((a[q]+b[q]+c[q])/3 for q in range(3))
            assert abs(y-site.grade(x,z)-.121) < .00001
        u,v,w = (b[q]-a[q] for q in range(3))
        p,q,r = (c[t]-a[t] for t in range(3))
        normal = (v*r-w*q,w*p-u*r,u*q-v*p)
        area2 = hypot(*normal)
        assert area2 > 1e-8
        dot = sum(k*s for k,s in zip(normal,a[3:6])) / area2
        assert dot > .999, ('incorrect winding/normal',dot,a,b,c)
    assert len(indices) == n
    if name == 'DistrictKit':
        inspect_cycle_mesh(site, vertices, faces, local_faces(site,3,(72,-23,167,-11)),
                            local_faces(site,1,(116,-18,139,-13)))
    print(f'{name}: {n} vertices, {k//3} triangles, {len(seen)} crossings, {len(seen_roofs)} roofs OK')


if __name__ == '__main__':
    site = Site()
    check(site,'CornerKit',[(-90.1,16.7)],[55729300])
    check(site,'DistrictKit',[(105.4,95),(120,-12),(137,-12)],
          [34334173,55729298,55729307,55729303,55729297,67145110,71289004,33903934,33903936])
