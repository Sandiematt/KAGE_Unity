"""Folded eboshi, wrapped mouth, split sleeves and narrow straight double edge."""
from math import pi, radians
from mathutils import Matrix, Vector as V
from characters.order_guard_parts import veil
from costume import X, Y, Z
from parts import Solid
from wardrobe import ArmorCostume, axes


def wrapped():
    face,eyes = veil()
    face.profile(V(),X,Y,[(-3.4,5.7,6.4,1),(-2,7.2,8.1,1.5),(-.6,7.3,8.6,1.6),
                 (.1,7.7,8.9,1.7),(1.6,7.7,9.1,1.7),(2.1,7.6,9,1.7),(4.2,7.8,9.4,1.6)],
                 ['guard','bone','guard','bone','silvermid','bone'])
    return face,eyes


def court_cap():
    cap = Solid()
    cap.profile(V(),X,Y,[(8.6,7.7,9.3,1.4),(9.3,8.4,10,1),(10.8,8.4,10,1),
                (11.3,8.2,9.7,1),(14,7.5,9.4),(20,6.2,8.7,-2.7),(24,5.7,8,-5),
                (26,4.9,7.6,-6.6),(26.6,4.3,7.1,-7)],
                lambda i,j: ('seam','guard','seam','cloth','lacquer','lacquer','lit','dark')[i]
                if i<4 or j!=4 else 'lit',bevel=.44)
    return cap


def shortsword():
    steel = Solid()
    steel.profile(V(),Y,Z,[(-8,1.4,1.55),(-6.7,1.4,1.55),(-6.4,1,1),(2.3,1,1),
                  (2.5,2,4.5),(3.6,2,4.5),(3.8,1,1.6),(5.4,1,1.6)],
                  ['bone','lit','lacquer','guard','lit','guard','bone'],bevel=.55)
    steel.loft([[V((x,y*w,z*w)) for y,z in ((0,-1.55),(-.54,0),(0,1.55),(.54,0))]
                for x,w in ((5,1),(30,.91),(36,.01))],
               lambda i,j:'bone' if j in (0,3) else 'guard')
    return steel


class VowCostume(ArmorCostume):
    def __init__(self,*args):
        super().__init__(*args)
        self.cap = court_cap().translate(self.skull)
        self.boots = {}
        self.hand = None

    def measure(self):
        self.hand = None
        for boot,origin in self.boots.items():
            boot.location = origin
        self.boots.clear()
        return super().measure()

    def plant(self):
        # Finish the two-link solve at the same marks, also when a shin reaches full extension.
        deck = min(self.position(side+'Foot').z for side in ('Right','Left'))
        for side in ('Right','Left'):
            bone = side+'Foot'
            boot = self.parts[side+' boot']
            self.boots[boot] = boot.location.copy()
            at = self.position(bone)
            mark = self.clip['stand']['back'] if at.y>0 else -self.clip['stand']['front']
            world = self.rig.matrix_world @ self.bone(bone).matrix
            boot.location += world.to_3x3().inverted() @ (V((0,mark-at.y,deck-at.z))*.001)

    def grip(self,side):
        return self.hand if self.hand is not None and side=='Right' else super().grip(side)

    def position(self,name):
        p = super().position(name)
        if name=='RightForeArm' and self.hand is not None:
            shoulder = super().position('RightArm')
            p = p.lerp((shoulder+self.hand)*.5-X*5-Z*5,.7)
        return p

    def anchors(self):
        return dict(elbowR=self.position('RightForeArm')*.001,handR=self.grip('Right')*.001)

    def arms(self):
        self.held[0].world = None
        keys = self.clip.get('wrist')
        if keys:
            a,b = next(((a,b) for a,b in zip(keys,keys[1:]) if self.time<=b[0]),keys[-2:])
            t = min(1,max(0,(self.time-a[0])/(b[0]-a[0])))
            x,z = (p+(q-p)*t for p,q in zip(a[1:],b[1:]))
            self.hand = V((-14,-x,z))
        super().arms()
        if keys:
            held = self.held[0]
            rot = Matrix.Rotation(-pi/2-radians(held.yaw),3,'Z') @ Matrix.Rotation(-radians(held.aim),3,'Y')
            held.world = Matrix.LocRotScale(self.hand*.001,rot.to_quaternion(),self.rig.matrix_world.to_scale())
        for side in ('Right','Left'):
            top,elbow = self.position(side+'Arm'),self.position(side+'ForeArm')
            sleeve = Solid()
            u,v = axes(elbow-top,self.frame(side+'Arm')@Y)
            sleeve.profile(top,u,v,[((elbow-top).length*t,r,r) for t,r in
                           ((-.34,3),(-.14,4.6),(.33,5.4),(.62,5.8),(.73,5.85),(.84,4),(.92,3.9))],
                           lambda i,j:'guard' if i==3 else 'lit' if j==3 else 'cloth' if j%2 else 'fold',bevel=.5)
            self.articulated(side+' folded sleeve',side+'Arm',sleeve)

    def cuirass(self,spec):
        super().cuirass(spec)
        hip,q = self.position('Hips'),self.frame('Hips')
        belt = Solid()
        belt.profile(hip,q@X,q@Y,[(-3,7.9,7.4),(-2,8,7.5),(2,8,7.5),(3,7.6,7.3)],
                     ['guard','dark','bone'])
        # Two long, narrow folds hang behind the calf. Keep the tip above the deck in a crouch.
        for sign in (-1,1):
            root = hip+q@V((sign*4,4,-2))
            rings = []
            for dz,w,back in ((0,4,2),(10,5,6),(29,4,14),(34,3.5,15),(35,3.2,15),(42,0.15,17)):
                ring = []
                for x,y in ((-1,0),(0,-1),(1,0),(0,1)):
                    p = root+V((sign*dz*.12+x*1.5,back*1.24+y*w,-dz*min(.85,root.z/51)))
                    p.z = max(.9,p.z)
                    ring.append(p)
                rings.append(ring)
            belt.loft(rings,lambda i,j:'bone' if i==3 else 'lit' if j==0 else 'lacquer')
        self.articulated('Split train','Hips',belt)

    def step(self,frame,travel,cuffs,draw):
        self.time = frame
        super().step(frame,travel,cuffs,draw)
        if not draw:
            return
        if self.clip.get('wrist'):
            self.plant()
        head,q = self.position('Head'),self.frame('Head')
        cap = Solid()
        cap.vertices = [head+q@p for p in self.cap.vertices]
        cap.faces,cap.colors = self.cap.faces,self.cap.colors
        cap.translate(Z*max(0,.7-min(p.z for p in cap.vertices)))
        self.articulated('Folded cap','Head',cap)
        if frame<self.clip.get('wake',0):
            self.eyes.hide_render = True
            self.eye_facing = False
