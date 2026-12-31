"""Rafters. Iron claws on hands and feet, a cape cut like a roof, and a body bent double under it.

Its clips carry a `plan`, the tracks of kage_climb_parts.py, over the takes: hips, ankles and fists in rig mm, forward of the pivot and up from the deck.
Besides those tracks a clip may have

  sink       mm the hips go down over boots that stay where the take has them, for a walk or a run in a crouch
  claws      (near, far) degrees the claws point, up from straight ahead, in tracks clawR and clawL of the plan
"""
from math import atan2, cos, degrees, pi, radians, sin, tau

from mathutils import Matrix, Quaternion, Vector as V

import parts
from characters.kage_climb_parts import Climber, track
from characters.order_guard_parts import veil
from costume import X, Y, Z
from parts import Solid, radial
from wardrobe import SIDES, ArmorCostume

NEAR, FAR = -15., 9.        # how near the camera each fist is, mm
COURSES = 4                 # of tiles


def cap():
    """A close iron skull. One ridge tile runs from a short beak over the brow to the nape: one, and in the middle, so it is no pair of ears."""
    helm = Solid()
    helm.profile(V(),X,Y,[(8.4,8.4,9.6,.6),(9.2,9,10.2,.6),(10.2,9,10.2,.6),(10.6,8.5,9.7,.6),(13.4,7.7,9,.4),(15.6,5.8,7,0),(16.8,3,4),(17.1,1,1)],
                 ['seam','bone','guard','lacquer','lit','cloth','lit'],n=28)
    ridge = []
    for y,z,w,h in ((-15.4,8.2,.4,.4),(-13.4,10,1.3,1.4),(-10.6,12.2,1.7,2),(-6.4,15.6,1.8,2.2),(-1,17.3,1.8,2.2),(4,16,1.8,2.2),(7.6,12.8,1.8,2.1),(9.4,9.4,1.6,1.8),(9.9,7.6,.8,.6)):
        out = V((0,y,z-8)).normalized()
        c = V((0,y,z))
        ridge.append([c-X*w-out*h*.6,c-X*w+out*h*.35,c-X*w*.5+out*h*.75,c+X*w*.5+out*h*.75,c+X*w+out*h*.35,c+X*w-out*h*.6])
    helm.loft(ridge,lambda i,j:('lacquer','guard','bone','guard','lacquer','seam')[j])
    return helm


def talons():
    """Three hooked irons over the knuckles. +X out of the fist, and they hook down."""
    hand = Solid()
    hand.profile(V(),Y,Z,[(.4,2,3.6),(1.2,2.7,4.7),(3.6,2.7,4.9),(4.4,2.1,4.3)],['dark','guard','lit'],bevel=.6)
    for z,rise,reach in ((3.3,3.4,17.6),(0,.9,19),(-3.3,-2.2,17.2)):
        path = [V((4+(reach-4)*t,0,z+rise*sin(t*pi*.62)-4.4*t*t*t)) for t in (0,.16,.34,.52,.7,.85,1)]
        rings = []
        for i,p in enumerate(path):
            a, b = path[max(0,i-1)], path[min(len(path)-1,i+1)]
            along = (b-a).normalized()
            up = V((-along.z,0,along.x))
            w = (1.25,1.45,1.5,1.35,1.1,.72,.06)[i]
            rings.append([p-up*w*1.15,p-Y*w*.62-up*w*.1,p-Y*w*.5+up*w*.8,p+up*w,p+Y*w*.5+up*w*.8,p+Y*w*.62-up*w*.1])
        hand.loft(rings,lambda i,j:('bone','silver','guard','guard','silver','bone')[j] if i>0 else 'lacquer')
    return hand


