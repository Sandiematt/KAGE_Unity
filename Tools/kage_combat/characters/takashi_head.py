"""Takashi's head: the kasa, his face, the white hair, moustache and goatee, and the crimson ribbons. Needs Blender.

Everything here is measured on the owner's picture of phase I. Places are (ahead, height) in mm as one sees them from the side: ahead of the middle of his skull, over his chin, with
his face upright. He carries his head bowed by a few degrees in every stance, so the models are turned back by BOWED where they are put on the joint of his head.

The hat is seated for the eye and not for the skull: seen from the side and from ahead one looks a little under its near rim, as in the picture, and from behind a little over it.
"""
from math import acos, asin, atan2, cos, exp, pi, radians, sin, sqrt, tan, tau
import numpy as np
from mathutils import Matrix, Vector as V
from costume import X, Y, Z, srgb
from parts import Solid
from characters.kuroe_parts import keyed
from characters.raikon_parts import Shape, catmull, noise
from characters.shizune_parts import INNER, Screen

BOWED = 8.                      # degrees his head is bowed in his stances: the models are made upright
RAISE = Matrix.Rotation(radians(-BOWED),3,'X')
PLACE = RAISE@V((0,2.1,2.5))    # from the joint of his head (self.skull) to his chin, under the middle of his skull
BRIM, PEAK, TUBE = 20.3, 11.25, .34      # the kasa: its radius, its height over the middle of the rim, and the thickness of the gold rim
SEAT = V((0,.6,8.25))            # the middle of the rim
LEAN, UNDER, OVER = 2.9, 7.4, -4.5       # degrees: forward; near side up, from ahead and from the side; the same from behind
RIBS = 24

# ---- his face ------------------------------------------------------------------------------------------------------
# How far each height of his face stands out. A strong brow, a firm straight nose; the lips and the chin are under the beard.
PROFILE = [(0,5.5),(.3,6.3),(.9,6.9),(1.5,6.8),(2.0,6.7),(2.4,7.05),(2.8,6.95),(3.2,7.25),(3.8,7.3),(4.02,7.75),(4.25,8.42),(4.5,8.5),(5.4,8.14),(6.3,7.80),(6.85,7.98),(7.5,8.34),(8.3,8.26),(9.6,8.0),(11.5,7.0),(13.,4.2)]
CHEEK = [(0,1.6,4.2,3.8),(.4,1.8,5.0,3.2),(.9,2.3,5.6,2.5),(1.5,2.9,6.0,1.8),(2.2,3.9,6.2,1.2),(3.0,4.4,6.4,.6),(3.7,4.7,6.55,-.2),(4.6,4.95,6.75,-2.),(5.4,5.05,6.95,-4.),(6.5,5.1,7.1,-5.4),
         (7.8,5.15,7.35,-6.),(9.6,5.0,7.0,-6.),(11.5,4.0,5.6,-4.8),(13.,1.8,2.6,-2.8)]
RIDGE = [(0,.7),(1.25,.6),(2.0,.45),(3.3,.36),(3.8,.25),(4.2,.18),(5.6,.14),(6.3,.18),(7.0,.42),(7.8,.7),(13.,.8)]
ANGLES = [0,.05,.10,.15,.20,.26,.33,.41,.5,.6,.72,.85,1.,1.15,1.3,1.45,1.6,1.75,1.9,2.1,2.3,2.5,2.72,2.93,pi]
ANGLES = ANGLES+[-a for a in ANGLES[-2:0:-1]]
# A slit that falls toward the nose: tail, lid, the two corners ahead, and the belly under it.
EYE = [(4.18,8.70),(5.6,7.98),(7.20,7.22),(6.68,6.52),(5.95,6.84),(5.37,7.11),(5.0,7.74),(4.70,8.16)]


def skin(a, z, lift=0):
    """A point of his face, a radians round from the nose and z mm over the chin."""
    w, front, back = keyed(CHEEK,z)
    middle, deep = (front+back)/2, (front-back)/2
    out = (keyed(PROFILE,z)[0]-front)*exp(-(a/keyed(RIDGE,z)[0])**2)
    return V(((w+lift)*sin(a),-(middle+(deep+lift)*cos(a)+out),z))


def seen(ahead, z, side, lift=0.):
    """The point of his face that is so far ahead and so high as one sees it from that side."""
    low, high = 0., pi
    for _ in range(24):
        middle = (low+high)/2
        low, high = (middle,high) if -skin(middle,z).y>ahead else (low,middle)
    return skin(low*side,z,lift)


def on_face(ahead, z, side, lift=0.):
    """The same, from the joint of his head."""
    return PLACE+RAISE@seen(ahead,z,side,lift)


