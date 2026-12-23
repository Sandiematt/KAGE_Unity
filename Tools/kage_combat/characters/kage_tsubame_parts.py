"""Tsubame, the twin fangs, one in each of Kage's hands. The shape is the game's own (TwinVisual.Tsubame), 50 mm to its metre."""
from math import cos, pi, radians, sin
from mathutils import Vector as V
from characters.kage_heavy_parts import HeavyCostume
from costume import X, Y, Z
from parts import Solid

LONG, STEP = 21, 3.6        # mm of blade, and where it starts ahead of the middle of the fist


def tsubame():
    """+X from the grip, the edge on -Z: a short fang that bows up like a swallow's wing, a wing guard and a swallow-tail pommel."""
    w = Solid()
    w.profile(V(),Y,Z,[(-5.6,.95,1.05),(3.2,.95,1.05)],['grip'],bevel=.6)
    for i in range(4):
        w.profile(V(),Y,Z,[(-4.6+2*i,1.08,1.2),(-3.9+2*i,1.08,1.2)],['cyan'],bevel=.6)
    def plate(points, depth, paint):
        """A thin plate in the picture plane. Its outline must be seen whole from the middle of the first and last point."""
        w.loft([[V((x,y,z)) for x,z in points] for y in (-depth,depth)],[paint])
    for s in (-1,1):
        plate([(-5.2,-.9*s),(-5.2,.9*s),(-8.9,2.5*s),(-7.0,.05*s)],.72,'brass')        # the two prongs of the pommel
        plate([(4.2,-.2*s),(4.2,.8*s),(3.6,3.0*s),(1.9,4.1*s),(2.9,1.6*s),(3.0,-.2*s)],.95,'brass')
    rings, n = [], 26
    for i in range(n+1):
        u = i/n
        bow = 5.2*u**2.2
        low = bow-(1.35*(1-u**1.15)+.62*sin(u*pi)+.05)*1.12
        top = bow+(1.2-1.1*max(0,(u-.16)/.84)**1.3)*1.05+(.75 if 1<i<5 else 0)*(1-abs(i-3)/2)
        thick = .62*(1-.55*u)*min(1,(1-u)*9+.08)
        lit = low+(top-low)*.24
        side = [(.05,low),(thick*.7,lit),(thick,low+(top-low)*.62),(thick*.8,top)]
        rings.append([V((STEP+LONG*u,-y,z)) for y,z in side]+[V((STEP+LONG*u,y,z)) for y,z in side[::-1]])
    tones = ('cyan','steel','spine','spine','spine','steel','cyan','hot')
    w.loft(rings,lambda i,j: tones[j])
    for s in (-1,1):
        path = [V((STEP+LONG*u,s*.58*(1-.5*u),5.2*u**2.2+(.38 if k%2 else -.25))) for k,u in enumerate((.12,.22,.32,.42,.52,.62,.72))]
        w.cord(path,[.14,.17,.17,.16,.15,.13,.08],'engraved',n=6)
    return w


class Tsubame(HeavyCostume):
    HANDS = 'right'
    METAL = dict(grip=(52,46,40), brass=(201,164,92), steel=(203,210,220), spine=(140,146,158), engraved=(122,95,52),
                 cyan=(56,200,255), hot=(230,249,255))
    UNLIT = ('cyan','hot')

    def step(self, frame, travel, cuffs, draw):
        super().step(frame,travel,cuffs,draw)
        if not draw or len(self.held)<2 or self.held[1].at!='hand':
            return
        # The left blade stays with the left fist, however far the right one was brought forward.
        off = self.held[1]
        turn = (self.rig.matrix_world@self.bone('LeftHand').matrix).to_quaternion()
        apart = (self.shift.get('Left',0)-self.weapon_shift)/1000/self.rig.matrix_world.to_scale().x
        off.rest = off.home+turn.inverted()@V((apart,0,0))
        self.parts['Held off weapon'].rotation_euler.x = radians(self.at_exposure('off_roll',0,frame))
