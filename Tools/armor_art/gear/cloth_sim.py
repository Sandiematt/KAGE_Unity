"""How the cloths of a gear file hang and move, in plain Python: the same sums as Assets/Kage/Scripts/Sprites/Gear/GearCloth.cs. Change both.

    chains = settle(cloth, pose, deck=0)                        at rest in a drawing. deck=None: he is in the air, and there is no floor
    chains = stream(cloth, pose, speed=1, frames=60, deck=0)    after that many ticks (60 a second) of moving ahead; speed 1 is his run
    places, hulls = bend(cloth, chains)                         the vertices of the cloth on those chains
    for chains in play(cloth, drawings, ...):                   a whole movement, one item a drawing

cloth is a dict with the names of CONTRACT.md section 4: name, root (index of its joint), floor, legs, stiffness, drag, gravity, wind, lift, wave, waveHz,
leash, chains (bind mm, root to hem), place, hull, chainA, chainB, sA, sB, wB, and bind: the bind places of the 18 joints and the virtual ones.
pose is (places, turns) in joint order: millimetres of cell space, quaternions x, y, z, w. chains come back in cell space.
"""
import math

TICK, ITERATIONS, SETTLE = 1/60, 4, 40
DECK, TURN_TIME = .9, .2                # mm over the deck; seconds the guide takes to come round after him
STRETCH, SQUEEZE = 1.04, .86
FOLLOW = .07                            # share of his turn about the upright that what hangs takes up in a tick
JUMP = .9                               # share of a jump of the drawing the whole cloth goes along with
BLOW = .5                               # share of a blow's speed that reaches the loose end
METRE = 49.24                           # cell mm in a metre of the game
RUN = 4.6                               # metres a second
HIPS, SPINE1, NECK = 0, 2, 4
BODIES = ((12,13,6.),(13,14,5.),(15,16,6.),(16,17,5.),(HIPS,NECK,5.6))       # both thighs and shins, and the trunk: ends, radius


def add(a, b): return (a[0]+b[0],a[1]+b[1],a[2]+b[2])
def sub(a, b): return (a[0]-b[0],a[1]-b[1],a[2]-b[2])
def mul(a, k): return (a[0]*k,a[1]*k,a[2]*k)
def dot(a, b): return a[0]*b[0]+a[1]*b[1]+a[2]*b[2]
def size(a): return math.sqrt(a[0]*a[0]+a[1]*a[1]+a[2]*a[2])
def mix(a, b, t): return (a[0]+(b[0]-a[0])*t,a[1]+(b[1]-a[1])*t,a[2]+(b[2]-a[2])*t)
def clamp(v, lo=0., hi=1.): return lo if v<lo else hi if v>hi else v


def mixed(a, b, t): return a+(b-a)*clamp(t)


def smooth(t):
    t = clamp(t)
    return t*t*(3-2*t)


def turned(q, v):
    """v turned by the quaternion q (x, y, z, w)."""
    x, y, z, w = q
    tx, ty, tz = 2*(y*v[2]-z*v[1]), 2*(z*v[0]-x*v[2]), 2*(x*v[1]-y*v[0])
    return (v[0]+w*tx+y*tz-z*ty, v[1]+w*ty+z*tx-x*tz, v[2]+w*tz+x*ty-y*tx)


def between(a, b):
    """The turn half way from a to b."""
    s = 1 if sum(p*q for p,q in zip(a,b))>=0 else -1
    m = [p+s*q for p,q in zip(a,b)]
    n = math.sqrt(sum(p*p for p in m)) or 1
    return tuple(p/n for p in m)


def flat(v, other=(0.,0.,-1.)):
    """A direction in the picture plane; other where it points at the camera."""
    n = math.hypot(v[1],v[2])
    return (0.,v[1]/n,v[2]/n) if n>1e-4 else other


def across(t): return (0.,-t[2],t[1])           # X x t


def rate(stiffness):
    """Stiffness for 60 steps a second of one written for 30 (CONTRACT.md, section 4)."""
    return 1-math.sqrt(1-clamp(stiffness))


