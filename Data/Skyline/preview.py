"""Diagnostic A/B, reconstructed from the shipped game geometry.

This is not a Unity frame: the old tile's exact triangles are loaded, but their
material, building trim and trees are simplified. Sky pass projection, depth
planes and source for each mesh follow the pilot. Never publish as a game shot.
"""
import argparse
import math
import struct
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont

from bake import RES, X, Z, DX, W, H, HEADER, ROOF, ground_tile, sky_sample

FORMAT=[('Site',6),('North',4),('Centre',4),('Slope',4),('Slunecna',4),
        ('SlunecnaRunout',4),('OkruzniVista',4)]
OLD_COL=(0xAB9F90,0x494850,0xD6AC91,0xB6ACA8,0x666677,0x697341)
NEW_COL=(0x494850,0xB6ACA8,0x666677,0x697341)
WALL=(0xd8be9f,0xe8dfce,0xbd8668,0xd8c19a,0xe6d6aa,0xb19278,0xb4bfbd,0xccc6bc)
WALL_SKY=((141,114,97),(156,145,127),(139,139,133),(160,139,111),(157,129,114),(133,143,128))
ROOF_SKY=((113,81,69),(106,110,111),(98,107,116),(130,87,68),(119,94,83),(94,103,109))
SHOTS=(
    ('slunecna-den',(641.4,987.1),193,30,False,True,'Slunečná · výchozí vysoká kamera'),
    ('okruzni-den',(788.5,982.29),202,16,False,True,'Okružní · pohled do údolí'),
    ('okruzni-soumrak',(788.5,982.29),202,16,True,True,'Okružní · stejný pohled po setmění'),
    ('kontrola-ulice',(111.6,19.5),161,16,False,False,'Kontrola na úrovni ulice')
)


def rgb(color):
    return color if isinstance(color,tuple) else (color>>16,(color>>8)&255,color&255)


def tri(positions,color,category='local'):
    return np.array(positions,dtype=float),np.broadcast_to(rgb(color),(3,3)),category


def quad(out,a,b,c,d,pigment,category='local'):
    out.extend((tri((a,b,c),pigment,category),tri((a,c,d),pigment,category)))


def unpack_sky():
    data=(RES/'SlunecnaSkyline.bytes').read_bytes()
    sig,x,z,step,w,h,n=HEADER.unpack_from(data)
    assert (sig,x,z,step,w,h)==(b'ZSK1',X,Z,DX,W,H)
    assert 160<=n<=280 and len(data)==HEADER.size+W*H*5+n*ROOF.size
    dtype=np.dtype([('h','<i2'),('rgb','3u1')])
    fields=np.frombuffer(data,dtype=dtype,count=W*H,offset=HEADER.size).reshape(H,W)
    y=fields['h']*.01
    faces=[]
    at=lambda i,j: (X+DX*i,y[j,i],Z+DX*j)
    for j in range(H-1):
        for i in range(W-1):
            a,b,c,d=(i,j),(i,j+1),(i+1,j),(i+1,j+1)
            for cell in ((a,b,c),(b,d,c)):
                faces.append((np.array([at(i,j) for i,j in cell]),
                              np.array([fields['rgb'][j,i] for i,j in cell]),'relief'))
    records=list(ROOF.iter_unpack(data[HEADER.size+W*H*5:]))
    assert len(set((row[0],row[1]) for row in records))>int(n*.98)
    for x,z,w,h,ang,height,peak,tone in records:
        x,z,w,h,ang,height,peak=[v*.1 for v in (x,z,w,h,ang,height,peak)]
        assert -940<=x<=1380 and -1000<=z<=655 and 3<=h<=57.2 and 3.7<=w<=137
        a=math.radians(ang)
        along=np.array((math.cos(a),math.sin(a)))*w/2
        cross=np.array((-math.sin(a),math.cos(a)))*h/2
        center=np.array((x,z))
        pts=(center-along-cross,center+along-cross,center+along+cross,center-along+cross)
        base=[sky_sample(y,a,b) for a,b in pts]
        top=max(base)+height
        corners=[(a,top,b) for a,b in pts]
        lower=[(a,t-1.6,b) for (a,b),t in zip(pts,base)]
        A,B,C,D=corners
        for i in range(4):
            q=(i+1)%4
            quad(faces,lower[i],corners[i],corners[q],lower[q],WALL_SKY[tone],'mass')
        if peak:
            l,r=(pts[0]+pts[3])/2,(pts[1]+pts[2])/2
            L,R=(l[0],top+peak,l[1]),(r[0],top+peak,r[1])
            quad(faces,A,L,R,B,ROOF_SKY[tone],'mass');quad(faces,L,D,C,R,ROOF_SKY[tone],'mass')
            faces.extend((tri((A,D,L),WALL_SKY[tone],'mass'),tri((C,B,R),WALL_SKY[tone],'mass')))
        else:
            quad(faces,A,D,C,B,ROOF_SKY[tone],'mass')
    assert len(faces)<=16800
    return faces, len(records)


