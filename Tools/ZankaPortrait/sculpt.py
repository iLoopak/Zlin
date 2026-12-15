"""Shape and pigment for a single fictional speaker. Coordinates: mm in face space.
X right in a portrait, Y up, Z forward. The final baker converts to the Unity rig.
No paint sampled from photos, the dialogue portrait or other game characters.
"""
import numpy as np
from numpy import pi, exp, sin, cos, sqrt, abs
from scipy.interpolate import CubicSpline, PchipInterpolator

def clamp(t):
    return np.clip(t,0.,1.)


def fade(value,lo,hi):
    t=clamp((value-lo)/(hi-lo))
    return t*t*(3-2*t)


def gauss(d):
    return exp(-d*d)


def rgb(code):
    if isinstance(code,str):
        code=int(code.replace('#',''),16)
    if isinstance(code,int):
        return np.array([code>>16,(code>>8)&255,code&255],dtype=float)
    return np.asarray(code,dtype=float)


def mix(c,other,t):
    return rgb(c)+(rgb(other)-rgb(c))*clamp(np.asarray(t))[...,None]


def length(a):
    return np.linalg.norm(a,axis=-1,keepdims=True)


def unit(a):
    return a/length(a).clip(min=1e-10)


def section(query,x,y):
    return PchipInterpolator(x,y)(np.clip(query,x[0],x[-1]))


def normals(v,f):
    accum=np.zeros_like(v,dtype=float)
    face=v[f]
    n=unit(np.cross(face[:,1]-face[:,0],face[:,2]-face[:,0]))
    for k in range(3):
        side=unit(face[:,(k+1)%3]-face[:,k])
        end=unit(face[:,(k+2)%3]-face[:,k])
        angle=np.arccos((side*end).sum(axis=-1,keepdims=True).clip(-1,1))
        np.add.at(accum,f[:,k],angle*n)
    return unit(accum)


class Part:
    def __init__(self,name,v,f,c,m=17,w=1.,n=None):
        self.name=name
        self.v=np.asarray(v,dtype=float).reshape(-1,3)
        self.f=np.asarray(f,dtype='i').reshape(-1,3)
        self.c=np.broadcast_to(rgb(c).reshape(-1,3),self.v.shape).copy()
        self.m=np.broadcast_to(m,len(self.v)).copy()
        self.w=np.broadcast_to(w,len(self.v)).copy()
        self.n=normals(self.v,self.f) if n is None else n


def join(name,parts):
    fields='v f c m w n'.split()
    joined=[np.concatenate([getattr(p,k) for p in parts]) for k in fields]
    i=t=0
    for p in parts:
        joined[1][t:t+len(p.f)]+=i
        i+=len(p.v)
        t+=len(p.f)
    return Part(name,*joined)


def quads(rows,cols,wrap=False):
    ind=np.arange(rows*cols).reshape(rows,cols)
    if wrap:
        ind=np.c_[ind,ind[:,0]]
    p,q,r,s=ind[:-1,:-1],ind[:-1,1:],ind[1:,1:],ind[1:,:-1]
    return np.stack((p,q,r,p,r,s),axis=-1).reshape(-1,3)


