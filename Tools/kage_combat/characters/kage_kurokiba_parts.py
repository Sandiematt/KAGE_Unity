"""Kurokiba, the bearded masakari (SAN-323), in Kage's hands, after docs/reference/final-act-weapons/06-kurokiba.png. 49 mm to the metre.

A great axe: a dark haft in two orange wraps between gold collars, a square iron poll behind, and in front a broad black blade with a bright edge. Its lower end runs
down into the beard, a hook with a gold inside, and a boar in gold looks out of each cheek over its own tusk. The right hand has the lower wrap, the left one the upper.
+X runs up the haft from the middle of his right fist, the edge is on -Z.

Clip field read here, beside those of kage_heavy_parts.py:
  lead   which part of the axe lands: 'edge' the front of the blade, 'hook' the inside of the beard, 'poll' the back of the head, 'haft' the shaft between his hands.
         One word, or one per exposure. Blade_Tip of the manifest, and so the contact, is that part. The edge is the default
"""
from math import cos, pi, radians, sin, tau
from mathutils import Vector as V
from characters.kage_heavy_parts import HeavyCostume
from costume import X, Y, Z
from parts import Solid, radial

SCALE, BUTT = .0448, -8.        # mm to a pixel of the owner's picture, and where the butt is
LEADS = dict(edge=(58.4,-10.6), hook=(35.4,-10.6), poll=(48.,7.2), haft=(8.,0.))     # x and z of the part that lands
HILT = 18.                      # the top of his left hand's place on the haft


def spot(px, py):
    """A pixel of the owner's picture as (x, z) on the axe: its haft runs from (105,1195) up to the right."""
    a, b = px-105, py-1195
    return (.563*a-.827*b)*SCALE+BUTT, -(.827*a+.563*b)*SCALE


# The blade, from the horn at the top to the point of the beard: a place on the cutting edge and the one across from it, on the back of the blade
EDGE = [(60.2,-11.4),(59.5,-13.8),(57.9,-16.4),(55.4,-18.8),(51.8,-20.9),(47.2,-22.1),(42.6,-22.0),(38.4,-20.9),(34.5,-18.9),(31.2,-16.4),(28.2,-13.2),(25.3,-9.2)]
BACK = [(59.9,-11.1),(56.4,-9.2),(53.9,-6.6),(52.0,-1.6),(48.8,-.6),(45.4,-.6),(41.4,-1.2),(39.9,-4.4),(39.2,-9.0),(37.0,-10.9),(33.4,-11.2),(25.6,-8.8)]


