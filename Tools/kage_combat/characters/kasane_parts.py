"""Kasane's models and costume, after the cut-out of KasanePartSet.cs: a black face that is all brow, nose and underbite, a helmet with crescent horns and a
sunburst mon, two shoulder domes ruled like a ledger, a bone yoke and a sweeping mantle, a pale stole of accounts, a wine sash, a plated skirt over a wine
robe, paper talismans, greaves, and the Ledger Kusari. Needs Blender. Millimetres, upright: +X his left, -Y ahead, +Z up.

THE CHAIN, for animators. It runs from the ring of the sickle in his right hand to his left hand, is wound round his left forearm, comes out of the left fist
and ends in the weight. Every field below is one value for the clip or a list with one per exposure, and numbers ease from exposure to exposure. The names mean
what they mean in kage_yamigama_parts.py. A clip that says nothing has the chain wound up and the weight hanging under the left fist, swinging by itself.

  cast    mm from the middle of the left fist to the middle of the weight. None: it hangs there on its own and swings (that is simulated). 49.24 mm is a metre
          of the C#: MoveDef.Chain(frame, 2.8, ...) is cast 138
  swing   where to: degrees up from straight ahead, as in MoveDef.Chain. 0 ahead, 90 over the fist, 180 behind him, -90 straight down. Count on past 360 in a
          whirl: 90, 210, 330, 450 is one way round, and nothing ever takes the shorter way back
  bow     mm the chain bends off the straight line half way out, positive to its left as it flies (upward in a cast ahead, back into the curl of a whirl). 0 is taut
  land    (metres ahead, metres up) of the street, as kasane_reach.json gives a hit point: the weight is exactly there in that exposure, and cast and swing are
          not read. None in the other exposures
  coil    0 to 1: how much is wound on the left forearm. Left out it follows from how far the weight is out: 1 while it hangs, 0 from 95 mm on. Write it to
          have the arm bare in the second stance, or the chain wound up again round a caught man
  taut    0 to 1: how tight the length between the sickle's ring and the left hand is drawn. 0 is a loop that hangs and lags
  whip    1 while the weight is what strikes: the contact is then the weight. 0: the point of the sickle, or the clip's limb
  hooked  1: the weight has caught Kage, and an effect draws the chain from the left fist to him. Neither the weight nor any chain out of the fist is drawn. Off_Tip
          is the left fist then, or where cast or land say the weight is
  before  0 to 1: 1 draws the weight and its chain in front of him. 0 (the default) leaves them at the depth of his left hand, behind what is nearer
  air     1: he is in the air, so the sickle and the weight may go below the deck line of the strip

  An exposure in which the chain moves needs a source frame of its own, or it shows the same picture again: uniq() of order_chainthrower.py nudges held frames
  apart. Two pictures a third of a turn apart are as far as a whirl may go. A pendulum clip plays its drawings out and back, so a weight cannot go round in
  one: for a stance with a turning weight write the source as a splice whose time runs on, [(0,IDLE,1),(16,IDLE,14),(32,IDLE,1)], with loop and period 32.
  The highest number in frames has to be a whole one, as in every clip.
  A cast of more than 60 mm wants a canvas of its own for that clip: canvas = 2 * (30 + cast) / 118 or more.
  The first exposure of a blow flows out of the stance's chain and the last back into it, all fields alike.

THE SICKLE
  blade   write it in every clip: without it he puts the sickle in his sash
  roll    0 has the hook down, for a cut that falls or comes across. 1 turns it up, for one that rises, and is how the Idle carries it. It turns in his hand
          between the two. The point is 28.6 mm from the grip and 37 degrees off the haft, on the side of the hook: with roll 1 it lies at blade+37, with 0 at blade-37
  slide   mm the sickle has run forward through his right hand
  hands   'right' (the default), or 'both': the left hand takes the haft wherever it can reach it. The chain stays in it
  carry   'hand', 'back' (in the sash behind his right hip) or 'none' (gone, and the chain between the hands with it)
  left    what the left hand does when it is not on the haft: 'fist' (the default), 'open' (a palm) or 'loose'. right is the same for the other hand
wind      as in raikon_parts.py: 'calm', 'gust', 'gale' or a number. The mantle and the stole are heavy: they take less than half of it

FOR EFFECTS, in every drawing of the manifest: Blade_Hilt is the glowing seal on the sickle's collar and Blade_Tip the point of the hook. Off_Hilt is the left fist
and Off_Tip the middle of the weight, thrown or hanging. The anchor guard is the seal again, and scabbard is the weight again.

How it is made. As Raikon: what lies on cloth is modelled flat (x across, z down from the top, y = -lift) and warped onto the simulated sheet under it, so writing,
seals and plates follow the cloth and cannot cut through it. No piece belongs to two limbs.
"""
from math import atan2, cos, degrees, exp, hypot, pi, radians, sin, sqrt, tau
import bpy
import numpy as np
from mathutils import Matrix, Vector as V
from costume import X, Y, Z, smooth
from parts import Solid, radial
from wardrobe import SIDES, ArmorCostume, axes
from characters.kuroe_parts import keyed, leaf
from characters.raikon_parts import BEHIND, Drape, Flat, RaikonCostume, Shape, exits, noise, outside, panel, rivet, shove, smoothed, stroke
from characters.kasane import BODY, GUARD, METRE, TIP

INNER, OUTER = .32, .70         # his ink, as the wardrobe counts it: thin lines inside him, one strong contour round the whole of him
UNLIT = ('rose','rosechar','char','accent','hot','sumi','knuckle')      # one flat tone, whichever way they face
HAND = 1.3                      # his fists against Raikon's
HANG = 14.                      # mm of loose chain under his left fist to the middle of the weight
STREET = METRE/BODY             # mm of his to a metre of the street
LOOP = 47.                      # mm of chain between the ring of the sickle and the left hand
TURNS = 4                       # of chain round his forearm while it is wound up
PITCH, LONG, WIDE, WIRE = 2.35, 3.6, 2.45, .56       # a link: spacing, length, breadth, wire radius
NEAR, LINKS = 84, 190          # links: as many as the wound-up chain has, and as the longest cast needs


# ---- head ----------------------------------------------------------------------------------------------------------
# How far each height of his face stands out ahead of the middle of his head, mm. The chin is 0. Two things stand out: a blunt nose, and under it a jaw that comes as far
# forward. The lips lie back between them, and the brow is one with the edge of the helmet.
PROFILE = [(0,5.4),(.5,7.6),(1.2,9.3),(2.1,10.4),(3.0,10.95),(3.8,11.0),(4.4,10.5),(4.8,9.2),(5.1,8.35),(5.5,8.4),(6.0,8.75),(6.4,9.6),(6.9,10.75),(7.5,11.0),(8.1,10.5),(8.7,9.5),
           (9.3,8.7),(9.9,9.1),(10.6,9.9),(11.4,10.0),(12.4,9.2),(13.8,7.0),(16,3.8)]
# The plane of his cheeks behind it, half his breadth, and how far back the head goes: a jaw as broad as the skull.
CHEEK = [(0,4.4,2.8,-.6),(.5,5.6,4.2,.4),(1.4,6.5,5.4,1.8),(2.8,6.9,6.1,3.6),(4.2,6.8,6.3,5.2),(5.4,6.6,6.3,6.0),(6.8,6.5,6.3,6.6),(8.6,6.4,6.3,6.9),(10.4,6.7,6.5,7.0),(12.2,6.5,6.4,6.9),
         (14,5.3,5.4,6.0),(16,3.2,3.4,3.9)]
RIDGE = [(0,.72),(2,.80),(4.2,.76),(4.9,.66),(5.6,.52),(6.3,.42),(6.9,.33),(7.8,.30),(8.8,.32),(9.6,.62),(10.4,.80),(12.6,.86),(16,.9)]        # how broad what stands out is, radians
ANGLES = [0,.08,.17,.27,.39,.54,.73,.98,1.25,1.55,1.9,2.3,2.72,pi]
ANGLES = ANGLES+[-a for a in ANGLES[-2:0:-1]]
NAPE = 7.0
HEAD = 1.08             # his head against the numbers here


def skin(a, z, lift=0):
    """A point of his face, a radians round from the nose and z mm over the chin."""
    front, w, back = keyed(CHEEK,z)
    middle, deep = (front-back)/2, (front+back)/2
    out = (keyed(PROFILE,z)[0]-front)*exp(-(a/keyed(RIDGE,z)[0])**2)
    return V(((w+lift)*sin(a), -(middle+(deep+lift)*cos(a)+out), z))*HEAD


def on_skin(solid, points, widths, paint, lift=.14):
    """A flat brush stroke along (radians, height) on his face."""
    path = smooth(smooth([skin(a,z,lift) for a,z in points]))
    wide = [keyed([(i/(len(widths)-1),w) for i,w in enumerate(widths)],k/(len(path)-1))[0] for k in range(len(path))]
    leaf(solid,path,wide,Z,paint,.12)


def face():
    """Black, with a little charcoal along cheek and jaw, and one low white slit under the brow on either side."""
    model = Shape()
    levels = [z for z,_ in PROFILE]
    model.loft([[skin(a,z) for a in ANGLES] for z in levels],lambda i,j: 'shadow')
    start_ = len(model.vertices)
    for side in (-1,1):
        on_skin(model,[(1.62*side,6.6),(1.25*side,3.9),(.92*side,2.35),(.56*side,1.7),(.30*side,1.75)],[.03,.42,.52,.36,.03],'char')
        on_skin(model,[(1.45*side,8.0),(1.1*side,7.0),(.78*side,6.6)],[.03,.34,.03],'char')
        # The corner of the mouth.
        on_skin(model,[(.30*side,4.95),(.62*side,4.75),(.88*side,4.2)],[.05,.26,.03],'char')
    model.marks.append((start_,len(model.vertices),0))
    eyes = Solid()
    for side in (-1,1):
        outline = [(.20,8.72),(.31,9.02),(.50,9.36),(.76,9.86),(1.06,10.55),(1.0,9.75),(.86,9.0),(.68,8.42),(.48,8.12),(.32,8.18)]
        start = len(eyes.vertices)
        middle = [sum(v)/len(outline) for v in zip(*outline)]
        eyes.vertices += [skin(a*side,z,.34) for a,z in outline+[middle]]
        for i in range(len(outline)):
            eyes.faces.append((start+i,start+(i+1)%len(outline),start+len(outline)))
            eyes.colors.append('white')
    return model, eyes


RIM = 12.0              # height of the helmet's lower edge at his brow
DOME = (7.7,9.9,8.2,7.6)        # half its breadth, how far it goes ahead and back, and its height over the band


def shell(a, t, lift=0.):
    """A point of the helmet: a radians round from ahead, t from its rim (0) to its top (1)."""
    w, front, back, high = DOME
    middle, deep = (front-back)/2, (front+back)/2
    r, up = max(0,cos(t*pi/2))**.82, sin(t*pi/2)
    return V(((w+lift)*r*sin(a),-(middle*(1-.35*t)+(deep+lift)*r*cos(a)),RIM+.4*(1-cos(a))+2.4+(high+lift)*up-lift*.2))*HEAD


def helm():
    """Dark lacquer over eight wine ribs, a riveted iron brow band, and a short neck guard of two ruled lames, turned back at its ends."""
    model, n = Shape(), 40
    model.loft([[shell(tau*j/n,t) for j in range(n)] for t in (0,.14,.3,.46,.62,.78,.92,.99)],lambda i,j: 'helm')
    def ribs():
        for k in range(8):
            a = tau*(k+.5)/8
            path = [shell(a,t,.12) for t in (.04,.2,.36,.52,.68,.82,.9)]
            model.cord(path,[.34,.36,.34,.32,.28,.24,.2],'winelit',n=8)
    model.drawn(.5,ribs)
    top = V((0,(shell(0,.93).y+shell(pi,.93).y)/2,shell(0,1).z))
    model.profile(top,X,Y,[(-1.0,2.2,2.2),(-.5,2.3,2.3),(.1,1.6,1.6),(.3,1.1,1.1),(1.0,.9,.9),(1.2,.4,.4)],['golddark','gold','goldlit','gold','goldlit'],n=16)
    # The brow band. It comes down in front into a short, heavy eave.
    rings = []
    for j in range(n):
        a = tau*j/n
        dip = .55*max(0,cos(a))**3
        rings.append([shell(a,0,l)+Z*(h-(dip if h<0 else 0)) for h,l in ((-2.5,.05),(-2.5,1.35),(-1.95,1.6),(-1.8,1.2),(-.15,1.2),(.0,1.42),(.55,1.42),(.65,1.15),(1.1,1.0),(1.1,.0))])
    model.loft(rings,lambda i,j: ('irondark','goldlit','gold','iron','winedark','winelit','winedark','iron','helmdark','helmdark')[j],loop=True)
    def rivets():
        for k in range(14):
            a = tau*(k+.5)/14
            p = shell(a,0,1.2)-Z*.95
            out = radial(a)
            model.profile(p,out.cross(Z).normalized(),Z,[(-.1,.34,.34),(.22,.2,.2)],['ironlit','ironlit'],n=7)
    model.drawn(0,rivets)
    # The neck guard: from ear to ear round the back.
    start, m = 1.72, 26
    for v0,v1,r0,r1,lip in ((0,3.3,.7,2.2,'winelit'),(2.9,6.3,2.0,4.3,'gold')):
        rings = []
        for i in range(m+1):
            a = start+(tau-2*start)*i/m
            at = lambda v,r: V(((DOME[0]+r)*sin(a),-((DOME[1]-DOME[2])/2+((DOME[1]+DOME[2])/2-.8+r)*cos(a)),RIM+1.6-v+.5*(1-cos(a))))*HEAD
            rings.append([at(v0,r0),at((v0+v1)/2,(r0+r1)/2+.25),at(v1-.75,r1-.1),at(v1-.7,r1+.18),at(v1,r1+.3),at(v1,r1-.2),at((v0+v1)/2,(r0+r1)/2-.25),at(v0,r0-.4)])
        model.loft(rings,lambda i,j,lip=lip: 'ironlit' if i in (0,m-1) and j<3 else ('iron','iron',lip,lip,'irondark','irondark','irondark','irondark')[j])
    return model


STAR = 9


def crest():
    """The crescent and the sunburst. He wears them turned over his sword eye, so that both horns are seen from the side: the far one sweeps ahead, the near one
    stands up behind the sun."""
    model = Shape()
    turn = radians(-46)
    n = radial(turn)
    e1 = radial(turn+pi/2)          # ahead and away from us
    up = (Z+n*.10).normalized()
    base = shell(turn,.02,1.5)+Z*.4
    at = lambda x,z,y=0.: base+e1*x+up*z+n*y
    def horn(points, wide):
        path = smooth(smooth([V((x,0,z)) for x,z in points]))
        rings, m = [], len(path)
        for i,p in enumerate(path):
            t = i/(m-1)
            on = (path[min(m-1,i+1)]-path[max(0,i-1)]).normalized()
            inward = V((-on.z,0,on.x))*(1 if points[-1][0]>0 else -1)
            w = wide*(sin(pi*min(1,.30+t*.70)))**.8*(1-t**6)+.03
            thick = .85*(1-.75*t)
            q = lambda s,d: at(p.x+inward.x*s*w,p.z+inward.z*s*w,d*thick)
            rings.append([q(1,0),q(.62,.55),q(.40,.72),q(-.15,1.0),q(-1,.12),q(-1,-.3),q(-.15,-.8),q(.6,-.5)])
        model.loft(rings,lambda i,j: ('goldlit','gold','helmlit','helm','helmdark','helm','helm','gold')[j])
    horn([(-.6,.6),(2.8,.9),(6.1,3.4),(8.2,7.6),(9.0,12.6),(8.9,16.2)],1.75)
    horn([(.4,.5),(-2.2,1.2),(-4.2,3.9),(-5.0,7.8),(-4.7,12.2)],1.45)
    # The sun: nine points round a boss with a lit seal in it.
    cx, cz = 0, 3.6
    ring = []
    for k in range(STAR*2):
        a = pi/2+pi*k/STAR
        r = 4.1 if k%2==0 else 2.25
        ring.append((r*cos(a),r*sin(a)))
    flat = lambda s,d: [at(cx+x*s,cz+z*s,d) for x,z in ring]
    model.loft([flat(1,.55),flat(1,1.0),flat(.55,1.75)],lambda i,j: 'golddark' if i==0 else 'gold' if j%2 else 'goldlit')
    def boss():
        for r,d0,d1,tone in ((1.75,1.5,1.95,'irondark'),(1.2,1.9,2.15,'accent'),(.55,2.1,2.35,'hot')):
            model.loft([[at(cx+r*cos(tau*i/16),cz+r*sin(tau*i/16),d) for i in range(16)] for d in (d0,d1)],[tone])
    model.drawn(.35,boss)
    return model


