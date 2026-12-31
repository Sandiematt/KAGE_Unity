"""Powder Bearer. Hips, ankles, fists and the keg in his hands are led by plans in rig mm (order_powder_parts.py); the takes give trunk, head and weight."""
from characters import breath
from characters.kage_climb import HEAVE, HURL, BURST
from characters.order_uniform import PAINT
from falls import falls
from moves_body import CLIPS as BODY, CROUCH, SHIELD

ADVENTURE, MAGIC, HANDS, KICK = 'Action Adventure Pack/', 'Pro Magic Pack/', 'Unarmed/', 'Pro Melee Axe Pack/standing melee attack kick ver. 1'
SOLE = 6.17
IDLE = SHIELD+'idle'
# How he stands under it, and what every blow comes out of and goes back into: wide, his knees bent, both fists at the straps.
HIPS = (0,37.5)
FOOT_R, FOOT_L = (-19,SOLE,0), (19,SOLE,0)
HAND_R, HAND_L = (19,55), (27,47)
YAW, CHEST = 36, 28
BEND = dict(Spine=6,Spine1=0,Neck=2)
LEAN = -7
# The keg at the match in his teeth.
LIGHTS = (31,30,-4)


def at(t, place, *share):
    return (t,*place,*(share or (1,)))


def held(t, forward, up, turn, back=-9, on=8):
    """A key of the keg in his arms: its base, and where his two fists lie under it."""
    return (t,forward,up,turn,back,on)


def blow(kind, frames, end, **fields):
    """A clip that begins and ends as he stands, `end` its length: what the fields do not lead stays where it is in the stance."""
    plan = dict(hips=[at(0,HIPS),at(end,HIPS)],footR=[at(0,FOOT_R),at(end,FOOT_R)],footL=[at(0,FOOT_L),at(end,FOOT_L)],
                handR=[at(0,HAND_R),at(end,HAND_R)],handL=[at(0,HAND_L),at(end,HAND_L)],elbows=[(0,-.5,-1)],rack=[(0,LEAN,0,0),(end,LEAN,0,0)])
    plan.update(fields.pop('plan'))
    return dict(dict(kind=kind,frames=frames,cancel=len(frames)-2,ground='natural',planted=True,head_yaw=2,nod=4,plan=plan),**fields)


TIMING = dict(speed=1,walk=.02167,run=.07667,moves={
    'GetUp':[30,[]], 'Roll':[30,[]], 'backflip':[34,[]],
    'powder.lob':[84,[]], 'powder.roll':[70,[]], 'powder.leave':[64,[]], 'powder.alight':[96,[]],
    'powder.ram':[82,[[30,39]]], 'powder.kick':[46,[[16,21]]], 'powder.inside':[92,[[18,23],[38,43],[62,67]]],
})
# He stands under a load, less turned to the camera than Kage (stance.py), or his rack would be behind him.
LOADED = {'Idle':(YAW,CHEST,2),'Walk':(12,14,2),'Run':(8,8,2),'Block':(YAW,CHEST,4)}

