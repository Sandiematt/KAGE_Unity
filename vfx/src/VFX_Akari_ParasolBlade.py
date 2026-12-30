"""Her thrown fan: the wind opens it into a parasol that turns over and over, seen face, edge, back and edge, and sheds petals on its way."""
from vfxkit.primitives import TRAIL, effect, sustain
from _waltz import form, glint, petals, silk

TURN = 20    # frames for it to turn over once: 3 frames of edge, twice


def recipe():
    tumble = sustain(dict(name='Tumble', renderer='None', life=TURN, rotation=[-12, 28, 16], spin=[0, 360 / TURN, 0], children=[
        form('Parasol', 'Parasol', TURN, size=.56, spin=[0, 0, 27]),
    ]), TURN)
    return effect('Akari_ParasolBlade', 'Returning Bloom', 'projectile', 'wind', 1.1, [
        sustain(silk('Wake ribbon', 'SilkWave', 24, run=1, rotation=[0, 180, 0], position=[.15, .05, -.1], scale_start=[.9, 1.0, 1.0], scale_end=[1.7, .8, .8],
                     easing='EaseOutCubic', inherit=TRAIL), 8),
        tumble,
        sustain(silk('Bow wind', 'FanWind', 9, run=.95, rotation=[0, 0, 0], position=[-.13, 0, .1], scale_start=[.70, .74, .70], scale_end=[.86, .92, .86]), 6),
        sustain(petals('Peeling petals', 'PetalRose', 1, (22, 28), (.17, .27), spawn=dict(shape='Sphere', radius=[.1, .4], rotate=False),
                       travel=dict(end=[[-.5, .1], [-.35, .5], [-.3, .3]], easing='EaseOutCubic'), forces=[dict(type='Gravity', gravity=[0, -.0018, 0])],
                       inherit=TRAIL), 3),
        sustain(petals('Dark petals', 'PetalCrimson', 1, (24, 30), (.15, .24), spawn=dict(shape='Sphere', radius=[.1, .4], rotate=False),
                       travel=dict(end=[[-.4, .2], [-.5, .3], [-.3, .3]], easing='EaseOutCubic'), forces=[dict(type='Gravity', gravity=[0, -.0010, 0])],
                       inherit=TRAIL), 7),
        glint('Leaving her hand', 1.3, life=5, delay=0, angle=10, inherit=TRAIL),
    ], attach='projectile', delivery=dict(kind='projectile'), flight=.6, peak=.02,
       design='A thrown fan opened into a crimson parasol with an ink heart; it turns over as it flies, wind bows in front of it and petals peel off behind.')