class Line:
    def __init__(self, points, joint, bind, c):
        points = [tuple(map(float,p)) for p in points]
        n = self.links = len(points)-1
        self.root = sub(points[0],joint)
        self.phase = c*.5
        self.flare = clamp((bind[HIPS][1]-points[0][1])/5,-1,1)          # 1 in front of his hips, -1 behind them
        self.own = 1 if self.flare>.3 else -1 if self.flare<-.3 else 0   # the side of a leg it keeps to
        self.length, self.link, self.bend = [0.], [(0.,0.,-1.)], [-1.,-1.]
        for a,b in zip(points,points[1:]):
            d = sub(b,a)
            self.length.append(max(.01,size(d)))
            self.link.append(mul(d,1/self.length[-1]))
        # Cosine of the sharpest bend from one link to the next: cloth bows, it doesn't fold up like a rule.
        self.bend += [min(.6,dot(a,b)-.15) for a,b in zip(self.link[1:],self.link[2:])]
        # Nothing pushes a cloth further off than it was cut to lie.
        self.near = [[0.]*len(BODIES) for _ in points]
        for i in range(1,n+1):
            for k,(a,b,r) in enumerate(BODIES):
                a, b = ends(bind,k)
                ab, off = sub(b,a), sub(points[i],a)
                t = clamp(dot(off,ab)/max(.001,dot(ab,ab)))
                off = sub(off,mul(ab,t))
                own = self.own*(1 if k<4 else -1)
                aside = abs(dot(off,front(ab,1))) if own else math.hypot(off[1],off[2])
                r = min(r,math.hypot(off[0],aside)-.2)
                self.near[i][k] = r if r>=1 else 0.
        self.over, self.deck = -1., DECK        # deck: how low this line may hang now
        self.p = self.old = self.was = self.guide = None
        self.side = [1.]*(n+1)


def ends(places, k):
    """The two ends of a body. A trouser leg is drawn flat, in the depth of its own thigh."""
    a, b = places[BODIES[k][0]], places[BODIES[k][1]]
    if k<4:
        x = places[BODIES[k-k%2][0]][0]
        a, b = (x,a[1],a[2]), (x,b[1],b[2])
    return a, b


def front(ab, facing):
    """The side of a limb that is its front while it hangs and its top while it is raised ahead, in the world."""
    n = math.hypot(ab[1],ab[2]) or 1
    return (0.,-ab[2]/n*facing,ab[1]/n*facing)


