"""What Utsushi does between its attacks: it walks, runs, jumps, dodges, guards, parries, is hit, falls, gets up and kneels beaten, in both of its stances.

Borrowed Face is Kage played by an actor who has watched him from the front. The steps and gestures are his, and each is off by a little: the hips never rise
or sink as it walks, the arms keep time half a beat late, and the head comes last of all.
Borrowed Blade (the clips named @borrowed) is the same body put on back to front: its back is turned to us, the lean face looks ahead, the crescents cross the
other way, and what the feet do is run backwards: it steps down on its toes and leaves from the heel.

Each stance is carried as its Idle has it (FACE, BACK), and every other clip comes out of that and goes back into it, so nothing jumps where the game cuts from
one to another. A clip is written in rows, one an exposure (at), and clip() turns them into the fields of moves.py and of utsushi_parts.py.
"""
from math import acos, atan2, cos, degrees, hypot, pi, radians, sin

from characters.utsushi import CLIPS as HIS     # only its Idle is in it as yet: utsushi.py asks for this file after it
from falls import falls, impaled

SHIELD = 'Pro Sword and Shield Pack/sword and shield '
MAGIC = 'Pro Magic Pack/'
IDLE = HIS['Idle']

# ---- its legs --------------------------------------------------------------------------------------------------------
LEGS = 1.30                                     # UtsushiCostume.legs: how much longer its thighs are drawn than the rig's
THIGH, SHIN, ANKLE = 20.18*LEGS, 18.67, 5.76    # mm, and how high the ankle is over the sole
SOCKET, FLAT = 2.65, -42.5                      # how far the hip sockets hang below its hips, and where a foot bone points when the sole is on the deck
HEEL, TOE = (-4.8,-ANKLE), (9,-ANKLE)


def leg(x, z):
    """The angles of thigh and shin that put an ankle x mm ahead of its hip socket and z mm above it, the knee forward."""
    d = min(hypot(x,z),(THIGH+SHIN)*.994)
    aim, knee = atan2(z,x), acos(max(-1,min(1,(THIGH**2+d*d-SHIN**2)/(2*THIGH*d))))
    shin = degrees(atan2(d*sin(aim)-THIGH*sin(aim+knee),d*cos(aim)-THIGH*cos(aim+knee)))
    return degrees(aim+knee), shin-360 if shin>0 else shin         # never across 180, or an in-between swings it round the other way


def foot(x, lean=0, up=0):
    """An ankle, its height and the lean of its sole: over a foot whose flat ankle would stand x mm ahead of its hips. A lean below 0 has it on the ball of
    the foot, above 0 on the heel. up is how far the foot is off the deck."""
    px, pz = HEEL if lean>0 else TOE
    c, s = cos(radians(lean)), sin(radians(lean))
    return x+px-(px*c-pz*s), ANKLE+up+pz-(px*s+pz*c), lean


def legs(high, near, far, sockets=((0,SOCKET),(0,SOCKET))):
    """The point field of both legs, all the way: how high its hips are over the deck in each exposure and where each ankle is, (ahead of its hips, height, lean).
    sockets: how far ahead of its hips and how far below them each leg begins, for a take whose hips swing."""
    out = {}
    for side,feet,(ahead,below) in (('Right',near,sockets[0]),('Left',far,sockets[1])):
        ahead = ahead if isinstance(ahead,list) else [ahead]*len(feet)
        found = [leg(x-s,z-(h-below)) for h,(x,z,_),s in zip(high,feet,ahead)]
        out.update({side+'UpLeg':([round(a,1) for a,_ in found],1), side+'Leg':([round(b,1) for _,b in found],1), side+'Foot':([round(FLAT+f[2],1) for f in feet],1)})
    return out


OPENED = (-4.5,3), (8.1,2.7)        # the sockets in a take that stands as Kage does, open to us: the far hip leads


def walk(cycle, stride, high, backwards=False):
    """Both feet through one cycle of a walk, one exposure a source frame. The game carries it at an even pace, so a sole that is down goes back under it at an
    even pace too, and the foot in the air leaves it and comes back to it at that pace. The hips stay at one height all the way: a step as an actor takes it.
    backwards: down on the toes and off from the heel, as a film of it run back."""
    on, mid = .60, 1.2              # the share of a cycle a foot is down, and where its middle is ahead of the hips
    reach = stride*on/2

    def planted(s):
        """s from its landing (0) to its last touch (1)."""
        if backwards:
            lean = -30*(1-s/.34)**1.4 if s<.34 else 0 if s<.8 else 15*((s-.8)/.2)
        else:
            lean = 15*(1-s/.2) if s<.2 else 0 if s<.60 else -32*((s-.60)/.40)**1.5
        return foot(mid+reach*(1-2*s),lean)
    feet = []
    for lands in (.5,0):
        path = []
        for f in range(cycle):
            s = (f/cycle-lands)%1
            if s<=on:
                path.append(planted(s/on))
                continue
            q = (s-on)/(1-on)
            (x0,z0,a0), (x1,z1,a1) = planted(1), planted(0)
            e = q*q*(3-2*q)
            up = 4.2*sin(pi*q)**1.2
            lean = a0+(a1-a0)*e+(-13*sin(pi*min(1,q*2))*(1-q) if not backwards else 10*sin(pi*q))
            path.append((x0+(x1-x0)*e-stride*(1-on)*q*(1-q)*(1-2*q),z0+(z1-z0)*e+up,lean))
        feet.append(path)
    turn = [cos(2*pi*(f-10)/cycle) for f in range(cycle)]
    return legs([high]*cycle,*feet,sockets=(([3.2-1.1*t for t in turn],SOCKET),([3.7+1.1*t for t in turn],2.3)))


