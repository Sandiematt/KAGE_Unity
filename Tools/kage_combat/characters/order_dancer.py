"""Vow Dancer. Every kick is a take of the Capoeira pack; a plan (order_dancer_parts.py) holds the feet of the stance and puts the hand on the boards that tells the kick."""
from characters import breath
from characters.kage_climb import CLIMB, DROP, OVER
from characters.order_uniform import PAINT
from falls import falls
from moves_body import CLIPS as BODY, SHIELD

DANCE = 'Capoeira/'
SOLE = 6.17
# The stance as the take has it: hips, ankles, and where the hands are at either end of the sway.
HIPS_A = (0,42)
FOOT_R, FOOT_L = (-25.7,11.7,54), (15.9,SOLE,0)
HAND_RA, HAND_RB = (17,55), (-14,42)
HAND_LA, HAND_LB = (-19,43), (24,57)
SWAY = DANCE+'capoeira'
HAT, AU, CHAPA = DANCE+'chapaeu de couro', DANCE+'ginga sideways to au', DANCE+'chapa giratoria 2'


def at(t, place):
    return (t,*place,1)


def feet(t0, t1):
    return dict(footR=[at(t0,FOOT_R),at(t1,FOOT_R)],footL=[at(t0,FOOT_L),at(t1,FOOT_L)])


def over():
    """Up onto a ledge as Kage goes (kage_climb.py), but it ends in the ginga."""
    plan = dict(OVER['plan'],hips=OVER['plan']['hips'][:5]+[(7.5,-1,40,1),(8.6,0,42,1)],
                footL=OVER['plan']['footL'][:-3]+[(6.6,14,SOLE+3,4,1),(8.4,*FOOT_L,1),(9,*FOOT_L,1)],footR=OVER['plan']['footR'][:-3]+[(7.4,-24,SOLE+5,40,1),(8.4,*FOOT_R,1),(9,*FOOT_R,1)])
    clip = dict(OVER,plan=plan)
    clip.pop('point')
    return clip


TIMING = dict(speed=1,walk=.02167,run=.07667,moves={
    'GetUp':[30,[]], 'Roll':[30,[]], 'backflip':[34,[]],
    'dancer.snap':[46,[[15,19]]], 'dancer.push':[62,[[18,25]]], 'dancer.high':[74,[[28,33]]], 'dancer.sweep':[66,[[25,30]]],
    'dancer.heel':[110,[[36,41]]], 'dancer.cross':[128,[[80,85]]], 'dancer.slip':[78,[[26,31]]],
})

