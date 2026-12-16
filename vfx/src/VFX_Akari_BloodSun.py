"""The Requiem storm opens a winged sun above Akari. All motion stays clear of the safe lane."""
from vfxkit.primitives import debris, effect, flash, glow, radial_sparks, slice_line, sparkle, sprite
from _akari import lacquer


def recipe():
    hot = (255, 239, 205, 255)
    gold = (255, 155, 55, 255)
    red = (255, 24, 97, 255)
    wings = []
    for side, name in ((-1, 'Left'), (1, 'Right')):
        for j in range(3):
            # A foreshortened sweep on each side of the eye, with the longest quills first.
            radius = 1.46 - j * .18
            flight = dict(start=[side * .17, 0, 0], end=[side * (radius + .42), .22 - j * .32, 0],
                          easing='EaseOutQuartic')
            tilt = (64, 180 if side < 0 else 0, side * (18 - j * 13))
            sweep = (-112, 94)
            launch = 16 + j * 3
            wings.extend([
                lacquer(name + ' plume ' + str(j + 1), red, radius, .63, sweep=sweep,
                        tilt=tilt, travel=flight, life=46, delay=launch,
                        size=1, size_curve=[[0, .13], [30, 1.04], [78, 1], [100, .68]]),
                lacquer(name + ' wire ' + str(j + 1), gold, radius + .09, .115,
                        sweep=sweep, tilt=tilt, travel=flight, life=40, delay=launch + 2),
            ])

    return effect('Akari_BloodSun', 'Blood Sun', 'boss', 'dark', 1.4, [
        radial_sparks('Gather', 24, gold, color_end=hot, radius=(1.05, 1.35),
                      distance=(-1.23, -1.08), life=(14, 18), width=.068, length=(.18, .45)),
        glow('Night sky', (255, 16, 82, 185), 3.5, life=67, delay=6,
             size_curve=[[0, .2], [19, 1.1], [64, .95], [100, .25]]),
        *wings,
        sprite('Moon', 'T_SoftCircle', (48, 2, 31, 255), blend='Blend', life=72, delay=3,
               size=1.65, size_curve=[[0, .05], [18, .48], [25, 1], [76, 1], [100, 0]], fade_out=8),
        lacquer('Corona', red, .77, .24, sweep=(-158, 289), tilt=(9, 0, 20),
                spin=[0, 0, 4], life=55, delay=16),
        lacquer('Iris', gold, .55, .135, sweep=(-165, 294), tilt=(0, 14, 0),
                spin=[0, 0, -6], life=51, delay=18),
        sprite('Slit', 'T_Spark01', hot, scale_start=[.64, 1.6, 1], scale_end=[.28, .9, 1],
               life=48, delay=18, fade_out=8, emissive=3),
        glow('Gaze', gold, .72, life=45, delay=18,
             size_curve=[[0, .05], [12, 1.28], [42, .8], [73, 1], [100, 0]]),
        slice_line('Horizon', (255, 103, 60, 235), 6.4, width=.06, life=12, delay=18),
        flash('Daybreak', hot, 2.45, life=5, delay=18, angle=18),
        radial_sparks('Pollen', 26, hot, color_end=gold, distance=(.72, 1.65), delay=19,
                      life=(25, 46), width=.063, length=(.18, .56), gravity=.0007),
        debris('Red rain', 24, [[-2.85, 2.85], [-.34, .84], [-.3, .3]], color=(244, 84, 132, 255),
               size=(.078, .18), life=(26, 40), delay=43, gravity=.0016),
        sparkle('Afterglow', gold, .26, count=9, life=14, delay=54, interval=2, spread=1.25),
        sprite('First light', 'T_Spark01', gold, scale_start=[.26, .82, 1], scale_end=[.5, 1.32, 1],
               life=20, fade_in=0, fade_out=2, emissive=2),
    ], attach='caster', peak=.3, delivery=dict(kind='self'),
       design='An eclipsed sun opens its golden eye between two crimson fans and moults into falling sparks.')
