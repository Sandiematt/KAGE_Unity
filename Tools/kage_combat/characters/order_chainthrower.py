"""The Order Chainthrower: a chain-sickle soldier who lashes from range. Attack keys are MoveDef ids.

The clip field chain places the sickle in a cast (order_chainthrower_parts.py). Its positions are mm from his hips and
the deck: 50.2 mm is a metre of the game. An exposure that must differ from its neighbour needs its own source frame.
"""
from math import cos, sin, radians, degrees, atan2

from characters import breath, level
from characters.order_uniform import uniform
from moves_body import BACKWARD, CROUCH, CLIPS as BODY
from moves_sword import CLIPS as SWORD
from moves_unarmed import CLIPS as HAND

SLIDE = SWORD['SlideSlash']['source']
CAST = 'Pro Magic Pack/Standing 1H Magic Attack 01'


def uniq(frames):
    """The same source frames, nudged apart, so that the chain may move while the body holds. Far enough that the drawings between them differ."""
    out, last = [], max(frames)
    for f in frames:
        g = f
        while g in out:
            g = round(g-.12 if f==last else g+.12,3)
        out.append(g)
    return out


def wheel(centre, rx, rz, degrees_, flip=False, bow=5.5):
    """The sickle on its way round an ellipse about centre (ahead, up), held there by its grip, handle along its path. between() turns it on from one
    such entry to the next, so the last value keeps the wheel."""
    a = radians(degrees_)
    ahead, up = centre[0]+rx*cos(a), centre[1]+rz*sin(a)
    h = atan2(rz*cos(a),-rx*sin(a))
    # From the grip to the point (19, -15.6), turned with the handle.
    return (ahead+19*cos(h)+15.6*sin(h),up+19*sin(h)-15.6*cos(h),degrees(h),bow,flip,(centre,rx,rz,degrees_))


def between(a, b, t):
    """The chain a part t of the way from one entry to the next: on round its wheel, or straight, turned the shorter way."""
    if not (isinstance(a,tuple) and isinstance(b,tuple)):
        return a if t<.5 else b
    bow = a[3]+(b[3]-a[3])*t
    if len(a)>5 and len(b)>5 and a[5][:3]==b[5][:3]:
        return wheel(*a[5][:3],a[5][3]+(b[5][3]-a[5][3])*t,flip=a[4],bow=bow)
    turn = (b[2]-a[2]+180)%360-180
    return (a[0]+(b[0]-a[0])*t,a[1]+(b[1]-a[1])*t,a[2]+turn*t,bow,(a if t<.5 else b)[4])


# The lash: the sickle whirls in an upright wheel behind the raised fist, then goes out flat at the chest.
LASH = [None,None,
        wheel((-37,86),21,21,95,bow=8),wheel((-37,86),21,21,-30,bow=8),wheel((-37,86),21,21,-150,bow=8),
        (105,56,9,0,False),(104,55,7,1.5,False),
        (88,49,12,7,False),(62,44,22,9,False),(40,46,40,7,False),(26,50,48,4,False),None,None,None]
# The snare: a wide flat wheel over his head, then low along the deck, blade up to hook an ankle and drag.
SNARE = [None,
         wheel((2,108),31,8,160,bow=7),wheel((2,108),31,8,40,bow=7),wheel((2,108),31,8,-80,bow=7),
         wheel((2,108),31,8,-200,bow=7),wheel((2,108),31,8,-320,bow=7),
         (106,20,0,0,True),(105.5,20,0,.5,True),(105,20,0,1,True),
         (82,19.5,0,3,True),(58,19.5,0,4,True),(36,21,5,4,True),(22,26,20,2,True),None,None]

