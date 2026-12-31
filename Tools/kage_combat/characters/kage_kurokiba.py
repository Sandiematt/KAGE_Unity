"""Kage with Kurokiba, the bearded masakari (SAN-323): a great axe that wins by breaking a retreat.

He carries it low: the right hand by the butt at his hip, the left well up the haft, the poll by his rear shoulder (124) and the edge to the front.
What sets him apart from Onikiri, Iwakudaki and Tetsugan is the way back. The hook goes out as far as he can lean, over the foe and down behind him, and then he hauls:
head low, back bent, the beard coming home past his front foot. And his swings stay in the picture plane, so the head always shows its broad side.

lead names the part of the axe that lands (kage_kurokiba_parts.py). roll 180 turns the edge up, for the rising cut; the poll leads by itself when the head goes up unturned.
"""
import json
from pathlib import Path
import played
from characters.kage_heavy import AXE, AXES, BASE, BORROWS, GREAT, SHIELD, approved, arms, one_hand, techniques
from moves_body import laid

MAGIC = 'Pro Magic Pack/Standing '
STAB = 'Polearm/Bayonet Stab'
REST = 124
CARRY = dict(RightArm=(-98,.9), RightForeArm=(8,.9))
PROWL = dict(front=28, back=29, reach=.93, flat=True)
ROOTED = dict(front=28, back=29, reach=.9, flat=True)
LOW = dict(front=28, back=29, reach=.84, flat=True)

# How the weapon goes over with him and comes to rest (moves_body.py)
FALLS = laid(REST,3,fling=8)

