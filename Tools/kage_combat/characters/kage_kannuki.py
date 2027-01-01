"""Kage with Kannuki, the gatebolt tonfa (SAN-318): upright and closed, a bar folded along the outside of each forearm and the lead elbow high. He takes the blow on
the iron and pays it back at arm's length: short ends, elbows, and one bar at a time that turns out on its side handle, goes round and folds home.

He must not read as Tsubame with other pictures. Tsubame is low and spread, with both blades out all the time; here nothing is out but in the blow itself. So every
bar follows the forearm it lies on (fold in kage_kannuki_parts.py), and a clip only says when one is turned out: `turned`, below.

The moves, their frames and their cues: docs/weapon-moves/kannuki.md. The model: kage_kannuki_parts.py.
"""
import json
from math import cos, tau
from pathlib import Path
import played
from characters.kage_heavy import BASE, BORROWS, SHIELD, approved, techniques
from moves_body import laid

QUAD, CROSS, STRIDE, RISING = ('Unarmed/'+n for n in ('Quad Punch','Punching','Punch To Elbow Combo','Elbow Uppercut Combo'))
JUMP = SHIELD+'jump'
KNEE, KNEE2 = 'Unarmed/Flying Knee Punch Combo', 'Unarmed/./Flying Knee Punch Combo'     # one file, two names: a splice leaves out the metre he flies between them

FRONT, BACK = 21, 22                    # mm from his hips to each foot
STAND = dict(front=FRONT, back=BACK, reach=.965, flat=True)
# The arms at rest: the left forearm upright ahead of his face, its elbow at the height of the shoulder, the right fist before the breast. (upper arm, forearm)
R, L = (-96,46), (-4,74)


def arms(right, left, weight=.95):
    """Both arms in the picture plane, a pair (upper arm, forearm) for each exposure or one for all of them. None in a list is the stance."""
    found = {}
    for side,pairs,rest in (('Right',right,R),('Left',left,L)):
        many = isinstance(pairs,list)
        pairs = [p or rest for p in (pairs if many else [pairs])]
        for bone,k in (('Arm',0),('ForeArm',1)):
            aim = [p[k] for p in pairs]
            found[side+bone] = (aim if many else aim[0],weight)
    return found


GUARD = arms(R,L)


def turned(prefix, out, blade, yaw=180, roll=0):
    """One bar in the clips where it leaves the forearm. out: 0 folded, 1 turned out. blade and yaw: where it points then. A yaw from 180 to 0 is the pivot round
    an upright handle, level, past the camera; with a roll of 90 the handle lies toward the camera and the bar turns in the picture, at 180 less the blade's angle."""
    main = not prefix
    return {prefix+'out':out, prefix+'blade':blade, ('weapon_yaw' if main else 'off_yaw'):yaw, prefix+'roll':roll}


def held(count, **more):
    """The fields of a clip in which both bars stay folded, but for what more says."""
    return {**turned('',0,[-R[1]]*count),**turned('off_',0,[-L[1]]*count),**more}


def planted(sway, reach=.965, front=FRONT, back=BACK, **more):
    """Both feet stand still where the stance has them, and his hips go over them by sway, mm. The take gives the trunk."""
    return dict(centre='still', stand=dict(front=front,back=back,reach=reach,sway=sway,flat=True), **more)


def home(take, first, last, over=6):
    """The take from first to last, times and source frames alike, and in over more frames back into the stance on the spot. After a blow with the rear foot
    in front that is a switch step: the clip lifts him a little in it (HOP), and the feet change places in the air."""
    return [(first,take,first),(last,take,last),(last+over,SHIELD+'idle',1)]


HOP = 2.4       # mm between the deck and his lower foot in the middle of it, and in the skip that brings him in


def skipping(key, clip):
    """He skips in: both feet are just off the deck until the blow lands, and once more as he comes back into the stance. So the game may carry him further than the take
    does and no planted foot slides. Where the take makes the step itself (STRIDES) only its first drawing is, which brings
    him out of the stance. Not in a clip that says its own ground."""
    count, strike = len(clip['frames']), clip['strikes'][0]
    into = range(1) if key in STRIDES else range(strike)
    return dict(clip,ground=[HOP if k in into or k in (count-2,count-3,count-4) and k>clip['strikes'][-1]+2 else 'foot' for k in range(count)])


