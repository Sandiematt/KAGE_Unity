"""Hollow Husk, the heavy Hollow: a brute that swings the whole of its weight and then stands there.

It has no weapon. Its great bandaged fists are its own, so a blow's contact is the knuckles and Blade_Hilt to Blade_Tip
is its right fist. Its moves are in Scripts/Combat/Foes/HollowHuskMoves.cs, and each clip's first strike sits four game
frames an exposure into its move.
"""
from characters.hollow_parts import PAINT

AXE = 'Pro Melee Axe Pack/'
MAGIC = 'Pro Magic Pack/Standing '
IDLE, RUN = AXE+'unarmed idle', AXE+'unarmed run forward'
# The swipe is cut in two: its follow-through is the same file under a second name, so the splice blends there and
# keeps the hips still, where playing back through the source would leap a metre across the deck.
AGAIN = 'Unarmed/./Mutant Swiping'
SWIPE, HOOK, UPPERCUT = 'Unarmed/Mutant Swiping', 'Unarmed/Hook Punch', 'Unarmed/Uppercut'
JAB = MAGIC+'1H Magic Attack 01'
AREA = MAGIC+'2H Magic Area Attack 02'
KICK = AXE+'standing melee attack kick ver. 1'
FALL = MAGIC+'React Death Backward'
RISE = AXE+'crouch to standing idle'
GUT = AXE+'standing react large gut'


def arms(right, right_fore, left, left_fore, weight=.92):
    """Both arms aimed in the picture plane. Each angle is a number or one per exposure; weight likewise."""
    return dict(RightArm=(right,weight),RightForeArm=(right_fore,weight),LeftArm=(left,weight),LeftForeArm=(left_fore,weight))


BANDAGE = dict(bandage=(128,116,150),bandage_lit=(168,156,192),bandage_dark=(82,72,104))
IRON = dict(iron=(74,64,102),iron_lit=(100,88,134),iron_edge=(146,130,190),iron_dark=(40,33,58))
ROPE = dict(rope=(112,84,86),rope_lit=(158,122,112),rope_dark=(60,42,52),paper=(226,220,244),paper_shade=(152,142,180))


