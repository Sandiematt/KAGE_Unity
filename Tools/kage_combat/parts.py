"""Solid equipment in upright bind coordinates (mm). +X left, -Y forward, +Z up.
Sections are closed contours. Lacing, trim and facets are part of the surface, so the
same hull outlines the whole component without inking every stitch.
"""
import importlib
from math import sin, cos, tau, pi
from mathutils import Vector as V
from costume import X, Y, Z, smooth


def radial(a):
    return X*sin(a)-Y*cos(a)


def find(who, name):
    """A model by name: from the fighter's own parts module first, then from this catalogue."""
    own = importlib.import_module(who['kit']) if who.get('kit') else None
    return getattr(own,name) if hasattr(own,name) else globals()[name]


class Solid:
    """Batch disjoint shells with one material palette and one inverted hull."""
    def __init__(self):
        self.vertices, self.faces, self.colors = [], [], []

    def translate(self, delta):
        self.vertices = [p+delta for p in self.vertices]
        return self

    def loft(self, rings, tones, loop=False):
        start, n = len(self.vertices), len(rings[0])
        for ring in rings:
            assert len(ring)==n
            self.vertices.extend(ring)
        for i in range(len(rings) if loop else len(rings)-1):
            a, b = start+i*n, start+((i+1)%len(rings))*n
            for j in range(n):
                k = (j+1)%n
                self.faces.append((a+j,a+k,b+k,b+j))
                self.colors.append(tones(i,j) if callable(tones) else tones[i])
        if not loop:
            end = len(self.vertices)-n
            self.faces.extend((tuple(range(start,start+n)),tuple(range(end,end+n))))
            self.colors.extend((self.colors[-(len(rings)-1)*n],self.colors[-1]))

    def profile(self, center, u, v, stations, tones, n=20, bevel=0):
        """Each station is (height, width radius, depth radius[, forward offset])."""
        if bevel:
            corners = [(a,b) for a,b in ((1,bevel),(bevel,1),(-bevel,1),(-1,bevel),
                                           (-1,-bevel),(-bevel,-1),(bevel,-1),(1,-bevel))]
        else:
            corners = [(cos(tau*j/n),sin(tau*j/n)) for j in range(n)]
        axis = u.cross(v).normalized()
        rings = [[center+axis*h+u*(a*w)+v*(b*d-(offset[0] if offset else 0))
                  for a,b in corners] for h,w,d,*offset in stations]
        self.loft(rings,tones)

    def cord(self, path, radii, paint, n=10, loop=False):
        """Parallel transport avoids a flip when a curved horn or cord passes vertical."""
        rings, u = [], None
        for i,p in enumerate(path):
            a = path[i-1] if i or loop else p
            b = path[(i+1)%len(path)] if loop else path[min(i+1,len(path)-1)]
            axis = (b-a).normalized()
            if u is None:
                u = axis.orthogonal()
            u = (u-axis*u.dot(axis)).normalized()
            v = axis.cross(u)
            r = radii[i] if isinstance(radii,list) else radii
            rings.append([p+(u*cos(tau*j/n)+v*sin(tau*j/n))*r for j in range(n)])
        self.loft(rings,paint if callable(paint) else [paint]*len(path),loop)

    def ring(self, center, u, v, radius, width, paint):
        self.cord([center+(u*cos(tau*i/32)+v*sin(tau*i/32))*radius for i in range(32)],
                  width,paint,loop=True)

    def plates(self, at, rows, ties, hem='crimson', wrap=False):
        """Lamellar shell. at(u, v, relief) maps circumference, drop and radial mm.
        Separate flared lips, dark joints and raised silk stitches on both sides of a turn.
        """
        for i in range(rows):
            def point(u,v,r):
                return at(u,(i+v)/rows,r)
            # Cross-section through one lame, from its top to the bevel and inner wall.
            section = [(0,.16),(.09,.26),(.27,.24),(.73,.18),(.81,.28),(.94,.29),(1,.14),(1,-.62),(0,-.62)]
            lip = hem if i==rows-1 else 'lit'
            palette = ['seam','dark','lacquer','lit',lip,'seam','dark','dark','dark']
            n = ties*4
            def tone(k,j):
                if not wrap and k in (0,n-1) and j in (1,2,3):
                    return 'lit'
                return palette[j]
            self.loft([[point(k/n,v,r) for v,r in section] for k in range(n+int(not wrap))],tone,wrap)
            for k in range(ties):
                u = (k+.5)/ties
                self.loft([[point(u+(s+.13*v)/ties,v,r) for s,r in
                            ((-.135,.1),(-.135,.43),(-.085,.52),(.09,.52),(.135,.43),(.135,.1))]
                           for v in (.14,.67)],lambda i,j: ('seam','rose','crimson','wine','seam','seam')[j])


