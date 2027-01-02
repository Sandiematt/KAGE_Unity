"""Zankyo, the sword of Corrupted Rem, after docs/reference/zankyo.png and the parts sheet. Needs Blender. Millimetres, +X from the middle of his right hand to the point, edge below.

Traced from the parts sheet, whose fist is at x 370 and whose axis at y 914.6; SHEET mm to a pixel. Only the slot is wider than there, as on zankyo.png: it has to be seen in the game.
"""
from math import cos, pi, sin, tau
import numpy as np
from mathutils import Vector as V
from costume import X, Y, Z
from characters.corrupted_rem import BUTT, COLLAR, SHEET
from characters.raikon_parts import Shape

NEAR = lambda x, y: ((150+x/2.4-370)*SHEET,(69.6-y/2.4)*SHEET)      # a pixel of the near half of the sheet, drawn 2.4 times as large
FAR = lambda x, y: ((780+x/2.4-370)*SHEET,(69.6-y/2.4)*SHEET)
SPINE_UP = .62          # how much higher the black spine lies than on the parts sheet


def line(*points):
    p = np.array(points)
    return lambda x: np.interp(x,p[:,0],p[:,1])


EDGE = line(NEAR(770,226),NEAR(1100,233),NEAR(1400,240),FAR(0,240),FAR(500,247),FAR(800,242),FAR(1000,228),FAR(1200,199),FAR(1350,153),FAR(1450,110),FAR(1508,72))
TEMPER = line(NEAR(770,222),NEAR(800,207),NEAR(880,196),NEAR(1000,195),NEAR(1560,204),FAR(500,203),FAR(900,193),FAR(1150,164),FAR(1350,112),FAR(1508,72))
BACK = line(NEAR(770,121),NEAR(880,128),NEAR(1020,131),NEAR(1090,127),NEAR(1163,122),NEAR(1185,170),NEAR(1560,173),FAR(400,172),FAR(700,167),FAR(950,160),FAR(1200,131),FAR(1400,95),FAR(1508,72))


def lifted(x):
    return SPINE_UP*min(1,max(0,(x-NEAR(1030,0)[0])/(NEAR(1230,0)[0]-NEAR(1030,0)[0])))


def slab(solid, stations, paint, facets=None):
    """A bar along X. stations: (x, low, high, half thickness)."""
    rings = []
    for x,low,high,t in stations:
        c = min(.22,(high-low)*.28)
        rings.append([V((x,y,z)) for y,z in ((-t*.55,low),(-t,low+c),(-t,high-c),(-t*.55,high),(t*.55,high),(t,high-c),(t,low+c),(t*.55,low))])
    solid.loft(rings,paint)


