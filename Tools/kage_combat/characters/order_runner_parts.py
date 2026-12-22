"""The Runner's peaked veil, short steel and crossed scabbards. Dimensions in mm."""
from math import cos, sin, radians
from mathutils import Vector as V
from costume import X, Y, Z
from parts import Solid, radial
from wardrobe import ArmorCostume, SIDES, axes
from characters.order_uniform import Patrol, order_mark


def veil():
    hood, eyes = Solid(), Solid()
    # A dark hood around a strip of exposed skin. Pull the brow into a beak.
    hood.profile(V(),X,Y,[(-1,5,6,-1),(4,7,8,-1),(10,7.8,8.5,-1),
                           (14,6.6,7.2),(16,4.6,5),(16.7,1.4,2)],
                 ['fold','cloth','lit','cloth','clothlit'])
    hood.profile(V(),X,Y,[(3,4.5,4.1,5),(7,6.4,5.9,4.8),(11,6.1,5.9,4)],
                 ['skinshade','skin'])
    hood.profile(V(),X,Y,[(9,6.9,7,4.8),(9.6,7.3,9,5.3),(10.4,7.5,8.8,5),
                           (13.7,6.8,8.3,2.3),(16,4.6,5.7,.6),(16.8,1.8,2)],
                 ['dark','edge','cloth','lit','clothlit'])
    # Folded veil, higher at the cheek than at the bridge of the nose.
    hood.loft([[V((w*sin(a),-d*cos(a)-y,z-lift*cos(a))) for a in (j*.261799 for j in range(24))]
               for w,d,y,z,lift in ((5,5,2,-1,0),(6.4,6.7,3,1,1),(7,7.8,3.8,5,2),
                                    (7.3,7.6,4.3,6.7,2.6),(7.2,7.7,4.3,8,2.9),(6.4,7,4,8,3))],
              ['fold','cloth','lit','clothlit','fold'])
    for side in (-1,1):
        def cheek(a,z,r):
            return V((side*(6.4+r)*sin(a),-4.8-(5.9+r)*cos(a),z))
        for part,tone,depth,strip in (
                (hood,'seam',.48,((.12,6.1,7.7),(.48,6.2,8),(.86,7,8.8),(1.19,9,9.5))),
                (eyes,'white',.7,((.2,6.6,6.9),(.48,6.58,7.42),(.84,7.5,8.1),(1,8.4,8.5)))):
            part.loft([[cheek(a,z,r) for z,r in ((lo,0),(lo,depth),(hi,depth),(hi,0))]
                       for a,lo,hi in strip],lambda i,j:tone)
        order_mark(hood,V((side*7.9,-1,10.3)),Y*side,Z,1.82)
    return hood,eyes


def dagger():
    steel = Solid()
    steel.profile(V(),Y,Z,[(-5.6,1.1,1.2),(-4.6,1.45,1.5),(-4,1,1),(3,1,1),
                            (3,1.55,3.2),(3.9,1.6,3.4),(4.25,1.2,2.5),(5,1,1.6)],
                  ['silver','guard','crimson','dark','silvermid','silver','guard'],bevel=.55)
    steel.loft([[V((x,w*y,w*z)) for y,z in ((0,-1.56),(-.46,-.72),(-.7,.15),
                                             (-.31,1.24),(0,1.4),(.31,1.24),(.7,.15),(.46,-.72))]
                for x,w in ((4,1),(6,1.1),(17,.82),(20,.55),(24,.015))],
               lambda i,j:('white','steel','silvermid','silver','silver','silvermid','steel','white')[j])
    return steel


class RunnerCostume(Patrol, ArmorCostume):
    def position(self, name):
        p = super().position(name)
        # The patrol cuirass is wider than the underlying rig's shoulders.
        if name in ('RightArm','LeftArm','RightForeArm','LeftForeArm'):
            spread = 2.5 if 'Fore' in name else 4.8
            p += self.frame('Spine2')@X*(spread if name.startswith('Left') else -spread)
        return p

    def measure(self):
        sole,body,calves = super().measure()
        hands = min(self.grip(side).z for side in SIDES)
        return sole,min(body,(hands-4.2)*.001),calves

    def clear(self, held):
        # During the roll either end can touch first. Rotate about the closed fist.
        height = self.grip(held.side).z
        for _ in range(91):
            a = radians(held.aim)
            low,x = min((p.x*sin(a)+p.z*cos(a),p.x) for p in held.solid.vertices)
            if height+low>=.6*self.ink:
                break
            held.aim += 1 if x*cos(a)>=0 else -1
        a = radians(held.aim)
        return radial(-radians(held.yaw))*cos(a)+Z*sin(a)

    def step(self, frame, travel, cuffs, draw):
        super().step(frame,travel,cuffs,draw)
        if not draw:
            return
        head = self.frame('Head')
        base = self.position('Head')+head@self.skull
        self.eye = (base+head@V((-3.4,-10.5,7.1)))*.001
        # Close his eyes while his chin is tucked into the roll.
        start,end = self.clip.get('tuck',(0,-1))
        if frame<self.clip.get('wake',0) or start<=frame<=end:
            self.eyes.hide_render = True
        if self.eyes.hide_render:
            self.eye_facing = False

        hip,q = self.position('Hips'),self.frame('Hips')
        cases = Solid()
        for side in (-1,1):
            root = hip+q@V((side*1.6,8,side*8))
            root.z = max(2.3,root.z)
            along = (q@V((-.35,.82,-side)) + Y*.28).normalized()
            if root.z+along.z*21<2:
                z = (2-root.z)/21
                along = V((along.x,along.y,0)).normalized()*(1-z*z)**.5+Z*z
            u,v = axes(along,q@X)
            cases.profile(root,u,v,[(0,1.4,2),(1.5,1.4,2),(2,1.2,1.7),(17,1,1.5),
                                     (18,1.12,1.55),(20,.9,1.2),(21,.48,.64)],
                          ['silver','guard','lacquer','guard','silvermid','silver'],bevel=.6)
        self.articulated('Crossed sheaths','Hips',cases)

        # Short, folded ties. They flatten on the floor when he falls on his back.
        knot = base+head@V((0,6,9))
        for name,bone,start,length,drop,tone in (
                ('Top tie','Head',knot,24,3,'clothlit'),('Lower tie','Head',knot,19,10,'lit'),
                ('Belt tie','Hips',hip+q@V((-4,6,0)),25,12,'crimson')):
            tie = Solid()
            rings = []
            for t,w in ((0,1.3),(.24,2),(.53,1.8),(.8,1.65),(1,.08)):
                wave = sin(frame*.2-5*t)*t*2
                p = start+Y*(length*t)+Z*(wave-drop*t*t)
                p.z = max(w+.6,p.z)
                rings.append([p+X*x+Z*(w*z) for x,z in ((-.4,-1),(-.72,.35),(-.3,1),(.4,1),(.4,-1))])
            tie.loft(rings,lambda i,j: tone if j!=1 else 'rose' if bone=='Hips' else 'edge')
            self.articulated(name,bone,tie)
