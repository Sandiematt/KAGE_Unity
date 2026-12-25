"""Kage's stance: how far everyone turns toward the camera. The one place that sets it for the whole roster.

Degrees from profile toward the camera, averaged over a clip: hips, chest, head. Measured from Kage's own source
animations (render.py --measure prints them). Heads stay near profile, while Idle and Block open the body.

A fighter gets these for Idle, Walk, Run and Block without asking. His other clips keep the turn of their source, but
he looks at his opponent in all of them. A clip overrides it with stance_yaw (hips), chest_yaw and head_yaw, each a
number, one value per exposure, or None for the source's own turn. Kage has stance=None: he is the original.

A second stance that stands another way on purpose names its clips in the character's own table, and the plain ones stay held to Kage's:
stance={**KAGE,'Idle@borrowed':(-50,-46,1)}. Without an entry of its own a clip of a second stance follows the plain clip's.
"""
from math import atan2, cos, degrees, radians, sin

KAGE = {'Idle': (50,43,1), 'Walk': (3,18,3), 'Run': (2,2,2), 'Block': (68,59,7)}
GAZE = 2        # where the eyes point in every other clip, unless head is 'free'
CLOSE = 3       # how far a clip's average may end up from the table


def entry(table, key, default):
    """What the table says of a clip: its own line, or the line of the clip it stands in for."""
    return table.get(key,table.get(key.split('@')[0],default))


def fields(who, key, move):
    """A clip's own fields over the defaults of its fighter. Neither table is changed."""
    table = who.get('stance',KAGE)
    if table is None:
        return dict(dict(stance_yaw=None), **move)
    hips, chest, head = entry(table,key,(None,None,None if move.get('head')=='free' else GAZE))
    # A loop keeps the swing of its steps, turned as a whole until its average is right.
    spec = dict(dict(stance_yaw=hips, chest_yaw=chest, head_yaw=head, swing=key.split('@')[0] in table and bool(move.get('loop'))), **move)
    if 'stance_yaw' in move and 'chest_yaw' not in move:
        spec['chest_yaw'] = move['stance_yaw']
    return spec


def average(angles):
    """Mean direction in degrees, so 359 and 1 average to 0."""
    return degrees(atan2(sum(sin(radians(a)) for a in angles),sum(cos(radians(a)) for a in angles)))


def off(who, key, found):
    """Which of a clip's measured averages miss the table: [(part, measured, wanted)]."""
    table = who.get('stance',KAGE) or KAGE
    return [(part,round(a,1),b) for part,a,b in zip(('hips','chest','head'),found,entry(table,key,()))
            if abs((a-b+180)%360-180)>CLOSE]
