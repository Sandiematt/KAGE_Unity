"""Mugen Armor (Legendary): an eclipse made into armour.

One great guard on the near shoulder, a crescent moon round a black disc with a burning rim. From under it falls a mantle torn by lightning,
dark outside and bright violet inside. Everything else is jagged and heavy: a slanting sash of plates, claws on the forearms, fangs at the waist
and over the shins. mm, in each joint's upright frame: +x his left, -y ahead, +z up. Shapes in the picture plane are (ahead, up).
"""
from gearkit import *
from math import atan2, sqrt

PAINT = dict(
    ink='#17111f', inklit='#2c2139', inkdeep='#0c0912',                 # black lacquer with violet in it
    plate='#4b3363', platelit='#89669a', platelow='#34224a', platedeep='#20182f',         # the violet plates
    coat='#463058', coatlit='#6b4a86', coatdeep='#20182f',              # the mantle outside
    lining='#9a45d6', liningdeep='#5a2490',                             # and inside
    glow='#da76ff', hot='#ffe6ff', void='#050308',                      # the eclipse
    gold='#e5a54c', golddeep='#9c6428')
RIM = '#c98bff'

AT = {k:V(v) for k,v in BIND.items()}          # where the joints are in bind space, mm from the hips


# ---- shapes ----------------------------------------------------------------
def turned(points):
    """Counter-clockwise."""
    area = sum(a[0]*b[1]-b[0]*a[1] for a,b in zip(points,points[1:]+points[:1]))
    return list(points) if area>0 else list(points)[::-1]


def inset(points, width):
    """A closed outline pulled in by width, mitres clipped. The points run counter-clockwise."""
    out = []
    for i,p in enumerate(points):
        a, b = points[i-1], points[(i+1)%len(points)]
        n = []
        for u,v in ((a,p),(p,b)):
            dx, dy = v[0]-u[0], v[1]-u[1]
            d = hypot(dx,dy) or 1
            n.append((-dy/d,dx/d))
        mx, my = n[0][0]+n[1][0], n[0][1]+n[1][1]
        d = hypot(mx,my)
        if d<.05:
            mx, my, d = *n[0], 1
        mx, my = mx/d, my/d
        k = width/max(.38,mx*n[0][0]+my*n[0][1])
        out.append((p[0]+mx*k,p[1]+my*k))
    return out


def arc(cx, cy, r, a, b, n):
    """Points on a circle from a to b degrees, 0 ahead, counter-clockwise up."""
    return [(cx+r*cos(radians(a+(b-a)*i/n)),cy+r*sin(radians(a+(b-a)*i/n))) for i in range(n+1)]


def plate(s, outline, at, core=None, thick=1., bevel=.9, rise=.4, face='plate', lit='platelit^', side='platedeep', back='inkdeep', trim=None, band=.7, low='platelow', light=(-.5,.85)):
    """A closed plate over the surface at(p, q, relief). outline is star-shaped about core.

    Its bevel is light on the edges that look toward light, a direction in the outline (up and to the rear), and low on the others. trim is a line inside it."""
    o = turned(outline)
    c = core or (sum(p for p,_ in o)/len(o),sum(q for _,q in o)/len(o))
    near = lambda pts,k: [(c[0]+(p-c[0])*k,c[1]+(q-c[1])*k) for p,q in pts]
    top = inset(o,bevel)
    rings = [(near(o,.05),0),(near(o,.985),0),(o,thick*.45),(top,thick)]
    edges = [(b[1]-a[1],a[0]-b[0]) for a,b in zip(o,o[1:]+o[:1])]
    bright = [e[0]*light[0]+e[1]*light[1]>-.12*hypot(*e) for e in edges]
    tones = [back,side,None]
    if trim:
        line = inset(o,bevel+band)
        rings.append((line,thick+.02))
        tones.append(trim)
        top = line
    rings += [(near(top,.5),thick+rise*.8),(near(top,.05),thick+rise)]
    tones += [face,face]
    s.loft([[at(p,q,r) for p,q in ring] for ring,r in rings],lambda i,j: tones[i] or (lit if bright[j] else low))
    return s


