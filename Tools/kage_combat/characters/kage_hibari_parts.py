"""Hibari, the jitte (SAN-319), after docs/reference/final-act-weapons/02-hibari.png: a blunt six-sided rod with a silver cap, one hooked prong beside it, a
lark on the plate they grow out of, a brass collar, a cord grip and a tassel. +X from his right fist to the cap, the prong on +Z. 49 mm to the metre.

The rod is .50 m from the bottom of the fork to its cap, as the owner's page has it. The prong is drawn a quarter further off the rod than in the picture and the
rod a little thicker, or the fork would close at the size he has on screen.

Clip fields read here, beside those of kage_weapons_parts.py and kage_heavy_parts.py:
  palm   how far his left hand is open: above .5 it is drawn as an open palm with the fingers together. One value, or one per exposure
"""
import math
from math import cos, sin, tau
from mathutils import Vector as V
from characters.kage_heavy_parts import HeavyCostume
from costume import X, Y, Z, rounded, smooth
from parts import Solid, radial

BUTT, FORK, TIP = -10.6, 8.2, 32.8      # mm from the middle of his fist: the butt cap, the bottom of the fork and the silver cap


def jitte():
    w = Solid()

    def slab(points, half, paint, rim=None, bevel=.7, middle=None):
        """A flat piece in the plane of the prong with sloping rims."""
        cx, cz = middle or (sum(p[0] for p in points)/len(points),sum(p[1] for p in points)/len(points))
        inner = [(cx+(x-cx)*bevel,cz+(z-cz)*bevel) for x,z in points]
        w.loft([[V((x,y,z)) for x,z in ring] for ring,y in ((inner,-half),(points,-half*.35),(points,half*.35),(inner,half))],[rim or paint,rim or paint,rim or paint])
        for ring,y in ((inner,-half-.02),(inner,half+.02)):
            w.loft([[V((x,y,z)) for x,z in ring],[V((x,y*1.05,z)) for x,z in ring]],[paint])

    def hexagon(x, high, deep):
        """A ring of the six-sided rod with a flat on top: the light falls along its upper faces."""
        return [V((x,deep*a,high*b)) for a,b in ((.5,1),(-.5,1),(-1,0),(-.5,-1),(.5,-1),(1,0))]
    # The grip: indigo cord over pale skin, five lozenges of it showing on each side.
    w.profile(V(),Y,Z,[(BUTT+1.5,1.12,1.35),(2.7,1.18,1.42)],['cordblue'],bevel=.6)
    for i in range(6):
        x = BUTT+2.0+2.05*i
        w.profile(V(),Y,Z,[(x,1.28,1.52),(x+.85,1.28,1.52)],['cordlit'],bevel=.6)
    for i in range(5):
        x = BUTT+3.45+2.05*i
        for side in (-1,1):
            w.loft([[V((x+a*.62,side*d,b*.78)) for a,b in ((-1,0),(0,-1),(1,0),(0,1))] for d in (1.05,1.4)],['skin'])
    # The butt cap, and the eye the tassel hangs from.
    w.profile(V(),Y,Z,[(BUTT-.2,1.05,1.25),(BUTT+.1,1.42,1.66),(BUTT+1.2,1.42,1.66),(BUTT+1.6,1.3,1.5)],['brasslit','brass','brassdark'],bevel=.65)
    w.ring(V((BUTT-.55,0,-.35)),X,Z,.72,.3,'tasselgold')
    # The collar, in two steps.
    w.profile(V(),Y,Z,[(2.5,1.5,1.78),(2.75,1.72,2.05),(3.45,1.72,2.05),(3.6,1.6,1.9),(4.3,1.6,1.9),(4.5,1.45,1.7)],['brasslit','brass','brassdark','brasslit','brass'],bevel=.65)
    # The plate and the prong: up from the collar, out to the side, and forward beside the rod with its end turned away from it.
    outline = [(4.3,-1.5),(6.2,-1.42),(9.6,-1.1),(9.6,1.05),(8.55,1.2),(8.05,1.75),(8.1,2.55),(8.75,3.05),(10.4,3.3),(12.6,3.5),(13.7,3.75),(14.25,4.75),
               (13.55,5.05),(12.9,4.65),(10.6,4.75),(8.2,4.65),(6.6,4.05),(5.5,2.5),(4.3,1.75)]
    w.loft([[V((x,y,z)) for x,z in outline] for y in (-.82,.82)],lambda i,j: 'steelblue' if 9<=j<=17 or j in (3,4,5) else 'navy')
    for side in (-1,1):
        # the light along the back of the prong and the plate, and the bevel inside the fork
        w.loft([[V((x,side*d,z)) for x,z in ((5.0,2.1),(6.2,3.75),(8.2,4.3),(10.6,4.42),(13.0,4.35),(13.0,3.95),(10.6,3.98),(8.4,3.85),(6.9,3.2),(5.8,1.75))] for d in (.8,.98)],['steellit'])
        w.loft([[V((x,side*d,z)) for x,z in ((7.7,1.35),(8.5,.75),(9.6,.62),(9.6,.98),(8.6,1.12),(8.05,1.55))] for d in (.8,.98)],['steelblue'])
        # the lark: a ring open at the top right, a wing and the body in it
        ring = [V((6.35+1.12*cos(tau*k/14),side*.9,.75+1.12*sin(tau*k/14))) for k in range(2,14)]
        w.cord(ring,[.1]+[.2]*10+[.08],'larkgold',n=6)
        w.loft([[V((x,side*d,z)) for x,z in ((5.75,.2),(6.5,.35),(7.35,1.15),(6.75,1.05),(6.35,1.95),(5.95,2.0),(6.05,1.1))] for d in (.84,1.06)],['larkgold'])
    # The rod: six faces, bright above and dark below, and the silver cap.
    faces = lambda i,j: ('steellit','steelblue','navy','navy','navy','steelblue')[j]
    w.loft([hexagon(x,h,d) for x,h,d in ((7.0,1.16,1.0),(9.4,1.12,1.0),(20,1.05,.96),(TIP-2.2,1.0,.92))],faces)
    w.loft([hexagon(x,h,d) for x,h,d in ((TIP-2.3,1.06,.98),(TIP-2.1,1.2,1.1),(TIP-.25,1.2,1.1),(TIP,1.0,.95))],lambda i,j: ('capwhite','cap','capdark','capdark','capdark','cap')[j])
    return w


