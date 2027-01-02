"""How a drawing of Corrupted Rem is put together: traced parts on a flat skeleton. Plain Python and numpy, so that corrupted_rem_view.py can show a pose in a second without Blender.

Every part (corrupted_rem_<sheet>.json and .png, made by corrupted_rem_trace.py) is cut by a polygon out of one of the owner's pictures and read down to a few flat tones with hard edges. A part
knows its own place in that picture, in mm: how far ahead of his hips and how high over the deck. So at rest, in the stance of the picture, each lies exactly where it was painted.

  joints     JOINTS says where the joints are in a picture, REST where the rig has them in the same stance. A joint of the drawing (T) is the rig's joint of this moment, moved by what was
             between the two, turned with the bone it hangs on. The renderer's own joints (J) and the lean of hips, chest, head and feet (A) are all that is read of the 3D pose
  along      a part is carried from the line it was painted along to another one: a limb round its joint, the trunk from belt to neck, cloth on its cord. It keeps its breadth
  fixed      a part that keeps its shape: turned about a joint
  loose      a part on a chain: along its painted line at the wind it was painted in (calm), down without any, out behind him in a storm

f is ahead of him and u is up, mm. What covers what is its place in ORDER (corrupted_rem_order.py): the camera looks along +X, and a part is laid as deep as its place says.
"""
import json
from math import atan2, cos, degrees, radians, sin, sqrt, tau
from pathlib import Path
import numpy as np

HERE = Path(__file__).resolve().parent
SIDES = ('Right','Left')
# ---- the owner's pictures: where his hips and the deck are in them, px, and how many px are a mm of these files
PLACE = dict(side=(214,943,9.355), wide=(1165,948,10.94), back=(667,941,9.355), front=(512,1500,16.23))
# The joints in the pictures, px. belt is the middle of his belt, neck the root of his neck, skull where neck and head meet.
SEEN = dict(
    side=dict(belt=(238,440),neck=(246,238),skull=(246,208),Rightshoulder=(222,275),Rightelbow=(258,387),Rightwrist=(293,498),Righthand=(293,528),Leftshoulder=(288,286),Leftelbow=(312,402),
              Leftwrist=(327,502),Lefthand=(321,552),Righthip=(215,537),Rightknee=(181,735),Rightankle=(150,890),Lefthip=(256,532),Leftknee=(272,730),Leftankle=(277,886)),
    wide=dict(belt=(1186,536),neck=(1192,346),skull=(1198.75,320),Rightshoulder=(1140,385),Rightelbow=(1022,478),Rightwrist=(1112,497),Righthand=(1142,497),Leftshoulder=(1268,392),Leftelbow=(1385,410),
              Leftwrist=(1462,388),Lefthand=(1480,372),Righthip=(1140,628),Rightknee=(1010,765),Rightankle=(893,892),Lefthip=(1215,628),Leftknee=(1400,700),Leftankle=(1405,884)),
    back=dict(belt=(675,425),neck=(680,243),skull=(681,222),Rightshoulder=(745,278),Rightelbow=(764,398),Rightwrist=(774,508),Righthand=(773,532),Leftshoulder=(604,280),Leftelbow=(588,398),
              Leftwrist=(567,508),Lefthand=(568,532),Righthip=(712,540),Rightknee=(716,735),Rightankle=(716,886),Lefthip=(640,540),Leftknee=(634,735),Leftankle=(634,886)),
    front=dict(belt=(520,582),neck=(512,288),skull=(512,252),Rightshoulder=(396,345),Rightelbow=(318,530),Rightwrist=(226,690),Righthand=(206,730),Leftshoulder=(638,350),Leftelbow=(706,530),
               Leftwrist=(800,690),Lefthand=(820,730),Righthip=(440,760),Rightknee=(430,1120),Rightankle=(430,1410),Lefthip=(580,760),Leftknee=(600,1120),Leftankle=(600,1410)))


def place(picture, x, y):
    x0, deck, k = PLACE[picture]
    return np.array(((x-x0)/k,(deck-y)/k))


