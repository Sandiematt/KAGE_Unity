"""Tenkai, the split heaven, in Kage's hands: the greatsword of docs/reference/final-act-weapons/09-tenkai.png parted down its middle into two long swords. 49 mm to the metre.

Kuro, the night, is in the right hand: a broad straight blade of black obsidian with one edge, stepped along its back, with gold in its cracks, a clipped point and the black sun at its root.
Shiro, the day, is in the left: slimmer, both sides running into a needle, one half pearl and the other in lilac shade, a broken line of colours between them and a crystal at its root.
Each has the half of the gold and black guard that was on its side: Kuro's horn sweeps up over its back (+Z), Shiro's under its edge (-Z). Red silk with black lozenges, gold pommels, torn streamers.
"""
from math import cos, pi, radians, sin
from mathutils import Vector as V
from characters.kage_heavy_parts import HeavyCostume
from costume import X, Y, Z
from parts import Solid

POMMEL, COLLAR, GUARD, ROOT, TIP = -9.8, 3.0, 4.6, 7.0, 56.0       # mm along either sword from the middle of the fist that holds it
# x, the back, the edge, and half the thickness
KURO = ((ROOT,3.0,-3.5,.95),(12.4,3.0,-3.6,.95),(12.9,3.9,-3.6,.95),(25.4,3.9,-3.7,.9),(26.1,3.1,-3.7,.9),(38.4,3.1,-3.6,.82),(39.1,2.4,-3.6,.8),(47.0,2.4,-3.35,.7),(TIP,2.2,1.7,.1))
SHIRO = ((ROOT,1.5,-1.7,.8),(9.0,2.4,-2.6,.85),(14,2.55,-2.75,.85),(30,2.3,-2.5,.75),(42,1.95,-2.15,.6),(TIP,.1,-.12,.08))


def along(rows, x):
    """The back, the edge and the half thickness of a blade at x."""
    for a, b in zip(rows,rows[1:]):
        if x<=b[0]:
            t = max(0,(x-a[0])/(b[0]-a[0]))
            return [u+(v-u)*t for u,v in zip(a[1:],b[1:])]
    return rows[-1][1:]


def blade(w, rows, cuts, thick, tones, step=2.4):
    """One blade. Across it, from its back to its edge, the faces meet at the shares cuts and are thick (a share of the half thickness) there. tones: a paint between every two of them, or
    a function of x that gives it. Both faces are alike."""
    xs = []
    for a, b in zip(rows,rows[1:]):
        n = max(1,round((b[0]-a[0])/step))
        xs += [a[0]+(b[0]-a[0])*i/n for i in range(n)]
    xs.append(rows[-1][0])
    rings, m = [], len(cuts)
    for x in xs:
        back, edge, half = along(rows,x)
        side = [(half*k,back+(edge-back)*c) for c,k in zip(cuts,thick)]
        rings.append([V((x,-y,z)) for y,z in side]+[V((x,y,z)) for y,z in side[::-1]])
    def tone(i, j):
        k = j if j<m-1 else m-2 if j==m-1 else 2*m-2-j if j<2*m-1 else 0
        t = tones[k]
        return t((xs[i]+xs[min(i+1,len(xs)-1)])/2) if callable(t) else t
    w.loft(rings,tone)


def on(rows, x, c):
    """A spot at the share c from the back to the edge, and how far the face stands out there at the most."""
    back, edge, half = along(rows,x)
    return back+(edge-back)*c, half


def seam(w, spots, wide):
    """A crack of gold over both faces of Kuro. spots: (x, share from its back to its edge)."""
    for s in (-1,1):
        path = []
        for x, c in spots:
            z, half = on(KURO,x,c)
            path.append(V((x,s*(half+.08),z)))
        w.cord(path,[wide*(.6+.4*sin(pi*(i+.5)/len(path))) for i in range(len(path))],'vein',n=5)


def flake(w, rows, x, c, long, wide, lean, paint):
    """A flat splinter of light on both faces."""
    z, half = on(rows,x,c)
    for s in (-1,1):
        y = s*(half+.05)
        ring = lambda k, d: [V((x-long/2*k,y+d,z+lean*k)),V((x+.3,y+d,z-wide*k)),V((x+long/2*k,y+d,z-lean*k)),V((x-.3,y+d,z+wide*k))]
        w.loft([ring(1,-s*.3),ring(.88,0)],[paint])