class Hibari(HeavyCostume):
    HANDS = 'right'
    METAL = dict(navy=(33,40,82), steelblue=(74,98,158), steellit=(158,194,240), cap=(196,201,210), capwhite=(240,242,246), capdark=(132,138,150),
                 brass=(206,158,66), brasslit=(248,212,120), brassdark=(150,104,40), cordblue=(52,46,122), cordlit=(84,78,170), skin=(238,226,196),
                 larkgold=(246,196,84), tasselgold=(228,152,28), tasseldark=(170,104,16))
    BUTT = BUTT

    # ---- the open hand
    def fist(self, side, wrist):
        super().fist(side,wrist)
        opened = side=='Left' and self.at_exposure('palm',0,getattr(self,'shown',0))>.5
        for name in [n for n in self.parts if n.startswith((side+' fist',side+' finger',side+' knuckle',side+' thumb'))]:
            self.parts[name].hide_render = opened
        if side=='Left':
            self.open_palm(wrist,opened)

    def open_palm(self, wrist, show):
        """The left hand open to check a man who comes in: the heel of the palm forward, the fingers together and up, the thumb apart."""
        names = [f'Left palm{n}' for n in ('',' ink',' line 0',' line 1',' line 2')]
        if not show:
            for name in names:
                if name in self.parts:
                    self.parts[name].hide_render = True
            return
        elbow = self.position('LeftForeArm')
        fore = wrist-elbow
        fore.x = 0
        fore = fore.normalized() if fore.length>1 else -Y
        # The wrist is bent back: the fingers stand up from the line of the forearm.
        up = V((0,fore.z,-fore.y))
        if up.z<0:
            up = -up
        bend = math.radians(48)
        along, across = fore*cos(bend)+up*sin(bend), up*cos(bend)-fore*sin(bend)

        def yz(t, h):
            p = wrist+along*t+across*h
            return (p.y,p.z)
        shape = [yz(*p) for p in ((-.5,-1.3),(.9,-2.05),(2.6,-2.0),(4.4,-1.55),(6.4,-1.0),(7.9,-.55),(8.15,.05),(7.5,.6),(6.0,1.0),(4.2,1.45),(3.6,2.2),(3.5,3.2),(2.8,3.6),
                                  (2.0,3.0),(1.5,2.1),(.6,1.6),(-.5,1.3))]
        self.cut_cloth('Left palm',rounded(shape),wrist.x-2.3,'glove',.6)
        for k,h in enumerate((-.75,-.05,.6)):
            self.stroke(f'Left palm line {k}',[yz(4.0,h*1.15),yz(6.9,h*.62)],.26,wrist.x-2.46,'knuckle')
        for name in names:
            if name in self.parts:
                self.parts[name].hide_render = False

    # ---- the tassel
    def step(self, frame, travel, cuffs, draw):
        super().step(frame,travel,cuffs,draw)
        self.tassel(frame,travel,draw)

    def tassel(self, frame, travel, draw):
        """The tassel on the butt: a cord and a tuft on a chain of its own, which swings after the hand and hangs when it is still."""
        held = self.held[0]
        out = held.at=='hand'
        names = ('Blade tassel','Blade tassel tuft','Blade tassel light')
        for name in names:
            for part in (name,name+' ink'):
                if part in self.parts:
                    self.parts[part].hide_render = not out
        aim = held.aim if draw else self.blade_now(frame)
        way = radial(-math.radians(held.yaw))*cos(math.radians(aim))+Z*sin(math.radians(aim))
        shift = X*(getattr(self,'weapon_shift',0) if draw else 0)
        root = self.grip('Right')+way*(BUTT-1.1)+shift
        guide = [root+travel-shift]
        for i in range(4):
            guide.append(guide[-1]+(way*-.35*(1-i/3)-Z).normalized()*1.65)
        path = self.solve('Blade tassel',guide,V((0,.14+.05*sin(frame*.27),-.42)),.2,.74,floor=1.)
        if not draw or not out:
            return
        path = smooth([V((0,(p-path[0]+root).y,(p-path[0]+root).z)) for p in path])
        last = len(path)-1
        split = max(1,round(last*.38))

        def sides(run, width):
            left, right = [], []
            for i in run:
                d = path[min(last,i+1)]-path[max(0,i-1)]
                d = d.normalized() if d.length>1e-6 else -Z
                for side,s in ((left,1),(right,-1)):
                    side.append((path[i].y-d.z*width(i)*s,max(.7,path[i].z+d.y*width(i)*s)))
            return left, right
        self.band(names[0],*sides(range(0,split+1),lambda i: .42),root.x-1.0,'tasselgold',.42)
        flare = lambda i: .62+.95*((i-split)/max(1,last-split))**.8
        self.band(names[1],*sides(range(split,last+1),flare),root.x-1.2,'tasselgold',.5)
        self.band(names[2],*sides(range(split,last+1),lambda i: flare(i)*.22),root.x-1.35,'tasseldark')

    def blade_now(self, frame):
        keys = sorted(dict(zip(self.clip['frames'],self.clip.get('blade') or [0]*len(self.clip['frames']))).items())
        for (a,u),(b,v) in zip(keys,keys[1:]):
            if frame<=b:
                return u+(v-u)*max(0,frame-a)/(b-a)
        return keys[-1][1]
