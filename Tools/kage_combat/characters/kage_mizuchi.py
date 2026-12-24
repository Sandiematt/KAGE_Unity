"""Kage with Mizuchi, the tide spear (SAN-197): tall behind an upright point, the rear hand driving the shaft through the
guiding one. The whole weapon is a straight line, so every blow shows how far the last third of it reaches.

His models and his silk are in kage_mizuchi_parts.py. slide and hands are read by kage_weapons_parts.py.
"""
from characters.kage import CHARACTER as KAGE
from characters.kage_finishers import join, pose, span
from characters.kage_heavy import techniques
from characters.shiden import clip as timed
from moves_body import CLIPS as BODY, laid

# Kage's own None would keep each source's turn. The packs need turning into his stance (stance.py).
BASE = {k:v for k,v in KAGE.items() if k!='stance'}

AXE = 'Pro Melee Axe Pack/standing '
GREAT = 'Great Sword Pack/great sword '
SHIELD = 'Pro Sword and Shield Pack/sword and shield '
STAB = 'Polearm/Bayonet Stab'
CUT = 'Thrust Slash'
POKE = 'Agile/Stabbing'
CROUCH = 'Pro Melee Axe Pack/crouch to standing idle'

JUMP = AXE+'jump'
AIR = GREAT+'jump attack'
SIDE = -12      # how far the spear leans from the camera
AHEAD = -8      # the same in a thrust: the point is all but in the picture

# Legs of a blow in the air: tucked, because physics gives the height.
TUCKED = dict(RightUpLeg=(-28,.9), RightLeg=(-122,.9), LeftUpLeg=(-52,.9), LeftLeg=(-118,.9))

def clip(frames, point=None, lead=-14, **fields):
    """shiden.py's clip with the left shoulder brought forward (lead, degrees) until the last exposure, so that hand reaches the haft."""
    spec = timed(frames,point=point,**fields)
    if lead is not None:
        spec['point'] = {'LeftShoulder':(lead,[.95 if f!=frames[-1] else 0 for f in frames]), **spec.get('point',{})}
    return spec


# How the weapon goes over with him and comes to rest (moves_body.py)
FALLS = laid(52,1.5)

