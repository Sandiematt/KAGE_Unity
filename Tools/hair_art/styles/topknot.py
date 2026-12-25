"""Topknot (Samurai): hair pulled tight to a high crimson binding, and above it a folded chonmage that
leans forward over the crown with a cropped end. Two tie-ribbons stream behind.

Design units of Tools/kage_combat/head.py: x ahead, y down, 37.5 to the mm, the eye at (954,766).
A lock is a Lock: a spine from its root to its tip with a half width at each point. Its ink, crimson and
black are cut from the same spine, so they stay on each other. The black (CORE) lies over all crimson:
where locks overlap, only the outer edge of the whole knot keeps its rim.
"""
from hairkit import *
import math

INSIDE = 1      # units of ink left inside INK: the kit draws the whole contour, 18 units, outside it


def curve(nodes, n=7):
    """Catmull-Rom through the nodes, of any number of fields."""
    out = []
    for i in range(len(nodes)-1):
        a, b, c, d = nodes[max(0,i-1)], nodes[i], nodes[i+1], nodes[min(len(nodes)-1,i+2)]
        for k in range(n):
            t = k/n
            out.append(tuple(.5*(2*q+(r-p)*t+(2*p-5*q+4*r-s)*t*t+(3*q-p-3*r+s)*t**3) for p,q,r,s in zip(a,b,c,d)))
    return out+[tuple(nodes[-1])]


class Lock:
    """nodes: (x, y, half width) from root to tip. Side -1 is the upper and rear edge of a lock that rises
    and folds forward, side 1 its lower and front edge."""
    def __init__(self, *nodes, n=7):
        points = curve(nodes,n)
        self.at = [p[:2] for p in points]
        self.half = [max(0,p[2]) for p in points]
        self.half[-1] = nodes[-1][2]
        self.last = len(points)-1
        self.side = []
        for i in range(len(points)):
            (ax,ay), (bx,by) = self.at[max(0,i-1)], self.at[min(self.last,i+1)]
            size = math.hypot(bx-ax,by-ay) or 1
            self.side.append(((ay-by)/size,(bx-ax)/size))

    def off(self, i, d):
        (x,y), (sx,sy) = self.at[i], self.side[i]
        return x+sx*d, y+sy*d

    def ink(self):
        n = range(self.last+1)
        return [self.off(i,-self.half[i]) for i in n]+[self.off(i,self.half[i]) for i in n][::-1][1:]

    def rim(self, side, width, start=0, end=1, needle=.3, out_=0, line=INSIDE):
        """A band along one edge, a needle where it starts and, over the last `out_` of it, where it ends."""
        a, b = round(start*self.last), round(end*self.last)
        out, inner = [], []
        for i in range(a,b+1):
            t = (i-a)/max(1,b-a)
            t = min(1,t/needle if needle else 1,(1-t)/out_ if out_ else 1)
            edge = max(0,self.half[i]-line)
            out.append(self.off(i,side*edge))
            inner.append(self.off(i,side*max(-edge,edge-width*t)))
        return clean(out+inner[::-1])

    def core(self, upper, lower=0, below=1e9, line=INSIDE):
        """The black inside: `upper` and `lower` units of crimson stay free along the two edges. It begins
        where the lock has left the binding, above y = `below`."""
        up, low = [], []
        for i in range(self.last+1):
            edge = self.half[i]-line
            if self.at[i][1]>below and i<self.last//3:
                continue
            if edge*2<=upper+lower+1:
                if i>self.last//2:
                    up.append(self.off(i,(upper-lower)/2))
                    break
                continue
            up.append(self.off(i,-edge+upper))
            low.append(self.off(i,edge-lower))
        return clean(up+low[::-1])

    def facet(self, a, b, start, end, line=INSIDE+6):
        """A plane between two offsets (-1 to 1), pointed at both ends."""
        i, j = round(start*self.last), round(end*self.last)
        up, low = [], []
        for k in range(i,j+1):
            t = (k-i)/max(1,j-i)
            open_ = math.sin(math.pi*max(0,min(1,t)))**.8
            edge, mid = max(0,self.half[k]-line), (a+b)/2
            up.append(self.off(k,(mid+(a-mid)*open_)*edge))
            low.append(self.off(k,(mid+(b-mid)*open_)*edge))
        return clean(up+low[::-1][1:-1])


