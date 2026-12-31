"""The Hall Breaker: a bare trunk, a mane of knotted rope, half a shoulder plate, wrapped forearms and an axe as wide as his chest. Millimetres, upright: +X his left,
-Y ahead, +Z up.

Clip fields read here, beside those of moves.py. Each is one value, or one per exposure:
  hands   0 to 1: how far his left hand is on the haft. 0 leaves it where the take has it, 1 closes it on the haft
  slide   how far up the haft that hand is, mm from the right one
  haul    (forward, up) mm by which the right hand is moved off the take's place, one pair or one per exposure
  roll    degrees the axe is turned about its haft: 90 lays it flat on the deck, 180 turns the edge over
  bite    how deep the edge stands in the deck, mm. What is under the boards is not drawn
  steps   [(side, from, to, mm)] in source time: a foot the take drags over the deck is lifted that far on its way
"""
from math import cos, exp, pi, radians, sin, sqrt, tau
from mathutils import Matrix, Vector as V
from characters.order_guard_parts import veil
from costume import X, Y, Z
from parts import Solid, radial
from wardrobe import SIDES, ArmorCostume, axes

SKULL = V((0,.4,8.4))       # the middle of his scalp, seen from the Head joint


def noise(k):
    """A fixed scatter, 0 to 1."""
    return (sin(k*12.9898+4.1)*43758.5453)%1


def twisted(solid, path, radii, tones, n=9, turn=.55):
    """A rope: its strands run round it. tones(i, j) is the paint of strand j between the points i and i+1."""
    rings, u = [], None
    for i,p in enumerate(path):
        axis = (path[min(i+1,len(path)-1)]-path[max(i-1,0)]).normalized()
        u = axis.orthogonal() if u is None else u
        u = (u-axis*u.dot(axis)).normalized()
        v = axis.cross(u)
        rings.append([p+(u*cos(tau*j/n+turn*i)+v*sin(tau*j/n+turn*i))*radii[i]*(1.06 if j%3 else .86) for j in range(n)])
    solid.loft(rings,tones)


def great_axe():
    """One crescent, wider than his chest and chipped once, on a short bound haft, with a blunt poll behind it."""
    axe = Solid()
    axe.profile(V(),Y,Z,[(-13,1.5,1.5),(-11,2.3,2.3),(-9.4,2.3,2.3),(-9,1.35,1.35),(27,1.4,1.4),(27.5,1.9,1.9),(29.5,1.9,1.9),(30,1.45,1.45),
                         (41,1.5,1.5),(41.5,2.5,2.7),(56.5,2.5,2.7),(57.5,1.5,1.7),(60,.5,.6)],
                ['guard','lit','guard','haft','bone','guard','bone','haft','guard','lit','guard','lit'],n=12)
    for i in range(12):         # the binding of the grip
        axe.profile(V(),Y,Z,[(-7+i*2.8,1.62,1.62),(-5.6+i*2.8,1.62,1.62)],['wrapdark' if i%3==2 else 'wrap'],n=12)
    # The blade in stations from the haft to the edge: how far down it is, where its two horns are, how thick.
    stations = [(1.5,43,55,1.6),(-4,43.5,54.5,1.4),(-9,41.5,56.5,1.2),(-13.5,37,61,1.05),(-17.5,31.5,66.5,.9),(-20.5,27,71,.55)]
    def across(depth, lo, hi, thick, t):
        x = lo+(hi-lo)*t
        bow = depth-(3.1*(1-(2*t-1)**2) if depth<-10 else 0)
        chip = 2.4*exp(-((t-.3)/.06)**2) if depth<-15 else 0
        return V((x,thick,bow+chip)), V((x,-thick,bow+chip))
    # Sections from horn to horn, so that the long edge is a side of the blade and not the lid of a loft.
    n = 36
    rings = []
    for j in range(n+1):
        side = [across(*s,j/n) for s in stations]
        rings.append([p for p,_ in side]+[q for _,q in side[::-1]])
    axe.loft(rings,lambda i,j: ('guard','steel','steel','steel','edge','edge','edge','steel','steel','steel','guard','guard')[j])
    # The lids at its horns bend with them: quads, where one flat lid would lie across the hollow.
    m, start, end = 2*len(stations), len(axe.vertices)-(n+1)*2*len(stations), len(axe.vertices)-2*len(stations)
    del axe.faces[-2:], axe.colors[-2:]
    for ring in (start,end):
        axe.faces += [(ring+i,ring+i+1,ring+m-2-i,ring+m-1-i) for i in range(len(stations)-1)]
        axe.colors += ['guard','steel','steel','steel','edge']
    axe.profile(V((49,0,2)),X,Y,[(0,5,2.2),(4,4.2,2.3),(4.4,5.2,3.3),(8.2,5.2,3.3),(9,4.4,2.6)],['guard','bone','lit','guard'],bevel=.66)
    return axe


