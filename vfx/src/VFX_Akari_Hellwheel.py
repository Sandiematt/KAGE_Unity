"""Three fan hooks rotate past a diagonal cut, each with a trailing line of gold."""
from vfxkit.primitives import debris, effect, flash, glow, radial_sparks, slice_line, tilted_ring
from _akari import lacquer


def recipe():
    hot = (255, 239, 205, 255)
    gold = (255, 155, 55, 255)
    hooks = []
    for i in range(3):
        turn = i * 120
        # Each stroke crosses the next one's starting angle. The thin wires follow three frames late.
        hooks.extend([
            lacquer('Hook ' + str(i + 1), (255, 24, 97, 255), 1.14, .43,
                    sweep=(turn - 150, turn + 13), tilt=(18, -22, 14), spin=[0, 0, 5],
                    size=1, size_curve=[[0, .32], [30, 1.04], [68, .91], [100, .46]],
                    delay=2 + 2 * i, life=18),
            lacquer('Echo ' + str(i + 1), gold, 1.22, .135,
                    sweep=(turn - 155, turn - 16), tilt=(18, -22, 14), spin=[0, 0, 4],
                    delay=5 + 2 * i, life=19),
        ])
    return effect('Akari_Hellwheel', 'Hellwheel', 'slash', 'dark', 32 / 60, [
        tilted_ring('Intake', (255, 42, 142, 225), .85, life=5, tilt=(0, 36, -28),
                    size_curve=[[0, 1], [100, .06]]),
        glow('Turn', (255, 20, 91, 180), 2.2, life=14, delay=2),
        flash('Cut', hot, 2.1, life=6, delay=2, angle=-32),
        slice_line('Razor', gold, 3.8, width=.11, angle=-32, delay=2, life=11),
        *hooks,
        radial_sparks('Cinders', 18, hot, color_end=gold, life=(13, 22), distance=(.7, 1.48),
                      length=(.2, .54), gravity=.0022, delay=4),
        debris('Petal tips', 12, [[-.46, 1.25], [-.48, 1.22], [-.12, .12]], delay=7,
               color=(222, 70, 126, 255), life=(16, 25), gravity=.0032, size=(.06, .19)),
    ], attach='body', peak=4 / 60, delivery=dict(kind='melee'),
       design='A diagonal flash splits a three-hook wheel into gold filaments and spinning red petal tips.')
