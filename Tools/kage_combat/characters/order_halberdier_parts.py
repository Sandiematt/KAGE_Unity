"""The raked iron fin, splinted coat and poleaxe. 'lever' keys the rear grip over the take.
'ferrule' puts the contact marker on the short iron shoe for a reversed blow.
"""
from math import cos, pi, radians, sin, tau
from mathutils import Matrix, Vector as V
from characters.order_guard_parts import veil
from costume import X, Y, Z
from parts import Solid
from wardrobe import ArmorCostume, axes


def helm():
    iron = Solid()
    iron.profile(V(),X,Y,[(8.4,8.1,10.1,2),(9.3,8.7,11,2),(10,8.7,11,2),
                          (11,8.1,9.2,1),(14,7.1,8.6),(17,4.6,6),(18,1,2)],
                 ['lacquer','bone','guard','lacquer','lit','guard'])
    # One tall fin of iron along the middle of the crown, raked back like the end tile of a gate's ridge, on a low collar. Two upright teeth were read as an animal's ears, and a
    # row of points as Kage's own hair.
    for points in (((12,1,11.5),(15,1.5,11.2),(17,2,10.2)),
                   ((15,2,8.6),(21,3.4,8.2),(28,6.6,7.2),(35,11.4,5.6),(40,16.2,3.4),(43.5,21,.25))):
        iron.loft([[V((x,y+d*r,z)) for x,d in ((-1,-.8),(-1,1),(1,1),(1,-.8),(0,-1))]
                   for z,y,r in points],lambda i,j:'bone' if j>=3 else 'guard' if j==1 else 'lacquer')
    iron.profile(V((-8.2,0,12)),Y,Z,[(-1,2.1,2.6),(1,2.1,2.6)],['mark'],n=4)
    return iron


def halberd():
    pole = Solid()
    pole.profile(V(),Y,Z,[(-12,1.3,1.3),(-10,1.85,1.85),(-8,1.85,1.85),(-7.6,1.15,1.15),
                 (27,1.15,1.15),(29,1.22,1.22),(65,1.12,1.12),(67,1.45,1.45),
                 (74,1.45,1.45),(76,2,2),(86,2,2),(88,1.6,1.6)],
                 ['guard','bone','lit','lacquer','bone','lit','guard','lacquer','bone','guard','bone'],n=12)
    # Long central spike and a bearded axe with the cutting rim ground on both sides.
    pole.loft([[V((x,y*r,z*r)) for y,z in ((0,-1),(-.45,0),(0,1),(.45,0))]
               for x,r in ((86,1.5),(90,3.3),(103,.06))],lambda i,j:'silver' if j%2 else 'lit')
    for stations in (((-1,76,86),(-5,75,86),(-9,72,88),(-12,68,91),(-14,64,92)),
                     ((1,77,85),(5,76,83),(8,73,80),(10,68,76),(11,64,65))):
        pole.loft([[V((lo+(hi-lo)*t,d,z)) for t,d in
                    ((0,0),(.1,-.85),(.83,-.85),(1,0),(.83,.85),(.1,.85))]
                   for z,lo,hi in stations],
                  lambda i,j:'bone' if j in (2,3) or i==3 else 'lit' if j in (1,4) else 'guard')
    return pole


