"""Hollow Flicker. Hold the wind-up, cut twice, leave the wrists hanging."""
from characters import breath
from characters.hollow_parts import PAINT
from moves_body import BACKWARD, CROUCH, CLIPS as BODY
from moves_sword import CLIPS as SWORD
from moves_unarmed import CLIPS as HAND

DAGGER = dict(model='fang',hilt=(4,0),tip=(24,0))
STAB = 'Agile/Stabbing'
DODGE = BODY['BackStep']['source']
SLASH = SWORD['LightCut2']['source']
CROSS = SWORD['LightCut1']['source']
RISE = SWORD['LightCut3']['source']
TRAIL = dict(LeftArm=(-135,.92),LeftForeArm=(-138,.94))


def burst(long):
    # Pull the near arm back across the body as the other knife comes through.
    source = [(0,SLASH,9),(11,SLASH,20),(15,CROSS,23),(21,CROSS,29),(22,CROSS,30)]
    frames = [0,6,6,10,11,15,21,22]
    blade = [202,170,170,169,178,145,5,-15]
    off = [8,67,67,3,-13,81,154,159]
    arm = [-65,-75,-75,-14,-23,-70,-131,-138]
    fore = [6,34,34,0,-9,34,164,164]
    weight = [.8,.94,.94,1,1,.68,.86,.88]
    far = [.6,.91,.91,.97,.97,.53,0,0]
    strikes = [3,6]
    if long:
        # A false stop. Freeze down by the knee before the final rising backhand.
        source += [(29,RISE,19),(43,RISE,33),(45,RISE,35),(77,RISE,67),(91,RISE,81)]
        frames += [29,29,29,43,45,45,77,91]
        blade += [222,222,222,22,67,67,153,202]
        off += [50,50,50,150,163,163,32,8]
        arm += [-60]*8
        fore += [6]*8
        weight += [0]*6+[.92,0]
        far += [0]*6+[.93,0]
        strikes.append(11)
    else:
        source += [(31,CROSS,39),(40,CROSS,68)]
        frames += [22,31,40]
        blade += [-15,156,202]
        off += [159,32,8]
        arm += [-138,-53,-61]
        fore += [164,-12,-10]
        weight += [.88,.93,.9]
        far += [0,.91,.65]
    return dict(source=source,frames=frames,kind='slash',blow='both',strikes=strikes,
                point=dict(LeftArm=(arm,weight),LeftForeArm=(fore,weight),
                           RightArm=(-142,far),RightForeArm=(-122,far)),
                blade=blade,off_blade=off)


