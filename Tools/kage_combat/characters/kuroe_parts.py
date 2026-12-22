"""Kuroe's models and costume: combed hair with a high ponytail, a kosode with wide sleeves, a robe split over each leg,
tabi, and a brush-staff taller than she is. Needs Blender. Millimetres, upright: +X her left, -Y ahead, +Z up.

More clip fields than moves.py has, read here:
  slide    mm the staff has run forward through her right hand. One value, or one per exposure
  palm     True holds the empty left hand open
  hands    'both' (the left hand takes the staff wherever it can reach it) or 'right'. One value, or one per exposure
"""
from math import atan2, cos, exp, hypot, pi, radians, sin, sqrt, tau
from mathutils import Quaternion, Vector as V
from costume import X, Y, Z, interp, smooth
from gown import evenly
from parts import Solid, radial
from wardrobe import SIDES, ArmorCostume, axes

HEAD = .88              # her head against the catalogue's, so that she reads tall
CROWN = V((0,.60,.80)).normalized()     # where the hair is tied: up and back
SKULL = V((0,-.7,8.6))
ROUND = V((6.7,8.2,7.9))
COLUMNS, ROWS, CORDS = 24, 15, 5        # one half of the robe: columns and rows of cloth, and the simulated columns
CREASED = ('Obi','Redaction')            # parts with hard edges


def turned(column):
    """How far round from ahead a column of half a robe hangs."""
    return radians(2+178*column/(COLUMNS-1))


def keyed(table, t):
    return interp(table,min(table[-1][0],max(table[0][0],t)))


def leaf(solid, path, widths, across, paint, thick=.42):
    """A blade of hair or cloth: flat, pointed, with a ridge down the middle. across is the way its width runs."""
    rings, n = [], len(path)
    for i,p in enumerate(path):
        along = (path[min(n-1,i+1)]-path[max(0,i-1)]).normalized()
        u = across-along*across.dot(along)
        u = u.normalized() if u.length>.05 else along.orthogonal().normalized()
        v = along.cross(u)
        w = widths[i]
        rings.append([p+u*(a*w)+v*(b*w*thick) for a,b in ((1,0),(.55,.8),(0,1),(-.55,.8),(-1,0),(-.55,-.8),(0,-1),(.55,-.8))])
    solid.loft(rings,paint if callable(paint) else (lambda i,j: paint))


# ---- head --------------------------------------------------------------------------------------------------------
# height, half width, front, back
FACE = [(-.5,.9,6.0,-3.9), (-.1,1.7,6.8,-3.0), (.7,2.8,7.15,-.8), (1.7,3.9,7.1,2.0), (2.2,4.4,7.0,3.6), (2.75,4.8,7.15,4.6),
        (3.4,5.2,7.2,5.4), (4.2,5.55,7.3,6), (5.4,5.85,7.45,6.4), (6.6,6.0,7.5,6.6), (7.8,6.1,7.9,6.8), (9.2,6.15,8.0,6.9),
        (11.2,6,7.6,6.8), (13.4,5,6.2,5.8), (15,3,3.8,3.8)]
NOSE = [(2.9,0), (3.35,.75), (3.9,1.75), (4.4,1.7), (5.6,1.05), (7,.45), (8.4,0)]
ANGLES = [0,.09,.19,.32,.5,.72,.98,1.25,1.55,1.9,2.3,2.72,pi]
ANGLES = ANGLES+[-a for a in ANGLES[-2:0:-1]]


def skin(a, z, lift=0):
    """A point of her face, a radians round from the nose."""
    w, front, back = keyed(FACE,z)
    middle, deep = (front-back)/2, (front+back)/2
    nose = keyed(NOSE,z)[0]*exp(-(a/.2)**2)
    return V(((w+lift)*sin(a), -(middle+(deep+lift)*cos(a)+nose), z))*HEAD


def face():
    model = Solid()
    levels = [-.5,-.1,.7,1.7,2.2,2.75,3.35,3.9,4.4,5.6,6.6,7.8,9.2,11.2,13.4,15]
    model.loft([[skin(a,z) for a in ANGLES] for z in levels],lambda i,j: 'face')
    eyes = Solid()
    for side in (-1,1):
        # Half closed and level: the lid runs straight down to the nose.
        for paint, lift, outline in (
                ('lash',.03,[(.2,5.9),(.36,7.25),(.74,8.1),(1.32,9.0),(1.2,7.3),(.94,5.75),(.62,5.1),(.36,5.2)]),
                ('white',.22,[(.29,5.8),(.46,6.6),(.76,7.3),(1.15,7.95),(1.06,6.75),(.84,5.75),(.56,5.35)])):
            start = len(eyes.vertices)
            middle = [sum(v)/len(outline) for v in zip(*outline)]
            eyes.vertices += [skin(a*side,z,lift) for a,z in outline+[middle]]
            for i in range(len(outline)):
                eyes.faces.append((start+i,start+(i+1)%len(outline),start+len(outline)))
                eyes.colors.append(paint)
    return model, eyes


def scalp(a, z, out=1.):
    """A point of the hair's shell, a radians round from the front."""
    up = max(-.98,min(.98,(z-SKULL.z)/ROUND.z))
    flat = sqrt(1-up*up)*out
    return SKULL+V((ROUND.x*flat*sin(a), -ROUND.y*flat*cos(a), ROUND.z*up))


HAIRLINE = [(0,12.1), (.3,12.0), (.62,11.3), (.95,10.2), (1.2,9.0), (1.42,7.6), (1.65,6.0), (1.95,4.7), (2.3,3.7), (2.75,2.6), (pi,2.1)]


def tie():
    return (SKULL+V((CROWN.x*ROUND.x,CROWN.y*ROUND.y,CROWN.z*ROUND.z))*1.05)*HEAD