# ---- boots -----------------------------------------------------------------------------------------------------------
def boot():
    """A heavy black boot with an iron toe on a thick sole. The origin is his ankle."""
    shoe = Shape()
    form = [(-3.5,1.9,-2.2),(-3.1,2.7,-.2),(-1.9,3.2,1.7),(-.3,3.3,2.3),(1.4,3.3,1.2),(3.0,3.45,-.3),(4.8,3.65,-1.3),(6.6,3.7,-1.8),(8.1,3.3,-2.3),(9.1,2.4,-3.0),(9.5,1.3,-3.7)]
    rings = []
    for ahead,half,top in form:
        ring = [V((half*cos(a),-ahead,-4.3+(top+4.3)*max(0,sin(a))**.72)) for a in (pi*i/12 for i in range(13))]
        rings.append(ring+[V((-half*.92,-ahead,-4.5)),V((half*.92,-ahead,-4.5))])
    shoe.loft(rings,lambda i,j: 'iron' if i>=6 else 'cloth')
    # The edge of the iron toe.
    shoe.cord([V((3.72*cos(a),-5.0,-4.3+3.14*max(0,sin(a))**.72)) for a in (pi*i/14 for i in range(15))],.32,'gold',n=6)
    shoe.profile(V((0,.45,0)),X,Y,[(-1.6,3.0,3.5),(-.1,2.85,3.2),(1.2,2.6,2.7),(1.6,1.9,1.9)],['cloth','cloth','cloth'],n=20)
    edge = [(half+.38,-ahead) for ahead,half,_ in form]
    around = edge+[(0,-9.95)]+[(-x,y) for x,y in edge[::-1]]+[(0,3.95)]
    shoe.loft([[V((x*s,y*(1 if s==1 else .985),z)) for x,y in around] for z,s in ((-5.45,.96),(-5.2,1),(-4.35,1),(-4.15,.96))],['sole','sole','ironlit'])
    def strap():
        path = []
        for i in range(17):
            a = pi*i/16
            y = 2.6-1.6*sin(a)
            half, top = np.interp(y,[p[0] for p in form],[p[1] for p in form]), np.interp(y,[p[0] for p in form],[p[2] for p in form])
            path.append(V(((half+.1)*cos(a),-y,-4.2+(top+4.4)*max(0,sin(a))**.72)))
        shoe.cord(path,.42,'winelit',n=6)
    shoe.drawn(.5,strap)
    return shoe


# ---- the Ledger Kusari -------------------------------------------------------------------------------------------------
BUTT = V((-7.45,0,0))           # the middle of the pommel ring, mm from the grip
CRESCENT = [(14.6,.2),(18.6,1.5),(23.0,2.0),(27.2,.7),(30.4,-2.6),(31.7,-7.2),(30.6,-11.8),(27.6,-15.4),TIP]       # the middle of the blade


def crescent():
    """The middle of the blade as a fine line, and the outward way at each of its points."""
    path = smooth(smooth(smooth([V((x,0,z)) for x,z in CRESCENT])))
    out = []
    for i in range(len(path)):
        on = (path[min(len(path)-1,i+1)]-path[max(0,i-1)]).normalized()
        out.append(V((-on.z,0,on.x)))
    return path, out


def breadth(t):
    """Of the blade at t, 0 at the collar and 1 at the point: outward and inward from its middle."""
    run = max(0,1-t)**.62
    return (2.35+1.9*sin(pi*min(1,t*1.15)))*run, 2.35*run


def sickle():
    """+X from the middle of his right fist along the haft, the hook on the -Z side. The point is TIP."""
    w = Shape()
    w.profile(V(),Y,Z,[(-6.4,1.15,1.15),(-5.8,1.4,1.4),(GUARD,1.32,1.32)],['haft','haft'],n=12)
    for x in (-4.4,4.4,7.6,10.8):
        w.profile(V(),Y,Z,[(x-.62,1.35,1.35),(x-.45,1.66,1.66),(x+.45,1.66,1.66),(x+.62,1.35,1.35)],['gold','goldlit','gold'],n=12)
    # The pommel ring has six corners.
    corner = [V((cos(tau*k/6),0,sin(tau*k/6)))*1.62 for k in range(6)]
    w.cord([BUTT+corner[k].lerp(corner[(k+1)%6],f) for k in range(6) for f in (.12,.5,.88)],.5,lambda i,j: 'goldlit' if j in (1,2) else 'gold',n=8,loop=True)
    path, out = crescent()
    n = len(path)
    rings = []
    for i,(p,o) in enumerate(zip(path,out)):
        a, b = breadth(i/(n-1))
        size = min(1,(a+b)/3)
        spots = [(-b,.10),(-b+.52*size,.30),(-b+1.55*size,.58),(a*.30,.98),(a,.34)]
        rings.append([p+o*s-Y*(d*size) for s,d in spots]+[p+o*s+Y*(d*size) for s,d in spots[::-1]])
    w.loft(rings,lambda i,j: ('hot','accent','bladelit','blade','thorn','blade','bladelit','accent','hot','hot')[j])
    # Teeth along its back: a long spur at the collar, then shorter ones that lean the way it cuts.
    for t,long,wide,lean in ((.055,4.6,2.1,-.55),(.20,3.3,1.9,.15),(.34,3.6,2.0,.25),(.48,3.4,1.9,.3),(.62,2.9,1.7,.35),(.75,2.2,1.4,.4)):
        i = round(t*(n-1))
        on = (path[min(n-1,i+1)]-path[max(0,i-1)]).normalized()
        a, _ = breadth(t)
        root = path[i]+out[i]*(a-.5)
        tip = root+out[i]*long+on*(long*lean)
        w.loft([[p+on*(s*wide*k)+Y*(d*thick) for s,d in ((-1,0),(0,-1),(1,0),(0,1))] for p,k,thick in ((root,1.,.62),(root.lerp(tip,.55),.42,.34),(tip,.03,.04))],
               lambda i,j: 'blade' if j in (0,3) else 'thorn')
    def inlay():
        for t in (.14,.27,.40,.53,.66):
            i = round(t*(n-1))
            on = (path[i+1]-path[i-1]).normalized()
            a, _ = breadth(t)
            for side in (-1,1):
                here = path[i]+out[i]*(a*.52)+Y*(side*.70)
                size = 1.05*(1-.5*t)
                w.loft([[here+on*(x*size*k)+out[i]*(z*size*k)+Y*(side*d) for x,z in ((-1.1,-.55),(1.1,-.55),(0,.95))] for k,d in ((1.,0),(.85,.26))],['gold'])
    w.drawn(0,inlay)
    # The rose-gold collar, and the seal let into both its sides.
    w.profile(V(),Y,Z,[(GUARD-1.0,1.5,1.9),(GUARD-.5,2.0,3.3),(GUARD+.2,2.1,3.5),(GUARD+3.6,1.9,2.7),(GUARD+4.4,1.5,2.1)],['golddark','goldlit','gold','goldlit'],bevel=.66)
    def seal():
        for side in (-1,1):
            for size,d0,d1,tone in ((1.0,1.85,2.25,'irondark'),(.70,2.2,2.42,'accent'),(.30,2.4,2.55,'hot')):
                w.loft([[V((GUARD+1.7+x*size,side*d,z*size)) for x,z in ((-2.3,0),(0,-2.1),(2.3,0),(0,2.1))] for d in (d0,d1)],[tone])
    w.drawn(.3,seal)
    return w


def weight():
    """The rose-gold weight, eight-sided, banded in iron, a lit ring in each of four sides: the diamond is the sickle's. +X away from the chain, its middle at the origin."""
    w = Shape()
    w.profile(V(),Y,Z,[(-3.3,1.3,1.3),(-2.5,2.7,2.7),(-.9,3.15,3.15),(2.0,3.3,3.3),(3.8,2.3,2.3),(5.0,.6,.6)],['golddark','gold','goldlit','gold','goldlit'],bevel=.55)
    for x,r in ((-1.9,2.75),(2.3,3.1)):
        w.profile(V(),Y,Z,[(x-.55,r,r),(x-.4,3.35,3.35),(x+.4,3.45,3.45),(x+.55,3.0,3.0)],['irondark','iron','irondark'],bevel=.55)
    w.ring(V((-4.0,0,0)),X,Z,1.25,.5,'iron')
    def seals():
        for u,v in ((Y,Z),(-Y,Z),(Z,Y),(-Z,Y)):
            for r,d0,d1,tone in ((1.45,3.1,3.45,'irondark'),(1.12,3.4,3.62,'accent'),(.62,3.6,3.72,'irondark')):
                w.loft([[X*(.2+r*cos(a))+u*d+v*(r*sin(a)) for a in (tau*k/14 for k in range(14))] for d in (d0,d1)],[tone])
    w.drawn(.3,seals)
    return w


class Links:
    """The whole chain as one mesh of LINKS links, and with it both its ink lines: the same links once more, thicker and inside out, and again far behind him. So the
    chain needs no modifier. Every tenth link is gold: he counts by them."""
    ROUND, TUBE = 10, 4

    def __init__(self, ink):
        a = tau*np.arange(self.ROUND)/self.ROUND
        b = tau*(np.arange(self.TUBE)+.5)/self.TUBE
        middle = np.stack([np.cos(a)*LONG/2,np.sin(a)*WIDE/2,0*a],1)
        out = np.stack([np.cos(a)/LONG,np.sin(a)/WIDE,0*a],1)
        out /= np.linalg.norm(out,axis=1,keepdims=True)
        ring = (out[:,None]*np.cos(b)[None,:,None]+np.array((0,0,1.))*np.sin(b)[None,:,None])
        shape = lambda r: (middle[:,None]+ring*r).reshape(-1,3)
        self.shapes = [shape(WIRE*1.06),shape(WIRE+INNER*1.1*ink),shape(WIRE+OUTER*ink)]
        n, t = self.ROUND, self.TUBE
        one = [(i*t+j,((i+1)%n)*t+j,((i+1)%n)*t+(j+1)%t,i*t+(j+1)%t) for i in range(n) for j in range(t)]
        self.parts = []
        for first,last in ((0,NEAR),(NEAR,LINKS)):
            faces, colors = [], []
            for layer in range(3):
                for k in range(first,last):
                    start = (layer*(last-first)+k-first)*n*t
                    faces += [tuple(start+i for i in (f if layer==0 else f[::-1])) for f in one]
                    colors += [('gold' if k%10==9 else 'linklit' if k%2==0 else 'link') if layer==0 else 'line']*len(one)
            self.parts.append((first,last,faces,colors))

    def along(self, path, ups):
        """Vertices of the links on a line of points that starts at the weight, for the one mesh or for both. Those left over are drawn together where it ends.
        ups: at each point the way a link that lies flat turns its face: toward us, but outward on the arm it is wound round."""
        p = np.array([tuple(v) for v in path])
        run = np.r_[0,np.cumsum(np.linalg.norm(np.diff(p,axis=0),axis=1))]
        count = min(LINKS,int(run[-1]/PITCH)+1)
        at = (np.arange(LINKS)*PITCH).clip(0,run[-1])
        read = lambda s: np.stack([np.interp(s,run,p[:,k]) for k in range(3)],1)
        c, on = read(at), read(np.minimum(at+LONG*.35,run[-1]))-read(np.maximum(at-LONG*.35,0))
        on /= np.maximum(1e-6,np.linalg.norm(on,axis=1,keepdims=True))
        # Even links lie flat, odd ones stand on edge.
        u = np.array([tuple(v) for v in ups])
        face = np.stack([np.interp(at,run,u[:,k]) for k in range(3)],1)
        flat = np.cross(face,on)
        size = np.linalg.norm(flat,axis=1,keepdims=True)
        flat = np.where(size>.25,flat/np.maximum(1e-6,size),np.cross(on,np.array((0,0,1.))))
        deep = np.cross(on,flat)
        odd = (np.arange(LINKS)%2==1)[:,None]
        side, over = np.where(odd,deep,flat), np.where(odd,-flat,deep)
        size = (np.arange(LINKS)<count)[:,None,None]*1.
        out = []
        for first,last,_,_ in self.parts[:1 if count<=NEAR else 2]:
            k = slice(first,last)
            lay = lambda q: (c[k,None]+size[k]*(on[k,None]*q[None,:,:1]+side[k,None]*q[None,:,1:2]+over[k,None]*q[None,:,2:])).reshape(-1,3)
            out.append(np.concatenate([lay(q) for q in self.shapes[:2]]+[lay(self.shapes[2])+np.array((BEHIND,0,0))]))
        return out


# ---- the shoulder domes ------------------------------------------------------------------------------------------------
def dome(u, v, lift=0.):
    """A point of a shoulder dome: u from -1 to 1 across, v from its upper edge over the collar bone (0) to its lower rim (1). x across, -y outward, z up,
    round the joint of the arm."""
    def spot(u, v):
        if v<.55:
            f = v/.55*pi/2
            out, z, wide = -2.6+9.8*sin(f), -2.6+9.6*cos(f), 6.4+3.6*sin(f)
        else:
            s = (v-.55)/.45
            out, z, wide = 7.2+.1*s-.7*s*s, -2.6-9.2*s, 10.0-1.1*s*s
        full = radians(76)
        a = u*full
        return V((wide*sin(a)/sin(full),-(out-9.0*(1-cos(a))/(1-cos(full))),z-1.8*(1-cos(a))))
    p = spot(u,v)
    if not lift:
        return p
    d = 1e-3
    normal = (spot(u+d,v)-spot(u-d,v)).cross(spot(u,min(1,v+d))-spot(u,max(0,v-d))).normalized()
    if normal.y>0 and v>.2 or v<=.2 and normal.z<0:
        normal = -normal
    return p+normal*lift


def pauldron(way):
    """A great dome of five lames, ruled across in wine and gold and down its margin in gold. The highest is bone, with his seal. way: 1 when
    +x is ahead of him, on his right side, else -1."""
    model, n = Shape(), 24
    us = [-1+2*i/n for i in range(n+1)]
    for k,(v0,v1,tone,lip) in enumerate(((0,.44,'bone','goldlit'),(.42,.58,'iron','winelit'),(.56,.72,'iron','winelit'),(.70,.86,'iron','gold'),(.84,1.,'iron','ironlit'))):
        wide = .05 if k else .028
        steps = [(v0,-.25),(v0+.012,.22)]+([(.10,.24),(.20,.26),(.30,.32)] if k==0 else [((v0+v1)/2,.34)])+[(v1-wide-.004,.52),(v1-wide,.95),(v1,1.0),(v1,.3),((v0+v1)/2,-.25)]
        last = len(steps)
        def paint(i, j, tone=tone, lip=lip, k=k, last=last):
            edge = i in (0,1,n-2,n-1)
            if j>=last-2:
                return 'irondark'
            if j in (last-3,last-4):
                return lip
            if k==0:
                return 'iron' if edge or j<2 else 'bone'
            return 'ironlit' if i in (0,n-1) else tone
        model.loft([[dome(u,v,l) for v,l in steps] for u in us],paint)
    def rules():
        for u in (.50*way,.42*way):
            for v0,v1 in ((.445,.525),(.585,.665),(.725,.805),(.865,.945)):
                model.cord([dome(u,v0+(v1-v0)*i/3,.52) for i in range(4)],.13,'gold',n=6)
        # Entries: tally strokes behind the margin.
        for v,marks in ((.485,(-.2,-.1,0,.1,.3)),(.625,(-.2,-.1,.12,.22)),(.765,(-.2,0,.1,.2,.42))):
            for u in (-way*m for m in marks):
                model.cord([dome(u,v-.028,.5),dome(u+.02,v+.028,.5)],[.16,.08],'ironlit',n=6)
        # The seal on the bone: a gold frame round red.
        for size,l0,l1,tone in ((1.,.2,.62,'gold'),(.66,.55,.78,'seal')):
            model.loft([[dome(.02+x*size,.255+y*size,l) for x,y in ((-.24,0),(0,-.115),(.24,0),(0,.115))] for l in (l0,l1)],[tone])
        for u in (.62*way,.54*way,.46*way):
            model.cord([dome(u,.20,.42),dome(u+.03,.25,.42),dome(u-.01,.30,.42)],[.05,.17,.05],'sumi',n=6)
    model.drawn(0,rules)
    return model


