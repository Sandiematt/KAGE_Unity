"""Onikiri, the oni cleaver, in Kage's hands. The shape is the game's own (CleaverVisual.cs), 50 mm to its metre."""
from mathutils import Vector as V
from characters.kage_heavy_parts import HeavyCostume
from costume import X, Y, Z
from parts import Solid


def onikiri():
    """+X from the grip, the edge on -Z: a long corded handle, a square guard and a broad blade with a clipped point."""
    w = Solid()
    w.profile(V(),Y,Z,[(-26.5,.9,1.2),(-25.6,1.8,2.2),(-23.2,1.8,2.2),(-22.9,1.15,1.25),(2.6,1.15,1.25)],
              ['iron','ironlit','iron','cord'],bevel=.55)
    for i in range(13):
        w.profile(V(),Y,Z,[(-21.4+1.85*i,1.4,1.5),(-20.6+1.85*i,1.4,1.5)],['cordlit'],bevel=.55)
    w.profile(V(),Y,Z,[(2.4,1.9,3.5),(2.9,2.2,4.1),(5.6,2.2,4.1),(6.1,1.9,3.5)],['ironlit','iron','ironlit'],bevel=.75)
    # x, edge, spine. The front drops square from the point to the belly.
    outline = ((5.6,-3.0,2.6),(8,-4.3,2.75),(12.9,-6.3,3.0),(20,-7.0,3.4),(27,-7.5,3.85),(34,-7.75,4.3),(37,-7.85,4.45),
               (41,-7.95,4.65),(45.2,-8.0,2.9),(48.4,-8.0,1.5),(49.1,-6.6,1.1))
    rings = []
    for x,low,top in outline:
        fit = lambda z: min(z,top-.25)
        side = [(.12,low),(.75,low+1.25),(.95,fit(.3)),(.62,fit(.65)),(.5,fit(1.05)),(.5,fit(1.45)),(.62,fit(1.85)),(.95,fit(2.2)),(.8,top)]
        rings.append([V((x,-y,z)) for y,z in side]+[V((x,y,z)) for y,z in side[::-1]])
    def tone(i,j):
        j = j if j<9 else 16-j
        if j<0 or j==8:
            return 'steellit'
        groove = 1<=i<=6
        return ('edge','steel','soot' if groove else 'steel','soot' if groove else 'steel',
                'ember' if 1<=i<=4 else 'soot' if groove else 'steel','soot' if groove else 'steel','soot' if groove else 'steel','steeldark')[j]
    w.loft(rings,tone)
    # The eye: a dark diamond let into both faces.
    for side in (-1,1):
        w.loft([[V((43+a*1.7,side*d,-1.7+b*1.7)) for a,b in ((-1,0),(0,-1),(1,0),(0,1))] for d in (.7,1.02)],['soot'])
    return w


class Onikiri(HeavyCostume):
    METAL = dict(iron=(107,98,88), ironlit=(150,139,124), cord=(90,42,38), cordlit=(126,64,54), steel=(163,168,176),
                 steellit=(202,206,212), steeldark=(112,112,120), soot=(42,34,32), edge=(242,240,236), ember=(255,106,60))
    UNLIT = ('ember',)
