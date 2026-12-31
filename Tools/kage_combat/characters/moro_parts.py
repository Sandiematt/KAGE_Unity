"""Moro's models and costume: a bowed man with the works of the Echo System grown on him. A great arm of pipe, a small one of flesh, a hank of cable on his back with
two glazed insulators standing out of it, a lantern where a crest would be, clogs on porcelain teeth. Needs Blender. Millimetres, upright: +X his left, -Y ahead, +Z up.

More clip fields than moves.py has, read here:
  lash, off_lash   where the line of his great hand (the small one's) runs: a list of (metres ahead of his hips, metres over the deck), from the fist to the copper
                   at its end, the last being the copper's point. One line, or one per exposure, eased between them by the way it points at every part of its length:
                   so it swings, and is never drawn through itself. dict(hand=[...]): the same, measured from the hand and not from the ground under him. It pays out of the pipe on his arm: it may be of another length in each exposure
  way, off_way     'over' or 'under' for an exposure whose line has to come there over his head or under him. None: the shorter way round
  stir             how much a line at rest sways, 1 by default in a loop and 0 in a blow
  wound            1 the hank is on his back and his coat is shut (the default), 0 it is off him, his coat hangs from his belt and the pipes of his ribs are bare (the
                   default of every clip whose stance is 'circuit'). In between the hank is on its way into his hand
  loose            0 to 1: the turns of the hank fall round him: 0 they leave his hand, 1 they lie on the deck. From 1 to 2 the second line draws them in again. None (the default): there are none
  lit              -1 to 1: -1 it is out, 0 its own warm light, 1 the white green of the current. By default .15, and .8 in the second stance
  hands, left, right, dies, wake   as Gonryu's

How it is made is in moro_workshop.py: relief painted on skin and cloth, rigid models carried along, chains for what hangs.
"""
from math import atan2, ceil, cos, exp, floor, pi, radians, sin, tau
import numpy as np
from mathutils import Matrix, Vector as V
from costume import X, Y, Z, smooth, srgb
from parts import Solid, radial
from wardrobe import SIDES, ArmorCostume, axes
from characters.moro_workshop import ANGLES, INNER, NOSE, SKIRT, WHITE, Workshop, stud
from characters.kuroe_parts import keyed
from characters.raikon_parts import RaikonCostume, Shape, catmull, exits, noise, shove
from characters.moro import DEPTH, STREET

FIST = dict(Right=2.75, Left=1.34)      # his hands against Raikon's
LONG = dict(Right=(21.5,29.0), Left=(16.2,15.6))        # shoulder to elbow and elbow to fist, mm
NODES = 56              # parts a line is reckoned in
STEP, MOST = .8, 250    # and rings it is drawn with: one every so many mm, and how many at most
WARM, LIVE, OUT = ((250,190,84),(255,238,190),(255,255,240)), ((96,206,168),(190,250,224),(255,255,255)), ((40,34,34),(62,52,48),(92,78,68))        # the panes of his lantern: dark, middle, bright
LAY = .34               # how strongly the strands of a cable are drawn: it is laid like a rope and bound in cloth, and nothing on him is smooth
SIDE = 99.               # and how far his lines may be out to either side, mm, without the copper at their end
TOP = 176.               # and how high
BEHIND = 106.           # how far behind his hips a line may trail, mm: his canvas ends at 117
HEAD = 13.              # from the end of the cable to the points of the copper


def tone_up(k=.8, middle=None, base=0.):
    """Painted lighter above and darker below."""
    def tone(q):
        z = q[:,2]-(q[:,2].mean() if middle is None else middle)
        return np.clip(base+k*z/max(.3,np.abs(z).max()),-1,1)
    return tone


def turned(solid, at, u, v, stations, paints, n=20, tone=None):
    """Something thrown on a wheel or a lathe: stations of (height, radius) along u x v."""
    solid.toned(lambda: solid.profile(at,u,v,[(h,r,r) for h,r in stations],paints,n=n),tone if tone is not None else tone_up(.55))


def cable(solid, path, r, light=0., paint='cable', loop=False, n=10):
    """A length of cable: sulphur, lit from above."""
    path = [V(p) for p in path]
    def tone(q):
        c = np.array([tuple(p) for p in path]).repeat(n,0)
        lay = LAY*np.cos(2*tau*np.arange(n)[None,:]/n-np.arange(len(path))[:,None]*1.55).ravel() if paint=='cable' else 0
        return np.clip((q-c)[:,2]/(r if not isinstance(r,list) else max(r))*.55+light+lay,-1,1)
    solid.toned(lambda: solid.cord(path,r,paint,n=n,loop=loop),tone)


# ---- the glazed insulators -----------------------------------------------------------------------------------------
def insulator(solid, at, up, size=1., skirts=3):
    """Glazed bells of green white porcelain, one over the other on an iron pin, as they stand on a pole. up: the way they stand."""
    up = up.normalized()
    u, v = axes(up,X)
    turned(solid,at,u,v,[(-1.4*size,1.5*size),(.1*size,1.5*size)],['bronze'],14)
    h = 0.
    for k in range(skirts):
        r = (4.3-.62*k)*size
        rows = [(0,.62),(-.55,.98),(-.10,1.06),(.65,.98),(1.35,.66),(2.0,.46),(2.75,.44)]
        middle = np.array(tuple(at))
        solid.toned(lambda: solid.profile(at,u,v,[(h*size+z*size,r*w,r*w) for z,w in rows],['glaze','glaze','glazelit','glaze','glaze','glaze'],n=22),
                    lambda q: np.clip(.55*((q-middle)@np.array(tuple(up))-h*size-.8*size)/size*.7+.45*np.sin(np.arctan2((q-middle)@np.array(tuple(v)),(q-middle)@np.array(tuple(u)))*1+2.2)-.05,-1,1))
        h += 2.7
    turned(solid,at+up*(h*size-.3),u,v,[(0,1.7*size),(.5,2.0*size),(1.3*size,1.9*size),(2.0*size,1.1*size),(2.3*size,.3)],['bronzelit','bronze','bronzelit','bronzelit'],14)
    return at+up*((h+1.2)*size)


# ---- his head ------------------------------------------------------------------------------------------------------
# height over the chin, half width, front, back: gaunt, with a jaw that stands ahead
FACE = [(-2.0,2.3,6.4,-2.6),(-1.2,3.4,7.6,-1.2),(0,4.4,7.9,1.2),(1.6,5.1,7.5,3.6),(3.2,5.6,7.0,5.2),(4.8,5.7,6.7,6.0),(6.0,5.75,6.6,6.4),(6.9,5.9,7.5,6.6),(7.8,6.0,8.0,6.7),(8.8,5.95,7.7,6.75),
        (10.6,5.7,7.0,6.6),(12.4,4.8,5.8,5.7),(13.9,3.2,4.0,4.1),(14.8,1.2,1.6,1.7)]


def skin(a, z, lift=0):
    """A point of his face, a radians round from the nose and z mm over the chin."""
    w, front, back = keyed(FACE,z)
    middle, deep = (front-back)/2, (front+back)/2
    nose = 1.12*keyed(NOSE,z)[0]*exp(-(a/.24)**2)
    return V(((w+lift)*sin(a), -(middle+(deep+lift)*cos(a)+nose), z))


def face():
    model = Shape()
    levels = [-2,-1.2,-.4,.4,1.2,2,2.8,3.4,4.0,4.6,5.2,5.8,6.3,6.8,7.3,7.8,8.4,9.2,10.4,11.6,12.8,13.9,14.8]
    def light(q):
        a, z = np.abs(np.arctan2(q[:,0],-q[:,1])), q[:,2]
        bump = lambda a0,z0,wa,wz,h: h*np.exp(-((a-a0)/wa)**2-((z-z0)/wz)**2)
        return np.clip(-.34+bump(.0,4.4,.16,2.2,.85)+bump(.45,8.1,.6,.6,.75)+bump(.95,4.9,.34,.8,.75)+bump(1.0,3.2,.35,.9,-.45)+bump(.3,.2,.5,.8,.45)+bump(.3,2.1,.6,.35,-.5)+bump(.6,5.6,.6,.8,-.5),-1,1)
    model.toned(lambda: model.loft([[skin(a,z) for a in ANGLES] for z in levels],lambda i,j: 'face'),light)
    eyes = Solid()
    for side in (-1,1):
        start, middle = len(eyes.vertices), [sum(v)/len(WHITE) for v in zip(*WHITE)]
        eyes.vertices += [skin(a*side,z,.2) for a,z in WHITE+[middle]]
        for i in range(len(WHITE)):
            eyes.faces.append((start+i,start+(i+1)%len(WHITE),start+len(WHITE)))
            eyes.colors.append('white')
    return model, eyes


