"""Shinobi Garb, the starter: close-fitted black, cut like a knife. Millimetres, as CONTRACT.md section 10.

A short crossed vest over his gi with a stiff collar under the scarf, one slim guard of hardened cloth on the near shoulder,
wrapped forearms with a thin steel back plate that ends in a point past the elbow, shin guards bound with slate cord,
and a narrow split cloth at the hip that trails in two points. Three blacks, crimson piping, steel only at the forearm.

A whole outfit (Gear.undress): fitted trousers with a slate panel ahead and crimson piping down the seam, bound tight over the calf, a flat black belt with a steel
plate, soft boots. Nothing flaps. The scarf keeps his crimson.
"""
from gearkit import *
import outfit as wear

PAINT = dict(
    pitch='#0f0d12', cloth='#26242c', slate='#3c3a46', edge='#565564',      # deep plane, base, light plane, bevel
    crimson='#b01123', scarlet='#cc1b2b',
    steel='#99a1ae', steellit='#d5dbe3', steeldark='#535a68', boot='#33313b')

# The vest: height above the hips, the spine there, half width, front, back.
TRUNK = [(6.4,1.1,7.4,6.35,6.45), (7.4,1.3,7.5,6.45,6.5), (9.6,1.7,7.5,6.65,6.6), (13,2.3,7.9,7.2,7.2),
         (15.4,2.7,8.0,7.2,7.6), (17.2,3.05,7.5,6.3,7.2), (18.8,3.35,6.2,5.0,6.2), (20.4,3.6,4.6,3.8,4.8), (21.6,3.8,3.4,2.9,3.6)]     # sloped in under the scarf


def row(table, t):
    """A row of a table at t, straight between its lines."""
    for a,b in zip(table,table[1:]):
        if t<=b[0]:
            break
    f = max(0,min(1,(t-a[0])/(b[0]-a[0])))
    return [u+(v-u)*f for u,v in zip(a[1:],b[1:])]


def trunk(a, z, r=0):
    """The vest's surface. a: 0 ahead, positive toward his left. r: mm off it."""
    y, w, front, back = row(TRUNK,z)
    return V(((w+r)*sin(a), y-((front if cos(a)>0 else back)+r)*cos(a), z))


def hats(*knots):
    """Weights that pass from joint to joint up a line of (height, joint)."""
    def hat(i):
        def f(p):
            z, (at,_) = p.z, knots[i]
            if z<=at:
                return 1. if i==0 else max(0,1-(at-z)/(at-knots[i-1][0]))
            return 1. if i==len(knots)-1 else max(0,1-(z-at)/(knots[i+1][0]-at))
        return f
    return {bone:hat(i) for i,(_,bone) in enumerate(knots)}


SPINE = hats((3,'Hips'),(6.5,'Spine'),(11.5,'Spine1'),(16,'Spine2'),(20.5,'Neck'))


def laid(solid, at, path, widths, section, tones, steps=3):
    """A band laid along a line on a surface at(u, v, r). section: (across -1 to 1, mm off the surface), closed."""
    pts, wide = [], []
    for i in range(len(path)-1):
        for k in range(steps):
            t = k/steps
            pts.append(tuple(p+(q-p)*t for p,q in zip(path[i],path[i+1])))
            wide.append(widths[i]+(widths[i+1]-widths[i])*t)
    pts.append(path[-1])
    wide.append(widths[-1])
    e, rings = 1e-3, []
    for i,(u,v) in enumerate(pts):
        p = at(u,v,0)
        du, dv = (at(u+e,v,0)-p)/e, (at(u,v+e,0)-p)/e
        a, b = pts[max(0,i-1)], pts[min(len(pts)-1,i+1)]
        along = (at(*b,0)-at(*a,0)).normalized()
        across = du.cross(dv).normalized().cross(along).normalized()
        # Where on the surface a millimetre across the line leads.
        uu, vv, uv = du.dot(du), dv.dot(dv), du.dot(dv)
        d = uu*vv-uv*uv
        x, y = across.dot(du), across.dot(dv)
        iu, iv = (x*vv-y*uv)/d, (y*uu-x*uv)/d
        rings.append([at(u+iu*s*wide[i],v+iv*s*wide[i],r) for s,r in section])
    solid.loft(rings,tones)


