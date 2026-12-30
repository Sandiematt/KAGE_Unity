"""Petal Storm breaks out of the deck: a flower is thrown open, silk climbs round an open middle, petals go up with it and are let go. The column that then
stands for its 84 frames is drawn by the game, half of it behind the fighters; this is its eruption. It stays inside a box 2 wide."""
from vfxkit.primitives import effect, sprite
from _waltz import CORE, CRIMSON, INK, SHOWN, body, form, glint, hoop, petals, silk

R, H = .92, 2.35


def recipe():
    coil = lambda name, delay, life, turn, r0, r1, spin: silk(name, 'SilkCoil', life, delay=delay, rotation=[0, turn, 0], position=[0, .04, 0],
                                                              scale_start=[R * r0, H * .8, R * r0], scale_end=[R * r1, H, R * r1], spin=[0, spin, 0])
    whirl = dict(name='Whirl', renderer='None', life=52, delay=3, spin=[0, 9, 0], children=[
        petals('Climbing petals', 'PetalRose', 12, (24, 32), (.16, .27), interval=2.2, spawn=dict(shape='Circle', radius=[.45 * R, .9 * R], rotate=False),
               travel=dict(end=[0, [1.4, H], 0], easing='EaseOutQuadratic')),
        petals('Dark petals', 'PetalCrimson', 6, (22, 30), (.15, .24), delay=2, interval=4, spawn=dict(shape='Circle', radius=[.25 * R, .8 * R], rotate=False),
               travel=dict(end=[0, [1.1, H * .95], 0], easing='EaseOutQuadratic')),
    ])
    return effect('Akari_PetalColumn', 'Petal Storm', 'element', 'wind', 1.15, [
        body(
            hoop('Ink bed', INK, R * 1.06, .16, 46, position=[0, .03, 0]),
            hoop('Bed', CRIMSON, R * 1.02, .07, 44, delay=1, position=[0, .04, 0], sweep=(180, 540)),
        ),
        form('Thrown crown', 'PetalCrown', 12, scale_start=[R * .45, 1.15, R * .45], scale_end=[R * .84, .30, R * .84], easing='EaseOutCubic', position=[0, .02, 0],
             spin=[0, 5, 0]),
        body(
            coil('First coil', 1, 24, 0, .92, .66, 11),
            coil('Second coil', 4, 26, 180, .60, .90, 13),
            coil('Third coil', 17, 28, 137, .90, .70, 10),
        ),
        whirl,
        sprite('Riser', 'T_Streak01', CORE, life=8, delay=2, rotation=[0, 0, 90], position=[0, 1.1, 0], scale_start=[.9, .9, 1], scale_end=[3.0, .12, 1],
               easing='EaseOutQuartic', fade_in=0, fade_out=3, emissive=1.7),
        glint('Burst', 1.5, life=5, delay=2, position=[0, .4, .2]),
        petals('Let go', 'PetalRose', 9, (24, 32), (.16, .27), delay=32, interval=.6, spawn=dict(shape='Circle', radius=[.2, .6], rotate=False),
               travel=dict(start=[0, [1.2, 2.3], 0], end=[[-.82, .82], [.9, 2.3], [-.5, .5]], easing='EaseOutCubic'),
               forces=[dict(type='Gravity', gravity=[0, -.0026, 0])]),
    ], attach='ground', delivery=dict(kind='targeted'), peak=.05, inputs=SHOWN,
       design='A flower is thrown up from the deck, silk with a dark back climbs round an open middle with petals between it, and at the end the petals are let go.')