# Kage's run, as his take has it: how high the hips are, and where either ankle is (ahead of them, height over the deck, lean), frame by frame. It sinks as a foot
# comes down and flies from one to the other. Solved again for its longer thighs, or the foot that is down would slide.
RUN = SHIELD+'run'
RUN_HIGH = [37.0,37.9,38.9,39.4,39.4,39.8,39.1,37.9,37.3,37.4,38.2,39.5,41.1,41.8,41.8,41.2,40.7,38.8,37.3,36.5,36.5]
RUN_NEAR = [(-10.0,6.8,-9),(-16.4,8.2,-20),(-22.0,10.0,-38),(-26.7,12.8,-61),(-28.0,16.4,-74),(-26.6,21.1,-91),(-22.5,25.4,-108),(-16.6,28.4,-118),(-9.8,29.2,-116),(-4.7,28.2,-104),(-1.0,25.7,-84),
            (3.1,22.3,-60),(7.4,18.3,-32),(11.9,15.4,-15),(17.1,12.7,-3),(21.6,9.8,7),(23.4,7.0,9),(17.6,5.8,1),(10.8,5.76,0),(4.0,5.76,0),(-2.9,5.85,-2)]
RUN_FAR = [(1.2,21.2,-88),(4.2,20.9,-82),(7.4,20.2,-70),(12.2,17.6,-46),(19.4,13.2,-12),(23.8,8.8,8),(22.7,6.5,7),(17.0,5.8,1),(10.2,5.76,0),(3.4,5.76,0),(-3.5,5.85,-2),(-10.4,7.0,-11),(-16.8,8.9,-28),
           (-22.2,12.7,-58),(-25.6,18.0,-76),(-25.5,24.0,-94),(-21.7,28.6,-110),(-15.9,31.0,-120),(-10.0,31.2,-118),(-5.4,29.2,-108),(-2.4,25.8,-98)]
RUN_HIPS = (([.9,.8,.8,.8,.9,1.2,1.5,1.8,2.3,2.9,3.2,3.4,3.3,3.1,2.9,3.0,3.1,3.3,3.1,2.5,1.8],3.65), ([3.9,4.1,4.0,3.8,3.7,3.7,3.6,3.5,3.1,2.3,1.6,1.0,.8,.9,1.2,1.5,1.8,1.9,2.2,2.7,3.3],3.05))

# The run of the second stance is a take that backs away, played from its end: it is carried ahead over feet that swing low and reach for the deck with the toes.
AWAY = SHIELD+'run (2)'
AWAY_HIGH = [36.2,36.6,37.3,38.2,39.4,39.2,37.6,36.4,36.6,37.7,39.0,40.4,41.1,40.9,39.0,37.2]
AWAY_NEAR = [(.8,5.76,0),(-6.4,6.1,-4),(-13.4,7.6,-16),(-18.6,10.0,-40),(-22.6,12.6,-60),(-26.7,15.2,-74),(-26.8,16.6,-80),(-21.7,16.6,-74),(-14.1,15.4,-56),(-5.1,13.2,-36),(4.6,11.6,-24),
             (12.9,10.6,-20),(19.4,9.8,-20),(21.6,8.0,-15),(15.2,6.2,-5),(8.0,5.76,0)]
AWAY_FAR = [(4.2,12.0,-32),(11.3,12.0,-27),(17.8,11.5,-22),(23.9,10.8,-18),(28.3,9.9,-18),(27.4,8.6,-17),(21.9,6.5,-7),(14.8,5.76,0),(7.6,5.76,0),(.4,6.0,-3),(-6.8,7.2,-13),(-12.4,9.4,-36),(-16.4,11.7,-56),
            (-17.8,13.4,-66),(-14.6,14.0,-66),(-5.9,13.4,-54)]
AWAY_HIPS = (([.6,.3,-.1,-.4,-.7,-1.3,-1.9,-2.3,-2.2,-1.7,-1.3,-.9,-.5,.4,1.1,1.2],3.0), ([6.1,6.3,6.5,6.6,6.8,7.1,7.4,7.6,7.6,7.3,7.1,6.8,6.6,6.3,5.9,5.9],2.9))


# ---- its stances -----------------------------------------------------------------------------------------------------
def carried(idle, open):
    """How a stance holds itself, read from its Idle."""
    first = lambda v: v[0] if isinstance(v,list) else v
    aim = {bone:first(v[0]) for bone,v in idle['point'].items()}
    return dict(near=(first(idle['blade']),first(idle.get('weapon_yaw',0))), far=(first(idle['off_blade']),first(idle.get('off_yaw',0))),
                arm=(aim['RightArm'],aim['RightForeArm']), off=(aim['LeftArm'],aim['LeftForeArm']), open=open, spine=idle.get('bend',{}).get('Spine',0), neck=0,
                chin=idle.get('chin',0), loll=idle.get('loll',0), face=idle.get('face',0), roll=idle.get('roll',0), off_roll=idle.get('off_roll',0),
                shoulders={bone:v for bone,v in idle['point'].items() if 'Shoulder' in bone})


