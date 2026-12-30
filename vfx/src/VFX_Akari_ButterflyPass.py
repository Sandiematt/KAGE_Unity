"""Requiem. She streaks down a lane and leaves a butterfly in the air: seen from above, its body along the lane, its head the way she went."""
from vfxkit.primitives import effect, flash, slice_line
from _akari_ink import CORE, GOLD, INK, behind, drops, pages, petals, struck

CELL = 256/132          # metres of one picture of the wing, whose hinge is not in its middle
BEHIND = -.55           # she is at 0 and the butterfly hangs behind her
ALONG, ACROSS = (.5-.735)*CELL, (.95-.5)*CELL


def recipe():
    def wing(name, side, size, delay):
        return pages(name, 'T_AkariWing01', (4, 4), (CELL*size, CELL*size), [(0, 8, 1), (8, 4, 2), (12, 4, 3)], delay=delay, flip=side,
                     at=(BEHIND+ALONG*size, side*ACROSS*size, 0))
    return effect('Akari_ButterflyPass', 'Butterfly Pass', 'boss', 'dark', .65, [
        *behind(wing('Far wing', 1, 1., 1)+wing('Near wing', -1, .86, 2)),
        slice_line('Lane ink', INK, 5.2, width=.075, life=13, delay=0, blend='Blend', emissive=1),
        slice_line('Lane', GOLD, 5.0, width=.032, life=16, delay=0),
        struck((0, 0), [flash('Head', CORE, .8, life=5, delay=2)]),
        struck((BEHIND-.2, 0), [
            drops('Scales of gold', 9, (.6, 1.0), delay=4, life=(16, 24), size=(.075, .11), start=(.3, .5), gravity=.0006),
            petals('Panes', 10, out=(.45, .85), delay=12, life=(18, 23), interval=.3, gravity=.0058, start=(.35, .9)),
        ]),
    ], attach='body', inputs=[1], peak=3/60, delivery=dict(kind='melee'),
       design='A crimson butterfly with gold veins snaps open along her path, beats once and hangs, then its panes drop out and the veins draw in to nothing.')
