"""Kage with Tenkai, the rift greatblade (SAN-326): a sword as long as his shoulder is high, split in two down its length, that wins by choosing the second strike.

He carries it high past his rear shoulder (122), right hand tight behind the guard and left by the pommel, and guards with it hanging: the point down before him and the flat of both
rails across his whole body. That sets it apart from the tachi (point at the foe), from Onikiri (dragged) and from Tetsugan (level across the chest).

A cut that comes from below goes round behind him through weapon_yaw: 58 at 180 is the same line as the 122 of his stance at none.
"""
import json
from pathlib import Path
import played
from characters.kage_heavy import AXE, AXES, BASE, BORROWS, GREAT, SHIELD, approved, arms, one_hand, techniques
from characters.kage_tachi import CLIPS as TACHI
from moves_body import laid

MAGIC = 'Pro Magic Pack/Standing '
REST = 122
CARRY = dict(RightArm=(-126,.92), RightForeArm=(76,.92))      # his lead fist by the rear shoulder, so that the sword goes up behind his head
PLANTED = dict(front=24, back=25, reach=.965, flat=True)
ROOTED = dict(front=26, back=27, reach=.92, flat=True)
LOW = dict(front=25, back=26, reach=.9, flat=True)
# the guard: his right fist before his brow, the sword hanging from it across him
HANG = -64
HUNG = dict(RightArm=(-8,.94), RightForeArm=(44,.94))
BRACED = dict(front=25, back=27, reach=.93, flat=True)

# How the weapon goes over with him and comes to rest (moves_body.py)
FALLS = laid(REST,3)


def reach(upper, fore, weights):
    """The lead arm driven out along the two angles by a share at each exposure. Below zero it is on its way to or from the carry instead."""
    return {bone:([CARRY[bone][0] if w<0 else aim for w in weights],[abs(w) for w in weights]) for bone,aim in (('RightArm',upper),('RightForeArm',fore))}


def own(name, first, last, **more):
    """One of the tachi family's hilt blows with this sword: the same poses, out of this stance and back into it."""
    clip = dict(TACHI[name])
    blade = list(clip['blade'])
    blade[0], blade[-1] = first, last
    point = {}
    for bone,(aim,weight) in clip.get('point',{}).items():      # its own aims of the arms, but for the first pose and the last
        point[bone] = ([CARRY[bone][0],*aim[1:-1],CARRY[bone][0]] if isinstance(aim,list) else aim,weight)
    return {**clip,'blade':blade,'point':point,**more}


