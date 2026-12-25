"""The hair kit: a hairstyle or a helmet as flat ink shapes in profile, and the gear file the game reads (kind 'head').

A style is a module in styles/ (README.md, CONTRACT.md section 11). Coordinates are the design units of Tools/kage_combat/head.py:
x ahead, y DOWN, 37.5 to the mm, his eye at (954,766). Everything here is plain Python.
"""
import importlib
import importlib.util
import math
from math import cos, hypot, pi, radians, sin, tau
import re
import struct
import sys
from pathlib import Path
from types import SimpleNamespace

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
sys.path.insert(0,str(ROOT/'Tools/kage_combat'))
import head
from head import BALD, EYE_AT, OUTLINE, inset, resample, stroke

__all__ = ['math','sin','cos','pi','tau','radians','hypot',
           'resample','inset','stroke','flank','edge','lens','blade','mm','UNITS','LINE','EYE_AT','BALD','OUTLINE']

UNITS = 37.5            # design units to the mm
LINE = 18               # the ink contour the kit draws round INK, in units: .48 mm, 2.29 px of a sheet
TILT = math.radians(-5) # HEAD_TILT of dynamics.py
# OUTLINE is today's head WITH its ink contour: inset(OUTLINE,17) is its INK. BALD is the shaved head every style sits on.

LAYERS = ('INK','EDGE','HOT','FLANK','CORE','PLANES','GLINTS','STRANDS','FADE','ART')      # back to front
PAINT = dict(ink='#040303', edge='#cc1b2b', hot='#ee3545', flank='#85202b', core='#100c10', plane='#21191c',
             glint='#33282c', strand='#040303', fade='#1b1719')
LAYER_PAINT = dict(INK='ink',EDGE='edge',HOT='hot',FLANK='flank',CORE='core',PLANES='plane',GLINTS='glint',STRANDS='strand',FADE='fade',ART='plane')
# How deep things lie, mm from the skull joint, smaller is nearer. The bald skull is at -5.55, his eye at -7.2, his scarf's wrap at -8.6 to -9.8. The scarf's
# tails stand at a depth of their own in the cell (x -5.3 to -6.7), wherever his head is. Measured on the pilot clips, hair is clear of tails and wrap at:
BACK, FRONT = -7.25, -8.0       # first layer to last
TAIL_BACK = -6.2                # what a tail's depth below 0 counts from
WRAP, SCARF = -8.35, -4.9       # as near as a tail of hair may come, and as near as one may that stays behind the scarf

BONES = ('Hips','Spine','Spine1','Spine2','Neck','Head','RightArm','RightForeArm','RightHand','LeftArm','LeftForeArm','LeftHand',
         'RightUpLeg','RightLeg','RightFoot','LeftUpLeg','LeftLeg','LeftFoot')
HEAD = 5
# Where the joints are in the upright bind pose, mm from the hips. The head is the drawn one: the skull joint and 2.6 up.
BIND = [(0,0,0),(0,.774,4.425),(0,1.677,9.587),(0,2.709,15.486),(0,3.869,22.123),(0,4.108,28.528),
        (-6.814,3.796,16.23),(-13.151,3.931,7.737),(-20.322,3.586,-.805),(6.814,3.943,16.23),(13.151,3.964,7.737),(20.322,3.54,-.805),
        (-7.702,-3.484,-2.458),(-7.702,-6.432,-27.922),(-8.115,2.855,-44.12),(7.702,-3.473,-2.458),(7.702,-6.416,-27.922),(8.115,2.908,-44.12)]


def back(head, neck):
    """How many mm farther a head piece lies in a drawing whose neck stays behind the head, as in a roll: behind the scarf's wrap, but never as far as the
    scarf's tails or his own skull. head, neck: x of the two joints. The same rule as in SpriteHeadAttachment.cs."""
    return max(0,min(neck-head-.6,1.3,-7-BACK-head))


# ---- shapes a style is made of ------------------------------------------------------------------

def mm(p):
    """A design point in the head's frame, mm: (y,z), -y ahead, z up. head_point() of dynamics.py."""
    f, h = (p[0]-EYE_AT[0])/UNITS, (EYE_AT[1]-p[1])/UNITS
    c, s = math.cos(TILT), math.sin(TILT)
    return -4.2-(f*c-h*s), 3.7+f*s+h*c


