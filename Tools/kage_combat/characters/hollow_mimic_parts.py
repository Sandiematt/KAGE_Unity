"""The Mimic's broken mask, eared hood, quills, ash scarf, ragged hakama and crescents. Needs Blender. Millimetres, upright: +X its left, -Y ahead, +Z up.

What is rigid is modelled once: mounted on its bone, or kept as an array of its own and turned into place (Shell.rigid). What bends is worked out as arrays.
Its faces and paints are those of the first drawing (dress), so a drawing costs only its points.
"""
from math import atan2, cos, pi, radians, sin, sqrt, tau
import bpy
import numpy as np
from mathutils import Quaternion, Vector as V
from costume import X, Y, Z
from parts import Solid, radial
from wardrobe import PADS, ArmorCostume, SIDES, axes
from characters.hollow_mimic import GUARD, TIP
from characters.hollow_parts import SKULL, surface
from characters.kuroe_parts import keyed


def curve(points, fine=3):
    """Catmull-Rom through points, fine steps between two of them."""
    out = []
    for i in range(len(points)-1):
        a, b, c, d = points[max(0,i-1)], points[i], points[i+1], points[min(len(points)-1,i+2)]
        for k in range(fine):
            t = k/fine
            out.append((b*2+(c-a)*t+(a*2-b*5+c*4-d)*t*t+(b*3-a-c*3+d)*t**3)*.5)
    return out+[points[-1]]


def supple(path, most):
    """The path with no corner sharper than most (radians): heavy cloth bends, it does not break."""
    out, before = path[:1], None
    for a,b in zip(path,path[1:]):
        on, length = (b-a).normalized(), (b-a).length
        if before is not None:
            turn = before.angle(on,0.)
            if turn>most:
                on = before.slerp(on,most/turn) if turn<3.1 else before
        out.append(out[-1]+on*length)
        before = on
    return out


def table(values):
    """A keyed table for np.interp, which holds its ends as keyed does."""
    return tuple(np.array(c,dtype=float) for c in zip(*values))


def units(rows):
    """Rows of vectors, each made one long."""
    return rows/np.maximum(1e-9,np.linalg.norm(rows,axis=-1,keepdims=True))


def circle(n):
    a = np.arange(n)*tau/n
    return np.cos(a)[:,None], np.sin(a)[:,None]


class Shell:
    """The lofts of one part, as arrays of points. solid() gives them faces and paints, as Solid.loft does."""
    def __init__(self):
        self.lofts = []

    def loft(self, rings, tones, loop=False):
        self.lofts.append((np.asarray(rings,dtype=float),tones,loop))

    def cord(self, path, radii, paint, n=10, loop=False):
        """Solid.cord with its rings worked out at once."""
        u, us, vs = None, [], []
        for i,p in enumerate(path):
            a = path[i-1] if i or loop else p
            b = path[(i+1)%len(path)] if loop else path[min(i+1,len(path)-1)]
            axis = (b-a).normalized()
            if u is None:
                u = axis.orthogonal()
            u = (u-axis*u.dot(axis)).normalized()
            us.append(u[:]), vs.append(axis.cross(u)[:])
        c, s = circle(n)
        r = np.array(radii if isinstance(radii,list) else [radii]*len(path))[:,None,None]
        self.loft(np.array([p[:] for p in path])[:,None]+(np.array(us)[:,None]*c+np.array(vs)[:,None]*s)*r,
                  paint if callable(paint) else [paint]*len(path),loop)

    def rigid(self, model, origin, x, y, z):
        """A Solid modelled about its own origin, turned to three axes and put in its place."""
        if not hasattr(model,'array'):
            model.array = np.array([p[:] for p in model.vertices])
        self.lofts.append((model.array@np.array((x[:],y[:],z[:]))+np.array(origin[:]),model,None))

    def points(self):
        return np.concatenate([rings.reshape(-1,3) for rings,_,_ in self.lofts])

    def solid(self):
        whole = Solid()
        for rings,tones,loop in self.lofts:
            if loop is None:
                start = len(whole.vertices)
                whole.vertices.extend(V(p) for p in rings)
                whole.faces.extend(tuple(i+start for i in f) for f in tones.faces)
                whole.colors.extend(tones.colors)
            else:
                whole.loft([[V(p) for p in ring] for ring in rings],tones,loop)
        return whole


# ---- head --------------------------------------------------------------------------------------------------------
# The lower edge of the half mask by angle from the nose: snapped off, never cut.
BROKEN = [(0,3.0),(.16,4.3),(.3,2.7),(.52,4.5),(.7,3.3),(.9,5.6),(1.06,4.9),(1.3,7.4)]


def echo_face():
    """Kage's black face with half a mask on it. His eye, but too large, and a crack runs through it."""
    face, eyes = Solid(), Solid()
    face.loft([[surface(1,tau*i/28,z) for i in range(28)] for z,*_ in SKULL],lambda i,j: 'face')
    for sign in (-1,1):
        rings = []
        for i in range(14):
            a = 1.3*i/13
            low = keyed(BROKEN,a)[0]
            rings.append([surface(sign,a,z,d) for z,d in
                          ((low,-.4),(low,.8),(low+.55,1.15),(8.6,1.2),(11.4,1.05),(13.2,.7),(13.4,-.4))])
        face.loft(rings,lambda i,j: ('ink','ash_dark','ash','ash_lit' if i<9 else 'ash','ash','ash_dark','ink')[j])
        # The socket is a dark hole, and the eye burns in it.
        lid = ((.2,4.9,5.3),(.38,4.1,7.6),(.66,4.7,9.2),(.95,6.8,10.1),(1.16,9.3,9.9))
        face.loft([[surface(sign,a,z,d) for z,d in ((lo,.3),(lo,1.28),(hi,1.28),(hi,.3))] for a,lo,hi in lid],lambda i,j: 'face')
        eyes.loft([[surface(sign,a,z,d) for z,d in ((lo,.6),(lo,1.5),(hi,1.5),(hi,.6))]
                   for a,lo,hi in ((.29,5.1,5.3),(.42,4.9,6.9),(.66,5.7,8.3),(.9,7.4,9.2),(1.06,9.1,9.4))],lambda i,j: 'white')
        # The break lights up from the brow past the eye and out at the edge.
        path = [surface(sign,a,z,l) for a,z,l in ((.42,13.2,.85),(.6,12.1,1.3),(.44,11.0,1.35),(.62,9.6,1.45))]
        eyes.cord(path,[.14,.4,.36,.2],'bright',n=6)
        path = [surface(sign,a,z,l) for a,z,l in ((.5,4.7,1.4),(.56,3.9,1.3),(.44,3.2,1.2),(.5,2.3,.7))]
        eyes.cord(path,[.12,.3,.26,.05],'hot',n=6)
    return face, eyes


