"""Kage with Shiranui, the twinblade staff (SAN-322): a hand on either side of its middle, the shaft slanting down past the outside of his lead hip, one flame low before
the foe's shins and the other behind his own shoulder. He wins by turning it: what one end began the other ends.

It must not read as Mizuchi or the Yari. Those run through his hands; this turns about its middle between them, so nearly every blow is a half turn, and blade falls by half
turns as well: a cut ends at -20, the reverse at -200, and home is -38 again a whole turn later. Which end lands is worked out by the renderer (blow='both': the one that
is further ahead); the moves say the same with Blade and BladeN.

The model, and how the manifest gets both ends: kage_shiranui_parts.py. The moves, their frames, live ends and cues: docs/weapon-moves/shiranui.md.
"""
import json
from pathlib import Path
import played
from characters.kage_heavy import AXE, AXES, BASE, BORROWS, GREAT, SHIELD, approved, techniques
from characters.kage_hibari import clip
from moves_body import laid

STAB, CROUCH, DODGE = 'Polearm/Bayonet Stab', AXES+'crouch to standing idle', 'Agile/Standing Dodge Backward'
HIGH, COMBO1, COMBO3 = AXE+'melee attack 360 high', AXE+'melee combo attack ver. 1', AXE+'melee combo attack ver. 3'
AIR = GREAT+'jump attack'

FRONT, BACK = 24, 22                    # mm from his hips to each foot
STAND = dict(front=FRONT, back=BACK, reach=.96, flat=True)
CARRY = -38                             # the front blade low ahead, the rear one up behind his shoulder
RU, RF = -124, -30                      # his right arm at rest: upper arm, forearm


def low(reach, sway=0, **more):
    """His feet where the stance has them: reach by source time, 1 a straight leg, and sway, mm his hips go out over them."""
    return dict(front=FRONT, back=BACK, reach=reach, flat=True, sway=sway, **more)


def arm(upper, fore, weight=.95, **left):
    """The right arm aimed in the picture plane, by source time. The left one finds the shaft by itself; lu and lf aim it where it lets go."""
    point = dict(RightArm=(upper,weight), RightForeArm=(fore,weight))
    if left:
        point.update(LeftArm=(left['lu'],left.get('lw',.95)), LeftForeArm=(left['lf'],left.get('lw',.95)))
    return point


GUARD = arm(RU,RF)
FALLS = laid(CARRY,-1,fling=-12)        # how the staff goes over with him and comes to rest (moves_body.py)
# Legs of a blow in the air: tucked, because physics gives the height
TUCKED = dict(RightUpLeg=(-28,.9), RightLeg=(-122,.9), LeftUpLeg=(-52,.9), LeftLeg=(-118,.9))

