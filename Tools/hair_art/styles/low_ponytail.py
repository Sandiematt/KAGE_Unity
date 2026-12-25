"""Low Ponytail: hair drawn tight back over the skull in long planes, bound at the nape with a crimson cord, and one low
tail that whips behind the scarf. Design units of Tools/kage_combat/head.py: x ahead, y down, 37.5 to the mm, eye (954,766)."""
import math
from hairkit import *


def curve(points, step=16, closed=False):
    """A smooth line through the points (centripetal Catmull-Rom). A point with a third field is a corner: the line breaks there."""
    n = len(points)
    at = lambda i: points[i%n] if closed else points[max(0,min(n-1,i))]
    out = []
    for i in range(n if closed else n-1):
        b, c = at(i), at(i+1)
        a = b if len(b)>2 else at(i-1)
        d = c if len(c)>2 else at(i+2)
        k = max(2,math.ceil(math.hypot(c[0]-b[0],c[1]-b[1])/step))
        def tangent(p, q, r):
            u, v = max(1e-6,math.dist(p[:2],q[:2]))**.5, max(1e-6,math.dist(q[:2],r[:2]))**.5
            if math.dist(p[:2],q[:2])<1e-6 or math.dist(q[:2],r[:2])<1e-6:
                return [(r[j]-p[j]) for j in (0,1)]
            return [((q[j]-p[j])/u-(r[j]-p[j])/(u+v)+(r[j]-q[j])/v) for j in (0,1)]
        reach = max(1e-6,math.dist(b[:2],c[:2]))**.5
        m = [v*reach if math.dist(a[:2],b[:2])>1e-6 else c[j]-b[j] for j,v in enumerate(tangent(a,b,c))]
        w = [v*reach if math.dist(c[:2],d[:2])>1e-6 else c[j]-b[j] for j,v in enumerate(tangent(b,c,d))]
        for s in range(k):
            t = s/k
            h = (2*t**3-3*t*t+1, t**3-2*t*t+t, -2*t**3+3*t*t, t**3-t*t)
            out.append(tuple(h[0]*b[j]+h[1]*m[j]+h[2]*c[j]+h[3]*w[j] for j in (0,1)))
    return out if closed else out+[tuple(points[-1][:2])]


def lock(spine, widths, step=16):
    """A tapering lock along a smooth spine: half widths at its points, run between them."""
    path = curve(spine,step)
    n = len(path)-1
    left, right = [], []
    for i,(x,y) in enumerate(path):
        (ax,ay), (bx,by) = path[max(0,i-1)], path[min(n,i+1)]
        size = math.dist((ax,ay),(bx,by)) or 1
        t = i/n*(len(widths)-1)
        k = min(len(widths)-2,int(t))
        f = t-k
        f = f*f*(3-2*f)
        w = widths[k]*(1-f)+widths[k+1]*f
        nx, ny = -(by-ay)/size*w, (bx-ax)/size*w
        left.append((x+nx,y+ny))
        right.append((x-nx,y-ny))
    return left+right[::-1]


def strip(line, widths):
    """The band inside a line that runs over the crown from the brow to the back: the line, then the line `widths` further in."""
    n = len(line)-1
    out = []
    for i,(x,y) in enumerate(line):
        (ax,ay), (bx,by) = line[max(0,i-1)], line[min(n,i+1)]
        size = math.dist((ax,ay),(bx,by)) or 1
        t = i/n*(len(widths)-1)
        k = min(len(widths)-2,int(t))
        w = widths[k]+(widths[k+1]-widths[k])*(t-k)
        out.append((x+(by-ay)/size*w, y-(bx-ax)/size*w))
    return line+out[::-1]