STRIDES = 'kannuki.elbow', 'kannuki.swing', 'kannuki.answer'


# The bars go over with him and come to rest level on the deck
FALLS = {k:turned('',[1]*len(v),v) for k,v in laid(-46,0,fling=-20).items()}
OFF_FALLS = {k:turned('off_',[1]*len(v),v) for k,v in laid(-74,0,fling=-20).items()}


def fallen(key):
    fields = {**FALLS[key],**OFF_FALLS[key]}
    return approved(key,fields.pop('blade'),**fields)


def pumping(u):
    """The arms of the run at the share u of its cycle, elbows bent, a bar along each forearm."""
    a = cos(tau*u)
    return (-92-42*a,-6-46*a), (-92+42*a,-6+46*a)


RUNS = [pumping(k/8) for k in range(8)]


def legwork(key, count, right=R, left=L, **more):
    """One of his approved kicks with his guard up and both bars folded."""
    fields = held(count,**more)
    return approved(key,fields.pop('blade'),arms(right,left),**fields)


CLIPS = {
    # ---------------------------------------------------------------- between the blows
    'Idle': dict(source=SHIELD+'idle', frames=[1,4,8,13,101,95,90,84], loop=True, fps=12, cancel=0, blend=[3,7], stand=dict(STAND,sway=[0,1,2,3,3,2,1,0]), bend=dict(Spine=13), point=GUARD, **held(8)),
    'Walk': dict(source=SHIELD+'walk', frames=[1,4,7,10,13,16,19,22,25,28,31], period=33, loop=True, fps=12, cancel=0, bend=dict(Spine=11), point=GUARD, **held(11)),
    'Run': dict(source=SHIELD+'run', frames=[2,5,7,10,13,15,18,21], loop=True, cancel=0, bend=dict(Spine=8), point=arms([a for a,_ in RUNS],[b for _,b in RUNS]), **held(8)),
    'Crouch': dict(source=SHIELD+'crouch idle', frames=[1,10,19,28,37,46,55,64], loop=True, fps=12, cancel=0, point=arms((-84,52),(-10,72)), **held(8)),
    'Jump': dict(source=JUMP, frames=[3,5,8,12,18,22,25], cancel=1, point=arms([None,(-80,60),(-70,66),(-76,60),(-90,50),(-94,48),None],[None,(10,84),(16,92),(8,86),(-2,78),(-4,74),None]), **held(7)),
    # A wall: the left bar before his face, the right one under it.
    'Block': dict(source=SHIELD+'block idle', frames=[1,8,15,22], cancel=0, stand=dict(STAND,reach=.9), bend=dict(Spine=8),
                  point=arms([None,(-82,60),(-78,66),(-78,67)],[None,(-8,86),(-10,93),(-10,94)]), **held(4)),
    # The left bar is driven into the blow and gives.
    'Parry': dict(source=SHIELD+'block', frames=[16,15,13,11,8,6], cancel=3, stand=dict(STAND,reach=.9), bend=dict(Spine=8),
                  point=arms([(-78,67),(-86,60),(-94,52),(-90,56),(-82,64),(-78,67)],[(-10,94),(0,72),(6,52),(2,66),(-6,84),(-10,94)]), **held(6)),
    'HitRecoil': dict(source=SHIELD+'impact (3)', frames=[3,7,10,13,16,22], cancel=4, settle=True, stand=STAND,
                      point=arms([None,(-110,30),(-124,10),(-120,16),(-106,34),None],[None,(16,96),(26,112),(20,104),(6,86),None]), **held(6)),
    'BackStep': legwork('BackStep',8,moves=['backflip']),
    'Death': fallen('Death'), 'Launched': fallen('Launched'), 'GetUp': fallen('GetUp'),
    'Kunai': approved('Kunai',[-46]*5,dict(RightArm=(-96,.95),RightForeArm=(46,.95)),moves=['kunai'],stand=STAND,**{k:v for k,v in held(5).items() if k!='blade'}),
    # The cross guard (Back + Weapon): he drops under both forearms, and what touches them is answered (kannuki.answer).
    'IronGuard': dict(moves=['kannuki.guard'], source='Agile/Dodging', frames=[4,13,18.5,21,23,28,34,41], cancel=5, enter=True, ground=['foot',HOP,'foot','foot','foot','foot',HOP,'foot'], bend=dict(Spine=[8,6,2,2,2,6,8,8]), settle=True,
                      point=arms([None,(-50,100),(-24,124),(-22,126),(-24,124),(-50,96),(-90,56),None],[None,(-40,70),(-62,58),(-60,56),(-62,58),(-40,64),(-8,72),None]), **held(8)),
    # ---------------------------------------------------------------- the string (Weapon x3)
    # The left bar flicked out along the lead arm: hand, hip and front foot go together.
    'kannuki.jab': dict(source=home(QUAD,9,20), kind='slash', blow='off', frames=[9,12,15,16,18,22,26], strikes=[2], cancel=4, bend=dict(Spine=[8,-4,15,17,14,8,8]),
                        point=dict(LeftArm=([0,0,8,8,6,0,0],[0,0,.35,.35,.2,0,0]),LeftForeArm=([0,0,8,6,4,0,0],[0,0,.35,.35,.2,0,0])),
                        **{**held(7),**turned('off_',[0,.5,1,1,1,.5,0],[-74,-40,8,6,0,-40,-74],[180,170,6,0,-10,-120,-180])}),
    # The rear foot comes through, and the right elbow rises over it, the end of the folded bar first.
    'kannuki.elbow': dict(source=home(STRIDE,33,43), kind='slash', frames=[33,35,39.3,40.5,43,46,49], strikes=[2], cancel=4, bend=dict(Spine=[10,10,-2,-4,0,4,6]), **held(7)),
    # A whole stride behind the right bar, which goes round its handle level and lands with the foot.
    'kannuki.swing': dict(moves=['twin.fang1','twin.fang2','twin.fang4','twin.dashThrough'], source=home(SHIELD+'attack (2)',10,19,7), kind='slash', frames=[10,12.5,17,17.8,19,22.5,26], strikes=[2], cancel=4,
                          bend=dict(Spine=[0,-8,10,14,16,8,6]),
                          **{**held(7),**turned('',[0,1,1,1,1,.4,0],[-46,6,6,2,-14,-40,-46],[180,176,6,-14,-80,-170,-180])}),
    # ---------------------------------------------------------------- Weapon and a direction
    # The bolt goes home: a long low lunge off the rear foot, the left bar out ahead of him. Its next blow is the elbow the take goes on to.
    'kannuki.step': dict(source=home(STRIDE,12,23,6), kind='thrust', blow='off', frames=[12,16,21,21.7,23,26,29], strikes=[2], cancel=4, bend=dict(Spine=[8,0,15,17,14,10,8]),
                         **{**held(7),**turned('off_',[0,.7,1,1,1,.4,0],[-74,-30,-4,-4,-4,-40,-74],[180,170,4,0,-20,-120,-180])}),
    # Round on the front foot, down over the lead knee, and the right bar goes through at the shins.
    'kannuki.low': dict(moves=['twin.lowSlice','twin.groundStab'], source='Pro Melee Axe Pack/standing melee attack 360 low', kind='low', frames=[20,24.5,30,31.2,33.5,37,45,54], strikes=[2], cancel=4, bend=dict(Spine=[0,-4,22,24,18,8,6,6]),
                        point=dict(RightArm=(-54,[0,0,.35,.35,0,0,0,0])),
                        **{**held(8),**turned('',[0,1,1,1,1,1,.4,0],[-46,10,-20,-22,-18,-10,-30,-46],[180,176,6,-14,-70,-130,-170,-180])}),
    # The bar from under and behind his hip to over his head, and his whole back opens behind it.
    'kannuki.lift': dict(moves=['twin.fang3','twin.crossSlash'], source=home('Pro Melee Axe Pack/standing melee attack backhand',23,41), kind='slash', frames=[23,28,32.2,34.6,37,41,44,47], strikes=[2], cancel=4, canvas=1.35,
                         ground=[HOP,HOP,'foot','foot','foot','foot',HOP,'foot'], bend=dict(Spine=[8,18,8,-2,-4,-2,2,6]),
                         **{**held(8),**turned('',[0,1,1,1,1,1,.4,0],[-46,-70,-166,-222,-256,-280,-380,-406],180,[0,80,90,90,90,90,20,0])}),
    # Out of the cross guard: the right elbow rises through the opening, the bar opens over his head and comes down.
    'kannuki.answer': dict(source=home(STRIDE,85,108), kind='slash', frames=[85,90.8,92.2,96,104,105.5,108,111,114], strikes=[1,4], cancel=6, enter=False, canvas=1.25,
                           ground=['foot','foot',HOP,HOP,'foot','foot','foot',HOP,'foot'], bend=dict(Spine=[16,4,-4,-6,14,17,12,8,6]),
                           **{**held(9),**turned('',[0,0,0,1,1,1,1,.3,0],[-46,-46,-46,-76,-174,-164,-160,-380,-406],180,[0,0,0,90,90,90,90,20,0])}),
    # Both bars over his head and down in front of him.
    'kannuki.drop': dict(moves=['twin.airSpin'], source=JUMP, kind='slash', frames=[8,10.5,14,15.5,17,19,22,26], strikes=[2], cancel=6, settle=False, ground='body', blow='both', canvas=1.3,
                         bend=dict(Spine=[2,-14,14,24,26,20,12,8]),
                         point={**arms([None,(96,128),(12,0),(-24,-34),(-30,-40),(-60,-10),(-90,30),None],[None,(88,120),(20,8),(-14,-26),(-20,-32),(-30,10),(-10,60),None],1),
                                **dict(RightUpLeg=([-40,-10,-24,-30,-34,-46,-60,-72],.9),RightLeg=([-110,-126,-134,-134,-132,-122,-110,-105],.9),
                                       LeftUpLeg=([-50,-24,-10,-12,-16,-34,-60,-72],.9),LeftLeg=([-120,-128,-118,-114,-112,-110,-108,-105],.9))},
                         **{**turned('',[0,1,1,1,1,1,.3,0],[-46,30,164,210,222,250,300,314],180,[0,90,90,90,90,90,30,0]),
                            **turned('off_',[0,1,1,1,1,1,.3,0],[-74,22,156,202,214,240,276,286],180,[0,90,90,90,90,90,30,0])}),
    # The opened gate: he leans all of himself back behind the sole of his right foot, both bars thrown open.
    'kannuki.kick': dict(source='Capoeira/bencao', kind='kick', frames=[9,13,17,19.5,22,26,30,35,39], strikes=[2], cancel=5, limb=('RightFoot',.84), canvas=1.3, bend=dict(RightUpLeg=[0,0,18,22,20,8,0,0,0]),
                         point=dict(RightArm=(-160,[0,0,.35,.35,.35,.2,0,0,0]),LeftArm=(150,[0,0,.35,.35,.35,.2,0,0,0])),
                         **{**held(9),**turned('',[0,.6,1,1,1,1,.5,0,0],[-46,-40,-24,-22,-24,-40,-46,-46,-46],180),**turned('off_',[0,.6,1,1,1,1,.5,0,0],[-74,-20,26,28,26,0,-74,-74,-74],180)}),
    # The Special: a knee that lifts him off the deck with the foe on it, and both bars down on what it threw up.
    'kannuki.breaker': dict(source=[(0,KNEE,16),(13,KNEE,29),(16,KNEE2,43),(24,KNEE2,51),(31,SHIELD+'idle',1)], kind='kick', frames=[0,4,8.5,11,16,20,23,24,27.5,31], strikes=[2,6], cancel=8, canvas=1.4,
                            limbs=['knee']*5+[None]*5, blow='both', ground=[HOP,HOP,8,11,16,8,'foot','foot',HOP,'foot'], bend=dict(Spine=[10,4,-4,-6,-8,4,10,14,10,6]),
                            **{**held(10),**turned('',[0,0,0,0,1,1,1,1,.6,0],[-46,-46,-46,-46,-290,-215,-146,-140,-100,-46],180,[0,0,0,0,90,90,90,90,40,0]),
                               **turned('off_',[0,0,0,0,1,1,1,1,.6,0],[-74,-74,-74,-74,-270,-200,-138,-132,-100,-74],180,[0,0,0,0,90,90,90,90,40,0])}),
    # ---------------------------------------------------------------- Punch: the short ends
    'kannuki.check': dict(moves=['twin.jab'], source=CROSS, kind='palm', frames=[2,6,11,12,14.5,19,25], strikes=[2], cancel=4, limb=('RightHand',.27), bend=dict(Spine=[8,-4,14,15,12,8,8]),
                          point=dict(RightArm=([0,0,4,4,0,0,0],[0,0,.35,.35,.2,0,0]),RightForeArm=([0,0,6,6,0,0,0],[0,0,.35,.35,.2,0,0])), **held(7)),
    # The left elbow across, out of the shoulder.
    'kannuki.hook': dict(moves=['twin.hook'], source=home('Unarmed/Uppercut',9,20), kind='palm', frames=[9,12.5,15.6,17,19,22.5,26], strikes=[2], cancel=4, limb=('LeftHand',.27), bend=dict(Spine=[8,16,4,0,-2,4,8]), **held(7)),
    'kannuki.duck': dict(moves=['twin.crouchJab'], source='Capoeira/esquiva 3', kind='palm', frames=[17,28,42,44,47,52,57], strikes=[2], cancel=4, limb=('LeftHand',.27), point=dict(LeftArm=(-4,[0,0,.35,.35,0,0,0]),LeftForeArm=(0,[0,0,.35,.35,0,0,0])), **held(7)),
    # The longest line he has: rear foot, back, shoulder and the right bar.
    'kannuki.drive': dict(moves=['twin.lunge'], source='Unarmed/Cross Punch', kind='thrust', frames=[20,26,33,35,38,43,50], strikes=[2], cancel=4, bend=dict(Spine=[4,-6,12,13,10,8,8]),
                          **{**held(7),**turned('',[0,.6,1,1,1,.5,0],[-46,-20,2,0,-6,-30,-46],[180,170,6,0,-10,-120,-180])}),
    # Both short ends down into a foe on the floor.
    'kannuki.pound': dict(source='Pro Magic Pack/Standing 2H Magic Area Attack 01', kind='palm', frames=[22,30,42,44,48,56,70], strikes=[2], cancel=4, limb=[('LeftHand',.27),('RightHand',.27)],
                          bend=dict(Spine=[2,-6,40,42,34,14,8],RightArm=[0,0,-62,-64,-44,0,0],LeftArm=[0,0,-54,-56,-38,0,0]), **held(7)),
    'kannuki.airCheck': legwork('AirPunch',8,[(60,120),(80,130),(-8,-20),(-24,-32),(-26,-34),(-50,-10),(-90,30),None],[None,(4,84),(-30,70),(-40,66),(-40,66),(-30,70),(-10,74),None],moves=['twin.airJab','twin.dive']),

    # ---------------------------------------------------------------- Kick: shin, sole and knee
    'kannuki.snap': dict(moves=['twin.kick1','twin.backKick'], source='Bosses/Mma Kick(2)', kind='kick', frames=[10,13.5,17.6,19,21,25,31,38], strikes=[2], cancel=4, limb=('RightFoot',.5), **held(8)),
    'kannuki.turn': dict(moves=['twin.kick2'], source='Bosses/Mma Kick(1)', kind='kick', frames=[9,13.5,18,20.5,24,30,36,43], strikes=[2], cancel=4, limb=('RightFoot',.84), bend=dict(RightUpLeg=[0,0,15,19,13,0,0,0]), **held(8)),
    'kannuki.shove': dict(moves=['twin.pushKick'], source='Bosses/Mma Kick', kind='kick', frames=[11,15.5,20,21.5,23.5,28,33,39], strikes=[2], cancel=4, limb=('RightFoot',.84), **held(8)),
    # Up on the toes of the left foot and the right knee through his middle.
    'kannuki.knee': dict(source=home('Unarmed/Kicking(1)',22,33), kind='kick', frames=[22,26,30,31.5,33,36,39], strikes=[2], cancel=4, limb='knee', ground=[HOP,HOP,'foot',1.2,1.2,HOP,'foot'], bend=dict(Spine=[10,8,-4,-6,-2,6,8],RightUpLeg=[0,0,14,20,16,0,0]), **held(7)),
    'kannuki.sweep': legwork('Sweep',8,(-100,10),(-34,36),moves=['twin.sweep']),
    'kannuki.airKick': legwork('DropKick',9,moves=['twin.airKick']),
}
CLIPS.update({k:skipping(k,c) for k,c in CLIPS.items() if k.startswith('kannuki.') and 'ground' not in c and k not in ('kannuki.airCheck','kannuki.airKick','kannuki.drop')})
# The three kicks he has with every weapon (KageArts.cs)
_no = [0]*13, [0]*13, [0]*11
CLIPS.update(techniques(*_no,hands=None,weapon_yaw=180,off_yaw=180,off_blade=[list(v) for v in _no]))

