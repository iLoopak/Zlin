"""Dagmar, 64. Head-space in millimetres: image right, up, forward.
Input is Blender Human Base Meshes 1.4.1 via ../ZankaPortrait/anatomy.py.
Only the neutral female topology, never another character's sculpt or paint.
"""
import argparse
import struct
import sys
from pathlib import Path
import numpy as np
from numpy import abs, sin, cos, pi
from scipy.interpolate import CubicSpline, RectBivariateSpline
from scipy.sparse import coo_matrix
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'ZankaPortrait'))
from sculpt import Part, join, normals, unit, extend_neck, gauss, clamp, fade, rgb, mix, quads
from detail import Project, strip, tube
from bake import export


def form(points):
    """High malar shelf, hollow below, hooded upper eyelid, downturned outer
    mouth, firmer lower jaw. Apply to secondary geometry too, once and only once."""
    a,b,c=np.array(points).reshape(-1,3).T
    x=abs(a)
    sign=np.tanh(a/5)
    def area(x0,y0,w,h):
        return gauss((x-x0)/w)*gauss((b-y0)/h)
    front=fade(c,16,76)
    ear=fade(x,64,87)*fade(c,38,2)*gauss((b-86)/45)
    neck=fade(b,62,7)*fade(c,78,32)
    mouth=area(5,46,26,17)
    malar=area(44,91,24,17)
    orbit=area(33,113,26,15)
    fold=x-(17+(74-b)*.47-.002*(b-68)**2)
    X=a*(1.015-.069*ear-.129*neck+.055*area(46,27,19,21)*front)
    X+=front*sign*(2.45*malar+4.4*area(21,46,11,13)+.144*(x-33)*orbit)
    Y=b*.996-1.6*ear-4*neck
    Y+=front*(1.7*malar-2*area(45,28,21,24)+2.13*area(25,41,9,13)
              -.31*(b-46+.0027*x*x)*mouth-2.95*area(7,79,18,19))
    Y+=front*(orbit*((x-33)*.078-.26*(b-113)+.36*sign)+1.1*sign*area(35,137,19,17))
    Z=.982*c-5*neck
    Z+=front*(4*area(3,110,10,26)+2.5*area(12,80,7,9)+2.1*area(21,131,21,12)
              -1.6*area(32,106,17,5)+3.6*malar-4.8*area(43,60,14,22)
              -2.0*gauss(fold/3.5)*gauss((b-57)/19)-6*mouth
              -3.1*area(29,43,9,11)+5.2*area(9,14,20,19))
    return np.c_[X,Y,Z]


def complexion(v,n):
    a,b,c=v.T
    x=abs(a)
    def area(x0,y0,w,h):
        return gauss((x-x0)/w)*gauss((b-y0)/h)
    front=fade(c,28,79)
    col=mix(0x965c44,0xdca881,.57+.16*n[:,1]+.125*n[:,2])
    col=mix(col,0x793c30,.40*fade(b,54,10)*fade(c,94,5)+.46*fade(b,15,-51))
    col=mix(col,0xb9684c,fade(x,66,85)*fade(c,55,-5)*.57)
    col=mix(col,0xe9ba95,(.31*area(39,94,20,9)+.32*area(3,101,6,24))*front)
    col=mix(col,0xb36249,(.40*area(44,83,20,15)+.25*area(8,78,19,8))*front)
    col=mix(col,0x6a392f,front*(.53*area(33,119,23,11)+.29*area(33,101,20,8)
            +.17*area(45,64,16,17)+.29*fade(b,158,195)+.35*fade(x,61,83)))
    col=mix(col,0x45201f,front*(.42*area(8,71,16,6)+1.46*area(9,75,5,3.8)*fade(c,118,107)))
    fold=x-(17+(74-b)*.47-.002*(b-68)**2)
    col=mix(col,0x653325,front*.37*gauss(fold/3.8)*gauss((b-55)/19))
    # Muted natural vermilion; her Sunday lipstick is not in this scene.
    seam=46.-.00275*x*x
    top=56.-1.6*gauss(x/4)+gauss((x-7)/5)-.021*x*x+.00018*x**3
    lip=fade(x,27,21)*fade(b,top+1.4,top-1.4)*fade(b,33.6+.016*x*x,35.6+.016*x*x)*front
    col=mix(col,mix(0x65322c,0x99473e,fade(b,seam+2,seam-1)),lip)
    col=mix(col,0x3f1e20,.85*front*gauss((b-seam)/1.37)*fade(x,29,23))
    return mix(col,0x261514,fade(c,104,82)*area(6,44,16,12)*front)


