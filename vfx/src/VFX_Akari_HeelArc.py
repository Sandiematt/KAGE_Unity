"""A heel goes up and over, in the first two phases. The game draws the arc along the way the drawn heel went and switches this one off with input 0: the pop of petals at its end is what it adds."""
from vfxkit.primitives import effect
from _akari_rose import behind, pages, petals, snap, struck


def recipe():
    return effect('Akari_HeelArc', 'Heel Arc', 'slash', 'wind', .55, [
        *behind(pages('Arc', 'T_AkariHeel01', (4, 4), (192/126, 256/126), [(0, 8, 1), (8, 8, 2)], delay=1, at=(-.198, -.193, 0))),
        struck((-.06, .32), [petals('Pop', 6, out=(.24, .56), delay=6, size=(.15, .22), life=(20, 27), start=(.03, .08), interval=0), snap('Point', 1.05, delay=5, angle=-12)]),
    ], attach='impact', peak=6/60, delivery=dict(kind='melee'), inputs=[1.],
       design='A delicate arc a hand wide rises from the deck, bends over and runs out to a needle, and where the heel met him six petals pop out of it.')
