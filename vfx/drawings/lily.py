"""Eclipse Lily: a red spider lily opens in the air. Seven narrow petals stand together as a bud, fall open and curl back past themselves, whiskers with gold beads spring out between them, and a
small black sun with a rim of gold is left in the middle. Then the petals let go one after the other."""
from ink import *

TIME = [0, 1, 2, 3, 4, 6, 9, 12, 15, 18, 21, 24, 27, 30, 33, 36]
PETALS = [(163, 1.06, 1), (17, 1.06, -1), (126, 1.0, 1), (54, 1.0, -1), (205, .86, 1), (-25, .86, -1), (86, .96, -1)]      # where it lies when open, how long, which way it curls


def petal(s, t, k):
    way, size, curl = PETALS[k]
    o = out_back((t-.5*k)/10, 1.3); gone = smooth(18+1.9*k, 29+1.3*k, t)
    if gone >= .98: return
    deg = lerp(90+(way-90)*.10, way, o)+5*math.sin(t*.42+k*1.7)*smooth(6, 10, t)       # open, it breathes
    reach = size*(.35+.65*out_cubic((t+3)/8))
    # Straight in the bud. Open, it runs out, turns over and comes back.
    tip = lerp(0, 1, o)
    line = bezier([(.06, 0), (.40*reach, .02), (lerp(.75, .98, tip)*reach, lerp(0, .10, tip)*curl), (lerp(.95, 1.10, tip)*reach, lerp(0, .60, tip)*curl), (lerp(1.0, .50, tip)*reach, lerp(0, .52, tip)*curl)], 40)
    s.place(math.cos(math.radians(way))*.35*gone, -.72*gone*gone, deg+34*curl*gone, 1-.45*gone)
    way_ = part(line, .0, 1, 26)
    if curl > 0: s.at = (*s.at[:4], -1); way_ = [(x, -y) for x, y in way_]       # both sides of the flower curl down and out: the left one is the right one's mirror
    lacquer(s, way_, .125*size, swell(.40, .46, .22), 1-.55*gone, ink=.018, gold=.12, inner=.42)
    s.place()


def whisker(s, t, k):
    way = (146, 34, 108, 182, -2, 72)[k]
    out = out_cubic((t-3-.4*k)/8); gone = smooth(23+k, 33+k, t)
    if out <= .05 or gone >= 1: return
    bend = 1 if way > 90 else -1
    line = [turn(p, way) for p in bezier([(.1, 0), (.62, -.10*bend), (1.02, .10*bend), (1.13, .40*bend)], 24)]
    line = [turn(p, 4*math.sin(t*.5+k*2.1)*smooth(8, 12, t)*math.hypot(*p)) for p in part(line, gone*.9, out, 18)]
    s.band(line, lambda u: .019, lambda u: .019, INK); s.band(line, lambda u: .009, lambda u: .009, LIT)
    if gone < .75:
        p = line[-1]; r = .038*out*(1-gone)
        s.fill([polar(r+.016, a*30, p) for a in range(12)], INK); s.fill([polar(r, a*30, p) for a in range(12)], GOLD)


def sheet(t):
    s = Sheet()
    for k in range(6): whisker(s, t, k)
    for k in (6, 4, 5, 2, 3, 0, 1): petal(s, t, k)
    r = .125*out_back((t-2)/6, 2)*(1-smooth(28, 36, t))
    if r > .01:
        for grow_, col in ((.05, INK), (.028, GOLD), (0, INK)): s.fill([polar(r+grow_*min(1, r/.1), a*15) for a in range(24)], col)
    return s


def build(): return {'T_AkariLily01': book([sheet(t) for t in TIME], 4, 4, 256, 256, 98, (.5, .53))}