CLIPS = {
    # Upright behind the spear, the point ahead of his eyes.
    'Idle': dict(source=AXE+'idle', frames=[1,10,19,28,37,47], blade=[52,53,54,54,54,53], loop=True, fps=12, cancel=0, period=55,
                 weapon_yaw=SIDE, stand=dict(front=23, back=21, reach=.985, flat=True), bend=dict(Spine=-9)),
    'Walk': dict(source=AXE+'walk forward', frames=[1,6,11,16,21,26,31,36], blade=[54,55,56,56,54,55,56,55], loop=True, cancel=0, period=40,
                 weapon_yaw=SIDE, bend=dict(Spine=-9)),
    # The point goes first, low and level, and the rear hand carries the weight.
    'Run': dict(source=AXE+'run forward', frames=[1,4,7,10,13,16,19], blade=[6,8,9,7,6,8,9], loop=True, cancel=0, period=22,
                weapon_yaw=-10, slide=-4, bend=dict(Spine=4),
                point=dict(RightArm=(-100,.9), RightForeArm=(8,.9), LeftArm=(-56,.8), LeftForeArm=(0,.8))),
    # The shaft across him from the hip to over his brow.
    'Block': dict(moves=['spear.guardRaise'], source=[(0,AXE+'idle',1),(7,AXE+'block idle',1),(20,AXE+'block idle',14)], frames=[0,3,7,10], blade=[52,76,98,98], cancel=0,
                  weapon_yaw=-10, stand=dict(front=21, back=22, reach=.93, flat=True)),
    # The shaft is snapped out against the blow and springs back.
    'Parry': dict(source=AXE+'block react large', frames=[1,3,6,9,30,41], blade=[92,62,72,86,82,66], cancel=3, settle=True, weapon_yaw=-10,
                  stand=dict(front=21, back=22, reach=.93, flat=True)),
    # Tide Turn: the shaft laid level across the line of attack, the point on the foe.
    'IronGuard': clip([0,4,7,10,13,16,20,26], moves=['spear.counterGuard'], lead=None, source=[(0,AXE+'idle',1),(4,AXE+'block idle',1),(16,AXE+'block idle',13),(26,AXE+'idle',20)],
                      cancel=6, settle=True, weapon_yaw=-10, stand=dict(front=22, back=23, reach=.95, flat=True),
                      point=dict(RightArm=({0:0,4:-150,16:-150,26:0},{0:0,4:.9,16:.9,20:.5,26:0}), RightForeArm=({0:0,4:0,16:0,26:0},{0:0,4:.9,16:.9,20:.5,26:0})),
                      blade={0:52,4:21,16:23,20:36,26:52}, slide={0:0,4:-5,16:-5,26:0}),
    'HitRecoil': dict(source=AXE+'react large gut', frames=[3,7,11,17,29,45], blade=[50,36,26,26,36,50], cancel=4, settle=True, weapon_yaw=SIDE,
                      stand=dict(front=20, back=24, reach=.96), bend=dict(Spine=[-9,-20,-26,-20,-14,-9])),
    'Crouch': dict(source='Pro Magic Pack/Crouch Idle', frames=[1,8,15,22,29,36], blade=[24,25,26,26,25,24], loop=True, fps=12, cancel=0, weapon_yaw=SIDE, slide=-4,
                   point=dict(RightArm=(-120,.85), RightForeArm=(-30,.85))),
    'Jump': dict(source=JUMP, frames=[7,13,19,25,31,37,45], blade=[50,40,46,56,48,40,48], cancel=1, weapon_yaw=SIDE),
    # Both feet leave the deck, and the point stays on the foe all the way back.
    'BackStep': dict(moves=['backflip'], source='Agile/Standing Dodge Backward', frames=[3,8,12,17,22,28,36,48], blade=[30,20,14,12,14,20,36,50], slide=[0,-6,-8,-8,-8,-6,-2,0],
                     cancel=6, settle=True, weapon_yaw=-10, bend=dict(Spine=[0,-4,-6,-6,-2,2,0,-6])),
    # His own fall and rise, from the approved sheets, with the spear run out ahead of him along the deck.
    'Death': dict(BODY['Death'], hands='right', weapon_yaw=SIDE, blade=FALLS['Death']),
    'Launched': dict(BODY['Launched'], hands='right', weapon_yaw=SIDE, blade=FALLS['Launched']),
    'GetUp': dict(BODY['GetUp'], moves=[], hands=['right']*6+['both']*4, weapon_yaw=SIDE, blade=FALLS['GetUp']),

    # ---- the seven techniques, on the weapon button
    # Needle Thrust: coiled over the back leg with the shaft drawn through the guiding hand, then the whole length of it.
    'spear.thrust': clip([13,17,19,19,35,37,37,43,51,61], source=STAB, kind='thrust', strikes=[4], cancel=7, weapon_yaw=AHEAD,
                         stand=dict(front=26, back=26, reach=.985),
                         blade={13:42,17:14,19:5,35:4,37:3,43:12,51:34,61:52}, slide={13:-4,17:-14,19:-18,35:11,37:13,43:6,51:2,61:0}),
    # Twin Fang: the shin, then the rear hand drops and the point flicks up into the throat.
    'spear.twinFang': clip([1,1,5,6,12,17,19,19,26,34], source=[(1,SHIELD+'attack (2)',1),(19,SHIELD+'attack (2)',19),(34,AXE+'idle',1)], kind='thrust', strikes=[2,5], cancel=8, weapon_yaw=AHEAD,
                           bend=dict(Spine={1:0,5:14,6:14,12:0,17:-6,19:-6}),
                           point=dict(RightArm=({1:-100,5:-76,6:-76,12:-120,17:-46,19:-50},{1:.5,5:.85,12:.7,17:.85,19:.85,26:.3,34:0}), RightForeArm=({1:-20,5:-18,6:-18,12:0,17:12,19:12},{1:.5,5:.85,12:.7,17:.85,19:.85,26:.3,34:0})),
                           blade={1:-8,5:-15,6:-15,12:14,17:21,19:22,26:36,34:52},
                           chest_yaw={1:36,5:42,6:42,12:44,17:36,19:36,34:43}, stance_yaw={1:36,5:40,17:36,34:50}, slide={1:-8,3:-12,5:10,6:10,12:-14,17:11,19:10,26:2,34:0}),
    # Crescent Whip-Cleave: thrown up behind his head and whipped down through the foe in one wide arc.
    'spear.crescentCleave': clip([67,69,73,75,75,81,85,85,92,101,112], source=AXE+'melee combo attack ver. 2', kind='slash', strikes=[5], cancel=8, weapon_yaw=AHEAD,
                                 chest_yaw={67:44,73:44,75:42,81:34,85:32,92:34,112:43},
                                 point=dict(RightArm=({75:0,81:-40,85:-50,92:-60},{75:0,81:.9,85:.9,92:.5,101:0}), RightForeArm=({75:0,81:0,85:-14,92:-10},{75:0,81:.9,85:.9,92:.5,101:0})),
                                 blade={67:80,69:98,73:122,75:128,81:8,85:-17,92:-12,101:20,112:52}, slide={67:0,75:-4,81:6,85:9,92:6,101:0}),
    # Dragon Piercer: down behind a level shaft, and everything he has goes into the point.
    'spear.lunge': clip([1,5,8,8,8,25,28,28,31,40,74], source=CUT, kind='thrust', strikes=[5], cancel=9, blend=[9], weapon_yaw=AHEAD,
                        stand=dict(front=36, back=34, reach=.97), stance_yaw={1:50,8:60,25:34,31:34,40:40,74:50}, chest_yaw={1:43,8:58,25:34,31:34,40:36,74:43},
                        bend=dict(Spine={1:0,8:10,25:18,31:18,40:8,60:0}),
                        point=dict(RightArm=({8:0,25:-30,31:-34,40:-60},{8:0,25:.95,31:.95,40:.5,60:0}), RightForeArm=({8:0,25:2,31:2,40:-10},{8:0,25:.95,31:.95,40:.5,60:0}),
                                   LeftArm=({1:-40,8:-40,25:-20,40:-30},{1:0,8:.5,25:.6,40:.4,60:0})),
                        blade={1:40,5:12,8:3,25:1,31:0,40:16,74:52}, slide={1:-2,5:-14,8:-20,25:13,31:13,40:4,60:0}),
    # Riverbed Sweep: a leap down onto the back leg and the shaft goes round flat, a hand's breadth over the deck.
    'spear.sweep': clip([19,22,25,25,31,33,33,39,49,64], source=AXE+'melee attack 360 low', kind='low', strikes=[4], cancel=7,
                        chest_yaw={19:50,22:56,25:60,31:36,33:34,39:36,49:40,64:43}, stance_yaw={19:50,22:56,25:60,31:40,33:40,39:44,49:48,64:50},
                        bend=dict(Spine={19:4,25:12,31:14,39:6,49:0}),
                        point=dict(RightArm=({19:-120,22:-150,25:-158,31:-62,39:-80},{19:.7,22:.95,25:.95,31:.95,39:.7,49:0}), RightForeArm=({19:-60,22:-120,25:-140,31:-22,39:-30},{19:.7,22:.95,25:.95,31:.95,39:.7,49:0})),
                        blade={19:36,22:6,25:2,31:-9,39:0,49:26,64:50}, weapon_yaw={19:-12,22:60,25:128,31:4,33:-10,39:-20,49:-16,64:-12}, slide={19:0,25:-2,31:8,33:9,39:4,49:0}),
    # Vaulting Skewer: he runs onto the thrust.
    'spear.dashSkewer': clip([0,4,7,9,12,12,18,26], moves=['spear.stepPoke'], source=[(0,AXE+'run forward',7),(4,STAB,20),(7,STAB,33),(12,STAB,38),(26,STAB,60)], kind='thrust', strikes=[2], cancel=6, weapon_yaw=AHEAD,
                             stand=dict(front=32, back=30, reach=.985), bend=dict(Spine={0:8,4:6,7:16,12:16,18:6,26:0}),
                             point=dict(RightArm=({4:0,7:-24,12:-26,18:-50},{4:0,7:.9,12:.9,18:.4,26:0}), RightForeArm=({4:0,7:4,12:4,18:0},{4:0,7:.9,12:.9,18:.4,26:0})),
                             blade={0:12,4:4,7:3,12:2,18:24,26:52}, slide={0:-10,4:-18,7:11,12:13,18:6,26:0}),
    # Rising Serpent: out of a crouch and up into the sky.
    'spear.vault': clip([25,31,31,35,37,37,49,67,81], source=AXE+'melee attack backhand', kind='thrust', strikes=[3], cancel=6, weapon_yaw=AHEAD, stance_yaw={25:50,31:46,35:36,49:40,81:50}, chest_yaw={25:48,31:46,35:34,49:38,81:43},
                        point=dict(RightArm=({25:-125,31:-120,35:14,37:24,49:-20},{25:.9,31:.9,35:.95,37:.95,49:.5,67:0}), RightForeArm=({25:-40,31:-20,35:40,37:46,49:20},{25:.9,31:.9,35:.95,37:.95,49:.5,67:0})),
                        blade={25:36,31:46,35:60,37:62,49:60,67:54,81:52}, slide={25:-8,31:-18,35:10,37:12,49:6,67:0}),

    # ---- pokes, on the punch button
    # A snap of the arm and the shaft, his weight kept back.
    'spear.jab': clip([12,18,18,30,34,34,49,56], source=POKE, kind='thrust', strikes=[3], cancel=5, weapon_yaw=AHEAD, stand=dict(front=23, back=22, reach=.985), chest_yaw={12:43,18:50,30:36,34:36,49:40,56:43},
                      point=dict(RightArm=({12:-120,18:-150,30:-28,34:-28,49:-80},{12:.5,18:.9,30:.95,34:.95,49:.7,56:0}), RightForeArm=({12:-20,18:-6,30:4,34:4,49:-10},{12:.5,18:.9,30:.95,34:.95,49:.7,56:0})),
                      blade={12:44,18:18,30:9,34:9,49:36,56:52}, slide={12:0,18:-12,30:8,34:9,49:2,56:0}),
    # Over the guard at the throat, from below.
    'spear.poke2': clip([16,19,19,33,36,36,47,61], source=STAB, kind='thrust', strikes=[3], cancel=5, weapon_yaw=AHEAD, bend=dict(Spine={16:4,19:8,33:-14,36:-16,47:-6,61:0}),
                        point=dict(RightArm=({19:0,33:2,36:4,47:-40},{19:0,33:.9,36:.9,47:.3,61:0}), RightForeArm=({19:0,33:28,36:30,47:0},{19:0,33:.9,36:.9,47:.3,61:0})),
                        blade={16:26,19:18,33:32,36:34,47:42,61:52}, slide={16:-8,19:-18,33:9,36:11,47:4,61:0}),
    # Crouched, at the shins.
    'spear.lowPoke': clip([0,3,3,6,8,8,12,18], source=[(0,CROUCH,9),(3,CROUCH,2),(6,CROUCH,1),(8,CROUCH,2),(18,CROUCH,14)], kind='thrust', strikes=[3], cancel=5, weapon_yaw=AHEAD,
                          point=dict(RightArm=({0:0,3:-150,6:-62,8:-62,12:-90},{0:0,3:.9,6:.95,8:.95,12:.5,18:0}), RightForeArm=({0:0,3:-20,6:-12,8:-12,12:-20},{0:0,3:.9,6:.95,8:.95,12:.5,18:0})),
                          bend=dict(Spine={0:0,3:6,6:18,8:18,12:8,18:0}), blade={0:30,3:-4,6:-9,8:-9,12:10,18:42}, slide={0:0,3:-16,6:10,8:11,12:4,18:0}),
    # The spear stood on its point and driven into a body on the ground.
    'spear.skewer': clip([9,13,17,19,19,27,31,31,43,61], source=AXE+'melee attack downward', kind='thrust', strikes=[5], cancel=8, weapon_yaw=AHEAD, chest_yaw={9:43,17:46,19:44,27:20,31:20,43:34,61:43},
                         point=dict(RightArm=({17:164,19:160,27:-8,31:-14,43:-50},{13:0,17:.6,19:.7,27:.95,31:.95,43:0}), RightForeArm=({17:100,19:96,27:-30,31:-34,43:-20},{13:0,17:.6,19:.7,27:.95,31:.95,43:0})),
                         bend=dict(Spine={9:0,17:-10,19:-10,27:22,31:26,43:8,61:0}), blade={9:66,13:88,17:100,19:98,27:-34,31:-40,43:8,61:52}, slide={9:0,17:-10,19:-12,27:2,31:4,43:0}),
    # Tide Riposte: straight back down the line of the turned shaft, his whole body behind it.
    'spear.counterThrust': clip([19,27,29,29,31,38,74], source=CUT, kind='thrust', strikes=[1], cancel=5, blend=[5], weapon_yaw=AHEAD,
                                stand=dict(front=30, back=30, reach=.985), stance_yaw={19:44,27:30,31:30,43:38,74:50}, chest_yaw={19:40,27:32,31:32,43:38,74:43},
                                point=dict(RightArm=({19:0,27:-12,31:-14,38:-50},{19:0,27:.95,31:.95,38:.8,74:0}), RightForeArm=({19:0,27:2,31:2,38:-20},{19:0,27:.95,31:.95,38:.8,74:0})),
                                bend=dict(Spine={19:0,27:10,31:10,43:4,58:0}),
                                blade={19:16,27:3,31:3,38:24,74:52}, slide={19:-12,27:12,31:12,38:4,74:0}),

    # ---- kicks, the spear upright out of the way
    'spear.kick': clip([11,16,16,21,23,23,27,34,42], lead=None, moves=['spear.pushKick'], source=AXE+'melee attack kick ver. 1', kind='kick', strikes=[3], cancel=6, limb=('RightFoot',.84), weapon_yaw=SIDE,
                       blade={11:66,16:84,21:96,23:98,27:86,34:62,42:52}),
    # Down on the far heel, the near leg along the deck.
    'spear.lowKick': clip([0,3,3,6,8,8,12,18], lead=None, source=[(0,CROUCH,9),(3,CROUCH,3),(6,CROUCH,1),(8,CROUCH,2),(18,CROUCH,15)], kind='kick', strikes=[3], cancel=5, limb=('RightFoot',.84), weapon_yaw=SIDE,
                          point=dict(RightUpLeg=({0:-8,3:-4,6:-14,8:-14,12:-8},{0:0,3:.9,6:1,8:1,12:.8,18:0}), RightLeg=({0:-96,3:-90,6:-12,8:-11,12:-90},{0:0,3:.9,6:1,8:1,12:.8,18:0}),
                                     RightFoot=({0:0,3:0,6:50,8:50,12:0},{0:0,3:0,6:1,8:1,12:0}), LeftFoot=(-42,.6)),
                          bend=dict(Spine={0:0,3:0,6:-10,8:-10,12:0}), blade={0:58,3:72,6:80,8:80,12:70,18:54}),

    # ---- in the air
    'spear.airPoke': clip([17,21,21,31,33,33,37,41], source=AIR, kind='thrust', strikes=[3], cancel=5, settle=False, ground='body', air=True, weapon_yaw=AHEAD, stance_yaw={17:40,31:32,41:36}, chest_yaw={17:46,21:50,31:34,41:36}, bend=dict(Spine={17:-4,21:-6,31:12,33:14,41:4}),
                          point=dict(RightArm=({17:-160,21:-165,31:-14,33:-16,41:-40},{17:.6,21:.8,31:.95,33:.95,41:.7}), RightForeArm=({17:20,21:0,31:-22,33:-24,41:-20},{17:.6,21:.8,31:.95,33:.95,41:.7}), **TUCKED),
                          blade={17:40,21:10,31:-28,33:-32,41:-26}, slide={17:0,21:-14,31:8,33:9,41:4}),
    # Falling Dragon: he hangs behind the point and comes down with it.
    'spear.airDive': clip([19,23,31,33,35,35,37,39], hands=['right']*2+['both']*6, source=AIR, kind='thrust', strikes=[2], cancel=6, settle=False, ground='body', air=True, weapon_yaw=AHEAD, stance_yaw={19:40,31:34,39:34}, bend=dict(Spine={19:0,23:0,31:26,39:26}),
                          point=dict(RightArm=({19:-170,23:-190,31:-330,39:-334},{19:.6,23:.8,31:.95,39:.95}), RightForeArm=({19:60,23:110,31:-44,39:-46},{19:.6,23:.8,31:.95,39:.95}),
                                     LeftArm=({19:-24,23:-14,31:-30},{19:.9,23:.9,31:0}), LeftForeArm=({19:-8,23:0,31:-30},{19:.9,23:.9,31:0}),
                                     RightUpLeg=({19:-60,23:-60,31:-150,39:-152},.9), RightLeg=({19:-120,23:-120,31:-168,39:-170},.9), LeftUpLeg=({19:-40,23:-40,31:-70,39:-70},.9), LeftLeg=({19:-110,23:-110,31:-140,39:-142},.9)),
                          blade={19:52,23:44,31:-57,39:-60}, slide={19:0,23:-8,31:12,39:12}),
    # Wave Crest: down through the foe and straight back up.
    'spear.airSweep': clip([19,25,25,31,33,37,41,43,43,49], hands=['right']*3+['both']*7, source=[(19,AIR,19),(33,AIR,33),(41,AIR,31),(49,AIR,37)], kind='slash', strikes=[3,6], cancel=8, settle=False, ground='body', air=True, weapon_yaw=AHEAD, stance_yaw={19:40,31:34,49:36}, chest_yaw={19:44,25:46,31:32,49:36},
                           bend=dict(Spine={19:0,25:-6,31:12,33:16,37:14,41:-4,43:-8,49:0}),
                           point=dict(RightArm=({19:170,25:158,31:-10,33:-40,37:-60,41:0,43:14,49:-30},{19:.8,25:.95,31:.95,43:.95,49:.6}), RightForeArm=({19:110,25:130,31:-8,33:-24,37:-30,41:24,43:36,49:0},{19:.8,25:.95,31:.95,43:.95,49:.6}),
                                      LeftArm=({19:-30,25:-20,31:-30},{19:.9,25:.9,31:0}), LeftForeArm=({19:-10,25:-4,31:-30},{19:.9,25:.9,31:0}), **TUCKED),
                           blade={19:70,25:138,31:-6,33:-24,37:-26,41:26,43:38,49:30}, slide={19:0,25:0,31:8,33:8,37:0,41:10,43:8,49:0}),

    # The spear stays in his rear hand and the other one throws. The game draws the knife.
    'Kunai': dict(moves=['kunai'], source=AXE+'idle', kind='palm', frames=[1,4,6,8,18], blade=[52,56,58,58,53], strikes=[1], cancel=4, hands=['right']*5, weapon_yaw=SIDE,
                  limb=('LeftHand',.27), stand=dict(front=24, back=23, reach=.97, flat=True), bend=dict(Spine=[-9,0,0,-4,-9]),
                  point=dict(LeftArm=([212,-24,-22,-52,0],[1,1,1,1,0]), LeftForeArm=([196,14,14,0,0],[1,1,1,1,0]))),
}