def face():
    model = Shape()
    levels = [13.*i/72 for i in range(73)]
    model.toned(lambda: model.loft([[skin(a,z) for a in ANGLES] for z in levels],lambda i,j: 'face'),-.45)
    model.vertices = [PLACE+RAISE@p for p in model.vertices]
    eyes = Solid()
    for side in (-1,1):
        # Fine enough to lie on the round of his face.
        edge = [(a+(c-a)*k/4,z+(d-z)*k/4) for (a,z),(c,d) in zip(EYE,EYE[1:]+EYE[:1]) for k in range(4)]
        start, n, (a0,z0) = len(eyes.vertices), len(edge), [sum(v)/len(EYE) for v in zip(*EYE)]
        eyes.vertices += [on_face(a0+(a-a0)*f,z0+(z-z0)*f,side,.16) for f in (1,.75,.5,.25) for a,z in edge]+[on_face(a0,z0,side,.16)]
        for i in range(n):
            j = (i+1)%n
            eyes.faces += [(start+k*n+i,start+k*n+j,start+k*n+n+j,start+k*n+n+i) for k in range(3)]+[(start+3*n+i,start+3*n+j,start+4*n)]
        eyes.colors += ['eye']*(4*n)
    return model, eyes


def brow_light():
    """The one light on him, seen from the side: a thin line down his brow and along his nose."""
    model = Shape()
    for side in (-1,1):
        model.toned(lambda: model.cord([seen(keyed(PROFILE,z)[0]-.18,z,side,.03) for z in np.linspace(9.5,4.52,40)],[.015+.045*sin(pi*i/39)**.5 for i in range(40)],'glovelit',6),.9)
    return model


# ---- locks ---------------------------------------------------------------------------------------------------------
def run(points, n):
    """A smooth curve through the points, n places of it at even distances."""
    p = catmull(len(points),len(points)*12)@np.array([tuple(q) for q in points],float)
    far = np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(p,axis=0),axis=1))])
    at = np.linspace(0,far[-1],n)
    return np.stack([np.interp(at,far,p[:,k]) for k in range(p.shape[1])],1)


def step(x, low, high):
    t = np.clip((x-low)/(high-low),0,1)
    return t*t*(3-2*t)


