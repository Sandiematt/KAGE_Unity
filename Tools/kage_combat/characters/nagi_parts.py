"""Nagi's models and costume: a hood of plaited straw, an ivory cowl, a saffron robe that stands on the deck like a bell, sleeves that reach the deck, a soot-dark surplice,
and the bronze bell without its tongue. Needs Blender. Millimetres, upright: +X the left side, -Y ahead, +Z up.

THE BELL hangs by a loop from a cord that one hand holds. Every number is one value for the clip or a list with one per exposure, eased between them:
  holds    which hand holds the cord: 'left' or 'right'
  grip     0 left to 1 right, one per exposure, in a clip in which the bell changes hands: it goes over in between
  cord     mm from that fist to the loop of the bell. SHORT in The Toll, LONG in The Hush. The mouth is MOUTH further on. 37.9 mm is a metre of the street
  loose    1 (the default): it hangs there and swings by itself. 0: it is thrown, and swing says where to
  swing    degrees up from straight ahead: 0 ahead, 90 over the fist, 180 behind, -90 straight down. Count on past 360 in a turn
  round    degrees that throw is turned out of the picture: 0 as swing says, 90 toward us, 180 behind, 360 a whole turn
  bow      mm the cord bends off the straight line half way out, positive to its left as it flies
  near     1 holds the bell in front of the sleeves, on our side: for the stroke of a palm that would hide it
  set      1 stands the bell on the deck, mouth down, at so many mm ahead of the hips: set_at
  air      1 lets the bell go under the deck line, for a body in the air
THE DRESS
  bare     0 to 1: the right arm out of its sleeve and the shoulder bared. 1 in every clip whose stance is 'hush'
  tuck     0 to 1: the robe tucked up to the knee, so that the legs show. The same default
  drape    1: the long robe lies over a leg that swings out. 0: it falls between them, for one who kneels
  hood     1 on the head, 0 fallen back between the shoulders. 1 in The Toll
  bound    0 or 1: the surplice is off the shoulder and wound round the bell. The same default as bare
  left, right   what an empty hand does: 'fist', 'loose' or 'open'
  iron     where the torn-out tongue is: on the 'belt' (the default), in the left 'hand', or in the 'bell' again
  wind     how hard it blows from ahead (raikon_parts.py)
  wake, dies    unused: the eyes are closed and stay so

How it is made. As Shizune: one sheet of cloth lies on the trunk and hangs from the waist in simulated cords, its drawing is a flat picture (nagi_cloth.py), and every paint has
four flat tones with hard edges between them. Here the sheet goes all the way round, and the surplice is the same sheet once more, shorter and further out. What is bared is
the upper edge of the sheet going down on that side.
"""
from math import atan2, cos, degrees, exp, hypot, pi, radians, sin, sqrt, tau
import bpy
import numpy as np
from mathutils import Matrix, Vector as V
from costume import X, Y, Z, smooth
from parts import Solid, radial
from wardrobe import SIDES, ArmorCostume, axes
from characters.kasane_parts import KasaneCostume
from characters.kuroe_parts import keyed, leaf
from characters.raikon_parts import RaikonCostume, Shape, catmull, exits, noise, shove
from characters.shizune_parts import ShizuneCostume
from characters.nagi import LONG, MOUTH, PAINT, SHORT, TONES

INNER, OUTER = .32, .92         # the ink: thin lines inside, one strong contour round the whole
HAND = 1.0
NUMBERS = dict(bare=None, tuck=None, bound=None, hood=None, cord=None, loose=1., swing=-90., bow=0., round=0., near=0., set=0., set_at=20., air=0., grip=None, drape=1.)
WORDS = dict(holds=None, left='loose', right='loose', iron='belt')


# ---- the head ------------------------------------------------------------------------------------------------------
# How far each height of the face stands out ahead of the middle of the head, mm. The chin is 0. A round brow, a broad straight nose, a full quiet mouth.
PROFILE = [(0,4.0),(.25,4.75),(.6,5.15),(1.0,5.2),(1.4,4.95),(1.7,4.8),(2.0,5.15),(2.3,5.5),(2.55,5.45),(2.75,5.15),(2.95,5.5),(3.2,5.6),(3.5,5.3),(3.85,5.25),(4.1,5.7),(4.35,6.45),(4.65,6.75),
           (4.95,6.55),(5.6,6.05),(6.3,5.6),(6.8,5.4),(7.4,5.6),(8.2,5.85),(9.2,5.75),(10.4,5.2),(11.6,4.0),(12.8,1.9)]
CHEEK = [(0,2.6,2.0,2.2),(.4,3.4,2.7,1.7),(1.0,4.05,3.2,.7),(1.8,4.5,3.55,-.6),(2.8,4.8,3.8,-1.8),(3.8,5.0,4.05,-3.2),(4.8,5.1,4.25,-5.0),(5.8,5.1,4.4,-5.9),(7.0,5.1,4.6,-6.3),
         (8.2,5.1,4.75,-6.4),(10.0,4.8,4.6,-6.0),(11.6,3.6,3.6,-4.8),(12.8,1.8,1.9,-2.6)]
RIDGE = [(0,.70),(1.25,.62),(2.0,.52),(3.3,.42),(3.8,.28),(4.2,.24),(5.6,.18),(6.3,.26),(7.0,.6),(7.8,.8),(12.8,.8)]
ANGLES = [0,.05,.10,.15,.20,.26,.33,.41,.5,.6,.72,.85,1.,1.15,1.3,1.45,1.6,1.75,1.9,2.1,2.3,2.5,2.72,2.93,pi]
ANGLES = ANGLES+[-a for a in ANGLES[-2:0:-1]]
LID = [(1.55,6.45),(2.3,6.02),(3.1,5.82),(3.9,5.86),(4.6,6.10),(5.15,6.50)]      # the closed eye, from the side: (mm ahead, mm over the chin). A line at rest


def skin(a, z, lift=0):
    """A point of the face, a radians round from the nose and z mm over the chin."""
    w, front, back = keyed(CHEEK,z)
    middle, deep = (front+back)/2, (front-back)/2
    out = (keyed(PROFILE,z)[0]-front)*exp(-(a/keyed(RIDGE,z)[0])**2)
    return V(((w+lift)*sin(a), -(middle+(deep+lift)*cos(a)+out), z))


def on_face(ahead, z, side, lift=0.):
    """The point of the face that is so far ahead and so high as one sees it from that side."""
    low, high = 0., pi
    for _ in range(24):
        middle = (low+high)/2
        low, high = (middle,high) if -skin(middle,z).y>ahead else (low,middle)
    return skin(low*side,z,lift)


def face():
    model = Shape()
    levels = [0,.1,.25,.45]+[12.7*i/64 for i in range(3,65)]
    def light(q):
        a, z = np.abs(np.arctan2(q[:,0],-q[:,1])), q[:,2]
        spot = lambda a0,z0,wa,wz,h: h*np.exp(-((a-a0)/wa)**2-((z-z0)/wz)**2)
        # The cheekbone, the ridge of the nose, the lower lip, the brow. The rest stays black.
        return np.clip(-.45+spot(.66,4.5,.30,.62,1.0)+spot(.05,5.2,.09,1.2,.9)+spot(.12,2.35,.2,.24,.8)+spot(1.2,2.0,.22,.9,.6)+spot(.42,8.7,.34,.7,.75),-1,1)
    model.toned(lambda: model.loft([[skin(a,z) for a in ANGLES] for z in levels],lambda i,j: 'face'),light)
    eyes = Solid()
    for side in (-1,1):
        path = smooth(smooth([on_face(a,z,side,.20) for a,z in LID]))
        n = len(path)
        wide = [.05+.33*sin(pi*(i+.35)/(n-.3))**.55 for i in range(n)]
        leaf(eyes,path,wide,Z,'white',.25)
    return model, eyes


CROWN, SIZE = V((0,.7,7.0)), V((5.75,6.75,6.6))         # the middle of the skull, and half its breadth, depth and height with the cowl on it


def cowl():
    """The ivory cloth round the head: close over the skull in three broad folds, along the cheek and under the chin. The face looks out of it."""
    model = Shape()
    n, rows = 72, 40
    rings, tones = [], []
    for i in range(rows+1):
        z = 14.6-19.4*i/rows
        # Where the cloth begins on either side of the face, radians from ahead.
        edge = keyed([(-4.8,.62),(-2.2,.55),(-1.0,.72),(.2,.92),(2.,1.08),(5.,1.13),(7.6,1.02),(9.0,.70),(9.9,.30),(10.3,.0),(14.6,.0)],z)[0]
        w, front, back = keyed([(-4.8,5.4,4.6,-5.6),(-2.6,4.4,4.2,-4.6),(-.6,4.9,4.9,-5.2),(2.,5.75,5.0,-6.2),(5.,6.0,5.2,-7.3),(8.,6.0,5.9,-7.5),(10.,5.7,6.25,-7.1),(12.,4.6,5.2,-5.9),(13.6,2.9,3.3,-4.1),(14.4,1.2,1.2,-2.1),(14.6,.2,.1,-1.0)],z)
        middle, deep = (front+back)/2, (front-back)/2
        ring, tone = [], []
        for j in range(n+1):
            a = edge+(tau-2*edge)*j/n
            s = abs((a-pi)/pi)                         # 0 at the nape, 1 ahead
            # Folds that run from the brow round to the nape, falling.
            run = z+7.5*(1-s)**1.3+1.2*sin(a*1.5)
            fold = .75*sin(run*.92)+.25*sin(run*2.1+1.)
            r = .30*fold*min(1,(14.6-z)/3)
            ring.append(V(((w+r)*sin(a),-(middle+(deep+r)*cos(a)),z)))
            tone.append(np.clip(.62*fold+.26-.35*max(0,-1.5-z)/3,-1,1))
        rings.append(ring); tones.append(tone)
    inner = [[p+V((-.5*np.sign(p.x)*min(1,abs(p.x)),.0,0)) *1.0 for p in ring] for ring in rings]
    whole = [ring+inside[::-1] for ring,inside in zip(rings,inner)]
    wash = [tone+[-.7]*len(tone) for tone in tones]
    model.toned(lambda: model.loft(whole,lambda i,j: 'ivory'),np.array(wash))
    # The turned edge that frames the face.
    for side in (0,-1):
        path = [ring[side]+V((0,-.10,0)) for ring in rings if ring[side].z<10.2]
        model.toned(lambda: model.cord(path,[.30]+[.46]*(len(path)-2)+[.40],'ivory',n=8),.35)
    # The knot at the nape.
    at = V((0,7.6,4.4))
    model.toned(lambda: model.cord([at+V((-1.7,.1,.5)),at+V((-.8,1.0,.1)),at+V((.8,1.0,-.1)),at+V((1.7,.1,-.5))],[.8,1.35,1.35,.8],'ivory',n=12),lambda q: np.clip(.6*np.sin(q[:,2]*3.1),-1,1))
    return model