def flipped(solid, new):
    """The same solid on his other side: x changes sign, and with it the winding."""
    new.vertices = [V((-p.x,p.y,p.z)) for p in solid.vertices]
    new.faces = [tuple(reversed(f)) for f in solid.faces]
    new.colors = list(solid.colors)
    return new


# ---- the trunk -------------------------------------------------------------
# Height over Spine1, half width, front, back.
TRUNK = [(-5.2,6.9,6.9,6.9),(-3.4,6.6,6.7,6.7),(-.6,7.0,7.3,7.2),(2.8,7.5,8.0,7.9),(6.0,7.7,8.1,8.2),(8.6,7.0,6.9,7.9),(10.6,5.6,5.0,6.6)]


FACING, FLAT = (-sin(radians(40)),-cos(radians(40))), 5.7        # the way that side looks, and how far the flat of it stands from the spine


def trunk(a, h, r=0):
    """A point of the cuirass: a is the angle from straight ahead (negative on the near side), h the height over Spine1, r mm off it. From the hips."""
    k = max(0,min(len(TRUNK)-2,next((i for i in range(len(TRUNK)-1) if h<=TRUNK[i+1][0]),len(TRUNK)-2)))
    (h0,*p),(h1,*q) = TRUNK[k],TRUNK[k+1]
    f = (h-h0)/(h1-h0)
    w, front, back = (u+(v-u)*f for u,v in zip(p,q))
    d = front if cos(a)>0 else back
    keel = .9*max(0,1-abs(a)/.42) if cos(a)>0 else 0
    x, y = (w+r)*sin(a), -(d+r+keel)*cos(a)
    # In idle, guard and parry this side of the chest looks at the camera, and his blade passes only 9.5 mm before him: there the plate is cut flat.
    past = x*FACING[0]+y*FACING[1]-(FLAT+.5*r)
    if past>0:
        x, y = x-FACING[0]*past, y-FACING[1]*past
    return AT['Spine1']+V((x,y-.16*h,h))


def spine(p):
    """How far a point of the trunk follows Spine2 rather than Spine1."""
    return max(0,min(1,(p.z-9.6)/5.9))


TRUNKED = {'Spine1':lambda p: 1-spine(p), 'Spine2':spine}


def cuirass(g):
    do = g.solid()
    n = 20
    ring = lambda h,r: [trunk(tau*(j+.5)/n,h,r) for j in range(n)]
    # Three black lames round the belly, each with a lip over the next.
    for i in range(3):
        h = -4.2+1.7*i
        do.loft([ring(h,-.9),ring(h,.05+.1*i),ring(h+.5,.42+.1*i),ring(h+1.65,.3+.1*i),ring(h+2.05,-.05+.1*i),ring(h+2.1,-.9)],
                ['inkdeep','inklit','ink','inklit^','inkdeep'])
    # The chest: broad violet planes, dark under the arms, and a keel.
    def tone(i, j):
        a = abs((j+1)*360/n-180)       # 180 straight ahead, 0 behind
        if i in (0,4):
            return 'inkdeep'
        if i==1:
            return 'platelit^'
        if i==3:
            return 'platelit^'
        return 'plate' if a>70 else 'platedeep'
    do.loft([ring(.7,-.9),ring(.6,.7),ring(1.1,1.05),ring(7.3,.75),ring(8.0,.2),ring(8.1,-.9)],tone)
    g.skin('Do',do,TRUNKED)
    # The slanting sash: five plates from under the great guard to the front of the belt, each over the next one down.
    sash = g.solid()
    count = 6
    for i in range(1,count):            # the first would lie under the guard and come through the eclipse
        t = i/(count-1)
        a, h = radians(-112+128*t), 7.0-10.4*t
        ra, rh = radians(128)*7.9, -10.4      # mm along the band for t 0 to 1
        d = hypot(ra,rh)
        ux, uz = ra/d, rh/d
        def at(p, q, r):
            x, z = p*ux-q*uz, p*uz+q*ux       # p down the band, q across it
            return trunk(a+x/7.9,h+z,1.25+.5*(1-t)+r-.13*p)
        plate(sash,[(-2.0,-2.5),(1.1,-2.5),(3.1,0),(1.1,2.5),(-2.0,2.5)],at,(0,0),thick=.8,bevel=.62,rise=.25,face='coatlit',trim=None)
        if i>1:         # the pin of the uppermost would stand through the eclipse
            sash.loft([[at(-.1+r*cos(tau*k/6),r*sin(tau*k/6),o) for k in range(6)] for r,o in ((.62,.6),(.62,1.3),(.3,1.55))],['golddeep','gold'])
    g.skin('Sash',sash,TRUNKED)


