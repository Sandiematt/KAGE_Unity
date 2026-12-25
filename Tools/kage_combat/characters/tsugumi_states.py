"""What Tsugumi does between her attacks: she stalks, runs, leaps, dodges, guards, parries, is hit, falls, gets up, and kneels beaten, in both her stances.

Delivery is her Idle in tsugumi.py: one knife out at the height of her chin, the other low behind her hip, her weight on the back foot. Everything here
carries the knives as it does, comes out of it and goes back into it, so nothing jumps where the game cuts from one clip to another. Return to Sender is
Idle@sender below: low and forward over the front foot, both knives turned round and laid back along her forearms, the mantle half open.

She moves like a crane that has learned to kill: she lifts each foot high and sets it down toe first, runs with her neck stretched out and her wings
behind her, leaps with them open, and is out of reach with one beat of them.
"""
from math import acos, atan2, cos, degrees, hypot, pi, radians, sin

from characters import breath
from contract import variant
from characters.tsugumi import CLIPS as HERS     # only her Idle is in it as yet: tsugumi.py asks for this file after it
from falls import BACKWARD, falls, impaled

SHIELD = 'Pro Sword and Shield Pack/sword and shield '
MAGIC = 'Pro Magic Pack/'
AXE = 'Pro Melee Axe Pack/'
ROLLS = 'Stand To Roll'
SQUAT = AXE+'crouch to standing idle'

IDLE = HERS['Idle']
BLADE, TURN, OFF, OFF_TURN = IDLE['blade'][0], IDLE['weapon_yaw'], IDLE['off_blade'][0], IDLE['off_yaw']
ROLL = IDLE.get('roll',0)       # the near knife is turned about its grip, so that its edge is below while it points behind her
# How she carries them: the upper arm and the forearm of the near (right) and the far (left) side, degrees up from ahead.
NEAR, FAR = (tuple(IDLE['point'][side+bone][0] for bone in ('Arm','ForeArm')) for side in ('Right','Left'))
S_NEAR, S_FAR = (-146,-28), (-14,40)          # the same in Return to Sender

# ---- her legs, as they are drawn, mm --------------------------------------------------------------------------------
THIGH, SHIN, ANKLE = 20.18*1.34, 18.68, 5.76    # legs of TsugumiCostume makes the thigh longer. The ankle's height over the sole
# Where the hip sockets of her right and her left leg are from her hips in a take (ahead, up, ahead, up), by source frame.
STANDING = {1:(-4.5,-2.9,8,-3.1), 5:(-4,-2.9,7.9,-3), 9:(-2.6,-3,7.3,-2.9), 13:(-1.5,-3,6.8,-2.8), 17:(-1.1,-3,6.5,-2.8), 21:(-.8,-3,6.3,-2.8)}
SWAY = {1:0, 5:-.55, 9:-1.23, 13:-1.41, 17:-1.45, 21:-1.55, 25:-1.82, 28:-2}        # how far her hips drift in STANDING
REELING = {1:(-4.5,-2.9,8,-3.1), 4:(-3.7,-2.9,8.4,-1.6), 8:(-3.9,-3,8.7,0), 11:(-3.5,-3,8.7,-.3), 14:(-4.2,-3.6,8.6,-1.1), 17:(-4.3,-3.3,8.3,-2.1), 20:(-4.4,-3.1,8.1,-2.7), 22:(-4.5,-2.9,8,-3.1)}
# The same by the times of GetUp, which is cut from three takes.
RISING = {0:(-.1,2.9,5.4,3.4), 6:(7.5,3.5,-6.4,5), 8:(7.9,-1,-2.7,7.7), 10:(2.9,-2.2,5.2,4.7), 12:(-3.9,-2.1,8,-3), 17:(-3.9,-2.7,8.1,-2.6), 25:(-3.8,-3.3,8,-2.5)}
FLAT = -42.5                                    # where the foot bone points when the sole is on the deck


def arm(side, *keys, weight=.93):
    """The point fields of one arm from (upper arm, forearm) in degrees, one an exposure. None is the carry of her Idle."""
    rest = NEAR if side=='Right' else FAR
    keys = [k or rest for k in keys]
    return {side+bone:([k[i] for k in keys],weight) for i,bone in enumerate(('Arm','ForeArm'))}


def held(near, far):
    """The point fields of both arms for a clip that keeps them where they are."""
    return dict(RightArm=(near[0],.93), RightForeArm=(near[1],.93), LeftArm=(far[0],.95), LeftForeArm=(far[1],.95))


def near(*keys, **more): return arm('Right',*keys,**more)


def far(*keys, **more): return arm('Left',*keys,**more)


def leg(x, z):
    """The angles of thigh and shin that put an ankle x mm ahead of its hip socket and z mm above it, the knee forward."""
    d = max(THIGH-SHIN+.3,min(hypot(x,z),(THIGH+SHIN)*.996))
    aim, knee = atan2(z,x), acos((THIGH**2+d*d-SHIN**2)/(2*THIGH*d))
    shin = degrees(atan2(d*sin(aim)-THIGH*sin(aim+knee),d*cos(aim)-THIGH*cos(aim+knee)))
    return degrees(aim+knee), shin-360 if shin>0 else shin         # never across 180, or an in-between swings it round the other way


