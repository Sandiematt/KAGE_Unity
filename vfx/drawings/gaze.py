"""Hannya Flare: the two eyes of the mask. A pair of slanted slits tear open to white gold, burn for a breath and narrow to a coal."""
from ink import *

WIDE = [.10, .35, .85, 1.12, 1.0, .96, .92, .88, .80, .70, .58, .46, .34, .22, .12, .05]


def one(s, side, o, i):
    s.place(side*.29, 0, side*-19, 1, 1)
    long = .235*(1 if i > 1 else .75)
    up = bezier([(-long, 0), (-long*.4, .19*o), (long*.5, .20*o), (long*1.15, .03)], 16); low = bezier([(long*1.15, .03), (long*.3, -.10*o), (-long*.4, -.09*o), (-long, 0)], 16)
    if side < 0: up, low = [(-x, y) for x, y in up], [(-x, y) for x, y in low]
    s.place(side*.29, 0, side*19, 1, 1)
    lens = up+low[1:-1]
    s.fill(grow(lens, .034), INK); s.fill(grow(lens, .016), LIT)
    s.fill(lens, GOLD if i < 9 else LIT)
    if o > .2 and i < 10: s.fill(grow(lens, -.030*min(1, o)), CORE)


def sheet(i):
    s = Sheet()
    for side in (-1, 1): one(s, side, WIDE[i], i)
    return s


def build(): return {'T_AkariGaze01': book([sheet(i) for i in range(16)], 4, 4, 256, 128, 190)}
