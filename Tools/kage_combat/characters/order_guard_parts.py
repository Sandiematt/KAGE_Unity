"""The watchman's iron hat, veil, lantern hook, divided coat and cut-point sabre."""
from math import cos, sin, tau
from mathutils import Vector as V
from costume import X, Y, Z
from parts import Solid
from wardrobe import ArmorCostume, axes


def iron_hat():
    hat = Solid()
    # Flat hammered brim with a turned edge, a low stepped crown and a single brass tally.
    hat.profile(V((0,-1,0)),X,Y,[(10,6,6),(9.1,16.9,17.6),(9.3,17.4,18.1),
                (10.2,17.4,18.1),(10.6,17,17.7),(11.5,9.6,10.2),(13.9,8.6,9.4),
                (14.6,8.2,9),(15,7,8)],['seam','guard','lacquer','bone','lit','lacquer','guard','lit'],n=32)
    hat.profile(V((-8.95,-2,12.5)),Y,Z,[(-.65,1.9,2),(.65,1.9,2)],['mark'],n=4)
    return hat


def veil():
    veil, eyes = Solid(), Solid()
    veil.profile(V(),X,Y,[(-2,4,4,1),(0,5,6,2),(3,6.9,8.2,1.8),(8,7.4,8.6,1.8),
                         (12,7.4,8,1)],['fold','seam','seam','seam'],n=28)
    for side in (-1,1):
        eyes.loft([[V((side*(7.4+d)*sin(a),-1.8-(8.6+d)*cos(a),z))
                    for z,d in ((lo,-.6),(lo,.55),(hi,.55),(hi,-.6))]
                   for a,lo,hi in ((.18,5.9,6.2),(.51,5.35,6.95),(.9,5.9,7.55),(1.21,7.9,8))],
                  ['white']*3)
        veil.cord([V((side*x,y,z)) for x,y,z in ((8.1,.7,10),(7.4,.8,5),(5.5,-1,.4),(3,-5,-2))],
                  [.65,.57,.55,.45],'guard')
    return veil,eyes


def sabre():
    blade = Solid()
    blade.loft([[V((x,y*w,z*w+rise)) for y,z in ((0,-1.25),(-.5,-.54),(-.5,.8),
                 (-.26,1),(.26,1),(.5,.8),(.5,-.54))]
                for x,w,rise in ((3.6,1,0),(27,1,0),(30,.82,.18),(32,.03,.89))],
               lambda i,j:('white','silver','guard','bone','guard','silver','white')[j])
    blade.profile(V(),Y,Z,[(-9,1.4,1.5),(-7.6,1.4,1.5),(-7.5,1,1),(2.6,1,1),
                  (2.6,2,3.9),(3.65,2,3.9),(3.65,1,1.25),(5.6,1,1.25)],
                  ['bone','guard','lacquer','guard','silvermid','guard','bone'],bevel=.6)
    return blade


class GuardCostume(ArmorCostume):
    def __init__(self,*args):
        super().__init__(*args)
        self.hat = iron_hat().translate(self.skull)

    def grip(self,side):
        hand = super().grip(side)
        if side=='Right':
            hand.x -= 6 if self.clip.get('point') else 2
        return hand

    def position(self,name):
        p = super().position(name)
        if name=='RightForeArm' and self.clip.get('point'):
            p.x -= 5
        return p

    def gorget(self):
        q = self.frame('Spine2')
        collar = Solid()
        collar.profile(self.position('Neck'),q@X,q@Y,[(-6,8,8),(-3.6,10,9),(-2,10.6,9.4),
                       (-.9,10.4,9.4),(.4,9.6,8.6),(1,6,6)],['fold','lit','bone','cloth','fold'])
        self.articulated('Standing collar','Neck',collar)

    def cuirass(self,spec):
        super().cuirass(spec)
        hip, q = self.position('Hips'), self.frame('Hips')
        belt = Solid()
        belt.profile(hip,q@X,q@Y,[(-2,9,8),(-1.6,9.7,8.5),(1.2,9.7,8.5),(2,9,8)],
                     ['guard','lacquer','bone'])
        # The open crook hangs outside the near seam. Fold it towards the belt on the floor.
        root = hip+q@V((-10.2,4.8,1))
        down = (q@(-Z)-Z).normalized()
        out = (q@Y+Y*.75).normalized()
        hook = [root+out*y+down*z for y,z in ((0,0),(1,4),(2,9),(3,11),(5.6,11.5),(7,10),(6.5,8))]
        for p in hook:
            p.z = max(1.3,p.z)
        belt.cord(hook,[1.2,.85,.75,.8,.75,.68,.24],'bone')
        self.articulated('Belt and hook','Hips',belt)

    def leg(self,side,leg):
        super().leg(side,leg)
        # Each skirt follows the thigh down to its knee. The longer rear points trail the calf.
        out = self.frame('Hips')@X*(-1 if side=='Right' else 1)
        root = self.position('Hips')+out*3
        knee = self.position(side+'Leg')
        down = (knee-root).normalized()
        u,v = axes(down,out)
        coat = Solid()
        rings = []
        for t,r in ((0,5.9),(.26,6.7),(.68,7.4),(.92,8.4),(.95,8.5),(1,8.8),(1,7.7)):
            ring = []
            for j in range(24):
                a = tau*j/24
                normal = u*cos(a)+v*sin(a)
                drop = t*(28+5*normal.y+3*cos(a))
                p = root+down*drop+normal*(r+t*.68*cos(6*a))+Y*3*t*t
                p.z = max(.85,p.z)
                ring.append(p)
            rings.append(ring)
        coat.loft(rings,lambda i,j:'fold' if i==5 else 'guard' if i==3 else
                  ('fold','cloth','cloth','lit')[j%4])
        self.articulated(side+' coat',side+'UpLeg',coat)

    def step(self,frame,travel,cuffs,draw):
        super().step(frame,travel,cuffs,draw)
        if not draw:
            return
        # The brim pushes the whole hat off his brow as it meets the deck.
        head,q = self.position('Head'),self.frame('Head')
        hat = Solid()
        hat.vertices = [head+q@p for p in self.hat.vertices]
        hat.faces,hat.colors = self.hat.faces,self.hat.colors
        lift = max(0,.7-min(p.z for p in hat.vertices))
        up = q@Z
        hat.translate(Z*lift+V((up.x,up.y,0))*(.45*lift))
        self.articulated('Iron hat','Head',hat)
        if frame<self.clip.get('wake',0):
            self.eyes.hide_render = True
            self.eye_facing = False
