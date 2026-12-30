"""The shift into Hannya. The eyes of the mask open and one wave goes out."""
from vfxkit.primitives import effect, flash
from _akari_ink import CORE, drops, pages, petals, struck

OPENS = 3
MASK = 1.30     # it hangs over her head: this far above the middle of a body


def recipe():
    return effect('Akari_HannyaFlare', 'Hannya Flare', 'boss', 'dark', .72, [
        # one ring, thrown wide and slowing; each picture of it is thinner than the one before
        *pages('Wave', 'T_AkariWave01', (2, 2), (1, 1), [(0, 4, 5)], delay=OPENS, at=(0, MASK, 0), scale_start=[.5, .5, 1], scale_end=[5.2, 5.2, 1], easing='EaseOutQuadratic', spin=[0, 0, .6]),
        *pages('Eyes', 'T_AkariGaze01', (4, 4), (1.35, .675), [(0, 4, 1), (4, 6, 3), (10, 6, 2)], delay=1, at=(0, MASK, 0)),
        struck((0, MASK), [
            flash('Left eye', CORE, .75, life=5, delay=OPENS, angle=-19, position=[-.29, .02, 0]),
            flash('Right eye', CORE, .75, life=5, delay=OPENS, angle=19, position=[.29, .02, 0]),
            drops('Struck gold', 10, (.9, 1.6), delay=OPENS+1, life=(16, 24), size=(.10, .15), start=(.35, .5)),
            petals('Blown petals', 16, out=(.7, 1.7), delay=OPENS+1, life=(26, 34), size=(.17, .28), gravity=.0024, start=(.7, 1.0)),
        ]),
    ], attach='caster', peak=OPENS/60+1/60, impact=.2, light=(.8, .15, .2), delivery=dict(kind='self'),
       design='Two slanted eyes tear open to white gold, one broken brush ring of blood crimson with thorns on its back is thrown wide and dries, and petals are blown out with it.')
