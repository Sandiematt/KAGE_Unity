"""Hollow Shade, the road swordsman. Katana family IDs are the clip keys and aliases."""
from characters import breath, level
from characters.hollow_parts import PAINT
from moves_body import CLIPS as BODY
from moves_sword import CLIPS as SWORD
from moves_unarmed import CLIPS as HAND

FALL = 'Pro Magic Pack/Standing React Death Backward'
RISE = 'Pro Melee Axe Pack/crouch to standing idle'

CLIPS = {
    'Idle': dict(BODY['Idle'], frames=breath(1,13,24),pendulum=True,blend=[], blade=[9]*24,
                 stand=dict(front=20,back=22,reach=.949,flat=True), bend=dict(Spine=6),
                 point=dict(RightArm=(-79,.94),RightForeArm=(3,.95),
                            LeftArm=(-114,.82),LeftForeArm=(-12,.86))),
    'Walk': dict(BODY['Walk'],frames=[1,5,9,13,17,21,25,29],fps=15,blade=[10,12,14,12,10,8,7,8]),
    'Run': dict(BODY['Run'],moves=['roll'],frames=[2,5,9,12,15,19],period=20,blade=[191,189,186,191,189,186]),
    'Block': dict(BODY['Block'],moves=['shade.guard','backflip'],frames=[1,7,12,16,19,22],
                  point=dict(RightArm=(-77,.88),RightForeArm=(-9,.95)),
                  blade=[25,39,49,55,59,61],loop=False,fps=15),
    'HitRecoil': dict(BODY['HitRecoil'],blade=[10,18,24,29,20,12]),
    # The landing resumes Death at 8/11. Both splices use the exact poses at the joins.
    'Death': dict(source=FALL,frames=[1,6,13,52,59,65,70,74,77,85,98],blend=[2],
                  ground=['foot']*4+['body']*7,head='free',dies=77,
                  bend=dict(Head=[0]*6+[10,25,26,23,20],Spine=[0]*9+[5,8]),
                  heel_drop=[0]*9+[5,7],blade=[5,-6,21,32,23,16,-6,-12,3,0,0]),
    'Launched': dict(source=[(0,FALL,9),(5,FALL,16),(12,FALL,26),(22,FALL,77)],
                     frames=[0,4,8,12,17,22],ground='body',head='free',
                     bend=dict(Hips=[-6,-26,-51,-58,-28,0],Head=[0,0,0,0,12,26]),
                     blade=[12,20,28,22,4,3]),
    'GetUp': dict(source=[(0,FALL,98),(12,FALL,74),(18,RISE,1),(35,RISE,18)],
                  moves=['getUp','getUpFront'],frames=[0,5,10,14,18,24,30,35],
                  ground=['body']*5+['foot']*3,head='free',settle=True,heel_drop=[7,5,0,0,0,0,0,0],
                  bend=dict(Head=[20,23,26,10,0,0,0,0],Spine=[8,5,0,0,0,0,0,0]),
                  blade=[0,0,3,-6,19,25,18,11]),

    # One exposure per four game frames. Keep a recovery pose between separate hits.
    # Kage's horizontal draw, diagonal cut and rising backhand (anti-air).
    'iai': level(9,dict(SWORD['LightCut1'],moves=['shade.draw'],frames=[14,19,19.4,19.8,29,30,30,30,49,68],
                blade=[172,172,172,172,4,-19,-19,-19,4,11],strikes=[4],cancel=7)),
    'crescent': dict(SWORD['LightCut2'],moves=[],frames=[9,15,15,19,21,21,21,39,45],
                     blade=[-6,132,132,-15,-37,-37,-37,5,12],strikes=[3],cancel=6),
    'risingMoon': level(9,dict(SWORD['LightCut3'],moves=['shade.moon'],frames=[15,19,33,35,35,39,39,67,81],
                       blade=[9,196,22,78,78,87,87,22,12],strikes=[2],cancel=6)),
    'cleave': dict(SWORD['HeavyOverhead'],moves=[],frames=[9,13,18,18,18,25,27,27,27,27,47,57],
                   blade=[-4,80,151,151,151,-19,-46,-46,-46,-46,8,12],strikes=[5],cancel=9),
    # Longer gathering hold and a higher stop than the cleave.
    'tameCut': dict(SWORD['HeavyOverhead'],moves=['shade.breath'],frames=[8,11,13,17,19,19,19,25,25,45,57],
                    blade=[12,-11,75,135,164,164,164,9,9,22,12],strikes=[7],cancel=9),
    # The counter hits on game frame 1. Leave a single anticipation drawing for frame zero.
    'counterSlash': dict(SWORD['Thrust'],moves=['shade.thrust'],frames=[19,27,31,31,42,42,67,73],blend=[5],
                         blade=[3,-6,-9,-9,0,0,19,12],strikes=[1],cancel=6),
    'shadowStep': level(9,dict(SWORD['SlideSlash'],moves=['shade.slip'],frames=[21,29,38,41,41,49,57,61],
                       blade=[169,196,1,15,15,9,18,12],strikes=[2],
                       ground=['body']*3+['foot']*5)),
    'lowReap': level(9,dict(SWORD['LowSweepSpin'],moves=['shade.reap'],frames=[21,25,29,31,31,38,47,63],
                    blade=[172,204,-18,-24,-24,-18,3,12],strikes=[2])),
    'crownWheel': level(9,dict(moves=['shade.echo'],source=[(0,SWORD['LowSweepSpin']['source'],21),(10,SWORD['LowSweepSpin']['source'],31),
                               (16,SWORD['LightCut1']['source'],20),(25,SWORD['LightCut1']['source'],29),
                               (45,SWORD['LightCut1']['source'],49)],
                       frames=[0,4,4,8,10,16,16.2,16.4,25,26,36,45],blade=[162,201,201,-20,-12,144,144,144,8,1,8,12],
                       kind='slash',strikes=[3,8],cancel=10)),
    'airCleave': dict(SWORD['AirDiveSlash'],enter=False,moves=['shade.air'],frames=[17,19,19,34,35,35,35,42,55,61],
                      blade=[112,164,164,-22,-40,-40,-40,-32,6,12],cancel=8,settle=False),
    # 1 and 4 leave exposure 3 clear for game frame 10 between the two live windows.
    'airSlash': dict(SWORD['AirDiveSlash'],moves=[],frames=[17,34,35,36,33,32,32,45],
                     blade=[164,-21,-35,-44,12,35,35,4],strikes=[1,4],cancel=7,settle=False),

    # Foot contacts use the toe, independently of the sword.
    'kick1': dict(HAND['HighKick'],moves=[],blade=[186,186,189,193,193,180,12]),
    'kick2': dict(HAND['SpinKick'],moves=[],frames=[8,18,20,20,28,34,42],
                  yaw=[360,85,0,0,-20,-8,0],blade=[174,186,192,192,181,162,12],strikes=[2],cancel=5),
    'push': dict(HAND['FrontKick'],moves=['shade.kick'],blade=[180,180,192,192,185,169,12]),
    'axe': dict(HAND['HighKick'],moves=[],frames=[10,12,15,16,20,20,24,27,38],
                bend=dict(LeftUpLeg=[0,0,-17,-11,14,14,12,0,0]),
                blade=[178,186,187,189,193,193,190,179,12],strikes=[3],cancel=7),
    'sweep': dict(HAND['FrontKick'],moves=[],frames=[13,16,16,24,26,26,30,38],
                  bend=dict(RightUpLeg=[0,15,15,53,46,46,21,0],Spine=13),
                  blade=[179,182,182,187,189,189,180,12],strikes=[3],cancel=6),
    # Hold the flying leg through the long window. Leave out the source's tumble on landing.
    'airKick': dict(HAND['DropKick'],moves=[],frames=[40,42,42,42,42,44,44,44,42,40],
                    bend=dict(Neck=36),
                    point=dict(RightUpLeg=(-9,.48),RightLeg=(-12,.52)),
                    blade=[186,190,190,190,190,189,189,189,190,186],strikes=[1],settle=False),

    # The katana returns to the saya for open-hand work.
    'jab': dict(HAND['PalmStrike1'],moves=['shade.palm'],frames=[21,21,26,27,46,52]),
    'crossFist': dict(HAND['PalmStrike2'],moves=[],frames=[15,15,21,22,44,52]),
    'cross': dict(HAND['ShadowPalmBurst'],moves=[],frames=[34,34,40,42,60,70],
                  blade=[157,157,184,187,176,12],strikes=[2],cancel=4,limb=('RightHand',.4)),
    'uppercut': dict(HAND['PalmStrike1'],moves=[],frames=[21,21,26,27,27,27,46,52],
                     bend=dict(RightArm=[15,15,-18,-32,-32,-32,0,0]),cancel=6),
    'crouchPunch': dict(HAND['PalmStrike2'],moves=[],frames=[15,15,21,22,52],
                        stand=dict(front=19,back=21,reach=.82),bend=dict(Spine=12)),
    'airPunch': dict(HAND['PalmStrike2'],moves=[],frames=[15,15,21,22,22,22,44,52],
                     bend=dict(RightArm=[-40,-40,17,29,29,29,6,0]),
                     point=dict(LeftUpLeg=(0,.72),LeftLeg=(-120,.7),RightLeg=(-145,.65)),
                     ground='body',cancel=6,settle=False),
    'groundPound': dict(source=SWORD['HeavyOverhead']['source'],frames=[9,15,21,21,27,27,27,51],
                        stand=dict(front=20,back=19,reach=.79,flat=True),
                        bend=dict(Spine=[0,0,0,0,27,27,27,0],RightArm=[0,0,0,0,-17,-17,-17,0]),ground='body',
                        kind='palm',limb=('RightHand',.45),strikes=[4],cancel=7),
    'throw': dict(HAND['ShadowPalmBurst'],moves=['throwWhiff'],frames=[8,34,40,40,40,42,42,42,60,70],
                  kind='palm',strikes=[2],cancel=8,shove=True),
}