def between(a, b, start=0., end=1., low=.0, high=1., tip=0.):
    """The plane between two combed lines a and b (same number of points): from start to end along them, from low to high across, pointed at the
    far end, and drawn out by `tip` at its near end, where the hair springs from the skin."""
    n = 26
    at = lambda line,t: (lambda u,k: tuple(line[k][j]+(line[k+1][j]-line[k][j])*(u-k) for j in (0,1)))(t*(len(line)-1),min(len(line)-2,int(t*(len(line)-1))))
    one, two = [], []
    for i in range(n+1):
        t = i/n
        bow = min(1,(t/.22)**.75) if t<.22 else (1 if t<.45 else max(0,1-((t-.45)/.55)**1.7))
        mid = low+(high-low)*(.5+tip*(1-t))
        s = start+(end-start)*t
        p, q = at(a,s), at(b,s)
        for side,f in ((one,mid+(low-mid)*bow),(two,mid+(high-mid)*bow)):
            side.append((p[0]+(q[0]-p[0])*f, p[1]+(q[1]-p[1])*f))
    return one+two[::-1][1:-1]


def even(line, n=60):
    """The line in n equal steps."""
    run = [0.]
    for a,b in zip(line,line[1:]):
        run.append(run[-1]+math.dist(a,b))
    out, i = [], 0
    for k in range(n+1):
        want = run[-1]*k/n
        while i<len(line)-2 and run[i+1]<want:
            i += 1
        t = (want-run[i])/max(1e-6,run[i+1]-run[i])
        out.append((line[i][0]+(line[i+1][0]-line[i][0])*t, line[i][1]+(line[i+1][1]-line[i][1])*t))
    return out


# ---- the outline -----------------------------------------------------------
# From the hairline on the brow over the crown and down the back of the head to the cord.
CROWN = [(1058,668,1),(1074,630),(1077,592),(1052,526),(1000,464),(930,418),(850,390),(762,378),(676,384),(600,410),(538,456),(496,518),(474,592),(470,668),(486,734)]
UNDER = [(486,734),(500,770)]
NAPE = [(570,888),(612,932),(655,976),(692,1014),(706,1034)]      # as far down as the end of the scarf's tail beside the neck: it covers that
# It ends on the bald head: over the brow, behind his eye and down the cheek. CORE lies over that end, so no line shows there.
INK = [inset(curve(CROWN)+curve(UNDER)[1:]+[(560,800)]+curve(NAPE)+[(820,1026),(842,930),(838,800),(842,716),(874,656),(960,640),(1030,646)],10.5)]

# ---- the binding: a crimson cord wound twice round the root of the tail. Its two short ends are in TAILS ------------------------
def turn(x, top, low, half):
    """One turn of the cord, bowed over the hair it holds."""
    return lock([(x-2,top),(x+4,top+26),(x+8,(top+low)/2),(x+4,low-26),(x-4,low)],[.35*half,half,half+1.5,half,.3*half],7)
TURNS = [(536,756,882,19.5),(489,756,876,18.5)]
INK += [curve([(566,753),(516,743),(478,753),(470,816),(478,876),(516,888),(572,881)],14)+[(604,860),(596,770)]]
EDGE = [turn(*t) for t in TURNS]
HOT = [lock([(x-2,top+14),(x+1,top+36),(x+3,top+60)],[1,6,1],6) for x,top,_,_ in TURNS]
FLANK = [lock([(x+13,low-62),(x+10,low-34),(x+1,low-8)],[1,8,3],6) for x,_,low,_ in TURNS]

# ---- the crimson rim, from above the brow to the tip at the back ---------------------------------------------------
_rim = curve([(1031,526),(986,478),(922,435),(846,407),(761,395),(679,401),(609,425),(551,468),(512,526),(491,596),(488,664),(496,712)])
EDGE += [strip(_rim,[0,12,20,26,30,32,32,30,24,14,0])]
HOT += [strip(curve([(806,400),(740,395),(679,401),(609,425),(551,468),(517,516)]),[0,9,12,12,9,0])]

