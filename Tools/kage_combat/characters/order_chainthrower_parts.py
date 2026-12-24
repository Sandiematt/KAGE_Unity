"""The Chainthrower's wide jingasa, fox menpo, kusarigama and its chain. Upright mm: +X his left, -Y ahead, +Z up.

The chain is solid links on a path that runs from the sickle's butt ring, through the right fist and the left one, to the
weight that hangs under it. In a cast the sickle has left the right hand and the chain pays out from that fist to it.
A clip says where with chain, one value per exposure (frames must differ where it does, see uniq in order_chainthrower.py):
    None              carried: the sickle in the right hand, a loose loop to the left one
    'taut'            the loop drawn straight between the hands
    (ahead, up, angle, bow, flip)
                      thrown: the sickle's point at (ahead, up) mm from his hips and the deck, its handle angle degrees up
                      from forward. bow mm makes the chain sag or trail, flip turns the blade up (a low hook)
"""
from math import cos, sin, radians, pi, tau, atan2, hypot
from mathutils import Vector as V, Matrix
from costume import X, Y, Z, smooth
from parts import Solid, radial
from wardrobe import ArmorCostume, SIDES, axes
from characters.order_chainthrower import between
from characters.order_uniform import Patrol, jingasa, order_mark

PITCH, LENGTH, ACROSS, WIRE = 2.55, 3.9, 2.55, .6        # a link, mm: spacing, outer length, outer width, wire radius
LINKS = 84                                                 # the longest chain in links
BUTT, TIP = V((-8.4,0,0)), V((19,0,-15.6))                 # the sickle's ring and its point, mm from the grip
LOOP = 50       # mm of loose chain between the two fists


def link(solid, c, along, turn, tone):
    """One solid oval link at c. Even links show their face, odd ones their edge, so it reads as a chain."""
    along = along.normalized()
    side = V((1,0,0)) if turn else along.cross(V((1,0,0))).normalized()
    path = [c+along*cos(tau*i/12)*LENGTH/2+side*sin(tau*i/12)*ACROSS/2 for i in range(12)]
    solid.cord(path,WIRE,tone,n=6,loop=True)


def walk(path, pitch):
    """Evenly spaced (point, direction) along a polyline, ends included."""
    lengths = [(b-a).length for a,b in zip(path,path[1:])]
    total = sum(lengths)
    count = max(2,round(total/pitch)+1)
    step = total/(count-1)
    out, i, done = [], 0, 0.
    for k in range(count):
        want = min(total,k*step)
        while i<len(lengths)-1 and done+lengths[i]<want:
            done += lengths[i]
            i += 1
        t = 0 if not lengths[i] else (want-done)/lengths[i]
        out.append((path[i].lerp(path[i+1],t),path[i+1]-path[i]))
    return out


def bezier(a, c, b, n=24):
    return [a*(1-t)**2+c*2*(1-t)*t+b*t*t for t in (i/(n-1) for i in range(n))]


# ---- weapons -----------------------------------------------------------------------------------------------------
def kama():
    """A short sickle: a bound handle with a butt ring, a collar and a hooked blade with its edge in."""
    model = Solid()
    model.profile(V(),Y,Z,[(-7.2,1.25,1.25),(-6.4,1.5,1.5),(-5.4,1.06,1.06),(9.4,1.06,1.06),(10.4,1.14,1.14),
                           (14.4,1.14,1.14),(15.2,1.55,1.55),(18.2,1.5,1.5),(18.9,.9,.9)],
                  ['silvermid','guard','lacquer','guard','lacquer','silver','silvermid','silver'],bevel=.62)
    for x in (-3.6,-.8,2,4.8):
        model.profile(V(),Y,Z,[(x-.75,1.08,1.08),(x,1.34,1.34),(x+.75,1.08,1.08)],['wine','crimson'],n=10)
    model.ring(BUTT,X,Z,1.55,.42,'silver')
    # Spine outside, honed edge inside, a ridge down the middle. From the collar over and back to the point.
    spine = [(16,1.3),(19.4,1.9),(22.6,.3),(24.3,-3.2),(24.1,-8),(22,-12.4),(19,-15.6)]
    edge = [(16,-1.6),(18,-1.3),(19.7,-2.2),(20.7,-4.6),(20.9,-8),(20.1,-11.6),(19,-15.6)]
    rings = []
    for i,(a,b) in enumerate(zip(spine,edge)):
        depth = .75*(1-.82*(i/(len(spine)-1))**2)
        mx, mz = (a[0]+b[0])/2, (a[1]+b[1])/2
        rings.append([V((a[0],0,a[1])),V((mx,-depth,mz)),V((b[0],0,b[1])),V((mx,depth,mz))])
    model.loft(rings,lambda i,j: ('steel','white','silver','steel')[j])
    model.cord([V((x,-.85,z)) for x,z in ((17,.4),(21,.3),(22.5,-3.3),(22.6,-7.6))],[.2,.24,.2,.1],'silvermid',n=6)
    return model


