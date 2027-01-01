"""Tetsugan, the basalt kanabo (SAN-320), in Kage's hands, after docs/reference/final-act-weapons/03-tetsugan.png. 49 mm to the metre.

An eight-sided club of volcanic stone that flares from a gold collar to a wide flat cap with an oni's face carved into it. Cracks of live lava run down it, and two
bands of red lacquer with gold studs hold it together. The right hand has the grip near its butt, the left one the top of the wrap.

Clip field read here, beside those of kage_heavy_parts.py:
  lead   which end lands: 'cap', the flat of the stone, or 'butt', the gold end of the grip. One word, or one per exposure. Blade_Tip of the manifest, and so the
         contact, is that end
"""
from math import cos, pi, sin, tau
from mathutils import Vector as V
from characters.kage_heavy_parts import HeavyCostume
from costume import X, Y, Z
from parts import Solid

BUTT, COLLAR, CAP = -7.2, 19.4, 58.3        # mm along the club from the middle of his right fist
HILT = 14.                                  # the top of his left hand's place on it
# x and half width of the stone. Between two of these stations the facets of the break run across.
STONE = ((21.4,2.35),(24.2,3.35),(27.4,4.15),(30.0,4.75),(32.9,5.0),(36.6,5.25),(40.4,5.75),(44.0,6.35),(47.2,6.75),(51.0,7.35),(54.6,7.6),(57.7,7.15),(CAP,6.7))


def half(x):
    """Half the width of the stone at x."""
    for (a,u),(b,v) in zip(STONE,STONE[1:]):
        if x<=b:
            return u+(v-u)*max(0,x-a)/(b-a)
    return STONE[-1][1]


def eight(x, r, chips=0, seed=0):
    """An eight-sided ring with a flat toward the camera. chips breaks its corners in and out, mm."""
    ring = []
    for j in range(8):
        a = tau*(j+.5)/8
        q = r/cos(pi/8)+chips*((seed*37+j*53)%17/8-1)
        ring.append(V((x+chips*1.3*((seed*29+j*31)%13/6-1),q*cos(a),q*sin(a))))
    return ring


def tetsugan():
    w = Solid()
    # the grip: a gold butt, red braid in crossed turns, a gold collar
    w.profile(V(),Y,Z,[(BUTT,1.5,1.5),(BUTT+.45,2.05,2.05),(BUTT+2.4,2.05,2.05),(BUTT+2.7,1.75,1.75)],['giltlit','gilt','giltdark'],bevel=.62)
    w.profile(V(),Y,Z,[(BUTT+2.4,1.38,1.38),(COLLAR,1.55,1.55)],['braiddark'],n=14)
    turns = 13
    for i in range(turns):
        x = BUTT+2.9+(COLLAR-BUTT-3.4)*i/turns
        r = 1.52+.17*i/turns
        lean = .55*(1 if i%2 else -1)
        w.loft([[V((x+k+lean*cos(tau*j/14),q*cos(tau*j/14),q*sin(tau*j/14))) for j in range(14)] for q,k in ((r-.1,0),(r+.14,.24),(r+.14,1.02),(r-.1,1.36))],
               ['braidlit' if i%2 else 'braid','braid' if i%2 else 'braidlit','braiddark'])
    w.profile(V(),Y,Z,[(COLLAR-.3,2.1,2.1),(COLLAR+.1,2.6,2.6),(COLLAR+1.9,2.75,2.75),(COLLAR+2.3,2.4,2.4)],['giltlit','gilt','giltdark'],bevel=.62)
    # the stone: broken facets, darker toward the edges the light does not reach
    rings = [eight(x,r,0 if i in (0,len(STONE)-1,len(STONE)-2) else .5,i) for i,(x,r) in enumerate(STONE)]
    tones = ('basalt','shade','basalt','ridge','shade','basalt','shade','basalt','ridge','shade','basalt')
    w.loft(rings,lambda i,j: 'rim' if i==len(STONE)-2 else tones[(i*5+j*3+(i*j)%4)%len(tones)])
    # chisel strokes along the two faces he shows: pale flakes with a dark foot, so that it reads as broken stone and not as a pipe
    for s in (-1,1):
        for x,z,long,wide,lean in ((24.6,.6,3.0,.7,.25),(35.0,2.3,3.4,1.0,-.3),(38.8,-2.6,3.6,.9,.3),(41.2,.9,2.6,.8,-.2),(50.6,2.9,4.2,1.2,-.25),(54.0,-2.9,3.4,1.1,.3)):
            y = s*(half(x)+.12)
            w.loft([[V((x-long/2,y-s*.5,z)),V((x,y-s*.3,z-wide)),V((x+long/2,y-s*.2,z+lean*long)),V((x-.2,y-s*.3,z+wide))],
                    [V((x-long/2+.3,y,z)),V((x,y+s*.18,z-wide*.75)),V((x+long/2-.3,y+s*.05,z+lean*long)),V((x-.2,y+s*.18,z+wide*.75))]],['ridge'])
    # the cracks, on every other face of the eight: a bright seam that forks once or twice
    def seam(path, turn, wide=.34):
        side, up = V((0,sin(turn),cos(turn))), V((0,cos(turn),-sin(turn)))
        spots = [V((x,0,0))+up*z+side*(half(x)+.16) for x,z in path]
        n = len(spots)
        w.cord(spots,[wide*(.55+.45*sin(pi*(i+.6)/(n+.2))) for i in range(n)],'lava',n=6)
        w.cord([p+side*wide*.72 for p in spots],[wide*.4*(.5+.5*sin(pi*(i+.6)/(n+.2))) for i in range(n)],'glow',n=5)
    for turn in (-pi/2,pi/2):
        seam(((22.0,-.9),(23.6,.5),(25.2,.1),(27.6,1.5)),turn)
        seam(((25.2,.1),(26.6,-1.1),(28.4,-1.4)),turn,.26)
        seam(((33.4,-2.6),(35.4,-1.0),(37.4,-1.3),(39.4,.4),(42.2,1.3)),turn,.42)
        seam(((37.4,-1.3),(39.2,-2.7),(41.4,-3.0)),turn,.28)
        seam(((47.0,2.8),(49.2,1.2),(51.0,1.7),(53.0,.2),(55.8,-.5)),turn,.46)
        seam(((49.2,1.2),(50.6,-.9),(53.4,-2.6)),turn,.3)
    for turn,(a,b) in ((-pi/4,(34,41)),(pi/4,(48,56)),(3*pi/4,(35,42)),(-3*pi/4,(49,56))):
        seam(((a,-1.2),(a+.3*(b-a),.6),(a+.6*(b-a),-.2),(b,1.1)),turn,.34)
    # the two bands of lacquer, each with eight pyramids of gold
    for x,wide in ((30.6,1.75),(45.2,2.05)):
        low, high = half(x-wide), half(x+wide)
        w.loft([eight(x+d*wide,(low if d<0 else high)+k) for d,k in ((-1,-.1),(-1,.55),(-.62,.7),(.62,.7),(1,.55),(1,-.1))],
               lambda i,j: ('lacdark','laclit','lacquer','lacdark','lacdark')[i])
        for j in range(8):
            a = tau*(j+1)/8
            out, across = V((0,cos(a),sin(a))), V((0,-sin(a),cos(a)))
            size = 1.3 if wide<2 else 1.55
            at = V((x,0,0))+out*(half(x)+.62)
            base = [at+X*size,at+across*size,at-X*size,at-across*size]
            tip = at+out*size*.95
            for i in range(4):
                p, q = base[i], base[(i+1)%4]
                w.loft([[p,q,at],[tip,tip+(q-p)*.002,tip-out*.05]],[('giltlit','giltdark','gilt','giltlit')[i]])
    face(w)
    return w


