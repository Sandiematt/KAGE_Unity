"""What Sayo does between her attacks, in both of her stances: she walks, runs, crouches, jumps, dodges, guards, parries, is hit, falls, gets up, and kneels.

Quiet Hand (the plain names). The kodachi stays in its scabbard. Her left hand has the scabbard's mouth, her right one waits open over the grip, and the rest of
her hardly stirs: she walks on gliding soles with a level trunk, slips past a blow without letting go of the sword, and guards with a hand's breadth of bare
steel over the mouth of the scabbard. Only a blow that lands shakes both hands off it.
Second Hand (<clip>@second). The kodachi is out and high behind her head, and the scabbard hangs reversed from her left hand ahead of her: one above, one below.
The scabbard guards and parries, and the blade stays up for the answer.

Her Idle in Quiet Hand is in sayo.py and is read from there. Walk, Idle and Block carry both weapons alike, and everything else comes out of the stance and goes
back into it, so nothing jumps where the game cuts. Clip fields: moves.py and the first lines of sayo_parts.py. Millimetres: ahead of her hips, up from the deck.
"""
from math import acos, atan2, cos, degrees, hypot, pi, radians, sin

from characters import breath
from characters.sayo import CLIPS as HERS     # only her Idle is in it as yet: sayo.py asks for this file after it
from falls import falls, impaled

GREAT = 'Great Sword Pack/great sword '
SHIELD = 'Pro Sword and Shield Pack/sword and shield '
MAGIC = 'Pro Magic Pack/'

IDLE = HERS['Idle']
BODY = IDLE['source']
READY = IDLE['point']
LEAN = IDLE['bend']['Spine']         # how upright she stands in it

# ---- her legs ------------------------------------------------------------------------------------------------------
THIGH, SHIN, ANKLE = 20.184*1.28, 18.694, 5.76      # as they are drawn (legs in sayo_parts.py), and how high the ankle is over the sole
FLAT = -42.5                                        # where the foot bone points when the sole is on the deck
HEEL, TOE = (-4.8,-ANKLE), (7.8,-ANKLE)             # from the ankle, what the foot turns on


def leg(x, z):
    """The angles of thigh and shin that put an ankle x mm ahead of its hip socket and z mm above it, the knee forward."""
    d = min(hypot(x,z),(THIGH+SHIN)*.994)
    aim, knee = atan2(z,x), acos((THIGH**2+d*d-SHIN**2)/(2*THIGH*d))
    shin = degrees(atan2(d*sin(aim)-THIGH*sin(aim+knee),d*cos(aim)-THIGH*cos(aim+knee)))
    return degrees(aim+knee), shin-360 if shin>0 else shin         # never across 180, or an in-between swings it round the other way


def ankle(x, lean=0, up=0):
    """An ankle over a foot whose flat ankle would stand at x. lean below 0 has it on its ball, above 0 on its heel, up is how far it is off the deck."""
    px, pz = HEEL if lean>0 else TOE
    c, s = cos(radians(lean)), sin(radians(lean))
    return x+px-(px*c-pz*s), up+ANKLE+pz-(px*s+pz*c)


def legs(rows, near=(-3.95,-3.3), far=(8.05,-2.5), weight=1):
    """The point fields of her legs. A row is (how high her hips are, near foot, far foot), a foot (ahead of her hips, lean of the sole, off the deck). near and
    far are where the hip sockets of the take are, from her hips: those of BODY unless said."""
    out = {}
    for side,socket,k in (('Right',near,1),('Left',far,2)):
        angles = []
        for i,row in enumerate(rows):
            x, lean, up = (*row[k],0,0)[:3]
            ax, az = ankle(x,lean,up)
            sx, sz = socket[i] if isinstance(socket,list) else socket
            angles.append((*leg(ax-sx,az-row[0]-sz),FLAT+lean))
        for bone,j in (('UpLeg',0),('Leg',1),('Foot',2)):
            out[side+bone] = [round(a[j],2) for a in angles],weight
    return out


