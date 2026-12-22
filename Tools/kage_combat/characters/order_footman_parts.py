"""The Footman's porcelain fox, folded ears, cutter and matching saya."""
from math import cos, sin, radians
from mathutils import Vector as V
from costume import X, Y, Z
from parts import Solid, radial
from wardrobe import ArmorCostume, SIDES, axes
from characters.order_uniform import Patrol, jingasa


def patrol_hat():
    hat = jingasa(13.8,7.6)
    # The two folded ear crests rake in opposite directions in profile.
    for side in (-1,1):
        hat.loft([[V((side*x+yoff,y+w*b,z)) for yoff,b in
                   ((-1,0),(-.55,-1),(.55,-1),(1,0),(.55,1),(-.55,1))]
                  for x,y,w,z in ((5,-1,4,12),(6,-1,3.6,16),(7,side*3,2,20),
                                  (7.6,side*5.2,.14,23.3))],
                 lambda i,j:'shade' if side>0 else ('lacquer','porcelain','mask','mask','shade','mask')[j])
    return hat


def fox():
    face,eyes = Solid(),Solid()
    # Hood beneath the hat and the tapering porcelain jaw over it.
    face.profile(V(),X,Y,[(-1,4.6,5.6,-1),(1,6.6,7,-1),(6,7.3,8.2,-.4),
                         (11,7.2,8.2),(14,5.5,6.5)],['fold','cloth','fold','lining'])
    face.profile(V(),X,Y,[(-.4,2.4,3.5,5.8),(.8,4.7,4.9,5),(4,6.8,5.9,4.2),
                         (7,7.2,6.6,3.85),(10.5,7.3,6.2,4),(12.4,5.8,5.7,3.6)],
                 ['shade','mask','mask','porcelain','shade'],n=24)
    # Draw the snout out beyond the jaw. A dark nose caps the upper facet.
    face.profile(V(),X,Z,[(7.3,4.1,3.7,-3.8),(10.4,3.1,2.2,-2.8),
                          (13.5,1.5,.96,-2.3),(14.2,1,.65,-2.48),(14.6,.4,.29,-2.52)],
                 ['mask','porcelain','lacquer','dark'],bevel=.48)
    for sign in (-1,1):
        def cheek(a,z,lift):
            return V((sign*(7.2+lift)*sin(a),-3.85-(6.6+lift)*cos(a),z))
        # Recessed black eye surround; only the narrow inner slit closes in death.
        for mesh,depth,tone,outline in (
                (face,.51,'seam',((.18,6.7,7.1),(.54,5.2,7.25),(.88,5.6,7.65),(1.26,8.7,8.85))),
                (eyes,.74,'white',((.34,6.67,6.82),(.6,5.94,6.96),(.83,6.21,7.32),(1.06,7.68,7.78)))):
            mesh.loft([[cheek(a,z,d) for z,d in ((lo,0),(lo,depth),(hi,depth),(hi,0))]
                       for a,lo,hi in outline],lambda i,j:tone)
        for z in (3.55,5.12):
            face.cord([cheek(a,z+dz,d) for a,dz,d in
                       ((.84,0,.04),(1.15,.32,.19),(1.36,1.15,.18),(1.49,2.1,0))],
                      [.08,.52,.43,.05],'crimson',n=6)
        face.cord([V((sign*x,y,z)) for x,y,z in ((7.4,1,10.2),(7.7,.9,5.3),(6,2,1),(3,6,1))],
                  [.35,.5,.5,.6],'crimson',n=8)
    return face,eyes


def cutter():
    """Straight fuller, honed lower edge, square tsuba and four raised grip wraps."""
    blade = Solid()
    blade.loft([[V((x,y*w,(x-4)*.03/.72+z*w)) for y,z in
                ((0,-.93),(-.34,-.56),(-.46,.02),(-.35,.29),(-.42,.87),
                 (.42,.87),(.35,.29),(.46,.02),(.34,-.56))]
                for x,w in ((4,1),(6,1),(33,1),(35,.95),(37,.025))],
               lambda i,j:('white','steel','guard','silver','silvermid','silver','guard','steel','white')[j])
    blade.profile(V(),Y,Z,[(-11.5,1.33,1.33),(-10.2,1.33,1.33),(-10,1,1),
                           (3,1,1),(3,2.42,2.62),(3.85,2.6,2.8),(4.1,2.42,2.62),
                           (4.1,1.12,1.18),(5.7,1.08,1.12)],
                  ['silvermid','guard','lacquer','guard','silvermid','silver','guard','silver'],bevel=.7)
    for x in (-9,-7,-5,-3):
        blade.profile(V(),Y,Z,[(x-1,1,1),(x,1.2,1.2),(x+1,1,1)],['guard','lit'],n=8)
    return blade


class FootmanCostume(Patrol, ArmorCostume):
    def position(self, name):
        p = super().position(name)
        if name=='RightForeArm' and self.clip.get('point'):
            p.x -= 4
        return p

    def grip(self, side):
        # The gloved wrist and its socket move together to clear the breastplate.
        hand = super().grip(side)
        return hand+X*self.weapon_shift if side=='Right' else hand

    def measure(self):
        sole,body,calves = super().measure()
        hands = min(self.grip(side).z for side in SIDES)
        return sole,min(body,(hands-4.3)*.001),calves

    def clear(self, held):
        # Both pommel and point may touch first. Rotate the low end up around the fist.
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
        self.weapon_shift = -6 if self.clip.get('point') else -2
        if self.clip.get('head')=='free':
            # As he rolls onto his back, let the sword arm fall beside the shoulder plate.
            down = max(0,min(1,(32-self.position('Head').z)/14))
            self.weapon_shift -= down*max(0,self.grip('Right').x+17)
        super().step(frame,travel,cuffs,draw)
        if not draw:
            return
        self.eye = (self.position('Head')+self.frame('Head')@(self.skull+V((-4.9,-9.6,6.65))))*.001
        if frame<self.clip.get('wake',0):
            self.eyes.hide_render = True
        if self.eyes.hide_render:
            self.eye_facing = False

        # A silver shoe on a plain lacquer saya. Pivot at the obi on the way down.
        q = self.frame('Hips')
        root = self.position('Hips')+q@V((-8.65,1,.5))
        root.z = max(root.z,2.5)
        along = (q@Y+Y*.48-Z*.37).normalized()
        if root.z+along.z*34<2:
            z = (2-root.z)/34
            level = V((along.x,along.y,0))
            along = (level.normalized() if level.length>.01 else Y)*(1-z*z)**.5+Z*z
        u,v = axes(along,q@X)
        case = Solid()
        case.profile(root,u,v,[(0,1.48,1.8),(1.7,1.48,1.8),(2,1.18,1.48),
                                (31,1.1,1.32),(31.5,1.17,1.42),(33.6,1.17,1.42),(34,.8,1)],
                     ['silvermid','guard','lacquer','silver','guard','silvermid'],bevel=.6)
        self.articulated('Cutter saya','Hips',case)
