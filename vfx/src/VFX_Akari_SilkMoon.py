"""Silent Assassin. A thin edge overtakes its plum underside."""
from vfxkit.primitives import debris, effect, flash, glow, slash_arc
from _akari import lacquer


def recipe():
    blade = dict(radius=1.04, sweep=(174, 373), tilt=(12, 42, -12),
                 texture='T_Trail02', delay=2, flow=-.045)
    hot = (255, 238, 248, 245)
    return effect('Akari_SilkMoon', 'Silk Moon', 'slash', 'wind', .4, [
        flash('Pinch', hot, .46, life=3, angle=76),
        slash_arc('Plum shadow', (90, 10, 50, 250), width=.42, life=13, blend='Blend', **blade),
        lacquer('Silk', (255, 74, 155, 255), width=.45, life=13, **blade),
        lacquer('Silver lip', hot, width=.07, life=10, **blade),
        flash('Snap', hot, 1.22, life=3, delay=2, angle=24),
        debris('Silk scales', 9, [[.12, .88], [.38, 1.24], [-.1, .1]],
               color=(233, 128, 175, 255), size=(.06, .17), life=(12, 20), gravity=.002, delay=4),
        glow('Blush', (255, 53, 137, 125), 2.1, life=13, delay=2, position=[.45, 0, 0]),
        lacquer('Thread', (255, 156, 195, 225), 1.19, .055, sweep=(172, 345), tilt=(9, 51, -22),
                life=15, delay=4),
    ], attach='body', delivery=dict(kind='targeted'), peak=.06,
       design='One bright rising crescent sheds pink scales off its upper point.')
