"""Fault Bloom: a rose's thorn a man and a half high breaks the deck. Ink on one side, crimson on the other, gold at the tip, two spurs and torn petals at its foot. It overshoots by a hand,
stands, then comes apart from the tip down and falls as petals."""
from ink import *

TIME = [0, 1, 2, 3, 5, 7, 10, 14, 18, 21, 24, 27, 30, 34, 38, 42]


def spike(s, foot, lean, high, wide, up, gone, gold=True, barbs=()):
    """up 0..1.1 how far it is out of the deck, gone 0..1 how much of it is eaten from the tip."""
    if up <= .03 or gone >= .97: return
    top = high*up
    way = bezier([(foot, -.02), (foot+lean*.1, top*.4), (foot+lean*.35, top*.75), (foot+lean, top)], 40)
    end = 1-gone
    way = part(way, 0, end, 26)
    w = lambda u: wide*(1-(u*end)**1.35)*(1+.10*math.sin(u*9+lean*4))*(1-.45*gone)*(1 if gone < .02 else 1-.85*smooth(.62, 1, u))
    for at, side, size in barbs:
        if at > end-.10: continue
        k = int(at/end*26); p, r = way[k], w(at/end); x = p[0]+side*r*.7
        tip = (x+side*(size+r*.3), p[1]+size*.62)
        thorn = bezier([(x, p[1]-size*.62), (x+side*size*.55, p[1]-size*.22), tip], 8)+bezier([tip, (x+side*size*.30, p[1]+size*.25), (x, p[1]+size*.42)], 8)[1:]
        s.fill(grow(thorn, .018), INK); s.fill(thorn, SHADE if side > 0 else LIT)
    s.band(way, lambda u: w(u)+.022, lambda u: w(u)+.022, INK)
    if gone < .02: s.fill([(way[-1][0]-.02, way[-1][1]-.03), (way[-1][0]+lean*.03, way[-1][1]+.045), (way[-1][0]+.02, way[-1][1]-.03)], INK)
    s.band(way, w, w, SHADE)
    s.band(way, w, lambda u: w(u)*(-.15+.35*math.sin(u*5.5+.6)), BODY)
    s.band(way, w, lambda u: -w(u)*(.45+.25*math.sin(u*5.5+.6)), LIT)
    if gold and end > .84:
        tip = part(way, .80/end, 1, 12)
        s.band(tip, lambda u: w(lerp(.80/end, 1, u)), lambda u: w(lerp(.80/end, 1, u))*(-.2+1.2*u), GOLD)


def torn(s, x, reach, high, up, gone):
    """A petal of the deck's bloom, thrown open to one side."""
    if up <= 0 or gone >= 1: return
    side = 1 if reach > 0 else -1
    line = bezier([(x, -.03), (x+reach*.25, high*1.25*up), (x+reach*.8, high*1.2*up), (x+reach*up, high*.35*up)], 22)
    if side > 0: lacquer(s, line, .15*(1-gone), swell(.4, .5, .5), ink=.018, gold=.09)
    else:
        q = Sheet(); q.at = s.at; m = [(-a, b) for a, b in line]; lacquer(q, m, .15*(1-gone), swell(.4, .5, .5), ink=.018, gold=.09)
        s.laid += [([(-a, b) for a, b in poly], col) for poly, col in q.laid]


def sheet(t):
    s = Sheet()
    up = out_back((t+1)/5, 1.6); eaten = smooth(17, 38, t)
    # the pool it comes out of
    pool = .50*out_cubic((t+1)/4)*(1-smooth(28, 39, t))
    if pool > .02: s.fill(arc(1, 0, 360, 30, (0, 0))and [(math.cos(a*math.tau/40)*pool*(1+.10*math.sin(a*3)), .012+math.sin(a*math.tau/40)*pool*.13) for a in range(40)], INK)
    torn(s, -.10, -.46, .30, out_cubic((t-1)/4), smooth(24, 34, t)); torn(s, .10, .42, .24, out_cubic((t-2)/4), smooth(26, 36, t))
    spike(s, -.17, -.24, .92, .085, out_back((t-1)/5, 1.4), smooth(15, 30, t))
    spike(s, .19, .20, .66, .075, out_back((t-2)/5, 1.4), smooth(17, 32, t))
    spike(s, 0, .06, 2.05, .165, up, eaten, barbs=((.24, 1, .19), (.40, -1, .17), (.56, 1, .13), (.68, -1, .10)))
    # what it comes apart into
    for k in range(11):
        born = 17.5+1.6*k; q = t-born
        if q < 0: continue
        y0 = 2.05*(1-smooth(17, 38, born)); side = 1 if k % 2 else -1
        x = side*(.05+.022*q+.05*hash1(k)); y = y0-.0072*q*q+.03*q; lies = y < .03
        q_ = q if not lies else (.03+math.sqrt(.0009+4*.0072*max(0, y0-.03)))/(2*.0072)
        shard(s, (side*(.05+.022*q_+.05*hash1(k)), max(.03, y)), (.052+.03*hash1(k, 2))*(1-smooth(38+k*.35, 43.5, t)), (4*side if lies else 90*hash1(k, 3)+q*17*side), (LIT, BODY, GOLD, BODY)[k % 4])
    return s


def build(): return {'T_AkariThorn01': book([sheet(t) for t in TIME], 8, 2, 128, 256, 100, (.5, .945))}
