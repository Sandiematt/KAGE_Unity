"""What Corrupted Rem does between his blows, in his three stances: he walks, runs, steps back, guards, turns a blow aside, is hit, falls, gets up, and catches himself on one palm.

Plain is phase I, both hands on Zankyo. @siphon has it in his right hand alone, the other one hooked. @hollow hangs a hand over the deck, his feet pointing at it.
A state has a version of its own only where the plain one would put the sword into the other hand or him back on his feet. Jump, Roll, Crouch and the falls have none.
His legs are as long as those of the takes, so their own steps hold on the deck. His head stays in profile in all of them: in a fall and in the roll it turns in the picture, nod degrees.
"""
from math import cos, pi

from characters import breath
from characters.corrupted_rem import AHEAD, CAST, FAMILY, GREAT, SHIELD
from falls import BACKWARD, falls, impaled

AXE, MAGIC, AGILE = 'Pro Melee Axe Pack/', 'Pro Magic Pack/Standing ', 'Agile/'
JUMP, KIP, CROUCH = 'Action Adventure Pack/jumping up', 'Takashi/Kip Up', AXE+'crouch to standing idle'
IDLE, SHIELDED, FLOATS = GREAT+'idle', SHIELD+'idle (4)', CAST+'Floating'

# How he carries it in each stance: blade, right arm, left arm, and how he stands (corrupted_rem.py).
ONE, TWO, THREE = (-47,(-71,-66),(-70,-66)), (-16,(-111,-51),(-56,-25)), (-60,(-122,-92),(-60,-50))
STAND = lambda front=7.5, back=6.5, reach=.992, splay=(20,40), **more: dict(front=front,back=back,reach=reach,flat=True,splay=splay,**more)
HANGS = dict(RightUpLeg=-97,RightLeg=-116,RightFoot=-76,LeftUpLeg=-72,LeftLeg=-100,LeftFoot=-66)


def arms(near, far, weight=.96):
    """Upper arm and forearm of each side, degrees up from forward: one pair, or one for each exposure."""
    out = {}
    for side,keys in (('Right',near),('Left',far)):
        for i,bone in enumerate(('Arm','ForeArm')):
            out[side+bone] = ([key[i] for key in keys] if isinstance(keys,list) else keys[i], weight)
    return out


def hang(right=(0,0,0), left=(0,0,0), weight=.95):
    """His legs as they hang in phase III, and how much further each of them is swung forward: thigh, shin and foot, one triple or one for each exposure."""
    out = {}
    for side,keys in (('Right',right),('Left',left)):
        for i,bone in enumerate(('UpLeg','Leg','Foot')):
            rest = HANGS[side+bone]
            out[side+bone] = ([rest+k[i] for k in keys] if isinstance(keys,list) else rest+keys[i], weight)
    return out


def loop(period, count):
    """count exposures of a take that repeats after period frames. The first and the last have to be whole."""
    return [1]+[round(1+period*k/count,2) for k in range(1,count-1)]+[round(1+period*(count-1)/count)]


def sway(count, size, late=0, beats=1, at=0):
    return [round(at+size*cos(2*pi*beats*(k/count-late)),2) for k in range(count)]


def with_arms(clip, near, far, /, legs=None, **more):
    return {**clip,**more,'point':{**clip.get('point',{}),**arms(near,far),**(legs or {})}}


# ---- on his feet ----------------------------------------------------------------------------------------------------
STEPS = loop(33,16)
# The heel that lifts behind him would push him up by 3 cm in one drawing; the numbers take that back.
WALK = dict(source=SHIELD+'walk', frames=STEPS, ground=['foot']*3+[-.4]*3+['foot']*5+[-.2,-.5,-1.2,-.4,'foot'], blade=sway(16,1.2,.3,2,-47), loop=True, fps=12, cancel=0, period=33, stance_yaw=3, chest_yaw=sway(16,4,.25,1,18), toes=(20,8),
            bend=dict(Spine=sway(16,1.2,.12,2,-7)), nod=sway(16,1.5,.2,2,7), wind=sway(16,.08,.1,2,.5), hands='both', left='fist', right='fist', hold=AHEAD, slide=4.6, point=arms(*ONE[1:]))
