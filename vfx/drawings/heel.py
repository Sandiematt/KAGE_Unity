"""Heel Arc: a heel goes up and over. A delicate arc a hand wide that rises from the deck, bends at the heel and runs out to a needle on the far side. It is drawn on in five frames and eaten from below;
where it ends it opens into the first two petals. The gold is on its outer edge."""
from rose import *

TIME = [0, 1, 2, 3, 4, 5, 6, 7, 9, 11, 13, 15, 17, 19, 21, 23]
WAY = chain([(-.34, -1.02), (.10, -.80), (.40, -.42), (.36, .02), (.08, .33), (-.34, .47), (-.66, .44)], 12)[::-1][::-1]


def sheet(t):
    s = Sheet()
    way = WAY
    head, tail = lerp(.14, 1, out_cubic((t+1)/6)), .97*smooth(5, 23, t)**1.1
    a, b = .96*smooth(8, 24, t), out_cubic((t-.6)/6)
    outer = [(p[0]+q[0]*-.085, p[1]+q[1]*-.085) for p, q in zip(way, normals(way))]
    if b-a > .06: hair(s, part(outer, a, b*.97, 40), .008, BLUSH)
    if head-tail > .05:
        press = lambda u: smooth(0, .6, u)**.8*(1-smooth(.70, 1, u)**1.3)
        line = part(way, tail, head, 60)[::-1]           # the left of the way leads: turned round, that is the outer side
        cut(s, line, .125, lambda u: press(1-u), 1-.55*smooth(6, 21, t), 0, gold=.15)
        dry = smooth(3, 14, t)
        if dry > .05:
            w = .125*(1-.55*smooth(6, 21, t)); back = part(way, tail, lerp(tail, head, .5*dry), 16)
            s.band(back, lambda u: .46*w*press(u*.5*dry)+.012*(1-u)**.6, lambda u: -.46*w*press(u*.5*dry)+.012*(1-u)**.6, None)
    for i in range(2):
        k = (t-5-i)/17
        if 0 <= k < 1: petal(s, (-.66-.09*out_cubic(k)-.05*i, .45+(.17, -.02)[i]*out_cubic(k)-.22*k*k), .17*min(1, .4+k*5)*(1-k**3), 165+(-1)**i*70*k, 2.6*k+i)
    return s


def build(): return {'T_AkariHeel01': book([sheet(t) for t in TIME], 4, 4, 192, 256, 126, (.63, .405))}
