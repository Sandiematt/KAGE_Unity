"""Kage with Yamaneko, the wildcat claws (SAN-321, made again after docs/act3-weapon-overhaul.md): a cat, low and forward, its back knee near the deck, one glove at his cheek and the
other by his belt. He prowls in a crouch and runs flat out.

The takes carry him: nothing plants his feet or holds his hips still in a blow, each blow is another take or another stretch of one, and the arms are turned (bend) only where the take
leaves the claws pointing at the deck. Two exposures of windup, two of strike, and the first of these is the furthest one, because the game holds it while the blow stops on the foe.

The gauntlets lie along his forearms in every drawing by themselves (kage_yamaneko_parts.py), so a clip moves the arms and nothing else. The moves, their frames and their takes:
docs/weapon-moves/yamaneko.md.
"""
import json
from math import cos, tau
from pathlib import Path
import played
from characters.kage_heavy import AXE, BASE, BORROWS, SHIELD, approved, techniques
from moves_body import laid

BEAST, WIDE, BOW, HAMMER = 'Bosses/Mutant Swiping',SHIELD+'attack (3)','Pro Magic Pack/Standing 2H Magic Attack 02','Pro Magic Pack/Standing 2H Magic Area Attack 01'
OVER, LEAP, BACKFLIP, RISING = 'Bosses/Flip Kick(1)','Unarmed/Flying Knee Punch Combo','Bosses/Flip Kick','Unarmed/Back Flip To Uppercut'
ROUND, DRAG, UPPER = AXE+'melee attack 360 low','Pro Magic Pack/Standing 2H Magic Attack 05','Unarmed/Uppercut'
THRUST = 'Agile/Thrust Slash'
PROWL, HAUNCH = 'Pro Magic Pack/Crouch Walk Forward','Pro Magic Pack/Crouch Idle'

FRONT, BACK, KNEES = 32, 25, .92       # mm from his hips to each foot, and how far his legs are bent: 1 is straight
STAND = dict(front=FRONT, back=BACK, reach=KNEES, flat=True)
# The arms at rest (upper arm, forearm): the right glove low before his belt, the left one at his cheek.
R, L = (-118,-14), (-24,46)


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


def held(count, **more):
    """The claws are on his hands. Which way they point is the forearm's doing."""
    return dict(blade=[0]*count, off_blade=[0]*count, **more)


def lean(*degrees):
    return dict(Spine=list(degrees))


FALLS, OFF_FALLS = laid(-20,2,fling=-20), laid(42,4,fling=30)


def fallen(key, weights=None):
    """One of his falls. weights: how far the arms are in the stance at each exposure; without them the take has them."""
    return approved(key,FALLS[key],{k:([v[0]]*len(weights),weights) for k,v in GUARD.items()} if weights else None,off_blade=OFF_FALLS[key])


def stride(u):
    """The arms of the run at the share u of its cycle: low, reaching for the deck and drawn back under him."""
    a = cos(tau*u)
    return (-88-46*a,-46-50*a), (-88+46*a,-46+50*a)


RUNS = [stride(k/8) for k in range(8)]


def legwork(key, count, right=R, left=L, **more):
    """One of his approved kicks with both gloves up."""
    fields = held(count,**more)
    return approved(key,fields.pop('blade'),arms(right,left),**fields)


