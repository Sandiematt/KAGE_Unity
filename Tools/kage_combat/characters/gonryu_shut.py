"""Gonryu's blows in The Shut Gate, his first phase (docs/act3-sprite-moves/gonryu.md): both hands on the bar, the boards on him.

Written as closeup.py writes them: a key is a moment of the clip (30 a second), with the source under it and what is laid over the source there. ra rf la lf are his arms in degrees up
from forward, chest and hips how far he is turned to the camera, and anything else is a field of the clip. A level sweep is a turn of weapon_yaw: 180 is behind him, 90 toward us.
"""
from characters.gonryu import SHUT
from closeup import inside

GREAT, AXE = 'Great Sword Pack/great sword ', 'Pro Melee Axe Pack/'
STAND, STAB = AXE+'standing idle', 'Polearm/Bayonet Stab'
CAST, HILT, SINK, WALK = GREAT+'casting', GREAT+'attack', GREAT+'crouching', GREAT+'walk'
LOW = GREAT+'slash (5)'
CHOP = SWING = AXE+'standing melee combo attack ver. 1'
SHIELD = 'Pro Sword and Shield Pack/sword and shield block'
CROSS, KICK = 'Unarmed/Cross Punch', AXE+'standing melee attack kick ver. 2'
FOOT, BUTT, BROW, LEAF, GRIP = ('RightFoot',.6), ('RightHand',.8), ('Head',.8), ('RightArm',.9), [('RightHand',.6),('LeftHand',.6)]

(RA,RF), (LA,LF) = SHUT['arms']
stands = dict(src=(STAND,1), ra=RA, rf=RF, la=LA, lf=LF, blade=SHUT['blade'], weapon_yaw=0, slide=0, chest=43, hips=50, spine=2)
coil = dict(src=(STAB,19), ra=-150, rf=-10, la=-86, lf=-4, blade=4, weapon_yaw=0, chest=62, hips=52, spine=-4)
drive = dict(src=(STAB,34), ra=-38, rf=-6, la=-18, lf=0, blade=1, weapon_yaw=0, chest=12, hips=24, spine=7)
SWUNG = dict(kind='slash', canvas=2.4)

