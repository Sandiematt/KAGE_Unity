"""Akari's head: a black face with a fine profile and sharp white eyes in a crimson rim, hair combed back to a high tie, straight hime bangs cut level over the
eyes, a lock before each ear, two pointed ribbon ears, and on the near (right) side of the tie a sakura blossom with two gold hairpin ribbons behind it and a
beaded tassel on a soft chain under it. The ponytail springs up from the tie, turns over and streams out behind her in long pointed locks.

Millimetres, upright: +X her left, -Y ahead, +Z up, the chin at 0. HEAD scales all of it: a small head makes her tall.
"""
from math import cos, degrees, pi, radians, sin, sqrt, tau
import numpy as np
from mathutils import Quaternion, Vector as V
from costume import X, Y, Z, smooth
from parts import Solid
from characters.akari_kit import blossom, disc, outline
from characters.kuroe_parts import keyed
from characters.raikon_parts import ANGLES, Shape, noise, panel, shine, stroke
from characters.sayo_parts import leaf, supple

HEAD = .92

# How far each height of her face stands out ahead of the middle of her head. A small straight nose, full lips and a neat chin.
PROFILE = [(0,3.5),(.2,4.4),(.48,4.9),(.85,5.05),(1.25,4.92),(1.55,4.98),(1.8,5.38),(2.05,5.60),(2.28,5.52),(2.46,5.26),(2.66,5.60),(2.9,5.90),(3.15,5.96),(3.42,5.82),
           (3.62,5.98),(3.86,6.46),(4.12,6.98),(4.4,7.36),(4.68,7.42),(4.95,7.22),(5.35,6.82),(5.9,6.42),(6.5,6.22),(7.1,6.24),(7.7,6.50),(8.6,6.76),(10.0,6.35),(11.6,4.8),(12.8,2.4)]
# The plane of her cheeks behind it, half her breadth, and how far back the head goes.
CHEEK = [(0,3.0,.60,2.7),(.3,3.7,1.08,2.2),(.75,4.2,1.52,1.5),(1.25,4.45,1.95,.7),(2.0,4.68,2.50,-.5),(3.1,5.0,3.22,-2.3),(4.0,5.35,3.90,-4.0),(5.2,5.70,4.34,-5.1),(6.5,5.78,4.36,-5.6),
         (7.7,6.0,4.35,-5.8),(9.9,5.8,4.35,-5.6),(11.6,4.4,3.6,-4.4),(12.8,2.2,1.8,-2.2)]
RIDGE = [(0,.5),(1.25,.45),(2.0,.40),(3.2,.34),(3.6,.23),(3.95,.17),(5.2,.15),(6.4,.22),(7.1,.55),(7.9,.8),(12.9,.8)]
SKULL, ROUND = V((0,.05,7.5)), V((5.75,7.25,7.35))      # the shell of her hair
TIE = V((0,8.0,11.4))                                   # where it is tied
OUT = V((0,.88,.47)).normalized()                       # the way it leaves the tie
HAIRLINE = [(0,9.6),(.6,9.4),(1.0,8.8),(1.3,8.0),(1.5,7.2),(1.68,5.2),(1.95,3.4),(2.3,2.2),(2.75,1.5),(pi,1.2)]
FLOWER = V((-4.9,6.6,11.6))                             # the middle of the blossom, on the near side of the tie
FACING = V((-.93,.02,.10)).normalized()                 # the way it looks


def skin(a, z, lift=0):
    """A point of her face, a radians round from the nose and z mm over the chin."""
    front, w, back = keyed(CHEEK,z)
    middle, deep = (front+back)/2, (front-back)/2
    out = (keyed(PROFILE,z)[0]-front)*2.718281828**(-(a/keyed(RIDGE,z)[0])**2)
    return V(((w+lift)*sin(a), -(middle+(deep+lift)*cos(a)+out), z))*HEAD


def eye_point(side):
    return skin(.70*side,5.9,.3)