FACE = carried(IDLE,(50,43))
# Borrowed Blade: the mirror's other side. What Kage shows of his chest it shows of its back, its near shoulder leads, and the lean face looks at him over it. The
# wrists have crossed the other way, and a crescent stands past each side of its head like a horn. Lower and wider than the first.
WIDE = dict(front=28, back=28, reach=.94, flat=True)
BACK_IDLE = dict(IDLE, blade=[64]*32, off_blade=[114]*32, weapon_yaw=0, off_yaw=0, roll=0, off_roll=180, chin=3, loll=-6, face=180, stance_yaw=-50, chest_yaw=-46, head_yaw=1,
                 stand=WIDE, bend=dict(Spine=2), point=dict(RightArm=(-56,.95),RightForeArm=(28,.95),LeftArm=(-100,.95),LeftForeArm=(86,.95)))
BACK = carried(BACK_IDLE,(-50,-46))
UPRIGHT = 83        # where the lowest bone of its spine points in the Idle of the second stance, degrees up from ahead


def at(time, near=None, far=None, arm=None, off=None, open=None, spine=None, neck=None, ground='foot', **more):
    """One exposure. What it leaves out is as the stance carries it.
    time   on the source, 30 a second. near far  the right crescent and the left one: degrees up from forward, or (degrees, degrees toward the camera)
    arm off  the right arm and the left: (upper arm, forearm). open  how far hips and chest are turned to the camera. spine neck  how far they are bowed
    lean   how far the trunk leans back, in the picture. The second stance needs it in place of spine: that bow turns away with the body, and with its back to us
           it would lean toward us or away"""
    return dict(time=time, near=near, far=far, arm=arm, off=off, open=open, spine=spine, neck=neck, ground=ground, more=more)


def clip(who, source, rows, feet=None, sockets=OPENED, weight=.94, **fields):
    """A clip of the stance who. feet: (height of the hips, near foot, far foot) for each row, in place of the take's legs. sockets as in legs()."""
    def column(name):
        out = []
        for r in rows:
            v = r[name] if r[name] is not None else who[name]
            out.append((v,who[name][1]) if name in ('near','far') and not isinstance(v,tuple) else v)
        return out
    near, far, arm, off, open_, count = *(column(n) for n in ('near','far','arm','off','open')), len(rows)
    point = dict(who['shoulders'])
    for side,keys in (('Right',arm),('Left',off)):
        point.update({side+bone:([k[i] for k in keys],weight) for i,bone in enumerate(('Arm','ForeArm'))})
    if any('lean' in r['more'] for r in rows):
        point = {'Spine':([UPRIGHT+r['more'].pop('lean',0) for r in rows],1), **point}      # first, or it would carry the arms off their aim
    if feet:
        point.update(legs(*(list(v) for v in zip(*feet)),sockets=sockets))
    spec = dict(source=source, frames=[r['time'] for r in rows], blade=[k[0] for k in near], weapon_yaw=[k[1] for k in near], off_blade=[k[0] for k in far], off_yaw=[k[1] for k in far],
                roll=who['roll'], off_roll=who['off_roll'], stance_yaw=[k[0] for k in open_], chest_yaw=[k[1] for k in open_], bend=dict(Spine=column('spine')), point=point,
                ground=[r['ground'] for r in rows])
    if any(r['neck'] for r in rows):
        spec['bend']['Neck'] = column('neck')
    for name in ('chin','loll','face'):
        spec[name] = [r['more'].get(name,who[name]) for r in rows]
    for name in {n for r in rows for n in r['more']}-{'chin','loll','face'}:
        spec[name] = [r['more'].get(name,0) for r in rows]
    return {**spec, **fields}


def steady(who, count):
    """The fields of a loop that carries everything as the stance does."""
    return dict(blade=[who['near'][0]]*count, weapon_yaw=who['near'][1], off_blade=[who['far'][0]]*count, off_yaw=who['far'][1], roll=who['roll'], off_roll=who['off_roll'],
                chin=who['chin'], loll=who['loll'], face=who['face'], loop=True, cancel=0)


HIGH, LOW = 42.4, 39.2       # how high its hips are when it stands, and all through its walk, in the first stance and in the second


def sway(count, middle, much, late=0., beats=1):
    """One value a frame of a loop: middle, and much either way, beats times a cycle, late by a share of a beat."""
    return [round(middle+much*sin(2*pi*(f*beats/count-late)),2) for f in range(count)]


def swung(count, arm, off, late, much, beats=1):
    """The arms of a loop: held as arm and off say, and carried along a little by the steps. The near one goes one way as the far one goes the other when it is
    once a cycle, and both alike when it is once a step. The forearms are later than the upper arms, and what they hold is later still."""
    other = .5 if beats==1 else 0
    return dict(RightArm=(sway(count,arm[0],much,late,beats),.95), RightForeArm=(sway(count,arm[1],much*1.3,late+.12,beats),.95),
                LeftArm=(sway(count,off[0],much,late+other,beats),.95), LeftForeArm=(sway(count,off[1],much*1.3,late+other+.12,beats),.95))


