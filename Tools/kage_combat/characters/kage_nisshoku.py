"""Kage with Nisshoku, the eclipse crescents (SAN-324): a turning fighter. He stands tall and open, the moon held out before him and the sun drawn back by his rear ribs, and
whatever one hand does the other answers: the moon goes out as the sun comes home, and the other way round.

He must not read as Yamaneko, who is low and claws from above, as Tsubame, who trails her blades, nor as his bare fists. So nothing here goes out and back on one line. Every
blow of the hand runs along an arc over a chest that turns through it (chest_yaw), and the crescent wheels in the fist as it goes (wrist). The eclipse spins him once round, the
shoulder cut wheels the sun over his head on a long step, and the launcher opens the two of them away from each other like a pair of scales.

The crescents lie along his forearms by themselves (kage_nisshoku_parts.py), so a clip aims the arms and says how far each is turned. off_ is the left hand, the moon. The moves,
their frames and their cues: docs/weapon-moves/nisshoku.md.
"""
import json
from math import cos, tau
from pathlib import Path
import played
from characters.kage_heavy import BASE, BORROWS, SHIELD, approved, techniques
from moves_body import laid

ELBOW, COMBO, SCOOP, SPIN, OPEN = 'Unarmed/Elbow Uppercut Combo','Unarmed/Combo Punch','Pro Magic Pack/Standing 1H Magic Attack 03','Pro Melee Axe Pack/standing melee attack 360 high',SHIELD+'slash (3)'
LUNGE, AWAY, DUCK, WHIRL, STAB, PUSH = 'Agile/Thrust Slash','Agile/Standing Dodge Backward','Pro Magic Pack/Standing 1H Magic Attack 02',SHIELD+'slash (4)','Agile/Stabbing','Pro Magic Pack/Standing 2H Magic Attack 02'

FRONT, BACK, KNEES = 27, 27, .975       # mm from his hips to each foot, and how far his legs are bent: 1 is straight
STAND = dict(front=FRONT, back=BACK, reach=KNEES, flat=True)
# The arms at rest (upper arm, forearm): the sun by his rear ribs with the elbow drawn back, the moon out before his chest.
R, L = (-158,-8), (-34,30)
# The same after the sun has gone once round, down behind him and over his head. Angles run on through a turn: 150 after -150 would swing the arm back the long way.
ROUND = (-518,-368)
# How far each crescent is turned in the fist there: the arcs look at the foe.
SUN, MOON = 6, -18


def arms(right, left, weight=.95):
    """Both arms in the picture plane, a pair (upper arm, forearm) for each exposure or one for all of them. None in a list is the stance. weight may be a list too."""
    found = {}
    for side,pairs,rest in (('Right',right,R),('Left',left,L)):
        many = isinstance(pairs,list)
        pairs = [p or rest for p in (pairs if many else [pairs])]
        for bone,k in (('Arm',0),('ForeArm',1)):
            aim = [p[k] for p in pairs]
            found[side+bone] = (aim if many else aim[0],weight)
    return found


GUARD = arms(R,L)


def held(count, sun=None, moon=None, **more):
    """The crescents are on his hands, and how far each is turned at every exposure."""
    return dict(blade=[0]*count, off_blade=[0]*count, wrist=sun or SUN, off_wrist=moon or MOON, **more)


def planted(sway, reach=KNEES, front=FRONT, back=BACK, **more):
    """Both feet stand still where the stance has them, and his hips go over them by sway, mm. The take gives the trunk."""
    return dict(centre='still', stand=dict(front=front,back=back,reach=reach,sway=sway,flat=True), **more)


def lean(*degrees):
    return dict(Spine=list(degrees))


FALLS, OFF_FALLS = laid(0,2,fling=-20), laid(20,4,fling=30)


def fallen(key, weights=None):
    """One of his falls. weights: how far the arms are in the stance at each exposure; without them the take has them."""
    return approved(key,FALLS[key],{k:([v[0]]*len(weights),weights) for k,v in GUARD.items()} if weights else None,off_blade=OFF_FALLS[key])