# Height, half width, front, back of the hood.
HOOD = [(-3.4,6.4,5.6,8.4),(0,7.7,7.8,9.6),(4,8.8,9.4,10.1),(9,9.0,10.9,10.0),(12.4,8.6,11.2,9.3),(15,6.6,8.8,7.6),(16.9,3.7,4.8,4.7),(17.7,.3,.3,.4)]
# Its lower edge by angle from the nose: an arch over the brow, a flap over each cheek, and behind torn away up to the crown.
EDGE = [(0,12.4),(.5,12.2),(.9,11.4),(1.2,9.6),(1.38,6.2),(1.5,1.8),(1.62,-1.4),(1.8,-2.6),(2.0,-1.2),(2.2,2.4),(2.5,7.2),(2.8,9.8),(pi,11.0)]


def hood():
    model = Solid()
    count, rings = 52, []

    def at(a, z, inset=0.):
        w, front, back = keyed(HOOD,z)
        c = cos(a)
        peak = 1.5*max(0,c)**8*max(0,1-abs(z-12.3)/2.6)
        return V(((w-inset)*sin(a),-((front if c>0 else back)-inset)*c-peak,z))
    for j in range(count):
        a = tau*j/count
        round_ = min(a,tau-a)
        low = keyed(EDGE,round_)[0]
        if round_>2.0:
            low += (-2.6 if j%3==0 else .9 if j%3==1 else 0)
        high = 17.6
        dip = .4 if j%6==0 else 0       # a fold runs down from the crown
        outer = [at(a,low+(high-low)*t,dip*(t<1)) for t in (0,.06,.12,.36,.62,.84,1)]
        inner = [at(a,low+(high-low)*t,.9) for t in (.9,.5,.08,0)]
        rings.append(outer+inner)
    # Cloth in long folds from the crown.

    def tone(j, k):
        if k==0:
            return 'rim'
        if k==1:
            return 'shadow'
        if k<6:
            return ('mid','cloth','cloth','cloth','cloth','shadow')[j%6]
        return 'ink'
    model.loft(rings,tone,loop=True)
    return model


# Ears: root, way, length, half width. The far one stands, the near one was broken and has healed bent.
EARS = [('Left',V((3.8,-3.6,14.6)),V((.16,-.2,1)),15,3.2,0.), ('Right',V((-3.9,1.2,15.0)),V((-.2,.1,1)),11.5,3.3,.7)]
# Quills: root behind the crown (side, back, up), elevation in degrees, length, half width.
QUILLS = [(0,6.8,13.8,33,16.5,2.2),(0,8.4,10.8,14,21,2.5),(0,8.8,7.4,-6,21.5,2.6),(0,8.2,4.0,-26,18,2.4),(0,7.0,1.0,-46,13.5,2.0),
          (-3.9,6.2,12.6,26,13,1.8),(-4.8,7.1,9.0,6,15,2.0),(-4.9,7.0,5.4,-15,14.5,2.0),(-4.6,6.4,2.0,-38,11.5,1.8),
          (3.9,6.0,12.8,30,13,1.8),(4.8,6.9,8.4,0,15,2.0),(4.7,6.6,3.6,-28,12.5,1.9)]

QUILL = table([(0,.75),(.25,1),(.55,.78),(.85,.3),(1,.02)])       # how its width runs from root to tip
BLADE = np.array(((1,0),(.55,.8),(0,1),(-.55,.8),(-1,0),(-.55,-.8),(0,-1),(.55,-.8)))     # and its section


def tabi():
    """Kage's split-toed boot, its sole as low as the catalogue's."""
    shoe = Solid()
    shoe.profile(V(),X,Y,[(-5.4,2.75,6.9,3.0),(-5.15,2.95,7.1,3.0),(-4.5,2.95,7.1,3.0),(-4.3,2.7,6.7,3.0)],['sole','wrap','sole'],n=18)
    shoe.profile(V(),X,Y,[(-4.35,2.65,6.6,2.95),(-3.4,2.8,6.5,2.85),(-2.3,2.7,5.5,2.25),(-1.1,2.5,4.1,1.15),(.3,2.4,3.1,.3),(1.5,2.25,2.75,.05),(1.6,2.45,2.95,0),(2.2,2.45,2.95,0),(2.3,2.1,2.6,0)],
                 ['shadow','cloth','mid','cloth','cloth','shadow','rim','shadow'],n=18)
    shoe.cord([V((.3,-6.9,-2.1)),V((.3,-8.7,-3.3)),V((.3,-9.4,-4.4))],[.28,.28,.28],'seam',n=6)
    return shoe


# ---- what it holds -----------------------------------------------------------------------------------------------
def crescent():
    """A moon with a grip across it. The horn behind the fist is short, the one ahead is the blade. The cutting edge is the outer curve, down."""
    moon = Solid()
    outer = curve([V((x,0,z)) for x,z in ((-8.6,2.9),(-6.6,-2.4),(-1.8,-5.7),(4.4,-6.3),(11,-4.6),(17.2,-.9),(21.6,3.0),TIP)],4)
    inner = curve([V((x,0,z)) for x,z in ((-8.35,3.05),(-5.4,-1.5),(-1.4,-3.9),(3.4,-3.0),(9,-.2),(14.8,1.3),(20,3.3),(TIP[0]-.22,TIP[1]+.05))],4)
    rings = []
    for k,(o,i) in enumerate(zip(outer,inner)):
        d = o-i
        thick = .6*min(1,d.length/2.4)+.05
        side = [(.2,1),(.44,.96),(.74,.8)]
        rings.append([i,*(i+d*a-Y*thick*b for a,b in side),o,*(i+d*a+Y*thick*b for a,b in side[::-1])])
    moon.loft(rings,lambda i,j: ('rim','deep','bright','white','white','bright','deep','rim')[j])
    # A collar carries the blade on the grip, a nail holds the horn.
    moon.loft([[V((x,y*w,z)) for y,z in ((-1,lo),(1,lo),(1,hi),(-1,hi))] for x,w,lo,hi in ((2.9,.9,-3.3,1.2),(3.5,1.1,-3.7,1.9),(4.4,.9,-3.1,.8))],['deep','steel_dark'])
    moon.loft([[V((x,y*w,z)) for y,z in ((-1,lo),(1,lo),(1,hi),(-1,hi))] for x,w,lo,hi in ((-5.6,.7,-2.2,1.0),(-4.9,.85,-2.7,1.2),(-4.4,.7,-2.4,.9))],['deep','steel_dark'])
    moon.profile(V(),Y,Z,[(-4.5,.95,.95),(2.8,.95,.95)],['shadow'],n=10)
    for k in range(5):
        moon.profile(V(),Y,Z,[(-3.9+k*1.4,1.06,1.06),(-3.2+k*1.4,1.06,1.06)],['ash_dark'],n=10)
    return moon


def kunai(scale=1.):
    """Kage's throwing knife as it is remembered: ash and violet. +X from the grip to the point."""
    knife = Solid()
    knife.cord([V((-5.3+1.25*cos(tau*k/12),0,1.25*sin(tau*k/12)))*scale for k in range(12)],.36*scale,'ash_lit',n=6,loop=True)
    knife.cord([V((x,0,0))*scale for x in (-4.1,-3.2,-2.1,-1.0,.5)],[.55*scale,.62*scale,.55*scale,.62*scale,.55*scale],lambda i,j: 'ash_dark' if i%2 else 'ash',n=8)
    knife.loft([[V((x,y*t,z*w))*scale for y,z in ((0,-1),(-1,0),(0,1),(1,0))] for x,w,t in ((.4,.5,.4),(2.2,1.65,.62),(5.2,.85,.42),(8.6,.02,.03))],
               lambda i,j: 'glow' if j in (0,3) else 'rim')
    return knife


