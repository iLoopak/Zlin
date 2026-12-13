"""Static regression check of the shipped TextAssets; plain Python, no Blender."""
from math import hypot, isfinite
from struct import iter_unpack, unpack_from
from kit import PAINT, STONE, RESOURCES, Site
from cycle_lanes import WEST, EAST, WEST_CROSS, EAST_CROSS, CYCLE, SETT, BED, PALE, STOPWHITE, cross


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
            assert all((abs(p[2]+14.61) <= .1771 or abs(p[2]+16.13) <= .1771) for p in points)
            assert all(118.36 < p[0] < 137.56 for p in points)
            continue
        axis,key,crossing = (WEST,'west',WEST_CROSS) if mx<120 else (EAST,'east',EAST_CROSS)
        assert not 118.83 < mx < 137.27
        if points[0][9] == STONE:
            spans[key].extend((p[0] for p in points))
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
                            local_faces(site,1,(118,-18,139,-13)))
    print(f'{name}: {n} vertices, {k//3} triangles, {len(seen)} crossings, {len(seen_roofs)} roofs OK')


if __name__ == '__main__':
    site = Site()
    check(site,'CornerKit',[(-90.1,16.7)],[55729300])
    check(site,'DistrictKit',[(105.4,95),(120,-12),(137,-12)],
          [34334173,55729298,55729307,55729303,55729297,67145110,71289004,33903934,33903936])