def stride(u):
    """The arms of the run at the share u of its cycle: wide, one going round as the other comes."""
    a = cos(tau*u)
    return (-112-34*a,-40-44*a), (-70+34*a,-4+40*a)


RUNS = [stride(k/8) for k in range(8)]


def legwork(key, count, right=R, left=L, sun=None, moon=None, **more):
    """One of his approved kicks with both crescents kept up."""
    fields = held(count,sun,moon,**more)
    return approved(key,fields.pop('blade'),arms(right,left),**fields)


CLIPS = {
    # ---------------------------------------------------------------- between the blows
    'Idle': dict(source=SHIELD+'idle', frames=[1,4,8,13,101,95,90,84], loop=True, fps=12, cancel=0, blend=[3,7], stand=STAND, bend=dict(Spine=4), point=GUARD, **held(8)),
    'Walk': dict(source=SHIELD+'walk', frames=[1,4,7,10,13,16,19,22,25,28,31], period=33, loop=True, fps=12, cancel=0, bend=dict(Spine=2), point=GUARD, **held(11)),
    'Run': dict(source=SHIELD+'run', frames=[2,5,7,10,13,15,18,21], loop=True, cancel=0, bend=dict(Spine=8), point=arms([a for a,_ in RUNS],[b for _,b in RUNS]), **held(8)),
    'Crouch': dict(source=SHIELD+'crouch idle', frames=[1,10,19,28,37,46,55,64], loop=True, fps=12, cancel=0, point=arms((-150,-4),(-40,28)), **held(8)),
    'Jump': dict(source=SHIELD+'jump', frames=[3,5,8,12,18,22,25], cancel=1, point=arms([None,(-140,-40),(-120,-50),(-130,-40),(-146,-20),(-156,-10),None],[None,(-10,50),(14,60),(6,50),(-14,34),(-28,30),None]),
                 **held(7,[SUN,0,-10,-6,0,4,SUN],[MOON,-10,0,0,-8,-14,MOON])),
    # The arcs staggered before his face and chest, the horns of the one past the horns of the other.
    'Block': dict(source=SHIELD+'block idle', frames=[1,8,15,22], cancel=0, stand=dict(STAND,front=25,reach=.94), bend=dict(Spine=8),
                  point=arms([None,(-96,6),(-74,18),(-74,19)],[None,(-32,48),(-26,66),(-26,67)]), **held(4,[SUN,-4,-12,-12],[MOON,-34,-46,-46])),
    # The front one wheels over and throws the blow off along its arc.
    'Parry': dict(source=SHIELD+'block', frames=[16,15,13,11,8,6], cancel=3, stand=dict(STAND,front=25,reach=.94), bend=dict(Spine=8),
                  point=arms([(-74,19),(-92,4),(-112,-14),(-104,-4),(-84,12),(-74,19)],[(-26,67),(-2,58),(22,40),(12,48),(-14,60),(-26,67)]), **held(6,[-12,-6,4,2,-8,-12],[-46,-4,52,30,-24,-46])),
    'HitRecoil': dict(source=SHIELD+'impact (3)', frames=[3,7,10,13,16,22], cancel=4, settle=True, stand=STAND, bend=lean(2,-4,-8,-4,0,4),
                      point=arms([None,(-160,-70),(-168,-100),(-164,-80),(-160,-40),None],[None,(0,60),(24,86),(16,74),(-14,48),None]), **held(6)),
    'BackStep': legwork('BackStep',8,moves=['backflip']),
    'Death': fallen('Death'), 'Launched': fallen('Launched'), 'GetUp': fallen('GetUp',[0]*6+[.3,.6,.85,.95]),
    'Kunai': approved('Kunai',[0]*5,dict(RightArm=(R[0],.95),RightForeArm=(R[1],.95)),moves=['kunai'],stand=STAND,off_blade=[0]*5,wrist=SUN,off_wrist=MOON),

    # ---------------------------------------------------------------- the string (Weapon x3)
    # The moon round from behind his shoulder and over, wheeling as it comes. The sun goes home.
    'nisshoku.hook': dict(source=ELBOW, kind='slash', frames=[7,11,15,20,22,27,33], strikes=[3], cancel=4, blow='off', chest_yaw=[43,14,2,62,74,66,43], bend=lean(4,-4,-6,8,10,8,4),
                          point=arms([None,(-140,10),(-120,20),(-164,-30),(-168,-40),(-164,-20),None],[None,(-150,120),(-176,96),(4,10),(-16,-22),(-34,-10),None],1),
                          **planted([0,-6,-6,7,9,5,0],[KNEES,.95,.95,.97,.97,.97,KNEES]), **held(7,[SUN,20,30,-10,-20,-6,SUN],[MOON,40,70,14,-46,-50,MOON])),
    # The sun out of the bent back knee and up under his chin, turned over so that its horn hooks. The moon comes home.
    'nisshoku.upper': dict(source=SCOOP, kind='slash', frames=[6,12,18,26,28.5,32,42,52], strikes=[3], cancel=5, canvas=1.3, chest_yaw=[43,70,84,14,-8,-18,8,43], bend=lean(4,14,20,12,0,-6,0,4),
                           point=arms([None,(-160,-120),(-142,-96),(-26,8),(10,46),(38,84),(-40,40),None],[None,(-14,40),(-6,30),(-60,30),(-104,10),(-122,-4),(-70,16),None],1),
                           **planted([0,-4,-5,9,11,8,4,0],[KNEES,.88,.85,.95,.98,.985,.98,KNEES]), **held(8,[SUN,-10,-20,6,24,40,20,SUN],[MOON,-10,-4,-30,-40,-40,-30,MOON])),
    # Once round on his feet with both arms wide, and the two close into one black disc.
    'nisshoku.eclipse': dict(moves=['twin.fang1','twin.fang2','twin.fang3','twin.fang4'], source=SPIN, kind='slash', frames=[7,13,18,23,28,32,35,46,51,57,63,70,78], blend=[6], strikes=[5], cancel=7, blow='both', canvas=1.35,
                             bend=dict(lean(4,0,0,0,2,12,14,10,6,4,4,4,4),RightLeg=[0]*8+[10,30,24,0,0]),
                             point=arms([None,(-168,-184),(-188,-192),(-210,-220),(-300,-300),(-374,-356),(-394,-384),(-400,-390),(-440,-386),(-480,-378),(-510,-370),ROUND,ROUND],[None,(-10,14),(-6,0),(-30,-30),(-70,-60),(-20,14),(-2,22),(4,26),(-12,28),(-24,30),(-32,30),None,None],[1,.5,.3,.3,.5,1,1,1,1,1,1,1,1]),
                             **held(13,[SUN,0,0,0,20,8,-30,-36,-20,-6,SUN,SUN,SUN],[MOON,0,0,0,-30,-10,24,30,10,-10,MOON,MOON,MOON])),

    # ---------------------------------------------------------------- Weapon and a direction
    # A long step in and the sun over his shoulder like a wheel, down at the height of the foe's own. The back foot never leaves its place, and he steps back over it.
    'nisshoku.shoulder': dict(moves=['twin.dashThrough'], source=[(3,LUNGE,3),(32,LUNGE,32),(61,LUNGE,3)], kind='slash', frames=[3,9,14,19,24,28,32,40,46,53,61], strikes=[4], cancel=7, canvas=1.35, bend=lean(4,0,-6,-6,10,14,12,4,4,4,4),
                              point=arms([None,(-176,-150),(-184,-210),(-240,-260),(-344,-362),(-386,-400),(-400,-410),(-430,-390),(-480,-380),(-510,-370),ROUND],[None,(-10,20),(-4,10),(-20,6),(-100,-20),(-128,-40),(-126,-30),(-80,10),(-50,26),(-36,30),None],1),
                              **held(11,[SUN,-10,0,40,20,-26,-34,-20,0,SUN,SUN],[MOON,-10,0,-10,-30,-30,-30,-20,MOON,MOON,MOON])),
    # The moon opens outward across whoever is there, and he is gone behind it: one long flat skip.
    'nisshoku.retreat': dict(moves=['twin.crossSlash'], source=[(0,AWAY,2),(12,AWAY,3),(14,AWAY,5),(42,AWAY,33)], kind='slash', frames=[0,3,6,9,11,14,21,26,31,36,42], strikes=[3], cancel=8, blow='off', chest_yaw=[43,72,78,30,12,16,24,34,40,43,43], bend=dict(lean(4,10,12,4,0,2,4,4,4,4,4),LeftUpLeg=[0]*5+[-14,-8,0,0,0,0],LeftLeg=[0]*5+[18,8,0,0,0,0]),
                             point=arms([None,(-140,10),(-130,16),(-166,-30),(-172,-50),(-170,-50),(-166,-40),(-162,-24),None,None,None],[None,(-70,120),(-84,146),(-6,20),(10,-8),(6,-14),(0,10),(-10,40),(-22,42),(-30,34),None],1),
                             **held(11,[SUN,20,24,0,-10,-10,0,SUN,SUN,SUN,SUN],[MOON,60,84,16,-40,-50,-40,-30,-24,MOON,MOON])),
    # Down beside his own knee, and the moon goes round flat over the deck.
    'nisshoku.ankle': dict(moves=['twin.lowSlice'], source=DUCK, kind='low', frames=[4,8,12,17,20,24,40,56], strikes=[3], cancel=5, blow='off', canvas=1.2, chest_yaw=[43,8,-4,58,72,70,56,43], bend=lean(4,20,28,38,40,38,18,4),
                           point=arms([None,(-150,-10),(-150,-20),(-188,-200),(-202,-220),(-198,-210),(-168,-40),None],[None,(-140,-90),(-150,-120),(-76,-36),(-54,-18),(-48,-13),(-44,10),None],1),
                           **planted([0,-3,-4,1,2,2,1,0],[KNEES,.88,.83,.8,.8,.81,.9,KNEES]), **held(8,[SUN,0,0,20,30,24,0,SUN],[MOON,30,50,10,-30,-40,-20,MOON])),
    # Out of a coil with his back half turned: the sun opens up over his head as the moon sinks behind him, like scales.
    'nisshoku.launch': dict(source=OPEN, kind='slash', frames=[3,8,13,18,25,28,31,36,41,46], strikes=[4], cancel=7, canvas=1.35, bend=lean(4,14,20,16,-2,-6,-4,0,2,4),
                            point=arms([None,(-120,-60),(-100,-60),(-104,-60),(-40,-8),(2,42),(52,84),(40,70),(-110,10),None],[None,(-20,30),(-20,50),(-40,70),(-130,-120),(-150,-150),(-156,-160),(-120,-90),(-50,10),None],1),
                            **held(10,[SUN,0,-20,-30,-4,24,44,30,10,SUN],[MOON,-10,0,0,-20,-30,-30,-20,MOON,MOON])),

    # ---------------------------------------------------------------- in the air
    # He turns over the top of his jump and comes down behind both, one laid over the other.
    'nisshoku.dive': dict(moves=['twin.airSpin'], source=WHIRL, kind='slash', frames=[21,24,27,30,34,37,39,42,45], strikes=[4], cancel=7, settle=False, ground='body', blow='both', canvas=1.35, bend=lean(0,-4,-8,-6,18,30,34,30,20),
                          point={**arms([None,(-170,-190),(-240,-230),(-268,-248),(-374,-386),(-390,-402),(-394,-406),(-420,-400),(-470,-380)],[None,(0,30),(60,80),(86,118),(-6,-34),(-22,-50),(-26,-54),(-36,-30),(-34,10)],1),
                                 **dict(RightUpLeg=([-60,-60,-60,-40,-128,-140,-142,-130,-110],[0,0,0,0,.9,1,1,.8,.5]), RightLeg=([-100,-100,-100,-70,-150,-166,-170,-150,-120],[0,0,0,0,.9,1,1,.8,.5]),
                                        LeftUpLeg=([-60,-60,-60,-70,-52,-40,-38,-46,-56],[0,0,0,0,.9,1,1,.8,.5]), LeftLeg=([-100,-100,-100,-110,-128,-134,-134,-124,-112],[0,0,0,0,.9,1,1,.8,.5]))},
                          **held(9,[SUN,0,20,40,14,-10,-16,-8,SUN],[MOON,0,10,30,-6,-26,-30,-24,MOON])),
    # The moon flicked out and down, elbow first.
    'nisshoku.swat': legwork('AirPunch',8,[None,(-150,-10),(-164,-40),(-170,-50),(-170,-46),(-164,-30),None,None],[None,(20,130),(8,10),(-14,-24),(-20,-32),(-30,-6),None,None],None,[MOON,50,20,-30,-40,-30,MOON,MOON],moves=['twin.airJab','twin.dive'],limb=None,blow='off'),

    # ---------------------------------------------------------------- Punch: the small arcs, moon and sun in turn
    'nisshoku.tap': dict(moves=['twin.jab'], source=COMBO, kind='palm', frames=[2,6,10,13,15,19,24], strikes=[2], cancel=4, blow='off', chest_yaw=[43,66,30,22,24,36,43], bend=lean(4,6,4,2,2,4,4),
                         point=arms([None,(-150,0),(-164,-20),(-166,-24),(-164,-20),None,None],[None,(-50,122),(-4,12),(0,-4),(-6,0),(-26,26),None],1), **planted([0,-3,6,7,7,3,0]), **held(7,None,[MOON,50,14,-26,-34,-26,MOON])),
    'nisshoku.flare': dict(moves=['twin.hook'], source=COMBO, kind='palm', frames=[20,23,25,28,31,38,45], strikes=[3], cancel=4, chest_yaw=[43,74,82,-6,-22,0,43], bend=lean(4,0,-2,6,8,6,4),
                           point=arms([None,(-168,-150),(-184,-210),(-366,-342),(-380,-372),(-420,-380),ROUND],[None,(-10,30),(-4,24),(-84,24),(-104,10),(-60,24),None],1), **planted([0,-5,-5,7,9,5,0]), **held(7,[SUN,10,40,16,-34,-30,SUN],[MOON,-10,-6,-30,-36,-30,MOON])),
    'nisshoku.dip': dict(moves=['twin.crouchJab'], source=COMBO, kind='palm', frames=[44,47,49.5,51,53,58,64], strikes=[2], cancel=4, blow='off', chest_yaw=[43,14,56,66,64,52,43], bend=lean(4,18,20,20,20,14,4),
                         point=arms([None,(-150,-6),(-164,-20),(-166,-24),(-164,-20),None,None],[None,(-140,-40),(-40,2),(-30,12),(-34,10),(-38,26),None],1), **planted([0,-2,5,6,6,3,0],[KNEES,.86,.84,.84,.85,.9,KNEES]), **held(7,None,[MOON,-40,-6,26,30,0,MOON])),
    'nisshoku.press': dict(moves=['twin.lunge'], source=STAB, kind='thrust', frames=[10,14,18,23,26,30,48,58], strikes=[3], cancel=5, chest_yaw=[43,72,80,-10,-20,-14,10,43], bend=lean(4,2,0,18,22,20,10,4),
                           point=arms([None,(-168,-30),(-172,-20),(-4,2),(2,4),(-4,0),(-90,-10),None],[None,(-8,26),(-2,20),(-96,14),(-116,-4),(-112,0),(-60,24),None],1), **planted([0,-4,-5,11,13,12,5,0],[KNEES,.95,.95,.96,.965,.965,.97,KNEES]),
                           **held(8,[SUN,30,40,10,-14,-20,0,SUN],[MOON,-10,-6,-34,-40,-36,-24,MOON])),
    # Both down into a man on the floor, one laid over the other.
    'nisshoku.pin': dict(moves=['twin.groundStab'], source=PUSH, kind='slash', frames=[6,14,24,36,40,46,58,70], strikes=[3], cancel=6, blow='both', chest_yaw=[43,60,66,34,30,32,38,43], bend=lean(4,8,10,38,40,40,24,4),
                         point=arms([None,(-184,-210),(-240,-226),(-404,-398),(-402,-394),(-402,-394),(-470,-390),ROUND],[None,(20,80),(80,110),(-32,-44),(-32,-42),(-32,-42),(-40,0),None],1),
                         **planted([0,-2,-3,5,6,6,3,0],[KNEES,.96,.97,.9,.88,.88,.93,KNEES]), **held(8,[SUN,0,20,6,-6,-6,0,SUN],[MOON,0,10,-6,-14,-14,-16,MOON])),

    # ---------------------------------------------------------------- Kick: his own legs, the crescents kept up over them
    'nisshoku.snap': legwork('HighKick',7,moves=['nisshoku.heel','twin.kick1','twin.backKick']),
    'nisshoku.turn': legwork('SpinKick',8,moves=['twin.kick2']),
    'nisshoku.shove': legwork('FrontKick',7,moves=['twin.pushKick']),
    'nisshoku.sweep': legwork('Sweep',8,(-150,-20),(-30,30),moves=['twin.sweep']),
    'nisshoku.airKick': legwork('DropKick',9,moves=['twin.airKick']),
}
# The three kicks he has with every weapon (KageArts.cs)
_no = [0]*13, [0]*13, [0]*11
CLIPS.update(techniques(*_no,hands=None,off_blade=[list(v) for v in _no]))

