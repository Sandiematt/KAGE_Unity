"""Yurei Armor (Legendary): a celestial crane warrior in ivory and gold.

The silhouette is the mantle, a folded crane wing in three layers that hang on lines of their own: long shadowed
pinions with gilded tips, the ivory wing with a crane's black tips, and short coverts with one border of gold waves.
Everything hard is midnight, ivory or gold, and small: Kage's black shows between.
Millimetres. a is an angle round the body: 0 ahead, -90 degrees his right side, the near one.
"""
from gearkit import *

PAINT = dict(
    ivory='#fff8eb', bone='#e7dfd3', mist='#c3bdcf', shade='#9a97af', dusk='#6d6a84',
    gold='#e5a54c', goldlit='#ffe3a3', goldmid='#f4c878', golddeep='#a8642c',
    night='#242331', nightlit='#444255', nightdeep='#13121e', ink='#040303')
RIM = '#fff1cf'


def clamp(v, low=0., high=1.):
    return max(low,min(high,v))


def curve(p, t):
    """A point of a Catmull-Rom line through p, t from 0 to 1 by point count."""
    u = clamp(t)*(len(p)-1)
    i = min(len(p)-2,int(u))
    f = u-i
    a, b, c, d = p[max(0,i-1)], p[i], p[i+1], p[min(len(p)-1,i+2)]
    return b*(1+f*f*(-2.5+1.5*f))+c*(f*(.5+f*(2-1.5*f)))+a*(f*(-.5+f*(1-.5*f)))+d*(f*f*(-.5+.5*f))


# ---- hard parts ------------------------------------------------------------------------------------------------------

def blade(solid, path, wide, out, thick, tones, nicks=(), steps=14):
    """A curved feather of metal or lacquer: two planes that meet in a ridge, and a back.

    path is its spine, root to tip. wide holds (t, half width). out(p) is the way its face looks. tones(t, k) paints
    the rim above, the upper plane, the lower plane and the rim below (k 0 to 3) and the back, below and above (4, 5). The lower edge is
    cut at each of nicks, as vanes part.
    """
    ts = [i/steps for i in range(steps+1)]
    for n in nicks:
        ts = [t for t in ts if abs(t-n)>.02]+[n,n+.012]
    ts.sort()
    rings = []
    for t in ts:
        p = curve(path,t)
        n = out(p).normalized()
        along = (curve(path,min(1,t+.03))-curve(path,max(0,t-.03))).normalized()
        low = n.cross(along).normalized()
        n = along.cross(low).normalized()
        w = interp(wide,t)[0]
        cut = 1.
        for k in nicks:
            if t>k+.006:
                cut = min(cut,.62+.38*clamp((t-k)/.16))
        h = thick*clamp(w/.9,.25)
        bevel = min(.42,w*.3)
        rings.append([p+low*(u*(cut if u>0 else 1))+n*v for u,v in
                      ((-w,-.1*h),(bevel-w,.62*h),(0,h),(w-bevel,.5*h),(w,-.1*h),(0,-.35*h))])
    solid.loft(rings,lambda i,j: tones((ts[i]+ts[min(i+1,len(ts)-1)])*.5,j))


def gilded(t, k):
    return ('goldlit^','goldmid','gold','golddeep','golddeep','gold')[k]


def lacquered(t, k):
    return ('ivory^','ivory','bone','mist','shade','mist')[k]


def boss(out):
    """Two directions across a face that looks along out: right hand and up."""
    v = (Z-out*Z.dot(out)).normalized()
    return v.cross(out).normalized(), v


def clasp(solid, at, out, size=1.):
    """The crest of the set: a gold ring, a midnight field and a star of four points in it."""
    out = out.normalized()
    u, v = boss(out)
    solid.profile(at,u,v,[(h,r*size,r*size) for h,r in ((-.4,2.7),(.5,2.7),(.95,2.25),(.95,1.75),(.62,1.6))],
                  ['golddeep','goldlit^','gold','golddeep','night'],n=20)
    field = [at+out*.66+(u*cos(tau*k/16)+v*sin(tau*k/16))*1.62*size for k in range(16)]
    solid.loft([field,[p+out*.1 for p in field]],'night')
    star = [at+out*.7+(u*sin(pi*k/4)+v*cos(pi*k/4))*((1.5 if k%4==0 else 1.1 if k%2==0 else .42)*size) for k in range(8)]
    solid.loft([star,[p+out*.3 for p in star]],'goldlit!')