def vest(g):
    body = g.solid()
    n = 20
    def tone(i, j):
        a = (j+.5)*360/n
        return 'pitch' if i<2 or i>len(TRUNK) or 95<a<130 or 230<a<265 else 'cloth'
    # Its hem meets the upper edge of the obi, contour on contour: lower, the flat obi and the round vest would cut into each other.
    # From there it turns in and up, so the hem keeps its contour, and goes on down out of sight.
    under = [[trunk(tau*j/n,6.4,r)+Z*z for j in range(n)] for r,z in ((-2.6,-3),(-2.2,.5))]
    throat = [[trunk(tau*j/n,TRUNK[-1][0],-.7)-Z*.5 for j in range(n)]]      # one looks into it from above in a roll: dark
    body.loft(under+[[trunk(tau*j/n,line[0]) for j in range(n)] for line in TRUNK]+throat,tone)
    g.skin('Vest',body,SPINE)

    trim = g.solid()
    lapel = [(-1,-.3),(-1,.32),(-.72,.5),(.62,.5),(.74,.62),(.98,.62),(1,.3),(1,-.3)]
    tones = ('pitch','edge','slate','slate','crimson','pitch','pitch','pitch')
    d = radians
    turned = [(-u,r) for u,r in lapel[::-1]]        # the piping on its other edge
    def near(dark=0):
        return lambda i,j: 'cloth' if i<dark and tones[j] in ('slate','crimson') else tones[j]
    def far(dark=0):
        return lambda i,j: near(dark)(i,6-j if j<7 else 7)
    # Slate where they cross his chest, and dark behind the shoulder and at the nape, so the guard stands off from them.
    # The under lapel first, then the near one across it to the front of the obi.
    laid(trim,trunk,[(d(165),20.9),(d(110),19.9),(d(62),17.4),(d(34),14.2),(d(12),11.4)],[1.4,1.5,1.55,1.5,1.4],turned,far(5))
    laid(trim,lambda a,z,r: trunk(a,z,r+(.35 if z<15 else 0)),
         [(d(-165),20.9),(d(-110),19.9),(d(-62),17.4),(d(-32),14.0),(d(-4),10.6),(d(17),7.9),(d(23),6.6)],[1.4,1.6,1.75,1.75,1.7,1.6,1.4],lapel,near(5))
    # His back is what a cut shows: the same two bands run down it to one point.
    laid(trim,trunk,[(d(122),18.9),(d(142),16.2),(d(162),13),(d(178),9.4)],[1.3,1.3,1.2,.5],lapel,near())
    laid(trim,trunk,[(d(-122),18.9),(d(-142),16.2),(d(-162),13),(d(-178),9.4)],[1.3,1.3,1.2,.5],turned,far())
    g.skin('Lapels',trim,SPINE,line=.45)


def collar(g):
    """It stands behind the scarf: low at the throat, and a stiff blade up behind the nape, its lining a shade lighter than his neck."""
    c = g.solid()
    rings, n = [], 16
    for k in range(n+1):
        a = radians(66+(360-132)*k/n)
        back = max(0,-cos(a))
        top = 22.6+2.2*back+5.0*max(0,1-abs((a-pi)/.95))        # the point
        lean = 1.5*back*(top-21)/8
        rings.append([V((r*sin(a), 3.9-r*cos(a)+l, z)) for r,z,l in
                      ((4.5,20.2,0),(4.95,(21+top)/2,lean*.45),(5.25,top-.8,lean),(5.05,top,lean*1.1),(4.6,top-.8,lean),(4.3,(21+top)/2,lean*.45),(4.05,20.2,0))])
    c.loft(rings,lambda i,j: ('cloth','cloth','edge^','edge','slate','cloth','pitch')[j])
    g.skin('Collar',c,hats((20.5,'Spine2'),(25,'Neck')),line=.5)


