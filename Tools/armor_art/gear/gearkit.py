"""The kit for Kage's armour: solids, paint, joints, cloth, and the file the game reads (CONTRACT.md beside this file, sections 2 to 6 and 10).

A model is a module <armour id>.py beside this file with build(), which returns a Gear. README.md has the page every artist reads, sample.py the example.
Millimetres. +X is his left (away from the camera), -Y is ahead of him, +Z is up. The camera looks along +X, so a smaller x is nearer.

Plain Python and numpy: no Blender. A model imports this file and math, nothing else.
"""
import math
import struct
from math import sin, cos, tau, pi, radians, hypot
from pathlib import Path
import numpy as np


class V:
    """A vector, with what mathutils.Vector does that a model needs. In plain Python, so that a proof needs no Blender."""
    __slots__ = 'x','y','z'

    def __init__(self, p=(0,0,0)):
        self.x, self.y, self.z = p if len(p)==3 else (*p,0.)

    def __iter__(self):
        yield self.x
        yield self.y
        yield self.z

    def __len__(self):
        return 3

    def __getitem__(self, i):
        return (self.x,self.y,self.z)[i]

    def __setitem__(self, i, v):
        setattr(self,'xyz'[i],v)

    def __add__(self, o):
        return V((self.x+o[0],self.y+o[1],self.z+o[2]))

    def __radd__(self, o):
        return self if isinstance(o,int) and o==0 else V((o[0]+self.x,o[1]+self.y,o[2]+self.z))       # sum() starts from 0

    def __sub__(self, o):
        return V((self.x-o[0],self.y-o[1],self.z-o[2]))

    def __rsub__(self, o):
        return V((o[0]-self.x,o[1]-self.y,o[2]-self.z))

    def __neg__(self):
        return V((-self.x,-self.y,-self.z))

    def __mul__(self, k):
        return V((self.x*k.x,self.y*k.y,self.z*k.z)) if isinstance(k,V) else V((self.x*k,self.y*k,self.z*k))

    __rmul__ = __mul__

    def __truediv__(self, k):
        return V((self.x/k,self.y/k,self.z/k))

    def __matmul__(self, o):
        return self.dot(o)

    def __eq__(self, o):
        return isinstance(o,V) and max(abs(self.x-o.x),abs(self.y-o.y),abs(self.z-o.z))<1e-6

    __hash__ = None

    def __repr__(self):
        return f'V(({self.x:.3f}, {self.y:.3f}, {self.z:.3f}))'

    def copy(self):
        return V((self.x,self.y,self.z))

    def to_tuple(self, digits=None):
        return (self.x,self.y,self.z) if digits is None else tuple(round(c,digits) for c in self)

    def dot(self, o):
        return self.x*o[0]+self.y*o[1]+self.z*o[2]

    def cross(self, o):
        return V((self.y*o[2]-self.z*o[1],self.z*o[0]-self.x*o[2],self.x*o[1]-self.y*o[0]))

    @property
    def length_squared(self):
        return self.x*self.x+self.y*self.y+self.z*self.z

    @property
    def length(self):
        return math.sqrt(self.length_squared)

    magnitude = length

    def normalized(self):
        d = self.length
        return self/d if d>1e-12 else V((0,0,0))

    def normalize(self):
        self.x, self.y, self.z = self.normalized()

    def lerp(self, o, t):
        return V((self.x+(o[0]-self.x)*t,self.y+(o[1]-self.y)*t,self.z+(o[2]-self.z)*t))

    def angle(self, o, fallback=0.):
        d = self.length*V(o).length
        return math.acos(max(-1.,min(1.,self.dot(o)/d))) if d>1e-12 else fallback

    def orthogonal(self):
        """Some vector square to it, the same one mathutils gives."""
        x, y, z = self
        k = max(range(3),key=lambda i:abs(self[i]))
        return V(((-y-z,x,x),(y,-x-z,y),(z,z,-x-y))[k])

    def turned(self, axis, degrees):
        """Turned so far round an axis, right-handed."""
        k, a = V(axis).normalized(), radians(degrees)
        return self*cos(a)+k.cross(self)*sin(a)+k*(k.dot(self)*(1-cos(a)))


X, Y, Z = V((1,0,0)), V((0,1,0)), V((0,0,1))

__all__ = ['Gear','Solid','V','X','Y','Z','radial','sin','cos','tau','pi','radians','hypot','smooth','rounded','lens','grow','interp','mix','BIND','KAGE']

ROOT = Path(__file__).resolve().parents[3]
FOLDERS = dict(armor=ROOT/'Assets/Kage/Resources/Kage/Gear/Armor', head=ROOT/'Assets/Kage/Resources/Kage/Gear/Head')
BONES = ('Hips','Spine','Spine1','Spine2','Neck','Head','RightArm','RightForeArm','RightHand','LeftArm','LeftForeArm','LeftHand',
         'RightUpLeg','RightLeg','RightFoot','LeftUpLeg','LeftLeg','LeftFoot')
CELL_MM = 172/1.07
INK = .8                    # share of its nominal width every contour is drawn at
LIGHT, LIT, SHADE = (-.3,-.4,.6), .332, .55
BACK, CAUGHT = (-.25,.55,.80), .80          # the rim light and where it catches
TRIANGLES, BYTES, CLOTHS, CHAINS, VIRTUAL, LOCKS = 14000, 2*2**20, 6, 14, 14, 16

# Where the joints are in the upright bind pose, mm from the hips: from a job on his rig (render.py), the head where crown() draws it. Both sides are alike.
# He stands, and his arms hang 53 degrees down and out to his sides: his right arm runs along (-.6, 0, -.8), his left along (.6, 0, -.8).
# The legs are the drawn ones (CONTRACT.md, section 3; hang() in layers.py): both start at the socket of the flat hakama, and in its own frame a thigh and a
# shin each run straight down. So here knee and foot lie right under it, in the lengths he is drawn with.
BIND = {
    'Hips': (0, 0, 0), 'Spine': (0, 0.774, 4.425), 'Spine1': (0, 1.677, 9.587),
    'Spine2': (0, 2.709, 15.486), 'Neck': (0, 3.869, 22.123), 'Head': (0, 4.108, 28.528),
    'RightArm': (-6.814, 3.869, 16.23), 'RightForeArm': (-13.151, 3.948, 7.737), 'RightHand': (-20.322, 3.563, -0.805),
    'LeftArm': (6.814, 3.869, 16.23), 'LeftForeArm': (13.151, 3.948, 7.737), 'LeftHand': (20.322, 3.563, -0.805),
    'RightUpLeg': (0, 0, -1.8), 'RightLeg': (0, 0, -29.2), 'RightFoot': (0, 0, -47.9),
    'LeftUpLeg': (0, 0, -1.8), 'LeftLeg': (0, 0, -29.2), 'LeftFoot': (0, 0, -47.9),
}

