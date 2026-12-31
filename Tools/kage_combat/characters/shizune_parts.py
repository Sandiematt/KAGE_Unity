"""Shizune's models and costume: grey hair drawn back into one plain knot with a pin through it, a coat that falls in one line from her shoulders to the deck and trails behind
her, wide sleeves, a dark kosode and hakama under it, and a naginata. Needs Blender. Millimetres, upright: +X her left, -Y ahead, +Z up.

More clip fields than moves.py has, read here:
  open     how far her coat is undone, 0 to 1. 0 (the default in The Lesson): held shut at the breast by its cord. 1 (the default of every clip whose stance is 'exam'):
           thrown open, both fronts swept back so that the lining shows. One value, or one per exposure, eased between them
  slide    mm the naginata has run forward through her right hand
  hands    'both' (the default: the left hand takes the haft wherever it can reach it) or 'right'
  left     what her empty left hand does: 'fist', 'loose' (the default), 'open' (a palm) or 'back' (laid on the small of her back). right is the same for the other hand
  carry    'hand', or 'none' for a naginata that has left her hands
  spin     degrees the naginata is turned about its own length: 180 has the edge up
  air      1 while she is in the air: neither the naginata nor the coat is stopped by the deck
  wind     how hard it blows from ahead of her (raikon_parts.py)
  dies     from this source frame on her eyes are dark. wake: up to this one

How it is made. The coat is one sheet: its upper half lies on her trunk, its lower half hangs in simulated cords from the waist. Its drawing (shizune_coat.png, from
shizune_cloth.py) is laid on it, so hem, seams and ginkgo leaves are one flat pattern that folds with the cloth. Every paint has four flat tones with hard edges between them
(cel): what the light does and what the model says of itself (toned) choose the tone.
"""
from math import atan2, cos, exp, hypot, pi, radians, sin, sqrt, tau
from pathlib import Path
import bpy
import numpy as np
from mathutils import Matrix, Vector as V
from costume import X, Y, Z, smooth, srgb
from parts import Solid, radial
from wardrobe import SIDES, ArmorCostume, axes
from characters.kasane_parts import KasaneCostume
from characters.kuroe_parts import keyed, leaf
from characters.raikon_parts import RaikonCostume, Shape, catmull, eased_over, exits, noise, shove
from characters.shizune import BLADE, BUTT, PAINT, TIP, TONES

INNER, OUTER = .32, .92         # her ink: thin lines inside her, one strong contour round the whole of her
ROOM = 9.                       # mm of depth the folds of the coat share where they lie over her
COAT, EDGE = 1.55, (62,35,18)    # the line round her coat: umber, and stronger, because the sky behind it is gold too
HAND = .92                      # her hands against Raikon's
NUMBERS = dict(open=0., slide=0., roll=0., air=0.)
WORDS = dict(hands='both', left='loose', right='fist')


# ---- her head ------------------------------------------------------------------------------------------------------
# How far each height of her face stands out ahead of the middle of her head, mm. The chin is 0. A high brow, a straight fine nose, closed lips.
PROFILE = [(0,3.6),(.2,4.35),(.5,4.85),(.9,5.0),(1.3,4.86),(1.62,4.62),(1.9,4.86),(2.2,5.3),(2.45,5.28),(2.62,5.02),(2.82,5.3),(3.08,5.36),(3.35,5.12),(3.7,5.12),(3.95,5.5),(4.2,6.3),(4.45,6.62),
           (4.75,6.5),(5.5,5.96),(6.2,5.5),(6.6,5.36),(7.1,5.5),(7.8,5.62),(8.8,5.45),(10.2,4.85),(11.6,3.7),(12.8,1.8)]
CHEEK = [(0,2.3,1.6,2.2),(.3,3.0,2.2,1.8),(.8,3.55,2.7,.9),(1.4,3.85,3.0,-.2),(2.2,4.1,3.35,-1.4),(3.0,4.35,3.65,-2.3),(3.8,4.55,3.95,-3.5),(4.6,4.75,4.15,-5.0),(5.4,4.85,4.3,-5.8),(6.8,4.9,4.5,-6.3),
         (7.8,5.0,4.6,-6.4),(9.9,4.75,4.45,-6.0),(11.6,3.5,3.5,-4.8),(12.8,1.7,1.8,-2.6)]
RIDGE = [(0,.62),(1.25,.52),(2.0,.40),(3.3,.34),(3.8,.22),(4.2,.17),(5.6,.14),(6.3,.24),(7.0,.6),(7.8,.8),(12.8,.8)]
ANGLES = [0,.05,.10,.15,.20,.26,.33,.41,.5,.6,.72,.85,1.,1.15,1.3,1.45,1.6,1.75,1.9,2.1,2.3,2.5,2.72,2.93,pi]
ANGLES = ANGLES+[-a for a in ANGLES[-2:0:-1]]
# As it is seen from the side: (mm ahead of the middle of her head, mm over the chin). A long calm eye under a level lid.
EYE = [(1.75,6.82),(2.7,7.06),(3.7,6.98),(4.55,6.56),(4.98,6.02),(4.35,5.92),(3.4,6.02),(2.5,6.36)]


def skin(a, z, lift=0):
    """A point of her face, a radians round from the nose and z mm over the chin."""
    w, front, back = keyed([(r[0],r[1],r[2],r[3]) for r in CHEEK],z)
    middle, deep = (front+back)/2, (front-back)/2
    out = (keyed(PROFILE,z)[0]-front)*exp(-(a/keyed(RIDGE,z)[0])**2)
    return V(((w+lift)*sin(a), -(middle+(deep+lift)*cos(a)+out), z))


def on_face(ahead, z, side, lift=0.):
    """The point of her face that is so far ahead and so high as one sees it from that side."""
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
        # The bone of the cheek, the ridge of the nose, the lower lip, the jaw. The rest stays black.
        return np.clip(-.45+spot(.62,4.7,.34,.75,1.0)+spot(.05,5.0,.08,1.3,.9)+spot(.1,2.25,.16,.22,.8)+spot(1.25,2.2,.22,1.0,.62)+spot(.35,8.6,.3,1.0,.5),-1,1)
    model.toned(lambda: model.loft([[skin(a,z) for a in ANGLES] for z in levels],lambda i,j: 'face'),light)
    # An ear, close to the head.
    for side in (-1,1):
        at = skin(1.72*side,5.4,.05)
        rows = [(-.5,.9,1.5),(.35,1.05,1.75),(.62,.8,1.45),(.45,.42,.95)]
        model.toned(lambda: model.profile(at,Y,Z,[(h*side,a,b) for h,a,b in rows],['face','face','face'],n=14),lambda q: np.clip(.5-1.0*np.abs(q[:,2]-5.6)/1.6,-1,1))
    eyes = Solid()
    for side in (-1,1):
        start, middle = len(eyes.vertices), [sum(v)/len(EYE) for v in zip(*EYE)]
        eyes.vertices += [on_face(a,z,side,.16) for a,z in EYE+[middle]]
        for i in range(len(EYE)):
            eyes.faces.append((start+i,start+(i+1)%len(EYE),start+len(EYE)))
            eyes.colors.append('white')
    return model, eyes


CROWN = V((0,.7,7.0))           # the middle of her skull
SIZE = V((5.55,6.55,6.35))      # half its breadth, depth and height with the hair on it
KNOT = V((0,8.3,9.6))           # where her hair is drawn together


def on_skull(way, lift=0.):
    """The point of her hair that lies that way from the middle of her skull."""
    r = 1/sqrt((way.x/SIZE.x)**2+(way.y/SIZE.y)**2+(way.z/SIZE.z)**2)
    return CROWN+way*(r+lift)


def hairline(a):
    """How high her hair begins, a radians round from ahead."""
    return keyed([(0,10.25),(.35,10.0),(.62,9.3),(.92,8.2),(1.2,7.2),(1.45,6.9),(1.72,6.7),(1.95,4.6),(2.25,2.3),(2.7,1.3),(pi,1.0)],abs(a))[0]


def strands(a):
    """How a comb leaves hair, a radians round: locks of uneven breadth, each with a light and a dark side."""
    return .62*np.sin(17*a+1.1*np.sin(3*a+.6))+.38*np.sin(29*a+.9*np.sin(5*a+2.))


