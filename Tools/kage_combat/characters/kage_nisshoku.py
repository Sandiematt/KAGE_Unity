"""Kage with Nisshoku, the eclipse crescents (SAN-324): a turning fighter. He stands tall and open, the moon held out before him and the sun drawn back by his rear ribs, and
whatever one hand does the other answers: the moon goes out as the sun comes home, and the other way round.

He must not read as Yamaneko, who is low and claws from above, as Tsubame, who trails her blades, nor as his bare fists. So nothing here goes out and back on one line. Every
blow of the hand runs along an arc over a chest that turns through it (chest_yaw), and the crescent wheels in the fist as it goes (wrist). The eclipse spins him once round, the
shoulder cut wheels the sun over his head on a long step, and the launcher opens the two of them away from each other like a pair of scales.

Moon and sun do not go at one pace. The moon's blows are as quick as he is and he is never where he was; the sun's are hauled (kage_hauled.py), held at the top, and fall. And the moon leaves his hand: off_carry
says on which exposures he has it, and the clips that end in @sun are those he fights with while it wheels out there (SpriteRoster.SunAlone).

The crescents lie along his forearms by themselves (kage_nisshoku_parts.py), so a clip aims the arms and says how far each is turned. off_ is the left hand, the moon. The moves,
their frames and their cues: docs/weapon-moves/nisshoku.md.
"""
import json
from math import cos, tau
from pathlib import Path
import played
from characters.kage_hauled import SEVEN, SIX, hauled
from characters.kage_heavy import BASE, BORROWS, SHIELD, approved, techniques
from moves_body import laid

CAPO = 'Capoeira/'
CRESCENT, QUEIXADA, ROCK, SLIP, COMPASS = CAPO+'meia lua de frente',CAPO+'queshada 2',CAPO+'ginga variation 2',CAPO+'armada to esquiva',CAPO+'meia lua de compasso back'
TROCA, KNEEL, SOAR = CAPO+'troca 1','Pro Magic Pack/Standing 2H Magic Attack 05',SHIELD+'attack'
RISE, FLIP, WHIRL, WHEEL, SURGE = 'Unarmed/Back Flip To Uppercut','akari:Standing Backflip',SHIELD+'slash (2)',SHIELD+'attack (2)',SHIELD+'attack (3)'      # the takes of the hands
CLAP = 'Pro Magic Pack/Standing 2H Magic Attack 03'
OVERHEAD, PUSH, BURST, ORBIT = 'Pro Magic Pack/Standing 2H Magic Attack 01','Pro Magic Pack/Standing 2H Magic Attack 02','Pro Magic Pack/Standing 2H Magic Area Attack 02','akari:Hurricane Kick'

FRONT, BACK, KNEES = 30, 30, .93        # mm from his hips to each foot, and how far his legs are bent: 1 is straight
STAND = dict(front=FRONT, back=BACK, reach=KNEES, flat=True)
# The arms at rest (upper arm, forearm): the sun low behind his rear hip, the moon high before his face, as a dancer opens them.
R, L = (-142,-122), (-20,52)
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


def lean(*degrees):
    return dict(Spine=list(degrees))


def off_the_deck(moon, sun):
    """In capoeira a hand stands on the deck. His has a crescent round it, which would go .2 m into it: that forearm is laid level, so far at each exposure."""
    return dict(LeftForeArm=(-8,moon),RightForeArm=(-8,sun))


HOP = 5         # mm: he comes into a blow off the deck, 10 cm of it, and stands from the contact on


def cut(source, frames, strike, sun, moon, kind='slash', **more):
    """A blow that is the take's own from the hips to the fists. sun, moon: how far each crescent is wheeled in the fist, by exposure.

    No foot slides: he hops into the blow (ground), the one that stands stays where it came down and carries him (Way in the C# goes by it), and a foot that has to travel is lifted (steps)."""
    count = len(frames)
    return dict(source=source, kind=kind, frames=frames, strikes=[strike], cancel=strike+2, steps=True, **{'canvas':1.35, 'ground':[HOP]*strike+['foot']*(count-strike), **held(count,sun,moon,**more)})


