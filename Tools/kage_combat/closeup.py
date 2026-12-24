"""Fighting inside: how the sub-bosses' close-range clips are written.

None of the packs has a man fighting chest to chest with a long weapon in his hands, so these clips are posed: a source gives the trunk and
the feet, and the keys below aim the limbs over it. A key is a moment of the clip, in the clip's own time (30 a second):

  src          (FBX, source frame) of the body at this moment. A key without one lets the source between its neighbours play on
  ra rf la lf  upper arm and forearm, right and left: degrees up from forward in the picture (90 up, 180 back). Leave an arm out and the source has it
  rt rs lt ls  thigh and shin, right and left
  chest hips   how far they are turned to the camera (chest_yaw, stance_yaw). A high chest brings the left shoulder to Kage, a low one the right
  spine neck   degrees he bows
  sole         degrees the right toes go down, to lay a stamping foot flat
  blow         the limb that lands from this moment on, as in moves.py's limb
  anything else is a field of the clip with one value for each moment: blade, slide, weapon_yaw, open, off_blade ...

inside(frames, keys, ...) turns them into the fields render.py reads. A limb is held at HOLD of its aim where a key names it and let go where none does.
"""
LIMBS = dict(ra='RightArm', rf='RightForeArm', la='LeftArm', lf='LeftForeArm', rt='RightUpLeg', rs='RightLeg', lt='LeftUpLeg', ls='LeftLeg')
TRUNK = dict(spine='Spine', neck='Neck', sole='RightFoot')
TURNS = dict(chest='chest_yaw', hips='stance_yaw')
HOLD = .95


def at(table, f):
    """The value of {time: value} at a time, straight between the keys."""
    keys = sorted(table.items())
    if f<=keys[0][0]:
        return keys[0][1]
    for (a,u),(b,v) in zip(keys,keys[1:]):
        if f<=b:
            return u+(v-u)*(f-a)/(b-a)
    return keys[-1][1]


def inside(frames, keys, **fields):
    """The fields of a clip from its keys, {time: {name: value}}. frames are times too, one for each exposure; repeat one to hold it."""
    each = lambda table: [round(at(table,f),2) for f in frames]
    spec = dict(source=[(t,*k['src']) for t,k in sorted(keys.items()) if 'src' in k], frames=list(frames), point={}, bend={})
    blows = sorted((t,k['blow']) for t,k in keys.items() if 'blow' in k)
    if blows:
        spec['limbs'] = [next((limb for t,limb in reversed(blows) if t<=f),blows[0][1]) for f in frames]
    named = {name for k in keys.values() for name in k}-{'src','blow'}
    # the upper bone first: turning it takes the lower one along
    for name in [n for n in (*LIMBS,*TRUNK) if n in named]+sorted(named-{*LIMBS,*TRUNK}):
        given = {t:k[name] for t,k in keys.items() if name in k}
        if name in LIMBS:
            spec['point'][LIMBS[name]] = (each(given),each({t:HOLD if name in k else 0. for t,k in keys.items()}))
        elif name in TRUNK:
            spec['bend'][TRUNK[name]] = each({t:k.get(name,0.) for t,k in keys.items()})
        else:
            spec[TURNS.get(name,name)] = each(given)
    return {**spec, **fields}


# ---- the four sub-bosses' own. Each character file takes his with **kuroe() and so on ---------------------------------------
AXE, GREAT, SHIELD = 'Pro Melee Axe Pack/', 'Great Sword Pack/great sword ', 'Pro Sword and Shield Pack/sword and shield '
CROSS, HOOK, FRONT = 'Unarmed/Cross Punch', 'Unarmed/Hook Punch', 'Unarmed/Standing Melee Attack Kick Ver. 1'
STAB = 'Polearm/Bayonet Stab'                          # 19 coiled over the back leg, 33 to 37 the lunge
KICK = AXE+'standing melee attack kick ver. 2'         # 19 the knee is up
ROUND = AXE+'standing melee attack 360 high'           # right round on the spot
CLEAVE = GREAT+'slash (2)'
FOOT, KNEE, ELBOW, OTHER_ELBOW = ('RightFoot',.6), ('RightLeg',0), ('RightArm',1.), ('LeftArm',1.)
RIGHT, LEFT, BUTT, BROW = ('RightHand',.9), ('LeftHand',.9), ('RightHand',.8), ('Head',.8)


