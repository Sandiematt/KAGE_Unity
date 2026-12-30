"""Akari's silk, petals and wind as meshes for Effekseer: flat paints, an ink edge, a dark back.

    blender -b --factory-startup --python-exit-code 1 -P vfx/models/akari_silk.py

Writes vfx/models/Akari_*.efkmodel.

How they are made to be drawn without a depth buffer: every face is there twice, once for each side, and the recipe culls the side that looks away. The
faces that look inward come first in the list, so on anything wound round an axis the far half lies behind the near half however far it has turned.

U runs along a ribbon from .8, V across it round the middle. With T_Dot01 on it, clamped and scrolled by a negative U, a length of silk with rounded ends
runs along the way from its first end to its last. That length is .54 of U, so `span`, the U of the whole way, says how much of it is seen at once.
"""
import math
import struct
from pathlib import Path

from mathutils import Vector

HERE = Path(__file__).parent
INK, WINE, BACK = '2E0F22', '6E1230', '51152F'
BODY, LIT, ROSE, PALE = 'C8233F', 'DE3F58', 'EE7C93', 'FFD9E2'
GOLD, RED, RED_DEEP, JADE = 'D4AF6A', 'FF2D55', 'A3123A', '46D69B'


def rgb(h, alpha=255):
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (alpha,)


class Form:
    """Faces in the order they are painted. `inner` before `outer`."""

    def __init__(self, name):
        self.name, self.inner, self.outer = name, [], []

    def quad(self, corners, uvs, front, back):
        """Corners counter-clockwise as seen from the front side."""
        a, b, c, d = corners
        ua, ub, uc, ud = uvs
        if front:
            self.outer += [((a, b, c), (ua, ub, uc), rgb(front)), ((a, c, d), (ua, uc, ud), rgb(front))]
        if back:
            self.inner += [((a, c, b), (ua, uc, ub), rgb(back)), ((a, d, c), (ua, ud, uc), rgb(back))]

    def sheet(self, rows, bands, uv, closed=False):
        """`rows` is a list of functions of v (-1..1) to a point; `bands` = (v0, v1, front, back). The front looks along (row direction) x (v direction)."""
        for i in range(len(rows) - 1):
            p, q = rows[i], rows[i + 1]
            for v0, v1, front, back in bands:
                self.quad((p(v0), q(v0), q(v1), p(v1)), (uv(i, v0), uv(i + 1, v0), uv(i + 1, v1), uv(i, v1)), front, back)

    @property
    def faces(self):
        return self.inner + self.outer

    def write(self):
        # Corners that lie together with one paint are one corner. Nothing here is lit, so its normal may be the mean of its faces'.
        found, sums, tris = {}, [], []
        for back, (pts, uvs, col) in [(True, f) for f in self.inner] + [(False, f) for f in self.outer]:
            n = (pts[1] - pts[0]).cross(pts[2] - pts[0])
            if n.length < 1e-9:
                continue
            tri = []
            for p, u in zip(pts, uvs):
                key = (*(round(x, 5) for x in (*p, *u)), col, back)
                if key not in found:
                    found[key] = len(sums)
                    sums.append([p, u, col, Vector((0, 0, 0))])
                sums[found[key]][3] += n
                tri.append(found[key])
            tris.append(tri)
        data = struct.pack('<ifiii', 5, 1.0, 1, 1, len(sums))
        for p, u, col, n in sums:
            n = n.normalized() if n.length > 1e-9 else Vector((0, 0, 1))
            t = n.orthogonal().normalized()
            data += struct.pack('<14f4B', *p, *n, *n.cross(t), *t, *u, *col)
        data += struct.pack('<i', len(tris)) + b''.join(struct.pack('<3i', *t) for t in tris)
        (HERE / f'{self.name}.efkmodel').write_bytes(data)
        print(f'{self.name}: {len(tris)} triangles, {len(sums)} corners')
        return len(tris)


# Across a ribbon, from its lower edge to its upper one: ink, a gold thread, the lit side, the body, its shade, ink. The back is dark with one thread of light.
SILK = [(-1.0, -.84, INK, INK), (-.84, -.70, GOLD, WINE), (-.70, .02, LIT, BACK), (.02, .58, BODY, BACK), (.58, .84, WINE, WINE), (.84, 1.0, INK, INK)]


