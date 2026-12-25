"""Spike: Kage's own hair, the one every new player sees first.

Seven large spikes swept back from the brow to the nape, short and long by turns, and a brow of three tufts
that overhangs the white eye. Everything is drawn from the edges of the locks (TUFTS and SPIKES): change a
point there and the black, the crimson, the dark flank, the charcoal and the sheen follow. The crimson lies along the upper
edge of a lock and runs out toward its valley, so it never closes into an outline. After moving a tip, move its LOCK too.
Design units: x ahead, y down, 37.5 to the mm, the eye at (954,766).
"""
from hairkit import *
import math


def curve(points, step=16):
    """A smooth line through the points (centripetal Catmull-Rom), its ends sharp."""
    p = [(2*points[0][0]-points[1][0],2*points[0][1]-points[1][1]),*points,
         (2*points[-1][0]-points[-2][0],2*points[-1][1]-points[-2][1])]
    out = []
    for a,b,c,d in zip(p,p[1:],p[2:],p[3:]):
        ab, bc, cd = (max(1e-3,math.dist(u,v))**.5 for u,v in ((a,b),(b,c),(c,d)))
        # Tangents of the centripetal spline, as a cubic Hermite between b and c.
        m = [[bc*((q-p_)/ab-(r-p_)/(ab+bc)+(r-q)/bc), bc*((r-q)/bc-(s-q)/(bc+cd)+(s-r)/cd)]
             for p_,q,r,s in zip(a,b,c,d)]
        n = max(2,math.ceil(math.dist(b,c)/step))
        for k in range(n):
            t = k/n
            h = (2*t**3-3*t*t+1, t**3-2*t*t+t, 3*t*t-2*t**3, t**3-t*t)
            out.append(tuple(h[0]*b[i]+h[1]*m[i][0]+h[2]*c[i]+h[3]*m[i][1] for i in (0,1)))
    return out+[tuple(points[-1])]


def beside(line, width):
    """The line moved to its left as it runs (into the hair), by width(t), t from 0 to 1 along it."""
    size = [0]
    for a,b in zip(line,line[1:]):
        size.append(size[-1]+math.dist(a,b))
    out = []
    for i,(x,y) in enumerate(line):
        a, b = line[max(0,i-1)], line[min(len(line)-1,i+1)]
        dx, dy = b[0]-a[0], b[1]-a[1]
        n, w = math.hypot(dx,dy) or 1, width(size[i]/size[-1])
        out.append((x+dy/n*w, y-dx/n*w))
    return out


def meet(up, low):
    """Two lines that cross near the tip, each cut at the crossing: (up to it, from it on)."""
    for i in range(len(up)-1):
        (ax,ay),(bx,by) = up[i],up[i+1]
        for j in range(len(low)-1,0,-1):
            (cx,cy),(dx,dy) = low[j-1],low[j]
            den = (bx-ax)*(dy-cy)-(by-ay)*(dx-cx)
            if abs(den)<1e-9:
                continue
            s = ((cx-ax)*(dy-cy)-(cy-ay)*(dx-cx))/den
            t = ((cx-ax)*(by-ay)-(cy-ay)*(bx-ax))/den
            if 0<=s<=1 and 0<=t<=1:
                p = (ax+(bx-ax)*s,ay+(by-ay)*s)
                return up[:i+1]+[p], [p]+low[j:]
    return up, low


def swell(most, a, b, c, end=0):
    """A width along a lock: nothing up to a, `most` at b, held to c, then down to `end` at the tip."""
    ease = lambda t: t*t*(3-2*t)
    return lambda t: 0 if t<=a else most*ease((t-a)/(b-a)) if t<b else most if t<c else end+(most-end)*(1-ease((t-c)/(1-c)))


def ribbon(line, width):
    """The band between a line and the same line moved in."""
    inside = beside(line,width)
    keep = [i for i in range(len(line)) if math.dist(line[i],inside[i])>.4]
    lo, hi = max(0,keep[0]-1), min(len(line)-1,keep[-1]+1)
    return line[lo:hi+1]+inside[lo:hi+1][::-1]