def hair():
    """Combed up from the whole hairline to the tie. The furrows of the comb run into it."""
    model, count, steps = Solid(), 60, 12
    ball = lambda p: V(((p.x-SKULL.x)/ROUND.x,(p.y-SKULL.y)/ROUND.y,(p.z-SKULL.z)/ROUND.z))
    top = CROWN
    rings = []
    for i in range(steps+1):
        t = i/steps
        ring = []
        for k in range(count):
            a = (tau*k/count+pi)%tau-pi
            root = ball(scalp(a,keyed(HAIRLINE,abs(a))[0]))
            angle = root.angle(top)
            axis = root.cross(top)
            turn = Quaternion(axis.normalized() if axis.length>1e-4 else X,angle*min(1,t*1.0)*.93)
            way = turn@root
            furrow = (.05 if k%5==0 else 0)*sin(pi*min(1,t*1.15+.08))
            swell = .93+.17*sin(pi*min(1,t*1.02)*.5)**.7*(1-.25*t)+(.05*max(0,cos(a))*(1-t))-furrow
            ring.append((SKULL+V((way.x*ROUND.x,way.y*ROUND.y,way.z*ROUND.z))*swell)*HEAD)
        rings.append(ring)

    def tone(i, k):
        # Fine dark furrows, and light that runs along the comb.
        if k%5==0:
            return 'hairdark'
        return 'hairlit' if k%5==2 and 3+k%2<=i<=6+k%3 else 'hair'
    model.loft(rings,tone)
    out = CROWN
    root = tie()
    # The roots of the tail, a gold clasp and a slip of paper wound round it.
    side = X
    deep = out.cross(side)
    model.profile(root,deep,side,[(-1.4,3.3,3.3),(-.2,2.2,2.2),(.1,2.45,2.45),(1.1,2.45,2.45),(1.25,2.3,2.3),(1.4,3.3,3.3),(2.9,3.3,3.3),(3.1,2.4,2.4)],
                  ['hair','seam','paper','seam','seam','gold','goldlit'],n=14)
    # A writing brush for a hairpin.
    pin = root+out*2.05
    ahead = (V((-.42,-1,.42))).normalized()
    model.cord([pin-ahead*7.2,pin-ahead*6.4,pin+ahead*6.6],[.3,.42,.42],lambda i,j: 'gold',n=8)
    model.cord([pin-ahead*7.9,pin-ahead*7.2],[.62,.62],'goldlit',n=8)
    model.cord([pin+ahead*6.6,pin+ahead*7.6,pin+ahead*8.8,pin+ahead*10.6],[.55,.85,.7,.05],lambda i,j: 'paper' if i==0 else 'ink',n=8)
    # Swept forelocks, each lying on the brow.
    for flip,runs in ((-1,(((.1,14.2,1.0),(.16,13.4,1.12),(.3,11.3,1.2),(.42,8.9,1.16)),((.45,13.4,1.0),(.6,12.5,1.08),(.84,10.6,1.13),(1.0,8.6,1.12)))),
                      (1,(((.1,14.2,1.0),(.24,13.2,1.12),(.45,11.0,1.17),(.62,9.0,1.13)),((.5,13.2,1.0),(.7,12.2,1.08),(.95,10.2,1.12),(1.08,8.2,1.1))))):
        for run,wide in zip(runs,(1.5,1.35)):
            path = smooth([scalp(a*flip,z,out)*HEAD for a,z,out in run])
            leaf(model,path,[wide*w for w in (.4,.8,1,.95,.75,.42,.04)],V((flip*.8,-.5,.15)),lambda i,j: 'hairlit' if j in (1,3) and 1<i<4 else 'hair',.34)
    return model


def tabi():
    """A split white sock in a black sandal, and the wrapped ankle above it."""
    shoe = Solid()
    # The sole reaches as low as the catalogue's boot, so she stands on the same deck.
    shoe.profile(V(),X,Y,[(-5.4,2.75,6.6,3.0),(-5.2,2.95,6.8,3.0),(-4.45,2.95,6.8,3.0),(-4.35,2.7,6.5,3.0)],['sole','lacquer','sole'],n=20)
    shoe.profile(V(),X,Y,[(-4.4,2.6,6.1,2.75),(-3.6,2.75,6.25,2.8),(-2.6,2.65,5.6,2.4),(-1.5,2.45,4.3,1.25),(-.3,2.3,3.2,.35),(1.0,2.2,2.85,.05),(1.4,2.2,2.8,0)],
                 ['paper','paper','paper','paper','paper','papershade'],n=20)
    for side in (-1,1):
        shoe.cord([V((side*2.75,-2.6,-4.2)),V((side*1.75,-5.3,-2.3)),V((0,-7.2,-2.2))],[.55,.55,.5],'plum',n=8)
    shoe.cord([V((.35,-7.0,-2.3)),V((.35,-8.6,-3.4)),V((.35,-9.05,-4.4))],[.24,.24,.24],'seam',n=6)
    return shoe


# ---- the staff ---------------------------------------------------------------------------------------------------
BUTT, NECK, TIP = -38., 37., 66.


def brush_staff():
    """A calligrapher's brush as long as a spear. +X from her right hand to the point."""
    w = Solid()
    r = .92
    w.profile(V(),Y,Z,[(BUTT+2.4,r,r),(-19,r,r),(-18.4,r,r),(-17.6,r,r),(-17,r,r),(16,r,r),(16.6,r,r),(17.4,r,r),(18,r,r),(NECK-8.4,r*1.1,r*1.1)],
              ['ebony','gold','goldlit','gold','ebony','gold','goldlit','gold','ebony'],n=12)
    # The butt: a gold cap and the loop it hangs by.
    w.profile(V(),Y,Z,[(BUTT,.6,.6),(BUTT+.5,1.35,1.35),(BUTT+2.2,1.35,1.35),(BUTT+2.5,1.05,1.05),(BUTT+3.4,1.2,1.2),(BUTT+3.7,.9,.9)],
              ['gold','goldlit','gold','golddark','gold'],n=12)
    w.ring(V((BUTT-1.5,0,0)),X,Z,1.45,.36,'gold')
    # The censor's tally: paper wound on the shaft, with two names struck out.
    slip = NECK-8.4
    w.profile(V(),Y,Z,[(slip-7.4,1.02,1.02),(slip-7.3,1.28,1.28),(slip-5.6,1.28,1.28),(slip-4.2,1.28,1.28),(slip-3.2,1.28,1.28),(slip-1.8,1.28,1.28),(slip-.5,1.28,1.28),(slip-.4,1.02,1.02)],
              ['paper','paper','ink','paper','ink','paper','paper'],n=12)
    # A stepped gold ferrule.
    w.profile(V(),Y,Z,[(slip,1.1,1.1),(slip+.3,1.7,1.7),(slip+1.6,1.8,1.8),(slip+1.9,1.45,1.45),(slip+2.5,1.5,1.5),(slip+6.2,2.55,2.55),(slip+6.4,2.95,2.95),(NECK-.2,3.05,3.05),(NECK,2.5,2.5)],
              ['gold','goldlit','golddark','golddark','gold','golddark','goldlit','gold'],n=16)
    # The head: pale bristle at the root, soaked black from the belly to a point that flicks up.
    length = TIP-NECK
    stations = [(0,2.5),(.06,3.35),(.16,4.35),(.28,4.95),(.4,4.95),(.54,4.35),(.68,3.35),(.8,2.25),(.9,1.25),(.965,.5),(1,.05)]
    rings, n = [], 24
    for k,(t,wide) in enumerate(stations):
        ring = []
        for j in range(n):
            a = tau*j/n
            tuft = 1-(.10 if j%3==0 else 0)*min(1,t*5)*(1-t*.5)
            jag = 1.1*((j*7)%5-2)/2*(1 if k==2 else .7 if k==3 else 0)
            ring.append(V((NECK+length*t+jag,wide*tuft*cos(a),wide*tuft*sin(a)+2.1*t**3)))
        rings.append(ring)
    w.loft(rings,lambda i,j: ('papershade' if j%3==0 else 'paper') if i<2 else 'inklit' if j%6==4 and 2<i<8 else 'ink')
    return w


