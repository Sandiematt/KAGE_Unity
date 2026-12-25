"""Sayo's models and costume: a narrow face with an upturned nose and a rising almond eye, silver hair combed up to a high ponytail with a forelock over the
brow, a short indigo riding coat lined with wine that falls in points and is open over the forward leg, a wine sash, a scarf in two tails, one silver-laced
shoulder plate (right), one silver shin guard (left), riding boots, the Quiet Kodachi and its lacquered scabbard. Needs Blender.
Millimetres, upright: +X her left, -Y ahead, +Z up.

How it is made: as Raikon's (raikon_parts.py). What lies on cloth is modelled flat, x across, z down from the top (negative) and y = -lift off the cloth, and
is warped onto the simulated sheet under it. So trim and folds follow the cloth and cannot cut through it. His hands, his ink and his cloth code are used here.

More clip fields than moves.py has, read here. One value, or one per exposure:
  hands     'ready': the iai stance. Her left hand holds the scabbard's mouth with the thumb on the guard, and her right one waits open just over the grip.
            'draw': the same, but the right hand is closed on the grip. Once the kodachi is out the left one stays at the mouth.
            'keep': the left hand at the mouth as in 'ready', and the right arm as the take and the clip aim it.
            'both': her left hand takes the grip too, wherever it can reach it. 'right': it does not. 'auto' (the default): it does when her source brings it
            within 9 mm of the grip. While she holds the scabbard as a weapon (off_carry 'hand') her left hand is on that, whatever this says
  left      what her empty left hand does: 'fist' (the default), 'loose' (at rest) or 'open' (a palm). right is the same for the other hand
  slide     mm the kodachi has run forward through her right hand
  bared     mm the kodachi stands out of the scabbard while carry is 'back' (0 by default): the thumb's flick, a half-drawn guard, the first inch of a draw.
            The hand on the grip goes with it, the left one stays at the mouth. All of the blade is out at 30
  near      mm her right hand is moved toward the camera while the kodachi is in it (0 by default): about 6 where fist and grip lie over the ponytail, or the hair
            is pressed back from them and breaks up. Only what covers what changes
  roll      degrees the kodachi is turned about its grip: 0 has the edge down, 180 up. In the scabbard the edge is up
  off_roll  the same for the scabbard in her left hand
  off_near  mm her left hand is moved toward the camera while it holds the scabbard as a weapon, so that the scabbard passes in front of her and not behind her
            coat (0 by default). The picture is flat: only what covers what changes
  wind      how hard it blows from ahead of her: 'calm' (the default: hair and scarf hang still), 'gust', 'gale', or a number (WIND). Below 0 it blows from behind
Fields of moves.py that mean something of their own here:
  carry     'back' is in the scabbard, wherever the scabbard is: at her hip, or in her left hand (off_carry 'hand')
  off_carry the scabbard: 'back' at her left hip in the sash (the default, also in a clip with blade), 'hand' (the default of a clip with off_blade), or 'none'
  off_blade off_yaw   where the scabbard's capped end points while her left hand has it. off_blade 180 more than the arm has it reversed along the forearm
"""
from itertools import chain
from math import atan2, cos, degrees, hypot, pi, radians, sin, sqrt, tau
import bpy
import bmesh
import numpy as np
from mathutils import Matrix, Quaternion, Vector as V
from costume import Chain, X, Y, Z, smooth
from parts import Solid, radial
from wardrobe import PADS, SIDES, ArmorCostume, axes
from characters import raikon_parts
from characters.kuroe_parts import keyed, leaf as slow_leaf
from characters.raikon_parts import (ANGLES, INNER, Drape, Flat, RaikonCostume, Shape, hand_turn, noise, outside, panel, rivet, shine, shove,
                                     smoothed, stroke)
from characters.sayo import CAP, GUARD, HOLD, RISE, TIP

def lazy_loft(solid, rings, tones, loop=False):
    """Solid.loft for a costume that shapes the same parts in every drawing. The faces and their paints are worked out when somebody asks for them, and that is
    once for each part, when its mesh is made: after that only the points move."""
    start, n = len(solid.vertices), len(rings[0])
    for ring in rings:
        assert len(ring)==n
        solid.vertices.extend(ring)
    solid.__dict__.setdefault('_todo',[]).append((start,n,len(rings),tones,loop))


def _settled(field):
    def read(solid):
        for start,n,count,tones,loop in solid.__dict__.pop('_todo',()):
            faces, colors = solid.__dict__['_faces'], solid.__dict__['_colors']
            for i in range(count if loop else count-1):
                a, b = start+i*n, start+((i+1)%count)*n
                for j in range(n):
                    k = (j+1)%n
                    faces.append((a+j,a+k,b+k,b+j))
                    colors.append(tones(i,j) if callable(tones) else tones[i])
            if not loop:
                end = start+(count-1)*n
                faces.extend((tuple(range(start,start+n)),tuple(range(end,end+n))))
                colors.extend((colors[-(count-1)*n],colors[-1]))
        return solid.__dict__[field]

    def write(solid, value):
        if '_todo' in solid.__dict__:
            read(solid)
        solid.__dict__[field] = value
    return property(read,write)


AROUND = np.array(((1,0),(.55,.8),(0,1),(-.55,.8),(-1,0),(-.55,-.8),(0,-1),(.55,-.8)))


def unit(v):
    return v/np.maximum(1e-9,np.linalg.norm(v,axis=-1,keepdims=True))


def leaf(solid, path, widths, across, paint, thick=.42):
    """kuroe_parts.leaf by arrays: a blade of hair or cloth, flat, pointed, with a ridge down the middle."""
    p = np.array([tuple(q) for q in path])
    along = unit(np.concatenate([p[1:2]-p[:1],p[2:]-p[:-2],p[-1:]-p[-2:-1]]))
    a = np.array(tuple(across))
    u = a-along*(along@a)[:,None]
    if (np.linalg.norm(u,axis=1)<=.05).any():
        return slow_leaf(solid,path,widths,across,paint,thick)
    u = unit(u)
    v, w = np.cross(along,u), np.asarray(widths,float)[:,None,None]
    rings = p[:,None]+u[:,None]*(AROUND[None,:,:1]*w)+v[:,None]*(AROUND[None,:,1:]*w*thick)
    solid.loft([[V(q) for q in ring] for ring in rings.tolist()],paint if callable(paint) else (lambda i,j: paint))


def quick_cord(solid, path, radii, paint, n=10, loop=False):
    """Solid.cord by arrays: the frame is carried along the path, and the rings are drawn at once."""
    p, count = np.array([tuple(q) for q in path]), len(path)
    on = unit(np.roll(p,-1,0)-np.roll(p,1,0)) if loop else unit(np.concatenate([p[1:2]-p[:1],p[2:]-p[:-2],p[-1:]-p[-2:-1]]))
    u, us = V(on[0]).orthogonal(), []
    for axis in map(V,on.tolist()):
        u = (u-axis*u.dot(axis)).normalized()
        us.append(tuple(u))
    us = np.array(us)
    vs = np.cross(on,us)
    turn = tau*np.arange(n)/n
    r = np.asarray(radii,float)[:,None,None] if isinstance(radii,(list,tuple)) else radii
    rings = p[:,None]+(us[:,None]*np.cos(turn)[None,:,None]+vs[:,None]*np.sin(turn)[None,:,None])*r
    solid.loft([[V(q) for q in ring] for ring in rings.tolist()],paint if callable(paint) else [paint]*count,loop)


# Only she is drawn in this process, so it holds for the parts she borrows too.
Solid.loft, Solid.cord, Solid.faces, Solid.colors = lazy_loft, quick_cord, _settled('_faces'), _settled('_colors')
raikon_parts.leaf = leaf
GUARD_THUMB = []            # where her left hand is and which way the guard lies from it, while the thumb is on the guard


def digit(solid, path, sizes, side, back, beside=(), folds=(), edge=0, tip=True):
    """raikon_parts.digit, but for the thumb of a hand at the scabbard's mouth: that one lies along the mouth with its end on the guard, ready to push."""
    if GUARD_THUMB and len(path)==9 and sizes[0][0]==.74:
        hand, on = GUARD_THUMB
        seen = (-X+Z*.75)
        seen = (seen-on*seen.dot(on)).normalized()
        path = smooth([path[0],hand+on*1.5+seen*2.15,hand+on*3.0+seen*2.35,hand+on*4.4+seen*2.25,hand+on*5.25+seen*1.95])
        side, back = on.cross(seen), seen
    return plain_digit(solid,path,sizes,side,back,beside,folds,edge,tip)


plain_digit, raikon_parts.digit = raikon_parts.digit, digit


def points_of(vertices):
    return np.fromiter(chain.from_iterable(vertices),np.float64,3*len(vertices)).reshape(-1,3)


def supple(path, way, first, last, long, floor):
    """A strand that bends as one: from link to link it turns first degrees at most near its root and last near its end, and every link is as
    long as it was cut. way is the direction it leaves its root in. It lies on the deck, floor mm up, and runs on along it."""
    n = len(path)-1
    ways = [b-a for a,b in zip(path,path[1:])]
    ways = [w.normalized() if w.length>1e-4 else way for w in ways]
    # Where it is squeezed together its links point every way: what counts is where they go on the whole.
    ways = [ways[0]]+[(a+b*2+c) for a,b,c in zip(ways,ways[1:],ways[2:])]+[ways[-1]]
    out, before = [path[0]], way
    for i,on in enumerate(ways):
        on = on.normalized() if on.length>1e-3 else before
        most, far = radians(first+(last-first)*i/(n-1)), before.angle(on)
        if far>most:
            on = before.slerp(on,most/far,on).normalized()
        p = out[-1]+on*long
        if p.z<floor:
            rise = max(-long,min(long,floor-out[-1].z))
            level = V((on.x,on.y,0))
            level = level.normalized() if level.length>.05 else V((way.x,way.y,0)).normalized()
            p = out[-1]+level*sqrt(max(0,long*long-rise*rise))+Z*rise
            on = (p-out[-1]).normalized()
        out.append(p)
        before = on
    return out


WIND = dict(calm=0., gust=.5, gale=1.)
UNLIT = ('rose','lash','edge','glow','hot','knuckle')       # one flat tone, whichever way they face


# ---- head ----------------------------------------------------------------------------------------------------------
# Her profile: how far each height of her face stands out ahead of the middle of her head, mm. The chin is 0. The nose turns up: its tip is higher than its root
# at the lip, and the bridge above it is hollow.
PROFILE = [(0,3.6),(.2,4.45),(.48,4.95),(.85,5.1),(1.25,4.95),(1.55,4.98),(1.8,5.36),(2.05,5.60),(2.28,5.54),(2.46,5.24),(2.66,5.58),(2.9,5.95),(3.15,6.02),(3.42,5.86),
           (3.62,6.02),(3.86,6.62),(4.12,7.24),(4.4,7.78),(4.68,8.04),(4.95,7.86),(5.35,7.28),(5.9,6.68),(6.5,6.32),(7.1,6.28),(7.7,6.60),(8.6,6.86),(10.0,6.35),(11.6,4.8),(12.8,2.4)]
# The plane of her cheeks behind it, half her breadth, and how far back the head goes. High and broad at the cheekbone, and narrow at the chin.
CHEEK = [(0,3.1,.65,2.8),(.3,3.8,1.12,2.3),(.75,4.25,1.55,1.6),(1.25,4.5,1.98,.8),(2.0,4.72,2.55,-.4),(3.1,5.05,3.3,-2.2),(4.0,5.45,3.98,-3.9),(5.2,5.80,4.42,-5.0),(6.5,5.85,4.36,-5.5),
         (7.7,6.1,4.35,-5.8),(9.9,5.8,4.35,-5.6),(11.6,4.4,3.6,-4.4),(12.8,2.2,1.8,-2.2)]
RIDGE = [(0,.5),(1.25,.45),(2.0,.40),(3.2,.34),(3.6,.23),(3.95,.17),(5.2,.15),(6.4,.22),(7.1,.55),(7.9,.8),(12.9,.8)]


def skin(a, z, lift=0):
    """A point of her face, a radians round from the nose and z mm over the chin."""
    front, w, back = keyed(CHEEK,z)
    middle, deep = (front+back)/2, (front-back)/2
    out = (keyed(PROFILE,z)[0]-front)*2.718281828**(-(a/keyed(RIDGE,z)[0])**2)
    return V(((w+lift)*sin(a), -(middle+(deep+lift)*cos(a)+out), z))


def face():
    """Black, with one long white almond a side that rises to its outer corner, and a fine line of wine along the lid."""
    model = Solid()
    model.loft([[skin(a,z) for a in ANGLES] for z,_ in PROFILE],lambda i,j: 'face')
    eyes = Solid()
    lid = [(.19,5.48),(.33,6.10),(.62,6.84),(.96,7.38),(1.34,7.92)]
    under = [(1.22,6.88),(1.0,5.96),(.76,5.38),(.46,5.16)]
    lash = [(.17,5.70),(.31,6.44),(.60,7.18),(.97,7.76),(1.62,8.95)]
    for side in (-1,1):
        # Two rings and a middle, so that it bends with the cheek under it.
        outline = lid+under
        mid = [sum(v)/len(outline) for v in zip(*outline)]
        n, start = len(outline), len(eyes.vertices)
        for share in (1.,.5):
            eyes.vertices += [skin((mid[0]+(a-mid[0])*share)*side,mid[1]+(z-mid[1])*share,.26) for a,z in outline]
        eyes.vertices.append(skin(mid[0]*side,mid[1],.26))
        for i in range(n):
            j = (i+1)%n
            eyes.faces += [(start+i,start+j,start+n+j,start+n+i),(start+n+i,start+n+j,start+2*n)]
            eyes.colors += ['white','white']
        start = len(eyes.vertices)
        eyes.vertices += [skin(a*side,z,.24) for a,z in lid]+[skin(a*side,z,.22) for a,z in lash]
        for i in range(len(lid)-1):
            eyes.faces.append((start+i,start+i+1,start+len(lid)+i+1,start+len(lid)+i))
            eyes.colors.append('lash')
    return model, eyes


SKULL, ROUND = V((0,-.35,7.3)), V((5.3,7.05,6.85))      # the shell of her hair
CROWN = V((0,.74,.67)).normalized()                     # where it is tied: up and back
HAIRLINE = [(0,11.2),(.3,11.0),(.62,10.2),(.95,9.1),(1.2,8.0),(1.42,6.6),(1.65,5.0),(1.95,3.6),(2.3,2.7),(2.75,2.1),(pi,1.8)]


def scalp(a, z, out=1.):
    """A point of the hair's shell, a radians round from the front."""
    up = max(-.98,min(.98,(z-SKULL.z)/ROUND.z))
    flat = sqrt(1-up*up)*out
    return SKULL+V((ROUND.x*flat*sin(a), -ROUND.y*flat*cos(a), ROUND.z*up))