def taper(s, head=.16, tail=.3):
    """Half-width along a ribbon: narrow where it starts, a cut tail."""
    return min(1, s / head) ** .6 * min(1, (1 - s) / tail) ** .7


def ribbon_uv(n, span, round_off=.21):
    return lambda i, v: (.8 + span * i / n, .5 + round_off * v)


def helix(name, turns=1.6, half=.13, n=46):
    """Wound round +Y, radius 1 at the belt and 1 high; it breathes in and out as cloth does."""
    form = Form(name)
    rows = []
    for i in range(n + 1):
        s = i / n
        a = 2 * math.pi * turns * s
        r = .86 + .12 * math.sin(s * 7.3) + .1 * s
        y = s + .012 * math.sin(s * 23)
        w = half * taper(s) + .004
        lean = .35 * math.sin(s * 5.2)

        def at(v, a=a, r=r, y=y, w=w, lean=lean):
            q = r + lean * w * v
            return Vector((q * math.sin(a), y + w * v, q * math.cos(a)))
        rows.append(at)
    form.sheet(rows, SILK, ribbon_uv(n, .80))
    return form


def wave(name, n=40, half=.062):
    """A pennant thrown along +X, 1 long: one slow wave, and it turns over once on the way so that its back is seen."""
    form = Form(name)
    rows = []
    for i in range(n + 1):
        s = i / n
        c = Vector((s, .15 * s ** .8 * math.sin(s * 6.6 + .4), .1 * math.sin(s * 5)))
        d = Vector((1, .15 * 6.6 * s ** .8 * math.cos(s * 6.6 + .4), 0)).normalized()
        turn = math.pi * (1 / (1 + math.exp(-(s - .52) * 17)))
        side = Vector((-d.y, d.x, 0)) * math.cos(turn) + Vector((0, 0, 1)) * math.sin(turn)
        w = half * taper(s, .1, .42) * (1 + .25 * math.sin(s * 9)) + .004
        rows.append(lambda v, c=c, side=side, w=w: c + side * (w * v))
    form.sheet(rows, SILK, ribbon_uv(n, .62))
    return form


def ring(name, sweep=330, half=.15, n=48):
    """The track of a turn: a band on a circle of radius 1 round +Y that lies nearly flat, like the hem of a skirt."""
    form = Form(name)
    rows = []
    for i in range(n + 1):
        s = i / n
        a = math.radians(sweep) * s
        w = half * taper(s, .5, .1) + .004
        y = .05 * math.sin(s * 11)

        def at(v, a=a, w=w, y=y):
            q = 1 - .8 * w * (1 - v)
            return Vector((q * math.sin(a), y + .6 * w * v, q * math.cos(a)))
        rows.append(at)
    form.sheet(rows, SILK, ribbon_uv(n, .75))
    return form


def gust(name, down=False, sweep=150, n=30):
    """The wind off a fan, bowed toward +X: a crescent with a fan's thorns on its rim, and two hairs of a dry brush that lag behind it. It is drawn upward, or
    `down`."""
    form = Form(name)

    def strand(radius, wide, first, last, bands, steps, thorns=0.0):
        rows = []
        for i in range(steps + 1):
            s = first + (last - first) * i / steps
            a = math.radians((s - .5) * sweep)
            body = max(0, math.sin(math.pi * i / steps)) ** .8
            rim = radius + thorns * (1 - abs(((s * 10) % 1) * 2 - 1)) ** 1.5 * body
            low = radius - wide * body - .006

            def at(v, a=a, rim=rim, low=low):
                r = low + (rim - low) * (v + 1) / 2
                return Vector((r * math.cos(a) - .12 * (1 - v) * (a * a) * .2, r * math.sin(a), .30 * (1 - r)))
            rows.append(at)
        uv = ribbon_uv(1, .60, .10)
        form.sheet(rows, bands, lambda i, v: uv(1 - first - (last - first) * i / steps if down else first + (last - first) * i / steps, v))
    # Both sides wear the same paints: mirrored to the left it is seen from behind.
    strand(.60, .06, .30, .92, [(-1, 1, INK, INK)], 10)
    strand(.71, .10, .14, .80, [(-1, -.5, INK, INK), (-.5, .55, WINE, WINE), (.55, 1, INK, INK)], 14)
    strand(1.0, .23, 0, 1, [(-1, -.80, INK, INK), (-.80, -.35, WINE, WINE), (-.35, .30, BODY, BODY), (.30, .58, LIT, LIT), (.58, .78, GOLD, GOLD), (.78, 1, INK, INK)], n + 10, .075)
    return form