def clean(points):
    """Drop points that repeat."""
    out = []
    for p in points:
        if not out or math.hypot(p[0]-out[-1][0],p[1]-out[-1][1])>.8:
            out.append(p)
    while len(out)>3 and math.hypot(out[0][0]-out[-1][0],out[0][1]-out[-1][1])<=.8:
        out.pop()
    return out


def inward(points, widths=(0,0), line=INSIDE):
    """An open run of the outline set into the hair (to the left as it runs) by the ink line and a width that
    follows `widths` from its first point to its last."""
    table = curve([(w,) for w in widths],8)
    out = []
    for i,(x,y) in enumerate(points):
        (ax,ay), (bx,by) = points[max(0,i-1)], points[min(len(points)-1,i+1)]
        size = math.hypot(bx-ax,by-ay) or 1
        w = max(0,table[round(i/(len(points)-1)*(len(table)-1))][0])+line
        out.append((x+(by-ay)/size*w, y-(bx-ax)/size*w))
    return out


# The knot. Four cropped locks fold forward over the crown, two short ends stand up behind the fold.
KNOT = [Lock((735,300,46),(705,180,70),(790,112,76),(930,135,60),(1040,205,36),(1112,312,0)),
        Lock((735,300,46),(690,160,70),(780,40,80),(930,30,70),(1085,85,42),(1212,178,0)),
        Lock((735,300,46),(680,140,66),(760,0,76),(890,-50,60),(1040,-30,34),(1176,36,0)),
        Lock((735,300,44),(660,130,56),(710,-10,60),(800,-100,42),(936,-152,0)),
        Lock((730,300,40),(630,170,46),(590,60,36),(584,-78,0)),
        Lock((725,300,32),(610,230,34),(530,150,24),(458,36,0))]
# Cut strands before the brow, clear of the eye: a long one and a short one under it.
CUT = [Lock((968,462,14),(1078,516,27),(1206,618,0)),
       Lock((1018,548,16),(1090,628,25),(1140,762,0))]

# The cap: the front from the brow up to the binding, the back from the binding down to the nape. Its lower
# edge crosses the bald head, black on black: the black of CORE runs over that edge into the face.
FRONT = curve([(1086,666),(1074,600),(1036,520),(968,452),(886,398),(802,326)])
BACK = curve([(668,318),(622,386),(574,474),(544,584),(538,694),(556,800),(592,884)])
CAP = FRONT+BACK+[(622,940),(662,984),(716,1010),(822,1006),(836,880),(836,664),(960,616),(1050,646)]
BAND = [(804,336),(775,243),(694,235),(664,324)]
BEAD = [(656,264),(636,258),(618,272),(614,294),(628,312),(650,306)]
BACKLIT, TOPLIT = [0,18,25,24,15,0,0], [0,0,0,6,12,9,0]       # units of crimson along the two, from their first point to their last

INK = [CAP]+[k.ink() for k in KNOT+CUT]+[BAND,BEAD]
EDGE = [clean(inward(BACK)[:36]+inward(BACK,BACKLIT)[35::-1]), clean(inward(FRONT)[14:]+inward(FRONT,TOPLIT)[:13:-1]),
        inset(BAND,INSIDE), inset(BEAD,INSIDE)]
EDGE += [k.rim(-1,27,start=a) for k,a in zip(KNOT,(.5,.45,.4,.24))]+[k.rim(-1,20,start=.3) for k in KNOT[4:]]+[k.rim(-1,17,start=.35) for k in CUT]
HOT = [KNOT[3].rim(-1,12,.3,.8,.5,.5), KNOT[2].rim(-1,12,.55,.95,.5,.4), KNOT[4].rim(-1,11,.45,.95,.5,.4),
       [(716,318),(730,248),(708,246),(690,316)]]