# The line of his spine in the upright bind pose, mm from the hips, and the trunk's half depths there: side, front, back.
SPINE = [(-3,0),(0,0),(4.42,.77),(9.59,1.68),(15.49,2.71),(22.12,3.87)]
TRUNK = [(4.0,4.6,4.9,4.9),(5.4,5.2,5.4,5.4),(7.0,6.8,6.7,6.7),(9.6,7.3,7.0,7.0),(14.2,7.5,7.6,7.8),(16.6,6.8,7.1,7.8),(18.2,5.2,5.9,7.2)]


def trunk(a, z, r=0.):
    side, front, back = interp(TRUNK,z)
    y, = interp(SPINE,z)
    return V((sin(a)*(side+r), y-cos(a)*((front if cos(a)>0 else back)+r), z))


TRUNK_BONES = {'Spine': lambda p: clamp((9.59-p.z)/5.17),
               'Spine1': lambda p: clamp((p.z-4.42)/5.17) if p.z<9.59 else clamp((15.49-p.z)/5.9),
               'Spine2': lambda p: clamp((p.z-9.59)/5.9)}


def sash(solid, path, half, section, tones, steps=16):
    """A flat band laid on the trunk along (angle, height). section is (across -1 to 1, mm above the trunk)."""
    points = [V((radians(a)*7,z,0)) for a,z in path]
    rings = []
    for i in range(steps+1):
        t = i/steps
        p = curve(points,t)
        d = (curve(points,min(1,t+.04))-curve(points,max(0,t-.04))).normalized()
        rings.append([trunk((p.x-d.y*u*half)/7,p.y+d.x*u*half,r*clamp((20-p.y)/6,.4)) for u,r in section])
    solid.loft(rings,lambda i,j: tones[j])


def cuirass(g):
    do = g.solid()
    n = 28
    # A hollow shell: from its dark inside round the lower rim, up the outside, and over the upper rim into the dark again.
    levels = [(9.0,-2.2),(4.0,-1.0),(4.0,-.3),(5.4,0),(7.2,.1),(7.45,.5),(8.0,.5),(8.3,.1),(11,.1),(14.2,0),(16.6,0),(18.2,-.2),(18.2,-.9),(13.5,-2.2)]
    paints = ['ink!','nightlit','nightdeep','night','nightlit^','gold','nightdeep','night','night','nightlit^','nightlit^','nightlit^','ink!']
    do.loft([[trunk(tau*j/n,z,r) for j in range(n)] for z,r in levels],paints)
    g.skin('Do',do,TRUNK_BONES)
    # Two broad ivory lapels cross on the chest, the near one over the far one, each with one gold edge.
    band = [(-1,-.2),(-1,.6),(-.78,.9),(.5,.9),(.62,1.0),(.92,1.0),(1,.6),(1,-.2)]
    paint = ['bone','ivory^','ivory','gold','goldlit','golddeep','bone','bone']
    for name,sign,lift in (('Lapel L',1,0),('Lapel R',-1,.45)):
        lapel = g.solid()
        section = [(u*-sign,r+lift*(r>0)) for u,r in band]
        sash(lapel,[(sign*118,18.0),(sign*78,16.9),(sign*38,14.6),(sign*4,10.9),(sign*-20,8.6),(sign*-34,6.9)],1.75,section,paint)
        g.skin(name,lapel,TRUNK_BONES,line=.5)
    pin = g.solid()
    a = radians(-20)
    clasp(pin,trunk(a,10.6,1.0),radial(a))
    g.skin('Clasp',pin,TRUNK_BONES,line=.5)


def yoke(g):
    """What the mantle hangs from: an ivory collar of short feathers round the back of both shoulders."""
    shell = g.solid()
    rings = []
    count = 42
    for k in range(count+1):
        t = k/count
        a = radians(mix(62,298,t))
        back = clamp(.5-.65*cos(a))
        low = mix(-.4,-3.8,back)-1.1*abs(sin(pi*7*t))**.6          # seven round feather ends
        row = mix(2.0,.9,back)-.9*abs(cos(pi*7*t))**.6             # and a row above them, between

        def at(f, z, r):
            return V((sin(a)*(7.4*f+r), .9-cos(a)*((7.2 if cos(a)>0 else 8.3)*f+r), z))
        rings.append([at(.62,5.6,0),at(.70,5.9,0),at(.88,3.4,.45),at(.98,row,.6),at(.98,row-.15,.15),at(1.04,low+.75,.2),at(1.05,low,.25),
                      at(.98,low,-.4),at(.86,.4,-.4)])
    shell.loft(rings,lambda i,j: ('goldlit^','ivory^','ivory','gold','ivory','gold','golddeep','nightdeep','nightdeep')[j])
    g.rigid('Yoke','Spine2',shell)


