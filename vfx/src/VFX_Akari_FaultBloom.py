"""Demon of Petals. The middle column of her storm: a rose's thorn breaks the deck."""
from vfxkit.primitives import effect, flash, sprite
from _akari_ink import CORE, INK, drops, pages, petals, struck


def recipe():
    return effect('Akari_FaultBloom', 'Fault Bloom', 'element', 'dark', .75, [
        sprite('Split deck', 'T_Crack01', INK, blend='Blend', billboard='Fixed', rotation=[-68, 0, 12], position=[0, .03, 0], life=30, delay=0,
               size=1.9, size_curve=[[0, .2], [14, 1], [75, 1], [100, .55]], cutoff=dict(start=.12, end=.95, easing='EaseInQuartic'), fade_in=0, fade_out=0),
        *pages('Thorn', 'T_AkariThorn01', (8, 2), (1.28, 2.56), [(0, 6, 1), (6, 2, 5), (8, 8, 3)], delay=1, at=(0, 1.139, 0)),
        struck((0, .16), [
            flash('Break', CORE, .95, life=5, delay=2, angle=90),
            drops('Struck gold', 7, (.35, .8), delay=3),
            petals('Deck petals', 9, [[-.8, .8], [.45, 1.15], [0, 0]], delay=3, life=(15, 20), gravity=.0042, start=(.1, .3)),
        ]),
    ], attach='ground', peak=3/60, delivery=dict(kind='targeted'),
       design='A tall rose thorn, ink on one side and crimson on the other with a gold tip, bursts out of a split in the deck, stands, then crumbles from the tip down into falling petals.')
