"""Exact X/Z overlaps of the Okružní finish, trim, and baked terrain triangles."""
from pathlib import Path
import re
import numpy as np
from shapely import STRtree, area, get_coordinates, intersection, linestrings, polygons


def difference(xz, t, plane, points):
    """Height of a planar triangle at known contained points."""
    a, b, c = np.moveaxis(xz[t], 1, 0)
    v, w, p = b-a, c-a, points-a
    cross = lambda x, y: x[:,0]*y[:,1]-x[:,1]*y[:,0]
    denom = cross(v,w)
    ya, yb, yc = plane[t].T
    return ya + (yb-ya)*cross(p,w)/denom + (yc-ya)*cross(v,p)/denom


def measure(field, ground, grid, columns, rows, lift, skirt, stripe=0):
    # Reproduce the mesh winding and shared stations in OkruzniPitchSurface.
    # A paint band is two split columns, never a coplanar second strip.
    corners = np.asarray(field,dtype=np.float32)
    a, b, c, d = corners
    half = np.float32(stripe)/(np.linalg.norm(b-a)+np.linalg.norm(c-d))
    stations = np.linspace(0,1,columns+1,dtype=np.float32)
    if stripe:
        stations = np.sort(np.append(stations,np.array([.5-half,.5+half],dtype=np.float32)))
    v = np.linspace(0,1,rows+1,dtype=np.float32)
    s = stations[:,None]*(b-a)+a
    t = stations[:,None]*(c-d)+d
    co = s[:,None,:]+v[None,:,None]*(t-s)[:,None,:]
    cells = np.stack([co[:-1,:-1],co[1:,:-1],co[1:,1:],co[:-1,1:]],axis=2).reshape(-1,4,2)
    mesh = cells[:,[[0,1,2],[0,2,3]],:].reshape(-1,3,2).astype(float)
    outline = np.concatenate((co[:,0,:],co[-1,1:,:],co[-2::-1,-1,:],co[0,-2::-1,:]))
    edges = np.stack((outline[:-1],outline[1:]),axis=1).astype(float)
    assert np.array_equal(outline[0],outline[-1])
    y = np.array([grid(p) for p in mesh.reshape(-1,2)]).reshape(-1,3)
    y += lift
    plane = np.array([grid(p) for p in ground.reshape(-1,2)]).reshape(-1,3)
    plane += .10 # default lift of SurveyTile's Ground vertices
    G, P = polygons(ground), polygons(mesh)
    tree = STRtree(G)
    i,j = tree.query(P,predicate='intersects')
    overlap = intersection(P[i],G[j])
    p,k = get_coordinates(overlap,return_index=True)
    h = difference(mesh,i[k],y,p)-difference(ground,j[k],plane,p)
    assert len(p)>10000 and np.all(np.isfinite(h))
    # Area gets measured across all footprint triangles; sampling only
    # their own corners cannot detect the original inverted diamonds.
    assert abs(area(P).sum()-area(overlap).sum()) < .007
    line = co[len(stations)//2,-1,:]-co[len(stations)//2,0,:]
    painted = 0.0
    if stripe:
        col = len(stations)//2
        painted = area(P[2*rows*(col-1):2*rows*(col+1)]).sum()/np.linalg.norm(line)
        assert abs(painted-stripe)<.005
    if skirt is not None:
        i,j = tree.query(linestrings(edges),predicate='intersects')
        xy,k = get_coordinates(intersection(linestrings(edges)[i],G[j]),return_index=True)
        start,end = np.moveaxis(edges[i[k]],1,0)
        run = end-start
        along = np.sum((xy-start)*run,axis=1)/np.sum(run*run,axis=1)
        bottom = np.array([grid(x) for x in start])*(1-along)+np.array([grid(x) for x in end])*along
        rendered = difference(ground,j[k],plane,xy)
        embed, rise = rendered-bottom-skirt, bottom+lift-rendered
        assert np.min(embed)>.12,(np.min(embed),xy[np.argmin(embed)])
        assert np.min(rise)>.015 and np.max(rise)<.14,(np.min(rise),np.max(rise))
        print(f'Pitch edge: {len(edges)} continuous spans; lip {min(rise)*1000:.1f}…{max(rise)*1000:.1f} mm,'
              f' trim seated ≥{min(embed)*1000:.1f} mm into the old surface.')
    return len(mesh),len(p),float(h.min()),float(h.max()),p[h.argmin()],float(painted)


def verify_pitch(field, west, apron, east):
    # The modern terrain is loaded over the equal-height S1 rows. Which
    # ground renderer owns each point still comes from the actual mesh.
    x0,z0 = field.min(axis=0)-.02
    x1,z1 = field.max(axis=0)+.02
    ground = np.concatenate([t[(t[:,:,0].min(axis=1)<=x1)&(t[:,:,0].max(axis=1)>=x0)&
                            (t[:,:,1].min(axis=1)<=z1)&(t[:,:,1].max(axis=1)>=z0)]
                             for pack in (west,apron,east) for t in pack.layers])
    # TerrainHeight uses the same piecewise diagonal in its shared grade.
    def grid(p):
        return (east if p[0]>=808 else west).height(p)
    source=(Path(__file__).resolve().parents[2]/'District/Assets/Scripts/OkruzniArt.cs').read_text()
    def number(name,cast):
        value=re.search(r'\b'+name+r'=(-?[0-9.]+)',source).group(1)
        return cast(value)
    columns,rows,split=(number(n,int) for n in ('PitchColumns','PitchRows','PitchSubdivision'))
    lift,skirt,paint=(number(n,float) for n in ('PitchLift','PitchEdgeBottom','PitchStripeWidth'))
    old = measure(field,ground,grid,columns,rows,.147,None)
    now = measure(field,ground,grid,columns*split,rows*split,lift,skirt,paint)
    assert now[0]<7000 and now[2]>.015 and now[3]<.20,now
    print(f'Pitch old: minimum gap {old[2]*1000:.1f} mm at {old[4]}.')
    print(f'Pitch fixed: {now[0]} top faces, {now[1]} exact overlap vertices, gap {now[2]*1000:.1f}…{now[3]*1000:.1f} mm.')
    print(f'Pitch stripe: {now[5]*1000:.1f} mm wide, shares the top-face tessellation.')