def tilt(p, share):
    """The arms of the bind pose stand 37 degrees out from the body. What follows an arm by a share is modelled beside a lowered arm and tilted out by it."""
    turn = radians(37*share)
    return V((p[0]*cos(turn)+p[2]*sin(turn), p[1], p[2]*cos(turn)-p[0]*sin(turn)))


def shoulders(g):
    """Three long gilded feathers on the near shoulder, from beside the arm to well behind it. The upper lies over the lower, and each
    follows the arm less than the one under it, so the fan opens when he raises it. The far shoulder has a small one of two."""
    for name,share,path,wide,nicks in (
            ('A',.88,[(-4.1,-1.4,-1.4),(-5.4,-1.3,-4.6),(-5.9,-.7,-7.8),(-5.7,.5,-10.9),(-4.9,2.3,-13.9)],
             [(0,1.3),(.2,2.2),(.55,2.45),(.82,1.65),(1,.05)],(.44,.7)),
            ('B',.70,[(-4.6,-.9,-1.0),(-6.3,1.6,-3.8),(-6.9,4.4,-7.2),(-6.7,7.2,-10.5),(-5.9,10.2,-13.4)],
             [(0,1.4),(.2,2.3),(.55,2.55),(.82,1.7),(1,.05)],(.46,.71)),
            ('C',.54,[(-5.1,-.6,-.3),(-7.2,3.0,-1.5),(-7.8,7.4,-3.9),(-7.5,11.6,-7.0),(-6.7,15.8,-10.6)],
             [(0,1.4),(.2,2.3),(.55,2.6),(.82,1.75),(1,.05)],(.48,.72))):
        g.bone(f'Sode{name}R',at='RightArm',turn=('Spine2','RightArm',share))
        feather = g.solid()
        blade(feather,[tilt(p,share) for p in path],wide,lambda p: V((-1,.05,.12)),.95,gilded,nicks,steps=11)
        if name=='C':
            clasp(feather,tilt((-6.6,-.8,-.7),share),V((-1,-.1,.15)),.92)
        g.rigid(f'Sode {name} R',f'Sode{name}R',feather,line=.55)
    g.bone('SodeL',at='LeftArm',turn=('Spine2','LeftArm',.6))
    far = g.solid()

    def flip(p):
        q = tilt((-p[0],p[1],p[2]),.6)
        return V((-q.x,q.y,q.z))
    for path in ([(3.7,-.9,-1.4),(4.7,-1.5,-4.4),(4.9,-1.6,-7.8),(4.3,-1.1,-11.2)],
                 [(4.2,-.6,-.6),(5.4,1.4,-2.8),(5.6,3.4,-6.0),(5.0,5.0,-9.8)]):
        blade(far,[flip(p) for p in path],[(0,.8),(.3,2.2),(.65,2.0),(1,.05)],lambda p: V((1,-.25,.15)),.85,gilded,(.55,),steps=8)
    clasp(far,flip((5.0,-.6,-.5)),V((1,-.25,.15)),.72)
    g.rigid('Sode L','SodeL',far,line=.5)


def tassets(g):
    """Two rings of ivory blades with gold tips, one round each drawn thigh, so a raised knee takes its own along."""
    def tone(t, k):
        if t>.70:
            return ('goldlit^','goldlit','gold','golddeep','golddeep','golddeep')[k]
        if t>.62:
            return ('nightlit^','night','night','nightdeep','nightdeep','nightdeep')[k]
        return lacquered(t,k)
    for side,leg,near in (('R','RightUpLeg',4.65),('L','LeftUpLeg',4.5)):
        ring = g.solid()
        for k in range(6):
            a = radians(-90+60*k)*(1 if side=='R' else -1)
            long = 13.0 if k%2 else 14.6
            path = [radial(a)*(near+(.12 if side=='R' else .05)*t)+Z*(-1.0-long*t) for t in (0,.25,.5,.75,1)]
            blade(ring,path,[(0,2.0),(.2,2.4),(.62,2.6),(.72,2.5),(.88,1.55),(1,.05)],lambda p,a=a: radial(a),.65,tone,steps=8)
        g.skin('Kusazuri '+side,ring,{'Hips': 1, leg: lambda p: .96*clamp((-1.2-p.z)/4.5)},line=.5)


