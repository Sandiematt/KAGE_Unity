"""What Raikon does between his attacks: he walks, runs, jumps, dodges, guards, parries, is hit, falls, gets up, and kneels beaten.

His Idle is in raikon.py, and its carry is read from there: the tachi a rising diagonal in front of him (BLADE, TURN, CARRY), the far hand ready ahead of him
(LOOSE), low on feet set far apart. Walk holds all of it alike, and everything else comes out of it and goes back into it, so nothing jumps where the game
cuts from one to another. In phase 3 and the Final Overload he stands in a storm: the clips named @storm.
"""
from math import acos, atan2, cos, degrees, hypot, pi, radians, sin

from characters import breath
from characters.raikon import CLIPS as HIS     # only his Idle is in it as yet: raikon.py asks for this file after it
from falls import falls

GREAT = 'Great Sword Pack/great sword '
BRACE = GREAT+'blocking (3)'
BEATEN = 'raikon:Great Sword Impact'

IDLE = HIS['Idle']
BLADE, TURN = IDLE['blade'][0], IDLE['weapon_yaw']      # how he carries the tachi: blade 40, weapon_yaw 8
CARRY = {bone:IDLE['point'][bone] for bone in ('RightArm','RightForeArm')}
LOOSE = {bone:IDLE['point'][bone] for bone in ('LeftShoulder','LeftArm','LeftForeArm')}
GUARD = dict(front=23, back=22, reach=.965, flat=True)      # a hand narrower than his Idle: the skirt closes over both knees


def arm(*keys):
    """The point fields of his sword arm from (upper arm, forearm) in degrees, one an exposure. None is the carry of his Idle."""
    keys = [k or tuple(CARRY[bone][0] for bone in CARRY) for k in keys]
    return {bone:([k[i] for k in keys],.92) for i,bone in enumerate(CARRY)}


# His hips over one cycle of the walk, mm forward by source frame (render.py measures them so), for feet that stand still on the deck.
WALK = GREAT+'walk'
HIPS = [0,1.81,3.55,5.3,6.96,8.48,10.03,11.61,13.32,15.57,18.09,20.61,23.26,25.85,28.16,30.12,31.77,33.39,35.18,36.98,38.79,40.6,42.28,43.89,45.4,46.78,48.06,
        49.38,50.79,52.32,54.13,56.07,58.29,60.4,61.97,63.59,65.32,67.16,69.15,71.21,73.29]
CYCLE = 41
LEGS, SHINS = 1.70, 1.19                      # his thighs and shins against the rig's (RaikonCostume). Longer since 2026-12-31, after the owner's painting
THIGH, SHIN, ANKLE = 20.184*LEGS, 18.69*SHINS, 5.76     # his legs as they are drawn, and how high the ankle is over the sole
RAISED = 1.19                                   # and how much longer they reach in the poses of his tables, which were written for a leg of 46.14 mm: raised()
SOCKET = 2.65                                   # his hip sockets hang this far below his hips
FLAT = -42.5                                    # where the foot bone points when the sole is on the deck


def leg(x, z):
    """The angles of thigh and shin that put an ankle x mm ahead of its hip socket and z mm above it, the knee forward."""
    d = min(hypot(x,z),(THIGH+SHIN)*.992)
    aim, knee = atan2(z,x), acos((THIGH**2+d*d-SHIN**2)/(2*THIGH*d))
    shin = degrees(atan2(d*sin(aim)-THIGH*sin(aim+knee),d*cos(aim)-THIGH*cos(aim+knee)))
    return degrees(aim+knee), shin-360 if shin>0 else shin         # never across 180, or an in-between swings it round the other way


def raised(high, *feet):
    """How high his hips are on these legs, from the height a table gives for the old ones. feet are his ankles, (ahead of his hips, height), None for
    one in the air. The feet stay where they were and the leg that reaches furthest is as straight as it was."""
    found = []
    for x,z in (f[:2] for f in feet if f):
        drop = high-SOCKET-z
        if drop>6:
            whole = hypot(x,drop)*RAISED
            found.append(z+SOCKET+max(drop*drop,whole*whole-x*x)**.5)
    return min(found) if found else high*RAISED


