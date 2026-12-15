#!/usr/bin/env python3
"""Original Svit verge geometry; read only the already shipped survey as context."""
from __future__ import annotations

import argparse
from collections import defaultdict, Counter
import math
from pathlib import Path
import random
import struct

ROOT = Path(__file__).resolve().parents[2]
RES = ROOT / 'District/Assets/Resources'
TARGET = RES / 'SvitVerge.bytes'
BOUNDS = (244, 317, 6, 39)
LEAF = 6
GRASS = (0x576a3d, 0x667547, 0x72804b, 0x7d8554, 0x6d7645)
SHRUB = (0x3f512e, 0x50663c, 0x5d7144, 0x667849)
FALLEN = (0x7c5a36, 0x8e6138, 0x9b6d3e, 0x996c42, 0x6c523b, 0xa5814d)

# Deliberate, disconnected pockets; metres in the existing play space. No new turf.
# Along/across spreads are not bounds: candidate footprints are clipped to survey turf.
DRIFTS = (
    (249.7, 13.00, -9, 1.65, .46, 9), (255.0, 12.60, -8, 2.10, .64, 13),
    (264.7, 11.10, -5, 1.82, .37, 10), (275.9, 10.12, -9, 2.15, .55, 12),
    (286.8, 9.30, -10, 1.54, .38, 9), (297.0, 8.07, -9, 1.63, .49, 11),
    (307.2, 7.24, -6, 1.77, .44, 9),
    (260.4, 24.48, 16, 1.25, .48, 8), (272.2, 27.64, 16, 1.61, .46, 11),
    (287.4, 32.67, 16, 1.72, .46, 10), (299.0, 35.40, 10, 2.08, .73, 15),
    (313.3, 38.55, 12, 1.93, .66, 12),
)

# Small shade gardens setbacks from the road, not a row of clones or a hedge.
# First pair reads as loose broadleaf, the offset patch as copperleaf.
POCKETS = (
    (252.9, 17.72, .43, .32), (254.13, 17.35, .39, .42),
    (267.32, 23.88, .53, .47), (268.79, 24.38, .36, .34),
    (281.89, 19.55, .51, .41), (282.79, 20.14, .37, .33), (284.58, 20.39, .44, .40),
    (296.77, 25.78, .50, .47), (298.0, 24.70, .31, .29),
    (308.66, 17.22, .42, .41),
    (309.24, 31.34, .58, .48), (308.0, 30.75, .36, .36),
)

# Asymmetric litter crescents near trees that already exist in Prace.cs.
EDGES = (
    (251, 16, -100, 54, 1.92, 23), (266, 25, -136, 49, 1.69, 21),
    (284, 18, -151, 59, 2.21, 28), (294, 26, -137, 41, 1.88, 17),
    (307, 15, -82, 72, 1.77, 24),  (311, 31, -170, 48, 2.16, 26),
)


def mix(a, b, t):
    return a + (b - a) * t


def rgb(a):
    return ((a >> 16) & 255, (a >> 8) & 255, a & 255)


def ink(a, b, t):
    return tuple(round(mix(x, y, t)) for x, y in zip(rgb(a), rgb(b)))


def along(p, n, a):
    return p[0] + n[0] * a, p[1] + n[1] * a


def heading(deg):
    a = math.radians(deg)
    return math.cos(a), math.sin(a)


def cross(a, b, c):
    return (b[0]-a[0])*(c[1]-a[1]) - (c[0]-a[0])*(b[1]-a[1])


def edge_distance_sq(p, a, b):
    dx,dz=b[0]-a[0],b[1]-a[1]
    x,z=p[0]-a[0],p[1]-a[1]
    f=max(0,min(1,(x*dx+z*dz)/max(dx*dx+dz*dz,1e-12)))
    return (x-f*dx)**2 + (z-f*dz)**2


