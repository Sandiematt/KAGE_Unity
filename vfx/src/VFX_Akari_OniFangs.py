"""Demon of Petals. Her two fans close on him like a pair of jaws."""
from vfxkit.primitives import effect, flash, slice_line
from _akari_ink import CORE, GOLD, drops, pages, petals, struck


def recipe():
    return effect('Akari_OniFangs', 'Oni Fangs', 'slash', 'dark', .6, [
        *pages('Jaws', 'T_AkariFangs01', (4, 4), (2.61, 2.61), [(0, 8, 1), (8, 8, 3)], delay=1),
        struck((.79, -.02), [
            slice_line('Meeting line', GOLD, 1.3, width=.03, angle=82, life=7, delay=3),
            flash('Bite', CORE, .95, life=5, delay=3, angle=12),
            drops('Struck gold', 7, (.35, .75), delay=4),
        ]),
        petals('Shed petals', 8, out=(.25, .7), delay=5, life=(20, 28), start=(.7, .95)),
    ], attach='body', delivery=dict(kind='targeted'), peak=4/60,
       design='Two long lacquered hooks with gold fangs snap shut from above and below, cross at their tips on a spark of gold, then thin away while their thorns drop as petals.')