def lens(p0, p1, p2, width):
    """A tapered stroke along a quadratic curve from p0 over the handle p1 to p2, as lens() in costume.py."""
    pts = [[],[]]
    for i in range(13):
        t = i/12
        x, y = ((1-t)**2*p0[k]+2*t*(1-t)*p1[k]+t*t*p2[k] for k in (0,1))
        dx, dy = ((1-t)*(p1[k]-p0[k])+t*(p2[k]-p1[k]) for k in (0,1))
        n = math.hypot(dx,dy) or 1
        w = width*math.sin(math.pi*min(1,t*.9+.02))
        for s,side in ((1,pts[0]),(-1,pts[1])):
            side.append((x-dy/n*w*s, y+dx/n*w*s))
    return pts[0]+pts[1][::-1][1:-1]


def blade(root, tip, half, bow=0, belly=.35):
    """A lock: `half` wide at its root, one point at its tip. bow bends it sideways by that share of its length
    (positive: to the left of the way from root to tip as you see it), belly keeps it full before it narrows."""
    (ax,ay),(bx,by) = root, tip
    dx, dy = bx-ax, by-ay
    size = math.hypot(dx,dy) or 1
    nx, ny = dy/size, -dx/size
    left, right = [], []
    for i in range(12):
        t = i/12
        w = half*(1-t)**(1-belly)*(1+belly*math.sin(math.pi*t)*.5)
        x, y = ax+dx*t+nx*bow*size*4*t*(1-t), ay+dy*t+ny*bow*size*4*t*(1-t)
        left.append((x+nx*w,y+ny*w))
        right.append((x-nx*w,y-ny*w))
    return left+[tuple(tip)]+right[::-1]


def run(outline, a, b):
    """The points of a closed outline from the point a on to the point b."""
    i, j = outline.index(a), outline.index(b)
    return outline[i:j+1] if i<=j else outline[i:]+outline[:j+1]


def flank(valley, tip, black, outline=None, width=None):
    """The dark band on one side of a lock: the outline from its valley to its tip, then the black's edge back (`black`, points).
    outline is your own INK polygon. Without one it is today's head, 17 units inside its contour, as in head.py."""
    if outline is None:
        outline, width = OUTLINE, 17 if width is None else width
    outline = list(outline)
    line = inset(outline,width) if width else outline
    i, j = outline.index(valley), outline.index(tip)
    return (line[i:j+1] if i<=j else line[j:i+1][::-1])+list(black)


def edge(outline, a, b, width, start=0, end=0):
    """A rim band inside a closed outline, from its point a on to its point b: `width` units wide in the middle,
    `start` and `end` at its two ends (0: it runs out to a needle)."""
    line = resample(run(list(outline),a,b),24,closed=False)
    turn = 1 if area(outline)>0 else -1
    n, inner = len(line)-1, []
    for i,p in enumerate(line):
        near = min(1,min(i,n-i)/max(1,n*.22))
        w = (start if i<n/2 else end)*(1-near)+width*near
        x, y = bisector(line[max(0,i-1)],p,line[min(n,i+1)],turn)
        inner.append((p[0]-x*w,p[1]-y*w))
    return line+inner[::-1]


# ---- plane geometry -----------------------------------------------------------------------------

def area(p):
    return sum(a[0]*b[1]-b[0]*a[1] for a,b in zip(p,list(p[1:])+[p[0]]))/2


def bisector(u, p, v, turn, most=2.2):
    """The way out of the corner u, p, v, as long as an offset of 1 needs to clear both its edges, at most `most`."""
    out = []
    for a,b in ((u,p),(p,v)):
        dx, dy = b[0]-a[0], b[1]-a[1]
        n = math.hypot(dx,dy)
        if n>1e-9:
            out.append((dy/n*turn,-dx/n*turn))
    if not out:
        return 0,0
    (ax,ay),(bx,by) = out[0], out[-1]
    x, y = ax+bx, ay+by
    n = math.hypot(x,y)
    if n<.05:       # a needle: straight on past its tip
        return (-ay*turn*most,ax*turn*most)
    x, y = x/n, y/n
    k = 1/max(1/most,x*ax+y*ay)
    return x*k,y*k