JOINTS = {name:{k:place(name,*v) for k,v in joints.items()} for name,joints in SEEN.items()}
REST = {name:dict(J={k:np.array(v) for k,v in rest['J'].items()},A=rest['A']) for name,rest in json.loads((HERE/'corrupted_rem_rest.json').read_text()).items()}


GRIP = -37.         # the way the grip of his sword points in the side view, degrees up from ahead


# ---- lines ---------------------------------------------------------------------------------------------------------
def rot(v, a):
    """Vectors (.., 2) turned by degrees, nose up."""
    v, c, s = np.asarray(v,float), cos(radians(a)), sin(radians(a))
    return np.stack([v[...,0]*c-v[...,1]*s,v[...,0]*s+v[...,1]*c],-1)


def ang(v):
    return degrees(atan2(v[1],v[0]))


def turn(a, b):
    """The shorter way from one angle to another."""
    return (b-a+180)%360-180


def lerp(a, b, t):
    return a+(b-a)*t


def dense(points, n=160):
    """A smooth line through points, n of it at even steps. n 0: as it comes, twelve steps from each point to the next."""
    p = np.array(points,float)
    if len(p)>2:
        q = [p[:1]]
        t = np.linspace(0,1,13)[1:,None]
        for i in range(len(p)-1):
            a, b, c, d = p[max(0,i-1)], p[i], p[i+1], p[min(len(p)-1,i+2)]
            q.append(.5*((2*b)+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t**3))
        p = np.concatenate(q)
    if not n:
        return p
    s = np.concatenate([[0],np.cumsum(np.hypot(*np.diff(p,axis=0).T))])
    return np.stack([np.interp(np.linspace(0,s[-1],n),s,p[:,k]) for k in (0,1)],1)


def frames(line):
    t = np.gradient(line,axis=0)
    t /= np.hypot(*t.T)[:,None]+1e-9
    return t, np.stack([-t[:,1],t[:,0]],1)


def two(a, b, long, short, side):
    """The joint between a and b, on the side where a bone had it."""
    d = b-a
    far = max(1e-6,np.hypot(*d))
    u, reach = d/far, max(abs(long-short)+1e-3,min(long+short-1e-3,far))
    x = (long*long+reach*reach-short*short)/(2*reach)
    n = np.array((-u[1],u[0]))*sqrt(max(0,long*long-x*x))
    return a+u*x+(n if (side-a)@n>=0 else -n)


def limb(a, b, c):
    """A line down an arm or a leg: round at the joint, and a little beyond both ends."""
    return [a+(a-b)*.45,a,lerp(a,b,.45),lerp(a,b,.78),(lerp(a,b,.9)+lerp(b,c,.1)+b)/3,lerp(b,c,.22),lerp(b,c,.6),c,c+(c-b)*.35]


def round_joint(a, b, c):
    """The line down an arm as 160 places: shoulder, elbow and wrist are always the same ones, however long its halves are drawn."""
    line = dense(limb(a,b,c),0)
    knots = [0,12,48,84,96]            # dense() takes twelve steps from one point of limb() to the next
    out = []
    for i,j,n in zip(knots,knots[1:],(20,60,60,20)):
        part = line[i:j+1]
        s = np.concatenate([[0],np.cumsum(np.hypot(*np.diff(part,axis=0).T))])
        out.append(np.stack([np.interp(np.linspace(0,s[-1],n,endpoint=j==96),s,part[:,k]) for k in (0,1)],1))
    return np.concatenate(out)


def bend_of(line):
    """How sharply a line turns at each of its places, radians a mm, to the left of it."""
    step = np.diff(line,axis=0)
    way = np.unwrap(np.arctan2(step[:,1],step[:,0]))
    long = np.hypot(*step.T)+1e-6
    k = np.concatenate([[0],np.diff(way)/((long[1:]+long[:-1])/2),[0]])
    w = np.exp(-.5*(np.arange(-9,10)/4.)**2)
    return np.convolve(np.pad(k,9,'edge'),w/w.sum(),'valid')


