"""Act III's Hall Breaker: the heavy of the Lord's barracks, stripped to the waist, who trails a great axe behind him and throws his whole weight after it.

His models and the clip fields of the axe (hands, slide, haul, bite) are in order_breaker_parts.py. The takes are the Pro Melee Axe Pack's, legs, trunk and right hand as
they were recorded, so his feet stand where the actor's stood: the game carries him by the same metres (docs/act3-sprite-moves/order_breaker.md).
"""
from characters import breath
from characters.order_uniform import PAINT
from falls import falls
from moves_body import CLIPS as BODY

AXE = 'Pro Melee Axe Pack/standing '
CUT = AXE+'melee attack '
VAULT = AXE+'melee run jump attack'
STRING = AXE+'melee combo attack ver. '
REST = 201          # the axe trails behind him, its head a hand over the deck
TIMING = dict(speed=1, walk=.022, run=.085, moves={
    'GetUp':[30,[]], 'Roll':[30,[]], 'backflip':[34,[]], 'breaker.cry':[52,[]],
    'breaker.chop':[104,[[32,38]]], 'breaker.cut':[62,[[22,27]]], 'breaker.high':[72,[[28,33]]],
    'breaker.low':[70,[[27,32]]], 'breaker.leap':[96,[[42,47]]], 'breaker.kick':[44,[[16,21]]],
})



def blow(kind, strike, take, keys, **fields):
    """A blow in a table: (source frame, blade, weapon_yaw, left hand on the haft) an exposure. It begins and ends as Idle carries the axe."""
    frames, blade, yaw, hands = (list(v) for v in zip(*keys))
    return dict(source=take, kind=kind, strikes=[strike], cancel=len(frames), frames=frames, blade=blade, weapon_yaw=yaw, hands=hands, **fields)


