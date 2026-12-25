"""Hollow Mimic: every clip but its Idle. It moves on Kage's own takes, because it is the memory of him, and gets each of them wrong in one way:

  Walk        his stride, but the arm goes with the leg of its own side, as in a mirror, and the head stays behind and is fetched after
  Run         his run stood upright, both fists on the hilt of one sword that is not there: the two crescents make the line of his blade
  Jump        his jump with the wrong knee ahead
  Block       his guard with nothing held back for the answer: both crescents crossed before the eyes, and it looks out between them
  Parry       his deflection, a beat late, and then shut like jaws
  HitRecoil   his stagger. The head comes back last, by itself
  BackStep    his slide back, the face left behind where it stood

The carry of the Idle (hollow_mimic.py): the far crescent stands before the eyes, the near one lies low. Walk and the first exposure of Block keep it.
"""
from math import cos, sin, tau
from closeup import inside
from falls import falls
from moves_body import CLIPS as BODY

NEAR, FAR = 14, 72          # how the Idle carries the crescents: the right hand's, the left hand's
SHIELD = 'Pro Sword and Shield Pack/sword and shield '


def arms(ra, rf, la, lf, w=.95, v=None):
    """Both arms aimed in the picture: upper arm and forearm, right then left. Each a number or one per exposure. w and v: how firmly, right and left."""
    v = w if v is None else v
    return dict(RightArm=(ra,w), RightForeArm=(rf,w), LeftArm=(la,v), LeftForeArm=(lf,v))


def walk():
    """Kage's walk, a cycle of 33 frames: his right boot is furthest ahead at 25, the left one at 9."""
    frames = [1,4,7,10,13,16,19,22,25,28,31]
    near = [cos(tau*(f-25)/33) for f in frames]         # 1 with the right leg ahead: the right arm goes with it
    late = [sin(2*tau*(f-14)/33) for f in frames]       # twice a cycle: the head hangs back, and is fetched
    each = lambda a, b, s=near: [round(a+b*v,1) for v in s]
    return dict(source=BODY['Walk']['source'], frames=frames, period=33, loop=True, fps=12, cancel=0,
                blade=each(NEAR,7), off_blade=each(FAR,6),
                bend=dict(Spine=-7, Neck=each(9,6,late)),
                point=arms(each(-112,15), each(-22,10), each(-32,-11), each(24,-7)))


def run():
    """Upright, the knees too high. The right fist is at the hip where Kage's hand is, the left one behind it on the same hilt."""
    return dict(source=BODY['Run']['source'], frames=[2,5,7,10,13,15,18,21], loop=True, cancel=0,
                blade=[18,14,12,16,18,14,12,16], off_blade=[196,193,190,194,196,193,190,194],
                bend=dict(Spine=-17, Neck=10),
                point=arms([-124,-122,-120,-122,-124,-122,-120,-122],[-30,-27,-25,-28,-30,-27,-25,-28],-97,-128))


def jump():
    """Kage's jump, but the near knee leads and the far leg trails. The crescents spread as it leaves the deck and close as it comes down."""
    his = BODY['Jump']['point']
    swap = {a.replace('Left','Right') if 'Left' in a else a.replace('Right','Left'):v for a,v in his.items() if 'Leg' in a}
    return dict(BODY['Jump'], blade=[NEAR,-22,-34,-24,4,20,NEAR], off_blade=[FAR,64,52,56,66,70,FAR],
                bend=dict(Spine=[-4,-2,4,6,2,4,0]),
                point={**swap, **arms([-112,-140,-158,-150,-128,-114,-112],[-24,-60,-84,-70,-36,-22,-24],[-30,-4,10,6,-12,-26,-30],[24,34,40,34,26,18,24],.9)})


def struck(clips):
    """The three falls out of its own carry: the takes begin with the arms of somebody else's stance, and the near crescent would leap to its face."""
    carry = dict(RightArm=-112, RightForeArm=-24, LeftArm=-30, LeftForeArm=24)
    for key, firm in (('Death',[.95,.8,.6,.4,.2]),('Launched',[.95,.8]),('KnockOutLoser',[.95,.85,.7,.55])):
        clip = clips[key]
        point = dict(clip['point'])
        for bone, angle in carry.items():
            angles, weights = point.get(bone,([angle]*len(clip['frames']),[0]*len(clip['frames'])))
            angles, weights = list(angles), list(weights)
            for k,w in enumerate(firm):
                part = 1 if key=='Death' else 1-k/len(firm)
                angles[k], weights[k] = round(angles[k]+(angle-angles[k])*part,1), max(w,weights[k])
            point[bone] = angles, weights
        clip['point'] = point
        clip['bend'] = {**clip['bend'], 'Neck':[-18]+list(clip['bend']['Neck'][1:])}      # the head goes back with the blow, and never nods first
    return clips