def scalp(a, z, out=1.):
    """A point of the hair's shell, a radians round from the front."""
    up = max(-.98,min(.98,(z-SKULL.z)/ROUND.z))
    flat = sqrt(1-up*up)*out
    return SKULL+V((ROUND.x*flat*sin(a), -ROUND.y*flat*cos(a), ROUND.z*up))


def face():
    model = Solid()
    model.loft([[skin(a,z) for a in ANGLES] for z,_ in PROFILE],lambda i,j: 'face')
    eyes = Solid()
    # One long blade of an eye a side: the inner corner low by the nose, the outer one high. The rim is the same shape, a size larger.
    white = [(.20,4.98),(.36,5.62),(.62,6.30),(.94,6.82),(1.38,7.24),(1.16,6.34),(.92,5.62),(.62,5.12),(.38,4.92)]
    rim = [(.13,4.74),(.30,5.86),(.58,6.66),(.95,7.22),(1.58,7.72),(1.26,6.24),(.98,5.34),(.63,4.80),(.35,4.60)]
    for side in (-1,1):
        for shape,lift,paint in ((rim,.10,'lash'),(white,.24,'white')):
            mid, n, start = [sum(v)/len(shape) for v in zip(*shape)], len(shape), len(eyes.vertices)
            for share in (1.,.5):
                eyes.vertices += [skin((mid[0]+(a-mid[0])*share)*side,mid[1]+(z-mid[1])*share,lift) for a,z in shape]
            eyes.vertices.append(skin(mid[0]*side,mid[1],lift))
            for i in range(n):
                j = (i+1)%n
                eyes.faces += [(start+i,start+j,start+n+j,start+n+i),(start+n+i,start+n+j,start+2*n)]
                eyes.colors += [paint,paint]
    return model, eyes


# ---- the hair that is fixed to her head ------------------------------------------------------------------------------
def cap(model):
    """Combed back from the whole hairline to the tie, with a few broad lights along the comb."""
    count, steps = 60, 12
    top = (TIE-SKULL)
    top = V((top.x/ROUND.x,top.y/ROUND.y,top.z/ROUND.z)).normalized()
    ball = lambda p: V(((p.x-SKULL.x)/ROUND.x,(p.y-SKULL.y)/ROUND.y,(p.z-SKULL.z)/ROUND.z))
    rings = []
    for i in range(steps+1):
        t, ring = i/steps, []
        for k in range(count):
            a = (tau*k/count+pi)%tau-pi
            root = ball(scalp(a,keyed(HAIRLINE,abs(a))[0]))
            angle, axis = root.angle(top), root.cross(top)
            way = Quaternion(axis.normalized() if axis.length>1e-4 else X,angle*t*.94)@root
            furrow = (.035 if k%6==0 else 0)*sin(pi*min(1,t*1.1+.08))
            swell = .95+.07*sin(pi*min(1,t*1.02)*.5)**.7-furrow
            ring.append((SKULL+V((way.x*ROUND.x,way.y*ROUND.y,way.z*ROUND.z))*swell)*HEAD)
        rings.append(ring)
    model.loft(rings,lambda i,k: 'hairdark' if k%6==0 else 'hair')
    def lights():
        for k,first,last,wide in ((9,1,8,.42),(14,3,10,.50),(20,4,11,.42),(24,6,11,.34),(51,1,8,.42),(46,3,10,.50),(40,4,11,.42),(36,6,11,.34),(4,5,10,.40),(56,5,10,.40)):
            run = [rings[i][k]+(rings[i][k]-SKULL*HEAD).normalized()*.06 for i in range(first,last+1)]
            shine(model,run,wide,'hairwine',(rings[6][(k+1)%count]-rings[6][k-1]).normalized())
    model.drawn(0,lights)