# ---- arms and shins --------------------------------------------------------------------------------------------------

def cuff(solid, a, b, ref, stations, tones, n=14, bevel=0):
    """A tube round the line a to b. stations are (t, radius toward ref, radius across it). With bevel, square with cut corners."""
    axis = (b-a).normalized()
    v = (ref-axis*ref.dot(axis)).normalized()
    u = v.cross(axis).normalized()
    solid.profile(a,u,v,[((b-a).length*t,s,f) for t,f,s in stations],tones,n=n,bevel=bevel)


def limbs(g):
    g.bone('WristR',at='RightHand',turn=('RightForeArm','RightHand',0))
    elbow, wrist = g.place('RightForeArm'), g.place('RightHand')
    along, long = (wrist-elbow).normalized(), (wrist-elbow).length
    kote = g.solid()
    cuff(kote,elbow,wrist,-Y,
         [(.45,1.6,1.6),(.20,2.4,2.4),(.22,3.1,3.1),(.31,3.05,3.05),(.325,2.75,2.75),(.66,2.45,2.45),(.675,2.8,2.8),(.77,2.75,2.75),(.79,2.2,2.2),(.60,1.5,1.5)],
         ['ink!','goldlit^','gold','golddeep','night','golddeep','goldlit','golddeep','ink!'])
    side = (-X+Z*.0-along*(-X).dot(along))
    side = (side if side.length>.3 else Z-along*Z.dot(along)).normalized()
    path = [elbow+along*(long*t)+side*h for t,h in ((.13,3.1),(.28,3.2),(.46,2.95),(.66,2.62))]
    blade(kote,path,[(0,.1),(.25,1.35),(.6,1.6),(1,1.1)],lambda p: side,.8,lacquered,steps=8)

    def far(p):
        return clamp((p-elbow).dot(along)/long)
    g.skin('Kote R',kote,{'RightForeArm': lambda p: 1-far(p), 'WristR': far},line=.5)

    knee, ankle = g.place('RightLeg'), g.place('RightFoot')
    down, long = (ankle-knee).normalized(), (ankle-knee).length
    greave = g.solid()
    cuff(greave,knee,ankle,-Y,
         [(.70,2.0,2.0),(.53,3.1,3.1),(.545,3.8,3.8),(.61,3.75,3.75),(.625,3.4,3.4),(.80,3.15,3.15),(.815,3.45,3.45),(.885,3.4,3.4),(.90,2.8,2.8),(.75,2.0,2.0)],
         ['ink!','goldlit^','gold','golddeep','night','golddeep','goldlit','golddeep','ink!'],bevel=.6)
    ahead = V((-.75,-1,0))
    ahead = (ahead-down*ahead.dot(down)).normalized()
    path = [knee+down*(long*t)+ahead*h for t,h in ((.40,4.2),(.54,4.3),(.66,3.9),(.80,3.5))]
    blade(greave,path,[(0,.1),(.3,1.8),(.6,1.9),(1,1.3)],lambda p: ahead,.9,lacquered,steps=8)
    g.rigid('Suneate R','RightLeg',greave.translate(-knee),line=.5)
    g.mirror('Kote R','Kote L')
    g.mirror('Suneate R','Suneate L')


# ---- the mantle ------------------------------------------------------------------------------------------------------

