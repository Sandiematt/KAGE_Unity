"""Crimson Petal. Two ribbons climb through each other."""
from vfxkit.primitives import effect, flash, glow, radial_sparks, slice_line, spray, wisps
from _akari import lacquer


def recipe():
    hot = (255, 227, 242, 250)
    lower = dict(delay=1, life=15, sweep=(-134, 136), tilt=(61, 0, 24),
                 travel=dict(start=[0, -.96, 0], end=[0, .55, 0], easing='EaseOutQuadratic'))
    upper = dict(delay=4, life=15, sweep=(35, 310), tilt=(-43, 18, -34),
                 travel=dict(start=[0, -.62, 0], end=[0, .93, 0], easing='EaseOutQuadratic'))
    return effect('Akari_RoseSpindle', 'Rose Spindle', 'slash', 'wind', .45, [
        flash('Spool', hot, .62, life=3, angle=90),
        slice_line('Spine', (255, 55, 140, 235), 2.7, width=.065, angle=89, delay=2, life=10),
        lacquer('Lower coil', (255, 31, 114, 255), .84, .47, blend='Blend', **lower),
        lacquer('Upper coil', (255, 89, 165, 255), .74, .42, blend='Blend', **upper),
        wisps('Scarlet twist', (255, 55, 140, 255), .84, count=1, width=.34, size=1, **lower),
        wisps('Rose twist', (255, 153, 204, 250), .73, count=1, width=.28, size=1, **upper),
        flash('Knot', hot, 1.56, life=4, delay=2, angle=-15),
        radial_sparks('Strands', 15, hot, color_end=(255, 117, 163, 220), delay=4,
                      life=(12, 23), width=.06, gravity=.002,
                      **spray([[-.65, .65], [.55, 1.53], [-.16, .16]])),
        glow('Blush', (255, 32, 112, 150), 2.4, life=15, delay=2),
        lacquer('Undertow', (255, 117, 166, 255), .8, .12, sweep=(-140, 181),
                delay=3, life=16, tilt=(45, -22, -40),
                travel=dict(start=[0, .95, 0], end=[0, -.84, 0], easing='EaseOutQuadratic')),
    ], attach='body', delivery=dict(kind='targeted'), peak=.06,
       design='A bright seam unwinds into counter-tilted rising ribbons of crimson spray.')