# ---- paper: writing and seals ----------------------------------------------------------------------------------------------
def writing(flat, x, z0, z1, seed, size=1., lift=.4):
    """A column of brush marks from z0 down to z1: each sign is two or three strokes, none of them a letter."""
    z, k = z0, seed
    while z-1.9*size>z1:
        k += 1
        for part in range(2+int(noise(k)*1.99)):
            a, b, c = noise(k*3.1+part*7.7), noise(k*5.3+part*3.9), noise(k*1.7+part*9.1)
            cz = z-size*(.35+.95*(part+.3)/3)
            if a<.45:
                path = [(x-.85*size,cz+.1*b),(x+(b-.5)*.4,cz+.16*size),(x+.8*size,cz-.05)]
            elif a<.75:
                path = [(x+(c-.5)*size,cz+.7*size),(x+(c-.5)*.9*size,cz),(x+(c-.6)*1.3*size,cz-.6*size)]
            else:
                path = [(x-.5*size+c*.5,cz+.45*size),(x+.3*size,cz-.05),(x+.75*size,cz-.6*size)]
            stroke(flat,path,[.07*size,.21*size,.06*size],'sumi',lift=lift,thick=.05)
        z -= 1.95*size


def finely(path, step=1.):
    """The same line with a point every step mm, so that it bends with the cloth it lies on."""
    out = []
    for a,b in zip(path,path[1:]):
        n = max(1,int(hypot(b[0]-a[0],b[1]-a[1])/step+.5))
        out += [(a[0]+(b[0]-a[0])*i/n,a[1]+(b[1]-a[1])*i/n) for i in range(n)]
    return out+[path[-1]]


def stamp(flat, x, z, size, lift=.4):
    """A red seal: a square with its sign cut out of it."""
    panel(flat,[(x-size,z-size),(x+size,z-size),(x+size,z+size),(x-size,z+size)],'seal',cell=size,lift=(lift,lift+.10))
    s = size
    for path in ([(x-s*.62,z+s*.5),(x+s*.62,z+s*.5)],[(x,z+s*.62),(x,z-s*.62)],[(x-s*.62,z-s*.05),(x+s*.62,z-s*.05)],[(x-s*.5,z-s*.6),(x+s*.5,z-s*.6)]):
        stroke(flat,finely(path,.6),s*.11,'bonelit',lift=lift+.09,thick=.08)


def stole_cloth(wide, long, seed, seals):
    """One hanging end of the stole: bone paper on cloth, gold down both edges, his accounts in two columns, stamped where they are closed. Its foot is torn."""
    flat, w = Shape(), wide
    foot = [(w,-long+2.6),(w*.80,-long+.9),(w*.62,-long+3.2),(w*.46,-long+.4),(w*.30,-long),(w*.16,-long+2.0),(0,-long+1.1)]
    panel(flat,[(0,0),(w,0)]+foot,'bone',[('boneshade',[(0,-long+5.0),(w,-long+4.2)]+foot)],cell=1.5,lift=(0,.4),back=dict(bone='wine',boneshade='winedark'))
    def marks():
        for x in (.62,w-.62):
            stroke(flat,[(x,-.2-(long-4.4)*i/30) for i in range(31)],.20,'gold',lift=.39,thick=.12)
        for c,x in enumerate((w*.33,w*.67)):
            z = -1.2
            for lo,hi in sorted([(z_-s-.5,z_+s+.5) for _,z_,s in seals],reverse=True)+[(-long+5.4,-long+5.4)]:
                writing(flat,x,z,hi,seed+c*40+int(-z),.95)
                z = lo
        for x,z,s in seals:
            stamp(flat,x,z,s)
    flat.drawn(0,marks)
    return Flat(flat,wide,long)


def talisman(wide, long, seed):
    """A strip of paper with one column and one round red seal."""
    flat, w = Shape(), wide
    panel(flat,[(0,0),(w,0),(w,-long+1.6),(w*.55,-long),(0,-long+.9)],'bone',cell=1.4,lift=(0,.3),back=dict(bone='boneshade'))
    def marks():
        writing(flat,w*.5,-1.6,-long+5.0,seed,1.0,.3)
        ring = lambda k: [(w*.5+1.15*k*cos(tau*i/14),-long+3.4+1.3*k*sin(tau*i/14)) for i in range(14)]
        panel(flat,ring(1.),'seal',cell=1.,lift=(.3,.42))
        panel(flat,ring(.42),'accent',cell=1.,lift=(.4,.5))
    flat.drawn(0,marks)
    return Flat(flat,wide,long)


# ---- the breast, flat: x mm across his front, z mm up his trunk ---------------------------------------------------------------
HEIGHTS = [0.,4.4,9.6,15.4,18.8,21.2,23.6]            # of the sections of his trunk
ACROSS = .160                                         # mm to a degree round him


def breast():
    """The wine coat, crossed left over right with gold edges, and the two bands of the stole down it."""
    flat = Shape()
    panel(flat,[(-15,1),(15,1),(15,21.5),(4.5,23.4),(-4.5,23.4),(-15,21.5)],'wine',[('cloth',[(-15,1),(-8.8,1),(-9.6,12),(-11,21.9),(-15,21.5)]),('cloth',[(15,1),(8.8,1),(9.6,12),(11,21.9),(15,21.5)])],
          cell=1.6,lift=(-.3,.22))
    panel(flat,[(5.4,23.2),(11,21.8),(9.7,12),(8.9,1),(-4.6,1),(-4.2,7),(.4,15.5)],'wine',cell=1.6,lift=(.15,.62))
    stroke(flat,smoothed([(-5.0,23.0),(-1.4,18.6),(1.4,14.6)],3),.26,'gold',lift=.24,thick=.2)
    stroke(flat,smoothed([(5.2,23.1),(.3,15.4),(-4.2,7),(-4.6,1)],3),.30,'gold',lift=.6,thick=.2)
    for side,seed in ((-1,11),(1,57)):
        line = smoothed([(side*5.2,23.4),(side*4.5,16),(side*3.7,8),(side*3.4,1)],3)
        left, right = [(x-2.55,z) for x,z in line], [(x+2.55,z) for x,z in line]
        panel(flat,left+right[::-1],'bone',cell=1.5,lift=(.55,1.12))
        def marks(side=side,seed=seed,left=left,right=right):
            for run,d in ((left,.5),(right,-.5)):
                stroke(flat,[(x+d,z) for x,z in run],.19,'gold',lift=1.1,thick=.08)
            writing(flat,side*4.25,17.5,7.5,seed,.95,1.1)
            if side<0:
                stamp(flat,-3.95,10.2,1.15,1.1)
        flat.drawn(0,marks)
    return flat


# ---- small things that never change their shape ------------------------------------------------------------------------------------
def collar():
    """A stiff collar that stands up behind his neck, bone outside and wine inside."""
    model, m = Solid(), 24
    def ring(i, up, more):
        a = radians(62+236*i/(m-1))
        high = 5.6*min(1,min(i,m-1-i)/6)**.6+1.2
        r = 6.3+more+1.5*up
        return V((r*sin(a),-(r*.98)*cos(a),up*high))
    model.loft([[ring(i,0,.0),ring(i,0,.6),ring(i,.86,.5),ring(i,.88,.75),ring(i,1,.75),ring(i,1,.05),ring(i,.86,.0)] for i in range(m)],
               lambda i,j: ('bone','bone','gold','goldlit','gold','wine','wine')[j])
    return model


def boss(solid, stations, tones, n=22):
    """A round boss: stations are (how far out along +Z, radius)."""
    solid.profile(V(),X,Y,[(h,r,r) for h,r in stations],tones,n=n)


def buckle():
    """Iron, a ring of gold, and his seal lit in it. +Z out."""
    model = Shape()
    boss(model,[(-.6,3.0),(.5,3.0),(.9,2.5)],['irondark','iron'])
    boss(model,[(.5,2.35),(1.25,2.2),(1.3,1.75),(.9,1.6)],['gold','goldlit','golddark'])
    def lit():
        boss(model,[(.8,1.6),(1.35,1.5),(1.5,1.1)],['accent','accent'])
        boss(model,[(1.4,.72),(1.62,.62),(1.66,.4)],['hot','hot'])
    model.drawn(0,lit)
    return model


def knot():
    """The sash is tied behind in one heavy knot. +X along the sash, +Y up, +Z out."""
    model = Solid()
    for s in (-1,1):
        model.cord([X*(s*(2.6+2.4*cos(t)))+Y*(1.9*sin(t)-.3*cos(t))+Z*(.5+.4*sin(t*.5)) for t in (tau*i/24 for i in range(24))],1.05,lambda i,j: 'winelit' if j in (1,2) else 'wine',n=8,loop=True)
    model.profile(Z*.6,X,Y,[(-1.1,1.5,1.9),(1.0,1.6,2.0),(1.6,1.1,1.4)],['wine','winelit'],bevel=.6)
    return model


def clasp():
    """The iron clasp that holds the yoke over the stole, on a short gold chain to either side. +X to his left, +Y up, +Z out."""
    model = Shape()
    for s in (-1,1):
        path = smooth(smooth([V((s*6.0,.6,-1.2)),V((s*4.2,-.5,-.2)),V((s*1.6,0,.3))]))
        model.cord(path,.55,lambda i,j: 'goldlit' if i%2 else 'gold',n=8)
    boss(model,[(-.5,2.7),(.7,2.7),(1.1,2.2)],['irondark','iron'])
    boss(model,[(.7,2.05),(1.45,1.9),(1.5,1.5),(1.1,1.4)],['gold','goldlit','golddark'])
    def lit():
        boss(model,[(1.0,1.35),(1.55,1.25),(1.7,.9)],['accent','accent'])
        boss(model,[(1.6,.6),(1.8,.5),(1.84,.3)],['hot','hot'])
    model.drawn(0,lit)
    return model


SHIN = 18.69                # mm from the knee to the ankle
CUFF = 13.5                 # mm of the forearm the gauntlets are drawn for
GAUNTLET = [(0,3.15),(.10,3.7),(.32,3.65),(.62,3.0),(.78,2.65),(.86,2.55),(1,2.2)]      # its radius from the elbow (0) to the middle of the fist (1)


def greave(r):
    """Aged iron with a ridge down the shin, a rule of gold and one of wine, and a cuff over the boot. The knee at the origin, +Z down the shin, +Y ahead."""
    plate, n = Shape(), 28
    def spot(a, t, w, dip=0., calf=0.):
        front = max(0,cos(a))
        return Z*(SHIN*t+dip*front**3)+(X*(sin(a)*.96)+Y*(cos(a)*(1.06 if cos(a)>0 else 1.0+calf)+.10*front**8))*(w*r)
    stations = [(.10,.94,-1.4,0,'agedlit'),(.105,1.24,-1.4,0,'agedlit'),(.15,1.25,-1.3,.02,'aged'),(.32,1.17,-.3,.12,'aged'),(.325,1.28,-.3,.12,'goldlit'),(.375,1.26,-.2,.12,'gold'),(.38,1.14,-.2,.14,'aged'),
                (.53,1.04,.3,.14,'aged'),(.535,1.14,.3,.14,'winelit'),(.585,1.12,.4,.12,'wine'),(.59,1.01,.4,.12,'ageddark'),(.80,.90,.6,.04,'ageddark'),(.805,1.02,.7,.04,'agedlit'),(.90,1.06,.9,0,'aged'),
                (.98,1.10,1.0,0,'ageddark'),(1.0,.8,1.0,0,'ageddark')]
    plate.loft([[spot(tau*j/n,t,w,dip,calf) for j in range(n)] for t,w,dip,calf,_ in stations],lambda i,j: stations[i][4])
    def rivets():
        for a in (.62,-.62):
            for t,w,calf in ((.23,1.22,.06),(.70,.96,.08)):
                p, out = spot(a,t,w,0,calf), (X*sin(a)+Y*cos(a)).normalized()
                plate.profile(p,Z.cross(out),Z*-1,[(-.1,.42,.42),(.3,.24,.24)] if Z.cross(out).cross(-Z).dot(out)>0 else [(.1,.42,.42),(-.3,.24,.24)],['agedlit'],n=8)
    plate.drawn(0,rivets)
    return plate


def knee_cup():
    """Bone, rimmed in gold. The knee at the origin, +X ahead, +Z down the leg."""
    cup, m = Shape(), 14
    def bowl(a, h, l):
        wide = sqrt(1-.55*h*h) if h<0 else sqrt(1-.12*h*h)
        return Z*(h*4.0+1.1)+(X*cos(a)+Y*(sin(a)*.98))*((5.9+l)*wide)+X*.1
    rows = [(-1.,.0),(-.96,.35),(-.86,.40),(-.82,.05),(-.4,.12),(0,.15),(.45,.12),(.84,.05),(.88,.42),(1.,.38)]
    cup.loft([[bowl((i/m-.5)*2.5,h,l) for h,l in rows]+[bowl((i/m-.5)*2.5,h,-.7) for h in (1.,0,-1.)] for i in range(m+1)],
             lambda i,j: 'gold' if j in (0,1,2,7,8) or i in (0,m-1) and j<9 else 'bone' if j<9 else 'boneshade')
    return cup


def gauntlet(side):
    """The right one is splinted iron with gold cuffs. The left is plain leather, for the chain that is wound on it. The elbow at the origin, +Z to the fist."""
    guard = Shape()
    g = lambda s: keyed(GAUNTLET,s)[0]
    if side=='Right':
        stations = [(.05,0,'gold'),(.06,.55,'goldlit'),(.12,.55,'gold'),(.13,.1,'iron'),(.40,.1,'iron'),(.66,.05,'gold'),(.665,.5,'goldlit'),(.72,.5,'gold'),(.725,0,'irondark'),(.80,0,'irondark')]
    else:
        stations = [(.05,0,'gold'),(.06,.5,'goldlit'),(.11,.5,'gold'),(.12,0,'cloth'),(.40,-.1,'cloth'),(.74,-.1,'wine'),(.745,.35,'winelit'),(.79,.35,'wine'),(.795,0,'cloth'),(.83,0,'cloth')]
    guard.profile(V(),X,Y,[(CUFF*s,g(s)+w,g(s)+w) for s,w,_ in stations],lambda i,j: stations[i][2],n=18)
    if side=='Right':
        def splints():
            for k in range(7):
                a = tau*k/7
                guard.cord([Z*(CUFF*s)+(X*cos(a)+Y*sin(a))*(g(s)+.12) for s in (.15,.3,.45,.62)],[.42,.44,.40,.32],'ironlit',n=6)
        guard.drawn(.4,splints)
    return guard


