"""Utsushi's models and costume: two faces under one hood, a bell sleeve, a robe of six petals over loose trousers, a rounded train and two crescent blades.
Needs Blender. Millimetres, upright: +X the fighter's left, -Y ahead, +Z up.

Clip fields read here beside those of moves.py. Each takes one value, or one per exposure, eased between them:
  face      degrees the two faces have gone round under the hood: 0 the smiling one looks ahead, 180 the lean one does, 90 the smiling one looks at the
            camera, 270 the lean one. The hood and its bun stay where they are, so the head seems to turn on the inside, and the cords follow the seam
            between the faces. Whole turns are fine
            (0 to 540 is one and a half). Clips named <clip>@borrowed or with stance='borrowed' have 180 without asking (utsushi.py).
            The face that looks ahead has its eyes wide open, the other one squints, and the point 'eyes' for effects follows the one ahead
  chin      degrees the chin comes down over the pose, in the picture. Below 0 it comes up. (nod is its first name and still read where a clip has no chin)
  loll      degrees the head hangs over to the side, toward the camera; below 0 away from it. A puppet's tilt: with chin it makes the head arrive late
  crack     0 to 1: how far a pale crack has run across the smiling mask, from the brow down. 0 by default
  roll off_roll   degrees the right and the left crescent are turned about their grip: 0 has the edge down and the point curving up, 180 the other way up
  slide off_slide mm a crescent has run forward through its hand
  wind      how hard it blows from ahead, as Raikon's: 'calm' (the default), 'gust', 'gale' or a number
  left right      what an empty hand does: 'fist' (the default), 'loose' or 'open'

How it is made. Everything flat (robe, train, bell sleeve) is cut as a pattern and laid on a simulated sheet, by the tools of raikon_parts.py. The bell
sleeve hangs from the right arm on five short pendulums, so it arrives after the arm does. The train lies on a bowed back and hangs from there.
A face opens to the camera when the head is in profile, the leading one more: nobody has to turn the head for its eyes to be seen.
What is drawn often is worked out in arrays, and every mesh is made once and moved (topology, lay): a drawing takes about .2 s before Blender draws it.
Nothing here is one piece with a limb it does not belong to: a clip may do what it likes with arms and legs.
"""
from math import atan2, cos, exp, hypot, pi, radians, sin, sqrt, tau
import numpy as np
from mathutils import Matrix, Vector as V
from costume import X, Y, Z, smooth
from parts import Solid, radial
from wardrobe import SIDES, ArmorCostume, axes
from characters.kuroe_parts import keyed, leaf
from characters.raikon_parts import Drape, Flat, RaikonCostume, Shape, arc, exits, outside, panel, shove, smoothed, stroke
from characters.utsushi import GUARD, TIP

INNER = .34
FACES = ('smile face','lean face')
UNLIT = ('rose','knuckle','cyan','hot','crack','crease')


def wrap(a):
    return (a+pi)%tau-pi


# ---- the two faces -------------------------------------------------------------------------------------------------
# Each is a mask of its own, looking along -Y from the middle of the head. nose: how far each height of its middle line stands out. form: (height, how far
# out the plane of the cheeks is, half the breadth, how deep the mask goes back). ridge: how broad what stands out is there, radians.
ROUND = [0,.07,.15,.24,.36,.5,.66,.84,1.02,1.2,1.4,1.62,1.95,2.35,2.75,pi]
ROUND = ROUND+[-a for a in ROUND[-2:0:-1]]
SMILE = dict(
    nose=[(-.7,4.4),(-.3,5.6),(.3,6.45),(1.0,6.9),(1.6,7.05),(2.1,6.95),(2.5,7.2),(2.85,7.25),(3.15,7.05),(3.5,7.3),(3.85,7.3),(4.3,7.5),(4.7,8.05),(5.2,8.5),(5.7,8.4),(6.3,7.9),
          (7.3,7.6),(8.6,7.7),(10.0,7.55),(11.4,6.9),(12.7,5.6),(14.0,3.2)],
    form=[(-.7,4.1,1.7,.5),(-.3,5.1,3.0,.2),(.3,5.7,4.1,-.1),(1.2,6.2,5.2,-.4),(2.3,6.5,6.1,-.6),(3.5,6.6,6.7,-.6),(4.9,6.5,7.0,-.6),(6.4,6.3,6.95,-.6),(8,6.2,6.75,-.6),(9.6,6.0,6.35,-.6),
          (11.2,5.3,5.6,-.6),(12.6,4.2,4.4,-.4),(14.0,2.3,2.4,0)],
    ridge=[(-.7,.7),(1.2,.6),(2.4,.5),(3.6,.34),(4.4,.2),(5.4,.2),(6.4,.24),(7.4,.55),(9,.9),(14,.9)],
    bumps=[(.62,4.3,.95,.36,1.7)])
LEAN = dict(
    nose=[(-1.7,3.4),(-1.35,5.0),(-.8,6.05),(-.1,6.35),(.5,6.0),(1.0,5.7),(1.4,6.0),(1.8,6.35),(2.1,6.15),(2.35,5.95),(2.65,6.4),(3.1,6.25),(3.5,6.4),(3.8,7.2),(4.1,8.7),(4.45,9.35),(5.0,9.1),
          (5.8,8.3),(6.6,7.5),(7.2,7.0),(7.7,7.15),(8.3,7.75),(9.0,7.85),(10.2,7.5),(11.4,6.8),(12.6,5.4),(13.6,3.2)],
    form=[(-1.7,3.2,.8,1.2),(-1.3,4.5,1.5,.8),(-.6,5.1,2.2,.4),(.6,5.1,2.8,0),(1.8,5.0,3.3,-.3),(3.2,4.9,3.9,-.6),(4.6,5.1,4.8,-.6),(5.9,5.5,5.2,-.6),(7.2,5.7,5.2,-.6),(8.6,5.9,5.1,-.6),
          (10.4,5.5,4.8,-.6),(12.2,4.3,3.8,-.4),(13.6,2.4,2.0,0)],
    ridge=[(-1.7,.6),(.6,.42),(1.6,.42),(2.7,.36),(3.6,.17),(5.2,.15),(6.4,.18),(7.2,.42),(8.2,.75),(13.6,.8)],
    bumps=[(.72,2.9,-.75,.3,1.3),(.78,5.3,.45,.3,.9)])


def skin(face, a, z, lift=0.):
    """A point of a face, a radians round from its nose and z mm over the chin of the smiling one."""
    front, w, back = keyed(face['form'],z)
    middle, deep = (front+back)/2, (front-back)/2
    out = (keyed(face['nose'],z)[0]-front)*exp(-(a/keyed(face['ridge'],z)[0])**2)
    for at,height,size,wide,tall in face['bumps']:
        for s in (-1,1):
            out += size*exp(-((a-s*at)/wide)**2-((z-height)/tall)**2)
    return V(((w+lift)*sin(a)+out*sin(a)*.5, -(middle+(deep+lift)*cos(a)+out), z))


def skins(face, a, z):
    """skin() for arrays: the horizontal place of each point, x and y."""
    read = lambda table,column: np.interp(z,[row[0] for row in table],[row[column] for row in table])
    front, w, back = (read(face['form'],i) for i in (1,2,3))
    middle, deep = (front+back)/2, (front-back)/2
    out = (read(face['nose'],1)-front)*np.exp(-(a/read(face['ridge'],1))**2)
    for at,height,size,wide,tall in face['bumps']:
        for s in (-1,1):
            out = out+size*np.exp(-((a-s*at)/wide)**2-((z-height)/tall)**2)
    return w*np.sin(a)+out*np.sin(a)*.5, -(middle+deep*np.cos(a)+out)


def visage(face):
    """The bare mask, a closed shell."""
    model = Solid()
    levels = sorted({z for z,_ in face['nose']})
    model.loft([[skin(face,a,z) for a in ROUND] for z in levels],lambda i,j: 'face')
    return model


def mark(model, face, path, widths, paint, lift=.1):
    """A brush stroke on a face. path is [(a, z)], widths half breadths in mm."""
    points = [V((a,z,0)) for a,z in path]
    points = smooth(smooth(points))
    n = len(points)
    wide = [keyed([(i/(len(widths)-1),w) for i,w in enumerate(widths)],i/(n-1))[0] for i in range(n)]
    left, right = [], []
    for i,p in enumerate(points):
        q, r = points[max(0,i-1)], points[min(n-1,i+1)]
        across = keyed(face['form'],p.y)[1]*max(.45,cos(p.x))       # mm for each radian here
        dx, dz = (r.x-q.x)*across, r.y-q.y
        size = hypot(dx,dz) or 1
        ox, oz = -dz/size*wide[i]/across, dx/size*wide[i]
        left.append(skin(face,p.x+ox,p.y+oz,lift))
        right.append(skin(face,p.x-ox,p.y-oz,lift))
    fill(model,left+right[::-1],n,paint)


def fill(model, ring, n, paint):
    """Quads between the first n points of a ring and the rest of it, which runs back."""
    start = len(model.vertices)
    model.vertices += ring
    last = len(ring)-1
    for i in range(n-1):
        model.faces.append((start+i,start+i+1,start+last-i-1,start+last-i))
        model.colors.append(paint)


def lids(upper, lower, face, lift, open_=1.):
    """One eye: between two lids of [(a, z)]. open_ below 1 brings the upper lid down."""
    a, b = ([(p.x,p.y) for p in smooth(smooth([V((x,z,0)) for x,z in line]))] for line in (upper,lower))
    n = len(a)
    top = [(lo[0]+(hi[0]-lo[0])*open_,lo[1]+(hi[1]-lo[1])*open_) for hi,lo in zip(a,b)]
    return [skin(face,x,z,lift) for x,z in top]+[skin(face,x,z,lift) for x,z in b[::-1]], n


# A laughing crescent, and a narrow slit that rises to the temple.
SMILE_EYE = ([(.21,5.85),(.31,7.25),(.48,8.1),(.68,8.0),(.88,7.0),(1.01,5.85)], [(.21,5.85),(.34,6.4),(.50,6.8),(.67,6.75),(.84,6.3),(1.01,5.85)])
LEAN_EYE = ([(.24,5.55),(.38,6.5),(.58,7.1),(.80,7.45),(1.02,7.6),(1.22,7.65)], [(.24,5.55),(.42,5.55),(.62,5.75),(.82,6.15),(1.03,6.8),(1.22,7.65)])


def smile_marks():
    """The grin, the cheeks it pushes up, and the light on a lacquered brow."""
    m = Solid()
    mark(m,SMILE,[(-.98,4.35),(-.80,3.15),(-.45,2.35),(0,2.1),(.45,2.35),(.80,3.15),(.98,4.35)],[.02,.26,.42,.48,.42,.26,.02],'crease',.12)
    for s in (-1,1):
        mark(m,SMILE,[(s*1.06,4.9),(s*1.09,4.2),(s*.99,3.4)],[.02,.2,.02],'crease',.12)            # the dimple at its end
        mark(m,SMILE,[(s*.40,3.55),(s*.62,3.25),(s*.86,3.75),(s*.98,4.75)],[.05,.55,.55,.04],'facelit',.08)
        mark(m,SMILE,[(s*.22,9.1),(s*.52,9.75),(s*.86,8.9)],[.03,.3,.03],'crease',.12)              # high painted brows
    mark(m,SMILE,[(-.42,.75),(0,.45),(.42,.75)],[.04,.4,.04],'facelit',.08)
    return m


def lean_marks():
    """A long mouth that turns down, the hollow under the cheekbone, a furrowed brow."""
    m = Solid()
    mark(m,LEAN,[(-.86,1.25),(-.5,2.2),(0,2.32),(.5,2.2),(.86,1.25)],[.02,.17,.2,.17,.02],'crease',.12)
    for s in (-1,1):
        mark(m,LEAN,[(s*.40,4.1),(s*.62,3.55),(s*.80,2.7),(s*.88,1.9)],[.02,.17,.17,.02],'crease',.12)
        mark(m,LEAN,[(s*.56,4.7),(s*.86,4.95),(s*1.12,5.5)],[.04,.42,.05],'facelit',.08)
        mark(m,LEAN,[(s*.20,7.35),(s*.46,8.25),(s*.80,8.95),(s*1.1,9.1)],[.03,.28,.22,.02],'crease',.12)
    return m