def kuroe():
    """The staff goes back into one hand: she has no use for the brush chest to chest."""
    stands = dict(src=(AXE+'standing idle',1), blade=24, weapon_yaw=-22, slide=0, chest=43, hips=46)
    away = dict(ra=-122, rf=-62, weapon_yaw=-8, slide=0)
    return {
        # Her heel on his foot, and an open palm up under his chin.
        'kuroe.stampSeal': inside([0,4,8,8,8,12,14,18,22,22,26,28,33,38,44], {
            0: stands,
            8: dict(src=(KICK,19), rt=48, rs=-70, ra=-116, rf=-58, la=-40, lf=54, blade=112, weapon_yaw=-10, slide=0, chest=46, hips=44, spine=-6, blow=FOOT),
            12: dict(away, src=(KICK,19), rt=-44, rs=-66, sole=42, lt=-108, ls=-128, la=-52, lf=44, blade=116, chest=36, hips=26, spine=16),
            14: dict(away, src=(KICK,20), rt=-44, rs=-68, sole=44, lt=-108, ls=-130, la=-56, lf=40, blade=117, chest=34, hips=24, spine=19),
            22: dict(away, src=(STAB,30), la=-136, lf=58, blade=116, chest=8, hips=26, spine=2, blow=LEFT),
            26: dict(away, src=(STAB,36), la=16, lf=20, blade=119, chest=80, hips=44, spine=6),
            28: dict(away, src=(STAB,37), la=20, lf=24, blade=119, chest=82, hips=46, spine=7),
            36: dict(src=(STAB,48), ra=-104, rf=-30, la=-30, lf=20, blade=80, weapon_yaw=-14, slide=0, chest=56, hips=46),
            44: stands},
            kind='palm', strikes=[5,10], cancel=12, hands=['both']+['right']*12+['both']*2, palm=True),
        # The elbow, the butt of the staff into his ribs, and her knee as he folds: one stroke after another, as she writes.
        'kuroe.shortStrokes': inside([0,4,7,7,10,12,15,18,21,23,27,30,33,35,39,44,50], {
            0: stands,
            7: dict(src=(STAB,19), ra=-112, rf=-40, la=-128, lf=46, blade=104, weapon_yaw=-10, slide=-6, chest=14, hips=36, spine=-6, blow=OTHER_ELBOW),
            10: dict(away, src=(STAB,31), la=18, lf=164, blade=114, slide=-6, chest=72, hips=42, spine=4),
            12: dict(away, src=(STAB,33), la=22, lf=168, blade=116, slide=-6, chest=74, hips=44, spine=6),
            18: dict(src=(STAB,28), ra=-140, rf=-24, la=-20, lf=80, blade=148, weapon_yaw=-6, slide=16, chest=62, hips=40, spine=2, blow=BUTT),
            21: dict(src=(STAB,34), ra=-30, rf=0, la=-70, lf=20, blade=166, weapon_yaw=-6, slide=26, chest=-6, hips=18, spine=10),
            23: dict(src=(STAB,36), ra=-26, rf=4, la=-74, lf=16, blade=168, weapon_yaw=-6, slide=26, chest=-10, hips=16, spine=12),
            30: dict(src=(KICK,17), ra=-104, rf=-20, la=14, lf=46, rt=-10, rs=-110, blade=122, weapon_yaw=-8, slide=0, chest=30, hips=30, spine=8, blow=KNEE),
            33: dict(away, src=(KICK,19), la=-40, lf=6, rt=24, rs=-106, blade=112, chest=26, hips=20, spine=-4),
            35: dict(away, src=(KICK,20), la=-48, lf=0, rt=30, rs=-102, blade=112, chest=24, hips=20, spine=-8),
            39: dict(src=(KICK,27), ra=-114, rf=-50, la=-44, lf=6, blade=104, weapon_yaw=-10, slide=0, chest=30, hips=28),
            50: stands},
            kind='palm', strikes=[4,8,12], cancel=14, hands=['both']+['right']*14+['both']*2)}