def collar(g):
    """Two pointed blades that stand behind the scarf, swept back, bright inside. Their tips draw away from the camera, so that none comes before his head."""
    # Turned with his chest they would stand before the scarf when he shows his back: they keep most of the profile his head has.
    g.bone('Collar',at='Neck',turn=('Spine2','Head',.8))
    for side in (-1,1):
        s = g.solid()
        def at(p, q, r):
            # p round the neck in tens of degrees from straight ahead, q up the blade
            a, wide = radians(10*p), 6.4+.8*q+r
            return V((side*min(6.4+r,wide)*sin(a)*(1-.06*max(0,q))+.3*max(0,q),-wide*cos(a),-2.2+.78*q))
        plate(s,[(12.6,-2),(17.8,-2),(17.6,2.4),(16.4,11.6),(14.0,5.2),(12.2,1.6)],at,(15.1,1.6),thick=.75,bevel=.42,rise=.1,back='lining',light=(.4,.8))
        g.rigid('Collar '+('R' if side<0 else 'L'),'Collar',s,line=.5)


# ---- shoulders -------------------------------------------------------------
# The great guard has to show its eclipse to the camera in every stance, and his chest turns up to 60 degrees to either side: it takes most of its turn from
# his head, which stays in profile, looks a little ahead, and rises with the arm by a quarter.
LEAN, LOOK, HEAD, LIFTED = radians(-3), radians(22), .72, .25
def leaning(v):
    x, y, z = v[0]*cos(LEAN)+v[2]*sin(LEAN), v[1], v[2]*cos(LEAN)-v[0]*sin(LEAN)
    return V((x*cos(LOOK)-y*sin(LOOK),y*cos(LOOK)+x*sin(LOOK),z))
AHEAD, UPWARD, OUT = leaning((0,-1,0)), leaning((0,0,1)), leaning((-1,0,0))
# A C round the disc, open ahead: a horn up behind his neck, a fang behind the shoulder, a short point below.
CRESCENT = [(4.6,-8.2),(4.9,-4.6),(6.0,-2.2),(6.2,.8),(5.2,3.6),(3.0,5.6),(.2,6.3),(-2.8,6.5),(-6.0,7.4),(-14.0,10.4),(-10.8,5.4),(-9.3,3.2),(-14.2,-1.0),(-8.9,-2.6),
            (-7.8,-4.4),(-5.8,-6.2),(-2.5,-7.2),(.6,-7.8)]


def over_shoulder(depth, back=2.4):
    def at(p, q, r):
        bend = max(0,p)**2/60+(q*q/150 if q>0 else q*q/70)
        return AHEAD*(p-back)+UPWARD*(q+.6)+OUT*(depth+r-bend)
    return at


