"""Phase II, The Crimson Orbit, and the four moves shared with Phase III (stance='demon').

Contract: docs/act2-sprite-moves/akari.md. The rings in the air are drawn by the game; here she is a martial
artist whose hips, feet and ringed forearms lead them — wide low stances, whole circles of the body, hard stops.
"""
from characters.akari_states import pose, aim, track, LOW, CHEEK

SHIELD_IDLE = 'Pro Sword and Shield Pack/sword and shield idle'
ESQUIVA = 'Capoeira/esquiva 1'
CHAPA = 'Capoeira/chapa-giratoria'
BENCAO = 'Capoeira/bencao'
BACKFLIP = 'akari:Backflip'
HOOK = 'Unarmed/Hook Punch'
COMBO = 'Unarmed/Combo Punch'
ROUNDHOUSE = 'Unarmed/Roundhouse Kick'
MAGIC_1H_1 = 'akari:Standing 1H Magic Attack 01'
MAGIC_1H_3 = 'akari:Standing 1H Magic Attack 03'
MAGIC_2H_1 = 'akari:Standing 2H Magic Attack 01'
MAGIC_2H_4 = 'akari:Standing 2H Magic Attack 04'
FLYING = 'akari:Flying Kick'


def _seq(src, take):
    """Monotonic splice times over source frames so cloth runs forward and return poses never collide."""
    return [(i * 2, src, f) for i, f in enumerate(take)], list(range(0, 2 * len(take), 2))


def _demon(clip):
    """The same move in Phase III: bare wrists and the Hannya mask, entering and settling in Idle@demon."""
    out = dict(clip, stance='demon')
    out.pop('rings', None)
    out.pop('off_rings', None)
    return out


# 1. Sakura Reversal (60f, no blows; counter 6-36, open 24).
# Begins in Idle's wide stance, steps straight into the low bow by frame 6 (exp 2) and holds to frame 36 (exp 12),
# then rises back into the stance with feet staying planted. Both palms stay low and ahead so face/mask stay clear.
def sakura_reversal():
    n = 20
    # 20 exposures = 3f each: exp 0 is f0 (Idle), exp 2 is f6 (hold start), exp 12 is f36 (hold end).
    # Skip esquiva f1..23 completely so the hips never drop to the deck or flip the skirt lining into a disc.
    keys = [
        (0, SHIELD_IDLE, 1),
        (2, ESQUIVA, 26),
        (4, ESQUIVA, 28), (6, ESQUIVA, 30), (8, ESQUIVA, 32), (10, ESQUIVA, 34),
        (12, ESQUIVA, 36), (14, ESQUIVA, 38), (16, ESQUIVA, 40), (18, ESQUIVA, 42),
        (20, ESQUIVA, 43), (22, ESQUIVA, 41), (24, ESQUIVA, 39),
        (26, ESQUIVA, 35), (28, ESQUIVA, 31), (30, ESQUIVA, 27),
        (32, SHIELD_IDLE, 1), (34, SHIELD_IDLE, 1), (36, SHIELD_IDLE, 1), (38, SHIELD_IDLE, 1),
    ]
    frames = [i * 2 for i in range(n)]
    hands = ['fist', 'palm'] + ['palm'] * 12 + ['fist'] * 6
    worn = [3, 2] + [2] * 12 + [3] * 6
    return pose(
        keys, frames,
        stance='crimson', kind='none', strikes=[2], cancel=17,
        limb=[('LeftHand', 0.5), ('RightHand', 0.5)],
        rings=worn, off_rings=worn, right=hands, left=hands,
        stance_yaw={0: 50, 1: 44, 2: 38, 12: 38, 15: 44, 19: 50},
        chest_yaw={0: 43, 1: 36, 2: 30, 12: 30, 15: 37, 19: 43},
        stand=dict(
            front=track(n, {0: 23, 1: 27, 2: 30, 12: 30, 16: 26, 19: 23}),
            back=track(n, {0: 23, 1: 26, 2: 29, 12: 29, 16: 26, 19: 23}),
            reach=track(n, {0: .985, 1: .955, 2: .935, 7: .93, 12: .935, 16: .96, 19: .985}),
            sway=track(n, {0: 0, 1: 2, 2: 4, 12: 4, 16: 2, 19: 0}),
            flat=True,
        ),
        bend=dict(Spine=track(n, {0: -6, 1: 4, 2: 10, 7: 12, 12: 10, 16: 0, 19: -6})),
        wind={0: .18, 2: .40, 12: .38, 16: .24, 19: .18},
        point=aim(
            n,
            # Both palms pushed well forward and below chin height so face, Hannya mask, horns and eyes stay completely free.
            {0: LOW, 1: (-98, -42), 2: (-66, -18), 7: (-64, -14), 12: (-66, -18), 16: (-112, -52), 19: LOW},
            {0: CHEEK, 1: (-46, 4), 2: (-38, -8), 7: (-36, -6), 12: (-38, -8), 16: (-50, 12), 19: CHEEK},
            LeftShoulder=({0: -34, 2: -24, 12: -24, 19: -34}, .65),
        ),
    )


