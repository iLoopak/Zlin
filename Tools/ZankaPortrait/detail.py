"""Small volumes. All guides follow the motion of the same CC0 facial loops."""
from sculpt import (np, pi, sin, cos, sqrt, abs, gauss, clamp, fade, rgb, mix, unit,
                    section, sculpt, Part, join, skin, normals, quads, CubicSpline)
from scipy.spatial import cKDTree


class Project:
    """Front-most hit from the original mesh. No photographed RGB or depth data."""
    def __init__(self,v,f):
        tri=v[f]
        tri=tri[np.all(tri[:,:,2]>32,axis=1)]
        self.index=cKDTree(tri[:,:,:2].mean(axis=1))
        self.a=tri[:,0]
        self.b=tri[:,1]-self.a
        self.c=tri[:,2]-self.a

    def depth(self,x,y):
        query=np.column_stack((x,y))
        _,i=self.index.query(query,k=96)
        a,b,c=self.a[i],self.b[i],self.c[i]
        p=query[:,None,:]-a[:,:,:2]
        det=b[:,:,0]*c[:,:,1]-b[:,:,1]*c[:,:,0]
        with np.errstate(divide='ignore',invalid='ignore'):
            u=(p[:,:,0]*c[:,:,1]-p[:,:,1]*c[:,:,0])/det
            v=(b[:,:,0]*p[:,:,1]-b[:,:,1]*p[:,:,0])/det
        return np.where((u>=0)&(v>=0)&(u+v<=1),a[:,:,2]+b[:,:,2]*u+c[:,:,2]*v,-200).max(axis=1)

    def skin(self,x,y,offset=0):
        z=self.depth(x,y)
        assert np.min(z)>0
        return sculpt(np.c_[x,y,z+offset])


def strip(name,x,y,z,c,m=17,reverse=False,fn=None):
    v=np.stack([x,y,z],axis=-1).reshape(-1,3)
    f=quads(*x.shape)
    if reverse:f=f[:,::-1]
    if fn is not None:v=fn(v)
    return Part(name,v,f,c,m)


def tube(name,points,radius,pigment,sides=5,aspect=1.,axis=(0,0,1),fn=None,m=15):
    p=np.asarray(points)
    tangent=unit(np.gradient(p,axis=0))
    N=unit(np.cross(tangent,np.asarray(axis)+np.array([.00003,.00001,.00001])))
    B=unit(np.cross(tangent,N))
    a=2*pi*np.arange(sides)/sides
    r=np.broadcast_to(radius,len(p)).reshape(-1,1,1)
    v=(p[:,None,:]+r*(N[:,None,:]*cos(a)[None,:,None]+B[:,None,:]*sin(a)[None,:,None]*aspect)).reshape(-1,3)
    f=quads(len(p),sides,True)
    base=np.broadcast_to(rgb(pigment).reshape(-1,1,3),(len(p),sides,3))
    if fn is not None:v=fn(v)
    return Part(name,v,f,base,m)


