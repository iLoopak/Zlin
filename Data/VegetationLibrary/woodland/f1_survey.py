"""Small standard-library reader for the packed, already released F1 trail."""
from dataclasses import dataclass
from math import floor, hypot
from pathlib import Path
from struct import Struct


REPO = Path(__file__).resolve().parents[3]
RESOURCES = REPO / 'District' / 'Assets' / 'Resources'
SOURCE = RESOURCES / 'VrsavaTrail.bytes'
CELL = 64
TRACK_ID = 111734652


@dataclass(frozen=True)
class Tree:
    x: float
    z: float
    height: float
    kind: int
    seed: float
    hit: int


@dataclass(frozen=True)
class Tile:
    x: int
    z: int
    ink: bytes
    layers: list
    trees: list


def points(data):
    return [t for t in Struct('<2f').iter_unpack(data)]


class Forest:
    def __init__(self, path=SOURCE):
        with path.open('rb') as f:
            def read(fmt):
                r=Struct('<'+fmt)
                return r.unpack(f.read(r.size))

            def ring():
                return points(f.read(read('i')[0]*8))

            mark,self.x0,self.z0,self.x1,self.z1=read('4s4i')
            if mark!=b'ZF01':
                raise ValueError(f'Unsupported trail {mark!r}')
            self.w=(self.x1-self.x0)//4+1
            self.h=(self.z1-self.z0)//4+1
            self.heights=read(f'{self.w*self.h}f')
            self.legs={}
            for _ in range(read('i')[0]):
                way,width=read('qf')
                self.legs[way]=(width,ring())
            self.runout=ring()
            self.closed=[ring() for _ in range(read('i')[0])]
            self.tiles={}
            for _ in range(read('i')[0]):
                u,v=read('2i')
                ink=f.read(CELL*CELL)
                layers=[ring() for _ in range(8)]
                trees=[Tree(*read('3fifi')) for _ in range(read('i')[0])]
                self.tiles[u,v]=Tile(u,v,ink,layers,trees)
                for _ in range(read('i')[0]):
                    read('qifi')
                    ring();ring()
            if f.read(1):
                raise ValueError('Unexpected trailing F1 bytes.')

    def height(self, p):
        x,z=p
        fx,fz=(x-self.x0)*.25,(z-self.z0)*.25
        u,v=floor(fx),floor(fz)
        if not (0<=u<self.w-1 and 0<=v<self.h-1):
            raise ValueError(f'Point outside F1 grade: {p}')
        fx,fz=fx-u,fz-v
        i=v*self.w+u
        a,b,c,d=self.heights[i],self.heights[i+1],self.heights[i+self.w],self.heights[i+self.w+1]
        if fx+fz<=1:
            return a*(1-fx-fz)+b*fx+c*fz, ((b-a)*.25,(c-a)*.25)
        return d*(fx+fz-1)+b*(1-fz)+c*(1-fx), ((d-c)*.25,(d-b)*.25)

    def tile(self, p):
        return self.tiles.get(tuple(floor(q/CELL)*CELL for q in p))

    def ink(self, p):
        tile=self.tile(p)
        e,n=map(floor,p)
        return 0 if tile is None else tile.ink[(n-tile.z)*CELL+e-tile.x]

    def project(self,p,way=TRACK_ID):
        _,axis=self.legs[way]
        best=(float('inf'),0.,0.)
        walked=0.
        for a,b in zip(axis,axis[1:]):
            nx,nz=b[0]-a[0],b[1]-a[1]
            length=hypot(nx,nz)
            if length<1e-8:
                continue
            dx,dz=(p[0]-a[0]),(p[1]-a[1])
            t=max(0.,min(length,(dx*nx+dz*nz)/length))
            distance=hypot(dx-nx*t/length,dz-nz*t/length)
            if distance<best[0]:
                best=(distance,walked+t,(nx*dz-nz*dx)/length)
            walked+=length
        return best

    def along(self,s,side=0.,way=TRACK_ID):
        _,axis=self.legs[way]
        for a,b in zip(axis,axis[1:]):
            x,z=b[0]-a[0],b[1]-a[1]
            distance=hypot(x,z)
            if distance<1e-8:
                continue
            if s<=distance:
                return a[0]+(x*s-z*side)/distance,a[1]+(z*s+x*side)/distance
            s-=distance
        raise ValueError('Station outside requested leg.')

    def edge(self, p):
        return max(width-self.project(p,way)[0] for way,(width,_) in self.legs.items())
