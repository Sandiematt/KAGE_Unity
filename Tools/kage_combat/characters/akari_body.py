"""Akari's body: a crimson bodice wrapped right over left, its lapels edged in gold and pinned with a blossom, a stand collar that is open at the throat, one gold-edged
pauldron with a blossom (on her near, right shoulder), sleeves under the rings, gloved hands, leggings, and heeled ankle boots with gold V's. The bodice, the collar and
the pauldron are traced from the owner's painting (output/akari/sprite-study/Akari-Ink-Black.png). Millimetres, upright: +X her left, -Y ahead, +Z up."""
from math import atan2, cos, exp, hypot, pi, radians, sin, tau
import numpy as np
from mathutils import Vector as V
from costume import X, Y, Z, smooth
from parts import Solid, radial
from wardrobe import SIDES, axes
from characters.akari_hair import around
from characters.akari_kit import blossom, outline, polar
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
    """The plate on her near shoulder, flat: x from her front to her back, z down the arm. It comes to a point over the shoulder, and has gold along its front and its lower edge."""
    model = Shape()
    rim = [(.3,.1),(-1.2,-.30),(-2.6,-1.2),(-3.7,-2.45),(-4.4,-3.85),(-2.4,-4.35),(-.8,-4.10),(1.1,-3.70),(2.8,-3.52),(4.5,-3.70),(4.0,-2.6),(3.1,-1.4),(1.9,-.45)]
    gold = [(.3,-.02),(-1.02,-.36),(-2.42,-1.26),(-3.50,-2.48),(-4.14,-3.68),(-2.38,-4.16),(-.8,-3.92),(1.1,-3.52),(2.8,-3.34),(4.34,-3.50),(4.0,-2.70),(3.08,-1.50),(1.86,-.52)]
    line = [(.3,-.10),(-.74,-.62),(-2.00,-1.54),(-3.04,-2.68),(-3.62,-3.46),(-2.24,-3.76),(-.66,-3.50),(1.22,-3.10),(2.84,-2.92),(4.12,-3.04),(3.88,-2.56),(3.00,-1.46),(1.82,-.56)]
    inner = [(.3,-.16),(-.52,-.68),(-1.78,-1.60),(-2.80,-2.70),(-3.30,-3.30),(-2.16,-3.56),(-.60,-3.30),(1.26,-2.90),(2.86,-2.72),(4.02,-2.82),(3.86,-2.52),(2.98,-1.46),(1.80,-.60)]
    dark = [(-3.27,-3.29),(-2.16,-3.53),(-.60,-3.27),(1.1,-2.91),(-.4,-2.80),(-1.5,-2.94),(-2.1,-2.58),(-2.74,-2.76)]
    panel(model,rim,'seam',[('trim',gold),('seam',line),('sumi',inner),('sumidark',dark)],cell=.7,lift=(-.35,.24),back=dict(trim='trimdark',sumi='sumidark'))
    model.drawn(0,lambda: panel(model,facing(outline(0,0,1.15),PLATE),'petal',[(paint,facing(shape,PLATE)) for paint,shape in blossom(0,0,1.15,petal='petal',fine=False)[5:]],cell=.6,lift=(.20,.40)))
    return Flat(model,9.0,6.6,-4.5)


# Where a blossom lies on what it is drawn on, and what a mm to our right and a mm up are there: the cloth and the plate slope away from us, and it has to look round in her stance.
PLATE = (-.1,-2.12),(-0.880,0.235),(1.029,0.723)
PIN = (-4.0,4.12),(0.944,0.046),(0.037,0.288)


def facing(points, spot):
    (x,z), (a,b), (c,d) = spot
    return [(x+u*a+v*c,z+u*b+v*d) for u,v in points]