def sode(g):
    """Three lames of hardened cloth, each cut to a point and flared there, from the shoulder to half way down the sleeve."""
    # The drawing brings the elbow of his sword arm toward the camera, and the lower lames go with it.
    g.bone('SodeR',at='RightArm',turn=('Spine2','RightArm',.88))
    g.bone('SodeElbowR',at='RightForeArm',turn=('Spine2','RightArm',.88))
    s = g.solid()
    joint = V(BIND['RightArm'])
    down = V(BIND['RightForeArm'])-joint
    length = down.length
    down = down/length
    out = V((down.z,0,-down.x)).normalized()
    def at(d, a, r):
        return joint+down*d+(out*cos(a)-Y*sin(a))*r
    def low(p):
        return max(0,min(1,(p-joint).dot(down)/length))
    # from, to, radius at both, how far the point reaches, half the turn round the arm
    lames = [(-3.0,1.6,2.5,4.3,2.6,96), (1.0,3.9,4.2,4.6,3.0,90), (3.2,6.0,4.4,4.9,4.2,80)]
    n = 16
    for k,(top,hem,r0,r1,point,wrap) in enumerate(lames):
        rings = []
        for i in range(n+1):
            t = i/n*2-1
            a, sharp = radians(14+t*wrap), max(0,1-abs(t)/.62)
            end = hem+point*sharp
            def on(f, r):
                return at(top+(end-top)*f,a,r0+(r1-r0)*min(1,f*1.6)+1.15*sharp*f*f+r)
            rings.append([on(0,0),on(.12,.28),on(.72,.3),on(.86,.42),on(1,.3),on(1,-.3),on(0,-.35)])
        last = k==2
        s.loft(rings,lambda i,j: ('edge^','slate' if k==0 else 'cloth','slate','crimson' if last else 'edge','pitch','pitch','pitch')[j])
    g.skin('Sode',s,{'SodeR':lambda p: 1-low(p),'SodeElbowR':low},line=.5)


def shoulder(g):
    """The far shoulder has no guard: the vest runs out in one flat point over it."""
    g.bone('KataL',at='LeftArm',turn=('Spine2','LeftArm',.45))
    s = g.solid()
    rows = [(-3.4,5.0,2.3,.3),(-.6,4.4,3.5,.45),(2.2,2.7,3.75,.4),(4.9,.15,3.3,.12)]     # toward the point, half width, height, thickness
    s.loft([[V((x,-w,z-t-.5*w*.3)),V((x,-w*.96,z-.5*w*.3+t*.4)),V((x,0,z+t+.35)),V((x,w*.96,z-.5*w*.3+t*.4)),V((x,w,z-t-.5*w*.3)),V((x,0,z-t))] for x,w,z,t in rows],
           lambda i,j: ('crimson','slate','edge^','crimson','pitch','pitch')[j])
    g.rigid('Kata','KataL',s,line=.5)