# ---- the black inside: hair and neck; the face with his eye stays the drawing's own ------------------------------------------------------------------
_strand = [(938,556),(884,604),(846,682),(830,776),(838,868),(886,968)]
_wide = [1,13,22,23,17,0]
_inside = curve([(1052,640,1),(1056,604),(1027,540),(979,488),(915,454),(842,427),(760,417),(684,422),(618,443),(563,483),(528,535),(508,598),(500,664),(512,730),(570,764)])+[(576,874)]+curve([(588,884),(626,922),(670,966),(708,1006),(722,1036)])
_face = [(816,1036),(828,1006),(850,984),(874,940),(880,900),(876,800),(870,740),(872,694),(896,672),(970,672),(1046,684)]
CORE = [_inside+_face]

# ---- combed planes: lines that run from the hairline over the skull and close at the cord ---------------------------
COMB = [even(curve(line,10)) for line in (
    [(1052,600),(1004,520),(905,460),(780,428),(664,440),(572,500),(524,600),(538,730),(566,790)],
    [(1038,612),(960,536),(850,490),(740,484),(644,520),(580,596),(560,690),(570,800)],
    [(985,612),(900,566),(810,552),(722,574),(654,632),(608,712),(576,808)],
    [(900,628),(845,618),(780,632),(716,674),(660,730),(610,790),(580,816)],
    [(796,716),(772,716),(740,732),(700,764),(650,802),(610,822),(584,826)],
    [(796,820),(760,812),(714,822),(676,836),(640,844),(606,844),(586,836)],
    [(764,908),(724,896),(690,892),(656,880),(628,868),(606,858),(590,846)],
)]
PLANES = [between(COMB[0],COMB[1],.0,.93,.1,.9), between(COMB[1],COMB[2],.0,.95,.1,.92), between(COMB[2],COMB[3],.0,.95,.1,.92),
          between(COMB[3],COMB[4],.0,.94,.1,.9), between(COMB[4],COMB[5],.0,.92,.12,.88), between(COMB[5],COMB[6],.0,.9,.15,.85)]
GLINTS = [between(COMB[0],COMB[1],.16,.62,.16,.5), between(COMB[1],COMB[2],.14,.56,.18,.52), between(COMB[2],COMB[3],.3,.62,.2,.52),
          between(COMB[3],COMB[4],.2,.54,.22,.5)]
STRANDS = []

# ---- the one loose strand before the ear ---------------------------------------------------------------------------
def beside(spine, inner, outer, side):
    """The ink on one side of a lock, from its inner to its outer half widths."""
    a, b = (lock(spine,w) for w in (inner,outer))
    n = len(a)//2
    return a[:n]+b[:n][::-1] if side else a[n:]+b[n:][::-1]
STRANDS += [beside(_strand,[max(0,w-2) for w in _wide],[2]+[w+9 for w in _wide[1:-1]]+[1],side) for side in (0,1)]
PLANES += [lock(_strand,_wide)]
LOCKS = [((862,560),(862,1000),84,dict(stiff=.24,drag=.7,most=.14,sweep=0))]     # upright beside the strand: a lock narrows to its tip, and the strand curls
GLINTS += [lock([(x+5,y) for x,y in _strand[1:-1]],[1,8,8,1])]

# ---- what swings on chains: the tail with its split tip, behind the scarf's tails, and the two ends of the cord -----
_end = dict(links=3, paint=('edge',None), edge=None, stiff=.26, drag=.72, lift=.4, wave=.2, waveHz=1.3, over=1.9)
TAILS = [dict(name='Tail', root=(486,814), links=8, step=3.6, widths=[1.2,2.0,2.6,2.85,2.8,2.55,2.15,1.6,.9], split=.24, paint=('core','plane'),
              edge='edge', edge_width=.36, streaks=[(.3,.42,.12,.7,'glint')], depth=-6.4, over=0, droop=-.95, sag=2.5, curl=-1.7,
              wave=.13, waveHz=.9, stiff=.23, drag=.77, lift=.45),
         dict(name='Cord end', root=(506,806), step=1.75, widths=[.34,.44,.47,.06], depth=-.35, droop=-.15, sag=.9, curl=.3, **_end),
         dict(name='Cord end low', root=(506,846), step=1.6, widths=[.34,.42,.45,.06], depth=-.7, droop=.7, sag=2.2, curl=0, phase=1.4, **_end)]
