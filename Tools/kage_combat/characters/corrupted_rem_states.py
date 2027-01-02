"""What Corrupted Rem does between his blows, on each of his three bodies, and the four calls of phase II. He has no weapon.

Plain is phase I, @arise phase II, @eclipse phase III, which hangs over the deck and never touches it. KnockOutLoser, Impaled and Kneel are only ever seen on the last body and have plain names.
Nothing here is how a man would do it. His head stays where it is while the body goes under it, or comes after the body by a drawing; he stops dead; and he does not get up, he is pulled up.
"""
from math import cos, pi

from characters import breath
from characters.corrupted_rem import ARISE, CLIPS as IDLES, ECLIPSE, GLOVE, PREDATOR
from characters.corrupted_rem_contract import AAP, AGILE, CAP, D, MAGIC, S, T
from characters.corrupted_rem_lines import drawn, home, k
from falls import BACKWARD, falls, impaled

CREEP, STRUT, SPRINT, FLOATS, CROUCH = 'Pro Magic Pack/Crouch Walk Forward', D+'Strut Walking', MAGIC+'Sprint Forward', D+'Floating', 'Pro Magic Pack/Crouch Idle'
STANCES = {1:None, 2:'arise', 3:'eclipse'}
OWN = {1:PREDATOR, 2:ARISE, 3:ECLIPSE}
first = lambda v: v[0] if isinstance(v,list) else v
# How each body carries its arms in its Idle: right and left, upper arm and forearm.
CARRY = {p:tuple(tuple(first(idle['point'][side+bone][0]) for bone in ('Arm','ForeArm')) for side in ('Right','Left')) for p,idle in OWN.items()}
HANGS = {bone:first(ECLIPSE['point'][bone][0]) for bone in ('RightUpLeg','RightLeg','RightFoot','LeftUpLeg','LeftLeg','LeftFoot')}
HANDS = {1:dict(right='open',left='hook'), 2:dict(right='hook',left='open'), 3:dict(right='open',left='open')}


def key(name, p):
    return name if p==1 else f'{name}@{STANCES[p]}'


def on(p, clip, **more):
    """The clip on the body of phase p."""
    out = {**HANDS[p],**clip,**more,'phase':p}
    if p<3:
        out.setdefault('palm',GLOVE)
    if p>1:
        out['stance'] = STANCES[p]
        out.pop('moves',None)           # a move of the game belongs to one clip, and the others are its variants
    return out


def arms(near, far, weight=.96):
    """Upper arm and forearm of each side, degrees up from forward: one pair, or one for each exposure."""
    out = {}
    for side,keys in (('Right',near),('Left',far)):
        for i,bone in enumerate(('Arm','ForeArm')):
            out[side+bone] = ([pair[i] for pair in keys] if isinstance(keys,list) else keys[i], weight)
    return out


def hang(right=(0,0,0), left=(0,0,0), weight=.95):
    """His legs as they hang in phase III, and how much further each is swung forward: thigh, shin and foot, one triple or one for each exposure."""
    out = {}
    for side,keys in (('Right',right),('Left',left)):
        for i,bone in enumerate(('UpLeg','Leg','Foot')):
            rest = HANGS[side+bone]
            out[side+bone] = ([rest+v[i] for v in keys] if isinstance(keys,list) else rest+keys[i], weight)
    return out


swung = lambda *by: [(a,round(a*.6),0) for a in by]


def loop(period, count):
    """count exposures of a take that repeats after period frames. The first and the last have to be whole."""
    return [1]+[round(1+period*i/count,2) for i in range(1,count-1)]+[round(1+period*(count-1)/count)]


def sway(count, size, late=0., beats=1, at=0.):
    return [round(at+size*cos(2*pi*beats*(i/count-late)),2) for i in range(count)]


def pairs(a, b):
    return list(zip(a,b))


def stand(front, back, reach, **more):
    return dict(front=front,back=back,reach=reach,flat=True,splay=(18,44),**more)


