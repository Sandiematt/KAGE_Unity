"""Act III pole guard. The feet stay on their marks while he works the long lever."""
from characters import breath
from characters.order_uniform import PAINT
from falls import falls
from moves_body import CLIPS as BODY

AXE = 'Pro Melee Axe Pack/standing '
CUT = AXE+'melee attack '
STAB = 'Polearm/Bayonet Stab'
REST = 23
BASE = dict(front=17, back=17, reach=.962, flat=True)
TIMING = dict(speed=1, walk=.02167, run=.07667, moves={
    'GetUp':[30,[]], 'Roll':[30,[]], 'backflip':[34,[]],
    'halberd.thrust':[52,[[20,25]]], 'halberd.sweep':[60,[[24,30]]],
    'halberd.chop':[68,[[28,34]]], 'halberd.rise':[56,[[20,27]]],
    'halberd.butt':[40,[[16,21]]],
})


def drill(source, kind, strike, frames, blade, grip, **fields):
    return dict(source=source, kind=kind, strikes=[strike], cancel=len(frames),
                frames=frames, blade=blade, lever=grip, stand=BASE.copy(), **fields)


CLIPS = {
    'Idle': dict(source=AXE+'idle',frames=breath(1,26,16),pendulum=True,loop=True,fps=12,
                 cancel=0,blade=[REST]*16,stand=BASE.copy(),bend=dict(Spine=-6)),
    'Walk': dict(source=AXE+'walk forward',frames=[1,6,11,16,21,26,31,36],period=40,
                 blade=[23,21,19,21,23,24,25,24],loop=True,cancel=0),
    'Run': dict(source=AXE+'run forward',frames=[1,5,8,12,16,20],period=22,
                blade=[9,13,11,8,11,10],loop=True,cancel=0),
    'Block': dict(BODY['Block'],source=AXE+'block idle',frames=[1,6,10,16,21,27],
                  blade=[33,53,67,72,71,70],loop=False,fps=15),
    'HitRecoil': dict(BODY['HitRecoil'],source=AXE+'react large gut',frames=[3,7,11,17,27,38],
                      blade=[REST,7,-12,-13,4,REST]),
    'Crouch': dict(BODY['Crouch'],frames=[1,14,28,43,55],period=64,blade=[15,14,13,14,15]),
    'Jump': dict(BODY['Jump'],blade=[REST,44,34,15,3,8,REST]),
    'BackStep': dict(BODY['BackStep'],blade=[REST,28,37,32,30,27,24,REST]),
    'Parry': dict(BODY['Parry'],blade=[REST,54,78,74,50,REST],settle=True),
    'Roll': dict(BODY['Roll'],blade=[REST,15,5,4,6,5,6,12,REST],
                 ground=['foot','foot','natural','natural','body','body','foot','foot','foot']),
    **falls(blade=(REST,3),getup=dict(moves=['getUp','getUpFront'],wake=4),
            death=dict(dies=84),loser=dict(dies=28)),

    # (source time, forward mm, height mm) of the rear fist. The front fist slides on the shaft.
    'halberd.thrust': drill(STAB,'thrust',5,
        [12,15,18,21,25,32,35,39,41,44,48,52,56],
        [REST,9,3,1,0,0,0,0,-3,1,8,17,REST],
        [(12,-6,44),(21,-18,49),(25,-14,48),(32,25,49),(39,25,49),(44,12,45),(56,-6,44)]),
    'halberd.sweep': drill(CUT+'horizontal','slash',6,
        [7,11,15,18,20,24,29,30,31,34,38,42,49,56,64],
        [REST,10,5,2,1,0,0,0,0,1,6,9,13,17,REST],
        [(7,-6,44),(18,-16,51),(24,-9,51),(29,18,47),(31,18,47),(38,2,44),(64,-6,44)],
        weapon_yaw=[0,51,113,132,128,84,13,-3,-17,-66,-84,-56,-31,-8,0]),
    'halberd.chop': drill(CUT+'downward','slash',7,
        [5,9,12,15,17,19,22,25,26,27,29,31,34,39,45,51,58],
        [REST,61,99,125,134,134,85,9,1,-7,-17,-19,-18,-9,2,13,REST],
        [(5,-6,44),(12,5,71),(19,-2,84),(22,12,78),(25,19,54),(27,19,51),
         (31,15,43),(39,7,39),(58,-6,44)]),
    'halberd.rise': drill([(0,CUT+'downward',24),(9,CUT+'downward',33),
                             (13,CUT+'backhand',25),(26,CUT+'backhand',38),(42,CUT+'backhand',55)],
        'slash',5,[0,4,9,13,16,19,20,21,23,25,28,33,37,42],
        [REST,1,-10,-12,2,49,56,63,74,78,70,51,34,REST],
        [(0,-6,44),(9,-9,32),(13,-12,31),(16,1,35),(19,14,54),(21,14,60),
         (25,5,67),(33,1,57),(42,-6,44)],settle=False,
        stance_yaw=[50,33,14,23,-14,-50,-63,-75,-86,-81,-60,-13,26,50],
        chest_yaw=[43,25,8,37,-20,-70,-82,-90,-96,-92,-67,-28,19,43]),
    'halberd.butt': drill(STAB,'palm',4,[12,16,20,24,32,35,39,43,50,56],
        [REST,12,4,0,0,0,0,5,13,REST],
        [(12,-6,44),(20,-3,46),(24,2,46),(32,29,46),(39,29,46),(43,13,45),(56,-6,44)],
        weapon_yaw=[0,64,143,179,180,180,180,132,54,0],ferrule=True),
}

CHARACTER = dict(
    id='OrderHalberdier',game='order_halberdier',size=1.07*1.12,canvas=1.9,clips=CLIPS,
    played=TIMING,out='halberdier-render',dest='Roster/OrderHalberdier',
    manifest='order_halberdier_anims.json',dress=('characters.order_halberdier_parts','PikeCostume'),
    paint=dict(PAINT,cloth=(32,34,38),lit=(75,78,84),fold=(15,16,19),guard=(119,123,126),
               lacquer=(20,22,24),bone=(223,215,193),crimson=(196,193,179),wine=(47,46,45),
               rose=(214,209,193),mark=(232,199,102),white=(255,255,255)),
    head=dict(face='veil',offset=(0,-1,-.7)),portrait=(.076,-.005,.01),
    weapon=dict(model='halberd',hilt=(4,0),tip=(103,0),hold=(12,24)),two_hands=150,
    throat=True,trunk=dict(rows=3,lace=8,waist=(7.4,6.1),chest=(9.4,7.5)),
    limbs=dict(boot='boot',thigh=4.95,shin=3.5,sleeve=4.2,forearm=3.4),
    pads=dict(Hips=9,Spine1=8,Spine2=8.8,Head=10,RightLeg=5,LeftLeg=5))