CLIPS = {
    'Idle': dict(source=GREAT+'idle', frames=[1,11,21,31,41,51], blade=[122,123,124,124,123,122], loop=True, fps=10, cancel=0, period=60, point=CARRY, stand=PLANTED,
                 bend=dict(Spine=-7)),
    'Walk': dict(source=GREAT+'walk', frames=[1,6,11,16,21,26,31,36], blade=[122,124,123,121,122,124,123,121], loop=True, fps=12, cancel=0, period=41, point=CARRY,
                 bend=dict(Spine=-6)),
    # a spear thrower's run: the fist by his ear and the sword over the shoulder
    'Run': dict(source=MAGIC+'Run Forward', frames=[1,5,9,13,17,20], blade=[136,138,137,136,138,137], loop=True, cancel=0, period=22,
                point=dict(RightArm=(-104,.9), RightForeArm=(76,.9))),
    'Crouch': dict(source=GREAT+'crouching (3)', frames=[1,12,23,34,45], blade=[114,115,116,115,114], loop=True, fps=12, cancel=0, period=54, point=CARRY),
    'Jump': dict(source=GREAT+'jump (2)', frames=[1,5,8,11,14,20,26], blade=[122,130,138,134,128,120,122], cancel=1, point=arms(CARRY,[1,.9,.8,.8,.8,.9,1])),
    # the hanging guard
    'Block': dict(source=GREAT+'blocking (2)', frames=[1,5,9,13], blade=[-30,-54,-62,HANG], cancel=0, stand=BRACED, point=HUNG, bend=dict(Spine=[-4,-6,-7,-8])),
    'Parry': dict(source=GREAT+'impact', frames=[1,5,8,12,18,27], blade=[HANG,-88,-80,-56,-60,HANG], cancel=3, stand=BRACED,
                  point=dict(RightArm=([-8,-26,-20,0,-6,-8],.94), RightForeArm=([44,66,60,36,42,44],.94)), bend=dict(Spine=[-8,-14,-12,-2,-6,-8])),
    'HitRecoil': dict(source=GREAT+'impact (3)', frames=[1,5,9,13,17,22,28,37], blade=[122,132,142,146,144,136,128,122], cancel=4, settle=True, stand=PLANTED,
                      point=arms(CARRY,[1,.8,.65,.6,.65,.8,.9,1]), hands='both'),
    'BackStep': approved('BackStep',[122,119,116,114,115,118,121,122],CARRY,moves=['backflip']),
    'Death': approved('Death',FALLS['Death'],arms(CARRY,[1,.75,.45,.2]+[0]*16),hands=one_hand(20, back=0)),
    'Launched': approved('Launched',FALLS['Launched'],hands=one_hand(10, back=0)),
    'GetUp': approved('GetUp',FALLS['GetUp'],arms(CARRY,[0]*6+[.25,.55,.85,1]),hands=['right']*7+['both']*3),
    'Kunai': approved('Kunai',[REST]*5,CARRY,moves=['kunai'],hands=one_hand(5)),

    # Flat Check: gathered upright against his shoulder, then the flat of both rails is thrown out into him behind both fists
    'tenkai.check': dict(source=GREAT+'attack', kind='slash', frames=[1,5,9,12,14,16,18,21,26,36], strikes=[4], cancel=6,
                         blade=[122,128,134,126,44,16,10,22,94,118], stand=dict(front=24, back=25, reach=.93, flat=True), point=arms(CARRY,[1,1,.9,.6,0,0,0,0,.8,1]),
                         bend=dict(Spine=[0,-8,-10,-6,8,14,14,10,4,0])),
    # Rising Split: let fall behind him, and both rails brought up through him from the knee
    'tenkai.split': dict(source=GREAT+'slash (4)', kind='slash', frames=[18,20,21,22,23,24,26,28,33,40,46], strikes=[4], cancel=7,
                         blade=[58,20,-16,-38,-36,8,58,92,128,124,124], weapon_yaw=[180,184,186,170,10,0,0,0,0,0,0], roll=[0,60,150,180,180,180,180,180,180,90,0], stand=ROOTED, enter=False),
    # Overhead Breach: the knee comes up under a sword that hangs behind his back, then one long step and the whole length of it into the ground
    'tenkai.breach': dict(source=MAGIC+'Idle 04', kind='slash', frames=[108,113,118,123,128,134,139,143,147,151,160,172,186], strikes=[7], cancel=10,
                          blade=[122,128,140,148,150,146,126,18,-26,-34,-34,-10,112], hands='both', point=arms(CARRY,[.9,.5]+[0]*10+[.9])),
    # Long Thrust: laid level by his cheek, and driven out over a deep lunge
    'tenkai.lunge': dict(source=[(0,GREAT+'idle',1),(9,GREAT+'idle',10),(17,'Polearm/Bayonet Stab',31),(29,'Polearm/Bayonet Stab',43),(43,GREAT+'idle',1)], kind='thrust',
                         frames=[0,4,9,12,14,16,18,21,27,35,43], strikes=[5], cancel=8, blade=[122,66,20,6,4,2,1,0,6,54,118],
                         point=dict(RightArm=([-126,-130,-140,-120,-50,-22,-22,-22,-24,-70,-126],.9), RightForeArm=([76,50,14,6,4,2,2,2,4,40,76],.9),
                                    LeftUpLeg=(-20,[0,0,.1,.7,.6,0,0,0,0,.6,0]), LeftLeg=(-96,[0,0,.1,.7,.4,0,0,0,0,.6,0])),
                         stand=dict(front=[24,24,24,28,34,37,37,37,37,30,24], back=[25,25,25,27,30,32,32,32,32,28,25], reach=[.94,.92,.9,.92,.94,.94,.93,.93,.93,.93,.94]),
                         bend=dict(Spine=[0,-4,-8,-2,8,12,12,12,8,2,0])),
    # Rift Step: out of the breach, the sword still low, one leap, and it is through the place before the foot is down
    'tenkai.step': dict(source=[(0,MAGIC+'Idle 04',160),(6,GREAT+'jump',6),(12,GREAT+'jump',12),(18,'Polearm/Bayonet Stab',31),(30,'Polearm/Bayonet Stab',43),(44,'Polearm/Bayonet Stab',57)], kind='thrust', enter=False,
                        frames=[0,3,6,9,12,15,18,24,31,38,44], strikes=[4], cancel=7, ground=[0,0,4,8,8,4,0,0,0,0,0], blade=[-34,-22,2,8,4,0,-2,-3,4,56,118],
                        point={**reach(-20,2,[0,0,.2,.5,.85,.9,.9,.8,.5,0,-.9]), 'LeftUpLeg':(-26,[0]*8+[.2,.7,.3]), 'LeftLeg':(-100,[0]*8+[.2,.7,.3])}),
    # The retreating guard: off the front foot and away behind the hanging sword
    'IronGuard': dict(moves=['tenkai.retreat'], source='Agile/Standing Dodge Backward', frames=[6,10,13,16,19,22,25,29,34,40,46], cancel=7, settle=True,
                      blade=[118,30,-40,HANG,HANG,HANG,HANG,HANG,-50,30,118],
                      point=dict(RightArm=([-110,-50,-8,-8,-8,-8,-8,-8,-20,-80,-126],.94), RightForeArm=([74,56,44,44,44,44,44,44,48,64,76],.94),
                                 RightUpLeg=(-84,[0]*10+[.5]), RightLeg=(-140,[0]*10+[.5]))),
    # Closing Cut: out of the breach the sword goes back over his far shoulder and level through the same place
    'tenkai.close': dict(source=[(0,AXE+'melee combo attack ver. 1',60),(29,AXE+'melee combo attack ver. 1',89),(43,GREAT+'idle',1)], kind='slash', frames=[0,6,12,18,22,25,27,29,36,43], strikes=[5], cancel=8, enter=False,
                         blade=[-34,10,38,30,12,2,0,4,62,120], weapon_yaw=[0,-60,-140,-176,-150,-30,8,20,10,0], stand=ROOTED, hands='both', point=arms(CARRY,[0]*8+[.4,.92])),
    # Low Draw: level behind his rear shoulder, and drawn low across the floor in front, all of him over his front knee
    'tenkai.draw': dict(source=[(0,AXE+'melee attack 360 low',17),(17,AXE+'melee attack 360 low',34),(31,GREAT+'idle',1)], kind='low', frames=[0,3,5,7,9,11,13,15,19,25,31], strikes=[5], cancel=8,
                        blade=[58,24,-8,-22,-24,-20,-18,-16,-6,56,118], weapon_yaw=[180,186,192,190,150,24,-10,-24,-10,0,0], stand=LOW, hands='both', point=arms(CARRY,[.5]+[0]*8+[.4,.92])),
    # Vertical Split: down on his heels over it, and straight up
    'tenkai.rise': dict(source=MAGIC+'2H Cast Spell 01', kind='slash', frames=[18,21,25,30,35,38,40,42,45,50,58,64], strikes=[5], cancel=8,
                        blade=[114,40,-30,-56,-52,-14,36,72,92,98,116,122], roll=[0,60,150,180,180,180,180,180,180,180,60,0], hands='both',
                        point={**arms(CARRY,[.7]+[0]*9+[.4,.9]), 'LeftUpLeg':(-40,[0]*11+[.5]), 'LeftLeg':(-110,[0]*11+[.5])}),
    # Falling Cleave
    'tenkai.cleave': dict(source=SHIELD+'attack', kind='slash', frames=[12,16,20,23,25,27,30,34,40,46], strikes=[4], cancel=7,
                          blade=[122,132,150,146,30,-34,-46,-46,-20,60], hands='both', point=reach(-14,-24,[-.9,-.2,0,0,.4,.8,.8,.7,.2,-.2])),
    # The hilt: the family's blows, out of the high carry
    'tachi.pommel': own('tachi.pommel',122,118,stand=PLANTED,point=arms(CARRY,[1,.4,0,0,0,0,.5,1])),
    'tachi.hiltRise': own('tachi.hiltRise',122,118),
    'tachi.lowPommel': own('tachi.lowPommel',122,102),
    'tachi.groundStab': own('tachi.groundStab',122,110,stand=ROOTED,point=arms(CARRY,[.9,0,0,0,0,0,.4,1])),
    'tachi.airHilt': own('tachi.airHilt',122,114),
    'tachi.kick': approved('FrontKick',[122,127,133,136,134,128,123],CARRY,moves=['tachi.pushKick'],hands=one_hand(7)),
    # the heel is on its way down through his head while it counts, not still on its way up
    'tachi.heelDrop': approved('HighKick',[122,128,134,138,138,128,123],CARRY,hands=one_hand(7, back=2),frames=[12,15,20,24,24,29,38]),
    'tachi.lowKick': approved('Sweep',[122,127,132,135,135,130,125,122],CARRY,hands=one_hand(8)),
    'tachi.airKick': approved('DropKick',[122,130,138,144,147,147,140,129,122],hands=one_hand(9)),
}
# His own three kicks (KageArts.cs), the weapon riding along in his right hand
CLIPS.update(techniques([122,125,130,135,138,140,140,138,135,131,127,124,122], [122,126,131,135,138,138,138,136,134,130,127,124,122], [122,126,131,135,138,138,137,134,130,125,123]))

