"""Akari's Crimson Blossom fans. +X along the handle, -Y out of the painted face. All lengths in mm."""
from functools import lru_cache
from math import cos, radians, sin, sqrt
from mathutils import Vector as V
from costume import X, Y, Z
from characters.akari import FAN_PIVOT, FAN_POINT, FAN_RIM, FAN_SPREAD
from characters.akari_kit import blossom, outline
from characters.raikon_parts import Shape, panel

PLEATS = 10
ARC = FAN_RIM*radians(FAN_SPREAD)
STEP = ARC/PLEATS
ROOT = FAN_RIM*.455
BAND = FAN_RIM-1.35
CUP = 2.25
DRAWN = FAN_RIM/17.      # the flowers were drawn on a leaf 17 mm long, and keep their place on any other


@lru_cache(None)
def leaf():
    """Cut the paper just once. Its flat coordinates are radius and distance round the rim. The folds run through the flowers."""
    a = ARC/2
    strip = lambda lo,hi: [(lo,-a),(hi,-a),(hi,a),(lo,a)]
    shapes = [('lining',strip(ROOT,ROOT+.52)),('sakura',strip(BAND,FAN_RIM))]
    for i in range(1,PLEATS):
        c = STEP*i-a
        for side in (-1,1):
            shapes += [('lining',[(ROOT,c),(ROOT,c+.14*side),(BAND,c+.26*side),(BAND,c)]),
                       ('pink',[(BAND,c),(BAND,c+.26*side),(FAN_RIM,c+.41*side),(FAN_RIM,c)])]

    def lily(c, scale):
        """A long stem and two sprays of recurved petals. Widths are measured on the open fan."""
        h, scale = 12.85*DRAWN, scale*DRAWN
        def petal(points):
            shapes.append(('crimsonlit',[(h+x*scale,c+z*scale*FAN_RIM/(h+x*scale)) for x,z in points]))
        bottom = (ROOT+.49-h)/scale
        petal([(bottom,-.14),(.63,-.21),(1.04,0),(.63,.21),(bottom,.14)])
        for s in (-1,1):
            for angle, reach in ((-50,.79),(-24,.98),(1,1.07),(28,1.),(49,.85)):
                co, si = cos(radians(angle)), sin(radians(angle))
                curl = [(-.22,0),(-.22,.84),(-.11,1.42),(.13,1.93),(.51,2.28),(.96,2.42),(.63,2.14),(.38,1.75),(.23,1.26),(.18,.75),(.24,0)]
                petal([(reach*(x*co+z*si),s*reach*(z*co-x*si)) for x,z in curl])

    lily(0,1.06)
    for side in (-1,1):
        lily(3*STEP*side,.95)
        # Two pointed leaves set between the blooms, a little blade beside each outside stem.
        for centre, points in ((1.51,[(8.5,0),(10.8,-.75),(12.9,-.9),(14.1,-.65),(12.5,-.35),(10.7,.20)]),
                               (1.51,[(8.5,0),(10.65,.63),(11.7,1.23),(12.6,1.96),(12.05,.83),(11.4,.16),(10.4,-.22)]),
                               (3,[(8.6,.33),(9.4,.76),(9.94,1.59),(10.05,2.48),(10.39,1.54),(10.05,.64),(9.56,.28)])):
            shapes.append(('crimsonlit',[(r*DRAWN,side*(centre*STEP+d*FAN_RIM/r)) for r,d in points]))
    paper = Shape()
    panel(paper,strip(ROOT,FAN_RIM),'wine',shapes,cell=1.55,lift=(-.16,.16),back={'crimsonlit':None})
    for i,face in enumerate(paper.faces):
        if paper.colors[i] in ('wine',None):
            c = sum(paper.vertices[k].z for k in face)/len(face)
            # Continue each crease unbroken behind the lilies.
            r = sum(paper.vertices[k].x for k in face)/len(face)
            if paper.colors[i] is None and abs(c-round(c/STEP)*STEP)<.14+.12*(r-ROOT)/(BAND-ROOT):
                paper.colors[i] = 'lining'
            else:
                paper.colors[i] = 'winelit' if int((c+a)/STEP)%2 else 'wine'
    return paper


