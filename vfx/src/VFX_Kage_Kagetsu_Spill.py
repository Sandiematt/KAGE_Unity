"""Kagetsu, a heavy cut lands: the fine red spray round the drops the game draws itself. Ink with weight, no light in it."""
from vfxkit.primitives import debris, effect


def recipe():
    red, deep = (237, 38, 61, 255), (120, 12, 32, 255)
    keep = dict(emissive=1, fade_out=4)
    return effect('Kage_Kagetsu_Spill', 'Red Spray', 'hit', 'physical', .65, [
        debris('Fine spray', 14, [[.35, 1.6], [-.26, .42], [-.03, .03]], color=red, size=(.018, .038), life=(14, 26), delay=2, gravity=.0085) | keep,
        debris('Dark spray', 8, [[.25, 1.2], [-.3, .3], [-.03, .03]], color=deep, size=(.022, .045), life=(18, 32), delay=3, gravity=.0095) | keep,
    ], attach='impact', peak=.05, delivery=dict(kind='melee'),
       design='A fan of fine red specks leaves the wound to the right along the cut, slows at once and falls. Nothing glows.')