def seats(table, frames):
    """Her hip sockets at these source frames."""
    keys = sorted(table)
    out = []
    for f in frames:
        f = max(keys[0],min(keys[-1],f))
        a = max(k for k in keys if k<=f)
        b = min(k for k in keys if k>=f)
        t = (f-a)/(b-a) if b>a else 0
        out.append(tuple(u+(v-u)*t for u,v in zip(table[a],table[b])))
    return out


def legs(high, near, far, seat, weight=1):
    """The point field of both legs, one an exposure: how high her hips are, and for either ankle (ahead of her hips, height, lean of the sole).
    seat: her hip sockets (seats), one an exposure or one for all."""
    seat = seat if isinstance(seat,list) else [seat]*len(high)
    out = {}
    for k,(side,feet) in enumerate((('Right',near),('Left',far))):
        angles = [leg(x-hip[2*k],z-(h+hip[2*k+1])) for h,hip,(x,z,_) in zip(high,seat,feet)]
        for bone,values in (('UpLeg',[a for a,_ in angles]),('Leg',[b for _,b in angles]),('Foot',[FLAT+lean for _,_,lean in feet])):
            out[side+bone] = [round(v,2) for v in values], weight
    return out


def gait(count, stride, lands, sockets, high, bob, on, ahead, lift, hang, toe):
    """The point field of her legs through one cycle of a walk of count exposures, by the ground she covers and not by the clock, as the game plays it: each
    sole stays where it has come down until it leaves the deck, whatever the take's own hips do.

    lands: when the right and the left foot come down, a share of the cycle. sockets: how far ahead of her hips the two hip sockets are. on: how much of it a foot is down. ahead: how far ahead of her hips it comes down.
    lift: how high the ankle is carried through. hang: how far the toes hang down meanwhile, toe: as they touch, degrees.
    """
    ball = 7.8                                  # mm from the ankle to the ball of the foot, which she turns on

    def turned(at, lean):
        """The ankle of a foot that stands on its ball, which stays where it is for a flat foot whose ankle is at."""
        a = radians(lean)
        return at+ball-(ball*cos(a)+ANKLE*sin(a)), -ball*sin(a)+ANKLE*cos(a)

    def down(s):
        lean = -toe*(1-s/.22)**1.5 if s<.22 else 0 if s<.55 else -34*((s-.55)/.45)**1.6
        return (*turned(ahead-stride*on*s,lean),lean)
    feet, hips = {}, [round(high-bob*cos(4*pi*(k/count-lands[1]-.03)),2) for k in range(count)]
    for side,begin in zip(('Right','Left'),lands):
        feet[side] = []
        for k in range(count):
            s = (k/count-begin)%1
            if s<=on:
                feet[side].append(down(s/on))
                continue
            q = (s-on)/(1-on)
            (x0,z0,a0), (x1,z1,a1) = down(1), down(0)
            e = min(1,q/.86)
            e = e*e*(3-2*e)                     # she has reached ahead before the foot comes down: it hovers, and is set down
            up = sin(pi*q**.82)
            feet[side].append((x0+(x1-x0)*e,z0+(z1-z0)*q+lift*up,a0+(a1-a0)*q-hang*sin(pi*min(1,q*1.15))**1.2))
    return legs(hips,feet['Right'],feet['Left'],(sockets[0],-2.7,sockets[1],-2.7))


def sole(x, lean=0, up=0):
    """A foot for legs(): its ankle is x mm ahead of her hips when it stands flat. It leans on its ball with the heel up, or back on its heel (above 0), and hangs
    up mm over the deck."""
    pivot, a = 7.8 if lean<0 else -4.8, radians(lean)
    return x+pivot-(pivot*cos(a)+ANKLE*sin(a)), up-pivot*sin(a)+ANKLE*cos(a), lean


# One leg through a stride of her run, from where its ball touches the deck, an exposure of 13.1 mm each. The other one is half a cycle behind.
STRIDE = [sole(19.7), sole(6.6,-3), sole(-6.5,-14), sole(-19.6,-40), (-27,10.4,-66), (-26.5,17.5,-94), (-18,28,-114), (-5.5,31,-108), (5,27.5,-78), (15.5,19.5,-34), (25,10.6,0), (27.5,6.9,6)]


def sprint():
    """Her legs in Run, 12 exposures."""
    return legs([41.6,42.8,44,43.6,42.4,41.2]*2, [STRIDE[(k+2)%12] for k in range(12)], [STRIDE[(k+8)%12] for k in range(12)], (-.6,-2.7,4.5,-2.7))


BALL = sole(-27,-45)            # her rear foot in Return to Sender: on its ball, the heel up


def cycle(period, count):
    """The source frames of a loop of count exposures, evenly over its period. The renderer wants the first and the last whole."""
    return [1]+[round(1+period*k/count,2) for k in range(1,count-1)]+[round(1+period*(count-1)/count)]