def wrist():
    """The end of the arm in the glove. +Z runs on along the arm."""
    stump = Solid()
    stump.cord([Z*-3.4,Z*-1.6],[1.35,1.85],'skin_dark',n=12)
    return stump


def grip():
    """Four fingers and a thumb round a haft along +X. +Y runs on along the arm, +Z is the back of the hand or its palm."""
    hand = Solid()
    hand.profile(Y*-.75,Y,Z,[(-2.75,1.3,1.5),(-2.3,1.75,2.05),(2.0,1.85,2.1),(2.6,1.4,1.6)],['skin_dark','cloth','skin_dark'],bevel=.6)
    for i in range(4):
        h = -2.05+i*1.36
        hand.cord([V((h,cos(tau*k/12)*1.75+.3,sin(tau*k/12)*1.75)) for k in range(12)],.72,'mid' if i%2 else 'skin',n=7,loop=True)
    hand.cord([V((2.1,-1.6,0)),V((2.9,.2,0)),V((2.5,1.7,.8))],[.8,.86,.55],'skin',n=8)
    return hand


def laced(size, long):
    """A shin with Kage's crossed laces, in violet. +Z runs down it, long mm."""
    leg = Solid()
    width = lambda t: size*keyed([(0,1.25),(.3,1.25),(.75,.92),(1.05,.9)],t)[0]
    leg.cord([Z*(long*t) for t in (0,.2,.4,.6,.8,1.04)],[width(t) for t in (0,.2,.4,.6,.8,1.04)],'cloth',n=14)
    for sign in (-1,1):
        path = []
        for k in range(33):
            t = .34+.53*k/32
            a = sign*(tau*1.9*k/32+.4)
            path.append(Z*(long*t)+(X*cos(a)+Y*sin(a))*(width(t)+.18))
        leg.cord(path,.3,'lace',n=6)
    return leg


# Where the strap runs over the trunk: section and degrees round from ahead, + toward its left.
STRAP = [(5.75,58),(5.4,34),(4.7,10),(3.7,-12),(2.7,-34),(1.9,-60),(1.5,-92),(1.6,-130),(2.4,-166),(3.6,-200),(4.7,-234),(5.6,-264)]
LAPELS = ([(5.8,176),(5.65,118),(5.15,68),(4.5,38),(3.8,14),(3.0,-10),(2.2,-34)],
          [(5.85,-176),(5.7,-118),(5.2,-68),(4.55,-38),(3.8,-14),(3.0,12),(2.2,36),(1.6,54)])


