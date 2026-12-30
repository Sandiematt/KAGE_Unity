"""The Hostess's colours for the drawings of phase I (docs/act2-sprite-moves/akari.md, "Palette"), and the strokes her effects share. What the later phases use too is near white here, so the game
can lay their colour over it; the ink stays ink."""
from ink import *
import ink

PLUM = (58, 21, 48)
DEEP = (192, 76, 124)
SAKURA = (244, 167, 192)
BLUSH = (255, 213, 226)
OLDGOLD = (212, 175, 106)
PALE = (255, 233, 240)
JADEINK = (18, 48, 42)
JADEDEEP = (31, 122, 88)
JADE = (70, 214, 155)
JADELIT = (169, 242, 210)
ink.INK = PLUM          # the outline of everything drawn with this file


def cut(s, way, width, press, thin, dry, gold=.11, edge=.016, inks=PLUM):
    """A stroke of her brush: gold on the edge that leads, sakura, a deep rose, and plum ink for the rest. Its beginning runs dry: slits open in it. The left of the way leads."""
    old, ink.INK = ink.INK, inks
    lune(s, way, width, press, thin, ink=edge, gold=gold, edge=OLDGOLD, lit=SAKURA, body=DEEP, shade=PLUM)
    ink.INK = old
    if dry > .04:
        w = width*thin
        for y, reach, open_ in ((.40, .62*dry, .016), (.74, .44*dry, .02)):
            s.band(part(way, 0, max(.05, reach), 18), lambda u: -y*w*press(u*reach)+open_*(1-u)**.6, lambda u: y*w*press(u*reach)+open_*(1-u)**.6, None)


def hair(s, way, half, col, back=PLUM, edge=.010):
    for w, c in ((half+edge, back), (half, col)):
        if c: s.band(way, lambda u: w*math.sin(clamp(u)*math.pi)**.5, lambda u: w*math.sin(clamp(u)*math.pi)**.5, c)


def petal(s, c, size, deg, tumble=0., lit=BLUSH, body=SAKURA, shade=DEEP, back=PLUM, edge=.016):
    """A sakura petal with its notch, turned about its own length by tumble (radians). It narrows to a sliver, never to nothing."""
    wide = max(.26, abs(math.cos(tumble)))
    line = [(-.40, 0), (-.187, -.132), (.008, -.319), (.256, -.365), (.482, -.189), (.37, 0), (.482, .189), (.256, .365), (.008, .319), (-.187, .132)]
    pts = [turn((c[0]+x*size, c[1]+y*size*wide), deg, c) for x, y in line]
    s.fill(grow(pts, min(edge, size*.16)), back); s.fill(pts, body)
    s.fill(pts[:6] if math.cos(tumble) > 0 else [pts[0]]+pts[5:], shade if math.cos(tumble) > 0 else lit)
