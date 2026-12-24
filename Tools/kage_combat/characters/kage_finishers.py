"""What Kage's weapon finishers share (FinisherSpearImpale, FinisherHammerShatter, FinisherChainExecution, Finishers.cs). Not a fighter.

A weapon's finisher is one long clip, five to six seconds, cut together from his approved clips of that weapon and poses of its own between
them. join() lays the pieces end to end on one splice at two source frames an exposure, so every exposure is a drawing of its own and the
game's frames are the exposures' (four at 60 a second): Finishers.cs times its blows, beats, gaps and flight on the same exposures.

  span(clips, key, a, b, n)   n exposures of the approved clip key, from its exposure a to b (both in, fractions allowed), every field of it
                              eased between its exposures as render.py eases them
  pose(path, frames)          exposures of a source of its own, one source frame each
Either takes fields to lay over its exposures: one value for all of them, or one per exposure.
"""
SPLICE = 2      # splice time an exposure, 30 a second: 15 exposures a second

# Fields with one value an exposure, and what a piece that leaves one out stands for: no slide, both hands on the haft, the weapon in them, the
# feet on the deck, the chain hanging from the fist. The yaws of the hips and the chest are the idle's (stance.py) where another piece turns.
FIELDS = dict(blade=None, weapon_yaw=0, off_blade=None, off_yaw=None, slide=0, hands='both', carry='hand', ground='foot', roll=0, cast=19,
              swing=-90, bow=0, whip=0, taut=0, stance_yaw=50, chest_yaw=43, head_yaw=2, heel_drop=0, air=0,
              yaw=0)
TEXT = ('hands', 'carry', 'ground')
# A bone is aimed after the one it hangs from, or that one would carry it off its aim again. A set of names has no order of its own.
BONES = ('Hips', 'Spine', 'Spine1', 'Spine2', 'Neck', 'Head', 'LeftShoulder', 'LeftArm', 'LeftForeArm', 'LeftHand', 'RightShoulder', 'RightArm',
         'RightForeArm', 'RightHand', 'LeftUpLeg', 'LeftLeg', 'LeftFoot', 'RightUpLeg', 'RightLeg', 'RightFoot')


def _at(values, i, count):
    """A field's value at a (fractional) exposure i of a clip with count of them: eased between two, as render.py eases a list."""
    if not isinstance(values, (list, tuple)) or len(values) != count:
        return values
    lo = max(0, min(count-1, int(i)))
    hi = min(count-1, lo+1)
    u = i-lo
    a, b = values[lo], values[hi]
    if isinstance(a, str) or a is None or b is None:
        return a if u < .5 else b
    return a+(b-a)*u


def _source_at(spec, time):
    """The (FBX path, source frame) a clip shows at a time on its own source: a plain source's frame, or where a splice is then."""
    source = spec['source']
    if isinstance(source, str):
        return source, time
    keys = source
    i = max((k for k, key in enumerate(keys) if key[0] <= time), default=0)
    now, path, frame = keys[i]
    if i == len(keys)-1 or time <= now:
        return path, frame
    nxt, other, there = keys[i+1]
    t = (time-now)/(nxt-now)
    if other == path and abs(there-frame) <= 40:
        return path, frame+(there-frame)*t
    return (path, frame) if t < .5 else (other, there)


def _piece(keys, fields, point, bend, strikes=(), blend=()):
    return dict(keys=keys, fields=fields, point=point, bend=bend, strikes=list(strikes), blend=list(blend))


def _laid(over, n):
    """Overrides one per exposure."""
    return {k: (list(v) if isinstance(v, (list, tuple)) else [v]*n) for k, v in over.items()}