# Kage's own paints, for what has to match him, and the names parts.py uses. A Gear's paint goes before them.
KAGE = dict(
    seam=(4,3,3), face=(12,11,12), hair=(23,22,23), gi=(31,27,28), gidark=(21,18,19), gilight=(47,41,42), skinny=(22,19,20),
    hak=(45,39,40), hakdark=(32,27,28), hakline=(11,9,10), glove=(25,22,23), knuckle=(46,41,42),
    crimson=(176,17,35), scarlet=(204,27,43), wine=(122,9,24), deep=(82,5,16), rose=(204,27,43),
    silver=(196,202,212), gold=(206,146,58), goldlight=(245,205,112), white=(255,255,255),
    dark=(21,18,19), lacquer=(31,27,28), lit=(47,41,42), sole=(40,36,37), steel=(143,147,155), steeldark=(92,96,106), steellit=(196,202,212),
    edgelit=(250,251,252), edge=(223,227,231), guard=(206,146,58), grip=(24,21,22), redline=(122,9,24))


# ---- shapes ---------------------------------------------------------------

def radial(a):
    """The direction at an angle round a vertical axis: 0 ahead, a quarter turn his left, half a turn behind."""
    return X*sin(a)-Y*cos(a)


def mix(a, b, t):
    return a+(b-a)*t


def smooth(p):
    """Catmull-Rom midpoints between the points of an open line of vectors."""
    out = []
    for i in range(len(p)-1):
        a, b = p[max(0,i-1)], p[min(len(p)-1,i+2)]
        out += [p[i], (p[i]+p[i+1])*.5625-(a+b)*.0625]
    return out+[p[-1]]


def rounded(p):
    """Catmull-Rom midpoints round a closed outline of pairs."""
    out = []
    for i,(y,z) in enumerate(p):
        a, b, c = p[i-1], p[(i+1)%len(p)], p[(i+2)%len(p)]
        out += [(y,z), tuple((u+v)*.5625-(s+t)*.0625 for u,v,s,t in zip((y,z),b,a,c))]
    return out


def lens(p0, p1, p2, width):
    """The outline of a tapered stroke along a quadratic curve through pairs."""
    pts = [[],[]]
    for i in range(9):
        t = i/8
        y, z = ((1-t)**2*p0[k]+2*t*(1-t)*p1[k]+t*t*p2[k] for k in (0,1))
        dy, dz = ((1-t)*(p1[k]-p0[k])+t*(p2[k]-p1[k]) for k in (0,1))
        n = hypot(dy,dz) or 1
        w = width*sin(pi*min(1,t*.9+.02))
        for s,side in ((1,pts[0]),(-1,pts[1])):
            side.append((y-dz/n*w*s, z+dy/n*w*s))
    return pts[0]+pts[1][::-1][1:-1]


def interp(table, t):
    """Values between the rows of a table [(t, a, b ...), ...]."""
    for (a,*p),(b,*q) in zip(table,table[1:]):
        if t<=b:
            return [u+(w-u)*max(0,t-a)/(b-a) for u,w in zip(p,q)]
    return list(table[-1][1:])


def area(p):
    return sum(a[0]*b[1]-b[0]*a[1] for a,b in zip(p,[*p[1:],p[0]]))/2


def grow(points, width):
    """A closed outline of pairs, moved outward, with clipped mitres at its spikes. A negative width moves it inward."""
    turn = 1 if area(points)>0 else -1
    out = []
    for i,p in enumerate(points):
        normals = []
        for u,v in ((points[i-1],p),(p,points[(i+1)%len(points)])):
            dy, dz = v[0]-u[0], v[1]-u[1]
            n = hypot(dy,dz) or 1
            normals.append((dz/n*turn,-dy/n*turn))
        (ay,az),(by,bz) = normals
        my, mz = ay+by, az+bz
        n = hypot(my,mz)
        if n<.05:
            my, mz, n = ay, az, 1
        my, mz = my/n, mz/n
        length = width/max(.42,my*ay+mz*az)
        out.append((p[0]+my*length,p[1]+mz*length))
    return out