def eclipse(g):
    g.bone('SodeR',at='RightArm',turn=('Spine2','Head',HEAD))
    g.bone('LiftR',at='RightArm',turn=('Spine2','RightArm',.8))
    s = g.solid()
    at = over_shoulder(4.0)        # no nearer: raised to a parry, his blade passes 5.9 mm before the shoulder
    # The crescent moon.
    plate(s,CRESCENT,at,(0,0),thick=1.,bevel=1.15,rise=0,face='plate',lit='platelit^',side='platedeep')
    # The black sun in its arms: a thin gold ring, the burning rim, thick on the side of the moon, and nothing inside.
    def circle(r, h, shift=0, n=32):
        return [at(shift+r*cos(tau*k/n),shift+r*sin(tau*k/n),h) for k in range(n)]
    s.loft([circle(6.0,.4),circle(6.0,1.2),circle(5.65,1.4),circle(5.5,1.2),circle(5.45,1.5),circle(4.62,1.52,.30),circle(4.42,1.52,.42),circle(.2,1.6,.42)],
           ['golddeep','gold^','void','golddeep','glow*','hot!','void!'])
    g.skin('Eclipse guard',s.translate(AT['RightArm']),{'SodeR':1-LIFTED,'LiftR':LIFTED})
    # The far shoulder has one small pointed plate over a dark one.
    g.bone('SodeL',at='LeftArm',turn=('Spine2','LeftArm',.6))
    small = g.solid()
    for k,(depth,shape) in enumerate(((3.2,[(-4.4,-3),(-5.2,-6.2),(-1.6,-9.8),(3.4,-6.6),(4.2,-2.6)]),
                                      (3.7,[(-5.2,1.8),(-6.6,-1.4),(-4.4,-4.6),(-.6,-7.0),(4.2,-4.4),(5.4,-1.0),(4.0,1.6),(0,2.8)]))):
        plate(small,shape,over_shoulder(depth),(0,-1.2 if k else -5.4),thick=1.,bevel=.9,rise=.3,face='plate' if k else 'ink',
              lit='platelit^' if k else 'inklit^',side='platedeep' if k else 'inkdeep')
    g.rigid('Far guard','SodeL',flipped(small,g.solid()))


def lames(g):
    """Two saw-edged lames round each upper arm, over the sleeve. They hang between the shoulder and the elbow as the drawing has it, which is nearer the
    camera than the bone when that hand leads."""
    g.bone('ElbowR',at='RightForeArm',turn=('RightArm','RightArm',0))
    s = g.solid()
    a, b = AT['RightArm'], AT['RightForeArm']
    length, axis, ahead, out = limb(a,b,V((0,-1,0)))
    if out.x>0:
        out = -out
    n = 16
    for k,(top,low,r0,r1) in enumerate(((.62,1.0,4.3,4.85),(.50,.84,4.05,4.5))):
        def ring(t, r, cut=0):
            return [a+axis*(length*(t+(cut if j%4==0 else -cut*.7 if j%4==2 else 0)))-V((0,0,.5))*t
                    +ahead*(r*cos(tau*j/n))+out*(r*sin(tau*j/n)) for j in range(n)]
        s.loft([ring(top,r0-1.2),ring(top,r0),ring(low-.20,r1,.13),ring(low-.08,r1+.1,.13),ring(low-.08,r1-.9,.13)],
               ['inkdeep','ink' if k==0 else 'platedeep','inklit' if k==0 else 'platelit','inkdeep'])
    along = lambda p: max(0,min(1,(p-a).dot(axis)/length))
    g.skin('Arm lames R',s,{'RightArm':lambda p: 1-along(p),'ElbowR':along},line=.55)
    g.mirror('Arm lames R','Arm lames L')


# ---- limbs -----------------------------------------------------------------
def limb(a, b, ahead):
    """A frame along a limb in its joint's upright frame: length, axis, across (toward ahead), out."""
    d = b-a
    axis = d.normalized()
    across = (ahead-axis*ahead.dot(axis)).normalized()
    return d.length, axis, across, across.cross(axis)