def band(line, inner, side=1, under=4):
    """What lies between the edge of a lock and the edge of its black, from the valley to the tip. It runs a little way under
    the black, and not at all where both lie on each other, so that no red thread shows in the ink. side: 1 if the hair is
    to the left of the way from valley to tip, -1 if it is to the right."""
    first = next((k for k in range(min(len(line),len(inner))) if math.dist(line[k],inner[k])>1.2),0)
    return line[first:]+beside(inner[first:],lambda t: side*under*max(0,min(1,3*t,4-4*t)))[::-1]


def peak(most, at, first=0, last=1):
    """A width that grows to `most` at one place and falls away again on both sides: a facet, not a wave."""
    return lambda t: 0 if t<=first or t>=last else most*((t-first)/(at-first) if t<at else (last-t)/(last-at))**.8


# What swings: root, tip, half width at the root. The brow barely moves; the long spikes are soft and whip, the short
# ones are stiffer and settle first.
LOCKS = [
    ((1070,638),(1160,808),32,dict(stiff=.50,drag=.54,most=.035,sweep=.02,gust=.5)),
    ((1123,562),(1246,680),25,dict(stiff=.44,drag=.58,most=.05,sweep=.03,gust=.6)),
    ((1101,510),(1204,404),23,dict(stiff=.46,drag=.56,most=.05,sweep=.04,gust=.6)),
    ((1058,398),(990,196),35,dict(stiff=.42,drag=.58,most=.075,sweep=.09)),
    ((897,310),(728,38),42,dict(stiff=.30,drag=.68,most=.12,sweep=.16)),
    ((721,240),(534,80),46,dict(stiff=.38,drag=.62,most=.09,sweep=.13)),
    ((541,269),(236,40),60,dict(stiff=.28,drag=.70,most=.13,sweep=.16)),
    ((396,373),(148,206),51,dict(stiff=.36,drag=.63,most=.10,sweep=.13)),
    ((333,536),(4,412),72,dict(stiff=.28,drag=.70,most=.13,sweep=.13)),
    ((361,698),(104,696),55,dict(stiff=.34,drag=.65,most=.10,sweep=.08)),
    ((435,832),(244,858),37,dict(stiff=.40,drag=.60,most=.07,sweep=.05)),
]

# Each lock: its edge from one valley out to the tip, its edge from the tip back to the next valley, how wide the
# crimson lies on it, how wide the dark flank on its other side. The run goes round the hair from the brow over the
# crown to the nape. The light comes from above and behind: on the spikes the first edge has it, on the tufts the second.
TUFTS = [
    ([(1046,700),(1088,716),(1130,756),(1160,808)], [(1160,808),(1156,748),(1138,690),(1110,636)], 20, 9),
    ([(1110,636),(1150,638),(1196,652),(1246,680)], [(1246,680),(1212,628),(1170,582),(1122,544)], 26, 12),
    ([(1122,544),(1148,510),(1178,462),(1204,404)], [(1204,404),(1164,420),(1126,442),(1086,474)], 23, 10),
]
SPIKES = [
    ([(1086,474),(1070,396),(1038,298),(990,196)], [(990,196),(985,246),(980,292),(966,342)], 29, 13),
    ([(966,342),(906,240),(828,136),(728,38)], [(728,38),(752,110),(770,184),(774,258)], 35, 16),
    ([(774,258),(706,194),(626,134),(534,80)], [(534,80),(564,132),(588,190),(598,246)], 31, 14),
    ([(598,246),(500,170),(378,98),(236,40)], [(236,40),(302,122),(366,214),(416,316)], 38, 17),
    ([(416,316),(338,270),(248,232),(148,206)], [(148,206),(212,278),(270,360),(316,448)], 31, 14),
    ([(316,448),(224,426),(124,414),(4,412)], [(4,412),(106,472),(206,548),(300,640)], 37, 17),
    ([(300,640),(238,648),(172,666),(104,696)], [(104,696),(192,720),(282,756),(368,808)], 28, 13),
    # the tips at the nape
    ([(368,808),(326,816),(286,832),(244,858)], [(244,858),(314,862),(386,874),(452,898)], 18, 9),
    ([(452,898),(434,904),(414,914),(394,930)], [(394,930),(450,924),(510,926),(572,934)], 0, 0),
]
# The hairline from the nape round the ear and down the temple, over the eye and back to the brow.
HAIRLINE = [(640,944),(704,962),(736,930),(748,880),(800,872),(846,900),(852,820),(850,740),(862,672),(900,640),(960,652),(1010,676)]
# Where the black runs on over the hairline, so that no ink line crosses the face: it ends in the bald head's own black.
FACE = [(640,944),(700,961),(724,972),(756,940),(770,900),(800,900),(868,930),(876,830),(872,740),(880,684),(906,664),(960,684),(1012,708)]
# How each spike runs on over the skull, from the valley in front of it to the brow it is combed from; how broad its
# charcoal is, where along the way it is broadest, and its share of cool sheen.
ROOTS = [
    ([(1086,474),(1084,530),(1066,590),(1040,634)], 22, .60, 0),
    ([(966,342),(1012,430),(1042,520),(1036,612)], 46, .60, .3),
    ([(774,258),(880,340),(964,440),(1010,584)], 30, .50, 0),
    ([(598,246),(722,308),(862,400),(972,560)], 66, .52, .34),
    ([(416,316),(530,360),(664,404),(800,476)], 40, .62, 0),
    ([(316,448),(424,466),(544,482),(664,520)], 60, .66, .3),
    ([(300,640),(384,630),(470,626),(560,640)], 34, .62, 0),
    ([(368,808),(446,784),(530,770),(620,776)], 20, .60, 0),
]
# Locks that lie on the mass inside, each a leaf from the brow or the temple back to its tip: upper edge, lower edge, sheen.
LEAVES = [
    ([(1002,604),(930,520),(800,462),(640,440),(452,446)], [(452,446),(590,490),(690,506),(800,546),(910,574),(1002,604)], .34),
    ([(900,640),(812,588),(690,566),(570,566),(404,592)], [(404,592),(510,604),(620,634),(740,650),(830,656),(900,640)], .30),
]