def extend_neck(v,f):
    # Clip the source below the mastoids and continue its real neck loops
    # inside the open collar. Every point in the new yoke is bound to chest.
    level=-4.25
    keep=v[:,1]>level
    good=keep[f]
    mask=np.all(good,axis=1)
    original=f[mask]
    crossing=f[np.any(good,axis=1)&~mask]
    newpositions=[]
    edge={}
    triangles=[]
    ring=[]
    for tri in crossing:
        poly=[]
        for a,b in zip(np.roll(tri,1),tri):
            if keep[a]!=keep[b]:
                key=tuple(sorted((a,b)))
                if key not in edge:
                    edge[key]=len(v)+len(newpositions)
                    t=(level-v[a,1])/(v[b,1]-v[a,1])
                    newpositions.append((1-t)*v[a]+t*v[b])
                poly.append(edge[key])
            if keep[b]:
                poly.append(b)
        for a,b in zip(np.roll(poly,1),poly):
            if min(a,b)>=len(v):ring.append((a,b))
        for j in range(2,len(poly)):
            triangles.append((poly[0],poly[j-1],poly[j]))
    assert len(edge)==len(ring)>10
    boundary=np.array(newpositions)
    layer=np.c_[boundary[:,0]/49,(boundary[:,2]+8)/56]
    angle=np.unwrap(np.arctan2(layer[:,0],layer[:,1]))
    x,z=sin(angle),cos(angle)
    layer_len=len(newpositions)
    for k,(h,r,depth,center) in enumerate([(-15,49,56,-10),(-27,49,54,-13),(-38,51,54,-14),(-51,56,56,-16),(-63,61,62,-17),(-76,66,66,-18),(-95,75,72,-19)]):
        target=np.column_stack((x*r,np.full_like(x,h),z*depth+center))
        if k==0:
            target[:,[0,2]]=.5*(target[:,[0,2]]+boundary[:,[0,2]])
        # Sternocleidomastoids running behind the jaw, not concentric rings.
        target[:,2]+=2.8*gauss((abs(x)-(.65+k*.042))/.16)*fade(z,0,.7)
        newpositions.extend(target)
        for aa,bb in ring:
            a,b=aa+k*layer_len,bb+k*layer_len
            triangles.extend([[b,a,a+layer_len],[b,a+layer_len,b+layer_len]])
    mesh=np.vstack((original,triangles))
    ids,remap=np.unique(mesh,return_inverse=True)
    return np.vstack((v,newpositions))[ids],remap.reshape(-1,3)


def sculpt(points):
    """Move the actual mouth, eye and nasal loops as connected volumes.
    All secondary parts and their attachment points follow the same gestures."""
    a,b,c=np.array(points).reshape(-1,3).T
    x=abs(a)
    s=np.tanh(a/6)
    def mask(u,v,w,h):
        return gauss((x-u)/w)*gauss((b-v)/h)
    front=fade(c,16,84)
    # Adult taper to the mandible; a subtly narrower chin and less flare at
    # the ears. Bring the cranium forward over the cervical spine.
    ear=fade(x,65,87)*fade(c,37,-1)*gauss((b-86)/38)
    neck=fade(b,73,4)*fade(c,79,27)
    face=mask(41,63,58,87)
    X=a*(1.013-.061*ear-.067*mask(42,21,32,31)*front-.117*neck)
    Y=b+.012*b-2*ear*gauss((b-107)/25)
    Z=c-.022*c+3.1*gauss((b-11)/30)*front-4*neck
    # One corner lifts first; the cheek and lower eyelid answer on that side.
    seal=46.1-.0029*x*x
    dy=b-seal
    half=gauss(dy/16)
    cheek=mask(39,81,27,22)
    dimples=mask(28,48,7,9)
    draw=gauss((x-23)/16)*half
    X+=front*(a*.225*draw+.62*draw+1.6*s*cheek)
    Y+=front*((5.85+1.64*s)*draw*fade(x,1,24)
              +(3.55+1.44*s)*cheek+(.35+.56*s)*mask(32,101,21,6))
    # Narrow the vermilion, add a cupid's bow and pull the resting muzzle
    # back into a shallow smile crease. Let the cheeks turn as one plane.
    cut=mask(4,47,24,16)
    Y-=front*(.34*dy-.42*gauss((x-6)/5)+.23*gauss((x-1)/3))*cut
    smile_line=x-(22+(76-b)*.55-.004*(b-60)**2)
    crease=gauss(smile_line/3.2)*gauss((b-62)/15)
    Z+=front*(2.9*cheek-3.7*draw-1.6*dimples-5.8*mask(7,51,21,22)
             -1.6*crease+1.5*gauss((smile_line-7)/9)*gauss((b-65)/18))
    # Subtly tipped, a little more bridge at nasion. The alae are defined
    # by loops and nostril depth, not separate shadow overlays.
    Y-=front*(4.4*mask(6,84,21,22)+.73*mask(2,65,7,9))
    X+=front*(.85*mask(7,88,22,32)+1.2*s*mask(13,79,7,10))
    Z+=front*(3.4*mask(3,111,12,30)-1.9*mask(5,85,11,15)
            +1.13*mask(12,79,5.9,8.5))
    # Open the corners, not the lid height; avoid doll-like circles.
    orbit=mask(33,114,30,16)
    X+=s*(x-33)*.155*orbit*front
    Y+=front*(orbit*((x-33)*.139-.085*(b-113)+.42*s)
              +1.4*s*mask(35,137,19,17))
    Z+=front*(2.*mask(26,132,27,15)+.74*s*mask(42,138,20,9)
             -1.42*mask(26,102,17,5))
    return np.column_stack((X,Y,Z))


