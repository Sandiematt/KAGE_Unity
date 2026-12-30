"""Jade Dart, the contact: a poisoned petal goes in and jade splashes back out of the wound, against the way it came: drops with long tails, no two alike, and a small flower of jade with pointed
petals that opens where it struck, turns, and folds shut. Only jade, with dark jade for ink. It flew to the right."""
from rose import *

TIME = [0, 1, 2, 3, 4, 5, 6, 7, 8, 10, 13, 16, 19, 22, 25, 28, 32, 36]
DROPS = ((172, .92, .056), (149, .56, .034), (198, .70, .048), (121, .44, .042), (229, .34, .026), (96, .25, .020), (28, .27, .022))


def sheet(t):
    s = Sheet(); old, ink.INK = ink.INK, JADEINK
    for i, (deg, far, fat) in enumerate(DROPS):
        k = clamp((t-.12*i)/37)
        if k >= 1: continue
        d = polar(1, deg); head = far*out_quint((t+1.2-.2*i)/7); long = far*lerp(1.02, .30, smooth(2, 15, t))*(1-.8*smooth(28, 37, t)); root = max(0, head-long)
        drop = lambda q: (d[0]*q, d[1]*q-.68*(k*(.4+.6*q/far))**2)
        if head-root > .015:
            line = [drop(lerp(root, head, u/16)) for u in range(17)]; w = fat*(1-.25*smooth(10, 26, t))*(1-.85*smooth(27, 37, t)); rim = .014*(1-.6*smooth(27, 37, t))
            shape = lambda u: smooth(0, .8, u)**1.4*(1-smooth(.86, 1.02, u)**2)
            s.band(line, lambda u: w*shape(u)+rim, lambda u: w*shape(u)+rim, JADEINK)
            s.band(line, lambda u: w*shape(u), lambda u: w*shape(u), JADEDEEP if i in (3, 5) else JADE)
            s.band(part(line, .45, .93, 8), lambda u: w*.62*math.sin(u*math.pi), lambda u: -w*.18*math.sin(u*math.pi), JADELIT)
    r = .165*out_back((t+.8)/3.4)*(1-smooth(9, 25, t)**1.2); fold = lerp(1, .45, smooth(9, 23, t))
    if r > .02:
        for back in (True, False):
            for k in range(5):
                deg = 18+72*k+26*smooth(2, 20, t); c = polar(r*.52, deg)
                line = [(-.5, 0), (-.28, -.12*fold), (-.02, -.25*fold), (.24, -.21*fold), (.52, -.07*fold), (.78, .02), (.50, .10*fold), (.22, .22*fold), (-.02, .24*fold), (-.28, .12*fold)]
                pts = [turn((c[0]+x*r, c[1]+y*r), deg, c) for x, y in line]
                if back: s.fill(grow(pts, .014), JADEINK)
                else: s.fill(pts, JADE); s.fill([pts[0]]+pts[5:], JADELIT); s.fill([pts[0], pts[2], turn((c[0]+.5*r, c[1]), deg, c)], JADEDEEP)
        s.fill(arc(r*.17, 0, 360, 12), JADEDEEP)
    ink.INK = old
    return s


def build(): return {'T_AkariJade01': book([sheet(t) for t in TIME], 6, 3, 192, 192, 132, (.68, .36))}
