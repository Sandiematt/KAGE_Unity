"""Demon of Petals. Three sickles on one wheel turn over forward, open in the middle."""
from vfxkit.primitives import effect, flash
from _akari_ink import CORE, drops, pages, petals, struck


def recipe():
    return effect('Akari_Hellwheel', 'Hellwheel', 'slash', 'dark', .6, [
        *pages('Sickles', 'T_AkariWheel01', (4, 4), (2.78, 2.78), [(0, 8, 1), (8, 8, 3)], delay=1),
        struck((.98, .42), [flash('Cut', CORE, .95, life=5, delay=3, angle=-24), drops('Struck gold', 8, (.35, .75), delay=4)]),
        # thrown off the rim the way it turns: over, out and down
        petals('Thrown petals', 10, out=(.35, .9), delay=4, life=(20, 28), gravity=.003, start=(.9, 1.05)),
    ], attach='body', peak=4/60, delivery=dict(kind='melee'),
       design='Three crimson sickles, a gold tooth on each, run out as their wheel turns over forward round an open middle, then unwind to three hairs of gold.')