KICK = AXE+'melee attack kick ver. 1'
KNEEL = 'Pro Magic Pack/Standing Idle To Crouch'
AIRBORNE = dict(TUCKED)


def finisher(clips):
    """
    A sub-boss's knockout with the spear (FinisherSpearImpale, Finishers.cs), after the reference spear combo: 84 exposures, 5.6 seconds.

    The knee up and the stomp (6); down low, then the spear whipped from low to high over his head; torn up off the deck (22), Crescent
    Whip-Cleave (28), the Riverbed Sweep round across him (35) and the Dragon Piercer through him (42); the point planted in the deck and up the
    shaft, over at the top with the point cocked down, and head first after it through the foe into the deck (65). His hands are empty from there:
    over onto the butt of it, a backflip off it, the three-point landing (75), and slowly up onto one knee. The game gives the height
    (ground='body' in the air) and plants the spear it leaves in the foe.
    """
    tucked = lambda weights: {bone: (aim, weights) for bone, (aim, _) in AIRBORNE.items()}
    return join(
        # the knee as high as his chest, and down on the deck with all his weight behind the heel
        pose(KICK, [11, 13, 15, 16, 17], blade=[52, 56, 62, 68, 72], weapon_yaw=SIDE),
        pose(JUMP, [36, 39], blade=[30, -6], weapon_yaw=AHEAD, bend=dict(Spine=[6, 14])),
        # sunk low behind the spear, its point by the deck
        pose(CROUCH, [2, 1, 1, 1, 1], blade=[-10, -14, -16, -16, -16], weapon_yaw=AHEAD, bend=dict(Spine=[14, 18, 18, 18, 18])),
        # up out of it, the spear whipped from low to high and over his head
        pose(CROUCH, [2, 5, 9, 13, 17, 17, 17], blade=[-10, 30, 80, 110, 128, 132, 130], weapon_yaw=AHEAD, slide=[0, -6, -10, -14, -16, -16, -14],
             bend=dict(Spine=[14, 8, 0, -6, -10, -10, -8])),
        # dropped to the deck and torn up off it, sparks behind the point
        span(clips, 'spear.vault', 0, 5, 6, blade=[60, -20, -30, 58, 70, 76]),
        # Crescent Whip-Cleave, down through him
        span(clips, 'spear.crescentCleave', 2, 7, 6),
        # the Riverbed Sweep: down on the back leg, and the shaft round flat past the camera, across him
        span(clips, 'spear.sweep', 0, 4, 5),
        # the Dragon Piercer, low and level through him
        span(clips, 'spear.lunge', 0, 5, 7),
        span(clips, 'spear.lunge', 6, 6, 1),
        # the point stood in the deck ahead of him
        span(clips, 'spear.skewer', 0, 5, 6, blade=[40, 70, 90, 80, -50, -66]),
        # up the planted shaft, pulled free and swung up with him, tipping over at the top with the point cocked down at the foe
        pose(JUMP, [9, 11, 13, 15, 17, 19, 21, 23, 25, 26, 27], ground=['foot']+['body']*10, air=[0]+[1]*10, weapon_yaw=AHEAD,
             blade=[-70, -80, -86, -88, -88, -80, -66, -50, -48, -54, -58], slide=[0, 10, 20, 24, 24, 14, 0, -6, -10, -12, -14],
             hands=['both']*11, point=tucked([0, 0, .9, .9, .9, .9, .9, .9, .9, .9, .9]), bend=dict(Hips=[0, 0, 0, 0, 0, 5, 10, 25, 45, 60, 70])),
        # head first after the point, and through him into the deck. On the blow itself the spear is the foe's: the game draws it from there
        span(clips, 'spear.airDive', 0, 4, 5, ground='body', air=1, blade=[-66, -78, -86, -89, -90], slide=[0, 6, 12, 18, 24], carry=['hand']*4+['none'],
             bend=dict(Hips=[90, 120, 145, 165, 178])),
        # over onto the butt of it, his hands empty: the spear is the foe's now
        pose(CROUCH, [1, 1, 1], ground='body', air=1, carry='none', point=tucked(.9), bend=dict(Hips=[240, 300, 350])),
        # kicked off it, and backward over
        span(clips, 'BackStep', 1, 6, 6, ground='body', air=1, carry='none', point=tucked([.6, .9, .9, .9, .6, .2]), bend=dict(Hips=[350, 280, 190, 100, 30, 0])),
        # the three-point landing: a hand on the deck, the other flung back
        pose(CROUCH, [1, 1, 1], carry='none',
             point=dict(LeftArm=(-70, .9), LeftForeArm=(-84, .9), RightArm=(-160, .8), RightForeArm=(-150, .8)), bend=dict(Spine=[22, 24, 24])),
        # and slowly up onto one knee
        pose(KNEEL, [17, 17, 16, 16, 15, 15], carry='none',
             point=dict(LeftArm=(-70, [.6, .4, .2, 0, 0, 0]), LeftForeArm=(-84, [.6, .4, .2, 0, 0, 0]), RightArm=(-120, [.5, .4, .3, .2, .1, 0])),
             bend=dict(Neck=[20, 18, 16, 14, 12, 12], Spine=[18, 14, 10, 8, 8, 8])),
        kind='thrust', strikes=[6, 22, 28, 35, 42, 65], cancel=83, settle=False, head='free')