def kurokiba():
    w = Solid()
    # the haft and what is wound round it
    w.profile(V(),Y,Z,[(BUTT+1,1.6,1.6),(54,1.6,1.6)],['wood'],n=12)
    w.profile(V(),Y,Z,[(BUTT,1.7,1.7),(BUTT+.4,2.1,2.1),(BUTT+2.4,2.1,2.1),(BUTT+2.8,1.7,1.7)],['giltlit','gilt','giltdark'],n=14)
    for z in (-.7,.75):
        w.cord([V((x,-1.52,z)) for x in (11.8,13.4,27.6,36)],[.16]*4,'grain',n=5)
        w.cord([V((x,1.52,z)) for x in (11.8,13.4,27.6,36)],[.16]*4,'grain',n=5)
    for start,end,turns in ((BUTT+2.9,11.4,9),(15.2,27.2,7)):
        for i in range(turns):
            step = (end-start)/turns
            x, lean = start+step*i, .5*(1 if i%2 else -1)
            w.loft([[V((x+k+lean*cos(tau*j/14),q*cos(tau*j/14),q*sin(tau*j/14))) for j in range(14)] for q,k in ((1.6,0),(1.98,.2),(1.98,step*.82),(1.6,step*1.04))],
                   ['wraplit' if i%2 else 'wrap','wrap' if i%2 else 'wraplit','wrapdark'])
    blade(w)
    # the socket: two gold collars, a plate between them, the cap of the haft and the square poll
    w.profile(V(),Y,Z,[(36.2,2.0,2.0),(36.6,2.5,2.5),(39.6,2.6,2.6),(40.1,2.1,2.1)],['giltlit','gilt','giltdark'],n=14)
    w.profile(V(),Y,Z,[(41.8,2.1,2.1),(42.2,2.6,2.6),(43.7,2.6,2.6),(44.1,2.2,2.2)],['giltlit','gilt','giltdark'],n=14)
    w.profile(V(),Y,Z,[(44.1,2.3,2.4),(51.6,2.3,2.4)],['gilt'],n=14)
    w.profile(V(),Y,Z,[(51.6,2.2,2.2),(52,2.7,2.7),(53.1,2.7,2.7),(53.5,2.1,2.1),(55.4,2.1,2.1),(55.8,1.7,1.7)],['giltlit','gilt','giltdark','gilt','giltlit'],n=14)
    for s in (-1,1):
        w.cord([V((x,s*2.35,z)) for x,z in ((45.2,-1.2),(47.2,-.2),(48.2,1.1),(47.1,1.7),(46.4,.9))],[.3,.36,.36,.3,.2],'giltdark',n=6)
        w.cord([V((x,s*2.35,z)) for x,z in ((50.6,1.4),(49.6,0),(50.6,-1.2),(51.2,-.4))],[.2,.32,.32,.2],'giltdark',n=6)
        w.cord([V((x,s*2.55,z)) for x,z in ((37.2,1.2),(38.3,.3),(38.9,-1),(37.8,-1.3))],[.22,.34,.32,.2],'giltdark',n=6)
    rings = [[V((47.7+a*u,b*v,z)) for a,b in ((-1,-1),(1,-1),(1,1),(-1,1))] for z,u,v in ((1.8,2.6,1.7),(5.2,2.9,2.0),(6.9,3.1,2.2),(7.5,2.6,1.7))]
    w.loft(rings,lambda i,j: 'pollrim' if i==2 else ('poll','polllit','poll','polldark')[j])
    for s in (-1,1):
        boar(w,s)
        tusk(w,s)
    return w


def blade(w):
    """Between the edge and the back in bands: the ground edge, its bright steel, and the black cheek that swells toward the socket."""
    shares = (0,.055,.23,.27,.62,1)
    deep = (0,.22,.72,.8,1.05,.55)
    rings = []
    for i,(p,q) in enumerate(zip(EDGE,BACK)):
        thin = min(1,.25+.32*min(i,len(EDGE)-1-i))
        width = ((p[0]-q[0])**2+(p[1]-q[1])**2)**.5
        # the bright edge is as broad near the horn and the beard as in the belly, for as long as the blade is broader than that
        at = [min(1,s*22/max(width,6)) if 0<k<4 else s for k,s in enumerate(shares)]
        at[4] = max(at[3]+.01,shares[4]) if at[3]<.98 else .99
        side = [(p[0]+(q[0]-p[0])*s,d*thin,p[1]+(q[1]-p[1])*s) for s,d in zip(at,deep)]
        rings.append([V((x,-y,z)) for x,y,z in side]+[V((x,y,z)) for x,y,z in side[:0:-1]])
    tones = ('edge','steel','rim','cheek','cheek','cheekdark','cheek','cheek','rim','steel','edge')
    w.loft(rings,lambda i,j: tones[j])
    # the gold that lines the inside of the beard: the part that hooks
    inside = [(40.4,-1.6),(39.7,-4.2),(39.7,-6.8),(39.0,-9.2),(36.8,-10.9),(33.6,-11.1),(31.6,-10.7)]
    w.cord([V((x,0,z)) for x,z in inside],[.7,.8,.82,.84,.8,.6,.25],'giltlit',n=8)
    # and the thin line of ember along the edge
    for s in (-1,1):
        w.cord([V((x,s*1.02,z)) for x,z in ((50.6,-16.6),(46.4,-17.7),(42.4,-17.5),(38.8,-16.5),(35.6,-14.9),(32.6,-12.9))],[.1,.34,.44,.42,.3,.08],'ember',n=6)


