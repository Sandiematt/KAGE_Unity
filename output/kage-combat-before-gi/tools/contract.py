"""The clip IDs every roster fighter must have. SpriteClips.cs in the combat sandbox checks the same list.

  Idle Walk Run         loops
  Block                 brings the guard up. The sandbox holds its last exposure
  HitRecoil             one stagger
  Death                 the fall. It holds its last exposure
  anything else         an attack. Its ID is the ID of the game move (MoveDef) it stands for, and it needs a
                        strike. moves names more game moves the same picture would suit
Nothing in the real game reads these sprites (the owner's decision, 2026-12-22).
"""
LOOPS = ('Idle','Walk','Run')
REQUIRED = LOOPS+('Block','HitRecoil','Death')


def problems(who):
    """What breaks the contract."""
    clips, found, seen = who['clips'], [], {}
    found += [f'{k} is missing' for k in REQUIRED if k not in clips]
    for key,spec in clips.items():
        attack = key not in REQUIRED
        if key in LOOPS and not spec.get('loop'):
            found.append(f'{key} must loop')
        if attack and not spec.get('strikes'):
            found.append(f'{key} is an attack without a strike')
        for move in ([key] if attack else [])+list(spec.get('moves',())):
            if move in seen:
                found.append(f'{move} is on both {seen[move]} and {key}')
            seen[move] = key
    return found
