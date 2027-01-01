"""Kage with Tetsugan, the basalt kanabo (SAN-320, made again for docs/act3-weapon-overhaul.md): a juggernaut, and the slowest thing he can carry.

He carries it on his rear shoulder (127), right hand by the butt and left at the top of the wrap, so his lead hand leads and the stone starts right in front of it.
Every blow is a throw of the whole body: he turns right round with the stone, drops on his knee behind it, goes in under it like a wrestler, turns over in the air with it.

A level swing goes round through weapon_yaw: 180 is behind him, 90 past the camera, 0 ahead, and on to -90 on his far side. 53 at 180 is the same line as the 127 of
his stance at none. lead 'butt' is a blow with the gold end of the grip (kage_tetsugan_parts.py).
"""
import json
from pathlib import Path
import played
from characters.kage_heavy import AXE, AXES, BASE, BORROWS, GREAT, approved, arms, one_hand, techniques
from moves_body import laid

MAGIC = 'Pro Magic Pack/Standing '
RAM, RAM0 = 'Bosses/Double Leg Takedown - Attacker(1)', 'Bosses/Double Leg Takedown - Attacker'
FLIP = 'Bosses/Flying Shoulder Throw'
REST = 127
HOP = 3.2       # mm over the deck, 6 cm in the fight: he springs into a blow and comes down with it, so no foot slides in the windup
CARRY = dict(RightArm=(-78,.9), RightForeArm=(34,.9))
SQUAT = dict(front=32, back=32, reach=.87, flat=True)
ROOTED = dict(front=34, back=33, reach=.86, flat=True)

# How the weapon goes over with him and comes to rest (moves_body.py)
FALLS = laid(REST,3,fling=8)

