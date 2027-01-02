"""The head of Corrupted Rem: a face that is all black with two white eyes, the headband with its crescent and its knot, and the spikes of his hair. Needs Blender.

Traced from the head on hollow-rem-parts.png, drawn four times as large from its corner (15, 5): every number pair here is a pixel of that, with the middle of his skull at MIDDLE.
Side to side it is ours, after hollow-rem-front.png and the back view. The pictures agree on all but two things, and both are settled by the way he looks:
  the crescent is in the middle of his brow from ahead, and on the near side of it from beside (crescent_at)
  the knot of the headband is over his ear from beside, and at the back of his head from behind (knot_at)
"""
from math import atan2, cos, degrees, pi, radians, sin, tau
import numpy as np
from mathutils import Vector as V
from costume import X, Y, Z
from characters.kuroe_parts import leaf
from characters.raikon_parts import Shape, catmull

PX = .0190                      # mm to a pixel of that drawing
MIDDLE = (560,560)
ahead = lambda x: (x-MIDDLE[0])*PX
up = lambda y: (MIDDLE[1]-y)*PX
at = lambda x, y, side=0.: V((side,-ahead(x),up(y)))

# height of a row, his face and the back of his head in it, and half his breadth, mm
ROWS = [(922,752,600,1.0),(908,770,560,1.7),(880,774,500,2.5),(852,784,450,3.1),(836,798,430,3.35),(818,795,410,3.55),(800,812,395,3.75),(784,822,385,3.9),(764,838,372,4.05),(735,826,355,4.2),(700,812,335,4.3),
        (672,812,325,4.35),(640,826,315,4.4),(580,838,303,4.5),(520,832,310,4.5),(450,800,345,4.1),(390,740,400,3.3),(350,650,490,1.9)]
NOSE = [(700,0),(735,8),(764,16),(784,8),(800,0)]
SIDES_ = [0,.12,.26,.42,.6,.8,1.,1.2,1.4,1.6,1.85,2.1,2.4,2.75,pi]
SIDES_ = SIDES_+[-a for a in SIDES_[-2:0:-1]]


def skin(a, y, lift=0.):
    """A point of his head, a radians round from ahead (his left is plus), at the height y of the drawing."""
    rows = ROWS[::-1]
    front, back, wide = (float(np.interp(y,[r[0] for r in rows],[r[k] for r in rows])) for k in (1,2,3))
    f, b = ahead(front), ahead(back)
    middle, deep = (f+b)/2, (f-b)/2
    c, s = cos(a), sin(a)
    square = (abs(c)**2.3+abs(s)**2.3)**(-1/2.3)
    return V(((wide+lift)*s*square,-(middle+(deep+lift)*c*square),up(y)))


def face():
    """The black head, and the two eyes. They are no lights of the scene: one flat tone each."""
    head, eyes = Shape(), Shape()
    rings = []
    for y,*_ in ROWS:
        out = np.interp(y,[n[0] for n in NOSE],[n[1] for n in NOSE])*PX
        rings.append([skin(a,y)+V((0,-out*max(0,1-abs(a)/.3) if abs(a)<.3 else 0,0)) for a in SIDES_])
    head.loft(rings,lambda i,j: 'face')
    for side in (-1,1):
        # his eye, a slit that falls toward the nose: degrees round from ahead, height
        shape = [(56,646),(44,655),(31,668),(22,677),(21,694),(25,706),(36,698),(47,679)]
        ring = [skin(radians(a)*side,y,.10) for a,y in shape]
        eyes.loft([ring,[p+V((side*.02,-.03,0)) for p in ring]],lambda i,j: 'white')
    return head, eyes


BAND = lambda a: (float(np.interp(abs(a),[0,.9,1.9,pi],[586,583,592,618])),float(np.interp(abs(a),[0,1.2,2.,pi],[56,44,34,36])))      # middle of the band, and half its breadth


def band():
    s = Shape()
    rings = []
    for k in range(48):
        a = tau*k/48-pi
        y, w = BAND(a)
        rings.append([skin(a,y+w,.10),skin(a,y+w*.86,.42),skin(a,y+w*.2,.50),skin(a,y-w*.3,.52),skin(a,y-w*.86,.44),skin(a,y-w,.10)])
    s.loft(rings,lambda i,j: ('violet','violet','violet','violet','violet','violet')[j],loop=True)
    def folds():
        for side in (-1,1):
            for a0,a1,y0,y1 in ((.75,1.35,606,598),(1.2,1.75,566,578),(2.0,2.7,602,622),(2.1,2.9,586,604)):
                path = [skin(side*(a0+(a1-a0)*t),y0+(y1-y0)*t,.56) for t in np.linspace(0,1,7)]
                leaf(s,path,[.02,.07,.10,.10,.08,.05,.02],Z,'violetdark',.25)
    s.drawn(0,folds)
    return s