# 2. Sakura Reversal, the heel (46f, blow 18-23 Unblockable front heel, 1.30m ahead, 1.12m up; behind him on 8).
# Explosive spinning back-side kick: enters from Idle's wide stance, spins through the waist, lands back in Idle.
def sakura_reversal_answer():
    n = 13
    keys = [
        (0, SHIELD_IDLE, 1),
        (2, CHAPA, 48), (4, CHAPA, 53), (6, CHAPA, 59), (8, CHAPA, 64),
        (10, CHAPA, 68), (12, CHAPA, 71), (14, CHAPA, 75), (16, CHAPA, 79),
        (18, CHAPA, 83), (20, CHAPA, 86), (22, SHIELD_IDLE, 1), (24, SHIELD_IDLE, 1),
    ]
    frames = [i * 2 for i in range(n)]
    kick = {3: 0., 4: .9, 5: .985, 6: .985, 7: .95, 8: .7, 9: 0.}
    plant = {3: 0., 4: .65, 5: .96, 6: .96, 7: .75, 9: 0.}
    return pose(
        keys, frames,
        stance='crimson', kind='kick', strikes=[5], cancel=10,
        limb=('LeftFoot', 0.84),
        stance_yaw={0: 50, 1: 95, 2: 185, 3: 270, 4: 335, 5: 375, 6: 378, 8: 392, 10: 404, 12: 410},
        chest_yaw={0: 43, 1: 88, 2: 175, 3: 262, 4: 330, 5: 372, 6: 375, 8: 390, 10: 400, 12: 403},
        head_yaw={0: 2, 1: 14, 2: 110, 3: 300, 4: 358, 5: 362, 6: 362, 12: 362},
        bend=dict(
            Spine=track(n, {0: -6, 2: 4, 3: 0, 7: 0, 10: -6, 12: -6}),
            Neck=track(n, {0: 0, 12: 0}),
        ),
        wind={0: .18, 1: .05, 3: 0., 4: .2, 5: .5, 6: .5, 9: .3, 12: .18},
        point=aim(
            n,
            {0: LOW, 2: (-118, -82), 4: (-148, -120), 5: (-166, -158), 6: (-168, -162), 9: (-150, -108), 12: LOW},
            {0: CHEEK, 2: (-58, -6), 4: (-88, -32), 5: (-102, -38), 6: (-104, -40), 9: (-74, 8), 12: CHEEK},
            Spine=({3: 92, 4: 101, 5: 110, 6: 111, 7: 103, 9: 94}, {3: 0., 4: .9, 5: .96, 6: .96, 7: .9, 9: 0.}),
            # Eyes level over the lean, and the standing boot turned away from him, flat: that is what lets the hip through.
            Head=({3: 92, 4: 90, 5: 90, 6: 90, 7: 91, 9: 92}, {3: 0., 4: .95, 5: 1., 6: 1., 7: 1., 8: .8, 9: 0.}),
            LeftUpLeg=({4: 4, 5: -21, 6: -22, 7: -8, 8: -24}, kick),
            LeftLeg=({4: -78, 5: -24, 6: -26, 7: -80, 8: -96}, kick),
            LeftFoot=({4: -46, 5: -6, 6: -8, 7: -46, 8: -50}, kick),
            RightUpLeg=({4: -92, 5: -98, 6: -98, 7: -92}, plant),
            RightLeg=({4: -96, 5: -102, 6: -102, 7: -96}, plant),
            RightFoot=({4: -138, 5: -138, 6: -138, 7: -138}, plant),
        ),
    )


# 3. Ring Repulse (44f, blow 16-20 Unblockable rear heel, 1.24m ahead, 1.04m up; armoured 0-16).
# Heavy martial push-kick with rear foot, leaning back on the front boot as a Crimson shock ring blasts out.
def ring_repulse():
    n = 14
    src, frames = _seq(BENCAO, [8, 10, 12, 14, 16, 19, 21, 24, 27, 30, 33, 36, 39, 41])
    src[0] = (0, SHIELD_IDLE, 1)
    ext = {3: 0., 4: .75, 5: .99, 6: .99, 7: .85, 9: .45, 11: 0.}
    return pose(
        src, frames,
        stance='crimson', kind='kick', strikes=[5], cancel=11,
        limb=('RightFoot', 0.84),
        stance_yaw={0: 50, 3: 42, 5: 28, 6: 26, 9: 40, 13: 50},
        chest_yaw={0: 43, 3: 36, 5: 24, 6: 22, 9: 34, 13: 43},
        bend=dict(Spine=track(n, {0: -6, 3: -4, 5: -10, 6: -12, 8: -8, 11: -6, 13: -6})),
        wind={0: .18, 3: .36, 5: .82, 6: .76, 9: .34, 13: .18},
        point=aim(
            n,
            {0: LOW, 3: (-122, -62), 5: (-168, -152), 6: (-172, -158), 9: (-152, -112), 13: LOW},
            {0: CHEEK, 3: (-52, 24), 5: (-34, 42), 6: (-32, 44), 9: (-48, 30), 13: CHEEK},
            RightUpLeg=({4: 8, 5: -14, 6: -16, 7: -28, 9: -48}, ext),
            RightLeg=({4: -82, 5: -22, 6: -24, 7: -56, 9: -92}, ext),
            RightFoot=({4: -60, 5: -18, 6: -20, 7: -42, 9: -54}, ext),
            LeftFoot=(-42, .90),
        ),
    )


