"""Kannuki, the gatebolt tonfa (SAN-318), after docs/reference/final-act-weapons/01-kannuki.png: an eight-sided iron bar with a teal stripe and three gold gate
studs, square copper caps, a riveted copper collar, a wrapped side handle and a small teal bow. One in each of Kage's hands. 49 mm to the metre.

The middle of his fist is the origin and the side handle is +Z through it, so turning the model about Z is the pivot of a real tonfa: the handle stays in the fist and
the bar goes round it. The bar lies DROP under the fist. +X is the long end. Folded, it runs back along the outside of the forearm and ends just past the elbow, and
the short end stands out ahead of the knuckles.

Clip fields read here, beside those of kage_weapons_parts.py and kage_heavy_parts.py:
  out, off_out   how far each bar is turned out. 0 (the default): folded, along the forearm of that very drawing, whatever blade says. 1: as blade and weapon_yaw
             (off_blade, off_yaw) have it. A folded bar needs a yaw of 180, which is all a clip has to say about it. One value, or one per exposure
  off_roll   roll of the left one. 90 lays its handle toward the camera, so that the bar turns in the plane of the picture. One value, or one per exposure
"""
from math import atan2, cos, degrees, radians, sin
from mathutils import Vector as V
from characters.kage_heavy_parts import HeavyCostume
from costume import X, Y, Z
from parts import Solid

LONG, SHORT = 20.0, -7.0        # mm from the side handle to the end of each cap
DROP = 3.9                      # mm from the middle of the fist down to the middle of the bar


def kannuki():
    w = Solid()
    low = V((0,0,-DROP))

    def eight(x, r, side=1.0):
        """A ring of the bar. Its eight flats face up, down, the camera, away, and the four between."""
        k = .46
        return [low+V((x,r*side*a,r*b)) for a,b in ((-1,k),(-k,1),(k,1),(1,k),(1,-k),(k,-1),(-k,-1),(-1,-k))]
    # flats: the one toward the camera and its twin behind are dark, the upper bevels catch the light
    iron = lambda i,j: ('sheen','iron','sheen','iron','irondark','irondark','irondark','iron')[j]
    w.loft([eight(x,r) for x,r in ((-5.4,1.38),(-2.2,1.42),(2.1,1.42),(17.8,1.86))],iron)
    # the stripe, on both sides and underneath: whichever way he turns it, one is seen
    for s in (-1,1):
        w.loft([[low+V((x,s*(r+d),h)) for h in (-.42*r,.42*r)]+[low+V((x,s*(r-.1),h)) for h in (.42*r,-.42*r)] for x,r,d in ((2.3,1.42,.06),(17.8,1.86,.06))],['teal'])
    w.loft([[low+V((x,h,-r-.06)) for h in (-.42*r,.42*r)]+[low+V((x,h,-r+.1)) for h in (.42*r,-.42*r)] for x,r in ((2.3,1.42),(17.8,1.86))],['teal'])
    # three pyramids of a gate stud on each of them
    for x in (7.6,11.3,15.0):
        r = 1.42+(x-2.1)/15.7*.44
        for out, up in ((-Y,Z),(Y,Z),(-Z,Y)):
            base, tip = low+V((x,0,0))+out*(r+.05), low+V((x,0,0))+out*(r+.95)
            corners = [base+X*1.35,base+up*1.35,base-X*1.35,base-up*1.35]
            for i in range(4):
                a, b = corners[i], corners[(i+1)%4]
                w.loft([[a,b,base],[tip,tip+(b-a)*.002,tip-out*.05]],['studlit' if i in (0,1) else 'stud' if i==3 else 'studdark'])
    # the square copper caps
    def cap(x0, x1, r):
        d = .32*(1 if x1>x0 else -1)
        w.profile(low,Y,Z,[(min(x0,x1),r-.3,r-.3),(min(x0,x1)+.32,r,r),(max(x0,x1)-.32,r,r),(max(x0,x1),r-.3,r-.3)],['copperlit','copper','copperlit'],bevel=.86)
    cap(17.5,LONG,2.5)
    cap(-5.0,SHORT,1.95)
    # the collar the handle grows out of: a riveted box and a round lip
    w.profile(low,Y,Z,[(-2.5,1.85,1.85),(-2.2,2.12,2.12),(1.5,2.12,2.12),(1.7,1.9,1.9)],['copperlit','copper','copperdark'],bevel=.84)
    w.profile(low,Y,Z,[(1.7,2.0,2.0),(1.95,2.4,2.4),(2.55,2.4,2.4),(2.8,2.0,2.0)],['copperlit','copper','copperdark'],n=16)
    for s in (-1,1):
        for x in (-1.45,.65):
            c = low+V((x,s*2.15,.75))
            w.loft([[c+X*(a*q)+Z*(b*q)+Y*(s*h) for a,b in ((1,0),(.7,.7),(0,1),(-.7,.7),(-1,0),(-.7,-.7),(0,-1),(.7,-.7))] for q,h in ((.62,-.05),(.52,.26),(.2,.4))],['copperlit','copperlit'])
    # the handle: a copper foot, teal wrap in crossed turns, a copper cap with a rim
    up = lambda stations,tones: w.profile(V(),X,Y,stations,tones,n=14)
    up([(-2.1,1.55,1.55),(-1.75,1.7,1.7),(-1.1,1.7,1.7),(-.9,1.3,1.3)],['copperlit','copper','copperdark'])
    up([(-1.0,1.12,1.12),(3.5,1.12,1.12)],['tealdark'])
    for i in range(5):
        z = -.75+.86*i
        w.loft([[V((q*c,q*n,z+k+lean*c*.4)) for c,n in ((1,0),(.7,.7),(0,1),(-.7,.7),(-1,0),(-.7,-.7),(0,-1),(.7,-.7))]
                for lean in ((1,-1)[i%2],) for q,k in ((1.2,-.06),(1.36,.12),(1.36,.42),(1.2,.6))],['teal','tealit','teal'])
    up([(3.35,1.4,1.4),(3.6,1.72,1.72),(4.55,1.72,1.72),(4.85,1.4,1.4)],['copperlit','copper','copperlit'])
    # the bow under the collar: two loops and two tails, on both sides so that it is seen from either
    for s in (-1,1):
        c = low+V((2.3,s*2.05,-2.3))
        for d in (-1,1):
            w.cord([c,c+V((.75*d,0,.62)),c+V((1.25*d,0,.05)),c+V((.7*d,0,-.42)),c],[.2,.26,.28,.26,.2],'teal',n=6)
            w.loft([[c+V((a*d,b,z)) for a,b in ((q,-.14),(q+t,-.14),(q+t,.14),(q,.14))] for q,t,z in ((.05,.3,0),(.35,.65,-1.7),(.3,1.0,-2.7))],['teal','tealdark'])
        w.cord([c+V((-.3,0,.05)),c+V((.3,0,.05))],[.34,.34],'tealit',n=6)
    return w