def kote(g):
    """Wrapped to the elbow, and a steel blade down the back of the forearm that runs out in a point past it."""
    # The drawing brings his hand nearer than his elbow, so the wrist end hangs on the hand and keeps the forearm's turn.
    g.bone('WristR',at='RightHand',turn=('RightForeArm','RightForeArm',0))
    elbow, wrist = V(BIND['RightForeArm']), V(BIND['RightHand'])
    along = wrist-elbow
    length = along.length
    along = along/length
    out = V((along.z,0,-along.x)).normalized()
    rear = Y-along*along.dot(Y)
    rear = (rear-out*out.dot(rear)).normalized()
    def at(t, a, r):
        """t: 0 elbow, 1 wrist. a: 0 the outer side, a quarter turn the back of the arm."""
        return elbow+along*(length*t)+(out*cos(a)+rear*sin(a))*r
    def wristward(p):
        return max(0,min(1,(p-elbow).dot(along)/length))
    share = {'RightForeArm': lambda p: 1-wristward(p), 'WristR': wristward}

    wrap = g.solid()
    rows = [(.13,2.3),(.1,2.8),(.13,3.2),(.32,3.16),(.35,2.92),(.38,3.08),(.55,2.96),(.58,2.74),(.61,2.86),(.77,2.72),(.8,2.52),(.83,2.6),(.91,2.5),(.93,2.1),(.9,1.9)]
    m = 12
    wrap.loft([[at(t+.05*cos(tau*j/m),tau*j/m,r) for j in range(m)] for t,r in rows],
              lambda i,j: ('pitch','edge','cloth','pitch','slate','cloth','pitch','slate','cloth','pitch','slate','cloth','cloth','pitch')[i])
    g.skin('Kote wrap R',wrap,share,line=.5)

    plate = g.solid()
    # t, how far it wraps, its height off the arm, and how far its ridge stands up.
    # Past the elbow it stands clear of the open hem of his sleeve.
    rows = [(.94,18,2.6,.2),(.89,30,2.75,.45),(.55,37,3.2,.6),(.3,36,3.75,.7),(.12,29,4.9,.7),(-.08,20,5.5,.65),(-.24,10,6.1,.45),(-.4,1.5,7.0,.06)]
    mid = radians(44)
    rings = []
    for t,half,r,ridge in rows:
        h = radians(half)
        rings.append([at(t,mid-h,r-.1),at(t,mid-h*.92,r+.25),at(t,mid,r+ridge),at(t,mid+h*.92,r+.25),at(t,mid+h,r-.1),at(t,mid,r-.3)])
    plate.loft(rings,lambda i,j: ('steellit!','steel!','steeldark!','steeldark!','pitch','pitch')[j])
    g.skin('Kote plate R',plate,share,line=.5)

    ties = g.solid()
    for t,r,bump in ((.42,3.1,1.0),(.75,2.75,.95)):
        ties.loft([[at(t+dt+.05*cos(tau*j/m),tau*j/m,r+dr+bump*max(0,cos(tau*j/m-mid))**1.5) for j in range(m)] for dt,dr in ((-.032,-.3),(-.03,.12),(.03,.12),(.032,-.3))],['crimson']*3)
    g.skin('Kote ties R',ties,share,line=.3)
    for name in ('Kote wrap','Kote plate','Kote ties'):
        g.mirror(name+' R',name+' L')


def suneate(g):
    """A guard all round the shin from under the band to the boot, a blade down its front, and slate cord over it: three straps each way."""
    # A leg that points at the camera is drawn short: the lower end goes most of the way with the ankle, or the guard would slide over the boot.
    g.bone('AnkleR',at='RightFoot',turn=('RightLeg','RightLeg',0))
    knee = V(BIND['RightLeg'])
    down = V(BIND['RightFoot'])-knee
    length = down.length
    down = down/length
    ahead = V((0,down.z,-down.y)).normalized()
    side = down.cross(ahead).normalized()
    ankleward = lambda p: .85*max(0,min(1,(p-knee).dot(down)/length))
    share = {'RightLeg': lambda p: 1-ankleward(p), 'AnkleR': ankleward}
    rows = [(.545,3.0),(.57,3.1),(.8,2.92),(.95,2.86),(.985,2.7)]
    def at(t, a, r=0):
        """t: 0 knee, 1 ankle. a: 0 the front."""
        size, = row(rows,t)
        blade = max(0,1-abs((a+pi)%tau-pi)/.75)*(1.15-1.9*(t-.545))
        # Squarer than round, and wider than it is deep: the drawn shin is flat, and its ink has to stay under the guard out to its edges.
        square = lambda v: (1 if v>0 else -1)*abs(v)**.66
        calf = .86 if cos(a)<0 else .97
        return knee+down*(length*t)+ahead*(square(cos(a))*(size*calf+r)+blade)+side*(square(sin(a))*(size*1.16+r))
    n = 16
    s = g.solid()
    inner = lambda t, r: [at(t,tau*j/n,r) for j in range(n)]
    s.loft([inner(.6,-1.2),inner(.545,-.7),*(inner(t,0) for t,_ in rows),inner(.985,-.7),inner(.94,-1.2)],
           lambda i,j: ('pitch','pitch','slate','slate' if j in (0,n-1) else 'cloth','slate' if j in (0,n-1) else 'cloth','pitch','pitch','pitch')[i])
    g.skin('Suneate R',s,share,line=.5)
    lace = g.solid()
    top, low, turn = .59, .945, 2.5           # from, to, and how far a strap goes round between them
    for k in range(3):
        for way in (-1,1):
            lift = .14+.1*(way>0)
            lace.loft([[at(top+(low-top)*i/15+e,tau/3*k+way*turn*(i/15*2-1),r) for e,r in ((-.0165,-.2),(-.0165,lift),(.0165,lift),(.0165,-.2))] for i in range(16)],['edge']*15)
    g.skin('Suneate lace R',lace,share,line=0)
    for name in ('Suneate','Suneate lace'):
        g.mirror(name+' R',name+' L')