CLIPS = {
    'Idle': dict(BODY['Idle'],frames=breath(1,13,24),pendulum=True,blend=[],
                 stand=dict(front=27,back=25,reach=.93,flat=True),
                 bend=dict(Spine=[17]*10+[18.5,21,22,21,18.5]+[17]*9,Neck=-8),   # it twitches at the top of the breath
                 point=dict(RightArm=(-153,.97),RightForeArm=(-96,.97),
                            LeftArm=(-74,.95),LeftForeArm=([6]*10+[9.9,16.4,19,16.4,9.9]+[6]*9,.97)),
                 blade=[202]*10+[197.8,190.8,188,190.8,197.8]+[202]*9,off_blade=[8]*10+[11.3,16.8,19,16.8,11.3]+[8]*9),
    'Walk': dict(BODY['Walk'],frames=[1,5,9,13,17,21,25,29],fps=15,
                 bend=dict(Spine=13,Neck=-7),
                 point=dict(RightArm=(-139,.86),RightForeArm=(-112,.9),
                            LeftArm=(-73,.92),LeftForeArm=(-11,.9)),
                 blade=[174,168,163,168,174,178,182,178],off_blade=[8,13,18,13,8,3,0,3]),
    'Run': dict(BODY['Run'],frames=[2,5,9,12,15,19],period=20,bend=dict(Spine=12),
                point=dict(RightArm=(-156,.92),RightForeArm=(-165,.95),
                           LeftArm=(-104,.85),LeftForeArm=(-132,.92)),
                blade=[173,176,181,173,176,181],off_blade=[218,214,209,218,214,209]),
    'Block': dict(BODY['Block'],moves=[],frames=[1,6,11,16,21],loop=False,fps=15,enter=True,
                  bend=dict(Spine=9,Neck=-5),
                  point=dict(RightArm=([-120,-94,-75,-64,-60],.93),RightForeArm=([-56,-24,-2,12,16],.97),
                             LeftArm=(-33,.93),LeftForeArm=(4,.96)),
                  blade=[155,115,82,60,48],off_blade=[50,73,97,114,124]),
    'HitRecoil': dict(BODY['HitRecoil'],blade=[202,162,149,157,178,202],off_blade=[8,19,8,4,12,8]),
    'Crouch': dict(BODY['Crouch'],frames=[1,10,19,28,37,46],period=64,bend=dict(Spine=8),
                   point=dict(RightArm=(-142,.9),RightForeArm=(-122,.9),
                              LeftArm=(-64,.85),LeftForeArm=(-10,.95)),
                   blade=[177,175,172,172,175,177],off_blade=[10,12,13,13,12,10]),
    'Jump': dict(BODY['Jump'],blade=[202,182,194,208,198,182,202],off_blade=[8,16,17,36,34,22,8],
                 point=dict(RightArm=(-130,.82),RightForeArm=(-121,.85),
                            LeftArm=(-42,.82),LeftForeArm=(6,.96))),
    'Parry': dict(BODY['Parry'],settle=True,blade=[22,63,45,32,68,202],off_blade=[65,117,97,73,44,8],
                  point=dict(RightArm=(-52,.9),RightForeArm=(10,.95),
                             LeftArm=(-31,.86),LeftForeArm=(2,.9))),
    'BackStep': dict(BODY['BackStep'],blade=[202,163,146,152,163,174,186,202],
                     off_blade=[8,17,8,6,13,21,27,8]),
    'Roll': dict(BODY['Roll'],ground=['foot']*2+['body']*6+['foot'],tuck=True,
                 blade=[202,183,195,155,90,16,7,158,202],off_blade=[8,32,27,117,167,199,184,32,8]),
    'Death': dict(source=BACKWARD,frames=[1,6,13,52,59,65,70,74,77,85,98],blend=[2],
                  ground=['foot']*4+['body']*7,head='free',dies=77,
                  bend=dict(Head=[0]*6+[10,25,26,23,20],Spine=[0]*9+[5,8]),
                  heel_drop=[0]*9+[5,7],blade=[202,167,165,122,116,112,137,160,186,184,186],
                  off_blade=[8,36,46,38,25,15,40,54,48,42,39]),
    # Join Death at exposure 8 (77), then reverse the last fall from exposure 10 (98).
    'Launched': dict(source=[(0,BACKWARD,9),(5,BACKWARD,16),(12,BACKWARD,26),(22,BACKWARD,77)],
                     frames=[0,4,8,12,17,22],ground='body',head='free',dies=22,cloth_offset=77-22,
                     bend=dict(Hips=[-6,-26,-51,-58,-28,0],Head=[0,0,0,0,12,26]),
                     blade=[202,142,124,131,152,186],off_blade=[8,36,61,85,67,48]),
    'GetUp': dict(source=[(0,BACKWARD,98),(12,BACKWARD,74),(18,CROUCH,1),(35,CROUCH,18)],
                  moves=['getUp','getUpFront'],frames=[0,5,10,14,18,24,30,35],wake=17,cloth_offset=98,
                  ground=['body']*5+['foot']*3,head='free',settle=True,heel_drop=[7,5,0,0,0,0,0,0],
                  bend=dict(Head=[20,23,26,10,0,0,0,0],Spine=[8,5,0,0,0,0,0,0]),
                  blade=[186,184,165,137,146,174,184,202],off_blade=[39,42,48,54,23,14,20,8]),

    'flicker.pair': burst(False),
    'flicker.echo': burst(True),
    'flicker.stab': dict(source=STAB,kind='thrust',moves=['flicker.lunge'],frames=[9,17,21,31,34,42,52,65],
                         blade=[202,137,86,2,0,-6,82,202],off_blade=[8,58,105,169,174,153,78,8],
                         point=TRAIL,strikes=[3]),
    'flicker.low': dict(SWORD['LightCut2'],moves=[],frames=[8,12,15,19,21,28,39,45],blow='off',
                        bend=dict(Spine=[9,14,22,26,28,19,8,0]),
                        point=dict(LeftArm=([-60,-95,-119,-42,-47,-74,-88,-61],.97),
                                   LeftForeArm=([0,12,27,-29,-32,-51,-24,-10],.98),
                                   RightArm=(-149,.94),RightForeArm=(-147,.97)),
                        blade=[202,176,151,155,161,171,184,202],off_blade=[8,22,7,-19,-21,-6,13,8],
                        strikes=[3],cancel=8),
    'flicker.kick': dict(HAND['FrontKick'],moves=[],frames=[12,16,16,24,24,26,30,38],
                         point=dict(LeftArm=(-42,.88),LeftForeArm=(24,.96)),
                         blade=[202,174,174,175,175,174,189,202],off_blade=[8,46,46,52,52,49,38,8],
                         strikes=[3],cancel=8),
    'flicker.step': dict(source=[(0,DODGE,3),(9,DODGE,12),(16,DODGE,5),(20,STAB,20),
                                 (31,STAB,31),(45,STAB,45),(55,STAB,65)],
                         frames=[0,5,9,9,16,20,26,31,34,40,47,55],kind='thrust',
                         blade=[202,157,148,148,127,86,25,2,0,-6,94,202],
                         off_blade=[8,13,8,8,48,105,151,169,174,156,92,8],strikes=[7],
                         point={arm:(a,[0]*4+[.5]+[w]*6+[0]) for arm,(a,w) in TRAIL.items()}),
    'flicker.rise': dict(SWORD['LightCut3'],moves=[],frames=[12,17,19,33,35,39,67,81],
                         point={arm:(a,[0]*6+[.92,0]) for arm,a in
                                (('LeftArm',-60),('LeftForeArm',6),('RightArm',-142),('RightForeArm',-122))},
                         blade=[202,212,222,22,67,91,153,202],off_blade=[8,38,50,150,163,155,32,8],
                         strikes=[3],cancel=8),
}

