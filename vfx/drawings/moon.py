"""Silk Moon: the open fan is drawn up from her ankle to over her head and leaves a moon, a tall crescent of silk on the far side of him. Gold runs along its back and a pale thread stands off it. It is
drawn on in five frames from below, holds, and is let go from below: the foot runs dry into bristles, the horn over her head is the last of it, and petals come off where it thins."""
from rose import *

TIME = [0, 1, 2, 3, 4, 6, 8, 11, 14, 17, 20, 23, 26, 29, 32]


def sheet(t):
    s = Sheet()
    way = arc(1.12, -72, 104, 90); thread = arc(1.27, -56, 94, 80, (-.01, .02))
    a, b = smooth(12, 33, t), out_cubic((t-.4)/5.5)
    if b-a > .04:
        line = part(thread, a, b, 50)
        for w, c in ((.030, PLUM), (.017, BLUSH), (.006, OLDGOLD)): s.band(line, lambda u: w*abs(math.cos(u*4.2-.10*t))**.7*math.sin(u*math.pi)**.4+(.004 if c == PLUM else 0), lambda u: w*abs(math.cos(u*4.2-.10*t))**.7*math.sin(u*math.pi)**.4+(.004 if c == PLUM else 0), c)
    head, tail = lerp(.12, 1, out_cubic((t+1)/5.5)), .98*smooth(9, 32, t)**1.1
    if head-tail > .04:
        press = lambda u: smooth(0, .52, u)**.9*(1-smooth(.56, 1, u)**1.35)
        cut(s, part(way, tail, head, 70)[::-1], .36, lambda u: press(1-u), 1-.55*smooth(8, 30, t), 0, gold=.075)
        dry = smooth(4, 20, t)
        if dry > .05:
            w = .36*(1-.55*smooth(8, 30, t))
            for y, reach, open_ in ((.46, .60*dry, .024), (.76, .46*dry, .028)):
                line = part(way, tail, lerp(tail, head, reach), 24)
                s.band(line, lambda u: y*w*press(u*reach)+open_*(1-u)**.6, lambda u: -y*w*press(u*reach)+open_*(1-u)**.6, None)
    for i, (at, born) in enumerate(((.20, 11), (.38, 15), (.56, 19), (.74, 22))):
        k = (t-born)/16
        if not 0 <= k < 1: continue
        p, n = way[int(at*90)], polar(1, lerp(-72, 104, at))
        petal(s, (p[0]+n[0]*(.02+.16*out_cubic(k)), p[1]+n[1]*(.02+.16*out_cubic(k))-.30*k*k), .20*min(1, .3+4*k)*(1-k**3), 30+80*i+120*k, 3*k+i)
    return s


def build(): return {'T_AkariMoon01': book([sheet(t) for t in TIME], 5, 3, 216, 340, 120, (.194, .515))}
