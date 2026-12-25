"""Undercut: temple and nape shaved, and above the razor's line a heavy crest swept forward over the brow in three blades.

The crest is one outline made of runs, one run for each edge of a lock. Every band of colour is one of those runs set
into the hair by widths of its own, so the ink, the rim and the black keep the same bow.
"""
from hairkit import *

# Root, tip, half width at the root. Short, dense hair: it gives once to a strike and stands still.
LOCKS = [((1230,260),(1506,580),90, dict(stiff=.46,drag=.56,most=.15,sweep=0,gust=.5)),     # the three blades
         ((1160,440),(1372,730),100,dict(stiff=.50,drag=.55,most=.13,sweep=0,gust=.5)),
         ((1080,580),(1190,796),80, dict(stiff=.55,drag=.52,most=.10,sweep=0,gust=.4)),
         ((930,410),(1226,94),110,  dict(stiff=.55,drag=.52,most=.06,sweep=0,gust=.4)),     # crown and rear lock
         ((760,480),(866,156),90,   dict(stiff=.55,drag=.52,most=.05,sweep=0,gust=.4))]
INKED = 18      # the contour the kit draws outside INK
OVER = 14       # where the black has no rim beside it, it laps over that contour, so no crimson shines through


def bow(a, c, b, n=12):
    """A quadratic bow from a to b, pulled toward c. Both ends are in it."""
    return [((1-t)**2*a[0]+2*t*(1-t)*c[0]+t*t*b[0], (1-t)**2*a[1]+2*t*(1-t)*c[1]+t*t*b[1]) for t in (i/n for i in range(n+1))]


def join(*runs):
    """Runs end to end as one closed outline, without the points they share."""
    out = []
    for p in (p for run in runs for p in run):
        if not out or math.dist(p,out[-1])>1:
            out.append(p)
    return out[:-1] if math.dist(out[0],out[-1])<=1 else out


def into(run, *widths, start=0, stop=1):
    """A run set into the hair by widths spread evenly along it. start and stop cut its ends off."""
    n, out = len(run)-1, []
    for k in range(17):
        t = (start+(stop-start)*k/16)*n
        i = min(n-1,int(t))
        (ax,ay),(bx,by) = run[i], run[i+1]
        size = math.dist(run[i],run[i+1])
        s = k/16*(len(widths)-1)
        j = min(len(widths)-2,int(s))
        w = widths[j]+(widths[j+1]-widths[j])*(s-j)
        out.append((ax+(bx-ax)*(t-i)-(by-ay)/size*w, ay+(by-ay)*(t-i)+(bx-ax)/size*w))
    return out


def cross(a, b):
    """Two runs cut where they cross, at the tip of a lock: a up to there, b from there on."""
    for i in range(len(a)-1):
        for j in range(len(b)-2,-1,-1):
            (x1,y1),(x2,y2),(x3,y3),(x4,y4) = a[i],a[i+1],b[j],b[j+1]
            d = (x2-x1)*(y4-y3)-(y2-y1)*(x4-x3)
            if not d:
                continue
            t, u = ((x3-x1)*(y4-y3)-(y3-y1)*(x4-x3))/d, ((x3-x1)*(y2-y1)-(y3-y1)*(x2-x1))/d
            if 0<=t<=1 and 0<=u<=1:
                at = (x1+(x2-x1)*t,y1+(y2-y1)*t)
                return a[:i+1]+[at], [at]+b[j+1:]
    return a, b


def closed(*runs):
    """Runs end to end as one closed outline, every corner cut clean."""
    runs = list(runs)
    for i in range(len(runs)):
        runs[i-1], runs[i] = cross(runs[i-1],runs[i])
    return join(*runs)


# ---- the edge of the crest with its ink, clockwise from the rear corner ----
REAR   = bow((700,584),(668,556),(660,508))         # the razor's cut at the back
BACK   = bow((660,508),(686,290),(866,156))         # rear lock, its short tip up and forward
STEP1  = bow((866,156),(864,226),(826,284))
CROWN  = bow((826,284),(1000,176),(1226,94))        # crown lock
STEP2  = bow((1226,94),(1176,150),(1136,198))
TOP    = bow((1136,198),(1276,190),(1390,300))[:-1]+bow((1390,300),(1474,392),(1506,580))       # first blade, the heavy one
UNDER1 = bow((1506,580),(1410,480),(1270,436))
MID    = bow((1270,436),(1372,540),(1372,730))      # second blade
UNDER2 = bow((1372,730),(1280,630),(1150,570))
LOW    = bow((1150,570),(1216,660),(1190,796))      # third, close to the brow
UNDER3 = bow((1190,796),(1124,706),(1040,630))
HAIRLINE = bow((1040,630),(950,566),(836,552))[:-1]+bow((836,552),(752,548),(700,584))          # over the shaved temple


