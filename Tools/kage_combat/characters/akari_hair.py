"""Akari's hair, and what is worn in it: combed back to a high tie, fine bangs that fall from a parting at the crown, a long lock before each ear, two ribbon ears, and
on the near (right) side of the tie a sakura blossom with two gold hairpin ribbons behind it and a beaded tassel on a soft chain under it. The ponytail springs up from
the tie, turns over and sweeps back and down as one mass, which parts into long pointed locks only toward its ends.

The tail is a drawing: its outlines and its lights are traced from the painting, laid flat in the picture, and bent along a cord that swings behind her. So it keeps the
painting's shape whatever she does, and never shows an edge.

Millimetres, upright: +X her left, -Y ahead, +Z up, the chin at 0, all of it times HEAD. Her face is in akari_head.py.
"""
from math import atan2, cos, degrees, pi, radians, sin, sqrt, tau
import numpy as np
from mathutils import Quaternion, Vector as V
from costume import X, Y, Z, Chain, rounded, sample, smooth
from characters.akari_kit import blossom, disc
from characters.kuroe_parts import keyed
from characters.raikon_parts import Shape, panel, stroke
from characters.sayo_parts import leaf, supple

HEAD = .92
SKULL, ROUND = V((0,.05,7.5)), V((5.75,7.25,7.35))      # the shell of her hair
TIE = V((0,8.0,11.4))                                   # where it is tied
OUT = V((0,.88,.47)).normalized()                       # the way it leaves the tie
PARTING = V((0,-1.5,14.8))                              # where the bangs fall from
HAIRLINE = [(0,9.6),(.6,9.4),(1.0,9.1),(1.3,8.8),(1.48,8.3),(1.60,6.4),(1.74,3.7),(1.95,3.0),(2.2,3.5),(2.6,4.3),(pi,4.8)]
FLOWER = V((-4.9,6.6,11.6))                             # the middle of the blossom, on the near side of the tie
FACING = V((-.93,.02,.10)).normalized()                 # the way it looks


def scalp(a, z, out=1.):
    """A point of the hair's shell, a radians round from the front."""
    up = max(-.98,min(.98,(z-SKULL.z)/ROUND.z))
    flat = sqrt(1-up*up)*out
    return SKULL+V((ROUND.x*flat*sin(a), -ROUND.y*flat*cos(a), ROUND.z*up))


def ball(p):
    """The way to a point from the middle of her skull, on a round one."""
    return V(((p.x-SKULL.x)/ROUND.x,(p.y-SKULL.y)/ROUND.y,(p.z-SKULL.z)/ROUND.z))


def shell(way, out=1.):
    return SKULL+V((way.x*ROUND.x,way.y*ROUND.y,way.z*ROUND.z))*out


def over(a, b, t):
    """From one way to another over the round of the skull, t of the whole."""
    axis = a.cross(b)
    return Quaternion(axis.normalized() if axis.length>1e-4 else X,a.angle(b)*t)@a


def tress(model, path, widths, paint, thick=.16, middle=SKULL*HEAD):
    """A flat pointed strand that lies on her head: its breadth runs over the round of it. Its line of ink thins out with it, so that its end is a point."""
    n, rings, start = len(path), [], len(model.vertices)
    for i,p in enumerate(path):
        along = (path[min(n-1,i+1)]-path[max(0,i-1)]).normalized()
        out = p-middle
        out = (out-along*out.dot(along)).normalized()
        u, w = along.cross(out), widths[i]
        rings.append([p+u*(a*w)+out*(b*thick*min(1,w*2.5)) for a,b in ((1,0),(.80,.9),(0,1),(-.80,.9),(-1,0),(0,-1))])
    model.loft(rings,paint if callable(paint) else (lambda i,j: paint))
    model.marks += [(start+i*6,start+i*6+6,round(max(.2,min(1,(1-i/(n-1))*5.5)),1)) for i in range(int(n*.8),n)]


# ---- the hair that is fixed to her head ------------------------------------------------------------------------------
def cap(model):
    """Combed back from the whole hairline to the tie in fine lines."""
    count, steps = 72, 12
    top = ball(TIE).normalized()
    rings = []
    for i in range(steps+1):
        t, ring = i/steps, []
        for k in range(count):
            a = (tau*k/count+pi)%tau-pi
            way = over(ball(scalp(a,keyed(HAIRLINE,abs(a))[0])),top,t*.94)
            ring.append(shell(way,.95+.07*sin(pi*min(1,t*1.02)*.5)**.7)*HEAD)
        rings.append(ring)
    model.loft(rings,lambda i,k: 'hair')
    def comb():
        """k: where round the hairline, in the cap's columns. first, last: how far along the comb, of 1."""
        def line(k, first, last, wide, paint, lift=.05):
            a = (tau*k/count+pi)%tau-pi
            root = ball(scalp(a,keyed(HAIRLINE,abs(a))[0]))
            path = [shell(over(root,top,(first+(last-first)*j/14)*.94),1.022+lift*.03)*HEAD for j in range(15)]
            tress(model,path,[wide*sin(pi*(.04+.92*j/14))**.7 for j in range(15)],paint,.04)
        for flip in (1,-1):
            for k,first,last,wide,paint in ((9.6,.34,.80,.40,'hairwine'),(12.2,.30,.86,.34,'hairwine'),(14.6,.42,.90,.26,'hairwine'),(6.6,.44,.80,.30,'hairwine'),
                                            (10.9,.30,.92,.09,'hairdark'),(13.4,.18,.94,.09,'hairdark'),(15.6,.25,.94,.08,'hairdark'),(8.1,.36,.90,.09,'hairdark'),
                                            (18.5,.34,.90,.08,'hairdark'),(22.5,.34,.90,.10,'hairwine'),(27,.36,.92,.08,'hairdark')):
                line(k*flip,first,last,wide,paint,1.2 if paint=='hairdark' else 1.)
    model.drawn(0,comb)
    # The short hair at the nape ends in a point behind her jaw, a side.
    for side in (-1,1):
        path = smooth(smooth([p*HEAD for p in (scalp(2.35*side,6.6,.96),scalp(2.2*side,4.6,1.0),scalp(2.12*side,3.2,1.02),V((3.0*side,4.5,.9)))]))
        tress(model,path,[1.7*keyed([(0,.7),(.35,1),(.7,.66),(1,.02)],i/(len(path)-1))[0] for i in range(len(path))],'hair',.3)


