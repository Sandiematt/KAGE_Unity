"""Models only FansSample has. parts.find looks here before the shared catalogue. Needs Blender."""
from math import cos, radians, sin
from mathutils import Vector as V
from costume import Y, Z
from parts import Solid


def fan():
    """An open iron war fan. +X from the grip, its leaf in the picture plane."""
    model = Solid()
    pleats, rings = 24, []
    edge = [(4,.55),(8,.6),(18.6,.5),(20.8,.55),(21.4,.2)]
    for i in range(pleats+1):
        a = radians(-68+136*i/pleats)
        fold = .4 if i%2 else -.4
        rings.append([V((4.6+r*cos(a),fold+h*side,r*sin(a))) for side,run in ((1,edge),(-1,edge[::-1])) for r,h in run])
    tones = ('seam','crimson','wine','edgelit','edge','edgelit','wine','crimson','seam','seam')
    model.loft(rings,lambda i,j: 'steel' if i%4==0 and j in (0,1,7,8) else tones[j])
    model.profile(V(),Y,Z,[(-4,1.1,1.1),(-3.2,1.35,1.35),(4.6,1.1,1.1),(6.4,1.7,1.5),(7.4,.8,1)],['steel','grip','guard','steel'],n=12)
    return model
