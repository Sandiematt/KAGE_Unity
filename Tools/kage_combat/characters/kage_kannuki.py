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

BOXER, CROSS, ELBOW, RISING = ('Unarmed/'+n for n in ('Punch Combo','Punching','Elbow Punching','Elbow Uppercut Combo'))
JUMP, STAB = SHIELD+'jump', 'Agile/Stabbing'
WALK, AGAIN = SHIELD+'walk', 'Pro Sword and Shield Pack/./sword and shield walk'     # one file, two names: its cycle is 33 frames, and a splice plays on over the seam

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
    'Idle': dict(source=SHIELD+'idle', frames=[1,4,8,13,101,95,90,84], loop=True, fps=12, cancel=0, blend=[3,7], stand=STAND, bend=dict(Spine=6), point=GUARD, **held(8)),
    'Walk': dict(source=SHIELD+'walk', frames=[1,4,7,10,13,16,19,22,25,28,31], period=33, loop=True, fps=12, cancel=0, bend=dict(Spine=4), point=GUARD, **held(11)),
    'Run': dict(source=SHIELD+'run', frames=[2,5,7,10,13,15,18,21], loop=True, cancel=0, bend=dict(Spine=8), point=arms([a for a,_ in RUNS],[b for _,b in RUNS]), **held(8)),
    'Crouch': dict(source=SHIELD+'crouch idle', frames=[1,10,19,28,37,46,55,64], loop=True, fps=12, cancel=0, point=arms((-84,52),(-10,72)), **held(8)),
    'Jump': dict(source=JUMP, frames=[3,5,8,12,18,22,25], cancel=1, point=arms([None,(-80,60),(-70,66),(-76,60),(-90,50),(-94,48),None],[None,(10,84),(16,92),(8,86),(-2,78),(-4,74),None]), **held(7)),
    # A wall: the left bar before his face, the right one under it.
    'Block': dict(source=SHIELD+'block idle', frames=[1,8,15,22], cancel=0, stand=dict(STAND,reach=.94), bend=dict(Spine=4),
                  point=arms([None,(-82,60),(-78,66),(-78,67)],[None,(-8,86),(-10,93),(-10,94)]), **held(4)),
    # The left bar is driven into the blow and gives.
    'Parry': dict(source=SHIELD+'block', frames=[16,15,13,11,8,6], cancel=3, stand=dict(STAND,reach=.94), bend=dict(Spine=4),
                  point=arms([(-78,67),(-86,60),(-94,52),(-90,56),(-82,64),(-78,67)],[(-10,94),(0,72),(6,52),(2,66),(-6,84),(-10,94)]), **held(6)),
    'HitRecoil': dict(source=SHIELD+'impact (3)', frames=[3,7,10,13,16,22], cancel=4, settle=True, stand=STAND,
                      point=arms([None,(-110,30),(-124,10),(-120,16),(-106,34),None],[None,(16,96),(26,112),(20,104),(6,86),None]), **held(6)),
    'BackStep': legwork('BackStep',8,moves=['backflip']),
    'Death': fallen('Death'), 'Launched': fallen('Launched'), 'GetUp': fallen('GetUp'),
    'Kunai': approved('Kunai',[-46]*5,dict(RightArm=(-96,.95),RightForeArm=(46,.95)),moves=['kunai'],stand=STAND,**{k:v for k,v in held(5).items() if k!='blade'}),
    # The cross guard (Back + Weapon). No blow of its own: what touches it is answered (kannuki.answer).
    'IronGuard': dict(moves=['kannuki.guard'], source=SHIELD+'power up', frames=[1,7,10,12,13.5,58,64,70], cancel=5, enter=True, settle=True, bend=dict(Spine=[6,4,4,5,6,6,6,6]),
                      point=arms([None,(-88,52),(-82,56),(-82,56),(-83,55),(-88,52),(-92,48),None],[None,(-26,100),(-45,118),(-45,118),(-44,117),(-26,98),(-12,82),None],1),
                      **planted([0,-1,-2,-2,-2,-1,0,0],.95), **held(8)),

    # ---------------------------------------------------------------- the string (Weapon x3)
    # The short end of the left bar, straight off the lead shoulder.
    'kannuki.jab': dict(source=SHIELD+'casting (2)', kind='palm', frames=[1,4,9,11,16,27,32], strikes=[2], cancel=4, limb=('LeftHand',.27), bend=dict(Spine=[6,4,9,10,10,8,6]),
                        point=arms([None,(-104,40),(-112,34),(-112,34),(-110,36),(-100,42),None],[None,(-24,92),(3,2),(2,1),(1,3),(-4,44),None],1),
                        **planted([0,-4,7,8,8,3,0]), **held(7)),
    # The right elbow over the top of it, the end of the folded bar first.
    'kannuki.elbow': dict(source=ELBOW, kind='slash', frames=[6,12,20,22,25,36,44], strikes=[2], cancel=4, bend=dict(Spine=[6,4,10,12,12,8,6]),
                          point=arms([None,(-140,30),(8,174),(4,178),(0,174),(-50,96),None],[None,(-20,70),(-108,24),(-112,20),(-110,22),(-50,56),None],1),
                          **planted([0,-4,10,12,12,5,0]), **held(7)),
    # The gate swings: the left fist goes to the far shoulder, the arm opens, and the bar goes right round its handle and home.
    'kannuki.swing': dict(moves=['twin.fang1','twin.fang2','twin.fang4','twin.dashThrough'], source=BOXER, kind='slash', frames=[24,27,30,33.5,35,35.8,37,47,53,60,66], strikes=[3], cancel=8, blow='off', bend=dict(Spine=[6,2,4,10,12,12,10,8,7,6,6]),
                          point=arms([None,(-104,40),(-112,30),(-124,20),(-126,18),(-126,18),(-122,22),(-114,32),(-104,40),(-98,44),None],
                                     [None,(12,104),(12,108),(6,16),(3,4),(1,0),(-8,-10),(-26,-14),(-30,14),(-14,56),None],1),
                          **planted([0,-5,-5,8,11,12,11,7,4,1,0],[.965,.95,.945,.94,.935,.935,.94,.95,.96,.965,.965]),
                          **{**held(11),**turned('off_',[0,0,.4,1,1,1,1,1,.8,.2,0],[-74,-104,-50,4,2,0,-4,2,-20,-60,-74],[180,180,140,30,2,-18,-60,-110,-160,-180,-180])}),

    # ---------------------------------------------------------------- Weapon and a direction
    # In behind both bars: two quick steps of the walk, the forearms a wall, and the wall goes into him.
    'kannuki.step': dict(source=[(0,WALK,10),(24,WALK,34),(24.01,AGAIN,1),(34,AGAIN,11)], kind='palm', frames=[0,4,8,13,20,27,29.5,31,32,33,33.6,34],
                         strikes=[5], cancel=9, limb=[('LeftHand',.27),('RightHand',.27)], bend=dict(Spine=[6,8,10,12,10,18,20,18,14,10,8,6]),
                         point=arms([None,(-76,64),(-62,78),(-60,82),(-84,84),(-28,46),(-26,44),(-30,46),(-50,52),(-76,52),(-90,48),None],
                                    [None,(-12,82),(-18,88),(-18,90),(-50,98),(-4,50),(-3,48),(-4,50),(-6,62),(-6,70),(-4,74),None],1), **held(12)),
    # Down on both bent legs, the right bar goes round outside at the height of the shins, and the left arm is flung back for it.
    'kannuki.low': dict(moves=['twin.lowSlice','twin.groundStab'], source=SHIELD+'slash (5)', kind='low', frames=[4,9,13,18,19.5,21,23,27,33,38,42], strikes=[3], cancel=8,
                        point=arms([(-110,20),(-150,-60),(-140,-80),(-46,-34),(-42,-30),(-42,-28),(-54,-36),(-76,-34),(-98,-10),(-100,20),None],
                                   [(-20,60),(-30,50),(-50,40),(-150,-130),(-154,-140),(-156,-144),(-150,-130),(-110,-60),(-60,20),(-30,60),None],1),
                        **planted([0,-4,-3,10,12,13,12,9,5,2,0],[.965,.72,.65,.88,.92,.945,.935,.9,.88,.92,.965]),
                        **{**held(11),**turned('',[0,0,.4,1,1,1,1,1,.8,.2,0],[-20,60,20,-26,-24,-22,-10,0,-10,-20,-46],[180,180,140,30,2,-18,-60,-110,-160,-180,-180])}),
    # Up from the knees behind the right fist, the bar whipped from behind his hip to over his head.
    'kannuki.lift': dict(moves=['twin.fang3','twin.crossSlash'], source=RISING, kind='slash', frames=[26,30,34,38.5,40.5,42,46,52,60,70], strikes=[3], cancel=7, canvas=1.3, bend=dict(Spine=[6,16,22,0,-6,-7,-4,0,4,6]),
                         point=arms([None,(-110,-30),(-104,-44),(-10,22),(18,52),(26,62),(20,66),(-20,70),(-70,56),None],
                                    [None,(-20,70),(-30,70),(-80,40),(-100,30),(-104,26),(-90,36),(-50,56),(-14,72),None],1),
                         **planted([0,-3,-2,7,9,9,7,4,1,0],[.965,.9,.87,.95,.985,.99,.985,.975,.97,.965]),
                         **{**held(10),**turned('',[0,.5,1,1,1,1,1,.7,.2,0],[-46,-60,-110,-196,-236,-252,-266,-320,-380,-406],180,[0,50,90,90,90,90,90,50,10,0])}),
    # Out of the cross guard: the right elbow rises through the opening.
    'kannuki.answer': dict(source=ELBOW, kind='slash', frames=[15,20,22,24,28,36,44], strikes=[1], cancel=4, enter=False, bend=dict(Spine=[6,6,6,7,8,7,6]),
                           point=arms([(-82,56),(22,190),(26,196),(26,196),(6,170),(-50,96),None],[(-45,118),(-110,24),(-114,20),(-114,20),(-104,28),(-50,56),None],1),
                           **planted([-2,11,14,15,12,5,0],[.95,.95,.955,.955,.95,.96,.965]), **held(7)),
    # Both bars over his head and down in front of him.
    'kannuki.drop': dict(moves=['twin.airSpin'], source=JUMP, kind='slash', frames=[8,10.5,14,15.5,17,19,22,26], strikes=[2], cancel=6, settle=False, ground='body', blow='both', canvas=1.3,
                         bend=dict(Spine=[2,-14,14,24,26,20,12,8]),
                         point={**arms([None,(96,128),(12,0),(-24,-34),(-30,-40),(-60,-10),(-90,30),None],[None,(88,120),(20,8),(-14,-26),(-20,-32),(-30,10),(-10,60),None],1),
                                **dict(RightUpLeg=([-40,-10,-24,-30,-34,-46,-60,-72],.9),RightLeg=([-110,-126,-134,-134,-132,-122,-110,-105],.9),
                                       LeftUpLeg=([-50,-24,-10,-12,-16,-34,-60,-72],.9),LeftLeg=([-120,-128,-118,-114,-112,-110,-108,-105],.9))},
                         **{**turned('',[0,1,1,1,1,1,.3,0],[-46,30,164,210,222,250,300,314],180,[0,90,90,90,90,90,30,0]),
                            **turned('off_',[0,1,1,1,1,1,.3,0],[-74,22,156,202,214,240,276,286],180,[0,90,90,90,90,90,30,0])}),
    # The opened gate: the kick a last-moment block earns, off the front foot of the jab and through him.
    'kannuki.kick': dict(source=SHIELD+'kick', kind='kick', frames=[7,13.5,17.5,18.5,20.5,22,23,24,25], strikes=[2], cancel=6, limb=('RightFoot',.84),
                         point=arms([(-100,40),(-96,46),(-112,24),(-114,22),(-110,26),(-100,40),None,None,None],[(-4,40),(-14,80),(-36,66),(-38,64),(-34,68),(-20,74),None,None,None]), **held(9)),

    # ---------------------------------------------------------------- Punch: the short ends
    'kannuki.check': dict(moves=['twin.jab'], source=CROSS, kind='palm', frames=[1,4,11,12.5,14,20,26], strikes=[2], cancel=4, limb=('RightHand',.27), bend=dict(Spine=[6,4,8,9,9,7,6]),
                          point=arms([None,(-110,50),(2,2),(1,0),(-2,2),(-60,40),None],[None,(-16,84),(-50,84),(-52,84),(-50,84),(-20,78),None],1), **planted([0,-3,8,9,8,4,0]), **held(7)),
    'kannuki.hook': dict(moves=['twin.hook'], source=BOXER, kind='palm', frames=[28,31,34.5,35.5,36.5,50,64], strikes=[2], cancel=4, limb=('LeftHand',.27), bend=dict(Spine=[6,2,8,9,9,7,6]),
                         point=arms([None,(-104,40),(-110,34),(-112,32),(-110,34),(-100,42),None],[None,(-30,30),(-6,34),(-2,30),(-2,28),(-8,60),None],1), **planted([0,-3,7,9,9,4,0]), **held(7)),
    'kannuki.duck': legwork('PalmStrike2',7,[(-110,40),(-140,40),(-14,-2),(-12,-2),(-12,-2),(-70,30),None],[None,(-20,80),(-40,84),(-40,84),(-40,84),(-20,78),None],moves=['twin.crouchJab'],
                            **planted([0,-2,7,8,8,3,0],[.965,.89,.86,.86,.86,.92,.965])),
    # The one long poke: the right bar turned out along a straight arm.
    'kannuki.drive': dict(moves=['twin.lunge'], source=STAB, kind='thrust', frames=[14,19,23,28,31,40,56,68], strikes=[3], cancel=5, bend=dict(Spine=[6,4,4,8,9,8,7,6]),
                          point=arms([None,(-130,40),(-120,16),(10,8),(11,8),(10,6),(-70,30),None],[None,(-4,70),(-20,76),(-60,60),(-62,58),(-60,60),(-20,74),None],1),
                          **planted([0,-4,-2,10,11,11,4,0],[.965,.955,.955,.965,.965,.965,.965,.965]),
                          **{**held(8),**turned('',[0,.1,.7,1,1,1,.6,0],[-46,-40,-10,6,6,4,-20,-46],[180,180,120,6,0,0,120,180])}),
    # Both short ends down into a foe on the floor.
    'kannuki.pound': dict(source='Pro Magic Pack/Standing 2H Magic Area Attack 01', kind='palm', frames=[2,20,31,41,43,46,60,76], strikes=[3], cancel=6, limb=[('LeftHand',.27),('RightHand',.27)],
                          bend=dict(Spine=[4,0,0,0,0,0,4,6]),
                          point=arms([None,(60,110),(84,120),(-42,-58),(-50,-64),(-50,-66),(-90,20),None],[None,(50,104),(76,112),(-34,-50),(-42,-56),(-42,-58),(-30,50),None],1),
                          **planted([0,-3,-2,12,13,13,6,0],[.965,.97,.985,.92,.935,.935,.93,.965]), **held(8)),
    'kannuki.airCheck': legwork('AirPunch',8,[(60,120),(80,130),(-8,-20),(-24,-32),(-26,-34),(-50,-10),(-90,30),None],[None,(4,84),(-30,70),(-40,66),(-40,66),(-30,70),(-10,74),None],moves=['twin.airJab','twin.dive']),

    # ---------------------------------------------------------------- Kick: his own legs, the guard kept up over them
    'kannuki.snap': legwork('HighKick',7,moves=['twin.kick1','twin.backKick']),
    'kannuki.turn': legwork('SpinKick',8,moves=['twin.kick2','kannuki.heel']),
    'kannuki.shove': legwork('FrontKick',7,moves=['twin.pushKick']),
    'kannuki.sweep': legwork('Sweep',8,(-100,10),(-34,36),moves=['twin.sweep']),
    'kannuki.airKick': legwork('DropKick',9,moves=['twin.airKick']),
}
# The three kicks he has with every weapon (KageArts.cs)
_no = [0]*13, [0]*13, [0]*11
CLIPS.update(techniques(*_no,hands=None,weapon_yaw=180,off_yaw=180,off_blade=[list(v) for v in _no]))

# How long each move of KannukiMoves.cs is, and its hit windows. Change them there and here together, then draw the clip again: a clip gets its drawings where
# the time goes. Once played_kage.json has an entry KageKannuki (the exporter's), that one is taken and this table is not read.
MOVES = {'kannuki.'+k:v for k,v in dict(
    jab=[22,[[7,9]]], elbow=[24,[[7,11]]], swing=[40,[[10,14]]], step=[40,[[16,20]]], low=[36,[[9,13]]], lift=[32,[[8,12]]], answer=[28,[[4,8]]], drop=[30,[[7,13]]], kick=[32,[[7,11]]],
    check=[18,[[5,8]]], hook=[22,[[8,12]]], duck=[17,[[5,9]]], drive=[26,[[9,13]]], pound=[22,[[8,13]]], airCheck=[16,[[5,9]]],
    snap=[19,[[6,10]]], heel=[26,[[8,12]]], turn=[21,[[8,12]]], shove=[20,[[6,10]]], sweep=[22,[[6,10]]], airKick=[31,[[6,21]]], guard=[32,[]]).items()}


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
