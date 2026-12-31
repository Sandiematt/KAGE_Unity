"""Outer Gate. The open face of the bronze disc turns with the left wrist."""
from math import atan2, cos, sin, tau, pi, radians
from mathutils import Vector as V, Matrix
from costume import X, Y, Z
from parts import Solid
from wardrobe import ArmorCostume
from characters.order_guard_parts import veil
from characters.order_mute_parts import shortsword


def bowl():
    helm = Solid()
    helm.profile(V(),X,Y,[(8.6,9,11,1),(9.4,10,12,1),(10.4,10,12,1),(11,9,10),
                 (14.8,8,9),(17.4,6,7),(19,3,4),(19.3,1,1)],
                 ['seam','bone','guard','lacquer','cloth','lit','guard'],n=28)
    # Flared nape plates sweep down behind the ear.
    helm.profile(V(),X,Y,[(-.7,10,9,-8),(0,11,10,-8),(1,11,10,-8),(4,10,9,-6),
                 (5,10,9,-6),(9.8,9,8,-4)],['dark','guard','lacquer','lit','lacquer'])
    helm.profile(V((-9,-3,11)),Y,Z,[(-1,2.1,2.1),(.6,2.1,2.1)],['mark'],n=4)
    return helm


def mirror():
    plate = Solid()
    plate.cord([V((x,0,z)) for x,z in ((5,-7),(0,-5),(0,5),(5,7))],1.2,'guard')
    plate.profile(V(),Y,Z,[(4,14,14),(5,16,16),(7,16,16),(8,15,15),(8,13,13),
                  (7.4,12.5,12.5),(8,11,11),(8.7,7,7),(9,.2,.2)],
                  lambda i,j: ('bronze','dark','copper','bronze','copper','shade',
                     'bone' if 3<=j<=15 else 'silver','bone')[i],n=36)
    for j in range(8):
        a = tau*j/8
        plate.profile((Y*cos(a)+Z*sin(a))*14,Y,Z,[(7.8,.8,.8),(8.6,.73,.73)],['copper'],n=8)
    return plate


class MirrorCostume(ArmorCostume):
    def __init__(self,*args):
        super().__init__(*args)
        self.boots = {}
        self.hands = {}

    def measure(self):
        self.drawing = False
        self.hands.clear()
        for boot,origin in self.boots.items():
            boot.location = origin
        self.boots.clear()
        return super().measure()

    def plant(self):
        # The leg IK can run out of extension at the bottom of the crouch.
        deck = min(self.position(side+'Foot').z for side in ('Right','Left'))
        for side in ('Right','Left'):
            bone = side+'Foot'
            boot = self.parts[side+' boot']
            self.boots[boot] = boot.location.copy()
            at = super().position(bone)
            mark = self.clip['stand']['back'] if at.y>0 else -self.clip['stand']['front']
            world = self.rig.matrix_world @ self.bone(bone).matrix
            boot.location += world.to_3x3().inverted() @ (V((0,mark-at.y,deck-at.z))*.001)

    def grip(self,side):
        if side in self.hands:
            return self.hands[side]
        p = super().grip(side)
        if side=='Left':
            p.z = max(p.z,17)
        else:
            p.x = min(p.x,-16)
        return p

    def position(self,name):
        p = super().position(name)
        if name.endswith('Foot') and getattr(self,'drawing',False) and self.clip.get('wrists'):
            # End each greave at the planted boot, even through the airborne turn.
            p.y = self.clip['stand']['back'] if p.y>0 else -self.clip['stand']['front']
            p.z = min(super().position('LeftFoot').z,super().position('RightFoot').z)
        if name.endswith('ForeArm') and name[:-7] in self.hands:
            side = name[:-7]
            shoulder = super().position(side+'Arm')
            p = p.lerp((shoulder+self.hands[side])*.5+X*(-5 if side=='Right' else 5)-Z*6,.8)
        return p

    def anchors(self):
        return dict(handR=self.grip('Right')*.001,handL=self.grip('Left')*.001)

    def arms(self):
        keys = self.clip.get('wrists')
        if keys:
            a,b = next(((a,b) for a,b in zip(keys,keys[1:]) if self.time<=b[0]),keys[-2:])
            t = min(1,max(0,(self.time-a[0])/(b[0]-a[0])))
            x,z,u,v = (p+(q-p)*t for p,q in zip(a[1:],b[1:]))
            self.hands = dict(Right=V((-16,-x,z)),Left=V((7,-u,v)))
        super().arms()
        for held in self.held:
            rot = Matrix.Rotation(-pi/2-radians(held.yaw),3,'Z') @ Matrix.Rotation(-radians(held.aim),3,'Y')
            held.world = Matrix.LocRotScale(self.grip(held.side)*.001,rot.to_quaternion(),self.rig.matrix_world.to_scale())

    def cuirass(self,spec):
        super().cuirass(spec)
        hip = self.position('Hips')
        skirt = Solid()
        # During a fall the hem follows the trunk down onto the floor.
        up = (self.position('Spine2')-hip).normalized()
        turn = Matrix.Rotation(-max(0,min(pi/2, atan2(up.y,up.z))),3,'X')
        rings = []
        for d,w,r in ((0,8,8),(4,9,10),(16,12,19),(17,12,19),(19,13,21)):
            ring = []
            for j in range(24):
                a = tau*j/24
                p = hip+turn@V((w*cos(a),r*sin(a)+d*.24,-d*(1+.29*sin(a))))
                p.z = max(1,p.z)
                ring.append(p)
            rings.append(ring)
        skirt.loft(rings,lambda i,j:'bone' if i==2 else 'fold' if j%3==0 else 'lit' if j%3==1 else 'cloth')
        skirt.profile(hip,X,turn@Y,[(-3,9,10),(1,9,10),(2,9,10)],['lacquer','guard'])
        self.articulated('Riding coat','Hips',skirt)

    def step(self,frame,travel,cuffs,draw):
        self.drawing = draw
        self.time = frame
        super().step(frame,travel,cuffs,draw)
        if draw:
            if self.clip.get('wrists'):
                self.plant()
            if frame<self.clip.get('wake',0):
                self.eyes.hide_render = True
                self.eye_facing = False