# ---- the skirt, flat -----------------------------------------------------------------------------------------------------
LONG_SKIRT = 34.                        # from the belt to the hem of the robe, mm
PANELS = dict(front=(13,54,0.,9.2), side=(52,100,9.2,19.4), back=(98,152,19.4,30.))     # of one side: from and to, degrees round from ahead, and the same in mm
ROWS = [(-.6,7.6,'wine','gold'),(6.7,13.6,'iron','gold'),(12.7,19.6,'iron','gold'),(18.7,26.4,'iron','goldlit')]       # of plates: top, bottom, paint, lip
HALF = .5


def seamless(flat, x0, x1, first, last):
    """No ink on the edges at which a panel only meets the next."""
    ink = flat.ink
    for i,p in enumerate(flat.vertices):
        if p.x<x0+.35 and not first or p.x>x1-.35 and not last:
            ink[i] = 0
    return ink


def skirt_plates(name):
    """One hanging panel: a laced course of wine, and three of iron, each with its rule of gold along the foot."""
    _, _, start, end = PANELS[name]
    flat, wide = Shape(), end-start
    first, last = name=='front', name=='back'
    x0, x1 = (.05 if first else -HALF*.5), wide+(0 if last else HALF)
    nx, low = 12, .82
    for r,(top,bottom,tone,lip) in enumerate(ROWS):
        rise = lambda z: .5+1.15*max(0,(z-top)/(bottom-top))**1.3
        middle = (top+bottom)/2
        steps = [(top,rise(top)-.3),(top+.05,rise(top)),(middle,rise(middle)),(bottom-low,rise(bottom-low)),(bottom-low+.03,rise(bottom)+.22),
                 (bottom,rise(bottom)+.22),(bottom,rise(bottom)-.35),(middle,rise(middle)-.45)]
        tones = (tone,tone,tone,lip,lip,'golddark','irondark','irondark')
        flat.loft([[V((x0+(x1-x0)*i/nx,-l,-z)) for z,l in steps] for i in range(nx+1)],
                  lambda i,j: ('ironlit' if tone=='iron' else 'winelit') if (first and i==0 or last and i==nx-1) and j<3 else tones[j])
        level = lambda x,z: rise(-z)
        def fine():
            down = [-(top+.8+(bottom-low-top-.9)*i/4) for i in range(5)]
            count = 3
            for c in range(count):
                x = wide*(c+.5)/count
                if r==0:
                    # Lacing: pairs of cords down the wine.
                    for d in (-.42,.42):
                        stroke(flat,[(x+d,z) for z in down],.17,'winelit',lift=level,thick=.1)
                else:
                    rivet(flat,x,-(bottom-low-.95),rise(bottom-low)-.05,.34,'ironlit')
                    stroke(flat,[(x-wide/count*.5+.2,z) for z in down],.07,'seam',lift=level,thick=.04)
            if name=='front' and r:
                # The margin of the ledger.
                for x in (1.5,2.0):
                    stroke(flat,[(x,z) for z in down],.10,'gold',lift=level,thick=.08)
        flat.drawn(0,fine)
    out = Flat(flat,wide,LONG_SKIRT)
    out.ink = seamless(flat,x0,x1,first,last)
    return out


def skirt_cloth(name):
    """The wine robe under the plates, pleated, with a dark hem ruled in gold."""
    _, _, start, end = PANELS[name]
    flat, wide = Shape(), end-start
    first, last = name=='front', name=='back'
    x0, x1 = (0. if first else -.1), wide+(.4 if last else .1)
    hem = lambda x: -LONG_SKIRT+1.4*(1-min(1,(start+x)/12.))
    xs = [x0+(x1-x0)*i/10 for i in range(11)]
    shapes = [('cloth',[(x1,hem(x1)+3.3),(x0,hem(x0)+3.3)]+[(x,hem(x)) for x in xs])]
    for c in range(3):
        x = wide*(c+.28)/3
        shapes.append(('winedark',[(x,-17.2),(x+1.0,-17.2),(x+1.5,hem(x)+3.35),(x+.3,hem(x)+3.35)]))
    panel(flat,[(x1,-17.),(x0,-17.)]+[(x,hem(x)) for x in xs],'wine',shapes,cell=1.5,lift=(-.35,.1),back=dict(wine='winedark',cloth='clothdark'))
    def rule():
        stroke(flat,[(x,hem(x)+3.3) for x in xs],.24,'gold',lift=.09,thick=.1)
        if first:
            stroke(flat,[(x0+.45,-17.2-(LONG_SKIRT-20.)*i/8) for i in range(9)],.22,'gold',lift=.09,thick=.1)
    flat.drawn(0,rule)
    out = Flat(flat,wide,LONG_SKIRT)
    out.ink = seamless(flat,x0,x1,first,last)
    return out


# ---- the mantle, flat ------------------------------------------------------------------------------------------------------
MANTLE = (52.,56.)      # its breadth and its length


def mantle_cloth():
    """Obsidian outside and wine inside, ruled down in columns like a page, a border of gold, and one great red seal in the middle of his back."""
    flat = Shape()
    wide, long = MANTLE
    h = wide/2
    hem = [(-h,-long+3.2),(-h*.86,-long+1.2),(-h*.80,-long+4.0),(-h*.70,-long+.9),(-h*.45,-long+.2),(-h*.39,-long+2.6),(-h*.30,-long),(0,-long-.3),(h*.22,-long),(h*.30,-long+3.4),(h*.37,-long+.3),
           (h*.62,-long+.4),(h*.78,-long+1.4),(h*.84,-long+4.2),(h*.91,-long+1.8),(h,-long+3.0)]
    low = lambda x: -long+6.2-.6*cos(x*.2)
    band = [(x,low(x)) for x in np.linspace(-h,h,15)]
    shapes = [('mantledark',band[::-1]+hem)]
    for x,w in ((-17.5,1.3),(-9.6,1.0),(-3.4,1.1),(5.2,1.2),(11.4,1.0),(18.4,1.3)):
        shapes.append(('mantledark',[(x,-5),(x+w*.6,-5),(x+w*1.6,low(x)+.3),(x-w*.4,low(x)+.3)]))
    panel(flat,[(h,0),(-h,0)]+hem,'mantle',shapes,cell=1.8,lift=(0,.45),back=dict(mantle='wine',mantledark='winedark'))
    def marks():
        stroke(flat,finely(band),.36,'gold',lift=.44,thick=.2)
        # Its lining is ruled as well.
        stroke(flat,finely(band),.34,'gold',lift=.02,thick=-.22)
        for s in (-1,1):
            stroke(flat,[(s*(h-1.2),-1-(long-7.6)*i/44) for i in range(45)],.30,'gold',lift=.02,thick=-.22)
        for x in (-19,-13,-6.5,0,6.5,13,19):
            stroke(flat,[(x,-7-(long-14.5)*i/40) for i in range(41)],.17,'winelit',lift=.02,thick=-.18)
        for s in (-1,1):
            stroke(flat,[(s*(h-1.3),-1-(long-7.6)*i/44) for i in range(45)],.34,'gold',lift=.44,thick=.2)
            stroke(flat,[(s*(h-2.3),-1-(long-7.8)*i/44) for i in range(45)],.14,'golddark',lift=.44,thick=.16)
        for x in (-15.2,-12.4,12.4,15.2):
            stroke(flat,[(x,-9-(long-16.5)*i/38) for i in range(39)],.16,'winelit',lift=.44,thick=.18)
    flat.drawn(0,marks)
    # The seal.
    cz, s = -25.5, 7.4
    panel(flat,[(-s,cz-s),(s,cz-s),(s,cz+s),(-s,cz+s)],'seal',cell=1.2,lift=(.40,.72))
    def sign():
        for path,w in (([(-5.6,5.2),(5.6,5.2)],.62),([(0,5.9),(0,-5.9)],.62),([(-4.2,2.0),(4.2,2.0)],.55),([(-4.2,2.0),(-4.2,-1.8),(4.2,-1.8),(4.2,2.0)],.55),([(-5.6,-5.0),(5.6,-5.0)],.62),
                       ([(-2.6,-1.8),(-4.6,-4.6)],.45),([(2.6,-1.8),(4.6,-4.6)],.45)):
            stroke(flat,finely([(x,cz+z) for x,z in path],.8),w,'bonelit',lift=.70,thick=.2)
    flat.drawn(0,sign)
    return Flat(flat,*MANTLE,from_x=-h)


YOKE = (27.,11.)        # of one half: round his shoulder, and from his neck out


def yoke_cloth():
    """One half of the bone yoke over his shoulders: an obsidian border, rules of gold and wine, a column of seals."""
    flat = Shape()
    wide, long = YOKE
    foot = [(0,-long+2.2),(1.6,-long+.4),(3.4,-long),(wide,-long)]
    panel(flat,[(wide,0),(0,0)]+foot,'bone',[('cloth',[(wide,-long*.66),(0,-long*.60)]+foot)],cell=1.4,lift=(0,.55),back=dict(bone='wine',cloth='wine'))
    def marks():
        stroke(flat,[(wide*i/16,-long*(.60+.06*i/16)) for i in range(17)],.26,'winelit',lift=.54,thick=.12)
        stroke(flat,smoothed([(.45,-.2),(.45,-long+2.6),(1.9,-long+.95),(3.6,-long+.5),(wide*.5,-long+.5),(wide,-long+.5)],3),.32,'gold',lift=.54,thick=.14)
        for x in (3.6,wide*.63,wide*.80):
            stamp(flat,x,-3.6,1.05,.54)
        for x in (6.2,8.4,wide*.70,wide*.88):
            writing(flat,x,-1.2,-long*.60,int(x*7),.85,.54)
    flat.drawn(0,marks)
    return Flat(flat,*YOKE)


# What hangs from the sash: name, model, breadth and length, degrees round from ahead, half the degrees between its cords, how far off his trunk, phase, stiffness.
STRIPS = [('Stole left','short',6.0,28.,21,18,2.2,1.4,.17), ('Stole right','long',6.6,37.,-20,18,2.4,0.,.17),
          ('Talisman 1','paper',4.2,17.,-72,12,2.3,.7,.14), ('Talisman 2','paper2',3.8,14.,58,12,2.3,2.1,.14), ('Talisman 3','paper3',4.2,19.,-128,12,2.3,3.3,.14)]


# ---- the costume -------------------------------------------------------------------------------------------------------------
LINKS_DOWN, CORDS, CAPE_LINKS = 9, 9, 12
NUMBERS = dict(roll=0.,slide=0.,taut=0.,whip=0.,before=0.,air=0.,hooked=0.)
WORDS = dict(hands='right',left='fist',right='fist')


