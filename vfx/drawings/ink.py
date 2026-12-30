"""Flat ink-and-lacquer shapes for Akari's effects, drawn the way her approved aura is (Tools/kage_combat/characters/akari_aura.py): an ink backing, flat values, a lit edge.

A drawing is a list of sheets, one for each picture of a flipbook. What is laid later lies on top. It opens, narrows and breaks by itself, where a sprite could only fade.
Lengths are metres of the effect at size 1, up is up. build.py beside this file makes the textures.
"""
import math

import numpy as np
from PIL import Image, ImageDraw


# Phase III and the Requiem (docs/act2-sprite-moves/akari.md, "Palette"), with the lit and shaded crimson of the approved ring between ink and gold.
INK = (26, 13, 20)
SHADE = (62, 8, 24)
BODY = (142, 21, 48)
LIT = (206, 18, 44)
GOLD = (232, 199, 126)
DEEPGOLD = (190, 134, 70)
CORE = (255, 241, 214)
IVORY = (255, 244, 226)


# ---- numbers ---------------------------------------------------------------------------------------------------------
def clamp(x, a=0., b=1.): return max(a, min(b, x))
def lerp(a, b, t): return a+(b-a)*t
def smooth(a, b, x):
    t = clamp((x-a)/(b-a)) if b != a else float(x >= b)
    return t*t*(3-2*t)
def out_cubic(t): return 1-(1-clamp(t))**3
def out_quint(t): return 1-(1-clamp(t))**5
def in_quad(t): return clamp(t)**2
def out_back(t, s=1.7):
    t = clamp(t)-1
    return 1+t*t*((s+1)*t+s)
def hash1(i, seed=0.): return (math.sin(i*127.1+seed*311.7)*43758.5453) % 1.
def polar(r, deg, c=(0, 0)): return (c[0]+r*math.cos(math.radians(deg)), c[1]+r*math.sin(math.radians(deg)))
def turn(p, deg, c=(0, 0)):
    a = math.radians(deg); x, y = p[0]-c[0], p[1]-c[1]
    return (c[0]+x*math.cos(a)-y*math.sin(a), c[1]+x*math.sin(a)+y*math.cos(a))


# ---- lines -----------------------------------------------------------------------------------------------------------
def bezier(ctrl, n=16):
    """n+1 points along a Bezier curve of any order."""
    out = []
    for i in range(n+1):
        t, q = i/n, [tuple(p) for p in ctrl]
        while len(q) > 1: q = [(lerp(a[0], b[0], t), lerp(a[1], b[1], t)) for a, b in zip(q, q[1:])]
        out.append(q[0])
    return out


def chain(ctrl, steps=6, closed=False):
    """A smooth line through its control points."""
    n, out = len(ctrl), []
    at = (lambda i: ctrl[i % n]) if closed else (lambda i: ctrl[max(0, min(n-1, i))])
    for i in range(n if closed else n-1):
        a, b, c, d = at(i-1), at(i), at(i+1), at(i+2)
        for k in range(steps):
            t = k/steps
            out.append(tuple(.5*(2*b[j]+(c[j]-a[j])*t+(2*a[j]-5*b[j]+4*c[j]-d[j])*t*t+(3*b[j]-a[j]-3*c[j]+d[j])*t**3) for j in (0, 1)))
    if not closed: out.append(tuple(ctrl[-1]))
    return out


def arc(radius, a0, a1, n=16, c=(0, 0), squash=1., lean=0.):
    """Points on a circle or, squashed, on an ellipse that leans."""
    out = []
    for i in range(n+1):
        x, y = polar(radius, lerp(a0, a1, i/n))
        out.append(turn((c[0]+x, c[1]+y*squash), lean, c))
    return out