def arms(right=None, left=None, weight=.94):
    """The point fields of her arms: (upper arm, forearm) in degrees for each exposure. None keeps the one before it (or the first one given) with no weight."""
    out = {}
    for side,keys in (('Right',right),('Left',left)):
        if not keys:
            continue
        keys = keys if isinstance(keys,list) else [keys]
        full = [k or next(q for q in keys[i::-1]+keys[i:] if q) for i,k in enumerate(keys)]
        for j,bone in enumerate(('Arm','ForeArm')):
            out[side+bone] = [k[j] for k in full],[weight if k else 0 for k in keys]
    return out


# ---- walking ---------------------------------------------------------------------------------------------------------
STEPS = 16


def gait(stride, high, on, sockets, middle=(-1.5,1.5), rise=1.2, heel=4, push=32, bob=.2, near=.75, roll=.62):
    """The point fields of her legs over one cycle of a walk, in STEPS even exposures: the game moves her by an even share of the stride in each, so a sole that
    is down stands still. on is the share of the cycle a foot is down, middle where it is half way through that, ahead of her hips, near when the near one lands."""
    rows = []
    for k in range(STEPS):
        t, feet = k/STEPS, []
        for lands,mid in ((near,middle[0]),(near-.5,middle[1])):
            s = (t-lands)%1
            first, last = mid+stride*on/2, mid-stride*on/2
            down = lambda q: heel*(1-q/.12) if q<.12 else 0 if q<roll else -push*((q-roll)/(1-roll))**1.6
            if s<=on:
                feet.append((first-stride*s,down(s/on),0))
            else:
                q = (s-on)/(1-on)
                e = q*q*(3-2*q)
                feet.append((last+(first-last)*e,-push*max(0,1-q*1.7)+heel*max(0,q*2-1),rise*sin(pi*q)))
        rows.append((high-bob*cos(4*pi*(t-near)),*feet))
    return legs(rows,*sockets)


def cycle(take, frames):
    """A loop of a take that is frames long, replayed over 48 even ones: 16 exposures on whole source frames. The key in the middle keeps the two others within
    FAR of render.py, past which a splice blends its ends instead of playing between them, and she would walk on the spot."""
    return dict(source=[(0,take,1),(24,take,1+frames/2),(48,take,1+frames)], frames=list(range(0,48,3)), period=48, loop=True, fps=12, cancel=0)


def swing(middle, wide, lag=0., beats=1):
    """One value an exposure: a turn that goes with the steps, about an average. With beats=2 it comes with each step and not with every other one."""
    return [round(middle+wide*cos(2*pi*beats*(k/STEPS-lag)),2) for k in range(STEPS)]


# ---- the second stance -------------------------------------------------------------------------------------------------
HIGH, TURN = 32, 4                  # the kodachi over her head
LOW, OUT = -64, 0                   # the scabbard ahead of her
UP, FORE = (126,90), (-44,-4)       # her right arm and her left one
ARMED = dict(hands='right', weapon_yaw=TURN, off_yaw=OUT, near=6)      # near: the grip passes before her hair


def armed(n, **more):
    """A clip in the carry of Second Hand from its first exposure to its last, unless it says otherwise."""
    return dict(ARMED, blade=[HIGH]*n, off_blade=[LOW]*n, **more)


STILL = [(0,BODY,1),(90,BODY,28)]     # her body as it breathes in her Idle, on a clock of its own: what moves is written below


def standing(stand):
    """The row of legs() for the feet and hips of a stand field."""
    return round(((THIGH+SHIN)**2*stand['reach']**2-max(stand['front'],stand['back'])**2)**.5+ANKLE+2.65,1),(-stand['back'],),(stand['front'],)


WIDER = dict(front=17.5, back=21, reach=.975, flat=True)        # her feet in Second Hand
GUARD = dict(IDLE['stand'], front=IDLE['stand']['front']+1, back=IDLE['stand']['back']+1.5, reach=.962)       # a little lower on the same feet
STOOD, POISED = standing(IDLE['stand']), standing(WIDER)        # both stances as rows
READY_ARMS, MOUTH_ARMS = (-44,3), (-139,-33)        # the angles that put her free hands where the costume has them in her Idle: over the grip, and at the mouth
ALOFT = {'RightArm':(UP[0],.94),'RightForeArm':(UP[1],.94),'LeftArm':(FORE[0],.94),'LeftForeArm':(FORE[1],.94)}