CLIPS = {
    'Idle': dict(source=AXE+'idle', frames=[1,10,19,28,37,47], blade=[126,127,128,128,128,127], loop=True, fps=12, cancel=0, period=55, point=CARRY, stand=SQUAT,
                 bend=dict(Spine=4)),
    'Walk': dict(source=AXE+'walk forward', frames=[1,6,11,16,21,26,31,36], blade=[127,129,128,126,127,129,128,126], loop=True, fps=12, cancel=0, period=40, point=CARRY,
                 bend=dict(Spine=9), sink=([9]*8,[0]*8)),
    # upright before his chest, in both hands: he runs as if to put a shoulder through a door
    'Run': dict(source=GREAT+'run (2)', frames=[1,4,7,10,13,16], blade=[74,76,75,74,76,75], loop=True, cancel=0, period=18, bend=dict(Spine=8),
                point=dict(RightArm=(-70,.8), RightForeArm=(20,.8))),
    'Crouch': dict(source=AXES+'crouch idle', frames=[1,13,25,37,49], blade=[122,123,124,123,122], loop=True, fps=12, cancel=0, period=59, point=CARRY),
    'Jump': dict(source=AXE+'jump', frames=[10,16,20,24,28,37,43], blade=[126,132,124,116,114,124,128], cancel=1, point=arms(CARRY,[1,.8,.8,.8,.8,1,1])),
    # Across the chest, slanted up before his face
    'Block': dict(source=GREAT+'blocking (2)', frames=[1,5,9,13], blade=[92,76,66,64], cancel=0, stand=dict(front=30, back=30, reach=.86, flat=True)),
    'Parry': dict(source=AXE+'block react large', frames=[1,7,10,13,22,37], blade=[64,44,34,46,58,64], cancel=3, stand=dict(front=30, back=30, reach=.86, flat=True)),
    'HitRecoil': dict(source=GREAT+'impact (2)', frames=[5,9,13,17,22,28,37], blade=[126,120,112,106,110,120,127], cancel=4, settle=True, stand=SQUAT,
                      point=arms(CARRY,[1,.7,.5,.5,.6,.9,1])),
    'BackStep': approved('BackStep',[127,124,121,119,120,123,126,127],CARRY,moves=['backflip']),
    'Death': approved('Death',FALLS['Death'],arms(CARRY,[1,.75,.45,.2]+[0]*16),hands=one_hand(20, back=0)),
    'Launched': approved('Launched',FALLS['Launched'],hands=one_hand(10, back=0)),
    'GetUp': approved('GetUp',FALLS['GetUp'],arms(CARRY,[0]*6+[.25,.55,.85,1]),hands=['right']*7+['both']*3),
    'Kunai': approved('Kunai',[REST]*5,CARRY,moves=['kunai'],hands=one_hand(5)),

    # Every blow but the brace's own has four exposures of windup and four of what comes after it: the stone is lifted, his weight goes over to it, it hangs there (the third and the fourth are one
    # pose that creeps on, and a blow held back stands in them), it falls; then it has gone in, it stays in, he wrenches it out, and he has it on his shoulder again.
    # ---------------------------------------------------------------- the string (Weapon x3): one circle, hauled round, and then all of it down
    # Rib Check: wound up behind the hip, and he drops onto his front foot with it
    'tetsugan.check': dict(source=AXE+'melee combo attack ver. 2', kind='slash', frames=[8,13,19,20.5,30,34,36,38,42,48], strikes=[4], cancel=7, ground=['foot','foot','foot',HOP]+['foot']*6,
                           sink=([2,6,5,3,14,16,17,16,9,2],[0,-2,-3,-3,8,9,9,8,4,0]), blade=[62,53,20,14,6,-2,-6,-4,4,24], weapon_yaw=[150,182,198,204,4,-9,-30,-40,-42,-40],
                           bend=dict(Spine=[0,-4,-10,-13,12,20,22,20,12,5])),
    # Millstone: the stone goes on round behind him, and he with it: his back to the foe, held there, and out of the turn into his ribs
    'tetsugan.sweep': dict(source=AXE+'melee attack 360 high', kind='spin', frames=[13,16,20,21,32,36,38,41,45,53], strikes=[4], cancel=7, enter=False, ground=['foot','foot','foot',HOP]+['foot']*6,
                           sink=([4,8,9,7,11,13,14,14,9,2],[0,-1,-2,-2,8,9,9,8,4,0]), blade=[0,-8,-16,-18,20,30,26,18,18,30], weapon_yaw=[-60,-110,-176,-186,-354,-366,-384,-394,-398,-400],
                           bend=dict(Spine=[4,0,-6,-8,-4,0,8,10,6,4])),
    # Overhead Drop: hung over his head on both arms, and down on one knee with it. It goes into the deck and he has to pull it out
    'tetsugan.drop': dict(moves=['cleaver.hew'], source=GREAT+'casting', kind='slash', frames=[44,50,57,59,69,74,76,80,92,116], strikes=[4], cancel=7, ground=['foot','foot',2,5]+['foot']*6, enter=False,
                          blade=[122,138,156,161,6,-30,-33,-32,-26,12], bend=dict(Spine=[0,-8,-18,-22,14,12,11,8,4,2])),

    # ---------------------------------------------------------------- Weapon and a direction
    # Shoulder Drive: in under it like a wrestler, the stone couched level and all of him behind the flat of the cap
    'tetsugan.drive': dict(source=RAM, kind='thrust', frames=[2,5,8,9.5,18,21,23,25,29,35], strikes=[4], cancel=7, ground=['foot',HOP,HOP,5,'foot','foot','foot','foot',HOP,'foot'],
                           blade=[124,90,44,36,2,0,0,4,20,64], bend=dict(Spine=[2,8,10,10,6,8,8,6,2,0])),
    # The brace: down behind the stone, level across him with the oni to the foe. 0 to 2 come up into it, 3 to 9 are the wait
    # A clip without a blow must be one of the contract's own names, and this is the one for a guard that is a move.
    'IronGuard': dict(moves=['tetsugan.brace'], source=MAGIC+'Block Idle', frames=[1,3,5,7,9,11,13,15,17,19,21], cancel=10,
                      blade=[90,30,12,10,9,8,7,7,8,9,9], weapon_yaw=[10,50,58,60,60,59,58,58,59,60,60], stand=ROOTED, bend=dict(Spine=[0,12,20,21,22,22,21,20,20,20,20]),
                      point=dict(RightArm=(-60,.6), RightForeArm=(14,.6))),
    # The shove, straight off the brace: both fists and the stone, and all of him after them
    'tetsugan.shove': dict(source=[(0,MAGIC+'Block Idle',9),(3,MAGIC+'2H Magic Attack 03',26),(6,MAGIC+'2H Magic Attack 03',29.5),(10,MAGIC+'2H Magic Attack 03',34),(16,MAGIC+'2H Magic Attack 03',40),(19,MAGIC+'2H Magic Attack 03',43),(23,MAGIC+'2H Magic Attack 03',47),(33,MAGIC+'2H Magic Attack 03',58),(46,MAGIC+'2H Magic Attack 03',86)],
                           kind='thrust', frames=[0,3,6,10,16,19,23,33,46], strikes=[3], cancel=6, ground=['foot','foot',HOP]+['foot']*6, enter=False, sink=([11,14,15,16,17,17,15,8,2],[2,-3,-5,8,10,10,9,5,0]),
                           blade=[8,7,6,2,0,0,2,24,90], weapon_yaw=[60,54,46,0,0,0,0,0,0], bend=dict(Spine=[20,16,10,14,20,20,18,8,0]),
                           point=dict(RightArm=([-60,-60,-60,0,0,0,0,0,0],[.6,.45,.3,0,0,0,0,0,0]), RightForeArm=([14,14,14,0,0,0,0,0,0],[.6,.45,.3,0,0,0,0,0,0]))),
    # Low Barrel: the wrong foot forward, folded over it, and through the shins
    'tetsugan.barrel': dict(source=GREAT+'slash (3)', kind='low', frames=[6,11,17,18.5,27.5,29,30,31,32.5,35], strikes=[4], cancel=7, ground=['foot','foot','foot',HOP]+['foot']*6, sink=([1,5,5,3,9,11,12,11,6,1],[0,-1,-1,-1,5,6,6,6,4,0]),
                            blade=[62,50,12,2,-20,-18,-14,-10,0,60], weapon_yaw=[160,184,202,206,0,-34,-44,-50,-44,-20], bend=dict(Spine=[0,2,4,4,20,26,26,22,10,2]), roll=[0,20,60,80,300,420,520,620,680,720]),
    # Underhand Heave: on one knee with the stone behind him, and up off the deck with all of it
    'tetsugan.heave': dict(source=MAGIC+'2H Magic Area Attack 02', kind='slash', frames=[14,24,37,39,48,55,58,61,68,78], strikes=[4], cancel=7, ground=['foot',HOP,HOP,'foot','foot',5,3,'foot','foot','foot'], sink=([1,3,5,5,3,0,0,2,3,1],[0,-1,-2,-2,5,3,1,0,0,0]),
                           blade=[127,162,200,207,350,414,440,452,466,482], bend=dict(Spine=[0,12,22,25,4,-14,-18,-16,-8,0])),
    # Mountain Fall, the Special: gathered under it first, then over his own head with it in the air, and the stone comes down where he looks
    'tetsugan.mountain': dict(source=[(0,FLIP,4),(8,FLIP,12),(38,FLIP,42),(70,FLIP,74),(80,RAM0,53),(86,RAM0,57),(92,RAM0,58.5),(98,RAM0,60),(116,AXE+'idle',10)], kind='slash', frames=[0,5,9,20,36,50,62,70,80,86,92,98,116], strikes=[8], cancel=10,
                              ground=['foot','foot','foot',10,38,34,16,4]+['foot']*5, blade=[127,130,128,118,66,-40,-140,-236,-358,-372,-373,-367,-260], bend=dict(Spine=[6,16,18,-8,0,0,0,-14,-4,0,2,2,0])),
    # Two-Hand Drop, out of the air
    'tetsugan.airDrop': dict(source=AXE+'melee run jump attack', kind='slash', frames=[31,37,42,51.5,54,60,85], strikes=[3], cancel=5,
                             blade=[120,142,160,14,-34,-38,20]),

    # ---------------------------------------------------------------- Punch: the butt, the one quick thing he has; the stone after it, a stride, a knee
    'cleaver.hack': dict(source=MAGIC+'2H Magic Attack 01', kind='palm', frames=[22,26,29,37,41,45,50,60], strikes=[3], cancel=5, lead='butt', ground=['foot','foot',HOP]+['foot']*5,
                         sink=([0,3,3,9,10,9,6,1],[0,-2,-3,8,9,8,5,0]), blade=[127,122,118,164,166,164,154,130], bend=dict(Spine=[0,-6,-10,12,15,13,8,2])),
    'cleaver.hack2': dict(source=AXE+'melee attack downward', kind='slash', frames=[10,14,18,19,25.5,29,31,34,40,51], strikes=[4], cancel=7, enter=False, ground=['foot','foot','foot',HOP]+['foot']*6,
                          sink=([4,4,2,1,11,13,14,13,8,1],[2,0,-3,-3,8,9,9,8,5,0]), blade=[150,158,162,164,6,-32,-36,-35,0,80], bend=dict(Spine=[0,-8,-12,-14,12,17,17,14,8,2])),
    'cleaver.stepHack': dict(source=GREAT+'slash (4)', kind='slash', frames=[4,8,13,14.5,20.5,24,26,29,34,44], strikes=[4], cancel=7, ground=['foot',HOP,HOP,HOP]+['foot']*6,
                             sink=([0,3,4,4,13,14,13,11,5,1],[0,-1,-2,-2,9,9,8,6,3,0]), blade=[60,50,18,12,-6,-8,-4,6,40,100], weapon_yaw=[160,184,198,202,6,-30,-42,-50,-40,0], bend=dict(Spine=[0,0,-4,-6,18,19,17,10,4,0])),
    'cleaver.lowHack': dict(source=GREAT+'slash (5)', kind='low', frames=[1,5,8,9,15,16,16.8,17.5,18.6,21], strikes=[4], cancel=7, ground=['foot','foot','foot',HOP]+['foot']*6,
                            blade=[127,140,152,156,-10,-24,-26,-20,30,100], bend=dict(Spine=[0,-4,-6,-8,10,13,13,10,4,0])),
    'cleaver.airChop': dict(source=GREAT+'jump attack', kind='slash', frames=[20,24,27,31.5,34,38,56], strikes=[3], cancel=5,
                            blade=[124,142,156,4,-36,-40,60], bend=dict(Spine=[0,-6,-12,12,16,10,2])),

    # ---------------------------------------------------------------- Kick: the stone on his shoulder, the boot does the work
    'cleaver.kick': dict(source=GREAT+'kick', kind='kick', frames=[7,11,14,18.5,20,21,22.5,26], strikes=[3], cancel=5, ground=['foot','foot',HOP]+['foot']*5, limb=('RightFoot',.84), blade=[127,129,131,138,136,133,130,127], hands='right',
                         point=arms(CARRY,[1,.95,.9,.7,.7,.8,.9,1])),
    'cleaver.pushKick': dict(source=GREAT+'kick (2)', kind='kick', frames=[9,14,17,22,27,30,34,43], strikes=[3], cancel=5, ground=['foot','foot',HOP]+['foot']*5, limb=('LeftFoot',.84), blade=[127,132,137,158,154,146,136,127], hands='right',
                             point=arms(CARRY,[1,.9,.8,.5,.5,.6,.8,1])),
    'cleaver.lowKick': approved('Sweep',[127,130,133,133,133,130,128,127],CARRY,hands=one_hand(8)),
    'cleaver.airKick': approved('DropKick',[127,134,140,146,150,150,144,134,127],hands=one_hand(9)),
}
# His own three kicks (KageArts.cs), the weapon riding along in his right hand
CLIPS.update(techniques([127,130,134,138,142,144,144,142,138,134,130,128,127], [127,131,135,138,140,140,140,138,136,133,130,128,127], [127,131,135,139,141,141,140,137,133,129,127]))