class Cloth:
    """The moving state of one cloth. World places are (depth, along the stage, up over the deck) in millimetres."""
    def __init__(self, cloth):
        self.d = d = cloth
        bind = d['bind']
        self.root, self.floor, self.legs = d['root'], bool(d.get('floor')), bool(d.get('legs'))
        self.lift, self.wind, self.gravity, self.leash = (float(d[k]) for k in ('lift','wind','gravity','leash'))
        self.wave, self.hz = max(.02,float(d['wave'])), float(d['waveHz'])
        self.drag, self.stiff = math.sqrt(clamp(d['drag'])), rate(d['stiffness'])
        g = max(0.,self.gravity)
        self.hang = 1-g/(g+.02)
        self.phase = sum(ord(c)*.37 for c in d.get('name','')) % math.tau
        self.lines = [Line(c,bind[self.root],bind,j) for j,c in enumerate(d['chains'])]
        self.trunk = d['chains'][0][0][2]>bind[SPINE1][2]
        # Flat on the deck a sheet would be a line from the side. Its lines lie a little above one another, the far one highest, as on ground seen from
        # a man's height, so its pattern still shows.
        first, last = d['chains'][0], d['chains'][-1]
        self.spread = min(6.,size(sub(last[-1],first[-1]))/4) if len(self.lines)>1 else 0.
        far = sum(p[0] for p in first)/len(first)>=sum(p[0] for p in last)/len(last)-.01
        # A skirt goes round him, front and back; a mantle and a tail hang on one side of him only.
        roots = [c[0][1]-bind[HIPS][1] for c in d['chains']]
        self.round = min(roots)<-1.5 and max(roots)>1.5
        for j,l in enumerate(self.lines):
            t = j/max(1,len(self.lines)-1)
            l.shelf = self.spread*(1-t if far else t)
        self.facing, self.time, self.owed, self.ready = 1., 0., 0., False
        self.speed, self.blow = (0.,0.), (0.,0.)

    def world(self, p, feet): return (p[0],feet[0]-p[1]*self.facing,feet[1]+p[2])

    def bodies(self, pose): return [e for k in range(len(BODIES)) for e in ends(pose[0],k)]

    # ---- one call for each drawing shown
    def step(self, dt, pose, feet=(0.,0.), facing=1., air=(0.,0.)):
        """Moves on by dt seconds. feet: world millimetres of the drawing's pivot over the deck. Returns the chains as drawn."""
        gone = math.hypot(feet[0]-self.feet[0],feet[1]-self.feet[1]) if self.ready else 0
        if not self.ready or dt>.5 or (gone>1.2*METRE and gone>45*METRE*dt):
            self.settle(pose,feet,facing,air)
        else:
            if facing!=self.facing:
                self.turn(feet,facing)
            before = self.owed
            self.owed = min(self.owed+max(0.,dt),6.5*TICK)
            ticks = int(self.owed/TICK)
            for k in range(ticks):
                f = clamp(((k+1)*TICK-before)/max(1e-5,dt))
                self.advance((self.feet[0]+(feet[0]-self.feet[0])*f,self.feet[1]+(feet[1]-self.feet[1])*f),pose,air)
            self.owed -= ticks*TICK
        self.feet = feet
        return self.drawn(pose)

    def settle(self, pose, feet=(0.,0.), facing=1., air=(0.,0.), ticks=SETTLE):
        self.facing = facing
        self.feet = self.then = self.before = feet
        self.speed = self.blow = (0.,0.)
        self.owed = 0.
        self.place, self.turns = pose[0][self.root], pose[1][self.root]
        self.yaw, self.ready = (0.,1.), False
        self.bodies_then = self.bodies(pose)
        for l in self.lines:
            l.over = -1.
            l.side = [facing]*(l.links+1)
        self.carry(feet,pose)
        self.guide(feet,pose,air)
        for l in self.lines:
            l.p, l.old, l.was = list(l.guide), list(l.guide), list(l.guide)
        self.at = self.lines[0].guide[0]
        for _ in range(ticks):
            self.advance(feet,pose,air)
        self.ready = True

    def turn(self, feet, facing):
        """He has turned round in one drawing. What hangs on one side of him stays where it is in the world and swings through to the other. What goes
        round him is alike in front and behind: it is mirrored about its own middle line, or its two sides would have to pass through each other."""
        n = len(self.lines)
        def at(p, s):
            u = s*(len(p)-1)
            i = min(len(p)-2,int(u))
            return p[i][1]+(p[i+1][1]-p[i][1])*(u-i)
        for l in self.lines:
            hangs = sub(l.p[-1],l.p[0])
            l.over = 1. if hangs[2]>.35*size(hangs) else -1.
        for which in ('p','old','was'):
            now = [getattr(l,which) for l in self.lines]
            middle = sum(p[0][1] for p in now)/n
            for l,p in zip(self.lines,now):
                new, root = [], middle if self.round else p[0][1]
                for i,q in enumerate(p):
                    s = i/l.links
                    y = 2*sum(at(o,s) for o in now)/n-q[1] if self.round else q[1]
                    new.append((q[0],y+2*(feet[0]-root)*mixed(1-s,1,abs(2*(feet[0]-root))/sum(l.length)*1.3),q[2]))
                setattr(l,which,new)
        self.facing = facing
        self.at = self.lines[0].p[0]

    # ---- the guide
    def guide(self, feet, pose, air):
        target, now = pose[0][self.root], pose[1][self.root]
        place, turn = mix(self.place,target,.5), between(self.turns,now)
        self.place, self.turns = target, now
        # What hangs down turns with him about the upright, a moment late: it doesn't twitch with every breath of his chest.
        # Bent over double he has no such turn, and the last one holds.
        z, w = turn[2], turn[3]
        m = math.hypot(z,w)
        sure = clamp((m-.15)/.35)*(FOLLOW if self.ready else 1)
        if sure>0:
            s = (1 if z*self.yaw[0]+w*self.yaw[1]>=0 else -1)/m
            z, w = self.yaw[0]+(z*s-self.yaw[0])*sure, self.yaw[1]+(w*s-self.yaw[1])*sure
            m = math.hypot(z,w) or 1
            self.yaw = (z/m,w/m)
        sin, cos = 2*self.yaw[0]*self.yaw[1], self.yaw[1]**2-self.yaw[0]**2
        self.shown = 1 if cos>.3 else -1 if cos<-.3 else 0       # turned right round, his back is ahead of him in the picture
        upright = clamp((turned(turn,(0.,0.,1.))[2]+.75)/.6)      # upside down in a roll the cloth stays with the body
        px, pz = self.past(air)
        rush, sink = abs(px), max(0.,-pz)
        # Which way along the deck a cloth goes when he lies on it: a tail towards his feet, a mantle on his back out past his head, where it is seen.
        down = turned(turn,(0.,0.,-1.))[1]
        back = turned(turn,(0.,-1.,0.))[2]>.5
        along = 0 if abs(down)<.6 else math.copysign(1,-down)*self.facing*(-1 if back and self.trunk else 1)
        low = clamp((22-place[2]-feet[1])/10)           # 1 as he lies, 0 as he stands or kneels
        for l in self.lines:
            n = l.links
            l.deck = DECK+l.shelf*low
            g = [self.world(add(place,turned(turn,l.root)),feet)]
            for i in range(1,n+1):
                t, side, bound = i/n, math.sin(l.side[i]*math.pi/2), l.link[i]
                hangs = (bound[0]*cos-bound[1]*sin,bound[0]*sin+bound[1]*cos,bound[2])
                d = mix(turned(turn,bound),hangs,(1-self.hang**(.5+2.5*t))*upright)
                share = .3+.7*t
                ahead = -d[1]*side-self.lift*1.3*share*px+self.lift*.9*share*l.flare*cos*side*sink
                high = d[2]+l.over*(1-side*side)*.8+self.lift*share*(.45*rush+.8*sink)
                sway = self.wave*t*math.sin(math.tau*self.hz*self.time-4*t+l.phase+self.phase)
                q = (d[0],ahead-sway*high,high+sway*ahead)
                if self.floor and g[-1][2]<l.deck+.3:
                    q = (q[0],q[1],min(q[2],-.1))           # what lies on the deck stays down
                m = size(q)
                q = add(g[-1],mul(q,l.length[i]/m) if m>.05 else (0.,0.,-l.length[i]))
                for _ in range(2):
                    r = self.clear(l,i,q)
                    if r is q:
                        break
                    q = add(g[-1],mul(sub(r,g[-1]),l.length[i]/max(.01,size(sub(r,g[-1])))))
                if self.floor:
                    q = self.lay(l,g[-1],q,l.length[i],along)
                g.append(q)
            l.guide = g

    def past(self, air):
        """How fast the air goes past him, about 1.4 in a run."""
        x, z = ((v-a*METRE/30)*.19 for v,a in zip(self.speed,air))
        m = math.hypot(x,z)
        return (x*1.5/m,z*1.5/m) if m>1.5 else (x,z)

    def lay(self, l, prev, q, length, way=0):
        """A node under the deck lies on it, as far from the one before as its link is long, on the side it was going to."""
        if q[2]>=l.deck:
            return q
        dz, dx, dy = l.deck-prev[2], q[0]-prev[0], q[1]-prev[1]
        reach = max(math.sqrt(max(0.,length*length-dz*dz-dx*dx)),abs(dy))
        return (q[0],prev[1]+(way or (-self.facing if abs(dy)<.02*length else math.copysign(1,dy)))*reach,l.deck)

    def clear(self, l, i, p):
        """Keeps a node outside his legs and his back, in the picture: its depth stays its own."""
        # Half round he is neither way: the cloth passes his legs instead of catching on them.
        round_ = l.side[i]*self.facing
        if round_<=0:
            return p
        for k in range(0 if self.legs else 4,5 if self.trunk else 4):
            near = l.near[i][k]*round_
            if near<=0:
                continue
            a, ab, inverse = self.body[k]
            off = sub(p,a)
            t = dot(off,ab)*inverse
            if t<0:
                continue
            off = sub(off,mul(ab,min(1.,t)))
            reach = near*near-off[0]*off[0]
            if reach<=0:
                continue
            reach = math.sqrt(reach)
            own = l.own*self.shown*(1 if k<4 else -1)
            if own and t<=1:
                n = mul(front(ab,self.facing),own)
                out = dot(off,n)
                if -2.5*near<out<reach:
                    p = add(p,mul(n,reach-out))
            else:
                out = math.hypot(off[1],off[2])
                if 1e-3<out<reach:
                    p = add(p,(0.,off[1]*(reach/out-1),off[2]*(reach/out-1)))
        return p

    # ---- one tick
    def advance(self, feet, pose, air=(0.,0.)):
        self.time += TICK
        self.speed = tuple(v+((f-t)*2-v)*.245 for v,f,t in zip(self.speed,feet,self.then))
        self.before, self.then = self.then, feet
        for l in self.lines:
            for i in range(l.links+1):
                by = 2*TICK/(TURN_TIME*(.5+.5*i/l.links))
                l.side[i] = clamp(self.facing,l.side[i]-by,l.side[i]+by)
        self.carry(feet,pose)
        self.guide(feet,pose,air)

        # Forces and the wind of the tables, a quarter of them at twice the steps.
        gust = math.sin(6.3*self.time+self.phase*.3)+.4*math.sin(14.7*self.time)
        px, pz = self.past(air)
        # A drawing may put the joint somewhere else at once, as a change of clip does: the cloth goes along with a jump, and trails only a movement.
        jump = sub(self.lines[0].guide[0],self.at)
        jump = (jump[0],jump[1]-(feet[0]-self.before[0]),jump[2]-(feet[1]-self.before[1]))
        jump = mul(jump,JUMP*clamp((size(jump)-1)/3))
        self.at = self.lines[0].guide[0]
        force = (0.,(-self.lift*px-self.wind*gust*self.facing+self.wind*air[0]*(.5+.3*gust))*.25,
                 (-self.gravity+self.lift*(.53*abs(px)-.6*pz))*.25)
        kick = (0.,self.blow[0]*METRE*TICK*BLOW,self.blow[1]*METRE*TICK*BLOW)
        self.blow = (0.,0.)
        for l in self.lines:
            n = l.links
            new = [l.guide[0]]
            for i in range(1,n+1):
                t, p = i/n, l.p[i]
                k = self.stiff*(1.3-.5*t)
                v = mul(sub(p,l.old[i]),self.drag)
                p = l.p[i] = add(p,jump)
                new.append(tuple(p[a]+v[a]+kick[a]*t*math.sqrt(t)+(l.guide[i][a]-p[a])*k+force[a]*t for a in range(3)))
            l.was = [sub(l.p[0],(0,0,0))]+[sub(q,jump) for q in l.p[1:]]
            l.old = [l.guide[0]]+l.p[1:]
            l.p = new
        for _ in range(ITERATIONS):
            for l in self.lines:
                self.relax(l)
            for a,b in zip(self.lines,self.lines[1:]):
                seamed(a,b)
        for l in self.lines:
            self.finish(l)

    def carry(self, feet, pose):
        now = self.bodies(pose)
        at = [self.world(mix(a,b,.5),feet) for a,b in zip(self.bodies_then,now)]
        self.bodies_then = now
        self.body = []
        for k in range(len(BODIES)):
            ab = sub(at[2*k+1],at[2*k])
            self.body.append((at[2*k],ab,1/max(.001,dot(ab,ab))))

    def relax(self, l):
        p, g = l.p, l.guide
        for i in range(1,l.links+1):
            length, axis = l.length[i], sub(p[i],p[i-1])
            m = size(axis)
            fix = mul(axis,(m-length)/m) if m>1e-4 else (0.,0.,0.)
            if i>1:
                p[i-1] = add(p[i-1],mul(fix,.38))
                p[i] = sub(p[i],mul(fix,.62))
            else:
                p[i] = sub(p[i],fix)
            # It never folds back over its root.
            way = mul(sub(g[i],g[i-1]),1/length)
            if dot(sub(p[i],p[i-1]),way)<(.35 if i==1 else .18)*length:
                p[i] = mix(p[i],add(p[i-1],mul(way,length)),.48)
            if i>1:
                on = sub(p[i-1],p[i-2])
                m = size(on)
                most = min(l.bend[i],dot(way,sub(g[i-1],g[i-2]))/l.length[i-1]-.15)
                if m>1e-4 and dot(sub(p[i],p[i-1]),on)<most*length*m:
                    p[i] = mix(p[i],add(p[i-1],mul(on,length/m)),.4)
            p[i] = self.clear(l,i,p[i])
            if self.floor and p[i][2]<l.deck:
                p[i] = (p[i][0],p[i][1],l.deck)

    def finish(self, l):
        """A soft leash, then the last word on its lengths, from the root down."""
        n, p = l.links, l.p
        for i in range(1,n+1):
            most, far = .3+self.leash*i/n, sub(p[i],l.guide[i])
            far = (clamp(far[0],-3,3),far[1],far[2])
            part = size(far)/most
            # Free to half its leash, and never quite at the end of it, so a long run leaves it something to move in.
            if part>.5:
                far = mul(far,(.5+.5*math.tanh((part-.5)*2))/part)
            p[i] = add(l.guide[i],far)
        self.lengths(l,p,0.)
        if self.floor:
            for i in range(1,n+1):
                if p[i][2]<l.deck+.05:
                    o = l.old[i]
                    l.old[i] = (o[0],o[1]+(p[i][1]-o[1])*.4,o[2])       # it drags on the deck

    def lengths(self, l, p, deck):
        for i in range(1,l.links+1):
            axis, length = sub(p[i],p[i-1]), l.length[i]
            m = size(axis)
            if m<1e-4:
                p[i] = add(p[i-1],sub(l.guide[i],l.guide[i-1]))
            elif not SQUEEZE*length<=m<=STRETCH*length:
                p[i] = add(p[i-1],mul(axis,clamp(m,SQUEEZE*length,STRETCH*length)/m))
            if self.floor:
                q = self.lay(l,sub(p[i-1],(0,0,deck)),sub(p[i],(0,0,deck)),length)
                p[i] = add(q,(0,0,deck))

    def drawn(self, pose):
        """Between the last two ticks, sewn to the joint of the very drawing on show, in cell space."""
        part, f = clamp(self.owed/TICK), self.facing
        turn = pose[1][self.root]
        out = Chains()
        out.turn, out.deck = turn, [l.deck-self.feet[1] for l in self.lines] if self.floor else None
        for l in self.lines:
            was, now = (0.,*self.before), (0.,*self.then)
            r = add(pose[0][self.root],turned(turn,l.root))
            sewn = sub((r[0],-r[1]*f,r[2]),mix(sub(l.was[0],was),sub(l.p[0],now),part))
            p, whole = [], clamp((size(sewn)-1)/3)
            for i in range(l.links+1):
                free = mixed((1-i/l.links)**2,1,whole)
                p.append(add(mix(sub(l.was[i],was),sub(l.p[i],now),part),mul(sewn,free)))
            self.lengths(l,p,-self.feet[1])
            out.append([(q[0],-q[1]*f,q[2]) for q in p])
        return out


