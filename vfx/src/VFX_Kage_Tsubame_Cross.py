"""Tsubame, two heavy cuts meeting in the foe: fine strands of light along both, struck twice, over the bolts the game draws itself."""
from vfxkit.primitives import debris, effect, radial_sparks, sprite


def recipe():
    core, body = (230, 249, 255, 255), (56, 200, 255, 255)

    def strand(name, color, angle, length, width, delay, life, mirror=1):
        """Stands where it was struck and thins to nothing. It never travels and never fades to grey."""
        return sprite(name, 'T_ArcStrand01', color, delay=delay, life=life, rotation=[0, 0, angle], billboard='Fixed',
                      scale_start=[width*mirror, length, 1], scale_end=[width*mirror*.35, length*1.03, 1],
                      cutoff=.2, fade_in=0, fade_out=1, emissive=1.5)

    return effect('Kage_Tsubame_Cross', 'Swallow Cross', 'hit', 'lightning', .25, [
        strand('Falling strand', core, -62, 2.3, 1.05, 0, 4),
        strand('Rising strand', core, 58, 2.1, .95, 1, 4),
        strand('Falling again', body, -55, 2.5, 1.0, 4, 5, -1),
        strand('Rising again', body, 66, 2.3, .9, 5, 5, -1),
        radial_sparks('Needles', 9, core, color_end=body, distance=(.6, 1.35), life=(5, 10), width=.05, length=(.2, .42), delay=1),
        debris('Splinters', 7, [[.1, 1.1], [-.6, .7], [-.05, .05]], color=body, size=(.04, .09), life=(7, 11), delay=2, gravity=.006, fade_out=2),
    ], attach='impact', peak=.03, delivery=dict(kind='melee'),
       design='Two fine crooked strands cross in the foe, jump to a second path three frames later and leave needles.')