class Wing:
    """Shapes on a cloth, drawn in (a, s): a counts its lines from the front one, s runs from the root to the hem."""
    def __init__(self, chains):
        self.chains = [[V(p) for p in c] for c in chains]
        self.last = len(chains)-1
        self.shapes = []

    def place(self, a, s):
        i = min(self.last-1,int(clamp(a,0,self.last)))
        return mix(curve(self.chains[i],s),curve(self.chains[i+1],s),a-i)

    def gap(self, a, s):
        """mm from line to line there, in the picture."""
        i = min(self.last-1,int(clamp(a,0,self.last)))
        d = curve(self.chains[i+1],s)-curve(self.chains[i],s)
        return max(1.5,hypot(d.y,d.z))

    def reach(self, a):
        """mm from the root to the hem."""
        p = [self.place(a,k/8) for k in range(9)]
        return sum((v-u).length for u,v in zip(p,p[1:]))

    def add(self, paint, points, depth):
        clean = []
        for a,s in points:
            q = (clamp(a,-.15,self.last+.15),clamp(s,0,1.06))
            if not clean or abs(q[0]-clean[-1][0])+abs(q[1]-clean[-1][1])>1e-4:
                clean.append(q)
        if abs(clean[0][0]-clean[-1][0])+abs(clean[0][1]-clean[-1][1])<1e-4:
            clean.pop()
        self.shapes.append((paint,clean,depth))

    def pinion(self, root, tip, half, depth, paints, cut=None, ink=.5):
        """One long feather from root to tip, both (a, s). paints: light plane, shaded plane, tip, tip in shade, band."""
        light, dark, end, enddark, band = paints
        form = [(0,.5),(.12,.8),(.35,1),(.72,1),(.86,.84),(.94,.55),(1,0)]
        lean = [(0,.5),(.12,.8),(.35,1),(.66,.98),(.8,.78),(.92,.4),(1,0)]
        ts = [0,.12,.3,.5,.68,.8,.88,.94,1]

        def spot(t, u, grow=0.):
            a, s = mix(root[0],tip[0],t**1.15), mix(root[1],tip[1],t)
            w = interp(form if u>0 else lean,t)[0]*half
            return (a+u*w+(1 if u>0 else -1 if u<0 else 0)*grow/self.gap(a,s), s)

        def area(run, u0, u1, grow=0.):
            return [spot(t,u0,grow) for t in run]+[spot(t,u1,grow) for t in reversed(run)]
        if ink:
            edge = area(ts[:-1],-1,1,ink)
            edge.insert(len(ts)-1,(tip[0],tip[1]+ink*2.2/self.reach(tip[0])))
            self.add('ink!',edge,depth)
        self.add(light+'!',area(ts,-1,1),depth+.1)
        self.add(dark+'!',area([t for t in ts[1:] if not cut or t<cut+.02],-1,-.12),depth+.2)
        if cut:
            def across(t, us):
                return [spot(t+.05*(abs(u)-.6),u) for u in us]
            rest = [t for t in ts if t>cut+.03]
            row = (-1,-.6,-.12,.3,.7,1)
            self.add(end+'!',across(cut,row)+[spot(t,1) for t in rest]+[spot(t,-1) for t in reversed(rest[:-1])],depth+.25)
            if enddark!=end:
                self.add(enddark+'!',across(cut,row[:3])+[spot(t,-.12) for t in rest]+[spot(t,-1) for t in reversed(rest[:-1])],depth+.35)
            if band:
                self.add(band+'!',across(cut-.045,row)+across(cut+.004,row[::-1]),depth+.35)

    def edge(self, paint, a, wide, s0, s1, depth):
        """A trim along one line, wide mm at its middle and pointed at both ends."""
        ts = [mix(s0,s1,k/10) for k in range(11)]
        side = -1 if a>self.last/2 else 1
        inner = [(a+side*wide*min(1,4*k/10+.15,4*(1-k/10)+.05)/self.gap(a,t),t) for k,t in enumerate(ts)]
        self.add(paint+'!',[(a,t) for t in ts]+inner[::-1],depth)


def away(chains, mm=1.6):
    """The whole mantle a little further from the camera: under the tails of the scarf, whichever way he turns."""
    return [[(x+mm,y,z) for x,y,z in line] for line in chains]