CLIPS['FinisherSpearImpale'] = finisher(CLIPS)

# Clips of his own set with both hands free: the throw, the grab that misses, the roll.
# The other knockout finishers are drawn with empty hands, as the throw is: a sub-boss gets the punches where his set has no FinisherSpearImpale.
BORROWS = {'Throw': ['throw'], 'Grab': ['throwWhiff'], 'Roll': ['roll'],
           'FinisherLegCombo': [], 'FinisherSpinKick': [], 'FinisherKnockoutBlow': [], 'FinisherPunchBarrage': []}

# His own three kicks (KageArts.cs), the weapon riding along in his right hand
CLIPS.update(techniques([66,92,128,158,170,174,172,168,150,120,94,70,53], [70,96,136,162,170,172,172,172,168,158,126,86,54], [60,84,108,128,138,138,134,126,106,80,53], weapon_yaw=SIDE))

CHARACTER = dict(BASE, id='KageMizuchi', clips=CLIPS, borrow=BORROWS, lender='KageCombat', canvas=1.8, out='kage-mizuchi-render', dest='KageMizuchi',
                 manifest='kage_mizuchi_anims.json', dress=('characters.kage_mizuchi_parts','Mizuchi'),
                 weapon=dict(model='tide_spear', hilt=(8,0), tip=(81,.3), hold=(8,34)))
