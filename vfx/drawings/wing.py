"""Butterfly Pass: one wing of the butterfly she is as she streaks down a lane, seen from above, its hinge along the lane. Crimson panes between veins of gold, an ink margin with a row of lit eyes,
and a long tail. It opens, beats once and hangs. Then the panes drop out one by one and the veins draw in to where it was joined."""
from ink import *

TIME = [0, 1, 2, 3, 4, 5, 6, 7, 9, 11, 13, 15, 17, 20, 23, 26]
HIGH = [(0, .34), (1.6, .92), (3, 1.05), (4.5, .74), (6, .58), (7.5, .92), (9.5, 1.03), (12, 1.), (30, .97)]        # how far it is spread, 0 folded away from us
ROOT = (.34, 0)
FORE = chain([(.34, 0), (.42, .34), (.34, .78), (.06, 1.12), (-.22, 1.20), (-.34, 1.08), (-.30, .82), (-.26, .56), (-.10, .28), (.04, .03)], 6)
HIND = chain([(.10, 0), (-.04, .22), (-.26, .50), (-.56, .72), (-.80, .70), (-.92, .52), (-1.30, .50), (-1.06, .36), (-.90, .22), (-.56, .07), (-.20, 0)], 6)


def spread(t):
    for (a, x), (b, y) in zip(HIGH, HIGH[1:]):
        if t <= b: return lerp(x, y, smooth(a, b, t))
    return HIGH[-1][1]


def fan(root, tips, margin):
    """Panes between veins that run from the root: each vein bends a little, each pane ends in a shallow arch short of the margin."""
    veins = [bezier([root, (lerp(root[0], x, .5)+.04, lerp(root[1], y, .5)+.02), (lerp(root[0], x, margin), lerp(root[1], y, margin))], 10) for x, y in tips]
    return veins, [(a, b) for a, b in zip(veins, veins[1:])]


F_TIPS = [(.38, .70), (.10, 1.08), (-.20, 1.17), (-.31, .92), (-.25, .56), (-.06, .22)]
H_TIPS = [(-.24, .48), (-.54, .70), (-.80, .68), (-.94, .44), (-.84, .20), (-.46, .05)]


def sheet(t):
    s = Sheet(); k = spread(t); fall = smooth(13, 28, t); drawn = 1-smooth(17, 28.5, t)          # panes fall, then the veins draw in from their tips
    s.place(0, 0, 0, 1)
    sway = .012*math.sin(t*.9)*smooth(8, 11, t)          # it hangs, and breathes
    P = lambda p: (p[0]-sway*p[1], p[1]*(k+sway))
    for shape, root, tips, late in ((HIND, (.06, .02), H_TIPS, 0), (FORE, (.30, .03), F_TIPS, 1.2)):
        veins, panes = fan(root, tips, .86)
        if fall < .25: s.fill([P(p) for p in grow(shape, .034)], INK); s.fill([P(p) for p in grow(shape, .016)], LIT); s.fill([P(p) for p in shape], INK)
        elif fall < .985:
            # the margin is left as a line that thins
            w = .045*(1-fall); ring = [P(p) for p in part(shape, .5-.5*drawn**.6, .5+.5*drawn**.6, 40)] if drawn < 1 else [P(p) for p in shape]
            s.band(ring, lambda u: w, lambda u: w, INK); s.band(ring, lambda u: w*.4, lambda u: w*.4, BODY)
        for i, (a, b) in enumerate(panes):
            left = 1-smooth(11.5+late+1.3*(len(panes)-i), 14.5+late+1.3*(len(panes)-i), t)
            if left <= .03: continue
            tip = (lerp(a[-1][0], b[-1][0], .5)*1.03-.03*root[0], lerp(a[-1][1], b[-1][1], .5)*1.05)
            pane = a[1:]+bezier([a[-1], tip, b[-1]], 6)[1:-1]+b[:0:-1]
            c = (sum(p[0] for p in pane)/len(pane), sum(p[1] for p in pane)/len(pane))
            drop = (1-left)*.16
            pane = [(lerp(c[0], p[0], .955*left+.0), lerp(c[1], p[1], .955*left)) for p in pane]
            s.fill([(x-drop, y*k-drop*.6) for x, y in pane], BODY if i % 2 else (168, 18, 44))
            half = [(lerp(root[0], p[0], .62), lerp(root[1], p[1], .62)) for p in pane]
            if left > .9: s.fill([P(p) for p in half], SHADE)
        for i, v in enumerate(veins):
            w = .013*(.35+.65*(1-fall))
            if drawn > .04 and fall > .2: s.band([P(p) for p in part(v, 0, drawn, 10)], lambda u: w*(1.25-.7*u)+.009, lambda u: w*(1.25-.7*u)+.009, INK)
            if drawn > .04: s.band([P(p) for p in part(v, 0, drawn, 10)], lambda u: w*(1.25-.7*u), lambda u: w*(1.25-.7*u), GOLD if i % 2 == 0 or fall > .2 else LIT)
        if fall < .3:
            for i in range(len(tips)-1):
                x, y = lerp(tips[i][0], tips[i+1][0], .5), lerp(tips[i][1], tips[i+1][1], .5)
                c = P((lerp(root[0], x, .985), lerp(root[1], y, .985)))
                s.fill([polar(.022*(1-fall), a*45, c) for a in range(8)], GOLD if i % 2 else LIT)
    return s


def build(): return {'T_AkariWing01': book([sheet(t) for t in TIME], 4, 4, 256, 256, 132, (.735, .95))}