def cowl():
    """A workman's cap of black lacquer: a round bowl under a bronze keel, a short peak, and three lames that hang to his nape. Over the brow the bronze foot of the lantern."""
    cap = Shape()
    n = 44
    rows = [(7.9,1.0),(9.2,1.7),(11.0,1.95),(12.8,1.9),(14.0,1.7),(14.75,1.5)]
    low = lambda a: 1.0*(1-cos(a))*-.5
    rings = [[skin(tau*j/n,min(14.8,z+low(tau*j/n)*(1-i/6)),l) for j in range(n)] for i,(z,l) in enumerate(rows)]
    rings.append([V((1.0*sin(tau*j/n),-1.0*cos(tau*j/n)+.3,16.9)) for j in range(n)])
    cap.toned(lambda: cap.loft(rings,lambda i,j: 'lacquer'),np.array([[-.35+.13*i+.35*exp(-((((tau*j/n+pi)%tau-pi)+1.0)/.5)**2) for j in range(n)] for i in range(len(rings))]))
    # The rim, and the keel over the crown.
    rim = [skin(tau*j/n,8.0+low(tau*j/n),1.75) for j in range(n)]
    cable(cap,rim,.72,paint='bronzelit',loop=True,n=8)
    keel = [skin(0,9.0,1.9),skin(0,11.6,2.2),skin(0,13.8,2.1),V((0,-.2,17.4)),skin(pi,13.8,2.1),skin(pi,11.0,2.2),skin(pi,8.6,2.0)]
    cable(cap,smooth(keel),.85,paint='bronze',n=8)
    # The peak, low over his eyes.
    strip = []
    for j in range(15):
        a = -1.25+2.5*j/14
        out = 1.6+3.4*max(0,cos(a*1.18))
        strip.append([skin(a,8.3,1.2),skin(a,8.0-.12*out,1.2+out),skin(a,7.6-.12*out,1.1+out),skin(a,7.7,1.2)])
    cap.toned(lambda: cap.loft(strip,lambda i,j: 'lacquerlit'),np.array([[.3,.55,-.4,-.7]]*15))
    # Three lames round cheeks and nape, laced in sulphur.
    for k in range(3):
        z0, z1 = 8.2-2.7*k, 4.9-2.8*k
        strip = []
        for j in range(25):
            a = 1.62+(tau-3.24)*j/24
            flare = 1.5+.85*k
            strip.append([skin(a,max(-2,z0),flare),skin(a,max(-2,(z0+z1)/2),flare+.95),V(skin(a,max(-2,z1),flare+1.35))+Z*min(0,z1+2),V(skin(a,max(-2,z1),flare+.6))+Z*min(0,z1+2)])
        cap.toned(lambda: cap.loft(strip,lambda i,j: 'lacquer'),np.array([[-.55,.15,.35,-.6]]*25))
        edge = [r[2]+(r[2]-V((0,0,r[2].z))).normalized()*.12 for r in strip]
        cable(cap,edge,.42,paint='cable' if k==2 else 'bronzelit',n=6)
    for side in (-1,1):
        p = skin(1.55*side,8.2,2.2)
        stud(cap,p,(p-V((0,0,8.2))).normalized(),1.25,'bronzelit')
    return cap


def lantern():
    """The lantern he wears for a crest: six panes in a bronze cage under a little temple roof. The origin is its foot, z up."""
    frame, panes = Shape(), Shape()
    at = lambda k,r,z: V((r*sin(tau*k/6),-r*cos(tau*k/6),z))
    turned(frame,V((0,0,0)),X,Y,[(-2.2,1.1),(-.6,1.3),(-.2,3.3),(.5,3.7),(1.0,3.5)],['bronze','bronze','bronzelit','bronze'],18)
    low, high, r0, r1 = 1.0, 8.2, 3.05, 3.7
    for k in range(6):
        cable(frame,[at(k+.5,r0,low),at(k+.5,(r0+r1)/2,(low+high)/2),at(k+.5,r1,high)],.42,paint='bronze',n=6)
        cable(frame,[at(k+.5,r0+.25,low+2.3),at(k+1.5,r0+.25,low+2.3)],.24,paint='bronze',n=6)
    roof = [(0,6.0),(.55,6.3),(1.3,4.4),(2.4,2.6),(3.8,1.3),(4.3,1.0)]
    rings = []
    for z,r in roof:
        ring = []
        for j in range(36):
            a = tau*j/36
            corner = abs(cos(3*a+pi/2*0))**6 if r>4 else 0
            ring.append(V((r*(1+.10*corner)*sin(a),-r*(1+.10*corner)*cos(a),high+z+.75*corner)))
        rings.append(ring)
    frame.toned(lambda: frame.loft(rings,lambda i,j: 'lacquerlit' if i else 'bronzelit'),np.array([[(-.55,.35,.05,.2,.45,.6)[i]+(.22 if j%6==0 else -.1) for j in range(36)] for i in range(6)]))
    turned(frame,V((0,0,high+4.2)),X,Y,[(0,1.2),(.4,1.6),(1.3,1.55),(2.2,.8),(3.0,.12)],['bronzelit']*4,12)
    panes.toned(lambda: panes.loft([[at(k,r*.93,z) for k in np.arange(6)+.5] for z,r in ((low,r0),(low+1.8,r0+.16),((low+high)/2,(r0+r1)/2),(high-1.4,r1-.12),(high,r1))],lambda i,j: 'pane'),
                np.array([[t]*6 for t in (-.45,.35,1.,.45,-.35)]))
    return frame, panes


# ---- the hank on his back, and what stands out of it ---------------------------------------------------------------
def hank():
    """Fifty paces of cable on his back, coiled as a rope is: every turn a little wider than the one nearer to us, bound in three places with black twine. Its middle is the
    origin, its axis X."""
    coil = Shape()
    turns = [(-10.6,9.0,.6),(-9.8,11.9,-.5),(-10.2,14.7,.7),(-7.6,17.0,-.4),(-4.4,18.6,.5),(-1.2,19.2,-.3),(2.0,19.0,.6),(5.2,18.2,-.4),(8.2,16.6,.3),(-6.4,14.2,.2),(-3.0,15.6,.4),(.4,15.8,0),(3.6,15.2,.2),(6.6,13.6,0)]
    for k,(x,r,off) in enumerate(turns):
        path = []
        for i in range(72):
            a = tau*i/72
            w = r*(1+.030*sin(2*a+k*1.7)+.022*sin(3*a+k*2.9))
            path.append(V((x+.9*sin(a+k*2.1),w*.90*sin(a)+off,w*cos(a)+off*.5)))
        cable(coil,path,1.72,.22*(noise(k+2)-.5)-(.4 if k>8 else .0),loop=True,n=9)
    # The black board they are coiled on.
    coil.toned(lambda: coil.profile(V((-4.5,0,0)),Y,Z,[(-6.6,8.2,8.8),(-2.0,8.8,9.6),(4,8.8,9.6)] if Y.cross(Z).x>0 else [(4,8.8,9.6),(2,8.8,9.6),(-6.6,8.2,8.8)],['lacquer','lacquer'],n=24),tone_up(.4,0,-.25))
    # In the middle of it the board and a bronze pin through it, and the end of the cable, that comes out there.
    turned(coil,V((-6.6,0,0)),*((Z,Y) if Z.cross(Y).x<0 else (Y,Z)),[(0,2.6),(1.0,2.6),(1.1,1.4),(3.0,1.3),(3.6,.6)],['bronze','bronzelit','bronze','bronzelit'],16)
    cable(coil,smooth(smooth([V((-7.0,3.0,5.6)),V((-10.8,4.0,2.0)),V((-12.6,3.0,-3.0)),V((-12.8,.6,-9.6)),V((-13.0,-1.4,-16.0)),V((-12.6,-.6,-21.4))])),1.5,.1,n=9)
    for a in (.55,2.55,4.55):
        way, on = V((0,sin(a),cos(a))), V((0,cos(a),-sin(a)))
        for j in range(3):
            p = on*(1.45*(j-1))
            loop = [V((-12.0,0,0))+way*7.0,V((-12.6,0,0))+way*12.,V((-11.4,0,0))+way*16.6,V((-6.8,0,0))+way*20.0,V((1,0,0))+way*20.9,V((8.6,0,0))+way*19.6,V((10.8,0,0))+way*15.,V((9.4,0,0))+way*10.]
            coil.toned(lambda: coil.cord([q+p for q in smooth(loop)],.80,'twine',n=7),.15*(j%2)+.1)
        # The knot of it, and its two ends.
        k = V((-12.8,0,0))+way*13.0
        for lean in (-1,1):
            coil.toned(lambda: coil.cord(smooth([k,k-X*1.1+on*(1.5*lean)+way*1.2,k-X*.6+on*(3.0*lean)+way*(-.4),k-X*.1+on*(3.4*lean)-Z*2.4]),[.85]*6+[.4],'twine',n=6),.25)
    return coil