def low(front, back, reach):
    """How far each foot is from his hips and how deep he sinks between them, by exposure (stand)."""
    return dict(front=front,back=back,reach=reach)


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
    # He is never still: his weight goes forward over the front foot and back, a step of the ginga that has not been taken yet.
    'Idle': dict(source=SHIELD+'idle', frames=[1,3,5,7,9,11,13,101,98,95,92,89,86,84], loop=True, fps=12, cancel=0, blend=[6,13],
                 stand=dict(front=FRONT, back=BACK, reach=[.93,.926,.92,.914,.91,.914,.92,.926,.93,.934,.938,.94,.938,.934], sway=[0,1.5,3,4,4.5,4,3,1.5,0,-1.5,-2.5,-3,-2.5,-1.5], flat=True),
                 bend=dict(Spine=10), point=GUARD, **held(14)),
    'Walk': dict(source=SHIELD+'walk', frames=[1,4,7,10,13,16,19,22,25,28,31], period=33, loop=True, fps=12, cancel=0, bend=dict(Spine=9), point=GUARD, **held(11)),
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
    # He steps through and the moon goes round with his whole left side, from behind his hip to over the foe's face.
    'nisshoku.hook': cut(CRESCENT,[5,11,17.5,20,22,24],2,[SUN,0,-10,-20,-6,SUN],[MOON,60,-10,-50,-30,MOON],blow='off',bend=lean(0,4,12,14,10,4)),
    # Out of that step into the next: the sun comes from behind his knee, under and up through the foe on a flying stride.
    'nisshoku.upper': cut(RISE,[78,81.5,88.5,90,92.5,96],2,[-10,-40,-6,30,20,SUN],[MOON,-10,-20,-30,-20,MOON],enter=False,bend=lean(8,16,14,10,6,4),
                          stand=dict(low([22,24,30,32,32,30],[20,22,32,34,33,30],[.84,.74,.9,.91,.91,.93]),flat=True)),
    # One turn in the air with both arms over him, and both crescents come down through the same place.
    'nisshoku.eclipse': cut(WHIRL,[47,55,64,74.5,77,82,92,103],3,[0,20,60,10,-20,-20,0,SUN],[0,10,50,0,-30,-20,-10,MOON],bend=lean(0,-6,-12,14,16,8,4,0),blow='both',enter=False,head_yaw=None,moves=['twin.fang1','twin.fang2','twin.fang3','twin.fang4']),

    # ---------------------------------------------------------------- Weapon and a direction
    'nisshoku.shoulder': cut(WHEEL,[5,11.5,17,19,20,21],2,[SUN,50,10,-30,-10,SUN],[MOON,0,-20,-30,-20,MOON],moves=['twin.dashThrough']),
    'nisshoku.retreat': cut(FLIP,[3,11,18,21,26,31,36,41,50,64],2,[SUN,0,0,20,20,10,0,0,0,SUN],[MOON,30,0,-30,-20,-10,0,0,-10,MOON],blow='off',head='free',ground=[HOP,'foot','foot',3,24,34,20]+['foot']*3,moves=['twin.crossSlash']),
    # Flat out over the deck on one hand, and the moon goes from behind him all the way past the foe's shins. That arm is aimed low: the take's goes over his head.
    'nisshoku.ankle': cut(TROCA,[13,21,36,39,41,42],2,[SUN,0,0,0,0,SUN],[MOON,60,0,-40,-30,MOON],'low',blow='off',canvas=1.5,ground=[HOP]+['foot']*5,
                          point=dict(LeftArm=([-60,-168,-34,-16,-12,-12],[0,.7,.8,.8,.8,.7]),LeftForeArm=([-60,-176,-22,-4,2,4],[0,.7,.8,.8,.8,.7]),RightForeArm=(-10,[0,.4,.8,.8,.8,.7])),moves=['twin.lowSlice']),
    'nisshoku.launch': cut(RISE,[106,114,119.5,121.5,123.5,140,158],2,[SUN,-40,-10,30,20,0,SUN],[MOON,0,-20,-30,-20,0,MOON],ground=[HOP,'foot',2,10,9,'foot','foot']),

    # ---------------------------------------------------------------- in the air
    'nisshoku.dive': cut(OVERHEAD,[20,27,36,38,41,44],2,[SUN,40,0,-20,-20,-10],[MOON,30,-10,-30,-30,-20],blow='both',settle=False,ground='body',bend=lean(0,-14,28,38,36,26),moves=['twin.airSpin'],
                         point=dict(RightUpLeg=([-60,-40,-120,-130,-130,-110],[0,.8,1,1,.9,.6]),RightLeg=([-100,-120,-150,-160,-160,-130],[0,.8,1,1,.9,.6]),LeftUpLeg=([-60,-10,-30,-30,-36,-50],[0,.8,1,1,.9,.6]),LeftLeg=([-100,-110,-120,-124,-120,-110],[0,.8,1,1,.9,.6]))),
    'nisshoku.swat': cut(ROCK,[35,39.5,46,48.5,51,54],2,[SUN]*6,[MOON,40,0,-40,-20,MOON],blow='off',bend=dict(lean(0,6,30,34,24,10),LeftArm=[0,0,-14,-12,-6,0]),settle=False,ground='body',moves=['twin.airJab','twin.dive'],
                         point=dict(RightUpLeg=(-52,[.3,.8,.9,.9,.8,.6]),RightLeg=(-150,[.3,.8,.8,.8,.8,.6]),LeftUpLeg=(-80,[.3,.7,.8,.8,.7,.5]),LeftLeg=(-160,[.3,.7,.8,.8,.7,.5]))),

    # ---------------------------------------------------------------- Punch: the small arcs
    'nisshoku.tap': cut(QUEIXADA,[28,33,39.5,40.5,37,33],2,[SUN]*6,[MOON,40,0,-30,-20,MOON],blow='off',bend=dict(lean(0,8,18,18,10,0),LeftArm=[0,0,14,18,8,0]),
                        stand=low([28,26,27,28,29,30],[26,24,32,33,32,30],[.9,.78,.84,.85,.88,.93]),moves=['twin.jab']),
    'nisshoku.flare': cut(WHIRL,[8,14,21,23.5,25,26],2,[SUN,40,10,-30,-20,SUN],[MOON]*6,moves=['twin.hook']),
    'nisshoku.dip': cut(COMPASS,[15,20,28.5,31,25,14],2,[SUN]*6,[MOON,50,0,-40,-20,MOON],blow='off',bend=lean(0,14,20,18,10,0),moves=['twin.crouchJab']),
    'nisshoku.press': cut(SURGE,[9,16,24,26,27,28],2,[SUN,50,10,-20,-10,SUN],[MOON]*6,moves=['twin.lunge']),
    'nisshoku.pin': cut(PUSH,[15,25,41,44,49,62,76],2,[SUN,20,0,-20,-10,0,SUN],[MOON,20,-10,-30,-20,-10,MOON],blow='both',bend=dict(lean(0,-8,56,64,50,20,0)),moves=['twin.groundStab']),
    # The Special. Down on one knee with his back half turned and both crescents crossed behind his hip, and out of it he goes up, turning open to the light: one knee driven at the foe, the other
    # leg straight out behind him, the moon through the foe's chest and the sun flung out behind, every limb a ray. Nothing else of his is as large. The limbs are aimed: the star is the blow.
    'nisshoku.corona': cut([(0,KNEEL,20),(5,KNEEL,27),(9,SOAR,17),(12,SOAR,22),(16,SOAR,26),(22,SOAR,37),(30,SOAR,40)],[0,5,9,12,16,22,30],2,[SUN,-30,0,10,6,0,SUN],[MOON,40,0,-14,-10,0,MOON],
                           blow='both',canvas=1.7,ground=[HOP,'foot',6,17,19,'foot','foot'],bend=lean(4,14,-2,-8,-6,6,4),stance_yaw=[50,10,50,66,66,50,50],chest_yaw=[43,-40,66,88,86,50,43],
                           point=dict(RightArm=([-130,-140,-186,-204,-206,-160,R[0]],[.5,.8,.95,.95,.9,.5,.7]),RightForeArm=([-110,-110,-182,-208,-210,-140,R[1]],[.5,.8,.95,.95,.9,.5,.7]),
                                      LeftArm=([-60,-112,-10,20,24,-10,L[0]],[.5,.8,.95,.95,.9,.5,.7]),LeftForeArm=([-60,-165,-2,26,30,0,L[1]],[.5,.8,.95,.95,.9,.5,.7]),
                                      LeftUpLeg=([0,0,-8,6,-10,0,0],[0,0,.9,1,.8,0,0]),LeftLeg=([0,0,-92,-80,-96,0,0],[0,0,.9,1,.8,0,0]),
                                      RightUpLeg=([0,0,-134,-150,-140,0,0],[0,0,.9,1,.8,0,0]),RightLeg=([0,0,-140,-160,-154,0,0],[0,0,.9,1,.8,0,0]))),

    # ---------------------------------------------------------------- the moon out of his hand
    # Orbiting Crescent: bent back, and the moon sent off level from his open hand. From the fourth exposure on it is out there
    'nisshoku.orbit': dict(cut(PUSH,[22,31,38,40,44,52,64,78],2,[SUN,20,0,0,0,0,0,SUN],[MOON,40,0,0,0,0,0,MOON],blow='off',bend=lean(0,-10,16,20,16,8,4,2)),off_carry=['hand']*3+['none']*5,ground=['foot',HOP]+['foot']*6),
    # Total Eclipse: his arms as wide as they go, the sun behind him and the empty hand out to the moon; and the two are clapped shut before his chest, with everything that was between them
    'nisshoku.implode': dict(cut(CLAP,[7,14,21,27,34,37,44,60,100,118],4,[SUN,-20,-30,-30,0,0,0,0,0,SUN],[MOON,0,0,0,0,0,0,0,-10,MOON],blow='both',canvas=1.5,bend=lean(0,-8,-16,-18,20,26,24,14,6,4)),off_carry=['none']*4+['hand']*6,ground=['foot']*10,
                             stand=low([30,31,32,32,32,32,31,30,30,30],[30,31,33,33,33,33,32,31,30,30],[.93,.9,.87,.86,.87,.86,.87,.9,.92,.93]),
                             point=dict(RightArm=([R[0],-170,-186,-188,-20,-14,-14,-60,-120,R[0]],[.9,.9,.95,.95,.6,.6,.5,.4,.7,.95]),RightForeArm=([R[1],-178,-196,-200,0,4,4,-40,-110,R[1]],[.9,.9,.95,.95,.6,.6,.5,.4,.7,.95]),
                                        LeftArm=([L[0],0,12,14,-10,-12,-12,-20,-20,L[0]],[.9,.9,.95,.95,.6,.6,.5,.4,.7,.95]),LeftForeArm=([L[1],6,18,20,0,-4,-4,20,40,L[1]],[.9,.9,.95,.95,.6,.6,.5,.4,.7,.95]))),
    # Moon Cartwheel: in over both hands, and the moon goes round level as he comes up out of it
    'nisshoku.au': cut(CAPO+'au to role',[17,27,36,46,55,64,66,69,74],5,[SUN,0,0,0,0,0,0,0,SUN],[MOON,0,0,0,10,0,-30,-20,MOON],blow='off',head_yaw=None,canvas=1.5,ground=['foot']*3+[14]+['foot']*5,point=off_the_deck([0,.3,.8,.85,.5,0,0,0,0],[0,.2,.7,.85,.85,.7,.4,0,0])),

    # ---------------------------------------------------------------- Kick: capoeira
    'nisshoku.snap': cut(CRESCENT,[18,23,28,30,34,41,47],2,None,None,'kick',limb=('LeftFoot',.84),moves=['twin.kick1']),
    'nisshoku.turn': cut(CAPO+'martelo do chau sem mao',[22,28,36,38.5,43,48,53],2,None,None,'kick',limb=('RightFoot',.84),head_yaw=None,moves=['twin.kick2']),
    'nisshoku.heel': cut(SLIP,[24,31,38,40,45,52,90],2,None,None,'kick',limb=('LeftFoot',.84),head_yaw=None,blend=[5],point=off_the_deck([0,0,0,0,.2,.8,.2],[0]*7),moves=['twin.backKick']),
    'nisshoku.shove': cut(CAPO+'pontera',[9,14,17.5,21,25,29],2,None,None,'kick',limb=('RightFoot',.84),moves=['twin.pushKick']),
    'nisshoku.sweep': cut(CAPO+'chapaeu de couro',[11,17,24,28,30,31],2,None,None,'low',limb=('RightFoot',.84),point=off_the_deck([0,0,.8,.85,.8,.3],[0]*6),moves=['twin.sweep']),
    'nisshoku.airKick': cut(ORBIT,[4,9,13,15,20,25,27,28.5,30,33],2,None,None,'kick',limb=('LeftFoot',.84),head_yaw=None,settle=False,ground='body',moves=['twin.airKick']),
}
CLIPS['nisshoku.airKick']['strikes'] = [2,6]
# The sun's blows, and those of both: lifted, held, and let fall
DOWN = ['foot','foot',HOP,HOP]+['foot']*6
for _k, _at, _ground in (('upper',SIX,DOWN), ('shoulder',SIX,['foot',HOP,HOP,HOP]+['foot']*6), ('flare',SIX,DOWN), ('press',SIX,['foot',HOP,HOP,HOP]+['foot']*6), ('pin',SEVEN,DOWN), ('launch',SEVEN,['foot']*4+[2,10,10,9,'foot','foot']),
                         ('corona',SEVEN,['foot']*4+[6,17,19,19,'foot','foot']), ('eclipse',[0,1,1.93,2,3,4,4.5,5,6,7],[HOP]*4+['foot']*2+['body']*2+['foot']*2)):
    CLIPS['nisshoku.'+_k] = hauled(CLIPS['nisshoku.'+_k],_at,_ground)
