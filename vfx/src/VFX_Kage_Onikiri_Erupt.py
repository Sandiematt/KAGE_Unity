"""Onikiri, a heavy blow landed: molten spatter thrown out of the split deck. It lies over the tusks the game draws itself."""
from vfxkit.primitives import debris, effect, radial_sparks


def recipe():
    hot, body, crust = (255, 210, 160, 255), (255, 58, 28, 255), (64, 18, 12, 255)
    return effect('Kage_Onikiri_Erupt', 'Deck Spatter', 'hit', 'fire', .75, [
        radial_sparks('First jet', 7, hot, color_end=body, distance=(.9, 1.7), life=(7, 12), width=.06, length=(.24, .46), hemisphere=True, radius=(0, .12)),
        radial_sparks('Heavy drops', 9, hot, color_end=(163, 22, 10, 255), distance=(.7, 1.5), life=(18, 30), width=.11, length=(.12, .22), delay=2, gravity=.0065,
                      hemisphere=True, radius=(0, .3)),
        debris('Slag', 10, [[-.8, .95], [.7, 1.7], [-.1, .1]], color=crust, size=(.05, .13), life=(22, 36), delay=2, gravity=.0075),
        debris('Hot slag', 6, [[-.6, .8], [.8, 1.8], [-.1, .1]], color=body, size=(.04, .09), life=(16, 28), delay=4, gravity=.0075),
    ], attach='ground', peak=.05, delivery=dict(kind='targeted'),
       design='A short jet out of the wound, then heavy drops and crusted slag that climb a little and fall like stones. No flash, no smoke.')
