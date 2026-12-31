"""Akari's hair, and what is worn in it: swept back from a parting over her brow in broad locks to a high tie, a loose fringe that falls ahead of her face on the far side of
the parting, a wisp on her cheek, a thin lock before each ear, two ribbon ears, and on the near (right) side of the tie a sakura blossom with two gold hairpin ribbons
behind it and a beaded tassel on a soft chain under it. The ponytail springs up from the tie, turns over and sweeps back and down as one mass, which parts into long
pointed locks only toward its ends.

All of it is traced from the owner's painting (output/akari/sprite-study/Akari-Ink-Black.png). What is fixed to her head is drawn flat as it is seen from the side, (ahead, up),
and laid over the round of it, the same on both sides but for the fringe. The tail is a drawing too: its outlines and its lights lie flat in the picture, bent along a cord
that swings behind her. So it keeps the painting's shape whatever she does, and never shows an edge.

Millimetres, upright: +X her left, -Y ahead, +Z up, the chin at 0, all of it times HEAD. Her face is in akari_head.py.
"""
from math import atan2, cos, degrees, pi, radians, sin, sqrt, tau
import numpy as np
from mathutils import Quaternion, Vector as V
from costume import X, Y, Z, Chain, rounded, sample, smooth
from characters.akari_kit import blossom
from characters.kuroe_parts import keyed
from characters.raikon_parts import Shape, panel, stroke
from characters.sayo_parts import leaf, supple

HEAD = .92
SKULL, ROUND = V((0,.05,7.3)), V((5.45,6.9,6.6))       # the shell of her hair, under the locks
TIE = V((0,7.3,11.3))                                   # where it is tied
OUT = V((0,.88,.47)).normalized()                       # the way it is tied
LEAVES = V((0,1,-.02)).normalized()                     # the way the tail leaves the loop over the tie
HAIRLINE = [(0,10.4),(.6,10.4),(.9,9.8),(1.2,8.6),(1.48,7.2),(1.60,6.2),(1.74,5.2),(1.95,4.6),(2.2,4.4),(2.6,4.6),(pi,4.8)]
FLOWER = V((-4.3,8.35,9.65))                            # the middle of the blossom, on the near side of the tie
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
    """What lies under the locks, from the whole hairline to the tie."""
    count, steps = 72, 12
    top = ball(TIE).normalized()
    rings = []
    for i in range(steps+1):
        t, ring = i/steps, []
        for k in range(count):
            a = (tau*k/count+pi)%tau-pi
            way = over(ball(scalp(a,keyed(HAIRLINE,abs(a))[0])),top,t*.94)
            p = shell(way,.95+.07*sin(pi*min(1,t*1.02)*.5)**.7)
            ring.append(V((p.x,p.y if p.y>0 else p.y*.60,p.z))*HEAD)       # the fringe stands out ahead of it
        rings.append(ring)
    model.loft(rings,lambda i,k: 'hair')


# ---- drawn from the side ---------------------------------------------------------------------------------------------
# (ahead, up). A lock is its upper edge and its lower one.
SWEPT = [(3.45,13.45),(3.80,13.00),(3.86,12.2),(3.72,11.2),(3.42,10.2),(2.98,9.2),(2.46,8.38),(1.88,7.55),(1.42,6.92),(.88,6.28),(.18,5.68),(-.70,5.16),(-1.50,4.72),(-1.80,4.1),(-1.75,3.2),(-1.80,2.0),
         (-2.10,.9),(-2.50,.45),(-3.05,.95),(-3.90,1.50),(-5.00,2.12),(-5.95,2.92),(-6.70,3.95),(-7.10,5.5),(-7.30,7.5),(-7.20,10.0),(-6.75,12.0),(-6.20,12.85),(-5.50,13.45),(-4.55,13.88),(-3.40,14.08),
         (-2.00,14.10),(-.60,13.92),(.50,13.62),(1.05,13.62),(1.80,13.66),(2.45,13.42),(2.95,13.50)]
