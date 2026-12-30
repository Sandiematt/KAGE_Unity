"""Hellwheel: three sickles on one wheel, open in the middle. They run out as the wheel turns over forward, a gold tooth on each, and unwind to three hairs of gold."""
from ink import *

TIME = [0, 1, 2, 3, 4, 5, 6, 7, 9, 12, 15, 18, 21, 24, 27, 30]


def sickle(s, t, k):
    t -= .7*k
    if t < 0: return
    round_ = 205*out_cubic((t+1)/22)+62*t/22            # how far the wheel has gone, degrees
    line = []
    for i in range(61):
        u = i/60
        line.append(polar(lerp(.50, 1.13, u**.75)*(1+.10*smooth(8, 30, t)), 168-120*k+158*(1-u)-158-round_*.62+79))
    head, tail = out_quint((t+2)/6), smooth(7, 31, t)**1.25*.86
    if head-tail < .05: return
    way, thin = part(line, tail, head, 30), 1-.88*smooth(6, 21, t)
    left = 1-smooth(9, 15, t)
    if left > .05 and head > .85:
        # the tooth hooks inward behind the point
        i = 50; p, q = line[i], normals(line)[i]; f = (q[1], -q[0])
        here = lambda a, d: (p[0]+f[0]*a-q[0]*d, p[1]+f[1]*a-q[1]*d)
        tooth = bezier([here(.09, .06), here(.16, .22), here(.05, .40*left+.02)], 8)+bezier([here(.05, .40*left+.02), here(-.01, .22), here(-.07, .08)], 8)[1:]
        s.fill(grow(tooth, .02), INK); s.fill(tooth, GOLD)
    for j in range(3):
        at, gone = .34+.17*j, 6+2.2*j
        if at > head-.12: continue
        left = 1-smooth(gone, gone+3, t)
        if left > .05: barb(s, line, at, .13*left, .12*left)
    lacquer(s, way, .25, swell(.62, .72), thin, ink=.02, gold=.11)


def sheet(t):
    s = Sheet()
    for k in (2, 1, 0): sickle(s, t, k)
    return s


def build(): return {'T_AkariWheel01': book([sheet(t) for t in TIME], 4, 4, 256, 256, 92)}