def garan():
    """With his bare hands, and with the cleaver in them (stance storm)."""
    stands = dict(src=(AXE+'unarmed idle',1), ra=-104, rf=-52, la=-72, lf=-12, chest=50, hips=46, spine=7)
    armed = dict(src=(GREAT+'idle',1), blade=36, chest=43, hips=46, spine=5)
    return {
        # A left under the ribs, a right round the guard, and his horns.
        'garan.grindstone': inside([0,5,9,9,12,14,18,22,22,25,27,31,36,36,39,41,46,52,58], {
            0: stands,
            9: dict(src=(CROSS,40), la=-132, lf=24, ra=-44, rf=64, chest=6, hips=34, spine=12, blow=LEFT),
            12: dict(src=(CROSS,45), la=-16, lf=10, ra=-52, rf=70, chest=62, hips=46, spine=16),
            14: dict(src=(CROSS,46), la=-10, lf=18, ra=-54, rf=70, chest=68, hips=48, spine=17),
            22: dict(src=(HOOK,22), la=-28, lf=74, ra=-168, rf=30, chest=66, hips=46, spine=4, blow=RIGHT),
            25: dict(src=(HOOK,32), la=-50, lf=72, ra=4, rf=12, chest=-8, hips=14, spine=12),
            27: dict(src=(HOOK,34), la=-54, lf=72, ra=8, rf=18, chest=-16, hips=10, spine=14),
            36: dict(src=(CROSS,14), la=2, lf=26, ra=-2, rf=30, chest=34, hips=34, spine=-20, neck=-14, blow=BROW),
            39: dict(src=(CROSS,30), la=-40, lf=52, ra=-44, rf=50, chest=22, hips=24, spine=36, neck=22),
            41: dict(src=(CROSS,31), la=-44, lf=50, ra=-48, rf=48, chest=20, hips=22, spine=40, neck=25),
            58: stands},
            kind='palm', strikes=[4,9,14], cancel=17, head='free'),
        # Both hands behind his neck, a knee up into him, and the elbow down on his back as he folds.
        'garan.threshingKnee': inside([0,5,9,9,9,13,15,19,24,24,24,28,30,35,42,50], {
            0: stands,
            9: dict(src=(FRONT,13), ra=6, rf=24, la=12, lf=28, chest=34, hips=34, spine=6, blow=KNEE),
            13: dict(src=(FRONT,19), rt=30, rs=-104, ra=-36, rf=8, la=-30, lf=12, chest=20, hips=18, spine=-2),
            15: dict(src=(FRONT,20), rt=40, rs=-98, ra=-42, rf=4, la=-36, lf=8, chest=18, hips=16, spine=-5),
            24: dict(src=(CROSS,24), ra=96, rf=150, la=-20, lf=44, chest=58, hips=44, spine=-8, blow=ELBOW),
            28: dict(src=(CROSS,33), ra=28, rf=146, la=-60, lf=40, chest=-16, hips=16, spine=20),
            30: dict(src=(CROSS,35), ra=8, rf=130, la=-64, lf=38, chest=-20, hips=14, spine=26),
            50: stands},
            kind='palm', strikes=[5,11], cancel=13),
        # The pommel up under his chin, the pommel down on his collar, and a short cut out of the same turn.
        'garan.butcherBlock': inside([0,5,9,9,9,13,15,19,23,23,26,28,33,38,38,41,43,49,56,64], {
            0: armed,
            9: dict(src=(STAB,19), ra=-146, rf=30, blade=160, chest=54, hips=42, spine=2, blow=BUTT),
            13: dict(src=(STAB,33), ra=-4, rf=16, blade=196, chest=8, hips=20, spine=8),
            15: dict(src=(STAB,35), ra=4, rf=24, blade=202, chest=4, hips=18, spine=6),
            23: dict(src=(STAB,28), ra=44, rf=104, blade=164, chest=50, hips=40, spine=-10),
            26: dict(src=(STAB,33), ra=-14, rf=-26, blade=142, chest=4, hips=18, spine=26),
            28: dict(src=(STAB,34), ra=-22, rf=-34, blade=136, chest=0, hips=16, spine=30),
            38: dict(src=(CLEAVE,23), blade=130, chest=36, hips=38, spine=0, blow=None),
            41: dict(src=(CLEAVE,26), blade=-3, chest=10, hips=24, spine=6),
            43: dict(src=(CLEAVE,28), blade=-26, chest=4, hips=22, spine=10),
            64: armed},
            kind='palm', strikes=[5,10,15], cancel=17, stance='storm'),
        # The horns, over the top of the iron.
        'garan.hornRam': inside([0,4,8,8,8,8,12,14,20,27,35], {
            0: armed,
            8: dict(src=(STAB,19), ra=-128, rf=-40, la=-20, lf=58, blade=150, chest=34, hips=36, spine=-22, neck=-14, blow=BROW),
            12: dict(src=(STAB,33), ra=-140, rf=-96, la=-60, lf=30, blade=186, chest=16, hips=18, spine=24, neck=14),
            14: dict(src=(STAB,36), ra=-142, rf=-98, la=-64, lf=28, blade=188, chest=14, hips=16, spine=28, neck=17),
            35: armed},
            kind='palm', strikes=[6], cancel=8, head='free', hands=['both']+['right']*8+['both']*2, stance='storm')}


