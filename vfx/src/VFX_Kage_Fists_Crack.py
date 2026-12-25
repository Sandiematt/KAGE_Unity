"""Bare hands, a heavy blow landed: dry needles and bone grit driven through the foe along the blow. It lies over the plates and cracks the game draws itself."""
from vfxkit.primitives import debris, effect, hard_edge, radial_sparks, smoke, spray

BONE, GREY, INK = (244, 239, 228, 255), (168, 159, 146, 255), (23, 18, 15, 255)


def recipe():
    needles = radial_sparks('Dry needles', 9, BONE, color_end=GREY, life=(5, 9), width=.045, length=(.3, .62)) | spray([[.7, 1.75], [-.42, .55], [-.05, .05]], radius=.07)
    breath = smoke('Dust breath', GREY, count=4, size=(.2, .34), grow=1.35, life=(13, 20), delay=2, rise=0) | spray([[.35, .95], [-.2, .3], [-.05, .05]], radius=.1)
    return effect('Kage_Fists_Crack', 'Bone Grit', 'hit', 'physical', .6, [
        hard_edge(breath, .3, INK, .07, erode=(.18, .95)),
        needles,
        debris('Bone grit', 12, [[.45, 1.45], [-.3, .75], [-.05, .05]], color=BONE, size=(.035, .085), life=(16, 27), delay=1, gravity=.0062, fade_out=4),
        debris('Dark grit', 6, [[.2, .9], [-.1, .8], [-.05, .05]], color=INK, size=(.05, .1), life=(18, 30), delay=2, gravity=.0072, fade_out=4),
    ], attach='impact', peak=.02, delivery=dict(kind='melee'),
       design='Bone needles shoot along the blow and are gone, a hard-edged breath of dust is torn up behind them, grit slows and drops. No flash, no colour.')