# ---- the hood ------------------------------------------------------------------------------------------------------
# Height over the chin, half its breadth, how far it goes ahead and back, and where its opening begins, radians from ahead.
HOOD = [(19.4,.7,.7,.5,0),(18.8,2.5,2.4,2.6,0),(17.4,4.7,4.9,5.0,0),(15.2,6.6,7.3,7.1,0),(12.6,7.9,9.4,8.6,0),(10.6,8.7,10.6,9.4,.05),(9.8,9.0,10.8,9.8,.62),(8.9,9.3,10.5,10.1,1.08),(7.4,9.7,10.1,10.5,1.40),
        (4.4,10.2,9.8,11.1,1.52),(1.6,11.0,9.8,11.9,1.48),(-1.4,12.2,10.3,13.1,1.30),(-4.6,13.8,11.6,14.3,1.06),(-8.0,15.6,13.2,16.0,.86),(-10.4,17.0,14.4,17.4,.74)]
HOOD = HOOD[::-1]
BINDS = (14.0,4.2,-5.2)         # where it is bound


def hood_at(a, z, lift=0.):
    """A point of the hood: a radians round from ahead at a height."""
    w, front, back, _ = keyed(HOOD,z)
    r = front if cos(a)>0 else back
    return V(((w+lift)*sin(a),-(r+lift)*cos(a)+.6,z+.55*sin(a)**2))


def hood():
    """Rye straw laid side by side from the crown to the shoulders, bound three times round with dark cord, and tied off on top like the loop of a bell."""
    model = Shape()
    n, rows = 168, 46
    top, foot = 19.4, -10.4
    rings, tones, paints = [], [], []
    straw = [noise(j*3.1+.4) for j in range(n+1)]
    for i in range(rows+1):
        z = top+(foot-top)*(i/rows)**.92
        edge = keyed(HOOD,z)[3]
        outer, inner, tone = [], [], []
        pinch = -.42*max(exp(-((z-b)/.55)**2) for b in BINDS)
        for j in range(n+1):
            a = edge+(tau-2*edge)*j/n
            stalk = sin(j*pi/2)
            lift = .16*stalk*min(1,(top-z)/4)+pinch+.25*(straw[j]-.5)
            outer.append(hood_at(a,z,lift))
            inner.append(hood_at(a,z,-.75))
            shade = .85*(straw[j]-.5)*2
            shade += -.85 if straw[j]<.16 else 0
            shade += -.55*max(exp(-((z-b+1.0)/.8)**2) for b in BINDS)      # in the shadow under a binding
            shade += .35*max(0,cos(a-1.75*(1 if a<pi else -1)))*.5
            tone.append(np.clip(shade*.8,-1,1))
        rings.append(outer+inner[::-1])
        tones.append(tone+[-.55]*(n+1))
    model.toned(lambda: model.loft(rings,lambda i,j: 'straw' if j<=n else 'strawdark'),np.array(tones))
    # The foot of it: the ends of the straw, no two alike.
    def fringe():
        for j in range(0,n+1,2):
            a = keyed(HOOD,foot)[3]+(tau-2*keyed(HOOD,foot)[3])*j/n
            long = 1.0+1.7*noise(j*7.7)
            p = hood_at(a,foot+.5,-.15)
            out = V((sin(a),-cos(a),-1.5)).normalized()
            leaf(model,[p,p+out*long*.6,p+out*long],[.44,.36,.05],V((cos(a),sin(a),0)),'straw' if noise(j)>.35 else 'strawdark',.5)
    model.toned(fringe,.1)
    # The bindings: two dark cords each, whipped over the straw.
    for b in BINDS:
        edge = keyed(HOOD,b)[3]
        for dz in (-.42,.42):
            path = [hood_at(edge+(tau-2*edge)*k/80,b+dz,.18) for k in range(81)]
            model.drawn(.6,lambda: model.toned(lambda: model.cord(path,.36,'cordage',n=7),lambda q: np.clip(.7*np.sin(np.arange(len(q))*.9),-1,1)))
    # The plait round the opening.
    zs = [10.55-.0*k for k in range(1)]
    side_path = []
    for k in range(44):
        z = 9.9-(9.9-foot)*k/43
        side_path.append((keyed(HOOD,z)[3],z))
    arch = [hood_at(-a,z,.05) for a,z in side_path[::-1]]+[hood_at(a,10.5+.12*cos(a*3),.1) for a in (-.35,-.18,0,.18,.35)]+[hood_at(a,z,.05) for a,z in side_path]
    path = smooth(arch)
    model.toned(lambda: model.cord(path,[.62+.16*(k%4<2) for k in range(len(path))],lambda i,j: 'strawlit' if i%4<2 else 'straw',n=9),lambda q: np.clip(.5*np.sin(np.arange(len(q))*.35),-1,1))
    # The tuft on top: the straws gathered, bound and cut.
    for k in range(26):
        a = tau*k/26+.1
        out = V((sin(a),-cos(a),0))
        r = .5+.9*noise(k*1.9)
        foot_ = V((0,.6,18.7))+out*.9*r
        model.toned(lambda: leaf(model,[foot_,foot_+Z*1.6+out*.05,foot_+Z*(3.1+.9*noise(k*5.3))+out*(1.2*r)],[.36,.42,.16],V((cos(a),sin(a),0)),'straw' if k%3 else 'strawlit',.6),.5*(noise(k*2.3)-.5))
    for h in (19.7,20.3):
        model.toned(lambda: model.cord([V((1.5*sin(tau*k/20),.6-1.5*cos(tau*k/20),h)) for k in range(20)],.36,'cordage',n=7,loop=True),.1)
    return model


def sandal():
    """A dark split-toed tabi in a sandal of rope. The origin is the ankle."""
    shoe = Shape()
    n = 28
    def ring(z, wide, ahead, behind, square=2.4):
        out = []
        for j in range(n):
            a = tau*j/n
            s, c = sin(a), cos(a)
            k = (abs(s)**square+abs(c)**square)**(-1/square)
            out.append(V((wide*(1+.12*max(0,c))*s*k,-(ahead if c>0 else behind)*c*k,z)))
        return out
    shoe.toned(lambda: shoe.loft([ring(-5.5,2.95,8.9,3.5),ring(-5.3,3.15,9.2,3.7),ring(-4.6,3.15,9.2,3.7),ring(-4.4,2.9,8.8,3.4)],lambda i,j: 'wood' if (j%3 or i!=1) else 'strawdark'),-.05)
    shoe.toned(lambda: shoe.loft([ring(-4.6,2.75,8.4,3.0),ring(-3.7,2.8,8.3,3.1),ring(-2.6,2.6,6.8,3.0),ring(-1.3,2.4,4.6,2.8),ring(.4,2.25,2.9,2.6),ring(2.4,2.2,2.5,2.4),ring(3.4,2.0,2.2,2.2)],lambda i,j: 'glove'),
               lambda q: np.clip(.2*(q[:,2]+3)-.1,-1,1))
    for side in (-1,1):
        shoe.toned(lambda: shoe.cord(smooth([V((.2*side,-6.9,-2.6)),V((1.6*side,-4.9,-1.7)),V((2.85*side,-1.8,-3.4))]),.48,'wood',n=7),.2)
    shoe.toned(lambda: shoe.cord([V((2.45*sin(tau*k/24),-.2-2.75*cos(tau*k/24),1.2+.7*cos(tau*k/24))) for k in range(24)],.42,'wood',n=7,loop=True),.1)
    return shoe


# ---- the bell ------------------------------------------------------------------------------------------------------
# Along +X from the loop it hangs by, 0, to its mouth. (x, how wide)
WALL = [(3.6,.6),(3.75,2.6),(4.1,4.1),(4.8,5.35),(5.8,6.05),(7.4,6.4),(10.,6.6),(14.,6.85),(17.0,7.15),(18.6,7.55),(19.6,8.05),(20.6,8.35),(21.2,8.40),(MOUTH,8.25)]
wall = lambda x: keyed(WALL,x)[0]


def round_(x, r, n):
    return [V((x,r*sin(tau*j/n),r*cos(tau*j/n))) for j in range(n)]


