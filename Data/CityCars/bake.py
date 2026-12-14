"""Blender 4.3: three original coachbuilt bodies in real Fleet.cs coordinates.

Blender XYZ = game X Z Y (front = +Y). Raw vertices are snapped to 0.1 mm.
The three primary vehicle colours are assigned in Fleet, not in this file.
"""
from collections import namedtuple
from math import cos, sin, pi
from pathlib import Path
import re
from struct import pack
import sys
import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
RES = ROOT/'District/Assets/Resources'
PROFILE = namedtuple('Fleet', 'l w belt h back tail brow cowl rear front r corner')
STYLES = {0:'CityHatch', 1:'CitySedan', 4:'CityVan'}
PAINT = (0xff00ff, 12)  # replaced with the game's paint during assembly
TRIM, SEAL = (0x21262e, 0), (0x10161d, 0)
ALU, BRIGHT = (0x818b93, 20), (0xc1cccd, 20)
LENS, TINT = (0x304559, 19), (0x1e2b3c, 19)
RED, SIGNAL = (0x95222c, 20), (0xc76416, 20)
SIDES = (-1, 1)
UP = (0, 0, 1)
DOWN = (0, 0, -1)

def mix(a, b, t):
    return a + (b-a)*t

def sat(t):
    return max(0, min(1, t))

def steps(a, b, n):
    return [mix(a,b,j/n) for j in range(n+1)]

def profiles():
    source = (ROOT/'District/Assets/Scripts/Fleet.cs').read_text()
    table = source.split('Body[] profiles={')[1].split('};')[0]
    return [PROFILE(*map(float, line.replace('f','').split(',')))
            for line in re.findall(r'new\("[^"]+",([^\)]*)\)', table)]

class Skin:
    """Independent smoothing islands. Hard folds separate, colours need not."""
    def __init__(self):
        self.points, self.faces, self.inks = {}, [], []
        self.group = 0

    def face(self, ink, outside, *points):
        p = [Vector(q) for q in points]
        if (p[1]-p[0]).cross(p[2]-p[0]).dot(Vector(outside)) < 0:
            points = reversed(points)
        self.faces.append([self.points.setdefault((self.group,tuple(round(x,5) for x in q)), len(self.points))
                           for q in points])
        self.inks.append(ink)

    def grid(self, xs, ys, at, outward, ink):
        self.group += 1
        for i,(x,a) in enumerate(zip(xs,xs[1:])):
            for j,(y,b) in enumerate(zip(ys,ys[1:])):
                key = ink(i,j) if callable(ink) else ink
                n = outward((x+a)/2, (y+b)/2) if callable(outward) else outward
                self.face(key,n,at(x,y),at(a,y),at(a,b),at(x,b))

    def panel(self, ink, outside, *points):
        self.group += 1
        self.face(ink,outside,*points)

    def box(self, ink, x,y,z, w,l,h):
        X,Y,Z = [v/2 for v in (w,l,h)]
        for s in SIDES:
            self.grid([-X,X],[-Z,Z],lambda a,b:(x+a,y+s*Y,z+b),(0,s,0),ink)
            self.grid([-Y,Y],[-Z,Z],lambda a,b:(x+s*X,y+a,z+b),(s,0,0),ink)
            self.grid([-X,X],[-Y,Y],lambda a,b:(x+a,y+b,z+s*Z),(0,0,s),ink)

    def finish(self, name):
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata([q for g,q in self.points], [], self.faces)
        mesh.update()
        if mesh.validate(verbose=True):
            raise ValueError(f'Invalid geometry: {name}')
        for p in mesh.polygons:
            p.use_smooth = True
        o = bpy.data.objects.new(name, mesh)
        bpy.context.scene.collection.objects.link(o)
        # Workbench materials for artists editing a saved source scene.
        slots = {key:i for i,key in enumerate(dict.fromkeys(self.inks))}
        for key in slots:
            rgb,kind = key[:2]
            mat = bpy.data.materials.new(f'{name}/{kind:02d}/{rgb:06x}')
            mat.diffuse_color = tuple(((rgb >> shift & 255)/255)**2.2 for shift in (16,8,0))+(1,)
            mat.roughness = .17 if kind==19 else .28 if kind==12 else .48
            mesh.materials.append(mat)
        mesh.polygons.foreach_set('material_index',[slots[ink] for ink in self.inks])
        return mesh