def eyes(side,fine):
    # The original asset's iris is not used. Shape the sclera to the bony
    # socket, then set the same sideward glance on both globes.
    eye=[]
    cx,cy=side*33.,113.2
    def bulge(x,y):
        d=((x-cx)/16.5)**2+((y-cy)/14.15)**2
        return 78.26+11.68*sqrt(np.maximum(.001,1.-d))-.105*side*(x-cx)
    u=np.linspace(-15.9,15.9,38 if fine else 24)
    v=np.linspace(-8.6,8.6,23 if fine else 14)
    x,y=np.meshgrid(u+cx,v+cy)
    z=bulge(x,y)
    outer=abs(x-cx)/14
    occlusion=.38*outer**2+.65*fade(y,114,119)+.24*fade(y,111,106)
    white=mix(0xd3c2a8,0x62322a,occlusion)
    white=mix(white,0xa65847,fade(-side*(x-cx),8,13)*.92)
    eye.append(strip('Skléra',x,y,z,white,fn=sculpt))
    center=cx-4.92-side*.27
    high=cy+1.47
    def spot(dx,dy,rad,palette,offset,n):
        rr,angle=np.meshgrid([k[0] for k in palette],np.linspace(0,2*pi,n),indexing='ij')
        px=dx+center+rad*.932*rr*cos(angle)
        py=dy+high+rad*rr*sin(angle)
        pz=bulge(px,py)+offset+.55*gauss(rr/.81)
        cols=np.broadcast_to(np.array([rgb(k[1]) for k in palette])[:,None,:],(*rr.shape,3))
        if rad>3:
            hue=.49*(sin(angle*19)+cos(angle*13))*gauss((rr-.69)/.17)
            cols=mix(cols,0x949965,.26*hue)
            cols=mix(cols,0x251712,.53*fade(py,high,high+3))
        return strip('Duhovka',px,py,pz,cols,reverse=True,fn=sculpt)
    eye.append(spot(0,0,6.18,[(.004,'211713'),(.442,'1a120f'),(.498,'1e1411'),(.526,'70442b'),(.636,'985d36'),(.735,'796340'),(.844,'655a39'),(.878,'4a3e26'),(.934,'35251e'),(1,'211513')],.19,40 if fine else 24))
    for dx,dy,rad,color in [(-1.75,1.9,.95,0xfff1de),(.38,2.4,.31,0xffe6c8),(2.6,-2.62,.45,0xc3b89f)]:
        eye.append(spot(dx,dy,rad,[(.01,color),(.9,color),(1,0x8c7c62)],.78,10 if fine else 7))
    return eye


def freckles(obj,fine):
    # Dispersed groups with uneven pigment and size. Tiny flattened gaskets,
    # tangent to their host triangle; no scattered spherical studs.
    rng=np.random.default_rng(815)
    points=[(-45,80,.97),(-48,84,.58),(-32,96,.86),(-27,65,.58),
            (38,81,1.14),(54,87,.67),(43,91,.83),(3,97,.58),(49,132,.72)]
    for k in range(107 if fine else 33):
        x=rng.uniform(-56,56)
        y=rng.normal(88,8.35) if abs(x)>19 else rng.normal(94,4)
        if 62<y<100:
            points.append((x,y,rng.uniform(.22,.85)))
    x,y,r=np.array(points).T
    # Positions and normals come from the shaped mesh itself.
    c=obj.skin(x,y)
    dx=obj.skin(x+.32,y)-obj.skin(x-.32,y)
    dy=obj.skin(x,y+.32)-obj.skin(x,y-.32)
    n=unit(np.cross(dx,dy))
    dx=unit(dx)
    dy=unit(np.cross(n,dx))
    a=np.linspace(0,2*pi,7,endpoint=False)
    dis=dx[:,None,:]*cos(a)[None,:,None]+dy[:,None,:]*sin(a)[None,:,None]*.82
    centers=c+.09*n
    v=centers[:,None,:]+dis*r[:,None,None]
    v=np.concatenate((centers[:,None,:],v),axis=1)
    f=np.c_[np.zeros(7,dtype=int),np.arange(1,8),np.roll(np.arange(1,8),-1)]
    f=(f[None,:,:]+(8*np.arange(len(c)))[:,None,None]).reshape(-1,3)
    col=mix(0xb26945,0xc88759,rng.uniform(0,1,len(c)))
    col=np.repeat(col[:,None,:],8,axis=1)
    col[:,0,:]*=.86
    return [Part('Pihy',v,f,col,n=np.repeat(n,8,axis=0))]