# ---- the bodice ------------------------------------------------------------------------------------------------------
# Everything on it is drawn on her trunk unrolled: (degrees round from ahead over 10, positive to her left; which of the trunk's sections, from LOW at the waist to TOP at
# the neck). The painting shows it from thirteen on her right to three on her left.
TOP, LOW, TALL = 6.0, 1.2, 2.5
SHADE = [(-18,3.10),(-13,3.10),(-10,3.07),(-8.3,3.05),(-7.2,2.93),(-6.0,2.87),(-4.8,2.90),(-3.8,3.02),(-3.1,3.12),(-1.4,3.20),(.2,3.18),(1.2,3.18),(2.6,3.25),(4.0,3.22),(6.0,3.12),(9.0,3.08),(13,3.10),(18,3.10),(18,LOW),(-18,LOW)]
HOT = [(-6.3,4.06),(-5.4,3.88),(-4.7,3.62),(-4.05,3.40),(-3.6,3.16),(-3.8,3.02),(-4.8,2.90),(-6.0,2.87),(-7.2,2.93),(-8.3,3.05),(-7.7,3.38),(-7.0,3.74)]
UNDER = [(-13,2.84),(-12.2,2.60),(-10.8,2.42),(-9.2,2.33),(-7.9,2.34),(-7.0,2.42),(-6.0,2.36),(-4.8,2.37),(-3.7,2.44),(-2.3,2.62),(-1.5,2.50),(-2.6,2.36),(-4.5,2.24),(-6.5,2.17),(-6.9,1.95),(-7.0,LOW),(-13,LOW)]
FOLD = [(-7.75,2.90),(-7.45,2.62),(-6.7,2.38),(-7.6,2.32),(-7.85,2.60)]
ARMHOLE = [(-7.1,4.6),(-7.2,3.95),(-7.8,3.46),(-9.2,3.12),(-11,2.90),(-13,2.78),(-13,4.6)]
BLADES = [[(-17.6,4.9),(-13.6,4.7),(-13.4,3.6),(-15.4,3.0),(-17.2,3.4)],[(-17.7,2.9),(-16.2,2.6),(-15.4,1.9),(-17.6,1.9)]]
# Her right lapel lies over her left one: a gold edge, the cloth, and a gold line where it ends, from the nape over her near shoulder and down between, to her far hip.
LAPEL = ([(-18,5.62),(-14.5,5.62),(-11,5.70),(-7.3,5.72),(-4.3,5.50),(-1.8,5.12),(-.35,4.74),(.05,4.36),(.0,3.94),(-.05,3.55),(.2,3.15),(.95,2.82),(2.1,2.56),(3.6,2.28),(5.4,1.88),(7.4,LOW)],
         [(-18,5.38),(-14.0,5.40),(-11.2,5.46),(-6.9,5.46),(-4.1,5.16),(-2.3,4.72),(-1.45,4.29),(-1.25,3.89),(-1.15,3.50),(-.75,3.04),(.25,2.69),(1.6,2.42),(3.1,2.12),(4.7,1.74),(6.4,LOW)],
         [(-18,4.96),(-14.0,4.96),(-10.5,4.90),(-8.6,4.79),(-7.2,4.63),(-5.9,4.42),(-4.6,4.10),(-3.65,3.75),(-3.15,3.45),(-2.7,3.12),(-1.95,2.78),(-.5,2.42),(1.5,2.08),(3.1,1.70),(4.5,LOW)],
         [(-18,4.76),(-14.0,4.76),(-10.8,4.68),(-8.8,4.57),(-7.5,4.41),(-6.15,4.08),(-4.95,3.72),(-4.15,3.46),(-3.5,3.15),(-2.8,2.78),(-1.6,2.38),(.35,2.02),(1.95,1.62),(3.1,LOW)])
FAR_LAPEL = ([(18,5.62),(12,5.62),(8.2,5.50),(6.3,5.22),(4.9,4.95),(3.3,4.66),(1.2,4.36),(-.6,4.1)],[(18,5.42),(12,5.40),(8.5,5.27),(6.8,5.00),(5.5,4.73),(4.1,4.46),(1.9,4.16),(-.3,3.90)])


def unrolled(points):
    return [(x,(k-TOP)*TALL) for x,k in points]


def across(points):
    return [(-x,k) for x,k in points]


def on_trunk(make):
    """A flat drawing for the whole round of her trunk."""
    model = Shape()
    make(model)
    return Flat(model,36.,(TOP-LOW)*TALL,-18.)


