"""Kagetsu, the full moon falls apart: what is still alight in its paint blows off along the cut and climbs. It lies over the moon the game draws itself."""
from vfxkit.primitives import debris, effect, motes, slice_line


def recipe():
    hot, red, wine = (255, 224, 173, 255), (237, 38, 61, 255), (52, 4, 17, 255)
    return effect('Kage_Kagetsu_Moonfall', 'The Moon Falls Apart', 'hit', 'fire', .95, [
        slice_line('Cut', hot, 3.4, width=.03, life=9, delay=2),
        debris('Ink off the cut', 9, [[.5, 1.9], [-.22, .34], [-.03, .03]], color=wine, size=(.03, .07), life=(20, 34), delay=4, gravity=.007) | dict(emissive=1, fade_out=4),
        motes('Embers along the cut', 16, red, distance=(.5, 1.5), life=(24, 44), size=(.03, .06), delay=6, rise=.0011),
        motes('Hot embers', 8, hot, distance=(.4, 1.2), life=(18, 34), size=(.02, .04), delay=6, rise=.0014),
    ], attach='impact', peak=.05, delivery=dict(kind='melee'),
       design='One thin line of light along the cut, then ink thrown off it to the right and a swarm of small red embers that drift up and go out one after the other.')
