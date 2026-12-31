"""The Vowed Pair. One set of sheets, the sleeve knot follows either elbow in game."""
from characters import breath
from characters.order_uniform import PAINT
from falls import falls
from moves_body import CLIPS as BODY, SHIELD

READY, STEP = 'Agile/Sword Fight One', 'Agile/Thrust Slash'
CUT, LOW = SHIELD+'slash', SHIELD+'slash (5)'
REST = -51
BASE = dict(front=15,back=15,reach=.986,flat=True)
TIMING = dict(speed=1,walk=.02167,run=.07667,moves={
    'GetUp':[30,[]], 'Roll':[30,[]], 'backflip':[34,[]],
    'mute.cut':[40,[[16,21]]], 'mute.low':[48,[[20,25]]], 'mute.cross':[56,[[24,29]]],
})


def stroke(source,frames,hit,blade,hand,**fields):
    return dict(source=source,kind='slash',frames=frames,strikes=[hit],blade=blade,
                cancel=len(frames),stand=BASE.copy(),wrist=hand,**fields)


CLIPS = {
    'Idle': dict(source=SHIELD+'idle (4)',frames=breath(3,31,16),pendulum=True,loop=True,
                 fps=12,cancel=0,stand=BASE.copy(),blade=[REST]*16,bend=dict(Spine=-7),
                 point=dict(RightArm=(-114,.96),RightForeArm=(-19,.97),
                            LeftArm=(-45,.93),LeftForeArm=(58,.95))),
    'Walk': dict(BODY['Walk'],blade=[-39,-38,-36,-34,-35,-36,-37,-40,-41,-41,-40],
                 point=dict(RightArm=(-100,.75),RightForeArm=(-36,.8))),
    'Run': dict(BODY['Run'],blade=[-24,-21,-18,-15,-17,-20,-22,-25]),
    'Block': dict(BODY['Block'],frames=[1,6,11,16,23,30],loop=False,fps=15,
                  blade=[-14,21,50,66,67,67],point=dict(RightArm=(-52,.89),RightForeArm=(19,.95))),
    'HitRecoil': dict(BODY['HitRecoil'],blade=[REST,-32,-6,4,-14,REST]),
    'Crouch': dict(BODY['Crouch'],frames=[1,14,28,43,55],period=64,blade=[-10,-6,-5,-7,-10]),
    'Jump': dict(source=SHIELD+'slash (4)',frames=[22,26,28,31,35,39,46],cancel=1,settle=True,
                 ground='body',blade=[REST,-43,-27,-21,-22,-29,REST],
                 weapon_yaw=[0,88,151,177,156,78,0]),
    'BackStep': dict(BODY['BackStep'],blade=[REST,-29,-8,10,15,3,-21,REST]),
    'Parry': dict(BODY['Parry'],blade=[-14,43,81,63,13,REST],settle=True),
    'Roll': dict(BODY['Roll'],blade=[REST,-6,8,13,10,6,5,-12,REST],
                 ground=['foot','foot','natural','natural','body','body','foot','foot','foot']),
    **falls(blade=(REST,1),getup=dict(moves=['getUp','getUpFront'],wake=4),
            death=dict(dies=84),loser=dict(dies=28)),

    # Keys in take time, forward and up in rig mm. The leading hand and trunk keep the take's turns.
    'mute.cut': stroke([(0,READY,52),(4,READY,60),(8,CUT,15),(18,CUT,25),(30,CUT,43)],
        [0,2,4,8,12,13,15,18,24,30],4,[REST,-12,32,89,9,0,-9,-19,-34,REST],
        [(0,7,46),(4,3,54),(8,4,66),(12,37,57),(15,37,55),(18,23,47),(30,7,46)]),
    'mute.low': stroke([(0,READY,52),(8,READY,65),(12,LOW,13),(23,LOW,24),(39,LOW,41)],
        [0,4,8,12,15,18,19,20,23,27,33,39],5,[REST,-37,-19,-6,1,-12,-15,-18,-23,-17,-26,REST],
        [(0,7,46),(8,-9,39),(12,-10,31),(15,9,26),(18,36,26),(20,36,25),(27,17,27),(39,7,46)],
        weapon_yaw=[0,43,102,128,76,0,0,0,-36,-51,-19,0]),
    'mute.cross': stroke([(0,READY,49),(8,READY,63),(12,STEP,12),(31,STEP,31),(48,STEP,53)],
        [0,4,8,12,15,17,20,21,22,25,29,35,41,48],6,
        [REST,-56,-69,-82,-75,-37,21,27,33,55,69,47,1,REST],
        [(0,7,46),(8,-8,44),(15,-11,40),(17,5,39),(20,40,44),(22,40,46),
         (29,21,64),(35,8,59),(48,7,46)]),
}

CHARACTER = dict(
    id='OrderMute',game='order_mute',size=1.07,clips=CLIPS,played=TIMING,anchors=True,
    out='mute-render',dest='Roster/OrderMute',manifest='order_mute_anims.json',
    dress=('characters.order_mute_parts','VowCostume'),
    paint=dict(PAINT,cloth=(32,33,38),lit=(70,74,80),fold=(14,15,18),guard=(109,112,117),
               lacquer=(21,22,26),bone=(229,221,201),crimson=(128,126,120),wine=(40,40,44),
               rose=(222,216,198),white=(255,255,255)),
    head=dict(face='wrapped',offset=(0,-1,-.7)),portrait=(.066,-.003,.008),
    weapon=dict(model='shortsword',hilt=(3.5,0),tip=(36,0)),two_hands=0,
    throat=True,trunk=dict(rows=2,lace=8,waist=(6.7,5.7),chest=(8.3,6.9)),
    limbs=dict(boot='boot',thigh=4.2,shin=3.05,sleeve=3.7,forearm=2.95),
    pads=dict(Hips=8,Spine1=7,Spine2=8,Head=10,RightLeg=4,LeftLeg=4))
