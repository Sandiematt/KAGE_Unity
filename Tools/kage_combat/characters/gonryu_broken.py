"""Gonryu's blows in The Broken Gate, his second phase, and the change that opens it (docs/act3-sprite-moves/gonryu.md): the boards off, one hand at the end of the bar.

Written as gonryu_shut.py. The bar begins behind his neck, so its angles are written from behind: blade 166 with weapon_yaw 0 is how he carries it. At weapon_yaw 180 it points at Kage, with
blade 180 dead level and more than that lower. A turn runs on to 360 or 720 and never back.
"""
from characters.gonryu import OPEN, SHUT
from closeup import at, inside

GREAT, AXE = 'Great Sword Pack/great sword ', 'Pro Melee Axe Pack/'
STAND, STAB = AXE+'standing idle', 'Polearm/Bayonet Stab'
CAST, ROAR, RUN, LOW = GREAT+'casting', AXE+'standing taunt battlecry', GREAT+'run (2)', GREAT+'slash (5)'
ROUND, SHINS, LEVEL = AXE+'standing melee attack 360 high', AXE+'standing melee attack 360 low', AXE+'standing melee attack horizontal'
DOWN, BACK, LEAP, CHOP = AXE+'standing melee attack downward', AXE+'standing melee attack backhand', AXE+'standing melee run jump attack', AXE+'standing melee combo attack ver. 1'
RETURN, SHIELD = 'Pro Sword and Shield Pack/sword and shield slash (2)', 'Pro Sword and Shield Pack/sword and shield block'
CLAW, SPELL, FRONT, WIDE = 'Bosses/Mutant Swiping', 'Great Sword Pack/spell cast', 'Unarmed/Standing Melee Attack Kick Ver. 1', 'Pro Magic Pack/Standing 2H Magic Area Attack 02'
PALM, KNEE = ('LeftHand',.9), ('RightLeg',0)

(RA,RF), (LA,LF) = OPEN['arms']
home = dict(ra=RA, rf=RF, blade=OPEN['blade'], weapon_yaw=0, behind=1)            # the bar stays where it lies, whatever the rest of him does
stands = dict(home, src=(STAND,1), la=LA, lf=LF, slide=0, chest=43, hips=50, spine=-3)
gone = dict(stands, weapon_yaw=360)
shut = dict(src=(STAND,1), ra=SHUT['arms'][0][0], rf=SHUT['arms'][0][1], la=SHUT['arms'][1][0], lf=SHUT['arms'][1][1], blade=SHUT['blade'], weapon_yaw=0, behind=0, plant=0,
            slide=0, chest=43, hips=50, spine=2)
SWUNG = dict(kind='slash', canvas=2.4, stance='broken', hands='right')
CLOSE = dict(kind='palm', canvas=2.2, stance='broken', hands='right')


def merged(*tables):
    out = {}
    for table in tables:
        for t,key in table.items():
            out[t] = {**out.get(t,{}),**key}
    return out


def full(keys):
    """Every key with every name in it, straight between the ones that give it: nothing is let go on the way."""
    names = {n for k in keys.values() for n in k}-{'src','blow'}
    return {t:{**{n:at({u:k[n] for u,k in keys.items() if n in k},t) for n in names},**key} for t,key in keys.items()}


def eyes(table):
    """Where he looks through a turn on the spot."""
    return {t:dict(head_yaw=v) for t,v in table.items()}


