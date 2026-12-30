"""The Hostess stands up through her fan and leaves a moon. It hangs behind the two of them, so the game draws it there itself and switches this one off with input 0: the petals that come off it, and the
snap at the top of the stroke, lie over them."""
from vfxkit.primitives import effect
from _akari_rose import behind, pages, petals, snap, struck, thrown


# The middle of the moon is as far before the one it strikes as she stands: its belly goes through him (Vfx.AkariHostess.cs, AkariMoon).
BACK = -.62


def recipe():
    return effect('Akari_SilkMoon', 'Silk Moon', 'slash', 'wind', 1.05, [
        *behind(pages('Moon', 'T_AkariMoon01', (5, 3), (216/120, 340/120), [(0, 5, 1), (5, 10, 3)], delay=1, at=(BACK+.306*216/120, .015*340/120, 0))),
        struck((BACK+.52, .98), [*thrown('Off the horn', [(.50, .20), (.10, .44), (-.42, .30)], delay=7, size=(.17, .23), life=(26, 34)), snap('Horn', 1.15, delay=5, angle=52)]),
        petals('Let go', 8, end=[[-.12, .40], [-.10, .26], [0, 0]], delay=13, interval=2.6, size=(.18, .25), life=(25, 31), gravity=.0014,
               spawn=dict(shape='Line', start=[BACK+.40, -.98, 0], end=[BACK+1.02, .62, 0], division=8, order='Order', rotate=False)),
    ], attach='body', peak=6/60, delivery=dict(kind='targeted'), inputs=[1.],
       design='A tall crescent of silk is drawn up from his belt to over his head, gold along its back, stands, runs dry from its foot and comes apart in petals.')
