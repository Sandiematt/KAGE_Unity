"""Bare hands, the last blow of a finisher: the floor gives. Grit and splinters of the boards stand up round the foe and fall back; dust rolls away on both sides."""
from vfxkit.primitives import debris, effect, hard_edge, radial_sparks, smoke, spray

BONE, GREY, INK = (244, 239, 228, 255), (168, 159, 146, 255), (23, 18, 15, 255)


def recipe():
    def roll(name, side, delay):
        puff = smoke(name, GREY, count=5, size=(.28, .5), grow=1.4, life=(18, 27), delay=delay, rise=0)
        reach = [.5, 1.7] if side > 0 else [-1.7, -.5]
        return hard_edge(puff | spray([reach, [.08, .38], [-.05, .05]], radius=.16), .3, INK, .07, erode=(.18, .95))
    return effect('Kage_Fists_Upheave', 'Boards Give', 'hit', 'physical', .85, [
        roll('Dust ahead', 1, 1),
        roll('Dust behind', -1, 2),
        radial_sparks('Standing needles', 8, BONE, color_end=GREY, distance=(1.1, 2.2), life=(6, 11), width=.05, length=(.35, .75), hemisphere=True, radius=(0, .3)),
        debris('Splinters', 12, [[-1.0, 1.0], [.9, 2.3], [-.05, .05]], color=GREY, size=(.06, .15), life=(24, 38), delay=1, gravity=.0078, fade_out=4),
        debris('Bone grit', 12, [[-.8, .9], [.6, 1.9], [-.05, .05]], color=BONE, size=(.035, .08), life=(20, 34), delay=3, gravity=.0072, fade_out=4),
        debris('Dark chips', 7, [[-.7, .7], [.5, 1.6], [-.05, .05]], color=INK, size=(.07, .14), life=(24, 36), delay=2, gravity=.0085, fade_out=4),
    ], attach='ground', peak=.03, delivery=dict(kind='targeted'),
       design='Needles stand straight up for an instant, splinters and grit climb after them, hang and drop, while two banks of hard-edged dust roll off along the floor.')