def run(take, frames, rows, sockets):
    """A loop of 12 even strides of a take, the frames where her hips are an even way on, with the feet of the take under her longer legs."""
    near, far = ([k[i] for k in sockets] for i in (0,1))
    return dict(source=[(2*k,take,f) for k,f in enumerate(frames)], frames=list(range(0,24,2)), period=24, loop=True, cancel=0), legs(rows,near,far)


RUN, RUN_LEGS = run(SHIELD+'run', [1,2.54,4.24,6.9,9.01,10.57,11.97,13.45,15.27,17.38,19.1,20.58,22],
    [(42.7,(-11.4,-8),(-11.1,-82,13.4)),(43.9,(-23.7,-28),(-5.8,-76,12.2)),(43.6,(-35.5,-57,1.4),(6.7,-46,5.7)),(43.4,(-39.2,-115,20.1),(24,11)),
     (42.9,(-27,-130,29.5),(11.9,)),(43.5,(-17.3,-99,21.9),(-.1,)),(44.6,(-5.5,-57,13.3),(-12.2,-9)),(44.6,(6.1,-26,7.5),(-24.7,-41)),
     (43.6,(18.3,-2,2),(-36.5,-72,5)),(43.2,(24.2,8),(-36.4,-123,26.8)),(42.8,(12.6,1),(-27,-147,34.8)),(42.3,(.5,1),(-20.5,-122,25.6))],
    [((.9,-3.6),(3.9,-3.4)),((.8,-3.6),(4,-3.4)),((.8,-3.7),(3.8,-3.4)),((1.5,-3.9),(3.6,-2.9)),((2.3,-3.9),(3.1,-2.7)),((3.1,-3.9),(1.9,-2.9)),
     ((3.4,-3.8),(1,-3.4)),((3.2,-3.7),(.8,-3.7)),((2.9,-3.6),(1.3,-3.8)),((3.2,-3.6),(1.8,-3.3)),((3.1,-3.6),(2.2,-3.1)),((2.1,-3.5),(3.1,-3.3))])
SPRINT, SPRINT_LEGS = run(MAGIC+'Standing Sprint Forward', [1,2.37,3.73,5.4,7.04,8.35,9.55,10.72,11.99,13.53,15.24,16.74,18],
    [(42.4,(-8,-15),(-5.2,-60,11.8)),(43.1,(-21.5,-32),(10.5,-19,7.2)),(42.9,(-34.4,-65,.5),(22.8,12,3.1)),(41.6,(-38.3,-102,11),(29,18)),
     (42.2,(-28.6,-121,25.6),(16.2,)),(42.1,(-19.4,-109,24.4),(3.1,-3)),(41.6,(-10.7,-76,17.8),(-10,-11)),(41.5,(1.7,-35,11.8),(-23.2,-32)),
     (41.2,(15.1,0,7.2),(-35.6,-65,1)),(41.4,(28,20,.6),(-39.4,-99,9.6)),(42,(18.9,6),(-29.4,-110,21.8)),(42.6,(5.4,),(-17.4,-94,20.7))],
    [((-1.9,-1.9),(5.1,-5.2)),((-2.4,-2.6),(5.2,-4.9)),((-1.9,-3),(4.9,-4.6)),((-.1,-3),(4.1,-4.3)),((.3,-3.3),(3.8,-4)),((-.5,-3.5),(4.1,-4)),
     ((-.7,-3.1),(4.3,-4.4)),((-.2,-2.3),(4.3,-4.7)),((-.3,-2.1),(4.4,-4.9)),((-1,-2.1),(4.6,-5.1)),((-1.2,-1.8),(4.9,-5.1)),((-1.2,-1.7),(4.8,-5.2))])