CLIPS = {
    # Head hung out ahead of its shoulders, fists dangling. It sways as if something else were breathing it.
    'Idle': dict(source=IDLE,frames=[1,8,15,22,29,36,43,50],loop=True,fps=10,cancel=0,period=57,
                 stand=dict(front=24,back=24,reach=.93,flat=True),bend=dict(Spine=[22,23,25,28,29,28,25,23],Neck=-12),
                 point=arms(-84,-66,-56,-18)),
    # A dragging shamble: the arms swing a beat behind the legs.
    'Walk': dict(source=AXE+'unarmed walk forward',frames=[1,6,11,16,21,26,31,36],loop=True,fps=10,cancel=0,period=41,
                 bend=dict(Spine=[22,25,27,24,22,25,27,24],Neck=-12),
                 point=arms([-72,-80,-92,-104,-108,-98,-84,-74],[-52,-60,-76,-90,-94,-82,-68,-56],
                            [-108,-98,-84,-72,-68,-78,-92,-104],[-88,-76,-60,-44,-40,-52,-70,-86],.85)),
    'Run': dict(source=RUN,frames=[1,5,9,13,17,21],loop=True,cancel=0,period=24,fps=12,
                bend=dict(Spine=30,Neck=-16),point=arms(-112,-72,-60,-10,.8)),
    # Both fists up in front of the cowl.
    'Block': dict(source='Pro Sword and Shield Pack/sword and shield block idle',frames=[1,8,15,22],enter=True,loop=False,fps=15,cancel=0,
                  stand=dict(front=22,back=22,reach=.9,flat=True),bend=dict(Spine=[14,18,20,20],Neck=-8),
                  point=arms([-62,-38,-30,-30],[-8,48,62,62],[-48,-24,-16,-16],[16,70,86,86],.95)),
    'HitRecoil': dict(source=GUT,frames=[1,10,16,22,32,44],cancel=4,settle=True,stance_yaw=48),
    # Backward off its heels and onto its back. Launched ends on the drawing Death shows at 72 %.
    'Death': dict(source=FALL,frames=[1,6,13,52,59,65,70,74,77,85,98],blend=[2],ground=['foot']*4+['body']*7,
                  head='free',dies=77,bend=dict(Head=[0]*6+[10,22,24,22,18],Spine=[18,10,4,0,0,0,0,0,0,4,6]),
                  heel_drop=[0]*9+[5,7]),
    'Launched': dict(source=[(0,FALL,9),(5,FALL,16),(12,FALL,26),(22,FALL,77)],frames=[0,4,8,12,17,22],ground='body',
                     head='free',bend=dict(Hips=[-6,-26,-51,-58,-28,0],Head=[0,0,0,0,10,24])),
    'GetUp': dict(source=[(0,FALL,98),(12,FALL,74),(18,RISE,1),(35,RISE,18)],moves=['getUp','getUpFront'],
                  frames=[0,5,10,14,18,24,30,35],ground=['body']*5+['foot']*3,head='free',settle=True,
                  heel_drop=[7,5,0,0,0,0,0,0],bend=dict(Head=[18,21,24,10,0,0,0,0],Spine=[6,4,0,0,8,18,22,22])),

    # Short straight: the near fist pushed out from the shoulder, the far one held by the cowl.
    'husk.cuff': dict(source=JAB,kind='palm',frames=[1,13,13,31,33,33,45,57,69],strikes=[3],cancel=6,limb=('RightHand',1.4),
                      bend=dict(Spine=[22,6,4,24,24,22,20,22,22]),
                      point=dict(RightArm=([-84,-120,-124,-6,-6,-8,-40,-72,-84],[.9,.9,.9,.95,.95,.9,.7,.7,.9]),
                                 RightForeArm=([-66,-20,-16,-4,-4,-8,-20,-50,-66],[.9,.9,.9,.95,.95,.9,.7,.7,.9]),
                                 LeftArm=(-52,.85),LeftForeArm=(34,.85))),
    # Wide swipe: the near arm hauled right up behind it and swung flat through everything ahead.
    'husk.swipe': dict(source=[(0,IDLE,1),(4,SWIPE,45),(8,SWIPE,49),(12,SWIPE,53),(14,SWIPE,49),(18,AGAIN,29),(22,AGAIN,25),
                               (26,AGAIN,21),(30,AGAIN,13),(36,IDLE,1)],
                       kind='palm',frames=[0,4,8,8,12,12,14,18,22,26,30,33,36],strikes=[7],cancel=10,limb=('RightHand',1.4),
                       bend=dict(Spine=[22,4,-8,-12,-14,-14,-10,30,34,34,30,24,22]),
                       point=dict(RightArm=([-84,150,158,162,166,166,160,-8,-16,-30,-62,-80,-84],.95),
                                  RightForeArm=([-66,126,140,146,150,150,144,2,-8,-34,-56,-66,-66],.95))),
    # Hook: the fist cocked low by the hip, then thrown round at the head.
    'husk.hook': dict(source=HOOK,kind='palm',frames=[1,13,21,23,25,33,37,41,49,65],strikes=[5],cancel=7,limb=('RightHand',1.4),
                      bend=dict(Spine=[22,14,10,8,8,26,28,24,22,22]),
                      point=dict(RightArm=([-84,-112,-134,-140,-142,4,2,-24,-70,-84],.9),
                                 RightForeArm=([-66,-60,-48,-44,-42,14,10,-10,-48,-66],.9))),
    # Uppercut: it drops, then the far fist comes up past the cowl.
    'husk.uppercut': dict(source=UPPERCUT,kind='palm',frames=[1,9,11,17,17,17,25,33,41],strikes=[3],cancel=7,limb=('LeftHand',1.4),
                          bend=dict(Spine=[24,34,36,4,2,2,14,20,22]),
                          point=dict(LeftArm=([-56,-108,-118,22,30,32,0,-40,-56],.95),
                                     LeftForeArm=([-18,-60,-62,48,60,64,30,-10,-18],.95))),
    # Low blow: it drops onto its haunches and scoops the near fist along the boards.
    'husk.low': dict(source=[(0,RISE,17),(8,RISE,9),(14,RISE,1),(30,RISE,1),(38,RISE,9),(46,RISE,17)],kind='palm',
                     frames=[0,8,11,14,14,22,26,30,38,46],strikes=[5],cancel=8,limb=('RightHand',1.4),
                     bend=dict(Spine=[22,26,30,32,32,38,38,36,28,22]),
                     point=dict(RightArm=([-84,-140,-166,-174,-176,-28,-26,-36,-72,-84],.95),
                                RightForeArm=([-66,-150,-184,-192,-194,-2,0,-14,-52,-66],.95),
                                LeftArm=([-60,-50,-44,-40,-40,-36,-36,-38,-50,-60],.85),
                                LeftForeArm=([-30,-4,8,14,14,22,22,18,-10,-30],.85))),
    # Boot: straight out from a raised knee, fists hauled back for balance.
    'husk.boot': dict(source=KICK,kind='kick',frames=[9,13,15,17,19,21,21,31,41,56],strikes=[5],cancel=8,limb=('RightFoot',.9),
                      bend=dict(RightUpLeg=[0,0,0,0,10,26,26,0,0,0]),
                      point=arms([-90,-112,-122,-128,-130,-134,-130,-110,-90,-84],[-60,-30,-20,-16,-14,-20,-22,-40,-60,-66],
                                 [-60,-40,-30,-26,-24,-22,-24,-34,-52,-56],[-10,20,34,40,42,44,40,20,-10,-18],.85)),
    # Barge: both fists up before its face, and it walks its whole weight into whatever is there.
    'husk.barge': dict(source=[(0,IDLE,1),(7,IDLE,9),(12,RUN,1),(32,RUN,11)],kind='palm',
                       frames=[0,3,7,7,7,12,18,23,28,32,32,32],strikes=[6],cancel=9,limb=('RightHand',1.4),
                       bend=dict(Spine=[22,8,-4,-8,-4,18,34,36,36,30,24,22]),
                       point=arms([-84,-116,-124,-126,-56,-6,4,2,-10,-44,-74,-84],[-66,-40,-30,-26,24,34,20,18,26,4,-40,-66],
                                  [-56,-90,-100,-102,-40,8,14,10,-2,-30,-50,-56],[-18,-20,-12,-8,40,54,36,32,40,20,0,-18])),
    # Hollow Slam: both fists hoisted over the cowl and held there, then driven into the deck.
    'husk.slam': dict(source=[(0,AREA,1),(4,AREA,13),(10,AREA,57),(20,AREA,61),(24,RISE,1),(38,RISE,1),(46,RISE,10),(54,RISE,17)],
                      kind='palm',frames=[0,4,10,16,20,20,20,24,32,32,38,46,54],strikes=[7],cancel=10,limb=('RightHand',1.4),
                      bend=dict(Spine=[22,14,-4,-12,-14,-14,-16,34,40,40,34,28,22]),
                      point=arms([-84,-30,80,108,116,118,122,-16,-22,-22,-46,-74,-84],[-66,20,106,132,142,146,150,-18,-22,-22,-46,-64,-66],
                                 [-56,-6,62,78,82,84,86,-10,-16,-16,-40,-52,-56],[-18,36,84,98,102,104,106,-12,-16,-16,-34,-28,-18],.95)),
}