class Solid:
    """Closed shells with one paint per facet, as in Tools/kage_combat/parts.py. Paint names are looked up in the Gear they are put on.

    Every shell has to be closed: a back, a rim and thickness. Its winding is put right when the Gear takes it.
    """
    def __init__(self):
        self.vertices, self.faces, self.colors = [], [], []

    def translate(self, delta):
        self.vertices = [p+V(delta) for p in self.vertices]
        return self

    def turn(self, axis, degrees, about=(0,0,0)):
        """Turn all of it so far round an axis through a point."""
        c = V(about)
        self.vertices = [(p-c).turned(axis,degrees)+c for p in self.vertices]
        return self

    def add(self, other):
        """Take in another solid."""
        start = len(self.vertices)
        self.vertices += [p.copy() for p in other.vertices]
        self.faces += [tuple(start+i for i in f) for f in other.faces]
        self.colors += other.colors
        return self

    def loft(self, rings, tones, loop=False):
        """Skin closed contours of one length. tones: one paint, a list with one a band, or a function of (band, facet). The ends are closed."""
        start, n = len(self.vertices), len(rings[0])
        bands = len(rings) if loop else len(rings)-1
        assert all(len(r)==n for r in rings), 'loft: every contour needs the same number of points'
        if isinstance(tones,str):
            tones = [tones]*bands
        assert callable(tones) or len(tones)>=bands, f'loft: {bands} bands, but only {len(tones)} paints'
        for ring in rings:
            self.vertices.extend(V(p) for p in ring)
        for i in range(bands):
            a, b = start+i*n, start+((i+1)%len(rings))*n
            for j in range(n):
                k = (j+1)%n
                self.faces.append((a+j,a+k,b+k,b+j))
                self.colors.append(tones(i,j) if callable(tones) else tones[i])
        if not loop:
            end = len(self.vertices)-n
            self.faces.extend((tuple(range(start,start+n)),tuple(range(end,end+n))))
            self.colors.extend((self.colors[-bands*n],self.colors[-1]))
        return self

    def profile(self, center, u, v, stations, tones, n=20, bevel=0, hollow=0, inside='seam!', rim=None, deep=1.6):
        """Stations (height, half width along u, half depth along v[, how far ahead of v]) along u x v. With bevel, a rectangle with cut corners.

        hollow is the thickness of the plate: both ends then show an open rim of it, painted rim or like the plate beside it, and a dark hollow deep mm down.
        Every breastplate, sleeve plate and greave wants it, for one looks into them in a kick, a roll and a fall.
        """
        if hollow:
            stations, bands = [tuple(s) for s in stations], len(stations)-1
            shell = tones if callable(tones) else lambda i,j: tones if isinstance(tones,str) else tones[i]
            ends = [[(h,w-hollow,d-hollow,*off),(h+sign*deep,w-hollow-.2,d-hollow-.2,*off)] for (h,w,d,*off),sign in ((stations[0],1),(stations[-1],-1))]
            stations = ends[0][::-1]+stations+ends[1]

            def paint(i, j):
                if i in (0,bands+3):
                    return inside
                if i in (1,bands+2):
                    return rim or shell(0 if i==1 else bands-1,j).rstrip('^')
                return shell(i-2,j)
            return self.profile(center,u,v,stations,paint,n,bevel)
        if bevel:
            corners = [(1,bevel),(bevel,1),(-bevel,1),(-1,bevel),(-1,-bevel),(-bevel,-1),(bevel,-1),(1,-bevel)]
        else:
            corners = [(cos(tau*j/n),sin(tau*j/n)) for j in range(n)]
        axis = u.cross(v).normalized()
        return self.loft([[center+axis*h+u*(a*w)+v*(b*d-(offset[0] if offset else 0)) for a,b in corners] for h,w,d,*offset in stations],tones)

    def cord(self, path, radii, paint, n=10, loop=False):
        """A round cord, horn or tube along a line of vectors. radii: one, or one a point."""
        rings, u = [], None
        for i,p in enumerate(path):
            a = path[i-1] if i or loop else p
            b = path[(i+1)%len(path)] if loop else path[min(i+1,len(path)-1)]
            axis = (b-a).normalized()
            if u is None:
                u = axis.orthogonal()
            u = (u-axis*u.dot(axis)).normalized()
            v = axis.cross(u)
            r = radii[i] if isinstance(radii,(list,tuple)) else radii
            rings.append([p+(u*cos(tau*j/n)+v*sin(tau*j/n))*r for j in range(n)])
        return self.loft(rings,paint,loop)

    def ring(self, center, u, v, radius, width, paint):
        return self.cord([center+(u*cos(tau*i/32)+v*sin(tau*i/32))*radius for i in range(32)],width,paint,loop=True)

    def plates(self, at, rows, ties, hem='crimson', wrap=False, paints={}):
        """A lamellar shell. at(u, v, relief) maps the way round, the drop (both 0 to 1) and mm of relief to a place.

        paints renames the names it uses: seam dark lacquer lit (the lames), rose crimson wine (the lacing). With ties=0 there is no lacing.
        """
        def use(name):
            return paints.get(name,name)
        for i in range(rows):
            def point(u, v, r):
                return at(u,(i+v)/rows,r)
            # One lame in section, from its top to the bevel and the inner wall.
            section = [(0,.16),(.09,.26),(.27,.24),(.73,.18),(.81,.28),(.94,.29),(1,.14),(1,-.62),(0,-.62)]
            lip = hem if i==rows-1 else 'lit'
            palette = ['seam','dark','lacquer','lit',lip,'seam','dark','dark','dark']
            n = (ties or 6)*4

            def tone(k, j):
                return use('lit' if not wrap and k in (0,n-1) and j in (1,2,3) else palette[j])
            self.loft([[point(k/n,v,r) for v,r in section] for k in range(n+int(not wrap))],tone,wrap)
            for k in range(ties):
                u = (k+.5)/ties
                self.loft([[point(u+(s+.13*v)/ties,v,r) for s,r in ((-.135,.1),(-.135,.43),(-.085,.52),(.09,.52),(.135,.43),(.135,.1))]
                           for v in (.14,.67)],lambda i,j: use(('seam','rose','crimson','wine','seam','seam')[j]))
        return self

    def slab(self, outline, at, thick, paint, bevel=.5, edge=None, side=None, back=None, grid=(0,0)):
        """A plate cut to an outline of pairs (u, v), any simple shape. at(u, v, r) maps it to a place, r mm out from its back.

        Its face lies thick mm out and is painted paint. A bevel of that many units of the outline runs round it, painted edge: a name, or a function of
        the direction it faces in the outline, (du, dv) -> name, so the upper and rear edges can take the rim light. side and back paint the rest.
        grid cuts the plate into steps of that many units along u and v, so that it can follow a curved at. 0 leaves it flat.
        """
        outline = [tuple(p) for p in outline]
        if area(outline)<0:
            outline = outline[::-1]
        n, start = len(outline), len(self.vertices)
        # A tip narrower than its bevel would turn inside out: there the bevel is narrower.
        inner = grow(outline,-bevel)
        while bevel and not simple(inner):
            bevel = bevel*.7 if bevel>.02 else 0
            inner = grow(outline,-bevel)
        edge, side = edge or paint, side or paint
        back = back or side
        drop = min(thick*.8,bevel)
        # Where the grid crosses an edge, the edge and all that meets there have a corner.
        rims = [[cut_edges([a,b],grid)[:-1] for a,b in zip(ring,[*ring[1:],ring[0]])] for ring in (outline,inner)]
        rings = [[p for run in runs for p in run] for runs in rims]
        m, k = (len(r) for r in rings)
        self.vertices += [V(at(u,v,0)) for u,v in rings[0]]+[V(at(u,v,thick-drop)) for u,v in rings[0]]+[V(at(u,v,thick)) for u,v in rings[1]]
        a = c = 0
        for i in range(n):
            (x,y), (u,v) = outline[i], outline[(i+1)%n]
            d = hypot(u-x,v-y) or 1
            tone = edge((v-y)/d,(x-u)/d) if callable(edge) else edge
            low, high = [(a+t)%m for t in range(len(rims[0][i])+1)], [(c+t)%k for t in range(len(rims[1][i])+1)]
            a, c = low[-1] or m, high[-1] or k
            for p,q in zip(low,low[1:]):
                self.faces.append((start+p,start+q,start+m+q,start+m+p))
                self.colors.append(side)
            if len(low)==len(high):
                faces = [(m+p,m+q,2*m+w,2*m+z) for p,q,z,w in zip(low,low[1:],high,high[1:])]
            else:
                faces = [(*(m+p for p in low),*(2*m+q for q in high[::-1]))]
            self.faces += [tuple(start+f for f in face) for face in faces]
            self.colors += [tone]*len(faces)
        for ring,first,level,tone in ((rings[1],start+2*m,thick,paint),(rings[0],start,0,back)):
            points, tris = cut_up(ring,grid)
            size, extra = len(ring), len(self.vertices)-len(ring)
            self.vertices += [V(at(u,v,level)) for u,v in points[size:]]
            self.faces += [tuple(first+i if i<size else extra+i for i in (t if level else t[::-1])) for t in tris]
            self.colors += [tone]*len(tris)
        return self


ASIDE = .31                 # of a step the lines of a grid lie beside its multiples: an outline often has a corner at 0, and a cut through a corner gapes


def cut_edges(line, grid):
    """An open line of pairs with a point wherever a line of the grid crosses it."""
    for axis,step in enumerate(grid):
        if not step:
            continue
        out = []
        for p,q in zip(line,line[1:]):
            out.append(p)
            lo, hi = sorted((p[axis],q[axis]))
            cuts = [(k+ASIDE)*step for k in range(math.ceil(lo/step-ASIDE+1e-6),math.floor(hi/step-ASIDE-1e-6)+1)]
            for c in cuts if q[axis]>p[axis] else cuts[::-1]:
                t = (c-p[axis])/(q[axis]-p[axis])
                out.append((mix(p[0],q[0],t),mix(p[1],q[1],t)))
        line = out+[line[-1]]
    return line


def simple(p):
    """Whether a closed outline runs counter-clockwise and never crosses itself."""
    side = lambda a,b,c: (b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0])
    n = len(p)
    if area(p)<=1e-6:
        return False
    for i in range(n):
        a, b = p[i], p[(i+1)%n]
        for j in range(i+2,n-(i==0)):
            c, d = p[j], p[(j+1)%n]
            if side(a,b,c)*side(a,b,d)<0 and side(c,d,a)*side(c,d,b)<0:
                return False
    return True


