"""Soma's models and costume: long walnut hair tied low at the nape, a plain kosode with a lemon collar, a pleated hakama that falls to his insteps, an odachi with its
scabbard, and a short sword. Needs Blender. Millimetres, upright: +X his left, -Y ahead, +Z up.

More clip fields than moves.py has, read here. One value for the clip, or one per exposure:
  blade, carry          the odachi. A clip without blade, or carry 'back', has it in its scabbard. A draw starts at blade SAYA (soma.py), the way it lies there
  off_blade, off_carry  the short sword in his left hand. off_carry 'back' (the default of every clip that is not stance 'two'): in its scabbard in his belt
  hands    'both' (the default): the left hand takes the grip wherever it can reach it. 'right': only the right one. A drawn short sword keeps the left hand for itself
  left, right   what an empty hand does: 'fist', 'loose' (the default) or 'open'. right 'grip': it is on the grip of the odachi in the scabbard on his back
  saya     where the long scabbard is: 'back' (the default), 'left' (in his left hand) or 'gone' (the default of stance 'two')
  saya_aim the way it points in his left hand, as blade counts
  sheath   1: the odachi in his hands is still in its scabbard: how he guards in One Cut
  kick     degrees the end of the scabbard on his back stands further out from him
  laid     1: the sheathed or empty-handed odachi lies on the deck beside him, its grip toward Kage (carry 'back')
  tied     0 to 1: the lemon cord off his breast and round his sleeves, which it draws up over the elbows. 1 in stance 'two'
  slide    mm the odachi has run forward through his right hand
  spin     degrees the odachi is turned about its own length: 180 has the edge up
  air      1 while he is in the air: neither swords nor cloth are stopped by the deck
  wind     how hard it blows from ahead of him (raikon_parts.py)
  dies     from this source frame on his eyes are dark. wake: up to this one

How it is made. The four flat tones with hard edges, the printed cloth, and the depth map that settles what covers what are Shizune's (shizune_parts.py). New here is the hakama:
each leg is one closed tube of cloth hung from the belt. A cord of it runs straight from the belt to the hem, and what leg there is in its way pushes it out, so a bent knee
lifts the cloth and it falls from there. Nobody sees along the camera, so the near leg is drawn nearer than it is, and neither leg ever cuts the other.
"""
from math import atan2, cos, exp, hypot, pi, radians, sin, sqrt, tau
from pathlib import Path
import bpy
import numpy as np
from mathutils import Matrix, Vector as V
from costume import X, Y, Z, smooth, srgb
from parts import Solid, radial
from wardrobe import SIDES, ArmorCostume, axes
from characters import shizune_parts
from characters.kasane_parts import KasaneCostume
from characters.kuroe_parts import keyed, leaf
from characters.raikon_parts import RaikonCostume, Shape, catmull, exits, noise
from characters.shizune_parts import HAND, INNER, Screen, ShizuneCostume, skin, on_face
from characters.soma import BUTT, GUARD, PAINT, PLEATS, SHORT_BUTT, SHORT_GUARD, SHORT_TIP, TIP, TONES

NUMBERS = dict(sheath=0., kick=0., laid=0., slide=0., roll=0., air=0., tied=None, saya_aim=200.)
WORDS = dict(hands='both', left='loose', right='loose', saya=None)

# ---- his head ------------------------------------------------------------------------------------------------------
# Shizune's way of making a face, with his numbers in it: a young man's. A straight nose without a dip, a firm chin, a flat cheek, and a narrow level eye.
shizune_parts.PROFILE = [(0,3.9),(.2,4.75),(.5,5.3),(.9,5.45),(1.3,5.25),(1.62,4.9),(1.9,4.98),(2.2,5.34),(2.45,5.34),(2.62,5.08),(2.82,5.34),(3.08,5.42),(3.35,5.18),(3.7,5.2),(3.95,5.7),(4.2,6.6),(4.45,6.98),
                         (4.75,6.86),(5.5,6.3),(6.2,5.84),(6.6,5.62),(7.1,5.72),(7.8,5.85),(8.8,5.7),(10.2,5.05),(11.6,3.8),(12.8,1.8)]
shizune_parts.CHEEK = [(0,2.5,1.8,2.4),(.3,3.3,2.4,2.0),(.8,3.9,2.9,1.0),(1.4,4.2,3.2,-.2),(2.2,4.4,3.45,-1.6),(3.0,4.55,3.7,-2.7),(3.8,4.7,4.0,-3.9),(4.6,4.85,4.2,-5.2),(5.4,4.95,4.35,-5.9),(6.8,5.0,4.55,-6.3),
                       (7.8,5.05,4.65,-6.4),(9.9,4.8,4.5,-6.0),(11.6,3.5,3.5,-4.8),(12.8,1.7,1.8,-2.6)]
shizune_parts.EYE = [(1.55,6.62),(2.6,6.92),(3.8,6.82),(4.75,6.34),(5.12,5.84),(4.4,5.78),(3.3,5.92),(2.3,6.22)]
face = shizune_parts.face

CROWN = V((0,.6,7.0))           # the middle of his skull
SIZE = V((5.35,6.5,6.35))       # half its breadth, depth and height with the hair on it
NAPE = V((0,6.3,1.9))           # where his hair is tied


def on_skull(way, lift=0.):
    return CROWN+way*(1/sqrt((way.x/SIZE.x)**2+(way.y/SIZE.y)**2+(way.z/SIZE.z)**2)+lift)


def hairline(a):
    """How high his hair begins, a radians round from ahead: a point over the middle of the brow, free temples, down before the ear."""
    return keyed([(0,10.0),(.22,10.45),(.55,10.2),(.85,9.1),(1.08,7.5),(1.25,5.2),(1.42,4.4),(1.6,5.6),(1.8,5.0),(2.1,3.0),(2.5,1.6),(pi,1.0)],abs(a))[0]


def strands(a):
    return .6*np.sin(15*a+1.3*np.sin(3*a+.4))+.4*np.sin(31*a+.8*np.sin(5*a+1.2))


def hair():
    """Combed back by hand and not by a comb: every strand goes to the tie at the nape, but the crown stands up a little and is broken into locks."""
    model = Shape()
    n, rows = 240, 28
    goal = (NAPE-CROWN).normalized()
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
            # From the brow it goes over the crown, from the temples round behind the ear.
            by = V((1.05*sin(a),.30,.10+1.0*max(0,cos(a)))).normalized()
            here = way.slerp(by,t).slerp(by.slerp(goal,t),t*.97)
            comb = float(strands(a))
            body = .75*sin(pi*min(1,t*1.1))**.7*max(0,cos(a)+.15)**.6
            r = (on_skull(here)-CROWN).length+body
            s = min(1,t*5)
            r = far+(r-far)*s*(2-s)
            ring.append(CROWN+here*(r+.34*comb*min(1,t*4)-(.6 if i==0 else 0)))
            shine = 1.05*exp(-((t-.36-.07*comb)/.10)**2)
            line = -1.5*max(0,-comb-.18)/.6-(.9 if .22<comb<.34 and t>.06 else 0)
            tone.append(line+.80*shine*(comb>-.1)-.35*min(1,max(0,t-.82)*6)-(.45 if t<.05 else 0)+.02)
        rings.append(ring)
        tones.append(tone)
    model.toned(lambda: model.loft(rings,lambda i,j: 'hair'),np.clip(np.array(tones),-1,1))
    return model


def locks():
    """What the tie does not hold: a long lock before each ear, and one fine strand over the brow."""
    model = Shape()
    def lock(points, widths, tone=0., across=Y):
        path = smooth(smooth([V(p) for p in points]))
        t = np.linspace(0,1,len(path))
        w = np.interp(t,np.linspace(0,1,len(widths)),widths)
        model.toned(lambda: leaf(model,path,list(w),across,'hair',.45),lambda q: np.clip(tone+.55*np.sin(q[:,1]*3.1+q[:,2]*.5),-1,1))
    for side in (-1,1):
        lock([(4.5*side,-1.2,10.2),(5.3*side,-1.9,8.2),(5.6*side,-1.7,5.6),(5.2*side,-2.4,2.6),(4.5*side,-2.9,-.6)],[.3,.62,.70,.5,.04],.1)
        lock([(4.8*side,-.4,9.4),(5.6*side,-.7,7.2),(5.7*side,-.3,4.6),(5.3*side,-.5,2.2)],[.3,.6,.5,.04],-.3)
    # One loose strand over the brow, no more.
    lock([(-1.2,-3.6,12.0),(-2.4,-5.2,10.9),(-3.3,-5.4,9.2),(-3.6,-5.0,7.7)],[.10,.24,.20,.03],.2)
    return model


def brow():
    model = Shape()
    for side in (-1,1):
        path = [on_face(a,z,side,.16) for a,z in ((1.5,7.75),(2.6,8.12),(3.9,7.95),(5.0,7.30))]
        model.toned(lambda: model.cord(smooth(path),[.05,.20,.30,.32,.28,.20,.06],'hair',n=6),.15)
    return model


