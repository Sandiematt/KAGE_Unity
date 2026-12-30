"""Akari's head: a black face, calm as a paper cut, and one steep white blade of an eye a side. Her hair is in akari_hair.py.

Millimetres, upright: +X her left, -Y ahead, +Z up, the chin at 0. HEAD scales all of it: a small head makes her tall.

The face is traced from the owner's title card, where she looks past us in profile: the small figure on it gives where everything stands, the big portrait the fine
shape. Her head is bowed there, so the chin lies far behind the brow. The ink of her outline is on top of all this and is part of the traced shape.
"""
from math import cos, exp, hypot, radians, sin
import numpy as np
from mathutils import Vector as V
from characters.akari_hair import HEAD, Hair, hair
from characters.kuroe_parts import keyed
from characters.raikon_parts import ANGLES, Shape, panel

# How far each height of her face stands out ahead of the middle of her head: a small round chin, a slope with no lips on it, a small pointed nose set low, a short
# hollow bridge and the brow, which goes up under her bangs.
PROFILE = [(.24,3.45),(.30,3.66),(.43,3.88),(.57,4.00),(.80,4.11),(1.20,4.26),(1.59,4.46),(1.92,4.72),(2.23,4.96),(2.45,5.08),(2.69,5.20),(3.09,5.43),(3.35,5.64),(3.55,5.92),(3.70,6.24),(3.82,6.55),
           (3.95,6.37),(4.24,6.03),(4.68,5.69),(5.00,5.57),(5.26,5.54),(5.55,5.62),(5.82,5.75),(6.41,5.95),(7.0,6.20),(7.7,6.42),(8.6,6.62),(10.0,6.25),(11.6,4.7),(12.8,2.3)]
# The plane of her cheeks behind it, half her breadth, and how far back the head goes: under the ear the jaw runs down to the chin in one line.
CHEEK = [(.24,3.30,.45,3.12),(.30,3.42,.75,2.95),(.48,3.62,1.08,2.42),(.70,3.75,1.38,1.66),(.84,3.82,1.55,1.20),(1.25,4.00,1.95,.20),(2.0,4.42,2.52,-1.3),(3.1,4.88,3.22,-2.9),(4.0,5.12,3.86,-4.2),(5.2,5.30,4.30,-5.1),
         (6.5,5.62,4.36,-5.6),(7.7,5.95,4.35,-5.8),(9.9,5.8,4.35,-5.6),(11.6,4.4,3.6,-4.4),(12.8,2.2,1.8,-2.2)]
RIDGE = [(.24,.6),(1.25,.45),(2.2,.36),(3.1,.30),(3.5,.22),(3.85,.17),(4.6,.18),(5.3,.24),(6.4,.40),(7.1,.60),(7.9,.8),(12.9,.8)]     # how broad what stands out is, radians
ROUND = sorted({a+(b-a)*k/3 for a,b in zip(ANGLES,ANGLES[1:]) if b>a for k in range(4)})        # the seams of the shell, right round

# Her eye as it is seen from the side: (ahead, up) from its inner corner, low toward the nose, over the brow side to the outer one, high under the bangs, and back.
EYE = [(4.99,4.63),(4.82,5.13),(4.52,5.65),(4.08,6.14),(3.50,6.58),(2.62,6.97),(1.81,7.23),(1.19,7.48),(1.49,7.05),(1.91,6.55),(2.42,6.12),(3.05,5.73),(3.72,5.35),(4.38,4.98)]
EDGE, GLOW = .11, .36           # how far the thin pink edge and its dim glow reach past the white
MOUTH = [(-.36,1.90),(-.20,2.03),(0,1.98),(.20,2.03),(.36,1.90),(.20,1.80),(0,1.85),(-.20,1.80)]         # the glint on her lip, all there is of a mouth: (radians round, up)


def skin(a, z, lift=0):
    """A point of her face, a radians round from the nose and z mm over the chin."""
    front, w, back = keyed(CHEEK,z)
    middle, deep = (front+back)/2, (front-back)/2
    out = (keyed(PROFILE,z)[0]-front)*exp(-(a/keyed(RIDGE,z)[0])**2)
    return V(((w+lift)*sin(a), -(middle+(deep+lift)*cos(a)+out), z))*HEAD