def laid_down(blade, off, stance=''):
    """The four falls (falls.py), from the way a stance carries the knives to where they lie on the deck, and her own way up.

    Her wings fly open as she goes and she comes to lie on them. She does not climb to her feet: she throws her legs up over her head and rolls through onto them.
    """
    clips = falls(blade=(blade,184 if blade>0 else -176), weapon_yaw=(TURN,16), off_blade=(off,170 if off>90 else 10), off_yaw=(OFF_TURN,2), wing=(.5 if stance else 0,.7), lid=(0,1.), sag=6)
    # The blow throws the wings open, they catch the air all the way down, and settle on the deck under her.
    w, land = .5 if stance else 0, [1,1,.95,.85,.75,.7,.7]
    clips['Death']['wing'] = [max(w,.25),.7,.9,.8,.7,.65,.65,.7,.8,.9,1,1,1]+land
    clips['Launched']['wing'] = [max(w,.25),.7,.8,.66,.6,.66,.8,.95,1,1]
    clips['KnockOutLoser']['wing'] = [max(w,.25),.8,.85,.7,.6,.6,.65,.66,.64,.62,.7,.9]+land
    # The wind of the fall comes from ahead of her feet, and lays the tails of the coat under her.
    clips['Death']['wind'] = [.12]*11+[.3,.55,.6,.6,.5,.4,.3,.2,.14]
    clips['Launched']['wind'] = [.12,.2]+[.35]*6+[.5,.58]
    clips['KnockOutLoser']['wind'] = [.12]*9+[.2,.35,.5,.6,.6,.5,.4,.3,.2,.14]
    up = clips['GetUp']
    up['wind'] = [.14,.35,.6,.65,.6,.45,.3,.2,.14,.12,.12]
    lie = {**{bone:v[0] for bone,v in up['bend'].items()}, **{bone:v[0][0] for bone,v in up['point'].items()}}
    count, rest = 11, dict(front=21, back=-13, high=46) if not stance else dict(front=17, back=-27, high=35.6)
    share = [1,1,.96,.88,.76,.6,.44,.3,.16,.06,0]       # how far down she still is, for whatever falls() eases
    for name in ('blade','weapon_yaw','off_blade','off_yaw','wing'):
        there, here = up[name][0], up[name][-1]
        up[name] = [round(here+(there-here)*w,2) for w in share]
    up.update(source=[(0,BACKWARD,92),(6,ROLLS,37),(8,ROLLS,39),(12,SQUAT,3),(25,SQUAT,20)], frames=[0,2,4,6,8,10,12,14,17,21,25], ground=['body']*9+['foot']*2, lid=[1,.9,.7,.4,.2]+[0]*6)
    up['bend'] = {bone:[lie[bone],round(lie[bone]*.6,1)]+[0]*9 for bone in up['bend']}
    if stance:
        up['bend']['Spine'] = [0]*8+[6,14,22]
    # Out of the roll she comes to sit on the near shin with the far foot flat before her, and goes up over that foot.
    rise = legs([9]*6+[8.5,20,30,38 if not stance else 33,rest['high']], [(17,14,6)]*9+([sole(-9.8,-20),sole(-13)] if not stance else [sole(-21,-40),BALL]),
                [(24,14,8)]*6+[sole(22,5),sole(20),sole(17.5),sole(rest['front']*.9),sole(rest['front'])], seats(RISING,up['frames']))
    for bone,angles in dict(RightUpLeg=(20,-4.5,-30,-55), RightLeg=(-172,-182,-192,-194), RightFoot=(-168,-165,-130,-90)).items():
        rise[bone][0][3:9] = [angles[0]]*2+list(angles)      # it is folded in the air, before it comes down
    aims = {}
    for bone,(angles,_) in up['point'].items():
        if bone in rise:
            aims[bone] = [angles[0]]*3+rise[bone][0][3:], [1,.7,.25,0,.2,.8,1,1,1,1,1]
        else:
            aims[bone] = [angles[0]]*count, [1,.7,.25]+[0]*8
    up['point'] = aims
    # Her head stays in the plane of the picture. Tilted to the camera, as the takes have it, the disc of the hat would hide the whole of her.
    landing = [160,190,200,198,196,192,189]
    for key,angles in dict(Death=[86,110,136,146,144,136,126,118,112,106,104,112,140]+landing, Launched=[84,100,130,147,160,171,179,183,180,158.6],
                           GetUp=[189,187,181,168,150,122,100,92,88,86,88], KnockOutLoser=[84,110,144,148,146,145,146,148,152,160,171,176]+landing).items():
        clips[key]['point']['Head'] = angles, 1
        clips[key]['head_yaw'] = 2
    # Struck out of her stance, her arms start where it has them.
    for key,share in dict(Death=[.9,.8,.6,.4,.2], KnockOutLoser=[.9,.75,.6,.5], Launched=[.9,.7]).items():
        point, count = clips[key]['point'], len(clips[key]['frames'])
        for bone,carried in zip(('RightArm','RightForeArm','LeftArm','LeftForeArm'),NEAR+FAR if not stance else S_NEAR+S_FAR):
            angles, weights = (list(v) for v in point.get(bone,([carried]*count,[0]*count)))
            for i,w in enumerate(share):
                angles[i], weights[i] = round(carried+(angles[i]-carried)*(1-w/.9),1) if weights[i] else carried, max(w,weights[i])
            point[bone] = angles, weights
    return {variant(key,stance):clip for key,clip in clips.items()}


# ---- Delivery -------------------------------------------------------------------------------------------------------
STALK = AXE+'unarmed walk forward'          # 41 frames and 69.3 mm for two steps
PROWL = MAGIC+'Crouch Walk Forward'         # 34 frames and 99.6 mm

