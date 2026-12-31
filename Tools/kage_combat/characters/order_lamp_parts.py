"""The Lamp Caster: a deep cowl with a tail, a scorched mantle, a narrow habit, and an iron lamp that swings from the curl of a crook. Millimetres, upright: +X the
keeper's left, -Y ahead, +Z up.

The clips carry a `plan`, the tracks of kage_climb_parts.py, over the takes: hips, ankles and free fists in rig mm. Besides those tracks a plan may have

  pole   (forward, up, aim[, yaw]): the place of the haft's origin, how steeply its lamp's end points up from straight ahead, and how far it is turned round to the camera
         and on behind, degrees
  roll   degrees the haft is turned about itself: at 0 the curl hangs down from a level haft and forward from one that stands
  on     (right, left, share): where along the haft the two fists are, mm from its origin, and how much of the left one it has
  flare  the size of the flame, 1 at rest. Above 1.35 it comes out between the bars
  fling  0 to 1: how far the lamp is swung out along the haft instead of hanging
  blow   'foot' puts the contact on the iron shoe, else it is the lamp

A clip without one, a fall, has the crook from its `blade`; `rolls` and `burns` ([value an exposure]) then say how the curl lies and how high the flame is.
"""
from math import cos, pi, radians, sin, tau

from mathutils import Matrix, Quaternion, Vector as V

from characters.kage_climb_parts import Climber, track
from characters.order_guard_parts import veil  # noqa: F401, the face of the Order
from costume import X, Y, Z, smooth
from parts import Solid
from wardrobe import SIDES, ArmorCostume

DEEP = -14.             # how near the camera the haft is, mm
FOOT, HEAD = -52., 50.  # the ends of the straight haft, from its origin
CURL = [(HEAD,0),(57,.6),(62.6,-2.2),(65.6,-8),(65,-14.6),(61,-19.4),(55.2,-20.4),(50.8,-17.6),(50.6,-13.4)]
HOOK = V((54.6,0,-21.2))   # where the lamp hangs from
DROP = 18.5             # from there to the middle of the lamp
BELLY = 8.6             # its radius


def crook():
    """The haft along +X, an iron shoe at its foot, and the curl."""
    pole = Solid()
    pole.profile(V(),Y,Z,[(FOOT,.5,.5),(FOOT+2.4,1.7,1.7),(FOOT+7,2,2),(FOOT+8.4,2.3,2.3),(FOOT+9.4,1.3,1.3),(-20,1.35,1.35),(-18.6,1.9,1.9),(-17,1.9,1.9),(-16.8,1.3,1.3),
                 (24,1.3,1.3),(24.4,2,2),(26.6,2,2),(27,1.3,1.3),(HEAD-5,1.3,1.3),(HEAD-4.6,2.1,2.1),(HEAD-1.4,2.1,2.1),(HEAD,1.5,1.5)],
                 ['bone','guard','lit','bone','lacquer','lacquer','guard','lit','lacquer','lacquer','guard','lit','lacquer','lacquer','guard','lit'],n=12)
    path = []
    for i in range(len(CURL)-1):
        p, a, b, q = (V((CURL[max(0,min(len(CURL)-1,k))][0],0,CURL[max(0,min(len(CURL)-1,k))][1])) for k in (i-1,i,i+1,i+2))
        path += [a,(a+b)*.5625-(p+q)*.0625]
    path.append(V((CURL[-1][0],0,CURL[-1][1])))
    pole.cord(path,[1.75,1.75]+[1.75-1.2*max(0,i-8)/(len(path)-9) for i in range(2,len(path))],lambda i,j:'lit' if 2<=j<=4 else 'guard',n=10)
    return pole


