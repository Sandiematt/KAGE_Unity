"""The Armory's helmets as head pieces of the sprite Kage: flat ink shapes for hairkit.

  python D:/kage_swarm/gear/job.py <ticket> hair rain_bell        the kit asks style('rain_bell')

The drawings are the ones the Armory shows and Tools/helmet_art/bake_headwear.py bakes for the old rig: the portraits
Resources/UI/Img/hair_<id>.png. The baked regions (HelmetProfiles.txt) break up into blotches at the size of the sheets, so
every helmet is traced over its portrait plate by plate, in the same shapes, places and colours. Here a tracing is laid on
the drawn head of Tools/kage_combat/head.py.

How one helmet sits is its entry in helmets_a.FIT or helmets_b.FIT. PORTRAIT PIXELS: 480 x 464, x ahead, y down, the eye at
EYE. DESIGN units are head.py's, the eye at EYE_AT. Every key but parts may be left out:

  parts   [part(...), ...] back to front, portrait pixels. See flow, ribbon, disc, part
  scale   design units a portrait pixel (2.9). move: design units (ahead, down) after it (46,-50): the sprite's eye is
          taller than the portrait's and his brow further ahead. tilt: degrees about the eye, positive lifts the front
  shade   design polygons in HEAD's black behind it all, without contour: the dark inside between helmet and skull
  locks   [(root, tip, half width[, dict(stiff=, drag=, most=, sweep=, gust=)])] in portrait pixels: what swings. Sparingly
  tails   TAILS of hairkit with root in portrait pixels
"""
import math
import sys
from functools import lru_cache
from pathlib import Path

from shapely import affinity
from shapely.geometry import Polygon, box
from shapely.ops import unary_union

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
for path in (HERE,ROOT/'Tools/kage_combat'):
    if str(path) not in sys.path:
        sys.path.insert(0,str(path))
import head as profile              # the drawn head, in design units

EYE = (341,248)                     # the eye of every portrait
EYE_AT = profile.EYE_AT
HEAD = '#%02x%02x%02x' % profile.HEAD_PAINT['headshadow']      # the black of the drawn head
SEAM = '#040303'


# ---- tracing, in portrait pixels

def _curve(points, closed, step):
    """Through every point: a tuple is passed smoothly, a list is a corner. Between two corners the line is straight."""
    n, out = len(points), []
    def lean(i):
        if isinstance(points[i],list) or (not closed and i in (0,n-1)):
            return None
        a, p, b = points[i-1], points[i], points[(i+1)%n]
        size = math.dist(a,p)+math.dist(p,b) or 1
        return (b[0]-a[0])/size, (b[1]-a[1])/size
    for i in range(n if closed else n-1):
        p, q = points[i], points[(i+1)%n]
        size, u, v = math.dist(p,q), lean(i), lean((i+1)%n)
        chord = (q[0]-p[0],q[1]-p[1])
        if u is None and v is None:
            out.append(tuple(p))
            continue
        u, v = ([w and (w[0]*size,w[1]*size) for w in (u,v)])
        u = u or tuple((3*c-w)/2 for c,w in zip(chord,v))
        v = v or tuple((3*c-w)/2 for c,w in zip(chord,u))
        m = max(2,math.ceil(size/step))
        for k in range(m):
            t = k/m
            h = (2*t**3-3*t*t+1, t**3-2*t*t+t, 3*t*t-2*t**3, t**3-t*t)
            out.append(tuple(h[0]*p[j]+h[1]*u[j]+h[2]*q[j]+h[3]*v[j] for j in (0,1)))
    if not closed:
        out.append(tuple(points[-1]))
    return out


def flow(*points, step=4):
    """A closed shape: (x,y) is a point on a smooth curve, [x,y] a corner."""
    return Polygon(_curve(points,True,step)).buffer(0)


def ribbon(points, *half, step=4):
    """A line with body: half widths from its first point to its last, evenly spread (one number: all along)."""
    path = _curve(points,False,step)
    far = [0]
    for a,b in zip(path,path[1:]):
        far.append(far[-1]+math.dist(a,b))
    left, right = [], []
    for i,(x,y) in enumerate(path):
        a, b = path[max(0,i-1)], path[min(len(path)-1,i+1)]
        size = math.dist(a,b) or 1
        at = far[i]/far[-1]*(len(half)-1)
        k = min(int(at),max(0,len(half)-2))
        w = half[k]+(half[min(k+1,len(half)-1)]-half[k])*(at-k)
        left.append((x-(b[1]-a[1])/size*w,y+(b[0]-a[0])/size*w))
        right.append((x+(b[1]-a[1])/size*w,y-(b[0]-a[0])/size*w))
    return Polygon(left+right[::-1]).buffer(0)


def disc(x, y, r, tall=None, n=22):
    return Polygon([(x+r*math.cos(i*math.tau/n),y+(tall or r)*math.sin(i*math.tau/n)) for i in range(n)])