def bell():
    """A temple bell: a loop of two beasts, a dome, four rows of studs, the crossed bands, the seat where it is struck, a heavy lip. Green has run down from every ledge, and
    where hands have held it the bronze is bare. Inside hangs the torn ring that carried its tongue."""
    model = Shape()
    n = 144
    xs = sorted({x for x,_ in WALL}|{round(4.8+.15*i,2) for i in range(108)})
    def green(x, j):
        """Verdigris runs down in tongues from under the dome and from every band."""
        a = tau*j/n
        for ledge,long,k in ((4.5,2.4,0.),(6.7,2.9,1.7),(11.8,3.2,3.1),(17.2,2.3,4.6)):
            tongue_ = .55*sin(7*a+k+.8*sin(3*a))+.45*sin(12*a+2.1*k)
            if 0<=x-ledge<long*max(0,tongue_)**.8:
                return True
        return False
    paint = lambda i,j: 'verd' if green(xs[min(i,len(xs)-1)],j) else 'bronze'
    def lit(q):
        a = np.arctan2(q[:,1],q[:,2])
        return np.clip(.40*np.cos(a*4+.4)*np.clip((q[:,0]-3)/4,0,1)-.08,-1,1)
    model.toned(lambda: model.loft([round_(x,wall(x),n) for x in xs]+[round_(MOUTH-.1,7.0,n),round_(19.,6.3,n),round_(12.,5.6,n),round_(7.,5.0,n),round_(5.6,2.4,n),round_(5.4,.3,n)],
                                   lambda i,j: paint(i,j) if i<len(xs)-1 else 'worn' if i==len(xs)-1 else 'hollow'),lit)
    # The bands that go round it: a rounded ledge with a groove on each side.
    for x,high,paint_ in ((6.3,.36,'worn'),(10.6,.42,'worn'),(11.5,.30,'bronze'),(16.0,.42,'worn'),(16.9,.30,'bronze')):
        rows = [(-.42,-.1),(-.34,.7),(0,1.),(.34,.7),(.42,-.1)]
        model.drawn(.55,lambda: model.toned(lambda: model.loft([round_(x+d,wall(x+d)+high*h,n) for d,h in rows],lambda i,j: paint_),lambda q: .30*np.cos(np.arctan2(q[:,1],q[:,2])*4+.4)+.12))
    # The bands that come down from the dome and cross them.
    for k in range(4):
        a0 = tau*k/4+tau/8
        for off in (-.10,.10):
            rings = []
            for i in range(19):
                x = 6.3+9.8*i/18
                r = wall(x)
                put = lambda a,h: V((x,(r+h)*sin(a0+a),(r+h)*cos(a0+a)))
                rings.append([put(off-.058,-.1),put(off-.045,.34),put(off+.045,.34),put(off+.058,-.1)])
            model.drawn(.4,lambda: model.toned(lambda: model.loft(rings,lambda i,j: 'worn'),.0))
        # Studs, four rows of them between the bands.
        a1 = tau*k/4
        for i in range(3):
            for c in range(4):
                x, a = 7.35+1.05*i, a1+(c-1.5)*.235
                r = wall(x)
                out = V((0,sin(a),cos(a)))
                u, v = X, out.cross(X)
                base = V((x,0,0))+out*(r-.12)
                sgn = 1 if u.cross(v).dot(out)>0 else -1
                rows = [(0,.34,.34),(.34,.34,.34),(.62,.24,.24),(.74,.05,.05)]
                model.drawn(.45,lambda: model.toned(lambda: model.profile(base,u,v*sgn,rows,lambda i,j: 'worn',n=9),.35))
        # The seat where it is struck: a flower of eight leaves, worn bright.
        x, r = 13.7, wall(13.7)
        out = V((0,sin(a1),cos(a1)))
        v = out.cross(X)
        base = V((x,0,0))+out*(r-.10)
        sgn = 1 if X.cross(v).dot(out)>0 else -1
        lobes = lambda size,h: [base+out*h+X*(size*(1+.13*cos(8*t))*cos(t))+v*(sgn*size*(1+.13*cos(8*t))*sin(t)) for t in (tau*q/48 for q in range(48))]
        model.drawn(.6,lambda: model.toned(lambda: model.loft([lobes(1.75,-.25),lobes(1.75,.30),lobes(1.45,.46),lobes(1.05,.34)],['worn','worn','bronze']),.25))
        model.drawn(.6,lambda: model.toned(lambda: model.profile(base,X,v*sgn,[(.2,.86,.86),(.55,.80,.80),(.72,.50,.50),(.76,.05,.05)],['worn']*3,n=18),.55))
    # The loop: two beasts with one body, a knob between their heads.
    arch = [V((4.0,2.5*c,0))+V((-3.6*s,.35*c*s,0)) for c,s in ((cos(pi*i/14),sin(pi*i/14)) for i in range(15))]
    model.toned(lambda: model.cord(arch,[1.15,1.05,.95,.88,.82,.80,.86,.92,.86,.80,.82,.88,.95,1.05,1.15],'bronze',n=12),lambda q: np.clip(.7*np.sin(np.arange(len(q))/12*2.4)+.1,-1,1))
    for s in (-1,1):
        root = V((2.7,2.75*s,0))
        for z in (-.55,.55):
            leaf(model,[root+V((.2,0,z)),root+V((-1.0,.75*s,z*1.3)),root+V((-1.75,1.6*s,z*1.7))],[.42,.34,.05],Z,'worn',.7)
        leaf(model,[root+V((.6,.3*s,0)),root+V((.9,1.3*s,0)),root+V((1.35,1.75*s,0))],[.55,.48,.10],Z,'bronze',.8)
    leaf(model,[V((.3,0,0)),V((-.6,0,0)),V((-1.35,0,0))],[.62,.50,.05],Y,'worn',.9)
    # Inside: the torn ring.
    model.toned(lambda: model.cord([V((5.4,0,0)),V((8.6,0,0))],.55,'iron',n=8),0)
    hook = [V((8.6+1.5*(1-cos(t)),1.5*sin(t),0)) for t in (radians(d) for d in range(0,235,18))]
    model.toned(lambda: model.cord(hook,[.5]*(len(hook)-1)+[.18],'iron',n=8),.2)
    return model


def binding():
    """The surplice drawn up over the mouth of the bell as one wraps what must not sound: gathered under the studs by an ivory cord, its edge standing up over it in a
    frill, its seams running down to the mouth, and knotted. In the bell's own axes."""
    model = Shape()
    n = 176
    def pleat(a, x):
        return sin(9*a+.5*sin(2*a)+.05*x)+.45*sin(16*a+1.3)
    rows = [(8.9,1.9),(9.6,1.35),(10.4,.55),(11.0,.95),(12.4,1.25),(14.4,1.15),(16.6,1.0),(18.6,.9),(20.2,.85),(21.4,.8),(22.3,.35)]
    rings, tones = [], []
    for k,(x,h) in enumerate(rows):
        ring, tone = [], []
        for j in range(n):
            a = tau*j/n
            p = pleat(a,x)
            near = exp(-((x-10.4)/3.2)**2)
            r = wall(min(MOUTH,x))+h+.42*p*near+.10*p
            top = x+(.55*p if k==0 else .25*p if k==1 else 0)
            ring.append(V((top,r*sin(a),r*cos(a))))
            tone.append(np.clip(.75*p*(near+.18)-.05+(-.6 if k==2 else 0),-1,1))
        rings.append(ring); tones.append(tone)
    # Shut over the mouth.
    for x,r in ((23.0,5.6),(23.3,2.5),(23.4,.3)):
        rings.append([V((x,(r+.25*sin(9*tau*j/n))*sin(tau*j/n),(r+.25*sin(9*tau*j/n))*cos(tau*j/n))) for j in range(n)])
        tones.append([-.3]*n)
    seam = [round(n*(k+.5)/8) for k in range(8)]
    model.toned(lambda: model.loft(rings,lambda i,j: 'gold' if i==0 or i==9 else 'ivory' if j in seam and 3<=i<9 else 'soot'),np.array(tones))
    for x in (10.15,10.75):
        model.toned(lambda: model.cord([V((x,(wall(x)+1.0)*sin(tau*j/40),(wall(x)+1.0)*cos(tau*j/40))) for j in range(40)],.42,'ivory',n=8,loop=True),lambda q: np.clip(.7*np.sin(np.arange(len(q))*.7),-1,1))
    for a in (0,pi):
        out = V((0,sin(a),cos(a)))
        at = V((10.6,0,0))+out*(wall(10.6)+1.5)
        v = X.cross(out)
        model.toned(lambda: model.cord([at-v*2.0-X*.7,at-v*.7+out*.7,at+v*.7+out*.7,at+v*2.0+X*.7],[.9,1.35,1.35,.9],'soot',n=12),lambda q: np.clip(.8*np.sin(q[:,1]*2.6+q[:,2]),-1,1))
    return model


def tongue():
    """The torn-out tongue of the bell: an iron stalk with its ring broken open, a ball, and a stub. Hangs from the origin."""
    model = Shape()
    hook = [V((0,1.05*sin(t),-1.0+1.05*cos(t))) for t in (radians(d) for d in range(-150,121,18))]
    model.toned(lambda: model.cord(hook,[.18]+[.42]*(len(hook)-2)+[.2],'iron',n=8),.1)
    model.toned(lambda: model.cord([V((0,0,-z)) for z in (1.9,2.6,5.6,6.6,7.4,8.4,9.4,10.1,10.5,11.6,11.9)],[.45,.5,.62,.8,1.5,2.0,1.6,.9,.62,.66,.3],'iron',n=14),lambda q: np.clip(.9*np.sin(np.arctan2(q[:,1],q[:,0]-.3)+2.4),-1,1))
    model.drawn(.4,lambda: model.toned(lambda: model.cord([V((2.02*sin(tau*k/20),2.02*cos(tau*k/20),-8.4)) for k in range(20)],.22,'worn',n=6,loop=True),.2))
    return model


# ---- the costume ---------------------------------------------------------------------------------------------------
CORDS, LINKS = 28, 8                    # the simulated half of the robe, all the way round
COLUMNS, UPPER, LOWER = 168, 14, 36     # its drawn mesh: round, down the trunk, below the waist
WAIST = .36                             # how far down the pattern the waist is
HUNG = 1.05                             # the section of the trunk it hangs from


def rounded(count, fine):
    """Weights that read count points on a closed round as a smooth curve at fine places."""
    w = np.zeros((fine,count))
    for i in range(fine):
        u = i*count/fine
        k, t = int(u), u-int(u)
        for d,v in zip((-1,0,1,2),(-.5*t+t*t-.5*t**3,1-2.5*t*t+1.5*t**3,.5*t+2*t*t-1.5*t**3,-.5*t*t+.5*t**3)):
            w[i,(k+d)%count] += v
    return w


def over(points, out, capsules):
    """How far each point has to go along out to lie outside every limb that is ahead of it that way, also one it has fallen behind."""
    p, o = points.reshape(-1,3), out.reshape(-1,3)
    need = np.zeros(len(p))
    for a,b,r in capsules:
        a, b = np.array(tuple(a)), np.array(tuple(b))
        n = max(2,int(np.linalg.norm(b-a)/(r*.35))+1)
        for t in np.linspace(0,1,n):
            c = a+(b-a)*t-p
            along = (c*o).sum(1)
            inside = r*r-((c*c).sum(1)-along**2)
            need = np.maximum(need,np.where(inside>0,along+np.sqrt(np.maximum(0,inside)),0))
    return need.reshape(points.shape[:-1])


def tent(need, slope=1.1, times=14):
    """What lies beside a lifted part of a sheet goes some of the way: columns run round, rows down."""
    for _ in range(times):
        need = np.maximum(need,np.maximum(np.roll(need,1,0),np.roll(need,-1,0))-slope)
        need[:,:-1] = np.maximum(need[:,:-1],need[:,1:]-slope*1.2)
        need[:,1:] = np.maximum(need[:,1:],need[:,:-1]-slope*.5)
    return need


def laid(line, size):
    """A cord of this length laid along a line: what the line goes round, the cord comes short of at its end."""
    along = np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(line,axis=0),axis=1))])
    at = np.linspace(0,min(size,along[-1]),len(line))
    return np.stack([np.interp(at,along,line[:,k]) for k in range(3)],1)