def boot():
    shoe = Solid()
    shoe.profile(V(),X,Y,[(-5.4,3.65,7.5,3.1),(-5.12,3.9,7.65,3.1),(-4.1,3.85,7.6,3.1),
                          (-3.8,3.75,7.35,3.15),(-2.4,3.68,6.9,2.8),(-2,3.63,6.6,2.6),
                          (.1,3.45,4.2,.45),(1.7,3.3,3.8,.1)],
                 ['dark','sole','seam','lacquer','lit','lacquer','dark'],bevel=.63)
    return shoe


def fist():
    """A closed bare hand or glove. +X out of the wrist, +Z the thumb side, +Y the back of the hand."""
    hand = Solid()
    hand.profile(V(),Y,Z,[(-2.6,1.9,1.9),(-1.2,2.35,2.6),(.9,2.7,3.2),(2.9,2.75,3.3),(4.1,2.1,2.9)],
                 ['dark','lacquer','lacquer','lit'],bevel=.66)
    for i in range(4):
        z = -2.3+i*1.45
        hand.cord([V((3.5,1.3,z)),V((4.35,-.1,z)),V((3.7,-1.9,z)),V((1.9,-2.5,z))],[.86,.92,.86,.7],'lacquer',n=8)
    hand.cord([V((-.6,-1.2,2.5)),V((1.5,-2.5,2.9)),V((3.2,-2.9,1.3))],[.95,.95,.7],'lit',n=8)
    return hand


def mask():
    face = Solid()
    face.profile(V(),X,Y,[(-.2,2.1,3.5,3.9),(.5,3.5,4.4,3.6),(4,5.9,6.6,2.55),
                          (8,6.8,7,2.25),(12.5,6.7,6.6,1.9)],['wine','black','black','black'])
    # Projecting nose ridge and angular jaw.
    face.loft([[V((x,-y,z)) for x,y in ((-w,d),(0,f),(w,d),(0,d-1))]
               for z,w,d,f in ((3.8,1,8.5,9.6),(4.3,1.55,8.2,10.6),(7.1,.35,8.8,9.6))],
              ['wine','dark'])
    eyes = Solid()
    for sign in (-1,1):
        brow = [(1.05,9.52,6.35),(4.9,7.63,8.2),(3.68,8.56,5.68)]
        eyes.loft([[V((x*sign,-y+off,z)) for x,y,z in brow] for off in (0,.85)],['white'])
    return face,eyes


def kabuto(horns=True):
    helm = Solid()
    helm.profile(V(),X,Y,[(9.1,8.65,9.35,1.5),(10,9.15,9.7,1.5),(10.35,9.12,9.74,1.5),
                          (11.35,9,9.7,1.5),(11.57,9,9.6,1.5),(13.8,8.3,9,1.5),
                          (16.1,6.62,7.25,1.5),(17.6,4,4.4,1.5),(18.1,1.7,1.8,1.5)],
                 lambda i,j: ('dark','wine','crimson','rose','lacquer','lacquer','lacquer','lit')[i]
                 if i<4 or j%6 else 'dark',n=36)
    # A stiff swept bill, curving back to the temples.
    brim = []
    for j in range(25):
        a = (j/12-1)*1.35
        brim.append([V((9.3*sin(a),-1.4-r*cos(a),z+.95*(1-cos(a))))
                     for r,z in ((7.6,10.2),(10,9.85),(13.7,8.6),(13.7,8.19),(7.6,8.6))])
    helm.loft(brim,lambda i,j: ('lit','lacquer','crimson','dark','dark')[j])
    def guard(u,v,r):
        a = 1.05+(tau-2.1)*u
        return radial(a)*(9+3.9*v+r)+Y*(-1+1.9*v)+Z*(10-8.3*v-1.12*cos(a))
    helm.plates(guard,3,12,'lit')
    if horns:
        for side in (-1,1):
            # Broad sockets, swept out sideways then hooked toward the opponent.
            path = [V((side*x,-f,z)) for x,f,z in
                    ((5,5.8,14),(9,5.8,15.1),(13.5,5.8,17.5),(16.1,6,20.8),
                     (17.6,7.5,24.1),(17.65,9,27.1),(16.8,11.4,30.1))]
            helm.cord(smooth(path),[2.9,2.93,2.83,2.6,2.28,1.99,1.72,1.46,1.16,.87,.58,.3,.045],
                      lambda i,j: 'edge' if j in (3,11) else 'lit' if j in (4,12) else 'dark' if j>9 else 'lacquer',16)
    return helm