def split_boot():
    """A split boot with two iron toes that hook into a beam, and a spur."""
    shoe = parts.boot()
    for x,y in ((-2.1,0),(1.7,.6)):
        shoe.cord([V((x,-8.2+y,-2.7)),V((x*1.1,-11.4+y,-1.9)),V((x*1.15,-14+y,-3.1)),V((x*1.15,-15.4+y,-5.2))],[1.35,1.4,1,.1],
                  lambda i,j:'bone' if i==2 else 'guard',n=8)
    shoe.cord([V((0,4.2,-2.6)),V((0,6.6,-2.4)),V((0,8.2,-4.6))],[1.2,1,.1],'guard',n=8)
    shoe.profile(V((0,-1.6,-.6)),X,Y,[(-.7,4.2,5.6),(0,4.5,5.9),(.8,4.2,5.5)],['guard','bone'],n=16)
    return shoe


class StalkerCostume(ArmorCostume):
    fresh, swing, limb, flat_foot, reach, lead = (Climber.fresh,Climber.swing,Climber.limb,Climber.flat_foot,Climber.reach,Climber.hold)
    load = None

    def palm(self, side):
        return super().grip(side)

    # ---- the pose ---------------------------------------------------------
    def crouch(self, mm):
        """The hips go down over boots that stay."""
        feet = {}
        for side in SIDES:
            p = self.bone(side+'Foot')
            feet[side] = self.position(side+'Foot'),(self.rig.matrix_world @ p.matrix).to_quaternion()
        self.rig.location.z -= mm/1000
        self.fresh()
        for side,(at,turn) in feet.items():
            names = [side+n for n in ('UpLeg','Leg','Foot')]
            self.limb(names,at,V((-.1 if side=='Right' else .1,-1,.35)))
            now = self.rig.matrix_world @ self.bone(names[2]).matrix
            self.swing(names[2],turn @ now.to_quaternion().inverted())

    def hold(self, plan, t, cuffs):
        if self.clip.get('sink'):
            sink = self.clip['sink']
            self.crouch(sink if isinstance(sink,(int,float)) else track(sink,t,plan.get('period'))[0])
        cuffs = self.lead(plan,t,cuffs)
        for held,name in zip(self.held,('clawR','clawL')):
            if name in plan:
                held.aim = track(plan[name],t,plan.get('period'))[0]
        return cuffs

    def step(self, frame, travel, cuffs, draw):
        if self.clip.get('plan'):
            cuffs = self.hold(self.clip['plan'],frame,cuffs)
        super().step(frame,travel,cuffs,draw)
        if draw and frame<self.clip.get('wake',0):
            self.eyes.hide_render = True
            self.eye_facing = False

    def grip(self, side):
        p = super().grip(side)
        if not getattr(self,'falls',False):
            p.x = min(p.x,NEAR) if side=='Right' else max(p.x,FAR)
        return p

    def anchors(self):
        return dict(handR=self.grip('Right')*.001,handL=self.grip('Left')*.001)

    def arms(self):
        super().arms()
        for held in self.held:
            if held.at!='hand':
                held.world = None
                continue
            turn = Matrix.Rotation(-pi/2-radians(held.yaw),3,'Z') @ Matrix.Rotation(-radians(held.aim),3,'Y')
            held.world = Matrix.LocRotScale(self.grip(held.side)*.001,turn.to_quaternion(),self.rig.matrix_world.to_scale())

    # ---- what it wears ----------------------------------------------------
    def cloth(self, frame, travel, cuffs, wind, speed, spin, draw):
        """The cape's eave swings behind the back: one chain down the middle of it, and the tiles hang along that."""
        q, h = self.frame('Spine2'), self.frame('Hips')
        neck, mid, hip = (self.position(n) for n in ('Neck','Spine1','Hips'))
        # it lies over the shoulders and the back, and stands off the seat like an eave
        back = (q@Y+Y*.2).normalized()
        guide = [neck+q@V((0,1,1.6)),neck.lerp(mid,.42)+back*8.8,neck.lerp(mid,.95)+back*13,mid.lerp(hip,.62)+(back+h@Y).normalized()*17.4,
                 hip+(h@Y+Y*.5).normalized()*23.5-Z*.5]
        guide = [p+travel for p in guide]
        path = self.solve('Cape',guide,V((0,.12*wind+.4*speed+.25*spin,.05*speed)),.46,.58,(),3,leash=5)
        if draw:
            self.cape([p-travel for p in path])

    def cape(self, spine):
        q, h = self.frame('Spine2'), self.frame('Hips')
        roof = Solid()
        n = 40

        def ring(t, out, lobes=0.):
            """The cape's cross section at t along its middle line, `out` mm off it. Tiles scallop its lip."""
            i = min(len(spine)-2,int(t*(len(spine)-1)))
            f = t*(len(spine)-1)-i
            p = spine[i].lerp(spine[i+1],f)
            a, b = spine[max(0,i-1)], spine[min(len(spine)-1,i+2)]
            along = (b-a).normalized()
            turn = q.slerp(h,max(0,t-.25)*.9)
            side = turn@X
            side = (side-along*side.dot(along)).normalized()
            off = side.cross(along)
            if off.dot(turn@Y)<0:
                off = -off
            wide, deep = 7.5+8.2*min(1,t*2.1)**.6-1.4*max(0,t-.6), 6+4.5*min(1,t*2)
            pts = []
            for j in range(n):
                a = -1.72+3.44*j/(n-1)
                scallop = lobes*abs(sin((j/(n-1))*pi*6))
                pts.append(p+side*(sin(a)*(wide+out))+off*((cos(a)-1)*deep+cos(a)*out)+along*(scallop-1.1*(1-cos(a))))
            return pts
        for k in range(COURSES):
            top, low = k/COURSES, (k+1)/COURSES
            under = low+(.035 if k<COURSES-1 else 0)
            outer = [(top,.5,0),(top+.02,1.3,0),(low-.05,4,.6),(low-.012,5.3,1.6),(low,5.5,1.9),(under,3.6,1.6),(under,1.2,1.3),(top+.03,-.6,0)]
            rings = [ring(min(1,t),out,l) for t,out,l in outer]
            # one shell a course: its top, its lip and its lining are strips across the back
            tones = ('seam','tile','tilelit','bone','seam','dark','dark','dark')
            roof.loft([[r[j] for r in rings] for j in range(n)],
                      lambda i,j,t=tones: ('seam' if j==1 and i%7==6 else 'tile' if j==2 and i%7>3 else t[j]))
        # Lying on it, the tiles fold flat on the deck.
        for p in roof.vertices:
            p.z = max(.5,p.z)
        self.articulated('Tile cape','Spine2',roof)
        clasp = Solid()
        p = self.position('Neck').lerp(self.position('Spine2'),.3)+q@V((-10.6,-5,-1.6))
        out = (q@V((-.75,-.66,0))-X*.8).normalized()
        u = (Z-out*out.z).normalized()
        clasp.profile(p,out.cross(u),u,[(-1.2,2.7,2.7),(.4,2.9,2.9),(.9,2.5,2.5),(1.1,1.5,1.5),(1.5,1.3,1.3)] if out.cross(u).cross(u).dot(out)>0 else
                      [(1.2,2.7,2.7),(-.4,2.9,2.9),(-.9,2.5,2.5),(-1.1,1.5,1.5),(-1.5,1.3,1.3)],['guard','bone','mark','mark'],n=16)
        self.articulated('Eave tile','Spine2',clasp)

    def cuirass(self, spec):
        super().cuirass(spec)
        # A wound sash.
        hip, q = self.position('Hips'), self.frame('Hips')
        sash = Solid()
        sash.profile(hip,q@X,q@Y,[(-3.4,8.2,7.2),(-2.6,9,8),(-.4,9.1,8.1),(.2,8.7,7.7),(1,9.1,8.1),(3,8.8,7.8),(3.8,8,7)],['dark','bone','guard','dark','bone','dark'])
        self.articulated('Sash','Hips',sash)
