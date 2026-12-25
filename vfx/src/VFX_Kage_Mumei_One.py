"""Mumei, the finisher's last stroke: what the brush throws off its dry end as it is lifted. Flat ink and two or three chips of steel, no light."""
from vfxkit.primitives import debris, effect


def recipe():
    ink, steel = (23, 21, 32, 255), (185, 189, 199, 255)
    keep = dict(emissive=1, fade_out=4)
    return effect('Kage_Mumei_One', 'The Brush Is Lifted', 'hit', 'physical', .7, [
        debris('Long drops', 7, [[.7, 2.0], [-.12, .34], [-.03, .03]], color=ink, size=(.05, .10), life=(20, 34), delay=5, gravity=.007) | keep,
        debris('Fine drops', 9, [[.35, 1.5], [-.28, .5], [-.03, .03]], color=ink, size=(.02, .05), life=(16, 30), delay=6, gravity=.007) | keep,
        debris('Steel', 3, [[.6, 1.7], [-.1, .45], [-.03, .03]], color=steel, size=(.03, .055), life=(18, 28), delay=5, gravity=.007) | keep,
    ], attach='impact', peak=.08, delivery=dict(kind='melee'),
       design='A spray of flat ink drops leaves the end of a brush stroke to the right, slows and falls, with two or three grey chips in it. Nothing glows.')
