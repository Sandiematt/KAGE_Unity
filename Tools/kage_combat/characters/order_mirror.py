"""Mirror Guard. Sword and disc positions in rig mm, measured forward and up."""
from characters import breath
from characters.order_uniform import PAINT
from falls import falls
from moves_body import CLIPS as BODY, SHIELD

REST = -57
BASE = dict(front=18,back=18,reach=.966,flat=True)
READY = SHIELD+'block idle'
TIMING = dict(speed=1,walk=.02167,run=.07667,moves={
    'GetUp':[30,[]], 'Roll':[30,[]], 'backflip':[34,[]],
    'mirror.pair':[76,[[20,25],[44,49]]], 'mirror.bash':[44,[[16,21]]],
    'mirror.low':[56,[[24,29]]], 'mirror.dash':[64,[[28,33]]], 'mirror.spin':[72,[[32,37]]],
})


def drill(source,frames,strikes,blade,wrists,off_yaw,**fields):
    return dict(source=source,frames=frames,strikes=strikes,blade=blade,wrists=wrists,
                point=dict(LeftUpLeg=(-61,.96),RightUpLeg=(-107,.96),
                           LeftLeg=(-91,.96),RightLeg=(-100,.96)),
                stand=BASE.copy(),cancel=len(frames),off_yaw=off_yaw,**fields)


CLIPS = {
    'Idle': dict(source=SHIELD+'idle (4)',frames=breath(3,31,16),pendulum=True,loop=True,
                 fps=12,cancel=0,stand=BASE.copy(),blade=[REST]*16,bend=dict(Spine=-7),
                 point=dict(RightArm=(-125,.96),RightForeArm=(-32,.97),
                            LeftArm=(-42,.95),LeftForeArm=(36,.95))),
    'Walk': dict(BODY['Walk'],blade=[-44,-43,-41,-40,-41,-43,-44,-46,-47,-46,-45],
                 point=dict(LeftArm=(-52,.83),LeftForeArm=(33,.92))),
    'Run': dict(BODY['Run'],blade=[-32,-28,-23,-18,-19,-22,-26,-29],
                point=dict(LeftArm=(-52,.82),LeftForeArm=(31,.86))),
    'Block': dict(BODY['Block'],frames=[1,6,11,16,23,30],loop=False,fps=15,
                  blade=[-45,-30,-21,-15,-14,-14],point=dict(LeftArm=(-38,.9),LeftForeArm=(38,.95))),
    'HitRecoil': dict(BODY['HitRecoil'],source=SHIELD+'impact (3)',blade=[REST,-32,-6,4,-14,REST]),
    'Crouch': dict(BODY['Crouch'],frames=[1,14,28,43,55],period=64,blade=[-10,-6,-5,-7,-10]),
    'Jump': dict(BODY['Jump'],blade=[REST,-43,-27,-21,-22,-29,REST]),
    'BackStep': dict(BODY['BackStep'],blade=[REST,-29,-8,10,15,3,-21,REST]),
    'Parry': dict(BODY['Parry'],blade=[REST,43,81,63,13,REST],settle=True),
    'Roll': dict(BODY['Roll'],blade=[REST,-6,8,13,10,6,5,-12,REST],
                 ground=['foot','foot','natural','natural','body','body','foot','foot','foot']),
    **falls(blade=(REST,1),off_blade=(0,74),getup=dict(moves=['getUp','getUpFront'],wake=4),
            death=dict(dies=84),loser=dict(dies=28)),

    'mirror.bash': drill(SHIELD+'attack (4)',[1,6,10,14,19,20,21,26,32,40,48],[4],
        [REST,-67,-79,-86,-76,-71,-65,-57,-54,-55,REST],
        [(1,3,42,24,57),(10,-11,40,12,56),(14,-12,41,14,57),(19,-4,40,37,55),
         (21,-3,41,37,55),(32,4,44,23,53),(48,3,42,24,57)],
        [60,54,45,28,12,12,13,25,42,57,60],kind='palm',blow='off'),
    'mirror.pair': drill([(0,READY,1),(6,READY,7),(10,SHIELD+'slash',12),(21,SHIELD+'slash',23),
                          (25,SHIELD+'slash (3)',14),(48,SHIELD+'slash (3)',37)],
        [0,3,6,10,14,18,19,20,22,25,28,31,32,33,35,38,41,44,48],[5,11],
        [REST,-25,12,58,93,10,3,-4,-37,-66,-48,10,16,22,48,70,41,-9,REST],
        [(0,3,42,24,57),(10,0,60,19,57),(14,7,70,14,53),(18,37,56,7,49),(20,37,54,7,49),
         (25,2,38,17,53),(28,10,39,14,55),(31,38,47,4,51),(33,38,49,4,51),
         (38,19,61,10,53),(48,3,42,24,57)],
        [60,55,50,45,37,25,24,23,30,40,35,24,22,22,29,37,46,52,60],kind='slash'),
    'mirror.low': drill([(0,READY,3),(6,READY,9),(10,SHIELD+'slash (5)',10),(42,SHIELD+'slash (5)',42)],
        [0,3,6,10,14,17,20,21,22,25,29,33,37,42],[6],
        [REST,-48,-40,-26,-10,-4,-12,-15,-18,-22,-19,-24,-40,REST],
        [(0,3,42,24,57),(10,-5,33,27,55),(14,-11,29,28,52),(17,6,26,25,49),
         (20,36,26,19,48),(22,36,25,19,48),(29,12,31,23,51),(42,3,42,24,57)],
        [60,65,70,73,73,66,51,49,48,49,49,52,57,60],kind='slash',
        weapon_yaw=[0,48,85,121,143,81,0,0,0,-30,-46,-34,-13,0]),
    'mirror.dash': drill([(0,READY,3),(13,READY,16),(17,SHIELD+'attack (4)',11),(42,SHIELD+'attack (4)',36)],
        [0,3,6,9,13,17,20,24,25,26,28,30,33,36,39,42],[7],
        [REST,-39,-12,0,3,1,0,0,0,-1,-3,-6,-9,-18,-38,REST],
        [(0,3,42,24,57),(9,-8,48,30,62),(13,-14,50,32,62),(17,-12,51,28,59),
         (20,9,51,15,53),(24,41,51,3,46),(26,41,51,2,46),(33,24,45,11,45),(42,3,42,24,57)],
        [60,65,72,80,83,61,36,19,18,18,24,28,35,41,52,60],kind='thrust'),
    'mirror.spin': drill(SHIELD+'slash (4)',[4,8,12,16,20,24,27,30,34,35,36,38,40,42,45,48,52,56],[8],
        [REST,-39,-24,-8,2,5,2,1,3,0,-3,-6,-9,-17,-24,-31,-46,REST],
        [(4,3,42,24,57),(12,15,46,28,55),(20,-8,50,11,58),(24,-30,51,-13,55),
         (27,-25,53,-22,53),(30,2,54,-17,51),(34,40,55,-4,49),(36,40,54,-3,49),
         (42,13,48,11,52),(48,0,43,17,54),(56,3,42,24,57)],
        [60,48,25,-12,-55,-102,-128,-69,12,16,24,29,35,40,47,55,58,60],kind='slash',
        head_yaw=[2,12,43,99,159,215,265,314,350,357,360,365,367,367,365,362,362,362],
        weapon_yaw=[0,24,62,112,151,181,223,283,351,360,369,409,431,413,389,375,362,360]),
}
for clip in CLIPS.values():
    clip.setdefault('off_yaw',60)
    clip.setdefault('off_blade',[0]*len(clip['frames']))