STALK = with_arms(WALK, [(TWO[1][0]+b,TWO[1][1]+b) for b in sway(16,4,.25)], [(TWO[2][0]-b,TWO[2][1]-b) for b in sway(16,6,.25)], stance='siphon', blade=sway(16,3,.3,2,-15), hands='right', left='claw', slide=0,
                  hold=-6, chest_yaw=sway(16,6,.25,1,18), bend=dict(Spine=sway(16,2,.12,2,1)), nod=sway(16,3,.2,2,8))
# Nothing of him touches the deck, and still he walks, as if he had forgotten that there is no floor: whole slow steps, and his feet hang from them.
GLIDE = loop(43,16)
GLIDES = dict(source=CAST+'Strut Walking', frames=GLIDE, blade=sway(16,3,.2,1,-57), loop=True, fps=12, cancel=0, period=43, stance='hollow', stance_yaw=3, chest_yaw=sway(16,3,.25,1,18),
              bend=dict(Spine=sway(16,1.5,.1,1,-6)), nod=sway(16,2,.3,1,13), ground=sway(16,.9,.1,1,5.2), wind=sway(16,.1,.1,1,.7), hands='right', left='open', right='fist',
              point={**arms(THREE[1],[(-40+b,-16+b) for b in sway(16,6,.25)]),'RightFoot':(-72,.55),'LeftFoot':(-66,.55)})

# Low, the sword dragged after him.
RUNS = loop(21,11)
RUN = dict(source=SHIELD+'run', frames=RUNS, ground=['foot']*6+[-1.2,-.8]+['foot']*3, blade=sway(11,4,.2,2,197), loop=True, cancel=0, period=21, bend=dict(Spine=4), nod=10, wind=1.3, hands='right', left='loose', right='fist',
           point=arms([(-142+b,-168+b) for b in sway(11,5,.1)],[(-66-b,-14-b) for b in sway(11,14,.1)],.9))
DASHES = loop(17,9)
SPRINT = dict(source=MAGIC+'Sprint Forward', frames=DASHES, blade=sway(9,5,.2,2,188), loop=True, cancel=0, period=17, stance='siphon', bend=dict(Spine=10), nod=14, wind=1.3, hands='right', left='claw', right='fist',
              point=arms([(-164+b,-180+b) for b in sway(9,5,.1)],[(-36-b,2-b) for b in sway(9,8,.1)],.9))
# He does not run any more: he lies on the air, his legs after him.
FLIES = dict(source=MAGIC+'Sprint Forward', frames=DASHES, blade=sway(9,4,.2,1,196), loop=True, cancel=0, period=17, stance='hollow', bend=dict(Spine=8), nod=12, ground=sway(9,.8,.1,1,6),
             wind=1.3, hands='right', left='open', right='fist', point={**arms((-150,-172),(-112,-70)),**hang((-38,-48,-76),(-40,-34,-62))})

CROUCHES = dict(source=IDLE, frames=breath(1,28,16), loop=True, pendulum=True, fps=12, cancel=0, calm=.3, blade=[-26]*16, **{**FAMILY,'stand':STAND(17,17,.80,(16,44)),'bend':dict(Spine=14),'nod':4,'point':arms((-70,-38),(-66,-36))})