def waraji():
    """A straw sandal under a black split-toed sock, its cord round the ankle. The origin is his ankle."""
    shoe = Shape()
    n = 28
    def ring(z, wide, ahead, behind, square=2.4):
        out = []
        for j in range(n):
            a = tau*j/n
            s, c = sin(a), cos(a)
            k = (abs(s)**square+abs(c)**square)**(-1/square)
            out.append(V((wide*(1+.14*max(0,c))*s*k,-(ahead if c>0 else behind)*c*k,z)))
        return out
    plait = lambda q: np.clip(.55*np.sin(q[:,1]*2.6)-.05,-1,1)
    shoe.toned(lambda: shoe.loft([ring(-5.5,2.8,8.9,3.4),ring(-5.35,3.0,9.1,3.6),ring(-4.75,3.0,9.1,3.6),ring(-4.6,2.8,8.8,3.3)],lambda i,j: 'wood'),plait)
    shoe.toned(lambda: shoe.loft([ring(-4.7,2.7,8.3,3.0),ring(-3.8,2.75,8.2,3.1),ring(-2.7,2.55,6.8,3.0),ring(-1.4,2.35,4.7,2.8),ring(.3,2.2,2.9,2.6),ring(2.4,2.1,2.4,2.4),ring(4.4,1.95,2.1,2.2)],lambda i,j: 'glove'),
               lambda q: np.clip(.2*(q[:,2]+3)-.1,-1,1))
    for side in (-1,1):
        shoe.toned(lambda: shoe.cord(smooth([V((.2*side,-6.9,-2.9)),V((1.6*side,-4.9,-1.9)),V((2.7*side,-1.6,-2.0)),V((2.5*side,1.8,-.6))]),.40,'wood',n=7),.2)
    for z,r in ((.7,2.75),(1.7,2.62)):
        shoe.toned(lambda: shoe.cord([V((r*sin(tau*i/18),-(r*1.02)*cos(tau*i/18)+.1,z+.5*cos(tau*i/18))) for i in range(18)],.36,'wood',n=6,loop=True),.1)
    return shoe


# ---- the swords ----------------------------------------------------------------------------------------------------
def curve(x, guard=GUARD, tip=TIP, bend=5.0):
    """How far a blade has bent back at x."""
    t = max(0,(x-guard)/(tip-guard))
    return bend*t**1.7


def round_tone(q):
    return np.clip(.75*np.sin(np.arctan2(q[:,2],q[:,1])-.2)-.05,-1,1)


def grip(arm, butt, guard, r, worn, turns):
    """Rayskin under a flat dark binding that crosses itself, so that it shows in diamonds. worn: where the hands have rubbed the binding pale, (from, to) each."""
    a, b = butt+1.6, guard-.7
    bow = lambda x: .0042*(min(0,x-guard))**2
    arm.toned(lambda: arm.cord([V((a+(b-a)*i/8,0,bow(a+(b-a)*i/8))) for i in range(9)],r,'ray',n=14),round_tone)
    count = turns*16
    rubbed = lambda x: any(u<x<v for u,v in worn)
    for way in (1,-1):
        for start in (0,pi):
            path = [V((a+(b-a)*i/count,(r+.10)*cos(way*tau*turns*i/count+start),bow(a+(b-a)*i/count)+(r+.10)*sin(way*tau*turns*i/count+start))) for i in range(count+1)]
            arm.drawn(.0,lambda: arm.toned(lambda: arm.cord(path,(b-a)/turns*.165,lambda i,j: 'wrapworn' if rubbed(path[i].x) else 'wrap',n=6),lambda q: round_tone(q)*.8))
    for at,wide,long in ((butt+.9,1.18,1.9),(guard-.9,1.12,.9)):
        arm.toned(lambda: arm.cord([V((at+d*long,0,bow(at))) for d in (-.5,-.4,0,.4,.5)],[r*wide*.8,r*wide,r*wide*1.06,r*wide,r*wide*.8],'iron',n=16),round_tone)


def steel(arm, guard, tip, bend, high, thick, groove):
    """A blade that keeps its breadth to a short point: the honed edge below, the flat, the ridge and the back above it."""
    form = [(0,.47,.53),(.3,.44,.50),(.7,.40,.47),(.90,.37,.44),(.955,.36,.36),(.985,.35,.08),(1.,.36,-.30)]
    rings, m = [], 46
    lean = lambda x: bend*1.7*max(0,(x-guard)/(tip-guard))**.7/(tip-guard)
    for i in range(m):
        t = i/(m-1)
        over, under = keyed(form,t)
        x = guard+(tip-guard)*t
        up = V((-lean(x),0,1)).normalized()
        c = V((x,0,curve(x,guard,tip,bend)))
        w = thick*min(1,(1-t)*14+.2)
        put = lambda h,s: c+up*(h*high)+Y*(w*s)
        low = min(over-.02,-under)
        at = lambda k: low+(over-low)*k
        rings.append([put(at(0),0),put(at(.30),.6),put(at(.62),1),put(at(.90),.75),put(at(1),.25),put(at(1),-.25),put(at(.90),-.75),put(at(.62),-1),put(at(.30),-.6)])
    paints = ['hone','steel','steel','spine','spine','spine','steel','steel','hone']
    lights = [.7,.25,-.12,.0,.3,.0,-.12,.25,.7]
    arm.toned(lambda: arm.loft(rings,lambda i,j: paints[j]),np.array([lights]*m))
    if groove:
        for way in (-1,1):
            path = []
            for i in range(18):
                x = guard+(tip-guard)*(.03+groove*i/17)
                path.append(V((x,way*thick*.98,curve(x,guard,tip,bend)+high*.16)))
            arm.drawn(0,lambda: arm.toned(lambda: arm.cord(path,[.05]+[.20]*16+[.05],'spine',n=6),-1.))


def disc(arm, x, r, thick, paint, tone=.1, square=2.):
    rim = lambda k: [V((x,k*r*.92*sin(a),k*r*cos(a))) for a in (tau*j/28 for j in range(28))]
    rings = [[p+V((d,0,0)) for p in rim(k)] for d,k in ((-thick,.90),(-thick*.6,1.),(thick*.6,1.),(thick,.90))]
    arm.toned(lambda: arm.loft(rings,lambda i,j: paint),lambda q: np.clip(round_tone(q)+tone,-1,1))


def odachi():
    """His odachi, along +X, the edge below. A long grip rubbed pale where his two hands have been for years, a plain iron guard, and nothing on it that has no use."""
    arm = Shape()
    grip(arm,BUTT,GUARD,1.02,((-2.6,2.6),(-13.,-7.2)),7)
    disc(arm,GUARD,3.0,.34,'iron')
    arm.toned(lambda: arm.cord([V((GUARD+d,0,.05)) for d in (.3,.4,2.0,2.2)],[1.2,1.42,1.36,1.2],'brass',n=12),round_tone)
    steel(arm,GUARD+1.4,TIP,5.0,3.5,.58,.52)
    return arm


def kodachi():
    """The short sword he has beside it. The same hand made both."""
    arm = Shape()
    grip(arm,SHORT_BUTT,SHORT_GUARD,.92,(),3)
    disc(arm,SHORT_GUARD,2.25,.30,'iron')
    arm.toned(lambda: arm.cord([V((SHORT_GUARD+d,0,.02)) for d in (.3,.4,1.4,1.6)],[1.05,1.22,1.18,1.0],'brass',n=12),round_tone)
    steel(arm,SHORT_GUARD+1.,SHORT_TIP,1.2,2.9,.5,0)
    return arm