FLANK = [[(803,335),(774,244),(752,242),(770,330)]]+[k.rim(1,19,start=a) for k,a in zip(KNOT,(.68,.72,.76,.84))]
CORE = [clean(inward(FRONT,TOPLIT)+inward(BACK,BACKLIT)
              +[(624,936),(668,980),(726,1012),(840,1008),(868,880),(870,684),(960,646),(1056,674)])]
CORE += [k.core(24,14,below=238) for k in KNOT[:4]]+[k.core(17,below=238) for k in KNOT[4:]]+[k.core(15) for k in CUT]
# The hair of the cap, combed from the brow, the temple, before and behind the ear and the nape to the binding.
COMB = [Lock((1064,634,6),(1026,548,24),(948,466,26),(860,404,20),(782,342,9)),
        Lock((1024,642,4),(962,580,24),(886,510,34),(812,436,27),(762,346,9)),
        Lock((886,664,3),(872,604,22),(828,528,34),(776,440,28),(742,346,9)),
        Lock((846,836,3),(800,760,26),(754,640,36),(728,490,30),(722,348,9)),
        Lock((742,930,3),(690,836,28),(658,690,34),(668,510,28),(704,350,9)),
        Lock((620,884,3),(590,772,18),(584,640,22),(620,470,18),(686,352,7))]
PLANES = [k.facet(-1,.7,.02,1,line=0) for k in COMB]
PLANES += [KNOT[0].facet(-.45,.5,.16,.86), KNOT[1].facet(-.5,.35,.2,.9), KNOT[2].facet(-.45,.35,.22,.9),
           KNOT[3].facet(-.3,.5,.2,.85), KNOT[4].facet(-.2,.6,.2,.8)]
GLINTS = [COMB[k].facet(-.75,-.1,*at,line=0) for k,at in ((0,(.3,.85)),(1,(.36,.88)),(3,(.45,.9)),(4,(.42,.88)))]
GLINTS += [KNOT[1].facet(-.4,-.05,.34,.8), KNOT[2].facet(-.4,-.05,.36,.8), KNOT[0].facet(-.35,0,.34,.76)]
STRANDS = [stroke(curve(line,4),half) for line,half in (
    ([(782,246),(734,240),(688,236)],6), ([(784,272),(736,281),(684,267)],4), ([(793,301),(732,311),(674,294)],4),
    ([(810,339),(734,333),(658,325)],6))]
# What swings: the two cut strands, the four cropped tips from where each leaves the fold, the two short ends,
# and last the whole fold, on a broad lock that leans from the binding through the middle of the tips.
TIP = dict(stiff=.24, drag=.72, most=.14, sweep=0, gust=.8)
LOCKS = [((1050,496),(1206,618),60,dict(most=.09)), ((1062,586),(1140,762),60,dict(most=.09)),
         ((860,110),(1112,312),190,TIP), ((890,20),(1212,178),190,TIP), ((850,-60),(1176,36),180,TIP), ((740,-80),(936,-152),170,TIP),
         ((640,190),(584,-78),60,TIP), ((630,240),(458,36),60,TIP),
         ((736,240),(1181,-180),900,dict(stiff=.26,drag=.7,most=.15,sweep=.08))]
# They stay behind the hair and the scarf's tails from end to end (over=0): nearer, they cut through the cap when his head hangs down in a roll.
RIBBON = dict(paint=('edge',None), edge='hot', edge_width=.26, streaks=[(-1,-.12,0,.8,'flank')], split=.17, depth=-1.35, over=0,
              stiff=.19, drag=.73, gravity=.035, wind=.09, lift=.5)
TAILS = [dict(RIBBON, name='Ribbon 0', root=(634,282), links=9, step=2.8, widths=[.25,.4,.5,.56,.6,.64,.7,.8,1,1.3],
              droop=.1, sag=1.05, curl=-1.05, wave=.4, waveHz=.85),
         dict(RIBBON, name='Ribbon 1', root=(636,298), links=7, step=2.5, widths=[.25,.38,.46,.52,.58,.68,.88,1.15],
              droop=.6, sag=1.2, curl=-1.3, wave=.34, waveHz=1.15, phase=2, depth=-1.65)]