def zankyo():
    w = Shape()
    end = FAR(1508,72)[0]
    # ---- the long blade: black from its back to the temper line, silver from there to the edge
    xs = np.concatenate([np.linspace(NEAR(770,0)[0],NEAR(1160,0)[0],9),np.linspace(NEAR(1186,0)[0],FAR(900,0)[0],14),np.linspace(FAR(960,0)[0],end-.9,14),(end-.6,end-.3,end-.12)])
    rings = []
    for x in xs:
        low, mid, high = float(EDGE(x)), float(TEMPER(x)), float(BACK(x))
        if x<NEAR(1180,0)[0]:
            high += lifted(x)*.6
        t = .42*min(1,max(.12,(end-x)/9))
        mid = min(max(mid,low+.05),high-.02)
        rings.append([V((x,y,z)) for y,z in ((0,low),(-t*.55,low+(mid-low)*.45),(-t,mid),(-t,high-.03),(-t*.5,high),(t*.5,high),(t,high-.03),(t,mid),(t*.55,low+(mid-low)*.45))])
    point = V((end,0,float(EDGE(end))))
    rings.append([point+V((0,(k-4)*1e-3,0)) for k in range(9)])
    w.loft(rings,lambda i,j: ('hone','steel','black','black','black','black','black','steel','hone')[j])
    # The ink thins out toward the point, or the point would be a blunt one.
    w.marks += [((len(rings)-5+k)*9,(len(rings)-4+k)*9,f) for k,f in enumerate((.8,.55,.3,.12,.0))]
    # ---- the black spine over the open slot, and its cap of gold
    def spine():
        rows = []
        for X0,top,low in ((1040,131,160),(1090,126,152),(1150,109,139),(1200,103,134),(1560,99,132)):
            x = NEAR(X0,0)[0]
            rows.append((x,NEAR(0,low)[1]+lifted(x),NEAR(0,top)[1]+lifted(x),.50))
        for X0,top,low in ((440,92,128),(845,83,126)):
            x = FAR(X0,0)[0]
            rows.append((x,FAR(0,low)[1]+SPINE_UP,FAR(0,top)[1]+SPINE_UP,.50))
        slab(w,rows,lambda i,j: 'black' if j not in (2,3,4) else 'spinelit')
    spine()
    up = lambda x,y: (FAR(x,y)[0],FAR(x,y)[1]+SPINE_UP)
    cap = [up(843,128),up(898,128),up(946,82),up(868,82)]
    w.loft([[V((x,y,z)) for x,z in cap] for y in (-.56,.56)],lambda i,j: 'gold')
    lit = [up(862,120),up(893,120),up(930,88),up(876,88)]
    for y in (-.60,.60):
        w.drawn(0,lambda: w.loft([[V((x,y*s,z)) for x,z in lit] for s in (.9,1.)],lambda i,j: 'goldlit'))
    # ---- what glows along both sides of the slot
    def glow():
        for y in (-.53,.53):
            top = [V((x,y,z)) for x,z in [(NEAR(1180,0)[0],NEAR(0,139)[1]+SPINE_UP*.75)]+[(NEAR(a,0)[0],NEAR(0,b)[1]+SPINE_UP) for a,b in ((1220,135),(1400,134),(1560,133))]+[up(300,130),up(600,129),up(838,128)]]
            low = [V((x,y,z)) for x,z in [NEAR(1180,163),NEAR(1230,172),NEAR(1560,174),FAR(400,173),FAR(700,168),FAR(900,163)]]
            for path,way in ((top,-1),(low,1)):
                for a,b in zip(path,path[1:]):
                    w.loft([[p+Z*(way*h)+Y*(.02*k) for h,k in ((-.10,0),(.17,0),(.17,1),(-.10,1))] for p in (a,b)],lambda i,j: 'glow')
            root = V((NEAR(1168,0)[0],y,(top[0].z+low[0].z)/2))
            w.loft([[p+Y*(.02*k)+X*h for h,k in ((-.12,0),(.16,0),(.16,1),(-.12,1))] for p in (top[0],root,low[0])],lambda i,j: 'glow')
    w.drawn(0,glow)
    # ---- the crescent guard: black, with a rim of gold on both sides
    outer = [NEAR(*p) for p in ((888,47),(850,30),(806,24),(760,37),(716,65),(686,100),(712,116),(722,167),(712,221),(686,237),(714,265),(760,290),(806,298),(858,288),(895,268))]
    inner = [NEAR(*p) for p in ((888,49),(842,50),(802,77),(770,118),(757,167),(769,214),(802,254),(846,272),(895,266))]
    n = 17
    def read(path):
        p = np.array(path)
        s = np.concatenate([[0],np.cumsum(np.hypot(*np.diff(p,axis=0).T))])
        return np.stack([np.interp(np.linspace(0,s[-1],n),s,p[:,k]) for k in (0,1)],1)
    a, b = read(outer), read(inner)
    thick = [1.0*(.35+.65*sin(pi*(i+.6)/(n+.2))) for i in range(n)]
    w.loft([[V((p[0],-t,p[1])),V((q[0],-t,q[1])),V((q[0],t,q[1])),V((p[0],t,p[1]))] for p,q,t in zip(a,b,thick)],lambda i,j: 'goldlit' if j==1 else 'gold' if j==3 else 'black')
    def rims():
        for sign in (-1,1):
            for path,wide,paint in ((b,.20,'goldlit'),(a,.15,'gold')):
                for i in range(n-1):
                    way = [(path[min(n-1,k+1)]-path[max(0,k-1)]) for k in (i,i+1)]
                    side = [np.array((-v[1],v[0]))/max(1e-6,np.hypot(*v)) for v in way]
                    shift = .6 if path is a else -.6
                    ring = [[V((path[k][0]+s[0]*wide*(h-shift*1.),sign*(thick[k]+e),path[k][1]+s[1]*wide*(h-shift*1.))) for h,e in ((-1,0),(1,0),(1,.07),(-1,.07))] for k,s in zip((i,i+1),side)]
                    w.loft(ring,lambda i,j,paint=paint: paint)
    w.drawn(.2,rims)
    # ---- his emblem
    def emblem():
        x0, z0 = NEAR(829,188); x1, z1 = NEAR(868,148)
        for sign in (-1,1):
            for a0,a1,c0,c1 in ((x0,x0+.19,z0,z1),(x1-.19,x1,z0,z1),(x0,x1,(z0+z1)/2-.08,(z0+z1)/2+.08)):
                w.loft([[V((a0,sign*y,c0)),V((a1,sign*y,c0)),V((a1,sign*y,c1)),V((a0,sign*y,c1))] for y in (.42,.49)],lambda i,j: 'gold')
    w.drawn(0,emblem)
    # ---- grip, its diamonds, collar and pommel
    w.profile(V(),Y,Z,[(BUTT+1.5,.80,1.0),(-3,.76,.95),(COLLAR-1.0,.80,1.0)],lambda i,j: 'wrap' if j%5 else 'black',n=20)
    def diamonds():
        for k in range(10):
            x = NEAR(167+k*54.5,0)[0]
            for sign in (-1,1):
                ring = lambda e,y: [V((x-.34*e,sign*y,0)),V((x,sign*(y-.10),-.60*e)),V((x+.34*e,sign*y,0)),V((x,sign*(y-.10),.60*e))]
                w.loft([ring(1,.74),ring(1,.92),ring(.5,.96)],lambda i,j: 'grip')
    w.drawn(0,diamonds)
    w.profile(V(),Y,Z,[(COLLAR-1.25,.95,1.12),(COLLAR-.5,.95,1.12)],lambda i,j: 'black',n=16)
    w.profile(V(),Y,Z,[(BUTT-.1,.45,.5),(BUTT+.25,.86,.98),(BUTT+1.35,.90,1.06),(BUTT+1.62,.84,.98)],lambda i,j: 'goldlit' if j in (11,12,13) else 'gold',n=20)
    def eye():
        for sign in (-1,1):
            w.cord([V((BUTT+.62+.34*cos(tau*i/12),sign*.84,-.1+.34*sin(tau*i/12))) for i in range(12)],.12,'goldlit',n=6,loop=True)
            w.cord([V((BUTT+.62,sign*.80,-.1)),V((BUTT+.62,sign*.92,-.1))],.2,'seam',n=8)
    w.drawn(0,eye)
    return w


LINE = np.array([(x,0,z) for x in np.linspace(BUTT,COLLAR,12) for z in (-1.1,1.1)]+[(4.6+r*cos(a),0,2.9*sin(a)) for r in (1.,) for a in np.linspace(0,tau,14)]+
                [(x,0,float(f(x))) for x in np.linspace(6,51.6,34) for f in (EDGE,BACK)]+[(x,0,1.35+SPINE_UP) for x in np.linspace(13,29,12)])