def lamp():
    """The iron house of the flame, about the middle of it: a peaked roof, six bars, a pan and a spike under it."""
    house = Solid()
    house.profile(V(),X,Y,[(6.6,.7*BELLY,.7*BELLY),(6.2,BELLY*1.22,BELLY*1.22),(7.2,BELLY*1.26,BELLY*1.26),(8.2,BELLY*.98,BELLY*.98),(10.4,BELLY*.5,BELLY*.5),(12,2.1,2.1),(13,2.3,2.3),(13.8,.8,.8)],
                  ['dark','guard','bone','lacquer','lit','guard','lit'],n=12)
    house.ring(V((0,0,13.6)),Y,Z,1.7,.5,'guard')
    house.profile(V(),X,Y,[(-10.8,.3,.3),(-8.9,1.6,1.6),(-8.4,BELLY*.55,BELLY*.55),(-6.9,BELLY*1.02,BELLY*1.02),(-5.6,BELLY*1.06,BELLY*1.06),(-5.2,BELLY*.8,BELLY*.8)],
                  ['guard','lacquer','lit','guard','dark'],n=12)
    for k in range(6):
        a = tau*(k+.5)/6
        out = V((sin(a),cos(a),0))
        house.cord([out*(BELLY*.94)+Z*-6,out*(BELLY*1.12)+Z*.4,out*(BELLY*1.02)+Z*7],[.95,.95,.95],'guard',n=6)
    return house


def flame(size, lean, t):
    """It stands in the pan. lean is where its point is blown to, mm. The same topology at every size."""
    fire = Solid()
    wide, tall = 4.9*min(1.5,.55+.45*size), 11.6*size
    for share, tone in ((1.,'mark'),(.58,'hot')):
        rings = []
        for u,r in ((0,.34),(.08,.74),(.22,1),(.4,.93),(.58,.66),(.76,.36),(.9,.15),(1,.02)):
            lick = 1+.09*sin(t*1.7+u*7+share*3)
            c = Z*(-5.4+tall*u*(.7 if share<1 else 1))+lean*(u*u*size)+Y*(.8*size*sin(t*.9+u*5)*u)
            if share<1:
                c -= X*(wide*.46+.7)
            rings.append([c+(X*cos(tau*j/14)+Y*sin(tau*j/14))*(wide*r*share*lick) for j in range(14)])
        fire.loft(rings,[tone]*8)
    # tongues that lick out between the bars and round the roof when it flares, and lie inside the flame when it does not
    out = max(0.,min(1.5,size-1.3))
    for k,(side,low,high,near) in enumerate(((-1,-2.6,.62,-2),(1,-3.4,1.,-1),(-1,3,1.35,1),(1,2.4,.7,2))):
        beat = 1+.16*sin(t*1.3+k*2.2)
        root = Z*low+X*near
        belly = root+Y*side*(BELLY*1.04*min(1,out*1.7)+1.2*out*high)+Z*(2+3*out)+lean*(.3*size)
        neck = belly-Y*side*(2.4*out)+Z*(1+6*out*high*beat)+lean*(.35*size)
        tip = neck+Y*side*((1.6 if k%2 else -2)*out)+Z*(.4+6.4*out*high*beat)+lean*(.4*size)
        path = smooth([root,belly,neck,tip])
        fire.cord(path,[a+b*out for a,b in ((1,1.4),(1.2,1.9),(1.2,2.3),(1.1,2),(.8,1.4),(.4,.7),(.05,0))],'mark',n=10)
    return fire


def moved(solid, at, turn):
    found = Solid()
    found.vertices = [at+turn@p for p in solid.vertices]
    found.faces, found.colors = solid.faces, solid.colors
    return found