REEL, SINK = [1,4,8,11,14,17,20,22], [1,3,5,8,11,14,17]      # the source frames of HitRecoil and of Kneel
HEAD = [90,82,130,142,122,100,90,90], 1                       # her head in HitRecoil: it comes last, and goes on when the rest has stopped
# The two dodges are drawn as the game moves her: flat along the deck, no roll and no somersault (docs/combat-flow.md). Trunk and legs are the same in both stances.
SWOOP = dict(bend=dict(Spine=[-5,24,50,60,60,48,26,6,-5],Neck=[0,-8,-22,-28,-28,-22,-12,-3,0]), stance_yaw=[50,36,22,16,16,22,34,46,50], chest_yaw=[43,30,14,8,8,16,30,40,43], wind=[.12,.5,.9,1,1,.8,.4,.15,.12])
SWOOP_LEGS = legs([46,39,31,28.5,28.5,31,37,44,46],
                  [sole(-13),sole(-22,-26),sole(-34,-46),(-38.5,9.6,-60),(-38.5,9,-60),sole(-34,-48),sole(-22,-34),sole(-13,-8),sole(-13)],
                  [sole(21),sole(24,6,1),sole(17,4),sole(13),sole(12.5),sole(14),sole(18),sole(20.5),sole(21)], seats(STANDING,range(1,18,2)))
GLIDE = dict(bend=dict(Spine=[-5,8,16,14,12,16,12,3,-3,-5],Neck=[0,-2,-6,-6,-4,-4,-2,0,0,0]), stance_yaw=[50,46,38,34,34,38,44,49,50,50], chest_yaw=[43,38,30,26,26,30,36,41,43,43], wind=[.12,.06,.02,.01,.01,.03,.08,.12,.12,.12])
GLIDE_LEGS = legs([46,41,39.5,41,41,38.5,40.5,44.5,46.4,46],
                  [sole(-13),sole(-9),sole(-3,-10),sole(-6,-12),sole(-10,-8),sole(-17),sole(-16),sole(-14.2),sole(-13.3),sole(-13)],
                  [sole(21),sole(22.5,-30),sole(32,-40,1),(34.5,9.5,-28),(33,9,-14),sole(29,14,1),sole(24,2),sole(21.5),sole(21),sole(21)], seats(STANDING,range(1,20,2)))

