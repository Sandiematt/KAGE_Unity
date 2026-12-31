"""The Powder Bearer: a stout porter, a carrying frame with two kegs and a tub on his back, and a slow match in his teeth. Millimetres, upright: +X his left,
-Y ahead, +Z up.

His clips carry a `plan`, the tracks of kage_climb_parts.py, over the takes: hips, ankles and fists in rig mm, and `load`, the keg in his hands. That keg is the
game's own and is never drawn here. Besides those tracks a plan may have

  rack   (degrees, back, up): how far the load is tipped forward against his back, and how far it has shifted on it, mm

and a clip

  sink   mm the hips go down over boots that stay where the take has them
  slip   0 to 1, one value or one an exposure: how far the load has slid off his far shoulder. At 1 it lies on the deck behind him, seen from the camera. His falls
         have it, so that he can lie flat
  gone   True: the kegs have gone up. A few charred staves of the frame are all he has on his back
"""
from math import cos, pi, radians, sin, tau

from mathutils import Matrix, Vector as V

from characters.kage_climb_parts import Climber, track
from characters.order_guard_parts import veil  # noqa: F401, the face of the Order
from costume import X, Y, Z
from parts import Solid, radial
from wardrobe import SIDES, ArmorCostume, axes

NEAR, FAR = -13., 9.                # how near the camera each fist is, mm
KEG, TALL = 12.4, 26.               # a keg's belly and its height
DEEP = 26.                          # from his spine to the middle of the kegs
LEAN = -7.                          # degrees it leans back from his spine as he stands
BASE = -27.                         # the shelf under the lower one, from the joint of the rack
FLAME = ((0,-.4,.4),(1.6,-3.4,2.8),(4.2,-4.3,3.9),(6.4,-3.1,4.1),(8.4,-1.2,3.),(10.4,-.6,1.9),(13,.5,.9))


def keg(solid, at, r=KEG, h=TALL, lying=False, flames=(-1.72,.4,2.5)):
    """The arena's own keg (ArenaPropArt.Keg), in the Order's paint: dark staves, two iron hoops, the flame in bone. `at` is the middle of its base."""
    u, v, w = (X,Y,Z) if not lying else (Y,Z,X)
    belly = lambda t: r*(.74+.26*(1-(2*t-1)**2))
    n = 28
    rows = [(0,.66,'guard'),(.012,.74,'lit'),*((t,0,'stave') for t in (.03,.115)),(.12,0,'hoop'),(.2,0,'stave'),*((t,0,'stave') for t in (.205,.35,.5,.65,.76)),
            (.765,0,'hoop'),(.845,0,'stave'),*((t,0,'stave') for t in (.85,.97)),(.988,.74,'lit'),(1,.68,'guard'),(.975,.64,'lid')]
    spans = []
    for t,share,_ in rows:
        d = r*share if share else belly(t)
        if t in (.12,.2,.765,.845):
            d += .85
        spans.append((t*h,d,d))
    solid.profile(at,u,v,spans,lambda i,j: rows[i][2] if rows[i][2]!='stave' else 'staveshade' if j%4==3 else 'stave',n=n)
    # the lid, sunk between the staves, and its bung
    solid.profile(at+w*(h*.955),u,v,[(0,r*.64,r*.64),(.5,r*.64,r*.64),(.6,2.,2.),(1.9,1.9,1.9)],['lid','lid','guard'],n=16)
    if not lying:
        for a in flames:
            rings = []
            for z,lo,hi in FLAME:
                t = (z*1.05+5.8)/h
                d = belly(t)
                side = [(lo+(hi-lo)*k/6) for k in range(7)]
                rings.append([at+radial(a+x/d)*(d+.55)+w*(t*h) for x in side]+[at+radial(a+x/d)*(d-.6)+w*(t*h) for x in side[::-1]])
            solid.loft(rings,['bone']*len(rings))


def turned(solid):
    """Upright axes into those of a weapon model: +X up the frame, +Y his left, +Z away from his back."""
    solid.vertices = [V((p.z,p.x,p.y)) for p in solid.vertices]
    return solid