def clean(p):
    """Without points that repeat the one before."""
    out = [q for i,q in enumerate(p) if math.dist(q,p[i-1])>1e-6]
    return out if len(out)>2 else []


def crossing(p):
    """The first two edges of a closed outline that cross, or None."""
    n = len(p)
    seg = [(p[i],p[(i+1)%n]) for i in range(n)]
    box = [(min(a[0],b[0]),max(a[0],b[0]),min(a[1],b[1]),max(a[1],b[1])) for a,b in seg]
    side = lambda a,b,c: (b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0])
    for i in range(n):
        a, b = seg[i]
        l, r, t, d = box[i]
        for j in range(i+2,n):
            if i==0 and j==n-1:
                continue
            m = box[j]
            if m[0]>r or m[1]<l or m[2]>d or m[3]<t:
                continue
            u, v = seg[j]
            if side(a,b,u)*side(a,b,v)<-1e-6 and side(u,v,a)*side(u,v,b)<-1e-6:
                return i,j
    return None


def triangulate(p):
    """Ear clipping of a simple polygon: index triples in the polygon's own turn. One that crosses itself is filled as well as it can be."""
    n = len(p)
    turn = 1 if area(p)>0 else -1
    cross = lambda a,b,c: ((b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0]))*turn
    left, out = list(range(n)), []
    bent = {i for i in left if cross(p[i-1],p[i],p[(i+1)%n])<=1e-9}

    def ear(i, j, l):
        a, b, c = p[i], p[j], p[l]
        if cross(a,b,c)<=1e-9:
            return False
        for m in bent:
            q = p[m]
            if m in (i,j,l) or q in (a,b,c):
                continue
            if cross(a,b,q)>=0 and cross(b,c,q)>=0 and cross(c,a,q)>=0:
                return False
        return True

    k = tried = 0
    while len(left)>3:
        k %= len(left)
        i, j, l = left[k-1], left[k], left[(k+1)%len(left)]
        flat = abs(cross(p[i],p[j],p[l]))<=1e-9
        if not (flat or tried>len(left) or ear(i,j,l)):
            k, tried = k+1, tried+1
            continue
        if not flat:
            out.append((i,j,l))
        del left[k]
        bent.discard(j)
        for m in (i,l):
            if m in bent:
                w = left.index(m)
                if cross(p[left[w-1]],p[m],p[left[(w+1)%len(left)]])>1e-9:
                    bent.discard(m)
        k, tried = max(0,k-1), 0
    return out+[tuple(left)]


def rim(p, width):
    """The band of ink outside a closed outline: points as (index of the outline point it belongs to, x, y), and triangles
    in the outline's turn. One quad an edge and a pointed cap a corner, so a valley never tears and a tip stays sharp."""
    n, turn = len(p), 1 if area(p)>0 else -1
    points, tris, out = [], [], []
    for i in range(n):
        (ax,ay),(bx,by) = p[i], p[(i+1)%n]
        d = math.hypot(bx-ax,by-ay)
        out.append(((by-ay)/d*turn,-(bx-ax)/d*turn))
    for i in range(n):
        j, (nx,ny) = (i+1)%n, out[i]
        k, a, b = len(points), p[i], p[j]
        points += [(i,*a),(j,*b),(j,b[0]+nx*width,b[1]+ny*width),(i,a[0]+nx*width,a[1]+ny*width)]
        tris += [(k,k+3,k+2),(k,k+2,k+1)]
        mx, my = out[j]
        if (nx*my-ny*mx)*turn>1e-6:         # a corner that points outward
            cx, cy = bisector(a,b,p[(j+1)%n],turn,2.4)
            k = len(points)
            points += [(j,*b),(j,b[0]+nx*width,b[1]+ny*width),(j,b[0]+cx*width,b[1]+cy*width),(j,b[0]+mx*width,b[1]+my*width)]
            tris += [(k,k+1,k+2),(k,k+2,k+3)]
    return points, tris


def lock_weights(p, locks, soft=14):
    """How far each lock carries a design point, as in cloth.py: 0 at its root, 1 at its tip, fading off its sides."""
    out = []
    for (rx,ry),(tx,ty),half,*_ in locks:
        ax, ay = tx-rx, ty-ry
        size = math.hypot(ax,ay)
        t = ((p[0]-rx)*ax+(p[1]-ry)*ay)/size**2
        off = abs((p[0]-rx)*ay-(p[1]-ry)*ax)/size
        side = min(1,max(0,2-off/(half*max(0,1.1-t)+soft)))
        out.append(min(1.05,max(0,t))**1.6*side)
    total = sum(out)
    return [w/max(1,total) for w in out]


