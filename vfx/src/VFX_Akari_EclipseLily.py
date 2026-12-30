"""Requiem. A red spider lily opens in the air round a small black sun."""
from vfxkit.primitives import effect, flash
from _akari_ink import CORE, drops, pages, petals


def recipe():
    return effect('Akari_EclipseLily', 'Eclipse Lily', 'boss', 'dark', .76, [
        *pages('Lily', 'T_AkariLily01', (4, 4), (2.61, 2.61), [(0, 5, 1), (5, 11, 3)], delay=0, at=(0, .08, 0)),
        flash('Seed', CORE, .8, life=5, delay=4, angle=45),
        drops('Pollen', 8, (.75, 1.1), delay=4, life=(18, 27), gravity=.0004),
        petals('Falling petals', 4, [[-.35, .35], [-.25, .1], [0, 0]], delay=20, life=(17, 21), interval=1, start=(.4, .8), gravity=.0032),
    ], attach='body', delivery=dict(kind='targeted'), peak=5/60,
       design='A bud springs open into a spider lily: seven thin crimson petals curl back round a black sun rimmed with gold, whiskers with gold beads reach past them, and the petals let go one by one.')