def fundo():
    """The iron weight: an eight-sided bar with a ring, +X away from the chain."""
    model = Solid()
    model.profile(V(),Y,Z,[(.6,1.3,1.3),(1.4,2.8,2.8),(4.8,3.1,3.1),(6.8,2.2,2.2),(7.8,.6,.6)],
                  ['silver','silvermid','steel','silver'],bevel=.55)
    model.profile(V(),Y,Z,[(2.6,3.02,3.02),(3.2,3.3,3.3),(3.8,3.02,3.02)],['crimson','wine'],bevel=.55)
    model.ring(V((0,0,0)),X,Z,1.2,.4,'silver')
    return model


# ---- head --------------------------------------------------------------------------------------------------------
def patrol_hat():
    """The widest jingasa of the Order: a low cone, red cords down to the chin."""
    hat = jingasa(17.6,6.4)
    for side in (-1,1):
        hat.cord([V((side*x,y,z)) for x,y,z in ((7.4,-.2,10.2),(8.1,-2.8,5.4),(7,-5.2,1.6),(3.2,-7,-.6))],
                 [.34,.45,.45,.4],'crimson',n=8)
    for side in (-1,1):
        hat.cord([V((side*3.2,-6.9,-.6)),V((side*3.5,-8.6,-3.4)),V((side*3,-8.3,-7.6))],[.45,.5,.15],'crimson',n=6)
    return hat


def menpo():
    """A shadowed upper face over a pale fox muzzle that covers nose and mouth."""
    face, eyes = Solid(), Solid()
    face.profile(V(),X,Y,[(-1,4.6,5.6,-1),(1,6.6,7,-1),(6,7.3,8.2,-.4),(11,7.2,8.2),(14,5.5,6.5)],
                 ['fold','cloth','fold','lining'])
    face.profile(V(),X,Y,[(5.4,5.9,5.8,3.4),(8,6.6,6.4,3.5),(11,6.4,6.2,3.5),(12.6,5.6,5.6,3.1)],
                 ['skinshade','skin','skinshade'],n=22)
    # The half mask: cheeks and jaw, then the muzzle drawn forward and down to a dark nose.
    face.profile(V(),X,Y,[(-.6,2.6,3.4,5.7),(.8,4.9,5,5),(3.4,6.7,6.2,4.4),(5.9,7,6.6,3.9),(6.8,6.7,6.4,3.8)],
                 ['shade','mask','porcelain','mask'],n=22)
    face.profile(V(),X,Z,[(8,4.2,3.2,-3.6),(11.4,2.9,2.1,-2.9),(13.8,1.5,1.15,-2.7),(14.9,.5,.4,-3)],
                 ['mask','porcelain','lacquer'],bevel=.5)
    face.cord([V((x,-y,z)) for x,y,z in ((-4.9,10.6,2.6),(-2,13.9,1.2),(0,14.4,1.3),(2,13.9,1.2),(4.9,10.6,2.6))],
              [.24,.3,.3,.3,.24],'seam',n=6)
    for side in (-1,1):
        def cheek(a,z,r):
            return V((side*(7.05+r)*sin(a),-3.6-(6.55+r)*cos(a),z))
        for part,tone,depth,strip in (
                (face,'seam',.5,((.14,7,9.6),(.5,6.6,9.9),(.9,7.1,10),(1.24,8.4,9.6))),
                (eyes,'white',.74,((.3,8.1,8.45),(.55,7.75,8.75),(.8,8.05,9),(1.02,8.65,9.05)))):
            part.loft([[cheek(a,z,d) for z,d in ((lo,0),(lo,depth),(hi,depth),(hi,0))] for a,lo,hi in strip],
                      lambda i,j: tone)
    return face, eyes