def ears(p):
    """Triangles of a simple outline of pairs, by clipping ears. Indices, counter-clockwise."""
    left = list(range(len(p)))
    if area(p)<0:
        left.reverse()
    out = []

    def turn(a, b, c):
        return (p[b][0]-p[a][0])*(p[c][1]-p[a][1])-(p[c][0]-p[a][0])*(p[b][1]-p[a][1])
    while len(left)>3:
        best = None
        for i in range(len(left)):
            a, b, c = left[i-1], left[i], left[(i+1)%len(left)]
            size = turn(a,b,c)
            if size<1e-9:
                continue
            if any(turn(a,b,k)>=-1e-9 and turn(b,c,k)>=-1e-9 and turn(c,a,k)>=-1e-9 for k in left
                   if k not in (a,b,c) and p[k] not in (p[a],p[b],p[c])):
                continue
            # The fattest ear first: no slivers.
            good = size/max(hypot(p[u][0]-p[v][0],p[u][1]-p[v][1]) for u,v in ((a,b),(b,c),(c,a)))**2
            if best is None or good>best[0]:
                best = good,i
        if best is None:        # what is left has no area, or crosses itself
            i = min(range(len(left)),key=lambda i:abs(turn(left[i-1],left[i],left[(i+1)%len(left)])))
        else:
            i = best[1]
            out.append((left[i-1],left[i],left[(i+1)%len(left)]))
        left.pop(i)
    if len(left)==3 and turn(*left)>1e-9:
        out.append(tuple(left))
    return out


def cut_up(outline, grid):
    """An outline cut into triangles, and along the lines of a grid. The first points are the outline's own. (points, triangles)"""
    points = [tuple(p) for p in outline]
    pieces = [[points[i] for i in t] for t in ears(points)]
    for axis,step in enumerate(grid):
        if step:
            values = [p[axis] for p in points]
            for k in range(math.ceil(min(values)/step-ASIDE+1e-6),math.floor(max(values)/step-ASIDE-1e-6)+1):
                pieces = [part for piece in pieces for part in halves(piece,axis,(k+ASIDE)*step)]
    # Two pieces find the corner they share each by its own sums, so near enough is the same.
    def number(p):
        for i,q in enumerate(points):
            if abs(p[0]-q[0])<1e-4 and abs(p[1]-q[1])<1e-4:
                return i
        points.append(p)
        return len(points)-1
    tris = []
    for piece in pieces:
        ids = []
        for p in piece:
            i = number(p)
            if i not in ids:
                ids.append(i)
        tris += [(ids[0],ids[i],ids[i+1]) for i in range(1,len(ids)-1)]
    # A corner in the middle of somebody else's edge cuts that one too: a shell with such a corner gapes there.
    done = []
    while tris:
        t = tris.pop()
        for a,b,c in (t,(t[1],t[2],t[0]),(t[2],t[0],t[1])):
            (x,y), (u,v) = points[a], points[b]
            d = hypot(u-x,v-y) or 1
            k = next((k for k,(p,q) in enumerate(points) if k not in t and abs((p-x)*(v-y)-(q-y)*(u-x))<1e-4*d and 1e-4*d<(p-x)*(u-x)+(q-y)*(v-y)<d*d-1e-4*d),None)
            if k is not None:
                tris += [(a,k,c),(k,b,c)]
                break
        else:
            done.append(t)
    return points, done


def halves(piece, axis, at):
    """A convex piece cut by the line where one coordinate is at."""
    sides = []
    for sign in (1,-1):
        out = []
        for p,q in zip(piece,[*piece[1:],piece[0]]):
            a, b = (p[axis]-at)*sign, (q[axis]-at)*sign
            if a>=-1e-9:
                out.append(p)
            if a>1e-9 and b<-1e-9 or a<-1e-9 and b>1e-9:
                other = mix(p[1-axis],q[1-axis],a/(a-b))
                out.append((at,other) if axis==0 else (other,at))
        if len(out)>2 and abs(area(out))>1e-10:
            sides.append(out)
    return sides


# ---- the gear -------------------------------------------------------------

def hexed(c):
    """A colour as three bytes: '#aabbcc' or (r, g, b)."""
    if isinstance(c,str):
        c = c.lstrip('#')
        return tuple(int(c[i:i+2],16) for i in (0,2,4))
    return tuple(int(v) for v in c[:3])


def other_side(name):
    """The name of the same thing on his other side."""
    for u,v in (('Right','Left'),('Left','Right'),('right','left'),('left','right')):
        if u in name:
            return name.replace(u,v)
    for u,v in (('R','L'),('L','R')):
        if name.endswith(u):
            return name[:-1]+v
        if f' {u} ' in name:
            return name.replace(f' {u} ',f' {v} ')
    return name