class KasaneCostume(RaikonCostume):
    legs = 1.22         # his thighs are drawn a little longer than the rig's (render.py)

    def __init__(self, rig, body, emission, who):
        self.outer, self.hand_axes, self.fields = {}, {}, None
        ArmorCostume.__init__(self,rig,body,emission,who)
        for name,index in self.paint.items():
            ramp = next((n for n in self.materials[index].node_tree.nodes if n.type=='VALTORGB'),None)
            if not ramp:
                continue
            ends = ramp.color_ramp.elements
            if name in UNLIT:
                ends[0].color = (1,1,1,1)
            elif name.startswith(('gold','bone')):
                ends[0].color, ends[1].position = (.62,.56,.58,1), .30
            elif name.startswith(('seal','wine')):
                ends[0].color, ends[1].position = (.58,.58,.62,1), .28
            else:
                ends[1].position = .28
        # The line round his face is a dull rose, so that black reads on a dark street. It fades out behind the ear and under the helmet.
        mask = self.parts['Mask']
        hull = mask.modifiers['Ink contour']
        for name in ('rose','rosechar'):
            self.materials[self.paint[name]].use_backface_culling = True
        hull.material_offset, hull.thickness = 2, -.40*self.ink          # from shadow to rose, and from the charcoal to its twin
        at = [v.co-self.skull for v in mask.data.vertices]
        self.share(mask,np.array([round(min(1,max(0,(2.0-p.y-1.6*max(0,p.z-3.4)*.4)/2.4))*min(1,max(0,(10.8-p.z)/1.2)),1) for p in at])*face()[0].ink)
        for name,model in (('Mask',None),('helmet',helm()),('crest',crest()),('Right boot',boot()),('Left boot',boot())):
            mesh = self.parts[name].data
            mesh.polygons.foreach_set('use_smooth',[True]*len(mesh.polygons))
            if model:
                mesh.set_sharp_from_angle(angle=radians(34))
                self.parts[name].modifiers['Ink contour'].thickness = -INNER*1.15*self.ink
                self.share(self.parts[name],model.ink)
        self.flats = dict(mantle=mantle_cloth(), yoke=yoke_cloth(), long=stole_cloth(6.6,37.,3,((3.3,-30.2,1.55),(3.3,-13.6,1.25))), short=stole_cloth(6.0,28.,71,((3.0,-21.6,1.4),)),
                          paper=talisman(4.2,17.,23), paper2=talisman(3.8,14.,41), paper3=talisman(4.2,19.,67))
        self.flats.update({('plates',n):skirt_plates(n) for n in PANELS})
        self.flats.update({('cloth',n):skirt_cloth(n) for n in PANELS})
        chest = breast()
        p = np.array([tuple(v) for v in chest.vertices])
        flat = self.flats['breast'] = Flat(chest,1,1)
        flat.v, flat.u = 1-np.interp(p[:,2],HEIGHTS,range(7))/6, .5+p[:,0]/ACROSS/200
        self.models, self.casts, self.caught = {}, {}, None
        self.links = Links(self.ink)
        path, _ = crescent()
        # The sickle's own line, for what has to keep clear of it, and the corners that may touch the deck.
        self.spine = np.array([(x,0,0) for x in np.linspace(-9.4,GUARD,12)]+[tuple(p) for p in path[::4]])
        self.corners = None
        self.skull_points = np.array([tuple(self.skull+shell(tau*k/20,t,1.6)) for t in (0,.4,.75) for k in range(20)]+[tuple(self.skull+skin(a,z)) for z in (1,4,7,10) for a in ANGLES[::2]])
        self.weights, self.sheets, self.steel, self.scabbard_way = {}, {}, None, None
        self.ends = [bpy.data.objects.new(n,None) for n in ('Chain_Hilt','Chain_Tip')]
        for ob in self.ends:
            bpy.context.scene.collection.objects.link(ob)

    # ---- meshes ----
    def mesh(self, name, parent, vertices, faces, colors, line):
        """As every costume's, but with the paints it uses and the ink alone: he has seventy, and each slot of each part costs time in every drawing."""
        new = name not in self.parts
        ob = super().mesh(name,parent,vertices,faces,colors,line)
        if new:
            data = ob.data
            slots = np.empty(len(data.polygons),int)
            data.polygons.foreach_get('material_index',slots)
            used = [self.paint[c] for c in ('shadow','char','rose','rosechar')] if name=='Mask' else sorted(set(slots.tolist()))
            data.materials.clear()
            for i in used:
                data.materials.append(self.materials[i])
            data.materials.append(self.materials[-1])
            data.polygons.foreach_set('material_index',np.array([used.index(i) for i in slots.tolist()]))
            data.update()
            if line and 'boot' not in name:
                ob.modifiers['Ink contour'].show_viewport = False       # only the picture needs his ink. measure() reads that of the boots
        return ob

    def contour(self, name, away):
        new = name+' contour' not in self.outer
        super().contour(name,away)
        if new:
            self.outer[name+' contour'].hide_viewport = True            # it is in the picture all the same: that goes by hide_render

    def joined(self, name, parent, pieces, line=INNER):
        """Several (points, model) as one mesh: fewer parts are quicker to draw. They are always the same ones, in the same order."""
        if name not in self.models:
            whole = self.models[name] = Solid()
            weights, start = [], 0
            for points,model in pieces:
                whole.faces += [tuple(i+start for i in f) for f in model.faces]
                whole.colors += model.colors
                weights.append(np.ones(len(points)) if getattr(model,'ink',None) is None else model.ink)
                start += len(points)
            whole.ink = np.concatenate(weights)
        return self.lay(name,parent,np.concatenate([points for points,_ in pieces]),self.models[name],line)

    def articulated(self, name, parent, solid, line=INNER):
        points = np.array([tuple(v) for v in solid.vertices])
        if name.endswith((' grip',' fist',' palm',' loose',' hand plate')):
            c = np.array(tuple(self.arms_now[name.split()[0]][2]))
            points = c+(points-c)*HAND
            if self.caught is not None:
                self.caught[name] = points, solid
                return None
        return self.lay(name,parent,points,solid,line)

    def rigid(self, name, parent, make, origin, turn, line=INNER):
        """A part that never changes its shape. make() builds it once, in its own axes; from then on it is only put in its place, and nothing of it is worked out again.
        turn: its axes in the world as columns."""
        turn = turn if isinstance(turn,Matrix) else Matrix(turn).transposed()
        if name not in self.parts:
            model = make()
            ob = self.mesh(name,parent,model.vertices,model.faces,model.colors,line)
            ob.parent = None
            ob.data.polygons.foreach_set('use_smooth',[True]*len(ob.data.polygons))
            ob.data.set_sharp_from_angle(angle=radians(38))
            self.share(ob,getattr(model,'ink',None))
        ob = self.parts[name]
        ob.matrix_world = Matrix.Translation(origin/1000)@turn.to_4x4()@Matrix.Scale(.001,4)
        self.contour(name,turn.inverted()@X)
        return ob

    def tube(self, name, parent, rings, tone, line=INNER, loop=False):
        """A skin over rings of points, an array of (rings, points, 3). Its faces are worked out once."""
        if name not in self.models:
            model = self.models[name] = Solid()
            model.loft([[V(p) for p in ring] for ring in rings],tone,loop)
        return self.lay(name,parent,rings.reshape(-1,3),self.models[name],line)

    def hose(self, name, parent, path, radii, tone, n=16):
        """A tube along a line of points, as Solid.cord."""
        u, frames = None, []
        for i,p in enumerate(path):
            axis = (path[min(i+1,len(path)-1)]-path[max(0,i-1)]).normalized()
            u = axis.orthogonal() if u is None else u
            u = (u-axis*u.dot(axis)).normalized()
            frames.append((p,u,axis.cross(u)))
        p, u, v = (np.array([tuple(f[k]) for f in frames])[:,None] for k in range(3))
        a = tau*np.arange(n)/n
        rings = p+(u*np.cos(a)[None,:,None]+v*np.sin(a)[None,:,None])*np.array(radii)[:,None,None]
        return self.tube(name,parent,rings,tone)

    def wall(self, ks, degs, lifts=0.):
        """Points of his trunk at every section of ks and every angle of degs, as at() gives them one by one: (ks, degs, 3)."""
        a = np.radians(np.asarray(degs,float))
        s, c = np.sin(a), np.cos(a)
        out = []
        for k,lift in zip(ks,np.broadcast_to(lifts,(len(ks),len(degs)))):
            i = max(0,min(len(self.stack)-2,int(k)))
            f = k-i
            (p,q,w,fr,bk),(p2,q2,w2,fr2,bk2) = self.stack[i], self.stack[i+1]
            turn = np.array(q.slerp(q2,f*f*(3-2*f)).to_matrix())
            deep = np.where(c>0,fr+(fr2-fr)*f,bk+(bk2-bk)*f)
            local = np.stack([(w+(w2-w)*f+lift)*s,-(deep+lift)*c,0*s],1)
            out.append(np.array(tuple(p.lerp(p2,f)))+local@turn.T)
        return np.array(out)

    # ---- fields of the clip ----
    @staticmethod
    def read(clip, name, default, frame):
        """A field of a clip at a source frame: words step, numbers ease between the exposures. In a loop with a period they go on round to the first."""
        values = clip.get(name,default)
        if not isinstance(values,list):
            return values
        keys = sorted(dict(zip(clip['frames'],values)).items())
        if isinstance(values[0],str):
            return ([v for f,v in keys if f<=frame] or [keys[0][1]])[-1]
        if clip.get('loop') and clip.get('period'):
            keys.append((keys[0][0]+clip['period'],keys[0][1]))
        if len(keys)==1 or frame<=keys[0][0]:
            return keys[0][1]
        for (a,u),(b,v) in zip(keys,keys[1:]):
            if frame<=b:
                return u+(v-u)*(frame-a)/(b-a)
        return keys[-1][1]

    def asked(self, clip, frame):
        """All the fields of a clip at a source frame. Those of the thrown chain are kept as the entries on both sides of it, with a share for each: what hangs or
        lands has no numbers until the hand is in place."""
        found = {name:float(self.read(clip,name,default,frame)) for name,default in NUMBERS.items()}
        found.update({name:self.read(clip,name,default,frame) for name,default in WORDS.items()})
        found['coil'] = [(self.read(clip,'coil',None,frame),1.)]
        frames = clip['frames']
        cast, swing, bow, land = (v if isinstance(v,list) else [v]*len(frames) for v in (clip.get(n) for n in ('cast','swing','bow','land')))
        def entry(k):
            if land[k] is not None:
                return ('land',land[k][0]*STREET,land[k][1]*STREET,bow[k] or 0.)
            if cast[k] is None:
                return ('hang',)
            return ('cast',float(cast[k]),float(swing[k] or 0.),float(bow[k] or 0.))
        keys = [(f,entry(k)) for f,k in sorted({f:k for k,f in enumerate(frames)}.items())]
        if clip.get('loop') and clip.get('period'):
            first, last = keys[0][1], keys[-1][1]
            if first[0]==last[0]=='cast':
                first = (*first[:2],first[2]+360*round((last[2]-first[2])/360),first[3])
            keys.append((keys[0][0]+clip['period'],first))
        i = max((i for i,(f,_) in enumerate(keys) if f<=frame),default=0)
        a, here = keys[i]
        b, there = keys[min(i+1,len(keys)-1)]
        t = min(1,max(0,(frame-a)/(b-a))) if b>a else 0.
        found['out'] = [(here,1-t),(there,t)]
        return found

    def snapshot(self):
        return {**super().snapshot(), 'clip':self.clip, 'frame':self.now, 'fields':self.asked(self.clip,self.now)}

    def settle_fields(self, frame):
        """The fields of this drawing. Where a clip flows out of the stance or back into it, or blends across, they go with it."""
        self.fields = self.asked(self.clip,frame)
        if not self.tween:
            return
        before, after, t = self.tween
        own = [state['clip'] is self.clip for state in (before,after)]
        if all(own) and abs(after['frame']-before['frame'])<=1:
            return
        nearest = lambda state: min(self.clip['frames'],key=lambda f:abs(f-state['frame']))
        a, b = (state['fields'] if not mine else self.asked(self.clip,nearest(state)) if all(own) else self.fields for state,mine in zip((before,after),own))
        found = {name:a[name]+(b[name]-a[name])*t for name in NUMBERS}
        found.update({name:(a if t<.5 else b)[name] for name in WORDS})
        for name in ('coil','out'):
            found[name] = [(e,w*(1-t)) for e,w in a[name]]+[(e,w*t) for e,w in b[name]]
        found['turn'] = True         # out of one clip into another a whirl settles by the shorter way
        self.fields = found

    def at_frame(self, name, default, frame):
        if self.fields and name in self.fields:
            return self.fields[name]
        return super().at_frame(name,default,frame)

    # ---- a drawing ----
    def step(self, frame, travel, cuffs, draw):
        hip = self.position('Hips')
        speed, spin = self.advance(hip+travel,self.frame('Hips')@X)
        self.now = frame
        self.settle_fields(frame)
        self.strength = self.blow(frame)*.45
        s = self.strength
        # Everything he wears is heavy: it leans little on the wind, and stops late.
        self.lean = (.05+2.0*abs(s)**1.25)*(1 if s>=0 else -1)
        self.flutter = .10+.34*abs(s)
        self.stack = self.sections()
        self.legs_now = {side:[self.position(side+n) for n in ('UpLeg','Leg','Foot')] for side in SIDES}
        self.steel = None
        self.skirt(frame,travel,speed,spin,draw)
        self.arms_now = self.reach_arms(frame) if draw else {side:(self.position(side+'Arm'),self.position(side+'ForeArm'),self.grip(side),None) for side in SIDES}
        self.strips(frame,travel,speed,spin,draw)
        self.cape(frame,travel,speed,spin,draw)
        self.ties(frame,travel,speed,spin,draw)
        self.chain(frame,travel,speed,spin,draw)
        if not draw:
            return
        self.trunk()
        self.belts()
        self.yoke()
        for side in SIDES:
            self.leg(side)
            self.arm(side)
        # What is mounted once turns with its bone.
        for name,bone in (('Mask','Head'),('helmet','Head'),('crest','Head'),('Right boot','RightFoot'),('Left boot','LeftFoot')):
            self.contour(name,self.frame(bone).inverted()@X)
        for key,ob in self.outer.items():
            ob.hide_render = self.parts[key[:-8]].hide_render
        held = self.held[0]
        for name,thing,turn in (('Held weapon',held,self.turn_now),('Held off weapon',self.held[1],self.weight_turn)):
            ob = self.parts[name]
            hull = ob.modifiers['Ink contour']
            if not hull.vertex_group:
                self.share(ob,thing.solid.ink)
                ob.data.polygons.foreach_set('use_smooth',[True]*len(ob.data.polygons))
                ob.data.set_sharp_from_angle(angle=radians(30))
            hull.thickness = -.40*self.ink
            self.contour(name,turn.transposed()@X)
            self.outer[name+' contour'].hide_render = ob.hide_render = thing.at=='none'
        q = self.frame('Head')
        self.eyes.hide_render = not self.clip.get('wake',-1e9)<=frame<self.clip.get('dies',1e9)
        self.eye_facing = (q@Y).x>-.3
        near = -1 if (q@X).x>=0 else 1
        self.eye = (self.position('Head')+q@(self.skull+skin(.62*near,9.0)))*.001

    # ---- trunk ----
    def sections(self):
        hips, low, mid, high = (self.frame(n) for n in ('Hips','Spine','Spine1','Spine2'))
        a, b, c, d, neck = (self.position(n) for n in ('Hips','Spine','Spine1','Spine2','Neck'))
        # Centre, frame, half width, front, back: a barrel of a man.
        return [(a+hips@V((0,0,-1.5)),hips,8.2,7.0,7.4), (a.lerp(b,.75),low,7.9,7.0,7.0), (c,mid,8.6,7.7,7.2),
                (d,high,9.3,8.2,7.7), (d.lerp(neck,.5),high,9.1,7.4,7.8), (d.lerp(neck,.84),high,6.6,5.3,6.6),
                (neck+high@V((0,0,.8)),high,4.4,4.2,4.8)]

    def trunk(self):
        rows = [0,.4,.8,1.2,1.6,2,2.4,2.8,3.2,3.6,4,4.4,4.8,5.2,5.6,6]
        self.tube('Robe','Spine1',self.wall(rows,np.arange(0,360,10)),lambda i,j: 'cloth')
        grid = self.wall([6-6*j/30 for j in range(31)],[-100+200*i/28 for i in range(29)]).transpose(1,0,2)
        self.lay('Breast','Spine1',self.flats['breast'].on(Drape(grid,1,1)),self.flats['breast'])
        neck, head, q, chest = self.position('Neck'), self.position('Head'), self.frame('Head'), self.frame('Spine2')
        top = head+q@(self.skull+V((0,.6,3.4)))
        nape = head+q@(self.skull+V((0,1.4,7.0)))
        self.hose('Throat','Neck',smooth([neck-chest@Z*2.5,neck.lerp(top,.35)+chest@Y*.2,neck.lerp(top,.7),top,nape]),[5.0,4.8,4.6,4.5,4.4,4.4,4.5,4.9,5.2],lambda i,j: 'shadow',18)
        self.rigid('Collar','Neck',collar,neck+chest@V((0,.5,-.8)),chest.to_matrix())

    # ---- the sash ----
    HUNG = 1.02          # the section of his trunk that skirt and stole hang from

    def seat(self, deg):
        """A place on the sash: the point, and the way along it, up and out as columns."""
        here, low, high, near = (self.at(k,deg,l) for k,l in ((1.32,2.3),(1.0,0),(1.6,0),(1.32,1)))
        out, up = (here-near).normalized(), high-low
        up = (up-out*up.dot(out)).normalized()
        return here, (up.cross(out),up,out)

    def belts(self):
        rows = [(.84,.3,'goldlit'),(.86,1.75,'gold'),(.93,1.9,'winedark'),(.95,1.75,'wine'),(1.18,2.25,'winelit'),(1.24,2.1,'wine'),(1.42,2.35,'winedark'),(1.47,2.15,'wine'),(1.66,2.1,'gold'),(1.68,2.25,'goldlit'),
                (1.76,2.1,'gold'),(1.78,.4,'gold')]
        crease = np.array([[l+.12*sin(j*1.7+k*4) for j in range(40)] for k,l,_ in rows])
        self.tube('Sash','Hips',self.wall([k for k,_,_ in rows],np.arange(40)*9.,crease),lambda i,j: rows[i][2])
        self.rigid('Buckle','Hips',buckle,*self.seat(-4))
        self.rigid('Knot','Hips',knot,*self.seat(180))

    # ---- skirt ----
    LEANS = np.linspace(0,2.4,19)       # how far a cord may stand out from hanging, radians

    def over(self, limbs, roots, ways, long, links, gap, rest, least=0., most=2.4, high=0.):
        """How far each link of some hanging cloths stands out from straight down, radians, for it to clear limbs: it lies on a raised thigh, and falls from the knee.
        roots and ways: where the cords of each cloth hang from and which way out is, (cloths, cords, 3). A cloth stands out as a whole, by what the cord needs that
        needs most. long, gap, rest, most and high have one value for each cloth, least one for each of its links: what it lies on stands out so far itself.
        high: 1 over a thigh that is raised level or more, where it falls over the knee at once. (cloths, links)"""
        down, lean = np.array(tuple(self.fall()[0])), self.LEANS
        a, b, size = limbs
        ab = b-a
        square, count = (ab*ab).sum(1), len(roots)
        row, reach = np.arange(count), (size+np.asarray(gap,float).reshape(-1,1))[:,None]
        def room(spots, reach):
            d = spots[...,None,:]-a
            d = d-ab*(np.einsum('...i,...i',d,ab)/square).clip(0,1)[...,None]
            return np.sqrt(np.einsum('...i,...i',d,d))-reach
        step = np.broadcast_to(np.asarray(long,float)/links,count)[:,None,None]
        least = np.broadcast_to(least,(count,links))
        p, before, angles = roots, np.zeros(count), []
        fan = (down*np.cos(lean)[:,None]+ways[:,:,None]*np.sin(lean)[:,None])*step[...,None]
        for i in range(links):
            # Where it hangs from is inside his hip: from there it comes out by and by.
            want = np.minimum(0,room(p,reach).min((1,2)))*.75
            tip = p[:,:,None]+fan
            clear = np.minimum(room(tip,reach[...,None,:]),room(tip-fan*.5,reach[...,None,:])).min((1,3))
            free = clear>=want[:,None]
            k = np.where(free.any(1),free.argmax(1),clear.argmax(1))
            low = np.maximum(0,k-1)
            c0, c1 = clear[row,low], clear[row,k]
            part = np.where(c1>c0,((want-c0)/np.where(c1>c0,c1-c0,1)).clip(0,1),1)
            turn = np.maximum.reduce([lean[low]+(lean[k]-lean[low])*part,np.broadcast_to(rest,count),before-.42-.45*np.minimum(1,high),least[:,i]])
            turn = np.minimum(turn,most)
            p = p+(down*np.cos(turn)[:,None,None]+ways*np.sin(turn)[:,None,None])*step
            angles.append(turn)
            before = turn
        # It bends beforehand and not at once.
        t = np.stack(angles,1)
        m = np.concatenate([0*t[:,:1],t,t[:,-1:]],1)
        return np.maximum(t,.5*(m[:,:-2]+m[:,2:]))

    def along_thighs(self, outs, sides):
        """Cloth over a thigh that is raised lies along it, and not beside it. outs: the way out from his hips at each cord, (cloths, cords, 3), and which leg each cloth
        is on. Returns the ways they hang out, how much each follows its thigh (0 to 1), how far from hanging it may stand at most: hardly past the thigh, how near to
        level that is raised (0 to 1, and on to 2 where it is raised well past level), and how far from hanging it lies at least, down to the knee: on the thigh. Without that a step more or less of the leg had it
        hang beside the thigh in one moment and lie on it in the next, and it was whipped up like a board."""
        down = np.array(tuple(self.fall()[0]))
        ways, follow, most, high, lies = outs.copy(), np.zeros(len(outs)), np.full(len(outs),1.1), np.zeros(len(outs)), np.zeros(len(outs))
        for side in SIDES:
            top, knee, _ = self.legs_now[side]
            thigh = np.array(tuple((knee-top).normalized()))
            off = thigh-down*(thigh@down)
            size = np.linalg.norm(off)
            raised = atan2(size,thigh@down)
            lift = min(1,max(0,(raised-.25)/.5))
            if not lift:
                continue
            mine = np.array([s==side for s in sides])
            near = ((outs@(off/size)+.25)/.75).clip(0,1)*lift*.92*mine[:,None]
            ways = ways*(1-near[...,None])+off/size*near[...,None]
            ways /= np.linalg.norm(ways,axis=2,keepdims=True)
            follow = np.maximum(follow,near.mean(1))
            most = np.where(mine,np.maximum(most,1.1+(raised+.35-1.1)*near.max(1)),most)
            high = np.maximum(high,near.max(1)/.92*(min(1,max(0,(raised-1.15)/.2))+min(1,max(0,(raised-1.62)/.14))))
            lies = np.maximum(lies,(raised-.12)*((near.mean(1)-.45)/.3).clip(0,1)*min(1,max(0,(2.-raised)/.25)))
        return ways, follow, most, high, lies

    @staticmethod
    def to_knee(lies, long, links):
        """How far each link of some cloths stands out at least: as they lie on the thigh, as far as the knee. (cloths, links)"""
        down = (np.arange(links)+.5)/links*np.broadcast_to(np.asarray(long,float),len(lies))[:,None]
        return lies[:,None]*((25-down)/5).clip(0,1)

    def heavy(self, name, guide, most):
        """A chain of cloth that is whipped up flies most mm at its end over where it belongs, and no higher."""
        if self.tween:
            return
        chain = self.chains[name]
        for i,(p,q) in enumerate(zip(chain.p,guide)):
            over = p.z-q.z-.3-most*i/chain.count
            if over>0:
                chain.p[i] = p-Z*over

    @staticmethod
    def leash(high):
        """How far a cord may lag, mm at its end. A thigh that comes up fast takes the cloth on it along, or the cloth would be left hanging through it."""
        return None if high<=0 else 26-23*high

    def weighed(self, points, side, more=0., high=0.):
        """Cloth has weight: over a raised thigh, or on a man who lies, it does not stand higher than what it lies on."""
        top, knee, _ = self.legs_now[side]
        lying = self.fall()[1]
        raised = min(1,max(0,((knee-top).normalized().z+.72)/.26))
        weight = max(lying,raised)
        if not weight:
            return points
        a, along = np.array(tuple(top)), np.array(tuple(knee-top))
        t = ((points-a)@along/(along@along)).clip(0,1)
        roof = a[2]+along[2]*t+self.who['limbs']['thigh']+3.2-1.5*high+more
        z = points[...,2]
        # Softly, so that it bends over and is not cut off.
        over = np.maximum(0,z-roof)
        points = points.copy()
        points[...,2] = z-(over-1.6*np.tanh(over/6))*weight
        return points

    @staticmethod
    def capsules(bones):
        return np.array([tuple(a) for a,_,_ in bones]), np.array([tuple(b) for _,b,_ in bones]), np.array([c for _,_,c in bones])

    def laid(self, roots, ways, angles, long):
        """The cords of a cloth whose links stand out by angles, (cords, links+1, 3)."""
        down, step = np.array(tuple(self.fall()[0])), long/len(angles)
        lean = np.array(angles)[:,None]
        run = np.concatenate([np.zeros((len(roots),1,3)),np.cumsum((down*np.cos(lean))[None]+ways[:,None]*np.sin(lean)[None],axis=1)*step],1)
        return roots[:,None]+run

    def blown(self, line, amount, flutter, frame, phase):
        """A cord bent by the wind and by the air it moves in, more the further down."""
        along, rate = np.linspace(0,1,len(line)), .34
        if self.clip.get('loop') and not self.clip.get('pendulum'):         # as wave() of raikon_parts.py: in a loop it comes round with the clip
            frames = self.clip['frames']
            whole = self.clip.get('period',max(frames)-min(frames)+1)
            rate = max(1,round(rate*whole/tau))*tau/whole
        far = np.linalg.norm(line[1]-line[0])*(len(line)-1)
        return line+np.array((0.,1.,0))*((self.lean*amount+self.flutter*np.sin(rate*frame+phase-4.2*along)*flutter)*along**1.5*far*.22)[:,None]

    def skirt(self, frame, travel, speed, spin, draw):
        """Three hanging panels on each side. Each is lifted as a whole by the thigh under it, and leaves the others where they hang."""
        q, limbs = self.frame('Hips'), self.who['limbs']
        self.limbs = self.capsules([(top.lerp(knee,.30),knee,limbs['thigh']*1.06) for top,knee,_ in self.legs_now.values()]+
                                   [(knee,knee.lerp(foot,.92),limbs['shin']*1.28) for _,knee,foot in self.legs_now.values()])
        turn = np.array(q.to_matrix())
        out = lambda degs: np.stack([np.sin(np.radians(degs)),-np.cos(np.radians(degs)),0*degs],-1)@turn.T
        keys = [(side,name) for side in SIDES for name in PANELS]
        degs = np.array([[(a if c==0 else b if c==2 else (a+b)/2)*(-1 if side=='Right' else 1) for c in range(3)] for side in SIDES for a,b,_,_ in PANELS.values()])
        roots = self.wall([self.HUNG-.05],degs.ravel(),.9)[0].reshape(6,3,3)
        ways, square, most, high, lies = self.along_thighs(out(degs),[side for side,_ in keys])
        angles = self.over(self.limbs,roots,ways,LONG_SKIRT,LINKS_DOWN,1.2,.12,self.to_knee(lies,LONG_SKIRT,LINKS_DOWN),most,high)
        # From a near thigh that comes up to level the plates slip down on our side: lying on it they would be seen from their edge, a thin saw along the leg. From
        # the far one they do when it is raised past level.
        slips = np.array([high[k] if side=='Right' else high[k]-1 for k,(side,_) in enumerate(keys)]).clip(0,1)
        high = np.minimum(1,high)
        angles = angles+(np.minimum(angles,.2)-angles)*slips[:,None]
        lifts = angles[:,2:].max(1)
        self.leans = dict(zip(keys,angles))
        grids = {}
        for number,key in enumerate(keys):
            chains = []
            for c,line in enumerate(self.laid(roots[number],ways[number],angles[number],LONG_SKIRT)):
                guide = self.blown(line,.5,.55,frame,number%3*.5+c*.25+(-1 if number<3 else 1))
                name, guide = f'Skirt {key[0]} {key[1]} {c}', [V(p)+travel for p in guide]
                chains.append(self.solve(name,guide,V((0,.08*speed,-.07+.04*speed)),.34,.66,(),.8,self.leash(high[number])))
                self.heavy(name,guide,3)
            if draw:
                grid = self.fine(chains,7,33,travel)
                core = grid[3:4]
                off = grid-core
                size = np.maximum(1e-6,np.linalg.norm(off,axis=2,keepdims=True))
                grids[key] = core+off*np.minimum(1,size[:,:1]*(1.05+(1.3-1.1*square[number])*np.linspace(0,1,33)[None,:,None])/size)
        if not draw:
            return
        pieces = []
        for side,sign in (('Right',-1),('Left',1)):
            own = {name:grids[side,name] for name in PANELS}
            self.close(own,{name:lifts[keys.index((side,name))] for name in PANELS})
            for name,grid in own.items():
                k = keys.index((side,name))
                grid = self.weighed(self.off_legs(self.weighed(grid,side,0.,high[k]),ways[k].mean(0),angles[k]),side,0.,high[k])
                sheet = Drape(self.on_deck(grid,1.0),sign,3)
                self.sheets[side,name] = sheet
                pieces += [(self.on_deck(flat.on(sheet)),flat) for flat in (self.flats['cloth',name],self.flats['plates',name])]
        self.joined('Skirt','Hips',pieces)

    def off_legs(self, grid, way, angles):
        """A panel of the skirt moved off the legs: every row of it the way its face looks, and nearly as one piece, so that no corner of it is left behind in a thigh."""
        rows = np.linspace(0,1,grid.shape[1])
        lean = np.interp(rows,(np.arange(LINKS_DOWN)+.5)/LINKS_DOWN,angles)[:,None]
        out = way*np.cos(lean)-np.array(tuple(self.fall()[0]))*np.sin(lean)
        out /= np.linalg.norm(out,axis=1,keepdims=True)
        need = exits(grid,np.broadcast_to(out,grid.shape),self.leg_capsules(1.2)).clip(0,12)
        whole = need.max(0)
        for _ in range(4):
            whole = np.maximum(need.max(0),np.convolve(np.pad(whole,1,'edge'),[.25,.5,.25],'valid'))
        need = np.maximum(need,.7*whole)*np.minimum(1,(np.arange(len(rows))+1)/3)
        return grid+out[None]*need[...,None]

    # ---- what hangs from the sash ----
    def strips(self, frame, travel, speed, spin, draw):
        """The two ends of the stole and three talismans hang from the sash, over the plates: each has two cords, one for each edge, and its flat model on them."""
        links, along = 8, (np.arange(8)+.5)/8
        degs = np.array([[deg-half,deg+half] for _,_,_,_,deg,half,*_ in STRIPS],float)
        lift = np.array([strip[6] for strip in STRIPS])
        long = np.array([strip[3] for strip in STRIPS])
        roots = np.stack([self.wall([self.HUNG-.10],d,l)[0] for d,l in zip(degs,lift)])
        middle = np.radians(degs.mean(1))
        ways = np.repeat((np.stack([np.sin(middle),-np.cos(middle),0*middle],1)@np.array(self.frame('Hips').to_matrix()).T)[:,None],2,1)
        # A strip stands out at least as far as the plates it lies on.
        least = np.zeros((len(STRIPS),links))
        for i,(_,_,_,far,deg,half,*_) in enumerate(STRIPS):
            for name,(a,b,_,_) in PANELS.items():
                if a-half*.5<abs(deg)<b+half*.5:
                    under = self.leans['Right' if deg<0 else 'Left',name]
                    least[i] = np.maximum(least[i],under[(along*far/LONG_SKIRT*LINKS_DOWN).astype(int).clip(0,LINKS_DOWN-1)])
        ways, _, most, high, lies = self.along_thighs(ways,['Right' if strip[4]<0 else 'Left' for strip in STRIPS])
        least = np.maximum(least,self.to_knee(lies,long,links))
        angles = self.over(self.limbs,roots,ways,long,links,1.4+lift,.14,least,np.maximum(most,least.max(1)),high)
        high = np.minimum(1,high)
        # Over a thigh that comes up to level they slip off it and hang between his legs.
        angles = angles+(np.minimum(angles,.18)-angles)*high[:,None]
        pieces = []
        for i,(name,key,wide,far,deg,half,up,phase,stiffness) in enumerate(STRIPS):
            chains = []
            for c,line in enumerate(self.laid(roots[i],ways[i],angles[i],far)):
                guide = self.blown(line,.6,1.1,frame,phase+c*.12)
                guide = [V(p)+travel for p in guide]
                chains.append(self.solve(f'{name} {c}',guide,V((0,.12*speed,-.10+.04*spin)),stiffness,.78,(),.9))
                self.heavy(f'{name} {c}',guide,8)
            if draw:
                pieces.append((self.strip(wide,up,chains,travel,self.flats[key],'Right' if deg<0 else 'Left',high[i]),self.flats[key]))
        if draw:
            self.joined('Strips','Hips',pieces)

    def strip(self, wide, up, chains, travel, flat, side, high):
        """The points of one of them. Its breadth is that of the cloth it is cut from, whatever its edges do."""
        grid = self.fine([chains[0],[a.lerp(b,.5) for a,b in zip(*chains)],chains[1]],5,25,travel)
        middle = grid[2:3]
        across = (grid-middle)[-1:]
        fall = np.gradient(middle,axis=1)
        unit = lambda v: v/np.maximum(1e-6,np.linalg.norm(v,axis=2,keepdims=True))
        across, fall = unit(across), unit(fall)
        for _ in range(4):
            m = np.concatenate([across[:,:1],across,across[:,-1:]],1)
            across = m[:,2:]+m[:,:-2]+2*m[:,1:-1]
            across = unit(across-fall*(across*fall).sum(2,keepdims=True))
        # Out of the plates and the legs as a whole, so that it does not spread.
        ease = np.clip(np.arange(25)/4-.1,0,1)[:,None]
        spine = shove(middle[0],self.leg_capsules(1.6+up*.5))
        spine = spine+(self.off_skirt(spine,.75)-spine)*ease
        grid = self.weighed(spine,side,up*(1-.4*high),high)[None]+across*np.linspace(-wide/2,wide/2,5)[:,None,None]
        return self.on_deck(flat.on(Drape(self.on_deck(self.behind(grid),.9),1,3)))

    def off_skirt(self, points, gap):
        """Move points that would be in the plates of the skirt out of them: straight out from the nearest place on it."""
        p = points.reshape(-1,3)
        s, n = (np.concatenate([getattr(sheet,part)[:,::3].reshape(-1,3) for sheet in self.sheets.values()]) for part in ('p','n'))
        lift = np.tile(np.where(np.arange(0,33,3)<33*.80,2.1,.6),7*len(self.sheets))
        for _ in range(2):
            d = p[:,None]-s[None]
            far = (d*d).sum(2)
            k = far.argmin(1)
            out = (d[np.arange(len(p)),k]*n[k]).sum(1)
            near = np.clip(1.7-np.sqrt(far.min(1))/5,0,1)
            p = p+n[k]*(np.maximum(0,gap+lift[k]-out)*near)[:,None]
        return p.reshape(points.shape)

    # ---- the mantle ----
    def cape(self, frame, travel, speed, spin, draw):
        """From under the yoke to his calves. It is the heaviest thing he wears: it lags, swings on and settles late. It never swings through his legs, his arms or
        the skirt."""
        q = self.frame('Hips')
        down, lying = self.fall()
        back = q@Y
        hip, high = self.position('Hips'), self.position('Spine2')
        bodies = [(hip+travel,high+travel,9.6),(high+travel,self.position('Neck')+travel,8.6)]
        limbs = self.leg_capsules(2.8)+[(a,b,r) for shoulder,elbow,hand,_ in self.arms_now.values() for a,b,r in ((shoulder.lerp(elbow,.25),elbow,4.6),(elbow,hand,4.0))]
        if draw and self.held[0].at=='back':
            at, turn = self.sling_now
            limbs = limbs+[(at+turn@(X*-9),at+turn@(X*GUARD),2.6),(at+turn@V((18,0,1)),at+turn@V((31,0,-6)),3.2)]
        level = V((back.x*.25,max(.4,back.y),0)).normalized() if lying<.7 else V()
        # It stands out behind him, whichever way he is turned. The wind and his own speed come from ahead in the picture.
        sweep = V((back.x,back.y,0)).normalized() if lying<.7 else V()
        chains, long = [], MANTLE[1]
        # It lies on his back when he bows and on the skirt when he strides, and falls from there.
        hips, thigh = self.position('Hips'), self.who['limbs']['thigh']
        body = self.capsules([(hips,high,9.0),(high,self.position('Neck'),8.2)]+[(top.lerp(knee,.12),knee,thigh+3.2) for top,knee,_ in self.legs_now.values()])
        spread = [2*c/(CORDS-1)-1 for c in range(CORDS)]            # -1 at his left edge, 1 at his right
        roots = [self.at(4.72-.30*(1-s*s),180+82*s,1.0) for s in spread]
        flat = lambda v: V((v.x,v.y,0)).normalized() if v.x*v.x+v.y*v.y>.04 else sweep
        ways = [(flat(q@radial(radians(180+62*s)))+sweep*.5).normalized() if lying<.7 else q@radial(radians(180+70*s)) for s in spread]
        stands = [atan2(.34+.40*sin(pi*min(1,(i+.5)/CAPE_LINKS*1.15)),1) for i in range(CAPE_LINKS)]
        found = self.over(body,np.array([[tuple(p)] for p in roots]),np.array([[tuple(w)] for w in ways]),long,CAPE_LINKS,1.4,.1,stands) if lying<.7 else None
        for c,s in enumerate(spread):
            guide = [roots[c]+travel]
            out = q@radial(radians(180+70*s))
            for i in range(CAPE_LINKS):
                t = (i+.5)/CAPE_LINKS
                gust = self.flutter*(self.wave(frame,.27,c*.55-5.2*t)+.5*self.wave(frame,.43,c*.9-7*t))
                if found is not None:
                    lean = found[c][i]
                    aim = down*cos(lean)+ways[c]*sin(lean)
                else:
                    aim = down+out*((.14+.44*abs(s)**1.5)*(1-lying))+(back*.5-Z*1.2)*lying*(1-t)
                aim += level*((self.lean*(.35+.9*t)+gust*(.25+t))*(1-lying)+.55*speed*t)+Z*(.14*spin*t)
                guide.append(guide[-1]+aim.normalized()*(long/CAPE_LINKS))
            force = V((0,.02+.16*speed,-.09+.02*sin(frame*.3+c)))
            chains.append(self.solve(f'Mantle {c}',guide,force,.13,.82,bodies,.7))
            if lying<.7:
                self.heavy(f'Mantle {c}',guide,15)
        if not draw:
            return
        grid = self.fine(chains,33,33,travel)
        grid = self.unbent(grid)
        # Folds that deepen toward the hem: few and broad, as in thick cloth.
        sheet = Drape(grid,1,3)
        u, v = np.linspace(0,1,33)[:,None], np.linspace(0,1,33)[None,:]
        ripple = (1.5*np.sin(u*19+.6+v*.9)+.6*np.sin(u*33+2.2-v*1.4))*np.clip((v-.22)*1.3,0,1)**1.3*1.6
        grid = grid+sheet.n*ripple[...,None]
        grid = shove(grid,[(a-travel,b-travel,r) for a,b,r in bodies])
        skirt = np.concatenate([(sheet.p+sheet.n*np.where(np.arange(33)<26,3.0,1.6)[None,:,None])[::3,::4].reshape(-1,3) for (_,name),sheet in self.sheets.items() if name!='front'])
        skirt = np.concatenate([skirt,self.wall((1.0,1.34,1.7),range(90,271,15),3.6).reshape(-1,3)])
        for _ in range(2):
            grid = self.even(outside(grid,1,limbs,back,1,skirt))
        grid = outside(grid,1,limbs,back,1)
        grid = self.on_deck(self.behind(grid),.75)
        self.lay('Mantle','Spine1',self.on_deck(self.flats['mantle'].on(Drape(grid,1,2)),.6),self.flats['mantle'])

    @staticmethod
    def unbent(grid):
        """Thick cloth does not fold on an edge: where a blow has whipped it round sharply it goes round in a curve."""
        a, b = grid[:,4:-4]-grid[:,:-8], grid[:,8:]-grid[:,4:-4]
        turn = np.arccos(((a*b).sum(2)/np.maximum(1e-6,np.linalg.norm(a,axis=2)*np.linalg.norm(b,axis=2))).clip(-1,1)).max()
        sharp = min(1,max(0,(turn-.80)/.45))
        if not sharp:
            return grid
        soft = grid.copy()
        for i in range(26):
            soft[:,1:-1] = soft[:,1:-1]*.5+(soft[:,:-2]+soft[:,2:])*.25
            if i%5==0:
                soft[1:-1] = soft[1:-1]*.5+(soft[:-2]+soft[2:])*.25
        return grid+(soft-grid)*sharp

    # ---- the yoke ----
    def yoke(self):
        """Bone over both his shoulders, open at the throat, under the domes. s runs from its open front (0) round one shoulder to the middle of his back (1), t from his
        neck to its lower edge."""
        q, neck = self.frame('Spine2'), self.position('Neck')
        turn, inv = np.array(q.to_matrix()), q.inverted()
        s, t = np.arange(21)[:,None]/20, np.arange(9)[None]/8
        a = np.radians(31-9*t+(149+9*t)*s)
        c, n = np.cos(a), np.sin(a)
        ahead, behind = np.maximum(0,c), np.maximum(0,-c)
        for side,sign in (('Right',-1),('Left',1)):
            shoulder, elbow = self.position(side+'Arm'), self.position(side+'ForeArm')
            lift = max(0,(inv@(elbow-shoulder).normalized()).z+.5)
            reach = inv@(shoulder-neck)
            pile = lambda x,y,z: np.stack(np.broadcast_arrays(x,y,z),2)
            inner = pile(5.4*n*sign,-5.4*c+.5,1.0-1.2*ahead)
            flat = pile(0*c,np.where(c>0,-9.6,10.0),np.where(c>0,-6.2,-7.6))
            corner = 4.8*np.abs(2*n*c)
            outer = pile((reach.x+sign*.2)*n*n,(reach.y+.2)*n*n,(reach.z+3.4+1.0*lift)*n*n)+flat*(c*c)[...,None]+pile(n*sign*corner,-c*corner,0*c)
            middle = (inner+outer)*.5+pile(n*sign*2.2,-c*2.6,2.8-1.0*ahead-.6*behind)
            T = t[...,None]
            grid = np.array(tuple(neck))+(inner*(1-T)**2+middle*(2*T*(1-T))+outer*T*T)@turn.T
            self.lay(side+' yoke','Spine2',self.flats['yoke'].on(Drape(grid,sign,2)),self.flats['yoke'])
        out, up = V((0,-1,-.05)).normalized(), Z
        up = (up-out*up.dot(out)).normalized()
        self.rigid('Clasp','Spine2',clasp,neck+q@V((0,-11.6,-3.2)),(q@up.cross(out),q@up,q@out))

    # ---- ribbons and hair ----
    def ties(self, frame, travel, speed, spin, draw):
        """Two wine ends of the cord that ties his helmet, and the hank of hair under them."""
        q, root = self.frame('Head'), self.position('Head')
        up, back, side = q@Z, q@Y, q@X
        tie = root+q@(self.skull+V((-1.6,DOME[2]+1.0,RIM+1.6))*HEAD)
        s = abs(self.strength)
        level = V((back.x,back.y,0))
        level = (level.normalized()*.6+Y*.6).normalized() if level.length>.2 else Y
        shoulders = [(self.position('Spine1')+travel,self.position('Neck')+travel,10.5),(self.position('LeftArm')+travel,self.position('RightArm')+travel,7.4)]
        runs = []
        for c,(long,rise,spread,phase) in enumerate(((27,2,-.8,.4),(23,-24,.9,2.2))):
            guide, links = [tie+side*spread+travel], 8
            for i in range(links):
                t = (i+.5)/links
                angle = keyed([(0,12),(.25,rise),(.6,rise-22),(1,rise-34)],t)[0]*(1-.6*min(1,s*2))+(7+12*t+12*s)*self.wave(frame,.33,phase-6*t)+18*speed*t
                a = radians(angle)
                guide.append(guide[-1]+(level*cos(a)*(1 if self.strength>=0 else -1)+Z*sin(a)+side*(spread*.35*(1-t))).normalized()*(long/links))
            chain = self.solve(f'Tie {c}',guide,V((0,.05+.1*speed,-.05+.08*spin)),.2,.78,shoulders,1.)
            runs.append([p-travel for p in chain])
        nape = root+q@(self.skull+V((0,NAPE-.2,8.4))*HEAD)
        guide, links = [nape+travel], 6
        for i in range(links):
            t = (i+.5)/links
            aim = -Z*(.55+.6*t)+level*(.95-.75*t)+Y*(self.lean*.4*t)+Z*(.12*self.flutter*self.wave(frame,.4,-4*t))
            guide.append(guide[-1]+aim.normalized()*(17/links))
        hank = [p-travel for p in self.solve('Hank',guide,V((0,.04+.1*speed,-.08)),.2,.78,shoulders,1.2)]
        if not draw:
            return
        cloth = Shape()
        for c,path in enumerate(runs):
            path = smooth(smooth(path))
            n = len(path)
            wide = [keyed([(0,.9),(.15,1.5),(.5,2.1),(.8,2.2),(.93,1.4),(1,.1)],i/(n-1))[0] for i in range(n)]
            rings, lines = [], []
            for i,p in enumerate(path):
                f = (path[min(n-1,i+1)]-path[max(0,i-1)]).normalized()
                w = f.cross(X)
                turn = .55*sin(1.7*pi*i/(n-1)+c*1.6)
                w = (w.normalized() if w.length>.2 else Z)*cos(turn)+X*sin(turn)
                w = (w-f*w.dot(f)).normalized()
                o = f.cross(w)
                rings.append([p+w*wide[i],p+w*wide[i]*.30+o*.28,p-w*wide[i],p+w*wide[i]*.1-o*.28])
                lines.append((p,w,o,wide[i]))
            cloth.loft(rings,lambda i,j: ('winelit','wine','winedark','winelit')[j])
            def rule(lines=lines):
                for d in (-1,1):
                    cloth.cord([p+w*(k*.12)+o*(d*.30) for p,w,o,k in lines[2:-4]],[.05]+[.24]*(len(lines)-8)+[.05],'gold',n=6)
            cloth.drawn(0,rule)
        knot = tie-back*.3
        cloth.profile(knot,side,up,[(-1.3,1.4,1.5),(.9,1.5,1.7),(1.5,.9,1.1)] if side.cross(up).dot(back)>0 else [(1.3,1.4,1.5),(-.9,1.5,1.7),(-1.5,.9,1.1)],['wine','winelit'],bevel=.6)
        self.lay('Ties','Head',self.behind(self.on_deck(np.array([tuple(v) for v in cloth.vertices]))),cloth)
        hair = Solid()
        path = smooth(smooth(hank))
        n = len(path)
        for k in range(9):
            a = tau*k/9
            size = (.72+.36*noise(k+2)) if k else 1.05
            lock = []
            for i in range(9):
                t = i/8*min(1,size)
                j = min(n-2,int(t*(n-1)))
                p = path[j].lerp(path[j+1],t*(n-1)-j)
                fan = (.5+2.6*sin(pi*min(1,t*.8+.12)))*(1+.5*t**3)*(k>0)
                lock.append(p+(side*cos(a)+up.cross(side)*sin(a)*.55+up*sin(a)*.5)*fan)
            lock = smooth(lock)
            leaf(hair,lock,[1.7*keyed([(0,.8),(.3,1.2),(.65,.85),(1,.03)],i/(len(lock)-1))[0] for i in range(len(lock))],side*sin(a)*-1+up*cos(a),lambda i,j,k=k: 'hairlit' if j in (1,2) and k%3==0 else 'hair',.5)
        self.lay('Hair','Head',self.behind(self.on_deck(np.array([tuple(v) for v in hair.vertices]))),hair)

    # ---- legs ----
    def leg(self, side):
        top, knee, ankle = self.legs_now[side]
        limbs = self.who['limbs']
        hip, thigh, shin = self.position('Hips'), knee-top, ankle-knee
        size, on = limbs['thigh'], shin.normalized()
        path = [hip.lerp(top,.5)-thigh*.02,top.lerp(knee,.18),top.lerp(knee,.5),top.lerp(knee,.8),knee+(on-thigh.normalized())*.4,knee+on*2.4,knee+on*4.2]
        self.hose(side+' trousers',side+'UpLeg',smooth(path),[size*f for f in (.82,.94,1.02,1.06,1.07,1.02,.95,.87,.81,.78,.74,.66,.56)],lambda i,j: 'trouserdark' if j in (3,4,12) else 'trouser',18)
        _, v = axes(shin,self.frame(side+'Leg')@X)
        fore = v if v.dot(self.frame(side+'Leg')@Y)<0 else -v
        self.rigid(side+' greave',side+'Leg',lambda: greave(limbs['shin']),knee,(fore.cross(on),fore,on))
        # The knee cup sits over the bend, turned half way between thigh and shin.
        axis = (thigh.normalized()+on).normalized()
        ahead = (fore-axis*fore.dot(axis)).normalized()
        self.rigid(side+' knee cup',side+'Leg',knee_cup,knee,(ahead,axis.cross(ahead),axis))

    # ---- arms ----
    def turned(self, held):
        """The sickle's own axes in the world: along the haft, its flat side, and away from its hook. roll turns it about the haft."""
        aim, flat = radians(held.aim), radial(-radians(held.yaw))
        on, up = flat*cos(aim)+Z*sin(aim), Z*cos(aim)-flat*sin(aim)
        return Matrix((on,up.cross(on),up)).transposed()@Matrix.Rotation(pi*self.fields['roll'],3,'X')

    def off_deck(self, held, height, slide):
        """Tip the sickle up until it rests on the deck. Returns its axes, and how far the hand must still be lifted."""
        if self.corners is None:
            p = np.array([tuple(v) for v in held.solid.vertices])
            ways = [(cos(a)*cos(b),sin(b),sin(a)*cos(b)) for a in (tau*k/20 for k in range(20)) for b in (-.9,-.4,0,.4,.9)]
            self.corners = p[sorted({int((p@np.array(w)).argmax()) for w in ways})]
        def lowest():
            z = (self.corners+np.array((slide,0,0)))@np.array(self.turned(held))[2]
            k = z.argmin()
            return z[k]+height-.6*self.ink, self.corners[k,0]+slide
        if self.fields['air']>=.5:
            return self.turned(held), 0.
        for _ in range(90):
            off, end = lowest()
            if off>=-.01:
                break
            held.aim += (1 if cos(radians(held.aim))>=0 else -1)*(1 if end>0 else -1)
        return self.turned(held), max(0,-lowest()[0])

    def room(self, points):
        """How far toward the camera the sword hand must move for the sickle to pass outside the skirt, the breast and the helmet, mm. The picture is flat, so
        nobody sees the hand move: only what covers what."""
        q, root = self.frame('Head'), self.position('Head')
        head = self.skull_points@np.array(q.to_matrix()).T+np.array(tuple(root))
        trunk = self.wall((1.3,2,3,4,4.8),range(-180,180,20),2.2).reshape(-1,3)
        skirt = np.concatenate([(s.p+s.n*2.2).reshape(-1,3) for s in self.sheets.values()])
        need = 0
        for cloth,middle in ((skirt,self.position('Hips').x),(head,root.x),(trunk,self.position('Spine2').x)):
            side = min(1,max(0,(middle+3-points[6,0])/5))        # not when he carries it on the side away from us
            aside = np.sqrt(((points[:,None,1:]-cloth[None,:,1:])**2).sum(2))
            over = (points[:,0][:,None]-cloth[None,:,0]+2.4)*np.clip(2.4-aside/2.4,0,1)
            need = max(need,min(16,max(0,over.max()))*side)
        return need

    def reach_arms(self, frame):
        """Shoulder, elbow, hand and the way the haft runs through it, for each arm."""
        held, f = self.held[0], self.fields
        chest, scale = self.frame('Spine2'), self.rig.matrix_world.to_scale()
        out = {}
        for side in ('Right','Left'):
            sign = -1 if side=='Right' else 1
            joint, bend, hand = self.position(side+'Arm'), self.position(side+'ForeArm'), self.grip(side)
            shift = chest@V((2.5*sign,.2,.3))
            shoulder, haft = joint+shift, None
            upper, lower = (bend-joint).length*1.10, (hand-bend).length*1.08
            if side=='Right' and held.at=='hand':
                hand = self.beside(side,hand,14.2,11.5)
                turn, lift = self.off_deck(held,hand.z,f['slide'])
                hand = hand+Z*lift
                spine = (self.spine+np.array((f['slide'],0,0)))@np.array(turn).T
                hand = hand-X*self.room(spine+np.array(tuple(hand)))
                self.steel = spine+np.array(tuple(hand))
                self.turn_now, haft = turn, turn@X
                held.world = Matrix.LocRotScale((hand+haft*f['slide'])/1000,turn.to_quaternion(),scale)
                self.ring_now = hand+turn@(X*f['slide']+BUTT)
            elif side=='Left' and f['hands']=='both' and held.at=='hand':
                right, blade = out['Right'][2], out['Right'][3]
                near, far = held.spec['hold']
                spot = right+blade*max(near+f['slide'],min(far+f['slide'],(hand-right).dot(blade)))
                if (spot-shoulder).length<=(upper+lower)*1.12:
                    hand, haft = spot, blade
            if haft is None:
                hand = self.beside(side,hand,14.2,11.5)
            elbow = self.bent(shoulder,bend+shift,hand,upper,lower)
            if side=='Right' or haft is None:
                elbow = self.beside(side,elbow,13.4,9.5)
            out[side] = shoulder, elbow, hand, haft
        if held.at!='hand':
            # In the sash behind his right hip, hook down and back.
            q, hip = self.frame('Hips'), self.position('Hips')
            along, flat = (q@V((-.05,.42,-.90))).normalized(), q@V((-.72,.62,.25))
            flat = (flat-along*flat.dot(along)).normalized()
            turn = Matrix((along,flat,along.cross(flat))).transposed()
            at = hip+q@V((-8.8,8.2,6.0))
            at = at+Z*max(0,3-min((at+turn@V(tuple(p))).z for p in self.spine))
            self.sling_now, self.turn_now, self.ring_now = (at,turn), turn, at+turn@BUTT
            held.world = Matrix.LocRotScale(at/1000,turn.to_quaternion(),scale)
        return out

    def arm(self, side):
        shoulder, elbow, hand, haft = self.arms_now[side]
        upper, fore = elbow-shoulder, hand-elbow
        up, low = upper.normalized(), fore.normalized()
        sign = -1 if side=='Right' else 1
        q = self.frame('Spine2')
        bend = up.lerp(low,.5).normalized()
        path = [shoulder-q@X*sign*2.8+q@Z*.2,shoulder,shoulder.lerp(elbow,.3),shoulder.lerp(elbow,.62),shoulder.lerp(elbow,.86),elbow+bend*.2,elbow+low*1.3,elbow+low*2.4]
        self.hose(side+' sleeve',side+'Arm',smooth(path),[2.8,3.3,3.8,3.95,3.9,3.8,3.75,3.8,3.8,3.75,3.6,3.4,3.1,2.8,2.4],lambda i,j: 'clothdark' if j in (8,9,10) or i==10 and j%3 else 'cloth',16)
        u, v = axes(fore,self.frame(side+'ForeArm')@Y)
        self.rigid(side+' gauntlet',side+'ForeArm',lambda: gauntlet(side),elbow,(u,v,low*(fore.length/CUFF)))
        self.hand(side,elbow,hand,haft,low)
        self.shoulder(side,shoulder,up)

    def hand(self, side, elbow, hand, haft, low):
        """Raikon's gloved hand, larger. A closed or a resting hand keeps its shape, so it is modelled once and then only carried along."""
        pose = 'grip' if haft is not None else self.fields[side.lower()]
        if pose in ('fist','loose'):
            back = self.frame(side+'Hand')@X*(1 if side=='Left' else -1)
            back = back-low*back.dot(low)
            back = back.normalized() if back.length>.1 else low.orthogonal().normalized()
            thumb = low.cross(back)*(1 if side=='Left' else -1)
            away = max(0,back.x)
            turn = radians(self.TURN_IN)*away*away*(3-2*away)
            over = back*cos(turn)+thumb*sin(turn)
            own = Matrix((low,over,low.cross(over))).transposed()
            if (side,pose) not in self.casts:
                self.caught = {}
                super().hand(side,elbow,hand,None,low)
                into, middle = np.array(own), np.array(tuple(hand))
                for name,(points,solid) in self.caught.items():
                    model = Shape()
                    model.vertices, model.faces, model.colors, model.marks = [V(p) for p in (points-middle)@into], solid.faces, solid.colors, getattr(solid,'marks',[])
                    self.casts.setdefault((side,pose),{})[f'{side} {pose} plate' if name.endswith('plate') else name] = model
                self.caught = None
            for name,model in self.casts[side,pose].items():
                self.rigid(name,side+'Hand',lambda model=model: model,hand,own)
            shown = set(self.casts[side,pose])
        else:
            super().hand(side,elbow,hand,haft,low)
            shown = {f'{side} {pose if pose!="open" else "palm"}',side+' hand plate'}
        for each in (' grip',' fist',' palm',' loose',' hand plate',' fist plate',' loose plate'):
            if side+each in self.parts:
                self.parts[side+each].hide_render = side+each not in shown

    def shoulder(self, side, shoulder, along):
        """The dome hangs over the outside of the shoulder. A raised arm lifts it, and goes on past it."""
        sign = -1 if side=='Right' else 1
        q = self.frame('Spine2')
        height = q.inverted()@along
        level = V((height.x+sign*.5,height.y,0)).normalized()
        turn = min(radians(118),atan2(hypot(height.x,height.y),-height.z)*.90)
        down = q@(level*sin(turn)-Z*cos(turn))
        normal = q@V((sign*.95,-.16,.10))
        normal = (normal-down*normal.dot(down)).normalized()
        self.rigid(side+' pauldron',side+'Arm',lambda: pauldron(-sign),shoulder+normal*.3,(normal.cross(down),-normal,-down))

    # ---- the chain ----
    def draw_links(self, meshes):
        for i,(_,_,faces,colors) in enumerate(self.links.parts):
            name = ('Chain','Chain cast')[i]
            if i<len(meshes) and name not in self.parts:
                data = bpy.data.meshes.new(name)
                data.from_pydata(meshes[i].tolist(),[],faces)
                used = sorted(set(colors)-{'line'},key=lambda c: self.paint[c])
                for c in used:
                    data.materials.append(self.materials[self.paint[c]])
                data.materials.append(self.materials[-1])
                data.polygons.foreach_set('material_index',[used.index(c) if c in used else len(used) for c in colors])
                data.polygons.foreach_set('use_smooth',[True]*len(data.polygons))
                ob = self.parts[name] = bpy.data.objects.new(name,data)
                bpy.context.scene.collection.objects.link(ob)
                ob.scale = (.001,.001,.001)
                ob.hide_viewport = True
            if name in self.parts:
                ob = self.parts[name]
                ob.hide_render = i>=len(meshes)
                if i<len(meshes):
                    ob.data.vertices.foreach_set('co',meshes[i].astype(np.float32).ravel())
                    ob.data.update()

    def out_of_fist(self, fist, hang):
        """Where the weight is: mm from the fist, degrees, bow, and how far it is thrown (1) or hanging by itself (0). hang is where it swings, from the fist."""
        rest = degrees(atan2(hang.z,-hang.y)) if hang.length>.5 else -90.
        last, kind_ = None, None
        total = [0.]*4
        for entry,share in self.fields['out']:
            if share<=1e-6:
                continue
            kind = entry[0]
            if kind=='hang':
                e = [hang.length,rest,0.,0.]
            elif kind=='land':
                d = V((0,-entry[1]-fist.y,entry[2]-fist.z))
                e = [d.length,degrees(atan2(d.z,-d.y)),entry[3],1.]
            else:
                e = [*entry[1:],1.]
            if last is not None and (kind!='cast' or kind_!='cast' or self.fields.get('turn')):
                e[1] += 360*round((last-e[1])/360)
            last, kind_ = e[1], kind
            total = [a+b*share for a,b in zip(total,e)]
        whole = sum(w for _,w in self.fields['out'])
        return [v/whole for v in total]

    def chain(self, frame, travel, speed, spin, draw):
        """From the ring of the sickle to his left hand, round his forearm, and out of the fist to the weight."""
        fist, nodes = self.arms_now['Left'][2], 6
        legs = self.leg_capsules(3.6,travel)
        # Where he stands and breathes it sways like the weight of a clock, once to each side in a loop.
        frames, calm = self.clip['frames'], bool(self.clip.get('pendulum'))
        sway = radians(13)*cos(pi*(frame-min(frames))/max(1,max(frames)-min(frames))-.5)*calm
        guide = [fist+travel+(Y*sin(sway)-Z*cos(sway))*(HANG*i/nodes) for i in range(nodes+1)]
        # Heavy, on a chain: it keeps its swing for a long time.
        drop = self.solve('Weight',guide,V((0,0,-.1 if calm else -.55)),.30 if calm else .055,.7 if calm else .93,legs,3.6)
        drop = [p-drop[0] for p in drop]
        held, ball = self.held
        ball.at = 'chain'           # never a haft, and never put away
        if draw:
            ring = self.ring_now
        else:
            held.aim = float(self.read(self.clip,'blade',0,frame)) if self.clip.get('blade') else 0.
            ring = self.grip('Right')+self.turned(held)@BUTT
        taut = self.fields['taut']
        gap = (fist-ring).length
        sag = min(18,max(6,sqrt(max(0,LOOP**2-gap**2))*.42))*(1-taut)
        count = 8
        guide = [ring.lerp(fist,i/count)-Z*(sag*4*i/count*(1-i/count))+travel for i in range(count+1)]
        # It hangs on the side of him where his hands are, clear of his body, his legs and the plates over them.
        aside = (ring+fist)/2-self.position('Hips')
        aside = V((aside.x,aside.y,0)).normalized() if hypot(aside.x,aside.y)>1 else -Y
        clear = [(self.position('Hips'),self.position('Spine2'),11.)]+self.leg_capsules(4.2)
        line = np.array([tuple(p-travel) for p in guide])
        ends = np.clip(np.minimum(np.arange(count+1),np.arange(count+1)[::-1])/2,0,1)
        line = line+np.array(tuple(aside))*(exits(line,np.array(tuple(aside)),clear)*ends)[:,None]
        loop = self.solve('Loop',[V(p)+travel for p in line],V((0,0,-.35*(1-taut))),.24+.5*taut,.82,(),2.2)
        if not draw:
            return
        elbow, dry = self.arms_now['Left'][1], self.fields['air']<.5
        far, angle, bow, thrown = self.out_of_fist(fist,drop[-1])
        own = max(0,min(1,1-(far-HANG)/80))
        coil = sum((own if c is None else c)*w for c,w in self.fields['coil'])/sum(w for _,w in self.fields['coil'])
        fore = fist-elbow
        low = fore.normalized()
        u, v = axes(fore,self.frame('LeftForeArm')@Y)
        # Out of the fist to the weight: the chain that hangs, the curve of a cast, or on the way from the one to the other.
        hanging = smooth(smooth([fist+p for p in drop]))
        m = len(hanging)
        c, s = cos(radians(angle)), sin(radians(angle))
        on, off = V((0,-c,s)), V((0,s,c))
        end, half = fist+on*far, fist+on*(far*.52)+off*bow
        straight = [fist*(1-t)**2+half*(2*t*(1-t))+end*t*t for t in (i/(m-1) for i in range(m))]
        line = [a.lerp(b,thrown) for a,b in zip(hanging,straight)]
        near = self.position('Hips').x-22
        for i,p in enumerate(line):
            p.x += (min(p.x,near)-p.x)*self.fields['before']*min(1,i/(m-1)*4)
            if dry:
                p.z = max(p.z,2.0 if i<m-1 else 4.0)
        middle, along = line[-1], line[-1]-line[-4]
        along = along.normalized() if along.length>.01 else -Z
        if dry and middle.z-abs(along.z)*5<3.4:
            # On the deck it lies down instead of sinking in, with its point or with its ring.
            z = max(0,min(1,(middle.z-3.4)/5))*(1 if along.z>0 else -1)
            flat = V((along.x,along.y,0))
            along = (flat.normalized() if flat.length>.01 else -Y)*sqrt(max(0,1-z*z))+Z*z
        su, sv = axes(along,X)
        self.middle, self.weight_turn = middle, Matrix((along,su,along.cross(su))).transposed()
        ball.world = Matrix.LocRotScale(middle/1000,self.weight_turn.to_quaternion(),self.rig.matrix_world.to_scale())
        hooked = self.fields['hooked']>.5
        if hooked:
            ball.at = 'none'
            self.middle = middle if thrown>.5 else fist.copy()
        path = [fist] if hooked else [middle-along*4.0]+line[-4::-1]
        # Then the turns round the forearm, from the wrist up to the elbow.
        turns = TURNS*coil
        steps = int(turns*16)+1
        g = lambda s: keyed(GAUNTLET,s)[0]+WIRE+.45
        spiral, ups = [], [X]*len(path)
        if turns>.05:
            for i in range(steps+1):
                s, a = .80-.155*turns*i/steps, tau*turns*i/steps+.6
                ups.append((u*cos(a)+v*sin(a))*-1)
                spiral.append(elbow+fore*s-ups[-1]*g(s))
        path += spiral
        rest = spiral[-1] if spiral else fist-low*1.5
        # And the loop to the ring of the sickle. It hangs clear of the breast, the sash and the plates, on whichever side of him the hands are.
        if held.at!='none':
            run = [p-travel for p in loop]
            run = [p+(ring-run[0]) for p in run]
            miss = rest-run[-1]
            run = smooth(smooth([p+miss*(i/count)**1.5 for i,p in enumerate(run)]))
            run, way = np.array([tuple(p) for p in run]), np.array(tuple(aside))
            ease = np.clip(np.minimum(np.arange(len(run)),np.arange(len(run))[::-1])/7,0,1)
            run = run+way*(exits(run,way,clear)*ease)[:,None]
            # What the plates still cover comes out the same way.
            lack = np.maximum(0,(self.off_skirt(run,1.0)-run)@way)
            run = run+way*(lack*ease)[:,None]
            run[:,2] = np.maximum(run[:,2],1.6)
            path += [V(p) for p in run[::-1]]
            ups += [X]*len(run)
        if dry:
            # A link that stands on edge is WIDE/2 and its wire deep.
            path = [p if p.z>=2.3 else V((p.x,p.y,2.3)) for p in path]
        self.draw_links(self.links.along(path,ups))
        for ob,p in zip(self.ends,(fist,self.middle)):
            ob.location = p*.001
        ball.hilt, ball.tip = self.ends
        # What strikes. render.py reads blow after this.
        self.clip.setdefault('blow_',self.clip.get('blow','main'))
        self.clip['blow'] = 'off' if self.fields['whip']>.5 else self.clip['blow_']

    def anchors(self):
        """Points for effects that the bones do not know, metres: his eyes under the brow, his arms as they are drawn, the seal on the collar of the sickle (guard),
        and the weight (scabbard)."""
        q, root = self.frame('Head'), self.position('Head')
        near = -1 if (q@X).x>=0 else 1
        eye = lambda side: root+q@(self.skull+skin(.62*side,9.0,.4))
        aside = min(1,abs((q@Y).y))
        arms = {name+side[0]:self.arms_now[side][k]/1000 for side in SIDES for name,k in (('elbow',1),('hand',2))}
        hand = self.arms_now['Right'][2] if self.held[0].at=='hand' else self.sling_now[0]
        seal = hand+self.turn_now@(X*(GUARD+1.7+self.fields['slide']))
        return dict(eyes=((eye(1)+eye(-1))*.5).lerp(eye(near),aside)/1000, guard=None if self.held[0].at=='none' else seal/1000, scabbard=self.middle/1000, **arms)
