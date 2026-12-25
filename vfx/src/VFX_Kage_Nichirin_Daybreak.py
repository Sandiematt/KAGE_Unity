"""The Yari's Daybreak: what rises in and round the pillar of light. The crack, the half wheel and the pillar's hard shape are the game's own. One unit is one metre, the origin is the crack."""
from vfxkit.primitives import column, effect, glow, motes, radial_sparks


def recipe():
    hot, body, ember = (255, 247, 202, 255), (255, 172, 25, 255), (196, 82, 12, 255)
    return effect('Kage_Nichirin_Daybreak', 'Daybreak Pillar', 'element', 'holy', 1.0, [
        glow('Light at the foot', (255, 172, 25, 110), 1.5, life=22, size_curve=[[0, .5], [15, 1], [100, .8]], fade_out=12),
        column('Shaft of dust in light', (255, 186, 60, 90), .15, 2.7, 22, delay=1, fade_out=7),
        radial_sparks('Up out of the crack', 12, hot, color_end=body, distance=(1.0, 2.6), life=(12, 22), width=.035, length=(.2, .42), delay=1, hemisphere=True, radius=(0, .12)),
        motes('Embers climb the pillar', 16, body, color_end=ember, size=(.03, .065), life=(24, 38), distance=(.12, .5), delay=4, interval=1, rise=.0016, turbulence=.0012, radius=(.05, .25)),
    ], attach='ground', peak=.05, delivery=dict(kind='targeted'),
       design='Fine gold jets up out of a crack, a thin shaft of lit dust stands for a third of a second, and embers climb round it and go out above.')
