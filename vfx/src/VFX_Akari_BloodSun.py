"""Requiem. The eye that opens over the court for the last cut, and the cut through it. It opens at 0 and is cut on 37: the game starts it that many ticks before the blow, whatever the rate of her moves."""
from vfxkit.primitives import effect, flash, slice_line
from _akari_ink import CORE, GOLD, INK, behind, drops, pages, petals, struck

CUT = 37
UP = 2.05       # it hangs over the fighters: this far above the middle of a body


def recipe():
    return effect('Akari_BloodSun', 'Blood Sun', 'boss', 'dark', 1.27, [
        *behind(pages('Eye', 'T_AkariBloodEye01', (2, 8), (4.65, 2.33), [(0, 6, 2), (6, 5, 5), (11, 5, 4)], delay=0, at=(0, UP, 0))),
        struck((.04, UP), [flash('Wakes', CORE, .7, life=5, delay=4, angle=90)]),
        struck((0, UP), [
            slice_line('Shadow of the cut', INK, 6.0, width=.12, angle=38, life=9, delay=CUT-2, blend='Blend', emissive=1),
            slice_line('The cut', GOLD, 5.8, width=.055, angle=38, life=13, delay=CUT-2),
            flash('Struck', CORE, 1.7, life=5, delay=CUT-1, angle=38),
            drops('Struck gold', 10, (.7, 1.5), delay=CUT, life=(14, 22), size=(.11, .16)),
            petals('Red rain', 18, [[-.9, .9], [-.3, .45], [0, 0]], delay=CUT+1, life=(24, 31), size=(.18, .30), gravity=.0060, start=(.3, 1.4)),
        ]),
    ], attach='caster', inputs=[1], peak=CUT/60, delivery=dict(kind='self'),
       design='An eye as wide as a room opens, a chrysanthemum sun inside it, draws its slit tight, and is cut through on one diagonal: its halves slide apart and rain petals.')
