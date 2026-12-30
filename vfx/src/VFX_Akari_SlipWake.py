"""Night Parade. What stays in the air where she went through him. Its middle is his: open, so that he is never covered."""
from vfxkit.primitives import effect, flash
from _akari_ink import CORE, drops, pages, petals, struck


def recipe():
    return effect('Akari_SlipWake', 'Slip Wake', 'slash', 'dark', .6, [
        *pages('Silk', 'T_AkariSmear01', (2, 8), (4.0, 1.0), [(0, 8, 1), (8, 8, 3)], delay=1),
        struck((1.74, 0), [flash('Point', CORE, .7, life=5, delay=2), drops('Struck gold', 6, (.3, .6), delay=3)]),
        petals('Left in the air', 9, [[.05, .4], [-.2, .2], [0, 0]], delay=4, life=(20, 27), gravity=.0022, interval=.5,
               spawn=dict(shape='Line', start=[-1.5, [-.4, .4], 0], end=[1.4, [-.4, .4], 0], division=9, order='Order', rotate=False)),
    ], attach='body', peak=3/60, delivery=dict(kind='melee'),
       design='Two silk strokes run out like the edges of one long petal and close in a point ahead of her, open in the middle, then dry into bristles from the tail.')
