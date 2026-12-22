"""The Husk's horned cowl, bandaged fists, rope belt, plate and torn cloak. Upright mm."""
from math import cos, sin, tau, pi, atan2, radians
from mathutils import Vector as V
from costume import X, Y, Z, smooth
from parts import Solid, radial
from wardrobe import ArmorCostume, SIDES, axes
from characters.hollow_parts import hollow_face, surface, torn_cloth

FIST = 7.2      # how far a fist reaches from the middle of its hand, mm


def husk_hood():
    """A deep cowl with a heavy brow and two short horns. The Shade has three splinters and the Flicker a beak."""
    hood = Solid()
    rings = []
    for j in range(25):
        a = 1.18+(tau-2.36)*j/24
        rings.append([V((w*sin(a),-d*cos(a)+back,z)) for z,w,d,back in (
            (-1.5,6.4,6.6,3),(-.2,8.6,9.6,2.8),(4,8.8,10,1.4),(9.5,8.6,10,.4),
            (13.6,7.9,9,.2),(16.8,5.6,6.4,.6),(18.2,2.4,2.8,1),(15.2,1,1,1))])
    hood.loft(rings,lambda i,j: ('shadow','cloth','mid','mid','lit','rim','ink','shadow')[j])
    # The brow: a plate across the mouth of the cowl that dips over the nose.
    band = []
    for i in range(17):
        a = -1.22+2.44*i/16
        dip = 1.7*max(0,1-abs(a)/.45)
        band.append([V(((w)*sin(a),-(w+lift+1.2)*cos(a),z-dip*k)) for w,lift,z,k in (
            (8.1,-.6,11.3,1),(8.3,.45,11.1,1),(8.4,.7,13.6,.5),(8.1,.4,15.2,0),(7.4,-.8,15,0))])
    hood.loft(band,lambda i,j: ('ink','mask_dark','lit','rim','shadow')[j])
    # Short thick horns, blunt at the root, that rise off the brow. Ridged, the far one a touch shorter.
    for side,tall,back in ((-1,1.,0),(1,.9,7.6)):
        path = [V((side*4.8,-7.0+back,14.4)),V((side*6.4,-9.2+back,16.6)),V((side*7.4,-9.9+back,19.6*tall+1)),
                V((side*7.4,-9.0+back,22.8*tall+1)),V((side*7.0,-7.2+back,25.2*tall+1))]
        path = smooth(path)
        hood.cord(path,[2.5,2.35,2.1,1.85,1.55,1.25,.95,.55,.1],
                  lambda i,j: 'mask_dark' if i%2 else 'mask' if j in (1,2,3,4) else 'mask_dark',n=12)
        u = (path[1]-path[0]).normalized()
        v = u.orthogonal().normalized()
        hood.profile(path[0],v,u.cross(v),[(-.6,3.0,3.0),(1.0,2.9,2.9),(1.7,2.4,2.4)],
                     ['lit','rim'],n=12)
    return hood


def husk_fist():
    """A great bandaged fist. +X out of the wrist, +Z the thumb side, +Y the back of the hand."""
    hand = Solid()
    hand.profile(V(),Y,Z,[(-3.4,3.1,3.3),(-2,4.4,4.7),(.4,4.9,5.4),(3,5.2,5.9),(6,5.0,5.8),(8.2,4.2,5.0),(9.2,2.9,3.8)],
                 ['bandage_dark','bandage','bandage','bandage_lit','bandage','bandage_dark'],bevel=.6)
    # Bands of binding, wound slantwise so they read as cloth round a fist and not as a glove.
    for x,lean,tone in ((-1.3,.55,'bandage_dark'),(1.7,-.5,'bandage_lit'),(4.8,.45,'bandage_dark')):
        hand.cord([V((x+lean*1.9*sin(a),5.25*cos(a)*(1.0 if x<5 else .97),6.0*sin(a)*(1.0 if x<5 else .97)))
                   for a in (tau*i/28 for i in range(28))],.7,tone,n=8,loop=True)
    # Four knuckle ridges across the striking face, and the thumb locked over them.
    for i in range(4):
        z = -3.9+i*2.6
        hand.cord([V((7.4,3.2,z)),V((9.5,1.4,z)),V((9.6,-1.2,z)),V((8.0,-3.4,z))],[1.05,1.5,1.5,1.05],
                  'bandage_lit' if i%2 else 'bandage',n=8)
    hand.cord([V((.4,-2.8,4.6)),V((3.6,-4.6,4.6)),V((6.4,-4.8,2.6))],[2.0,1.9,1.4],'bandage_lit',n=10)
    hand.vertices = [p*1.08 for p in hand.vertices]
    return hand


