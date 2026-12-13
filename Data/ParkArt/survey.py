"""Small independent reader for the Centre survey used by the landscaping bake."""
from pathlib import Path
from struct import Struct
from math import floor

ROOT=Path(__file__).resolve().parents[2]
RES=ROOT/'District'/'Assets'/'Resources'


class Tile:
    def __init__(self,name='Centre'):
        with (RES/(name+'.bytes')).open('rb') as f:
            def read(fmt):
                s=Struct('<'+fmt)
                return s.unpack(f.read(s.size))
            def points():
                return list(Struct('<ff').iter_unpack(f.read(8*read('i')[0])))
            magic,self.x0,self.z0,self.x1,self.z1=read('4s4i')
            assert magic==b'ZL01'
            self.nx=(self.x1-self.x0)//4+1
            self.grid=[read(str(self.nx)+'f') for _ in range((self.z1-self.z0)//4+1)]
            self.parcels=[]
            for _ in range(read('i')[0]):
                key,top,levels=read('ifi')
                self.parcels.append((key,top,levels,points(),points()))
            self.surfaces=[points() for _ in range(4)]
            self.curbs=points()
            self.trees=points()
            self.benches=points()
            self.cx,self.cz,self.cw,self.ch=read('4i')
            self.chart=f.read()
            assert len(self.chart)==self.cw*self.ch

    def surface(self,x,z):
        u,v=floor(2*(x-self.cx)),floor(2*(z-self.cz))
        if not (0<=u<self.cw and 0<=v<self.ch):
            return -1
        return self.chart[v*self.cw+u]

    def height(self,x,z):
        u,v=(x-self.x0)/4,(z-self.z0)/4
        i,j=floor(u),floor(v)
        u-=i
        v-=j
        a,b=self.grid[j][i+1],self.grid[j+1][i]
        if u+v<=1:
            return self.grid[j][i]*(1-u-v)+a*u+b*v
        return self.grid[j+1][i+1]*(u+v-1)+a*(1-v)+b*(1-u)