# How far over the deck, in mm, her lowest point is on each exposure off it: with the game's own leap it gives her hips one clean arc.
FLIP_GROUND = ['foot'] * 2 + ['body', 0, 29, 41, 23, 12, -12, 0, 0] + ['foot'] * 11
VAULT_GROUND = ['foot'] * 2 + [0, 5, -6, 2, 3, 6, 5, 2, 4, 0] + ['foot'] * 2


# 4. Backflip Ring Volley (66f, no blows; travel -2.80 on 5-33, invuln 6-34, throws on 38 Gold, 44 Gold, 50 Pink).
# Three frames to an exposure. Off the deck on exp 2, round over her head in nine drawings that follow the take evenly,
# down on 11, then three alternating hip-snapped throws on 12, 14 and 16. The game gives the height: the boots stay at the deck here.
def backflip_volley():
    flip = [27, 33, 38, 42, 46, 49, 52, 56, 60, 65, 72]
    keys = [(0, SHIELD_IDLE, 1)] + [(2 * i + 2, BACKFLIP, f) for i, f in enumerate(flip)] + [
        (24, HOOK, 24), (26, HOOK, 30), (28, HOOK, 38), (30, HOOK, 32), (32, HOOK, 40),
        (34, HOOK, 42), (36, HOOK, 47), (38, HOOK, 54), (40, SHIELD_IDLE, 1), (42, SHIELD_IDLE, 1),
    ]
    frames = [2 * i for i in range(22)]
    n = len(frames)
    # Throws on exp 12 (front Gold), exp 14 (rear Gold), exp 16 (front Pink).
    off_rings = [3] * 12 + [2, 2, 2, 2, 1, 1, 1, 2, 3, 3]
    rings = [3] * 14 + [2] * 5 + [3] * 3
    left_hand = ['fist'] * 12 + ['palm', 'palm', 'fist', 'fist', 'palm', 'palm'] + ['fist'] * 4
    right_hand = ['fist'] * 14 + ['palm', 'palm'] + ['fist'] * 6
    return pose(
        keys, frames,
        stance='crimson', kind='burst', strikes=[12, 14, 16], cancel=19,
        limbs=[('LeftHand', 0.5)] * 14 + [('RightHand', 0.5)] * 2 + [('LeftHand', 0.5)] * 6,
        rings=rings, off_rings=off_rings, left=left_hand, right=right_hand,
        head_yaw=2,
        ground=FLIP_GROUND,
        stance_yaw={0: 50, 11: 40, 12: 36, 13: 54, 14: 20, 15: 24, 16: 64, 17: 60, 21: 50},
        chest_yaw={0: 43, 11: 34, 12: 28, 13: 52, 14: 6, 15: 12, 16: 70, 17: 64, 21: 43},
        bend=dict(Spine=track(n, {0: -6, 1: 6, 2: 0, 10: 0, 12: 14, 13: 10, 14: 14, 16: 12, 19: -2, 21: -6})),
        wind={0: .18, 2: .1, 4: -.12, 8: -.12, 11: .2, 12: .4, 14: .46, 16: .5, 21: .18},
        point=aim(
            n,
            {0: LOW, 1: (-150, -110), 10: (-130, -84), 11: (-134, -90), 12: (-156, -138), 13: (-128, 10), 14: (-26, -16),
             15: (-42, 0), 16: (-154, -134), 17: (-152, -130), 21: LOW},
            {0: CHEEK, 1: (-70, 0), 10: (-58, 10), 11: (-44, 22), 12: (-30, -20), 13: (-34, 0), 14: (-96, -24),
             15: (-62, 20), 16: (-32, -22), 17: (-34, -20), 21: CHEEK},
            weight={0: .95, 1: .5, 2: 0., 9: 0., 11: .9, 12: .96, 21: .95},
        ),
    )