# How long each move of KannukiMoves.cs is, and its hit windows. Change them there and here together, then draw the clip again: a clip gets its drawings where
# the time goes. Once played_kage.json has an entry KageKannuki (the exporter's), that one is taken and this table is not read.
MOVES = {'kannuki.'+k:v for k,v in dict(
    jab=[17,[[5,6]]], elbow=[21,[[6,7]]], swing=[30,[[9,11]]], step=[25,[[9,10]]], low=[29,[[9,10]]], lift=[29,[[8,11]]], answer=[29,[[4,5],[11,13]]], drop=[26,[[7,11]]], kick=[30,[[8,10]]],
    breaker=[34,[[8,9],[18,20]]], check=[15,[[5,6]]], hook=[19,[[6,7]]], duck=[16,[[5,6]]], drive=[22,[[8,10]]], pound=[20,[[8,10]]], airCheck=[16,[[5,9]]],
    snap=[18,[[6,7]]], turn=[21,[[7,8]]], shove=[21,[[7,9]]], knee=[24,[[8,10]]], sweep=[21,[[6,9]]], airKick=[31,[[6,21]]], guard=[28,[]]).items()}


def timed():
    """This set's entry of played_kage.json: how many frames of a fight each exposure is on show, at the slowest anything plays it. What every weapon shares is Tsubame's."""
    shared = json.loads(Path(__file__).parents[1].joinpath('played_kage.json').read_text())['KageTsubame']
    found = {k:shared[k] for k in ('BackStep','GetUp','HitRecoil','Kunai','CompassHeel','ReturningHeel','TurningSideKick')}
    found.update({k:[round(v*1.12,3) for v in shared[k]] for k in ('Walk','Run')})        # Tsubame's feet are that much quicker
    him = dict(moves=MOVES,speed=1.)
    for key,clip in CLIPS.items():
        names = [m for m in (key,*clip.get('moves',())) if m in MOVES]
        if names:
            found[key] = [round(v,3) for v in played.stays(him,key,len(clip['frames']),clip.get('strikes',[]),names,0)]
    return found


CHARACTER = dict(BASE, id='KageKannuki', clips=CLIPS, played=timed(), borrow=BORROWS, lender='KageCombat', canvas=1.15, out='kage-kannuki-render', dest='KageKannuki',
                 manifest='kage_kannuki_anims.json', dress=('characters.kage_kannuki_parts','Kannuki'),
                 leaps=(*BASE['leaps'],'kannuki.drop','kannuki.airCheck','kannuki.airKick'),
                 weapon=dict(model='kannuki', hilt=(2.3,-3.9), tip=(20,-3.9)), offhand=dict(model='kannuki', hilt=(2.3,-3.9), tip=(20,-3.9)))
