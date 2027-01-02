"""The gadgets of the checkpoints' arenas: the bomb's clock and burst, and the flamethrowers. Keys are arena_*. See README.md for the layers.

The tick is small, dry and high, so that it is heard through a fight without covering it; the game plays it faster and higher as the time runs out (ArenaThings.Gadgets.cs). Fire is air that is torn, with a low body."""
import numpy as np
if __package__:
    from .rage_arts import bell, noise, shape, weight
else:
    from rage_arts import bell, noise, shape, weight


def roar(lo, hi, rise, fall, flutter=17.):
    """A stream of fire: broad noise whose loudness flutters unevenly, as flames do."""
    def generate(t, rng):
        x = noise(t, rng, lo, hi)
        slow = noise(t, rng, 2, flutter)
        slow = slow/(np.abs(slow).max()+1e-9)
        return x*(.72+.28*slow)*np.clip(t/rise, 0, 1)**1.5*np.clip((t[-1]-t)/fall, 0, 1)**1.4
    return generate


def clock(t, rng):
    """One beat of a small brass clockwork: two clicks close together and a hair of ring."""
    y = np.zeros_like(t)
    for at, hz, much in ((0., 3350, 1.), (.021, 2480, .55)):
        u = np.maximum(0, t-at)
        y += much*np.sin(2*np.pi*hz*u)*np.exp(-u*190)*(t >= at)
    return (y+.22*np.sin(2*np.pi*5210*t)*np.exp(-t*70))*shape(t, .0006, .01)


def register(cue, layer):
    def arena(key, db, *layers, n=1):
        cue("Core", "arena_"+key, n, db, *layers)

    def synth(source, length, db=0, delay=0):
        return layer(source, db, delay=delay, length=length)

    arena("bomb_tick", -8, synth(clock, 90), layer("lock", -9, 1.7, 0, 1800, 12000, 60))
    arena("bomb_arm", -5, layer("lock", 0, 1.1, 0, 600, 12000, 130), synth(clock, 90, -2, 70), layer("spark", -7, 1.2, 60, 1200, 13000, 330))
    arena("bomb_blast", -.8, layer("snap", -2, .58, 0, 160, 8200, 220), synth(weight(39, 5), 900, 0), synth(roar(110, 3600, .012, .9), 1150, -5), layer("stone", -5, .7, 20, 60, 900, 620), layer("shards", -13, .8, 90, 1200, 14000, 800))
    arena("flame_spark", -9, layer("spark", 0, .9, 0, 900, 12000, 380), synth(roar(500, 5200, .25, .12, 30), 620, -6))
    arena("flame_jet", -4, synth(roar(90, 2600, .05, .55), 1900, 0), synth(roar(1800, 9000, .03, .8, 26), 1700, -9), synth(weight(52, 9), 420, -5), synth(bell(140, (1, 1.5), 9), 300, -14))