def crest(w):
    """The whole crest, w inside its edge."""
    return closed(*(into(run,w,w) for run in (REAR,BACK,STEP1,CROWN,STEP2,TOP,UNDER1,MID,UNDER2,LOW,UNDER3,HAIRLINE)))


def shine(run, wide, start, stop):
    """The hot line in a rim: it lies along the ink and runs out at both ends."""
    return join(into(run,INKED,INKED,start=start,stop=stop),into(run,INKED,wide,wide,INKED,start=start,stop=stop)[::-1])


def shaded(out, under, *black):
    """The dark side of a blade: from its tip along the under edge, in to the black."""
    a, b = cross(into(out,INKED,INKED),into(under,INKED,INKED))
    return join(b[:-2],cross(a,into(under,*black))[1][:-2][::-1])


def leaf(a, up, b, down):
    """A plane between two bows, a needle at both ends."""
    return join(bow(a,up,b),bow(b,down,a))


I = INKED
INK = [crest(I)]
EDGE = [crest(I)]           # the rim is what CORE leaves of it
HOT = [shine(TOP,42,.28,.76), shine(CROWN,36,.3,.8)]
FLANK = [shaded(TOP,UNDER1,64,52,34,I), shaded(MID,UNDER2,54,44,30,I), shaded(LOW,UNDER3,44,36,26,I)]
CORE = [closed(into(REAR,OVER,OVER), into(BACK,OVER,42,50,46,stop=.7), into(CROWN,30,42,52,48,stop=.74),
               into(TOP,28,52,68,68,46), into(UNDER1,46,42,30,OVER),
               into(MID,OVER,42,52,38), into(UNDER2,38,36,26,OVER),
               into(LOW,OVER,32,38,28), into(UNDER3,30,28,22,OVER), into(HAIRLINE,OVER,OVER))]
PLANES = [leaf(*s) for s in (
    ((704,548),(690,372),(848,236),(738,408)),              # rear lock
    ((758,536),(820,340),(1128,204),(900,366)),             # crown lock
    ((868,534),(836,410),(984,300),(904,410)),
    ((906,534),(1178,0),(1458,490),(1158,160)),             # first blade
    ((968,540),(1010,380),(1150,340),(1050,410)),
    ((996,552),(1215,205),(1342,656),(1195,330)),           # second
    ((1056,606),(1146,556),(1170,720),(1120,630)),          # third
)]
GLINTS = [leaf(*s) for s in (
    ((712,480),(728,366),(818,284),(760,392)),
    ((796,470),(864,344),(1050,250),(912,364)),
    ((946,456),(1162,80),(1416,424),(1162,176)),
    ((1040,484),(1193,300),(1320,574),(1181,372)),
)]
STRANDS = [stroke(line,half) for line,half in (
    (bow((824,290),(758,372),(742,556)),8),
    (bow((1134,204),(950,300),(896,550)),9),
    (bow((1280,442),(1094,336),(1010,566)),8),
    (bow((1156,574),(1100,512),(1036,612)),6),
)]

# No hair hangs over the nape, so the style brings the back of the skull and the jaw itself, and its ink line as crisp as the
# crest's. It lies as near as the hair: his scarf's tails run behind the whole head instead of between the skull and its fade.
at = lambda x, y: min(BALD,key=lambda p: math.dist(p,(x,y)))
a, b = BALD.index(at(939,1036)), BALD.index(at(982,533))
SKULL = inset(BALD,16)[a:b+1]+[(990,650),(884,662),(886,780),(930,850),(962,940)]
EDGE.insert(0,(SKULL,'#0f0e0f'))
STRANDS.append(edge(BALD,at(716,1032),at(770,520),20,20,20))

# The shaved side in two flat values: stubble under the crest, then nearly skin. A razor's corner at the temple, a
# pointed sideburn in front of the ear, and behind the ear down to the nape.
TEMPLE = (1018,632)
LOWER = join([TEMPLE,(996,660),(886,656),(866,672),(850,806),(824,744),(820,700)], bow((820,700),(772,640),(724,694)), bow((724,694),(704,770),(728,900)),
             bow((728,900),(654,820),(648,740)), bow((648,740),(652,664),(706,596)), bow((706,596),(756,560),(836,566)), bow((836,566),(944,578),TEMPLE))
UPPER = join([TEMPLE,(1006,648)], bow((1006,648),(890,612),(790,632)), bow((790,632),(704,652),(656,716)),
             bow((656,716),(660,650),(706,596)), bow((706,596),(756,560),(836,566)), bow((836,566),(944,578),TEMPLE))
FADE = [(LOWER,'#241d20'), (UPPER,'glint')]
# The ear: its rim open toward the cheek, and the lobe.
EAR = join(bow((812,722),(776,668),(742,706)), bow((742,706),(720,770),(774,846)), bow((774,846),(806,846),(790,806)),
           bow((790,806),(756,770),(764,724)), bow((764,724),(780,702),(794,738)), [(812,722)])
ART = [(EAR,'#3a2e32')]