CLIPS = {
    'Idle': dict(source=AXE+'idle', frames=[1,10,19,28,37,47], blade=[123,124,125,125,125,124], loop=True, fps=12, cancel=0, period=55, point=CARRY, stand=PROWL,
                 bend=dict(Spine=4)),
    'Walk': dict(source=AXE+'walk forward', frames=[1,6,11,16,21,26,31,36], blade=[124,126,125,123,124,126,125,123], loop=True, fps=12, cancel=0, period=40, point=CARRY,
                 bend=dict(Spine=6)),
    # the head low ahead of him, edge down: a boar with its tusks out
    'Run': dict(source=GREAT+'run (2)', frames=[1,4,7,10,13,16], blade=[-2,0,1,-1,0,1], loop=True, cancel=0, period=18, bend=dict(Spine=10),
                point=dict(RightArm=(-112,.85), RightForeArm=(-16,.85))),
    'Crouch': dict(source=AXES+'crouch idle', frames=[1,13,25,37,49], blade=[118,119,120,119,118], loop=True, fps=12, cancel=0, period=59, point=CARRY),
    'Jump': dict(source=AXE+'jump', frames=[10,16,20,24,28,37,43], blade=[123,128,119,108,106,118,125], cancel=1, point=arms(CARRY,[1,.8,.8,.8,.8,1,1])),
    # braced across the haft: fists wide apart, the head up before him
    'Block': dict(source=GREAT+'blocking (2)', frames=[1,5,9,13], blade=[108,86,72,70], cancel=0, stand=ROOTED),
    'Parry': dict(source=AXE+'block react large', frames=[1,7,10,13,22,37], blade=[70,50,40,52,64,70], cancel=3, stand=ROOTED),
    'HitRecoil': dict(source=GREAT+'impact (2)', frames=[5,9,13,17,22,28,37], blade=[124,117,108,101,105,116,124], cancel=4, settle=True, stand=PROWL,
                      point=arms(CARRY,[1,.7,.5,.5,.6,.9,1])),
    'BackStep': approved('BackStep',[124,121,118,116,117,120,123,124],CARRY,moves=['backflip']),
    'Death': approved('Death',FALLS['Death'],arms(CARRY,[1,.75,.45,.2]+[0]*16),hands=one_hand(20, back=0)),
    'Launched': approved('Launched',FALLS['Launched'],hands=one_hand(10, back=0)),
    'GetUp': approved('GetUp',FALLS['GetUp'],arms(CARRY,[0]*6+[.25,.55,.85,1]),hands=['right']*7+['both']*3),
    'Kunai': approved('Kunai',[REST]*5,CARRY,moves=['kunai'],hands=one_hand(5)),

    # Short Chop: straight off the shoulder, close to the body, the edge falling through him
    'kurokiba.chop': dict(source=SHIELD+'slash', kind='slash', frames=[1,5,9,13,17,19,21,24,31,40], strikes=[5], cancel=7, stand=ROOTED, stance_yaw=[50,50,48,44,38,34,34,36,44,50], chest_yaw=[43,45,45,40,32,28,28,30,38,43],
                          blade=[124,132,140,142,98,18,-10,-18,14,100], bend=dict(Spine=[4,-2,-6,-6,2,8,12,12,6,4]),
                          point=dict(RightArm=([-98,-90,-40,0,-10,-44,-66,-74,-90,-98],[.8,.4,0,0,.5,.8,.8,.8,.8,.9]), RightForeArm=([8,60,90,60,20,-8,-16,-14,0,8],[.8,.4,0,0,.5,.8,.8,.8,.8,.9]))),
    # Poll Strike: the head let down past his front knee and ripped back up with its blunt side first, under the chin
    'kurokiba.poll': dict(source=[(0,AXE+'melee combo attack ver. 3',1),(10,AXE+'melee combo attack ver. 3',36),(24,AXE+'melee combo attack ver. 3',50),(40,AXE+'idle',10)],
                          kind='slash', frames=[0,4,8,11,16,20,23,25,31,40], strikes=[5], cancel=7, stand=ROOTED, lead='poll',
                          blade=[124,70,4,-30,-26,8,34,44,74,110], bend=dict(Spine=[2,8,16,20,14,2,-4,-6,-2,2])),
    # Diagonal Hew: a whole circle over his head, one step, and down through him from shoulder to hip
    'kurokiba.hew': dict(moves=['cleaver.hew'], source=[(0,AXE+'melee combo attack ver. 1',18),(24,AXE+'melee combo attack ver. 1',42),(39,AXE+'melee combo attack ver. 1',57),(43,AXE+'melee combo attack ver. 1',60),(60,AXE+'idle',10)], kind='slash',
                         frames=[0,6,12,18,24,29,34,38,41,43,51,60], strikes=[7], cancel=9, stand=dict(PROWL, reach=[.93,.93,.95,.96,.96,.95,.9,.86,.83,.82,.85,.93]),
                         blade=[124,92,84,106,134,148,104,14,-22,-32,6,110], bend=dict(Spine=[4,2,0,-4,-8,-8,2,14,20,22,14,4])),
    # The Hook: out over him as far as he can lean, down behind him, and hauled home
    'kurokiba.hook': dict(source=[(0,STAB,1),(18,STAB,22),(34,STAB,38),(46,MAGIC+'2H Magic Attack 02',21),(53,MAGIC+'2H Magic Attack 02',28),(72,AXE+'idle',10)], kind='slash',
                          frames=[0,10,18,25,30,34,38,42,46,53,62,72], strikes=[4,6], cancel=9, lead=['edge']*6+['hook']*6,
                          blade=[124,132,126,84,26,5,4,2,1,-2,34,114],
                          stand=dict(PROWL, reach=[.93,.91,.9,.94,.97,.98,.95,.94,.94,.94,.92,.93], sway=[0,-3,-2,2,4,4,3.5,-1,-3,-3,-1,0]),
                          bend=dict(Spine=[4,-4,-2,8,16,20,18,-2,-8,-8,-2,4]),
                          point=dict(RightArm=([-98,-120,-60,-10,-14,-20,-26,-110,-130,-130,-110,-98],[.8,.5,.5,.7,.8,.8,.8,.8,.9,.9,.8,.9]),
                                     RightForeArm=([8,20,40,10,-4,-10,-8,6,16,16,8,8],[.8,.5,.5,.7,.8,.8,.7,.8,.9,.9,.8,.9]))),
    # The Step In, off a hook that holds somebody too heavy to come: the beard stays where it is and he hauls himself to it, one short step, and gives him the haft
    'kurokiba.haul': dict(source=[(0,SHIELD+'slash',2),(24,SHIELD+'slash',26),(40,AXE+'idle',10)], kind='palm', frames=[0,4,8,12,16,20,23,31,40], strikes=[5], cancel=7, enter=False,
                          lead='haft', blade=[-2,2,4,10,44,72,78,86,116], stance_yaw=[40,38,36,36,38,40,40,46,50], chest_yaw=[20,18,16,20,28,34,34,40,43],
                          bend=dict(Spine=[-8,-2,8,14,10,8,10,6,4], RightLeg=[0,0,0,14,30,12,22,34,0]),
                          point=dict(RightArm=([-130,-100,-60,-60,-46,-22,-20,-70,-98],[.9,.8,.8,.8,.8,.95,.95,.8,.9]), RightForeArm=([16,0,-10,-10,0,-6,-8,8,8],[.9,.8,.8,.8,.8,.8,.8,.8,.9]))),
    # Haft Check: both fists and the shaft between them, driven into his chest
    'kurokiba.check': dict(source=MAGIC+'2H Magic Attack 04', kind='palm', frames=[1,6,14,23,29,33,36,82,101], strikes=[4], cancel=6, stand=ROOTED, lead='haft',
                           blade=[124,108,98,96,86,82,82,92,114], bend=dict(Spine=[2,-2,-6,-4,10,14,14,6,2])),
    # Ankle Reap: round behind him, low, and the beard through the ankle
    'kurokiba.reap': dict(source=MAGIC+'2H Magic Attack 01', kind='low',
                          frames=[1,8,15,22,29,34,38,43,62,82], strikes=[5], cancel=7, stand=LOW,
                          blade=[56,16,-14,-26,-24,-16,-14,-10,34,114], weapon_yaw=[180,184,186,176,100,18,-6,-14,-4,0], roll=[180,150,120,95,62,36,28,34,20,0],
                          bend=dict(Spine=[4,8,14,18,20,20,18,14,6,4]),
                          point=dict(RightArm=([-98,-110,-120,-110,-80,-62,-66,-80,-90,-98],[.8,.6,.6,.7,.85,.9,.9,.9,.9,.9]), RightForeArm=([8,0,-20,-30,-24,-22,-20,-14,0,8],[.8,.6,.6,.7,.85,.9,.9,.9,.9,.9]))),
    # Rising Edge: down on the knee with it, the edge turned over, and all the way up
    'kurokiba.rise': dict(source=MAGIC+'2H Cast Spell 01', kind='slash', frames=[1,8,15,22,28,33,36,38,40,42,52,66], strikes=[6], cancel=8, stand=dict(PROWL, reach=[.93,.9,.84,.81,.8,.82,.88,.94,.97,.98,.96,.93]),
                          blade=[56,24,-12,-30,-38,-36,-6,30,62,78,92,116], weapon_yaw=[180,182,184,182,150,70,0,0,0,0,0,0], roll=[180,180,180,180,180,180,180,180,180,180,280,360],
                          point=dict(RightArm=([-98,-110,-120,-120,-100,-84,-34,0,30,44,0,-98],[.8,.6,.6,.6,.7,.8,.9,.8,.6,.4,.3,.9]), RightForeArm=([8,0,-30,-40,-40,-40,-16,24,60,74,60,8],[.8,.6,.6,.6,.7,.8,.9,.8,.6,.4,.3,.9]))),
    # Falling Wedge, out of the air
    'kurokiba.wedge': dict(source=SHIELD+'attack', kind='slash', frames=[20,23,26,29,33,36,38,42,50,60], strikes=[5], cancel=7,
                           blade=[112,130,146,150,120,2,-40,-46,-24,60], bend=dict(Spine=[0,-6,-10,-10,0,10,14,14,8,2])),

    # The punch button: the haft choked up, one knock down and one back
    'cleaver.hack': dict(source=AXE+'melee combo attack ver. 3', kind='slash', frames=[1,8,15,22,26,28,30,33,54,82], strikes=[5], cancel=7, stand=PROWL,
                         blade=[124,126,132,130,70,10,-14,-22,40,110]),
    # the same knock with a long step under it
    'cleaver.stepHack': dict(source=GREAT+'slash (2)', kind='slash', frames=[7,13,20,25,27,29,31], strikes=[3], cancel=5, blade=[124,130,122,14,-16,-24,60]),
    'cleaver.hack2': dict(source=AXE+'melee combo attack ver. 2', kind='slash', frames=[36,40,43,46,48,50,53,58,62], strikes=[4], cancel=6, lead='poll', stand=PROWL,
                          blade=[124,40,-20,-24,2,24,38,70,108]),
    'cleaver.lowHack': dict(source=SHIELD+'slash (5)', kind='low', frames=[1,5,9,14,18,20,22,32,41], strikes=[4], cancel=6,
                            blade=[124,128,120,60,-10,-20,-24,30,108], stand=LOW),
    'cleaver.kick': approved('FrontKick',[124,127,129,129,127,125,124],CARRY,moves=['cleaver.pushKick'],hands=one_hand(7)),
    'cleaver.lowKick': approved('Sweep',[124,127,130,130,130,127,125,124],CARRY,hands=one_hand(8)),
    'cleaver.airKick': approved('DropKick',[124,131,137,143,147,147,141,131,124],hands=one_hand(9)),
    'cleaver.airChop': dict(source=GREAT+'jump attack', kind='slash', frames=[17,23,29,33,35,37,45,57], strikes=[3], cancel=5,
                            blade=[116,124,130,0,-28,-32,4,72]),
}
# His own three kicks (KageArts.cs), the weapon riding along in his right hand
CLIPS.update(techniques([124,127,131,135,139,141,141,139,135,131,127,125,124], [124,128,132,135,137,137,137,135,133,130,127,125,124], [124,128,132,136,138,138,137,134,130,126,124]))

