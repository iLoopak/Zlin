"""Measure the authored Míru wear mask independently of Unity's lighting."""
from argparse import ArgumentParser
from pathlib import Path
from struct import unpack_from
import numpy as np
from PIL import Image, ImageDraw

ROOT=Path(__file__).resolve().parents[2]
KIT=ROOT/"District/Assets/Resources/MiruAvenueCrossing.bytes"
ORIGIN=np.array([783.2429,67.7368])
AXIS=np.array([.92508647,-.37975654])
ACROSS=np.array([-AXIS[1],AXIS[0]])
STRENGTH=(.30,.77,.40,.54,.26,.64,.35,.83,.42,.27,.61)
STROKES=[(-2.10,.95,q-.225,q+.225) for q in np.linspace(-4.14,4.24,10)]
STROKES.append((3.55,3.98,-4.33,4.36))

def smooth(lo,hi,x):
    q=np.clip((x-lo)/(hi-lo),0,1)
    return q*q*(3-2*q)

def frac(v):
    return v-np.floor(v)

def hash2(x,y):
    a,b,c=frac(x*.1031),frac(y*.1031),frac(x*.0973)
    v=a*(b+33.33)+b*(c+33.33)+c*(a+33.33)
    return frac((a+b+2*v)*(c+v))

def grain(x,y):
    fx,fy=np.floor(x),np.floor(y)
    a,b=smooth(0,1,frac(x)),smooth(0,1,frac(y))
    return ((1-a)*hash2(fx,fy)+a*hash2(fx+1,fy))*(1-b)+(
        (1-a)*hash2(fx,fy+1)+a*hash2(fx+1,fy+1))*b

def loss(u,q,edge,amount,pixel):
    wheel=np.abs(np.abs(frac(q/3.15+.5)-.5)*3.15-.77)
    wander=.17*(grain(.63*u+6.7,1.21*q+2.1)-.5)
    track=1-smooth(.15,.43,np.maximum(0,wheel-wander))
    abrasion=smooth(.33,.75,grain(1.7*u+8.9,5.1*q+37.1))
    shallow=smooth(.44,.77,grain(3.2*u+2.4,5.7*q+16.9))
    chip=smooth(.53,.86,grain(37.1*u+17.2,52.3*q+4.7))
    rim=1-smooth(.008,.045,edge)
    return np.minimum(.315,amount*((.036*shallow+.29*track*abrasion)*(1-smooth(.10,.30,pixel))+
        (.080*track+.140*rim)*chip*(1-smooth(.018,.087,pixel))))

def project(x,z):
    p=np.array([x,z])-ORIGIN
    return np.array([p@AXIS,p@ACROSS])

def inspect():
    """Confirm ownership and orientation against the actual immutable baked triangles."""
    data=KIT.read_bytes()
    sig,n,inds=unpack_from('<4sii',data)
    assert sig==b'ZCK1' and inds==360
    v=[unpack_from('<6fBBBBf',data,12+32*i) for i in range(n)]
    idx=unpack_from(f'<{inds}i',data,12+32*n)
    seen=set()
    area=0.0
    painted=0
    for i in range(0,inds,3):
        triangle=[v[j] for j in idx[i:i+3]]
        if all(j[9]==3 for j in triangle):
            assert all(j[10]==0 for j in triangle)
            continue
        uv=np.array([project(j[0],j[2]) for j in triangle])
        assert all(j[9]==11 and j[4]>.95 and j[10]==0 for j in triangle)
        inside=[k for k,(a,b,c,d) in enumerate(STROKES) if np.all(
            (uv[:,0]>=a-.004)&(uv[:,0]<=b+.004)&(uv[:,1]>=c-.004)&(uv[:,1]<=d+.004))]
        assert len(inside)==1
        seen.update(inside)
        (ux,uy),(vx,vy)=uv[1:]-uv[0]
        area+=abs(ux*vy-uy*vx)*.5
        painted+=1
    assert painted==74 and len(seen)==11 and 17.45<area<17.47
    return painted,area

def samples(bounds,ppm):
    a,b,c,d=bounds
    U,Q=np.meshgrid(a+(np.arange(int((b-a)*ppm))+.5)/ppm,d-(np.arange(int((d-c)*ppm))+.5)/ppm)
    shape=np.zeros(U.shape,bool)
    amount=np.zeros(U.shape)
    edge=np.full(U.shape,999.0)
    for (lo,hi,down,up),power in zip(STROKES,STRENGTH):
        mm=np.minimum.reduce([U-lo,hi-U,Q-down,up-Q])
        hit=mm>=0
        shape|=hit
        edge[hit]=mm[hit]
        amount[hit]=power
    return U,Q,shape,amount,edge

def test():
    count,area=inspect()
    U,Q,in_mark,amount,edge=samples((-2.2,4.1,-4.5,4.5),100)
    for px in (.010,.025,.060,.145,.30,.8):
        result=loss(U,Q,edge,amount,px)
        assert not result[~in_mark].any()
        sample=result[in_mark]
        lo,median,p95,top=np.quantile(sample,(0,.5,.95,1))
        assert lo>=0 and top<=.315
        if px>=.30:assert top==0
        if px<=.025:
            assert .035<p95<.23 and .12<top<=.315
            assert np.mean(sample<.07)>.80
        print(f'{px:5.3f}m/px: median loss {median:6.2%}, P95 {p95:6.2%}, peak {top:6.2%}')
    print(f'PASS {count} original paint triangles, all 11 footprints, {area:.3f} m²; no untagged pixels changed.')
    return count,area

def panel(bounds,ppm):
    U,Q,shape,power,edge=samples(bounds,ppm)
    aa=loss(U,Q,edge,power,1/ppm)
    # Stable aggregate shared by both panels; not the rendered road surface.
    var=.7*grain(U*23+47,Q*48+9)+.3*grain(U*4.2,Q*9.3)
    background=np.stack([66+var*24,66+var*24,64+var*22],axis=-1)**2
    paint=np.stack([204+var*12,201+var*12,191+var*11],axis=-1)**2
    flat=np.where(shape[...,None],paint,background)
    worn=np.where(shape[...,None],paint+(background-paint)*aa[...,None],background)
    return [Image.fromarray(np.uint8(np.round(np.sqrt(s)))) for s in (flat,worn)]

def preview(path):
    wide=panel((-2.60,4.50,-4.70,4.72),64)
    close=panel((-2.26,1.12,-2.61,-.87),137)
    bg=Image.new('RGB',(960,936),'#252c2d')
    d=ImageDraw.Draw(bg)
    d.text((17,13),'NAM. MIRU  /  CPU MASK PROOF - NOT UNITY LIGHTING',fill='#e8f4f3')
    d.text((17,34),'A / existing paint                                     B / bounded abrasion',fill='#d8ddd8')
    for i,im in enumerate(wide):
        bg.paste(im,(17+i*472,55))
    d.text((17,673),'Near detail   /   identical nominal outline, more/less worn stripes',fill='#d8ddd8')
    for i,im in enumerate(close):
        bg.paste(im,(17+i*472,694))
    bg.save(path)

if __name__=='__main__':
    args=ArgumentParser(description=__doc__)
    args.add_argument('--preview',type=Path)
    p=args.parse_args()
    test()
    if p.preview:
        preview(p.preview)