CLIPS = {
    'Idle': dict(source=IDLE,frames=breath(1,14,16),pendulum=True,loop=True,fps=12,cancel=0,ground='natural',calm=.5,
                 stance_yaw=YAW,chest_yaw=CHEST,head_yaw=2,nod=4,bend=BEND,
                 plan=dict(hips=[at(1,HIPS),(14,HIPS[0],HIPS[1]-1.2,1)],footR=[at(1,FOOT_R),at(14,FOOT_R)],footL=[at(1,FOOT_L),at(14,FOOT_L)],
                           handR=[at(1,HAND_R),(14,HAND_R[0]+.4,HAND_R[1]-1.4,1)],handL=[at(1,HAND_L),(14,HAND_L[0]+.4,HAND_L[1]-1.4,1)],
                           elbows=[(1,-.5,-1)],rack=[(1,LEAN,0,0),(14,LEAN+1.4,0,-.5)])),
    'Walk': dict({k:v for k,v in BODY['Walk'].items() if k!='blade'},stance_yaw=12,chest_yaw=14,head_yaw=2,nod=4,bend=dict(Spine=9,Spine1=2,Neck=0),sink=4,
                 plan=dict(period=33,elbows=[(0,-.5,-1)],handR=[(1,20,54,1),(17,16,55,1)],handL=[(1,20,51,1),(17,25,50,1)],
                           rack=[(1,-5,0,0),(8,-8,0,-1.2),(17,-5,0,0),(25,-8,0,-1.2)])),
    'Run': dict({k:v for k,v in BODY['Run'].items() if k!='blade'},stance_yaw=8,chest_yaw=8,head_yaw=2,nod=4,bend=dict(Spine=14,Spine1=4,Neck=-4),sink=4,
                plan=dict(period=22,elbows=[(0,-.6,-1)],handR=[(2,24,52,1),(13,15,54,1)],handL=[(2,17,53,1),(13,27,50,1)],
                          rack=[(2,-3,0,.8),(7,-9,0,-1.8),(13,-3,0,.8),(18,-9,0,-1.8)])),
    # Both iron mittens before his face, and the load braced over him.
    'Block': dict(source=SHIELD+'block idle',frames=[1,4,8,12,18,26],fps=15,ground='natural',stance_yaw=YAW,chest_yaw=CHEST,head_yaw=4,nod=8,bend=dict(Spine=[6,9,13,15,14,14],Spine1=2,Neck=0),
                  plan=dict(hips=[at(1,HIPS),(8,-4,34,1),(26,-4,33.6,1)],footR=[at(1,FOOT_R),at(26,FOOT_R)],footL=[at(1,FOOT_L),at(26,FOOT_L)],
                            handR=[at(1,HAND_R),(8,29,62,1),(26,28.6,61,1)],handL=[at(1,HAND_L),(8,34,67,1),(26,33.5,66,1)],elbows=[(1,-.3,-1)],
                            rack=[(1,LEAN,0,0),(6,2,0,0),(12,-2,0,0),(26,-2,0,0)])),
    'HitRecoil': dict(source=SHIELD+'impact (3)',frames=[9,11,13,16,19,26],settle=True,ground='natural',stance_yaw=YAW,chest_yaw=[28,36,42,40,34,28],head_yaw=[2,12,18,12,6,2],nod=[4,-12,-18,-8,0,4],
                      bend=dict(Spine=[2,-14,-18,-10,0,6],Neck=2),
                      plan=dict(hips=[at(9,HIPS),(12,-6,36,1),(15,-7,35,1),at(26,HIPS)],footR=[at(9,FOOT_R),at(26,FOOT_R)],footL=[at(9,FOOT_L),at(26,FOOT_L)],elbows=[(9,-.4,-1)],
                                handR=[at(9,HAND_R),(12,24,64,1),(16,14,52,1),at(26,HAND_R)],handL=[at(9,HAND_L),(12,36,60,1),(16,32,46,1),at(26,HAND_L)],
                                rack=[(9,LEAN,0,0),(13,-13,1,1),(17,2,0,-1),(21,-9,0,0),(26,LEAN,0,0)])),
    'Crouch': dict(source=ADVENTURE+'hard landing',frames=[18,20,22,24,26],period=10,loop=True,fps=12,cancel=0,calm=.25,ground='natural',stance_yaw=YAW,chest_yaw=CHEST,head_yaw=2,nod=0,bend=dict(Spine=-30,Neck=6),
                   plan=dict(period=10,hips=[(18,-5,23,1),(23,-5,22.2,1)],footR=[(18,-19,10.5,22,1)],footL=[(18,17,SOLE,0,1)],elbows=[(18,-.5,-1)],handR=[(18,15,40,1)],handL=[(18,24,34,1)],rack=[(18,LEAN,0,0)])),
    'Jump': dict(source=[(0,CROUCH,3),(3,ADVENTURE+'jumping up',16),(9,ADVENTURE+'falling idle',4),(17,ADVENTURE+'falling idle',12),(25,ADVENTURE+'hard landing',12)],
                 frames=[0,2,5,9,14,20,25],cancel=1,settle=True,ground='natural',stance_yaw=20,chest_yaw=14,head_yaw=2,nod=4,bend=dict(Spine=[-8,0,2,4,6,4,-20],Neck=2),
                 plan=dict(hips=[(0,-3,28,1),(3,0,40,1),(9,0,43,1),(18,0,42,1),(25,-3,28,1)],elbows=[(0,-.5,-1)],
                           footR=[(0,*FOOT_R,1),(3,-17,9,40,1),(9,-13,18,38,1),(18,-14,14,26,1),(25,*FOOT_R,1)],footL=[(0,*FOOT_L,1),(3,6,14,26,1),(9,12,22,14,1),(18,14,15,6,1),(25,*FOOT_L,1)],
                           handR=[(0,17,42,1),(3,20,58,1),(9,19,62,1),(18,19,58,1),(25,18,44,1)],handL=[(0,26,36,1),(3,28,52,1),(9,28,56,1),(18,28,50,1),(25,27,38,1)],
                           rack=[(0,LEAN,0,0),(3,-9,0,-2),(9,-4,0,2),(18,-5,0,2),(25,-10,0,-2)])),
    # A short hop back under all of it.
    'BackStep': dict(moves=['backflip'],source=BODY['BackStep']['source'],frames=[3,9,13,17,21,27,33,41],cancel=7,settle=True,ground='natural',stance_yaw=YAW,chest_yaw=CHEST,head_yaw=2,nod=4,
                     bend=dict(Spine=[6,8,4,0,0,4,6,6],Neck=2),
                     plan=dict(hips=[at(3,HIPS),(9,1,30,1),(15,-1,39,1),(21,-3,39,1),(28,-4,31,1),at(41,HIPS)],elbows=[(0,-.5,-1)],
                               footR=[at(3,FOOT_R),at(9,FOOT_R),(14,-10,14,34,1),(21,-20,12,14,1),at(27,FOOT_R),at(41,FOOT_R)],
                               footL=[at(3,FOOT_L),at(9,FOOT_L),(14,14,10,24,1),(21,20,13,-12,1),at(28,FOOT_L),at(41,FOOT_L)],
                               handR=[at(3,HAND_R),(9,18,46,1),(17,24,56,1),at(41,HAND_R)],handL=[at(3,HAND_L),(9,27,38,1),(17,35,50,1),at(41,HAND_L)],
                               rack=[(3,LEAN,0,0),(9,-10,0,-1),(16,-2,0,1.4),(27,-12,0,-1.6),(33,-5,0,0),(41,LEAN,0,0)])),
    'Parry': dict(source=SHIELD+'block',frames=[1,4,7,11,15,20],settle=True,ground='natural',stance_yaw=[36,30,22,22,28,36],chest_yaw=[28,12,2,4,14,28],head_yaw=2,nod=4,bend=dict(Spine=[6,8,8,8,6,6],Neck=2),
                  plan=dict(hips=[at(1,HIPS),(6,4,36,1),at(20,HIPS)],footR=[at(1,FOOT_R),at(20,FOOT_R)],footL=[at(1,FOOT_L),at(20,FOOT_L)],elbows=[(1,-.4,-1)],
                            handR=[at(1,HAND_R),(4,14,48,1),(7,36,64,1),(11,38,68,1),at(20,HAND_R)],handL=[at(1,HAND_L),(6,20,42,1),at(20,HAND_L)],rack=[(1,LEAN,0,0),(6,-2,0,0),(12,-9,0,0),(20,LEAN,0,0)])),
    # He does not roll with that on his back: he drops under it and scuttles, the kegs flat over him like a shell.
    'Roll': dict(moves=['roll'],source=SHIELD+'run',frames=[2,5,7,10,13,15,18,21,24],cancel=7,settle=True,stance_yaw=[20,10,8,8,8,8,10,20,36],chest_yaw=[18,8,6,6,6,6,8,16,28],head_yaw=2,nod=[4,4,8,10,10,10,8,6,4],
                 bend=dict(Spine=[10,30,42,46,46,46,38,22,6],Spine1=[0,6,10,10,10,10,8,4,0],Neck=[0,-14,-24,-26,-26,-26,-20,-8,2]),sink=[(2,5),(7,16),(17,16),(22,8),(24,5)],
                 plan=dict(elbows=[(0,-.6,-1)],handR=[(2,20,50,1),(7,34,24,1),(17,32,22,1),(24,*HAND_R,1)],handL=[(2,26,46,1),(7,38,30,1),(17,42,26,1),(24,*HAND_L,1)],
                           rack=[(2,LEAN,0,0),(7,-2,0,0),(11,-6,0,1),(17,-2,0,0),(24,LEAN,0,0)])),
    **falls(getup=dict(moves=['getUp','getUpFront'],wake=4),death=dict(dies=84),loser=dict(dies=28),slip=(0,1)),

    # ---- kegs. No blow of his own is in them: the game brings, lights and lets go of the keg on the frames of its move, two to each frame here
    # Over the shoulder, to the match, down under it, and up.
    'powder.lob': blow('palm',[3*k for k in range(14)],42,strikes=[7],cancel=11,limb=[('RightHand',.5),('LeftHand',.5)],
        source=[(0,IDLE,1),(6,HURL,25),(11,HURL,30),(16,HURL,27),(20,BURST,31),(24,BURST,42),(30,BURST,47),(42,IDLE,1)],
        stance_yaw=[36,34,30,28,24,22,20,20,22,26,30,34,36,36],chest_yaw=[28,34,38,30,20,16,14,12,12,16,20,24,28,28],nod=[4,-4,-10,-2,6,8,8,-8,-16,-14,-6,0,4,4],
        bend=dict(Spine=[6,0,-8,-2,6,8,14,2,-8,-8,-2,4,6,6],Neck=2),
        plan=dict(hips=[at(0,HIPS),(5,-3,37,1),(10,-3,36,1),(15,-2,37,1),(20,-4,27,1),(21,-4,27,1),(23,0,43,1),(26,0,44,1),(32,0,39,1),at(42,HIPS)],
                  handR=[at(0,HAND_R),(5,-4,74,1),(9,-13,84,1),(10,-12,85,1),(24,14,88,1),(28,15,84,1),at(38,HAND_R),at(42,HAND_R)],
                  handL=[at(0,HAND_L),(5,6,78,1),(9,-6,88,1),(10,-4,89,1),(24,22,88,1),(28,24,82,1),at(38,HAND_L),at(42,HAND_L)],elbows=[(0,-.5,-1),(6,-1,.2),(12,-.5,-1),(42,-.5,-1)],
                  load=[held(0,-6,82,30),held(10,-6,80,30),held(12,12,72,16),held(14.5,30,38,0),held(15.5,*LIGHTS),held(17.5,*LIGHTS),held(20.3,25,17,10),held(22,20,60,3),held(23,17,85,0),held(27,18,86,0),held(42,18,86,0)],
                  grip=[(0,0),(8,0),(10,1),(23,1),(26,0),(42,0)],held=(10,22.95),
                  rack=[(0,LEAN,0,0),(8,-12,0,0),(12,-3,0,0),(20,-9,0,-1.5),(24,-11,0,2),(28,-3,0,0),(34,LEAN,0,0),(42,LEAN,0,0)])),
    # Lit, swung back low by his knee, and bowled.
    'powder.roll': blow('palm',[0]+[2.5*k for k in range(1,12)]+[30,33],35,strikes=[7],cancel=11,limb=('RightHand',.5),
        source=[(0,IDLE,1),(5,HURL,25),(9,HURL,30),(13,MAGIC+'Standing 1H Magic Attack 03',14),(18,MAGIC+'Standing 1H Magic Attack 03',24),(23,MAGIC+'Standing 1H Magic Attack 03',30),(35,IDLE,1)],
        stance_yaw=[36,34,30,28,28,36,44,30,16,18,24,30,34,36],chest_yaw=[28,34,36,28,26,44,58,32,6,6,14,20,26,28],nod=[4,-4,-8,0,8,6,4,4,2,2,2,4,4,4],
        bend=dict(Spine=[6,0,-6,0,8,22,34,42,40,32,22,14,8,6],Neck=[2,2,2,2,0,-8,-14,-18,-18,-12,-6,0,2,2]),
        plan=dict(hips=[at(0,HIPS),(4,-3,37,1),(8,-2,36,1),(12,-2,36,1),(15.5,-6,28,1),(18,6,25,1),(21,7,25,1),(28,2,34,1),at(35,HIPS)],
                  footL=[at(0,FOOT_L),at(12.5,FOOT_L),(14.5,24,10,-6,1),(16.5,29,SOLE,0,1),(25,29,SOLE,0,1),(28,24,9,-3,1),at(30.5,FOOT_L),at(35,FOOT_L)],
                  handR=[at(0,HAND_R),(3.5,-4,74,1),(6.5,-13,84,1),(7,-12,85,1),(18,38,12,1),(21,50,26,1),(24,44,38,1),at(32,HAND_R),at(35,HAND_R)],
                  handL=[at(0,HAND_L),(3.5,6,78,1),(6.5,-6,88,1),(7,-4,89,1),(14,22,30,1),(18,20,34,1),(22,16,40,1),at(31,HAND_L),at(35,HAND_L)],elbows=[(0,-.5,-1),(4,-1,.2),(9,-.5,-1),(35,-.5,-1)],
                  load=[held(0,-6,82,30),held(7,-6,80,30),held(8.5,14,68,14),held(10.5,30,36,0),held(11.5,*LIGHTS),held(12.5,*LIGHTS),held(15.5,-6,16,16,-10,0),held(17,14,3,8,-10,-2),held(18,31,1.5,0,-10,-4),held(35,31,1.5,0,-10,-4)],
                  grip=[(0,0),(5.5,0),(7,1),(17.6,1),(19.5,0),(35,0)],held=(7,17.95),
                  rack=[(0,LEAN,0,0),(6,-12,0,0),(9,-3,0,0),(15,-8,0,-1),(18.5,4,0,1),(22,-6,0,0),(28,LEAN,0,0),(35,LEAN,0,0)])),
    # Down between them, and away from it.
    'powder.leave': blow('palm',[2*k for k in range(16)],32,strikes=[6],cancel=13,limb=('RightHand',.5),
        source=[(0,IDLE,1),(4,HURL,28),(8,HEAVE,16),(12,HEAVE,24),(15,'Agile/Standing Dodge Backward',10),(22,'Agile/Standing Dodge Backward',22),(32,IDLE,1)],
        stance_yaw=[36,32,28,26,26,26,26,28,30,34,36,36,36,36,36,36],chest_yaw=[28,34,32,24,20,18,18,20,24,28,28,28,28,28,28,28],nod=[4,-4,-4,4,8,10,12,8,4,4,4,4,4,4,4,4],
        bend=dict(Spine=[6,0,-4,4,12,26,34,22,8,0,0,2,6,8,6,6],Neck=[2,2,2,0,-2,-6,-10,-6,0,2,2,2,2,2,2,2]),
        plan=dict(hips=[at(0,HIPS),(3,-3,37,1),(7,-1,36,1),(12,-4,22,1),(13,-4,22,1),(15,-3,36,1),(18,-3,41,1),(21,-3,38,1),(23,-4,30,1),(27,-2,35,1),at(32,HIPS)],
                  footR=[at(0,FOOT_R),at(14,FOOT_R),(16,-12,13,34,1),(19,-20,14,14,1),at(22,FOOT_R),at(32,FOOT_R)],footL=[at(0,FOOT_L),at(14,FOOT_L),(16,14,10,24,1),(19,20,15,-12,1),at(22,FOOT_L),at(32,FOOT_L)],
                  handR=[at(0,HAND_R),(2.5,-4,74,1),(4.6,-13,84,1),(5,-12,85,1),(12.5,20,8,1),(16,27,48,1),(20,30,56,1),at(28,HAND_R),at(32,HAND_R)],
                  handL=[at(0,HAND_L),(2.5,6,78,1),(4.6,-6,88,1),(5,-4,89,1),(12.5,36,8,1),(16,39,44,1),(20,40,52,1),at(28,HAND_L),at(32,HAND_L)],elbows=[(0,-.5,-1),(3,-1,.2),(7,-.5,-1),(32,-.5,-1)],
                  load=[held(0,-6,82,30),held(5,-6,80,30),held(6.2,14,66,12),held(7.6,30,34,0),held(8.4,*LIGHTS),held(9.6,*LIGHTS),held(12,29,.6,0),held(32,29,.6,0)],
                  grip=[(0,0),(3.8,0),(5,1),(12.2,1),(14,0),(32,0)],held=(5,11.95),
                  rack=[(0,LEAN,0,0),(4,-12,0,0),(6,-3,0,0),(12,-6,0,-1),(17,0,0,2),(23,-13,0,-1.6),(28,LEAN,0,0),(32,LEAN,0,0)])),

    # ---- blows
    # He bends until the load points ahead, and throws himself after it, both feet off the floor.
    'powder.ram': blow('thrust',[0,3,6,9,11,13,15,18,20.5,23,26,29,32,35,38],41,strikes=[6],cancel=13,
        source=[(0,IDLE,1),(6,CROUCH,4),(12,ADVENTURE+'hard landing',16),(15,ADVENTURE+'falling idle',4),(20,ADVENTURE+'hard landing',14),(28,ADVENTURE+'hard landing',26),(41,IDLE,1)],
        stance_yaw=[36,32,26,20,14,10,8,8,10,14,20,26,30,34,36],chest_yaw=[28,26,20,14,8,6,4,4,6,10,16,20,24,28,28],nod=[4,4,8,14,20,22,22,22,18,12,8,6,4,4,4],
        bend=dict(Spine=[6,14,24,18,16,22,26,20,20,16,10,6,4,6,6],Spine1=[0,6,12,10,10,12,14,10,10,8,6,4,2,0,0],Neck=[2,-6,-14,-14,-14,-18,-20,-18,-16,-12,-6,-2,0,2,2]),
        plan=dict(hips=[at(0,HIPS),(5,-6,31,1),(10,-13,26,1),(12,-12,27,1),(14.5,2,33,1),(18.5,4,32,1),(20.5,0,25,1),(25,-3,24,1),(33,-1,33,1),at(41,HIPS)],
                  footR=[at(0,FOOT_R),(10.5,-19,SOLE,0,1),(12.4,-21,11,32,1),(15,-30,15,56,1),(18,-26,14,40,1),at(20,FOOT_R),at(41,FOOT_R)],
                  footL=[at(0,FOOT_L),at(10.5,FOOT_L),(12.4,8,12,20,1),(15,-6,17,44,1),(18,10,12,14,1),at(20,FOOT_L),at(41,FOOT_L)],
                  handR=[at(0,HAND_R),(6,22,34,1),(11,14,30,1),(15,40,30,1),(18.5,38,26,1),(24,26,24,1),at(37,HAND_R),at(41,HAND_R)],
                  handL=[at(0,HAND_L),(6,30,30,1),(11,22,26,1),(15,46,34,1),(18.5,44,28,1),(24,36,20,1),at(37,HAND_L),at(41,HAND_L)],
                  rack=[(0,LEAN,0,0),(6,2,0,0),(11,4,0,0),(15,4,0,2),(18.5,0,0,1),(22,-2,0,-1),(27,-9,0,0),(41,LEAN,0,0)])),
    # The near boot in the belly.
    'powder.kick': blow('kick',[0,2.5,5,6.5,8,10.5,12,14.5,17,20],23,strikes=[4],cancel=8,limb=('RightFoot',.84),
        source=[(0,IDLE,1),(4,KICK,8),(8,KICK,18),(11,KICK,22),(15,KICK,32),(23,IDLE,1)],stance_yaw=[36,34,30,26,20,20,24,30,34,36],chest_yaw=[28,30,32,34,36,36,34,32,30,28],nod=[4,4,2,-2,-6,-6,-2,2,4,4],
        bend=dict(Spine=[6,4,0,-6,-12,-12,-6,2,6,6],Neck=[2,2,2,6,10,10,6,2,2,2]),
        plan=dict(hips=[at(0,HIPS),(4,9,38,1),(8,13,40,1),(11,13,40,1),(16,8,38,1),at(22,HIPS),at(23,HIPS)],
                  footR=[at(0,FOOT_R),(2.5,-14,10,24,1),(5.5,14,30,4,1),(6.6,24,38,-20,1),(8,50,41,-52,1),(10.5,49,40,-50,1),(13,28,30,-20,1),(16.5,-6,13,6,1),at(19,FOOT_R),at(23,FOOT_R)],
                  handR=[at(0,HAND_R),(8,6,54,1),(11,6,54,1),at(20,HAND_R),at(23,HAND_R)],handL=[at(0,HAND_L),(8,25,56,1),(11,25,56,1),at(20,HAND_L),at(23,HAND_L)],
                  rack=[(0,LEAN,0,0),(5,-4,0,0),(8.5,-14,0,1),(13,-4,0,0),(18,-9,0,0),(23,LEAN,0,0)])),
    # A hook, an uppercut, and after a breath both fists.
    'powder.inside': blow('palm',[0,2.5,5,7.5,9,10.5,13,16,19,20.5,23,26,29,31,32.5,35,39,43],46,strikes=[4,8,13],cancel=16,
        limbs=[('RightHand',.5)]*7+[('LeftHand',.5)]*4+[[('RightHand',.5),('LeftHand',.5)]]*7,
        source=[(0,IDLE,1),(5,HANDS+'Hook Punch',20),(9,HANDS+'Hook Punch',30),(12,HANDS+'Hook Punch',36),(15.5,HANDS+'Uppercut',9),(19,HANDS+'Uppercut',15),(22,HANDS+'Uppercut',20),
                (28,MAGIC+'Standing 2H Magic Area Attack 01',30),(31,MAGIC+'Standing 2H Magic Area Attack 01',37),(35,MAGIC+'Standing 2H Magic Area Attack 01',42),(46,IDLE,1)],
        stance_yaw=[36,42,46,40,18,14,14,10,30,40,38,30,24,16,14,18,28,34],chest_yaw=[28,48,62,50,6,-2,-4,-8,34,52,46,32,24,14,12,16,24,28],nod=[4,4,2,2,4,4,4,6,0,-4,-4,-8,-10,6,12,12,6,4],
        bend=dict(Spine=[6,8,8,8,12,12,14,20,4,-4,-4,-8,-12,22,34,34,18,8],Neck=[2,0,0,0,-2,-2,-4,-6,0,2,2,2,4,-6,-10,-10,-4,2]),
        plan=dict(hips=[at(0,HIPS),(6,-5,36,1),(9,6,35,1),(12,7,34,1),(16,6,30,1),(19,8,38,1),(22,7,38,1),(28,0,41,1),(31,8,34,1),(33,8,30,1),(37,6,31,1),at(46,HIPS)],
                  footL=[at(0,FOOT_L),at(5,FOOT_L),(7,23,10,-6,1),(8.6,27,SOLE,0,1),(37,27,SOLE,0,1),(40,23,9,-3,1),at(43,FOOT_L),at(46,FOOT_L)],
                  handR=[at(0,HAND_R),(4,-2,50,1),(6.5,-10,54,1),(9,48,58,1),(10.6,47,56,1),(13,32,46,1),(18,18,50,1),(24,10,72,1),(28,2,90,1),(29,2,91,1),(31,48,58,1),(32.5,48,40,1),(35,40,26,1),at(45,HAND_R),at(46,HAND_R)],
                  handL=[at(0,HAND_L),(9,18,50,1),(13,12,36,1),(16.5,16,26,1),(19,46,54,1),(20.6,44,70,1),(23,34,78,1),(28,12,92,1),(29,12,93,1),(31,52,60,1),(32.5,52,42,1),(35,46,28,1),at(45,HAND_L),at(46,HAND_L)],
                  elbows=[(0,-.5,-1),(5,-.9,-.3),(12,-.6,-.8),(24,-.4,-1),(29,.2,-1),(34,-.6,-.8),(46,-.5,-1)],
                  rack=[(0,LEAN,0,0),(6,-10,0,0),(10,-1,0,0),(16,-5,0,-1),(20,-12,0,1),(28,-9,0,0),(32,2,0,1),(36,-9,0,0),(46,LEAN,0,0)])),

    # The load burns. He claws at the straps, and does not get out of them.
    'PowerUp': blow('none',[3*k for k in range(16)],48,moves=['powder.alight'],cancel=16,settle=False,enter=True,
        source=[(0,IDLE,1),(6,SHIELD+'impact (3)',13),(14,HURL,26),(22,CROUCH,6),(30,HURL,30),(38,CROUCH,10),(48,ADVENTURE+'hard landing',20)],
        stance_yaw=[36,40,44,40,30,24,30,40,44,38,28,24,28,34,36,36],chest_yaw=[28,46,56,40,16,6,20,48,60,44,18,8,16,28,30,30],head_yaw=[2,30,48,40,10,2,14,40,54,40,14,4,4,2,2,2],nod=[4,-14,-20,-10,8,14,0,-16,-20,-8,10,14,18,24,28,28],
        bend=dict(Spine=[6,-8,-12,-4,14,20,8,-8,-12,0,16,18,10,0,-10,-12],Neck=2),
        plan=dict(hips=[at(0,HIPS),(5,-3,39,1),(12,3,33,1),(18,-3,38,1),(24,2,39,1),(31,4,32,1),(37,-2,34,1),(44,-4,23,1),(48,-4,22,1)],
                  footR=[at(0,FOOT_R),at(13,FOOT_R),(15,-22,11,14,1),(17,-26,SOLE,0,1),(27,-26,SOLE,0,1),(29,-22,11,14,1),at(31,FOOT_R),at(48,FOOT_R)],
                  footL=[at(0,FOOT_L),at(5,FOOT_L),(7,23,11,-4,1),(9,26,SOLE,0,1),(20,26,SOLE,0,1),(22,20,12,4,1),(24,16,SOLE,0,1),(35,16,SOLE,0,1),(37,18,9,0,1),at(39,FOOT_L),at(48,FOOT_L)],
                  handR=[at(0,HAND_R),(5,-8,70,1),(9,-12,74,1),(13,10,58,1),(17,20,50,1),(21,2,68,1),(25,-10,76,1),(29,12,60,1),(33,20,48,1),(38,16,66,1),(44,14,62,1),(48,14,60,1)],
                  handL=[at(0,HAND_L),(5,34,60,1),(9,16,72,1),(13,0,78,1),(17,24,60,1),(21,34,48,1),(25,30,62,1),(29,2,80,1),(33,22,60,1),(38,26,70,1),(44,24,65,1),(48,24,63,1)],
                  elbows=[(0,-.5,-1),(6,-1,.1),(14,-.8,-.4),(24,-1,.1),(34,-.6,-.8),(44,-1,-.5),(48,-1,-.5)],
                  rack=[(0,LEAN,0,0),(4,-14,0,1),(8,1,0,0),(12,-12,0,1),(16,3,0,-1),(20,-12,0,1),(24,2,0,0),(28,-13,0,1),(32,3,0,-1),(36,-11,0,1),(40,1,0,0),(44,-10,0,0),(48,-4,0,0)])),
}
# After it has gone up, the falls that follow are drawn without it.
for key in ('Launched','Death'):
    CLIPS[key+'@burst'] = {k:v for k,v in CLIPS[key].items() if k not in ('slip','moves')} | dict(gone=True)