CHARACTER = dict(
    id='OrderMirror',game='order_mirror',size=1.07,clips=CLIPS,played=TIMING,anchors=True,
    out='mirror-render',dest='Roster/OrderMirror',manifest='order_mirror_anims.json',
    dress=('characters.order_mirror_parts','MirrorCostume'),
    paint=dict(PAINT,cloth=(32,33,38),lit=(68,72,79),fold=(15,16,19),guard=(109,112,117),
               lacquer=(21,22,26),bone=(229,221,201),crimson=(128,126,120),wine=(40,40,44),
               rose=(222,216,198),white=(255,255,255),bronze=(77,48,35),copper=(163,111,73),mark=(240,201,66)),
    head=dict(face='veil',helmet='bowl',offset=(0,-1,-.7)),portrait=(.066,-.003,.008),
    weapon=dict(model='shortsword',hilt=(3.5,0),tip=(36,0)),two_hands=0,
    offhand=dict(model='mirror',hilt=(0,0),tip=(9,0)),
    throat=True,trunk=dict(rows=3,lace=8,waist=(7,6),chest=(8.6,7.4)),
    limbs=dict(boot='boot',thigh=4.5,shin=3.3,sleeve=3.9,forearm=3.1),
    pads=dict(Hips=8,Spine1=7,Spine2=8,Head=11,RightLeg=4,LeftLeg=4))