CLIPS = {
    # She stalks: each foot is folded up under her, reaches out, and is set down toe first. Hat and knives hardly move.
    'Walk': dict(source=STALK, frames=cycle(41,16), period=41, loop=True, fps=12, cancel=0, blade=[BLADE]*16, weapon_yaw=TURN, off_blade=[OFF]*16, off_yaw=OFF_TURN,
                 bend=dict(Spine=-3), point={**gait(16,69.3,(.70,.20),(2.9,3.6),45.2,.5,.62,22.5,15,30,16),
                                             'RightArm':(NEAR[0]-8,.93),'RightForeArm':(NEAR[1]-8,.93),'LeftArm':(FAR[0]+4,.95),'LeftForeArm':(FAR[1],.95)}),
    # One long line from the point of the far knife to the point of the near one, level with the deck: neck out, one wing ahead and one behind.
    'Run': dict(source=MAGIC+'Standing Sprint Forward', frames=cycle(17,12), period=17, loop=True, cancel=0, blade=[184]*12, weapon_yaw=TURN, off_blade=[2]*12, off_yaw=OFF_TURN,
                bend=dict(Spine=16,Neck=-8), wing=.45, point={**sprint(),'RightArm':(-172,.9),'RightForeArm':(-178,.9),'LeftArm':(-22,.9),'LeftForeArm':(8,.92)}),
    # Down on her haunches, the far knife still at him.
    'Crouch': dict(IDLE, frames=breath(1,28,16), blade=[-164]*16, off_blade=[18]*16, stand=dict(front=20, back=15, reach=.74, flat=True), bend=dict(Spine=10),
                   point=held((-126,-140),(-34,34))),
    # Off both feet with a beat of her wings, one knee up and the other leg behind her, and down on her toes into a deep knee. The last two are the landing.
    'Jump': dict(source=AXE+'unarmed jump', frames=[19,26,30,34,40,49,62], blade=[BLADE,-150,-180,-202,-184,-160,BLADE], weapon_yaw=TURN, off_blade=[OFF,30,12,0,12,20,OFF], off_yaw=OFF_TURN,
                 cancel=1, enter=True, settle=True, wing=[.1,.7,1,1,.85,.5,0], ground=['foot']+['body']*4+['foot']*2, bend=dict(Spine=[6,-4,-4,2,2,12,-3]),
                 point={**near((-124,-112),(-130,-126),(-164,-174),(-190,-202),(-166,-178),(-134,-138),None),**far((-44,14),(-22,40),(4,22),(14,8),(0,20),(-32,30),None),
                        'LeftUpLeg':([0,-44,2,14,-16,0,0],[0,.8,.95,.95,.9,0,0]),'LeftLeg':([0,-96,-108,-114,-98,0,0],[0,.8,.95,.95,.9,0,0]),
                        'RightUpLeg':([0,-104,-112,-104,-92,0,0],[0,.8,.95,.95,.9,0,0]),'RightLeg':([0,-112,-140,-150,-122,0,0],[0,.8,.95,.95,.9,0,0]),
                        'LeftFoot':([0,-70,-74,-78,-66,0,0],[0,.8,.9,.9,.8,0,0]),'RightFoot':([0,-88,-128,-138,-104,0,0],[0,.8,.9,.9,.8,0,0])}),
    # Under his arm and past him like a swallow: down in one long line from the far knife to the trailing foot, close over the deck, and up behind him.
    'Roll': dict(source=IDLE['source'], frames=[1,3,5,7,9,11,13,15,17], blade=[BLADE,-162,-178,-182,-182,-180,-168,-154,BLADE], weapon_yaw=TURN, off_blade=[OFF,8,-4,-6,-4,4,18,26,OFF], off_yaw=OFF_TURN,
                 cancel=7, enter=True, settle=True, wing=[0,.35,.8,.95,1,.9,.6,.25,0], **SWOOP,
                 point={**SWOOP_LEGS,**near(None,(-140,-150),(-168,-176),(-178,-184),(-180,-186),(-172,-178),(-146,-150),(-122,-118),None),
                        **far(None,(-24,22),(-8,2),(-2,0),(-2,2),(-8,16),(-22,36),(-29,46),None)}),
    # One beat of her wings and she is out of reach, skimming the deck on the back foot with the other leg left behind, her knife at him all the way.
    'BackStep': dict(moves=['backflip'], source=IDLE['source'], frames=[1,3,5,7,9,11,13,15,17,19], blade=[BLADE,-156,-172,-182,-184,-178,-164,-154,-148,BLADE], weapon_yaw=TURN,
                     off_blade=[OFF,16,10,8,10,16,24,27,25,OFF], off_yaw=OFF_TURN, cancel=8, enter=True, settle=True, wing=[0,.5,1,1,.9,1,.75,.4,.15,0], **GLIDE,
                     point={**GLIDE_LEGS,**near(None,(-128,-126),(-156,-160),(-172,-180),(-174,-184),(-164,-172),(-140,-142),(-122,-118),(-114,-107),None),
                            **far(None,(-26,34),(-14,18),(-8,12),(-10,14),(-18,26),(-28,42),(-31,48),(-30,47),None)}),
    # Both knives crossed at arm's length, ahead of the brim, and her eye over the crossing.
    'Block': dict(source=IDLE['source'], frames=[1,4,7,11,17], blade=[BLADE,-70,30,48,50], roll=[ROLL,140,40,0,0], weapon_yaw=[TURN,8,4,2,2], off_blade=[OFF,58,100,111,112], off_yaw=OFF_TURN, cancel=0, enter=True,
                  stand=dict(front=20, back=15, reach=.92, flat=True), bend=dict(Spine=[-5,-2,2,4,4],Neck=[0,1,3,4,4]), wing=[0,.1,.2,.2,.2],
                  point={**near(None,(-86,-46),(-50,-7),(-41,-2),(-40,-2)),**far(None,(-34,34),(-32,11),(-30,4),(-30,4))}),
    # Out of the crossing: hips and shoulders turn into it, and the knives open like a pair of shears and throw the blow off, the far one over it and the near
    # one under it, and close again.
    'Parry': dict(source=IDLE['source'], frames=[1,3,5,8,12,17], roll=0, blade=[50,62,-12,-34,6,50], weapon_yaw=2, off_blade=[112,104,58,48,84,112], off_yaw=OFF_TURN, cancel=3, stance_yaw=[68,71,57,54,62,68], chest_yaw=[59,64,45,43,52,59],
                  bend=dict(Spine=[4,-2,8,12,7,4],Neck=[4,3,0,-3,2,4]), wing=[.2,.3,.8,.7,.35,.2],
                  point={**legs([44.7,45.1,42.4,42,43.6,44.7],[sole(-15),sole(-14),sole(-14.5,-12),sole(-14.5,-16),sole(-15,-5),sole(-15)],[sole(20),sole(20.5,7,.6),sole(24.5),sole(24.5),sole(21.5),sole(20)],
                                seats(STANDING,[1,3,5,8,12,17])),
                         **near((-40,-2),(-44,4),(-46,-22),(-52,-34),(-50,-16),(-40,-2)),**far((-30,4),(-34,10),(4,34),(14,36),(-14,18),(-30,4))}),
    # The blow drives her hips and her chest back over the rear foot, and her front foot off the deck. Her head comes last, and goes on when the rest has
    # stopped. Her wings fly open with her arms, and she steps back under herself.
    'HitRecoil': dict(source=SHIELD+'impact (3)', frames=REEL, blade=[-138,-116,-98,-104,-118,-134,-144,BLADE], weapon_yaw=TURN,
                      off_blade=[36,62,76,66,48,34,26,OFF], off_yaw=OFF_TURN, cancel=4, settle=True, head='free', head_yaw=2, stance_yaw=[50,46,43,42,43,46,49,50], chest_yaw=[38,28,22,22,27,34,40,43],
                      ground='foot', wing=[.15,.5,.85,.8,.6,.35,.15,0], lid=[0,.9,1,.8,.4,.1,0,0], wind=[.12,.04,.01,.01,.04,.1,.12,.12],
                      bend=dict(Spine=[-6,-14,-16,-9,-1,3,0,-5], Neck=[0,5,40,24,14,6,0,0]),
                      point={'Head':HEAD,**legs([45.5,42.8,41.2,41.6,42.8,44.6,46.2,46],
                                    [sole(-12.5),sole(-8.5),sole(-7),sole(-12,-8,3),sole(-17),sole(-15.5),sole(-13.6),sole(-13)],
                                    [sole(23,6),sole(28.5,18,2),sole(30,24,4.5),sole(26,10,1.5),sole(20.5),sole(20.5),sole(21),sole(21)], seats(REELING,REEL)),
                             **near((-100,-84),(-72,-40),(-62,-22),(-78,-44),(-98,-78),(-110,-98),None,None),**far((-18,58),(12,86),(20,92),(4,76),(-16,60),(-28,48),None,None)}),
}
CLIPS.update(laid_down(BLADE,OFF))
CLIPS.update({
    'Impaled': impaled(blade=(BLADE,-112), weapon_yaw=TURN, off_blade=(OFF,-74), off_yaw=OFF_TURN, wing=(.1,.35), lid=(.3,1.), dies=57, head_yaw=4),
    # Beaten. She sinks on one knee, the far arm over the other one, and holds herself up by the near knife, its point in the deck.
    'Kneel': dict(source=IDLE['source'], frames=SINK, head='free', head_yaw=6, settle=False, enter=True, ground=['foot']*4+['body']*3, stance_yaw=[50,49,47,45,43,42,42], chest_yaw=[43,42,40,37,35,34,34],
                  blade=[BLADE,-128,-108,-94,-88,-86,-86], weapon_yaw=TURN, off_blade=[OFF,8,-24,-52,-66,-72,-72], off_yaw=OFF_TURN, wing=[0,.05,.15,.3,.35,.3,.3], lid=[0,.2,.4,.6,.7,.75,.75],
                  bend=dict(Spine=[-5,-2,6,16,28,38,43], Neck=[0,6,8,4,-4,-9,-11]),
                  point={'Head':([90,85,80,77,75,73,71],1),
                         **legs([46,42.2,37.6,33.6,31.5,30.8,30.65],[sole(-13),sole(-13,-12),sole(-13,-28),sole(-13,-42),sole(-13,-49),sole(-13,-50),sole(-13,-50)],
                                [sole(21),sole(21,-10),sole(21,-6),sole(21),sole(21),sole(21),sole(21)], seats(STANDING,SINK)),
                         **near(None,(-104,-92),(-92,-84),(-86,-84),(-86,-86),(-87,-88),(-87,-88)),**far(None,(-38,20),(-50,-4),(-54,-8),(-52,-4),(-50,-2),(-49,-2))}),
})

