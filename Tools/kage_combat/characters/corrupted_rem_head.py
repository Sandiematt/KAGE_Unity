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
    s.profile(V(),Y,Z,[(-.3,.95,.95),(.62,1.04,1.04),(.84,.84,.84),(.9,.3,.3)],lambda i,j: 'violet',n=18)
    def mark():
        leaf(s,[V((.93,.05,.28)),V((.95,-.12,.05)),V((.93,.02,-.2))],[.03,.09,.03],Y,'violetdark',.3)
    s.drawn(0,mark)
    return s


# ---- hair ----------------------------------------------------------------------------------------------------------
# Traced from the side view that the game shows (hollow-rem.png), its head drawn four times as large from the corner (40, 70). pic turns a pixel of that into one of the drawing above.
def pic(x, y, side=0.):
    return 850+(x-1085)*1.405, 590+(y-410)*1.405, side


def tuft(*points):
    return tuple(pic(*p) for p in points)


# path root to tip with a side for each point (mm), half breadth in pixels, whether its upper edge has a thread of violet light, and 'both' for one on each side of his head
TUFTS = [
    (tuft((880,235,.6),(925,195,.8),(988,170,1.2)),24,0,'both'),
    (tuft((905,225,.4),(965,186,.8),(1045,168,1.2),(1140,177,1.6)),27,1,''),
    (tuft((940,255,1.4),(1030,232,2.6),(1110,243,3.8),(1196,273,5.0)),30,1,'both'),
    (tuft((950,270,.2),(1050,258,.5),(1150,316,.9),(1220,432,1.1)),34,1,''),
    (tuft((960,285,2.0),(1070,290,3.6),(1146,420,5.0),(1120,572,5.8)),32,1,'both'),
    (tuft((960,290,1.0),(1060,330,2.2),(1108,430,3.0),(1086,532,3.4)),29,0,'both'),
    (tuft((1040,290,3.2),(1012,350,4.8),(978,420,5.7),(949,490,6.3)),30,0,'both'),          # before his temple, over the band
    (tuft((905,445,4.5),(893,490,5.1),(903,540,5.1),(932,584,4.7)),25,0,'both'),            # before his ear
    (tuft((860,445,4.4),(840,490,5.1),(826,530,5.5),(800,566,5.6)),25,0,'both'),
    (tuft((800,440,3.2),(755,462,4.0),(715,486,4.6),(676,500,5.0)),25,0,'both'),
    (tuft((820,460,2.0),(770,490,2.8),(735,516,2.8),(690,538,2.6)),28,0,'both'),
    (tuft((850,480,1.2),(810,515,1.8),(775,548,1.8),(742,575,1.6)),28,0,'both'),
    (tuft((780,385,2.2),(745,385,2.8),(715,384,3.2),(682,392,3.4)),22,0,'both'),
    # out to both sides of his head, for who sees him from ahead
    (tuft((920,240,2.),(950,240,4.2),(985,255,6.2),(1020,280,7.8)),24,0,'both'),
    (tuft((935,255,2.6),(960,290,5.0),(978,340,6.9),(980,378,8.0)),26,0,'both'),
]
# strands that lie on his skull, above the band: from the fringe and the band up to where the tail is tied
STRANDS = [(((560,330),(470,390),(400,460),(352,545)),20,'hairlit'),(((580,345),(520,420),(470,480),(430,552)),15,'hairlit'),(((600,350),(580,420),(550,490),(520,548)),15,'hairlit'),
           (((570,335),(500,410),(440,475),(395,550)),12,'hairdark'),(((640,350),(670,410),(672,470),(655,545)),16,'hairlit')]
TIE = (562,290)
TAIL = [
    (tuft((886,196,0),(893,150,.2),(850,92,.5),(708,48,.9)),33,1,.0),
    (tuft((876,196,-.5),(800,122,-1.2),(672,100,-2.),(503,190,-2.4)),42,0,.0),
    (tuft((872,200,.6),(750,160,1.6),(600,200,2.6),(500,280,3.),(433,233,3.2)),42,0,.0),
    (tuft((868,205,-.8),(730,205,-2.),(590,270,-3.0),(514,386,-3.4)),46,0,.0),
    (tuft((866,210,.3),(760,235,1.),(630,300,1.4),(580,420,1.4)),48,0,.0),
    (tuft((870,214,1.2),(800,255,2.6),(715,310,3.6),(662,388,4.)),40,0,.0),
    (tuft((868,212,-1.2),(790,240,-3.2),(690,290,-4.8),(630,372,-5.6)),38,0,.0),
    (tuft((872,196,-1.6),(800,172,-2.6),(725,196,-3.2),(674,254,-3.4)),13,2,.0),           # the one pale strand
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
    edge(-.45,.36,'hairdark',.0)
    if kind==1:
        edge(.66,.20,'violet',.02)
    elif kind==2:
        edge(.05,.95,'strand',.02)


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
    s.cord([at(588,322),at(566,294),at(548,276)],[.8,.95,.7],'hairdark',n=12)
    for path,wide,kind,tone in TAIL:
        spike(s,path,wide,kind,1,tone)
    return s
