"""The Order's cutter. Each attack key is its MoveDef id, with a four-frame beat."""
from characters.order_uniform import uniform
from moves_body import BACKWARD, CROUCH, CLIPS as BODY
from moves_sword import CLIPS as SWORD
from moves_unarmed import CLIPS as HAND

SLIDE = SWORD['SlideSlash']['source']

CLIPS = {
    'Idle': dict(BODY['Idle'], frames=[1,1,13,13,101,101], blend=[3,5], blade=[20,20,22,22,21,21],
                 stand=dict(front=23,back=24,reach=.97,flat=True), bend=dict(Spine=-3),
                 point=dict(RightArm=(-61,.94),RightForeArm=(-12,.95),
                            LeftArm=(-114,.82),LeftForeArm=(-12,.86))),
    'Walk': dict(BODY['Walk'],frames=[1,5,9,13,17,21,25,29],fps=15,blade=[24,26,28,26,24,22,21,22]),
    'Run': dict(BODY['Run'],frames=[2,5,9,12,15,19],period=20,
                blade=[192,189,186,192,189,186]),
    'Block': dict(BODY['Block'],moves=['footman.guard'],frames=[1,8,15,22,22,22],
                  point=dict(RightArm=(-77,.88),RightForeArm=(-9,.95)),
                  blade=[26,43,56,61,61,61],loop=False,fps=15),
    'HitRecoil': dict(BODY['HitRecoil'],blade=[18,24,32,36,29,20]),
    'Crouch': dict(BODY['Crouch'],frames=[1,10,19,28,37,46],period=64,blade=[7,8,9,9,8,7],
                   point=dict(RightArm=(-68,.8),RightForeArm=(5,.9))),
    'Jump': dict(BODY['Jump'],blade=[18,26,31,27,21,12,20]),
    'Parry': dict(BODY['Parry'],blade=[24,55,35,29,25,21],settle=True,
                  point=dict(RightArm=(-57,.9),RightForeArm=(1,.95))),
    'BackStep': dict(BODY['BackStep'],blade=[18,13,7,5,7,12,18,20]),
    # Katana's roll is a forward slide. Leave the source before the slash and rise from a crouch.
    'Roll': dict(source=[(0,SLIDE,21),(6,SLIDE,25),(14,SLIDE,29),(20,CROUCH,4),(28,CROUCH,18)],
                 frames=[0,4,8,12,16,20,24,28],moves=['roll'],ground=['body']*6+['foot']*2,
                 blade=[194,198,205,208,195,180,153,20],
                 cancel=7,settle=True),

    # The backward fall has a long pause before he buckles. Cut across it.
    # Death 8/11 and the launch end both use frame 77. His eyes reopen as he sits up.
    'Death': dict(source=BACKWARD,frames=[1,6,13,52,59,65,70,74,77,85,98],blend=[2],
                  ground=['foot']*4+['body']*7,head='free',dies=77,
                  bend=dict(Head=[0]*6+[10,25,26,23,20],Spine=[0]*9+[5,8]),
                  heel_drop=[0]*9+[5,7],blade=[8,-6,21,32,23,16,-6,-12,3,-10,-19]),
    'Launched': dict(source=[(0,BACKWARD,9),(5,BACKWARD,16),(12,BACKWARD,26),(22,BACKWARD,77)],
                     frames=[0,4,8,12,17,22],ground='body',head='free',dies=22,
                     bend=dict(Hips=[-6,-26,-51,-58,-28,0],Head=[0,0,0,0,12,26]),
                     blade=[12,20,28,22,4,3]),
    'GetUp': dict(source=[(0,BACKWARD,98),(12,BACKWARD,74),(18,CROUCH,1),(35,CROUCH,18)],
                  moves=['getUp','getUpFront'],frames=[0,5,10,14,18,24,30,35],wake=5,
                  ground=['body']*5+['foot']*3,head='free',settle=True,heel_drop=[7,5,0,0,0,0,0,0],
                  bend=dict(Head=[20,23,26,10,0,0,0,0],Spine=[8,5,0,0,0,0,0,0]),
                  blade=[-19,-10,3,-6,19,25,22,20]),

    # A level draw back, a high held guard and a deep low chamber respectively.
    'footman.cut': dict(SWORD['LightCut1'],moves=[],frames=[14,18,20,20,29,30,30,30,49,68],
                        blade=[134,158,172,172,4,-19,-19,-19,8,20],strikes=[4],cancel=6),
    'footman.overhead': dict(SWORD['HeavyOverhead'],moves=[],
                             frames=[9,13,18,18,18,18,25,27,27,27,27,39,47,57],
                             blade=[-4,80,151,151,151,151,-19,-46,-46,-46,-46,-14,8,20],
                             strikes=[6],cancel=14),
    'footman.rise': dict(SWORD['LightCut3'],moves=[],frames=[12,17,19,19,33,35,35,39,39,67,81],
                         blade=[188,211,222,222,22,78,78,87,87,22,20],strikes=[4],cancel=11),
    # The point stays on line for the step. The boot chambers with the blade behind him.
    'footman.thrust': dict(SWORD['Thrust'],moves=[],frames=[13,16,19,19,19,27,31,31,42,42,67,73],
                           blade=[9,5,3,3,3,-6,-9,-9,0,0,19,20],strikes=[5],cancel=12),
    'footman.kick': dict(HAND['FrontKick'],moves=[],frames=[12,16,16,24,24,26,30,38],
                         blade=[154,180,180,192,192,185,169,20],strikes=[3],cancel=8),
}

CHARACTER = dict(
    id='OrderFootman', game='order_footman', size=1.07, clips=CLIPS,
    out='footman-render', dest='Roster/OrderFootman', manifest='order_footman_anims.json',
    smooth=('Idle','Walk','Run','Death','Launched','GetUp','Crouch','Jump','Parry','BackStep','Roll'),
    dress=('characters.order_footman_parts','FootmanCostume'),
    head=dict(face='fox',helmet='patrol_hat',offset=(0,-1,-.7)),
    weapon=dict(model='cutter',hilt=(4,0),tip=(37,1.375),hold=(-8,-6.5)),
    portrait=(.053,-.004,.004), **uniform())
