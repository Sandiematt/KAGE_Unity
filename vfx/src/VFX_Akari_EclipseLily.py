"""Requiem. Opposite petals open together around a gold eclipse."""
import math

from vfxkit.primitives import effect, flash, glow, radial_sparks, sprite
from _akari import lacquer


def recipe():
    hot = (255, 237, 199, 255)
    petals = []
    for i in range(6):
        angle = i * 60 + 12
        x, y = math.cos(math.radians(angle)), math.sin(math.radians(angle))
        petals.append(lacquer('Petal ' + str(i + 1), (255, 24 + 17 * (i % 3), 124, 250),
                                .57, .42, sweep=(-148, 48), tilt=(12, 21, angle),
                                life=17, delay=2 + 2 * (i % 3), texture='T_Trail02',
                                travel=dict(start=[0, 0, 0], end=[x * .56, y * .56, 0], easing='EaseOutCubic'),
                                spin=[0, 0, 3], flow=-.04))
    return effect('Akari_EclipseLily', 'Eclipse Lily', 'boss', 'dark', .55, [
        flash('Seed', hot, .74, life=4, angle=70),
        *petals,
        glow('Blush', (255, 47, 47, 155), 3.2, life=19, delay=3),
        sprite('Eclipse', 'T_SoftCircle', (45, 2, 26, 255), blend='Blend', delay=2, life=17,
               size=1.05, size_curve=[[0, .18], [24, 1], [70, .88], [100, 0]], fade_out=5),
        lacquer('Corona', (255, 186, 50, 255), .38, .13, sweep=(-155, 285), tilt=(0, 12, 29),
                  texture='T_Trail02', spin=[0, 0, -6], life=18, delay=3),
        flash('First light', hot, 1.95, life=4, delay=3, angle=12),
        radial_sparks('Pollen', 21, hot, color_end=(255, 146, 84, 240), delay=7,
                      distance=(.58, 1.37), life=(14, 26), width=.082, length=(.18, .42), gravity=.0015),
        lacquer('Gold echo', (255, 141, 38, 250), 1.05, .065, sweep=(0, 335),
                life=15, delay=6, tilt=(14, 6, 123), spin=[0, 0, 7]),
    ], attach='body', delivery=dict(kind='targeted'), peak=.08,
       design='Six crimson hooks flower around a black sun, leaving a gold rim and falling pollen.')