CLIPS = {
    # ---------------------------------------------------------------- between the blows
    'Idle': dict(source=SHIELD+'idle', frames=[1,4,8,13,101,95,90,84], loop=True, fps=12, cancel=0, blend=[3,7], stand=STAND, bend=dict(Spine=38), point=GUARD, **held(8)),
    # The prowl: knees bent, his head on one level.
    'Walk': dict(source=PROWL, frames=[1,4,7,10,13,16,19,22,25,28,31], period=34, loop=True, fps=12, cancel=0, bend=dict(Spine=4), point=GUARD, **held(11)),
    'Run': dict(source='Pro Magic Pack/Standing Sprint Forward', frames=[1,3,5,7,9,11,13,15], period=16, loop=True, cancel=0, bend=dict(Spine=24), **held(8)),
    'Crouch': dict(source=HAUNCH, frames=[1,7,13,19,25,30,35,40], loop=True, fps=12, cancel=0, bend=dict(Spine=22), point=arms((-104,-30),(-40,22)), **held(8)),
    'Jump': dict(source=SHIELD+'jump', frames=[3,5,8,12,18,22,25], cancel=1, point=arms([None,(-60,20),(-30,40),(-40,30),(-70,10),(-100,-10),None],[None,(10,60),(24,64),(10,50),(-10,30),(-20,36),None]),
                 bend=lean(28,20,12,14,20,28,32), **held(7)),
    # He takes it on the bracers: both forearms upright before his face, one behind the other.
    'Block': dict(source=SHIELD+'block idle', frames=[1,8,15,22], cancel=0, stand=dict(STAND,front=28,reach=.93), bend=dict(Spine=22),
                  point=arms([None,(-100,20),(-92,26),(-92,27)],[None,(-22,78),(-12,100),(-12,101)]), **held(4)),
    # The bracers are thrown open and the blow slides off the claws.
    'Parry': dict(source=SHIELD+'block', frames=[16,15,13,11,8,6], cancel=3, stand=dict(STAND,front=28,reach=.93), bend=dict(Spine=22),
                  point=arms([(-92,27),(-98,8),(-106,-18),(-102,0),(-94,20),(-92,27)],[(-12,101),(4,72),(30,52),(18,70),(-8,92),(-12,101)]), **held(6)),
    'HitRecoil': dict(source=SHIELD+'impact (3)', frames=[3,7,10,13,16,22], cancel=4, settle=True, stand=STAND, bend=lean(24,10,2,6,18,30),
                      point=arms([None,(-130,-50),(-146,-70),(-140,-60),(-128,-30),None],[None,(10,70),(26,90),(18,80),(-10,56),None]), **held(6)),
    'BackStep': legwork('BackStep',8,moves=['backflip'],bend=dict(Spine=[30,26,22,18,18,22,28,32])),
    'Death': fallen('Death'), 'Launched': fallen('Launched'), 'GetUp': fallen('GetUp',[0]*6+[.3,.6,.85,.95]),
    'Kunai': approved('Kunai',[0]*5,dict(RightArm=(R[0],.95),RightForeArm=(R[1],.95)),moves=['kunai'],stand=STAND,bend=dict(Spine=26),off_blade=[0]*5),

    # ---------------------------------------------------------------- the string (Weapon x3): left foot, right foot, off both
    # The left glove from over his head, and the left foot comes down with it.
    'yamaneko.rake': dict(source=BEAST, kind='slash', frames=[31,36,40,42,45,48], strikes=[2], cancel=4, blow='off', ground=[2.5,2.5,'foot','foot','foot','foot'], bend=dict(Spine=[4,-12,20,32,34,26], RightArm=[0,0,0,-30,-40,-20], LeftArm=[0,0,-8,-30,0,0]), point=dict(LeftArm=([150,150,20,-40,-40,-40],[0,.35,.2,0,0,0])), **held(6)),
    # Both arms wound up behind him, and the right one through his ribs with the right foot thrown far ahead.
    'yamaneko.cross': dict(source=WIDE, kind='slash', frames=[12,17,24,26,28,29], strikes=[2], steps=True, cancel=4, ground=[2.5,2.5,'foot','foot','foot','foot'], bend=dict(Spine=[0,-14,12,18,20,20], RightArm=[0,0,-55,-48,-30,-10]), **held(6)),
    # Bent back like a bow with both gloves behind his head, and all of it forward at once.
    'yamaneko.rip': dict(moves=['twin.fang1','twin.fang2','twin.fang3','twin.fang4'], source=BOW, kind='slash', frames=[18,27,40,43,53,66], strikes=[2], cancel=4, blow='both', canvas=1.3, ground=['foot','foot',2,'foot','foot','foot'],
                         bend=dict(Spine=[-4,-18,26,36,28,22], RightArm=[0,-20,-35,26,20,0], LeftArm=[0,30,30,-39,-20,0]), **held(6)),

    # ---------------------------------------------------------------- Weapon and a direction
    # Off all fours, stretched out level over the deck, and down on him with both.
    'yamaneko.pounce': dict(moves=['twin.dashThrough'], source=[(0,OVER,10),(6,OVER,16),(9,OVER,19),(13,OVER,20),(17,LEAP,45),(21,LEAP,50),(27,LEAP,56),(35,LEAP,76)], kind='slash', frames=[1,7,10,13,15,18,24,35], strikes=[2], cancel=5, blow='both', canvas=1.3,
                            ground=['foot',4,12,9,6,'foot','foot','foot'], bend=dict(Hips=[0,34,62,50,34,12,0,0], Spine=[24,4,-14,0,10,14,8,14], RightArm=[0,-10,-56,-40,-30,-10,-16,0], LeftArm=[0,-20,-66,-50,-30,-10,-16,0]), **held(8)),
    # Pressed again: both gloves over his head, and the whole back throws them into the deck.
    'yamaneko.savage': dict(moves=['twin.crossSlash'], source=HAMMER, kind='slash', frames=[24,31,38,41,48,58,67], strikes=[2], cancel=4, blow='both', canvas=1.3, ground=['foot',3,'foot','foot','foot','foot','foot'], bend=dict(Spine=[0,-26,10,12,8,14,24], RightArm=[0,-10,-22,0,0,0,0], LeftArm=[0,-10,-16,0,0,0,0]), **held(7)),
    # Once right round with his back to the foe, and the right glove comes out of it low.
    'yamaneko.whirl': dict(source=ROUND, kind='slash', frames=[10,16,22,28,31,38,46], strikes=[3], steps=True, cancel=5, canvas=1.3, ground=[2.5,'foot','foot','foot','foot','foot','foot'], bend=dict(Spine=[6,0,0,12,20,18,24], RightArm=[0,0,0,-40,-30,0,0]), **held(7)),
    # Down on one knee with both hooked into his legs, and up again with him in them.
    'yamaneko.gut': dict(moves=['twin.lowSlice'], source=DRAG, kind='low', frames=[10,16,23,27,35,42], strikes=[2], cancel=4, blow='both', ground=['foot',2,'foot','foot','foot','foot'], bend=dict(Spine=[10,14,28,34,20,20], RightArm=[0,-20,-54,-50,10,0], LeftArm=[0,-20,-44,-40,10,0]), **held(6)),
    # The left glove from the deck and straight up, and he goes up with it.
    'yamaneko.rise': dict(source=UPPER, kind='slash', frames=[7,10,15,17,22,31], strikes=[2], cancel=4, blow='off', canvas=1.3, ground=['foot','foot',3,10,6,'foot'], bend=dict(Spine=[34,54,10,-12,-10,14], LeftArm=[0,0,-14,0,0,0]), off_roll=[60,180,180,180,150,40], **held(6)),
    # Special: right, left, right, each from under the last and a stride further, and the third takes the foe off the deck.
    'yamaneko.frenzy': dict(source=RISING, kind='slash', frames=[83,87,90,93,102,107,110,116,120,122,125,128], strikes=[2,5,8], steps=True, cancel=10, blow='both', canvas=1.3, ground=[2.5,2.5]+['foot']*10, bend=dict(Spine=[24,30,14,6,34,18,4,38,4,-8,2,14], RightArm=[0,55,30,20,0,0,0,40,0,10,0,0], LeftArm=[0,0,0,0,45,50,30,0,0,0,0,0]),
                            roll=[0,180,180,180,120,60,60,180,180,180,90,0], off_roll=[0,0,0,60,180,180,180,90,0,0,0,0], **held(12)),

    # ---------------------------------------------------------------- in the air
    'yamaneko.chase': dict(moves=['twin.dive'], source=BACKFLIP, kind='slash', frames=[10,14,19,21,23], strikes=[2], cancel=4, settle=False, ground='body', canvas=1.3, blow='off', off_roll=[90,180,180,180,180], bend=dict(Hips=[10,20,26,16,6], Spine=[16,24,10,0,0], LeftArm=[0,40,30,10,0]), **held(5)),
    'yamaneko.maul': dict(source=LEAP, kind='slash', frames=[27,31,35,38,43], strikes=[2], cancel=4, settle=False, ground='body', canvas=1.3, bend=dict(Hips=[0,0,14,20,16], Spine=[-6,-16,8,16,16], RightArm=[0,-60,-62,-30,0]), **held(5)),
    'yamaneko.hurl': dict(source=OVER, kind='kick', frames=[28,33,39,42,48], strikes=[2], cancel=4, settle=False, ground='body', canvas=1.3, limb=('RightFoot',.84), head='free', **held(5)),
    'yamaneko.dive': dict(moves=['twin.airSpin'], source=BACKFLIP, kind='slash', frames=[30,35,40,40,42], strikes=[2], cancel=4, settle=False, ground='body', blow='both', canvas=1.3, head='free', bend=dict(RightArm=[0,0,-8,-8,0], LeftArm=[0,0,-26,-26,0]), **held(5)),
    'yamaneko.swat': legwork('AirPunch',8,[None,(80,130),(4,-8),(-20,-34),(-24,-38),(-50,-20),(-90,0),None],[None,(4,60),(-20,60),(-30,56),(-30,56),(-26,50),(-24,44),None],moves=['twin.airJab'],limb=None),

    # ---------------------------------------------------------------- Punch: stabs on the run, one foot after the other
    'yamaneko.jab': dict(moves=['twin.jab'], source=THRUST, kind='palm', frames=[4,8,13,15,16,17], strikes=[2], steps=True, cancel=4, blow='off', bend=dict(Spine=[22,26,18,22,22,20], LeftArm=[70,110,-8,-4,0,0], LeftForeArm=[10,40,0,0,0,0]), off_roll=[180,180,180,180,90,0], **held(6)),
    'yamaneko.hook': dict(moves=['twin.hook'], source=THRUST, kind='palm', frames=[17,21,26,29,32,36], strikes=[2], steps=True, cancel=4, ground=[2.5,2,'foot','foot','foot','foot'], bend=dict(Spine=[20,8,24,28,22,20], RightArm=[0,0,-34,-30,0,0]), **held(6)),
    'yamaneko.duck': dict(moves=['twin.crouchJab'], source=LEAP, kind='palm', frames=[62,70,79,81,81], strikes=[2], cancel=4, ground=[2.5,'foot','foot','foot','foot'], bend=dict(Spine=[0,0,14,20,20], RightArm=[0,0,-20,-24,-10]), **held(5)),
    'yamaneko.stab': dict(moves=['twin.lunge'], source='Unarmed/Cross Punch', kind='thrust', frames=[18,25,32,35,40,50], strikes=[2], cancel=4, ground=['foot',3,'foot','foot','foot','foot'], bend=dict(Spine=[10,-8,30,34,28,22], RightArm=[0,0,-12,-8,0,0], RightUpLeg=[0,0,14,14,8,0], LeftUpLeg=[0,-10,-14,-14,-8,0]), **held(6)),
    # Off his feet and down on the man on the floor with both.
    'yamaneko.pin': dict(moves=['twin.groundStab'], source=LEAP, kind='slash', frames=[34,41,50,54,62,75], strikes=[2], steps=True, cancel=4, blow='both', ground=['foot',9,'foot','foot','foot','foot'], bend=dict(Spine=[0,-4,10,6,4,10], RightArm=[0,0,-30,-34,-30,0], LeftArm=[0,0,-10,-34,-30,0]), **held(6)),

    # ---------------------------------------------------------------- Kick
    'yamaneko.snap': dict(moves=['twin.kick1'], source='Capoeira/martelo 2', kind='kick', frames=[5,9,13,15,19,23,26], strikes=[2], steps=True, cancel=4, limb=('LeftFoot',.84), bend=dict(LeftUpLeg=[0,0,6,10,0,0,0]), **held(7)),
    'yamaneko.turn': dict(moves=['twin.kick2'], source='Capoeira/meia lua de compasso', kind='kick', frames=[23,29,37,39,42,45,50], strikes=[2], cancel=4, limb=('RightFoot',.84), head='free', **held(7)),
    'yamaneko.flip': dict(moves=['twin.backKick'], source=BACKFLIP, kind='kick', frames=[14,21,30,33,37,41,46,52], strikes=[2], cancel=6, limb=('RightFoot',.84), head='free', canvas=1.3, ground=['foot','foot',12,16,12,6,'foot','foot'], **held(8)),
    'yamaneko.sweep': dict(moves=['twin.sweep'], source='Capoeira/rasteira 2', kind='kick', frames=[7,12,20,25,29,33], strikes=[2], steps=True, cancel=4, limb=('RightFoot',.84), ground=[2.5,2.5,'foot','foot','foot','foot'], **held(6)),
    'yamaneko.shove': legwork('FrontKick',7,ground=[2.5]+['foot']*6,moves=['twin.pushKick']),
    'yamaneko.airKick': legwork('DropKick',9,moves=['twin.airKick']),
}
# The three kicks he has with every weapon (KageArts.cs)
_no = [0]*13, [0]*13, [0]*11
CLIPS.update(techniques(*_no,hands=None,off_blade=[list(v) for v in _no]))