def bangs(model):
    """Nine flat locks from the crown, cut in one level line just over her eyes. Each is wine with a dark side, so the cut reads as a comb of strands."""
    count = 9
    for k in range(count):
        middle = (k-(count-1)/2)*.355
        half, side = .172, abs(middle)
        low = 7.05+.10*(k%2)-.12*side               # the cut: dead level, but for a hair's breadth from lock to lock
        rings = []
        rows = [(15.0,.30,.90),(14.6,.62,1.0),(13.4,.88,1.06),(11.8,.98,1.10),(10.0,1.0,1.12),(8.4,1.0,1.12),(low,1.0,1.11)]
        for z,share,out in rows:
            a0, a1 = middle*(.55+.45*share)-half*share, middle*(.55+.45*share)+half*share
            outer = [scalp(a0+(a1-a0)*s,z,out-.022*abs(2*s-1)**2)*HEAD for s in (0,.3,.7,1)]
            inner = [scalp(a0+(a1-a0)*s,z,out-.10)*HEAD for s in (1,.5,0)]
            rings.append(outer+inner)
        dark = 0 if middle<=0 else 2
        def tone(i, j, dark=dark, k=k):
            if j>2:
                return 'hairdark'
            return 'hair' if j==dark or i<2 or (j==1 and i<3+k%2) else 'hairwine'
        model.loft(rings,tone)


def ear(model, side):
    """The shell of an ear, a dim line on the black."""
    at = lambda y,z: V((side*(4.62+.22*(z-5)*.4),y,z))*HEAD
    model.drawn(0,lambda: model.cord(smooth([at(.2,7.3),at(1.1,7.7),at(1.9,7.0),at(1.85,5.8),at(1.2,4.7),at(.55,4.25)]),[.10,.16,.2,.22,.22,.22,.22,.2,.18,.14,.08],'sumilit',n=6))


def ribbon_ear(model, root, tip, face, wide):
    """A stiff ribbon folded to a point: a crimson sheet with a dark fold inside it."""
    on = (tip-root)
    long, on = on.length, on.normalized()
    out = (face-on*face.dot(on)).normalized()
    across = on.cross(out)
    flat = Shape()
    shape = [(-wide*.62,0),(-wide,long*.30),(-wide*.62,long*.62),(0,long),(wide*.50,long*.60),(wide*.92,long*.26),(wide*.60,0)]
    panel(flat,shape,'crimsonlit',[('winedark',[(-wide*.06,0),(-wide*.24,long*.34),(-.02,long*.70),(wide*.46,long*.30),(wide*.38,0)])],cell=.9,lift=(-.42,.42),back=dict(crimsonlit='crimson'))
    start = len(model.vertices)
    model.vertices += [root+across*p.x+out*(-p.y-.05*p.x*p.x)+on*p.z for p in flat.vertices]
    model.faces += [tuple(start+i for i in f) for f in flat.faces]
    model.colors += flat.colors


def gold_ribbon(model, root, way, long, wide, face, curl):
    """A gold hairpin ribbon behind the blossom: straight, and cut slantwise at its end."""
    way = way.normalized()
    out = (face-way*face.dot(way)).normalized()
    across = way.cross(out)
    rings = []
    for i in range(7):
        t = i/6
        p = root+way*(long*t)+across*(curl*t*t)
        w = wide*(.62+.50*t)
        cut = .8*max(0,t-.99)*100
        rings.append([p+across*w+way*cut*.9+out*.16,p+across*w*.1+way*cut*.45+out*.20,p-across*w+out*.16,p-across*w-out*.16,p+across*w+way*cut*.9-out*.16])
    model.loft(rings,lambda i,j: ('gold','goldlit','golddark','golddark','golddark')[j] if i else 'golddark')