# ---- the stalk ------------------------------------------------------------------------------------------------------
# Long low steps, and only the legs walk: the head stays where it is in the picture while the shoulders roll under it. The claw hangs before him and comes after each step, the other arm is dead weight.
N = 16
STEPS = loop(34,N)
WALK = on(1,dict(source=CREEP, frames=STEPS, loop=True, fps=12, cancel=0, period=34, stance_yaw=6, chest_yaw=sway(N,9,.28,1,34), head_yaw=8, toes=(16,8), bend=dict(Spine=sway(N,2,.1,2,2)), nod=sway(N,1.5,.2,2,8), wind=sway(N,.08,.1,2,.4),
                 point=arms(pairs(sway(N,7,.34,1,-110),sway(N,9,.42,1,-98)),pairs(sway(N,5,.84,1,-72),sway(N,9,.92,1,-52)))))
WALK2 = on(2,WALK, stance_yaw=6, chest_yaw=sway(N,13,.28,1,38), head_yaw=16, bend=dict(Spine=sway(N,3,.1,2,12)), nod=sway(N,2,.2,2,14), wind=sway(N,.1,.1,2,.55),
           point=arms(pairs(sway(N,8,.34,1,-124),sway(N,12,.44,1,-108)),pairs(sway(N,6,.84,1,-84),sway(N,10,.94,1,-66))))
# He does not walk any more. The air carries him, and his feet trail after him and turn a little, as those of a hanged man do.
GLIDE = on(3,dict(source=CREEP, frames=STEPS, loop=True, fps=12, cancel=0, period=34, stance_yaw=sway(N,3,.2,1,42), chest_yaw=sway(N,5,.1,1,50), head_yaw=14, toes=(38,26), ground=sway(N,1.1,.1,1,6.4),
                  bend=dict(Hips=4,Spine=sway(N,2.5,.25,1,-22)), nod=sway(N,2.5,.45,1,10), wind=sway(N,.1,.1,1,.85),
                  point={**arms(pairs(sway(N,5,.1,1,-122),sway(N,8,.2,1,-100)),pairs(sway(N,6,.5,1,-48),sway(N,9,.62,1,-26))),
                         **hang([(a,b,c) for a,b,c in zip(sway(N,5,.3,1,-8),sway(N,9,.4,1,-16),sway(N,8,.5,1,-4))],
                                [(a,b,c) for a,b,c in zip(sway(N,6,.8,1,-14),sway(N,10,.9,1,-12),sway(N,8,.0,1,-8))])}))

# ---- and the rush ---------------------------------------------------------------------------------------------------
# A beast's: his breast over his knees, both arms laid back along him, and his face up out of it.
M = 9
DASHES = loop(17,M)
RUN = on(1,dict(source=SPRINT, frames=DASHES, loop=True, cancel=0, period=17, stance_yaw=6, chest_yaw=sway(M,6,.2,1,22), head_yaw=4, bend=dict(Spine=sway(M,2,.1,2,20)), nod=2, wind=1.3, sink=([6]*M,[1]*M),
                point=arms(pairs(sway(M,6,.1,1,-196),sway(M,8,.2,1,-206)),pairs(sway(M,6,.6,1,-162),sway(M,8,.7,1,-172)))))
# On all fours, nearly: each hand reaches for the deck ahead of him and is torn back under him.
RUN2 = on(2,RUN, chest_yaw=sway(M,14,.25,1,30), bend=dict(Spine=sway(M,3,.1,2,35)), nod=-6, sink=([7]*M,[2]*M), head_yaw=10,
          point=arms(pairs(sway(M,42,.74,1,-104),sway(M,36,.80,1,-112)),pairs(sway(M,44,.26,1,-104),sway(M,34,.32,1,-58))))
