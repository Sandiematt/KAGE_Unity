"""Tenkai, the rift greatblade (SAN-326), in Kage's hands, after docs/reference/final-act-weapons/09-tenkai.png. 49 mm to the metre.

One straight greatsword that is split from the guard to its points: a rail of black obsidian mended with gold along the back (+Z), a rail of pearl-white mirror steel that leads
the cut (-Z), and nothing but air between them. A black sun with a gold corona hangs in the split just over the guard, with two shards of crystal. The guard is the swept roof
of a black and gold gate. The right hand has the grip right behind it, the left one the end by the gold pommel.
"""
from math import cos, pi, sin, tau
from mathutils import Vector as V
from characters.kage_heavy_parts import HeavyCostume
from costume import X, Y, Z
from parts import Solid

POMMEL, COLLAR, GUARD, ROOT, TIP = -24.6, 2.9, 5.0, 8.2, 69.0       # mm along the sword from the middle of his right fist
# x, the outer edge and the inner one of each rail, and half its thickness. Between them there is a gap of 3.8 mm that no line of ink closes.
BLACK = ((ROOT,6.9,1.0,.75),(11.5,6.8,1.5,.75),(14,6.75,1.9,.75),(34,6.4,1.9,.7),(52,5.95,1.95,.65),(58,5.35,2.15,.55),(64,4.15,2.45,.4),(TIP,2.95,2.85,.12))
WHITE = ((ROOT,-6.7,-1.0,.75),(11.5,-6.6,-1.5,.75),(14,-6.55,-1.9,.75),(34,-6.2,-1.9,.7),(47,-5.9,-1.9,.65),(50,-5.75,-1.55,.62),(56,-4.9,-1.7,.5),(61.5,-3.6,-2.1,.35),(66.4,-2.6,-2.5,.12))
HOLE = 20.6


def along(rows, x):
    """The outer edge, the inner edge and the half thickness of a rail at x."""
    for a, b in zip(rows,rows[1:]):
        if x<=b[0]:
            t = max(0,(x-a[0])/(b[0]-a[0]))
            return [u+(v-u)*t for u,v in zip(a[1:],b[1:])]
    return rows[-1][1:]


def rail(w, rows, cuts, tones, n=30):
    """One rail: across it, from its outer edge to its inner one, it is thickest at the shares cuts[1:-1] and thin at both edges. tones: a paint between every two of them."""
    a, b = rows[0][0], rows[-1][0]
    rings = []
    for i in range(n+1):
        x = a+(b-a)*(i/n)
        outer, inner, thick = along(rows,x)
        side = [(thick*(.18 if k in (0,len(cuts)-1) else 1),outer+(inner-outer)*c) for k,c in enumerate(cuts)]
        rings.append([V((x,-y,z)) for y,z in side]+[V((x,y,z)) for y,z in side[::-1]])
    m = len(cuts)
    def tone(i, j):
        j = j if j<m else 2*m-1-j       # the far face is the near one mirrored
        j = j if j<m-1 else m-2 if j==m-1 else 0
        t = tones[min(j,len(tones)-1)]
        return t(a+(b-a)*(i+.5)/n) if callable(t) else t
    w.loft(rings,lambda i,j: tone(i,j if j<m-1 else m-2 if j==m-1 else 2*m-2-j if j<2*m-1 else 0))


def seam(w, spots, wide):
    """A crack of gold over both faces of the black rail. spots: (x, how far from its outer edge to its inner one)."""
    for s in (-1,1):
        path = []
        for x, c in spots:
            outer, inner, thick = along(BLACK,x)
            path.append(V((x,s*(thick+.1),outer+(inner-outer)*c)))
        w.cord(path,[wide*(.62+.38*sin(pi*(i+.5)/len(path))) for i in range(len(path))],'vein',n=5)


