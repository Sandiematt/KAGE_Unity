"""Gonryu's models and costume: a guardian as broad as the gate he keeps. Shut in, he wears it: two door leaves for shoulders, a barred breast of iron boards, boards
at his hips and an iron cap, all with gold gate studs, over an ochre kosode. When the boards fall he stands bare to the belt, the kosode hanging from it by its sleeves.
In his hands the gate's own bar. Needs Blender. Millimetres, upright: +X his left, -Y ahead, +Z up.

More clip fields than moves.py has, read here:
  fallen   his boards. -1 (the default in The Shut Gate): he wears them. 0 to 1: they fall, 0 as they come loose and 1 as they lie on the deck. 2: they are gone (the default
           of every clip whose stance is 'broken'). One value, or one per exposure, eased between them. From BARE on he has thrown the kosode off his shoulders
  slide    mm the bar has run forward through his right hand. He holds it by the bound part, 17 mm behind and 25 ahead of the hand at slide 0
  hands    'both' (the default: the left hand takes the bar wherever it can reach it) or 'right'
  left     what his empty left hand does: 'fist' (the default), 'loose' or 'open'. right is the same for the other hand
  carry    'hand', or 'none' for a bar that has left his hands
  plant    1 stands the bar on the deck by its rear end, wherever the hand is
  spin     degrees the bar is turned about its own length
  behind   1 carries the bar behind his neck and not before his chest, eased
  air      1 lets the bar go through the deck's height, for a body in the air
  dies     from this source frame on his eyes are dark. wake: up to this one

How it is made. Boards are planks (plank) laid on a form given by a function, so a strap and its studs always lie on the boards under them. What never bends is modelled
once and carried along (rigid, from kasane_parts.py). Skin and cloth are painted from their own relief, as Raikon's are (domes, modelled, brush in raikon_parts.py).
"""
from math import atan2, cos, exp, hypot, pi, radians, sin, tau
import numpy as np
from mathutils import Matrix, Quaternion, Vector as V
from costume import X, Y, Z, smooth
from parts import Solid, radial
from wardrobe import SIDES, ArmorCostume, axes
from characters.kasane_parts import KasaneCostume
from characters.kuroe_parts import keyed, leaf
from characters.raikon_parts import ARM, FOLDED, RaikonCostume, Shape, catmull, domes, eased_over, exits, modelled, noise, shove
from characters.gonryu import BUTT, DEPTH, GRIP, TIP

INNER, OUTER = .34, .74         # his ink: thin lines inside him, one strong contour round the whole of him
CUFF = 14.                      # how long a vambrace is modelled; it is carried along at the length of his forearm
HAND = 1.50                     # his fists against Raikon's
BARE = .12                      # how far the boards have fallen when the kosode goes
NUMBERS = dict(fallen=-1., slide=0., spin=0., air=0., behind=0., plant=0.)
WORDS = dict(hands='both', left='fist', right='fist')


# ---- planks and studs ----------------------------------------------------------------------------------------------
def plank(solid, at, u, v, n, bevel=(.4,.4,.4), paint='iron', nu=1, nv=2, light=0., fade=.45, edge=.55, top=None):
    """A board on a form. at(u, v, n) is a place: across, up and off the form. u, v and n are its (from, to), bevel how much each loses at the edge. top gives the upper end at each u.
    It is painted lighter above and on its upper and forward edges, and darker below."""
    (u0,u1),(v0,v1),(n0,n1) = u, v, n
    bu, bv, bn = bevel
    run = [(u0,0),(u0,1),*((u0+bu+(u1-u0-2*bu)*i/nu,2) for i in range(nu+1)),(u1,1),*((u1+(u0-u1)*i/nu,0) for i in range(nu))]
    rings, tones = [], []
    ends = lambda a: (v0,top(a) if top else v1)
    steps = [(0.,1)]+[(j/nv,2) for j in range(nv+1)]+[(1.,1)]
    for j,(t,level) in enumerate(steps):
        ring = []
        for a,k in run:
            low, high = ends(a)
            z = low if j==0 else high if j==len(steps)-1 else low+bv+(high-low-2*bv)*t
            k = min(k,level)
            ring.append(at(a,z,n0 if k==0 else n1-bn if k==1 else n1))
            tones.append(light+(-.55 if k==0 else fade*(2*t-1)+((edge if j>1 else -edge) if level==1 else edge*.5 if a==u0 else -edge*.6 if a==u1 else 0) if k==1 else fade*(2*t-1)))
        rings.append(ring)
    solid.toned(lambda: solid.loft(rings,lambda i,j: paint),np.clip(np.array(tones),-1,1))


def stud(solid, p, out, r, paint='gold', flat=.62):
    """A gate stud: a round gold boss, lit from above."""
    u, v = axes(out,Z)
    stations = [(-.3,r*1.02),(.0,r*1.02),(flat*r*.45,r*.93),(flat*r*.8,r*.68),(flat*r,r*.34),(flat*r*1.04,.05)]
    if u.cross(v).dot(out)<0:
        v = -v
    middle = np.array(tuple(p))
    solid.toned(lambda: solid.profile(p,u,v,[(h,w,w) for h,w in stations],[paint]*5,n=14),
                lambda q: np.clip(((q-middle)[:,2]-.25*(q-middle)[:,1])/r*.75+.05,-1,1))


def ring_of(solid, centre, u, v, radius, width, paint, light=None):
    middle = np.array(tuple(centre))
    solid.toned(lambda: solid.cord([centre+(u*cos(tau*i/28)+v*sin(tau*i/28))*radius for i in range(28)],width,paint,loop=True),lambda q: np.clip((q-middle)[:,2]/radius*.6,-1,1))


# ---- his head ------------------------------------------------------------------------------------------------------
# height, half width, front, back: a small hard skull on a neck like a post
FACE = [(-2.0,2.6,5.4,-2.4),(-1.2,4.0,6.7,-1.0),(0,5.1,7.3,1.4),(1.6,5.8,7.35,3.8),(3.2,6.0,7.1,5.4),(4.8,5.95,6.8,6.2),(6.0,5.95,6.7,6.6),(6.9,6.1,7.6,6.8),(7.8,6.2,8.05,6.9),(8.8,6.15,7.8,6.95),
        (10.6,5.9,7.2,6.8),(12.4,5.0,6.0,5.9),(13.9,3.3,4.1,4.2),(14.8,1.2,1.6,1.7)]
NOSE = [(2.6,0),(3.1,1.2),(3.8,2.1),(4.5,1.95),(5.6,1.1),(6.6,.45),(7.4,0)]
ANGLES = [0,.09,.19,.32,.5,.72,.98,1.25,1.55,1.9,2.3,2.72,pi]
ANGLES = ANGLES+[-a for a in ANGLES[-2:0:-1]]
WHITE = [(.27,5.05),(.44,5.75),(.74,6.35),(1.14,6.95),(1.08,5.95),(.84,5.15),(.52,4.75)]


def skin(a, z, lift=0):
    """A point of his face, a radians round from the nose and z mm over the chin."""
    w, front, back = keyed(FACE,z)
    middle, deep = (front-back)/2, (front+back)/2
    nose = keyed(NOSE,z)[0]*exp(-(a/.24)**2)
    return V(((w+lift)*sin(a), -(middle+(deep+lift)*cos(a)+nose), z))


def face():
    model = Shape()
    levels = [-2,-1.2,-.4,.4,1.2,2,2.8,3.4,4.0,4.6,5.2,5.8,6.3,6.8,7.3,7.8,8.4,9.2,10.4,11.6,12.8,13.9,14.8]
    def light(q):
        a, z = np.abs(np.arctan2(q[:,0],-q[:,1])), q[:,2]
        bump = lambda a0,z0,wa,wz,h: h*np.exp(-((a-a0)/wa)**2-((z-z0)/wz)**2)
        return np.clip(-.30+bump(.0,4.4,.16,2.2,.85)+bump(.45,8.1,.6,.7,.75)+bump(.95,4.2,.34,1.0,.62)+bump(.9,2.4,.35,.9,-.35)+bump(.6,5.6,.6,.8,-.5)+bump(.3,10.8,.7,1.6,.28)+bump(1.5,6.5,.3,2.2,.2),-1,1)
    model.toned(lambda: model.loft([[skin(a,z) for a in ANGLES] for z in levels],lambda i,j: 'face'),light)
    # An ear.
    for side in (-1,1):
        at = skin(1.62*side,5.2,.1)
        model.toned(lambda: model.profile(at,Y,Z,[(-.6*side,1.3,1.9),(.55*side,1.45,2.1),(.9*side,.9,1.5)] if side>0 else [(.6,1.3,1.9),(-.55,1.45,2.1),(-.9,.9,1.5)],['face','face'],n=12),.1)
    eyes = Solid()
    for side in (-1,1):
        start, middle = len(eyes.vertices), [sum(v)/len(WHITE) for v in zip(*WHITE)]
        eyes.vertices += [skin(a*side,z,.2) for a,z in WHITE+[middle]]
        for i in range(len(WHITE)):
            eyes.faces.append((start+i,start+(i+1)%len(WHITE),start+len(WHITE)))
            eyes.colors.append('white')
    return model, eyes


def lock(solid, path, wide, across, light=0., thick=.5, paint='hair'):
    """A tuft of his beard: dark at the root, light toward the point, one half of it in shade."""
    path = smooth(path)
    n = len(path)
    ink = len(solid.vertices)
    widths = [wide*keyed([(0,.72),(.3,1.),(.6,.86),(.85,.45),(1,.03)],i/(n-1))[0] for i in range(n)]
    half = np.array([.10,.45,.35,.05,-.45,-.55,-.30,-.05])
    along = np.linspace(0,1,n)[:,None]
    solid.toned(lambda: leaf(solid,path,widths,across,paint,thick),np.clip(-.45+.75*along**.8+half[None,:]*.75+light,-1,1))
    solid.marks.append((ink,len(solid.vertices),.30))