CLIPS = {
    # A real ginga, its weight going back over the rear foot and forward again; the arms change over as it does.
    'Idle': dict(source=SWAY,frames=breath(50,63,24),pendulum=True,loop=True,fps=12,cancel=0,calm=1,ground='foot',
                 plan=dict(footR=[(50,-25.7,11.7,54,0),(51.5,-25.7,12.4,54,1),at(63,(-25.7,12.4,52))],handR=[(50,*HAND_RA,0),(56,6,44,.8),at(63,HAND_RB)],handL=[(50,*HAND_LA,0),(56,6,45,.8),at(63,HAND_LB)],elbows=[(50,-.5,-1)])),
    'Walk': dict({k:v for k,v in BODY['Walk'].items() if k!='blade'},bend=dict(Spine=8),sink=5,
                 plan=dict(period=33,elbows=[(0,-.5,-1)],handR=[(1,16,48,1),(17,-12,38,1)],handL=[(1,-14,40,1),(17,20,50,1)])),
    'Run': dict({k:v for k,v in BODY['Run'].items() if k!='blade'},bend=dict(Spine=10),sink=3,
                plan=dict(period=22,elbows=[(0,-.6,-1)],handR=[(2,18,46,1),(13,-14,38,1)],handL=[(2,-14,38,1),(13,20,46,1)])),
    'Block': dict(source=SHIELD+'block idle',frames=[1,4,8,12,18,26],fps=15,ground='natural',bend=dict(Spine=[2,6,10,12,12,12]),
                  plan=dict(hips=[at(1,HIPS_A),(8,-8,37,1),(26,-8,36.6,1)],**feet(1,26),handR=[at(1,HAND_RA),(8,12,62,1),(26,12,61.4,1)],handL=[at(1,HAND_LA),(8,17,56,1),(26,17,55.5,1)],elbows=[(1,-.3,-1)])),
    'HitRecoil': dict(source=SHIELD+'impact (3)',frames=[9,11,13,16,19,26],settle=True,ground='natural',
                      plan=dict(hips=[at(9,HIPS_A),(12,-11,41,1),(16,-12,39,1),at(26,HIPS_A)],**feet(9,26))),
    'Crouch': dict(source=DANCE+'esquiva 4',frames=[36,38,40,42,44],period=10,loop=True,fps=12,cancel=0,calm=.3),
    'Jump': dict({k:v for k,v in BODY['Jump'].items() if k!='blade'}),
    # Away over the hands: a macaco.
    'BackStep': dict(moves=['backflip'],touches=[('Right',42,58),('Left',42,58)],source=DANCE+'macaco side',frames=[24,30,36,42,47,52,57,62,68,76],cancel=9,settle=True,head='free',ground=['foot','foot','foot','natural','natural','natural','natural','natural','foot','foot']),
    'Parry': dict(source=SHIELD+'block',frames=[1,4,7,11,15,20],settle=True,ground='natural',
                  plan=dict(hips=[at(1,HIPS_A),(6,-4,40,1),at(20,HIPS_A)],**feet(1,20),handR=[at(1,HAND_RA),(4,2,44,1),(7,24,65,1),(11,26,67,1),at(20,HAND_RA)],elbows=[(1,-.5,-.8)])),
    'Roll': dict({k:v for k,v in BODY['Roll'].items() if k!='blade'}),
    **falls(getup=dict(moves=['getUp','getUpFront'],wake=4),death=dict(dies=84),loser=dict(dies=28)),

    # ---- on ledges: Kage's own climb, ending in this stance
    'Climb': dict(CLIMB,nod=-14),
    'ClimbTop': over(),
    'DropThrough': dict(DROP,head_yaw=2,nod=6),

    # ---- the kicks
    'dancer.snap': dict(source=DANCE+'pontera',frames=[3,7,10,12,14.5,17,18.5,21,24,28,32,37],kind='kick',limb=('RightFoot',.84),strikes=[5],cancel=9),
    'dancer.push': dict(source=DANCE+'bencao',frames=[3,6,9,11,13,15,18.5,20.5,22,24,27,30,34,39],kind='kick',limb=('RightFoot',.35),strikes=[6],cancel=11),
    'dancer.high': dict(touches=[('Left',30,43)],source=DANCE+'martelo do chau sem mao',frames=[24,27,29.5,31.5,33,34.5,36,37.2,38.4,41,45,50,56,64],plan=dict(handL=[(27,-6,20,0),(30.5,-5,5,1),(35,-6,3.5,1),(43,-7,3.5,1),(47,0,12,0)],elbows=[(24,-.6,-1)]),kind='kick',limb=('RightFoot',.84),strikes=[6],cancel=11,head='free'),
    # Down on both hands with the near leg behind; then it goes round along the boards.
    'dancer.sweep': dict(source=[(0,HAT,21),(6,HAT,26),(12,HAT,28),(20,HAT,31),(28,HAT,21),(34,SWAY,50)],frames=[0,2,4,6,8,10,12,13.5,15,17,20,24,28,31,34],kind='kick',limb=('RightFoot',.45),strikes=[7],cancel=12,
                         plants=[(0,.5,'Left',20),(4,25,'Left',2),(30,99,'Left',20)],lifts_foot=[('Left',.5,4,2),('Left',25,30,2)],stands_on='Left',
                         bend=dict(Spine=[0,12,26,32,32,32,26,8,0,0,0,0,0,0,0]),
                         plan=dict(footR=[(0,-25.7,11.7,54,1),(5,-30,10,60,1),(10.5,-30,9.5,62,1),(12.4,-6,12.5,6,1),(12.9,20,13,0,.7),(13.5,30,7,0,0),(24,30,7,0,0),(27,2,12.5,30,1),(30.5,-16,14,50,1),(34,-25.7,11.7,54,1)],
                                   handR=[(1,20,30,0),(4.5,27,3.5,1),(11.5,27,3.5,1),(13.5,20,20,0)],handL=[(1,4,20,0),(4.5,8,3.5,1),(20,6,3.5,1),(26,4,20,0)],elbows=[(0,-.5,-1)])),
    'dancer.heel': dict(touches=[('Left',32,43)],source=DANCE+'meia lua de compasso',frames=[24,26,28,30,31.5,33,34.5,35.5,36.3,37.6,39.5,42,43.5,44.5,45.5,46.5,48,50],kind='kick',limb=('RightFoot',.84),strikes=[8],cancel=16,head='free'),
    # Two steps in, over on both hands, and down on the other side of Kage. The game turns the fighter round at 30, upside down, where the drawing turns too (yaw 180);
    # it carries the fighter 45 mm from 4 to 20 and the rest of the way from 20 to 34 (OrderDancerMoves.Carries).
    'dancer.cross': dict(canvas=1.12,touches=[('Right',16,37),('Left',23,37)],source=[(0,AU,12),(34,AU,46),(46,AU,58),(56,CHAPA,47),(66,CHAPA,57),(81,CHAPA,72)],
                         frames=[0,4,8,12,16,20,22.5,25,27.5,30,30.0004,32,34,37,41,46,51,56,60,62.5,64.3,65.6,66.8,70.5,75,78,81],yaw=[0]*10+[180]*6+[90]+[0]*10,kind='kick',limb=('RightFoot',.84),strikes=[20],cancel=25,head='free',
                         ground=['foot']*4+['natural']*9+['foot']*14,
                         plants=[(0,4,'Left',20),(4,5,'Left',20,17.2),(8,20,'Right',38.2,4.5),(25,30,None,4,0),(30.0004,31,None,0),(34,99,'Left',20)]),
    'dancer.slip': dict(touches=[('Left',6,25)],source=[(0,DANCE+'capoeira (3)',86),(16,DANCE+'capoeira (3)',102),(24,DANCE+'capoeira (3)',95),(31,DANCE+'capoeira (3)',88),(40,SWAY,50)],frames=[0,3,6,8,9.5,11,12.5,14.5,17,21,25,30,35,40],kind='kick',limb=('RightFoot',.84),strikes=[6],cancel=11,head='free',
                        plan=dict(handL=[(3,-18,12,0),(6.5,-20,3.5,1),(25,-20,3.5,1),(29,-18,12,0)],elbows=[(0,-.4,-1)])),
}
for clip in CLIPS.values():
    clip.pop('blade',None)
