"""Takashi's Susanoo (phase II): the models of its pieces, their pivots and its materials. Needs Blender for build(); everything above it is plain numbers.

Every place in this file is a pixel of the owner's picture susanoo.png (1536 x 1024, y down), so a plate can be laid over the plate it was traced from. MM says how many
millimetres of Takashi's model one of them is. The Susanoo faces right; what is called near is his right arm, far is his left.

A piece is drawn from the back to the front: whatever is added later lies over what is there.
  plate()    armour between an upper and a lower edge, rounded from side to side. Its dark line, its fill (light, and the glow of the gold beside it), ribs, then its gold borders
  blob()     a rounded plate of any closed outline: fingers, the chin-guard, an orb
  ribbon()   a flame along a path with its widths, laid out of five tones that wind round one another
  knot(), waves(), strip()   lacing, wave crests, a line of one paint

The fill of a piece is translucent, its gold is not. build() gives every material two faces: its colour, and how opaque it is. takashi_susanoo_proof.py renders both.
"""
from math import cos, hypot, pi, radians, sin
import numpy as np

TAKASHI = 93.5                      # mm, hat and all
TIMES = 2.7                         # the Susanoo against him, from its flames to the tip of its hat
TOP, LOW = 7, 1014                  # the highest and the lowest pixel of it in the picture
MM = TAKASHI*TIMES/(LOW-TOP)        # mm to a pixel of the picture: .2507
DECK = (868,992)                    # where the middle of his hips stands on the deck

PAINT = dict(rim=(206,98,10), ink=(70,26,5), rust=(140,56,6), night=(40,12,2), deep=(58,18,2), lacquer=(84,28,4), amber=(114,40,5), bronze=(142,54,8), ember=(226,116,14), orange=(247,155,18), gold=(255,216,74), hot=(255,245,184),
             rib=(150,62,12), ribline=(204,98,18), red=(206,40,24), redline=(84,10,6), redlit=(255,128,96), cream=(255,244,216), creamshade=(246,208,152), creamdeep=(244,198,132),
             void=(64,21,2), white=(255,254,240), face=(26,9,4), faceglow=(92,38,8), flame=(247,146,14), flamelit=(255,186,38), flamedeep=(212,98,8), flamepale=(255,232,120))
FILL = .94                          # how opaque the lacquer of every piece is, but for the breast: that has its own alpha in the game
INK = 2.3                           # width of the dark line round a plate, pixels of the picture

# The bones, each at its pivot, and how far its pieces are turned from the picture, degrees clockwise. The near arm is swung back, to carry the wave blade clear of Takashi.
BONES = {
    'ChestCore':  (None,(880,420),0), 'Neck': ('ChestCore',(850,268),0), 'Hair': ('Neck',(868,128),0), 'Skirt': ('ChestCore',(868,985),0),
    'PauldronR': ('ChestCore',(470,290),0), 'PauldronL': ('ChestCore',(1090,350),0),
    'ShoulderR': ('ChestCore',(430,345),26), 'ElbowR': ('ShoulderR',(325,568),10), 'WristR': ('ElbowR',(348,712),0), 'WeaponGrip': ('WristR',(412,735),0),
    'ShoulderL': ('ChestCore',(1060,400),0), 'ElbowL': ('ShoulderL',(1122,622),0), 'WristL': ('ElbowL',(1226,738),0)}


# ---- curves --------------------------------------------------------------------------------------------------------
def points(text):
    return np.array([[float(v) for v in p.split(',')] for p in text.split()]) if isinstance(text,str) else np.asarray(text,float)


def curve(text, step=3., closed=False, n=None):
    """A smooth line through the points (any number of columns), evenly spaced, n of them or one every step pixels."""
    p = points(text)
    if len(p)==2 and not closed:
        q = np.linspace(p[0],p[1],24)
    else:
        q = np.vstack([p[-1:],p,p[:2]]) if closed else np.vstack([2*p[0]-p[1],p,2*p[-1]-p[-2]])
        out = []
        for a,b,c,d in zip(q,q[1:],q[2:],q[3:]):
            t = np.linspace(0,1,24,endpoint=False)[:,None]
            knots = [max(1e-3,hypot(*(v-u)[:2])**.5) for u,v in ((a,b),(b,c),(c,d))]
            m1 = (c-b)+knots[1]*((b-a)/knots[0]-(c-a)/(knots[0]+knots[1]))
            m2 = (c-b)+knots[1]*((d-c)/knots[2]-(d-b)/(knots[1]+knots[2]))
            out.append((2*t**3-3*t*t+1)*b+(t**3-2*t*t+t)*m1+(3*t*t-2*t**3)*c+(t**3-t*t)*m2)
        q = np.vstack(out+([] if closed else [p[-1:]]))
    if closed:
        q = np.vstack([q,q[:1]])
    way = np.concatenate([[0],np.cumsum(np.hypot(*np.diff(q[:,:2],axis=0).T))])
    n = n or max(4,int(way[-1]/step)+1)
    at = np.linspace(0,way[-1],n)
    return np.stack([np.interp(at,way,q[:,k]) for k in range(q.shape[1])],1)


def sides(path, closed=False):
    """The unit vectors to the right of a path as it is walked (y down: into a shape that is walked clockwise), long enough at a corner to keep the width."""
    step = np.diff(np.vstack([path[-2:-1],path,path[1:2]]) if closed else np.vstack([path[:1],path,path[-1:]]),axis=0)
    size = np.hypot(*step.T)[:,None]
    step = step/np.maximum(size,1e-6)
    a, b = step[:-1].copy(), step[1:].copy()
    a[size[:-1,0]<1e-6], b[size[1:,0]<1e-6] = b[size[:-1,0]<1e-6], a[size[1:,0]<1e-6]
    n = a+b
    n = np.stack([-n[:,1],n[:,0]],1)/np.maximum(.35,np.hypot(*n.T))[:,None]
    long = 1/np.maximum(.45,(n*np.stack([-a[:,1],a[:,0]],1)).sum(1))
    return n*long[:,None]


def inset(path, w, closed=False):
    """A path moved to its right by w (one number, or one a point), with no fold at the corners: what lies within reach of a corner goes to the point of its mitre."""
    w = np.broadcast_to(np.asarray(w,float),len(path))
    out = path+sides(path,closed)*w[:,None]
    step = np.diff(path,axis=0)
    way = np.concatenate([[0],np.cumsum(np.hypot(*step.T))])
    step = step/np.maximum(1e-6,np.hypot(*step.T))[:,None]
    turns = [(i,step[i-1],step[i%len(step)]) for i in range(1,len(path)-1)]+([(0,step[-1],step[0])] if closed else [])
    for i,a,b in turns:
        side, along = a[0]*b[1]-a[1]*b[0], np.clip((a*b).sum(),-.5,1)
        if along>.8 or side*w[i]<=0:
            continue
        reach = abs(w[i])*np.sqrt((1-along)/(1+along+1e-6))
        m = path[i]+(np.array([-a[1],a[0]])+np.array([-b[1],b[0]]))/(1+along)*w[i]
        gone = np.abs(way-way[i])
        if closed:
            gone = np.minimum(gone,way[-1]-gone)
        out[gone<=reach] = m
    return out


def near(p, line):
    """How far every point is from a line of points."""
    return np.sqrt(((p[:,None]-line[None])**2).sum(2).min(1))


