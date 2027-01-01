"""Kage with Hibari, the jitte (SAN-319, made again after docs/act3-weapon-overhaul.md): a constable who fences. The forked rod is out ahead of him in his right hand, at the foe's eyes, his
weight low over the front foot, and the open left hand waits by his chest. In, tap, out, and past you.

The takes carry him: no foot is nailed down in a blow and no arm held at full weight. He hops into a blow off the deck (HOP), the foot he lands on stands and bears him, and one that has to change
its place is lifted there (steps). Two exposures of windup, the second the furthest, then the contact, which is the lowest and longest pose of the clip (sink): the game holds it while the blow
stops on the foe. No two blows show the same stretch of a take.

The model, the open hand (palm) and the tassel are in kage_hibari_parts.py. The moves, their frames and their takes: docs/weapon-moves/hibari.md.
"""
import json
from pathlib import Path
import played
from characters.kage_heavy import AXE, AXES, BASE, BORROWS, GREAT, SHIELD, approved, techniques
from moves_body import laid

MAGIC = 'Pro Magic Pack/Standing '
RAP, PASS, SWEEP, STRIDE = SHIELD+'attack (4)', 'Agile/Thrust Slash', AXE+'melee attack backhand', SHIELD+'attack (2)'
GAVEL, KNEEL, RISE, SKY = SHIELD+'casting', SHIELD+'slash (5)', MAGIC+'1H Magic Attack 03', SHIELD+'slash (2)'
SLIP, CROSS, WRENCH, AIR = 'Capoeira/troca 1', 'Unarmed/Cross Punch', SHIELD+'slash', SHIELD+'attack'
PALM, PUSH, DRIVE, UNDER = SHIELD+'casting (2)', MAGIC+'1H Magic Attack 02', MAGIC+'2H Magic Attack 01', 'Unarmed/Uppercut'
SHIN, HIGH, KNEE, BACKWARD, REAP = 'Bosses/Mma Kick(2)', 'Bosses/Mma Kick(4)', 'Unarmed/Kicking', 'Agile/Dodging Back', 'Capoeira/rasteira 1'

FRONT, BACK, KNEES = 28, 25, .93        # mm from his hips to each foot, and how far his legs are bent: 1 is straight
STAND = dict(front=FRONT, back=BACK, reach=KNEES, flat=True)
CARRY = 22                              # how the rod rises before him
HOP = 4                                 # mm: he comes into a blow off the deck, 8 cm of it, and stands from the contact on
# The arms at rest (upper arm, forearm): the right fist out ahead at the height of his chest, the open left hand by his breastbone.
R, L = (-52,14), (-112,58)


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
FALLS = laid(CARRY,178,fling=14)        # how the rod goes over with him and comes to rest (moves_body.py)


def cut(source, frames, blade, spine, sink=None, strike=2, kind='slash', hop=HOP, right=None, left=None, **more):
    """A blow that is the take's own from the hips to the fists. blade: how the rod lies, spine: how much further he bows than the take (less is back), sink: how far his hips go down and forward
    over his feet, mm, each by exposure. right, left: degrees each arm is turned, where the take leaves the rod or the hand off its mark."""
    count = len(frames)
    bend = dict(Spine=spine, **({'RightArm':right} if right else {}), **({'LeftArm':left} if left else {}))
    spec = dict(source=source, kind=kind, frames=frames, strikes=[strike], cancel=strike+2, steps=True, canvas=1.35, blade=blade, bend=bend, palm=1,
                ground=[hop]*strike+['foot']*(count-strike), **({'sink':sink} if sink else {}))
    for v in (blade,spine,right,left,*(sink or ())):
        assert not isinstance(v,list) or len(v)==count, (source,frames,v)
    return {**spec,**more}


def carried(key, blade, right=R, left=L, **more):
    """One of his approved clips with the rod in his right hand and the other one open."""
    return approved(key,blade,arms(right,left),palm=1,**more)