CLIPS = {
    'Walk': walk(),
    'Run': run(),
    'Jump': jump(),
    'Crouch': dict(BODY['Crouch'], frames=[1,10,19,28,37,46], period=64, bend=dict(Spine=2),
                   blade=[6,7,9,10,9,7], off_blade=[78,79,81,82,81,79],
                   point=arms(-128,-26,[-22,-22,-21,-20,-21,-22],[34,35,37,38,37,35])),
    'Block': dict(BODY['Block'], moves=[], frames=[1,6,11,16,21], loop=False, fps=15, enter=True,
                  bend=dict(Spine=[0,3,7,9,10],Neck=[0,-2,-4,-5,-6]),
                  blade=[NEAR,34,50,56,57], off_blade=[FAR,98,118,125,126],
                  point=arms([-104,-66,-38,-30,-29],[-6,12,20,22,22],[-30,-34,-37,-38,-38],[24,22,20,20,20])),
    'Parry': dict(source=SHIELD+'block', frames=[1,8,15,16,18,11,6], settle=True, cancel=3, stand=dict(front=24,back=21,reach=.93,flat=True),
                  bend=dict(Spine=[-4,-14,8,11,9,2,0]),
                  blade=[NEAR,-24,30,36,32,22,NEAR], off_blade=[FAR,130,-8,-16,-4,40,FAR],
                  point=arms([-112,-146,-62,-54,-60,-90,-112],[-24,-64,-10,-4,-8,-18,-24],[-30,24,24,20,12,-16,-30],[24,88,40,34,34,28,24])),
    'HitRecoil': dict(source=SHIELD+'impact (3)', frames=[9,11,13,16,19,26], cancel=4, settle=True, fps=15, head='free',
                      bend=dict(Neck=[16,8,-10,-22,2,0]),
                      blade=[-30,-22,-8,4,12,NEAR], off_blade=[116,126,118,98,82,FAR],
                      point=arms([-150,-152,-144,-128,-116,-112],[-70,-74,-60,-40,-26,-24],[10,20,10,-10,-24,-30],[70,80,66,44,30,24],.85)),
    'BackStep': dict(BODY['BackStep'], blade=[NEAR,2,-6,-4,2,8,12,NEAR], off_blade=[FAR,62,54,56,62,66,70,FAR],
                     bend=dict(Spine=[0,10,18,16,10,8,3,0],Neck=[0,-6,-10,-8,-5,-4,-2,0]),
                     point=arms([-112,-122,-134,-132,-126,-120,-114,-112],[-24,-34,-46,-44,-36,-30,-26,-24],[-30,-20,-10,-12,-18,-24,-28,-30],[24,16,8,10,16,20,23,24],.9)),
    'Roll': dict(BODY['Roll'], moves=[], ground=['foot']*2+['body']*6+['foot'], bend=dict(Neck=[0,4,18,40,36,18,4,0,0]),      # its chin on its chest, or the crown of the hood goes into the deck
                
                 blade=[NEAR,-10,-30,-60,-120,-190,-240,-320,-346], off_blade=[FAR,60,40,0,-60,-130,-190,-260,-288],
                 roll=[0,60,180,180,180,180,180,60,0], off_roll=[0,60,180,180,180,180,180,60,0]),      # the backs of the crescents to the deck
    # Straight over backwards and flat on its back, a crescent in each hand (falls.py).
    **struck(falls(blade=(NEAR,4), off_blade=(FAR,176), getup=dict(wake=4), death=dict(dies=84), loser=dict(dies=28))),
}

# ---- the attacks (docs/act2-sprite-moves/hollow_mimic.md). A key is a moment of the clip, in thirtieths of a second (closeup.py): ra rf la lf aim the right and
# left arm, rt rs lt ls the legs, chest and hips say how far they open to the camera. frames has one moment for each exposure. A crescent that goes behind it
# at the height of the hand is turned there by weapon_yaw 180 (off_yaw -180 on the far side), never over the head. ----
MAGIC = 'Pro Magic Pack/Standing '
JAB, CROSS, SLASH = 'Finishers/Quad Punch', 'Unarmed/Cross Punch', 'Standing Melee Attack Horizontal'
LUNGE, RUSH, STRIDE = SHIELD+'slash (5)', SHIELD+'attack (2)', SHIELD+'attack (3)'
KICK, DODGE, DOWN = 'Pro Melee Axe Pack/standing melee attack kick ver. 1', 'Agile/Standing Dodge Backward', 'Pro Melee Axe Pack/standing melee attack downward'
RUN = SHIELD+'run'
CAST, SHOVE, UPPER = 'Great Sword Pack/spell cast', MAGIC+'2H Magic Attack 03', MAGIC+'1H Magic Attack 03'
IDLE = SHIELD+'idle'
RING, BOOT = ('LeftHand',.27), ('RightFoot',.84)
STANDS = dict(src=(IDLE,1), ra=-112, rf=-24, la=-30, lf=24, blade=NEAR, off_blade=FAR, chest=43, hips=50, spine=-6)


def posed(frames, keys, **fields):
    """closeup.py's inside. A key that says nothing of weapon_yaw or off_yaw has that crescent in the plane of the picture."""
    return inside(frames, {t:{'weapon_yaw':0, 'off_yaw':0, **k} for t,k in keys.items()}, **fields)