def part(shape, colour, *planes, line=3.2, trim=None, lit=None):
    """One plate of a helmet. planes: (shape, colour) on it, cut off at its edge. line: the ink between it and what lies
    behind it, portrait pixels (the contour outside is the kit's). trim: (colour, width[, shape it is kept to]): a border.
    lit: (colour, width[, shape it is kept to]): back light on the edges that face up and back."""
    return dict(shape=shape,colour=colour,planes=planes,line=line,trim=trim,lit=lit)


def backlit(shape, width, toward=(-.57,-.82)):
    """The crisp edge of a shape that light from behind and above catches (CONTRACT 5). It tapers out at both ends."""
    band = shape.difference(affinity.translate(shape,-toward[0]*width,-toward[1]*width))
    return band.buffer(-width*.12).buffer(width*.12)


def fits():
    """id -> FIT entry, of both tickets."""
    out = {}
    for name in ('helmets_a','helmets_b'):
        if (HERE/f'{name}.py').exists():
            out.update(__import__(name).FIT)
    return out


def _simple(shape):
    """Polygons without holes that cover the shape: it is cleft through every opening."""
    out, todo = [], list(getattr(shape,'geoms',[shape]))
    while todo:
        p = todo.pop()
        if p.geom_type!='Polygon' or p.area<4:
            todo += list(getattr(p,'geoms',[]))
            continue
        holes = [Polygon(r) for r in p.interiors if Polygon(r).area>12]
        if not holes:
            out.append([(x,y) for x,y in p.exterior.coords[:-1]])
            continue
        at, (x0,y0,x1,y1) = max(holes,key=lambda h: h.area).representative_point(), p.bounds
        halves = (box(x0-9,y0-9,at.x,y1+9),box(at.x,y0-9,x1+9,y1+9)) if x1-x0>y1-y0 else (box(x0-9,y0-9,x1+9,at.y),box(x0-9,at.y,x1+9,y1+9))
        p = Polygon(p.exterior,[h.exterior for h in holes])
        todo += [p.intersection(h) for h in halves]
    return out


class Fit:
    """One helmet's way from portrait pixels to design units."""

    def __init__(self, fit):
        self.k = fit.get('scale',2.9)
        mx, my = fit.get('move',(46,-50))
        turn = math.radians(-fit.get('tilt',0))
        a, b = self.k*math.cos(turn), self.k*math.sin(turn)
        self.to = (a,-b,b,a, EYE_AT[0]+mx-a*EYE[0]+b*EYE[1], EYE_AT[1]+my-b*EYE[0]-a*EYE[1])

    def __call__(self, p):
        a, b, d, e, x, y = self.to
        return a*p[0]+b*p[1]+x, d*p[0]+e*p[1]+y

    def shape(self, g):
        return affinity.affine_transform(g,self.to)


def _drawn(parts, at):
    """The parts, back to front: the silhouette and [(shape, colour)], design units."""
    art, body = [], Polygon()
    def on(shape, spec):
        return shape.intersection(spec[2]) if len(spec)>2 else shape
    for p in parts:
        shape = p['shape'].buffer(0)
        put = at.shape(shape)
        if p['line']:
            art.append((put.buffer(p['line']*at.k,join_style=2,mitre_limit=2).intersection(body),SEAM))
        art.append((put,p['colour']))
        art += [(at.shape(g.intersection(shape)),c) for g,c in p['planes']]
        if p['lit']:
            art.append((at.shape(on(backlit(shape,p['lit'][1]),p['lit'])),p['lit'][0]))
        if p['trim']:
            art.append((at.shape(on(shape.difference(shape.buffer(-p['trim'][1],join_style=2)),p['trim'])),p['trim'][0]))
        body = body.union(put)
    return body, art


@lru_cache(None)
def style(id):
    """What hairkit draws: INK (the silhouette), ART (polygon, colour) in painter's order, LOCKS, TAILS, RIM."""
    fit = fits()[id]
    at = Fit(fit)
    body, art = _drawn(fit['parts'],at)
    art = [(Polygon(p),HEAD) for p in fit.get('shade',[])]+art
    return dict(
        INK=_simple(body.simplify(.6)),
        ART=[(p,c) for g,c in art for p in _simple(g.simplify(.6))],
        LOCKS=[(at(root),at(tip),half*at.k,*more) for root,tip,half,*more in fit.get('locks',[])],
        TAILS=[{**t,'root':at(t['root'])} for t in fit.get('tails',[])],
        RIM='#eed7b6')


def eye_free(id):
    """Square design units of the eye that the contour of a helmet covers. Zero, or it sits too low."""
    ink = unary_union([Polygon(p).buffer(0) for p in style(id)['INK']]).buffer(18)
    return round(ink.intersection(Polygon(profile.EYE[0])).area)