class Along:
    """Carries places from one line to another: as far along it and as far beside it. flip: what was on one side of it comes on the other.

    A line is a list of points, or 100 places and more that are taken as they are. Inside a sharp bend there is no room for the whole breadth: it is pressed together there and never folds over."""
    def __init__(self, before, after, n=160, flip=1):
        self.a, self.b = (np.asarray(l,float) if len(l)>=100 else dense(l,n) for l in (before,after))
        self.fa, self.fb = frames(self.a), frames(self.b)
        self.flip, self.more = flip, bend_of(self.b)-flip*bend_of(self.a)

    def room(self, k, across):
        """across, turned over if it is to be, and pressed together where the line bends to its side."""
        across = across*self.flip
        more = self.more[k]
        room = .9/np.maximum(1e-6,np.abs(more))
        x = np.abs(across)/room
        tight = (across*more>0)&(x>.5)
        return np.where(tight,np.sign(across)*room*(.5+.5*(1-np.exp(-(x-.5)/.5))),across)

    def spot(self, p):
        """Where places lie on the painted line: which step of it, how far beside, and how far before or beyond."""
        k = np.empty(len(p),int)
        for i in range(0,len(p),20000):
            k[i:i+20000] = ((p[i:i+20000,None]-self.a[None])**2).sum(-1).argmin(1)
        off = p-self.a[k]
        return k, (off*self.fa[1][k]).sum(1), (off*self.fa[0][k]).sum(1)

    def __call__(self, p, spot=None):
        k, across, over = spot or self.spot(p)
        return self.b[k]+self.fb[1][k]*self.room(k,across)[:,None]+self.fb[0][k]*over[:,None]


class Bent(Along):
    """Along a line that was itself painted with a sharp bend. In the crook a place lies as near to the one half as to the other: it goes with both, so the cloth there never tears. What is further
    down the line lies over what is before it."""
    SOFT = 1.7          # mm

    def __call__(self, p, spot=None):
        d = p[:,None]-self.a[None]
        far = (d**2).sum(-1)
        w = np.exp(-(far-far.min(1)[:,None])/self.SOFT**2)
        w /= w.sum(1)[:,None]
        along, across = (d*self.fa[0][None]).sum(-1), (d*self.fa[1][None]).sum(-1)*self.flip
        to = self.b[None]+self.fb[0][None]*along[...,None]+self.fb[1][None]*across[...,None]
        return np.concatenate([(to*w[...,None]).sum(1),(w*np.linspace(0,.6,len(self.a))).sum(1)[:,None]],1)


class Turned(Along):
    """Along a line, for a part that turns with the chest. own: how far beside its line its edges and the line between them are painted, at each place of it. now: where they are to be. What lies
    between two of them is spread between the two. Written from behind him to ahead of him, in the drawing as it was painted."""
    def __init__(self, before, after, own, now, flip=1):
        Along.__init__(self,before,after,flip=flip)
        self.own, self.now = own, now

    def room(self, k, across):
        own, now = self.own[:,k], self.now[:,k]
        out = np.where(across>own[0],now[0]+(across-own[0])*self.flip,now[-1]+(across-own[-1])*self.flip)
        for i in range(len(own)-1):
            wide = own[i]-own[i+1]
            here = (across<=own[i])&(across>=own[i+1])
            out = np.where(here,now[i]+(now[i+1]-now[i])*(own[i]-across)/np.maximum(1e-3,wide),out)
        return out


class Fixed:
    """Carries places as they are: p0 to p1, turned. flip: he looks the other way."""
    def __init__(self, p0, p1, turned=0., flip=1, grow=1.):
        self.p0, self.p1, self.turned, self.flip, self.grow = np.asarray(p0,float), np.asarray(p1,float), turned, flip, grow

    def spot(self, p):
        return None

    def __call__(self, p, spot=None):
        return rot((p-self.p0)*self.grow,self.turned)*np.array((self.flip,1))+self.p1


