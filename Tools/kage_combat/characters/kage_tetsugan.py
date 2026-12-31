"""Kage with Tetsugan, the basalt kanabo (SAN-320): a club of volcanic stone that wins by standing still at the right moment.

He carries it on his rear shoulder (127), right hand by the butt and left at the top of the wrap, so his lead hand leads and the stone starts right in front of it.
Two things set him apart from Onikiri and Iwakudaki. He never drags it: it goes from the shoulder to the foe and back to the front of his chest. And his string stops
there: the first two swings end in the brace, the club level across him with the oni of its cap to the camera, and tetsugan.brace holds it and calls the foe on.

A level swing goes round through weapon_yaw, past the camera: 180 is behind him, 0 ahead. 53 at 180 is the same line as the 127 of his stance at none.
"""
import json
from pathlib import Path
import played
from characters.kage_heavy import AXE, AXES, BASE, BORROWS, GREAT, approved, arms, one_hand, techniques
from moves_body import laid

MAGIC = 'Pro Magic Pack/Standing '
STAB = 'Polearm/Bayonet Stab'
REST = 127
CARRY = dict(RightArm=(-78,.9), RightForeArm=(34,.9))
PLANTED = dict(front=25, back=27, reach=.97, flat=True)
ROOTED = dict(front=30, back=30, reach=.88, flat=True)
LOW = dict(front=32, back=32, reach=.93, flat=True)
# the brace: both fists before his chest, the stone level across him
ACROSS = dict(RightArm=(-60,.9), RightForeArm=(14,.9))
LEVEL, TURNED = 12, 62

# How the weapon goes over with him and comes to rest (moves_body.py)
FALLS = laid(REST,3,fling=8)


def across(*weights):
    """The arms of the brace, a share of the way at each exposure."""
    return arms(ACROSS,list(weights))


