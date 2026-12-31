"""Akari's head: a black face with a calm woman's profile, one plain white eye that glows, a brow and a closed mouth. Her hair is in akari_hair.py.

Millimetres, upright: +X her left, -Y ahead, +Z up, the chin at 0. HEAD scales all of it: a small head makes her tall.

The face is traced from the owner's painting (output/akari/sprite-study/Akari-Ink-Black.png), where she stands in profile and looks level. In her stance her head is bowed
by five and a half degrees, and that is taken out of every point here: standing, she looks as painted. The ink of her outline is on top of all this.
"""
from math import cos, exp, hypot, radians, sin
import numpy as np
from mathutils import Vector as V
from characters.akari_hair import HEAD, Hair, hair
from characters.kuroe_parts import keyed
from characters.raikon_parts import ANGLES, Shape, panel, stroke

# How far each height of her face stands out ahead of the middle of her head: chin, lips, a straight nose with its tip a little up, a soft bridge and the brow, which goes
# up under her fringe.
PROFILE = [(.16,4.30),(.24,4.72),(.34,5.00),(.50,5.18),(.80,5.21),(1.10,5.17),(1.40,5.18),(1.62,5.25),(1.80,5.38),(1.98,5.50),(2.12,5.50),(2.24,5.42),(2.33,5.38),(2.43,5.50),(2.56,5.66),(2.70,5.74),
           (2.86,5.73),(3.05,5.69),(3.24,5.70),(3.38,5.82),(3.52,6.02),(3.68,6.25),(3.85,6.43),(4.02,6.50),(4.18,6.44),(4.40,6.22),(4.70,5.95),(5.00,5.70),(5.40,5.36),(5.75,5.12),(6.10,5.02),(6.40,5.05),
           (6.80,5.17),(7.20,5.28),(7.60,5.28),(8.00,5.20),(8.60,5.00),(9.30,4.70),(10.0,4.36),(11.0,3.7),(12.0,2.9),(12.8,1.8)]
# The plane of her cheeks behind it, half her breadth, and how far back the head goes: the jaw runs from the chin up to the ear in one soft line.
CHEEK = [(.16,3.95,.35,3.75),(.34,4.35,.80,3.10),(.50,4.46,1.10,2.72),(.85,4.55,1.58,2.00),(1.25,4.60,1.98,1.10),(2.0,4.75,2.55,-.40),(3.1,4.92,3.20,-2.2),(4.0,4.95,3.75,-3.4),(5.2,4.75,4.15,-4.4),
         (6.5,4.62,4.25,-5.0),(7.7,4.72,4.25,-5.2),(9.9,4.05,4.15,-5.0),(11.6,2.9,3.4,-4.0),(12.8,1.4,1.7,-2.0)]
RIDGE = [(.16,.6),(.9,.55),(1.4,.46),(2.0,.40),(2.7,.36),(3.2,.27),(3.5,.22),(4.0,.18),(4.6,.16),(5.3,.17),(6.2,.22),(7.2,.45),(8.0,.7),(12.9,.8)]     # how broad what stands out is, radians
ROUND = sorted({a+(b-a)*k/3 for a,b in zip(ANGLES,ANGLES[1:]) if b>a for k in range(4)})        # the seams of the shell, right round

# Her eye as it is seen from the side: (ahead, up) from the corner by her nose along the upper lid to the outer corner, which rises, and back along the lower one. It is
# white and nothing else, and its glow lies round it in three steps.
EYE = [(4.50,5.66),(4.42,6.12),(4.16,6.56),(3.72,6.86),(3.16,7.02),(2.60,7.13),(2.06,7.36),(2.34,6.98),(2.72,6.54),(3.16,6.16),(3.62,5.88),(4.08,5.70)]
GLOW = (('glowdim',.52),('glow',.30),('glowlit',.13))        # how far each step of it reaches past the white
BROW = [(2.62,8.22),(3.14,8.42),(3.74,8.34),(4.32,8.06),(4.82,7.74),(5.02,7.54),(4.94,7.40),(4.56,7.60),(4.06,7.88),(3.54,8.14),(3.04,8.26)]
LIPS = [(4.02,2.74),(4.52,2.62),(5.10,2.62),(5.36,2.60),(5.52,2.46),(5.40,2.34),(5.44,2.20),(5.10,2.20),(4.72,2.34),(4.34,2.54)]
# The lower edge of her ear and the jaw under it, all of it that her hair leaves free.
EAR = ([(-2.05,4.15),(-1.80,3.80),(-1.45,3.40),(-1.10,3.12),(-.86,3.10),(-.60,3.18),(-.46,2.90),(-.30,2.50),(-.02,2.12),(.30,1.82)],[(-1.12,4.42),(-.86,4.18),(-.78,3.84),(-1.02,4.02),(-1.30,4.08)])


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
    eyes, flat = Shape(), Shape()
    panel(flat,grown(EYE,GLOW[0][1]),GLOW[0][0],[*((paint,grown(EYE,far)) for paint,far in GLOW[1:]),('white',EYE)],cell=.34,lift=(-.12,.17))
    panel(flat,BROW,'brow',cell=.3,lift=(-.10,.12))
    panel(flat,LIPS,'lips',cell=.3,lift=(-.10,.12))
    for path in EAR:
        stroke(flat,path,.055,'rose',lift=.02,thick=.08)
    def lay(part, at, turned=False):
        start = len(eyes.vertices)
        eyes.vertices += [at(p) for p in part.vertices]
        eyes.faces += [tuple(start+i for i in (reversed(f) if turned else f)) for f in part.faces]
        eyes.colors += part.colors
    lay(flat,lambda p: skin(-cheek(p.x,p.z,-p.y),p.z,-p.y))
    lay(flat,lambda p: skin(cheek(p.x,p.z,-p.y),p.z,-p.y),True)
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