CLIPS = {
    # ---------------------------------------------------------------- between the blows
    # On the balls of his feet, the end of the rod drawing a small circle before the foe's eyes.
    'Idle': dict(source=SHIELD+'idle', frames=[1,3,5,7,9,11,13,101,98,95,92,89,86,84], loop=True, fps=12, cancel=0, blend=[6,13], blade=[22,23,25,27,28,27,25,22,19,17,16,17,19,21],
                 stand=dict(front=FRONT, back=BACK, reach=[.93,.926,.92,.914,.91,.914,.92,.926,.93,.934,.938,.94,.938,.934], sway=[0,1,2,3,3.5,3,2,1,0,-1,-1.5,-2,-1.5,-1], flat=True),
                 bend=dict(Spine=14), point=GUARD, palm=1),
    'Walk': dict(source=SHIELD+'walk', frames=[1,5,9,13,17,21,25,29], blade=[22,23,24,23,22,23,24,23], loop=True, cancel=0, period=33, bend=dict(Spine=12), sink=([6]*8,[0]*8), point=GUARD, palm=1),
    # Low and quick, the rod laid back along the forearm out of the wind.
    'Run': dict(source=SHIELD+'run', frames=[2,5,8,11,14,17,20], blade=[150,154,158,154,150,154,158], loop=True, cancel=0, period=22, bend=dict(Spine=12)),
    'Crouch': dict(source=SHIELD+'crouch idle', frames=[1,8,15,22,29,36], blade=[26,27,28,28,27,26], loop=True, fps=12, cancel=0, bend=dict(Spine=6), point=arms((-56,14),(-104,54)), palm=1),
    'Jump': dict(source=SHIELD+'jump (2)', frames=[4,7,10,14,18,22,27], blade=[22,44,70,84,60,30,22], cancel=1, settle=True, ground='body', air=True, palm=1,
                 point=arms([None,(-50,40),(-40,54),(-36,60),(-44,40),(-50,20),None],[None,(-70,50),(-40,50),(-30,46),(-60,46),(-96,52),None],.9)),
    # The rod upright before him with the fork at the height of his brow and the prong turned to the foe, the palm behind it.
    'Block': dict(source=SHIELD+'block idle', frames=[1,3,5,7], blade=[CARRY,66,86,88], cancel=0, stand=STAND, bend=dict(Spine=[14,8,4,4]), palm=1, roll=[0,90,180,180],
                  point=arms([None,(-40,40),(-22,46),(-20,48)],[None,(-80,56),(-62,50),(-62,50)])),
    # A blow is met on the rod, and the fork turns it over and down.
    'Parry': dict(source=SHIELD+'impact', frames=[1,4,7,11,16,24], blade=[86,48,-10,-26,0,CARRY], cancel=3, settle=True, stand=STAND, bend=dict(Spine=[4,-4,16,22,18,14]), palm=1,
                  roll=[180,180,180,180,90,0], point=arms([(-20,48),(-4,40),(-30,-8),(-40,-20),(-48,0),None],[(-62,50),(-70,40),(-90,40),(-104,46),(-110,54),None])),
    'HitRecoil': dict(source=SHIELD+'impact (3)', frames=[3,7,10,13,16,22], blade=[30,60,84,72,46,CARRY], cancel=4, settle=True, stand=STAND, palm=1, bend=dict(Spine=[8,-6,-12,-6,4,14]),
                      point={k:(v[0],[.9,.5,.4,.5,.7,.95]) for k,v in GUARD.items()}),
    'BackStep': carried('BackStep',[24,32,40,44,42,36,28,CARRY],moves=['backflip'],bend=dict(Spine=[12,8,4,2,2,6,10,14])),
    'Death': approved('Death',FALLS['Death'],{k:([v[0]]*20,[.95,.7,.4,.15]+[0]*16) for k,v in GUARD.items()},palm=[1]*4+[0]*16),
    'Launched': approved('Launched',FALLS['Launched'],palm=1),
    'GetUp': approved('GetUp',FALLS['GetUp'],{k:([v[0]]*10,[0]*6+[.25,.55,.85,.95]) for k,v in GUARD.items()},palm=[0]*7+[1]*3),
    # The rod drops to his hip, and the palm that waits is the hand that throws.
    'Kunai': approved('Kunai',[14,2,0,4,18],dict(RightArm=([-60,-140,-142,-120,R[0]],.95), RightForeArm=([10,-14,-16,-6,R[1]],.95)),moves=['kunai'],stand=STAND,bend=dict(Spine=14)),

    # ---------------------------------------------------------------- the string (Weapon x3)
    # The fist goes up behind his ear and comes down on the wrist, his front foot under it.
    'hibari.check': cut(RAP,[7,11,15,17,20,31],[60,142,-2,-24,-6,CARRY],[4,-16,16,20,14,12],([0,0,6,6,3,0],[0,-3,7,7,4,0]),right=[0,0,20,36,16,0]),
    # The back foot goes past the front one and the rod straight out from under his arm.
    'hibari.thrust': cut(PASS,[14,19,27,28.5,32,34],[14,12,2,0,6,CARRY],[6,-8,10,13,12,10],([0,2,6,6,3,0],[0,0,6,6,3,0]),kind='thrust',right=[0,0,-14,-10,0,0]),
    # Once more on that foot, and all of his back opens behind the rod.
    'hibari.backhand': cut(SWEEP,[20,26,33.5,35.5,39,46],[60,170,0,30,112,104],[10,12,10,4,6,10],([0,4,13,11,5,0],[0,0,6,4,0,0])),

    # ---------------------------------------------------------------- Weapon and a direction
    'hibari.lunge': cut(STRIDE,[4,11.5,17.5,19,19.5,20],[14,10,2,-2,2,12],[8,-6,16,18,16,12],([0,2,9,9,7,4],[0,0,6,6,5,2]),kind='thrust',right=[0,0,-14,-10,-8,0]),
    'hibari.gavel': cut(GAVEL,[36,44,49.5,54,60,78,86],[90,135,4,-60,-60,-20,CARRY],[-6,-20,14,4,0,0,8],([0,0,5,0,0,0,0],[0,0,6,0,0,0,0])),
    'hibari.tap': cut(KNEEL,[6,13,18.5,20.5,27,35],[60,120,-26,-40,-20,CARRY],[4,0,14,16,10,8],kind='low',right=[0,0,24,30,10,0]),
    'hibari.scoop': cut(RISE,[13,20,27.5,31,34,50],[-20,-66,10,64,84,CARRY],[10,18,4,-8,-6,10],([0,3,4,0,0,0],[0,0,6,4,0,0])),
    # The fork is up on the third frame and stays there: the window is open as long as the picture says so.
    'IronGuard': cut(BACKWARD,[19,21,21.4,21.8,22.2,22.6,23,43,43],[60,79,80,80,80,79,78,40,CARRY],[2,-2,-2,-2,-2,-1,0,8,10],([4,5,5,5,5,5,4,0,0],[0]*9),roll=[90]+[180]*6+[60,0],strikes=[],kind='none',hop='foot',cancel=6,moves=['hibari.catch'],enter=True,settle=True),
    # It begins as the catch stands, with the foe's steel between the prongs, and his whole weight wrenches it over and down.
    'hibari.bind': cut([(0,BACKWARD,22),(1,BACKWARD,23),(7,WRENCH,19),(10,WRENCH,22),(16,WRENCH,28),(34,WRENCH,46)],[0,1,8,11,17,34],[80,74,14,-34,-28,CARRY],[-2,-4,8,12,8,12],([5,5,3,4,3,0],[0,0,3,4,3,0]),roll=[180,180,120,40,0,0],blend=[1],enter=False,hop='foot'),
    # Low under his arm; the game turns him to the foe as his feet pass each other (TurnFrame), and the thrust is there before the foe is round.
    'hibari.turn': cut([(0,SLIP,3),(6,SLIP,9),(12,SLIP,15),(13,CROSS,24),(17,CROSS,28),(22,CROSS,33),(24,CROSS,35),(28,CROSS,39),(36,CROSS,47)],[2,9,16.5,22,24,27,36],[8,-6,18,2,0,6,CARRY],[10,18,-2,12,15,12,10],([0,4,4,11,11,5,0],[0,0,0,8,8,3,0]),strike=3,kind='thrust',blend=[1]),
    # Once round and off the deck, the heel at the foe's chest and the rod over his own head; at the top of it both hands come over, and he lands on one knee behind the rod.
    'hibari.lark': cut(SKY,[50,57,63,65,70,74,76.3,80,84,92,99],[10,60,126,130,120,110,16,-40,-60,-20,CARRY],[10,0,-6,-6,-14,-20,8,6,4,4,8],strikes=[2,6],limbs=[('RightFoot',.84),('RightFoot',.84),('RightFoot',.84),('RightFoot',.84),None,None,None,None,None,None,None],
                       ground=['foot',6,14,17,24,20,9,'foot','foot','foot','foot'],canvas=1.6,cancel=9),
    'hibari.drop': cut(AIR,[19,25,34,36,37,38],[60,150,160,150,130,90],[-4,-14,10,16,20,14],kind='palm',limb=('RightHand',.6),ground='body',settle=False),

    # ---------------------------------------------------------------- Punch
    'hibari.palm': cut(PALM,[1,3,8,10,16,31],[20,14,6,4,12,CARRY],[8,-6,16,18,14,12],([0,2,9,9,5,0],[0,-2,10,10,5,0]),kind='palm',limb=('LeftHand',.27),left=[0,0,-16,-14,0,0]),
    'hibari.butt': cut(PUSH,[7,12,20,22,31,45],[60,150,180,182,120,CARRY],[4,-10,10,12,8,10],([0,2,5,5,3,0],[0,0,5,5,3,0]),kind='palm',limb=('RightHand',.6),right=[0,0,-20,-18,0,0]),
    'hibari.bar': cut(DRIVE,[24,29,37,40,50,62],[60,96,88,86,60,CARRY],[0,-14,4,8,6,10],([0,2,8,8,4,0],[0,0,6,6,3,0]),kind='palm',limb=('RightHand',.6)),
    # From his own hip, up under the foe's guard.
    'hibari.low': cut(UNDER,[5,10,14.6,15.6,24,34],[18,10,4,2,12,CARRY],[22,34,30,28,18,14],([4,9,13,12,6,0],[0,0,8,8,4,0]),kind='palm',limb=('LeftHand',.27),right=[0,30,50,50,20,0]),

    # ---------------------------------------------------------------- Kick
    'hibari.shin': cut(SHIN,[8,13,18,20,26,38],[30,40,60,60,40,CARRY],[4,0,0,0,4,10],([0,4,8,8,4,0],[0]*6),kind='kick',limb=('RightFoot',.84)),
    'hibari.temple': cut(HIGH,[6,11,18,19.5,26,38],[20,10,4,4,14,CARRY],[4,0,0,0,4,10],([0,4,7,7,4,0],[0]*6),kind='kick',limb=('LeftFoot',.84)),
    'hibari.shove': cut(KNEE,[15,23,29,31,37,50],[20,30,40,40,30,CARRY],[4,0,0,0,4,10],([0,3,7,7,3,0],[0]*6),kind='kick',limb=('RightFoot',.84)),
    'hibari.part': cut(BACKWARD,[14,20,27,29,33,39,46,57],[20,30,40,40,30,24,20,CARRY],[4,0,0,0,4,4,0,8],kind='kick',limb=('RightFoot',.84),hop='foot'),
    'hibari.reap': cut(REAP,[5,11,17,20,28,38],[30,40,60,60,40,CARRY],[4,0,0,0,4,10],kind='low',limb=('LeftFoot',.84)),

    # ---------------------------------------------------------------- in the air
    'hibari.swat': carried('AirPunch',[60,110,60,20,10,20,24,CARRY],[None,(80,130),(4,-8),(-20,-34),(-24,-38),(-50,-20),(-60,6),None],[None,(-80,50),(-90,50),(-100,50),(-100,50),(-106,54),(-110,56),None],air=True,limb=('RightHand',.6)),
    'hibari.airKick': carried('DropKick',[40,70,100,120,126,120,90,50,CARRY],air=True),
}
# The three kicks he has with every weapon (KageArts.cs), the rod riding along in his right fist
CLIPS.update(techniques([40,60,90,120,140,146,140,130,110,84,60,40,26],[40,70,110,150,166,172,172,172,160,130,90,50,26],[40,60,84,104,116,118,114,96,70,44,26],hands=None))

