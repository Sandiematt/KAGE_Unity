"""Fortress watch. One short sabre, one set of drawings for both temperaments."""
from characters import breath, level
from characters.order_uniform import PAINT
from falls import falls
from moves_body import CLIPS as BODY, SHIELD

STEP = 'Action Adventure Pack/'
LOW = SHIELD+'slash (5)'
WAIT = 'Agile/Sword Fight One'
REST = -18
TIMING = dict(speed=1, walk=.02167, run=.07667, moves={
    'GetUp':[30,[]], 'Roll':[30,[]], 'backflip':[34,[]], 'guard.brace':[36,[]],
    'guard.cross':[60,[[16,20],[36,40]]], 'guard.lunge':[48,[[20,25]]],
    'guard.low':[44,[[16,21]]], 'guard.boot':[36,[[16,20]]],
})

CLIPS = {
    'Idle': dict(BODY['Idle'],source=SHIELD+'idle (4)',frames=breath(1,31,16),pendulum=True,
                 blend=[],blade=[REST]*16,stand=dict(front=20,back=21,reach=.995,flat=True),
                 bend=dict(Spine=-3),point=dict(RightArm=(-56,.98),RightForeArm=(-13,.94),
                                                LeftArm=(-33,.87),LeftForeArm=(73,.9))),
    'Walk': dict(BODY['Walk'],source=STEP+'walking',frames=[1,5,9,13,17,21,25,29],period=31,
                 blade=[-18,-16,-14,-13,-15,-17,-20,-20],point=dict(RightForeArm=(-32,.8))),
    'Run': dict(BODY['Run'],source=STEP+'running',frames=[1,4,8,11,15,18],period=21,
                blade=[202,195,190,196,200,204],point=dict(RightArm=(-122,.75),RightForeArm=(-100,.8))),
    'Block': dict(BODY['Block'],moves=['guard.brace'],frames=[1,6,11,16,23,30],loop=False,fps=15,
                  blade=[29,53,73,77,76,75],point=dict(RightArm=(-55,.91),RightForeArm=(12,.94))),
    'Parry': dict(BODY['Parry'],blade=[22,77,64,52,13,REST],settle=True,
                  point=dict(RightArm=(-48,.92),RightForeArm=(9,.9))),
    'Crouch': dict(BODY['Crouch'],frames=[1,14,28,43,55],period=64,blade=[4,6,7,6,5],
                   point=dict(RightArm=(-62,.86),RightForeArm=(5,.92))),
    'Jump': dict(BODY['Jump'],blade=[REST,4,26,17,8,-8,REST]),
    'BackStep': dict(BODY['BackStep'],blade=[REST,3,21,29,23,8,-5,REST]),
    'Roll': dict(BODY['Roll'],blade=[REST,12,30,62,40,16,2,-7,REST],
                 ground=['foot','foot','natural','natural','body','body','foot','foot','foot']),
    'HitRecoil': dict(BODY['HitRecoil'],blade=[REST,10,21,16,-6,REST]),
    **{k:v for k,v in falls(blade=(REST,0),getup=dict(moves=['getUp','getUpFront'],wake=4),
                             death=dict(dies=84)).items() if k!='KnockOutLoser'},

    # The first cut falls across him. The second passes round the far side of his hip.
    'guard.cross': dict(source=SHIELD+'slash (2)',kind='slash',strikes=[4,9],cancel=15,
        frames=[5,11,15,18,22,23,26,30,34,38,39,40,41,42,43],
        blade=[REST,64,129,124,4,-11,-18,-14,3,12,18,23,21,0,REST],
        weapon_yaw=[0,0,0,0,0,0,72,132,96,0,-6,-36,-72,-44,0]),
    'guard.lunge': dict(source=SHIELD+'slash',kind='thrust',strikes=[5],cancel=12,
        frames=[2,7,11,14,16,19,20,22,27,34,40,45],blade=[REST,1,6,5,3,0,-2,-5,-12,-21,-24,REST],
        point=dict(RightArm=([-70,-114,-133,-140,-89,-24,-26,-30,-52,-89,-88,-74],.84),
                   RightForeArm=([-18,4,8,3,2,0,-2,-5,-12,-21,-24,-18],.91))),
    'guard.low': level(REST,dict(source=[(0,WAIT,52),(8,WAIT,65),(12,LOW,14),(22,LOW,24),(34,LOW,40)],
        kind='slash',strikes=[4],cancel=11,frames=[0,4,8,12,17,18,20,22,25,30,34],
        blade=[REST,168,179,191,-14,-22,-22,-13,-8,-3,REST],blend=[7,8,9])),
    'guard.boot': level(REST,dict(source=SHIELD+'kick',kind='kick',limb=('RightFoot',.84),
        strikes=[4],cancel=9,frames=[2,6,10,13,17,18,21,26,35],blade=[REST,18,154,174,191,193,190,176,REST])),
}

CHARACTER = dict(
    id='OrderGuard', game='order_guard', size=1.07, clips=CLIPS, played=TIMING,
    out='guard-render', dest='Roster/OrderGuard', manifest='order_guard_anims.json',
    dress=('characters.order_guard_parts','GuardCostume'),
    paint=dict(PAINT,cloth=(30,32,35),lit=(67,71,74),fold=(17,18,21),guard=(113,118,119),
               lacquer=(20,22,25),bone=(219,212,192),crimson=(114,114,108),wine=(42,44,47),
               rose=(213,209,193),mark=(232,199,102),white=(255,255,255)),
    head=dict(face='veil',offset=(0,-1,-.7)),
    weapon=dict(model='sabre',hilt=(3.6,0),tip=(32,0)),two_hands=0,
    throat=True,trunk=dict(rows=2,lace=8,waist=(8,6.8),chest=(10,7.9)),
    limbs=dict(boot='boot',thigh=5.15,shin=3.9,sleeve=4.6,forearm=3.6),
    pads=dict(Hips=9,Spine1=8,Spine2=8.8,Head=10,RightLeg=5,LeftLeg=5),
    portrait=(.052,-.004,.004))