def tie():
    return SKULL+V((CROWN.x*ROUND.x,CROWN.y*ROUND.y,CROWN.z*ROUND.z))*1.03


def hair():
    """Combed up from the whole hairline to the tie, a clasp of dark lacquer and rose gold round its root, and the forelock that sweeps over her brow."""
    model, count, steps = Shape(), 66, 12
    ball = lambda p: V(((p.x-SKULL.x)/ROUND.x,(p.y-SKULL.y)/ROUND.y,(p.z-SKULL.z)/ROUND.z))
    rings = []
    for i in range(steps+1):
        t = i/steps
        ring = []
        for k in range(count):
            a = (tau*k/count+pi)%tau-pi
            root = ball(scalp(a,keyed(HAIRLINE,abs(a))[0]))
            angle, axis = root.angle(CROWN), root.cross(CROWN)
            way = Quaternion(axis.normalized() if axis.length>1e-4 else X,angle*t*.95)@root
            furrow = (.045 if k%6==0 else 0)*sin(pi*min(1,t*1.15+.08))
            swell = .94+.12*sin(pi*min(1,t*1.02)*.5)**.7*(1-.35*t)-furrow
            ring.append(SKULL+V((way.x*ROUND.x,way.y*ROUND.y,way.z*ROUND.z))*swell)
        rings.append(ring)

    model.loft(rings,lambda i,k: 'hairshade' if k%6==0 else 'hair')
    def lights():
        # One broken band of light runs across the comb.
        for k in range(count):
            if k%6 in (2,4):
                first, last = (3,8) if k%12<6 else (4,9)
                last -= k%5//2
                run = [rings[i][k]+(rings[i][k]-SKULL).normalized()*.05 for i in range(first,last+1)]
                shine(model,run,.30 if k%6==2 else .17,'hairlit',(rings[5][(k+1)%count]-rings[5][k-1]).normalized())
    lights()
    root, out = tie(), CROWN
    deep = out.cross(X)
    model.profile(root,X,deep,[(-1.2,3.0,3.0),(.0,2.0,2.0),(.1,2.3,2.3),(.62,2.38,2.38),(.70,2.12,2.12),(2.15,2.05,2.05),(2.22,2.34,2.34),(2.75,2.28,2.28),(2.9,1.8,1.8)],
                  ['hair','golddark','gold','goldlit','plate','plate','gold','goldlit'],n=20)
    # The forelock: three heavy locks from the tie over her right brow, each to its own point ahead of it, and two shorter ones on the left.
    for path,wide,thick,paint in (
            (((-.6,2.4,14.0),(-1.6,-1.8,15.0),(-2.3,-5.4,13.9),(-2.3,-8.0,11.6),(-1.6,-9.3,9.2),(-.7,-9.4,6.9)),1.70,.70,'hair'),
            (((-2.3,2.2,13.4),(-3.7,-2.0,13.9),(-4.4,-5.0,12.4),(-4.3,-7.1,10.3),(-3.5,-8.2,8.5),(-2.9,-8.3,7.5)),1.50,.60,'hairlit'),
            (((-3.6,2.6,12.0),(-5.0,-1.2,12.1),(-5.5,-3.6,10.6),(-5.4,-5.2,8.9),(-4.9,-6.0,7.9)),1.25,.52,'hair'),
            (((-1.2,2.8,14.6),(-1.0,-.6,16.4),(-.9,-4.2,16.0),(-.7,-6.9,14.2),(-.2,-8.4,12.4)),1.05,.60,'hairlit'),
            (((.9,2.4,13.8),(2.2,-2.2,14.6),(2.9,-5.6,13.0),(2.7,-7.7,10.8),(1.7,-8.8,8.7)),1.45,.62,'hair'),
            (((3.0,2.4,12.4),(4.6,-1.8,12.5),(5.2,-4.3,10.8),(4.9,-5.9,9.0)),1.30,.55,'hairlit')):
        pts = smooth(smooth([V(p) for p in path]))
        n = len(pts)
        widths = [wide*keyed([(0,.35),(.2,.9),(.42,1.06),(.62,.90),(.80,.52),(.92,.2),(1,.01)],i/(n-1))[0] for i in range(n)]
        middle = pts[n//2]-SKULL
        across = V((0,middle.z,-middle.y)) if abs(path[2][0])<2.5 else V((.0,.55,-.8))
        side = V((path[2][0],0,0)).normalized()
        leaf(model,pts,widths,(across if abs(path[2][0])>2.5 else side*.9+V((0,.35,.2))),
             lambda i,j,paint=paint: 'hairshade' if j in (3,4) else paint if j in (0,1,2,7) else 'hair',thick)
    # A light along the first lock.
    line = smooth(smooth([V(p) for p in ((-1.5,-2.4,15.9),(-2.2,-5.8,14.5),(-2.4,-8.0,12.1),(-1.9,-9.2,10.1))]))
    model.drawn(0,lambda: leaf(model,line,[.34*sin(pi*(.05+.9*i/(len(line)-1))) for i in range(len(line))],V((.2,.6,-.7)),'hairlit',.4))
    return model


def boot():
    """A slim riding boot: an instep in one line to a narrow toe, a low heel and an arch between them. The origin is her ankle."""
    shoe = Shape()
    # From heel to toe: how far ahead, half the breadth, the height of the instep there, and the underside of the sole.
    form = [(-2.35,1.0,-2.4,-5.4),(-2.1,1.5,-.4,-5.4),(-1.3,1.85,1.4,-5.4),(-.35,1.92,2.0,-5.4),(-.25,1.92,2.0,-4.95),(1.1,1.85,1.0,-4.85),(2.3,1.85,-.4,-5.05),(3.3,1.98,-1.35,-5.4),(4.6,2.08,-2.15,-5.4),
            (5.9,1.92,-2.72,-5.36),(7.0,1.45,-3.18,-5.25),(7.7,.85,-3.6,-5.05),(8.05,.35,-3.95,-4.8)]
    rings = []
    for ahead,half,top,_ in form:
        ring = [V((half*cos(a),-ahead,-4.4+(top+4.4)*max(0,sin(a))**.72)) for a in (pi*i/14 for i in range(15))]
        rings.append(ring+[V((-half*.92,-ahead,-4.5)),V((half*.92,-ahead,-4.5))])
    shoe.loft(rings,lambda i,j: 'boot')
    shoe.profile(V((0,.25,0)),X,Y,[(-1.4,1.85,2.3),(-.2,1.75,2.1),(.7,1.55,1.7),(1.1,1.1,1.1)],['boot','boot','boot'],n=20)
    sole = [[V((x*(half+.22),-ahead*1.012,z)) for x,z in ((-.94,low),(-1,low+.18),(-1,-4.42),(1,-4.42),(1,low+.18),(.94,low))] for ahead,half,_,low in form]
    shoe.loft(sole,lambda i,j: 'bootlit' if j in (1,3) else 'sole')
    def seams():
        # Over the toe, and down the instep.
        for ahead,half,top in ((4.9,2.07,-2.28),):
            shoe.cord([V(((half+.04)*cos(a),-ahead-.55*sin(a)*(1 if ahead>0 else -1),-4.35+(top+4.42)*max(0,sin(a))**.72)) for a in (pi*i/16 for i in range(17))],.13,'bootlit',n=6)
        shoe.cord([V((0,-y,z+.05)) for y,z in ((5.4,-2.5),(4.0,-1.78),(2.7,-.75),(1.5,.6))],.12,'bootlit',n=6)
    shoe.drawn(.3,seams)
    return shoe


# ---- the kodachi ---------------------------------------------------------------------------------------------------
BUTT = -6.6             # its pommel, mm behind the middle of her right fist
SPINE = [(0,1.12),(.38,1.18),(.60,1.42),(.672,2.05),(.725,1.42),(.88,1.62),(1,RISE)]       # the back of the blade from guard to point: one barb breaks its line
EDGE = [(0,-1.22),(.30,-1.24),(.62,-1.08),(.78,-.66),(.90,.18),(.97,1.20),(1,RISE-.05)]


def curve(x):
    """How far the blade has bent up at x: the middle line of its grip and its blade."""
    return .30*max(0,(x-GUARD)/(TIP[0]-GUARD))**2


def kodachi():
    """The Quiet Kodachi. +X from the middle of her right fist to the point, the edge on -Z. The point is TIP."""
    w = Shape()
    n, start, end = 18, BUTT+.55, GUARD-.45
    w.profile(V(),Y,Z,[(start+(end-start)*i/n,.80,1.0) for i in range(n+1)],['grip']*n,n=20)
    turn, steps = 3.1, 110
    def cord():
        for way in (1,-1):
            for half in (0,1):
                path = []
                for i in range(steps+1):
                    x = start+.1+(end-start-.2)*i/steps
                    a = way*tau*x/turn+pi*half
                    path.append(V((x,.82*cos(a),1.02*sin(a))))
                w.cord(path,.15,'gripdark',n=6)
    w.drawn(0,cord)
    w.profile(V(),Y,Z,[(BUTT-.55,.6,.8),(BUTT-.3,1.0,1.22),(BUTT+.65,1.0,1.22),(BUTT+.85,.82,1.02)],['gold','goldlit','golddark'],n=16)
    # The guard: a small oval plate, and a crescent on it whose two horns sweep back over her fist.
    w.profile(V(),Y,Z,[(GUARD-.50,.8,1.0),(GUARD-.46,1.75,1.95),(GUARD-.30,1.95,2.15),(GUARD+.02,1.95,2.15),(GUARD+.14,1.75,1.95),(GUARD+.18,.8,1.0)],['golddark','gold','goldlit','gold','golddark'],n=22)
    for way in (-1,1):
        horn = smooth(smooth([V((GUARD-.12,0,1.3*way)),V((GUARD+.12,0,2.5*way)),V((GUARD-.42,0,3.5*way)),V((GUARD-1.75,0,4.05*way))]))
        leaf(w,horn,[.80*keyed([(0,1.),(.45,.92),(.75,.6),(1,.04)],i/(len(horn)-1))[0] for i in range(len(horn))],X,
             lambda i,j: 'goldlit' if j in (0,1,7) else 'gold',.72)
    for side in (-1,1):
        w.drawn(.4,lambda: w.profile(V((GUARD-.16,side*1.62,0)),X,Z,[(-.5*side,.62,.62),(.38*side,.58,.58),(.5*side,.3,.3)][::side],['glow','hot'][::side],n=12))
    w.profile(V(),Y,Z,[(GUARD+.1,.62,1.16),(GUARD+1.75,.58,1.14)],['gold'],bevel=.55)
    rings, count = [], 44
    long = TIP[0]-GUARD
    for i in range(count+1):
        t = .055+.945*i/count
        x = GUARD+long*t
        low, high = keyed(EDGE,t)[0], keyed(SPINE,t)[0]
        size = max(.05,high-low)
        thick = min(1,size/1.5)
        rings.append([V((x,s*y*thick,low+size*h)) for s,y,h in ((-1,.05,0),(-1,.17,.09),(-1,.30,.29),(-1,.37,.63),(-1,.30,.90),(-1,.08,1),(1,.08,1),(1,.30,.90),(1,.37,.63),(1,.30,.29),(1,.17,.09),(1,.05,0))])
    tones = ('hot','glow','steel','steeldark','steellit','steellit','steellit','steeldark','steel','glow','hot','hot')
    w.loft(rings,lambda i,j: tones[j])
    return w


def scabbard():
    """Black lacquer with a wine flank, a rose-gold mouth and cap, and a pale cord wound under the mouth. In the sword's own axes, so the blade lies in it."""
    w = Shape()
    start, end, n = GUARD+.3, CAP-1.9, 26
    middle = lambda x: .12+.62*max(0,(x-GUARD)/(TIP[0]-GUARD))**2
    size = lambda x: 1.-.10*max(0,(x-start)/(end-start))
    tube = lambda x,more=1.: [V((x,.98*more*size(x)*cos(a),middle(x)+1.72*more*size(x)*sin(a))) for a in (tau*k/18 for k in range(18))]
    w.loft([tube(start+(end-start)*i/n) for i in range(n+1)],lambda i,j: 'lacquerlit' if j in (2,3,5,6) else 'lacquer')
    # The mouth, the knob its cord runs through, and the cap.
    w.loft([tube(x,more) for x,more in ((start-.12,.9),(start-.08,1.12),(start+.9,1.12),(start+.95,1.0))],['gold','goldlit','golddark'])
    w.loft([tube(x,more) for x,more in ((end-1.6,1.0),(end-1.55,1.13),(end+.6,1.10),(end+1.35,.84),(CAP,.30))],['golddark','goldlit','gold','gold'])
    for side in (-1,1):
        w.profile(V((HOLD+3.1,side*1.0,middle(HOLD+3.1))),X,Z,[(-.45*side,.95,.55),(.45*side,.85,.45)][::side],['gold'],n=12)
    def cord():
        for k in range(5):
            x = HOLD+4.2+k*.62
            w.cord([p+V((.18*sin(tau*i/18),0,0)) for i,p in enumerate(tube(x,1.08))],.30,'cord' if k!=2 else 'silver',n=6,loop=True)
        # Two short lines of light on the lacquer.
        for side in (-1,1):
            shine(w,[V((x,side*.99*size(x),middle(x)+.35)) for x in (18.5,22,26)],.16,'winelit',Z)
    w.drawn(.25,cord)
    return w


# ---- the shoulder plate --------------------------------------------------------------------------------------------
def petals(x, z, r, turn=90):
    """The five petals of a small blossom, each a pointed drop."""
    out = []
    for k in range(5):
        a = radians(turn+72*k)
        at = lambda far,aside: (x+far*cos(a)-aside*sin(a),z+far*sin(a)+aside*cos(a))
        out.append([at(r*.16,0),at(r*.55,-r*.34),at(r*.92,-r*.24),at(r*.84,0),at(r*.92,r*.24),at(r*.55,r*.34)])
    return out


def sode():
    """One plate for her sword arm: a silver cap with a blossom cut into it over three lames of indigo lacquer, laced with silver, each with a rose-gold lip.
    x across, -y outward, z down from its upper edge. Bent round the arm, and the cap comes in over the shoulder."""
    flat = Shape()
    # The lames first: the upper ones lie on the lower.
    for k in (2,1,0):
        half, top, low, lift = 3.75-.16*k, -2.9-2.5*k, -6.2-2.55*k, .62-.36*k
        hem = lambda x,low=low,half=half: low-.55*(1-(x/half)**2)
        shape = [(half,top),(-half,top)]+[(x,hem(x)) for x in np.linspace(-half-.12,half+.12,9)]
        panel(flat,shape,'gold',[('plate',[(half-.0,top-.02),(-half+.0,top-.02)]+[(x,hem(x)+.52) for x in np.linspace(-half,half,9)])],cell=.9,lift=(lift-.45,lift),
              back=dict(gold='golddark',plate='coatdark'))
        def laces(k=k,half=half,top=top,hem=hem,lift=lift):
            for c in range(5):
                x = -half+half*2*(c+.5)/5
                for d in (-.20,.20):
                    stroke(flat,[(x+d,top-.3),(x+d,(top+hem(x))/2),(x+d,hem(x)+.72)],.155,'silver' if d<0 else 'silvershade',lift=lift-.01,thick=.10)
                stroke(flat,[(x-.42,hem(x)+.98),(x+.42,hem(x)+.98)],.13,'silver',lift=lift+.08,thick=.08)
            if k==1:
                stroke(flat,[(x,hem(x)+.62) for x in np.linspace(-half+.1,half-.1,12)],.17,'glow',lift=lift+.05,thick=.12)
        flat.drawn(0,laces)
    cap = [(-3.75,-3.35),(-1.9,-4.15),(0,-4.5),(1.9,-4.15),(3.75,-3.35),(3.7,-1.7),(2.7,-.1),(1.4,.75),(0,1.0),(-1.4,.75),(-2.7,-.1),(-3.7,-1.7)]
    inner = [(-3.2,-3.1),(-1.7,-3.72),(0,-4.02),(1.7,-3.72),(3.2,-3.1),(3.15,-1.75),(2.3,-.45),(1.2,.25),(0,.45),(-1.2,.25),(-2.3,-.45),(-3.15,-1.75)]
    panel(flat,smoothed(cap+cap[:1],2)[:-1],'gold',[('silver',smoothed(inner+inner[:1],2)[:-1]),('silverlit',[(-2.9,-1.9),(-2.1,-.75),(-1.1,-.2),(0,0),(1.1,-.2),(.9,-.75),(0,-.62),(-1.2,-.95),(-2.0,-1.6)])],
          cell=.8,lift=(.35,.98),back=dict(gold='golddark',silver='silverdark',silverlit='silverdark'))
    def blossom():
        for petal in petals(0,-2.05,1.42):
            panel(flat,petal,'silverdark',cell=.6,lift=(.95,1.04))
        rivet(flat,0,-2.05,1.0,.26,'glow')
        for x in (-2.75,2.75):
            rivet(flat,x,-2.75,.96,.22,'golddark')
    flat.drawn(0,blossom)
    for i,p in enumerate(flat.vertices):
        over = max(0,(p.z+2.4)/2.6)
        r = 4.5-p.y*.0
        flat.vertices[i] = V((r*sin(p.x/r),p.y+(r-r*cos(p.x/r))*.85+over**2*1.35-.05*max(0,-7.-p.z),p.z-over**2*.25))
    return flat


# ---- the coat, flat ------------------------------------------------------------------------------------------------
LONG = 38.              # from the sash to the end of the cloth the coat is cut from, mm
PANELS = dict(front=(13,56,8.4), side=(54,114,10.4), back=(112,181,12.6))       # of one side: from and to, degrees round from ahead, and how broad it is cut
# Its hem on either side: how long it is at each place round her. A point ahead of either thigh, high over the hips for the saddle, and two long tails behind.
# Her left side comes over the forward leg and is the longer one.
HEMS = dict(Right=[(13,17.5),(22,23.5),(30,21.5),(48,16.4),(74,14.2),(100,15.0),(124,20.5),(146,29.0),(156,31.5),(168,28.0),(181,19.5)],
            Left=[(13,20.0),(24,28.5),(33,25.0),(52,18.2),(78,14.8),(102,15.6),(126,21.5),(149,32.0),(160,35.5),(171,31.0),(181,19.5)])
BORDER = 1.25


def seam_ink(flat, x0, x1, first, last):
    """No ink on the edges at which a panel only meets the next."""
    ink = flat.ink
    for i,p in enumerate(flat.vertices):
        if p.x<x0+.3 and not first or p.x>x1-.3 and not last:
            ink[i] = 0
    return ink


def coat_cloth(side, name):
    """One hanging panel of the riding coat: indigo, with a wine facing along its free edges and its hem, a rose-gold cord on the facing's edge, soft folds, and
    the wine lining behind."""
    a, b, wide = PANELS[name]
    first, last = name=='front', name=='back'
    hem = lambda x: -keyed([(d,h) for d,h in HEMS[side]],a+(b-a)*x/wide)[0]
    flat = Shape()
    xs = np.linspace(0,wide,15)
    fine = sorted({*xs.tolist(),*[(d-a)/(b-a)*wide for d,_ in HEMS[side] if a<d<b]})
    outline = [(wide,0),(0,0)]+[(x,hem(x)) for x in fine]
    # The facing is as broad as BORDER across the hem, however steeply it falls.
    def lifted(x, more):
        slope = (hem(min(wide,x+.4))-hem(max(0,x-.4)))/(min(wide,x+.4)-max(0,x-.4))
        return hem(x)+more*sqrt(1+min(9,slope*slope))
    lo, hi = (BORDER if first else 0), (wide-BORDER if last else wide)
    inside = [x for x in fine if lo+.05<x<hi-.05]
    top = -.6
    inner = [(hi,top),(lo,top),(lo,lifted(lo,BORDER))]+[(x,lifted(x,BORDER)) for x in inside]+[(hi,lifted(hi,BORDER))]
    folds = []
    for k,(at,t0,t1,w) in enumerate(dict(front=((.36,.35,.96,.34),(.72,.12,.80,.28)),side=((.2,.25,.9,.30),(.62,.05,.82,.34)),back=((.22,.2,.92,.34),(.52,.38,.97,.42),(.82,.1,.86,.30)))[name]):
        x = wide*at
        low = lifted(x,BORDER+.35)
        z0, z1 = low*t0, low*t1
        folds.append(('coatdark',[(x,z0),(x+w*.8,(z0+z1)*.5),(x+w*.55,z1),(x-w*.5,z1+.3),(x-w*.25,(z0+z1)*.5)]))
    panel(flat,outline,'wine',[('coat',inner),*folds],cell=1.35,lift=(-.12,.28),back=dict(wine='winedark',coat='lining',coatdark='winedark'))
    def cord():
        line = [(x,lifted(x,BORDER)) for x in [lo,*inside,hi]]
        if first:
            line = [(lo,z) for z in np.linspace(-1.2,lifted(lo,BORDER)+.2,8)]+line
        if last:
            line += [(hi,z) for z in np.linspace(lifted(hi,BORDER)+.2,-1.2,8)]
        stroke(flat,line,.19,'gold',lift=.27,thick=.16)
    flat.drawn(0,cord)
    out = Flat(flat,wide,LONG)
    out.ink = seam_ink(flat,0,wide,first,last)
    return out


APRON = (8.6,22.)
def apron_cloth():
    """Her under-coat, seen where the riding coat is open: wine, cut to one slanting point."""
    flat = Shape()
    w = APRON[0]
    shape = [(w,0),(0,0),(0,-11.5),(2.3,-14.5),(5.4,-19.5),(6.6,-16.2),(w,-10.5)]
    panel(flat,shape,'winedark',[('wine',[(w-.9,-.3),(.9,-.3),(.9,-10.9),(2.8,-13.4),(5.2,-17.0),(5.9,-15.2),(w-.9,-10.0)])],cell=1.3,lift=(0,.35),back=dict(wine='lining',winedark='lining'))
    flat.drawn(0,lambda: stroke(flat,[(.9,-4),(.9,-10.9),(2.8,-13.4),(5.2,-17.0),(5.9,-15.2),(w-.9,-10.0),(w-.9,-4)],.15,'gold',lift=.34,thick=.14))
    return Flat(flat,*APRON)


def tail_cloth(wide, long, forked, stripe):
    """An end of the scarf or of the sash: narrow where it leaves the knot, forked at its end, with a stripe of indigo in the weave and two rose-gold bars."""
    flat = Shape()
    m, l = wide/2, long
    half = lambda t: m*keyed([(0,.50),(.10,.62),(.35,.90),(.6,1.0),(1,.98)],t)[0]
    ts = np.linspace(0,.86,15)
    right = [(m+half(t),-l*t) for t in ts]
    left = [(m-half(t),-l*t) for t in ts][::-1]
    end = [(m+half(1)*.72,-l*(1.0 if forked else .93)),(m+half(1)*.12,-l*(.865 if forked else .985)),(m-half(1)*.55,-l*(.955 if forked else .90))]
    ground = right+end+left
    shapes = [('winelit',[(m+half(t)*.98,-l*t) for t in ts[1:14]]+[(m+half(t)*(.98-.42*sin(pi*(k/12))),-l*t) for k,t in enumerate(ts[1:14])][::-1][1:-1])]
    if stripe:
        shapes.append(('coatlit',[(m-half(t)*.10,-l*t) for t in ts[2:12]]+[(m-half(t)*(.10+.42*sin(pi*(k/9))),-l*t) for k,t in enumerate(ts[2:12])][::-1][1:-1]))
    panel(flat,ground,'wine',shapes,cell=wide/4.2,lift=(-.16,.16),back=dict(wine='winedark',winelit='wine',coatlit='coat'))
    def bars():
        for t in (.79,.83):
            for lift in (.15,):
                stroke(flat,[(m-half(t)*.97,-l*t),(m,-l*(t+.004)),(m+half(t)*.97,-l*t)],.17,'gold',lift=lift,thick=.12)
        stroke(flat,[(m-half(t)*.80,-l*t) for t in ts[1:13]],.10,'gold',lift=.15,thick=.12)
    flat.drawn(0,bars)
    return Flat(flat,wide,long)


HEIGHTS = [47.8,52.6,58.9,64.8,68.1,70.3,72.]       # of the sections of her trunk, standing
BREADTHS = [6.3,4.9,5.2,6.3,6.4,4.9,3.0]            # and how far each reaches to either side


def on_trunk(flat):
    """A flat drawing in standing millimetres, x to its right and z up, as it lies on 200 degrees of her trunk."""
    p = np.array([tuple(v) for v in flat.vertices])
    out = Flat(flat,1,1)
    out.v = 1-np.interp(p[:,2],HEIGHTS,range(7))/6
    out.u = .5+np.degrees(np.arcsin(np.clip(p[:,0]/np.interp(p[:,2],HEIGHTS,BREADTHS),-.97,.97)))/200
    return out


def band(path, widths):
    """The outline of a strip along a flat path."""
    left, right = [], []
    for i,p in enumerate(path):
        (x0,z0), (x1,z1) = path[max(0,i-1)], path[min(len(path)-1,i+1)]
        size = hypot(x1-x0,z1-z0) or 1
        w = widths[i]
        left.append((p[0]-(z1-z0)/size*w,p[1]+(x1-x0)/size*w))
        right.append((p[0]+(z1-z0)/size*w,p[1]-(x1-x0)/size*w))
    return left+right[::-1]


def breast():
    """The front of the coat: her left side comes over the right one and closes at the right hip. Wine lapels edged with rose gold, silver frogging, dark silk
    at the throat, and one small light where the lapels meet."""
    flat = Shape()
    panel(flat,[(2.7,71.4),(-2.7,71.4),(-2.2,68.4),(-.9,65.2),(.3,63.4),(1.3,65.6),(2.3,68.6)],'under',cell=1.2,lift=(-.3,.12))
    for path,w,lift in (([(-3.0,71.4),(-2.6,68.8),(-1.5,65.9),(-.2,63.2),(.6,61.6)],[.9,1.15,1.25,1.15,1.0],.30),
                        ([(3.0,71.4),(2.5,68.8),(1.35,65.7),(-.4,62.2),(-2.2,58.8),(-3.6,55.8),(-4.2,53.4)],[.9,1.2,1.4,1.4,1.25,1.05,.95],.62)):
        fine = smoothed(path,3)
        ws = [w[min(len(w)-1,int(i/(len(fine)-1)*(len(w)-1)+.5))] for i in range(len(fine))]
        for _ in range(3):
            ws = [ws[0]]+[(a+b*2+c)/4 for a,b,c in zip(ws,ws[1:],ws[2:])]+[ws[-1]]
        panel(flat,band(fine,ws),'wine',cell=1.0,lift=(-.2,lift))
        line = band(fine,[v-.05 for v in ws])
        n = len(fine)
        flat.drawn(0,lambda: (stroke(flat,line[:n],.16,'gold',lift=lift-.01,thick=.16),stroke(flat,line[n:],.13,'golddark',lift=lift-.01,thick=.12)))
    def cords():
        # Silver frogging: a loop of cord from the lapel to a bead, three times.
        for x,z,long in ((-1.15,60.75,2.9),(-2.45,58.3,2.3),(-3.45,56.1,1.5)):
            for d in (-.26,.26):
                stroke(flat,smoothed([(x-.7,z+d-.35),(x-.7-long*.5,z+d-.62),(x-.7-long,z+d*.3-.7)],3),.12,'silver',lift=.26,thick=.2)
            rivet(flat,x-.7-long,z-.7,.30,.34,'goldlit')
            rivet(flat,x-.75,z-.36,.55,.30,'silver')
        # The seams of the coat, over the bust to the waist.
        for s in (-1,1):
            stroke(flat,smoothed([(s*5.6,66.0),(s*4.5,63.6),(s*3.6,60.6),(s*3.3,57.0),(s*3.6,53.5)],3),[.04]+[.13]*15+[.04],'coatdark',lift=.02,thick=.10)
    flat.drawn(0,cords)
    flat.drawn(0,lambda: [rivet(flat,-.15,62.4,.66,r,p) for r,p in ((.62,'gold'),)]+[rivet(flat,-.15,62.4,.80,.36,'glow')])
    return on_trunk(flat)


def behind():
    """The back of the coat: a seam down the middle, two that shape it, and the blossom of the Quiet Hand in silver between her shoulders."""
    flat = Shape()
    def seams():
        stroke(flat,[(0,z) for z in np.linspace(70,52,12)],.12,'coatdark',lift=.02,thick=.10)
        for s in (-1,1):
            stroke(flat,smoothed([(s*5.4,66.2),(s*4.0,64.0),(s*2.9,60.6),(s*2.4,57.0),(s*2.6,53.0)],3),[.04]+[.13]*15+[.04],'coatdark',lift=.02,thick=.10)
        for petal in petals(0,64.6,2.1):
            panel(flat,petal,'silver',cell=.8,lift=(.0,.22))
        rivet(flat,0,64.6,.12,.34,'glow')
        ring = [(2.65*cos(tau*i/32),64.6+2.65*sin(tau*i/32)) for i in range(33)]
        stroke(flat,ring,.13,'silvershade',lift=.02,thick=.14)
    flat.drawn(0,seams)
    return on_trunk(flat)


# ---- the costume ---------------------------------------------------------------------------------------------------
CORDS, LINKS = 3, 8             # of one panel of the coat
REST = .20                      # how far the coat stands out at rest, radians
TIED, TIE = (1.30,1.11,.88,.64,.40), (1.,1.,1.,.75,.3)     # the sections of her trunk that the first rows of the coat lie on, under the sash, and how firmly
SLIM = .86                      # her hands against Raikon's
SCARF = dict(long=(5.4,37.), short=(4.7,27.))       # the tails of the scarf: how broad and how long
ENDS = dict(near=(3.0,17.), far=(2.7,13.))          # and the ends of the sash


class SayoCostume(RaikonCostume):
    legs = 1.28         # long thighs, as Kage's are drawn (render.py)

    def __init__(self, rig, body, emission, who):
        self.outer, self.hand_axes, self.slim, self.back_of, self.waits = {}, {}, None, None, False
        ArmorCostume.__init__(self,rig,body,emission,who)
        for name,index in self.paint.items():
            ramp = next((n for n in self.materials[index].node_tree.nodes if n.type=='VALTORGB'),None)
            if not ramp:
                continue
            ends = ramp.color_ramp.elements
            if name in UNLIT:
                ends[0].color = (1,1,1,1)
            elif name.startswith(('hair','silver')):
                ends[0].color, ends[1].position = (.55,.57,.68,1), .3
            elif name.startswith(('wine','gold')):
                ends[0].color, ends[1].position = (.56,.54,.60,1), .3
            else:
                ends[1].position = .28
        # A dull line of light along brow, nose, lips, chin and jaw, so that her profile reads on a dark sky. It fades out behind the ear and under the hair.
        mask = self.parts['Mask']
        hull = mask.modifiers['Ink contour']
        self.materials[self.paint['rose']].use_backface_culling = True
        hull.material_offset, hull.thickness = 1, -.34*self.ink        # 'rose' has the slot after 'face'
        at = [v.co-self.skull for v in mask.data.vertices]
        self.share(mask,np.array([round(min(1,max(0,(1.2-p.y-1.6*max(0,p.z-2.7)*.45)/2.2))*min(1,max(0,(9.6-p.z)/.9)),1) for p in at]))
        for name in ('Mask','Hair'):
            mesh = self.parts[name].data
            mesh.polygons.foreach_set('use_smooth',[True]*len(mesh.polygons))
        self.parts['Hair'].data.set_sharp_from_angle(angle=radians(48))
        self.flats = dict(apron=apron_cloth(),breast=breast(),behind=behind())
        self.flats.update({('coat',side,name):coat_cloth(side,name) for side in SIDES for name in PANELS})
        self.flats.update({('scarf',name):tail_cloth(*size,True,True) for name,size in SCARF.items()})
        self.flats.update({('sash',name):tail_cloth(*size,name=='near',False) for name,size in ENDS.items()})
        self.solid = dict(sode=sode())
        self.weights = {}
        self.sheets = {}        # the coat of this drawing, by side and panel
        # Blender keeps what it worked out for one picture for the next, where only the cloth has moved: a third less time for each.
        bpy.context.scene.render.use_persistent_data = True
        self.steel = None       # where the kodachi in her hand is, for the cloth to stay behind it
        for name,solid in (('Hair',hair()),('Held weapon',None),('Held off weapon',None)):
            if solid:
                self.share(self.parts[name],solid.ink)

    # ---- meshes ----
    def mesh(self, name, parent, vertices, faces, colors, line):
        """As in costume.py, but a part has a slot only for each paint it uses, and its ink last: with all of hers in every part a picture takes twice as long.
        Its ink line is worked out for the picture alone, but for the boots, which measure() weighs with theirs."""
        if name in self.parts:
            return self.parts[name]
        colors = [self.dye.get(c,c) for c in colors]
        used = list(dict.fromkeys(colors))+(['rose'] if name=='Mask' else [])
        slot = {paint:i for i,paint in enumerate(used)}
        data = bpy.data.meshes.new(name)
        data.from_pydata(vertices,[],faces)
        for paint in used:
            data.materials.append(self.materials[self.paint[paint]])
        data.materials.append(self.materials[-1])
        data.polygons.foreach_set('material_index',[slot[c] for c in colors])
        if line:
            grid = bmesh.new()
            grid.from_mesh(data)
            bmesh.ops.recalc_face_normals(grid,faces=grid.faces)
            grid.to_mesh(data)
            grid.free()
        ob = bpy.data.objects.new(name,data)
        bpy.context.scene.collection.objects.link(ob)
        ob.parent, ob.parent_type, ob.parent_bone = self.rig, 'BONE', 'mixamorig:'+parent
        ob.location.y = -self.bone(parent).bone.length
        ob.scale = (.1,.1,.1)
        if line:
            hull = ob.modifiers.new('Ink contour','SOLIDIFY')
            hull.use_flip_normals, hull.use_rim, hull.material_offset, hull.thickness = True, False, 100, -line*self.ink
            hull.show_viewport = name.endswith('boot')
        self.parts[name] = ob
        return ob

    def contour(self, name, away):
        new = name+' contour' not in self.outer
        super().contour(name,away)
        if new:
            self.outer[name+' contour'].hide_viewport = True        # drawn, but not worked out again every time the pose moves

    def measure(self):
        """As in wardrobe.py: the boots, with their ink, on the deck. Their shells never change, so they are read once."""
        if not hasattr(self,'soles'):
            graph = bpy.context.evaluated_depsgraph_get()
            self.soles = {}
            for side in SIDES:
                data = self.parts[side+' boot'].evaluated_get(graph).data
                points = np.empty(len(data.vertices)*3,np.float32)
                data.vertices.foreach_get('co',points)
                self.soles[side] = points.reshape(-1,3)
        sole = min(float((points@np.array(m[2][:3])).min()+m[2][3]) for points,m in ((self.soles[side],self.parts[side+' boot'].matrix_world) for side in SIDES))
        pads = {**PADS,**self.who.get('pads',{})}
        if getattr(self,'falls',False):
            pads.update(self.who.get('lying',{}))
        body = min(sole,*((self.position(name).z-size)*.001 for name,size in pads.items()))
        return sole, body, [self.position(s+'Leg').lerp(self.position(s+'Foot'),.55) for s in SIDES]

    def placed(self, name, parent, model, origin, turn, line=INNER):
        """A rigid model: built once, and moved as a whole."""
        solid = self.solid[model]
        new = name not in self.parts
        flip = turn.determinant()<0         # its axes are a mirror's: the model is mirrored once instead, and turned
        if flip:
            turn = turn@Matrix.Diagonal((-1,1,1))
        ob = self.mesh(name,parent,[V((-p.x,p.y,p.z)) if flip else p for p in solid.vertices] if new else (),solid.faces if new else (),solid.colors if new else (),line)
        if new:
            ob.data.polygons.foreach_set('use_smooth',[True]*len(ob.data.polygons))
            ob.data.update()
            ob.data.set_sharp_from_angle(angle=radians(38))
            self.share(ob,getattr(solid,'ink',None))
        ob.matrix_world = Matrix.LocRotScale(origin/1000,turn.to_quaternion(),V((.001,.001,.001)))
        self.contour(name,turn.transposed()@X)
        return ob

    def around(self, ks, degs, lift=0.):
        """Many points of her trunk at once: at() for a row of sections and a row of angles, as an array of sections by angles."""
        stack, rows = self.stack, []
        a = np.radians(np.asarray(degs,float))
        s, c = np.sin(a), np.cos(a)
        for k in ks:
            i = max(0,min(len(stack)-2,int(k)))
            f = k-i
            (p,q,w,fr,bk),(p2,q2,w2,fr2,bk2) = stack[i], stack[i+1]
            w, fr, bk = w+(w2-w)*f, fr+(fr2-fr)*f, bk+(bk2-bk)*f
            turn = np.array(q.slerp(q2,f*f*(3-2*f)).to_matrix())
            rows.append(np.array(tuple(p.lerp(p2,f)))+np.outer((w+lift)*s,turn[:,0])-np.outer((np.where(c>0,fr,bk)+lift)*c,turn[:,1]))
        return np.array(rows)

    def articulated(self, name, parent, solid, line=INNER):
        points = points_of(solid.vertices)
        if self.slim is not None and name.endswith((' grip',' fist',' palm',' loose')):
            # A slighter hand, about the place where it holds what it holds.
            points = self.slim+(points-self.slim)*SLIM
        elif name.startswith(('Cowl','Sidelock')):
            points = self.on_deck(points)
        return self.lay(name,parent,points,solid,line)

    # ---- wind ----
    def blow(self, frame):
        """How hard it blows at a source frame."""
        value = lambda w: WIND[w] if isinstance(w,str) else w
        wind = self.clip.get('wind','calm')
        if not isinstance(wind,list):
            return value(wind)
        keys = sorted(dict(zip(self.clip['frames'],(value(w) for w in wind))).items())
        return keyed(keys,frame)[0] if len(keys)>1 else keys[0][1]

    def astern(self, back, up):
        """The level way hair and scarf stream: her own back, and more and more the way the wind goes. On her back they lie out past her head, never under her."""
        s = min(1,abs(self.strength))
        down = max(0,-back.z)
        flat = V((back.x,back.y,0))*(1-.8*down)+V((up.x,up.y,0))*(2.2*down)
        flat = flat.normalized() if flat.length>.2 else V()
        way = flat*(1-.65*s)+Y*((.22+.8*s)*(1 if self.strength>=0 else -1))
        return way.normalized() if way.length>.05 else Y

    # ---- a drawing ----
    def step(self, frame, travel, cuffs, draw):
        main, off = self.held
        if not (self.clip.get('off_carry') or self.clip.get('off_blade')):
            off.at = 'back'         # the scabbard stays at her hip unless the clip says otherwise
        if main.at=='back' and off.at=='none':
            main.at = 'none'
        for held in self.held:
            held.show()
        hip = self.position('Hips')
        speed, spin = self.advance(hip+travel,self.frame('Hips')@X)
        self.now = frame
        self.strength = s = self.blow(frame)
        # How far cloth leans back for each mm it falls, and how much it flutters. In a calm nothing of hers does.
        self.lean = (.07+2.4*abs(s)**1.25)*(1 if s>=0 else -1)
        self.flutter = .015+.42*abs(s)
        self.stack = self.sections()
        self.legs_now = {side:[self.position(side+n) for n in ('UpLeg','Leg','Foot')] for side in SIDES}
        self.coat(frame,travel,speed,spin,draw)
        self.arms_now = self.reach_arms(frame) if draw else {side:(self.position(side+'Arm'),self.position(side+'ForeArm'),self.grip(side),None) for side in SIDES}
        self.sash(frame,travel,speed,spin,draw)
        self.scarf(frame,travel,speed,spin,draw)
        self.ponytail(frame,travel,speed,spin,draw)
        self.sidelocks(travel,speed,draw)
        if not draw:
            return
        self.trunk()
        self.obi()
        for side in SIDES:
            self.leg(side)
            self.arm(side)
        self.plate()
        # What is mounted once turns with its bone, and her bound hair slides up her head when she lies on it.
        hair_, slip, middle = self.parts['Hair'], self.slip(), self.skull+SKULL
        if not hasattr(self,'combed'):
            self.combed = hair_.rotation_quaternion.copy(), hair_.location.copy()
        hair_.rotation_quaternion = self.combed[0]@slip
        hair_.location = self.combed[1]+self.combed[0]@(middle-slip@middle)*.1
        for name in ('Mask','Hair','Right boot','Left boot'):
            bone = name.replace(' boot','Foot') if 'boot' in name else 'Head'
            away = self.frame(bone).inverted()@X
            self.contour(name,slip.inverted()@away if name=='Hair' else away)
        for key,ob in self.outer.items():
            ob.hide_render = self.parts[key[:-8]].hide_render
        self.weapons(frame)
        q = self.frame('Head')
        self.eyes.hide_render = frame>=self.clip.get('dies',1e9)
        self.eye_facing = (q@Y).x>-.3
        near = -1 if (q@X).x>=0 else 1
        self.eye = (self.position('Head')+q@(self.skull+skin(.72*near,6.4)))*.001

    def weapons(self, frame):
        """The ink of both weapons, and the point of the kodachi when it is rolled in her hand."""
        main, off = self.held
        for held,name in ((main,'Held weapon'),(off,'Held off weapon')):
            ob = self.parts[name]
            hull = ob.modifiers['Ink contour']
            if not hull.vertex_group:
                self.share(ob,held.solid.ink)
            if abs(hull.thickness+.40*self.ink)>1e-6:
                hull.thickness = -.40*self.ink
            roll = 0
            if held.world is not None:
                turn = held.world.to_quaternion().to_matrix()
            else:
                roll = radians(self.at_frame('roll',0,frame))
                turn = self.aimed(held)
            if held is main:
                ob.rotation_mode, ob.rotation_euler = 'XYZ', (roll,0,0)
                held.tip.location = (TIP[0]/10,-TIP[1]*sin(roll)/10,TIP[1]*cos(roll)/10)
            self.contour(name,Matrix.Rotation(-roll,3,'X')@(turn.transposed()@X))
            ob.hide_render = held.at=='none'
            self.outer[name+' contour'].hide_render = held.at=='none'

    @staticmethod
    def aimed(held, roll=0.):
        """The axes of a weapon in the hand: its columns are the haft, the side and the way up of its model."""
        flat = radial(-radians(held.yaw))
        on = flat*cos(radians(held.aim))+Z*sin(radians(held.aim))
        up = (Z*cos(radians(held.aim))-flat*sin(radians(held.aim))).normalized()
        side = up.cross(on)
        up, side = up*cos(roll)-side*sin(roll), side*cos(roll)+up*sin(roll)
        return Matrix((on,side,up)).transposed()

    # ---- trunk ----
    WAIST = 1.30                    # the section of her trunk the coat hangs from, under the sash

    def sections(self):
        hips, low, mid, high = (self.frame(n) for n in ('Hips','Spine','Spine1','Spine2'))
        a, b, c, d, neck = (self.position(n) for n in ('Hips','Spine','Spine1','Spine2','Neck'))
        # Centre, frame, half width, front, back: slim, with a tied waist.
        return [(a+hips@V((0,0,-1.5)),hips,6.3,5.0,5.5), (a.lerp(b,.75),low,4.9,4.1,4.3), (c,mid,5.2,4.8,4.6),
                (d,high,6.3,5.8,5.1), (d.lerp(neck,.5),high,6.4,5.2,5.2), (d.lerp(neck,.84),high,4.9,3.8,4.5),
                (neck+high@V((0,0,.6)),high,3.0,2.7,2.9)]

    def trunk(self):
        n = 32
        body = Solid()
        rows = [k*.4 for k in range(16)]
        body.loft([[self.at(k,360*j/n) for j in range(n)] for k in rows],lambda i,j: 'coat')
        self.articulated('Coat','Spine1',body)
        fine = [6-6*j/30 for j in range(31)]
        for name,middle in (('breast',0),('behind',180)):
            grid = np.moveaxis(self.around(fine,[middle-100+200*i/28 for i in range(29)]),0,1)
            self.lay('Coat '+name,'Spine1',self.flats[name].on(Drape(grid,1,1)),self.flats[name])
        neck = self.position('Neck')
        q, chest = self.frame('Head'), self.frame('Spine2')
        head = self.position('Head')
        top, nape = head+q@(self.skull+V((0,-.1,2.4))), head+q@(self.skull+V((0,.5,4.6)))
        throat = Solid()
        throat.cord(smooth([neck-chest@Z*1.5,neck.lerp(top,.35)+chest@Y*.15,neck.lerp(top,.7),top,nape]),[2.6,2.4,2.2,2.1,2.05,2.05,2.15,2.45,2.6],'face',n=16)
        self.articulated('Throat','Neck',throat)
        self.cowl()

    def obi(self):
        """The wine sash: a stiff band with two rose-gold cords, a flat knot over her right hip and the light in it."""
        belt, n = Solid(), 36
        rows = [(.72,.35),(.76,1.05),(.90,1.18),(.93,1.42),(1.03,1.42),(1.06,1.20),(1.30,1.26),(1.54,1.20),(1.57,1.42),(1.67,1.42),(1.70,1.16),(1.86,1.0),(1.90,.35)]
        belt.loft([[self.at(k,360*j/n,lift) for j in range(n)] for k,lift in rows],
                  lambda i,j: ('winedark','wine','gold','goldlit','golddark','winelit','wine','gold','goldlit','golddark','wine','winedark')[i])
        self.articulated('Obi','Hips',belt)
        here, out, up, on = self.knot()
        tie = Solid()
        for way,size,lean in ((-1,1.,.25),(1,.82,-.1)):
            loop = [here+on*way*(1.75+1.45*cos(t))*size+up*((.25+lean)*way*0+(.95*sin(t)-.35*cos(t)-.2)*size)+out*(.35+.35*sin(t*.5)) for t in (tau*i/28 for i in range(28))]
            tie.cord(loop,[.52+.16*sin(tau*i/56) for i in range(28)],lambda i,j: 'winelit' if j in (1,2) else 'winedark' if j in (5,6) else 'wine',n=8,loop=True)
        tie.profile(here+out*.35,on,up,[(-.7,.95,1.35),(.65,1.05,1.45),(1.1,.7,1.0)] if on.cross(up).dot(out)>0 else [(.7,.95,1.35),(-.65,1.05,1.45),(-1.1,.7,1.0)],['wine','winelit'],n=14)
        bead = here+out*1.45
        tie.profile(bead,on,up,[(-.3,.72,.72),(.1,.72,.72),(.4,.4,.4)] if on.cross(up).dot(out)>0 else [(.3,.72,.72),(-.1,.72,.72),(-.4,.4,.4)],['gold','glow'],n=12)
        self.articulated('Knot','Hips',tie)

    def knot(self):
        """Where the sash is tied: place, outward, up and across."""
        deg = -34
        here = self.at(self.WAIST,deg,1.5)
        out = (self.at(self.WAIST,deg,4)-self.at(self.WAIST,deg,1)).normalized()
        up = (self.at(self.WAIST+.3,deg)-self.at(self.WAIST-.3,deg)).normalized()
        return here, out, up, up.cross(out)

    # ---- the coat ----
    def coat(self, frame, travel, speed, spin, draw):
        """Three hanging panels on each side, as Raikon's skirt has them: each is lifted by the thigh under it, and the others stay where they hang."""
        lying = self.fall()[1]
        names, signs = list(PANELS), {'Right':-1,'Left':1}
        cords = []          # side, panel, its number, and the angles and roots of its three cords
        for side,sign in signs.items():
            for number,name in enumerate(names):
                a, b, _ = PANELS[name]
                degs = [a*sign,(a+b)/2*sign,b*sign]
                roots = self.around([self.WAIST],degs,.7+(.35 if sign<0 and name=='back' else 0))[0]
                cords.append((side,name,number,degs,roots))
        found = self.swings([c[3] for c in cords],[c[4] for c in cords])
        lifts, square, ways, starts, out, hold, phase = {}, {}, [], [], [], [], []
        for (side,name,number,degs,roots),each in zip(cords,found):
            # Lying down it sinks onto her legs instead of standing off them.
            swing, held = max(REST,max(s for s,_ in each))*(1-.8*lying), max(h for _,h in each)*(1-lying)
            lifts[side,name], square[side,name] = swing, min(1,max(0,(swing-.35)/.5))
            for c,(deg,root) in enumerate(zip(degs,roots)):
                ways.append(radians(deg+(degs[1]-deg)*square[side,name]))
                starts.append(root); out.append(swing); hold.append(held); phase.append(number*.5+c*.25+signs[side])
        ways = np.array(ways)
        guides = self.hang(np.array(starts),np.stack([np.sin(ways),-np.cos(ways),0*ways],1),np.array(out),np.array(hold),LONG,LINKS,frame,np.array(phase),.6,3)+np.array(tuple(travel))
        chains = self.solve_all([f'Coat {side} {name} {c}' for side,name,*_ in cords for c in range(3)],guides,(0,.10*speed,-.06+.06*speed+.05*spin),.30,.70,.8)
        if not draw:
            return
        # Panels are joined at their edges by how far out they hang now, not by how far a knee could lift them.
        fall = (guides[:,5]-guides[:,0]).reshape(-1,3,3).mean(1)
        up = np.array(tuple(self.frame('Hips')@Z))
        for (side,name,*_),v in zip(cords,fall):
            lifts[side,name] = min(lifts[side,name],float(np.arccos(np.clip(-(v@up)/max(1e-6,np.linalg.norm(v)),-1,1))))
        for s,(side,sign) in enumerate(signs.items()):
            grids, pushes = {}, {}
            for k,name in enumerate(names):
                grids[name], pushes[name] = self.lifted(self.fine(chains[(s*3+k)*3:(s*3+k)*3+3],7,33,travel),sign,square[side,name])
            for k,name in enumerate(names):
                push = pushes[name][0]
                for other in names[max(0,k-1):k+2]:
                    push = np.maximum(push,.92*np.minimum(pushes[other][0],5.))
                grid = grids[name]
                core = grid[3:4]
                grids[name] = core+(grid-core)*(1+push/8.5*pushes[name][2])[None,:,None]+pushes[name][1]*push[:,None]
            self.close(grids,{name:lifts[side,name] for name in names})
            for name,grid in grids.items():
                grid = outside(grid,sign,self.leg_capsules(.9))
                # Its first rows are tied in under the sash, whatever lifts the rest.
                a, b, _ = PANELS[name]
                tied = np.moveaxis(self.around(TIED,np.linspace(a,b,grid.shape[0])*sign,.72+(.25 if sign<0 and name=='back' else 0)),0,1)
                grid[:,:len(TIED)] += (tied-grid[:,:len(TIED)])*np.array(TIE)[None,:,None]
                self.sheets[side,name] = Drape(self.on_deck(grid,1.0),sign,3)
        for (side,name),sheet in self.sheets.items():
            flat = self.flats['coat',side,name]
            self.lay(f'{side} coat {name}','Hips',self.on_deck(flat.on(sheet)),flat)

    def swings(self, around, roots):
        """How far each cord of a panel has to swing out to clear both legs, in radians from hanging, and how far along it a thigh holds it up: [(swing, hold)] for
        each panel. around and roots hold the angles and the roots of each panel's cords."""
        turn, hip, limbs = np.array(self.frame('Hips').to_matrix()), np.array(tuple(self.position('Hips'))), self.who['limbs']
        spots, rs = [], []
        for top,knee,foot in self.legs_now.values():
            top, knee, foot = (np.array(tuple(p)) for p in (top,knee,foot))
            spots += [top+(knee-top)*(.2+.8*i/8) for i in range(9)]+[knee+(foot-knee)*(.75*i/6) for i in range(1,7)]
            rs += [limbs['thigh']*1.04+.5]*9+[limbs['shin']*1.2+.5]*6
        rs, thigh = np.array(rs), np.array(([True]*9+[False]*6)*2)
        a = np.radians(np.concatenate(around))
        off = (np.array(spots)-hip)@turn-((np.concatenate(roots)-hip)@turn)[:,None]          # cords by spots
        reach = off[...,0]*np.sin(a)[:,None]-off[...,1]*np.cos(a)[:,None]
        aside, drop = np.abs(off[...,0]*np.cos(a)[:,None]+off[...,1]*np.sin(a)[:,None]), -off[...,2]
        # A leg that goes off to the side of a cord is as far away as it is, not as near as it looks along the cord.
        level = np.hypot(reach,aside)*np.where(reach>=0,1,-1)
        far, past = np.hypot(level,drop), np.maximum(0,aside-rs*.6)
        use = (far>=7)&(far<=np.where(thigh,LONG,26))&(past<=7)
        share = 1-past/7
        angle = np.where(use,REST+(np.minimum(2.3,np.arctan2(level,drop)+np.arctan2(rs,far))-REST)*share,REST)
        swing = np.maximum(REST,angle.max(1))
        hold = np.where(use&thigh&(angle>.5),(far+1.5)*share,0).max(1)
        out, at = [], 0
        for each in around:
            n = len(each)
            run = [(float(swing[at+i]),float(hold[at+i])) for i in range(n)]
            out.append([tuple(max(run[i][j],.5*run[i][j]+.25*(run[max(0,i-1)][j]+run[min(n-1,i+1)][j])) for j in (0,1)) for i in range(n)])
            at += n
        return out

    def clear_of(self, points, out, more):
        """How far each point has to go along its out to come through any leg it is in."""
        if self.now!=getattr(self,'_legs_at',None) or self.legs_now is not self._legs_of:
            ends = [c for c in self.leg_capsules()]
            self._legs = np.array([tuple(a) for a,_,_ in ends]), np.array([tuple(b-a) for a,b,_ in ends]), np.array([r for *_,r in ends])
            self._legs_at, self._legs_of = self.now, self.legs_now
        a, d, r = self._legs
        rel = points[:,None]-a[None]
        t = np.clip((rel*d).sum(2)/np.maximum(1e-6,(d*d).sum(1)),0,1)
        away = rel-t[...,None]*d
        along = (away*out[:,None]).sum(2)
        inside = (r+more)**2-(away*away).sum(2)
        return np.where(inside>0,-along+np.sqrt(np.maximum(0,along**2+inside)),0).max(1)

    def rest_on_legs(self, path, out, step, more, together):
        """Resting lines that hang through a leg, laid on it: link by link each goes only as far out as it must. together: cords of one panel go out alike."""
        ways = np.diff(path,axis=1)/step
        lines = [path[:,0]]
        for i in range(ways.shape[1]):
            way = ways[:,i]
            for _ in range(4):
                need = self.clear_of(lines[-1]+way*step,out,more)
                if not need.any():
                    break
                if together>1:
                    need = np.repeat(np.maximum(need.reshape(-1,together).max(1)*.9,0),together).clip(need)
                way = way*step+out*np.minimum(need,step*2.5)[:,None]
                way /= np.linalg.norm(way,axis=1,keepdims=True)
            lines.append(lines[-1]+way*step)
        return np.stack(lines,1)

    def hang(self, root, d, swing, hold, long, links, frame, phase, stiff, together=1):
        """The resting lines of many cords at once: down from the sash, and where a leg is under them they lie on it. A leg that is kicked up past the level lifts them
        straight out instead, as RaikonCostume.hanging has it. d is outward in the axes of her hips."""
        up_ = np.clip((swing-1.30)/.45,0,1)[:,None,None]
        turn = np.array(self.frame('Hips').to_matrix())
        out = d@turn.T
        found = 0
        if (up_<1).any():
            calm = np.minimum(swing,REST)
            found = self.rest_on_legs(self.lifted_line(root,d,calm,hold*0,long,links,frame,phase,stiff),out,long/links,.7,together)
        if (up_>0).any():
            found = found*(1-up_)+self.lifted_line(root,d,swing,hold,long,links,frame,phase,stiff)*up_
        return found

    def lifted_line(self, root, d, swing, hold, long, links, frame, phase, stiff):
        """RaikonCostume.hanging for many cords at once: out over the leg under each, and then down."""
        turn = np.array(self.frame('Hips').to_matrix())
        up, out = turn[:,2], d@turn.T
        down, lying = self.fall()
        down = np.array(tuple(down))
        path, step = [root], long/links
        sine, cosine = np.sin(swing)[:,None], np.cos(swing)[:,None]
        for i in range(links):
            s = (i+.5)*step
            t = s/long
            free = np.where(hold>0,np.clip((s-hold)/5,0,1),1.)
            held = out*sine-up*cosine
            loose = out*(np.where(swing<.5,sine[:,0],.3)*(1-.35*t-.75*max(0,t-.38))*(1-.6*lying))[:,None]+down*np.cos(np.minimum(.5,swing))[:,None]
            aim = np.where((swing>.45)[:,None],held+(loose-held)*(free*(1-.35*np.maximum(0,1-swing)))[:,None],loose)
            first, second = (np.array([self.wave(frame,rate,p) for p in phases]) for rate,phases in ((.34,phase-4.2*t),(.47,phase*1.7-3.*t)))
            blow = self.lean*max(0,t-stiff*.45)*.85+self.flutter*t*first*.9
            aim = aim+out*(.18*self.flutter*t*second)[:,None]
            aim[:,1] += blow*(1-lying)
            path.append(path[-1]+aim/np.linalg.norm(aim,axis=1,keepdims=True)*step)
        return np.stack(path,1)

    def solve_all(self, names, paths, force, stiffness, drag, floor):
        """Chains of one length side by side: Costume.solve and Chain.step for all of them at once. paths is an array, chains by points. Returns their points."""
        if self.tween:
            before, after, part = self.tween
            return [[V(path[0])+a.lerp(b,part) for a,b in zip(before['chains'][name],after['chains'][name])] for name,path in zip(names,paths)]
        n = paths.shape[1]-1
        t = np.arange(n+1)/n
        steps = np.diff(paths,axis=1)
        if names[0] not in self.chains:
            for name,path,long in zip(names,paths,np.linalg.norm(steps,axis=2).sum(1)):
                chain = self.chains[name] = Chain(n,float(long),stiffness,drag)
                chain.p, chain.old = path, path.copy()
        chains = [self.chains[name] for name in names]
        p, old = (np.array([getattr(c,field) for c in chains]) for field in ('p','old'))
        length = np.array([c.length for c in chains])[:,None]
        p[:,0] = paths[:,0]
        v = (p[:,1:]-old[:,1:])*drag
        old[:,1:] = p[:,1:]
        p[:,1:] += v+(paths[:,1:]-p[:,1:])*(stiffness*(1.3-.5*t[1:]))[None,:,None]+np.array(force)*t[1:][None,:,None]
        ways = steps/np.maximum(1e-9,np.linalg.norm(steps,axis=2,keepdims=True))
        for _ in range(5):
            for i in range(1,n+1):
                a, b, way = p[:,i-1], p[:,i], ways[:,i-1]
                axis = b-a
                size = np.sqrt((axis*axis).sum(1,keepdims=True))
                put = axis*(1-length/np.maximum(1e-9,size))
                if i>1:
                    a += put*.38
                    b -= put*.62
                else:
                    b -= put
                # The tangent is blended towards the guide where it folds back.
                back = ((b-a)*way).sum(1,keepdims=True)<.18*length
                if back.any():
                    b += np.where(back,(a+way*length-b)*.48,0)
                np.maximum(b[:,2],floor,out=b[:,2])
        for c,now,then in zip(chains,p,old):
            c.p, c.old = now, then
        return p

    def snapshot(self):
        """As in costume.py. The coat's chains are arrays."""
        return dict(velocity=self.velocity.copy(),turn=self.turn,drift=self.drift,
                    chains={name:[V(p)-V(c.p[0]) for p in c.p] if isinstance(c.p,np.ndarray) else [p-c.p[0] for p in c.p] for name,c in self.chains.items()})

    def swing_of(self, degs, roots):
        return self.swings([degs],[np.array([tuple(r) for r in roots])])[0]

    # ---- what hangs from the sash ----
    def streamer(self, name, parent, path, flat, wide, tilt, fold, phase):
        """Lay a flat end of cloth along a simulated line. Its broad side is turned to us, as far as tilt lets it."""
        n = len(path)
        rows, before = [], None
        for i,p in enumerate(path):
            along = (path[min(n-1,i+1)]-path[max(0,i-1)]).normalized()
            across = X.cross(along)
            across = across.normalized() if across.length>.25 else (before-along*before.dot(along)).normalized() if before is not None else Z
            if before is not None and across.dot(before)<0:
                across = -across
            before = across
            deep = along.cross(across)
            t = i/(n-1)
            a = tilt(t)
            face, edge = across*cos(a)+deep*sin(a), deep*cos(a)-across*sin(a)
            # One soft fold runs down it and wanders from side to side.
            rows.append([tuple(p+face*(s*wide/2)+edge*(fold*min(1,t*4)*sin(2.5*s+phase+3.2*t))) for s in np.linspace(-1,1,9)])
        grid = np.moveaxis(np.array(rows),0,1)
        sheet = Drape(self.on_deck(grid,.7),-1,2)
        return self.lay(name,parent,self.on_deck(self.behind(flat.on(sheet))),flat)

    def sash(self, frame, travel, speed, spin, draw):
        """The front of her under-coat, and the two ends of the sash that hang from its knot."""
        bodies = self.leg_capsules(.2,travel)
        lying = self.fall()[1]
        def lines(degs, roots, found, reach, more, long, links, phases):
            ways = np.radians(np.array(degs,float))
            swing = np.array([(min(1.2,s)*reach+more)*(1-.8*lying) for s,_ in found])
            return self.hang(np.array([tuple(r) for r in roots]),np.stack([np.sin(ways),-np.cos(ways),0*ways],1),swing,np.array([h*(1-lying) for _,h in found]),long,links,frame,np.array(phases),.0,1)+np.array(tuple(travel))
        degs = [-17,0,17]
        roots = [self.at(self.WAIST-.05,deg,.35) for deg in degs]
        found = self.swing_of(degs,roots)
        chains = [self.solve(f'Apron {c}',[V(p) for p in path],V((0,.1*speed,-.08)),.3,.68,bodies,.8)
                  for c,path in enumerate(lines(degs,roots,found,.8,.02,APRON[1],7,(2.,2.5,3.)))]
        if draw:
            grid = self.on_deck(shove(self.fine(chains,9,17,travel),self.leg_capsules(.2)))
            self.lay('Apron','Hips',self.on_deck(self.flats['apron'].on(Drape(grid,1,2))),self.flats['apron'])
        here, out, up, on = self.knot()
        for name,shift,phase in (('near',-1,0.),('far',1,1.1)):
            wide, long = ENDS[name]
            root, deg = here+on*(shift*.75)-up*.6+out*(.5 if shift<0 else .2), -34+shift*9
            guide = lines([deg],[root],self.swing_of([deg],[root]),.8,.10,long,7,[phase])[0]
            guide = [V(p) for p in guide]
            chain_ = self.unfolded('Sash '+name,self.solve('Sash '+name,guide,V((0,.10*speed,-.12+.03*spin)),.22,.76,self.leg_capsules(1.6,travel),.9),guide[1]-guide[0],20,32,long/7,.9)
            if not draw:
                continue
            path = shove(np.array([tuple(p-travel) for p in smooth(smooth(chain_))]),self.leg_capsules(1.5))
            path = [V(p) for p in path+(self.off_coat(path,.8)-path)*np.clip(np.arange(len(path))/6-.2,0,1)[:,None]]
            self.streamer('Sash '+name,'Hips',path,self.flats['sash',name],wide,lambda t,phase=phase: .25*sin(3*t+phase),.18,phase)

    def off_coat(self, points, gap):
        """Move points that would be in the cloth of the coat out of it."""
        p = points.reshape(-1,3)
        for sheet in self.sheets.values():
            s, n = sheet.p[::2,::2].reshape(-1,3), sheet.n[::2,::2].reshape(-1,3)
            d = p[:,None]-s[None]
            far = (d*d).sum(2)
            k = far.argmin(1)
            out = (d[np.arange(len(p)),k]*n[k]).sum(1)
            near = np.clip(1.6-np.sqrt(far.min(1))/5,0,1)
            p = p+n[k]*(np.maximum(0,gap-out)*near)[:,None]
        return p.reshape(points.shape)

    def unfolded(self, name, strand, way, first, last, long, floor):
        """A simulated strand without its kinks (supple), when it is simulated and again when it is drawn between two states. The next step goes on from the arc."""
        strand = supple(strand,way.normalized(),first,last,long,floor)
        if not self.tween:
            self.chains[name].p[:] = [p.copy() for p in strand]
        return strand

    # ---- scarf ----
    def cowl(self):
        """Two loose turns of the scarf round her neck, lower ahead, and the knot at the nape its tails come from."""
        cloth = Shape()
        neck, q = self.position('Neck'), self.frame('Spine2')
        axis = (self.position('Head')-neck).normalized().lerp(q@Z,.4).normalized()
        side = (q@X-axis*(q@X).dot(axis)).normalized()
        fore = side.cross(axis)*-1
        fore = fore if fore.dot(q@Y)<0 else -fore
        n = 60
        for turn,(high,drop,wide,deep,thick,round_) in enumerate(((2.9,1.7,3.55,3.5,1.35,14),(.9,2.7,4.7,4.6,1.60,-10))):
            path, radii = [], []
            for i in range(n):
                a = tau*i/n
                ahead = (1+cos(a-radians(round_)))/2
                swell = 1+.05*sin(3*a+turn*1.2)
                path.append(neck+axis*(high-drop*ahead**1.6+.25*sin(2*a+turn))+side*(sin(a)*wide*swell)+fore*(cos(a)*deep*swell+.5*ahead))
                radii.append(thick*(1+.16*sin(4*a+turn*.9)+.10*ahead))
            # Rolled cloth: three folds run round each turn and wind about it as they go. The mesh winds with them, so their edges are clean. It meets
            # itself at the nape, under the knot.
            m = 27
            folds = np.cos(tau*np.arange(m)*3/m)
            order = (np.arange(n+1)+n//2)%n
            line = np.array([tuple(p) for p in path])
            on = unit(np.roll(line,-1,0)-np.roll(line,1,0))
            top = np.array(tuple(axis))
            rise = unit(top-on*(on@top)[:,None])
            away = np.cross(on,rise)
            away *= np.where((away*(line-np.array(tuple(neck)))).sum(1)>0,1,-1)[:,None]
            a, wind = tau*order/n, 2*tau*np.arange(n+1)/n
            b = (tau*np.arange(m)[None]*3/m-(wind+1.3*turn+.5*np.sin(2*a))[:,None])/3
            r = np.array(radii)[order][:,None]*(1+.13*folds-.10*np.maximum(0,-folds)**2)[None]
            rings = [[V(q) for q in ring] for ring in (line[order][:,None]+away[order][:,None]*(np.cos(b)*.92*r)[...,None]+rise[order][:,None]*(np.sin(b)*1.12*r)[...,None]).tolist()]
            # Nine points to a fold: dark in its groove, and a light on its back that comes and goes.
            tone = lambda i,j,turn=turn: 'winedark' if j%9==4 else 'winelit' if j%9 in (0,8) and (i+7*(j//9)+5*turn)%23<13 else 'wine'
            cloth.loft(rings,tone)
            if turn:
                # The rose-gold hem shows on the lower turn alone, and dips under a fold.
                line = [p+((p-neck-axis*high).normalized()*.55-axis*.83).normalized()*(radii[i]*1.02) for i,p in enumerate(path)]
                cloth.drawn(0,lambda: cloth.cord(line,[.05+.12*abs(sin(tau*i/n+.6))**.5 for i in range(n)],'gold',n=5,loop=True))
        here = self.at(5.55,166,2.6)
        out = (self.at(5.55,166,3)-self.at(5.55,166)).normalized()
        u, v = axes(out,q@X)
        cloth.profile(here,u,v,[(-1.3,1.3,1.1),(-.2,1.95,1.6),(.9,1.7,1.4),(1.5,.8,.7)],['wine','winelit','wine'],n=14)
        self.articulated('Cowl','Neck',cloth)

    def scarf(self, frame, travel, speed, spin, draw):
        """Two tails from the nape. In a calm they hang still, close to her back. A cut leaves them behind, and they come after it late, once."""
        chest = self.frame('Spine2')
        back = chest@Y
        level = self.astern(back,chest@Z)
        hang = min(1,max(0,((chest@Z).z-.1)/.5))
        s = min(1,abs(self.strength))
        bodies = [(self.position('Hips')+travel,self.position('Spine2')+travel,6.9),(self.position('Spine2')+travel,self.position('Neck')+travel,5.6)]
        for name,links,spot,spread,phase,calm in (('long',12,(5.62,160,3.0),-.16,0.,[(0,-10),(.10,-42),(.24,-74),(.5,-88),(.75,-86),(.9,-70),(1,-52)]),
                                                   ('short',9,(5.48,176,3.0),.20,1.7,[(0,-4),(.12,-32),(.3,-62),(.55,-80),(.8,-72),(1,-40)])):
            wide, long = SCARF[name]
            root = self.at(*spot)
            guide = [root+travel]
            for i in range(links):
                t = (i+.5)/links
                # On the deck it lies in a loose wave, not in a line.
                rest = keyed(calm,t)[0]*hang+(24*sin(9.*t+phase*1.9)-5)*(1-hang)
                blown = keyed([(0,14),(.3,2),(.6,-10),(1,4)],t)[0]
                angle = rest+(blown-rest)*s**.7
                angle += degrees(self.flutter)*.8*(.25+t)*self.wave(frame,.29,phase-5.2*t)+34*speed*t+16*spin*t
                aim = level*cos(radians(angle))+Z*sin(radians(angle))+X*(spread*(1-.5*t))
                guide.append(guide[-1]+aim.normalized()*(long/links))
            chain = self.unfolded('Scarf '+name,self.solve('Scarf '+name,guide,V((0,.05+.20*speed,-.05+.12*spin)),.13,.83,bodies,1.2),guide[1]-guide[0],24,34,long/links,1.3)
            if not draw:
                continue
            path = [p-travel for p in chain]
            for _ in range(2):
                path = [path[0]]+[(a+b*2+c)*.25 for a,b,c in zip(path,path[1:],path[2:])]+[path[-1]]
            path = smooth(smooth(path))
            self.streamer('Scarf '+name,'Spine2',path,self.flats['scarf',name],wide,
                          lambda t,phase=phase: (.30+.5*s*self.wave(frame,.2,phase*1.6-6*t))*min(1,t*3)*sin(3.4*t+phase),.42,phase)

    # ---- hair ----
    def slip(self):
        """How far the deck pushes the tie up her head when she lies on it: a turn about her ears."""
        return Quaternion(X,radians(13)*min(1,max(0,(-(self.frame('Head')@Y).z-.55)/.35)))

    def ponytail(self, frame, travel, speed, spin, draw):
        """Three cords carry it: up out of the clasp, over, and down behind her shoulders to the waist. It hangs still, and whips once, late, after a cut."""
        q = self.frame('Head')
        head = self.position('Head')+q@self.skull
        crown = head+q@(SKULL+self.slip()@(tie()+CROWN*1.5-SKULL))
        up, back, side = q@Z, q@Y, q@X
        flat = self.astern(back,up)
        hang = min(1,max(0,(up.z-.1)/.5))
        s = min(1,abs(self.strength))
        links, long = 12, 49.
        low = 1.2+2.2*(1-hang)          # on the deck it lies as thick as it is
        bodies = [(self.position('Spine1')+travel,self.position('Neck')+travel,8.6),(self.position('LeftArm')+travel,self.position('RightArm')+travel,4.6),(head+q@V((0,.4,3))+travel,head+q@V((0,.2,9))+travel,6.6)]
        cords = []
        for c,(spread,reach,phase) in enumerate(((-1,.94,0.),(0,1.,.7),(1,.9,1.5))):
            guide, last = [crown+travel], (q@(self.slip()@CROWN)).normalized()
            for i in range(links):
                t = (i+.5)/links
                calm = keyed([(0,44),(.10,16),(.22,-24),(.36,-60),(.55,-80),(.74,-82),(.88,-58),(1,-22)],t)[0]*hang+(19*sin(7.4*t+.8+phase*.35)-6)*(1-hang)
                storm = keyed([(0,46),(.12,24),(.3,4),(.6,-8),(1,-2)],t)[0]
                angle = calm+(storm-calm)*s**.8+degrees(self.flutter)*.55*(.2+t)*self.wave(frame,.3,phase-5*t)+30*speed*t+14*spin*t
                a = radians(angle)
                world = flat*cos(a)+Z*sin(a)
                own = back*cos(a)+up*sin(a)
                aim = own.lerp(world,min(1,.25+1.6*t))+side*(spread*(.13*(1-t)*(t>.02)-.04))
                # It leaves the clasp the way it is tied and bends a little with each link, whichever way her head hangs: it never folds.
                aim, most = aim.normalized(), radians(9 if i==0 else 29)
                far = last.angle(aim)
                if far>most:
                    aim = last.slerp(aim,most/far,aim)
                last = aim
                guide.append(guide[-1]+aim*(long*reach/links))
            strand = self.solve(f'Hair {c}',guide,V((0,.03+.14*speed,-.04+.12*spin)),.115,.845,bodies,low)
            cords.append(self.unfolded(f'Hair {c}',strand,q@(self.slip()@CROWN),20,37,long*reach/links,low))
        if not draw:
            return
        cords = [smooth(smooth([p-travel for p in cord])) for cord in cords]
        # In the picture it hangs in front of the scarf's tails, or its ends come out through them. The picture is flat: only what covers what changes.
        near = 5.*(1-max(0,(q@Y).x))
        for cord in cords:
            for i,p in enumerate(cord):
                p.x -= near*min(1,max(0,(i/len(cord)-.12)*4))
        n = len(cords[0])
        middle = [(cords[0][i]+cords[1][i]*2+cords[2][i])/4 for i in range(n)]
        ahead = [(middle[min(n-1,i+1)]-middle[max(0,i-1)]).normalized() for i in range(n)]
        wide = []
        for f in ahead:
            u = side-f*side.dot(f)
            wide.append(u.normalized() if u.length>.15 else (wide[-1] if wide else X))
        over = [f.cross(u) for f,u in zip(ahead,wide)]
        for i in range(1,n):
            if over[i].dot(over[i-1])<0:
                over[i] = -over[i]
        hair_ = Solid()
        read = lambda run,t: run[min(n-2,int(t*(n-1)))].lerp(run[min(n-2,int(t*(n-1)))+1],t*(n-1)-min(n-2,int(t*(n-1))))
        girth = lambda t: keyed([(0,1.45),(.08,2.2),(.24,3.25),(.48,3.05),(.72,2.1),(1,.7)],t)[0]
        rings = []
        for i in range(12):
            t = i/12*.82
            r = girth(t)*.66*(1 if i<11 else .1)
            p, u, o = read(middle,t), read(wide,t), read(over,t)
            rings.append([p+(u*cos(a)+o*sin(a)*.9)*r for a in (tau*k/12 for k in range(12))])
        hair_.loft(rings,lambda i,j: 'hairshade')
        k = 0
        for row,(count,out,start) in enumerate(((5,.5,.0),(7,.95,.0),(4,.85,.12))):
            for i in range(count):
                k += 1
                a = tau*(i+.35*row+.3*noise(k))/count
                length = (.84,.97,1.)[row]*(.56+.44*noise(k+31)**.7)
                body, curl = 1.25+.55*noise(k+5), (noise(k+17)-.5)*2
                path, steps = [], 9
                for j in range(steps):
                    f = j/(steps-1)
                    t = start+(length-start)*f
                    r = girth(t)*out*(1+.4*f**4)
                    p = read(middle,t)
                    path.append(p+read(wide,t)*(cos(a)*r*.8+curl*1.1*f**3)+read(over,t)*(sin(a)*r+(curl*1.7+sin(a)*1.0)*f**3))
                paint = 'hairshade' if sin(a)<-.45 or noise(k+3)<.18 else 'hairlit' if noise(k+3)>.78 else 'hair'
                path = smooth(smooth(path))
                widths = [body*keyed([(0,.5),(.12,.95),(.35,1.35),(.6,1.2),(.8,.78),(1,.03)],j/(len(path)-1))[0] for j in range(len(path))]
                leaf(hair_,path,widths,read(wide,.4)*sin(a)*-1+read(over,.4)*cos(a),lambda i_,j,paint=paint,k=k: 'hairshade' if j in ((3,4) if k%2 else (0,7)) else paint,.5)
        self.lay('Ponytail','Head',self.behind(self.on_deck(points_of(hair_.vertices))),hair_)

    @staticmethod
    def on_cheek(p, q, base, flip):
        """A point of the lock before that ear (flip -1 is her right one), never inside her hair or her cheek: swung about by a blow it sank into them, and only
        its tip looked out beside her jaw."""
        o = q.inverted()@(p-base)
        up, deep = (o.z-SKULL.z)/ROUND.z, (o.y-SKULL.y)/ROUND.y
        hair_ = ROUND.x*1.06*sqrt(max(0,1-up*up-deep*deep))
        front, w, back = keyed(CHEEK,max(0,min(12.8,o.z)))
        along = (-o.y-(front+back)/2)/((front-back)/2)
        cheek = w*sqrt(max(0,1-along*along)) if o.z>-.6 else 0
        least = max(hair_,cheek)+.12
        if o.x*flip<least and least>.2:
            o.x = least*flip
        return base+q@o

    def sidelocks(self, travel, speed, draw):
        """A lock ahead of either ear, down past the jaw. The right one is the longer."""
        q = self.frame('Head')
        base = self.position('Head')+q@self.skull
        # Bowed or thrown back it hangs. When she lies it stays on her cheek.
        self.level_head = max(min(1,max(0,((q@Z).z-.80)/.17)),1-min(1,max(0,((q@Z).z-.12)/.3)))
        for name,flip,long,wide in (('right',-1,1.,1.25),('left',1,.78,1.1)):
            spots = [scalp(1.10*flip,11.6,1.0),scalp(1.40*flip,9.4,1.04),scalp(1.58*flip,6.8,1.05),scalp(1.62*flip,4.0,1.06)]
            tip = spots[-1]+V((-.35*flip*0,.7,-4.6*long))
            own = [base+travel+q@p for p in [*spots,spots[-1].lerp(tip,.5),tip]]
            # Combed to her temple, and below that it hangs, however her head is bowed.
            guide = own[:2]
            for i in range(2,len(own)):
                step = own[i]-own[i-1]
                loose = (0,0,.35,.62,.85,.92)[i]*(1-self.level_head)
                guide.append(guide[-1]+(step.normalized().lerp(-Z,loose)).normalized()*step.length)
            path = self.solve('Sidelock '+name,guide,V((0,.10+speed*.35,0)),.45,.62)
            if draw:
                lock = Solid()
                fine = [self.on_cheek(p,q,base,flip) for p in smooth(smooth([p-travel for p in path]))]
                n = len(fine)
                leaf(lock,fine,[wide*keyed([(0,.3),(.2,.8),(.45,1.0),(.7,.82),(.88,.45),(1,.03)],i/(n-1))[0] for i in range(n)],q@Y,
                     lambda i,j: 'hairlit' if j in (1,2) and .2*n<i<.6*n else 'hairshade' if j in (3,4) else 'hair',.45)
                self.articulated('Sidelock '+name,'Head',lock)

    # ---- legs ----
    def leg(self, side):
        top, knee, ankle = self.legs_now[side]
        limbs = self.who['limbs']
        hip = self.position('Hips')
        thigh, shin = knee-top, ankle-knee
        size = limbs['thigh']
        on = shin.normalized()
        cloth = Shape()
        path = [hip.lerp(top,.55)-thigh*.04,top.lerp(knee,.18),top.lerp(knee,.5),top.lerp(knee,.8),knee+(on-thigh.normalized())*.3,knee+on*2.2,knee+on*4.0]
        cloth.cord(smooth(path),[size*f for f in (.85,.95,1.02,1.03,1.0,.96,.92,.88,.84,.80,.78,.74,.6)],lambda i,j: 'trousersdark' if j in (3,4,12) else 'trousers',n=18)
        def lines():
            # The stripe down the outside, and creases that run in to the knee.
            u, v = axes(thigh,self.frame(side+'UpLeg')@X)
            way = u if u.dot(self.frame('Hips')@X)*(-1 if side=='Right' else 1)>0 else -u
            fore = v if v.dot(self.frame(side+'UpLeg')@Y)<0 else -v
            spot = lambda t,a,more=0.: top+thigh*t+(way*cos(radians(a))+fore*sin(radians(a)))*(size*keyed([(0,.96),(.5,1.02),(.8,1.0),(1,.95)],t)[0]+more)
            run = [spot(t,-8+10*t) for t in np.linspace(.10,.93,11)]
            leaf(cloth,run,[.34]*11,fore,'winedark',.35)
            for d in (-.42,.42):
                cloth.cord([p+fore*d for p in run],.09,'golddark',n=5)
            for t0,t1,a0,a1,w in ((.52,.90,38,74,.24),(.66,.93,20,52,.20),(.62,.95,-46,-22,.22)):
                line = [spot(t0+(t1-t0)*i/6,a0+(a1-a0)*(i/6)**1.4) for i in range(7)]
                shine(cloth,line,w,'trousersdark',on.cross(way).normalized() if abs(on.dot(fore))<.5 else way.cross(thigh).normalized())
        cloth.drawn(0,lines)
        self.articulated(side+' trousers',side+'UpLeg',cloth)
        # The shaft of the riding boot, with a turned cuff under the knee and a calf behind it.
        u, v = axes(shin,self.frame(side+'Leg')@X)
        fore = v if v.dot(self.frame(side+'Leg')@Y)<0 else -v
        r, shaft, n = limbs['shin'], Shape(), 26
        def spot(a, t, w, dip=0., calf=0.):
            ahead = max(0,cos(a))
            return knee+shin*t+on*(dip*ahead**3)+(u*(sin(a)*.92)+fore*(cos(a)*(1.02 if cos(a)>0 else 1.02+calf)))*(w*r)
        stations = [(.15,1.08,-1.6,.02),(.155,1.30,-1.7,.04),(.19,1.33,-1.7,.06),(.27,1.27,-1.3,.10),(.275,1.10,-1.0,.14),(.42,1.0,0,.22),(.58,.90,0,.16),(.74,.76,0,.05),(.86,.72,0,0),(.94,.80,0,0),(1.0,.78,0,0),(1.05,.62,0,0)]
        tones = ('gold','goldlit','bootlit','bootlit','boot','boot','boot','boot','boot','boot','boot')
        shaft.loft([[spot(tau*j/n,t,w,dip,calf) for j in range(n)] for t,w,dip,calf in stations],lambda i,j: tones[i])
        def straps():
            for t,w in (((.80,.80),(.90,.80)) if side=='Right' else ((.90,.80),)):
                ring = [spot(tau*j/n,t+.018*cos(tau*j/n),w) for j in range(n)]
                shaft.cord(ring,.24,'wine',n=6,loop=True)
            for a in (1.7,-1.7):
                line = [spot(a,t,w+.01,0,calf) for t,w,_,calf in stations[4:9]]
                shaft.cord(smooth(line),.10,'bootlit',n=5)
        shaft.drawn(.3,straps)
        self.articulated(side+' boot shaft',side+'Leg',shaft)
        if side=='Left':
            self.greave(knee,shin,on,u,fore,r,spot)

    def greave(self, knee, shin, on, u, fore, r, spot):
        """The one silver shin guard: a pointed cop over the knee and a ridged plate down to the instep, held by two wine straps."""
        plate, m = Shape(), 11
        bend = self.legs_now['Left']
        up = (bend[0]-bend[1]).normalized()
        def ring(t, w, reach, rise=0., lift=.0):
            """One line across the front of the shin, from edge to edge: its outer face and its back."""
            out, inner = [], []
            for j in range(m):
                x = 2*j/(m-1)-1
                a = x*reach
                edge = 1-.10*x*x
                p = knee+shin*t+on*(rise*x*x)+(u*(sin(a)*.96)+fore*cos(a)*1.05)*(w*r*edge)+fore*(lift*(1-abs(x))**1.4)
                out.append(p)
                inner.append(p-(u*sin(a)+fore*cos(a))*.42)
            return out+inner[::-1]
        rows = [(.10,1.42,.85,1.2,.35),(.115,1.50,1.0,1.1,.5),(.20,1.46,1.16,.5,.62),(.34,1.34,1.18,.2,.62),(.52,1.20,1.10,0,.55),(.70,1.05,1.02,0,.50),(.84,1.0,1.0,-.3,.5),(.95,1.04,.95,-.9,.55),(.965,1.0,.90,-1.0,.5)]
        def tone(i, j):
            if j>=m-1:
                return 'silverdark'
            if i in (0,len(rows)-2):
                return 'gold'
            return 'silvershade' if j<2 else 'silverlit' if j in (m//2-1,) else 'silver' if j<m//2 else 'silvershade' if j>=m-3 else 'silver'
        plate.loft([ring(*row) for row in rows],tone)
        def trim():
            for t,w,reach,lift in ((.27,1.41,1.17,.66),(.62,1.13,1.06,.55)):
                line = ring(t,w,reach,.2,lift)[:m]
                plate.cord([p+fore*.05 for p in line],.17,'gold',n=6)
            ridge = [knee+shin*t+fore*(w*r*1.05+lift+.08) for t,w,_,_,lift in rows[1:-1]]
            plate.cord(ridge,[.06]+[.16]*(len(ridge)-2)+[.06],'silverlit',n=6)
        plate.drawn(0,trim)
        for t,w in ((.36,1.16),(.72,.88)):
            plate.cord([spot(tau*j/24,t,w,0,.16 if t<.5 else .04) for j in range(24)],.34,'wine',n=6,loop=True)
        # The cop: a pointed plate over the knee, square to neither bone.
        half = (up-on).normalized()
        face = (fore+(fore-up*fore.dot(up)).normalized()).normalized()
        face = (face-half*face.dot(half)).normalized()
        aside = half.cross(face).normalized()
        cop = [(0,3.5),(1.5,2.0),(2.45,.2),(2.0,-1.7),(.95,-2.9),(0,-3.3),(-.95,-2.9),(-2.0,-1.7),(-2.45,.2),(-1.5,2.0)]
        own = Shape()
        panel(own,smoothed(cop+cop[:1],2)[:-1],'gold',[('silver',[(x*.78,z*.80) for x,z in smoothed(cop+cop[:1],2)[:-1]])],cell=.9,lift=(-.35,.18),back=dict(gold='golddark',silver='silverdark'))
        own.drawn(0,lambda: (stroke(own,[(0,2.3),(0,-2.3)],[.05,.05],'silverlit',lift=.17,thick=.12),rivet(own,0,0,.15,.40,'gold')))
        start = len(plate.vertices)
        size = r*1.62
        for p in own.vertices:
            plate.vertices.append(bend[1]+aside*(size*sin(p.x/size)*1.0)+face*(size*cos(p.x/size)*1.02-p.y-.055*p.z*p.z)+half*p.z)
        plate.faces += [tuple(start+i for i in f) for f in own.faces]
        plate.colors += own.colors
        plate.marks += [(a+start,b+start,w) for a,b,w in own.marks]
        self.articulated('Greave','LeftLeg',plate)

    # ---- arms, the kodachi and the scabbard ----
    def line(self, hand, blade, slide, held):
        """Points down the middle of the kodachi, from its pommel to its point."""
        x = np.linspace(BUTT,TIP[0],28)
        return np.array(tuple(hand))+(x+slide)[:,None]*np.array(tuple(blade))

    def behind(self, points):
        """RaikonCostume.behind, which presses cloth and hair back from the camera where the kodachi passes before them. His puts all of it on one plane, and the
        locks of a ponytail then lie in each other and break into flecks. Here they are squeezed into the last .9 mm behind the steel, in the order they had."""
        if self.steel is None:
            return points
        shape = points.shape
        p = points.reshape(-1,3).copy()
        far = ((p[:,None,1:]-self.steel[None,:,1:])**2).sum(2)
        k = far.argmin(1)
        back = self.steel[k,0]+1.1
        near = np.clip(2.2-np.sqrt(far[np.arange(len(p)),k])/2.4,0,1)*(self.steel[k,0]<self.position('Spine2').x+2)
        ahead = np.maximum(0,back-p[:,0])
        p[:,0] += (ahead-.9*(1-np.exp(-ahead/5.)))*near
        return p.reshape(shape)

    def room(self, line):
        """How far toward the camera the sword hand must move for the kodachi to pass outside the coat, mm. The picture is flat, so nobody sees the hand move:
        only what covers what."""
        cloth = np.concatenate([sheet.p.reshape(-1,3) for sheet in self.sheets.values()])
        side = min(1,max(0,(self.position('Hips').x+3-line[8,0])/5))        # not when she carries it on the side away from us
        aside = np.sqrt(((line[:,None,1:]-cloth[None,:,1:])**2).sum(2))
        over = (line[:,0][:,None]-cloth[None,:,0]+2.4)*np.clip(2.6-aside/2,0,1)
        return min(14,max(0,over.max()))*side

    MOUTH = 47          # where the scabbard goes through the sash, degrees round to her left

    def mouth(self):
        """The scabbard in the sash: the sword's origin (the middle of its grip) and its axes in the world. It lies at her left hip with the edge up, and the deck
        levers it up."""
        q = self.frame('Hips')
        place = self.at(self.WAIST+.05,self.MOUTH,2.55)
        # She turns it out from the hip as she opens to us, so that the hilt is not foreshortened to a stump.
        ahead = q@-Y
        out = 44*max(0,sin(atan2(-ahead.x,-ahead.y)))
        def turned(tilt):
            a, b = radians(-17+tilt), radians(out)
            along = q@V((.10*cos(b)-sin(b)*cos(a),cos(b)*cos(a),sin(a))).normalized()
            up = q@V((0,sin(a),-cos(a)))
            side = up.cross(along).normalized()
            return along, side, along.cross(side)
        ends = (BUTT-GUARD,0,12,24,CAP-GUARD)
        for tilt in sorted(range(-75,76,3),key=lambda t:abs(t)+.1*(t<0)):
            along, side, up = turned(tilt)
            if min((place+along*x+up*curve(x+GUARD)).z for x in ends)>2.2:
                break
        # The coat pushes it outward, and gives way to the rest.
        line = np.array([tuple(place+along*x) for x in range(2,31,3)])
        away, push = np.array(tuple(q@X)), 0
        for (which,_),sheet in self.sheets.items():
            if which=='Left':
                s, n = sheet.p[::2,::3].reshape(-1,3), sheet.n[::2,::3].reshape(-1,3)
                d = line[:,None]-s[None]
                far = np.sqrt((d*d).sum(2))
                lack = (2.2-(d*n[None]).sum(2))/np.maximum(.45,(n@away))[None]*np.clip(2.4-far/3.,0,1)
                push = max(push,lack.max())
        place = place+q@X*min(5,push)
        low = min((place+along*x+up*curve(x+GUARD)).z for x in ends)
        place = place+Z*max(0,2.2-low)
        return place-along*(GUARD+.3), Matrix((along,side,up)).transposed()

    def clearance(self, held, height, slide=0.):
        """Tip a weapon in the hand up until it rests on the deck."""
        for _ in range(120):
            s, c = sin(radians(held.aim)), cos(radians(held.aim))
            low, end = min(((p.x+slide)*s+min(p.z*c,-p.z*c),p.x) for p in held.solid.vertices[::7])
            if height+low>=.6*self.ink-.01:
                break
            held.aim += (1 if c>=0 else -1)*(1 if end+slide>0 else -1)

    def reach_arms(self, frame):
        """Shoulder, elbow, hand and the way a haft runs through it, for each arm. It also puts both weapons where they are."""
        main, off = self.held
        mode = self.at_frame('hands','auto',frame)
        size = self.rig.matrix_world.to_scale()
        main.world = off.world = self.steel = self.scabbard_way = None
        self.thumb = None                       # the way her left thumb points, while it is on the guard
        self.waits = main.at=='back' and mode=='ready'
        chest = self.frame('Spine2')
        arms = {}
        for side in SIDES:
            sign = -1 if side=='Right' else 1
            joint, bend, hand = self.position(side+'Arm'), self.position(side+'ForeArm'), self.grip(side)
            arms[side] = joint+chest@V((.5*sign,0,.1)), bend+chest@V((.5*sign,0,0)), hand, (bend-joint).length, (hand-bend).length
        self.sheath = self.mouth()
        left = left_way = None
        if off.at=='hand':
            left = self.beside('Left',arms['Left'][2],10.4,8.4)-X*self.at_frame('off_near',0,frame)
            self.clearance(off,left.z,-HOLD)
            turn = self.aimed(off,radians(self.at_frame('off_roll',0,frame)))
            left_way = self.scabbard_way = turn@X
            self.sheath = left-turn@V((HOLD,0,.3)), turn
        at, turn = self.sheath
        if off.at!='none':
            off.world = Matrix.LocRotScale(at/1000,turn.to_quaternion(),size)
        if main.at=='back':
            at = at-turn@X*self.at_frame('bared',0,frame)       # the grip, and the hand on it, come out of the scabbard with the blade
            main.world = Matrix.LocRotScale(at/1000,turn.to_quaternion(),size)
        out = {}
        # ---- her right arm
        shoulder, bend, hand, upper, lower = arms['Right']
        haft, blade, slide, self.push = None, V(), 0, V()
        if main.at=='hand':
            if not hasattr(main,'home'):
                main.home = main.rest.copy()
            slide = self.at_frame('slide',0,frame)
            self.clearance(main,hand.z,slide)
            blade = self.aimed(main)@X
            free = self.beside('Right',hand,10.4,8.4)
            free = free-X*self.room(self.line(free,blade,slide,main))
            free = free-X*self.at_frame('near',0,frame)
            self.steel = self.line(free,blade,slide,main)
            self.push = free-hand
            hand, haft = free, blade
        elif main.at=='back' and mode=='draw':
            hand, haft = at.copy(), turn@X
        elif main.at=='back' and mode=='ready':
            # Open and clear of the grip: over it, a little ahead of its middle and on our side of it. The edge is up in the scabbard, so up is -Z of the sword.
            hand = at-turn@X*2.2-turn@Z*7.2-X*2.2
        else:
            hand = self.beside('Right',hand,10.0,8.4)
        elbow = self.bent(shoulder,bend,hand,upper*1.02,lower*1.02)
        if haft is None or main.at=='hand':
            elbow = self.beside('Right',elbow,8.6,7.0)
        out['Right'] = shoulder, elbow, hand, haft
        # ---- her left arm
        shoulder, bend, hand, upper, lower = arms['Left']
        haft = None
        if off.at=='hand':
            hand, haft = left, left_way
        elif off.at=='back' and mode in ('draw','ready','keep'):
            hand, haft = self.sheath[0]+turn@V((HOLD,0,.3)), turn@X
            self.scabbard_way, self.thumb = haft, -(turn@X)
        elif main.at=='hand' and mode!='right':
            # She keeps hold of the grip however far it has run through her hands.
            right = out['Right'][2]
            near, far = main.spec['hold']
            want = max(near+slide,min(far+slide,(hand-right).dot(blade)))
            want = want if abs(want)>3.9 else -3.9 if near+slide<=-3.9 else 3.9
            spot = right+blade*want
            if (mode=='both' or (hand-spot).length<9) and V((0,spot.y-shoulder.y,spot.z-shoulder.z)).length<=(upper+lower)*1.06:
                hand, haft = spot, blade
        if haft is None:
            hand = self.beside('Left',hand,10.0,8.4)
        elbow = self.bent(shoulder,bend,hand,upper*1.02,lower*1.02)
        if haft is None:
            elbow = self.beside('Left',elbow,8.6,7.0)
        out['Left'] = shoulder, elbow, hand, haft
        if main.at=='hand':
            main.rest = main.home+hand_turn(self)@((blade*slide+self.push)/1000/size.x)
        return out

    def arm(self, side):
        shoulder, elbow, hand, haft = self.arms_now[side]
        fore = hand-elbow
        up, low = (elbow-shoulder).normalized(), fore.normalized()
        sign = -1 if side=='Right' else 1
        q = self.frame('Spine2')
        cloth = Shape()
        bend = up.lerp(low,.5).normalized()
        path = [shoulder-q@X*sign*2.2+q@Z*.15,shoulder,shoulder.lerp(elbow,.3),shoulder.lerp(elbow,.62),shoulder.lerp(elbow,.86),elbow+bend*.2,elbow+low*1.2,elbow+low*3.0]
        cloth.cord(smooth(path),[1.9,2.25,2.42,2.40,2.30,2.18,2.10,2.10,2.16,2.18,2.14,2.06,2.0,1.95,1.7],lambda i,j: 'coatdark' if j in (8,9,10) or i==10 and j%3 else 'coat',n=16)
        cloth.marks.append((0,32,0))        # it begins inside the coat: no line there
        if side=='Left':
            # The seam of the sleeve, with a rose-gold cord in it.
            u, v = axes(up,q@Y)
            cloth.drawn(0,lambda: cloth.cord([shoulder+up*(.7+.5*sin(a))+(u*cos(a)+v*sin(a))*2.5 for a in (tau*i/24 for i in range(24))],.17,'gold',n=5,loop=True))
        self.articulated(side+' sleeve',side+'Arm',cloth)
        u, v = axes(fore,self.frame(side+'ForeArm')@Y)
        long, n = fore.length-2.7*SLIM, 20
        cuff = Shape()
        if side=='Left':
            # A deep turned-back cuff of wine silk, edged with rose gold, over a dark glove.
            stations = [(2.0,1.95),(2.05,2.42),(2.35,2.52),(long-1.7,2.36),(long-1.4,2.42),(long-1.15,2.30),(long-1.1,1.55),(long-.9,1.35),(long+.6,1.25)]
            tones = ('gold','goldlit','wine','gold','goldlit','winedark','glove','glove')
            cuff.profile(elbow,u,v,[(h,w,w) for h,w in stations],lambda i,j: 'winelit' if i==2 and j in (5,6,7) else tones[i],n=n)
        else:
            # Her sword arm: three silver splints on a dark gauntlet, tied with wine.
            stations = [(2.2,1.8),(2.25,2.22),(2.9,2.20),(2.95,2.02),(long*.62,1.82),(long-1.2,1.52),(long-1.15,1.78),(long-.35,1.74),(long-.3,1.3),(long+.6,1.22)]
            tones = ('gold','goldlit','golddark','glove','glove','gold','goldlit','glove','glove')
            cuff.profile(elbow,u,v,[(h,w,w) for h,w in stations],lambda i,j: tones[i],n=n)
            for k,a in enumerate((.35,1.45,2.55,-.75,-1.85,-2.95)):
                rings = []
                for h,w,half in ((3.2,2.02,.10),(3.7,1.98,.42),(long*.62,1.84,.40),(long-1.7,1.60,.30),(long-1.4,1.54,.06)):
                    out, on = u*cos(a)+v*sin(a), v*cos(a)-u*sin(a)
                    p = elbow+low*h+out*w
                    rings.append([p-on*half,p-on*half*.7+out*.30,p+on*half*.7+out*.30,p+on*half])
                cuff.loft(rings,lambda i,j: 'silver' if j!=2 else 'silvershade')
            def ties():
                for h,w in ((4.6,2.22),(long-2.6,1.98)):
                    cuff.cord([elbow+low*h+(u*cos(a)+v*sin(a))*w for a in (tau*i/20 for i in range(20))],.20,'wine',n=6,loop=True)
            cuff.drawn(.3,ties)
        self.articulated(side+' cuff',side+'ForeArm',cuff)
        self.hand(side,elbow,hand,haft,low)

    def plate(self):
        """The one shoulder plate, on her sword arm. It hangs on the outside of the arm, and a raised arm lifts it."""
        shoulder, elbow, _, _ = self.arms_now['Right']
        along = (elbow-shoulder).normalized()
        q = self.frame('Spine2')
        out = -(q@X)
        height = q.inverted()@along
        level_way = V((height.x-.35,height.y,0)).normalized()
        turn = min(radians(100),atan2(hypot(height.x,height.y),-height.z)*.96)
        down = q@(level_way*sin(turn)-Z*cos(turn))
        normal = out*.94-q@Y*.10+q@Z*.12
        normal = (normal-down*normal.dot(down)).normalized()
        across = down.cross(normal).normalized()
        base = shoulder+normal*3.35-down*3.0
        self.placed('Right sode','RightArm','sode',base,Matrix((across,-normal,-down)).transposed())

    def hand(self, side, elbow, hand, haft, low):
        """Raikon's gloved hand, slighter and without his plate. While she waits to draw, her left thumb lies along the scabbard's mouth on the guard."""
        self.slim = np.array(tuple(hand))
        self.back_of = None
        if side=='Right' and self.waits:
            at, turn = self.sheath
            back = hand-at-turn@X*(hand-at).dot(turn@X)
            self.back_of = (back-low*back.dot(low)).normalized()      # its palm lies toward the grip
        plain = self.dye
        self.dye = dict(red='silvershade',plate='glove',reddark='silverdark',rose='glovelit')
        if side=='Left' and self.thumb is not None:
            GUARD_THUMB[:] = [hand,self.thumb]
        super().hand(side,elbow,hand,haft,low)
        GUARD_THUMB.clear()
        self.dye, self.slim, self.back_of = plain, None, None

    def finger(self, solid, k, root, along, inward, across, bends, apart):
        if self.back_of is not None:
            # The hand that waits over the grip is open: long fingers, a little apart, bent only at their ends.
            bends = ((5,13,12),(8,16,13),(12,20,15),(17,25,17))[k]
            t = radians(6.5*(1.5-k))
            along = (along*cos(t)+across*sin(t)).normalized()
        return super().finger(solid,k,root,along,inward,across,bends,apart)

    def frame(self, name):
        if name=='RightHand' and self.back_of is not None:
            x = -self.back_of
            y = x.orthogonal().normalized()
            return Matrix((x,y,x.cross(y))).transposed().to_quaternion()
        return super().frame(name)

    # ---- points ----
    def anchors(self):
        """Points for effects that the bones do not know (render.py): her eyes, her arms as they are drawn, and the mouth of the scabbard, metres."""
        q, root = self.frame('Head'), self.position('Head')
        near = -1 if (q@X).x>=0 else 1
        eye = lambda side: root+q@(self.skull+skin(.72*side,6.4,.3))
        aside = min(1,abs((q@Y).y))
        at, turn = self.sheath
        arms = {name+side[0]:self.arms_now[side][k]/1000 for side in SIDES for name,k in (('elbow',1),('hand',2))}
        return dict(eyes=((eye(1)+eye(-1))*.5).lerp(eye(near),aside)/1000, scabbard=(at+turn@V((GUARD+.4,0,0)))/1000, **arms)