def frame_of(solid, broken=False):
    """Two poles and their rungs, and the shelf the kegs stand on."""
    top = (33.,33.) if not broken else (17.,3.)
    for x,z in ((-8.6,top[0]),(8.6,top[1])):
        solid.cord([V((x,11,BASE-3)),V((x,11,0)),V((x*.96,11,z-2)),V((x*.96,10.6,z))],[1.5,1.5,1.4,1.3 if not broken else .2],lambda i,j:'pole' if j<6 else 'poledark',n=10)
    for z in ((-20,-2,16,30) if not broken else (-20,-2)):
        solid.cord([V((-10.6,11,z)),V((10.6,11,z))],1.25,'pole',n=8)
        for x in (-8.6,8.6):
            solid.cord([V((x-1.9,9.2,z-1.7)),V((x+1.9,9.2,z+1.7))],.7,'rope',n=6)
    for x in (-8.6,8.6):
        end = DEEP+KEG*.86 if not broken else 21.
        solid.cord([V((x,10.4,BASE-1.6)),V((x,DEEP,BASE-1.6)),V((x,end,BASE-1.2)),V((x,end+1.4,BASE+2.6))],[1.6,1.6,1.5,1.1],'pole',n=10)


def rack():
    """The whole load: its upper end stands over his head."""
    load = Solid()
    frame_of(load)
    keg(load,V((0,DEEP,BASE)))
    keg(load,V((0,DEEP-.6,BASE+TALL+1.4)),r=KEG*.97)
    keg(load,V((-9.5,DEEP-1.4,BASE+2*TALL+10.6)),r=8.2,h=19.,lying=True)
    # one rope over it all, knotted on the near side
    for z0,reach in ((BASE+TALL*.9,.9),(BASE+TALL*1.9,.88)):
        path = []
        for k in range(25):
            a = -2.35+4.7*k/24
            path.append(V((sin(a+pi)*(KEG+1.1)*reach*-1,DEEP-.4-cos(a+pi)*(KEG+1.1)*reach,z0+.7*sin(k*.9))))
        load.cord([V((-9.4,11.4,z0)),*path[::-1],V((9.4,11.4,z0))] if path[0].x>0 else [V((-9.4,11.4,z0)),*path,V((9.4,11.4,z0))],.95,
                  lambda i,j:'rope' if (i+j)%3 else 'ropedark',n=8)
    top = BASE+2*TALL
    for x in (-6.4,6.4):
        load.cord([V((x,11,top-6)),V((x,13.6,top+4)),V((x,15.6,top+13)),V((x,DEEP-1.4,top+17.9)),V((x,DEEP+6.4,top+13.6)),V((x,DEEP+8.4,top+6)),V((x,DEEP+9.6,top-3))],
                  .95,lambda i,j:'rope' if (i+j)%3 else 'ropedark',n=8)
    return turned(load)


def stump():
    """What is left of it when it has gone up."""
    load = Solid()
    frame_of(load,True)
    for a,h in ((-.9,13),(-.2,7),(.5,15),(1.2,9),(2.2,6),(-2,11)):
        out = radial(a)*KEG*.86
        at = V((0,DEEP,BASE))+out
        side = Z.cross(out.normalized())
        load.loft([[at+side*x*w+out.normalized()*d+Z*z for x,d in ((-2.3,0),(2.3,0),(2.3,1),(-2.3,1))] for z,w in ((0,1),(h*.7,1.05),(h,.12))],['stave','staveshade','staveshade'])
    load.profile(V((0,DEEP,BASE)),X,Y,[(0,KEG*.8,KEG*.8),(1.4,KEG*.86,KEG*.86),(2.2,KEG*.8,KEG*.8)],['guard','hoop','lid'],n=20)
    return turned(load)


