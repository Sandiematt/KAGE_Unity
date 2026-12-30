"""Lotus Prison closing: an open lotus round him, half shut, shut. Three held drawings, then it bursts."""
from vfxkit.primitives import effect, sprite
from _waltz import CORE, INK, RED, SHOWN, body, burst, form, glint, hoop, petals


def recipe():
    fly = dict(easing='EaseOutCubic')
    fall = [dict(type='Gravity', gravity=[0, -.0026, 0])]
    return effect('Akari_LotusCage', 'Lotus Prison', 'element', 'dark', .86, [
        body(
            hoop('Ink bed', INK, 1.12, .14, 34, position=[0, .03, 0]),
            hoop('Red bed', RED, 1.05, .05, 32, delay=1, position=[0, .04, 0], sweep=(180, 540)),
            form('Open', 'LotusOpen', 3, position=[0, .02, 0], scale_start=[.80, .80, .80], scale_end=[1.18, 1.18, 1.18], easing='EaseOutQuartic', spin=[0, 4, 0]),
            form('Half shut', 'LotusHalf', 2, delay=3, position=[0, .02, 0], scale_start=[1.18, 1.62, 1.18], scale_end=[1.05, 1.82, 1.05], rotation=[0, 28, 0],
                 spin=[0, 9, 0]),
            form('Shut', 'LotusShut', 14, delay=5, position=[0, .02, 0], scale_start=[1.16, 1.72, 1.16], scale_end=[.86, 2.18, .86], easing='EaseOutQuartic',
                 rotation=[0, 58, 0], spin=[0, .8, 0]),
            form('Springs open', 'LotusHalf', 3, delay=20, position=[0, .02, 0], scale_start=[.9, 1.9, .9], scale_end=[1.25, 1.5, 1.25], rotation=[0, 70, 0]),
        ),
        sprite('Seam', 'T_Streak01', CORE, life=8, delay=5, rotation=[0, 0, 90], position=[0, 1.15, .4], scale_start=[1.2, 1.0, 1], scale_end=[3.3, .12, 1],
               easing='EaseOutQuartic', fade_in=0, fade_out=3, emissive=1.7),
        glint('Slam', 2.1, life=5, delay=5, angle=10, position=[0, 1.15, .4]),
        petals('Knocked loose', 'PetalRed', 6, (14, 20), (.16, .26), delay=5, spawn=dict(shape='Circle', radius=[.4, .5], rotate=False), position=[0, .6, 0],
               travel=dict(end=[[-1.4, 1.4], [.1, 1.2], [-.5, .5]], **fly), forces=fall),
        burst('Blades let go', 'PetalRed', 7, (.40, .56), (22, 27), (1.0, 1.5), (-.35, .75), delay=22, whirl=1.6, start=.42, gravity=.0030, at=1.05),
        burst('Last petals', 'PetalRed', 9, (.17, .28), (20, 27), (.9, 1.85), (-.5, 1.0), delay=22, whirl=1.6, start=.36, gravity=.0028, at=1.15),
    ], attach='ground', delivery=dict(kind='targeted'), peak=.1, inputs=SHOWN,
       design='Six red lotus blades stand open round him, fold half, slam shut into a bud on a white seam, and burst into heavy petals.')