def pigments(v,n):
    a,b,c=v.T
    x=abs(a)
    s=np.tanh(a/6)
    def mask(u,w,rx,ry):
        return gauss((x-u)/rx)*gauss((b-w)/ry)
    front=fade(c,31,86)
    skin=mix(0xb67555,0xedb487,.67+.10*n[:,1]+.07*n[:,2])
    # Jaw and ears, and golden light along the brow ridges.
    skin=mix(skin,0x8c4a34,.26*fade(b,66,2)*fade(c,105,14)+.46*fade(b,37,5)*fade(-n[:,1],.17,.89))
    skin=mix(skin,0xbe6248,.64*fade(x,58,85)*fade(c,45,-8))
    skin=mix(skin,0x99553c,.27*fade(x,32,75))
    skin=mix(skin,0x8d4935,.26*mask(5,64,28,12)*front)
    skin=mix(skin,0xc75c49,(.36*mask(41,87,27,22)+.39*mask(4,82,17,11))*front)
    skin=mix(skin,0xffce9b,(.36*mask(6,99,5,21)+.23*mask(41,99,21,9)+.39*mask(29,133,19,11))*front)
    # Thin skin at the lower orbital margin, contact darkness at lashes.
    skin=mix(skin,0x71372d,front*(.29*mask(34,107,22,6)+.16*mask(27,100,17,7)+.63*mask(31,119,23,9)
              +.19*mask(14,101,6,16)))
    skin=mix(skin,0x372321,fade(c,93,76)*mask(32,113,18,8)*1.8*front)
    skin=mix(skin,0x743c30,front*(.32*mask(8,28,21,5)+.38*mask(29,45,6,7)
            +.24*gauss((x-(22+(76-b)*.55-.004*(b-60)**2))/3.1)*gauss((b-62)/16)))
    skin=mix(skin,0x71332c,front*(.40*mask(12,75,10,5)+.33*mask(2,71,18,5)))
    skin=mix(skin,0x402324,front*mask(9,75,5.5,2.7)*fade(c,118,107)*1.69)
    # Vermilion border and the actual seam of the smile.
    y0=46.1-.00275*x*x
    y1=56.2-1.55*gauss(x/4)+.94*gauss((x-7)/5)-.021*x*x+.00018*x**3
    y2=34.55+.016*x*x
    lip=fade(x,27,21)*fade(b,y1+1.36,y1-1.4)*fade(b,y2-1.25,y2+1.05)*front
    skin=mix(skin,mix(0x793c35,0xb85d4d,fade(b,y0+2,y0-1)),lip)
    skin=mix(skin,0x612326,.44*lip*gauss((b-y0)/2.3))
    skin=mix(skin,0x2c1819,.91*gauss((b-y0)/1.04)*fade(x,29,23)*front)
    skin=mix(skin,0x1b1111,fade(c,102,82)*mask(7,44,17,12)*front)
    skin=mix(skin,0xe58d77,.25*mask(4,39,12,2)*front)
    skin=mix(skin,0x70381d,front*(.35*fade(b,162,200)+.39*fade(x,58,77)*fade(b,90,132)))
    skin=mix(skin,0x70381d,front*.23*gauss((b-(103.4+.021*(x-31)**2))/1.4)*mask(32,104,22,8))
    # The temple darkens under the tucked hair, not across the whole forehead.
    skin=mix(skin,0x6e3526,front*fade(b,146,180)*(.21+.08*s))
    skin=mix(skin,0x71372d,.34*gauss((b-(123+.015*(x-34)**2))/1.27)*mask(34,123,17,5)*front)
    skin=mix(skin,0x71372d,.30*gauss((b-(111+.245*(x-47)))/1.01)*mask(54,113,9,5)*front)
    skin=mix(skin,0x8c4e3b,.27*gauss((b-(107-.22*(x-47)))/1.56)*mask(52,106,8,7)*front)
    return skin