def seamed(a, b):
    """Two chains of one cloth: it doesn't stretch between them, and they don't change places."""
    for i in range(1,a.links+1):
        j = min(b.links,max(1,round(i*b.links/a.links)))
        want = sub(b.guide[j],a.guide[i])
        m = size(want)
        if m<.3:
            continue
        want = mul(want,1/m)
        gap = sub(b.p[j],a.p[i])
        wide, order = size(gap), dot(gap,want)
        if wide>STRETCH*m:
            push = mul(gap,(wide-STRETCH*m)/wide*.5)
        elif order<.4*m:
            push = mul(want,(order-.4*m)*.5)
        else:
            continue
        a.p[i], b.p[j] = add(a.p[i],push), sub(b.p[j],push)


class Chains(list):
    """Lists of points, the turn of the joint they hang from, and how low each of them may hang, for a cloth that lies on the deck."""
    turn, deck = (0.,0.,0.,1.), None


def curve(p, s):
    """Place and direction on a chain, 0 at the root to 1 at the hem: a Catmull-Rom curve that goes on straight beyond its ends."""
    n = len(p)-1
    s = clamp(s)
    i = min(n-1,int(s*n))
    f = s*n-i
    a = p[i-1] if i else sub(mul(p[0],2),p[1])
    d = p[i+2] if i+2<=n else sub(mul(p[n],2),p[n-1])
    w = [.5*(-f+2*f*f-f**3),.5*(2-5*f*f+3*f**3),.5*(f+4*f*f-3*f**3),.5*(f**3-f*f)]
    v = [.5*(-1+4*f-3*f*f),.5*(-10*f+9*f*f),.5*(1+8*f-9*f*f),.5*(3*f*f-2*f)]
    q = (a,p[i],p[i+1],d)
    return tuple(sum(w[k]*q[k][c] for k in range(4)) for c in range(3)), tuple(sum(v[k]*q[k][c] for k in range(4)) for c in range(3))