# ---- the costume ---------------------------------------------------------------------------------------------------
class KuroeCostume(ArmorCostume):
    legs = 1.24         # long thighs, as Kage's are drawn (render.py)

    def __init__(self, rig, body, emission, who):
        super().__init__(rig,body,emission,who)
        # The broad side of her robes lies on the edge between light and shade. Let the light have it, or it blotches.
        for name in ('robe','robedark','plum','plumdark','plumlit','plumdeep'):
            tree = self.materials[self.paint[name]].node_tree
            next(n for n in tree.nodes if n.type=='VALTORGB').color_ramp.elements[1].position = .27
        for name in ('Mask','Hair'):
            mesh = self.parts[name].data
            mesh.polygons.foreach_set('use_smooth',[True]*len(mesh.polygons))

    def articulated(self, name, parent, solid, line=.6):
        """Cloth, hair and skin are shaded as curves, so the light ends in one clean edge."""
        new = name not in self.parts
        ob = super().articulated(name,parent,solid,line)
        if new and not name.startswith(CREASED):
            ob.data.polygons.foreach_set('use_smooth',[True]*len(ob.data.polygons))
        return ob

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

    def step(self, frame, travel, cuffs, draw):
        hip = self.position('Hips')
        speed, spin = self.advance(hip+travel,self.frame('Hips')@X)
        wind = sin(frame*.21)+.4*sin(frame*.49)
        self.robe(frame,travel,wind,speed,spin,draw)
        self.ponytail(frame,travel,wind,speed,spin,draw)
        self.strips(frame,travel,wind,speed,spin,draw)
        self.sidelocks(travel,wind,speed,draw)
        if not draw:
            return
        self.kosode()
        for side in SIDES:
            self.stocking(side)
        self.staff_and_arms(frame)
        q = self.frame('Head')
        self.eyes.hide_render = frame>=self.clip.get('dies',1e9)
        self.eye_facing = (q@Y).x>-.3
        near = -1 if (q@X).x>=0 else 1
        self.eye = (self.position('Head')+q@(self.skull+skin(.74*near,6.7)))*.001

    # ---- trunk ----
    def sections(self):
        hips, low, mid, high = (self.frame(n) for n in ('Hips','Spine','Spine1','Spine2'))
        a, b, c, d, neck = (self.position(n) for n in ('Hips','Spine','Spine1','Spine2','Neck'))
        # Centre, frame, half width, front, back.
        return [(a+hips@V((0,0,-1.5)),hips,6.6,5.2,5.6), (a.lerp(b,.75),low,5.5,4.5,4.6), (c,mid,5.7,5.0,4.8),
                (d,high,6.5,6.0,5.3), (d.lerp(neck,.5),high,6.7,5.5,5.4), (d.lerp(neck,.84),high,5.0,3.9,4.7),
                (neck+high@V((0,0,.6)),high,3.0,2.7,3.0)]

    def round_trunk(self, stack, k, angle, lift=0):
        i = max(0,min(len(stack)-2,int(k)))
        f = k-i
        (p,q,w,fr,bk),(p2,q2,w2,fr2,bk2) = stack[i], stack[i+1]
        w, fr, bk = w+(w2-w)*f, fr+(fr2-fr)*f, bk+(bk2-bk)*f
        # Rounded shoulders and bust between the sections.
        ease = f*f*(3-2*f)
        c = cos(angle)
        return p.lerp(p2,f)+q.slerp(q2,ease)@V(((w+lift)*sin(angle),-((fr if c>0 else bk)+lift)*c,0))

    def kosode(self):
        stack = self.sections()
        at = lambda k,deg,lift=0: self.round_trunk(stack,k,radians(deg),lift)
        body = Solid()
        n = 28
        body.loft([[at(k/2,360*j/n) for j in range(n)] for k in range(13)],lambda i,j: 'robe')
        self.articulated('Kosode','Spine1',body)
        q = self.frame('Spine2')
        neck = Solid()
        base, top = self.position('Neck'), self.position('Head')
        neck.cord([base-q@Z*2,base.lerp(top,.5),top+self.frame('Head')@Z*2.5],[2.5,2.15,2.3],'face',n=14)
        self.articulated('Throat','Neck',neck)

        def band(name, path, wide, low, high, paints):
            """A strip laid on the cloth. path is (section, degrees); its upper edge gets the last paint."""
            solid, rings = Solid(), []
            path = [V((k,deg,0)) for k,deg in path]
            path = smooth(path)
            for i,p in enumerate(path):
                a, b = path[max(0,i-1)], path[min(len(path)-1,i+1)]
                here, on = at(p.x,p.y), at(b.x,b.y)-at(a.x,a.y)
                out = (at(p.x,p.y,1)-here).normalized()
                across = out.cross(on.normalized()).normalized()
                rings.append([here+across*(s*wide)+out*h for s,h in ((-1,low),(-1,high),(.62,high+.05),(1,high+.05),(1,low))])
            solid.loft(rings,lambda i,j: (paints[0],paints[0],paints[1],paints[1],paints[0])[j])
            self.articulated(name,'Spine2',solid)
        # A white under collar, then her right side, then her left side over it.
        band('Under collar',[(6.05,-175),(6.0,-120),(5.6,-62),(5.0,-30),(4.3,-8),(3.7,6)],.85,-.4,.5,('paper','paper'))
        band('Under collar left',[(6.05,175),(6.0,120),(5.6,62),(5.0,30),(4.3,8),(3.7,-6)],.85,-.4,.5,('paper','paper'))
        band('Right collar',[(5.75,-178),(5.65,-118),(5.15,-68),(4.5,-38),(3.8,-14),(3.1,8),(2.4,26)],1.25,.1,1.0,('plum','plum'))
        band('Left collar',[(5.75,178),(5.65,118),(5.15,68),(4.5,38),(3.8,14),(3.0,-12),(2.2,-36),(1.5,-56)],1.3,.15,1.25,('plum','gold'))
        # The obi: broad and stiff, with a gold cord round the middle and a flat knot behind.
        obi, rows = Solid(), [(.55,.35),(.6,1.0),(1.05,1.15),(1.2,1.15),(1.24,1.7),(1.42,1.7),(1.46,1.15),(1.6,1.15),(2.05,1.0),(2.1,.35)]
        obi.loft([[at(k,360*j/n,lift) for j in range(n)] for k,lift in rows],
                 lambda i,j: ('plumdark','plum','plum','golddark','gold','golddark','plum','plum','plumdark')[i])
        back, up = at(1.32,180,1.6), (at(2,180)-at(.6,180)).normalized()
        out = (at(1.32,180,2)-at(1.32,180)).normalized()
        across = up.cross(out)
        obi.profile(back+out*.9,across,out,[(-3.1,2.5,1.0),(-2.9,2.9,1.35),(2.9,2.9,1.35),(3.1,2.5,1.0)],['plumdark','plumlit','plumdark'],bevel=.7)
        obi.profile(back+out*1.3,across,out,[(-.75,3.05,1.35),(.75,3.05,1.35)],['gold'],bevel=.7)
        self.articulated('Obi','Hips',obi)

    # ---- robe ----
    @staticmethod
    def hang(rows, samples, lengths, count, height, hem):
        """Columns of cloth through the rows, laid over a raised thigh, each as long as the cloth and in equal steps.
        Points are (ahead, aside, down) from the hips. samples are points of the legs with their radius. height gives how
        far a point is off the deck, and a column ends where it comes down to hem: a deep stance gathers the rest."""
        columns = []
        for i,length in enumerate(lengths):
            path = [rows[0][i]]
            for k in range(1,9):
                p = rows[0][i].lerp(rows[2][i],k/8)
                over = [d-sqrt(r*r-(x-p.x)**2-(y-p.y)**2) for x,y,d,r in samples if (x-p.x)**2+(y-p.y)**2<r*r]
                path.append(V((p.x,p.y,min([p.z]+[d-.25 for d in over]))))
            path += [row[i] for row in rows[3:]]
            run = [path[0]]
            for k,p in enumerate(path[1:]):
                a, b = height(run[-1]), height(p)
                if b<hem[i] and b<a and k>1:
                    length = min(length,(p-run[-1]).length*max(0,(a-hem[i])/(a-b)))
                step = p-run[-1]
                run.append(run[-1]+step*min(1,length/max(.001,step.length)))
                length = max(0,length-step.length)
            columns.append(evenly(run,count,False))
        return columns

    @staticmethod
    def taut(rows):
        """Cloth never dents inward on its way down from the belt."""
        for _ in range(8):
            for j in range(1,len(rows)-1):
                for i,p in enumerate(rows[j]):
                    q = (rows[j-1][i]+rows[j+1][i])*.5
                    if hypot(q.x,q.y)>hypot(p.x,p.y):
                        rows[j][i] = V((p.x+(q.x-p.x)*.9,p.y+(q.y-p.y)*.9,p.z))

    def robe(self, frame, travel, wind, speed, spin, draw):
        """Two halves over a whole plum robe, split ahead and behind. Each half wraps its own leg and swings with it."""
        hip, q = self.position('Hips'), self.frame('Hips')
        up = q@Z
        down = (-up).lerp(-Z,min(1,max(0,(up.z+.1)/.7)))
        down = down.normalized() if down.length>.2 else -up
        fore = q@-Y
        fore = fore-down*fore.dot(down)
        fore = fore.normalized() if fore.length>.2 else down.orthogonal().normalized()
        left = -down.cross(fore)
        length = 1.6+.98*min((self.position(s+'Leg')-self.position(s+'UpLeg')).length+(self.position(s+'Foot')-self.position(s+'Leg')).length for s in SIDES)
        # How far off the deck the hem stays. Lying down she has none.
        off = min(7.5,.17*hip.z) if up.z>.35 else -99
        limbs = self.who['limbs']
        world = lambda p,sign=1: hip+fore*p.x+left*(p.y*sign)+down*p.z

        def leg(side, sign, thigh, shin):
            top, knee, foot = (self.position(side+n)-hip for n in ('UpLeg','Leg','Foot'))
            flat = lambda p: (p.dot(fore),p.dot(left)*sign,p.dot(down))
            out = [(*flat(top.lerp(knee,i/9)),limbs['thigh']*(1.1-.12*i/9)+thigh) for i in range(10)]
            return out+[(*flat(knee.lerp(foot,i/9)),limbs['shin']*(1.1-.1*i/9)+shin) for i in range(1,10)], [flat(top),flat(knee),flat(foot)]

        # The plum robe first: whole all the way round, stretched over both legs.
        around, below = 40, 12
        both = leg('Right',1,.1,.1)[0]+leg('Left',1,.1,.1)[0]
        under = []
        for j in range(below+1):
            t = j/below
            h = -1.4+length*t
            reach = []
            for i in range(around):
                u, v = cos(tau*i/around), sin(tau*i/around)
                push = max(x*u+y*v+r-((h-d)*.2 if h>d else (d-h)) for x,y,d,r in both)
                rest = 5.7+.9*t
                reach.append(max(rest,push) if j>1 else rest+(max(rest,push)-rest)*.4*j)
            reach = [max(reach[i],(reach[i-1]+reach[(i+1)%around])/2) for i in range(around)]
            ring = []
            for i in range(around):
                a = tau*i/around
                slope = (reach[(i+1)%around]-reach[i-1])/(2*tau/around)
                ring.append(V((reach[i]*cos(a)-slope*sin(a),reach[i]*sin(a)+slope*cos(a),h)))
            under.append(evenly(ring,around,True))
        self.taut(under)
        spread = [[0]*72 for _ in under]
        for j,ring in enumerate(under):
            for a,b in zip(ring,ring[1:]+ring[:1]):
                for k in range(5):
                    p = a.lerp(b,k/5)
                    slot = int(round(atan2(p.y,p.x)/tau*72))%72
                    spread[j][slot] = max(spread[j][slot],hypot(p.x,p.y))

        def away(x, y, u, v, sign):
            """Straight from her hips, or out to the side of its leg where that would carry the back edge round to the front."""
            far = max(.01,hypot(x,y))
            aside = min(1,max(0,(.6-(x*u+y*v)/far)/.6))
            x, y = x/far*(1-aside), y/far*(1-aside)+sign*aside
            far = max(.01,hypot(x,y))
            return x/far, y/far

        def clear(p, u, v, sign):
            """Move a point of the dark cloth out until it is outside the plum robe. (u, v) is the way its column faces."""
            j = min(below,max(0,(p.z+1.4)/length*below))
            k = min(below-1,int(j))
            u, v = away(p.x,p.y,u,v,sign)
            for step in range(60):
                x, y = p.x+u*step*.5, p.y+v*step*.5
                turn = atan2(y,x)/tau*72
                i, t = int(turn//1), turn-turn//1
                wide = sum(w*(spread[m][i%72]*(1-t)+spread[m][(i+1)%72]*t) for m,w in ((k,1-(j-k)),(k+1,j-k)))+1.15
                if hypot(x,y)>=wide:
                    break
            return V((x,y,p.z))

        halves, drifts = [], []
        for number,(side,sign) in enumerate((('Right',-1),('Left',1))):
            samples, joints = leg(side,sign,.7,.7)
            # Where the half hangs from: down the thigh, then between the shin and straight down.
            line = [joints[0]]
            for (x,y,d),part in zip(joints[1:],(1,.6)):
                px, py, pd = line[-1]
                line.append((px+(x-px)*part,py+(y-py)*part,max(pd+2,d)))

            def centre(h):
                x, y, _ = line[0]
                for (x0,y0,d0),(x1,y1,d1) in zip(line,line[1:]):
                    t = min(1,max(0,(h-d0)/(d1-d0)))
                    if t>0:
                        x, y = x0+(x1-x0)*t, y0+(y1-y0)*t
                t = min(1,max(0,h/9))
                return x*t*.8, y*(.35+.4*t)
            # Over a knee that is bent far forward the cloth falls in towards the shin, or its front hangs like a box.
            fall = .16+.3*min(1,max(0,(joints[1][0]-7)/9))
            angles = [turned(i) for i in range(COLUMNS)]
            rows = []
            for j in range(ROWS+1):
                t = j/ROWS
                h = -1.6+length*t
                cx, cy = centre(h)
                wide, deep = 6.7+2.4*t-cy*.75, 5.7+4.2*t
                reach = []
                for a in angles:
                    u, v = cos(a), sin(a)
                    base = wide*deep/sqrt((deep*v)**2+(wide*u)**2)
                    push = max((x-cx)*u+(y-cy)*v+r-((h-d)*fall if h>d else (d-h)*1.1) for x,y,d,r in samples)
                    reach.append(max(base,push) if j>1 else base+(max(base,push)-base)*.5*j)
                reach = [max(reach[i],(reach[max(0,i-1)]+reach[min(COLUMNS-1,i+1)])/2) for i in range(COLUMNS)]
                ring = []
                for i,a in enumerate(angles):
                    r = reach[i]+.6*t*t*sin(a*8+number*1.3+.7*sin(a*3))
                    p = V((cx+r*cos(a),(cy+r*sin(a))*sign,h))
                    p = clear(p,cos(a),sin(a)*sign,sign) if j else p
                    ring.append(V((p.x,p.y*sign,h)))
                rows.append(ring)
            self.taut(rows)
            columns = [[world(p,sign) for p in path] for path in self.hang(rows,samples,[length]*COLUMNS,ROWS+1,lambda p,sign=sign: world(p,sign).z,[off]*COLUMNS)]
            if self.tween:
                before, after, part = self.tween
                drift = [[a.lerp(b,part) for a,b in zip(*pair)] for pair in zip(before['drift'][number],after['drift'][number])]
            else:
                drift = []
                for c in range(CORDS):
                    path = columns[round(c*(COLUMNS-1)/(CORDS-1))]
                    flap = sin(frame*.27+c*1.3+number*2)
                    force = V((0,.04+.09*wind+.42*speed+.2*spin,-.12+.05*flap+.1*speed+.16*spin))
                    chain = self.solve(f'Robe {number}{c}',[p+travel for p in path],force,.3,.68,(),1.2,7)
                    out = path[-1]-hip-down*(path[-1]-hip).dot(down)
                    out = out.normalized() if out.length>.1 else fore
                    drift.append([(p-travel-g)-out*min(0,(p-travel-g).dot(out)) for p,g in zip(chain,path)])
            drifts.append(drift)
            halves.append((side,columns,drift))
        self.drift = drifts
        if not draw:
            return

        # Between her legs the plum hem rides up.
        gaps = []
        for p in under[-1]:
            gap = min(hypot(p.x-x,p.y-y) for x,y,d,r in both if d>length*.45) if any(d>length*.45 for *_,d,r in both) else 0
            gaps.append(min(1,max(0,(gap-4)/11)))
        for _ in range(5):
            gaps = [(gaps[i-1]+gaps[i]*2+gaps[(i+1)%around])/4 for i in range(around)]
        lengths, hems = [length*(.9-.25*g) for g in gaps], [off+1+hip.z*.24*g for g in gaps]
        sway = sum((sum((c[-1] for c in d),V())/CORDS for d in drifts),V())*.25
        plum = []
        for i,path in enumerate(self.hang(under,both,lengths,below+1,lambda p: world(p).z,hems)):
            run = []
            for j,p in enumerate(path):
                t = j/below
                out = V((p.x,p.y,0)).normalized()*(.5*t*(1 if i%4 in (1,2) else -.6))
                p = world(p+out)+sway*t*t
                run.append(V((p.x,p.y,max(1.1+.15*(below-j),p.z))))
            plum.append(run)
        rings = [[path[j] for path in plum] for j in range(below+1)]
        inner = [[p+(sum(r,V())/around-p)*.1 for p in r] for r in rings[::-1][:-1]]
        cloth = Solid()
        cloth.loft(rings+inner,lambda i,j: 'plumdark' if i<below-1 else 'plum' if i==below-1 else 'plumdark')
        self.articulated('Under robe','Hips',cloth)
        for i in range(1,around,4):
            self.crease(f'Under crease {i}',[(plum[i-1][j],plum[i][j],plum[(i+1)%around][j]) for j in range(2,below)],hip,down,'plumdeep')

        # How wide the plum robe has come out, by depth and direction, so the dark cloth can stay outside it.
        tall, table = 30, {}
        slot = lambda x,y,h: (int((h+3)/(length+6)*tall),int(round(atan2(y,x)/tau*72))%72)
        for i,path in enumerate(plum):
            other = plum[(i+1)%around]
            for j in range(below):
                for k in range(9):
                    p = path[j].lerp(path[j+1],k%3/3).lerp(other[j].lerp(other[j+1],k%3/3),k//3/3)-hip
                    x, y, h = p.dot(fore), p.dot(left), p.dot(down)
                    m, a = slot(x,y,h)
                    for key in ((m,a),(m-1,a),(m+1,a),(m,(a+1)%72),(m,(a-1)%72)):
                        table[key] = max(table.get(key,0),hypot(x,y))

        def outside(p, u, v, sign):
            q = p-hip
            u, v = away(q.dot(fore),q.dot(left),u,v,sign)
            for step in range(120):
                q = p+(fore*u+left*v)*(step*.2)-hip
                x, y = q.dot(fore), q.dot(left)
                if hypot(x,y)>=table.get(slot(x,y,q.dot(down)),0)+1.1:
                    break
            return q+hip

        for side,columns,drift in halves:
            sheet = []
            for i,path in enumerate(columns):
                at = i*(CORDS-1)/(COLUMNS-1)
                c = min(CORDS-2,int(at))
                t = at-c
                t = t*t*(3-2*t)
                run, a = [], turned(i)
                sign = 1 if side=='Left' else -1
                facing = cos(a), sin(a)*sign, sign
                for j in range(ROWS+1):
                    p = outside(path[j]+drift[c][j].lerp(drift[c+1][j],t),*facing)
                    low = 1.+.22*(ROWS-j)
                    run.append(V((p.x,p.y,low)) if p.z<low else p)
                sheet.append(run)
            for k in range(4):
                # Once all over, then the hem again: a fold tighter than the cloth is thick would turn it inside out.
                sheet = [sheet[0]]+[[(a+b*2+c)*.25 if k==0 or j>ROWS-5 else b for j,(a,b,c) in enumerate(zip(*three))]
                                    for three in zip(sheet,sheet[1:],sheet[2:])]+[sheet[-1]]
            for _ in range(2):
                sheet = [[run[0]]+[(run[j-1]+run[j]*2+run[j+1])*.25 for j in range(1,ROWS)]+[run[-1]] for run in sheet]
            normals, turn = [], 0
            for i in range(COLUMNS):
                a, b = sheet[max(0,i-1)], sheet[min(COLUMNS-1,i+1)]
                run = []
                for j in range(ROWS+1):
                    normal = (b[j]-a[j]).cross(sheet[i][min(ROWS,j+1)]-sheet[i][max(0,j-1)])
                    run.append(normal.normalized() if normal.length>.01 else V())
                    turn += run[-1].dot(sheet[i][j]-sum((s[j] for s in sheet),V())/COLUMNS)
                normals.append(run)
            inward = -.25 if turn>0 else .25
            for _ in range(2):
                normals = [[(normals[max(0,i-1)][j]+n*2+normals[min(COLUMNS-1,i+1)][j]).normalized() for j,n in enumerate(run)] for i,run in enumerate(normals)]
            inside = [[p+n*inward for p,n in zip(*pair)] for pair in zip(sheet,normals)]
            rings = [[sheet[i][j] for i in range(COLUMNS)]+[inside[i][j] for i in range(COLUMNS-1,-1,-1)] for j in range(ROWS+1)]

            def tone(row, column):
                if column>=COLUMNS:
                    return 'plumdark'
                return 'plum' if column in (0,COLUMNS-2,COLUMNS-1) or row>=ROWS-1 else 'robe'
            solid = Solid()
            solid.loft(rings,tone)
            # A loft closes its ends with one face each, stretched across the whole fold: it shows as dark specks at the hem. Quads round the rim instead.
            del solid.faces[-2:], solid.colors[-2:]
            for end,paint in ((0,'plumdark'),(ROWS*2*COLUMNS,'plum')):
                for i in range(COLUMNS-1):
                    face = (end+i,end+i+1,end+2*COLUMNS-2-i,end+2*COLUMNS-1-i)
                    solid.faces.append(face if end else face[::-1])
                    solid.colors.append(paint)
            self.articulated(side+' robe','Hips',solid)
            for i in (5,10,15,19):
                self.crease(f'{side} crease {i}',[(sheet[i-1][j],sheet[i][j],sheet[i+1][j]) for j in range(3,ROWS-1)],hip,down,'robedark')
            line = [[],[]]
            for i in range(COLUMNS):
                out = (sheet[i][ROWS-1]-inside[i][ROWS-1]).normalized()*.12
                for run,back in zip(line,(.12,.5)):
                    run.append(sheet[i][ROWS-1].lerp(sheet[i][ROWS-2],back)+out)
            self.surface(side+' hem line','Hips',line[0]+line[1],[(k,k+1,COLUMNS+k+1,COLUMNS+k) for k in range(COLUMNS-1)],['gold']*(COLUMNS-1),clamp=False)

    def crease(self, name, runs, hip, down, paint):
        """A fold drawn as a needle of dark cloth. runs are (left neighbour, point, right neighbour) down a column."""
        n, sides = len(runs), ([],[])
        for k,(a,p,b) in enumerate(runs):
            on = b-a
            on = on.normalized() if on.length>.01 else X
            out = p-hip-down*(p-hip).dot(down)
            out = out-on*out.dot(on)
            out = out.normalized()*.14 if out.length>.01 else V()
            w = .33*sin(pi*(k+.3)/(n-.3))
            for run,way in zip(sides,(-1,1)):
                run.append(p+out+on*(w*way))
        self.surface(name,'Hips',sides[0]+sides[1],[(k,k+1,n+k+1,n+k) for k in range(n-1)],[paint]*(n-1),clamp=False)

    def stocking(self, side):
        """Slim dark trousers, tied under the knee, down to the tabi."""
        hip, knee, ankle = (self.position(side+n) for n in ('UpLeg','Leg','Foot'))
        limbs = self.who['limbs']
        leg = Solid()
        size, small = limbs['thigh'], limbs['shin']
        turn = (ankle-knee).normalized()
        bend = (knee-hip).normalized()
        path = [hip.lerp(knee,t) for t in (.1,.45,.8)]+[knee-bend*1.4+turn*.4,knee+turn*2.4]+[knee.lerp(ankle,t) for t in (.4,.7,.98)]
        leg.cord(path,[size*.8,size,size*.86,size*.78,small*1.02,small,small*.8,small*.66],
                 lambda i,j: 'legdark' if i in (3,) else 'leg',n=16)
        self.articulated(side+' leg',side+'Leg',leg)

    # ---- tails ----
    def headroot(self):
        q = self.frame('Head')
        return self.position('Head')+q@self.skull, q

    def ponytail(self, frame, travel, wind, speed, spin, draw):
        base, q = self.headroot()
        root = base+q@(tie()+CROWN*1.5)
        back = q@Y
        level = V((back.x,back.y,0))
        level = level.normalized() if level.length>.25 else V((0,1,0))
        lying = max(0,1-abs((q@Z).z)*1.6)
        links, step = 15, 4.0
        guide, way = [root+travel], q@CROWN
        for k in range(links):
            t = k/(links-1)
            wave = sin(frame*.24-5.2*t)
            fall = keyed([(0,.8),(.08,.25),(.2,-.45),(.4,-1.35),(.68,-1.9),(.86,-1.3),(1,-.45)],t)[0]*(1-.5*lying)
            aim = level*(1+.2*wave)+Z*(fall+.32*wave*t+.55*speed*t+.25*spin)
            way = way.lerp(aim.normalized(),.72).normalized()
            guide.append(guide[-1]+way*step)
        trunk = [(self.position('Hips')+travel,self.position('Spine2')+travel,5.8)]
        chain = self.solve('Ponytail',guide,V((0,.07+.1*wind+.22*speed,.05*wind-.05)),.26,.78,trunk,2.8)
        if not draw:
            return
        path = [p-travel for p in chain]
        for _ in range(6):
            path = [path[0]]+[(a+b*2+c)*.25 for a,b,c in zip(path,path[1:],path[2:])]+[path[-1]]
        path = smooth(path)
        n = len(path)-1
        u = q@X
        frames = []
        for i,p in enumerate(path):
            along = (path[min(n,i+1)]-path[max(0,i-1)]).normalized()
            u = u-along*u.dot(along)
            u = u.normalized() if u.length>.05 else along.orthogonal().normalized()
            # In the picture the tail always shows its broad side.
            seen = X.cross(along)
            v = seen.normalized() if seen.length>.35 else along.cross(u)
            frames.append((p,along,v,v.cross(along)))
        # One heavy fall of hair and the strands that leave it, each to its own point.
        for name,shift,deep,end,size,spread in (('Main',0,0,.93,1,0),('Upper',.95,-.35,.8,.62,2.6),('Under',-.95,-.3,1,.66,-1.8),
                                                ('Near',.25,-.75,.66,.5,1.0),('Loose',-1.25,.3,.72,.4,-4.6)):
            strand, rings = Solid(), []
            last = round(n*end)
            for i in range(last+1):
                t = i/last
                p, along, v, w = frames[i]
                r = size*keyed([(0,1.7),(.06,2.0),(.16,2.6),(.32,3.05),(.52,2.85),(.72,2.0),(.9,.85),(1,.03)],t)[0]
                full = keyed([(0,.7),(.25,1.9),(.6,1.9),(1,1.3)],t)[0]
                centre = p+v*(shift*full+spread*max(0,t-.45)**2*2.2)+w*deep*full
                rings.append([centre+v*(cos(tau*j/12)*r)+w*(sin(tau*j/12)*r*.72) for j in range(12)])
            lit = {'Main':(3,),'Upper':(1,),'Near':(2,)}.get(name,())
            strand.loft(rings,lambda i,j,lit=lit,last=last: 'hairlit' if j in lit and .12*last<i<.7*last else 'hair')
            self.articulated('Ponytail '+name,'Head',strand)

    def sidelocks(self, travel, wind, speed, draw):
        base, q = self.headroot()
        for name,a,wide,long in (('right',-1.42,1.15,1),('left',1.42,1.15,1)):
            root = q@(scalp(a*.86,11.6,1.02)*HEAD)
            brow = q@(scalp(a*.95,9.0,1.1)*HEAD)
            ear = q@(scalp(a,5.8,1.17)*HEAD)
            low = q@(scalp(a*1.03,1.6,1.15)*HEAD)
            tip = low+(-Z*.7+q@-Z*.3)*7.5
            guide = [base+travel+p for p in (root,brow,ear,low,tip)]
            path = self.solve('Sidelock '+name,guide,V((0,.15+speed*.35,wind*.12)),.5,.58)
            if draw:
                lock = Solid()
                leaf(lock,smooth([p-travel for p in path]),[wide*w for w in (.4,.75,1,1.05,1,.9,.7,.4,.05)],q@Y,
                     lambda i,j: 'hairlit' if j==1 and 1<i<5 else 'hair',.42)
                self.articulated('Sidelock '+name,'Head',lock)

    def strips(self, frame, travel, wind, speed, spin, draw):
        """The long redaction strip and the plum sash end that stream from the knot of her obi."""
        q = self.frame('Hips')
        root = self.round_trunk(self.sections(),1.3,pi,3.2)
        back = q@Y
        level = V((back.x*.5,back.y,0))
        level = level.normalized() if level.length>.25 else V((0,1,0))
        legs = [(self.position(s+a)+travel,self.position(s+b)+travel,r) for s in SIDES for a,b,r in (('UpLeg','Leg',7.5),('Leg','Foot',5.5))]
        for name,links,step,droop,lift,phase,wide in (('Sash end',9,3.3,1.5,.35,1.4,1.75),('Redaction',13,3.6,.62,.5,0,1.9)):
            guide = [root+travel]
            for k in range(links):
                t = (k+1)/links
                wave = sin(frame*.3-5.6*t+phase)
                dz = -droop*(.35+1.1*t)+.5*wave*(.3+.7*t)+lift*speed+.2*spin
                guide.append(guide[-1]+(level+Z*dz).normalized()*step)
            chain = self.solve(name,guide,V((0,.16+.11*wind+.2*speed,.06*wind-.05)),.22,.77,legs,1.3)
            if not draw:
                continue
            path = smooth(smooth([p-travel for p in chain]))
            n, rings = len(path)-1, []
            for i,p in enumerate(path):
                along = (path[min(n,i+1)]-path[max(0,i-1)]).normalized()
                across = X.cross(along)
                across = across.normalized() if across.length>.3 else Z
                if rings and across.dot(before)<0:
                    across = -across
                before = across
                thick = along.cross(across)
                w = wide*min(1,.55+i/n*3)
                if name=='Sash end':
                    w *= min(1,(1-i/n)*3+.25)
                # A twist that travels down the strip.
                tilt = .35*sin(frame*.2-7*i/n+phase)
                face = across*cos(tilt)+thick*sin(tilt)
                edge = thick*cos(tilt)-across*sin(tilt)
                rings.append([p+face*(s*w)+edge*h for s,h in ((-1,-.17),(-.6,-.17),(.6,-.17),(1,-.17),(1,.17),(.6,.17),(-.6,.17),(-1,.17))])
            ribbon = Solid()
            if name=='Redaction':
                # Lines of writing, struck out in black.
                bars = {i for a,b in ((8,13),(16,25),(28,31),(34,42),(45,47)) for i in range(a,b)}
                ribbon.loft(rings,lambda i,j: 'ink' if i in bars and j in (1,5) else 'gold' if i>=n-1 else 'paper')
            else:
                ribbon.loft(rings,lambda i,j: 'gold' if n-6<=i<=n-5 else 'plumlit' if j in (0,1,2) else 'plum')
            self.articulated(name,'Hips',ribbon)

    # ---- staff and arms ----
    def staff_and_arms(self, frame):
        held = self.held[0]
        blade = V()
        slide = 0
        if held.at=='hand':
            blade, slide = self.level(held,self.at_frame('slide',0,frame))
            # place() of render.py puts the socket at held.rest, in the hand's own axes. Run it along the staff.
            unit = self.rig.matrix_world.to_scale().x
            hand = (self.rig.matrix_world@self.bone('RightHand').matrix).to_quaternion()
            if not hasattr(held,'home'):
                held.home = held.rest.copy()
            held.rest = held.home+hand.inverted()@(blade*(slide/1000/unit))
        right = self.grip('Right')
        both = held.at=='hand' and self.at_frame('hands','both',frame)=='both'
        for side in SIDES:
            shoulder, elbow = self.position(side+'Arm'), self.position(side+'ForeArm')
            wrist = self.position(side+'Hand')
            hand, haft = self.grip(side), None
            upper, lower = (elbow-shoulder).length, (hand-elbow).length
            if side=='Right':
                haft = blade if held.at=='hand' else None
            elif both:
                # She takes the staff where her hand is nearest to it, as far along as her arm allows.
                near, far = held.spec.get('hold',(7,26))
                want = max(near,min(far,(hand-right).dot(blade)))
                reach = (upper+lower)*.985
                spots = [near+(far-near)*i/24 for i in range(25)]
                within = [d for d in spots if (right+blade*d-shoulder).length<=reach]
                behind = [-d for d in spots if (right-blade*d-shoulder).length<=reach and -d+slide>BUTT+4]
                spot = min(within or behind,key=lambda d:abs(d-want),default=None)
                if spot is not None:
                    hand, haft = right+blade*spot, blade
            elbow = self.bent(shoulder,elbow,hand,upper,lower)
            self.sleeve(side,shoulder,elbow,hand)
            self.glove(side,elbow,hand,haft)

    def level(self, held, slide):
        """Keep the staff off the deck: a steep one planted on it runs up through her hand, any other tips. Returns its way and
        its slide."""
        height = self.grip(held.side).z
        def lowest():
            s, c = sin(radians(held.aim)), cos(radians(held.aim))
            z, x = min(((p.x+slide)*s+p.z*c,p.x+slide) for p in held.solid.vertices)
            return height+z-.6*self.ink, x
        steep = sin(radians(held.aim))
        if steep>.5 and lowest()[0]<0:
            slide += min(34,-lowest()[0]/steep)
        for _ in range(120):
            off, end = lowest()
            if off>=-.01:
                break
            # The end that is too low comes up.
            held.aim += (1 if cos(radians(held.aim))>=0 else -1)*(1 if end>0 else -1)
        return radial(-radians(held.yaw))*cos(radians(held.aim))+Z*sin(radians(held.aim)), slide

    @staticmethod
    def bent(shoulder, elbow, hand, upper, lower):
        """The elbow of an arm that must end at hand, bent the way the source bends it."""
        line = hand-shoulder
        d = max(abs(upper-lower)+.2,min(upper+lower-.05,line.length))
        axis = line.normalized()
        pole = (elbow-shoulder)-axis*(elbow-shoulder).dot(axis)
        pole = pole.normalized() if pole.length>.2 else (-Z-axis*-axis.z).normalized()
        along = (upper**2+d**2-lower**2)/(2*d)
        return shoulder+axis*along+pole*sqrt(max(0,upper**2-along**2))

    def sleeve(self, side, shoulder, elbow, hand):
        """A wide sleeve. It bags under the forearm, and slides to the elbow when the hand goes up."""
        fore = (hand-elbow).normalized()
        raised = min(1,max(0,fore.z*1.2))
        end = 1+.84-.42*raised                # 0 shoulder, 1 elbow, 2 wrist
        path = [shoulder.lerp(elbow,-.12),shoulder,elbow,hand]
        def spot(t):
            return shoulder.lerp(elbow,t) if t<1 else elbow.lerp(hand,t-1)
        chest = self.frame('Spine2')
        inward = chest@X*(1 if side=='Right' else -1)
        rings, inner, count, n = [], [], 15, 18
        u = None
        for i in range(count):
            t = -.16+(end+.16)*i/(count-1)
            p = spot(max(-.16,t))
            on = (spot(t+.16)-spot(t-.16)).normalized()
            u = on.orthogonal() if u is None else u
            u = (u-on*u.dot(on)).normalized()
            v = on.cross(u)
            r = keyed([(-.16,1.4),(0,3.0),(.3,3.35),(1,3.2),(1.4,3.3),(2,3.5)],t)[0]
            bag = keyed([(-.16,0),(.45,.4),(1,3.2),(1.45,6.2),(2,7.4)],t)[0]*(1-.25*raised)
            fall = -Z-on*(-Z).dot(on)         # as long as the arm is level
            if t<.12:
                p = p+inward*(.12-t)*3
            ring, mouth = [], []
            for j in range(n):
                a = tau*j/n
                d = u*cos(a)+v*sin(a)
                hang = fall*(bag*max(0,d.dot(fall))**.7) if fall.length>.05 else V()
                ring.append(p+d*r+hang)
                mouth.append(p+(d*r+hang)*.86)
            rings.append(ring)
            inner.append(mouth)
        # Turned in at the cuff: a plum lining you can see into.
        hole = [[p-fore*.2 for p in inner[-1]],[p.lerp(sum(inner[-4],V())/n,.35) for p in inner[-4]]]
        solid = Solid()
        solid.loft(rings+hole,lambda i,j: 'robe' if i<count-3 else 'paper' if i==count-3 else 'plum' if i==count-2 else 'plumlit' if i==count-1 else 'plumdark')
        self.articulated(side+' sleeve',side+'Arm',solid)
        arm = Solid()
        arm.cord([elbow.lerp(hand,.1),elbow.lerp(hand,.55),elbow.lerp(hand,.93)],[1.9,1.75,1.4],lambda i,j: 'leg',n=12)
        self.articulated(side+' forearm',side+'ForeArm',arm)

    def glove(self, side, elbow, hand, haft):
        """A slight hand, closed round the staff or loosely curled."""
        fore = (hand-elbow).normalized()
        solid = Solid()
        if haft is None:
            if side=='Left' and self.clip.get('palm'):
                self.palm(side,hand,fore)
                return
            back = self.frame(side+'Hand')@X*(1 if side=='Left' else -1)
            back = (back-fore*back.dot(fore))
            back = back.normalized() if back.length>.1 else fore.orthogonal().normalized()
            thumb = fore.cross(back)*(1 if side=='Left' else -1)
            solid.vertices = [hand+(fore*(p.x+.4)+back*p.y+thumb*p.z)*.68 for p in self.knuckles.vertices]
            solid.faces, solid.colors = self.knuckles.faces, ['skin']*len(self.knuckles.faces)
            name = ' fist'
        else:
            u, v = axes(haft,fore)
            solid.cord([hand-fore*3,hand-fore*1.0],[1.3,1.75],'skin',n=12)
            for i in range(4):
                h = -2.1+i*1.35
                ring = [hand+haft*h+u*(cos(tau*k/14)*1.95)+v*(sin(tau*k/14)*1.85) for k in range(14)]
                solid.cord(ring,.78,'skin',n=8,loop=True)
            solid.cord([hand+haft*2.4-fore*1.6,hand+haft*2.9+u*.4,hand+haft*2.6+u*1.7+v*.9],[.75,.85,.55],'skin',n=8)
            name = ' grip'
        self.show_hand(side,name,solid)

    def show_hand(self, side, name, solid):
        self.articulated(side+name,side+'Hand',solid)
        for each in (' grip',' fist',' palm'):
            if side+each in self.parts:
                self.parts[side+each].hide_render = each!=name

    def palm(self, side, hand, fore):
        """An open hand, held up to stop him."""
        up = (fore*.35+Z).normalized()
        flat = (-Y-up*-up.y).normalized()
        wide = up.cross(flat)
        solid = Solid()
        solid.cord([hand-fore*2.4,hand-fore*.6,hand+up*.8],[1.2,1.35,1.5],'skin',n=10)
        solid.profile(hand+up*1.6,wide,flat,[(-1.4,2.0,1.0),(0,2.4,1.1),(1.6,2.3,.9)],['skin','skin'],n=12)
        for k in range(4):
            root = hand+up*2.6+wide*((k-1.5)*1.15)
            solid.cord([root,root+up*1.9+flat*.15,root+up*(4 if k in (1,2) else 3.5)-flat*.35],[.72,.68,.4],'skin',n=8)
        solid.cord([hand+up*.6+flat*.5,hand+up*1.5+flat*2.0,hand+up*2.7+flat*2.7],[.8,.7,.42],'skin',n=8)
        self.show_hand(side,' palm',solid)