def tufts(hair, rows, seed=0):
    k = seed
    for row,(z,long,wide,count,spread) in enumerate(rows):
        for i in range(count):
            k += 1
            a = (2*i/(count-1)-1)*spread
            root = skin(a,z+max(0,abs(a)-1.0)*2.2,.25)
            end = V((3.5*sin(a*.86),-(5.9+2.9*cos(a)),root.z-long*(.86+.24*noise(k))))
            end.z = max(end.z,-9.4)
            swell = V((sin(a)*1.7,-1.5*cos(a),0))
            lock(hair,[root+(root-end).normalized()*.6,root.lerp(end,.35)+swell,root.lerp(end,.7)+swell*.7,end],wide,V((cos(a),sin(a),0)),.55*(noise(k+5)-.5)+(.06*row-.04))


def beard():
    """The part of his iron-grey beard that hangs: as broad as his jaw, held in a gold cuff, a brush below it."""
    hair = Shape()
    # What the tufts lie on.
    hair.toned(lambda: hair.loft([[V((w*sin(a),-(c+d*cos(a)),z)) for a in (tau*i/18 for i in range(18))] for z,w,d,c in ((1.6,4.9,3.0,3.4),(.4,5.4,4.2,3.6),(-1.5,5.3,4.6,4.0),(-4.6,4.6,3.8,5.0),(-7.6,3.5,3.0,5.6),(-9.0,2.9,2.6,5.8))],
                                 lambda i,j: 'hair'),-.8)
    tufts(hair,((-1.4,8.0,.92,17,1.25),(.2,9.2,.98,19,1.45)))
    cuff = V((0,-5.9,-9.4))
    hair.toned(lambda: hair.profile(cuff,X,Y,[(-1.5,3.3,2.8),(-1.35,3.65,3.1),(-.2,3.5,2.95),(.0,3.75,3.2),(1.2,3.75,3.2),(1.35,3.3,2.8)],['golddark','gold','golddark','gold','golddark'],bevel=.62),lambda q: np.clip(-q[:,1]*.12-.6+(q[:,2]+10)*.2,-1,1))
    for i in range(14):
        a = tau*i/14+.2
        root = cuff+V((2.1*sin(a),-1.7*cos(a),-1.2))
        lock(hair,[root,root+V((.8*sin(a),-.7*cos(a),-2.4)),root+V((.5*sin(a),-.5*cos(a)-.3,-5.0-1.6*noise(i+3)))],.92,V((cos(a),sin(a),0)),.4*(noise(i)-.5)+.1)
    return hair


def whiskers():
    """What stays on his face: the beard along the jaw, a moustache down past the corners of the mouth, and two hard brows."""
    hair = Shape()
    tufts(hair,((.9,4.6,.92,19,1.62),(2.3,4.2,.88,15,1.66)),90)
    for side in (-1,1):
        for a0,a1,z0,z1,w in ((.08,.86,2.55,-.8,.95),(.12,.74,2.35,-1.7,.95),(.10,.60,2.2,-2.4,.85)):
            lock(hair,[skin(a0*side,z0,.35),skin((a0*.6+a1*.4)*side,z0-.25,1.15),skin((a0*.25+a1*.75)*side,(z0+z1)/2-.2,1.45),skin(a1*side,z1-1.4,1.3)],w,V((0,0,1)),.30)
        for j in range(3):
            a0 = .16+.24*j
            lock(hair,[skin(a0*side,6.85+.55*j,.2),skin((a0+.24)*side,7.6+.6*j,.85),skin((a0+.50)*side,8.5+.7*j,.95+.2*j)],.75,V((0,0,1)),.35)
    return hair


def topknot():
    """His hair drawn back hard over the skull, and the thick knot of it bound in ochre."""
    hair = Shape()
    n = 72
    line = [(0,10.4),(.8,10.0),(1.25,8.6),(1.6,6.2),(2.1,3.4),(pi,2.4)]
    rings = []
    for t in (0,.16,.34,.52,.7,.86,1):
        ring = []
        for j in range(n):
            a = (tau*j/n+pi)%tau-pi
            low = keyed(line,abs(a))[0]
            z = low+(14.75-low)*t
            p = skin(a,z,.25+.45*sin(pi*min(1,t+.15)))
            ring.append(V((p.x,p.y,p.z+.35*t)))
        rings.append(ring)
    hair.toned(lambda: hair.loft(rings,lambda i,j: 'hair'),np.clip(np.array([[.34*(1 if j%4==0 else -1. if j%4==2 else 0)*(.6+.4*noise(j))-.42+.30*(i/6) for j in range(n)] for i in range(7)]),-1,1))
    del hair.faces[-2], hair.colors[-2]
    root, top = V((0,4.0,13.4)), V((0,5.0,16.4))
    hair.toned(lambda: hair.cord([root,root.lerp(top,.35),root.lerp(top,.7),top],[2.2,1.95,1.8,1.95],'cloth',n=14),lambda q: np.clip(.5*np.sin(q[:,2]*5),-1,1))
    # The knot lies folded forward along the crown, its end cut square.
    fold = smooth([top,V((0,5.2,17.5)),V((0,3.6,18.0)),V((0,.4,17.5)),V((0,-3.0,16.5)),V((0,-5.6,15.2))])
    width = [1.6,1.7,1.75,1.75,1.7,1.6,1.5,1.4,1.3,1.15,.9]
    hair.toned(lambda: hair.cord(fold,width,'hair',n=12),-.7)
    for i in range(16):
        d = tau*i/16
        run = []
        for j,p in enumerate(fold):
            on = (fold[min(len(fold)-1,j+1)]-fold[max(0,j-1)]).normalized()
            up = X.cross(on).normalized()
            run.append(p+(X*sin(d)+up*cos(d))*(width[j]+.18+.10*sin(j*1.3+i)))
        tip = run[-1]+(run[-1]-run[-3])*(.10+.55*noise(i+2))
        lock(hair,run[::2]+[tip],.62,X*cos(d)-Z*sin(d),.35*(noise(i*3)-.5)+(.18 if cos(d)>0 else -.25),.55)
    return hair


def brow_band():
    """The ochre cloth he has tied round his brow under the cap. The knot is behind."""
    band = Shape()
    n = 44
    high = lambda a: 9.7-1.0*cos(a)*.6
    band.toned(lambda: band.loft([[skin(tau*j/n,high(tau*j/n)+h,l) for h,l in ((-1.35,.2),(-1.2,.95),(-.1,1.25),(.15,1.0),(1.1,1.15),(1.3,.3))] for j in range(n)],lambda i,j: 'cloth',loop=True),
               np.array([[(-.5,-.1,.35,-.35,.45,-.2)[k]+.25*sin(j*2.1) for k in range(6)] for j in range(n)]))
    knot = skin(pi,high(pi),1.2)
    band.toned(lambda: band.profile(knot,X,Z,[(-.9,1.4,1.5),(.0,1.9,1.9),(.9,1.3,1.4)],['cloth','cloth'],n=12),.1)
    return band


def cap():
    """The iron cap: boards bent to a skull, two studded straps over it, and across the brow a beam like the lintel of his gate. Boards hang to jaw and neck."""
    iron = Shape()
    n = 48
    rows = [(8.7,1.6),(9.9,1.95),(11.4,2.0),(12.9,2.0),(14.0,1.9),(14.75,1.9)]
    rings = [[skin(tau*j/n,min(z,14.75),l) for j in range(n)] for z,l in rows]
    rings.append([V((1.1*sin(tau*j/n),-1.1*cos(tau*j/n)+.4,17.0)) for j in range(n)])
    rings[-2] = [V((p.x*1.05,p.y*1.05,16.1)) for p in rings[-2]]
    groove = lambda j: -.75 if j%6==0 else .30 if j%6==1 else .05
    iron.toned(lambda: iron.loft(rings,lambda i,j: 'iron'),np.array([[groove(j)-.25+.12*i for j in range(n)] for i in range(len(rings))]))
    # Two straps cross on the crown.
    def dome(a, t, lift):
        """t: 0 at the brow, 1 on the crown."""
        i = t*(len(rings)-1)
        k = min(len(rings)-2,int(i))
        j = (a/tau*n)%n
        j0 = int(j)%n
        near = lambda r: r[j0].lerp(r[(j0+1)%n],j-int(j))
        p = near(rings[k]).lerp(near(rings[k+1]),i-k)
        c = V((0,0,9.5))
        return p+(p-c).normalized()*lift
    for a in (0,pi/2):
        for way in (0,pi):
            strip = []
            for i in range(9):
                t = min(1,i/8)
                p = dome(a+way,t,.1)
                side = V((cos(a+way),sin(a+way),0))
                out = (p-V((0,0,9.5))).normalized()
                strip.append([p-side*1.25,p-side*1.1+out*.55,p+side*1.1+out*.55,p+side*1.25])
            iron.toned(lambda: iron.loft(strip,lambda i,j: 'ironlit'),np.array([[-.5,.25,-.05,-.6]]*9))
            for t in (.34,.62):
                p = dome(a+way,t,.55)
                stud(iron,p,(p-V((0,0,9.5))).normalized(),.72)
    stud(iron,V((0,.4,17.2)),Z,1.35)
    # The lintel over his eyes: one straight beam, thick, that stands out past the temples.
    flat = lambda u,v,m: V((u,-(9.2-.030*u*u+m),v))
    plank(iron,flat,(-7.9,7.9),(7.9,10.5),(-3.2,1.0),(.35,.35,.4),'ironlit',nu=8,nv=1,light=.25,fade=.35)
    for u in (-6.3,-3.15,0,3.15,6.3):
        stud(iron,flat(u,9.2,.95),V((.06*u,-1,0)).normalized(),.86)
    # Boards at the cheeks and round the neck.
    for side in (-1,1):
        for k,(a0,a1,low) in enumerate(((1.38,1.80,.4),(1.84,2.24,-1.8),(2.28,2.68,-2.8),(2.72,3.12,-3.0))):
            hang = lambda a,z,m: skin(a*side,10.0,1.55+m+(10.0-z)*.17)+Z*(z-10.0)
            plank(iron,hang,(a0,a1),(low,10.2),(0,1.0),(.05,.4,.4),'iron',nu=2,nv=3,light=.12*(noise(k+3)-.5))
            plank(iron,hang,(a0,a1),(low+1.0,low+2.5),(.9,1.45),(.03,.2,.25),'ironlit',nu=2,nv=1)
            stud(iron,hang((a0+a1)/2,low+1.75,1.4),(hang((a0+a1)/2,low+1.75,2)-hang((a0+a1)/2,low+1.75,1)).normalized(),.74)
    return iron