def flower(model):
    """The big blossom: cupped petals with a crimson heart, a gold star of stamens and a bead."""
    flat, r = Shape(), 4.15
    panel(flat,outline(0,0,r,90),'sakura',blossom(0,0,r,90)[5:10],cell=.8,lift=(-.18,.26),back=dict(sakura='sakuradeep'))
    def fine():
        for k in range(5):
            a = radians(90+72*k)
            for d in (0,):
                p = [(r*q*cos(a+d),r*q*sin(a+d)) for q in (.10,.30,.50)]
                stroke(flat,p,[.13,.12,.10],'gold',lift=.30,thick=.16)
                panel(flat,disc(p[-1][0],p[-1][1],.27,8),'pollen',cell=.5,lift=(.3,.52))
            a += radians(36)
            # The line where two petals meet.
            stroke(flat,[(r*q*cos(a),r*q*sin(a)) for q in (.24,.42,.60)],[.10,.09,.03],'sakuradeep',lift=.27,thick=.05)
    flat.drawn(0,fine)
    flat.profile(V((0,-.42,0)),X,Z,[(-.3,.66,.66),(.15,.62,.62),(.42,.34,.34)],['gold','goldlit'],n=12)
    up = (Z-FACING*Z.dot(FACING)).normalized()
    side = up.cross(FACING)
    start = len(model.vertices)
    for p in flat.vertices:
        far = sqrt(p.x*p.x+p.z*p.z)/r
        model.vertices.append((FLOWER+side*p.x+up*p.z+FACING*(-p.y+.95*far**2-.2))*HEAD)
    model.faces += [tuple(start+i for i in f) for f in flat.faces]
    model.colors += flat.colors
    model.marks += [(a+start,b+start,w) for a,b,w in flat.marks]


def hair():
    model = Shape()
    cap(model)
    bangs(model)
    for side in (-1,1):
        ear(model,side)
    # A crimson cord round the root of the tail.
    deep = OUT.cross(X)
    model.profile(TIE*HEAD,X,deep,[(-1.2,2.7,2.7),(-.2,2.1,2.1),(-.1,2.45,2.45),(.55,2.5,2.5),(.65,2.1,2.1),(1.3,1.9,1.9)],['hair','crimson','crimson','crimson','hair'],n=20)
    # The near ear leans back and the far one ahead, as the painting has them, and both stand out to their sides.
    ribbon_ear(model,V((-2.6,5.2,14.0))*HEAD,V((-5.2,9.2,21.0))*HEAD,V((-.8,-.6,.2)),1.5)
    ribbon_ear(model,V((2.4,.6,14.3))*HEAD,V((5.1,-1.1,21.4))*HEAD,V((-.75,-.65,.2)),1.7)
    gold_ribbon(model,(FLOWER+V((1.1,1.4,1.4)))*HEAD,V((-.10,.99,.12)),9.6,.72,V((-1,0,.1)),-.3)
    gold_ribbon(model,(FLOWER+V((1.4,1.2,2.2)))*HEAD,V((-.10,.82,.55)),8.2,.66,V((-1,0,.1)),.3)
    flower(model)
    return model


TASSEL = [0,.9,1.8,2.7,4.3,6.2,8.2]        # the knots of its chain, mm under the blossom