def mast(points, r, size, skirts):
    """A bronze pipe that comes up out of his back, with flanges, and an insulator on its end. Points in the axes of his chest."""
    pole = Shape()
    path = smooth(smooth([V(p) for p in points]))
    cable(pole,path,r,paint='bronze',n=14)
    for t in (.12,.62,.96):
        i = round(t*(len(path)-1))
        on = (path[min(len(path)-1,i+1)]-path[max(0,i-1)]).normalized()
        u, v = axes(on,X)
        turned(pole,path[i],u,v,[(-.9,r*1.1),(-.85,r*1.55),(-.05,r*1.62),(.0,r*1.35),(.1,r*1.62),(.85,r*1.55),(.9,r*1.1)],['bronzelit','bronzelit','bronze','bronze','bronzelit','bronzelit'],16)
    on = (path[-1]-path[-3]).normalized()
    top = insulator(pole,path[-1]+on*1.2,on,size,skirts)
    pole.end = top
    return pole


MASTS = dict(tall=(((-1,8,-2),(-1,20,3),(-1,29,6),(-1,36,11)),2.1,1.15,3), short=(((5,8,-7),(5,20,-8),(5,28,-8),(5,35,-6)),1.85,.98,2))


# ---- the great arm -------------------------------------------------------------------------------------------------
def shoulder_cap():
    """A bowl of black lacquer over the joint, its rim and its crown of bronze. z points out along the shoulder, the origin is the joint."""
    cap = Shape()
    rows = [(-6.0,10.4),(-4.6,11.2),(-1.5,11.0),(2.0,9.8),(5.0,7.4),(7.2,4.2),(8.0,2.4)]
    turned(cap,V(),X,Y,rows,['bronzelit','lacquer','lacquer','lacquer','lacquer','lacquer'],30,tone=lambda q: np.clip(.10*q[:,2]-.12*q[:,1]*.35+.1,-1,1))
    cable(cap,[V((11.7*cos(a),11.7*sin(a),-4.9)) for a in (tau*i/36 for i in range(36))],.85,paint='bronzelit',loop=True,n=8)
    for i in range(8):
        a = tau*(i+.5)/8
        stud(cap,V((10.5*cos(a),10.5*sin(a),-1.2)),V((cos(a),sin(a),.25)).normalized(),1.05,'bronzelit')
    # Eight petals beaten into the crown.
    for i in range(8):
        a = tau*i/8
        petal = [V((r*cos(a+d),r*sin(a+d),z)) for r,d,z in ((2.2,0,8.3),(4.2,.26,7.7),(6.0,.13,6.7),(6.4,0,6.5),(6.0,-.13,6.7),(4.2,-.26,7.7))]
        cable(cap,smooth(petal+[petal[0]]),.34,paint='bronzelit',n=5)
    turned(cap,V((0,0,7.6)),X,Y,[(0,2.7),(1.1,2.7),(2.3,1.6),(2.7,.3)],['bronze','bronzelit','bronzelit'],18)
    return cap


def winding(long, r=6.9, turns=6):
    """The upper arm: cable wound tight round a pipe from flange to flange. z runs to the elbow, 0 to long."""
    arm = Shape()
    turned(arm,V(),X,Y,[(-2,r*.9),(long+1,r*.86)],['bronze'],24)
    n = 26
    path, half = [], (long-4.6)/turns/2
    for i in range(turns*n+1):
        a = tau*i/n
        path.append(V(((r+half*.55)*cos(a),(r+half*.55)*sin(a),2.6+half+(long-4.6-2*half)*i/(turns*n))))
    arm.toned(lambda: arm.cord(path,half*1.06,'cable',n=8),lambda q: np.clip(((np.hypot(q[:,0],q[:,1])-r-half*.4)/half)*.62-.12+.22*np.sin(np.arctan2(q[:,1],q[:,0])+1.2)+LAY*np.cos(2*tau*np.arange(8)[None,:]/8-np.arange(turns*n+1)[:,None]*1.1).ravel(),-1,1))
    for z in (0.,long-2.2):
        turned(arm,V((0,0,z)),X,Y,[(0,r*1.0),(.05,r*1.38),(1.0,r*1.42),(2.0,r*1.38),(2.2,r*1.0)],['bronze','bronzelit','bronzelit','bronze'],30,tone=lambda q: np.clip(.22*np.cos(np.arctan2(q[:,1],q[:,0])*6)+.15,-1,1))
    return arm


def elbow_joint():
    joint = Shape()
    turned(joint,V((0,0,-8.4)),X,Y,[(0,2.4),(.5,5.6),(1.6,6.6),(4.6,7.2),(12.2,7.2),(15.2,6.6),(16.3,5.6),(16.8,2.4)],['bronzelit','bronze','bronze','lacquer','bronze','bronze','bronzelit'],26,tone=lambda q: np.clip(-.05*q[:,1]+.07*q[:,0],-1,1))
    for end in (-1,1):
        stud(joint,V((0,0,8.4*end)),Z*end,2.3,'bronzelit')
        for i in range(6):
            a = tau*i/6
            stud(joint,V((4.5*cos(a),4.5*sin(a),7.7*end)),Z*end,.72,'bronzelit')
    return joint


def conduit(long):
    """The forearm: a pipe of black lacquer that widens to its mouth, bound with rope, a copper band round it, eight bolts in each flange, and on the side toward us the
    crest of lacquer with the lever through it that shuts it. z runs to the wrist, 0 to long; -X is the side with the lever."""
    pipe = Shape()
    size = [(0,7.4),(.18,8.6),(.5,10.4),(.8,11.6),(1.,12.0)]
    r = lambda t: keyed(size,t)[0]
    rows = [(long*t,r(t)) for t in np.linspace(0,1,13)]
    pipe.toned(lambda: pipe.profile(V(),X,Y,[(z,w,w) for z,w in rows],['lacquer']*12,n=36),lambda q: np.clip(.42*np.cos(np.arctan2(q[:,1],q[:,0])-pi-.75)**3+.10,-1,1))
    def flange(z, w, thick):
        turned(pipe,V((0,0,z)),X,Y,[(0,w*.92),(.1,w*1.20),(.5,w*1.24),(thick-.4,w*1.24),(thick,w*1.18),(thick+.1,w*.92)],['bronze','bronzelit','bronze','bronzelit','bronze'],36,tone=lambda q: np.clip(.35*np.cos(np.arctan2(q[:,1],q[:,0])-pi-.6)+.05,-1,1))
        for i in range(10):
            a = tau*(i+.5)/10
            stud(pipe,V((w*1.22*cos(a),w*1.22*sin(a),z+thick/2)),V((cos(a),sin(a),0)),.88,'bronzelit')
    flange(.6,r(0),2.4)
    flange(long-3.2,r(1),3.2)
    # The mouth: dark inside, with a lip.
    turned(pipe,V((0,0,long)),X,Y,[(0,11.6),(1.5,11.2),(1.8,10.2),(.6,8.6),(.3,1.0)],['bronzelit','bronzelit','seam','seam'],36)
    # Rope round it, ten turns, and a copper band.
    z0, z1, turns, n = long*.20, long*.36, 4, 28
    path = []
    for i in range(turns*n+1):
        a, z = tau*i/n, z0+(z1-z0)*i/(turns*n)
        w = r(z/long)+.55
        path.append(V((w*cos(a),w*sin(a),z)))
    pipe.toned(lambda: pipe.cord(path,.72,'rope',n=6),np.repeat(.25+.45*np.sin(np.arange(turns*n+1)*2.1),6))
    turned(pipe,V((0,0,long*.80)),X,Y,[(-1.3,r(.78)),(-1.2,r(.78)+.75),(1.2,r(.82)+.75),(1.3,r(.82))],['copper']*3,36,tone=lambda q: np.clip(.6*np.cos(np.arctan2(q[:,1],q[:,0])-pi-.5),-1,1))
    # On the near side a crest of lacquer like the one on his shoulder, and through it the forged lever that shuts the pipe.
    at = V((-r(.60)-.2,0,long*.58))
    way = (Z,Y) if Z.cross(Y).x<0 else (Y,Z)
    turned(pipe,at,*way,[(-1.4,5.6),(.2,5.5),(.9,4.9),(1.5,3.6),(1.8,1.6)],['bronzelit','lacquer','lacquer','lacquer'],26,tone=lambda q: np.clip((q[:,2]-at.z)*.10+.1,-1,1))
    out = lambda y,z,m: V((at.x-(1.9-.055*(y*y+z*z))-m,y,at.z+z))
    for i in range(8):
        a = tau*i/8
        petal = [out(w*cos(a+d),w*sin(a+d),.0) for w,d in ((1.5,0),(2.8,.27),(4.1,.13),(4.4,0),(4.1,-.13),(2.8,-.27))]
        cable(pipe,smooth(petal+[petal[0]]),.30,paint='bronzelit',n=5)
    lever = [V((at.x-2.6,-1.2,at.z-1.6)),V((at.x-3.4,1.4,at.z+1.8)),V((at.x-3.6,4.6,at.z+5.0)),V((at.x-3.2,8.4,at.z+7.4))]
    path = smooth(smooth(lever))
    cable(pipe,path,[1.05+.35*abs(2*i/(len(path)-1)-1) for i in range(len(path))],.1,paint='bronze',n=8)
    stud(pipe,V((at.x-3.0,8.8,at.z+7.7)),(-X+Y*.4).normalized(),1.75,'bronzelit')
    stud(pipe,V((at.x-2.7,0,at.z)),-X,1.5,'bronzelit')
    return pipe