# The flight home: the back flip of the Moon Retreat, his left hand empty until he is over
CLIPS['nisshoku.home'] = dict(CLIPS['nisshoku.retreat'],moves=[],blow='main',off_carry=['none']*7+['hand']*3)
# What he does while the moon is out there, with that hand empty
ALONE = ('Idle','Walk','Run','Crouch','Jump','Block','Parry','HitRecoil','BackStep',*('nisshoku.'+k for k in 'flare press shoulder launch upper snap turn heel shove sweep airKick'.split()))
CLIPS.update({k+'@sun':dict(CLIPS[k],moves=[],off_carry='none') for k in ALONE})
# The three kicks he has with every weapon (KageArts.cs)
_no = [0]*13, [0]*13, [0]*11
CLIPS.update(techniques(*_no,hands=None,off_blade=[list(v) for v in _no]))

# How long each move of NisshokuMoves.cs is, and its hit windows. Change them there and here together, then draw the clip again: a clip gets its drawings where the time
# goes. Once played_kage.json has an entry KageNisshoku (the exporter's), that one is taken and this table is not read.
MOVES = {'nisshoku.'+k:v for k,v in dict(
    hook=[20,[[6,7]]], retreat=[33,[[8,9]]], ankle=[23,[[8,9]]], tap=[16,[[5,6]]], dip=[17,[[6,7]]], swat=[19,[[5,9]]], au=[28,[[13,15]]],
    upper=[38,[[14,16]]], shoulder=[42,[[16,19]]], launch=[42,[[15,17]]], flare=[32,[[12,14]]], press=[38,[[14,16]]],
    eclipse=[46,[[17,20]]], corona=[48,[[18,21]]], pin=[36,[[14,17]]], dive=[38,[[10,26]]],
    orbit=[26,[]], implode=[46,[[17,19]]], home=[33,[]],
    snap=[20,[[6,7]]], turn=[28,[[10,12]]], heel=[30,[[8,9]]], shove=[22,[[7,8]]], sweep=[24,[[7,8]]], airKick=[30,[[5,8],[13,16]]]).items()}