@lru_cache(None)
def cherry():
    """One notched cherry blossom. A little ink shows between the petals."""
    flower = Shape()
    panel(flower,outline(0,0,1.08,0.),'lining',blossom(0,0,1.,0.,eye='pollen'),lift=(0,.23),edge='sakuradeep')
    return flower


def fan(spread=1., roll=0.):
    """The guards close over the pleats, hiding the points in the two halves of the cap."""
    model = Shape()
    turn, tilt = cos(radians(roll)), sin(radians(roll))
    wide = radians(7+(FAN_SPREAD-7)*spread)
    shut = max(0.,1-spread*4)**2
    deep = .23+.85*sqrt(1-spread*spread)

    def at(r, u, y, across=0.):
        """u runs from -1 to 1 round the fan. across is sideways, along the tangent at the rib."""
        a, t = wide*.5*u, r/FAN_RIM
        c, s = cos(a), sin(a)
        y += spread*CUP*t*c*(2*t*c-1.10)
        return V((FAN_PIVOT+r*c-across*s,y,r*s+across*c))

    def fold(u):
        return deep*(1-2*abs(((u+1)*PLEATS/2)%2-1))

    def stamp(pattern, place):
        start = len(model.vertices)
        model.vertices.extend(place(*p) for p in pattern.vertices)
        if start:
            model.faces.extend(tuple(start+k for k in face) for face in pattern.faces)
        else:
            model.faces.extend(pattern.faces)
        model.colors.extend(pattern.colors)

    stamp(leaf(),lambda r,y,z: at(r,2*z/ARC,y+fold(2*z/ARC)*r/FAN_RIM))
    for i in range(1,PLEATS):
        u = 2*i/PLEATS-1
        # The ivory slats disappear under the dark binding. Their tips have two facets and a ridge.
        rings = []
        for r,w in ((.65,.08),(ROOT-.25,.27),(ROOT+.16,.28)):
            y = fold(u)*r/FAN_RIM
            rings.append([at(r,u,y+h,w*s) for h,s in ((-.17,-1),(-.17,.14),(-.08,1),(.17,1),(.17,-1))])
        model.drawn(.83,lambda: model.loft(rings,lambda i,j: 'bone' if j==0 else 'boneshade'))
        rings = []
        width = min(.90,.38*wide*FAN_RIM/PLEATS)
        tip = FAN_RIM+.22+(FAN_POINT-FAN_RIM-.22)*min(1.,spread*2.8)
        for r,w,d in ((FAN_RIM-.08,width,.29),(tip,.025,.035)):
            rings.append([at(r,u,fold(u)*r/FAN_RIM+y*d,s*w) for s,y in ((-1,-.72),(.14,-1),(1,-.72),(1,.72),(.14,1),(-1,.72))])
        model.loft(rings,lambda i,j: ('sakura','pink','crimson','crimson','pink','pink')[j])

    def guard(side):
        """One crimson guard. When closed each covers half the paper, with a pair of long flutes and a pink shoe."""
        hook = (1-shut) if side<0 else 0.
        rings = []
        for r, bend, breadth in ((.36*shut,0,1.),(ROOT,0,1.),(BAND,-.14,1.),(FAN_RIM-.03-.09*shut,-.16,1.),
                                 (FAN_RIM,-.16,1.),(FAN_RIM+.34,-.09,.96),(FAN_RIM+.75,.08,.8),
                                 (FAN_RIM+.88+hook*.65,.63,.5),(FAN_RIM+.96+hook*1.32,1.52,.04)):
            t = r/FAN_RIM
            half = (.43+.20*t)*(1-shut)*(1-hook*(1-breadth))+(.56+1.35*t)*shut
            offset = ((.54+.26*t)*shut+bend*hook)*side
            depth = (.44+.18*t)*(1-shut)+(.80+.88*t)*shut
            def point(s,y):
                return at(r,side,depth*y,offset+side*half*s)
            seam = -.84+.81*shut
            lip = -.46+(.99 if side>0 else 1.24)*shut
            face = [-1.,-.89,seam,seam+.08+.05*shut,lip,.85,1.]
            rings.append([point(s,-1 if abs(s)<1 else -.81) for s in face]+[point(s,1 if abs(s)<1 else .81) for s in reversed(face)])

        def tone(i,j):
            if j in (6,13):
                return 'lining'
            k = j if j<6 else 12-j
            if i==3:
                return 'lining'
            if i>=4:
                return 'pink' if k<5 else 'sakura'
            return ('lining','wine','lining','winelit','pink','crimson')[k]
        model.loft(rings,tone)
        # The outer blossom on the leading guard rides down to the shoe when shut.
        size = max(.05,1.43*(1-shut if side>0 else 1.))
        radius = ROOT+1.05+(6.45*shut if side<0 else 0)
        depth = .63+shut*(1.10 if side<0 else -.63)
        stamp(cherry(),lambda x,y,z: at(radius+size*x,side,y-depth,z*size+side*.2))

    guard(-1)
    guard(1)
    # A gold ferrule comes just out of her glove. The blossom and jewel nest inside it as the guards shut.
    model.profile(V(),Y,Z,[(-3.6,.92,.92),(-3.25,1.,1.),(.2,1.,1.),(2.5,1.08,1.08),(3.6,1.16,1.16)],
                  ['gold','lining','golddark','gold'],n=12)
    size = 1-.92*shut
    stamp(cherry(),lambda x,y,z: at(size*(1.55+1.88*x),0,(y-1.01)*size,1.88*z*size))
    model.profile(X*FAN_PIVOT,X*size,Z*size,[(-1.29*size,1.02,1.02),(-1.05*size,1.32,1.32),(.96*size,1.32,1.32),(1.21*size,1.32,1.32),
                                             (1.29*size,1.09,1.09),(1.62*size,.88,.88),(1.75*size,.53,.53)],
                  ['crimson','crimson','sakura','lining','jewel','jewel'],n=20)
    model.drawn(0,lambda: model.profile(X*(FAN_PIVOT+.4*size)+Z*(.34*size),X*size,Z*size,[(1.61*size,.29,.23),(1.78*size,.32,.24)],['jewellit'],n=10))
    if roll:
        model.vertices = [V((x,y*turn-z*tilt,y*tilt+z*turn)) for x,y,z in model.vertices]
    return model


