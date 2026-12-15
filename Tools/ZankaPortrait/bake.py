"""Bake the portrait into a deterministic, checked ZP02 stream."""
import argparse,struct
from pathlib import Path
from sculpt import np,skin,join,fade,unit,hand
from detail import detail
from groom import compose,pencil


def carriage(obj):
    # Raise her chin a few degrees and let the part fall off the vertical.
    # This is the neutral shape, not an override on the actor's animation.
    x,y,z=obj.v.T
    drop=fade(y,175,280)
    obj.v[:,1]-=drop*12
    obj.v[:,0]-=drop*5
    az,el=np.deg2rad([4.1,-3.15])
    c,s=np.cos(az),np.sin(az)
    rot=np.array([[c,-s,0],[s,c,0],[0,0,1]])
    c,s=np.cos(el),np.sin(el)
    rot=rot@np.array([[1,0,0],[0,c,-s],[0,s,c]])
    weight=obj.w[:,None]
    neutral=obj.v-[0,47,-14]
    obj.v+=weight*(neutral@rot.T-neutral)
    obj.n=unit(obj.n+weight*(obj.n@rot.T-obj.n))
    return obj


def export(part,out):
    record=np.zeros(len(part.v),dtype=[('p','<3f'),('n','<3f'),('c','4u1'),('w','u1')])
    record['p']=part.v*[-.001,.001,.001]
    record['n']=part.n*[-1.,1.,1.]
    record['c'][:,:3]=np.round(part.c).clip(0,255)
    record['c'][:,3]=part.m
    record['w']=np.round(part.w*255).clip(0,255)
    assert len(record)<65000 and record.itemsize==29
    assert np.isfinite(part.v).all() and np.isfinite(part.n).all()
    assert np.min(np.linalg.norm(part.n,axis=1))>.96
    assert part.f.min()>=0 and part.f.max()<len(record)
    assert np.all(part.f!=np.roll(part.f,1,axis=1))
    out.write(record.tobytes())
    out.write(part.f[:,::-1].astype('<u2').tobytes())


if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('source',type=Path)
    parser.add_argument('destination',type=Path)
    parser.add_argument('--lod',choices=['both','studio','street'],default='both')
    a=parser.parse_args()
    a.destination.mkdir(parents=True,exist_ok=True)
    for fine,label in [(False,'Street'),(True,'')]:
        if (fine and a.lod=='street') or (not fine and a.lod=='studio'):
            continue
        path=a.source/f'source-{int(fine)}.npz'
        mesh=[skin(path),detail(path,fine),compose(fine),pencil()]
        for part in mesh:
            print(part.name, len(part.v),len(part.f))
        obj=carriage(join('Žanka',mesh))
        print(label or 'Studio',len(obj.v),len(obj.f),'range (mm):',obj.v.min(axis=0).round(2),obj.v.max(axis=0).round(2))
        sleeve=hand(path)
        print(sleeve.name,len(sleeve.v),len(sleeve.f),sleeve.v.min(axis=0).round(),sleeve.v.max(axis=0).round())
        with (a.destination/('ZankaPortrait'+label+'.bytes')).open('wb') as out:
            out.write(struct.pack('<4sIIII',b'ZP02',len(obj.v),obj.f.size,len(sleeve.v),sleeve.f.size))
            export(obj,out)
            export(sleeve,out)