def cheek(ahead, z, lift=0):
    """How far round her face the point is that stands so far ahead at this height, radians."""
    low, high = 0., 3.
    for _ in range(30):
        a = (low+high)/2
        low, high = (a,high) if -skin(a,z,lift).y/HEAD>ahead else (low,a)
    return low


def eye_point(side):
    """The middle of an eye."""
    ahead, up = [sum(v)/len(EYE) for v in zip(*EYE)]
    return skin(cheek(ahead,up)*side,up,.3)


def grown(shape, by):
    """A flat outline with a border round it. Its points stay points."""
    out, n = [], len(shape)
    for i,(x,z) in enumerate(shape):
        (x0,z0), (x1,z1) = shape[i-1], shape[(i+1)%n]
        a, b = ((z-z0)/hypot(x-x0,z-z0),(x0-x)/hypot(x-x0,z-z0)), ((z1-z)/hypot(x1-x,z1-z),(x-x1)/hypot(x1-x,z1-z))
        k = by/max(.8,1+a[0]*b[0]+a[1]*b[1])
        out.append((x+(a[0]+b[0])*k,z+(a[1]+b[1])*k))
    return out


def face():
    model = Shape()
    levels = np.unique(np.concatenate([np.linspace(a,b,max(2,round((b-a)/.16)+1)) for (a,_),(b,_) in zip(PROFILE,PROFILE[1:])]))
    model.loft([[skin(a,z) for a in ROUND] for z in levels],lambda i,j: 'face')
    eyes, flat, lips = Shape(), Shape(), Shape()
    panel(flat,grown(EYE,GLOW),'rose',[('lash',grown(EYE,EDGE)),('white',EYE)],cell=.34,lift=(-.12,.17))
    panel(lips,MOUTH,'sakuradeep',cell=.12,lift=(-.10,.10))
    def lay(part, at, turned=False):
        start = len(eyes.vertices)
        eyes.vertices += [at(p) for p in part.vertices]
        eyes.faces += [tuple(start+i for i in (reversed(f) if turned else f)) for f in part.faces]
        eyes.colors += part.colors
    lay(flat,lambda p: skin(-cheek(p.x,p.z,-p.y),p.z,-p.y))
    lay(flat,lambda p: skin(cheek(p.x,p.z,-p.y),p.z,-p.y),True)
    lay(lips,lambda p: skin(p.x,p.z,-p.y))
    return model, eyes


class Head(Hair):
    """Mixin of AkariCostume."""
    def head_build(self):
        model = hair()
        self.share(self.parts['Hair'],model.ink)
        # Her face is one flat tone. A very dim line runs inside its outline from the brow to the jaw: black on a pink sky, it still parts her profile from a dark one.
        mask = self.parts['Mask']
        next(n for n in self.materials[self.paint['face']].node_tree.nodes if n.type=='VALTORGB').color_ramp.elements[0].color = (1,1,1,1)
        hull = mask.modifiers['Ink contour']
        self.materials[self.paint['rose']].use_backface_culling = True
        hull.material_offset, hull.thickness = 1, -.22*self.ink        # 'rose' has the slot after 'face'
        at = [(v.co-self.skull)/HEAD for v in mask.data.vertices]
        self.share(mask,np.array([round(min(1,max(0,(1.2-p.y-1.6*max(0,p.z-2.7)*.45)/2.2))*min(1,max(0,(8.4-p.z)/.9)),1) for p in at]))
        for name in ('Mask','Hair'):
            mesh = self.parts[name].data
            mesh.polygons.foreach_set('use_smooth',[True]*len(mesh.polygons))
        self.parts['Hair'].data.set_sharp_from_angle(angle=radians(40))

    def head_step(self, frame, travel, speed, spin, draw):
        q = self.frame('Head')
        base = self.position('Head')+q@self.skull
        self.ponytail(frame,travel,speed,spin,draw,q,base)
        self.sidelocks(travel,speed,draw,q,base)
        self.tassel(frame,travel,speed,spin,draw,q,base)

    def head_draw(self, frame):
        pass