def skin(v,f):
    raw,f=extend_neck(v,f)
    p=form(raw)
    # Relax only the resampled throat transition. Jaw, eyes and ears remain rigid.
    i,j=f.ravel(),np.roll(f,1,axis=1).ravel()
    graph=coo_matrix((np.ones(len(i)),(i,j)),shape=(len(p),len(p))).tocsr()
    graph=graph+graph.T
    graph=graph.multiply(1./np.asarray(graph.sum(axis=1)).clip(min=1)).tocsr()
    strength=(gauss((raw[:,1]+9)/24)*fade(raw[:,2],77,48))[:,None]
    for _ in range(9):p+=.62*strength*(graph@p-p)
    n=normals(p,f)
    w=fade(raw[:,1],-29,52)
    w=np.maximum(w,fade(raw[:,2],10,52)*fade(raw[:,1],-15,4))
    return Part('Tvar',p,f,complexion(raw,n),w=w,n=n)


def eye(s,fine):
    cx=s*33.
    def sphere(x,y):
        d=((x-cx)/16.5)**2+((y-113.2)/14.15)**2
        return 78.26+11.68*np.sqrt(np.maximum(.001,1.-d))-.105*s*(x-cx)
    x,y=np.meshgrid(np.linspace(-15.9,15.9,32 if fine else 18)+cx,
                    np.linspace(-8.6,8.6,20 if fine else 12)+113.2)
    col=mix(0xdac6ae,0x684338,.40*((x-cx)/14)**2+.68*fade(y,114,119)+.31*fade(y,110,106))
    pieces=[strip('Bělmo',x,y,sphere(x,y),col,fn=form)]
    def disc(dx,dy,rad,palette,offset,n):
        r,a=np.meshgrid([k[0] for k in palette],np.linspace(0,2*pi,n),indexing='ij')
        px=dx+cx-2.3-s*.35+rad*.97*r*cos(a)
        py=dy+113.85+rad*r*sin(a)
        cols=np.broadcast_to(np.array([rgb(k[1]) for k in palette])[:,None,:],(*r.shape,3))
        if rad>3:cols=mix(cols,0x241e1b,.58*fade(py,114,117))
        return strip('Pohled',px,py,sphere(px,py)+offset+.54*gauss(r/.81),cols,reverse=True,fn=form)
    pieces.append(disc(0,0,6.45,[(.005,0x151718),(.48,0x161b1b),(.53,0x4f4a36),
        (.72,0x727461),(.9,0x40504c),(1,0x1f2825)],.24,32 if fine else 19))
    for dx,dy,r in [(-1.92,1.58,.84),(1.2,-2.14,.36)]:
        pieces.append(disc(dx,dy,r,[(.01,0xffefd7),(.8,0xffe6c6),(1,0x827665)],.85,9))
    return pieces


def face(v,f,fine):
    guide=Project(v,f)
    x,y=np.meshgrid(np.linspace(-25,25,26),np.linspace(-1,1,7))
    parts=[strip('Rty',x,46.-.003*x*x+y*7,96.-.013*x*x,0x31171a,fn=form)]
    def stroke(points,color,w=.5,lift=.22):
        xyz=np.array(points)
        t=np.linspace(0,1,len(points)*(5 if fine else 3))
        x,y=CubicSpline(np.linspace(0,1,len(points)),xyz)(t).T
        z=guide.depth(x,y)
        if z.min()<0:raise ValueError((points,z.min()))
        parts.append(tube('Vráska',np.c_[x,y,z+lift],.036+w*clamp(sin(t*pi))**.61,
                          color,5 if fine else 4,.66,fn=form,m=17))
    for s in (-1,1):
        parts.extend(eye(s,fine))
        t=np.linspace(0,1,26 if fine else 16)
        p=np.array([[19.,111.75,87.6],[23,115.2,88.9],[29,119.35,90.13],[33,119.8,90.55],
                    [39,118.6,88.75],[43,116.3,86.9],[47,112.9,83.4],[51,114.3,80]])
        xyz=CubicSpline(np.linspace(0,1,len(p)),p)(t);xyz[:,0]*=s
        parts.append(tube('Víčko',xyz,.17+1.13*clamp(sin(t*pi))**.61,0x3b2420,6 if fine else 4,.8,fn=form))
        arch=np.interp(t,[0,.1,.33,.61,.8,1],[130.,131.9,133.7,135.1,133.7,126])+s*(.6+1.12*sin(t*pi))
        radius=np.interp(t,[0,.06,.32,.55,.72,1],[.63,2.9,3.37,2.62,1.94,.18])
        u=np.linspace(-1.,1.,7 if fine else 4)[:,None]
        x=s*(12+47*t)+0*u;y=arch+u*radius
        z=guide.depth(x.ravel(),y.ravel()).reshape(x.shape)+.48+.85*(1-u*u)
        parts.append(strip('Obočí',x,y,z,mix(0x503b2b,0xb08e71,.58*abs(u)+.17*t+.39*fade(t,.16,.01)),15,s<0,form))
        def line(points,width,color=0xac7256):
            stroke([(s*i,j) for i,j in points],color,width)
        line([(14,69),(21,63),(27,50),(31,38)],.49,0xa2684b)
        line([(17,108),(24,103),(36,102),(46,106)],.42,0xac7358)
        line([(48,110),(56,109),(61,105)],.42)
        line([(7,131),(8,138),(9,144)],.34,0xbc8267)
        if fine:
            line([(23,96),(35,98),(47,103)],.33)
            line([(28,42),(31,35),(30,28)],.45)
            line([(47,115),(55,116),(63,112)],.34)
            line([(18,121),(28,125),(43,122)],.38,0x764331)
        # Pearl drops anchored through the earlobes. No oversized jewellery.
        wire=np.array([[75,65,10],[76,61,15],[76,55,14],[76,50,14]],float)
        wire[:,0]*=s
        parts.append(tube('Závěs',wire,.93,0x9c754a,6,fn=form,m=8))
        r,a=np.meshgrid(np.linspace(-1.53,1.53,9 if fine else 6),np.linspace(0,2*pi,14 if fine else 9),indexing='ij')
        x=s*76+4.1*cos(r)*sin(a);y=47+4.9*sin(r);z=14+4.1*cos(r)*cos(a)
        parts.append(strip('Perla',x,y,z,mix(0xb4987d,0xfbead4,.48+.4*sin(r)+.1*cos(a)),8,fn=form))
    stroke([(-33,153),(-7,151),(12,154),(39,153)],0xb78265,.45)
    if fine:stroke([(-30,163),(-7,161),(10,164),(32,163)],0xab785e,.31)
    return join('Pohled',parts)