# How long each move of KurokibaMoves.cs and of the family is, and its hit windows. Change them there and here together, then draw the clip again: a clip gets its
# drawings where the time goes. Once played_kage.json has an entry KageKurokiba (the exporter's), that one is taken and this table is not read.
MOVES = {**{'kurokiba.'+k:v for k,v in dict(
    chop=[42,[[15,18]]], poll=[38,[[12,15]]], hew=[60,[[22,27]]], hook=[66,[[17,19],[20,28]]], check=[33,[[9,12]]], haul=[36,[[12,15]]], reap=[46,[[14,18]]], rise=[49,[[15,20]]],
    wedge=[46,[[11,32]]]).items()}, **{'cleaver.'+k:v for k,v in dict(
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


CHARACTER = dict(BASE, id='KageKurokiba', anchors=True, clips=CLIPS, played=timed(), borrow=BORROWS, lender='KageCombat', canvas=1.5, out='kage-kurokiba-render',
                 dest='KageKurokiba', manifest='kage_kurokiba_anims.json', leaps=(*BASE['leaps'],'kurokiba.wedge'),
                 dress=('characters.kage_kurokiba_parts','Kurokiba'), weapon=dict(model='kurokiba', hilt=(18,0), tip=(58.4,-10.6), hold=(14,21)))