def hair():
    """Iron grey, combed back hard from the brow, the temples and the nape, every strand to the one knot."""
    model = Shape()
    n, rows = 240, 26
    goal = (KNOT-CROWN).normalized()
    starts = []
    for j in range(n):
        a = (tau*j/n+pi)%tau-pi
        starts.append((skin(a,hairline(a),.05)-CROWN,a))
    rings, tones = [], []
    for i in range(rows+2):
        t = max(0,min(1,(i-1)/rows))
        ring, tone = [], []
        for p,a in starts:
            way, far = p.normalized(), p.length
            here = way.slerp(goal,t*.955)
            comb = float(strands(a))
            # Swept up off the brow with some body, close at the temples and the nape.
            body = .55+1.25*sin(pi*min(1,t*1.15))**.8*max(0,cos(a))**.6
            r = (on_skull(here)-CROWN).length+body
            s = min(1,t*4.5)
            r = far+(r-far)*s*(2-s)
            ring.append(CROWN+here*(r+.22*comb*min(1,t*4)-(.6 if i==0 else 0)))
            # One long light over the crown, broken by the strands; dark where they are gathered and at the roots.
            shine = 1.15*exp(-((t-.40-.05*comb)/.12)**2)
            # Between two locks a thin dark line; on the raised side of some of them a light one.
            line = -1.25*max(0,-comb-.42)/.58-(.85 if .30<comb<.36 and t>.12 else 0)
            tone.append(line+.80*shine*(comb>-.35)-.35*min(1,max(0,t-.70)*5)-(.45 if t<.05 else 0)+.08)
        rings.append(ring)
        tones.append(tone)
    model.toned(lambda: model.loft(rings,lambda i,j: 'hair'),np.clip(np.array(tones),-1,1))
    return model


def bun():
    """The knot: one rope of hair wound round itself, bound with an umber cord, and a plain pin of dark wood with an ivory end through it."""
    model = Shape()
    out = (KNOT-CROWN).normalized()
    out = V((0,out.y,out.z*.75)).normalized()
    side, up = X, out.cross(X)
    up = up if up.z>0 else -up
    base = on_skull((KNOT-CROWN).normalized(),-.2)
    # The cord where the hair is gathered.
    model.toned(lambda: model.profile(base+out*.5,side,up,[(-.9,2.6,2.5),(-.2,2.75,2.65),(.5,2.7,2.6),(1.0,2.2,2.1)] if side.cross(up).dot(out)>0 else [(.9,2.6,2.5),(.2,2.75,2.65),(-.5,2.7,2.6),(-1.0,2.2,2.1)],['umber']*3,n=20),.15)
    # The coil itself, round and close, wound about the axis that runs through her ears: from the side one sees the turn of it.
    centre = base+out*2.9+up*.15
    rows, count = 30, 72
    rings, tones = [], []
    for i in range(rows+1):
        b = pi*i/rows
        ring, tone = [], []
        for j in range(count):
            a = tau*j/count
            r = sin(b)
            turn = a+1.35*r*2.2           # the strands go round and in
            twist = sin(3*turn)
            swell = 1+.075*twist*min(1,r*1.6)
            ring.append(centre+X*(2.75*cos(b))+(out*cos(a)*3.15+up*sin(a)*3.55)*(r*swell))
            fine = sin(13*turn+.8*sin(5*a))
            tone.append(.30*twist+(-1.0 if twist<-.80 else 0)+(-.7 if fine<-.86 else 0)+.55*max(0,sin(a)*.8+.15)*(r>.35)-.10)
        rings.append(ring)
        tones.append(tone)
    model.toned(lambda: model.loft(rings,lambda i,j: 'hair'),np.clip(np.array(tones),-1,1))
    # The pin goes through from above, behind, to below, ahead.
    way = (up*.80-side*.42-out*.10).normalized()
    pin = [centre+out*.2-way*6.8,centre+out*.2+way*6.6]
    model.toned(lambda: model.cord([pin[0].lerp(pin[1],i/6) for i in range(7)],[.12,.34,.40,.42,.44,.46,.46],'lacquer',n=8),.25)
    model.toned(lambda: model.cord([pin[1]+way*d for d in (-.2,.2,1.0,1.6,1.8)],[.42,.60,.66,.50,.18],'ivory',n=10),.3)
    return model


def brow():
    """A thin level brow, and the lash that shuts the eye above."""
    model = Shape()
    for side in (-1,1):
        path = [on_face(a,z,side,.16) for a,z in ((1.7,8.15),(2.7,8.45),(3.8,8.30),(4.75,7.78))]
        model.toned(lambda: model.cord(smooth(path),[.05,.17,.24,.26,.24,.18,.06],'hair',n=6),.2)
    return model


def tabi():
    """A dark split-toed tabi on a thin straw sole. The origin is her ankle."""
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
    shoe.toned(lambda: shoe.loft([ring(-5.5,2.9,8.8,3.3),ring(-5.3,3.0,9.0,3.4),ring(-4.7,3.0,9.0,3.4),ring(-4.5,2.8,8.7,3.2)],lambda i,j: 'wood'),-.1)
    shoe.toned(lambda: shoe.loft([ring(-4.6,2.75,8.4,3.0),ring(-3.7,2.8,8.3,3.1),ring(-2.6,2.6,6.8,3.0),ring(-1.3,2.4,4.6,2.8),ring(.4,2.25,2.9,2.6),ring(2.4,2.2,2.5,2.4),ring(3.4,2.0,2.2,2.2)],lambda i,j: 'glove'),
               lambda q: np.clip(.2*(q[:,2]+3)-.1,-1,1))
    # The thong.
    for side in (-1,1):
        shoe.toned(lambda: shoe.cord(smooth([V((.2*side,-6.9,-2.7)),V((1.5*side,-5.0,-1.9)),V((2.75*side,-2.2,-3.6))]),.42,'umber',n=7),.3)
    return shoe


# ---- the naginata --------------------------------------------------------------------------------------------------
def curve(x):
    """How far the blade has bent back at x."""
    t = max(0,(x-BLADE)/(TIP-BLADE))
    return 6.4*t**2.0