def tiptoe(clip, heels):
    """Both heels lifted off the deck by these degrees, one for each exposure from the first."""
    up = heels+[0]*(len(clip['frames'])-len(heels))
    return {**clip, 'bend':{**clip['bend'], 'LeftFoot':up, 'RightFoot':up}}


def near_idle(src, **own):
    """The carry of the Idle over another take: how every attack begins and ends."""
    return {**STANDS, 'src':src, **own}


CLIPS.update({
    # Kage's first fist, thrown with the ring of the crescent, from the wrong shoulder. Its other arm goes back as if the sword were in it.
    'mimic.knuckle': posed([0,3,6,7,9,10,14,19,25], {
        0: near_idle((JAB,17)),
        3: dict(src=(JAB,20), ra=-108, rf=-10, la=-10, lf=52, blade=22, off_blade=104, chest=40, hips=40, spine=-9),
        6: dict(src=(JAB,24), ra=-100, rf=2, la=8, lf=68, blade=30, off_blade=122, chest=32, hips=34, spine=-15),
        7: dict(src=(JAB,26), ra=-100, rf=2, la=11, lf=71, blade=30, off_blade=126, chest=31, hips=34, spine=-13),
        9: dict(src=(JAB,31), ra=-138, rf=-154, la=1, lf=8, blade=4, weapon_yaw=180, off_blade=118, chest=74, hips=44, spine=9),
        10: dict(src=(JAB,32), ra=-140, rf=-158, la=2, lf=7, blade=2, weapon_yaw=180, off_blade=121, chest=77, hips=46, spine=11),
        14: dict(src=(JAB,36), ra=-130, rf=-96, la=-24, lf=30, blade=4, weapon_yaw=40, off_blade=104, chest=62, hips=46, spine=4),
        19: near_idle((JAB,42), chest=48, spine=-2),
        25: near_idle((JAB,50))},
        kind='palm', strikes=[4], cancel=7, limb=RING),
    # His front kick, and it is the Mimic that flies: the boot stands on Kage for a moment, and it is off him and away over its own shoulder.
    'mimic.room': posed([0,3,6,7,9,10,13,16,19,23,27,32], {
        0: near_idle((KICK,8)),
        3: dict(src=(KICK,13), ra=-126, rf=-60, la=-14, lf=44, blade=12, weapon_yaw=140, off_blade=84, chest=34, hips=38, spine=2),
        6: dict(src=(KICK,17), ra=-150, rf=-150, la=-6, lf=60, rt=38, rs=-84, blade=8, weapon_yaw=180, off_blade=104, chest=26, hips=26, spine=6),
        7: dict(src=(KICK,18), ra=-152, rf=-154, la=-6, lf=62, rt=46, rs=-78, blade=6, weapon_yaw=180, off_blade=106, chest=26, hips=24, spine=6),
        9: dict(src=(KICK,24), ra=-160, rf=-172, la=14, lf=68, rt=-16, rs=-13, blade=-8, weapon_yaw=180, off_blade=118, chest=30, hips=22, spine=-16),
        10: dict(src=(KICK,25), ra=-160, rf=-174, la=16, lf=70, rt=-15, rs=-9, blade=-10, weapon_yaw=180, off_blade=120, chest=30, hips=22, spine=-18),
        13: dict(src=(DODGE,15), ra=-168, rf=-184, la=6, lf=56, rt=-8, rs=-70, blade=4, weapon_yaw=180, off_blade=104, chest=34, hips=30, spine=-4),
        16: dict(src=(DODGE,18), ra=-160, rf=-150, la=-4, lf=38, blade=10, weapon_yaw=140, off_blade=90, chest=40, hips=36, spine=12),
        19: dict(src=(DODGE,21), ra=-138, rf=-70, la=-12, lf=24, blade=12, weapon_yaw=40, off_blade=74, chest=44, hips=42, spine=18),
        23: dict(src=(DODGE,25), ra=-126, rf=-40, la=-20, lf=16, blade=14, weapon_yaw=8, off_blade=66, chest=44, hips=46, spine=14),
        27: near_idle((DODGE,31), spine=2),
        32: near_idle((DODGE,41))},
        kind='kick', strikes=[4], cancel=9, limb=BOOT, ground=['foot']*6+['body']*2+['foot']*4),
    # Three from Memory: a cut at the neck out of the far hand, his level cut at the belly out of the near one. Then it stands there with nothing in
    # its head, sunk on the back foot, and the last one comes after all: his long lunge, at the ankles.
    'mimic.phrase': posed([0,3,6,8,10,11,14,17,19,20,22,24,26,28,30,32,34,35,39,42,45,48,51,55], {
        0: near_idle((CROSS,20)),
        3: dict(src=(CROSS,28), ra=-112, rf=-18, la=22, lf=62, blade=18, off_blade=104, chest=36, hips=38, spine=-10),
        6: dict(src=(CROSS,33), ra=-110, rf=-14, la=60, lf=74, blade=20, off_blade=132, chest=28, hips=34, spine=-14),
        8: dict(src=(CROSS,37), ra=-112, rf=-20, la=64, lf=79, blade=24, off_blade=138, chest=28, hips=36, spine=-8),
        10: dict(src=(CROSS,45), ra=-150, rf=-160, la=24, lf=-6, blade=12, weapon_yaw=180, off_blade=6, chest=74, hips=46, spine=8),
        11: dict(src=(CROSS,46), ra=-152, rf=-164, la=18, lf=-9, blade=12, weapon_yaw=180, off_blade=1, chest=78, hips=48, spine=10),
        14: dict(src=(SLASH,14), ra=-176, rf=-188, la=-34, lf=-34, blade=16, weapon_yaw=180, off_blade=-30, chest=58, hips=46, spine=4),
        17: dict(src=(SLASH,20), la=-56, lf=-38, blade=14, weapon_yaw=180, off_blade=-20, chest=48, hips=38, spine=-4),
        19: dict(src=(SLASH,29), blade=12, weapon_yaw=0, off_blade=-160, la=-150, lf=-160, chest=-52, hips=-24, spine=4),
        20: dict(src=(SLASH,30), ra=-8, rf=-14, blade=-8, weapon_yaw=0, off_blade=-166, la=-152, lf=-166, chest=-58, hips=-28, spine=6),
        22: dict(src=(SLASH,35), ra=-34, rf=-46, la=-146, lf=-140, blade=-56, off_blade=-150, chest=-44, hips=-14, spine=6),
        24: dict(ra=-110, rf=-90, la=-80, lf=-30, blade=-60, weapon_yaw=140, off_blade=0, chest=10, hips=26, spine=0),
        26: dict(src=(LUNGE,1), ra=-152, rf=-140, la=-34, lf=22, blade=-16, weapon_yaw=180, off_blade=90, chest=32, hips=42, spine=-3, neck=-6),
        28: dict(src=(LUNGE,2), ra=-154, rf=-144, la=-33, lf=24, blade=-14, weapon_yaw=180, off_blade=92, chest=33, hips=42, spine=-4, neck=6),
        30: dict(src=(LUNGE,3), ra=-154, rf=-144, la=-33, lf=24, blade=-14, weapon_yaw=180, off_blade=92, chest=33, hips=42, spine=-4, neck=14),
        32: dict(src=(LUNGE,5), ra=-158, rf=-150, la=-32, lf=24, blade=-12, weapon_yaw=180, off_blade=94, chest=34, hips=42, spine=-5, neck=12),
        34: dict(src=(LUNGE,19), ra=-22, rf=-12, blade=-14, weapon_yaw=0, off_blade=32, off_yaw=-180, la=-150, lf=-150, chest=-34, hips=14, spine=8),
        35: dict(src=(LUNGE,20), ra=-26, rf=-16, blade=-18, off_blade=32, off_yaw=-180, la=-152, lf=-152, chest=-38, hips=12, spine=10),
        39: dict(src=(LUNGE,22), ra=-34, rf=-20, blade=-20, off_blade=36, off_yaw=-180, la=-148, lf=-136, chest=-34, hips=12, spine=12, neck=6),
        42: dict(src=(LUNGE,26), ra=-44, rf=-20, blade=-16, off_blade=44, off_yaw=-110, la=-130, lf=-90, chest=-14, hips=22, spine=10, neck=8),
        45: dict(src=(LUNGE,33), ra=-90, rf=-30, blade=4, off_blade=66, off_yaw=-20, la=-80, lf=-10, chest=30, hips=42, spine=4),
        48: dict(src=(IDLE,13), ra=-108, rf=-30, blade=10, off_blade=80, la=-44, lf=10, chest=43, hips=48, spine=8),
        51: near_idle((IDLE,8), spine=0),
        55: near_idle((IDLE,1))},
        kind='slash', strikes=[4,8,16], cancel=20, blow='both'),
    # Stolen Step, and Stay: his dash. It folds down over its own knee, is there in two strides, and the level cut is the last of them.
    'mimic.step': posed([0,3,5,7,9,11,13,14,17,20,24,28,33,38], {
        0: near_idle((IDLE,1)),
        3: dict(src=(IDLE,4), ra=-140, rf=-120, la=-40, lf=-4, blade=26, weapon_yaw=140, off_blade=30, chest=36, hips=40, spine=20, neck=-12),
        5: dict(src=(IDLE,6), ra=-156, rf=-150, la=-44, lf=-20, blade=-2, weapon_yaw=180, off_blade=10, chest=34, hips=38, spine=30, neck=-20),
        7: dict(src=(RUN,8), ra=-164, rf=-166, la=-50, lf=-30, blade=-6, weapon_yaw=180, off_blade=-4, chest=30, hips=20, spine=12, neck=-12),
        9: dict(src=(RUN,10.4), ra=-168, rf=-172, la=-54, lf=-24, blade=-8, weapon_yaw=180, off_blade=10, chest=36, hips=16, spine=8, neck=-10),
        11: dict(src=(RUN,12), ra=-176, rf=-178, la=-40, lf=-10, blade=-4, weapon_yaw=180, off_blade=30, chest=44, hips=12, spine=2, neck=-6),
        12: dict(src=(RUN,12.6)),        # it slows down into the cut, or the scarf runs over its head
        13: dict(src=(RUSH,18), ra=-2, rf=2, la=-150, lf=-168, blade=6, weapon_yaw=0, off_blade=4, off_yaw=-180, chest=-40, hips=-24, spine=8),
        14: dict(src=(RUSH,19), ra=-7, rf=-6, la=-152, lf=-172, blade=-7, weapon_yaw=0, off_blade=0, off_yaw=-180, chest=-46, hips=-26, spine=10),
        17: dict(src=(RUSH,21), ra=-12, rf=-14, la=-150, lf=-164, blade=-16, off_blade=4, off_yaw=-170, chest=-42, hips=-22, spine=13, neck=4),
        20: dict(src=(RUSH,24), ra=-36, rf=-12, la=-134, lf=-110, blade=-6, off_blade=30, off_yaw=-140, chest=-10, hips=6, spine=11),
        24: dict(src=(RUSH,29), ra=-84, rf=-16, la=-70, lf=0, blade=10, off_blade=70, off_yaw=-20, chest=30, hips=34, spine=4),
        28: near_idle((RUSH,33), spine=2),
        33: near_idle((RUSH,36), spine=-4),
        38: near_idle((RUSH,40))},
        kind='slash', strikes=[6], cancel=11, moves=['mimic.chase'], tie=15, lift=.35),       # it stops dead: the scarf comes past its shoulder, not up over its head
    # Ankle Moon: down on the back knee, the right crescent up behind it like a sting, the left one flat over the deck.
    'mimic.ankle': posed([0,3,6,7,9,10,14,18,23,28], {
        0: near_idle((IDLE,1)),
        3: dict(src=(LUNGE,36), ra=-60, rf=30, la=-70, lf=-60, blade=40, off_blade=-12, off_yaw=-140, chest=30, hips=40, spine=4),
        6: dict(src=(LUNGE,3), ra=-40, rf=36, la=-150, lf=-186, blade=52, off_blade=-4, off_yaw=-180, chest=8, hips=36, spine=0),
        7: dict(src=(LUNGE,4), ra=-44, rf=36, la=-150, lf=-184, blade=56, off_blade=-3, off_yaw=-180, chest=10, hips=36, spine=0),
        9: dict(src=(LUNGE,19), ra=-196, rf=-218, la=-30, lf=-22, blade=112, off_blade=-14, off_yaw=0, chest=80, hips=50, spine=14),
        10: dict(src=(LUNGE,20), ra=-198, rf=-222, la=-34, lf=-26, blade=108, off_blade=-18, chest=82, hips=50, spine=16),
        14: dict(src=(LUNGE,23), ra=-190, rf=-204, la=-46, lf=-20, blade=112, off_blade=-4, chest=74, hips=50, spine=12),
        18: dict(src=(LUNGE,33), ra=-128, rf=-50, la=-50, lf=4, blade=34, off_blade=40, chest=56, hips=48, spine=6),
        23: near_idle((IDLE,8), spine=6),
        28: near_idle((IDLE,1))},
        kind='low', strikes=[4], cancel=7, blow='off'),
    # Two Moons Down: his great overhead cut with a crescent in each hand. It hangs there arched back, far too long, and falls with all of it.
    'mimic.moons': tiptoe(posed([0,2,5,7,9,11,13,14,15,18,21,24,28,32,36,40], {
        0: near_idle((DOWN,7)),
        2: dict(src=(DOWN,10), ra=-76, rf=6, la=-42, lf=26, blade=14, off_blade=50, chest=40, hips=44, spine=14),
        5: dict(src=(DOWN,14), ra=30, rf=44, la=26, lf=62, blade=66, off_blade=80, chest=44, hips=44, spine=-2, lt=-58, ls=-100, rt=-94, rs=-124),
        7: dict(src=(DOWN,17), ra=96, rf=120, la=66, lf=80, blade=148, off_blade=112, chest=46, hips=44, spine=-12, neck=8, lt=-66, ls=-92, rt=-104, rs=-116),
        9: dict(src=(DOWN,19), ra=104, rf=128, la=72, lf=88, blade=158, off_blade=122, chest=46, hips=44, spine=-17, neck=12, lt=-68, ls=-90, rt=-107, rs=-114),
        11: dict(src=(DOWN,20), ra=107, rf=132, la=75, lf=91, blade=163, off_blade=127, chest=46, hips=44, spine=-20, neck=13, lt=-69, ls=-89, rt=-108, rs=-113),
        13: dict(src=(DOWN,22), ra=92, rf=108, la=70, lf=82, blade=122, off_blade=96, chest=46, hips=44, spine=-10, neck=4, lt=-62, ls=-96, rt=-104, rs=-122),
        14: dict(src=(DOWN,26), ra=-24, rf=-16, la=-4, lf=4, blade=-15, off_blade=2, chest=50, hips=42, spine=10),
        15: dict(src=(DOWN,28), ra=-54, rf=-42, la=-34, lf=-22, blade=-46, off_blade=-26, chest=50, hips=42, spine=20),
        18: dict(src=(DOWN,31), ra=-62, rf=-50, la=-42, lf=-32, blade=-52, off_blade=-34, chest=50, hips=42, spine=25, neck=8),
        21: dict(src=(DOWN,34), ra=-64, rf=-52, la=-44, lf=-34, blade=-54, off_blade=-36, chest=50, hips=42, spine=27, neck=12),
        24: dict(src=(DOWN,37), ra=-66, rf=-50, la=-48, lf=-34, blade=-50, off_blade=-34, chest=50, hips=42, spine=26, neck=4),
        28: dict(src=(DOWN,43), ra=-88, rf=-42, la=-56, lf=-20, blade=-26, off_blade=-6, chest=48, hips=44, spine=18, neck=0),
        32: dict(src=(DOWN,50), ra=-104, rf=-30, la=-44, lf=6, blade=0, off_blade=36, chest=44, hips=46, spine=8),
        36: near_idle((DOWN,57), spine=-2),
        40: near_idle((DOWN,63))},
        kind='slash', strikes=[7], cancel=13, blow='both'), [0,0,12,26,30,31,18]),
    # Moon Up: out of a crouch and past its own head, both feet nearly off the deck.
    'mimic.rise': posed([0,3,6,7,9,10,13,17,22,27], {
        0: near_idle((UPPER,1)),
        3: dict(src=(UPPER,11), ra=-140, rf=-110, la=-20, lf=60, blade=-146, off_blade=96, chest=34, hips=38, spine=8),
        6: dict(src=(UPPER,16), ra=-128, rf=-122, la=-10, lf=70, blade=-134, off_blade=104, chest=30, hips=36, spine=10),
        7: dict(src=(UPPER,18), ra=-122, rf=-112, la=-12, lf=70, blade=-128, off_blade=104, chest=30, hips=36, spine=8),
        9: dict(src=(UPPER,28), ra=8, rf=24, la=-140, lf=-160, blade=28, off_blade=190, chest=-58, hips=-20, spine=2),
        10: dict(src=(UPPER,30), ra=30, rf=78, la=-146, lf=-168, blade=76, off_blade=190, chest=-50, hips=-26, spine=-4),
        13: dict(src=(UPPER,34), ra=38, rf=90, la=-146, lf=-170, blade=94, off_blade=186, chest=-46, hips=-24, spine=-8),
        17: dict(src=(UPPER,44), ra=12, rf=58, la=-120, lf=-90, blade=58, off_blade=120, chest=-20, hips=0, spine=-4),
        22: near_idle((UPPER,56), spine=-2),
        27: near_idle((UPPER,66))},
        kind='slash', strikes=[4], cancel=7, ground=['foot']*2+['body']*2+['foot']*6),
    # Yours: Kage's own cut given back twice. One crescent comes down as the other goes up, and they pass each other in front of it like shears.
    'mimic.yours': posed([0,2,4,6,7.5,9,10,14,18,22,27], {
        0: near_idle((SHOVE,1)),
        2: dict(src=(SHOVE,8), ra=-140, rf=-130, la=36, lf=88, blade=-164, off_blade=112, chest=36, hips=42, spine=1),
        4: dict(src=(SHOVE,14), ra=-156, rf=-160, la=72, lf=100, blade=-152, off_blade=142, chest=32, hips=40, spine=5),
        6: dict(src=(SHOVE,18), ra=-160, rf=-166, la=80, lf=108, blade=-148, off_blade=152, chest=30, hips=40, spine=6),
        7.5: dict(src=(SHOVE,24), ra=-150, rf=-150, la=74, lf=100, blade=-140, off_blade=140, chest=32, hips=38, spine=6),
        9: dict(src=(SHOVE,32), ra=0, rf=8, la=-58, lf=-18, blade=10, off_blade=-8, chest=42, hips=36, spine=3),
        10: dict(src=(SHOVE,34.5), ra=8, rf=18, la=-64, lf=-28, blade=20, off_blade=-18, chest=42, hips=36, spine=5),
        14: dict(src=(SHOVE,44), ra=-2, rf=26, la=-64, lf=-42, blade=40, off_blade=-34, chest=42, hips=36, spine=8),
        18: dict(src=(SHOVE,104), ra=-50, rf=10, la=-50, lf=-10, blade=26, off_blade=20, chest=44, hips=42, spine=4),
        22: near_idle((SHOVE,113), spine=0),
        27: near_idle((SHOVE,122))},
        kind='slash', strikes=[5], cancel=8, blow='both'),
})


