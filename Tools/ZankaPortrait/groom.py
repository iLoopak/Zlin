"""One off-balance mass behind the crown, an open part and face-framing flyaways."""
from sculpt import (np, pi, sin, cos, sqrt, abs, gauss, clamp, fade, rgb, mix, unit,
                    section, Part, join, normals, quads, CubicSpline)
from detail import tube

# Slot exclusive to this optional groom, not the eyebrows or pencil.
MATTE_HAIR=23


def shell(fine):
    # The boundary disappears into temple, hairline and nape. Rolls laid
    # above it follow the same four comb directions as the base pigment.
    around,along=(94,29) if fine else (44,14)
    u,t=np.meshgrid(np.arange(around)*2*pi/around,np.linspace(0,1,along))
    b=(u+pi)%(2*pi)-pi
    # front, corner, ear, nape
    phi=section(abs(b),[0,.34,.62,.92,1.18,1.49,1.72,2.,2.48,pi],
                [.55,.48,.39,.19,-.24,-.015,-.16,-.55,-.81,-.92])
    phi+=.04*sin(3*b-.2)+.021*sin(10*b+1.6)+.012*sin(16*b)
    phi=phi+(pi/2-.002-phi)*t
    sweep=u+sin(t*pi)*(.28*sin(2*u+.4)+.04*sin(u*8))+t*.11
    # Steep, close nape, wider crown above the temples.
    r=cos(phi)
    comb=cos(17*sweep+3.4*sin(5*t)+sin(13*t+4*sweep))
    bulk=fade(t,0,.24)
    wave=bulk*(3.2*cos(8*sweep+t*6)+2.2*sin(sweep*13-t*5)+1.2*comb)
    x=r*sin(sweep)*(76+15*bulk+wave)+.5*sin(6*phi)+4*t
    y=128+sin(phi)*(94+12*bulk+wave*r)
    z=r*cos(sweep)*(94+12*bulk+wave)+2-22*t
    cols=mix(0x321c18,0x783c28,.18+.12*comb+.11*cos(10*sweep+t*7)+.26*t)
    return Part('03 — Podklad kadeří',np.stack([x,y,z],axis=-1),quads(along,around,True),cols,m=MATTE_HAIR)


