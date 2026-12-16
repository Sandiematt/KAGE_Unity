"""Demon of Petals. Ink jaws bite through a hot X."""
from vfxkit.primitives import debris, effect, flash, glow, radial_sparks, slice_line, sprite
from _akari import lacquer


def recipe():
    hot = (255, 215, 240, 255)

    def hook(name, side):
        return sprite(name, 'T_Slash02', (191, 10, 74, 255), blend='Blend', size=2.28,
                      rotation=[0, 0, -108 + (180 if side < 0 else 0)], spin=[0, 0, side * 5],
                      travel=dict(start=[.46 * side, 0, 0], end=[-.52 * side, 0, 0], easing='EaseOutCubic'),
                      life=15, delay=2, fade_out=5, color_end=[54, 2, 32, 0])

    def fang(name, side):
        return lacquer(name, (255, 26, 99, 255), .96, .19, life=13, delay=3,
                       sweep=(-157, 8), tilt=(0, 38, 180 if side < 0 else 0),
                       travel=dict(start=[.31 * side, 0, 0], end=[-.57 * side, 0, 0], easing='EaseOutCubic'))

    return effect('Akari_OniFangs', 'Oni Fangs', 'slash', 'dark', .49, [
        flash('Left eye', hot, .6, life=4, angle=-28, position=[-.44, .28, 0]),
        flash('Right eye', hot, .6, life=4, angle=28, position=[.44, .28, 0]),
        hook('Left hook', -1), hook('Right hook', 1),
        slice_line('Slash', (253, 18, 127, 245), 2.9, angle=-59, life=9, delay=2),
        slice_line('Backslash', (255, 83, 163, 255), 2.8, angle=59, life=10, delay=4),
        flash('Bite', hot, 1.45, life=4, delay=3),
        debris('Splinters', 16, [[-.92, .92], [-.54, .95], [-.2, .2]], delay=5,
               life=(12, 24), size=(.08, .23), color=(212, 61, 121, 255), gravity=.004),
        glow('Blush', (255, 9, 87, 170), 2.4, life=14, delay=3),
        fang('Left enamel', -1), fang('Right enamel', 1),
        radial_sparks('Suction', 13, hot, radius=(.8, 1.1), distance=(-.91, -.78),
                      life=(7, 10), width=.08, length=(.22, .48), delay=1),
    ], attach='body', delivery=dict(kind='targeted'), peak=.07,
       design='Two ink fangs snap shut over a pink cross and throw ruby chips downward.')