# Back into his stance, and out of it, he steps: no foot slides through the deck (render.py, stepping). Not his approved kicks, and nothing in the air.
for _k, _c in CLIPS.items():
    if _k.startswith('tetsugan.') and _k!='tetsugan.airDrop' or _k in ('cleaver.hack','cleaver.hack2','cleaver.stepHack','cleaver.lowHack','cleaver.kick','cleaver.pushKick'):
        _c['steps'] = True

# How long each move of TetsuganMoves.cs and of the family is, and its hit windows. Change them there and here together, then draw the clip again: a clip gets its
# drawings where the time goes. Once played_kage.json has an entry KageTetsugan (the exporter's), that one is taken and this table is not read.
MOVES = {**{'tetsugan.'+k:v for k,v in dict(
    check=[46,[[16,18]]], sweep=[50,[[18,21]]], drop=[58,[[22,26]]], drive=[52,[[18,22]]], brace=[40,[]], shove=[40,[[8,11]]], barrel=[48,[[17,20]]], heave=[52,[[18,21]]],
    mountain=[58,[[22,26]]], airDrop=[44,[[12,28]]]).items()}, **{'cleaver.'+k:v for k,v in dict(
    hack=[36,[[12,14]]], hack2=[45,[[16,18]]], stepHack=[48,[[18,20]]], lowHack=[44,[[15,17]]], hew=[56,[[22,26]]], kick=[36,[[12,14]]], pushKick=[40,[[13,15]]], lowKick=[35,[[11,16]]],
    airKick=[44,[[6,34]]], airChop=[36,[[10,16]]]).items()}}