def lock(model, points, widths, out, thick=.42, tone=.3, shade=-.35, folds=(), over=99., low=-.32, paint='hair', rows=80, n=48):
    """A thick tapering lock with a ridge along it, round in the middle and sharp at its two edges. widths: half its breadth, at even distances. out: the way its broad side looks.
    Its upper edge is light and its lower one in shade, under a wandering line. folds: (where across it, from, to, how deep) carved lines. over: what is higher lies in the shadow of
    the hat."""
    path = run(points,rows)
    t = np.linspace(0,1,rows)
    wide = np.maximum(.015,(catmull(len(widths),rows)@np.array(widths,float)))
    along = np.gradient(path,axis=0)
    along /= np.linalg.norm(along,axis=1)[:,None]
    o = np.broadcast_to(np.array(tuple(out),float),path.shape) if np.ndim(out)<2 else np.asarray(out)
    u = np.cross(o,along)
    u /= np.maximum(1e-6,np.linalg.norm(u,axis=1))[:,None]
    if (u[:rows//2,2]+.5*u[:rows//2,1]).mean()<0:
        u = -u
    v = np.cross(along,u)
    v *= np.sign((v*o).sum(1))[:,None]
    a = tau*np.arange(n)/n
    c, s = np.cos(a), np.sign(np.sin(a))*np.abs(np.sin(a))**1.25
    rings = path[:,None]+u[:,None]*(c[None,:,None]*wide[:,None,None])+v[:,None]*(s[None,:,None]*(wide*thick)[:,None,None])
    line = low+.34*np.sin(3.1*t+.6+len(model.vertices)*.013)
    dark = step(line[:,None]-c[None],-.12,.12)
    wash = tone+(shade-tone)*dark
    for place,start,end,deep in folds:
        mid = place+.25*np.sin(2.6*t+place*3)
        wash = wash-deep*np.exp(-((c[None]-mid[:,None])/.13)**2)*(step(t,start-.06,start+.06)*(1-step(t,end-.14,end+.02)))[:,None]
    wash = wash-1.7*step(path[:,2][:,None]+.9*c[None]*wide[:,None],over-.22,over+.22)
    model.toned(lambda: model.loft([[V(p) for p in ring] for ring in rings],lambda i,j: paint),np.clip(wash,-1,1))
    return path, u, v, wide


# ---- his hair ------------------------------------------------------------------------------------------------------
# The locks one sees from the side, each from its root under the hat to its point: places, half breadths, how far it lies out from the skull, how far its point stands out to the side,
# its folds.
SIDE = [
    ([(-4.3,12.3),(-6.3,9.4),(-8.9,8.55),(-10.6,8.75)],[1.0,1.0,.62,.02],.5,1.4,-.1,()),
    ([(-.9,12.3),(-3.2,8.6),(-6.1,6.9),(-8.5,6.15),(-10.55,6.32)],[1.5,1.75,1.45,.75,.02],.9,1.8,.3,((.35,.15,.85,.75),(-.1,.3,.95,.6))),
    ([(1.2,12.3),(-.4,8.5),(-2.4,7.0),(-4.6,6.45)],[1.05,1.2,.9,.02],1.35,1.0,.3,((.1,.05,.6,.7),)),
    ([(-1.6,7.4),(-5.0,5.5),(-7.4,4.7),(-9.75,4.35)],[1.1,1.0,.6,.02],.35,1.8,-.25,()),
    ([(-.2,6.8),(-3.6,5.0),(-6.6,3.4),(-9.1,2.85)],[1.2,1.3,.85,.02],.55,2.4,.1,((.2,.2,.9,.7),)),
    ([(.1,6.2),(-1.9,4.3),(-3.5,3.2),(-5.3,2.3)],[1.0,1.0,.66,.02],.7,1.8,-.3,()),
    ([(2.0,12.3),(.5,7.6),(-1.0,5.8),(-3.1,4.35)],[.9,.95,.7,.02],1.5,1.3,.0,()),
    ([(2.3,12.3),(1.3,8.0),(.3,6.1),(-1.2,4.1),(-2.85,1.95)],[1.3,1.55,1.5,1.05,.02],1.85,1.1,.4,((.25,.1,.8,.75),(-.15,.45,.97,.55))),
    ([(2.75,12.3),(2.5,8.1),(2.2,6.6),(2.05,5.15)],[.42,.48,.34,.02],1.75,1.2,.25,()),
]

# What fans out to the sides as one sees him from ahead: (ahead, height, out from the middle), half breadths. From the side each lies along the lock before his ear.
FAN = [([(1.5,12.3,5.9),(.5,9.2,6.9),(-.5,7.5,8.2),(-1.6,6.4,9.7)],[.9,1.15,.8,.02],.35),
       ([(1.9,12.3,6.0),(1.0,8.6,7.0),(.1,6.3,8.1),(-1.0,4.4,9.2)],[1.0,1.25,.95,.02],.3),
       ([(.2,12.3,5.3),(.1,8.8,5.75),(-.2,6.2,6.1),(-.6,3.3,6.3)],[1.1,1.25,.85,.02],.05)]


def at_side(ahead):
    """Half the breadth of his skull there."""
    return 5.15*sqrt(max(.2,1-(min(0,ahead)/8.8)**2))


def turned(k):
    """How far the broad side of such a lock is turned back (or ahead), so that it is broad from the front and from behind too."""
    return {6:-.1,7:-.62,8:-.3}.get(k,.45)


def hair():
    """What lies under his locks: the shade between them, and the dark band the hat sits on."""
    model = Shape()
    core = [(4.5,-4.6,.5,.9),(5.3,-4.2,1.6,2.4),(6.4,-3.0,3.2,4.7),(8.5,-2.6,4.4,5.3),(10.5,-2.6,4.5,5.2),(12.2,-2.,3.6,4.)]
    model.toned(lambda: model.loft([[V((w*sin(tau*k/40),-(c+d*cos(tau*k/40)),z)) for k in range(40)] for z,c,d,w in core],lambda i,j: 'face' if i<2 else 'hair'),-1.)
    def band(z, more=0.):
        return [V(((7.1+more)*sin(tau*k/48),2.4-(5.9+more)*cos(tau*k/48),z)) for k in range(48)]
    model.toned(lambda: model.loft([band(10.05,-.5),band(10.05),band(12.6,-.4),band(12.6,-1.)],lambda i,j: 'plum'),-.62)
    return model


def side_path(k, side):
    """The run of one of the locks of SIDE. Those of his left side end a little sooner: seen from the right they stay behind their twins."""
    points, _, lift, flare, _, _ = SIDE[k]
    path = [(side*(at_side(ahead)+lift+flare*(i/(len(points)-1))**2),-ahead,z) for i,(ahead,z) in enumerate(points)]
    if side>0:
        path = [tuple(p) for p in run(path,40)[:round(40*.93)][::4]]
    return path


def locks(which):
    """Silver white: broad pointed locks that sweep back from under the hat."""
    model = Shape()
    for side in (-1,1):
        for k in which:
            _, widths, _, _, tone, folds = SIDE[k]
            lock(model,side_path(k,side),[w*(1 if side<0 else .85) for w in widths],(side,turned(k),0),.42,tone,tone-.65,folds,8.25)
    return model


def fan():
    """What one sees beside his face from ahead."""
    model = Shape()
    for side in (-1,1):
        for points,widths,tone in FAN:
            lock(model,[(side*x,-a,z) for a,z,x in points],widths,(side*.30,-.95,.1),.34,tone,tone-.65,((.1,.1,.8,.6),),8.25)
    return model


def nape():
    """What one sees from behind: three rows of points, each over the next lower one, and no two alike."""
    model = Shape()
    for row,(count,wide,root,tip,out) in enumerate(((7,74,8.8,2.0,.5),(8,84,10.6,3.9,1.1),(7,76,12.0,6.0,1.5))):
        for i in range(count):
            k = row*20+i
            a = radians(-wide+2*wide*(i+.35*(noise(k)-.5))/(count-1))
            low, sway = tip+1.2*(noise(k+7)-.5)+.5*sin(a)**2, 1.0*(noise(k+13)-.5)+1.9*sin(a)
            points = []
            for f in (0,.33,.68,1):
                rx, ry = 5.0+row*.5-.5*(2-row)*f+out*f*f, 6.6+row*.5-.8*(2-row)*f+out*f*f
                points.append((rx*sin(a)+sway*f*f,ry*cos(a),root+(low-root)*f))
            tone = (-.1,.3,.4)[row]
            lock(model,points,[1.3,1.6,1.15,.02],(sin(a),cos(a),.15),.40,tone,tone-.65,((.15,.15,.85,.7),),8.9,0.-.3*(noise(k+3)))
    return model


def behind_jaw():
    """What one sees between his jaw and his neck at three quarters: a few broad locks in the shade."""
    model = Shape()
    for deg,low in ((-38,2.9),(0,2.3),(38,2.9)):
        a = radians(deg)
        points = [(5.0*sin(a)*(1-.15*f),(6.2-1.6*f)*cos(a),9.+(low-9.)*f) for f in (0,.33,.68,1)]
        lock(model,points,[1.9,2.3,1.6,.02],(sin(a),cos(a),.1),.4,-.45,-.95)
    return model


def moustache(side):
    """Half of it: a full lock whose end curls up, and the point that hangs under his nose."""
    model = Shape()
    track = [(7.45,3.72,1.0),(6.3,3.36,.95),(5.2,2.88,.8),(4.1,2.62,.65),(3.1,2.92,.5),(2.5,3.55,.45),(2.2,4.3,.5)]
    path = []
    for ahead,z,lift in track:
        path.append(tuple(seen(min(ahead,7.0),z,side,lift)))
    path[0] = (.5*side,-7.9,3.72)
    out = np.array([(side*(.35+.65*min(1,i/33)),-.9+.75*min(1,i/47),.1) for i in range(80)])
    lock(model,path,[w*(1 if side<0 else .9) for w in (.50,.86,.82,.62,.40,.22,.02)],out,.62,.42,-.3,((-.35,.10,.42,1.3),(.25,.22,.66,1.1)),low=-.5)
    # The short point that hangs beside the lips.
    lock(model,[(.22*side,-7.75,3.95),(.40*side,-8.15,3.0),(.45*side,-8.35,1.85)],[.44,.46,.02],(side*.8,-.6,0),.6,.05,-.6,low=-.1)
    return model


def goatee():
    """A long point below his chin, solid white, with a few carved folds."""
    model = Shape()
    path = run([(5.95,2.45),(6.0,1.5),(6.25,.2),(6.75,-1.05),(7.4,-2.1),(8.2,-3.05)],46)
    t = np.linspace(0,1,46)
    deep = catmull(6,46)@np.array([1.25,1.38,1.18,.80,.42,.02])
    wide = catmull(6,46)@np.array([1.7,2.15,1.85,1.2,.55,.02])
    along = np.gradient(path,axis=0)
    along /= np.linalg.norm(along,axis=1)[:,None]
    n = 48
    a = tau*np.arange(n)/n
    ahead = np.stack([-along[:,1],along[:,0]],1)
    ahead *= np.sign(ahead[:,0])[:,None]
    c, s = np.cos(a)[None], np.sin(a)[None]
    groove = 1-.10*np.exp(-((np.abs(s)-.62)/.16)**2)*np.sin(pi*np.clip(t*1.1,0,1))[:,None]
    place = path[:,None]+ahead[:,None]*((c*np.maximum(.015,deep)[:,None]*groove)[...,None])
    rings = np.stack([s*np.maximum(.015,wide)[:,None]*groove,-place[...,0],place[...,1]],-1)
    # Light ahead and in the middle, shade along the back edge; folds that run down into the point.
    wash = .42-.85*step(-c,.60+.22*np.sin(3*t)[:,None],.78+.22*np.sin(3*t)[:,None])
    for spot,start,end,hard in ((-.22,.10,.90,1.5),(.50,.0,.66,1.1)):
        bend = spot+.22*np.sin(2.4*t+.3)[:,None]
        wash = wash-hard*np.exp(-((c-bend)/.085)**2)*(step(t,start-.05,start+.1)*(1-step(t,end-.2,end)))[:,None]
    # Behind the longest fold the hair turns away from the light.
    bend = -.22+.22*np.sin(2.4*t+.3)[:,None]
    wash = wash-.62*step(bend-c,0,.06)*(1-step(bend-c,.08+.14*t[:,None],.15+.14*t[:,None]))*step(t,.12,.3)[:,None]
    for spot,start,end in ((-.42,.12,.80),(.30,.0,.66)):
        bend = spot*(1-.45*t)[:,None]
        wash = wash-.9*(c>.1)*np.exp(-((s-bend)/.10)**2)*(step(t,start-.05,start+.1)*(1-step(t,end-.2,end)))[:,None]
    wash = wash-.9*(1-step(t,.0,.10))[:,None]
    model.toned(lambda: model.loft([[V(p) for p in ring] for ring in rings],lambda i,j: 'hair'),np.clip(wash,-1,1))
    return model


# ---- the hat -------------------------------------------------------------------------------------------------------
def slope(r, lift=0.):
    """How high the cone stands at that distance from its axis: a little rounded, not a plain cone."""
    s = r/(BRIM-TUBE*.5)
    return PEAK*(1-s)+.85*sin(pi*min(1,s))+.24*min(1,s)**6+lift


def around(a, r, z):
    return V((r*sin(a),-r*cos(a),z))


def kasa():
    hat = Shape()
    n, edge = 144, BRIM-TUBE
    ring = lambda r,z: [around(tau*j/n,r,z) for j in range(n)]
    outer = [.15,.6,1.4,3.,5.,7.5,10.,12.5,15.,17.5,19.2,edge+TUBE*.45]
    shell = len(outer)
    # One skin, down the outside and up again inside: a loft that ended at the rim would close the hat with a lid.
    hat.toned(lambda: hat.loft([ring(r,slope(r)) for r in outer]+[ring(r,slope(r,-.45)) for r in outer[::-1]],lambda i,j: 'plum' if i<shell-1 else 'face'),np.repeat([0.,-.9],shell*n))
    def strip(points, wide):
        """A thin line on the cloth: points are (radians round, distance from the axis)."""
        rings = []
        for i,(a,r) in enumerate(points):
            b, c = points[max(0,i-1)], points[min(len(points)-1,i+1)]
            da, dr = (c[0]-b[0])*r, c[1]-b[1]
            long = sqrt(da*da+dr*dr)
            x, y = -dr/long*wide, da/long*wide
            rings.append([around(a+x*k/r,r+y*k,slope(r+y*k,up)) for k,up in ((1,-.05),(1,.05),(-1,.05),(-1,-.05))])
        hat.loft(rings,lambda i,j: 'plumline')
    def weave():
        rows = [3.6,5.5,7.4,9.3,11.2,13.1,15.,16.8,18.5]
        for k,r in enumerate(rows):
            for part in range(RIBS):
                if noise(k*31+part)>.14:
                    a0 = tau*part/RIBS
                    strip([(a0+tau/RIBS*f,r+.16*sin(5*f+k*2+part*1.7)) for f in np.linspace(.02,.98,6)],.065+.03*noise(k+part*7))
            far = rows[k+1] if k+1<len(rows) else edge
            split = 2 if r<9 else 3
            for part in range(RIBS*split):
                if r>5 and noise(k*53+part*3)>.25:
                    a = tau*(part+.25+.5*noise(k*17+part))/(RIBS*split)
                    strip([(a,r),(a+.006*sin(part),(r+far)/2),(a,far)],.05+.03*noise(part+k))
    hat.drawn(0,lambda: hat.toned(weave,-.15))
    def ribs():
        for k in range(RIBS):
            a, rings = tau*k/RIBS, []
            for r in (.5,1.5,3,5,7.5,10,12.5,15,17.5,19.3,edge):
                w, high = min(.04+.06*r,.185), min(1,.25+.15*r)
                rings.append([around(a+x*w/r,r,slope(r,up*high)) for x,up in ((1,-.1),(.8,.20),(.15,.26),(-.8,.20),(-1,-.1))])
            hat.loft(rings,lambda i,j: 'gold')
    hat.drawn(.42,lambda: hat.toned(ribs,lambda q: np.tile([-.35,-.1,.25,.3,-.2],len(q)//5)))
    # The rim: a round tube, lit above, its inner side in the shadow of the hat.
    m = 20
    tube = [[around(tau*j/n,edge+TUBE*cos(tau*i/m),TUBE*1.12*sin(tau*i/m)) for j in range(n)] for i in range(m)]
    wash = [[(.72 if .5<b<1.75 else .0 if -.45<b<=.5 or 1.75<=b<2.3 else -.55 if b<=-.45 and b>-1.2 else -1.) for _ in range(n)] for b in (((tau*i/m+pi)%tau)-pi for i in range(m))]
    hat.toned(lambda: hat.loft(tube,lambda i,j: 'gold',True),np.array(wash))
    hat.toned(lambda: hat.loft([ring(r,z) for r,z in ((.95,slope(.95)),(.95,slope(.95,.10)),(.45,slope(.45,.14)),(.04,PEAK+.2))],lambda i,j: 'gold'),.3)
    return hat


def kasa_edge(side):
    """What the eye sees along one edge of the cone: the last ribs run together into one band of gold, and the cloth beside them catches the light. It is built at 0 degrees round and
    turned to where the edge is (Head.hat_edges), the cloth on the given side of it."""
    model, edge = Shape(), BRIM-TUBE
    out = [.5,1.5,3.,5.,7.5,10.,12.5,15.,17.5,19.,edge+TUBE*.3]
    wide = [.10,.15,.19,.22,.24,.25,.26,.26,.26,.26,.24]
    def band():
        model.loft([[around(w*cos(b)/r,r,slope(r,.10+w*sin(b))) for b in (tau*k/12 for k in range(12))] for r,w in zip(out,wide)],lambda i,j: 'gold')
    model.drawn(.5,lambda: model.toned(band,np.tile([.1,.2,.3,.62,.3,.2,.1,-.4,-.5,-.5,-.5,-.4],len(out))))
    def cloth(near, far, lift, paint):
        rings = []
        for r in np.linspace(3.5,edge,40):
            a0, a1 = (radians(x)*min(1,(r-2.5)/6)+.018*sin(r*2.3+x)*(x==far) for x in (near,far))
            a1 = max(a1,a0+.01)
            rings.append([around(side*(a0+(a1-a0)*f),r,slope(r,up)) for f,up in [(0,-.1)]+[(j/12,lift) for j in range(13)]+[(1,-.1)]])
        model.loft(rings,lambda i,j: paint)
    model.drawn(0,lambda: model.toned(lambda: cloth(0,34,.035,'strap'),-1.))
    model.drawn(0,lambda: model.toned(lambda: cloth(0,19,.05,'strap'),-.42))
    return model


def rim_light():
    """Phase III: a thin line of light along the top of the rim, and the tip."""
    model, edge = Solid(), BRIM-TUBE
    model.cord([around(tau*j/144,edge+TUBE*.45,TUBE*1.12*.90) for j in range(144)],.17,'molten',6,True)
    model.cord([V((0,0,PEAK+z)) for z in (-.1,.12,.27)],[.34,.26,.06],'molten',10)
    return model


def hair_light():
    """Phase III: the same light along the upper edge of the largest locks and the curl of the moustache."""
    model = Solid()
    for side in (-1,1):
        for k,start,end in ((0,.35,.97),(1,.45,.97),(4,.55,.97),(7,.45,.97))[:4 if side<0 else 3]:
            p, u, v, wide = lock(Shape(),side_path(k,side),SIDE[k][1],(side,turned(k),0),.42)
            p = p+u*wide[:,None]*(.88 if k!=7 else -.88)+v*(wide*.42*.55)[:,None]
            p = p[round(start*79):round(end*79)+1]
            model.cord([V(q) for q in p],[.02+.10*sin(pi*i/(len(p)-1)) for i in range(len(p))],'blaze',6)
    return model


# ---- the ribbons ---------------------------------------------------------------------------------------------------
KNOT = V((.9,10.0,7.15))
# Where the middle of each ribbon runs in the picture; its half breadth; how far down from its upper edge the shade reaches up (1: all of it is dark), along its length.
TAILS = [dict(path=[(-10.58,6.56),(-12.07,5.72),(-13.41,4.89),(-15.07,4.02),(-16.74,3.49),(-18.4,3.19),(-20.07,3.19),(-21.73,3.56),(-23.4,4.02),(-25.06,4.59),(-26.73,5.12),(-28.39,5.42),(-30.06,5.49),
                    (-31.72,5.36),(-33.39,4.99),(-35.05,4.32),(-36.72,3.33),(-38.38,1.83),(-39.78,-.04)],
              wide=[(0,.4),(.10,.68),(.21,.74),(.27,.8),(.32,.93),(.37,1.12),(.425,1.25),(.48,1.3),(.53,1.24),(.59,1.13),(.64,1.06),(.69,.93),(.74,.78),(.80,.62),(.86,.43),(.93,.24),(1,.02)],
              dark=[(0,1.3),(.154,1.2),(.203,.35),(.267,.0),(.318,.5),(.382,.62),(.479,.4),(.586,-.45),(.669,-1.1),(1,-1.3)],slant=0.,phase=.4),
         dict(path=[(-10.01,6.22),(-10.74,5.22),(-12.24,3.39),(-13.74,1.73),(-15.07,.53),(-16.74,-.27),(-18.4,-.67),(-20.07,-.8),(-21.73,-.77),(-23.4,-.7),(-25.06,-.7),(-26.73,-.84),(-28.39,-1.3),
                    (-30.06,-2.17),(-31.72,-3.57),(-33.39,-5.5),(-34.92,-8.2)],
              wide=[(0,.45),(.04,.65),(.116,.88),(.19,.95),(.31,.96),(.42,1.0),(.52,1.07),(.63,1.14),(.75,1.2),(.82,1.3),(.9,1.38),(1,1.45)],
              dark=[(0,1.3),(.239,1.2),(.306,.45),(.383,-.3),(.48,-1.1),(.653,-1.1),(.686,-.8),(.747,-.3),(.817,.05),(.9,.25),(.96,.7),(1,1.2)],slant=2.2,phase=2.1)]
LINKS = 20


def knot():
    """The knot behind his head, its two loops, and the piece of the band that runs from it into his hair."""
    model = Shape()
    band = [(side*6.0*sin(a),8.15*cos(a)+.1,7.75+.9*(1-cos(a))) for side in (1,) for a in np.linspace(-1.15,1.15,24)]
    lock(model,band,[.5]*6,np.array([(p[0],p[1],0) for p in run(band,80)]),.35,-.3,-.8,paint='lining')
    x, y, z = KNOT
    lock(model,[(x-.5,y+.2,z-.1),(x-.5,y+1.75,z-.72),(x-.5,y+3.1,z-1.45),(x-.5,y+4.1,z-1.85),(x-.5,y+4.75,z-2.05)],[.32,.85,1.12,.92,.25],(1,0,0),.45,.05,-.5,((.15,.0,.7,.8),),paint='lining')
    lock(model,[(x+.2,y+.2,z+.2),(x+.4,y+1.55,z+.5),(x+.3,y+2.9,z+1.05)],[.28,.55,.30],(1,0,0),.45,-.3,-.8,paint='lining')
    model.toned(lambda: model.profile(V((x,y,z)),X,Y,[(h,.95*r,.66*r) for h,r in ((-1.0,.45),(-.8,.85),(-.3,1.05),(.3,1.0),(.8,.8),(1.0,.4))],['lining']*5,n=20),lambda q: np.where(q[:,1]>y+.2,-.05,-.5)-.5*np.exp(-((q[:,2]-z-.1)/.14)**2))
    # What ties it to his head, under the locks.
    lock(model,[(x-.6,y-2.4,z+.25),(x-.5,y-1.2,z+.1),(x-.4,y-.1,z)],[.62,.52,.5],(1,0,0),.4,-.6,-.9,paint='lining')
    return model


def ribbon(path, t, tail):
    """A flat band along the path. Returns its rings and how light it is."""
    along = np.gradient(path,axis=0)
    along /= np.linalg.norm(along,axis=1)[:,None]
    over = np.cross(along,(1,0,0))
    over /= np.maximum(.2,np.linalg.norm(over,axis=1))[:,None]
    for i in range(1,len(over)):
        if over[i]@over[i-1]<0:
            over[i] *= -1
    over *= 1 if over[len(over)//2,2]>0 else -1
    wide = np.array([keyed(tail['wide'],s)[0] for s in t])
    c = np.linspace(-1,1,25)
    c = np.concatenate([c,c[::-1]])
    face = np.concatenate([np.ones(25),-np.ones(25)])
    bow = (1-c**2)*.30+.07*(1-np.abs(c)**8)*face
    rings = path[:,None]+over[:,None]*(c[None,:,None]*wide[:,None,None])
    rings[...,0] -= bow[None]*wide[:,None]
    rings += along[:,None]*(c[None,:,None]*(tail['slant']*step(t,.84,1.))[:,None,None])
    dark = np.array([keyed(tail['dark'],s)[0] for s in t])[:,None]
    wash = .12-.97*step(dark-c[None],-.05,.05)+.75*step(c[None],.66,.74)*step(t,.26,.34)[:,None]*(c[None]>dark)
    return rings, wash


class Head:
    def begin(self):
        """Once, when the costume is built."""
        self.skyline = None
        # His eyes give light of themselves: one flat tone.
        tree = self.materials[self.paint['eye']].node_tree
        glow = next(n for n in tree.nodes if n.type=='EMISSION')
        for wire in list(glow.inputs[0].links):
            tree.links.remove(wire)
        glow.inputs[0].default_value = (*srgb(self.who['paint']['eye']),1)

    def head_frame(self):
        """His chin and the axes of his upright face, in the world."""
        q = self.frame('Head')
        return self.position('Head')+q@(self.skull+PLACE), q.to_matrix()@RAISE

    def hat(self):
        """The middle of the rim of his hat, and its axes."""
        at, turn = self.head_frame()
        toward = (turn@Y).x
        near = UNDER if toward>-.25 else UNDER+(OVER-UNDER)*min(1,(-.25-toward)/.5)
        whole = Matrix.Rotation(radians(near),3,'Y')@turn@Matrix.Rotation(radians(LEAN),3,'X')
        # The tip stays where it is, whichever way the hat leans.
        tip = at+turn@(SEAT+Matrix.Rotation(radians(LEAN),3,'X')@(Z*PEAK*cos(radians(UNDER))))
        middle = tip-whole@(Z*PEAK)
        # It never goes through the deck. Under a man who lies on his back it is pushed over his face.
        crown, skull = whole@Z, at+turn@(SEAT*.6)
        across = crown.cross(Z)
        if across.length>.05:
            across.normalize()
            low = lambda m, n: min(m.z-BRIM*sqrt(max(0,1-n.z*n.z)),(m+n*PEAK).z)
            for step in range(0,61):
                for way in ((1,-1) if step else (1,)):
                    r = Matrix.Rotation(radians(2.5*step*way),3,across)
                    m = skull+r@(middle-skull)
                    if low(m,r@crown)>.7 or self.fields and self.fields['air']>.5:
                        return m, r@whole
        return middle, whole

    @staticmethod
    def hat_edges(axes):
        """How far round the hat the two edges of its cone are as one sees it, and on which side of each the near cloth lies."""
        eye = axes.transposed()@-X
        ahead, steep = atan2(eye.x,-eye.y), atan2((BRIM-TUBE),PEAK)
        away = acos(max(-1,min(1,-tan(steep)*tan(asin(max(-1,min(1,eye.z)))))))
        return [(-1,ahead+away-.05),(1,ahead-away+.05)]

    def head_cloth(self, frame, travel, speed, spin, draw):
        """The ribbons: chains, solved on every step. In a fair wind they run as in the picture, without one they fall."""
        at, turn = self.head_frame()
        behind = turn@Y
        behind = V((behind.x,behind.y,0)).normalized()
        gale = abs(self.strength)
        slack = max(0,min(1,(.30-gale)/.30))
        # Every clip begins with them as in the picture.
        first = min(self.clip['frames'])
        paths = []
        for k,tail in enumerate(TAILS):
            drawn = run(tail['path'],LINKS)
            root = at+turn@V((KNOT.x+(.25,-.35)[k],-drawn[0][0],drawn[0][1]))
            guide = [root+travel]
            for i in range(1,LINKS):
                t = i/(LINKS-1)
                back, up = -(drawn[i][0]-drawn[i-1][0]), drawn[i][1]-drawn[i-1][1]
                far = sqrt(back*back+up*up)
                up += far*(.08+.16*gale)*t*(self.wave(frame,.30,tail['phase']-6.5*t)-self.wave(first,.30,tail['phase']-6.5*t))
                blown = min(1,.25+2.2*t)
                way = behind*(1-blown)+Y*(blown if self.strength>=0 else -blown)
                way = way.normalized() if way.length>.05 else Y
                aim = (way*back+Z*up).normalized().lerp(-Z,slack*(.35+.5*t)).normalized()
                guide.append(guide[-1]+aim*far)
            chain = self.solve(f'Head ribbon {k}',guide,V((0,.02+.10*speed,-.01)),.34,.74,(),1.)
            paths.append(np.array([tuple(p-travel) for p in chain]))
        if not draw:
            return
        for k,(tail,path) in enumerate(zip(TAILS,paths)):
            t = np.linspace(0,1,150)
            rings, wash = ribbon(run(path,150),t,tail)
            self.painted(f'Ribbon {k}','Head',rings,'ribbon',wash)

    def head_drawn(self):
        """What is fixed to his skull, for one picture."""
        at, turn = self.head_frame()
        # Which locks there are depends on where one stands, as in a drawing: beside his face only from ahead, and down his nape only from behind.
        toward = (turn@Y).x
        self.rigid('Hair','Head',hair,at,turn)
        for name,make,shown in (('Hair before the ear',lambda: locks((7,)),toward>-.8),('Hair swept back',lambda: locks((0,1,2,3,4,5,6,8)),abs(toward)<.8),
                                ('Hair beside the face',fan,abs(toward)>.35),('Hair at the nape',nape,toward<-.35),('Hair behind the jaw',behind_jaw,.35<toward<.8),('Brow light',brow_light,abs(toward)<.5)):
            if shown:
                self.rigid(name,'Head',make,at,turn)
            elif name in self.parts:
                self.parts[name].hide_render = True
        # From the side his beard passes before the collar: the near half of the moustache and the goatee are brought nearer, and nobody sees that.
        near = -X*(12 if abs((turn@Y).x)<.5 else 0)
        self.rigid('Near moustache','Head',lambda: moustache(-1),at+near,turn)
        self.rigid('Far moustache','Head',lambda: moustache(1),at,turn)
        self.rigid('Goatee','Head',goatee,at+near,turn)
        self.rigid('Ribbon knot','Head',knot,at,turn)
        middle, axes = self.hat()
        self.rigid('Kasa','Head',kasa,middle,axes)
        for side,a in self.hat_edges(axes):
            self.rigid(f'Kasa edge {side}','Head',lambda: kasa_edge(side),middle,axes@Matrix.Rotation(a,3,'Z'))
        if self.phase==3:
            self.rigid('Rim light','Head',rim_light,middle,axes,0)
            self.rigid('Hair light','Head',hair_light,at,turn,0)
        for name in ('Rim light','Hair light'):
            if name in self.parts:
                self.parts[name].hide_render = self.phase!=3 or name=='Hair light' and toward<-.8

    def brim(self, points):
        """How far toward the camera points must go to pass before the hat, mm."""
        p = np.asarray(points,float).reshape(-1,3)
        middle, axes = self.hat()
        if not (np.linalg.norm(p[:,1:]-np.array(tuple(middle))[1:],axis=1)<BRIM+2).any():
            return 0.
        if self.skyline is None:
            self.skyline = np.array([tuple(around(tau*j/48,r,z)) for j in range(48) for r,z in [(BRIM,TUBE),(BRIM,-TUBE)]+[(r,slope(r,.3)) for r in np.linspace(.5,BRIM-TUBE,18)]])
        cloud = self.skyline@np.array(axes).T+np.array(tuple(middle))
        return float(Screen(cloud).need(p,True,1.2).max())