class Kannuki(HeavyCostume):
    HANDS = 'right'
    METAL = dict(iron=(44,42,50), irondark=(24,22,28), sheen=(108,103,116), teal=(0,112,116), tealit=(34,150,150), tealdark=(4,66,72),
                 copper=(184,104,70), copperlit=(236,164,122), copperdark=(116,58,38), stud=(206,166,62), studlit=(250,224,132), studdark=(132,98,28))

    def step(self, frame, travel, cuffs, draw):
        if draw:
            for held,field in zip(self.held,('out','off_out')):
                self.fold(held,self.at_exposure(field,0,frame))
        super().step(frame,travel,cuffs,draw)
        if not draw or len(self.held)<2:
            return
        main, off = self.held
        self.rolled(main,self.at_exposure('roll',0,frame))
        if off.at!='hand':
            return
        # The left baton stays with the left fist, however far the right one was brought forward.
        turn = (self.rig.matrix_world@self.bone('LeftHand').matrix).to_quaternion()
        apart = (self.shift.get('Left',0)-self.weapon_shift)/1000/self.rig.matrix_world.to_scale().x
        off.rest = off.home+turn.inverted()@V((apart,0,0))
        roll = self.at_exposure('off_roll',0,frame)
        self.parts['Held off weapon'].rotation_euler.x = radians(roll)
        self.rolled(off,roll)

    def fold(self, held, out):
        """Lay the bar back along the forearm, as far as it is not turned out."""
        if held.at!='hand' or out>=1:
            return
        fore = self.position(held.side+'Hand')-self.position(held.side+'ForeArm')
        back = -degrees(atan2(fore.z,-fore.y))
        back += 360*round((held.aim-back)/360)
        held.aim = back+(held.aim-back)*max(0,out)

    @staticmethod
    def rolled(held, roll):
        """The bar goes round the handle's foot with the roll, and the points the game reads off the drawing go with it."""
        for ob in (held.hilt,held.tip):
            ob.location.y, ob.location.z = DROP*sin(radians(roll))/10, -DROP*cos(radians(roll))/10
