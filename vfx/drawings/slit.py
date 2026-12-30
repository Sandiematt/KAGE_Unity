"""Paper Slit: the picture is cut open, upright, as tall as she is, and light stands in the cut: a hair, then a leaf of light with a plum edge, one lip torn and the other turned
back towards us like the edge of a page. It opens in three frames and shuts sideways like a page; only the hair is left, and that breaks in the middle and runs out up and down."""
from rose import *

TIME = [0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 14, 16, 18]
H = 1.27


def sheet(t):
    s = Sheet()
    tall = H*lerp(.45, 1, out_quint((t+1)/3)); open_ = .125*out_back((t+.3)/3.6, 1.2)*(1-smooth(4.5, 13, t))
    side = -.05*smooth(4, 13, t)
    form = lambda y: max(0, 1-y*y)**.9
    torn = lambda y: open_*form(y)*(1+.42*(hash1(int((y+1)*9), 3.)-.3))
    if open_ > .012:
        ys = [i/44*2-1 for i in range(45)]
        def leaf(share, high, extra=0., left=torn): return [(side-(left(y)*share+extra*form(y)**.4), y*tall*high) for y in ys]+[(side+open_*form(y)*share+extra*form(y)**.4, y*tall*high) for y in reversed(ys)]
        s.fill(leaf(1, 1.035, .021), PLUM)
        s.fill(leaf(1, 1), SAKURA)
        s.fill(leaf(.66, .95), BLUSH)
        s.fill(leaf(.30, .88, 0., lambda y: open_*form(y)), PALE)
        # the lip that is turned back: one long curl along the clean edge, its dark side towards us
        edge = [(side+open_*form(y)+.004, y*tall) for y in [lerp(-.52, .80, i/40) for i in range(41)]]
        curl = .115*min(1, open_/.09)
        lune(s, edge[::-1], curl, lambda u: smooth(0, .34, u)*(1-smooth(.45, 1, u))**1.1, 1., ink=.014, gold=.12, edge=OLDGOLD, lit=DEEP, body=SAKURA, shade=BLUSH, inner=1.)
    gap = smooth(11, 18, t)
    for up in (1, -1):
        a, b = lerp(0, 1.02, gap), 1.05*out_quint((t+1.5)/3)
        if b-a > .04 and (open_ <= .05 or t < 2): hair(s, [(side, up*tall*lerp(a, b, i/16)) for i in range(17)], .012, PALE, edge=.013)
    return s


def build(): return {'T_AkariSlit01': book([sheet(t) for t in TIME], 8, 2, 128, 512, 186)}
