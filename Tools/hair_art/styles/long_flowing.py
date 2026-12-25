"""Long Flowing: five layered ribbons of ink that stream from the back of the head to the small of his back.

The head itself is one outline of smooth runs (RUNS): three long locks swept back over the roots of the ribbons, a fringe
swept to the side that hangs clear of the eye, and a lock before the ear. The crimson rides the upper edge of every lock.
The ribbons are TAILS, back to front: the farther one lies behind, the lighter its ink.
"""
import math
from hairkit import *


def through(points, step=24):
    """A smooth line through the points, with corners only at its two ends."""
    out, n = [], len(points)
    for i in range(n-1):
        a, b, c, d = points[max(0,i-1)], points[i], points[i+1], points[min(n-1,i+2)]
        k = max(2,round(math.dist(b,c)/step))
        for j in range(k):
            t = j/k
            out.append(tuple(.5*(2*q+(r-p)*t+(2*p-5*q+4*r-s)*t*t+(3*q-p-3*r+s)*t**3) for p,q,r,s in zip(a,b,c,d)))
    return out+[tuple(points[-1])]


def side(line, offset):
    """The line moved to the inner side of the outline by offset(t)."""
    out, n = [], len(line)-1
    for i,(x,y) in enumerate(line):
        (ax,ay), (bx,by) = line[max(0,i-1)], line[min(n,i+1)]
        dx, dy = bx-ax, by-ay
        size, w = math.hypot(dx,dy) or 1, offset(i/n)
        out.append((x-dy/size*w, y+dx/size*w))
    return out


def swell(width, peak=.55, soft=.75):
    """0 at both ends of a run, `width` at `peak`."""
    lean = math.log(.5)/math.log(peak)
    return lambda t: width*math.sin(math.pi*t**lean)**soft if 0<t<1 else 0


def blade(points, half, peak=.45):
    """A tapered plane along a smooth line: a needle at both ends."""
    line, f = through(points), swell(half,peak,.8)
    return side(line,f)[:-1]+side(line,lambda t: -f(t))[::-1][:-1]


def crossing(p, q, r, s):
    """Where the segments p-q and r-s cross, or None."""
    a, b, c, d = q[0]-p[0], q[1]-p[1], s[0]-r[0], s[1]-r[1]
    under = a*d-b*c
    if abs(under)<1e-9:
        return None
    t, u = ((r[0]-p[0])*d-(r[1]-p[1])*c)/under, ((r[0]-p[0])*b-(r[1]-p[1])*a)/under
    return (p[0]+a*t, p[1]+b*t) if 0<=t<=1 and 0<=u<=1 else None