# One of Kage's knockout finishers lands (Finishers.cs): the head snaps back, the knees go and he drops onto his back, as the sub-bosses do. The roll over
# the shoulders (280 to 284) is left out.
CLIPS['KnockOutLoser'] = dict(source='Finishers/KnockOut_Loser_mixamo', frames=[226,228,230,234,240,246,252,258,264,270,276,288,292,296], head='free',
                              ground=['foot']*7+['body']*7, blend=[10],
                              blade=[202,184,166,146,126,116,120,134,150,166,178,184,186,186], off_blade=[8,28,42,40,32,24,22,30,40,48,46,42,40,39])

CHARACTER = dict(
    id='HollowFlicker',game='hollow_flicker',size=1.07*.94,clips=CLIPS,
    out='flicker-render',dest='Roster/HollowFlicker',manifest='hollow_flicker_anims.json',
    dress=('characters.hollow_flicker_parts','FlickerCostume'),
    paint=dict(PAINT,dark=PAINT['shadow'],lacquer=PAINT['mid'],sole=PAINT['wrap'],
               rose=PAINT['rim'],crimson=PAINT['deep'],guard=PAINT['steel_dark']),
    head=dict(face='visor',helmet='hood',offset=(0,-1.4,-.7)),
    limbs=dict(boot='boot',thigh=4.95,shin=3.45,sleeve=3.75,forearm=3),
    weapon=DAGGER,offhand=DAGGER,portrait=(.052,-.006,.005),
    pads=dict(Hips=8,Spine1=6.8,Spine2=7.8,Head=10.2,RightLeg=4.7,LeftLeg=4.7))
