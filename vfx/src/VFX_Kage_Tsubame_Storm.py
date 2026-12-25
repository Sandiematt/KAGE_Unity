"""Tsubame, the storm at its top: short strands jump out of the deck on both sides of him, one after another, never two alike."""
from vfxkit.primitives import effect, radial_sparks, sprite


def recipe():
    core, body = (230, 249, 255, 255), (56, 200, 255, 255)

    def leap(name, x, height, lean, delay, life=4, mirror=1, color=core):
        return sprite(name, 'T_ArcStrand01', color, delay=delay, life=life, position=[x, height*.5, 0], rotation=[0, 0, lean], billboard='Fixed',
                      scale_start=[height*.5*mirror, height, 1], scale_end=[height*.18*mirror, height*1.04, 1],
                      cutoff=.2, fade_in=0, fade_out=1, emissive=1.5)

    return effect('Kage_Tsubame_Storm', 'Storm Full', 'status', 'lightning', .25, [
        leap('Ahead', .62, 1.15, -14, 0),
        leap('Behind', -.74, .95, 17, 2, mirror=-1),
        leap('Far ahead', 1.12, .7, -26, 4, color=body),
        leap('Far behind', -1.2, .82, 24, 6, mirror=-1, color=body),
        leap('Last', .3, .6, 9, 9, life=4, mirror=-1),
        radial_sparks('Off the deck', 12, core, color_end=body, distance=(.4, 1.1), life=(5, 10), width=.045, length=(.16, .34), delay=1, hemisphere=True, radius=(0, .9)),
    ], attach='ground', peak=.03, delivery=dict(kind='self'),
       design='Five short crooked strands leap out of the deck on both sides of him within nine frames, and are gone.')
