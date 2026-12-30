"""The Hostess: drawings in plum, sakura and a hair of gold (vfx/drawings/rose.py), the petals she sheds and the little light a contact has. What is drawn near white takes the colour of her later
phases when the game multiplies it, and the ink stays ink. Nothing here glows for its own sake."""
from vfxkit.primitives import sprite, tex
from _akari_ink import behind, pages, petals as torn, struck

PALE = (255, 233, 240, 255)
GOLD = (212, 175, 106, 255)
JADE = (70, 214, 155, 255)


def petals(name, count, **kw):
    """Whole sakura petals: fast, then they hang, turn over and fall. They keep their size almost to the end, so the last of an effect is petals and not dust, and then shrink away."""
    return torn(name, count, **kw) | dict(texture=tex('T_AkariSakura01'), size_end=[.07, .10], easing='EaseInQuintic')


def thrown(name, ends, delay=0, size=(.15, .21), life=(19, 26), gravity=.0022, start=.12, **kw):
    """A few petals, each to a place of its own: metres from where they come off. So few would lie in a heap if chance threw them."""
    return [petals(f'{name} {i+1}', 1, end=[[x-.05, x+.05], [y-.05, y+.05], [0, 0]], delay=delay+i % 2, size=size, life=[life[0]+(3*i) % 7, life[1]+(3*i) % 5], gravity=gravity,
                   spawn=dict(shape='Sphere', radius=[0, .01], rotate=False), **kw) | dict(position=[x*start, y*start, 0]) for i, (x, y) in enumerate(ends)]


def snap(name, size, delay=0, life=4, angle=0, color=PALE):
    """The hot point of a contact: a hard four-point star, open for four frames."""
    turn = dict(name=name, renderer='None', life=life, delay=delay, rotation=[0, 0, angle], children=[
        sprite(f'{part} arm', 'T_Spark01', color, life=life, rotation=[0, 0, 90*i], scale_start=[size*wide, size*long, 1], scale_curve=[[0, .5], [28, 1], [100, .1]],
               fade_in=0, fade_out=1, emissive=1.3) for i, (part, wide, long) in enumerate((('Long', .30, 1.25), ('Short', .26, .8)))])
    return turn