# Up off both feet, his knees under him, and into a deep knee: the last two exposures are the landing.
LEAPS = [0,2,4,6,8,10,12,14,17,20]
LEAP = dict(source=[(0,JUMP,1),(4,JUMP,4),(8,JUMP,8),(10,JUMP,8),(14,JUMP,4),(17,IDLE,1),(20,IDLE,4)], frames=LEAPS, blade=[-40,-58,-50,-24,-10,-14,-30,-44,-30,-47], cancel=1, enter=True, settle=True,
            chest_yaw=[42,36,34,32,32,34,36,38,42,42], stance_yaw=[43,36,30,28,28,30,34,38,43,43], nod=[14,-4,-2,4,10,14,16,14,16,6], bend=dict(Spine=[16,-6,-8,6,16,14,4,0,16,-6]), wind=[.3,-.4,-.5,-.2,.3,.6,.9,1.,.2,.3],
            hands='both', left='fist', right='fist', hold=AHEAD, slide=4.6, stand=STAND([12]*8+[14,7.5],[12]*8+[13,6.5],[.84]*8+[.80,.992],firm=[1,0,0,0,0,0,0,.2,1,1]),
            point={**arms([(-70,-44),(-62,-34),(-48,-14),(-50,-20),(-58,-30),(-56,-26),(-52,-22),(-58,-34),(-72,-50),ONE[1]],[(-68,-44),(-58,-32),(-44,-12),(-46,-18),(-54,-28),(-52,-24),(-50,-20),(-56,-32),(-70,-50),ONE[2]]),
                   'RightUpLeg':([-70,-100,-88,-50,-26,-32,-56,-76,-60,-80],[0,.8,.95,.95,.95,.95,.95,.8,0,0]),'RightLeg':([-110,-108,-128,-144,-146,-136,-116,-104,-110,-100],[0,.8,.95,.95,.95,.95,.95,.8,0,0]),
                   'RightFoot':([-43,-82,-98,-104,-98,-84,-66,-50,-43,-43],[0,.8,.95,.95,.95,.95,.95,.8,0,0]),
                   'LeftUpLeg':([-50,-86,-62,-28,-8,-14,-38,-60,-40,-70],[0,.8,.95,.95,.95,.95,.95,.8,0,0]),'LeftLeg':([-100,-104,-118,-126,-124,-112,-96,-92,-100,-90],[0,.8,.95,.95,.95,.95,.95,.8,0,0]),
                   'LeftFoot':([-43,-80,-90,-90,-80,-68,-54,-46,-43,-43],[0,.8,.95,.95,.95,.95,.95,.8,0,0])})
# Head first under the blow and over his shoulders, the sword laid along his forearm.
TUMBLE = dict(moves=['roll'], source=AGILE+'Stand To Roll', frames=[3,10,16,21,25,29,32,35,38,41,45,50,56,63], ground=['foot']*4+['natural',6.5,-14.5,-8,0,2,1]+['foot']*3, cancel=10, enter=True, settle=True,
              nod=[6,14,30,46,66,104,158,226,284,312,342,358,364,366], wind=[.3,.7,1.2,1.3,1.3,1.2,.8,.2,-.4,-.7,-.3,.3,.4,.3], hands='right', left=['fist','open','open','open','open','open']+['loose']*6+['fist']*2, right='fist',
              blade=[-47,-62,-110,-150,-172,-196,-230,-282,-340,-384,-400,-404,-406,-407])

# One long low step back out of the blow's way, the sword left standing between them.
RETREAT = dict(moves=['backflip'], source=AGILE+'Standing Dodge Backward', frames=[1,5,9,12,15,18,21,24,28,33,40], cancel=8, enter=True, settle=True, blade=[-47,-30,-14,-6,-4,-8,-18,-26,-34,-42,-47],
               stance_yaw=[43,38,34,32,32,34,36,38,40,42,43], chest_yaw=[42,36,32,30,30,32,36,40,42,42,42], nod=[6,10,12,10,8,8,12,16,14,10,6], bend=dict(Spine=[-6,2,4,2,-2,-4,0,4,2,-2,-6]),
               wind=[.3,-.1,-.7,-1.,-1.1,-1.,-.8,-.4,0,.2,.3], hands='both', left='fist', right='fist', hold=AHEAD, slide=4.6, stand=STAND(7.5,6.5,.985,firm=[1,.5,0,0,0,0,0,0,.35,.75,1]),
               point=arms([ONE[1],(-66,-46),(-58,-26),(-54,-18),(-54,-18),(-58,-24),(-66,-38),(-70,-46),(-72,-54),(-72,-62),ONE[1]],[ONE[2],(-64,-46),(-56,-26),(-52,-18),(-52,-18),(-56,-24),(-64,-38),(-68,-46),(-70,-54),(-70,-62),ONE[2]]))

