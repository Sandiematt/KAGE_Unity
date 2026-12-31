"""Kage with Yamaneko, the wildcat claws (SAN-321): a cat, low and forward. He sits back on his haunches with his trunk stretched out over the front knee, one glove at the
height of his cheek and the other low by it, and he prowls: his walk is a crouched one. Whatever strikes is thrown out of that crouch and comes back into it.

He must not read as Tsubame, whose blades trail and spread, nor as his bare fists with other pictures. So both gloves are always ahead of him, no blow is a straight punch
but the four small ones on Punch, and every blow opens or closes the whole back: rakes come over the shoulder, up from the deck or round from behind the hip. It is the shortest
reach he has, so his hips go in with it (sway), over feet that stay where they are; only the pounce and the kicks leave the spot.

The gauntlets lie along his forearms in every drawing by themselves (kage_yamaneko_parts.py), so a clip aims the arms and nothing else. The moves, their frames and their cues:
docs/weapon-moves/yamaneko.md.
"""
import json
from math import cos, tau
from pathlib import Path
import played
from characters.kage_heavy import BASE, BORROWS, SHIELD, approved, techniques
from moves_body import laid

BEAST, HOOK, UPPER, COMBO, QUAD, CROSS = 'Bosses/Mutant Swiping','Unarmed/Hook Punch','Unarmed/Uppercut','Unarmed/Punch Combo','Unarmed/Quad Punch','Unarmed/Punching'
STRAIGHT, LEAP, DUCK, PROWL, HAUNCH = 'Unarmed/Cross Punch','Agile/Flying Knee Punch Combo','Agile/Dodging','Pro Magic Pack/Crouch Walk Forward','Pro Magic Pack/Crouch Idle'

FRONT, BACK, KNEES = 30, 24, .95       # mm from his hips to each foot, and how far his legs are bent: 1 is straight
STAND = dict(front=FRONT, back=BACK, reach=KNEES, flat=True)
# The arms at rest (upper arm, forearm): the right glove low before his belt, the left one at his cheek.
R, L = (-122,-20), (-26,42)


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