def edge(name, down=False, sweep=150, n=30):
    """The leading edge of `gust` alone, a hair wide, in the colour of a contact: it lies on the crescent for the frames in which it strikes."""
    form, rows = Form(name), []
    for i in range(n + 1):
        s = i / n
        a = math.radians((s - .5) * sweep)
        body = max(0, math.sin(math.pi * s)) ** .8
        rim = 1 + .075 * (1 - abs(((s * 10) % 1) * 2 - 1)) ** 1.5 * body - .012
        low = rim - .075 * body - .002
        rows.append(lambda v, a=a, rim=rim, low=low: Vector(((low + (rim - low) * (v + 1) / 2) * math.cos(a), (low + (rim - low) * (v + 1) / 2) * math.sin(a), .004)))
    uv = ribbon_uv(1, .60, .10)
    form.sheet(rows, [(-1, 1, PALE, PALE)], lambda i, v: uv(1 - i / n if down else i / n, v))
    return form


def star(name):
    """The glint of a contact as she is drawn: four points, the upright pair the longer, ink round it, gold, and a hot middle. Its long arm is 1 from its eye."""
    form = Form(name)
    for grow, k, col in ((.045, 1, INK), (0, 1, GOLD), (-.024, .78, PALE)):
        for arm in range(4):
            along = Vector((0, 1, 0)) if arm % 2 == 0 else Vector((1, 0, 0))
            along = along if arm < 2 else -along
            side = Vector((-along.y, along.x, 0))
            long = (1 if arm % 2 == 0 else .62) * k + (grow * 2.6 if grow > 0 else 0)
            waist = .084 + grow * .8
            pts = (Vector((0, 0, 0)), along * waist * .9 - side * waist, along * long, along * waist * .9 + side * waist)
            form.quad(pts, ((.5, .5),) * 4, col, col)
    return form


def petal(name, front, tip, shade, n=6):
    """A cherry petal: 1 high from its root, notched, cupped. Its back is dark."""
    form = Form(name)

    def rows_for(grow):
        rows = []
        for i in range(n + 1):
            s = i / n
            w = .40 * math.sin(math.pi * min(1, (s * .86 + .02) ** 1.15)) ** .8 + grow

            def at(v, s=s, w=w):
                notch = .30 * max(0, 1 - abs(v)) * max(0, (s - .5) / .5)
                return Vector((w * v, s * (1 + 2 * grow) - grow - notch, .3 * (w * v) ** 2 * 3 - .22 * math.sin(math.pi * s)))
            rows.append(at)
        return rows
    uv = lambda i, v: ((v + 1) / 2, i / n)
    form.sheet(rows_for(.055), [(-1, 0, INK, INK), (0, 1, INK, INK)], uv)
    low, high = rows_for(0)[:4], rows_for(0)[3:]
    form.sheet(low, [(-1, -.1, shade, BACK), (-.1, 1, front, BACK)], uv)
    form.sheet(high, [(-1, -.1, front, WINE), (-.1, 1, tip, WINE)], uv)
    return form