def bend(cloth, chains):
    """The places and ink offsets of a cloth's vertices on chains from settle, stream or play."""
    turn, known = getattr(chains,'turn',(0.,0.,0.,1.)), {}
    bind, deck = cloth['chains'], getattr(chains,'deck',None)
    def station(c, s):
        key = (c,round(clamp(s)*20000))
        if key not in known:
            at0, t0 = curve(bind[c],s)
            at, t = curve(chains[c],s)
            t0, t, loose = flat(t0), flat(t), smooth(s/.14)
            if loose<1:
                # The first row lies along the seam of the drawing, whichever way the cloth swings.
                sewn = turned(turn,t0)
                t = flat(mix((0.,sewn[1],sewn[2]),t,loose),t)
            known[key] = at0, t0, across(t0), at, t, across(t)
        return known[key]
    def put(v, k):
        _, t0, n0, _, t, n = k
        a, b = dot(v,t0), dot(v,n0)
        return (v[0],a*t[1]+b*n[1],a*t[2]+b*n[2])
    places, hulls = [], []
    for v,h,ca,cb,sa,sb,w in zip(*(cloth[k] for k in ('place','hull','chainA','chainB','sA','sB','wB'))):
        k = station(ca,sa)
        place, hull = add(k[3],put(sub(v,k[0]),k)), put(h,k)
        if w>0:
            k = station(cb,sb)
            place, hull = mix(place,add(k[3],put(sub(v,k[0]),k)),w), mix(hull,put(h,k),w)
        if deck is not None:
            low = deck[ca]+(deck[cb]-deck[ca])*w
            hull = (hull[0],hull[1],max(low-.4-max(low,place[2]),hull[2]))
            place = (place[0],place[1],max(low,place[2]))
        places.append(place)
        hulls.append(hull)
    return places, hulls


