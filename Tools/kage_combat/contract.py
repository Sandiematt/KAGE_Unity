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
  WalkBack              a loop: stepping away from the other. A set without it shows Walk
  BackStep Parry PowerUp
  IronGuard
  DropWeapon            the brothers' spar: the bokken is knocked out of his hands, and he goes from Idle to Idle@bare. No blow
  Climb ClimbTop DropThrough PickUp CarryIdle CarryWalk CarryJump ThrowObject ThrowUp ThrowDown
                        Kage's on ledges and with a thing in his hands. They lie in a set of their own, KageClimb
  Hang Perch            loops: still on a chain with one hand free, and at the end of a ledge (the Eaves Stalker)
  KnockOutLoser         a fighter knocked out by one of Kage's finishers, falling onto his back. It holds its last exposure.
                        A set without it falls with Death
  Impaled               a sub-boss driven down onto both knees by the spear or yari Kage leaves in its head. It holds its last exposure.
                        A set without it takes Kneel
  anything else         an attack. Its ID is its own name, or the ID of the game move (MoveDef) it stands for, and
                        it needs a strike
  <clip>@<stance>       the same clip in another stance: Garan with the cleaver in his hands (Idle@storm). The game shows it
                        in place of the plain one while he is in that stance. An attack may have one too: Kage's blows with
                        the sun crescent while the moon is out of his hand (nisshoku.press@sun)
Kage's knockout finishers (FinisherLegCombo, FinisherSpinKick, FinisherKnockoutBlow, FinisherPunchBarrage, FinisherBladeCut, and his weapons'
own: FinisherSpearImpale, FinisherYariPillar, FinisherHammerShatter, FinisherChainExecution) are attacks with strikes like any other: no set has to have them, and the
game plays the next one down, or none, where a set lacks one.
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
FALLS = LATER+(KNEEL,'KnockOutLoser','Impaled')  # never loop
OPTIONAL = ('Crouch','Jump','Roll','WalkBack','Intro','BackStep','Parry','PowerUp','IronGuard','KnockOutLoser','Impaled','DropWeapon','Climb','ClimbTop','DropThrough','PickUp','CarryIdle','CarryWalk','CarryJump','ThrowObject','ThrowUp','ThrowDown','Hang','Perch')

# Where effects take hold of a fighter whose character file has anchors=True, for every drawing. Each field of the manifest holds x and y in cell
# coordinates and 1 when his body hides the point, else 0; the pairs hold his right one, then his left. SpritePoint in SpriteClips.cs names the same.
# load is no part of him: two points on the base of the thing he carries, behind and ahead of its middle, in the drawings with it in his hands (kage_climb.py).
ANCHORS = dict(eyes=('eyes',), hands=('handR','handL'), feet=('footR','footL'), knees=('kneeR','kneeL'), elbows=('elbowR','elbowL'),
               guard=('guard',), scabbard=('scabbard',), chest=('chest',), hips=('hips',), load=('loadBack','loadFront'))

# Where the drawn head's frame is in the picture (x, y), its lean in degrees (counter-clockwise), 1 if something of his is drawn over it and 1 if he faces the
# other way. An image has it when it is drawn without hair: its hair or helmet is gear, laid over it by the game (layers.py).
HEAD_ANCHOR = 'headAnchor'
# Two of Kage's sets keep the hair they were approved with, whatever they inherit from his character file: Raiko no Tachi's and Shiden's yari's.
UNLAYERED = ('KageTachi','KageYari')

# Clips whose sheets were approved before 2026-12-24, when Kage got enter and creep, and the deck began to lever his scabbard flat. render.py --approved
# draws them again without the three.
EARLY = dict(
    Kage=('Roll','AirPunch','Kunai','PowerUp'), KageBare=('Kunai',), KageMizuchi=('Kunai','spear.jab'),
    KageNichirin=('Kunai','nichirin.wheel','spear.jab','spear.kick','spear.poke2'), KageOnikiri=('cleaver.hack2',),
    KageTsubame=('Kunai','twin.crossSlash','twin.fang1','twin.fang4','twin.groundStab','twin.hook','twin.lunge','twin.pushKick','twin.sweep'),
    KageYamigama=('Kunai','chain.airJab','chain.hilt','chain.jab','chain.pushKick','chain.dashHook'), KageIwakudaki=('Kunai','cleaver.hack2'))


def layered(who):
    """Whether a set is drawn bald, with depth sheets and the pose of his joints beside its sheets."""
    return bool(who.get('layers')) and who['id'] not in UNLAYERED


def variant(key, stance):
    return f'{key}@{stance}' if stance else key


def base(key):
    """The clip a stance's version stands in for."""
    return key.split('@')[0]


def stance(key):
    return key.partition('@')[2]


def is_attack(key):
    key = base(key)
    return key not in REQUIRED and key not in LATER and key != KNEEL and key not in OPTIONAL


def incomplete(ids, sub_boss):
    """The clips a set still has to get, from the clip IDs it has. SpriteClips.Missing() of the C#."""
    return [k for k in LATER+((KNEEL,) if sub_boss else ()) if k not in ids]


def cloth_hold(spec):
    """Start exposure, last exposure and first cloth sample of a breathing hold."""
    value, frames = spec['cloth_hold'], spec['frames']
    if not isinstance(value,tuple) or len(value)!=2 or spec.get('loop'):
        return None
    i, sample = value
    if type(i) is not int or not 0<i<len(frames)-1 or type(sample) not in (int,float):
        return None
    if not frames[i-1]<sample<frames[i] or frames[i]!=frames[i+1]:
        return None
    j = i+1
    while j+1<len(frames) and frames[j+1]==frames[i]:
        j += 1
    asked = spec.get('breathe')
    if asked is True or isinstance(asked,list) and any(k in asked for k in range(i,j+1)):
        return i,j,sample


def problems(who):
    """What breaks the contract in a character's clip tables."""
    clips, found, seen = who['clips'], [], {}
    found += [f'{k} is missing' for k in REQUIRED if k not in clips]
    for key,spec in clips.items():
        attack = is_attack(key)
        for field,choices in who.get('switches',{}).items():
            if field not in spec:
                continue
            value = spec[field]
            if isinstance(value,list) and len(value)!=len(spec['frames']):
                found.append(f'{key} needs one {field} value per exposure')
            if any(v not in choices for v in (value if isinstance(value,list) else [value])):
                found.append(f'{key} needs {field} values from {tuple(choices)}')
        if 'cloth_hold' in spec and not cloth_hold(spec):
            found.append(f'{key} needs cloth_hold=(first exposure of a breathing hold, source time between the preceding pose and the hold)')
        if base(key) in LOOPS and not spec.get('loop'):
            found.append(f'{key} must loop')
        if base(key) in FALLS and spec.get('loop'):
            found.append(f'{key} must not loop')
        if attack and not spec.get('strikes'):
            found.append(f'{key} is an attack without a strike')
        if stance(key) and base(key) not in clips:
            found.append(f'{key} is a stance of no clip')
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
    found += [f'{k} must loop' for k in ids if base(k) in LOOPS and not ids[k].get('loop')]
    found += [f'{k} must not loop' for k in ids if base(k) in FALLS and ids[k].get('loop')]
    for clip in library['clips']:
        key, attack = clip['id'], is_attack(clip['id'])
        if attack and not clip.get('strikes'):
            found.append(f'{key} is an attack without a strike')
        if stance(key) and base(key) not in ids:
            found.append(f'{key} is a stance of no clip')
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