# ---- Return to Sender ----------------------------------------------------------------------------------------------
# Both knives are turned round in her hands and lie back along her forearms: the near arm folded behind her like a wing, the far one bent in front of her like
# the neck of a heron. Everything of it is a clip of its own, since a knife that turned round between two pictures would flicker.
LAID, OFF_LAID = 200, 186       # a knife lies this many degrees round from the forearm it is laid along: clear of the elbow
S_BLADE, S_OFF = S_NEAR[1]+LAID, S_FAR[1]+OFF_LAID


class Feet(dict):
    """Where a stance has her feet, in the words of stand (front, back, reach), for whoever makes a clip that leaves from it. The renderer takes it for no stand
    at all, since stand can only put both soles flat: here point aims the legs (lunge), and the rear foot is on its ball. lean is that foot's."""
    def __bool__(self):
        return False


LOW = Feet(front=17, back=27, reach=.86, lean=-45)


def lunge(frames, high, near=BALL, far=sole(17), breathing=.35):
    """Her legs in a stance that only breathes: her hips sway with the take, and her feet do not."""
    share = IDLE['calm']
    keys = sorted(SWAY)
    sway = [share*seats({k:(v,) for k,v in SWAY.items()},[f])[0][0] for f in frames]
    first = STANDING[1]
    seat = [tuple(a+share*(b-a) for a,b in zip(first,hip)) for hip in seats(STANDING,frames)]
    return legs([high-breathing*(f-1)/(keys[-1]-1) for f in frames], [(near[0]-d,*near[1:]) for d in sway], [(far[0]-d,*far[1:]) for d in sway], seat)



def folded(near_keys, far_keys):
    """The arm and knife fields of a clip in Return to Sender from (upper arm, forearm) an exposure: each knife stays along its forearm. None is the carry of
    Idle@sender."""
    a, b = [k or S_NEAR for k in near_keys], [k or S_FAR for k in far_keys]
    return dict(blade=[k[1]+LAID for k in a], off_blade=[k[1]+OFF_LAID for k in b], weapon_yaw=TURN, off_yaw=OFF_TURN), {**near(*a),**far(*b)}


def lowly(source, frames, near_keys, far_keys, point=None, **fields):
    arms, aims = folded(near_keys,far_keys)
    return dict(source=source, frames=frames, point={**(point or {}),**aims}, **{**arms,**fields})


def aloft(stood, **air):
    """The legs of a leap: legs() of its first and its last two exposures, and the angles of the four between them in the air."""
    return {bone:([v[0],*air[bone],*v[1:]],w) for bone,(v,w) in stood.items()}