def mantle(g):
    # It hangs from a joint that takes less than half the turn of his chest: a wing seen edge-on is no wing, and in his guard he
    # shows the camera nearly his whole front.
    g.bone('Back',at='Spine2',turn=('Spine2','Head',.6))
    # Under the wing: seven long pinions in its shadow, gilded where they end. The longest trail.
    chains = [[(5.6,3.2,2.6),(6.2,5.2,-6),(6.6,6.6,-15.5),(6.8,7.6,-25.5),(6.8,8.6,-35.5),(6.8,9.8,-44.5)],
              [(3.4,5.8,3.6),(4.0,9.8,-5.4),(4.0,13.4,-15.4),(3.8,16.6,-26),(3.6,19.6,-36.6),(3.4,22.2,-47)],
              [(1.6,6.6,4.2),(1.6,13.2,-3.8),(1.2,19.4,-13.8),(.6,25.0,-24.6),(.2,30.2,-35.8),(0,34.6,-47)],
              [(-.4,6.0,4.6),(-.4,14.4,-.6),(-.6,23.2,-8.8),(-1.2,31.6,-18.8),(-1.8,39.0,-30.0),(-2.2,45.4,-42.0)]]
    under = Wing(chains)
    count = 7
    for k in range(count):
        t = k/(count-1)
        under.pinion((mix(.25,2.75,t),.06),(mix(.22,2.95,t),[.93,.965,.94,.975,.95,.985,1][k]),.27,(k%2)*.42+.05,
                     ('mist','shade','gold','golddeep',None),cut=.86)
    g.cloth('Pinions',root='Back',chains=away(chains),shapes=under.shapes,line=.6,stiffness=.115,drag=.76,gravity=.05,wind=.07,
            lift=.36,wave=.10,waveHz=.7,leash=15,floor=True,legs=False)

    # The wing: ivory, with the black tips of a crane and a gold band where the black begins.
    chains = [[(3.8,4.0,3.2),(3.8,6.4,-5.2),(3.8,8.2,-14.6),(3.8,9.6,-24.4),(3.8,11.0,-34.6)],
              [(1.2,6.6,4.8),(1.2,11.6,-4.0),(1.2,16.0,-14.0),(1.0,19.8,-24.6),(.8,23.2,-35.6)],
              [(-.8,6.6,5.4),(-.8,14.6,-1.8),(-1.2,22.2,-11.4),(-1.8,29.0,-22.2),(-2.4,35.0,-33.4)],
              [(-2.1,5.4,5.6),(-2.1,15.0,2.4),(-2.4,25.0,-4.8),(-3.0,34.4,-15.0),(-3.6,42.4,-27.0)]]
    wing = Wing(chains)
    count = 6
    for k in range(count):
        t = k/(count-1)
        wing.pinion((mix(.3,2.72,t),.08),(mix(.26,2.94,t),[.90,.95,.93,.97,.95,1][k]),.32,(k%2)*.42+.05,
                    ('ivory','bone' if k%2 else 'mist','night','nightdeep','gold'),cut=.80)
    wing.edge('gold',3,1.1,.06,.80,.95)
    g.cloth('Mantle',root='Back',chains=away(chains),shapes=wing.shapes,line=.6,stiffness=.15,drag=.74,gravity=.05,wind=.06,
            lift=.30,wave=.08,waveHz=.75,leash=12,floor=True,legs=False)

    # The coverts: two rows of short round feathers, and the waves along their hem.
    chains = [[(1.8,5.2,4.6),(1.6,8.0,-2.0),(1.4,10.0,-10.0),(1.2,11.4,-18.4)],
              [(-1.6,7.2,5.8),(-1.8,13.0,.2),(-2.0,18.4,-7.6),(-2.4,23.0,-16.6)],
              [(-3.7,5.2,6.2),(-3.7,14.6,3.8),(-4.0,24.0,-2.2),(-4.4,32.4,-11.0)]]
    cover = Wing(chains)

    # Seigaiha: the hem ends in round waves, each of two gold rings on ivory, a second row between them above.
    across = 3
    steps = [pi*k/8 for k in range(9)]

    def wave(a, s, r):
        """Half a disc that hangs from (a, s), r of its full size."""
        out = []
        for t in steps:
            x = clamp(a-cos(t)*r/across,0,2)
            out.append((x,s+sin(t)*r*tall/cover.reach(x)))
        return out
    tall = 4.0
    low, high = .80, .55
    hem = []
    for k in range(across):
        hem += wave((2*k+1)/across,low,1)
    cover.add('ivory!',[(0,0)]+hem+[(2,0),(1,0)],0)
    for row,s0,centres in ((0,low,(1,3,5)),(1,high,(0,2,4,6))):
        for c in centres:
            for r,paint,up in ((1.0,'gold',.1),(.76,'ivory',.2),(.52,'gold',.3),(.27,'ivory',.4)):
                cover.add(paint+'!',wave(c/across,s0,r),(.0 if row==0 else .32)+up)
    cover.add('ivory!',[(0,0)]+[(2*k/8,high) for k in range(9)]+[(2,0),(1,0)],.05)
    cover.add('bone!',[(.0,.05),(.0,high-.03),(.34,high-.03),(.25,.05)],.12)
    cover.add('bone!',[(.72,.05),(.86,high-.03),(1.2,high-.03),(.98,.05)],.12)
    cover.edge('gold',2,1.1,.02,.80,.8)
    g.cloth('Coverts',root='Back',chains=away(chains),shapes=cover.shapes,line=.6,stiffness=.24,drag=.70,gravity=.04,wind=.05,
            lift=.22,wave=.05,waveHz=.8,leash=6,floor=True,legs=False)


def build():
    g = Gear('yurei_yoroi',rim=RIM,paint=PAINT)
    mantle(g)
    yoke(g)
    cuirass(g)
    shoulders(g)
    tassets(g)
    limbs(g)
    return g
