"""Phase III and the Requiem: flipbooks drawn in ink (vfx/drawings) and the few lights that lie over them. The body of an effect is always a drawing and always laid over the street, never added
to it. Only the contact is light. Nothing fades: a drawing narrows, comes apart or drops."""
import math

from vfxkit.primitives import sprite

WHITE = (255, 255, 255, 255)
INK = (26, 13, 20, 255)
BODY = (142, 21, 48, 255)
LIT = (206, 18, 44, 255)
GOLD = (232, 199, 126, 255)
CORE = (255, 241, 214, 255)


def pages(name, texture, grid, size, parts, delay=0, at=(0, 0, 0), flip=1, **kw):
    """A drawing, played in parts: (first picture, how many, frames each is shown). size: metres of one picture. flip -1: upside down."""
    out = []
    for i, (first, count, each) in enumerate(parts):
        out.append(sprite(f'{name} {i+1}' if len(parts) > 1 else name, texture, WHITE, life=count*each, delay=delay, blend='Blend', billboard='Fixed', position=list(at),
                          flipbook=dict(x=grid[0], y=grid[1], frame_length=each, start=first, loop='Once', lerp=False),
                          scale_start=[size[0], size[1]*flip, 1], scale_end=[size[0], size[1]*flip, 1], fade_in=0, fade_out=0) | kw)
        delay += count*each
    return out


def ring(count, radius, rotate):
    """Born at even steps round a circle that faces us. Turned with it, a piece's own up is away from the middle."""
    return dict(shape='Circle', axis='ZAxis', radius=list(radius), rotate=rotate, division=count, order='Order', angle_noise=16)


def petals(name, count, end=None, out=None, size=(.15, .25), life=(18, 30), delay=0, gravity=.0022, start=(.25, .5), **kw):
    """Torn petals, born round the shape they come off and turning over as they fall. out: how far each is thrown away from the middle; end: a box they are thrown by instead.
    Fast, then they hang, then they drop. They shrink away: none fades."""
    return sprite(name, 'T_AkariPetal01', WHITE, count=count, life=list(life), delay=delay, blend='Blend', billboard='RotatedBillboard', rotation=[0, 0, [-180, 180]],
                  spin=[0, 0, [-7, 7]], size=list(size), size_end=[.03, .06], easing='EaseInQuartic', interval=.2, spawn=ring(count, start, out is not None),
                  travel=dict(start=[0, 0, 0], end=[0, list(out), 0] if out else end, easing='EaseOutQuartic'),
                  forces=[dict(type='Gravity', gravity=[0, -gravity, 0])] if gravity else [], fade_in=0, fade_out=0) | kw


def drops(name, count, distance, delay=0, life=(15, 24), size=(.085, .13), start=(.06, .1), gravity=.0012, **kw):
    """The gold a contact throws: a few drops with an ink edge, thrown evenly all round, most of the way in three frames. Large enough to be seen and gone before the drawing is."""
    return sprite(name, 'T_AkariDrop01', WHITE, count=count, life=list(life), delay=delay, blend='Blend', billboard='DirectionalBillboard', size=list(size), size_end=[.02, .03],
                  easing='EaseInCubic', spawn=ring(count, start, True), travel=dict(start=[0, 0, 0], end=[0, list(distance), 0], easing='EaseOutQuartic'),
                  forces=[dict(type='Gravity', gravity=[0, -gravity, 0])] if gravity else [], fade_in=0, fade_out=0) | kw


def behind(layers):
    """A body the game can switch off with input 0 (1 shows it, 0 does not). Effekseer always lies over the fighters in Unity, so what has to hang behind them is drawn there by the game
    itself, from the same flipbook (Vfx.AkariBook.cs), and only the lights and petals are played over it."""
    out = []
    for l in layers:
        w, h, _ = l.pop('scale_start'); l.pop('scale_end')
        out.append(l | dict(bind=dict(scale=[[w, '@In0'], [h, '@In0'], 1])))
    return out


def struck(at, layers):
    """Everything a contact throws, thrown from where it is."""
    ends = max((max(l['life']) if isinstance(l['life'], list) else l['life'])+l.get('delay', 0)+l.get('count', 1)*l.get('interval', 0) for l in layers)
    return dict(name='Contact', renderer='None', position=[*at, 0], life=math.ceil(ends), children=layers)