# ---- hit and not hit ------------------------------------------------------------------------------------------------
# Zankyo stands up between them, both hands on it and the slot before his face, and he sinks behind it.
GUARD = dict(source=IDLE, frames=[1,4,8,14], cancel=0, enter=True, blade=[-47,10,66,72], toes=(60,10), stand=STAND([7.5,10,14,14.5],[6.5,11,16,16.5],[.992,.97,.935,.93]),
             bend=dict(Spine=[-6,0,5,6]), nod=[6,8,11,12], wind=[.3,.1,.2,.25], hands='both', left='fist', right='fist', hold=AHEAD, slide=4.6, point=arms([ONE[1],(-62,-16),(-62,24),(-62,26)],[ONE[2],(-66,-16),(-84,26),(-84,28)]))
# It takes the blow on its flat and leads it past him and down.
TURNS = dict(source=IDLE, frames=[14,16,18,20,23,26], cancel=3, blade=[72,82,30,-6,24,66], stance_yaw=[68,62,50,46,56,66], chest_yaw=[59,62,32,24,40,56], toes=(60,10), stand=STAND([14.5,13,17,18,16,14.5],[16.5,17,16,15,16,16.5],[.93,.945,.91,.905,.92,.93]),
             bend=dict(Spine=[6,-4,10,14,9,6]), nod=[12,6,12,14,12,12], wind=[.25,-.3,-.7,-.4,.1,.25], hands='both', left='fist', right='fist', hold=AHEAD, slide=4.6,
             point=arms([(-62,26),(-60,38),(-36,8),(-30,-8),(-48,8),(-62,24)],[(-84,28),(-82,38),(-44,2),(-34,-12),(-60,6),(-84,26)]))
# His breast is thrown back, his head after it, his left hand torn off the grip, and he hangs forward over his own feet before he has himself again.
REELS = dict(source=IDLE, frames=[1,3,6,10,15,21,28,35], cancel=4, settle=True, blade=[-47,-20,-6,-24,-52,-62,-54,-47], stance_yaw=[43,38,36,38,40,42,43,43], chest_yaw=[42,24,14,18,34,40,41,42], toes=(30,6),
             stand=STAND([7.5,8,9,10,11,10,8.5,7.5],[6.5,13,17,17,16,13,9,6.5],[.992,.985,.965,.94,.935,.955,.98,.992],sway=[0,-6,-8,-4,2,2,1,0]),
             bend=dict(Spine=[-6,-38,-36,-8,14,7,2,-6],Neck=[0,-10,-8,2,6,4,1,0]), nod=[6,-46,-40,-4,30,28,14,6], wind=[.3,-1.1,-1.,-.4,.3,.5,.4,.3], hands=['both','right','right','right','right','right','both','both'],
             left=['fist','open','open','open','loose','loose','fist','fist'], right='fist', hold=AHEAD, slide=[4.6,3,1,0,1,3,4.6,4.6],
             point=arms([ONE[1],(-60,-20),(-48,0),(-62,-26),(-92,-62),(-90,-70),(-76,-66),ONE[1]],[ONE[2],(-20,20),(10,44),(-14,18),(-64,-38),(-82,-62),(-72,-64),ONE[2]]))

# ---- down and up ----------------------------------------------------------------------------------------------------
LIES = -4            # the blade on the deck beside him
ONTO = [2*k for k in range(10)]


