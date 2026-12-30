"""The change into the Crimson Waltz. Two lengths of crimson silk climb round her from her boots to her hands while petals leave the deck, then she throws her arms open and all of it goes outwards. In the
game the silk passes behind her and before her, so it draws that itself and switches this one off with input 0: petals, the flash and the wave on the deck are what is played there."""
from vfxkit.primitives import effect
from _akari_rose import petals, snap
from _waltz import CRIMSON, INK, hoop, silk

UP, OPEN = 32, 42        # frames after the cue: the silk is at her hands; she throws it off (docs/act2-sprite-moves/akari.md, "The set pieces")


def recipe():
    def coil(name, delay, life, turn, r, foot, high, run, spin):
        l = silk(name, 'SilkCoil', life, run=run, delay=delay, rotation=[0, turn, 0], position=[0, foot, 0], spin=[0, spin, 0])
        return l | dict(bind=dict(scale=[[r, '@In0'], [high, '@In0'], [r, '@In0']]))
    rose = dict(color=[240, 124, 149, 255])
    def wave(name, color, r, w, life, high):
        """Flat over the deck, fast and then slower. Three strokes that touch at first; each is wiped from its beginning, so the ring opens into arcs that get short."""
        out = []
        for k in range(3):
            a0 = 28+120*k
            l = hoop(f'{name} {k+1}', color, r, w, life, delay=OPEN, position=[0, high, 0]) | dict(scale_start=[.35, .35, 1], scale_end=[1, 1, 1], easing='EaseOutQuartic', fade_out=0)
            l['ring'] = l['ring'] | dict(angle_start=[a0, a0+108], angle_end=a0+121, angle_easing='EaseInCubic', angle_fade=[0, 0])
            out.append(l)
        return out
    leaving = [petals(f'Leaving the deck, {side}', 4, end=[box, [.9, 2.0], [0, 0]], delay=4+k, interval=5, size=(.17, .24), life=(28, 38), gravity=.0010,
                      spawn=dict(shape='Line', start=[box[0], .05, 0], end=[box[1], .05, 0], division=4, order='Order', rotate=False)) | rose for k, (side, box) in enumerate((('left', [-.95, -.35]), ('right', [.35, .95])))]
    taken = [petals(f'The wave takes them, {side}', 6, end=[box, [.08, .8], [0, 0]], delay=OPEN, interval=0, size=(.18, .26), life=(33, 41), gravity=.0014,
                    spawn=dict(shape='Line', start=[.35*sign, 1.7, 0], end=[.6*sign, .3, 0], division=6, order='Order', rotate=False)) | rose for side, sign, box in (('left', -1, [-2.5, -.8]), ('right', 1, [.8, 2.5]))]
    return effect('Akari_RibbonRise', 'Ribbon Rise', 'status', 'wind', 1.4, [
        hoop('Ink ring', INK, .92, .13, UP+6, position=[0, .03, 0]), hoop('Ring', CRIMSON, .89, .05, UP+4, delay=1, position=[0, .04, 0], sweep=(180, 540)),
        coil('First silk', 0, UP-2, 0, .80, .05, 1.0, .78, 6), coil('Second silk', 10, UP-2, 150, .74, .62, 1.0, .72, 7), coil('Third silk', 20, UP-9, 300, .66, 1.18, .9, .60, 8),
        coil('Thrown open', OPEN-3, 20, 90, 1.35, .75, 1.0, 1., 9), coil('Thrown wide', OPEN-1, 20, 270, 1.60, .20, .9, 1., 7),
        *leaving,
        snap('Open', 1.2, delay=OPEN-1, life=5, angle=0) | dict(position=[0, 1.35, 0]),
        *wave('Wave ink', INK, 2.3, .20, 34, .03),
        *wave('Wave', CRIMSON, 2.25, .08, 33, .04),
        *taken,
    ], attach='ground', peak=OPEN/60, delivery=dict(kind='self'), inputs=[1.],
       design='Lengths of crimson silk climb round her from the deck to her hands with petals between them, she throws them open, and a flat wave carries the petals out over the deck.')