class PowderCostume(ArmorCostume):
    fresh, swing, limb, flat_foot, reach, lead = (Climber.fresh,Climber.swing,Climber.limb,Climber.flat_foot,Climber.reach,Climber.hold)
    load = None

    def __init__(self, *args):
        super().__init__(*args)
        self.stump, self.time, self.plan = stump(), 0., {}
        self.set = V((0,0,0))

    def palm(self, side):
        return super().grip(side)

    # ---- the pose ---------------------------------------------------------
    def crouch(self, mm):
        """The hips go down over boots that stay."""
        feet = {side:(self.position(side+'Foot'),(self.rig.matrix_world @ self.bone(side+'Foot').matrix).to_quaternion()) for side in SIDES}
        self.rig.location.z -= mm/1000
        self.fresh()
        for side,(at,turn) in feet.items():
            names = [side+n for n in ('UpLeg','Leg','Foot')]
            self.limb(names,at,V((-.18 if side=='Right' else .18,-1,.35)))
            now = self.rig.matrix_world @ self.bone(names[2]).matrix
            self.swing(names[2],turn @ now.to_quaternion().inverted())

    def field(self, name, default=0.):
        """A clip field on this drawing, eased between its exposures."""
        value = self.clip.get(name,default)
        if not isinstance(value,list):
            return value
        return track([(f,v) for f,v in sorted(dict(zip(self.clip['frames'],value)).items())],self.time)[0]

    def step(self, frame, travel, cuffs, draw):
        self.time, self.plan = frame, self.clip.get('plan') or {}
        if self.clip.get('sink'):
            sink = self.clip['sink']
            self.crouch(sink if isinstance(sink,(int,float)) else track(sink,frame,self.plan.get('period'))[0])
        self.load = None
        if self.plan:
            plan = self.plan
            if 'grip' in plan:      # the keg has his hands for as long as they grip it, their own tracks before and after
                free = 1-track(plan['grip'],frame)[0]
                plan = dict(plan)
                for hand in ('handR','handL'):
                    forward, up, share = track(plan[hand],frame)
                    plan[hand] = [(frame,forward,up,share*free)]
            cuffs = self.lead(plan,frame,cuffs)
        super().step(frame,travel,cuffs,draw)
        if not draw:
            return
        self.carried()
        if frame<self.clip.get('wake',0):
            self.eyes.hide_render = True
            self.eye_facing = False

    def grip(self, side):
        p = super().grip(side)
        if not getattr(self,'falls',False):
            p.x = min(p.x,NEAR) if side=='Right' else max(p.x,FAR)
        return p

    # ---- the load ---------------------------------------------------------
    def carried(self):
        """Lay the frame against his back, or on the deck behind him."""
        q = self.frame('Spine1').slerp(self.frame('Spine2'),.5)
        joint = self.position('Spine2')
        slip = self.field('slip')
        tip, back, up = track(self.plan['rack'],self.time,self.plan.get('period')) if 'rack' in self.plan else (LEAN*(1-slip),0.,0.)
        if tip:
            q = q @ Matrix.Rotation(radians(tip),3,'X').to_quaternion()
        at = joint+q@V((0,back-slip*DEEP,up))+X*slip*27
        turn = Matrix((q@Z,q@X,q@Y)).transposed()
        held = self.held[0]
        solid = self.stump if self.clip.get('gone') else held.solid
        low = min((at+turn@p).z for p in solid.vertices)
        at += Z*max(0,.6-low)
        self.at, self.turn = at, turn
        held.world = Matrix.LocRotScale(at*.001,turn.to_quaternion(),self.rig.matrix_world.to_scale())
        gone = bool(self.clip.get('gone'))
        for ob in held.socket.children:
            ob.hide_render = gone
        if gone:
            left = Solid()
            left.vertices, left.faces, left.colors = [at+turn@p for p in self.stump.vertices], self.stump.faces, self.stump.colors
            self.articulated('Burnt frame','Spine2',left)
        elif 'Burnt frame' in self.parts:
            self.parts['Burnt frame'].hide_render = True
        self.straps(1-slip if not gone else 0.)

    def straps(self, tight):
        """Two bone straps over his shoulders to the belt, and the band from his brow back to the poles: it carries the weight."""
        q, h = self.frame('Spine2'), self.frame('Hips')
        belt = Solid()
        neck, chest, hip = self.position('Neck'), self.position('Spine1'), self.position('Hips')
        for s in (-1,1):
            path = [neck+q@V((s*8.4,11,-5)),neck+q@V((s*8.6,4,.8)),neck+q@V((s*8.4,-4,.4)),neck+q@V((s*8.4,-10.6,-6)),chest+q@V((s*9,-13.4,1)),hip+h@V((s*9.6,-12.6,5))]
            rings = []
            for i,p in enumerate(path):
                a, b = path[max(0,i-1)], path[min(len(path)-1,i+1)]
                on = (b-a).normalized()
                side = q@X
                side = (side-on*side.dot(on)).normalized()
                off = side.cross(on)*(1 if side.cross(on).dot(p-chest)>0 or i<3 else -1)
                rings.append([p-side*1.9-off*.5,p-side*1.9+off*.6,p+side*1.9+off*.6,p+side*1.9-off*.5])
            belt.loft(rings,['rope']*len(rings))
        self.articulated('Shoulder straps','Spine2',belt)
        head, skull = self.frame('Head'), self.position('Head')+self.frame('Head')@self.skull
        band = Solid()
        n = 26
        rows = []
        for z,r in ((9.2,.2),(9.2,1.1),(12.3,.9),(12.3,.1)):
            rows.append([skull+head@V(((9.4+r)*sin(a),.6-(10.6+r)*cos(a),z+1.6*(1-cos(a)))) for a in ((k/(n-1)-.5)*3.5 for k in range(n))])
        band.loft([[row[j] for row in rows] for j in range(n)],['rope']*n)
        if tight>.5:
            for s in (-1,1):
                a = s*1.7
                here = skull+head@V((10.1*sin(a),.6-11.4*cos(a),12.6))
                there = self.at+self.turn@V((26.,s*8.4,9.6))
                side = (there-here).normalized().cross(X).normalized()
                band.loft([[here-side*1.5-X*.5,here+side*1.5-X*.5,here+side*1.5+X*.5,here-side*1.5+X*.5],[there-side*1.2-X*.5,there+side*1.2-X*.5,there+side*1.2+X*.5,there-side*1.2+X*.5]],['rope','rope'])
        self.articulated('Brow band','Head',band)

    def anchors(self):
        """scabbard: the middle of his load, where it hisses when it is alight."""
        found = dict(handR=self.grip('Right')*.001,handL=self.grip('Left')*.001,loadBack=None,loadFront=None,
                     scabbard=(self.at+self.turn@V((BASE+TALL*1.35,0,DEEP)))*.001)
        if self.load:
            forward, up, turn = self.load
            line = V((0,-cos(radians(turn)),sin(radians(turn))))*15
            middle = V((self.position('Hips').x-14,-forward,up))
            found.update(loadBack=(middle-line)/1000,loadFront=(middle+line)/1000)
        return found

    # ---- what he wears ----------------------------------------------------
    def cuirass(self, spec):
        """A barrel of a man in a quilted coat, and over it the apron: one sheet of iron-shod hide from the chest to the knees."""
        hips, low, mid, high = (self.frame(n) for n in ('Hips','Spine','Spine1','Spine2'))
        a, b, c, d, neck = (self.position(n) for n in ('Hips','Spine','Spine1','Spine2','Neck'))
        self.stack = [(a+hips@V((0,0,-6)),hips,12,12,9.8),(a+hips@V((0,-.6,-1)),hips,14.4,17.4,10.6),(b,low,15.2,19.4,10.6),(c,mid,14.8,17.6,10.8),
                      (d,high,14.2,13,11),(d.lerp(neck,.62),high,12.6,9.4,10.8),(d.lerp(neck,.98),high,8.8,7,8.8)]
        coat, n = Solid(), 40
        levels = [i*.25 for i in range(25)]
        coat.loft([[self.at_skin(k,360*j/n,.55 if i%4==2 else 0.) for j in range(n)] for i,k in enumerate(levels)],
                  lambda i,j:'fold' if i%4==0 else 'clothlit' if i%4==2 and 3<(j%8)<6 else 'cloth')
        self.articulated('Quilted coat','Spine1',coat)
        belt = Solid()
        belt.loft([[self.at_skin(k,360*j/n,h) for j in range(n)] for k,h in ((.5,.4),(.5,2.4),(.62,2.8),(1.1,2.8),(1.22,2.4),(1.22,.4))],['lit','rope','ropedark','rope','lit','lit'])
        self.articulated('Belt','Hips',belt)

    def at_skin(self, k, deg, lift=0.):
        i = max(0,min(len(self.stack)-2,int(k)))
        f = k-i
        (p,q,w,fr,bk),(p2,q2,w2,fr2,bk2) = self.stack[i], self.stack[i+1]
        w, fr, bk = w+(w2-w)*f, fr+(fr2-fr)*f, bk+(bk2-bk)*f
        a = radians(deg)
        c, s = cos(a), sin(a)
        square = 1/(abs(s)**2.4+abs(c)**2.4)**(1/2.4)
        return p.lerp(p2,f)+q.slerp(q2,f*f*(3-2*f))@V(((w+lift)*s*square,-((fr if c>0 else bk)+lift)*c*square,0))

    def apron(self, legs):
        """It hangs from his chest, and his thighs carry its lower half."""
        hip, q = self.position('Hips'), self.frame('Hips')
        knees = [self.position(side+'Leg') for side in SIDES]
        n, sheet = 18, []
        for k,wide in ((4.7,42),(4.2,56),(3.4,66),(2.5,72),(1.8,76),(1.2,78)):
            sheet.append([(self.at_skin(k,-wide+2*wide*j/n,1.6)) for j in range(n+1)])
        top = sheet[-1]
        for t in (.3,.6,.86,1.):
            row = []
            for j in range(n+1):
                u = j/n
                # each side goes with its own thigh, and the middle hangs between them
                ahead = [self.position(side+'UpLeg').lerp(knee,t*.98) for side,knee in zip(SIDES,knees)]
                base = ahead[0].lerp(ahead[1],u*u*(3-2*u))
                a = (u-.5)*2.5
                out = q@V((sin(a)*(11.6+2.6*t),-(10.4+2.4*t)*cos(a),0))
                hang = hip+q@V((sin(a)*14.6,-17.4*cos(a),0))-Z*(t*25)
                p = (base+out).lerp(hang,.3+.35*(1-abs(2*u-1)))
                p.z = max(.8,p.z)
                row.append(p)
            sheet.append(row)
        inner = [[p+q@Y*1.1 for p in row] for row in sheet]
        for row in inner:
            for p in row:
                p.z = max(.5,p.z)
        hide = Solid()
        hide.loft([[row[j] for row in sheet]+[row[j] for row in inner[::-1]] for j in range(n+1)],
                  lambda j,m:('guard' if m in (0,8) else 'lit' if j in (0,n-1) else 'lacquer' if m not in (4,) else 'guard') if m<len(sheet)-1 else 'bone' if m==len(sheet)-1 else 'seam')
        # studs of iron down both edges, and one plate over the belly
        for j in (2,n-2):
            for m in (1,3,6,8):
                p = sheet[m][j]
                out = (p-inner[m][j]).normalized()
                u, v = axes(out,Z)
                hide.profile(p,u,v,[(-.3,1.25,1.25),(.5,1.1,1.1),(.9,.5,.5)],['guard','bone'],n=8)
        self.articulated('Apron','Hips',hide)

    def gorget(self):
        """The hood goes down over his shoulders, quilted and thick: no neck is seen."""
        q, head = self.frame('Spine2'), self.frame('Head')
        neck, top = self.position('Neck'), self.position('Head')+head@self.skull
        cowl = Solid()
        cowl.profile(neck,q@X,q@Y,[(-6.4,12.6,10.8,.4),(-5.4,14.4,12.4,.4),(-3.4,13.4,11.8,.3),(-1,11.4,10.6),(1.4,9.6,9.6),(3.6,8,8.2)],['bone','cloth','clothlit','cloth','fold'],n=28)
        self.articulated('Cowl','Spine2',cowl)
        hood = Solid()
        # open ahead: its rim frames the black face
        rings = []
        for t,r,w in ((0,9.2,.0),(.06,10.3,.0),(.2,10.8,0.),(.42,10.9,0.),(.66,9.8,0.),(.86,7.2,0.),(1,2.6,0.)):
            rings.append([top+head@V((r*sin(a)*.95,-4.6+14.2*t+(.8 if t<.1 else 0),7.4+r*cos(a)*1.08+(1.2*t*(1 if cos(a)>0 else -1)))) for a in (tau*j/28 for j in range(28))])
        hood.loft(rings,lambda i,j:('bone','cloth','clothlit' if j%7==3 else 'cloth','cloth','fold','fold')[i])
        self.articulated('Hood','Head',hood)

    def arms(self):
        super().arms()

    def leg(self, side, leg):
        super().leg(side,leg)
        if side=='Left':
            self.apron(None)