def skin(source):
    data=np.load(source)
    raw,f=extend_neck(data['v'],data['f'])
    v=sculpt(raw)
    # Relax the joined neck ring, not the lips and eyelids.
    from scipy.sparse import coo_matrix
    i,j=f.ravel(),np.roll(f,1,axis=1).ravel()
    graph=coo_matrix((np.ones(len(i)),(i,j)),shape=(len(v),len(v))).tocsr()
    graph=graph+graph.T
    graph=graph.multiply(1./np.asarray(graph.sum(axis=1)).clip(min=1)).tocsr()
    influence=(gauss((v[:,1]+8.)/25)*fade(v[:,2],77,48)
               +.33*gauss((v[:,1]-12.)/21)*fade(v[:,2],35,60))[:,None]
    for _ in range(10): v+=.58*influence*(graph@v-v)
    n=normals(v,f)
    for _ in range(4): n=unit(n+.8*influence*(graph@n-n))
    c=pigments(raw,n)
    # Existing joint remains at the chin. Only the mobile cervical trunk
    # needs two bones; the jaw and hair are wholly driven by the head.
    w=fade(raw[:,1],-32,59)
    w=np.maximum(w,fade(raw[:,2],12,57)*fade(raw[:,1],-15,4))
    return Part('01 — Anatomie',v,f,c,w=w,n=n)


def hand(source):
    # Leave the sleeve, wrist and tattoo envelope in the same position.
    # Close the fan of the existing digit loops a little, then let the ring
    # and little fingers curl more deeply than the index. The thumb has its
    # own lead and does not fold into the palm with the four other digits.
    data=np.load(source)
    raw,f=data['arm'],data['arm_faces']
    u,d,w=raw.T
    reach=-d
    wrist=fade(reach,50,175)
    palm=fade(reach,196,259)
    curl=fade(reach,239,349)*fade(w,58,18)
    ulnar=fade(w,15,-69)
    thumb=fade(reach,231,275)*fade(w,44,74)
    x=(u+8+4.4*wrist)*(.97-.055*wrist)-(10.3+7.5*ulnar)*curl+3.6*thumb
    y=-(reach+93)*.916+(4.4+5.9*ulnar)*curl
    z=(w-14+30*wrist)*.89-5*curl-.16*(w+9.5)*palm
    under_cuff=.76+.24*fade(-y,3,46)
    v=np.c_[x*under_cuff,y,z*under_cuff]
    n=normals(v,f)
    tone=mix(0xb67555,0xe5a77f,.58+.12*n[:,0]+.13*n[:,2])
    tone=mix(tone,0x9a5c43,.36*fade(reach,-37,-109)+.19*curl)
    tone=mix(tone,0xc96a55,.27*fade(reach,169,231))
    tone=mix(tone,0xf2ba98,.38*fade(reach,300,330)*fade(n[:,0],.0,.95))
    return Part('06 — Ruce',v,f,tone,m=17,n=n)
