"""Static regression check of the shipped TextAssets; plain Python, no Blender."""
from math import hypot, isfinite
from struct import iter_unpack, unpack_from
from kit import PAINT, RESOURCES, Site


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
    for x, y, z, nx, ny, nz, r, g, b, kind, glow in vertices:
        assert all(map(isfinite,(x,y,z,nx,ny,nz,glow)))
        assert -124 <= x <= 340 and -150 <= z <= 145 and -5 <= y <= 67
        assert abs(hypot(nx,ny,nz)-1) < .001
        assert kind in (0,2,3,4,8,11) and 0 <= glow <= 1
        # The visual mesh must not cut through the sloping road.
        near = [(a,b) for a,b in crossings if abs(a-x)<9.5 and abs(b-z)<2.8]
        if near:
            lift = y-site.grade(x,z)
            assert .105 < lift < .141 and ny > .70, (x,z,lift,ny)
            if kind == PAINT:
                assert abs(lift-.121) < .00001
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
    for i, j, l in iter_unpack('<iii', data[12+32*n:]):
        assert 0 <= min(i,j,l) and max(i,j,l) < n
        indices.update((i,j,l))
        a,b,c = vertices[i],vertices[j],vertices[l]
        assert a[3:] == b[3:] == c[3:], 'mixed normals/materials'
        u,v,w = (b[q]-a[q] for q in range(3))
        p,q,r = (c[t]-a[t] for t in range(3))
        normal = (v*r-w*q,w*p-u*r,u*q-v*p)
        area2 = hypot(*normal)
        assert area2 > 1e-8
        dot = sum(k*s for k,s in zip(normal,a[3:6])) / area2
        assert dot > .999, ('incorrect winding/normal',dot,a,b,c)
    assert len(indices) == n
    print(f'{name}: {n} vertices, {k//3} triangles, {len(seen)} crossings, {len(seen_roofs)} roofs OK')


if __name__ == '__main__':
    site = Site()
    check(site,'CornerKit',[(-90.1,16.7)],[55729300])
    check(site,'DistrictKit',[(105.4,95),(103.2,-13.7),(120,-12),(137,-12)],
          [34334173,55729298,55729307,55729303,55729297,67145110,71289004,33903934,33903936])