# ---- the small arm, the legs ---------------------------------------------------------------------------------------
def wrapped(r, long, paint='cable', edge='twine'):
    """The small forearm, wound with a thinner cable from the wrist to the elbow. The origin is the elbow, z runs to the wrist."""
    arm = Shape()
    size = [(0,.98),(.12,1.06),(.4,1.0),(.75,.80),(1,.74)]
    turned(arm,V(),X,Y,[(t*long,r*k) for t,k in size],['wrap']*4,20)
    turns, n = 7, 20
    path = []
    for i in range(turns*n+1):
        a, t = tau*i/n, .10+.78*i/(turns*n)
        path.append(V(((r*keyed(size,t)[0]+.45)*cos(a),(r*keyed(size,t)[0]+.45)*sin(a),t*long)))
    arm.toned(lambda: arm.cord(path,.86,paint,n=6),(.05+.25*np.sin(np.arange(turns*n+1)*tau/n+1)[:,None]+.8*LAY*np.cos(2*tau*np.arange(6)[None,:]/6-np.arange(turns*n+1)[:,None]*1.2)))
    for t in (.06,.93):
        w = r*keyed(size,t)[0]
        turned(arm,V((0,0,t*long)),X,Y,[(-.8,w),(-.75,w+.95),(.75,w+.95),(.8,w)],['bronze','bronzelit','bronze'],20)
    return arm


def gaiter(r, long):
    """Black cloth wound round the shin, crossed with sulphur cord, a bronze ring under the knee. The origin is the knee, z up."""
    leg = Shape()
    size = [(0,1.02),(-.14,1.12),(-.38,1.06),(-.62,.84),(-.86,.72),(-1.0,.74)]
    r_ = lambda t: r*keyed(sorted(size),t)[0]
    n, rows = 26, 23
    rings, wash = [], []
    for i in range(rows):
        t = -i/(rows-1)
        rings.append([V(((r_(t)+.38*((i+j/n*2)%2<1))*sin(tau*j/n),-(r_(t)*1.06+.38*((i+j/n*2)%2<1))*cos(tau*j/n)+max(0,-cos(tau*j/n))*r*.12,t*long)) for j in range(n)])
        wash.append([(.35 if (i+j/n*2)%2<1 else -.45)+.2*cos(tau*j/n+1.8) for j in range(n)])
    leg.toned(lambda: leg.loft(rings[::-1],lambda i,j: 'wrap'),np.array(wash[::-1]))
    for way in (-1,1):
        path = []
        for i in range(40):
            t = -.10-.84*i/39
            a = way*(tau*1.5*i/39)
            w = r_(t)+.75
            path.append(V((w*sin(a),-w*1.06*cos(a)+max(0,-cos(a))*r*.12,t*long)))
        cable(leg,path,.52,.1,n=6)
    turned(leg,V((0,0,-.03*long)),X,Y,[(-1.5,r_(-.05)),(-1.4,r_(-.05)+1.1),(-.1,r_(-.05)+1.3),(1.2,r_(0)+1.1),(1.3,r_(0))],['bronze','bronzelit','bronzelit','bronze'],26)
    return leg


def geta():
    """A black split sock on a clog of lacquer, and the clog on two teeth of glazed porcelain: he stands on insulators, so a live floor doesn't bite him. The origin is his ankle."""
    shoe = Shape()
    n = 30
    def ring(z, wide, ahead, behind, square=2.5):
        out = []
        for j in range(n):
            a = tau*j/n
            s, c = sin(a), cos(a)
            k = (abs(s)**square+abs(c)**square)**(-1/square)
            out.append(V((wide*s*k,-(ahead if c>0 else behind)*c*k,z)))
        return out
    shoe.toned(lambda: shoe.loft([ring(-5.2,4.1,11.2,4.7),ring(-3.9,4.3,11.4,4.9),ring(-2.6,4.2,10.0,4.7),ring(-1.0,4.0,7.2,4.5),ring(.6,3.8,5.0,4.3),ring(2.4,3.7,4.2,4.1),ring(3.6,3.4,3.8,3.8)],lambda i,j: 'wrap'),
               lambda q: np.clip(.13*q[:,2]+.25+.3*np.cos(np.arctan2(q[:,0],-q[:,1])*3+.6),-1,1))
    # The board, turned up a little at the toe.
    def board(z, inset, paint, tone):
        return ring(z,5.2-inset,14.4-inset,6.4-inset,3.4)
    rows = [(-7.6,.5),(-7.2,.0),(-5.9,.0),(-5.4,.45)]
    shoe.toned(lambda: shoe.loft([[V((p.x,p.y,p.z+.018*max(0,-p.y-6)**2)) for p in board(z,i,None,None)] for z,i in rows],['lacquerlit','lacquerlit','bronzelit']),np.array([[t]*n for t in (-.7,-.1,.35,.6)]))
    # The thong.
    for side in (-1,1):
        cable(shoe,smooth([V((0,-9.8,-3.5)),V((1.9*side,-7.6,-2.0)),V((3.9*side,-4.0,-2.0)),V((4.7*side,-.6,-4.9))]),.85,.1,n=8)
    # Two teeth of porcelain, wider below, each with a ring in its glaze.
    for y in (-8.2,1.6):
        block = lambda z,wx,wy: [V((wx*(1 if a>0 else -1)*min(1,abs(a)),y+wy*(1 if b>0 else -1)*min(1,abs(b)),z)) for a,b in ((1,.55),(.8,1),(-.8,1),(-1,.55),(-1,-.55),(-.8,-1),(.8,-1),(1,-.55))]
        rows = [(-13.0,4.3,1.75),(-12.7,4.9,2.25),(-11.2,4.9,2.25),(-10.6,4.4,1.65),(-9.4,4.2,1.55),(-8.8,4.8,2.2),(-7.5,4.9,2.35),(-7.2,4.6,2.1)]
        shoe.toned(lambda: shoe.loft([block(*q) for q in rows],['glaze','glaze','glazelit','glaze','glaze','glazelit','glaze']),np.array([[t+(.3 if j in (2,3,4) else -.05) for j in range(8)] for t in (-.5,-.1,.35,-.45,-.25,.1,.45,.2)]))
    return shoe


# ---- the copper at the end of a line -------------------------------------------------------------------------------
def head_of_line():
    """What bites: a bronze collar, a glazed bell, and out of it a fork of copper whose two tines nearly close. The origin is the end of the cable, +X goes on along it."""
    bite = Shape()
    def lathe(rows, paints, n=20):
        # Y x Z is X.
        bite.toned(lambda: bite.profile(V(),Y,Z,[(x,r,r) for x,r in rows],paints,n=n),lambda q: np.clip(q[:,2]*.24,-1,1))
    lathe([(-2.6,1.7),(-2.4,2.5),(-.4,2.6),(-.2,2.0)],['bronze','bronzelit','bronze'])
    lathe([(-.3,2.1),(.0,3.7),(.5,4.0),(1.6,3.4),(2.6,2.2),(3.2,2.0)],['glaze','glaze','glazelit','glaze','glaze'],24)
    lathe([(3.0,1.7),(3.3,2.5),(4.8,2.5),(5.4,1.7)],['copper']*3)
    for s in (-1,1):
        path = smooth(smooth([V((4.6,0,.9*s)),V((6.8,0,3.0*s)),V((9.6,0,3.7*s)),V((12.0,0,2.5*s)),V((HEAD,0,.95*s))]))
        n = len(path)
        cable(bite,path,[1.35*keyed([(0,.95),(.4,1.),(.75,.72),(1,.12)],i/(n-1))[0] for i in range(n)],.1,paint='copper',n=10)
    return bite