def hisame():
    """Both fans folded: up close they are two iron rods."""
    stands = dict(src=(SHIELD+'idle (4)',1), blade=-34, off_blade=58, off_open=1.)
    square = dict(stands, chest=43, hips=46)
    shut = dict(off_open=0.)
    return {
        # The near fan in his ribs, the far one at his neck, her elbow, and both of them rapped down on his collar.
        'hisame.patter': inside([0,4,7,7,10,12,15,18,20,23,26,28,32,36,36,39,41,46,53,60], {
            0: square,
            7: dict(shut, src=(STAB,19), ra=-134, rf=20, la=-24, lf=64, blade=16, off_blade=104, chest=58, hips=42, spine=-2, blow=None),
            10: dict(shut, src=(STAB,30), ra=-26, rf=2, la=-80, lf=50, blade=0, off_blade=96, chest=-6, hips=20, spine=10),
            12: dict(shut, src=(STAB,31), ra=-22, rf=4, la=-84, lf=48, blade=2, off_blade=96, chest=-10, hips=18, spine=12),
            18: dict(shut, src=(STAB,33), ra=-120, rf=24, la=10, lf=14, blade=40, off_blade=10, chest=72, hips=42, spine=6),
            20: dict(shut, src=(STAB,34), ra=-124, rf=26, la=13, lf=18, blade=44, off_blade=14, chest=76, hips=44, spine=7),
            26: dict(shut, src=(STAB,31), ra=12, rf=158, la=-70, lf=34, blade=150, off_blade=60, chest=-2, hips=20, spine=8, blow=ELBOW),
            28: dict(shut, src=(STAB,32), ra=16, rf=162, la=-74, lf=32, blade=156, off_blade=58, chest=-6, hips=18, spine=9),
            36: dict(shut, src=(STAB,24), ra=66, rf=110, la=72, lf=112, blade=112, off_blade=108, chest=30, hips=34, spine=-10, blow=None),
            39: dict(shut, src=(STAB,33), ra=-8, rf=-14, la=-2, lf=-10, blade=-22, off_blade=-16, chest=26, hips=26, spine=22),
            41: dict(shut, src=(STAB,34), ra=-14, rf=-20, la=-8, lf=-16, blade=-28, off_blade=-22, chest=25, hips=25, spine=26),
            60: square},
            open=0., roll=20, off_roll=-22, kind='palm', blow='both', strikes=[4,7,10,15], cancel=17),
        # Right round on her heel under his guard, and her elbow comes out of the turn at his jaw.
        'hisame.eavesElbow': inside([3,9,12,12,15,21,25,27,31,37,43,50], {
            0: dict(stands, weapon_yaw=0, head_yaw=2),
            9: dict(shut, src=(ROUND,14), blade=40, off_blade=70, weapon_yaw=168, head_yaw=87),
            12: dict(shut, ra=-60, rf=90, la=-60, lf=80, blade=80, off_blade=84, weapon_yaw=190, head_yaw=130),
            21: dict(shut, ra=-10, rf=150, la=-90, lf=10, blade=110, off_blade=150, weapon_yaw=256, head_yaw=257),
            25: dict(shut, ra=10, rf=164, la=-118, lf=-70, blade=140, off_blade=206, weapon_yaw=345, head_yaw=347),
            27: dict(shut, src=(ROUND,32), ra=12, rf=166, la=-122, lf=-76, blade=150, off_blade=208, weapon_yaw=360, head_yaw=358),
            31: dict(ra=-30, rf=110, la=-90, lf=-10, blade=80, off_blade=130, off_open=.1, weapon_yaw=360, head_yaw=362),
            50: dict(stands, weapon_yaw=360, head_yaw=362)},
            open=0., roll=20, off_roll=-22, kind='palm', limb=ELBOW, strikes=[6], cancel=9)}