CLIPS.update({
    'Idle@sender': dict(IDLE, blade=[S_BLADE]*32, off_blade=[S_OFF]*32, stand=LOW, bend=dict(Spine=31,Neck=-12), wing=.5, point={**lunge(IDLE['frames'],35.6),**held(S_NEAR,S_FAR)}),
    # She prowls: long, low steps, her head level.
    'Walk@sender': dict(source=PROWL, frames=cycle(34,16), period=34, loop=True, fps=12, cancel=0, blade=[S_BLADE]*16, weapon_yaw=TURN, off_blade=[S_OFF]*16, off_yaw=OFF_TURN, wing=.5,
                        bend=dict(Spine=5,Neck=-4), point={**gait(16,99.6,(.76,.26),(-2.6,6.3),35,.6,.58,30,9,26,14),**held(S_NEAR,S_FAR)}),
    # Both wings laid back, both knives along them.
    'Run@sender': dict(source=MAGIC+'Standing Sprint Forward', frames=cycle(17,12), period=17, loop=True, cancel=0, blade=[14]*12, weapon_yaw=TURN, off_blade=[-10]*12, off_yaw=OFF_TURN,
                       bend=dict(Spine=26,Neck=-14), wing=.75, point={**sprint(),'RightArm':(-166,.92),'RightForeArm':(-186,.92),'LeftArm':(-176,.92),'LeftForeArm':(-196,.92)}),
    'Crouch@sender': dict(IDLE, frames=breath(1,28,16), blade=[S_BLADE+8]*16, off_blade=[S_OFF]*16, stand=LOW, bend=dict(Spine=38,Neck=-15), wing=.4,
                          point={**lunge(breath(1,28,16),33,sole(-24,-48),sole(18)),**held((-140,-20),(-18,40))}),
    # Both fists up ahead of her beak, and the two blades slanting down and forward from them like a gate: steel between her and him from her brow to her belt.
    'Block@sender': lowly(IDLE['source'], [1,4,7,11,17], [None,(-100,4),(-40,26),(-18,37),(-16,38)], [None,(-10,54),(-4,63),(0,69),(0,70)], cancel=0, enter=True,
                          blade=[S_BLADE,212,262,286,288], off_blade=[S_OFF,262,298,312,314],
                          point=legs([35.6,35.7,35.9,36.2,36.2],[BALL]*5,[sole(17)]*5,seats(STANDING,[1,4,7,11,17])),
                          bend=dict(Spine=[31,27,23,21,21],Neck=[-12,-7,-3,-1,-1]), wing=[.5,.4,.3,.25,.25]),
    # She opens the gate: the far fist swings out and takes the blow with it, the near blade rips across under it.
    'Parry@sender': lowly(IDLE['source'], [1,3,5,8,12,17], [(-16,38),(-22,50),(-62,8),(-56,-6),(-34,22),(-16,38)], [(0,70),(2,84),(22,44),(18,24),(8,52),(0,70)], cancel=3, stance_yaw=[68,71,57,54,62,68], chest_yaw=[59,64,45,43,52,59],
                          blade=[288,296,244,232,268,288], off_blade=[314,326,276,252,290,314], bend=dict(Spine=[21,14,25,30,25,21],Neck=[-1,0,-7,-10,-5,-1]), wing=[.25,.4,.85,.75,.4,.25],
                          point=legs([36.2,36.7,34.9,34.6,35.5,36.2],[BALL,sole(-27,-40),sole(-27,-48),sole(-27,-50),sole(-27,-47),BALL],[sole(17),sole(17.5,7,.6),sole(21.5),sole(21.5),sole(18.5),sole(17)],
                                     seats(STANDING,[1,3,5,8,12,17]))),
    # Out of the crouch with both knees drawn up under her, the wings thrown open and the knives laid back along her forearms: the hang that Falling Post begins
    # with. Timing and exposures are those of Jump.
    'Jump@sender': lowly(CLIPS['Jump']['source'], CLIPS['Jump']['frames'], [None,(-158,-74),(-172,-132),(-178,-152),(-168,-118),(-154,-54),None],
                         [None,(-4,54),(10,64),(16,70),(6,60),(-10,44),None], cancel=1, enter=True, settle=True, wing=[.4,.85,1.1,1.15,1,.7,.5], ground=['foot']+['body']*4+['foot']*2,
                         bend=dict(Spine=[34,20,16,18,24,36,31],Neck=[-12,-10,-8,-8,-10,-14,-12]), point=aloft(
                             legs([32.6,33.6,35.6],[BALL,sole(-25,-50),BALL],[sole(17),sole(16),sole(17)],[(-.1,-3.8,4.4,-3.4),(.2,-3.8,5.3,-2.6),(1.5,-3.1,4.7,-2.7)]),
                             RightUpLeg=(-102,-62,-38,-56), RightLeg=(-120,-142,-150,-138), RightFoot=(-94,-118,-122,-108),
                             LeftUpLeg=(-66,-32,-22,-34), LeftLeg=(-106,-130,-140,-122), LeftFoot=(-80,-94,-104,-82))),
    'Roll@sender': lowly(IDLE['source'], [1,3,5,7,9,11,13,15,17], [None,(-158,-120),(-170,-164),(-176,-182),(-176,-184),(-170,-172),(-160,-120),(-150,-60),None],
                         [None,(-40,-10),(-110,-110),(-160,-170),(-168,-182),(-160,-172),(-110,-110),(-40,10),None], cancel=7, enter=True, settle=True, wing=[.5,.7,.9,1,1,.95,.8,.6,.5],
                         **{**SWOOP,'bend':dict(Spine=[31,42,54,60,60,53,43,34,31],Neck=[-12,-16,-24,-28,-28,-24,-18,-13,-12])},
                         point=legs([35.6,33.4,31.3,28.5,28.5,31.3,33.4,35.1,35.6],
                                    [BALL,sole(-29,-46),sole(-36,-50),(-38.5,9.6,-60),(-38.5,9,-60),sole(-35,-50),sole(-29,-46),BALL,BALL],
                                    [sole(17),sole(20,5,1),sole(16,3),sole(13),sole(12.5),sole(13.5),sole(16),sole(17),sole(17)], seats(STANDING,range(1,18,2)))),
    'BackStep@sender': lowly(IDLE['source'], [1,3,5,7,9,11,13,15,17,19], [None,(-158,-70),(-172,-140),(-180,-176),(-182,-180),(-174,-166),(-162,-110),(-150,-55),(-147,-34),None],
                             [None,(-8,48),(6,60),(12,66),(10,62),(2,54),(-8,46),(-13,42),None,None], cancel=8, enter=True, settle=True, wing=[.5,.8,1,1,.95,1,.85,.65,.55,.5],
                             **{**GLIDE,'bend':dict(Spine=[31,29,26,20,18,26,31,32,31,31],Neck=[-12,-11,-10,-8,-6,-9,-12,-12,-12,-12])},
                             point=legs([35.6,35.4,37,38.6,38.6,35.6,35,35.3,35.5,35.6],
                                        [BALL,sole(-19,-34),sole(-8,-14),sole(-8,-12),sole(-13,-10),sole(-22,-26),sole(-25,-38),sole(-26.5,-44),BALL,BALL],
                                        [sole(17),sole(19.5,-30),sole(31,-40,1),(34.5,9.5,-28),(33,9,-14),sole(27,14,1),sole(21,2),sole(18),sole(17),sole(17)], seats(STANDING,range(1,20,2)))),
    # Struck out of her crouch: she is thrown upright and back onto the rear foot, and drops into it again.
    'HitRecoil@sender': lowly(SHIELD+'impact (3)', REEL, [(-128,-10),(-98,22),(-86,34),(-100,14),(-122,-8),(-138,-22),None,None], [(-4,62),(18,92),(24,98),(10,80),(-6,60),(-14,46),None,None],
                              cancel=4, settle=True, head='free', head_yaw=2, stance_yaw=[50,46,43,42,43,46,49,50], chest_yaw=[38,28,22,22,27,34,40,43], wing=[.6,.85,1,.95,.8,.65,.55,.5], lid=[0,.9,1,.8,.4,.1,0,0], wind=[.12,.04,.01,.01,.04,.1,.12,.12],
                              bend=dict(Spine=[20,-1,-11,-5,10,25,31,31], Neck=[-14,0,36,22,8,-8,-12,-12]),
                              point={'Head':HEAD,**legs([35.6,35.8,35.8,35.6,35.4,35.5,35.6,35.6],
                                         [sole(-25,-42),sole(-19.5,-32),sole(-17.5,-30),sole(-22,-36,3),sole(-29.5,-42),sole(-28.5,-45),sole(-27.4,-45),BALL],
                                         [sole(19,6),sole(25,18,2),sole(27,24,4.5),sole(23,10,1.5),sole(17),sole(16.6),sole(17),sole(17)], seats(REELING,REEL))}),
    'Impaled@sender': impaled(blade=(S_BLADE,248), weapon_yaw=TURN, off_blade=(S_OFF,286), off_yaw=OFF_TURN, wing=(.5,.35), lid=(.3,1.), dies=57, head_yaw=4),
    'Kneel@sender': dict(CLIPS['Kneel'], blade=[S_BLADE,204,236,262,272,274,274], off_blade=[S_OFF,248,272,284,290,288,288], wing=[.5,.45,.4,.35,.35,.3,.3],
                         bend=dict(Spine=[31,28,24,24,31,39,43],Neck=[-12,-6,-2,-1,-5,-9,-11]),
                         point={**CLIPS['Kneel']['point'],**near(S_NEAR,(-122,-62),(-100,-76),(-88,-84),(-87,-86),(-87,-88),(-87,-88)),**far(S_FAR,(-30,20),(-48,0),(-54,-8),(-52,-4),(-50,-2),(-49,-2)),
                                **legs([35.6,35.8,35.2,33.2,31.4,30.8,30.65],[BALL,sole(-22,-40,2),sole(-14.5,-38,.6),sole(-13,-42),sole(-13,-49),sole(-13,-50),sole(-13,-50)],
                                       [sole(17),sole(17,-5),sole(17.5),sole(18),sole(18),sole(18),sole(18)], seats(STANDING,SINK))}),
    **laid_down(S_BLADE,S_OFF,'sender'),
})
# Her head hangs forward on the shaft, and does not nod to the side with the take.
for key in ('Impaled','Impaled@sender'):
    CLIPS[key]['point'] = {**CLIPS[key]['point'],'Head':([80,70,62,58,56],1)}

# The edge of a knife that points back is turned out and down: the near one's always, the far one's while it lies along her forearm. A clip that turns a
# knife round says so itself.
for key,clip in CLIPS.items():
    clip.setdefault('roll',ROLL)
    if key.endswith('@sender'):
        clip.setdefault('off_roll',180)