def cloth(model):
    """The colours of the bodice, in the painting's flat planes: lit above, in shade from the middle of her chest down, dark at her sides."""
    left = lambda points: unrolled(across(points))
    shapes = [('robe',unrolled(around(SHADE,(0,len(SHADE)-3,len(SHADE)-2,len(SHADE)-1)))),('robehot',unrolled(around(HOT,(0,4),60))),('robehot',unrolled([(1.3,4.75),(3.2,4.95),(4.6,5.2),(3.0,5.6),(.4,5.6)]))]
    shapes += [('robedark',f(part)) for part in (around(UNDER,(0,5,9,15,16),80),around(FOLD,(0,2),30),around(ARMHOLE,(0,5,6),40)) for f in (unrolled,left)]
    shapes += [('robeback',f(part)) for part in BLADES for f in (unrolled,left)]
    rim = [(-18,TOP),(18,TOP),(18,LOW),(-18,LOW)]
    model.drawn(0,lambda: panel(model,unrolled(rim),'robelit',shapes,cell=.7,lift=(.02,.14)))


def curve(points, fine=4):
    """A smooth line through these."""
    return [(p.x,p.y) for p in smooth(smooth([V((x,z,0)) for x,z in points]))] if fine else points


def edged(line, far):
    """A line on the unrolled trunk moved aside by some mm, to its left as it runs. Ten degrees are 1.0 mm there, and a step up 1.35."""
    p = [(x*WIDE,z*HIGH) for x,z in line]
    out = []
    for i,(x,z) in enumerate(p):
        (a,b), (c,d) = p[max(0,i-1)], p[min(len(p)-1,i+1)]
        size = hypot(c-a,d-b)
        out.append(((x-(d-b)/size*far)/WIDE,(z+(c-a)/size*far)/HIGH))
    return out


INK = .11           # what the painting's black line along her lapels has beside the ink every part gets, mm
WIDE, HIGH = 1.0, 1.35


def under(line, k):
    """What of a line on the unrolled trunk lies lower than section k: there the light ends."""
    low = (k-TOP)*TALL
    for i,((x0,z0),(x1,z1)) in enumerate(zip(line,line[1:])):
        if z0>=low>z1:
            s = (z0-low)/(z0-z1)
            return [(x0+(x1-x0)*s,low),*line[i+1:]]


def lapel(model):
    top, second, third, low = (curve(unrolled(edge)) for edge in LAPEL)
    panel(model,edged(top,INK)+edged(low,-INK)[::-1],'seam',
          [('trim',top+low[::-1]),('trimdark',under(top,3.20)+under(low,3.02)[::-1]),('robelit',second+third[::-1]),('robe',under(second,3.18)+under(third,3.06)[::-1])],cell=.6,lift=(.05,.52))


def far_lapel(model):
    top, low = (curve(unrolled(edge)) for edge in FAR_LAPEL)
    panel(model,edged(top,-INK)+edged(low,INK)[::-1],'seam',[('trim',top+low[::-1])],cell=.6,lift=(.04,.30))


def brooch(model):
    """The blossom that pins her lapel."""
    r = 1.4
    ring = [polar(0,0,r*far,radians(90+72*k+turn)) for k in range(5) for turn,far in ((-36,.72),(-24,.98),(-10,1.08),(10,1.08),(24,.98))]
    on = lambda points: unrolled(facing(points,PIN))
    panel(model,on(ring),'seam',[('petal',on(outline(0,0,r))),*((paint,on(shape)) for paint,shape in blossom(0,0,r,petal='petal',fine=False)[5:])],cell=.6,lift=(.40,.80))


def collar():
    """The stand collar, unrolled: x is degrees round from ahead over 10, z up from its foot. Its gold edge runs along the top and down both sides of the opening."""
    model = Shape()
    rim = [(.55,.0),(3.6,2.30),(8,2.42),(18,2.50),(18,-.7),(-18,-.7),(-18,2.50),(-8,2.42),(-3.6,2.30),(-.55,.0)]
    side = [(1.05,-.69),(1.25,-.1),(4.1,1.84),(8,1.98),(18,2.08),(18,-.69)]
    dark = [(2.6,-.65),(4.3,1.0),(5.4,1.78),(8.4,1.88),(9.2,.8),(8.6,-.65)]
    flip = lambda points: [(-x,z) for x,z in points]
    panel(model,rim,'gold',[('sumi',side),('sumi',flip(side)),('sumidark',dark),('sumidark',flip(dark))],cell=.6,lift=(-.10,.16),back=dict(sumi='sumidark',gold='golddark'))
    model.marks += [(i,i+1,0) for i,p in enumerate(model.vertices) if abs(p.x)>17]         # it is closed behind
    return model


