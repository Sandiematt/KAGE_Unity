"""A short crosswind at the release of Akari's petal attacks."""
from vfxkit.primitives import debris, effect, flash, sprite, wisps


def recipe():
    return effect('Akari_FanGust', 'Fan Gust', 'slash', 'wind', .55, [
        flash('Fan pivot', (255, 226, 241, 255), .55, life=4, delay=1),
        wisps('Leading brush', (246, 68, 149, 235), .95, count=1, size=1, width=.19,
              sweep=(-120, 92), tilt=(8, -12, -27), life=18, delay=2, texture='T_Trail02'),
        wisps('Crosswind', (255, 176, 208, 205), .69, count=1, size=1, width=.12,
              sweep=(70, 212), tilt=(-24, 14, 8), life=19, delay=4, texture='T_Trail02'),
        debris('Loose flakes', 8, [[.45, 1.3], [-.44, .94], [-.2, .2]],
               color=(224, 108, 154, 255), size=(.04, .12), life=(15, 26), delay=5, gravity=.0016),
        sprite('Unfurling edge', 'T_Slash02', (255, 119, 182, 245), blend='Blend',
               life=16, delay=2, size=1.85, rotation=[0, 0, -70], spin=[0, 0, 2.4],
               travel=dict(start=[0, 0, 0], end=[.36, .2, 0], easing='EaseOutCubic'),
               color_end=[211, 43, 119, 20], fade_out=6),
    ], attach='body', peak=.12, delivery=dict(kind='self'),
       design='A fan glint unwinds into two open, crossing strokes that peel into tumbling flakes.')