def strides(frames):
    """The point field of his legs through one cycle of the walk: his hips as low as in his Idle all the way, the heel down first, and each sole
    still on the deck until the other one has it. The walks of the packs are made for shorter thighs: with his the planted foot slides and he bobs .2 m."""
    stride = HIPS[-1]*CYCLE/(CYCLE-1)
    where = lambda f: HIPS[int(f-1)%CYCLE]+stride*((f-1)//CYCLE)
    heel, toe, on = (-4.8,-ANKLE), (7.8,-ANKLE), .62        # on: the share of a cycle a foot is down
    turned = lambda p, a: (p[0]*cos(radians(a))-p[1]*sin(radians(a)),p[0]*sin(radians(a))+p[1]*cos(radians(a)))

    def planted(s, at):
        """The ankle and the lean of a foot whose flat ankle stands at, s from its landing (0) to its last touch (1)."""
        lean = 18*(1-s/.16) if s<.16 else 0 if s<.52 else -36*((s-.52)/.48)**1.5
        p = heel if lean>0 else toe
        r = turned(p,lean)
        return at+p[0]-r[0], ANKLE+p[1]-r[1], lean
    out = {bone:[] for side in ('Right','Left') for bone in (side+'UpLeg',side+'Leg',side+'Foot')}
    for f in frames:
        high = 55.-.7*cos(4*pi*((f-1)/CYCLE-.30))          # lowest as a heel comes down
        for side,lands,socket in (('Right',.77,-.9),('Left',.27,6.6)):
            s = ((f-1)/CYCLE-lands)%1
            # where he puts it: as far ahead of his hips as it will be behind them when it leaves the deck
            begin = f-s*CYCLE
            spot = where(round(begin+on*CYCLE*.5))+1.5
            if s<=on:
                x, z, lean = planted(s/on,spot)
            else:
                q = (s-on)/(1-on)
                (x0,z0,a0), (x1,z1,a1) = planted(1,spot), planted(0,spot+stride)
                e = q*q*(3-2*q)
                x, z = x0+(x1-x0)*e, z0+(z1-z0)*e+3.2*sin(pi*q)
                lean = a0+(a1-a0)*e-16*sin(pi*min(1,q*2.2))*(1-q)
            thigh, shin = leg(x-where(f)-socket,z-(high-SOCKET))
            for bone,angle in ((side+'UpLeg',thigh),(side+'Leg',shin),(side+'Foot',FLAT+lean)):
                out[bone].append(round(angle,2))
    return {bone:(angles,1) for bone,angles in out.items()}


def sinking(high, near, far):
    """The point field of legs that go down on one knee. high is how high his hips are in each exposure, near and far (ahead of his hips, height, lean of the
    sole) for either ankle."""
    out = {}
    high = [raised(h,*feet) for h,*feet in zip(high,near,far)]
    for side,feet,socket in (('Right',near,0),('Left',far,0)):
        angles = [leg(x-socket,z-(h-SOCKET)) for h,(x,z,_) in zip(high,feet)]
        out.update({side+'UpLeg':([round(a,1) for a,_ in angles],1),side+'Leg':([round(b,1) for _,b in angles],1),side+'Foot':([FLAT+lean for _,_,lean in feet],1)})
    return out


def laid_down(clips):
    """falls() with his sword arm where his Idle has it as the blow lands, and let down beside him as he comes to lie, so that the tachi lies on the deck
    and not over his belly."""
    ends = dict(Death=[0]*13+[0,-3,-6,-9,-10,-10,-10], KnockOutLoser=[0]*12+[0,-3,-6,-9,-10,-10,-10], GetUp=[-10,-7,-3]+[0]*7)
    starts = dict(Death=[.9,.8,.6,.4,.2], KnockOutLoser=[.9,.75,.6], Launched=[.9,.7])
    for key in ('Death','KnockOutLoser','Launched','GetUp'):
        for bone,(carried,_) in CARRY.items():
            angles, weights = clips[key]['point'][bone]
            angles, weights = [round(a+d,1) for a,d in zip(angles,ends.get(key,[0]*len(angles)))], list(weights)
            for i,w in enumerate(starts.get(key,())):
                # his arm hangs back at first: the way round to where the fall wants it is under his shoulder, not over it
                angles[i], weights[i] = round(carried+(angles[i]-carried)*(1-w/.9),1) if weights[i] else carried, max(w,weights[i])
            clips[key]['point'][bone] = angles, weights
    return clips


STEPS = [1,4,6,9,11,14,16,19,21,24,26,29,31,34,36,39]
CLIPS = {
    # Long, slow strides, as low as he stands. His chest is not turned to us as it is in his Idle, so his arm hangs further back to have the tachi in the same place.
    'Walk': dict(source=WALK, frames=STEPS, blade=[BLADE]*16, weapon_yaw=TURN, loop=True, fps=12, cancel=0, period=CYCLE,
                 hands='right', left='loose', nod=0, bend=dict(Spine=-10), point={**strides(STEPS),'RightArm':(-140,.9),'RightForeArm':(-100,.9),'LeftArm':(-56,.75),'LeftForeArm':(-62,.75)}),
    # Bent into it with long, heavy strides, the tachi trailing behind him.
    'Run': dict(source='Pro Magic Pack/Standing Run Forward', frames=[2,4,7,9,12,14,17,19], blade=[200]*8, loop=True, cancel=0, period=20, hands='right', wind=.3,
                bend=dict(Spine=10, RightUpLeg=[-4.4,-12,-3,0,0,0,2,5.6], RightLeg=[-7.9,.3,0,0,0,0,4,10.4],
                          LeftUpLeg=[0,0,.9,3.2,-1.9,-5.3,-11.6,-3], LeftLeg=[0,0,1.9,1.1,7.2,-.1,-2.9,0]),
                point=dict(RightArm=(-130,.8),RightForeArm=(-150,.8))),
    # Lower still on the same two feet.
    'Crouch': dict(IDLE, frames=breath(1,28,16), blade=[30]*16, stand=dict(front=29, back=27, reach=.82, flat=True), bend=dict(Spine=6)),
    # Up from both feet and into a deep knee as he lands. The last two exposures are the landing.
    'Jump': dict(source='Pro Magic Pack/Standing Jump', frames=[10,19,21,23,26,29,38], blade=[BLADE,36,30,24,22,30,BLADE], weapon_yaw=TURN, cancel=1, enter=True, settle=True,
                 hands='right', left='loose', bend=dict(Spine=-4), point={**CARRY,'LeftArm':(-56,.5),'LeftForeArm':(-62,.5)}),
    # He goes in low under the blow, the tachi laid back behind him. The game shows it for its roll without being told.
    'Roll': dict(source='Pro Magic Pack/Crouch Walk Forward', frames=[1,6,11,16,21,26], blade=[64,140,186,188,150,82], cancel=5, enter=True, settle=True,
                 hands='right', left='loose', bend=dict(Spine=[2,16,24,24,14,0]), point=arm(None,(-126,-100),(-130,-146),(-130,-152),(-126,-120),None)),
    # Off both feet and back, the point on his man all the way.
    'BackStep': dict(moves=['backflip'], source='raikon:Dodging Back', frames=[12,18,23,28,33,38,44,52], blade=[BLADE,30,20,14,14,22,34,BLADE], weapon_yaw=TURN,
                     cancel=7, enter=True, settle=True, hands='right', left='loose', stance_yaw=[48,40,32,30,30,34,42,50], chest_yaw=[42,38,32,30,30,34,40,43],
                     bend=dict(Spine=[0,-2,-6,-8,-4,0,0,-4]), point=arm(None,(-112,-44),(-94,-32),(-86,-26),(-90,-30),(-104,-40),(-118,-50),None)),
    # Both hands on the grip in front of his chest and the blade between him and the blow, clear of his eyes. The left hand comes to it on the way up.
    # The take is played backwards by a splice, so that the cloth has come to rest in the last pose: the game holds it as long as the guard is up.
    'Block': dict(moves=['tachi.guard'], source=[(0,BRACE,16),(6,BRACE,10),(16,BRACE,7)], nod=2, frames=[0,3,6,16], blade=[46,56,66,69], weapon_yaw=[TURN,4,0,0], cancel=0, enter=True,
                  hands=['right','both','both','both'], stand=GUARD, point={**arm((-96,-28),(-62,6),(-46,24),(-44,28)),
                                                                       'LeftArm':([-78,-118,-114,-113],.95),'LeftForeArm':([-40,-27,0,7],.95)}),
    # Out of the guard and back into it: the blade meets the blow at arm's length and throws it off ahead of him.
    'Parry': dict(source=[(0,BRACE,7),(3,BEATEN,5),(5,BEATEN,8),(9,BEATEN,13),(15,BRACE,7)], frames=[0,2,4,7,11,15], blade=[69,94,100,58,54,69], cancel=3, stance_yaw=68, chest_yaw=59,
                  hands='both', stand=GUARD, bend=dict(Spine=[0,-4,-2,10,6,0]),
                  point={**arm((-44,28),(-30,56),(-20,54),(-14,14),(-32,20),(-44,28)),'LeftArm':([-113,-104,-98,-90,-104,-113],.95),'LeftForeArm':([7,24,26,2,2,7],.95)}),
    # The blow throws his chest and his hat back, and he catches himself on the rear leg.
    'HitRecoil': dict(source=GREAT+'impact (3)', frames=[1,5,9,13,16,25,34], blade=[BLADE,48,34,14,10,26,BLADE], weapon_yaw=TURN, cancel=4, settle=True, stance_yaw=[48,44,42,42,42,44,48], chest_yaw=[30,26,24,24,24,27,32],
                      head='free', hands='right', left='loose', stand=dict(front=25, back=25, reach=.97, flat=True), bend=dict(Spine=[-4,-9,-5,5,6,2,-6],Neck=[0,-16,-6,8,10,6,0]),
                      point=arm(None,(-112,-40),(-96,-30),(-92,-26),(-98,-30),(-114,-44),None)),
    # Straight over backwards and flat on his back, the tachi on the deck beside him (falls.py).
    **laid_down(falls(blade=(BLADE,-2), weapon_yaw=(TURN,14), roll=(0,25), hands='right', nod=8, sag=10,
                      # his longer thigh holds the front boot over the deck as he rises: let down from the hip, the shin as it was
                      getup=dict(bend=dict(LeftUpLeg=[0]*6+[15,11,6.5,3], LeftLeg=[0]*6+[-15,-11,-6.5,-3])))),
    # Beaten: down on one knee over the planted tachi, his head bowed under the hat.
    'Kneel': dict(source='Pro Magic Pack/Standing Idle To Crouch', frames=[1,3,5,8,11,14,17], head='free', settle=False, enter=True, ground=['foot']*4+['body']*3,
                  stance_yaw=[48,46,44,41,38,36,36], blade=[34,0,-34,-56,-68,-74,-75], hands=['right','right']+['both']*5,
                  bend=dict(Spine=[-4,-1,2,5,8,11,12],Neck=[0,4,8,13,17,19,20]),
                  point={**arm((-112,-46),(-84,-30),(-58,-6),(-52,-4),(-53,-8),(-54,-10),(-54,-10)),'LeftArm':([-66,-98,-137,-134,-132,-130,-130],.95),'LeftForeArm':([-46,-26,-3,-2,-4,-6,-6],.95),
                         **sinking([44,44.5,43.5,41,38,35.8,34.5],[(-24,5.8,0),(-21,6.6,-8),(-18,7.4,-18),(-15,8.5,-30),(-13.5,9.1,-36),(-13,9.3,-38),(-12.6,9,-38)],
                                   [(25,5.8,0),(24,5.8,0),(23,5.8,0),(22,5.8,0),(21,5.4,0),(20.5,4.9,0),(20.5,4.8,0)])}),
}
# The storm of his last phase takes hold of hair, cape and skirt. Everything else is as it was.
CLIPS.update({key+'@storm':dict(clip, wind='gale') for key,clip in (('Idle',IDLE),('Walk',CLIPS['Walk']),('Run',CLIPS['Run']))})