# Where her feet are in what both stances do alike: rows for legs(), out of a stance (its own row) and back into it. A foot that bears her stays where it is on the
# deck, so it only wanders in the picture as far as her hips do: the other one takes the step.
def leap(stance):
    h, (b,), (f,) = stance
    return [(h-10.5,(b-4,-10),(f+5,)),(48.5,(-17,-48),(8,-30)),(46,(-21,-62,7),(9,-22,2)),(41,(-15,-52,5),(13,-12,3)),(45.5,(-14,-26),(14,-10,1)),(h-13.5,(b-7,-14),(f+6,)),(h-4.5,(b-3,-3),(f+3,))]


def slip(stance):
    h, (b,), (f,) = stance
    return [stance,(h-8.5,(b-14,-28),(f+8,)),(h-15.5,(b-26,-50),(f+13,)),(h-17.2,(b-30,-56),(f+15.5,)),(h-17,(b-30,-55),(f+15.5,)),(h-12.5,(b-21,-42,.8),(f+10,)),
            (h-5.5,(b-8.5,-20,2),(f+4.5,)),stance]


def give(stance):
    h, (b,), (f,) = stance
    return [stance,(h-6.2,(b-8,-6),(f+4,9)),(h-9.4,(b-14,-15),(f+5.5,15)),(h-10.5,(b-15,-16),(f+4.5,9)),(h-10.8,(b-12.5,-8),(f+4,)),(h-9.4,(b-11,-6),(f+3.5,)),
            (h-5.6,(b-7,-14,1.4),(f+2.2,)),(h-2,(b-1.5,-2),(f+.7,)),stance]


def sink(stance):
    h, (b,), (f,) = stance
    return [stance,(h-2.5,(b-5,-10,1),(f+.5,)),(h-6.5,(b-11,-28,1),(f+1,)),(37.2,(-29.5,-48),(f+1.5,)),(33.8,(-31.2,-64),(f+2,)),(32.4,(-31.7,-70),(f+2.2,)),(32.2,(-31.7,-70),(f+2.2,))]


def reel(stance):
    """Struck: her weight goes back over the rear foot, and the toes of the front one come up."""
    h, (b,), (f,) = stance
    return [(h-drop,(b+back,),(f+back,toes)) for back,drop,toes in ((0,0,0),(1.5,1.6,4),(5.5,4.2,13),(7.5,5.6,17),(6,5,9),(2,2.2,0),(0,0,0))]


def held_on(clips, right, left, right_way=None, left_way=None):
    """falls() with her arms where her stance has them as the blow lands. right and left are the angles (upper arm, forearm) of the stance; from there they go
    over into the fall in its first exposures. right_way and left_way say it for whole clips instead: {clip: [(upper arm, forearm), ...]}, for an arm that has
    a weapon to bring down with it."""
    share = [1,.7,.4,.18]
    for key, clip in clips.items():
        point = clip['point'] = dict(clip['point'])
        n = len(clip['frames'])
        for side, carry, way in (('Right',right,right_way),('Left',left,left_way)):
            for j,bone in enumerate((side+'Arm',side+'ForeArm')):
                if way:
                    angles = [k[j] for k in way[key]]
                    assert len(angles)==n, (key,bone)
                    point[bone] = angles,[.94]+[1]*(n-1)
                    continue
                if key=='GetUp':
                    continue
                angles, weights = (list(v) for v in point.get(bone,([carry[j]]*n,[0]*n)))
                for i,w in enumerate(share):
                    angles[i] = round(carry[j]+(angles[i]-carry[j])*(1-w),1) if weights[i] else carry[j]
                    weights[i] = max(.94*w,weights[i])
                point[bone] = angles,weights
    return clips