def authored_projection(foot):
    # The archived .bytes paths are the actual near-world sources. Exclude
    # tiles outside the 170 m planar clip's maximum frustum corner (~241 m).
    pieces=[]
    base_height=None
    for name,layers in FORMAT:
        x0,z0,y=ground_tile(name)
        x1,z1=x0+4*(y.shape[1]-1),z0+4*(y.shape[0]-1)
        if not (x0-255<foot[0]<x1+255 and z0-255<foot[1]<z1+255):
            continue
        def at(points):
            i,j=(points[:,0]-x0)/4,(points[:,1]-z0)/4
            k=np.clip(i.astype(int),0,y.shape[1]-2)
            l=np.clip(j.astype(int),0,y.shape[0]-2)
            u,v=np.clip(i-k,0,1),np.clip(j-l,0,1)
            a,b,c,d=y[l,k],y[l,k+1],y[l+1,k],y[l+1,k+1]
            return np.where(u+v<=1,a*(1-u-v)+b*u+c*v,d*(u+v-1)+b*(1-v)+c*(1-u))
        def placed(points):
            return np.stack((points[:,0],at(points)+.1,points[:,1]),axis=1)
        if x0<=foot[0]<x1 and z0<=foot[1]<z1:
            base_height=at(np.array([foot]))[0]
        with (RES/(name+'.bytes')).open('rb') as f:
            f.seek((0 if name=='Site' else 20)+4*y.size)
            def read(fmt): return struct.unpack('<'+fmt,f.read(struct.calcsize('<'+fmt)))
            def points():
                size,=read('i')
                return np.frombuffer(f.read(size*8),'<f4').reshape(-1,2).astype(float)
            def close(points):
                return len(points) and np.min(np.linalg.norm(points-foot,axis=1))<248
            for _ in range(read('i')[0]):
                ident,top=read('if')
                stories=0 if name=='Site' else read('i')[0]
                ring,roofs=points(),points()
                if not close(ring):
                    continue
                floor=at(ring).min()-1.6
                top=max(top,at(ring).max()+2.55)
                wall=WALL[ident%len(WALL)] if name!='Site' else 0xb8593d
                roof=0x9e6750 if stories in (2,3,4) and ident%3 else 0x777a78
                for a,b in zip(ring,np.roll(ring,-1,axis=0)):
                    quad(pieces,(a[0],floor,a[1]),(a[0],top,a[1]),(b[0],top,b[1]),(b[0],floor,b[1]),wall)
                for pts in roofs.reshape(-1,3,2):
                    pieces.append(tri([(u,top,v) for u,v in pts],roof))
            for color in (OLD_COL if name=='Site' else NEW_COL):
                tiles=points().reshape(-1,3,2)
                center=tiles.mean(axis=1)
                ok=np.linalg.norm(center-foot,axis=1)<249
                if name in ('Site','North'):
                    ok&=tiles[:,:,0].min(axis=1)<336
                if name=='Site':
                    ok&=tiles[:,:,1].min(axis=1)<148
                positions=placed(tiles[ok].reshape(-1,2)).reshape(-1,3,3)
                for t in positions:
                    pieces.append(tri(t,color))
            curbs=points().reshape(-1,2,2)
            nearby=np.linalg.norm(curbs.mean(axis=1)-foot,axis=1)<126
            for a,b in curbs[nearby]:
                v=b-a
                length=np.linalg.norm(v)
                if length<.03:continue
                right=np.array((v[1],-v[0]))*.115/length
                a,b,c,d=placed(np.array((a-right,b-right,b+right,a+right)))
                for t in a,b,c,d:t[1]+=.083
                quad(pieces,a,b,c,d,0xb1aa9c)
            # Simplified shapes at real authored points, used in both panels
            # to show nearest foliage occlusion; not the authored tree meshes.
            canopy=points()
            keep=np.linalg.norm(canopy-foot,axis=1)<175
            for x,y,z in placed(canopy[keep]):
                k=int(abs(x*10+z*13))%13
                ht=4.5+.25*k
                for j in range(7):
                    c,s=math.cos(j*2*math.pi/7),math.sin(j*2*math.pi/7)
                    d,t=math.cos((j+1)*2*math.pi/7),math.sin((j+1)*2*math.pi/7)
                    w=ht*(.28-(j%2)*.018)
                    lo=(x+w*c,y+ht*.63,z+w*s)
                    hi=(x+w*d,y+ht*.69,z+w*t)
                    pieces.append(tri(((x-.28,y+ht,z+.3),lo,hi),0x637b4b))
                    pieces.append(tri((lo,(x,y+ht*.34,z),hi),0x496b43))
    assert base_height is not None
    return pieces, base_height