def throw(rest):
    """The truth and the lie have one beginning, moment for moment: the crescent goes to the sash, the hand to the strap and up beside the brow, where
    the steel or the want of it can be seen, waits there a breath, and lets go on game frame 15 (7.5 here). Both tables take their exposures from these keys, so there is nothing to tell them apart by but the steel."""
    return {**{
        0: near_idle((CAST,1), la=-70, lf=-30, off_blade=-30),
        1.25: dict(src=(CAST,2), ra=-112, rf=-24, la=-122, lf=-126, blade=NEAR, off_blade=-110, chest=44, hips=49, spine=-4),
        2.5: dict(src=(CAST,3), ra=-112, rf=-24, la=-96, lf=84, blade=14, off_blade=-60, chest=44, hips=48, spine=-3),
        5: dict(src=(CAST,5), ra=-112, rf=-18, la=42, lf=82, blade=18, off_blade=-60, chest=36, hips=40, spine=-16, neck=7),
        6.25: dict(src=(CAST,6), ra=-112, rf=-18, la=46, lf=87, blade=18, off_blade=-60, chest=33, hips=40, spine=-19, neck=9),
        7.5: dict(src=(CAST,11), ra=-142, rf=-150, la=8, lf=0, blade=16, weapon_yaw=180, off_blade=-60, chest=70, hips=46, spine=10),
    }, **rest}