def bob(side,fine):
    """A continuous swept surface, separately tailored for the two sides.
    Parting to hem down the rows. Face line to centre nape along each row.
    The short right half wraps *behind* the ear; the left half falls forward.
    """
    half=np.array([
      [[17,199,80],[17,216,54],[16,224,10],[14,217,-29],[10,201,-56],[0,183,-78]],
      [[ 0,209,92],[-2,227,63],[-5,235,8],[-7,224,-40],[-5,196,-72],[0,170,-91]],
      [[-27,204,97],[-34,218,75],[-38,228,12],[-37,212,-54],[-28,179,-87],[0,150,-100]],
      [[-43,182,101],[-61,201,78],[-66,203,17],[-62,188,-52],[-41,161,-90],[0,130,-105]],
      [[-48,144,99],[-74,166,68],[-84,165,21],[-78,158,-53],[-50,140,-94],[0,109,-108]],
      [[-52,110,97],[-84,127,66],[-94,131,13],[-84,128,-51],[-56,113,-97],[0,85,-109]],
      [[-72,84,89],[-96,95,60],[-103,96,10],[-94,97,-53],[-64,90,-94],[0,64,-105]],
      [[-92,58,71],[-111,58,49],[-112,59,3],[-100,58,-52],[-69,56,-91],[0,40,-101]],
      [[-93,23,59],[-112,23,40],[-113,22,1],[-99,22,-50],[-66,25,-87],[0,21,-98]],
      [[-79,-3,44],[-99,0,29],[-103,-2,3],[-87,1,-45],[-53,9,-79],[0,11,-92]],
    ],float)
    if side==1:
        half[1:,:,0]*=-1
        half[1,:,0]+=[31,29,25,18,8,0]
        half[1,:,1]-=4
        half[1,-1]=[0,170,-91]
        half[2:4,:3,0]+=np.array([[22,17,15],[14,9,8]])
        half[1:,0]=[[34,201,81],[52,181,77],[62,157,72],[68,129,47],
                    [76,113,1],[79,82,-10],[90,52,-7],[91,31,-1],[78,13,3]]
        half[3:,1]=[[72,183,43],[85,157,27],[90,124,1],[92,92,-19],
                    [98,60,-16],[98,34,-13],[85,12,-9]]
        half[4:,2]=[[83,153,4],[89,125,-20],[93,92,-34],[99,63,-29],
                    [98,32,-30],[82,11,-26]]
    surf=[RectBivariateSpline(np.arange(10),np.arange(6),a) for a in half.transpose(2,0,1)]
    def coord(t,u,dt=0,du=0):
        return np.stack([a.ev(t,u,dx=dt,dy=du) for a in surf],axis=-1)
    def curve(t,u):
        # Slight convergence towards the turn; locks overlap but do not dangle.
        v=u+.044*sin(.7*t+u*4)*sin(pi*u/5)
        p=coord(t,v)
        n=unit(np.cross(coord(t,v,0,1),coord(t,v,1,0)))*-side
        phase=v*19+sin(v*4)+.47*t
        p+=n*(1.34*sin(phase)+.68*sin(2.4*phase)+1.6*gauss((t-1.2)/.8))[...,None]
        p[...,1]+=fade(t,7.8,9)*(3.1*sin(17*u)+1.8*cos(29*u)+1.4*sin(43*u))
        # Close both halves on exactly the same part and centre seam.
        blend=fade(t,0,.24)*fade(u,5,4.70)
        seam=coord(t,u)
        return seam+(p-seam)*blend[...,None],n
    u,t=np.meshgrid(np.linspace(0,5,80 if fine else 35),np.linspace(0,9,37 if fine else 22))
    p,n=curve(t,u)
    band=.59+.113*cos(u*21+.43*t)+.049*sin(u*61-.20*t)+.067*cos(u*5+side)
    band+=.12*gauss((t-4)/2.8)-.25*gauss(t/.38)-.18*gauss((t-9)/1.5)
    pigment=mix(0x312c29,0xd7c9b5,band)
    faces=quads(len(p),len(p[0]))
    if side>0:faces=faces[:,::-1]
    parts=[Part('Mikádo',p,faces,pigment,m=23)]
    # Double-sided return, pulled inward; close the cut all round (especially
    # the visible lip at the front), rather than leaving paper-thin hair cards.
    rim=np.arange(t.size).reshape(t.shape)
    edge=np.r_[rim[0,:],rim[1:,-1],rim[-1,-2::-1],rim[-2:0:-1,0]]
    inner=p-n*(2+5*fade(t,1,7))[...,None]
    parts.append(Part('Spodek',inner,faces[:,::-1],mix(0x372d29,0x8f8070,.6*band),m=23))
    tuck=np.stack([inner.reshape(-1,3)[edge],p.reshape(-1,3)[edge]],axis=0)
    turn=quads(2,len(edge),True)
    parts.append(Part('Lem',tuck,turn if side<0 else turn[:,::-1],0x8c8074,m=23))
    # Directional silver ribbons on the broader planes, and sparse soft tips.
    for j in range(28 if fine else 15):
        seed=3.78*j+.53*side
        t=np.linspace(.19+.45*(1+sin(seed)),8.97+.026*sin(seed),28 if fine else 18)
        u=j*(4.9/(27 if fine else 14))+.07*sin(t*.71+seed)*sin(pi*j/(27 if fine else 14))
        p,n=curve(t,u)
        w=(.42+1.14*abs(cos(seed)))*clamp(sin(t*pi/9))**.42+.046
        p+=n*(.26+fade(t,7.4,9)*(.42+2.7*sin(seed))+.57*cos(t*.62+seed))[:,None]
        color=mix(0x66594e,0xe3d3bd,.46+.32*sin(seed)+.14*sin(t*.72))
        parts.append(tube('Stříbro',p,w,color,5 if fine else 4,.59,axis=(.34,1,.6),m=23))
    return join('Mikádo',parts)