def hilt(w, side):
    """Everything behind the blade. side: 1 when the horn of the half guard is on the back, -1 when it is on the edge."""
    w.profile(V(),Y,Z,[(POMMEL-3.4,.25,.3),(POMMEL-1.9,1.65,1.85),(POMMEL-.4,1.95,2.2),(POMMEL+.9,1.2,1.3)],['goldlit','goldmid','golddark','goldmid'],bevel=.5)
    w.profile(V(),Y,Z,[(POMMEL+.7,1.6,1.75),(POMMEL+1.9,1.6,1.75)],['goldlit'],bevel=.6)
    first, last, n = POMMEL+1.8, COLLAR, 6
    w.profile(V(),Y,Z,[(first+(last-first)*i/(2*n),1.12,1.36) for i in range(2*n+1)],lambda i,j: 'silkdark' if (i+j//2)%4==0 else 'silk' if (i+j//2)%2 else 'silklit',n=16)
    for i in range(n):
        x = first+(last-first)*(i+.5)/n
        for s in (-1,1):
            y = s*1.18
            w.loft([[V((x-.78,y-s*.25,0)),V((x,y-s*.25,-.86)),V((x+.78,y-s*.25,0)),V((x,y-s*.25,.86))],
                    [V((x-.66,y+s*.12,0)),V((x,y+s*.12,-.74)),V((x+.66,y+s*.12,0)),V((x,y+s*.12,.74))]],['lozenge'])
    w.profile(V(),Y,Z,[(COLLAR-.1,1.6,1.8),(COLLAR+.3,1.95,2.2),(COLLAR+1.2,1.95,2.2),(COLLAR+1.5,1.6,1.8)],['goldlit','goldmid','golddark'],bevel=.6)
    # the half guard: a black roof with gold eaves. The long end sweeps up toward the point, the short one is where the other half broke off
    rings, m = [], 20
    for i in range(m+1):
        t = -.34+1.34*i/m
        rise, half = 5.6*max(0,t)**2.3, 1.75*(1-.94*max(0,t)**3)+.08
        mid, deep = GUARD+.9+rise, 1.3*(1-.5*t*t)
        inset = .55*min(1,half)
        ring = [(mid-half,-deep*.5),(mid-half+inset,-deep),(mid+half-inset,-deep),(mid+half,-deep*.5),(mid+half,deep*.5),(mid+half-inset,deep),(mid-half+inset,deep),(mid-half,deep*.5)]
        rings.append([V((x,y,side*10.2*t)) for x,y in ring])
    if side<0:
        rings = [r[::-1] for r in rings]
    faces = ('goldlit','roof','goldmid','goldmid','goldmid','roof','goldlit','golddark')
    w.loft(rings,lambda i,j: ('goldmid' if not 1<=i<m-1 else faces[j if side>0 else (6-j)%8]))
    w.profile(V((0,0,side*5.8)),Y,Z,[(GUARD-2.2,.95,1.05),(GUARD-.9,.95,1.05),(GUARD-.7,.65,.7),(GUARD+.4,.65,.7)],['goldlit','golddark','goldmid'],bevel=.62)     # the lamp under the eaves
    w.profile(V(),Y,Z,[(GUARD-.6,1.5,2.0),(ROOT+.7,1.5,2.0)],['goldmid'],bevel=.6)
    # the torn streamer
    for path, wide in ((((POMMEL+.8,-1.2),(POMMEL-1.6,-3.8),(POMMEL-5.0,-5.0),(POMMEL-8.8,-4.8),(POMMEL-12.4,-6.8)),(.55,1.0,1.2,1.0,.1)),
                       (((POMMEL+1.0,-1.2),(POMMEL-.2,-4.4),(POMMEL-1.8,-7.4),(POMMEL-4.6,-10.0)),(.5,.85,.9,.1))):
        w.cord([V((x,0,z)) for x,z in path],list(wide),'silk',n=6)


def kuro():
    w = Solid()
    hilt(w,1)
    blade(w,KURO,(0,.13,.40,.74,.865,1),(.5,1,1,.8,.42,.06),('rim','obsidian','obsidiandark','obsidian','vein'))
    for x, c, long, wide, lean in ((17.5,.30,5.6,.55,.5),(31,.34,6.4,.55,.55),(44,.36,5.0,.5,.45)):
        flake(w,KURO,x,c,long,wide,lean,'flake')
    # few and long, so that they still show when he is small
    seam(w,((13.5,.02),(16,.45),(20,.35),(22.5,.88)),.42)
    seam(w,((20,.35),(24,.16),(25.5,.02)),.34)
    seam(w,((27.5,.88),(30.5,.42),(35,.55),(38,.04)),.42)
    seam(w,((35,.55),(39.5,.62),(42,.88)),.34)
    seam(w,((42.5,.04),(45.5,.5),(49,.42),(51,.8)),.36)
    # the black sun over the guard, with its corona
    at = V((ROOT+2.3,0,-.3))
    w.profile(at,X,Z,[(-1.4,2.5,2.5),(-1.1,2.9,2.9),(1.1,2.9,2.9),(1.4,2.5,2.5)],['corona']*3,n=24)
    w.colors[-2:] = ['corona','corona']
    for k in range(8):
        a, long = k*pi/4, 4.7 if k%2==0 else 3.7
        out, side = X*cos(a)+Z*sin(a), X*-sin(a)+Z*cos(a)
        w.loft([[at+out*2.2+side*.55-Y*1.1,at+out*2.2-side*.55-Y*1.1,at+out*2.2-side*.55+Y*1.1,at+out*2.2+side*.55+Y*1.1],
                [at+out*long+side*.05-Y*.5,at+out*long-side*.05-Y*.5,at+out*long-side*.05+Y*.5,at+out*long+side*.05+Y*.5]],['corona'])
    w.profile(at,X,Z,[(-1.75,1.6,1.6),(-1.55,1.9,1.9),(1.55,1.9,1.9),(1.75,1.6,1.6)],['void']*3,n=24)
    w.colors[-2:] = ['void','void']
    return w


def shiro():
    w = Solid()
    hilt(w,-1)
    names = ('sky','violet','rose','sun','mint')
    prism = lambda x: names[int((x-ROOT)/5.2)%len(names)]
    blade(w,SHIRO,(0,.09,.40,.55,.90,1),(.1,.5,1,1,.5,.1),('lilacdark','lilac',prism,'pearl','pearl'))
    for x, long in ((18,7),(33,8)):
        flake(w,SHIRO,x,.74,long,.5,.55,'mirror')
    for x, long in ((24,6),(39,5)):
        flake(w,SHIRO,x,.22,long,.32,.35,'pearl')
    # the crystal over the guard
    at = V((ROOT+2.6,0,0))
    for s in (-1,1):
        ring = [at+V((-4.2,s*.3,0)),at+V((0,s*.3,-2.5)),at+V((5.6,s*.3,0)),at+V((0,s*.3,2.5))]
        top = [at+V((-.8,s*1.75,0)),at+V((0,s*1.75,-.45)),at+V((1.0,s*1.75,0)),at+V((0,s*1.75,.45))]
        if s>0:
            ring, top = ring[::-1], top[::-1]
        w.loft([ring,top],lambda i,j: ('sky','violet','rose','pearl')[j])
    return w


class Tenkai(HeavyCostume):
    HANDS = 'right'
    METAL = dict(goldmid=(214,160,58), goldlit=(255,220,122), golddark=(146,96,34), silk=(196,24,38), silklit=(224,46,54), silkdark=(120,10,26), lozenge=(30,22,28),
                 roof=(36,32,40), obsidian=(30,28,38), rim=(150,144,192), obsidiandark=(16,15,23), flake=(112,110,142), vein=(255,190,58),
                 pearl=(252,252,255), lilac=(206,202,240), lilacdark=(132,122,190), mirror=(214,226,255),
                 corona=(255,206,84), void=(6,4,10), sun=(255,204,70), rose=(255,92,190), violet=(150,100,255), sky=(60,190,255), mint=(90,232,170))
    UNLIT = ('vein','corona','void','sun','rose','violet','sky','mint','pearl')

    def step(self, frame, travel, cuffs, draw):
        super().step(frame,travel,cuffs,draw)
        if not draw or len(self.held)<2 or self.held[1].at!='hand':
            return
        # Shiro stays with the left fist, however far Kuro was brought forward.
        off = self.held[1]
        turn = (self.rig.matrix_world@self.bone('LeftHand').matrix).to_quaternion()
        apart = (self.shift.get('Left',0)-self.weapon_shift)/1000/self.rig.matrix_world.to_scale().x
        off.rest = off.home+turn.inverted()@V((apart,0,0))
        self.parts['Held off weapon'].rotation_euler.x = radians(self.at_exposure('off_roll',0,frame))