# An exposure of the knife lasts 2.5 game frames and one of the lie 1.9375: twice as many as the sheet counts, so that the hand can wait up there.
KNIFE = [0]+[1.25*k for k in range(1,19)]+[24]
LIE = [0]+[.96875*k for k in range(1,17)]+[16.25,18,20,22,24.5,27,29.5,32,34.5,37]

CLIPS.update({
    # Like You Threw. After it the arm stays out there, as if it waited to see what the knife does.
    'mimic.knife': posed(KNIFE, throw({
        10: dict(src=(CAST,14), ra=-146, rf=-156, la=-2, lf=-8, blade=10, weapon_yaw=180, off_blade=-60, chest=78, hips=48, spine=15, neck=2),
        12.5: dict(src=(CAST,18), ra=-144, rf=-150, la=-6, lf=-12, blade=14, weapon_yaw=180, off_blade=-60, chest=76, hips=48, spine=15, neck=8),
        15: dict(src=(CAST,23), ra=-126, rf=-70, la=-60, lf=-40, blade=12, weapon_yaw=40, off_blade=-60, chest=60, hips=48, spine=8, neck=4),
        17.5: dict(src=(CAST,28), ra=-116, rf=-34, la=-108, lf=-84, blade=14, weapon_yaw=12, off_blade=-60, spine=0, chest=46, hips=48),
        20: near_idle((CAST,31), la=-66, lf=-6, off_blade=24, spine=-2),
        24: near_idle((CAST,35))}),
        kind='palm', strikes=[6], cancel=16, limb=RING, moves=['kunai'],
        off_carry=['hand']*2+['back']*14+['hand']*4, kunai=['']*2+['Left']*4+['']*14, kunai_aim=[0,-80,-70,10,26,32]+[0]*14, open_hand=['']*6+['Left']*6+['']*8),
    # Empty Hand. The same throw to the last finger, and nothing comes out of it. It goes in under the guard that went up for the knife.
    'mimic.lie': posed(LIE, throw({
        10: dict(src=(RUN,7), ra=-150, rf=-150, la=-6, lf=-10, blade=-10, weapon_yaw=180, off_blade=-60, chest=60, hips=24, spine=16, neck=-14),
        12: dict(src=(RUN,9.6), ra=-150, rf=-146, la=-40, lf=-20, blade=-26, weapon_yaw=180, off_blade=-60, chest=40, hips=16, spine=26, neck=-22),
        13.4: dict(src=(RUN,10.6)),       # it is down on the front leg before the cut, or the scarf stands up over it
        14: dict(ra=-146, rf=-140, la=-70, lf=-60, blade=-32, weapon_yaw=180, off_blade=-60, chest=28, hips=10, spine=24, neck=-22),
        15.5: dict(src=(STRIDE,24), ra=-28, rf=-16, la=-150, lf=-160, blade=-8, weapon_yaw=0, off_blade=-60, chest=-44, hips=-30, spine=8),
        16.25: dict(src=(STRIDE,25), ra=-32, rf=-18, la=-152, lf=-164, blade=-6, weapon_yaw=0, off_blade=-60, chest=-46, hips=-30, spine=10),
        20: dict(src=(STRIDE,27), ra=-40, rf=-10, la=-150, lf=-160, blade=2, off_blade=-60, chest=-34, hips=-20, spine=12, neck=6),
        24.5: dict(src=(STRIDE,38), ra=-96, rf=-50, la=-120, lf=-84, blade=-4, off_blade=-60, chest=26, hips=30, spine=8, neck=2),
        29.5: near_idle((STRIDE,45), la=-60, lf=2, off_blade=36, spine=4),
        32: near_idle((STRIDE,48), la=-44, lf=12, off_blade=56, spine=0),
        37: near_idle((STRIDE,53))}),
        kind='low', strikes=[16], cancel=22,
        off_carry=['hand']*2+['back']*21+['hand']*4, open_hand=['']*8+['Left']*5+['']*14),
})


