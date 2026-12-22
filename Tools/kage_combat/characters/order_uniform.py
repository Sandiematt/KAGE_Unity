"""Order patrol dress in upright mm. Keep the tables importable by the packer.

Pass **uniform(...) to CHARACTER. The parts module can use Patrol over ArmorCostume,
supply its own head and weapons, and import jingasa for a brim of its own width.
A short coat and no sode suit a courier. For laced hip plates, omit the coat and
supply wardrobe's tassets. Body scale belongs in CHARACTER.size, never in the kit.
"""
from math import cos, sin, tau

# OrderPalette and the cloth, cord and porcelain highlights of OrderFootmanPartSet.
PAINT = dict(
    seam=(5,6,8), dark=(11,14,18), lacquer=(18,22,27), lit=(46,54,65),
    cloth=(35,43,53), fold=(23,29,37), lining=(16,20,26), clothlit=(83,100,118),
    glove=(27,32,39), silver=(174,178,184), silvermid=(111,115,122),
    guard=(60,64,72), sole=(60,64,72), edge=(113,129,142), rim=(142,160,182),
    crimson=(138,47,55), wine=(64,33,41), rose=(190,100,98),
    mask=(213,217,221), shade=(142,149,157), porcelain=(246,242,231),
    skin=(154,142,130), skinshade=(95,88,81), steel=(165,175,186), white=(246,250,255))


def uniform(coat=19, shoulders=True, rows=3, lace=12):
    return dict(
        paint=PAINT.copy(), throat=True, coat=coat,
        trunk=dict(rows=rows, lace=lace, waist=(8.5,7.1), chest=(10.2,8.2)),
        sode=dict(radius=5.6,length=10.8) if shoulders else None,
        limbs=dict(boot='boot',thigh=5.55,shin=4.1,sleeve=4.1,forearm=3.65),
        pads=dict(Hips=9.6,Spine1=8,Spine2=8.8,Head=10,RightLeg=5,LeftLeg=5))


def jingasa(radius=14, rise=8):
    """Rolled silver lip, dark underside, eight pressed ribs and a crown rivet."""
    from mathutils import Vector as V
    from costume import X, Y, Z
    from parts import Solid, radial
    hat = Solid()
    base = V((0,-1,10.4))
    hat.profile(base,X,Y,[(-.25,6,6),(-1,radius-.65,radius-.65),
                (-.8,radius,radius),(-.08,radius,radius),(.18,radius-.4,radius-.4),
                (rise*.66,radius*.48,radius*.48),(rise,2,2),(rise+.5,1.65,1.65)],
                ['dark','guard','silvermid','rim','lacquer','lit','silvermid'],n=40)
    for j in range(8):
        way = radial(tau*j/8)
        hat.cord([base+way*r+Z*z for r,z in
                  ((radius-.48,.18),(radius*.48,rise*.66),(1.8,rise))],
                 [.17,.31,.23],'lit',n=6)
    return hat


def order_mark(solid, center, across, up, radius):
    """The barred ring of the Order, cast into a round backing."""
    solid.profile(center,across,up,[(-1,radius*1.3,radius*1.3),(0,radius*1.25,radius*1.25)],
                  ['lacquer'],n=16)
    solid.ring(center,across,up,radius,.21*radius,'silver')
    solid.cord([center-across*radius*.77,center+across*radius*.77],.17*radius,'silver')


class Patrol:
    """Armour fittings shared by Order soldiers. The wardrobe fits the do and limbs."""
    def gorget(self):
        from costume import Z
        from parts import Solid
        neck, head = self.position('Neck'), self.position('Head')
        q = self.frame('Spine2')
        cowl = Solid()
        cowl.cord([neck-q@Z*5,neck-q@Z*2,neck,neck.lerp(head,.55),head+self.frame('Head')@Z],
                  [6.3,8.6,8,5.7,4],lambda i,j: ('fold','clothlit','cloth','fold')[i],n=18)
        self.articulated('Patrol cowl','Neck',cowl)

    def cuirass(self, spec):
        from costume import X, Y
        from parts import Solid
        super().cuirass(spec)
        hip,q = self.position('Hips'),self.frame('Hips')
        sash = Solid()
        w,d = spec['waist']
        sash.profile(hip,q@X,q@Y,[(z,w+r,d+r) for z,r in
                     ((-2.4,.5),(-2,1.2),(-.2,1.25),(.2,1.36),(2,1.18),(2.35,.72))],
                     ['wine','crimson','rose','crimson','wine'])
        self.articulated('Patrol obi','Hips',sash)

    def shoulder(self, side, spec):
        """A light cap and overlapping flange, held clear of the sleeve as the arm lifts."""
        from costume import X, Y, Z
        from parts import Solid
        from wardrobe import axes
        q = self.frame('Spine2')
        sign = -1 if side=='Right' else 1
        out = q@X*sign
        top = self.position(side+'Arm')+q@Y*(-3*sign)+out*4.9
        arm = (self.position(side+'ForeArm')-self.position(side+'Arm')).normalized()
        down = (arm*.46-q@Z*.54).normalized()
        u,v = axes(down,out)
        r,h = spec['radius'],spec['length']
        cap = Solid()
        cap.profile(top,u,v,[(h*t,w*r,w*r) for t,w in
                    ((-.48,.37),(-.38,.76),(-.31,.86),(-.12,1),(.25,1.05),(.32,1.08),
                     (.34,1),(.5,1.14),(.56,1.15),(.58,.86))],
                    ['lit','edge','lit','lacquer','guard','seam','lit','silvermid','dark'],n=16)
        order_mark(cap,top+u*r*1.06,v,down,1.85)
        self.articulated(side+' sode',side+'Arm',cap)

    def leg(self, side, leg):
        """Split the patrol coat at the saddle. Each faced hem rolls up with its knee."""
        from costume import X
        from parts import Solid
        from wardrobe import axes
        super().leg(side,leg)
        length = self.who.get('coat')
        if not length:
            return
        sign = -1 if side=='Right' else 1
        out = self.frame('Hips')@X*sign
        root = self.position('Hips')+out*3
        down = (self.position(side+'Leg')-root).normalized()
        u,v = axes(down,out)
        coat = Solid()
        rings = []
        for t,r in ((-.05,4.8),(.23,6.3),(.65,6.82),(.91,7.65),(.94,7.76),(1,7.98),(1,6.7)):
            ring = []
            for j in range(24):
                a = tau*j/24
                fold = .52*cos(6*a)*t
                # Higher at the slit, long at the outside of the thigh.
                drop = length*t+t*t*(2.2*cos(a)-3.1*max(0,cos(2*a))**4)
                p = root+down*drop+(u*cos(a)+v*sin(a))*(r+fold)
                p.z = max(.75,p.z)
                ring.append(p)
            rings.append(ring)
        coat.loft(rings,lambda i,j:'lining' if i==5 else 'silvermid' if i==3 else
                  'fold' if j%4==2 else 'lit' if j%4==0 else 'cloth')
        self.articulated(side+' patrol coat',side+'UpLeg',coat)
