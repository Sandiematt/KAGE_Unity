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
# His hips take up what the take would do to his head, mm down and forward, and the planted sole does not feel it.
STILL = ([1,1.4,1.5,1.5,2.9,2.4,1.5,0,1,1,1,1.4,1.9,2.9,1.5,1.4],[-3,-1.5,.5,2.5,3,3,3,2.5,2.5,1.5,0,-1.5,-2,-3,-3.5,-4])
WALK = on(1,dict(source=CREEP, sink=STILL, frames=STEPS, loop=True, fps=12, cancel=0, period=34, stance_yaw=6, chest_yaw=sway(N,9,.28,1,34), head_yaw=8, toes=(16,8), bend=dict(Spine=sway(N,2,.1,2,2)), nod=sway(N,1.5,.2,2,8), wind=sway(N,.08,.1,2,.4),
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
    up = {1:((-44,34),(-40,62)), 2:((-58,22),(-30,58)), 3:((-34,50),(-18,62))}[p]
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
    _, (_, up) = None, {1:((-44,34),(-40,62)), 2:((-58,22),(-30,58)), 3:((-34,50),(-18,62))}[p]
    near = {1:(-44,34),2:(-58,22),3:(-34,50)}[p]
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
SEAT = -2
DROPS = dict(Death=(5,6,5.4,3.8,1.6), Launched=(5,3), KnockOutLoser=(5,5.6,4.4,2.2))         # mm over the deck, on the last body
CLAWED = (-2,2), (8,20)        # his near arm in the last two drawings of a fall, on the last body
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
        if p==3 and name!='Launched':   # the great claw lies on the deck, not through it
            (arm, a), (fore, b) = clip['point']['RightArm'], clip['point']['RightForeArm']
            clip['point'].update(RightArm=(arm[:-2]+list(CLAWED[0]),a),RightForeArm=(fore[:-2]+list(CLAWED[1]),b))
        if name!='Launched':            # the loose seat of his trousers lies on the deck and not in it, and he not on top of it
            clip['ground'] = clip['ground'][:-3]+[-2,-5,SEAT]
        if p==3:                        # what holds him up lets go of him: his feet come down first
            drop = DROPS[name]
            given = clip['ground']
            clip['ground'] = list(drop)+(given if isinstance(given,list) else [given]*n)[len(drop):]
            for bone,angle in HANGS.items():
                angles, w = clip['point'].get(bone,(angle,0))
                angles, w = (list(v) if isinstance(v,list) else [v]*n for v in (angles,w))
                for i in range(len(drop)):
                    share = 1-(i/len(drop))**2
                    angles[i], w[i] = round(angle+(angles[i]-angle)*(1-share)*(w[i]>0),1), round(max(w[i],.95*share),3)
                if not w[len(drop)]:        # no swing on the way to an angle that nothing weighs yet
                    angles[len(drop)] = angles[len(drop)-1]
                clip['point'][bone] = angles, w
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
    if p==3:
        point['RightArm'][0][0], point['RightForeArm'][0][0] = CLAWED[0][1], CLAWED[1][1]
    if p>1:             # the long claws trail over the deck behind him, and not through it
        for side in ('Right','Left'):
            point[side+'Arm'][0][1:5] = [-14,-34,-56,-74]
            point[side+'ForeArm'][0][1:6] = [6,2,-16,-44,-70]
    own = OWN[p].get('stand')
    clip = dict(source=[(0,BACKWARD,92),(3,BACKWARD,13),(15,BACKWARD,13.6),(21,IDLES['Idle']['source'],1),(24,IDLES['Idle']['source'],3)], frames=[0,3,5,7,9,11,13,15,21,24], blend=[0,7], settle=True, head='level',
                ground=[SEAT,'body','body','body',.3,.2,0,'foot','foot','foot'], nod=[-84,-82,-80,-74,-66,-58,-52,-44,16,6], bend=bend, point=point, wind=[0,.1,.2,.3,.4,.5,.6,.3,.4,.3], left='open', right='open')
    if p==3:            # it goes on pulling until he hangs
        clip['ground'] = [SEAT,'body','body','body',1.5,3.,5.,6.,5.4,5]
        for bone,angle in HANGS.items():
            keys, _ = point[bone]
            point[bone] = keys[:5]+[round(keys[5]+(angle-keys[5])*.4),round(keys[6]+(angle-keys[6])*.8),angle+6,angle,angle], [1]*n
    else:
        clip['stand'] = stand([own['front']]*n,[own['back']]*n,[.94]*8+[.90,first(own['reach'])],firm=[0]*7+[.4,1,1])
    return on(p,clip)


# ---- low, up, under and back ----------------------------------------------------------------------------------------
def crouches(p):
    """On his haunches, like something on a roof, the claw on the deck before him."""
    near, far = {1:((-112,-60),(-58,-78)), 2:((-126,-78),(-52,-62)), 3:((-120,-70),(-50,-40))}[p]
    clip = dict(source=CROUCH, frames=breath(1,28,16), loop=True, pendulum=True, fps=12, cancel=0, calm=.3, stance_yaw=46, chest_yaw=46, head_yaw=10, toes=(34,10), bend=dict(Spine=18), nod=-2, wind=.25, left='open', point=arms(near,far))
    if p==3:
        clip.update(toes=(38,26), ground=[5]*16, bend=dict(Hips=-8,Spine=4), point={**clip['point'],**hang((44,-34,-20),(52,-22,-10))})
    else:
        clip['stand'] = stand(17,18,.79)
    return on(p,clip)


LEAPS = [0,2,4,6,8,10,12,14,17,20]
def leaps(p):
    """Off the deck without a run at it, as if somebody had pulled: his arms and legs come after him. At the top he is drawn in like a spider, and he lands on all of it at once. The last two are the landing."""
    near, far = CARRY[p]
    up, still = AAP+'jumping up', IDLES['Idle']['source']
    lift = [0,.8,.95,.95,.95,.95,.95,.8,0,0]
    clip = dict(source=[(0,up,1),(4,up,4),(8,up,8),(10,up,8),(14,up,4),(17,still,1),(20,still,4)], frames=LEAPS, cancel=1, enter=True, settle=True, stance_yaw=[50,40,34,34,36,38,40,44,48,52], chest_yaw=[50,36,28,34,42,44,44,46,50,55],
                head_yaw=8, nod=[16,-10,-14,0,10,12,8,0,-6,6], bend=dict(Spine=[30,-10,-14,10,30,32,24,16,38,first(OWN[p]['bend']['Spine'])]), wind=[.3,-.5,-.8,-.4,.1,.6,1.,1.2,.4,.3], left='open', toes=(24,8),
                point={**arms([near,(-130,-112),(-118,-104),(-130,-90),(-150,-96),(-154,-100),(-166,-130),(-176,-150),(-112,-70),near],[far,(-96,-90),(-88,-80),(-60,-50),(-34,-50),(-30,-46),(-24,-10),(-10,10),(-58,-76),far]),
                       'RightUpLeg':([-70,-104,-98,-56,-22,-24,-50,-74,-60,-80],lift),'RightLeg':([-110,-110,-126,-146,-150,-142,-120,-106,-110,-100],lift),'RightFoot':([-43,-82,-98,-104,-98,-84,-66,-50,-43,-43],lift),
                       'LeftUpLeg':([-50,-92,-78,-30,2,0,-30,-58,-40,-70],lift),'LeftLeg':([-100,-106,-116,-126,-122,-112,-98,-94,-100,-90],lift),'LeftFoot':([-43,-80,-90,-90,-80,-68,-54,-46,-43,-43],lift)})
    if p==3:
        clip.update(toes=(38,26), ground=[5]*10, point={**{b:clip['point'][b] for b in ('RightArm','RightForeArm','LeftArm','LeftForeArm')},
                    **hang([(18,-10,0),(4,-6,-8),(-4,-14,-14),(12,-20,-10),(30,-26,-6),(28,-24,-4),(14,-10,0),(6,-2,0),(26,-18,0),(0,0,0)],[(24,-8,0),(6,-4,-8),(-2,-12,-14),(20,-14,-10),(44,-16,-6),(42,-14,-4),(24,-4,0),(12,2,0),(34,-10,0),(0,0,0)])})
    else:
        own = OWN[p]['stand']
        clip['stand'] = stand([14]*8+[19,own['front']],[14]*8+[20,own['back']],[.84]*8+[.78,first(own['reach'])],firm=[1,0,0,0,0,0,0,.2,1,1])
    return on(p,clip)


def rolls(p):
    """Head first under the blow and over his shoulders. In phase III there is no deck for him to roll on: he goes over in the air."""
    clip = dict(moves=['roll'], source=AGILE+'Stand To Roll', frames=[3,10,16,21,25,29,32,35,38,41,45,50,56,63], ground=['foot']*4+['natural',8,6,8,3.5,2,1]+['foot']*3, cancel=10, enter=True, settle=True,
                nod=[6,14,30,46,66,104,158,226,284,312,342,358,364,366], wind=[.3,.7,1.2,1.3,1.3,1.2,.8,.2,-.4,-.7,-.3,.3,.4,.3], right=['open']*6+['fist']*5+['open']*3, left=['open']*6+['fist']*5+['open']*3)
    if p==3:
        clip['ground'] = [5,6,8,10,12,15,17,17,15,13,10,7,5,5]
        clip['point'] = hang(weight=[0]*11+[.3,.7,.95])
    return on(p,clip)


def backs(p):
    """Out of the blow's way in one low flat glide. His claw stays where it was a moment too long, and is dragged after him."""
    near, far = CARRY[p]
    lean = first(OWN[p]['bend']['Spine'])
    clip = dict(moves=['backflip'], source=AGILE+'Standing Dodge Backward', frames=[1,5,9,12,15,18,21,24,28,33,40], cancel=8, enter=True, settle=True, stance_yaw=[52,44,36,32,32,36,40,44,48,50,52], chest_yaw=[54,64,70,70,64,54,46,44,48,52,55],
                head_yaw=8, toes=(24,8), nod=[6,2,-4,-6,-4,0,6,14,12,8,6], bend=dict(Spine=[lean,14,22,24,22,20,24,30,24,14,lean]), wind=[.3,-.1,-.8,-1.1,-1.2,-1.1,-.9,-.4,0,.2,.3], left='open',
                point=arms([near,(-150,-130),(-168,-160),(-170,-166),(-164,-150),(-150,-126),(-132,-104),(-116,-92),(-120,-92),(-126,-96),near],[far,(-30,-6),(-16,0),(-10,0),(-12,-4),(-20,-14),(-36,-40),(-56,-70),(-62,-58),(-56,-28),far]))
    if p==2:            # a longer one, out of his knees and down into them again
        clip.update(source=AGILE+'Dodging Back', frames=[6,10,14,17,20,37,40,43,46,51,58], blend=[4])
    if p==3:
        clip.update(source=FLOATS, toes=(38,26), ground=[5,5.4,6,6.4,6.4,6,5.4,4.8,4.6,4.8,5], bend=dict(Hips=-4,Spine=[-10,2,10,14,12,8,10,12,6,-2,-10]),
                    point={**clip['point'],**hang(swung(0,16,32,42,44,38,22,6,-6,-4,0),swung(0,20,40,52,54,46,28,8,-8,-5,0))})
    else:
        own = OWN[p]['stand']
        clip['stand'] = stand(own['front'],own['back'],[first(own['reach'])]*7+[.88,.90,.94,first(own['reach'])],firm=[1,.5,0,0,0,0,0,.2,.5,.8,1])
    return on(p,clip)


# ---- only ever seen on the last body --------------------------------------------------------------------------------
# What held him up lets go. He drops onto one knee and one great hand, and the face under the broken mask, his own, looks up from under his hair.
KNEEL = dict(source=AAP+'hard landing', frames=[4,5,6,7,8], settle=False, maskless=True, ground=[5,2,0,-.6,-.6], stance_yaw=40, chest_yaw=[30,34,36,34,34], head_yaw=[16,20,24,26,26], nod=[30,40,46,24,-2], bend=dict(Spine=[10,8,2,-4,-8],Neck=[0,4,10,16,20]),
             wind=[.6,1.,.6,.2,.1], toes=([40,30,20,10,0],8),
             point={**arms([(-122,-92),(-126,-106),(-130,-130),(-132,-152),(-132,-154)],[(-60,-50),(-44,-40),(-44,-36),(-54,-24),(-54,-22)]),
                    'RightUpLeg':([-97,-88,-72,-58,-56],1),'RightLeg':([-116,-132,-162,-181,-184],1),'RightFoot':([-76,-90,-122,-154,-162],1),
                    'LeftUpLeg':([-72,-50,-20,-5,-3],1),'LeftLeg':([-100,-97,-100,-111,-112],1),'LeftFoot':([-66,-54,-43,-43,-43],1)})
LAST = {'Impaled':dict(impaled(left='open',right='open',wind=[.5,.8,.4,.1,.1]),head='level',nod=[8,24,38,46,48]), 'Kneel':KNEEL}

# ---- what he calls out of the deck ----------------------------------------------------------------------------------
STOMP, WIDE, ROAR, POINT, CAST, HAND, AREA, THROW = D+'Stomp', S+'Wide Arm Spell Casting', S+'Mutant Roaring', D+'Pointing', MAGIC+'2H Cast Spell 01', MAGIC+'1H cast spell 01', MAGIC+'2H Magic Area Attack 01', MAGIC+'2H Magic Attack 05'
CALLS = {
    # Hunched over the hand that is no hand, which shakes. Into the deck with it. Nothing, for 18 frames. Then the word, with all of him, and what answers it comes up with his two hands.
    'rem.ariseEntry': ([k(0,src=(STOMP,1)), k(10,src=(STOMP,8),la=-38,lf=74,ra=-60,rf=26,C=34,H=44,L=48,N=10,R=.86,F=15,B=18,nod=40,l='hook',w=.1), k(13,C=40,L=51), k(16,C=32,L=47), k(18,C=38,L=50),
        k(22,src=(STOMP,11),e='out',la=96,lf=120,ra=-150,rf=-120,C=22,H=40,L=6,N=0,R=.94,nod=4,l='open',w=-.2), k(26,src=(STOMP,8),e='in',palm=(.62,.10),ra=-196,rf=-176,C=64,H=52,L=60,R=.76,F=19,B=21,nod=26,w=1.1), k(30,e='out',L=64,nod=30,w=.1), k(52,hold=True),
        k(54,src=(WIDE,8),e='lin',C=76,H=58,L=40,R=.80,nod=-26,ra=-160,rf=-120,w=-1.1), k(60,src=(WIDE,11),e='out',la=-14,lf=58,ra=-176,rf=-204,C=72,H=60,L=14,R=.90,nod=-18,w=-1.3), k(66,src=(WIDE,13),e='in',la=44,lf=92,ra=-200,rf=-248,L=-4,R=.965,nod=-30,w=-1.),
        k(71,la=38,lf=84,ra=-195,rf=-240,L=0), k(76,e='in',la=50,lf=98,ra=-204,rf=-254,L=-10,R=.975,nod=-34), k(86,src=(ROAR,15),la=-58,lf=104,ra=-70,rf=110,C=40,H=42,L=52,N=12,R=.82,F=16,B=18,nod=42,w=.1),
        k(92,src=(ROAR,36),e='in',la=-16,lf=18,ra=166,rf=190,C=92,H=70,L=-4,N=-6,R=.955,F=24,B=27,nod=-28,w=-1.3,r='open'), k(95,src=(ROAR,38),L=-11,nod=-37), k(98,src=(ROAR,39),L=-6,nod=-32), k(101,src=(ROAR,41),L=-12,nod=-38), k(104,src=(ROAR,42),L=-7,nod=-33), k(108,src=(ROAR,44),L=-11,nod=-36),
        k(114,src=(ROAR,57),la=-62,lf=-40,ra=-136,rf=-104,C=60,L=18,N=0,R=.925,F=18,B=19,nod=18,w=.5,r='hook'), home(122)], dict(breathe=False)),
    # He holds his hand out under them, palm up, and lifts them out of the ground. Then he shows them who.
    'rem.ariseWave': ([k(0,src=(CAST,1)), k(10,src=(CAST,21),palm=(.55,.50),ra=-158,rf=-128,C=46,H=44,L=34,R=.86,F=18,B=20,nod=20,w=.1), k(18,src=(CAST,29),palm=(.52,.34),C=42,L=42,R=.81,nod=26,w=0),
        k(24,src=(CAST,37),e='in',palm=(.72,1.10),C=66,H=54,L=8,R=.94,nod=-8,w=-.9), k(30,src=(CAST,42),e='out',la=36,lf=72,ra=-128,rf=-70,C=70,L=-6,R=.975,nod=-22,w=-1.1), k(36,la=30,lf=62,L=-1), k(38,e='in',la=42,lf=80,L=-9,nod=-25), k(46,la=32,lf=66,L=-2), k(48,e='in',la=44,lf=84,L=-11,nod=-27),
        k(54,src=(CAST,55),la=-46,lf=92,ra=-150,rf=-120,C=30,H=40,L=20,R=.91,nod=12,w=.1), k(60,src=(HAND,42),e='in',la=6,lf=3,ra=-172,rf=-160,C=88,H=62,L=18,R=.94,F=23,B=26,nod=4,w=1.), k(66,hold=True), home(76)], {}),
    # One foot up, and down: and it is under Kage that the deck gives. Then the claw closes, and theirs with it.
    'rem.ariseAmbush': ([k(0,src=(STOMP,8)), k(8,src=(STOMP,18),p=0,lt=36,ls=-78,lb=-8,rt=-94,rs=-106,rb=-43,la=46,lf=70,ra=-160,rf=-184,C=40,H=40,L=-4,nod=-8,w=.1), k(14,src=(STOMP,20),L=-8,lt=42,ls=-70,la=52,lf=78),
        k(20,src=(STOMP,25),e='in',p=1,lt=None,ls=None,lb=None,rt=None,rs=None,rb=None,F=25,B=24,R=.84,palm=(.80,.62),ln=-4,ra=-200,rf=-186,C=68,H=54,L=40,nod=12,w=1.2), k(23,e='out',L=45,R=.82,nod=16), k(38,hold=True),
        k(46,src=(STOMP,31),e='in',la=-8,lf=74,ra=-150,rf=-120,C=54,L=22,R=.90,F=22,B=23,nod=-4,l='hook',w=-.5), k(54,src=(STOMP,35),la=-2,lf=84,L=17,R=.915,nod=-8), home(62)], {}),
    # Wide open, and then he throws them at Kage: with both hands, the claw, the other hand, and both again from the deck.
    'rem.ariseStampede': ([k(0,src=(AREA,1)), k(14,src=(AREA,27),la=8,lf=46,ra=164,rf=140,C=86,H=64,L=-8,R=.965,F=20,B=22,nod=-22,r='open',w=-.7), k(24,src=(AREA,30),la=14,lf=56,ra=158,rf=130,L=-14,nod=-27),
        k(30,src=(AREA,40),e='in',palm=(1.0,.95),fist=(.85,1.05),ln=40,C=50,H=46,L=2,R=.91,F=24,B=27,nod=-4,w=1.2), k(34,e='out',L=6), k(39,src=(AREA,47),la=-140,lf=24,ra=-50,rf=14,C=16,H=34,L=-4,R=.91,nod=2,w=.2),
        k(44,src=(AREA,50),e='in',palm=(1.05,.80),ln=36,ra=-150,rf=-110,C=88,H=60,L=4,R=.92,nod=-6,w=1.1), k(48,e='out',L=8), k(53,src=(AREA,54),la=-60,lf=14,ra=-176,rf=-150,C=94,H=62,L=4,nod=0,w=.2),
        k(58,src=(AREA,57),e='in',fist=(1.0,.95),ln=24,la=-150,lf=6,C=12,H=30,L=16,nod=-6,w=1.1), k(62,e='out',L=20), k(68,src=(THROW,26),palm=(.72,.50),fist=(.56,.34),ln=46,C=46,H=44,L=12,R=.80,F=19,B=21,nod=18,w=0),
        k(72,src=(THROW,38),e='in',palm=(.95,1.25),fist=(.80,1.38),C=60,H=52,L=12,R=.95,F=24,B=27,nod=-14,w=-1.2), k(77,src=(THROW,42),e='out',la=22,lf=44,ra=36,rf=60,L=2,nod=-20), home(94)], {}),
}

CLIPS = {
    'Walk': WALK, key('Walk',2): WALK2, key('Walk',3): GLIDE,
    'Run': RUN, key('Run',2): RUN2, key('Run',3): RUN3,
}
for p in (1,2,3):
    CLIPS.update({key('Block',p):guard(p), key('Parry',p):turned(p), key('HitRecoil',p):reels(p), key('GetUp',p):pulled(p),
                  key('Crouch',p):crouches(p), key('Jump',p):leaps(p), key('Roll',p):rolls(p), key('BackStep',p):backs(p)})
    for name,clip in down(p).items():
        if name!='KnockOutLoser':
            CLIPS[key(name,p)] = clip
        elif p==3:
            CLIPS[name] = {f:v for f,v in clip.items() if f!='stance'}
CLIPS.update({name:dict(clip,phase=3,left='open',right='open') for name,clip in LAST.items()})
CLIPS.update({name:drawn(name,keys,'arise',**more) for name,(keys,more) in CALLS.items()})