def detail(source,fine=True):
    geo=np.load(source)
    obj=Project(geo['v'],geo['f'])
    # A quiet, closed expression. The shallow curved backing sits inside
    # the lip seam, preventing a one-pixel glimpse of the background.
    u,v=np.meshgrid(np.linspace(-25,25,26),np.linspace(-1,1,7))
    close=46.-.003*u*u+v*7
    parts=[strip('Retní štěrbina',u,close,96.-.013*u*u,0x31171a,fn=sculpt)]
    for side in (-1,1):
        parts.extend(eyes(side,fine))
        # Eyelid and lashes follow the actual upper orbital fold.
        guide=np.array([[19.,111.75,87.6],[22,114.3,88.4],[26,117.7,89.7],[29,119.35,90.13],
                        [33,119.8,90.55],[36,119.5,90.13],[39,118.6,88.75],[43,116.3,86.9],
                        [45,114.3,84.8],[47,112.9,83.4],[50,113.5,81.1],[52,114.4,79]])
        t=np.linspace(0,1,40 if fine else 25)
        xyz=CubicSpline(np.linspace(0,1,len(guide)),guide)(t)
        xyz[:,0]*=side
        parts.append(tube('Horní řasa',xyz,(.22+1.07*clamp(sin(t*pi))**.61)*fade(t,1,.75)+.047,
                           0x321f1b,7 if fine else 4,.71,fn=sculpt))
        if fine:
            for j in range(13,34):
                t=np.linspace(0,1,5)
                p=xyz[j]+np.c_[side*(1.+j*.064)*t,2.34*t*t+.48*t,1.3*t]
                parts.append(tube('Řasa',p,.246-.215*t,0x39211a,3,fn=sculpt))
        # Individual shape, slipped arch and narrower tail on the gazing side.
        t=np.linspace(0,1,34 if fine else 22)
        brow=13+45*t
        center=section(t,[0,.25,.58,.77,1],[130.4,133.,135.7,134.25,128.8])
        center+=side*(.4+1.22*sin(t*pi))
        thick=section(t,[0,.08,.28,.59,.79,1],[1.15,3.82,3.79,3.2,2.05,.12])
        u=np.linspace(-1.,1.,7 if fine else 4)
        x=side*np.broadcast_to(brow[None,:],(len(u),len(t)))
        y=center+u[:,None]*thick
        z=obj.depth(x.ravel(),y.ravel()).reshape(x.shape)+.36+.84*(1-u[:,None]**2)
        color=mix(0x472a20,0x88513a,.38*abs(u[:,None])+.24*t[None,:])
        color=mix(color,0xac7457,.53*fade(t,.12,0)[None,:]+.25*abs(u[:,None])**3)
        parts.append(strip('Obočí',x,y,z,color,15,side<0,sculpt))
        if fine:
            for j in range(31):
                tt=j/33
                x0=13.+45*tt
                u=np.linspace(0,1,4)
                bx=side*(x0+(2+3.1*tt)*u)
                by=np.interp(tt,t,center)-np.interp(tt,t,thick)*(.45+.44*sin(j*13.8))
                by=by+u*(8.4-7.9*tt-6.1*tt*tt)+1.2*sin(pi*u)
                p=obj.skin(bx,by,.78+.52*sin(pi*u))
                parts.append(tube('Tah štětce',p,.36-.33*u,0x523024 if j%3 else 0x42241b,3))
        # Antiqued brass, studs on the left and a small asymmetric hoop.
        a=np.linspace(0,2*pi,26 if fine else 15)
        ring=np.c_[(74.2+3.1*cos(a))*side,56.6+9.2*sin(a),10.2+6.6*cos(a)]
        col=mix(0x773f1e,0xe89b41,.44+.49*cos(a*2.6-.7))
        parts.append(tube('Náušnice',ring,1.14,col,6 if fine else 4,m=8))
        if side<0:
            stud=np.c_[-75.8+1.64*cos(a),67.2+1.65*sin(a),np.full(len(a),15.1)]
            parts.append(tube('Puzetka',stud,1.2,0xad6d3d,4,m=8))
    parts.extend(freckles(obj,fine))
    return join('02 — Pohled',parts)