def timed():
    """This set's entry of played_kage.json: how many frames of a fight each exposure is on show, at the slowest anything plays it. What every weapon shares is Iwakudaki's."""
    shared = json.loads(Path(__file__).parents[1].joinpath('played_kage.json').read_text())['KageIwakudaki']
    found = {k:shared[k] for k in ('BackStep','GetUp','HitRecoil','Kunai','CompassHeel','ReturningHeel','TurningSideKick','Walk','Run')}
    him = dict(moves=MOVES,speed=1.)
    for key,clip in CLIPS.items():
        names = [m for m in (key,*clip.get('moves',())) if m in MOVES]
        if names:
            found[key] = [round(v,3) for v in played.stays(him,key,len(clip['frames']),clip.get('strikes',[]),names,0)]
    return found


CHARACTER = dict(BASE, id='KageTetsugan', anchors=True, clips=CLIPS, played=timed(), borrow=BORROWS, lender='KageCombat', canvas=1.5, out='kage-tetsugan-render',
                 dest='KageTetsugan', manifest='kage_tetsugan_anims.json', leaps=(*BASE['leaps'],'tetsugan.airDrop','cleaver.airChop'),
                 dress=('characters.kage_tetsugan_parts','Tetsugan'), weapon=dict(model='tetsugan', hilt=(14,0), tip=(58.3,0), hold=(9,16)))
