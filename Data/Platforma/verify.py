"""Offline geometry validation of the two independently loadable ZCK1 seats."""
from hashlib import sha256
from math import isfinite, sqrt
from pathlib import Path
from struct import iter_unpack, unpack_from

RES = Path(__file__).resolve().parents[2] / 'District' / 'Assets' / 'Resources'
total = 0
for name in ('PlatformSeatOchre', 'PlatformSeatSmoke'):
    data=(RES / (name+'.bytes')).read_bytes()
    sig, n, k=unpack_from('<4sii',data)
    assert sig==b'ZCK1' and 3<=n<=1900 and k%3==0 and 3<=k<=2050
    assert len(data)==12+32*n+4*k
    verts=list(iter_unpack('<6fBBBBf',data[12:12+32*n]))
    faces=list(iter_unpack('<3i',data[12+32*n:]))
    for pos in verts:
        x,y,z,nx,ny,nz,r,g,b,mat,lighting=pos
        assert all(map(isfinite,pos)), (name,pos)
        assert abs(x)<=.500001 and abs(z)<=.500001 and .0689<=y<=.431, (name,pos)
        assert .98<=nx*nx+ny*ny+nz*nz<=1.02 and lighting==0 and mat in (8,10), (name,pos)
    for axis in (0,2):
        extent=max(v[axis] for v in verts)-min(v[axis] for v in verts)
        assert abs(extent-1)<1e-5, (name,axis,extent)
    for tri in faces:
        assert len(set(tri))==3 and all(0<=i<n for i in tri)
        a,b,c=(verts[i] for i in tri)
        u,v=([p[j]-a[j] for j in range(3)] for p in (b,c))
        cross=[u[(i+1)%3]*v[(i+2)%3]-u[(i+2)%3]*v[(i+1)%3] for i in range(3)]
        length=sqrt(sum(t*t for t in cross))
        assert length>2e-10
        assert all(sum(x*y for x,y in zip(cross,verts[i][3:6]))/length>.97 for i in tri), (name,tri,'winding')
    print(f'{name}: 1.000 × 1.000 m; {n:,} vertices / {len(faces):,} triangles; sha256 {sha256(data).hexdigest()}')
    total+=len(data)
assert total<130000, total
print(f'PASS: valid material, shape, normals and indices; {total:,} bytes in both variants')

# Compare against the actual baked North tile, not a hand-entered plan square.
import sys
sys.path.insert(0,str(RES.parents[2]/'Data'/'Shopfronts'))
from lot import Tile
north=Tile('North',True)
def covers(points,x,z):
    for (a,b),(c,d),(e,f) in zip(points[::3],points[1::3],points[2::3]):
        if not min(a,c,e)-1e-5<=x<=max(a,c,e)+1e-5 or not min(b,d,f)-1e-5<=z<=max(b,d,f)+1e-5:
            continue
        signs=((c-a)*(z-b)-(d-b)*(x-a),(e-c)*(z-d)-(f-d)*(x-c),
               (a-e)*(z-f)-(b-f)*(x-e))
        if min(signs)>=-1e-5 or max(signs)<=1e-5:return True
    return False

# These independent fixtures deliberately pin the approved grouping.
all_seats=((164.85,243.45),(167.33,243.45),(166.11,245.71))
import re
runtime=(RES.parent/'Scripts'/'PlatformaSeats.cs').read_text()
plan=runtime.split('platformSeatPlan={',1)[1].split('};',1)[0]
assert tuple(tuple(map(float,p)) for p in re.findall(r'new\(([\d.]+)f,([\d.]+)f\)',plan))==all_seats
for x,z in all_seats:
    levels=[]
    for i in (-.5,0,.5):
        for j in (-.5,0,.5):
            assert covers(north.layers[1],x+i,z+j), (x,z,i,j,'not paved in visual mesh')
            levels.append(north.grade(x+i,z+j))
    assert max(levels)-min(levels)<.035 and abs(north.grade(x,z)+4.60)<.01, (x,z,levels)
    assert 249.6-z-.5>=3.3, (x,z,'unprogrammed central clearance')
    assert all((xx-x)**2+(zz-z)**2>9 for xx,zz in north.seats+north.trees)
print('PASS: all three site footprints are paved and level; >3.3 m from the through-walk axis; no mapped seat/tree overlaps')