def trimmed(lines):
    """The runs of an inset outline, each cut where it meets the next: at a tip they would run through each other."""
    lines = [list(line) for line in lines]
    for k in range(len(lines)):
        a, b = lines[k], lines[(k+1)%len(lines)]
        meet = [(i,j,p) for i in range(len(a)//2,len(a)-1) for j in range(len(b)//2) if (p:=crossing(a[i],a[i+1],b[j],b[j+1]))]
        if meet:
            i, j, p = min(meet)
            a[i+1:], b[:j+1] = [p], [p]
    return lines


INNER = 8       # units of ink inside the outline: the kit draws the rest of the contour outside it

# The outline: from the nape up the back, over the crown, down the fringe and back along the hairline.
# Each run ends in a corner. Then the crimson on its edge, and the dark crimson on the under side of a lock.
RUNS = [
    ([(620,1085),(490,1052),(372,1014),(262,972)], 0, 0),
    ([(262,972),(350,950),(420,900),(462,838)], 14, 0),
    ([(462,838),(350,838),(230,810),(105,722)], 0, 15),
    ([(105,722),(225,738),(330,706),(425,634)], 20, 0),
    ([(425,634),(300,618),(170,565),(48,452)], 0, 18),
    ([(48,452),(160,492),(290,478),(420,425),(560,365),(700,332),(830,334),(940,368),(1012,418)], 26, 0),
    ([(1012,418),(1116,434),(1210,514),(1270,672)], 19, 0),
    ([(1270,672),(1214,614),(1152,584)], 0, 0),
    ([(1152,584),(1184,670),(1178,780),(1108,905)], 20, 0),
    ([(1108,905),(1126,800),(1110,710),(1058,640)], 0, 9),
    ([(1058,640),(990,598),(930,600),(886,640),(866,720),(846,830),(780,985)], 0, 0),
    ([(780,985),(784,890),(770,800)], 0, 0),
    ([(770,800),(766,900),(742,1020)], 0, 0),
    ([(742,1020),(692,1066),(620,1085)], 0, 0),
]
_lines = [through(points) for points,_,_ in RUNS]
# The dark crimson leaves the last fifth of a lock to the ink, so the rim never closes round the tip.
_widths = [swell(lit) if lit else swell(dark,.62 if k==9 else .4,1.1) for k,(_,lit,dark) in enumerate(RUNS)]


def part(k, start, end):
    line = _lines[k]
    return line[round(start*(len(line)-1)):round(end*(len(line)-1))+1]


def cut(points, half):
    return stroke(through(points),half)


# Root, tip, half width at the root: the three swept locks, the fringe, its upper tip by itself, and the locks before the ear.
# The fringe is a hook, so its lock is wide: all of it turns as one and nothing kinks. It never swings on to the eye.
_loose = dict(most=.12,sweep=0,stiff=.28,drag=.7)
_still = dict(most=.06,sweep=0)
LOCKS = [((560,420),(48,452),100,_loose), ((520,640),(105,722),80,_loose), ((560,870),(262,972),70,_loose),
         ((1020,440),(1150,905),190,_still), ((1110,470),(1270,672),50,_still),
         ((860,620),(780,985),50,_still), ((755,760),(742,1020),40,_still)]
INK = [[p for line in _lines for p in line[:-1]]]
_ink = trimmed([side(line,lambda t: INNER) for line in _lines])
_core = trimmed([side(line,lambda t: INNER+w(t)) for line,w in zip(_lines,_widths)])
# The body's own black, not the kit's: the hair and his face are one ink.
CORE = [([p for line,after in zip(_core,_core[1:]+_core[:1]) for p in (line[:-1] if line[-1]==after[0] else line)],'#0f0e0f')]
# The bands between the ink and the black. They reach a little under the black.
_under = trimmed([side(line,lambda t: INNER+w(t)+4*math.sin(math.pi*t)) for line,w in zip(_lines,_widths)])
_bands = [a+b[-2:0:-1] if math.dist(a[0],b[0])<4 and math.dist(a[-1],b[-1])<4 else a+b[:0:-1] if math.dist(a[0],b[0])<4 else
          a+b[-2::-1] if math.dist(a[-1],b[-1])<4 else a+b[::-1] for a,b in zip(_ink,_under)]
EDGE = [band for band,run in zip(_bands,RUNS) if run[1]]
FLANK = [band for band,run in zip(_bands,RUNS) if run[2]]
HOT = [blade(side(part(k,a,b),lambda t: INNER+in_)[::3],half) for k,a,b,in_,half in ((5,.30,.86,9,6), (6,.2,.85,7,5), (8,.15,.8,7,5))]
# Long planes that run from the parting back into the locks.
PLANES = [blade(*s) for s in (
    ([(985,455),(860,392),(700,390),(520,432),(360,492),(180,512)],26,.45),
    ([(965,500),(840,450),(680,462),(520,520),(400,575),(260,570)],24,.5),
    ([(930,540),(800,520),(660,560),(530,640),(420,712),(250,752)],30,.5),
    ([(850,600),(740,640),(630,730),(540,830),(440,920),(340,962)],28,.5),
    ([(850,640),(790,700),(720,800),(660,900),(590,990)],20,.45),
    ([(862,640),(842,740),(826,840),(795,935)],10,.45),
    ([(1035,470),(1110,520),(1155,620),(1160,740),(1135,820)],15,.5),
    ([(1060,450),(1140,500),(1200,570)],10,.5),
)]
GLINTS = [blade(*s) for s in (
    ([(930,400),(810,366),(690,374),(560,412),(450,456)],9,.45),
    ([(880,470),(770,462),(660,486),(560,530)],8,.45),
    ([(780,560),(690,600),(610,670),(540,735)],9,.45),
    ([(1070,482),(1120,535),(1146,610),(1150,690)],5,.45),
)]
STRANDS = [cut(*s) for s in (
    ([(1000,440),(880,415),(740,418),(590,462),(470,520),(425,634)],6),
    ([(990,450),(870,460),(720,500),(600,590),(520,700),(462,838)],7),
    ([(960,520),(850,545),(740,620),(650,740),(590,880),(570,1000)],6),
    ([(900,575),(820,640),(770,730),(770,800)],5),
    ([(1012,418),(1075,480),(1128,535),(1152,584)],6),
    ([(1010,430),(1052,500),(1066,580),(1058,640)],5),
)]


def ribbon(name, root, length, slopes, half, paint, depth, phase, **more):
    """One ribbon of the mane, `length` mm long. slopes: how steeply it falls at the root, half way and at the tip, down per 1 back."""
    high, mid, tip = slopes
    curl, full = 2*(tip+high-2*mid), (.62,.80,.94,1,.985,.93,.82,.66,.45,.22,.01)
    def width(t):
        i = min(len(full)-2,int(t*(len(full)-1)))
        return half*(full[i]+(full[i+1]-full[i])*(t*(len(full)-1)-i))
    return {**dict(name=name, root=root, links=LINKS, step=length/LINKS, droop=high, sag=tip-high-curl, curl=curl,
                   widths=[width(k/LINKS) for k in range(LINKS+1)], paint=paint, edge='#d74b58', depth=depth, over=0,
                   phase=phase, wave=.12, waveHz=.8, stiff=.22, drag=.72, lift=.3, leash=.5*length), **more}


LINKS = 14      # enough that the lift at the tip is a curve and shows no corners
# Back to front, .3 mm apart. All of them lie behind the scarf's tails, which hang at x -5.3 in the cell; his head is at about -2 and
# counts as 0 for them. The heavy one in front swings slowest and least, the farthest is a feather.
TAILS = [
    ribbon('Mane far',(620,475),41,(.1,.62,-.5),2.5,('#2b2228','#3a2f36'),-3.5,.6,wave=.15,waveHz=.95,lift=.34,stiff=.28,drag=.66),
    ribbon('Mane low',(630,900),35,(2.6,6.5,1.4),2.1,('#2b2228','#3a2f36'),-3.2,2.4,waveHz=.9,stiff=.26,drag=.68),
    ribbon('Mane upper',(540,540),51,(.5,1.5,-.45),3.0,('#1b161a','#2b2228'),-2.9,.2,wave=.14),
    ribbon('Mane mid',(590,820),39,(1.7,3.9,.1),2.5,('#1b161a','#2b2228'),-2.6,1.4),
    ribbon('Mane front',(570,690),51,(.9,2.35,-.55),3.5,('#100e12','#21191c'),-2.3,0,wave=.1,waveHz=.65,stiff=.2,lift=.26),
]