# ---- the boards ----------------------------------------------------------------------------------------------------
LEAF = (12.4,10.2,-20.2)           # half the breadth of a shoulder leaf, and where it begins and ends


def shoulder_leaf(ring=True):
    """A leaf of the gate for a shoulder: four iron boards under two studded straps, hinged in gold at the top, a ring to knock with in the middle. x across, z up, outward -Y."""
    half, high, low = LEAF
    door = Shape()
    form = lambda u,v,m: V((u,.028*u*u+.010*(v+4)**2*.35-m,v))
    # The frame behind the boards shows as their edge.
    plank(door,form,(-half,half),(low,high),(-.2,.9),(.3,.3,.3),'irondark',nu=8,nv=4,light=-.2)
    wide = 2*half/4
    for i in range(4):
        u = -half+.35+i*(2*half-.7)/4
        plank(door,form,(u+.10,u+(2*half-.7)/4-.10),(low+.35+.5*noise(i),high-.35),(.6,1.75),(.35,.35,.45),'iron',nu=2,nv=5,light=.16*(noise(i+4)-.5),fade=.38)
        # The grain the hammer has left.
        for j in range(3):
            z, x = low+4+noise(i*7+j)*20, u+1.2+noise(i*5+j*3)*2.6
            door.drawn(0,lambda: plank(door,form,(x-.13,x+.13),(z-1.6-1.5*noise(j+i),min(high-1,z+1.6)),(1.7,1.83),(.05,.3,.05),'ironlit',nv=1,light=.1,fade=.1,edge=.1))
    for z in (3.6,-13.0):
        plank(door,form,(-half-.35,half+.35),(z-1.9,z+1.9),(1.5,2.55),(.35,.35,.4),'ironlit',nu=8,nv=1,light=-.12,fade=.30)
        for u in (-9.3,-3.1,3.1,9.3):
            stud(door,form(u,z,2.5),(V((-.056*u,-1,0))).normalized(),1.36)
    # Gold on the hinge edge and at the corners.
    plank(door,form,(-half-.5,half+.5),(high-1.2,high+.7),(-.5,2.3),(.35,.3,.4),'gold',nu=8,nv=1,light=-.15,fade=.45)
    plank(door,form,(-half-.45,half+.45),(low-.5,low+1.25),(-.4,2.2),(.35,.3,.4),'gold',nu=8,nv=1,light=-.25,fade=.45)
    inner = lambda u,v,m: form(-u,v,-.1-m)
    for i in range(4):
        u = -half+.5+i*(2*half-1)/4
        plank(door,inner,(u+.1,u+(2*half-1)/4-.1),(low+.5,high-.5),(-.2,.7),(.3,.3,.3),'wood',nu=2,nv=3,light=.22*(noise(i+9)-.5)-.1,fade=.3)
    for z in (3.6,-13.0):
        plank(door,inner,(-half+.4,half-.4),(z-1.4,z+1.4),(.5,1.3),(.3,.3,.3),'ironlit',nu=8,nv=1,fade=.3)
    if ring:
        at = form(0,-3.1,1.7)
        door.toned(lambda: door.profile(at,X,Z,[(-.2,3.9,3.9),(.5,3.9,3.9),(.8,3.4,3.4),(.85,2.5,2.5),(1.6,2.3,2.3),(2.3,1.6,1.6),(2.6,.5,.5)],['ironlit','ironlit','irondark','gold','gold','gold'],n=24),
                   lambda q: np.clip((q[:,2]+3.1)*.24,-1,1))
        ring_of(door,at+V((0,-1.7,-3.3)),X,Z,3.5,.66,'gold')
    return door


CHEST = (14.4,11.8,11.4)          # the breast: half its breadth, how far it stands ahead and behind


def shell(u, v, m):
    """A place on the iron breast: u degrees round from ahead, v mm over the middle of it, m mm off it. It is as square as a chest of planks."""
    a = radians(u)
    s, c = sin(a), cos(a)
    grow = keyed([(-13,.86),(-9,.93),(-3,1.0),(3,1.0),(8,.93),(12,.78)],v)[0]
    wide, front, back = (d*grow+m for d in CHEST)
    e = .60
    return V((wide*abs(s)**e*(1 if s>0 else -1), -(front if c>0 else back)*abs(c)**e*(1 if c>0 else -1), v))


def brink(u):
    """How high the breast goes there: to the collar ahead, cut out under the arms, high behind."""
    return keyed([(0,8.6),(38,9.2),(54,7.6),(68,2.6),(92,.6),(116,3.2),(132,9.2),(180,10.4)],abs(u))[0]


def breast_half(side):
    """One leaf of the breast, from the middle of his chest round to his spine: upright boards, two straps with studs. The near one carries the small bar that shuts them."""
    iron = Shape()
    edges = [1.2,23,45,66,90,114,136,158,178.8]
    for k,(a,b) in enumerate(zip(edges,edges[1:])):
        run = sorted((a*side,b*side))
        plank(iron,shell,(run[0]+.8,run[1]-.8),(-12.6,8),(-.6,1.15),(1.4,.4,.45),'iron',nu=3,nv=5,light=.16*(noise(k+side*3)-.5),fade=.42,top=brink)
    for v,high in ((-10.6,1.55),(1.0,1.5)):
        for a,b in zip(edges,edges[1:]):
            run = sorted((a*side,b*side))
            if v>0 and 60<(a+b)/2<120:
                continue
            plank(iron,shell,(run[0]-.2,run[1]+.2),(v-high,v+high),(.9,1.95),(.6,.3,.35),'ironlit',nu=3,nv=1,light=-.10,fade=.3)
            u = side*(a+b)/2
            stud(iron,shell(u,v,1.9),(shell(u,v,3)-shell(u,v,1)).normalized(),1.18)
    # The upper rim is gold.
    rim = [(shell(side*u,brink(side*u)-.15,.2),(shell(side*u,brink(side*u),3)-shell(side*u,brink(side*u),1)).normalized()) for u in np.linspace(1.2,178.8,50)]
    iron.toned(lambda: iron.loft([[p-o*.5-Z*.5,p+o*1.35-Z*.5,p+o*1.35+Z*.35,p-o*.5+Z*.45] for p,o in rim],lambda i,j: 'gold'),np.array([[-.4,-.1,.5,.2]]*50))
    # Two iron braces over the shoulders.
    q = lambda t: V((side*(9.4+.6*sin(pi*t)),-10.6+20.8*t,8.0+3.0*sin(pi*t)**.8))
    strip = []
    for i in range(13):
        t = i/12
        p, on = q(t), (q(min(1,t+.05))-q(max(0,t-.05))).normalized()
        out = X.cross(on)*(1 if X.cross(on).z>0 or i in (0,12) and X.cross(on).dot(p)>0 else -1)
        strip.append([p-X*2.1,p-X*1.8+out*.9,p+X*1.8+out*.9,p+X*2.1])
    iron.toned(lambda: iron.loft(strip,lambda i,j: 'ironlit'),np.array([[-.4,.25,.0,-.5]]*13))
    if side<0:
        # The bar that shuts them: dark wood in two gold staples, and between them the barred ring of the Order.
        flat = lambda u,v,m: V((u,-(12.5-.022*u*u+m),v))
        plank(iron,flat,(-9.6,9.6),(-6.6,-3.5),(.2,2.6),(.4,.4,.5),'wood',nu=6,nv=1,light=.1,fade=.4)
        for u in (-6.6,6.6):
            plank(iron,flat,(u-1.25,u+1.25),(-7.6,-2.5),(.3,3.4),(.3,.35,.45),'gold',nu=1,nv=2,fade=.5)
    return iron


def hip_board(wide, long, studs=2):
    """A board that hangs from the belt. x across, z down from its hinge, outward -Y."""
    iron = Shape()
    form = lambda u,v,m: V((u,.018*u*u-m,v))
    half = wide/2
    plank(iron,form,(-half,half),(-long,0),(-.4,.55),(.3,.3,.3),'irondark',nu=4,nv=3,light=-.2)
    inner = lambda u,v,m: form(-u,v,-.3-m)
    plank(iron,inner,(-half+.3,half-.3),(-long+.4,-.2),(-.2,.5),(.3,.3,.3),'wood',nu=4,nv=3,light=-.1,fade=.35)
    count = 2 if wide<10 else 3
    for i in range(count):
        a, b = -half+.25+i*(wide-.5)/count, -half+.25+(i+1)*(wide-.5)/count
        plank(iron,form,(a+.1,b-.1),(-long+.3,-.2),(.3,1.35),(.35,.35,.45),'iron',nu=1,nv=4,light=.18*(noise(i+wide)-.5),fade=.42)
    plank(iron,form,(-half-.2,half+.2),(-long+2.3,-long+5.1),(1.1,1.95),(.3,.3,.35),'ironlit',nu=4,nv=1,light=-.1,fade=.3)
    for i in range(studs):
        u = (i+.5)/studs*wide-half
        stud(iron,form(u,-long+3.7,1.9),(V((-.036*u,-1,0))).normalized(),1.12)
    plank(iron,form,(-half-.25,half+.25),(-long-.45,-long+1.0),(-.5,1.75),(.3,.25,.35),'gold',nu=4,nv=1,light=-.2,fade=.4)
    return iron


# The boards at his hips: degrees round from ahead (his right, the near side, is below 0), breadth, length.
HIPS = dict(front=(-15,10.6,16.5), far=(33,10.2,15.6), side=(-64,11.6,18.2), other=(86,11.4,17.4), back=(-122,11.0,17.0), rear=(150,11.0,16.4))