def compose(fine):
    pieces=[shell(fine)]
    rng=np.random.default_rng(133)
    def lock(guides,width,thickness=.68,*,gold=.58,fly=0,roll=.1,focus=(0,130,0),tip=.025,start=.04):
        # Keep a rolling cross section, not fixed camera-facing ribbons.
        # Per-strand pigment sits in the ridges of the hair, not screen space.
        pp=np.array(guides)
        k=len(guides)
        main=width>=5
        count=(3*k+6 if fine else 2*k+1) if main else (k*3+1 if fine else 2*k)
        rings=(14 if fine else 7) if main else (5 if fine else 4)
        t=np.linspace(0,1,count)
        center=CubicSpline(np.linspace(0,1,k),pp)(t)
        axis=unit(np.gradient(center,axis=0))
        initial=np.cross(axis[0],center[0]-np.asarray(focus))
        u=np.zeros_like(center)
        u[0]=unit(initial)
        for i in range(1,len(t)):
            u[i]=unit(u[i-1]-axis[i]*np.dot(axis[i],u[i-1]))
        v=unit(np.cross(axis,u))
        phase=pp[0,0]*.37+pp[2,1]*.03
        twist=t*roll+sin(t*5.7+phase)*.34
        u,v=u*cos(twist[:,None])+v*sin(twist[:,None]),v*cos(twist[:,None])-u*sin(twist[:,None])
        radius=width*(clamp(sin(t*pi))**.61*(1+.11*cos(9.8*t+phase))+(1-t)*start+t*tip)
        theta=2*pi*np.arange(rings)[None,:]/rings
        ridge=cos(theta*4-1.6*t[:,None]+.26*sin(t[:,None]*11))
        band=sin(theta*6+1.83*t[:,None]+phase)
        shape=radius[:,None]*(1.+.092*ridge+.044*band)
        p=center[:,None,:]+shape[:,:,None]*(u[:,None,:]*cos(theta)[:,:,None]+v[:,None,:]*sin(theta)[:,:,None]*thickness)
        # Back of the curl goes deeper chestnut. Keep bundle edges lit, parting dark.
        outer=unit(center-np.asarray(focus))
        halo=np.sum(unit(p-center[:,None,:])*outer[:,None,:],axis=-1)
        # Move the copper into the broad midtone, not a row of hot ridges.
        hue=gold*(.67+.19*ridge+.11*band+.14*cos(4.41*t[:,None]+phase)+.17*halo)
        hue*=.62+.38*fade(t[:,None],0,.23)
        cols=mix(0x2a1817,0xa95633,hue)
        pieces.append(Part('Lokna',p,quads(count,rings,True),cols,m=MATTE_HAIR))
        if not (main and fly):return
        # Narrow secondary locks share roots but wander over the silhouette.
        # Rotate most along the outer surface rather than into the skull.
        near=np.unwrap(np.arctan2(np.sum(outer*v,axis=1),np.sum(outer*u,axis=1)))
        near=np.interp(t,np.linspace(0,1,5),np.interp(np.linspace(0,1,5),t,near))
        for i in range(fly+3 if fine else min(fly,2)):
            sign=1 if i%2 else -1
            q=phase+4.332*i
            off=sign*(1.095-.19*i)
            a=near+off+.39*sin(t*9.83+q)+.13*sin(t*13.4+q)
            side=u*cos(a[:,None])+v*sin(a[:,None])*thickness
            thin=i>1
            ripple=.092*sin(t*16.8+q)+.043*sin(t*25.4+.2*q)
            rise=(.84 if not thin else 1.072)+ripple+.17*cos(t*8.15+q)
            trace=center+radius[:,None]*rise[:,None]*side
            trace+=v*((.54+i*.32)*sin(t*pi*4.77+q))[:,None]
            color=mix(0x44221a if i!=1 else 0x2d1714,0xaa502b if i%3!=1 else 0x814127,
                      gold*(.9 if thin else .71)+.17*sin(t*11+q)+.087*sin(t*7))
            r=radius*(.21 if not thin else .025)+.085
            pieces.append(tube('Vlákno',trace,r,color,4 if not thin else 3,.71,m=MATTE_HAIR))
    # From the part: brush to her right, off the brow, then fold back.
    lock([(10,174,79),(-6,201,101),(-41,204,102),(-68,171,89),(-81,146,60),(-91,143,24),(-82,177,-26)],14.5,.65,gold=.56,fly=3)
    lock([(18,178,81),(-13,195,104),(-43,181,99),(-55,148,94),(-74,128,86),(-94,107,48),(-80,85,42)],10,.59,gold=.68,fly=3)
    lock([(-8,169,78),(-37,176,99),(-48,157,94),(-58,129,94),(-88,110,84),(-95,77,65),(-84,60,78)],6,.61,gold=.74,fly=2)
    lock([(31,185,69),(5,218,87),(-24,225,83),(-60,213,74),(-72,186,61),(-82,172,40)],14,.74,gold=.73,roll=-1.,fly=2)
    lock([(3,189,78),(7,217,96),(-22,231,80),(-46,218,53),(-73,220,22),(-79,192,-5)],12,.82,gold=.5,roll=.8,fly=1)
    # Opposite side is tucked; expose part of the ear and brass.
    lock([(14,177,73),(41,192,87),(69,172,74),(80,166,53),(87,182,32),(74,205,15),(60,216,-35)],15,.66,gold=.57,fly=2)
    lock([(15,176,76),(36,186,89),(61,172,83),(70,153,67),(83,137,47),(95,143,21),(89,170,-21)],11,.72,gold=.52,fly=2)
    lock([(1,183,77),(26,211,89),(62,215,69),(87,195,30),(93,167,4),(86,153,-23)],12.5,.72,gold=.6,fly=2,roll=-.83)
    lock([(-3,197,72),(20,230,71),(52,235,65),(74,219,31),(80,191,-16)],13,.63,gold=.54,fly=2)
    # Smaller tucks by the cheekbone. Keep one tendril near her eye, not in it.
    lock([(45,164,72),(64,161,75),(70,135,58),(73,117,43),(68,105,42),(67,87,44),(75,76,45)],5,.7,gold=.47,fly=1)
    lock([(47,167,69),(66,154,73),(70,142,54),(65,112,64),(73,85,54),(85,70,43),(74,49,44),(77,35,28)],2.3,.75,gold=.53)
    lock([(-58,173,68),(-70,132,81),(-85,102,64),(-78,72,61),(-63,56,52),(-72,31,37),(-93,16,31),(-84,-10,39)],3.3,.72,gold=.66,fly=1)
    lock([(-33,153,83),(-58,131,94),(-69,114,80),(-84,86,86),(-116,58,65),(-108,37,44),(-128,10,35),(-125,-1,32)],1.86,.8,gold=.79)
    lock([(-57,146,68),(-82,125,72),(-89,108,58),(-83,91,36),(-89,68,31),(-105,52,48),(-92,23,34)],3.6,.9,gold=.46)
    # Nape folds span the undercut; tuck the low layers *behind* the ears.
    for side in (-1,1):
        for j in range(4):
            q=j*1.03 if side>0 else j*.95
            controls=[
             [(58,113,22),(82,132,13),(98,146,-18),(102,177,-34),(77,216,-35),(53,222,-47)],
             [(64,91,-18),(84,102,-29),(98,119,-40),(91,158,-61),(87,186,-65),(65,216,-54)],
             [(46,57,-19),(69,76,-47),(83,110,-63),(74,139,-89),(70,188,-85),(51,204,-74)],
             [(25,41,-37),(43,64,-68),(51,91,-92),(47,133,-105),(54,167,-87),(38,196,-59)]
            ][j]
            controls=[(side*x,y+4.5*sin(i+q)*side,z+4*cos(i+q)) for i,(x,y,z) in enumerate(controls)]
            lock(controls,14.4-.54*q,.77,gold=.39+.06*sin(j),fly=1,roll=side*.45)
        for j in range(2 if not fine else 4):
            q=j+(.6 if side==-1 else 0)
            controls=[(side*(x+(4.5+q)*sin(.105*y+q+side)), y+q*6+3*q*cos(z*.16+q),z+q*8+9*sin(y*.18+q)) for x,y,z in [(76,170,-12),(101,162,-31),(106,127,-42),(82,102,-59),(90,72,-39),(107,57,-24),(100,35,-8),(91,13,-21),(85,1,-9)]]
            lock(controls,3.8/(1+j*.82),.9,gold=.5+.09*j,roll=1.4)
    for j in range(-1,2):
        lock([(j*28,41,-38),(23*j,62,-76),(21*j,112,-105),(34*j+6,161,-107),(29*j+22,202,-91),(32*j+17,221,-66)],16,.65,gold=.42+.05*j,roll=j*.72,fly=1)
    # An offset crown knot drawn from several large, overlapping curves.
    peak=(9,222,-42)
    for j in range(8):
        a=j*2*pi/8
        phase=np.linspace(-.97,1.9,7)
        rad=44*cos(phase)
        h=sin(phase)
        theta=a+phase*.62
        p=np.stack([peak[0]+1.33*rad*sin(theta),peak[1]+35*h-4*cos(theta*3),peak[2]+rad*cos(theta)],axis=1)
        lock(p,19,.78,gold=.45+.21*cos(a+.3),roll=.91,fly=j%2+1,focus=peak)
    lock([(-49,200,40),(-37,237,53),(-9,248,37),(37,240,26),(62,216,-8),(66,206,-29)],16,.81,gold=.58,fly=2,roll=.66)
    lock([(22,223,13),(33,244,10),(25,262,-20),(5,268,-53),(-37,244,-70),(-38,218,-32)],13,.8,gold=.58,roll=1.2,fly=2)
    # A couple of strands have already escaped over the ear on her left.
    lock([(35,158,73),(54,163,75),(64,159,61),(82,135,47),(84,107,32),(95,96,26),
          (90,79,31),(94,76,45),(97,53,48),(86,38,47),(91,27,42)],2.1,.89,gold=.57)
    lock([(-46,175,71),(-69,138,84),(-95,131,75),(-100,107,85),(-91,96,88),
          (-102,78,87),(-107,69,64),(-97,61,45),(-103,34,32),(-119,23,37)],2.2,.89,gold=.64)
    lock([(-21,175,74),(-38,172,96),(-62,149,93),(-87,130,81),(-89,119,63),
          (-72,103,71),(-78,83,56),(-93,71,44),(-90,56,31),(-84,48,31)],1.27,.69,gold=.8)
    lock([(-41,201,60),(-64,193,78),(-94,157,73),(-121,141,56),(-114,122,53),
          (-91,113,49),(-83,99,51),(-95,62,47),(-100,40,36)],1.05,.82,gold=.62)
    lock([(62,182,32),(88,196,31),(109,181,32),(105,165,33),(87,153,25),
          (86,143,12),(104,140,-9),(120,125,-29),(112,104,-38),(95,115,-39)],2.7,.67,gold=.53)
    lock([(62,182,32),(92,193,22),(109,184,30),(106,170,33),(88,161,19),
          (90,152,-6),(105,145,-7),(130,122,-39),(115,113,-32),(93,110,-32)],.95,.99,gold=.77)
    # Break the perimeter with a few narrow loose loops, no hair cards.
    for j in range(17 if fine else 5):
        a=(j+.37)*2.39996323
        t=np.linspace(0,1,8)
        ang=a+.66*t
        phi=.17+.83*clamp(sin(a+.4))+.39*t+.16*sin(2*pi*t)
        r=.83+.36*sin(pi*t)**.62
        p=np.stack([r*105*cos(phi)*sin(ang),126+125*r*sin(phi),r*117*cos(phi)*cos(ang)],axis=1)
        lock(p,.63+.45*rng.uniform(),.83,gold=.62+.18*sin(a))
    return join('04 — Kadeře',pieces)


def pencil():
    # Pencil, graphite, bare wood, lacquer, blunt end. Hexagonal barrel
    # rakes up-left above the sweep, never into her face or ear.
    start=np.array([-125.,253.,31.])
    end=np.array([19.,151.,-44.])
    delta=np.linalg.norm(end-start)
    def shaft(name,t,r,colors,m):
        return tube(name,start+(end-start)*(np.array(t)[:,None]/delta),np.array(r),
                    np.array([rgb(i) for i in colors]),6,m=m)
    wood=shaft('Tužka',[0,.75,4,4.1,18.,18.1,55.,delta-1,delta],
               [.16,.5,1.22,1.29,4.5,4.53,4.53,4.53,4.18],
               ['251e1a','33271c','4a3831','d8a266','f4c37b','b87724','dfa133','9c4920','8f3c21'],10)
    return wood
