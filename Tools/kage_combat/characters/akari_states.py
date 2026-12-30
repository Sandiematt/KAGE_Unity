"""Akari between the blows."""
from characters import breath
from falls import falls, impaled


def track(n, value):
    """A number, one per exposure, or keys by exposure. Hold the ends."""
    if not isinstance(value,dict):
        return value if isinstance(value,list) else [value]*n
    keys = sorted(value)
    out = []
    for i in range(n):
        a = max((k for k in keys if k<=i), default=keys[0])
        b = min((k for k in keys if k>=i), default=keys[-1])
        out.append(value[a] if a==b else value[a]+(value[b]-value[a])*(i-a)/(b-a))
    return out


def aim(n, right=None, left=None, weight=.95, **bones):
    """Arm keys are (upper arm, forearm) in degrees up from ahead. A bone can have a weight of its own."""
    point = {}
    for side,keys in (('Right',right),('Left',left)):
        if keys:
            for j,part in enumerate(('Arm','ForeArm')):
                point[side+part] = track(n,{k:v[j] for k,v in keys.items()}),track(n,weight)
    for name,(angle,w) in bones.items():
        point[name] = track(n,angle) if isinstance(angle,dict) else angle,track(n,w)
    return point


def pose(source, frames, **fields):
    spec = dict(source=source, frames=frames, fps=15, cancel=len(frames), wind=.09, enter=True, settle=True)
    for k,v in fields.items():
        spec[k] = track(len(frames),v) if isinstance(v,dict) and k not in ('point','bend','stand') else v
    return spec


LOW, CHEEK = (-142,-78), (-62,23)
IDLE = dict(source='Pro Sword and Shield Pack/sword and shield idle', frames=breath(1,13), loop=True,
            pendulum=True, calm=.5, fps=12, cancel=0, wind=.03,
            stand=dict(front=23, back=23, reach=.985, flat=True), bend=dict(Spine=-6),
            point=dict(RightArm=(LOW[0],.95), RightForeArm=(LOW[1],.95), LeftShoulder=(-34,.6),
                       LeftArm=(CHEEK[0],.95), LeftForeArm=(CHEEK[1],.95)))
CLIPS = {'Idle': IDLE, 'Idle@crimson': dict(IDLE, stance='crimson', wind=.18),
         'Idle@demon': dict(IDLE, stance='demon', wind=.32)}

def stride(take, period, right, left, n=12, **fields):
    return pose('akari:'+take,[1]+[1+period*i/n for i in range(1,n)],period=period,loop=True,
                enter=False, settle=False, fps=12, cancel=0, point=aim(n,right,left,**fields.pop('feet',{})), **fields)