# ---- the piece ----------------------------------------------------------------------------------

def paint(name):
    """((r,g,b), glows) of a paint name or '#rrggbb'. A '*' at the end glows."""
    code = name.rstrip('*!')
    code = PAINT.get(code,code)
    if not re.fullmatch('#[0-9a-fA-F]{6}',code):
        raise ValueError(f'No paint is called {name!r}. Use {", ".join(PAINT)} or #rrggbb')
    return tuple(int(code[i:i+2],16) for i in (1,3,5)), name.endswith('*')


def styles():
    """The ids of the hairstyles there is a module for, but for the ones nobody can pick (old_spike)."""
    return sorted(p.stem for p in (HERE/'styles').glob('*.py') if not p.stem.startswith(('_','old_')))


def source(id):
    """The layers of a head piece as an object: styles/<id>.py, or helmets.style(id)."""
    if str(HERE) not in sys.path:
        sys.path.insert(0,str(HERE))
    file = HERE/'styles'/f'{id}.py'
    if file.exists():
        spec = importlib.util.spec_from_file_location('style_'+id,file)
        module = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(module)
        return module
    if (HERE/'helmets.py').exists():
        found = importlib.import_module('helmets').style(id)
        if found is not None:
            return SimpleNamespace(**found) if isinstance(found,dict) else found
    raise SystemExit(f'No head piece is called {id}: there is neither {file} nor a helmet of that name.')


def build(id):
    return Piece(id,source(id))


class Shape:
    """One flat shape: its layer, design points and colour, and how deep it lies."""
    def __init__(self, layer, points, colour, glow):
        self.layer, self.points, self.colour, self.glow = layer, points, colour, glow
        self.level, self.x = 0, BACK


class Lock:
    """root and tip in the head's frame, mm (y,z), and how it swings. The defaults are crown()'s: a tuft that stands forward hardly moves."""
    def __init__(self, spec):
        (root, tip, self.half), given = spec[:3], dict(spec[3]) if len(spec)>3 else {}
        self.root, self.tip = mm(root), mm(tip)
        ahead = (tip[0]-root[0])/(math.dist(root,tip) or 1)
        tuft = ahead>.5
        self.stiff = given.pop('stiff',.36)
        self.drag = given.pop('drag',.62)
        self.most = given.pop('most',.035 if tuft else .065)
        self.sweep = given.pop('sweep',0 if tuft else .06 if ahead>-.2 else .14)
        self.gust = given.pop('gust',1.)
        if given:
            raise ValueError(f'A lock has no field {sorted(given)}. There are: stiff, drag, most, sweep, gust')