# He lies on the air, his legs after him and both claws ahead of his face.
RUN3 = on(3,dict(source=SPRINT, frames=DASHES, loop=True, cancel=0, period=17, stance_yaw=20, chest_yaw=sway(M,4,.1,1,36), head_yaw=8, toes=(30,20), bend=dict(Hips=18,Spine=sway(M,2,.2,1,12)), nod=-2, ground=sway(M,1.,.1,1,8), wind=1.3,
                 point={**arms(pairs(sway(M,4,.3,1,-160),sway(M,7,.4,1,-176)),pairs(sway(M,4,.7,1,-34),sway(M,7,.8,1,-14))),
                        **hang([(a,a*1.2,-50) for a in sway(M,4,.1,1,-54)],[(a,a*1.1,-50) for a in sway(M,5,.5,1,-66)])}))

# ---- his guard ------------------------------------------------------------------------------------------------------
# The claw goes up before his face, open, and he looks at Kage between its fingers.
BRACE = T+'Body Block'
def guard(p):
    near, far = CARRY[p]
    up = {1:((-44,34),(-40,62)), 2:((-58,22),(-30,58)), 3:((-26,58),(-34,72))}[p]
    half = [tuple(a+(b-a)*.62 for a,b in zip(x,y)) for x,y in ((near,up[0]),(far,up[1]))]
    clip = dict(source=BRACE, frames=[24,28,34,40], cancel=0, enter=True, stance_yaw=[52,48,42,40], chest_yaw=[54,44,30,28], head_yaw=[8,8,10,10], bend=dict(Spine=[4,2,10,12]), nod=[4,8,14,15], wind=[.3,-.2,.2,.3], left='open', right='fist',
                toes=(24,8), stand=stand([14,15,18,18],[15,18,21,22],[.97,.95,.915,.905]), point=arms([near,half[0],up[0],up[0]],[far,half[1],up[1],up[1]]))
    if p==3:
        clip.pop('stand')
        clip.update(right='open', toes=(38,26), ground=[5,5.6,6.4,6.4], bend=dict(Hips=[-4,-2,4,5],Spine=[-10,-6,4,6]), point={**clip['point'],**hang(swung(0,16,34,36),swung(0,14,30,32))})
    return on(p,clip)


# ---- and a blow turned aside ----------------------------------------------------------------------------------------
# The back of the claw takes it past him, and he leans in after it with his head on one side, to see who it was.
def turned(p):
    _, (_, up) = None, {1:((-44,34),(-40,62)), 2:((-58,22),(-30,58)), 3:((-26,58),(-34,72))}[p]
    near = {1:(-44,34),2:(-58,22),3:(-26,58)}[p]
    clip = dict(source=MAGIC+'Block React Large', frames=[1,4,8,14,22,32], cancel=3, stance_yaw=[40,46,56,60,54,46], chest_yaw=[28,46,74,82,66,44], head_yaw=[10,6,4,4,6,10], bend=dict(Spine=[14,20,26,30,26,18]), nod=[15,4,-2,0,6,13],
                wind=[.3,.7,1.1,.7,.4,.3], left='open', right=['fist','open','open','open','open','fist'], toes=(24,8), stand=stand([18,17,20,21,20,18],[22,20,20,21,21,22],[.905,.93,.90,.89,.90,.905]),
                point=arms([near,(-90,-30),(-140,-90),(-152,-110),(-120,-60),near],[up,(-10,70),(34,26),(40,8),(10,20),up]))
    if p==3:
        clip.pop('stand')
        clip.update(toes=(38,26), ground=[6.4,7,7.4,7,6.4,6.2], bend=dict(Hips=[5,2,-4,-6,-2,3],Spine=[6,8,12,14,12,8]), point={**clip['point'],**hang(swung(36,26,6,-4,10,30),swung(32,20,-4,-12,4,26))})
    return on(p,clip)


