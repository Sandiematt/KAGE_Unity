"""Akari's body: a slim sumi bodice with a gold collar, one gold-edged pauldron with a blossom (on her near, right shoulder), sleeves to crimson-and-gold cuffs,
gloved hands, leggings, and heeled ankle boots with gold V's. Millimetres, upright: +X her left, -Y ahead, +Z up."""
from math import atan2, cos, exp, hypot, pi, radians, sin, tau
import numpy as np
from mathutils import Matrix, Vector as V
from costume import X, Y, Z, smooth
from parts import Solid, radial
from wardrobe import SIDES, axes
from characters.akari import FAN_PIVOT, FAN_RIM, FAN_SPREAD
from characters.akari_kit import blossom, outline
from characters.kuroe_parts import keyed
from characters.raikon_parts import Drape, Flat, RaikonCostume, Shape, panel, shine

HEEL = -9.7             # how far her soles are below the ankle: she stands 4.3 mm higher than in a flat boot


def boot():
    """A pointed ankle boot on a high slim heel. The origin is her ankle. Its shaft is drawn with the shin (Body.leg)."""
    shoe = Shape()
    # From heel to toe: how far ahead, half the breadth, the height of the instep there, and the underside of the foot, which falls steeply to the ball.
    form = [(-2.30,.50,-3.0,-4.5),(-2.12,1.05,-1.4,-4.8),(-1.5,1.45,.6,-5.0),(-.6,1.56,1.7,-5.15),(.4,1.54,1.3,-5.6),(1.4,1.48,-.1,-6.5),(2.3,1.50,-1.9,-7.6),(3.2,1.62,-3.8,-8.7),
            (4.2,1.68,-5.6,-9.4),(5.3,1.52,-6.9,-9.55),(6.4,1.10,-7.75,-9.5),(7.3,.58,-8.4,-9.4),(7.9,.16,-8.85,-9.25)]
    n = 16
    rings = []
    for ahead,half,top,low in form:
        side = low+min(.9,(top-low)*.35)
        rings.append([V((half*cos(a),-ahead,side+(top-side)*max(0,sin(a))**.8)) for a in (pi*i/n for i in range(n+1))]+[V((-half*.86,-ahead,low)),V((half*.86,-ahead,low))])
    shoe.loft(rings,lambda i,j: 'boot')
    # The sole under the ball of the foot, and the heel, which narrows to its tip.
    shoe.loft([[V((x*(half+.10),-ahead*1.005,z)) for x,z in ((-.9,HEEL),(-1,HEEL+.16),(-1,low+.10),(1,low+.10),(1,HEEL+.16),(.9,HEEL))] for ahead,half,_,low in form[8:]],lambda i,j: 'sole')
    shoe.profile(V((0,1.55,0)),X,Y,[(HEEL,.50,.48),(HEEL+.25,.54,.52),(-7.6,.56,.62,.10),(-6.0,.80,.95,.26),(-4.9,1.15,1.35,.55)],['sole','boot','boot','boot'],n=14)
    # The ankle inside the shaft.
    shoe.profile(V((0,.25,0)),X,Y,[(-1.6,1.45,1.85),(-.2,1.42,1.65),(.8,1.30,1.40),(1.2,.9,.9)],['boot','boot','boot'],n=18)
    def lights():
        shine(shoe,[V((-.85,-y,z)) for y,z in ((1.7,-.9),(2.7,-2.9),(3.7,-4.9),(4.8,-6.5))],.30,'bootlit',V((1,0,.4)))
    shoe.drawn(0,lights)
    return shoe


def pauldron():
    """The plate on her near shoulder, flat: x from her front to her back, z down the arm. A gold edge, a lit plane, and one blossom."""
    model = Shape()
    rim = [(-1.6,0),(0,.15),(1.6,0),(3.0,-1.5),(4.0,-3.4),(4.5,-5.7),(2.6,-6.35),(0,-6.6),(-2.6,-6.35),(-4.5,-5.7),(-4.0,-3.4),(-3.0,-1.5)]
    inner = [(-1.15,-.80),(0,-.68),(1.15,-.80),(2.25,-1.95),(3.05,-3.55),(3.42,-4.95),(2.2,-5.45),(0,-5.66),(-2.2,-5.45),(-3.42,-4.95),(-3.05,-3.55),(-2.25,-1.95)]
    panel(model,rim,'gold',[('sumi',inner)],cell=.7,lift=(-.35,.24),back=dict(gold='golddark',sumi='sumidark'))
    x, z, r = -.45, -3.45, 1.6
    model.drawn(0,lambda: panel(model,outline(x,z,r),'sakura',blossom(x,z,r,fine=False)[5:],cell=.6,lift=(.20,.40)))
    return Flat(model,9.0,6.6,-4.5)