def planted(sway, reach=KNEES, front=FRONT, back=BACK, **more):
    """Both feet stand still where the stance has them, and his hips go over them by sway, mm. The take gives the trunk."""
    return dict(centre='still', stand=dict(front=front,back=back,reach=reach,sway=sway,flat=True), **more)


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
    'Idle': dict(source=SHIELD+'idle', frames=[1,4,8,13,101,95,90,84], loop=True, fps=12, cancel=0, blend=[3,7], stand=STAND, bend=dict(Spine=32), point=GUARD, **held(8)),
    # The prowl: knees bent, his head on one level.
    'Walk': dict(source=PROWL, frames=[1,4,7,10,13,16,19,22,25,28,31], period=34, loop=True, fps=12, cancel=0, bend=dict(Spine=4), point=GUARD, **held(11)),
    'Run': dict(source=SHIELD+'run', frames=[2,5,7,10,13,15,18,21], loop=True, cancel=0, bend=dict(Spine=34), point=arms([a for a,_ in RUNS],[b for _,b in RUNS]), **held(8)),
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

    # ---------------------------------------------------------------- the string (Weapon x3)
    # The left glove over the top of his guard and down his face.
    'yamaneko.rake': dict(source=[(0,BEAST,57),(5,BEAST,50),(9,BEAST,39),(12,BEAST,41),(15,BEAST,43),(24,BEAST,53),(33,BEAST,57)], kind='slash', frames=[0,5,9,12,15,24,33], strikes=[2], cancel=4, blow='off', bend=lean(24,6,24,28,28,24,24),
                          point=arms([None,(-128,-26),(-136,-30),(-138,-32),(-138,-32),(-128,-26),None],[None,(62,112),(22,22),(-18,-10),(-30,-26),(-34,14),None],1),
                          **planted([0,-5,6,8,7,4,0],[KNEES,.93,.94,.95,.955,.95,KNEES]), **held(7)),
    # The right one round from behind his hip, across the ribs, the whole back behind it.
    'yamaneko.cross': dict(source=HOOK, kind='slash', frames=[14,21,29,32,35,46,56], strikes=[2], cancel=4, bend=lean(28,30,24,24,24,26,28),
                           point=arms([None,(-158,-128),(-40,-10),(-30,10),(-34,8),(-80,-10),None],[None,(-10,60),(-100,0),(-124,-28),(-124,-26),(-80,20),None],1),
                           **planted([0,-5,9,11,11,6,0],[KNEES,.92,.94,.945,.945,.945,KNEES]), **held(7)),
    # Both arms flung wide, and they close on him like jaws, one from above and one from below, and rip through each other.
    'yamaneko.rip': dict(moves=['twin.fang1','twin.fang2','twin.fang3','twin.fang4'], source=STRAIGHT, kind='slash', frames=[10,17,24,30,33,35,38,46,55], strikes=[3], cancel=6, blow='both', canvas=1.3,
                         bend=lean(30,10,-2,12,16,18,18,24,28), roll=[0,90,180,180,180,180,120,40,0],
                         point=arms([None,(-140,-70),(-152,-110),(-44,-6),(4,24),(20,44),(10,30),(-70,0),None],[None,(50,100),(82,130),(26,-2),(-8,-30),(-30,-54),(-40,-40),(-32,20),None],1),
                         **planted([0,-1,-1,8,11,12,11,6,0],[KNEES,.98,.99,.96,.97,.975,.97,.95,KNEES]), **held(9)),

    # ---------------------------------------------------------------- Weapon and a direction
    # The pounce: down on his haunches, off both feet and stretched out flat along the deck, and the claws come down on him before the feet do.
    'yamaneko.pounce': dict(moves=['twin.dashThrough'], source=[(0,HAUNCH,1),(4,LEAP,14),(7,LEAP,19),(10,LEAP,34),(13,LEAP,40),(15,LEAP,46),(18,LEAP,49),(24,HAUNCH,10),(30,HAUNCH,20)], kind='slash',
                            frames=[0,4,7,10,13,15,18,21,25,30], blend=[1,2,3,4,5,6,7,8], strikes=[4], cancel=7, blow='both', canvas=1.3, ground=['foot','foot',4,11,6,'foot','foot','foot','foot','foot'],
                            bend=lean(24,46,50,40,38,22,14,18,22,26),
                            point={**arms([None,(-150,-90),(-100,-40),(20,20),(6,-12),(-22,-36),(-40,-36),(-80,-30),(-110,-24),None],[None,(-130,-80),(-40,10),(34,36),(22,-2),(-14,-30),(-26,-20),(-30,14),(-28,34),None],1),
                                   **dict(RightUpLeg=([-105,-111.5,-136,-158,-150,-107.3,-111.2,-108.2,-99.3,-90.9],[1,1,1,1,1,1,1,1,1,1]), RightLeg=([-165,-193.3,-152,-176,-174,-159.6,-176.5,-173.3,-166.6,-176.5],[1,1,1,1,1,1,1,1,1,1]),
                                          LeftUpLeg=([-25,-13.5,-122,-146,-86,-19.5,-13.6,-20.2,-30.4,-23.7],[1,1,1,1,1,1,1,1,1,1]), LeftLeg=([-68.5,-84.3,-146,-168,-134,-104,-116.6,-110.1,-92.5,-87.1],[1,1,1,1,1,1,1,1,1,1]),
                                          RightFoot=([-38]*10,[1,1,0,0,0]+[1]*5), LeftFoot=([-38]*10,[1,1,0,0,0]+[1]*5))},
                            **held(10)),
    # The slip: a short hop back out of it, low behind both bracers, and from where he comes down the right glove over his head at whoever came after him.
    'yamaneko.slip': dict(moves=['twin.crossSlash'], source=[(0,DUCK,10),(5,DUCK,17),(9,DUCK,22),(12,HOOK,24),(16,HOOK,31),(18,HOOK,34),(28,HOOK,46),(36,HOOK,56)], kind='slash',
                          frames=[0,3,6,10,14,16.5,18,20,28,36], strikes=[5], cancel=7, bend=lean(28,18,12,14,10,26,30,30,28,28), ground=['foot',5,5,'foot','foot','foot','foot','foot','foot','foot'],
                          point=arms([None,(-60,50),(-50,70),(-60,80),(96,140),(20,4),(-4,-22),(-16,-34),(-80,-20),None],[None,(-30,76),(-20,92),(-20,92),(-20,84),(-100,0),(-124,-28),(-122,-24),(-70,24),None],1),
                          **planted([0,0,0,-1,-1,9,12,12,6,0],[KNEES,.93,.88,.84,.88,.925,.915,.91,.92,KNEES],[FRONT,26,24,FRONT,FRONT,FRONT,FRONT,FRONT,FRONT,FRONT],[BACK,20,20,BACK,BACK,BACK,BACK,BACK,BACK,BACK]), **held(10)),
    # Down on one knee and level through the belly.
    'yamaneko.gut': dict(moves=['twin.lowSlice'], source=SHIELD+'slash (5)', kind='low', frames=[4,9,14,18.5,21,24,33,41], strikes=[3], cancel=5, bend=lean(26,22,20,12,12,14,22,28),
                         point=arms([None,(-150,-120),(-164,-150),(-58,-18),(-46,2),(-38,16),(-86,-14),None],[None,(-20,64),(-16,72),(-90,10),(-116,-10),(-116,-8),(-60,30),None],1),
                         **planted([0,-2,-2,6,8,8,4,0],[KNEES,.86,.82,.84,.85,.85,.88,KNEES]), **held(8)),
    # From the deck up past his own head with both legs under it: the left glove, points up, and the back opens to the camera.
    'yamaneko.rise': dict(source=UPPER, kind='slash', frames=[3,7,10,14.5,16.5,18,22,29,37], strikes=[3], cancel=6, blow='off', canvas=1.3, bend=lean(28,44,46,10,-2,-6,-2,14,28), off_roll=[0,110,180,180,180,180,180,70,0],
                          point=arms([None,(-110,-30),(-104,-20),(-140,-80),(-150,-100),(-152,-104),(-146,-90),(-128,-40),None],[None,(-110,-84),(-122,-96),(-8,24),(36,66),(56,84),(58,90),(10,62),None],1),
                          **planted([0,-1,-1,4,4,3,2,1,0],[KNEES,.87,.84,.96,.995,.999,.995,.96,KNEES]), **held(9)),

    # ---------------------------------------------------------------- in the air
    # After the launch: the right glove up under him once more, and he stays up with him.
    'yamaneko.chase': dict(moves=['twin.dive'], source=LEAP, kind='slash', frames=[22,25,28,31,34,38,43], strikes=[2], cancel=5, settle=False, ground='body', canvas=1.3, bend=lean(8,22,8,-4,-8,2,10), roll=[90,180,180,180,180,180,120],
                           point={**arms([None,(-140,-110),(-10,18),(34,58),(50,76),(20,50),(-60,10)],[None,(-10,60),(-120,-30),(-134,-60),(-138,-66),(-110,-10),(-50,30)],1),
                                  **dict(RightUpLeg=([-40,-30,-60,-84,-92,-84,-76],.9), RightLeg=([-110,-120,-140,-150,-150,-140,-126],.9), LeftUpLeg=([-50,-16,-24,-40,-50,-56,-62],.9), LeftLeg=([-120,-116,-120,-124,-126,-122,-116],.9))}, **held(7)),
    # Down on him head first, both gloves out before him.
    'yamaneko.dive': dict(moves=['twin.airSpin'], source=LEAP, kind='slash', frames=[26,30,34,39,42,44,46,49], strikes=[3], cancel=6, settle=False, ground='body', blow='both', canvas=1.3, bend=lean(4,-10,-6,26,34,34,30,26),
                          point={**arms([None,(80,120),(100,140),(-20,-46),(-34,-58),(-36,-60),(-44,-54),(-70,-40)],[None,(60,100),(84,122),(-8,-36),(-20,-48),(-22,-50),(-30,-40),(-40,-20)],1),
                                 **dict(RightUpLeg=([-50,-30,-20,-130,-146,-146,-120,-96],.9), RightLeg=([-110,-126,-128,-176,-190,-190,-160,-130],.9), LeftUpLeg=([-60,-50,-44,-110,-126,-126,-90,-56],.9), LeftLeg=([-120,-134,-134,-160,-172,-172,-140,-110],.9))},
                          **held(8)),
    'yamaneko.swat': legwork('AirPunch',8,[None,(80,130),(4,-8),(-20,-34),(-24,-38),(-50,-20),(-90,0),None],[None,(4,60),(-20,60),(-30,56),(-30,56),(-26,50),(-24,44),None],moves=['twin.airJab'],limb=None),

    # ---------------------------------------------------------------- Punch: short stabs with the closed fist behind the claws
    'yamaneko.jab': dict(moves=['twin.jab'], source=COMBO, kind='palm', frames=[8,14,18,20,22,28,40], strikes=[2], cancel=4, blow='off', bend=lean(30,24,30,31,31,30,30),
                         point=arms([None,(-128,-26),(-134,-30),(-134,-30),(-134,-30),(-126,-24),None],[None,(-60,60),(-24,16),(-22,15),(-24,16),(-30,34),None],1), **planted([0,-4,7,8,8,4,0]), **held(7)),
    'yamaneko.hook': dict(moves=['twin.hook'], source=HOOK, kind='palm', frames=[20,24,29,31.5,34,44,54], strikes=[2], cancel=4, bend=lean(28,24,26,26,26,28,28),
                          point=arms([None,(-150,-60),(-26,30),(-20,34),(-22,34),(-70,0),None],[None,(-20,64),(-100,0),(-122,-26),(-122,-24),(-76,22),None],1), **planted([0,-4,8,10,10,5,0]), **held(7)),
    'yamaneko.duck': dict(moves=['twin.crouchJab'], source=QUAD, kind='palm', frames=[8,11,14.5,16,18,24,32], strikes=[2], cancel=4, blow='off', bend=lean(28,34,34,34,34,32,28),
                          point=arms([None,(-126,-24),(-130,-26),(-130,-26),(-130,-26),(-126,-24),None],[None,(-70,40),(-34,-2),(-32,-2),(-34,-2),(-40,30),None],1), **planted([0,-2,5,6,6,3,0],[KNEES,.86,.85,.85,.85,.87,KNEES]), **held(7)),
    'yamaneko.stab': dict(moves=['twin.lunge'], source=CROSS, kind='thrust', frames=[2,6,9.5,12,13.5,17,21,26], strikes=[3], cancel=5, bend=lean(28,20,20,28,29,29,28,28),
                          point=arms([None,(-150,-30),(-140,-10),(4,2),(6,2),(4,2),(-60,-10),None],[None,(-20,64),(-30,60),(-104,-6),(-124,-28),(-124,-26),(-76,22),None],1), **planted([0,-3,-2,12,14,14,7,0],[KNEES,.92,.92,.95,.965,.965,.94,KNEES]), **held(8)),
    # Both gloves down into a man on the floor.
    'yamaneko.pin': dict(moves=['twin.groundStab'], source=[(0,BEAST,57),(5,BEAST,50),(9,BEAST,39),(13,BEAST,41),(16,BEAST,43),(20,BEAST,46),(28,BEAST,53),(36,BEAST,57)], kind='slash', frames=[0,5,9,13,16,20,28,36], strikes=[3], cancel=6, blow='both', bend=lean(24,-2,0,36,38,36,28,24),
                         point=arms([None,(70,120),(84,130),(-40,-44),(-42,-46),(-42,-46),(-90,-30),None],[None,(50,104),(70,116),(-26,-34),(-28,-37),(-28,-37),(-34,10),None],1),
                         **planted([0,-1,-1,5,6,6,4,0],[KNEES,.97,.98,.95,.945,.945,.94,KNEES]), **held(8)),

    # ---------------------------------------------------------------- Kick: his own legs, the gloves kept up over them
    'yamaneko.snap': legwork('HighKick',7,moves=['yamaneko.heel','twin.kick1','twin.backKick']),
    'yamaneko.turn': legwork('SpinKick',8,moves=['twin.kick2']),
    'yamaneko.shove': legwork('FrontKick',7,moves=['twin.pushKick']),
    'yamaneko.sweep': legwork('Sweep',8,(-110,-40),(-34,20),moves=['twin.sweep']),
    'yamaneko.airKick': legwork('DropKick',9,moves=['twin.airKick']),
}
# The three kicks he has with every weapon (KageArts.cs)
_no = [0]*13, [0]*13, [0]*11
CLIPS.update(techniques(*_no,hands=None,off_blade=[list(v) for v in _no]))