class LampCostume(ArmorCostume):
    fresh, swing, limb, flat_foot, reach, lead = (Climber.fresh,Climber.swing,Climber.limb,Climber.flat_foot,Climber.reach,Climber.hold)
    load = None

    def __init__(self, *args):
        super().__init__(*args)
        self.house = lamp()
        self.time, self.plan, self.fist = 0., {}, {}

    def palm(self, side):
        return super().grip(side)

    def field(self, name, default=0.):
        """A clip field on this drawing, eased between its exposures."""
        value = self.clip.get(name,default)
        if not isinstance(value,list):
            return value
        return track([(f,v) for f,v in sorted(dict(zip(self.clip['frames'],value)).items())],self.time)[0]

    def at(self, name, *default):
        keys = self.plan.get(name)
        return track(keys,self.time,self.plan.get('period')) if keys else list(default)

    # ---- the pose ---------------------------------------------------------
    def crouch(self, mm):
        """The hips go down over boots that stay."""
        feet = {side:(self.position(side+'Foot'),(self.rig.matrix_world @ self.bone(side+'Foot').matrix).to_quaternion()) for side in SIDES}
        self.rig.location.z -= mm/1000
        self.fresh()
        for side,(at,turn) in feet.items():
            names = [side+n for n in ('UpLeg','Leg','Foot')]
            self.limb(names,at,V((-.12 if side=='Right' else .12,-1,.35)))
            now = self.rig.matrix_world @ self.bone(names[2]).matrix
            self.swing(names[2],turn @ now.to_quaternion().inverted())

    @staticmethod
    def turn_of(aim, yaw, roll):
        return Matrix.Rotation(-pi/2-radians(yaw),3,'Z') @ Matrix.Rotation(-radians(aim),3,'Y') @ Matrix.Rotation(radians(roll),3,'X')

    def take(self):
        """Both fists on the haft, where the plan has it. What an arm can't reach the haft gives."""
        forward, up, aim, *yaw = self.at('pole')
        turn = self.turn_of(aim,yaw[0] if yaw else 0,self.at('roll',0)[0])
        along = turn@X
        right, left, share = self.at('on',4,-12,1)
        origin = V((self.position('Hips').x+DEEP,-forward,up))
        pole = V((0,-self.at('elbows',-.6,-1)[0],self.at('elbows',-.6,-1)[1]))
        self.reach('Right',origin+along*right,1,pole+X*-.45)
        self.fist = dict(Right=self.palm('Right'))
        off = self.fist['Right']-(origin+along*right)
        origin += off
        if share>0:
            self.reach('Left',origin+along*left,share,pole+X*.45)
        self.fist['Left'] = self.palm('Left')
        self.haft = origin, turn
        self.held_by_left = share>.5

    def grip(self, side):
        return self.fist[side] if side in self.fist else super().grip(side)

    def step(self, frame, travel, cuffs, draw):
        self.time, self.plan, self.fist, self.haft = frame, self.clip.get('plan') or {}, {}, None
        if self.clip.get('sink'):
            sink = self.clip['sink']
            self.crouch(sink if isinstance(sink,(int,float)) else track(sink,frame,self.plan.get('period'))[0])
        if self.plan:
            cuffs = self.lead(self.plan,frame,cuffs)
            if 'pole' in self.plan:
                self.take()
        if not self.haft:
            self.haft = self.flung()
        origin, turn = self.haft
        self.hangs(origin+travel,turn,travel)
        self.tail(travel,frame)
        self.sway(travel,frame)
        super().step(frame,travel,cuffs,draw)
        if not draw:
            return
        self.lamp_on(frame)
        self.cowl()
        self.mantle()
        self.habit()
        if frame<self.clip.get('wake',0):
            self.eyes.hide_render = True
            self.eye_facing = False

    def flung(self):
        """In a fall: in the near hand at the clip's angle, and never through the deck."""
        turn = self.turn_of(self.aim,self.weapon_yaw,self.field('rolls'))
        at = super().grip('Right')
        low = min((turn@V((x,0,z))).z for x,z in [(FOOT,0),*CURL])
        at.z = max(at.z,2.2-low)
        return at, turn

    # ---- the lamp ---------------------------------------------------------
    def hangs(self, origin, turn, travel):
        """It hangs from the curl and swings, is flung out along the haft, and lies on the deck where there is no room under the curl."""
        hook, along = origin+turn@HOOK, turn@X
        fling = self.at('fling',0)[0]
        down = (-Z*(1-fling)+along*fling)
        down = down.normalized() if down.length>.05 else -Z
        reach = [hook,hook+down*DROP]
        end = self.solve('Lamp',reach,V((0,0,-.5*(1-fling))),.22+.7*fling,.9)[1]
        self.hook = hook-travel
        way = (end-hook).normalized()
        centre = self.hook+way*DROP
        # on the floor it rests on its spike, or leans on the rims of its pan and its roof
        flat = V((way.x,way.y,0))
        if flat.length<.05:
            flat = V((along.x,along.y,0)) if V((along.x,along.y,0)).length>.05 else -Y
        flat = flat.normalized()
        if getattr(self,'falls',False) and self.hook.z<24:       # let go of, it comes to lie ahead of the crook's end and stays there
            ahead = V((along.x*.3,along.y,0)).normalized()
            flat = flat.lerp(ahead,min(1,(24-self.hook.z)/12))
            flat = flat.normalized() if flat.length>.05 else ahead
        for _ in range(6):
            c = max(-1.,min(1.,(self.hook.z-centre.z)/DROP))
            lean = (1-c*c)**.5
            least = .7+max(10.8*c,6.7*c+9.3*lean,-7.2*c+10.9*lean)
            if centre.z>=least-.05:
                break
            drop = max(-DROP,self.hook.z-least)
            centre = self.hook+flat*max(0.,DROP**2-drop**2)**.5-Z*drop
        self.lamp_at = centre
        self.lamp_up = (self.hook-centre).normalized()

    def lamp_on(self, frame):
        up = self.lamp_up
        side = (X-up*X.dot(up)).normalized()
        turn = Matrix((side,up.cross(side),up)).transposed()
        self.articulated('Lamp','Hips',moved(self.house,self.lamp_at,turn))
        chain = Solid()
        top = self.lamp_at+up*15
        chain.cord([self.hook+up*.6,self.hook.lerp(top,.5),top],[.8,.8,.8],'guard',n=6)
        self.articulated('Ring','Hips',chain)
        dead = frame>=self.clip.get('dies',1e9)
        size = .02 if dead else self.at('flare',self.field('burns',1.))[0]
        # the flame stands upright whatever its house does, and streams behind it
        drag = self.velocity*-.5
        lean = V((0,max(-7,min(7,drag.y)),0))+(Z-up)*2.4
        fire = flame(max(.02,size),V((0,lean.y,min(0,lean.z))),frame)
        low = (Z*1.6+up).normalized()
        side = (X-low*X.dot(low)).normalized()
        stand = Matrix((side,low.cross(side),low)).transposed()
        ob = self.articulated('Flame','Hips',moved(fire,self.lamp_at,stand))
        ob.hide_render = dead

    def arms(self):
        super().arms()
        held = self.held[0]
        origin, turn = self.haft
        held.world = Matrix.LocRotScale(origin*.001,turn.to_quaternion(),self.rig.matrix_world.to_scale())
        contact = V((FOOT,0,0)) if self.plan.get('blow')=='foot' else turn.inverted()@(self.lamp_at-origin)
        held.tip.location = contact/10

    def clear(self, held):
        """Which way the haft runs through the fists. The plan has already kept it off the deck."""
        return self.haft[1]@X

    def anchors(self):
        """scabbard: the lamp, whatever strikes. The effects take hold of it there."""
        return dict(handR=self.grip('Right')*.001,handL=self.grip('Left')*.001,scabbard=self.lamp_at*.001,loadBack=None,loadFront=None)

    # ---- what the keeper wears --------------------------------------------
    def tail(self, travel, frame):
        """The cowl's long end hangs down the back like a wet stocking."""
        lies = getattr(self,'falls',False)
        q, s = self.frame('Head'), self.frame('Spine2')
        s = s if lies else Quaternion().slerp(s,.3)      # it hangs, however far the keeper bends
        top = self.position('Head')+q@self.skull
        neck = self.position('Neck')
        root = top+q@V((0,10.5,9.5))
        guide = [root,root+q@V((0,5.4,-1.6)),root+q@V((0,8.6,-7.4)),*[root+s@V((0,y,z)) for y,z in ((8.6,-17),(7.8,-26.6),(6.4,-36),(5.6,-44.6))]]
        floor = 2.6 if lies else None
        body = (self.position('Hips')+travel,neck+travel,9.5)
        self.end = [p-travel for p in self.solve('Cowl tail',[p+travel for p in guide],V((0,.1+.35*min(1.4,self.velocity.length*.19),-.12)),.3,.66,(body,),floor,leash=9)]

    def sway(self, travel, frame):
        """How far the hem of the habit lags behind the hips."""
        hip = self.position('Hips')
        root = hip+travel
        path = self.solve('Hem',[root,root-Z*14,root-Z*28],V((0,.05*sin(frame*.21),0)),.2,.8,(),None,leash=7)
        self.lag = [p-travel-g for p,g in zip(path,(hip,hip-Z*14,hip-Z*28))]

    def cowl(self):
        """Deep, so that the face lies back in it, and drawn out behind into the tail."""
        q = self.frame('Head')
        top = self.position('Head')+q@self.skull
        n = 28
        rings = []
        # the mouth of it leans forward over the brow
        for back,up,w,h,lean in ((-1.6,7.2,8.9,10.2,.5),(-3.2,7.6,10.3,12,.52),(-2.4,8.,10.9,12.7,.44),(0,8.3,11.2,12.7,.3),(3.4,8.5,11,12.2,.16),(7,8.8,9.7,10.6,0.),(9.8,9,7.6,8.6,-.2)):
            ring = []
            for j in range(n):
                a = tau*j/n
                z = h*cos(a)
                if z<0:
                    z *= .92
                ring.append(top+q@V((w*sin(a)*(1-.12*max(0,cos(a))),back-lean*z,up+z)))
            rings.append(ring)
        # and on along the tail
        path = self.end[1:]
        radii = (5.7,4.6,3.9,3.4,2.9,2.1)
        side = (q@X).normalized()
        for i,p in enumerate(path):
            a, b = path[max(0,i-1)], path[min(len(path)-1,i+1)]
            axis = (b-a).normalized()
            u = (side-axis*side.dot(axis)).normalized()
            v = u.cross(axis)
            ring = []
            for j in range(n):
                a = tau*j/n
                ring.append(p+(u*sin(a)+v*cos(a))*radii[i])
            rings.append(ring)
        for ring in rings:
            for p in ring:
                p.z = max(.6,p.z)
        hood = Solid()
        hood.loft(rings,lambda i,j:'fold' if i==0 else 'cloth' if i<2 else ('fold' if j%7==3 else 'lit' if j in (24,25) else 'cloth') if i<7 else ('fold' if j%7==3 else 'cloth'))
        # a lead at the end of it keeps it down
        p, before = path[-1], path[-2]
        axis = (p-before).normalized()
        u = axis.orthogonal().normalized()
        v = axis.cross(u)
        hood.profile(p,u,v,[(-1.4,2.4,2.4),(-.6,3,3),(2.6,2.7,2.7),(4,1.2,1.2)],['guard','bone','guard'],n=12)
        for k in range(len(hood.vertices)-48,len(hood.vertices)):
            hood.vertices[k].z = max(.6,hood.vertices[k].z)
        self.articulated('Cowl','Head',hood)

    def mantle(self):
        """Over the shoulders to the elbows, burnt ragged at its lip. The arms lift it."""
        q, m = self.frame('Spine2'), self.frame('Spine1')
        neck, mid = self.position('Neck'), self.position('Spine1')
        n = 48
        arms = {}
        for side in SIDES:
            shoulder, elbow = self.position(side+'Arm'), self.position(side+'ForeArm')
            arms[side] = shoulder, elbow-shoulder
        rows = []
        for t,w,front,back,drop in ((0,7.2,7,7.6,-3.4),(.05,9.4,9,9.4,-2.6),(.22,13.2,10,11.4,1.6),(.5,15.8,11.6,13.6,9.4),(.82,17.6,12.6,15.8,18.4),(.94,18.2,13,16.6,21.6),(1,18.4,13.2,17,23.4)):
            turn = q.slerp(m,t*.7)
            if not getattr(self,'falls',False):
                turn = turn.slerp(Quaternion(),.55*t)       # its lip hangs, however far the keeper bends
            row = []
            for j in range(n):
                a = tau*j/n
                c, s = cos(a), sin(a)
                p = neck+turn@V((w*s,-(front if c>0 else back)*c,-drop))
                for side,sign in (('Right',-1),('Left',1)):
                    shoulder, way = arms[side]
                    share = max(0.,s*sign)**1.5*t
                    # where the arm goes the cloth on that side goes, a part of the way
                    hang = q@V((sign*4,0,-18))
                    p += (way-hang)*(share*.62)
                if t>.9:
                    p += -Z*(1.7*(1 if j%6 in (1,2) else 0)+2.1*(1 if j%11 in (4,5) else 0))*(1 if t==1 else .75)
                p.z = max(1.,p.z)
                row.append(p)
            rows.append(row)
        inner = [[p.lerp(neck,.09)-Z*.2 for p in row] for row in (rows[-1],rows[-3])]
        for row in inner:
            for p in row:
                p.z = max(.7,p.z)
        cape = Solid()
        cape.loft(rows+inner,lambda i,j:('guard','lacquer','cloth','fold' if j%8 in (3,4) else 'lit' if j%8==6 else 'cloth','fold' if j%8 in (3,4) else 'lit' if j%8==6 else 'cloth','char','dark','dark')[i])
        self.articulated('Mantle','Spine2',cape)

    def habit(self):
        """One narrow coat from the belt to the shins: round both legs at every height, with a lag at the hem."""
        hip, q = self.position('Hips'), self.frame('Hips')
        legs = {side:[self.position(side+n) for n in ('UpLeg','Leg','Foot')] for side in SIDES}
        n = 44
        shins = [(p[2]-p[1]).normalized() for p in legs.values()]
        thighs = [(p[1]-p[0]).normalized() for p in legs.values()]
        rows = []
        for t,r,open_ in ((-.16,8.2,0),(-.1,9,0),(-.07,9.5,0),(-.04,9.5,0),(0,9.4,0),(.25,9.6,.2),(.5,9.4,.5),(.75,9.2,.8),(1,9.2,1),(1.28,9.6,1),(1.5,10,1),(1.62,10.3,1),(1.68,10.4,1),(1.68,9.2,1),(1.4,8.6,1)):
            on = []
            for side in SIDES:
                a, b, c = legs[side]
                root = hip.lerp(a,.75)
                p = root.lerp(b,t) if t<=1 else b.lerp(c,t-1)
                if t<0:
                    p = hip-q@Z*(t*40)
                on.append(p)
            k = min(1.68,max(0,t))/1.68
            lag = self.lag[1]*min(1,k*2)+(self.lag[2]-self.lag[1])*max(0,k*2-1)
            fore = -Y if t>.1 else q@-Y
            # across the legs, so that it falls with them when the keeper falls
            down = (on[0]+on[1])*.5-hip if t>.1 else -(q@Z)
            down = down.normalized() if down.length>1 else -(q@Z)
            fore = (q@-Y-down*(q@-Y).dot(down)).normalized()
            wide = fore.cross(down).normalized()
            row = []
            for j in range(n):
                a = tau*j/n
                way = fore*cos(a)+wide*sin(a)
                best, other = sorted(on,key=lambda p:-p.dot(way))
                gap = (best-other).dot(way)
                edge = best.lerp(other,.5*max(0,1-gap/3.5))
                fold = 1+.05*open_*cos(11*a)
                p = edge+way*(r*fold*(1.12 if cos(a)<0 else 1))+lag
                if t>=1.6:
                    p += down*(1.5*(1 if j%7 in (2,3) else 0)+1.9*(1 if j%10==5 else 0))
                p.z = max(1.,p.z)
                row.append(p)
            rows.append(row)
        coat = Solid()
        tones = lambda i,j: ('lacquer','guard','bone','lacquer')[i] if i<4 else 'char' if i==11 else 'dark' if i>11 else ('fold' if j%8 in (2,3) else 'lit' if j%8==5 else 'cloth')
        coat.loft(rows,tones)
        self.articulated('Habit','Hips',coat)
        # the oil flask at the near hip
        flask = Solid()
        lean = self.lag[1]*.6
        c = hip+q@V((-11.4,3.4,-7.4))+lean
        flask.profile(c,q@X,q@Y,[(5.4,.9,.9),(4.6,1.5,1.5),(3.8,1.3,1.3),(3,2.5,2.5),(1.4,3.9,3.9),(-1,4.4,4.4),(-3.2,3.6,3.6),(-4.4,1.8,1.8)],['bone','guard','lit','guard','lit','guard','lacquer'],n=16)
        flask.cord([hip+q@V((-9.4,2.4,1)),c+q@V((-.6,0,5)),hip+q@V((-9,6,1))],.6,'bone',n=6)
        for p in flask.vertices:
            p.z = max(.6,p.z)
        self.articulated('Oil flask','Hips',flask)