def match():
    """A finger of slow match in his teeth. It hangs, and its end glows."""
    cord = Solid()
    path = [V((-1.6,-8.2,1.3)),V((-3.2,-11.2,1.5)),V((-4.4,-14.4,.4)),V((-5.2,-17.4,-1.4)),V((-5.6,-19.6,-1.2)),V((-5.8,-21.2,.4))]
    cord.cord(path,[1.05,1.1,1.1,1.1,1.1,1.],lambda i,j:'rope' if (i+j)%4 else 'ropedark',n=8)
    cord.cord([path[-1]+V((0,.4,-.5)),path[-1]+V((-.05,-.7,.9)),path[-1]+V((-.1,-1.2,2.2))],[1.5,2.,1.1],'mark',n=10)
    return cord


def mitts():
    """A closed hand in an iron mitten."""
    from parts import fist
    return fist()


def heavy_boot():
    shoe = Solid()
    shoe.profile(V(),X,Y,[(-5.4,4.5,8,3.),(-5.12,4.8,8.2,3.),(-4.1,4.7,8.1,3.),(-3.8,4.5,7.8,3.),(-2.2,4.5,7.2,2.6),(-1.6,4.4,6.8,2.3),(.6,4.2,4.9,.5),(2.4,4.3,4.9,.2),(3.4,4.5,5.1,.2)],
                 ['dark','sole','seam','guard','lit','lacquer','lacquer','bone'],bevel=.63)
    return shoe