# His sword arm lets go of the blow and hangs: the point drags on the deck (which tips the blade up by itself) until hand and sword lie on it. Launched ends where Death is as it lands.
LAID = [(-24,-18),(-14,-12),(-10,-9),(-8,-7),(-7,-6),(-7,-6),(-7,-6)]
LOW = [-12,-8,-6,-5,LIES,LIES,LIES]
limp = lambda keys: {bone:([k[i] for k in keys],.92) for i,bone in enumerate(('RightArm','RightForeArm'))}
SWORD_ARM = dict(
    Death=limp([ONE[1],(-100,-80),(-106,-92),(-102,-90),(-98,-87),(-95,-85),(-93,-83),(-91,-81),(-88,-76),(-84,-70),(-76,-60),(-62,-46),(-42,-30),*LAID]),
    Launched=limp([ONE[1],(-96,-70),(-84,-56),(-72,-46),(-58,-40),(-34,-30),(-6,-22),(-8,-18),(-14,-16),LAID[0]]),
    KnockOutLoser=limp([ONE[1],(-96,-76),(-98,-84),(-96,-86),(-94,-86),(-93,-86),(-92,-85),(-90,-82),(-86,-76),(-76,-64),(-54,-46),(0,-18),*LAID]))
SINKS = dict(Death=[ONE[0],-52,-56,-54,-52,-50,-48,-46,-44,-42,-36,-28,-20,*LOW], Launched=[ONE[0],-50,-46,-42,-36,-30,-25,-20,-16,LOW[0]],
             KnockOutLoser=[ONE[0],-52,-56,-55,-54,-53,-51,-48,-42,-34,-25,-18,*LOW])


def down(stands, **more):
    """His four falls. falls.py would leave his head to the take, which rolls it about: how far it is bowed is told here, -90 is his face to the sky."""
    look = dict(Death=[0,-18,-26,-14,0,8,12,14,12,6,-4,-24,-56,-78]+[-84]*6, Launched=[0,-20,-32,-42,-52,-62,-70,-76,-79,-79], GetUp=[-84]*10,
                KnockOutLoser=[0,-24,-28,-14,-6,-8,-14,-22,-34,-48,-62,-74]+[-79]+[-84]*6)
    clips = falls(blade=(stands,LIES), nod=6, hands='right', right='fist', left='open', wind='calm', **more)
    for key in ('Death','Launched','KnockOutLoser'):        # out of how he carries it, and the blow tears his left hand off the grip
        point = clips[key]['point']
        for bone,(angle,_) in arms(*ONE[1:]).items():
            angles, weights = point.get(bone,([angle]*len(look[key]),[0]*len(look[key])))
            point[bone] = [angle]+angles[1:], [.96,max(.45,weights[1])]+weights[2:]
        clips[key]['point'] = {**point,**SWORD_ARM[key]}
        clips[key]['blade'] = SINKS[key]
        if key=='Death':                    # the slack of his trousers under the seat lies on the deck and not in it
            clips[key]['ground'] = [{10:1.5,11:4,17:1.5,18:1}.get(i,g) for i,g in enumerate(clips[key]['ground'])]
        clips[key].update(hands=['both']+['right']*(len(look[key])-1), hold=AHEAD, slide=[4.6,2]+[0]*(len(look[key])-2))
    return {key:{**clip,'head':'level','nod':look[key]} for key,clip in clips.items()}


