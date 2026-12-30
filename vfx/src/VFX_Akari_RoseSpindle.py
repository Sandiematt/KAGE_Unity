"""Two coils of silk run down and up one spindle, tighten on it, and are thrown off as petals. The silk stays inside a lane 1.56 wide."""
from vfxkit.primitives import effect, sprite
from _waltz import CORE, INK, SHOWN, body, burst, glint, silk


def recipe():
    return effect('Akari_RoseSpindle', 'Rose Spindle', 'slash', 'wind', .64, [
        sprite('Ink needle', 'T_Shard01', INK, blend='Blend', life=14, rotation=[0, 0, 180], position=[0, .05, 0], scale_start=[.34, .8, 1],
               scale_end=[.05, 2.6, 1], easing='EaseOutQuartic', fade_in=0, fade_out=3),
        burst('Thrown petals', 'PetalRose', 9, (.20, .32), (22, 30), (.85, 1.45), (-.25, 1.15), delay=6, whirl=2.4),
        burst('Torn silk', 'PetalCrimson', 6, (.17, .27), (20, 28), (.7, 1.25), (-.7, .55), delay=8, whirl=2.4, gravity=.003),
        body(
            silk('Falling coil', 'SilkCoil', 17, rotation=[180, 30, 0], position=[0, 1.12, 0], scale_start=[.78, 2.1, .78], scale_end=[.30, 2.1, .30],
                 easing='EaseInQuadratic', spin=[0, -13, 0]),
            silk('Rising coil', 'SilkCoil', 19, delay=2, rotation=[0, 200, 0], position=[0, -.95, 0], scale_start=[.70, 2.1, .70], scale_end=[.26, 2.3, .26],
                 easing='EaseInQuadratic', spin=[0, 15, 0]),
        ),
        sprite('Spindle', 'T_Streak01', CORE, life=9, delay=3, rotation=[0, 0, 90], scale_start=[1.2, 1.0, 1], scale_end=[3.0, .12, 1], easing='EaseOutQuartic',
               fade_in=0, fade_out=3, emissive=1.7),
        glint('Knot', 1.5, life=5, delay=3, angle=8),
    ], attach='body', delivery=dict(kind='targeted'), peak=.07, inputs=SHOWN,
       design='Two ribbons with dark backs wind through each other on one upright spindle, tighten, and fly off it as petals.')
