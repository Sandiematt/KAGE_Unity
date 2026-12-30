"""The Crimson Waltz: silk with a dark back, petals that turn over, and the wind off a fan. The meshes are made by vfx/models/akari_silk.py."""
from vfxkit.paths import ROOT
from vfxkit.primitives import WHITE, lifetime, sprite, tex

INK = (46, 15, 34, 255)
CRIMSON = (200, 35, 63, 255)
ROSE = (238, 124, 147, 255)
GOLD = (212, 175, 106, 255)
CORE = (255, 217, 226, 255)
RED = (255, 45, 85, 255)


def form(name, mesh, life, color=WHITE, **options):
    """One mesh in its own paints. The side that looks away is not drawn, so a ribbon shows its dark back where it turns over."""
    return dict(name=name, renderer='Model', model=str(ROOT / 'vfx/models' / f'Akari_{mesh}.efkmodel'), color=list(color), life=life, blend='Blend',
                culling='Front', fade_in=0, fade_out=0) | options


SPAN = dict(SilkCoil=.80, SilkWave=.62, SilkRing=.75, FanWind=.60, FanWindDown=.60, FanEdge=.60, FanEdgeDown=.60)    # the U of the whole way (ribbon_uv in akari_silk.py)


def silk(name, mesh, life, run=1.0, **options):
    """A length of silk that runs along the way its mesh describes. `run`: how far it gets in its life. 1: in at one end and out at the other; about .5: it
    has just unrolled to its full length."""
    speed = -(SPAN[mesh] + .57) * run / life
    return form(name, mesh, life, alpha_texture=tex('T_Dot01'), alpha_wrap='Clamp', alpha_scroll=[speed, 0], cutoff=.9, **options)


def body(*layers):
    """What the game can switch off with input 0 (1 shows it, 0 does not). Effekseer lies over both fighters in Unity, so silk that goes round somebody, blades that stand round him and marks on
    the deck are drawn by the game itself, half behind him and half before (Vfx.AkariWaltz*.cs), and only the light, the wind and the petals are played over it."""
    return dict(name='Body', renderer='None', life=max(lifetime(l) for l in layers), bind=dict(scale=['@In0'] * 3), children=list(layers))


SHOWN = [1, 0, 0, 0]


def hoop(name, color, radius, width, life, delay=0, sweep=(0, 360), **options):
    """A line of one flat paint on the floor, drawn round and then wiped round."""
    a0, a1 = sweep
    paint = list(color)
    return dict(name=name, renderer='Ring', color=paint, life=life, delay=delay, blend='Blend', billboard='Fixed', rotation=[-90, 0, 0],
                ring=dict(vertices=64, outer=[radius, 0], inner=[radius - width, 0], outer_color=paint, center_color=paint, inner_color=paint,
                          angle_start=a0, angle_end=[a0, a1], angle_easing='EaseOutCubic'), fade_in=0, fade_out=3) | options


def petals(name, mesh, count, life, size, **options):
    """Loose petals. Each turns about its own long axis as it goes, so it is seen edge and face."""
    return form(name, mesh, list(life), count=count, size=list(size), rotation=[[-180, 180], [-180, 180], [-180, 180]],
                spin=[[-9, 9], [-14, 14], [-6, 6]], fade_out=4, **options)


def glint(name, size, life=5, delay=0, angle=0, **options):
    """The hot middle of a contact: her own four-point star, ink round it and gold in it, gone in a few frames. `size` is from tip to tip."""
    return form(name, 'Star', life, delay=delay, billboard='RotatedBillboard', rotation=[0, 0, angle], scale_start=[size * .5] * 3,
                scale_curve=[[0, .5], [22, 1], [48, .9], [100, .08]], emissive=1.18, **options)


def burst(name, mesh, count, size, life, out, up, delay=0, whirl=0, start=.3, gravity=.0024, at=0):
    """Petals thrown out all round and on the way a turn is wound: `out` metres from the middle in a few frames, then they hang, turn over and sink. `at`: how high that middle is."""
    return dict(name=name, renderer='None', life=max(life) + 1, delay=delay, position=[0, at, 0], spin=[0, whirl, 0], children=[
        petals('Petals', mesh, count, life, size, spawn=dict(shape='Circle', radius=[start * .8, start], division=count, order='Order', angle_noise=[-14, 14]),
               travel=dict(end=[list(out), list(up), 0], easing='EaseOutQuartic'), forces=[dict(type='Gravity', gravity=[0, -gravity, 0])])])