class Piece:
    """A head piece ready to draw or to save. notes: what is wrong with its polygons."""
    def __init__(self, id, layers):
        get = lambda name, default=(): getattr(layers,name,default)
        self.id, self.notes = id, []
        self.rim = paint(get('RIM','#ee3545'))[0]
        self.raw = list(get('LOCKS'))
        if len(self.raw)>16:
            raise ValueError(f'{id}: {len(self.raw)} LOCKS, 16 at most')
        self.locks = [Lock(l) for l in self.raw]
        self.shapes = []
        for layer in LAYERS:
            for k,entry in enumerate(get(layer)):
                colour = LAYER_PAINT[layer]
                if len(entry)==2 and isinstance(entry[1],str):
                    entry, colour = entry
                points = clean([(float(x),float(y)) for x,y in entry])
                if not points or abs(area(points))<1:
                    self.notes.append(f'{layer}[{k}] has no area')
                    continue
                points = clean(resample(points,30))
                hit = crossing(points)
                if hit:
                    x, y = points[hit[0]]
                    self.notes.append(f'{layer}[{k}] crosses itself near ({x:.0f},{y:.0f}): look at the fill there')
                self.shapes.append(Shape(layer,points,*paint(colour)))
        self.stack()
        self.mesh()
        tails = list(get('TAILS'))
        if len(tails)>6:
            raise ValueError(f'{id}: {len(tails)} TAILS, 6 at most')
        # Those that come forward keep their order there, and none of them passes the scarf's wrap.
        near = [(FRONT if t.get('depth',-.5)>0 else TAIL_BACK)-t.get('depth',-.5)-t.get('over',Tail.FIELDS['over']) for t in tails if t.get('over',Tail.FIELDS['over'])]
        self.tails = [Tail(self,t,k,max(0,WRAP-min(near,default=0))) for k,t in enumerate(tails)]

    def stack(self):
        """Depth: a shape lies one step over everything of another colour it covers, so nothing flickers, in as few steps as that needs."""
        from PIL import Image, ImageDraw
        every = [p for s in self.shapes for p in s.points]
        if not every:
            return
        x0, y0 = min(p[0] for p in every), min(p[1] for p in every)
        k, masks = 255/(max(max(p[0] for p in every)-x0,max(p[1] for p in every)-y0)+1), []

        def mask(points):
            im = Image.new('1',(256,256))
            ImageDraw.Draw(im).polygon([((x-x0)*k,(y-y0)*k) for x,y in points],fill=1,outline=1)
            return int.from_bytes(im.tobytes(),'big')

        # Hair lies in front of the drawn eye. A black that runs on over the face would put it out, so it is drawn again on top.
        eye = mask(head.EYE[0])
        if any((mask(s.points)&eye).bit_count()>.9*eye.bit_count() for s in self.shapes):
            self.shapes.append(Shape('EYE',clean(resample(head.EYE[0],30)),(255,255,255),False))
        for i,s in enumerate(self.shapes):
            masks.append(mask(s.points))
            for j,o in enumerate(self.shapes[:i]):
                if o.level>=s.level and masks[i]&masks[j]:
                    s.level = o.level+((o.colour,o.glow)!=(s.colour,s.glow))
        step = min(.15,(BACK-FRONT)/max(1,max(s.level for s in self.shapes)))
        for s in self.shapes:
            s.x = BACK-s.level*step

    def mesh(self):
        """vertices: (x, y, z in the head's frame, colour, glow, four (lock, weight)). triangles: counter-clockwise as the camera sees them."""
        self.vertices, self.triangles = [], []

        def add(points, tris, x, colour, glow, weights, turned):
            k = len(self.vertices)
            self.vertices += [(x,*mm((u,v)),colour,glow,weights[i]) for i,u,v in points]
            # design y runs down and the picture's y up, so a turn changes sides
            self.triangles += [(k+a,k+c,k+b) if turned else (k+a,k+b,k+c) for a,b,c in tris]

        for s in self.shapes:
            weights, turned = [self.weights(p) for p in s.points], area(s.points)>0
            if s.layer=='INK':
                add(*rim(s.points,LINE),BACK,paint('ink')[0],False,weights,turned)      # the contour, behind every shape
            add([(i,*p) for i,p in enumerate(s.points)],triangulate(s.points),s.x,s.colour,s.glow,weights,turned)

    def weights(self, p):
        """The four strongest locks at a design point, as bytes."""
        w = sorted(((round(v*255),i) for i,v in enumerate(lock_weights(p,self.raw)) if v>.002),reverse=True)[:4]
        return [(i,v) for v,i in w]+[(0,0)]*(4-len(w))

    def save(self, folder=None):
        """Write the gear file (CONTRACT.md section 4) and return its path."""
        path = Path(folder or ROOT/'Assets/Kage/Resources/Kage/Gear/Head')/f'{self.id}.bytes'
        path.parent.mkdir(parents=True,exist_ok=True)
        path.write_bytes(self.bytes())
        return path

    def bytes(self):
        text = lambda s: bytes([len(s.encode())])+s.encode()
        pack = struct.pack
        hx, hy, hz = BIND[HEAD]
        out = [b'KGER',pack('<i',1),text(self.id),text('head'),bytes([*self.rim,0]),pack('<i',0)]
        out += [pack('<3f',*p) for p in BIND]
        out.append(pack('<i',len(self.locks)))
        out += [pack('<9f',*l.root,*l.tip,l.stiff,l.drag,l.most,l.sweep,l.gust) for l in self.locks]
        out.append(pack('<i',len(self.vertices)))
        for x,y,z,colour,glow,locks in self.vertices:
            out.append(pack('<9f',x+hx,y+hy,z+hz,-1,0,0,0,0,0)+bytes([*colour,255, 255,0,255*glow,0, HEAD,0,0,0, 255,0,0,0,
                       *(i for i,_ in locks),*(w for _,w in locks)]))
        flat = [i for t in self.triangles for i in t]
        out += [pack('<i',len(flat)),pack(f'<{len(flat)}i',*flat),pack('<i',len(self.tails))]
        for c in (t.cloth for t in self.tails):
            out.append(text(c['name'])+bytes([c['root'],c['floor']+2*c['legs'],0,0])
                       +pack('<8f',*(c[k] for k in ('stiffness','drag','gravity','wind','lift','wave','waveHz','leash')))
                       +pack('<i',len(c['chains'])))
            for chain in c['chains']:
                out.append(pack('<i',len(chain))+b''.join(pack('<3f',*p) for p in chain))
            out.append(pack('<i',len(c['place'])))
            for i,p in enumerate(c['place']):
                out.append(pack('<6f',*p,*c['hull'][i])+bytes([*c['colour'][i],*c['flags'][i],c['chainA'][i],c['chainB'][i],0,0])
                           +pack('<3f',c['sA'][i],c['sB'][i],c['wB'][i]))
            flat = [i for tri in c['triangles'] for i in tri]
            out.append(pack('<i',len(flat))+pack(f'<{len(flat)}i',*flat))
        return b''.join(out)