CLIPS = {
    'Idle': dict(source=AXE+'idle', frames=[1,10,19,28,37,47], blade=[126,127,128,128,128,127], loop=True, fps=12, cancel=0, period=55, point=CARRY, stand=PLANTED,
                 bend=dict(Spine=-6)),
    'Walk': dict(source=AXE+'walk forward', frames=[1,6,11,16,21,26,31,36], blade=[127,129,128,126,127,129,128,126], loop=True, fps=12, cancel=0, period=40, point=CARRY),
    # upright before his chest, in both hands: he runs as if to put a shoulder through a door
    'Run': dict(source=GREAT+'run (2)', frames=[1,4,7,10,13,16], blade=[74,76,75,74,76,75], loop=True, cancel=0, period=18,
                point=dict(RightArm=(-70,.8), RightForeArm=(20,.8))),
    'Crouch': dict(source=AXES+'crouch idle', frames=[1,13,25,37,49], blade=[122,123,124,123,122], loop=True, fps=12, cancel=0, period=59, point=CARRY),
    'Jump': dict(source=AXE+'jump', frames=[10,16,20,24,28,37,43], blade=[126,132,124,116,114,124,128], cancel=1, point=arms(CARRY,[1,.8,.8,.8,.8,1,1])),
    # Across the chest, slanted up before his face
    'Block': dict(source=GREAT+'blocking (2)', frames=[1,5,9,13], blade=[92,76,66,64], cancel=0, stand=dict(front=24, back=26, reach=.92, flat=True)),
    'Parry': dict(source=AXE+'block react large', frames=[1,7,10,13,22,37], blade=[64,44,34,46,58,64], cancel=3, stand=dict(front=24, back=26, reach=.92, flat=True)),
    'HitRecoil': dict(source=GREAT+'impact (2)', frames=[5,9,13,17,22,28,37], blade=[126,120,112,106,110,120,127], cancel=4, settle=True, stand=PLANTED,
                      point=arms(CARRY,[1,.7,.5,.5,.6,.9,1])),
    'BackStep': approved('BackStep',[127,124,121,119,120,123,126,127],CARRY,moves=['backflip']),
    'Death': approved('Death',FALLS['Death'],arms(CARRY,[1,.75,.45,.2]+[0]*16),hands=one_hand(20, back=0)),
    'Launched': approved('Launched',FALLS['Launched'],hands=one_hand(10, back=0)),
    'GetUp': approved('GetUp',FALLS['GetUp'],arms(CARRY,[0]*6+[.25,.55,.85,1]),hands=['right']*7+['both']*3),
    'Kunai': approved('Kunai',[REST]*5,CARRY,moves=['kunai'],hands=one_hand(5)),

    # Butt Check: off the shoulder, fists and butt first, the stone tipping over them onto his chest. Then it stays there.
    'tetsugan.check': dict(source=GREAT+'attack', kind='slash', frames=[1,5,8,11,14,16,18,21,23,27,35], strikes=[5], cancel=7,
                           blade=[127,136,146,150,118,34,20,14,LEVEL,40,112], weapon_yaw=[0,0,0,0,0,0,8,44,TURNED,40,0], point=across(0,0,0,0,0,0,0,.6,1,.7,0),
                           stand=dict(front=28, back=28, reach=.93, flat=True),
                           bend=dict(Spine=[0,-4,-6,-4,4,10,10,6,4,2,0])),
    # Rib Sweep: wound right round behind the hip with his back to the camera, and all of it let go level through the ribs. It stops across him again
    'tetsugan.sweep': dict(source=[(0,GREAT+'slash (2)',25),(2,GREAT+'slash (2)',45),(14,GREAT+'slash (2)',57),(23,GREAT+'idle',8),(34,GREAT+'idle',19)], kind='spin',
                           frames=[0,2,4,6,8,11,13,16,23,28,34], strikes=[5], cancel=7,
                           blade=[53,26,10,4,2,0,-2,4,LEVEL,40,112], weapon_yaw=[180,184,190,188,150,18,-14,20,TURNED,40,0], point=across(0,0,0,0,0,0,0,.5,1,.7,0),
                           stand=ROOTED),
    # Overhead Drop: hung over his head, then down on one knee with it
    'tetsugan.drop': dict(moves=['cleaver.hew'], source=GREAT+'casting', kind='slash', frames=[6,20,34,56,62,66,70,72,90,118], strikes=[5], cancel=8,
                          blade=[112,128,142,148,104,8,-34,-38,-30,60], bend=dict(Spine=[0,-4,-7,-8,0,6,8,8,8,0])),
    # Shoulder Drive: the club couched under the shoulder, one long step through and all of him behind the flat of the cap
    'tetsugan.drive': dict(source=[(0,GREAT+'slash (2)',25),(33,GREAT+'slash (2)',58),(40,GREAT+'idle',8),(50,GREAT+'idle',18)], kind='thrust',
                           frames=[0,7,14,20,25,28,33,41,50], strikes=[4], cancel=6,
                           blade=[127,78,24,6,0,0,2,34,112], bend=dict(Spine=[0,8,12,16,24,24,20,8,0]),
                           point=dict(RightArm=([-78,-125,-150,-146,-100,-100,-100,-90,-78],[0,.8,.9,.7,.5,.5,.4,0,0]),
                                      RightForeArm=([34,12,0,0,0,0,0,10,34],[0,.8,.9,.7,.5,.5,.4,0,0]))),
    # The brace held: settled behind the stone, and the free hand calls him on. Exposures 0-2 come up into it, the last four let it down.
    # A clip without a blow must be one of the contract's own names, and this is the one for a guard that is a move.
    'IronGuard': dict(moves=['tetsugan.brace'], source=MAGIC+'Block Idle', frames=[1,3,5,7,9,11,13,15,17,19,21,23,25,27,29], cancel=10, settle=True,
                           blade=[90,40,LEVEL,10,8,9,10,11,11,11,12,20,48,84,118], weapon_yaw=[10,46,TURNED,66,64,63,62,62,62,62,62,54,36,14,0],
                           stand=ROOTED, bend=dict(Spine=[0,6,10,14,14,13,12,12,12,12,12,8,4,0,0]),
                           hands=['both','both','both','both','right','right','right','right','right','right','both','both','both','both','both'],
                           point=dict(RightArm=(-60,.9), RightForeArm=(14,.9),
                                      LeftArm=([-60,-60,-60,-50,-20,-14,-16,-12,-16,-14,-50,-60,-60,-60,-60],[0,0,0,.3,.9,.95,.95,.95,.95,.95,.3,0,0,0,0]),
                                      LeftForeArm=([14,14,14,14,14,72,16,74,16,72,20,14,14,14,14],[0,0,0,.3,.9,.95,.95,.95,.95,.95,.3,0,0,0,0]))),
    # The shove, straight off the brace: the stone thrown out into him with both hands
    'tetsugan.shove': dict(source=MAGIC+'2H Magic Attack 03', kind='slash', frames=[22,26,31,33,35,38,42,48,56], strikes=[2], cancel=4, enter=False, stand=ROOTED,
                           blade=[LEVEL,18,24,22,20,20,30,70,118], weapon_yaw=[TURNED,58,24,14,14,20,20,10,0], bend=dict(Spine=[12,4,16,20,20,16,10,4,0]),
                           point=dict(RightArm=([-60,-96,-28,-24,-26,-36,-50,-70,-78],[.9,.9,.6,.6,.6,.6,.6,.6,.6]),
                                      RightForeArm=([14,6,12,10,10,10,14,26,34],[.9,.9,.6,.6,.6,.6,.6,.6,.6]))),
    # Low Barrel Roll: laid down behind him and rolled over the deck through the shins, turning about itself
    'tetsugan.barrel': dict(source=GREAT+'slash (3)', kind='low', frames=[8,13,18,22,25,28,30,33,38,46,53], strikes=[5], cancel=7,
                            blade=[53,16,-16,-34,-42,-44,-42,-30,14,70,120], weapon_yaw=[180,184,190,186,130,14,-16,-10,0,0,0], bend=dict(Spine=[0,4,10,16,20,22,22,16,8,2,0]), stand=LOW,
                            roll=[0,0,30,120,250,400,520,620,700,720,720]),
    # Underhand Heave: both hands down to it, and the whole weight hauled up past his face
    'tetsugan.heave': dict(source=MAGIC+'2H Magic Attack 05', kind='slash', frames=[4,10,15,20,28,34,38,41,44,48,54,62,70], strikes=[7], cancel=9,
                           blade=[53,20,-14,-24,-26,-26,-24,4,48,72,86,104,120], weapon_yaw=[180,182,184,184,182,176,110,0,0,0,0,0,0]),
    # Two-Hand Drop, out of the air
    'tetsugan.airDrop': dict(source=AXE+'melee run jump attack', kind='slash', frames=[40,45,48,51,54,56,61,70,85,97], strikes=[4], cancel=6,
                             blade=[120,132,146,140,6,-40,-44,-34,20,110]),

    # The punch button: the club choked short, one knock and one back
    'cleaver.hack': dict(source=GREAT+'slash', kind='slash', frames=[3,8,12,16,20,22,24,31,38], strikes=[4], cancel=6,
                         blade=[127,138,146,124,12,-16,-28,40,116], stand=PLANTED),
    # the same knock with a long step under it
    'cleaver.stepHack': dict(source=GREAT+'slash (2)', kind='slash', frames=[7,13,20,25,27,29,31], strikes=[3], cancel=5, blade=[127,141,130,14,-18,-28,64]),
    'cleaver.hack2': dict(source=AXE+'melee combo attack ver. 2', kind='slash', frames=[36,40,43,46,48,50,53,58,62], strikes=[4], cancel=6,
                          blade=[53,20,0,-4,-4,14,24,70,116], weapon_yaw=[180,182,184,140,10,0,0,0,0], stand=PLANTED),
    'cleaver.lowHack': dict(source=GREAT+'slash (5)', kind='low', frames=[1,5,9,14,18,20,22,32,41], strikes=[4], cancel=6,
                            blade=[53,20,-10,-14,-10,-14,-16,40,116], weapon_yaw=[180,184,188,150,10,-8,-10,0,0], stand=LOW),
    'cleaver.kick': approved('FrontKick',[127,130,132,132,130,128,127],CARRY,moves=['cleaver.pushKick'],hands=one_hand(7)),
    'cleaver.lowKick': approved('Sweep',[127,130,133,133,133,130,128,127],CARRY,hands=one_hand(8)),
    'cleaver.airKick': approved('DropKick',[127,134,140,146,150,150,144,134,127],hands=one_hand(9)),
    'cleaver.airChop': dict(source=GREAT+'jump attack', kind='slash', frames=[17,23,29,33,35,37,45,57], strikes=[3], cancel=5,
                            blade=[124,132,138,-4,-32,-36,0,70]),
}
# His own three kicks (KageArts.cs), the weapon riding along in his right hand
CLIPS.update(techniques([127,130,134,138,142,144,144,142,138,134,130,128,127], [127,131,135,138,140,140,140,138,136,133,130,128,127], [127,131,135,139,141,141,140,137,133,129,127]))