# ---- the costume ---------------------------------------------------------------------------------------------------
class MoroCostume(Workshop):
    gaiter, wrapped = staticmethod(gaiter), staticmethod(wrapped)
    legs, shins, torso, kicks = 1.10, 1.04, 1.16, None

    def __init__(self, rig, body, emission, who):
        self.outer, self.hand_axes, self.fields = {}, {}, None
        ArmorCostume.__init__(self,rig,body,emission,who)
        self.dye = dict(red='bronzelit',plate='lacquer',rose='skin',knuckle='skin',glovelit='skin',umber='lining',gold='bronzelit',golddark='bronze',ironlit='bronzelit',iron='lacquer')
        for name,index in self.paint.items():
            if name in DEPTH:
                RaikonCostume.brush(self.materials[index],who['paint'][name],*DEPTH[name],lit=not name.startswith('pane'))
        self.pane = next(n for n in self.materials[self.paint['pane']].node_tree.nodes if n.type=='EMISSION').inputs[0].links[0].from_node.color_ramp.elements
        shoe = geta()
        for name,model in (('Mask',face()[0]),('Right boot',shoe),('Left boot',shoe)):
            ob = self.parts[name]
            ob.data.polygons.foreach_set('use_smooth',[True]*len(ob.data.polygons))
            ob.data.set_sharp_from_angle(angle=radians(40))
            ob.modifiers['Ink contour'].thickness = -INNER*self.ink
            self.wash(ob,model.tones)
            self.share(ob,model.ink)
        self.models, self.casts, self.caught = {}, {}, None
        self.weights, self.sheets, self.steel, self.scabbard_way, self.corners = {}, {}, None, None, None
        self.boards, self.make, self.lines = {}, {}, {}
        import bpy
        self.ends = [bpy.data.objects.new(n,None) for n in ('Line_Fist','Line_Copper','Off_Line_Fist','Off_Line_Copper')]
        for ob in self.ends:
            bpy.context.scene.collection.objects.link(ob)

    # ---- meshes ----
    def articulated(self, name, parent, solid, line=INNER):
        points = np.array([tuple(v) for v in solid.vertices])
        if name.endswith((' grip',' fist',' palm',' loose',' hand plate')):
            side = name.split()[0]
            c = np.array(tuple(self.arms_now[side][2]))
            points = c+(points-c)*FIST[side]
        return self.lay(name,parent,points,solid,line)

    def tubes(self, name, parent, path, radii, paint, wash=None, n=12, spin=None, lay=0., pitch=8.):
        """A pipe or a cable along points (N, 3), one mesh whose shape never changes."""
        p = np.asarray(path,float)
        on = np.gradient(p,axis=0)
        on /= np.maximum(1e-6,np.linalg.norm(on,axis=1,keepdims=True))
        # One side of it always to the camera, so its light doesn't wander.
        side = np.cross(on,np.array((1.,0,0)))
        size = np.linalg.norm(side,axis=1,keepdims=True)
        side = np.where(size>.05,side/np.maximum(1e-6,size),np.array((0,0,1.)))
        side = np.where(side[:,2:]<-.02,-side,side) if spin is None else side
        for i in range(1,len(side)):
            if side[i]@side[i-1]<0:
                side[i] = -side[i]
        other = np.cross(side,on)
        a = tau*np.arange(n)/n
        r = np.broadcast_to(np.asarray(radii,float),(len(p),))[:,None,None]
        strands = np.cos(3*a[None,:]-tau*np.arange(len(p))[:,None]/pitch)
        r = r*(1+.09*bool(lay)*strands[:,:,None])
        rings = p[:,None]+(side[:,None]*np.cos(a)[None,:,None]+other[:,None]*np.sin(a)[None,:,None])*r
        tone = np.repeat((.62*np.cos(a))[None],len(p),0)*np.sign(side[:,2:]+1e-6)
        tone = np.clip(tone+lay*strands+(0 if wash is None else np.asarray(wash)[:,None]),-1,1)
        if name not in self.parts:
            # Built straight first: which side of it is the outside is worked out once, and a line that is still folded in his fist has none.
            straight = np.stack([0*a[None]+np.arange(len(p))[:,None],np.broadcast_to(np.cos(a),(len(p),n)),np.broadcast_to(-np.sin(a),(len(p),n))],2)
            self.painted(name,parent,straight,paint,tone)
        ob = self.painted(name,parent,rings,paint,tone)
        self.wash(ob,tone.ravel())
        return ob

    # ---- fields ----
    @staticmethod
    def ways(fist, points):
        """A line as the way it points at each part of its length, radians up from ahead, and how long it is, mm."""
        if isinstance(points,dict):
            p = np.array([(fist[0],fist[1]),*((fist[0]+a*STREET,fist[1]+b*STREET) for a,b in points['hand'])])
        else:
            p = np.array([(fist[0],fist[1]),*((a*STREET,b*STREET) for a,b in points)])
        k = len(p)
        fine = catmull(k,(k-1)*24+1)@p
        run = np.r_[0,np.cumsum(np.hypot(*np.diff(fine,axis=0).T))]
        even = np.stack([np.interp(np.linspace(0,run[-1],NODES+1),run,fine[:,i]) for i in (0,1)],1)
        d = np.diff(even,axis=0)
        return np.unwrap(np.arctan2(d[:,1],d[:,0])), run[-1]

    def asked(self, clip, frame):
        second = clip.get('stance')=='circuit'
        found = dict(fallen=-1.,slide=0.,spin=0.,air=float(self.read(clip,'air',0.,frame)),behind=0.,plant=0.,roll=0.,
                     wound=float(self.read(clip,'wound',0. if second else 1.,frame)), lit=float(self.read(clip,'lit',.8 if second else .15,frame)),
                     stir=float(self.read(clip,'stir',0.,frame)), loose=float(self.read(clip,'loose',-1.,frame)))
        found.update({name:self.read(clip,name,default,frame) for name,default in dict(hands='right',left='fist',right='fist').items()})
        frames = clip['frames']
        for field in ('lash','off_lash'):
            line = clip.get(field)
            if line is None:
                found[field] = []
                continue
            each = [line]*len(frames) if isinstance(line,dict) or isinstance(line[0],tuple) else line
            assert len(each)==len(frames), (field,'one line, or one per exposure',len(each),len(frames))
            turns = clip.get(field.replace('lash','way')) or [None]*len(frames)
            keys = sorted({f:(e,o) for f,e,o in zip(frames,each,turns)}.items())
            i = max((i for i,(f,_) in enumerate(keys) if f<=frame),default=0)
            j = min(i+1,len(keys)-1)
            a, b = keys[i][0], keys[j][0]
            t = min(1,max(0,(frame-a)/(b-a))) if b>a else 0.
            found[field] = [((keys[i][1][0],None),1-t),(keys[j][1],t)]
        return found

    def snapshot(self):
        return {**RaikonCostume.snapshot(self), 'clip':self.clip, 'frame':self.now, 'fields':self.asked(self.clip,self.now)}

    def settle_fields(self, frame):
        self.fields = self.asked(self.clip,frame)
        if not self.tween:
            return
        before, after, t = self.tween
        if before['clip'] is after['clip'] and abs(after['frame']-before['frame'])<=1:
            return
        a, b = (state['fields'] if state['clip'] is not self.clip else self.fields for state in (before,after))
        found = {}
        for name,v in a.items():
            if name.endswith('lash'):
                found[name] = [(e,w*(1-t)) for e,w in v]+[(e,w*t) for e,w in b[name]]
            else:
                found[name] = v+(b[name]-v)*t if isinstance(v,float) else (v if t<.5 else b[name])
        self.fields = found

    def line_from(self, field, hand):
        """The points of a line in the picture, from the fist to the end of its cable, mm: (ahead, up), and the way it points at each."""
        entries = [(e,w) for e,w in self.fields[field] if w>1e-6 and e[0] is not None]
        if not entries:
            return None
        total, way, long, first = 0., 0., 0., None
        for (points,turns),w in entries:
            a, l = self.ways((-hand.y,hand.z),points)
            if first is None:
                first = a
            else:
                # The shorter way round, unless the exposure says which: over his head the angle falls, under him it rises.
                by = float((first-a).mean()/tau)
                a = a+tau*(round(by) if turns is None else floor(by) if turns=='over' else ceil(by))
            total, way, long = total+w, way+a*w, long+l*w
        way, long = way/total, long/total-HEAD
        s = (np.arange(NODES)+.5)/NODES
        # At full speed a line on its way from one place to the other would be longer than his picture is wide: it pays out no further than that.
        ends = np.array((-hand.y,hand.z))+np.cumsum(np.stack([np.cos(way),np.sin(way)],1)*(long/NODES),0)
        far = np.abs(ends[:,0]).max()
        if far>SIDE:
            long *= max(.3,(SIDE-abs(hand.y))/max(1.,far-abs(hand.y)))
        up = hand.z+(ends[:,1].max()-hand.z)*(min(1.,(SIDE-abs(hand.y))/max(1.,far-abs(hand.y))) if far>SIDE else 1.)
        if up>TOP:
            long *= max(.3,(TOP-hand.z)/max(1.,up-hand.z))
        phase = pi*(self.now-min(self.clip['frames']))/max(1,max(self.clip['frames'])-min(self.clip['frames'])) if self.clip.get('pendulum') else self.now*.35
        way = way+self.fields['stir']*.16*s**1.5*np.sin(5.2*s-1.6*np.cos(phase)+(1.3 if field=='off_lash' else 0))
        p = np.array((-hand.y,hand.z))+np.r_[np.zeros((1,2)),np.cumsum(np.stack([np.cos(way),np.sin(way)],1)*(long/NODES),0)]
        if self.fields['air']<.5:
            p[1:,1] = np.maximum(p[1:,1],2.3)
        return p, long

    # ---- a drawing ----
    def step(self, frame, travel, cuffs, draw):
        hip = self.position('Hips')
        speed, spin = self.advance(hip+travel,self.frame('Hips')@X)
        self.now = frame
        self.settle_fields(frame)
        self.strength = self.blow(frame)*.5
        self.fallen = -1.
        self.open = self.fields['wound']<.5
        self.bare = self.open
        self.stack = self.sections()
        self.legs_now = {side:[self.position(side+n) for n in ('UpLeg','Leg','Foot')] for side in SIDES}
        self.skirt(frame,travel,speed,spin,draw)
        self.arms_now = self.reach_arms(frame) if draw else {side:(self.position(side+'Arm'),self.position(side+'ForeArm'),self.grip(side),None) for side in SIDES}
        self.trails(frame,travel,speed,spin,draw)
        if not draw:
            return
        self.trunk()
        self.belts()
        for side in SIDES:
            self.leg(side)
        self.great_arm()
        self.arm('Left')
        self.back()
        self.crown()
        self.strike_lines()
        for name,bone in (('Mask','Head'),('Right boot','RightFoot'),('Left boot','LeftFoot')):
            self.contour(name,self.frame(bone).inverted()@X)
        for key,ob in self.outer.items():
            ob.hide_render = self.parts[key[:-8]].hide_render
        q = self.frame('Head')
        self.eyes.hide_render = not self.clip.get('wake',-1e9)<=frame<self.clip.get('dies',1e9)
        self.eye_facing = (q@Y).x>-.3
        near = -1 if (q@X).x>=0 else 1
        self.eye = (self.position('Head')+q@(self.skull+skin(.72*near,5.8)))*.001

    # ---- trunk ----
    def sections(self):
        hips, low, mid, high = (self.frame(n) for n in ('Hips','Spine','Spine1','Spine2'))
        a, b, c, d, neck = (self.position(n) for n in ('Hips','Spine','Spine1','Spine2','Neck'))
        # Centre, frame, half width, front, back: narrow in the belly, and all of him in the back.
        return [(a+hips@V((0,0,-1.5)),hips,9.2,8.0,8.8), (a.lerp(b,.75),low,8.6,8.0,8.4), (c,mid,9.6,8.4,9.8),
                (d,high,12.4,9.4,12.6), (d.lerp(neck,.5),high,13.4,9.2,13.4), (d.lerp(neck,.86),high,10.6,6.8,11.0),
                (neck+high@V((0,0,1.0)),high,5.8,5.2,6.6)]

    def trunk(self):
        super().trunk()
        # The collar of the coat, lined dark, crossed over the breast.
        band = Shape()
        for sign in (1,-1):
            path = [self.at(k,deg*sign,1.0+(.5 if sign<0 else 0)) for k,deg in ((5.5,150),(5.75,100),(5.5,62),(4.8,38),(4.0,22),(3.0,6),(2.2,-10))]
            path = smooth(path)
            rings = []
            for i,p in enumerate(path):
                on = (path[min(len(path)-1,i+1)]-path[max(0,i-1)]).normalized()
                middle = self.stack[4][0]
                out = (p-middle-on*(p-middle).dot(on)).normalized()
                side = on.cross(out)
                rings.append([p-side*1.9-out*.5,p-side*1.8+out*.5,p+side*1.8+out*.5,p+side*1.9-out*.5])
            band.toned(lambda: band.loft(rings,lambda i,j: 'lining'),np.array([[-.5,.45,-.1,-.6]]*len(rings)))
        self.articulated('Collar','Spine2',band).hide_render = self.open
        if self.open:
            self.ribs()
        elif 'Ribs' in self.parts:
            self.parts['Ribs'].hide_render = True
        # Three turns of cable round his neck.
        neck, chest = self.position('Neck'), self.frame('Spine2')
        coil = Shape()
        for k,(z,r,lean) in enumerate(((-1.0,9.0,.10),(1.5,8.0,.02),(3.7,7.0,-.08))):
            path = []
            for i in range(34):
                a = tau*i/34
                path.append(neck+chest@V((r*1.02*sin(a),-r*.92*cos(a)+1.4,z+lean*r*cos(a)*2.2+.35*sin(2*a+k))))
            cable(coil,path,1.45,.05-.1*k,loop=True,n=9)
        self.articulated('Neck cable','Spine2',coil)

    def ribs(self):
        """What the coat hid: pipes for ribs, from the one along his spine round to a bronze plate at his breast."""
        bars = Shape()
        for sign in (-1,1):
            for i in range(5):
                k0 = 4.55-.46*i
                path = [self.at(k0-(.62+.10*i)*t**1.6,sign*(172-(142+4*i)*t),.75+.55*sin(pi*t)) for t in np.linspace(0,1,17)]
                cable(bars,path,1.05-.05*i,.05,paint='copper',n=9)
                for t in (5,11):
                    on = (path[t+1]-path[t-1]).normalized()
                    u, v = axes(on,X)
                    turned(bars,path[t],u,v,[(-.75,1.1),(-.7,1.65),(.7,1.65),(.75,1.1)],['bronzelit']*3,12)
        plate = [self.at(k,0,1.7) for k in np.linspace(4.5,1.9,12)]
        cable(bars,plate,[1.5]*2+[1.9]*8+[1.4]*2,.1,paint='bronze',n=10)
        for k in (4.35,3.6,2.85,2.15):
            stud(bars,self.at(k,0,3.2),(self.at(k,0,4)-self.at(k,0,3)).normalized(),1.0,'bronzelit')
        self.articulated('Ribs','Spine1',bars).hide_render = False

    def belts(self):
        """Shut, five turns of cable round his belly, tied with twine. Open, the rope that holds up his coat. Under both a black sash."""
        n = 48
        rows = [(.62,.3),(.68,1.2),(1.0,1.5),(1.4,1.4),(1.66,1.2),(1.72,.3)]
        self.painted('Sash','Hips',self.wall([k for k,_ in rows],np.arange(n)*360/n,np.array([[l+.10*sin(j*1.7+k*4) for j in range(n)] for k,l in rows])),'wrap',np.array([[(-.5,.1,.3,-.1,.3,-.4)[i]+.2*sin(j*.9+i) for j in range(n)] for i in range(len(rows))]))
        coil = Shape()
        for i in range(5):
            path = [self.at(.78+.33*i+.10*cos(radians(d)*1+.5+i*.3),d,2.2+.25*sin(radians(d*2)+i)) for d in range(0,360,9)]
            cable(coil,path,1.62,.12*(noise(i+4)-.5),loop=True,n=9)
        for d in (-62,28,150):
            for j in (-1,0,1):
                path = [self.at(k,d+6.4*j,l) for k,l in ((.50,1.4),(.60,3.3),(.85,4.2),(1.5,4.3),(2.1,4.1),(2.34,3.0),(2.42,1.2))]
                coil.toned(lambda: coil.cord(smooth(path),.68,'twine',n=6),.2-.1*abs(j))
        self.articulated('Belly cable','Hips',coil).hide_render = self.open
        rope = Shape()
        for s in range(2):
            path = []
            for i in range(90):
                deg = 360*i/90
                out = (self.at(1.15,deg,4)-self.at(1.15,deg,2)).normalized()
                up = (self.at(1.4,deg,2)-self.at(.9,deg,2)).normalized()
                a = tau*(14*i/90+s/2)
                path.append(self.at(1.15,deg,2.9)+out*(1.1*cos(a))+up*(1.15*sin(a)))
            rope.toned(lambda: rope.cord(path,1.3,'rope',n=8,loop=True),np.tile(np.array([.1,.45,.55,.2,-.3,-.6,-.6,-.2]),(90,1)))
        self.articulated('Rope','Hips',rope).hide_render = not self.open

    # ---- what hangs and trails ----
    def skirt(self, frame, travel, speed, spin, draw):
        """The skirts of his coat, cut short ahead and falling behind him to his calves in torn tails. Gonryu's kosode in another cut."""
        q = self.frame('Hips')
        down, lying = self.fall()
        links = 6
        limbs = self.capsules_of(travel,1.0)
        long = 18.5
        chains = []
        for c in range(SKIRT):
            deg = 360*c/SKIRT
            root = self.at(self.HUNG,deg,1.4)+travel
            out = q@radial(radians(deg))
            size = long*(1+.10*sin(deg*.05+1)+.95*max(0,-cos(radians(deg)))**1.5-.30*max(0,cos(radians(deg)))**4)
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
        hem = np.array([.5*noise(i//2+3)+.5*noise(i//7+11) for i in range(fine)])
        for i in range(fine):
            if hem[i]<1:
                run, t = grid[i].copy(), np.linspace(0,(.76+.24*hem[i])*(rows-1),rows)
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

    def mast_top(self, name):
        origin, turn = self.mast_at(name)
        return origin+turn@self.weights[name]

    def mast_at(self, name):
        """Where a pipe on his back stands: with his chest, but never upright. Whenever he straightens it leans back behind him."""
        chest, foot = self.frame('Spine2').to_matrix(), V(MASTS[name][0][0])
        way = chest@(V(MASTS[name][0][-1])-foot)
        more = max(0,min(radians(50),radians(34 if name=='tall' else 58)-atan2(way.y,way.z)))
        lean = atan2(way.y,way.z)%tau
        if lean>radians(94):
            more = radians(94)-lean             # and on his back they lie along the deck behind his head, not in it
        turn = Matrix.Rotation(-more,3,'X')@chest
        origin = self.position('Spine2')+chest@foot-turn@foot
        low = min((origin+turn@V(p)).z for p in MASTS[name][0])
        return origin+Z*max(0,5.5-low), turn

    def trails(self, frame, travel, speed, spin, draw):
        """The lines he drags behind him: from each insulator down over his back and along the deck, one out of the hank, one from his belt. Their ends are torn to bare copper."""
        q, chest = self.frame('Hips'), self.frame('Spine2')
        for name in MASTS:
            if name not in self.weights:
                self.weights[name] = mast(*MASTS[name]).end
        limbs = self.capsules_of(travel,1.8)
        back = chest@Y
        back = V((back.x*.2,max(.5,back.y),0)).normalized()
        belt = self.at(.8,-128,3.2) if hasattr(self,'stack') else self.position('Hips')
        specs = (('Line tall',self.mast_top('tall'),113.,22,1.25,.50,(-7,.52)),('Line short',self.mast_top('short'),50.,14,1.1,.30,(3,.22)),
                 ('Line belt',belt,50.,12,1.0,.15,(-9,.5)),('Line hem',self.at(.9,150,3.),64.,12,1.05,.25,(6,.5)))
        for number,(name,root,long,links,r,lift,(aside,bow)) in enumerate(specs):
            # It leaves its bell upward, bows over and falls to the deck, and lies along it behind him.
            p, step = root+travel, long/links
            guide = [p]
            way = (back*.75+Z*lift).normalized()
            for i in range(links):
                t = (i+1)/links
                p = guide[-1]
                ground = 1.5+travel.z*0
                low = p.z<=ground+step*.35
                fall = (back*(bow+.5*speed)-Z*(.35+2.2*t)).normalized()
                along = (back+X*((aside+root.x*0-(p.x-root.x))*.02)+Z*.0).normalized()
                way = (way*.45+(along if low else fall)*.75).normalized()
                gust = X*0+Z*(.10*self.wave(frame,.21+.02*number,number*1.9-5*t))
                p = p+(way+gust*(0 if low else 1)).normalized()*step
                p.z = max(p.z,ground)
                guide.append(p)
            path = self.solve(name,guide,V((0,.02+.15*speed,-.18)),.26,.74,limbs,ground,leash=24)
            if not draw:
                continue
            path = np.array([tuple(p-travel) for p in path])
            n = 72
            path = catmull(len(path),n)@path
            far = np.argmax(path[:,1]>BEHIND) if (path[:,1]>BEHIND).any() else 0
            if far:
                # Thrown back he drags it out of the picture: it ends where the picture does.
                end = far-(path[far,1]-BEHIND)/max(1e-6,path[far,1]-path[far-1,1])
                path = np.stack([np.interp(np.linspace(0,end,n),np.arange(n),path[:,k]) for k in range(3)],1)
            path[:,2] = np.maximum(path[:,2],r+.3)
            t = np.arange(n)
            band = t%12>9
            self.tubes(name,'Hips',path,r+.22*band+(t>n-4)*-.5,lambda i,j: 'copper' if i>=n-5 else 'twine' if i%12>9 else 'cable',np.where(band,.1,.0),n=15,lay=LAY,pitch=5.)
            # The wires at its end.
            frayed, end = Shape(), V(path[-1])
            on = (V(path[-1])-V(path[-4])).normalized()
            for k in range(4):
                a = (k-1.5)*.42
                w = (on+Z*sin(a)*.8+X*.3*(k%2)).normalized()
                tip = end+w*(4.2+1.4*noise(k+number))
                tip.z = max(tip.z,.5)
                cable(frayed,[end-on*.4,end+w*2,tip],[.42,.36,.10],paint='copper',n=6)
            self.articulated(name+' wires','Hips',frayed)

    # ---- arms ----
    def reach_arms(self, frame):
        chest, out = self.frame('Spine2'), {}
        for side in ('Right','Left'):
            sign = -1 if side=='Right' else 1
            joint, bend, hand = self.position(side+'Arm'), self.position(side+'ForeArm'), self.grip(side)
            shoulder = joint+chest@(V((-8.4,-1.0,4.2)) if side=='Right' else V((3.6,.4,-.6)))
            up, low = (bend-joint).normalized(), (hand-bend).normalized()
            a, b = LONG[side]
            elbow = shoulder+up*a
            elbow = self.beside(side,elbow,20. if side=='Right' else 14.5,13)
            hand = elbow+low*b
            hand = self.beside(side,hand,21. if side=='Right' else 15.,14)
            if self.fields['air']<.5:
                # The great fist is as big as his head, and it lies on the stones, not in them.
                hand.z = max(hand.z,(12. if side=='Right' else 4.2))
                elbow.z = max(elbow.z,14. if side=='Right' else 5.)
            found = self.line_from('lash' if side=='Right' else 'off_lash',hand)
            self.lines[side] = found
            haft = None
            if found:
                p = found[0]
                d = p[3]-p[0]
                haft = V((0,-d[0],d[1])).normalized()
            out[side] = shoulder, elbow, hand, haft
        self.turn_now = Matrix.Identity(3)
        return out

    def great_arm(self):
        shoulder, elbow, hand, haft = self.arms_now['Right']
        chest = self.frame('Spine2')
        up, low = (elbow-shoulder).normalized(), (hand-elbow).normalized()
        def facing(axis, back=-X):
            """Axes with z along the limb and -x to the camera."""
            u = (-back)-axis*(-back).dot(axis)
            u = u.normalized() if u.length>.1 else axis.orthogonal().normalized()
            return u, axis.cross(u), axis
        way = (chest@V((-.62,-.10,.62))-up*.45).normalized()
        self.rigid('Shoulder cap','Spine2',shoulder_cap,shoulder+way*1.5,facing(way,chest@V((0,-1,0))))
        a, b = LONG['Right']
        self.rigid('Winding','RightArm',lambda: winding(a-9.6),shoulder+up*7.2,facing(up))
        across = up.cross(low)
        across = across.normalized() if across.length>.12 else X
        across = across if across.x>0 else -across
        across = (across+X*1.2).normalized()
        self.rigid('Elbow joint','RightForeArm',elbow_joint,elbow,facing(across,up))
        long = b-12.0
        self.rigid('Conduit','RightForeArm',lambda: conduit(long),elbow+low*3.6,facing(low))
        # His wrist, black, in the mouth of the pipe.
        mouth = elbow+low*(3.6+long)
        wrist = [mouth-low*1.5,mouth.lerp(hand,.45),hand-low*2.4]
        self.tubes('Wrist','RightForeArm',[tuple(p) for p in smooth(wrist)],[5.4,5.2,5.0,4.8,5.0],'skin',n=16)
        RaikonCostume.hand(self,'Right',elbow,hand,haft,low)
        # The line comes out beside it and goes through his fist.
        if haft:
            side = (-X-low*(-X).dot(low)).normalized()
            start = mouth+side*7.4-low*1.0
            behind = hand-haft*7.5
            path = smooth(smooth([start,start+low*3.4+side*2.2-haft*2.5,behind-haft*1.2+side*1.2+low*.6,behind+haft*3.0,hand]))
            self.tubes('Feed','RightForeArm',[tuple(p) for p in path],1.95,'cable',n=15,lay=LAY,pitch=4.).hide_render = False
        elif 'Feed' in self.parts:
            self.parts['Feed'].hide_render = True

    # ---- his back and his head ----
    def back(self):
        chest, at = self.frame('Spine2'), self.position('Spine2')
        path = [self.at(k,180,l) for k,l in ((.9,1.0),(1.6,1.5),(2.4,1.9),(3.2,2.1),(4.0,2.1),(4.8,1.6),(5.5,.6))]
        path = np.array([tuple(p) for p in path])
        n = 60
        path = catmull(len(path),n)@path
        i = np.arange(n)
        ring = i%9<2
        self.tubes('Spine pipe','Spine1',path,2.5+1.1*ring,lambda i,j: 'bronzelit' if i%9<2 else 'bronze',np.where(ring,.2,-.05),n=14)
        for name in MASTS:
            self.rigid('Mast '+name,'Spine2',lambda name=name: mast(*MASTS[name]),*self.mast_at(name))
        wound = self.fields['wound']
        if wound>.02 or 'Hank' in self.parts:
            # Its coils always lie half toward us: seen on edge they would be a heap.
            axis, up = (chest@X).lerp(X,.6).normalized(), chest@Z
            up = (up-axis*up.dot(axis)).normalized()
            place = at+chest@V((-3.0,15.0,-3.5))
            if wound<.999:
                # Hauled over his head by the small hand, and turned over as it goes.
                t = 1-wound
                hand = self.arms_now['Left'][2]
                goal = hand+V((0,-3,-4))
                place = place.lerp(goal,t*t*(3-2*t))+Z*(20*sin(pi*min(1,t)))
                up = Matrix.Rotation(radians(115*t),3,'X')@up
            lying = min(1,max(0,((chest@-Y).z-.30)/.45))          # on his back, not bowed
            if lying>0:
                # Beside him on the deck, spread as a coil spreads that is dropped.
                u = lying*lying*(3-2*lying)
                axis = axis.lerp(Z,u).normalized()
                up = (up-axis*up.dot(axis)).normalized()
                place = V((place.x-10*u,place.y-4*u,place.z*(1-u)+7*u))
                high = 21.5*max(0,1-axis.z*axis.z)**.5+12*abs(axis.z)*(1-.5*u)
                place.z = max(place.z,high+.8)+8.5*max(0,sin(pi*u))**.8     # half turned over, its loose turns hang lowest
            self.rigid('Hank','Spine2',hank,place,(axis,up.cross(axis),up))
            if lying>0:
                self.parts['Hank'].matrix_world = self.parts['Hank'].matrix_world@Matrix.Diagonal((1-.5*u,1,1,1))
            self.parts['Hank'].hide_render = wound<.35
        self.loose()

    TURNS = ((-44,-12,18,.0),(-20,-20,22,.10),(-2,-17,19,.22),(22,-22,22,.05),(44,-14,18,.16),(8,12,20,.12))       # of the hank on the deck: ahead of him, toward us, how wide, how late

    def loose(self):
        """The turns of the hank as they fall round him and lie there."""
        t = self.fields['loose']
        if t<0:
            for k in range(len(self.TURNS)):
                if f'Turn {k}' in self.parts:
                    self.parts[f'Turn {k}'].hide_render = True
            return
        hand, hip = self.arms_now['Left'][2], self.position('Hips')
        n = 48
        a = tau*np.arange(n+1)/n
        for k,(ahead,near,wide,late) in enumerate(self.TURNS):
            u = min(1,max(0,(min(t,1)-late)/(1-late)))
            u = u*u
            size = wide*(1-max(0,t-1-late*.6)/(1-late*.6)) if t>1 else wide
            tip = radians(24+58*(1-u)+9*sin(k*2.1))                                  # how far it still stands up
            lies = np.array((near,-ahead,0.))*(1 if t<=1 else max(.2,2-t))
            middle = np.array(tuple(hand))*(1-u)+(np.array((hip.x,hip.y,0.))+lies)*u
            out = np.stack([size*np.sin(a)*cos(tip)*.8,size*np.cos(a),size*np.sin(a)*sin(tip)],1)*(1+.05*np.sin(3*a+k))[:,None]
            path = middle+out
            path[:,2] = np.maximum(path[:,2],2.2+.6*(k%3))
            band = np.arange(n+1)%12>9
            self.tubes(f'Turn {k}','Hips',path,1.8+.24*band,lambda i,j: 'twine' if i%12>9 else 'cable',np.where(band,.1,.0),n=15,lay=LAY,pitch=5.).hide_render = size<1.5

    def crown(self):
        at, q = self.position('Head'), self.frame('Head')
        turn, origin = q.to_matrix(), at+q@self.skull
        self.rigid('Cowl','Head',cowl,origin,turn)
        lean = turn@Matrix.Rotation(radians(16),3,'X')
        foot = origin+q@V((0,-8.6,12.6))
        frame, panes = (lambda k: lambda: lantern()[k])(0), (lambda k: lambda: lantern()[k])(1)
        self.rigid('Lantern','Head',frame,foot,lean)
        self.rigid('Lantern panes','Head',panes,foot,lean)
        self.lamp = foot+lean@V((0,0,4.6))
        lit = self.fields['lit']
        for ramp,a,b in zip(sorted(self.pane,key=lambda e:e.position),WARM,LIVE if lit>=0 else OUT):
            ramp.color = (*srgb(tuple(x+(y-x)*abs(lit) for x,y in zip(a,b))),1)

    # ---- the lines ----
    def strike_lines(self):
        scale = self.rig.matrix_world.to_scale()
        for number,side in enumerate(('Right','Left')):
            name, found, held = ('Line','Off line')[number], self.lines[side], self.held[number]
            weapon = ('Held weapon','Held off weapon')[number]
            hand = self.arms_now[side][2]
            fist, copper = self.ends[number*2:number*2+2]
            fist.location = hand/1000
            held.hilt, held.tip = fist, copper
            ob = self.parts[weapon]
            if not found:
                copper.location = hand/1000
                held.at = 'none'
                for part in (name,weapon):
                    if part in self.parts:
                        self.parts[part].hide_render = True
                        if part+' contour' in self.outer:
                            self.outer[part+' contour'].hide_render = True
                held.world = Matrix.LocRotScale(hand/1000,None,scale)
                continue
            p, long = found
            run = np.linspace(0,long,len(p))
            away = np.arange(MOST)*STEP                       # from the copper back to the fist
            s = long-away
            s = np.where(s<0,-3*(1-np.exp(s/40)),s)
            read = lambda s: np.stack([np.interp(s,run,p[:,k]) for k in (0,1)],1)+np.minimum(s,0)[:,None]*(p[1]-p[0])/np.linalg.norm(p[1]-p[0])
            q = read(s)
            x = np.full(MOST,hand.x)
            path = np.stack([x,-q[:,0],q[:,1]],1)
            path[:,2] = np.maximum(path[:,2],np.where(s>4,1.6+.0085*away,-99))
            k = np.arange(MOST)
            band = k%14>10
            r = 1.45+.0062*np.minimum(away,120)+np.where(band,.36,0)
            r = np.where(s<0,.6,r)
            self.tubes(name,side+'Hand',path,r,lambda i,j: 'twine' if i%14>10 else 'cable',np.where(band,.15+.25*(k%2),.0),n=18,spin=True,lay=LAY,pitch=7.)
            end, on = V(path[0]), V(path[0])-V(path[4])
            on = on.normalized()
            if self.fields['air']<.5 and end.z+on.z*HEAD<1.2 and on.z<0:
                z = max(-1,min(0,(1.2-end.z)/HEAD))
                on = (V((0,on.y,0)).normalized()*(1-z*z)**.5+Z*z)
            end.z = max(end.z,4.4) if self.fields['air']<.5 else end.z
            turn = Matrix((on,X,on.cross(X))).transposed()
            held.world = Matrix.LocRotScale(end/1000,turn.to_quaternion(),scale)
            copper.location = (end+on*HEAD)/1000
            hull = ob.modifiers['Ink contour']
            if not ob.data.attributes.get('tone'):
                self.wash(ob,held.solid.tones)
                ob.data.polygons.foreach_set('use_smooth',[True]*len(ob.data.polygons))
                ob.data.set_sharp_from_angle(angle=radians(36))
            hull.thickness = -INNER*self.ink
            self.contour(weapon,turn.transposed()@X)
            ob.hide_render = False
            self.outer[weapon+' contour'].hide_render = False
            LOG.append((self.clip,self.exposure,self.now,side,[(round(float(a),2),round(float(b),2)) for a,b in p],(round(-(end+on*HEAD).y,2),round((end+on*HEAD).z,2)),(round(-self.lamp.y,2),round(self.lamp.z,2)),
                        [(round(-t.y,2),round(t.z,2)) for t in (self.mast_top('tall'),self.mast_top('short'))]))

    def anchors(self):
        """Points for effects that the bones do not know, metres: his eyes, his arms as they are drawn, the mouth of the pipe on his great arm (guard) and his lantern (scabbard)."""
        q, root = self.frame('Head'), self.position('Head')
        near = -1 if (q@X).x>=0 else 1
        eye = lambda side: root+q@(self.skull+skin(.72*side,5.8,.4))
        aside = min(1,abs((q@Y).y))
        arms = {name+side[0]:self.arms_now[side][k]/1000 for side in SIDES for name,k in (('elbow',1),('hand',2))}
        _, elbow, hand, _ = self.arms_now['Right']
        return dict(eyes=((eye(1)+eye(-1))*.5).lerp(eye(near),aside)/1000, guard=(elbow+(hand-elbow)*.72)/1000, scabbard=self.lamp/1000, **arms)


LOG = []        # every line that was drawn, for the design sheet (moro_proof.py): clip, exposure, source frame, side, its points, the copper, the lantern, the two bells