def shiden():
    """The drill for a Kage inside the point."""
    stands = dict(src=(AXE+'standing idle',1), blade=46, weapon_yaw=-14, slide=0, chest=43, hips=46)
    away = dict(ra=-124, rf=-62, weapon_yaw=-8, slide=0)
    return {
        # The butt up into his ribs, an elbow over it, and the shaft across his chest with both hands.
        'shiden.shortDrill': inside([0,4,8,8,11,13,17,21,21,24,26,30,35,35,38,40,46,53,60], {
            0: stands,
            8: dict(src=(STAB,19), ra=-134, rf=-30, la=-30, lf=66, blade=134, weapon_yaw=-8, slide=14, chest=58, hips=42, spine=-2, blow=BUTT),
            11: dict(src=(STAB,33), ra=-34, rf=6, la=-70, lf=30, blade=160, weapon_yaw=-8, slide=26, chest=-4, hips=20, spine=8),
            13: dict(src=(STAB,35), ra=-26, rf=14, la=-74, lf=26, blade=164, weapon_yaw=-8, slide=26, chest=-8, hips=18, spine=7),
            21: dict(src=(STAB,26), ra=-116, rf=-50, la=-120, lf=60, blade=118, weapon_yaw=-8, slide=0, chest=12, hips=34, spine=-4, blow=OTHER_ELBOW),
            24: dict(away, src=(STAB,33), la=16, lf=164, blade=114, chest=74, hips=42, spine=6),
            26: dict(away, src=(STAB,34), la=19, lf=167, blade=114, chest=77, hips=44, spine=8),
            35: dict(src=(STAB,24), ra=-122, rf=44, la=-96, lf=62, blade=100, weapon_yaw=-8, slide=0, chest=44, hips=44, spine=-10,
                     blow=[('RightHand',.6),('LeftHand',.6)]),
            38: dict(src=(STAB,35), ra=-12, rf=-2, la=8, lf=12, blade=84, weapon_yaw=-8, slide=0, chest=30, hips=28, spine=12),
            40: dict(src=(STAB,37), ra=-10, rf=0, la=10, lf=14, blade=82, weapon_yaw=-8, slide=0, chest=28, hips=27, spine=14),
            60: stands},
            kind='palm', strikes=[4,9,14], cancel=16, hands=['both']+['right']*11+['both']*7),
        # His boot on Kage's foot, and while it is pinned there an elbow over the top.
        'shiden.hobnail': inside([0,4,8,8,8,12,14,18,23,23,27,29,35,42,49], {
            0: stands,
            8: dict(src=(KICK,19), rt=44, rs=-74, ra=-116, rf=-56, la=-40, lf=50, blade=110, weapon_yaw=-8, slide=0, chest=44, hips=42, spine=-8, blow=FOOT),
            12: dict(away, src=(KICK,19), rt=-44, rs=-66, sole=30, lt=-108, ls=-128, la=-50, lf=44, blade=114, chest=34, hips=26, spine=12),
            14: dict(away, src=(KICK,20), rt=-44, rs=-68, sole=32, lt=-108, ls=-130, la=-54, lf=42, blade=115, chest=32, hips=24, spine=15),
            23: dict(away, src=(STAB,30), la=84, lf=150, blade=114, chest=10, hips=26, spine=-6, blow=OTHER_ELBOW),
            27: dict(away, src=(STAB,35), la=2, lf=132, blade=116, chest=76, hips=44, spine=16),
            29: dict(away, src=(STAB,36), la=-6, lf=126, blade=116, chest=78, hips=46, spine=20),
            49: stands},
            kind='palm', strikes=[5,10], cancel=12, hands=['both']+['right']*11+['both']*3)}