# The katana's own moves, which no button plays with this weapon: the clip that would stand for each.
for key,names in dict(check=['iai'],backhand=['tameCut'],palm=['jab','kage.bearClaw'],butt=['cross','uppercut','kage.hookPunch'],bar=['lunge','kage.quadFist'],low=['crouchPunch','groundPound'],
                      shin=['kick1','kage.risingKnee'],temple=['kick2','axe'],shove=['push'],reap=['sweep'],swat=['airPunch'],airKick=['airKick']).items():
    CLIPS['hibari.'+key]['moves'] = names
CLIPS['Parry']['moves'] = []

# How long each move of HibariMoves.cs is, and its hit windows. Change them there and here together, then draw the clip again: a clip gets its drawings where the time
# goes. Once played_kage.json has an entry KageHibari of these clips (the exporter's), that one is taken and this table is not read.
MOVES = {'hibari.'+k:v for k,v in dict(
    check=[19,[[6,7]]], thrust=[21,[[6,7]]], backhand=[30,[[9,11]]], lunge=[30,[[9,10]]], gavel=[30,[[9,11]]], tap=[23,[[8,9]]], scoop=[29,[[8,10]]], catch=[32,[]], bind=[20,[]],
    turn=[30,[[10,12]]], lark=[38,[[8,10],[19,21]]], drop=[30,[[8,18]]],
    palm=[15,[[5,6]]], butt=[18,[[6,7]]], bar=[22,[[7,8]]], low=[16,[[6,7]]], swat=[18,[[5,14]]],
    shin=[19,[[6,7]]], temple=[23,[[7,8]]], shove=[22,[[7,8]]], part=[30,[[8,10]]], reap=[23,[[8,9]]], airKick=[26,[[6,15]]]).items()}