def naginata():
    """A haft of dark lacquer bound where she holds it, gold where the blade is let in, an ivory foot, and a long blade that bends back. Along +X, the edge below."""
    arm = Shape()
    n = 12
    def haft(q):
        a = np.arctan2(q[:,2],q[:,1])
        return np.clip(.75*np.sin(a-.2)-.05,-1,1)
    x = [BUTT+3.2,-20,-6,8,24,36,BLADE-1.6]
    arm.toned(lambda: arm.cord([V((v,0,0)) for v in x],[.86,.88,.90,.90,.90,.92,.98],'lacquer',n=n),haft)
    # Bound with cord over the length her hands use, in bands.
    for x0,x1 in ((-19,-9.5),(9.5,29)):
        count = round((x1-x0)/.8)
        path, wide, tones = [], [], []
        for i in range(count*2+1):
            path.append(V((x0+(x1-x0)*i/(count*2),0,0)))
            wide.append(1.0 if i%2 else 1.06)
        arm.drawn(.0,lambda: arm.toned(lambda: arm.cord(path,wide,'umber',n=n),lambda q: np.clip(haft(q)+.1,-1,1)))
    def ring(at, wide, long, paint='gold'):
        arm.toned(lambda: arm.cord([V((at+d*long,0,0)) for d in (-.5,-.42,0,.42,.5)],[wide*.86,wide,wide*1.04,wide,wide*.86],paint,n=16),haft)
    for at in (-19.6,30):
        ring(at,1.28,1.2)
    # The foot.
    arm.toned(lambda: arm.cord([V((v,0,0)) for v in (BUTT,BUTT+.5,BUTT+2.4,BUTT+3.6,BUTT+4.4)],[.3,.9,1.4,1.25,1.0],'ivory',n=14),haft)
    ring(BUTT+4.7,1.3,.9)
    # The collar: a long gold sleeve, a small round guard, and the habaki.
    arm.toned(lambda: arm.cord([V((v,0,0)) for v in (BLADE-9,BLADE-8.6,BLADE-2.4,BLADE-1.4)],[1.05,1.28,1.34,1.1],'gold',n=14),haft)
    for at in (BLADE-7.4,BLADE-5.2,BLADE-3.4):
        arm.drawn(.4,lambda: ring(at,1.42,.6,'lacquer'))
    arm.toned(lambda: arm.profile(V((BLADE-.9,0,0)),Y,Z,[(-.4,2.1,2.6),(-.28,2.35,2.9),(.28,2.35,2.9),(.4,2.1,2.6)],['gold']*3,n=22),haft)
    # The blade: (how far along, over the middle line, under it).
    form = [(0,1.20,1.30),(.10,1.02,1.36),(.35,.95,1.42),(.60,1.02,1.62),(.76,1.08,1.88),(.87,.86,1.86),(.95,.42,1.20),(1.0,.03,.06)]
    rings, tones = [], []
    m = 34
    for i in range(m):
        t = (i/(m-1))**.92
        over, under = keyed(form,t)
        at = BLADE+(TIP-BLADE)*t
        mid, slope = curve(at), 6.4*2.0*t/(TIP-BLADE)
        up = V((-slope,0,1)).normalized()
        c = V((at,0,mid))
        thick = .62*min(1,(1-t)*6+.15)
        put = lambda h,w: c+up*h+Y*(thick*w)
        rings.append([put(-under,0),put(-under*.55,.55),put(over*.18,1),put(over*.62,.8),put(over,.35),put(over,-.35),put(over*.62,-.8),put(over*.18,-1),put(-under*.55,-.55)])
    paints = ['hone','steel','steel','spine','spine','spine','steel','steel','hone']
    lights = [.6,.2,-.15,.1,.3,.1,-.15,.2,.6]
    arm.toned(lambda: arm.loft(rings,lambda i,j: paints[j] if i>1 else 'gold'),np.array([lights]*m))
    # The hollow ground into it.
    for way in (-1,1):
        path = []
        for i in range(12):
            t = .10+.50*i/11
            at = BLADE+(TIP-BLADE)*t
            path.append(V((at,way*.60,curve(at)+.45)))
        arm.drawn(0,lambda: arm.toned(lambda: arm.cord(path,[.05]+[.17]*10+[.05],'spine',n=6),-.9))
    return arm


# ---- the coat ------------------------------------------------------------------------------------------------------
CORDS, LINKS = 25, 8            # its simulated half
COLUMNS, UPPER, LOWER = 145, 14, 34     # its drawn mesh: round, down her trunk, below the waist
WAIST = .34                     # how far down the pattern her waist is
RISES = [5.62,5.35,5.0,4.6,4.2,3.8,3.4,3.0,2.6,2.2,1.9,1.6,1.3,1.05]     # the sections of her trunk its rows lie on
FRONT = [(1.0,8.,46.),(2.0,9.,50.),(3.0,13.,52.),(4.0,24.,52.),(4.8,38.,56.),(5.7,56.,64.)]        # its front edge at a height: degrees from ahead, shut and thrown open


class Screen:
    """How near and how far a cloud of points lies in each place of the picture. The camera looks along X and the picture is flat, so what covers what may be settled by moving a thing along X:
    nobody sees it move, only that nothing cuts through anything."""
    CELL = 1.3

    def __init__(self, points):
        p = np.asarray(points,float).reshape(-1,3)
        self.base = p[:,1:].min(0)-2*self.CELL
        shape = tuple(np.ceil((p[:,1:].max(0)-self.base)/self.CELL).astype(int)+3)
        at = tuple(((p[:,1:]-self.base)/self.CELL).round().astype(int).T)
        self.near, self.far = np.full(shape,1e6), np.full(shape,-1e6)
        np.minimum.at(self.near,at,p[:,0])
        np.maximum.at(self.far,at,p[:,0])
        for name,pick in (('near',np.minimum),('far',np.maximum)):
            a = getattr(self,name)
            wide = a.copy()
            for dy in (-1,0,1):
                for dz in (-1,0,1):
                    wide[1:-1,1:-1] = pick(wide[1:-1,1:-1],a[1+dy:a.shape[0]-1+dy,1+dz:a.shape[1]-1+dz])
            setattr(self,name,wide)

    def slope(self, side, reach=16):
        """The near (or far) side of the cloud as a hill with even slopes that run out past its rim, so that what is laid over it comes to it without a step."""
        a = self.near.copy() if side<0 else -self.far
        a = np.pad(a,reach,constant_values=1e6)
        for _ in range(reach):
            for axis in (0,1):
                for way in (1,-1):
                    a = np.minimum(a,np.roll(a,way,axis)+1.1*self.CELL)
        for _ in range(3):
            m = np.pad(a,1,'edge')
            a = np.where(a<1e5,np.minimum(a,(m[1:-1,1:-1]*2+m[2:,1:-1]+m[:-2,1:-1]+m[1:-1,2:]+m[1:-1,:-2])/6),a)
        return a, self.base-reach*self.CELL

    def laid(self, points, side, gap=.7):
        """x of points that are to lie on this side of the cloud (-1: toward the camera). It depends on the place in the picture and on the depth alone, and what lay deeper still lies deeper."""
        (hill, base), p = self.slope(side), points.reshape(-1,3)
        at = np.clip((p[:,1:]-base)/self.CELL,0,np.array(hill.shape)-1.001)
        low = at.astype(int)
        t = at-low
        read = lambda dy,dz: np.minimum(hill[low[:,0]+dy,low[:,1]+dz],1e4)
        limit = (read(0,0)*(1-t[:,0])+read(1,0)*t[:,0])*(1-t[:,1])+(read(0,1)*(1-t[:,0])+read(1,1)*t[:,0])*t[:,1]-gap-ROOM
        x = -side*p[:,0]
        deep = np.maximum(0,x-limit)
        return (-side*np.where(deep>0,limit+ROOM*deep/(deep+ROOM),x)).reshape(points.shape[:-1])

    def need(self, points, front, gap=.8):
        """How far each point has to go toward the camera to lie in front of the cloud (front), or away from it to lie behind. 0 where it does, or where there is nothing."""
        shape = points.shape[:-1]
        p = points.reshape(-1,3)
        at = ((p[:,1:]-self.base)/self.CELL).round().astype(int)
        inside = ((at>=0)&(at<np.array(self.near.shape))).all(1)
        out = np.zeros(len(p))
        y, z = at[inside].T
        x = p[inside,0]
        there = self.near[y,z]<1e5
        out[inside] = np.where(there,np.maximum(0,x-(self.near[y,z]-gap) if front else self.far[y,z]+gap-x),0)
        return out.reshape(shape)