def sheath(guard, tip, bend, wide, high, open_to, bands):
    """A lacquered scabbard. open_to: how far down it is open along the back, for a blade that no arm is long enough to draw. bands: (where, paint)."""
    arm = Shape()
    x0, x1 = guard+.7, tip+2.4
    m, n = 40, 18
    rings, tones = [], []
    for i in range(m):
        t = i/(m-1)
        x = x0+(x1-x0)*t
        c = V((x,0,curve(x,guard,tip,bend)))
        k = min(1,.80+t*8,(1-t)*9+.55)*(1-.10*t)
        ring, tone = [], []
        for j in range(n):
            a = tau*j/n
            s, u = sin(a), cos(a)
            sq = (abs(s)**2.5+abs(u)**2.5)**(-1/2.5)
            ring.append(c+Y*(wide*k*s*sq)+Z*(high*k*u*sq))
            # Black lacquer: one long narrow light on each face, and dull where years of hands and stairs have rubbed it.
            shine = 1.15*exp(-((u-.42)/.20)**2)
            tone.append(shine-.25-.55*(u<-.55)+(.35*noise(i*3+j) if t>.86 or .05<t<.12 else 0))
        rings.append(ring); tones.append(tone)
    arm.toned(lambda: arm.loft(rings,lambda i,j: 'lacquer'),np.clip(np.array(tones),-1,1))
    ring_ = lambda x,more,long,paint,tone=.0: arm.toned(lambda: arm.loft([[V((x+d*long,0,curve(x,guard,tip,bend)))+Y*((wide+more*k)*sin(a))+Z*((high+more*k)*cos(a)) for a in (tau*j/18 for j in range(18))]
                                                   for d,k in ((-.5,.2),(-.4,1),(.4,1),(.5,.2))],lambda i,j: paint),lambda q: np.clip(round_tone(q)*.7+tone,-1,1))
    if open_to:
        # The slit, with the pale wood of its inside.
        for way in (-1,1):
            path = []
            for i in range(20):
                x = x0+.8+(x1-x0)*open_to*i/19
                path.append(V((x,way*wide*.52,curve(x,guard,tip,bend)+high*.80)))
            arm.drawn(.25,lambda: arm.toned(lambda: arm.cord(path,[.1]+[.36]*18+[.1],'core',n=8),.1))
    ring_(x0+.5,.35,1.2,'iron')
    for x,paint in bands:
        for d in (-.62,0,.62) if paint=='lemon' else (0,):
            ring_(x+d,.42,.66 if paint=='lemon' else 1.1,paint,.1)
    ring_(x1-1.4,.30,2.6,'iron')
    return arm


def long_sheath():
    return sheath(GUARD,TIP,5.0,1.45,2.35,.46,((GUARD+7.,'lemon'),(GUARD+27.5,'lemon')))


def short_sheath():
    return sheath(SHORT_GUARD,SHORT_TIP,1.2,1.25,1.95,0,((SHORT_GUARD+5.2,'lemon'),))


def seal():
    """The cord that ties the short sword into its scabbard: round the guard, crossed, and knotted. It has not been undone for a long time."""
    knot = Shape()
    for way in (-1,1):
        knot.toned(lambda: knot.cord(smooth([V((SHORT_GUARD-1.4,way*1.15,0)),V((SHORT_GUARD+.1,way*1.7,1.6)),V((SHORT_GUARD+2.6,way*1.65,.3)),V((SHORT_GUARD+4.6,way*1.5,-1.0))]),.40,'lemon',n=7),.1)
        knot.toned(lambda: knot.cord(smooth([V((SHORT_GUARD-1.4,way*1.15,.2)),V((SHORT_GUARD+.1,way*1.7,-1.6)),V((SHORT_GUARD+2.6,way*1.65,-.2)),V((SHORT_GUARD+4.6,way*1.5,1.2))]),.40,'lemon',n=7),-.1)
    return knot


# ---- the costume ---------------------------------------------------------------------------------------------------
CORDS, LINKS = 20, 7            # the simulated cords of one leg of the hakama
COLUMNS, ROWS = 120, 36         # and its drawn mesh
FRONT, BACK = .17, .83          # where on its drawing the front and the back of the leg are: between them it is the outside


def rounded(count, fine):
    """Weights that read count points on a ring as a smooth closed curve at fine places."""
    w = np.zeros((fine,count))
    for i in range(fine):
        u = i*count/fine
        k, t = int(u), u-int(u)
        for d,v in zip((-1,0,1,2),(-.5*t+t*t-.5*t**3,1-2.5*t*t+1.5*t**3,.5*t+2*t*t-1.5*t**3,-.5*t*t+.5*t**3)):
            w[i,(k+d)%count] += v
    return w


def over(points, out, capsules):
    """How far each point has to go along out to lie outside every limb that is ahead of it that way, also one it has fallen behind (nagi_parts.py)."""
    need = np.zeros(len(points))
    for a,b,r in capsules:
        a, b = np.array(tuple(a)), np.array(tuple(b))
        for t in np.linspace(0,1,max(2,int(np.linalg.norm(b-a)/(r*.35))+1)):
            c = a+(b-a)*t-points
            along = (c*out).sum(1)
            inside = r*r-((c*c).sum(1)-along**2)
            need = np.maximum(need,np.where(inside>0,along+np.sqrt(np.maximum(0,inside)),0))
    return need


def round_leg(s):
    """Degrees round the leg from ahead, outward, at a place across the drawing of the hakama."""
    s = (s-FRONT)%1
    return 180*s/(BACK-FRONT) if s<BACK-FRONT else 180+180*(s-(BACK-FRONT))/(1-BACK+FRONT)


def ease(t):
    t = min(1,max(0,t))
    return t*t*(3-2*t)


SLACK = 2.       # mm that cloth between two exposures may be off its place, over what the simulation allows
LEASHED = []