def timed():
    """This set's entry of played_kage.json: how many frames of a fight each exposure is on show, at the slowest anything plays it. What every weapon shares is Tsubame's."""
    shared = json.loads(Path(__file__).parents[1].joinpath('played_kage.json').read_text())['KageTsubame']
    found = {k:shared[k] for k in ('Walk','Run','BackStep','GetUp','HitRecoil','Kunai','CompassHeel','ReturningHeel','TurningSideKick') if k in shared and len(shared[k])==len(CLIPS[k]['frames'])}
    him = dict(moves=MOVES,speed=1.)
    for key,clip in CLIPS.items():
        names = [m for m in (key,*clip.get('moves',())) if m in MOVES]
        if names:
            found[key] = [round(v,3) for v in played.stays(him,key,len(clip['frames']),clip.get('strikes',[]),names,0)]
    return found


CHARACTER = dict(BASE, id='KageHibari', clips=CLIPS, played=timed(), borrow=BORROWS, lender='KageCombat', canvas=1.15, out='kage-hibari-render', dest='KageHibari',
                 manifest='kage_hibari_anims.json', dress=('characters.kage_hibari_parts','Hibari'), leaps=(*BASE['leaps'],'hibari.drop','hibari.swat','hibari.airKick'),
                 weapon=dict(model='jitte', hilt=(8.2,0), tip=(32.8,0)))