def fallen(who, chest=None):
    """How it falls: falls.py, with both crescents. As the blow lands both arms are where the stance has them; its near arm comes to lie along its side and the
    far one is flung out over its head, a crescent in each hand. The eyes go out as it is knocked out, and when nothing holds the smiling mask any more it
    cracks and slides round to us.
    chest  for a stance with its back to us: {clip: (hips, chest)}, how the fall turns it over on the way down. Its head then looks ahead, and goes back as the
           take's does (HANGS)."""
    over = [66,104,150,172,181,177,178], [72,90,124,164,186,181,180]        # the far arm from the moment its shoulders touch
    out = [-62,-24,8,-8,-36,-44,-26,-4,14,30,44,54], [-40,14,42,12,-30,-36,-8,16,32,46,56,62]     # flung up by the blow, dropped while it stands a breath, and left behind
    far = lambda before, keys, weights: dict(point={bone:(list(b)+list(k),weights) for bone,b,k in zip(('LeftArm','LeftForeArm'),before,keys)})
    clips = falls(blade=(who['near'][0],-2), weapon_yaw=(who['near'][1],14), off_blade=(who['far'][0],178), off_yaw=(who['far'][1],-10), roll=who['roll'], off_roll=who['off_roll'],
                  death={**far(([66]*13,[72]*13),over,[0]*12+[.5]+[1]*7),'dies':84},
                  launched=far(([0,-6,10,24,36,46,54,60,64],[0,14,26,36,44,52,58,64,68]),([66],[72]),[0,.5]+[.9]*6+[.95,1]),
                  getup={**far(([178,150,70]+[70]*7,[180,170,120]+[120]*7),([],[]),[1,1,.55]+[0]*7),'ground':['body']*7+['foot']*3,
                         'bend':dict(LeftUpLeg=[0]*6+[10,7,4.7,4.4], LeftLeg=[0]*6+[-10,-7,-4.7,-4.4])},      # its longer thigh would hold the front foot over the deck
                  loser={**far(out,over,[.95,.92,.9,.88]+[.85]*6+[.9,.95]+[1]*7),'dies':28})
    # Both arms start from the stance, or they would jump out of it.
    for key, held in dict(Death=[.95,.85,.65,.4,.2], KnockOutLoser=[.95,.8,.6], Launched=[.95,.6]).items():
        for bone,keep in zip(('RightArm','RightForeArm','LeftArm','LeftForeArm'),who['arm']+who['off']):
            angles, weights = (list(v) for v in clips[key]['point'][bone])
            for i,w in enumerate(held):
                angles[i], weights[i] = round(keep+(angles[i]-keep)*(1-w/.95),1) if weights[i] else keep, max(w,weights[i])
            clips[key]['point'][bone] = angles, weights
    # And as it gets up they come back into it.
    for bone,keep in zip(('RightArm','RightForeArm','LeftArm','LeftForeArm'),who['arm']+who['off']):
        angles, weights = (list(v) for v in clips['GetUp']['point'][bone])
        angles[6:], weights[6:] = [keep]*4, [.4,.7,.9,.95]
        clips['GetUp']['point'][bone] = angles, weights
    lies = dict(chin=0, loll=12)
    share = dict(Death=[0,.1,.3,.6]+[1]*16, Launched=[0,.1,.3,.5,.7,.9]+[1]*4, GetUp=[1,1,1,1,.8,.6,.4,.2,.1,0], KnockOutLoser=[0,.1,.2,.3,.4,.5,.6,.7,.8,.9]+[1]*9)
    for key, keys in share.items():
        for name, rest in lies.items():
            clips[key][name] = [round(who[name]+(rest-who[name])*w,1) for w in keys]
        clips[key]['face'] = who['face']
        # The take lies with its head far back, and the knot of the hood would go through the deck: it lies level.
        level = [min(74 if chest else 94,h) for h in HANGS[key]]
        if chest:
            clips[key].update(stance_yaw=chest[key][0], chest_yaw=chest[key][1], head_yaw=1)
        clips[key]['chin'] = [round(c-l if chest else c+h-l,1) for c,h,l in zip(clips[key]['chin'],HANGS[key],level)]
    # Struck out on its feet the head rolls once round before the rest goes over.
    for name, extra in dict(chin=[0,8,-6,-14,-4,10,14,6], loll=[0,-6,-16,-6,12,20,14,5]).items():
        clips['KnockOutLoser'][name] = [round(v+e,1) for v,e in zip(clips['KnockOutLoser'][name],extra+[0]*11)]
    turned = 72 if who['face']==0 else -72
    clips['KnockOutLoser'].update(crack=[0]*12+[.2,.7,1,1,1,1,1], face=[who['face']]*13+[who['face']+round(turned*w) for w in (.05,.2,.5,.8,.95,1)])
    return clips


# The falls of the second stance: the blow turns its back away from us first, and it goes over as everybody does. The rest of each list is the take's own turn.
TURNS = dict(
    Death=([-50,-46,-40,-34,-28,-24,-20,-19,-27,-37,-38,-22,9,17,13,19,19,19,19,21],[-46,-42,-36,-31,-28,-26,-26,-21,-24,-32,-34,-27,4,18,18,23,25,28,32,30]),
    Launched=([-50,-44,-34,-24,-14,-7,-3,-2,-4,16],[-46,-41,-34,-27,-22,-18,-16,-15,-17,18]),
    GetUp=([21,19,14,6,-12,-31,-40,-46,-50,-50],[30,28,16,4,-18,-28,-36,-42,-46,-46]),
    KnockOutLoser=([-50,-47,-44,-41,-38,-34,-29,-23,-16,-9,-3,1,16,13,19,19,19,19,21],[-46,-44,-41,-38,-35,-31,-27,-22,-17,-13,-11,-12,18,18,23,25,28,32,30]))
# How far back the head hangs in the take, 0 upright, 90 on the deck.
HANGS = dict(Death=[0,24,46,62,68,64,52,42,36,28,22,18,54,80,125,133,125,121,114,109], Launched=[0,14,40,62,76,88,100,106,111,79], GetUp=[109,121,130,120,60,34,14,6,2,0],
             KnockOutLoser=[0,26,58,64,64,63,64,67,72,80,92,105,79,125,133,125,121,114,109])