CLIPS.update({
    'Walk': stride('walking',29,
                   {0:(-122,-31),3:(-139,-48),6:(-124,-32),9:(-106,-18),12:(-122,-31)},
                   {0:(-54,37),3:(-46,28),6:(-54,37),9:(-67,45),12:(-54,37)},
                   bend=dict(Spine=6), feet=dict(RightFoot=(None,1.),LeftFoot=(None,1.))),
    'WalkBack': stride('Walking Backwards',29,
                       {0:(-128,-34),3:(-112,-16),6:(-125,-31),9:(-140,-47),12:(-128,-34)},
                       {0:(-52,36),3:(-64,51),6:(-56,39),9:(-44,33),12:(-52,36)},
                       stance_yaw=3, chest_yaw=18, head_yaw=3, swing=True, wind=-.06,
                       feet=dict(RightFoot=(None,1.),LeftFoot=(None,1.))),
    # Both boots leave the deck between strides. Let the hips carry on rising through the splits.
    'Run': stride('Run Forward',18,
                  {0:(-111,5),4:(-53,39),9:(-105,3),13:(-159,-85),18:(-111,5)},
                  {0:(-114,-30),4:(-149,-82),9:(-80,12),13:(-52,35),18:(-114,-30)},
                  n=18,wind=.33,ground=['foot']*3+[7,16,10,4]+['foot']*4+[4,17,16,12,5]+['foot']*2),
    'Block': pose('akari:standing idle',[1,9,20,32,45,54],settle=False,cancel=0,
                  stand=dict(front=23,back=23,reach=[.985,.966,.945,.933,.938,.942],flat=True),
                  point=aim(6,{0:LOW,1:(-95,-13),2:(-49,40),3:(-26,54),5:(-31,57)},
                            {0:CHEEK,1:(-48,31),3:(-26,77),5:(-34,74)}),
                  bend=dict(Spine=[-6,-3,1,3,4,4])),
    'Parry': pose('Unarmed/Punch Combo',[1,4,7,10,13,16,19],cancel=4,
                  stand=dict(front=23,back=23,reach=.97,flat=True),stance_yaw=55,chest_yaw=[43,27,42,73,74,56,43],
                  point=aim(7,{0:LOW,1:(-101,14),3:(-75,57),4:(-98,40),6:LOW},
                            {0:CHEEK,1:(-66,44),2:(-38,72),3:(-12,45),4:(-16,2),6:CHEEK})),
    'Crouch': pose([(0,'akari:Female Crouch Pose',1),(8,'akari:Female Crouch Pose',2)],[0,2,4,6,8],
                   settle=False,cancel=0,stance_yaw=48,chest_yaw=38,ground='body',bend=dict(Spine=-21),
                   point=aim(5,{0:LOW,3:(-112,5)},{0:CHEEK,3:(-44,34)},
                             RightUpLeg=(-88,.97),RightLeg=(-203,.995),RightFoot=(-127,.99),
                             LeftUpLeg=(-7,.99),LeftLeg=(-97,.99),LeftFoot=(-42,.98))),
    'Jump': pose('akari:jump',[8,13,18,21,24,26,28,30,33,37,41,44],
                 # In mm over the deck, so that her hips go up and down once and not with every bend of her knees.
                 ground=['body','body',-5,-4,3,18,6,-3,-3.5,'foot','foot','foot'],cancel=1,wind={0:.10,3:.26,7:.34,11:.12},
                 point=aim(12,{0:LOW,1:(-143,-105),3:(-165,-182),6:(-184,-185),9:(-156,-144),11:LOW},
                           {0:CHEEK,1:(-58,-12),3:(-21,44),6:(-9,46),8:(-16,31),9:(-40,-25),11:CHEEK})),
    # Turn back at the hit, before the take falls to one knee.
    'HitRecoil': pose([(0,'akari:Hit Reaction',1),(4,'akari:Hit Reaction',10),(8,'akari:Hit Reaction',9),
                       (16,'akari:Hit Reaction',3)],list(range(0,17,2)),head_yaw={0:2,2:8,5:4,8:2},
                      wind={0:.07,3:-.18,6:.12,8:.07},cancel=7,
                      stand=dict(front=23,back=23,flat=True,reach=[.985,.988,.995,.978,.935,.924,.95,.971,.985]),
                      stance_yaw={0:50,3:33,6:46,8:50},chest_yaw={0:43,2:11,5:56,8:43},
                      point=aim(9,{0:LOW,2:(-168,-196),4:(-144,-169),6:(-131,-98),8:LOW},
                                {0:CHEEK,2:(-68,28),4:(-62,-20),6:(-68,-15),8:CHEEK},weight=.84)),
    'BackStep': pose('Agile/Standing Dodge Backward',[9,11,13,15,17,19,22,25,28],
                     cancel=7,wind={0:.02,4:-.17,8:.06},ground=['foot',0,2,5,7,5,1,0,'foot'],
                     point=aim(9,{0:LOW,2:(-102,-42),5:(-137,-101),8:LOW},{0:CHEEK,4:(-35,12),6:(-40,17),8:CHEEK})),
    'Roll': pose('Agile/Stand To Roll',[3,10,15,20,24,28,31,34,37,40,44,48,54,63],
                 head='free',ground='body',cancel=12,wind=.21),
})


def down():
    clips = falls(nod=7,sag=3,death=dict(enter=True,stance='demon'), launched=dict(enter=True), loser=dict(enter=True,stance='demon'))
    death = clips['Death']
    kip = 'akari:Kip Up'
    n = 15
    clips['GetUp'] = pose([(0,death['source'],death['frames'][-1]),(4,kip,1),(13,kip,24),(19,kip,36),(30,kip,62)],
                          [0,2,4,6,8,10,12,14,16,18,20,22,24,27,30],
                          wind={0:0,5:.12,9:.37,14:.04},enter=False,head='free',ground=['body']*11+['foot']*4,
                          bend={k:track(n,{0:v[-1],2:0}) for k,v in death['bend'].items()},
                          point={k:(angles[-1],track(n,{0:1,1:.54,2:0})) for k,(angles,_) in death['point'].items()})
    return clips


CLIPS.update(down())
CLIPS.update({
    'Kneel': pose('Pro Sword and Shield Pack/sword and shield death (2)',[46,49,52,57,62,69,75,80,85],
                  ground='body',head='free',settle=False,enter=False,rings=0,off_rings=1,wrist=True,
                  stance_yaw=39,chest_yaw=35,bend=dict(Neck=[0,0,7,9,12,15,17,18,18]),
                  point=aim(9,{0:LOW,3:(-121,-85),8:(-102,-82)},{0:CHEEK,3:(-69,-34),8:(-61,-10)})),
    'Impaled': impaled(enter=True,stance='demon'),
})

for stance,names in (
    ('crimson','Walk WalkBack Run Jump BackStep Block HitRecoil'),
    ('demon','Walk WalkBack Run Crouch Jump Roll BackStep Block Parry HitRecoil Launched GetUp'),
):
    for name in names.split():
        CLIPS[name+'@'+stance] = dict(CLIPS[name],stance=stance)