# How low the bangs come, by the angle from the front: over the nose they hang lowest, and they clear the outer corner of her eye.
BROW = [(0,5.3),(.3,5.8),(.62,6.6),(.9,7.2),(1.1,7.6),(1.3,8.05),(1.45,8.5)]


def bangs(model):
    """Fine strands from the parting at her crown, over the brow, to slightly uneven points."""
    part = ball(PARTING).normalized()
    def strand(a, low, wide, out, paint, lean=0., thick=.17, sharp=.80, blunt=.03):
        end = ball(scalp(a,low)).normalized()
        path = []
        for j in range(17):
            t = j/16
            way = over(part,end,t)
            # It lies close at the crown, swells over the brow and falls plumb from there.
            path.append(shell(way,1.0+(out-1)*min(1,t*1.7)**.8)*HEAD+V((lean*max(0,t-.55)**2*5,0,0)))
        tress(model,path,[wide*keyed([(0,.10),(.18,.55),(.55,1.),(sharp,.94),((1+sharp)/2,.70),(1,blunt)],j/16)[0] for j in range(17)],paint,thick)
    # Under them lies a dark layer, so that no brow shows between two strands.
    rings = []
    for i in range(9):
        t = i/8
        ring = [shell(over(part,ball(scalp(-1.3+2.6*k/20,keyed(BROW,abs(-1.3+2.6*k/20))[0]+.55)).normalized(),.06+.94*t),1.03+.03*min(1,2*t))*HEAD for k in range(21)]
        rings.append(ring+[SKULL*HEAD+(p-SKULL*HEAD)*.96 for p in reversed(ring)])
    model.loft(rings,lambda i,j: 'hair')
    edged = lambda i,j: 'hairdark' if j in (0,3) else 'hairwine'
    for k in range(9):
        a, i = (k-4)*.315, abs(k-4)
        low = keyed(BROW,abs(a))[0]+(.0,.12,-.14,.08,-.02)[i]
        strand(a,low,1.02,1.085+.02*(k%2),edged if i>1 else 'hairwine',sharp=.84,blunt=.04)
        # A finer strand lies on some of them, and its end shows beside theirs.
        if i in (1,3):
            strand(a+.12*(1 if a>0 else -1),low-.35,.26,1.125,'hairwine',sharp=.7)
    for side in (-1,1):
        strand(1.47*side,8.35,.80,1.08,edged,sharp=.8,blunt=.04)
    # Longer loose ones ahead of her brow.
    strand(-.06,4.6,.40,1.20,'hairwine',sharp=.6)
    strand(.30,4.2,.34,1.23,'hairwine',sharp=.55)


def petal(model):
    """The small petal at each temple, where the bangs meet the lock before her ear."""
    for side in (-1,1):
        at = scalp(1.535*side,8.0,1.21)*HEAD
        out = V((side*.99,-.10,.06)).normalized()
        up = (Z-out*Z.dot(out)).normalized()
        across = up.cross(out)
        flat = Shape()
        points = rounded([(x*.72,z*.72) for x,z in ((-.12,-.70),(.46,-.46),(.70,.10),(.46,.64),(.14,.44),(-.18,.72),(-.62,.34),(-.64,-.24))])
        panel(flat,points,'sakura',cell=.5,lift=(-.1,.14))
        start = len(model.vertices)
        model.vertices += [at+across*p.x+up*p.z-out*p.y for p in flat.vertices]
        model.faces += [tuple(start+i for i in f) for f in flat.faces]
        model.colors += flat.colors


def ribbon_ear(model, root, tip, face, wide, lean):
    """A soft leaf of ribbon, folded down its middle: the fold is dark, and so is the half behind it."""
    on = (tip-root)
    long, on = on.length, on.normalized()
    out = (face-on*face.dot(on)).normalized()
    across = on.cross(out)
    flat = Shape()
    line = lambda points: rounded([(x*wide+lean*(z**2),z*long) for x,z in points])
    whole = [(-.52,0),(-.86,.16),(-1.0,.36),(-.86,.58),(-.50,.80),(-.16,.94),(0,1),(.14,.92),(.46,.74),(.84,.52),(1.0,.32),(.90,.14),(.58,0)]
    fold = [(.06,0),(-.10,.18),(-.14,.36),(-.12,.52),(-.06,.70),(.06,.54),(.16,.38),(.34,.20),(.52,0)]
    behind = [(.06,0),(-.16,0),(-.30,.18),(-.32,.38),(-.22,.58),(-.06,.70),(-.12,.52),(-.14,.36),(-.10,.18)]
    panel(flat,line(whole),'crimson',[('wine',line(behind)),('winedark',line(fold))],cell=.9,lift=(-.32,.32),back=dict(crimson='wine'))
    start = len(model.vertices)
    model.vertices += [root+across*p.x+out*(-p.y-.05*p.x*p.x)+on*p.z for p in flat.vertices]
    model.faces += [tuple(start+i for i in f) for f in flat.faces]
    model.colors += flat.colors
    # Its line thins out toward the tip, so that it stays a point.
    model.marks += [(start+i,start+i+1,.5) for i,p in enumerate(flat.vertices) if p.z>long*.84]