# How long each move of NisshokuMoves.cs is, and its hit windows. Change them there and here together, then draw the clip again: a clip gets its drawings where the time
# goes. Once played_kage.json has an entry KageNisshoku (the exporter's), that one is taken and this table is not read.
MOVES = {'nisshoku.'+k:v for k,v in dict(
    hook=[23,[[8,10]]], upper=[29,[[9,12]]], eclipse=[40,[[13,17]]], shoulder=[42,[[14,17]]], retreat=[40,[[9,12]]], ankle=[29,[[9,12]]], launch=[36,[[10,14]]], dive=[37,[[10,25]]], swat=[18,[[6,9]]],
    tap=[18,[[6,8]]], flare=[23,[[8,11]]], dip=[18,[[6,8]]], press=[26,[[9,12]]], pin=[26,[[10,14]]],
    snap=[19,[[6,10]]], heel=[24,[[7,11]]], turn=[21,[[8,12]]], shove=[20,[[6,10]]], sweep=[22,[[6,10]]], airKick=[31,[[6,21]]]).items()}


def timed():
    """This set's entry of played_kage.json: how many frames of a fight each exposure is on show, at the slowest anything plays it. What every weapon shares is Tsubame's."""
    shared = json.loads(Path(__file__).parents[1].joinpath('played_kage.json').read_text())['KageTsubame']
    found = {k:shared[k] for k in ('Walk','Run','BackStep','GetUp','HitRecoil','Kunai','CompassHeel','ReturningHeel','TurningSideKick')}
    him = dict(moves=MOVES,speed=1.)
    for key,clip in CLIPS.items():
        names = [m for m in (key,*clip.get('moves',())) if m in MOVES]
        if names:
            found[key] = [round(v,3) for v in played.stays(him,key,len(clip['frames']),clip.get('strikes',[]),names,0)]
    return found


CHARACTER = dict(BASE, id='KageNisshoku', clips=CLIPS, played=timed(), borrow=BORROWS, lender='KageCombat', canvas=1.15, out='kage-nisshoku-render', dest='KageNisshoku',
                 manifest='kage_nisshoku_anims.json', dress=('characters.kage_nisshoku_parts','Nisshoku'),
                 leaps=(*BASE['leaps'],'nisshoku.dive','nisshoku.swat','nisshoku.airKick'),
                 weapon=dict(model='sun', hilt=(3.9,0), tip=(14.2,0)), offhand=dict(model='moon', hilt=(3.9,0), tip=(14.2,0)))
