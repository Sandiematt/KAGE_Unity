"""Oni Fangs: her two fans close on him like a pair of jaws. Each is one long hook with two fangs on its inner side and a rose's thorns on its back. They snap to in three pictures,
cross at the tips, and thin from the root while the thorns drop off."""
from ink import *

TIME = [0, 1, 2, 3, 4, 5, 6, 7, 9, 12, 15, 18, 21, 24, 27, 30]       # the frame each picture stands for: the first half on ones, the rest on twos


def fang(s, line, at, length, base, lean):
    """A tooth on the inner side, curving with the hook."""
    i = int(at*(len(line)-1)); p, q = line[i], normals(line)[i]; t = (q[1], -q[0])
    here = lambda along, down: (p[0]+t[0]*along-q[0]*down, p[1]+t[1]*along-q[1]*down)
    tip = here(lean, length)
    one = bezier([here(base, .0), here(base*.95+lean*.25, length*.55), tip], 8); two = bezier([tip, here(-base*.35+lean*.2, length*.5), here(-base, .0)], 8)
    s.fill(grow(one+two[1:], .018), INK); s.fill(one+two[1:], GOLD); s.fill(one+[here(0, .0)], IVORY)


def jaw(s, t, flip, reach, late):
    t -= late
    if t < 0: return
    shut = out_back((t+.6)/4.6, 1.0)
    line = bezier([(-1.12, .20), (-.74, .92), (.34, 1.06), (.86, .56), (1.02, .02), (.58, -.30)], 60)
    head = out_quint((t+2)/6)
    tail = smooth(7, 31, t)**1.25*.90
    if head-tail < .05: return
    s.place(-.02, 0, 0, 1, flip)
    line = [turn(p, lerp(27, -3, shut), (-1.12, .20)) for p in line]
    line = [(x*reach, y*reach) for x, y in line]
    way = part(line, tail, head, 30)
    left = 1-smooth(9, 16, t)
    if left > .05 and head > .9:
        fang(s, line, .46, .56*left, .085*left, .10); fang(s, line, .60, .43*left, .066*left, .05)
    for k in range(3):
        at, gone = .30+.16*k, 7+1.8*k
        if at > head-.12: continue
        left = 1-smooth(gone, gone+3, t)
        if left > .05: barb(s, line, at, .15*left, .13*left)
        elif t < gone+13:
            q = t-gone-3; p = line[int(at*60)]
            shard(s, (p[0]-.02*q, p[1]+.05-.005*q*q*flip), .062*(1-smooth(5, 11, q)), 60+q*24, LIT if k % 2 else BODY)
    lacquer(s, way, .235, swell(.55, .60), 1-.88*smooth(6, 21, t), ink=.02, gold=.13)


def sheet(t):
    s = Sheet()
    jaw(s, t, -1, .93, 1); jaw(s, t, 1, 1, 0)
    return s


def build(): return {'T_AkariFangs01': book([sheet(t) for t in TIME], 4, 4, 256, 256, 98)}