# 5. Gold Ring Whip (50f, blow 1: 16-19 Mid front fist 1.10, 1.34; blow 2: 28-32 High rear fist 1.14, 1.42).
# Two fierce hip-driven martial lashes that whip the 4 orbiting rings 3.8m ahead: level, then slanting down.
def gold_whip():
    n = 16
    src, frames = _seq(COMBO, [36, 39, 42, 45, 48, 51, 53, 58, 64, 71, 74, 77, 80, 82, 84, 84])
    return pose(
        src, frames,
        stance='crimson', kind='slash', strikes=[5, 9], cancel=13,
        limbs=[('LeftHand', 0.5)] * 8 + [('RightHand', 0.5)] * 8,
        stance_yaw={0: 50, 3: 24, 5: 66, 6: 70, 8: 64, 9: -28, 10: -32, 13: 22, 15: 50},
        chest_yaw={0: 43, 3: 16, 5: 74, 6: 78, 8: 68, 9: -46, 10: -50, 13: 16, 15: 43},
        stand=dict(
            front=track(n, {0: 23, 4: 27, 5: 32, 6: 32, 8: 27, 9: 32, 10: 32, 13: 26, 15: 23}),
            back=track(n, {0: 23, 4: 25, 5: 26, 6: 26, 8: 26, 9: 26, 10: 26, 13: 25, 15: 23}),
            reach=track(n, {0: .985, 5: .94, 6: .94, 8: .96, 9: .93, 10: .93, 15: .985}),
            sway=track(n, {0: 0, 4: 2, 5: 6, 6: 6, 8: 2, 9: 7, 10: 7, 13: 2, 15: 0}),
            flat=True,
        ),
        bend=dict(Spine=track(n, {0: -6, 3: -8, 5: 22, 6: 24, 8: -2, 9: 22, 10: 24, 13: 4, 15: -6})),
        wind={0: .18, 4: .36, 5: .82, 6: .72, 8: .42, 9: .88, 10: .78, 13: .32, 15: .18},
        point=aim(
            n,
            {0: LOW, 3: (-128, -58), 5: (-158, -138), 6: (-162, -142), 8: (-128, 32),
             9: (-14, -10), 10: (-18, -14), 12: (-58, -36), 14: (-112, -58), 15: LOW},
            {0: CHEEK, 3: (-76, -12), 4: (-42, 18), 5: (-18, -14), 6: (-20, -16), 8: (-78, -28),
             9: (-142, -110), 10: (-146, -114), 12: (-108, -42), 15: CHEEK},
            LeftShoulder=({0: -34, 3: -44, 5: 6, 6: 4, 9: -48, 15: -34}, .85),
            RightShoulder=({0: -130, 5: -158, 8: -110, 9: 10, 10: 6, 15: -130}, {0: 0., 7: 0., 9: .85, 10: .85, 13: 0.}),
        ),
    )


# 6. Returning Orbit (46f, no blows; Pink rings leave on 18 Mid and 28 High; she does not wait for them).
# Two snappy hip-turned throws: front (left) hand whips out level on exp 5, rear (right) whips high on exp 8.
def returning_orbit():
    n = 14
    keys = [
        (0, HOOK, 24), (4, HOOK, 29), (6, HOOK, 36), (8, HOOK, 38),
        (10, HOOK, 26), (12, HOOK, 34), (14, HOOK, 38), (18, HOOK, 48), (22, HOOK, 60),
    ]
    frames = [0, 2, 3.5, 5, 6, 7, 8.5, 10, 12, 13.5, 15, 17, 19.5, 22]
    off_rings = [3] * 5 + [2] * 8 + [3]
    rings = [3] * 8 + [2] * 5 + [3]
    left_hand = ['fist'] * 5 + ['palm', 'palm'] + ['fist'] * 7
    right_hand = ['fist'] * 8 + ['palm', 'palm'] + ['fist'] * 4
    return pose(
        keys, frames,
        stance='crimson', kind='burst', strikes=[5, 8], cancel=11,
        limbs=[('LeftHand', 0.5)] * 7 + [('RightHand', 0.5)] * 7,
        rings=rings, off_rings=off_rings, left=left_hand, right=right_hand,
        stance_yaw={0: 50, 3: 24, 5: 68, 6: 70, 7: 56, 8: -24, 9: -28, 11: 22, 13: 50},
        chest_yaw={0: 43, 3: 14, 5: 76, 6: 78, 7: 58, 8: -44, 9: -48, 11: 18, 13: 43},
        stand=dict(
            front=track(n, {0: 23, 5: 30, 6: 30, 8: 30, 9: 30, 13: 23}),
            back=track(n, {0: 23, 5: 25, 6: 25, 8: 25, 9: 25, 13: 23}),
            reach=track(n, {0: .985, 5: .95, 8: .94, 13: .985}),
            sway=track(n, {0: 0, 5: 5, 6: 5, 8: 5, 9: 5, 13: 0}),
            flat=True,
        ),
        bend=dict(Spine=track(n, {0: -6, 3: -8, 5: 14, 6: 16, 8: 12, 9: 14, 13: -6})),
        wind={0: .18, 5: .74, 6: .64, 8: .82, 9: .70, 13: .18},
        point=aim(
            n,
            {0: LOW, 3: (-130, -64), 5: (-160, -142), 6: (-162, -146), 7: (-118, 22),
             8: (-6, 4), 9: (-10, 0), 11: (-74, -44), 13: LOW},
            {0: CHEEK, 3: (-80, -18), 5: (-8, -4), 6: (-12, -8), 7: (-68, -10),
             8: (-142, -110), 9: (-146, -116), 11: (-92, -18), 13: CHEEK},
            LeftShoulder=({0: -34, 5: 6, 6: 4, 8: -44, 13: -34}, .8),
            RightShoulder=({0: -130, 5: -156, 8: 10, 9: 6, 13: -130}, {0: 0., 7: 0., 8: .8, 9: .8, 12: 0.}),
        ),
    )