class BreakerCostume(ArmorCostume):
    def __init__(self, rig, body, emission, who):
        self.time, self.moved, self.stepping = 0, {}, False
        super().__init__(rig,body,emission,who)
        # Where each rope leaves his scalp: degrees round from the brow, height, and how long it is.
        self.ropes = []
        for row,(count,up,long) in enumerate(((6,.93,23),(8,.6,25),(7,.15,20))):
            for i in range(count):
                deg = 78+204*(i+.5)/count if row else 40+280*(i+.5)/count
                self.ropes.append((radians(deg),up,long*(.82+.36*noise(len(self.ropes)*3+1)),len(self.ropes)))

    # ---- fields ----
    def field(self, name, default):
        """A clip field on this drawing, eased between its exposures."""
        value = self.clip.get(name,default)
        if not isinstance(value,list):
            return value
        found = sorted(dict(zip(self.clip['frames'],value)).items())
        mix = lambda u,v,t: tuple(a+(b-a)*t for a,b in zip(u,v)) if isinstance(u,tuple) else u+(v-u)*t
        if self.time<=found[0][0]:
            return found[0][1]
        for (a,u),(b,v) in zip(found,found[1:]):
            if self.time<=b:
                return mix(u,v,(self.time-a)/(b-a))
        return found[-1][1]

    def lifted(self, side):
        """How high a step carries his foot over the take's, mm."""
        return sum(mm*sin(pi*(self.time-a)/(b-a)) for who,a,b,mm in self.clip.get('steps',()) if who==side and a<self.time<b)

    def position(self, name):
        p = super().position(name)
        for side in SIDES:
            if self.stepping and name in (side+'Foot',side+'Leg'):
                high = self.lifted(side)
                p = p+Z*high*(1 if 'Foot' in name else .55)-Y*(0 if 'Foot' in name else high*.45)
        return p

    def measure(self):
        for boot,origin in self.moved.items():
            boot.location = origin
        self.moved.clear()
        self.stepping = False
        return super().measure()

    def articulated(self, name, parent, solid, line=.6):
        """Nothing he wears goes through the deck, lying, kneeling or rolling."""
        solid.vertices = [V((p.x,p.y,max(.35,p.z))) for p in solid.vertices]
        return super().articulated(name,parent,solid,line)

    # ---- trunk ----
    def sections(self):
        hips, low, mid, high = (self.frame(n) for n in ('Hips','Spine','Spine1','Spine2'))
        a, b, c, d, neck = (self.position(n) for n in ('Hips','Spine','Spine1','Spine2','Neck'))
        # Centre, frame, half width, front, back: a barrel, as thick at the belt as at the ribs, under a yoke of shoulder and nape.
        return [(a+hips@V((0,0,-3)),hips,10.6,10.2,9.4), (a.lerp(b,.8),low,11.6,12,9.4), (c,mid,12.6,12,10.4),
                (d,high,14.8,9.8,12.8), (d.lerp(neck,.52),high,15.2,7.6,14.4), (d.lerp(neck,.9),high,11.6,6.2,13),
                (neck+high@V((0,1.6,3)),high,7.4,5.4,8.6)]

    def at(self, k, deg, lift=0):
        """A point of his trunk: section k, deg round from ahead (his right is below 0), lift mm off the skin."""
        i = max(0,min(len(self.stack)-2,int(k)))
        f = k-i
        (p,q,w,fr,bk),(p2,q2,w2,fr2,bk2) = self.stack[i], self.stack[i+1]
        w, fr, bk = w+(w2-w)*f, fr+(fr2-fr)*f, bk+(bk2-bk)*f
        a, r = radians(deg), abs((deg+180)%360-180)
        c, s = cos(a), sin(a)
        square = 1/(abs(s)**2.6+abs(c)**2.6)**(1/2.6)
        swell = max(0,1-abs(k-3.5)/.95)*(.8*exp(-((r-40)/28)**2)-.7*exp(-(r/8)**2))       # the slabs of his chest
        swell += max(0,1-abs(k-3.7)/1.3)*(1.7*exp(-((r-142)/22)**2)-1.0*exp(-((r-180)/9)**2))    # and of his back
        return p.lerp(p2,f)+q.slerp(q2,f*f*(3-2*f))@V(((w+lift)*s*square,-((fr if c>0 else bk)+lift+swell)*c*square,0))

    @staticmethod
    def muscle(k, deg):
        """The paint of his skin at a place: the lines between the muscles, and a light on the top of each."""
        r = abs((deg+180)%360-180)
        if r<100:
            under = 3.05-.22*sin(max(0,min(1,(r-6)/74))*pi)       # the lower edge of the chest
            if abs(k-under)<.075 and 5<r<84:
                return 'crease'
            if r<4.5 and 1<k<4.4:
                return 'crease'
            if under+.42<k<4.15 and 20<r<58:
                return 'skinlit'
            if k<under and r<34:                                  # the belly, in rows
                row = (k-.95)/.62
                if abs(r-31)<3.2 or (row>0 and row%1<.13):
                    return 'crease'
                return 'skinlit' if .3<row%1<.72 and 9<r<25 else 'skin'
            if 1.7<k<under and 46<r<92 and ((k*2.1+r/46)%1)<.3:   # the ribs under his arm
                return 'crease'
            return 'skin'
        if r>174 and 1<k<5:
            return 'crease'
        if abs(k-(4.35-.9*((r-104)/70)**2))<.075 and r<168:       # the lower edge of the shoulder blade
            return 'crease'
        if abs(r-150)<3 and k<2.9:
            return 'crease'
        return 'skinlit' if (2.2<k<3 and 116<r<140) or (4.5<k<5 and 130<r<160) else 'skin'

    def cuirass(self, spec):
        self.stack = self.sections()
        body, n, levels = Solid(), 96, [i*.125 for i in range(49)]
        body.loft([[self.at(k,360*j/n) for j in range(n)] for k in levels],
                  lambda i,j: 'cloth' if i<6 else self.muscle(levels[i]+.06,360*(j+.5)/n))
        self.articulated('Trunk','Spine1',body)
        # A belt of black hide as wide as a hand, three iron plates on it, and a rope over it with a knot on the side he shows.
        belt = Solid()
        rows = [(.62,.3),(.62,1.5),(.72,1.9),(1.28,1.9),(1.36,1.5),(1.36,.3)]
        belt.loft([[self.at(k,360*j/40,h) for j in range(40)] for k,h in rows],['lit','lit','lacquer','lit','lacquer'])
        self.articulated('Belt','Hips',belt)
        cord = Solid()
        for s in range(2):
            path = []
            for i in range(84):
                deg = 360*i/84
                here, out = self.at(.98+.12*cos(radians(deg+90)),deg,2.4), self.at(1,deg,4)-self.at(1,deg,2)
                a = tau*(9*i/84+s/2)
                path.append(here+out.normalized()*(.85*cos(a))+self.frame('Hips')@Z*(1.05*sin(a)))
            cord.cord(path,1.15,lambda i,j: 'rope' if j<4 else 'ropedark',n=8,loop=True)
        self.articulated('Rope belt','Hips',cord)

    def gorget(self):
        q, head = self.frame('Spine2'), self.frame('Head')
        base, top = self.position('Neck'), self.position('Head')+head@V((0,.8,6))
        neck = Solid()
        neck.cord([base-q@Z*4+q@Y*1.5,base.lerp(top,.5)+q@Y*1.4,top],[8.2,6.6,5.6],lambda i,j: 'skin',n=18)
        self.articulated('Throat','Neck',neck)

    # ---- legs ----
    def leg(self, side, leg):
        knee, ankle = self.position(side+'Leg'), self.position(side+'Foot')
        self.articulated(side+' hakama',side+'UpLeg',leg)
        size, length = self.who['limbs']['shin'], (ankle-knee).length
        u, v = axes(ankle-knee,self.frame(side+'Leg')@X)
        shin = Solid()
        # Trousers torn off under the knee, then rope and bone linen down to the boot.
        ring = lambda t, w, rag=0: [knee+(ankle-knee)*(t+(rag*(.5+.5*sin(j*2.4)) if rag else 0))+(u*cos(tau*j/20)+v*1.08*sin(tau*j/20))*size*w for j in range(20)]
        shin.loft([ring(-.12,.9),ring(.08,1.26),ring(.22,1.32),ring(.3,1.36,.12),ring(.29,1.0,.1)],['cloth','cloth','fold','seam'])
        shin.loft([ring(.2+.115*i+d,w) for i in range(7) for d,w in ((0,.96-.035*i),(.095,1.02-.035*i))],
                  lambda i,j: 'wrapdark' if i%2 else 'wrap' if (i//2)%3 else 'wrapdark')
        self.articulated(side+' shin',side+'Leg',shin)

    # ---- arms ----
    def top(self, side):
        """His shoulders are set wider than the skeleton's."""
        return self.position(side+'Arm')+self.frame('Spine2')@V((5.2*(-1 if side=='Right' else 1),0,.4))

    @staticmethod
    def bent(shoulder, elbow, hand, upper, lower):
        """The elbow of an arm that must end at hand, bent the way the source bends it. A reach past its length stretches it."""
        line = hand-shoulder
        k = max(1,line.length/(upper+lower-.1))
        upper, lower = upper*k, lower*k
        d = max(abs(upper-lower)+.2,line.length)
        axis = line.normalized()
        pole = (elbow-shoulder)-axis*(elbow-shoulder).dot(axis)
        pole = pole.normalized() if pole.length>.2 else (-Z-axis*-axis.z).normalized()
        along = (upper**2+d**2-lower**2)/(2*d)
        return shoulder+axis*along+pole*sqrt(max(0,upper**2-along**2))

    def swung(self, held):
        """The world turn of the axe: its aim in the picture, and its heading."""
        return Matrix.Rotation(-pi/2-radians(held.yaw),3,'Z') @ Matrix.Rotation(-radians(held.aim),3,'Y') @ Matrix.Rotation(radians(self.field('roll',0.)),3,'X')

    def arms(self):
        held = self.held[0]
        right = self.grip('Right')
        ahead, up = self.field('haul',(0,0))
        right += V((0,-ahead,up))
        reach = {side:((self.position(side+'ForeArm')-self.position(side+'Arm')).length*1.04,(super(BreakerCostume,self).grip(side)-self.position(side+'ForeArm')).length*1.04) for side in SIDES}
        bite = 0. if self.falls else self.field('bite',0.)
        low = lambda: right.z+min((self.swung(held)@p).z for p in held.solid.vertices)
        if self.falls:
            right = right+Z*max(0,.6*self.ink-low())       # it lies on the deck, and the hand with it
        else:
            way = .5 if cos(radians(held.aim))>=0 else -.5
            for _ in range(140):
                if low()>=.6*self.ink-bite:
                    break
                held.aim += way
        turn = self.swung(held)
        haft = turn@X
        held.world = Matrix.LocRotScale(right*.001,turn.to_quaternion(),self.rig.matrix_world.to_scale())
        self.edge_in_deck(held,bite>0,right,turn)
        for side in SIDES:
            shoulder, elbow = self.top(side), self.position(side+'ForeArm')
            hand = right if side=='Right' else super().grip('Left')
            on = 1. if side=='Right' else self.field('hands',0.) if not self.falls else 0.
            if side=='Left' and on:
                there = right+haft*self.field('slide',16.)
                hand = hand.lerp(there,on)
            elbow = self.bent(shoulder,elbow,hand,*reach[side])
            self.arm(side,shoulder,elbow,hand)
            self.fist(side,elbow,hand,haft if on>.55 else None)
        self.plate()

    def edge_in_deck(self, held, bites, right, turn):
        """Flatten what is under the boards, so that the axe is seen to stand in them."""
        ob = self.parts['Held weapon']
        if not bites and not getattr(self,'cut_off',False):
            return
        self.cut_off = bites
        for v,p in zip(ob.data.vertices,held.solid.vertices):
            if bites:
                w = right+turn@p
                w.z = max(w.z,.7)
                p = turn.inverted()@(w-right)
            v.co = p
        ob.data.update()

    def arm(self, side, shoulder, elbow, hand):
        limbs = self.who['limbs']
        arm, fore = elbow-shoulder, hand-elbow
        up, low = arm.normalized(), fore.normalized()
        inside = low-up*low.dot(up)
        inside = inside.normalized() if inside.length>.08 else axes(arm,self.frame(side+'Arm')@Y)[0]
        flank = up.cross(inside)
        flesh, big = Solid(), limbs['sleeve']
        rings = []
        for t,r,front,rear in ((-.3,.55,0,0),(-.16,.96,.05,.05),(.04,1.2,.1,.1),(.2,1.14,.1,.12),(.3,.98,.12,.14),(.5,1.0,.3,.16),(.68,.95,.3,.1),(.84,.82,.12,.05),(1,.76,0,.05),(1.12,.6,0,0)):
            rings.append([shoulder+arm*t+(inside*(cos(a)*(1+(front if cos(a)>0 else rear)))+flank*sin(a))*(r*big) for a in (tau*j/20 for j in range(20))])
        flesh.loft(rings,lambda i,j: 'crease' if i==3 and j%20 not in (9,10,11) else 'skinlit' if i in (1,2,5) and j in (3,4,5,14,15,16) else 'skin')
        flesh.cord([elbow-fore*.1,elbow+fore*.2,elbow+fore*.4],[limbs['forearm']*.95,limbs['forearm']*1.12,limbs['forearm']],'skin',n=16)
        self.articulated(side+' arm',side+'Arm',flesh)
        # The wraps are as thick as the arm: linen in turns, two of rope, and a loose end.
        size = limbs['forearm']
        u, v = axes(fore,self.frame(side+'ForeArm')@Y)
        wrap = Solid()
        turns = 9
        spans = []
        for i in range(turns):
            t, w = .06+i*.095, (1.0,1.14,1.2,1.19,1.14,1.06,.98,.9,.84)[i]
            spans += [(fore.length*t,size*(w-.07),size*(w-.07)),(fore.length*(t+.03),size*w,size*w),(fore.length*(t+.083),size*w,size*w)]
        wrap.profile(elbow,u,v,spans,lambda i,j: 'wrapdark' if i%3!=1 else 'rope' if i//3 in (2,7) else 'wrap',n=16)
        self.articulated(side+' wraps',side+'ForeArm',wrap)

    def fist(self, side, elbow, hand, haft):
        fore = (hand-elbow).normalized()
        solid, size = Solid(), 1.3
        back = self.frame(side+'Hand')@X*(1 if side=='Left' else -1)
        back = back-fore*back.dot(fore)
        back = back.normalized() if back.length>.1 else fore.orthogonal().normalized()
        thumb = fore.cross(back)*(1 if side=='Left' else -1)
        if haft is not None:
            u, v = axes(haft,fore)
            solid.cord([hand-fore*4.2,hand-fore*1.2],[2.8,3.3],'skin',n=12)
            for i in range(4):
                solid.cord([hand+haft*(-3+i*1.95)+u*(cos(tau*k/14)*2.6)+v*(sin(tau*k/14)*2.45) for k in range(14)],1.15,'skin',n=8,loop=True)
            solid.cord([hand+haft*3.4-fore*2.2,hand+haft*4+u*.4,hand+haft*3.7+u*2.4+v*1.2],[1.1,1.2,.8],'skin',n=8)
        else:
            solid.vertices = [hand+(fore*(p.x+.4)+back*p.y+thumb*p.z)*size for p in self.knuckles.vertices]
            solid.faces, solid.colors = self.knuckles.faces, ['skin']*len(self.knuckles.faces)
        name = ' grip' if haft is not None else ' bare fist'
        self.articulated(side+name,side+'Hand',solid)
        for each in (' grip',' bare fist'):
            if side+each in self.parts:
                self.parts[side+each].hide_render = each!=name

    def plate(self):
        """What is left of his armour: three lames over the near shoulder, the lowest broken off in teeth, on a strap across his chest."""
        q = self.frame('Spine2')
        shoulder, elbow = self.top('Right'), self.position('RightForeArm')
        out = q@V((-1,0,.34)).normalized()
        along = (elbow-shoulder).normalized()
        down = (along*.3-q@Z*.7).normalized()
        axis = down.cross(out).normalized()
        out = axis.cross(down)
        plate = Solid()
        centre, n = shoulder+out*.6+down*1.2, 30
        def ring(z, r, break_=0.):
            points = []
            for j in range(n+1):
                a = (j/n-.5)*3.1
                tooth = break_*(1.6*abs(((j*.31+.2)%1)*2-1)+1.5*exp(-((j-9)/2.2)**2)+2.6*exp(-((j-22)/3.)**2))
                points.append(centre+down*(z-tooth)+(out*cos(a)+axis*sin(a)*.95)*r)
            return points
        lames = [((-10.6,2.2),(-9.4,6.4),(-5.6,9.4),(-4.9,9.8)),((-6,8.9),(-5.1,9.8),(-1.8,10.6),(-1.1,11)),((-2.1,9.9),(-1.4,10.8),(3.4,11.6),(4.6,11.8))]
        for i,rows in enumerate(lames):
            broken = 1. if i==2 else 0.
            sheet = [ring(z,r,broken if m>1 else 0) for m,(z,r) in enumerate(rows)]
            inner = [ring(z,r-.9,broken if m>1 else 0) for m,(z,r) in enumerate(rows)][::-1]
            plate.loft([[row[j] for row in sheet+inner] for j in range(n+1)],
                       lambda j,m,i=i: ('guard','lacquer' if (j//3)%5 else 'lit','bone' if i<2 else 'edge')[m] if m<3 else 'seam')
        # The one mark of yellow on him: the tally of the hall he broke first, wired to the second lame.
        spot = centre+down*-3.3+(out*cos(-.12)+axis*sin(-.12))*10.4
        plate.profile(spot,axis,down,[(-.6,2.5,3.1),(.35,2.5,3.1)],['mark'],n=4)
        self.articulated('Broken plate','RightArm',plate)
        strap = Solid()
        path = [(5.05,-128),(5.25,-96),(5.0,-66),(4.5,-44),(3.9,-20),(3.25,6),(2.75,34),(2.4,62),(2.4,92),(2.7,124),(3.4,150),(4.2,178),(4.75,206),(5.0,230)]
        rings = []
        for i,(k,deg) in enumerate(path):
            a, b = path[max(0,i-1)], path[min(len(path)-1,i+1)]
            here = self.at(k,deg,.9)
            on = (self.at(b[0],b[1],.9)-self.at(a[0],a[1],.9)).normalized()
            away = (self.at(k,deg,2)-here).normalized()
            across = away.cross(on).normalized()*1.7
            rings.append([here-across-away,here-across+away*.4,here+across+away*.4,here+across-away])
        strap.loft(rings,['lacquer']*len(rings))
        self.articulated('Strap','Spine1',strap)

    # ---- the mane ----
    def mane(self, frame, travel, speed, draw):
        """Rope in place of hair, each strand its own chain. It stands off his scalp, falls behind him and swings as he turns."""
        q, head = self.frame('Head'), self.position('Head')
        back = self.frame('Spine2')
        body = [(self.position('Spine1')+travel,self.position('Neck')+travel,10.5)]
        hair = Solid()
        for a,up,long,k in self.ropes:
            flat = sqrt(max(0,1-up*up))
            out = q@(radial(a)*flat+Z*up)
            root = head+q@(SKULL+V((7.3*flat*sin(a),-8.4*flat*cos(a),8.0*up)))
            wild = noise(k*5+2)-.5
            sweep = (q@(radial(a)*.7+Y*.8+Z*(.35+1.1*wild))).normalized()
            fall = (Z*(-1.2+.9*wild)+back@Y*(.25+.45*noise(k+31))+q@radial(a)*.4).normalized()
            guide, p = [root-out*1.5+travel], root+out*2.6+sweep*1.6
            guide.append(p+travel)
            for i in range(2,7):
                t = min(1,(i-.6)/2.4)
                p = p+(sweep*(1-t)+fall*t).normalized()*(long/5)
                guide.append(p+travel)
            chain = self.solve(f'Rope {k}',guide,V((0,.1+.55*speed,-.16+.05*sin(frame*.17+k))),.3,.7,body,1.6)
            if not draw:
                continue
            path = [c-travel for c in chain]
            path = [path[0]]+[(path[i-1]+path[i]*6+path[i+1])/8 for i in range(1,len(path)-1)]+[path[-1]]
            fine = []
            for i in range(len(path)-1):
                fine += [path[i].lerp(path[i+1],t) for t in (0,.34,.67)]
            fine.append(path[-1])
            thick = 2.1+.45*noise(k+9)
            radii = [thick*(1.12 if i==len(fine)-3 else .8 if i==len(fine)-2 else 1.0) for i in range(len(fine))]
            twisted(hair,fine,radii,lambda i,j: 'lacquer' if i==len(fine)-4 else 'ropedark' if j%3==0 else 'rope')
        if draw:
            cap = Solid()
            cap.profile(head+q@V((0,.6,8.4)),q@X,q@Y,[(1.2,7.5,8.2),(4.4,6.8,7.6),(6.8,4.6,5.2),(8,1.6,2)],['ropedark','ropedark','rope'],n=20)
            self.articulated('Scalp','Head',cap)
            self.articulated('Rope mane','Head',hair)

    def step(self, frame, travel, cuffs, draw):
        self.time, self.stepping = frame, True
        for side in SIDES if draw else ():
            high = self.lifted(side)
            if high:
                boot = self.parts[side+' boot']
                self.moved[boot] = boot.location.copy()
                turn = (self.rig.matrix_world @ self.bone(side+'Foot').matrix).to_3x3()
                boot.location += turn.inverted() @ (Z*high*.001)
        super().step(frame,travel,cuffs,draw)
        self.mane(frame,travel,min(1.4,self.velocity.length*.19),draw)
        if draw and frame<self.clip.get('wake',0):
            self.eyes.hide_render = True
            self.eye_facing = False

    def anchors(self):
        found = dict(scabbard=None)
        for side in SIDES:
            b = self.bone(side+'Foot')
            found['foot'+side[0]] = self.rig.matrix_world @ b.head.lerp(b.tail,.84)+Z*self.lifted(side)*.001
        return found