class PikeCostume(ArmorCostume):
    def __init__(self,*args):
        super().__init__(*args)
        self.crown = helm().translate(self.skull)
        self.marked = {}

    def measure(self):
        self.rear = None
        for shoe,origin in self.marked.items():
            shoe.location = origin
        self.marked.clear()
        return super().measure()

    def plant(self):
        # The two-link leg solve can fall a millimetre short at full extension.
        # Finish at the same two marks even as the source legs cross in depth.
        deck = min(self.position(side+'Foot').z for side in ('Right','Left'))
        for side in ('Right','Left'):
            bone = side+'Foot'
            boot = self.parts[side+' boot']
            self.marked[boot] = boot.location.copy()
            at = self.position(bone)
            mark = self.clip['stand']['back'] if at.y>0 else -self.clip['stand']['front']
            transform = self.rig.matrix_world @ self.bone(bone).matrix
            boot.location += transform.to_3x3().inverted() @ (V((0,mark-at.y,deck-at.z))*.001)

    def cuirass(self,spec):
        super().cuirass(spec)
        plate = Solid()
        q = self.frame('Spine2')
        top = self.position('Neck')+q@Y*8
        rear = (q@Y+Y*1.3).normalized()
        down = (q@(-Z)-Z+rear*.45).normalized()
        across = down.cross(rear).normalized()
        rings = []
        for drop,w,flare in ((-4,5,1),(0,8,1),(4,8,2),(31,7,7),(43,5,11),(45,5,12),(52,1,14)):
            ring = []
            for x,y in ((-1,0),(-.86,1.5),(0,3),(.86,1.5),(1,0),(0,-1)):
                p = top+down*drop+across*(x*w)+rear*(y+flare)
                p.z = max(.95,p.z)
                ring.append(p)
            rings.append(ring)
        plate.loft(rings,lambda i,j:'bone' if i in (1,4) else 'guard' if j in (0,3) else 'lacquer')
        self.articulated('Spine shield','Spine2',plate)

    def leg(self,side,leg):
        super().leg(side,leg)
        skirt = Solid()
        out = self.frame('Hips')@X*(-1 if side=='Right' else 1)
        root = self.position('Hips')+out*3
        down = (self.position(side+'Leg')-root).normalized()
        u,v = axes(down,out)
        rings = []
        for t,w in ((0,5.6),(.2,6.2),(.8,7.1),(.9,7.4),(.94,7.5),(1,7.6),(1,6.4)):
            ring = []
            for j in range(20):
                a = tau*j/20
                n = u*cos(a)+v*sin(a)
                p = root+down*t*(25+8*cos(a))+n*(w+.55*t*cos(5*a))
                p.z = max(.8,p.z)
                ring.append(p)
            rings.append(ring)
        skirt.loft(rings,lambda i,j:'guard' if i==3 else 'fold' if i==5 else ('cloth','fold','cloth','lit')[j%4])
        self.articulated(side+' skirt','Hips',skirt)

    def grip(self,side):
        return self.rear if side=='Right' else super().grip(side)

    def position(self,name):
        p = super().position(name)
        if name=='RightForeArm' and self.rear is not None and self.clip.get('lever'):
            # Keep the near elbow outside the breastplate on the two-handed cuts.
            p.x = min(p.x,-10)
            return p.lerp((super().position('RightArm')+self.rear)*.5-X*7-Z*5,.52)
        return p

    def arms(self):
        held = self.held[0]
        self.rear = super().grip('Right')
        if not self.falls:
            keys = self.clip.get('lever')
            if keys:
                a,b = next(((a,b) for a,b in zip(keys,keys[1:]) if self.time<=b[0]),keys[-2:])
                t = min(1,max(0,(self.time-a[0])/(b[0]-a[0])))
                x,z = (p+(q-p)*t for p,q in zip(a[1:],b[1:]))
                self.rear = V((-7,-x,z))
            else:
                hip = self.position('Hips')
                self.rear = self.rear.lerp(hip+V((-9,6,5)),.83)
        self.rear.z = max(self.rear.z,15)
        super().arms()
        rot = Matrix.Rotation(-pi/2-radians(held.yaw),3,'Z') @ Matrix.Rotation(-radians(held.aim),3,'Y')
        held.world = Matrix.LocRotScale(self.rear*.001,rot.to_quaternion(),self.rig.matrix_world.to_scale())
        held.tip.location.x = (-12 if self.clip.get('ferrule') else held.spec['tip'][0])/10

    def step(self,frame,travel,cuffs,draw):
        self.time = frame
        super().step(frame,travel,cuffs,draw)
        if not draw:
            return
        if self.clip.get('lever'):
            self.plant()
        head,q = self.position('Head'),self.frame('Head')
        cap = Solid()
        cap.vertices = [head+q@p for p in self.crown.vertices]
        cap.faces,cap.colors = self.crown.faces,self.crown.colors
        cap.translate(Z*max(0,.7-min(p.z for p in cap.vertices)))
        self.articulated('Raked fin','Head',cap)
        if frame<self.clip.get('wake',0):
            self.eyes.hide_render = True
            self.eye_facing = False
