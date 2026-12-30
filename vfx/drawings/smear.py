"""Slip Wake: what is left of her in the air as she goes through him. Two long strokes of silk run from the point at her front and close behind it like one long petal, open in the middle so
that he is never covered; a hair of gold runs down it and a thin veil flies beside each. The tails catch up with the point and dry into bristles, the way a brush runs out of ink."""
from ink import *

TIME = [0, 1, 2, 3, 4, 5, 6, 7, 9, 12, 15, 18, 21, 24, 27, 30]


def stroke(s, t, points, width, late, lit, gold, flip, ends=(0., 1.)):
    """Drawn from its tail to the point. The leading edge is the outer one."""
    t -= late
    if t < 0: return
    s.place(0, 0, 0, 1, flip)
    line = bezier(points, 60)
    head, tail = lerp(.25, ends[1], out_quint((t+1.6)/5)), lerp(ends[0], ends[1], smooth(3, 31, t)**1.05*.93)
    if head-tail < .04: s.place(); return
    way = part(line, tail, head, 40); thin = 1-.80*smooth(5, 22, t)
    lacquer(s, way, width, lambda u: smooth(0, .66, u)**.9*(1-smooth(.72, 1, u)**1.2), thin, ink=.016, gold=gold, edge=GOLD if gold else None, lit=lit, inner=.35)
    dry = smooth(4, 18, t)          # slits open in the tail and run forward
    if dry > .05:
        for k in range(2):
            w = width*thin; y, reach = (.02, .34)[k], (.60, .42)[k]*dry
            s.band(part(way, 0, max(.06, reach), 14), lambda u: -y*w*(.4+.6*u)+.013*(1-u), lambda u: y*w*(.4+.6*u)+.013*(1-u), None)
    s.place()


def sheet(t):
    s = Sheet()
    for flip, late in ((-1, .6), (1, 0)):
        stroke(s, t, [(-1.55, .20), (-.90, .46), (.20, .46), (1.15, .33)], .055, late+.8, BODY, 0, flip)
        stroke(s, t, [(-1.80, -.06), (-1.15, .30), (.35, .52), (1.22, .30), (1.76, .0)], .165, late, LIT, .14, flip)
    line = bezier([(-1.35, .05), (-.4, -.05), (.6, .04), (1.60, 0)], 40)
    a, b = smooth(4, 28, t), out_quint((t+2)/5)
    if b-a > .04:
        for w, col in ((.022, INK), (.009, GOLD)): s.band(part(line, a, b, 20), lambda u: w*math.sin(u*math.pi)**.5, lambda u: w*math.sin(u*math.pi)**.5, col)
    return s


def build(): return {'T_AkariSmear01': book([sheet(t) for t in TIME], 2, 8, 512, 128, 128)}
