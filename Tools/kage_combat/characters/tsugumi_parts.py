"""Tsugumi's models and costume: a shadowed face with a long hooked nose and a round white eye, a black bob, a wide lacquered travelling hat hung with
glass soul vials and wine veils, an ivory mantle made of feathers that folds and opens like a pair of wings, a black court coat with swallow tails over a
wine sash, a satchel with a glowing seal, a streaming scarf, split-toed boots with gilded claws, and a Courier Kunai for each hand. Needs Blender.
Millimetres, upright: +X her left, -Y ahead, +Z up. The hands, the wind, the flat patterns that are warped onto cloth (Drape, Flat) and the two ink lines
are Raikon's (raikon_parts.py).

More clip fields than moves.py has, read here. One value, or one per exposure, eased between them:
  wing     how far the mantle is open: 0 (the default) folded over her shoulders, 1 spread like the wings of a crane in the air, .5 half open, -1 shut round
           her front like two folded wings, over both arms. From 1 to 2 they go over from behind her to either side: at 2 one stands out from each
           shoulder, 8 to 70 degrees over level, for a chest that is turned 75 to 90 degrees to the camera. The feathers are simulated, so they lag behind
           the field and settle. Fast movement opens them a little by itself
  wind     how hard it blows from ahead of her: 'calm' (the default), 'gust', 'gale', or a number (WIND of raikon_parts.py; below 0 from behind)
  lid      how far her eye is narrowed: 0 (the default) round, 1 a slit. dies puts it out
  roll  off_roll   degrees a knife is turned about its own grip. At 0 the pink edge is below and the serrated back above when it points ahead. A knife that
           lies back along her forearm (blade near the forearm's angle + 180) has its edge up, so 180 turns the edge out
  left  right      what an empty hand does: 'loose' (at rest, the default), 'fist' or 'open' (a palm). A step, not eased
A knife leaves her hand with carry or off_carry 'none', and the hand then does what left or right says. blade, weapon_yaw and off_blade, off_yaw aim them.
A knife held the other way round, the point at the little finger's side, needs no field: the hand closes round it as its angle says.

Nobody sees a hand move along the camera's axis. So arms and knives are moved toward the camera, or away from it, until they are clear of hat, mantle and
coat (clear_arms), and the picture stays as the clip has it.
"""
from math import acos, atan2, cos, hypot, pi, radians, sin, sqrt, tau
import bpy
import numpy as np
from mathutils import Matrix, Vector as V
from costume import X, Y, Z, smooth
from parts import Solid, radial
from wardrobe import PADS, SIDES, ArmorCostume
from characters.kuroe_parts import keyed, leaf
from characters.raikon_parts import (Drape, Flat, RaikonCostume, Shape, catmull, exits, panel, shove, stroke as raw_stroke)
from characters.tsugumi import GUARD, OFF_GUARD, OFF_REACH, REACH

INNER = .30                     # thin ink inside her. The strong line is round the whole of her (contour)
UNLIT = ('rose','halo','soul','hot','blush','edge','edgehot','knuckle')      # one flat tone, whichever way they face


def stroke(solid, path, width, paint, lift=0., thick=.22, edge=None, step=1.1):
    """raikon_parts.stroke with a point at least every step mm: a long straight run of trim would cut across every bend of the cloth it lies on."""
    widths = list(width) if isinstance(width,(list,tuple)) else [width]*len(path)
    fine, wide = [path[0]], [widths[0]]
    for a,b,v,w in zip(path,path[1:],widths,widths[1:]):
        n = max(1,int(hypot(b[0]-a[0],b[1]-a[1])/step+.99))
        fine += [(a[0]+(b[0]-a[0])*i/n,a[1]+(b[1]-a[1])*i/n) for i in range(1,n+1)]
        wide += [v+(w-v)*i/n for i in range(1,n+1)]
    raw_stroke(solid,fine,wide,paint,lift,thick,edge)


def array(points):
    return np.array([tuple(p) for p in points])


def smoothed(path, times=1):
    """A flat path with that many rounds of Catmull-Rom midpoints."""
    pts = [V((x,0,z)) for x,z in path]
    for _ in range(times):
        pts = smooth(pts)
    return [(p.x,p.z) for p in pts]


# ---- head ----------------------------------------------------------------------------------------------------------
# Her profile without the nose: how far each height of her face stands ahead of the middle of her head, mm. The chin is 0.
PROFILE = [(0,3.5),(.25,4.25),(.6,4.7),(1.0,4.75),(1.4,4.5),(1.75,4.62),(2.05,5.0),(2.3,5.02),(2.5,4.75),(2.75,5.0),(3.05,5.2),(3.35,5.05),(3.7,5.0),
           (4.2,5.3),(5.2,6.0),(6.2,6.4),(7.2,6.7),(8.0,6.95),(8.8,6.9),(10.2,6.3),(11.8,4.7),(12.9,2.4)]
# The plane of her cheeks behind it, half her breadth, and how far back the head goes. The cheek is hollow under the bone.
CHEEK = [(0,3.0,.8,2.6),(.3,3.6,1.4,2.2),(.75,4.0,1.8,1.6),(1.25,4.2,2.1,.9),(2.0,4.4,2.45,-.2),(3.1,4.6,2.8,-2.0),(4.0,4.9,3.25,-3.8),(5.4,5.3,4.0,-5.0),(6.7,5.7,4.35,-5.5),
         (7.7,6.0,4.4,-5.8),(9.9,5.75,4.4,-5.6),(11.6,4.3,3.6,-4.4),(12.9,2.2,1.9,-2.2)]
RIDGE = [(0,.55),(1.25,.5),(2.0,.42),(3.2,.36),(4.2,.4),(6.4,.5),(7.1,.6),(7.9,.8),(12.9,.8)]
ANGLES = [0,.07,.15,.24,.36,.52,.72,.98,1.25,1.55,1.9,2.3,2.72,pi]
ANGLES = ANGLES+[-a for a in ANGLES[-2:0:-1]]
# The nose: how far ahead, its ridge, its underside and half its breadth. A long convex bridge that turns under into a small tip.
NOSE = [(4.6,8.9,3.75,1.2),(5.6,8.7,3.75,1.35),(6.5,8.25,3.9,1.28),(7.4,7.55,4.05,1.12),(8.3,6.65,3.95,.94),(9.1,5.65,3.55,.76),(9.8,4.6,2.95,.56),(10.3,3.65,2.4,.36),(10.55,2.8,1.95,.17),(10.56,2.2,1.75,.05)]
EYE = 7.0, 4.35, 1.38           # its height, how far ahead it sits, and its radius


def skin(a, z, lift=0):
    """A point of her face, a radians round from the nose and z mm over the chin."""
    front, w, back = keyed(CHEEK,z)
    middle, deep = (front+back)/2, (front-back)/2
    out = (keyed(PROFILE,z)[0]-front)*np.exp(-(a/keyed(RIDGE,z)[0])**2)
    return V(((w+lift)*sin(a), -(middle+(deep+lift)*cos(a)+out), z))


def beside_nose(ahead, z, lift):
    """The point of her cheek that is ahead mm ahead of the middle of her head in profile."""
    front, _, back = keyed(CHEEK,z)
    return skin(acos(max(-1,min(1,(ahead-(front+back)/2)/((front-back)/2+lift)))),z,lift)


def face():
    """All shadow, and the round eye with a ring of the light of her vials."""
    model = Solid()
    model.loft([[skin(a,z) for a in ANGLES] for z,_ in PROFILE],lambda i,j: 'face')
    rings = []
    for ahead,top,low,w in NOSE:
        mid = low+(top-low)*.32
        rings.append([V((x*w,-ahead-d,z)) for x,z,d in ((0,top,0),(.38,top-(top-mid)*.12,0),(.72,top-(top-mid)*.55,0),(1,mid,0),(.82,low+(mid-low)*.3,0),(0,low,0),
                                                        (-.82,low+(mid-low)*.3,0),(-1,mid,0),(-.72,top-(top-mid)*.55,0),(-.38,top-(top-mid)*.12,0))])
    model.loft(rings,lambda i,j: 'face')
    eyes, (high,ahead,size), n = Solid(), EYE, 28
    for side in (-1,1):
        for paint,r,lift in (('halo',1.18,.14),('white',1.,.30)):
            start = len(eyes.vertices)
            ring = [beside_nose(ahead+size*r*.92*cos(t),high+size*r*1.05*sin(t),lift) for t in (tau*i/n for i in range(n))]
            eyes.vertices += [V((p.x*side,p.y,p.z)) for p in ring+[beside_nose(ahead,high,lift+.12)]]
            for i in range(n):
                eyes.faces.append((start+i,start+(i+1)%n,start+n))
                eyes.colors.append(paint)
    return model, eyes


def cheeks():
    """A faint light on either cheekbone, and the wings of her nose."""
    model = Solid()
    for side in (-1,1):
        bone = [V((p.x*side,p.y,p.z)) for p in (beside_nose(a,z,.06) for a,z in ((3.9,3.7),(2.6,4.3),(1.0,5.1),(-.8,6.1),(-2.2,7.2)))]
        leaf(model,smooth(smooth(bone)),[.50*sin(pi*(.04+.92*i/16))**.8 for i in range(17)],V((0,.55,-1)),'cheek',.12)
        # The wing of the nose.
        fold = [V((x*side,-y,z)) for x,y,z in ((1.12,6.0,4.05),(1.5,5.6,4.5),(1.42,5.5,5.3))]
        leaf(model,smooth(fold),[.12,.24,.26,.2,.05],V((0,-1,0)),'cheek',.4)
    return model


def hair():
    """A sleek black bob: a shell from temple to temple round the back of her head, cut to points, with a wine light on it."""
    model, count = Solid(), 41
    first, last = 1.62, tau-1.62
    rings = []
    for i in range(count):
        a = first+(last-first)*i/(count-1)
        round_ = a if a<=pi else a-tau
        behind = (1-cos(a))/2
        # The hem hangs in locks, each to its own point.
        lock = abs(((i*.25)%1)*2-1)
        low = .7-3.9*behind**1.3-1.7*lock*(1-.3*behind)
        outer, inner = [], []
        for k in range(10):
            t = k/9
            z = 11.6+(low-11.6)*t
            lift = .35+.95*sin(pi*min(1,t*1.1)*.62)+(.28 if lock>.45 else 0)*t
            flare = .75*max(0,t-.62)/.38
            p = skin(round_,max(3.2,min(12.4,z)),lift+flare+(1.2*max(0,t-.7)*behind))
            outer.append(V((p.x,p.y,z)))
            q = skin(round_,max(3.2,min(12.4,z)),lift-.75+flare)
            inner.append(V((q.x,q.y,z+(.25 if k==9 else 0))))
        rings.append(outer+inner[::-1])

    def tone(i, j):
        if j>=9:
            return 'hairdark'
        if i%4==0 and j>2:
            return 'hairdark'
        return 'hairlit' if j in (3,4) and i%4 in (1,2) and 3<i<count-4 else 'hair'
    model.loft(rings,tone)
    return model


# ---- the hat ---------------------------------------------------------------------------------------------------------
BRIM, PEAK, BACK = 18.4, 7.4, .10       # its radius, its height, and how far the crown leans back for each mm it stands over the rim
LEAN = radians(-1)                      # its front edge hangs lower
HAT = V((0,.1,10.6))                    # the middle of its rim, over her chin
VIALS = [(-14,4.2),(19,2.2),(-107,2.6),(107,3.7),(-129,5.2),(129,4.0)]         # degrees round from ahead, and how long the cord is
VEILS = dict(front=(24,47,11.6,3,4), back=(121,176,19.5,4,6))                   # of one side: from and to, degrees round the rim, length, cords, links


def slope(r):
    return .35+PEAK*max(0,1-r/BRIM)**1.45


def cone(a, r, lift=0.):
    """A point on top of the hat, a radians round from ahead and r mm from its axis."""
    return radial(a)*(r+lift*.4)+Z*(slope(r)+lift*.9)+Y*(BACK*slope(r))