def crouched(near, far):
    """The legs of a crouch, held: hips low, the near foot on its ball and the far one flat."""
    return {bone:(angles[0],1) for bone,(angles,_) in legs([33],[foot(near,-46)],[foot(far)],sockets=OPENED).items()}


def beaten(who, face):
    """Down on one knee with its arms fallen open, and the mask, which nobody needs any more, turns to the audience."""
    first, turn, away = who['face'], face-who['face'], -1 if who['open'][0]<0 else 1
    high, wide, drops = (HIGH,26,[-50,-62,-70,-74,-76]) if away>0 else (LOW,28,[60,-4,-46,-66,-76])
    bow = lambda much: dict(spine=much) if away>0 else dict(lean=-much)
    return clip(who,KNELT,[
        at(1),
        at(3,**bow(2),open=(48*away,42*away),chin=who['chin']+4),
        at(6,(8,6),(drops[0],8),arm=(-104,-52),off=(-60,-52),**bow(8),open=(46*away,40*away),chin=8,loll=0,face=first+turn*.05,crack=.05),
        at(9,(-34,6),(drops[1],8),arm=(-100,-70),off=(-60,-58),**bow(14),open=(43*away,38*away),chin=16,loll=-4,face=first+turn*.15,crack=.35),
        at(12,(-66,6),(drops[2],8),arm=(-106,-88),off=(-58,-58),**bow(19),open=(41*away,37*away),chin=22,loll=0,face=first+turn*.4,crack=.7),
        at(15,(-88,6),(drops[3],8),arm=(-114,-104),off=(-56,-54),**bow(21),open=(40*away,36*away),chin=22,loll=8,face=first+turn*.72,crack=.9),
        at(18,(-98,6),(drops[4],8),arm=(-120,-114),off=(-54,-50),**bow(20),open=(40*away,36*away),chin=18,loll=15,face=first+turn*.94,crack=1),
        at(21,(-100,6),(drops[4],8),arm=(-121,-116),off=(-54,-49),**bow(19),open=(40*away,36*away),chin=17,loll=17,face=face,crack=1)],
        feet=[(high,foot(-wide),foot(wide)),(min(high+.4,42.8),foot(-27,-8),foot(27)),(min(high,41),foot(-26.6,-20),foot(27)),(38,foot(-25.6,-34),foot(26.6)),(35.8,foot(-25,-42),foot(26.4)),
              (34.8,foot(-24.6,-44),foot(26)),(34.6,foot(-24.4,-44),foot(26)),(34.8,foot(-24.4,-44),foot(26))],
        sockets=(([-4.6,-4.6,-3.8,-2.5,-1.9,-2.1,-2,-1.7],3.6),([8.5,8.4,8.1,7.2,6.3,6.1,6,6],3.2)), ground=['foot']*3+['body']*5, settle=False, enter=True)