def cracks():
    """Jagged lines over the smiling mask, each vertex with how early the crack gets there."""
    m, when = Solid(), []
    for path,from_,to in (([(-.12,11.2),(-.02,10.1),(-.2,9.3),(-.06,8.4),(-.30,7.6),(-.24,6.6),(-.46,5.6),(-.38,4.6),(-.62,3.7),(-.55,2.6),(-.8,1.7)],0,.8),
                          ([(-.2,9.3),(-.42,8.9),(-.58,9.3),(-.82,8.7)],.2,.5),([(-.30,7.6),(-.08,7.1),(.1,7.4),(.34,6.9)],.35,.65),
                          ([(-.38,4.6),(-.14,4.3),(-.02,3.6),(.24,3.3),(.36,2.5)],.55,1.),([(-.62,3.7),(-.86,3.9),(-1.05,3.3)],.6,.9)):
        n = len(path)
        for i,((a0,z0),(a1,z1)) in enumerate(zip(path,path[1:])):
            wide = .19*(1-.6*i/n)
            start = len(m.vertices)
            for a,z in ((a0-wide/6,z0),(a0+wide/6,z0),(a1+wide*.8/6,z1),(a1-wide*.8/6,z1)):
                m.vertices.append(skin(SMILE,a,z,.2))
            m.faces.append((start,start+1,start+2,start+3))
            m.colors.append('crack')
            when += [from_+(to-from_)*i/n]*2+[from_+(to-from_)*(i+1)/n]*2
    return m, np.array(when)


def core():
    """What is between the two faces, and the pair of eyes the wardrobe asks for, which nobody sees."""
    skull = Solid()
    skull.profile(V((0,0,0)),X,Y,[(.4,2.6,2.8),(2,4.0,4.2),(5,5.0,4.8),(9,5.2,4.8),(12,4.2,4.2),(14,2.2,2.4)],['face']*5,n=20)
    eyes = Solid()
    eyes.profile(V((0,0,7)),X,Y,[(0,.2,.2),(.2,.2,.2)],['face'],n=4)
    return skull, eyes


# ---- the hood ------------------------------------------------------------------------------------------------------
TIE = V((0,3.4,15.6))                       # where it is gathered
KNOT = V((0,.62,.79)).normalized()          # and the way the bun leans
AROUND = 60
# How high its hem runs over each face, by radians round from the middle of it. Between the two it comes down to a point.
HEM = dict(smile=[(0,11.5),(.45,11.2),(.75,10.3),(.98,8.6),(1.16,6.2),(1.34,3.8),(1.6,2.6),(pi,2.6)],
           lean=[(0,10.7),(.4,10.4),(.66,9.4),(.86,7.6),(1.02,5.4),(1.2,3.6),(1.45,2.6),(pi,2.6)])


def bun():
    """The gathered end of the hood, wound round itself and tied. The origin is TIE, +Z along KNOT."""
    m = Shape()
    rings, n = [], 40
    for h,r in ((-.6,1.5),(.2,1.55),(.9,2.1),(1.5,3.0),(2.4,3.7),(3.5,3.95),(4.6,3.6),(5.5,2.8),(6.1,1.7),(6.35,.5)):
        ring = []
        for j in range(n):
            a = tau*j/n
            b = a+.34*h                 # each fold winds round it once on its way to the top
            fold = 1+.06*cos(8*a)*min(1,(7-h)/3)
            ring.append(V((r*fold*cos(b),r*fold*sin(b)*1.02,h)))
        rings.append(ring)
    m.loft(rings,lambda i,j: 'hooddark' if j%5==2 and 1<i<9 else 'hoodlit' if j%10==0 and 3<i<7 else 'hood')
    def tied():
        for h,r in ((-.1,1.95),(.55,2.05)):
            m.cord([V((r*cos(a),r*sin(a),h+.12*sin(a*2))) for a in (tau*k/28 for k in range(28))],.42,lambda i,j: 'brasslit' if j in (1,2) else 'brass',n=8,loop=True)
    m.drawn(.6,tied)
    return m


# ---- shoes and blades ----------------------------------------------------------------------------------------------
def tabi():
    """A stage tabi: a soft split toe, a wine cuff and a thin pale sole. The origin is the ankle."""
    shoe = Shape()
    form = [(-2.9,1.5,-2.6),(-2.6,2.15,-.6),(-1.6,2.5,1.4),(-.2,2.5,2.0),(1.3,2.45,.8),(2.8,2.5,-.7),(4.4,2.7,-1.85),(6.0,2.75,-2.5),(7.4,2.5,-2.9),(8.3,1.9,-3.3),(8.7,1.0,-3.7)]
    rings = []
    for ahead,half,top in form:
        ring = [V((half*cos(a),-ahead,-4.55+(top+4.55)*max(0,sin(a))**.72)) for a in (pi*i/12 for i in range(13))]
        rings.append(ring+[V((-half*.9,-ahead,-4.7)),V((half*.9,-ahead,-4.7))])
    shoe.loft(rings,lambda i,j: 'sock')
    # Its shaft is short: the cuff above it is cloth and bends with the ankle (UtsushiCostume.cuff).
    shoe.profile(V((0,.35,0)),X,Y,[(-1.6,2.3,2.75),(-.2,2.2,2.5),(.5,1.9,2.1),(.9,1.1,1.2)],['sock','sock','sock'],n=20)
    edge = [(half+.22,-ahead) for ahead,half,_ in form]
    line = edge+[(0,-9.0)]+[(-x,y) for x,y in edge[::-1]]+[(0,3.2)]
    shoe.loft([[V((x*s,y*(1 if s==1 else .985),z)) for x,y in line] for z,s in ((-5.4,.97),(-5.3,1),(-4.85,1),(-4.75,.97))],['sole','sole','sole'])
    def split():
        # Between the great toe and the rest, and the seam up the instep.
        shoe.cord(smooth([V((.5,-9.0,-4.4)),V((.55,-8.75,-3.55)),V((.6,-7.6,-2.75)),V((.62,-6.2,-2.32))]),[.3,.3,.3,.28,.24,.16,.05],'sockdark',n=6)
        shoe.cord(smooth([V((-2.55,.6,-4.6)),V((-2.62,-.6,-2.6)),V((-2.3,-1.2,-.4))]),.09,'sockdark',n=5)
    shoe.drawn(0,split)
    return shoe


def bow(u):
    """How far the middle of the blade has bent up, u from the guard to the point."""
    return TIP[1]*u**1.85


def crescent():
    """An Echo Crescent: +X from the hand, the edge on -Z. A broad moon of silver that hooks up to its point, a cyan line along the whole edge, gold wings
    for a guard, blue studs in the grip and a split pommel."""
    w = Shape()
    w.profile(V(),Y,Z,[(-6.0,.85,1.0),(-5.2,1.0,1.15),(-.5,.92,1.08),(3.3,1.0,1.15)],['grip']*3,bevel=.6)
    def studs():
        for x in (-4.8,-3.4,-2.0,-.6,.8,2.2):
            for s in (-1,1):
                w.loft([[V((x+dx,s*y,dz)) for dx,dz in ((-.55,0),(0,-.5),(.55,0),(0,.5))] for y in (.9,1.12)],['cyan'])
    w.drawn(0,studs)
    def plate(points, depth, paint):
        """Thin, in the picture plane. Its outline must be seen whole from the middle of the first and last point."""
        w.loft([[V((x,y,z)) for x,z in points] for y in (-depth,depth)],[paint])
    for s in (-1,1):
        plate([(-5.8,-.9*s),(-5.8,1.0*s),(-7.0,1.7*s),(-8.6,2.1*s),(-7.5,.8*s),(-7.1,.05*s)],.7,'brass')
        # The wings sweep back over the hand.
        plate([(4.5,-.2*s),(4.5,1.2*s),(4.1,2.9*s),(2.9,4.3*s),(1.1,5.0*s),(2.3,3.5*s),(2.9,1.7*s),(3.0,-.2*s)],1.0,'brass')
    w.drawn(0,lambda: [plate([(4.25,1.1*s),(3.85,2.7*s),(2.75,3.95*s),(3.3,2.6*s),(3.7,1.0*s)],1.06,'brasslit') for s in (-1,1)])
    w.profile(V((3.75,0,0)),Y,Z,[(-.95,1.2,1.5),(-.6,1.35,1.75),(.6,1.35,1.75),(.95,1.2,1.5)],['brassdark','brasslit','brassdark'],bevel=.7)
    w.drawn(0,lambda: [w.profile(V((3.75,s*1.3,0)),X,Z,[(-.15,.5,.5),(.15,.5,.5)],['cyan'],n=8) for s in (-1,1)])
    x0, x1, n, rings = GUARD+.5, TIP[0], 34, []
    for i in range(n+1):
        u = i/n
        x = x0+(x1-x0)*u
        close = min(1,(1-u)*7)
        low = bow(u)-(1.55*(1-u)+1.75*sin(pi*u**.85)*(1-.25*u)+.02)*close**.55
        hook = .95*max(0,1-abs(i-4)/1.8)
        top = bow(u)+(1.25-1.1*u**1.2)*close**.7+hook+.02
        thick = .62*(1-.5*u)*min(1,(1-u)*9+.08)
        # From the edge up: a cyan bevel, the flat, and a dark spine.
        rim, lit = low+min(.62,(top-low)*.34), low+(top-low)*.70
        side = [(.04,low),(thick*.55,rim),(thick,lit),(thick*.8,top)]
        rings.append([V((x,-y,z)) for y,z in side]+[V((x,y,z)) for y,z in side[::-1]])
    tones = ('cyan','steel','spine','spine','spine','steel','cyan','hot')
    w.loft(rings,lambda i,j: tones[j])
    def engraved():
        for s in (-1,1):
            line = []
            for k,u in enumerate((.13,.21,.29,.37,.45,.53,.61,.69,.77)):
                line.append(V((x0+(x1-x0)*u,s*.62*(1-.5*u),bow(u)-.55*(1-u*.7)+(.5 if k%2 else -.4)*(1-.4*u))))
            w.cord(line,[.09,.13,.14,.14,.14,.13,.12,.1,.05],'engraved',n=5)
            glint = [V((x0+(x1-x0)*u,s*.56*(1-.5*u),bow(u)-(1.9 if u<.5 else 1.75)*sin(pi*u**.85)*.62-.35)) for u in (.3,.4,.5,.6,.68)]
            w.cord(glint,[.03,.14,.16,.12,.03],'hot',n=5)
    w.drawn(0,engraved)
    return w


# ---- cloth, cut flat -----------------------------------------------------------------------------------------------
LONG = 28.                                  # of a petal of the robe, from the belt to its hem, mm
PETALS = dict(front=(3,60,0.,13.), side=(60,119,13.,26.), back=(119,177,26.,39.))      # of one side: from and to, degrees round from ahead, and the same in mm
REST = .13
OBI = [(.78,.3),(.82,1.05),(1.0,1.2),(1.06,1.2),(1.55,1.3),(2.05,1.15),(2.12,1.15),(2.32,1.0),(2.36,.3)]     # its sections and how far each stands off the robe
LINKS, CORDS = 9, 9
TROUSER = 33                                # rings of a trouser leg
TRAIN = (46.,54.)                           # nominal width and length
BELL = (40.,30.)                            # the bell sleeve: round the arm, and from the shoulder to its mouth


def fine(path, step=1.1):
    """A flat line with a point every step mm, so that a trim laid on cloth bends with it and does not cut through."""
    out = [path[0]]
    for (x0,z0),(x1,z1) in zip(path,path[1:]):
        n = max(1,round(hypot(x1-x0,z1-z0)/step))
        out += [(x0+(x1-x0)*i/n,z0+(z1-z0)*i/n) for i in range(1,n+1)]
    return out


def lobe(x0, x1, top, low, corner, n=10):
    """The outline of a petal: straight down both sides and round at the bottom. Heights are negative."""
    mid, half = (x0+x1)/2, (x1-x0)/2
    bottom = [(mid+half*cos(a),low+corner-corner*sin(a)) for a in (pi*i/(2*n) for i in range(2*n+1))]
    sides = [low+corner+(top-low-corner)*i/6 for i in range(1,7)]
    return [(x1,z) for z in sides[::-1]]+bottom+[(x0,z) for z in sides]