SWEPT_LIT = (
    ([(-6.85,11.95),(-6.15,12.75),(-5.20,13.38),(-4.00,13.78),(-2.60,13.92),(-1.20,13.86),(.10,13.52)],[(-6.30,12.20),(-5.20,12.65),(-3.80,13.12),(-2.20,13.24),(-3.40,12.94),(-4.90,12.36),(-2.60,12.78),(-.90,12.76),(.10,13.40)]),
    ([(2.30,13.32),(1.60,13.45),(.60,13.22),(-.40,12.62),(-1.50,11.72),(-2.60,11.02),(-3.85,10.52),(-4.70,10.34)],[(2.30,13.32),(1.86,12.84),(1.00,12.08),(.00,11.32),(-1.20,10.62),(-2.60,10.12),(-3.90,9.92),(-4.70,9.90)]),
    ([(2.14,12.96),(1.60,12.22),(.60,11.36),(-.60,10.58),(-1.80,10.04),(-2.90,9.76)],[(2.14,12.96),(1.56,11.84),(.62,10.98),(-.60,10.24),(-1.80,9.86),(-2.90,9.76)]),
    ([(3.05,13.35),(2.74,13.20),(2.40,12.60),(1.90,11.60),(1.20,10.52),(.20,9.54),(-1.10,8.78),(-2.60,8.42),(-4.00,8.45),(-4.75,8.84),(-5.40,8.66)],
     [(3.05,13.35),(3.10,12.55),(2.70,11.20),(2.00,9.92),(1.00,8.82),(-.20,8.06),(-1.60,7.70),(-3.00,7.66),(-4.40,8.00),(-5.40,8.66)]),
    ([(2.90,10.85),(2.20,9.68),(1.20,8.58),(.00,7.78),(-1.40,7.40),(-3.10,7.34)],[(2.90,10.85),(2.14,9.24),(1.12,8.12),(-.08,7.38),(-1.50,7.08),(-3.10,7.34)]),
    ([(3.46,13.20),(3.32,12.40),(3.18,11.40),(2.76,10.20),(2.10,9.02),(1.20,7.92),(.10,6.92),(-1.20,5.94),(-2.40,5.22),(-3.50,4.66)],
     [(3.46,13.20),(3.68,12.50),(3.58,11.40),(3.16,9.95),(2.48,8.72),(1.70,7.54),(.74,6.52),(-.54,5.56),(-2.00,4.86),(-3.50,4.66)]),
    ([(1.00,7.86),(.30,7.28),(-.80,6.68),(-2.20,6.06),(-3.80,5.58),(-5.20,5.44),(-6.40,5.46)],[(1.00,7.86),(.20,6.84),(-.90,6.14),(-2.30,5.44),(-3.80,5.04),(-5.20,5.04),(-6.40,5.46)]),
    ([(-1.50,4.78),(-2.60,4.46),(-4.00,4.32),(-5.40,4.56),(-6.30,5.00),(-7.00,5.55)],[(-1.50,4.78),(-2.60,4.12),(-4.00,3.92),(-5.30,4.04),(-6.36,4.66),(-7.00,5.55)]),
)
WISP = [(1.52,6.9),(1.12,6.15),(1.06,5.45),(1.34,4.72),(1.84,4.02),(2.48,3.42),(2.00,4.02),(1.68,4.66),(1.58,5.25),(1.62,6.05)]
# The fringe, from behind her forehead to the points before her nose, and the long lock that falls ahead of it.
FRINGE = [(3.55,12.60),(3.95,12.86),(4.70,12.86),(5.50,12.54),(6.28,11.90),(6.90,11.02),(7.30,10.15),(7.62,9.20),(7.92,8.30),(7.90,7.30),(7.74,6.50),(7.42,5.60),(7.02,4.96),(6.50,4.46),(6.76,4.98),(6.92,5.50),
          (6.90,6.10),(6.62,5.50),(6.28,4.92),(5.70,5.30),(4.80,5.90),(4.20,8.00),(3.60,10.5)]