# ---- tails --------------------------------------------------------------------------------------

def curve(points, t):
    """A smooth line through points (tuples of any length) at t from 0 to 1."""
    u = t*(len(points)-1)
    i = min(len(points)-2,int(u))
    u -= i
    a, b, c, d = (points[max(0,min(len(points)-1,j))] for j in (i-1,i,i+1,i+2))
    return tuple(.5*(2*q+(r-p)*u+(2*p-5*q+4*r-s)*u*u+(3*q-p-3*r+s)*u**3) for p,q,r,s in zip(a,b,c,d))


class Tail:
    """A ribbon on a chain of its own: a cloth of the gear file, hung on the head.

    a runs across it from -1 to 1: 1 is its upper side while it streams back, its rear side while it hangs. s runs from 0 at the root to 1 at the tip.
    """
    FIELDS = dict(name='Tail',root=None,links=8,step=3.,widths=None,paint=('core','plane'),edge='edge',depth=-.5,over=3.,
                  droop=.5,sag=.9,curl=-.4,way=1,wave=.12,waveHz=.9,phase=None,stiff=.2,drag=.76,lift=.3,gravity=.06,wind=.06,leash=None,
                  floor=True,split=0,streaks=(),edge_width=.3)

    def __init__(self, piece, given, number, spare=0):
        unknown = set(given)-set(self.FIELDS)
        if unknown:
            raise ValueError(f'{piece.id}: TAILS[{number}] has no field {sorted(unknown)}. There are: {", ".join(self.FIELDS)}')
        o = SimpleNamespace(**{**self.FIELDS,**given})
        n = o.links
        if not 3<=n<=20:
            raise ValueError(f'{piece.id}: TAILS[{number}] has {n} links, 3 to 20 are possible')
        if not o.root or not o.widths or len(o.widths)!=n+1:
            raise ValueError(f'{piece.id}: TAILS[{number}] needs a root and links+1 = {n+1} widths, it has {len(o.widths or [])}')
        # In front of the hair, or `depth` behind his ink; from its first link on `over` nearer, but never in front of the scarf's wrap.
        x = FRONT-o.depth if o.depth>0 else TAIL_BACK-o.depth
        far = x-o.over+spare if o.over else x
        y, z = mm(o.root)
        nodes = [(x,y,z)]
        for k in range(1,n+1):
            t = k/n
            dy, dz = o.way, -o.droop-o.sag*t-o.curl*t*t
            size = math.hypot(dy,dz)
            y, z = y+dy/size*o.step, z+dz/size*o.step
            nodes.append((far,y,z))
        if SCARF>far>BACK:
            piece.notes.append(f'TAILS[{number}] lies {-far:.1f} mm nearer than the skull, where his scarf\'s tails are: it will cross them with a torn edge. '
                               f'Behind them: depth {TAIL_BACK-SCARF:.1f} or less with over=0. In front: over={x-BACK:.1f} or more')
        self.put = lambda p: tuple(a+b for a,b in zip(p,BIND[HEAD]))
        name = f'Tail {number}' if o.name=='Tail' and number else o.name
        if o.phase is not None:
            # The game takes the phase of a cloth from the letters of its name (GearCloth.cs), so a wanted one is a letter more.
            phase = lambda text: sum(ord(c)*.37 for c in text)
            name = min((name+c for c in 'abcdefghijklmnopqrstuvwxyz'),key=lambda text: abs(math.remainder(phase(text)-o.phase,math.tau)))
        self.cloth = dict(name=name,root=HEAD,floor=bool(o.floor),legs=False,
            stiffness=o.stiff,drag=o.drag,gravity=o.gravity,wind=o.wind,lift=o.lift,wave=o.wave,waveHz=o.waveHz,
            leash=.7*n*o.step if o.leash is None else o.leash,chains=[[self.put(p) for p in nodes]],bind=BIND,
            place=[],hull=[],colour=[],flags=[],chainA=[],chainB=[],sA=[],sB=[],wB=[],triangles=[])
        self.count = m = 3*n
        self.centre = [curve(nodes,i/m) for i in range(m+1)]
        self.half = [max(.02,curve([(w,) for w in o.widths],i/m)[0]) for i in range(m+1)]
        self.across = []
        for i in range(m+1):
            p, q = self.centre[max(0,i-1)], self.centre[min(m,i+1)]
            dy, dz = q[1]-p[1], q[2]-p[2]
            size = math.hypot(dy,dz) or 1
            self.across.append((-dz/size,dy/size))      # X x tangent
        # The black of it, in two points if it is split.
        main, light = o.paint
        cut = m-round(m*o.split) if o.split else m
        gap = lambda i: (i-cut)/(m-cut) if i>cut else 0
        self.strip(lambda i:-1,lambda i:1,0,cut,main,1)
        loop = [(i,1) for i in range(m+1)]
        if o.split:
            self.strip(gap,lambda i:1,cut,m,main,1)
            self.strip(lambda i:-1,lambda i:-gap(i),cut,m,main,1)
            loop += [(i,gap(i)) for i in range(m-1,cut,-1)]+[(cut,0)]+[(i,-gap(i)) for i in range(cut+1,m)]
        self.contour(loop+[(i,-1) for i in range(m,-1,-1)])
        # The lighter plane: one fold that wanders along it, so it reads as hair and not as a stripe.
        if light:
            self.strip(lambda i:max(gap(i)+.04,.02+.2*math.sin(i*.42+number*1.7)),lambda i:.6+.06*math.sin(i*.5+number),
                       round(m*.05),round(m*.86),light,2,taper=True)
        for a0,a1,s0,s1,colour in o.streaks:
            self.strip(lambda i:a0,lambda i:a1,round(m*s0),round(m*s1),colour,3,taper=True)
        if o.edge:
            self.strip(lambda i:1-o.edge_width*min(1,(i+1)/4),lambda i:1,0,m,o.edge,4)

    def point(self, i, a, level):
        (x,y,z), (ny,nz), w = self.centre[i], self.across[i], self.half[i]
        return x-.05*level, y+ny*a*w, z+nz*a*w

    def vertex(self, place, i, colour, glow):
        c = self.cloth
        for field,value in dict(place=self.put(place),hull=(0.,0.,0.),colour=(*colour,255),flags=(255,0,255*glow,0),
                                chainA=0,chainB=0,sA=i/self.count,sB=0.,wB=0.).items():
            c[field].append(value)
        return len(c['place'])-1

    def strip(self, low, high, i0, i1, colour, level, taper=False):
        """A band between two lines across the ribbon, from station i0 to i1. taper: it runs out to a needle at both ends."""
        colour, glow = paint(colour)
        last = None
        for i in range(i0,i1+1):
            a, b = low(i), high(i)
            if taper:
                k, mid = min(1,min(i-i0,i1-i)/max(1,(i1-i0)*.3)), (a+b)/2
                a, b = mid+(a-mid)*k, mid+(b-mid)*k
            pair = self.vertex(self.point(i,a,level),i,colour,glow), self.vertex(self.point(i,b,level),i,colour,glow)
            if last:
                self.cloth['triangles'] += [(last[0],last[1],pair[1]),(last[0],pair[1],pair[0])]
            last = pair

    def contour(self, loop):
        """The ink round it. loop: its outline as (station, a)."""
        points = [self.point(i,a,0) for i,a in loop]
        keep = [k for k in range(len(points)) if math.dist(points[k],points[k-1])>.06]      # one point at a needle's end, so its ink ends in a point too
        loop, points = [loop[k] for k in keep], [points[k] for k in keep]
        flat = [(-p[1],p[2]) for p in points]           # as the camera sees it
        ring, tris = rim(flat,LINE/UNITS)
        k = [self.vertex((points[i][0],-u,v),loop[i][0],paint('ink')[0],False) for i,u,v in ring]
        self.cloth['triangles'] += [(k[a],k[b],k[c]) if area(flat)>0 else (k[a],k[c],k[b]) for a,b,c in tris]