def husk_boot():
    """A broad armoured boot with a blunt iron toe."""
    shoe = Solid()
    shoe.profile(V(),X,Y,[(-5.4,4.4,8.6,3.3),(-5.1,4.7,8.8,3.3),(-4.2,4.6,8.7,3.3),(-3.9,4.4,8.3,3.3),
                          (-2.0,4.45,7.6,2.8),(0,4.3,5.6,1.2),(2,4.2,4.8,.3),(3.4,4.3,4.6,.1)],
                 ['ink','shadow','cloth','mid','cloth','mid','lit'],bevel=.66)
    shoe.profile(V((0,-7.2,-2.6)),X,Y,[(-1.7,4.7,5.0,0),(.6,4.5,4.7,-.2),(1.9,3.5,3.4,-.6)],['mask_dark','mask'],bevel=.6)
    shoe.cord([V((4.5*sin(a),-1-4.8*cos(a),1.0)) for a in (tau*i/24 for i in range(24))],.55,'rim',n=6,loop=True)
    return shoe


def on_deck(solid):
    """Nothing of it goes into the deck, however low it crouches."""
    solid.vertices = [p if p.z>.9 else V((p.x,p.y,.9+.02*p.z)) for p in solid.vertices]
    return solid


class HuskCostume(ArmorCostume):
    def articulated(self, name, parent, solid, line=.6):
        """A knee, a fist or a hem driven down onto the deck stops there."""
        return super().articulated(name,parent,on_deck(solid),line)

    def measure(self):
        sole, body, calves = super().measure()
        # The boots stand on their ink.
        sole -= .6*self.ink*.001
        # A fist is far bigger than the joint it hangs from, and it can be the first thing on the deck.
        for side in SIDES:
            hand = self.grip(side)
            along = (hand-self.position(side+'ForeArm')).normalized()
            body = min(body,min((hand+along*t).z-r for t,r in ((0,6.2),(4.4,FIST),(8,5.8)))*.001)
        # Lying down, the great plate reaches the boards before the shoulder under it does.
        body = min(body,(min(p.z for p in self.pauldron_solid('Right').vertices)-.6*self.ink)*.001)
        return sole, body, calves

    def plate(self, side):
        """Where the pauldron sits and which way its lames hang. They stay on top of a raised arm."""
        shoulder, elbow = self.position(side+'Arm'), self.position(side+'ForeArm')
        s = self.frame('Spine2')
        out = s@X*(-1 if side=='Right' else 1)
        down = ((elbow-shoulder).normalized()*.3-s@Z*.8+out*.25).normalized()
        return shoulder+out*5.2-down*5.6, down

    def step(self, frame, travel, cuffs, draw):
        hip = self.position('Hips')
        speed, spin = self.advance(hip+travel,self.frame('Hips')@X)
        self.cloak(frame,travel,speed,spin,draw)
        if not draw:
            return
        self.body_wrap()
        self.mantle()
        self.pauldron('Right')
        self.belt(frame,speed)
        self.tassets(frame)
        for side in SIDES:
            self.husk_leg(side,self.trousers_volume(side))
        self.arms(frame,speed)
        q = self.frame('Head')
        self.eyes.hide_render = frame>=self.clip.get('dies',1e9)
        self.eye_facing = (q@Y).x>-.28 and not self.eyes.hide_render
        self.eye = (self.position('Head')+q@(self.skull+surface(-1,.62,5.05,.6)))*.001

    # ---- trunk ----
    def body_wrap(self):
        hip,mid,chest,neck,head = (self.position(n) for n in ('Hips','Spine1','Spine2','Neck','Head'))
        q,r,s = (self.frame(n) for n in ('Hips','Spine1','Spine2'))
        # Centre, frame, half width, depth: a barrel of a chest over a thick waist.
        stations = [(hip-q@Z*4,q,8.8,7.4),(hip,q,9.6,8.0),(mid,r,9.4,8.4),(mid.lerp(chest,.5),r,10.8,9.4),
                    (chest,s,12.0,10.0),(chest.lerp(neck,.55),s,12.2,9.6),(neck,s,6.0,5.4)]
        ring = [tau*j/24 for j in range(24)]
        coat = Solid()
        coat.loft([[p+rot@V((w*sin(a),-d*cos(a),0)) for a in ring] for p,rot,w,d in stations],
                  lambda i,j: 'shadow' if i==0 else 'mid' if j<5 or j>19 else 'cloth')
        # Binding wound slantwise round the chest and belly.
        for a,(low,high,tone) in enumerate(((2,3,'bandage_dark'),(3,4,'bandage'),(4,5,'bandage_dark'))):
            (p,rp,w,d),(p2,rq,w2,d2) = stations[low],stations[high]
            coat.loft([[p.lerp(p2,h+.24*sin(t+a))+rp@V(((w+(w2-w)*h+rise)*sin(t),-(d+(d2-d)*h+rise)*cos(t),0))
                        for h,rise in ((.05,-.6),(.05,.55),(.55,.75),(.95,.55),(.95,-.6))] for t in ring],
                      lambda i,j: ('shadow',tone,'bandage_lit' if a==1 else tone,tone,'shadow')[j],loop=True)
        self.articulated('Wrap','Spine1',coat)
        collar = Solid()
        collar.cord([neck-s@Z*4,neck,neck.lerp(head,.5),head+self.frame('Head')@Z*1.5],[8,7.6,6.0,4.0],
                    lambda i,j: ('cloth','mid','shadow')[i],n=16)
        self.articulated('Cowl','Neck',collar)

    def mantle(self):
        """The hump: a ragged cowl of heavy cloth over both shoulders, higher behind than in front."""
        neck = self.position('Neck')
        s = self.frame('Spine2')
        cape = Solid()
        n = 40
        def ring(z,w,front,back,ragged=0):
            points = []
            for j in range(n):
                a = tau*j/n
                behind = max(0,-cos(a))
                d = front if cos(a)>0 else back
                tooth = ragged*(.5+.5*sin(j*2.7+.9))*(1 if j%2 else .25)
                points.append(neck+s@V((w*sin(a),-d*cos(a),z+behind*(2.6 if z>-5 else 1)-tooth)))
            return points
        cape.loft([ring(5.0,4.8,4.0,7.4),ring(4.0,9.4,6.6,14.6),ring(.4,14.0,9.0,17.6),ring(-4.0,16.0,10.2,16.6),
                   ring(-8.4,16.2,10.8,14.4,4.4),ring(-6.6,14.0,9.2,11.6,1.6)],
                  lambda i,j: ('lit','mid','mid','cloth','shadow')[i] if (j*5)%n>4 else ('rim','lit','mid','cloth','shadow')[i])
        self.articulated('Mantle','Spine2',cape)

    def pauldron(self, side):
        self.articulated(side+' pauldron',side+'Arm',self.pauldron_solid(side))

    def pauldron_solid(self, side):
        """One great plate on the shoulder it shows: a dome and two lames over the upper arm."""
        root, down = self.plate(side)
        u,v = axes(down,self.frame('Spine2')@Y)
        plate = Solid()
        # A dome of old lacquered iron with a pale rolled edge, and two lames that hang from it.
        plate.profile(root,u,v,[(-2.0,3.0,3.2),(0,7.2,7.6),(3.0,8.9,9.4),(6.0,9.2,9.7),(6.3,9.9,10.4),(7.6,9.4,9.9)],
                      ['iron_lit','iron','iron','iron_edge','iron_edge'])
        plate.profile(root,u,v,[(6.8,8.0,8.5),(9.4,9.0,9.5),(10.5,9.4,9.9),(11.4,8.6,9.0)],['iron','iron_edge','iron'])
        plate.profile(root,u,v,[(10.8,7.0,7.5),(13.4,8.0,8.4),(14.4,8.3,8.7),(15.2,7.4,7.9)],['iron','iron_edge','iron'])
        return plate

    # ---- trunk ----
    def body_wrap(self):
        hip,mid,chest,neck,head = (self.position(n) for n in ('Hips','Spine1','Spine2','Neck','Head'))
        q,r,s = (self.frame(n) for n in ('Hips','Spine1','Spine2'))
        # Centre, frame, half width, depth: a barrel of a chest over a thick waist.
        stations = [(hip-q@Z*4,q,8.8,7.4),(hip,q,9.6,8.0),(mid,r,9.4,8.4),(mid.lerp(chest,.5),r,10.8,9.4),
                    (chest,s,12.0,10.0),(chest.lerp(neck,.55),s,12.2,9.6),(neck,s,6.0,5.4)]
        ring = [tau*j/24 for j in range(24)]
        coat = Solid()
        coat.loft([[p+rot@V((w*sin(a),-d*cos(a),0)) for a in ring] for p,rot,w,d in stations],
                  lambda i,j: 'shadow' if i==0 else 'mid' if j<5 or j>19 else 'cloth')
        # Binding wound slantwise round the chest and belly.
        for a,(low,high,tone) in enumerate(((2,3,'bandage_dark'),(3,4,'bandage'),(4,5,'bandage_dark'))):
            (p,rp,w,d),(p2,rq,w2,d2) = stations[low],stations[high]
            coat.loft([[p.lerp(p2,h+.24*sin(t+a))+rp@V(((w+(w2-w)*h+rise)*sin(t),-(d+(d2-d)*h+rise)*cos(t),0))
                        for h,rise in ((.05,-.6),(.05,.55),(.55,.75),(.95,.55),(.95,-.6))] for t in ring],
                      lambda i,j: ('shadow',tone,'bandage_lit' if a==1 else tone,tone,'shadow')[j],loop=True)
        self.articulated('Wrap','Spine1',coat)
        collar = Solid()
        collar.cord([neck-s@Z*4,neck,neck.lerp(head,.5),head+self.frame('Head')@Z*1.5],[8,7.6,6.0,4.0],
                    lambda i,j: ('cloth','mid','shadow')[i],n=16)
        self.articulated('Cowl','Neck',collar)

    def mantle(self):
        """The hump: a ragged cowl of heavy cloth over both shoulders, higher behind than in front."""
        neck = self.position('Neck')
        s = self.frame('Spine2')
        cape = Solid()
        n = 40
        def ring(z,w,front,back,ragged=0):
            points = []
            for j in range(n):
                a = tau*j/n
                behind = max(0,-cos(a))
                d = front if cos(a)>0 else back
                tooth = ragged*(.5+.5*sin(j*2.7+.9))*(1 if j%2 else .25)
                points.append(neck+s@V((w*sin(a),-d*cos(a),z+behind*(2.6 if z>-5 else 1)-tooth)))
            return points
        cape.loft([ring(5.0,4.8,4.0,7.4),ring(4.0,9.4,6.6,14.6),ring(.4,14.0,9.0,17.6),ring(-4.0,16.0,10.2,16.6),
                   ring(-8.4,16.2,10.8,14.4,4.4),ring(-6.6,14.0,9.2,11.6,1.6)],
                  lambda i,j: ('lit','mid','mid','cloth','shadow')[i] if (j*5)%n>4 else ('rim','lit','mid','cloth','shadow')[i])
        self.articulated('Mantle','Spine2',cape)

    def pauldron(self, side):
        self.articulated(side+' pauldron',side+'Arm',self.pauldron_solid(side))

    def pauldron_solid(self, side):
        """One great plate on the shoulder it shows: a dome and two lames over the upper arm."""
        root, down = self.plate(side)
        u,v = axes(down,self.frame('Spine2')@Y)
        plate = Solid()
        # A dome of old lacquered iron with a pale rolled edge, and two lames that hang from it.
        plate.profile(root,u,v,[(-2.0,3.0,3.2),(0,7.2,7.6),(3.0,8.9,9.4),(6.0,9.2,9.7),(6.3,9.9,10.4),(7.6,9.4,9.9)],
                      ['iron_lit','iron','iron','iron_edge','iron_edge'])
        plate.profile(root,u,v,[(6.8,8.0,8.5),(9.4,9.0,9.5),(10.5,9.4,9.9),(11.4,8.6,9.0)],['iron','iron_edge','iron'])
        plate.profile(root,u,v,[(10.8,7.0,7.5),(13.4,8.0,8.4),(14.4,8.3,8.7),(15.2,7.4,7.9)],['iron','iron_edge','iron'])
        return plate

    def empty_hand(self, side, hand, along):
        super().empty_hand(side,hand,along)
        # A fist driven into the deck stops on it.
        ob = self.parts[side+' fist']
        world = self.rig.matrix_world@self.bone(side+'Hand').matrix
        base, turn = world.translation*1000, world.to_quaternion()
        for v in ob.data.vertices:
            p = base+turn@v.co
            if p.z<.9:
                v.co = turn.inverted()@(V((p.x,p.y,.9))-base)
        ob.data.update()

    # ---- belt and skirt ----
    def belt(self, frame, speed):
        """A thick twisted rope with its knot at the front and white paper hung from it."""
        hip, q = self.position('Hips'), self.frame('Hips')
        rope = Solid()
        count, turns, strands = 120, 11, 3
        def centre(a):
            return hip+q@(V((10.4*sin(a),-9.2*cos(a),.8-1.0*cos(a))))
        for k in range(strands):
            path = []
            for i in range(count):
                a = tau*i/count
                t = tau*(turns*i/count+k/strands)
                path.append(centre(a)+q@V((sin(a)*1.35*cos(t),-cos(a)*1.35*cos(t),1.6*sin(t))))
            rope.cord(path,1.55,lambda i,j: 'rope_lit' if j in (1,2) else 'rope_dark' if j==5 else 'rope',n=8,loop=True)
        knot = radial(radians(-38))
        root = centre(radians(-38))+q@knot*1.6
        for lean in (-.8,.8):
            axis = q@V((knot.x*.2+lean*.6,0,1)).normalized()
            across = (q@knot).cross(axis).normalized()
            rope.cord([root+(q@knot)*(1.4*cos(t)+.7)+across*(3.0*sin(t))+axis*(1.0*sin(2*t)) for t in (tau*i/20 for i in range(20))],
                      1.35,lambda i,j: 'rope_lit' if j in (1,2) else 'rope',n=8,loop=True)
        for tail,long in ((-1,11.),(1,8.5)):
            rope.cord([root+q@V((tail*1.0,-.5,0)),root+q@V((tail*2.0,-1.6,-3.5)),root+q@V((tail*2.3,-1.8,-long))],
                      [1.4,1.25,.9],lambda i,j: 'rope_lit' if j in (1,2) else 'rope',n=8)
        self.articulated('Rope','Hips',rope)
        paper = Solid()
        # Shide: folded white paper in a zigzag, hung clear of the plates.
        for index,deg in enumerate((-8,-64,30)):
            a = radians(deg)
            top = centre(a)+q@(radial(a)*3.6-Z*1.0)
            way = q@V((cos(a),sin(a),0))
            sway = sin(frame*.17+index*2.1)*.9+speed*1.2
            fold = [(0,0),(3.6,1.6),(1.6,5.0),(5.4,6.6),(3.6,10.4)]
            strip = []
            for off,drop in fold:
                p = top+way*(off-2.4)-Z*drop+q@(radial(a)*(.5+drop*.16))+Y*(sway*drop/10)
                strip.append([p+way*w+q@radial(a)*d for w,d in ((-2.0,0),(2.0,0),(2.0,.7),(-2.0,.7))])
            paper.loft(strip,lambda i,j: ('paper','paper','paper_shade','paper_shade')[i])
        self.articulated('Shide','Hips',paper)

    def tassets(self, frame):
        """Four pointed plates that hang under the rope and ride up with the thigh below them."""
        hip, q = self.position('Hips'), self.frame('Hips')
        inv = q.inverted()
        thighs = [inv@(self.position(side+'Leg')-self.position(side+'UpLeg')).normalized() for side in SIDES]
        skirt = Solid()
        for index,(deg,long,wide) in enumerate(((-24,21,4.6),(-68,23,5.0),(-118,19,4.6),(26,19,4.4))):
            a = radians(deg)
            out = radial(a)
            swing = .12
            for thigh in thighs:
                flat = V((thigh.x,thigh.y,0))
                if flat.length>.05 and flat.normalized().dot(out)>.35:
                    swing = max(swing,min(1.3,atan2(flat.dot(out),max(.15,-thigh.z))*flat.normalized().dot(out)))
            down = out*sin(swing)-Z*cos(swing)
            across = V((cos(a),sin(a),0))
            normal = down.cross(across).normalized()
            if normal.dot(out)<0:
                normal = -normal
            top = hip+q@(V((10.0*sin(a),-8.8*cos(a),-.6)))
            plate = []
            for t,w in ((0,.82),(.2,1.0),(.62,1.0),(.78,.82),(1,.06)):
                p = top+q@(down*(long*t)+normal*(1.1+t*.6))
                plate.append([p+q@(across*(x*wide*w)+normal*d) for x,d in
                              ((-1,-.55),(-1,.4),(-.22,1.15),(.22,1.15),(1,.4),(1,-.55))])
            skirt.loft(plate,lambda i,j: ('cloth','rim','lit','mid','rim','shadow')[j] if i<2 else ('shadow','glow','mid','cloth','rim','shadow')[j])
        self.articulated('Tassets','Hips',skirt)

    # ---- limbs ----
    def husk_leg(self, side, leg):
        knee,ankle = self.position(side+'Leg'),self.position(side+'Foot')
        spec = self.who['limbs']
        self.articulated(side+' hakama',side+'UpLeg',leg)
        shin = Solid()
        u,v = axes(ankle-knee,self.frame(side+'Leg')@X)
        size,length = spec['shin'],(ankle-knee).length
        shin.profile(knee,u,v,[(length*t,size*w,size*w*1.1) for t,w in
                     ((-.04,.7),(.06,1.04),(.12,1.12),(.2,1.0),(.45,.96),(.47,1.06),(.53,1.06),(.55,.92),(.9,1.0),(1.0,1.14),(1.08,.8))],
                     lambda i,j: ('shadow','rim','lit','cloth','shadow','lit','rim','cloth','mid','rim')[i],bevel=.55)
        self.articulated(side+' greave',side+'Leg',shin)

    def arms(self, frame, speed):
        spec = self.who['limbs']
        for side in SIDES:
            top,elbow = self.position(side+'Arm'),self.position(side+'ForeArm')
            hand = self.grip(side)
            upper = Solid()
            u,v = axes(elbow-top,self.frame(side+'Arm')@Y)
            width = spec['sleeve']
            upper.profile(top,u,v,[((elbow-top).length*t,r*width,r*width) for t,r in
                          ((-.3,.7),(-.08,1.02),(.3,1.14),(.62,.98),(.66,1.05),(.74,1.05),(.78,.92),(1,.86),(1.14,.62))],
                          ['mid','skin','skin','bandage_dark','bandage','bandage_dark','skin_dark','shadow'])
            self.articulated(side+' upper',side+'Arm',upper)
            fore = Solid()
            u,v = axes(hand-elbow,self.frame(side+'ForeArm')@Y)
            width = spec['forearm']
            long = (hand-elbow).length
            fore.profile(elbow,u,v,[(long*t,r*width,r*width) for t,r in
                         ((-.14,.62),(.04,.96),(.18,1.0),(.2,1.12),(.3,1.1),(.32,.98),(.5,1.06),(.52,1.2),(.63,1.18),(.65,1.04),(.82,1.14),(.95,1.1),(1.02,.8))],
                         lambda i,j: ('bandage_dark','bandage','bandage_dark','bandage_lit','shadow','bandage','shadow','bandage_lit','bandage_dark','bandage','bandage_dark','shadow')[i])
            self.articulated(side+' forearm',side+'ForeArm',fore)
            along = (hand-elbow).normalized()
            self.empty_hand(side,hand,along)
            self.ends(side,hand,along,frame,speed)

    def ends(self, side, hand, along, frame, speed):
        """Two torn ends of binding that trail from the wrist and hang."""
        cloth = Solid()
        for k,(long,off) in enumerate(((12.,2.2),(8.,-1.6))):
            root = hand-along*3+Z*(off*.4)
            phase = frame*.21+k*2.4+(1.7 if side=='Left' else 0)
            path = [root]
            for i in range(1,6):
                t = i/5
                p = root+Y*(long*t*(.35+.45*speed)+sin(phase-t*4)*1.1*t)-Z*(long*t*(.9-.4*speed))+X*(off*t)
                p.z = max(1.1+.5*k,p.z)
                path.append(p)
            piece = torn_cloth(path,V((.45,1,0)).normalized(),(2.1,1.5),(.96,.7,1,.82,.9),
                               ('bandage_dark','bandage','bandage','bandage_lit'))
            for p in piece.vertices:
                p.z = max(.7,p.z)
            start = len(cloth.vertices)
            cloth.vertices += piece.vertices
            cloth.faces += [tuple(start+i for i in f) for f in piece.faces]
            cloth.colors += piece.colors
        self.articulated(side+' ends',side+'ForeArm',cloth)

    def cloak(self, frame, travel, speed, spin, draw):
        """One heavy torn sheet off the back of the mantle. It barely flies: his weight is in it."""
        s = self.frame('Spine2')
        neck = self.position('Neck')
        back = s@Y
        root = neck+s@V((1,8.5,-4))
        pressure = max(0,min(1,(30-neck.z)/10))
        spread = min(1,.44+.56*max(0,root.z)/52)
        guide = [root+travel]
        for k in range(1,10):
            t = k/9
            wave = sin(frame*.19-4*t)
            way = V((.1*t,.34+.22*t+.42*speed+.15*spin+.1*wave,-1.18+.2*t+.24*speed+.06*wave))+back*(.34*(1-t))
            p = guide[-1]+way.normalized()*(64*spread/9)
            p.z = max(p.z,travel.z+3.5+2.5*t)
            guide.append(p)
        chain = self.solve('Cloak',guide,V((0,.12+.18*speed,-.22)),.3,.64,(),3.2)
        if not draw:
            return
        path = smooth([p-travel for p in chain])
        across = V((1,.5,.46))
        sheet = torn_cloth(path,across,(9.4,19.0),(.9,.96,.72,.86,.99,.66,.93,.8,1,.76,.9),('cloth','mid','shadow','deep'))
        under = torn_cloth([p+V((-3.4,-1.6,-1.4))*(i/len(path)) for i,p in enumerate(path)],across,(3.8,9.0),
                           (.58,.84,.5,.74,.62),('shadow','cloth','mid','rim'))
        for name,cloth in (('Cloak',sheet),('Under cloak',under)):
            for p in cloth.vertices:
                if p.z<4:
                    p.y += .5*(4-p.z)
                    loose = 1+9/(7-p.z)
                    pressed = .52+.87/(4.25-p.z)
                    p.z = loose+(pressed-loose)*pressure
                # The hem drags on the deck, never in it.
                p.z = max(.9,p.z)
            reach = max(p.y for p in cloth.vertices)-root.y
            gather = min(1,(72-root.y)/max(1,reach))
            for p in cloth.vertices:
                p.y = root.y+(p.y-root.y)*gather
            self.articulated(name,'Spine2',cloth)