HELD = dict(point=dict(LeftArm=(-60,.85), LeftForeArm=(16,.8)))       # his free arm in the stance: out before him, the fist up
CLIPS = {
    'Idle': dict(source=AXE+'idle', frames=breath(1,26,16), pendulum=True, loop=True, fps=12, cancel=0, blade=[REST]*16, bend=dict(Spine=10), **HELD),
    'Walk': dict(source=AXE+'walk forward', frames=[1,6,11,16,21,26,31,36], period=40, blade=[201,200,198,199,201,202,203,202], loop=True, cancel=0, bend=dict(Spine=10),
                 point=dict(LeftArm=(-52,.6), LeftForeArm=(-4,.6))),
    'Run': dict(source=AXE+'run forward', frames=[1,5,8,12,16,20], period=22, blade=[194,190,188,191,195,197], loop=True, cancel=0, bend=dict(Spine=16)),
    'Block': dict(BODY['Block'], source=AXE+'block idle', frames=[1,6,10,16,21,27], blade=[178,132,104,92,88,86], hands=[0,.3,1,1,1,1], slide=22, loop=False, fps=15, enter=True),
    'HitRecoil': dict(BODY['HitRecoil'], source=AXE+'react large gut', frames=[3,7,11,17,27,38], blade=[203,212,216,212,205,REST]),
    'Crouch': dict(BODY['Crouch'], frames=[1,14,28,43,55], period=64, blade=[192,191,190,191,192]),
    'Jump': dict(BODY['Jump'], blade=[REST,205,196,188,190,196,REST]),
    'BackStep': dict(BODY['BackStep'], blade=[REST,198,192,188,190,194,198,REST]),
    'Parry': dict(BODY['Parry'], blade=[REST,120,92,96,150,REST], hands=[0,1,1,1,.3,0], settle=True),
    'Roll': dict(BODY['Roll'], blade=[REST,196,186,182,180,184,190,196,REST],
                 ground=['foot','foot','natural','natural','body','body','foot','foot','foot']),
    **falls(blade=(REST,187), roll=(0,88), getup=dict(moves=['getUp','getUpFront'],wake=4), death=dict(dies=84), loser=dict(dies=28)),
    # The cry before he throws himself at Kage: folded over his belly, then chest and arms flung open.
    'PowerUp': dict(source=AXE+'taunt battlecry', moves=['breaker.cry'], kind='none', settle=True, enter=True, head='free',
                    frames=[1,5,8,12,16,19,27,38,49,56,64], blade=[REST,206,204,196,170,160,157,158,162,184,REST]),

    # ---- the blows ----
    # Both arms over his head, a hop onto the right foot, and the edge goes into the boards and stays there.
    'breaker.chop': blow('slash',7,STRING+'2',
        [(1,REST,0,0),(57,192,0,0),(62,170,0,.3),(66,146,0,.8),(69,128,0,1),(71,120,0,1),(72,112,0,1),(75,72,0,1),(78,8,0,1),(81,-30,0,1),
         (83,-34,0,1),(88,-35,0,1),(93,-34,0,1),(97,-26,0,1),(101,-4,0,.8),(106,40,0,.3),(112,120,0,0),(120,REST,0,0)],
        steps=[('Left',1,57,5),('Left',86,94,5)], slide=17., bite=[0,0,0,0,0,0,0,0,0,5,7,7,7,5,0,0,0,0]),
    # One arm, the whole length of it, level across.
    'breaker.cut': blow('slash',6,STRING+'3',
        [(1,REST,0,0),(8,193,0,0),(14,184,0,0),(19,180,8,0),(22,180,24,0),(25,176,90,0),(28,174,176,0),(30,174,188,0),(33,176,232,0),(37,180,262,0),(41,182,270,0),
         (71,190,330,0),(75,196,350,0),(79,REST,360,0)], blend=[10],
        roll=[0,30,110,180,180,180,180,180,180,200,230,320,350,360], haul=[(0,0)]*4+[(0,1),(0,3),(0,4),(0,4),(0,2)]+[(0,0)]*5),
    # Once round on his heel, level, and down onto the left knee with it.
    'breaker.high': blow('spin',8,CUT+'360 high',
        [(1,REST,0,0),(7,196,-6,0),(12,186,0,0),(16,182,20,0),(20,180,70,0),(23,180,140,0),(26,176,250,0),(29,172,380,0),(31,171,520,0),(33,172,542,0),(37,177,600,0),
         (42,184,640,0),(49,192,676,0),(58,197,700,0),(72,200,716,0),(93,REST,720,0)], steps=[('Right',57,71,6)],
        haul=[(0,0)]*4+[(0,2),(0,5),(0,8),(0,9),(0,9),(0,9),(0,6),(0,2)]+[(0,0)]*4,
        roll=[0,30,120,180,180,180,180,180,180,180,190,220,280,320,345,360]),
    # The same turn under the knee: he throws the leg back first.
    'breaker.low': blow('low',8,CUT+'360 low',
        [(1,REST,0,0),(7,196,-6,0),(11,184,0,0),(14,176,30,0),(17,172,90,0),(20,172,170,0),(23,176,270,0),(26,184,390,0),(29,185,520,0),(31,185,544,0),(34,184,596,0),
         (39,190,640,0),(47,194,684,0),(57,198,706,0),(74,REST,720,0)], steps=[('Left',56,69,6)],
        haul=[(0,0)]*6+[(0,0),(0,0),(0,1),(0,1),(0,0)]+[(0,0)]*4,
        roll=[0,30,100,160,180,180,180,180,180,180,190,220,280,330,360]),
    # Off the floor, bent back like a bow, and everything comes down at once.
    'breaker.leap': blow('slash',9,[(0,AXE+'idle',1),(6,VAULT,27),(33,VAULT,54),(63,VAULT,84),(90,VAULT,111)],
        [(0,REST,0,0),(3.5,198,0,0),(7,186,0,.4),(9,150,0,1),(11,128,0,1),(15,122,0,1),(19,128,0,1),(23,134,0,1),(26,118,0,1),(28,64,0,1),(30,2,0,1),(33,-26,0,1),(37,-30,0,1),
         (45,-30,0,1),(53,-26,0,1),(60,0,0,.8),(66,60,0,.2),(73,150,0,0),(81,190,0,0),(89,REST,0,0)],
        steps=[('Right',0,6,6)], slide=17., bite=[0]*11+[5,6,6,4]+[0]*5, ground=['foot','foot','foot']+['natural']*7+['foot']*10),
    # The sole of the near boot in the belly, and held there.
    'breaker.kick': blow('kick',6,CUT+'kick ver. 1',
        [(1,REST,0,0),(6,202,0,0),(10,204,0,0),(13,206,0,0),(16,206,0,0),(18,204,0,0),(20,200,0,0),(22,200,0,0),(26,201,0,0),(30,202,0,0),(35,202,0,0),(41,201,0,0),(49,REST,0,0)],
        limb=('RightFoot',.84)),
}

CHARACTER = dict(
    id='OrderBreaker', game='order_breaker', size=1.07*1.25, canvas=2.0, clips=CLIPS, played=TIMING, anchors=True,
    out='breaker-render', dest='Roster/OrderBreaker', manifest='order_breaker_anims.json',
    dress=('characters.order_breaker_parts','BreakerCostume'),
    paint=dict(PAINT, cloth=(33,33,37), lit=(74,77,83), fold=(16,16,19), guard=(104,108,113), lacquer=(22,23,26), bone=(223,215,193),
               skin=(82,69,62), skinlit=(112,95,84), crease=(36,29,27), rope=(206,195,166), ropedark=(126,113,90),
               wrap=(214,206,184), wrapdark=(134,126,108), haft=(48,40,37), steel=(98,103,110), edge=(222,218,204), mark=(232,199,102), white=(255,255,255)),
    head=dict(face='veil', offset=(0,-1,-.7)), portrait=(.08,-.005,.0),
    weapon=dict(model='great_axe', hilt=(4,0), tip=(64,-17)),
    throat=True, trunk=dict(rows=3,lace=8,waist=(8,7),chest=(13,10)),
    limbs=dict(boot='boot', thigh=7.4, shin=4.9, sleeve=6.3, forearm=5.3, hand='fist'),
    pads=dict(Hips=9.5, Spine1=10, Spine2=11.5, Head=9, RightLeg=6, LeftLeg=6, RightForeArm=5, LeftForeArm=5),
    lying=dict(Spine1=11, Spine2=12, Head=10))
