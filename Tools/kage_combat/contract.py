"""The clip contract of every sprite fighter. SpriteClips.cs in the game checks the same lists.

  Idle Walk Run         loops
  Block                 brings the guard up. The game holds its last exposure, or loops it when the clip does
  HitRecoil             one stagger
  Death                 the fall. It holds its last exposure
  Launched              knocked into the air. The game gives the height and holds the last exposure, then goes on
                        with the last part of Death as he lands
  GetUp                 from the last picture of Death to the Idle stance
  Kneel                 sub-bosses only: beaten, on one knee for the after-scene. It holds its last exposure
  Crouch Jump Roll      optional, and not attacks: a fighter may have them
  BackStep Parry PowerUp
  IronGuard
  anything else         an attack. Its ID is its own name, or the ID of the game move (MoveDef) it stands for, and
                        it needs a strike
Any clip may name the game moves its picture suits in moves. A move belongs to one clip only. A set may also borrow clips of
another set, sheets and all, and name its own moves on them (borrow and lender in the character file).

A set can be BROKEN or INCOMPLETE. A broken one can't be shown: it lacks a clip the game always needs, or a clip in it
is wrong. An incomplete one only lacks Launched, GetUp or a sub-boss's Kneel. It is exported and played, and the game
stands in for those with Death.

In the manifest, Blade_Hilt to Blade_Tip is always the weapon, wherever it is: in the hand, on the back, or the fist of
a fighter who has none. Off_Hilt to Off_Tip is the one in his left hand, if he has one. An unarmed attack (kick, palm,
burst) strikes with the limb, from pivot to contact.
"""
LOOPS = ('Idle','Walk','Run')
REQUIRED = LOOPS+('Block','HitRecoil','Death')
LATER = ('Launched','GetUp')        # every fighter needs them, but a set without them still plays
KNEEL = 'Kneel'                     # the same, for sub-bosses
OPTIONAL = ('Crouch','Jump','Roll','BackStep','Parry','PowerUp','IronGuard')


def is_attack(key):
    return key not in REQUIRED and key not in LATER and key != KNEEL and key not in OPTIONAL


def incomplete(ids, sub_boss):
    """The clips a set still has to get, from the clip IDs it has. SpriteClips.Missing() of the C#."""
    return [k for k in LATER+((KNEEL,) if sub_boss else ()) if k not in ids]


def problems(who):
    """What breaks the contract in a character's clip tables."""
    clips, found, seen = who['clips'], [], {}
    found += [f'{k} is missing' for k in REQUIRED if k not in clips]
    for key,spec in clips.items():
        attack = is_attack(key)
        if key in LOOPS and not spec.get('loop'):
            found.append(f'{key} must loop')
        if key in LATER+(KNEEL,) and spec.get('loop'):
            found.append(f'{key} must not loop')
        if attack and not spec.get('strikes'):
            found.append(f'{key} is an attack without a strike')
        for move in ([key] if attack else [])+list(spec.get('moves',())):
            if move in seen:
                found.append(f'{move} is on both {seen[move]} and {key}')
            seen[move] = key
    for key,moves in who.get('borrow',{}).items():
        if key in clips:
            found.append(f'{key} is both drawn and borrowed')
        for move in moves:
            if move in seen:
                found.append(f'{move} is on both {seen[move]} and {key}')
            seen[move] = key
    return found


def manifest_problems(library):
    """SpriteClips.Problems() of the C#, over a manifest as it is about to be written."""
    found, shown = [], {}
    ids = {c['id']:c for c in library['clips']}
    found += [f'{k} is missing' for k in REQUIRED if k not in ids]
    found += [f'{k} must loop' for k in LOOPS if k in ids and not ids[k].get('loop')]
    found += [f'{k} must not loop' for k in LATER+(KNEEL,) if k in ids and ids[k].get('loop')]
    for clip in library['clips']:
        key, attack = clip['id'], is_attack(clip['id'])
        if attack and not clip.get('strikes'):
            found.append(f'{key} is an attack without a strike')
        travel = clip.get('travel')
        if travel is None or len(travel)!=len(clip['drawings']):
            found.append(f'{key} needs its travel by drawing')
        for move in list(clip.get('moves') or ())+([key] if attack else []):
            if move in shown:
                found.append(f'{move} is on both {shown[move]} and {key}')
            else:
                shown[move] = key
    for loan in library.get('borrowed',()):
        for move in loan['moves']:
            if move in shown:
                found.append(f'{move} is on both {shown[move]} and {loan["id"]}')
            else:
                shown[move] = loan['id']
    if library.get('size',0)<=0:
        found.append('size is missing')
    return found
