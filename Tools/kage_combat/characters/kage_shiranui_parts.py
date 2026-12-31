"""Shiranui, the twinblade staff (SAN-322), after docs/reference/final-act-weapons/05-shiranui.png: a shaft wrapped in black cord and a teal band that winds round it,
a gold lily at each end of the wrap and a green flame of a blade in each lily, its silver edge on the outside of the curve. Turned half round it looks the same: that
is the weapon. +X from his right fist to the front blade. 49 mm to the metre.

The staff turns about its middle, which lies between his hands. So the outlines are written from the middle, in the pixels of the owner's picture (at), and
both ends come out of one table. MIDDLE is how far it lies ahead of the right fist.

The game reads both ends off every drawing: Blade_Hilt and Blade_Tip are the front blade from the lily to the point, Off_Hilt and Off_Tip the rear one.
"""
from math import cos, sin, tau
from mathutils import Vector as V
from characters.kage_heavy_parts import HeavyCostume
from costume import X, Y, Z
from parts import Solid

MIDDLE, HALF = 8.0, 39.2        # mm from the right fist to the middle of the shaft, and from there to either point: .80 m
LILY = 19.0                     # mm from the middle to where a blade begins
FRONT, REAR = (MIDDLE+LILY,MIDDLE+HALF), (MIDDLE-LILY,MIDDLE-HALF)
R = 1.3                         # of the shaft

# The picture: its middle, and the way from one point to the other
_CENTRE, _ALONG = (614,629), (1198/1729,-1244/1729)


def at(*pixels):
    """Places on the front half of the picture as (mm from the middle along the shaft, mm to the side of the barbs)."""
    k = 2*HALF/1729
    return [(((x-_CENTRE[0])*_ALONG[0]+(y-_CENTRE[1])*_ALONG[1])*k, ((x-_CENTRE[0])*_ALONG[1]-(y-_CENTRE[1])*_ALONG[0])*k) for x,y in pixels]


# One blade: along the silver edge to the point, and back over the two barbs
BLADE = at((942,348),(1000,318),(1080,294),(1146,270),(1196,222),(1228,155),(1236,80),(1212,8),(1194,52),(1164,88),(1122,106),(1092,80),(1052,78),(1000,122),(1042,110),(1066,122),(1064,146),
           (1030,158),(970,150),(925,172),(895,207),(946,192),(972,208),(966,240),(936,254),(910,250),(900,292),(906,342))
EDGE = at((942,344),(1000,318),(1080,294),(1146,270),(1196,222),(1228,155),(1236,80),(1212,12),(1206,90),(1182,160),(1140,208),(1070,246),(1006,284))
FLAME = at((930,336),(944,290),(996,234),(1052,208),(1104,202),(1130,152),(1142,196),(1112,228),(1058,232),(1010,254),(990,274),(958,312))
CURL = at((925,196),(960,172),(1008,174),(1072,158),(1112,126),(1150,118),(1108,150),(1066,180),(1010,196),(972,186))
PETALS = [at((872,392),(860,352),(838,318),(872,322),(892,352),(892,386)), at((884,392),(884,340),(908,290),(922,338),(906,392)), at((884,396),(908,360),(944,350),(946,386),(916,376),(900,402))]


def staff():
    w = Solid()
    # The shaft in black cord, with a lit line along its top
    w.profile(V((MIDDLE,0,0)),Y,Z,[(-15.6,R,R),(15.6,R,R)],lambda i,j: 'cordlit' if j in (2,3) else 'cord',n=12)
    # The teal band goes round it on a slant: seven turns between the lilies, the same from either end
    ring = lambda x,r,lean: [V((MIDDLE+x+lean*cos(tau*k/12),r*cos(tau*k/12+tau/4),r*sin(tau*k/12+tau/4))) for k in range(12)]
    for i in range(7):
        x = (i-3)*3.85
        w.loft([ring(x-.85,R-.05,.95),ring(x-.7,R+.24,.95),ring(x+.7,R+.24,.95),ring(x+.85,R-.05,.95)],lambda i,j: 'teallit' if j in (0,1,11) else 'teal')
    for turn in (1,-1):
        place = lambda x,y,z: V((MIDDLE+turn*x,y,turn*z))

        def slab(points, low, high, paint, rim=None, bevel=.8):
            """A flat piece in the plane of the blade, on both of its sides at once when low is negative."""
            cx, cz = sum(p[0] for p in points)/len(points), sum(p[1] for p in points)/len(points)
            inner = [(cx+(x-cx)*bevel,cz+(z-cz)*bevel) for x,z in points]
            rings = ((inner,low),(points,low*.4),(points,high*.4),(inner,high)) if low<0 else ((points,low),(inner,high))
            w.loft([[place(x,y,z) for x,z in ring] for ring,y in rings],[rim or paint]*(len(rings)-1))
            if low<0:
                for d in (-1,1):
                    w.loft([[place(x,d*(high+e),z) for x,z in inner] for e in (0,.02)],[paint])
        # the collar and the lily
        w.profile(V((MIDDLE,0,0)),Y,Z,[(turn*x,r,r) for x,r in ((13.3,1.4),(13.6,1.85),(14.7,1.85),(15.0,1.5))][::turn],['lilylit','lily','lilydark'][::turn],n=14)
        w.profile(V((MIDDLE,0,0)),Y,Z,[(turn*x,r,r) for x,r in ((14.9,1.45),(16.2,1.3),(19.5,1.7),(20.2,.6))][::turn],['lily','lilylit','lily'][::turn],n=14)
        # the blade: dark flame, its silver edge, the curls of light in it
        w.loft([[place(x,y,z) for x,z in BLADE] for y in (-.42,.42)],['flame'])
        for d in (-1,1):
            w.loft([[place(x,d*y,z) for x,z in EDGE] for y in (.36,.62)],['keen'])
            w.loft([[place(x,d*y,z) for x,z in CURL] for y in (.36,.6)],['flamelit'])
            w.loft([[place(x,d*y,z) for x,z in FLAME] for y in (.36,.7)],['ghost'])
        for points,paint in zip(PETALS,('lily','lilylit','lily')):
            slab(points,-1.5,1.5,paint,'lilydark')
    return w


class Shiranui(HeavyCostume):
    METAL = dict(cord=(40,40,48), cordlit=(78,78,90), teal=(26,158,146), teallit=(78,206,190), lily=(222,162,46), lilylit=(255,218,112), lilydark=(146,96,22),
                 flame=(16,92,82), flamelit=(44,150,130), ghost=(112,246,172), keen=(228,232,238))
    UNLIT = ('ghost',)

    def step(self, frame, travel, cuffs, draw):
        self.second_end()
        super().step(frame,travel,cuffs,draw)

    def second_end(self):
        """The game's second weapon is the far end of this one: its hilt and its point ride on the shaft and not on his left hand."""
        main, off = self.held
        if off.solid is None:
            for ob, x in zip((off.hilt,off.tip),REAR):
                ob.parent, ob.location = main.socket, (x/10,0,0)
            off.solid = Solid()
            off.solid.vertices = [V()]          # nothing to draw, and nothing that could touch the deck

    def anchors(self):
        """The guard is the wrap between his hands: he blocks with it."""
        main = self.held[0]
        return dict(guard=main.socket.matrix_world@V((MIDDLE/10,0,0))) if main.at=='hand' else {}