BLOCK, REEL = SHIELD+'block idle', SHIELD+'impact (3)'
BACKWARD, CROUCHED, KNELT = 'Agile/Standing Dodge Backward', MAGIC+'Crouch Walk Forward', MAGIC+'Standing Idle To Crouch'
CLIPS = {
    # ================ Borrowed Face
    # The arms of a walk are aimed a little apart from the Idle's, so that both hands are where they are there: its chest is less open to us.
    'Walk': dict(source=SHIELD+'walk', frames=list(range(1,34)), period=33, fps=12, bend=dict(Spine=-4),
                 **{**steady(FACE,33),'loll':sway(33,FACE['loll'],3.5,.18),'blade':sway(33,FACE['near'][0],2.6,.8,2),'off_blade':sway(33,FACE['far'][0],2.6,.8,2)}, point={**walk(33,81.9,HIGH),**swung(33,(-122,-36),(-56,-46),.5,2.2,2)}),
    # Kage's run, but only from the hips down: the near sleeve streams out behind it, the far crescent points the way, and what is above the belt keeps time a little late.
    'Run': dict(source=RUN, frames=list(range(1,22)), period=21, ground='natural', bend=dict(Spine=8),
                **{**steady(FACE,21),'blade':sway(21,188,9,.30),'weapon_yaw':0,'off_blade':sway(21,17,8,.80),'off_yaw':0}, point={**legs(RUN_HIGH,RUN_NEAR,RUN_FAR,RUN_HIPS),**swung(21,(-154,-170),(-32,2),.05,9)}),
    # Down on the ball of the rear foot.
    'Crouch': dict(IDLE, stance_yaw=50, chest_yaw=43, frames=IDLE['frames'][::2], blade=[30]*16, off_blade=[-20]*16, stand=None, bend=dict(Spine=8), point={**IDLE['point'],**crouched(-17,25)}),
    # Picked up by its elbows like a puppet: the arms go first and the legs dangle after, and as the strings are let go it folds, arms last.
    'Jump': clip(FACE,SHIELD+'jump (2)',[
        at(3,arm=(-128,-60),off=(-58,-30),spine=8),
        at(6,(-10,6),(-60,6),arm=(-164,-100),off=(-24,-60),spine=-2),
        at(8,(-56,4),(-80,4),arm=(166,-108),off=(20,-74),spine=-6,chin=2,loll=10),
        at(10,(-78,4),(-98,4),arm=(148,-94),off=(38,-86),spine=-4,chin=12,loll=18),
        at(17,(-60,4),(-86,4),arm=(158,-106),off=(24,-74),spine=2,chin=4,loll=8),
        at(24,(-30,6),(-70,6),arm=(176,-110),off=(6,-60),spine=16,chin=-4,loll=-4),
        at(29)],feet=[(35,foot(-27),foot(27)),(47,foot(-21,-52),foot(20,-44)),(48,foot(-19,-66),foot(20,-34,13)),(51,foot(-7,-74),foot(15,-62,3)),(49,foot(-17,-50),foot(23,-30,2)),
                      (33.6,foot(-28,-30),foot(29)),(HIGH,foot(-26),foot(26))], cancel=1, enter=True, settle=True),
    # The curtain falls: down behind the bell sleeve, once round on its own heel as it goes under the blow, and up out of it as if nothing had been. yaw turns away
    # from us, and the way a crescent points counts toward us, so the two run against each other. The far one is swung out level to trail behind it.
    'Roll': clip(FACE,[(0,CROUCHED,1),(20,CROUCHED,21),(30,IDLE['source'],1)],[
        at(0,(40,368),(-38,366),yaw=-360),
        at(3,(-30,346),(-24,284),arm=(-60,30),off=(-84,-60),spine=10,yaw=-338,chin=2,loll=0),
        at(7,(-112,284),(-14,112),arm=(-14,46),off=(-132,-140),spine=20,yaw=-276,chin=4,loll=-8),
        at(11,(-120,198),(-8,16),arm=(-44,24),off=(-140,-152),spine=24,yaw=-190,chin=6,loll=-10,ground='body'),
        at(15,(-116,112),(-10,-70),arm=(-58,8),off=(-138,-148),spine=24,yaw=-104,chin=2,loll=-6),
        at(19,(-84,48),(-14,-124),arm=(-60,6),off=(-124,-126),spine=18,yaw=-40,chin=0,loll=4),
        at(24,(-4,14),(-30,-48),arm=(-72,6),off=(-84,-62),spine=6,yaw=-6,chin=-2,loll=14),
        at(30,yaw=0)], centre='still', cancel=6, enter=True, settle=True),
    # It goes and its arms stay: for a beat both crescents are where it stood, held out to him, and then they come after it.
    'BackStep': clip(FACE,BACKWARD,[
        at(3),
        at(8,(18,4),(-20,4),arm=(-60,-10),off=(-40,-14),spine=4),
        at(12,(4,0),(-14,0),arm=(-16,-6),off=(-14,-10),spine=14,chin=-10,loll=2),
        at(16,(2,0),(-12,0),arm=(-6,-2),off=(-6,-6),spine=20,chin=-14,loll=-4),
        at(20,(4,0),(-12,0),arm=(-4,2),off=(-4,-2),spine=18,chin=-12,loll=-8),
        at(24,(20,2),(-20,2),arm=(-30,14),off=(-20,-10),spine=10,chin=-4,loll=2),
        at(29,(54,6),(-34,6),arm=(-90,4),off=(-46,-26),spine=6,chin=2,loll=14),
        at(35,(46,8),arm=(-118,-26),off=(-60,-36),spine=0,loll=10),
        at(42)], feet=[(40.4,foot(-26),foot(26)),(39.4,foot(-14,-6),foot(27,-14)),(42.4,foot(3,-12),foot(21,-24,3)),(43.9,foot(1,-38),foot(8,-40,8)),(43.4,foot(-19,-24,8),foot(-3,-44)),
              (39.9,foot(-29,-16,3),foot(6,-10)),(36.4,foot(-30,-14),foot(21)),(40.4,foot(-28),foot(25)),(42.4,foot(-26),foot(26))],
        moves=['backflip'], cancel=7, enter=True, settle=True),
    # Kage's guard with one blade too many: the two crescents cross in front of its breast, bowed away from each other, and the mask looks through between them.
    'Block': clip(FACE,[(0,BLOCK,1),(16,BLOCK,9)],[
        at(0,open=(68,59),roll=0,off_roll=180),
        at(3,(50,6),(64,0),arm=(-78,6),off=(-66,14),open=(68,59),spine=1,roll=15,off_roll=165),
        at(6,(46,0),(122,-4),arm=(-26,8),off=(-30,24),open=(68,59),spine=4,roll=180,off_roll=0),
        at(16,(48,0),(134,-6),arm=(-20,6),off=(-24,26),open=(68,59),spine=3,roll=180,off_roll=0)], stand=dict(front=22, back=24, reach=.93, flat=True), head_yaw=7, cancel=0, enter=True),
    'Parry': clip(FACE,[(0,BLOCK,1),(15,BLOCK,8)],[
        at(0,(48,0),(134,-6),arm=(-20,6),off=(-24,26),open=(68,59),spine=3,roll=180,off_roll=0),
        at(2,(80,-4),(100,2),arm=(-20,30),off=(-18,18),open=(60,48),spine=-4,roll=180,off_roll=0),
        at(4,(16,10),(100,-6),arm=(-18,4),off=(10,56),open=(52,34),spine=10,loll=0,roll=180,off_roll=0),
        at(7,(-16,14),(106,-8),arm=(-30,-14),off=(16,62),open=(52,36),spine=12,loll=-6,roll=180,off_roll=0),
        at(11,(26,6),(122,-8),arm=(-32,2),off=(-10,46),open=(62,50),spine=6,loll=0,roll=180,off_roll=0),
        at(15,(48,0),(134,-6),arm=(-20,6),off=(-24,26),open=(68,59),spine=3,roll=180,off_roll=0)], stand=dict(front=22, back=24, reach=.93, flat=True), head_yaw=7, cancel=3),
    # The blow goes through all of it, and the head takes it last: the trunk is already on its way back when the mask is thrown over, and the mask swings on when
    # everything else stands.
    'HitRecoil': clip(FACE,REEL,[
        at(4,neck=12,chin=2),
        at(7,(56,4),(-20,8),arm=(-108,-20),off=(-40,-6),spine=0,neck=26,chin=16,loll=2,face=6),
        at(9,(70,0),(4,10),arm=(-100,6),off=(-16,20),spine=0,neck=22,chin=14,loll=-6,face=20),
        at(12,(64,0),(8,10),arm=(-104,0),off=(-20,18),spine=2,neck=4,chin=-4,loll=-20,face=34),
        at(15,(50,4),(-16,8),arm=(-114,-20),off=(-44,-8),spine=9,neck=-6,chin=-12,loll=-10,face=16),
        at(18,(36,8),(-44,6),arm=(-124,-42),off=(-66,-44),spine=9,neck=10,chin=6,loll=14,face=-6),
        at(20,(38,8),(-42,6),spine=2,neck=6,chin=-2,loll=16,face=0),
        at(22)], stand=dict(front=26, back=28, reach=.95, flat=True), head='free', cancel=5, settle=True),
    # Straight over backwards and flat on its back (falls.py).
    **fallen(FACE),
    # Kage's spear or yari through its head: down on both knees, hanging on the shaft.
    'Impaled': impaled(blade=(FACE['near'][0],-44), weapon_yaw=(FACE['near'][1],0), off_blade=(FACE['far'][0],-50), off_yaw=(FACE['far'][1],0), roll=FACE['roll'], off_roll=FACE['off_roll'],
                       chin=[-4,0,0,0,0], loll=[5,4,6,8,8], face=0, crack=[.4,1,1,1,1], dies=57),
    'Kneel': beaten(FACE,90),
    # ================ Borrowed Blade
    'Idle@borrowed': BACK_IDLE,
    'Walk@borrowed': dict(source=[(0,SHIELD+'walk (2)',39),(38,SHIELD+'walk (2)',1)], frames=list(range(38)), period=38, fps=12, stance_yaw=-8, chest_yaw=-30, head_yaw=3, swing=True, bend=dict(Spine=0),
                          **{**steady(BACK,38),'loll':sway(38,BACK['loll'],4,.6),'blade':sway(38,BACK['near'][0],2.6,.8,2),'off_blade':sway(38,BACK['far'][0],2.6,.8,2)}, point={**walk(38,71.5,LOW,backwards=True),**swung(38,(-45,19),(-95,97),.5,2.2,2)}),
    'Run@borrowed': dict(source=[(0,AWAY,17),(16,AWAY,1)], frames=list(range(16)), period=16, ground='natural', stance_yaw=-20, chest_yaw=-40, head_yaw=2, swing=True, bend=dict(Spine=20),
                         **{**steady(BACK,16),'blade':sway(16,186,7,.30),'weapon_yaw':0,'off_blade':sway(16,148,7,.80),'off_yaw':0}, point={**legs(AWAY_HIGH,AWAY_NEAR,AWAY_FAR,AWAY_HIPS),**swung(16,(-148,-172),(-190,-214),.05,7)}),
    'Crouch@borrowed': dict(BACK_IDLE, frames=BACK_IDLE['frames'][::2], blade=[60]*16, off_blade=[118]*16, stand=None, bend=dict(Spine=8), point={**BACK_IDLE['point'],**crouched(-16,26)}),
    # Lifted by the scruff of its neck and by the arm that is behind it: the rest hangs from there, and as it lands that arm is the last to come down.
    'Jump@borrowed': clip(BACK,SHIELD+'jump (2)',[
        at(3,arm=(-66,10),off=(-104,92),lean=-6),
        at(6,(6,0),(136,0),arm=(-74,-46),off=(-132,138),loll=-2,lean=-12,chin=-8),
        at(8,(-70,0),(156,0),arm=(-78,-82),off=(-154,172),loll=4,lean=-20,chin=-16),
        at(10,(-98,0),(172,0),arm=(-74,-94),off=(-166,192),loll=8,lean=-24,chin=-20),
        at(17,(-84,0),(154,0),arm=(-68,-80),off=(-150,168),loll=2,lean=-18,chin=-12),
        at(24,(-6,0),(132,0),arm=(-24,-6),off=(-124,122),loll=-14,lean=4,chin=4),
        at(29,lean=0)],feet=[(34,foot(-28),foot(28)),(46,foot(-19,-46),foot(22,-40)),(48,foot(0,-46,11),foot(2,-66)),(50.5,foot(-1,-64,2),foot(5,-70)),(49,foot(-15,-54),foot(20,-36,3)),
                      (33.6,foot(-28,-30),foot(30)),(LOW,foot(-28),foot(28))], cancel=1, enter=True, settle=True),
    # The same turn the other way round. It keeps its horns, and goes under the blow bent over backwards, as nobody would who has a front.
    'Roll@borrowed': clip(BACK,[(0,CROUCHED,1),(20,CROUCHED,21),(30,IDLE['source'],1)],[
        at(0,(64,-360),(114,-360),yaw=360,lean=0),
        at(3,(66,-336),(114,-336),arm=(-60,36),off=(-102,88),yaw=336,loll=-10,lean=14,chin=8),
        at(7,(76,-274),(108,-274),arm=(-66,54),off=(-100,90),yaw=274,loll=-4,lean=28,chin=18),
        at(11,(80,-188),(106,-188),arm=(-68,60),off=(-98,92),yaw=188,loll=6,lean=34,chin=22,ground='body'),
        at(15,(76,-102),(108,-102),arm=(-66,54),off=(-100,90),yaw=102,loll=10,lean=28,chin=16),
        at(19,(70,-38),(112,-38),arm=(-60,40),off=(-102,88),yaw=38,loll=2,lean=16,chin=8),
        at(24,(64,-6),(114,-6),off=(-100,86),yaw=6,loll=-14,lean=4,chin=0),
        at(30,yaw=0,lean=0)], centre='still', cancel=6, enter=True, settle=True),
    # The other way about: the arms are the first to go, they pull it back by the shoulders, and the crescents swing in front of it again when it has long arrived.
    'BackStep@borrowed': clip(BACK,BACKWARD,[
        at(3,lean=0),
        at(8,(-20,0),(150,0),arm=(-90,-50),off=(-122,120),lean=6,chin=10),
        at(12,(-120,0),(188,0),arm=(-136,-130),off=(-148,168),loll=-2,lean=18,chin=24),
        at(16,(-166,0),(202,0),arm=(-156,-160),off=(-160,188),loll=6,lean=24,chin=28),
        at(20,(-164,0),(204,0),arm=(-154,-160),off=(-158,186),loll=8,lean=20,chin=22),
        at(24,(-130,0),(194,0),arm=(-138,-130),off=(-142,170),loll=0,lean=8,chin=8),
        at(29,(-46,0),(160,0),arm=(-100,-60),off=(-118,130),loll=-14,lean=-6,chin=-8),
        at(35,(34,0),(126,0),arm=(-66,4),off=(-104,98),loll=-10,lean=-2,chin=-2),
        at(42,lean=0)], feet=[(37.2,foot(-28),foot(28)),(36.2,foot(-14,-6),foot(27,-14)),(39.2,foot(3,-12),foot(21,-24,3)),(40.7,foot(1,-38),foot(8,-40,8)),(40.2,foot(-19,-24,8),foot(-3,-44)),
              (36.7,foot(-29,-16,3),foot(6,-10)),(33.2,foot(-30,-14),foot(21)),(37.2,foot(-28),foot(25)),(39.2,foot(-28),foot(28))],
        cancel=7, enter=True, settle=True),
    # The cross lies on its side: open shears ahead of the bell sleeve, one point up and one down, and the blow is meant to come in between.
    'Block@borrowed': clip(BACK,[(0,BLOCK,1),(16,BLOCK,9)],[
        at(0,open=(-68,-59)),
        at(3,(30,2),(84,-2),arm=(-58,38),off=(-84,50),open=(-68,-59),spine=0),
        at(6,(-22,3),(62,-3),arm=(-60,36),off=(-42,10),open=(-68,-59),spine=3),
        at(16,(-32,3),(54,-3),arm=(-62,34),off=(-36,4),open=(-68,-59),spine=2)], stand=dict(front=24, back=25, reach=.92, flat=True), head_yaw=7, cancel=0, enter=True),
    'Parry@borrowed': clip(BACK,[(0,BLOCK,1),(15,BLOCK,8)],[
        at(0,(-32,3),(54,-3),arm=(-62,34),off=(-36,4),open=(-68,-59),lean=0),
        at(2,(-52,2),(78,-2),arm=(-76,44),off=(-50,24),open=(-62,-54),lean=6),
        at(4,(4,0),(6,0),arm=(-22,8),off=(-34,0),open=(-48,-34),loll=-12,lean=-10),
        at(7,(34,0),(-24,0),arm=(-8,20),off=(-30,-18),open=(-48,-34),loll=-18,lean=-12),
        at(11,(-10,2),(20,-2),arm=(-40,28),off=(-50,-12),open=(-60,-50),loll=-10,lean=-5),
        at(15,(-32,3),(54,-3),arm=(-62,34),off=(-36,4),open=(-68,-59),lean=0)], stand=dict(front=24, back=25, reach=.92, flat=True), head_yaw=7, cancel=3),
    # Struck, the head goes round. It is the last of it to stop.
    'HitRecoil@borrowed': clip(BACK,REEL,[
        at(4,lean=2,chin=6),
        at(7,(34,0),(122,0),arm=(-36,30),off=(-84,96),loll=2,face=190,lean=14,chin=22),
        at(9,(48,0),(144,0),arm=(-4,60),off=(-60,130),loll=10,face=262,lean=26,chin=20),
        at(12,(38,0),(140,0),arm=(-12,48),off=(-68,124),loll=4,face=372,lean=25,chin=-4),
        at(15,(20,0),(122,0),arm=(-44,14),off=(-90,96),loll=-8,face=462,lean=8,chin=-18),
        at(18,(50,0),(106,0),arm=(-66,16),off=(-108,78),loll=-18,face=520,lean=-8,chin=2),
        at(20,(62,0),(110,0),loll=-14,face=544,lean=-3,chin=8),
        at(22,face=540,lean=0)], stand=dict(front=27, back=29, reach=.94, flat=True), cancel=5, settle=True),
    **{key+'@borrowed':c for key,c in fallen(BACK,TURNS).items()},
    'Impaled@borrowed': impaled(blade=(BACK['near'][0],-44), weapon_yaw=0, off_blade=(BACK['far'][0],226), off_yaw=0, roll=BACK['roll'], off_roll=BACK['off_roll'],
                                stance_yaw=[-38,-8,8,26,26], chest_yaw=[-34,-6,6,26,24], chin=[-4,0,0,0,0], loll=[-4,0,4,8,8], face=[232,202,182,180,180], crack=[.4,1,1,1,1], dies=57),
    'Kneel@borrowed': beaten(BACK,90),
}