class Car(Skin):
    def __init__(self, style, f):
        super().__init__()
        self.style, self.f = style, f
        self.hatch, self.sedan, self.van = style==0, style==1, style==4
        self.L, self.W, self.H = f.l, f.w, f.h
        self.rad = .145 if self.van else .21 if self.hatch else .258
        self.run = f.l-self.rad
        self.sill = .208 if self.van else .155
        self.lip = .33 if self.van else .235
        self.base = f.w-(.019 if self.van else .052)
        self.top = f.w*(.918 if self.van else .782 if self.hatch else .751)
        self.hinge = f.cowl-.23
        self.post = self.hinge-1.145
        self.rear = -.982 if self.hatch else -1.183 if self.sedan else -1.34
        self.bodyEdge = f.belt-(.13 if self.van else .101)
        # station around each end, concentrated near wraparound lamps
        self.us = [0,.16,.28,.39,.455,.54,.625,.70,.765,.813,.867,.922,.963,.988,1]
        self.across = [-u for u in self.us[:0:-1]]+self.us

    def shoulder(self,y):
        f = self.f
        rear = sat((-y-.24)/(self.run-.24))
        front = sat((y-f.cowl)/(self.run-f.cowl))
        return f.belt + (.008 if self.van else .055 if self.hatch else .04)*rear**2 - .043*front**2

    def fore(self,t):
        return mix(self.f.cowl, self.f.brow, t)+(.083 if self.van else .052)*sin(t*pi)

    def aft(self,t):
        return mix(self.f.back,self.f.tail,t)-(.018 if self.van else .049)*sin(t*pi)

    def bow(self,e):
        return (.115 if self.van else .158) if e>0 else (.114 if self.van else .184)

    def side(self,s,y,z,d=0):
        """Side from bumper tangent to bumper tangent, with one continuous shoulder."""
        h = self.shoulder(y)
        w = self.W
        if z < self.bodyEdge:
            toe = sat((self.lip-z)/(self.lip-self.sill))
            dx = .007*sin(pi*sat((z-.32)/(self.bodyEdge-.32))) - toe*.044
        else:
            t = sat((z-self.bodyEdge)/(h-self.bodyEdge))
            dx = mix(0,self.base-w,t*t)
        return s*(w+dx+d), y, z

    def flank(self,s):
        f,R = self.f,self.f.r+.046
        y0,y1 = -self.run,self.run
        normal = (s,0,0)
        def panel(a,b):
            grid = steps(a,b, max(1,round((b-a)/.19)))
            self.grid(grid,[self.sill,self.lip],lambda y,z:self.side(s,y,z),normal,TRIM)
            self.grid(grid,[self.lip,.316,.48,.595,self.bodyEdge] if not self.van else
                      [self.lip,.432,.59,.79,self.bodyEdge],lambda y,z:self.side(s,y,z),normal,PAINT)

        cut = R+.043
        y = y0
        joints = []
        for ax in (f.rear,f.front):
            start, end = ax-cut, ax+cut
            panel(y,start)
            us = steps(-pi/2,pi/2,20)
            def arch(a,u,d=0):
                return self.side(s,ax+u*sin(a), f.r+u*cos(a),d)
            self.grid(us,[-.278,0],lambda a,d:arch(a,R,d),
                      lambda a,d:(0,-sin(a),-cos(a)),SEAL)
            self.grid(us,[0,.25,.68,1],
                      lambda a,t:arch(a,mix(R,cut,t),.023*sin(pi*t)),
                      normal,TRIM if self.van else PAINT)
            self.grid(us,[0,.47,.77,1],
                      lambda a,t:self.side(s,ax+cut*sin(a),mix(f.r+cut*cos(a),self.bodyEdge,t)),
                      normal,PAINT)
            for sign in SIDES:
                self.grid([R,cut],[self.sill,self.lip,f.r] if self.lip<f.r else [self.sill,f.r],
                          lambda u,z:self.side(s,ax+sign*u,z),normal,TRIM if self.van else PAINT)
                self.grid([-.278,0],[self.sill,f.r],lambda d,z:self.side(s,ax+sign*R,z,d),
                          (0,-sign,0),SEAL)
            joints.extend(ax+cut*sin(a) for a in us)
            y = end
        panel(y,y1)
        knots = sorted(set([y0,y1]+joints+steps(f.rear+cut,f.front-cut,13)[1:-1]))
        self.grid(knots,[0,.23,.53,.85,1],
                  lambda y,t:self.side(s,y,mix(self.bodyEdge,self.shoulder(y),t)),normal,PAINT)
        # Folded metal and a narrow highlight along the sill, inside the arches only.
        a,b = f.rear+cut+.018,f.front-cut-.018
        self.grid([a,b],[self.lip-.067,self.lip-.041,self.lip-.019],
                  lambda y,z:self.side(s,y,z,.009),normal,TRIM if self.hatch else ALU)
        def seam(y0,z0,y1,z1):
            self.grid([0,1],[-.0045,.0045],lambda t,d:self.side(s,mix(y0,y1,t)+d,mix(z0,z1,t),.009),
                      normal,TRIM)
        for door in (self.hinge,self.post):
            lo = max(f.r+cut+.014,self.lip) if min(abs(door-ax) for ax in (f.front,f.rear))<cut else self.lip
            seam(door-.033,lo,door,self.bodyEdge)
            self.grid([-.005,.005],[0,.25,.5,.75,1],
                      lambda d,t:self.side(s,door+d,mix(self.bodyEdge,self.shoulder(door),t),.004),normal,TRIM)
        if not self.van:
            seam(a+.079,self.lip,a+.026,.403)
            seam(a+.026,.403,self.rear,self.bodyEdge)
        for y in (self.post+.136,self.post-.166 if self.van else self.rear+.166):
            h = self.bodyEdge-.04
            self.grid([y-.11,y+.11],[h-.034,h+.015],lambda y,z:self.side(s,y,z,.011),normal,TRIM)
            self.box(TRIM if self.van else BRIGHT,s*(self.W+.022),y,h,.026,.162,.026)
        if self.van:
            for a,b in [(y0+.02,f.rear-cut-.015),(f.rear+cut+.02,f.front-cut-.02),(f.front+cut+.02,y1-.02)]:
                self.grid([a,b],[.438,.495,.547],lambda y,z:self.side(s,y,z,.016),normal,TRIM)
        else:
            # Door pressing rolls the long, otherwise flat side toward the sill.
            # The hatch wears a rubbing strip, the saloon a cleaner shadow fold.
            line=[self.lip+.057,self.lip+.079,self.lip+.095,self.lip+.119]
            def rocker(y,i):
                offset=(.001,.023,.020,.001)[i]
                tilt=.052*sat((b-y)/(b-a))
                return self.side(s,y,line[i]+tilt,offset)
            self.grid(steps(a+.023,b-.023,8),[0,1,2,3],rocker,normal,
                      lambda i,j:PAINT if self.sedan else TRIM if j!=1 else ALU)
            if s==1:
                center=f.rear-.137
                lip=self.bodyEdge-.007
                self.grid(steps(0,2*pi,16),[.071,.078],
                          lambda k,r:self.side(s,center+r*cos(k),lip+r*sin(k),.007),normal,TRIM)
            y=f.front-.17
            self.grid([y-.058,y+.058],[self.bodyEdge-.021,self.bodyEdge+.011],
                      lambda y,z:self.side(s,y,z,.009),normal,SIGNAL if self.hatch else BRIGHT)
        # Mirror boot, rounded cap and glass, all inside the stock +22 cm envelope.
        y,z = f.cowl-.365,f.belt+(.251 if self.van else .105)
        x = self.W+.103
        self.box(TRIM,s*(self.W-.012),y+.032,z-.034,.199,.073,.059)
        ht = .122 if self.van else .069
        def rim(a,t):
            return s*(x+.105*t*sin(a)),y+.084*t*cos(a),z
        ring = steps(0,pi*2,12)
        levels = [(-ht,.72),(-ht*.62,1),(.001,1),(ht*.73,.87),(ht,.51)]
        def mirror(a,i):
            dz,t = levels[i];u,v,_=rim(a,t)
            return u,v,z+dz
        self.grid(ring,list(range(len(levels))),mirror,lambda a,i:(s*sin(a),cos(a),0),
                  lambda i,j:TRIM if self.van or j<2 else PAINT)
        self.panel(TRIM if self.van else PAINT,UP,*[mirror(a,4) for a in ring[:-1]])
        self.panel(TRIM,DOWN,*[mirror(a,0) for a in ring[:-1]])
        self.grid([-.073,.073],[-ht*.59,ht*.55],lambda u,v:(s*(x+u),y-.086,z+v),(0,-1,0),LENS)

    def end(self,e,u,z,d=0):
        """Bowed centre and a tangent fillet at each end. d offsets normal to the skin."""
        w = self.side(1,e*self.run,z)[0]
        roll = sat((z-self.bodyEdge)/(self.shoulder(e*self.run)-self.bodyEdge))
        r = self.rad-.012-.05*sat((self.lip-z)/(self.lip-self.sill))-.03*roll**2
        k = .74
        t = sat((abs(u)-k)/(1-k))*pi/2
        sign = 1 if u>=0 else -1
        x = sign*((w-r)*min(1,abs(u)/k)+(r+d)*sin(t))
        y = e*(self.run+(r+d)*cos(t)+.012*(1-min(1,abs(u)/k)**2))
        return x,y,z

    def bumper(self,e):
        front = e>0
        hi = self.bodyEdge
        low = self.sill
        cut = self.shoulder(e*self.run)
        def normal(u,z):
            a=sat((abs(u)-.74)/.26)*pi/2
            return (-sin(a) if u<0 else sin(a),e*cos(a),0)
        # Undertray, bumper, crease below the lamps and upper roll.
        self.grid(self.across,[low,self.lip-.014,self.lip],lambda u,z:self.end(e,u,z),normal,TRIM)
        self.grid(self.across,[self.lip,self.lip+.049,.426,.555,hi-.128,hi],
                  lambda u,z:self.end(e,u,z),normal,lambda i,j:TRIM if self.van and j<3 else PAINT)
        self.grid(self.across,[hi,hi+.011,mix(hi,cut,.46),mix(hi,cut,.8),cut],
                  lambda u,z:self.end(e,u,z),normal,PAINT)

        def band(s,a,b,lo,top,d,ink,rake=0,taper=0):
            us=[a]+[u for u in self.us if a+.003<u<b-.003]+[b]
            def sample(u,t):
                k=(u-a)/(b-a)
                return self.end(e,s*u,mix(lo,top,t)+k*(rake+(t-.5)*taper),d)
            self.grid(us,[0,1],sample,lambda u,t:normal(u*s,0), ink)

        plate = .24/(self.W-self.rad+.012)*.74
        for s in SIDES:
            if front:
                l = self.lip
                width = .598 if self.sedan else .669 if self.hatch else .557
                band(s,0,width,l+.011,l+.151,.012,SEAL, .011,-.043)
                for i in range(2):
                    band(s,0,width-.05,l+.053+i*.043,l+.066+i*.043,.019,(0x404550,20),.005)
                band(s,width+.026,.843,l+.014,l+.166,.014,TRIM,.022,-.038)
                band(s,width+.083,.801,l+.053,l+.093,.022,ALU)
                g = .413 if self.sedan else .374 if self.hatch else .399
                band(s,0,g,hi-(.132 if self.hatch else .217),hi-.019,.015,TRIM,.024,-.024)
                if self.sedan:
                    band(s,0,g,hi-.217,hi-.205,.021,BRIGHT)
                    band(s,0,g,hi-.037,hi-.016,.024,BRIGHT,.008)
                    for i in range(3):
                        band(s,.018,g-.013,hi-.171+.044*i,hi-.158+.044*i,.024,ALU)
                elif self.hatch:
                    band(s,0,g,hi-.067,hi-.043,.024,BRIGHT,.009)
                else:
                    for i in range(4):
                        band(s,0,g,hi-.205+.041*i,hi-.183+.041*i,.024,(0x4f535d,20))
                z = l+.215
            else:
                z=hi-.178
                band(s,0,plate+.061,z-.101,z+.108,.01,TRIM if self.hatch else (0x414951,20))
                if self.van:
                    band(s,.001,.012,.439,hi,.014,SEAL)
                    band(s,.013,.611,.435,.451,.018,ALU)
                    band(s,.607,.625,.444,hi,.016,TRIM)
                else:
                    band(s,0,.751,self.lip+.086,self.lip+.105,.015,TRIM,.014)
                    band(s,.738,.75,self.lip+.104,hi-.039,.016,TRIM)
                    band(s,0,.794,low+.058,low+.116,.014,(0x2a3038,0))
                    if self.hatch:band(s,.08,.304,hi-.054,hi-.028,.017,TRIM)
                band(s,.586,.846,low+.068,low+.111,.017,RED,.029)
                band(s,.015,.443,hi-.056,hi-.034,.015,ALU if not self.van else TRIM)
                if self.sedan:
                    band(s,0,.91,low+.036,low+.051,.016,ALU)
                    band(s,.494,.657,low+.05,low+.103,.019,SEAL)
            band(s,0,plate+.023,z-.07,z+.07,.027,TRIM)
            band(s,0,plate,z-.054,z+.054,.033,(0xe9e5d3,0))
            if s==-e:band(s,plate-.039,plate,z-.054,z+.054,.036,(0x20468e,0))
            for j in range(3):
                band(s,plate*(.1+.25*j),plate*(.191+.25*j),z-.028,z+.028,.036,(0x59636a,0))

            # Each bank is a single contiguous group in the game stream. White
            # and red lenses use the existing moving light levels; trim is not lit.
            slot = int(s>0)+(0 if front else 2)
            def optic(col,level=0):
                return (col,20,level,slot)
            if front:
                a = g+.025
                bottom = hi-(.132 if self.sedan else .178 if self.hatch else .246)
                top = hi-.049
                rise = .033 if self.sedan else .042
                band(s,a-.016,.933,bottom-.015,top+.011,.019,SEAL,rise+.016,-.038)
                band(s,a,.918,bottom,top,.025,optic(0x485865),rise+.016,-.038)
                band(s,a,.896,top-.036,top,.031,optic(0xe7f3ff,1.51),rise)
                if self.hatch:
                    band(s,a,.493,bottom,top-.029,.031,optic(0xffedcd,1.1))
                    band(s,.486,.754,bottom+.023,top-.031,.031,optic(0xb7c2c2),.027)
                    band(s,.492,.682,bottom+.033,top-.041,.036,optic(0xfff0d7,3.2),.027)
                elif self.sedan:
                    for j in range(2):
                        k = a+.023+j*.156
                        band(s,k,k+.119,bottom+.015+j*.01,top-.036+j*.01,.036,optic(0xf8f8e6,3.2),.008)
                    band(s,.722,.858,bottom+.046,bottom+.065,.033,optic(0xb5cdd7,.37),.023)
                else:
                    band(s,a+.022,.709,bottom+.029,top-.031,.031,optic(0xabbcc5),.03)
                    band(s,a+.037,.58,bottom+.048,top-.062,.037,optic(0xffe6aa,3.2),.018)
                    band(s,.601,.738,bottom+.052,top-.04,.037,optic(0xe7f4ff,2.4),.012)
                band(s,.808,.9,bottom+.073,top-.014,.033,optic(0xdd7a13,.17),.014)
            elif self.van:
                band(s,.664,.866,.518,hi-.015,.017,SEAL)
                band(s,.682,.847,.541,hi-.03,.023,optic(0x802337))
                for j,col in enumerate((0xe6271f,0xebd4b8,0xda7811,0xe53028)):
                    band(s,.697,.826,.565+j*.088,.634+j*.088,.03,optic(col,3 if j in (0,3) else .16))
            else:
                a = .485 if self.hatch else .379
                bottom,top=hi-(.226 if self.hatch else .121),hi-.039
                band(s,a-.016,.934,bottom-.015,top+.015,.016,SEAL,.024)
                band(s,a,.922,bottom,top,.023,optic(0x891322),.024)
                band(s,a+.025,.86,top-.033,top-.005,.033,optic(0xf82e21,3),.023)
                band(s,.767,.893,bottom+.022,top-.015,.031,optic(0xe1251b,1.8),.013)
                band(s,a+.033,.744,bottom+.012,bottom+.033,.031,optic(0xdac6a0,.18),.018)
                if self.hatch:
                    band(s,a+.051,.694,bottom+.056,top-.05,.032,optic(0xbf1c27,.78),.016)

    def paneEdge(self,e,t):
        """Outside point common to the side strip and windscreen."""
        y0 = (self.fore(0) if e>0 else self.aft(0))-e*self.bow(e)
        y = (self.fore(t) if e>0 else self.aft(t))-e*self.bow(e)
        z = mix(self.shoulder(y0),self.H-(.114 if self.van else .139 if e<0 and self.sedan else .095),t)
        return mix(self.base,self.top,t)+.021*sin(t*pi),y,z

    def glass(self,e,u,t,d=0):
        w,y,z = self.paneEdge(e,t)
        curve = 1-u*u
        crown = .038 if e>0 else .024
        return (w*u, y+e*(self.bow(e)*curve+d),
                z+(crown+.012*sin(pi*t))*curve+d*.48)

    def deck(self,e):
        def draw(u,t):
            z = self.shoulder(e*self.run)
            a = self.end(e,u,z)
            b = self.glass(e,u,0)
            x,y,h = [mix(x,y,t) for x,y in zip(a,b)]
            # The crease follows the whole bonnet, it is not a floating stripe.
            crown = .028 if e>0 else .009
            fold = max(0,1-abs(abs(u)-.7)/.106)*(.025 if e>0 else .011)
            return x,y,h+(1-abs(u)**3)*sin(pi*t)*(crown+fold)
        self.grid(self.across,[0,.06,.26,.54,.87,1],draw,UP,PAINT)
        if e==1:
            for s in SIDES:
                self.grid([.80,.812],[.054,.27,.54,.87,.973],
                          lambda u,t:Vector(draw(s*u,t))+Vector((0,0,.003)),UP,TRIM)
        if self.sedan and e<0:
            self.grid([u for u in self.across if abs(u)<=.81],[.053,.091,.174,.262],
                      lambda u,t:Vector(draw(u,t))+Vector((0,0,.032*sin(pi*(t-.023)/.27))),UP,PAINT)

    def screen(self,e):
        front = e>0
        if self.van and not front:
            for s in SIDES:
                def tint(i,j):
                    if i==0:return SEAL
                    if i==1 or i==6 or i<7 and j in [1,5]:return PAINT
                    return PAINT
                self.grid([0,.012,.023,.24,.52,.756,.8,.814,.92,1],[0,.16,.173,.4,.69,.877,.891,1],
                          lambda u,t:self.glass(-1,s*u,t,-.018 if .023<=u<=.8 and .173<=t<=.877 else 0),
                          (0,-1,0),tint)
                for t in (.119,.785):
                    self.grid([.817,.908],[t,t+.059],lambda u,t:self.glass(-1,s*u,t,.019),(0,-1,0),TRIM)
            self.grid([-.239,-.05],[.031,.109],lambda u,t:self.glass(-1,u,t,.017),(0,-1,0),TRIM)
            return
        us = self.across
        hs = [0,.063,.133,.244,.376,.569,.754,.861,.934,1]
        def tint(i,j):
            x=abs((us[i]+us[i+1])*.5)
            if x>.932:return PAINT if not self.hatch else (0x242931,12)
            if x>.886 or j in (0,8):return SEAL
            if j in (1,7):return TINT
            if j==2:return (0x192735,19)
            return LENS if front else TINT
        self.grid(us,hs,lambda u,t:self.glass(e,u,t),(0,e,0),tint)
        if front:
            for s in SIDES:
                # The two unoccupied headrests sit low behind the frostband.
                # Opaque glass: do not make a passenger-shaped surrogate driver.
                levels=[(.216,.238),(.309,.217),(.335,.148),(.341,.078),
                        (.391,.109),(.482,.104),(.504,.079)]
                if self.van:levels=[(.19+(z-.19)*.82,dx) for z,dx in levels]
                def silhouette(u,i):
                    z,dx=levels[i]
                    return self.glass(1,s*(.467+u*dx),z,.01)
                self.grid([-.99,-.48,0,.48,.99], list(range(len(levels))),silhouette,
                          (0,1,0),(0x1d2b37,19))
            self.grid([-.117,0,.117],[.761,.852],lambda u,t:self.glass(1,u,t,.012),(0,1,0),SEAL)
        if front or self.hatch:
            for k in ([-.856,-.117] if front else [-.519]):
                self.grid(steps(0,1,6),[-.018,.018],
                          lambda u,t:self.glass(e,k+u*(.743 if front else .94),.082+.078*u+t,.011),
                          (0,e,0),SEAL)
        if e<0:
            self.grid([-.325,0,.325],[.931,.981],lambda u,t:self.glass(e,u,t,.014),(0,e,0),RED)

    def sidePane(self,s,y,t,d=0):
        w,fore,zf = self.paneEdge(1,t)
        _,aft,zb = self.paneEdge(-1,t)
        a = sat((y-aft)/(fore-aft))
        arch = sin(pi*a)
        belt = self.shoulder(y)
        lo = mix(self.shoulder(self.paneEdge(-1,0)[1]),self.shoulder(self.paneEdge(1,0)[1]),a)
        dz = (.024 if self.van else .059)*t*arch+(belt-lo)*(1-t)
        return s*(w+d),y,mix(zb,zf,a)+dz

    def cabin(self,s):
        f = self.f
        rear = self.rear
        post = self.post
        def rail(t,u):
            _,a,_ = self.paneEdge(-1,t)
            _,b,_ = self.paneEdge(1,t)
            # Window run rises into a stout sail on the hatch, a slimmer
            # reverse-angled quarter on the saloon and a blank cargo bay on the van.
            trim = self.van
            p = post-.045*t
            if trim:
                values = [a,a+.126,a+.167,rear-.132,rear-.032,rear+.006,
                          p-.231,p-.172,p-.096,p,p+.081,p+.124,
                          b-.213,b-.166,b-.079,b-.038,b]
            else:
                r = max(rear+.069*t,a+.14)
                k = max(a+.048,r-.072)
                values = [a,mix(a,k,.27),mix(a,k,.5),mix(a,k,.71),k,r,
                          r+.031,r+.063,p-.081,p-.041,p+.045,p+.071,
                          b-.181,b-.112,b-.082,b-.029,b]
            return values[u]
        ts=[0,.033,.068,.103,.198,.367,.586,.76,.849,.902,.941,1]
        def shade(i,j):
            cargo = self.van and i<=9
            if cargo:
                if i==4:return (0x4f565d,20)
                return PAINT
            if i>=15:return PAINT
            if j==0:return BRIGHT if self.sedan else TRIM
            if j==10:return PAINT if not self.hatch else (0x242931,12)
            if not self.van and i<4:
                return PAINT if not self.hatch or j<3 else (0x222836,12)
            if i in (4,5,8,9,10,14) or j in (1,9) or (i==6 and j in (2,8)) or (i==13 and j==8):
                return SEAL
            if i==7 or j in (2,7,8):return TINT
            return LENS
        def sideAt(i,t):
            pocket = self.van and 2<=i<=6 and ts[4]<=t<=ts[8]
            return self.sidePane(s,rail(t,i),t,-.024 if pocket else 0)
        self.grid(list(range(17)),ts,sideAt,(s,0,0),shade)
        if self.van:
            self.grid([rear-.03,post-.22,post-.122],[.013,.071],lambda y,t:self.sidePane(s,y,t,.01),
                      (s,0,0),TRIM)
            self.grid([rear-.03,post-.212],[.035,.051],lambda y,t:self.sidePane(s,y,t,.018),
                      (s,0,0),ALU)
            for y in [rear,post]:
                self.grid([-.006,.006],[0,.215,.58,.85,.951],
                          lambda d,t:self.sidePane(s,y+d-.045*t,t,.008),(s,0,0),TRIM)
            for y in [-1.054,-.503,.049]:
                def flute(dx,t):
                    crown = .022*max(0,1-(dx/.045)**2)*sat((t-.238)*19)*sat((.749-t)*19)
                    return self.sidePane(s,y+dx,t,-.021+crown)
                self.grid([-.045,-.019,.019,.045],[.238,.29,.688,.749],flute,(s,0,0),PAINT)

    def roof(self):
        def at(u,t,d=0):
            a = self.glass(-1,u,1)
            b = self.glass(1,u,1)
            x,y,z = [mix(x,y,t) for x,y in zip(a,b)]
            edge = self.sidePane(1,y,1)[2]
            crown = self.H-edge
            # Centre flatter than shoulders, so the sky travels smoothly over it.
            cap = (1-abs(u)**3)*crown
            return x,y,mix(z,edge+cap,sin(pi*t)**.54)+d
        us = self.across
        ts = [0,.03,.095,.173,.284,.319,.344,.4,.6,.769,.792,.817,.91,.968,1]
        def tint(i,j):
            u=abs((us[i]+us[i+1])*.5)
            if self.sedan:
                if .315<ts[j]<.792 and u<.765:
                    if j in (5,10) or u>.704:return SEAL
                    return TINT
                return TRIM if .858<u<.88 else PAINT
            if self.van:return PAINT
            return TRIM if u>.95 else (0x272c33,12)
        self.grid(us,ts,at,UP,tint)
        if self.van:
            for a in range(-3,4):
                x = a*.207
                self.grid([x-.034,x-.014,x+.014,x+.034],ts[2:-3],lambda u,t:
                          at(u,t, (.004 if abs(u-x)>.02 else .021) * min(1,(t-.09)*16,(.82-t)*20)),
                          UP,PAINT)
            # Low-profile daylight vent, left clear of the alternate ladder.
            for w,l,h,d,key in ((.461,.479,.054,.013,TRIM),(.42,.43,.042,.058,ALU),(.381,.385,.026,.094,(0xe9ebdd,20))):
                self.box(key,.33,-.74,self.H+d,w,l,h)
            for j in range(5):
                self.box(ALU,.33,-.87+.065*j,self.H+.107,.29,.025,.009)
        else:
            for s in SIDES:
                self.grid([.854,.867],ts[1:-1],lambda u,t:at(s*u,t,.006),UP,TRIM)
            # Aerodynamic radio spine.
            self.grid([-.027,0,.027],[.077,.095,.145,.209],
                      lambda u,t:at(u,t,.005+(.092 if u==0 else .009)*sat((.209-t)/.107)),UP,TRIM)
            if self.hatch:
                def spoiler(u,t):
                    p=self.glass(-1,u,1)
                    return (p[0],p[1]-.127+t*.214,p[2]+.053+.008*sin(pi*t))
                self.grid(us,[0,.36,1],spoiler,UP,(0x252a31,12))
                self.grid(us,[0,.052],lambda u,d:Vector(spoiler(u,0))-Vector((0,0,d)),
                          (0,-1,0),TRIM)
                for s in SIDES:
                    self.grid([0,1],[0,.047],lambda t,d:Vector(spoiler(s,t))-Vector((0,0,d)),
                              (s,0,0),TRIM)

    def rack(self):
        # A tradesperson's ladder with two runs of lashing; not a painted icon.
        for y in (-1.71,.587):
            for x in (-.68,.68):
                self.box(TRIM,x,y,self.H+.025,.124,.234,.119)
            self.box(ALU,0,y,self.H+.097,1.687,.092,.057)
            for s in SIDES:self.box(TRIM,s*.837,y,self.H+.1,.061,.099,.063)
        for x in (-.616,-.138):
            self.box(BRIGHT,x,-.553,self.H+.16,.061,3.349,.078)
            self.box(ALU,x,-.553,self.H+.201,.029,3.213,.004)
            for y in (-2.228,1.122):
                self.box(TRIM,x,y,self.H+.16,.066,.059,.084)
        for j in range(10):
            self.box(BRIGHT,-.377,-2.015+.329*j,self.H+.161,.419,.049,.043)
        for y in (-1.71,.587):
            self.box((0xda7526,0),-.377,y,self.H+.209,.58,.049,.016)
            for x in (-.665,-.089):
                self.box((0xda7526,0),x,y,self.H+.149,.016,.049,.12)

    def build(self):
        self.box(SEAL,0,0,self.sill+.043,2*self.W-.432,2*self.run,.086)
        for s in SIDES:
            self.flank(s)
            self.bumper(s)
            self.deck(s)
            self.screen(s)
            self.cabin(s)
        self.roof()
        core=len(self.faces)
        if self.van:self.rack()
        mesh=self.finish(STYLES[self.style])
        self.export(mesh,core)

    def export(self,mesh,core):
        mesh.calc_loop_triangles()
        # Stable slots: ordinary, left/right head, left/right tail, alternate trim.
        slots = [[] for _ in range(6)]
        for face in mesh.loop_triangles:
            ink=self.inks[face.polygon_index]
            group = 5 if face.polygon_index>=core else ink[3]+1 if len(ink)>3 else 0
            slots[group].append(face)
        vertices={}
        indices=[]
        ends=[]
        for slot,triangles in enumerate(slots):
            if slot==5:idx0=len(indices)
            for tri in triangles:
                ink=self.inks[tri.polygon_index]
                col,kind=ink[:2]
                glow=0 if len(ink)<3 else round(ink[2]*64)
                if tri.area<1e-10:raise ValueError(f'zero area {tri.polygon_index}')
                for j in reversed(tri.vertices[:]):
                    v=mesh.vertices[j]
                    x,y,z=v.co
                    a,b,c=v.normal
                    if v.normal.length<.99:raise ValueError(f'poor normal {j}')
                    raw=pack('<6h5B',round(x*10000),round(z*10000),round(y*10000),
                             round(a*32767),round(c*32767),round(b*32767),
                             col>>16,col>>8 & 255,col & 255,kind,glow)
                    indices.append(vertices.setdefault((slot,raw),len(vertices)))
            ends.append(len(vertices))
        p=self.f
        name=STYLES[self.style]
        path=RES/(name+'.bytes')
        with path.open('wb') as out:
            out.write(pack('<4sI8f8I',b'ZCV1',self.style,p.w,p.l,p.rear,p.front,p.r,p.h,p.belt,p.cowl,
                           *ends,idx0,len(indices)))
            for slot,v in vertices:out.write(v)
            out.write(pack(f'<{len(indices)}H',*indices))
        print(f'{name}: {ends} vertices, {idx0//3}/{len(indices)//3} triangles, {path.stat().st_size} B')

if __name__=='__main__':
    bpy.ops.wm.read_factory_settings(use_empty=True)
    table=profiles()
    for style in STYLES:
        Car(style,table[style]).build()
    if '--save' in sys.argv:
        bpy.ops.wm.save_as_mainfile(filepath=str(ROOT/'Build/CityCars.blend'))