class Body:
    """Mixin of AkariCostume."""
    SLIM = .80          # her hand against Raikon's, whose code draws it

    def body_build(self):
        self.flats.update(pauldron=pauldron(), cloth=on_trunk(cloth), lapel=on_trunk(lapel), far_lapel=on_trunk(far_lapel), brooch=on_trunk(brooch))
        self.collar = collar()

    # ---- trunk ----
    def sections(self):
        hips, low, mid, high = (self.frame(n) for n in ('Hips','Spine','Spine1','Spine2'))
        a, b, c, d, neck = (self.position(n) for n in ('Hips','Spine','Spine1','Spine2','Neck'))
        # Centre, frame, half width, front, back: a tied waist between her ribs, which taper down to it, and round hips. Section 1 to 2 is the obi's.
        return [(a+hips@V((0,0,-1.5)),hips,5.8,4.4,5.4), (a.lerp(b,.75),low,3.75,3.0,3.35), (c,mid,3.65,3.1,3.2),
                (d,high,5.9,4.6,4.7), (d.lerp(neck,.5),high,5.4,4.0,4.2), (d.lerp(neck,.84),high,3.6,2.7,3.1),
                (neck+high@V((0,0,.6)),high,2.05,1.9,2.2)]

    @staticmethod
    def bust(k, deg):
        """How far her chest stands out over the sections: it rises slowly from the collar, is round, and goes in under it more quickly."""
        a, up = abs((deg+180)%360-180), k-3.2
        rise = 3.25*exp(-(abs(up)/(1.05 if up>0 else .72))**2.4)
        t = min(1,a/27)
        wide = .84+.16*t*t*(3-2*t) if a<27 else exp(-((a-27)/25)**2)       # the wrap spans what lies between
        # Where two sections meet her outline would have a corner: this much is taken off it.
        return rise*wide-.32*max(0,1-abs(k-3)/.6)**2

    def trunk(self):
        n, body = 72, Shape()
        body.loft([[self.at(k,360*j/n,self.bust(k,360*j/n)) for j in range(n)] for k in (i*.1 for i in range(61))],lambda i,j: 'robe')
        self.articulated('Bodice','Spine1',body)
        rows = [TOP+(LOW-TOP)*j/40 for j in range(41)]
        drape = Drape(np.array([[tuple(self.at(k,d,self.bust(k,d))) for k in rows] for d in range(-180,181,5)]),1,1)
        self.lay('Bodice cloth','Spine1',self.flats['cloth'].on(drape),self.flats['cloth'],contour=False)
        self.lay('Lapel far','Spine2',self.flats['far_lapel'].on(drape),self.flats['far_lapel'])
        self.lay('Lapel','Spine2',self.flats['lapel'].on(drape),self.flats['lapel'])
        neck, chest = self.position('Neck'), self.frame('Spine2')
        self.lay('Brooch','Spine2',self.flats['brooch'].on(drape),self.flats['brooch'])
        q, head = self.frame('Head'), self.position('Head')
        top, nape = head+q@(self.skull+V((0,-.1,2.4))), head+q@(self.skull+V((0,.5,4.6)))
        line = smooth([neck-chest@Z*1.5,neck.lerp(top,.35)+chest@Y*.1,neck.lerp(top,.7),top,nape])
        throat = Shape()
        throat.cord(line,[2.0,1.85,1.75,1.68,1.66,1.66,1.75,2.0,2.2],lambda i,j: 'face',n=18)
        self.articulated('Throat','Neck',throat)
        # The collar stands round it and leans with it.
        foot, tip = neck+chest@Z*.35, neck.lerp(top,.75)
        on = (tip-foot).normalized()
        side = (chest@X-on*on.dot(chest@X)).normalized()
        back = on.cross(side)
        points = []
        for p in self.collar.vertices:
            a, far = radians(p.x*10), -p.y
            wide = 2.42+.16*max(0,-p.z)*2-.05*p.z+far
            points.append(tuple(foot+on*p.z+side*(sin(a)*wide)-back*(cos(a)*wide*1.03-.1)))
        self.lay('Collar','Neck',np.array(points),self.collar)

    # ---- arms ----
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