# How long each move of YamanekoMoves.cs is, and its hit windows. Change them there and here together, then draw the clip again: a clip gets its drawings where the time
# goes. Once played_kage.json has an entry KageYamaneko (the exporter's), that one is taken and this table is not read.
MOVES = {'yamaneko.'+k:v for k,v in dict(
    rake=[20,[[6,7]]], cross=[22,[[6,7]]], rip=[30,[[9,11]]], pounce=[30,[[9,11]]], savage=[30,[[9,11]]], whirl=[28,[[9,11]]], gut=[24,[[8,9]]], rise=[30,[[8,10]]],
    frenzy=[44,[[7,8],[15,16],[23,24]]], chase=[22,[[5,7]]], maul=[22,[[5,7]]], hurl=[28,[[8,10]]], dive=[36,[[8,20]]], swat=[16,[[5,7]]],
    jab=[15,[[5,6]]], hook=[18,[[6,7]]], duck=[16,[[6,7]]], stab=[22,[[7,8]]], pin=[24,[[8,10]]],
    snap=[20,[[6,7]]], turn=[23,[[7,8]]], flip=[30,[[8,10]]], sweep=[22,[[7,8]]], shove=[20,[[6,8]]], airKick=[26,[[6,15]]]).items()}


def timed():
    """This set's entry of played_kage.json: how many frames of a fight each exposure is on show, at the slowest anything plays it. What every weapon shares is Tsubame's."""
    shared = json.loads(Path(__file__).parents[1].joinpath('played_kage.json').read_text())['KageTsubame']
    found = {k:shared[k] for k in ('Walk','Run','BackStep','GetUp','HitRecoil','Kunai','CompassHeel','ReturningHeel','TurningSideKick')}
    found['Walk'] = [round(v*1.15,3) for v in shared['Walk']]       # the stride of the prowl is that much longer than Tsubame's, at his pace
    him = dict(moves=MOVES,speed=1.)
    for key,clip in CLIPS.items():
        names = [m for m in (key,*clip.get('moves',())) if m in MOVES]
        if names:
            found[key] = [round(v,3) for v in played.stays(him,key,len(clip['frames']),clip.get('strikes',[]),names,0)]
    return found


CHARACTER = dict(BASE, id='KageYamaneko', clips=CLIPS, played=timed(), borrow=BORROWS, lender='KageCombat', canvas=1.15, out='kage-yamaneko-render', dest='KageYamaneko',
                 manifest='kage_yamaneko_anims.json', dress=('characters.kage_yamaneko_parts','Yamaneko'),
                 leaps=(*BASE['leaps'],'yamaneko.chase','yamaneko.maul','yamaneko.hurl','yamaneko.dive','yamaneko.swat','yamaneko.airKick'),
                 weapon=dict(model='yamaneko', hilt=(3.9,0), tip=(13.6,-1.6)), offhand=dict(model='yamaneko', hilt=(3.9,0), tip=(13.6,-1.6)))
