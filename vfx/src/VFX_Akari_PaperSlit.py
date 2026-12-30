"""She leaves by it and comes in by it, in every phase: near white, so it takes the phase's colour. The petals fall out of the cut, to both sides and down."""
from vfxkit.primitives import effect
from _akari_rose import pages, petals


def recipe():
    out = lambda side, count, delay, top, foot: petals(f'Out of it, {"right" if side > 0 else "left"}', count, end=[sorted((side*.10, side*.52)), [-.42, .10], [0, 0]], delay=delay, size=(.15, .22), life=(32, 38), gravity=.0014,
                                            interval=1.2, spawn=dict(shape='Line', start=[0, top, 0], end=[0, foot, 0], division=count, order='Order', rotate=False))
    return effect('Akari_PaperSlit', 'Paper Slit', 'status', 'wind', .76, [
        *pages('Cut', 'T_AkariSlit01', (8, 2), (128/186, 512/186), [(0, 13, 1), (13, 3, 2)], delay=1),
        out(1, 4, 3, .86, -.62), out(-1, 3, 4, .58, -.30),
    ], attach='body', peak=4/60, delivery=dict(kind='self'),
       design='The picture is cut open from her head to her heels, light stands in the cut for a breath, it shuts sideways like a page and petals drop out of it.')
