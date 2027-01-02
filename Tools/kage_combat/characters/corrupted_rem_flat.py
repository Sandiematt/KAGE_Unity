"""How a drawing of Corrupted Rem is put together: traced parts on a flat skeleton. Plain Python and numpy, so that corrupted_rem_view.py can show a pose in a second without Blender.

Every part (corrupted_rem_<sheet>.json and .png, made by corrupted_rem_trace.py) is cut by a polygon out of one of the owner's pictures and read down to a few flat tones with hard edges. A part
knows its own place in that picture, in mm: how far ahead of his hips and how high over the deck. So at rest, in the stance of the picture, each lies exactly where it was painted.

  joints     JOINTS says where the joints are in a picture, REST where the rig has them in the same stance. A joint of the drawing (T) is the rig's joint of this moment, moved by what was
             between the two, turned with the bone it hangs on. The renderer's own joints (J) and the lean of hips, chest, head and feet (A) are all that is read of the 3D pose
  along      a part is carried from the line it was painted along to another one: a limb round its joint, the trunk from belt to neck, cloth on its cord. It keeps its breadth
  fixed      a part that keeps its shape: turned about a joint
  loose      a part on a chain: along its painted line at the wind it was painted in (calm), down without any, out behind him in a storm

f is ahead of him and u is up, mm. What covers what is its place in ORDER (corrupted_rem_parts.py): the camera looks along +X, and a part is laid as deep as its place says.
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
    side=dict(belt=(238,440),neck=(246,238),skull=(250,213),Rightshoulder=(222,275),Rightelbow=(258,387),Rightwrist=(293,498),Righthand=(293,528),Leftshoulder=(300,285),Leftelbow=(312,402),
              Leftwrist=(327,502),Lefthand=(321,552),Righthip=(215,537),Rightknee=(181,735),Rightankle=(150,890),Lefthip=(256,532),Leftknee=(272,730),Leftankle=(277,886)),
    wide=dict(belt=(1186,536),neck=(1192,346),skull=(1198.75,320),Rightshoulder=(1140,385),Rightelbow=(1022,478),Rightwrist=(1112,497),Righthand=(1142,497),Leftshoulder=(1268,392),Leftelbow=(1385,410),
              Leftwrist=(1462,388),Lefthand=(1480,372),Righthip=(1140,628),Rightknee=(1010,765),Rightankle=(893,892),Lefthip=(1215,628),Leftknee=(1400,700),Leftankle=(1405,884)))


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
    """A smooth line through points, n of it at even steps."""
    p = np.array(points,float)
    if len(p)>2:
        q = [p[:1]]
        t = np.linspace(0,1,13)[1:,None]
        for i in range(len(p)-1):
            a, b, c, d = p[max(0,i-1)], p[i], p[i+1], p[min(len(p)-1,i+2)]
            q.append(.5*((2*b)+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t**3))
        p = np.concatenate(q)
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


class Along:
    """Carries places from one line to another: as far along it and as far beside it."""
    def __init__(self, before, after, n=160):
        self.a, self.b = dense(before,n), dense(after,n)
        self.fa, self.fb = frames(self.a), frames(self.b)

    def spot(self, p):
        """Where places lie on the painted line: which step of it, how far beside, and how far before or beyond."""
        k = np.empty(len(p),int)
        for i in range(0,len(p),20000):
            k[i:i+20000] = ((p[i:i+20000,None]-self.a[None])**2).sum(-1).argmin(1)
        off = p-self.a[k]
        return k, (off*self.fa[1][k]).sum(1), (off*self.fa[0][k]).sum(1)

    def __call__(self, p, spot=None):
        k, across, over = spot or self.spot(p)
        return self.b[k]+self.fb[1][k]*across[:,None]+self.fb[0][k]*over[:,None]


class Fixed:
    """Carries places as they are: p0 to p1, turned. flip: he looks the other way."""
    def __init__(self, p0, p1, turned=0., flip=1, grow=1.):
        self.p0, self.p1, self.turned, self.flip, self.grow = np.asarray(p0,float), np.asarray(p1,float), turned, flip, grow

    def spot(self, p):
        return None

    def __call__(self, p, spot=None):
        return rot((p-self.p0)*self.grow,self.turned)*np.array((self.flip,1))+self.p1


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

    def line_of(self, part):
        return np.array(self.parts_of[part]['line'])+self.parts_of[part]['at']

    def skeleton(self, picture):
        """The joints of a picture (P), and where this pose has them (T). <bone>_turn: how far each has turned since the picture."""
        J, A, P = self.J, self.A, JOINTS[picture]
        rj, ra = REST[picture]['J'], REST[picture]['A']
        hips, chest, head = (turn(ra[k],A[k]) for k in ('hips','chest','head'))
        T = dict(hips=J['Hips'],hips_turn=hips,chest_turn=chest,head_turn=head)
        T['belt'] = J['Hips']+rot(P['belt']-rj['Hips'],hips)
        T['neck'] = J['Neck']+rot(P['neck']-rj['Neck'],chest)
        T['skull'] = J['Head']+rot(P['skull']-rj['Head'],head)
        for s in SIDES:
            T[s+'shoulder'] = J[s+'Arm']+rot(P[s+'shoulder']-rj[s+'Arm'],chest)
            for a,b,c,d in (('shoulder','elbow','Arm','ForeArm'),('elbow','wrist','ForeArm','Hand')):
                before, after = rj[s+d]-rj[s+c], J[s+d]-J[s+c]
                # What points at us is drawn shorter, but never as a stump.
                short = min(1.12,max(.42,np.hypot(*after)/np.hypot(*before)))
                T[s+c+'_turn'] = turn(ang(before),ang(after))
                T[s+b] = T[s+a]+rot(P[s+b]-P[s+a],T[s+c+'_turn'])*short
            T[s+'hand'] = T[s+'wrist']+rot(P[s+'hand']-P[s+'wrist'],T[s+'ForeArm_turn'])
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

    def trunk_lines(self, P, T):
        """The line of his trunk from the belt to the neck, painted and now: it leaves the belt as his hips lean and comes to the neck as his chest does."""
        b0, n0, b1, n1 = P['belt'], P['neck'], T['belt'], T['neck']
        v = n0-b0
        t0, t1 = rot(v,T['hips_turn']), rot(v,T['chest_turn'])
        at = lambda s: b1*(1+2*s)*(1-s)**2+t0*s*(1-s)**2+n1*s*s*(3-2*s)+t1*s*s*(s-1)
        steps = (0,.25,.5,.75,1)
        return [b0-v*.25]+[lerp(b0,n0,s) for s in steps]+[n0+v*.3], [b1-t0*.25]+[at(s) for s in steps]+[n1+t1*.3]

    def blown(self, painted, w, calm, hang, stream):
        """The angles a loose thing goes along at wind w, from those it was painted with at the wind calm. 180 is straight back, 270 straight down."""
        a, s = painted, np.linspace(0,1,len(painted))
        own = a-a.mean()
        keys = [(-1.2,np.full_like(a,350.)),(-.35,300+20*s),(0.,hang+.35*own),(calm,a),(calm+.32,lerp(a,stream+.55*own,.62)),(1.3,stream+.3*own)]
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

    def loose(self, part, root, turned, k, hang=265., stream=185., calm=.3, wave=(3.,9.), stiff=.34, drag=.70, links=8, line=None):
        """Hang a part on a chain from root. turned: how far what it hangs on has turned, which its root follows and its end does not. k: a number of its own, so that no two swing as one.
        line: a line of its own to hang it along at calm, in place of the painted one."""
        before = self.line_of(part)
        rest = dense(before if line is None else line,links+1)
        step = np.diff(rest,axis=0)
        painted, long, s = np.degrees(np.arctan2(step[:,1],step[:,0]))%360, np.hypot(*step.T), np.linspace(0,1,links)
        way = self.blown(painted,self.wind,calm,hang,stream)+turned*(1-s)*.8
        way = way+(wave[0]+wave[1]*max(0,abs(self.wind)-.3))*s*np.sin(self.beat(.21)+1.9*k-3.6*s)
        path = [np.asarray(root,float)]
        for a,l in zip(way,long):
            path.append(path[-1]+l*np.array((cos(radians(a)),sin(radians(a)))))
        path = self.hang(part,path,stiff,drag)
        self.lay(part,part,Along(before,path))

    def hold(self):
        """The sword in his right hand, and his left one on its grip where the clip has it there. Both arms are bent to where the hands are."""
        P, T, f = self.P, self.T, self.fields
        self.sword = self.sword_at(T['Righthand'])
        if not self.sword:
            return
        on, lift = np.array(self.sword['on']), np.array((0,self.sword['lift']))
        T['Righthand'] = T['Righthand']+lift
        T['grip'] = T['Righthand']+on*f['slide']
        level = np.hypot(*on)>.3            # else it points at us, or away
        hands = [('Right',T['Righthand'])]
        if f['hands']=='both':
            there = T['Righthand']+on*f['hold']
            if np.hypot(*(there-T['Leftshoulder']))<1.25*(np.hypot(*(P['Leftelbow']-P['Leftshoulder']))+np.hypot(*(P['Leftwrist']-P['Leftelbow']))):
                hands.append(('Left',there))
        self.gripping = {s for s,_ in hands}
        for s,there in hands:
            T[s+'hand'] = there
            if level:
                T[s+'hand_turn'] = turn(GRIP,ang(on))
            # The wrist gives half of what the hand is turned against the arm.
            T[s+'wrist'] = there-rot(P[s+'hand']-P[s+'wrist'],T[s+'ForeArm_turn']+.5*turn(T[s+'ForeArm_turn'],T[s+'hand_turn']))
            upper, lower = (np.hypot(*(K[s+b]-K[s+a])) for K,a,b in ((P if s=='Left' else T,'shoulder','elbow'),(P if s=='Left' else T,'elbow','wrist')))
            grow = max(1,np.hypot(*(T[s+'wrist']-T[s+'shoulder']))/(upper+lower)*1.001)
            T[s+'elbow'] = two(T[s+'shoulder'],T[s+'wrist'],upper*grow,lower*grow,T[s+'elbow'])
