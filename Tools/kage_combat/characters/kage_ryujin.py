"""Kage with Ryujin, the dragon trident (SAN-325): low and wide behind a level shaft, the right fist on the butt by his rear hip and the left one far out on the
braid, the fork at the height of the foe's lead shoulder and just outside it. He wins by catching whoever comes down.

It must not read as Mizuchi, whose shaft runs through his right hand and whose point is all that counts. Here the right hand never leaves the butt: the left one
slides (lead), so a thrust is the rear fist driven up to the front one, and what lands is a fork as wide as a chest.

The model and lead: kage_ryujin_parts.py. The moves, their frames and their cues: docs/weapon-moves/ryujin.md.
"""
import json
from pathlib import Path
import played
from characters.kage_heavy import AXE, AXES, BASE, BORROWS, GREAT, SHIELD, approved, techniques
from characters.kage_hibari import clip
from moves_body import laid

MAGIC = 'Pro Magic Pack/Standing '
STAB, CROUCH, DODGE = 'Polearm/Bayonet Stab', AXES+'crouch to standing idle', 'Agile/Standing Dodge Backward'
REST = GREAT+'idle (3)'                 # its hands lie at the hip from 32 to 71
STRAIGHT, PUSH, SPELL, WHIP = MAGIC+'1H Magic Attack 01', MAGIC+'2H Magic Attack 04', MAGIC+'2H Cast Spell 01', MAGIC+'2H Magic Attack 02'
STRIDE, HOOK, CROSS = GREAT+'slash (2)', 'Unarmed/Hook Punch', 'Unarmed/Cross Punch'
AIR = SHIELD+'attack'

FRONT, BACK = 29, 25                    # mm from his hips to each foot
STAND = dict(front=FRONT, back=BACK, reach=.95, flat=True)
CARRY, LEAD = 17, 25                    # how the shaft rises to the fork, and where the left hand holds it
RU, RF = -128, -34                      # his right arm at rest: upper arm, forearm


def low(reach, sway=0, **more):
    """His feet where the stance has them: reach by source time, 1 a straight leg, and sway, mm his hips go out over them."""
    return {**dict(front=FRONT, back=BACK, reach=reach, flat=True, sway=sway), **more}


def arm(upper, fore, weight=.95):
    """The right arm aimed in the picture plane, by source time. The left one finds the shaft by itself."""
    return dict(RightArm=(upper,weight), RightForeArm=(fore,weight))


GUARD = arm(RU,RF)
FALLS = laid(CARRY,8,fling=10)          # how the fork goes over with him and comes to rest (moves_body.py)
# Legs of a blow in the air: tucked, because physics gives the height
TUCKED = dict(RightUpLeg=(-28,.9), RightLeg=(-122,.9), LeftUpLeg=(-52,.9), LeftLeg=(-118,.9))

