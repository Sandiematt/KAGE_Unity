"""The Vanguard Yari in Kage's hands: Shiden's, a black lacquered shaft banded violet, iron fittings, a long three-edged point and a violet
tassel. Its paints and proportions are the game's own drawing of it (SpearVisual.cs), so the yari his finisher leaves standing in the deck
(FinisherProp) is the one that was in his hands. Measures as Mizuchi's: +X from his right (rear) hand to the point.
"""
from math import hypot
from mathutils import Vector as V
from characters.kage_mizuchi_parts import BUTT, NECK, TIP, Mizuchi
from costume import Y, Z
from parts import Solid


def vanguard_yari():
    w = Solid()
    r = .95
    stations, tones = [(BUTT+5,r,r)], []
    for x in (-19,-9,3,16,29,42):
        stations += [(x-.95,r,r),(x-.9,1.3,1.3),(x-.3,1.3,1.3),(x-.25,1.36,1.36),(x+.25,1.36,1.36),(x+.3,1.3,1.3),(x+.9,1.3,1.3),(x+.95,r,r)]
        tones += ['yarishaft','yariband','yariband','yariglow','yariglow','yariglow','yariband','yariband']
    stations.append((NECK-3,r,r))
    tones.append('yarishaft')
    w.profile(V(),Y,Z,stations,lambda i,j: 'yarilit' if tones[i]=='yarishaft' and j in (2,3) else tones[i],n=12)
    # the butt spike and its iron cap
    w.profile(V(),Y,Z,[(BUTT-.5,.1,.1),(BUTT+3.2,.95,.95),(BUTT+3.5,1.35,1.35),(BUTT+4.9,1.35,1.35),(BUTT+5.1,1.0,1.0)],['yariiron','yarisilver','yariiron','yariiron'],n=10)
    # the bound collar under the point
    w.profile(V(),Y,Z,[(NECK-4,1.0,1.0),(NECK-3.7,1.55,1.55),(NECK-2.4,1.55,1.55),(NECK-2.2,1.25,1.25),(NECK-.2,1.25,1.25),(NECK,1.7,1.7),(NECK+1.4,1.6,1.6),(NECK+1.7,.8,.8)],
              ['yariiron','yarisilver','yariiron','yariband','yarisilver','yarisilver','yariiron'],n=12)
    path, wide = [(NECK+1,0),(NECK+3,0),(NECK+7,0),(NECK+14,0),(TIP,0)], [.95,1.35,1.95,1.45,.03]
    rings = []
    for (x,z),h in zip(path,wide):
        t = .9*min(1,h/1.2)
        rings.append([V((x,k*t,z+s*h)) for s,k in ((-1,0),(-.42,-.8),(0,-1),(.42,-.8),(1,0),(.42,.8),(0,1),(-.42,.8))])
    w.loft(rings,lambda i,j: ('yariedge','yarisilver','yarisilver','yariedge','yariedge','yarisilver','yarisilver','yariedge')[j])
    return w


class Yari(Mizuchi):
    # the tassel is Mizuchi's silk in another colour, so its two paints keep their names
    METAL = dict(yarishaft=(17,17,20), yarilit=(58,56,70), yariband=(113,79,163), yariglow=(228,214,255), yariiron=(108,112,118),
                 yarisilver=(176,182,194), yariedge=(240,242,250), tidesilk=(176,124,255), tidesilkdark=(104,66,170))
    UNLIT = ('yariglow',)