# 7. Crimson Sweep Wave (50f, no blows; on 22 a wave of rings runs along the deck).
# Hard martial roundhouse kick sweeping low-to-mid on exp 6-7 to drive the crimson wave down the floor.
def crimson_wave():
    n = 15
    frames = [18, 20, 22, 24, 27, 30, 34, 36, 39, 43, 47, 51, 55, 58, 60]
    rings = [3] * 6 + [2] * 5 + [3] * 4
    kick = {4: 0., 5: .65, 6: .96, 7: .96, 8: .65, 10: 0.}
    return pose(
        ROUNDHOUSE, frames,
        stance='crimson', kind='kick', strikes=[6], cancel=12,
        limb=('RightFoot', 0.84),
        rings=rings,
        stance_yaw={0: 50, 3: 32, 6: -16, 7: -22, 9: 18, 12: 42, 14: 50},
        chest_yaw={0: 43, 3: 26, 6: -28, 7: -32, 9: 14, 12: 38, 14: 43},
        bend=dict(Spine=track(n, {0: -6, 4: -4, 6: -14, 7: -16, 9: 4, 12: -4, 14: -6})),
        wind={0: .18, 4: .42, 6: .90, 7: .84, 10: .36, 14: .18},
        point=aim(
            n,
            {0: LOW, 4: (-128, -72), 6: (-158, -142), 7: (-162, -148), 10: (-144, -92), 14: LOW},
            {0: CHEEK, 4: (-42, 28), 6: (-28, 46), 7: (-32, 42), 10: (-50, 24), 14: CHEEK},
            RightUpLeg=({5: -8, 6: -12, 7: -18, 8: -42}, kick),
            RightLeg=({5: -62, 6: -14, 7: -22, 8: -86}, kick),
            RightFoot=({5: -54, 6: -18, 7: -26, 8: -60}, kick),
            LeftFoot=(-42, .85),
        ),
    )


# 8. Suspended Snare (38f, no blows; on 18 two Purple rings hang in the air).
# Fast, crisp martial palm-snap that plants two Purple rings in Kage's approach lane (off_rings 3->1).
def purple_snare():
    n = 12
    src, frames = _seq(MAGIC_1H_1, [10, 13, 16, 19, 22, 26, 29, 31, 33, 34, 24, 14])
    off_rings = [3] * 5 + [1] * 5 + [3, 3]
    left_hand = ['fist'] * 4 + ['palm'] * 5 + ['fist'] * 3
    return pose(
        src, frames,
        stance='crimson', kind='burst', strikes=[5], cancel=9,
        limb=('LeftHand', 0.5),
        off_rings=off_rings, left=left_hand,
        stance_yaw={0: 50, 3: 30, 5: 64, 6: 68, 9: 56, 11: 50},
        chest_yaw={0: 43, 3: 22, 5: 72, 6: 74, 9: 54, 11: 43},
        stand=dict(
            front=track(n, {0: 23, 3: 25, 5: 29, 6: 29, 11: 23}),
            back=track(n, {0: 23, 3: 25, 5: 28, 6: 28, 11: 23}),
            reach=track(n, {0: .985, 5: .94, 6: .94, 11: .985}),
            flat=True,
        ),
        bend=dict(Spine=track(n, {0: -6, 3: -8, 5: 12, 6: 14, 9: 2, 11: -6})),
        wind={0: .18, 5: .72, 6: .64, 9: .28, 11: .18},
        point=aim(
            n,
            {0: LOW, 3: (-128, -60), 5: (-158, -140), 6: (-160, -142), 9: (-144, -92), 11: LOW},
            {0: CHEEK, 3: (-78, -6), 4: (-42, 18), 5: (-8, -2), 6: (-10, -4), 8: (-24, 12), 11: CHEEK},
            LeftShoulder=({0: -34, 5: 4, 6: 4, 11: -34}, .8),
        ),
    )