def kote(g):
    """A black tube from the sleeve to the wrist, a violet splint outside it, and three claws on the side of the elbow."""
    length, axis, ahead, out = limb(AT['RightForeArm'],AT['RightHand'],V((0,-1,0)))
    if out.x>0:
        out = -out
    s = g.solid()
    spot = lambda t,f,o: axis*t+ahead*f+out*o
    s.loft([[spot(t,r*cos(tau*k/10),r*sin(tau*k/10)) for k in range(10)] for t,r in
            ((.8,2.5),(1.0,3.0),(2.0,3.05),(8.2,2.45),(8.5,2.85),(9.8,2.8),(10.1,2.3))],
           ['inkdeep','inklit^','ink','inkdeep','coatlit','platedeep'])
    # The splint: a long blade down the outside, its point over the back of the hand.
    def over(p, q, r):
        return spot(q,p,2.35-.02*q-p*p/9+r)
    plate(s,[(-2.2,1.0),(-2.4,6.5),(-1.7,10.4),(.3,13.6),(1.9,10.0),(2.3,5.8),(1.9,1.0)],over,(0,6.5),thick=.8,bevel=.65,rise=.15,face='plate',light=(-.5,-.85))
    # Claws. Each a flat blade in the plane of the limb, rooted in the tube and swept toward the elbow.
    for t,reach,back in ((8.4,3.2,2.4),(5.6,3.9,3.6),(2.8,4.4,4.8)):
        def fin(p, q, r):
            return spot(t+p,-1.5-q,r-.55)
        plate(s,[(1.4,0),(-1.6,0),(-1.9,reach*.42),(-back,reach),(-.2,reach*.62),(1.2,reach*.3)],fin,(-.3,reach*.28),thick=1.1,bevel=.45,rise=.1,
              face='platelit',lit='platelit^',side='plate',back='plate')
    # The drawing may bring his hand nearer the camera than the bone: the kote is hung between the elbow and the drawn wrist.
    g.bone('WristR',at='RightHand',turn=('RightForeArm','RightForeArm',0))
    along = lambda p: max(0,min(1,(p-AT['RightForeArm']).dot(axis)/length))
    g.skin('Kote R',s.translate(AT['RightForeArm']),{'RightForeArm':lambda p: 1-along(p),'WristR':along},line=.55)
    g.mirror('Kote R','Kote L')


def suneate(g):
    """A shell round the shin from the boot to the band of the hakama. Its top is a row of teeth, the highest in front."""
    # The drawn shin hangs straight down in its joint's frame (CONTRACT.md, section 3), as long as from the knee to the foot.
    length, axis, ahead, out = limb(V((0,0,0)),V((0,0,-(AT['RightFoot']-AT['RightLeg']).length)),V((0,-1,0)))
    if out.x>0:
        out = -out
    s = g.solid()
    spot = lambda t,f,o: axis*(t*length)+ahead*f+out*o
    n = 12
    def ring(t, f, o, shift=0):
        return [spot(t,shift+f*cos(tau*(k+.5)/n),(o+.5)*sin(tau*(k+.5)/n)) for k in range(n)]
    s.loft([ring(.91,2.3,2.3,.1),ring(.905,3.0,3.0,.2),ring(.87,3.2,3.2,.2),ring(.84,2.9,2.9,.2),ring(.60,3.5,3.4,.3),ring(.54,4.4,4.4,.2),ring(.5,4.6,4.6,.2),ring(.48,3.6,3.6,.2)],
           ['inkdeep','platelit^','inkdeep','ink','inklit','platelit^','inkdeep'])
    # The teeth: front, near side, back, and the same on the inner side, which the far leg shows.
    for turn,high,wide in ((0,.10,2.6),(-58,.24,2.3),(-118,.33,2.1),(58,.24,2.3),(118,.33,2.1),(180,.36,2.0)):
        c, d = cos(radians(turn)), sin(radians(turn))
        def tooth(p, q, r):
            rad = 4.3+r-p*p/14-.16*q
            return axis*(.62*length-q)+ahead*(.2+c*rad-d*p)+out*(-d*rad-c*p)
        tall = (.62-high)*length
        plate(s,[(-wide,0),(wide,0),(wide*.92,tall*.42),(wide*.1,tall),(-wide,tall*.36)],tooth,(0,tall*.3),thick=.8,bevel=.7,rise=.25,face='plate')
    g.rigid('Suneate R','RightLeg',s,line=.55)
    g.mirror('Suneate R','Suneate L')