def kasa():
    """Black lacquer that falls in a hollow curve from a gilded spire, twelve gilded ribs, a wine band and a rolled gilded rim."""
    model, n = Shape(), 96
    top = [(.9,0),(1.6,0),(2.3,0),(3.4,0),(5.2,0),(7.4,0),(9.8,0),(12.2,0),(14.3,0),(14.45,.10),(16.6,.10),(16.75,0),(17.7,0)]
    ring = lambda r,z: [radial(tau*j/n)*r+Z*z+Y*(BACK*max(0,z)) for j in range(n)]
    rows = [ring(r,slope(r)+up) for r,up in top]
    rows += [ring(r,z) for r,z in ((17.75,.52),(18.15,.72),(18.4,.42),(18.3,-.02),(17.9,-.2),(17.5,-.02))]
    rows += [ring(r,slope(r)-.55) for r in (15,10,5,1)]

    def tone(i, j):
        if i<8:
            return 'hatlit' if (j//8)%2 else 'hat'
        if i<13:
            return ('golddark','wine','golddark','hat','golddark')[i-8]
        return ('gold','goldlit','gold','golddark','golddark')[i-13] if i<18 else 'under'
    model.loft(rows,tone)

    def ribs():
        for k in range(12):
            a = tau*k/12
            side, rings = radial(a+pi/2), []
            for r in (1.7,3,5,7.5,10,12.5,14.4,16.9,17.8):
                p, w = cone(a,r), .10+.09*r/BRIM
                out = (radial(a)*.35+Z).normalized()
                rings.append([p-side*w,p-side*w*.7+out*.2,p+side*w*.7+out*.2,p+side*w])
            model.loft(rings,lambda i,j: 'gold' if j!=1 else 'goldlit')
    model.drawn(.25,ribs)

    def weave():
        # Two rows of stitches that sag between the ribs.
        for r in (6.4,10.6):
            for k in range(12):
                line = [cone(tau*(k+.08+.84*i/8)/12,r+.7*sin(pi*i/8),.05) for i in range(9)]
                model.cord(line,[.02]+[.075]*7+[.02],'golddark',n=5)
        # The crane feather painted on either side: a gilded shaft and its barbs.
        for flip in (-1,1):
            at = lambda x,r: cone(flip*radians(74)+x/max(4,r),r,.12)
            shaft = [at(-1.6+.33*i-.045*i*i,8.2+.72*i) for i in range(9)]
            leaf(model,smooth(shaft),[.05]+[.11]*14+[.03,.02],Z,'goldlit',.5)
            for i in range(2,8):
                for way in (-1,1):
                    a, b = shaft[i-1], shaft[min(8,i+1)]
                    on = (b-a).normalized()
                    across = Z.cross(on).normalized()*way
                    long = 1.5*sin(pi*(i-1)/7.2)+.35
                    leaf(model,smooth([shaft[i],shaft[i]+across*long*.55-on*.35,shaft[i]+across*long-on*1.1]),[.06,.15,.16,.12,.02],on,'gold',.4)
    model.drawn(0,weave)
    # The spire: a collar, a ring of pink light, and a tapering finial.
    crown = Y*(BACK*slope(0))
    base = slope(1.7)
    model.profile(crown+Z*base,X,Y,[(-.7,2.35,2.35),(-.3,2.5,2.5),(.25,2.2,2.2),(.3,1.85,1.85),(.75,1.7,1.7),(.8,1.75,1.75),(1.5,1.35,1.35),(1.95,.85,.85),(2.2,.6,.6),(2.6,.95,.95),(3.1,.9,.9),(3.45,.5,.5),(4.9,.22,.22),(5.9,.04,.04)],
                  ['gold','goldlit','golddark','soul','golddark','gold','gold','golddark','gold','goldlit','gold','goldlit','gold'],n=20)
    return model


# ---- flat patterns ---------------------------------------------------------------------------------------------------
def mon(size=1.):
    """Her crest: a gilded ring round three feathers. In the XZ plane, its face toward -Y."""
    model, s = Shape(), size
    model.profile(V(),X,Z,[(-.3,2.0*s,2.0*s),(.15,2.05*s,2.05*s),(.42,1.9*s,1.9*s),(.5,1.62*s,1.62*s),(.30,1.52*s,1.52*s),(.32,.05,.05)],
                  ['golddark','gold','goldlit','golddark','winedark'],n=28)

    def crest():
        for turn,long in ((-.62,1.25),(0,1.45),(.62,1.25)):
            way = V((sin(turn),0,cos(turn)))
            base = V((0,-.42,-.95*s))
            path = [base,base+way*long*.55*s,base+way*long*1.15*s+X*(.18*sin(turn)*s),base+way*long*1.62*s]
            leaf(model,smooth(path),[w*s for w in (.10,.26,.36,.40,.36,.22,.02)],V((cos(turn),0,-sin(turn))),'goldlit',.3)
    model.drawn(0,crest)
    return model


def offset(outline, first, last, inset):
    """The points of an outline from first to last, moved inward (to the left of the way they run when the outline is counter-clockwise) by inset."""
    pts = outline[first:last+1]
    out = []
    for i,p in enumerate(pts):
        a, b = pts[max(0,i-1)], pts[min(len(pts)-1,i+1)]
        dx, dz = b[0]-a[0], b[1]-a[1]
        size = hypot(dx,dz) or 1
        out.append((p[0]-dz/size*inset,p[1]+dx/size*inset))
    return out


# The coat hangs from the sash in panels. Of one side: from and to, degrees round from ahead, the breadth of the pattern and its length.
PANELS = dict(front=(5,68,10.4,28.), side=(54,122,11.6,22.5), tail=(107,177,12.4,44.))
# Their hems, from the front edge to the back one: the points of a wing's edge, and a swallow's tail.
HEMS = dict(front=[(.0,-23.4),(1.2,-27.8),(3.2,-25.0),(5.4,-23.4),(7.6,-23.0),(9.0,-23.4),(10.4,-22.2)],
            side=[(0,-20.4),(1.9,-22.3),(3.9,-20.8),(5.6,-20.2),(7.6,-21.8),(9.6,-20.6),(11.6,-19.6)],
            tail=[(0,-20.0),(2.0,-24.0),(3.8,-29.0),(5.4,-34.0),(6.9,-39.8),(8.4,-43.8),(9.4,-39.6),(10.8,-34.6),(12.4,-30.4)])


def coat_cloth(name):
    """One panel of the coat, flat: x from its front edge back, z down from the sash. Black, with wine let into it, a gilded hem and a thread of pink."""
    _,_,wide,long = PANELS[name]
    flat = Shape()
    hem = HEMS[name]
    outline = [(0,.4)]+hem+[(wide,.4)]
    if name=='front':
        shapes = [('wine',smoothed([(0,-5.5),(.9,-10.5),(1.6,-15.0),(3.0,-18.8),(5.6,-21.4),(9.0,-23.4)],1)+[(7.6,-23.0),(5.4,-23.4),(3.2,-25.0),(1.2,-27.8),(0,-23.4)])]
    elif name=='tail':
        shapes = [('wine',[(5.4,-34.0),(5.4,-27.0),(6.2,-20.0),(7.7,-12.0),(8.8,-20.0),(9.6,-27.0),(9.9,-34.0),(9.4,-39.6),(8.4,-43.8),(6.9,-39.8)])]
    else:
        shapes = []
    panel(flat,outline,'cloth',shapes,cell=1.5,lift=(-.12,.34),back={'cloth':'lining','wine':'lining'},edge='golddark')

    def folds():
        # Pressed in, from the sash down: dark in the fold, with a little light beside it.
        for x0,x1,z1,w in dict(front=((2.0,2.6,-13.5,.17),(7.0,7.6,-17.0,.19),(9.1,9.5,-14.0,.16)),side=((1.0,.7,-12.0,.15),(2.6,2.2,-16.0,.18),(5.2,5.0,-9.5,.15),(7.4,7.7,-8.5,.13),(9.7,10.2,-15.5,.17)),
                               tail=((2.4,3.4,-19.0,.17),(5.2,5.0,-24.0,.18),(10.2,10.6,-25.0,.18)))[name]:
            line = smoothed([(x0,-.6),((x0+x1)/2+.15,z1*.5),(x1,z1)],2)
            swell = [w*sin(pi*(.10+.88*i/(len(line)-1)))**.7 for i in range(len(line))]
            stroke(flat,line,swell,'clothdark',lift=.34,thick=.10)
            stroke(flat,[(x+.30,z*.92-.5) for x,z in line],[v*.45 for v in swell],'clothlit',lift=.34,thick=.09)
    flat.drawn(0,folds)

    def trim():
        run = [(0,-1.5)]+hem+[(wide,-1.5)]
        inner = offset(run,0,len(run)-1,.62)
        stroke(flat,smoothed(inner,1),.20,'gold',lift=.34,thick=.16)
        stroke(flat,smoothed(offset(run,1,len(run)-2,1.15),1),.075,'soul',lift=.34,thick=.13)
        if name=='tail':
            stroke(flat,smoothed([(7.7,-8.0),(7.75,-18.0),(8.0,-28.0),(8.3,-38.0)],2),.14,'gold',lift=.36,thick=.16)
            for k in range(7):
                z = -17.5-3.2*k
                for way in (-1,1):
                    stroke(flat,smoothed([(7.8+.05*k,z),(7.8+.05*k+way*.75,z+.9),(7.8+.05*k+way*(1.25 if k<5 else .8),z+2.1)],1),.075,'golddark',lift=.36,thick=.12)
        elif name=='front':
            stroke(flat,smoothed([(4.4,-1.5),(4.9,-7.0),(6.0,-12.5),(8.4,-17.4)],2),.11,'golddark',lift=.34,thick=.14)
            flat.profile(V((1.9,-.4,-22.4)),X,Z,[(-.1,.55,.85),(.22,.5,.78),(.34,.28,.45)],['gold','goldlit'],n=4)
            flat.profile(V((1.9,-.6,-22.4)),X,Z,[(0,.27,.44),(.2,.2,.33)],['soul'],n=4)
        else:
            # A folded feather sewn into the hem.
            line = smoothed([(8.4,-10.6),(7.6,-13.6),(6.0,-16.6),(3.6,-18.8)],2)
            stroke(flat,line,.10,'gold',lift=.34,thick=.14)
            for k in range(2,len(line)-2,2):
                (x0,z0),(x1,z1) = line[k-1], line[k+1]
                dx, dz = (x1-x0)/hypot(x1-x0,z1-z0), (z1-z0)/hypot(x1-x0,z1-z0)
                for way in (-1,1):
                    long_ = .5+.95*sin(pi*k/(len(line)-1))
                    stroke(flat,[(x0,z0),(x0+dx*.7-dz*way*long_*.6,z0+dz*.7+dx*way*long_*.6),(x0+dx*1.7-dz*way*long_,z0+dz*1.7+dx*way*long_)],[.05,.09,.02],'golddark',lift=.34,thick=.12)
    flat.drawn(0,trim)
    return Flat(flat,wide,long)


APRON = 9.6, 21.
def apron_cloth():
    """What hangs between her knees: a wine lappet to a point, bordered in gold and lined with black."""
    flat, (wide,long) = Shape(), APRON
    outline = [(-4.6,.4),(-4.3,-9.0),(-3.9,-15.4),(-2.2,-17.6),(0,-20.8),(2.2,-17.6),(3.9,-15.4),(4.3,-9.0),(4.6,.4)]
    inner = [(-3.3,.4),(-3.1,-9.0),(-2.85,-14.5),(-1.5,-16.2),(0,-18.6),(1.5,-16.2),(2.85,-14.5),(3.1,-9.0),(3.3,.4)]
    panel(flat,outline,'winedark',[('wine',inner)],cell=1.5,lift=(-.1,.28),back={'wine':'lining','winedark':'lining'},edge='golddark')

    def trim():
        stroke(flat,smoothed(offset(outline,1,7,.45),1),.17,'gold',lift=.28,thick=.15)
        stroke(flat,[(0,-3),(0,-15.2)],.09,'golddark',lift=.28,thick=.13)
        for k in range(4):
            for way in (-1,1):
                stroke(flat,smoothed([(0,-6.2-2.3*k),(way*.8,-5.3-2.3*k),(way*1.7,-3.9-2.3*k)],1),.08,'golddark',lift=.28,thick=.12)
    flat.drawn(0,trim)
    return Flat(flat,wide,long,from_x=-wide/2)


def veil_cloth(name, side):
    """A wine veil of the hat, x from its front edge round the rim: a gilded border, a thread of pink, and a hem cut like a swallow's tail. The two of a
    pair are not alike."""
    a,b,long,_,_ = VEILS[name]
    wide = radians(b-a)*(BRIM-1)
    more = VEIL_MORE[name] if side=='Left' else 0
    long = long+more
    flat = Shape()
    if name=='front':
        outline = [(0,0),(-.1,-long*.55),(.5,-long*.86),(1.5,-long*.93),(2.7,-long*.80),(4.2,-long*.86),(5.6,-long*.99),(wide+.5,-long*.90),(wide+.1,-long*.5),(wide,0)]
    else:
        outline = [(0,0),(-.5,-long*.4),(-1.0,-long*.80),(1.4,-long*.86),(4.0,-long*.80),(6.4,-long*.72),(9.0,-long*.83),(12.2,-long*.995),(14.6,-long*.90),(wide+1.2,-long*.74),(wide+.4,-long*.4),(wide,0)]
    panel(flat,outline,'wine',cell=1.4,lift=(-.1,.18),back={'wine':'lining'},edge='winedark')

    def trim():
        last = len(outline)-1
        stroke(flat,smoothed(offset(outline,0,last,.55),1),.14,'gold',lift=.18,thick=.13)
        stroke(flat,smoothed(offset(outline,1,last-1,1.0),1),.06,'soul',lift=.18,thick=.12)
        # Folds that run down from the rim.
        for k,x in enumerate((.3,.62) if name=='front' else (.2,.42,.63,.84)):
            stroke(flat,smoothed([(wide*x,-.8),(wide*x+.2,-long*.35),(wide*x+(.5 if k%2 else -.3),-long*.66)],2),[.02]+[.13]*7+[.02],'winedark',lift=.18,thick=.10)
    flat.drawn(0,trim)
    return Flat(flat,wide,long), wide, long


VEIL_MORE = dict(front=1.8, back=3.0)

# ---- her front, flat: x mm across as it is seen from ahead, z mm above the deck in the bind pose --------------------------------------------
HEIGHTS = [42.9,47.7,54.,59.9,63.2,65.5,67.1]       # of the sections of her trunk
BREADTHS = [6.0,5.0,5.0,6.1,6.3,4.7,2.8]            # and how far each reaches to either side


def breast():
    """A pale collar, wine lapels edged in gold, the left one over the right, and the strap of her satchel."""
    flat = Shape()

    def lapel(line, wide, paint, lift, edges):
        left, right = offset(line,0,len(line)-1,wide), offset(line,0,len(line)-1,-wide)
        panel(flat,left+right[::-1],paint,cell=1.3,lift=(-.3,lift))
        for run in edges:
            flat.drawn(0,lambda run=run: stroke(flat,offset(line,0,len(line)-1,run*wide*.86),.14,'gold',lift=lift,thick=.18))
    # Under everything the pale burial collar, a hand's breadth of it at the throat.
    lapel(smoothed([(-3.1,67.0),(-2.2,64.0),(-.6,60.6),(.9,57.8)],2),.95,'ivory',.18,())
    lapel(smoothed([(3.1,67.0),(2.2,64.0),(.6,60.6),(-.9,57.8)],2),.95,'ivory',.30,())
    lapel(smoothed([(-4.6,66.0),(-3.7,63.0),(-1.9,59.0),(.6,54.6),(2.6,50.6),(3.6,47.8)],2),1.15,'wine',.42,(1,))
    lapel(smoothed([(4.6,66.0),(3.7,63.0),(1.9,59.0),(-.6,54.6),(-2.6,50.6),(-3.6,47.8)],2),1.2,'wine',.66,(1,-1))
    # The strap runs from her left shoulder to her right hip.
    lapel(smoothed([(5.6,63.4),(3.4,58.6),(.4,54.0),(-2.8,50.4),(-5.0,48.2)],2),.62,'lacquer',1.0,())

    def stitches():
        line = smoothed([(5.6,63.4),(3.4,58.6),(.4,54.0),(-2.8,50.4),(-5.0,48.2)],2)
        for side in (-1,1):
            stroke(flat,offset(line,0,len(line)-1,side*.42),.07,'gold',lift=1.0,thick=.16)
    flat.drawn(0,stitches)
    # The seal on her breast: a gilded ring round a pink light.
    at = V((-1.15,-.62,56.0))
    flat.profile(at,X,Z,[(0,1.15,1.15),(.45,1.1,1.1),(.62,.85,.85),(.4,.72,.72),(.42,.05,.05)],['gold','goldlit','golddark','winedark'],n=20)
    flat.drawn(0,lambda: flat.profile(at-Y*.42,X,Z,[(0,.52,.52),(.2,.4,.4)],['soul'],n=12))
    p = array(flat.vertices)
    model = Flat(flat,1,1)
    model.v = 1-np.interp(p[:,2],HEIGHTS,range(7))/6
    model.u = .5+np.degrees(np.arcsin(np.clip(p[:,0]/np.interp(p[:,2],HEIGHTS,BREADTHS),-.97,.97)))/200
    return model


# ---- the mantle --------------------------------------------------------------------------------------------------------
YOKE = 25., 9.4
def yoke_cloth():
    """What the feathers hang from, x from its open front round one shoulder to the middle of her back: wine, bordered in gold, over an ivory edge."""
    flat, (wide,long) = Shape(), YOKE
    lobes = 6
    hem = []
    for i in range(lobes):
        x0, x1 = wide*i/lobes, wide*(i+1)/lobes
        hem += [(x0+(x1-x0)*f,-long+1.0+dz) for f,dz in ((0,.45),(.25,.0),(.5,-.35),(.75,.0))]
    hem.append((wide,-long+1.9))
    outline = [(0,.2)]+hem+[(wide,.2)]
    middle = [(.9,.2),(1.0,-long*.70),(3.0,-long*.80),(wide*.5,-long*.82),(wide,-long*.80),(wide,.2)]
    panel(flat,outline,'ivory',[('wine',middle)],cell=1.4,lift=(-.35,.42),back={'ivory':'lining','wine':'lining'},edge='ivoryshade')

    def trim():
        stroke(flat,smoothed(middle[:5],2),.19,'gold',lift=.42,thick=.18)
        for i in range(1,lobes):
            x = wide*i/lobes
            stroke(flat,[(x,-long*.85),(x,-long+1.5)],[.09,.04],'bone',lift=.42,thick=.10)
    flat.drawn(0,trim)
    return Flat(flat,wide,long)


FEATHERS = 7                                            # of one wing
LONG = [20.5,25.5,29.5,32.,32.,29.,25.]                 # from the one behind her shoulder to the one beside her spine
FOLDED, OPEN = (9,40), (28,148)                         # how far the first and the last sweep back from hanging, degrees
SHUT = (-114,-6), (14,-40)                                # shut they come round to the front and close to an almond: the first and the last at the root, and at the tip
RAISED = 8, 70                                          # at 2: how far the first and the last stand over level, to her left and her right
CLOSED = [54.,53.,51.,48.,45.,41.,37.]                 # how long they are when they are shut
PLUME = [(0,.55),(.12,.80),(.4,1.02),(.66,1.04),(.82,.86),(.92,.56),(.975,.28),(1,.03)]
# Across a feather, from its leading edge round: how far out, in half breadths, and how thick, mm.
# The lining begins a little inside the edge, or it peeps out along it.
PLUME_AT = np.array([(-1,0),(-.55,.30),(-.08,.34),(0,.50),(.08,.34),(.55,.30),(1.0,0),(.88,-.09),(.5,-.16),(0,-.2),(-.5,-.16),(-.88,-.09)])
PLACES = [0,.05,.12,.2,.3,.4,.5,.58,.64,.70,.78,.85,.875,.91,.945,.975,1]


def feather_tone(tip, lit, inside):
    """The paint of a feather of cloth (plume): its shaft, one half lighter than the other, and a tip dipped in wine under a line of gold."""
    dip, line = PLACES.index(.875), PLACES.index(.85)

    def tone(i, j):
        if 7<=j<=10:
            return 'winedark' if tip and i>=dip else inside
        if tip and i>=dip:
            return 'winelit' if j in (0,11) else 'wine'
        if tip and i==line:
            return 'gold'
        if j in (2,3):
            return 'bone'
        return 'ivoryshade' if j in (5,6) or (j==4 and not lit) else 'ivorylit' if j in (0,11) else 'ivory'
    return tone


# The vials, from the neck down: how far, and how wide. The scarf, across. The gaiters: how far down the shin, how wide, how far the front dips, and the calf.
GLASS = np.array([(-.35,.22),(-.2,.42),(.15,.42),(.3,.78),(.75,.92),(.95,.80),(1.05,.66),(1.35,1.02),(1.95,1.38),(2.7,1.44),(3.45,1.20),(4.0,.78),(4.05,.92),(4.35,.80),(4.5,.38),(5.0,.26),(5.3,.03)])
GLASS_TONES = ['gold','goldlit','gold','goldlit','gold','golddark','glassdark','glassdark','glass','glass','glass','golddark','goldlit','gold','gold','goldlit']
SILK = np.array([(-1,-.16),(-.80,-.20),(-.10,-.26),(.10,-.26),(.72,-.20),(1,-.16),(1,.16),(.72,.20),(.10,.26),(-.10,.26),(-.80,.20),(-1,.16)])
SILK_TONES = ('wine','winelit','winelit','wine','winedark','winedark','wine','winelit','winelit','wine','winedark','winedark')
GAITER = np.array([(.215,.95,-.5,0),(.22,1.27,-.6,.04),(.245,1.33,-.6,.05),(.28,1.27,-.6,.06),(.285,1.10,-.5,.08),(.40,1.04,0,.24),(.56,.93,0,.18),(.72,.78,0,.06),(.84,.70,0,0),
                   (.845,.84,.3,0),(.875,.86,.3,0),(.905,.84,.4,0),(.91,.70,.4,0),(1.0,.72,0,0),(1.05,.58,0,0)])
GAITER_TONES = ('golddark','gold','goldlit','golddark','wrap','wrap','wrap','wrap','golddark','gold','goldlit','golddark','cloth','cloth')
BRACER_TONES = ('golddark','gold','goldlit','golddark','wrap','wrap','golddark','gold','goldlit','gold','golddark')


# ---- the satchel -------------------------------------------------------------------------------------------------------
def satchel():
    """Her dispatch case: black lacquer, a wine flap edged in gold, a glowing seal, and the corner of a letter. In the XZ plane, its face toward -Y."""
    model = Shape()
    box = lambda c,w,h,stations,tones,bevel: model.profile(c,X,Z,[(d,w*s,h*s) for d,s in stations],tones,bevel=bevel)
    # A letter that did not fit.
    panel(model,[(.6,2.2),(3.4,2.0),(3.7,4.5),(1.0,4.9)],'ivory',cell=1.2,lift=(-.3,.1),edge='ivoryshade')
    box(V(),4.2,3.5,[(-1.2,.93),(-1.0,1.),(1.0,1.),(1.25,.93)],['lacquer','lacquer','lacquerlit'],.78)
    flap = [(-4.3,3.3),(-4.35,.4),(-2.6,-.7),(0,-2.0),(2.6,-.7),(4.35,.4),(4.3,3.3),(2.9,3.75),(-2.9,3.75)]
    panel(model,flap,'wine',cell=1.2,lift=(1.0,1.62),edge='winedark')

    def trim():
        stroke(model,smoothed(offset(flap,0,6,.42),1),.15,'gold',lift=1.62,thick=.16)
        for x in (-3.6,3.6):
            model.profile(V((x,-1.25,-2.9)),X,Z,[(-.2,.62,.62),(.12,.55,.55)],['gold'],n=4)
        for x in (-2.0,2.0):
            stroke(model,[(x,-1.4),(x*.98,-3.2)],.12,'golddark',lift=1.22,thick=.14)
    model.drawn(0,trim)
    model.profile(V((0,-1.5,-.75)),X,Z,[(0,1.15,1.3),(.5,1.1,1.25),(.66,.85,1.0)],['gold','goldlit'],n=16)
    model.drawn(0,lambda: model.profile(V((0,-2.05,-.75)),X,Z,[(0,.78,.95),(.25,.66,.82),(.32,.3,.4)],['soul','hot'],n=16))
    return model


# ---- boots ---------------------------------------------------------------------------------------------------------------
def boot():
    """A split-toed boot on a thin lacquered sole: a slim ankle, a high instep, two toes that turn up a little, each in a gilded claw. The origin is her ankle."""
    shoe = Shape()
    # From heel to toe: how far ahead, half the breadth, the height of the instep, and how far the sole has lifted.
    form = [(-2.8,1.2,-2.4),(-2.5,1.75,-.5),(-1.6,2.05,1.5),(-.2,2.1,2.1),(1.3,2.1,1.0),(2.8,2.2,-.5),(4.4,2.35,-1.75),(5.8,2.4,-2.5),(7.0,2.3,-2.95)]
    rings = []
    for ahead,half,top in form:
        ring = [V((half*cos(a),-ahead,-4.5+(top+4.5)*max(0,sin(a))**.8)) for a in (pi*i/12 for i in range(13))]
        rings.append(ring+[V((-half*.9,-ahead,-4.65)),V((half*.9,-ahead,-4.65))])
    shoe.loft(rings,lambda i,j: 'cloth')
    # The two toes: the big one on the inside is the same on both feet, so one model serves for either.
    for side,wide,long in ((-1,1.22,2.7),(1,1.0,2.2)):
        toe = []
        for t,w,h in ((-.12,1,1),(.2,1.04,1.02),(.55,1,.9),(.85,.75,.66),(1,.36,.4)):
            c = V((side*(1.18+.06*t),-(6.9+long*t),-4.55+.5*max(0,t-.3)))
            toe.append([c+V((wide*w*cos(a),0,(1.72*h)*max(-.05,sin(a)))) for a in (tau*i/14 for i in range(14))])
        shoe.loft(toe,lambda i,j: 'cloth' if i<2 else 'gold' if i==2 else 'goldlit')
    shoe.profile(V((0,.3,0)),X,Y,[(-1.6,1.95,2.45),(-.2,1.8,2.1),(.9,1.62,1.75),(1.4,1.1,1.1)],['cloth','cloth','cloth'],n=20)
    edge = [(half+.26,-ahead) for ahead,half,_ in form]
    line = edge+[(1.9,-8.9),(1.15,-9.35),(.25,-8.6),(-.25,-8.8),(-1.15,-9.85),(-2.1,-9.2)]+[(-x,y) for x,y in edge[::-1]]+[(0,3.05)]
    shoe.loft([[V((x*s,y*(1 if s==1 else .985),z)) for x,y in line] for z,s in ((-5.4,.96),(-5.2,1),(-4.72,1),(-4.5,.96))],['sole','sole','golddark'])

    def seams():
        shoe.cord([V((0,-y,z+.05)) for y,z in ((7.1,-2.95),(5.8,-2.45),(4.4,-1.7),(2.8,-.42),(1.3,1.1))],.10,'gold',n=6)
        for y0,y1,w in ((3.2,.6,.26),(1.6,-1.1,.26)):
            path = []
            for i in range(17):
                a = pi*i/16
                y = y0+(y1-y0)*sin(a)
                half, top = (np.interp(y,[p[0] for p in form],[p[k] for p in form]) for k in (1,2))
                path.append(V(((half+.08)*cos(a),-y,-4.4+(top+4.55)*max(0,sin(a))**.8)))
            shoe.cord(path,w,'wine',n=6)
    shoe.drawn(.4,seams)
    return shoe


# ---- the knives -----------------------------------------------------------------------------------------------------------
def knife(guard, reach):
    """A Courier Kunai, +X from the middle of the fist to the point, the edge on -Z: a long black leaf with three thorns on its back, a pink edge, an ivory guard
    like two open wings, a wine grip wound with gold, and a ring at the pommel. The
    slip of silk in the ring hangs by itself (slips)."""
    w = Shape()
    start, long = guard-.45, reach-guard+.45
    # The grip and its winding.
    w.profile(V(),Y,Z,[(-3.4,.62,.72),(-3.1,.78,.92),(guard-1.6,.74,.88),(guard-1.4,.6,.7)],['winedark','wine','winedark'],n=16)

    def cord():
        for way in (1,-1):
            path = [V((-3.0+(guard+1.5)*i/60,.80*cos(way*tau*i/16),.95*sin(way*tau*i/16))) for i in range(61)]
            w.cord(path,.10,'gold',n=5)
    w.drawn(0,cord)
    w.profile(V(),Y,Z,[(-3.95,.6,.7),(-3.8,.9,1.05),(-3.35,.9,1.05),(-3.2,.7,.8)],['gold','goldlit','gold'],n=16)
    w.ring(V((-5.35,0,0)),X,Z,1.28,.36,'gold')
    # The guard: two swept wings of ivory and a pink stone.
    for flip in (-1,1):
        span = [V((x,0,z*flip)) for x,z in ((guard-.55,.35),(guard-.5,1.4),(guard-.95,2.5),(guard-1.9,3.35),(guard-3.0,3.7))]
        leaf(w,smooth(span),[.78,.80,.76,.66,.52,.40,.26,.14,.02],X,lambda i,j: 'ivorylit' if j in (0,1,7) else 'ivoryshade' if j in (3,4) else 'ivory',.62)
    w.profile(V((guard-.55,0,0)),Y,Z,[(-.85,.7,.8),(-.6,1.0,1.15),(.35,1.0,1.15),(.8,.62,.85)],['golddark','ivory','gold'],n=16)
    for side in (-1,1):
        w.drawn(0,lambda side=side: w.profile(V((guard-.65,side*.98,0)),X,Z*side,[(-.1,.5,.5),(.12,.38,.38)],['soul'],n=12))
    # The leaf: its edge and its back, as fractions of its length and mm.
    belly = [(0,.95),(.06,1.25),(.16,1.75),(.36,2.05),(.58,1.78),(.78,1.2),(.92,.55),(1,0)]
    back = [(0,1.0),(.10,1.3),(.155,2.0),(.18,2.75),(.215,1.75),(.33,1.62),(.375,2.6),(.41,1.6),(.55,1.42),(.595,2.15),(.63,1.25),(.80,.82),(.92,.40),(1,0)]
    count, rings = 60, []
    marks = sorted({round(i/count,4) for i in range(count+1)}|{t for t,_ in back}|{t for t,_ in belly})
    for t in marks:
        low, high = -np.interp(t,*zip(*smoothed(belly,1))), np.interp(t,*zip(*back))
        flat_ = min(high,keyed([(0,1.0),(.1,1.25),(.5,1.2),(.8,.72),(.92,.36),(1,0)],t)[0])
        x, thick = start+long*t, .40*min(1,(1-t)*7+.02)
        rings.append([V((x,y*thick,z)) for y,z in ((-.05,low),(-.35,low*.66),(-1,low*.10),(-.72,flat_*.72),(-.42,high),(.42,high),(.72,flat_*.72),(1,low*.10),(.35,low*.66),(.05,low))])
    w.loft(rings,lambda i,j: ('edge','steel','steeldark','steeldark','steeldark','steeldark','steeldark','steel','edge','edgehot')[j])
    for side in (-1,1):
        # The hot line of the edge, and a gilded vein down the leaf.
        hot = [V((start+long*t,side*.10,-np.interp(t,*zip(*smoothed(belly,1)))*.90)) for t in np.linspace(.05,.985,24)]
        w.drawn(0,lambda hot=hot: w.cord(hot,[.05]+[.12]*22+[.03],'edgehot',n=5))
        vein = [V((start+long*t,side*.40,.18*sin(t*9))) for t in np.linspace(.03,.70,12)]
        w.drawn(0,lambda vein=vein: w.cord(vein,[.10]*8+[.08,.06,.04,.02],'gold',n=5))
        light = [V((start+long*t,side*.34,.62)) for t in np.linspace(.04,.60,9)]
        w.drawn(0,lambda light=light: w.cord(light,[.02,.08,.09,.09,.08,.07,.05,.03,.02],'steellit',n=5))
    return w


def kunai():
    return knife(GUARD,REACH)


def off_kunai():
    # Its hit line starts nearer her fist, so the guard would sit in her fingers. The knife is the same: only its leaf is 1.5 mm shorter.
    return knife(GUARD-.35,OFF_REACH)


# ---- the costume -----------------------------------------------------------------------------------------------------------
# How it is made fast. Nothing here loops over vertices. A part is made of blocks: grids of points, rows of rings, whose faces, paints and ink are worked out
# once (Blocks) and whose points alone are new in each drawing. All parts that are always there are one mesh for each stretch of the body (pile), with only the
# paints it uses. The cords of all cloth are advanced together (settle_cords). Steps that are not drawn only build the guides of the cords.
BELT = .92                      # the section of her trunk the coat hangs from, under the sash
LINKS = 9                       # of a cord of the coat
SKIRT = 15.5, 5.9, 9.4, 11      # the pleated wine skirt under it: its length, its breadth at the belt and at the hem, and its folds
REST = .10                      # how far the coat stands out at rest, radians
RIGID = ('Mask','Cheeks','Hair','Right boot','Left boot')      # mounted once on a bone
ALONE = ('Right ','Left ')      # parts with a mesh of their own: hands and slips of silk, which are not in every drawing


def unit(a):
    return a/np.maximum(1e-9,np.sqrt((a*a).sum(-1,keepdims=True)))


def vec(v):
    return np.array((v.x,v.y,v.z))


def halved(p):
    """Catmull-Rom midpoints of a path (n, 3), as costume.smooth."""
    a, b = np.concatenate([p[:1],p[:-2]]), np.concatenate([p[2:],p[-1:]])
    out = np.empty((2*len(p)-1,3))
    out[::2] = p
    out[1::2] = (p[:-1]+p[1:])*.5625-(a+b)*.0625
    return out


def ways(p):
    """The way paths run at each of their points. The points are on the axis before the last."""
    d = np.empty_like(p)
    d[...,1:-1,:] = p[...,2:,:]-p[...,:-2,:]
    d[...,0,:], d[...,-1,:] = p[...,1,:]-p[...,0,:], p[...,-1,:]-p[...,-2,:]
    return unit(d)


def square_to(on, reference):
    """Unit vectors square to on, as near to reference as they can be, and those square to both."""
    u = unit(reference-on*(on*reference).sum(-1,keepdims=True))
    return u, np.cross(on,u)


def read(path, t):
    """Points of a path (n, 3) at places t from 0 to 1."""
    x = np.clip(np.asarray(t,float),0,1)*(len(path)-1)
    i = np.minimum(len(path)-2,x.astype(int))
    f = (x-i)[...,None]
    return path[i]*(1-f)+path[i+1]*f


def table(rows, t):
    return np.interp(t,[r[0] for r in rows],[r[1] for r in rows])


def tube(path, radii, reference, sides):
    """Rings round a path (n, 3). They start at reference, so nothing turns about a limb from one drawing to the next."""
    u, v = square_to(ways(path),reference)
    a = tau*np.arange(sides)/sides
    r = np.broadcast_to(np.asarray(radii,float),(len(path),))[:,None,None]
    return path[:,None]+(u[:,None]*np.cos(a)[None,:,None]+v[:,None]*np.sin(a)[None,:,None])*r


LEAF = np.array(((1,0),(.55,.8),(0,1),(-.55,.8),(-1,0),(-.55,-.8),(0,-1),(.55,-.8)))


def blade(path, widths, reference, thick=.42):
    """kuroe_parts.leaf as a grid: a flat pointed strip with a ridge. reference is the way its width runs."""
    u, v = square_to(ways(path),reference)
    w = np.asarray(widths,float)[:,None,None]
    return path[:,None]+u[:,None]*(LEAF[:,0][None,:,None]*w)+v[:,None]*(LEAF[:,1][None,:,None]*thick*w)


class Blocks:
    """The faces, paints and ink of a part made of grids (rows, round, 3): [(grid, tone(i, j), ink, loop)]."""
    def __init__(self, blocks):
        self.faces, self.colors, ink, start = [], [], [], 0
        for grid,tone,weight,loop in blocks:
            rows, n = grid.shape[:2]
            for i in range(rows if loop else rows-1):
                a, b = start+i*n, start+((i+1)%rows)*n
                self.faces += [(a+j,a+(j+1)%n,b+(j+1)%n,b+j) for j in range(n)]
                self.colors += [tone(i,j) for j in range(n)]
            if not loop:
                end = start+(rows-1)*n
                self.faces += [tuple(range(start,start+n)),tuple(range(end,end+n))]
                self.colors += [tone(0,0),tone(rows-2,0)]
            ink.append(np.full(rows*n,float(weight)))
            start += rows*n
        self.ink = np.concatenate(ink)


def soft(n):
    """Each cell of a sheet twice and its four neighbours once."""
    m = n*2
    m[1:] += n[:-1]; m[:1] += n[:1]; m[:-1] += n[1:]; m[-1:] += n[-1:]
    m[:,1:] += n[:,:-1]; m[:,:1] += n[:,:1]; m[:,:-1] += n[:,1:]; m[:,-1:] += n[:,-1:]
    return m


class Sheet(Drape):
    """Raikon's Drape: the same normals, faster."""
    def __init__(self, grid, sign, soften=2):
        self.p = grid
        across, down = np.empty_like(grid), np.empty_like(grid)
        across[1:-1], across[0], across[-1] = grid[2:]-grid[:-2], grid[1]-grid[0], grid[-1]-grid[-2]
        down[:,1:-1], down[:,0], down[:,-1] = grid[:,2:]-grid[:,:-2], grid[:,1]-grid[:,0], grid[:,-1]-grid[:,-2]
        n = unit(np.cross(down,across)*sign)
        for _ in range(soften):
            n = unit(soft(n))
        self.n = n


def lifted_off(grid, sign, capsules, under=None, way=None):
    """Raikon's outside, once: a sheet moved out through any limb it is in, and off the points of another cloth below it."""
    out = Sheet(grid,sign,4).n
    if way is not None:
        out = unit(out+way)
    need = exits(grid,out,capsules)
    if under is not None:
        d = under[None,None]-grid[:,:,None]
        along = (d*out[:,:,None]).sum(-1)
        aside = np.sqrt(np.maximum(0,(d*d).sum(-1)-along**2))
        need = np.maximum(need,np.where(along<15,(along+1.)*np.clip(2.2-aside/2,0,1),0).max(2))
    if not need.any():
        return grid
    field = need
    for _ in range(5):
        field = np.maximum(need,soft(field)/6)
    return grid+out*field[...,None]


class TsugumiCostume(RaikonCostume):
    legs = 1.34                 # her thighs are drawn longer than the rig's (render.py): she stands as high as a crane
    memo = None

    def __init__(self, rig, body, emission, who):
        self.outer, self.hand_axes = {}, {}
        ArmorCostume.__init__(self,rig,body,emission,who)
        for name,index in self.paint.items():
            ramp = next((n for n in self.materials[index].node_tree.nodes if n.type=='VALTORGB'),None)
            if not ramp:
                continue
            ends = ramp.color_ramp.elements
            if name in UNLIT:
                ends[0].color = (1,1,1,1)
            elif name.startswith(('ivory','bone')):
                ends[0].color, ends[1].position = (.78,.70,.74,1), .24
            elif name.startswith(('gold','red','trim')):
                ends[0].color, ends[1].position = (.66,.58,.60,1), .3
            elif name.startswith(('wine','lining','plate')):
                ends[0].color, ends[1].position = (.62,.54,.62,1), .27
            else:
                ends[1].position = .27
        # A thin line of dusk pink runs down brow, nose, lips, chin and jaw. It fades out behind the cheek and under the hat.
        mask = self.parts['Mask']
        hull = mask.modifiers['Ink contour']
        self.materials[self.paint['rose']].use_backface_culling = True
        hull.material_offset, hull.thickness = self.paint['rose']-self.paint['face'], -.38*self.ink
        at = [v.co-self.skull for v in mask.data.vertices]
        self.share(mask,np.array([round(min(1,max(0,(1.0-p.y-1.5*max(0,p.z-2.7)*.45)/2.2))*min(1,max(0,(9.6-p.z)/.9)),1) for p in at]))
        self.mount('Cheeks','Head',cheeks().translate(self.skull),0)
        for name in RIGID:
            mesh = self.parts[name].data
            mesh.polygons.foreach_set('use_smooth',[True]*len(mesh.polygons))
            if name not in ('Mask','Cheeks'):
                mesh.set_sharp_from_angle(angle=radians(42))
                self.parts[name].modifiers['Ink contour'].thickness = -INNER*self.ink
        shoe = boot()
        self.share(self.parts['Right boot'],shoe.ink)
        self.share(self.parts['Left boot'],shoe.ink)
        self.flats = {('coat',n):coat_cloth(n) for n in PANELS}
        self.flats.update(apron=apron_cloth(),yoke=yoke_cloth(),breast=breast())
        self.veils = {(n,side):veil_cloth(n,side) for n in VEILS for side in SIDES}
        self.solid = dict(kasa=kasa(),mon=mon(),buckle=mon(1.12),satchel=satchel())
        self.points = {name:array(s.vertices) for name,s in self.solid.items()}
        self.eye_home = np.array([tuple(v.co) for v in self.eyes.data.vertices])-vec(self.skull)
        self.weights, self.sheets, self.steel, self.wing_now, self.scabbard_way = {}, {}, None, {}, None
        self.models, self.heaps, self.grips, self.queue, self.cords, self.slim, self.taking = {}, {}, {}, [], None, set(), None

    # ---- meshes ----
    def reset(self):
        super().reset()
        self.queue, self.cords = [], None

    def position(self, name):
        if self.memo is None:
            return super().position(name)
        key = 'at',name
        if key not in self.memo:
            self.memo[key] = super().position(name)
        return self.memo[key].copy()

    def frame(self, name):
        if self.memo is None:
            return super().frame(name)
        key = 'turn',name
        if key not in self.memo:
            self.memo[key] = super().frame(name)
        return self.memo[key]

    def axes_of(self, name):
        """A bone's turn as an array whose columns are its left, its back and its up in the world."""
        return np.array(self.frame(name).to_matrix())

    def thin(self, name):
        """Keep only the paints a mesh uses, and its line last: every paint on every mesh is one more thing to draw."""
        self.slim.add(name)
        data = self.parts[name].data
        used = np.empty(len(data.polygons),np.int32)
        data.polygons.foreach_get('material_index',used)
        kept, index = np.unique(used,return_inverse=True)
        paints = [data.materials[int(i)] for i in kept]+[self.materials[-1]]
        data.materials.clear()
        for m in paints:
            data.materials.append(m)
        data.polygons.foreach_set('material_index',index.astype(np.int32).ravel())
        data.update()

    def quiet(self, name):
        """The ink matters to the picture alone. Without this it would be worked out once more for every pose."""
        self.parts[name].modifiers['Ink contour'].show_viewport = False
        if name+' contour' in self.outer:
            self.outer[name+' contour'].hide_viewport = True

    def lay(self, name, parent, points, model, line=INNER, contour=True):
        """A part from an array of points. Those that are always there wait in a heap for the one mesh they share (pile)."""
        if not name.startswith(ALONE):
            self.heap.setdefault(parent,[]).append((points,model))
            return None
        if self.taking is not None:
            self.taking.append((name,parent,points,model))
        ob = super().lay(name,parent,points,model,line,contour)
        if name not in self.slim:
            self.thin(name)
            self.quiet(name)
        return ob

    def pile(self):
        for parent,items in self.heap.items():
            name = 'Heap '+parent
            if name not in self.heaps:
                whole, ink, start = Solid(), [], 0
                for points,model in items:
                    whole.faces += [tuple(start+i for i in f) for f in model.faces]
                    whole.colors += model.colors
                    own = getattr(model,'ink',None)
                    ink.append(np.ones(len(points)) if own is None else own)
                    start += len(points)
                whole.ink = np.concatenate(ink)
                self.heaps[name] = whole
            super().lay(name,parent,np.concatenate([p for p,_ in items]),self.heaps[name])
            if name not in self.slim:
                self.thin(name)
                self.quiet(name)

    def cast(self, name, parent, blocks):
        """A part from blocks [(grid, tone, ink, loop)]. Faces and paints are worked out the first time."""
        if name not in self.models:
            self.models[name] = Blocks(blocks)
        return self.lay(name,parent,np.concatenate([b[0].reshape(-1,3) for b in blocks]),self.models[name])

    def placed(self, name, parent, model, origin, turn):
        self.lay(name,parent,self.points[model]@np.asarray(turn).T+np.asarray(origin),self.solid[model])

    def fine(self, chains, columns, rows):
        """Read cords (count, links, 3) as a smooth sheet."""
        for axis,count,fine in ((0,chains.shape[0],columns),(1,chains.shape[1],rows)):
            if (count,fine) not in self.weights:
                self.weights[count,fine] = catmull(count,fine)
        return np.einsum('ac,bl,clx->abx',self.weights[chains.shape[0],columns],self.weights[chains.shape[1],rows],chains,optimize=True)

    def measure(self):
        """measure of wardrobe.py without its loop over the vertices of both boots."""
        graph = bpy.context.evaluated_depsgraph_get()
        sole = 1e9
        for side in SIDES:
            shoe = self.parts[side+' boot'].evaluated_get(graph)
            p = np.empty(3*len(shoe.data.vertices),np.float32)
            shoe.data.vertices.foreach_get('co',p)
            row = shoe.matrix_world[2]
            sole = min(sole,float((p.reshape(-1,3)@np.array(row[:3])).min()+row[3]))
        pads = {**PADS,**self.who.get('pads',{})}
        if getattr(self,'falls',False):
            pads.update(self.who.get('lying',{}))      # what she lies on
        body = min(sole,*((self.position(name).z-size)*.001 for name,size in pads.items()))
        return sole, body, [self.position(s+'Leg').lerp(self.position(s+'Foot'),.55) for s in SIDES]

    # ---- cords ----
    def solve(self, name, path, force, stiffness, drag, bodies=(), floor=None, leash=None):
        """Advance one cord toward its guide, or read it between two snapshots, as costume.py does. The advance waits for the others (settle_cords)."""
        path = np.asarray(path)
        if self.tween:
            before, after, part = self.tween
            a, b = before['chains'][name], after['chains'][name]
            return path[0]+a+(b-a)*part
        self.queue.append((name,path,force,stiffness,drag,bodies,floor,leash))
        return path

    def settle_cords(self):
        """Chain.step of costume.py for all cords together: a damped fall toward the guide, then five rounds of length, bend, bodies and deck."""
        queue = sorted(self.queue,key=lambda c:-len(c[1]))
        self.queue = []
        m, n = len(queue), len(queue[0][1])
        count = np.array([len(c[1])-1 for c in queue])
        guide = np.empty((m,n,3))
        for k,c in enumerate(queue):
            guide[k,:count[k]+1], guide[k,count[k]+1:] = c[1], c[1][-1]
        step = guide[:,1:]-guide[:,:-1]
        size = np.sqrt((step*step).sum(2))
        arc, way = size.sum(1)/count, step/np.maximum(1e-9,size)[...,None]
        leash = np.array([c[7] if c[7] is not None else -1. for c in queue])
        if self.cords is None:
            self.cords = dict(names=[c[0] for c in queue],count=count,p=guide.copy(),old=guide.copy(),long=arc)
        cords = self.cords
        p, old = cords['p'], cords['old']
        long = cords['long'] = np.where(leash>0,arc,cords['long'])
        force = np.array([tuple(c[2]) for c in queue])
        stiff, drag = (np.array([c[k] for c in queue])[:,None,None] for k in (3,4))
        t = (np.arange(1,n)[None]/count[:,None])[...,None]
        p[:,0] = guide[:,0]
        v = (p[:,1:]-old[:,1:])*drag
        old[:,1:] = p[:,1:]
        p[:,1:] += v+(guide[:,1:]-p[:,1:])*stiff*(1.3-.5*t)+force[:,None]*t
        live = [int((count>=i).sum()) for i in range(n)]
        widest = max(len(c[5]) for c in queue)
        bodies = []
        for b in range(widest):
            k = [i for i,c in enumerate(queue) if len(c[5])>b]
            found = [queue[i][5][b] for i in k]
            bodies.append((k,np.array([tuple(a) for a,_,_ in found])[:,None],np.array([tuple(z-a) for a,z,_ in found])[:,None],np.array([r for *_,r in found])[:,None,None]))
        floor = np.array([c[6] if c[6] is not None else -1e9 for c in queue])[:,None]
        for _ in range(5):
            for i in range(1,n):
                a = live[i]
                here, last = p[:a,i], p[:a,i-1]
                axis = here-last
                far = np.sqrt((axis*axis).sum(1))
                fix = axis*(1-long[:a]/np.maximum(1e-9,far))[:,None]
                if i>1:
                    last += fix*.38
                    here -= fix*.62
                else:
                    here -= fix
                bent = ((here-last)*way[:a,i-1]).sum(1)<.18*long[:a]
                if bent.any():
                    k = np.nonzero(bent)[0]
                    here[k] += (last[k]+way[k,i-1]*long[k,None]-here[k])*.48
            for k,head,side,radius in bodies:
                q = p[k,1:]
                s = np.clip(((q-head)*side).sum(2)/np.maximum(1e-3,(side*side).sum(2)),0,1)[...,None]
                off = q-head-side*s
                size = np.maximum(1e-6,np.sqrt((off*off).sum(2,keepdims=True)))
                p[k,1:] = q+off/size*np.maximum(0,radius-size)
            np.maximum(p[:,1:,2],floor,out=p[:,1:,2])
        # The mantle and its bells: their length changes with the pose, and they never swing far from rest.
        k = np.nonzero(leash>0)[0]
        off = p[k]-guide[k]
        size, most = np.maximum(1e-6,np.sqrt((off*off).sum(2))), .3+leash[k][:,None]*np.arange(n)[None]/count[k][:,None]
        p[k] = guide[k]+off*np.minimum(1,most/size)[...,None]

    def snapshot(self):
        c = self.cords
        return dict(velocity=self.velocity.copy(),turn=self.turn,drift=[],
                    chains={name:c['p'][k,:c['count'][k]+1]-c['p'][k,0] for k,name in enumerate(c['names'])})

    def waves(self, frame, rate, phase):
        """wave of raikon_parts.py for an array of phases."""
        if self.clip.get('loop') and not self.clip.get('pendulum'):
            frames = self.clip['frames']
            whole = self.clip.get('period',max(frames)-min(frames)+1)
            rate = max(1,round(rate*whole/tau))*tau/whole
        return np.sin(rate*frame+phase)

    # ---- a drawing ----
    def step(self, frame, travel, cuffs, draw):
        self.memo, self.heap, self.now = {}, {}, frame
        hip = self.position('Hips')
        speed, spin = self.advance(hip+travel,self.frame('Hips')@X)
        self.strength = s = self.blow(frame)
        self.lean = (.10+2.5*abs(s)**1.25)*(1 if s>=0 else -1)
        self.flutter = .08+.42*abs(s)
        self.stack = self.sections()
        self.legs_now = {side:[self.position(side+n) for n in ('UpLeg','Leg','Foot')] for side in SIDES}
        self.go = vec(travel)
        self.hat_now = self.hat()
        self.coat_of(frame,speed,spin,draw)
        self.wings(frame,speed,spin,draw)
        if draw:
            self.rest_wings()
        self.arms_now = self.reach_arms(frame) if draw else {side:(self.position(side+'Arm'),self.position(side+'ForeArm'),self.grip(side),None) for side in SIDES}
        if draw:
            self.lay_wings()
        self.bells(frame,speed,draw)
        self.veil(frame,speed,spin,draw)
        self.scarf(frame,speed,spin,draw)
        self.vials(frame,speed,spin,draw)
        self.locks(frame,speed,draw)
        self.slips(frame,speed,draw)
        if not draw:
            if not self.tween:
                self.settle_cords()
            self.memo = None
            return
        self.trunk()
        self.obi()
        self.headgear()
        for side in SIDES:
            self.leg(side)
            self.arm(side)
        self.pile()
        for name in RIGID:
            if name=='Cheeks':
                continue
            bone = name.replace(' boot','Foot') if 'boot' in name else 'Head'
            self.contour(name,self.frame(bone).inverted()@X)
            if name not in self.slim:
                if name!='Mask':
                    self.thin(name)
                self.slim.add(name)
                self.outer[name+' contour'].hide_viewport = True
        for key,ob in self.outer.items():
            ob.hide_render = self.parts[key[:-8]].hide_render
        for held,name,field in zip(self.held,('Held weapon','Held off weapon'),('roll','off_roll')):
            self.edge(held,name,radians(self.at_frame(field,0,frame)))
        self.look(frame)
        self.memo = None

    def edge(self, held, name, roll):
        """Turn a knife about its grip, and give it both lines."""
        weapon = self.parts[name]
        weapon.rotation_mode, weapon.rotation_euler = 'XYZ', (roll,0,0)
        hull = weapon.modifiers['Ink contour']
        flat, a = radial(-radians(held.yaw)), radians(held.aim)
        on, up = flat*cos(a)+Z*sin(a), Z*cos(a)-flat*sin(a)
        blade_ = Matrix((on,up.cross(on),up)).transposed()
        if name not in self.slim:
            self.share(weapon,held.solid.ink)
            hull.thickness = -.40*self.ink
            self.thin(name)
        self.contour(name,Matrix.Rotation(-roll,3,'X')@(blade_.transposed()@X))
        self.quiet(name)
        self.outer[name+' contour'].hide_render = held.at=='none'

    def look(self, frame):
        """Her eye: round, narrowed by lid, or put out."""
        q, (high,ahead,_) = self.frame('Head'), EYE
        shut = min(1,max(0,self.at_frame('lid',0.,frame)))*.78
        if shut!=getattr(self,'shut',0):
            # The lid comes down slanting toward the nose.
            p = self.eye_home.copy()
            p[:,2] = high+(p[:,1]+ahead)*.42*shut+(p[:,2]-high)*(1-shut)
            self.eyes.data.vertices.foreach_set('co',(p+vec(self.skull)).astype(np.float32).ravel())
            self.eyes.data.update()
        self.shut = shut
        self.eyes.hide_render = frame>=self.clip.get('dies',1e9)
        self.eye_facing = (q@Y).x>-.3
        near = -1 if (q@X).x>=0 else 1
        p = beside_nose(ahead,high,0)
        self.eye = (self.position('Head')+q@(self.skull+V((p.x*near,p.y,p.z))))*.001

    # ---- depth ----
    def outward(self, side):
        """How far the outside of that side of her chest looks away from the camera: -1 straight at it, 1 straight away."""
        return (self.frame('Spine2')@X).x*(-1 if side=='Right' else 1)

    @staticmethod
    def lack(points, others, way, gap, reach=2.4):
        """How far each point has to go along the camera's axis to be in front (way -1) of others or behind them (1), gap mm clear, where the two cover each other in
        the picture. It fades with the distance in the picture. Nobody sees a point move."""
        a, b = points.reshape(-1,3), others
        d2 = (a[:,1,None]-b[None,:,1])**2+(a[:,2,None]-b[None,:,2])**2
        need = (way*(b[None,:,0]-a[:,0,None])+gap)*np.clip(2-np.sqrt(d2)/reach,0,1)
        return np.maximum(0,need.max(1)).reshape(points.shape[:-1])

    # ---- trunk ----
    def sections(self):
        hips, low, mid, high = (self.frame(n) for n in ('Hips','Spine','Spine1','Spine2'))
        a, b, c, d, neck = (self.position(n) for n in ('Hips','Spine','Spine1','Spine2','Neck'))
        # Centre, frame, half width, front, back: a small waist under a high chest.
        return [(a+hips@V((0,0,-1.5)),hips,6.3,5.0,5.5), (a.lerp(b,.75),low,5.0,4.2,4.4), (c,mid,5.1,4.7,4.6),
                (d,high,6.2,5.7,5.2), (d.lerp(neck,.5),high,6.3,5.2,5.3), (d.lerp(neck,.84),high,4.6,3.7,4.5),
                (neck+high@V((0,0,.6)),high,2.7,2.5,2.8)]

    def girth(self, k):
        """Of her trunk at section k: the middle, the axes and the half breadths, as round_trunk of kuroe_parts.py reads them."""
        key = 'girth',round(k,4)
        if key not in self.memo:
            i = max(0,min(5,int(k)))
            f = k-i
            (p,q,*w),(p2,q2,*w2) = self.stack[i], self.stack[i+1]
            self.memo[key] = vec(p.lerp(p2,f)), np.array(q.slerp(q2,f*f*(3-2*f)).to_matrix()), [a+(b-a)*f for a,b in zip(w,w2)]
        return self.memo[key]

    def round_at(self, k, degs, lift=0.):
        """Points round her trunk at section k, lift mm off it."""
        p, m, (w,front,back) = self.girth(k)
        a = np.radians(degs)
        c = np.cos(a)
        return p+np.stack([(w+lift)*np.sin(a),-(np.where(c>0,front,back)+lift)*c,np.zeros_like(a)],-1)@m.T

    def trunk(self):
        n = 32
        degs = np.arange(n)*360/n
        rows = [0,.4,.8,1.2,1.6,2,2.4,2.8,3.2,3.6,4,4.4,4.8,5.2,5.6,6]
        body = np.array([self.round_at(k,degs) for k in rows])
        across_ = -100+200*np.arange(29)/28
        grid = np.array([self.round_at(6-6*j/30,across_) for j in range(31)]).transpose(1,0,2)
        self.lay('Breast','Spine2',self.flats['breast'].on(Sheet(grid,1,1)),self.flats['breast'])
        neck, head = vec(self.position('Neck')), vec(self.position('Head'))
        q, chest = self.axes_of('Head'), self.axes_of('Spine2')
        skull = vec(self.skull)
        top, nape = head+q@(skull+(0,.1,2.4)), head+q@(skull+(0,.7,4.8))
        throat = tube(halved(np.array([neck-chest[:,2]*1.5,neck+(top-neck)*.35+chest[:,1]*.2,neck+(top-neck)*.7,top,nape])),[2.2,2.0,1.85,1.8,1.8,1.85,2.0,2.3,2.5],chest[:,0],16)
        # The pale collar stands open round it.
        i = np.arange(26)
        a, ends = np.radians(30+300*i/25), np.minimum(1,np.minimum(i,25-i)/5)
        ring = []
        for up,more in ((0,0),(0,.4),(.86,.42),(1,.45),(1,.12),(.86,.05)):
            ring.append(np.stack([(2.55+more+.55*up)*np.sin(a),.25-(2.75+more+.55*up)*np.cos(a),-1.5+up*(2.9+1.0*ends-.9*(1-ends))],-1))
        collar = neck+np.array(ring).transpose(1,0,2)@chest.T
        self.cast('Haori','Spine2',[(body,lambda i,j: 'cloth',1,False),(throat,lambda i,j: 'face',1,False),
                                    (collar,lambda i,j: ('ivoryshade','ivory','gold','gold','wine','wine')[j],1,False)])

    # ---- sash ----
    def obi(self):
        """A broad wine sash in soft folds, a twisted gilded cord over it, and her crest in front, turned a little to her right, where the picture shows it."""
        n = 48
        degs = 360*np.arange(n)/n
        rows = [(.50,.55),(.54,1.35),(.80,1.55),(.86,1.25),(1.12,1.5),(1.18,1.2),(1.42,1.45),(1.48,1.15),(1.70,1.30),(1.76,.45)]
        # The folds run together toward the crest.
        gather = .22*np.maximum(0,np.cos(np.radians(degs+26)))**6
        plain = {k:[self.round_at(k,degs,lift) for lift in (0.,1.)] for k in (.5,.62,.8,.95,1.12,1.3,1.48,1.62,1.76)}
        keys = np.array(list(plain))
        low, high = (np.array([v[i] for v in plain.values()]) for i in (0,1))
        def spot(k, lift):
            at = k+(1.12-k)*gather
            i = np.clip(np.searchsorted(keys,at)-1,0,len(keys)-2)
            f = ((at-keys[i])/(keys[i+1]-keys[i]))[:,None]
            j = np.arange(n)
            base, out = low[i,j]*(1-f)+low[i+1,j]*f, high[i,j]*(1-f)+high[i+1,j]*f
            return base+(out-base)*lift
        sash = np.array([spot(k,lift) for k,lift in rows])
        blocks = [(sash,lambda i,j: ('winedark','wine','winedark','wine','winedark','winelit','winedark','wine','winedark')[i],1,False)]
        fine = 360*np.arange(96)/96
        here, out = self.round_at(1.14,fine,1.95), unit(self.round_at(1.14,fine,2.95)-self.round_at(1.14,fine,1.95))
        up = unit(self.round_at(1.24,fine,1.9)-self.round_at(1.04,fine,1.9))
        for s in range(2):
            a = tau*(16*np.arange(96)/96+s/2)[:,None]
            path = here+out*(.36*np.cos(a))+up*(.40*np.sin(a))
            blocks.append((tube(path,.36,out,7),(lambda i,j: 'gold') if s else (lambda i,j: 'goldlit'),.5,True))
        # A flat knot behind, its two ends lying on the tails.
        for way in (-1,1):
            path = np.array([self.round_at(k,np.array([deg]),lift)[0] for k,deg,lift in ((1.14,180,1.9),(1.32,180-way*16,2.9),(1.30,180-way*34,3.3),(1.02,180-way*36,3.2),(.98,180-way*16,2.7))])
            blocks.append((tube(halved(path),[.7,.95,1.1,1.15,1.15,1.1,1.05,.95,.8],self.axes_of('Hips')[:,2],9),lambda i,j: 'winelit' if j in (1,2) else 'wine',1,False))
        self.cast('Sash','Hips',blocks)
        here, more, high_, low_ = (self.round_at(k,np.array([-26.]),lift)[0] for k,lift in ((1.13,2.45),(1.13,3.45),(1.4,0),(.9,0)))
        self.placed('Buckle','Hips','buckle',here,self.facing(more-here,high_-low_))

    @staticmethod
    def facing(out, up):
        """The axes of a flat model that looks along out."""
        out = unit(out)
        up = unit(up-out*(up@out))
        return np.stack([np.cross(out,up)*-1,-out,up],1)

    # ---- coat ----
    def coat_swings(self, degs, roots, group):
        """swings of raikon_parts.py for all cords at once: how far each has to swing out to clear both legs, and how far along it they hold it up."""
        m, hip = self.axes_of('Hips'), vec(self.position('Hips'))
        spots, size = [], []
        for top,knee,foot in self.legs_now.values():
            top, knee, foot = vec(top), vec(knee), vec(foot)
            f, g = (.15+.85*np.arange(9)/8)[:,None], (.75*np.arange(1,7)/6)[:,None]
            spots += [top+(knee-top)*f,knee+(foot-knee)*g]
            size += [5.0]*9+[3.7]*6
        p, r = (np.concatenate(spots)-hip)@m, np.array(size)
        a = np.radians(degs)
        d = np.stack([np.sin(a),-np.cos(a),0*a],-1)
        t = np.stack([np.cos(a),np.sin(a),0*a],-1)
        at = (roots-hip)@m
        reach, drop = d@p.T-(at*d).sum(1)[:,None], at[:,2,None]-p[None,:,2]
        far = np.hypot(reach,drop)
        aside = np.maximum(0,np.abs(t@p.T)-r*.5)
        live = (far>=4)&(far<=30)&(aside<=6)
        angle = np.arctan2(reach,drop)+np.arctan2(r+.6,far)
        angle = np.where(live,REST+(np.minimum(2.3,angle)-REST)*(1-aside/6),REST)
        swing = np.maximum(REST,angle.max(1))
        hold = np.where(live&(angle>.5),(far+2.5)*(1-aside/6),0).max(1)
        out = []
        for v in (swing,hold):
            v = v.reshape(-1,group)
            left, right = np.concatenate([v[:,:1],v[:,:-1]],1), np.concatenate([v[:,1:],v[:,-1:]],1)
            out.append(np.maximum(v,.5*v+.25*(left+right)))
        return out

    def hang(self, roots, d, swing, hold, long, links, frame, phase, stiff):
        """hanging of raikon_parts.py for many cords at once: out over the leg under it, and then down. Everything but roots and d is one value for each cord."""
        m = self.axes_of('Hips')
        up, out = m[:,2], d@m.T
        fall, lying = self.fall()
        down = vec(fall)
        t = ((np.arange(links)+.5)/links)[None]
        swing, hold, long, phase, stiff = (np.broadcast_to(np.asarray(v,float),(len(roots),))[:,None] for v in (swing,hold,long,phase,stiff))
        free = np.where(hold>0,np.clip((t*long-hold)/5,0,1),1.)
        out = out[:,None]
        held = out*np.sin(swing)[...,None]-up*np.cos(swing)[...,None]
        # What reaches past the knee falls straight down from it.
        loose = out*(np.where(swing<.5,np.sin(swing),.12)*(1-.35*t)*(1-.6*lying))[...,None]+down*np.cos(np.minimum(.5,swing))[...,None]
        share = (free*(1-.35*np.maximum(0,1-swing)))[...,None]
        aim = np.where((swing>.45)[...,None],held*(1-share)+loose*share,loose)
        blow = self.lean*np.maximum(0,t-stiff*.45)*.85+self.flutter*t*self.waves(frame,.34,phase-4.2*t)*.9
        aim = aim+np.array((0,1.,0))*(blow*(1-lying))[...,None]+out*(.18*self.flutter*t*self.waves(frame,.47,phase*1.7-3*t))[...,None]
        return self.along_deck(roots,unit(aim)*(long/links)[...,None])

    @staticmethod
    def ironed(grid, times):
        """Cloth that was pushed about, evened out. Its upper edge stays where it hangs."""
        for _ in range(times):
            even = soft(grid)/6
            even[:,:3] = grid[:,:3]
            grid = even
        return grid

    @staticmethod
    def along_deck(roots, steps, low=1.4):
        """The points of cords from their steps. One that would run into the deck lies down on it and runs on behind her."""
        p = [roots]
        for i in range(steps.shape[1]):
            step = steps[:,i]
            size = np.sqrt((step*step).sum(1))
            drop = np.maximum(-size,np.minimum(0,low-p[-1][:,2]))
            deck = step[:,2]<drop
            if deck.any():
                flat = unit(np.stack([step[:,0]*.5,np.abs(step[:,1])+.35*size,0*size],1))*np.sqrt(np.maximum(0,size*size-drop*drop))[:,None]
                flat[:,2] = drop
                step = np.where(deck[:,None],flat,step)
            p.append(p[-1]+step)
        return np.stack(p,1)

    def fallen(self, guide, hold, tail, tip):
        """The cords of the coat on a body that tips over (tip 0 to 1): they no longer hang along her legs but fall to the deck, the tails most."""
        step = np.diff(guide,axis=1)
        # On her back she has fallen on them: they lie under her, behind her as when she stood, and never whip round to her feet.
        under = min(1,max(0,tip*2-1))
        step[tail,:,1] += (np.abs(step[tail,:,1])-step[tail,:,1])*under
        size = np.sqrt((step*step).sum(2,keepdims=True))
        s = np.cumsum(size[...,0],1)-.5*size[...,0]
        k = (tip*np.clip((s-hold[:,None])/5,0,1)*np.where(tail[:,None],.45+.5*s/s[:,-1:],.40*s/s[:,-1:]))[...,None]
        return self.along_deck(guide[:,0],unit(step/size*(1-k)-np.array((0,0,1.))*k)*size)

    def pleats_of(self, frame, speed, spin, draw):
        """The pleated wine skirt under the coat, closed all the way round and stretched over both legs (after gown.py)."""
        long, waist, hem, folds = SKIRT
        n, cords = 48, 8
        rows = np.array((0,.06,.14,.24,.35,.47,.59,.70,.80,.88,.935,1.))
        hip, m = vec(self.position('Hips')), self.axes_of('Hips')
        fall, lying = self.fall()
        down = vec(fall)
        fore = -m[:,1]
        fore = unit(fore-down*(fore@down))
        side = np.cross(down,fore)
        limbs, spots, size = self.who['limbs'], [], []
        for top,knee,foot in self.legs_now.values():
            top, knee, foot = vec(top)-hip, vec(knee)-hip, vec(foot)-hip
            f, g = (np.arange(9)/8)[:,None], np.arange(1,6)/8
            spots += [top+(knee-top)*f,knee+(foot-knee)*g[:,None]]
            size += [limbs['thigh']*1.05+.5]*9+list(limbs['shin']*(1.18-.4*g)+.8)
        p, r = np.concatenate(spots), np.array(size)
        x, y, d = p@fore, p@side, p@down
        a = tau*np.arange(n)/n
        u, v = np.cos(a), np.sin(a)
        h = long*rows-1
        push = (x[None]*u[:,None]+y[None]*v[:,None]+r)[None]-np.where(h[:,None]>d[None],(h[:,None]-d[None])*.30,(d[None]-h[:,None])*.9)[:,None]
        reach = np.maximum((waist+(hem-waist)*rows**.8)[:,None],push.max(2))
        reach[0], reach[1] = waist, waist+(reach[1]-waist)*.6
        reach = np.maximum(reach,(np.roll(reach,1,1)+np.roll(reach,-1,1))/2)
        slope = (np.roll(reach,-1,1)-np.roll(reach,1,1))/(2*tau/n)
        ring = np.stack([reach*u-slope*v,reach*v+slope*u],-1)
        # The same line with equal steps between its points.
        size = np.sqrt(((np.roll(ring,-1,1)-ring)**2).sum(2))
        run = np.concatenate([0*size[:,:1],np.cumsum(size,1)],1)
        shut = np.concatenate([ring,ring[:,:1]],1)
        ring = np.array([np.stack([np.interp(s[-1]*np.arange(n)/n,s,line[:,k]) for k in (0,1)],-1) for s,line in zip(run,shut)])
        centre = ring.mean(1,keepdims=True)
        ring = ring+unit(ring-centre)*(.55*rows[:,None]*(1+np.sin(a*folds+.8*np.sin(a*2))))[...,None]
        cloth = hip+ring[...,:1]*fore+ring[...,1:]*side+down*h[:,None,None]
        # Every column is as long as the cloth, however far out it runs.
        step = np.diff(cloth,axis=0)
        size = np.sqrt((step*step).sum(2))
        used = np.cumsum(size,0)
        step = step*np.clip((long*1.12-(used-size))/np.maximum(1e-6,size),0,1)[...,None]
        cloth = np.concatenate([cloth[:1],cloth[:1]+np.cumsum(step,0)])
        spot = rows*5
        i = np.minimum(np.searchsorted(rows,np.arange(6)/5,side='right')-1,10)
        g = ((np.arange(6)/5-rows[i])/(rows[i+1]-rows[i]))[:,None,None]
        guide = (cloth[i,::n//cords]*(1-g)+cloth[i+1,::n//cords]*g).transpose(1,0,2)
        gust = self.flutter*3*self.wave(frame,.21)
        drift = []
        for c in range(cords):
            force = (0,.05+.1*gust+.4*speed+.2*spin,-.12+.05*self.flutter*sin(frame*.27+c*1.7)+.1*speed+.16*spin)
            drift.append(self.solve(f'Pleat {c}',guide[c]+self.go,force,.34,.62,(),1.2)-self.go-guide[c])
        if not draw:
            return
        drift = np.array(drift)
        out = unit(guide[:,-1]-hip-((guide[:,-1]-hip)@down)[:,None]*down)
        # The leg is in the way of cloth that swings inward.
        drift = drift-out[:,None]*np.minimum(0,(drift*out[:,None]).sum(2,keepdims=True))
        f = np.arange(n)*cords/n
        c, t = f.astype(int), (f-f.astype(int))[:,None,None]
        t = t*t*(3-2*t)
        wide = drift[c]*(1-t)+drift[(c+1)%cords]*t
        i = np.minimum(4,spot.astype(int))
        f = (spot-i)[:,None]
        cloth = cloth+(wide[:,i]*(1-f)+wide[:,i+1]*f).transpose(1,0,2)
        cloth[...,2] = np.maximum(cloth[...,2],1.+.25*(11-np.arange(12))[:,None])
        inner = cloth+unit(cloth.mean(1,keepdims=True)-cloth)*.45-down*.2
        self.pleats = cloth[1:].reshape(-1,3)

        def tone(i, j):
            if i>=11:
                return 'gidark'
            return 'trim' if i==10 else 'gidark' if j%4==2 and i>1 else 'gilight' if j%8==4 and i>3 else 'gi'
        self.cast('Pleats','Hips',[(np.concatenate([cloth,inner[::-1]]),tone,1,False)])

    def coat_of(self, frame, speed, spin, draw):
        """The court coat: three panels on each side over a short pleated wine skirt, and a lappet between her knees. Each panel is lifted by the thigh under it and
        leaves the others where they hang. The tails run out behind her like a swallow's."""
        self.sheets = {}
        self.pleats_of(frame,speed,spin,draw)
        keys = [(side,name) for side in SIDES for name in PANELS]
        signs = np.array([-1 if side=='Right' else 1 for side,_ in keys])
        spans = np.array([PANELS[name] for _,name in keys])
        middle = (spans[:,0]+spans[:,1])/2*signs
        degs = np.stack([spans[:,0]*signs,middle,spans[:,1]*signs],1)
        roots = np.concatenate([self.round_at(BELT,degs.ravel(),.55),self.round_at(BELT,np.array([-16.,0,16]),.2)])
        swings, holds = self.coat_swings(np.concatenate([degs.ravel(),[-16,0,16]]),roots,3)
        tail = np.array([name=='tail' for _,name in keys])
        long = spans[:,3]
        swing = np.maximum(np.minimum(swings[:-1].max(1),1.85),np.where(tail,.12,.22))
        hold = np.minimum(holds[:-1].max(1),long*np.where(tail,.9,.66))
        square = np.clip((swing-.7)/.6,0,1)
        a = np.radians(degs+(middle[:,None]-degs)*square[:,None]).ravel()
        three = lambda v: np.repeat(v,3)
        number = np.array([list(PANELS).index(name) for _,name in keys])
        phase = three(number*.7+signs*.8)+np.tile([0,.3,.6],6)
        guide = self.hang(roots[:18],np.stack([np.sin(a),-np.cos(a),0*a],-1),three(swing),three(hold),three(long),LINKS,frame,phase,three(np.where(tail,.2,.8)))
        # The tails stand off her legs in a long curve, the back edge most, so that the picture shows their breadth. The near one stands a little higher.
        back, lying = self.axes_of('Hips')[:,1], self.fall()[1]
        behind = np.array((back[0]*.6,back[1]*.6+.4,0))
        k = np.nonzero(three(tail))[0]
        t = (np.arange(LINKS)+.5)/LINKS
        step = np.diff(guide[k],axis=1)
        size = np.sqrt((step*step).sum(2,keepdims=True))
        push = (.46-.34*t+.6*np.maximum(0,t-.66))[None]-three(np.where(signs>0,.12,0))[k][:,None]
        step = unit(step+behind*size*(push*np.tile([.25,.75,1.15],6)[k][:,None]*(1-lying))[...,None])*size
        guide[k] = self.along_deck(guide[k,0],step)
        # In a fall, and only there (render.py sets falls for its clips): how far her hips have tipped over.
        tip = min(1,max(0,(.93-self.axes_of('Hips')[2,2])/.35)) if getattr(self,'falls',False) else 0
        if tip:
            guide = self.fallen(guide,three(hold),three(tail),tip)
        cords = []
        for i,path in enumerate(guide):
            side, name = keys[i//3]
            cords.append(self.solve(f'Coat {side} {name} {i%3}',path+self.go,(0,(.18 if name=='tail' else .10)*speed,(-.06 if name=='tail' else -.10)+(.09 if name=='tail' else .04)*speed),
                                    .24 if name=='tail' else .36,.74 if name=='tail' else .60,(),.8,leash=None if name=='tail' else 9-5*tip)-self.go)
        apron = self.hang(roots[18:],np.stack([np.sin(b:=np.radians([-16.,0,16])),-np.cos(b),0*b],-1),np.minimum(swings[-1],1.2)*.8+.02,holds[-1],APRON[1],7,frame,2+.5*np.arange(3),0.)
        legs = self.leg_capsules(.2)
        there = [(a+V(self.go),b+V(self.go),r) for a,b,r in legs]
        lappet = [self.solve(f'Apron {c}',path+self.go,(0,.1*speed,-.08),.3,.68,there,.8,leash=7)-self.go for c,path in enumerate(apron)]
        if not draw:
            return
        grid = self.on_deck(lifted_off(shove(self.fine(np.array(lappet),9,17),legs),1,legs,self.pleats[::2]))
        self.lay('Apron','Hips',self.on_deck(self.flats['apron'].on(Sheet(grid,1,2))),self.flats['apron'])
        close, grids = self.leg_capsules(.8), {}
        cords = np.array(cords).reshape(6,3,-1,3)
        lifts, flat = {}, min(1,max(0,tip*2-1))
        for i,(side,name) in enumerate(keys):
            cloth = self.fine(cords[i],7,33)
            if flat and name=='tail':
                # On a body that lies down the tails lie on the deck, however fast she rolls over them.
                down = flat*np.clip((np.linspace(0,1,33)-.12)/.42,0,1)
                cloth[...,2] = np.minimum(cloth[...,2],1.1+(cloth[...,2]-1.1)*(1-down*down*(3-2*down)))
            grids[side,name] = self.lifted_(cloth,signs[i],square[i],close)
            lifts[side,name] = swing[i]
        names = list(PANELS)
        u, v = np.linspace(0,1,7)[:,None], np.linspace(0,1,33)[None,:]
        for side in SIDES:
            sign = -1 if side=='Right' else 1
            for j,name in enumerate(names):
                grid, (need,out,loose) = grids[side,name]
                push = need
                for other in names[max(0,j-1):j+2]:
                    # Rows of panels of different lengths lie at different heights.
                    rows = np.linspace(0,32*PANELS[name][3]/PANELS[other][3],33)
                    push = np.maximum(push,.92*np.minimum(np.interp(rows,np.arange(33),grids[side,other][1][0],right=0),4.))
                resting = flat if name=='tail' else 0
                if resting:
                    push = push*(1-resting)
                core = grid[3:4]
                grid = core+(grid-core)*(1+push/8.5*loose)[None,:,None]+out*push[:,None]
                # Cloth that lies over a raised thigh falls down on both sides of it.
                over = min(1,max(0,(lifts[side,name]-.55)/.6)) if name!='tail' else 0
                if over:
                    grid = grid-np.array((0,0,1.))*(over*7.5*np.abs(2*u-1)**1.5*np.clip(v*3,0,1)*np.clip(3.6-3.4*v,0,1))[...,None]
                # Folds that deepen toward the hem.
                grid = grid+Sheet(grid,sign,3).n*(.55*np.sin(u*(9 if name=='tail' else 7)+j*2+sign)*np.clip((v-.12)*1.4,0,1))[...,None]
                way = np.array((back[0],back[1]+.3,0))*1.4 if name=='tail' else None
                laid = grid
                grid = lifted_off(grid,sign,close,self.pleats[::2],way)
                grid = self.ironed(lifted_off(self.ironed(grid,3),sign,close,None,way),2)
                if resting:
                    # Her legs lie on the tails, and do not push them out along the deck.
                    grid = grid+(laid-grid)*resting
                # Front over side over tail, so that no two lie in one plane.
                grid = grid+Sheet(grid,sign,3).n*(.42*(1-j))
                sheet = self.sheets[side,name] = Sheet(self.on_deck(grid,1.0+.2*(2-j)),sign,3)
                self.lay(f'Coat {side} {name}','Hips',self.on_deck(self.flats['coat',name].on(sheet)),self.flats['coat',name])
        self.bag(lifts['Right','side'])

    def lifted_(self, grid, sign, square, legs):
        """lifted of raikon_parts.py: a panel at the breadth it was cut to, how far each of its rows has to move out for her legs, and which way that is."""
        core = grid[3:4]
        off = grid-core
        size = np.maximum(1e-6,np.sqrt((off*off).sum(2,keepdims=True)))
        grid = core+off*np.minimum(1,size[:,:1]*(1.05+(1.3-.9*square)*np.linspace(0,1,33)[None,:,None])/size)
        out = unit(Sheet(grid,sign,4).n.mean(0))
        need = exits(grid,np.broadcast_to(out,grid.shape),legs).max(0)
        wide = np.max([np.roll(need,k) for k in (-2,-1,0,1,2)],axis=0)
        wide[:3] = need[:3]
        for _ in range(4):
            wide = np.convolve(np.concatenate([wide[:1],wide,wide[-1:]]),[.25,.5,.25],'valid')
        return grid, (np.maximum(wide,need)*np.minimum(1,np.arange(33)/3),out[None],1-square)

    def bag(self, swing):
        """The satchel hangs from the sash over her right hip, on the coat. A raised thigh lifts it a little, but it stays at the belt."""
        m, a = self.axes_of('Hips'), radians(-70)
        out, up = m@np.array((sin(a),-cos(a),0)), m[:,2]
        s = min(.62,max(.10,swing*.55))
        down, face_ = out*sin(s)-up*cos(s), out*cos(s)+up*sin(s)
        at = self.round_at(.62,np.array([-70.]),1.7)[0]+down*3.6
        # It lies on the cloth that is under it.
        cloth = np.concatenate([self.sheets['Right',n].p[:,:16].reshape(-1,3) for n in ('front','side')])-at
        high = cloth@face_
        near = np.sqrt(np.maximum(0,(cloth*cloth).sum(1)-high**2))<4.4
        at = at+face_*(min(5.,max(0,high[near].max() if near.any() else 0))+1.75)
        turn = self.facing(face_,-down)
        # And in the picture nothing of the coat is in front of it.
        coat = np.concatenate([self.sheets['Right',n].p[:,::2].reshape(-1,3) for n in PANELS])
        look = max(-1,min(1,face_[0]*2.5))
        if abs(look)>.3:
            way = 1 if look>0 else -1
            at = at+np.array((way*abs(look)*min(14,self.lack(self.points['satchel'][::5]@turn.T+at,coat,way,1.3,1.6).max()),0,0))
        if getattr(self,'falls',False):
            # She lies on it, and it on the deck.
            at = at+np.array((0,0,max(0,.9-(self.points['satchel']@turn.T+at)[:,2].min())))
        self.satchel_now = at, turn
        self.placed('Satchel','Hips','satchel',*self.satchel_now)

    # ---- mantle ----
    def shoulder_at(self, side, s, t):
        """Points of the yoke: s from its open front (0) round one shoulder to the middle of her back (1), t from her neck (0) to its lower edge. Arrays."""
        sign, m, neck = -1 if side=='Right' else 1, self.axes_of('Spine2'), vec(self.position('Neck'))
        s, t = np.asarray(s,float)[...,None], np.asarray(t,float)[...,None]
        opening = 58-16*t
        a = np.radians(opening+(180-opening)*s)
        c, n = np.cos(a), np.sin(a)
        joint, elbow = vec(self.position(side+'Arm')), vec(self.position(side+'ForeArm'))
        # A raised arm lifts its side of it.
        lift = max(0,(unit(elbow-joint)@m)[2]+.55)
        sides = (joint-neck)@m+(sign*1.9,.2,2.2+3.0*lift)
        ahead, one = np.maximum(0,c), np.ones_like(c)
        inner = np.concatenate([3.3*n*sign,-3.1*c+.4,.3-.6*ahead],-1)
        flat = np.where(c>0,np.array((0,-6.5,-4.4)),np.array((0,7.1,-7.6)))
        outer = sides*n*n+flat*c*c+np.concatenate([n*sign,-c,0*one],-1)*(3.4*np.abs(2*n*c))
        middle = (inner+outer)*.5+np.concatenate([n*sign*1.7,-c*1.6,2.1-1.0*ahead-.7*np.maximum(0,-c)],-1)
        return neck+(inner*(1-t)**2+middle*(2*t*(1-t))+outer*t*t)@m.T

    def spread(self, frame, speed):
        """How far the mantle is open, -1 (shut round her front) to 1, and on to 2. Fast movement opens a folded one a little."""
        wing = min(2.,max(-1,self.at_frame('wing',0.,frame)))
        return wing+.14*min(1,speed)*max(0,1-abs(wing))

    def wings(self, frame, speed, spin, draw):
        """Seven long feathers hang from the yoke behind either shoulder, shorter ones lie over their roots. Folded they sweep back over the hip. Open they fan out.
        Shut they come round the shoulders to the front and close over her arms. Past 1 they go over from behind her to either side."""
        m = self.axes_of('Spine2')
        back = np.array((m[0,1]*.32,m[1,1]*.7+.45,0))           # little of it along the camera's axis, or a wing is seen foreshortened
        back = unit(back) if abs(back).max()>.15 else np.array((0,1.,0))
        fall, lying = self.fall()
        down, wide = vec(fall), self.spread(frame,speed)
        shut, wide, over = max(0,-wide), min(1,max(0,wide)), min(1,max(0,wide-1))
        self.shutness, self.raised = shut, over
        trunk = [(self.position('Hips')+V(self.go),self.position('Spine2')+V(self.go),6.6)]
        links = 8
        f, t = np.arange(FEATHERS)/(FEATHERS-1), (np.arange(links)+.5)/links
        self.feathers = {}
        for side in SIDES:
            sign = -1 if side=='Right' else 1
            out = m[:,0]*sign
            roots = self.shoulder_at(side,(.60+.33*f)*(1-shut)+(.10+.48*f)*shut,.80*(1-.1*shut)*np.ones(FEATHERS))
            mix = lambda i: FOLDED[i]+(OPEN[i]-FOLDED[i])*wide
            far = 9*wide if side=='Left' else 0          # the far wing stands a little higher, so that both are seen
            sweep = (mix(0)+(mix(1)-mix(0))*f+far)[:,None]
            (a0,a1), (b0,b1) = SHUT
            round_ = ((a0+(a1-a0)*f)[:,None]*(1-t)+(b0+(b1-b0)*f)[:,None]*t)*(.52 if side=='Left' else 1)       # the far one lies under the near one
            sweep = sweep*(1-shut)+round_*shut
            length = np.array(LONG)*(1+.26*wide+.12*over)*(1-shut)+np.array(CLOSED)*(shut*(.80 if side=='Left' else 1))
            curl = 13*(1-2*t)*(1-wide)*(1-shut)+(16*t-5)*wide
            beat = self.flutter*(16+22*t)*self.waves(frame,.27,f[:,None]*1.9-3.4*t+sign*.6)*(1-.6*shut)
            a = np.radians(sweep+curl+beat*(.4+.6*t)+13*self.lean*t*(1-.4*wide)*(1-shut)+20*speed*t*(1-.5*wide)*(1-.7*shut))[...,None]
            f_ = f[:,None,None]
            wide_out = ((.16*(1-f_)+.05)*(1-wide)+.42*wide*(1-.5*f_)+.30*shut)*(1-.5*t)[None,:,None]
            aim = down*np.cos(a)+back*np.sin(a)+out*wide_out
            if over:
                flat = unit(np.array((out[0],out[1],0))+back*.12)
                rise = np.radians(RAISED[0]+(RAISED[1]-RAISED[0])*f[:,None]+(14*t-5)+.6*beat)[...,None]
                aim = unit(aim)*(1-over)+(flat*np.cos(rise)+np.array((0,0,1.))*np.sin(rise))*over
            aim = aim*(1-lying)+(down*.2+out*.9+back*.5-m[:,2]*.6)*lying
            guide = np.concatenate([roots[:,None],roots[:,None]+np.cumsum(unit(aim)*(length/links)[:,None,None],1)],1)
            paths = np.array([self.solve(f'Feather {side} {k}',guide[k]+self.go,(0,.05+.13*speed,-.05+.10*spin),.22,.77,trunk,.9,leash=11) for k in range(FEATHERS)])-self.go
            if not draw:
                continue
            # The shaft of a feather is stiff: it lags and turns at its root, and bends no further than its guide does and a little.
            chord, mine = (p[:,-1:]-p[:,:1] for p in (paths,guide))
            chord = unit(chord)*np.maximum(.94*np.sqrt((mine*mine).sum(2,keepdims=True)),np.sqrt((chord*chord).sum(2,keepdims=True)))
            place = np.linspace(0,1,links+1)[None,:,None]
            bow = guide-guide[:,:1]-mine*place
            paths = paths*.16+(paths[:,:1]+chord*place+bow)*.84
            face_ = out*.75+m[:,1]*(.60*(1-.5*wide))*(1-2*shut)+np.array((0,0,.12*wide))
            # Never seen on edge: what looks a little toward us or away from us looks more so.
            face_ = face_+np.array((.65*(1 if face_[0]>=0 else -1),0,0))
            # Which side of her it lies on, for the depth: raised, behind her.
            lies = max(-1,min(1,unit(face_)[0]*1.6))*(1-over)+over
            if side=='Right':
                # The near one always shows us its pale outside: it would flash red in the middle of a blow that opens her chest to us.
                face_ = face_*(-1 if face_[0]>0 else 1,1,1)
            # Raised to either side, or shut, both do.
            # It turns over fast on its way there: slowly, the far one is seen on edge for four drawings, three black spikes behind her hat.
            pale = max(min(1,max(0,(over-.38)/.16)),shut if side=='Left' else 0)
            face_ = unit(face_)*(1-pale)+np.array((-1.,0,0))*pale+m[:,2]*(.4*pale*(1-pale))
            self.feathers[side] = paths, unit(face_), wide, lies

    def plume(self, paths, face_, half, lift, notch):
        """Feathers of cloth with a shaft down their middle (feather), all at once: (count, rows, 10, 3)."""
        at = np.array(PLACES)
        last = paths.shape[1]-1

        def look(t):
            i = np.minimum(last-1,(t*last).astype(int))
            g = (t*last-i)[None,:,None]
            return paths[:,i]*(1-g)+paths[:,i+1]*g
        p, on = look(at), unit(look(np.minimum(1,at+.06))-look(np.maximum(0,at-.06)))
        u = unit(np.cross(face_,on))
        o = np.cross(on,u)
        w = (np.asarray(half)*np.ones(len(paths)))[:,None]*table(PLUME,at)[None]
        a, h = PLUME_AT[:,0], PLUME_AT[:,1]
        reach = w[...,None]*a[None,None]*notch
        slant = -(.45*np.asarray(half)*np.ones(len(paths)))[:,None]*np.maximum(0,at-.7)[None]/.3*(at<1)[None]
        p = p+face_*(np.asarray(lift)[:,None]*np.minimum(1,.4+at*3.))[...,None]
        return p[:,:,None]+u[:,:,None]*reach[...,None]+o[:,:,None]*(h[None,None]*np.minimum(1,w)[...,None])[...,None]+on[:,:,None]*(slant[...,None]*a[None,None])[...,None]

    def rest_wings(self):
        """The feathers over the coat. A wing is moved along the camera's axis as a whole, row by row, until it rests on coat and satchel and is not in them."""
        if not hasattr(self,'notches'):
            self.notches = np.ones((FEATHERS,len(PLACES),len(PLUME_AT)))
            for k,row in enumerate((7,9,0,8,10,0,7)):
                if row:
                    self.notches[k,row,5:9] = .76,.78,.78,.8
        self.wing_now, self.plumes = {}, {}
        for side,(paths,face_,wide,lies) in self.feathers.items():
            long = self.plume(paths,face_,2.75+.35*wide,.42*(FEATHERS-1-np.arange(FEATHERS))+.2,self.notches)
            short = []
            for row,(share,half,more) in enumerate(((.50,2.35,.75),(.28,1.9,1.3))):
                c = np.arange(6)*(FEATHERS-1.001)/5*.93+.2*(1-row)
                i = np.minimum(FEATHERS-2,c.astype(int))
                g = (c-i)[:,None,None]
                lead = paths[i]*(1-g)+paths[i+1]*g
                place = np.linspace(0,share,7)*(paths.shape[1]-1)
                j = np.minimum(paths.shape[1]-2,place.astype(int))
                g = (place-j)[None,:,None]
                short.append((share,self.plume(lead[:,j]*(1-g)+lead[:,j+1]*g,face_,half,.42*(FEATHERS-1-c)+more,1.)))
            self.plumes[side] = long, short, lies
            under = [self.sheets[side,name].p[::2,::3].reshape(-1,3) for name in PANELS]+[self.round_at(k,np.arange(14)*360/14,.9) for k in (.4,1.2,2,2.7,3.3)]
            if side=='Right':
                under.append(self.points['satchel'][::7]@self.satchel_now[1].T+self.satchel_now[0])
            if lies>0:
                # Behind her it is behind her head and her hat too: what of them looks at us.
                at, turn = self.hat_now
                hat = at+self.hat_shape()@turn.T
                m, base = self.axes_of('Head'), vec(self.position('Head'))+self.axes_of('Head')@vec(self.skull)
                under += [hat[hat[:,0]<at[0]+4],base+np.array([(0,y,z) for y in (-6,-2,2,5) for z in (0,3,6,9)])@m.T-(4.,0,0)]
            self.shift_wing(side,[(np.concatenate(under),1.6,2.2)])

    def shift_wing(self, side, others):
        """Move a wing toward the camera, or the far one away from it, clear of others [(points, gap, reach)]. Rows nearer the tips go at least as far."""
        long, short, near = self.plumes[side]
        if abs(near)>.2:
            way = 1 if near>0 else -1
            centres = long.mean(2)
            need = np.max([self.lack(centres,points,way,gap,reach).max(0) for points,gap,reach in others],0)
            # No steeper from row to row than this, or the wine lining of every feather comes out in front of its pale side there: a dark bar across the wing.
            along = np.concatenate([[0],np.cumsum(np.sqrt(((centres[:,1:]-centres[:,:-1])**2).sum(2)).mean(0))])
            need = (np.maximum.accumulate(need)[None]-.9*np.abs(along[:,None]-along[None])).max(1)
            need = np.maximum(0,need)*np.clip((np.array(PLACES)-.04)/.26,0,1)
            for _ in range(3):
                need = np.maximum(need,np.convolve(np.concatenate([need[:1],need,need[-1:]]),[.25,.5,.25],'valid'))
            shift = way*abs(near)*np.minimum(24,need)
            long[...,0] += shift[None,:,None]
            for share,part in short:
                part[...,0] += np.interp(np.array(PLACES)*share,PLACES,shift)[None,:,None]
        self.wing_now[side] = long[:,::2,::4].reshape(-1,3)

    def lay_wings(self):
        for side,(long,short,_) in self.plumes.items():
            if self.shutness>.05:
                # Shut, it lies over both arms.
                arms = [read(np.array([vec(p) for p in self.arms_now[s][:3]]),np.linspace(.35,1,9)) for s in SIDES]
                arms += [self.knife_line(held,self.arms_now[s][2],self.arms_now[s][3]) for s,held in zip(('Right','Left'),self.held) if self.arms_now[s][3] is not None]
                self.shift_wing(side,[(np.concatenate(arms),3.6,2.8)])
            elif self.raised>.5:
                # Raised, it is behind the arm that points along it.
                self.shift_wing(side,[(read(np.array([vec(p) for p in self.arms_now[side][:3]]),np.linspace(.2,1,10)),3.2,2.8)])
            self.cast('Wing '+side,'Spine2',[(self.on_deck(long[i],.75),feather_tone(True,i%2,'lining'),1,False) for i in reversed(range(FEATHERS))])
            self.cast('Coverts '+side,'Spine2',[(self.on_deck(part[i],.75),feather_tone(False,(i+row)%2,'ivoryshade'),1,False)
                                                for row,(_,part) in enumerate(short) for i in reversed(range(6))])

    def bells(self, frame, speed, draw):
        """The front of the mantle falls over the upper arm as a bell of short broad feathers, and goes with it. On a raised arm it slides back to the shoulder and
        hangs there."""
        m = self.axes_of('Spine2')
        rows, n = np.array((0,.09,.18,.215,.33,.45,.57,.69,.80,.90,.955,1)), 40
        for side in SIDES:
            sign = -1 if side=='Right' else 1
            shoulder, elbow = vec(self.position(side+'Arm')), vec(self.position(side+'ForeArm'))
            along, reach_, out = unit(elbow-shoulder), np.sqrt(((elbow-shoulder)**2).sum()), m[:,0]*sign
            # How far the arm is up: from a little below level to straight up.
            up = min(1,max(0,(along[2]+.15)/.85))
            up = up*up*(3-2*up)
            aim = unit(along*.80+(0,.10*self.lean,-.20-.15*up))
            start = shoulder-along*(1.6-1.2*up)-out*.6+m[:,2]*.5
            i = np.arange(5)
            guide = start+aim*((13.2*(1-.50*up))*i/4)[:,None]
            guide[:,1] += .35*self.flutter*i*self.waves(frame,.3,sign-.6*i)
            chain = self.solve('Bell '+side,guide+self.go,(0,.05*speed,-.05),.42,.60,(),.9,leash=3.2)
            if not draw:
                continue
            path = chain-self.go
            # The arm in it was moved along the camera's axis (clear_arms), and the bell goes with it.
            aside = self.arms_now[side][1].x-elbow[0]
            # Ring by ring: were its axis turned with it, we would look into the bell.
            line = read(path,rows)
            shear = aside*np.maximum(0,(line-shoulder)@along)/reach_
            on = unit(read(path,np.minimum(1,rows+.2))-read(path,np.maximum(0,rows-.2)))
            u, v = square_to(on,out)
            r = np.interp(rows,[0,.12,.3,.6,1],[2.6,3.35,3.75,4.35,5.1])*(1+.22*up*rows)
            a = tau*np.arange(n)/n
            d = u[:,None]*np.cos(a)[None,:,None]+v[:,None]*np.sin(a)[None,:,None]
            low = np.array((0,0,-1.))
            fall = low-on*(on@low)[:,None]
            lobe = np.abs(((np.arange(n)/5)%1)*2-1)             # 0 at the point of a feather, 1 between two
            hem = np.maximum(0,(rows-.72)/.28)
            cone_ = line[:,None]+d*(r[:,None]*(1-.045*lobe[None]*np.minimum(1,rows*2)[:,None]))[...,None]
            cone_ = cone_+fall[:,None]*(1.7*rows[:,None]*np.maximum(0,(d*fall[:,None]).sum(2)))[...,None]+on[:,None]*(hem[:,None]*(1.25-2.5*lobe**1.6)[None]*(1-.75*up))[...,None]
            # What the raised arm no longer carries hangs down round it.
            steep = min(1,max(0,(along[2]-.45)/.45))
            cone_[...,2] -= up*(1.2+2.2*rows)[:,None]+steep*(9.5*rows**1.3)[:,None]+up*(hem[:,None]*(1.25-2.5*lobe**1.6)[None])
            # The sleeve in it slants toward us with the arm, and is as much deeper along the camera's axis. So is the bell.
            cone_[...,0] = line[:,0,None]+(cone_[...,0]-line[:,0,None])*(1.08*sqrt(1+(aside/reach_)**2))+shear[:,None]
            inside = cone_-d*(.42+.15*rows)[:,None,None]
            blocks = [(np.concatenate([cone_,inside[::-1][:-3]]),lambda i,j: 'lining' if i>=11 else 'gold' if i==10 else 'wine' if i<2 else 'gold' if i==2 else
                       ('ivoryshade' if j%5==4 else 'ivorylit' if j%5==1 and 3<i<9 else 'ivory'),1,False)]
            for j in range(2,n,5):
                run = cone_[3:11,j]
                run = run+d[3:11,j]*.05
                blocks.append((tube(run,[.02,.07,.10,.12,.13,.12,.10,.03],d[3:11,j],5),lambda i,j: 'bone',0,False))
            for g,*_ in blocks:
                self.on_deck(g)
            self.cast('Bell '+side,'Spine2',blocks)
            s, t = np.meshgrid(np.arange(21)/20,np.arange(13)/12,indexing='ij')
            self.lay('Yoke '+side,'Spine2',self.flats['yoke'].on(Sheet(self.shoulder_at(side,s,t),sign,2)),self.flats['yoke'])
            # Her crest on the outside of the shoulder.
            face_ = unit(m@np.array((sign*.92,-.10,.30)))
            up_ = unit(m[:,2]-face_*(m[:,2]@face_))
            self.placed('Crest '+side,'Spine2','mon',self.shoulder_at(side,.40,1.)+face_*.9-up_*1.1,self.facing(face_,up_))

    # ---- head ----
    def hat(self):
        """Where the hat sits: the middle of its rim and its axes. It follows a nod of her head only so far, then it tips back on its cord, and her face stays free.
        When she lies down the deck pushes it over her face."""
        q, m, root = self.frame('Head'), self.axes_of('Head'), vec(self.position('Head'))
        base, up = root+m@(vec(self.skull)+vec(HAT)), m[:,2]
        lying = self.fall()[1]
        # A nod it follows for 20 degrees, a head thrown back for 45, and it hardly tips toward us or away: its brim would cover her face.
        nod, aside = np.degrees(np.arctan2(-up[1],up[2])), min(.13,max(-.09,up[0]))
        kept = np.radians(20+.12*(nod-20) if nod>20 else -45+.12*(nod+45) if nod<-45 else nod)
        flat = sqrt(1-aside*aside)
        free = (1-lying)*min(1,max(0,(up[2]+.35)/.6))
        want = unit(up*(1-free)+np.array((aside,-sin(kept)*flat,cos(kept)*flat))*free)
        turn = q.to_matrix()
        if want@up<.9999:
            back = V(up).rotation_difference(V(want)).to_matrix()
            pin = root+m@(vec(self.skull)+(0,2.4,9.6))
            base = pin+np.array(back)@(base-pin)+up*(1.2*sqrt(max(0,1-(want@up)**2)))
            turn = back@turn
        rim = np.array([tuple(radial(tau*k/16)*(BRIM+.2)-Z*.4) for k in range(16)])
        for i in range(24 if lying>0 or base[2]<BRIM+6 else 1):
            s = i/23
            at, whole = base+m@(0,-4.5*s,2.5*s), np.array(turn@Matrix.Rotation(LEAN+s*1.25,3,'X'))
            if (at+rim@whole.T)[:,2].min()>=1.:
                break
        return at, whole

    def headgear(self):
        at, turn = self.hat_now
        self.placed('Hat','Head','kasa',at,turn)
        # The cord under her chin.
        m = self.axes_of('Head')
        base = vec(self.position('Head'))+m@vec(self.skull)
        if not hasattr(self,'chin'):
            self.chin = np.array([[tuple(skin(side*a,z,l)) for a,z,l in ((1.5,7.2,1.3),(1.38,3.6,.75),(1.0,1.0,.55))]+[(side*.25,-3.0,-.55)] for side in (-1,1)])
            self.ends = np.array([[(0,-3.1,-.55),(side*.5,-3.5,-1.5),(side*.8,-3.3,-2.9)] for side in (-1,1)])
        blocks = []
        for k,side in enumerate((-1,1)):
            path = np.concatenate([[at+turn@(side*5.4,1.4,1.2)],base+self.chin[k]@m.T])
            blocks.append((tube(halved(halved(path)),.12,m[:,1],6),lambda i,j: 'golddark',1,False))
            blocks.append((tube(halved(base+self.ends[k]@m.T),[.15,.15,.14,.13,.1],m[:,0],6),lambda i,j: 'golddark',1,False))
        # A crane feather stuck in the band of the crown.
        root = at+turn@(vec(cone(radians(-150),2.0))+(0,0,.4))
        way, lag = unit(turn@(-.25,.86,.62)), np.array((0,self.lean*.8,0))-vec(self.velocity)*.12
        path = np.array([root,root+way*4.2,root+way*8.4+lag*.5-(0,0,.1),root+way*12.2+lag*1.3-(0,0,1.2),root+way*15.4+lag*2.2-(0,0,3.0)])
        notch = np.ones((1,len(PLACES),len(PLUME_AT)))
        notch[0,8,5:9] = .76
        blocks.append((self.plume(halved(halved(path))[None],unit(unit(turn@(-.7,-.1,.7))+(-.5,0,0)),1.25,[0.],notch)[0],feather_tone(True,True,'ivoryshade'),1,False))
        self.cast('Head things','Head',blocks)

    def locks(self, frame, speed, draw):
        """Two points of the bob that hang loose on either cheek, and three at the nape."""
        m = self.axes_of('Head')
        base, blocks = vec(self.position('Head'))+m@vec(self.skull), []
        if not hasattr(self,'tufts'):
            self.tufts = [(np.array(tuple(skin(a if a<pi else a-tau,z,1.1))),np.array(tuple(radial(a))),long,half)
                          for a,z,long,half in ((-1.60,8.8,8.6,.95),(1.60,8.8,8.2,.95),(-2.5,1.5,5.2,1.1),(2.45,1.2,5.8,1.1),(3.0,.6,6.2,1.15))]
        fall, i = unit(-m[:,2]*.35-(0,0,.65)), np.arange(5)
        for c,(root,way,long,half) in enumerate(self.tufts):
            out = m@way
            guide = base+m@root+fall*(long*i/4)[:,None]+out*(.35*np.sin(pi*i/4))[:,None]
            path = self.solve(f'Lock {c}',guide+self.go,(0,.14*speed+.05*self.flutter*self.wave(frame,.3,c),-.04),.5,.58,(),None,2.2 if c<2 else 3.5)-self.go
            if draw:
                blocks.append((blade(halved(path),half*np.array((.6,.9,1.05,1.05,.98,.84,.62,.36,.04)),m[:,1] if c<2 else np.cross(out,(0,0,1.))),
                               lambda i,j: 'hairlit' if j==1 and 1<i<5 else 'hair',1,False))
        if draw:
            self.cast('Locks','Head',blocks)

    # ---- what hangs from the hat ----
    def veil(self, frame, speed, spin, draw):
        """Wine cloth: a short veil on either side ahead of her face, which stays free, and a long one on either side behind."""
        at, turn = self.hat_now
        m = self.axes_of('Head')
        base = vec(self.position('Head'))+m@vec(self.skull)
        go = V(self.go)
        bodies = [(self.position('Spine1')+go,self.position('Neck')+go,6.6),(self.position('LeftArm')+go,self.position('RightArm')+go,5.0),
                  (V(base+m@(0,.2,2))+go,V(base+m@(0,.2,8))+go,6.6)]
        for number,((name,side),(flat,wide,long)) in enumerate(self.veils.items()):
            a, b, _, cords, links = VEILS[name]
            sign, behind = -1 if side=='Right' else 1, name=='back'
            c, t = np.arange(cords)[:,None], ((np.arange(links)+.5)/links)[None]
            deg = np.radians((a+(b-a)*np.arange(cords)/(cords-1))*sign)
            round_ = np.stack([np.sin(deg),-np.cos(deg),0*deg],-1)
            out, roots = round_@turn.T, at+(round_*(BRIM-1.15)+(0,0,.05))@turn.T
            swing = self.flutter*self.waves(frame,.31,number*1.7+c*.7-3.6*t)*(.25+.55*t)
            aim = np.array((0,0,-1.))+out[:,None]*(.10*(1-t))[...,None]+np.stack([swing*.4,(.55 if behind else .10)*self.lean*(.4+t)+swing*.6+(.16*t if behind else 0),0*swing],-1)
            guide = np.concatenate([roots[:,None],roots[:,None]+np.cumsum(unit(aim)*(long/links),1)],1)
            force = (0,(.15 if behind else .09)*speed,-.07+.08*spin)
            chains = [self.solve(f'Veil {name} {side} {k}',guide[k]+self.go,force,.28,.72,bodies if behind else (),.9)-self.go for k in range(cords)]
            if not draw:
                continue
            if not behind:
                # It may swing toward her nose, not over her face: however hard it blows, a cord leans back by little more than an eighth of its length.
                back_, chains = turn[:,1], np.array(chains)
                rel = chains-chains[:,:1]
                size, far = np.sqrt((rel*rel).sum(2,keepdims=True)), rel@back_
                rel = rel-back_*np.maximum(0,far-.13*size[...,0])[...,None]
                chains = chains[:,:1]+unit(rel+(0,0,-1e-3))*size
            grid = self.fine(np.array(chains),13,19)
            u, v = np.linspace(0,1,13)[:,None], np.linspace(0,1,19)[None,:]
            grid = grid+Sheet(grid,sign,2).n*((.62 if behind else .42)*np.sin(u*(19 if behind else 9)+number+v*1.2)*np.clip(v*1.6,0,1))[...,None]
            if not behind:
                # Both hang on the far side of her face, whichever way they blow. That is not seen, unless they would cover her eye.
                grid[...,0] += max(0,base[0]+(3. if side=='Right' else 6.)-grid[...,0].mean())
            o = self.plumes[side][2] if self.raised<.2 else -1.        # raised wings are behind the hat and all that hangs from it
            if behind and abs(o)>.25:
                need = self.lack(grid,self.wing_now[side][::2],1 if o>0 else -1,1.6,2.2).max(0)
                need = np.maximum.accumulate(need)
                grid[...,0] += (1 if o>0 else -1)*need[None]
            self.lay(f'Veil {name} {side}','Head',self.on_deck(flat.on(Sheet(grid,sign,2)),.8),flat)

    def vials(self, frame, speed, spin, draw):
        """Six glass vials on gilded cords, each with a light of its own in it. The light is drawn on the side the camera sees."""
        at, turn = self.hat_now
        blocks, links = [], 3
        t = (np.arange(links)+1)/links
        for c,(deg,long) in enumerate(VIALS):
            root = at+turn@(vec(radial(radians(deg)))*(BRIM-.35)-(0,0,.1))
            aim = np.stack([self.flutter*.25*self.wave(frame,.33,c*2.9)*np.ones(links),min(.42,max(-.42,self.lean*.36))*(.5+t)+self.flutter*.34*self.wave(frame,.41,c*1.7),-np.ones(links)],-1)
            guide = np.concatenate([[root],root+np.cumsum(unit(aim)*((long+2.2)/links),0)])
            path = self.solve(f'Vial {c}',guide+self.go,(0,.15*speed,-.10+.04*spin),.24,.82,(),4.6)-self.go
            if not draw:
                continue
            on = unit(path[-1]-path[-2])
            neck = path[0]+unit(path[-1]-path[0])*long
            line = halved(np.array([path[0]+(0,0,.4),path[1]*.7+neck*.3,neck]))
            blocks.append((tube(line,.16,turn[:,1],6),lambda i,j: 'gold',1,False))
            s = 1.08 if c%2 else 1.
            u, v = square_to(on,np.array((1.,0,0)) if abs(on[0])<.8 else np.array((0,1.,0)))
            a = tau*np.arange(18)/18
            d, r = GLASS[:,0]*s, GLASS[:,1]*s
            blocks.append((neck+on*d[:,None,None]+(u*np.cos(a)[None,:,None]+v*np.sin(a)[None,:,None])*r[:,None,None],lambda i,j: GLASS_TONES[i],1,False))
            # A drop of pink fire, its hot heart, and a gleam on the glass.
            wide = np.cross((1.,0,0),on)
            wide = unit(wide) if abs(wide).max()>.3 else np.array((0,1.,0))
            near, flick = neck-np.array((1.50*s,0,0)), .12*self.wave(frame,.5,c*2.1)
            k = np.arange(5)/4
            for lo,hi,size,high,paint in ((1.15,3.75,.98,.0,'soul'),(1.85,3.5,.62,.14,'blush'),(2.25,3.3,.34,.26,'hot')):
                run = near+on*((lo+(hi-lo)*k)*s)[:,None]+wide*(flick*(1-k))[:,None]-(high,0,0)
                blocks.append((blade(halved(run),size*s*np.array((.03,.32,.62,.86,1.,1.02,.92,.62,.10)),wide,.10),lambda i,j,paint=paint: paint,0,False))
            k = np.arange(4)
            run = near+on*((1.55+.42*k)*s)[:,None]+wide*((-.92-.16*np.sin(pi*k/3))*s)[:,None]+(.18,0,0)
            blocks.append((blade(halved(run),[.03,.10,.13,.14,.12,.08,.02],wide,.3),lambda i,j: 'hot',0,False))
        if draw:
            for g,*_ in blocks:
                self.on_deck(g)
            self.cast('Vials','Head',blocks)

    # ---- scarf ----
    def scarf(self, frame, speed, spin, draw):
        """Two loose turns of wine silk round her neck, and two ends that stream behind her: a long one with a gilded spine and a short one."""
        m = self.axes_of('Spine2')
        level = unit(np.array((m[0,1]*.3,max(.55,m[1,1]),0)))*(1 if self.strength>=0 else -.7)
        go = V(self.go)
        body, s, blocks = [(self.position('Hips')+go,self.position('Spine2')+go,6.8)], abs(self.strength), []
        for name,links,step,droop,lift,phase,wide,(k,deg,off) in (('Scarf long',14,3.3,.42,.9,0.,2.35,(5.9,172,2.6)),('Scarf short',10,3.0,.95,.7,1.9,1.9,(5.6,194,2.4))):
            root = self.round_at(k,np.array([deg]),off)[0]
            t = (np.arange(links)+1)/links
            wave = self.waves(frame,.27,phase-5.6*t)*(.55+.9*s)
            fall = np.interp(t,[0,.18,.5,.8,1],[-.35,.35,1.25,.55,-.55])*(1-.5*s)
            rise = -droop*fall+.42*wave*(.25+.75*t)+lift*speed*(.4+.8*t)+.25*spin
            aim = level+np.stack([0*rise,0*rise,rise],-1)
            guide = np.concatenate([[root],root+np.cumsum(unit(aim)*step,0)])
            path = self.solve(name,guide+self.go,(0,.14+.24*speed+.2*s,-.05+.05*wave[-1]),.22,.78,body,1.2)-self.go
            if not draw:
                continue
            for _ in range(4):
                path = np.concatenate([path[:1],(path[:-2]+path[1:-1]*2+path[2:])*.25,path[-1:]])
            path = halved(halved(path))
            n = len(path)-1
            t, on = np.arange(n+1)/n, ways(path)
            over = np.cross((1.,0,0),on)
            size = np.sqrt((over*over).sum(1))
            over = np.where(size[:,None]>.3,over/np.maximum(1e-6,size)[:,None],(0,0,1.))
            # Never the other way round from one row to the next.
            over = over*np.concatenate([[1.],np.cumprod(np.where((over[1:]*over[:-1]).sum(1)<0,-1.,1.))])[:,None]
            thick = np.cross(on,over)
            w = wide*np.interp(t,[0,.12,.4,.75,.9,1],[.50,.68,1,1.05,.85,.55])
            tilt = (.95*self.waves(frame,.17,phase*1.6-6.6*t)+.25)*np.minimum(1,t*4)
            c, z = np.cos(tilt)[:,None], np.sin(tilt)[:,None]
            face_, side = over*c+thick*z, thick*c-over*z
            a, h = SILK[:,0], SILK[:,1]
            # A swallow's tail: two points and a notch between them.
            pull = np.maximum(0,(t-.82)/.18)[:,None]*(2.6*np.abs(a)-2.1*(1-np.abs(a))+np.where(a>0,1.2,0))[None]
            grid = path[:,None]+face_[:,None]*(w[:,None]*a[None])[...,None]+side[:,None]*h[None,:,None]+on[:,None]*pull[...,None]
            blocks.append((self.on_deck(grid,.7),lambda i,j,n=n: 'gold' if j in (2,8) and 5<i<n-3 else 'golddark' if i==n-4 else SILK_TONES[j],1,False))
        if not draw:
            return
        a = 360*np.arange(36)/36
        ahead = (1+np.cos(np.radians(a)))/2
        for turn,(high,low,off,thick) in enumerate(((6.05,5.35,1.35,1.25),(5.75,4.75,1.95,1.35))):
            lift = off+.3*np.sin(np.radians(a*3+turn*70))
            path = np.array([self.round_at(k,np.array([d]),l)[0] for k,d,l in zip(high-(high-low)*ahead**1.5,a,lift)])
            blocks.append((tube(path,thick*(1+.12*np.sin(np.radians(a*4+turn*50))),m[:,2],12),
                           lambda i,j,turn=turn: 'winedark' if j in (6,7,8) or (i+turn*3)%9==0 else 'winelit' if j in (1,2) and (i+turn*4)%9 in (3,4,5) else 'wine',1,True))
        self.cast('Scarf','Spine2',blocks)

    # ---- legs ----
    def leg(self, side):
        """Slim black trousers, gathered under the knee, and gaiters bound with wine cord down to the boot."""
        top, knee, ankle = (vec(p) for p in self.legs_now[side])
        limbs, hip, m = self.who['limbs'], vec(self.position('Hips')), self.axes_of(side+'Leg')
        thigh, shin, size = knee-top, ankle-knee, limbs['thigh']
        on = unit(shin)
        path = np.array([hip+(top-hip)*.55-thigh*.04,top+thigh*.18,top+thigh*.5,top+thigh*.8,knee+(on-unit(thigh))*.3,knee+on*2.2,knee+on*4.6])
        cloth = tube(halved(path),size*np.array((.8,.94,1.0,1.02,1.0,.96,.92,.86,.82,.78,.76,.76,.60)),m[:,0],18)
        u, v = square_to(on,m[:,0])
        fore = v if v@m[:,1]<0 else -v
        r = limbs['shin']

        def spot(a, t, w, dip, calf):
            """Points round the shin at a radians from ahead: one t, w, dip and calf for each row."""
            t, w, dip, calf = (np.asarray(x,float)[:,None] for x in (t,w,dip,calf))
            c = np.cos(a)
            return knee+shin*t[...,None]+on*(dip*np.maximum(0,c)**3)[...,None]+(u*(np.sin(a)*.94)[...,None]+fore*(c*np.where(c>0,1.02,1.02+calf))[...,None])*(w*r)[...,None]
        n = 28
        blocks = [(cloth,lambda i,j: 'clothdark' if j in (12,13,14) else 'cloth',1,False),
                  (spot(np.broadcast_to(tau*np.arange(n)/n,(len(GAITER),n)),*GAITER.T),lambda i,j: GAITER_TONES[i],1,False)]
        # Wine piping down the outer seam, and the creases that a bent knee and hip press into the cloth.
        core, rows = cloth.mean(1), np.arange(1,11)
        seam = 0 if side=='Left' else 9
        blocks.append((tube(cloth[rows,seam]+unit(cloth[rows,seam]-core[rows])*.05,.17,m[:,1],6),lambda i,j: 'winelit',.2,False))
        bent = min(1,max(0,1-float(unit(thigh)@on))*2.2)
        for first,last,j0,j1,wide,more in ((1,7,3,6,.16,.10),(2,9,14,11,.17,.12),(5,10,8,4,.10,.20),(6,11,16,12,.09,.22),(2,6,7,8,.12,.06)):
            i, w = np.arange(first,last), wide+more*bent
            j = (j0+(j1-j0)*(i-first)/(last-1-first)+(0 if side=='Left' else 9))%18
            a, g = j.astype(int), (j-j.astype(int))[:,None]
            run = cloth[i,a]*(1-g)+cloth[i,(a+1)%18]*g
            run = halved(run+unit(run-core[i])*.06)
            swell = w*np.sin(pi*(.06+.88*np.arange(len(run))/(len(run)-1)))**.8
            blocks.append((blade(run,swell,np.cross(ways(run),run-halved(core[i])),.35),lambda i,j: 'clothdark',0,False))
        t = .30+.525*np.arange(41)/40
        for way in (1,-1):
            a = (way*(tau*2.0*np.arange(41)/40)+pi)[:,None]
            line = spot(a,t,np.interp(t,[.24,.40,.56,.72,.84],[1.13,1.07,.96,.81,.73]),0*t,np.interp(t,[.24,.40,.56,.72,.84],[.04,.24,.18,.06,0]))[:,0]
            blocks.append((tube(line,.19,on,6),lambda i,j: 'wine',.35,False))
        self.cast('Leg '+side,'Hips',blocks)

    # ---- arms and knives ----
    def reach_arms(self, frame):
        """Shoulder, elbow, hand and the way the grip runs through it, for each arm. Hands and elbows move only along the camera's axis (clear_arms)."""
        out, unit_ = {}, self.rig.matrix_world.to_scale().x
        chest = self.frame('Spine2')
        for side,held in zip(('Right','Left'),self.held):
            sign = -1 if side=='Right' else 1
            joint, bend, hand = self.position(side+'Arm'), self.position(side+'ForeArm'), self.grip(side)
            shoulder = joint+chest@V((.3*sign,0,.3))
            upper, lower = (bend-joint).length, (hand-bend).length
            haft = self.level(held) if held.at=='hand' else None
            elbow = self.bent(shoulder,bend+chest@V((.3*sign,0,0)),hand,upper*1.01,lower*1.01)
            elbow, free = self.clear_arms(side,shoulder,elbow,hand,haft,held)
            if held.at=='hand':
                if not hasattr(held,'home'):
                    held.home = held.rest.copy()
                turn = (self.rig.matrix_world@self.bone(side+'Hand').matrix).to_quaternion()
                held.rest = held.home+turn.inverted()@((free-hand)/1000/unit_)
            out[side] = shoulder, elbow, free, haft
        return out

    def hat_shape(self):
        """Points of the hat, in its own axes."""
        if not hasattr(self,'hat_form'):
            self.hat_form = array([cone(tau*k/28,r) for r in (BRIM,BRIM*.75,BRIM*.5,BRIM*.25,1.) for k in range(28)])
        return self.hat_form

    def level(self, held):
        """Tip a knife up until it rests on the deck. Returns the way it points."""
        height = self.grip(held.side).z-.6*self.ink
        if not hasattr(held,'form'):
            p = array(held.solid.vertices)
            held.form = p[:,0], p[:,2]
        x, z = held.form
        for _ in range(120):
            s, c = sin(radians(held.aim)), cos(radians(held.aim))
            low = x*s+z*c
            k = int(low.argmin())
            if height+low[k]>=-.01:
                break
            held.aim += (1 if c>=0 else -1)*(1 if x[k]>0 else -1)
        return radial(-radians(held.yaw))*cos(radians(held.aim))+Z*sin(radians(held.aim))

    @staticmethod
    def knife_line(held, hand, haft):
        return vec(hand)+np.linspace(-6.5,held.spec['tip'][0],20)[:,None]*vec(haft)

    def clear_arms(self, side, shoulder, elbow, hand, haft, held):
        """Elbow and hand, moved toward the camera or away from it until arm and knife pass outside hat, coat, satchel and mantle."""
        spine = self.position('Spine2').x
        sign = -1 if side=='Right' else 1
        way = sign if (hand.x-spine)*sign>-2.5 else -sign
        at, turn = self.hat_now
        others = [at+self.hat_shape()@turn.T]+[self.sheets[side,name].p[::2,::3].reshape(-1,3) for name in PANELS]
        a, b, c = vec(shoulder), vec(elbow), vec(hand)
        if self.shutness<=.05:
            others.append(self.wing_now[side][::2])
        high = min(26,self.lack(read(np.array([a,b]),np.linspace(.6,1,3)),np.concatenate(others),way,2.8,2.2).max())
        if side=='Right':
            others.append(self.points['satchel'][::9]@self.satchel_now[1].T+self.satchel_now[0])
        line = read(np.array([b,c]),np.linspace(0,1,7))
        if haft is not None:
            line = np.concatenate([line,self.knife_line(held,hand,haft)])
        low = min(26,self.lack(line,np.concatenate(others),way,2.4,2.2).max())
        return elbow+X*(way*max(high,low*.72)), hand+X*(way*low)

    def arm(self, side):
        shoulder, elbow, hand, haft = self.arms_now[side]
        a, b, c = vec(shoulder), vec(elbow), vec(hand)
        fore = c-b
        up, low, long = unit(b-a), unit(fore), np.sqrt((fore*fore).sum())
        sign, m = -1 if side=='Right' else 1, self.axes_of('Spine2')
        # A slim black sleeve, caught under the bracer.
        path = np.array([a-m[:,0]*sign*2.2+m[:,2]*.2,a,a+(b-a)*.3,a+(b-a)*.62,a+(b-a)*.86,b+unit(up+low)*.2,b+low*1.1,b+low*2.2])
        ref = self.axes_of(side+'ForeArm')[:,1]
        cloth = tube(halved(path),[1.9,2.2,2.4,2.4,2.35,2.25,2.25,2.35,2.45,2.5,2.45,2.35,2.2,2.0,1.6],m[:,0],16)
        # The bracer: black, bound with wine cord, a gilded edge at the elbow and a broad ring at the wrist.
        u, v = square_to(low,ref)
        band = max(5.4,long-3.8)
        rows = np.array([(.9,1.7),(.95,2.42),(1.35,2.50),(1.75,2.42),(1.8,2.18),(4.6,2.0),(band-.05,1.42),(band,1.72),(band+.35,1.86),(band+.75,1.86),(band+1.05,1.72),(band+1.1,1.25)])
        round_ = lambda t: u*np.cos(t)[...,None]+v*np.sin(t)[...,None]
        guard = b+low*rows[:,0][:,None,None]+round_(tau*np.arange(22)/22)[None]*rows[:,1][:,None,None]
        blocks = [(cloth,lambda i,j: 'clothdark' if j in (3,4,5) else 'cloth',1,False),(guard,lambda i,j: BRACER_TONES[i],1,False)]
        h = 1.9+(band-2.1)*np.arange(33)/32
        for way in (1,-1):
            line = b+low*h[:,None]+round_(way*tau*1.5*np.arange(33)/32)*(np.interp(h,[1.8,4.6,band],[2.2,2.02,1.44])+.02)[:,None]
            blocks.append((tube(line,.16,low,6),lambda i,j: 'wine',.35,False))
        self.cast('Arm '+side,'Spine2',blocks)
        self.hand(side,elbow,hand,haft,(hand-elbow).normalized())

    def hand(self, side, elbow, hand, haft, low):
        """Raikon's hand. Its fingers take the longest of all of her to work out, so a hand that is held as one before it is that one again, put in its place."""
        if haft is None and side.lower() not in self.clip:
            self.clip[side.lower()] = 'loose'
        back = self.frame(side+'Hand')@X*(1 if side=='Left' else -1)
        back = back-low*back.dot(low)
        back = back.normalized() if back.length>.1 else low.orthogonal().normalized()
        thumb = low.cross(back)*(1 if side=='Left' else -1)
        key = None
        if haft is not None:
            on = low-haft*low.dot(haft)
            if on.length>.35:
                on.normalize()
                over = haft.cross(on)
                # how the wrist meets the grip, and how the back of the hand is turned
                key = side,'grip',thumb.dot(haft)>=0,over.dot(back)>=0,round(low.angle(haft)*14),round(atan2(back.dot(over),back.dot(haft))*5)
                own = on, over, haft
        else:
            pose = self.at_frame(side.lower(),'loose',self.now)
            if pose!='open':
                key = side,pose,round(max(0,back.x)*16)
                own = low, back, thumb
        if key is None:
            super().hand(side,elbow,hand,haft,low)
            return
        m, at = np.array([tuple(v) for v in own]), vec(hand)
        if key not in self.grips:
            self.taking = []
            super().hand(side,elbow,hand,haft,low)
            self.grips[key] = [(name,parent,(points-at)@m.T,model) for name,parent,points,model in self.taking]
            self.taking = None
            return
        for name,parent,points,model in self.grips[key]:
            self.lay(name,parent,points@m+at,model)
        for each in (' grip',' fist',' palm',' loose'):
            if side+each in self.parts:
                self.parts[side+each].hide_render = side+each!=self.grips[key][0][0]

    def slips(self, frame, speed, draw):
        """A slip of wine silk in the ring of each knife."""
        t = (np.arange(4)+.5)/4
        for side,held in zip(('Right','Left'),self.held):
            flat, a = radial(-radians(held.yaw)), radians(held.aim)
            ring = vec(self.arms_now[side][2]-(flat*cos(a)+Z*sin(a))*6.4)
            sway = .35*self.lean+self.flutter*.6*self.waves(frame,.37,a+2-2.4*t)
            guide = np.concatenate([[ring],ring+np.cumsum(unit(np.stack([0*t,sway,-1+0*t],-1))*1.55,0)])
            path = self.solve('Slip '+side,guide+self.go,(0,.14*speed,-.10),.25,.78,(),1.)-self.go
            name = side+' slip'
            if draw and held.at=='hand':
                self.cast(name,side+'Hand',[(self.on_deck(blade(halved(path),[.16,.34,.50,.60,.66,.66,.58,.38,.03],np.array((0,1.,0)),.25)),
                                             lambda i,j: 'gold' if i==5 else 'winelit' if j in (1,2) else 'wine',1,False)])
            if draw and name in self.parts:
                self.parts[name].hide_render = held.at!='hand'

    def anchors(self):
        """Points for effects the bones do not know (render.py): her eye under the hat, her arms as they are drawn, and as her scabbard the seal of the satchel
        her knives come from, metres."""
        q, root, (high,ahead,_) = self.frame('Head'), self.position('Head'), EYE
        near = -1 if (q@X).x>=0 else 1
        x, y, z = beside_nose(ahead,high,.3)
        eye = lambda side: root+q@(self.skull+V((x*side,y,z)))
        aside = min(1,abs((q@Y).y))
        at, turn = self.satchel_now
        arms = {name+side[0]:self.arms_now[side][k]/1000 for side in SIDES for name,k in (('elbow',1),('hand',2))}
        return dict(eyes=((eye(1)+eye(-1))*.5).lerp(eye(near),aside)/1000, scabbard=V(at+turn@(0,-2.4,-.75))/1000, **arms)
