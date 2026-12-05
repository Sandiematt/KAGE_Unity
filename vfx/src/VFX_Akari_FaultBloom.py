"""Ground fracture beneath Akari's underground spike columns."""
from vfxkit.primitives import crystal, debris, decal, effect, flash


def recipe():
    pink = (248, 54, 136, 255)
    hot = (255, 219, 233, 245)
    growth = [[0, .06], [24, 1.1], [42, .96], [72, .93], [100, .08]]
    thorns = dict(scale_start=[1, 1, 1], scale_curve=growth, fade_out=5)
    return effect('Akari_FaultBloom', 'Fault Bloom', 'element', 'dark', .55, [
        decal('Split seam', 'T_Crack01', pink, 2.5, life=32, angle=22,
              size_curve=[[0, .12], [23, 1], [100, 1.04]], fade_out=18),
        flash('Needle flash', hot, .8, life=4, delay=2, angle=18),
        crystal('Inner thorn', (142, 25, 80, 255), 1.35, .15, 20, edge=hot,
                rotation=[0, 0, -17], delay=3, **thorns),
        crystal('Broken spur', pink, .82, .14, 16, edge=hot, position=[-.2, 0, .1],
                rotation=[0, 0, 31], delay=6, **thorns),
        debris('Ejected chips', 9, [[-.88, .84], [.55, 1.4], [-.2, .2]],
               color=(200, 94, 138, 255), size=(.06, .14), life=(14, 25), delay=6),
    ], attach='ground', peak=.12, delivery=dict(kind='targeted'),
       design='Two asymmetric thorns punch through a rose seam and scatter angular chips.')