def face(w):
    """The oni in the cap, looking along the club: a sunk black field, and over it brows, eyes, a nose, a row of teeth between two tusks, and curls of flame."""
    w.loft([eight(CAP-.05,5.7),eight(CAP+.12,5.6)],['field'])
    at = lambda y,z,x=.45: V((CAP+x,y,z))
    for s in (-1,1):
        w.cord([at(.5*s,.5),at(1.6*s,1.5,.8),at(3.0*s,2.1,.8),at(4.3*s,3.2,.5)],[.5,.75,.7,.25],'onilit',n=7)          # brow
        w.cord([at(1.2*s,3.0),at(2.0*s,4.3,.7),at(3.4*s,4.7,.6),at(3.9*s,3.9)],[.7,.7,.5,.2],'oni',n=7)                 # horn
        w.loft([[at(a*s,b,h) for a,b in ((.8,.35),(1.8,-.05),(2.9,.8),(1.9,1.0))] for h in (.2,.75)],['glow'])            # eye
        w.cord([at(1.0*s,-.9),at(2.5*s,-.8,.8),at(3.9*s,-1.6,.6),at(4.2*s,-3.0)],[.5,.75,.6,.2],'oni',n=7)              # cheek
        w.cord([at(4.4*s,1.4),at(5.0*s,.3,.6),at(4.6*s,-.6)],[.25,.5,.2],'onilit',n=6)
        w.cord([at(2.0*s,-3.6,.6),at(2.25*s,-2.5,1.1),at(2.0*s,-1.5,1.0)],[.5,.42,.08],'glow',n=6)                       # tusk
    w.cord([at(0,1.3),at(0,.1,1.2),at(0,-.7,1.4)],[.4,.75,.95],'onilit',n=8)
    w.cord([at(-2.8,-3.0),at(-1.2,-3.9,.8),at(1.2,-3.9,.8),at(2.8,-3.0)],[.3,.55,.55,.3],'oni',n=7)
    w.loft([[at(a,b,h) for a,b in ((-1.7,-1.9),(1.7,-1.9),(1.4,-3.1),(-1.4,-3.1))] for h in (.15,.7)],['tusk'])


class Tetsugan(HeavyCostume):
    METAL = dict(gilt=(206,150,66), giltlit=(250,208,122), giltdark=(140,92,40), braid=(168,28,34), braidlit=(204,52,52), braiddark=(98,14,24),
                 basalt=(62,60,68), shade=(38,36,43), ridge=(104,101,110), rim=(120,117,126), field=(30,20,24),
                 lacquer=(186,26,34), laclit=(232,88,84), lacdark=(110,12,24), oni=(190,34,28), onilit=(232,72,44), tusk=(240,150,70),
                 lava=(255,92,24), glow=(255,190,84))
    UNLIT = ('lava','glow')

    def step(self, frame, travel, cuffs, draw):
        super().step(frame,travel,cuffs,draw)
        if draw:
            butt, held = self.at_exposure('lead','cap',frame)=='butt', self.held[0]
            held.hilt.location = ((4. if butt else HILT)/10,0,0)
            held.tip.location = ((BUTT if butt else CAP)/10,0,0)