CLIPS = {
    # The end of the bar into his breastbone, from the back leg.
    'gonryu.keepOff': inside([0,5,10,14,14,14,19,22,24,24,32,42,54], {
        0: stands, 14: dict(coil,slide=-4), 19: dict(drive,slide=-5,blade=2), 24: dict(drive,src=(STAB,36),ra=-33,rf=-4,la=-14,slide=-3,blade=0,chest=8,hips=22), 34: dict(drive,src=(STAB,44),ra=-60,la=-36,slide=-2), 54: stands},
        kind='thrust', strikes=[6], cancel=10, canvas=2.4),
    # Down behind the bar, and round along the stones.
    'gonryu.step': inside([0,5,9,11,11,11,17,20,24,29,37,46,56], {
        0: stands,
        11: dict(src=(LOW,13), ra=-126, rf=-44, la=-82, lf=-34, blade=-4, weapon_yaw=158, slide=0, chest=74, hips=58, spine=14),
        17: dict(src=(LOW,20), ra=-62, rf=-36, la=-46, lf=-30, blade=-12, weapon_yaw=16, slide=0, chest=12, hips=28, spine=18),
        20: dict(src=(LOW,22), ra=-56, rf=-34, la=-42, lf=-28, blade=-13, weapon_yaw=0, slide=0, chest=4, hips=24, spine=20),
        29: dict(src=(LOW,26), ra=-62, rf=-36, la=-46, lf=-30, blade=-12, weapon_yaw=-30, slide=0, chest=0, hips=22, spine=20),
        56: stands}, strikes=[6], cancel=9, **{**SWUNG,'kind':'low'}),
    # The front end drops to the deck, he looks up, and rips it into the sky.
    'gonryu.over': inside([0,4,8,8,8,13,15,18,23,29,36,43,50], {
        0: stands,
        8: dict(src=(SINK,18), ra=-80, rf=-50, la=-56, lf=-38, blade=-17, weapon_yaw=0, slide=0, chest=44, hips=48, spine=14, neck=-10),
        13: dict(src=(CAST,26), ra=-40, rf=20, la=-14, lf=30, blade=32, weapon_yaw=0, slide=0, chest=22, hips=30, spine=-2),
        18: dict(src=(CAST,38), ra=-10, rf=74, la=20, lf=86, blade=72, weapon_yaw=0, slide=0, chest=38, hips=38, spine=-9),
        29: dict(src=(CAST,41), ra=-14, rf=72, la=16, lf=84, blade=80, weapon_yaw=0, slide=0, chest=42, hips=42, spine=-9),
        50: stands}, strikes=[5], cancel=9, **SWUNG),
    # Toll Bar: up on its end until it stands over him like a mast, a wait, and down level across the whole road. There it stays.
    'gonryu.tollBar': inside([0,6,12,20,26,26,26,26,33,37,40,43,43,43,43,43,43,55,66,78,90], {
        0: stands,
        12: dict(src=(CAST,22), ra=-30, rf=44, la=0, lf=70, blade=78, weapon_yaw=0, slide=8, chest=44, hips=48, spine=-2),
        26: dict(src=(CAST,40), ra=-14, rf=58, la=26, lf=96, blade=94, weapon_yaw=0, slide=10, chest=46, hips=46, spine=-8),
        33: dict(src=(CAST,58), ra=-10, rf=48, la=22, lf=74, blade=84, weapon_yaw=0, slide=11, chest=36, hips=40, spine=-4),
        37: dict(ra=-14, rf=24, la=6, lf=36, blade=42, weapon_yaw=0, slide=13, chest=18, hips=32, spine=0),
        40: dict(src=(STAB,35), ra=-26, rf=-2, la=-20, lf=0, blade=-2, weapon_yaw=0, slide=15, chest=16, hips=26, spine=-1),
        43: dict(src=(STAB,36), ra=-24, rf=0, la=-18, lf=2, blade=0, weapon_yaw=0, slide=15, chest=16, hips=26, spine=-3),
        66: dict(src=(STAB,41), ra=-27, rf=0, la=-21, lf=2, blade=1, weapon_yaw=0, slide=15, chest=18, hips=28, spine=-3),
        90: stands}, strikes=[9], cancel=18, breathe=[11,12,13,14,15,16], **SWUNG),
    # Closing Time: down behind the near leaf, the bar over his back, and he walks.
    'gonryu.shoulder': inside([0,4,8,12,16,20,24,24,26,29,32,35,38,41,44,48,53,58,63,68], {
        0: stands,
        12: dict(src=(SHIELD,12), ra=-92, rf=66, la=-74, lf=-20, blade=146, weapon_yaw=0, slide=0, behind=1, chest=-6, hips=32, spine=14),
        24: dict(src=(SHIELD,16), ra=-90, rf=70, la=-78, lf=-24, blade=150, weapon_yaw=0, slide=0, behind=1, chest=-26, hips=26, spine=20),
        26: dict(src=(WALK,8), ra=-88, rf=72, la=-80, lf=-24, blade=150, weapon_yaw=0, slide=0, behind=1, chest=-34, hips=12, spine=23),
        46: dict(src=(WALK,28), ra=-86, rf=72, la=-80, lf=-24, blade=150, weapon_yaw=0, slide=0, behind=1, chest=-36, hips=10, spine=24),
        58: dict(src=(WALK,40), ra=-104, rf=20, la=-66, lf=-10, blade=60, weapon_yaw=0, slide=0, behind=.2, chest=20, hips=36, spine=10),
        68: dict(stands,behind=0)}, behind=None, kind='palm', strikes=[9,11,13], cancel=16, limb=('LeftHand',.8), canvas=2.4, hands=['both']+['right']*17+['both']*2),
    # Barred: the bar stood on its end before him, both hands shut round it.
    'gonryu.barred': inside([0,4,8,8,8,8,8,8,8,8,18,27,36], {
        0: dict(stands,plant=0), 4: dict(src=(STAND,4), ra=-84, rf=6, la=-34, lf=26, blade=60, weapon_yaw=0, plant=0, chest=50, hips=54, spine=6),
        8: dict(src=(STAND,8), ra=-52, rf=20, la=-6, lf=40, blade=89, weapon_yaw=0, plant=1, chest=54, hips=56, spine=9),
        18: dict(src=(STAND,12), ra=-64, rf=18, la=-20, lf=36, blade=74, weapon_yaw=0, plant=0, chest=50, hips=54, spine=6),
        36: dict(stands,plant=0)}, kind='none', enter=True, settle=True, strikes=[2], cancel=10, limb=GRIP, breathe=[2,3,4,5,6,7,8,9], canvas=2.0),
    # Timber: the struck wall goes over.
    'gonryu.timber': inside([0,4,8,8,8,12,14,17,17,23,30,38,46], {
        0: dict(src=(STAND,8), ra=-52, rf=20, la=-6, lf=40, blade=90, weapon_yaw=0, slide=-6, chest=54, hips=56, spine=9),
        8: dict(src=(CHOP,46), ra=-30, rf=46, la=8, lf=62, blade=99, weapon_yaw=0, slide=0, chest=50, hips=50, spine=-4),
        12: dict(src=(CHOP,54), ra=-14, rf=14, la=4, lf=22, blade=40, weapon_yaw=0, slide=-2, chest=26, hips=32, spine=6),
        14: dict(src=(SHIELD,13), ra=-34, rf=-14, la=-16, lf=-8, blade=2, weapon_yaw=0, slide=-3, chest=16, hips=28, spine=16),
        17: dict(src=(SHIELD,16), ra=-54, rf=-36, la=-38, lf=-30, blade=-13, weapon_yaw=0, slide=-3, chest=12, hips=26, spine=24),
        24: dict(src=(SHIELD,17), ra=-58, rf=-38, la=-42, lf=-32, blade=-13, weapon_yaw=0, slide=-2, chest=14, hips=28, spine=24),
        46: stands}, strikes=[5], cancel=9, enter=False, **SWUNG),
    # Mind Your Head: level from over his far shoulder.
    'gonryu.head': inside([0,5,10,13,13,13,19,22,26,32,40,48,58], {
        0: stands,
        13: dict(src=(SWING,74), ra=4, rf=140, la=-60, lf=96, blade=4, weapon_yaw=-166, slide=0, chest=76, hips=56, spine=-2),
        19: dict(src=(SWING,85), ra=-34, rf=6, la=-24, lf=12, blade=-2, weapon_yaw=-24, slide=6, chest=26, hips=34, spine=0),
        22: dict(src=(SWING,88), ra=-36, rf=0, la=-28, lf=4, blade=-3, weapon_yaw=0, slide=8, chest=20, hips=30, spine=-2),
        32: dict(src=(STAB,40), ra=-40, rf=-4, la=-30, lf=0, blade=-3, weapon_yaw=34, slide=-2, chest=30, hips=34, spine=0),
        58: stands}, strikes=[6], cancel=9, **SWUNG),
    # The Watch Is Called: a stride and the bar, a stride and the bar.
    'gonryu.watch': inside([0,4,8,12,12,12,15,20,23,27,31,33,38,41,41,48,56,64], {
        0: stands, 12: dict(coil,slide=-6), 20: dict(drive,slide=-9), 23: dict(drive,src=(STAB,36),slide=-8),
        31: dict(coil,src=(WALK,22),slide=-6,chest=56,spine=2), 33: dict(coil,src=(WALK,24),slide=-6,chest=56,spine=2),
        38: dict(drive,slide=-6), 41: dict(drive,src=(STAB,37),ra=-34,la=-14,slide=-4,chest=8), 48: dict(drive,src=(STAB,43),ra=-56,la=-34,slide=-3), 64: stands},
        kind='thrust', strikes=[7,12], cancel=15, canvas=2.4),

    # ---- chest to chest
    # The near leaf swung like a door, and the cap behind it.
    'gonryu.whoGoes': inside([0,4,8,8,8,12,14,18,23,23,23,27,30,35,41,48], {
        0: stands,
        8: dict(src=(STAB,19), ra=-116, rf=34, la=-44, lf=52, blade=108, weapon_yaw=0, slide=0, chest=80, hips=48, spine=-5, blow=LEAF),
        12: dict(src=(STAB,33), ra=-66, rf=66, la=-84, lf=30, blade=120, weapon_yaw=0, slide=0, chest=-22, hips=16, spine=11),
        14: dict(src=(STAB,35), ra=-62, rf=68, la=-88, lf=26, blade=122, weapon_yaw=0, slide=0, chest=-28, hips=12, spine=13),
        23: dict(src=(CROSS,14), ra=-94, rf=40, la=-34, lf=58, blade=104, weapon_yaw=0, slide=0, chest=36, hips=34, spine=-18, neck=-13, blow=BROW),
        27: dict(src=(STAB,32), ra=-112, rf=20, la=-66, lf=34, blade=116, weapon_yaw=0, slide=0, chest=22, hips=22, spine=30, neck=30),
        30: dict(src=(STAB,34), ra=-114, rf=18, la=-70, lf=30, blade=118, weapon_yaw=0, slide=0, chest=20, hips=20, spine=34, neck=34),
        48: stands}, kind='palm', strikes=[5,11], cancel=13, head='free', hands=['both']+['right']*13+['both']*2, canvas=2.2),
    # A heel on his foot, and the bar's short end while he looks down.
    'gonryu.doorstep': inside([0,4,8,8,12,14,18,22,22,22,26,28,34,40,46], {
        0: stands,
        8: dict(src=(KICK,19), rt=46, rs=-70, ra=-104, rf=-6, la=-54, lf=20, blade=22, weapon_yaw=0, slide=0, chest=46, hips=44, spine=-5, blow=FOOT),
        12: dict(src=(KICK,19), rt=-54, rs=-80, sole=20, lt=-108, ls=-126, ra=-106, rf=-8, la=-60, lf=10, blade=26, weapon_yaw=0, slide=0, chest=36, hips=28, spine=14),
        14: dict(src=(KICK,20), rt=-54, rs=-82, sole=20, lt=-108, ls=-128, ra=-106, rf=-8, la=-62, lf=8, blade=26, weapon_yaw=0, slide=0, chest=34, hips=26, spine=16),
        22: dict(src=(STAB,22), ra=-140, rf=-34, la=-52, lf=60, blade=150, weapon_yaw=0, slide=8, chest=60, hips=44, spine=0, blow=BUTT),
        26: dict(src=(STAB,34), ra=-34, rf=-4, la=-84, lf=30, blade=172, weapon_yaw=0, slide=10, chest=2, hips=20, spine=11),
        28: dict(src=(STAB,36), ra=-30, rf=0, la=-88, lf=26, blade=174, weapon_yaw=0, slide=10, chest=-2, hips=18, spine=12),
        46: stands}, kind='palm', strikes=[4,10], cancel=12, hands=['both']*6+['right']*7+['both']*2, canvas=2.2),
    # The bar shot into him upright, and dropped on his collar.
    'gonryu.bolted': inside([0,4,7,7,10,12,17,21,21,24,27,33,39,45], {
        0: stands,
        7: dict(src=(HILT,11), ra=-124, rf=46, la=-92, lf=60, blade=86, weapon_yaw=0, slide=-6, chest=52, hips=48, spine=-2),
        10: dict(src=(SHIELD,13), ra=-36, rf=20, la=-6, lf=32, blade=84, weapon_yaw=0, slide=-6, chest=22, hips=28, spine=8),
        12: dict(src=(SHIELD,14), ra=-32, rf=22, la=-2, lf=34, blade=84, weapon_yaw=0, slide=-6, chest=20, hips=26, spine=9),
        21: dict(src=(CAST,34), ra=10, rf=84, la=40, lf=100, blade=98, weapon_yaw=0, slide=0, chest=42, hips=42, spine=-10),
        24: dict(src=(SHIELD,12), ra=-20, rf=-14, la=2, lf=0, blade=104, weapon_yaw=0, slide=-4, chest=20, hips=28, spine=18),
        27: dict(src=(SHIELD,16), ra=-44, rf=-30, la=-24, lf=-20, blade=108, weapon_yaw=0, slide=-4, chest=16, hips=26, spine=26),
        45: stands}, kind='palm', strikes=[4,9], cancel=11, limb=GRIP, canvas=2.2),
    # Shut Out: the whole bar flat against his chest, and out.
    'gonryu.shutOut': inside([0,4,8,8,12,14,14,20,27,34,40], {
        0: stands,
        8: dict(src=(HILT,12), ra=-122, rf=54, la=-98, lf=68, blade=88, weapon_yaw=0, slide=-6, chest=52, hips=50, spine=-6),
        12: dict(src=(SHIELD,14), ra=-20, rf=12, la=6, lf=20, blade=86, weapon_yaw=0, slide=-6, chest=22, hips=26, spine=11),
        20: dict(src=(SHIELD,16), ra=-28, rf=10, la=-2, lf=18, blade=85, weapon_yaw=0, slide=-6, chest=24, hips=28, spine=12),
        40: stands}, kind='palm', strikes=[4], cancel=7, limb=GRIP, canvas=2.2),
}
CLIPS['gonryu.shoulder']['behind'] = [round(v,2) for v in (0,.33,.67,1,1,1,1,1,1,1,1,1,1,1,1,.86,.5,.2,.1,0)]
