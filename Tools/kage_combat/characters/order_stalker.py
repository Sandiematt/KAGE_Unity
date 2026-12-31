"""Eaves Stalker. Hips, ankles and fists are led by plans in rig mm (order_stalker_parts.py); the takes give trunk, head and weight."""
from characters import breath
from characters.kage_climb import CLIMB, DROP, OVER
from characters.order_uniform import PAINT
from falls import falls
from moves_body import CLIPS as BODY, CROUCH, SHIELD

ADVENTURE, FLIP, AXE = 'Action Adventure Pack/', 'Bosses/Flip Kick(1)', 'Pro Melee Axe Pack/standing melee attack '
SOLE = 6.17
# How it stands, and what every blow comes out of and goes back into.
HIPS = (-8,34)
FOOT_R, FOOT_L = (-20,11.2,24), (13,SOLE,0)
HAND_R, HAND_L = (13,21), (31,23)
CLAW_R, CLAW_L = -38, -22
IDLE = SHIELD+'idle'


def at(t, place, *share):
    return (t,*place,*(share or (1,)))


def rest(t0, t1):
    """The tracks of the stance, still from one time to another."""
    return dict(hips=[at(t0,HIPS),at(t1,HIPS)], footR=[at(t0,FOOT_R),at(t1,FOOT_R)], footL=[at(t0,FOOT_L),at(t1,FOOT_L)],
                handR=[at(t0,HAND_R),at(t1,HAND_R)], handL=[at(t0,HAND_L),at(t1,HAND_L)], clawR=[(t0,CLAW_R),(t1,CLAW_R)], clawL=[(t0,CLAW_L),(t1,CLAW_L)])


def over():
    """Up onto a ledge as Kage goes (kage_climb.py), but it ends down in its own stance."""
    plan = dict(OVER['plan'],hips=OVER['plan']['hips'][:4]+[(6,-6,26,1),(8.6,*HIPS,1)],handR=OVER['plan']['handR'][:-1]+[(6.4,10,10,1),(8.6,*HAND_R,1)],handL=OVER['plan']['handL'][:-1]+[(6.6,22,10,1),(8.6,*HAND_L,1)],
                footL=OVER['plan']['footL'][:-3]+[(6.4,12,SOLE+1,4,1),(8,*FOOT_L,1),(9,*FOOT_L,1)],footR=OVER['plan']['footR'][:-3]+[(7.2,-20,SOLE+6,24,1),(8.2,*FOOT_R,1),(9,*FOOT_R,1)],
                clawR=[(0,20),(4,-20),(8.6,CLAW_R)],clawL=[(0,20),(4,-20),(8.6,CLAW_L)])
    clip = dict(OVER,plan=plan,stance_yaw=[14,14,16,18,22,26,30,34,34],chest_yaw=[10,10,12,14,16,18,20,24,24],head_yaw=2,nod=0,bend=dict(Spine=[4,10,14,8,6,10,20,30,34],Spine1=[0,0,0,2,4,8,12,14,14],Neck=-6))
    clip.pop('point')
    return clip


TIMING = dict(speed=1,walk=.02167,run=.07667,moves={
    'GetUp':[30,[]], 'Roll':[30,[]], 'backflip':[34,[]],
    'stalker.claws':[86,[[18,23],[34,39],[54,59]]], 'stalker.rake':[54,[[22,27]]], 'stalker.knives':[66,[]],
    'stalker.leap':[88,[[47,52]]], 'stalker.wall':[100,[[52,57]]],
})

# It alone of the Order stands bent double, turned less toward the camera than Kage (stance.py): held to its own numbers in his place.
BENT = {'Idle':(34,24,2),'Walk':(20,16,2),'Run':(8,8,2),'Block':(34,24,2)}