CLIPS = {
    # ---------------------------------------------------------------- between the blows
    'Idle': dict(source=GREAT+'idle', frames=[1,11,21,32,42,52], blade=[CARRY,CARRY+1,CARRY+1,CARRY+1,CARRY+1,CARRY], loop=True, fps=12, cancel=0, period=62, calm=.6, stand=STAND, bend=dict(Spine=2), point=GUARD),
    'Walk': dict(source=AXE+'walk forward', frames=[1,6,11,16,21,26,31,36], blade=[-37,-36,-35,-36,-37,-36,-35,-36], loop=True, cancel=0, period=40, bend=dict(Spine=2), point=GUARD),
    # Low and level at his side, one blade before him and one behind.
    'Run': dict(source=AXE+'run forward', frames=[1,4,7,10,13,16,19], blade=[-14,-12,-10,-12,-14,-12,-10], loop=True, cancel=0, period=22, bend=dict(Spine=8), hands='right', slide=-6,
                point=arm(-130,-30,.9)),
    'Crouch': dict(source='Pro Magic Pack/Crouch Idle', frames=[1,8,15,22,29,36], blade=[-12,-11,-10,-10,-11,-12], loop=True, fps=12, cancel=0, point=arm(-120,-6,.9)),
    'Jump': dict(source=GREAT+'jump (2)', frames=[3,8,13,18,23,28,34], blade=[CARRY,-20,-4,2,-6,-22,CARRY], cancel=1, ground='body', air=True, point=arm([RU,-112,-104,-100,-106,-116,RU],[RF,-16,0,4,-4,-18,RF],.9)),
    # The wrap goes up before his face, a blade over his brow and one before his knees.
    'Block': dict(moves=['spear.guardRaise','spear.counterGuard'], source=[(0,GREAT+'idle',1),(7,AXE+'block idle',1),(20,AXE+'block idle',14)], frames=[0,3,7,10], blade=[CARRY,14,58,64], cancel=0,
                  stand=dict(STAND,reach=.94), point=arm([RU,-100,-74,-72],[RF,-14,12,14])),
    # The blow is met on the wrap and sets the staff going: once round before him, and home.
    'Parry': dict(source=AXE+'block react large', frames=[1,3,6,9,30,41], blade=[64,24,-60,-160,-330,CARRY-360], cancel=3, settle=True, stand=dict(STAND,reach=.94),
                  slide=[0,-4,-8,-8,-4,0], hands=['both','both','right','right','right','both'], point=arm([-72,-62,-36,-40,-90,RU],[14,12,6,6,-10,RF])),
    'HitRecoil': dict(source=AXE+'react large gut', frames=[3,7,11,17,29,45], blade=[CARRY,-24,-10,-14,-28,CARRY], cancel=4, settle=True, stand=dict(STAND,reach=.95), bend=dict(Spine=[0,-20,-26,-20,-8,2]),
                      point=arm(RU,RF,[.9,.5,.4,.5,.8,.95])),
    'BackStep': dict(moves=['backflip'], source=DODGE, frames=[3,8,12,17,22,28,36,48], blade=[CARRY,-24,-12,-6,-6,-14,-28,CARRY], cancel=6, settle=True, bend=dict(Spine=[0,-4,-6,-6,-2,2,2,2]), point=GUARD),
    'Death': approved('Death',FALLS['Death'],{k:([v[0]]*20,[.95,.7,.4,.15]+[0]*16) for k,v in GUARD.items()},hands='right',slide=[0,-2,-4]+[-6]*17),
    'Launched': approved('Launched',FALLS['Launched'],{k:([v[0]]*10,[.95,.6,.25]+[0]*7) for k,v in GUARD.items()},hands='right',slide=[0,-3]+[-6]*8),
    'GetUp': approved('GetUp',FALLS['GetUp'],{k:([v[0]]*10,[0]*6+[.25,.55,.85,.95]) for k,v in GUARD.items()},hands=['right']*6+['both']*4,slide=[-6]*7+[-4,-2,0],moves=[]),
    'Kunai': dict(moves=['kunai'], source=GREAT+'idle', kind='palm', frames=[1,4,6,8,18], blade=[CARRY,-42,-44,-42,CARRY], strikes=[1], cancel=4, hands=['right']*5, limb=('LeftHand',.27), stand=STAND, bend=dict(Spine=[2,2,2,0,2]),
                  point=dict(RightArm=(RU,.95), RightForeArm=(RF,.95), LeftArm=([212,-24,-22,-52,0],[1,1,1,1,0]), LeftForeArm=([196,14,14,0,0],[1,1,1,1,0]))),

    # ---------------------------------------------------------------- the string
    # Front cut: the front blade up past his ear and down through the foe, both feet where they stand.
    'shiranui.cut': clip([1,8,13,13,18,20,20.6,26,32,39], moves=['spear.crescentCleave'], source=GREAT+'slash', kind='slash', strikes=[4], cancel=6, blow='both', centre='still', stand=low({1:.96,13:.965,20:.945,39:.96},{1:0,13:-5,18:7,21:9,26:7,39:0}),
                         stance_yaw={1:50,13:56,18:32,21:30,39:50}, chest_yaw={1:43,13:54,18:24,21:20,39:43}, bend=dict(Spine={1:2,13:-6,18:12,21:16,39:2}),
                         point=arm({1:RU,8:-140,13:-156,18:-84,21:-78,26:-90,39:RU},{1:RF,8:0,13:20,18:-8,21:-16,26:-24,39:RF}), blade={1:CARRY,8:34,13:84,18:8,20:-12,21:-18,26:-26,39:CARRY}),
    # Reverse cut: the staff goes on the same way round. The front blade dives behind him and the rear one comes over his head and down.
    'shiranui.reverse': clip([33,38,42,46,48,50,50.8,56,62,68,78], moves=['spear.counterThrust','spear.vault'], source=COMBO3, kind='slash', strikes=[5], cancel=7, blow='both', centre='still', stand=low({33:.96,46:.97,50:.945,78:.96},{33:0,42:-4,48:6,50:10,56:8,78:0}),
                             stance_yaw={33:50,42:58,50:26,56:30,78:50}, chest_yaw={33:43,42:60,50:10,56:16,78:43}, bend=dict(Spine={33:2,42:-4,50:14,56:14,78:2}),
                             point=arm({33:RU,38:-190,42:-184,46:-240,48:-330,50:-376,51:-382,56:-400,62:-440,78:RU-360},{33:RF,38:-20,42:40,46:90,48:30,50:-2,51:-8,56:-16,62:-10,78:RF}),
                             blade={33:CARRY,38:-62,42:-94,46:-130,48:-158,50:-180,51:-192,56:-226,62:-300,68:-370,78:CARRY-360}),
    # The same out of a cut that landed: no windup of its own. It begins where the cut stands, and the staff is let go round.
    'shiranui.quick': clip([40,43,46,48.5,50,50.8,56,62,68,78], source=[(40,GREAT+'slash',20.6),(43,COMBO3,43),(78,COMBO3,78)], kind='slash', strikes=[4], cancel=6, blow='both', enter=False, centre='still', stand=low({40:.945,46:.965,50:.93,78:.96},{40:7,46:7,50:13,56:11,78:0}),
                           stance_yaw={40:30,46:44,50:22,56:28,78:50}, chest_yaw={40:20,46:44,50:4,56:14,78:43}, bend=dict(Spine={40:16,46:4,50:18,56:16,78:2}),
                           point=arm({40:-80,43:-190,46:-236,48.5:-340,50:-372,51:-378,56:-398,62:-440,78:RU-360},{40:-16,43:-20,46:70,48.5:18,50:0,51:-6,56:-16,62:-10,78:RF}),
                           blade={40:-20,43:-62,46:-118,48.5:-160,50:-181,51:-193,56:-228,62:-300,68:-370,78:CARRY-360}),
    # Full turn: he goes round with the staff level about him. The front blade comes in out of the turn, and as he sinks the rear one follows it round.
    'shiranui.turn': clip([1,9,14,19,24,29,30,33.5,36.5,37.5,46,51,55,58,58], moves=['spear.twinFang'], source=HIGH, kind='spin', strikes=[5,8], cancel=12, blow='both', head='free',
                          bend=dict(Spine={1:2,9:-4,19:4,29:6,36.5:-10,46:-8,55:0,58:2}, RightUpLeg={46:0,51:-16,55:-14,58:-10}, RightLeg={46:0,51:28,55:26,58:24}), hands=['both','both']+['right']*9+['both']*4,
                          slide={1:0,14:-7,33.5:-7,36.5:-2,46:-6,55:0},
                          point=arm({1:RU,9:-130,14:-100,19:-90,24:-80,29:-38,30:-38,33.5:-60,36.5:-30,37.5:-32,46:-90,55:-120,58:RU},{1:RF,9:-10,14:0,19:0,24:0,29:0,33.5:4,36.5:0,46:-10,58:RF},{1:.95,14:.7,19:.5,24:.7,29:.95,58:.95}),
                          blade={1:CARRY,9:-10,14:-3,29:-3,33.5:-3,36.5:-3,37.5:-4,46:-14,51:-24,55:-34,58:CARRY}, weapon_yaw={1:0,9:-30,14:40,19:150,24:262,29:356,30:372,33.5:470,36.5:538,37.5:552,46:640,51:690,55:714,58:720}),

    # ---------------------------------------------------------------- Weapon and a direction
    # Sliding lead thrust: drawn back past his hip, then the lead foot goes out and the front blade with it.
    'shiranui.lunge': clip([10,14,18,20,26,31,33,38,46,54,65], moves=['spear.thrust','spear.lunge','spear.dashSkewer'], source=STAB, kind='thrust', strikes=[5], cancel=8, blow='both', centre='still',
                           stand=dict(front={10:24,14:24,20:26,26:31,31:34,38:34,46:28,54:24,65:24}, back={10:22,14:22,20:20,26:27,31:34,38:34,46:30,54:23,65:22}, reach={10:.96,20:.95,31:.985,38:.985,65:.96}),
                           stance_yaw={10:50,20:56,31:24,38:26,65:50}, chest_yaw={10:43,20:58,31:12,38:16,65:43}, bend=dict(Spine={10:2,20:2,31:6,65:2}, LeftUpLeg={20:0,25:-16,29:-8,31:0,38:0,44:-20,52:-20,58:0}),
                           point=arm({10:RU,14:-136,20:-160,26:-90,31:-44,38:-48,46:-90,65:RU},{10:RF,20:-6,31:-2,38:-4,46:-14,65:RF}),
                           blade={10:CARRY,14:-20,20:-3,31:-1,38:-2,46:-14,65:CARRY}, slide={10:0,20:-5,31:6,38:6,46:2,65:0}),
    # Retreating reverse cut: he springs back off both feet, and the rear blade comes over his head into the place he has left.
    'shiranui.retreat': clip([3,7,10,13,16.5,18.5,19.5,24,30,38,48], source=DODGE, kind='slash', strikes=[5], ground=['foot','foot',.6,4,5,4.5,3.5,'foot','foot','foot','foot'],
                             stand=dict(front={3:24,7:24,10:26,13:12,16.5:8,19.5:12,24:22,48:22}, back={3:22,7:22,10:16,13:4,16.5:4,19.5:12,24:19.5,48:19.5}, reach={3:.96,7:.93,10:.97,13:.99,18.5:.98,24:.9,30:.9,48:.96}), cancel=8, blow='both',
                             stance_yaw={3:50,10:56,18.5:28,24:32,48:50}, chest_yaw={3:43,10:58,18.5:12,24:20,48:43}, bend=dict(Spine={3:2,10:-6,18.5:16,24:12,48:2}),
                             point=arm({3:RU,7:-150,10:-180,13:-250,16.5:-330,18.5:-372,19.5:-378,24:-400,30:-440,48:RU-360},{3:RF,7:24,10:54,13:90,16.5:34,18.5:2,19.5:-4,24:-16,30:-10,48:RF}),
                             blade={3:CARRY,7:-66,10:-98,13:-134,16.5:-162,18.5:-180,19.5:-192,24:-226,30:-300,38:-370,48:CARRY-360}),
    # Shin sweep: down over both knees, the front blade round outside him a hand over the deck. The rear one stays up by his shoulder all the way.
    'shiranui.sweep': clip([4,9,13,16,18,19.5,20.5,24,30,36,42], moves=['spear.sweep'], source=SHIELD+'slash (5)', kind='low', strikes=[5], cancel=8, blow='both', centre='still', stand=low({4:.96,9:.82,13:.72,19.5:.84,24:.84,30:.88,42:.96},{4:0,13:-3,19.5:10,24:9,42:0}),
                           stance_yaw={4:50,13:58,19.5:34,24:32,42:50}, chest_yaw={4:43,13:62,19.5:22,24:18,42:43}, hands=['both','both','right','right','both','both','both','both','both','both','both'],
                           point=arm({4:RU,9:-130,13:-140,16:-110,19.5:-66,20.5:-68,24:-80,30:-104,42:RU},{4:RF,9:-40,13:-50,16:-40,19.5:-22,24:-26,42:RF}),
                           blade={4:CARRY,9:-24,13:-20,19.5:-21,20.5:-21,24:-22,30:-30,42:CARRY}, weapon_yaw={4:0,9:70,13:140,16:80,18:28,19.5:2,20.5:-10,24:-40,30:-26,42:0}, slide={4:0,13:-6,19.5:0,42:0}),
    # Rising wheel: out of his knees the front blade up through the foe, on over his own head, and the rear one up after it.
    'shiranui.rise': clip([0,3,6,6,9,10,13,16,17,20,26,34], source=[(0,CROUCH,14),(3,CROUCH,6),(6,CROUCH,3),(9,COMBO1,26),(13,COMBO1,32),(17,COMBO1,37),(20,COMBO1,38),(34,GREAT+'idle',2)], kind='slash', strikes=[4,8], cancel=10, blow='both', canvas=1.7,
                          centre='still', stand=low({0:.96,3:.82,6:.74,9:.93,13:.985,17:.995,20:.99,34:.96},{0:0,6:-3,9:6,17:9,20:9,34:0}), stance_yaw={0:50,6:56,9:36,17:32,34:50}, chest_yaw={0:43,6:56,9:22,13:40,17:16,34:43},
                          bend=dict(Spine={0:4,6:18,9:6,17:-8,20:-8,34:2}), slide={0:0,9:0,13:-7,16:-7,17:-3,20:0},
                          hands=['both','both','both','both','both','both','right','right','right','right','both','both'],
                          point=arm({0:RU,3:-120,6:-122,9:-66,10:-50,13:-24,16:-26,17:-22,20:6,26:-60,34:RU},{0:RF,6:-34,9:-10,10:4,13:40,16:10,17:12,20:30,26:0,34:RF},.95,lu=-84,lf=4),
                          blade={0:CARRY,3:-34,6:-32,9:-8,10:18,13:90,16:146,17:166,20:206,26:280,34:CARRY+360}),
    # In the air: the staff goes once round before him, one blade after the other down through the foe.
    'shiranui.wheel': clip([17,22,24,24,29,31,33,36,38,39.5,43,48], moves=['spear.airSweep'], source=[(17,AIR,19),(24,AIR,25),(31,AIR,31),(39,AIR,35),(48,AIR,37)], kind='spin', strikes=[5,8], cancel=10, settle=False, ground='body', air=True, blow='both', canvas=1.7,
                           stance_yaw={17:44,24:50,31:30,39:28,48:40}, chest_yaw={17:44,24:52,31:22,35:34,39:14,48:36}, bend=dict(Spine={17:0,24:-8,31:12,39:18,48:8}),
                           hands=['both','both','both','both','both','both','right','right','both','both','both','both'], slide={17:0,29:0,33:-5,36:-5,38:0},
                           point=dict(arm({17:RU,22:-90,24:-38,31:-60,33:-60,36:-34,38:-26,39.5:-32,43:-80,48:RU+10},{17:RF,22:30,24:70,31:0,33:10,38:0,39.5:-6,43:-20,48:RF}), **TUCKED),
                           blade={17:-20,22:50,24:98,29:34,31:4,33:-24,36:-128,38:-174,39.5:-196,43:-280,48:-382}),

    # ---------------------------------------------------------------- Punch: short work with the middle of it
    # A prod with the front blade, no step and no turn.
    'shiranui.jab': clip([1,6,9,13.5,15,15.8,22,30,37], moves=['spear.jab','spear.stepPoke'], source=GREAT+'attack', kind='thrust', strikes=[4], cancel=6, blow='both', centre='still', stand=low({1:.96,9:.955,15:.955,37:.96},{1:0,9:-4,15:7,22:6,37:0}),
                         stance_yaw={1:50,9:56,15:34,37:50}, chest_yaw={1:43,9:56,15:26,37:43}, bend=dict(Spine={1:2,9:-2,15:10,37:2}),
                         point=arm({1:RU,6:-146,9:-156,13.5:-104,15:-84,16:-84,22:-100,37:RU},{1:RF,6:-20,9:-16,15:-2,22:-14,37:RF}), blade={1:CARRY,6:-20,9:-10,15:2,22:-14,30:-34,37:CARRY}, slide={1:0,9:-3,15:4,22:2,37:0}),
    # The rear blade up from under: the front one goes back over his shoulder, and the far end hooks up under the chin.
    'shiranui.hook': clip([1,5,8,11,14,17,18,24,31,37], moves=['spear.poke2'], source=GREAT+'attack', kind='slash', strikes=[5], cancel=7, blow='both', centre='still', stand=low({1:.96,8:.93,17:.97,37:.96},{1:0,8:-3,17:9,24:7,37:0}),
                          stance_yaw={1:50,8:54,17:30,37:50}, chest_yaw={1:43,8:52,17:14,37:43}, bend=dict(Spine={1:2,8:4,17:2,37:2}),
                          point=arm({1:RU,5:-110,8:-96,11:-58,17:-40,18:-32,24:-40,31:-76,37:RU},{1:RF,5:-6,8:6,11:10,17:6,18:14,24:0,31:14,37:RF}),
                          blade={1:CARRY,5:14,8:66,11:112,14:146,17:172,18:190,24:226,31:300,37:CARRY+360}),
    # The wrap itself: the staff stood upright and both fists put into his chest.
    'shiranui.shove': clip([1,5,8,12,16,17,17.8,24,31,37], source=GREAT+'attack', kind='palm', strikes=[5], cancel=7, limb=[('LeftHand',.5),('RightHand',.5)], centre='still', stand=low({1:.96,12:.95,17:.96,37:.96},{1:0,8:-5,12:-4,17:12,24:9,37:0}),
                           stance_yaw={1:50,12:58,17:36,37:50}, chest_yaw={1:43,12:58,17:34,37:43}, bend=dict(Spine={1:2,12:-6,17:12,37:2}),
                           point=arm({1:RU,8:-120,12:-116,16:-50,17:-34,24:-60,37:RU},{1:RF,8:30,12:30,17:-14,24:0,37:RF}), blade={1:CARRY,5:20,8:62,12:84,17:86,24:70,31:0,37:CARRY}),
    # Down on his heels, the front blade at the shins.
    'shiranui.lowJab': clip([0,3,5,8,10,10.8,15,22], moves=['spear.lowPoke'], source=[(0,CROUCH,12),(3,CROUCH,5),(8,CROUCH,3),(12,CROUCH,4),(22,CROUCH,14)], kind='low', strikes=[4], cancel=6, blow='both', centre='still', stand=low({0:.95,3:.8,10:.76,15:.8,22:.95},{0:0,5:-3,10:8,15:6,22:0}),
                            stance_yaw={0:50,5:56,10:34,22:50}, chest_yaw={0:43,5:56,10:26,22:43}, bend=dict(Spine={0:4,5:8,10:20,15:14,22:4}),
                            point=arm({0:RU,5:-146,8:-100,10:-76,15:-96,22:RU},{0:RF,5:-22,8:-20,10:-14,22:RF}), blade={0:CARRY,5:-18,8:-15,10:-14,15:-20,22:CARRY}, slide={0:0,5:-3,10:4,22:0}),
    # Into a foe on the floor: the staff steep, the front blade straight down before his foot.
    'shiranui.pin': clip([11,15,19,19,23,26,27,37,53,67], moves=['spear.skewer'], source=AXE+'melee attack downward', kind='thrust', strikes=[5], cancel=7, blow='both', centre='still', stand=low({11:.96,19:.98,26:.86,37:.88,67:.96},{11:0,19:-4,26:11,37:9,67:0}),
                         stance_yaw={11:50,19:56,26:34,67:50}, chest_yaw={11:43,19:56,26:28,67:43}, bend=dict(Spine={11:2,19:-8,26:20,37:14,67:2}),
                         point=arm({11:RU,15:-80,19:-6,23:-14,26:-60,37:-80,67:RU},{11:RF,15:40,19:72,23:0,26:-20,37:-20,67:RF}), blade={11:CARRY,15:-34,19:-62,23:-58,26:-46,37:-44,67:CARRY}),
    # In the air: a straight prod down past his own knees.
    'shiranui.airJab': clip([17,20,23,28,31,32,36,41], moves=['spear.airPoke','spear.airDive'], source=AIR, kind='thrust', strikes=[4], cancel=6, settle=False, ground='body', air=True, blow='both', stance_yaw={17:44,23:52,31:32,41:36}, chest_yaw={17:46,23:52,31:28,41:36},
                            bend=dict(Spine={17:0,23:-6,31:14,41:6}), point=dict(arm({17:RU,23:-160,31:-64,32:-64,41:-100},{17:RF,23:10,31:-22,32:-24,41:-30}), **TUCKED), blade={17:-20,23:-16,31:-30,32:-32,41:-34}, slide={17:0,23:-3,31:4,41:2}),

    # ---------------------------------------------------------------- Kick: his other long weapons' own, the staff in one fist behind the leg
    'shiranui.kick': clip([11,16,16,21,23,23,27,34,42], moves=['spear.kick','spear.pushKick','shiranui.push'], source=AXE+'melee attack kick ver. 1', kind='kick', strikes=[3], cancel=6, limb=('RightFoot',.84),
                          hands=['both']+['right']*7+['both'], point=arm({11:RU,16:-152,23:-158,34:-140,42:RU},{11:RF,16:24,23:32,34:0,42:RF},.9), blade={11:CARRY,16:-10,21:8,23:10,27:4,34:-18,42:CARRY}, slide={11:0,16:-6,34:-6,42:0}),
    'shiranui.lowKick': clip([0,3,3,6,8,8,12,18], moves=['spear.lowKick'], source=[(0,CROUCH,9),(3,CROUCH,3),(6,CROUCH,1),(8,CROUCH,2),(18,CROUCH,15)], kind='kick', strikes=[3], cancel=5, limb=('RightFoot',.84), hands=['both']+['right']*6+['both'],
                             point=dict(RightUpLeg=({0:-8,3:-4,6:-14,8:-14,12:-8},{0:0,3:.9,6:1,8:1,12:.8,18:0}), RightLeg=({0:-96,3:-90,6:-12,8:-11,12:-90},{0:0,3:.9,6:1,8:1,12:.8,18:0}),
                                        RightFoot=({0:0,3:0,6:50,8:50,12:0},{0:0,3:0,6:1,8:1,12:0}), LeftFoot=(-42,.6), **arm({0:RU,3:-150,8:-154,18:RU},{0:RF,3:20,8:24,18:RF},.9)),
                             bend=dict(Spine={0:0,3:0,6:-10,8:-10,12:0}), blade={0:CARRY,3:-16,6:14,8:18,12:0,18:CARRY}, slide={0:0,3:-6,12:-6,18:0}),
    'shiranui.airKick': approved('DropKick',[-20,-6,4,14,16,16,10,-16,CARRY],hands='right',slide=-6,air=True),
}
# The three kicks he has with every weapon (KageArts.cs): the staff goes round with him in his right fist
CLIPS.update(techniques([CARRY,-50,-36,-20,-10,-8,-8,-12,-24,-36,-40,CARRY,CARRY],[CARRY,-52,-36,-20,-10,-8,-8,-8,-14,-30,-42,-40,CARRY],[CARRY,-54,-50,-46,-42,-42,-46,-50,-46,-40,CARRY],slide=-6))