# ---- hit ------------------------------------------------------------------------------------------------------------
# It folds him backwards in one drawing, arms and all. Then his body is under him again while his head still hangs behind, and that comes round last, all at once.
def reels(p):
    near, far = CARRY[p]
    own = OWN[p].get('stand') or dict(front=14,back=15)
    lean = first(OWN[p]['bend']['Spine'])
    clip = dict(source=MAGIC+'React Large From Front', frames=[1,5,9,13,19,25,32,40], cancel=4, settle=True, stance_yaw=[52,40,34,36,44,50,52,52], chest_yaw=[54,22,6,12,34,50,56,55], head_yaw=[8,20,30,28,20,10,8,8], toes=(24,8),
                bend=dict(Spine=[lean,-34,-40,-20,16,22,14,lean],Neck=[0,-14,-16,-14,-16,2,2,0]), nod=[4,-44,-54,-50,-34,18,14,6], wind=[.3,-1.2,-1.1,-.6,.2,.5,.4,.3], left='open', right=['open']*8,
                stand=stand([own['front'],12,13,15,18,17,15,own['front']],[own['back'],19,22,22,19,17,16,own['back']],[.965,.975,.955,.935,.90,.925,.95,.96],sway=[0,-7,-10,-6,2,3,1,0]),
                point=arms([near,(-30,26),(4,52),(-18,20),(-96,-60),(-116,-96),(-124,-100),near],[far,(14,58),(44,88),(20,46),(-60,-30),(-84,-64),(-70,-34),far]))
    if p==3:
        clip.pop('stand')
        clip.update(toes=(38,26), ground=[5,8,9,7.4,5,4,4.4,5], bend=dict(Hips=[-4,-16,-22,-14,2,6,0,-4],Spine=[-10,-26,-30,-16,10,14,2,-10],Neck=[0,-14,-16,-14,-14,2,2,0]), point={**clip['point'],**hang(swung(0,46,62,40,2,-16,-6,0),swung(0,54,74,50,8,-14,-6,0))})
    return on(p,clip)


# ---- down -----------------------------------------------------------------------------------------------------------
FLAT = -14          # his neck, straighter than falls.py has it: it pushed his head into the deck and him off it
LOOK = dict(Death=[0,-30,-44,-46,-40,-24,-8,4,8,4,-4,-24,-56,-78]+[-84]*6, Launched=[0,-24,-40,-50,-58,-66,-72,-77,-79,-79], KnockOutLoser=[0,-34,-46,-42,-36,-32,-32,-36,-42,-52,-64,-74]+[-79]+[-84]*6)
LIMP = dict(     # his claw goes up with the blow and comes down last of all, palm up
    Death=[None,(20,50),(36,64),(20,40),(-10,10),(-40,-20),(-62,-44),(-72,-56),(-60,-44),(-34,-16),(0,20),(40,62),(70,96),(84,112),(70,104),(40,80),(14,40),(6,14),(4,6),(4,6)],
    Launched=[None,(30,60),(50,76),(62,84),(70,90),(74,94),(78,98),(80,102),(82,106),(84,112)],
    KnockOutLoser=[None,(4,34),(20,50),(16,44),(8,34),(6,30),(10,32),(20,42),(34,58),(50,76),(64,92),(74,102),(84,112),(70,104),(40,80),(14,40),(6,14),(4,6),(4,6)])


def down(p):
    """His three falls on one body."""
    out = {}
    for name,clip in falls(nod=FLAT,left='open',right='open').items():
        if name=='GetUp':
            continue
        clip, n = dict(clip), len(clip['frames'])
        far = [v or CARRY[p][1] for v in LIMP[name]]
        assert n==len(far)==len(LOOK[name]), name
        weights = [.96]*n
        clip['point'] = {**clip['point'],'LeftArm':([a for a,_ in far],weights),'LeftForeArm':([b for _,b in far],weights)}
        for bone,angle in zip(('RightArm','RightForeArm'),CARRY[p][0]):         # out of how he carries it
            angles, w = (list(v) for v in clip['point'][bone])
            clip['point'][bone] = [angle]+angles[1:], [.96,max(.5,w[1])]+w[2:]
        out[name] = on(p,clip,head='level',nod=LOOK[name],wind=[.3,-.8,-.7,-.4]+[.1]*(n-4))
    return out


