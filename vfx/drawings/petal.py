"""Petal and drop: one torn petal of the later phases, blood crimson with a lit half and an ink edge, which everything that is shed is made of, and the drop of gold a contact throws."""
from ink import *


def build():
    s = Sheet()
    edge = chain([(-.44, -.02), (-.16, .20), (.20, .24), (.42, .13), (.33, .01), (.44, -.10), (.18, -.22), (-.18, -.17)], 8, True)
    s.fill(grow(edge, .035), INK); s.fill(edge, BODY)
    s.fill(chain([(-.44, -.02), (-.16, .20), (.20, .24), (.42, .13), (.33, .01), (.0, .03)], 8, True), LIT)
    d = Sheet()
    drop = chain([(0, .46), (.15, .10), (.17, -.14), (0, -.32), (-.17, -.14), (-.15, .10)], 8, True)
    d.fill(grow(drop, .09), INK); d.fill(drop, GOLD); d.fill(chain([(0, .30), (.06, .06), (.07, -.10), (0, -.18), (-.07, -.10), (-.06, .06)], 6, True), CORE)
    return {'T_AkariPetal01': s.paint(128, 128, 124), 'T_AkariDrop01': d.paint(64, 64, 56)}