CHARACTER = dict(
    id='OrderPowder',game='order_powder',size=1.07,canvas=1.25,clips=CLIPS,played=TIMING,anchors=True,stance=LOADED,
    out='powder-render',dest='Roster/OrderPowder',manifest='order_powder_anims.json',
    dress=('characters.order_powder_parts','PowderCostume'),
    paint=dict(PAINT,cloth=(38,38,42),clothlit=(56,57,62),lit=(74,77,83),fold=(18,18,21),guard=(108,112,118),lacquer=(24,25,29),bone=(226,218,197),
               stave=(47,42,41),staveshade=(30,27,28),hoop=(118,121,126),lid=(66,59,55),pole=(98,86,72),poledark=(58,50,43),rope=(214,205,180),ropedark=(134,122,99),
               crimson=(150,144,130),wine=(62,60,58),rose=(222,216,198),white=(255,255,255),mark=(246,196,54)),
    head=dict(face='veil',helmet='match',offset=(0,-1.2,-.6)),portrait=(.07,-.002,.006),
    weapon=dict(model='rack',hilt=(-27,23),tip=(41,21),sling=dict(bone='Spine2',at=(0,0,0),along=(0,0,1))),two_hands=0,
    throat=True,trunk=dict(rows=3,lace=8,waist=(12,12),chest=(13,10)),
    limbs=dict(boot='heavy_boot',thigh=6.6,shin=4.7,sleeve=5.2,forearm=4.7,hand='mitts'),
    pads=dict(Hips=10,Spine1=10,Spine2=10,Head=10,RightLeg=5,LeftLeg=5))
