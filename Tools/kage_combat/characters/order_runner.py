"""Order dagger courier. The right weapon exports Blade, the left exports Off."""
from characters.order_uniform import uniform
from moves_body import BACKWARD, CROUCH, CLIPS as BODY
from moves_sword import CLIPS as SWORD
from moves_unarmed import CLIPS as HAND

DAGGER = dict(model='dagger',hilt=(4,0),tip=(24,0))
DODGE = BODY['BackStep']['source']
STAB = 'Agile/Stabbing'
SLASH = SWORD['LightCut2']['source']
HORIZONTAL = SWORD['LightCut1']['source']
# Leave a clear silhouette behind the thrust, including the one after the dodge.
TRAIL = dict(LeftArm=(-135,.92),LeftForeArm=(-138,.94))

CLIPS = {
    'Idle': dict(BODY['Idle'],frames=[1,1,13,13,101,101],blend=[3,5],
                 stand=dict(front=27,back=26,reach=.92,flat=True),bend=dict(Spine=9),
                 point=dict(RightArm=(-145,.97),RightForeArm=(-104,.96),
                            LeftArm=(-61,.94),LeftForeArm=(-10,.94)),
                 blade=[164,164,168,168,165,165],off_blade=[28,28,31,31,29,29]),
    'Walk': dict(BODY['Walk'],frames=[1,5,9,13,17,21,25,29],fps=15,
                 blade=[168,165,162,165,168,171,174,171],off_blade=[17,19,22,19,17,15,13,15],
                 point=dict(RightArm=(-127,.8),RightForeArm=(-104,.85),
                            LeftArm=(-69,.88),LeftForeArm=(-16,.87))),
    'Run': dict(BODY['Run'],frames=[2,5,9,12,15,19],period=20,bend=dict(Spine=7),
                point=dict(RightArm=(-152,.9),RightForeArm=(-170,.95),
                           LeftArm=(-125,.9),LeftForeArm=(-142,.96)),
                blade=[176,179,183,176,179,183],off_blade=[212,210,206,212,210,206]),
    'Block': dict(BODY['Block'],moves=['runner.guard'],frames=[1,7,14,21,21],loop=False,fps=15,
                  point=dict(RightArm=(-62,.93),RightForeArm=(16,.97),
                             LeftArm=(-33,.93),LeftForeArm=(4,.96)),
                  blade=[12,24,43,48,48],off_blade=[50,78,112,124,124]),
    'HitRecoil': dict(BODY['HitRecoil'],blade=[164,156,149,157,164,164],off_blade=[28,19,8,4,12,28]),
    'Crouch': dict(BODY['Crouch'],frames=[1,10,19,28,37,46],period=64,
                   point=dict(RightArm=(-142,.9),RightForeArm=(-122,.9),
                              LeftArm=(-64,.85),LeftForeArm=(-10,.95)),
                   blade=[171,169,168,168,169,171],off_blade=[10,12,13,13,12,10]),
    'Jump': dict(BODY['Jump'],blade=[164,182,194,208,198,182,164],off_blade=[28,16,17,36,34,22,28],
                 point=dict(RightArm=(-130,.82),RightForeArm=(-121,.85),
                            LeftArm=(-42,.82),LeftForeArm=(6,.96))),
    'Parry': dict(BODY['Parry'],settle=True,blade=[22,63,45,32,68,164],off_blade=[65,117,97,73,44,28],
                  point=dict(RightArm=(-52,.9),RightForeArm=(10,.95),
                             LeftArm=(-31,.86),LeftForeArm=(2,.9))),
    'BackStep': dict(BODY['BackStep'],blade=[164,153,146,152,163,174,169,164],
                     off_blade=[28,17,8,6,13,21,27,28]),
    'Roll': dict(BODY['Roll'],ground=['foot']*2+['body']*6+['foot'],tuck=(25,46),
                 blade=[164,183,195,155,90,16,7,158,164],off_blade=[28,32,27,117,167,199,184,32,28]),
    'Death': dict(source=BACKWARD,frames=[1,6,13,52,59,65,70,74,77,85,98],blend=[2],
                  ground=['foot']*4+['body']*7,head='free',dies=77,
                  bend=dict(Head=[0]*6+[10,25,26,23,20],Spine=[0]*9+[5,8]),
                  heel_drop=[0]*9+[5,7],blade=[164,157,165,122,116,112,137,160,186,184,186],
                  off_blade=[28,36,46,38,25,15,40,54,48,17,10]),
    # Match both blades as well as the body at Death exposures 8 and 10.
    'Launched': dict(source=[(0,BACKWARD,9),(5,BACKWARD,16),(12,BACKWARD,26),(22,BACKWARD,77)],
                     frames=[0,4,8,12,17,22],ground='body',head='free',dies=22,
                     bend=dict(Hips=[-6,-26,-51,-58,-28,0],Head=[0,0,0,0,12,26]),
                     blade=[164,142,124,131,152,186],off_blade=[28,36,61,85,67,48]),
    'GetUp': dict(source=[(0,BACKWARD,98),(12,BACKWARD,74),(18,CROUCH,1),(35,CROUCH,18)],
                  moves=['getUp','getUpFront'],frames=[0,5,10,14,18,24,30,35],wake=17,
                  ground=['body']*5+['foot']*3,head='free',settle=True,heel_drop=[7,5,0,0,0,0,0,0],
                  bend=dict(Head=[20,23,26,10,0,0,0,0],Spine=[8,5,0,0,0,0,0,0]),
                  blade=[186,184,165,137,146,174,172,164],off_blade=[10,17,48,54,23,14,20,28]),

    'runner.cut': dict(SWORD['LightCut1'],moves=[],frames=[14,18,20,29,30,49,68],
                       blade=[165,171,178,5,-15,-20,164],off_blade=[29,48,69,135,144,148,28],
                       strikes=[3],cancel=5),
    # The left dagger leads. Pull it clear as the horizontal cut crosses back.
    'runner.burst': dict(source=[(0,SLASH,9),(11,SLASH,20),(15,HORIZONTAL,23),
                                 (21,HORIZONTAL,29),(31,HORIZONTAL,39),(40,HORIZONTAL,68)],
                         frames=[0,4,7,10,11,15,21,22,31,40],kind='slash',blow='both',
                         point=dict(LeftArm=([-65,-75,-57,-14,-23,-70,-131,-138,-53,-61],
                                             [.8,.87,.93,1,1,.65,.8,.85,.95,.9]),
                                    LeftForeArm=([6,34,26,0,-9,34,164,164,-12,-10],
                                                 [.8,.95,.95,1,1,.7,.8,.85,.97,.9]),
                                    RightArm=(-142,[.6,.85,.95,.98,.97,.55,0,0,.93,.6]),
                                    RightForeArm=(-122,[.6,.85,.95,.98,.97,.55,0,0,.94,.6])),
                         blade=[164,174,184,184,171,140,5,-15,171,164],
                         off_blade=[28,56,58,3,-13,81,154,159,32,28],strikes=[3,6],cancel=10),
    'runner.stab': dict(source=STAB,kind='thrust',frames=[9,17,21,31,34,42,52,65],
                        blade=[164,130,86,2,0,-6,72,164],off_blade=[28,58,105,169,174,153,78,28],
                        point=TRAIL,strikes=[3],cancel=8),
    'runner.rise': dict(SWORD['LightCut3'],moves=[],frames=[12,17,19,33,35,39,67,81],
                        blade=[164,199,222,22,67,91,126,164],off_blade=[28,38,50,150,163,155,75,28],
                        strikes=[3],cancel=8),
    'runner.kick': dict(HAND['FrontKick'],moves=[],frames=[12,16,16,24,24,26,30,38],
                        blade=[164,174,174,195,195,184,169,164],off_blade=[28,46,46,80,80,61,45,28],
                        strikes=[3],cancel=8),
    # Recoil on the back foot, spring in off it and stab past the lead knee.
    'runner.slip': dict(source=[(0,DODGE,3),(9,DODGE,12),(16,DODGE,5),(20,STAB,20),
                                (31,STAB,31),(45,STAB,45),(55,STAB,65)],
                        frames=[0,5,9,13,16,20,26,31,34,40,47,55],kind='thrust',
                        blade=[164,157,148,141,127,86,25,2,0,-6,70,164],
                        off_blade=[28,13,8,21,48,105,151,169,174,156,92,28],strikes=[7],cancel=12,
                        point={arm:(angle,[0]*4+[.5]+[weight]*6+[0]) for arm,(angle,weight) in TRAIL.items()}),
    'runner.low': dict(SWORD['LightCut2'],moves=[],frames=[8,12,15,19,21,28,39,45],blow='off',
                       bend=dict(Spine=[5,12,22,26,28,19,8,0]),
                       point=dict(LeftArm=([-60,-95,-119,-42,-47,-74,-88,-61],.97),
                                  LeftForeArm=([0,12,27,-29,-32,-51,-24,-10],.98),
                                  RightArm=(-149,.94),RightForeArm=(-147,.97)),
                       blade=[164,156,151,155,161,171,169,164],off_blade=[28,22,7,-19,-21,-6,13,28],
                       strikes=[3],cancel=8),
}

CHARACTER = dict(
    id='OrderRunner',game='order_runner',size=1.07*.97,clips=CLIPS,
    out='runner-render',dest='Roster/OrderRunner',manifest='order_runner_anims.json',
    smooth=('Idle','Walk','Run','Death','Launched','GetUp','Crouch','Jump','Parry','BackStep','Roll'),
    dress=('characters.order_runner_parts','RunnerCostume'),
    head=dict(face='veil',offset=(0,-1,-.7)),portrait=(.053,-.004,.004),
    weapon=DAGGER,offhand=DAGGER,**uniform(coat=13,shoulders=False,rows=2,lace=8))