# How long each move of TetsuganMoves.cs and of the family is, and its hit windows. Change them there and here together, then draw the clip again: a clip gets its
# drawings where the time goes. Once played_kage.json has an entry KageTetsugan (the exporter's), that one is taken and this table is not read.
MOVES = {**{'tetsugan.'+k:v for k,v in dict(
    check=[39,[[14,17]]], sweep=[43,[[13,17]]], drop=[62,[[22,27]]], drive=[46,[[16,21]]], brace=[62,[]], shove=[33,[[5,8]]], barrel=[45,[[14,18]]], heave=[48,[[15,20]]],
    airDrop=[46,[[11,32]]]).items()}, **{'cleaver.'+k:v for k,v in dict(
    hack=[28,[[10,15]]], stepHack=[33,[[10,15]]], hack2=[31,[[10,16]]], lowHack=[28,[[10,15]]], hew=[44,[[18,25]]], kick=[30,[[10,15]]], pushKick=[32,[[10,15]]],
    lowKick=[35,[[11,16]]], airKick=[44,[[6,34]]], airChop=[36,[[10,17]]]).items()}}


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
                 dest='KageTetsugan', manifest='kage_tetsugan_anims.json', leaps=(*BASE['leaps'],'tetsugan.airDrop'),
                 dress=('characters.kage_tetsugan_parts','Tetsugan'), weapon=dict(model='tetsugan', hilt=(14,0), tip=(58.3,0), hold=(9,16)))