def front_fan():
    return fan(1.)


def rear_fan():
    return fan(0.)


class Fans:
    """Mixin of AkariCostume. fans_build once, fans_draw for every drawing."""
    def fans_build(self):
        pass

    def fans_draw(self, frame):
        """Tip up a fan that would strike the deck, then draw its guards together if it is still too wide."""
        for held,name,prefix,default in ((self.held[0],'Held weapon','',0.),(self.held[1],'Held off weapon','off_',1.)):
            if held.at=='none':
                continue
            spread = min(1,max(0,self.at_frame(prefix+'open',default,frame)))
            roll = self.at_frame(prefix+'roll',0.,frame)
            floor = .6*self.ink-self.grip(held.side).z
            model = fan(spread,roll)
            for k in range(90):
                s, c = sin(radians(held.aim)), cos(radians(held.aim))
                low = min(model.vertices,key=lambda p: p.x*s+p.z*c)
                if low.x*s+low.z*c>=floor:
                    break
                # When she falls it may be the butt behind her fist that needs to rise.
                step = 2 if c>=0 else -2
                held.aim += step if low.x>=0 else -step
                if k>=14 and spread>0:
                    spread = max(0,spread-.05)
                    model = fan(spread,roll)
            held.solid = model
            self.reshape(name,model)