# ---- a piece -------------------------------------------------------------------------------------------------------
class Piece:
    def __init__(self):
        self.depth, self.parts = 0., {k:([],[],[]) for k in ('fill','band','flatfill','flatline')}

    def add(self, kind, p, faces, values, lift=0.):
        """values: four numbers a point. fill: light, glow, 0, opacity. band: across, lit, 0, opacity. flat: red, green, blue, opacity."""
        v, f, a = self.parts[kind]
        start = sum(len(x) for x in v)
        self.depth += .03
        v.append(np.column_stack([p,np.full(len(p),self.depth)+lift]))
        f.extend([tuple(start+i for i in face) for face in faces])
        a.append(np.broadcast_to(values,(len(p),4)))

    @staticmethod
    def grid(rows, columns):
        return [(i*columns+j,i*columns+j+1,(i+1)*columns+j+1,(i+1)*columns+j) for i in range(rows-1) for j in range(columns-1)]

    def sheet(self, kind, lines, values):
        """Lines of as many points each, joined one to the next. values: one for all, or one a line."""
        lines = np.asarray(lines)
        m, n = lines.shape[:2]
        if np.ndim(values)==2:
            values = np.repeat(np.asarray(values,float),n,0)
        self.add(kind,lines.reshape(-1,2),self.grid(m,n),values)

    def strip(self, path, left, right, paint, opaque=1., line=True, closed=False):
        """A line of one paint along a path, from left to right of it. Widths are numbers, or one a point."""
        edge = lambda w: inset(path,w,closed)
        self.sheet('flatline' if line else 'flatfill',[edge(left),edge(right)],(*[c/255 for c in PAINT[paint]],opaque))

    def band(self, path, w, closed=False, seed=0, lit=.0):
        """A gold border inside a path: white-hot without, molten within, with facets of light along it. w tapers where it is a list."""
        t = np.linspace(0,1,9)
        w = np.interp(np.linspace(0,1,len(path)),np.linspace(0,1,len(w)),w) if np.ndim(w) else np.full(len(path),float(w))
        way = np.concatenate([[0],np.cumsum(np.hypot(*np.diff(path,axis=0).T))])
        if not closed:
            w = w*(.30+.70*np.sqrt(np.clip(np.minimum(way,way[-1]-way)/(w*.8),0,1)))
        lines, values = [], []
        for k in t:
            lines.append(inset(path,w*k,closed))
            s = way+k*w*1.1+seed*37
            facet = np.sin(s*.043+1.3*np.sin(s*.017+seed))+.55*np.sin(s*.11+seed*2)
            values.append(np.stack([np.full(len(s),k),np.clip((facet-.72)*6,0,1)*.6+lit,0*s,0*s+1],1))
        lines, values = np.array(lines), np.array(values)
        self.add('band',lines.reshape(-1,2),self.grid(len(t),len(path)),values.reshape(-1,4))

    def hoop(self, path, w, seed=0, lit=0.):
        """A band that stands on its own, over an edge or round a limb: with its dark line on both sides."""
        path = curve(path)
        wide = np.interp(np.linspace(0,1,len(path)),np.linspace(0,1,len(w)),w) if np.ndim(w) else np.full(len(path),float(w))
        end = np.arange(len(path))*3.
        wide = wide*(.30+.70*np.sqrt(np.clip(np.minimum(end,end[::-1])/(wide*.8),0,1)))
        self.strip(path,-INK,wide+1.6,'ink')
        self.strip(path,-1,wide+.6,'rim')
        self.band(path,w,False,seed,lit)

    def outline(self, path, ink=INK, paint='ink', closed=True):
        self.strip(path,-ink,1.5,paint,closed=closed)
        if paint=='ink':
            self.strip(path,-ink*.42,1.5,'rim',closed=closed)

    def plate(self, top, low, gold='', w=11., left=None, right=None, ribs=(), deco=None, light=0., under=.55, fall=9., curve_=.5, ink=INK, glow=1., opaque=FILL, seed=None, lit=0., rib=3.6, span=(0,1)):
        """gold: which sides have a border, out of T R B L, walked in that order round the plate ('BL' is one border round a corner, 'LT' too). under: how dark it is below its upper edge, where the
        plate above lies over it, and how far down that goes (fall). deco: what is drawn on the lacquer before the gold."""
        seed = self.depth if seed is None else seed
        T, B = curve(top), curve(low)
        nu = max(len(T),len(B),14)
        T, B = curve(top,n=nu), curve(low,n=nu)
        high = max(np.hypot(*(B[0]-T[0])),np.hypot(*(B[-1]-T[-1])),np.hypot(*(B[nu//2]-T[nu//2])))
        nv = max(6,int(high/3.5))
        L = curve(left,n=nv) if left is not None else np.linspace(T[0],B[0],nv)
        R = curve(right,n=nv) if right is not None else np.linspace(T[-1],B[-1],nv)
        L, R = L+np.linspace(T[0]-L[0],B[0]-L[-1],nv), R+np.linspace(T[-1]-R[0],B[-1]-R[-1],nv)
        u, v = np.linspace(0,1,nu)[None,:,None], np.linspace(0,1,nv)[:,None,None]
        whole = (1-v)*T[None]+v*B[None]+(1-u)*L[:,None]+u*R[:,None]-((1-u)*(1-v)*T[0]+u*(1-v)*T[-1]+(1-u)*v*B[0]+u*v*B[-1])
        self.outline(np.vstack([T,R[1:],B[::-1][1:],L[::-1][1:]]),ink)
        p = whole.reshape(-1,2)
        runs = dict(T=T,R=R,B=B[::-1],L=L[::-1])
        paths = []
        for k,name in enumerate(gold):
            follows = k and gold[k-1]+name in 'TRBLT'
            paths = paths[:-1]+[np.vstack([paths[-1],runs[name][1:]])] if follows else paths+[runs[name]]
        if len(gold)==4:
            paths = [np.vstack([T,R[1:],B[::-1][1:],L[::-1][1:]])]
        shine = np.zeros(len(p))
        for path in paths:
            shine = np.maximum(shine,np.exp(-np.maximum(0,near(p,path)-np.mean(w)*.8)/10.))
        across, down = np.repeat(np.linspace(-1,1,nu)[None],nv,0).ravel(), np.repeat(np.linspace(0,1,nv)[:,None],nu,1).ravel()
        edge = np.minimum(np.hypot(*(whole-L[:,None]).transpose(2,0,1)),np.hypot(*(whole-R[:,None]).transpose(2,0,1))).ravel()
        shine = np.maximum(shine*glow,.55*np.exp(-edge/7.))
        value = .18+light-curve_*(.45*across+.55*across**2)+.30*(.5-down)
        if 'T' not in gold:
            value = value-under*np.exp(-down*high/fall)
        self.add('fill',p,self.grid(nv,nu),np.stack([value,shine,0*value,0*value+opaque],1))
        for a in ribs:
            i = a*(nu-1)
            j = int(min(nu-2,i))
            path = whole[:,j]*(1-i+j)+whole[:,j+1]*(i-j)
            path = path[int(span[0]*(nv-1)):int(span[1]*(nv-1))+1]
            self.strip(path,-rib,rib,'rib',opaque,False)
            self.strip(path,rib-.9,rib,'ribline',opaque,False)
            self.strip(path,-rib,-rib+.7,'ribline',opaque,False)
        if deco:
            deco(self,(T,R,B,L))
        for path in paths:
            self.band(path,w,len(gold)==4,seed,lit)
        return whole

    def blob(self, outline, w=7., light=0., closed=None, smooth=True, opaque=FILL, glow=1., ink=INK, seed=None, corner=False):
        """A rounded plate of any outline that can be seen whole from its middle, walked clockwise."""
        path = curve(outline,2.5,True) if smooth else np.vstack([curve(np.array(pair),3.)[:-1] for pair in zip(points(outline),np.roll(points(outline),-1,0))]+[points(outline)[:1]])
        if self.turned(path):
            path = path[::-1]
        mid = path[:-1].mean(0)
        self.outline(path,ink)
        t = np.linspace(1,0,12)
        rings = mid+(path-mid)[None]*t[:,None,None]
        p = rings.reshape(-1,2)
        size = np.ptp(path,0)/2
        d = (p-mid)/size
        shine = glow*np.exp(-np.maximum(0,near(p,path)-w*.8)/8.) if w else np.zeros(len(p))
        value = .16+light-.28*d[:,0]-.42*d[:,1]-.25*(d**2).sum(1)
        self.add('fill',p,self.grid(len(t),len(path)),np.stack([value,shine,0*value,0*value+opaque],1))
        if w:
            self.band(path,w,True,self.depth if seed is None else seed)
        return path

    @staticmethod
    def turned(path):
        x, y = path.T
        return (x[:-1]*y[1:]-x[1:]*y[:-1]).sum()<0

    def shape(self, outline, paint, opaque=1., line=True, smooth=True, ink=0., inkpaint='ink'):
        """One flat paint inside an outline."""
        path = curve(outline,2.5,True) if smooth else np.vstack([points(outline),points(outline)[:1]])
        if self.turned(path):
            path = path[::-1]
        if ink:
            self.outline(path,ink,inkpaint)
        mid = path[:-1].mean(0)
        self.sheet('flatline' if line else 'flatfill',[path,np.repeat(mid[None],len(path),0)],(*[c/255 for c in PAINT[paint]],opaque))

    def between(self, a, b, paint, opaque=1., line=True, ink=0., inkpaint='ink'):
        """One flat paint between two lines that meet at their ends: a lock of hair, a horn."""
        n = max(len(curve(a)),len(curve(b)))
        a, b = curve(a,n=n), curve(b,n=n)
        if ink:
            path = np.vstack([a,b[::-1][1:]])
            path = np.vstack([path,path[:1]])
            self.outline(path if not self.turned(path) else path[::-1],ink,inkpaint)
        self.sheet('flatline' if line else 'flatfill',[a,b],(*[c/255 for c in PAINT[paint]],opaque))
        return a, b

    def lock(self, a, b, ink=1.5, fade=.55, root=(178,98,34)):
        """A lock of white hair, its tip first: it goes over into the amber of the head toward its root."""
        a, b = self.between(a,b,'cream',ink=ink,inkpaint='rust')
        n, c = len(a), np.linspace(0,1,9)
        s = np.linspace(0,1,n)[None]
        # bright along its upper edge, a fold of shade below
        shade = np.clip((c[:,None]-.52-.10*np.sin(s*9))*9,0,1)*np.clip(s*6,0,1)*.42+np.clip((s-fade)/(1-fade+.05),0,1)**1.2
        tip, mid, end = (np.array(v,float)/255 for v in (PAINT['cream'],PAINT['creamdeep'],root))
        k = np.clip(shade,0,1)[...,None]
        colour = np.where(k<.5,tip+(mid-tip)*k*2,mid+(end-mid)*(k*2-1))
        lines = a[None]*(1-c[:,None,None])+b[None]*c[:,None,None]
        self.add('flatline',lines.reshape(-1,2),self.grid(9,n),np.column_stack([colour.reshape(-1,3),np.ones(9*n)]))
        for j,v in ((.34,.6),(.70,.5)):
            line = a[int(.15*n):int(.97*n)]*(1-j)+b[int(.15*n):int(.97*n)]*j
            self.strip(line,-v,v,'creamdeep')

    def ribbon(self, path, turn=1, deep=False, opaque=.94, ink=2., seed=0., swirl=1.):
        """A flame: x, y and width of every place on it. turn: which side is bright, 1 the right hand of the walk."""
        q = curve(path,2.5)
        p, w = q[:,:2], np.maximum(.3,q[:,2])
        way = np.arange(len(p))*2.5
        w = np.maximum(.3,w*np.sqrt(np.clip(np.minimum(way,way[-1]-way)/14,0,1)))
        n = sides(p)
        t = np.linspace(0,1,len(p))
        def layer(a, b, paint):
            self.sheet('flatline',[p+n*(w*a*.5)[:,None],p+n*(w*b*.5)[:,None]],(*[c/255 for c in PAINT[paint]],opaque))
        one = np.ones(len(p))
        edge = (w+2*ink*np.clip(np.minimum(way,way[-1]-way)/9,.1,1))/w
        layer(-edge,edge,'rust')
        # a ribbon that turns over again and again: where it folds there is a line of light, bright silk on one side of it and silk in shade on the other
        ramp = np.array([PAINT[c] for c in (('rust','flamedeep','flame','flamelit') if deep else ('flamedeep','flame','flamelit','flamepale'))],float)/255
        across = np.linspace(-1,1,57)
        c = across[:,None]*turn
        bends = max(1.1,len(p)*2.5/150)*swirl
        fold = lambda rate, phase: np.clip(1.12*np.cos(t*pi*bends*rate+phase),-1,1)
        over, under = fold(1,seed), fold(.63,seed*1.7+2.3)
        gap = c-over[None]
        light = .84-.32*np.clip(gap/np.maximum(.25,1-over),0,1)
        shade = .30+.26*np.clip(-gap/np.maximum(.25,1+over),0,1)
        value = shade+(light-shade)*np.clip(gap*w[None]*.5/1.1+.5,0,1)
        third = fold(1.55,seed*.6+4.4)
        value = value+.13*np.clip((c-under[None])*w[None]*.5/1.1+.5,0,1)-.10*np.clip((c-third[None])*w[None]*.5/1.1+.5,0,1)
        value = np.clip(value,0,1)*3
        low = np.minimum(2,np.floor(value)).astype(int)
        part = np.clip(value-low,0,1)[...,None]
        colour = ramp[low]*(1-part)+ramp[low+1]*part
        lines = np.array([p+n*(w*k*.5)[:,None] for k in across])
        self.add('flatline',lines.reshape(-1,2),self.grid(len(across),len(p)),np.column_stack([colour.reshape(-1,3),np.full(len(across)*len(p),opaque)]))
        def streak(mid, half, paint):
            mid, half = mid*turn, half*one
            layer(np.clip(mid-half,-1,1),np.clip(mid+half,-1,1),paint)
        line = np.minimum(.5,1.9/w)
        streak(1-line,line,'gold' if deep else 'flamepale')
        streak(-1+line*.8,line*.8,'orange' if deep else 'flamepale')
        fade = np.minimum(1,w/16)*np.clip((1-np.abs(over))*6,0,1)
        streak(over,np.minimum(.4,2.3/w)*fade,'gold' if deep else 'hot')
        streak(under,np.minimum(.4,1.1/w)*fade,'orange' if deep else 'flamepale')
        streak(third,np.minimum(.4,.7/w)*fade,'orange' if deep else 'gold')

    def knot(self, x, y, turn=25, size=1.):
        """A lace where it comes through the plate and goes in again."""
        c, s = cos(radians(turn)), sin(radians(turn))
        put = lambda pts: [(x+size*(a*c-b*s),y+size*(a*s+b*c)) for a,b in pts]
        loops = [[(-1.5,-10),(3.5,-9.5),(4.6,-4),(1.,3.),(-1.,9.),(-5.4,9.6),(-6.6,5.),(-3.8,-3.)],[(-.5,-9.5),(3.4,-9.),(4.6,-2.),(6.,6.),(3.6,9.4),(-.4,8.),(-.2,1.)]]
        for loop in loops[::-1]:
            self.shape(put(loop),'red',ink=1.8*size,inkpaint='redline')
        self.strip(curve(put([(.6,-7.4),(-1.,-2.),(-3.6,6.)]),1.5),-1.*size,1.*size,'redlit')
        self.strip(curve(put([(3.4,-1.),(4.,5.)]),1.5),-.7*size,.7*size,'redlit')

    def waves(self, rows, r, turn=0., squash=1., lean=0., opaque=FILL, room=None, soft=False):
        """Crests of waves, the farthest first: two rings each, over a dark ground that hides the ones behind. rows: their middles. soft: they are
        of the lacquer and go faint with it, where they would lie over Takashi."""
        c, s = cos(radians(turn)), sin(radians(turn))
        by = lambda line: line[np.argsort(line[:,0])].T
        for x,y in rows:
            def arc(k):
                a = np.linspace(pi,2*pi,30)
                px, py = r*k*np.cos(a)*squash, r*k*np.sin(a)
                px = px+lean*py
                q = np.stack([x+px*c-py*s,y+px*s+py*c],1)
                if room is not None:
                    # Kept inside the plate: what would hang out of it lies flat under its gold.
                    T, R, B, L = room
                    q[:,0] = np.clip(q[:,0],np.interp(q[:,1],*by(L[:,::-1]))+2,np.interp(q[:,1],*by(R[:,::-1]))-4)
                    q[:,1] = np.minimum(q[:,1],np.interp(q[:,0],*by(B))-4)
                return q
            self.sheet('flatfill',[arc(1),arc(.02)],(*[v/255 for v in PAINT['lacquer']],opaque))
            for a,b in ((1.,.83),(.60,.44)):
                self.sheet('flatfill' if soft else 'flatline',[arc(a),arc(b)],(*[v/255 for v in PAINT['orange']],1))
                self.sheet('flatfill' if soft else 'flatline',[arc(a),arc(a-.035)],(*[v/255 for v in PAINT['gold']],1))


# ---- the pieces ----------------------------------------------------------------------------------------------------
def head():
    s = Piece()
    # the neck, its cords, and the long hair that goes back over the shoulder
    s.blob('600,196 660,165 740,150 860,150 884,190 902,236 884,262 882,308 820,318 740,300 690,262 650,236',0,-.05)
    for path in ('700,170 740,225 790,300','812,196 832,240 858,306','842,176 862,232 876,304','780,180 800,240 826,308'):
        s.strip(curve(path),-2.6,2.6,'rib',FILL,False)
        s.strip(curve(path),1.6,2.6,'ember',1)
    s.strip(curve('903,236 885,256 880,284 883,308'),-1.5,6,'orange')
    s.strip(curve('903,236 885,256 880,284 883,308'),-1.5,1.2,'gold')
    s.lock('574,197 612,178 668,154 742,132','574,197 620,186 674,170 760,160',fade=.25)
    s.lock('628,206 680,188 740,166 800,140','628,206 684,198 750,182 812,160',1.,0.)
    s.lock('648,233 676,222 706,202 740,170','648,233 690,222 722,205 762,172',1.2,.1)
    # the inside of the hat
    lower = '518,124 548,147 612,162 720,170 860,185 965,193 1020,193 1070,187 1104,173'
    s.plate('518,120 545,107 600,98 680,95 780,102 900,114 1000,130 1070,148 1104,170',lower,'',5,light=-.60,under=0,curve_=.1,ribs=(.1,.2,.3,.42,.55,.68,.8,.88,.94),rib=2.)
    whole = curve('517,122 522,115 545,107 600,98 680,95 780,102 900,114 1000,130 1070,148 1098,163 1106,171 1101,178 1070,187 1020,193 965,193 860,185 720,170 612,162 548,147 522,131',3.,True)
    s.outline(whole)
    s.band(whole,6,True,5)
    # the plate that guards the nape
    s.plate('716,182 760,178 832,186','691,217 740,227 797,257','RB',10,right='832,186 818,216 797,257',ribs=(.36,.72),under=.7)
    # the face: all shadow, edged with light
    s.shape('852,112 944,122 953,151 947,160 956,181 946,196 946,212 952,252 938,262 900,232 866,202 850,168','face',FILL,False,False,2)
    s.shape('884,128 900,160 926,184 944,182 938,164 918,150','faceglow',FILL,False)
    s.strip(curve('872,126 880,152 900,174 926,185'),-1.6,1.6,'ember')
    s.strip(curve('866,140 872,160 878,184'),-2.4,2.4,'orange')
    s.strip(curve('884,120 892,132 912,146'),-1.2,1.2,'ember')
    s.strip(curve('943,118 947,136 953,151'),-.4,2.6,'gold')
    s.strip(points('953,151 947,160'),-.3,2.2,'gold')
    s.strip(curve('947,160 951,170 957,181'),-.3,2.6,'gold')
    s.shape('896,127 921,136 948,150 940,166 922,162 908,149','ember',smooth=False)
    s.shape('901,131 922,139 944,151 938,161 925,158 912,148','orange',smooth=False)
    s.shape('903,132 922,140 943,152 937,159 926,156 914,147','gold',smooth=False)
    s.shape('914,141 927,145 941,152 936,157 927,154 918,147','white',smooth=False)
    # the chin-guard
    s.plate('856,168 872,188 905,208 944,202','864,203 905,234 941,267','B',9,left='856,168 858,186 864,203',right='946,202 940,222 953,252 941,267',light=.05,under=.3)
    s.band(np.vstack([curve('947,202 941,222 953,252'),curve('953,252 941,267')[1:]]),6.5,seed=2)
    s.strip(points('941,256 952,252'),-1,1,'gold')
    s.strip(curve('925,212 922,228 934,244'),-1.5,1.5,'ember')
    s.lock('886,178 894,192 908,195 924,186 938,179 950,183 957,195 960,206','886,178 890,196 902,205 918,203 934,193 944,192 952,198 960,206',1.8,1.)
    return s


def hair():
    """The white hair at his temple, apart, so that it can stir. Its roots are cut off where the brim lies over them: see hat()."""
    s = Piece()
    for a,b in (('677,128 700,136 740,137 784,126 830,104','677,128 704,150 742,158 794,150 842,112'),
                ('683,173 720,175 764,165 806,144 842,108','683,173 714,183 756,181 800,164 858,114'),
                ('716,185 752,184 794,168 830,144 852,110','716,185 744,190 786,182 826,158 868,114'),
                ('765,197 800,191 828,170 848,145 862,112','765,197 794,200 826,188 852,164 880,116'),
                ('819,222 836,196 848,168 862,140 870,112','819,222 840,210 860,184 876,150 890,116')):
        s.lock(a,b)
    return s


def hat():
    """The outside of the hat, its rim and its crest. Part of the head, but it lies over the hair."""
    s = Piece()
    rim = '521,117 545,108 600,98 680,94 780,99 880,110 960,122 1020,133 1070,148 1104,172'
    low = '519,127 548,117 606,108 690,106 780,110 880,119 960,129 1020,141 1068,154 1100,175'
    cone = '524,115 618,80 690,60 760,46 820,38 873,35 886,74 900,87 916,91 934,88 946,80 953,77 1002,101 1060,136 1103,168'
    s.plate(cone,rim,'',light=.02,under=0,curve_=.25,ribs=())
    s.band(curve('524,115 618,80 690,60 760,46 820,38 875,35'),4.5,seed=3)
    s.band(curve('951,76 1002,101 1060,136 1100,166'),4.5,seed=3)
    for path in ('873,36 742,62 640,97','873,36 786,66 718,96','873,36 836,64 796,105','878,60 884,90 890,114','940,84 956,108 970,126','946,80 984,110 1010,133','952,78 1010,112 1060,146'):
        q = curve(path)
        s.strip(q,-4.,4.,'ember')
        s.strip(q,1.8,4.,'gold')
        s.strip(q,-4.,-2.8,'orange')
    for path in ('873,36 690,76 590,100','873,36 800,76 756,100','873,36 858,72 842,108','965,90 985,112 992,130'):
        s.strip(curve(path),-1.2,1.2,'rib',FILL,False)
    s.hoop('521,117 545,108 600,98 680,94 780,99 880,110 960,122 1020,133 1070,148 1102,169',(4,10,12,12,12,12,12,11,9,4),1)
    # the horn
    a, b = s.between('657,8 700,37 760,70 820,91 880,105 930,116 985,127','657,8 680,44 722,78 778,106 824,120 880,118 930,123 985,128','flame',ink=INK)
    s.between(a,a*.62+b*.38,'flamelit')
    s.between(a*.45+b*.55,a*.16+b*.84,'flamelit')
    s.strip(a,-.2,3.6,'hot')
    s.strip(b,-2.6,.2,'gold')
    for k,l in ((.34,.42),(.60,.66)):
        i, j = int(k*len(a)), int(l*len(a))
        s.sheet('flatline',[a[i:j],b[i-9:j-9]],(*[c/255 for c in PAINT['flamepale']],1))
    # the ring
    ring = [(914+39.5*cos(t)*cos(.12)-44*sin(t)*sin(-.12),51+39.5*cos(t)*sin(-.12)+44*sin(t)*cos(.12)) for t in np.linspace(0,2*pi,28,endpoint=False)]
    path = curve(ring,2.5,True)
    s.strip(path,-INK,1,'ink',closed=True)
    s.strip(path,14,17.2,'ink',closed=True)
    s.band(path,15,True,4,.15)
    s.strip(path,12.6,15,'gold',closed=True)
    return s


CHEST = ['742,265 790,266 840,279 882,300 925,296 962,300 1000,325','750,300 792,299 842,311 885,322 930,310 966,318 992,334 1012,353',
         '671,381 700,364 742,345 790,334 840,338 885,348 932,350 968,350 1000,363 1022,380 1031,398','645,468 682,436 722,408 772,385 822,373 882,371 940,376 985,393 1013,418 1032,446',
         '680,502 722,457 772,427 822,408 872,397 930,397 975,416 1003,447 1015,483','761,488 800,461 850,446 890,441 930,446 965,463 985,488',
         '785,515 822,497 866,487 906,487 940,500 956,516','795,560 832,540 872,533 912,537 940,561','806,594 850,579 890,578 928,592']
TASSETS = [('609,638 650,618 700,611 750,618 790,636','545,706 600,690 662,689 733,711','768,630 752,668 733,711'),
           ('545,706 600,690 662,689 722,706','483,775 530,758 600,757 686,795','722,706 704,752 686,795'),
           ('483,775 530,758 600,757 681,792','401,877 430,863 482,858 562,871 646,906','681,792 664,850 646,906')]


def shell():
    """The outline of the whole trunk, from the neck to the flames."""
    return ('700,240 742,262 840,270 882,292 940,294 1002,320 1036,396 1038,447 1020,488 996,520 986,548 976,590 1000,636 1054,706 1110,778 1174,870 1128,900 1124,930 1092,956 1030,966 930,966 '
            '860,982 800,984 764,1004 720,984 650,980 590,962 548,940 528,906 430,895 402,876 484,772 546,704 610,636 632,574 604,548 566,516 556,420 592,304 640,232')


def torso_back():
    """What lies behind Takashi: the flames that trail from it, the inside of the armour, lit from within."""
    s = Piece()
    for path,turn,seed in (('640,178,30 560,178,34 480,170,44 425,166,36 394,180,18 367,169,1',-1,.5),):
        s.ribbon(path,turn,True,seed=seed)
    for path,turn,seed in (
            ('432,92,14 408,55,14 375,36,14 330,24,17 280,26,19 236,40,17 217,60,13 219,75,8 235,85,1',-1,1),('335,26,8 292,38,22 266,54,25 270,71,15 295,79,7 323,74,1',-1,2),
            ('592,104,34 578,76,42 542,61,20 500,62,17 472,54,20 466,42,18 481,32,13 505,24,6 525,18,1',1,0),
            ('196,192,24 154,200,38 124,200,28 113,213,15 122,230,8 145,242,1',1,2),('196,103,1 168,111,10 143,134,23 127,166,35 142,192,46 186,212,44',-1,.3),
            ('352,172,1 322,175,10 301,189,20 300,202,19 320,213,9 354,212,1',-1,1),
            ('208,244,30 250,251,28 290,249,32 322,266,44 340,300,50',-1,2.4),('186,262,36 197,302,18 214,321,9 235,331,1',1,0),
            ('652,172,10 575,176,26 508,160,44 455,133,66 400,110,66 340,104,50 285,126,50 238,162,64 205,202,68 192,250,48 206,290,34 236,318,18 270,336,4',1,1.2),
            ('160,568,24 196,570,20 219,594,1',-1,1),('187,435,1 158,451,10 137,477,19 128,512,28 138,546,37 170,577,43 214,602,27 242,622,10',-1,.5),('229,474,1 200,475,8 170,488,21 151,514,28 152,548,30',-1,2),
            
            ('490,592,1 515,580,8 546,578,17 568,596,27 592,614,29 640,618,30',-1,0),('436,606,1 470,611,8 506,613,20 536,637,33 552,668,44 575,702,52',-1,1.6),
            ('993,249,1 1020,239,8 1050,241,18 1069,261,27 1082,287,36 1086,312,30',-1,0),('1198,326,10 1214,348,24 1231,376,15 1222,396,7 1207,410,1',-1,1),
            ('1118,292,1 1146,284,8 1181,297,22 1209,330,31 1212,362,36 1190,390,36 1160,394,24',-1,.8),
            ('1005,45,1 1030,52,8 1053,72,17 1066,98,29 1058,124,32 1030,136,24',-1,.4),
            ('228,813,1 210,800,8 206,784,11 217,764,17 242,742,26 276,736,26 304,744,16 324,762,1',1,.8)):
        s.ribbon(path,turn,seed=seed)
    # the inside of the armour: dark at its rim, and a light in its middle that Takashi stands before
    path = curve(shell(),3,True)
    s.outline(path,INK)
    t = np.linspace(1,0,40)
    mid = np.array([868,690.])
    p = (mid+(path-mid)[None]*t[:,None,None]).reshape(-1,2)
    d = (p-np.array([862.,812.]))/np.array([235.,265.])
    value, shine = np.full(len(p),.2), np.zeros(len(p))
    light = np.clip(1.12-np.hypot(*d.T),0,1)
    s.add('fill',p,s.grid(len(t),len(path)),np.stack([value+light,np.maximum(light*1.25,.5*np.exp(-near(p,path)/10)),0*value+light,0*value+.93],1))
    # the fire it dissolves into, as far as it is behind him
    for path,turn,seed in (('1118,900,10 1000,930,18 930,944,20 860,938,24 800,936,26 758,916,23 720,902,19 682,908,19 665,936,17 680,966,22 722,984,22 764,998,18',1,0),
                           ('900,925,10 812,944,12 752,936,15 716,946,15 703,963,14 722,980,12',1,2),('530,876,6 538,908,10 556,934,12 592,952,18 634,962,26 690,978,20',1,1)):
        s.ribbon(path,turn,True,seed=seed)
    s.strip(path_ := curve('900,945 850,942 800,965 772,1000',2.5),-5,5,'flame')
    s.strip(path_,2,5,'gold')
    return s


def torso_front():
    """Breast, belt and tassets, and the eclipse. Rendered twice: its lacquer, and its gold."""
    s = Piece()
    deep = dict(light=-.15,under=.6)
    # the side of the trunk, behind the breastplates
    s.plate('604,300 640,330 690,330','634,576 690,560 776,580','',left='604,300 572,500 634,576',**deep)
    s.plate('600,300 640,330 676,380','575,521 610,486 648,462','B',9,left='600,300 560,420 575,521',light=-.1)
    s.plate('590,520 640,480 700,470','614,546 642,521 692,500','B',9,light=-.05)
    s.plate('612,300 655,330 690,350','621,450 650,424 676,388','B',8,left='612,300 606,390 621,450',light=-.1)
    s.plate('960,500 1000,470 1016,484','952,588 960,586 966,560','R',6,right='1016,484 980,514 972,556 952,592',**deep)
    s.hoop('690,302 670,332 649,364 626,350 602,336',6,2)
    s.hoop('650,366 633,392 614,415 602,402 592,386',6,3)
    # the long plates at the sides, under the tassets
    for top,low,right,left in (('700,800 770,795','655,855 700,866 745,882','770,795 745,882','700,800 655,855'),('724,705 786,720','690,780 730,789 766,802','786,720 766,802',None),('770,640 803,660','722,710 755,717 786,727','803,660 786,727',None)):
        s.plate(top,low,'RB',8,right=right,left=left,ribs=(.5,),light=-.1)
    for top,low,left in (('985,795 1024,778','1020,899 1046,890 1070,880','985,795 1020,899'),('955,725 990,705','988,801 1006,791 1030,780','955,725 988,801'),('928,665 956,655','957,728 972,718 992,708','928,665 957,728')):
        s.plate(top,low,'BL',8,left=left,ribs=(.6,),light=-.1)
    # the waist
    for i,w,ribs in ((7,9,(.5,)),(6,10,(.5,)),(5,10,(.5,))):
        up, low = points(CHEST[i]), points(CHEST[i+1])
        s.plate(up*[.94,1]+[52,-4],low,'RBL',w,ribs=ribs,rib=3.,under=.8)
    # the breast, its lowest plate first
    s.plate('690,470 760,425 890,395 1000,440 1010,484',CHEST[5],'B',11,left='690,470 730,464 761,488',right='1010,484 985,488',ribs=(.3,.5,.72),under=.6,rib=3)
    s.plate('640,440 740,390 885,365 1000,390 1032,446',CHEST[4],'BL',11,left='645,468 662,490 680,502',right='1032,446 1030,466 1015,483',ribs=(.2,.4,.84),rib=3)
    s.plate('690,350 760,330 885,330 1000,352 1031,398',CHEST[3],'BL',12,left='664,390 620,449 645,468',right='1031,398 1036,420 1032,446',ribs=(.3,.86),rib=3)
    s.plate(CHEST[1],CHEST[2],'BL',11,left='712,306 682,350 671,381',right='1012,353 1026,374 1031,398',ribs=(.28,.44,.86),rib=3)
    s.plate(CHEST[0],CHEST[1],'TB',8,right='1000,325 1012,353',ribs=(.3,.5),rib=3)
    # the straps over the near shoulder, and the far one
    s.plate('640,262 676,268 714,296','640,290 660,312 677,322 704,291','B',8,light=-.1)
    s.knot(658,288,40,.8)
    s.plate('648,232 682,229 718,247 742,272 750,290','646,252 690,262 712,284 724,302','TRB',9,ribs=(.5,),rib=2.5)
    s.blob('708,292 722,304 738,296 742,304 724,313 708,306',5)
    s.strip(curve('738,288 745,297 757,303'),-4.,4.,'ink')
    s.strip(curve('738,288 745,297 757,303'),-2.8,2.8,'orange')
    s.strip(curve('738,288 745,297 757,303'),-2.8,-1.2,'gold')
    s.knot(735,289,-50,1.15)
    s.plate('902,290 946,294 984,304 1010,332','918,310 960,316 990,333 1010,352','TB',7,light=-.1)
    s.knot(996,328,-30,.6)
    # the eclipse: thin rings, rays, the ring of the sun, and nothing in the middle
    spin = lambda cx,cy,rx,ry,tilt=.35: curve([(cx+rx*cos(t)*cos(tilt)-ry*sin(t)*sin(tilt),cy+rx*cos(t)*sin(tilt)+ry*sin(t)*cos(tilt)) for t in np.linspace(0,2*pi,36,endpoint=False)],2.5,True)
    q = spin(908,367,46,45)
    for k,out in enumerate((20,15,10.5,6.5,3)):
        s.strip(q,-out,1,('bronze','rib','ribline','rim','ember')[k],(.18,.28,.42,.6,.9)[k],closed=True)
    s.strip(curve('914,408 914,425 908,442'),-3.6,3.6,'orange')
    s.strip(curve('914,408 914,425 908,442'),1.6,3.6,'gold')
    for cx,cy,rx,ry in ((900,371,85,71),(905,367,64,58)):
        q = spin(cx,cy,rx,ry)
        s.strip(q,-1,6,'rim',closed=True)
        s.strip(q,0,5,'orange',closed=True)
        s.strip(q,1,3.4,'gold',closed=True)
    q = spin(908,367,46,45)
    for a,b,paint in ((0,13,'orange'),(1.5,13,'gold'),(6.5,13,'flamepale'),(8,12.5,'hot'),(9,12,'white'),(12,13.6,'ember')):
        s.strip(q,a,b,paint,closed=True)
    # Black, as the eclipse in the sword of phase III: the owner's brown is only where it meets the light.
    q, steps = spin(908,367,35,34), (0,.45,.68,.79,.87,.94,1)
    shades = [(5,2,2),(7,3,2),(26,9,2),(70,24,2),(140,52,2),(200,82,4),(252,136,16)]
    s.add('flatline',np.vstack([(908,367)+(q-(908,367))*k for k in steps]),s.grid(len(steps),len(q)),np.repeat([(*[c/255 for c in v],1) for v in shades],len(q),0))
    # hip plates
    s.plate('642,566 680,540 726,523 768,543','640,606 690,584 728,578 778,588','TR',10,left='634,574 640,606',right='768,543 778,588',ribs=(.35,.68))
    s.plate('633,600 680,582 722,576 762,583 806,600','609,638 650,619 700,612 750,618 792,638','TB',9,ribs=(.3,.62),under=0)
    s.plate('940,606 958,586 968,590','948,638 970,623 992,634','TB',8,under=0)
    # tassets: middle, left, right
    mids = ['820,655 874,652 930,655','808,729 872,716 940,726','802,799 876,784 954,796','791,898 880,885 974,894']
    crest = lambda rows,r,**k: (lambda s_,room: s_.waves(rows,r,room=room,**k))
    for i in (2,1,0):
        up = points(mids[i])
        s.plate(up+[[4,0],[0,0],[-4,0]] if i else up,mids[i+1],'RBL',(9,9.5,12)[i],ribs=(.3,.5,.7),deco=crest([(876,836),(845,862),(912,862),(828,888),(880,886),(932,888)],34,soft=True) if i==2 else None)
    for i in (2,1,0):
        top, low, right = TASSETS[i]
        rows = [(598,812),(556,836),(640,846),(478,862),(520,860),(594,874),(632,892)] if i==2 else [(655,674),(596,694),(630,690),(672,696),(700,702)]
        if i==2:
            # the hollow of the last one
            s.plate('404,870 450,855 560,868 640,896','404,882 440,898 520,908 640,910','B',5,light=-.5,under=0)
        s.plate(top,low,'RB',(11,11,15)[i],right=right,ribs=(.16,.34,.52,.7,.86),deco=crest(rows,(25,0,38)[i],turn=(2,0,6)[i],lean=-.15) if i!=1 else None)
        s.band(curve(np.array([points(top)[0],points(low)[0]]))[::-1],5,seed=i+5)
    rights = [('948,638 970,623 992,634','985,711 1020,698 1055,707','948,638 966,675 985,711','992,634 1055,707'),('985,711 1020,698 1055,707','1022,781 1066,768 1110,778','985,711 1002,748 1022,781','1055,707 1110,778'),
              ('1022,781 1066,768 1110,778','1062,881 1120,869 1175,871','1022,781 1046,836 1062,881','1110,778 1175,871')]
    for i in (2,1,0):
        top, low, left, right = rights[i]
        rows = [(1094,816),(1072,846),(1126,848),(1096,872),(1146,870)] if i==2 else [(1012,684),(1000,702),(1034,696)]
        if i==2:
            s.plate('1022,893 1070,878 1120,866 1170,868','1022,899 1062,910 1120,908 1172,880','B',5,light=-.5,under=0)
        s.plate(top,low,'BL',(10,10,13)[i],left=left,right=right,ribs=(.3,.55,.8),deco=crest(rows,(21,0,34)[i],turn=(4,0,8)[i],lean=.3) if i!=1 else None)
        s.band(curve(np.array([points(top)[-1],points(low)[-1]])),4.5,seed=i+9)
    # the belt and its two buckles
    s.plate('826,616 874,615 926,616','826,657 874,656 926,656','TB',9,under=0)
    for a in ('804,594 842,606 834,669 777,656','907,608 936,602 956,656 921,669'):
        path = np.vstack([curve(np.array(pair),3)[:-1] for pair in zip(points(a),np.roll(points(a),-1,0))]+[points(a)[:1]])
        s.blob(a,0,-.2,smooth=False)
        s.band(path,10,True,7)
        s.strip(path,10,11.4,'ink',closed=True)
    for x in (826,914):
        s.strip(points(f'{x},620 {x+1},652'),-3.6,3.6,'redline')
        s.strip(points(f'{x},620 {x+1},652'),-2.,2.,'red')
        s.knot(x,614,70,.72)
        s.knot(x+2,651,70,.72)
    return s


def pauldron_near_under():
    """The hollow of the near shoulder guard. The arm comes out of it, so it lies behind the arm."""
    s = Piece()
    s.blob('200,436 236,408 340,392 440,402 480,420 440,458 340,468 262,462 222,452',0,-.35)
    s.strip(curve('470,440 400,464 330,468 262,462 218,451 201,436 206,428 234,410'),-1,7,'orange')
    s.strip(curve('470,440 400,464 330,468 262,462 218,451 201,436 206,428 234,410'),0,2.4,'hot')
    for a in ('262,412 256,455','292,404 284,458','322,400 312,462'):
        s.strip(points(a),-2,2,'rib',FILL,False)
    return s


def pauldron_far_under():
    s = Piece()
    s.blob('1084,470 1140,462 1200,470 1238,494 1210,514 1160,526 1110,528 1086,500',0,-.35)
    s.strip(curve('1228,484 1238,496 1210,514 1166,525 1110,528'),-1,6,'orange')
    s.strip(curve('1228,484 1238,496 1210,514 1166,525 1110,528'),0,2.2,'hot')
    return s


def pauldron_near():
    s = Piece()
    one = '380,210 420,194 480,186 540,188 600,202 650,223'
    two = '325,270 350,252 400,236 460,228 530,235 590,253 637,277'
    three = '276,320 300,309 350,298 415,291 480,297 550,314 613,342'
    low = '201,436 232,410 285,396 345,391 425,398 502,416 577,443'
    crests = lambda s_,room: s_.waves([(426,356),(384,374),(462,378),(344,394),(418,396),(458,402)],36,turn=4,room=room)
    s.plate(one,'340,262 400,240 460,232 530,239 590,257 632,272','TR',12,left='380,210 364,232 340,262',right='650,223 632,272',ribs=(.1,.24,.5,.62,.84))
    s.band(curve('340,262 364,232 380,210'),5,seed=1)
    for x,y,t in ((380,214,35),(410,207,30),(436,201,30),(511,198,20),(603,218,10)):
        s.knot(x,y,t,1.05)
    s.plate(two,'290,312 350,301 415,294 480,300 550,317 608,340','TR',13,left='325,270 308,292 290,312',right='637,277 608,340',ribs=(.1,.2,.5,.66,.84))
    s.band(curve('290,312 308,292 325,270'),5,seed=2)
    for x,y,t in ((340,264,40),(359,259,35),(483,243,20),(590,268,10)):
        s.knot(x,y,t,1.15)
    s.plate(three,low,'TRB',(13,13,13,14,16,17,17,17,14),left='276,320 240,380 201,436',right='613,342 577,443',ribs=(.1,.2,.5,.66,.84),deco=crests)
    s.band(curve('201,436 240,380 276,320'),7,seed=3)
    s.hoop('268,464 232,457 210,447 201,437 205,427 218,415 238,404',(3,5,7,8,8,7,4),6)
    for x,y,t in ((287,326,35),(311,319,35),(565,331,10),(263,382,40),(538,396,15)):
        s.knot(x,y,t,1.2)
    return s


def pauldron_far():
    s = Piece()
    # the plate under it, on the arm
    s.plate('970,289 1000,269 1030,300 1060,380','1030,440 1057,503 1100,478','B',8,left='970,289 1000,350 1030,440 1057,503',right='1060,380 1100,478',light=-.1)
    s.band(curve('1037,458 1046,480 1057,503'),8)
    s.plate('966,298 980,282 1001,269','1000,350 1020,336 1040,320','T',5,light=-.1)
    crests = lambda s_,room: s_.waves([(1170,436),(1160,452),(1196,456),(1184,470),(1212,472)],22,turn=14,lean=.25,room=room)
    s.plate('1001,270 1050,281 1086,301 1116,328','1036,328 1066,324 1110,334 1142,348','LT',9,left='1001,270 1036,328',ribs=(.42,.62,.8),rib=3)
    for x,y,t in ((1041,287,-35),(1088,304,-45)):
        s.knot(x,y,t,.95)
    s.plate('1028,321 1062,319 1106,329 1142,343','1058,384 1100,379 1150,390 1190,408','LT',10,left='1028,321 1058,384',ribs=(.4,.62,.8),rib=3)
    for x,y,t in ((1069,333,-28),(1139,350,-40)):
        s.knot(x,y,t,1.05)
    s.plate('1050,380 1100,375 1150,385 1192,404','1084,480 1130,471 1180,475 1216,484 1237,496','BLT',(13,13,13,12,11,10,10),left='1050,380 1084,480',right='1192,404 1216,440 1237,496',ribs=(.38,.58,.76),deco=crests,rib=3)
    s.band(curve('1192,404 1216,440 1237,496'),5,seed=1)
    s.hoop('1222,488 1234,490 1239,497 1228,507 1208,514 1190,519',(1,6,7,6,4,2),6)
    for x,y,t in ((1095,392,-25),(1114,449,-20),(1197,420,-35)):
        s.knot(x,y,t,1.1)
    return s


def upper_arm():
    """The near one, down to the plates of the elbow. Its upper end is a round that the shoulder guard hides at every turn."""
    s = Piece()
    s.blob('340,300 400,262 480,258 540,300 562,370 560,436 530,482 498,516 462,537 420,545 340,520 284,468 296,420 320,370',6,-.1)
    s.plate('470,390 540,400 566,420','440,500 470,520 463,536 500,516 530,482','',light=-.1)
    s.hoop('561,432 530,482 498,516 462,537',8,2)
    s.strip(curve('500,400 510,450 480,520'),-2.5,2.5,'rib',FILL,False)
    s.plate('330,360 420,340 500,380','284,467 318,441 368,428 420,434 452,456 470,492 463,536','B',10,left='330,360 300,420 284,467',right='500,380 500,470 463,536',ribs=(.3,.5))
    s.plate('365,390 410,380 470,410','342,438 375,429 432,457','RBL',9,right='470,410 432,457',left='365,390 342,438')
    # the wing and the spur of the elbow, and the plate over it
    s.plate('380,505 400,520 430,545 452,566','384,560 400,600 408,621','TR',8,left='380,505 384,560',right='452,566 440,600 408,621',light=.05)
    s.plate('256,490 230,508 210,526','262,560 240,590 224,594','B',1,right='210,526 214,560 224,594',light=.15)
    s.band(curve(np.vstack([curve('224,594 214,560 210,526'),curve('210,526 232,508 262,492')[1:]])),8,seed=3)
    s.plate('250,495 272,474 312,462 352,459 396,474 425,497','227,574 250,546 292,525 332,521 364,534 392,560','TRB',12,left='250,495 234,535 227,574',right='425,497 392,560',ribs=(.28,.5,.7),light=.05)
    s.band(curve('227,574 236,535 262,480'),5,seed=4)
    s.strip(curve('290,523 296,502 310,484 330,471'),-3,3,'orange')
    s.strip(curve('290,523 296,502 310,484 330,471'),-3,-1,'gold')
    return s


def forearm():
    """The near one. Its upper end is a round about the elbow, under the plate there."""
    s = Piece()
    s.blob('240,520 410,520 408,590 413,634 384,656 352,678 328,708 315,746 318,764 308,744 288,724 266,692 246,668 238,640 228,580',0)
    rings = ['227,574 250,546 292,525 332,521 364,534 392,560','239,655 250,610 281,581 330,564 376,575 400,598 410,628','268,695 285,656 320,630 360,617 396,623 412,636','311,750 325,706 350,676 382,655']
    s.plate(rings[2],rings[3],'B',13,left='268,695 288,722 311,750',right='412,636 404,645 382,655',fall=22,ribs=(.45,.72),light=.05)
    s.hoop('384,655 352,676 327,706 313,745 322,770',13,8)
    s.plate(rings[1],rings[2],'B',12,left='239,655 250,676 268,695',fall=22,ribs=(.3,.62))
    s.hoop('412,636 396,623 360,617 320,630 285,656 268,695 290,728',12,3)
    s.blob('325,478 372,490 404,530 408,570 396,586 330,548 262,592 240,612 232,590 234,556 250,510 284,484',0)
    s.plate(rings[0],rings[1],'B',11,left='227,574 228,612 239,655',right='392,560 404,592 410,628',fall=20,ribs=(.3,.66),light=.05)
    s.hoop('410,628 400,598 376,575 330,564 281,581 250,610 240,655 250,668 276,682',12,6)
    return s


FINGERS = [('396,667 425,665 437,680 430,706 418,713 394,704 382,690','430,664 458,680 470,700 461,724 440,720 424,713 436,690'),
           ('382,694 418,714 416,742 402,750 374,742 360,732','420,713 457,725 452,750 438,756 404,748 416,738'),
           ('360,736 402,750 400,774 388,780 362,772 348,762','402,752 441,757 434,776 422,784 388,778 400,770'),
           ('349,768 388,782 384,802 366,804 350,798','389,781 424,784 416,800 400,805 380,804 387,792')]


def hand_fist():
    """The near fist, its thumb up. Its wrist goes into the cuff of the forearm."""
    s = Piece()
    s.blob('330,690 352,664 384,650 400,668 372,712 350,760 346,800 326,776 312,744 316,712',6,.05)
    s.blob('378,642 436,630 460,642 482,656 486,690 470,703 436,690 384,670',7,.05)
    s.strip(curve('436,636 428,654 434,676'),-2,2,'orange')
    s.strip(curve('482,662 458,648 444,658 441,676 452,694'),-2,2,'orange')
    for back,front in reversed(FINGERS):
        s.blob(front,5,-.1)
        s.blob(back,5)
    s.hoop('400,667 368,710 346,760 345,801',11,3)
    s.plate('370,640 384,637','368,662 384,668','TRBL',5,light=.3)
    return s


def hand_fist_far():
    """The far fist, seen from its knuckles."""
    s = Piece()
    s.blob('1204,720 1236,694 1274,688 1306,712 1300,770 1250,800 1212,800 1190,772',6)
    s.blob('1266,690 1290,700 1326,712 1322,752 1280,772 1246,752 1246,724',6,-.2)
    for f,w in (('1316,722 1328,708 1346,712 1363,750 1352,768 1330,760',6),('1271,720 1282,690 1300,675 1324,686 1330,704 1310,734 1286,737',7),('1289,752 1312,728 1332,736 1349,774 1342,790 1324,800 1306,780',7),
                ('1210,780 1218,764 1240,750 1262,764 1280,800 1266,842 1232,820 1214,798',7),('1264,773 1286,754 1306,764 1326,802 1314,818 1293,824 1276,800',7),('1240,796 1262,777 1278,790 1294,826 1266,843 1250,822',7)):
        s.blob(f,w)
    return s


def hand_grip():
    """A fist closed round a hilt that runs through it from below to above. Its own cuff lies over the forearm."""
    s = Piece()
    s.blob('338,672 372,648 420,640 452,660 470,700 462,760 430,806 384,812 344,790 322,742',6,-.05)
    s.plate('380,640 420,632 446,640','372,690 410,690 440,684','TR',8,right='446,640 452,662 440,684',light=.1)
    rows = ['400,690 444,676 474,684 480,706 468,722 420,732 396,722','392,726 440,718 474,724 476,746 460,760 414,768 390,758','384,762 430,758 464,764 462,784 446,796 404,802 382,790','378,794 420,796 446,800 440,818 418,828 388,826 374,812']
    for row in reversed(rows):
        s.blob(row,6.5)
    for a in ('448,682 452,704 446,724','446,722 450,742 444,760','436,760 440,780 432,796','424,798 426,812 418,824'):
        s.strip(curve(a),-1.6,1.6,'orange')
    s.blob('384,668 410,656 444,658 470,672 474,688 456,696 420,690 392,694',6.5,.12)
    s.strip(curve('426,660 432,676 426,690'),-1.6,1.6,'orange')
    s.plate('326,690 350,662 384,646','344,792 356,736 400,682','TB',11,left='326,690 314,736 344,792',right='384,646 400,682',light=.1,under=0)
    s.hoop('400,682 372,710 354,750 344,792',11,3)
    return s


def hand_open():
    """An open hand, its palm to us and its fingers spread, along the forearm."""
    s = Piece()
    wrist, way = np.array([348.,712.]), radians(51)
    along, side = np.array([cos(way),sin(way)]), np.array([sin(way),-cos(way)])
    at = lambda a,b: wrist+along*a+side*b
    def finger(a, b, turn, long, wide):
        t = radians(turn)
        d, n = along*cos(t)+side*sin(t), side*cos(t)-along*sin(t)
        root = at(a,b)
        size = [.40,.34,.30]
        done = 0
        segments = []
        for k,z in enumerate(size):
            lo, hi, w = done*long, (done+z)*long, wide*(1-.10*k)/2
            bend = n*(-.05*long*k*k*.4)
            segments.append([root+bend+d*(lo-5)-n*w*.92,root+bend+d*(lo-5)+n*w*.92,root+bend+d*(lo+hi)/2+n*w,root+bend+d*(hi-3)+n*w*.86,root+bend+d*(hi+(5 if k==2 else 2)),root+bend+d*(hi-3)-n*w*.86,root+bend+d*(lo+hi)/2-n*w])
            done += z
        for q in reversed(segments):
            s.blob(q,6)
    s.blob([at(-30,-36),at(-30,36),at(10,46),at(60,54),at(96,42),at(106,0),at(92,-44),at(50,-52),at(8,-46)],8)
    for a,b,turn,long,wide in ((84,-42,-20,78,31),(96,-15,-7,96,33),(97,15,5,98,33),(88,43,18,86,32)):
        finger(a,b,turn,long,wide)
    s.blob([at(66,-50),at(66,0),at(66,50),at(84,56),at(106,40),at(112,0),at(104,-42),at(82,-56)],6,.05)
    s.blob([at(18,-44),at(12,-10),at(34,6),at(66,-4),at(76,-36),at(56,-50)],6,-.1)
    s.blob([at(18,44),at(14,18),at(34,10),at(64,12),at(72,34),at(54,50)],6,-.1)
    finger(26,48,58,92,36)
    return s


def upper_arm_far():
    s = Piece()
    s.ribbon('988,578,1 996,599,9 1022,613,29 1060,612,34 1090,600,1',1,seed=1)
    # no gold along the side that is behind the breast: it would shine through it
    s.blob('1000,372 1040,344 1090,346 1130,380 1146,440 1152,524 1120,560 1070,620 1034,616 1000,572 966,538 974,470 984,410',0,-.08)
    for a in ('1010,400 1000,480 1050,600','1060,380 1066,470 1110,540','1110,400 1122,470 1146,520'):
        s.strip(curve(a),-3,3,'rib',FILL,False)
        s.strip(curve(a),2,3,'ribline',FILL,False)
    s.band(curve('979,553 1000,573 1036,616')[::-1],6)
    s.plate('1032,655 1028,612 1046,575 1082,545 1120,525 1146,525 1156,552','1064,672 1064,640 1082,609 1112,580 1146,568 1172,573 1184,587','B',11,left='1032,655 1046,664 1064,672',right='1156,552 1166,568 1184,587',ribs=(.4,.66),rib=3,fall=20)
    s.plate('1000,560 1060,520 1146,500','1032,655 1028,612 1046,575 1082,545 1120,525 1146,525 1156,552','',left='1000,560 1026,604 1032,655',right='1146,500 1156,552',light=-.05)
    s.hoop('1156,556 1156,538 1146,525 1120,525 1082,545 1046,575 1029,612 1034,652 1044,664',11,4)
    return s


def forearm_far():
    s = Piece()
    s.blob('1090,600 1160,572 1184,586 1226,622 1228,644 1244,670 1276,692 1238,698 1210,728 1196,756 1200,786 1190,774 1157,750 1122,736 1106,716 1082,698 1066,668 1070,630',0)
    rings = ['1064,672 1064,640 1082,609 1112,580 1146,568 1172,573 1184,587','1108,728 1106,692 1121,656 1146,626 1181,611 1206,615 1226,642','1158,745 1156,716 1171,686 1196,663 1216,658 1236,664 1244,672','1192,780 1192,752 1207,724 1236,695 1262,686 1278,692']
    s.plate(rings[2],rings[3],'B',10,ribs=(.35,.66),rib=3,light=.05,fall=20)
    s.hoop('1278,692 1262,686 1236,695 1207,724 1191,752 1191,776 1212,800',11,6)
    s.plate(rings[1],rings[2],'B',10,ribs=(.35,.66),rib=3,fall=20)
    s.hoop('1244,672 1236,664 1216,658 1196,663 1171,686 1155,716 1157,744 1170,760',10,3)
    s.plate('1160,584 1196,586 1226,610','1180,620 1204,632 1228,642','TR',7,right='1214,596 1230,620 1228,642',light=.1)
    s.blob('1080,596 1112,574 1150,572 1178,588 1180,604 1146,616 1112,650 1094,690 1074,676 1066,650 1068,620',0)
    s.plate(rings[0],rings[1],'B',10,left='1064,672 1082,702 1108,728',right='1184,587 1206,606 1226,642',ribs=(.35,.62),rib=3,fall=20)
    s.hoop('1226,642 1206,615 1181,611 1146,626 1121,656 1105,692 1108,722 1122,738',11,1)
    return s


def flame_skirt():
    """The fire it dissolves into, before Takashi's feet. Low in the middle, so that it does not hide him."""
    s = Piece()
    for path,turn,seed in (
            ('123,802,1 110,820,10 113,846,20 140,872,36 176,889,27 212,902,9 247,902,1',-1,1),
            ('395,857,1 385,839,9 356,834,15 328,848,28 326,872,36 352,902,34',-1,0),('228,858,2 250,843,13 285,851,27 318,882,42',1,1),
            ('348,988,1 315,988,7 276,976,19 253,951,26 266,931,25 306,926,24 352,950,30',1,1.5),
            ('506,942,1 514,951,5 529,947,12 528,925,16 494,908,24 448,926,52 432,958,54 470,980,36',-1,.4),
            ('674,993,1 650,996,8 622,987,18 594,972,17 552,974,17 500,984,37 440,973,58 380,944,58 322,906,52 262,882,35 205,861,44 168,830,52 158,790,46 172,748,32 205,722,14 243,713,1',-1,2.2),
            ('640,958,2 680,976,16 724,983,16 758,996,16 768,1012,2',1,1),('900,962,2 850,968,14 804,976,20 776,994,18 741,1014,1',1,0),
            ('1204,999,1 1236,996,9 1259,980,23 1266,960,32 1290,936,38',1,.6),('1322,866,1 1340,845,10 1370,834,20 1396,848,28 1402,874,28',-1,0),
            ('1165,921,1 1173,900,8 1196,881,16 1238,877,30 1276,892,44 1300,914,44 1306,942,30',-1,.9),('1206,886,8 1236,892,26 1246,912,42 1230,936,48 1196,956,30',-1,2),
            ('1049,975,1 1080,984,10 1130,982,18 1190,978,18 1240,960,10',1,0),
            ('952,958,1 978,931,12 1010,921,19 1040,923,24 1082,942,42 1130,966,48 1190,966,46 1240,936,62 1292,921,46 1350,911,37 1392,880,43 1426,840,48 1441,800,31 1431,765,20 1406,742,10 1378,735,1',1,1),
            ('817,1004,1 850,995,12 890,992,24 930,1001,20 982,988,32 1020,966,30 1034,944,18 1020,926,4',-1,1.4)):
        s.ribbon(path,turn,seed=seed)
    return s


# What build() is asked for, by name: its models from the back to the front. HIDES: what cuts a part of a piece away without being drawn with it
HIDES = dict(susanoo_hair=hat)
PIECES = dict(
    susanoo_torso_back=(torso_back,), susanoo_head=(head,hat), susanoo_hair=(hair,), susanoo_pauldron_near_under=(pauldron_near_under,), susanoo_pauldron_far_under=(pauldron_far_under,), susanoo_pauldron_far=(pauldron_far,), susanoo_pauldron_near=(pauldron_near,),
    susanoo_upper_arm=(upper_arm,), susanoo_forearm=(forearm,), susanoo_upper_arm_far=(upper_arm_far,), susanoo_forearm_far=(forearm_far,),
    susanoo_hand_fist=(hand_fist,), susanoo_hand_fist_far=(hand_fist_far,), susanoo_hand_open=(hand_open,), susanoo_hand_grip=(hand_grip,),
    susanoo_torso_front=(torso_front,), susanoo_flame_skirt=(flame_skirt,))


# ---- Blender -------------------------------------------------------------------------------------------------------
def linear(c):
    c = np.asarray(c,float)
    return np.where(c<=.04045,c/12.92,((c+.055)/1.055)**2.4)


def materials():
    """fill, band and flat. Each gives its colour, or, where the scene's property 'opacity' is 1, how opaque it is."""
    import bpy
    made = {}
    for kind in ('fill','band','flatfill','flatline'):
        m = bpy.data.materials.new('susanoo '+kind)
        m.use_nodes = True
        m.use_backface_culling = False
        tree = m.node_tree
        tree.nodes.clear()
        new, link = tree.nodes.new, tree.links.new
        def ramp(source, stops, hard=False):
            r = new('ShaderNodeValToRGB')
            r.color_ramp.interpolation = 'CONSTANT' if hard else 'LINEAR'
            marks = r.color_ramp.elements
            marks[0].position, marks[1].position = stops[0][0], stops[-1][0]
            marks[0].color, marks[1].color = ((*linear(np.array(PAINT[s[1]] if isinstance(s[1],str) else s[1])/255),1) for s in (stops[0],stops[-1]))
            for at,c in stops[1:-1]:
                marks.new(at).color = (*linear(np.array(PAINT[c] if isinstance(c,str) else c)/255),1)
            link(source,r.inputs[0])
            return r.outputs[0]
        def mix(by, a, b):
            n = new('ShaderNodeMix')
            n.data_type = 'RGBA'
            link(by,n.inputs[0])
            sockets = [i for i in n.inputs if i.type=='RGBA']
            for v,i in zip((a,b),sockets):
                if isinstance(v,str):
                    i.default_value = (*linear(np.array(PAINT[v])/255),1)
                else:
                    link(v,i)
            return next(o for o in n.outputs if o.type=='RGBA')
        own = new('ShaderNodeAttribute')
        own.attribute_name = 'own'
        parts = new('ShaderNodeSeparateColor')
        link(own.outputs['Color'],parts.inputs[0])
        one, two, three = parts.outputs
        if kind=='fill':
            tone = ramp(one,((0,'night'),(.02,'night'),(.06,'deep'),(.12,'deep'),(.125,'lacquer'),(.30,'lacquer'),(.305,'amber'),(.52,'amber'),(.525,'bronze'),(1,'bronze')))
            shine = ramp(two,((0,(0,0,0)),(.22,(40,40,40)),(.55,(150,150,150)),(1,(246,246,246))))
            tone = mix(shine,tone,'ember')
            core = ramp(three,((0,(0,0,0)),(.3,(0,0,0)),(1,(190,190,190))))
            colour = mix(core,tone,'orange')
        elif kind=='band':
            across = ramp(one,((0,'hot'),(.17,'hot'),(.24,'gold'),(.42,(255,190,38)),(.62,'orange'),(.80,(236,128,12)),(.84,'gold'),(.95,'gold'),(1,'orange')))
            colour = mix(two,across,'flamepale')
        else:
            turn = new('ShaderNodeGamma')
            turn.inputs[1].default_value = 2.2
            link(own.outputs['Color'],turn.inputs[0])
            colour = turn.outputs[0]
        gate = new('ShaderNodeValue')
        gate.name = 'opacity'
        gamma = new('ShaderNodeGamma')
        gamma.inputs[1].default_value = 2.2
        grey = new('ShaderNodeCombineColor')
        keep = new('ShaderNodeValue')
        keep.name = 'keep'
        keep.outputs[0].default_value = 1
        for i in grey.inputs:
            part = new('ShaderNodeMath')
            part.operation = 'MULTIPLY'
            link(own.outputs['Alpha'],part.inputs[0])
            link(keep.outputs[0],part.inputs[1])
            link(part.outputs[0],i)
        link(grey.outputs[0],gamma.inputs[0])
        glow, out = new('ShaderNodeEmission'), new('ShaderNodeOutputMaterial')
        link(mix(gate.outputs[0],colour,gamma.outputs[0]),glow.inputs[0])
        link(glow.outputs[0],out.inputs[0])
        made[kind] = m
    return made


def build(name, paints):
    """The meshes of a piece, a hundredth of a picture's pixel in size, x across, z up, nearer is less y. Returns [(object, whether it is of the gold)]."""
    import bpy
    objects, base = [], 0.
    for model in PIECES[name]+((HIDES[name],) if name in HIDES else ()):
        piece = model()
        for kind,(v,f,a) in piece.parts.items():
            if not v:
                continue
            v, a = np.vstack(v), np.vstack(a)
            if model is HIDES.get(name):
                a[:,3] = 0
            mesh = bpy.data.meshes.new(f'{name} {kind}')
            mesh.from_pydata(np.column_stack([v[:,0]/100,-(v[:,2]+base)/100,-v[:,1]/100]).tolist(),[],f)
            layer = mesh.attributes.new('own','FLOAT_COLOR','POINT')
            layer.data.foreach_set('color',a.astype('f4').ravel())
            mesh.materials.append(paints[kind])
            ob = bpy.data.objects.new(mesh.name,mesh)
            bpy.context.collection.objects.link(ob)
            objects.append((ob,kind in ('band','flatline')))
        base += piece.depth+1
    return objects
