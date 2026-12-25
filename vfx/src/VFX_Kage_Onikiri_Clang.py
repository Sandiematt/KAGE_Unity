"""Onikiri, a parry: what the two irons knock off each other falls straight down in a curtain. It lies over the star the game draws itself."""
from vfxkit.primitives import debris, effect, radial_sparks


def recipe():
    hot, body, crust = (255, 210, 160, 255), (255, 88, 30, 255), (64, 18, 12, 255)
    return effect('Kage_Onikiri_Clang', 'Iron Curtain', 'hit', 'physical', .6, [
        radial_sparks('Off the edge', 6, hot, color_end=body, distance=(.35, .7), life=(4, 7), width=.05, length=(.14, .28)),
        debris('First chips', 9, [[-.3, .3], [-1.15, -.55], [-.05, .05]], color=hot, color_end=[163, 22, 10, 255], size=(.035, .08), life=(12, 20), delay=1, gravity=.009),
        debris('Late chips', 7, [[-.42, .42], [-1.05, -.4], [-.05, .05]], color=body, color_end=[72, 12, 8, 255], size=(.04, .1), life=(16, 28), delay=4, gravity=.009),
        debris('Crust', 5, [[-.24, .24], [-1.1, -.5], [-.05, .05]], color=crust, size=(.05, .11), life=(18, 30), delay=3, gravity=.009),
    ], attach='impact', peak=.03, delivery=dict(kind='melee'),
       design='A few needles off the edge, then chips of both irons drop straight down, hot first and crusted last. Nothing flies back at the foe.')
