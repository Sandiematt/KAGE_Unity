"""The open fan of phase I snaps down. The game draws the same crescent itself, along the way the drawn rim really went, and switches this one off with input 0: over it lie the point and the petals."""
from vfxkit.primitives import effect
from _akari_rose import behind, pages, snap, struck, thrown


# Her hand is as far before the one she strikes: the point of the crescent reaches him (Vfx.AkariHostess.cs, SnapCut).
BACK = -.62


def recipe():
    return effect('Akari_SnapCrescent', 'Snap Crescent', 'slash', 'wind', .72, [
        *behind(pages('Silk', 'T_AkariSnap01', (4, 4), (2.0, 2.0), [(0, 8, 1), (8, 8, 2)], delay=1, at=(BACK, 0, 0))),
        struck((BACK+.62, -.24), [*thrown('Snapped off', [(.58, .10), (.34, .42), (.46, -.26), (.04, -.36), (-.22, .20)], delay=5, size=(.16, .22), life=(25, 32), gravity=.0013), snap('Point', 1.05, delay=4, angle=24)]),
    ], attach='body', peak=5/60, delivery=dict(kind='melee'), inputs=[1.],
       design='One slim sakura crescent with plum behind it snaps down round the hand, a gold thread follows outside it, and five petals fly off its point.')