# 9. Sky-Step Vault (48f, blow 24-30 Overhead front heel, 0.95m ahead, 0.70m up; ring steps on 10 & 16, apex on 20).
# She runs up the two rings: rear boot down on the first (exp 3) and pushed out straight, front boot down on the second (exp 5) and
# pushed out, the rear knee through. Then the front heel stamps down on him (exp 7), throws her off, and she tucks over him and lands low.
def sky_step_vault():
    n = 14
    keys = [
        (0, SHIELD_IDLE, 1), (2, FLYING, 3), (4, FLYING, 5), (6, FLYING, 8),
        (8, FLYING, 10), (10, FLYING, 12), (12, FLYING, 14),
        (14, FLYING, 16), (16, FLYING, 18), (18, FLYING, 20),
        (20, FLYING, 25), (22, FLYING, 31), (24, FLYING, 36), (26, SHIELD_IDLE, 1),
    ]
    frames = [i * 2 for i in range(n)]
    rings = [3, 3, 2, 2, 2, 2, 2, 2, 2, 2, 3, 3, 3, 3]
    off_rings = [3, 3, 3, 3, 2, 2, 2, 2, 2, 2, 3, 3, 3, 3]
    trunk = {0: 0., 1: .5, 2: .95, 11: .95, 12: .5, 13: 0.}
    return pose(
        keys, frames,
        stance='crimson', kind='kick', strikes=[7], cancel=11,
        limb=('LeftFoot', 0.84),
        rings=rings, off_rings=off_rings,
        ground=VAULT_GROUND,
        stance_yaw={0: 50, 2: 30, 3: 12, 4: 24, 5: 40, 6: 20, 7: 38, 8: 42, 10: 34, 13: 50},
        chest_yaw={0: 43, 2: 34, 3: 46, 4: 30, 5: 14, 6: 34, 7: 24, 8: 26, 10: 32, 13: 43},
        bend=dict(Spine=track(n, {0: -6, 1: 6, 2: 0, 11: 0, 13: -6})),
        wind={0: .18, 2: .4, 4: .6, 7: .6, 10: .5, 13: .18},
        point=aim(
            n,
            # The arms run with the legs, open as she stamps, and come in over the top.
            {0: LOW, 1: (-138, -60), 2: (-150, -80), 3: (-160, -92), 4: (-104, -10), 5: (-46, 36), 6: (-108, -22), 7: (-172, -152),
             8: (-176, -160), 9: (-160, -128), 10: (-138, -76), 11: (-146, -92), 13: LOW},
            {0: CHEEK, 1: (-60, 30), 2: (-48, 40), 3: (-26, 60), 4: (-66, 22), 5: (-124, -44), 6: (-78, 10), 7: (-20, 26),
             8: (-6, 34), 9: (-18, 40), 10: (-44, 30), 13: CHEEK},
            Spine=({0: 96, 1: 74, 2: 72, 3: 74, 5: 80, 6: 92, 7: 96, 8: 92, 9: 88, 10: 74, 11: 72, 12: 80, 13: 96}, trunk),
            LeftUpLeg=({0: -40, 1: -30, 2: -92, 3: -112, 4: -30, 5: 4, 6: -78, 7: -46, 8: -42, 9: -62, 10: -8, 11: -34, 12: -36, 13: -40}, .985),
            LeftLeg=({0: -88, 1: -106, 2: -128, 3: -172, 4: -118, 5: -98, 6: -98, 7: -58, 8: -72, 9: -80, 10: -104, 11: -96, 12: -108, 13: -88}, .985),
            LeftFoot=({0: -42, 1: -44, 2: -84, 3: -122, 4: -74, 5: -44, 6: -76, 7: -18, 8: -28, 9: -58, 10: -70, 11: -48, 12: -42, 13: -42}, .985),
            RightUpLeg=({0: -106, 1: -104, 2: -44, 3: -6, 4: -72, 5: -110, 6: -58, 7: -76, 8: -84, 9: -70, 10: -34, 11: -92, 12: -108, 13: -106}, .985),
            RightLeg=({0: -134, 1: -148, 2: -128, 3: -104, 4: -94, 5: -150, 6: -146, 7: -156, 8: -158, 9: -150, 10: -128, 11: -138, 12: -148, 13: -134}, .985),
            RightFoot=({0: -42, 1: -48, 2: -80, 3: -44, 4: -70, 5: -112, 6: -112, 7: -118, 8: -120, 9: -112, 10: -92, 11: -72, 12: -44, 13: -42}, .985),
        ),
    )