class Survey:
    def __init__(self):
        raw = (RES / 'Site.bytes').read_bytes()
        self.chart = memoryview(raw)[-960 * 636 * 4:]
        self.grid = struct.unpack_from('<11610f', raw)
        self.at = 4 * len(self.grid)

        def i(fmt):
            t = struct.unpack_from('<' + fmt, raw, self.at)
            self.at += struct.calcsize('<' + fmt)
            return t

        def points():
            n, = i('i')
            a = i(f'{2*n}f')
            return tuple(zip(a[::2], a[1::2]))

        self.houses = [(i('if'), points(), points()) for _ in range(i('i')[0])]
        self.faces = tuple(points() for _ in range(6))
        self.curbs, self.trees, self.benches, self.lamps, self.trolley = (points() for _ in range(5))
        assert self.at == len(raw) - len(self.chart), 'survey layout changed'
        self.turf, self.other = defaultdict(list), defaultdict(list)
        for k, v in enumerate(self.faces):
            assert len(v) % 3 == 0
            cells = self.turf if k == 5 else self.other
            for j in range(0, len(v), 3):
                t = v[j:j+3]
                lo, hi = min(p[0] for p in t), max(p[0] for p in t)
                a, b = min(p[1] for p in t), max(p[1] for p in t)
                if hi < BOUNDS[0]-2 or lo > BOUNDS[1]+2 or b < BOUNDS[2]-2 or a > BOUNDS[3]+2:
                    continue
                for cx in range(math.floor(lo/2), math.floor(hi/2)+1):
                    for cz in range(math.floor(a/2), math.floor(b/2)+1):
                        cells[cx, cz].append(t)

    def grade(self, p):
        x, z = (p[0] + 144) / 4, (p[1] + 176) / 4
        i, j = int(x), int(z)
        u, v = x - i, z - j
        h = i + 129*j
        a, b, c, d = (self.grid[h+j] for j in (0, 1, 129, 130))
        return a*(1-u-v)+b*u+c*v if u+v <= 1 else d*(u+v-1)+b*(1-v)+c*(1-u)

    def ground(self, p, lift=.100):
        return p[0], self.grade(p) + lift, p[1]

    def grass(self, p):
        x, z = p
        i, j = int(270 + x*2), int(322 + z*2)  # Site rows start at game chart row 38
        cell = int(x//2), int(z//2)
        if self.chart[4*(i+960*j)] != 27:
            return False

        def inside(t):
            d = tuple(cross(t[i-1], t[i], p) for i in range(3))
            return min(d) >= -1e-6 or max(d) <= 1e-6

        return any(inside(t) for t in self.turf[cell]) and not any(inside(t) for t in self.other[cell])

    def room(self, p, radius):
        x, z = p
        if not (BOUNDS[0]+radius <= x <= BOUNDS[1]-radius and BOUNDS[2]+radius <= z <= BOUNDS[3]-radius):
            return False
        return self.grass(p) and all(self.grass(along(p, heading(i*45), radius)) for i in range(8))


class Geometry:
    def __init__(self, survey):
        self.s = survey
        self.faces = []
        self.labels = Counter()

    def tri(self, a, b, c, shades, label, two=False, up=.0):
        d = tuple(b[i] - a[i] for i in range(3))
        e = tuple(c[i] - a[i] for i in range(3))
        n = (d[1]*e[2]-d[2]*e[1], d[2]*e[0]-d[0]*e[2], d[0]*e[1]-d[1]*e[0])
        width = math.sqrt(sum(w*w for w in n))
        if width < .0000004:
            return
        n = tuple(w/width for w in n)
        if two:
            # Thin leaves have a luminous back, not an inverted flat-game shadow.
            # Reverse winding for culling; normals bias to the bright side on both.
            direction = tuple(w * (1 if n[1]>=0 else -1) for w in n)
            n = direction[0]*(1-up), direction[1]*(1-up)+up, direction[2]*(1-up)
            d = math.sqrt(sum(w*w for w in n))
            n = tuple(w/d for w in n)
        elif label == 'leaf' and n[1] < 0:
            b, c, shades, n = c, b, (shades[0], shades[2], shades[1]), tuple(-w for w in n)
        self.faces.append(((a, b, c), n, shades, label))
        self.labels[label] += 1
        if two:
            self.faces.append(((b, a, c), n, (shades[1], shades[0], shades[2]), label))
            self.labels[label] += 1

    def blade(self, p, direction, lean, height, width, tint, dry=False):
        a = along(p, direction, lean*.39)
        tip = along(p, direction, lean)
        side = -direction[1], direction[0]
        v = tuple(self.s.ground(*t) for t in ((along(p, side, -width*.5), .093),
             (along(p, side, width*.5), .093), (along(a, side, -width*.31), .099+height*.63),
             (along(a, side, width*.31), .099+height*.63), (tip, .098+height)))
        base = ink(tint, 0x434d31, .42)
        mid = ink(tint, 0x9a975e, .19)
        end = ink(tint, 0xc2aa6a, .55 if dry else .21)
        for indices, shades in (((0,1,3),(base,base,mid)), ((0,3,2),(base,mid,mid)), ((2,3,4),(mid,mid,end))):
            self.tri(*(v[i] for i in indices), shades, 'grass', True, .55)

    def leaf(self, p, direction, length, width, height, rise, color, label):
        normal = (-direction[1], direction[0])
        centre=along(p, direction, length*.52)
        edge=along(p, direction, length*.83)
        end=along(p, direction, length)
        root=self.s.ground(p,height)
        spine=self.s.ground(centre,height + rise*.59 + length*.058)
        a=self.s.ground(along(centre,normal,-width*.50),height + rise*.44)
        b=self.s.ground(along(edge,normal,-width*.23),height + rise*.73)
        c=self.s.ground(along(edge,normal,width*.25),height + rise*.62)
        d=self.s.ground(along(centre,normal,width*.55),height + rise*.35 - length*.021)
        tip=self.s.ground(end,height + rise + length*.042)
        base=ink(color,0x382f24,.23)
        mid=ink(color,0xac9f64,.13)
        light=ink(color,0xb6ab70,.28 if label=='leaf' else .17)
        points, shades = (root,a,b,tip,c,d), (base,rgb(color),mid,light,mid,ink(color,0x4e5136,.09))
        if label == 'shrub':
            points, shades = (root,a,tip,d), (base,rgb(color),light,shades[-1])
        for i,(before,after) in enumerate(zip(points,points[1:]+points[:1])):
            self.tri(before,after,spine,(shades[i],shades[(i+1)%len(points)],mid),label,label=='shrub',.48)

    def twig(self, p, q, span, top, direction):
        d=(-direction[1],direction[0])
        tip=self.s.ground(q,top)
        base=self.s.ground(along(p,d,-span),.098)
        side=self.s.ground(along(p,d,span),.098)
        self.tri(base,side,tip,(rgb(0x453e2c),rgb(0x514633),rgb(0x675a3f)),'stem',True,.32)

    def crown(self, p, a, radius, rise, ink0, gen):
        # A low connected volume below a few separate sprays. The lobes have
        # deliberately uneven rims, not the same sphere rotated at each tree.
        axis=heading(a)
        lateral=(-axis[1],axis[0])
        tip=along(p,axis,radius*.14)
        chain=[]
        depth=gen.uniform(.72,.92)
        lens=[gen.uniform(.80,1.16) for _ in range(8)]
        for t,spread in ((.09,.77),(.53,.96),(.82,.55)):
            ring=[]
            for j in range(8):
                w=heading(j*45+7*t)
                rad=radius*spread*lens[j]*.67
                q=along(along(p,axis,rad*w[0]+radius*t*.14),lateral,rad*depth*w[1])
                ring.append(self.s.ground(q,.10+rise*.83*(t+gen.uniform(-.041,.039))))
            chain.append(ring)
        dark=ink(ink0,0x35402a,.28)
        top=ink(ink0,0x9aa466,.37)
        for i,row in enumerate(chain):
            for j,a in enumerate(row):
                b=row[(j+1)%8]
                if i+1<len(chain):
                    c,d=chain[i+1][(j+1)%8],chain[i+1][j]
                    tones=(dark,dark,top) if i<1 else (rgb(ink0),rgb(ink0),top)
                    self.tri(a,c,b,(tones[0],tones[2],tones[1]),'crown')
                    self.tri(a,d,c,(tones[0],tones[2],tones[2]),'crown')
                else:
                    self.tri(a,self.s.ground(tip,.10+rise*.83),b,(top,top,top),'crown')
        # Loose, folded surface leaves interrupt the silhouette on both the
        # low and sun-facing sides; the interior is not a set of round rocks.
        for j in range(24):
            phi=heading(137.5*j+axis[0]*24)
            band=gen.uniform(.17,.88)
            out=radius*(.17+.65*math.sqrt(1-band*band))*gen.uniform(.77,.98)
            start=along(along(p,axis,phi[0]*out),lateral,phi[1]*out*depth)
            d=heading(137.5*j+gen.uniform(-39,40)+axis[1]*12)
            n=(-d[1],d[0])
            size=radius*gen.uniform(.35,.76)
            width=size*gen.uniform(.24,.45)
            bend=along(start,d,size*.52)
            t=self.s.ground(start,.10+rise*band)
            l=self.s.ground(along(bend,n,-width),.104+rise*band+size*.095)
            r=self.s.ground(along(bend,n,width),.104+rise*band-size*.085)
            v=self.s.ground(along(start,d,size),.105+rise*band+gen.uniform(-.029,.064))
            leaf=ink(ink0,gen.choice((0x8e9d55,0x8a975e,0x789354)),gen.uniform(.20,.62))
            self.tri(t,l,v,(dark,leaf,top),'spray',True,.52)
            self.tri(t,v,r,(dark,top,rgb(ink0)),'spray',True,.52)

    def grow(self):
        for j,(x,z,axis,long,short,count) in enumerate(DRIFTS):
            r=random.Random(3109+97*j)
            tangent=heading(axis)
            normal=(-tangent[1],tangent[0])
            for i in range(count):
                taper=.55+.45*math.sin(math.pi*(i+.5)/count)
                p=along(along((x,z),tangent,long*r.uniform(-1,1)),normal,short*r.uniform(-1,1)*taper)
                if not self.s.room(p,.65):
                    continue
                young=r.uniform(.76,1.20)
                for k in range(r.randrange(3,6)+(i%4==0)):
                    t=heading(axis-12+37*k+r.uniform(-21,21))
                    root=along(p,t,r.uniform(-.067,.078))
                    self.blade(root,t,r.uniform(.055,.185),r.uniform(.072,.164)*young,
                               r.uniform(.019,.046),r.choice(GRASS),dry=(k==2 and j%2==0))

        for j,(x,z,radius,top) in enumerate(POCKETS):
            p=x,z
            if not self.s.room(p,radius+1.07):
                continue
            r=random.Random(7481+151*j)
            hull=random.Random(5081+19*j)
            for k,(g,size) in enumerate(((.70,.57),(.89,.46),(1,.57))):
                axis=heading(143*k+21*j)
                mid=along(p,axis,radius*(.40 if k<2 else .06))
                self.crown(mid,143*k+21*j,radius*size,top*g,
                           SHRUB[(j+k+1)%len(SHRUB)],hull)
            for k in range(7+r.randrange(3)):
                t=heading(118*k+r.uniform(-40,40))
                at=along(p,t,r.uniform(.10,.48)*radius)
                length=radius*r.uniform(.31,.53)
                # Tip shapes separate under oblique light; open gaps between sprays.
                w,h=length*r.uniform(.4,.60),.10+top*r.uniform(.35,.68)
                self.twig(p,at,.014,h,t)
                self.leaf(at,t,length,w,h,r.uniform(-.043,.061),r.choice(SHRUB),'shrub')
                b=along(p,t,r.uniform(.27,.53)*radius)
                if k%2==0:
                    self.leaf(b,heading(118*k+r.uniform(-65,65)),length*.66,length*.33,
                              .10+top*r.uniform(.16,.44),r.uniform(-.038,.052),
                              0x796748 if j in (6,9) and k%3==0 else r.choice(SHRUB),'shrub')

        for j,(x,z,axis,window,reach,count) in enumerate(EDGES):
            r=random.Random(9089+j*761)
            for i in range(count):
                n=heading(axis+r.uniform(-window,window))
                p=along((x,z),n,reach*r.uniform(.48,1.26))
                if not self.s.room(p,.59):
                    continue
                s=r.uniform(.044,.124)
                self.leaf(p,heading(r.uniform(0,360)),s,s*r.uniform(.31,.62),
                          r.uniform(.111,.129),r.uniform(-.004,.012),
                          r.choice(FALLEN),'leaf')

    def validate(self):
        nearest = None
        bounds=[1e6,-1e6,1e6,-1e6]
        for face,_,_,label in self.faces:
            for x,y,z in face:
                bounds=[min(bounds[0],x),max(bounds[1],x),min(bounds[2],z),max(bounds[3],z)]
                assert self.s.room((x,z),.29), ('turf/curb',label,x,z)
                h=y-self.s.grade((x,z))-.1
                assert -.012 < h < .52, ('plant height',label,h)
                nearest=h if nearest is None else min(nearest,h)
            # Longest spans here are < 0.27 m. Verify edge midpoints and centroid too.
            for x,z in [(sum(p[0] for p in face)/3,sum(p[2] for p in face)/3)]+[
                 ((q[0]+face[i-1][0])*.5,(q[2]+face[i-1][2])*.5) for i,q in enumerate(face)]:
                assert self.s.grass((x,z)), ('surface at edge', label, x, z)
        border=1e8
        edges={}
        for x,z in {(p[0],p[2]) for face,_,_,_ in self.faces for p in face}:
            q=int(x//2),int(z//2)
            if q not in edges:
                edges[q]=[(t[i-1],t[i]) for u in range(q[0]-2,q[0]+3)
                           for v in range(q[1]-2,q[1]+3) for t in self.s.other[u,v] for i in range(3)]
            distance=min((edge_distance_sq((x,z),a,b) for a,b in edges[q]),default=1e8)
            border=min(distance,border)
        assert border>=1.45**2,'paved or vehicle sightline setback'
        print(f'Closest candidate vertex to a surveyed paved triangle: {math.sqrt(border):.3f} m')
        cells={(math.floor(sum(p[0] for p in f)/3/64),math.floor(sum(p[2] for p in f)/3/64)) for f,_,_,_ in self.faces}
        print(f'{len(self.faces)} triangles, {len(self.faces)*3} vertices, {len(cells)} batches {sorted(cells)}; {dict(self.labels)}')
        print('bounds: ' + ', '.join(f'{x:.2f}m' for x in bounds) + f'; lowest root {nearest*1000:.1f} mm')
        assert len(cells)<=2 and len(self.faces) <= 10300, 'district art budget'

    def pack(self):
        vertices={}
        indices=[]
        for points, normal, colors, _ in self.faces:
            for p,col in zip(points,colors):
                record=struct.pack('<6f4Bf',*p,*normal,*col,LEAF,0.0)
                indices.append(vertices.setdefault(record,len(vertices)))
        print(f'{len(vertices)} distinct upload vertices; the two-sided leaves share their matching vertices')
        return (struct.pack('<4sii',b'ZCK1',len(vertices),len(indices)) +
                b''.join(vertices) + struct.pack(f'<{len(indices)}i',*indices))


if __name__ == '__main__':
    args=argparse.ArgumentParser()
    args.add_argument('--check',action='store_true',help='validate and verify byte-for-byte, do not overwrite')
    run=args.parse_args()
    mesh=Geometry(Survey()); mesh.grow(); mesh.validate()
    baked=mesh.pack()
    if run.check:
        assert TARGET.read_bytes()==baked,'Svit verge kit differs from the authored survey'
    else:
        TARGET.write_bytes(baked)
    print(f'{TARGET.name}: {len(baked):,} bytes')
