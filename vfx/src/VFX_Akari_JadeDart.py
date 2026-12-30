"""A poisoned petal, or the needle of a seal, goes in. Jade alone: nothing else of hers is this colour, and it means poison."""
from vfxkit.primitives import effect
from _akari_rose import pages, snap, thrown


def recipe():
    return effect('Akari_JadeDart', 'Jade Dart', 'hit', 'poison', .68, [
        *pages('Splash', 'T_AkariJade01', (6, 3), (192/132, 192/132), [(0, 9, 1), (9, 9, 3)], at=(-.18*192/132, -.14*192/132, 0)),
        *thrown('The dart', [(-.30, .46), (.20, .30)], delay=2, size=(.15, .19), life=(29, 34), start=.5),
        snap('Point', .8, delay=0, life=4, angle=10, color=(230, 255, 244, 255)),
    ], attach='impact', peak=2/60, delivery=dict(kind='targeted'),
       design='Jade splashes back out along the way the petal came, five drops with long tails, and a small jade flower opens on the wound and folds shut.')