# One of Kage's knockout finishers lands (Finishers.cs): the head snaps back, the knees go and he drops onto his back, as the sub-bosses do. The roll over
# the shoulders (280 to 284) is left out.
CLIPS['KnockOutLoser'] = dict(source='Finishers/KnockOut_Loser_mixamo', frames=[226,228,230,234,240,246,252,258,264,270,276,288,292,296], head='free',
                              ground=['foot']*7+['body']*7, blend=[10],
                              blade=[9,-4,16,28,24,16,6,-2,-6,-8,-4,0,0,0])

CHARACTER = dict(
    id='HollowShade', game='hollow_shade', size=1.07, clips=CLIPS,
    out='hollow-shade-render', dest='Roster/HollowShade', manifest='hollow_shade_anims.json',
    dress=('characters.hollow_shade_parts','ShadeCostume'),
    paint=dict(PAINT, dark=PAINT['shadow'], lacquer=PAINT['mid'], sole=PAINT['wrap'],
               rose=PAINT['rim'], crimson=PAINT['deep'], guard=PAINT['steel_dark']),
    head=dict(face='hollow_face',helmet='hood',offset=(0,-1.4,-.7)),
    limbs=dict(boot='boot',thigh=5.45,shin=3.8,sleeve=4.25,forearm=3.3),
    weapon=dict(model='shade_blade', hilt=(4.2,0), tip=(40.5,3.25), hold=(-10,-7)),
    portrait=(.049,-.006,.005),
    pads=dict(Hips=8.2,Spine1=7,Spine2=8,Head=10.2,RightLeg=5,LeftLeg=5),
)
