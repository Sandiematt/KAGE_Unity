"""The Shade's three splinters, hood, coat, split cloak and sword. Upright mm."""
from math import cos, sin, tau, radians
from mathutils import Vector as V
from costume import X, Y, Z, smooth
from parts import Solid, radial
from wardrobe import ArmorCostume, SIDES, axes
from characters.hollow_parts import hollow_face, surface, torn_cloth


def hood():
    hood = Solid()
    # The hood extends to the nape behind two round hinge discs.
    rings = []
    for j in range(23):
        a = 1.12+(tau-2.24)*j/22
        rings.append([V((w*sin(a),-d*cos(a)+back,z)) for z,w,d,back in (
            (2,5,6,1),(1,7.3,9,2.4),(3,7.5,9,1),(9,7.5,8.8,0),
            (13,6.8,7,0),(16,4,4,-1),(16.6,1,1,-1),(14.3,.5,.5,-1))])
    hood.loft(rings,lambda i,j: ('shadow','deep','mid','mid','lit','rim','cloth','cloth')[j])
    for side in (-1,1):
        p = V((side*6.8,-1.65,6.7))
        hood.profile(p,Y,Z*side,[(-1,2.3,2.3),(1,2.3,2.3),(1.36,1.99,1.99),(1.5,1.64,1.64)],
                     ['ink','rim','lit'],n=16)
        hood.cord([p,V((side*7.3,-2.8,11)),V((side*5,-4,14.7)),V((side*1,-4,16.1))],
                  [.75,.69,.62,.54],'deep',n=6)
    # Three silk-bound blades of broken lacquer fan out along the sagittal ridge.
    for y,z,dy,dz in ((-5,13,-8,7),(-2,15,-2.6,10.6),(2.65,14.6,5.8,10)):
        root = V((0,y,z))
        along = V((0,dy,dz))
        edge = along.normalized().cross(X)
        hood.loft([[root+along*t+X*x*w+edge*b*w for x,b in
                    ((-1,-.78),(-.72,-1),(.72,-1),(1,-.78),(1,.74),(.75,1),(-.75,1),(-1,.74))]
                   for t,w in ((0,.85),(.26,1.05),(.31,1.12),(.94,1.3),(1,1.15))],
                  lambda i,j:'hot' if i==3 else 'shadow' if i==1 else
                  ('bright','deep','rim','mid','rim','ink','deep','lit')[j])
    return hood


def shade_blade():
    """Curved steel with a white cutting edge, violet spine and a wrapped grip."""
    blade = Solid()
    rings = []
    for i in range(33):
        t = i/32
        point = max(0,10*t-9)
        w = (1-.15*t)*(1-.965*point)
        rings.append([V((4.2+36.3*t,y*w,2.55*t*t+.7*point+z*w)) for y,z in
                      ((0,-1.1),(-.36,-.64),(-.49,.32),(-.38,.93),(.38,.93),(.49,.32),(.36,-.64))])
    blade.loft(rings,lambda i,j: ('white','steel','bright','deep','bright','steel','white')[j])
    blade.profile(V(),Y,Z,[(-13,1.32,1.32),(-11.5,1.32,1.32),(-11.3,1,1),
                           (2.65,1,1),(2.8,3,3.1),(3.34,3.2,3.35),(4.2,3,3.1),
                           (4.3,1.35,1.35),(6.25,1.21,1.21)],
                  ['steel_dark','deep','ink','shadow','rim','lit','deep','steel_dark'],n=12)
    for i in range(7):
        x = -11+i*2
        blade.profile(V(),Y,Z,[(x,1.1,1.1),(x+.7,1.1,1.1)],['mid'],n=10)
    return blade