# The light on her bodice, as the painting draws it: broad clean planes on black silk. x is degrees round from ahead over 10, positive to her left, z how far down
# from TOP to LOW of her trunk's sections, over -10.
TOP, LOW = 5.55, 1.9
CHEST = [(-9.6,-1.2),(-5.0,-.2),(5.0,-.2),(9.6,-1.2),(9.2,-3.6),(7.6,-5.0),(5.2,-6.6),(2.9,-6.95),(1.0,-6.1),(0,-5.2),(-1.0,-6.1),(-2.9,-6.95),(-5.2,-6.6),(-7.6,-5.0),(-9.2,-3.6)]
RIBS = [[(-6.4,-7.9),(-3.0,-8.5),(-2.0,-10),(-6.0,-10)],[(2.2,-8.5),(5.8,-7.7),(5.4,-10),(1.4,-10)]]
BLADES = [[(-7.4,-1.0),(-1.0,-.4),(-.55,-4.2),(-2.2,-6.6),(-6.4,-5.2)],[(1.0,-.4),(7.4,-1.0),(6.4,-5.2),(2.2,-6.6),(.55,-4.2)],[(-3.4,-7.6),(-.5,-6.4),(-.5,-10),(-2.6,-10)],[(.5,-6.4),(3.4,-7.6),(2.6,-10),(.5,-10)]]


def planes(shapes):
    model = Shape()
    model.drawn(0,lambda: [panel(model,shape,'silk',cell=.7,lift=(-.02,.05)) for shape in shapes])
    return Flat(model,22.,10.,-11.)