# How long each move of TenkaiMoves.cs and of the family is, and its hit windows. Change them there and here together, then draw the clip again: a clip gets its drawings where the time
# goes. Once played_kage.json has an entry KageTenkai (the exporter's), that one is taken and this table is not read.
MOVES = {**{'tenkai.'+k:v for k,v in dict(
    check=[45,[[16,20]]], split=[45,[[14,18]]], breach=[60,[[22,26]]], lunge=[50,[[17,21]]], step=[46,[[14,19]]], retreat=[42,[]], close=[44,[]], draw=[46,[[15,19]]],
    rise=[50,[[16,21]]], cleave=[44,[[11,28]]]).items()}, **{'tachi.'+k:v for k,v in dict(
    pommel=[29,[[10,14]]], hiltRise=[34,[[10,15]]], stepPommel=[30,[[10,14]]], lowPommel=[25,[[7,11]]], groundStab=[36,[[14,21]]], kick=[28,[[10,14]]], pushKick=[30,[[10,14]]],
    lowKick=[26,[[8,12]]], heelDrop=[35,[[10,14]]], airHilt=[35,[[10,16]]], airKick=[42,[[6,32]]]).items()}}


def timed():
    """This set's entry of played_kage.json: how many frames of a fight each exposure is on show, at the slowest anything plays it. What every weapon shares is Iwakudaki's."""
    shared = json.loads(Path(__file__).parents[1].joinpath('played_kage.json').read_text())['KageIwakudaki']
    found = {k:shared[k] for k in ('BackStep','GetUp','Kunai','CompassHeel','ReturningHeel','TurningSideKick','Walk','Run')}
    him = dict(moves=MOVES,speed=1.)
    for key,clip in CLIPS.items():
        names = [m for m in (key,*clip.get('moves',())) if m in MOVES]
        if names:
            found[key] = [round(v,3) for v in played.stays(him,key,len(clip['frames']),clip.get('strikes',[]),names,0)]
    found['HitRecoil'] = [round(sum(shared['HitRecoil'])/len(CLIPS['HitRecoil']['frames']),3)]*len(CLIPS['HitRecoil']['frames'])
    return found


CHARACTER = dict(BASE, id='KageTenkai', anchors=True, clips=CLIPS, played=timed(), borrow=BORROWS, lender='KageCombat', canvas=1.75, out='kage-tenkai-render',
                 dest='KageTenkai', manifest='kage_tenkai_anims.json', leaps=(*BASE['leaps'],'tenkai.cleave'),
                 dress=('characters.kage_tenkai_parts','Tenkai'), weapon=dict(model='tenkai', hilt=(5,0), tip=(69,0), hold=(-19,-9)))