def height(deck):
    """How high the drawing hangs over the deck, mm. deck is the floor in cell space: 0, less while he is in the air, None for no floor at all."""
    return 1e4 if deck is None else -deck


def settle(cloth, pose, deck=0.):
    """The chains at rest in a drawing."""
    c = Cloth(cloth)
    c.settle(pose,(0.,height(deck)))
    return c.drawn(pose)


def stream(cloth, pose, speed=1., frames=60, deck=0.):
    """The chains after some ticks of moving ahead in one drawing. speed 1 is his run, 2 a dash, below 0 he is driven back."""
    c = Cloth(cloth)
    x, z = 0., height(deck)
    c.settle(pose,(x,z),ticks=8)
    for k in range(frames):
        x += RUN*METRE*TICK*speed*min(1,(k+1)/8)
        c.advance((x,z),pose)
    c.feet = (x,z)
    return c.drawn(pose)


def play(cloth, drawings, fps=45., feet=None, facing=None, blow=None, air=(0.,0.)):
    """A movement: yields the chains for each drawing (a pose). feet(t): world metres of his pivot, facing(t): 1 or -1, blow: {drawing: (x, y) m/s}."""
    c = Cloth(cloth)
    for k,pose in enumerate(drawings):
        t = k/fps
        x, y = feet(t) if feet else (0.,0.)
        if blow and k in blow:
            c.blow = blow[k]
        yield c.step(1/fps,pose,(x*METRE,y*METRE),facing(t) if facing else 1.,air)