def bake(path,fine):
    data=np.load(path)
    v,f=data['v'],data['f']
    head=join('Dagmar',[skin(v,f),face(v,f,fine),bob(-1,fine),bob(1,fine)])
    # A slight lift of the chin and an off-axis parting. Not an extra animated pose.
    az,el=np.deg2rad([4.3,-7.2])
    rot=np.array([[cos(az),-sin(az),0],[sin(az),cos(az),0],[0,0,1]])@np.array(
        [[1,0,0],[0,cos(el),-sin(el)],[0,sin(el),cos(el)]])
    w=head.w[:,None]
    neutral=head.v-[0,38,-8]
    head.v+=w*(neutral@rot.T-neutral)
    head.n=unit(head.n+w*(head.n@rot.T-head.n))
    return head


if __name__=='__main__':
    args=argparse.ArgumentParser(description=__doc__)
    args.add_argument('source',type=Path)
    args.add_argument('destination',type=Path)
    a=args.parse_args()
    a.destination.mkdir(parents=True,exist_ok=True)
    for fine,suffix in [(False,'Street'),(True,'')]:
        head=bake(a.source/f'source-{int(fine)}.npz',fine)
        path=a.destination/f'DagmarPortrait{suffix}.bytes'
        with path.open('wb') as out:
            out.write(struct.pack('<4sIIII',b'DM01',len(head.v),head.f.size,0,0))
            export(head,out)
        print(path.name,len(head.v),'vertices',len(head.f),'triangles')