FRINGE_LIT = (
    ([(4.10,12.66),(4.90,12.60),(5.70,12.16),(6.46,11.34),(6.98,10.46),(7.22,9.92)],[(4.10,12.34),(4.80,12.32),(5.50,11.96),(6.20,11.26),(6.78,10.46),(7.22,9.92)]),
    ([(6.90,8.60),(7.34,8.00),(7.62,7.20),(7.56,6.40),(7.32,5.70),(7.02,5.12)],[(6.90,8.60),(7.12,7.60),(7.24,6.80),(7.24,6.10),(7.16,5.50),(7.02,5.12)]),
    ([(6.84,6.90),(6.74,6.20),(6.50,5.50),(6.26,5.02)],[(6.84,6.90),(6.52,6.30),(6.32,5.60),(6.26,5.02)]),
)
FALLS = [(4.60,10.90),(5.20,10.96),(6.00,10.68),(6.90,10.08),(7.70,9.38),(8.42,8.52),(8.94,7.55),(9.16,6.60),(9.12,5.65),(8.82,4.82),(8.28,4.02),(8.58,4.82),(8.74,5.62),(8.62,6.42),(8.32,7.10),(7.92,7.72),
         (7.30,8.42),(6.60,9.20),(5.80,10.02),(5.20,10.50)]
FALLS_LIT = (([(4.90,10.80),(5.70,10.60),(6.60,10.02),(7.40,9.32),(8.10,8.52),(8.70,7.55),(8.98,6.55),(8.98,5.70),(8.80,5.00)],[(4.90,10.80),(5.90,10.18),(6.80,9.40),(7.60,8.54),(8.14,7.92),(8.56,7.06),(8.80,6.26),(8.84,5.62),(8.80,5.00)]),)


def lit(locks, count=16):
    """Locks as shapes for panel."""
    return [('hairlit',[tuple(p) for p in np.vstack([through(upper,count),through(lower,count)[-2 if upper[-1]==lower[-1] else -1::-1]])][1 if upper[0]==lower[0] else 0:]) for upper,lower in locks]


def around(points, tips=(), count=100):
    """The closed outline through these, smooth but for its tips."""
    ends = sorted(tips) or [0]
    out = []
    for a,b in zip(ends,ends[1:]+[ends[0]+len(points)]):
        run = [points[i%len(points)] for i in range(a,b+1)]
        out += [tuple(p) for p in through(run,max(4,round(count*len(run)/len(points))))[:-1]]
    return out


def thinned(model, start, flat, tips):
    """The line of ink thins out toward the tips of a lock, so that they stay points."""
    model.marks += [(start+i,start+i+1,round(min(1,max(.1,min((p.x-x)**2+(p.z-z)**2 for x,z in tips)**.5/1.6)),1)) for i,p in enumerate(flat.vertices) if min((p.x-x)**2+(p.z-z)**2 for x,z in tips)<2.4]


def beside(ahead, z, lift=0., tight=0.):
    """A point of her swept hair on her left: how far to the side of her it stands there. tight draws it in to her cheek."""
    x = 5.9*sqrt(max(.012,1-((ahead+.6)/8.4)**2-((z-7.4)/7.6)**2))-tight
    out = V((x/34.8,-(ahead+.6)/70.6,(z-7.4)/57.8)).normalized()
    return V((x,-ahead,z))+out*lift


def drawn_on(model, flat, place, flip=1):
    """A flat drawing on her head: place says where a point (ahead, up, lift) of it is on her left. flip -1 puts it on her right."""
    start = len(model.vertices)
    for p in flat.vertices:
        q = place(p.x,p.z,-p.y)
        model.vertices.append(V((q.x*flip,q.y,q.z))*HEAD)
    model.faces += [tuple(start+i for i in (f if flip<0 else reversed(f))) for f in flat.faces]
    model.colors += flat.colors
    model.marks += [(a+start,b+start,w) for a,b,w in flat.marks]


