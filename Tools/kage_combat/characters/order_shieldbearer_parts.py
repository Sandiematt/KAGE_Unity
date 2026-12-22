"""The sentinel's crescent kabuto, yari and tate. Upright dimensions in mm."""
from math import sin, cos, radians
from mathutils import Vector as V
from costume import X, Y, Z
from parts import Solid, kabuto, radial
from wardrobe import ArmorCostume, SIDES
from characters.order_uniform import Patrol, order_mark


def moon_helm():
    helm = kabuto(horns=False)
    for side in (-1,1):
        order_mark(helm,V((side*9,-5,9)),Y*side,Z,2.1)
    # The crescent stands along the ridge, broadside in profile.
    helm.loft([[V((x,y,z+dz*w)) for x,dz in
                ((-1,0),(-.48,-1),(.48,-1),(1,0),(.48,1),(-.48,1))]
               for y,z,w in ((-18,28,.08),(-16.8,24,1.36),(-14,20.7,2),
                             (-10,18.8,2.1),(-6,18.5,2),(-2,19.6,1.8),
                             (1,22,1.5),(3,25,.9),(4,28,.06))],
              lambda i,j: ('silvermid','guard','silvermid','steel','porcelain','silver')[j])
    helm.profile(V((0,-9,16)),Y,Z,[(-2,2.2,2.2),(2,2.2,2.2)],['lacquer'])
    return helm


def yari():
    spear = Solid()
    spear.profile(V(),Y,Z,[(x,r,r) for x,r in
                  ((-33,.65),(-31,1.5),(-29,1.5),(-28.8,1.1),(37,1.1),(37.3,1.35),
                   (42,1.35),(42.2,1.6),(43,1.6),(43.2,1.18),(47,1.18))],
                  ['steel','silvermid','guard','lit','dark','crimson','guard','silver','guard','silvermid'],n=12)
    for x in (-25,-7,-5,5,7,33,35):
        spear.profile(V(),Y,Z,[(x,1.22,1.22),(x+.85,1.22,1.22)],['silvermid'],n=10)
    # Leaf blade, diamond ridge between two bright bevels.
    spear.loft([[V((x,w*y,w*z)) for y,z in
                 ((0,-2.76),(-.42,-1.7),(-.95,0),(-.42,1.7),(0,2.76),(.42,1.7),(.95,0),(.42,-1.7))]
                for x,w in ((46,.36),(49,1),(53,.91),(59,.49),(64,.015))],
               lambda i,j: ('white','silvermid','steel','white','white','steel','silvermid','white')[j])
    return spear


def tate():
    """Socket X is the shield normal. The contact marker sits on the barred boss."""
    shield = Solid()
    # A bent iron grip, bracketed to the back of the planks.
    shield.cord([V((x,0,z)) for x,z in ((6,-8),(1,-7),(0,-5),(0,5),(1,7),(6,8))],
                1.24,'guard')
    for z in (-8,8):
        shield.profile(Z*z,Y,Z,[(4,3,2.5),(6,3,2.5)],['lit'])
    # Crown, bevel, pointed foot and a rolled lip. Slight camber across the face.
    outline = ((0,-30),(7,-25),(12,-20),(14,-13),(15,5),(15,21),
               (12,24),(6,26),(0,27),(-6,26),(-12,24),(-15,21),(-15,5),
               (-14,-13),(-12,-20),(-7,-25))
    def panel(x,y,z):
        return V((x-.012*y*y,y,z))
    shield.loft([[panel(x,y*r,z*r) for y,z in outline]
                 for x,r in ((5.4,.96),(6,1),(8.5,1),(9,.97),(9,.91),(8.4,.88))],
                ['guard','silvermid','rim','steel','guard'])
    # Inset front planking and two crimson arcs under the cross straps.
    shield.loft([[panel(x,y*r,z*r) for y,z in outline]
                 for x,r in ((8.4,.9),(8.8,.9),(8.8,.55),(8.8,.1))],
                lambda i,j: 'lit' if j%4 else 'clothlit')
    for side in (-1,1):
        shield.cord([panel(9,side*y,z) for y,z in
                     ((0,-26),(6,-16),(9,-3),(10,10),(7,18),(0,24))],.78,'crimson')
    for z,w in ((-16,12.6),(17,14.9)):
        shield.loft([[panel(x,y*w,z+h) for x,h in ((5,-2),(10,-2),(10,1.4),(9.7,2),(5,2))]
                     for y in (-1,-.66,0,.66,1)],
                    lambda i,j: ('guard','lacquer','edge','guard','dark')[j])
        for y in (-8,0,8):
            shield.profile(panel(10,y,z),Y,Z,[(-.4,1,1),(.6,.87,.87),(.9,.46,.46)],['silvermid','silver'],n=8)
    order_mark(shield,V((10,0,0)),Y,Z,6.4)
    return shield


class SentinelCostume(Patrol, ArmorCostume):
    def grip(self, side):
        # Keep the shaft on the camera side of the rim throughout the stroke.
        p = super().grip(side)
        p.x = min(p.x,-17) if side=='Right' else max(p.x,5)
        if getattr(self,'clip',{}).get('head')=='free':
            # As the back meets the deck his shield arm folds across the chest.
            down = max(0,min(1,(34-self.position('Head').z)/18))
            if side=='Left':
                p.z += down*max(0,19-p.z)
                p.x += down*(-4-p.x)
            else:
                p.x -= down*max(0,p.x+24)
        return p

    def measure(self):
        sole,body,calves = super().measure()
        hands = min(self.grip(side).z for side in SIDES)
        return sole,min(body,(hands-4.25)*.001),calves

    def clear(self, held):
        # Pivot around the closed glove. The butt can ground before the point,
        # and the tate turns face up as its lower rim reaches the deck.
        height = self.grip(held.side).z
        for _ in range(100):
            a = radians(held.aim)
            s,c = sin(a),cos(a)
            low,slope = min((p.x*s+p.z*c,p.x*c-p.z*s) for p in held.solid.vertices)
            if height+low>=.6*self.ink:
                break
            held.aim += 1 if slope>=0 else -1
        a = radians(held.aim)
        return radial(-radians(held.yaw))*cos(a)+Z*sin(a)

    def step(self, frame, travel, cuffs, draw):
        if draw:
            for held in self.held:
                bone = self.bone(held.side+'Hand')
                parent = (self.rig.matrix_world @ bone.matrix).to_quaternion()
                offset = self.grip(held.side)-super().grip(held.side)
                held.rest = V((0,.215-bone.bone.length,.065))+parent.inverted() @ (offset*.1)
        super().step(frame,travel,cuffs,draw)
        if draw and frame<self.clip.get('wake',0):
            self.eyes.hide_render = True
            self.eye_facing = False