for key in CLIPS:
    if key.startswith('dancer.'):
        CLIPS[key]['planted'] = True
        CLIPS[key].setdefault('plants',[(0,99,'Left',20)])       # the far foot never leaves its board

CHARACTER = dict(
    id='OrderDancer',game='order_dancer',size=1.07,clips=CLIPS,played=TIMING,anchors=True,
    out='dancer-render',dest='Roster/OrderDancer',manifest='order_dancer_anims.json',
    dress=('characters.order_dancer_parts','DancerCostume'),
    paint=dict(PAINT,cloth=(34,35,40),lit=(72,75,83),fold=(17,18,21),guard=(96,101,108),lacquer=(22,23,28),bone=(224,216,196),boneshade=(158,149,128),fold2=(190,181,158),
               silver=(176,180,184),silvermid=(118,122,128),skin=(92,76,67),skinlit=(124,104,91),crease=(44,35,31),
               crimson=(150,144,130),wine=(62,60,58),rose=(222,216,198),white=(255,255,255),mark=(240,201,66)),
    head=dict(face='veil',helmet='scalp',offset=(0,-1.2,-.6)),portrait=(.066,-.003,.008),
    weapon=None,soft=dict(braid=True),throat=True,trunk=dict(rows=3,lace=8,waist=(6.4,5.4),chest=(8,6.4)),
    limbs=dict(boot='bare_foot',hand='open_hand',thigh=5,shin=3,sleeve=3.5,forearm=3.),
    pads=dict(Hips=8,Spine1=7,Spine2=8,Head=10,RightLeg=6,LeftLeg=6,RightHand=2,LeftHand=2))