CLIPS = {
    # ---------------------------------------------------------------- between the blows
    'Idle': dict(source=REST, frames=[34,40,46,52,58,64], blade=[CARRY,CARRY+1,CARRY+1,CARRY+1,CARRY+1,CARRY], loop=True, fps=12, cancel=0, period=36, calm=.5, stand=STAND, bend=dict(Spine=4), point=GUARD, lead=LEAD),
    'Walk': dict(source=GREAT+'walk', frames=[1,6,11,16,21,26,31,36], blade=[17,18,19,18,17,18,19,18], loop=True, cancel=0, period=41, bend=dict(Spine=4), point=GUARD, lead=LEAD),
    # Over the shoulder with the dragon's head behind him, both fists before his chest.
    'Run': dict(source=GREAT+'run (2)', frames=[1,4,7,10,13,16], blade=[157,160,158,157,160,158], loop=True, cancel=0, period=18, lead=11, point=arm(-58,16,.9)),
    'Crouch': dict(source=AXES+'crouch idle', frames=[1,10,19,28,37,46], blade=[14,15,16,16,15,14], loop=True, fps=12, cancel=0, period=51, point=arm(-128,-30,.9), lead=22),
    'Jump': dict(source=AXE+'jump', frames=[7,13,19,25,31,37,45], blade=[CARRY,10,24,34,26,14,CARRY], cancel=1, ground='body', air=True, lead=22, point=arm([RU,-134,-118,-108,-112,-124,RU],[RF,-40,-14,-4,-10,-26,RF],.9)),
    # The shaft goes across him, from his hip to the fork over his brow.
    'Block': dict(moves=['spear.guardRaise','spear.counterGuard'], source=[(0,REST,34),(7,AXE+'block idle',1),(20,AXE+'block idle',14)], frames=[0,3,7,10], blade=[CARRY,42,64,68], cancel=0,
                  stand=dict(STAND,reach=.93), point=arm([RU,-108,-92,-90],[RF,-24,-10,-8]), lead=[LEAD,26,27,27]),
    # The blow is met on the braid and turned down between the horns.
    'Parry': dict(source=AXE+'block react large', frames=[1,3,6,9,30,41], blade=[68,48,24,30,40,CARRY], cancel=3, settle=True, stand=dict(STAND,reach=.93),
                  point=arm([-90,-70,-60,-66,-104,RU],[-8,2,-4,-8,-20,RF]), lead=[27,25,22,22,24,LEAD]),
    'HitRecoil': dict(source=AXE+'react large gut', frames=[3,7,11,17,29,45], blade=[CARRY,26,38,32,22,CARRY], cancel=4, settle=True, stand=dict(STAND,reach=.94), bend=dict(Spine=[0,-20,-26,-20,-8,4]),
                      point=arm(RU,RF,[.9,.5,.4,.5,.8,.95]), lead=22),
    'BackStep': dict(moves=['backflip'], source=DODGE, frames=[3,8,12,17,22,28,36,48], blade=[CARRY,12,8,6,7,11,15,CARRY], cancel=6, settle=True, bend=dict(Spine=[2,-2,-4,-4,0,2,4,4]), point=GUARD, lead=[LEAD,22,20,20,20,22,24,LEAD]),
    'Death': approved('Death',FALLS['Death'],hands='right'), 'Launched': approved('Launched',FALLS['Launched'],hands='right'),
    'GetUp': approved('GetUp',FALLS['GetUp'],{k:([v[0]]*10,[0]*6+[.25,.55,.85,.95]) for k,v in GUARD.items()},hands=['right']*6+['both']*4,lead=LEAD,moves=[]),
    'Kunai': dict(moves=['kunai'], source=REST, kind='palm', frames=[34,37,39,41,51], blade=[CARRY,21,23,21,CARRY], strikes=[1], cancel=4, hands=['right']*5, limb=('LeftHand',.27), stand=STAND, bend=dict(Spine=[4,4,4,2,4]),
                  point=dict(RightArm=(RU,.95), RightForeArm=(RF,.95), LeftArm=([212,-24,-22,-52,0],[1,1,1,1,0]), LeftForeArm=([196,14,14,0,0],[1,1,1,1,0]))),

    # ---------------------------------------------------------------- the string
    # Shaft check: drawn in upright before his chest and put out into the foe with both fists, the horns over his brow.
    'ryujin.check': clip([1,6,11,17,17,24,25,32,40,48], source=[(1,PUSH,1),(17,PUSH,18),(25,PUSH,33),(48,PUSH,97)], kind='slash', strikes=[5], cancel=7, centre='still', stand=low({1:.95,17:.95,25:.95,48:.95},{1:0,17:-7,25:13,32:10,48:0}),
                         stance_yaw={1:50,17:60,25:34,48:50}, chest_yaw={1:43,17:58,25:24,48:43}, bend=dict(Spine={1:4,17:-6,25:10,48:4}),
                         point=arm({1:RU,11:-120,17:-116,25:-62,32:-74,48:RU},{1:RF,11:0,17:8,25:-4,48:RF}), blade={1:CARRY,11:52,17:66,24:56,25:54,32:46,48:CARRY}, lead={1:LEAD,17:24,25:27,48:LEAD}),
    # Straight thrust: the rear fist from his hip up to the front one, and all of the shaft goes out past it.
    'ryujin.thrust': clip([1,8,14,18,18,28,30,31,42,56,70], moves=['spear.thrust','spear.stepPoke','spear.counterThrust'], source=STRAIGHT, kind='thrust', strikes=[5], cancel=8, centre='still', stand=low({1:.95,18:.94,30:.97,42:.96,70:.95},{1:0,18:-8,30:14,42:10,70:0}),
                          stance_yaw={1:50,18:58,30:26,42:32,70:50}, chest_yaw={1:43,18:62,30:6,42:16,70:43}, bend=dict(Spine={1:4,18:-2,30:10,70:4}),
                          point=arm({1:RU,18:-156,28:-38,30:-24,42:-54,70:RU},{1:RF,18:-20,28:0,30:4,42:-12,70:RF}), blade={1:CARRY,14:8,18:7,30:8,42:10,56:14,70:CARRY}, lead={1:LEAD,18:32,30:11,42:19,56:23,70:LEAD}),
    # Prong sweep: right round outside him, level through the ribs, and the horns come up under the foe at the end of it.
    'ryujin.prongs': clip([1,7,13,19,19,25,27.5,29,34,45,59,73], moves=['spear.twinFang','spear.crescentCleave'], source=[(1,AXE+'melee attack horizontal',1),(34,AXE+'melee attack horizontal',34),(45,AXE+'melee attack horizontal',36),(73,REST,40)], kind='spin', strikes=[6], cancel=9, centre='still', stand=low({1:.95,19:.95,28:.955,34:.965,73:.95},{1:0,19:-7,28:9,34:10,45:6,73:0}),
                          stance_yaw={1:50,19:62,28:30,34:22,73:50}, chest_yaw={1:43,19:72,28:18,34:4,73:43}, bend=dict(Spine={1:4,19:0,25:24,28:44,34:42,45:24,73:4}),
                          point=arm({1:RU,13:-150,19:-160,25:-90,28:-52,34:-34,45:-70,73:RU},{1:RF,19:-40,25:-20,28:-6,34:14,45:0,73:RF}), blade={1:CARRY,7:4,19:-6,25:-6,28:4,34:34,45:36,73:CARRY},
                          weapon_yaw={1:0,7:60,13:130,19:158,25:62,27.5:8,29:-8,34:-34,45:-20,73:0}, lead={1:LEAD,19:14,28:15,34:18,73:LEAD}),

    # ---------------------------------------------------------------- Weapon and a direction
    # Sliding impale: low behind the shaft, one long step through with the rear foot, and as it lands the braid runs out through the front hand.
    'ryujin.impale': clip([25,29,33,38,43,48,52,53,57,60,62], moves=['spear.dashSkewer'], source=STRIDE, kind='thrust', strikes=[6], cancel=9,
                          stance_yaw={25:50,33:60,52:34,57:34,62:50}, chest_yaw={25:43,33:62,48:50,52:20,57:24,62:43}, bend=dict(Spine={25:4,33:6,52:14,57:8,62:4}, LeftLeg={48:0,52:16,57:8,60:0}, LeftUpLeg={57:0,60:-12,61:-16,62:-10}),
                          point=arm({25:RU,33:-156,43:-156,48:-120,52:-36,57:-48,62:RU},{25:RF,33:-26,48:-14,52:-4,57:-10,62:RF}), blade={25:CARRY,29:8,38:3,52:2,57:4,62:CARRY}, lead={25:LEAD,33:34,43:34,52:13,57:14,62:LEAD}),
    # Retract and butt strike: the fork goes back over his shoulder and the gold end comes up out of it under the chin.
    'ryujin.butt': clip([1,6,12,18,18,26,29,30,38,50,66], moves=['spear.vault'], source=HOOK, kind='palm', strikes=[5], cancel=8, limb=('RightHand',.5), centre='still', stand=low({1:.95,18:.93,29:.95,66:.95},{1:0,18:-10,29:13,38:10,66:0}),
                        stance_yaw={1:50,18:60,29:20,38:20,66:50}, chest_yaw={1:43,18:66,29:-4,38:0,66:43}, bend=dict(Spine={1:4,18:0,29:4,66:4}),
                        point=arm({1:RU,12:-150,18:-140,26:-70,29:-24,38:-20,50:-80,66:RU},{1:RF,12:-30,18:-20,26:0,29:22,38:26,50:0,66:RF}), blade={1:CARRY,6:50,12:96,18:128,26:158,29:168,38:166,50:90,66:CARRY}, lead={1:LEAD,12:16,29:20,50:18,66:LEAD}),
    # Low shaft sweep: down on both knees' bend, and the whole shaft round outside him a hand over the deck.
    'ryujin.sweep': clip([1,5,9,13,13,17,20,21,26,32,39], moves=['spear.sweep'], source=GREAT+'slash', kind='low', strikes=[5], cancel=8, centre='still', stand=low({1:.95,9:.92,13:.9,20:.9,26:.91,39:.95},{1:0,13:-4,20:6,26:5,39:0}),
                         stance_yaw={1:50,13:62,20:34,26:28,39:50}, chest_yaw={1:43,13:70,20:20,26:8,39:43}, bend=dict(Spine={1:4,13:12,20:18,26:16,39:4}),
                         point=arm({1:RU,9:-140,13:-146,17:-90,20:-60,26:-64,39:RU},{1:RF,13:-50,20:-20,26:-20,39:RF}), blade={1:CARRY,5:0,9:-15,13:-15,20:-17,26:-14,32:2,39:CARRY},
                         weapon_yaw={1:0,5:50,9:110,13:150,17:70,20:12,21:0,26:-34,32:-18,39:0}, lead={1:LEAD,13:14,20:15,26:17,39:LEAD}),
    # Fork intercept: sunk behind the fork, and up off both legs with it, the horns open to the sky.
    'ryujin.fork': clip([1,8,16,24,24,35,38,40,46,56,66], source=SPELL, kind='thrust', strikes=[5], cancel=8, centre='still', stand=low({1:.95,16:.88,24:.84,35:.95,40:.99,46:.985,66:.95},{1:0,24:-6,38:8,46:7,66:0}),
                        stance_yaw={1:50,24:60,38:34,66:50}, chest_yaw={1:43,24:60,38:26,66:43}, bend=dict(Spine={1:4,24:14,38:-8,46:-10,66:4}),
                        point=arm({1:RU,16:-136,24:-140,35:-70,38:-46,46:-38,56:-80,66:RU},{1:RF,16:-50,24:-50,35:0,38:16,46:26,56:0,66:RF}), blade={1:CARRY,16:2,24:4,35:40,38:49,46:55,56:38,66:CARRY}, lead={1:LEAD,24:28,38:20,46:19,66:LEAD}),
    # What a catch opens. The foe hangs between the horns: they are levered down before him, and the fork goes through at the height of his chest.
    'ryujin.claim': clip([0,4,8,11,14,15,22,32,44], source=[(0,SPELL,42),(6,WHIP,30),(14,WHIP,46),(26,WHIP,58),(44,REST,40)], kind='thrust', strikes=[4], cancel=6, enter=False, centre='still', stand=low({0:.99,8:.95,14:.975,22:.965,44:.95},{0:8,8:-8,14:13,22:11,44:0}),
                         stance_yaw={0:34,8:58,14:24,44:50}, chest_yaw={0:26,8:62,14:4,22:10,44:43}, bend=dict(Spine={0:-9,8:-2,14:10,44:4}),
                         point=arm({0:-40,4:-90,8:-150,11:-96,14:-36,15:-32,22:-42,44:RU},{0:22,4:10,8:-20,11:-14,14:-2,15:-4,22:-10,44:RF}), blade={0:54,4:46,8:30,11:20,14:10,15:4,22:-3,44:CARRY}, lead={0:19,8:32,14:11,22:13,44:LEAD}),
    # Angled plunge: the butt over his shoulder, and he comes down on the slant of the shaft.
    'ryujin.plunge': clip([19,23,27,31,33,34,36,38], moves=['spear.airSweep','spear.airDive'], source=AIR, kind='thrust', strikes=[3], cancel=5, settle=False, ground='body', air=True, stance_yaw={19:46,27:52,33:32,38:32}, chest_yaw={19:44,27:56,33:22,38:24},
                          bend=dict(Spine={19:0,27:-6,31:14,38:14}), point=dict(arm({19:-120,23:-170,27:-200,31:-324,34:-330,38:-332},{19:-10,23:50,27:80,31:-6,34:-14,38:-16}), RightUpLeg=(-46,.9), RightLeg=(-138,.9), LeftUpLeg=(-20,.9), LeftLeg=(-96,.9)),
                          blade={19:20,23:4,27:-20,31:-42,34:-46,38:-46}, lead={19:24,27:30,31:22,38:22}),

    # ---------------------------------------------------------------- Punch: short work with the fork
    # A prod from the hip, the front hand where it is.
    'ryujin.jab': clip([1,8,16,21,28,29,38,50,61], moves=['spear.jab'], source=CROSS, kind='thrust', strikes=[4], cancel=6, centre='still', stand=low({1:.95,16:.95,28:.955,61:.95},{1:0,16:-4,28:7,61:0}),
                       stance_yaw={1:50,16:56,28:38,61:50}, chest_yaw={1:43,16:54,28:26,61:43}, bend=dict(Spine={1:4,28:8,61:4}),
                       point=arm({1:RU,16:-146,21:-130,28:-74,38:-92,61:RU},{1:RF,16:-30,28:-12,38:-20,61:RF}), blade={1:CARRY,16:12,28:11,38:13,61:CARRY}, lead={1:LEAD,16:28,28:19,38:21,61:LEAD}),
    # The horns up and hooked down over his guard.
    'ryujin.rake': clip([1,5,8,11,15,15.8,20,25,31], moves=['spear.poke2'], source=SHIELD+'attack (4)', kind='slash', strikes=[4], cancel=6, centre='still', stand=low({1:.95,8:.96,15:.94,31:.95},{1:0,8:-5,15:9,31:0}),
                        stance_yaw={1:50,8:56,15:32,31:50}, chest_yaw={1:43,8:56,15:18,31:43}, bend=dict(Spine={1:4,8:-8,15:12,31:4}),
                        point=arm({1:RU,5:-104,8:-96,11:-80,15:-86,20:-100,31:RU},{1:RF,5:6,8:26,11:10,15:-24,20:-26,31:RF}), blade={1:CARRY,5:44,8:70,11:56,15:12,16:8,20:6,31:CARRY}, lead={1:LEAD,8:21,15:20,31:LEAD}),
    # The same prod with the lead foot going out under it.
    'ryujin.step': clip([10,14,18,20,26,31,33,38,46,54,65], moves=['spear.lunge'], source=STAB, kind='thrust', strikes=[5], cancel=8, centre='still',
                        stand=dict(front={10:FRONT,20:FRONT,31:36,48:36,56:FRONT,65:FRONT}, back={10:BACK,20:BACK,31:35,48:35,56:BACK,65:BACK}, reach={10:.95,20:.96,31:.985,46:.985,65:.95}),
                        stance_yaw={10:50,20:56,31:28,38:30,65:50}, chest_yaw={10:43,20:58,31:14,38:18,65:43}, bend=dict(Spine={10:4,20:2,31:8,65:4}, LeftUpLeg={20:0,24:-10,29:-6,31:0,46:0,50:-14,55:-14,58:0}),
                        point=arm({10:RU,20:-152,26:-100,31:-52,38:-56,46:-92,65:RU},{10:RF,20:-26,31:-8,38:-10,65:RF}), blade={10:CARRY,20:9,31:8,38:8,65:CARRY}, lead={10:LEAD,20:30,31:15,38:16,65:LEAD}),
    # Down on his heels, the fork at the shins.
    'ryujin.lowJab': clip([0,3,5,8,10,10.8,15,22], moves=['spear.lowPoke'], source=[(0,CROUCH,12),(3,CROUCH,5),(8,CROUCH,3),(12,CROUCH,4),(22,CROUCH,14)], kind='low', strikes=[4], cancel=6, centre='still', stand=low({0:.94,3:.88,10:.87,15:.88,22:.94},{0:0,5:-3,10:6,15:5,22:0}),
                          stance_yaw={0:50,5:56,10:36,22:50}, chest_yaw={0:43,5:56,10:26,22:43}, bend=dict(Spine={0:4,5:6,10:16,15:12,22:4}),
                          point=arm({0:RU,5:-150,8:-110,10:-80,15:-100,22:RU},{0:RF,5:-30,10:-20,22:RF}), blade={0:CARRY,5:-8,10:-15,15:-8,22:CARRY}, lead={0:LEAD,5:28,10:17,15:20,22:LEAD}),
    # Over a foe on the floor: the horns on either side of him, and the middle point down.
    'ryujin.pin': clip([1,8,16,30,42,47,50,51,62,78,90], moves=['spear.skewer'], source=SHIELD+'casting', kind='thrust', strikes=[6], cancel=8, centre='still', stand=low({1:.95,30:.98,47:.93,51:.925,62:.925,90:.95},{1:0,30:-4,50:9,62:8,90:0}),
                       stance_yaw={1:50,30:56,50:34,90:50}, chest_yaw={1:43,30:56,50:24,90:43}, bend=dict(Spine={1:4,30:-8,50:20,62:16,90:4}),
                       point=arm({1:RU,8:-150,16:-196,30:-220,42:-230,50:-330,62:-340,78:-420,90:RU-360},{1:RF,8:10,16:60,30:90,42:90,50:6,62:0,78:-20,90:RF}), blade={1:CARRY,8:0,16:-22,30:-46,42:-46,50:-40,62:-40,78:-8,90:CARRY}, lead={1:LEAD,30:24,50:22,90:LEAD}),
    # In the air: a flat prod before him. It catches nobody.
    'ryujin.airJab': clip([19,23,26,30,33,34,36,38], moves=['spear.airPoke'], source=AIR, kind='thrust', strikes=[4], cancel=6, settle=False, ground='body', air=True, stance_yaw={19:46,26:54,33:34,38:36}, chest_yaw={19:44,26:56,33:22,38:28},
                          bend=dict(Spine={19:0,26:-4,33:10,38:6}), point=dict(arm({19:-120,26:-156,30:-110,33:-56,38:-76},{19:-20,26:-24,33:-14,38:-20}), **TUCKED), blade={19:20,26:-4,33:-14,38:-12}, lead={19:24,26:30,33:14,38:16}),

    # ---------------------------------------------------------------- Kick: the shaft in his right fist, out of the way
    'ryujin.kick': clip([8,13,17,19,22,22.8,27,33,40], moves=['spear.kick','spear.pushKick','ryujin.push'], source=AXE+'melee attack kick ver. 2', kind='kick', strikes=[4], cancel=6, limb=('RightFoot',.84),
                        hands=['both']+['right']*6+['both']*2, point=arm({8:RU,17:-140,23:-146,33:-134,40:RU},{8:RF,17:-10,23:-4,33:-20,40:RF},.9), blade={8:CARRY,13:40,17:58,23:62,33:34,40:CARRY}, bend=dict(RightLeg={27:0,33:20,37:16,40:0}), lead=LEAD),
    'ryujin.lowKick': approved('Sweep',[CARRY,26,34,38,38,34,26,CARRY],{k:(v[0],.9) for k,v in GUARD.items()},moves=['spear.lowKick'],hands=['both']+['right']*6+['both'],lead=LEAD),
    'ryujin.airKick': approved('DropKick',[20,34,48,58,60,58,48,34,CARRY],hands='right',air=True),
}
# The three kicks he has with every weapon (KageArts.cs): the trident goes round with him in his right fist
CLIPS.update(techniques([CARRY,40,70,100,124,132,134,132,116,90,60,36,CARRY],[CARRY,44,76,110,138,142,142,140,132,110,78,44,CARRY],[CARRY,30,48,64,74,76,74,66,50,32,CARRY],lead=LEAD))