class ShadeCostume(ArmorCostume):
    def measure(self):
        # The closed hand extends beyond the wrist joint when he falls on it.
        sole, body, calves = super().measure()
        hand = min(self.grip(side).z for side in SIDES)
        return sole, min(body,(hand-4.45)*.001), calves

    def clear(self, held):
        """The blade or its pommel can touch first as the wrist falls. Tip the low end up."""
        height = self.grip(held.side).z
        for _ in range(91):
            a = radians(held.aim)
            low, end = min((p.x*sin(a)+p.z*cos(a),p.x) for p in held.solid.vertices)
            if height+low>=.6*self.ink:
                break
            held.aim += 1 if end*cos(a)>=0 else -1
        a = radians(held.aim)
        return radial(-radians(held.yaw))*cos(a)+Z*sin(a)

    def step(self, frame, travel, cuffs, draw):
        hip = self.position('Hips')
        speed, spin = self.advance(hip+travel,self.frame('Hips')@X)
        self.cloak(frame,travel,speed,spin,draw)
        if not draw:
            return
        self.wrap_coat()
        for side in SIDES:
            self.leg(side,self.trousers_volume(side))
            self.skirt_half(side)
            if side+' palm' in self.parts:
                self.parts[side+' palm'].hide_render = not self.clip.get('shove')
        self.arms()
        q = self.frame('Head')
        self.eye_facing = (q@Y).x>-.28
        self.eye = (self.position('Head')+q@(self.skull+surface(-1,.62,5.05,.6)))*.001
        self.eyes.hide_render = frame>=self.clip.get('dies',1e9)

    def empty_hand(self, side, hand, along):
        if not self.clip.get('shove'):
            super().empty_hand(side,hand,along)
        else:
            # A two-palm shove. Curl the fingertips back toward the forearm.
            up = (Z+along*.28).normalized()
            forward = (-Y+up*up.y).normalized()
            wide = up.cross(forward)
            sign = 1 if side=='Right' else -1
            palm = Solid()
            palm.cord([hand-along*3,hand-along,hand],[1.8,2.1,2.4],'shadow')
            palm.profile(hand,wide,forward,[(-1.3,2.3,1.3),(1,2.8,1.55),(2.6,2.6,1.2)],
                         ['wrap','skin_dark'],bevel=.6)
            for i in range(4):
                p = hand+up*2.3+wide*((i-1.5)*1.36)
                tip = p+up*(3.3 if i in (0,3) else 4.3)-forward*.65
                palm.cord([p,p+up*1.7,tip],[.82,.75,.44],'skin',n=7)
            palm.cord([hand,hand+wide*(sign*2.7)+up,hand+wide*(sign*4)+up*2.4],
                      [1.1,.94,.53],'skin',n=8)
            self.articulated(side+' palm',side+'Hand',palm)
            for part in (' fist',' gauntlet'):
                if side+part in self.parts:
                    self.parts[side+part].hide_render = True

    def wrap_coat(self):
        hip,mid,chest,neck,head = (self.position(n) for n in ('Hips','Spine1','Spine2','Neck','Head'))
        q, r, s = (self.frame(n) for n in ('Hips','Spine1','Spine2'))
        stations = [(hip-q@Z*4,q,7.7,6.5),(hip,q,7.8,6.6),(mid,r,6.7,5.7),
                    (chest,s,8.6,6.8),(chest.lerp(neck,.57),s,9.1,6.8),(neck,s,5,4.3)]
        coat = Solid()
        coat.loft([[p+rot@V((w*sin(tau*j/24),-d*cos(tau*j/24),0)) for j in range(24)]
                   for p,rot,w,d in stations],lambda i,j:'mid' if j<5 or j>17 else 'cloth')
        # Two folded lapels crossing over the chest.
        for sign in (-1,1):
            line = [(neck,s,5,4.3,1.35),(chest.lerp(neck,.57),s,9.1,6.8,.65),
                    (chest,s,8.6,6.8,.29),(mid,r,6.7,5.7,-.26),(hip,q,7.8,6.6,-1.04)]
            coat.loft([[p+rot@V(((w+h)*sin(a*sign+u),-(d+h)*cos(a*sign+u),0))
                        for u,h in ((-.22,-.6),(-.22,.66),(-.14,.92),(.21,.8),(.21,-.6))]
                       for p,rot,w,d,a in line],lambda i,j: ('shadow','rim','lit','shadow','ink')[j])
        self.articulated('Wrap','Spine1',coat)
        collar = Solid()
        collar.cord([neck-s@Z*4,neck,neck.lerp(head,.52),head+self.frame('Head')@Z],
                    [6,6.9,5.2,3.4],lambda i,j: ('cloth','lit','shadow')[i],n=14)
        self.articulated('Cowl','Neck',collar)
        belt = Solid()
        belt.profile(hip,q@X,q@Y,[(z,w,w*.89) for z,w in
                     ((-2,8.2),(-1.6,8.65),(.4,8.75),(.95,8.8),(3.6,8.4),(3.95,7.8))],
                     ['deep','shadow','rim','lit','ink'])
        # The scabbard goes back under the elbow.
        root = hip+q@V((-8,-2,1.2))
        way = (q@Y+Y*.4-Z*.23).normalized()
        # Pivot in the belt loop when the tip meets the ground.
        root.z = max(3.5,root.z)
        if root.z+way.z*31<2:
            level = V((way.x,way.y,0))
            level = level.normalized() if level.length>.05 else Y
            z = (2-root.z)/31
            way = level*(1-z*z)**.5+Z*z
        u,v = axes(way,q@X)
        belt.profile(root,u,v,[(0,1.45,1.9),(2,1.45,1.9),(2.3,1.15,1.45),
                               (29,1,1.26),(30,.96,1.05),(31,.6,.32)],
                     lambda i,j: 'steel_dark' if i in (0,4) else 'rim' if j in (2,3) else 'cloth',n=12)
        self.articulated('Belt and saya','Hips',belt)
        if self.sheathed:
            hilt = Solid()
            hilt.profile(root,u,v,[(-16,1.2,1.2),(-14,1.2,1.2),(-13.9,1,1),(-2,1,1),
                                   (-1.9,3,3.1),(-.8,3.2,3.35),(0,3,3.1)],
                         ['steel_dark','deep','ink','shadow','rim','lit'],n=12)
            self.articulated('Sheathed hilt','Hips',hilt)
        if 'Sheathed hilt' in self.parts:
            self.parts['Sheathed hilt'].hide_render = not self.sheathed

    def skirt_half(self, side):
        """The coat opens over the thighs. Three hinged splints hang over the near slit."""
        hip, knee = self.position('Hips'),self.position(side+'Leg')
        sign = -1 if side=='Right' else 1
        q = self.frame('Hips')
        start = hip+q@V((sign*3,0,0))
        along = (knee-start).normalized()
        u,v = axes(along,q@X*sign)
        half = Solid()
        half.loft([[start+along*(h+drop*cos(tau*j/18))+
                    (u*cos(tau*j/18)+v*sin(tau*j/18))*w for j in range(18)]
                   for h,w,drop in ((-1,4.6,0),(5,6.3,0),(12,6.94,1.9),(14,7.1,2.6),(14,5.3,2.6))],
                  lambda i,j:'deep' if i==2 else 'shadow' if i==3 else 'mid' if j%6<4 else 'cloth')
        if side=='Right':
            base = start+u*5.8
            for i in (-1,0,1):
                p = base+v*(i*2.4)
                half.profile(p,u,v,[(h,r,w,-.1*i) for h,r,w in
                             ((0,.68,1.1),(3,1.2,1.1),(7,1.78,1.1),(7.7,1.85,1.1),
                              (13,2.1,1.1),(13.7,2.15,1.1),(19.2-i,2.27,1.1),(20-i,2.16,.92))],
                             lambda k,j:'ink' if k in (2,4) else 'rim' if j in (1,7) else 'lit',bevel=.8)
        self.articulated(side+' coat',side+'UpLeg',half)

    def cloak(self, frame, travel, speed, spin, draw):
        """Two hems catch the wind at different heights. Fold the train along the deck in a fall."""
        q = self.frame('Spine2')
        neck = self.position('Neck')
        back = q@Y
        for sign,length in ((-1,62),(1,69)):
            root = neck+q@V((sign*4,3,-1))
            # A low or leaning shoulder gathers the train into shorter folds.
            spread = min(1,.46+.54*max(0,root.z)/48)
            # The weight of a fallen shoulder presses the folds right to the deck.
            pressure = max(0,min(1,(29-neck.z)/10))
            guide = [root+travel]
            for k in range(1,11):
                t = k/10
                wave = sin(frame*.23-5*t+sign)
                dy = .55+.28*t+.54*speed+.19*spin+.14*wave
                dz = -1.12+.33*t+.31*speed+.09*wave+sign*.15
                way = V((sign*(.06+.12*t),dy,dz))+back*(.45*(1-t))
                p = guide[-1]+way.normalized()*(length*spread/10)
                p.z = max(p.z,travel.z+4+3*t)
                guide.append(p)
            chain = self.solve('Train '+str(sign),guide,V((0,.2+.24*speed,-.14)),.26,.7,(),4,7)
            if draw:
                path = smooth([p-travel for p in chain])
                across = V((1,sign*.78,sign*.92))
                cape = torn_cloth(path,across,(4.6,13.2),(.91,.74,.78,.69,1,.87,.91,.79,.96,.99))
                strip = torn_cloth([root,root+Y*8-Z*4,root+Y*16-Z*9,root+Y*24-Z*11],
                                   across,(3.8,3.1),(.96,.59,.83,.78,1))
                for name,cloth in (('Cape ',cape),('Tatter ',strip)):
                    # When his weight goes back, bunch the train progressively
                    # at the shoulder instead of pulling the tips straight out.
                    # Let low points fan out along the deck without collapsing the folded hem.
                    for p in cloth.vertices:
                        if p.z<4:
                            p.y += .56*(4-p.z)
                            loose = 1+9/(7-p.z)
                            pressed = .52+.87/(4.25-p.z)
                            p.z = loose+(pressed-loose)*pressure
                    reach = max(p.y for p in cloth.vertices)-root.y
                    gather = min(1,(75-root.y)/max(1,reach))
                    for p in cloth.vertices:
                        p.y = root.y+(p.y-root.y)*gather
                    self.articulated(name+str(sign),'Spine2',cloth)