def hip(g):
    """A narrow split cloth from the back of the obi: two points, the hinder one longer. It hangs behind him, and over his seat when he turns his back."""
    trail = V((-.5,.87,0))
    def line(root, back, drop, bow, n=6):
        return [tuple(V((*root,-2))+trail*(back*(i/n)**1.15)+Y*(bow*sin(pi*i/n))-Z*(drop*i/n)) for i in range(n+1)]
    # The fore tail more than a millimetre nearer than the hinder one, whichever way he turns.
    chains = [line((-4.4,2.8),7.5,12.6,0),line((-3.9,4.5),10.5,11.4,.9),line((-2.2,3.9),15,11.6,0),line((-1.5,5.6),18.5,8.2,.8)]
    shapes = []
    for k,tip in ((2,.55),(0,.5)):
        shapes += [('cloth',[(k,0),(k+1,0),(k+1,.6),(k+tip,1),(k,.62)],0),
                   ('slate',[(k+.5,0),(k+1,0),(k+1,.6),(k+tip,1),(k+.42,.7)],.15),
                   ('crimson',[(k,0),(k+.17,0),(k+.17,.58),(k+tip,.93),(k+tip,1),(k,.62)],.3)]
    g.cloth('Hip cloth',root='Hips',chains=chains,shapes=shapes,line=.6,stiffness=.3,drag=.74,gravity=.015,wind=.05,lift=.34,wave=.06,waveHz=.9,leash=8,
            floor=True,legs=False)


def dress(g):
    wear.trunk(g,'Gi',[(-5,0),(-1,0),(3,0),(7,0),(11,-.4),(15,-.4),(18,0),(20.4,0),(22.4,0)],lambda i,j: 'slate' if j==3 else 'cloth')
    wear.arm(g,'Sleeve',[(-.12,2.3,2.3),(.05,3.0,3.0),(.6,3.0,3.0),(1,2.6,2.6),(1.35,2.4,2.4),(1.86,1.9,1.9)],lambda i,j: 'slate' if j==5 else 'cloth')
    wear.leg(g,'Trousers',[(0,5.2,5.3,4.3),(.25,5.7,5.6,4.4),(.6,5.3,5.2,4.1),(.92,4.6,4.6,3.8),(1.10,4.2,4.4,3.6),(1.2,3.3,3.5,3.3),(1.5,2.7,3.0,2.8),(1.94,2.3,2.4,2.3)],
             lambda i,j: 'crimson!' if j==4 and i<4 else 'slate' if j in (0,1,2,3) and i<4 else 'pitch' if j in (6,7) else 'cloth')
    wear.belt(g,'Belt',[(4.8,.1),(4.5,.75),(3.4,.95),(3.0,.6),(2.6,.9),(-.6,.95),(-.9,.1)],['edge^','slate','pitch','edge^','cloth','pitch'])
    s = g.solid()
    a = radians(-38)
    out, along = V((sin(a),-cos(a),0)), V((cos(a),sin(a),0))
    middle = V((sin(a)*6.5,-cos(a)*6.8,1.9))
    s.slab([(0,2.6),(2.4,0),(0,-2.6),(-2.4,0)],lambda u,v,r: middle+along*u+Z*v+out*r,1.0,'steel',bevel=.6,edge=lambda du,dv: 'steellit^' if dv>0 else 'steeldark',side='steeldark')
    g.skin('Plate',s,{'Hips':1.},line=.45)
    wear.boots(g,'Boot',lambda i,j: 'slate' if j in (1,2) else 'cloth','edge')


def build():
    g = Gear('tachibana_yoroi',rim='#7d8496',paint=PAINT)
    g.undress(boots='boot')
    vest(g)
    collar(g)
    sode(g)
    shoulder(g)
    kote(g)
    suneate(g)
    hip(g)
    dress(g)
    return g
