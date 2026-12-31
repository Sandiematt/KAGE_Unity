"""Lamp Caster. Hips, ankles and the crook are led by plans in rig mm (order_lamp_parts.py); the takes give trunk, head and weight."""
from characters import breath
from characters.order_uniform import PAINT
from falls import falls
from moves_body import CLIPS as BODY, CROUCH, SHIELD

ADVENTURE, MAGIC, HANDS = 'Action Adventure Pack/', 'Pro Magic Pack/', 'Unarmed/'
SOLE = 6.17
IDLE = MAGIC+'standing idle'
# How the keeper stands, and what every move comes out of and goes back into: upright, both fists on the crook, its iron foot on the deck.
HIPS = (-1,44.5)
FOOT_R, FOOT_L = (-13,SOLE,0), (11,SOLE,0)
POLE = (28,53,91)
ON = (5,-13,1)
YAW, CHEST = 40, 32
BEND = dict(Spine=4,Neck=4)


def at(t, place, *share):
    return (t,*place,*(share or (1,)))


def rest(t0, t1):
    """The tracks of the stance, still from one time to another."""
    return dict(hips=[at(t0,HIPS),at(t1,HIPS)],footR=[at(t0,FOOT_R),at(t1,FOOT_R)],footL=[at(t0,FOOT_L),at(t1,FOOT_L)],pole=[(t0,*POLE,0),(t1,*POLE,0)],on=[(t0,*ON),(t1,*ON)],
                elbows=[(t0,-.5,-1)],flare=[(t0,1),(t1,1)])


def move(kind, frames, end, **fields):
    """A clip that begins and ends in the stance, `end` its length: what the fields do not lead stays where it is."""
    plan = dict(rest(0,end),**fields.pop('plan'))
    return dict(dict(kind=kind,frames=frames,cancel=len(frames)-2,ground='natural',planted=True,head_yaw=2,nod=4,plan=plan),**fields)


TIMING = dict(speed=1,walk=.02167,run=.07667,moves={
    'GetUp':[30,[]], 'Roll':[30,[]], 'backflip':[34,[]],
    'lamp.tongue':[84,[]], 'lamp.lob':[80,[]], 'lamp.ring':[62,[[18,23]]], 'lamp.sweep':[66,[[26,31]]],
    'lamp.inside':[88,[[16,20],[34,38],[56,60]]], 'lamp.butt':[42,[[16,20]]],
})
STANDS = {'Idle':(YAW,CHEST,2),'Walk':(12,14,2),'Run':(8,8,2),'Block':(YAW,CHEST,4)}