class Held:
    """Carries a hand: p0 to p1, and the way it was painted along (a0, degrees) to the way it is now (a1). flip -1: the other side of it to us."""
    def __init__(self, p0, p1, a0, a1, flip=1):
        self.p0, self.p1, self.a0, self.a1, self.flip = np.asarray(p0,float), np.asarray(p1,float), a0, a1, flip

    def spot(self, p):
        return None

    def __call__(self, p, spot=None):
        return rot(rot(p-self.p0,-self.a0)*np.array((1,self.flip)),self.a1)+self.p1


class Gripped(Held):
    """Carries a hand on a grip: the fist as the grip lies, and the back of the hand bent toward the forearm, so that the two always meet. painted, now: degrees the forearm goes, in the picture and
    now. wrist: where it ends in the picture."""
    MOST = 84.          # degrees a wrist bends

    def __init__(self, p0, p1, a0, a1, flip, wrist, painted, now):
        Held.__init__(self,p0,p1,a0,a1,flip)
        self.bend = max(-self.MOST,min(self.MOST,self.off(a0,a1,flip,painted,now)))
        self.long = np.hypot(*(wrist-self.p0))
        self.up = (wrist-self.p0)/self.long

    @staticmethod
    def off(a0, a1, flip, painted, now):
        """How much further the wrist is bent than in the picture, degrees."""
        return turn(turn(a0,painted),turn(a1,now)*flip)

    def __call__(self, p, spot=None):
        t = np.clip(((p-self.p0)@self.up-.3)/(self.long-.5),0,1)
        t = t*t*(3-2*t)
        a, q = np.radians(self.bend*t), p-self.p0-self.up*1.2
        q = np.stack([q[:,0]*np.cos(a)-q[:,1]*np.sin(a),q[:,0]*np.sin(a)+q[:,1]*np.cos(a)],1)+self.p0+self.up*1.2
        return np.concatenate([Held.__call__(self,q),.6*(1-t)[:,None]],1)