# ---- and up ---------------------------------------------------------------------------------------------------------
# Something has him by the breast. He comes up in one piece, stiff, his heels dragging and his arms and head left hanging behind, stops dead, and only then does the head come up.
def pulled(p):
    near, far = CARRY[p]
    lie = falls(nod=FLAT)['GetUp']
    lean = [None,76,62,46,31,17,6,-4,0,0]
    n = len(lean)
    bend = {bone:[keys[0]]+[0]*(n-1) for bone,keys in lie['bend'].items()}
    bend['Hips'][1:8] = [-a for a in lean[1:8]]
    bend['Spine1'][1:8] = [-4,-8,-11,-12,-11,-6,4]
    bend['Neck'][1:8] = [4,-6,-14,-20,-22,-20,-10]
    bend['Spine'] = [0]*6+[4,18,16,first(OWN[p]['bend']['Spine'])]
    point = {}
    for bone,(keys,_) in lie['point'].items():
        spread = dict(RightUpLeg=(0,10),RightLeg=(-4,0),LeftUpLeg=(10,16),LeftLeg=(2,4)).get(bone)
        if spread:
            legs = [round(-90+a+spread[0]+(spread[1]-spread[0])*i/6) for i,a in enumerate(lean[1:8])]
            point[bone] = [keys[0]]+legs+[legs[-1]]*2, [1]*7+[.6]+[0]*2
        elif 'Foot' in bone:
            point[bone] = [keys[0],54,40,22,4,-14,-30,-43,-43,-43], [1]*7+[.6]+[0]*2
    # the arms hang straight down from his shoulders, wherever those are
    point['RightArm'] = [lie['point']['RightArm'][0][0],-40,-64,-78,-88,-94,-98,-112,near[0],near[0]], [.96]*n
    point['RightForeArm'] = [lie['point']['RightForeArm'][0][0],-20,-50,-70,-84,-92,-96,-104,near[1],near[1]], [.96]*n
    point['LeftArm'] = [LIMP['Death'][-1][0],-34,-58,-74,-84,-90,-92,-80,far[0],far[0]], [.96]*n
    point['LeftForeArm'] = [LIMP['Death'][-1][1],-14,-42,-64,-78,-86,-90,-70,far[1],far[1]], [.96]*n
    own = OWN[p].get('stand')
    clip = dict(source=[(0,BACKWARD,92),(3,BACKWARD,13),(15,BACKWARD,13.6),(21,IDLES['Idle']['source'],1),(24,IDLES['Idle']['source'],3)], frames=[0,3,5,7,9,11,13,15,21,24], blend=[0,7], settle=True, head='level',
                ground=['body','body','body','body',.3,.2,0,'foot','foot','foot'], nod=[-84,-82,-80,-74,-66,-58,-52,-44,16,6], bend=bend, point=point, wind=[0,.1,.2,.3,.4,.5,.6,.3,.4,.3], left='open', right='open')
    if p==3:            # it goes on pulling until he hangs
        clip['ground'] = ['body','body','body','body',1.5,3.,5.,6.,5.4,5]
        for bone,angle in HANGS.items():
            keys, _ = point[bone]
            point[bone] = keys[:5]+[round(keys[5]+(angle-keys[5])*.4),round(keys[6]+(angle-keys[6])*.8),angle+6,angle,angle], [1]*n
    else:
        clip['stand'] = stand([own['front']]*n,[own['back']]*n,[.94]*8+[.90,first(own['reach'])],firm=[0]*7+[.4,1,1])
    return on(p,clip)


CLIPS = {
    'Walk': WALK, key('Walk',2): WALK2, key('Walk',3): GLIDE,
    'Run': RUN, key('Run',2): RUN2, key('Run',3): RUN3,
}
for p in (1,2,3):
    CLIPS.update({key('Block',p):guard(p), key('Parry',p):turned(p), key('HitRecoil',p):reels(p), key('GetUp',p):pulled(p)})
    for name,clip in down(p).items():
        if name!='KnockOutLoser':
            CLIPS[key(name,p)] = clip
        elif p==3:
            CLIPS[name] = {f:v for f,v in clip.items() if f!='stance'}