def petal(side, name):
    """One of the six petals: plum silk, a broad wine border with a gold line in it, and soft folds. The front one on the right has the rose stripe."""
    _, _, start, end = PETALS[name]
    flat, wide = Shape(), end-start
    long = dict(front=26.6,side=28.,back=27.2)[name]
    corner = 6.2
    under = lobe(.3,wide-.3,-10,-long-2.2,corner+1)
    panel(flat,under,'winedeep',[('winedark',lobe(.3,wide-.3,-16,-long-1.5,corner+.6))],cell=1.7,lift=(-.75,-.4),back=dict(winedark='winedeep'))
    outer = lobe(0,wide,0,-long,corner)
    inner = lobe(1.5,wide-1.5,.0,-long+1.9,corner-.9)
    shapes = [('robe',[(x,min(z,-.05)) for x,z in inner])]
    # Folds: needles that open toward the hem.
    for k,(x,top,w) in enumerate(((.30,-3,.42),(.52,-9,.55),(.74,-4,.42))):
        x = wide*x
        shapes.append(('robedark',[(x-w*.2,top),(x+w*.25,top-1),(x+w+.35*(k-1),-long+4.6),(x-w*.6+.35*(k-1),-long+4.0+k*.3)]))
    if (side,name)==('Right','front'):
        shapes.append(('winelit',[(3.1,-1),(6.1,-1),(6.7,-14),(7.0,-long+3.4),(3.4,-long+3.4),(3.0,-14)]))
        shapes.append(('wine',[(3.1,-1),(3.7,-1),(4.2,-14),(4.3,-long+3.4),(3.4,-long+3.4),(3.0,-14)]))
    panel(flat,outer,'wine',shapes,cell=1.4,lift=(-.2,.25),back=dict(robe='robedeep',robedark='robedeep',wine='winedeep',winelit='winedeep'))
    def lines():
        stroke(flat,fine(smoothed(lobe(.78,wide-.78,-.6,-long+1.0,corner-.5),1)),.19,'brass',lift=.27,thick=.12)
        if (side,name)==('Left','front'):
            # The other side answers with a single gold line.
            stroke(flat,fine(smoothed([(8.4,-1),(8.6,-10),(9.0,-19),(9.2,-long+3.6)],2)),.2,'brass',lift=.27,thick=.12)
    flat.drawn(0,lines)
    out = Flat(flat,wide,LONG)
    ink = out.ink
    for i,p in enumerate(flat.vertices):
        if (p.x<.35 and name!='front' or p.x>wide-.35 and name!='back') and p.z>-long+corner+2:
            ink[i] = .45                    # a soft line where two petals only meet
    return out


def train():
    """The rounded theatre train: three broad bands that follow its hem, gold between them, and a moon looked at in a mirror on the shoulders."""
    flat = Shape()
    w, long = TRAIN[0]/2, TRAIN[1]
    top = 15.5                              # half its width where it leaves the shoulders
    def shape(inset, end):
        """Its outline moved in by inset, the hem by end."""
        half = lambda z: top+(w-top)*min(1,max(0,-z/(long*.62)))**.8-inset
        low, turn = -long+end, -long*.60
        sides = [turn*i/8 for i in range(9)]
        r = half(turn)
        hem = [(r*cos(a),turn+(low-turn)*sin(a)**.92) for a in (pi*i/28 for i in range(29))]
        return [(half(z),z) for z in sides]+hem[1:-1]+[(-half(z),z) for z in sides[::-1]]
    cap = lambda pts: [(x,min(z,-.04)) for x,z in pts]
    shapes = [('robe',cap(shape(1.5,1.9))),('wine',cap(shape(6.4,8.0))),('winedark',cap(shape(7.7,9.6)))]
    # The folds fall from the shoulders and fan out.
    for s in (-1,1):
        for x0,x1,a,b,wide in ((2.2,3.6,-13,-40,.55),(5.8,9.2,-9,-38,.7),(9.4,14.4,-14,-34,.6)):
            shapes.append(('winedeep',[(s*x0,a),(s*(x0+.3),a),(s*(x1+wide),b+2),(s*x1,b),(s*(x1-wide),b+3)]))
    shapes.append(('winedeep',[(-.12,-20),(.12,-20),(.6,-41),(0,-43),(-.6,-41)]))
    moon = (0,-12.5)
    disc = lambda r,dx=0,dz=0: [(moon[0]+dx+r*cos(tau*i/36),moon[1]+dz+r*sin(tau*i/36)) for i in range(36)]
    shapes += [('brass',disc(5.6)),('winedeep',disc(5.0)),('pearl',disc(4.1)),('winedeep',disc(3.5,1.15,.75))]
    panel(flat,shape(0,0),'wine',shapes,cell=1.8,lift=(0,.4),back=dict(wine='wine',robe='winedark',pearl='winedeep',brass='winedeep',winedark='winedeep'))
    def lines():
        for lift,thick,paint in ((.4,.12,'brass'),(0,-.12,'brass')):
            stroke(flat,fine(shape(.8,1.0),1.5),.2,paint,lift=lift,thick=thick)
            stroke(flat,fine(shape(6.4,8.0),1.5),.22,paint if lift else 'brassdark',lift=lift,thick=thick)
    flat.drawn(0,lines)
    return Flat(flat,*TRAIN,from_x=-w)


def bell():
    """The bell sleeve, cut open along its inner side. x runs round the arm: the top at a quarter, the outer side in the middle, the hanging seam at three
    quarters. Ivory brocade, a wine flame that climbs from its mouth, the crest on the shoulder and a gold hem."""
    flat = Shape()
    W, L = BELL
    out, top, low = W/2, W/4, W*.75
    ground = [(0,0),(0,-L),(W,-L),(W,0)]
    e = .02
    shapes = [
        # The flame: tongues that climb from the mouth of the hanging part, and leave the arm ivory.
        ('wine',[(out-.6,-L+2.0),(W-e,-L+2.0),(W-e,-L+4.2),(low+6.5,-L+4.6),(low+5.2,-L+7.6),(low+4.6,-L+9.4),(low+3.8,-L+6.8),(low+2.0,-L+4.4),(low+.6,-L+5.0),(low-.3,-L+7.4),(low-.9,-L+9.4),
                 (low-1.7,-L+7.0),(low-2.4,-L+4.7),(low-3.4,-L+6.2),(low-3.9,-L+9.0),(low-3.7,-L+12.2),(low-5.6,-L+9.4),(low-6.3,-L+5.4),(low-7.2,-L+4.4),(low-8.1,-L+5.6),(low-8.4,-L+7.6),(low-9.6,-L+5.0)]),
        ('winelit',[(low-5.4,-L+3.2),(low-5.5,-L+6.4),(low-4.7,-L+9.2),(low-4.6,-L+6.2),(low-4.0,-L+3.2)]),
        # The shoulder: a wine yoke.
        ('wine',[(e,-e),(W-e,-e),(W-e,-3.2),(low,-4.0),(out+5.2,-6.4),(out,-7.6),(out-5.2,-6.4),(top,-4.0),(e,-3.2)]),
        ('wine',[(e,-L+e),(W-e,-L+e),(W-e,-L+2.1),(e,-L+2.1)]),
    ]
    # Folds from the crook of the arm.
    for x,a,b,wide in ((out-6.2,-9.5,-24.5,.42),(out-2.8,-12,-20.5,.36),(top-3.0,-10,-24,.4),(out+6.6,-8.0,-14.5,.34)):
        shapes.append(('pearlshade',[(x-.1,a),(x+.12,a),(x+wide+.7,b),(x+.4,b-.8),(x-wide+.6,b+1)]))
    panel(flat,ground,'pearl',shapes,cell=1.35,lift=(-.24,.1),back=dict(pearl='lining',pearlshade='winedeep',wine='winedark',winelit='winedark'))
    def lines():
        for z,r in ((-L+2.35,.24),(-L+.35,.16)):
            stroke(flat,[(W*i/40,z) for i in range(41)],r,'brass',lift=.1,thick=.14)
        stroke(flat,smoothed([(e,-3.5),(top,-4.35),(out-5.2,-6.8),(out,-8.0),(out+5.2,-6.8),(low,-4.35),(W-e,-3.5)],3),.2,'brass',lift=.1,thick=.14)
        # The crest: a ring of brass with a curled moon in it.
        c, z = out,-3.9
        stroke(flat,arc(c,z,2.0,0,360,28),.24,'brasslit',lift=.12,thick=.2)
        stroke(flat,arc(c-.05,z,1.0,60,330,14),[.05,.22,.38,.5,.55,.55,.52,.48,.42,.36,.3,.24,.17,.1,.03],'pearl',lift=.12,thick=.16)
    # Only at its mouth can one look up it. Further in the lining is as pale as a fold, for in the crook of a sharply bent arm a little of it comes to the light.
    for i,(face,tone) in enumerate(zip(flat.faces,flat.colors)):
        if tone in ('lining','winedeep') and sum(flat.vertices[k].z for k in face)/len(face)>-L+9:
            flat.colors[i] = 'pearlshade'
    flat.drawn(0,lines)
    model = Flat(flat,W,L)
    for i,p in enumerate(flat.vertices):
        if p.x<.4 or p.x>W-.4:
            model.ink[i] = 0                # the seam on the inner side
    return model


# ---- whole rings at once ---------------------------------------------------------------------------------------------
def array(points):
    return np.array([tuple(p) for p in points])


def unit(v):
    return v/np.maximum(1e-9,np.linalg.norm(v,axis=-1,keepdims=True))


def looped(line, middle, r, n=8):
    """The skin of a closed cord: rings of n points round each point of a line, the first of them on the side away from middle."""
    along = unit(np.roll(line,-1,0)-np.roll(line,1,0))
    u = line-middle
    u = unit(u-along*(u*along).sum(1,keepdims=True))
    v = np.cross(along,u)
    a = tau*np.arange(n)/n
    return (line[:,None]+(u[:,None]*np.cos(a)[None,:,None]+v[:,None]*np.sin(a)[None,:,None])*r).reshape(-1,3)


def topology(*pieces):
    """The faces and paints of lofts whose points are worked out elsewhere: (rings, points in each, tones, closed, share of the ink line)."""
    model = Shape()
    for rings,n,tones,closed,ink in pieces:
        model.drawn(ink,lambda: model.loft([[V()]*n]*rings,tones,closed))
    return model


def clear(grid, sign, capsules, way, under=None):
    """outside() of raikon_parts.py, once, with the cloth under it looked up at every second point: what comes of it is smoothed anyway."""
    out = unit(Drape(grid,sign,6).n+np.array(tuple(way))*1.2)
    need = exits(grid,out,capsules)
    if under is not None:
        g, o, u = grid[::2,::2].astype(np.float32), out[::2,::2].astype(np.float32), under.astype(np.float32)
        d = u[None,None]-g[:,:,None]
        along = np.einsum('ijkl,ijl->ijk',d,o)
        aside = np.sqrt(np.maximum(0,np.einsum('ijkl,ijkl->ijk',d,d)-along**2))
        few = np.where(along<15,(along+1.)*np.clip(2.2-aside/2,0,1),0).max(2).clip(0)
        over = np.zeros(need.shape)
        over[::2,::2] = few
        over[1::2,::2] = (few[:-1]+few[1:])/2
        over[:,1::2] = (over[:,:-1:2]+over[:,2::2])/2
        need = np.maximum(need,over)
    if not need.any():
        return grid
    field = need
    for _ in range(5):
        m = np.pad(field,1,'edge')
        field = np.maximum(need,(m[1:-1,1:-1]*2+m[2:,1:-1]+m[:-2,1:-1]+m[1:-1,2:]+m[1:-1,:-2])/6)
    return grid+out*field[...,None]


# ---- the costume ---------------------------------------------------------------------------------------------------
ACROSS, ROWS = 41, 25                       # of the bell sleeve: columns round it and rows down the arm
UP, OUT = (f(-pi/2+tau*np.arange(ACROSS)/(ACROSS-1)) for f in (np.cos,np.sin))     # round it from the inner side over the top to the outer one and below
HANGING = np.maximum(0,-UP)             # how far each column is down what hangs
HANGS = (.3,.75,1.1,1.45,1.8)               # where along the arm its pendulums are, 0 the shoulder, 1 the elbow, 2 the wrist
# How far each face opens to the camera when the head is in profile: as the one that looks behind, and as the one that looks ahead.
OPEN = dict(smile=(radians(16),radians(47)),lean=(radians(14),radians(33)))