# How her arms lie beside her from the moment her shoulders touch the deck (falls.py, LANDS): the sword arm, and the one with the scabbard.
SWORD_DOWN = [(20,12),(20,12),(6,3),(-5,-7),(-7,-7),(-5,-5),(-6,-6)]
SHEATH_DOWN = [(34,28),(36,30),(20,16),(4,0),(-3,-6),(-1,-4),(-2,-5)]
WIDE = dict(canvas=1.8)       # her hair is flung out behind her as she comes down
HOME = arms([(-6,-6),(-2,2),(4,14),(4,20),(-10,16),(-30,8),(-46,4),(-52,4),(-50,4),(-122,-30)],[None,None,None]+[(-139,-33)]*6+[(-112,-40)],1)
HOME.update({bone:(HOME[bone][0],[0,0,0,.25,.55,.85,1,1,1,.9]) for bone in ('LeftArm','LeftForeArm')})      # as she gets up both hands go back to the sword
FALLS = held_on(falls(nod=9, loser=WIDE, getup=dict(point=HOME, hands=['auto']*7+['ready']*3, right='loose')), READY_ARMS, MOUTH_ARMS)
# In Second Hand the strength goes out of both arms as the blow lands. The sword drops behind her, never across her face, and trails at her side while she goes
# over; the scabbard sinks ahead of her. So the sword goes nearly once round: the angles run on past 180, and end a whole turn on. Thrown into the air both arms
# stay behind the blow and trail over her: there the deck is drawn close under her, and a sword below her would lie on it.
ROUND = [(a+360,b+360) for a,b in SWORD_DOWN]
FALLS_ARMED = held_on(
    falls(nod=9, weapon_yaw=(TURN,14), off_yaw=(OUT,-12), near=(6,0), hands='right',
          death=dict(blade=[HIGH,98,200,282,290,296,301,307,314,324,336,348,358]+[362]*7, off_blade=[LOW,-56,-60,-68,-73,-74,-71,-63,-52,-40,-28,-17,-8]+[-3]*7),
          launched=dict(blade=[HIGH,10,4,2,2,4,6,8,6,2], off_blade=[LOW,-52,-36,-26,-20,-14,-10,-8,-5,-3]),
          loser=dict(WIDE, blade=[HIGH,88,166,228,266,286,296,302,310,322,338,352]+[362]*7, off_blade=[LOW,-56,-58,-66,-72,-72,-66,-55,-42,-28,-16,-8]+[-3]*7),
          getup=dict(blade=[2,2,4,6,10,14,18,26,31,HIGH], off_blade=[-3,-4,-8,-16,-28,-42,-52,-58,-62,LOW])), UP, FORE,
    dict(Death=[UP,(168,146),(218,214),(254,250),(268,262),(272,266),(277,272),(284,281),(294,293),(306,307),(322,324),(342,342),(364,360)]+ROUND,
         Launched=[UP,(46,32),(40,27),(33,24),(28,20),(24,20),(22,20),(22,20),(22,16),(20,12)],
         KnockOutLoser=[UP,(164,142),(212,208),(250,246),(266,260),(270,265),(273,269),(279,276),(288,286),(301,300),(320,319),(344,342)]+ROUND,
         GetUp=[(-6,-6),(-4,-4),(0,0),(4,4),(6,8),(8,14),(24,24),(113,84),(122,88),UP]),
    dict(Death=[FORE,(-28,8),(-36,-6),(-50,-30),(-60,-46),(-63,-52),(-60,-48),(-50,-37),(-36,-23),(-18,-9),(0,4),(16,15),(28,23)]+SHEATH_DOWN,
         Launched=[FORE,(-20,12),(4,28),(20,34),(30,38),(36,40),(38,40),(38,38),(36,32),(34,28)],
         KnockOutLoser=[FORE,(-28,6),(-34,-6),(-48,-30),(-58,-46),(-60,-50),(-54,-44),(-42,-31),(-24,-15),(-4,1),(14,14),(27,23)]+SHEATH_DOWN,
         GetUp=[(-2,-5),(0,-2),(4,2),(4,4),(0,2),(-10,0),(-24,-2),(-36,-4),(-42,-4),FORE]))