# ---- the figure ----------------------------------------------------------------------------------------------------
class Figure:
    """What the parts of him share. The costume (corrupted_rem_parts.py) and the quick view (corrupted_rem_view.py) each say how a part is laid and how a chain moves.

    Of every drawing there is: J and A (the rig), fields (hands, left, right, hold, slide), wind, now (the source frame), P and T (the joints in the side view, and where they are now)."""
    def open_sheet(self, name):
        """The parts of corrupted_rem_<name>.json join self.parts_of."""
        if not hasattr(self,'parts_of'):
            self.parts_of, self.lines = {}, {}
        for part,d in json.loads((HERE/f'corrupted_rem_{name}.json').read_text()).items():
            x0, deck, k = PLACE[d['picture']]
            d['at'] = np.array((d['at'][0]-x0/k,deck/k-d['at'][1]))          # its pivot: ahead of his hips, over the deck
            d['sheet'] = name
            self.parts_of[part] = d

    def keep(self, what, now, near):
        """A choice between drawings or places, with slack: the one of before stays as long as it is among near, what poses a little off this one would get. now: what this pose gets by itself.
        Between two exposures it is the choice of the nearer one that stays. It is kept in the snapshots as the prints of the legs are (Legs.wear), so a loop carries it over its seam."""
        if not hasattr(self,'worn'):
            self.worn = {}
        self.wearing = getattr(self,'wearing',{})
        tween = getattr(self,'tween',None)
        told = (tween[0 if tween[2]<.5 else 1] if tween else self.fields or {}).get('worn',{}).get(what)
        if told is None and not tween:
            told = self.worn.get(what)
        told = told if told in near else now
        if not tween:
            self.worn[what] = told
        self.wearing[what] = told
        return told

    def more(self, what, x, limit, slack):
        """Whether x is over a limit, with slack."""
        return self.keep(what,bool(x>limit),{bool(x>limit-slack),bool(x>limit+slack)})

    def line_of(self, part):
        return np.array(self.parts_of[part]['line'])+self.parts_of[part]['at']

    def skeleton(self, picture):
        """The joints of a picture (P), and where this pose has them (T). <bone>_turn: how far each has turned since the picture. Above the belt T is the same whatever the picture."""
        J, A, P = self.J, self.A, JOINTS[picture]
        rj, ra = REST[picture]['J'], REST[picture]['A']
        hips, chest, head = (turn(ra[k],A[k]) for k in ('hips','chest','head'))
        T = dict(hips=J['Hips'],hips_turn=hips,chest_turn=chest,head_turn=head)
        low = np.clip((46.4-J['Hips'][1])/15.9,0,1)*np.clip((75-abs(A['chest']))/30,0,1)
        for joint in ('belt','neck','skull'):
            T[joint] = self.drawn_at(joint,low)
        for s in SIDES:
            T[s+'shoulder'] = self.drawn_at(s+'shoulder',low)
            own, old = JOINTS['side'], REST['side']['J']
            for a,b,c,d in (('shoulder','elbow','Arm','ForeArm'),('elbow','wrist','ForeArm','Hand')):
                T[s+c+'_turn'] = turn(ang(rj[s+d]-rj[s+c]),ang(J[s+d]-J[s+c]))
                # In his stance an arm lies as it is painted, a few degrees off the rig's. The further it is from there, the more it is the rig's.
                before, after, painted = old[s+d]-old[s+c], J[s+d]-J[s+c], own[s+b]-own[s+a]
                moved = turn(ang(before),ang(after))
                near = max(0,1-abs(moved)/45)
                way = ang(after)+turn(ang(before),ang(painted))*near
                # What points at us is drawn shorter, but never as a stump.
                long = lerp(np.hypot(*after),np.hypot(*painted)*np.hypot(*after)/np.hypot(*before),near)
                T[s+b] = T[s+a]+rot((max(5.2,long),0),way)
            T[s+'hand'] = T[s+'wrist']+rot(own[s+'hand']-own[s+'wrist'],turn(ang(own[s+'wrist']-own[s+'elbow']),ang(T[s+'wrist']-T[s+'elbow'])))
            T[s+'hand_turn'] = T[s+'ForeArm_turn']
            foot = T[s+'foot_turn'] = turn(ra[s+'Foot'],A[s+'Foot'])
            T[s+'hip'] = J[s+'UpLeg']+rot(P[s+'hip']-rj[s+'UpLeg'],hips)
            T[s+'ankle'] = J[s+'Foot']+rot(P[s+'ankle']-rj[s+'Foot'],foot)          # a foot that stands stays where it stands
            long = lambda K, a, b: np.hypot(*(K[s+b]-K[s+a]))
            upper = long(P,'hip','knee')*min(1.1,max(.55,long(J,'UpLeg','Leg')/long(rj,'UpLeg','Leg')))
            lower = long(P,'knee','ankle')*min(1.1,max(.55,long(J,'Leg','Foot')/long(rj,'Leg','Foot')))
            grow = max(1,np.hypot(*(T[s+'ankle']-T[s+'hip']))/(upper+lower)*1.0005)
            T[s+'knee'] = two(T[s+'hip'],T[s+'ankle'],upper*grow,lower*grow,J[s+'Leg']+(J[s+'Leg']-lerp(J[s+'UpLeg'],J[s+'Foot'],.5))*2)
        return P, T

    def drawn_at(self, joint, low):
        """Where a joint of his trunk is drawn: a little off the rig's, as the pictures have it at that turn of his. low: 1 in a stance as low as the wide one. He draws his head and shoulders in
        there, and they are so much lower over his belt than upright."""
        bone, part = dict(belt=('Hips','hips'),neck=('Neck','chest'),skull=('Head','head')).get(joint) or (joint.replace('shoulder','Arm'),'chest')
        def off(picture, flip=1):
            j, b = (joint,bone) if flip>0 else tuple(n.replace('Left','?').replace('Right','Left').replace('?','Right') for n in (joint,bone))
            return rot(JOINTS[picture][j]-REST[picture]['J'][b],-REST[picture]['A'][part])*np.array((flip,1))
        side, wide = off('side'), off('wide')
        down = (wide-side)[1] if part!='hips' else 0.
        keys = [(-180,off('side',-1)),(-90,off('back')),(0,side),(34,side),(52,wide-np.array((0,down))),(90,off('front')),(128,off('wide',-1)-np.array((0,down))),(146,off('side',-1)),(180,off('side',-1))]
        yaw = (self.A['hips_yaw' if part=='hips' else 'chest_yaw']+180)%360-180
        here = np.array([np.interp(yaw,[k[0] for k in keys],[k[1][i] for k in keys]) for i in (0,1)])
        return self.J[bone]+rot(here+np.array((0,down*low)),self.A[part])

    def blown(self, painted, w, calm, hang, stream, lull=None, ahead=350.):
        """The angles a loose thing goes along at wind w, from those it was painted with at the wind calm. 180 is straight back, 270 straight down.
        lull: (wind, angles) of a second picture, where there was less of it. ahead: the way it is blown from behind."""
        a, s = painted, np.linspace(0,1,len(painted))
        own = a-a.mean()
        keys = [(-1.2,np.full_like(a,ahead)),(-.35,lerp(hang,ahead,.45)+(ahead-hang)*.25*s),(0.,hang+.35*own),*([lull] if lull else []),(calm,a),(calm+.32,lerp(a,stream+.55*own,.62)),(1.3,stream+.3*own)]
        for (w0,a0),(w1,a1) in zip(keys,keys[1:]):
            if w<=w1:
                break
        return a0+(a1-a0)*min(1,max(0,(w-w0)/(w1-w0)))

    def beat(self, rate):
        """The phase of a wave of the wind. In a loop it comes round with the clip."""
        frames_ = self.clip.get('frames',[0])
        if self.clip.get('loop') and not self.clip.get('pendulum'):
            whole = self.clip.get('period',max(frames_)-min(frames_)+1)
            rate = max(1,round(rate*whole/tau))*tau/whole
        return rate*(self.now-min(frames_))

    def loose(self, part, root, turned, k, hang=265., stream=185., calm=.3, wave=(3.,9.), stiff=.34, drag=.70, links=8, line=None, flip=1, whole=0., lull=None, ahead=350., slot=None):
        """Hang a part on a chain from root. turned: how far what it hangs on has turned, which its root follows and its end does not. k: a number of its own, so that no two swing as one.
        line: a line of its own to hang it along at calm, in place of the painted one. flip -1: turned over, for a man who looks the other way.
        whole: for a thing that bends as one and never curls: at most so many degrees, as far as the end of its chain has swung. lull: (wind, line) as a second picture has it, in less wind.
        slot: its place in ORDER, if that is not its name."""
        before = self.line_of(part)
        rest = dense(before if line is None else line,links+1)
        step = np.diff(rest,axis=0)
        along = lambda d: np.degrees(np.unwrap(np.arctan2(d[:,1],d[:,0])))%360
        less = (lull[0],along(np.diff(dense(lull[1],links+1),axis=0))) if lull else None
        painted, long, s = np.degrees(np.arctan2(step[:,1],step[:,0]))%360, np.hypot(*step.T), np.linspace(0,1,links)
        way = self.blown(painted,self.wind,calm,hang,stream,less,ahead)+turned*(1-s)*.8
        way = way+(wave[0]+wave[1]*max(0,abs(self.wind)-.3))*s*np.sin(self.beat(.21)+1.9*k-3.6*s)
        if flip<0:
            way = 180-way
        path = [np.asarray(root,float)]
        for a,l in zip(way,long):
            path.append(path[-1]+l*np.array((cos(radians(a)),sin(radians(a)))))
        swung = self.hang(part,path,stiff,drag)
        if whole:
            turned_by = whole*np.tanh(turn(ang(path[-1]-path[0]),ang(np.asarray(swung[-1])-path[0]))/whole)
            steps, swung = np.diff(np.array(path),axis=0), [path[0]]
            for i,d in enumerate(steps):
                swung.append(swung[-1]+rot(d,turned_by*min(1,(i+1)/links*1.6)))
        else:
            # However hard the chain is pulled, a ribbon is as long as it is painted, and it never turns so sharply that it knots.
            links_ = np.diff(np.array([np.asarray(p,float) for p in swung]),axis=0)
            slack = np.hypot(*links_.T)<.15*long
            links_[slack] = np.diff(np.array(path),axis=0)[slack]
            way, swung = ang(links_[0]), [path[0]]
            for d,l in zip(links_,long):
                way += max(-48.,min(48.,turn(way,ang(d))))
                swung.append(swung[-1]+l*np.array((cos(radians(way)),sin(radians(way)))))
        # What would go into the deck lies on it, all of it one way: as its end would have gone, or it folds over itself.
        lying = None
        for i in range(1,len(swung)):
            d = np.asarray(swung[i])-swung[i-1]
            if swung[i-1][1]+d[1]<2.:
                down = max(-long[i-1],min(0,2.-swung[i-1][1]))
                if lying is None:
                    lying = 1 if self.more('lies '+part,float(swung[-1][0]-swung[i-1][0]),0.,1.5) else -1
                lies = np.array((lying*(long[i-1]**2-down*down)**.5,down))
                for j in range(i,len(swung)):
                    swung[j] = swung[j]+lies-d
        path = swung
        self.lay(slot or part,part,Along(before,path,flip=flip))

    def hold(self):
        """The sword in his right hand, and his left one on its grip where the clip has it there. Both arms are bent to where the hands are."""
        P, T, f = self.P, self.T, self.fields
        self.sword = self.sword_at(T['Righthand'])
        if not self.sword:
            return
        on, lift = np.array(self.sword['on']), np.array((0,self.sword['lift']))
        T['Righthand'] = T['Righthand']+lift
        T['grip'] = T['Righthand']+on*f['slide']
        level = self.more('level',float(np.hypot(*on)),.3,.06)            # else it points at us, or away
        hands = [('Right',T['Righthand'])]
        if f['hands']=='both':
            there = T['Righthand']+on*f['hold']
            reach = np.hypot(*(there-T['Leftshoulder']))/(np.hypot(*(P['Leftelbow']-P['Leftshoulder']))+np.hypot(*(P['Leftwrist']-P['Leftelbow'])))
            if not self.more('too far',float(reach),1.34,.03):
                hands.append(('Left',there))
        self.gripping, self.grips = {s for s,_ in hands}, {}
        for s,there in hands:
            T[s+'hand'] = there
            upper, lower = (np.hypot(*(K[s+b]-K[s+a])) for K,a,b in ((P if s=='Left' else T,'shoulder','elbow'),(P if s=='Left' else T,'elbow','wrist')))
            painted, fore = ang(P[s+'wrist']-P[s+'elbow']), ang(T[s+'wrist']-T[s+'elbow'])
            way = None
            if level:
                # The hand as it is painted on this grip, turned over, or with its other end to the guard: the one whose wrist has least to bend. It rather stays as the sword lies in it.
                lies = 1 if on[0]*self.sword['up'][1]-on[1]*self.sword['up'][0]>=0 else -1
                ways = {f'{flip}|{back}':abs(Gripped.off(GRIP,ang(on)+back,flip,painted,fore))-45*(flip==lies and not back)+25*(back>0) for flip in (1,-1) for back in (0,180)}
                best = min(ways,key=ways.get)
                way = self.keep('grip '+s,best,{w for w in ways if ways[w]<ways[best]+30})
            side = T[s+'elbow']
            for _ in range(3):          # where the wrist is says how the forearm goes, and that where the wrist is
                if level:
                    flip, back = (int(v) for v in way.split('|'))
                    self.grips[s] = Gripped(P[s+'hand'],there,GRIP,ang(on)+back,flip,P[s+'wrist'],painted,fore)
                    T[s+'wrist'] = self.grips[s](P[s+'wrist'][None])[0][:2]
                else:
                    T[s+'wrist'] = there-rot(P[s+'hand']-P[s+'wrist'],turn(painted,fore))
                grow = max(1,np.hypot(*(T[s+'wrist']-T[s+'shoulder']))/(upper+lower)*1.001)
                T[s+'elbow'] = two(T[s+'shoulder'],T[s+'wrist'],upper*grow,lower*grow,side)
                fore = ang(T[s+'wrist']-T[s+'elbow'])