FALLS = down(ONE[0])
# His heels come over him and shoot out, he lands in a squat, and stands up out of it.
RISES = dict(source=[(0,BACKWARD,92),(3,KIP,12),(5,KIP,18),(7,KIP,23),(8.5,KIP,26),(10,KIP,29),(12,KIP,33),(14,KIP,37),(16,KIP,42),(19,CROUCH,3),(22,CROUCH,9),(26,IDLE,1)],
             frames=[0,3,5,7,8.5,10,12,14,16,19,22,26], nod=[-84,-84,-82,-74,-66,-60,-46,-14,12,16,12,6], ground=['body']*7+['foot']*5, settle=True, blend=[0], wind=[0,0,.1,.1,.1,0,0,.1,.5,.6,.4,.3],
             hands=['right']*9+['both']*3, left=['open']*5+['fist']*2+['open']+['loose']+['fist']*3, right='fist', hold=AHEAD, slide=[0]*9+[2.5,4.6,4.6], blade=[LIES,2,10,18,28,34,20,-10,-34,-44,-48,-47],
             stance_yaw=[20]*7+[24,30,36,41,43], chest_yaw=[20]*7+[24,30,36,41,42],
             # as Death has left him, and out of it; he pushes himself off the deck with his left fist
             bend={bone:[keys[0],keys[0]*.5]+[0]*10 for bone,keys in FALLS['GetUp']['bend'].items()},
             point={**{bone:([keys[0]]*12,[1,.6,.25]+[0]*9) for bone,(keys,_) in FALLS['GetUp']['point'].items()},
                    **{bone:([a]*3+[b]*6+[c,d,e],w) for bone,a,b,c,d,e,w in (('RightArm',-7,-96,-84,-76,-71,[1,.6,.25,0,0,0,0,0,.5,.8,.9,.96]),('RightForeArm',-6,-60,-62,-64,-66,[1,.6,.25,0,0,0,0,0,.5,.8,.9,.96]),
                                                                             ('LeftArm',-60,-60,-66,-69,-70,[0]*8+[.5,.8,.9,.96]),('LeftForeArm',-30,-30,-50,-60,-66,[0]*8+[.5,.8,.9,.96]))}})
SPIKED = dict(impaled(blade=(ONE[0],-76),hands='right',left='open',right='fist',dies=57,wind='calm'), head='level', nod=[8,24,38,46,48])

# ---- the same in his other stances ----------------------------------------------------------------------------------
def ends(clip, way, blades, **more):
    """A clip that starts (GetUp does not) and ends in the carry of another stance: way is TWO or THREE, blades the blade where it is another than in the plain clip, by exposure."""
    n, point = len(clip['frames']), dict(clip['point'])
    for bone,(angle,_) in arms(*way[1:]).items():
        angles, weights = (list(v) if isinstance(v,list) else [v]*n for v in point.get(bone,(angle,0)))
        if clip.get('ground','foot')[0]!='body':
            angles[0] = angle
        if clip.get('settle'):
            angles[-1], weights[-1] = angle, .96
        point[bone] = angles, weights
    return {**{name:v for name,v in clip.items() if name!='moves'},'point':point,'blade':[blades.get(i,b) for i,b in enumerate(clip['blade'])],**more}


def aloft(clip, near, far, ground):
    """And his feet off the deck."""
    return {**{name:v for name,v in clip.items() if name not in ('stand','toes')},'point':{**clip['point'],**hang(near,far)},'ground':ground,'stance':'hollow'}