CLIPS = {
    'Idle': dict(source=IDLE,frames=breath(1,14,16),pendulum=True,loop=True,fps=12,cancel=0,ground='natural',calm=.5,stance_yaw=YAW,chest_yaw=CHEST,head_yaw=2,nod=4,bend=BEND,
                 plan=dict(rest(1,14),hips=[at(1,HIPS),(14,HIPS[0],HIPS[1]-1.1,1)])),
    'Walk': dict({k:v for k,v in BODY['Walk'].items() if k!='blade'},source=MAGIC+'Standing Walk Forward',frames=[1,5,9,13,17,21,25,29,33],period=35,stance_yaw=12,chest_yaw=14,head_yaw=2,nod=4,bend=dict(Spine=4,Neck=2),
                 plan=dict(period=35,elbows=[(0,-.5,-1)],pole=[(1,22,57,88,0),(9,24,58.5,85,0),(18,22,57,88,0),(27,24,58.5,85,0)],on=[(1,*ON)],flare=[(1,1),(9,.9),(18,1),(27,.9)])),
    'Run': dict({k:v for k,v in BODY['Run'].items() if k!='blade'},source=MAGIC+'Standing Run Forward',frames=[1,4,7,10,13,16,19,22],period=23,stance_yaw=8,chest_yaw=8,head_yaw=2,nod=4,bend=dict(Spine=12,Neck=-4),
                plan=dict(period=23,elbows=[(0,-.6,-1)],pole=[(1,20,55,66,0),(7,22,57,62,0),(13,20,55,66,0),(19,22,57,62,0)],on=[(1,3,-15,1)],flare=[(1,1.15)])),
    # The haft upright before the face, both arms behind it.
    'Block': dict(source=MAGIC+'Standing Block Idle',frames=[1,4,8,12,18,26],fps=15,stance_yaw=YAW,chest_yaw=CHEST,head_yaw=4,nod=8,bend=dict(Spine=[4,4,4,6,6,6],Neck=2),ground='natural',
                  plan=dict(rest(1,26),hips=[at(1,HIPS),(8,-6,40,1),(26,-6,39.6,1)],pole=[(1,*POLE,0),(8,27,61,99,0),(26,26.6,60.6,99,0)],on=[(1,*ON),(8,9,-20,1)])),
    'HitRecoil': dict(source=MAGIC+'Standing React Small From Front',frames=[6,9,12,15,20,28],settle=True,ground='natural',stance_yaw=YAW,chest_yaw=[32,42,48,44,38,32],head_yaw=[2,12,18,12,6,2],nod=[4,-12,-18,-8,0,4],
                      bend=dict(Spine=[2,-12,-16,-8,2,4],Neck=2),
                      plan=dict(rest(6,28),hips=[at(6,HIPS),(11,-7,42,1),(16,-8,41,1),at(28,HIPS)],pole=[(6,*POLE,0),(10,18,58,104,0),(15,14,56,108,0),(21,20,54,94,0),(28,*POLE,0)],
                                flare=[(6,1),(9,.45),(14,.6),(20,1.25),(28,1)])),
    'Crouch': dict(source=MAGIC+'Crouch Idle',frames=[1,11,21,31,41],period=42,loop=True,fps=12,cancel=0,calm=.25,ground='natural',stance_yaw=YAW,chest_yaw=CHEST,head_yaw=2,nod=0,bend=dict(Spine=2,Neck=4),
                   plan=dict(period=42,hips=[(1,-6,27,1),(21,-6,26.2,1)],footR=[(1,-19,10.5,22,1)],footL=[(1,13,SOLE,0,1)],elbows=[(1,-.5,-1)],pole=[(1,24,52.6,90,0)],on=[(1,-6,-24,1)],flare=[(1,1)])),
    'Jump': dict(source=[(0,CROUCH,3),(3,ADVENTURE+'jumping up',16),(9,ADVENTURE+'falling idle',4),(17,ADVENTURE+'falling idle',12),(25,ADVENTURE+'hard landing',12)],
                 frames=[0,2,5,9,14,20,25],cancel=1,settle=True,ground='natural',stance_yaw=20,chest_yaw=14,head_yaw=2,nod=4,bend=dict(Spine=[8,2,2,4,6,4,2],Neck=2),
                 plan=dict(hips=[(0,-3,32,1),(3,0,44,1),(9,0,47,1),(18,0,46,1),(25,-3,32,1)],elbows=[(0,-.5,-1)],
                           footR=[(0,*FOOT_R,1),(3,-13,9,40,1),(9,-12,18,38,1),(18,-13,14,26,1),(25,*FOOT_R,1)],footL=[(0,*FOOT_L,1),(3,4,14,26,1),(9,9,22,14,1),(18,10,15,6,1),(25,*FOOT_L,1)],
                           pole=[(0,23,53,90,0),(3,24,66,80,0),(9,24,70,78,0),(18,24,68,84,0),(25,23,54,90,0)],on=[(0,*ON)],flare=[(0,1),(5,.8),(16,1.2),(25,1)])),
    # A hop back behind the crook.
    'BackStep': dict(moves=['backflip'],source=MAGIC+'Standing React Large From Front',frames=[1,4,7,10,14,19,25,32],cancel=7,settle=True,ground='natural',stance_yaw=YAW,chest_yaw=CHEST,head_yaw=2,nod=4,bend=dict(Spine=[4,8,4,0,0,4,6,4],Neck=2),
                     plan=dict(rest(1,32),hips=[at(1,HIPS),(5,0,36,1),(10,-2,44,1),(15,-4,44,1),(20,-5,37,1),at(32,HIPS)],
                               footR=[at(1,FOOT_R),at(6,FOOT_R),(10,-9,14,34,1),(15,-16,12,14,1),at(20,FOOT_R),at(32,FOOT_R)],footL=[at(1,FOOT_L),at(6,FOOT_L),(10,10,10,24,1),(15,14,13,-12,1),at(21,FOOT_L),at(32,FOOT_L)],
                               pole=[(1,*POLE,0),(5,24,55,84,0),(12,24,64,74,0),(20,24,56,84,0),(32,*POLE,0)],flare=[(1,1),(10,1.2),(20,.8),(32,1)])),
    # The foot of the haft knocks it aside.
    'Parry': dict(source=SHIELD+'block',frames=[1,4,7,11,15,20],settle=True,ground='natural',stance_yaw=[40,32,24,24,32,40],chest_yaw=[32,16,6,8,20,32],head_yaw=2,nod=4,bend=dict(Spine=[4,6,6,6,4,4],Neck=2),
                  plan=dict(rest(1,20),hips=[at(1,HIPS),(6,3,42,1),at(20,HIPS)],pole=[(1,*POLE,0),(4,20,58,112,0),(7,28,60,132,0),(11,28,61,128,0),(20,*POLE,0)],on=[(1,*ON),(6,8,-18,1),(20,*ON)],flare=[(1,1),(7,1.3),(20,1)])),
    # No roll in that habit: down behind the crook, and a long low glide.
    'Roll': dict(moves=['roll'],source=SHIELD+'run',frames=[2,5,7,10,13,15,18,21,24],cancel=7,settle=True,stance_yaw=[24,12,8,8,8,8,12,24,40],chest_yaw=[20,10,6,6,6,6,10,20,32],head_yaw=2,nod=[4,4,6,8,8,8,6,4,4],
                 bend=dict(Spine=[8,22,32,36,36,36,28,16,4],Spine1=[0,4,8,8,8,8,6,2,0],Neck=[0,-10,-18,-20,-20,-20,-14,-4,4]),sink=[(2,4),(7,13),(17,13),(22,6),(24,2)],
                 plan=dict(elbows=[(0,-.6,-1)],pole=[(2,22,54,70,0),(7,18,33,26,0),(17,18,32,24,0),(21,23,52,70,0),(24,*POLE,0)],on=[(2,2,-14,1),(7,-4,14,1),(17,-4,14,1),(24,*ON)],flare=[(2,1),(8,1.25),(18,1.2),(24,1)])),
    **falls(blade=(91,4),rolls=(0,78),burns=(1,.55),getup=dict(moves=['getUp','getUpFront'],wake=4),death=dict(dies=84),loser=dict(dies=28)),

    # ---- fire. No hit of its own is in these two: the game lays the fire where the drawing sends it, two frames of the move to each frame here
    # Up and back, a breath with the lamp blazing, and down with it on the deck. The fire runs from there.
    'lamp.tongue': move('slash',[3*k for k in range(14)],42,strikes=[6],cancel=11,canvas=1.85,
        source=[(0,IDLE,1),(7,MAGIC+'Standing 1H Magic Attack 02',9),(15,MAGIC+'Standing 1H Magic Attack 02',12),(20,MAGIC+'Standing 1H Magic Attack 02',21),(28,MAGIC+'Standing 1H Magic Attack 02',30),(42,IDLE,1)],
        stance_yaw=[40,46,54,58,58,40,18,12,12,16,24,32,38,40],chest_yaw=[32,44,58,64,62,36,8,4,4,8,18,26,30,32],nod=[4,0,-4,-4,-2,6,10,10,8,6,4,4,4,4],
        bend=dict(Spine=[4,-2,-8,-10,-8,12,30,34,32,24,14,8,4,4],Neck=[4,2,2,2,2,-4,-12,-14,-12,-6,0,2,4,4]),
        plan=dict(hips=[at(0,HIPS),(6,-6,43,1),(14,-7,42,1),(17,-1,40,1),(20,5,33,1),(27,6,32,1),(34,1,41,1),at(42,HIPS)],
                  footL=[at(0,FOOT_L),at(14,FOOT_L),(16.5,18,11,-8,1),(19,25,SOLE,0,1),(30,25,SOLE,0,1),(34,18,10,-4,1),at(38,FOOT_L),at(42,FOOT_L)],
                  pole=[(0,*POLE,0),(5,16,65,108,0),(9,9,70,122,0),(15,7,71,127,0),(17.5,22,66,78,0),(20,34,41,-2,0),(27,33,41,-3,0),(33,27,54,44,0),(42,*POLE,0)],
                  on=[(0,*ON),(6,6,-16,1),(15,6,-16,1),(20,-10,9,1),(27,-10,9,1),(34,0,-12,1),(42,*ON)],
                  roll=[(0,0),(1,5),(7,170),(15,180),(19.8,0),(42,0)],
                  flare=[(0,1),(4,.7),(8,2.1),(15,2.4),(19.5,2.4),(22,1.8),(24.5,.9),(29,.5),(36,.8),(42,1)],fling=[(0,0),(15.5,0),(18,.7),(19.6,.2),(21,0),(42,0)])),
    # Back over the shoulder, and the ball goes off the end of it.
    'lamp.lob': move('slash',[3*k for k in range(7)]+[20,22,24,27,31,35],40,strikes=[7],cancel=11,
        source=[(0,IDLE,1),(6,MAGIC+'Standing 2H Magic Attack 01',21),(15,MAGIC+'Standing 2H Magic Attack 01',30),(20,MAGIC+'Standing 2H Magic Attack 01',39),(27,MAGIC+'Standing 2H Magic Attack 01',46),(40,IDLE,1)],
        stance_yaw=[40,46,52,56,56,54,34,20,14,14,20,30,38],chest_yaw=[32,46,60,66,66,60,30,10,2,2,12,24,30],nod=[4,-2,-8,-12,-14,-12,-6,-4,2,6,6,4,4],
        bend=dict(Spine=[4,-4,-12,-16,-17,-14,-4,6,16,20,14,8,4],Neck=[4,2,2,0,0,2,2,0,-4,-6,0,2,4]),
        plan=dict(hips=[at(0,HIPS),(6,-7,41,1),(15,-8,39,1),(20,1,45,1),(24,6,41,1),(31,2,43,1),at(40,HIPS)],
                  footL=[at(0,FOOT_L),at(14.5,FOOT_L),(17,17,11,-8,1),(19.5,23,SOLE,0,1),(29,23,SOLE,0,1),(33,17,10,-4,1),at(37,FOOT_L),at(40,FOOT_L)],
                  pole=[(0,*POLE,0),(5,12,63,124,0),(9,5,66,146,0),(15,4,66,150,0),(18,12,72,108,0),(20,20,74,62,0),(23,30,60,14,0),(26,30,55,6,0),(32,26,55,58,0),(40,*POLE,0)],
                  on=[(0,*ON),(6,7,-14,1),(15,7,-14,1),(20,5,-14,1),(25,-4,-20,1),(40,*ON)],
                  roll=[(0,0),(1,5),(6,170),(15,180),(22,170),(29,0),(40,0)],
                  flare=[(0,1),(4,.7),(8,2.),(16,2.5),(19.4,2.4),(20.4,.5),(28,.55),(35,.85),(40,1)],fling=[(0,0),(15,0),(18,.75),(20,.95),(23,.7),(27,.1),(30,0),(40,0)])),

    # ---- blows
    # Up, and the iron foot on the stones with the whole weight behind it. The fire comes off the floor.
    'lamp.ring': move('slash',[0,2,4,6,7.8,9,10.8,13,16,20,25],31,strikes=[5],cancel=8,
        source=[(0,IDLE,1),(4,MAGIC+'Standing 2H Magic Area Attack 02',46),(7,MAGIC+'Standing 2H Magic Area Attack 02',50),(9,MAGIC+'Standing 2H Magic Area Attack 01',37),(15,MAGIC+'Standing 2H Magic Area Attack 01',42),(31,IDLE,1)],
        stance_yaw=[40,36,32,28,26,24,24,26,30,36,40],chest_yaw=[32,30,28,24,20,16,16,20,24,30,32],nod=[4,-4,-8,-6,2,10,12,10,6,4,4],
        bend=dict(Spine=[4,-4,-8,-6,8,20,24,20,14,8,4],Neck=[4,2,2,2,-2,-6,-8,-6,-2,2,4]),
        plan=dict(blow='foot',hips=[at(0,HIPS),(4,-1,46,1),(6.5,0,46,1),(9,2,35,1),(14,2,34,1),(21,0,40,1),at(31,HIPS)],
                  pole=[(0,*POLE,0),(3.5,27,72,94,0),(6.5,30,74,95,0),(9,42,54.6,91,0),(14,42,54.6,91,0),(20,33,56,91,0),(26,*POLE,0),(31,*POLE,0)],
                  on=[(0,*ON),(6,3,-15,1),(9,4,-11,1),(14,4,-11,1),(31,*ON)],flare=[(0,1),(1.5,1.7),(6,2.5),(8.6,2.6),(10,1.5),(14,.5),(24,.8),(31,1)])),
    # Behind, and right round past the camera at the height of the belt.
    'lamp.sweep': move('slash',[0,2.5,5,7.5,10,12,13,14.8,17,20,24,29],33,strikes=[6],cancel=9,
        source=[(0,IDLE,1),(5,MAGIC+'Standing 2H Magic Attack 02',20),(10,MAGIC+'Standing 2H Magic Attack 02',28),(13,MAGIC+'Standing 2H Magic Attack 02',39),(17,MAGIC+'Standing 2H Magic Attack 02',46),(33,IDLE,1)],
        stance_yaw=[40,52,66,74,70,44,24,8,2,10,24,36],chest_yaw=[32,56,84,98,92,44,14,-10,-18,-4,14,28],nod=4,
        bend=dict(Spine=[4,2,2,4,8,14,16,16,14,10,8,4],Neck=[4,2,2,2,0,-4,-4,-4,-2,0,2,4]),
        plan=dict(hips=[at(0,HIPS),(6,-6,40,1),(10,-6,39,1),(13,3,38,1),(18,4,38,1),(25,1,42,1),at(33,HIPS)],
                  footL=[at(0,FOOT_L),at(9.5,FOOT_L),(11.2,17,10,-6,1),(12.6,21,SOLE,0,1),(22,21,SOLE,0,1),(25,16,9,-3,1),at(28,FOOT_L),at(33,FOOT_L)],
                  pole=[(0,*POLE,0),(3,16,57,66,60),(6,2,56,24,140),(8,-3,55,10,168),(10,-3,54,6,165),(11.7,8,52,4,95),(13,20,50,3,22),(14.4,21,50,3,-8),(16,16,51,6,-48),(20,16,54,32,-62),(25,21,54,72,-30),(30,*POLE,0),(33,*POLE,0)],
                  on=[(0,*ON),(6,-6,13,1),(17,-6,13,1),(25,2,-12,.6),(30,*ON),(33,*ON)],elbows=[(0,-.5,-1)],
                  flare=[(0,1),(5,1.6),(10,1.7),(13,1.9),(17,1.4),(24,.8),(33,1)],fling=[(0,0),(9,.1),(11.5,.75),(14.5,.85),(18,.45),(23,0),(33,0)])),
    # The other end of it: the chest, the chin, the toes.
    'lamp.inside': move('thrust',[0,2.5,5,7,8,9.6,12,14.6,17,18.6,21.5,24.5,27,28,29.6,33,37,41],44,strikes=[4,8,13],cancel=16,
        source=[(0,IDLE,1),(5,MAGIC+'Standing 1H Magic Attack 01',16),(8,MAGIC+'Standing 1H Magic Attack 01',28),(12,MAGIC+'Standing 1H Magic Attack 03',18),(17,MAGIC+'Standing 1H Magic Attack 03',30),(24,MAGIC+'Standing 2H Magic Area Attack 01',30),
                (28,MAGIC+'Standing 2H Magic Area Attack 01',38),(33,MAGIC+'Standing 2H Magic Area Attack 01',42),(44,IDLE,1)],
        stance_yaw=[40,44,46,34,20,18,28,38,24,18,22,28,24,22,22,28,34,40],chest_yaw=[32,44,50,30,8,4,24,42,16,8,18,28,20,14,14,22,28,32],nod=[4,4,4,4,4,4,6,4,-4,-8,-8,-6,4,12,12,8,4,4],
        bend=dict(Spine=[4,2,2,8,14,14,16,18,4,-4,-6,-4,10,22,24,16,8,4],Neck=[4,2,2,0,-2,-2,-4,-4,2,4,4,2,-2,-8,-8,-4,2,4]),
        plan=dict(blow='foot',hips=[at(0,HIPS),(5,-4,43,1),(8,4,41,1),(12,2,38,1),(14.6,1,36,1),(17,5,43,1),(20,5,44,1),(25,3,45,1),(28,11,36,1),(31,11,35.4,1),(37,4,41,1),at(44,HIPS)],
                  footL=[at(0,FOOT_L),at(5,FOOT_L),(6.6,16,9,-6,1),(7.8,19,SOLE,0,1),(24,19,SOLE,0,1),(26.2,25,11,-6,1),(27.8,29,SOLE,0,1),(34,29,SOLE,0,1),(37,18,10,-4,1),at(40,FOOT_L),at(44,FOOT_L)],
                  pole=[(0,*POLE,0),(3,13,58,136,0),(5,6,56,164,0),(8,20,56,174,0),(10,20,56,173,0),(12.5,14,53,150,0),(14.6,12,51,138,0),(17,20,55,180,0),(18.4,20,59,194,0),(20,20,62,200,0),(23,24,70,130,0),(25.5,30,74,97,0),(28,51,54.6,91,0),(31,51,54.6,91,0),(37,36,57,91,0),(41,*POLE,0),(44,*POLE,0)],
                  roll=[(0,0),(2,20),(5,170),(20,180),(25,10),(27,0),(44,0)],
                  on=[(0,*ON),(5,6,-14,1),(8,6,-14,1),(20,6,-14,1),(26,3,-15,1),(31,3,-13,1),(41,*ON),(44,*ON)],elbows=[(0,-.5,-1)],
                  flare=[(0,1),(5,.8),(14,.8),(24,1.2),(30,.7),(44,1)])),
    'lamp.butt': move('thrust',[0,2.5,5,7,8,9.6,12,15,18],21,strikes=[4],cancel=7,
        source=[(0,IDLE,1),(5,MAGIC+'Standing 1H Magic Attack 01',16),(8,MAGIC+'Standing 1H Magic Attack 01',28),(12,MAGIC+'Standing 1H Magic Attack 01',34),(21,IDLE,1)],
        stance_yaw=[40,44,46,34,20,18,24,32,38],chest_yaw=[32,44,50,30,8,4,12,24,30],nod=4,bend=dict(Spine=[4,2,2,8,14,14,10,6,4],Neck=[4,2,2,0,-2,-2,0,2,4]),
        plan=dict(blow='foot',hips=[at(0,HIPS),(5,-4,43,1),(8,4,41,1),(12,3,41,1),at(20,HIPS),at(21,HIPS)],
                  footL=[at(0,FOOT_L),at(5,FOOT_L),(6.6,16,9,-6,1),(7.8,19,SOLE,0,1),(13,19,SOLE,0,1),(15.5,15,9,-3,1),at(18,FOOT_L),at(21,FOOT_L)],
                  pole=[(0,*POLE,0),(3,13,58,136,0),(5,6,56,164,0),(8,20,56,174,0),(10.5,20,56,173,0),(14,17,58,132,0),(18,22,55,96,0),(21,*POLE,0)],roll=[(0,0),(2,20),(5,170),(11,175),(15,30),(18,0),(21,0)],
                  on=[(0,*ON),(5,6,-14,1),(11,6,-14,1),(21,*ON)],flare=[(0,1),(5,1.3),(10,.8),(21,1)])),
}
for clip in CLIPS.values():
    clip.setdefault('blade',[91]*len(clip['frames']))