# 10. Chain of Five (84f, 3 blows: 22-26 High front fist 1.02, 1.50; 40-44 Low rear fist 0.95, 0.50;
# 62-67 Overhead both fists 1.05, 1.00). Whole circles of the body in wide low stances leading five strung rings.
def chain_of_five():
    n = 26
    src, frames = _seq(MAGIC_2H_4, [
        14, 17, 20, 23, 26, 29,
        32, 34,
        38, 42, 46, 50,
        54, 56,
        59, 62, 65, 68, 71,
        74, 76,
        78, 79, 77, 74, 70,
    ])
    off_rings = [3] * 5 + [2] * 6 + [3] * 7 + [2] * 5 + [3] * 3
    rings = [3] * 11 + [2] * 12 + [3] * 3
    return pose(
        src, frames,
        stance='crimson', kind='slash', strikes=[6, 12, 19], cancel=22,
        limbs=[('LeftHand', 0.5)] * 10 + [('RightHand', 0.5)] * 7 + [[('LeftHand', 0.5), ('RightHand', 0.5)]] * 9,
        rings=rings, off_rings=off_rings,
        stance_yaw={
            0: 50, 3: 24, 5: 42, 6: 64, 7: 68,
            9: 50, 11: 18, 12: -14, 13: -18,
            15: 14, 17: 44, 19: 34, 20: 30, 23: 44, 25: 50,
        },
        chest_yaw={
            0: 43, 3: 16, 5: 40, 6: 70, 7: 74,
            9: 50, 11: 10, 12: -24, 13: -28,
            15: 10, 17: 46, 19: 28, 20: 24, 23: 40, 25: 43,
        },
        stand=dict(
            front=track(n, {0: 23, 5: 29, 6: 33, 7: 33, 10: 31, 12: 33, 13: 33, 17: 27, 19: 34, 20: 34, 23: 27, 25: 23}),
            back=track(n, {0: 23, 5: 25, 6: 26, 7: 26, 10: 27, 12: 28, 13: 28, 17: 26, 19: 27, 20: 27, 23: 25, 25: 23}),
            reach=track(n, {0: .985, 4: .95, 6: .94, 7: .94, 11: .92, 12: .92, 13: .92, 17: .96, 19: .93, 20: .93, 23: .96, 25: .985}),
            sway=track(n, {0: 0, 5: 3, 6: 6, 7: 6, 11: 4, 12: 5, 13: 5, 17: 0, 19: 6, 20: 6, 23: 2, 25: 0}),
            flat=True,
        ),
        bend=dict(Spine=track(n, {
            0: -6, 3: -10, 5: -2, 6: 16, 7: 18,
            10: 14, 12: 18, 13: 20,
            16: -8, 17: -12, 18: -2, 19: 16, 20: 18, 23: 4, 25: -6,
        })),
        wind={0: .18, 5: .60, 6: .86, 7: .78, 11: .68, 12: .90, 13: .82, 17: .58, 19: .96, 20: .86, 23: .34, 25: .18},
        point=aim(
            n,
            # Rear arm: tucked back on blow 1, sweeps low across shins on blow 2, circles overhead and slams on blow 3.
            {0: LOW, 3: (-128, -56), 6: (-162, -146), 7: (-164, -148),
             9: (-130, -40), 11: (-102, -60), 12: (-48, -50), 13: (-52, -54),
             15: (-72, -12), 17: (74, 108), 18: (42, 64), 19: (-28, -28), 20: (-32, -32),
             22: (-68, -48), 24: (-116, -62), 25: LOW},
            # Front arm: circles over head and lashes high on blow 1, counterbalances high/back on blow 2, slams with rear on blow 3.
            {0: CHEEK, 2: (-28, 48), 4: (72, 110), 5: (36, 56), 6: (-8, -4), 7: (-12, -8),
             9: (-36, 12), 11: (-112, -62), 12: (-148, -124), 13: (-152, -128),
             15: (-54, 28), 17: (82, 116), 18: (48, 70), 19: (-22, -22), 20: (-26, -26),
             22: (-44, 4), 24: (-56, 14), 25: CHEEK},
            LeftShoulder=({0: -34, 4: 8, 6: -8, 7: -10, 12: -46, 17: 12, 19: -14, 25: -34}, .75),
        ),
    )


# 11. Ring Lock (118f, no blows; 5 Gold rings pour at 26, 40, 52, 62, 70; open from 76).
# THE picture of Phase II: bow stance as low and long as the skirt allows, both palms out, straining down one line.
def ring_lock():
    n = 28
    src, frames = _seq(MAGIC_2H_1, [
        11, 15, 20, 26, 32, 36,
        39, 41, 42, 43, 44, 45, 46, 47, 48, 49, 50, 51,
        52, 53, 54, 55, 56, 57, 58, 57, 56, 55,
    ])
    src[-1] = (src[-1][0], SHIELD_IDLE, 1)
    hands = ['fist'] * 5 + ['palm'] * 16 + ['fist'] * 7
    off_rings = [3] * 6 + [2] * 14 + [3] * 8
    rings = [3] * 9 + [2] * 11 + [3] * 8
    return pose(
        src, frames,
        stance='crimson', kind='burst', strikes=[6, 9, 12, 15, 17], cancel=23,
        limb=[('LeftHand', 0.5), ('RightHand', 0.5)],
        rings=rings, off_rings=off_rings, right=hands, left=hands,
        stance_yaw={0: 50, 3: 44, 5: 38, 6: 36, 9: 35, 12: 34, 15: 33, 17: 32, 20: 36, 24: 44, 27: 50},
        chest_yaw={0: 43, 3: 38, 5: 32, 6: 30, 9: 29, 12: 28, 15: 27, 17: 26, 20: 30, 24: 38, 27: 43},
        # Wide, long bow stance right at the skirt's limit, sinking slightly deeper with each of the five pulses.
        stand=dict(
            front=track(n, {0: 23, 3: 27, 5: 32, 6: 34, 9: 34.5, 12: 35, 15: 35.5, 17: 36, 20: 33, 24: 27, 27: 23}),
            back=track(n, {0: 23, 3: 25, 5: 27, 6: 27, 9: 27.5, 12: 28, 15: 28, 17: 28, 20: 27, 24: 25, 27: 23}),
            reach=track(n, {0: .985, 3: .96, 5: .94, 6: .94, 9: .94, 12: .94, 15: .945, 17: .95, 20: .95, 24: .97, 27: .985}),
            sway=track(n, {0: 0, 5: 4, 6: 6, 17: 6, 20: 4, 27: 0}),
            flat=True,
        ),
        bend=dict(Spine=track(n, {
            0: -6, 3: -8, 5: 6,
            6: 12, 8: 10, 9: 14, 11: 12, 12: 15, 14: 13, 15: 16, 17: 18,
            19: 14, 21: 10, 24: 2, 27: -6,
        })),
        wind={0: .18, 4: .34, 6: .76, 9: .82, 12: .88, 15: .94, 17: 1.0, 20: .62, 24: .28, 27: .18},
        point=aim(
            n,
            # Both palms draw back to the ribs (exp 3-4), then thrust straight forward along one line, staggered so both ringed arms read clearly.
            {0: LOW, 3: (-132, -52), 4: (-122, -26), 5: (-54, -18),
             6: (-36, -6), 8: (-40, -10), 9: (-34, -4), 11: (-38, -8), 12: (-32, -2),
             14: (-36, -6), 15: (-30, 0), 17: (-28, 2), 19: (-38, -8), 21: (-68, -36), 24: (-112, -58), 27: LOW},
            {0: CHEEK, 3: (-92, -12), 4: (-82, 10), 5: (-30, 6),
             6: (-16, 4), 8: (-20, 0), 9: (-14, 6), 11: (-18, 2), 12: (-12, 8),
             14: (-16, 4), 15: (-10, 10), 17: (-8, 12), 19: (-18, 2), 21: (-34, 12), 24: (-50, 18), 27: CHEEK},
            LeftShoulder=({0: -34, 3: -42, 6: -22, 12: -20, 17: -18, 21: -26, 27: -34}, .70),
        ),
    )