def before(points, sheet, most, gap=.7, cell=.8):
    """How far each point has to come toward the camera (it looks along X) to lie in front of a sheet, a grid of points. Nothing for what lies further behind it than most: that is
    the far side. The picture keeps every outline: only what hides what is changed."""
    fine = np.asarray(sheet,float)
    for axis in (0,1):
        a, b = (np.take(fine,range(*r),axis) for r in ((0,fine.shape[axis]-1),(1,fine.shape[axis])))
        fine = np.concatenate([fine]+[a+(b-a)*t for t in (.2,.4,.6,.8)],axis)
    fine = fine.reshape(-1,3)
    low = fine[:,1:].min(0)-2*cell
    size = ((fine[:,1:].max(0)-low)/cell).astype(int)+4
    depth = np.full(size,1e6)
    np.minimum.at(depth,tuple(((fine[:,1:]-low)/cell).astype(int).T),fine[:,0])
    wide = depth.copy()
    for i in (-1,0,1):
        for j in (-1,0,1):
            wide = np.minimum(wide,np.roll(depth,(i,j),(0,1)))
    p = np.asarray(points,float)
    at = ((p[...,1:]-low)/cell).astype(int)
    held = (at>=0).all(-1) & (at<size).all(-1)
    at = np.clip(at,0,size-1)
    need = p[...,0]-(wide[at[...,0],at[...,1]]-gap)
    return np.where(held & (need>0) & (need<most),need,0.)


def ease(t):
    t = min(1,max(0,t))
    return t*t*(3-2*t)