class Gear:
    """One piece of gear, an armour or something for the head, bound to his joints."""
    def __init__(self, id, rim='#ffffff', paint={}, kind='armor'):
        assert kind in FOLDERS, kind
        self.id, self.kind, self.rim = id, kind, hexed(rim)
        self.paint = {**{n:hexed(c) for n,c in KAGE.items()},**{n:hexed(c) for n,c in paint.items()}}
        self.dress = None
        self.virtual, self.pieces, self.cloths, self.locks, self.notes = [], {}, {}, [], []

    def solid(self):
        return Solid()

    def undress(self, scarf=None, boots=None):
        """This armour is a whole outfit: the gi, the hakama, the obi and the laces of the drawing go, and what the outfit doesn't cover is open air.

        scarf: four paints, light, middle, shade and deep, that his scarf takes. boots: one. Without them they stay as they are drawn.
        """
        assert scarf is None or len(scarf)==4, f'{self.id}: a scarf has four paints'
        self.dress = dict(scarf=[self.tone(c)[0][:3] for c in scarf] if scarf else None,boots=self.tone(boots)[0][:3] if boots else None)

    # ---- joints
    def index(self, name):
        names = [*BONES,*(b['name'] for b in self.virtual)]
        assert name in names, f'{self.id}: no joint is called {name}. There are {", ".join(names)}'
        return names.index(name)

    def place(self, name):
        """The bind place of a joint, mm from the hips."""
        i = self.index(name)
        return V(BIND[name if i<18 else self.virtual[i-18]['at']])

    def bone(self, name, at, turn):
        """A joint of your own: at the place of one joint, turned between two others: turn=('Spine2','RightArm',.4) is four tenths of the way to the arm's."""
        assert name not in BONES and name not in [b['name'] for b in self.virtual], f'{self.id}: there is a joint {name} already'
        a, b, t = turn
        assert all(n in BONES for n in (at,a,b)), f'{self.id}: {name} has to stand between joints of his own: {", ".join(BONES)}'
        self.virtual.append(dict(name=name,at=at,a=a,b=b,t=float(t)))
        assert len(self.virtual)<=VIRTUAL, f'{self.id}: at most {VIRTUAL} joints of your own'

    # ---- pieces
    def fresh(self, name):
        assert name not in self.pieces and name not in self.cloths, f'{self.id}: there is a piece {name} already'

    def keep(self, name, piece):
        self.fresh(name)
        for c in set(piece['colors']):
            self.tone(c)
        self.pieces[name] = piece

    def tone(self, mark):
        """A paint and its marks: (colour, flags)."""
        name = mark.rstrip('!^*')
        marks = mark[len(name):]
        assert name in self.paint, f'{self.id}: no paint is called {name}. There are {", ".join(self.paint)}'
        return (*self.paint[name],255), (255 if '!' in marks or '*' in marks else 0,255 if '^' in marks else 0,255 if '*' in marks else 0,0)

    def rigid(self, name, joint, solid, line=.6, locks=None):
        """A solid fixed to one joint, authored in that joint's own upright frame. locks (heads only): a function of the place -> {lock: weight}."""
        at, i = self.place(joint), self.index(joint)
        self.keep(name,dict(joint=joint,points=[at+p for p in solid.vertices],faces=list(solid.faces),colors=list(solid.colors),line=line,
                            weights=[{i:1.}]*len(solid.vertices),locks=[locks(p) if locks else {} for p in solid.vertices],flat=False))

    def skin(self, name, solid, weights, line=.6):
        """A solid shared by several joints, authored in bind space: mm from the hips, upright, each arm down and out to its side (BIND).

        weights: {joint: share}. A share may be a function of the place. The functions take their shares first and the plain numbers divide what is left, so
        {'Hips': 1, 'RightUpLeg': f} gives the thigh f and the hips the rest. Four joints at most count at a place.
        """
        ids, found = {n:self.index(n) for n in weights}, []
        for p in solid.vertices:
            moving = {ids[n]:max(0.,float(w(p))) for n,w in weights.items() if callable(w)}
            fixed = {ids[n]:float(w) for n,w in weights.items() if not callable(w)}
            taken, rest = sum(moving.values()), sum(fixed.values())
            if taken>1 or taken and not rest:
                moving, taken = {n:w/taken for n,w in moving.items()}, 1.
            share = {**moving,**{n:w/rest*(1-taken) for n,w in fixed.items()}}
            share = dict(sorted(((n,w) for n,w in share.items() if w>.002),key=lambda x:-x[1])[:4])
            assert share, f'{self.id}: {name} has a place that no joint holds: {tuple(round(c,1) for c in p)}'
            total = sum(share.values())
            found.append({n:w/total for n,w in share.items()})
        self.keep(name,dict(joint=None,points=[p.copy() for p in solid.vertices],faces=list(solid.faces),colors=list(solid.colors),line=line,
                            weights=found,locks=[{}]*len(found),flat=False))

    def art(self, name, joint, points, x=0, paint='white!', line=0, on=None):
        """A flat shape .1 mm or more above the surface it lies on: points (mm ahead, mm up) in the picture plane of a joint's upright frame, x its depth there.

        on=(origin, across, up) lays it on another plane instead: the points count along those two vectors, and x is not used.
        With a line it gets a contour of its own and is seen from both sides.
        """
        i, at = self.index(joint), self.place(joint)
        if on:
            origin, u, v = (V(c) for c in on)
            normal = u.cross(v).normalized()
        else:
            origin, u, v, normal = V((x,0,0)), -Y, Z, -X if x<=0 else X
        points = [tuple(p) for p in points]
        assert len(points)>2 and abs(area(points))>1e-6, f'{self.id}: {name} has no area'
        tris = ears(points)
        if u.cross(v).dot(normal)<0:
            tris = [t[::-1] for t in tris]
        outward = [(b[0]-a[0],b[1]-a[1]) for a,b in zip(points,grow(points,line*INK))]
        self.keep(name,dict(joint=joint,points=[at+origin+u*a+v*b for a,b in points],faces=tris,colors=[paint]*len(tris),line=line,weights=[{i:1.}]*len(points),
                            locks=[{}]*len(points),flat=True,normal=normal,hull=[u*a+v*b-normal*.12 for a,b in outward]))

    def lock(self, root, tip, stiffness=.36, drag=.62, most=.2, sweep=.14, gust=1.):
        """A part of the head piece that swings: from its root to its tip, (y, z) mm in the head's frame. Returns its number for rigid(locks=...)."""
        self.locks.append((*root,*tip,stiffness,drag,most,sweep,gust))
        return len(self.locks)-1

    def cloth(self, name, root, chains, shapes, line=.6, stiffness=.14, drag=.72, gravity=.05, wind=.05, lift=.3, wave=.07, waveHz=.8, leash=9, floor=True,
              legs=False, cuts=2):
        """Cloth on one to four lines that swing. chains: from the root to the hem, in the root joint's upright frame, front to back.

        shapes: (paint, [(a, s), ...], depth). a is 0 on the first line, 1 on the second and so on. With a single line it is mm behind it.
        s runs from 0 at the root to 1 at the hem. Both may go beyond. depth is mm nearer to the camera than the cloth: .15 a layer.
        The shapes at depth 0 get the contour.
        """
        self.fresh(name)
        chains = [[V(p) for p in c] for c in chains]
        assert 1<=len(chains)<=4 and all(4<=len(c)<=10 for c in chains), f'{self.id}: {name} needs 1 to 4 lines of 4 to 10 points'
        self.index(root)
        for paint,_,_ in shapes:
            self.tone(paint)
        self.cloths[name] = dict(root=root,chains=chains,shapes=[(p,[tuple(q) for q in o],d) for p,o,d in shapes],line=line,cuts=cuts,floor=floor,legs=legs,
                                 numbers=dict(stiffness=stiffness,drag=drag,gravity=gravity,wind=wind,lift=lift,wave=wave,waveHz=waveHz,leash=leash))

    def mirror(self, name, new=None):
        """The same piece on his other side: Right and Left joints change places and x changes its sign."""
        new = new or other_side(name)
        flip = lambda v: V((-v.x,v.y,v.z))
        if name in self.cloths:
            self.fresh(new)
            c = self.cloths[name]
            self.cloths[new] = {**c,'root':self.twin(c['root']),'chains':[[flip(p) for p in line] for line in c['chains']]}
            return
        assert name in self.pieces, f'{self.id}: no piece is called {name}'
        p = self.pieces[name]
        names = [*BONES,*(b['name'] for b in self.virtual)]
        change = {i:self.index(self.twin(names[i])) for i in {i for w in p['weights'] for i in w}}
        joint = p['joint'] and self.twin(p['joint'])
        shift = self.place(joint)-flip(self.place(p['joint'])) if joint else V((0,0,0))
        piece = {**p,'joint':joint,'points':[flip(v)+shift for v in p['points']],'faces':[tuple(f[::-1]) for f in p['faces']],
                 'weights':[{change[i]:w for i,w in weight.items()} for weight in p['weights']]}
        if p['flat']:
            piece.update(normal=flip(p['normal']),hull=[flip(h) for h in p['hull']])
        self.keep(new,piece)

    def twin(self, joint):
        """The joint on his other side. One of your own is made if it isn't there."""
        name = other_side(joint)
        if joint not in BONES and name!=joint and name not in [b['name'] for b in self.virtual]:
            b = next(b for b in self.virtual if b['name']==joint)
            self.bone(name,at=other_side(b['at']),turn=(other_side(b['a']),other_side(b['b']),b['t']))
        return name

    # ---- the file
    def model(self):
        """Everything the file holds, as read() returns it."""
        self.notes = []
        rows, index = dict(place=[],normal=[],hull=[],colour=[],flags=[],bone=[],weight=[],lock=[],lockWeight=[]), []
        for name,p in self.pieces.items():
            before = len(index)
            self.facets(name,p,rows,index)
            p['triangles'] = (len(index)-before)//3
        wide = ('place','normal','hull')
        arrays = {k:np.array(v,'f4' if k in wide else 'u1').reshape(-1,3 if k in wide else 4) for k,v in rows.items()}
        return dict(id=self.id,kind=self.kind,rim=self.rim,dress=self.dress,
                    virtual=[(b['name'],BONES.index(b['at']),BONES.index(b['a']),BONES.index(b['b']),b['t']) for b in self.virtual],
                    bind=np.array([BIND[n] for n in BONES]+[BIND[b['at']] for b in self.virtual],'f4').reshape(-1,3),
                    locks=list(self.locks),**arrays,index=np.array(index,'i4'),cloths=[self.sheet(n,c) for n,c in self.cloths.items()])

    def facets(self, name, p, rows, index):
        points, faces, colors = p['points'], p['faces'], p['colors']
        none = V((0,0,0))
        if p['flat']:
            normals, hull = [p['normal']]*len(faces), p['hull'] if p['line'] else [none]*len(points)
        else:
            faces, shell, leaks = orient(points,faces)
            if leaks:
                self.notes.append(f'{name}: not closed, {leaks} open edges. Its contour will be torn there')
            normals = [newell([points[i] for i in f]) for f in faces]
            hull = offsets(points,faces,normals,shell,p['line']*INK) if p['line'] else [none]*len(points)
        made = {}
        for face,normal,color in zip(faces,normals,colors):
            if normal.length<.5:
                continue            # a facet without area
            colour, flags = self.tone(color)
            ids = []
            for i in face:
                key = i,color,round(normal.x,3),round(normal.y,3),round(normal.z,3)
                if key not in made:
                    made[key] = len(rows['place'])
                    bones, shares = packed(p['weights'][i])
                    locks, pulls = packed(p['locks'][i],False)
                    for k,v in zip(rows,(points[i],normal,hull[i],colour,flags,bones,shares,locks,pulls)):
                        rows[k].append(tuple(v))
                ids.append(made[key])
            for t in split([points[i] for i in face],normal):
                index += [ids[k] for k in t]
                if p['flat'] and p['line']:
                    index += [ids[k] for k in t[::-1]]

    def sheet(self, name, c):
        """One cloth of the file: its shapes cut across at every bend of its lines."""
        at, chains = self.place(c['root']), c['chains']
        steps = max(len(k)-1 for k in chains)*c['cuts']
        rows, index = dict(place=[],hull=[],colour=[],flags=[],chainA=[],chainB=[],sA=[],sB=[],wB=[]), []
        for paint,outline,depth in c['shapes']:
            colour, flags = self.tone(paint)
            points, tris = cut_up(outline,(1 if len(chains)>1 else 0,1/steps))
            first, base = len(rows['place']), depth==0 and c['line']
            # The contour goes outward on a cloth spread at least 4 mm between its lines, or one seen edge-on in the bind pose would have none.
            out = border([self.on_cloth(chains,a,s,wide=True)[0] for a,s in points],tris,c['line']*INK) if base else {}
            for i,(a,s) in enumerate(points):
                place, A, B, t, w = self.on_cloth(chains,a,s)
                rows['place'].append(tuple(at+place-X*depth))
                # .8 mm behind: a coat seen half from behind runs away at 50 degrees, and its contour, .5 mm out, has to stay behind that slope.
                rows['hull'].append((.8,*out.get(i,(0,0))) if base else (0,0,0))
                for k,v in zip(('colour','flags','chainA','chainB','sA','sB','wB'),(colour,flags,A,B,t,t,w)):
                    rows[k].append(v)
            for t in tris:
                index += [first+i for i in t]+[first+i for i in t[::-1]]        # seen from both sides, whichever way he turns
        return dict(name=name,root=self.index(c['root']),floor=bool(c['floor']),legs=bool(c['legs']),**c['numbers'],
                    chains=[np.array([tuple(at+p) for p in k],'f4') for k in chains],
                    **{k:np.array(v,'u1' if k in ('colour','flags','chainA','chainB') else 'f4') for k,v in rows.items()},index=np.array(index,'i4'))

    @staticmethod
    def on_cloth(chains, a, s, wide=False):
        """The bind place at (a, s), the two lines it hangs on, how far down, and the share of the second."""
        t, back = min(1.,max(0.,s)), gaps(chains) if wide else [0]*len(chains)

        def spot(k):
            line = chains[k]
            u = t*(len(line)-1)
            i = min(len(line)-2,int(u))
            p = line[i].lerp(line[i+1],u-i)
            if s!=t:
                p = p+(line[-1]-line[-2] if s>1 else line[1]-line[0])*((s-t)*(len(line)-1))
            return p+Y*back[k]
        if len(chains)==1:
            line = chains[0]
            i = min(len(line)-2,int(t*(len(line)-1)))
            d = line[i+1]-line[i]
            d.x = 0
            d = d.normalized() if d.length>.01 else -Z
            return spot(0)+V((0,-d.z,d.y))*a, 0, 0, t, 0.
        k = min(len(chains)-2,max(0,math.floor(a)))
        w, p, q = a-k, spot(k), spot(k+1)
        if w<0 or w>1:
            k += w>1
            return p+(q-p)*w, k, k, t, 0.
        return p.lerp(q,w), k, k+1, t, w

    def save(self, path=None):
        """Write the file the game reads. Returns its path."""
        path = Path(path or FOLDERS[self.kind]/f'{self.id}.bytes')
        model = self.model()
        data = write(path,model)
        triangles = (len(model['index'])+sum(len(c['index']) for c in model['cloths'])//2)//3
        lines = sum(len(c['chains']) for c in model['cloths'])
        for what,value,most in (('triangles',triangles,TRIANGLES),('bytes',len(data),BYTES),('cloths',len(model['cloths']),CLOTHS),('lines of cloth',lines,CHAINS)):
            if value>most:
                self.notes.append(f'{value} {what}, and {most} is the most')
        print(f'GEAR {self.id}: {len(self.pieces)} pieces, {len(self.cloths)} cloths, {triangles} triangles, {len(model["place"])} vertices, '
              f'{len(data)/1024:.0f} KB, {len(self.virtual)} joints of its own -> {path.as_posix()}')
        print('  heaviest:',', '.join(f'{n} {t}' for t,n in sorted(((p['triangles'],n) for n,p in self.pieces.items()),reverse=True)[:4]))
        for note in self.notes:
            print('  CHECK',note)
        return path


def gaps(chains):
    """How far each line of a cloth has to move back so that no two are nearer than 4 mm in the picture."""
    out = [0.]
    middle = [sum(p.y for p in line)/len(line) for line in chains]
    for a,b in zip(middle,middle[1:]):
        out.append(out[-1]+max(0.,4-(b-a)))
    return out


def packed(shares, full=True):
    """Up to four joints and their weights as bytes, adding up to 255."""
    items = sorted(shares.items(),key=lambda x:-x[1])[:4]
    bones, parts = [n for n,_ in items], [round(w*255) for _,w in items]
    if full and items:
        parts[0] += 255-sum(parts)
    return bones+[0]*(4-len(items)), parts+[0]*(4-len(items))


def newell(p):
    """The normal of a facet, also of one that isn't quite flat."""
    n = V((0,0,0))
    for a,b in zip(p,[*p[1:],p[0]]):
        n += V(((a.y-b.y)*(a.z+b.z),(a.z-b.z)*(a.x+b.x),(a.x-b.x)*(a.y+b.y)))
    return n.normalized() if n.length>1e-9 else V((0,0,0))


def split(p, normal):
    """Triangles of a facet of any number of corners."""
    if len(p)==3:
        return [(0,1,2)]
    size = lambda t: (p[t[1]]-p[t[0]]).cross(p[t[2]]-p[t[0]])
    if len(p)==4:
        one, two = [(0,1,2),(0,2,3)], [(1,2,3),(1,3,0)]
        a, b = (min(size(t).dot(normal) for t in tris) for tris in (one,two))
        best = (one if (p[0]-p[2]).length<=(p[1]-p[3]).length else two) if min(a,b)>-1e-9 else one if a>b else two
        return [t for t in best if size(t).length>1e-9]
    u = max((q-p[0] for q in p[1:]),key=lambda d:d.length).normalized()
    v = normal.cross(u)
    return ears([((q-p[0]).dot(u),(q-p[0]).dot(v)) for q in p])


def orient(points, faces):
    """Every shell wound one way, outward. Returns the faces, the shell of each, and how many edges have only one face."""
    edges, near = {}, [[] for _ in faces]
    for f,face in enumerate(faces):
        for a,b in zip(face,[*face[1:],face[0]]):
            edges.setdefault((min(a,b),max(a,b)),[]).append((f,a<b))
    leaks = 0
    for (a,b),users in edges.items():
        if len(users)==2:
            (f,u),(g,v) = users
            near[f].append((g,u==v))
            near[g].append((f,u==v))
        elif len(users)==1 and (points[a]-points[b]).length>1e-6:
            leaks += 1
    shell, turned, count = [-1]*len(faces), [False]*len(faces), 0
    for start in range(len(faces)):
        if shell[start]>=0:
            continue
        shell[start], todo, mine = count, [start], [start]
        while todo:
            f = todo.pop()
            for g,flip in near[f]:
                if shell[g]<0:
                    shell[g], turned[g] = count, turned[f]!=flip
                    todo.append(g)
                    mine.append(g)
        centre = sum((points[i] for f in mine for i in faces[f]),V((0,0,0)))/sum(len(faces[f]) for f in mine)
        volume = 0
        for f in mine:
            p = [points[i]-centre for i in (faces[f][::-1] if turned[f] else faces[f])]
            volume += sum(p[0].dot(p[i].cross(p[i+1])) for i in range(1,len(p)-1))
        if volume<0:
            for f in mine:
                turned[f] = not turned[f]
        count += 1
    return [tuple(f[::-1]) if t else tuple(f) for f,t in zip(faces,turned)], shell, leaks


def offsets(points, faces, normals, shell, width):
    """How far each point goes out for the contour: along the average of its facets, longer at an edge, so that the line keeps its width and never tears."""
    met, spots = {}, [None]*len(points)
    for face,normal,s in zip(faces,normals,shell):
        if normal.length<.5:
            continue
        for k,i in enumerate(face):
            a, b = points[face[k-1]]-points[i], points[face[(k+1)%len(face)]]-points[i]
            corner = a.angle(b,0) if a.length>1e-7 and b.length>1e-7 else 0
            spots[i] = key = s,round(points[i].x,3),round(points[i].y,3),round(points[i].z,3)
            met.setdefault(key,[]).append((normal,corner))
    out = {}
    for key,found in met.items():
        n = sum((m*w for m,w in found),V((0,0,0)))
        n = (n if n.length>1e-4 else found[0][0]).normalized()
        out[key] = n*(width/max(.6,min(1,min(n.dot(m) for m,_ in found))))
    return [out.get(k,V((0,0,0))) for k in spots]


def border(places, tris, width):
    """(dy, dz) outward for every point on the edge of a flat mesh in the picture plane, so that a contour of that width shows round it."""
    count = {}
    for t in tris:
        for a,b,c in (t,(t[1],t[2],t[0]),(t[2],t[0],t[1])):
            count.setdefault((min(a,b),max(a,b)),[]).append((a,b,c))
    met = {}
    for users in count.values():
        if len(users)!=1:
            continue
        a, b, c = users[0]
        p, q, r = places[a], places[b], places[c]
        d = hypot(q.y-p.y,q.z-p.z)
        if d<1e-6:
            continue
        n = (q.z-p.z)/d,-(q.y-p.y)/d
        if n[0]*(r.y-p.y)+n[1]*(r.z-p.z)>0:
            n = -n[0],-n[1]
        for i in (a,b):
            met.setdefault(i,[]).append(n)
    out = {}
    for i,found in met.items():
        y, z = sum(n[0] for n in found), sum(n[1] for n in found)
        d = hypot(y,z)
        y, z = (y/d,z/d) if d>.05 else found[0]
        length = width/max(.42,min(y*n[0]+z*n[1] for n in found))
        out[i] = y*length,z*length
    return out


# ---- the file (numpy only) --------------------------------------------------

NUMBERS = ('stiffness','drag','gravity','wind','lift','wave','waveHz','leash')
VERTEX = np.dtype([('place','<f4',3),('normal','<f4',3),('hull','<f4',3),('colour','u1',4),('flags','u1',4),('bone','u1',4),('weight','u1',4),('lock','u1',4),
                   ('lockWeight','u1',4)])
CLOTH = np.dtype([('place','<f4',3),('hull','<f4',3),('colour','u1',4),('flags','u1',4),('chainA','u1'),('chainB','u1'),('pad','u1',2),('sA','<f4'),('sB','<f4'),
                  ('wB','<f4')])


def text(s):
    s = s.encode('utf8')
    assert len(s)<256, s
    return bytes([len(s)])+s


def table(kind, rows):
    out = np.zeros(len(rows['place']),kind)
    for name in kind.names:
        if name in rows:
            out[name] = rows[name]
    return out


def write(path, m):
    """Write a model, a dict as read() returns it. Returns the bytes."""
    dress = m.get('dress')          # version 2 has it. A piece that leaves his clothes on him is written as version 1
    out = [b'KGER',struct.pack('<i',2 if dress else 1),text(m['id']),text(m['kind']),bytes((*m['rim'][:3],0))]
    if dress:
        scarf, boots = dress['scarf'], dress['boots']
        out.append(bytes((1+2*bool(scarf)+4*bool(boots),0,0,0))+b''.join(bytes((*c,0)) for c in [*(scarf or [(0,0,0)]*4),boots or (0,0,0)]))
    out.append(struct.pack('<i',len(m['virtual'])))
    for name,at,a,b,t in m['virtual']:
        out += [text(name),struct.pack('<4Bf',at,a,b,0,t)]
    bind = np.asarray(m['bind'],'<f4')
    assert bind.shape==(18+len(m['virtual']),3), bind.shape
    assert len(m['locks'])<=LOCKS, f'{len(m["locks"])} locks, and {LOCKS} is the most'
    out += [bind.tobytes(),struct.pack('<i',len(m['locks'])),*(struct.pack('<9f',*lock) for lock in m['locks'])]
    rows, index = table(VERTEX,m), np.asarray(m['index'],'<i4')
    assert not len(index) or index.max()<len(rows)
    out += [struct.pack('<i',len(rows)),rows.tobytes(),struct.pack('<i',len(index)),index.tobytes(),struct.pack('<i',len(m['cloths']))]
    for c in m['cloths']:
        out += [text(c['name']),struct.pack('<4B',c['root'],c['floor']+2*c['legs'],0,0),struct.pack('<8f',*(c[n] for n in NUMBERS)),struct.pack('<i',len(c['chains']))]
        for chain in c['chains']:
            chain = np.asarray(chain,'<f4').reshape(-1,3)
            out += [struct.pack('<i',len(chain)),chain.tobytes()]
        rows, index = table(CLOTH,c), np.asarray(c['index'],'<i4')
        out += [struct.pack('<i',len(rows)),rows.tobytes(),struct.pack('<i',len(index)),index.tobytes()]
    data, path = b''.join(out), Path(path)
    path.parent.mkdir(parents=True,exist_ok=True)
    path.write_bytes(data)
    return data


def read(path):
    """A gear file as a dict: id, kind, rim, virtual, bind, locks, place, normal, hull, colour, flags, bone, weight, lock, lockWeight, index and cloths."""
    data, at = Path(path).read_bytes(), 0

    def take(form):
        nonlocal at
        found = struct.unpack_from('<'+form,data,at)
        at += struct.calcsize('<'+form)
        return found

    def string():
        nonlocal at
        n = data[at]
        at += 1+n
        return data[at-n:at].decode('utf8')

    def rows(kind):
        nonlocal at
        n, = take('i')
        found = np.frombuffer(data,kind,n,at)
        at += found.nbytes
        return found
    assert data[:4]==b'KGER', f'{path} is no gear file'
    at = 4
    version, = take('i')
    assert version in (1,2), f'{path} has version {version}'
    m = dict(id=string(),kind=string())
    m['rim'], m['virtual'], m['dress'] = take('4B')[:3], [], None
    if version==2:
        flags, colours = take('4B')[0], [take('4B')[:3] for _ in range(5)]
        if flags&1:
            m['dress'] = dict(scarf=colours[:4] if flags&2 else None,boots=colours[4] if flags&4 else None)
    for _ in range(take('i')[0]):
        name = string()
        a, b, c, _, t = take('4Bf')
        m['virtual'].append((name,a,b,c,t))
    n = 18+len(m['virtual'])
    m['bind'] = np.array(take(f'{3*n}f'),'f4').reshape(n,3)
    m['locks'] = [take('9f') for _ in range(take('i')[0])]
    found = rows(VERTEX)
    m.update((k,found[k]) for k in VERTEX.names)
    m['index'], m['cloths'] = rows(np.dtype('<i4')), []
    for _ in range(take('i')[0]):
        c = dict(name=string())
        c['root'], flags, _, _ = take('4B')
        c.update(floor=bool(flags&1),legs=bool(flags&2),**dict(zip(NUMBERS,take('8f'))),chains=[])
        for _ in range(take('i')[0]):
            k, = take('i')
            c['chains'].append(np.array(take(f'{3*k}f'),'f4').reshape(k,3))
        found = rows(CLOTH)
        c.update((k,found[k]) for k in CLOTH.names if k!='pad')
        c['index'] = rows(np.dtype('<i4'))
        m['cloths'].append(c)
    assert at==len(data), f'{path}: {len(data)-at} bytes too many'
    return m


load = read


# ---- a model on a drawing (numpy only) ----------------------------------------

def turned(q, v):
    """Vectors v (n, 3) turned by quaternions q (n, 4), x y z w."""
    u, w = q[...,:3], q[...,3:]
    t = 2*np.cross(u,v)
    return v+w*t+np.cross(u,t)


def slerp(a, b, t):
    a, b = np.asarray(a,float), np.asarray(b,float)
    d = float(a@b)
    if d<0:
        b, d = -b, -d
    if d>.9995:
        q = a+(b-a)*t
        return q/np.linalg.norm(q)
    angle = math.acos(d)
    return (math.sin((1-t)*angle)*a+math.sin(t*angle)*b)/math.sin(angle)


def joints(m, places, turns):
    """The places and turns of the 18 joints and of the piece's own."""
    places, turns = [np.asarray(p,float) for p in places], [np.asarray(q,float) for q in turns]
    for _,at,a,b,t in m['virtual']:
        places.append(places[at])
        turns.append(slerp(turns[a],turns[b],t))
    return np.array(places), np.array(turns)


DECK = .22                  # mm over the floor his own contours stop at (costume.surface)


def on_deck(v, hull, deck):
    """Places and hull offsets kept over the floor, as his body is. deck: its height in the cell, or None in the air."""
    if deck is None:
        return v, hull
    v = np.column_stack([v[:,:2],np.maximum(v[:,2],deck+DECK+.6*INK)])
    return v, np.column_stack([hull[:,:2],np.maximum(v[:,2]+hull[:,2],deck+DECK)-v[:,2]])


def posed(m, places, turns, drift=None, deck=0.):
    """The vertices of a model on a drawing: (places, normals, hull offsets), mm in the cell.

    drift: (y, z) of every lock's tip in the head's frame. deck: the height of the floor in the cell, or None in the air.
    """
    at, turn = joints(m,places,turns)
    v, normal, hull = np.zeros((3,len(m['place']),3))
    rest = m['place'].astype(float)
    if drift is not None and len(m['locks']):
        ids = np.minimum(m['lock'],len(m['locks'])-1)
        rest[:,1:] += (m['lockWeight'][:,:,None]/255*np.asarray(drift,float)[ids]).sum(1)
    for k in range(4):
        i, w = m['bone'][:,k], m['weight'][:,k,None]/255
        if not w.any():
            continue
        q = turn[i]
        v += w*(at[i]+turned(q,rest-m['bind'][i]))
        normal += w*turned(q,m['normal'].astype(float))
        hull += w*turned(q,m['hull'].astype(float))
    v, hull = on_deck(v,hull,deck)
    return v, normal/np.maximum(1e-9,np.linalg.norm(normal,axis=1,keepdims=True)), hull