def kusazuri(g):
    """Fangs round each drawn thigh, behind the obi and its tails. They hang from the waist and give way with the leg."""
    follow = lambda p: max(0,min(1,(-p.z-1.2)/5.5))
    for near in (True,False):
        s = g.solid()
        base = AT['RightUpLeg']
        # From the back round the camera side to the front: angle from straight ahead, length, half width at the top.
        fangs = [(-158,13.5,3.3),(-108,16.5,3.5),(-62,14.0,3.4),(-16,10.5,3.1),(38,10.5,3.2),(90,12,3.5),(146,12.5,3.3)]
        for order,(turn,long,wide) in enumerate(fangs):
            a = radians(turn if near else -turn)
            lift = .0 if order%2 else .32
            def at(p, q, r, squash=1.):
                # q runs down from the belt. The skirt opens a little toward its hem.
                b = a+p/6.6
                flare = .20*q
                w, d = 4.15+.03*q+r+lift, 6.0+flare+r+lift
                return base+V((w*sin(b),-d*cos(b)+.4,-.4-q))
            sweep = -1.5 if near else 1.5      # the points lean back, as the mantle does
            plate(s,[(-wide,0),(wide,0),(wide*1.02,3.6),(-wide*1.02,3.6)],lambda p,q,r: at(p,q,r+.55),(0,1.8),thick=.55,bevel=.6,rise=.1,
                  face='ink',lit='inklit^',low='inkdeep',side='inkdeep',light=(-.5,-.85))
            back = 1 if near else -1
            tip = -back*1.9
            shape = [(-wide,2.6),(wide,2.6),(wide*1.05,long*.52),(wide*.62,long*.60),(tip,long),(-wide*.75,long*.70),(-wide*1.05,long*.55)]
            plate(s,shape,at,(0,long*.46),thick=.7,bevel=.75,rise=.2,face='plate' if order%2 else 'platedeep',trim='gold' if order%2 else None,band=.32,light=(-.5,-.85) if near else (.5,-.85))
        side = 'Right' if near else 'Left'
        g.skin('Kusazuri '+side[0],s,{'Hips':lambda p: 1-follow(p), side+'UpLeg':follow})


# ---- the mantle ------------------------------------------------------------
def bezier(a, b, c, n):
    a, b, c = V(a), V(b), V(c)
    return [tuple(a*(1-t)**2+b*(2*t*(1-t))+c*t*t) for t in (i/(n-1) for i in range(n))]


class Fan:
    """Between the chains of a cloth: from (a, s) to the picture plane and back, so that a shape can be drawn in mm."""
    def __init__(self, chains):
        self.chains = chains

    def on(self, k, s):
        path = self.chains[k]
        u = max(0,min(1,s))*(len(path)-1)
        i = min(len(path)-2,int(u))
        return [p+(q-p)*(u-i) for p,q in zip(path[i],path[i+1])]

    def at(self, a, s):
        k = min(len(self.chains)-2,max(0,int(a)))
        p, q = self.on(k,s), self.on(k+1,s)
        y, z = (u+(v-u)*(a-k) for u,v in zip(p[1:],q[1:]))
        return -y, z

    def back(self, f, z):
        """(a, s) of a point of the picture: Newton from the nearest knot."""
        most = len(self.chains)-1
        a, s = min(((i*.25,j*.05) for i in range(4*most+1) for j in range(21)),key=lambda k: hypot(self.at(*k)[0]-f,self.at(*k)[1]-z))
        for _ in range(12):
            a0, s0 = min(most-.02,max(0,a)), min(.98,max(0,s))
            p = self.at(a0,s0)
            u, v = self.at(a0+.02,s0), self.at(a0,s0+.02)
            j = [(u[0]-p[0])/.02,(v[0]-p[0])/.02,(u[1]-p[1])/.02,(v[1]-p[1])/.02]
            det = j[0]*j[3]-j[1]*j[2]
            if abs(det)<1e-6:
                break
            e, h = f-p[0], z-p[1]
            a, s = min(most,max(0,a0+(e*j[3]-h*j[1])/det)), min(1,max(0,s0+(h*j[0]-e*j[2])/det))
        return a, s

    def drawn(self, points):
        return [self.at(a,s) for a,s in points]

    def cut(self, points):
        return [self.back(*p) for p in points]