def gold_ribbon(model, root, way, long, wide, face, curl):
    """A gold hairpin ribbon behind the blossom: straight, and cut slantwise at its end."""
    way = way.normalized()
    out = (face-way*face.dot(way)).normalized()
    across = way.cross(out)
    rings = []
    for i in range(7):
        t = i/6
        p = root+way*(long*t)+across*(curl*t*t)
        w = wide*(.62+.50*t)
        cut = .8*max(0,t-.99)*100
        rings.append([p+across*w+way*cut*.9+out*.16,p+across*w*.1+way*cut*.45+out*.20,p-across*w+out*.16,p-across*w-out*.16,p+across*w+way*cut*.9-out*.16])
    model.loft(rings,lambda i,j: ('gold','goldlit','golddark','golddark','golddark')[j] if i else 'golddark')


ROUNDED = [(.12,0),(.30,-.34),(.52,-.54),(.74,-.56),(.90,-.42),(.99,-.22),(1.0,-.10),(.91,0),(1.0,.10),(.99,.22),(.90,.42),(.74,.56),(.52,.54),(.30,.34)]     # a petal, as akari_kit.PETAL


def flower(model):
    """The big blossom: five round petals, a gold star of stamens and a bead."""
    flat, r = Shape(), 3.85
    whole = [(r*q*cos(radians(90+72*k)+d),r*q*sin(radians(90+72*k)+d)) for k in range(5) for q,d in ROUNDED[1:]]
    panel(flat,whole,'sakura',blossom(0,0,r*.8,90)[5:10],cell=.8,lift=(-.18,.26),back=dict(sakura='sakuradeep'))
    def fine():
        for k in range(5):
            a = radians(90+72*k)
            for d in (0,):
                p = [(r*q*cos(a+d),r*q*sin(a+d)) for q in (.10,.22,.34)]
                stroke(flat,p,[.13,.12,.10],'gold',lift=.30,thick=.16)
                panel(flat,disc(p[-1][0],p[-1][1],.27,8),'pollen',cell=.5,lift=(.3,.52))
            a += radians(36)
            # The line where two petals meet.
            stroke(flat,[(r*q*cos(a),r*q*sin(a)) for q in (.16,.40,.62)],[.07,.13,.10],'seam',lift=.27,thick=.05)
    flat.drawn(0,fine)
    flat.profile(V((0,-.42,0)),X,Z,[(-.3,.66,.66),(.15,.62,.62),(.42,.34,.34)],['gold','goldlit'],n=12)
    up = (Z-FACING*Z.dot(FACING)).normalized()
    side = up.cross(FACING)
    start = len(model.vertices)
    for p in flat.vertices:
        far = sqrt(p.x*p.x+p.z*p.z)/r
        model.vertices.append((FLOWER+side*p.x+up*p.z+FACING*(-p.y+.95*far**2-.2))*HEAD)
    model.faces += [tuple(start+i for i in f) for f in flat.faces]
    model.colors += flat.colors
    model.marks += [(a+start,b+start,w) for a,b,w in flat.marks]


def hair():
    model = Shape()
    cap(model)
    bangs(model)
    petal(model)
    # A crimson cord round the root of the tail.
    deep = OUT.cross(X)
    model.profile(TIE*HEAD,X,deep,[(-1.2,2.7,2.7),(-.2,2.1,2.1),(-.1,2.45,2.45),(.55,2.5,2.5),(.65,2.1,2.1),(1.3,1.9,1.9)],['hair','crimson','crimson','crimson','hair'],n=20)
    # The near ear leans back and the far one ahead, as the painting has them, and both stand out to their sides.
    ribbon_ear(model,V((-2.6,4.6,14.0))*HEAD,V((-4.6,8.5,22.0))*HEAD,V((-.85,-.5,.2)),1.8,.0)
    ribbon_ear(model,V((2.4,-.4,14.3))*HEAD,V((4.4,-2.7,21.6))*HEAD,V((-.8,-.55,.2)),1.8,.0)
    flower(model)
    return model


# The gold ribbons behind the blossom: where each begins, the way it goes, half its breadth, and how it bends.
GOLD = ((FLOWER+V((1.1,1.4,.9)),V((-.10,.95,.31)).normalized(),.72,-.3),(FLOWER+V((1.4,.8,2.2)),V((-.10,.66,.75)).normalized(),.66,.3))
RIBBON = 9.2


# ---- the drawing of the tail ------------------------------------------------------------------------------------------
# Points of the painting (its head three times enlarged), where the tail streams to the right and down is down.
PIXEL = 1/26.                       # mm for each of them
LINE = [(465,300),(530,264),(600,250),(680,260),(760,295),(850,355),(940,430),(1030,510),(1130,595),(1240,680),(1360,760),(1480,830),(1600,897),(1730,970)]       # its middle, from the tie to the farthest point
FINE = 53                           # points of the line a drawing is laid along
SOFT = .075                         # how far along it, of its length, a bend is spread over the breadth of the hair