CLIPS = {
    'Idle': dict(BODY['Idle'],frames=breath(1,13,24),pendulum=True,blend=[],
                 stand=dict(front=25,back=25,reach=.95,flat=True),bend=dict(Spine=-1),
                 point=dict(RightArm=(-78,.92),RightForeArm=(-24,.95),
                            LeftArm=(-70,.9),LeftForeArm=(-18,.9)),
                 blade=[-6]*24),
    'Walk': dict(BODY['Walk'],frames=[1,5,9,13,17,21,25,29],fps=15,blade=[-4,-2,0,-2,-4,-6,-7,-6],
                 point=dict(RightArm=(-80,.8),RightForeArm=(-22,.8),LeftArm=(-84,.7),LeftForeArm=(-30,.7))),
    'Run': dict(BODY['Run'],frames=[2,5,9,12,15,19],period=20,blade=[196,192,190,196,192,190],
                point=dict(RightArm=(-140,.8),RightForeArm=(-160,.85),LeftArm=(-70,.6),LeftForeArm=(-20,.6))),
    # The loop drawn tight across him: a blow on the guard rings on the links.
    'Block': dict(BODY['Block'],moves=[],enter=True,frames=uniq([1,7,12,16,19,22]),
                  point=dict(RightArm=(-22,.97),RightForeArm=(56,.97),LeftArm=(-64,.95),LeftForeArm=(-14,.95)),
                  chain=[None,None,'taut','taut','taut','taut'],
                  blade=[10,32,50,61,67,70],loop=False,fps=15),
    'HitRecoil': dict(BODY['HitRecoil'],blade=[0,14,24,28,16,-2]),
    'Crouch': dict(BODY['Crouch'],frames=[1,10,19,28,37,46],period=64,blade=[-6,-5,-4,-4,-5,-6],
                   point=dict(RightArm=(-68,.8),RightForeArm=(5,.9),LeftArm=(-72,.8),LeftForeArm=(-14,.9))),
    # The loop snapped tight as he turns the blow aside.
    'Parry': dict(BODY['Parry'],settle=True,blade=[24,55,35,29,25,-6],chain=[None,'taut','taut','taut',None,None],
                  point=dict(RightArm=(-40,.9),RightForeArm=(28,.95),LeftArm=(-58,.9),LeftForeArm=(-12,.9))),
    'BackStep': dict(BODY['BackStep'],blade=[-6,6,14,18,14,6,-2,-6],
                     point=dict(RightArm=(-58,.95),RightForeArm=(-2,.95),LeftArm=(-72,.85),LeftForeArm=(-20,.85))),
    'Jump': dict(BODY['Jump'],blade=[-6,12,24,28,18,0,-6],
                 point=dict(RightArm=(-60,.6),RightForeArm=(-20,.6))),
    'Roll': dict(source=[(0,SLIDE,21),(6,SLIDE,25),(14,SLIDE,29),(20,CROUCH,4),(28,CROUCH,18)],
                 frames=[0,4,8,12,16,20,24,28],moves=['roll'],ground=['body']*6+['foot']*2,
                 blade=[194,198,205,208,195,180,153,-6],cancel=7,enter=True,settle=True),

    # The Footman's fall and rise: Launched ends on the pose Death holds as he tips over (frame 77), and GetUp starts
    # on the last one.
    'Death': dict(source=BACKWARD,frames=[1,6,13,52,59,65,70,74,77,85,98],blend=[2],
                  ground=['foot']*4+['body']*7,head='free',dies=77,
                  bend=dict(Head=[0]*6+[10,25,26,23,20],Spine=[0]*9+[5,8]),
                  heel_drop=[0]*9+[5,7],blade=[-6,-14,21,32,23,16,-6,-12,3,-10,-12]),
    'Launched': dict(source=[(0,BACKWARD,9),(5,BACKWARD,16),(12,BACKWARD,26),(22,BACKWARD,77)],
                     frames=[0,4,8,12,17,22],ground='body',head='free',dies=22,
                     bend=dict(Hips=[-6,-26,-51,-58,-28,0],Head=[0,0,0,0,12,26]),
                     blade=[0,12,24,30,4,3]),
    'GetUp': dict(source=[(0,BACKWARD,98),(12,BACKWARD,74),(18,CROUCH,1),(35,CROUCH,18)],
                  moves=['getUp','getUpFront'],frames=[0,5,10,14,18,24,30,35],wake=5,
                  ground=['body']*5+['foot']*3,head='free',settle=True,heel_drop=[7,5,0,0,0,0,0,0],
                  bend=dict(Head=[20,23,26,10,0,0,0,0],Spine=[8,5,0,0,0,0,0,0]),
                  blade=[-12,-8,0,-2,10,12,4,-6]),

    # ---- close in: the sickle and a boot -----------------------------------------------------------------------
    # Drawn back by the ear and reaped level across.
    'chainthrower.cut': level(-6,dict(SWORD['LightCut1'],moves=[],frames=[14,18,20,29,30,49,68],
                             blade=[130,150,160,4,-24,-10,-6],strikes=[3],cancel=5)),
    # Up over the head, held, then hooked down into the deck.
    'chainthrower.chop': dict(SWORD['HeavyOverhead'],moves=[],frames=[9,13,18,18.002,25,27,27.002,39,47,57],
                              blade=[30,95,128,128,-10,-42,-42,-20,-8,-6],strikes=[4],cancel=10),
    # From a low crouch the hook comes up past the chin.
    'chainthrower.rise': level(-6,dict(SWORD['LightCut3'],moves=[],frames=[12,17,19,33,35,39,67,81],
                              blade=[196,208,214,30,66,76,20,-6],strikes=[3],cancel=8)),
    'chainthrower.shove': dict(HAND['FrontKick'],moves=[],frames=[12,16,16.002,24,24.002,26,30,38],
                               blade=[134,154,154,164,164,150,90,-6],strikes=[3],cancel=8),

    # ---- at range ----------------------------------------------------------------------------------------------
    'chainthrower.lash': dict(
        source=CAST,kind='thrust',frames=uniq([1,9,13,13,13,26,27,27,33,39,44,48,56,62]),
        blade=[-6,40,80,80,80,4,4,0,0,0,0,0,-4,-6],strikes=[5],cancel=14,limb=None,chain=LASH,
        point=dict(RightArm=([-78,70,104,104,104,14,13,8,-2,-20,-40,-62,-74,-78],[0,.95,1,1,1,1,1,1,1,.95,.9,.9,.8,.7]),
                   RightForeArm=([-24,110,142,142,142,14,14,14,18,36,54,40,0,-24],[0,.95,1,1,1,1,1,1,1,.95,.9,.9,.8,.7]),
                   LeftArm=(-58,[0,.8,.9,.9,.9,.8,.8,.8,.8,.8,.8,.8,.6,0]),
                   LeftForeArm=(-8,[0,.8,.9,.9,.9,.8,.8,.8,.8,.8,.8,.8,.6,0])),
        stand=dict(front=30,back=25,reach=.93,flat=True),
        bend=dict(Spine=[-2,-8,-12,-12,-12,18,19,16,12,8,4,2,0,0])),
    'chainthrower.snare': dict(
        source=[(0,CAST,1),(12,CAST,13),(22,CAST,21),(24,CROUCH,1),(30,CROUCH,3),(36,CROUCH,6),(42,CROUCH,17)],
        kind='low',frames=uniq([0,6,12,12,12,12,24,24,24,30,32,34,36,39,42]),      # out to its length for as long as it can catch him
        blade=[-6,70,80,80,80,80,0,0,0,0,0,0,0,-4,-6],strikes=[6],cancel=15,chain=SNARE,
        point=dict(RightArm=([-78,66,88,88,88,88,-28,-28,-28,-34,-42,-52,-64,-74,-78],[0,.9,1,1,1,1,1,1,1,1,1,1,.9,.8,.6]),
                   RightForeArm=([-24,96,86,86,86,86,-24,-24,-24,-10,6,18,8,-10,-24],[0,.9,1,1,1,1,1,1,1,1,1,1,.9,.8,.6]),
                   LeftArm=(-50,[0,.7,.8,.8,.8,.8,.9,.9,.9,.9,.9,.8,.7,.4,0]),
                   LeftForeArm=(-16,[0,.7,.8,.8,.8,.8,.9,.9,.9,.9,.9,.8,.7,.4,0]))),
}

CHARACTER = dict(
    id='OrderChainthrower', game='order_chainthrower', size=1.07*.98, canvas=1.55, clips=CLIPS,
    out='chain-render', dest='Roster/OrderChainthrower', manifest='order_chainthrower_anims.json',
    dress=('characters.order_chainthrower_parts','ChainCostume'),
    head=dict(face='menpo',helmet='patrol_hat',offset=(0,-1,-.7)),
    weapon=dict(model='kama',hilt=(0,0),tip=(19,-15.6)), offhand=dict(model='fundo',hilt=(0,0),tip=(6,0)),
    two_hands=0, portrait=(.056,-.004,.004),
    tassets=dict(count=6,length=11.5,rows=3,lace=4), **uniform(coat=0,shoulders=False,rows=2,lace=9))
CHARACTER['pads'] = dict(CHARACTER['pads'],Head=16.5,Hips=11.5)       # the rim of the wide hat, the plates