ROUNDABOUT = {0:2, 9:87, 12:130, 15:182, 21:257, 25:347, 27:358, 31:362}
CLIPS = {
    # Off the Hinges: off his neck and level through everything ahead.
    'gonryu.hinge': inside([0,5,10,13,13,13,20,25,28,28,36,44,53,62,70], {
        0: stands,
        13: dict(src=(LEVEL,16), la=-20, lf=10, blade=175, weapon_yaw=16, behind=0, slide=0),
        20: dict(src=(LEVEL,23), la=-90, lf=-60, blade=179, weapon_yaw=100, behind=0, slide=0),
        25: dict(src=(LEVEL,28), ra=-18, rf=-2, la=-150, lf=-130, blade=182, weapon_yaw=174, behind=0, slide=12),
        28: dict(src=(LEVEL,31), ra=-22, rf=-4, la=-158, lf=-146, blade=184, weapon_yaw=204, behind=0, slide=12),
        44: dict(src=(LEVEL,44), la=-140, lf=-110, blade=178, weapon_yaw=252, behind=0, slide=0),
        58: dict(src=(LEVEL,50), la=-90, lf=-30, blade=170, weapon_yaw=318, behind=.4, slide=0),
        70: gone}, strikes=[7], cancel=10, head_yaw=2, **SWUNG),
    # And Back Again: the backhand from his far side, at a head.
    'gonryu.hingeBack': inside([0,5,9,12,12,12,18,21,24,30,38,46,55,64], {
        0: stands,
        12: dict(src=(RETURN,27), la=-34, lf=30, blade=176, weapon_yaw=-24, behind=0, slide=0),
        18: dict(src=(RETURN,34), la=-120, lf=-90, blade=180, weapon_yaw=-130, behind=0, slide=0),
        21: dict(src=(RETURN,37), ra=-24, rf=0, la=-150, lf=-130, blade=180, weapon_yaw=-176, behind=0, slide=8),
        24: dict(src=(RETURN,39), ra=-28, rf=-2, la=-154, lf=-136, blade=181, weapon_yaw=-200, behind=0, slide=8),
        38: dict(src=(RETURN,41), la=-130, lf=-90, blade=172, weapon_yaw=-262, behind=0, slide=0),
        52: dict(src=(STAND,1), la=-80, lf=-20, blade=166, weapon_yaw=-330, behind=.5, slide=0),
        64: dict(stands,weapon_yaw=-360)}, strikes=[7], cancel=10, head_yaw=2, **SWUNG),
    # Torn Out: dragged behind him, round low and up into the sky.
    'gonryu.tornOut': inside([0,4,8,11,11,16,18,21,26,32,33,40,47,54], {
        0: stands,
        8: dict(src=(BACK,16), ra=-124, rf=-140, la=-30, lf=20, blade=190, weapon_yaw=0, behind=0, slide=0, spine=8),
        11: dict(src=(BACK,20), ra=-128, rf=-142, la=-28, lf=22, blade=192, weapon_yaw=6, behind=0, slide=0, spine=10),
        16: dict(src=(BACK,27), ra=-36, rf=-26, la=-110, lf=-80, blade=192, weapon_yaw=176, behind=0, slide=8, spine=4),
        18: dict(src=(BACK,30), ra=-16, rf=14, la=-140, lf=-120, blade=158, weapon_yaw=180, behind=0, slide=0, spine=0),
        21: dict(src=(BACK,33), ra=54, rf=78, la=-150, lf=-134, blade=108, weapon_yaw=180, behind=0, slide=0, spine=-8),
        32: dict(src=(BACK,36), ra=62, rf=88, la=-140, lf=-110, blade=90, weapon_yaw=180, behind=0, slide=0, spine=-10),
        33: dict(src=(BACK,37), ra=64, rf=88, la=-134, lf=-100, blade=93, weapon_yaw=0, behind=0, slide=0, spine=-10),
        42: dict(src=(BACK,38), ra=96, rf=98, la=-100, lf=-50, blade=126, weapon_yaw=0, behind=.3, slide=0, spine=-8),
        54: stands}, strikes=[5], cancel=10, head_yaw=2, **SWUNG),
    # Battering Ram: under his arm, end first, and he runs.
    'gonryu.ram': inside([0,4,8,12,14,14,14,15,16,19,22,25,28,31,38,43,51,60], {
        0: stands,
        8: dict(src=(LOW,8), ra=-128, rf=-30, la=-60, lf=-30, blade=177, weapon_yaw=120, behind=0, slide=-8, chest=60, hips=50, spine=14),
        14: dict(src=(LOW,10), ra=-134, rf=-28, la=-52, lf=-30, blade=178, weapon_yaw=180, behind=0, slide=-18, chest=52, hips=46, spine=18),
        16: dict(src=(RUN,1), ra=-130, rf=-24, la=-46, lf=-24, blade=179, weapon_yaw=180, behind=0, slide=-20, chest=22, hips=14, spine=12),
        31: dict(src=(RUN,16), ra=-130, rf=-24, la=-46, lf=-24, blade=179, weapon_yaw=180, behind=0, slide=-20, chest=22, hips=14, spine=12),
        43: dict(src=(STAB,42), ra=-120, rf=-10, la=-50, lf=-10, blade=176, weapon_yaw=236, behind=0, slide=-4, chest=40, hips=40, spine=8),
        60: gone}, strikes=[8,10,12], cancel=15, **{**SWUNG,'kind':'thrust'}),
    # Split Post: straight up over him on one arm, and into the deck.
    'gonryu.splitPost': inside([0,4,8,11,14,14,14,18,20,22,22,22,22,22,22,22,30,38,47,56], {
        0: stands,
        8: dict(src=(DOWN,15), la=-34, lf=24, blade=122, weapon_yaw=0, behind=.2, slide=0, spine=-4),
        14: dict(src=(DOWN,20), ra=74, rf=96, la=-30, lf=30, blade=106, weapon_yaw=0, behind=0, slide=0, spine=-10),
        18: dict(src=(DOWN,25), ra=6, rf=20, la=-100, lf=-70, blade=30, weapon_yaw=0, behind=0, slide=0, spine=6),
        20: dict(src=(DOWN,27), ra=-26, rf=-12, la=-140, lf=-110, blade=-2, weapon_yaw=0, behind=0, slide=0, spine=16),
        22: dict(src=(DOWN,30), ra=-52, rf=-36, la=-146, lf=-120, blade=-17, weapon_yaw=0, behind=0, slide=0, spine=24),
        30: dict(src=(DOWN,31), ra=-54, rf=-36, la=-80, lf=-40, blade=-17, weapon_yaw=0, behind=0, slide=0, spine=22),
        40: dict(src=(DOWN,40), ra=-60, rf=20, la=-60, lf=0, blade=64, weapon_yaw=0, behind=0, slide=0, spine=6),
        56: stands}, strikes=[7], cancel=16, breathe=[9,10,11,12,13,14,15], **SWUNG),
    # Under the Floor: his back to Kage, and round along the stones.
    'gonryu.floor': inside([0,5,10,14,14,14,20,26,29,33,40,50,60,70], {
        0: stands,
        14: dict(src=(SHINS,16), ra=-120, rf=-124, la=-60, lf=-20, blade=190, weapon_yaw=30, behind=0, slide=0, spine=8),
        20: dict(src=(SHINS,25), ra=-84, rf=-70, la=-120, lf=-90, blade=193, weapon_yaw=112, behind=0, slide=0, spine=10),
        26: dict(src=(SHINS,33), ra=-40, rf=-22, la=-164, lf=-150, blade=194, weapon_yaw=176, behind=0, slide=0, spine=20),
        29: dict(src=(SHINS,35), ra=-46, rf=-26, la=-168, lf=-156, blade=194, weapon_yaw=204, behind=0, slide=0, spine=20),
        40: dict(src=(SHINS,42), la=-140, lf=-100, blade=190, weapon_yaw=256, behind=0, slide=0, spine=8),
        58: dict(src=(SHINS,52), la=-90, lf=-30, blade=172, weapon_yaw=326, behind=.5, slide=0, spine=0),
        70: gone}, strikes=[7], cancel=10, head_yaw=2, **{**SWUNG,'kind':'low'}),
    # No Gate Left: round with the bar at arm's length, twice, and then he stands bowed over it.
    'gonryu.noGateLeft': inside([0,6,9,12,12,15,21,25,27,31,36,39,46,55,57,57,57,57,66,76,88,100], merged({
        0: stands,
        6: dict(blade=168, weapon_yaw=6, behind=.4),
        9: dict(src=(ROUND,14), blade=172, weapon_yaw=12, behind=0),
        12: dict(la=-120, lf=-90, blade=177, weapon_yaw=20, behind=0, slide=0), 15: dict(blade=179, weapon_yaw=40), 21: dict(blade=183, weapon_yaw=120), 25: dict(ra=-14, rf=0, blade=184, weapon_yaw=172, slide=8),
        27: dict(src=(ROUND,32), ra=-18, rf=-2, la=-160, lf=-150, blade=185, weapon_yaw=190, slide=8), 31: dict(blade=185, weapon_yaw=290),
        36: dict(src=(SHINS,13), blade=185, weapon_yaw=380, slide=0), 39: dict(blade=185, weapon_yaw=420), 46: dict(blade=186, weapon_yaw=510), 55: dict(ra=-30, rf=-8, spine=10, blade=188, weapon_yaw=536),
        57: dict(src=(SHINS,34), ra=-36, rf=-12, spine=12, la=-170, lf=-160, blade=188, weapon_yaw=542, slide=0),
        66: dict(spine=6, blade=178, weapon_yaw=620), 76: dict(src=(SHINS,52), blade=170, weapon_yaw=680, behind=0), 100: dict(stands,weapon_yaw=720)}, eyes(ROUNDABOUT)),
        strikes=[7,13], cancel=19, breathe=[14,15,16,17], **{**SWUNG,'kind':'spin'}),
    # Down It Comes: a squat, off the deck, and the bar comes down where he does.
    'gonryu.leap': inside([0,5,10,14,14,18,22,26,30,33,36,39,39,39,39,48,57,66], {
        0: stands,
        10: dict(src=(LEAP,19), la=-40, lf=10, blade=186, weapon_yaw=0, behind=0, slide=0, spine=12),
        14: dict(src=(LEAP,22), la=-60, lf=-10, blade=190, weapon_yaw=0, behind=0, slide=0, spine=18),
        18: dict(src=(LEAP,28), ra=10, rf=60, la=10, lf=50, blade=150, weapon_yaw=0, behind=0, slide=0, spine=2),
        26: dict(src=(LEAP,38), ra=74, rf=96, la=30, lf=70, blade=112, weapon_yaw=0, behind=0, slide=0, spine=-10),
        30: dict(src=(LEAP,43), ra=60, rf=80, la=10, lf=40, blade=86, weapon_yaw=0, behind=0, slide=0, spine=-4),
        33: dict(src=(LEAP,49), ra=-8, rf=6, la=-90, lf=-60, blade=14, weapon_yaw=0, behind=0, slide=0, spine=10),
        36: dict(src=(LEAP,52), ra=-46, rf=-30, la=-140, lf=-110, blade=-13, weapon_yaw=0, behind=0, slide=0, spine=22),
        48: dict(src=(LEAP,56), ra=-54, rf=-20, la=-80, lf=-30, blade=0, weapon_yaw=0, behind=0, slide=0, spine=16),
        66: stands}, strikes=[9], cancel=15, ground=['foot']*5+['body']*4+['foot']*9, **SWUNG),

    # ---- chest to chest
    # The empty hand from far behind him, a paw.
    'gonryu.openHand': inside([0,5,10,15,15,15,21,24,28,35,43,52], {
        0: stands,
        15: dict(home, src=(CLAW,20), la=-214, lf=-176, slide=0, chest=-10, hips=34, spine=-6),
        21: dict(home, src=(CLAW,29), la=-24, lf=8, slide=0, chest=66, hips=44, spine=12),
        24: dict(home, src=(CLAW,32), la=-34, lf=-12, slide=0, chest=78, hips=46, spine=16),
        35: dict(home, src=(CLAW,40), la=-76, lf=-50, slide=0, chest=74, hips=48, spine=12),
        52: stands}, strikes=[6], cancel=8, limb=PALM, left=['fist']+['open']*10+['fist'], **CLOSE),
    # A knee, and then both arms open like a gate and shut on him.
    'gonryu.bothLeaves': inside([0,5,9,9,9,13,15,19,24,24,24,28,30,30,37,44,52], {
        0: stands,
        9: dict(home, src=(FRONT,13), la=10, lf=30, slide=0, chest=34, hips=34, spine=6, blow=KNEE),
        13: dict(home, src=(FRONT,19), rt=30, rs=-104, la=-30, lf=12, slide=0, chest=20, hips=18, spine=-2),
        15: dict(home, src=(FRONT,20), rt=40, rs=-98, la=-36, lf=8, slide=0, chest=18, hips=16, spine=-5),
        24: dict(src=(WIDE,26), ra=158, rf=128, la=60, lf=100, blade=146, weapon_yaw=0, behind=0, slide=0, chest=56, hips=50, spine=-12, blow=PALM),
        28: dict(src=(SHIELD,12), ra=-6, rf=34, la=-6, lf=20, blade=112, weapon_yaw=0, behind=0, slide=0, chest=36, hips=36, spine=12),
        30: dict(src=(SHIELD,14), ra=-12, rf=30, la=-14, lf=14, blade=110, weapon_yaw=0, behind=0, slide=0, chest=34, hips=34, spine=16),
        37: dict(src=(SHIELD,16), ra=-24, rf=40, la=-30, lf=30, blade=116, weapon_yaw=0, behind=0, slide=0, chest=38, hips=38, spine=12),
        52: stands}, strikes=[5,11], cancel=14, left=['fist']+['open']*15+['fist'], **CLOSE),
    # The Yoke: he turns under the bar on his neck. The short end comes round first, then the long one.
    'gonryu.yoke': inside([0,5,9,9,12,14,18,22,25,27,33,40,48,56], full(merged({
        0: stands,
        9: dict(home, src=(ROUND,8), la=-10, lf=60, slide=0, weapon_yaw=-64),
        12: dict(home, src=(ROUND,13), spine=8, la=-24, lf=30, slide=0, weapon_yaw=0),
        14: dict(home, src=(ROUND,15), spine=9, la=-26, lf=28, slide=0, weapon_yaw=26),
        22: dict(home, src=(ROUND,26), chest=43, hips=50, spine=4, la=-10, lf=60, slide=8, weapon_yaw=130, blade=174),
        25: dict(home, src=(SHIELD,14), chest=40, hips=30, spine=14, la=-40, lf=30, slide=14, weapon_yaw=176, blade=184),
        27: dict(home, src=(SHIELD,16), chest=36, hips=28, spine=17, la=-46, lf=24, slide=14, weapon_yaw=200, blade=184),
        40: dict(home, src=(ROUND,40), la=-50, lf=20, slide=0, weapon_yaw=310, blade=170),
        56: gone}, eyes({0:2, 9:20, 12:80, 14:110, 18:200, 22:270, 25:350, 27:360}))), strikes=[4,8], cancel=10, limbs=[('LeftHand',.8)]*6+[None]*8, **{**CLOSE,'kind':'spin'}),
    # Get Out: the empty hand drawn back to his chest, and flat into Kage's.
    'gonryu.getOut': inside([0,4,8,8,12,14,14,20,28,36,44], {
        0: stands,
        8: dict(home, src=(SPELL,8), la=-138, lf=34, slide=0, chest=4, hips=42, spine=-7),
        12: dict(home, src=(SHIELD,13), la=-8, lf=2, slide=0, chest=74, hips=44, spine=9),
        20: dict(home, src=(SHIELD,16), la=-12, lf=0, slide=0, chest=76, hips=46, spine=11),
        44: stands}, strikes=[4], cancel=7, limb=PALM, left=['fist']+['open']*9+['fist'], **CLOSE),

    # The Gate Falls: a turn at the head, a turn along the stones, and the bar up in both hands and down for good.
    'gonryu.gateFalls': inside([0,6,12,12,12,15,21,25,27,31,36,39,46,55,57,57,64,70,76,76,76,80,83,86,86,86,86,86,86,96,106,118,130,142], merged({
        0: stands,
        6: dict(blade=168, weapon_yaw=6, behind=.4),
        9: dict(src=(ROUND,14), blade=172, weapon_yaw=12, behind=0),
        12: dict(la=-120, lf=-90, blade=177, weapon_yaw=20, behind=0, slide=0, spine=0), 15: dict(blade=179, weapon_yaw=40), 21: dict(blade=183, weapon_yaw=120), 25: dict(ra=-14, rf=0, blade=182, weapon_yaw=172, slide=8),
        27: dict(src=(ROUND,32), ra=-18, rf=-2, la=-160, lf=-150, blade=183, weapon_yaw=190, slide=8), 31: dict(blade=186, weapon_yaw=290),
        36: dict(src=(SHINS,13), ra=-110, rf=-112, blade=190, weapon_yaw=380), 39: dict(ra=-116, rf=-120, blade=191, weapon_yaw=420), 46: dict(ra=-84, rf=-70, blade=193, weapon_yaw=510), 55: dict(ra=-38, rf=-20, spine=18, blade=194, weapon_yaw=536),
        57: dict(src=(SHINS,34), ra=-44, rf=-24, la=-170, lf=-160, blade=194, weapon_yaw=544, slide=0, spine=20),
        70: dict(src=(CAST,24), ra=-20, rf=50, la=4, lf=70, blade=150, weapon_yaw=690, slide=0, chest=44, hips=46, spine=0),
        76: dict(src=(CAST,40), ra=20, rf=80, la=40, lf=100, blade=104, weapon_yaw=720, slide=0, chest=46, hips=46, spine=-11),
        80: dict(src=(CHOP,54), ra=0, rf=26, la=14, lf=34, blade=46, chest=28, hips=34, spine=4),
        83: dict(src=(SHIELD,12), ra=-30, rf=-10, la=-14, lf=-6, blade=2, chest=16, hips=28, spine=16),
        86: dict(src=(SHIELD,16), ra=-54, rf=-36, la=-38, lf=-30, blade=-18, chest=12, hips=26, spine=26),
        106: dict(src=(SHIELD,15), ra=-60, rf=-36, la=-44, lf=-30, blade=-17, chest=16, hips=30, spine=20),
        118: dict(src=(SHIELD,16), ra=-54, rf=-36, la=-38, lf=-30, blade=-18, chest=12, hips=26, spine=26, weapon_yaw=720, behind=0),
        130: dict(src=(STAND,1), ra=-40, rf=70, la=-50, lf=10, blade=84, weapon_yaw=720, behind=.2, chest=36, hips=44, spine=4),
        142: dict(stands,weapon_yaw=720)}, eyes(ROUNDABOUT)),
        strikes=[7,13,22], cancel=30, breathe=[23,24,25,26,27,28], **{**SWUNG,'kind':'spin','hands':['right']*17+['both']*14+['right']*3}),

    # ---- the change. He stands the bar beside him, draws himself together behind it, and breathes out: the boards fly off him. No blow.
    'gonryu.broken': inside([0,5,10,15,20,24,24,24,28,31,34,37,40,44,48,56,64,74,84,96], full({
        0: dict(shut,neck=0),
        8: dict(ra=-130, rf=-150), 10: dict(blade=60),
        15: dict(src=(ROAR,4), ra=-158, rf=-176, la=-50, lf=80, blade=90, plant=1),
        24: dict(src=(ROAR,11), ra=-160, rf=-180, la=-60, lf=128, chest=20, hips=40, spine=26, neck=16),
        31: dict(src=(ROAR,19), ra=-176, rf=-186, la=-6, lf=30, spine=8, neck=-4),
        34: dict(chest=66, hips=56),
        40: dict(src=(ROAR,28), ra=-178, rf=-186, la=8, lf=44, spine=4, neck=-6),
        56: dict(src=(ROAR,40), la=4, lf=40, chest=62, hips=56, spine=2, neck=-4),
        64: dict(ra=-172, rf=-200, blade=90, plant=1),
        65: dict(plant=0),
        74: dict(blade=120, behind=0), 84: dict(blade=150, behind=.6),
        96: dict(ra=-168, rf=-262, la=LA, lf=LF, src=(STAND,1), blade=OPEN['blade'], weapon_yaw=0, behind=1, plant=0, slide=0, chest=43, hips=50, spine=-3, neck=0)}),
        kind='none', stance='broken', settle=True, enter=False, canvas=2.4, strikes=[8], cancel=18, hands='right'),
}
# When each board has come down (gonryu_parts.py). They leave the drawing where the game lays its own picture of them on the deck: frame 88 of 114 (GonryuBoards).
CLIPS['gonryu.broken']['fallen'] = [-1,-1,-1,-1,-1,-1,-1,-1,.02,.16,.30,.45,.60,.80,1,1,2,2,2,2]