def moon():
    """Borrowed Moon, 5 game frames an exposure. The crescent leaves the right hand on exposure 4 (frame 20), stops out there on 10, is called on 13 and is back
    in the hand on 17 (85). While it is away the Mimic has nothing to do but hold up an open hand and look."""
    away = lambda t, yaw=0, **own: dict(dict(src=(IDLE,t), ra=-4, rf=7, la=-108, lf=-18, blade=30, off_blade=12, chest=-14, hips=36, spine=-4), **own)
    keys = {
        0: near_idle((SLASH,9)),
        3: dict(src=(SLASH,12), ra=-150, rf=-150, la=-24, lf=40, blade=20, weapon_yaw=140, off_blade=80, chest=50, hips=48, spine=2),
        5: dict(src=(SLASH,16), la=-16, lf=36, blade=4, weapon_yaw=180, off_blade=78, chest=62, hips=48, spine=-6),
        8: dict(src=(SLASH,20), la=-12, lf=34, blade=10, weapon_yaw=180, off_blade=80, chest=66, hips=46, spine=-11),
        10: dict(src=(SLASH,28), ra=10, rf=16, la=-124, lf=-80, blade=6, weapon_yaw=0, off_blade=10, chest=-38, hips=-10, spine=6),
        13: dict(src=(SLASH,29), ra=6, rf=10, la=-124, lf=-90, blade=0, off_blade=0, chest=-46, hips=-14, spine=9),
        15: dict(src=(SLASH,37), ra=0, rf=10, la=-110, lf=-40, blade=10, off_blade=40, chest=-20, hips=10, spine=4),
        18: away(1, ra=-10, rf=2, la=-114, lf=-34, off_blade=14, chest=8, hips=34, spine=-2),
        20: away(3, neck=2), 23: away(6, neck=8, rf=8), 25: away(9, neck=13, rf=10), 28: away(12, neck=15, rf=10), 30: away(15, neck=13, rf=8),
        33: away(17, ra=-16, rf=10, spine=-6, neck=4, chest=32),
        35: away(18, ra=-96, rf=34, spine=-13, chest=48),
        38: away(19, ra=-88, rf=30, spine=-11, chest=44),
        40: away(20, ra=-30, rf=6, spine=0, chest=14, hips=40),
        43: away(21, ra=-14, rf=6, blade=34, weapon_yaw=0, spine=4, chest=4, hips=36),
        45: dict(src=(IDLE,24), ra=-130, rf=-120, la=-50, lf=40, blade=20, weapon_yaw=140, off_blade=96, chest=42, hips=46, spine=-8),
        48: dict(src=(IDLE,27), ra=-152, rf=-150, la=-44, lf=34, blade=14, weapon_yaw=170, off_blade=88, chest=50, hips=48, spine=-12),
        50: dict(src=(IDLE,29), ra=-128, rf=-70, la=-36, lf=28, blade=14, weapon_yaw=40, off_blade=80, chest=46, hips=50, spine=-8),
        53: near_idle((IDLE,32)),
    }
    return posed([0,3,5,8,10,13,15,18,20,23,25,28,30,33,35,38,40,43,45,48,50,53], keys, kind='slash', strikes=[4,13], cancel=20,
                  limb=('RightHand',.9), carry=['hand']*4+['none']*13+['hand']*5, open_hand=['']*4+['Right']*9+['']*3+['Right']+['']*5)       # it closes to pull