class UtsushiCostume(RaikonCostume):
    legs = 1.30         # long thighs, as Kage's are drawn (render.py)

    def __init__(self, rig, body, emission, who):
        self.outer, self.hand_axes, self.scabbard_way = {}, {}, None
        ArmorCostume.__init__(self,rig,body,emission,who)
        for name,index in self.paint.items():
            ramp = next((n for n in self.materials[index].node_tree.nodes if n.type=='VALTORGB'),None)
            if not ramp:
                continue
            ends = ramp.color_ramp.elements
            if name in UNLIT:
                ends[0].color = (1,1,1,1)
            elif name.startswith(('pearl','wrap')):
                # The broad side of the bell lies on the edge between light and shade. Let the light have it, or it blotches.
                ends[0].color, ends[1].position = (.70,.60,.67,1), .19 if name.startswith('pearl') else .30
            elif name.startswith(('brass','steel')):
                ends[0].color, ends[1].position = (.62,.56,.62,1), .30
            elif name.startswith('face'):
                ends[0].color, ends[1].position = (.8,.8,.8,1), .2
            else:
                ends[0].color, ends[1].position = (.60,.56,.64,1), .27
        self.materials[self.paint['rose']].use_backface_culling = True
        self.eyes.hide_render = self.parts['Mask'].hide_render = True       # each face has eyes of its own, and the skull goes with chin and loll
        self.skull_model = core()[0]
        self.weights, self.sheets, self.steel, self.bell, self.own_leg = {}, {}, None, None, None
        self.flats = dict(train=train(),bell=bell())
        self.flats.update({(side,name):petal(side,name) for side in SIDES for name in PETALS})
        self.faces = {name:(visage(face),marks()) for name,face,marks in (('smile',SMILE,smile_marks),('lean',LEAN,lean_marks))}
        self.crack, self.when = cracks()
        self.solid = dict(bun=bun())
        band = ('winedark','winedark','winedark','wine','wine','winedark','winedark','winedark')
        gold = lambda i,j: 'brass'
        self.models = dict(
            robe=topology((16,32,lambda i,j: 'robe',False,1)),
            obi=topology((len(OBI),40,lambda i,j: band[i],False,1),(56,8,gold,True,.4),(56,8,gold,True,.4),(56,8,lambda i,j: 'pearl' if (i+j)%4 else 'pearlshade',True,.4)),
            trousers=topology((TROUSER,36,lambda i,j: 'trouserdark' if j%6==3 and i>7 or i>=TROUSER-4 else 'trouserlit' if j%12==0 and 10<i<25 else 'trouser',False,1)),
            cuff=topology((8,20,lambda i,j: ('sock','sock','sock','sock','wine','wine','brass')[i],False,1)),
            hood=topology((16,AROUND,lambda i,j: 'lining' if i<2 else 'hooddark' if j%5==2 and i>3 else 'hoodlit' if j%5==0 and 5<i<12 else 'hood',False,1),
                          (AROUND,8,lambda i,j: 'brasslit' if j in (0,1) else 'brass',True,.5)))
        self.points = {name:np.array([tuple(v) for v in s.vertices]) for name,s in self.solid.items()}
        self.reaches = {name:self.radii(face) for name,face in (('smile',SMILE),('lean',LEAN))}

    def articulated(self, name, parent, solid, line=INNER):
        if name.endswith(' hand plate'):
            return None                                 # Raikon's; these hands are bare gloves
        return super().articulated(name,parent,solid,line)

    def lay(self, name, parent, points, model, line=INNER, contour=True):
        """RaikonCostume.lay, with less for Blender to carry: a mesh keeps only the paints it uses, and the ink is worked out for the picture alone and not
        once more for every pose. No picture changes by it."""
        new = name not in self.parts
        ob = super().lay(name,parent,points,model,line,contour)
        if new:
            data, used = ob.data, np.empty(len(ob.data.polygons),np.int32)
            data.polygons.foreach_get('material_index',used)
            kept, index = np.unique(used,return_inverse=True)
            # A face has a second line paint after its own, for the rose line round it. The ink is always the last.
            paints = [data.materials[int(i)] for i in kept]+([self.materials[self.paint['rose']]] if name in FACES else [])+[self.materials[-1]]
            data.materials.clear()
            for paint in paints:
                data.materials.append(paint)
            data.polygons.foreach_set('material_index',index.astype(np.int32).ravel())
            data.update()
            self.quiet(name)
        return ob

    def quiet(self, name):
        hull = self.parts[name].modifiers.get('Ink contour')
        if hull:
            hull.show_viewport = False
        if name+' contour' in self.outer:
            self.outer[name+' contour'].hide_viewport = True

    # ---- a drawing ----
    def step(self, frame, travel, cuffs, draw):
        hip = self.position('Hips')
        speed, spin = self.advance(hip+travel,self.frame('Hips')@X)
        self.now = frame
        self.strength = s = self.blow(frame)
        self.lean = (.08+2.5*abs(s)**1.25)*(1 if s>=0 else -1)
        self.flutter = .07+.42*abs(s)
        self.stack = self.sections()
        self.legs_now = {side:[self.position(side+n) for n in ('UpLeg','Leg','Foot')] for side in SIDES}
        self.steels = {}
        self.skirt(frame,travel,speed,spin,draw)
        self.arms_now = self.reach_arms(frame,draw)
        self.sleeve(frame,travel,speed,spin,draw)
        self.cape(frame,travel,speed,spin,draw)
        self.turn_faces()
        self.cords(frame,travel,speed,spin,draw)
        if not draw:
            return
        self.trunk()
        self.belts()
        self.hood()
        self.show_faces(frame)
        for side in SIDES:
            self.leg(side)
            self.arm(side)
        for name in ('Right boot','Left boot'):
            self.contour(name,self.frame(name.replace(' boot','Foot')).inverted()@X)
        for key,ob in self.outer.items():
            ob.hide_render = self.parts[key[:-8]].hide_render
        for held in self.held:
            self.show_blade(held)

    def show_blade(self, held):
        """Turn a crescent about its grip, and give it its two lines."""
        main = held is self.held[0]
        part = self.parts['Held weapon' if main else 'Held off weapon']
        roll = radians(self.at_frame('roll' if main else 'off_roll',0,self.now)) if held.at=='hand' else 0
        part.rotation_mode, part.rotation_euler = 'XYZ', (roll,0,0)
        hull = part.modifiers['Ink contour']
        first = not hull.vertex_group
        if first:
            self.share(part,held.solid.ink)
        hull.thickness = -.42*self.ink
        flat = radial(-radians(held.yaw))
        on = flat*cos(radians(held.aim))+Z*sin(radians(held.aim))
        up = (Z*cos(radians(held.aim))-flat*sin(radians(held.aim))).normalized()
        axes_ = Matrix((on,up.cross(on),up)).transposed()
        name = part.name if part.name in self.parts else ('Held weapon' if main else 'Held off weapon')
        self.contour(name,Matrix.Rotation(-roll,3,'X')@(axes_.transposed()@X))
        self.outer[name+' contour'].hide_render = held.at=='none'
        if first:
            self.quiet(name)
        held.tip.location = (TIP[0]/10,-TIP[1]*sin(roll)/10,TIP[1]*cos(roll)/10)

    # ---- trunk ----
    def sections(self):
        hips, low, mid, high = (self.frame(n) for n in ('Hips','Spine','Spine1','Spine2'))
        a, b, c, d, neck = (self.position(n) for n in ('Hips','Spine','Spine1','Spine2','Neck'))
        # Centre, frame, half width, front, back: round shoulders over a soft waist, a little full in the back.
        return [(a+hips@V((0,0,-1.5)),hips,6.4,5.4,5.8), (a.lerp(b,.75),low,5.9,5.0,5.4), (c,mid,6.1,5.3,5.8),
                (d,high,7.0,6.1,6.6), (d.lerp(neck,.5),high,7.2,5.8,6.5), (d.lerp(neck,.84),high,5.6,4.4,5.2),
                (neck+high@V((0,0,.6)),high,3.3,3.0,3.3)]

    def round(self, k, degs, lift=0.):
        """at() for many directions of one section."""
        i = max(0,min(len(self.stack)-2,int(k)))
        f = k-i
        (p,q,w,fr,bk),(p2,q2,w2,fr2,bk2) = self.stack[i], self.stack[i+1]
        a = np.radians(np.asarray(degs,float))
        c = np.cos(a)
        flat = np.stack([(w+(w2-w)*f+lift)*np.sin(a),-(np.where(c>0,fr+(fr2-fr)*f,bk+(bk2-bk)*f)+lift)*c,np.zeros(len(a))],1)
        return flat@np.array(q.slerp(q2,f*f*(3-2*f)).to_matrix()).T+np.array(tuple(p.lerp(p2,f)))

    def trunk(self):
        self.lay('Robe','Spine1',np.concatenate([self.round(k/2.5,np.arange(32)*11.25) for k in range(16)]),self.models['robe'])
        neck, head = self.position('Neck'), self.position('Head')
        base, q = self.headroot()
        chest = self.frame('Spine2')
        throat = Solid()
        throat.cord(smooth([neck-chest@Z*1.5,neck.lerp(head,.5),head.lerp(base,.5),base+q@V((0,0,1.6)),base+q@V((0,0,4))]),[2.7,2.5,2.35,2.25,2.2,2.2,2.3,2.4,2.6],'face',n=16)
        self.articulated('Throat','Neck',throat)
        # The robe is closed right over left, the way only the dead are dressed.
        self.band('Under collar left',[(6.05,176),(6.0,122),(5.65,66),(5.05,36),(4.3,12),(3.9,2)],1.25,-.3,.55,('pearlshade','pearl','pearl'))
        self.band('Under collar right',[(6.05,-176),(6.0,-122),(5.65,-66),(5.05,-36),(4.3,-12),(3.9,-2)],1.25,-.2,.75,('pearlshade','pearl','pearl'))
        self.band('Left lapel',[(5.75,178),(5.7,120),(5.25,72),(4.6,46),(3.85,22),(3.35,9)],1.35,.0,.95,('winedark','wine','brass'))
        self.band('Right lapel',[(5.75,-178),(5.7,-120),(5.25,-72),(4.6,-46),(3.85,-22),(3.1,-2),(2.4,16),(1.7,34)],1.45,.1,1.3,('winedark','wine','brass'))
        # Two folds the tied belt pulls into the back and the side.
        for number,(path,wide) in enumerate(((((4.4,-104),(3.6,-92),(2.6,-84)),.3),(((4.6,108),(3.7,94),(2.6,82)),.3),(((4.2,62),(3.3,52),(2.4,48)),.26),(((4.0,-66),(3.2,-56),(2.4,-50)),.26))):
            self.fold(f'Robe fold {number}',path,wide)

    def fold(self, name, path, wide):
        """A crease of the robe, drawn as a needle on it. path is (section, degrees)."""
        points = smooth(smooth([V((k,deg,0)) for k,deg in path]))
        n, left, right = len(points), [], []
        for i,p in enumerate(points):
            here = self.at(p.x,p.y,.12)
            on = (self.at(points[min(n-1,i+1)].x,points[min(n-1,i+1)].y,.12)-self.at(points[max(0,i-1)].x,points[max(0,i-1)].y,.12)).normalized()
            across = on.cross((self.at(p.x,p.y,1)-here).normalized()).normalized()*(wide*sin(pi*(i+.4)/(n+.2)))
            left.append(here+across)
            right.append(here-across)
        model = Solid()
        fill(model,left+right[::-1],n,'robedark')
        self.lay(name,'Spine1',np.array([tuple(v) for v in model.vertices]),model,0,False)

    def band(self, name, path, wide, low, high, paints):
        """A strip laid on the robe. path is (section, degrees). paints: its edges, its face, and the line along its inner edge."""
        model, rings = Solid(), []
        path = smooth(smooth([V((k,deg,0)) for k,deg in path]))
        for i,p in enumerate(path):
            a, b = path[max(0,i-1)], path[min(len(path)-1,i+1)]
            here, on = self.at(p.x,p.y), self.at(b.x,b.y)-self.at(a.x,a.y)
            out = (self.at(p.x,p.y,1)-here).normalized()
            across = out.cross(on.normalized()).normalized()
            rings.append([here+across*(s*wide)+out*h for s,h in ((-1,low),(-1,high),(-.78,high+.08),(.5,high+.1),(.78,high+.08),(1,high),(1,low))])
        edge, face, line = paints
        model.loft(rings,lambda i,j: (edge,line,face,face,line,edge,edge)[j])
        self.articulated(name,'Spine2',model)

    def belts(self):
        """The mirror obi: broad wine silk between two gold cords, a round bronze mirror in front, a flat drum knot behind."""
        around = np.arange(56)*360/56
        axis = lambda k: self.round(k,np.arange(0,360,30)).mean(0)
        points = [self.round(k,np.arange(40)*9.,lift) for k,lift in OBI]
        points += [looped(self.round(k,around,lift),axis(k),r) for k,lift,r in ((1.03,1.3,.26),(2.08,1.25,.26),(1.55,1.45,.34))]
        self.lay('Obi','Hips',np.concatenate(points),self.models['obi'])
        deg = -14
        here = self.at(1.55,deg,1.3)
        out = (self.at(1.55,deg,3)-self.at(1.55,deg,1)).normalized()
        up = (self.at(2.0,deg)-self.at(1.1,deg)).normalized()
        up = (up-out*up.dot(out)).normalized()
        on = up.cross(out)
        glass = Shape()
        glass.profile(here,on,up,[(-.2,2.6,2.6),(.55,2.9,2.9),(1.0,2.75,2.75),(1.15,2.3,2.3)] if on.cross(up).dot(out)>0 else [(.2,2.6,2.6),(-.55,2.9,2.9),(-1.0,2.75,2.75),(-1.15,2.3,2.3)],['brassdark','brass','brasslit'],n=28)
        def shine():
            glass.profile(here+out*1.02,on,out,[(-.01,.01,.01),(.01,.01,.01)],['mirror'],n=4)
            ring = [here+out*1.2+on*(2.1*cos(a))+up*(2.1*sin(a)) for a in (tau*k/28 for k in range(28))]
            start = len(glass.vertices)
            glass.vertices += ring
            glass.faces.append(tuple(range(start,start+28)))
            glass.colors.append('mirror')
            moon = [(1.55*cos(a),1.55*sin(a)) for a in (radians(100+15*k) for k in range(11))]
            hole = [(1.35*cos(a)+.55,1.35*sin(a)-.35) for a in (radians(100+15*k) for k in range(11))]
            fill(glass,[here+out*1.26+on*x+up*z for x,z in moon+hole[::-1]],11,'pearl')
        glass.drawn(0,shine)
        self.articulated('Mirror','Hips',glass)
        knot = Solid()
        back = self.at(1.55,180,1.3)
        out = (self.at(1.55,180,3)-self.at(1.55,180,1)).normalized()
        up = (self.at(2.0,180)-self.at(1.1,180)).normalized()
        across = up.cross(out)
        knot.profile(back+out*.8,across,out,[(-3.4,2.4,.9),(-3.1,2.9,1.3),(3.1,2.9,1.3),(3.4,2.4,.9)],['winedark','winelit','winedark'],bevel=.7)
        knot.profile(back+out*1.2,across,out,[(-.8,3.05,1.3),(.8,3.05,1.3)],['brass'],bevel=.7)
        self.articulated('Drum knot','Hips',knot)

    # ---- the robe ----
    def leg_capsules(self, more=0., travel=V(), only=None):
        """The legs as the cloth meets them: the trousers are widest over the shin."""
        limbs, out = self.who['limbs'], []
        only = only or self.own_leg             # while the petals of one side are laid, their own leg is meant
        for side,(top,knee,foot) in self.legs_now.items():
            if only not in (None,side):
                continue
            low = knee.lerp(foot,.52)
            out += [(top+travel,knee+travel,limbs['thigh']*1.12+more),(knee+travel,low+travel,limbs['thigh']*1.22+more),(low+travel,knee.lerp(foot,.9)+travel,limbs['shin']*1.2+more)]
        return out

    def swings(self, around, root):
        """How far each cord of a petal has to swing out to clear both legs, in radians from hanging, and how far down they hold it up."""
        q, hip = self.frame('Hips'), self.position('Hips')
        inv, spots = q.inverted(), []
        for top,knee,foot in self.legs_now.values():
            spots += [(inv@(top.lerp(knee,.15+.85*i/8)-hip),5.6) for i in range(9)]
            spots += [(inv@(knee.lerp(foot,.52*i/4)-hip),6.) for i in range(1,5)]
        found = []
        for deg,start in zip(around,root):
            d, t = radial(radians(deg)), radial(radians(deg+90))
            at = inv@(start-hip)
            swing, hold = REST, 0.
            for p,r in spots:
                reach, drop = p.dot(d)-at.dot(d), at.z-p.z
                far, aside = hypot(reach,drop), max(0,abs(p.dot(t))-r*.5)
                if far<4 or far>31 or aside>6:
                    continue
                angle = REST+(min(2.2,atan2(reach,drop)+atan2(r+.6,far))-REST)*(1-aside/6)
                swing = max(swing,angle)
                if angle>.5:
                    hold = max(hold,(far+2.)*(1-aside/6))
            found.append((swing,hold))
        return found

    def skirt(self, frame, travel, speed, spin, draw):
        """Three petals on each side. Each is lifted as a whole by the thigh under it, and leaves the others where they hang (RaikonCostume.skirt)."""
        for side in SIDES:
            sign, other = (-1,'Left') if side=='Right' else (1,'Right')
            self.own_leg = side
            grids, pushes, lifts = {}, {}, {}
            for number,(name,(a,b,_,_)) in enumerate(PETALS.items()):
                middle = (a+b)/2
                degs = [a*sign,middle*sign,b*sign]
                roots = [self.at(1.0,deg,.8) for deg in degs]
                found = self.swings(degs,roots)
                swing, hold = max(s for s,_ in found), max(h for _,h in found)
                swing = max(swing,REST)
                square = min(1,max(0,(swing-.3)/.5))
                chains = []
                for c,(deg,root) in enumerate(zip(degs,roots)):
                    way = radial(radians(deg+(middle*sign-deg)*square))
                    # It is silk: the edge that has no leg under it hangs lower than the one that has.
                    own = max(REST,found[c][0]*.55+swing*.45)
                    guide = [p+travel for p in self.hanging(root,way,min(own,1.8),min(found[c][1]*.55+hold*.45,LONG*.75),LONG,LINKS,frame,number*.5+c*.25+sign,stiff=.6)]
                    chains.append(self.solve(f'Petal {side} {name} {c}',guide,V((0,.12*speed,-.06+.05*speed)),.32,.67,(),.8,leash=12.))
                lifts[name] = swing
                if draw:
                    grids[name], pushes[name] = self.lifted(self.fine(chains,7,33,travel),sign,square)
            if not draw:
                continue
            names = list(PETALS)
            for k,name in enumerate(names):
                push = pushes[name][0]
                for other in names[max(0,k-1):k+2]:
                    push = np.maximum(push,.92*np.minimum(pushes[other][0],5.))
                grid = grids[name]
                core_ = grid[3:4]
                grids[name] = core_+(grid-core_)*(1+push/8.5*pushes[name][2])[None,:,None]+pushes[name][1]*push[:,None]
            self.close(grids,lifts)
            for name,grid in grids.items():
                # Pushed off its own leg, evened out and held to its length in turn, or the cloth folds over itself at a sharp knee and its lining shows.
                # The other leg only nudges it aside: pushed outward, a petal between the legs would travel along the whole of a thigh that points forward.
                way = pushes[name][1]*.7        # one direction a row
                grid = self.unrolled(grid)
                for more in (1.7,1.7,1.7,1.4):
                    grid = outside(grid,sign,self.leg_capsules(more),way,1)
                    grid = self.even(shove(grid,self.leg_capsules(-.9,only=other)))
                    grid = self.unrolled(self.held_to(grid,LONG/(grid.shape[1]-1)*1.1))
                grid = self.even(outside(grid,sign,self.leg_capsules(1.6),way,1))
                grid = outside(grid,sign,self.leg_capsules(1.),way,1)
                sheet = Drape(self.on_deck(grid,1.0),sign,3)
                self.sheets[side,name] = sheet
                flat = self.flats[side,name]
                self.lay(f'{side} petal {name}','Hips',self.on_deck(flat.on(sheet)),flat)
        self.own_leg = None

    @staticmethod
    def held_to(grid, step):
        """A sheet whose rows are at most step mm apart down every column: cloth does not stretch."""
        down = np.diff(grid,axis=1)
        size = np.maximum(1e-6,np.linalg.norm(down,axis=2,keepdims=True))
        return np.concatenate([grid[:,:1],grid[:,:1]+np.cumsum(down*np.minimum(1,step/size),1)],1)

    @staticmethod
    def unrolled(grid):
        """A petal lies over the thigh and falls from there, one bend of 105 degrees at most. Where a fast blow has rolled it up, it goes on straight from the
        place where it turned too far."""
        down = np.diff(grid,axis=1)
        size = np.maximum(1e-6,np.linalg.norm(down,axis=2,keepdims=True))
        ways, first = down/size, unit(down[:,:5].mean((0,1)))
        far = ways@first<-.26
        if not far.any():
            return grid
        for c in np.flatnonzero(far.any(1)):
            j = int(far[c].argmax())
            ways[c,j:] = ways[c,j-1] if j else first
        return np.concatenate([grid[:,:1],grid[:,:1]+np.cumsum(ways*size,1)],1)

    # ---- the train ----
    def cape(self, frame, travel, speed, spin, draw):
        """From the shoulder blades to the shins, wider as it falls, round at the hem. It never swings through the legs, the arms or the robe."""
        q = self.frame('Hips')
        down, lying = self.fall()
        back = q@Y
        hip, high = self.position('Hips'), self.position('Spine2')
        bodies = [(hip+travel,high+travel,8.0)]
        arms = [(a+travel,b+travel,r) for shoulder,elbow,hand,_ in self.arms_now.values() for a,b,r in ((shoulder.lerp(elbow,.25),elbow,4.0),(elbow,hand,3.2))]
        # A shin that lies on the deck straight behind it, under a thigh that stands, is no hindrance: pushed along the whole of it, the hem would fold over
        # itself. Under a thigh that slopes back the train rests on both.
        legs = self.leg_capsules(2.8)
        for i in range(0,len(legs),3):
            stands = min(1,max(0,(abs((legs[i][1]-legs[i][0]).normalized().z)-.68)/.14))
            for k in (i+1,i+2):
                a, b, r = legs[k]
                legs[k] = a, b, r*(1-stands*min(1,max(0,(abs((b-a).normalized().dot(back))-.78)/.14)))
        limbs = legs+[(a-travel,b-travel,r) for a,b,r in arms]
        level = V((back.x*.25,max(.4,back.y),0)).normalized() if lying<.7 else V()
        spine, bowed = (hip-high).normalized(), 0
        bowed = min(1,max(0,(.93-spine.dot(down))/.35))         # how far the trunk leans out of the way the train falls
        chains = []
        for c in range(CORDS):
            s = 2*c/(CORDS-1)-1
            root = self.at(4.75-.35*(1-s*s),180+70*s,.9)
            out = q@radial(radians(180+58*s))
            guide, links = [root+travel], 12
            for i in range(links):
                t = (i+.5)/links
                gust = self.flutter*(self.wave(frame,.27,c*.5-4.6*t)+.5*self.wave(frame,.43,c*.8-6.4*t))
                rest = bowed*min(1,max(0,(22-t*TRAIN[1])/10))       # over the back it goes with the back
                aim = down.lerp(spine,rest)+out*((.14+.34*abs(s)**1.5)*(1-lying))*(1-.6*rest)+(back*.5-Z*1.2)*lying*(1-t)
                aim += level*((.16*(1-rest)+self.lean*(.35+.9*t)+gust*(.25+t))*(1-lying)+.6*speed*t)+(q@X)*(-s*.18*t)+Z*(.22*spin*t)
                guide.append(guide[-1]+aim.normalized()*(TRAIN[1]/links))
            # It is heavy: it goes on when the body has stopped.
            force = V((0,.03+.2*speed,-.07+.02*sin(frame*.3+c)))
            # Not further than this from where it would hang, or its cords cross in a fast turn and the sheet runs through itself.
            chains.append(self.solve(f'Train {c}',guide,force,.18,.80,bodies,.7,leash=17.))
        if not draw:
            return
        grid = self.fine(chains,33,33,travel)
        sheet = Drape(grid,1,3)
        u, v = np.linspace(0,1,33)[:,None], np.linspace(0,1,33)[None,:]
        grid = grid+sheet.n*((.62*np.sin(u*27+.4)+.34*np.sin(u*15+2.2+v*1.5))*np.clip((v-.1)*1.3,0,1)*1.1)[...,None]
        grid = shove(grid,[(a-travel,b-travel,r) for a,b,r in bodies])
        skirt = np.concatenate([(s.p+s.n*1.1)[::2,::2].reshape(-1,3) for s in self.sheets.values()])
        # And the obi, the knot on it and, as far as the trunk is bowed, the back it then lies on.
        skirt = np.concatenate([skirt,np.concatenate([self.round(k,np.arange(90,271,15),2.8) for k in (1.0,1.5,2.0)]+[self.round(k,np.arange(140,221,16),4.6-3.*(1-bowed)) for k in (1.2,1.55,1.9)]+[self.round(k,np.arange(95,266,17),1.2-4.*(1-bowed)) for k in (2.6,3.2,3.8,4.4)])])
        for _ in range(2):
            grid = self.even(clear(grid,1,limbs,back,skirt))
        grid = clear(grid,1,limbs,back)
        grid = self.on_deck(self.even(self.behind(self.give_way(grid))),.75)
        self.lay('Train','Spine1',self.on_deck(self.flats['train'].on(Drape(grid,1,2)),.6),self.flats['train'])

    def give_way(self, grid):
        """The train behind an arm that is on the camera's side of the body: it is pressed away from the camera there, and its neighbours with it."""
        middle, points = self.position('Spine2').x+1, []
        chest, at = self.frame('Spine2'), self.position('Spine2')
        # With the back to the camera an arm ahead of the body is under the train, and stays there. One that reaches behind the back is over it.
        turned = max(0,-(chest@Y).x)
        over = np.array(tuple(chest@Y))
        for side,(shoulder,elbow,hand,_) in self.arms_now.items():
            line = [shoulder.lerp(elbow,.35+.65*i/6) for i in range(7)]+[elbow.lerp(hand,i/6) for i in range(1,7)]+[hand+(hand-elbow).normalized()*2.5]
            points.append(np.array([tuple(p+X*3.0) for p in line]))
        if self.bell is not None:
            points.append(self.bell[::2,6::2].reshape(-1,3)+[.6,0,0])
        points = np.concatenate(points)
        points = points[(points[:,0]<middle)&((points-np.array(tuple(at)))@over>(-99 if turned<.45 else 5.5))]
        if not len(points):
            return grid
        aside = np.hypot(grid[...,None,1]-points[:,1],grid[...,None,2]-points[:,2])
        need = np.max(np.where(aside<4.2,points[:,0]+.9-grid[...,None,0],0),axis=2).clip(0,18)
        field = need
        for _ in range(12):
            m = np.pad(field,1,'edge')
            field = np.maximum(need,(m[1:-1,1:-1]*2+m[2:,1:-1]+m[:-2,1:-1]+m[1:-1,2:]+m[1:-1,:-2])/6)
        grid = grid.copy()
        grid[...,0] += field
        return grid

    # ---- the bell sleeve ----
    def along(self, t, arm):
        """A place on an arm: 0 the shoulder, 1 the elbow, 2 the hand. Below 0 it goes on into the robe."""
        shoulder, elbow, hand, _ = arm
        if t<0:
            return shoulder+self.frame('Spine2')@V((-t*9,0,-t*1.5))       # toward the neck: this is the right arm
        return shoulder.lerp(elbow,t) if t<1 else elbow.lerp(hand,t-1)

    def rounded(self, t, arm):
        """The same, but round the bend of the elbow."""
        return (self.along(t-.18,arm)+self.along(t,arm)*2+self.along(t+.18,arm))*.25

    def sleeve(self, frame, travel, speed, spin, draw):
        """One great sleeve that hangs from the right arm. Its upper edge is the arm; what hangs follows a beat later."""
        arm = self.arms_now['Right']
        shoulder, elbow, hand, _ = arm
        raised = min(1,max(0,((hand-shoulder).normalized().z+.1)/.9))
        raised = raised*raised*(3-2*raised)
        self.bell_end = end = 1.86-.58*raised               # it slides to the elbow of a raised arm, and gathers there
        behind_ = self.frame('Spine2')@Y
        behind_.x = 0           # it hangs in the plane of the picture, so its broad side is seen
        poke = elbow-(shoulder+hand)*.5
        poke.x *= .2
        deep = lambda t: (1-.5*raised)*keyed([(-.25,0),(.05,.4),(.45,3.6),(.9,8.6),(1.35,13.6),(1.86,17.6)],min(1.86,t*1.86/end if t>1 else t))[0]
        roots, chains = [], []
        for number,h in enumerate(HANGS):
            t = min(end,h*end/1.86)
            root = self.rounded(t,arm)
            on = (self.along(t+.2,arm)-self.along(t-.2,arm)).normalized()
            fall = -Z-on*(-Z).dot(on)
            side = poke-on*poke.dot(on)
            side = side.normalized()*min(1,side.length/3) if side.length>.1 else V()
            aim = fall+(side+(behind_-on*behind_.dot(on))*.5)*(.75*(1-min(1,fall.length)))+behind_*(.7*raised)
            aim = aim.normalized() if aim.length>.05 else on.orthogonal()
            size = keyed([(0,2.),(.3,4.),(.75,9.),(1.1,12.6),(1.45,16.4),(1.8,19.2)],h)[0]
            guide = [root+travel]
            for i in range(4):
                way = aim.lerp(-Z,.15+.2*i)+Y*(self.lean*.25*(i+1)/4)+behind_*(.45*raised)
                guide.append(guide[-1]+way.normalized()*(size/4))
            bodies = [(shoulder+travel,elbow+travel,2.6),(elbow+travel,hand+travel,2.2)]
            # Never further from where it hangs than this, or in a fast blow it trails along the arm and the bell is wrung inside out.
            chain = self.solve(f'Bell {number}',guide,V((0,.05*speed,-.05)),.17,.80,bodies,.8,leash=size*.8)
            roots.append(root)
            chains.append([(p-travel-root)/size for p in chain])
        if not draw:
            return
        t = -.25+(end+.25)*np.arange(ROWS)/(ROWS-1)
        centre = array([self.rounded(x,arm) if x>.1 else self.along(x,arm) for x in t])
        on = unit(array([self.along(x+.25,arm)-self.along(x-.25,arm) for x in t]))
        # What hangs at each row, between the two nearest pendulums.
        h, spots = np.clip(t*1.86/end,HANGS[0],HANGS[-1]), np.array(HANGS)
        k = np.minimum(np.searchsorted(spots,h,'right')-1,len(HANGS)-2)
        f = ((h-spots[k])/(spots[k+1]-spots[k]))[:,None,None]
        swung = np.array([array(c) for c in chains])
        hang = swung[k]*(1-f)+swung[k+1]*f
        across = lambda v: v-on*(v*on).sum(1,keepdims=True)
        want = across(hang[:,3]-hang[:,0])+across(np.tile(np.array(tuple(behind_)),(ROWS,1)))*.35
        # Which way is down is settled once, on the forearm, and carried along the arm from there. If every row asked gravity for itself, a sleeve on an arm
        # whose upper half hangs straight down would turn over at the elbow and show its lining.
        low, start = np.zeros((ROWS,3)), int(np.argmin(abs(t-min(end,1.35))))
        low[start] = unit(want[start])
        for way_ in (1,-1):
            for j in range(start+way_,ROWS if way_>0 else -1,way_):
                v = low[j-way_]-on[j]*low[j-way_].dot(on[j])
                v = unit(v if np.linalg.norm(v)>.05 else want[j])
                low[j] = unit(v+want[j]*.5*max(0,want[j].dot(v)))
        side = np.cross(low,on)
        outer = np.array(tuple(self.frame('Spine2')@-X*.6))+[-.8*np.clip((self.position('Spine2').x-shoulder.x)/3,-1,1),0,0]
        hand_ = 1 if side[start].dot(outer)>=0 else -1
        side *= hand_
        # Toward the shoulder the sleeve is twisted until the crest is on the outside of the arm, a quarter turn at most.
        crest = unit(across(np.tile(outer+np.array(tuple(self.frame('Spine2')@Z*.25)),(ROWS,1))))
        twist = np.clip(np.arctan2((np.cross(side,crest)*on).sum(1),(side*crest).sum(1)),-1.75,1.75)
        ease = np.clip((.95-t)/.75,0,1)
        twist = (twist*ease*ease*(3-2*ease))[:,None]
        turn = lambda v: v*np.cos(twist)+np.cross(on,v)*np.sin(twist)
        side, low = turn(side), turn(low)
        r = np.interp(t,(-.25,-.05,.25,.9,1.4,1.86),(1.8,3.1,3.65,3.35,3.3,3.5))
        b, flare = np.array([deep(x) for x in t]), np.clip((t-1.1)/.7,0,1)
        m = np.minimum(3,(HANGING*4).astype(int))
        drop = (hang[:,m]+(hang[:,m+1]-hang[:,m])*(HANGING*4-m)[None,:,None])*(b+r*.55)[:,None,None]
        # Whatever the pendulums do, what hangs stays on its own side of the arm.
        deepest = (drop*low[:,None]).sum(2)
        drop += low[:,None]*(np.maximum(deepest,HANGING[None]*r[:,None]*.7)-deepest)[...,None]
        ripple = .42*flare[:,None]*HANGING*np.sin(np.arange(ROWS)[:,None]*1.1+3*HANGING)
        over = -low[:,None]*(r[:,None]*UP*.95)[...,None]+side[:,None]*(r[:,None]*OUT)[...,None]
        under = drop+side[:,None]*(r[:,None]*OUT*(1-.25*HANGING)+ripple)[...,None]+on[:,None]*(1.6*flare[:,None]*HANGING)[...,None]
        grid = np.moveaxis(centre[:,None]+np.where((UP>=0)[None,:,None],over,under),0,1)
        # Smooth down its length, so the elbow leaves no edge.
        for _ in range(6):
            grid[:,1:-1] = (grid[:,:-2]+grid[:,1:-1]*2+grid[:,2:])/4
        # In the crook of a sharply bent arm its rings would run through each other and show the lining. Round the arm each keeps its place after the last;
        # what hangs may sag past it.
        after, round_ = unit(on[1:]+on[:-1])[None], np.clip(1-HANGING*1.6,0,1)[:,None]
        for _ in range(10):
            short = (np.maximum(0,.22-((grid[:,1:]-grid[:,:-1])*after).sum(2))*round_)[...,None]*after*.5
            grid[:,1:] += short
            grid[:,:-1] -= short
        # It lies outside the robe and the legs. The camera looks along X: moved that way nobody sees it go.
        near = self.position('Spine2').x-shoulder.x
        way = V((-1,0,0)) if near>=0 else V((1,0,0))
        keep = min(1,abs(near)/2.5)
        trunk = [(self.position('Hips'),self.position('Spine2'),7.4*keep),(self.position('Spine2'),self.position('Neck'),6.2*keep)]+[(a,b,r*keep) for a,b,r in self.leg_capsules(2.2)]
        body = grid[:,5:]
        need = exits(body,np.array(tuple(way))[None,None],trunk).max(0)
        for (_,name),sheet in self.sheets.items():
            pts = sheet.p[::2,::3].reshape(-1,3)
            flat = body.reshape(-1,1,3)
            aside = np.hypot(flat[...,1]-pts[None,:,1],flat[...,2]-pts[None,:,2])
            over = ((pts[None,:,0]-flat[...,0])*way.x+1.2)*np.clip(2.4-aside/1.6,0,1)
            need = np.maximum(need,np.clip(over.max(1),0,14).reshape(body.shape[:2]).max(0)*keep)
        need = np.concatenate([np.zeros(5),need])
        for _ in range(6):
            need = np.maximum(need,np.convolve(np.pad(need,1,'edge'),[.25,.5,.25],'valid')) if _<3 else np.convolve(np.pad(need,1,'edge'),[.25,.5,.25],'valid')
        need[0] = 0
        aside = np.array(tuple(way))*need[None,:,None]
        if near<0:
            # Away from the camera only what hangs down goes. Round the arm the sleeve stays, or the bound forearm would be left in front of it.
            aside = aside*np.minimum(1,HANGING*2.2)[:,None,None]
        self.bell = self.on_deck(grid+np.array(tuple(way))*need[None,:,None],.8)       # where the train takes it to be (give_way)
        grid = self.on_deck(grid+aside,.8)
        middle = grid.mean(0,keepdims=True)
        n = np.cross(np.gradient(grid,axis=1),np.gradient(grid,axis=0))
        sign = 1 if (n*(grid-middle)).sum()>0 else -1
        sheet = Drape(grid,sign,1)
        sheet.n[0] = sheet.n[-1] = (sheet.n[0]+sheet.n[-1])/2
        self.lay('Bell sleeve','RightArm',self.on_deck(self.flats['bell'].on(sheet),.6),self.flats['bell'])

    # ---- arms ----
    def reach_arms(self, frame, draw):
        """Shoulder, elbow, hand and the way a grip runs through it, for each arm, and where each crescent is."""
        chest, out = self.frame('Spine2'), {}
        middle = self.position('Spine2').x
        self.steel = None
        lines = []
        for held in self.held:
            side = held.side
            main = held is self.held[0]
            sign = -1 if side=='Right' else 1
            joint, bend, hand = self.position(side+'Arm'), self.position(side+'ForeArm'), self.grip(side)
            shoulder, haft = joint+chest@V((.5*sign,0,.2)), None
            upper, lower = (bend-joint).length, (hand-bend).length
            free = seen = self.beside(side,hand,12.4,9.6)
            if draw and held.at=='hand':
                blade, slide = self.level(held,self.at_frame('slide' if main else 'off_slide',0,frame))
                line = self.blade_line(free,blade,slide,held,main)
                other = 'Left' if side=='Right' else 'Right'
                joints = [self.position(other+n) for n in ('Arm','ForeArm','Hand')]
                free = free+X*self.apart(line,middle,joints)
                line = self.blade_line(free,blade,slide,held,main)
                lines.append(line)
                self.steels[side] = line
                haft = blade
                if not hasattr(held,'home'):
                    held.home = held.rest.copy()
                turn = (self.rig.matrix_world@self.bone(side+'Hand').matrix).to_quaternion().inverted()
                held.rest = held.home+turn@((blade*slide+free-hand)/1000/self.rig.matrix_world.to_scale().x)
            elbow = self.bent(shoulder,bend+chest@V((.5*sign,0,0)),seen,upper*1.02,lower*1.02)
            elbow = self.beside(side,elbow,10.6,8.0)+X*((free.x-seen.x)*.6)
            out[side] = shoulder, elbow, free, haft
        if lines:
            self.steel = np.concatenate(lines)
        return out

    def blade_line(self, hand, blade, slide, held, main):
        """Points down the middle of a crescent, from its pommel to its point, along its curve."""
        x = np.linspace(-8,TIP[0],24)
        roll = radians(self.at_frame('roll' if main else 'off_roll',0,self.now))
        flat = radial(-radians(held.yaw))
        up = (Z*cos(radians(held.aim))-flat*sin(radians(held.aim)))*cos(roll)
        rise = np.array([bow(max(0,(v-GUARD)/(TIP[0]-GUARD))) for v in x])
        return np.array(tuple(hand))+(x+slide)[:,None]*np.array(tuple(blade))+rise[:,None]*np.array(tuple(up))

    def apart(self, line, middle, joints):
        """How far along the camera's axis a hand must move for its crescent to pass in front of the robe, or behind it on the far side. Nobody sees it move."""
        cloth = np.concatenate([sheet.p[::2,::2].reshape(-1,3) for sheet in self.sheets.values()]+
                               [self.round(k,np.arange(0,360,24),1.4) for k in (1,1.8,2.6,3.4,4.2,5)])
        limb = np.array([tuple(a.lerp(b,i/6)) for a,b in zip(joints,joints[1:]) for i in range(7)])
        legs = np.array([tuple(a.lerp(b,i/5)+V((s*r,0,0))) for a,b,r in self.leg_capsules(.3) for i in range(6) for s in (-1,1)])
        cloth = np.concatenate([cloth,legs,limb-[3.2,0,0],limb+[3.2,0,0]])
        near = min(1,max(-1,(middle+1-line[8,0])/1.2))        # 1 on the camera's side of the body, -1 on the far one
        aside = np.sqrt(((line[:,None,1:]-cloth[None,:,1:])**2).sum(2))
        cover = np.clip(2.6-aside/2,0,1)
        if near>=0:
            over = ((line[:,0][:,None]-cloth[None,:,0]+2.4)*cover).max()
            return -min(18,max(0,over))*near
        over = ((cloth[None,:,0]-line[:,0][:,None]+2.4)*cover).max()
        return min(18,max(0,over))*-near

    def level(self, held, slide):
        """Tip a crescent up until it rests on the deck."""
        height = self.grip(held.side).z
        roll = radians(self.at_frame('roll' if held is self.held[0] else 'off_roll',0,self.now))
        points = [(p.x+slide,p.z*cos(roll)+p.y*sin(roll)) for p in held.solid.vertices[::3]]
        for _ in range(120):
            s, c = sin(radians(held.aim)), cos(radians(held.aim))
            low, end = min((x*s+z*c,x) for x,z in points)
            if height+low>=.6*self.ink-.01:
                break
            held.aim += (1 if c>=0 else -1)*(1 if end>0 else -1)
        return radial(-radians(held.yaw))*cos(radians(held.aim))+Z*sin(radians(held.aim)), slide

    def arm(self, side):
        shoulder, elbow, hand, haft = self.arms_now[side]
        fore = hand-elbow
        up, low = (elbow-shoulder).normalized(), fore.normalized()
        sign = -1 if side=='Right' else 1
        q = self.frame('Spine2')
        long = fore.length
        u, v = axes(fore,self.frame(side+'ForeArm')@Y)
        if side=='Left':
            # The plain arm: a plum sleeve, full at the elbow, caught in a wine cuff.
            cloth = Shape()
            bend = up.lerp(low,.5).normalized()
            path = [shoulder-q@X*sign*2.6+q@Z*.2,shoulder,shoulder.lerp(elbow,.3),shoulder.lerp(elbow,.62),shoulder.lerp(elbow,.86),elbow+bend*.2,elbow+low*1.6,elbow+low*3.2,elbow+low*4.4]
            cloth.cord(smooth(path),[2.2,2.8,3.2,3.3,3.25,3.15,3.1,3.15,3.3,3.45,3.5,3.55,3.6,3.55,3.3,2.8,2.2],lambda i,j: 'robedark' if j in (8,9,10) else 'robe',n=16)
            self.articulated('Left sleeve','LeftArm',cloth)
        # Under the bell there is only a dark sleeve. Both forearms are bound, the right one in wine, the left one in linen.
        bound = Shape()
        # The right one only from where one can look up the bell: further in it could do nothing but come through.
        start = 4.2 if side=='Left' else max(1.0,(self.bell_end-1.5)*long)
        stop = long-2.5
        stations, tones = [(start,1.9),(start+.05,2.55)], []
        a, b = ('wrap','wrapshade') if side=='Left' else ('wine','winedark')
        for k in range(4):
            t0, t1 = k/4, (k+1)/4
            wide = lambda t: 2.45-.75*t
            stations += [(start+.1+(stop-start-1)*t0,wide(t0)),(start+(stop-start-1)*t1,wide(t1)+.12)]
        tones = lambda i,j: a if i%2 else b
        bound.profile(elbow,u,v,[(h,w,w) for h,w in stations],lambda i,j: b if i%2==0 or j in (10,11,12,13) else a,n=18)
        bound.profile(elbow,u,v,[(stop-1.0,1.4,1.4),(stop-.98,1.98,1.98),(stop+.05,1.9,1.9),(stop+.07,1.3,1.3)],['brass','brasslit','brass'],n=18)
        self.articulated(side+' cuff',side+'ForeArm',bound)
        self.hand(side,elbow,hand,haft,low)

    # ---- legs ----
    def leg(self, side):
        """Loose trousers that bell over the shin and are caught above the ankle. The right shin is laced like Kage's, the left one is wound in linen."""
        top, knee, ankle = self.legs_now[side]
        limbs = self.who['limbs']
        hip = self.position('Hips')
        thigh, shin = knee-top, ankle-knee
        size, on = limbs['thigh'], shin.normalized()
        u, v = axes(shin,self.frame(side+'Leg')@X)
        path = smooth([hip.lerp(top,.55)-thigh*.04,top.lerp(knee,.18),top.lerp(knee,.5),top.lerp(knee,.8),knee+(on-thigh.normalized())*.3,knee+shin*.18,knee+shin*.36,knee+shin*.52,knee+shin*.62])
        wide = [.8,.94,1.04,1.1,1.13,1.15,1.16,1.17,1.19,1.23,1.27,1.31,1.33,1.30,1.18,.92,.64]
        path = array(path)
        for _ in range(3):
            path[1:-1] = (path[:-2]+path[1:-1]*2+path[2:])*.25
        path = array(smooth([V(p) for p in path]))
        count, n = len(path), 36
        assert count==TROUSER
        wide = np.interp(np.arange(count)/(count-1),np.arange(len(wide))/(len(wide)-1),wide)
        t, k = np.arange(count)/(count-1), tau*np.arange(n)/n
        axes_, a_ = unit(path[np.minimum(count-1,np.arange(count)+1)]-path[np.maximum(0,np.arange(count)-1)]), np.array(tuple(u))
        ways = np.zeros((count,n,3))
        for i,axis in enumerate(axes_):
            a_ = unit(a_-axis*a_.dot(axis))
            ways[i] = np.cos(k)[:,None]*a_+np.sin(k)[:,None]*np.cross(axis,a_)
        # Pleats, and what is loose hangs: the cloth sags over the band below the calf.
        pleat = 1+(.035+.05*t)[:,None]*np.cos(k*9)[None,:]*np.minimum(1,t*3)[:,None]*np.where(np.arange(count)<count-1,1,.3)[:,None]
        rings = path[:,None]+ways*(size*wide[:,None]*pleat)[...,None]
        rings[...,2] -= (1.8*np.maximum(0,t-.55))[:,None]*np.maximum(0,.4-ways[...,2])
        self.lay(side+' trousers',side+'UpLeg',rings.reshape(-1,3),self.models['trousers'])
        r, bound = limbs['shin'], Shape()
        spot = lambda t,w: (shin.length*t,r*w,r*w*1.05)
        if side=='Right':
            bound.profile(knee,u,v,[spot(.56,1.0),spot(.60,1.06),spot(.8,.84),spot(.96,.76),spot(1.02,.66)],['trouserdark']*4,n=20)
            def laces():
                for way in (-1,1):
                    line = [knee+shin*(.60+.36*k/40)+(u*cos(way*(k/40*tau*1.5)+.4)+v*sin(way*(k/40*tau*1.5)+.4)*1.05)*(r*(1.10-.30*k/40)+.12) for k in range(41)]
                    bound.cord(line,.30,'winelit',n=6)
                for t,w in ((.60,1.12),(.955,.84)):
                    bound.cord([knee+shin*t+(u*cos(k)+v*sin(k)*1.05)*(r*w) for k in (tau*j/24 for j in range(24))],.36,'winelit',n=6,loop=True)
            bound.drawn(.5,laces)
        else:
            stations = [spot(.56,1.0),spot(.58,1.14)]
            for k in range(4):
                stations += [spot(.585+.095*k,1.10-.09*k),spot(.675+.095*k,1.06-.09*k)]
            stations.append(spot(1.02,.66))
            bound.profile(knee,u,v,stations,lambda i,j: 'wrapshade' if i%2==1 or j in (11,12,13,14) else 'wrap',n=20)
        self.articulated(side+' shin',side+'Leg',bound)
        self.cuff(side,knee,ankle)

    def cuff(self, side, knee, ankle):
        """The top of the tabi: cloth from the shoe to the shin, round the ankle at whatever angle the foot stands."""
        foot, on = self.frame(side+'Foot'), (knee-ankle).normalized()
        up, ahead = foot@Z, foot@-Y
        # From inside the shoe, along the foot, over into the line of the shin.
        path = [ankle-up*1.5,ankle-up*.1+on*.2,ankle+(up*.5+on*.9),ankle+on*1.9+up*.15,ankle+on*2.5,ankle+on*2.55,ankle+on*3.5,ankle+on*3.75]
        wide, deep = (2.0,2.32,2.34,2.28,2.24,2.5,2.42,2.2), (2.4,2.62,2.55,2.42,2.34,2.6,2.5,2.26)
        a, rings = tau*np.arange(20)/20, []
        for i,p in enumerate(path):
            axis = up.lerp(on,min(1,i/3.5)).normalized()
            fore = ahead-axis*ahead.dot(axis)
            # A foot that points straight along the shin has no ahead left: then the shin's own.
            fore = fore.normalized() if fore.length>.2 else (self.frame(side+'Leg')@-Y).normalized()
            fore = (fore-axis*fore.dot(axis)).normalized()
            side_ = axis.cross(fore)
            rings.append(np.array(tuple(p))+np.outer(np.cos(a)*deep[i],tuple(fore))+np.outer(np.sin(a)*wide[i],tuple(side_)))
        self.lay(side+' cuff of the shoe',side+'Foot',np.concatenate(rings),self.models['cuff'])

    # ---- the head ----
    def headroot(self):
        """The place the head turns about and its turn, with the chin and the loll of the clip."""
        q = self.frame('Head')
        chin, loll = (radians(self.at_frame(name,0,self.now)) for name in ('chin' if 'chin' in self.clip else 'nod','loll'))
        if chin:
            q = Matrix.Rotation(chin,3,q@X).to_quaternion()@q
        if loll:
            ahead = q@-Y
            # Toward the camera, whichever way it looks.
            q = Matrix.Rotation(loll,3,(q@Z).cross(-X).normalized() if abs((q@Z).x)<.9 else ahead).to_quaternion()@q
        return self.position('Head')+q@self.skull, q

    @staticmethod
    def radii(face):
        """How far a mask reaches from the middle of the head, by direction round from its nose (72 of them) and height (0 to 14)."""
        z = np.clip(np.arange(29)*.5,face['form'][0][0],face['form'][-1][0])[:,None]
        x, y = skins(face,(tau*np.arange(361)/360-pi)[None,:],z)
        table = np.zeros((29,72))
        np.maximum.at(table,(np.broadcast_to(np.arange(29)[:,None],x.shape),np.rint(np.arctan2(x,-y)/tau*72).astype(int)%72),np.hypot(x,y))
        for _ in range(3):
            table = np.maximum(table,np.roll(table,1,1)*.25+table*.5+np.roll(table,-1,1)*.25)
        return table

    def turn_faces(self):
        """Which way each face looks now, radians round from ahead of the head, and how much it leads: 1 looks ahead, 0 behind."""
        base, q = self.headroot()
        turn = radians(self.at_frame('face',0,self.now))
        camera = q.inverted()@-X
        toward, plain = atan2(camera.x,-camera.y), hypot(camera.x,camera.y)
        # radial() counts round from ahead over the left. The faces go over the right, toward the camera first, as head_yaw does.
        self.facing = {}
        for name,at in (('smile',-turn),('lean',pi-turn)):
            # A face opens to the camera in profile, and looks straight where it looks when it faces the camera or away from it. Both ways without a jump.
            lead, (least, most) = .5+.5*cos(at), OPEN[name]
            self.facing[name] = wrap(at+(least+(most-least)*lead)*sin(wrap(toward-at))*plain), lead

    def face_place(self, name, points):
        """Points of a face model in the world."""
        base, q = self.headroot()
        turn = np.array((q.to_matrix()@Matrix.Rotation(self.facing[name][0],3,'Z')))
        return np.asarray(points)@turn.T+np.array(tuple(base))

    def show_faces(self, frame):
        gone = frame>=self.clip.get('dies',1e9)
        base, q = self.headroot()
        self.lay('Skull','Head',array(self.skull_model.vertices)@np.array(q.to_matrix()).T+np.array(tuple(base)),self.skull_model)
        for name,face,eye in (('smile',SMILE,SMILE_EYE),('lean',LEAN,LEAN_EYE)):
            model, marks = self.faces[name]
            place = lambda solid: self.face_place(name,[tuple(v) for v in solid.vertices])
            new = name+' face' not in self.parts
            ob = self.lay(name+' face','Head',place(model),model,.42)
            if new:
                # The inner line round a black face is a dull rose, so that one reads in front of the other. The outer one stays black.
                ob.modifiers['Ink contour'].material_offset = 1
            self.lay(name+' marks','Head',place(marks),marks,0,False)
            lead = self.facing[name][1]
            eyes = Solid()
            for s in (-1,1):
                upper, lower = ([(a*s,z) for a,z in line] for line in eye)
                ring, n = lids(upper,lower,face,.26,.62+.38*lead)
                fill(eyes,ring,n,'white')
            self.lay(name+' eyes','Head',place(eyes),eyes,0,False).hide_render = gone
        ran = self.at_frame('crack',0,frame)
        points = np.array([tuple(v) for v in self.crack.vertices])
        if ran>0:
            # Each piece opens as the crack gets to it. What it has not reached is folded away on one point.
            quads = points.reshape(-1,4,3)
            open_ = np.clip((ran*1.05-self.when.reshape(-1,4))/.06,0,1)[...,None]
            points = (quads[:,:1]+(quads-quads[:,:1])*open_).reshape(-1,3)
        if ran>0 or 'crack' in self.parts:
            self.lay('crack','Head',self.face_place('smile',points),self.crack,0,False).hide_render = ran<=0
        ahead = 'smile' if self.facing['smile'][1]>=.5 else 'lean'
        face, eye = (SMILE,SMILE_EYE) if ahead=='smile' else (LEAN,LEAN_EYE)
        a = (eye[0][2][0]+eye[0][3][0]+eye[1][2][0]+eye[1][3][0])/4
        z = (eye[0][2][1]+eye[0][3][1]+eye[1][2][1]+eye[1][3][1])/4
        both = [V(p) for p in self.face_place(ahead,[tuple(skin(face,a*s,z,.3)) for s in (-1,1)])]
        near = min(both,key=lambda p:p.x)
        # On the eye that is seen from the side, between the two when the face is turned to the camera.
        look = V(self.face_place(ahead,[(0,-1,0)])[0])-V(self.face_place(ahead,[(0,0,0)])[0])
        self.eye = near.lerp((both[0]+both[1])/2,max(0,-look.x)**2)*.001
        self.eye_facing = look.x<.45

    def hood(self):
        """Plum cloth over the crown, open round both faces wherever they look, combed up into the bun."""
        base, q = self.headroot()
        a = tau*np.arange(AROUND)/AROUND
        off = lambda name: (a-self.facing[name][0]+pi)%tau-pi           # how far round from the middle of each face
        low = np.max([np.interp(np.abs(off(name)),*zip(*HEM[name])) for name in HEM],axis=0)
        z = low+(12.4-low)*np.arange(6)[:,None]/5
        # How far out the cloth lies: over both masks and over a round crown.
        far = 7.4*np.sqrt(np.maximum(.05,1-((z-7.2)/9.4)**2))
        for name,table in self.reaches.items():
            i, k = np.clip(z*2,0,27.99), np.broadcast_to((off(name)/tau*72)%72,z.shape)
            m, n = i.astype(int), k.astype(int)
            s, t = i-m, k-n
            far = np.maximum(far,(table[m,n%72]*(1-t)+table[m,(n+1)%72]*t)*(1-s)+(table[m+1,n%72]*(1-t)+table[m+1,(n+1)%72]*t)*s+.55)
        ray = np.stack([np.sin(a),-np.cos(a),0*a],1)
        up = np.array([0,0,1.])
        rows = [ray*r[:,None]+up*h[:,None] for r,h in zip(far,z)]
        side = np.array(tuple(KNOT.cross(X).normalized()))
        side = side if side[1]<0 else -side
        tie = np.array(tuple(TIE))+np.outer(np.sin(a),[1.55,0,0])+np.outer(np.cos(a),side*1.55)
        start, bend = rows[-1], rows[-1]+up*2.6-ray*.5
        rows += [start*(1-t)**2+bend*(2*t*(1-t))+tie*(t*t) for t in np.arange(1,9)/8]
        for i,ring in enumerate(rows):
            # The hem is a clean line; the folds deepen toward the knot.
            for _ in range(2 if i<7 else 1):
                ring = (np.roll(ring,1,0)+ring*2+np.roll(ring,-1,0))*.25
            rows[i] = ring+unit(ring-ring.mean(0))*(.30*min(1,i/(len(rows)-1)*2.2)*np.cos(tau*np.arange(AROUND)/5))[:,None]
        inside = [rows[2]*.93+up*.5,rows[0]*.93+up*.5]
        points = np.concatenate(inside+rows+[looped(rows[0]+ray*.05,rows[0].mean(0),.34)])
        self.lay('Hood','Head',self.on_deck(points@np.array(q.to_matrix()).T+np.array(tuple(base)),.6),self.models['hood'])
        place = lambda p: base+q@p
        up = q@KNOT
        x = q@X
        self.placed('Bun','Head','bun',place(TIE),Matrix((x,up.cross(x),up)).transposed())

    def cords(self, frame, travel, speed, spin, draw):
        """The cords that hold the mask: from the knot down beside each cheek, with a small bell and a tassel, and two short ends of the hood's own cloth."""
        base, q = self.headroot()
        strings = []
        for name,sign in (('right',-1),('left',1)):
            # Between the two faces, where the hood comes down furthest.
            between = [wrap((self.facing['smile'][0]+self.facing['lean'][0])/2+k*pi) for k in (0,1)]
            a = min(between,key=lambda t:abs(wrap(t-sign*pi/2)))
            low = max(keyed(line,abs(wrap(a-self.facing[n][0])))[0] for n,line in HEM.items())
            root = base+q@(radial(a)*7.9+Z*(low+.3))
            guide = [root+travel]
            for i in range(5):
                aim = -Z+Y*(self.lean*.4*(i+1)/5+.25*self.flutter*self.wave(frame,.37,sign-i*.6))+q@X*(sign*.12)
                guide.append(guide[-1]+aim.normalized()*2.1)
            body = [(self.position('Hips')+travel,self.position('Spine2')+travel,8.6),(self.position('Spine2')+travel,self.position('Neck')+travel,7.6)]
            chain = self.solve(f'Mask cord {name}',guide,V((0,.14*speed,-.10)),.20,.82,body,.9)
            strings.append((name,a,[self.beside_cheek(p-travel,a,base,q) for p in chain]))
        ends = []
        for number,(sign,long) in enumerate(((-1,12.5),(1,9.5))):
            root = base+q@(TIE+X*(sign*1.5)+KNOT*.5)
            back = q@Y
            level = V((back.x,back.y,0))
            level = level.normalized() if level.length>.25 else Y
            guide = [root+travel]
            for i in range(5):
                t = i/4
                aim = level*(1.0-.45*t+self.lean*.5*t)+Z*(.35-1.25*t+.6*speed*t+.4*self.flutter*self.wave(frame,.33,number*2-2*t))+q@X*(sign*(.45-.3*t))
                guide.append(guide[-1]+aim.normalized()*(long/5))
            chain = self.solve(f'Hood end {number}',guide,V((0,.05+.15*speed,-.05)),.26,.76,(),.8)
            ends.append([p-travel for p in chain])
        if not draw:
            return
        cord, bells = Shape(), Shape()
        for name,a,path in strings:
            path = smooth(smooth(path))
            cord.cord(path,.27,lambda i,j: 'brass' if (i+j)%4 else 'brassdark',n=7)
            way = (path[-1]-path[-4]).normalized()
            u, v = axes(way,X if abs(way.x)<.8 else Y)
            bells.profile(path[-1]+way*.7,u,v,[(-.95,.3,.3),(-.75,.75,.75),(-.2,1.08,1.08),(.1,1.12,1.12),(.2,1.0,1.0),(.75,.7,.7),(.95,.3,.3)],['brasslit','brass','brass','brassdark','brass','brassdark'],n=14)
            bells.profile(path[-1]+way*1.6,u,v,[(0,.35,.35),(.9,.72,.72),(3.4,1.05,1.05),(4.3,1.2,1.2),(4.32,.2,.2)],lambda i,j: 'winedark' if j%3==0 else 'winelit' if j%3==1 else 'wine',n=12)
        self.lay('Mask cords','Head',self.on_deck(np.array([tuple(v) for v in cord.vertices])),cord)
        self.lay('Mask bells','Head',self.on_deck(np.array([tuple(v) for v in bells.vertices])),bells)
        cloth = Shape()
        for number,path in enumerate(ends):
            path = smooth(smooth(path))
            leaf(cloth,path,[keyed([(0,.45),(.3,1.0),(.62,1.12),(.85,.7),(1,.04)],i/(len(path)-1))[0] for i in range(len(path))],(q@Z+q@X*.4),lambda i,j: 'hoodlit' if j in (0,1) else 'hooddark' if j in (5,6) else 'hood',.3)
        self.lay('Hood ends','Head',self.on_deck(np.array([tuple(v) for v in cloth.vertices])),cloth)

    @staticmethod
    def beside_cheek(p, a, base, q):
        """A point of a mask cord. As high as the faces it keeps to the seam between them, a radians round from ahead; under the chin it swings as it likes."""
        at = q.inverted()@(p-base)
        hold = min(1,max(0,(at.z+4)/3))
        if not hold:
            return p
        off = wrap(atan2(at.x,-at.y)-a)
        off += (max(-.16,min(.16,off))-off)*hold
        far = hypot(at.x,at.y)
        far += (max(7.7,min(9.4,far))-far)*hold
        return base+q@(radial(a+off)*far+Z*at.z)

    # ---- points for effects ----
    def anchors(self):
        """What the bones do not know (render.py): the eyes of the face that looks ahead, and the arms as they are drawn, metres. There is no scabbard."""
        arms = {name+side[0]:self.arms_now[side][k]/1000 for side in SIDES for name,k in (('elbow',1),('hand',2))}
        return dict(eyes=self.eye,scabbard=None,**arms)