swung = lambda *by: [(a,round(a*.6),0) for a in by]
LETS_GO = dict(hands=['right','right','both','both'],left=['open','open','fist','fist'],slide=[0,2,4.6,4.6])
ONE_HAND = lambda n, left: dict(hands='right',left=[left]+['open']*(n-3)+['loose',left],slide=0,hold=-6)
OTHERS = {
    'Block@siphon': ends(GUARD,TWO,{0:-16,1:22},stance='siphon',chest_yaw=[59,62,64,64],**{**LETS_GO,'left':['claw','open','fist','fist']}),
    'Block@hollow': aloft(ends(GUARD,THREE,{0:-60,1:2},**LETS_GO),swung(0,14,30,32),swung(0,10,22,24),[5,5.2,5.6,5.6]),
    'Parry@hollow': aloft(TURNS,swung(32,40,12,4,18,30),swung(24,32,4,-4,10,22),[5.6,6.4,6,5,5,5.5]),
    'HitRecoil@siphon': ends(REELS,TWO,{0:-16,1:-2,2:8,6:-30,7:-16},stance='siphon',**ONE_HAND(8,'claw')),
    # There is nothing under him to stand against: he goes over backwards in the air, his legs fly up before him, and he swings back under himself.
    'HitRecoil@hollow': aloft(ends(REELS,THREE,{0:-60,1:-34,6:-62,7:-60},**ONE_HAND(8,'open')),swung(0,26,36,22,-4,-12,-4,0),swung(0,34,46,28,2,-10,-4,0),[5,7,7.4,5.6,4,3.8,4.6,5]),
    'BackStep@siphon': ends(RETREAT,TWO,{0:-16,1:-10,2:-4,3:0,4:2,5:0,6:-6,7:-12,8:-16,9:-17,10:-16},stance='siphon',**ONE_HAND(11,'claw')),
    'BackStep@hollow': aloft({**ends(RETREAT,THREE,{0:-60,1:-52,2:-42,3:-36,4:-36,5:-40,6:-48,7:-56,8:-60,9:-61,10:-60},**ONE_HAND(11,'open')),'source':IDLE},
                             swung(0,12,26,34,36,32,20,6,-4,-3,0),swung(0,16,34,44,46,40,26,8,-6,-4,0),[5,5.4,6,6.4,6.4,6,5.2,4.4,4.2,4.6,5]),
    'GetUp@siphon': ends(RISES,TWO,{9:-26,10:-22,11:-16},stance='siphon',hands='right',left=['open']*5+['fist']*2+['open']+['loose']+['claw']*3,slide=0),
}
# He lands in no squat: what pulled him up by the breast goes on pulling until his feet hang again.
LIFTED = ends(RISES,THREE,{9:-46,10:-54,11:-60},stance='hollow',hands='right',left=['open']*5+['fist']*2+['open']*5,slide=0,ground=['body']*7+['foot','foot',2,4.4,5])
LIFTED['point'] = {**LIFTED['point'],**{bone:(LIFTED['point'][bone][0][:3]+[angle]*9,LIFTED['point'][bone][1][:9]+[.55,.9,.95]) for bone,angle in HANGS.items()}}
OTHERS['GetUp@hollow'] = LIFTED

# ---- the picture of the finale --------------------------------------------------------------------------------------
# The mask has come off him. What held him up lets go: he drops out of the air onto one knee and catches himself on his left palm, the sword slides away behind him, and his own face looks up from under the fringe.
KNEELS = dict(source=MAGIC+'Idle To Crouch', frames=[1,5,9,13,17], settle=False, ground=[5,2,0,-.6,-.6], stance_yaw=40, chest_yaw=[30,34,36,34,34], nod=[12,24,26,15,8], bend=dict(Hips=[0,4,14,26,26],Spine=[-8,8,26,45,46],Neck=[0,2,2,0,0]),
              wind=[.6,1.,.6,.2,.1], hands='right', left='open', right='fist', toes=([40,30,20,10,0],8), blade=[-60,-92,-128,-150,-154],
              point=dict(RightArm=([-122,-130,-138,-140,-138],.96),RightForeArm=([-92,-112,-132,-142,-142],.96),LeftArm=([-60,-40,-40,-50,-51],.96),LeftForeArm=([-50,-34,-44,-71,-73],.96),
                         RightUpLeg=([-97,-88,-72,-58,-56],1),RightLeg=([-116,-132,-162,-181,-184],1),RightFoot=([-76,-90,-122,-154,-162],1),
                         LeftUpLeg=([-72,-50,-20,-5,-3],1),LeftLeg=([-100,-97,-100,-111,-112],1),LeftFoot=([-66,-54,-43,-43,-43],1)))

CLIPS = {
    'Walk': WALK, 'Walk@siphon': STALK, 'Walk@hollow': GLIDES,
    'Run': RUN, 'Run@siphon': SPRINT, 'Run@hollow': FLIES,
    'Crouch': CROUCHES, 'Jump': LEAP, 'Roll': TUMBLE, 'BackStep': RETREAT,
    'Block': GUARD, 'Parry': TURNS, 'HitRecoil': REELS,
    **FALLS, 'GetUp': RISES, 'Impaled': SPIKED, 'Kneel': KNEELS, **OTHERS,
}
CLIPS = {key:dict(clip) for key,clip in CLIPS.items()}