# ---- costume -----------------------------------------------------------------------------------------------------
class ChainCostume(Patrol, ArmorCostume):
    def position(self, name):
        p = super().position(name)
        # The patrol cuirass is wider than the rig's shoulders.
        if name in ('RightArm','LeftArm','RightForeArm','LeftForeArm'):
            spread = 2.4 if 'Fore' in name else 4.4
            p += self.frame('Spine2')@X*(spread if name.startswith('Left') else -spread)
        return p

    def measure(self):
        sole,body,calves = super().measure()
        hands = min(self.grip(side).z for side in SIDES)
        return sole,min(body,(hands-4.2)*.001),calves

    def clear(self, held):
        height = self.grip(held.side).z
        for _ in range(91):
            a = radians(held.aim)
            low,x = min((p.x*sin(a)+p.z*cos(a),p.x) for p in held.solid.vertices)
            if height+low>=.6*self.ink:
                break
            held.aim += 1 if x*cos(a)>=0 else -1
        a = radians(held.aim)
        return radial(-radians(held.yaw))*cos(a)+Z*sin(a)

    def throw(self, frame):
        """This drawing's chain entry, between those of the exposures around it."""
        plan = self.clip.get('chain')
        if not plan:
            return None
        keys = sorted(zip(self.clip['frames'],range(len(plan))))
        for (a,i),(b,j) in zip(keys,keys[1:]):
            if frame<=b:
                return between(plan[i],plan[j],max(0,min(1,(frame-a)/(b-a))))
        return plan[keys[-1][1]]

    def step(self, frame, travel, cuffs, draw):
        entry = self.throw(frame)
        main, weight = self.held
        right, left = self.grip('Right'), self.grip('Left')
        thrown = isinstance(entry,(tuple,list))
        # The fists stay closed round the chain: neither is a haft the wardrobe should clear or grip.
        weight.at = 'chain'
        main.at = 'chain' if thrown else 'hand'
        main.world = weight.world = None
        for ob in weight.socket.children:
            ob.hide_render = False
        # The weight hangs under the left fist and swings with his steps.
        guide = [left+travel-Z*(i*3.4) for i in range(5)]
        drop = self.solve('Fundo',guide,V((0,0,-.55)),.1,.82,floor=3.2)
        # It swings in front of the near leg, where it can be seen.
        drop = [drop[0]-travel]+[V((min(p.x-travel.x,-9.),p.y-travel.y,p.z-travel.z)) for p in drop[1:]]
        super().step(frame,travel,cuffs,draw)
        if not draw:
            return
        head = self.frame('Head')
        base = self.position('Head')+head@self.skull
        self.eye = (base+head@V((-3.6,-10.2,8.4)))*.001
        if frame<self.clip.get('wake',0):
            self.eyes.hide_render = True
        if self.eyes.hide_render:
            self.eye_facing = False
        self.gear_chain()
        self.draw_chain(entry,main,weight,right,left,drop)

    def place_weapon(self, held, pos, along, flip=False):
        """World matrix of a weapon whose +X points along."""
        a = atan2(along.z,-along.y)
        turn = Matrix.Rotation(-pi/2,3,'Z') @ Matrix.Rotation(-a,3,'Y')
        if flip:
            turn = turn @ Matrix.Rotation(pi,3,'X')
        held.world = Matrix.LocRotScale(pos*.001,turn.to_quaternion(),self.rig.matrix_world.to_scale())

    def draw_chain(self, entry, main, weight, right, left, drop):
        thrown = isinstance(entry,(tuple,list))
        near = min(right.x,-7.)          # the chain runs in front of his body
        path = []
        if thrown:
            ahead, up, angle, bow, flip = entry[:5]
            tip = V((near,-ahead,up))
            a = radians(angle)
            turn = Matrix.Rotation(-pi/2,3,'Z') @ Matrix.Rotation(-a,3,'Y')
            if flip:
                turn = turn @ Matrix.Rotation(pi,3,'X')
            grip = tip-turn@TIP
            grip.x = near
            ring = grip+turn@BUTT
            main.world = Matrix.LocRotScale(grip*.001,turn.to_quaternion(),self.rig.matrix_world.to_scale())
            hand = V((near,right.y,right.z))
            mid = hand.lerp(ring,.5)
            away = (ring-hand)
            normal = V((0,-away.z,away.y)).normalized()
            if normal.z>0:
                normal = -normal
            path = bezier(ring,mid+normal*bow*2,hand,28)
            for p in path:
                p.z = max(2.3,p.z)         # it drags along the deck, not under it
        else:
            a = radians(main.aim)
            turn = Matrix.Rotation(-pi/2-radians(main.yaw),3,'Z') @ Matrix.Rotation(-a,3,'Y')
            ring = right+turn@BUTT
            path = [ring,V((near,right.y,right.z))]
        # From the right fist to the left one: a loose loop that lags behind him.
        start = path[-1]
        gap = (left-start).length
        sag = 0 if entry=='taut' else min(22,max(7,(max(0,LOOP*LOOP-gap*gap))**.5*.5))
        if thrown:
            sag *= .45
        sway = V((0,self.velocity.length*.0,0))
        loop = []
        for i in range(1,21):
            t = i/20
            p = start.lerp(left,t)
            p.x = start.x+(left.x-start.x)*t**4
            p.z -= sag*4*t*(1-t)
            p += sway*sin(pi*t)
            p.z = max(1.6,p.z)
            loop.append(p)
        path += loop
        # And out of it again to the weight.
        path += [V((left.x,left.y,left.z))] + drop[1:]
        end, along = drop[-1], (drop[-1]-drop[-2]).normalized()
        # Near the deck it lies down instead of sinking in.
        low = 3.4-end.z
        if along.z*7.8<low:
            z = min(1,low/7.8)
            flat = V((along.x,along.y,0))
            along = (flat.normalized() if flat.length>.01 else -Y)*(1-z*z)**.5+Z*z
        self.place_weapon(weight,end,along)
        links = walk(path,PITCH)
        assert len(links)<=LINKS, ('the chain needs',len(links),'links')
        for i in range(LINKS):
            name = 'Link %02d'%i
            if i<len(links):
                solid = Solid()
                link(solid,links[i][0],links[i][1],i%2,'steel' if i%2 else 'silver')
                self.articulated(name,'Hips',solid,.4).hide_render = False
            elif name in self.parts:
                self.parts[name].hide_render = True

    def gear_chain(self):
        """The bandolier of chain across his chest and a spare coil at the back of the belt."""
        chest, hips = self.frame('Spine2'), self.frame('Hips')
        top = self.position('Neck')+chest@V((5.4,-6.2,-1.6))
        middle = self.position('Spine1')+chest@V((0,-10.4,1.2))
        low = self.position('Hips')+hips@V((-6.6,-9.4,1.6))
        band = Solid()
        for i,(p,along) in enumerate(walk(bezier(top,middle*2-(top+low)*.5,low,20),2.6)[:18]):
            link(band,p,along,i%2,'silvermid' if i%2 else 'silver')
        self.articulated('Chain bandolier','Spine2',band,.45)
        coil = Solid()
        seat = self.position('Hips')+hips@V((-4.4,9.6,1.6))
        u, v = hips@Y, hips@Z
        for ring,(radius,lift,out) in enumerate(((5.4,0,0),(4.8,-1.8,.9),(4.2,1.4,1.7))):
            loop = [seat+hips@X*out*-1+u*cos(tau*i/40)*radius*.72+v*(sin(tau*i/40)*radius+lift) for i in range(41)]
            for i,(p,along) in enumerate(walk(loop,2.6)):
                link(coil,p,along,(i+ring)%2,'silvermid' if i%2 else 'steel')
        self.articulated('Chain coil','Hips',coil,.4)