class SomaCostume(ShizuneCostume):
    legs, shins = 1.17, 1.10        # long legs, and a small head on them

    def __init__(self, rig, body, emission, who):
        self.outer, self.hand_axes, self.fields = {}, {}, None
        ArmorCostume.__init__(self,rig,body,emission,who)
        self.dye = dict(red='glove',plate='glove',rose='glovelit',knuckle='glovelit')      # what Raikon's hand is painted with
        for name,index in self.paint.items():
            if name in TONES:
                self.cel(self.materials[index],PAINT[name],*TONES[name])
        # The cloth is drawn in its light: the paint itself is a little under it, and only what stands out catches it.
        self.cel = lambda material,paint,deep,shade,light,says=None: ShizuneCostume.cel(material,(223,213,165),(117,104,68),(155,142,97),(255,255,255),says)
        self.printed(self.materials[self.paint['hakama']],'soma_hakama.png','soma_hakama.png')
        self.printed(self.materials[self.paint['kosode']],'soma_kosode.png','soma_sleeve.png')
        del self.cel
        self.edge_line = self.materials[-1]
        shoe = waraji()
        for name,model in (('Mask',face()[0]),('Right boot',shoe),('Left boot',shoe)):
            ob = self.parts[name]
            ob.data.polygons.foreach_set('use_smooth',[True]*len(ob.data.polygons))
            ob.data.set_sharp_from_angle(angle=radians(42))
            ob.modifiers['Ink contour'].thickness = -INNER*self.ink
            self.wash(ob,model.tones)
            self.share(ob,model.ink)
        self.models, self.casts, self.caught = {}, {}, None
        self.weights, self.sheets, self.steel, self.scabbard_way, self.corners = {}, {}, None, None, None
        self.lows, self.turns, self.asides, self.front = {}, {}, {}, None
        self.line = np.array([(x,0,z+curve(x)) for x in np.linspace(BUTT,TIP,40) for z in ((-1.1,1.1) if x<GUARD else (-1.8,1.7))])

    @staticmethod
    def of_coat(name):
        return False

    # ---- fields ----
    def asked(self, clip, frame):
        two = clip.get('stance')=='two'
        own = dict(tied=float(two), saya='gone' if two else 'back')
        found = {name:float(self.read(clip,name,own.get(name) if default is None else default,frame)) for name,default in NUMBERS.items()}
        found['roll'] = float(self.read(clip,'spin',0.,frame))/180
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

    def solve(self, name, path, force, stiffness, drag, bodies=(), floor=None, leash=None):
        """Between two exposures the hem stays round his ankle too. A clip that comes out of his stance has cloth of its first exposure there, on legs that are at the second already."""
        chain = super().solve(name,path,force,stiffness,drag,bodies,floor,leash)
        if self.tween and leash and 'hakama' in name:
            most = [SLACK+leash*i/(len(path)-1) for i in range(len(path))]
            LEASHED.append((name,max((p-q).length-m for p,q,m in zip(chain,path,most))))
            chain = [q+(p-q)*min(1,m/max(1e-6,(p-q).length)) for p,q,m in zip(chain,path,most)]
        return chain

    # ---- a drawing ----
    def step(self, frame, travel, cuffs, draw):
        hip = self.position('Hips')
        speed, spin = self.advance(hip+travel,self.frame('Hips')@X)
        self.now = frame
        self.settle_fields(frame)
        self.strength = self.blow(frame)
        self.stack = self.sections()
        self.legs_now = {side:[self.position(side+n) for n in ('UpLeg','Leg','Foot')] for side in SIDES}
        cloth = [self.hakama(side,frame,travel,speed,spin,draw) for side in SIDES]
        if draw:
            self.front = Screen(np.concatenate([c.reshape(-1,3) for c in cloth]+[self.wall(np.linspace(.3,5.2,24),range(0,360,8),1.9).reshape(-1,3)]))
        self.arms_now = self.reach_arms(frame)
        self.put_away(draw)
        for side in SIDES:
            self.sleeve(side,frame,travel,speed,spin,draw)
        self.tail(frame,travel,speed,spin,draw)
        self.cords(frame,travel,speed,spin,draw)
        self.knot(frame,travel,speed,spin,draw)
        if not draw:
            return
        self.trunk()
        for side in SIDES:
            self.arm(side)
        at, q = self.position('Head'), self.frame('Head')
        for name,make in (('Hair',hair),('Locks',locks),('Brow',brow)):
            self.rigid(name,'Head',make,at+q@self.skull,q.to_matrix(),INNER if name!='Brow' else 0)
        for name,bone in (('Mask','Head'),('Right boot','RightFoot'),('Left boot','LeftFoot')):
            self.contour(name,self.frame(bone).inverted()@X)
        for side in SIDES:
            # Each foot stands as near or as far as the cloth it comes out of.
            ob, bone = self.parts[side+' boot'], self.bone(side+'Foot')
            ob.location = V((0,-bone.bone.length,0))+(self.rig.matrix_world@bone.matrix).to_quaternion().inverted()@X*(.1*self.asides[side])
        for held,name in zip(self.held,('Held weapon','Held off weapon')):
            ob = self.parts[name]
            hull = ob.modifiers['Ink contour']
            if not hull.vertex_group:
                self.share(ob,held.solid.ink)
                self.wash(ob,held.solid.tones)
                ob.data.polygons.foreach_set('use_smooth',[True]*len(ob.data.polygons))
                ob.data.set_sharp_from_angle(angle=radians(30))
            hull.thickness = -INNER*self.ink
            self.contour(name,self.turns[held.side].transposed()@X)
            ob.hide_render = held.at=='none'
        for key,ob in self.outer.items():
            ob.hide_render = self.parts[key[:-8]].hide_render
        self.eyes.hide_render = not self.clip.get('wake',-1e9)<=frame<self.clip.get('dies',1e9)
        self.eye_facing = (q@Y).x>-.3
        near = -1 if (q@X).x>=0 else 1
        self.eye = (at+q@(self.skull+on_face(3.6,6.4,near)))*.001

    def measure(self):
        """The feet are measured where they are, not where the last drawing put them for the sake of what covers what."""
        for side in SIDES:
            self.parts[side+' boot'].location = (0,-self.bone(side+'Foot').bone.length,0)
        bpy.context.view_layer.update()
        return super().measure()

    # ---- trunk ----
    def sections(self):
        hips, low, mid, high = (self.frame(n) for n in ('Hips','Spine','Spine1','Spine2'))
        a, b, c, d, neck = (self.position(n) for n in ('Hips','Spine','Spine1','Spine2','Neck'))
        # Centre, frame, half width, front, back: slim, with a flat breast and shoulders a little broader than his hips.
        return [(a+hips@V((0,0,-1.5)),hips,5.7,4.9,5.5), (a.lerp(b,.75),low,5.0,4.3,4.5), (c,mid,5.6,4.8,4.9),
                (d,high,7.4,5.7,5.6), (d.lerp(neck,.5),high,8.0,5.1,5.9), (d.lerp(neck,.86),high,5.1,3.6,4.8),
                (neck+high@V((0,0,1.0)),high,2.9,2.7,3.2)]

    def bands(self, solid, path, lift, wide, paint, sign, tone):
        """A flat band laid along a line of (k, degrees) on his trunk."""
        rings = []
        for i,p in enumerate(path):
            a, b = path[max(0,i-1)], path[min(len(path)-1,i+1)]
            here = self.at(p.x,p.y*40,lift)
            on = (self.at(b.x,b.y*40,lift)-self.at(a.x,a.y*40,lift)).normalized()
            out = (self.at(p.x,p.y*40,lift+1)-here).normalized()
            across = out.cross(on).normalized()*(-sign)
            rings.append([here-out*.5,here+out*.40,here+across*wide*.5+out*.55,here+across*wide+out*.40,here+across*wide-out*.5])
        solid.toned(lambda: solid.loft(rings,lambda i,j: paint),np.array([tone]*len(rings)))

    def trunk(self):
        degs, ks = 180-np.arange(73)*5., np.linspace(.4,5.75,40)
        # The cloth sits loose over the belt and is drawn smooth over the breast.
        lift = np.interp(ks,[.4,1.5,1.95,2.4,3.2,4.4,5.75],[.6,.8,1.7,1.75,1.35,1.05,.65])[:,None]
        d = np.radians(degs)[None,:]
        above = np.clip((ks[:,None]-1.7)/.25,0,1)
        # Folds: short ones that come up out of the belt, and long ones from the armpit down to it.
        up = np.sin(d*9+.8+.5*np.sin(d*4))*np.exp(-((ks[:,None]-1.9)/.75)**2)
        slant = np.sin(np.abs(d)*5.5-ks[:,None]*2.9+.6)*np.exp(-((ks[:,None]-3.2)/1.0)**2)*np.clip(np.abs(np.sin(d))*1.4-.2,0,1)
        relief = (.55*up+.45*slant)*above
        tone = np.clip(.85*up+.70*slant+.20-.30*(np.abs(np.degrees(d))>120),-1,1)
        places = np.zeros((40,73,3))
        places[...,0], places[...,1] = (np.arange(73)/72)[None,:], (1-(5.75-ks)/5.35)[:,None]
        self.painted('Kosode','Spine1',self.wall(ks,degs,lift+relief),'kosode',tone,places)
        # The lemon collar, crossed over his breast, and a dark one a finger inside it.
        bands = Shape()
        for lift_,inside,paint,wide in ((1.25,-1.15,'soot',1.7),(1.75,0.,'lemon',2.15)):
            for sign in (1,-1):
                path = [(5.95,sign*150),(5.85,sign*110),(5.6,sign*74),(5.1,sign*47),(4.5,sign*31),(3.9,sign*18),(3.3,sign*5),(2.7,sign*-8),(1.7,sign*-23)]
                path = path if sign<0 else path[:-2]
                path = smooth([V((k,g/40,0)) for k,g in path])
                more = lift_+(.30 if sign<0 else 0)
                if inside:
                    path = [V((p.x+.12,p.y-sign*.13,0)) for p in path]
                self.bands(bands,path,more,wide,paint,sign,[-.6,-.2,.28,.05,-.6])
        self.articulated('Collars','Spine1',bands)
        # The seat: what closes the two legs of the hakama above the crotch, however he bends.
        q_, hip = self.frame('Hips'), self.position('Hips')
        low = [[tuple(hip+q_@V((w*sin(radians(g)),-(e*cos(radians(g))-.4),z))) for g in range(180,-180,-10)] for z,w,e in ((-3.,6.0,5.6),(-5.5,5.2,5.0),(-7.5,3.2,3.4))]
        self.painted('Seat','Hips',np.concatenate([self.wall([1.0,.4],range(180,-180,-10),1.0),np.array(low)]),'plain',-.35,None,0)
        # The belt: soot, wound twice, and over it the two flat bands of the hakama.
        degs = np.arange(48)*360/48
        ks = [.72,.78,1.0,1.28,1.32,1.6,1.8,1.86]
        lifts = np.array([.6,1.9,2.05,2.05,1.85,2.0,1.8,.9])
        self.painted('Obi','Hips',self.wall(ks,degs,np.repeat(lifts[:,None],48,1)),'soot',np.array([[(-.5,-.1,.25,.05,-.9,.25,.0,-.5)[i]+.12*sin(j*1.3) for j in range(48)] for i in range(8)]))
        ties = Shape()
        for k0,k1,out in ((.66,1.02,2.45),(1.36,1.62,2.35)):
            rings = [[self.at(k,g,out+o) for k,o in ((k0,-.6),(k0,.1),((k0+k1)/2,.3),(k1,.1),(k1,-.6))] for g in range(0,360,8)]
            ties.toned(lambda: ties.loft(rings,lambda i,j: 'plain',True),np.array([[-.5,-.05,.38,.12,-.5]]*len(rings)))
        # The stiff board at the small of his back.
        board = lambda k,g,o: self.at(k,180+g,o)
        rows = [[board(k,-w,o-1),board(k,-w,o),board(k,0,o+.4),board(k,w,o),board(k,w,o-1)] for k,w,o in ((.75,40,2.6),(1.2,38,2.7),(1.7,32,2.4),(2.12,25,1.9),(2.2,21,1.2))]
        ties.toned(lambda: ties.loft(rows,lambda i,j: 'plain'),np.array([[-.3,.2,.45,.2,-.3]]*5))
        self.articulated('Ties','Hips',ties)
        neck, head, q, chest = self.position('Neck'), self.position('Head'), self.frame('Head'), self.frame('Spine2')
        top = head+q@(self.skull+V((0,1.3,2.4)))
        stations = [(neck-chest@Z*2.2+chest@Y*.4,4.0,3.6),(neck-chest@Z*.6+chest@Y*.4,3.0,3.0),(neck.lerp(top,.35),2.65,2.8),(neck.lerp(top,.7),2.6,2.8),(top,2.8,3.0),(top+q@Z*2.4,3.0,3.4)]
        n = 26
        rings = [[tuple(c+chest@V((w*sin(a),-e*cos(a),0))) for a in (tau*j/n for j in range(n))] for c,w,e in stations]
        cords = np.array([[.85*exp(-((abs((360*j/n+180)%360-180)-(44+12*i))/14)**2)-.35 for j in range(n)] for i in range(6)])
        self.painted('Throat','Neck',rings,'skin',cords)

    # ---- the hakama ----
    def limbs_of(self, side, more=0.):
        size = self.who['limbs']['thigh']
        top, knee, ankle = self.legs_now[side]
        return [(top.lerp(knee,.12),knee,size*1.02+more),(knee,knee.lerp(ankle,.5),size*.92+more),(knee.lerp(ankle,.45),ankle,size*.74+more)]

    def hakama(self, side, frame, travel, speed, spin, draw):
        """One leg of it. Every cord hangs straight from the belt, or from the crotch, to the hem round his ankle; the leg pushes it out."""
        q, hip, sign = self.frame('Hips'), self.position('Hips'), -1 if side=='Right' else 1
        top, knee, ankle = self.legs_now[side]
        others = self.legs_now['Left' if side=='Right' else 'Right']
        down, lying = self.fall()
        blow, aloft = self.strength, self.fields['air']>.5
        speed = speed/(1+.8*abs(speed))
        shin, toe = (ankle-knee).normalized(), (self.position(side+'ToeBase')-ankle).normalized()
        stride = hypot(ankle.x-others[2].x,ankle.y-others[2].y)
        # The hem lies round the ankle, square to a line between the shin and the plumb.
        axis = shin.lerp(-Z,max(.96*min(1,max(0,(-shin.z-.08)*6)),.98*ease((-toe.y-.1)/.5))).normalized()       # level with the deck, unless he kneels: a foot that stands on its sole keeps the hem level, however low the knee behind it
        first = (q@-Y).lerp(-Y,.5)
        first = V((first.x,first.y,0)).normalized() if hypot(first.x,first.y)>.1 else -Y
        across = q@X*sign
        ahead = (-Z).rotation_difference(axis)@first            # the shin's front: down, for one who kneels
        ahead = (ahead-axis*ahead.dot(axis)).normalized()
        aside = axis.cross(ahead)
        aside = aside if aside.dot(q@X)*sign>=0 else -aside
        size = 5.6+.085*min(stride,46)
        middle = ankle+axis*2.5
        limbs = self.limbs_of(side,.9)
        chains = []
        for c in range(CORDS):
            s = c/CORDS
            deg = round_leg(s)
            a = radians(deg)
            if deg<=180:
                root = self.at(1.02,sign*deg,1.2)
            else:
                root = hip+q@V((sign*.5,4.4*cos(pi*(deg-180)/180),-5.2))
            out = (ahead*cos(a)+aside*sin(a)).normalized()
            behind = max(0,-cos(a))
            end = middle+out*(size*(1+.24*behind)*(1-.6*max(0,out.z)))        # over a shin that lies the cloth lies too
            t = np.linspace(0,1,LINKS+1)[:,None]
            line = np.array(tuple(root))*(1-t)+np.array(tuple(end))*t
            level = hypot(end.x-root.x,end.y-root.y)
            line[:,2] -= (.13*level*4*t*(1-t))[:,0]
            # What moves it: the wind and his own speed carry the free cloth back, a turn throws it out.
            gust = (.6+2.0*min(1.,abs(blow)))*(self.wave(frame,.21,c*.5)+.4*self.wave(frame,.37,c*1.0))
            free = t[:,0]**1.6
            line[:,1] += free*(6.*blow/(1+.4*abs(blow))*(.35+.65*behind)+4.*speed+gust)*(1-.6*lying)
            line += np.array(tuple(out))[None,:]*(free*7.*spin*(1-lying))[:,None]
            line[:,2] += free*(1.6*blow+1.2*spin)
            # The leg pushes it square to itself: what lies along a thigh is lifted off it and not shoved down its length.
            plain = (first*cos(a)+(across-first*across.dot(first)).normalized()*sin(a)).normalized()
            off = [((-Z).rotation_difference((knee-top).normalized())@plain+plain).normalized(), ((-Z).rotation_difference(shin)@plain).normalized()]
            if shin.dot((knee-top).normalized())<-.3:
                off = [plain,out]           # he kneels: from the belt it goes out over the knee, and down behind it
            ways = np.array([tuple(off[0].lerp(off[1],ease(k/LINKS)).normalized()) if off[0].dot(off[1])>-.9 else tuple(off[1]) for k in range(LINKS+1)])
            need = np.minimum(over(line,ways,limbs),30)
            need[0] = 0
            for i in range(LINKS-1,0,-1):
                need[i] = max(need[i],need[i+1]*.70)
            for i in range(1,LINKS+1):
                need[i] = max(need[i],need[i-1]*.55)
            line = line+ways*need[:,None]
            if not aloft:
                line[:,2] = np.maximum(line[:,2],1.1)
            guide = [V(p)+travel for p in line]
            moved = [(x+travel,y+travel,r) for x,y,r in limbs]
            chains.append(self.solve(f'{side} hakama {c}',guide,V((0,.02+.10*speed,-.05)),.34,.70,moved,None if aloft else .8,leash=3.2))
        if not draw:
            return None
        p = np.array([[tuple(v) for v in chain] for chain in chains])-np.array(tuple(travel))
        if 'hakama' not in self.weights:
            self.weights['hakama'] = rounded(CORDS,COLUMNS), catmull(LINKS+1,ROWS)
            s = np.arange(COLUMNS)/COLUMNS
            # Knife pleats: behind each pressed line the cloth stands out, and slopes down to the next.
            lines = np.array(sorted(PLEATS))
            before = np.searchsorted(lines,s,side='right')-1
            start = np.where(before>=0,lines[np.maximum(before,0)],lines[-1]-1)
            stop = np.where(before+1<len(lines),lines[np.minimum(before+1,len(lines)-1)],lines[0]+1)
            part = (s-start)/(stop-start)
            v = np.linspace(0,1,ROWS)
            deep = np.clip(.35+.9*v,0,1.15)[None,:]
            relief = ((1-part)**1.2)[:,None]*deep*1.25+.30*np.sin(s[:,None]*tau*9+v[None,:]*2)*deep
            tone = np.where(part<.18,.68,np.where(part<.70,.12,-.34))[:,None]*np.clip(.5+v,0,1)[None,:]+.16*np.sin(s[:,None]*tau*5+v[None,:]*4.2)
            self.weights['pleats'] = relief, np.clip(tone,-1,1)
        a, b = self.weights['hakama']
        relief, tone = self.weights['pleats']
        grid = np.tensordot(b,np.tensordot(a,p,axes=(1,0)),axes=(1,1)).transpose(1,0,2)        # round, down
        around = np.concatenate([grid[-1:],grid,grid[:1]])
        way = np.cross((around[2:]-around[:-2])/2,np.gradient(grid,axis=1))
        way /= np.maximum(1e-6,np.linalg.norm(way,axis=2,keepdims=True))
        if ((grid-grid.mean(0,keepdims=True))*way).sum()<0:
            way = -way
        outer = grid+way*relief[...,None]
        # Which leg is nearer to us: from the belt down it is brought forward, and the other one taken back, so that neither cuts the other.
        near = max(-1,min(1,((knee.x+top.x*2)-(others[1].x+others[0].x*2))/9))
        self.asides[side] = 9.*near
        outer[...,0] += 9.*near*np.clip((np.linspace(0,1,ROWS)-.02)/.14,0,1)[None,:]
        inner = outer-way*1.0
        inner[...,2] = np.maximum(inner[...,2],outer[...,2])
        rings = np.concatenate([outer.transpose(1,0,2),inner.transpose(1,0,2)[::-1][:6]])
        wash = np.concatenate([tone.T,np.full((6,COLUMNS),-.55)])
        places = np.zeros((*wash.shape,3))
        places[...,0] = (np.arange(COLUMNS)/COLUMNS)[None,:]
        places[...,1] = np.concatenate([1-np.linspace(0,1,ROWS),np.zeros(6)])[:,None]
        self.painted(side+' hakama',side+'UpLeg',self.on_deck(rings,.6),lambda i,j: 'hakama' if i<ROWS-1 else 'lining',wash,places)
        return outer

    # ---- the swords ----
    def turned_to(self, aim, yaw, roll=0.):
        aim, flat = radians(aim), radial(-radians(yaw))
        on, up = flat*cos(aim)+Z*sin(aim), Z*cos(aim)-flat*sin(aim)
        return Matrix((on,up.cross(on),up)).transposed()@Matrix.Rotation(pi*roll,3,'X')

    def cleared(self, name, points, aim, yaw, height, slide=0., roll=0.):
        """The axes of a sword held at that height, tipped up until it rests on the deck, and how far the hand must still be lifted."""
        if name not in self.lows:
            p = np.array([tuple(v) for v in points])
            ways = [(cos(a)*cos(b),sin(b),sin(a)*cos(b)) for a in (tau*k/20 for k in range(20)) for b in (-.9,-.4,0,.4,.9)]
            self.lows[name] = p[sorted({int((p@np.array(w)).argmax()) for w in ways})]
        corners = self.lows[name]+np.array((slide,0,0))
        lowest = lambda: (lambda z: (z.min()+height-.6*self.ink,corners[z.argmin(),0]))(corners@np.array(self.turned_to(aim,yaw,roll))[2])
        if self.fields['air']>=.5:
            return self.turned_to(aim,yaw,roll), 0.
        for _ in range(90):
            off, end = lowest()
            if off>=-.01:
                break
            aim += (1 if cos(radians(aim))>=0 else -1)*(1 if end>0 else -1)
        return self.turned_to(aim,yaw,roll), max(0,-lowest()[0])

    def carried(self):
        """The long scabbard: where the guard of the sword in it is, and its axes. On his back it runs from over his right shoulder down behind his left heel."""
        q = self.frame('Spine2')
        if self.fields['saya']=='left':
            return None
        mouth = self.position('Neck')+q@V((-2.4,10.2,4.0))
        out = radians(17.5+self.fields['kick'])
        along = (q@V((.13,sin(out),-cos(out)))).normalized()
        long = TIP+3-GUARD
        for _ in range(60):
            if (mouth+along*long).z>2.4 or self.fields['air']>.5:
                break
            along = (along+Z*.06+Y*.02).normalized()
        # Whoever lies on his back has it beside him on the deck and not under him.
        flat = ease(1-abs((q@Z).z)/.55)*ease((-(q@Y).z-.2)/.4)*(self.fields['air']<=.5)
        if flat>0:
            along = along.lerp(V((0,(q@-Z).y,.02)).normalized(),flat).normalized()
            mouth = mouth.lerp(V((mouth.x+16.,mouth.y,4.2)),flat)
        up = q@-Y
        up = (up-along*up.dot(along)).normalized()
        turn = Matrix((along,up.cross(along),up)).transposed()
        return mouth-along*GUARD, turn

    def put_away(self, draw):
        """Both scabbards, and whichever sword is in its own."""
        long, short = self.held
        scale = self.rig.matrix_world.to_scale()
        where = self.fields['saya']
        if where=='left':
            hand = self.arms_now['Left'][2]
            turn, lift = self.cleared('scabbard',[V((x,0,z)) for x in (GUARD,TIP+3) for z in (-2.6,7.6)],self.fields['saya_aim'],0,hand.z,-GUARD-9.)
            self.scabbard_way = turn@X
            at = hand+Z*lift-turn@X*(GUARD+9.)
        else:
            at, turn = self.carried()
        if long.at=='hand' and self.fields['sheath']>.5:
            turn = self.turn_now
            at = self.arms_now['Right'][2]+turn@X*self.fields['slide']
        self.saya_now = at, turn
        if long.at!='hand':
            if self.fields['laid']>.5:
                turn_, at_ = self.turned_to(180.,0,1.), self.position('Hips')+V((-26.,-36.,0))
                at_.z = 3.2
            else:
                turn_, at_ = turn, at
            long.world = Matrix.LocRotScale(at_/1000,turn_.to_quaternion(),scale)
            self.turns['Right'] = self.turn_now = turn_
        # The short one: in his belt at the left hip, the grip ahead.
        q, hip = self.frame('Hips'), self.position('Hips')
        along = (q@V((.30,.80,-.52))).normalized()
        base = hip+q@V((4.6,-6.4,5.4))
        for _ in range(40):
            if (base+along*SHORT_TIP).z>2:
                break
            along = (along+Z*.08).normalized()
        up = Z-along*along.z
        up = up.normalized() if up.length>.1 else q@-Y
        in_belt = Matrix((along,up.cross(along),up)).transposed()
        if short.at!='hand':
            short.world = Matrix.LocRotScale(base/1000,in_belt.to_quaternion(),scale)
            self.turns['Left'] = in_belt
        if not draw:
            return
        self.rigid('Scabbard','Spine2',long_sheath,at,turn)
        self.parts['Scabbard'].hide_render = where=='gone'
        self.rigid('Short scabbard','Hips',short_sheath,base,in_belt)
        self.rigid('Seal','Hips',seal,base,in_belt)
        self.parts['Seal'].hide_render = short.at!='back' or self.fields['tied']>.5

    def room(self, points):
        """How far toward the camera the odachi must be held to pass outside all he wears, mm."""
        head, q = self.position('Head'), self.frame('Head')
        shell = np.array([tuple(head+q@(self.skull+on_skull(V((sin(a)*cos(b),-cos(a)*cos(b),sin(b))),1.4))) for a in (tau*i/16 for i in range(16)) for b in (-.5,0,.5,1.1)])
        need = 0
        if self.front is not None:
            need = max(need,float(self.front.need(points,True,1.4).max()))
        aside = np.sqrt(((points[:,None,1:]-shell[None,:,1:])**2).sum(2))
        need = max(need,((points[:,0][:,None]-shell[None,:,0]+2.6)*np.clip(2.2-aside/2.6,0,1)).max())
        return min(40,max(0,need))

    def reach_arms(self, frame):
        long, short = self.held
        f, scale = self.fields, self.rig.matrix_world.to_scale()
        chest = self.frame('Spine2')
        out = {}
        self.turn_now = Matrix.Identity(3)
        long.world = short.world = None
        for side in ('Right','Left'):
            sign = -1 if side=='Right' else 1
            joint, bend, hand = self.position(side+'Arm'), self.position(side+'ForeArm'), self.grip(side)
            shift = chest@V((.6*sign,.2,-.2))+Z*(3.0*max(0,(bend-joint).normalized().z))     # a raised arm takes the shoulder up with it
            shoulder, haft = joint+shift, None
            upper, lower = (bend-joint).length*1.09, (hand-bend).length*1.07
            if side=='Right' and long.at=='hand':
                hand = self.beside(side,hand,9.6,8.2)
                turn, lift = self.cleared('odachi',long.solid.vertices,long.aim,long.yaw,hand.z,f['slide'],f['roll'])
                hand = hand+Z*lift
                spine = (self.line+np.array((f['slide'],0,0)))@np.array(turn).T
                hand.x -= self.room(spine+np.array(tuple(hand)))
                self.turn_now, haft = turn, turn@X
                self.turns['Right'] = turn
                self.steel = spine+np.array(tuple(hand))
                long.world = Matrix.LocRotScale((hand+haft*f['slide'])/1000,turn.to_quaternion(),scale)
            elif side=='Left' and short.at=='hand':
                hand = self.beside(side,hand,9.6,8.2)
                turn, lift = self.cleared('kodachi',short.solid.vertices,short.aim,short.yaw,hand.z)
                hand = hand+Z*lift
                haft = turn@X
                self.turns['Left'] = turn
                short.world = Matrix.LocRotScale(hand/1000,turn.to_quaternion(),scale)
            elif side=='Left' and f['saya']!='left' and f['hands']=='both' and long.at=='hand':
                right, blade = out['Right'][2], out['Right'][3]
                near, far = long.spec['hold']
                want = max(near,min(far,(hand-right).dot(blade)))
                spots = sorted((near+(far-near)*i/14 for i in range(15)),key=lambda d:abs(d-want))
                spot = next((d for d in spots if V((0,*(right+blade*d-shoulder).yz)).length<=(upper+lower)*1.02),None)
                if spot is not None:
                    hand, haft = right+blade*spot, blade
            if side=='Right' and long.at!='hand' and f['right']=='grip' and f['saya']=='back':
                at, turn = self.carried()
                hand, haft = at, turn@X
                bend = shoulder+(self.frame('Spine2')@V((-.6,-.5,.8)))*18.
            if haft is None:
                hand = self.beside(side,hand,9.6,8.2)
                if side=='Left' and f['saya']=='left':
                    haft = self.turned_to(f['saya_aim'],0)@X
            elbow = self.bent(shoulder,bend+shift*.5+chest@V((1.2*sign,0,0)),hand,upper,lower)
            if side=='Right' and haft is None and self.front is not None:
                # An empty hand hangs before his clothes and not in them.
                spots = np.array([tuple(p) for p in (hand,hand+V((0,2,-3)),hand+V((0,-2,-3)),hand+V((0,0,-5)),elbow.lerp(hand,.7))])
                hand = hand-X*min(30,float(self.front.need(spots,True,3.2).max()))
            out[side] = shoulder, elbow, hand, haft
        return out

    # ---- the sleeves ----
    def sleeve(self, side, frame, travel, speed, spin, draw):
        """A plain straight sleeve that ends over the wrist and hangs a hand's breadth under the arm. The cord draws it up over the elbow."""
        shoulder, elbow, hand, _ = self.arms_now[side]
        q, sign, tied = self.frame('Spine2'), -1 if side=='Right' else 1, ease(self.fields['tied'])
        inside = shoulder-q@X*(sign*2.8)+q@Z*.3
        raised = max(0,(hand-elbow).normalized().z)
        long = elbow.lerp(hand,.62-.36*raised**1.5)
        mouth = long.lerp(shoulder.lerp(elbow,.90),tied)
        bend = elbow.lerp(shoulder.lerp(elbow,.72),tied)
        path = smooth(smooth([inside,shoulder,shoulder.lerp(bend,.45),shoulder.lerp(bend,.84),bend.lerp(mouth,.10),bend.lerp(mouth,.55),mouth]))
        arc = np.array([tuple(p) for p in path])
        far = np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(arc,axis=0),axis=1))])
        place = lambda t: np.array([np.interp(t*far[-1],far,arc[:,k]) for k in range(3)])
        low = (mouth-bend).normalized()
        down = -Z
        hang = (down-low*(down.dot(low)*(.80-.45*raised))+Y*(.12+.30*max(0,down.dot(low))+.8*raised)).normalized()
        deep, links = 9.5*(1-tied)+3.2*tied, 3
        guide = [mouth+travel]
        for i in range(links):
            t = (i+.5)/links
            gust = (.04+.22*self.strength)*self.wave(frame,.23,(0 if sign<0 else 1.6)-2.6*t)
            aim = hang.lerp(down,(.25+.5*t)*(1-.45*raised))+Y*((.45*self.strength+.55*speed)*t+gust*t)+Z*(.2*spin*t)
            guide.append(guide[-1]+aim.normalized()*(deep/links))
        chain = self.solve(side+' sleeve bag',guide,V((0,.02+.16*speed,-.10)),.26,.74,(),.8,leash=7)
        if not draw:
            return
        bag = np.array([tuple(p-chain[0]) for p in chain])
        count, m, arch = 30, 11, 9
        drop = [(0,.04),(.2,.20),(.45,.42),(.7,.74),(1,1.)]
        reach = [(0,3.7),(.14,3.7),(.4,3.3),(.7,2.95),(1,2.8)]
        ts = np.linspace(0,1,count)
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
            # Drawn up, it lies round his arm in rings.
            r = r+tied*(.55*sin(t*21)*min(1,t*4)+.35)
            run = np.stack([np.interp(np.linspace(0,1,m)*links,range(links+1),bag[:,k]) for k in range(3)],1)*d
            own = min(1,d/.5)
            run = run*own-up*(np.linalg.norm(run,axis=1)[:,None]*(1-own))
            s = np.linspace(0,1,m)
            half = (r*(1-.66*s**.8)+.5*np.sin(pi*s)*d*(1+.5*np.sin(t*9+2)))[:,None]
            half = np.maximum(.35,half-thin*.4)
            top = [c+(n*cos(w)+up*sin(w))*r for w in np.linspace(0,pi,arch+2)[1:-1]]
            return np.concatenate([(c+run+n*half)[::-1],np.array(top),c+run-n*half])
        within = (1.,.965,.93,.89)
        rings = [ring(t) for t in ts]+[ring(t,.5+.35*(1-t)/.15,.05+.06*(1-t)/.15) for t in within]
        if self.front is not None:
            # In front of him or behind him as a whole, by the side the arm is on; at the shoulder it grows out of his breast.
            front = side=='Right' and (q@X).x>-.2 or side=='Left' and (q@X).x<-.2 or hand.x<self.position('Spine1').x+1.
            every = np.concatenate([ts,within])
            shift = np.array([self.front.need(np.asarray(r_),front).max() for r_ in rings])*np.clip((every-.20)/.30,0,1)
            for _ in range(4):
                shift[1:count-1] = np.maximum(shift[1:count-1],(shift[:count-2]+shift[2:count])/2)
            shift = np.minimum(shift,30)*(-1 if front else 1)
            rings = [np.asarray(r_)+np.array((d,0,0)) for r_,d in zip(rings,shift)]
            joint, bent, fist, haft = self.arms_now[side]
            self.arms_now[side] = joint, bent+X*float(shift[int(count*.6)]), fist+X*float(shift[count-1]) if haft is None else fist, haft
        n = 2*m+arch
        s = np.concatenate([np.linspace(1,0,m),np.zeros(arch),np.linspace(0,1,m)])
        t_, s_ = np.concatenate([ts,np.ones(len(within))])[:,None], s[None,:]
        places = np.zeros((count+len(within),n,3))
        places[:,:,0], places[:,:,1], places[:,:,2] = t_, 1-s_, 1
        fold = .55*np.sin(s_*6.5-t_*10+1.2)*np.clip(t_*2.2-.5,0,1)*np.clip(s_*2.5+.25,0,1)+.35*np.sin(t_*30+s_*5)*np.exp(-((t_-.58)/.12)**2)
        lit = np.concatenate([np.full(m,.0),.28*np.sin(np.linspace(0,pi,arch)),np.full(m,.0)])[None,:]
        wash = np.clip(fold*.8+lit-.22*s_+.08,-1,1)
        gathered = np.clip(.9*np.sin(t_*21+.6+s_*1.5)*np.clip(t_*4,0,1)+.05,-1,1)
        wash = wash+(gathered-wash)*tied
        wash[count:] = -.6
        name = side+' sleeve'
        self.painted(name,side+'Arm',rings,lambda i,j: 'kosode' if i<count-1 else 'lining',wash,places)
        self.wash(self.parts[name],wash.ravel())

    # ---- arms ----
    def arm(self, side):
        """Bare, black and lean, a strip of dark cloth wound from the wrist half way to the elbow."""
        _, elbow, hand, haft = self.arms_now[side]
        low = (hand-elbow).normalized()
        # In a long sleeve only what comes out of it, so that no elbow shows through the cloth.
        first = .0 if self.fields['tied']>.5 else .60
        path = [elbow-low*.8 if first==0 else elbow.lerp(hand,.58)]+[elbow.lerp(hand,first+(.78-first)*t) for t in (.08,.24,.43,.62,.81,1.)]+[hand-low*2.6*HAND]
        self.hose(side+' forearm',side+'ForeArm',path,[1.5,2.1,2.35,2.35,2.15,1.85,1.6,1.45],lambda i,j: 'skin',14)
        tie = Shape()
        u, v = axes(low,X)
        reach = (hand-elbow).length
        for k in range(6):
            d = .44+.07*k if first==0 else .64+.034*k
            c = elbow.lerp(hand,d)
            r = float(np.interp(d,[.4,.6,.85],[2.35,2.02,1.72]))
            tilt = .55
            tie.toned(lambda: tie.cord([c+(u*cos(tau*i/16)+v*sin(tau*i/16))*r+low*(tilt*cos(tau*i/16)) for i in range(16)],reach*.040,'wrap',n=7,loop=True),lambda q: np.tile([-.5,-.1,.35,.5,.35,0,-.4],len(q)//7) if len(q)%7==0 else 0)
        self.articulated(side+' wrap',side+'ForeArm',tie,INNER*.7)
        RaikonCostume.hand(self,side,elbow,hand,haft,low)
        name = side+' hand plate'
        if name in self.parts:
            self.parts[name].hide_render = True

    # ---- hair ----
    def tail(self, frame, travel, speed, spin, draw):
        """His hair below the tie: down his back to the belt in One Cut, and let go in Two Breaths."""
        q, chest = self.frame('Head'), self.frame('Spine2')
        root = self.position('Head')+q@(self.skull+NAPE+V((0,.4,-.3)))+travel
        loose = ease(self.fields['tied'])
        long, links = 33., 7
        neck, hips = self.position('Neck')+travel, self.position('Hips')+travel
        body = [(neck,hips,6.6)]
        guide = [root]
        first = (q@V((0,.8,-.75))).normalized()
        for i in range(links):
            t = (i+.5)/links
            gust = (.05+.35*self.strength)*(self.wave(frame,.24,-3.0*t)+.4*self.wave(frame,.41,-4.5*t))
            aim = first.lerp(-Z,min(1,.25+1.6*t))+Y*(1.5*self.strength*(.4+t)+.9*speed*t+gust*t+.10)+(chest@Y)*.12+Z*(.4*self.strength*t+.25*spin*t)
            guide.append(guide[-1]+aim.normalized()*(long/links))
        chain = self.solve('Tail',guide,V((0,.03+.2*speed,-.10)),.18,.80,body,1.,leash=12)
        if not draw:
            return
        line = np.array([tuple(p-travel) for p in chain])
        fine = catmull(links+1,22)@line
        tied_at, way = V(tuple(fine[0])), V(tuple(fine[2]-fine[0])).normalized()
        fine[:,0] += 13.*(1-loose)*np.clip(np.linspace(0,1,22)*5-.6,0,1)       # behind the scabbard, so that its line stays whole
        along = np.gradient(fine,axis=0)
        along /= np.maximum(1e-6,np.linalg.norm(along,axis=1,keepdims=True))
        wide = np.cross(np.array((1.,0,0)),along)
        wide /= np.maximum(1e-6,np.linalg.norm(wide,axis=1,keepdims=True))
        t = np.linspace(0,1,22)
        model = Shape()
        spread = .5+1.9*loose
        for k,(off,size,much,tone) in enumerate(((0,1.,1.75,.10),(-1.,.93,1.35,-.10),(1.,.90,1.35,.22),(-1.9,.74,.95,.15),(1.8,.80,.95,-.2),(.4,1.10,.9,.3))):
            m = np.clip(t*size,0,1.)*21
            i = np.minimum(m.astype(int),20)
            f = (m-i)[:,None]
            p, w = fine[i]*(1-f)+fine[i+1]*f, wide[i]*(1-f)+wide[i+1]*f
            belly = np.sin(pi*np.minimum(1,t*1.15))**.8*.75+t*spread*.55
            curl = .55*np.sin(t*7+k*1.9)*t
            p = self.on_deck(p+w*(off*belly+curl)[:,None]+np.array((1.,0,0))*((.5*k%1.3)-.6+(.35*off)),1.6)
            girth = np.interp(t,[0,.08,.3,.6,.85,1],[.55,.85,1.,.86,.5,.04])*much*(.72+.36*loose)
            stripes = lambda q,tone=tone: np.clip(tone+.75*np.sin(np.arange(len(q))%8*1.7+np.arange(len(q))//8*.12)+.45*np.exp(-((np.arange(len(q))//8/21-.30)/.09)**2)-.1,-1,1)
            model.toned(lambda: leaf(model,[V(x) for x in p],girth.tolist(),V(tuple(wide[10])),'hair',.55),stripes)
        self.articulated('Tail','Head',model)
        # The tie, wound three times round what goes through it.
        tie = Shape()
        u, v = axes(way,X)
        tie.toned(lambda: tie.cord([tied_at+way*d for d in (-1.2,0,2.,3.4)],[.9,1.35,1.35,1.1],'hair',n=12),-.1)
        for d in (.2,.95,1.7):
            c = tied_at+way*d
            tie.toned(lambda: tie.cord([c+(u*cos(tau*i/14)+v*sin(tau*i/14))*1.5 for i in range(14)],.44,'lemon',n=7,loop=True),.1)
        self.articulated('Tie','Head',tie,INNER*.7)

    # ---- the cord ----
    def cords(self, frame, travel, speed, spin, draw):
        """It carries the scabbard: from over his right shoulder across the breast to the left hip and round. Tied up for the second phase it goes round both shoulders,
        crosses between them, and its two ends fly."""
        tied = self.fields['tied']>.5
        back = self.at(4.15,180,2.4)
        ends = []
        for k,(aside,long) in enumerate(((-1.2,27.),(1.2,36.))):
            root = back+self.frame('Spine2')@V((aside,.6,0))+travel
            guide = [root]
            for i in range(6):
                t = (i+.5)/6
                gust = (.06+.5*self.strength)*(self.wave(frame,.27,k*1.4-3.4*t)+.4*self.wave(frame,.45,k*2.-5*t))
                aim = -Z+Y*(.35+2.1*self.strength*(.5+.5*t)+1.1*speed*t)+Z*(gust*t+(.45+.55*k)*self.strength)+self.frame('Spine2')@Y*.25
                guide.append(guide[-1]+aim.normalized()*(long/6))
            ends.append(self.solve(f'Cord end {k}',guide,V((0,.03+.2*speed,-.08)),.16,.82,[(self.position('Neck')+travel,self.position('Hips')+travel,7.)],1.,leash=13))
        if not draw:
            return
        def run(solid, path, r=.50, loop=False):
            points = smooth(smooth([self.at(k,g,lift) for k,g,lift in path]))
            twist = lambda q: np.clip(.55*np.sin(np.arange(len(q))//7*1.6+np.arange(len(q))%7*.9)+.15,-1,1)
            solid.toned(lambda: solid.cord(points,r,'soot',n=7,loop=loop),twist)
        strap, bound = Shape(), Shape()
        run(strap,[(4.6,-150,2.2),(5.25,-108,1.9),(5.25,-78,2.0),(4.9,-56,2.3),(4.3,-34,2.6),(3.6,-8,2.7),(2.9,20,2.6),(2.3,46,2.6),(1.95,78,2.7),(2.0,112,2.6),(2.3,150,2.4)],.62)
        for sign in (-1,1):
            run(bound,[(4.15,180,2.3),(4.75,sign*146,2.0),(5.2,sign*105,1.7),(5.2,sign*76,1.7),(4.7,sign*60,2.1),(4.1,sign*62,2.4),(3.55,sign*78,2.6),(3.35,sign*104,2.7),(3.6,sign*140,2.6),(4.15,180,2.5)],.58)
        for k,end in enumerate(ends):
            path = [V((p.x,p.y,max(p.z,.9) if self.fields['air']<=.5 else p.z)) for p in smooth([p-travel for p in end])]
            bound.toned(lambda: bound.cord(path,[.55]*(len(path)-3)+[.55,1.0,.8],lambda i,j: 'lemon' if i>=len(path)-3 else 'soot',n=7),lambda q: np.clip(.5*np.sin(np.arange(len(q))//7*1.4)+.1,-1,1))
        for a in (-1,1):
            q = self.frame('Spine2')
            b = self.at(4.15,180,2.8)
            bound.toned(lambda: bound.cord(smooth([b,b+q@V((2.4*a,.8,1.6)),b+q@V((3.4*a,1.0,.2)),b+q@V((1.8*a,.8,-.9)),b]),.46,'soot',n=7),.1)
        for name,solid,shown in (('Strap',strap,not tied and self.fields['saya']=='back'),('Bound cord',bound,tied)):
            self.articulated(name,'Spine2',solid,INNER*.8)
            self.parts[name].hide_render = not shown

    # ---- the knot of the hakama ----
    def knot(self, frame, travel, speed, spin, draw):
        """The one thing on him that took time: the flat cross in front of the belt, its two ends hanging evenly."""
        q = self.frame('Hips')
        c = self.at(1.18,-4,2.9)
        down, lying = self.fall()
        out = (q@-Y)
        limbs = [(a+travel,b+travel,r) for side in SIDES for a,b,r in self.limbs_of(side,1.6)]
        ends = []
        for k,a in enumerate((-1,1)):
            root = c+q@X*(.9*a)-q@Z*1.0+travel
            guide = [root+(down*(i/4)*(12.+1.5*k)+out*(1.0*i/4)+Y*((1.4*speed+1.6*self.strength*self.wave(frame,.3,k*1.3))*i/4)) for i in range(5)]
            ends.append(self.solve(f'Knot end {k}',guide,V((0,.03+.15*speed,-.12)),.2,.8,limbs,1.,leash=6))
        if not draw:
            return
        knot = Shape()
        x, z = q@X, q@Z
        # A folded bar across, a folded bar down over it.
        bar = lambda u,v,w,h,o: [[c+u*(w*s)+v*(h*t_)+out*(o+d) for t_,d in ((-1,-.5),(-1,.35),(0,.6),(1,.35),(1,-.5))] for s in (-1,-.9,-.5,0,.5,.9,1)]
        knot.toned(lambda: knot.loft(bar(x,z,4.3,1.0,.2),lambda i,j: 'plain'),np.array([[-.5,-.1,.4,.15,-.5]]*7))
        knot.toned(lambda: knot.loft(bar(z,-x,2.6,1.0,.9),lambda i,j: 'plain'),np.array([[-.5,.1,.55,.2,-.5]]*7))
        shift = self.front.need(np.array([[tuple(p-travel) for p in e] for e in ends]),True,1.2) if self.front is not None else np.zeros((2,5))
        for k,end in enumerate(ends):
            path = smooth([p-travel-X*float(min(24,shift[k,i])) for i,p in enumerate(end)])
            rings = []
            for i,p in enumerate(path):
                on = (path[min(i+1,len(path)-1)]-path[max(0,i-1)]).normalized()
                u = (x-on*x.dot(on)).normalized()
                f = u.cross(on)
                f = f if f.dot(out)>0 else -f
                rings.append([p+u*(1.05*s)+f*d for s,d in ((-1,-.2),(-1,.2),(0,.35),(1,.2),(1,-.2))])
            knot.toned(lambda: knot.loft(rings,lambda i,j: 'plain'),np.array([[-.4,.0,.4,.1,-.4]]*len(rings)))
        self.articulated('Knot','Hips',knot)
        for name in ('Knot','Strap','Bound cord'):
            self.parts[name].visible_shadow = False        # what is as thin as this throws no shadow on the cloth

    def anchors(self):
        q, root = self.frame('Head'), self.position('Head')
        near = -1 if (q@X).x>=0 else 1
        arms = {name+side[0]:self.arms_now[side][k]/1000 for side in SIDES for name,k in (('elbow',1),('hand',2))}
        at, turn = self.saya_now
        return dict(eyes=(root+q@(self.skull+on_face(3.6,6.4,near,.3)))/1000, scabbard=(at+turn@(X*GUARD))/1000, **arms)