def tenkai():
    w = Solid()
    # ---- the grip: gold pommel, crimson silk with black lozenges, gold collar
    w.profile(V(),Y,Z,[(POMMEL,.5,.5),(POMMEL+1.5,2.15,2.35),(POMMEL+2.9,2.15,2.35),(POMMEL+3.7,1.35,1.45)],['goldlit','goldmid','golddark'],bevel=.5)
    w.profile(V(),Y,Z,[(POMMEL+3.5,1.75,1.85),(POMMEL+4.9,1.75,1.85)],['goldlit'],bevel=.6)
    first, last = POMMEL+4.8, COLLAR+.1
    n = 11
    w.profile(V(),Y,Z,[(first+(last-first)*i/(2*n),1.24,1.5) for i in range(2*n+1)],lambda i,j: 'silkdark' if (i+j//2)%4==0 else 'silk' if (i+j//2)%2 else 'silklit',n=16)
    for i in range(n):
        x = first+(last-first)*(i+.5)/n
        for s in (-1,1):
            y = s*1.3
            w.loft([[V((x-.72,y-s*.25,0)),V((x,y-s*.25,-.82)),V((x+.72,y-s*.25,0)),V((x,y-s*.25,.82))],
                    [V((x-.62,y+s*.12,0)),V((x,y+s*.12,-.7)),V((x+.62,y+s*.12,0)),V((x,y+s*.12,.7))]],['lozenge'])
    w.profile(V(),Y,Z,[(COLLAR,1.75,2.0),(COLLAR+.35,2.05,2.3),(COLLAR+1.3,2.05,2.3),(COLLAR+1.6,1.7,1.9)],['goldlit','goldmid','golddark'],bevel=.6)
    # ---- the guard: a black roof with its ends swept up toward the points, gold along both its edges
    rings = []
    m = 26
    for i in range(m+1):
        t = 2*i/m-1
        z = 12.4*t
        rise = 5.4*abs(t)**2.6
        half = 1.9*(1-.93*abs(t)**3)+.08
        mid = GUARD+1.0+rise
        thick = 1.25*(1-.55*abs(t)**2)
        rings.append([V((mid-half,-thick*.5,z)),V((mid-half+.55*min(1,half),-thick,z)),V((mid+half-.6*min(1,half),-thick,z)),V((mid+half,-thick*.5,z)),
                      V((mid+half,thick*.5,z)),V((mid+half-.6*min(1,half),thick,z)),V((mid-half+.55*min(1,half),thick,z)),V((mid-half,thick*.5,z))])
    w.loft(rings,lambda i,j: ('goldlit','roof','goldmid','goldmid','goldmid','roof','goldlit','golddark')[j] if 1<=i<m-1 else 'goldmid')
    for s in (-1,1):        # the two lamps under the eaves, toward his hand
        w.profile(V((0,0,s*7.3)),Y,Z,[(GUARD-2.2,1.05,1.15),(GUARD-.9,1.05,1.15),(GUARD-.7,.7,.75),(GUARD+.6,.7,.75)],['goldlit','golddark','goldmid'],bevel=.62)
        # the brackets that hold a rail each
        w.cord([V((GUARD+2.4,0,s*1.2)),V((GUARD+5.2,0,s*1.5)),V((GUARD+6.6,0,s*3.4)),V((GUARD+5.6,0,s*5.4)),V((GUARD+3.3,0,s*7.6))],[.85,1.0,1.15,1.1,.7],'goldmid',n=7)
    w.profile(V(),Y,Z,[(GUARD-1.1,1.75,2.4),(GUARD+3.0,1.75,2.4)],['goldmid'],bevel=.6)
    # ---- the two rails
    rail(w,BLACK,(0,.1,.34,.62,.9,1),('vein','obsidian','obsidianlit','obsidian','obsidiandark'))
    prism = lambda *names: lambda x: names[int((x-ROOT)/4.6)%len(names)]
    rail(w,WHITE,(0,.12,.46,.74,.88,1),('pearl','pearl','pearlshade','mirror',prism('sun','rose','violet','sky','mint')))
    # ---- hard flakes of light on the obsidian, and the broken line of mirror light on the steel
    for x, c, long, wide in ((13.5,.5,3.6,.5),(26,.35,4.4,.42),(38.5,.62,4.8,.5),(50,.4,3.6,.4)):
        outer, inner, thick = along(BLACK,x)
        z = outer+(inner-outer)*c
        for s in (-1,1):
            y = s*(thick+.04)
            w.loft([[V((x-long/2,y-s*.3,z+.5)),V((x+.4,y-s*.3,z-wide)),V((x+long/2,y-s*.3,z-.5)),V((x-.4,y-s*.3,z+wide))],
                    [V((x-long/2+.3,y,z+.45)),V((x+.4,y+s*.05,z-wide*.8)),V((x+long/2-.3,y,z-.45)),V((x-.4,y+s*.05,z+wide*.8))]],['flake'])
    for x, long in ((16,6),(27,9),(41,7),(53,5)):
        outer, inner, thick = along(WHITE,x)
        for s in (-1,1):
            y, z, lean = s*(thick+.05), outer+(inner-outer)*.62, .55
            w.loft([[V((x-long/2,y-s*.3,z-lean)),V((x-long/2+1.6,y-s*.3,z-lean-.15)),V((x+long/2,y-s*.3,z+lean)),V((x+long/2-1.6,y-s*.3,z+lean+.15))],
                    [V((x-long/2+.2,y,z-lean)),V((x-long/2+1.6,y,z-lean-.1)),V((x+long/2-.2,y,z+lean)),V((x+long/2-1.6,y,z+lean+.1))]],['glare'])
    # ---- the gold in the cracks: long forked lines over the whole of the black rail
    seam(w,((10.5,.95),(13,.55),(14.2,.12)),.3)
    seam(w,((13,.55),(16.5,.62),(19.5,.2),(22.5,.5),(24.5,.1)),.34)
    seam(w,((22.5,.5),(26,.9)),.26)
    seam(w,((29.5,.98),(32,.5),(35.5,.62),(38.5,.12)),.36)
    seam(w,((35.5,.62),(39.5,.8),(42.5,.98)),.26)
    seam(w,((43,.1),(46,.6),(49.5,.42),(52,.95)),.36)
    seam(w,((49.5,.42),(53.5,.3),(56,.05)),.26)
    seam(w,((54.5,.98),(57.5,.45),(61,.5),(63.5,.1)),.32)
    # ---- the black sun in the split, its corona, a slash of broken light through it, and two shards that hang there
    at = V((HOLE,0,0))
    w.profile(at,X,Z,[(-1.15,2.75,2.75),(-.9,3.1,3.1),(.9,3.1,3.1),(1.15,2.75,2.75)],['corona']*3,n=24)
    w.colors[-2:] = ['corona','corona']
    for a, long in ((0,6.6),(pi,6.6),(pi/2,3.9),(-pi/2,3.9),(pi/4,4.0),(3*pi/4,4.0),(-pi/4,4.0),(-3*pi/4,4.0)):
        out, side = X*cos(a)+Z*sin(a), X*-sin(a)+Z*cos(a)
        w.loft([[at+out*2.4+side*.55-Y*.9,at+out*2.4-side*.55-Y*.9,at+out*2.4-side*.55+Y*.9,at+out*2.4+side*.55+Y*.9],
                [at+out*long+side*.05-Y*.3,at+out*long-side*.05-Y*.3,at+out*long-side*.05+Y*.3,at+out*long+side*.05+Y*.3]],['corona'])
    w.profile(at,X,Z,[(-1.5,1.75,1.75),(-1.3,2.05,2.05),(1.3,2.05,2.05),(1.5,1.75,1.75)],['void']*3,n=24)
    w.colors[-2:] = ['void','void']
    for s in (-1,1):
        for k, tone in enumerate(('sun','rose','sky')):
            w.cord([at+V((-5.4+.5*k,s*1.62,-1.9+.42*k)),at+V((0,s*1.78,-.42+.42*k)),at+V((5.0+.5*k,s*1.62,1.1+.42*k))],[.06,.24,.06],tone,n=5)
    for x, long in ((HOLE-7.6,2.0),(HOLE+9.4,2.9)):
        for s, tone in ((-1,'pearl'),(1,'violet')):
            w.loft([[V((x-long,0,-.1*s)),V((x,-.7,0)),V((x+long,0,.1*s)),V((x,.7,0))],[V((x-long+.1,0,.05*s)),V((x,-.1,1.05*s)),V((x+long-.1,0,.05*s)),V((x,.1,1.05*s))]],[tone])
    # ---- the torn streamer at the pommel
    for path, wide in ((((POMMEL+4,-1.6),(POMMEL+1.6,-4.6),(POMMEL-2.0,-6.6),(POMMEL-6.4,-7.0),(POMMEL-10.2,-9.0)),(.7,1.15,1.35,1.2,.12)),
                       (((POMMEL+4.2,-1.6),(POMMEL+2.6,-5.6),(POMMEL+1.0,-9.2),(POMMEL-1.8,-12.2)),(.6,.95,1.0,.1))):
        w.cord([V((x,0,z)) for x,z in path],list(wide),'silk',n=6)
    w.cord([V((POMMEL+4.2,-1.0,-1.5)),V((POMMEL+3.4,0,-2.7)),V((POMMEL+4.2,1.0,-1.5))],[.7,.9,.7],'silklit',n=6)
    return w


class Tenkai(HeavyCostume):
    METAL = dict(goldmid=(214,160,58), goldlit=(255,220,122), golddark=(146,96,34), silk=(196,24,38), silklit=(224,46,54), silkdark=(120,10,26), lozenge=(30,22,28),
                 roof=(36,32,40), obsidian=(30,28,38), obsidianlit=(50,48,64), obsidiandark=(18,17,26), flake=(106,106,132), vein=(255,196,72),
                 pearl=(252,252,255), pearlshade=(196,196,228), mirror=(238,240,252), glare=(255,255,255),
                 corona=(255,214,96), void=(6,4,10), sun=(255,214,90), rose=(255,92,190), violet=(156,110,255), sky=(70,200,255), mint=(110,240,180))
    UNLIT = ('vein','corona','void','sun','rose','violet','sky','mint','glare','pearl')
