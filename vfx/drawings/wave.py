"""Shockwave: three strokes of a brush that chase each other round a broken circle, with thorns on their backs. Four pictures, each thinner than the one before, for a ring that is thrown wide and dries."""
from ink import *

STROKES = [(196, 74, .150), (62, -52, .118), (-64, -152, .132)]       # from, to, how broad


def sheet(k):
    s = Sheet(); thin = (1, .66, .36, .15)[k]
    for a0, a1, width in STROKES:
        short = 10*k
        line = arc(.90, a0-short*.4, a1+short, 60)
        if k < 3:
            for at in (.34, .50, .64): barb(s, line, at, .085*thin, .085*thin, ink=.011)
        lacquer(s, line, width, swell(.30, .42), thin, ink=.013, gold=.10, gilds=False)
    return s


def build(): return {'T_AkariWave01': book([sheet(k) for k in range(4)], 2, 2, 512, 512, 250)}