def greave(r, long):
    """Iron boards round the shin, and two straps. The origin is the knee: x to the outside, y back, z up."""
    iron = Shape()
    size = [(.0,1.02),(-.14,1.10),(-.38,1.06),(-.62,.84),(-.86,.74),(-1.0,.78)]
    def form(u, v, m):
        a, w = radians(u), r*keyed(sorted((s,k) for s,k in size),v/long)[0]+m
        return V((w*sin(a),-w*1.06*cos(a)+max(0,-cos(a))*w*.10,v))
    for k in range(8):
        a = -22.5+45*k
        plank(iron,form,(a+1.6,a+43.4),(-long*.99,-long*.05),(-.6,.8),(3,.4,.4),'iron',nu=2,nv=7,light=.2*(noise(k+2)-.5),fade=.35)
    for v in (-.22,-.82):
        for k in range(8):
            a = -22.5+45*k
            plank(iron,form,(a-.5,a+45.5),(v*long-1.35,v*long+1.35),(.6,1.45),(1.5,.3,.3),'ironlit',nu=2,nv=1,light=-.08,fade=.3)
            u = a+22.5
            stud(iron,form(u,v*long,1.4),(form(u,v*long,3)-form(u,v*long,1)).normalized(),.88)
    return iron


def vambrace(r, long):
    """Iron boards round the forearm between two studded straps. The origin is the elbow, z runs to the wrist."""
    iron = Shape()
    size = [(0,.98),(.12,1.10),(.4,1.02),(.75,.82),(1,.78)]
    def form(u, v, m):
        a, w = radians(u), r*keyed(size,v/long)[0]+m
        return V((w*sin(a),-w*cos(a),v))
    for k in range(6):
        a = 60*k
        plank(iron,form,(a+2,a+58),(.2,long),(-.6,.7),(4,.4,.4),'iron',nu=3,nv=4,light=.2*(noise(k+9)-.5),fade=-.35)
    for v in (.17,.86):
        for k in range(6):
            a = 60*k
            plank(iron,form,(a-.5,a+60.5),(v*long-1.25,v*long+1.25),(.5,1.3),(2,.3,.3),'ironlit',nu=3,nv=1,light=-.05,fade=-.3)
            stud(iron,form(a+30,v*long,1.25),(form(a+30,v*long,3)-form(a+30,v*long,1)).normalized(),.92)
    return iron


def boot():
    """A broad boot under iron, for a man who does not step back. The origin is his ankle."""
    shoe = Shape()
    n = 30
    def ring(z, wide, ahead, behind, square=2.7):
        out = []
        for j in range(n):
            a = tau*j/n
            s, c = sin(a), cos(a)
            k = (abs(s)**square+abs(c)**square)**(-1/square)
            w = wide*(1+.10*max(0,c))
            out.append(V((w*s*k,-(ahead if c>0 else behind)*c*k,z)))
        return out
    shoe.toned(lambda: shoe.loft([ring(-5.5,4.7,12.6,5.2),ring(-5.3,5.0,12.9,5.4),ring(-4.2,5.0,12.9,5.4),ring(-4.0,4.7,12.5,5.1)],lambda i,j: 'sole'),-.1)
    shoe.toned(lambda: shoe.loft([ring(-4.1,4.65,12.1,5.0),ring(-2.9,4.6,12.0,5.0),ring(-1.7,4.4,10.4,4.8),ring(-.5,4.2,7.4,4.6),ring(.9,4.0,5.2,4.4),ring(2.4,3.9,4.4,4.2),ring(3.4,3.6,4.0,3.9)],lambda i,j: 'irondark'),
               lambda q: np.clip(.14*q[:,2]+.35+.25*np.cos(np.arctan2(q[:,0],-q[:,1])*4),-1,1))
    # Three boards run over the foot to the toe, and a strap holds them.
    line = [(-3.9,12.75),(-2.7,12.55),(-1.5,10.6),(-.3,8.0),(1.0,5.7)]
    def form(u, v, m):
        z, y = (np.interp(v,range(5),[p[k] for p in line]) for k in (0,1))
        a = u/4.9
        return V((u*(1.02-.02*v),-(y+.45*m)*(1-.10*a*a),z-1.5*a*a*(.4+.15*v)+m*.85))
    for i in range(3):
        a = -4.7+i*3.13
        plank(shoe,form,(a+.08,a+3.05),(.05,3.95),(-.8,.55),(.25,.10,.3),'iron',nu=3,nv=8,light=.10-.10*abs(i-1),fade=.30)
    plank(shoe,form,(-4.95,4.95),(1.75,2.75),(.4,1.25),(.3,.12,.3),'ironlit',nu=9,nv=2,fade=.3)
    for u in (-3.5,0,3.5):
        p = form(u,2.25,1.2)
        stud(shoe,p,(form(u,2.25,3)-p).normalized(),.86)
    return shoe


# ---- the bar -------------------------------------------------------------------------------------------------------
DEEP, TALL = 3.1, 3.9          # half the section of the timber


def gate_bar():
    """The gate's own bar: one squared timber, iron-shod at both ends, banded and studded. Where he holds it, it is cut down round and bound with ochre cord. +X from his right hand."""
    bar = Shape()
    def box(x0, x1, deep, tall, paint, cut=.62, wash=None, steps=1):
        """A length of it with bevelled edges."""
        ring = lambda x,k: [V((x,y*k,z*k)) for y,z in ((deep-cut,-tall),(deep,-tall+cut),(deep,tall-cut),(deep-cut,tall),(-deep+cut,tall),(-deep,tall-cut),(-deep,-tall+cut),(-deep+cut,-tall))]
        xs = [(x0,.93),(x0+.35,1)]+[(x0+.35+(x1-x0-.7)*i/steps,1) for i in range(1,steps)]+[(x1-.35,1),(x1,.93)]
        face_ = np.array([-.75,-.35,.10,.75,.55,.05,-.30,-.75])
        bar.toned(lambda: bar.loft([ring(x,k) for x,k in xs],lambda i,j: paint),np.array([[f+(wash(i) if wash else 0) for f in face_] for i in range(len(xs))]).clip(-1,1))
    front, rear = GRIP[1], GRIP[0]
    box(front,TIP,DEEP,TALL,'wood',steps=10,wash=lambda i: .10*sin(i*2.3))
    box(BUTT,rear,DEEP,TALL,'wood',steps=5,wash=lambda i: .10*sin(i*1.7+1))
    # The grain of the timber on both faces, and the notches the gate has worn in it.
    for side in (-1,1):
        for x0,x1 in ((front+1.4,TIP-9),(BUTT+8,rear-1.4)):
            for k in range(round((x1-x0)/3.1)):
                a = x0+noise(k*3+x0)*(x1-x0-7)
                z = (noise(k*5+x1)-.5)*5.4
                long = 4+7*noise(k*7+side)
                bar.drawn(0,lambda: bar.toned(lambda: bar.loft([[V((min(x1,a+long*t),side*(DEEP+.03),z+.35*sin(t*5+k)-w)),V((min(x1,a+long*t),side*(DEEP+.10),z+.35*sin(t*5+k))),V((min(x1,a+long*t),side*(DEEP+.03),z+.35*sin(t*5+k)+w))] for t,w in ((0,.03),(.3,.15),(.7,.13),(1,.03))],
                                                                       lambda i,j: 'wood'),-.85 if k%3 else .55))
    # The grip.
    bar.profile(V(),Y,Z,[(rear-.5,2.6,2.9),(rear+.8,1.95,2.05),(front-.8,1.95,2.05),(front+.5,2.6,2.9)],['wood']*3,n=16)
    turns = round((front-rear-3)/1.55)
    for i in range(turns):
        x = rear+1.6+i*1.55
        bar.toned(lambda: bar.profile(V(),Y,Z,[(x,1.95,2.05),(x+.2,2.16,2.26),(x+1.3,2.16,2.26),(x+1.5,1.95,2.05)],['cloth']*3,n=14),lambda q: np.clip(q[:,2]*.36+(.0 if i%2 else -.16),-1,1))
    # Iron: a shoe on each end, bands along the timber, gold studs on every face one can see.
    def studs(x, r, rows=(0,)):
        for z in rows:
            for side in (-1,1):
                stud(bar,V((x,side*(DEEP+.55),z)),Y*side,r)
    for x0,x1 in ((TIP-9.5,TIP+.5),(BUTT-.5,BUTT+7.5)):
        box(x0,x1,DEEP+.55,TALL+.55,'iron',steps=2)
        inner = x0+1.2 if x0>0 else x1-1.2
        box(inner-1.2,inner+1.2,DEEP+.95,TALL+.95,'ironlit')
        for x in ((x0+4.7,x0+7.7) if x0>0 else (x1-3.9,x1-6.2)):
            studs(x,1.15,(-2.1,2.1))
    for x in (front+1.6,front+16.5,front+32.5,rear-1.6):
        box(x-1.6,x+1.6,DEEP+.5,TALL+.5,'iron')
        studs(x,1.2,(-1.9,1.9))
    # A square iron nail through the end, and the ring by which two men used to draw it.
    for x in (front+24.5,):
        bar.toned(lambda: bar.profile(V((x,-DEEP-.1,0)),X,Z,[(-.2,2.0,2.0),(.5,2.0,2.0),(1.3,1.2,1.2)],['golddark','gold'],n=16),lambda q: np.clip(q[:,2]*.4,-1,1))
        ring_of(bar,V((x,-DEEP-1.5,-2.6)),X,Z,2.9,.55,'ironlit')
    return bar


# ---- his body ------------------------------------------------------------------------------------------------------
RISES = [0,7.0,14.5,23,27.5,31,33]         # how high the sections of his trunk are over the first, mm
TORSO = [(37,25.6,7.6,5.4,-10,2.7),(28,29.4,6.4,2.4,-14,1.6),                                                             # the breast
         (11.5,19.2,2.3,1.9,0,1.25),(12,15.6,2.45,1.9,0,1.35),(12,11.8,2.5,2.0,0,1.35),(11,7.6,2.3,2.8,0,1.15),            # the belly
         (66,20.8,3.5,1.6,-34,1.5),(60,18.0,3.4,1.5,-34,1.5),(54,15.4,3.0,1.4,-34,1.3),                                   # the ribs under his arm
         (42,10.6,3.9,6.6,14,1.5),(26,14.4,2.0,6.6,6,1.0),(92,21.5,4.9,9.8,10,2.2),(108,10.6,5.2,7.4,0,1.3),               # his side and the broad back
         (150,26.4,5.8,5.8,0,1.6),(166,13.4,2.2,11.6,0,1.6),(128,19.0,5.2,8.2,-14,1.4)]
SKIRT = 14          # cords of the kosode under the belt