# (paint, layer toward us, how light it is: 0 follows the slack cord, 1 the stiff one, which wave stirs it, upper edge, lower edge, from which point on each edge has ink)
LOCKS = (
    # the body, which lies under all of them
    ('hair',1,.5,None,[(465,285),(505,215),(560,150),(640,108),(740,100),(850,120),(950,158),(1040,196),(1130,235),(1215,285)],
                      [(465,308),(530,312),(610,338),(690,392),(755,475),(800,570),(850,660),(910,712),(1020,742),(1180,740)],None,None),
    # the point that hangs from under the farthest one
    ('hair',0,.25,4,[(1420,680),(1500,760),(1545,820),(1552,880),(1543,945),(1518,1012),(1475,1077)],[(1330,700),(1420,760),(1468,815),(1494,880),(1503,945),(1497,1005),(1475,1077)],2,1),
    # the farthest
    ('hair',2,.45,1,[(800,200),(1000,300),(1180,390),(1290,447),(1370,520),(1445,598),(1512,678),(1580,745),(1640,815),(1690,890),(1730,970)],
                    [(800,480),(950,610),(1080,700),(1176,752),(1260,776),(1360,797),(1470,817),(1548,838),(1620,875),(1682,922),(1730,970)],2,3),
    ('hair',3,.30,3,[(900,440),(1040,590),(1180,740),(1290,893),(1330,960),(1353,1030),(1367,1106)],[(800,560),(880,640),(947,683),(1010,745),(1085,808),(1165,875),(1240,938),(1300,998),(1340,1055),(1367,1106)],3,2),
    ('hair',4,.55,2,[(860,360),(980,480),(1080,620),(1175,752),(1240,820),(1312,882),(1398,939)],[(840,460),(960,620),(1070,755),(1160,830),(1235,872),(1310,902),(1398,939)],3,4),
    # the lowest, whose outer line is the under side of the whole tail
    ('hair',5,.15,5,[(465,296),(600,295),(740,350),(830,450),(900,580),(947,683),(966,745),(1002,818),(1052,892),(1098,944),(1132,979)],
                    [(465,315),(540,319),(615,345),(685,395),(745,460),(778,540),(808,625),(848,705),(895,778),(950,850),(1010,912),(1072,956),(1132,979)],5,0),
    ('hair',3,.75,1,[(800,140),(960,180),(1100,225),(1210,276),(1300,336),(1400,382),(1470,411),(1525,438),(1580,470),(1624,508),(1660,551)],
                    [(800,260),(960,330),(1130,395),(1290,447),(1400,464),(1490,477),(1560,497),(1618,524),(1660,551)],3,3),
    # the top one, whose outer line is the arch, and which ends in a loose curl
    ('hair',13,.95,0,[(465,275),(500,205),(552,130),(610,92),(690,75),(770,82),(850,99),(930,130),(1015,170),(1110,188),(1210,206),(1300,232),(1380,274),(1445,330),(1492,390),(1519,450),(1526,500),(1514,548),(1488,585),(1452,616)],
                     [(465,290),(520,232),(600,178),(700,158),(800,162),(900,182),(1000,205),(1110,238),(1212,276),(1300,298),(1375,334),(1432,378),(1468,420),(1486,465),(1490,510),(1479,552),(1462,584),(1441,612)],0,8),
)
LIGHTS = (
    ('hairwine',7,.70,1,[(745,150),(900,173),(1050,220),(1200,274),(1310,340),(1400,386),(1500,430)],[(745,150),(880,215),(1000,255),(1110,292),(1240,342),(1380,396),(1500,430)]),
    ('hairwine',7,.55,1,[(560,205),(700,169),(850,200),(960,245),(1060,300),(1160,364),(1245,428),(1300,482)],[(560,205),(680,192),(750,218),(870,264),(960,316),(1060,378),(1160,424),(1245,466),(1300,482)]),
    ('hairwine',7,.50,2,[(660,246),(750,275),(830,320),(910,382),(985,455),(1050,545),(1110,650),(1182,760)],[(660,246),(745,302),(820,367),(885,445),(950,530),(1020,620),(1100,700),(1182,760)]),
    ('hairwine',7,.15,5,[(765,408),(832,492),(885,580),(906,655),(928,740),(960,820)],[(765,408),(800,500),(830,575),(862,682),(905,762),(960,820)]),
    ('hairwine',7,.45,1,[(1365,668),(1450,704),(1530,758),(1610,820)],[(1365,668),(1440,722),(1520,778),(1610,820)]),
    ('hairlit',9,.45,1,[(640,206),(760,228),(850,268),(940,332),(1030,412),(1100,466),(1175,508),(1300,565),(1400,620),(1500,688),(1605,782)],
                       [(640,206),(760,258),(850,306),(955,383),(1050,452),(1110,508),(1185,572),(1270,626),(1385,668),(1500,728),(1605,782)]),
    ('hairlit',9,.55,2,[(890,478),(970,568),(1050,650),(1120,722),(1200,802),(1290,876),(1390,935)],[(890,478),(950,592),(1003,692),(1082,772),(1165,832),(1260,886),(1390,935)]),
)
# The dark lines between the locks: (layer, how light, wave, path, breadth).
LINES = (
    (11,.50,1,[(655,236),(760,268),(860,316),(960,392),(1060,466),(1150,545)],5),
    (11,.70,1,[(800,164),(920,180),(1040,206),(1130,240),(1214,277)],6),
    (11,.60,1,[(880,262),(980,304),(1080,360),(1180,408),(1292,449)],6),
    (11,.50,2,[(880,356),(990,470),(1090,610),(1177,754)],5),
    (11,.35,5,[(800,408),(870,500),(915,600),(949,686)],5),
    (11,.40,3,[(1110,760),(1210,820),(1292,895)],4),
    (14,.95,0,[(560,170),(660,128),(780,124),(900,150),(1010,186),(1130,212),(1260,244)],4),
)
WAVES = ((.31,0.,1.),(.27,1.3,.8),(.33,2.4,.7),(.29,3.5,.8),(.36,4.4,1.1),(.25,5.2,.9))      # of the loose ends: how fast, where it begins, how far