def cage(name, lean, curl, blades=6, n=7, foot=.34, wide=.40, paints=(PALE, RED, RED_DEEP)):
    """Six lotus blades in a ring round +Y, 1 high when they stand. `lean`: how far they fall open from upright, in degrees; `curl`: how far each tip bends on
    from there (+ outward, - in over the one they close on). Three of these, held in turn, are the cage closing."""
    form = Form(name)
    rim, lit, deep = paints
    outside = [(-1.0, -.86, INK, INK), (-.86, -.74, rim, deep), (-.74, -.07, lit, WINE), (-.07, .07, GOLD, INK), (.07, .74, deep, WINE), (.74, .86, lit, deep), (.86, 1.0, INK, INK)]
    parts = []
    for k in range(blades):
        around = 2 * math.pi * (k + .5) / blades
        out, side = Vector((math.sin(around), 0, math.cos(around))), Vector((math.cos(around), 0, -math.sin(around)))
        p, rows = out * foot, []
        for i in range(n + 1):
            s = i / n
            tilt = math.radians(lean + curl * (2 * s - .7))
            along = out * math.sin(tilt) + Vector((0, 1, 0)) * math.cos(tilt)
            face = out * math.cos(tilt) - Vector((0, 1, 0)) * math.sin(tilt)
            w = wide * min(1, (s + .22) / .55) ** .8 * max(0, 1 - s ** 2.6) ** .8 + .003
            rows.append(lambda v, p=p, w=w, face=face: p + side * (w * v) - face * (.5 * w * v * v))
            p = p + along * (1 / n)
        one = Form('')
        one.sheet([lambda v, r=r: r(-v) for r in rows], [(-b, -a, f, q) for a, b, f, q in reversed(outside)], ribbon_uv(n, .50, .10))
        parts.append(one)
    for part in ('inner', 'outer'):
        for one in parts:
            getattr(form, part).extend(getattr(one, part))
    return form


def parasol(name, ribs=12):
    """The thrown fan as the wind opens it: a shallow cone of radius 1 with a fan's thorned rim, its crown to +Z. Seen from below it shows its ribs."""
    form = Form(name)
    n = ribs * 2

    def point(r, k, z):
        a = 2 * math.pi * k / n
        return Vector((r * math.cos(a), r * math.sin(a), z))

    def z(r):
        return .34 * (1 - r) ** 1.0

    rim = lambda r, k: r * (1.0 if k % 2 == 0 else .90)
    rings = [(1.10, .94, INK, INK), (.94, .80, ROSE, WINE), (.80, .73, GOLD, GOLD), (.73, .27, None, None), (.27, .13, INK, INK), (.13, .0, GOLD, GOLD)]
    for outer, inner, front, back in rings:
        for k in range(n):
            out = [rim(outer, q) if outer > .75 else outer for q in (k, k + 1)]
            inn = [rim(inner, q) if inner > .75 else inner for q in (k, k + 1)]
            f = front or (LIT if k % 4 < 2 else BODY)
            b = back or (BACK if k % 2 else WINE)
            pts = (point(out[0], k, z(outer)), point(out[1], k + 1, z(outer)), point(inn[1], k + 1, z(inner)), point(inn[0], k, z(inner)))
            uv = tuple(((p.x + 1) / 2, (p.y + 1) / 2) for p in pts)
            form.quad(pts, uv, f, b)
    # The ribs are lines of ink outside and of gold inside.
    for k in range(0, n, 2):
        a = 2 * math.pi * k / n
        side = Vector((-math.sin(a), math.cos(a), 0))
        lo, hi = point(.80, k, z(.80)), point(.25, k, z(.25))
        up = Vector((0, 0, .004))
        pts = (lo - side * .020 + up, lo + side * .020 + up, hi + side * .011 + up, hi - side * .011 + up)
        form.quad(pts, tuple(((p.x + 1) / 2, (p.y + 1) / 2) for p in pts), INK, GOLD)
    return form


FORMS = [helix('Akari_SilkCoil'), wave('Akari_SilkWave'), ring('Akari_SilkRing'), gust('Akari_FanWind'), gust('Akari_FanWindDown', True),
         edge('Akari_FanEdge'), edge('Akari_FanEdgeDown', True), star('Akari_Star'),
         petal('Akari_PetalCrimson', BODY, LIT, WINE), petal('Akari_PetalRose', LIT, ROSE, BODY), petal('Akari_PetalRed', RED, PALE, RED_DEEP),
         cage('Akari_LotusOpen', 62, 22), cage('Akari_LotusHalf', 26, 12), cage('Akari_LotusShut', 2, -30),
         cage('Akari_PetalCrown', 48, 30, 8, 6, .5, .34, (ROSE, BODY, WINE)), parasol('Akari_Parasol')]


for form in FORMS:
    assert form.write() <= 1500, form.name