def swept(model):
    """The broad locks from the parting to the tie, with the short hair at the nape, and the wisp that got loose from them."""
    locks, wisp = Shape(), Shape()
    panel(locks,around(SWEPT,count=150),'hair',lit(SWEPT_LIT),cell=.7,lift=(-.45,.10))
    panel(wisp,[tuple(p) for p in WISP],'hairlit',cell=.4,lift=(-.10,.10))
    for flip in (-1,1):
        drawn_on(model,locks,beside,flip)
        model.drawn(.6,lambda: drawn_on(model,wisp,lambda a,z,l: beside(a,z,l,.75*min(1,max(0,(7-z)/2))),flip))


def fringe(model):
    """What falls on the far side of the parting, over that half of her forehead and out ahead of her face."""
    behind, ahead = Shape(), Shape()
    panel(behind,around(FRINGE,(13,18),110),'hair',lit(FRINGE_LIT),cell=.7,lift=(-.35,.22))
    panel(ahead,around(FALLS,(0,10),100),'hair',lit(FALLS_LIT,20),cell=.6,lift=(-.35,.22))
    away = lambda a,z,least,most: least+most*min(1,max(0,(8.3-a)/4.2))**.8*min(1,max(.25,(13.6-z)/2.4))
    # Its painted side looks at whoever stands on her right, so its lift goes that way.
    for flat,least,most,tips in ((behind,.8,2.7,(FRINGE[13],FRINGE[18])),(ahead,.1,1.5,(FALLS[10],))):
        start = len(model.vertices)
        model.vertices += [V((away(p.x,p.z,least,most)+p.y,-p.x,p.z))*HEAD for p in flat.vertices]
        model.faces += [tuple(start+i for i in f) for f in flat.faces]
        model.colors += flat.colors
        thinned(model,start,flat,tips)


# The two ribbon ears, black with a pink inside, folded at the root: the far one stands ahead of the tie and the near one behind the blossom.
EARS = (
    (2.0,.10,[(-5.00,13.8),(-4.40,15.5),(-3.60,17.0),(-2.62,18.76),(-1.76,19.92),(-1.04,20.52),(-.72,20.52),(-.60,20.0),(-.66,18.5),(-.90,17.0),(-1.18,15.4),(-1.36,13.8)],
     (('pink',[(-4.55,14.0),(-3.84,15.8),(-2.70,17.6),(-1.30,19.40),(-1.18,18.3),(-1.40,16.4),(-1.76,14.0)]),('crimson',[(-4.55,14.0),(-3.90,15.6),(-2.90,16.7),(-2.02,17.3),(-2.12,15.9),(-2.30,14.0)]),
      ('seam',[(-3.95,14.0),(-3.30,15.3),(-2.56,16.2),(-2.62,15.2),(-2.76,14.0)]))),
    (-3.3,-.10,[(-9.78,11.57),(-9.80,13.32),(-10.23,14.80),(-11.28,16.67),(-12.52,18.15),(-13.63,19.06),(-14.16,19.30),(-14.26,18.86),(-13.90,17.36),(-12.85,15.50),(-11.73,13.71),(-11.07,11.45)],(('pink',[(-10.01,13.30),(-10.76,14.97),(-12.03,16.82),(-13.33,18.22),(-13.72,18.47),(-13.29,17.06),(-12.34,15.55),(-11.34,14.19),(-10.51,12.38),(-9.98,12.14)]),('crimson',[(-10.01,13.30),(-10.57,14.55),(-11.48,15.63),(-11.98,15.58),(-11.19,14.20),(-10.51,12.38),(-9.98,12.14)]))),
)


# The loop of hair over the tie.
LOOP = [(-5.31,12.87),(-5.81,15.01),(-6.95,16.21),(-8.39,16.80),(-9.70,16.82),(-10.97,16.41),(-12.12,15.50),(-13.23,14.15),(-14.16,12.46),(-13.68,9.74),(-11.48,8.06),(-8.16,7.65),(-5.82,9.77)]
LOOP_LIT = (([(-5.60,13.58),(-6.25,15.04),(-7.52,16.16),(-8.95,16.60),(-10.25,16.48),(-11.08,16.11)],[(-5.60,13.58),(-6.73,14.70),(-8.12,15.59),(-9.53,15.82),(-10.54,15.72),(-11.08,16.11)]),
    ([(-6.95,14.03),(-7.28,15.16),(-8.29,15.79),(-9.46,15.90)],[(-6.95,14.03),(-7.61,14.84),(-8.48,15.48),(-9.46,15.90)]),)