HEAD = '#0f0e0f'        # the black of his bald head in the sheets: with it no seam shows between hair and face
RUN = [(*t,True) for t in TUFTS]+[(*s,False) for s in SPIKES]
OUTLINE, INNER = [], []
EDGE, HOT, FLANK, PLANES, GLINTS, STRANDS = [], [], [], [], [], []
big = 0
for first,second,red,dark,flipped in RUN:
    a, b = curve(first), curve(second)
    OUTLINE += a[:-1]+b[:-1]
    back = lambda f: (lambda t: f(1-t))
    lit, far = swell(red,0,.56,.76,red*.6), swell(dark,.35,.7,.85,dark*.5)
    # The black inside a lock: both edges moved in, cut where they cross. What is left outside is its crimson and its flank.
    ina = beside(a,far if flipped else lit)
    inb = beside(b,back(lit if flipped else far))
    ina, inb = meet(ina,inb)
    INNER += ina[:-1]+inb[:-1] if ina[-1]==inb[0] else ina+inb
    if red:
        bright = b if flipped else a
        HOT.append(ribbon(bright,back(swell(red*.42,.3,.7,.8,0)) if flipped else swell(red*.42,.3,.7,.8,0)))
        # Crimson on the side of the light, the dark flank on the other. They meet on the line from the black's tip to the lock's.
        EDGE.append(band(b[::-1],inb[::-1],-1) if flipped else band(a,ina))
        FLANK.append(band(a,ina) if flipped else band(b[::-1],inb[::-1],-1))
    if red and not flipped:
        path, broad, crest, sheen = ROOTS[big]
        big += 1
        STRANDS.append(stroke(curve(path),5))
        # its upper side: up the root, then along the crimson to near the tip. The one at the nape stays on the skull.
        along = [*ina[len(ina)//5:len(ina)*4//5:max(1,len(ina)//5)],ina[len(ina)*9//10]] if broad>20 else ina[len(ina)//4:len(ina)//4+1]
        near = beside(curve([*path[:0:-1],*along]),lambda t: 9)
        PLANES.append(ribbon(near,peak(broad,crest)))
        if sheen:
            GLINTS.append(ribbon(beside(near,lambda t: 5),peak(broad*sheen,crest-.12,.12,.84)))
for top,low,sheen in LEAVES:
    top, low = curve(top), curve(low)
    PLANES.append(top[:-1]+low[:-1])
    STRANDS += [stroke(top,5),stroke(low,4)]
    if sheen:
        GLINTS.append(ribbon(beside(top,lambda t: 8),peak(sheen*46,.45,.12,.8)))
INK = [OUTLINE+HAIRLINE]
CORE = [(INNER+FACE,HEAD)]
