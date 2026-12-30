"""Snap Crescent: the cut of the open fan in the first phase. One slim sakura crescent round the hand that holds the fan, plum behind it and a hair of gold on the edge that leads. It is drawn on in
four frames from over her fan to below it, stands for a breath, and is eaten from its beginning, which runs dry like a brush. A gold thread follows a finger's breadth outside and lets go last."""
from rose import *

TIME = [0, 1, 2, 3, 4, 5, 6, 7, 9, 11, 13, 15, 17, 19, 21, 23]


def sheet(t):
    s = Sheet()
    whole = arc(.70, 132, -44, 72, (-.04, 0), 1.06, 8)
    thread = arc(.835, 104, -34, 60, (-.04, 0), 1.04, 8)
    a, b = smooth(6, 24, t-1.4)**1.1, out_quint((t+.4)/5)
    if b-a > .05: hair(s, part(thread, a, b, 36), .0095*(1-.5*smooth(12, 24, t)), OLDGOLD)
    head, tail = lerp(.16, 1, out_quint((t+1)/5)), .97*smooth(4, 23, t)**1.15
    if head-tail > .05:
        press = lambda u: smooth(0, .62, u)**.9*(1-smooth(.58, 1.02, u)**1.15)
        cut(s, part(whole, tail, head, 56), .20, press, 1-.62*smooth(5, 21, t), smooth(2, 13, t))
    for i, (at, born) in enumerate(((.90, 4), (.62, 6), (.985, 3))):        # three petals of it come off its outer edge
        k = (t-born)/(15+2*i)
        if not 0 <= k < 1: continue
        p, n = whole[int(at*72)], polar(1, (12, 52, -34)[i])
        go = .17*out_cubic(k)
        petal(s, (p[0]+n[0]*(.05+go), p[1]+n[1]*(.05+go)-.16*k*k), .17*min(1, .4+4*k)*(1-k**2.6), (-60, 10, -110)[i]+150*k, 2.4*k+i)
    return s


def build(): return {'T_AkariSnap01': book([sheet(t) for t in TIME], 4, 4, 256, 256, 128)}