def loop(model):
    flat = Shape()
    bulge = lambda x,z: sqrt(max(.01,1-((x+9.7)/4.7)**2-((z-12.2)/4.9)**2))         # round, for when she turns
    panel(flat,around(LOOP,count=70),'hair',lit(LOOP_LIT),cell=.8,lift=(lambda x,z: -.5-2.2*bulge(x,z),lambda x,z: -.5+1.7*bulge(x,z)))
    start = len(model.vertices)
    model.vertices += [V((.2+p.y,-p.x,p.z))*HEAD for p in flat.vertices]
    model.faces += [tuple(start+i for i in f) for f in flat.faces]
    model.colors += flat.colors


def ears(model):
    for x,lean,whole,inside in EARS:
        flat = Shape()
        panel(flat,[tuple(p) for p in through(whole,60)],'seam',list(inside),cell=.9,lift=(-.25,.25))
        start = len(model.vertices)
        model.vertices += [V((x+lean*(p.z-14)+p.y,-p.x,p.z))*HEAD for p in flat.vertices]
        model.faces += [tuple(start+i for i in f) for f in flat.faces]
        model.colors += flat.colors
        model.marks.append((start,len(model.vertices),.35))         # it is black to its edge already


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
    """The big blossom: five round petals, and a gold star of stamens."""
    flat, r = Shape(), 4.0
    whole = [(r*q*cos(radians(90+72*k)+d),r*q*sin(radians(90+72*k)+d)) for k in range(5) for q,d in ROUNDED[1:]]
    panel(flat,whole,'petal',blossom(0,0,r*.8,90)[5:10],cell=.8,lift=(-.18,.26),back=dict(petal='sakuradeep'))
    def fine():
        for turn,far in ((90,.40),(50,.29),(14,.36),(-48,.32),(-132,.32),(168,.36),(130,.29)):
            a = radians(turn)
            stroke(flat,[(r*q*cos(a),r*q*sin(a)) for q in (.06,far*.6,far)],[.20,.14,.10],'pollen',lift=.30,thick=.16)
        for k in range(5):
            a = radians(90+72*k)
            a += radians(36)
            # The line where two petals meet.
            stroke(flat,[(r*q*cos(a),r*q*sin(a)) for q in (.16,.40,.62)],[.07,.13,.10],'seam',lift=.27,thick=.05)
    flat.drawn(0,fine)
    flat.profile(V((0,-.42,0)),X,Z,[(-.3,.62,.62),(.10,.58,.58),(.30,.30,.30)],['pollen','pollen'],n=12)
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
    swept(model)
    fringe(model)
    # The knot at the root of the tail, which the loop and the blossom hide.
    deep = OUT.cross(X)
    model.profile(TIE*HEAD,X,deep,[(-1.2,2.7,2.7),(-.2,2.1,2.1),(-.1,2.45,2.45),(.55,2.5,2.5),(.65,2.1,2.1),(1.3,1.9,1.9)],['hair']*5,n=20)
    loop(model)
    ears(model)
    flower(model)
    return model


# The gold ribbons behind the blossom: where each begins, the way it goes, how long it is, half its breadth, and how it bends.
GOLD = ((FLOWER+V((1.0,1.6,1.3)),V((-.06,.985,.17)).normalized(),9.6,.66,-.75),(FLOWER+V((1.3,1.3,2.1)),V((-.06,.80,.60)).normalized(),7.9,.62,-1.0))


ROOT = V((0,8.64,11.83))                                 # where the tail begins, behind the blossom