# ---- how the locks move: the sums of SpriteHeadAttachment.cs ------------------------------------

class Sway:
    """The locks of one piece, 60 steps a second. A lock is a spring on its tip in world space that only turns about its root."""
    def __init__(self, piece):
        self.locks = piece.locks
        self.lag = [0.]*len(self.locks)         # of the tip along the way it swings: behind its place on the head, world mm
        self.move = [0.]*len(self.locks)        # and gone in the last step
        self.at, self.lean, self.speed, self.tick = None, 0., 0., 0

    def step(self, place, lean, air=0.):
        """place: (y,z) of the head in world mm. lean: its turn in the picture, radians, positive from ahead to up. air: the wind from ahead, m/s.
        Returns the drift (y,z) of every lock at weight 1, mm in the head's frame."""
        self.tick += 1
        frame = self.tick*.5            # the tables count 30 a second
        turned = lambda v, a: (v[0]*math.cos(a)+v[1]*math.sin(a),v[1]*math.cos(a)-v[0]*math.sin(a))
        old, before = self.at or place, self.lean if self.at else lean
        # A drawing may move the head by centimetres from one step to the next: half of it now, half of the rest then.
        self.at = at = old[0]+(place[0]-old[0])*.5, old[1]+(place[1]-old[1])*.5
        self.lean = lean = before+math.remainder(lean-before,math.tau)*.5
        dy, dz = at[0]-old[0], at[1]-old[1]
        self.speed += (max(-1.5,min(1.5,-dy*.38))-self.speed)*.245      # as advance(): mm a thirtieth of a second x .19
        rush = max(-1.5,min(1.5,self.speed+air*49.24/30*.19))
        fast = max(-.4,min(1,rush*1.4))
        wind = math.sin(frame*.21)+.4*math.sin(frame*.49)
        out = []
        for j,lock in enumerate(self.locks):
            arm = lock.tip[0]-lock.root[0], lock.tip[1]-lock.root[1]
            size = max(.1,math.hypot(*arm))
            across = -arm[1]/size, arm[0]/size
            side, now, then = turned(across,lean), turned(lock.tip,lean), turned(lock.tip,before)
            # The tip's own place went this far along the way it can swing; the lock stays behind by as much.
            lag = self.lag[j]-(dy+now[0]-then[0])*side[0]-(dz+now[1]-then[1])*side[1]
            full = max(.01,min(.99,lock.stiff*.8))
            pull = 1-math.sqrt(1-full)
            # A steady push bends it as far as in the tables, so it shrinks with the pull.
            push = min(1,size/9)*pull/full
            gust = (.34*wind+.3*math.sin(frame*.29+j*.7))*lock.gust
            self.move[j] = self.move[j]*math.sqrt(lock.drag)-lag*pull+(rush*.55*side[0]+(gust*.8+abs(rush)*.45)*side[1])*push
            most = lock.most+(.17*max(0,fast) if lock.sweep>0 else 0)
            wound = 2.5*most*size           # further it is not wound up, so it comes back at once
            self.lag[j] = max(-wound,min(wound,lag+self.move[j]))
            angle = self.lag[j]/size+math.atan2(-arm[1],arm[0])*lock.sweep*fast
            angle = most*math.tanh(angle/most) if most>0 else 0
            stretch = .05*max(0,fast) if lock.sweep>0 else 0
            out.append((across[0]*angle*size+arm[0]*stretch,across[1]*angle*size+arm[1]*stretch))
        return out