def crescent():
    """The moon on the band, standing ahead at x 0: turned to where it belongs by the costume."""
    s = Shape()
    outer = [(-.02+.66*cos(t),.66*sin(t)) for t in np.linspace(radians(62),radians(312),16)]
    inner = [(.20+.52*cos(t),.06+.52*sin(t)) for t in np.linspace(radians(78),radians(288),16)]
    return outer, inner


def knot():
    """A round boss of cloth, flat on the band: +X out of his head."""
    s = Shape()
    s.profile(V(),Y,Z,[(-.3,.8,.8),(.42,.90,.90),(.62,.74,.74),(.68,.3,.3)],lambda i,j: 'violet',n=18)
    def mark():
        leaf(s,[V((.70,.05,.28)),V((.72,-.12,.05)),V((.70,.02,-.2))],[.03,.09,.03],Y,'violetdark',.3)
    s.drawn(0,mark)
    return s


# ---- hair ----------------------------------------------------------------------------------------------------------
# path root to tip with a side for each point (mm), half breadth in pixels, and whether its upper edge is violet. Both sides have those marked 'both'.
TUFTS = [
    (((620,345,.5),(700,278,.5),(790,236,.8),(905,226,1.)),30,1,''),
    (((650,380,1.),(770,330,2.4),(880,322,4.0),(990,346,5.2)),30,1,'both'),
    (((690,400,.4),(830,388,.6),(955,430,1.),(1050,528,1.2)),33,1,''),
    (((700,420,2.2),(870,436,3.8),(965,530,5.2),(992,630,6.0),(978,720,6.3)),31,1,'both'),
    (((690,440,2.6),(830,490,3.8),(896,610,4.6),(884,762,5.0)),27,0,'both'),
    (((700,420,.8),(850,446,1.6),(925,560,2.4),(930,690,2.9)),28,0,''),
    (((760,410,3.4),(716,500,5.0),(680,590,5.9),(651,672,6.5)),30,0,'both'),          # before his temple, over the band
    # out to both sides of his head, for who sees him from ahead
    (((625,350,2.),(660,345,4.2),(705,360,6.2),(752,392,7.8)),26,1,'both'),
    (((640,370,2.6),(675,410,5.0),(700,470,6.9),(704,536,8.0)),28,0,'both'),
    (((560,390,3.0),(560,440,5.2),(545,495,6.8),(518,548,7.9)),28,0,'both'),
    (((470,420,2.8),(450,480,4.8),(425,530,6.2),(392,572,7.2)),26,0,'both'),
    (((560,640,4.5),(586,690,5.1),(612,745,5.1),(641,800,4.7)),26,0,'both'),           # before his ear
    (((430,640,4.3),(420,690,5.2),(395,735,5.7),(368,774,5.9)),24,0,'both'),
    (((480,640,4.5),(470,690,5.0),(455,740,5.0),(440,778,4.8)),20,0,'both'),
    (((400,650,2.6),(330,672,3.0),(262,696,4.2),(196,700,5.0)),26,0,'both'),
    (((410,680,1.8),(340,730,2.4),(275,776,2.2),(206,792,1.8)),30,0,'both'),
    (((430,710,2.6),(390,770,2.8),(335,830,2.4),(276,880,2.0)),30,0,'both'),
    (((450,730,3.4),(425,790,3.4),(398,840,3.0),(366,896,2.6)),26,0,'both'),
    (((420,700,.0),(350,760,.0),(310,820,.0),(285,850,.0)),30,0,''),
    (((340,560,1.8),(300,600,2.4),(262,640,2.4),(238,660,2.0)),22,0,'both'),
]
# strands that lie on his skull, above the band: dark ones and light ones
STRANDS = [(((640,350),(560,400),(480,470),(420,560)),22,'hairdark'),(((665,370),(600,420),(530,490),(490,560)),16,'hairlit'),(((690,390),(650,440),(600,500),(570,560)),18,'hairdark'),
           (((600,345),(500,390),(400,460),(340,550)),18,'hairlit'),(((720,410),(690,450),(660,500),(640,545)),14,'hairlit')]