class ShizuneCostume(KasaneCostume):
    legs, shins = 1.15, 1.08        # long legs: she stands tall

    def __init__(self, rig, body, emission, who):
        self.outer, self.hand_axes, self.fields = {}, {}, None
        ArmorCostume.__init__(self,rig,body,emission,who)
        self.dye = dict(red='glove',plate='glove',rose='glovelit',knuckle='glovelit')      # what Raikon's hand is painted with
        for name,index in self.paint.items():
            if name in TONES:
                self.cel(self.materials[index],PAINT[name],*TONES[name])
        self.printed(self.materials[self.paint['coat']],'shizune_coat.png','shizune_sleeve.png')
        self.edge_line = self.materials[-1].copy()
        next(n for n in self.edge_line.node_tree.nodes if n.type=='EMISSION').inputs[0].default_value = (*srgb(EDGE),1)
        for name,model in (('Mask',face()[0]),('Right boot',tabi()),('Left boot',tabi())):
            ob = self.parts[name]
            ob.data.polygons.foreach_set('use_smooth',[True]*len(ob.data.polygons))
            ob.data.set_sharp_from_angle(angle=radians(42))
            ob.modifiers['Ink contour'].thickness = -INNER*self.ink
            self.wash(ob,model.tones)
            self.share(ob,model.ink)
        self.models, self.casts, self.caught = {}, {}, None
        self.weights, self.sheets, self.steel, self.scabbard_way, self.corners = {}, {}, None, None, None
        self.line = np.array([(x,0,z+curve(x)) for x in np.linspace(BUTT,TIP,44) for z in ((-1.2,1.2) if x<BLADE else (-2.2,1.4))])

    # ---- paint ----
    @staticmethod
    def cel(material, paint, deep, shade, light, says=None):
        """Four flat tones with a hard edge between them, chosen by the light and by what the model says of itself. says: a picture in place of the paint."""
        tree = material.node_tree
        nodes, link = tree.nodes, tree.links.new
        ends = next(n for n in nodes if n.type=='EMISSION')
        for wire in list(ends.inputs[0].links):
            tree.links.remove(wire)
        own = nodes.new('ShaderNodeAttribute')
        own.attribute_name = 'tone'
        diffuse, lit = nodes.new('ShaderNodeBsdfDiffuse'), nodes.new('ShaderNodeShaderToRGB')
        diffuse.inputs[0].default_value = (1,1,1,1)
        link(diffuse.outputs[0],lit.inputs[0])
        def sum_(op, a, b):
            n = nodes.new('ShaderNodeMath')
            n.operation = op
            for i,v in enumerate((a,b)):
                if isinstance(v,float):
                    n.inputs[i].default_value = v
                else:
                    link(v,n.inputs[i])
            return n.outputs[0]
        value = sum_('ADD',sum_('ADD',sum_('MULTIPLY',own.outputs['Fac'],.46),.52),sum_('MULTIPLY',sum_('SUBTRACT',lit.outputs[0],.62),.34))
        ramp = nodes.new('ShaderNodeValToRGB')
        link(value,ramp.inputs[0])
        marks = ramp.color_ramp.elements
        marks[0].position, marks[0].color = .215, (*srgb(deep),1)
        marks[1].position, marks[1].color = .775, (*srgb(light),1)
        for at,c in ((.235,shade),(.415,shade),(.435,paint),(.755,paint)):
            marks.new(at).color = (*srgb(c),1)
        out = ramp.outputs[0]
        if says:
            blend = nodes.new('ShaderNodeVectorMath')
            blend.operation = 'MULTIPLY'
            link(out,blend.inputs[0])
            link(says(tree),blend.inputs[1])
            out = blend.outputs[0]
        link(out,ends.inputs[0])

    def printed(self, material, *names):
        """The cloth of her coat: its drawing, multiplied by a tone. The attribute 'place' is where on the drawing a point lies, its z which of the drawings."""
        def picture(tree):
            nodes, link = tree.nodes, tree.links.new
            place = nodes.new('ShaderNodeAttribute')
            place.attribute_name = 'place'
            parts = nodes.new('ShaderNodeSeparateXYZ')
            link(place.outputs['Vector'],parts.inputs[0])
            pictures = []
            for name in names:
                n = nodes.new('ShaderNodeTexImage')
                n.image = bpy.data.images.load(str(Path(__file__).with_name(name)))
                n.interpolation, n.extension = 'Cubic', 'EXTEND'
                link(place.outputs['Vector'],n.inputs[0])
                pictures.append(n.outputs[0])
            mix = nodes.new('ShaderNodeMix')
            mix.data_type = 'RGBA'
            sockets = [i for i in mix.inputs if i.enabled]
            link(parts.outputs[2],sockets[0])
            for wire,at in zip(pictures,sockets[1:]):
                link(wire,at)
            return next(o for o in mix.outputs if o.enabled)
        self.cel(material,(255,255,255),(166,134,112),(214,188,156),(255,255,255),picture)

    # ---- meshes ----
    def mesh(self, name, parent, vertices, faces, colors, line):
        """With the paints it uses and the ink alone, as Kasane's."""
        new = name not in self.parts
        ob = RaikonCostume.mesh(self,name,parent,vertices,faces,colors,line)
        if new:
            data = ob.data
            slots = np.empty(len(data.polygons),int)
            data.polygons.foreach_get('material_index',slots)
            used = sorted(set(slots.tolist()))
            data.materials.clear()
            for i in used:
                data.materials.append(self.materials[i])
            data.materials.append(self.edge_line if self.of_coat(name) else self.materials[-1])
            data.polygons.foreach_set('material_index',np.array([used.index(i) for i in slots.tolist()]))
            data.update()
            if line and 'boot' not in name:
                ob.modifiers['Ink contour'].show_viewport = False
        return ob

    @staticmethod
    def of_coat(name):
        return name in ('Coat','Lapel') or name.endswith('coat sleeve')

    def contour(self, name, away):
        new = name+' contour' not in self.outer
        super().contour(name,away)
        if new and self.of_coat(name):
            self.outer[name+' contour'].modifiers['Ink contour'].thickness = -COAT*self.ink

    def articulated(self, name, parent, solid, line=INNER):
        points = np.array([tuple(v) for v in solid.vertices])
        if name.endswith((' grip',' fist',' palm',' loose',' hand plate')):
            c = np.array(tuple(self.arms_now[name.split()[0]][2]))
            points = c+(points-c)*HAND
        return self.lay(name,parent,points,solid,line)

    def rigid(self, name, parent, make, origin, turn, line=INNER):
        new = name not in self.parts
        made = []
        def once():
            made.append(make())
            return made[0]
        ob = super().rigid(name,parent,once,origin,turn,line)
        if new:
            self.wash(ob,getattr(made[0],'tones',None))
        ob.hide_render = False
        return ob

    def painted(self, name, parent, rings, paint, wash, places=None, line=INNER, loop=False):
        """A skin over rings of points, an array (rings, points, 3). wash: how light it is. places: where each point lies on the drawing of the coat."""
        rings = np.asarray(rings,float)
        new = name not in self.models
        if new:
            model = self.models[name] = Shape()
            model.toned(lambda: model.loft([[V(p) for p in ring] for ring in rings],paint if callable(paint) else lambda i,j: paint,loop),wash)
        ob = self.lay(name,parent,self.on_deck(rings.reshape(-1,3).copy(),.6),self.models[name],line)
        if new and places is not None:
            ob.data.attributes.new('place','FLOAT_VECTOR','POINT').data.foreach_set('vector',np.asarray(places,np.float32).ravel())
        if not new and callable(wash) is False and name in ('Coat',):
            self.wash(ob,np.asarray(wash).ravel())
        ob.hide_render = False
        return ob

    def on_deck(self, points, low=.7):
        """Loose cloth lies on the deck and not in it. In a leap there is none under her: the game carries the drawing up."""
        return points if self.fields and self.fields['air']>.5 else RaikonCostume.on_deck(points,low)

    # ---- fields ----
    def asked(self, clip, frame):
        exam = clip.get('stance')=='exam'
        found = {name:float(self.read(clip,name,1. if name=='open' and exam else default,frame)) for name,default in NUMBERS.items()}
        found['roll'] = float(self.read(clip,'spin',0.,frame))/180
        found.update({name:self.read(clip,name,default,frame) for name,default in WORDS.items()})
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

    # ---- a drawing ----
    def step(self, frame, travel, cuffs, draw):
        hip = self.position('Hips')
        speed, spin = self.advance(hip+travel,self.frame('Hips')@X)
        self.now = frame
        self.settle_fields(frame)
        self.strength = self.blow(frame)
        self.stack = self.sections()
        self.legs_now = {side:[self.position(side+n) for n in ('UpLeg','Leg','Foot')] for side in SIDES}
        self.cloth_legs = {side:self.trousers(side) for side in SIDES} if draw else {}
        self.coat(frame,travel,speed,spin,draw)
        self.arms_now = self.reach_arms(frame)
        for side in SIDES:
            self.sleeve(side,frame,travel,speed,spin,draw)
        self.tags(frame,travel,speed,spin,draw)
        if not draw:
            return
        self.trunk()
        for side in SIDES:
            self.leg(side)
            self.arm(side)
        at, q = self.position('Head'), self.frame('Head')
        for name,make in (('Hair',hair),('Knot',bun),('Brow',brow)):
            self.rigid(name,'Head',make,at+q@self.skull,q.to_matrix(),INNER if name!='Brow' else 0)
        for name,bone in (('Mask','Head'),('Right boot','RightFoot'),('Left boot','LeftFoot')):
            self.contour(name,self.frame(bone).inverted()@X)
        for key,ob in self.outer.items():
            ob.hide_render = self.parts[key[:-8]].hide_render
        held, ob = self.held[0], self.parts['Held weapon']
        hull = ob.modifiers['Ink contour']
        if not hull.vertex_group:
            self.share(ob,held.solid.ink)
            self.wash(ob,held.solid.tones)
            ob.data.polygons.foreach_set('use_smooth',[True]*len(ob.data.polygons))
            ob.data.set_sharp_from_angle(angle=radians(30))
        hull.thickness = -.40*self.ink
        self.contour('Held weapon',self.turn_now.transposed()@X)
        self.outer['Held weapon contour'].hide_render = ob.hide_render = held.at=='none'
        self.eyes.hide_render = not self.clip.get('wake',-1e9)<=frame<self.clip.get('dies',1e9)
        self.eye_facing = (q@Y).x>-.3
        near = -1 if (q@X).x>=0 else 1
        self.eye = (at+q@(self.skull+on_face(3.6,6.5,near)))*.001

    # ---- trunk ----
    def sections(self):
        hips, low, mid, high = (self.frame(n) for n in ('Hips','Spine','Spine1','Spine2'))
        a, b, c, d, neck = (self.position(n) for n in ('Hips','Spine','Spine1','Spine2','Neck'))
        # Centre, frame, half width, front, back.
        return [(a+hips@V((0,0,-1.5)),hips,6.2,5.2,6.0), (a.lerp(b,.75),low,5.1,4.4,4.6), (c,mid,5.7,5.0,5.0),
                (d,high,6.7,6.0,5.6), (d.lerp(neck,.5),high,7.2,5.2,5.9), (d.lerp(neck,.86),high,5.2,3.7,4.9),
                (neck+high@V((0,0,1.0)),high,2.9,2.7,3.3)]

    def trunk(self):
        degs, ks = np.arange(48)*360/48, np.linspace(.2,5.7,30)
        wash = np.array([[.35*sin(radians(d)*7+k*2.2)-.1 for d in degs] for k in ks])
        self.painted('Kosode','Spine1',self.wall(ks,degs,.35),'kosode',wash)
        # Two ivory collars crossed over her breast, one a finger inside the other.
        bands = Shape()
        for lift,inside,paint in ((.55,0.,'ivory'),(.85,1.5,'umber')):
            for sign in (1,-1):
                path = [(5.95,sign*150),(5.85,sign*110),(5.6,sign*72),(5.1,sign*44),(4.5,sign*27),(3.9,sign*13),(3.3,sign*-2),(2.7,sign*-15),(1.65,sign*-30)]
                path = path if sign<0 else path[:-2]
                path = smooth([V((k,d/40,0)) for k,d in path])
                rings = []
                over = lift+(.22 if sign<0 else 0)
                for i,p in enumerate(path):
                    a, b = path[max(0,i-1)], path[min(len(path)-1,i+1)]
                    here = self.at(p.x,p.y*40,over)
                    on = (self.at(b.x,b.y*40,over)-self.at(a.x,a.y*40,over)).normalized()
                    out = (self.at(p.x,p.y*40,over+1)-here).normalized()
                    across = out.cross(on).normalized()*(-sign)
                    here = here+across*inside
                    rings.append([here-out*.4,here+out*.35,here+across*1.35+out*.35,here+across*1.35-out*.4])
                bands.toned(lambda: bands.loft(rings,lambda i,j: paint),np.array([[-.4,.1,.25,-.3]]*len(rings)))
        self.articulated('Collars','Spine1',bands)
        # The obi, with a gold cord round the middle of it.
        ks = [.55,.62,.9,1.2,1.5,1.78,1.86]
        lifts = np.array([.2,.9,1.05,1.1,1.05,.9,.2])
        self.painted('Obi','Hips',self.wall(ks,degs,np.repeat(lifts[:,None],48,1)),'umber',np.array([[(-.5,-.1,.1,.0,.3,.3,-.5)[i]+.12*sin(j*1.3) for j in range(48)] for i in range(7)]))
        cord = Shape()
        cord.toned(lambda: cord.cord([self.at(1.2,d,1.4) for d in range(0,360,8)],.52,'gold',n=8,loop=True),lambda q: .3*np.sin(np.arange(len(q))*1.1))
        self.articulated('Obi cord','Hips',cord)
        # Her neck: slim and straight.
        neck, head, q, chest = self.position('Neck'), self.position('Head'), self.frame('Head'), self.frame('Spine2')
        top = head+q@(self.skull+V((0,1.3,2.4)))
        stations = [(neck-chest@Z*2.2+chest@Y*.4,4.0,3.6),(neck-chest@Z*.6+chest@Y*.4,3.0,3.0),(neck.lerp(top,.35),2.55,2.7),(neck.lerp(top,.7),2.5,2.7),(top,2.7,3.0),(top+q@Z*2.4,3.0,3.4)]
        n = 26
        rings = [[tuple(c+chest@V((w*sin(a),-d*cos(a),0))) for a in (tau*j/n for j in range(n))] for c,w,d in stations]
        cords = np.array([[.85*exp(-((abs((360*j/n+180)%360-180)-(44+12*i))/14)**2)-.35 for j in range(n)] for i in range(6)])
        self.painted('Throat','Neck',rings,'skin',cords)

    # ---- the coat ----
    def capsules_of(self, travel, more=0.):
        size = self.who['limbs']['thigh']
        out = []
        for top,knee,ankle in self.legs_now.values():
            # as wide as the hakama is there, pleats and all
            out += [(top.lerp(knee,.1)+travel,knee+travel,size*1.04+.4+more),(knee+travel,knee.lerp(ankle,.5)+travel,size*1.12+.5+more),(knee.lerp(ankle,.45)+travel,ankle+travel,size*1.26+.5+more)]
        return out

    def edge(self, k):
        """How many degrees from ahead the front of her coat is at a height of her trunk."""
        shut, wide = keyed(FRONT,k)
        return shut+(wide-shut)*self.fields['open']

    HUNG = 1.05

    def coat(self, frame, travel, speed, spin, draw):
        q = self.frame('Hips')
        down, lying = self.fall()
        undone, blow, aloft = self.fields['open'], self.strength, self.fields['air']>.5
        limbs = self.capsules_of(travel,1.1)
        edge = self.edge(self.HUNG)
        chains = []
        for c in range(CORDS):
            u = c/(CORDS-1)
            deg = -(edge+(360-2*edge)*u)
            root = self.at(self.HUNG,deg,2.7)+travel
            out = q@radial(radians(deg))
            behind = max(0,-cos(radians(deg)))
            front = max(0,cos(radians(deg)))
            size = 51.5+11.5*behind**1.4-1.5*front
            near = max(0,1-min(u,1-u)*5)        # the fronts themselves
            guide = [root]
            for i in range(LINKS):
                t = (i+.5)/LINKS
                gust = (.05+.24*blow)*(self.wave(frame,.21,c*.55-3.2*t)+.4*self.wave(frame,.37,c*1.1-2*t))
                # A column that opens toward the deck, and goes over into a train behind her.
                aim = down+out*((.10+.17*behind+.05*front)*(1-lying))
                aim = aim+Y*((.05+.16*t*behind+2.5*blow*t*(.55+.45*behind)+.75*speed*t+gust*t)*(1-.6*lying))
                # Thrown open, the fronts swing round to her sides.
                aim = aim+(Y*.55+out*.35)*(undone*near*(.35+.5*t)*(1-lying))
                # In a turn it stands out from her all round, like a bell.
                aim = aim+out*(1.15*spin*t*(1-lying))
                aim = aim+Z*(.14*spin*t+.45*blow*t*t)
                p = guide[-1]+aim.normalized()*(size/LINKS)
                if p.z<travel.z+1.0 and not aloft:
                    # What is too long lies on the deck and runs on behind her.
                    p.z = travel.z+1.0
                    flat = V((aim.x,aim.y+.25,0))
                    p = guide[-1]+(flat.normalized()*sqrt(max(.01,(size/LINKS)**2-(guide[-1].z-p.z)**2)) if flat.length>.01 else V())+Z*(p.z-guide[-1].z)
                guide.append(p)
            g = np.array([tuple(p) for p in guide])
            ways = np.tile(np.array(tuple((out-down*out.dot(down)).normalized())),(len(g),1))
            need = exits(g,ways,limbs)
            for i in range(LINKS-1,0,-1):
                need[i] = max(need[i],need[i+1]*.62)        # lifted by a thigh, it bends from the belt on and has no step in it
            g = g+ways*need[:,None]
            guide = [guide[0]]+[V(p) for p in g[1:]]
            chains.append(self.solve(f'Coat {c}',guide,V((0,.02+.14*speed,-.06)),.30,.72,limbs,None if aloft else .8,leash=11))
        if not draw:
            return
        p = np.array([[tuple(v) for v in chain] for chain in chains])-np.array(tuple(travel))
        if 'coat' not in self.weights:
            self.weights['coat'] = catmull(CORDS,COLUMNS), catmull(LINKS+1,LOWER)
        a, b = self.weights['coat']
        lower = np.tensordot(b,np.tensordot(a,p,axes=(1,0)),axes=(1,1)).transpose(1,0,2)        # round, down
        u = np.linspace(0,1,COLUMNS)
        upper = []
        for k in RISES:
            e = self.edge(k)
            lift = keyed([(1.0,2.7),(1.8,2.5),(2.6,2.1),(3.4,1.75),(4.4,1.5),(5.7,.95)],k)[0]
            upper.append(self.wall([k],-(e+(360-2*e)*u),lift)[0])
        upper = np.array(upper).transpose(1,0,2)
        grid = np.concatenate([upper,lower[:,1:]],1)
        rows = grid.shape[1]
        v = np.concatenate([np.linspace(0,WAIST,UPPER),WAIST+(1-WAIST)*np.linspace(0,1,LOWER)[1:]])
        # The way out of the cloth.
        du, dv = np.gradient(grid,axis=0), np.gradient(grid,axis=1)
        way = np.cross(du,dv)
        way /= np.maximum(1e-6,np.linalg.norm(way,axis=2,keepdims=True))
        middle = grid.mean(0,keepdims=True)
        if ((grid-middle)*way)[20:-20].sum()<0:
            way = -way
        # Its folds: few and long, all from the shoulders and the waist, broader toward the hem.
        phase = u[:,None]*tau
        fall = np.clip((v-.24)/.5,0,1)[None,:]
        relief = (1.15*np.sin(phase*7.5+.6)+.85*np.sin(phase*12+2.1+v[None,:]*1.4)+.35*np.sin(phase*21+v[None,:]*3))*fall
        chest = .30*np.sin(phase*5+v[None,:]*16)*np.clip(1-abs(v-.2)/.18,0,1)[None,:]
        relief = relief+chest
        outer = grid+way*relief[...,None]
        outer = shove(outer,self.capsules_of(V(),1.0))
        outer, before = self.over_her(outer,way)
        # Before her one sees its outside, behind her its lining, also where it hangs edge on.
        inner = outer-way*.35
        inner[...,0] = outer[...,0]+np.where(before,.75,-.75)
        if 'coat tone' not in self.weights:
            slope = np.gradient(relief,axis=0)*22
            tone = np.clip(.62*relief-.30*slope*.6+.06,-1,1)
            tone = tone*np.clip(.25+fall*1.0,0,1)+.05
            lining = np.clip(-.35-.7*relief,-1,1)
            self.weights['coat tone'] = tone, lining
        tone, lining = self.weights['coat tone']
        rings = np.concatenate([outer,inner[:,::-1]],1)
        wash = np.concatenate([tone,lining[:,::-1]],1)
        places = np.zeros((COLUMNS,2*rows,3))
        places[:,:rows,0], places[:,rows:,0] = u[:,None], u[:,None]
        places[:,:rows,1], places[:,rows:,1] = 1-v[None,:], (1-v[None,:])[:,::-1]
        # Laid on the deck it does not go through it.
        self.painted('Coat','Hips',rings,lambda i,j: 'coat' if j<rows-1 else 'lining',wash,places)
        self.outside = outer
        self.screen = Screen(np.concatenate([outer.reshape(-1,3),inner.reshape(-1,3),self.wall(np.linspace(.3,5.4,20),range(0,360,10),1.2).reshape(-1,3)]))
        self.lapel(outer,way,rows)

    def over_her(self, outer, way):
        """The cloth that faces us lies over her trunk and her legs, and the far side of the coat, seen from within, behind them."""
        cloud = [self.wall(np.linspace(.2,5.5,44),range(0,360,6),1.15).reshape(-1,3)]
        cloud += [rings.reshape(-1,3) for rings,_ in self.cloth_legs.values()]
        for side in SIDES:
            ankle = np.array(tuple(self.legs_now[side][2]))
            cloud.append(ankle+np.array([(x,y,z) for x in (-3,3) for y in np.linspace(-9,3.5,9) for z in np.linspace(-5,2,5)]))
        body = Screen(np.concatenate(cloud))
        # Which way the cloth faces, without the noise of its folds.
        facing = way[...,0].copy()
        for _ in range(8):
            m = np.pad(facing,1,'edge')
            facing = (m[1:-1,1:-1]*2+m[2:,1:-1]+m[:-2,1:-1]+m[1:-1,2:]+m[1:-1,:-2])/6
        # Below the waist a length of cloth is before her or behind her as a whole, by the side of her hips it hangs from. How it is folded says nothing.
        q, edge, u = self.frame('Hips'), self.edge(self.HUNG), np.linspace(0,1,COLUMNS)
        hangs = np.array([(q@radial(radians(-(edge+(360-2*edge)*v)))).x for v in u])
        facing[:,UPPER-1:] = hangs[:,None]
        outer = outer.copy()
        outer[...,0] = np.where(facing<0,body.laid(outer,-1),body.laid(outer,1))
        return outer, facing<0

    def lapel(self, outer, way, rows):
        """The broad band that edges the coat: up one front, round her neck, down the other. Umber, piped with gold."""
        chest = self.frame('Spine2')
        base, out, over = [], [], []
        for i in range(rows-1,-1,-1):
            base.append(outer[0,i]); over.append(outer[3,i]-outer[0,i]); out.append(way[0,i])
        turned = np.linspace(-self.edge(5.7)-6,-360+self.edge(5.7)+6,17)
        for d in turned:
            p = self.at(5.55+.30*sin(radians(abs(d))/2)**2,d,1.0)
            o = (self.at(5.6,d,2)-self.at(5.6,d,1)).normalized()
            base.append(np.array(tuple(p))); out.append(np.array(tuple(o))); over.append(np.array(tuple(chest@Z+o*.22)))
        for i in range(rows):
            base.append(outer[-1,i]); over.append(outer[-4,i]-outer[-1,i]); out.append(way[-1,i])
        base, out, over = np.array(base), np.array(out), np.array(over)
        # Even the turns out, so that the band leaves the breast and stands up round the neck in one line.
        for _ in range(4):
            for arr in (out,over):
                arr[1:-1] = (arr[:-2]+2*arr[1:-1]+arr[2:])/4
            base[rows-3:rows+20] = (base[rows-4:rows+19]+2*base[rows-3:rows+20]+base[rows-2:rows+21])/4
        over -= out*(over*out).sum(1,keepdims=True)
        over /= np.maximum(1e-6,np.linalg.norm(over,axis=1,keepdims=True))
        wide = 3.0
        rings = np.stack([base-over*.7-out*.9,base-over*.75+out*.55,base-over*.1+out*.72,base+over*.02+out*.72,base+over*(wide*.55)+out*.8,base+over*wide+out*.55,base+over*wide-out*.2],1)
        self.painted('Lapel','Spine2',rings,lambda i,j: ('umber','gold','gold','umber','umber','umber','umber')[j],np.tile(np.array([-.4,.1,.2,.05,.3,.05,-.4]),(len(base),1)))
        # The cord that shuts it at the breast, while it is shut.
        shut = self.fields['open']<.35
        if shut:
            tie = Shape()
            row = min(range(UPPER),key=lambda i:abs(RISES[i]-3.15))
            a, b = V(outer[1,row])+V(way[1,row])*1.2, V(outer[-2,row])+V(way[-2,row])*1.2
            m = a.lerp(b,.5)+V((way[1,row]+way[-2,row])/2)*.6
            tie.toned(lambda: tie.cord(smooth([a,a.lerp(m,.5)-Z*.5,m,b.lerp(m,.5)-Z*.5,b]),.55,'ivory',n=8),.1)
            face_ = V((way[1,row]+way[-2,row])/2).normalized()
            across = (b-a).normalized()
            tie.toned(lambda: tie.profile(m,across,face_.cross(across),[(-.7,1.1,1.0),(0,1.35,1.25),(.7,.9,.8)] if across.cross(face_.cross(across)).dot(face_)>0 else [(.7,1.1,1.0),(0,1.35,1.25),(-.7,.9,.8)],['ivory','ivory'],n=12),.25)
            for s in (-1,1):
                end = m+across*(s*.6)
                run = smooth([end,end+across*(s*1.1)-Z*1.5+face_*.3,end+across*(s*.9)-Z*4.6+face_*.25])
                tie.toned(lambda: tie.cord(run,.36,'ivory',n=7),.0)
                tie.toned(lambda: tie.cord([run[-1]-Z*d for d in (-.2,.25,.8,3.2,3.5)],[.5,.75,.6,1.05,.4],'ivory',n=10),lambda q: .5*np.sin(np.arange(len(q))*2.1))
            self.articulated('Breast cord','Spine2',tie)
        if 'Breast cord' in self.parts:
            self.parts['Breast cord'].hide_render = not shut

    # ---- the sleeves ----
    DEEP = 21.

    def sleeve(self, side, frame, travel, speed, spin, draw):
        """A wide sleeve: a tube to the elbow, and from there a bag that hangs under the forearm as far as her hip."""
        shoulder, elbow, hand, _ = self.arms_now[side]
        q, sign = self.frame('Spine2'), -1 if side=='Right' else 1
        inside = shoulder-q@X*(sign*2.6)+q@Z*.3
        raised = max(0,(hand-elbow).normalized().z)
        wrist = elbow.lerp(hand,.86-.30*raised**1.5)
        path = smooth(smooth([inside,shoulder,shoulder.lerp(elbow,.45),shoulder.lerp(elbow,.84),elbow.lerp(wrist,.20),elbow.lerp(wrist,.6),wrist]))      # the cloth cuts the corner of the elbow
        arc = np.array([tuple(p) for p in path])
        far = np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(arc,axis=0),axis=1))])
        place = lambda t: np.array([np.interp(t*far[-1],far,arc[:,k]) for k in range(3)])
        low = (wrist-elbow).normalized()
        down = -Z
        # It falls away from the arm. Where the arm itself hangs, the bag lies behind it.
        hang = (down-low*(down.dot(low)*(.80-.45*raised))+Y*(.10+.30*max(0,down.dot(low))+.95*raised)).normalized()
        links = 4
        guide = [wrist+travel]
        for i in range(links):
            t = (i+.5)/links
            gust = (.04+.22*self.strength)*self.wave(frame,.23,(0 if sign<0 else 1.6)-2.6*t)
            aim = hang.lerp(down,(.25+.5*t)*(1-.45*raised))+Y*((.30*self.strength+.55*speed)*t+gust*t)+Z*(.2*spin*t)
            guide.append(guide[-1]+aim.normalized()*(self.DEEP/links))
        chain = self.solve(side+' sleeve bag',guide,V((0,.02+.16*speed,-.10)),.24,.76,(),.8,leash=12)
        if not draw:
            return
        bag = np.array([tuple(p-chain[0]) for p in chain])
        count, m, arch = 28, 13, 9
        drop = [(0,.02),(.18,.10),(.36,.24),(.55,.52),(.78,.84),(1,1.)]
        reach = [(0,3.7),(.14,3.75),(.4,3.4),(.7,3.0),(1,2.75)]
        ts = np.linspace(0,1,count)
        # Which side of the arm is which: worked out at the mouth and carried back to the shoulder, so that no elbow, however sharp, wrings the cloth.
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
            d, r = keyed(drop,t)[0]*(1-short), keyed(reach,t)[0]-thin
            run = np.stack([np.interp(np.linspace(0,1,m)*links,range(links+1),bag[:,k]) for k in range(3)],1)*d
            # Above the elbow the little that hangs lies under the arm, not under the hand.
            own = min(1,d/.5)
            run = run*own-up*(np.linalg.norm(run,axis=1)[:,None]*(1-own))
            s = np.linspace(0,1,m)
            half = (r*(1-.72*s**.7)+.7*np.sin(pi*s)*d*(1+.5*np.sin(t*9+2)))[:,None]
            half = np.maximum(.35,half-thin*.4)
            a, b = c+run+n*half, c+run-n*half
            top = [c+(n*cos(w)+up*sin(w))*r for w in np.linspace(0,pi,arch+2)[1:-1]]
            return np.concatenate([a[::-1],np.array(top),b])
        rings = [ring(t) for t in ts]
        within = (1.,.965,.93,.89,.85)
        rings += [ring(t,.55+.35*(1-t)/.15,.03+.05*(1-t)/.15) for t in within]
        # In front of the coat or behind it, all of it, by the side of her that the hand is on. At the shoulder it grows out of the coat.
        if getattr(self,'screen',None) is not None:
            front = self.arms_now[side][3] is not None or hand.x<self.position('Spine1').x+1.5        # the haft is always in front of her (room)
            every = np.concatenate([ts,within])
            shift = np.array([self.screen.need(np.asarray(r_),front).max() for r_ in rings])*np.clip((every-.16)/.22,0,1)
            for _ in range(3):
                shift[1:count-1] = np.maximum(shift[1:count-1],(shift[:count-2]+shift[2:count])/2)
            shift = np.minimum(shift,40)*(-1 if front else 1)
            rings = [np.asarray(r_)+np.array((d,0,0)) for r_,d in zip(rings,shift)]
            joint, bend, fist, haft = self.arms_now[side]
            bent_at = far[-1]and np.interp((shoulder-inside).length+(elbow-shoulder).length*.9,(0,far[-1]),(0,count-1))
            self.arms_now[side] = joint, bend+X*float(np.interp(bent_at,range(count),shift[:count])), fist+X*float(shift[count-1]) if haft is None else fist, haft
        n = 2*m+arch
        s = np.concatenate([np.linspace(1,0,m),np.zeros(arch),np.linspace(0,1,m)])
        places = np.zeros((count+len(within),n,3))
        places[:,:,0], places[:,:,1], places[:,:,2] = np.concatenate([ts,np.ones(len(within))])[:,None], 1-s[None,:], 1
        name = side+' coat sleeve'
        t_, s_ = np.concatenate([ts,np.ones(len(within))])[:,None], s[None,:]
        # Folds that run from the elbow down to the corner of the bag.
        fold = .46*np.sin(s_*7.5-t_*9+1.2)*np.clip(t_*2.2-.6,0,1)*np.clip(s_*2.5,0,1)
        lit = np.concatenate([np.full(m,.0),.28*np.sin(np.linspace(0,pi,arch)),np.full(m,.0)])[None,:]
        wash = np.clip(fold*.75+lit-.28*s_+.10,-1,1)
        wash[count:] = -.55
        self.painted(name,side+'Arm',rings,lambda i,j: 'coat' if i<count-1 else 'lining' if i<count+len(within)-2 else 'umber',wash,places)

    # ---- arms ----
    def arm(self, side):
        """Under the sleeve a close dark one, laced at the wrist with straw cord, and her bare black hand."""
        _, elbow, hand, haft = self.arms_now[side]
        low = (hand-elbow).normalized()
        # Only what comes out of the sleeve's mouth, and a little more: at the elbow the wide cloth cuts the corner that the arm goes round.
        path = [elbow.lerp(hand,t) for t in (.44,.52,.62,.74)]+[hand-low*2.6*HAND]
        self.hose(side+' under sleeve',side+'ForeArm',path,[1.5,2.1,2.0,1.75,1.5],lambda i,j: 'kosode',14)
        tie = Shape()
        for d in (3.4,4.6,5.8):
            c = hand-low*d*HAND
            u, v = axes(low,X)
            tie.toned(lambda: tie.cord([c+(u*cos(tau*i/14)+v*sin(tau*i/14))*(1.62+.10*(d-3.4)) for i in range(14)],.24,'gold',n=6,loop=True),.1)
        self.articulated(side+' lacing',side+'ForeArm',tie,INNER*.6)
        RaikonCostume.hand(self,side,elbow,hand,haft,low)
        for name in (side+' hand plate',):
            if name in self.parts:
                self.parts[name].hide_render = True

    def at_frame(self, name, default, frame):
        if self.fields and name in self.fields:
            value = self.fields[name]
            return 'loose' if value=='back' else value
        return super().at_frame(name,default,frame)

    def room(self, points):
        """How far toward the camera the naginata must be held to pass outside all she wears, mm."""
        head, q = self.position('Head'), self.frame('Head')
        clouds = [self.wall((.4,1.2,2,3,4,4.8),range(-180,180,20),3.0).reshape(-1,3),
                  np.array([tuple(head+q@(self.skull+on_skull(V((sin(a)*cos(b),-cos(a)*cos(b),sin(b))),1.2))) for a in (tau*i/16 for i in range(16)) for b in (-.5,0,.5,1.1)])]
        if getattr(self,'outside',None) is not None:
            clouds.append(self.outside[::6,14::4].reshape(-1,3))
        need = 0
        for cloth in clouds:
            aside = np.sqrt(((points[:,None,1:]-cloth[None,:,1:])**2).sum(2))
            over = (points[:,0][:,None]-cloth[None,:,0]+2.6)*np.clip(2.2-aside/2.6,0,1)
            need = max(need,over.max())
        return min(40,max(0,need))

    def reach_arms(self, frame):
        held, f = self.held[0], self.fields
        chest, scale = self.frame('Spine2'), self.rig.matrix_world.to_scale()
        out = {}
        self.turn_now = Matrix.Identity(3)
        held.world = None
        for side in ('Right','Left'):
            sign = -1 if side=='Right' else 1
            joint, bend, hand = self.position(side+'Arm'), self.position(side+'ForeArm'), self.grip(side)
            shift = chest@V((.9*sign,.2,-.3))+Z*(3.2*max(0,(bend-joint).normalized().z))     # a raised arm takes the shoulder up with it
            shoulder, haft = joint+shift, None
            upper, lower = (bend-joint).length*1.08, (hand-bend).length*1.06
            if side=='Right' and held.at=='hand':
                hand = self.beside(side,hand,10.5,9.0)
                turn, lift = self.off_deck(held,hand.z,f['slide'])
                hand = hand+Z*lift
                spine = (self.line+np.array((f['slide'],0,0)))@np.array(turn).T
                hand.x -= self.room(spine+np.array(tuple(hand)))
                self.turn_now, haft = turn, turn@X
                self.steel = spine+np.array(tuple(hand))
                held.world = Matrix.LocRotScale((hand+haft*f['slide'])/1000,turn.to_quaternion(),scale)
            elif side=='Left' and f['hands']=='both' and held.at=='hand':
                right, blade = out['Right'][2], out['Right'][3]
                near, far = held.spec['hold']
                want = max(near,min(far,(hand-right).dot(blade)))
                spots = sorted((near+(far-near)*i/14 for i in range(15)),key=lambda d:abs(d-want))
                spot = next((d for d in spots if V((0,*(right+blade*d-shoulder).yz)).length<=(upper+lower)*1.02),None)
                if spot is not None:
                    hand, haft = right+blade*spot, blade
            elif side=='Left' and f['left']=='back':
                # On the small of her back, over the coat's fold.
                hand = self.at(1.15,172,7.6)
                bend = shoulder+(self.at(2.4,140,9.5)-shoulder)
            if haft is None and not (side=='Left' and f['left']=='back'):
                hand = self.beside(side,hand,10.5,9.0)
            elbow = self.bent(shoulder,bend+shift*.5+chest@V((1.5*sign,0,0)),hand,upper,lower)
            out[side] = shoulder, elbow, hand, haft
        return out

    # ---- legs ----
    def trousers(self, side):
        """The surface of one leg of her hakama, pleated, to the ankle: (rows, columns, 3), and how light it is."""
        top, knee, ankle = self.legs_now[side]
        size, hip = self.who['limbs']['thigh'], self.position('Hips')
        thigh, shin = knee-top, ankle-knee
        on, down = shin.normalized(), thigh.normalized()
        columns, rows = 72, 34
        line = np.array([tuple(p) for p in (hip.lerp(top,.6),top.lerp(knee,.3),top.lerp(knee,.7),knee+(down-on)*.2,knee.lerp(ankle,.4),knee.lerp(ankle,.86))])
        line = catmull(len(line),rows)@line
        across = self.frame('Hips')@X
        across = (across-down*across.dot(down)).normalized()
        wide = [(0,.92),(.2,.98),(.5,1.02),(.75,1.12),(1,1.30)]
        rings, wash = [], []
        for i in range(rows):
            axis = V(line[min(rows-1,i+1)]-line[max(0,i-1)]).normalized()
            u = (across-axis*across.dot(axis)).normalized()
            v, t = axis.cross(u), i/(rows-1)
            r = size*keyed(wide,t)[0]
            pleat = lambda j: .42*sin(tau*j/columns*9)*(.3+.7*t)
            rings.append([tuple(V(line[i])+(u*cos(a)+v*sin(a))*(r+pleat(j))) for j,a in enumerate(tau*j/columns for j in range(columns))])
            wash.append([.85*sin(tau*j/columns*9+.9)-.1-.2*(t>.96) for j in range(columns)])
        return np.array(rings), np.clip(np.array(wash),-1,1)

    def leg(self, side):
        rings, wash = self.cloth_legs[side]
        self.painted(side+' hakama',side+'UpLeg',rings,'hakama',wash)

    # ---- the tags ----
    def tags(self, frame, travel, speed, spin, draw):
        """Three small tablets of pale wood on a cord at her belt, a stroke of ink on each: the pupils she has had."""
        q = self.frame('Hips')
        down, lying = self.fall()
        limbs = self.capsules_of(travel,.6)
        for i,(deg,long) in enumerate(((-24,7.5),(-34,10.5),(-44,8.2))):
            root = self.at(.75,deg,2.2)+travel
            out = q@radial(radians(deg))
            guide = [root+(down+out*.12+Y*(.25*speed*j/3+.12*self.strength*self.wave(frame,.3,i*1.3)*j/3)).normalized()*(long*j/3) for j in range(4)]
            path = self.solve(f'Tag {i}',guide,V((0,.03+.2*speed,-.12)),.2,.8,limbs,1.0)
            if not draw:
                continue
            shown = self.fields['open']>.4
            tag = Shape()
            path = [p-travel for p in path]
            tag.toned(lambda: tag.cord(path,.26,'gold',n=6),0)
            on = (path[-1]-path[-2]).normalized()
            face_ = (out-on*out.dot(on)).normalized()
            side = on.cross(face_)
            c = path[-1]
            slab = lambda h,wide,deep: [c+on*h+side*(wide*a)+face_*(deep*b) for a,b in ((-1,-1),(-1,1),(1,1),(1,-1))]
            tag.toned(lambda: tag.loft([slab(-.2,.7,.3),slab(.4,1.15,.35),slab(5.2,1.15,.35),slab(5.4,1.05,.3)],lambda a,b: 'wood'),.1)
            tag.drawn(0,lambda: tag.toned(lambda: tag.loft([[c+on*h+side*(w*a+.12*sin(h*2+i))+face_*(.38*b) for a,b in ((-1,.5),(-1,1.05),(1,1.05),(1,.5))] for h,w in ((1.2,.10),(1.9,.28),(3.0,.24),(4.1,.28),(4.5,.07))],lambda a,b: 'seam'),0))
            self.articulated(f'Tag {i}','Hips',tag,INNER*.8)
            self.parts[f'Tag {i}'].hide_render = not shown

    def anchors(self):
        q, root = self.frame('Head'), self.position('Head')
        near = -1 if (q@X).x>=0 else 1
        arms = {name+side[0]:self.arms_now[side][k]/1000 for side in SIDES for name,k in (('elbow',1),('hand',2))}
        return dict(eyes=(root+q@(self.skull+on_face(3.6,6.5,near,.3)))/1000, scabbard=(self.arms_now['Right'][2]+self.turn_now@(X*(self.fields['slide']+BUTT)))/1000, **arms)
