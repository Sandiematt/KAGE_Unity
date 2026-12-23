"""Raiko no Tachi, Raikon's trophy blade, in Kage's hands. The shape is the game's own (TachiVisual.cs), 50 mm to its metre."""
from mathutils import Vector as V
from characters.kage_heavy_parts import HeavyCostume
from costume import X, Y, Z
from parts import Solid

GUARD, TIP, SORI = 4, 79, 6.5      # mm: where the blade starts, where it ends, and how far its point curves up


def curve(x):
    return SORI*max(0,(x-GUARD)/(TIP-GUARD))**1.9


def tachi():
    """+X from the grip, the edge on -Z: a hilt for two hands, a round guard and a very long curved blade with a groove that glows red."""
    w = Solid()
    dip = lambda x: -.004*(x-GUARD)**2      # the hilt carries on the curve of the blade
    w.profile(V(),Y,Z,[(x,1.05,1.2,-dip(x)) for x in range(-23,4)],lambda i,j: 'band' if (i+(1 if j in (4,5,6,7,12,13,14,15) else 0))%3==0 else 'wrap',n=16)
    w.profile(V(),Y,Z,[(-24.8,1.3,1.45,-dip(-24)),(-22.4,1.3,1.45,-dip(-22.5))],['cap'],n=12)
    w.profile(V(),Y,Z,[(2.7,3.9,4.5),(3.1,4.2,4.9),(3.7,4.2,4.9),(4.1,3.9,4.5)],['ember','iron','ember'],n=20)
    w.colors[-2:] = ['iron','iron']      # its two faces: a level cut turns the blade past the camera
    w.profile(V(),Y,Z,[(4.1,1.3,2.1),(7.4,1.25,2.0)],['brass'],bevel=.6)
    # The cord at the cap trails behind.
    w.cord([V((x,0,z)) for x,z in ((-24,-3.1),(-27.5,-4.4),(-31,-6.6),(-33.5,-9.6))],[.5,.75,.7,.12],'cord',n=8)
    rings, n = [], 40
    for i in range(n+1):
        t = i/n
        x = 7+(TIP-7)*t
        point = max(0,(t-.93)/.07)
        low, top = curve(x)-1.95*(1-.18*t)*(1-point)+.35*point, curve(x)+1.8*(1-.2*t)*(1-.35*point)
        if i==n:
            low = top-.06
        side = [(.05,low),(.42,low+(top-low)*.27),(.62,low+(top-low)*.45),(.4,low+(top-low)*.5),(.4,low+(top-low)*.66),(.62,low+(top-low)*.71),(.5,top)]
        side = [(y*max(.12,1-point),z) for y,z in side]
        rings.append([V((x,-y,z)) for y,z in side]+[V((x,y,z)) for y,z in side[::-1]])
    def tone(i,j):
        j = j if j<7 else 12-j
        if j in (-1,6):
            return 'spine'
        return ('edge','steel','steeldark','ember','steeldark','spine')[j] if 1<i<n*.84 else ('edge','steel','steel','steel','spine','spine')[j]
    w.loft(rings,tone)
    return w


class Tachi(HeavyCostume):
    METAL = dict(wrap=(34,26,29), band=(122,31,36), cap=(176,182,192), iron=(54,46,50), brass=(201,164,92), cord=(158,36,40),
                 steel=(200,206,216), steeldark=(120,116,126), spine=(150,154,164), edge=(248,248,250), ember=(255,74,60))
    UNLIT = ('ember',)