def through(points, count):
    """count points evenly along a smooth curve through these."""
    p = np.array(points,float)
    knots = np.concatenate([[0],np.cumsum(np.sqrt(np.linalg.norm(np.diff(p,axis=0),axis=1)))])
    p = np.vstack([p[:1]*2-p[1:2],p,p[-1:]*2-p[-2:-1]])
    knots = np.concatenate([[knots[0]*2-knots[1]],knots,[knots[-1]*2-knots[-2]]])
    out = []
    for i in range(1,len(p)-2):
        a, b, c, d = knots[i-1:i+3]
        for t in np.linspace(b,c,12,endpoint=False):
            u = [(k1-t)/(k1-k0)*q0+(t-k0)/(k1-k0)*q1 for k0,k1,q0,q1 in ((a,b,p[i-1],p[i]),(b,c,p[i],p[i+1]),(c,d,p[i+1],p[i+2]))]
            v = (c-t)/(c-a)*u[0]+(t-a)/(c-a)*u[1], (d-t)/(d-b)*u[1]+(t-b)/(d-b)*u[2]
            out.append((c-t)/(c-b)*v[0]+(t-b)/(c-b)*v[1])
    out = np.array(out+[p[-2]])
    far = np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(out,axis=0),axis=1))])
    return np.stack([np.interp(np.linspace(0,far[-1],count),far,out[:,k]) for k in (0,1)],1)


def ease(a, b, t):
    t = np.clip((t-a)/(b-a),0,1)
    return t*t*(3-2*t)


SPREAD = np.array([[np.exp(-((i/(FINE-1)-(j+.5)/(FINE-1))/SOFT)**2) for j in range(FINE-1)] for i in range(FINE)])
SPREAD /= SPREAD.sum(1,keepdims=True)


def headings(line):
    """Which way a line in the picture (points of y, z) goes at each point, with its bends spread out."""
    way = SPREAD@np.diff(line,axis=0)
    return way/np.maximum(1e-6,np.linalg.norm(way,axis=1,keepdims=True))


REST = (through(LINE,FINE)-np.array(LINE[0]))*(PIXEL,-PIXEL)
LONG = float(np.linalg.norm(np.diff(REST,axis=0),axis=1).sum())
CALM = [((i+.5)/(FINE-1),degrees(atan2(b[1]-a[1],b[0]-a[0]))) for i,(a,b) in enumerate(zip(REST,REST[1:]))]        # its slope, degrees up from straight behind her


class Drawn:
    """The tail as it is painted: a flat model, and for each of its points how far along the line it lies and how far to the upper side of it."""
    def __init__(self):
        self.model = model = Shape()
        flat, lift, wave, light = [], [], [], []
        def strip(paint, layer, lightness, stir, upper, lower, inks, thick, count):
            a, b = through(upper,count), through(lower,count)
            wide = np.linalg.norm(a-b,axis=1)
            cells = max(2,min(9,int(wide.max()/45)+2))
            rings, n, start = [], count, len(model.vertices)
            for i in range(n):
                inset = min(.30,.14/PIXEL/max(1.,wide[i]))
                f = np.concatenate([[0],np.linspace(inset,1-inset,cells),[1],np.linspace(1-inset,inset,cells)])
                h = np.concatenate([[0],np.full(cells,thick),[0],np.full(cells,-thick)])*min(1,wide[i]*PIXEL*1.5)
                p = a[i]+(b[i]-a[i])*f[:,None]
                flat.extend(p)
                lift.extend(layer*.2+h)
                rings.append([V((-u,q[0]*PIXEL,-q[1]*PIXEL)) for q,u in zip(p,h)])
            size = len(rings[0])
            model.loft(rings,lambda i,j: paint)
            wave.extend([-1 if stir is None else stir]*n*size)
            light.extend([lightness]*n*size)
            # Ink only where an edge is the edge of the tail.
            for i in range(n):
                share = [0. if s is None else 1. if s==0 else round(float(ease(-.03,.05,i/(n-1)-s)),1) for s in inks]
                fine = 1-.75*float(ease(.84,1,i/(n-1)))         # toward its point the line thins out with the lock
                share = [round(s*fine,1) for s in share]
                whole = max(share) if i/(n-1)>.94 else 0
                for j in range(size):
                    f = j/(cells+1) if j<=cells+1 else (size-j)/(cells+1)
                    w = share[0] if f<.34 else share[1] if f>.66 else whole
                    model.marks.append((start+i*size+j,start+i*size+j+1,w))
        def where(points, k):
            """How far along an edge its point k lies, of 1."""
            if not k:
                return k
            p, q = through(points,400), np.array(points[k],float)
            return float(np.linalg.norm(p-q,axis=1).argmin()/399)
        for paint,layer,lightness,stir,upper,lower,first,second in LOCKS:
            strip(paint,layer,lightness,stir,upper,lower,(where(upper,first),where(lower,second)),.16,46)
        for paint,layer,lightness,stir,upper,lower in LIGHTS:
            strip(paint,layer,lightness,stir,upper,lower,(None,None),.06,34)
        for layer,lightness,stir,path,breadth in LINES:
            p = through(path,26)
            way = np.gradient(p,axis=0)
            aside = np.stack([way[:,1],-way[:,0]],1)/np.linalg.norm(way,axis=1,keepdims=True)*(breadth*np.linspace(.12,1,26)**.7)[:,None]
            strip('hairdark',layer,lightness,stir,p+aside*.5,p-aside*.5,(None,None),.05,26)
        spots = (np.array(flat)-np.array(LINE[0]))*(PIXEL,-PIXEL)
        self.lift, self.wave, light = np.array(lift), np.array(wave), np.array(light)
        # The place along the line that each point stands square to.
        t = np.linspace(0,1,401)
        fine = lambda run: np.stack([np.interp(t,np.linspace(0,1,FINE),run[:,k]) for k in (0,1)],1)
        line, way = fine(REST), fine(headings(REST))
        off = spots[:,None]-line[None]
        askew, far = np.abs((off*way[None]).sum(2)), np.linalg.norm(off,axis=2)
        best = (askew*3+far*.25).argmin(1)
        k = np.arange(len(spots))
        slip = (off[k,best]*way[best]).sum(1)/LONG
        self.along = np.clip(t[best]+slip,0,1.02)
        self.aside = (off[k,best]*np.stack([-way[best,1],way[best,0]],1)).sum(1)
        u = np.clip(self.along,0,.9999)*(FINE-1)
        self.at = u.astype(int)
        self.part = (self.along*(FINE-1)-self.at)[:,None]
        self.slack = .5+(1-light-.5)*ease(.28,.95,self.along)
        self.loose = ease(.35,1.,self.along)*(self.wave>=0)
        self.wave = np.maximum(0,self.wave)

    def read(self, run):
        """A run of values along the line, at every point of the tail."""
        run = run if run.ndim>1 else run[:,None]
        return run[self.at]*(1-self.part)+run[self.at+1]*self.part