def part(line, s0, s1, n=16):
    """The piece of a line between two shares of its length."""
    run = [0.]
    for a, b in zip(line, line[1:]): run.append(run[-1]+math.dist(a, b))
    out, k = [], 0
    for i in range(n+1):
        want = clamp(lerp(s0, s1, i/n))*run[-1]
        while k < len(line)-2 and run[k+1] < want: k += 1
        t = (want-run[k])/max(1e-9, run[k+1]-run[k])
        out.append((lerp(line[k][0], line[k+1][0], t), lerp(line[k][1], line[k+1][1], t)))
    return out


def normals(line):
    """The unit normal to the left of each point's way."""
    out = []
    for i in range(len(line)):
        a, b = line[max(0, i-1)], line[min(len(line)-1, i+1)]
        d = math.dist(a, b) or 1
        out.append((-(b[1]-a[1])/d, (b[0]-a[0])/d))
    return out


def grow(poly, d):
    """An outline moved outward by d (inward if less than nothing)."""
    n = len(poly)
    area = sum(poly[i][0]*poly[(i+1) % n][1]-poly[(i+1) % n][0]*poly[i][1] for i in range(n))
    side, out = (1 if area > 0 else -1), []
    for i in range(n):
        a, p, b = poly[i-1], poly[i], poly[(i+1) % n]
        n1 = (side*(p[1]-a[1]), -side*(p[0]-a[0])); n2 = (side*(b[1]-p[1]), -side*(b[0]-p[0]))
        l1, l2 = math.hypot(*n1) or 1, math.hypot(*n2) or 1
        m = (n1[0]/l1+n2[0]/l2, n1[1]/l1+n2[1]/l2); l = math.hypot(*m) or 1
        far = d*min(1.9, 2/max(.6, l))
        out.append((p[0]+m[0]/l*far, p[1]+m[1]/l*far))
    return out