for loop in STANDS:
    CLIPS[loop]['swing'] = False

CHARACTER = dict(
    id='OrderLamp',game='order_lamp',size=1.07*1.12,canvas=1.6,clips=CLIPS,played=TIMING,anchors=True,stance=STANDS,
    out='lamp-render',dest='Roster/OrderLamp',manifest='order_lamp_anims.json',
    dress=('characters.order_lamp_parts','LampCostume'),
    paint=dict(PAINT,cloth=(35,35,40),lit=(66,68,75),fold=(17,17,21),guard=(106,111,118),lacquer=(23,24,28),bone=(202,193,171),char=(70,58,50),dark=(11,12,15),
               crimson=(128,124,114),wine=(52,51,51),rose=(190,184,168),white=(255,255,255),mark=(250,196,46),hot=(255,238,176)),
    head=dict(face='veil',offset=(0,-1,-.7)),portrait=(.08,-.01,.01),
    weapon=dict(model='crook',hilt=(4,0),tip=(56,-30)),two_hands=0,
    throat=False,trunk=dict(rows=3,lace=8,waist=(7,6),chest=(9,7.4)),
    limbs=dict(boot='boot',thigh=4.7,shin=3.3,sleeve=4.4,forearm=3.3),
    pads=dict(Hips=9,Spine1=9,Spine2=10,Head=11,RightLeg=5,LeftLeg=5))