def burnt(fan, teeth, width):
    """Strokes along the leading edges of teeth, broad at the tip and running out to nothing. teeth: (a, s) of the points of each edge, the tip last."""
    out = []
    for run in teeth:
        p = fan.drawn(run)
        far = [0]
        for a,b in zip(p,p[1:]):
            far.append(far[-1]+hypot(b[0]-a[0],b[1]-a[1]))
        side = []
        for i,(f,z) in enumerate(p):
            a, b = p[max(0,i-1)], p[min(len(p)-1,i+1)]
            d = hypot(b[0]-a[0],b[1]-a[1]) or 1
            w = width*(far[i]/far[-1])**.8
            side.append((f+(b[1]-a[1])/d*w,z-(b[0]-a[0])/d*w))
        out.append(run+fan.cut(side[:0:-1]))
    return out


def mantle(g):
    # All three cloths hang from his neck, under the great guard, and take their turn from his head: that stays in profile, so they lie flat in the
    # picture and broad whichever way his chest turns, and always in one order: the tails of the scarf (5.6 mm nearer than the neck), the storm cape,
    # the mantle, its inside. A cloth's contour lies .8 mm behind it and has to stay before the next one. Low down the front lines draw back, so that the obi and the near leg come before them.
    g.bone('Nape',at='Neck',turn=('Head','Head',0))

    def line(a, b, c, near, back, start, n=9):
        path = bezier((near,*a),(near,*b),(near,*c),n)
        fade = lambda t: max(0,min(1,(t-start)/.3))
        return [(x+back*fade(i/(n-1))**2*(3-2*fade(i/(n-1))),y+.6,z-6.6) for i,(x,y,z) in enumerate(path)]
    outer = [line((.4,3.4),(8,-16),(12,-46),-3.25,5,.28), line((3.4,4.4),(20,-14),(30,-48),-3.25,4.4,.38),
             line((6.0,5.0),(32,-10),(47,-42),-3.25,2,.55), line((8.0,5.0),(40,-1),(63,-28),-3.25,0,.9)]
    fan = Fan(outer)
    # Three great teeth of lightning: the rear edge of each falls long, its front is cut back and undercut, with one jog on the way.
    hem = [(0,.50),(.10,.80),(.62,.99),(.50,.80),(.64,.76),(.56,.56),(1.02,.74),(1.62,1.0),(1.44,.79),(1.60,.75),(1.52,.55),(2.0,.72),(2.62,1.0),(2.50,.80),
           (2.66,.76),(2.60,.58),(3,.86),(3,.45)]
    whole = [(0,0),(0,.3)]+hem+[(3,.2),(3,0),(2,0),(1,0)]
    burning = burnt(fan,[[(.56,.56),(.64,.76),(.50,.80),(.62,.99)],[(1.52,.55),(1.60,.75),(1.44,.79),(1.62,1.0)],[(2.60,.58),(2.66,.76),(2.50,.80),(2.62,1.0)]],1.7)
    g.cloth('Mantle',root='Nape',chains=outer,
            shapes=[('coat',whole,0),
                    ('coatdeep',[(.04,.02),(.44,.02),(.50,.50),(.42,.80),(.54,.95),(.16,.78),(.08,.45)],.12),
                    ('coatdeep',[(1.0,.02),(1.40,.02),(1.46,.52),(1.38,.79),(1.52,.94),(1.10,.74),(1.02,.45)],.12),
                    ('coatdeep',[(2.02,.02),(2.42,.02),(2.52,.54),(2.44,.80),(2.54,.94),(2.10,.73),(2.04,.45)],.12),
                    ('coatlit',[(.72,.02),(.90,.02),(.92,.66),(.76,.60)],.2),
                    ('coatlit',[(1.70,.02),(1.88,.02),(1.88,.64),(1.72,.58)],.2),
                    ('coatlit',[(2.74,.02),(3,.02),(3,.80),(2.80,.66)],.2)]+[('glow*',shape,.3) for shape in burning],
            line=.6,stiffness=.17,drag=.72,gravity=.09,wind=.05,lift=.17,wave=.06,waveHz=.55,leash=8.5,floor=True,legs=False)
    # Its bright inside: a second cloth further from the camera. Its teeth stand in the gaps of the first and leave air between.
    inner = [line((2.0,3.6),(12,-16),(20,-46),-2.0,5,.30), line((5.0,4.4),(28,-12),(41,-44),-2.0,3.6,.45), line((7.2,4.6),(38,-4),(59,-32),-2.0,0,.9)]
    low = [(0,.50),(.06,.72),(.50,.92),(.44,.72),(.60,.60),(1.0,.74),(1.48,.93),(1.40,.72),(1.56,.60),(2,.80),(2,.50)]
    lined = [(0,0),(0,.3)]+low+[(2,.2),(2,0),(1,0)]
    g.cloth('Mantle inside',root='Nape',chains=inner,
            shapes=[('lining',lined,0),
                    ('liningdeep',[(.05,.3),(.36,.3),(.42,.70),(.44,.86),(.12,.70)],.12),
                    ('liningdeep',[(.98,.3),(1.30,.3),(1.38,.70),(1.42,.87),(1.06,.72)],.12)],
            line=.6,stiffness=.15,drag=.74,gravity=.09,wind=.06,lift=.20,wave=.08,waveHz=.55,leash=9.5,floor=True,legs=False)
    # The storm cape: short, dark and heavy, three great teeth from under the guard.
    short = [line((-.6,3.4),(4,-7),(7,-20),-4.4,4,.3,6), line((4.0,5.0),(15,-4),(22,-21),-4.4,0,.9,6), line((8.0,5.4),(25,1),(39,-12),-4.4,0,.9,6)]
    storm = Fan(short)
    teeth = [(0,.50),(.12,.80),(.56,1.0),(.46,.74),(.56,.52),(1.0,.74),(1.48,1.0),(1.38,.72),(1.50,.50),(2,.88),(2,.40)]
    caped = [(0,0),(0,.3)]+teeth+[(2,.2),(2,0),(1,0)]
    g.cloth('Storm cape',root='Nape',chains=short,
            shapes=[('platedeep',caped,0),
                    ('coat',[(.66,.02),(.96,.02),(1.0,.66),(.66,.52)],.12),
                    ('coat',[(1.60,.02),(1.86,.02),(1.94,.78),(1.62,.54)],.12)]+
                   [('platelit',shape,.2) for shape in burnt(storm,[[(.56,.52),(.46,.74),(.56,1.0)],[(1.50,.50),(1.38,.72),(1.48,1.0)]],1.5)],
            line=.6,stiffness=.22,drag=.7,gravity=.08,wind=.04,lift=.14,wave=.04,waveHz=.6,leash=4.5,floor=True,legs=False)


def build():
    g = Gear('mugen_yoroi',rim=RIM,paint=PAINT)
    cuirass(g)
    collar(g)
    eclipse(g)
    lames(g)
    kote(g)
    suneate(g)
    kusazuri(g)
    mantle(g)
    return g
