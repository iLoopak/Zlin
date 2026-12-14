"""Small offline reader for the exact ZL01 parcel, terrain and approach points."""
from math import hypot
from pathlib import Path
from struct import Struct

RES = Path(__file__).resolve().parents[2] / 'District' / 'Assets' / 'Resources'


class Tile:
    def __init__(self, tile, extras=False):
        with (RES / (tile + '.bytes')).open('rb') as f:
            def read(fmt):
                s = Struct('<' + fmt)
                return s.unpack(f.read(s.size))

            def points():
                return list(Struct('<ff').iter_unpack(f.read(8 * read('i')[0])))

            sig, self.x, self.z, right, back = read('4s4i')
            assert sig == b'ZL01'
            self.grid = [read(f'{1+(right-self.x)//4}f') for _ in range(self.z,back+1,4)]
            self.lots = {}
            for _ in range(read('i')[0]):
                way, roof, levels = read('ifi')
                self.lots[way] = (roof, levels, points(), points())
            if extras:
                self.layers = [points() for _ in range(4)]
                self.curb, self.trees, self.seats = points(), points(), points()

    def grade(self, x, z):
        x, z = (x-self.x)/4, (z-self.z)/4
        i,j = int(x),int(z)
        assert 0<=i<len(self.grid[0])-1 and 0<=j<len(self.grid)-1
        u,v = x-i,z-j
        a, b = self.grid[j][i+1], self.grid[j+1][i]
        if u+v<=1:
            return self.grid[j][i]*(1-u-v) + a*u + b*v
        return self.grid[j+1][i+1]*(u+v-1) + a*(1-v) + b*(1-u)


class Edge:
    """CW wall axis: u increases screen left, v increases outward, h is absolute."""
    def __init__(self, tile, way, start):
        top, _, ring, _ = tile.lots[way]
        self.tile = tile
        self.x, self.z = ring[start]
        x1,z1 = ring[(start+1)%len(ring)]
        dx, dz = x1-self.x, z1-self.z
        self.width = hypot(dx,dz)
        self.dx, self.dz = dx/self.width, dz/self.width
        heights = [tile.grade(*p) for p in ring]
        self.floor = min(heights)
        self.top = max(top,max(heights)+2.55)

    def xy(self, u, v=0):
        return self.x+self.dx*u-self.dz*v,self.z+self.dz*u+self.dx*v

    def uv(self, x, z):
        dx,dz = x-self.x,z-self.z
        return dx*self.dx+dz*self.dz, dz*self.dx-dx*self.dz

    def grade(self, u, v=0):
        return self.tile.grade(*self.xy(u,v))