# How long each move of YamanekoMoves.cs is, and its hit windows. Change them there and here together, then draw the clip again: a clip gets its drawings where the time
# goes. Once played_kage.json has an entry KageYamaneko (the exporter's), that one is taken and this table is not read.
MOVES = {'yamaneko.'+k:v for k,v in dict(
    rake=[20,[[6,8]]], cross=[23,[[7,10]]], rip=[36,[[10,14]]], pounce=[42,[[14,18]]], slip=[34,[[14,17]]], gut=[27,[[8,11]]], rise=[34,[[9,13]]], chase=[22,[[6,10]]], dive=[36,[[9,24]]], swat=[17,[[5,9]]],
    jab=[16,[[5,7]]], hook=[20,[[7,10]]], duck=[16,[[5,8]]], stab=[24,[[8,11]]], pin=[24,[[9,13]]],
    snap=[19,[[6,10]]], heel=[24,[[7,11]]], turn=[21,[[8,12]]], shove=[20,[[6,10]]], sweep=[22,[[6,10]]], airKick=[31,[[6,21]]]).items()}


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
                 leaps=(*BASE['leaps'],'yamaneko.chase','yamaneko.dive','yamaneko.swat','yamaneko.airKick'),
                 weapon=dict(model='yamaneko', hilt=(3.9,0), tip=(13.6,-1.6)), offhand=dict(model='yamaneko', hilt=(3.9,0), tip=(13.6,-1.6)))