# How long each move of ShiranuiMoves.cs is, and its hit windows. Change them there and here together, then draw the clip again: a clip gets its drawings where
# the time goes. Once played_kage.json has an entry KageShiranui (the exporter's), that one is taken and this table is not read.
MOVES = {'shiranui.'+k:v for k,v in dict(
    cut=[29,[[10,13]]], reverse=[34,[[11,14]]], quick=[33,[[6,9]]], turn=[50,[[14,17],[22,25]]], lunge=[38,[[12,16]]], retreat=[38,[[11,14]]], sweep=[36,[[11,14]]], rise=[46,[[9,12],[18,22]]], wheel=[38,[[8,11],[16,19]]],
    jab=[22,[[7,9]]], hook=[27,[[9,12]]], shove=[30,[[9,12]]], lowJab=[23,[[7,10]]], pin=[32,[[12,16]]], airJab=[28,[[8,13]]],
    kick=[26,[[9,13]]], push=[28,[[9,13]]], lowKick=[25,[[8,12]]], airKick=[31,[[6,21]]]).items()}


def timed():
    """This set's entry of played_kage.json: how many frames of a fight each exposure is on show, at the slowest anything plays it. What every weapon shares is Nichirin's."""
    shared = json.loads(Path(__file__).parents[1].joinpath('played_kage.json').read_text())['KageNichirin']
    found = {k:v for k,v in shared.items() if k in CLIPS and len(v)==len(CLIPS[k]['frames'])}
    him = dict(moves=MOVES,speed=30/31)
    for key,spec in CLIPS.items():
        names = [m for m in (key,*spec.get('moves',())) if m in MOVES]
        if names:
            found[key] = [round(v,3) for v in played.stays(him,key,len(spec['frames']),spec.get('strikes',[]),names,0)]
    return found


CHARACTER = dict(BASE, id='KageShiranui', clips=CLIPS, played=timed(), borrow=BORROWS, lender='KageCombat', canvas=1.5, out='kage-shiranui-render', dest='KageShiranui',
                 manifest='kage_shiranui_anims.json', dress=('characters.kage_shiranui_parts','Shiranui'),
                 weapon=dict(model='staff', hilt=(27,0), tip=(47.2,0), hold=(14.5,17.5)), offhand=dict(model=None, hilt=(-11,0), tip=(-31.2,0)))