# ---- the drawing of the tail ------------------------------------------------------------------------------------------
# Points of the painting, where the tail streams to the right and down is down.
PIXEL = 1/15.                       # mm for each of them
LINE = [(656,128),(684,132),(712,146),(738,168),(764,194),(792,224),(822,256),(862,302),(900,350),(934,402),(958,456),(970,510),(968,562),(952,612),(924,656)]       # its middle, from the tie to the farthest point
FINE = 53                           # points of the line a drawing is laid along
SOFT = .075                         # how far along it, of its length, a bend is spread over the breadth of the hair

# (paint, layer toward us, how light it is: 0 follows the slack cord, 1 the stiff one, which wave stirs it, upper edge, lower edge, from which point on each edge has ink)
LOCKS = (
    # the body, which lies under all of them
    ('hair',1,.6,None,[(656,100),(690,84),(716,88),(735,100),(754,116),(771,137),(788,168),(807,196),(833,224),(868,246),(905,261)],
                      [(646,150),(652,185),(664,222),(684,262),(715,320),(755,370),(800,390),(850,390),(890,350),(905,300)],0,None),
    # the farthest
    ('hair',3,.9,0,[(754,116),(788,168),(833,224),(868,246),(905,261),(940,270),(970,278),(999,294),(1023,319),(1039,353),(1049,386),(1048,408)],
                   [(760,200),(800,250),(850,284),(905,295),(940,302),(970,310),(999,324),(1023,349),(1038,379),(1048,408)],0,3),
    ('hair',4,.5,2,[(800,240),(860,276),(905,299),(940,314),(973,338),(1001,371),(1024,411),(1038,456),(1042,500),(1036,534),(1027,560),(1018,582)],
                   [(800,330),(870,390),(930,430),(988,462),(1010,493),(1021,522),(1025,553),(1018,582)],2,3),
    ('hair',5,.3,3,[(760,250),(830,310),(900,360),(958,410),(986,462),(988,500),(984,540),(972,582),(951,623),(923,656)],
                   [(740,330),(787,380),(815,407),(850,434),(885,457),(911,481),(931,511),(944,546),(947,581),(940,618),(923,656)],4,1),
    # the lowest, whose outer line is the under side of the whole tail
    ('hair',6,.15,5,[(690,200),(730,280),(765,340),(787,380),(799,419),(824,454),(849,473),(875,483)],
                    [(630,170),(650,212),(670,244),(684,281),(702,326),(722,371),(748,409),(782,442),(812,464),(842,478),(875,483)],3,1),
)
LIGHTS = (
    ('hairlit',8,.75,None,[(748,126),(762,128),(776,147),(790,175)],[(748,126),(760,143),(774,160),(790,175)]),
    ('hairlit',8,.70,None,[(722,134),(742,136),(757,151),(771,182)],[(722,134),(738,143),(752,161),(771,182)]),
    ('hairlit',8,.85,0,[(690,158),(716,159),(742,165),(775,186),(802,208),(832,231),(866,250),(902,264),(940,273),(970,281),(999,298),(1022,320),(1039,338)],
                       [(690,160),(716,166),(742,181),(780,209),(815,236),(850,255),(890,270),(935,279),(970,287),(998,303),(1020,321),(1039,338)]),
    ('hairlit',9,.5,2,[(810,257),(850,279),(902,301),(945,323),(983,354),(1009,389),(1029,431),(1040,493)],[(810,257),(840,288),(875,322),(918,341),(950,357),(982,384),(1011,427),(1040,493)]),
    ('hairlit',9,.4,None,[(836,284),(880,322),(918,341),(946,376)],[(836,286),(880,333),(918,374),(946,386)]),
    ('hairlit',9,.3,3,[(726,203),(748,240),(772,277),(803,311),(840,340),(885,362),(921,374),(945,382),(964,416),(978,460),(983,520),(980,555),(971,588)],
                      [(726,203),(738,245),(752,283),(775,325),(805,360),(840,383),(880,402),(915,420),(945,446),(962,476),(975,512),(973,550),(971,588)]),
    ('hairlit',9,.3,3,[(905,445),(935,465),(958,487),(975,513),(980,545),(971,590)],[(905,445),(928,473),(948,508),(963,540),(970,565),(971,590)]),
    ('hairlit',9,.15,5,[(712,282),(725,315),(745,350),(770,385),(800,419),(830,453),(857,476)],[(712,282),(717,325),(730,365),(752,400),(780,434),(812,459),(857,477)]),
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


TASSEL = [0,1.0,2.3,3.1,4.7,7.4,10.0]        # the knots of its chain, mm under the blossom


class Hair:
    """Mixin of AkariCostume, by way of Head: what of her hair moves."""
    drawn = None

    def ponytail(self, frame, travel, speed, spin, draw, q, base):
        """A stiff cord and a slack one lead out of the tie, over and back. The drawing of the tail is bent along them: its body between the two, its light locks
        with the stiff one and its heavy ones, which come after, with the slack one."""
        root = base+q@(ROOT*HEAD)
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
        leaves = (q@LEAVES).lerp(flat,pressed).normalized()
        cords = []
        for c,(name,stiff,drag,weight) in enumerate((('Hair',.14,.83,.02),('Hair slack',.075,.875,.035))):
            guide, last = [root+travel], leaves
            for i in range(links):
                t = (i+.5)/links
                calm = (keyed(CALM,t)[0]-9*min(1,t*4))*hang+(19*sin(7.4*t+.8)-6)*(1-hang)
                storm = keyed([(0,34),(.10,22),(.25,6),(.6,-9),(1,-4)],t)[0]
                angle = calm+(storm-calm)*s**1.3+degrees(self.flutter)*.5*(.15+t)*self.wave(frame,.3,-5*t-c*.5)+28*speed*t+14*spin*t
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
            for name in ('hairlit',):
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
        for root,way,long,wide,curl in GOLD:
            p, on = base+q@(root*HEAD), q@way
            least = (1.3-p.z)/long
            if on.z<least:
                level = V((on.x,on.y,0))
                level = level.normalized() if level.length>.05 else Y
                least = max(-.98,min(.98,least))
                on = level*sqrt(1-least*least)+Z*least
            gold_ribbon(both,p,on,long,wide,q@V((-1,0,.1)),curl)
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
        o.y = max(o.y,-.6-1.9*max(0,min(1,(5-o.z)/4.5)))
        up, deep = (o.z-SKULL.z)/ROUND.z, (o.y-SKULL.y)/ROUND.y
        least = ROUND.x*.98*sqrt(max(0,1-up*up-deep*deep))
        o.x = flip*max(o.x*flip,least)
        return base+q@(o*HEAD)

    def sidelocks(self, travel, speed, draw, q, base):
        """A thin lock before each ear, from under the swept hair down past her jaw, where it ends in a point."""
        for name,flip in (('right',-1),('left',1)):
            guide = [base+travel+q@(V((x*flip,-a,z))*HEAD) for a,x,z in ((.46,5.3,6.1),(.24,5.0,4.9),(.18,4.5,3.8),(.36,3.8,2.6),(1.02,3.2,1.1),(1.92,2.8,-.15))]
            path = self.solve('Sidelock '+name,guide,V((0,.05+speed*.2,0)),.45,.62)
            if draw:
                # It is held to her temple, and gives way only by half.
                path = [g.lerp(p,.04+.09*i) for i,(g,p) in enumerate(zip(guide,path))]
                lock = Shape()
                fine = smooth(smooth([self.before_ear(p-travel,q,base,flip) for p in path]))
                n = len(fine)
                widths = [.36*keyed([(0,.30),(.22,.90),(.36,1.),(.60,.72),(.82,.36),(1,.02)],i/(n-1))[0] for i in range(n)]
                leaf(lock,fine,widths,q@V((.25*flip,1,.12)),'hairlit',.26)
                lock.marks += [(8*i,8*i+8,round(max(.2,min(.8,(1-i/(n-1))*4)),1)) for i in range(n)]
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