# One of Kage's knockout finishers lands (Finishers.cs): the head snaps back, the knees go and he drops onto his back, as the sub-bosses do. The roll over
# the shoulders (280 to 284) is left out.
CLIPS['KnockOutLoser'] = dict(source='Finishers/KnockOut_Loser_mixamo', frames=[226,228,230,234,240,246,252,258,264,270,276,288,292,296], head='free',
                              ground=['foot']*7+['body']*7, blend=[10])

CHARACTER = dict(
    id='HollowHusk', game='hollow_husk', size=1.07*1.16, clips=CLIPS, canvas=1.2,
    out='husk-render', dest='Roster/HollowHusk', manifest='hollow_husk_anims.json',
    dress=('characters.hollow_husk_parts','HuskCostume'),
    paint=dict(PAINT, **BANDAGE, **IRON, **ROPE, dark=PAINT['shadow'], lacquer=PAINT['mid'], sole=PAINT['wrap'],
               rose=PAINT['rim'], crimson=PAINT['deep'], guard=PAINT['steel_dark']),
    head=dict(face='hollow_face', helmet='husk_hood', offset=(0,-1.8,-1.0)),
    limbs=dict(boot='husk_boot', hand='husk_fist', thigh=7.6, shin=5.0, sleeve=4.9, forearm=4.4),
    weapon=None,
    portrait=(.064,-.006,.004),
    pads=dict(Hips=10.5,Spine1=10,Spine2=11.5,Head=11,RightLeg=6.4,LeftLeg=6.4,RightForeArm=5.5,LeftForeArm=5.5,RightHand=6,LeftHand=6),
)