class Body:
    """Mixin of AkariCostume."""
    SLIM = .80          # her hand against Raikon's, whose code draws it

    def body_build(self):
        self.flats.update(pauldron=pauldron(), chest=planes([CHEST,*RIBS]), blades=planes(BLADES))

    # ---- trunk ----
    def sections(self):
        hips, low, mid, high = (self.frame(n) for n in ('Hips','Spine','Spine1','Spine2'))
        a, b, c, d, neck = (self.position(n) for n in ('Hips','Spine','Spine1','Spine2','Neck'))
        # Centre, frame, half width, front, back: a tied waist between narrow ribs and round hips. Section 1 to 2 is the obi's.
        return [(a+hips@V((0,0,-1.5)),hips,5.8,4.4,5.4), (a.lerp(b,.75),low,3.75,3.0,3.35), (c,mid,3.65,3.1,3.2),
                (d,high,4.8,4.4,3.7), (d.lerp(neck,.5),high,4.8,3.6,3.6), (d.lerp(neck,.84),high,3.5,2.6,3.0),
                (neck+high@V((0,0,.6)),high,2.05,1.9,2.2)]

    @staticmethod
    def bust(k, deg):
        a = abs((deg+180)%360-180)
        return 2.9*exp(-((k-2.95)/.50)**2)*exp(-((a-25)/27)**2)

    def trunk(self):
        n, body = 72, Shape()
        body.loft([[self.at(k,360*j/n,self.bust(k,360*j/n)) for j in range(n)] for k in (i*.1 for i in range(61))],lambda i,j: 'silkdark')
        self.articulated('Bodice','Spine1',body)
        for name,middle in (('chest',0),('blades',180)):
            grid = np.array([[tuple(self.at(TOP+(LOW-TOP)*j/24,middle+d,self.bust(TOP+(LOW-TOP)*j/24,middle+d))) for j in range(25)] for d in np.linspace(-110,110,45)])
            self.lay('Bodice '+name,'Spine1',self.flats[name].on(Drape(grid,1,1)),self.flats[name],contour=False)
        neck, chest = self.position('Neck'), self.frame('Spine2')
        q, head = self.frame('Head'), self.position('Head')
        top, nape = head+q@(self.skull+V((0,-.1,2.4))), head+q@(self.skull+V((0,.5,4.6)))
        line = smooth([neck-chest@Z*1.5,neck.lerp(top,.35)+chest@Y*.1,neck.lerp(top,.7),top,nape])
        throat = Shape()
        throat.cord(line,[2.0,1.85,1.75,1.68,1.66,1.66,1.75,2.0,2.2],lambda i,j: 'silkdark' if i<3 else 'face',n=18)
        # One thin gold line round her throat.
        at, on = line[3], (line[4]-line[2]).normalized()
        u, v = axes(on,chest@X)
        throat.drawn(.5,lambda: throat.cord([at+(u*cos(a)+v*sin(a))*1.80 for a in (tau*i/28 for i in range(28))],.30,'gold',n=8,loop=True))
        self.articulated('Throat','Neck',throat)

    # ---- arms ----
    def reach_arms(self, frame):
        """Shoulder, elbow, hand and the way a fan runs through it, for each arm."""
        out = {}
        chest = self.frame('Spine2')
        for held in self.held:
            side = held.side
            sign = -1 if side=='Right' else 1
            joint, bend, hand = self.position(side+'Arm'), self.position(side+'ForeArm'), self.grip(side)
            shoulder = joint-chest@V(((1.5 if side=='Right' else 2.5)*sign,0,.15 if side=='Right' else .9))
            upper, lower = (bend-joint).length, (hand-bend).length
            free = self.beside(side,hand,8.6,7.0)
            near = self.room(held,free)
            if not hasattr(held,'home'):
                held.home = held.rest.copy()
            unit = self.rig.matrix_world.to_scale().x
            turn = (self.rig.matrix_world@self.bone(side+'Hand').matrix).to_quaternion().inverted()
            held.rest = held.home+turn@((free-X*near-hand)/1000/unit)
            haft = self.aimed(held)@X if held.at=='hand' else None
            elbow = self.bent(shoulder,bend-chest@V((1.0*sign,0,0)),free,upper*1.02,lower*1.02)
            # Nobody sees the arm come toward us: only what covers what.
            out[side] = shoulder, elbow-X*(near*.55), free-X*near, haft
        return out

    def room(self, held, hand):
        """How far toward the camera a hand must come for it and its fan to pass in front of the skirt, mm. The picture is flat, so only what covers what changes.
        A hand on her far side stays behind her."""
        if not self.sheets:
            return 0
        cloth = np.concatenate([sheet.p.reshape(-1,3) for sheet in self.sheets.values()])
        line = [hand]
        if held.at=='hand':
            axes_ = self.aimed(held)
            wide = radians(8+(FAN_SPREAD/2-8)*min(1,max(0,self.at_frame('open' if held is self.held[0] else 'off_open',0. if held is self.held[0] else 1.,self.now))))
            line += [hand+axes_@V((FAN_PIVOT+r*cos(a*wide),0,r*sin(a*wide))) for r in (0,FAN_RIM*.5,FAN_RIM) for a in (-1,-.5,0,.5,1)]
        line = np.array([tuple(p) for p in line])
        side = min(1,max(0,(self.position('Hips').x+1.5-hand.x)/3))
        aside = np.sqrt(((line[:,None,1:]-cloth[None,:,1:])**2).sum(2))
        over = (line[:,0][:,None]-cloth[None,:,0]+4.2)*np.clip(2.6-aside/2,0,1)
        return min(22,max(0,over.max()))*side

    def arm(self, side):
        shoulder, elbow, hand, haft = self.arms_now[side]
        fore = hand-elbow
        up, low = (elbow-shoulder).normalized(), fore.normalized()
        sign = -1 if side=='Right' else 1
        q = self.frame('Spine2')
        sleeve = Shape()
        bend = up.lerp(low,.5).normalized()
        long = fore.length-2.7*self.SLIM
        path = [shoulder-q@X*sign*2.0+q@Z*.1,shoulder,shoulder.lerp(elbow,.3),shoulder.lerp(elbow,.65),elbow-up*1.3,elbow+bend*.1,elbow+low*1.4,elbow+low*long*.55,elbow+low*long]
        sleeve.cord(smooth(path),[1.5,1.95,2.05,1.98,1.86,1.74,1.64,1.56,1.52,1.50,1.52,1.56,1.52,1.36,1.22,1.08,1.0],'sumi',n=18)
        sleeve.marks.append((0,36,0))
        self.articulated(side+' sleeve',side+'Arm',sleeve)
        u, v = axes(fore,self.frame(side+'ForeArm')@Y)
        cuff, n = Shape(), 22
        stations = [(long-3.5,1.15),(long-3.45,1.78),(long-2.95,1.80),(long-2.9,1.62),(long-.85,1.50),(long-.8,1.70),(long-.3,1.68),(long-.25,1.0)]
        cuff.profile(elbow,u,v,[(h,w,w) for h,w in stations],lambda i,j: ('golddark','gold','gold','crimson','gold','gold','golddark')[i],n=n)
        self.articulated(side+' cuff',side+'ForeArm',cuff)
        self.slim = np.array(tuple(hand))
        plain, self.dye = self.dye, dict(red='glove',plate='glove',reddark='glove',rose='glovelit')
        RaikonCostume.hand(self,side,elbow,hand,haft,low)
        self.dye, self.slim = plain, None
        self.parts[side+' hand plate'].hide_render = True

    def finger(self, *args):
        return RaikonCostume.finger(self,*args)

    def plate(self):
        """The pauldron caps her near shoulder. A raised arm lifts its lower edge."""
        shoulder, elbow, _, _ = self.arms_now['Right']
        q = self.frame('Spine2')
        out, up, back = q@-X, q@Z, q@Y
        arm = q.inverted()@(elbow-shoulder).normalized()
        lift = radians(min(1,max(0,(arm.z+.80)/1.2))*62)        # how far its lower edge goes up with the arm
        # Its line from the neck over the shoulder and down the arm: (out, up) from the joint.
        path = [(-2.7,3.9),(-1.1,3.95),(.6,3.5),(2.0,2.55),(2.95,1.25),(3.45,-.15),(3.85,-1.6),(4.35,-3.05)]
        across, down = 9, len(path)
        grid = np.empty((across,down,3))
        for j,(o,h) in enumerate(path):
            t = j/(down-1)
            turn = lift*t*t*(3-2*t)
            o, h = o*cos(turn)-h*sin(turn)*1.0 if h<0 else o, h*cos(turn)+o*sin(turn) if h<0 else h+o*sin(turn)*.4
            for i in range(across):
                s = 2*i/(across-1)-1
                grid[i,j] = tuple(shoulder+out*(o-s*s*(.8+1.5*t))+up*h+back*(s*5.0))
        flat = self.flats['pauldron']
        self.lay('Pauldron','RightArm',flat.on(Drape(grid,-1,1)),flat)

    # ---- legs ----
    def leg(self, side):
        top, knee, ankle = self.legs_now[side]
        hip = self.position('Hips')
        thigh, shin = knee-top, ankle-knee
        on, size, r = shin.normalized(), self.who['limbs']['thigh'], self.who['limbs']['shin']
        fit = Shape()
        path = [hip.lerp(top,.5)-thigh*.04,top.lerp(knee,.18),top.lerp(knee,.5),top.lerp(knee,.8),knee+(on-thigh.normalized())*.25,knee+on*2.4,knee+on*4.0]
        fit.cord(smooth(path),[size*f for f in (.9,1.0,1.03,1.0,.94,.86,.78,.71,.67,.65,.64,.60,.5)],'leg',n=20)
        self.articulated(side+' thigh',side+'UpLeg',fit)
        u, v = axes(shin,self.frame(side+'Leg')@X)
        fore = v if v.dot(self.frame(side+'Leg')@Y)<0 else -v
        n = 28
        def spot(a, t, w, dip=0., calf=0.):
            ahead = max(0,cos(a))
            return knee+shin*t-on*(dip*ahead**2)+(u*(sin(a)*.94)+fore*(cos(a)*(1.0 if cos(a)>0 else 1.0+calf)))*(w*r)
        calf = Shape()
        calf.loft([[spot(tau*j/n,t,w,0,c) for j in range(n)] for t,w,c in ((.02,.80,0),(.08,1.0,.06),(.16,1.02,.16),(.28,1.02,.30),(.42,.96,.30),(.56,.84,.18),(.70,.70,.06),(.84,.62,0),(.92,.60,0))],lambda i,j: 'leg')
        self.articulated(side+' shin',side+'Leg',calf)
        # The boot's shaft: two gold V's that dip ahead, one along its open top and one round the ankle.
        shaft = Shape()
        # Each line dips to a point ahead and rises to the back: how far, by the angle round from ahead.
        # They are turned a little toward her right, the side we see most: on the far boot that is its inner side.
        twist = radians(38 if side=='Left' else 12)*(1 if u.dot(self.frame(side+'Leg')@X)<0 else -1)
        vee = lambda a: max(0,1-abs(a)/1.25)**1.15*2.1-.35*(1-cos(a))/2
        def band(a, t, w, more):
            q = knee+shin*t+on*(vee(a)+more)
            a += twist
            return q+(u*(sin(a)*.94)+fore*(cos(a)*1.02))*(w*r)
        turn = [(tau*j/n+pi)%tau-pi for j in range(n)]
        rows = [(.70,.74,.35),(.70,1.10,-.05),(.70,1.13,.45),(.70,1.05,.95),(.70,1.02,1.0),(.86,.90,.35),(.86,1.00,.40),(.86,.99,1.20),(.86,.90,1.25),(1.02,.84,-.4),(1.12,.66,-1.0)]
        flat = [1,1,1,1,1,1,1,1,1,.35,0]
        shaft.loft([[band(a if f==1 else a,t,w,more-(1-f)*vee(a)) for a in turn] for (t,w,more),f in zip(rows,flat)],
                   lambda i,j: ('sumidark','gold','gold','boot','boot','boot','gold','boot','boot','boot')[i])
        self.articulated(side+' boot shaft',side+'Leg',shaft)

    def body_draw(self, frame):
        self.trunk()
        for side in SIDES:
            self.leg(side)
            self.arm(side)
        self.plate()
