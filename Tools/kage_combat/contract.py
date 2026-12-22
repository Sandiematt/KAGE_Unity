"""The clip contract of every sprite fighter. SpriteClips.cs in the combat sandbox checks the same lists.

  Idle Walk Run         loops
  Block                 brings the guard up. The sandbox holds its last exposure, or loops it when the clip does
  HitRecoil             one stagger
  Death                 the fall. It holds its last exposure
  Crouch Jump Roll      optional, and not attacks: a fighter may have them
  Parry PowerUp
  anything else         an attack. Its ID is its own name, or the ID of the game move (MoveDef) it stands for, and
                        it needs a strike
Any clip may name the game moves its picture suits in moves. A move belongs to one clip only.

In the manifest, Blade_Hilt to Blade_Tip is always the weapon, wherever it is. An unarmed attack (kick, palm, burst)
strikes with the limb, from pivot to contact.
"""
LOOPS = ('Idle','Walk','Run')
REQUIRED = LOOPS+('Block','HitRecoil','Death')
OPTIONAL = ('Crouch','Jump','Roll','Parry','PowerUp')


def is_attack(key):
    return key not in REQUIRED and key not in OPTIONAL


def problems(who):
    """What breaks the contract in a character's clip tables."""
    clips, found, seen = who['clips'], [], {}
    found += [f'{k} is missing' for k in REQUIRED if k not in clips]
    for key,spec in clips.items():
        attack = is_attack(key)
        if key in LOOPS and not spec.get('loop'):
            found.append(f'{key} must loop')
        if attack and not spec.get('strikes'):
            found.append(f'{key} is an attack without a strike')
        for move in ([key] if attack else [])+list(spec.get('moves',())):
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
    if library.get('size',0)<=0:
        found.append('size is missing')
    return found