def smooth(a,b,t):
    k=np.clip((t-a)/(b-a),0,1)
    return k*k*(3-2*k)


def camera(xz,level,yaw,pitch):
    y,p=np.deg2rad((yaw,pitch))
    f=np.array((math.sin(y),0,math.cos(y)))
    r=np.array((math.cos(y),0,-math.sin(y)))
    arm=p+math.radians(7.5)
    eye=np.array((xz[0],level+1.23,xz[1]))+r*.92-f*(math.cos(arm)*8.15)
    eye[1]+=math.sin(arm)*8.15
    direction=f*math.cos(p)-np.array((0,math.sin(p),0))
    return eye,np.stack((r,np.cross(direction,r),direction),axis=1)


def clipped(v,colors,minimum,maximum):
    src=[(*p,*c) for p,c in zip(v,colors)]
    for depth,direction in ((minimum,1),(maximum,-1)):
        if not src:break
        poly=[]
        q=src[-1]
        for p in src:
            a,b=direction*(q[2]-depth),direction*(p[2]-depth)
            if (a<0)!=(b<0):
                m=a/(a-b)
                poly.append(tuple(r+(s-r)*m for r,s in zip(q,p)))
            if b>=0:poly.append(p)
            q=p
        src=poly
    for i in range(1,len(src)-1):
        t=np.array((src[0],src[i],src[i+1]))
        yield t[:,:3],t[:,3:]


def draw(geometry,view,night,size,context=False):
    width,height=size
    eye,basis=view
    cutoff=math.tan(math.radians(57/2))
    sky=np.array((160,188,216) if not night else (64,72,100))/255
    haze=np.array((137,166,193) if not night else (56,65,99))/255
    ambient=np.array((.87,.95,1.08) if not night else (.26,.33,.50))
    key=np.array((.53,.39,.26) if not night else (.12,.089,.084))
    sun=np.array((-.61,.63,.48))
    out=np.broadcast_to(sky,(height,width,3)).copy()
    depths=np.full((height,width),np.inf)
    cats=np.zeros((height,width),dtype=np.uint8)
    for p,c,kind in geometry:
        cam=(p-eye)@basis
        start,finish=(170.01 if kind=='mass' else 96,2440) if context else (.075,170)
        if cam[:,2].max()<=start or cam[:,2].min()>=finish:
            continue
        # Reject the whole triangle against the view planes before pixel work.
        aspect=width/height
        for axis,limit in ((0,cutoff*aspect),(1,cutoff)):
            q=limit*cam[:,2]
            if np.all(cam[:,axis]>q) or np.all(-cam[:,axis]>q):
                break
        else:
            d=np.linalg.norm(p-eye,axis=1)
            n=np.cross(p[1]-p[0],p[2]-p[0]); n/=max(np.linalg.norm(n),1e-8)
            if n[1]<-.1:n=-n
            strength=(.29 if not night else .62)
            light=ambient*(.73+.24*max(0,n[1]))+key*.67*max(0,n@sun)
            c=(c/255)**2*light
            if context:
                amount=.31*strength+smooth(165,2190,d)*(.33+.24*strength)
                edge=np.minimum.reduce((p[:,0]+1120,1568-p[:,0],p[:,2]+1248,1184-p[:,2]))
                off=np.maximum(1-smooth(18,176,edge),smooth(1910,2390,d))
                c=(c*(1-amount[:,None])+haze**2*amount[:,None])*(1-off[:,None])+sky**2*off[:,None]
            else:
                amount=smooth(47,104,d)*strength
                c=c*(1-amount[:,None])+haze**2*amount[:,None]
            vertices=((cam,c),) if (cam[:,2]>=start).all() and (cam[:,2]<=finish).all() else clipped(cam,c,start,finish)
            for v,col in vertices:
                xy=v[:,:2]/v[:,2:3]*(height*.5/cutoff)*np.array((1,-1))+np.array((width*.5,height*.5))
                li,ti=np.maximum(0,np.floor(xy.min(axis=0)).astype(int))
                ri,bi=np.minimum((width,height),np.ceil(xy.max(axis=0)).astype(int))
                if ri<=li or bi<=ti:continue
                a,b,c0=xy
                d1,d2=b-a,c0-a
                det=d1[0]*d2[1]-d1[1]*d2[0]
                if abs(det)<.001:continue
                x=np.arange(li,ri)[None,:]+.5-a[0]; y=np.arange(ti,bi)[:,None]+.5-a[1]
                l=(x*d2[1]-y*d2[0])/det; m=(d1[0]*y-d1[1]*x)/det
                w=1-l-m
                q0,q1,q2=w/v[0,2],l/v[1,2],m/v[2,2]
                z=1/np.maximum(q0+q1+q2,.000001)
                block=depths[ti:bi,li:ri]
                visible=(w>=-1e-5)&(l>=-1e-5)&(m>=-1e-5)&(z<block)
                if not visible.any():continue
                block[visible]=z[visible]
                pigment=(col[0]*q0[visible,None]+col[1]*q1[visible,None]+col[2]*q2[visible,None])*z[visible,None]
                out[ti:bi,li:ri][visible]=np.sqrt(np.clip(pigment,0,1))
                cats[ti:bi,li:ri][visible]=3 if kind=='mass' else 2 if context else 1
    return np.round(255*out).astype(np.uint8),depths,cats