class Head:
    """Mixin of AkariCostume."""
    def head_build(self):
        model = hair()
        self.share(self.parts['Hair'],model.ink)
        # A dull line of light along brow, nose, lips, chin and jaw, so that her profile reads on a dark sky. It fades out behind the ear and under the hair.
        mask = self.parts['Mask']
        hull = mask.modifiers['Ink contour']
        self.materials[self.paint['rose']].use_backface_culling = True
        hull.material_offset, hull.thickness = 1, -.32*self.ink        # 'rose' has the slot after 'face'
        at = [(v.co-self.skull)/HEAD for v in mask.data.vertices]
        self.share(mask,np.array([round(min(1,max(0,(1.2-p.y-1.6*max(0,p.z-2.7)*.45)/2.2))*min(1,max(0,(8.4-p.z)/.9)),1) for p in at]))
        for name in ('Mask','Hair'):
            mesh = self.parts[name].data
            mesh.polygons.foreach_set('use_smooth',[True]*len(mesh.polygons))
        self.parts['Hair'].data.set_sharp_from_angle(angle=radians(40))

    def head_step(self, frame, travel, speed, spin, draw):
        q = self.frame('Head')
        base = self.position('Head')+q@self.skull
        self.ponytail(frame,travel,speed,spin,draw,q,base)
        self.sidelocks(travel,speed,draw,q,base)
        self.tassel(frame,travel,speed,spin,draw,q,base)

    def head_draw(self, frame):
        pass

    # ---- the ponytail ----
    LONG = 54.
    # The line of each of its three cords: degrees up from straight behind her, from the tie to the ends. The first stays high and streams, the last falls.
    CORDS = (dict(calm=[(0,60),(.04,34),(.09,-6),(.17,-30),(.34,-38),(.56,-30),(.76,-50),(1,-104)], reach=.86, spread=-1),
             dict(calm=[(0,62),(.04,30),(.09,-20),(.17,-54),(.34,-66),(.56,-52),(.76,-54),(1,-90)], reach=1., spread=0),
             dict(calm=[(0,64),(.04,26),(.09,-36),(.17,-78),(.34,-92),(.56,-76),(.76,-56),(1,-64)], reach=.98, spread=1))

    def ponytail(self, frame, travel, speed, spin, draw, q, base):
        """Three cords carry it: up out of the tie, over, and out behind her. Between them lies one dark body, and on it long locks that part at their ends."""
        root = base+q@((TIE+OUT*.9)*HEAD)
        up, back, side = q@Z, q@Y, q@X
        flat = self.astern(back,up)
        hang = min(1,max(0,(up.z-.1)/.5))
        s = min(1,abs(self.strength))
        links, low = 13, 1.2+2.2*(1-hang)
        bodies = [(self.position('Spine1')+travel,self.position('Neck')+travel,6.4),(self.position('LeftArm')+travel,self.position('RightArm')+travel,3.6),
                  (base+q@V((0,.4,3))+travel,base+q@V((0,.2,8.5))+travel,5.6)]
        cords = []
        for c,line in enumerate(self.CORDS):
            step, phase = self.LONG*line['reach']/links, c*.7
            guide, last = [root+travel], (q@OUT).normalized()
            for i in range(links):
                t = (i+.5)/links
                calm = keyed(line['calm'],t)[0]*hang+(19*sin(7.4*t+.8+phase*.35)-6+(c-1)*-7)*(1-hang)
                storm = keyed([(0,60),(.10,30),(.25,8),(.6,-6),(1,2)],t)[0]-(c-1)*13*min(1,t*2)
                angle = calm+(storm-calm)*s**.8+degrees(self.flutter)*.55*(.2+t)*self.wave(frame,.3,phase-5*t)+28*speed*t+14*spin*t
                a = radians(angle)
                world, own = flat*cos(a)+Z*sin(a), back*cos(a)+up*sin(a)
                aim = own.lerp(world,min(1,.25+1.6*t))+side*(line['spread']*.05*(1-t))
                aim, most = aim.normalized(), radians(16 if i==0 else 30)
                far = last.angle(aim)
                if far>most:
                    aim = last.slerp(aim,most/far,aim)
                last = aim
                guide.append(guide[-1]+aim*step)
            strand = self.solve(f'Hair {c}',guide,V((0,.03+.14*speed,-.03+.12*spin)),.13,.84,bodies,low)
            strand = supple(strand,(q@OUT).normalized(),26,34,step,low)
            if not self.tween:
                self.chains[f'Hair {c}'].p[:] = [p.copy() for p in strand]
            cords.append(strand)
        if not draw:
            return
        cords = [np.array([tuple(p-travel) for p in smooth(smooth(cord))]) for cord in cords]
        n = len(cords[0])
        middle = cords[1]
        along = np.gradient(middle,axis=0)
        along /= np.maximum(1e-6,np.linalg.norm(along,axis=1,keepdims=True))
        # The tail is flat, and its broad side is her side: across runs from the low cord to the high one, deep toward her right.
        across = np.empty_like(along)
        now = np.array(tuple(up))
        for i in range(n):
            u = np.cross(np.array(tuple(side)),along[i])*-1
            u = u if np.linalg.norm(u)>.2 else now
            u = u-along[i]*(u@along[i])
            u /= max(1e-6,np.linalg.norm(u))
            now = u if u@now>=0 or i==0 else -u
            across[i] = now
        if across[2]@np.array(tuple(up))<0 and hang>.5:
            across = -across
        deep = np.cross(along,across)
        if deep[2]@np.array(tuple(side))>0:
            deep = -deep

        def read(run, t):
            u = min(max(t,0),1)*(n-1)
            i = min(n-2,int(u))
            return run[i]+(run[i+1]-run[i])*(u-i)

        girth = lambda t: keyed([(0,1.7),(.05,2.4),(.12,2.9),(.25,2.9),(.5,2.3),(.8,1.3),(1,.4)],t)[0]
        def place(s, t, lift=0., curl=0.):
            """A point of the tail: s from -1 (its high edge) to 1 (its low one), t along it, lift toward us."""
            a, m, b = read(cords[0],t), read(middle,t), read(cords[2],t)
            p = m+(a-m)*max(0,-s)+(b-m)*max(0,s)
            return p-read(across,t)*(s*girth(t)*.9+curl)+read(deep,t)*lift

        tail = Shape()
        # The dark body between the cords.
        rings, count = [], 16
        for i in range(17):
            t = i/16*.70
            g = girth(t)*(1 if i<16 else .2)
            ring = []
            for k in range(count):
                a = tau*k/count
                ring.append(V(place(cos(a)*(1 if i<16 else .3)*(1-.25*t),t,sin(a)*g*.62)))
            rings.append(ring)
        tail.loft(rings,lambda i,j: 'hair')
        # The locks, each to its own point: (place across at its root and at its end, where it starts and ends, half breadth, how far toward us, curl of the tip).
        locks = ((-.95,-1.55,.05,1.00,2.0,.30,2.6),(-.60,-.80,.05,.84,2.3,.85,-1.6),(-.20,-.25,.06,1.00,2.4,1.10,2.2),(.25,.50,.05,.80,2.4,.95,-2.0),(.60,.95,.05,1.00,2.3,.70,2.4),(.95,1.75,.06,.74,1.9,.25,-2.4),
                 (-.75,-1.15,.08,.70,1.8,-.80,1.8),(-.05,.20,.06,.92,2.3,-1.0,-1.8),(.55,.95,.06,.88,2.0,-.85,1.6))
        for k,(s0,s1,t0,t1,wide,lift,curl) in enumerate(locks):
            path = []
            for j in range(15):
                f = j/14
                path.append(V(place(s0+(s1-s0)*f**1.3,t0+(t1-t0)*f,lift*girth(t0+(t1-t0)*f)*.62*(1-.5*f),curl*max(0,f-.5)**2*7)))
            path = smooth(path)
            m = len(path)
            widths = [wide*keyed([(0,.45),(.10,.85),(.30,1.08),(.52,.92),(.72,.60),(.88,.27),(1,.01)],j/(m-1))[0] for j in range(m)]
            leaf(tail,path,widths,V(across[n//2]),'hair',.34)
        # The lights: long wine blades that lie on the locks, on both sides of her.
        def lights():
            for face in (1,-1):
                for s0,s1,t0,t1,wide,paint in ((-.90,-1.38,.08,.90,1.05,'hairwine'),(-.44,-.66,.14,.74,1.25,'hairwine'),(-.02,-.12,.10,.52,.85,'hairlit'),(-.10,-.16,.46,.93,1.10,'hairwine'),(.42,.60,.20,.72,1.35,'hairwine'),
                                               (.72,.92,.42,.92,1.05,'hairlit'),(.92,1.50,.14,.66,.85,'hairwine')):
                    path = []
                    for j in range(13):
                        f = j/12
                        t = t0+(t1-t0)*f
                        s = s0+(s1-s0)*f
                        path.append(V(place(s,t,face*(girth(t)*.62*1.16*sqrt(max(.12,1-min(1,abs(s))**2*.8))+.55))))
                    path = smooth(path)
                    m = len(path)
                    leaf(tail,path,[wide*keyed([(0,.02),(.18,.55),(.45,1.0),(.72,.75),(1,.02)],j/(m-1))[0] for j in range(m)],V(across[n//2]),paint,.22)
        tail.drawn(0,lights)
        self.lay('Ponytail','Head',self.on_deck(np.array([tuple(p) for p in tail.vertices])),tail)

    # ---- what hangs ----
    def sidelocks(self, travel, speed, draw, q, base):
        """A thin lock before each ear, from under the bangs to below her jaw."""
        for name,flip,long in (('right',-1,1.),('left',1,.92)):
            spots = [scalp(1.62*flip,8.6,1.03)*HEAD,scalp(1.66*flip,6.6,1.03)*HEAD,scalp(1.66*flip,4.6,1.04)*HEAD]
            tip = spots[-1]+V((-.5*flip,-.6,-5.2*long))
            guide = [base+travel+q@p for p in [*spots,spots[-1].lerp(tip,.5),tip]]
            path = self.solve('Sidelock '+name,guide,V((0,.08+speed*.3,0)),.45,.62)
            if draw:
                lock = Shape()
                fine = smooth(smooth([p-travel for p in path]))
                n = len(fine)
                leaf(lock,fine,[.62*keyed([(0,.5),(.2,.9),(.5,1.0),(.75,.7),(1,.03)],i/(n-1))[0] for i in range(n)],q@Y,lambda i,j: 'hairwine' if j in (1,2,5,6) else 'hair',.45)
                self.articulated('Sidelock '+name,'Head',lock)

    def tassel(self, frame, travel, speed, spin, draw, q, base):
        """Two gold beads, a gold bell and a pink tassel on a chain under the blossom. It hangs plumb, and swings after her."""
        top = base+q@((FLOWER+FACING*.5+V((0,0,-3.5)))*HEAD)
        down = (-Z).lerp(q@-Z,.15).normalized()
        lean = Y*(self.lean*.5+self.flutter*.5*self.wave(frame,.4,.8))
        guide = [top+travel+(down+lean*(d/8)).normalized()*d for d in TASSEL]
        head = [(base+q@V((0,.2,2))+travel,base+q@V((0,.2,8))+travel,5.4)]
        path = self.solve('Hair tassel',guide,V((0,.05+.3*speed,-.10+.1*spin)),.10,.80,head)
        if not draw:
            return
        path = [p-travel for p in path]
        # Toward us, clear of the hair and the shoulder.
        near = q@X*-1.0
        p = [a+near*.6 for a in path]
        solid = Shape()
        solid.cord([p[0],p[1]],.22,'golddark',n=6)
        def strung(a, b, stations, tones, n=14):
            on = (b-a).normalized()
            u = (q@Y-on*on.dot(q@Y)).normalized()
            v = on.cross(u)
            long = (b-a).length
            solid.profile(a,u,v,[(h*long,w,w) for h,w in stations],tones,n=n)
        ball = [(.0,.25),(.12,.62),(.35,.92),(.62,.92),(.88,.60),(1.0,.25)]
        strung(p[1]-(p[2]-p[1])*.25,p[2]+(p[2]-p[1])*.2,ball,['gold','goldlit','gold','gold','golddark'])
        strung(p[2]+(p[3]-p[2])*.1,p[3]+(p[3]-p[2])*.05,[(h,w*.76) for h,w in ball],['gold','goldlit','gold','gold','golddark'])
        strung(p[3],p[4],[(0,.40),(.25,.62),(.85,1.02),(1.0,1.02),(1.01,.8)],['goldlit','gold','golddark','golddark'])
        # The threads: a pleated bell that opens downward.
        rings, m = [], 14
        ends = [(p[4],.86),(p[4].lerp(p[5],.5),1.02),(p[5],1.18),(p[5].lerp(p[6],.6),1.32),(p[6],1.44),(p[6]-(p[6]-p[5])*.12,.5)]
        for i,(c,w) in enumerate(ends):
            on = (p[6]-p[4]).normalized()
            u = (q@Y-on*on.dot(q@Y)).normalized()
            v = on.cross(u)
            rings.append([c+(u*cos(tau*k/m)+v*sin(tau*k/m))*(w*(1 if k%2 else .84)) for k in range(m)])
        solid.loft(rings,lambda i,j: 'crimson' if j%4 in (1,) or i==4 else 'pink')
        self.articulated('Hair tassel','Head',solid)