class GonryuCostume(KasaneCostume):
    legs, shins, torso, kicks = 1.26, 1.12, 1.14, None

    def __init__(self, rig, body, emission, who):
        self.outer, self.hand_axes, self.fields = {}, {}, None
        ArmorCostume.__init__(self,rig,body,emission,who)
        self.dye = dict(red='ironlit',plate='iron',rose='skin',knuckle='skin',glovelit='skin')      # what Raikon's hand is painted with
        for name,index in self.paint.items():
            if name in DEPTH:
                RaikonCostume.brush(self.materials[index],who['paint'][name],*DEPTH[name])
        for name,model in (('Mask',face()[0]),('Right boot',boot()),('Left boot',boot())):
            ob = self.parts[name]
            ob.data.polygons.foreach_set('use_smooth',[True]*len(ob.data.polygons))
            ob.data.set_sharp_from_angle(angle=radians(40))
            ob.modifiers['Ink contour'].thickness = -INNER*self.ink
            self.wash(ob,model.tones)
            self.share(ob,model.ink)
        self.models, self.casts, self.caught = {}, {}, None
        self.weights, self.sheets, self.steel, self.scabbard_way, self.corners = {}, {}, None, None, None
        self.line = np.array([(x,0,z) for x in np.linspace(BUTT,TIP,46) for z in (-TALL,TALL)])
        # Every loose board: how it is made, and its corners for the fall.
        self.make = {'Right leaf':shoulder_leaf, 'Left leaf':shoulder_leaf, 'Right breast':lambda: breast_half(-1), 'Left breast':lambda: breast_half(1), 'Cap':cap,
                     **{'Hip '+n:(lambda n=n: hip_board(*HIPS[n][1:])) for n in HIPS}}

    # ---- meshes ----
    def mesh(self, name, parent, vertices, faces, colors, line):
        """With the paints it uses and the ink alone, as Kasane's."""
        new = name not in self.parts
        ob = RaikonCostume.mesh(self,name,parent,vertices,faces,colors,line)
        if new:
            data = ob.data
            slots = np.empty(len(data.polygons),int)
            data.polygons.foreach_get('material_index',slots)
            used = sorted(set(slots.tolist()))
            data.materials.clear()
            for i in used:
                data.materials.append(self.materials[i])
            data.materials.append(self.materials[-1])
            data.polygons.foreach_set('material_index',np.array([used.index(i) for i in slots.tolist()]))
            data.update()
            if line and 'boot' not in name:
                ob.modifiers['Ink contour'].show_viewport = False
        return ob

    def articulated(self, name, parent, solid, line=INNER):
        points = np.array([tuple(v) for v in solid.vertices])
        if name.endswith((' grip',' fist',' palm',' loose',' hand plate')):
            c = np.array(tuple(self.arms_now[name.split()[0]][2]))
            points = c+(points-c)*HAND
        return self.lay(name,parent,points,solid,line)

    def rigid(self, name, parent, make, origin, turn, line=INNER):
        new = name not in self.parts
        made = []
        def once():
            made.append(make())
            return made[0]
        ob = super().rigid(name,parent,once,origin,turn,line)
        if new:
            self.wash(ob,getattr(made[0],'tones',None))
        ob.hide_render = False
        return ob

    def painted(self, name, parent, rings, paint, wash):
        """A skin over rings of points, painted by its relief."""
        if name not in self.models:
            model = self.models[name] = Shape()
            model.toned(lambda: model.loft([[V(p) for p in ring] for ring in rings],paint if callable(paint) else lambda i,j: paint),wash)
        ob = self.lay(name,parent,self.on_deck(np.asarray(rings,float).reshape(-1,3).copy(),.6),self.models[name])
        ob.hide_render = False
        return ob

    # ---- fields ----
    def snapshot(self):
        return RaikonCostume.snapshot(self)

    def settle_fields(self, frame):
        broken = self.clip.get('stance')=='broken'
        self.fields = {name:float(self.read(self.clip,name,2. if name=='fallen' and broken else default,frame)) for name,default in NUMBERS.items()}
        self.fields.update({name:self.read(self.clip,name,default,frame) for name,default in WORDS.items()})
        self.fields['roll'] = 0.

    # ---- a drawing ----
    def step(self, frame, travel, cuffs, draw):
        hip = self.position('Hips')
        speed, spin = self.advance(hip+travel,self.frame('Hips')@X)
        self.now = frame
        self.settle_fields(frame)
        self.strength = self.blow(frame)*.5
        self.fallen = self.fields['fallen']
        self.bare = self.fallen>=BARE
        self.stack = self.sections()
        self.legs_now = {side:[self.position(side+n) for n in ('UpLeg','Leg','Foot')] for side in SIDES}
        self.boards = self.places()
        self.skirt(frame,travel,speed,spin,draw)
        self.trails(frame,travel,speed,spin,draw)
        self.arms_now = self.reach_arms(frame) if draw else {side:(self.position(side+'Arm'),self.position(side+'ForeArm'),self.grip(side),None) for side in SIDES}
        if not draw:
            return
        self.trunk()
        self.belts()
        for side in SIDES:
            self.leg(side)
            self.arm(side)
        self.crown()
        self.wear_boards(hip)
        for name,bone in (('Mask','Head'),('Right boot','RightFoot'),('Left boot','LeftFoot')):
            self.contour(name,self.frame(bone).inverted()@X)
        for key,ob in self.outer.items():
            ob.hide_render = self.parts[key[:-8]].hide_render
        held, ob = self.held[0], self.parts['Held weapon']
        hull = ob.modifiers['Ink contour']
        if not hull.vertex_group:
            self.share(ob,held.solid.ink)
            self.wash(ob,held.solid.tones)
            ob.data.polygons.foreach_set('use_smooth',[True]*len(ob.data.polygons))
            ob.data.set_sharp_from_angle(angle=radians(30))
        hull.thickness = -.42*self.ink
        self.contour('Held weapon',self.turn_now.transposed()@X)
        self.outer['Held weapon contour'].hide_render = ob.hide_render = held.at=='none'
        q = self.frame('Head')
        self.eyes.hide_render = not self.clip.get('wake',-1e9)<=frame<self.clip.get('dies',1e9)
        self.eye_facing = (q@Y).x>-.3
        near = -1 if (q@X).x>=0 else 1
        self.eye = (self.position('Head')+q@(self.skull+skin(.72*near,5.8)))*.001

    # ---- trunk ----
    def sections(self):
        hips, low, mid, high = (self.frame(n) for n in ('Hips','Spine','Spine1','Spine2'))
        a, b, c, d, neck = (self.position(n) for n in ('Hips','Spine','Spine1','Spine2','Neck'))
        # Centre, frame, half width, front, back: a barrel that opens into a chest like a gate.
        return [(a+hips@V((0,0,-1.5)),hips,9.8,8.6,9.0), (a.lerp(b,.75),low,9.4,8.8,8.4), (c,mid,10.9,9.4,9.0),
                (d,high,13.8,10.8,10.4), (d.lerp(neck,.5),high,14.4,10.4,11.0), (d.lerp(neck,.86),high,10.8,7.4,9.8),
                (neck+high@V((0,0,1.0)),high,6.0,5.4,6.4)]

    def trunk(self):
        columns, rows = 120, 84
        k = np.linspace(0,6,rows)
        if 'trunk' not in self.weights:
            up, deg = np.interp(k,range(7),RISES)[:,None], np.arange(columns)[None,:]*360/columns
            round_ = np.interp(k,range(7),(9.4,9.0,9.4,11.2,11.4,8.6,6.0))[:,None]*tau/360
            high = np.zeros((rows,columns))
            for sign in (1,-1):
                x = ((sign*deg+180)%360-180)
                for form in TORSO:
                    high = np.maximum(high,domes((x-form[0])*round_,form[1]-up,[(0,0,*form[2:])]))
            high = eased_over(high,3)
            self.weights['trunk'] = high, modelled(high,1.2,.42,1.5)-.10
            # The kosode: two edges crossed over his breast, and folds that pull to the belt.
            cloth = domes(deg*.2,(33-up),[(d*.2,at,1.5,b,turn,h) for d,at,b,turn,h in ((20,20,8,22,.8),(48,18,9,10,.9),(80,16,9,4,.8),(112,18,9,-6,.8),(150,16,10,-4,.8),(188,16,10,4,.8),(226,18,9,8,.8),(262,16,9,-4,.8),(300,18,9,-10,.9),(336,20,8,-22,.8))],72.)
            cloth = eased_over(cloth,4)
            self.weights['robe'] = cloth, modelled(cloth,.6,.42,1.5)-.12
        if self.bare:
            high, wash = self.weights['trunk']
            self.painted('Trunk','Spine1',[self.wall([k[i]],np.arange(columns)*360/columns,high[i][None]-.4)[0] for i in range(rows)],'skin',wash)
            self.harness()
        else:
            high, wash = self.weights['robe']
            self.painted('Robe','Spine1',[self.wall([k[i]],np.arange(columns)*360/columns,high[i][None]-.2)[0] for i in range(rows)],'cloth',wash)
        for name,shown in (('Trunk',self.bare),('Harness',self.bare),('Robe',not self.bare)):
            if name in self.parts:
                self.parts[name].hide_render = not shown
        # A neck like a post, that runs down into the shoulders.
        neck, head, q, chest = self.position('Neck'), self.position('Head'), self.frame('Head'), self.frame('Spine2')
        top = head+q@(self.skull+V((0,1.2,2.6)))
        count = 28
        stations = [(neck-chest@Z*3.4+chest@Y*.6,8.8,6.0),(neck-chest@Z*1.2+chest@Y*.6,7.6,6.2),(neck+chest@Z*.8+chest@Y*.5,6.3,6.0),(neck.lerp(top,.5),5.5,5.6),(neck.lerp(top,.8),5.3,5.4),(top,5.2,5.2),(top+q@Z*3,4.9,5.0)]
        rings = [[c+chest@V((w*sin(a),-d*cos(a),0)) for a in (tau*j/count for j in range(count))] for c,w,d in stations]
        cords = np.array([[.55*exp(-((abs((360*j/count+180)%360-180)-(38+9*i))/15)**2)-.35 for j in range(count)] for i in range(7)])
        self.painted('Throat','Neck',[[tuple(p) for p in ring] for ring in rings],'skin',cords)

    def harness(self):
        """What is left of the gate on him: the broad strap that held the breast, burst over the near shoulder, with its studs and one splintered end."""
        strap = Shape()
        path = [(4.9,132),(5.15,100),(5.0,66),(4.45,38),(3.8,16),(3.1,-6),(2.4,-28),(1.8,-52),(1.5,-84),(1.7,-120),(2.3,-152)]
        path = [V((a,b/40,0)) for a,b in path]
        path = smooth(path)
        rings, places = [], []
        for i,p in enumerate(path):
            a, b = path[max(0,i-1)], path[min(len(path)-1,i+1)]
            lift = 1.15
            here = self.at(p.x,p.y*40,lift)
            on = (self.at(b.x,b.y*40,lift)-self.at(a.x,a.y*40,lift)).normalized()
            out = (self.at(p.x,p.y*40,lift+1)-here).normalized()
            across = out.cross(on).normalized()
            places.append((here,on,out,across))
            rings.append([here-across*2.1-out*.5,here-across*1.95+out*.55,here+across*1.95+out*.55,here+across*2.1-out*.5])
        strap.toned(lambda: strap.loft(rings,lambda i,j: 'ironlit'),np.array([[-.5,-.15,.35,.1]]*len(rings)))
        for i in range(1,len(places)-1,2):
            here,_,out,_ = places[i]
            stud(strap,here+out*.5,out,1.15)
        self.articulated('Harness','Spine1',strap)

    HUNG = .92

    def belts(self):
        """A sash as broad as a hand, umber, wound with a thick ochre cord that is tied ahead of him."""
        rows = [(.70,.3),(.74,1.5),(.98,1.9),(1.02,1.55),(1.28,2.0),(1.32,1.65),(1.58,1.95),(1.72,1.5),(1.76,.3)]
        n = 48
        self.painted('Sash','Hips',self.wall([k for k,_ in rows],np.arange(n)*360/n,np.array([[l+.10*sin(j*1.7+k*4) for j in range(n)] for k,l in rows])),'umber',np.array([[(-.5,.0,.35,-.45,.35,-.45,.4,.1,-.4)[i]+.2*sin(j*.9+i) for j in range(n)] for i in range(len(rows))]))
        cord = Shape()
        count, turns = 96, 15
        for s in range(2):
            path, wash = [], []
            for i in range(count):
                deg = 360*i/count
                here, out = self.at(1.15,deg,2.9), (self.at(1.15,deg,4)-self.at(1.15,deg,2)).normalized()
                up = (self.at(1.4,deg,2)-self.at(.9,deg,2)).normalized()
                a = tau*(turns*i/count+s/2)
                path.append(here+out*(.95*cos(a))+up*(1.0*sin(a)))
            cord.toned(lambda: cord.cord(path,1.12,'cloth',n=8,loop=True),np.tile(np.array([.1,.45,.55,.2,-.3,-.6,-.6,-.2]),(count,1)))
        here = self.at(1.15,-9,3.8)
        out = (self.at(1.15,-9,5)-self.at(1.15,-9,2)).normalized()
        up = (self.at(1.5,-9)-self.at(.8,-9)).normalized()
        on = up.cross(out)
        for lean in (-.8,.8):
            axis = (up+on*lean).normalized()
            across = out.cross(axis)
            cord.toned(lambda: cord.cord([here+out*(1.4*cos(t)+.6)+across*(2.7*sin(t))+axis*(.9*sin(2*t)) for t in (tau*i/22 for i in range(22))],1.2,'cloth',n=8,loop=True),.12)
        self.knot = here, out, up, on
        self.articulated('Cord','Hips',cord)

    # ---- cloth ----
    def capsules_of(self, travel, more=0.):
        size = self.who['limbs']['thigh']
        out = []
        for top,knee,ankle in self.legs_now.values():
            out += [(top.lerp(knee,.12)+travel,knee+travel,size+more),(knee+travel,ankle+travel,size*.72+more)]
        return out

    def skirt(self, frame, travel, speed, spin, draw):
        """The kosode under the belt. Shut in, it is the short skirt under the hip boards. Thrown off, all of it hangs there, folded over the belt and longer, with a worn hem."""
        q = self.frame('Hips')
        down, lying = self.fall()
        links = 6
        limbs = self.capsules_of(travel,1.0)
        long = 18.5 if self.bare else 17.
        chains = []
        for c in range(SKIRT):
            deg = 360*c/SKIRT
            root = self.at(self.HUNG,deg,1.4)+travel
            out = q@radial(radians(deg))
            size = long*(1+.10*sin(deg*.05+1)+(.30*max(0,-cos(radians(deg)))-.34*max(0,cos(radians(deg)))**4 if self.bare else 0))
            guide = [root]
            for i in range(links):
                t = (i+.5)/links
                gust = (.05+.3*self.strength)*(self.wave(frame,.24,c*.9-3*t)+.4*self.wave(frame,.41,c*1.7))
                aim = (down+out*(.22*(1-lying))+Y*((.10+.7*speed)*t+gust*t)+Z*(.12*spin*t)).normalized()
                guide.append(guide[-1]+aim*(size/links))
            # Off the thighs, outward.
            g = np.array([tuple(p) for p in guide])
            ways = np.tile(np.array(tuple((out-down*out.dot(down)).normalized())),(len(g),1))
            g = g+ways*exits(g,ways,limbs)[:,None]
            guide = [guide[0]]+[V(p) for p in g[1:]]
            chains.append(self.solve(f'Kosode {c}',guide,V((0,.02+.12*speed,-.06)),.34,.70,limbs,.8,leash=9))
        if not draw:
            return
        p = np.array([[tuple(v) for v in chain] for chain in chains])-np.array(tuple(travel))
        p = np.concatenate([p,p[:1]])
        fine, rows = SKIRT*6, 16
        wrap = np.concatenate([p[-3:-1],p,p[1:3]])
        if 'skirt' not in self.weights:
            w = catmull(len(wrap),(len(wrap)-1)*6+1)[12:12+fine]
            self.weights['skirt'] = w, catmull(links+1,rows)
        a, b = self.weights['skirt']
        grid = np.tensordot(b,np.tensordot(a,wrap,axes=(1,0)),axes=(1,1)).transpose(1,0,2)      # round, down
        u, v = np.arange(fine)[:,None]*360/fine, np.linspace(0,1,rows)[None,:]
        middle = np.array(tuple(self.at(self.HUNG,0).lerp(self.at(self.HUNG,180),.5)))
        way = grid-middle
        axis = np.array(tuple(q@Z))
        way = way-(way@axis)[...,None]*axis
        way /= np.maximum(1e-6,np.linalg.norm(way,axis=2,keepdims=True))
        relief = (1.15*np.sin(np.radians(u*13))+.6*np.sin(np.radians(u*21)+1.3))*np.clip(v*1.6,0,1)
        # A worn hem.
        hem = np.array([noise(i//2+3) if self.bare else 1. for i in range(fine)])
        for i in range(fine):
            if hem[i]<1:
                run, t = grid[i].copy(), np.linspace(0,(.86+.14*hem[i])*(rows-1),rows)
                grid[i] = np.stack([np.interp(t,range(rows),run[:,d]) for d in range(3)],1)
        outer = shove(grid+way*relief[...,None],self.capsules_of(V(),2.0))
        # The lining lies under the cloth, whichever way the leg has turned it.
        about = np.roll(outer,-1,0)-np.roll(outer,1,0)
        normal = np.cross(about,np.gradient(outer,axis=1))
        normal /= np.maximum(1e-6,np.linalg.norm(normal,axis=2,keepdims=True))
        normal *= 1 if (normal*way).sum(2).mean()>0 else -1
        inner = outer-normal*.8
        rings = [outer[:,j] for j in range(rows)]+[inner[:,j] for j in range(rows-1,-1,-1)]
        shade = np.clip(relief*.55+.10-.25*(1-v)-.1,-1,1)
        wash = np.concatenate([shade.T,np.full((rows,fine),-.5)])
        wash[rows-2:rows] += .3
        name = 'Kosode'
        paint = lambda i,j: 'cloth' if i<rows-3 else 'umber'
        self.painted(name,'Hips',rings,paint,wash)

    RIBBONS = ('Sleeve near','Sleeve far','Band 0','Band 1','End 0','End 1')

    def trails(self, frame, travel, speed, spin, draw):
        """What streams behind him: the two empty sleeves of the kosode, the ends of the brow band, and the two ends of the cord."""
        q, head = self.frame('Hips'), self.frame('Head')
        down, lying = self.fall()
        limbs = self.capsules_of(travel,1.6)
        knot = self.position('Head')+head@(self.skull+skin(pi,10.3,2.4))
        front = self.at(1.0,-9,4.2)
        out = (self.at(1.0,-9,5)-self.at(1.0,-9,2)).normalized()
        specs = (('Sleeve near',self.at(1.25,-112,2.6),q@radial(radians(-150)),34.,9,.55),('Sleeve far',self.at(1.25,128,2.6),q@radial(radians(158)),31.,9,.62),
                 ('Band 0',knot,head@Y,17.,7,1.15),('Band 1',knot-head@Z*.6,head@Y,13.5,7,.95),
                 ('End 0',front+out*.4,out*.3,15.,6,.05),('End 1',front+out*.4+q@X*1.4,out*.35,12.,6,.05))
        for number,(name,root,way,long,links,stream) in enumerate(specs):
            guide = [root+travel]
            back = V((way.x*.25,max(.25,way.y) if number<4 else way.y,0))
            for i in range(links):
                t = (i+.5)/links
                gust = (.16+.5*self.strength)*(self.wave(frame,.22+.03*number,number*1.7-4.2*t)+.4*self.wave(frame,.37,number-6*t))*(1 if number<4 else .3)
                aim = down*(1.0-.45*stream*t)+back*(stream*(1-.35*t)*(1-lying))+Y*(.8*speed*t)+Z*(gust*(.3+t))
                p = guide[-1]+aim.normalized()*(long/links)
                p.z = max(p.z,travel.z+1.4)
                guide.append(p)
            path = self.solve(name,guide,V((0,.03+.2*speed,-.08)),.17,.80,limbs if number not in (2,3) else (),1.2)
            if not draw:
                continue
            shown = self.bare if number<2 else True
            if not shown:
                if name in self.parts:
                    self.parts[name].hide_render = True
                continue
            path = smooth([p-travel for p in path])
            if number>=4:
                end = Shape()
                end.toned(lambda: end.cord(path,[.95]*(len(path)-1)+[.8],'cloth',n=8),np.tile(np.array([.1,.45,.5,.2,-.3,-.55,-.5,-.2]),(len(path),1)))
                axis = (path[-1]-path[-3]).normalized()
                u, v = axes(axis,X)
                end.profile(path[-1],u,v,[(-1.2,1.5,1.5),(-.4,1.7,1.7),(.6,1.5,1.5)],['gold','golddark'],n=10)
                for i in range(6):
                    a = tau*i/6
                    side = u*cos(a)+v*sin(a)
                    lock(end,[path[-1]+axis*.4+side*.5,path[-1]+axis*2.2+side*1.0,path[-1]+axis*4.4+side*1.1],.85,axis.cross(side),.2*(i%2),paint='cloth')
                self.lay(name,'Hips',self.on_deck(np.array([tuple(v) for v in end.vertices]),.6),end)
                continue
            # A band of cloth seen from the side, that opens to its end. A sleeve is broad and has a mouth.
            n = len(path)
            table = [(0,2.4),(.25,3.6),(.55,5.2),(.85,6.8),(.96,7.0),(1,6.6)] if number<2 else [(0,.7),(.3,1.35),(.8,1.75),(1,1.5)]
            rings, wash = [], []
            m = 11
            for i,p in enumerate(path):
                t = i/(n-1)
                on = (path[min(n-1,i+1)]-path[max(0,i-1)]).normalized()
                side = V((0,-on.z,on.y))
                side = side.normalized() if side.length>.2 else Z
                side = (side+X*.35).normalized()
                off = side.cross(on).normalized()
                w = keyed(table,t)[0]
                ring, tone = [], []
                for j in range(m):
                    s = 2*j/(m-1)-1
                    fold = (.16*w)*sin(s*5.5+t*3+number)+.10*w*sin(s*9-t*4)
                    ring.append(p+side*(s*w)+off*(fold+.35)-on*(.5*w*abs(s)*(.25 if number<2 else .5)*t))
                    tone.append(.75*sin(s*5.5+t*3+number+.9)-.05)
                rings.append(ring+[r-off*.7 for r in ring[::-1]])
                wash.append(tone+[-.6]*m)
            self.painted(name,'Hips' if number<2 else 'Head',[[tuple(p) for p in r] for r in rings],(lambda i,j: 'umber' if number<2 and i>=n-3 or j>=m else 'cloth') if number<2 else 'cloth',np.clip(np.array(wash),-1,1))

    # ---- legs ----
    def leg(self, side):
        """Wide ochre hakama down to the knee, gathered under it into the greave."""
        top, knee, ankle = self.legs_now[side]
        limbs, hip = self.who['limbs'], self.position('Hips')
        thigh, shin = knee-top, ankle-knee
        size, on, down = limbs['thigh'], shin.normalized(), thigh.normalized()
        columns, rows = 108, 60
        line = np.array([tuple(p) for p in (hip.lerp(top,.7)-thigh*.02,top.lerp(knee,.25),top.lerp(knee,.55),top.lerp(knee,.84),knee.lerp(knee+(on-down)*2.6,.35),knee+on*3.6)])
        line = catmull(len(line),160)@line
        far = np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(line,axis=0),axis=1))])
        path = [V(tuple(np.interp(d,far,line[:,k]) for k in range(3))) for d in np.linspace(0,far[-1],rows)]
        across = self.frame('Hips')@X
        across = (across-down*across.dot(down)).normalized()
        if 'folds' not in self.weights:
            deg, t = np.arange(columns)[None,:]*360/columns, np.linspace(0,1,rows)[:,None]
            high = eased_over(domes(deg*.10,t*36,[(d*.10,at*36,a_*1.35,b_*1.15,turn,h*.85) for d,at,a_,b_,turn,h in FOLDED],36.),7)*np.clip((1.02-t)*9,0,1)
            self.weights['folds'] = high, modelled(high,.5,.6,1.5)-.10
        high, wash = self.weights['folds']
        wide = [(0,.86),(.16,.94),(.33,1.0),(.5,1.04),(.68,1.10),(.82,1.16),(.92,1.08),(1,.76)]
        rings = []
        for i,p in enumerate(path):
            axis = (path[min(rows-1,i+1)]-path[max(0,i-1)]).normalized()
            u = (across-axis*across.dot(axis)).normalized()
            v, r = axis.cross(u), size*keyed(wide,i/(rows-1))[0]
            rings.append([p+(u*cos(a)+v*sin(a))*(r-.8+high[i,j]) for j,a in enumerate(tau*j/columns for j in range(columns))])
        self.painted(side+' hakama',side+'UpLeg',[[tuple(p) for p in r] for r in rings],'cloth',wash)
        fore = self.frame(side+'Leg')@-Y
        fore = down-on*down.dot(on) if (down-on*down.dot(on)).length>.25 else fore
        fore = (fore-on*fore.dot(on)).normalized()
        self.rigid(side+' greave',side+'Leg',lambda: greave(limbs['shin'],shin.length*.90),knee+on*1.6,((-fore).cross(-on),-fore,-on))

    # ---- arms ----
    def room(self, points):
        """How far toward the camera the bar must be held to pass outside all he wears, mm. The picture is flat, so nobody sees the hand move: only what covers what."""
        clouds = [self.wall((.4,1.2,2,3,4,4.8),range(-180,180,20),2.6).reshape(-1,3)]
        head, q = self.position('Head'), self.frame('Head')
        clouds.append(np.array([tuple(head+q@(self.skull+skin(a,z,3.0))) for z in (-4,1,6,11,15) for a in ANGLES[::3]]))
        for a,b,r in self.capsules_of(V(),1.5):
            clouds.append(np.array([tuple(a.lerp(b,t)-X*r) for t in (0,.33,.66,1)]))
        if self.fallen<0:
            for name,(at,turn) in self.boards.items():
                half, top, low = (LEAF[0],LEAF[1],LEAF[2]) if 'leaf' in name else (6,0,-17) if name.startswith('Hip') else (0,0,0)
                if half:
                    clouds.append(np.array([tuple(at+turn@V((x,-3.6,z))) for x in np.linspace(-half,half,5) for z in np.linspace(low,top,7)]))
        need = 0
        for cloth in clouds:
            aside = np.sqrt(((points[:,None,1:]-cloth[None,:,1:])**2).sum(2))
            over = (points[:,0][:,None]-cloth[None,:,0]+3.6)*np.clip(2.4-aside/3.0,0,1)
            need = max(need,over.max())
        return min(30,max(0,need))

    def reach_arms(self, frame):
        held, f = self.held[0], self.fields
        chest, scale = self.frame('Spine2'), self.rig.matrix_world.to_scale()
        out = {}
        self.turn_now = Matrix.Identity(3)
        for side in ('Right','Left'):
            sign = -1 if side=='Right' else 1
            joint, bend, hand = self.position(side+'Arm'), self.position(side+'ForeArm'), self.grip(side)
            shift = chest@V((5.6*sign,.4,1.6))
            shoulder, haft = joint+shift, None
            upper, lower = (bend-joint).length*1.20, (hand-bend).length*1.22
            # Longer arms reach as much further.
            hand = shoulder+(hand-joint)*1.12 if held.at!='hand' or side=='Left' else hand+shift*.35
            if side=='Right' and held.at=='hand':
                if f['plant']>.5:
                    f['slide'] = (.7-hand.z)/max(.5,sin(radians(held.aim)))-BUTT
                turn, lift = self.off_deck(held,hand.z,f['slide'])
                turn = turn@Matrix.Rotation(radians(f['spin']),3,'X')
                hand = hand+Z*lift
                spine = (self.line+np.array((f['slide'],0,0)))@np.array(turn).T
                before = hand.x-self.room(spine+np.array(tuple(hand)))
                hand.x = before+(self.position('Neck').x+7.5-before)*f['behind']
                self.turn_now, haft = turn, turn@X
                held.world = Matrix.LocRotScale((hand+haft*f['slide'])/1000,turn.to_quaternion(),scale)
            elif side=='Left' and f['hands']=='both' and held.at=='hand':
                right, blade = out['Right'][2], out['Right'][3]
                near, far = held.spec['hold']
                want = max(near,min(far,(hand-right).dot(blade)))
                spots = sorted((near+(far-near)*i/12 for i in range(13)),key=lambda d:abs(d-want))
                spot = next((d for d in spots if (V((0,*(right+blade*d-shoulder).yz))).length<=(upper+lower)*1.02),None)
                if spot is not None:
                    hand, haft = right+blade*spot, blade
            if haft is None:
                hand = self.beside(side,hand,16.5,12.5)
            elbow = self.bent(shoulder,bend+shift+chest@V((3*sign,0,0)),hand,upper,lower)
            if side=='Right' or haft is None:
                elbow = self.beside(side,elbow,16.5,12)
            out[side] = shoulder, elbow, hand, haft
        return out

    def arm(self, side):
        shoulder, elbow, hand, haft = self.arms_now[side]
        upper, fore = elbow-shoulder, hand-elbow
        up, low = upper.normalized(), fore.normalized()
        q = self.frame('Spine2')
        inner = low-up*low.dot(up)
        inner = inner.normalized() if inner.length>.12 else ((q@-Y)-up*(q@-Y).dot(up)).normalized()
        out = up.cross(inner).normalized()
        bend = up.lerp(low,.5).normalized()
        columns, stations = 64, [-.22+1.17*i/38 for i in range(39)]
        if 'arm' not in self.weights:
            deg, t = np.arange(columns)[None,:]*360/columns, np.array(stations)[:,None]
            high = domes(deg*.092,t*20,[(d*.092,at*20,a_*1.6,b_*1.5,turn,h*1.65) for d,at,a_,b_,turn,h in ARM],360*.092)
            self.weights['arm'] = high, modelled(high,.46,.6,1.35)-.10
            fold = domes(deg*.10,t*20,[((d%360)*.10,at*20,1.6,5.5,turn,.95) for d,at,turn in ((0,.3,30),(50,.55,24),(100,.35,-20),(150,.6,-26),(205,.3,20),(255,.55,-18),(310,.42,22))],36.)
            fold = eased_over(fold,3)
            self.weights['cuffs'] = fold, modelled(fold,.6,.6,1.6)-.10
        high, wash = self.weights['arm'] if self.bare else self.weights['cuffs']
        table = [(-.22,4.2),(0,5.5),(.3,5.3),(.6,4.8),(.95,4.2)] if self.bare else [(-.22,3.8),(0,5.0),(.3,5.2),(.55,5.7),(.75,6.5),(.88,6.9),(.95,6.9)]
        rings = []
        level = lambda axis: (inner-axis*inner.dot(axis)).normalized() if (inner-axis*inner.dot(axis)).length>.1 else inner
        for i,t in enumerate(stations):
            r = keyed(table,t)[0]
            deep = 1 if self.bare else 1-.75*min(1,max(0,(t-.45)/.3))       # its folds run out where it comes from under the leaf
            rings.append([shoulder+upper*t+(inner*cos(a)+out*sin(a))*(r+high[i,j]*deep) for j,a in enumerate(tau*j/columns for j in range(columns))])
        # The sleeve of the kosode is bagged out over the vambrace, under the leaf: the one bit of ochre above his belt while he is shut in.
        for centre,axis,r,keep in ((elbow,bend,4.0,.7),(elbow+low*2.2,low,4.2,.4),(elbow+low*4,low,3.7,.1)) if self.bare else (
                (elbow+low*.4,bend,6.9,.2),(elbow+low*2.9,low,6.9,.2),(elbow+low*4.3,low,5.0,.1)):
            v = level(axis)
            rings.append([centre+(v*cos(a)+out*sin(a))*(r+high[-1][j]*keep) for j,a in enumerate(tau*j/columns for j in range(columns))])
        wash = np.concatenate([wash,wash[-1:]*.7,wash[-1:]*.3-.2,wash[-1:]*0-.6])
        shown, other = (' arm',' sleeve') if self.bare else (' sleeve',' arm')
        self.painted(side+shown,side+'Arm',[[tuple(p) for p in r] for r in rings],'skin' if self.bare else 'cloth',wash)
        if side+other in self.parts:
            self.parts[side+other].hide_render = True
        u, v = axes(fore,out)
        long = fore.length-3.4*HAND+.4
        self.rigid(side+' vambrace',side+'ForeArm',lambda: vambrace(self.who['limbs']['forearm'],CUFF),elbow+low*1.6,(u,v,low*(max(4,long-1.6)/CUFF)))
        RaikonCostume.hand(self,side,elbow,hand,haft,low)

    # ---- head ----
    def crown(self):
        at, q = self.position('Head'), self.frame('Head')
        turn, origin = q.to_matrix(), at+q@self.skull
        # The beard hangs from the jaw and lies on whatever is under it.
        chest, gap = self.frame('Spine2'), 3.4 if self.bare or self.fallen>0 else 5.4
        jaw, tilt = V((0,-3.6,.6)), 0
        front = [(self.at(k,0),chest@-Y) for k in (2.6,3.2,3.8,4.4,5.0)]
        for tilt in range(0,58,3):
            lean = Matrix.Rotation(radians(-tilt),3,'X')
            end = origin+q@(jaw+lean@(V((0,-5.9,-13))-jaw))
            place, ahead = min(front,key=lambda f:abs((end-f[0]).dot(chest@Z)))
            if (end-place).dot(ahead)>=gap:
                break
        self.rigid('Beard','Head',beard,origin+q@(jaw-lean@jaw),turn@lean)
        self.rigid('Whiskers','Head',whiskers,origin,turn)
        self.rigid('Brow band','Head',brow_band,origin,turn)
        self.rigid('Topknot','Head',topknot,origin,turn)
        shut = self.fallen<0
        for name in ('Topknot','Brow band','Band 0','Band 1'):
            self.parts[name].hide_render = shut

    # ---- the boards on him and off him ----
    def places(self):
        """Where each board is while he wears it: its origin and its axes in the world."""
        chest, q, hip = self.frame('Spine2'), self.frame('Hips'), self.position('Hips')
        out = {}
        middle = self.position('Spine2').lerp(self.position('Spine1'),.12)+chest@V((0,-.2,3.6))
        for side in SIDES:
            out[side+' breast'] = middle, chest.to_matrix()
        head = self.frame('Head')
        out['Cap'] = self.position('Head')+head@self.skull, head.to_matrix()
        for side in SIDES:
            sign = -1 if side=='Right' else 1
            shoulder = self.position(side+'Arm')+chest@V((5.6*sign,.4,1.6))
            along = (self.position(side+'ForeArm')-self.position(side+'Arm')).normalized()
            height = chest.inverted()@along
            level = V((height.x+sign*.7,height.y,0)).normalized()
            turn = min(radians(96),max(radians(10),atan2(hypot(height.x,height.y),-height.z)*.80-radians(8)))
            down = chest@(level*sin(turn)-Z*cos(turn))
            normal = chest@V((sign*.86,-.42,.10)) if side=='Right' else chest@V((sign*.92,-.10,.10))
            normal = (normal-down*normal.dot(down)).normalized()
            up = -down
            out[side+' leaf'] = shoulder+normal*(10.2 if side=='Right' else 7.0)+up*(1.0 if side=='Right' else -.5)+(V() if side=='Right' else chest@V((0,-5.6,0))), Matrix((up.cross(normal),-normal,up)).transposed()
        # Each hip board swings out on its hinge until it lies on the leg behind it.
        limbs = self.capsules_of(V(),1.6)
        fall, lying = self.fall()
        for name,(deg,wide,long) in HIPS.items():
            root = self.at(self.HUNG+.02,deg,3.2)
            out_ = q@radial(radians(deg))
            way = (fall-out_*fall.dot(out_)).normalized()
            across = out_.cross(way).normalized()
            best = None
            for tilt in range(6,100,4):
                a = radians(tilt)
                run = way*cos(a)+out_*sin(a)
                points = np.array([tuple(root+run*(long*t)+across*(wide*.38*s)) for t in (.35,.6,.85,1.) for s in (-1,0,1)])
                deep = 0
                for p0,p1,r in limbs:
                    p0_, d = np.array(tuple(p0)), np.array(tuple(p1-p0))
                    t = np.clip(((points-p0_)@d)/max(1e-6,d@d),0,1)[:,None]
                    deep = max(deep,(r-np.linalg.norm(points-p0_-d*t,axis=1)).max())
                if best is None or deep<best[0]-.05:
                    best = deep, tilt
                if deep<=0:
                    break
            a = radians(best[1])
            run = way*cos(a)+out_*sin(a)
            normal = (out_*cos(a)-way*sin(a)).normalized()
            out['Hip '+name] = root, Matrix(((-run).cross(normal),-normal,-run)).transposed()
        return out

    # Where each board comes to lie: mm ahead of his hips (-Y), toward the camera, and which way it falls over: degrees it is turned flat, its lean, how late it starts and how high it is flung.
    LIE = {'Right leaf':(-62,-16,-82,14,.0,22), 'Left leaf':(66,9,80,-10,.03,26), 'Right breast':(40,-15,84,24,.02,10), 'Left breast':(-36,8,-80,-30,.03,13), 'Cap':(-84,-8,-70,40,.0,34),
           'Hip front':(52,-12,82,8,.06,7), 'Hip side':(-20,-20,-84,-14,.08,5), 'Hip far':(82,4,82,-22,.06,12), 'Hip other':(20,14,80,12,.08,6), 'Hip back':(-46,-6,-84,30,.05,8), 'Hip rear':(-70,12,-82,-8,.06,10)}

    def lowest(self, name, turn):
        """How far under its origin a board gets when it is turned like this."""
        corners = self.weights.get(('corners',name))
        if corners is None:
            corners = self.weights['corners',name] = np.array([tuple(v) for v in self.make[name]().vertices])
        return (corners@np.array(turn).T)[:,2].min()

    def wear_boards(self, hip):
        for name,(at,turn) in self.boards.items():
            t = self.fallen
            if t>1.5:
                if name in self.parts:
                    self.parts[name].hide_render = True
                continue
            if t>0:
                ahead, near, tip, lean, late, high = self.LIE[name]
                s = min(1,max(0,(t-late)/(1-late)))
                # Flung out by his breath, then only weight: it turns over as it goes and slams flat.
                flat = Matrix.Rotation(radians(lean),3,'X')@Matrix.Rotation(radians(tip),3,'X')
                lies = Matrix.Rotation(radians(tip),3,'X')@Matrix.Rotation(radians(lean),3,'Z')
                goal = V((near,-ahead,0))+V((hip.x,hip.y,0))
                turned = turn.to_quaternion().slerp(lies.to_quaternion(),s**.9)
                low = self.lowest(name,turned.to_matrix())
                place = at.lerp(goal,s**.62)
                place.z = at.z+high*4*s*(1-s)-at.z*s*s
                place.z = max(place.z,.7-low)
                at, turn = place, turned.to_matrix()
            elif 'leaf' in name or name.startswith('Hip'):
                # Lying, his boards rest on the deck and don't hang through it.
                at = at+Z*min(12,max(0,.5-self.lowest(name,turn)-at.z))
            self.rigid(name,{'Cap':'Head'}.get(name,'Hips' if name.startswith('Hip') else 'Spine2'),self.make[name],at,turn)

    def anchors(self):
        """Points for effects that the bones do not know, metres: his eyes, his arms as they are drawn, the grip of the bar (guard) and its far end (scabbard)."""
        q, root = self.frame('Head'), self.position('Head')
        near = -1 if (q@X).x>=0 else 1
        eye = lambda side: root+q@(self.skull+skin(.72*side,5.8,.4))
        aside = min(1,abs((q@Y).y))
        arms = {name+side[0]:self.arms_now[side][k]/1000 for side in SIDES for name,k in (('elbow',1),('hand',2))}
        hand, on = self.arms_now['Right'][2], self.turn_now@X
        return dict(eyes=((eye(1)+eye(-1))*.5).lerp(eye(near),aside)/1000, guard=(hand+on*(GRIP[1]+self.fields['slide']))/1000, scabbard=(hand+on*(TIP+self.fields['slide']))/1000, **arms)