CLIPS = {
    'Idle': dict(source=IDLE,frames=breath(1,14,16),pendulum=True,loop=True,fps=12,cancel=0,ground='natural',calm=.5,
                 stance_yaw=34,chest_yaw=24,head_yaw=2,nod=2,bend=dict(Spine=34,Spine1=16,Neck=-8),
                 plan=dict(hips=[at(1,HIPS),(14,HIPS[0]+.5,HIPS[1]-1.3,1)],footR=[at(1,FOOT_R),at(14,FOOT_R)],footL=[at(1,FOOT_L),at(14,FOOT_L)],
                           handR=[at(1,HAND_R),(14,HAND_R[0]+1.4,HAND_R[1]-1.6,1)],handL=[at(1,HAND_L),(14,HAND_L[0]+1.6,HAND_L[1]-1.2,1)],
                           elbows=[(1,-1,.35)],clawR=[(1,CLAW_R),(14,CLAW_R+5)],clawL=[(1,CLAW_L),(14,CLAW_L+4)])),
    'Walk': dict({k:v for k,v in BODY['Walk'].items() if k!='blade'},stance_yaw=20,chest_yaw=16,head_yaw=2,nod=2,bend=dict(Spine=32,Spine1=16,Neck=-8),sink=7,
                 plan=dict(period=33,elbows=[(0,-1,.35)],handR=[(1,20,22,1),(17,4,23,1)],handL=[(1,18,24,1),(17,34,22,1)],
                           clawR=[(1,-34),(17,-46)],clawL=[(1,-34),(17,-20)])),
    'Run': dict({k:v for k,v in BODY['Run'].items() if k!='blade'},stance_yaw=8,chest_yaw=8,head_yaw=2,nod=0,bend=dict(Spine=32,Spine1=18,Neck=-10),sink=6,
                plan=dict(period=22,elbows=[(0,-1,.45)],handR=[(2,34,24,1),(13,-10,27,1)],handL=[(2,-6,28,1),(13,36,24,1)],
                          clawR=[(2,-14),(13,-60)],clawL=[(2,-60),(13,-14)])),
    'Block': dict(source=SHIELD+'block idle',frames=[1,4,8,12,18,26],fps=15,ground='natural',stance_yaw=34,chest_yaw=24,head_yaw=2,nod=8,bend=dict(Spine=[34,27,21,19,20,20],Spine1=14,Neck=-6),
                  plan=dict(hips=[at(1,HIPS),(8,-11,31,1),(26,-11,30.6,1)],footR=[at(1,FOOT_R),at(26,FOOT_R)],footL=[at(1,FOOT_L),at(26,FOOT_L)],
                            handR=[at(1,HAND_R),(8,17,46,1),(26,17,45,1)],handL=[at(1,HAND_L),(8,24,51,1),(26,23.5,50,1)],elbows=[(1,-.4,-1)],
                            clawR=[(1,CLAW_R),(8,104),(26,101)],clawL=[(1,CLAW_L),(8,68),(26,71)])),
    'HitRecoil': dict(source=SHIELD+'impact (3)',frames=[9,11,13,16,19,26],settle=True,ground='natural',stance_yaw=34,chest_yaw=[24,34,42,40,32,24],head_yaw=[2,14,20,14,6,2],nod=[2,-16,-22,-12,-2,2],
                      bend=dict(Spine=[30,6,-2,6,20,34],Spine1=[14,2,0,4,10,16],Neck=-8),
                      plan=dict(hips=[at(9,HIPS),(12,-13,33,1),(15,-14,32,1),at(26,HIPS)],footR=[at(9,FOOT_R),at(26,FOOT_R)],footL=[at(9,FOOT_L),at(26,FOOT_L)],elbows=[(1,-1,.2)],
                                handR=[at(9,HAND_R),(12,20,42,1),(16,14,36,1),at(26,HAND_R)],handL=[at(9,HAND_L),(12,28,52,1),(16,30,42,1),at(26,HAND_L)],
                                clawR=[(9,CLAW_R),(13,24),(26,CLAW_R)],clawL=[(9,CLAW_L),(13,48),(26,CLAW_L)])),
    # Both hands on the deck.
    'Crouch': dict(source=ADVENTURE+'hard landing',frames=[18,20,22,24,26],period=10,loop=True,fps=12,cancel=0,calm=.25,ground='natural',stance_yaw=34,chest_yaw=24,head_yaw=2,nod=-4,bend=dict(Spine=0,Neck=-8),
                   plan=dict(period=10,hips=[(18,-10,20,1),(23,-10,19.2,1)],footR=[(18,-19,11.2,24,1)],footL=[(18,6,SOLE,0,1)],elbows=[(18,-1,.45)],
                             handR=[(18,19,11,1)],handL=[(18,30,12,1)],clawR=[(18,-22)],clawL=[(18,-14)])),
    'Jump': dict(source=[(0,CROUCH,3),(3,ADVENTURE+'jumping up',16),(9,ADVENTURE+'falling idle',4),(17,ADVENTURE+'falling idle',12),(25,ADVENTURE+'hard landing',12)],
                 frames=[0,2,5,9,14,20,25],cancel=1,settle=True,ground='natural',stance_yaw=20,chest_yaw=12,head_yaw=2,nod=4,bend=dict(Spine=[20,6,8,14,18,20,10],Neck=-6),
                 plan=dict(hips=[(0,-6,26,1),(3,-3,38,1),(9,-3,42,1),(18,-4,41,1),(25,-9,26,1)],elbows=[(0,-1,.4)],
                           footR=[(0,-19,11.2,24,1),(3,-19,8,44,1),(9,-16,17,40,1),(18,-14,14,30,1),(25,*FOOT_R,1)],footL=[(0,*FOOT_L,1),(3,0,14,30,1),(9,8,24,16,1),(18,10,17,8,1),(25,*FOOT_L,1)],
                           handR=[(0,4,20,1),(3,16,52,1),(9,24,49,1),(18,24,38,1),at(25,HAND_R)],handL=[(0,20,20,1),(3,26,60,1),(9,33,54,1),(18,32,40,1),at(25,HAND_L)],
                           clawR=[(0,-50),(3,44),(9,20),(18,-14),(25,CLAW_R)],clawL=[(0,-40),(3,50),(9,28),(18,-8),(25,CLAW_L)])),
    'BackStep': dict(moves=['backflip'],source=BODY['BackStep']['source'],frames=[3,9,13,17,21,27,33,41],cancel=7,settle=True,ground='natural',stance_yaw=34,chest_yaw=24,head_yaw=2,nod=0,
                     bend=dict(Spine=[30,30,24,22,24,28,32,34],Spine1=14,Neck=-8),
                     plan=dict(hips=[at(3,HIPS),(9,-8,25,1),(15,-4,36,1),(21,-8,37,1),(28,-12,26,1),at(41,HIPS)],elbows=[(0,-1,.35)],
                               footR=[at(3,FOOT_R),at(9,FOOT_R),(14,-10,17,40,1),(21,-20,15,20,1),at(27,FOOT_R),at(41,FOOT_R)],
                               footL=[at(3,FOOT_L),at(9,FOOT_L),(14,12,12,30,1),(21,20,16,-14,1),at(28,FOOT_L),at(41,FOOT_L)],
                               handR=[at(3,HAND_R),(9,12,14,1),(17,22,34,1),at(41,HAND_R)],handL=[at(3,HAND_L),(9,28,13,1),(17,36,38,1),at(41,HAND_L)],
                               clawR=[(3,CLAW_R),(17,8),(41,CLAW_R)],clawL=[(3,CLAW_L),(17,20),(41,CLAW_L)])),
    'Parry': dict(source=SHIELD+'block',frames=[1,4,7,11,15,20],settle=True,ground='natural',stance_yaw=30,chest_yaw=[24,10,2,6,16,24],head_yaw=2,nod=4,bend=dict(Spine=[34,24,20,22,28,34],Spine1=14,Neck=-8),
                  plan=dict(hips=[at(1,HIPS),(6,-5,33,1),at(20,HIPS)],footR=[at(1,FOOT_R),at(20,FOOT_R)],footL=[at(1,FOOT_L),at(20,FOOT_L)],elbows=[(1,-.6,-.6)],
                            handR=[at(1,HAND_R),(4,8,34,1),(7,28,52,1),(11,31,54,1),at(20,HAND_R)],handL=[at(1,HAND_L),(6,16,32,1),at(20,HAND_L)],
                            clawR=[(1,CLAW_R),(4,20),(7,74),(11,96),(20,CLAW_R)],clawL=[(1,CLAW_L),(20,CLAW_L)])),
    'Roll': dict({k:v for k,v in BODY['Roll'].items() if k!='blade'},bend=dict(Spine=[34,16,0,0,0,0,4,24,34],Spine1=[14,4,0,0,0,0,0,8,14]),sink=[(3,9),(21,0),(45,0),(56,8),(63,8)],
                 plan=dict(clawR=[(3,CLAW_R),(23,-70),(43,-70),(63,CLAW_R)],clawL=[(3,CLAW_L),(23,-70),(43,-70),(63,CLAW_L)])),
    **falls(getup=dict(moves=['getUp','getUpFront'],wake=4),death=dict(dies=84),loser=dict(dies=28),blade=(CLAW_R,-6),off_blade=(CLAW_L,4)),

    # ---- on ledges: Kage's own climb, with claws in it
    'Climb': dict(CLIMB,nod=-14,plan=dict(CLIMB['plan'],clawR=[(0,78),(12,60)],clawL=[(0,60),(12,78)])),
    'ClimbTop': over(),
    'DropThrough': dict(DROP,head_yaw=2,nod=6,plan=dict(DROP['plan'],clawR=[(0,-30),(4,84),(8,70),(14,10)],clawL=[(0,-30),(4,84),(8,60),(14,14)])),
    # It lets go with one hand and leans out from the chain to look for him.
    'Hang': dict(source=ADVENTURE+'falling idle',frames=[4,7,10,13],period=12,loop=True,fps=12,cancel=0,calm=.2,ground='natural',stance_yaw=30,chest_yaw=34,head_yaw=2,nod=16,bend=dict(Spine=-4,Neck=6),
                 plan=dict(period=12,hips=[(4,-15,41,1),(10,-16,40,1)],elbows=[(4,-.4,-1)],handL=[(4,.6,78,1)],handR=[(4,20,46,1),(10,23,43,1)],footL=[(4,-2.5,24,14,1)],footR=[(4,-2.5,13,24,1)],
                           clawL=[(4,80)],clawR=[(4,6),(10,-6)])),
    # At the end of a ledge, the claws hooked over it.
    'Perch': dict(source=ADVENTURE+'hard landing',frames=breath(18,26,12),pendulum=True,loop=True,fps=12,cancel=0,calm=.3,ground='natural',stance_yaw=30,chest_yaw=22,head_yaw=2,nod=18,bend=dict(Spine=0,Neck=2),
                  plan=dict(hips=[(18,-9,24,1),(26,-9,22.6,1)],elbows=[(18,-1,.55)],footR=[(18,-10,11.2,24,1)],footL=[(18,5,SOLE,0,1)],handR=[(18,14,9,1),(26,14,9,1)],handL=[(18,24,8,1)],clawR=[(18,-66)],clawL=[(18,-58)])),

    # ---- blows
    'stalker.claws': dict(kind='slash',strikes=[4,8,13],cancel=17,ground='natural',source=[(0,IDLE,1),(5,SHIELD+'slash (3)',12),(13,SHIELD+'slash (3)',22),(16,SHIELD+'slash',12),(20,SHIELD+'slash',20),(27,AXE+'downward',24),(33,AXE+'downward',36),(44,IDLE,1)],
        frames=[0,2,5,7,9,10,13,16,18,19,22,25,28,30,31,35,39,44],blow='both',
        stance_yaw=[34,34,32,24,12,10,16,30,38,38,30,22,18,14,12,16,26,34],chest_yaw=[24,34,46,38,14,10,14,34,60,58,40,26,24,20,18,18,20,24],head_yaw=2,nod=[2,2,2,2,4,6,4,2,0,0,-2,-4,-2,6,10,8,4,2],
        bend=dict(Spine=[34,26,18,20,30,34,34,34,20,14,8,2,0,28,40,40,36,34],Spine1=[14,12,8,8,14,16,16,14,10,8,4,2,0,14,20,20,16,14],Neck=-8),
        plan=dict(hips=[at(0,HIPS),(5,-11,31,1),(9,0,31,1),(13,1,30,1),(16,-1,28.5,1),(18.5,4,34,1),(25,-3,37,1),(28,-3,38,1),(30,7,30,1),(31.5,8,27,1),(36,6,27,1),at(44,HIPS)],elbows=[(0,-1,.35)],
                  footR=[at(0,FOOT_R),at(44,FOOT_R)],footL=[at(0,FOOT_L),at(5,FOOT_L),(7,21,11,-6,1),(8.8,29,SOLE,0,1),(36,29,SOLE,0,1),(40,20,10,-4,1),at(43,FOOT_L),at(44,FOOT_L)],
                  handR=[at(0,HAND_R),(4.5,-8,46,1),(7,0,57,1),(9,48,53,1),(10,48,39,1),(13,30,20,1),(18,8,26,1),(25,10,62,1),(28,8,68,1),(30,50,54,1),(31,50,37,1),(35,36,14,1),at(44,HAND_R)],
                  handL=[at(0,HAND_L),(9,12,30,1),(13,2,18,1),(16,8,14,1),(18,52,45,1),(19,52,55,1),(22,32,60,1),(28,18,70,1),(30,56,55,1),(31,56,38,1),(35,44,15,1),at(44,HAND_L)],
                  clawR=[(0,CLAW_R),(4.5,108),(7,96),(9,0),(10,-34),(13,-72),(18,-40),(25,96),(28,112),(30,0),(31,-42),(35,-60),(44,CLAW_R)],
                  clawL=[(0,CLAW_L),(9,-50),(13,-96),(16,-62),(18,14),(19,48),(22,88),(28,112),(30,0),(31,-42),(35,-56),(44,CLAW_L)])),
    'stalker.rake': dict(kind='slash',strikes=[5],cancel=10,ground='natural',source=[(0,IDLE,1),(6,SHIELD+'slash (5)',10),(14,SHIELD+'slash (5)',26),(28,IDLE,1)],
        frames=[0,2,5,8,10,12,13,16,20,24,28],stance_yaw=[34,38,44,46,34,10,4,10,22,30,34],chest_yaw=[24,36,50,52,36,10,4,8,14,20,24],head_yaw=2,nod=[2,2,0,-4,-6,-6,-4,0,2,2,2],
        bend=dict(Spine=[34,36,40,42,42,42,40,38,36,34,34],Spine1=16,Neck=-10),
        plan=dict(hips=[at(0,HIPS),(5,-10,25,1),(9,-11,21,1),(12,0,20,1),(13.5,2,20,1),(19,0,22,1),at(28,HIPS)],elbows=[(0,-1,.5)],
                  footR=[at(0,FOOT_R),at(28,FOOT_R)],footL=[at(0,FOOT_L),at(4,FOOT_L),(6,17,10,-6,1),(8.5,22,SOLE,0,1),(20,22,SOLE,0,1),(23,17,9,-3,1),at(26,FOOT_L),at(28,FOOT_L)],
                  handL=[at(0,HAND_L),(6,30,14,1),(8,32,9,1),(18,32,9,1),at(28,HAND_L)],handR=[at(0,HAND_R),(5,-20,30,1),(9,-28,20,1),(10.8,0,8.5,1),(12,42,12,1),(13,50,15,1),(16,40,28,1),(20,26,30,1),at(28,HAND_R)],
                  clawR=[(0,CLAW_R),(5,-120),(9,-138),(10.8,-60),(12,-2),(13,10),(16,44),(20,10),(28,CLAW_R)],clawL=[(0,CLAW_L),(8,-26),(18,-26),(28,CLAW_L)])),
    'stalker.knives': dict(kind='slash',blow='both',strikes=[4,7],cancel=11,ground='natural',source=[(0,IDLE,1),(6,'Agile/Stabbing',14),(12,'Agile/Stabbing',26),(18,SHIELD+'slash (3)',18),(32,IDLE,1)],
        frames=[0,3,6,8,10,11,14,17,18,22,27,32],stance_yaw=[34,38,42,42,24,20,30,40,40,38,36,34],chest_yaw=[24,44,58,56,16,12,24,62,64,50,34,24],head_yaw=2,nod=2,
        bend=dict(Spine=[34,22,12,10,22,28,16,24,30,32,34,34],Spine1=[14,8,4,4,8,12,6,8,12,14,14,14],Neck=-8),
        plan=dict(hips=[at(0,HIPS),(7,-12,32,1),(10,-4,33,1),(14,-9,32,1),(17,-2,33,1),(22,-3,32,1),at(32,HIPS)],elbows=[(0,-1,.2)],footR=[at(0,FOOT_R),at(32,FOOT_R)],footL=[at(0,FOOT_L),at(32,FOOT_L)],
                  handR=[at(0,HAND_R),(6,-4,60,1),(8,-8,62,1),(10,42,52,1),(11,44,43,1),(14,28,28,1),at(32,HAND_R)],handL=[at(0,HAND_L),(6,34,40,1),(10,8,44,1),(14,2,63,1),(15,0,64,1),(17,48,52,1),(18,50,42,1),(22,38,28,1),at(32,HAND_L)],
                  clawR=[(0,CLAW_R),(6,128),(8,140),(10,6),(11,-22),(14,-50),(32,CLAW_R)],clawL=[(0,CLAW_L),(6,20),(10,86),(14,132),(15,138),(17,6),(18,-24),(22,-46),(32,CLAW_L)])),
    'stalker.leap': dict(kind='slash',blow='both',strikes=[7],cancel=12,ground='natural',source=[(0,IDLE,1),(7,ADVENTURE+'hard landing',18),(11,ADVENTURE+'hard landing',18),(13,ADVENTURE+'jumping up',16),(17,ADVENTURE+'falling idle',4),(22,ADVENTURE+'hard landing',4),(25,ADVENTURE+'hard landing',14),(33,ADVENTURE+'hard landing',34),(44,IDLE,1)],
        frames=[0,3,7,11,13,17,21,23.5,25,28,33,38,44],stance_yaw=[34,32,30,28,18,16,16,18,24,28,30,32,34],chest_yaw=[24,24,22,20,10,8,8,10,16,20,22,24,24],head_yaw=2,nod=[2,2,-6,-14,-10,14,22,10,2,0,0,2,2],
        bend=dict(Spine=[34,20,4,2,0,6,14,16,4,0,10,24,34],Spine1=[14,8,0,0,0,4,8,10,0,0,4,10,14],Neck=-6),
        plan=dict(hips=[at(0,HIPS),(7,-10,21,1),(11,-11,19.5,1),(13,-2,40,1),(17,0,45,1),(21,2,43,1),(23.5,4,34,1),(25,1,22,1),(28,-1,18.5,1),(33,-3,21,1),at(44,HIPS)],elbows=[(0,-1,.35)],
                  footR=[at(0,FOOT_R),at(11,FOOT_R),(13,-24,12,54,1),(17,-15,23,50,1),(21,-17,19,34,1),(24,*FOOT_R,1),at(44,FOOT_R)],footL=[at(0,FOOT_L),at(11,FOOT_L),(13,0,13,44,1),(17,9,28,22,1),(21,12,19,8,1),at(24,FOOT_L),at(44,FOOT_L)],
                  handR=[at(0,HAND_R),(7,10,11,1),(11,2,11,1),(13,2,56,1),(17,-3,66,1),(21,8,68,1),(23.5,44,37,1),(25,44,24,1),(28,34,10,1),(33,28,11,1),at(44,HAND_R)],
                  handL=[at(0,HAND_L),(7,25,10,1),(11,22,9,1),(13,20,60,1),(17,14,72,1),(21,24,72,1),(23.5,50,39,1),(25,50,25,1),(28,42,10,1),(33,38,11,1),at(44,HAND_L)],
                  clawR=[(0,CLAW_R),(11,-50),(13,70),(17,124),(21,104),(23.5,-10),(25,-36),(28,-24),(44,CLAW_R)],clawL=[(0,CLAW_L),(11,-40),(13,74),(17,110),(21,92),(23.5,-6),(25,-34),(28,-20),(44,CLAW_L)])),
    'stalker.wall': dict(kind='kick',limb='foot',strikes=[9],cancel=14,ground='natural',source=[(0,IDLE,1),(3,ADVENTURE+'hard landing',18),(7,ADVENTURE+'jumping up',16),(12,ADVENTURE+'falling idle',4),(16,ADVENTURE+'falling idle',8),(20,FLIP,37),(27,FLIP,43),(32,ADVENTURE+'hard landing',14),(45,IDLE,1)],
        frames=[0,3,6,9,12,15,18,20,23,26,27.5,30,34,39,45],stance_yaw=[34,30,24,24,30,30,20,14,20,34,36,30,26,30,34],chest_yaw=[24,22,16,20,30,30,16,8,16,36,38,28,20,22,24],head_yaw=2,nod=[2,0,-6,0,4,6,0,4,0,-4,-4,2,2,2,2],
        bend=dict(Spine=[34,14,6,0,-4,-2,10,24,10,-22,-24,4,6,24,34],Spine1=[14,4,0,0,0,0,4,8,0,-8,-8,0,4,10,14],Neck=[-8,-6,-4,0,4,4,-4,-8,0,16,16,0,-4,-8,-8]),
        plan=dict(hips=[at(0,HIPS),(3,-8,22,1),(6,-6,38,1),(9,-7,42,1),(12,-9,38,1),(15,-10,36.5,1),(18,2,40,1),(20,6,42,1),(23,4,41,1),(26,4,41,1),(28,5,40,1),(31,0,26,1),(34,-3,21,1),at(45,HIPS)],elbows=[(0,-1,.2)],
                  footR=[at(0,FOOT_R),at(3.5,FOOT_R),(6,-18,12,50,1),(9,-24,16,76,1),(12,-26,15,84,1),(16,-26,15,84,1),(18,-24,17,78,1),(20,-10,26,50,1),(23,14,34,6,1),(26,42,40,-34,1),(27.5,43,38,-32,1),(30,10,20,0,1),(32,*FOOT_R,1),at(45,FOOT_R)],
                  footL=[at(0,FOOT_L),at(3.5,FOOT_L),(6,-2,14,40,1),(9,-18,26,74,1),(12,-25,31,86,1),(16,-25,31,86,1),(18,-20,30,78,1),(20,4,30,44,1),(23,8,28,30,1),(26,2,25,46,1),(27.5,2,24,44,1),(30,14,12,10,1),(32,*FOOT_L,1),at(45,FOOT_L)],
                  handR=[at(0,HAND_R),(3,2,13,1),(6,8,52,1),(9,-14,62,1),(12,-22,62,1),(16,-21,60,1),(18,2,44,1),(20,24,36,1),(23,10,44,1),(26,-12,44,1),(28,-12,42,1),(32,24,16,1),at(45,HAND_R)],
                  handL=[at(0,HAND_L),(3,20,12,1),(6,24,56,1),(9,10,44,1),(12,12,34,1),(16,12,33,1),(18,24,46,1),(20,36,40,1),(23,28,50,1),(26,16,62,1),(28,15,60,1),(32,36,16,1),at(45,HAND_L)],
                  clawR=[(0,CLAW_R),(6,60),(9,130),(12,146),(16,146),(20,-10),(26,-150),(28,-146),(32,-30),(45,CLAW_R)],clawL=[(0,CLAW_L),(6,60),(9,10),(12,-24),(16,-24),(20,10),(26,92),(28,88),(32,-24),(45,CLAW_L)])),
}
for clip in CLIPS.values():
    n = len(clip['frames'])
    clip.setdefault('blade',[CLAW_R]*n)
    clip.setdefault('off_blade',[CLAW_L]*n)
    clip.setdefault('off_yaw',0)

