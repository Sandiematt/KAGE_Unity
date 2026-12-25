"""The Yari's Sun Wheel closes: the light the rim throws. The wheel itself, its rope and its spokes, is the game's own; this lies over it. One unit is one metre, the hub is the origin, the rim 1.25."""
from vfxkit.primitives import effect, glow, motes, radial_sparks, shock_ring


def recipe():
    hot, body, ember = (255, 247, 202, 255), (255, 172, 25, 255), (196, 82, 12, 255)
    return effect('Kage_Nichirin_Corona', 'Sun Wheel Corona', 'hit', 'holy', .7, [
        glow('Halo of the rim', (255, 172, 25, 70), 4.1, life=12, size_curve=[[0, .8], [25, 1.02], [100, 1.08]], fade_out=9),
        shock_ring('Rim lets go', (255, 206, 96, 150), 1.95, life=13, delay=1, thickness=.10),
        radial_sparks('Thrown gold', 24, hot, color_end=body, distance=(1.55, 2.5), life=(12, 20), width=.035, length=(.16, .34), delay=1, radius=(1.15, 1.3)),
        motes('Beads that hang', 14, body, color_end=ember, size=(.035, .07), life=(22, 36), distance=(1.3, 1.9), delay=6, rise=.0006, turbulence=.001, radius=(1.0, 1.35)),
    ], attach='impact', peak=.03, delivery=dict(kind='melee'),
       design='A soft gold halo flares once round the closed wheel, a thin ring leaves its rim, and fine gold flies straight outward from it and hangs.')