def boar(w, s):
    """The boar of the cheek, in plates of gold laid on it, by their corners in the owner's picture."""
    def plate(corners, tone, low=.7, high=1.35):
        around = [spot(*c) for c in corners]
        if s>0:
            around = around[::-1]
        w.loft([[V((x,s*h,z)) for x,z in around] for h in (low,high)],[tone])
    # the mane, in tongues that run back to the socket
    for tongue in (((818,196),(872,152),(938,148),(900,178),(858,192)), ((800,250),(862,214),(925,205),(884,236),(842,250)),
                   ((768,292),(836,240),(896,238),(842,268),(808,300)), ((778,322),(840,284),(912,296),(938,340),(884,316),(836,310))):
        plate(tongue,'giltdark' if tongue[0][0]==768 else 'gilt')
    plate(((868,250),(915,206),(985,196),(1040,206),(1052,238),(1022,268),(958,284),(908,284)),'gilt',high=1.5)       # the crown of the head
    plate(((914,122),(958,142),(1000,196),(966,206),(932,176)),'giltlit',high=1.6)                                     # the ear
    plate(((1040,206),(1086,236),(1096,264),(1136,280),(1130,318),(1094,318),(1064,290),(1022,268),(1052,238)),'giltlit',high=1.6)    # brow and snout
    plate(((908,284),(958,284),(1000,300),(1034,346),(1062,350),(1076,340),(1072,376),(1026,376),(970,350),(926,322)),'gilt',high=1.5)  # the jaw
    plate(((1030,232),(1062,240),(1056,252),(1034,248)),'eye',low=1.5,high=1.75)
    plate(((1118,288),(1130,292),(1126,308),(1114,304)),'cheekdark',low=1.6,high=1.7)
    plate(((1052,322),(1070,300),(1074,346),(1062,350)),'tusk',low=1.4,high=1.7)


def tusk(w, s):
    """The great tusk under the boar: out of the collar, round, and up along the edge."""
    path = [spot(*p) for p in ((800,345),(856,352),(925,388),(1000,420),(1075,398),(1128,335),(1150,240))]
    path = [V((x,s*y,z)) for (x,z),y in zip(path,(1.7,1.9,2.0,2.0,1.95,1.75,1.4))]
    w.cord(path,[1.75,1.6,1.62,1.5,1.18,.74,.12],lambda i,j: ('giltdark','tusk','tusk','tusk','tusklit','tusklit')[i],n=10)
    for i,(a,b) in enumerate(((1,.12),(2,.2))):
        at, on = path[a].lerp(path[a+1],b), (path[a+1]-path[a]).normalized()
        w.cord([at-on*1.0,at-on*.7,at+on*.7,at+on*1.0],[1.6,1.98,1.94,1.55],lambda i,j: ('giltlit','gilt','giltdark')[i],n=10)


class Kurokiba(HeavyCostume):
    METAL = dict(gilt=(206,150,66), giltlit=(250,208,122), giltdark=(140,92,40), wood=(66,52,52), grain=(38,29,30), wrap=(226,84,34), wraplit=(248,118,62), wrapdark=(150,46,20),
                 cheek=(48,44,50), cheekdark=(28,24,29), rim=(20,17,21), steel=(182,186,194), edge=(246,247,248), poll=(66,65,73), polllit=(96,95,104), polldark=(40,39,45),
                 pollrim=(214,188,138), tusk=(240,222,184), tusklit=(252,242,216), ember=(255,98,30), eye=(250,246,232))
    UNLIT = ('ember','eye')

    def way(self, held, slide=0):
        """As for every weapon, but the head is held clear of the deck the way it is turned about the haft: the edge that rises lies under it, not over it."""
        turn = radians(self.at_exposure('roll',0,self.shown))
        height = self.grip(held.side).z
        for _ in range(120):
            s, c = sin(radians(held.aim)), cos(radians(held.aim))
            low, end = min(((p.x+slide)*s+(p.y*sin(turn)+p.z*cos(turn))*c,p.x+slide) for p in held.solid.vertices)
            if height+low>=.6*self.ink-.01:
                break
            held.aim += (1 if c>=0 else -1)*(1 if end>0 else -1)
        return super().way(held,slide) if not turn else radial(-radians(held.yaw))*cos(radians(held.aim))+Z*sin(radians(held.aim))

    def step(self, frame, travel, cuffs, draw):
        super().step(frame,travel,cuffs,draw)
        if draw:
            # the points of the manifest go with the part of the axe that lands, and turn with it about the haft
            x, z = LEADS[self.at_exposure('lead','edge',frame)]
            turn = radians(self.at_exposure('roll',0,frame))
            held = self.held[0]
            held.hilt.location = (HILT/10,0,0)
            held.tip.location = (x/10,-z*sin(turn)/10,z*cos(turn)/10)