CLIPS['mimic.borrowed'] = moon()
# Cracked Mirror, 5 game frames an exposure: up on frame 8, spent on 31. The two crescents close to one round glass before its face, and it looks out of it as Kage
# would. When nothing comes the glass falls apart in its hands.
CLIPS['mimic.mirror'] = posed([0,3,5,8,10,13,15,18,20,24], {
    0: near_idle((IDLE,1), roll=0),
    3: dict(src=(IDLE,4), ra=-30, rf=2, la=-38, lf=8, blade=90, off_blade=82, roll=150, chest=40, hips=52, spine=-2, neck=2),
    5: dict(src=(IDLE,6), ra=-14, rf=5, la=-34, lf=5, blade=87, off_blade=84, roll=180, chest=40, hips=54, spine=-6, neck=2),
    8: dict(src=(IDLE,9), ra=-14, rf=6, la=-34, lf=6, blade=87, off_blade=84, roll=180, chest=40, hips=54, spine=-6, neck=1),
    13: dict(src=(IDLE,14), ra=-13, rf=7, la=-33, lf=7, blade=87, off_blade=84, roll=180, chest=40, hips=54, spine=-5, neck=-3),
    15: dict(src=(IDLE,17), ra=-58, rf=-20, la=-44, lf=2, blade=24, off_blade=26, roll=120, chest=42, hips=50, spine=8, neck=8),
    18: dict(src=(IDLE,20), ra=-72, rf=-50, la=-40, lf=-18, blade=-62, off_blade=-36, roll=40, chest=46, hips=50, spine=12, neck=20),
    20: dict(src=(IDLE,22), ra=-78, rf=-48, la=-42, lf=-14, blade=-54, off_blade=-22, roll=20, chest=46, hips=50, spine=8, neck=0),
    24: near_idle((IDLE,26), roll=0)},
    kind='slash', strikes=[1], cancel=7, blow='both')