class NagiCostume(ShizuneCostume):
    legs, shins = 1.10, 1.06

    def __init__(self, rig, body, emission, who):
        self.outer, self.hand_axes, self.fields = {}, {}, None
        ArmorCostume.__init__(self,rig,body,emission,who)
        self.dye = dict(red='glove',plate='glove',rose='glovelit',knuckle='glovelit')      # what Raikon's hand is painted with
        for name,index in self.paint.items():
            if name in TONES:
                self.cel(self.materials[index],PAINT[name],*TONES[name])
        self.printed(self.materials[self.paint['robe']],'nagi_robe.png','nagi_sleeve.png')
        self.printed(self.materials[self.paint['kesa']],'nagi_kesa.png','nagi_kesa.png')
        shoe = sandal()
        for name,model in (('Mask',face()[0]),('Right boot',shoe),('Left boot',shoe)):
            ob = self.parts[name]
            ob.data.polygons.foreach_set('use_smooth',[True]*len(ob.data.polygons))
            ob.data.set_sharp_from_angle(angle=radians(42))
            ob.modifiers['Ink contour'].thickness = -INNER*self.ink
            self.wash(ob,model.tones)
            self.share(ob,model.ink)
        self.models, self.casts, self.caught = {}, {}, None
        self.weights, self.sheets, self.steel, self.scabbard_way, self.corners = {}, {}, None, None, None
        self.outside = self.cover = None
        self.cuffs = {}

    # ---- fields ----
    @staticmethod
    def defaults(clip):
        hush = clip.get('stance')=='hush'
        return dict(bare=float(hush), tuck=float(hush), bound=float(hush), hood=float(not hush), cord=LONG if hush else SHORT, holds='right' if hush else 'left',
                    grip=float(clip.get('holds',('left','right')[hush])=='right') if isinstance(clip.get('holds','left'),str) else None)

    def asked(self, clip, frame):
        own = self.defaults(clip)
        found = {name:float(self.read(clip,name,own.get(name) if default is None else default,frame)) for name,default in NUMBERS.items()}
        found.update({name:self.read(clip,name,own.get(name) if default is None else default,frame) for name,default in WORDS.items()})
        return found

    def settle_fields(self, frame):
        self.fields = self.asked(self.clip,frame)
        if not self.tween:
            return
        before, after, t = self.tween
        if before.get('clip') is self.clip and after.get('clip') is self.clip and abs(after['frame']-before['frame'])<=1:
            return
        a, b = before.get('fields',self.fields), after.get('fields',self.fields)
        self.fields = {name:a[name]+(b[name]-a[name])*t for name in NUMBERS}
        self.fields.update({name:(a if t<.5 else b)[name] for name in WORDS})

    def at_frame(self, name, default, frame):
        if self.fields and name in self.fields:
            return self.fields[name]
        return RaikonCostume.at_frame(self,name,default,frame)

    # ---- a drawing ----
    def step(self, frame, travel, cuffs, draw):
        hip = self.position('Hips')
        speed, spin = self.advance(hip+travel,self.frame('Hips')@X)
        self.now = frame
        self.settle_fields(frame)
        self.strength = self.blow(frame)
        self.stack = self.sections()
        self.legs_now = {side:[self.position(side+n) for n in ('UpLeg','Leg','Foot')] for side in SIDES}
        f = self.fields
        self.robe(frame,travel,speed,spin,draw)
        self.arms_now = self.reach_arms(frame)
        self.surplice(frame,travel,speed,spin,draw)
        for side in SIDES:
            self.sleeve(side,frame,travel,speed,spin,draw)
        self.belfry(frame,travel,speed,spin,draw)
        self.tails(frame,travel,speed,spin,draw)
        self.token(frame,travel,speed,spin,draw)
        if not draw:
            return
        self.trunk()
        for side in SIDES:
            self.leg(side)
            self.arm(side)
        at, q = self.position('Head'), self.frame('Head')
        self.rigid('Cowl','Head',cowl,at+q@self.skull,q.to_matrix())
        self.straw(at,q)
        for name,bone in (('Mask','Head'),('Right boot','RightFoot'),('Left boot','LeftFoot')):
            self.contour(name,self.frame(bone).inverted()@X)
        held, ob = self.held[0], self.parts['Held weapon']
        hull = ob.modifiers['Ink contour']
        if not hull.vertex_group:
            self.share(ob,held.solid.ink)
            self.wash(ob,held.solid.tones)
            ob.data.polygons.foreach_set('use_smooth',[True]*len(ob.data.polygons))
            ob.data.set_sharp_from_angle(angle=radians(34))
        hull.thickness = -INNER*self.ink
        self.contour('Held weapon',self.turn_now.transposed()@X)
        ob.hide_render = held.at=='none'
        for key,ob in self.outer.items():
            ob.hide_render = self.parts[key[:-8]].hide_render
        self.eyes.hide_render = False
        self.eye_facing = (q@Y).x>-.3
        near = -1 if (q@X).x>=0 else 1
        self.eye = (at+q@(self.skull+on_face(3.6,6.1,near)))*.001

    def straw(self, at, q):
        """The hood, on the head or fallen back between the shoulders."""
        on = ease(self.fields['hood'])
        chest = self.frame('Spine2')
        back = self.position('Neck')+chest@V((0,14.0,-3.0))
        # Its crown is down and behind. When the back is bent it does not stand up with it: it hangs.
        # And it never shows its hollow: when the breast is toward us its crown would point away, so there it stays level with the picture.
        ahead = (chest@Y)*(chest@Z).z-(chest@Z)*(chest@Y).z          # level, however low the breast is bowed
        level = Matrix.Rotation(max(radians(18),atan2(-ahead.x,ahead.y)),3,'Z').to_quaternion()
        fallen = level@Matrix.Rotation(radians(-118),3,'X').to_quaternion()@Matrix.Rotation(radians(95),3,'Z').to_quaternion()
        turn = fallen.slerp(q,on)
        head = at+q@(self.skull+V((0,0,.2)))
        spot = back.lerp(head,on)+X*(5.*(1-on))
        # Whoever lies on his back has the fallen hood past his head and not under him.
        flat = ease(1-(chest@Z).z/.62)*ease(-(chest@Y).z/.45)*(1-on)         # a deep bow is not lying down
        away = head-self.position('Hips')
        away = V((away.x,away.y,0)).normalized() if hypot(away.x,away.y)>1 else Y
        if flat>0:
            spot = spot.lerp(V((head.x,head.y,9.))+away*17.+X*5.,flat)
        turn = turn.to_matrix()@Matrix.Scale(1-.13*(1-on),3)
        ob = self.rigid('Straw hood','Head',hood,spot,turn)
        # Straw is stiff at the crown. Under the chin it hangs, and what would go into the deck lies on it.
        co = self.casts.setdefault('straw',np.array([tuple(v.co) for v in ob.data.vertices]))
        m, o = np.array(turn), np.array(tuple(spot))
        at_ = co@m.T+o
        long = np.maximum(0,3.-co[:,2])
        axis = -(turn@Z)
        sag = .62*on*ease((-axis.z+.05)/.45)                    # none for one who lies
        sag *= 1-.8*ease(((turn@Z).normalized().dot(-(q@Y))-.04)/.25)     # on a bowed head it stands off the shoulders
        hang = axis.lerp(-Z,sag)
        at_ += np.outer(long,np.array(tuple(hang.normalized()*axis.length-axis)))
        at_[:,2] = np.where(at_[:,2]<1.4,.5+.9*np.exp(np.minimum(0,at_[:,2]-1.4)*.35),at_[:,2])
        # The top of a sleeve goes under the straw, unless the arm is raised past it.
        for side,sleeve in self.cuffs.items():
            if sleeve is None or on<.5:
                continue
            shoulder, elbow = self.arms_now[side][:2]
            hangs = 1-ease(((elbow-shoulder).normalized().z-.12)/.35)
            at_[:,0] -= hangs*before(at_,sleeve,11.)
        ob.data.vertices.foreach_set('co',((at_-o)@np.linalg.inv(m).T).astype(np.float32).ravel())
        ob.data.update()

    # ---- trunk ----
    def sections(self):
        hips, low, mid, high = (self.frame(n) for n in ('Hips','Spine','Spine1','Spine2'))
        a, b, c, d, neck = (self.position(n) for n in ('Hips','Spine','Spine1','Spine2','Neck'))
        # Centre, frame, half width, front, back.
        return [(a+hips@V((0,0,-1.5)),hips,6.6,5.8,6.4), (a.lerp(b,.75),low,5.8,5.2,5.3), (c,mid,6.3,5.6,5.6),
                (d,high,7.1,6.3,6.0), (d.lerp(neck,.5),high,7.3,5.5,6.1), (d.lerp(neck,.86),high,5.2,3.9,5.0),
                (neck+high@V((0,0,1.0)),high,3.0,2.8,3.4)]

    def trunk(self):
        degs, ks = np.arange(48)*360/48, np.linspace(.2,5.7,30)
        wash = np.array([[.45*sin(radians(d)*6+k*2.6)-.1 for d in degs] for k in ks])
        self.painted('Under robe','Spine1',self.wall(ks,degs,.35),'under',wash)
        # The ivory cloth of the cowl goes on over the neck and lies round the shoulders.
        n = 56
        degs = np.arange(n)*360/n
        rows = [(6.0,1.6),(5.7,1.7),(5.3,2.0),(4.9,2.2),(4.55,2.0)]
        fold = np.sin(np.radians(degs)*7+.6)
        rings = np.concatenate([self.wall([k],degs,(lift+.35*fold*(i/4))[None,:])for i,(k,lift) in enumerate(rows)]+[self.wall([4.6],degs,.6)])
        tone = np.array([np.clip(.7*fold*(i/3)+.05-(.5 if i==0 else 0),-1,1) for i in range(5)]+[np.full(n,-.8)])
        self.painted('Cowl foot','Spine2',rings,'ivory',tone)
        neck, head, q, chest = self.position('Neck'), self.position('Head'), self.frame('Head'), self.frame('Spine2')
        top = head+q@(self.skull+V((0,1.0,1.0)))
        stations = [(neck-chest@Z*1.4+chest@Y*.4,5.0,4.8),(neck.lerp(top,.3),4.3,4.5),(neck.lerp(top,.7),4.4,4.7),(top,4.7,5.0),(top+q@Z*1.6,4.6,5.0)]
        m = 40
        rings = [[tuple(c+chest@V(((w+.18*sin(9*a+i))*sin(a),-(d+.18*sin(9*a+i))*cos(a),0))) for a in (tau*j/m for j in range(m))] for i,(c,w,d) in enumerate(stations)]
        self.painted('Cowl neck','Neck',rings,'ivory',np.array([[.7*sin(9*tau*j/m+i*1.4)-.05 for j in range(m)] for i in range(5)]))

    # ---- the robe ----
    def upper_edge(self, deg, bare):
        """How high the robe goes at an angle of the trunk. Bared, it falls from the left shoulder to the right hip."""
        s = ease((.50-sin(radians(deg)))/1.0)
        front = max(0,cos(radians(deg)))
        whole = 5.55-.55*exp(-(((deg+180)%360-180)/24)**2)
        return whole-(whole-(1.72+.25*front))*s*bare

    def sheet(self, name, frame, travel, speed, spin, draw, spec):
        """A sheet of cloth all the way round: from its upper edge down the trunk, and from the waist on in simulated cords. spec: bare, size (its length under the waist, mm,
        by angle), flare (by t), off (mm it lies out from the trunk), folds, paint, lining, cut (where on the drawing the cloth under the waist begins), limbs."""
        q = self.frame('Hips')
        down, lying = self.fall()
        blow = self.strength
        speed = speed/(1+.9*abs(speed))         # so much cloth fills with air, but it does not stand out like a sail
        chains = []
        for c in range(CORDS):
            deg = -360*c/CORDS
            root = self.at(HUNG,deg,spec['off'])+travel
            out = q@radial(radians(deg))
            behind, front = max(0,-cos(radians(deg))), max(0,cos(radians(deg)))
            size = spec['size'](behind,front,sin(radians(deg)))
            guide = [root]
            for i in range(LINKS):
                t = (i+.5)/LINKS
                gust = (.03+.22*blow)*(self.wave(frame,.21,c*.45-3.2*t)+.4*self.wave(frame,.37,c*.9-2*t))
                aim = down+out*(spec['flare'](t,behind)*(1-lying))
                aim = aim+Y*((1.5*blow*t*(.6+.4*behind)+.70*speed*t+gust*t)*(1-.6*lying))
                aim = aim+out*(1.25*spin*t*(1-lying))+Z*(.16*spin*t+.3*blow*t*t)
                p = guide[-1]+aim.normalized()*(size/LINKS)
                if p.z<travel.z+1.0:
                    # What is too long lies on the deck and runs out.
                    p.z = travel.z+1.0
                    flat = V((aim.x,aim.y,0))
                    p = guide[-1]+(flat.normalized()*sqrt(max(.01,(size/LINKS)**2-(guide[-1].z-p.z)**2)) if flat.length>.01 else V())+Z*(p.z-guide[-1].z)
                guide.append(p)
            g = np.array([tuple(p) for p in guide])
            ways = np.tile(np.array(tuple((out-down*out.dot(down)).normalized())),(len(g),1))
            need = exits(g,ways,spec['limbs'])*spec['tuck']+over(g,ways,spec['limbs'])*(1-spec['tuck'])
            for i in range(LINKS-1,0,-1):
                need[i] = max(need[i],need[i+1]*.62)
            g = g+ways*need[:,None]
            if spec['tuck']<.5:
                g = laid(g,size)
            chains.append(self.solve(f'{name} {c}',[guide[0]]+[V(p) for p in g[1:]],V((0,.02+.12*speed,-.06)),.32,.72,spec['limbs'],.8,leash=11))
        if not draw:
            return None
        p = np.array([[tuple(v) for v in chain] for chain in chains])-np.array(tuple(travel))
        if 'sheet' not in self.weights:
            self.weights['sheet'] = rounded(CORDS,COLUMNS), catmull(LINKS+1,LOWER)
        a, b = self.weights['sheet']
        lower = np.tensordot(b,np.tensordot(a,p,axes=(1,0)),axes=(1,1)).transpose(1,0,2)
        u = np.arange(COLUMNS)/COLUMNS
        tops = np.array([self.upper_edge(-360*x,spec['bare']) for x in u])
        upper = np.zeros((COLUMNS,UPPER,3))
        for j in range(COLUMNS):
            ks = np.linspace(tops[j],HUNG,UPPER)
            lifts = np.interp(ks,[1.0,1.8,3.4,4.4,5.7],[spec['off'],spec['off']*.9,spec['off']*.62,spec['off']*.55,spec['off']*.40])
            upper[j] = self.wall(ks,[-360*u[j]],lifts[:,None])[:,0]
        grid = np.concatenate([upper,lower[:,1:]],1)
        rows = grid.shape[1]
        s = np.linspace(0,1,LOWER)[1:]
        full = (5.55-tops[:,None])/(5.55-HUNG)*WAIST
        v = np.concatenate([full+(WAIST-full)*np.linspace(0,1,UPPER)[None,:],np.repeat((spec['cut']+(1-spec['cut'])*s)[None,:],COLUMNS,0)],1)
        around = np.concatenate([grid[-1:],grid,grid[:1]])
        du, dv = (around[2:]-around[:-2])/2, np.gradient(grid,axis=1)
        way = np.cross(du,dv)
        way /= np.maximum(1e-6,np.linalg.norm(way,axis=2,keepdims=True))
        if ((grid-grid.mean(0,keepdims=True))*way).sum()<0:
            way = -way
        phase = u[:,None]*tau
        under = np.concatenate([np.zeros(UPPER),s])[None,:]
        fall = np.clip(under/.55,0,1)
        relief = spec['folds']*((1.15*np.sin(phase*8+.6)+.80*np.sin(phase*13+2.1+under*1.4)+.35*np.sin(phase*22+under*3))*fall)
        chest = .32*np.sin(phase*5+v*16)*np.clip(1-abs(v-.2)/.18,0,1)
        # Where it is folded down over the belt it bunches.
        bunch = spec['bare']*np.clip(1-abs(np.arange(rows)[None,:]/UPPER-.55)/.55,0,1)*np.clip((3.6-tops[:,None])/1.6,0,1)
        relief = relief+chest*(1-bunch)+bunch*(1.3+.55*np.sin(phase*9+np.arange(rows)[None,:]*.8))
        outer = grid+way*relief[...,None]
        if spec['tuck']<.5:
            # Over the legs and never through between them.
            ways = np.array([tuple((o-down*o.dot(down)).normalized()) for o in (q@radial(radians(-360*x)) for x in u)])
            ways = np.repeat(ways[:,None],LOWER-1,1)
            outer[:,UPPER:] += ways*tent(np.minimum(over(outer[:,UPPER:],ways,spec['limbs_here']),spec['most']))[...,None]
            if name!='Robe' and self.outside is not None:
                # And over the robe, at every point over the same length of it.
                long = np.array([spec['size'](max(0,-cos(tau*x)),max(0,cos(tau*x)),-sin(tau*x)) for x in u])/53.5
                rows_ = np.outer(long,np.linspace(0,1,LOWER)[1:])*(LOWER-1)
                low_ = np.clip(rows_.astype(int),0,LOWER-2)
                part = (rows_-low_)[...,None]
                robe = self.outside[:,UPPER-1:]
                col = np.arange(COLUMNS)[:,None]
                lies = robe[col,low_]*(1-part)+robe[col,low_+1]*part
                need = np.clip(((lies-outer[:,UPPER:])*ways).sum(-1)+1.6,0,None)
                # The robe may bulge beside that point: whatever of it lies right behind the cloth counts.
                for dc in (-4,-2,0,2,4):
                    for dr in (-6,-3,0,3,6):
                        d = robe[(col+dc)%COLUMNS,np.clip(low_+dr,0,robe.shape[1]-1)]-outer[:,UPPER:]
                        along = (d*ways).sum(-1)
                        need = np.maximum(need,np.where((d*d).sum(-1)-along**2<4.,along+1.3,0))
                outer[:,UPPER:] += ways*tent(np.minimum(need,6))[...,None]
                outer[...,0] -= tent(before(outer,self.outside,16.),.9)
                self.cover = outer
        else:
            outer = shove(outer,spec['limbs_here'])
        inner = outer-way*.75
        slope = (np.roll(relief,-1,0)-np.roll(relief,1,0))/2*22
        tone = np.clip(.62*relief*(1-.5*bunch)-.18*slope+.05,-1,1)*np.clip(.3+fall+bunch,0,1)
        rings = np.concatenate([outer,inner[:,::-1]],1)
        wash = np.concatenate([tone,np.clip(-.45-.6*relief,-1,1)[:,::-1]],1)
        places = np.zeros((COLUMNS,2*rows,3))
        places[:,:rows,0], places[:,rows:,0] = u[:,None], u[:,None]
        places[:,:rows,1], places[:,rows:,1] = 1-v, (1-v)[:,::-1]
        # The last column goes on to the first: there the drawing runs on to 1.
        ob = self.painted(name,'Hips',np.concatenate([rings,rings[:1]]),lambda i,j: spec['paint'] if j<rows-1 else spec['lining'],np.concatenate([wash,wash[:1]]),None)
        places = np.concatenate([places,places[:1]+np.array((1.,0,0))])
        for kind,values,type_ in (('place',places,'FLOAT_VECTOR'),('tone',np.concatenate([wash,wash[:1]]),'FLOAT')):
            field = ob.data.attributes.get(kind) or ob.data.attributes.new(kind,type_,'POINT')
            field.data.foreach_set('vector' if kind=='place' else 'value',np.asarray(values,np.float32).ravel())
        # A rolled edge along the top.
        edge, up = outer[:,0], np.gradient(outer,axis=1)[:,0]
        up = -up/np.maximum(1e-6,np.linalg.norm(up,axis=1,keepdims=True))
        w = spec['band']
        n_ = way[:,0]
        band = np.stack([edge-n_*.7-up*w*.6,edge+n_*.55-up*w*.8,edge+n_*.95-up*w*.35,edge+n_*.95+up*w*.1,edge+n_*.3+up*w*.35,edge-n_*.6+up*w*.2],1)
        self.painted(name+' edge','Spine2',band,lambda i,j: spec['edge'][j],np.tile(np.array([-.6,-.2,.25,.4,.1,-.4]),(COLUMNS,1)),loop=True)
        return outer

    def robe(self, frame, travel, speed, spin, draw):
        tuck = self.fields['tuck']
        limbs, here = self.capsules_of(travel,1.1), self.capsules_of(V(),1.0)
        bell_ = lambda t,behind: (.24+.20*t+.60*max(0,(t-.62)/.38)**1.6+.06*behind)*(1-tuck)+(.34+.26*t)*tuck
        spec = dict(bare=self.fields['bare'], off=2.6, flare=bell_, folds=1., paint='robe', lining='lining', cut=WAIST+(1-WAIST)*.44*tuck, band=2.4, edge=['lining','soot','soot','soot','soot','lining'],
                    size=lambda behind,front,s: (53.5+2.0*behind)*(1-tuck)+(29.+5.*behind)*tuck, limbs=limbs, limbs_here=here, tuck=max(tuck,1-self.fields['drape']), most=14.)
        found = self.sheet('Robe',frame,travel,speed,spin,draw,spec)
        if found is not None:
            self.outside = found

    def surplice(self, frame, travel, speed, spin, draw):
        """The dark cloth over the left shoulder and under the right arm. In The Hush it is round the bell."""
        shown = self.fields['bound']<.5 and self.fields['bare']<.5
        limbs = [(a,b,r+1.6) for a,b,r in self.capsules_of(travel,1.1)]
        spec = dict(bare=1., off=4.0, flare=lambda t,behind: .33+.22*t+.05*behind, folds=.8, paint='kesa', lining='soot', cut=WAIST, band=1.9, edge=['soot','soot','gold','soot','soot','soot'],
                    size=lambda behind,front,s: 27.+5.*behind+3.*s, tuck=max(self.fields['tuck'],1-self.fields['drape']), most=6., limbs=limbs, limbs_here=[(a,b,r+1.6) for a,b,r in self.capsules_of(V(),1.0)])
        self.sheet('Surplice',frame,travel,speed,spin,draw and (shown or 'Surplice' not in self.parts),spec)
        if draw:
            for name in ('Surplice','Surplice edge'):
                self.parts[name].hide_render = not shown
            self.ring_of_it(shown)

    def ring_of_it(self, shown):
        """The bronze ring that holds the surplice at the breast."""
        if shown:
            clasp = Shape()
            c, a, b = self.at(3.7,18,4.4), self.at(3.7,30,4.4), self.at(4.3,18,4.4)
            u = (a-c).normalized()
            v = (b-c); v = (v-u*v.dot(u)).normalized()
            clasp.toned(lambda: clasp.ring(c+u.cross(v)*.0,u,v,1.75,.52,'gold'),lambda q: np.clip(.7*np.sin(np.arange(len(q))*.12),-1,1))
            for s in (-1,1):
                clasp.toned(lambda: clasp.cord([c+v*(s*1.6),c+v*(s*3.0)+u*.3*s,c+v*(s*4.4)+u*.2*s],[.7,.62,.4],'cordage',n=8),.1)
            self.articulated('Surplice ring','Spine2',clasp)
        if 'Surplice ring' in self.parts:
            self.parts['Surplice ring'].hide_render = not shown

    # ---- the sleeves ----
    def aside(self, points, sign, more=1.6):
        """Cloth that hangs beside the robe, moved out until it lies on it and not in it. The picture is flat: this only settles what covers what."""
        if self.outside is None:
            return points
        body = self.outside[:,UPPER-1:].reshape(-1,3)
        hip = np.array(tuple(self.position('Hips')))
        zs = np.linspace(0,60,13)
        deep, wide, mid = [], [], []
        for z in zs:
            near = body[abs(body[:,2]-z)<4]
            if len(near)<4:
                near = body[np.argsort(abs(body[:,2]-z))[:40]]
            mid.append((near[:,1].max()+near[:,1].min())/2)
            deep.append((near[:,1].max()-near[:,1].min())/2+.5)
            wide.append(max(6,abs(near[:,0]-hip[0]).max()))
        p = points.reshape(-1,3).copy()
        d, w, m = (np.interp(p[:,2],zs,arr) for arr in (deep,wide,mid))
        k = np.clip((p[:,1]-m)/d,-1,1)
        edge = (w+more)*np.sqrt(1-k*k*.96)
        off = (p[:,0]-hip[0])*sign
        push = (np.maximum(0,edge-off)*np.clip((67-p[:,2])/14,0,1)).reshape(points.shape[:-1])
        push = np.maximum(push,push[:,::-1])            # both walls of the sleeve go together
        out = points.copy()
        out[...,0] += sign*push
        return out

    def sleeve(self, side, frame, travel, speed, spin, draw):
        """A sleeve that reaches the deck: a tube at the shoulder, and from there on a sheet that hangs from the whole length of the arm, deepest at the wrist.
        The right one, once the arm is out of it, hangs empty from the belt."""
        f, sign = self.fields, -1 if side=='Right' else 1
        shoulder, elbow, hand, _ = self.arms_now[side]
        q = self.frame('Spine2')
        off = f['bare']>.5 and side=='Right'
        if off:
            hips = self.frame('Hips')
            root = self.at(1.5,-118,3.4)
            guide = [root+travel]
            for i in range(6):
                t = (i+.5)/6
                aim = -Z*(1-.25*t)+hips@V((-.30,.62,0))*(1-.5*t)+Y*(.95*self.strength*t+.9*speed*t+(.10+.3*self.strength)*self.wave(frame,.23,1.7-2.6*t)*t)
                p = guide[-1]+aim.normalized()*7.4
                p.z = max(p.z,travel.z+1.8)
                guide.append(p)
            limp = self.solve('Empty sleeve',guide,V((0,.03+.16*speed,-.10)),.22,.78,self.capsules_of(travel,1.4),1.2,leash=14)
            if not draw:
                self.solve(side+' sleeve bag',guide,V(),.24,.76,(),.8,leash=12)
                return
            path = [p-travel for p in limp]
            deep = 0.
        else:
            inside = shoulder-q@X*(sign*2.6)+q@Z*.3
            raised = max(0,(hand-elbow).normalized().z)
            wrist = elbow.lerp(hand,.84-.22*raised**1.5)
            path = [inside,shoulder,shoulder.lerp(elbow,.45),shoulder.lerp(elbow,.84),elbow.lerp(wrist,.20),elbow.lerp(wrist,.6),wrist]
            low = (wrist-elbow).normalized()
            links = 6
            deep = min(62.,max(30.,wrist.z*1.06+2.))        # as long as from here to the deck: its waves stand upright and its hem just lies
            guide = [wrist+travel]
            for i in range(links):
                t = (i+.5)/links
                gust = (.025+.20*self.strength)*self.wave(frame,.23,(0 if sign<0 else 1.6)-2.6*t)
                aim = -Z+Y*((.02+.12*t if side=='Right' else -.03)+.80*self.strength*t+.60*speed*t+gust*t)+Z*(.25*spin*t)
                p = guide[-1]+aim.normalized()*(deep/links)
                if p.z<travel.z+1.2:
                    p.z = travel.z+1.2
                    p = p+Y*.0
                guide.append(p)
            chain = self.solve(side+' sleeve bag',guide,V((0,.02+.14*speed,-.10)),.24,.76,(),.8,leash=13)
            if side=='Right' and f['bare']<=.5:
                self.solve('Empty sleeve',guide[:7],V(),.22,.78,(),1.2,leash=14)
            if not draw:
                return
            bag = np.array([tuple(p-chain[0]) for p in chain])
        path = smooth(smooth(path))
        arc = np.array([tuple(p) for p in path])
        far = np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(arc,axis=0),axis=1))])
        place = lambda t: np.array([np.interp(t*far[-1],far,arc[:,k]) for k in range(3)])
        count, m, arch = 34, 22, 9
        ts = np.linspace(0,1,count)
        if off:
            bag = np.array([[0,0,0],[0,1.0,-.2]])*8
            drop, reach, links = [(0,.35),(.5,.7),(1,1.)], [(0,1.6),(.3,1.5),(1,1.2)], 1
        else:
            drop = [(0,.0),(.10,.08),(.20,.36),(.30,.72),(.40,.92),(.55,.99),(1,1.)]
            reach = [(0,3.9),(.14,4.1),(.4,3.9),(.7,3.5),(1,3.0)]
        along = np.array([place(min(1,t+.05))-place(max(0,t-.05)) for t in ts])
        along /= np.maximum(1e-6,np.linalg.norm(along,axis=1,keepdims=True))
        way = bag[-1]/max(1e-6,np.linalg.norm(bag[-1]))
        n = np.cross(along[-1],way)
        n = n/np.linalg.norm(n) if np.linalg.norm(n)>.15 else np.array(tuple(X*sign))
        sides = []
        for on in along[::-1]:
            n = n-on*(n@on)
            n = n/max(1e-6,np.linalg.norm(n))
            sides.append(n)
        sides = np.array(sides[::-1])
        def ring(t, thin=0., short=0.):
            c = place(t)
            on, n = (np.array([np.interp(t,ts,arr[:,k]) for k in range(3)]) for arr in (along,sides))
            on, n = on/np.linalg.norm(on), n/np.linalg.norm(n)
            up = np.cross(on,n)
            if up[2]<0 and not off:
                up, n = -up, -n
            d, r = keyed(drop,t)[0]*(1-short), keyed(reach,t)[0]-thin
            s = np.linspace(0,1,m)
            run = np.stack([np.interp(s*links,range(links+1),bag[:,k]) for k in range(3)],1)*d
            if not off:
                # Behind the wrist the cloth hangs back toward the body, in one line from the shoulder.
                run[:,1] += (.62-t)*s*s*8.
            half = (r*(1-.80*s**.6)+.55*np.sin(pi*s)*d*(1+.5*np.sin(t*9+2)))[:,None]
            half = np.maximum(.35,half-thin*.4)
            a, b = c+run+n*half, c+run-n*half
            top = [c+(n*cos(w)+up*sin(w))*r for w in np.linspace(0,pi,arch+2)[1:-1]]
            return np.concatenate([a[::-1],np.array(top),b])
        rings = [ring(t) for t in ts]
        rings += [ring(1.,.45,.01),ring(.985,.6,.02),ring(.96,.8,.04)]
        rings = np.array(rings)
        total = 2*m+arch
        s = np.concatenate([np.linspace(1,0,m),np.zeros(arch),np.linspace(0,1,m)])
        places = np.zeros((count+3,total,3))
        places[:,:,0], places[:,:,1], places[:,:,2] = np.concatenate([ts,[1,1,1]])[:,None], 1-s[None,:], 1
        t_, s_ = np.concatenate([ts,[1,1,1]])[:,None], s[None,:]
        if off:
            fold = .7*np.sin(s_*9+t_*5)
        else:
            # Long folds, all from the elbow and the shoulder, that open toward the deck.
            fold = (.72*np.sin(t_*21-s_*2.2+.4)+.42*np.sin(t_*34-s_*3+2.))*np.clip(s_*2.6-.15,0,1)*np.clip(t_*3-.5,0,1)
            outward = np.array(tuple(X*sign))
            rings = rings+outward[None,None,:]*(fold*1.0)[...,None]
            rings = self.aside(self.on_deck(rings,.9),sign,8.)
            # Where the arm is folded or raised, the cloth from the wrist lies over the cloth from the elbow, and not in it.
            t_out = np.concatenate([ts,[1,1,1]])
            rings = rings+outward[None,None,:]*(3.2*t_out-4.5*f['hood']*np.clip(1-t_out/.22,0,1))[:,None,None]        # and its top lies under the hood
            if sign<0 and self.cover is not None and not self.parts['Surplice'].hide_render:
                # The near sleeve hangs in front of the dark cloth and its rolled edge.
                need = before(rings,self.cover,7.,1.9).max(1)
                for _ in range(6):
                    need = np.maximum(need,np.maximum(np.roll(need,1),np.roll(need,-1))-1.)
                rings = rings-np.array(tuple(X))[None,None,:]*need[:,None,None]
        self.cuffs[side] = None if off else rings
        lit = np.concatenate([np.full(m,.0),.30*np.sin(np.linspace(0,pi,arch)),np.full(m,.0)])[None,:]
        wash = np.clip(fold*.95+lit-.10*s_+.08,-1,1)
        wash[count:] = -.55
        name = side+' long sleeve'
        ob = self.painted(name,side+'Arm',rings,lambda i,j: 'robe' if i<count-1 else 'lining',wash)
        for kind,values,type_ in (('place',places,'FLOAT_VECTOR'),('tone',wash,'FLOAT')):
            field = ob.data.attributes.get(kind) or ob.data.attributes.new(kind,type_,'POINT')
            field.data.foreach_set('vector' if kind=='place' else 'value',np.asarray(values,np.float32).ravel())

    # ---- arms ----
    def reach_arms(self, frame):
        chest = self.frame('Spine2')
        out = {}
        for side in ('Right','Left'):
            sign = -1 if side=='Right' else 1
            joint, bend, hand = self.position(side+'Arm'), self.position(side+'ForeArm'), self.grip(side)
            shift = chest@V((.6*sign,.2,-.5))+Z*(3.0*max(0,(bend-joint).normalized().z))
            shoulder = joint+shift
            upper, lower = (bend-joint).length*1.08, (hand-bend).length*1.08
            hand = self.beside(side,hand,10.5,9.0)
            elbow = self.bent(shoulder,bend+shift*.5+chest@V((1.5*sign,0,0)),hand,upper,lower)
            out[side] = shoulder, elbow, hand, None
        return out

    def arm(self, side):
        """Under the sleeve a close dark one. From the elbow to the hand it is wound with ivory cloth."""
        shoulder, elbow, hand, haft = self.arms_now[side]
        low, up = (hand-elbow).normalized(), (elbow-shoulder).normalized()
        q, sign = self.frame('Spine2'), -1 if side=='Right' else 1
        path = smooth([shoulder-q@X*(sign*2.4),shoulder,shoulder.lerp(elbow,.35),shoulder.lerp(elbow,.72),elbow-up*1.0,elbow+low*1.2,elbow+low*3.])
        sizes = [keyed([(0,2.9),(.18,3.5),(.42,3.3),(.62,2.9),(.8,2.6),(1,2.5)],i/(len(path)-1))[0] for i in range(len(path))]
        name = side+' under sleeve'
        self.hose(name,side+'Arm',path,sizes,lambda i,j: 'under',18)
        if name not in self.weights:
            self.weights[name] = True
            self.wash(self.parts[name],np.array([[.7*sin(tau*j/18*3+i*.8)+.35*sin(i*1.9) for j in range(18)] for i in range(len(path))]).clip(-1,1).ravel())
        self.parts[side+' under sleeve'].hide_render = not (side=='Right' and self.fields['bare']>.5)
        wrap = Shape()
        dressed = not (side=='Right' and self.fields['bare']>.5)
        start = elbow+low*1.6
        if dressed:
            start = elbow.lerp(hand,.62)
        run = (hand-low*2.4*HAND)-start
        u, v = axes(low,X)
        rings, tones, k = [], [], 7
        for i in range(k*4+1):
            t = i/(k*4)
            c = start+run*t
            r = (1.75 if dressed else keyed([(0,2.75),(.3,2.7),(.75,2.05),(1,1.75)],t)[0])*(1+.075*(1 if i%4 in (1,2) else -.6))
            rings.append([c+low*(.55*sin(a+.6))+(u*cos(a)+v*sin(a))*r for a in (tau*j/20 for j in range(20))])
            tones.append([(-1. if i%4==0 else .15)+.35*sin(a+1.2) for a in (tau*j/20 for j in range(20))])
        wrap.toned(lambda: wrap.loft(rings,lambda i,j: 'ivory'),np.clip(np.array(tones),-1,1))
        self.articulated(side+' wrap',side+'ForeArm',wrap,INNER*.7)
        RaikonCostume.hand(self,side,elbow,hand,haft,low)
        if side+' hand plate' in self.parts:
            self.parts[side+' hand plate'].hide_render = True

    # ---- the bell ----
    def belfry(self, frame, travel, speed, spin, draw):
        """The cord from the fist to the loop, the bell under it, and the short end of the cord that hangs out of the fist."""
        f, held = self.fields, self.held[0]
        side = f['holds'].capitalize()
        fist = self.arms_now['Left'][2].lerp(self.arms_now['Right'][2],ease(f['grip']))
        long, nodes = f['cord'], 5
        limbs = self.capsules_of(travel,2.0)
        pend = bool(self.clip.get('pendulum'))
        frames = self.clip['frames']
        sway = radians(2.2 if f['bound']<.5 else 9)*cos(pi*(frame-min(frames))/max(1,max(frames)-min(frames))-.5)*pend
        reach = long+MOUTH*.6
        guide = [fist+travel+(Y*sin(sway)-Z*cos(sway))*(reach*i/nodes) for i in range(nodes+1)]
        drop = self.solve('Bell',guide,V((0,0,-.1 if pend else -.6)),.34 if pend else .06,.7 if pend else .93,limbs if f['bound']>.5 else (),5.)
        tail_root = fist+travel
        tail = self.solve('Cord end',[tail_root+(-Z+Y*(.12+.5*self.strength*i/4))*(9.*i/4) for i in range(5)],V((0,.02+.2*speed,-.14)),.2,.8,(),1.)
        cloth = None
        if draw or True:
            hang = (drop[-1]-drop[0])
            hang = hang.normalized() if hang.length>.1 else -Z
        angle = radians(f['swing'])
        head_ = radians(f['round'])
        thrown = V((-sin(head_)*cos(angle),-cos(head_)*cos(angle),sin(angle)))
        loose = f['loose']
        way = (hang*loose+thrown*(1-loose))
        way = way.normalized() if way.length>.05 else thrown
        loop = fist+way*long
        if side=='Left' and f['bound']<.5:
            loop.x += (self.position('Hips').x-1.-loop.x)*.7*loose          # it hangs before the breast, not behind the sleeve
        loop.x += (self.position('Hips').x-30.-loop.x)*f['near']
        body = way.copy()
        if f['set']>0:
            stand = V((self.position('Hips').x-6.,-f['set_at'],MOUTH+.4))
            loop = loop.lerp(stand,f['set'])
            body = body.lerp(-Z,f['set']).normalized()
        if f['air']<.5:
            # On the deck it comes to rest and does not sink in.
            low = min((loop+body*x)[2]-sqrt(max(0,1-body.z**2))*r for x,r in ((MOUTH,8.4),(16.,7.2),(5.,5.5)))
            if low<.7:
                loop.z += .7-low
        if draw:
            u, v = axes(body,X)
            turn = Matrix((body,v,u)).transposed()
            if turn.determinant()<0:
                turn = Matrix((body,-v,u)).transposed()
            self.turn_now = turn
            held.at = 'cord'
            held.world = Matrix.LocRotScale(loop/1000,turn.to_quaternion(),self.rig.matrix_world.to_scale())
            self.mouth_now = loop+body*MOUTH
            # The cord. Round the loop and up to the fist.
            count = 14
            normal = V((0,way.z,-way.y))
            line = [fist.lerp(loop-body*.1,i/count)+normal*(f['bow']*4*(i/count)*(1-i/count)) for i in range(count+1)]
            sling = f['bound']>.5
            line = smooth([fist-way*1.0]+line)
            size = 1.05 if sling else .74
            ropes = [(None,'soot' if sling else 'cordage')]
            for name,shown,thick,paint in (('Cord',not sling,.78,'cordage'),('Sling',sling,1.15,'soot')):
                pts, _u, frames_ = np.array([tuple(p) for p in line]), None, []
                self.hose(name,side+'Hand' if False else 'Hips',[V(p) for p in pts],[thick*(1+.12*(i%2)) for i in range(len(pts))],lambda i,j,paint=paint: paint,10)
                if name not in self.weights:
                    self.weights[name] = True
                    self.wash(self.parts[name],np.array([[.95*sin(i*.9+tau*j/10) for j in range(10)] for i in range(len(pts))]).ravel())
                self.parts[name].hide_render = not shown or held.at=='none'
            # The end of the cord out of the fist, with its tassel.
            path = [p-travel for p in tail]
            path[0] = fist.copy()
            end = Shape()
            end.toned(lambda: end.cord(smooth(path),.55,'cordage',n=8),lambda q: np.clip(.8*np.sin(np.arange(len(q))*.9),-1,1))
            on = (path[-1]-path[-2]).normalized()
            end.toned(lambda: end.cord([path[-1]+on*d for d in (-.5,.1,.9,1.4,2.0,6.2,6.6)],[.7,1.15,1.05,.75,1.0,1.55,.8],lambda i,j: 'gold' if i<3 else 'ivory',n=12),lambda q: np.clip(.9*np.sin(np.arange(len(q))*2.2),-1,1))
            self.articulated('Cord end','Hips',end)
            self.parts['Cord end'].hide_render = sling or f['set']>.5
            ob = self.rigid('Bell cloth','Hips',binding,loop,turn)
            ob.hide_render = not sling
        # The loose end of the surplice, from the bell.
        root = loop+body*10.6+travel
        guide = [root+(-Z*(.95-.5*i/6)+Y*(.45+.7*i/6+.9*self.strength)+Y*.35*self.wave(frame,.25,-.7*i)*(.3+self.strength)).normalized()*(24.*i/6) for i in range(7)]
        streamer = self.solve('Bell tail',guide,V((0,.06+.2*speed,-.10)),.14,.84,(),1.2)
        if draw:
            path = [p-travel for p in streamer]
            path = [V((p.x-8.2*min(1,i/1.5+.6),p.y,max(p.z,1.2))) for i,p in enumerate(path)]
            self.ribbon('Bell tail','Hips',path,[1.0,1.4,1.7,2.0,2.2,2.4,2.5],'soot','gold')
            self.parts['Bell tail'].hide_render = f['bound']<.5

    def ribbon(self, name, parent, path, widths, paint, trim):
        """A flat band of cloth on a line of points, seen broad from the side."""
        path = smooth(smooth(path))
        n = len(path)
        wide = [np.interp(i/(n-1),np.linspace(0,1,len(widths)),widths) for i in range(n)]
        rings, tones = [], []
        far = 0.
        for i,p in enumerate(path):
            far += (p-path[i-1]).length if i else 0
            on = (path[min(n-1,i+1)]-path[max(0,i-1)]).normalized()
            across = X.cross(on)
            across = across.normalized() if across.length>.1 else Z
            face_ = X-on*on.x
            face_ = face_.normalized() if face_.length>.1 else X
            w, bend = wide[i], .5*sin(far*.42)
            row = [(-1,0),(-.80,.30),(-.70,.34),(0,.42+.4*bend),(.70,.34),(.80,.30),(1,0),(.80,-.30),(.70,-.34),(0,-.42+.4*bend),(-.70,-.34),(-.80,-.30)]
            rings.append([p+across*(a*w)+face_*b for a,b in row])
            t = .55*sin(far*.42+.6)
            tones.append([0,.1,t,-t,t,.1,0,.1,t,-t,t,.1])
        self.painted(name,parent,np.array([[tuple(p) for p in r] for r in rings]),lambda i,j: trim if j in (0,5,6,11) or i in (n-5,n-4) else paint,np.clip(np.array(tones),-1,1))

    def tails(self, frame, travel, speed, spin, draw):
        """The two ends of the cowl, from its knot at the nape. Under the hood they are not seen."""
        q, at = self.frame('Head'), self.position('Head')
        chest = self.frame('Spine2')
        shown = self.fields['hood']<.5
        for k,(long,side) in enumerate(((36.,-1),(28.,1))):
            root = at+q@(self.skull+V((-1.2+side*.5,8.2,4.1)))+travel
            guide = [root]
            for i in range(6):
                t = (i+.5)/6
                aim = Z*(.62-(2.5-1.9*min(1,self.strength*1.6))*t+.35*self.strength+.16*side)+Y*(1.0-.45*t+1.2*self.strength+.8*speed)+(Z*.8+Y*.2)*(.22+.6*self.strength)*self.wave(frame,.24,-4.2*t+k*1.3)
                guide.append(guide[-1]+aim.normalized()*(long/6))
            path = self.solve(f'Cowl tail {k}',guide,V((0,.05+.25*speed,-.06)),.16,.82,(),1.2)
            if draw:
                path = [p-travel for p in path]
                path = [V((p.x+(3.-2.*k)*min(1,i/2),p.y,max(p.z,1.2))) for i,p in enumerate(path)]
                self.ribbon(f'Cowl tail {k}','Head',path,[.7,1.1,1.35,1.5,1.6,1.7,1.7],'ivory','ivory')
                self.parts[f'Cowl tail {k}'].hide_render = not shown

    def token(self, frame, travel, speed, spin, draw):
        """At the belt, on a cord of its own: the tongue that was torn out of the bell. It is seen once the sleeve is off."""
        q = self.frame('Hips')
        down, lying = self.fall()
        out = q@radial(radians(-58))
        root = self.at(1.35,-58,5.6)+travel
        guide = [root+(down+out*.22+Y*(.15*speed*i/3)).normalized()*(6.*i/3) for i in range(4)]
        path = self.solve('Tongue',guide,V((0,.03+.2*speed,-.12)),.2,.8,self.capsules_of(travel,2.6),1.0)
        if not draw:
            return
        path = [p-travel for p in path]
        cord = Shape()
        cord.toned(lambda: cord.cord(smooth(path),.42,'cordage',n=7),.1)
        cord.toned(lambda: cord.cord([self.at(1.5,d,3.9) for d in range(0,360,8)],.95,'cordage',n=9,loop=True),lambda q: np.clip(.8*np.sin(np.arange(len(q))*.8),-1,1))
        self.articulated('Belt cord','Hips',cord)
        on = (path[-1]-path[-3]).normalized()
        # Where there is no room to hang it lies on the deck.
        end = path[-1].copy()
        end.z = max(end.z,1.6)
        least = max(-1.,min(.9,(2.3-end.z)/9))
        if on.z<least:
            level = V((on.x,on.y,0)) if hypot(on.x,on.y)>.05 else Y
            on = level.normalized()*sqrt(1-least*least)+Z*least
        u, v = axes(on,X)
        iron = self.fields['iron']
        root = end+on*.4
        if iron=='hand':
            # Gripped by its stalk, the ball beyond the fist and in line with the forearm.
            elbow, fist = self.arms_now['Left'][1:3]
            on = (fist-elbow).normalized()
            u, v = axes(on,X)
            root = fist-on*2.6
        way = Matrix((u,on.cross(u),-on)).transposed()
        self.rigid('Tongue','Hips',tongue,root,way if way.determinant()>0 else Matrix((u,-on.cross(u),-on)).transposed())
        self.parts['Belt cord'].hide_render = self.fields['bare']<.5
        self.parts['Tongue'].hide_render = self.fields['bare']<.5 or iron=='bell'

    # ---- legs ----
    def leg(self, side):
        """Dark hose to the knee, and from there to the sandal ivory cloth wound round the shin."""
        top, knee, ankle = self.legs_now[side]
        size, hip = self.who['limbs']['thigh'], self.position('Hips')
        knee = V((knee.x,knee.y,max(knee.z,size+.7)))         # one who kneels does so on the deck and not in it
        on, down = (ankle-knee).normalized(), (knee-top).normalized()
        path = smooth([hip.lerp(top,.6),top.lerp(knee,.25),top.lerp(knee,.6),knee-down*1.2,knee+on*1.6,knee.lerp(ankle,.24)])
        n = len(path)
        radii = [size*keyed([(0,.95),(.3,1.18),(.55,1.22),(.75,1.10),(.9,.96),(1,.72)],i/(n-1))[0] for i in range(n)]
        self.hose(side+' hose',side+'UpLeg',path,radii,lambda i,j: 'under',22)
        name = side+' hose'
        if name not in self.weights:
            self.weights[name] = True
            self.wash(self.parts[name],np.array([[.8*sin(tau*j/22*4+i*.7) for j in range(22)] for i in range(n)]).ravel())
        wrap = Shape()
        shin = self.who['limbs']['shin']
        a_, b_ = knee.lerp(ankle,.16), ankle-on*.2
        u, v = axes(on,X)
        rings, tones, k = [], [], 8
        for i in range(k*4+1):
            t = i/(k*4)
            r = shin*keyed([(0,.84),(.22,1.0),(.45,.92),(.8,.66),(1,.62)],t)[0]*(1+.05*(1 if i%4 in (1,2) else -.7))
            lean = .75 if (i//4)%2 else -.75
            rings.append([a_.lerp(b_,t)+on*(lean*sin(a+.5))+(u*cos(a)+v*sin(a))*r for a in (tau*j/22 for j in range(22))])
            tones.append([(-1. if i%4==0 else .1)+.4*sin(a+1.) for a in (tau*j/22 for j in range(22))])
        wrap.toned(lambda: wrap.loft(rings,lambda i,j: 'ivory'),np.clip(np.array(tones),-1,1))
        for d in (0.,.9):
            wrap.toned(lambda: wrap.cord([a_+on*(1.+d)+(u*cos(tau*j/20)+v*sin(tau*j/20))*(shin*.98) for j in range(20)],.36,'cordage',n=6,loop=True),.1)
        self.articulated(side+' shin wrap',side+'Leg',wrap,INNER*.7)

    def anchors(self):
        q, root = self.frame('Head'), self.position('Head')
        near = -1 if (q@X).x>=0 else 1
        arms = {name+side[0]:self.arms_now[side][k]/1000 for side in SIDES for name,k in (('elbow',1),('hand',2))}
        return dict(eyes=(root+q@(self.skull+on_face(3.6,6.1,near,.3)))/1000, guard=(self.held[0].world.translation).copy(), scabbard=self.mouth_now/1000, **arms)