def crest():
    model = Solid()
    model.profile(V((0,-11.9,11)),X,Z,[(-1,2.1,2.1),(0,2.1,2.1),(.22,1.86,1.86)],['dark','wine'])
    model.ring(V((0,-12.32,11)),X,Z,1.72,.45,'crimson')
    model.cord([V((-1.32,-12.4,10.8)),V((1.32,-12.4,11.2))],.24,'crimson')
    for sign in (-1,1):
        model.cord([V((sign*x,-y,z)) for x,y,z in ((1,12,12.5),(2.1,11.6,14.7),(1.65,11,16.5),(0,10,18.4))],
                   [.5,.67,.52,.17],'crimson')
    return model


def hammer():
    """Chamfered otsuchi, +X from the grip, two banded striking faces."""
    w = Solid()
    w.profile(V(),Y,Z,[(-14.7,1.25,1.25),(-13.6,1.65,1.65),(-12,1.15,1.15),(-11.9,.94,.94),
                       (8.8,.94,.94),(9,1.4,1.4),(10.5,1.4,1.4),(10.6,.94,.94),
                       (22.5,.94,.94),(22.6,1.5,1.5),(26,2.4,2.4)],
              ['steel','guard','lit','grip','lit','steel','guard','grip','steel','guard'],n=12)
    for i in range(9):
        x = i*1.85-9
        w.profile(V(),Y,Z,[(x,1,1),(x+.66,1,1)],['crimson'],n=12)
    center = X*31.1
    w.profile(center,X,Y,[(-7,5.95,4.95),(-6,6,5),(-1.55,6,5),(-1.31,6.15,5.14),
                          (1.3,6.15,5.14),(1.6,6,5),(6,6,5),(7,5.95,4.95)],
              lambda i,j: ('steel','lit' if j%2==0 else 'lacquer','seam','crimson','rose','lit' if j%2==0 else 'lacquer','steel')[i],bevel=.69)
    for side in (-1,1):
        w.profile(center,X,Y*side,[(6.35,6,5),(7,6.82,5.8),(9.6,6.82,5.8),(10.22,6.2,5.1)],
                  lambda i,j: ('steeldark','steellit' if j%2==0 else 'steel','edgelit')[i],bevel=.74)
        for x in (-2.55,2.55):
            for z in (-3.35,3.35):
                w.profile(center+X*x+Z*z,X,Z*side,[(4.9,.67,.67),(5.27,.43,.43)],['steel'],n=8)
    return w


def cleaver():
    w = Solid()
    w.profile(V(),Y,Z,[(-8.4,1.4,1.4),(-6.7,1.4,1.4),(-6.6,.96,.96),(11,.96,.96)],
              ['guard','steel','grip'])
    w.profile(V(),Y,Z,[(10.3,1.7,4),(13.7,1.7,4)],['guard'],bevel=.8)
    rings = []
    for x,bottom,top in ((13,-2.5,3),(18,-4.2,3.2),(23,-6,3.5),(28,-7,3.7),(31,-7.5,3.8)):
        rings.append([V((x+max(0,x-28)*1.9*(z-bottom)/(top-bottom),y,z))
                      for y,z in ((0,bottom),(-.58,bottom+1),(-.8,.8),(-.8,1.46),(-.86,top),
                                  (.86,top),(.8,1.46),(.8,.8),(.58,bottom+1))])
    w.loft(rings,lambda i,j: ('edgelit','steel','redline','steeldark','lit','steeldark','redline','steel','edgelit')[j])
    return w


def katana():
    """Kage's curved blade. The bevel runs up to the tip on both faces."""
    sword = Solid()
    rings = []
    for i in range(33):
        t = i/32
        x = 4.2+36.3*t
        taper = (1-.18*t)*max(.035,min(1,(1-t)*10))
        lift = 1.3*t*t+.66*max(0,10*t-9)
        rings.append([V((x,y*taper,lift+z*taper)) for y,z in
                      ((0,-.92),(-.28,-.52),(-.42,.16),(-.35,.98),(.35,.98),(.42,.16),(.28,-.52))])
    sword.loft(rings,lambda i,j: ('Hone','Silver','Spine','Spine','Spine','Silver','Hone')[j])
    sword.profile(V(),Y,Z,[(x,1.04,1.04,-.0032*(x-3.6)**2) for x in range(-15,5)],
                  lambda i,j: 'Ridge' if j in (5,6,13,14) else 'Grip',n=16)
    sword.profile(V(),Y,Z,[(-17.1,1.28,1.28,-1.3),(-14.7,1.28,1.28,-1.1)],['Brass'])
    sword.profile(V(),Y,Z,[(2.2,2.85,2.85),(2.7,3.45,3.45),(4.3,3.45,3.45),
                          (4.8,2.85,2.85),(4.8,1.12,1.12),(6.2,1.12,1.12)],
                  ['Brass','Brass light','Brass','Brass light','Brass'])
    return sword