# How long each move of RyujinMoves.cs is, and its hit windows. Change them there and here together, then draw the clip again: a clip gets its drawings where
# the time goes. Once played_kage.json has an entry KageRyujin (the exporter's), that one is taken and this table is not read.
MOVES = {'ryujin.'+k:v for k,v in dict(
    check=[31,[[11,14]]], thrust=[38,[[13,17]]], prongs=[48,[[15,19]]], impale=[50,[[18,23]]], butt=[32,[[9,12]]], sweep=[42,[[13,17]]], fork=[42,[[12,18]]], claim=[40,[[9,14]]], plunge=[40,[[8,30]]],
    jab=[24,[[8,11]]], rake=[30,[[10,13]]], step=[32,[[11,15]]], lowJab=[26,[[8,11]]], pin=[36,[[14,18]]], airJab=[30,[[8,14]]],
    kick=[26,[[9,13]]], push=[28,[[9,13]]], lowKick=[25,[[8,12]]], airKick=[34,[[6,22]]]).items()}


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


CHARACTER = dict(BASE, id='KageRyujin', clips=CLIPS, played=timed(), borrow=BORROWS, lender='KageCombat', canvas=1.8, out='kage-ryujin-render', dest='KageRyujin', manifest='kage_ryujin_anims.json',
                 leaps=(*BASE['leaps'],'ryujin.plunge','ryujin.airJab','ryujin.airKick'), dress=('characters.kage_ryujin_parts','Ryujin'),
                 weapon=dict(model='dragon_trident', hilt=(46,0), tip=(68.9,0), hold=(8.5,34)))