def span(clips, key, a, b, n, point=None, bend=None, **over):
    """n exposures of the approved clip key, from its exposure a to b, its own fields eased between them, with over laid on top."""
    spec = clips[key]
    count = len(spec['frames'])
    at = [a+(b-a)*k/max(1, n-1) for k in range(n)]
    keys = [_source_at(spec, _at(spec['frames'], i, count)) for i in at]
    fields = {f: [_at(spec[f], i, count) for i in at] for f in FIELDS if spec.get(f) is not None}
    pts = {bone: ([_at(aim, i, count) for i in at], [_at(w, i, count) for i in at]) for bone, (aim, w) in spec.get('point', {}).items()}
    bends = {bone: [_at(v, i, count) for i in at] for bone, v in spec.get('bend', {}).items()}
    fields.update(_laid(over, n))
    for bone, (aim, w) in (point or {}).items():
        pts[bone] = (aim if isinstance(aim, list) else [aim]*n, w if isinstance(w, list) else [w]*n)
    for bone, v in (bend or {}).items():
        bends[bone] = v if isinstance(v, list) else [v]*n
    return _piece(keys, fields, pts, bends)


def pose(path, frames, point=None, bend=None, **over):
    """Exposures of the source path, one source frame each, with their fields."""
    n = len(frames)
    pts = {bone: (aim if isinstance(aim, list) else [aim]*n, w if isinstance(w, list) else [w]*n) for bone, (aim, w) in (point or {}).items()}
    bends = {bone: (v if isinstance(v, list) else [v]*n) for bone, v in (bend or {}).items()}
    return _piece([(path, f) for f in frames], _laid(over, n), pts, bends)


def join(*pieces, **whole):
    """One clip of the pieces in order, on one splice. whole holds the clip's own fields: kind, strikes, cancel, settle and the rest."""
    keys, fields, point, bend = [], {}, {}, {}
    names = sorted({f for p in pieces for f in p['fields']})
    bones = sorted({b for p in pieces for b in p['point']}, key=BONES.index)
    bent = sorted({b for p in pieces for b in p['bend']}, key=BONES.index)
    for p in pieces:
        n = len(p['keys'])
        for f in names:
            fields.setdefault(f, []).extend(p['fields'].get(f) or [FIELDS[f]]*n)
        for b in bones:
            aim, w = p['point'].get(b, ([0]*n, [0]*n))
            point.setdefault(b, ([], []))
            point[b][0].extend(aim)
            point[b][1].extend(w)
        for b in bent:
            bend.setdefault(b, []).extend(p['bend'].get(b) or [0]*n)
        keys.extend(p['keys'])
    count = len(keys)
    # every exposure a time of its own on the splice: a held drawing is a source frame repeated
    source = [(k*SPLICE, path, round(frame, 2)) for k, (path, frame) in enumerate(keys)]
    spec = dict(source=source, frames=[k*SPLICE for k in range(count)])
    for f, values in fields.items():
        if f in TEXT:
            spec[f] = values
            continue
        if FIELDS[f] is None and any(v is not None for v in values):
            # a weapon's angle where a piece has it put away is only held: the last one shown, or the next
            last = next(v for v in values if v is not None)
            values = [last := (v if v is not None else last) for v in values]
        if not any(v is None for v in values):
            spec[f] = [round(v, 2) for v in values]
    if point:
        spec['point'] = {b: ([None if a is None else round(a, 2) for a in aim], [round(w, 3) for w in weight]) for b, (aim, weight) in point.items()}
    if bend:
        spec['bend'] = {b: [round(v, 2) for v in values] for b, values in bend.items()}
    spec.update(whole)
    assert all(len(v) == count for v in spec.values() if isinstance(v, list) and v is not spec.get('strikes') and v is not spec.get('source')
               and v is not spec.get('blend') and v is not spec.get('moves')), \
        ('one value an exposure', count, {k: len(v) for k, v in spec.items() if isinstance(v, list)})
    return spec


def lengths(*pieces):
    """The exposures each piece starts on, and the whole: for checking strikes against Finishers.cs."""
    at, out = 0, []
    for p in pieces:
        out.append(at)
        at += len(p['keys'])
    return out, at
