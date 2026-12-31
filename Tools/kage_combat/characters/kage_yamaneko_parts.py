"""Yamaneko, the wildcat claws (SAN-321), after docs/reference/final-act-weapons/04-yamaneko.png: a black gauntlet strapped to each forearm, gold at its edges, violet wraps
round its middle, a cat's eye on the plate over the back of the hand, and three silver claws with a violet light along their backs. 49 mm to the metre.

The middle of his fist is the origin, +X runs out through the knuckles and the claws are stacked along Z. They reach 0.24 m past the knuckles. The gauntlet is one piece from
the elbow to the points, so his wrist is always straight: it lies along the forearm of the very drawing, whatever that is doing, and a clip says nothing about it.

Clip fields read here, beside those of kage_weapons_parts.py and kage_heavy_parts.py:
  wrist, off_wrist   degrees the claws are bent up from the line of the forearm. 0 is the default. One value, or one per exposure
  roll, off_roll     0: the points hook down, for a blow from above or a level one. 180: they hook up, for one from below. One value, or one per exposure
"""
from math import atan2, cos, degrees, pi, radians, sin
from mathutils import Vector as V
from characters.kage_heavy_parts import HeavyCostume
from costume import X, Y, Z
from parts import Solid

CUFF, ROOT, TIP = -12.6, 3.4, 14.0       # mm from the middle of the fist: the gold cuff at the elbow, the sockets of the claws and the points
CLAWS = (2.75, .25, -2.25)               # how high each claw sits


def yamaneko():
    w = Solid()

    def plate(points, half, paint, rim=None, bevel=.82, middle=None):
        """A flat piece in the plane of the claws with sloping rims, the same on both sides."""
        cx, cz = middle or (sum(p[0] for p in points)/len(points),sum(p[1] for p in points)/len(points))
        inner = [(cx+(x-cx)*bevel,cz+(z-cz)*bevel) for x,z in points]
        rim = rim or paint
        w.loft([[V((x,y,z)) for x,z in ring] for ring,y in ((inner,-half),(points,-half*.8),(points,half*.8),(inner,half))],[rim,rim,rim])
        for y in (-half-.03,half+.03):
            w.loft([[V((x,y,z)) for x,z in inner],[V((x,y*1.02,z)) for x,z in inner]],[paint])

    # The sleeve of the gauntlet: eight flats, the upper ones catch the light.
    iron = lambda i,j: ('violetdark','iron','sheen','iron','violetdark','ironblack','ironblack','ironblack')[j]
    w.profile(V(),Y,Z,[(CUFF+1.0,2.75,3.15),(-9.5,2.5,2.75),(-6,2.35,2.45),(-1.6,2.5,2.6)],iron,bevel=.5)
    # The flared cuff, longer over the elbow, with its gold edge.
    w.profile(V(),Y,Z,[(CUFF+.2,2.85,3.35),(CUFF+.5,3.1,3.65),(CUFF+1.2,3.0,3.5),(CUFF+1.5,2.7,3.1)],['brasslit','brass','brassdark'],bevel=.55)
    # The violet wraps: three slanting turns, and one across them.
    for x,lean,tone in ((-8.7,.55,'violetdark'),(-6.9,-.5,'violet'),(-5.0,.5,'violet'),(-3.2,-.45,'violetdark')):
        w.loft([[V((x+k+lean*b*.9,2.55*a*q,2.72*b*q)) for a,b in ((1,.5),(.5,1),(-.5,1),(-1,.5),(-1,-.5),(-.5,-1),(.5,-1),(1,-.5))] for q,k in ((1.0,-.75),(1.09,-.6),(1.09,.6),(1.0,.75))],
               lambda i,j,tone=tone: 'violetlit' if tone=='violet' and j in (0,2) else tone)
    # The fist guard: a block over the knuckles in three facets, and the plate with the eye on the back of the hand.
    w.loft([[V((x,y*d,z)) for y,z in ((1,top*.55),(.55,top),(-.55,top),(-1,top*.55),(-1,-low*.6),(-.5,-low),(.5,-low),(1,-low*.6))] for x,d,top,low in
            ((-2.2,2.55,2.9,2.5),(-.4,3.0,4.0,2.9),(1.8,3.1,4.15,3.3),(3.3,2.7,3.75,3.1),(3.9,2.2,3.3,2.7))],lambda i,j: ('iron','sheen','iron','iron','ironblack','ironblack','ironblack','iron')[j])
    for z in (1.55,-1.05):          # the joints between the three plates of the knuckles
        for s in (-1,1):
            w.loft([[V((x,s*d,z+k)) for x,k in ((1.2,-.13),(3.4,-.16),(3.4,.16),(1.2,.13))] for d in (2.9,3.16)],['ironblack'])
    shape = [(-3.6,.4),(-2.9,1.9),(-1.6,2.5),(-.9,3.9),(1.0,3.55),(1.35,1.2),(.7,-1.0),(-.2,-2.75),(-2.6,-2.2),(-3.0,-.8)]
    plate(shape,3.42,'iron','brass',.86,(-1.0,.5))
    for s in (-1,1):
        def slab(points, d0, d1, paint):
            w.loft([[V((x,s*d,z)) for x,z in points] for d in (d0,d1)],[paint])
        # the eye: a violet brow and cheek, gold, and the slit
        slab([(-2.7,.75),(-1.5,1.7),(.1,1.95),(.85,2.7),(.2,2.65),(-.9,2.3),(-2.0,1.6)],3.4,3.56,'violet')
        slab([(-2.1,-.5),(-.8,-.85),(.35,-.2),(.9,.7),(.6,-.6),(-.5,-1.6),(-1.6,-1.25)],3.4,3.56,'violet')
        slab([(-2.35,.35),(-1.5,1.05),(-.5,1.3),(.45,1.0),(.95,.4),(.1,-.25),(-1.0,-.35)],3.4,3.62,'eye')
        slab([(-.95,.45),(-.7,1.1),(-.45,.45),(-.7,-.2)],3.6,3.7,'ironblack')
    # The claws, each out of a gold socket: straight, then hooked down at the point. A lit upper side, a grey edge under it and the violet light along the back.
    for n,z in enumerate(CLAWS):
        long = TIP-(0,.35,.9)[n]
        w.profile(V((0,0,z)),Y,Z,[(ROOT-.5,1.05,1.0),(ROOT-.1,1.3,1.28),(ROOT+.9,1.3,1.28),(ROOT+1.3,.95,1.02)],['brasslit','brass','brassdark'],bevel=.62)
        rings, m = [], 14
        for i in range(m+1):
            u = i/m
            x = ROOT+.8+(long-ROOT-.8)*u
            drop = -2.2*max(0,u-.42)**1.75/.58**1.75
            high = .98*(1-u**2.6)+.03
            half = .62*(1-.8*u)
            top, low = z+drop+high*.72, z+drop-high*.95
            rings.append([V((x,half*.3,top)),V((x,-half*.3,top)),V((x,-half,top-high*.55)),V((x,-half*.75,low+high*.5)),V((x,0,low)),V((x,half*.75,low+high*.5)),V((x,half,top-high*.55))])
        w.loft(rings,lambda i,j: ('steel','steel','steel','edge','edge','steel','steel')[j])
        for s in (-1,1):
            run = [(u,ROOT+.8+(long-ROOT-.8)*u,z-2.2*max(0,u-.42)**1.75/.58**1.75) for u in (.06,.2,.36,.5,.62)]
            line = [(x,c+.62*(1-u**2.6)-.05) for u,x,c in run]+[(x,c+.62*(1-u**2.6)-.05-.26*sin(pi*min(1,(u+.12)/.76))) for u,x,c in run[::-1]]
            w.loft([[V((x,s*(.62*(1-.8*(x-ROOT)/(long-ROOT))+d),q)) for x,q in line] for d in (-.12,.1)],['glow'])
    return w