# 12. Ring Saw (44f, no blows; on 20 five rings close edge to edge into a wheel and roll along the deck).
# Low underarm bowl: sinks deep, swings rear arm low behind hip and bowls forward along the floor on exp 6-7.
def ring_saw():
    n = 13
    frames = [12, 15, 18, 21, 24, 27, 30, 33, 36, 39, 42, 45, 47]
    rings = [3] * 6 + [2] * 5 + [3, 3]
    right_hand = ['fist'] * 5 + ['palm'] * 4 + ['fist'] * 4
    return pose(
        MAGIC_1H_3, frames,
        stance='crimson', kind='low', strikes=[6], cancel=10,
        limb=('RightHand', 0.5),
        rings=rings, right=right_hand,
        stance_yaw={0: 50, 3: 62, 5: 32, 6: -16, 7: -20, 9: 16, 12: 50},
        chest_yaw={0: 43, 3: 58, 5: 22, 6: -32, 7: -36, 9: 12, 12: 43},
        stand=dict(
            front=track(n, {0: 23, 3: 28, 6: 31, 7: 31, 10: 26, 12: 23}),
            back=track(n, {0: 23, 3: 28, 6: 30, 7: 30, 10: 26, 12: 23}),
            reach=track(n, {0: .985, 3: .92, 6: .91, 7: .91, 10: .95, 12: .985}),
            flat=True,
        ),
        bend=dict(Spine=track(n, {0: -6, 3: 18, 5: 24, 6: 26, 7: 24, 9: 12, 12: -6})),
        wind={0: .18, 4: .40, 6: .82, 7: .74, 10: .32, 12: .18},
        point=aim(
            n,
            {0: LOW, 3: (-148, -126), 4: (-136, -118), 5: (-78, -68), 6: (-26, -18), 7: (-16, -8),
             9: (-52, -36), 11: (-110, -60), 12: LOW},
            {0: CHEEK, 3: (-44, 16), 5: (-88, -18), 6: (-138, -104), 7: (-142, -108), 10: (-88, -12), 12: CHEEK},
            RightShoulder=({0: -130, 3: -154, 6: -16, 7: -12, 12: -130}, {0: 0., 5: .6, 6: .85, 7: .85, 10: 0.}),
        ),
    )


_SAKURA_REVERSAL = sakura_reversal()
_SAKURA_REVERSAL_ANSWER = sakura_reversal_answer()
_RETURNING_ORBIT = returning_orbit()
_CRIMSON_WAVE = crimson_wave()

CLIPS = {
    'akari.sakuraReversal': _SAKURA_REVERSAL,
    'akari.sakuraReversal.answer': _SAKURA_REVERSAL_ANSWER,
    'akari.ringRepulse': ring_repulse(),
    'akari.backflipVolley': backflip_volley(),
    'akari.goldWhip': gold_whip(),
    'akari.returningOrbit': _RETURNING_ORBIT,
    'akari.crimsonWave': _CRIMSON_WAVE,
    'akari.purpleSnare': purple_snare(),
    'akari.skyStepVault': sky_step_vault(),
    'akari.chainOfFive': chain_of_five(),
    'akari.ringLock': ring_lock(),
    'akari.ringSaw': ring_saw(),
    'akari.sakuraReversal.demon': _demon(_SAKURA_REVERSAL),
    'akari.sakuraReversal.answer.demon': _demon(_SAKURA_REVERSAL_ANSWER),
    'akari.returningOrbit.demon': _demon(_RETURNING_ORBIT),
    'akari.crimsonWave.demon': _demon(_CRIMSON_WAVE),
}