# ---- a sheet ---------------------------------------------------------------------------------------------------------
class Sheet:
    """One picture: flat outlines in the order they are laid."""
    def __init__(self): self.laid, self.at = [], (0, 0, 0, 1, 1)

    def place(self, x=0., y=0., deg=0., size=1., flip=1):
        """Where, how large and how turned what comes next is laid. flip -1 mirrors it top to bottom first."""
        self.at = (x, y, deg, size, flip)
        return self

    def fill(self, poly, col):
        if len(poly) < 3: return
        x, y, deg, size, flip = self.at
        self.laid.append(([(x+q[0], y+q[1]) for q in (turn((p[0]*size, p[1]*size*flip), deg) for p in poly)], col))

    def rub(self, poly):
        """Takes away what is there."""
        self.fill(poly, None)

    def band(self, line, left, right, col):
        """A stroke of a brush along a line: left and right say how far it reaches to either side at a share of its length (less than nothing: across to the other)."""
        n, N = len(line)-1, normals(line)
        a = [(p[0]+q[0]*left(i/n), p[1]+q[1]*left(i/n)) for i, (p, q) in enumerate(zip(line, N))]
        b = [(p[0]-q[0]*right(i/n), p[1]-q[1]*right(i/n)) for i, (p, q) in enumerate(zip(line, N))]
        for i in range(n): self.fill([a[i], a[i+1], b[i+1], b[i]], col)

    def paint(self, w, h, metre, centre=(.5, .5), fine=4):
        """The picture, w by h pixels with metre pixels to the metre. centre: where (0, 0) lies, as shares from the left and from the top."""
        W, H, k = w*fine, h*fine, metre*fine
        im = Image.new('RGBA', (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
        for poly, col in self.laid:
            d.polygon([(W*centre[0]+x*k, H*centre[1]-y*k) for x, y in poly], fill=(0, 0, 0, 0) if col is None else (*col, 255))
        a = np.asarray(im, np.float32).reshape(h, fine, w, fine, 4).mean((1, 3))       # what is drawn is solid, so this is an average of drawn paint alone
        cover = a[..., 3:4]/255
        a[..., :3] = np.where(cover > 0, a[..., :3]/np.maximum(cover, 1e-4), np.float32(INK))   # clear pixels keep the ink of the outline: no pale rim when they are mixed in
        return Image.fromarray(np.rint(np.clip(a, 0, 255)).astype(np.uint8), 'RGBA')


def swell(rise=.3, fall=.7, start=0., end=0.):
    """How a brush presses: from a point to its fullest at rise..fall and back to a point."""
    return lambda s: lerp(start, 1., math.sin(clamp(s/rise)*math.pi/2)**.8) if s < rise else 1. if s < fall else lerp(end, 1., math.cos(clamp((s-fall)/(1-fall))*math.pi/2)**.8)


def lune(sheet, line, width, press, thin=1., ink=.018, edge=GOLD, gold=.1, lit=LIT, body=BODY, shade=SHADE, inner=0., gilds=True, bands=(1., .72, .40)):
    """One lacquered crescent along a line: the left of the line is its leading edge. From there: a hair of gold, lit, body, shade, and ink round them all. bands: how far across shade, body and lit reach.
    thin 0..1 is what is left of its width, taken from the inside. inner: how much of the width lies outside the line. gilds: as it thins, gold is what is left."""
    w = lambda s: width*thin*press(s)
    out = lambda s: inner*w(s)
    rim = lambda s: ink*min(1, press(s)*2.4)*(.45+.55*thin)
    sheet.band(line, lambda s: out(s)+rim(s), lambda s: w(s)-out(s)+rim(s), INK)
    cut = lambda k: (lambda s: w(s)*k-out(s))
    if shade: sheet.band(line, out, cut(bands[0]), shade)
    if body: sheet.band(line, out, cut(bands[1]), body)
    if lit: sheet.band(line, out, cut(bands[2]), lit)
    if edge and gold: sheet.band(line, out, lambda s: min(w(s)*(lerp(1., .34, smooth(.12, .5, thin)) if gilds else .34), width*gold*press(s))-out(s), edge)


def lacquer(*args, **kw):
    """A lune of the third phase: near-black plum is most of it, crimson a band behind the hot edge."""
    lune(*args, **{'bands': (.72, .50, .21), **kw})


def barb(sheet, line, at, length, base, col=BODY, tip=LIT, ink=.016, back=.6):
    """A rose's thorn on the outer side of a line, swept back against its way."""
    n = len(line)-1; i = min(n, max(0, int(at*n))); p, q = line[i], normals(line)[i]
    t = (q[1], -q[0])
    here = lambda along, up: (p[0]+t[0]*along+q[0]*up, p[1]+t[1]*along+q[1]*up)
    point = here(-length*back, length)
    front = bezier([here(base*.6, -.01), here(base*.35, length*.5), point], 7); rear = bezier([point, here(-base*.5-length*back*.3, length*.35), here(-base*.6, -.01)], 7)
    sheet.fill(grow(front+rear[1:], ink), INK)
    sheet.fill(front+rear[1:], col)
    if tip: sheet.fill(front+[here(-length*back*.55, length*.45), here(0, -.01)], tip)


def shard(sheet, c, size, deg, col=LIT, ink=.014, fat=.36):
    """A petal in the air, as in her aura: a pointed leaf with a notch."""
    l = [(-1, 0), (-.35, fat), (.45, fat*.9), (1, .12), (.8, 0), (1, -.12), (.45, -fat*.9), (-.35, -fat)]
    pts = [turn((c[0]+x*size, c[1]+y*size), deg, c) for x, y in l]
    sheet.fill(grow(pts, ink), INK); sheet.fill(pts, col)


def book(sheets, cols, rows, w, h, metre, centre=(.5, .5)):
    """A flipbook of the sheets, read from the left and from the top."""
    out = Image.new('RGBA', (cols*w, rows*h), (*INK, 0))
    for i, s in enumerate(sheets): out.paste(s.paint(w, h, metre, centre), (i % cols*w, i//cols*h))
    return out