class Yamaneko(HeavyCostume):
    HANDS = 'right'
    METAL = dict(iron=(44,41,50), ironblack=(22,20,26), sheen=(112,106,122), brass=(204,164,82), brasslit=(248,222,144), brassdark=(146,106,44), violet=(136,66,164), violetlit=(172,98,198),
                 violetdark=(82,36,108), eye=(252,196,40), steel=(206,208,220), edge=(128,126,142), glow=(176,60,255))
    UNLIT = ('glow','eye')

    def step(self, frame, travel, cuffs, draw):
        if draw:
            for held,field in zip(self.held,('wrist','off_wrist')):
                self.strapped(held,self.at_exposure(field,0,frame))
        super().step(frame,travel,cuffs,draw)
        if not draw or len(self.held)<2 or self.held[1].at!='hand':
            return
        # The left claws stay with the left fist, however far the right one was brought forward.
        off = self.held[1]
        turn = (self.rig.matrix_world@self.bone('LeftHand').matrix).to_quaternion()
        apart = (self.shift.get('Left',0)-self.weapon_shift)/1000/self.rig.matrix_world.to_scale().x
        off.rest = off.home+turn.inverted()@V((apart,0,0))
        self.parts['Held off weapon'].rotation_euler.x = radians(self.at_exposure('off_roll',0,frame))

    def strapped(self, held, wrist):
        """The gauntlet lies along the forearm of this drawing."""
        if held.at!='hand':
            return
        fore = self.position(held.side+'Hand')-self.position(held.side+'ForeArm')
        held.aim, held.yaw = degrees(atan2(fore.z,-fore.y))+wrist, 0

    def way(self, held, slide=0):
        """It is strapped on: the deck never tips it out of the line of his arm. Only a body that has fallen lays it down."""
        if getattr(self,'falls',False):
            return super().way(held,slide)
        return -Y*cos(radians(held.aim))+Z*sin(radians(held.aim))