TIE = (642,304)
TAIL = [
    (((645,304,0),(672,225,.4),(600,120,1.4),(425,48,2.4)),40,1,.0),
    (((630,304,-.6),(560,190,-1.2),(400,112,-2.4),(163,154,-3.2)),50,1,.0),
    (((630,304,1.),(540,180,1.8),(380,140,2.4),(200,210,2.6)),46,0,.0),
    (((620,310,.8),(470,205,2.2),(260,215,3.6),(53,390,4.2)),62,0,.0),
    (((610,320,-.9),(430,300,-2.2),(250,395,-3.2),(130,466,-3.8),(33,432,-4.)),58,0,.0),
    (((610,330,.4),(430,350,1.),(240,470,1.4),(110,636,1.2)),60,0,.0),
    (((612,338,-.6),(450,390,-1.4),(270,510,-1.8),(190,664,-1.6)),58,0,.0),
    (((620,345,1.2),(500,400,2.4),(360,500,3.0),(280,620,2.8)),44,0,.0),
    (((622,306,1.),(560,238,3.4),(480,262,5.6),(405,352,6.6)),40,0,.0),
    (((622,310,-1.),(570,250,-3.4),(500,290,-5.6),(440,392,-6.4)),40,0,.0),
    (((622,312,-1.6),(530,262,-2.6),(410,290,-3.2),(305,446,-3.0)),26,2,.0),
]


def curve(points, fine):
    p = np.array(points,float)
    return catmull(len(p),fine)@p


def spike(s, path, wide, kind, flip=1, tone=0.):
    """A pointed tuft. kind: 0 black, 1 violet along its upper edge, 2 violet all over its near side."""
    p = curve(path,11)
    pts = [at(a,b,c*flip) for a,b,c in p]
    w = [wide*PX*f for f in (.55,.86,1.,1.02,.98,.90,.78,.62,.43,.22,.015)]
    def across(k):
        t = (pts[min(10,k+1)]-pts[max(0,k-1)]).normalized()
        side = X.cross(t)
        return side.normalized() if side.length>.2 else Z
    start = len(s.vertices)
    s.toned(lambda: leaf(s,pts,w,across(5),'hair',.55),tone)
    # The ink thins out with the tuft, or its point would be a blunt one.
    s.marks += [(start+8*k,start+8*k+8,f) for k,f in enumerate((1,1,1,1,1,.95,.85,.7,.5,.28,.02))]
    half = 1 if across(5).z>0 else -1
    def edge(offset, size, paint, lift):
        for near in (-1,1):
            line = [q+across(k)*(half*offset*w[k])+X*(near*(w[k]*.55+lift)) for k,q in enumerate(pts)]
            s.drawn(0,lambda: leaf(s,line[1:-1],[max(.01,size*v) for v in w[1:-1]],across(5),paint,.05))
    edge(-.48,.40,'hairdark',.0)
    if kind==1:
        edge(.52,.42,'violet',.02)
    elif kind==2:
        edge(.1,.85,'violet',.02)


def hair():
    """The cap of his skull over the band, and every tuft that does not swing."""
    s = Shape()
    rows = [(548,.1),(536,.55),(520,.75),(470,.9),(420,.95),(380,1.),(345,1.05)]
    s.loft([[skin(a,y,lift) for a in SIDES_] for y,lift in rows],lambda i,j: 'hair')
    nape = [(636,.4),(690,.5),(740,.45),(790,.3),(830,.1)]
    s.loft([[skin(a,y,lift) for a in np.linspace(1.75,tau-1.75,15)]+[skin(a,y,-.8) for a in np.linspace(tau-1.75,1.75,15)] for y,lift in nape],lambda i,j: 'hairdark')
    def strands():
        for path,wide,paint in STRANDS:
            p = curve(path,9)
            for side in (-1,1):
                pts = []
                for a,b in p:
                    # where the skull is at that place of the drawing
                    f, r, w = (float(np.interp(b,[q[0] for q in ROWS[::-1]],[q[k] for q in ROWS[::-1]])) for k in (1,2,3))
                    mid, deep = (f+r)/2, (f-r)/2
                    c = min(.999,abs((a-mid)/deep))
                    pts.append(at(a,b,side*((w+1.0)*(1-c**2.3)**(1/2.3)+.12)))
                leaf(s,pts,[wide*PX*v for v in (.1,.6,.9,1.,1.,.9,.7,.4,.03)],Y,paint,.06)
    s.drawn(0,strands)
    for path,wide,kind,both in TUFTS:
        for flip in ((1,-1) if both else (1,)):
            spike(s,path,wide,kind,flip)
    return s


def tail():
    """His ponytail: every vertex with how far down the tail it is, for the chain that swings it."""
    s = Shape()
    s.cord([at(655,325),at(645,300),at(632,285)],[1.0,1.15,.9],'violet',n=12)
    for path,wide,kind,tone in TAIL:
        spike(s,path,wide,kind,1,tone)
    return s