def timed():
    """This set's entry of played_kage.json: how many frames of a fight each exposure is on show, at the slowest anything plays it. What every weapon shares is Tsubame's."""
    shared = json.loads(Path(__file__).parents[1].joinpath('played_kage.json').read_text())['KageTsubame']
    found = {k:shared[k] for k in ('Walk','Run','BackStep','GetUp','HitRecoil','Kunai','CompassHeel','ReturningHeel','TurningSideKick')}
    him = dict(moves=MOVES,speed=1.)
    for key,clip in CLIPS.items():
        key, full = key.partition('@')[0], key
        if full!=key and key in found:
            found[full] = found[key]
            continue
        names = [m for m in (key,*clip.get('moves',())) if m in MOVES]
        if names:
            found[key] = [round(v,3) for v in played.stays(him,key,len(clip['frames']),clip.get('strikes',[]),names,0)]
    return found


CHARACTER = dict(BASE, id='KageNisshoku', clips=CLIPS, played=timed(), borrow=BORROWS, lender='KageCombat', canvas=1.15, out='kage-nisshoku-render', dest='KageNisshoku',
                 manifest='kage_nisshoku_anims.json', dress=('characters.kage_nisshoku_parts','Nisshoku'),
                 leaps=(*BASE['leaps'],'nisshoku.dive','nisshoku.swat','nisshoku.airKick'),
                 weapon=dict(model='sun', hilt=(3.9,0), tip=(14.2,0)), offhand=dict(model='moon', hilt=(3.9,0), tip=(14.2,0)))
