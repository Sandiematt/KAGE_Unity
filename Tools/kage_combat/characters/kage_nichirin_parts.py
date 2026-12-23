"""Nichirin, the sun glaive: a gilded shaft, a sun disc with its star between two wings, and a broad blade like a flame.
Measures from NichirinVisual.cs, 49 mm to the metre. +X from his right (rear) hand to the point.
"""
from math import cos, sin, tau
from mathutils import Vector as V
from characters.kage_mizuchi_parts import Polearm
from costume import X, Y, Z
from parts import Solid

BUTT, SUN, TIP = -30, 51, 79        # the flame at the butt, the middle of the sun disc and the point, mm from the rear hand


def sun_glaive():
    w = Solid()

    def slab(points, half, paint, rim=None, bevel=.62):
        """A flat piece in the plane of the blade with sloping rims, so its faces catch the light on both sides."""
        cx, cz = sum(p[0] for p in points)/len(points), sum(p[1] for p in points)/len(points)
        inner = [(cx+(x-cx)*bevel,cz+(z-cz)*bevel) for x,z in points]
        w.loft([[V((x,y,z)) for x,z in ring] for ring,y in ((inner,-half),(points,-half*.3),(points,half*.3),(inner,half))],
               [rim or paint,rim or paint,rim or paint])
        for ring,y in ((inner,-half-.02),(inner,half+.02)):
            w.loft([[V((x,y,z)) for x,z in ring],[V((x,y*1.06,z)) for x,z in ring]],[paint])

    r = .95
    stations, tones = [(BUTT+5,r,r)], []
    # Dark collars with a gold thread, as on the shaft of the game's.
    for x in (-19,-8,6,19,33):
        stations += [(x-1.7,r,r),(x-1.65,1.22,1.22),(x-.5,1.22,1.22),(x-.45,1.4,1.4),(x+.45,1.4,1.4),(x+.5,1.22,1.22),(x+1.65,1.22,1.22),(x+1.7,r,r)]
        tones += ['sungold','sunink','sunink','sunlit','sunlit','sunlit','sunink','sunink']
    stations.append((SUN-3,r*1.1,r*1.1))
    tones.append('sungold')
    w.profile(V(),Y,Z,stations,lambda i,j: 'sunlit' if tones[i]=='sungold' and j in (2,3) else 'sunbronze' if tones[i]=='sungold' and j in (7,8,9) else tones[i],n=12)
    # The butt: a small flame.
    slab([(BUTT-1.5,0),(BUTT+3,-2.6),(BUTT+7,0),(BUTT+3,2.6)],.8,'sunlit','sunamber')
    # The blade: a flame with its broad belly on the edge side, below, and a short swept back.
    face = [(SUN+2,-.8),(SUN+5,-4.4),(SUN+9,-6.1),(SUN+14,-6.3),(SUN+19.5,-5.0),(TIP-3.2,-2.4),(TIP,.6),(TIP-4.5,.9),(SUN+18.5,1.5),
            (SUN+13,3.8),(SUN+9.5,5.0),(SUN+8.6,3.0),(SUN+5,2.9),(SUN+2,1.2)]
    core = [(SUN+2,-.4),(SUN+7,-2.6),(SUN+12,-3.4),(SUN+18,-2.7),(TIP-1.6,.2),(SUN+18,.6),(SUN+12.5,2.2),(SUN+8,1.6),(SUN+2,.7)]
    n = len(face)
    w.loft([[V((x,y,z)) for x,z in face] for y in (-.22,.22)],lambda i,j: 'sunlit')
    for side in (-1,1):
        w.loft([[V((x,side*y,z)) for x,z in core_] for core_,y in ((face,.2),([(SUN+10+(x-SUN-10)*.93,z*.86) for x,z in face],.5))],
               lambda i,j: 'sunlit' if j in (0,1,2,3,4,5) else 'sungold')
        w.loft([[V((x,side*y,z)) for x,z in core] for y in (.45,.78)],['sungold'])
        # A bronze vein down its middle.
        w.loft([[V((x,side*y,z)) for x,z in ((SUN+4,0),(SUN+10,-1.3),(TIP-5,-.3),(SUN+10,.5))] for y in (.7,.92)],['sunbronze'])
    # Wings and rays behind it.
    for s in (-1,1):
        slab([(SUN-7,s*.6),(SUN-2.5,s*5),(SUN+3,s*7.4),(SUN+9.5,s*9.6),(SUN+4.6,s*5),(SUN+1.6,s*1.6)],.75,'sungold','sunamber',.7)
        slab([(SUN-1,s*2),(SUN-10.5,s*5.8),(SUN-4.4,s*.8)],.6,'sunamber','sunamber',.7)
    # The sun: a bronze rim, a gold ring, a dark well and the star in it.
    for r0,h,paint in ((5.0,1.0,'sunbronze'),(4.35,1.25,'sungold'),(3.3,1.42,'sunink')):
        w.profile(V((SUN,0,0)),X,Z,[(-h,r0*.94,r0*.94),(-h*.7,r0,r0),(h*.7,r0,r0),(h,r0*.94,r0*.94)],[paint]*3,n=24)
    star = [(SUN+cos(tau*k/16)*q,sin(tau*k/16)*q) for k in range(16) for q in [(3.1,.95,1.7,.95)[k%4]]]
    for side in (-1,1):
        w.loft([[V((x,side*y,z)) for x,z in star] for y in (1.4,1.66)],['sunfire'])
    return w


class Nichirin(Polearm):
    BUTT = BUTT
    METAL = dict(sunbronze=(150,72,32), sunamber=(228,136,34), sungold=(250,196,66), sunlit=(255,238,170), sunink=(66,30,38),
                 sunfire=(255,247,206))
    UNLIT = ('sunfire',)