for loop in BENT: CLIPS[loop]['swing'] = False
# A plan holds the feet where they are in every blow: how far a take went is no travel of the drawing (render.py).
for key in CLIPS:
    if key.startswith('stalker.'): CLIPS[key]['planted'] = True

CHARACTER = dict(
    id='OrderStalker',game='order_stalker',size=1.07,clips=CLIPS,played=TIMING,anchors=True,stance=BENT,
    out='stalker-render',dest='Roster/OrderStalker',manifest='order_stalker_anims.json',
    dress=('characters.order_stalker_parts','StalkerCostume'),
    paint=dict(PAINT,cloth=(33,34,39),lit=(70,74,82),fold=(15,16,19),guard=(112,117,124),lacquer=(24,25,30),bone=(229,221,201),
               crimson=(150,144,130),wine=(62,60,58),rose=(222,216,198),white=(255,255,255),mark=(240,201,66),tile=(58,63,72),tilelit=(92,99,110)),
    head=dict(face='veil',helmet='cap',offset=(0,-1.4,-.4)),portrait=(.066,-.003,.008),
    weapon=dict(model='talons',hilt=(4,0),tip=(18,-2.5)),two_hands=0,
    offhand=dict(model='talons',hilt=(4,0),tip=(18,-2.5)),
    soft=dict(cape=True),throat=False,trunk=dict(rows=3,lace=8,waist=(6.6,5.6),chest=(8.2,6.9)),
    limbs=dict(boot='split_boot',thigh=4.7,shin=3.1,sleeve=3.5,forearm=3.),
    pads=dict(Hips=8,Spine1=9,Spine2=11,Head=11,RightLeg=4,LeftLeg=4))