class MimicCostume(ArmorCostume):
    legs = 1.16         # its thighs are drawn long, as Kage's are (render.py): it stands taller than the other Hollows of its size

    def __init__(self, rig, body, emission, who):
        super().__init__(rig,body,emission,who)
        self.out = {}            # side to mm its hand is drawn nearer the camera than its bone
        self.models, self.memo, self.soles, self.look = {}, None, None, Quaternion()
        self.set = [(self.parts[name],self.parts[name].rotation_quaternion.copy()) for name in ('Mask','Eyes','helmet')]
        self.cap = np.array([v.co[:] for v in self.parts['helmet'].data.vertices])
        self.knife, self.held_knife, self.wrist, self.hand, self.shins = kunai(.76), kunai(1.15), wrist(), grip(), {}

    # ---- fields of the clip ----
    def at_frame(self, name, default, frame):
        """A clip field of this file at a source frame, eased between exposures as render.py does its own."""
        values = self.clip.get(name,default)
        if not isinstance(values,list):
            return values
        keys = sorted(dict(zip(self.clip['frames'],values)).items())
        if isinstance(values[0],str):
            return ([v for f,v in keys if f<=frame] or [keys[0][1]])[-1]
        return keyed([(f,v) for f,v in keys],frame)[0] if len(keys)>1 else keys[0][1]

    # ---- the deck ----
    def measure(self):
        if self.soles is None:
            # The boots are rigid: their points, ink and all, once and for good.
            graph = bpy.context.evaluated_depsgraph_get()
            self.soles = []
            for side in SIDES:
                mesh = self.parts[side+' boot'].evaluated_get(graph).data
                points = np.empty(3*len(mesh.vertices),dtype=np.float32)
                mesh.vertices.foreach_get('co',points)
                self.soles.append((self.parts[side+' boot'],points.reshape(-1,3).astype(float)))
        sole = 1e9
        for boot,points in self.soles:
            row = boot.matrix_world[2]
            sole = min(sole,float((points@np.array(row[:3])).min())+row[3])
        hands = min(self.grip(side).z for side in SIDES)
        pads = {**PADS,**self.who.get('pads',{}),**(self.who.get('lying',{}) if getattr(self,'falls',False) else {})}
        if not getattr(self,'falls',False):
            # Head over heels in the Roll the whole hood rolls over the deck, not only the back of the head: an egg round it, ink and all.
            q = self.frame('Head')
            down = q.inverted()@-Z
            egg = sqrt((9.7*down.x)**2+(11.2*down.y)**2+(11.2*down.z)**2)
            pads['Head'] = max(pads['Head'],egg-(q@(self.skull+V((0,-.4,7.2)))).z)
        body = min(sole,(hands-4.1)*.001,*((self.position(name).z-size)*.001 for name,size in pads.items()))
        return sole, body, [self.position(s+'Leg').lerp(self.position(s+'Foot'),.55) for s in SIDES]

    def clear(self, held):
        """Tip a crescent up about the fist until it lies on the deck, whichever horn is low."""
        height = self.grip(held.side).z
        if getattr(held,'array',None) is None:
            held.array = np.array([p[:] for p in held.solid.vertices])
        for _ in range(120):
            a = radians(held.aim)
            heights = held.array[:,0]*sin(a)+held.array[:,2]*cos(a)
            i = int(heights.argmin())
            if height+heights[i]>=.6*self.ink:
                break
            held.aim += 1 if held.array[i,0]*cos(a)>=0 else -1
        a = radians(held.aim)
        return radial(-radians(held.yaw))*cos(a)+Z*sin(a)

    def frame(self, name):
        """The bones stand still while a drawing is dressed, so each is asked once."""
        if self.memo is None:
            return super().frame(name)
        if name not in self.memo:
            turn = super().frame(name)
            self.memo[name] = turn@self.look if name=='Head' else turn
        return self.memo[name]

    def face_up(self):
        """Its take turns the head away as it falls, and on the deck there would be only a hood. Roll the head back until half of the mask shows, and
        nod it until the hood lies on the deck and not in it."""
        look = Quaternion()
        if getattr(self,'falls',False):
            turn = super().frame('Head')
            up, ahead = turn@Z, turn@-Y
            near = -X-up*(-X).dot(up)
            if near.length>.2:
                near.normalize()
                side = near.cross(up)
                now = atan2(ahead.dot(near),abs(ahead.dot(side)))
                look = Quaternion(Z,max(0,.3-now)*min(1,max(0,(.8-up.z)/.5))*(1 if (up.cross(ahead)).dot(near)>0 else -1))
            height = self.position('Head').z-.6*self.ink-.1
            low = lambda nod: float((self.cap@np.array((turn@look@Quaternion(X,nod)).to_matrix())[2]).min())+height
            if low(0)<0:
                a, b = 0., .45
                for _ in range(7):
                    a, b = ((a+b)/2,b) if low((a+b)/2)<0 else (a,(a+b)/2)
                look = look@Quaternion(X,b)
        self.look = look
        for ob,rest in self.set:
            ob.rotation_quaternion = rest@look

    def dress(self, name, parent, shell, low=None):
        """Put a Shell on a bone, as articulated does a Solid. With low its soft points lie on the deck and not in it."""
        points = shell.points()
        if low is None and getattr(self,'falls',False):
            low = .7
        if low is not None:
            z = points[:,2]
            points[:,2] = np.where(z<low+1.6,np.where(z>low-2,np.maximum(low,low+1.6-(low+1.6-z)*.45),low),z)
        if name not in self.parts:
            solid = shell.solid()
            solid.vertices = [V(p) for p in points]
            ob = self.articulated(name,parent,solid)
            if name in ('Scarf long','Scarf short','Tail'):
                # Shaded as a curve, so that the light ends in one clean edge on it.
                ob.data.polygons.foreach_set('use_smooth',[True]*len(ob.data.polygons))
            return ob
        ob, mat = self.parts[name], self.rig.matrix_world@self.bone(parent).matrix
        turn = np.array(mat.to_quaternion().to_matrix())
        ob.data.vertices.foreach_set('co',((points-np.array(mat.translation[:])*1000)@turn).astype(np.float32).ravel())
        ob.data.update()
        return ob

    # ---- one drawing ----
    def step(self, frame, travel, cuffs, draw):
        self.face_up()
        self.memo = {}
        hip = self.position('Hips')
        speed, spin = self.advance(hip+travel,self.frame('Hips')@X)
        wind = sin(frame*.21)+.4*sin(frame*.49)
        frame += self.clip.get('cloth_offset',0)
        self.sections()
        self.mane(frame,travel,wind,speed,spin,draw)
        self.scarf(frame,travel,wind,speed,spin,draw)
        self.tail(frame,travel,wind,speed,spin,draw)
        for side in SIDES:
            self.hakama(side,frame,travel,wind,speed,draw)
        if not draw:
            self.memo = None
            return
        self.gi()
        for side in SIDES:
            self.shin(side)
        self.arms(frame)
        q = self.frame('Head')
        base = self.position('Head')+q@self.skull
        near = -1 if (q@X).x>=0 else 1
        self.eye = (base+q@surface(near,.68,7.0,1.3))*.001
        shut = frame>=self.clip.get('dies',1e9) or frame<self.clip.get('wake',-1)
        self.eyes.hide_render = shut
        self.eye_facing = (q@Y).x>-.3 and not shut
        self.memo = None

    # ---- trunk ----
    def sections(self):
        hips, low, mid, high = (self.frame(n) for n in ('Hips','Spine','Spine1','Spine2'))
        a, b, c, d, neck = (self.position(n) for n in ('Hips','Spine','Spine1','Spine2','Neck'))
        # Centre, frame, half width, front, back.
        self.stack = [(a+hips@V((0,0,-2)),hips,6.7,5.4,5.8), (a.lerp(b,.8),low,6.1,5.0,5.2), (c,mid,6.3,5.5,5.4),
                      (d,high,7.4,6.5,6.2), (d.lerp(neck,.5),high,7.7,6.0,6.4), (d.lerp(neck,.84),high,5.6,4.1,5.2), (neck+high@V((0,0,.6)),high,3.2,2.7,3.0)]

    def between(self, k):
        """Centre, turn, half width, front and back of the trunk at a section, or between two."""
        i = max(0,min(len(self.stack)-2,int(k)))
        f = k-i
        (p,q,w,fr,bk),(p2,q2,w2,fr2,bk2) = self.stack[i], self.stack[i+1]
        return p.lerp(p2,f), q.slerp(q2,max(0,min(1,f))), w+(w2-w)*f, fr+(fr2-fr)*f, bk+(bk2-bk)*f

    def at(self, k, deg, lift=0.):
        p, q, w, fr, bk = self.between(k)
        a = radians(deg)
        c = cos(a)
        return p+q@V(((w+lift)*sin(a),-((fr if c>0 else bk)+lift)*c,0))

    def round(self, k, n, lift=0.):
        """n points round the trunk at a section, from ahead toward its left."""
        p, q, w, fr, bk = self.between(k)
        c, s = circle(n)
        return np.array(p[:])+np.hstack(((w+lift)*s,-(np.where(c>0,fr,bk)+lift)*c))@np.array(q.to_matrix())[:,:2].T

    def band(self, shell, path, wide, low, high, paints):
        """A strip laid on the cloth. path is (section, degrees). paints: lower part, upper edge."""
        path = curve([V((k,deg,0)) for k,deg in path],2)
        spots, rings = [self.at(p.x,p.y) for p in path], []
        for i,(p,here) in enumerate(zip(path,spots)):
            on = spots[min(len(path)-1,i+1)]-spots[max(0,i-1)]
            out = (self.at(p.x,p.y,1)-here).normalized()
            across = out.cross(on.normalized()).normalized()
            rings.append([(here+across*(s*wide)+out*h)[:] for s,h in ((-1,low),(-1,high),(.55,high+.06),(1,high+.06),(1,low))])
        shell.loft(rings,lambda i,j: (paints[0],paints[0],paints[1],paints[1],paints[0])[j])

    def gi(self):
        n = 28
        body = Shell()
        body.loft([self.round(k/2,n) for k in range(13)],lambda i,j: ('shadow','mid','mid','cloth','cloth','cloth','cloth')[j%7])
        self.dress('Gi','Spine1',body)
        base, top = self.position('Neck'), self.position('Head')
        neck = Shell()
        neck.cord([base-self.frame('Spine2')@Z*2,base.lerp(top,.5),top+self.frame('Head')@Z*2.5],[3.2,3.3,3.2],'face',n=12)
        self.dress('Throat','Neck',neck)
        # Kage folds left over right. It learned him from the front, so it folds right over left, as the dead wear it.
        lapels = Shell()
        self.band(lapels,LAPELS[0],1.2,-.3,.75,('mid','rim'))
        self.band(lapels,LAPELS[1],1.35,-.3,1.1,('lit','rim'))
        self.dress('Lapels','Spine2',lapels)
        strap = Shell()
        self.band(strap,STRAP,1.7,.6,1.75,('wrap','ash_dark'))
        for k,deg in ((4.0,6),(3.35,-15),(2.7,-37)):
            here, out = self.at(k,deg,2.4), (self.at(k,deg,3)-self.at(k,deg)).normalized()
            up = (self.at(k+.6,deg+5)-self.at(k-.6,deg)).normalized()
            up = (up-out*up.dot(out)).normalized()
            # Ring up, point down, flat on the chest.
            strap.rigid(self.knife,here,-up,out,out.cross(up))
        self.dress('Strap','Spine2',strap)
        sash = Shell()
        rows = [(.1,.3),(.18,1.1),(.55,1.45),(.9,1.35),(.96,1.75),(1.16,1.75),(1.2,1.25),(1.6,1.0),(1.66,.2)]
        sash.loft([self.round(k,n,lift) for k,lift in rows],lambda i,j: ('shadow','deep','deep','shadow','rim','shadow','deep','shadow')[i])
        self.dress('Sash','Hips',sash)

    # ---- head ----
    def headroot(self):
        q = self.frame('Head')
        return self.position('Head')+q@self.skull, q

    def mane(self, frame, travel, wind, speed, spin, draw):
        base, q = self.headroot()
        push, crown = V((0,.05+.05*wind+.3*speed,.05*wind-.03+.1*speed)), q@Z
        quills = []
        for i,(x,back,up,rise,length,wide) in enumerate(QUILLS):
            way = V((x*.06,cos(radians(rise)),sin(radians(rise)))).normalized()
            root = base+q@(V((x,back,up))-way*3)
            guide = [root+travel]
            for k in range(4):
                t = (k+1)/4
                aim = q@way+Z*(-.2*t*t+.05*sin(frame*.26+i*.9)*t)
                step = guide[-1]+aim.normalized()*((length+3)/4)
                if step.z<1.8:
                    # Under a head that lies on the deck they fan out from its crown.
                    aim = V((aim.x,aim.y,0))+V((crown.x,crown.y,0))*1.4
                    step = guide[-1]+aim.normalized()*((length+3)/4)
                    step.z = max(1.8-.8*t,guide[-1].z-(length+3)/6)
                guide.append(step)
            chain = self.solve('Quill '+str(i),guide,push,.5,.6,(),.9,.3*length)      # they lag behind the head, and never fold up
            if not draw:
                continue
            path = curve([p-travel for p in chain],2)
            across = X.cross(path[4]-path[0])
            across = across.normalized() if across.length>.3 else q@X
            quills.append((path,across,wide))
        for side,root,way,length,wide,kink in EARS:
            sign = -1 if side=='Right' else 1
            root = base+q@root
            guide = [root+travel]
            flick = self.at_frame('flick',0.,frame) if side=='Right' else 0.
            for k in range(3):
                aim = way.normalized()+Y*((kink if k==2 else .1*k)+flick*.5*(k+1)/3)
                guide.append(guide[-1]+(q@aim).normalized()*(length/3))
            chain = self.solve(side+' ear',guide,push*.5,.62,.5,leash=.25*length)
            if draw:
                self.ear(side,sign,[p-travel for p in chain],wide,q)
        if draw:
            self.feathers(quills)

    def feathers(self, quills):
        """Twelve flat blades with a ridge down the middle. Black at heart, violet where Kage's locks are red."""
        path = np.array([[p[:] for p in q[0]] for q in quills])
        across = np.array([q[1][:] for q in quills])[:,None]
        n = path.shape[1]-1
        width = np.interp(np.arange(n+1)/n,*QUILL)*np.array([q[2] for q in quills])[:,None]
        on = units(np.concatenate((path[:,1:2]-path[:,:1],path[:,2:]-path[:,:-2],path[:,-1:]-path[:,-2:-1]),1))
        u = units(across-on*(across*on).sum(-1,keepdims=True))
        v = np.cross(on,u)
        rings = path[:,:,None]+(u[:,:,None]*BLADE[:,:1]+v[:,:,None]*BLADE[:,1:]*.5)*width[:,:,None,None]
        shell = Shell()
        for blade in rings:
            shell.loft(blade,lambda i,j: ('rim','cloth','mid','deep','deep','cloth','shadow','rim')[j])
        self.dress('Quills','Head',shell,.7)

    def ear(self, side, sign, path, wide, q):
        """A fox's ear: a hollow that looks ahead and out, a dark back."""
        path = curve(path,3)
        n, rings = len(path)-1, []
        for i,p in enumerate(path):
            along = (path[min(n,i+1)]-path[max(0,i-1)]).normalized()
            fore = q@V((sign*.25,-1,0))
            fore = (fore-along*fore.dot(along)).normalized()
            out = along.cross(fore)*(1 if (along.cross(fore)).dot(q@X)*sign>0 else -1)
            w = wide*keyed([(0,1.05),(.3,1),(.7,.55),(1,.03)],i/n)[0]
            d = w*.62
            rings.append([p+fore*a*w+out*b*d for a,b in ((1,.1),(.45,.55),(-.2,.25),(-.55,.8),(-1,.05),(-.5,-.8),(.35,-.7))])
        ear = Shell()
        ear.loft([[p[:] for p in ring] for ring in rings],lambda i,j: ('rim','deep','ink','rim','cloth','mid','rim')[j])
        self.dress(side+' ear','Head',ear,.7)

    # ---- cloth ----
    def ribbon(self, path, width, hem, tones, tilt, floor=.7, thick=.24):
        """Closed cloth along a path, its broad side to the camera. width is a table by the share of its length, hem the share left at each cut across it."""
        path = supple(path,.3)
        for _ in range(3):
            path = [path[0]]+[(a+b*2+c)*.25 for a,b,c in zip(path,path[1:],path[2:])]+[path[-1]]
        path = curve(path,3)
        n, frames, before = len(path)-1, [], None
        # Where it is torn it runs nearly straight on and lies in the picture, or the long and the short points would be lofted through each other.
        torn = int((min(hem)-.06)*n)
        on, run = (path[torn]-path[torn-2]).normalized(), 0.
        steps = [(b-a).length for a,b in zip(path,path[1:])]
        for i in range(torn+1,n+1):
            run += steps[i-1]
            path[i] = path[i].lerp(path[torn]+on*run,.85)
        # Broad cloth cannot turn round a corner tighter than its own half width: it gathers there, or its inner edge would fold through itself.
        tight = []
        for i in range(n+1):
            a, b, c = path[max(0,i-2)], path[min(n-2,max(2,i))], path[min(n,max(4,i+2))]
            bend = (b-a).angle(c-b,0.)
            tight.append(.8*(c-a).length/2/max(.02,bend))
        tight = [min(tight[max(0,i-3):i+4]) for i in range(n+1)]
        for i,p in enumerate(path):
            along = (path[min(n,i+1)]-path[max(0,i-1)]).normalized()
            across = X.cross(along)
            across = across.normalized() if across.length>.3 else (before or Z)
            if before is not None and across.dot(before)<0:
                across = -across
            before = across
            a = tilt(i/n)*min(1,max(0,(torn-i)/n/.25))
            depth = along.cross(across)
            frames.append((p[:],(across*cos(a)+depth*sin(a))[:],(depth*cos(a)-across*sin(a))[:]))
        spots, whole, hem = np.array(frames), torn/n, np.array(hem)[:,None]
        u = (2*np.arange(len(hem))/(len(hem)-1)-1)[:,None]
        row = np.arange(n+1)[None]
        t = np.where(row<=torn,row/n,whole+(hem-whole)*(row-torn)/(n-torn))
        i = np.minimum(n-1e-6,t*n).astype(int)
        part = (np.minimum(n-1e-6,t*n)-i)[...,None]
        p, face, edge = (spots[i,k]*(1-part)+spots[i+1,k]*part for k in range(3))
        w = np.minimum(np.interp(t,*width),np.array(tight)[np.rint(t*n).astype(int)])
        p = p+face*(u*w)[...,None]+edge*(w*.1*np.cos(3.6*u+3*np.minimum(t,whole)))[...,None]
        sides = []
        for h in (-thick,thick):
            side = p+edge*h
            under = floor+2.4-side[...,2]
            # Where it comes down to the deck it lies in flat folds, one on the other.
            lies = floor+2.4/(1+np.maximum(0,under)/7.2)**3+(.35*np.sin(5*u+9*t)-h)*np.minimum(1,under/3)
            side[...,2] = np.maximum(floor,np.where(under>0,lies,side[...,2]))
            sides.append(side)
        cloth = Shell()
        cloth.loft(np.concatenate((sides[0],sides[1][:,::-1]),1),lambda i,j: tones[min(len(tones)-1,i)] if j!=n else tones[0])
        return cloth

    def scarf(self, frame, travel, wind, speed, spin, draw):
        back = self.frame('Spine2')@Y
        # The wind keeps it behind it, even while it turns.
        level = V((back.x*.3,max(.55,back.y),0)).normalized()
        body = [(self.position('Hips')+travel,self.position('Spine2')+travel,6.6)]
        lift, tie = self.at_frame('lift',1.,frame), self.clip.get('tie')
        for name,links,step,droop,phase,wide,spot,hem in (
                ('Scarf long',13,4.1,.5,0,3.1,(5.7,166,2.4),(.9,1,.8,.84,.98,.88,.76)),
                ('Scarf short',9,3.5,1.25,1.7,2.5,(5.4,198,2.2),(.78,.92,.74,1,.84))):
            root = self.at(*spot)
            guide = [root+travel]
            for k in range(links):
                t = (k+1)/links
                wave = sin(frame*.26-5.4*t+phase)
                fall = keyed([(0,-.1),(.2,.5),(.55,1.2),(.85,.7),(1,.1)],t)[0]
                dz = -droop*fall+.4*wave*(.25+.75*t)+.8*speed*lift*(.4+.8*t)+.25*spin
                guide.append(guide[-1]+(level+Z*dz).normalized()*step)
            chain = self.solve(name,guide,V((0,.14+.1*wind+.24*speed,.07*wind-.04)),.29,.76,body,1.3,tie)
            if draw:
                width = table([(t,wide*w) for t,w in ((0,.5),(.12,.72),(.45,1),(.8,1.05),(1,.9))])
                tilt = lambda t,phase=phase: (.7*sin(frame*.17-5.6*t+phase*1.6)+.2)*min(1,t*4)
                tones = ('ash_lit','ash_lit','ash','ash','rim','ash_dark') if name=='Scarf long' else ('ash','ash','rim','ash_dark')
                self.dress(name,'Spine2',self.ribbon([p-travel for p in chain],width,hem,tones,tilt))
        if not draw:
            return
        cowl = Shell()
        for turn,(high,low,out,thick) in enumerate(((6.25,5.35,1.3,1.55),(6.0,4.75,2.0,1.7))):
            path = []
            for i in range(28):
                a = 360*i/28
                ahead = (1+cos(radians(a)))/2
                path.append(self.at(high-(high-low)*ahead**1.5,a,out+.35*sin(radians(a*3+turn*70))))
            radii = [thick*(1+.12*sin(radians(360*i/28*4+turn*50))) for i in range(28)]
            cowl.cord(path,radii,lambda i,j,turn=turn: 'ash_dark' if j in (6,7,8) or (i+turn*3)%9==0 else 'ash' if j in (4,5,9) else 'ash_lit',n=12,loop=True)
        self.dress('Cowl','Neck',cowl)

    def tail(self, frame, travel, wind, speed, spin, draw):
        """One long torn tail from the back of the sash, in two points."""
        q = self.frame('Hips')
        back = q@Y
        level = V((back.x*.3,max(.4,back.y),0)).normalized()
        root = self.at(.9,172,1.4)
        guide = [root+travel]
        links = 11
        for k in range(links):
            t = (k+1)/links
            wave = sin(frame*.21-4.4*t+.6)
            dz = -1.75+1.1*t+.22*wave*t+1.25*speed*(.4+.6*t)+.3*spin
            guide.append(guide[-1]+(level*(.75+.35*speed)+Z*dz).normalized()*4.7)
        chain = self.solve('Tail',guide,V((0,.09+.07*wind+.2*speed,.04*wind-.1)),.25,.74,(),1.3)
        if draw:
            hem = (.7,.88,1,.9,.72,.62,.7,.84,.74,.6)
            width = table([(0,2.6),(.2,3.8),(.6,5.6),(1,6.2)])
            tilt = lambda t: .35+.35*sin(frame*.15-3.6*t)
            tones = ('rim','cloth','mid','lit','mid','cloth','shadow','cloth','deep')
            self.dress('Tail','Hips',self.ribbon([p-travel for p in chain],width,hem,tones,tilt))

    # ---- legs ----
    TEETH = np.array((0,2.6,4.6,1.0,3.2,5.6,2.0,.4,3.8,1.6,5.0,2.4,.2,4.2,1.8,3.0,5.4,1.2,4.0,.8,3.4,1.4,4.8,2.2))[:,None]
    FOLDS = (np.arange(24)+np.tile((0,.28,.56),8))[:,None]*tau/24       # two broad folds and a narrow valley, eight times round
    PLEAT = np.tile((.05,.07,-.09),8)[:,None]

    @staticmethod
    def hung(d, fall, bag):
        """How far cloth sags below a limb, for the directions d round it."""
        if fall.length<=.05:
            return 0
        fall = np.array(fall[:])
        return fall*(bag*np.maximum(0,d@fall)**.8)[:,None]

    def hakama(self, side, frame, travel, wind, speed, draw):
        """A leg of Kage's trousers with the band gone: it bells open and hangs in rags."""
        hip, socket, knee, ankle = (self.position(n) for n in ('Hips',side+'UpLeg',side+'Leg',side+'Foot'))
        shin = ankle-knee
        # Down to the middle of the shin. It slides back to the knee of a leg that is thrown up.
        up = min(1,max(0,(shin.normalized().z+.65)/.75))*min(1,max(0,((knee-socket).normalized().dot(shin.normalized())+.1)/.6))
        fold = min(1,max(0,(-(knee-socket).normalized().dot(shin.normalized())-.1)/.6))      # heel to seat: the cloth is drawn up with it
        reach = .5-.38*up-.26*fold
        guide = [knee+shin*(reach*k/3)+travel for k in range(4)]
        phase = 0 if side=='Right' else 1.4
        chain = self.solve(side+' hem',guide,V((0,.05+.07*wind+.2*speed,.03*sin(frame*.27+phase))),.3,.7,(),2.2)
        if not draw:
            return
        sway = chain[-1]-guide[-1]
        sway *= (1-.6*up)*min(1,3.2/max(.01,sway.length))
        top = hip.lerp(socket,.55)+self.frame('Hips')@Z*1.5
        spot = lambda t: top.lerp(knee,t) if t<1 else knee.lerp(ankle,t-1)
        # Three short creases gather behind the knee.
        spans = [k*.115 for k in range(8)]+[.9,.93,.98]+[1+reach*k for k in (.02,.2,.26,.5,.75,1)]
        count, end = 17, 1+reach
        rings, u = [], None
        down = shin.normalized().lerp(-Z,.4*(1-.6*up)).normalized()*(1-.5*up-.4*fold)
        for i in range(count):
            t = spans[i]
            p = (spot(max(0,t-.18))+spot(t)*2+spot(min(end,t+.18)))*.25 if .55<t<1.4 else spot(t)
            on = (spot(min(end,t+.2))-spot(max(0,t-.2))).normalized()
            u = self.frame(side+'UpLeg')@X if u is None else u
            u = (u-on*u.dot(on)).normalized()
            v = on.cross(u)
            r = keyed([(0,3.6),(.12,4.9),(.45,6.0),(.85,6.5),(1.1,7.0),(1.5,8.6)],t)[0]*(1-(.3*up+.28*fold)*min(1,max(0,t-.4)/.5))
            bag = keyed([(0,0),(.4,.8),(1,1.8),(end,1.2)],t)[0]
            fall = -Z-on*(-Z).dot(on)
            p = p+sway*max(0,(t-.85)/(end-.85))**1.3
            d = np.array(u[:])*np.cos(self.FOLDS)+np.array(v[:])*np.sin(self.FOLDS)
            rings.append(np.array(p[:])+d*(r*(1+self.PLEAT*min(1,t*1.4)))+self.hung(d,fall,bag))
        hem, down, teeth = rings[-1], np.array(down[:]), self.TEETH
        centre = hem.mean(0)
        rings[-1] = hem+down*(teeth-1.1)
        rings += [hem+down*teeth, hem*.9+centre*.1+down*(teeth-.2), hem*.55+centre*.45-down*5]
        rings = np.array(rings)
        rings[...,2] = np.maximum(.8,rings[...,2])
        cloth = Shell()

        def tone(i, j):
            if i>=count-1:
                return ('rim','deep','ink')[i-count+1]
            if i in (8,10,12) and (13 if i==10 else 15)<=j<=18:
                return 'seam'
            return ('mid','cloth','seam' if 1<i else 'shadow')[j%3] if j%6<3 else ('cloth','mid','shadow')[j%3]
        cloth.loft(rings,tone)
        self.dress(side+' hakama',side+'UpLeg',cloth)

    def shin(self, side):
        knee, ankle = self.position(side+'Leg'), self.position(side+'Foot')
        u, v = axes(ankle-knee,self.frame(side+'Leg')@X)
        if side not in self.shins:
            self.shins[side] = laced(self.who['limbs']['shin'],(ankle-knee).length)
        leg = Shell()
        leg.rigid(self.shins[side],knee,u,v,(ankle-knee).normalized())
        self.dress(side+' shin',side+'Leg',leg,.4)

    # ---- arms ----
    def rolled(self, held, frame):
        """Turn a crescent about its grip (roll, off_roll)."""
        main = held is self.held[0]
        roll = self.at_frame('roll' if main else 'off_roll',0.,frame)
        if getattr(held,'roll',0.)==roll:
            return
        held.roll = roll
        if held.side not in self.models:
            self.models[held.side] = [p.copy() for p in held.solid.vertices]
        spin = Quaternion(X,radians(roll))
        held.solid.vertices = [spin@p for p in self.models[held.side]]
        held.array = np.array([p[:] for p in held.solid.vertices])
        mesh = self.parts['Held weapon' if main else 'Held off weapon'].data
        mesh.vertices.foreach_set('co',held.array.astype(np.float32).ravel())
        mesh.update()
        held.tip.location = spin@V((TIP[0],0,TIP[1]))/10

    def room(self, p, deep):
        """How far toward the camera a point of an arm has to come so that it lies on the trunk and not in it, mm (0 or less)."""
        near = 1e9
        for k in range(15):
            centre = self.at(k*.35,0).lerp(self.at(k*.35,180),.5)
            if p.x>centre.x+3:
                continue
            a = self.round(k*.35,18,1.8 if k<6 else .4)
            b = np.roll(a,-1,0)
            on = (np.minimum(a[:,1],b[:,1])-deep<p.y)&(p.y<np.maximum(a[:,1],b[:,1])+deep)&(np.abs((a[:,2]+b[:,2])/2-p.z)<deep+1.4)
            if on.any():
                near = min(near,float(np.minimum(a[on,0],b[on,0]).min()))
        return near-deep-p.x

    def before(self, p, deep):
        """The same for the legs in their cloth."""
        near = 1e9
        for side in SIDES:
            joints = [self.position(side+n) for n in ('UpLeg','Leg','Foot')]
            for a,b,r in ((joints[0],joints[1],7.4),(joints[1],joints[1].lerp(joints[2],.6),8.6)):
                line, off = b-a, p-a
                line.x = off.x = 0
                t = min(1,max(0,off.dot(line)/max(.01,line.length_squared)))
                away = (off-line*t).length
                if away<r+deep:
                    near = min(near,a.x+(b.x-a.x)*t-sqrt(max(0,r*r-away*away)))
        return near-deep-p.x

    def arms(self, frame):
        knife, hands = self.at_frame('kunai','',frame), self.at_frame('open_hand','',frame)
        for held in self.held:
            side = held.side
            self.rolled(held,frame)
            haft = self.clear(held) if held.at=='hand' else None
            shoulder, elbow, hand = self.position(side+'Arm'), self.position(side+'ForeArm'), self.grip(side)
            # The pose flattens an arm into the picture. Bring the near one out of the trunk, and what it holds with it.
            out = 0
            if hand.x<self.position('Spine1').x+1:
                out = min(0,self.room(hand,2.7),self.before(hand,2.7))
                if haft:
                    out = min(out,*(self.before(hand+haft*d,1.) for d in (-6,8,15,22)))
                out = max(-22,out)
            shoulder, elbow, hand = shoulder+X*(out*.15), elbow+X*(out*.55), hand+X*out
            self.out[side] = out
            if not hasattr(held,'own'):
                held.own = held.rest.copy()
            parent = (self.rig.matrix_world@self.bone(side+'Hand').matrix).to_quaternion()
            held.rest = held.own+parent.inverted()@V((out/1000/self.rig.matrix_world.to_scale().x,0,0))
            self.sleeve(side,shoulder,elbow,hand)
            fore = (hand-elbow).normalized()
            aim = None
            if haft is None and knife==side:
                a = radians(self.at_frame('kunai_aim',0.,frame))
                aim = radial(-radians(held.yaw))*cos(a)+Z*sin(a)
            self.hold_kunai(side,hand,aim)
            if haft or aim:
                self.closed(side,hand,fore,haft or aim)
            elif hands in (side,'Both'):
                self.palm(side,hand,fore)
            else:
                self.fist_of(side,hand,fore)

    def anchors(self):
        """Hands and elbows where they are drawn, and for the scabbard the place on the sash behind where the crescents hang."""
        found = dict(scabbard=(self.position('Hips')+self.frame('Hips')@V((0,8.4,1.6)))*.001)
        for short, side in (('R','Right'),('L','Left')):
            hand = self.bone(side+'Hand')
            found['hand'+short] = self.rig.matrix_world@hand.head.lerp(hand.tail,.5)+X*(self.out[side]*.001)
            found['elbow'+short] = (self.position(side+'ForeArm')+X*(self.out[side]*.55))*.001
        return found

    def sleeve(self, side, shoulder, elbow, hand):
        """Kage's short loose sleeve, its hem torn. It slides up a raised arm. A bandaged forearm below it."""
        raised = min(1,max(0,(max(elbow.z,hand.z)-shoulder.z)/8))
        spot = lambda t: shoulder.lerp(elbow,t) if t<1 else elbow.lerp(hand,t-1)
        chest = self.frame('Spine2')
        inward = chest@X*(1 if side=='Right' else -1)
        count, n, end = 11, 16, 1.08-.3*raised
        rings, u = [], None
        c, s = circle(n)
        for i in range(count):
            t = -.16+(end+.16)*i/(count-1)
            p = spot(max(-.16,t))
            on = (spot(t+.2)-spot(t-.2)).normalized()
            u = on.orthogonal() if u is None else u
            u = (u-on*u.dot(on)).normalized()
            v = on.cross(u)
            r = keyed([(0,1.4),(.14,3.0),(.45,3.2),(.8,3.5),(1,4.3)],i/(count-1))[0]
            bag = keyed([(0,0),(.5,.3),(1,1.7)],i/(count-1))[0]
            fall = -Z-on*(-Z).dot(on)
            if t<.12:
                p = p+inward*(.12-t)*3
            d = np.array(u[:])*c+np.array(v[:])*s
            rings.append(np.array(p[:])+d*r+self.hung(d,fall,bag))
        hem, down = rings[-1], np.array((spot(end)-spot(end-.2)).normalized()[:])
        centre, cut = hem.mean(0), .55*self.TEETH[(np.arange(n)*3+(5 if side=='Left' else 0))%24]
        rings[-1] = hem+down*(cut-.8)
        rings += [hem+down*cut, hem*.86+centre*.14+down*(cut-.2), hem*.6+centre*.4-down*3]
        cloth = Shell()
        cloth.loft(rings,lambda i,j: ('rim','deep','ink')[i-count+1] if i>=count-1 else ('mid','cloth','cloth','mid')[j%4])
        self.dress(side+' sleeve',side+'Arm',cloth)
        size = self.who['limbs']['forearm']
        arm = Shell()
        stations = [(-.1,1.05),(.12,1.12),(.3,1.12),(.32,1.02),(.48,1.06),(.5,.94),(.64,.96),(.66,.84),(.78,.86),(.8,.98),(.9,.96),(.92,.74),(1,.7)]
        arm.cord([elbow.lerp(hand,t) for t,_ in stations],[r*size for _,r in stations],
                 lambda i,j: ('cloth','wrap','wrap','ash_dark','ash_dark','wrap','wrap','ash_dark','lace','lace','shadow','shadow','shadow')[i],n=12)
        self.dress(side+' forearm',side+'ForeArm',arm)

    def show_hand(self, side, name, model):
        (self.dress if isinstance(model,Shell) else self.articulated)(side+name,side+'Hand',model)
        for each in (' grip',' fist',' palm'):
            if side+each in self.parts:
                self.parts[side+each].hide_render = each!=name

    def closed(self, side, hand, fore, haft):
        u, v = axes(haft,fore)      # u runs on along the arm, v is the back of the hand or its palm
        cross = fore.orthogonal().normalized()
        glove = Shell()
        glove.rigid(self.wrist,hand,cross,fore.cross(cross),fore)
        glove.rigid(self.hand,hand,haft,u,v)
        self.show_hand(side,' grip',glove)

    def fist_of(self, side, hand, fore):
        back = self.frame(side+'Hand')@X*(1 if side=='Left' else -1)
        back = back-fore*back.dot(fore)
        back = back.normalized() if back.length>.1 else fore.orthogonal().normalized()
        thumb = fore.cross(back)*(1 if side=='Left' else -1)
        solid = Solid()
        solid.vertices = [hand+(fore*(p.x+.4)+back*p.y+thumb*p.z)*.76 for p in self.knuckles.vertices]
        solid.faces, solid.colors = self.knuckles.faces, ['skin' if c=='lacquer' else 'wrap' if c=='lit' else 'skin_dark' for c in self.knuckles.colors]
        self.show_hand(side,' fist',solid)

    def palm(self, side, hand, fore):
        """An open hand: fingers on along the arm, spread a little."""
        back = self.frame(side+'Hand')@X*(1 if side=='Left' else -1)
        back = back-fore*back.dot(fore)
        back = back.normalized() if back.length>.1 else fore.orthogonal().normalized()
        wide = fore.cross(back)*(1 if side=='Left' else -1)
        solid = Solid()
        solid.cord([hand-fore*3,hand-fore*1.2],[1.4,1.7],'skin_dark',n=12)
        solid.profile(hand-fore*.2,wide,back,[(-1.4,1.8,1.15),(.4,2.5,1.25),(2.2,2.6,1.05)] if wide.cross(back).dot(fore)>0 else [(1.4,1.8,1.15),(-.4,2.5,1.25),(-2.2,2.6,1.05)],['skin','skin'],n=12)
        for k in range(4):
            s = (k-1.5)*1.25
            root = hand+fore*1.8+wide*s
            tip = root+fore*(3.8 if k in (1,2) else 3.1)+wide*s*.35-back*.6
            solid.cord([root,root.lerp(tip,.5)+back*.25,tip],[.8,.76,.45],'skin' if k%2 else 'wrap',n=7)
        solid.cord([hand-fore*.6+wide*1.6,hand+fore*.8+wide*3.1,hand+fore*2.3+wide*3.7],[.9,.8,.45],'wrap',n=7)
        self.show_hand(side,' palm',solid)

    def hold_kunai(self, side, hand, aim):
        name = side+' kunai'
        if aim:
            u, v = axes(aim,X)
            knife = Shell()
            knife.rigid(self.held_knife,hand+aim*2.4,aim,u,v)
            self.dress(name,side+'Hand',knife)
        if name in self.parts:
            self.parts[name].hide_render = not aim