def montage(rows,out):
    w,h=720,406
    colors=(21,27,34),(238,232,218),(179,191,197)
    pad,margin=18,23
    allw=2*w+2*margin+pad
    scene=Image.new('RGB',(allw,102+len(rows)*(h+53)+14),colors[0])
    d=ImageDraw.Draw(scene)
    bold='/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'
    book='/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf'
    try:
        title=ImageFont.truetype(bold,30);label=ImageFont.truetype(bold,20)
        notes=ImageFont.truetype(book,19)
    except OSError:title=label=notes=ImageFont.load_default()
    d.text((margin,13),'Jižní Svahy / výhled mimo hratelnou mapu',font=title,fill=colors[1])
    d.text((margin,54),'Diagnostická rekonstrukce z herních dat. Není to screenshot z Unity.',font=notes,fill=colors[2])
    d.text((margin,82),'PŮVODNÍ · ŘEZ 170 m',font=label,fill=colors[1])
    d.text((margin+w+pad,82),'PILOT · SAMOSTATNÉ POZADÍ',font=label,fill=colors[1])
    for i,(name,baseline,pilot,stats) in enumerate(rows):
        y=114+i*(h+53)
        scene.paste(baseline.resize((w,h),Image.Resampling.LANCZOS),(margin,y))
        scene.paste(pilot.resize((w,h),Image.Resampling.LANCZOS),(margin+w+pad,y))
        d.text((margin,y+h+9),name,font=label,fill=colors[1])
        d.text((margin+w+pad,y+h+9),stats,font=notes,fill=colors[2])
    scene.save(out/'Zlin-Skyline-AB.jpg',quality=92,optimize=True)


def proof(out):
    size=(960,540)
    sky,houses=unpack_sky()
    rows=[]
    for title,foot,bearing,pitch,night,enabled,caption in SHOTS:
        near,ground=authored_projection(np.array(foot))
        view=camera(foot,ground,bearing,pitch)
        original,depth,near_mask=draw(near,view,night,size)
        if enabled:
            paint,dist,kind=draw(sky,view,night,(640,360),True)
            bg=np.array(Image.fromarray(paint).resize(size,Image.Resampling.BILINEAR))
            hit=(kind==3)
            assert not np.any(dist[hit]<170.01)
            stats=f'vzdálený výhled · {100*((near_mask==0)&np.any(original!=bg,axis=2)).mean():.1f} % plochy záběru'
        else:
            bg=original
            hit=None
            stats='mimo pilot: shodný záběr pixel po pixelu'
        result=np.where((near_mask!=0)[:,:,None],original,bg)
        assert np.array_equal(result[near_mask!=0],original[near_mask!=0])
        delta=int(np.any(original!=result,axis=2).sum())
        assert (delta>400 if enabled else delta==0),(title,delta)
        if enabled:assert hit.any(),title
        b,a=map(Image.fromarray,(original,result))
        b.save(out/(title+'-off.png'));a.save(out/(title+'-on.png'))
        rows.append((caption,b,a,stats))
        print(f'{title}: eye {np.round(view[0],3).tolist()}, near pixels {int((near_mask!=0).sum())} unchanged, added context {delta} pixels; visible mass pixels {int(hit.sum()) if enabled else 0}',flush=True)
    montage(rows,out)
    print(f'{len(sky)} triangles, {houses} masses; independent depth test and all four A/B checks PASS')


if __name__=='__main__':
    a=argparse.ArgumentParser()
    a.add_argument('--out',required=True,type=Path)
    opt=a.parse_args()
    opt.out.mkdir(parents=True,exist_ok=True)
    proof(opt.out)