TASSEL = [0,.9,1.8,2.7,4.3,6.6,8.7]        # the knots of its chain, mm under the blossom


class Hair:
    """Mixin of AkariCostume, by way of Head: what of her hair moves."""
    drawn = None

    def ponytail(self, frame, travel, speed, spin, draw, q, base):
        """A stiff cord and a slack one lead out of the tie, over and back. The drawing of the tail is bent along them: its body between the two, its light locks
        with the stiff one and its heavy ones, which come after, with the slack one."""
        root = base+q@((TIE+OUT*.9)*HEAD)
        up, back, side = q@Z, q@Y, q@X
        flat = self.astern(back,up)
        hang = min(1,max(0,(up.z-.1)/.5))
        s = min(1,abs(self.strength))
        links, low = 13, 1.2+1.4*(1-hang)
        step = LONG/links
        bodies = [(self.position('Spine1')+travel,self.position('Neck')+travel,6.4),(self.position('LeftArm')+travel,self.position('RightArm')+travel,3.6),
                  (base+q@V((0,.4,3))+travel,base+q@V((0,.2,8.5))+travel,5.6)]
        # It leaves the tie the way it is tied. When she lies on it, it is pressed out over the deck.
        pressed = (1-hang)*(1-float(ease(5,16,root.z)))
        leaves = (q@OUT).lerp(flat,pressed).normalized()
        cords = []
        for c,(name,stiff,drag,weight) in enumerate((('Hair',.14,.83,.02),('Hair slack',.075,.875,.035))):
            guide, last = [root+travel], leaves
            for i in range(links):
                t = (i+.5)/links
                calm = (keyed(CALM,t)[0]-9*min(1,t*4))*hang+(19*sin(7.4*t+.8)-6)*(1-hang)
                storm = keyed([(0,34),(.10,22),(.25,6),(.6,-9),(1,-4)],t)[0]
                angle = calm+(storm-calm)*s**.8+degrees(self.flutter)*.5*(.15+t)*self.wave(frame,.3,-5*t-c*.5)+28*speed*t+14*spin*t
                a = radians(angle)
                world, own = flat*cos(a)+Z*sin(a), back*cos(a)+up*sin(a)
                aim = own.lerp(world,min(1,.25+1.6*t)).normalized()
                most, far = radians(24 if i==0 else 28), last.angle(aim)
                if far>most:
                    aim = last.slerp(aim,most/far,aim)
                last = aim
                guide.append(guide[-1]+aim*step)
            strand = self.solve(name,guide,V((0,.02+.12*speed,-weight+.10*spin)),stiff,drag,bodies,low)
            strand = supple(strand,leaves,20,25,step,low)
            if not self.tween:
                self.chains[name].p[:] = [p.copy() for p in strand]
            cords.append(np.array([tuple(p) for p in smooth(smooth([p-travel for p in strand]))]))
        turn, stir = self.stirred(frame,cords,side)
        if not draw:
            return
        self.gold(q,base)
        if self.drawn is None:
            Hair.drawn = Drawn()
            # What is painted on her hair keeps its tone, whichever way it faces.
            for name in ('hairwine','hairlit','hairdark'):
                ramp = next(n for n in self.materials[self.paint[name]].node_tree.nodes if n.type=='VALTORGB')
                ramp.color_ramp.elements[0].color = (1,1,1,1)
        tail = self.drawn
        stiff, slack = (self.laid(cord,low) for cord in cords)
        seen = self.whipped((stiff+slack)/2) if up.z>.6 else None
        if seen:
            stiff, slack = (self.unwound(cord,seen) for cord in (stiff,slack))
        apart = slack-stiff
        far = np.linalg.norm(apart,axis=1,keepdims=True)
        apart *= np.minimum(1,7./np.maximum(1e-6,far))
        middle = stiff+apart*.5
        way = headings(middle[:,1:])
        # The side of it that is its upper one. Seen as she turns round, it is never narrower than a lock is thick.
        broad = max(.72,abs(turn))*(1 if turn>=0 else -1)
        if seen:
            broad = max(.86,abs(turn))*(1 if seen>0 else -1)
        upper = np.stack([-way[:,1],way[:,0]],1)*broad
        p = tail.read(stiff)+tail.read(apart)*tail.slack[:,None]
        off = tail.read(upper)*(tail.aside+stir[tail.wave]*tail.loose)[:,None]+tail.read(way)*(np.maximum(0,tail.along-1)*LONG)[:,None]
        # Near the deck it settles: what would hang into it is pressed flat, and what stands over it sinks.
        room = p[:,2]-low
        down = np.clip((room+.9)/11.5,.04,1)
        off[:,1] *= np.where(off[:,1]<0,down,.70+.30*ease(0,12,room))
        points = np.empty_like(p)
        points[:,1:] = p[:,1:]+off
        # Ends that hang down onto it slide away along it, the way the tail goes.
        points[:,1] += np.maximum(0,1.8-points[:,2])*np.tanh((middle[-1,1]-middle[0,1])/4)
        if seen:
            points[:,1] = root.y+(points[:,1]-root.y)*abs(seen)
        # It is one flat drawing, so it lies at one depth: there is no tilt that could change its tone.
        # Only when she turns her back to us does it come out before her ribbons.
        nearest = .6-26*max(0,-back.x)
        deep = max(nearest,float((middle[:,0]-root.x)[4:].mean()))
        if seen and back.x<-.3:
            deep = min(deep,-6.)           # the back of her head is toward us, and the tail before its tie
        points[:,0] = root.x+deep-tail.lift
        self.lay('Ponytail','Head',self.on_deck(points),tail.model)

    @staticmethod
    def whipped(cord):
        """When she spins round on the spot the tail swings through the line we look along, and bent round that it would wind up in the picture like a snail's shell.
        Then it is drawn as one sweep, foreshortened. Returns how long it is seen, of 1, less than 0 to our right, or None while it lies well in the picture."""
        step = np.diff(cord,axis=0)
        short = np.linalg.norm(step[:,1:],axis=1).sum()/np.linalg.norm(step,axis=1).sum()
        level = np.hypot(step[:,0],step[:,1])
        turned = np.unwrap(np.arctan2(step[:,1],step[:,0]))
        wound = abs(turned[-8:].mean()-turned[:8].mean())
        if short>=.62 and wound*(1-short)<=.42:
            return None
        # It goes the way its root goes: the ends come after.
        lead = (1-np.linspace(0,1,len(step)))**1.3
        share = float((lead*step[:,1]).sum()/(lead*level).sum())
        return max(.45,abs(share))*(1 if share>=0 else -1)

    @staticmethod
    def unwound(cord, seen):
        """A cord with its sweep round her taken out: it goes one way in the picture, in one arc, about as high as it was."""
        out = cord.copy()
        level = np.hypot(*np.diff(cord[:,:2],axis=0).T)
        out[1:,1] = cord[0,1]+np.cumsum(level)*(1 if seen>0 else -1)
        t = np.linspace(0,1,len(cord))
        bow = np.stack([t,t*t],1)
        arc = bow@np.linalg.lstsq(bow,cord[:,2]-cord[0,2],rcond=None)[0]
        out[:,2] += (cord[0,2]+arc-out[:,2])*.8
        return out

    @staticmethod
    def laid(cord, low):
        """What lies on the deck lies along the picture and not into it, or its ends would be cut off short."""
        step = np.diff(cord,axis=0)
        level = np.hypot(step[:,0],step[:,1])
        goes = np.tanh((cord[-1,1]-cord[0,1])/2.5)
        down = 1-ease(low+.6,low+5,(cord[1:,2]+cord[:-1,2])/2)
        step[:,1] += (goes*level-step[:,1])*down*.9
        return np.concatenate([cord[:1],cord[:1]+np.cumsum(step,axis=0)])

    def gold(self, q, base):
        """The two ribbons behind the blossom, stiff on her head, but for the deck: that turns their ends up."""
        both = Shape()
        for root,way,wide,curl in GOLD:
            p, on = base+q@(root*HEAD), q@way
            least = (1.3-p.z)/RIBBON
            if on.z<least:
                level = V((on.x,on.y,0))
                level = level.normalized() if level.length>.05 else Y
                least = max(-.98,min(.98,least))
                on = level*sqrt(1-least*least)+Z*least
            gold_ribbon(both,p,on,RIBBON,wide,q@V((-1,0,.1)),curl)
        self.lay('Hair ribbons','Head',self.on_deck(np.array([tuple(p) for p in both.vertices])),both)

    def stirred(self, frame, cords, side):
        """Which way round the tail is drawn, from 1 to -1, and how far each of its loose ends is off its place, mm. They change step by step as the cords do, and are
        kept with them."""
        if self.tween:
            before, after, part = self.tween
            a, b = before['chains']['Hair loose'], after['chains']['Hair loose']
            kept = [v for p,r in zip(a[1:],b[1:]) for v in p.lerp(r,part)]
            return kept[0], np.array(kept[3:])
        mean = (cords[0]+cords[1])/2
        lies = mean[-1]-mean[0]
        toward = float(lies[1]/max(1e-6,np.linalg.norm(lies)))+.6*side.x
        size = 1.1+9*self.flutter
        now = [size*far*self.wave(frame,rate,phase) for rate,phase,far in WAVES]
        if 'Hair loose' not in self.chains:
            chain = self.chains['Hair loose'] = Chain(3,1.,0,0)
            turn = 1. if toward>=0 else -1.
        else:
            chain = self.chains['Hair loose']
            turn = chain.p[1].x
            aim = 1. if toward>(.25 if turn<0 else -.25) else -1.
            turn += max(-.34,min(.34,aim-turn))
        chain.p = [V(),V((turn,0,0)),V(now[:3]),V(now[3:])]
        return turn, np.array(now)

    # ---- what hangs ----
    @staticmethod
    def before_ear(p, q, base, flip):
        """A point of a side lock, however it is swung about: never ahead over her eye, and never inside her cheek."""
        o = (q.inverted()@(p-base))/HEAD
        o.y = max(o.y,-.1-1.6*max(0,min(1,(5-o.z)/3.5)))
        up, deep = (o.z-SKULL.z)/ROUND.z, (o.y-SKULL.y)/ROUND.y
        least = ROUND.x*1.05*sqrt(max(0,1-up*up-deep*deep))
        o.x = flip*max(o.x*flip,least)
        return base+q@(o*HEAD)

    def sidelocks(self, travel, speed, draw, q, base):
        """A long lock before each ear, from the parting over her temple down to her collar, where it ends in a point."""
        part = ball(PARTING).normalized()
        for name,flip,long in (('right',-1,1.),('left',1,.94)):
            temple = ball(scalp(1.66*flip,8.4)).normalized()
            comb = [shell(over(part,temple,t),1.03+.07*min(1,2*t))*HEAD for t in (.12,.42,.72,1.)]
            spots = [comb[-1],scalp(1.75*flip,6.2,1.09)*HEAD,scalp(1.80*flip,4.0,1.10)*HEAD]
            tip = spots[-1]+V((-1.1*flip,-.2,-4.1*long))
            guide = [base+travel+q@p for p in [*spots,spots[-1].lerp(tip,.5)+V((.1*flip,0,0)),tip]]
            path = self.solve('Sidelock '+name,guide,V((0,.05+speed*.2,0)),.45,.62)
            if draw:
                # It is held to her temple, and gives way only by half.
                path = [g.lerp(p,.12+.10*i) for i,(g,p) in enumerate(zip(guide,path))]
                lock = Shape()
                fine = smooth(smooth([base+q@p for p in comb[:-1]]+[self.before_ear(p-travel,q,base,flip) for p in path]))
                n = len(fine)
                widths = [1.12*keyed([(0,.10),(.14,.55),(.28,.96),(.38,1.),(.52,.84),(.70,.52),(.86,.24),(1,.02)],i/(n-1))[0] for i in range(n)]
                out = q@V((flip,-.25,0)).normalized()
                leaf(lock,fine,widths,q@V((.25*flip,1,.12)),'hairwine',.26)
                def crease():
                    m = [p+out*(w*.27+.06)+q@Y*(w*.34) for p,w in zip(fine,widths)]
                    leaf(lock,m[int(n*.34):int(n*.93)],[.16*sin(pi*(.05+.9*i/(int(n*.93)-int(n*.34)-1))) for i in range(int(n*.93)-int(n*.34))],q@Y,'hairdark',.3)
                lock.marks += [(8*i,8*i+8,round(max(.2,min(1,(1-i/(n-1))*5.5)),1)) for i in range(int(n*.8),n)]
                lock.drawn(0,crease)
                self.lay('Sidelock '+name,'Head',self.on_deck(np.array([tuple(p) for p in lock.vertices])),lock)

    def tassel(self, frame, travel, speed, spin, draw, q, base):
        """Two gold beads, a gold bell and a pink tassel on a chain under the blossom. It hangs plumb, and swings after her."""
        top = base+q@((FLOWER+FACING*.5+V((0,0,-3.5)))*HEAD)
        down = (-Z).lerp(q@-Z,.15).normalized()
        lean = Y*(self.lean*.5+self.flutter*.5*self.wave(frame,.4,.8))
        long = TASSEL[-1]
        guide = [top+travel+(down+lean*(d/8)).normalized()*d for d in (long*i/6 for i in range(7))]
        head = [(base+q@V((0,.2,2))+travel,base+q@V((0,.2,8))+travel,5.4)]
        path = self.solve('Hair tassel',guide,V((0,.05+.3*speed,-.10+.1*spin)),.10,.80,head,1.7)
        if not draw:
            return
        # A tassel swings as one: it does not fold up. And it never comes ahead over her face.
        out = path[2]-path[0]
        path = supple(path,out.normalized() if out.length>.3 else -Z,30,13,long/6,1.7)
        ahead, hung = -(q@Y), [path[0]]
        for a,b in zip(path,path[1:]):
            step, size = b-a, (b-a).length
            step -= ahead*max(0,step.dot(ahead)-.42*size)
            step.x *= .45           # nor does it point straight at us
            hung.append(hung[-1]+step.normalized()*size)
        path = [sample(hung,d/long)-travel for d in TASSEL]
        # Toward us, clear of the hair and the shoulder.
        near = q@X*-1.0
        p = [a+near*.6 for a in path]
        solid = Shape()
        solid.cord([p[0],p[1]],.22,'golddark',n=6)
        def strung(a, b, stations, tones, n=14):
            on = (b-a).normalized()
            u = (q@Y-on*on.dot(q@Y)).normalized()
            v = on.cross(u)
            long = (b-a).length
            solid.profile(a,u,v,[(h*long,w,w) for h,w in stations],tones,n=n)
        ball = [(.0,.25),(.12,.62),(.35,.92),(.62,.92),(.88,.60),(1.0,.25)]
        strung(p[1]-(p[2]-p[1])*.25,p[2]+(p[2]-p[1])*.2,ball,['gold','goldlit','gold','gold','golddark'])
        strung(p[2]+(p[3]-p[2])*.1,p[3]+(p[3]-p[2])*.05,[(h,w*.76) for h,w in ball],['gold','goldlit','gold','gold','golddark'])
        strung(p[3],p[4],[(0,.40),(.25,.62),(.85,1.02),(1.0,1.02),(1.01,.8)],['goldlit','gold','golddark','golddark'])
        # The threads: a pleated bell that opens downward.
        rings, m = [], 15
        ends = [(p[4],.92),(p[4].lerp(p[5],.5),1.10),(p[5],1.28),(p[5].lerp(p[6],.6),1.46),(p[6],1.60),(p[6]-(p[6]-p[5])*.12,.5)]
        for i,(c,w) in enumerate(ends):
            on = (p[6]-p[4]).normalized()
            u = (q@Y-on*on.dot(q@Y)).normalized()
            v = on.cross(u)
            rings.append([c+(u*cos(tau*k/m)+v*sin(tau*k/m))*(w*(.86 if k%5==0 else 1)) for k in range(m)])
        solid.loft(rings,lambda i,j: 'winedark' if j%5==0 else 'crimson' if j%5==4 else 'pink')
        self.lay('Hair tassel','Head',self.on_deck(np.array([tuple(p) for p in solid.vertices])),solid)