# The stagger: the take, where its hip sockets are, and where the crown of her head points: it stays behind when her chest goes, and goes when that stops.
STRUCK = dict(source=SHIELD+'impact (3)', frames=[1,4,7,10,13,17,22], cancel=4, settle=True, enter=True, head='free', head_yaw=2)
WHIP = [90,86,103,124,113,95,90],[0,.9,1,1,1,.8,0]
REELING = [(-4.55,-2.9),(-4.2,-2.9),(-3.75,-2.8),(-3.9,-3.2),(-4.2,-3.3),(-4.5,-3.4),(-4.55,-2.9)],[(8,-3.1),(8.4,-1.6),(8.7,-.2),(8.7,-.1),(8.6,-1),(8.5,-2.1),(8,-3.1)]


CLIPS = {
    # ---- Quiet Hand
    # Gliding, soles close over the deck and the trunk as still as in her Idle.
    'Walk': dict(cycle(GREAT+'walk',41), hands='ready', right='loose', swing=False, stance_yaw=swing(3,4,.75), chest_yaw=swing(18,2,.3), wind=.1, bend=dict(Spine=swing(LEAN,.9,.1,2)),
                 point={**gait(75.2,47,.58,((-1,-2.5),(6.7,-2.7)),bob=.35),**READY}),
    # Bent over the sword, which she holds down with both hands. Only her legs run.
    'Run': dict(RUN, hands='draw', bend=dict(Spine=-6), point={**RUN_LEGS,**READY}),
    # Down over the drawn-in weight, her hand closed on the grip.
    'Crouch': dict(IDLE, frames=breath(1,28,16), hands='draw', stand=dict(front=27, back=25, reach=.83, flat=True), bend=dict(Spine=10)),
    'Jump': dict(source=STILL, frames=[0,5,10,15,20,26,33], cancel=1, enter=True, settle=True, hands=['draw']*6+['ready'], right='loose', bend=dict(Spine=[8,-6,0,10,6,18,2]), point={**legs(leap(STOOD)),**READY}),
    # Low under the blow and past it on one long step, the sword still at her hip.
    'Roll': dict(source=STILL, frames=[0,3,6,9,12,15,18,22], cancel=6, enter=True, settle=True, hands=['ready']+['draw']*6+['ready'], right='loose',
                 bend=dict(Spine=[LEAN,10,30,35,34,17,0,LEAN]), point={**legs(slip(STOOD)),**READY}),
    # Out of reach and no further: her soles slide, she leans away from the point and sinks back into the stance.
    'BackStep': dict(moves=['backflip'], source=STILL, frames=[0,3,6,9,12,15,18,21,25], cancel=7, enter=True, settle=True, hands=['ready']+['draw']*7+['ready'], right='loose',
                     bend=dict(Spine=[LEAN,-23,-35,-32,-10,6,2,-6,LEAN]), point={**legs(give(STOOD)),**READY}),
    # The scabbard comes up out of the sash before her and the kodachi a hand's breadth out of it: the blow lands on the bare steel over the guard.
    'Block': dict(source=STILL, frames=[0,3,6,9,20], cancel=0, enter=True, hands='draw', off_carry=['back']+['hand']*4, off_blade=[-162,-162,-122,-104,-104], off_yaw=[49,49,18,0,0], off_near=[0,1,9,13,13], bared=[0,1,7,11,11],
                  stand=GUARD, bend=dict(Spine=[LEAN,LEAN+2,-6,-5,-5]),
                  point=arms([(-122,-30),(-55,4),(-10,24),(15,37),(15,37)],[(-112,-40),(-157,-50),(-147,-26),(-139,-11),(-139,-11)],1)),
    # She meets the blow with the guard, throws it off ahead of her, and the blade clicks home and out again.
    'Parry': dict(source=STILL, frames=[0,2,4,7,11,20], cancel=3, stance_yaw=68, chest_yaw=[59,40,34,50,58,59], hands='draw', off_carry='hand', off_blade=[-104,-120,-127,-112,-106,-104],
                  off_near=[13,17,19,16,14,13], bared=[11,15,16.5,1,6,11], stand=GUARD, bend=dict(Spine=[-5,5,9,-1,-5,-5]),
                  point=arms([(15,37),(21,26),(18,23),(-40,34),(-14,40),(15,37)],[(-139,-11),(-150,-26),(-155,-30),(-135,-12),(-135,-9),(-139,-11)],1)),
    # The blow throws her chest back and her sword hand off the grip, and her head goes last. The left one keeps the scabbard.
    'HitRecoil': dict(STRUCK, hands=['ready']+['keep']*4+['ready']*2, right='loose', left='fist', bend=dict(Spine=[LEAN,-3,5,8,5,0,LEAN],Neck=[0,8,24,18,8,3,0]),
                      point={**legs(reel(STOOD),*REELING),**arms([(-122,-30),(-16,-8),(2,44),(4,56),(-28,22),(-24,-14),(-122,-30)],[(-112,-40),(-112,-24),(-108,-20),(-108,-20),(-118,-28),(-136,-34),(-112,-40)]),'Head':WHIP}),
    # Straight over backwards and flat on her back, the sheathed sword still in her sash.
    **FALLS,
    'Impaled': impaled(),
    # Beaten: on one knee, the sword at her hip and nothing in her hand. She bows her head over it.
    'Kneel': dict(source=STILL, frames=[0,3,6,9,12,15,20], head='free', settle=False, enter=True, ground=['foot']*4+['body']*3, stance_yaw=[50,47,44,41,38,36,36],
                  hands=['ready']+['keep']*6, right='loose', bend=dict(Spine=[LEAN,-4,2,9,14,17,18],Neck=[0,4,10,16,21,24,25]),
                  point={**legs(sink(STOOD)),**arms([(-122,-30),(-51,7),(-60,-8),(-69,-38),(-71,-52),(-69,-54),(-69,-54)],[(-112,-40),(-142,-34),(-138,-38),(-124,-48),(-113,-56),(-109,-60),(-109,-60)])}),
    # ---- Second Hand
    'Idle@second': armed(32, source=BODY, frames=breath(1,28), loop=True, pendulum=True, calm=.2, fps=12, cancel=0, stand=WIDER,
                         bend=dict(Spine=1), point=ALOFT),
    # Longer steps that come down on the heel, and lower.
    'Walk@second': armed(16, **cycle(SHIELD+'walk',33), swing=False, stance_yaw=swing(3,7,.75), chest_yaw=swing(18,5,.3), wind=.14, bend=dict(Spine=swing(2,1.5,.1,2)),
                         point={**gait(82.1,45.6,.6,((3.0,-2.6),(4.0,-2.3)),middle=(-1,0),rise=2.4,heel=14,push=36,bob=.55),**ALOFT}),
    # The blade streams behind her and the scabbard cuts the wind ahead.
    'Run@second': dict(ARMED, **SPRINT, blade=[196]*12, off_blade=[-24]*12, bend=dict(Spine=4), point={**SPRINT_LEGS,**arms((-160,-172),(-30,8))}),
    'Crouch@second': armed(16, source=BODY, frames=breath(1,28,16), loop=True, pendulum=True, calm=.2, fps=12, cancel=0, stand=dict(front=29, back=27, reach=.83, flat=True),
                           bend=dict(Spine=14), point=arms((136,94),(-34,2))),
    'Jump@second': dict(armed(7), source=STILL, frames=[0,5,10,15,20,26,33], cancel=1, enter=True, settle=True, blade=[HIGH,52,60,48,34,20,HIGH], off_blade=[LOW,-76,-80,-70,-60,-56,LOW],
                        bend=dict(Spine=[12,-6,0,12,8,22,6]), point={**legs(leap(POISED)),**arms([(138,92),(122,96),(124,98),(130,94),(134,88),(140,84),UP],[(-40,0),(-62,-40),(-58,-30),(-46,-10),(-30,10),(-26,14),FORE])}),
    # The blade laid back out of the way, and the scabbard feeling ahead.
    'Roll@second': dict(armed(8), source=STILL, frames=[0,3,6,9,12,15,18,22], cancel=6, enter=True, settle=True, blade=[HIGH,104,168,186,184,140,66,HIGH], off_blade=[LOW,-40,-18,-12,-14,-34,-58,LOW],
                        bend=dict(Spine=[1,14,30,35,34,18,6,1]), point={**legs(slip(POISED)),**arms([UP,(146,112),(170,160),(181,178),(180,176),(160,132),(138,98),UP],[FORE,(-34,6),(-26,8),(-24,8),(-25,8),(-34,4),(-42,-2),FORE])}),
    'BackStep@second': dict(armed(9), source=STILL, frames=[0,3,6,9,12,15,18,21,25], cancel=7, enter=True, settle=True, blade=[HIGH,34,41,42,36,28,26,29,HIGH], off_blade=[LOW,-73,-86,-88,-78,-68,-64,-64,LOW],
                            bend=dict(Spine=[1,-15,-28,-25,-2,11,8,3,1]), point={**legs(give(POISED)),**arms([UP,(126,94),(127,98),(127,98),(128,93),(134,86),(132,87),(128,89),UP],[FORE,(-22,14),(-4,26),(-3,26),(-20,14),(-36,4),(-42,-2),(-44,-4),FORE])}),
    # The scabbard goes up and hangs before her from brow to belt. The blade stays where it is, for the answer.
    'Block@second': dict(armed(4), source=STILL, frames=[0,3,7,20], cancel=0, enter=True, blade=[HIGH,31,30,30], off_blade=[LOW,-78,-92,-92], stand=dict(front=18, back=21.5, reach=.97, flat=True),
                         bend=dict(Spine=[1,0,-2,-2]), point=arms([UP,(130,90),(134,92),(134,92)],[FORE,(-18,34),(4,62),(4,62)])),
    # Out of the guard and back into it: the scabbard strikes the blow aside and up.
    'Parry@second': dict(armed(6), source=STILL, frames=[0,2,4,7,11,20], cancel=3, stance_yaw=68, chest_yaw=[59,42,36,48,57,59], blade=[30,40,48,38,31,30], off_blade=[-92,-34,8,-20,-78,-92],
                         stand=dict(front=18, back=21.5, reach=.97, flat=True), bend=dict(Spine=[-2,6,9,4,-1,-2]),
                         point=arms([(134,92),(142,106),(148,114),(142,104),(135,94),(134,92)],[(4,62),(0,20),(6,14),(-4,22),(0,54),(4,62)])),
    # The sword is knocked back over her shoulder, but never past upright: that would say that a cut is coming.
    'HitRecoil@second': dict(armed(7), **STRUCK, blade=[HIGH,48,64,68,56,40,HIGH], off_blade=[LOW,-46,-24,-20,-42,-60,LOW], bend=dict(Spine=[1,2,8,10,9,5,1],Neck=[0,8,24,18,8,3,0]),
                             point={**legs(reel(POISED),*REELING),**arms([UP,(144,100),(166,112),(170,114),(152,102),(134,93),UP],[FORE,(-20,16),(4,36),(8,40),(-18,16),(-40,-2),FORE]),'Head':WHIP}),
    **{key+'@second':clip for key,clip in FALLS_ARMED.items()},
    'Impaled@second': impaled(blade=[-26,-48,-54,-52,-52], off_blade=[-70,-86,-102,-110,-110], hands='right'),
    # The kodachi comes down beside her and is planted: it holds her up. The scabbard lies over her knee.
    'Kneel@second': dict(armed(7), source=STILL, frames=[0,3,6,9,12,15,20], head='free', settle=False, enter=True, ground=['foot']*4+['body']*3, stance_yaw=[50,47,44,41,38,36,36],
                         blade=[HIGH,38,-22,-58,-82,-94,-95], off_blade=[LOW,-60,-48,-34,-22,-16,-15], bend=dict(Spine=[1,3,6,10,14,17,18],Neck=[0,4,10,16,21,24,25]),
                         point={**legs(sink(POISED)),**arms([UP,(166,90),(214,34),(244,2),(264,-14),(271,-23),(271,-24)],[FORE,(-52,-10),(-66,-18),(-84,-24),(-98,-30),(-104,-32),(-104,-32)],1)}),
}
