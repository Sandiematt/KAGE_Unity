"""Both fans thrown out ahead: the ribbons that were wound round her snap open, and the wind goes on in front of them."""
from vfxkit.primitives import effect, sprite
from _waltz import GOLD, SHOWN, body, form, glint, petals, silk


# White while it strikes, and out by the eighth frame of a crescent's thirteen.
COOLS = {**{c: [[0, 255], [100, 255]] for c in 'RGB'}, 'A': [[0, 255], [40, 255], [62, 0], [100, 0]]}


def recipe():
    fly = dict(easing='EaseOutCubic')
    return effect('Akari_FanGust', 'Fan Gust', 'slash', 'wind', .62, [
        body(
            form('Winding hem', 'SilkRing', 4, position=[.1, 0, 0], rotation=[14, 0, 12], spin=[0, 42, 0], scale_start=[.95, .95, .95], scale_end=[.25, .6, .25],
                 easing='EaseInQuadratic'),
        ),
        petals('Blown petals', 'PetalRose', 8, (22, 30), (.19, .30), delay=5, spawn=dict(shape='Sphere', radius=[.1, .4], rotate=False),
               travel=dict(start=[.45, 0, 0], end=[[1.2, 2.9], [-.6, 1.0], [-.4, .4]], **fly), forces=[dict(type='Gravity', gravity=[0, -.0016, 0])]),
        petals('Dark petals', 'PetalCrimson', 5, (22, 30), (.17, .27), delay=6, spawn=dict(shape='Sphere', radius=[.1, .4], rotate=False),
               travel=dict(start=[.45, 0, 0], end=[[.9, 2.3], [-.7, .7], [-.4, .4]], **fly), forces=[dict(type='Gravity', gravity=[0, -.0022, 0])]),
        body(
            silk('Lower ribbon', 'SilkWave', 19, delay=2, position=[.1, -.1, -.1], rotation=[0, 0, -20], scale_start=[1.5, 1.6, 1.6],
                 scale_end=[2.6, 1.5, 1.5], easing='EaseOutCubic'),
            silk('Upper ribbon', 'SilkWave', 19, delay=3, position=[.1, .12, .1], rotation=[0, 0, 9], scale_start=[1.6, 1.9, 1.9],
                 scale_end=[2.9, 1.7, 1.7], easing='EaseOutCubic'),
        ),
        silk('Lower wind', 'FanWindDown', 13, delay=3, rotation=[0, 0, -22], scale_start=[.66, .66, .66], scale_end=[1.0, 1.0, 1.0], easing='EaseOutCubic',
             travel=dict(start=[-.10, -.12, 0], end=[.95, -.30, 0], **fly)),
        silk('Upper wind', 'FanWind', 13, delay=2, rotation=[0, 0, 20], scale_start=[.78, .78, .78], scale_end=[1.2, 1.2, 1.2], easing='EaseOutCubic',
             travel=dict(start=[-.20, .10, .1], end=[.85, .28, .1], **fly)),
        silk('Lower wind edge', 'FanEdgeDown', 13, delay=3, rotation=[0, 0, -22], scale_start=[.66, .66, .66], scale_end=[1.0, 1.0, 1.0], easing='EaseOutCubic', blend='Add', emissive=1.7,
             color_curve=COOLS,
             travel=dict(start=[-.10, -.12, 0], end=[.95, -.30, 0], **fly)),
        silk('Upper wind edge', 'FanEdge', 13, delay=2, rotation=[0, 0, 20], scale_start=[.78, .78, .78], scale_end=[1.2, 1.2, 1.2], easing='EaseOutCubic', blend='Add', emissive=1.7,
             color_curve=COOLS,
             travel=dict(start=[-.20, .10, .1], end=[.85, .28, .1], **fly)),
        glint('Rims meet', 1.6, life=5, delay=3, angle=-14, position=[.75, .02, .3]),
        sprite('Gold threads', 'T_Spark01', GOLD, blend='Blend', count=6, life=[9, 14], delay=4, billboard='DirectionalBillboard',
               spawn=dict(shape='Sphere', radius=[0, .35], rotate=False), travel=dict(end=[[1.6, 2.9], [-.7, .85], [-.2, .2]], **fly),
               scale_start=[.07, [.35, .6], 1], scale_end=[.02, .05, 1], fade_in=0, fade_out=3),
    ], attach='body', peak=.07, inputs=SHOWN, delivery=dict(kind='self'),
       design='A hem of silk winds tight, then two ribbons and two thorned crescents of wind snap out ahead of it and leave petals coasting.')
