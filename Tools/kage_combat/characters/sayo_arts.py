"""Sayo's arts: her draws and delayed draws, the counters and their answers, the cuts against a jump, the phase change and the ultimate. Everything that
SayoAbilities.cs starts. The plan of every move is docs/act2-sprite-moves/sayo.md. Fields: moves.py and the first lines of sayo_parts.py.

How they are made. A clip is written in the fight's own frames, 60 a second, as the move is in the C#: art(total, hits, keys). A key is the frame and the
pose she has on it, and hold(first, last, pose) is a pose she waits in. art() lays the exposures over the move the way the game plays them back: an even share
of the windup each, two for a hit window, an even share of what comes between two blows and of the recovery. So a cut keyed on the first frame of its window is
drawn on it, and a click on the frame of its click. rates says how many fight frames an exposure lasts in each of those
stretches, and travel is the move's own Travel: (first frame, last frame, metres). gust is the wind that takes her hair and scarf after each blow (.45), or the
wind itself as [(frame, wind)]: until the cut they hang still, and they whip once, late.
A pose is a table of
  legs    (height of her hips, near foot, far foot), each foot(ahead of her hips, lean, off the deck). Every foot is put where it is said by the lengths of her
          legs. While the game moves her a foot that stands still goes back by 38 mm a metre (MOVED). One that has to be somewhere else in the next key is
          lifted there: a step, however low, and never a slide
  open    how far hips and chest are turned to the camera
  spine   how far she is bowed. Below 0 she leans back. neck is the same for her head: she looks down, below 0 up. Without it her eyes stay level
  r l     her right arm and her left one: (upper arm, forearm) in degrees
  sword   (blade, weapon_yaw)
  saya    (off_blade, off_yaw), the scabbard's capped end, while her left hand has it
  bared   mm of the blade out of the scabbard, while it is in there. slide, near, off_near, roll, off_roll as in sayo_parts.py
  aims    {bone: angle} for a leg that is not standing on anything
and of the fields that change at once and hold until another key says otherwise: carry, off_carry, hands, left, right, limb.
A key's ease says how she comes into it: 'smooth' (the default), 'out' (quick, then slowing), 'in' (slow, then quick) or 'even'.
"""
from math import acos, atan2, ceil, cos, degrees, hypot, pi, radians, sin

from characters.sayo import CLIPS as HERS        # only her Idle is needed: sayo.py asks for this file after it
from characters.sayo_states import FORE, HIGH, LOW, OUT, TURN, UP

HIS = 'Pro Melee Axe Pack/standing idle'
IDLE = HERS['Idle']
READY, MOUTH = (tuple(IDLE['point'][side+bone][0] for bone in ('Arm','ForeArm')) for side in ('Right','Left'))      # her hands in Quiet Hand

THIGH, SHIN, ANKLE = 20.184*1.28, 18.694, 5.76      # mm, as they are drawn (legs in sayo_parts.py), and how high the ankle is over the sole
NEAR, FAR = (-3.95,-3.3), (8.05,-2.5)               # where the hip sockets of HIS are, from her hips
FLAT = -42.5                                        # where the foot bone points when the sole is on the deck
HEEL, TOE = (-4.8,-ANKLE), (7.8,-ANKLE)
UPRIGHT = 86                                        # where her head bone points when her eyes are level
KNEE = 4.                                           # how thick her knee is (pads in sayo.py)
KNEES = 4.2, 5.                                     # and as drawn, near and far, which wears the shin guard: nearer to the deck than that she kneels on it


def leg(x, z):
    """The angles of thigh and shin that put an ankle x mm ahead of its hip socket and z mm above it, the knee forward."""
    d = min(hypot(x,z),(THIGH+SHIN)*.994)
    aimed, knee = atan2(z,x), acos(max(-1,min(1,(THIGH**2+d*d-SHIN**2)/(2*THIGH*d))))
    shin = degrees(atan2(d*sin(aimed)-THIGH*sin(aimed+knee),d*cos(aimed)-THIGH*cos(aimed+knee)))
    return degrees(aimed+knee), shin-360 if shin>0 else shin         # never across 180, or an in-between swings it round the other way


def foot(x, lean=0, up=0):
    """A foot x mm ahead of her hips. lean below 0 has it on its ball, above 0 on its heel, up is how far it is off the deck."""
    return x, lean, up


def ankle(x, lean, up):
    px, pz = HEEL if lean>0 else TOE
    c, s = cos(radians(lean)), sin(radians(lean))
    return x+px-(px*c-pz*s), up+ANKLE+pz-(px*s+pz*c)


MOVED = 49.24/1.29                                  # mm of hers in a metre of the world


def standing(high, socket, x, lean, up, knee=KNEES[0]):
    """Thigh, shin and foot of a leg whose foot is where a pose says. A knee that would go through the deck lies on it instead, behind her hip for a foot that is
    behind her, and the foot comes along: she can't be lower over a foot that stands still."""
    ax, az = ankle(x,lean,up)
    thigh, shin = leg(ax-socket[0],az-high-socket[1])
    drop = high+socket[1]-knee
    if up<.5 and high+socket[1]+THIGH*sin(radians(thigh))<knee and drop<THIGH:
        back = -1 if x<socket[0]-8 else 1
        thigh = degrees(atan2(-drop,back*(THIGH**2-drop**2)**.5))
        rise = max(-.95,min(.95,(az-knee)/SHIN))
        shin = degrees(atan2(rise,-(1-rise**2)**.5))
        shin -= 360 if shin>0 else 0
    return thigh, shin, FLAT+lean


EASES = dict(smooth=lambda t: t*t*(3-2*t), out=lambda t: 1-(1-t)**2.2, even=lambda t: t)
EASES['in'] = lambda t: t**2.2
FIXED = ('carry','off_carry','hands','left','right','limb')       # what does not go over from one key to the next
START = dict(legs=(49.4,foot(-14.5),foot(13)), open=(50,43), spine=0, neck=0, r=READY, l=MOUTH, sword=(-145,0), saya=(-145,0), bared=0, slide=0, near=0, off_near=0, roll=0, off_roll=0,
             carry='back', off_carry='back', hands='draw', left='fist', right='fist', limb=None)


def mixed(a, b, t):
    if isinstance(a,tuple):
        return tuple(mixed(p,q,t) for p,q in zip(a,b))
    return a+(b-a)*t


def pose(before, **changes):
    return {**before, **changes}


def hold(first, last, body, **more):
    """She waits in a pose from one frame to another."""
    return [(first,body,more), (last,body,dict(held=True))]


def onward(body, before, most=3.):
    """A pose a little further on the way it came: what a short wait does, so that nothing stands still in it."""
    further = lambda a, b: tuple(further(p,q) for p,q in zip(a,b)) if isinstance(a,tuple) else a+max(-most,min(most,.06*(a-b)))
    return {**body, **{k:further(body[k],before[k]) for k in ('open','spine','neck','r','l','sword','saya')}}


def art(total, hits, keys, travel=(), rates=3., takes=None, kind='slash', still=8, gust=None, **fields):
    """A clip from its keys: (frame, pose[, dict(ease=...)]) or what hold() gives. hits are the hit windows, (first frame, last frame) each."""
    flat = []
    for k in keys:
        flat += k if isinstance(k,list) else [k]
    keys = [(k[0],{**START,**k[1]},k[2] if len(k)>2 else {}) for k in flat]
    assert [k[0] for k in keys]==sorted(k[0] for k in keys) and keys[0][0]==0 and keys[-1][0]==total, 'the keys run from the first frame to the last'
    for j in range(2,len(keys)):
        if keys[j][2].get('held') and keys[j][0]-keys[j-1][0]<still+8:
            keys[j] = keys[j][0],onward(keys[j-1][1],keys[j-2][1]),dict(ease='out')
    # where the exposures begin, in fight frames
    begins, strikes, start = [], [], 0
    stretches = [h[0] for h in hits]+[total]
    rates = rates if isinstance(rates,(list,tuple)) else [rates]*len(stretches)
    for i,(end,rate) in enumerate(zip(stretches,rates)):
        n = max(2,round((end-start)/rate))
        begins += [start+(end-start)*k/n for k in range(n)]         # over the last one she settles into her stance
        if i<len(hits):
            strikes.append(len(begins))
            wide = hits[i][1]+1-hits[i][0]
            begins += [end,end+wide/2]
            start = end+wide
    gust = gust if gust is not None else .3 if kind=='palm' else .45
    blown = gust if isinstance(gust,list) else [k for a,b in hits for k in ((a,0),(a+2,gust),(b+4,gust),(b+9,gust/2),(b+16,0))]
    def wind(f):
        """The strongest of the winds at a frame: blows that follow each other close overlap."""
        found = 0
        for i in range(0,len(blown),len(blown) if isinstance(gust,list) else 5):
            part = blown[i:i+(len(blown) if isinstance(gust,list) else 5)]
            for (a,u),(b,v) in zip(part,part[1:]):
                if a<=f<=b:
                    found = max(found,u+(v-u)*(f-a)/(b-a))
        return round(found,2)
    rows, times = [], []
    for f in begins:
        i = max(i for i,k in enumerate(keys) if k[0]<=f+1e-6)
        frame, body, _ = keys[i]
        if i==len(keys)-1:
            rows.append(body)
            times.append(f/2)
            continue
        ahead, to, how = keys[i+1]
        if how.get('held'):
            # The clock runs on for a moment, so that hair and scarf come to rest, and stops: from there on the pose only breathes.
            rows.append(body)
            times.append(min(f,max(frame,min(frame+still,ahead-10)))/2)
            continue
        t = EASES[how.get('ease','smooth')]((f-frame)/(ahead-frame))
        row = {k:(mixed(body[k],to[k],t) if k not in FIXED else body[k]) for k in START}
        moved = lambda f: sum(MOVED*d*max(0,min(1,(f-a)/(b-a))) for a,b,d in travel)
        # A foot that is down stands on its place on the deck while the game moves her. One that has to go steps there, and if both have to, one after the other.
        u, ease = (f-frame)/(ahead-frame), EASES['smooth']
        spots = [(p[0]+moved(frame),q[0]+moved(ahead)) if max(p[2],q[2])<.5 else None for p,q in zip(body['legs'][1:],to['legs'][1:])]
        spots = [w if w and abs(w[1]-w[0])<60 else None for w in spots]          # further than that she flies, and holds the pose she flies in
        ways = [abs(w[1]-w[0]) if w else 0 for w in spots]
        feet = []
        for j,x in enumerate(row['legs'][1:]):
            if spots[j]:
                steps = ways[j]>6
                go = t
                if steps and min(ways)>6:
                    first = ways[j]>ways[1-j] or ways[j]==ways[1-j] and j==0
                    go = ease(min(1,u/.55) if first else max(0,(u-.45)/.55))
                up = min(3.2,.17*ways[j])*sin(pi*go) if steps else 0
                x = spots[j][0]+(spots[j][1]-spots[j][0])*go-moved(f), x[1]-3*up, x[2]+up
            feet.append(x)
        row['legs'] = row['legs'][0],*feet
        row['roll'] = 180*round(row['roll']/180)          # edge-on it would be a hair for a picture
        if 'aims' in body:
            to_aims = to.get('aims',body['aims'])
            row['aims'] = {bone:mixed(a,to_aims.get(bone,a),t) for bone,a in body['aims'].items()}
        rows.append(row)
        times.append(f/2)
    for i in range(1,len(rows)-1):
        # A held pose creeps, a little back in time as well: what her hands do in it has to have begun with the exposure before.
        if times[i]==times[i+1]!=times[i-1]:
            rows[i-1] = {**rows[i-1], **{k:rows[i][k] for k in ('hands','left','right')}}
    times = [int(t) if t==int(t) else round(t,3) for t in times]
    times[-1] = ceil(times[-1])
    count = len(rows)
    column = lambda name, part=None: [round(r[name] if part is None else r[name][part],2) for r in rows]
    point = {}
    for side,name in (('Right','r'),('Left','l')):
        for j,bone in enumerate(('Arm','ForeArm')):
            point[side+bone] = column(name,j),.94
    knees = [99]*count
    for side,socket,j in (('Right',NEAR,1),('Left',FAR,2)):
        angles = []
        for i,r in enumerate(rows):
            high, (x,lean,up) = r['legs'][0], r['legs'][j]
            own = standing(high,socket,x,lean,up,KNEES[j-1])
            own = [r.get('aims',{}).get(side+bone,v) for bone,v in zip(('UpLeg','Leg','Foot'),own)]
            angles.append(own)
            knees[i] = min(knees[i],high+socket[1]+THIGH*sin(radians(own[0])))
        for i,bone in enumerate(('UpLeg','Leg','Foot')):
            point[side+bone] = [round(a[i],2) for a in angles],1
    spec = dict(source=takes or [(0,HIS,1),(total//2,HIS,1+min(24,total//4))], frames=times, strikes=strikes or [min(2,count-3)], kind=kind,
                blade=column('sword',0), weapon_yaw=column('sword',1), breathe=True, stance_yaw=column('open',0), chest_yaw=column('open',1),
                bend=dict(Spine=column('spine')), point=point, wind=[wind(f) for f in begins] if blown else 'calm',
                ground=['body' if k<KNEE or r.get('aims') else 'foot' for k,r in zip(knees,rows)],
                carry=[r['carry'] for r in rows], off_carry=[r['off_carry'] for r in rows], hands=[r['hands'] for r in rows])
    if any(column('neck')):
        # Half in the neck, and the skull aimed after it, or the gaze would level it again.
        spec['bend']['Neck'] = [n/2 for n in column('neck')]
        spec['point']['Head'] = [UPRIGHT-n for n in column('neck')],[int(n!=0) for n in column('neck')]
        spec.update(head='free',head_yaw=2)
    if 'hand' in spec['off_carry']:
        spec.update(off_blade=column('saya',0), off_yaw=column('saya',1))
    for name in ('bared','slide','near','off_near','roll','off_roll'):
        if any(column(name)):
            spec[name] = column(name)
    for name in ('left','right'):
        if any(r[name]!='fist' for r in rows):
            spec[name] = [r[name] for r in rows]
    if any(r['limb'] for r in rows):
        spec['limbs'] = [r['limb'] for r in rows]
    return {**spec, **fields}


HILT = ('RightHand',.5)
IN = dict(carry='back', off_carry='back', hands='draw')            # the sword in the scabbard, her hand closed on the grip
TWO = dict(carry='hand', off_carry='back', hands='both')
CUT = dict(carry='hand', off_carry='back', hands='draw')           # the sword out, her left hand still on the scabbard's mouth

OPEN = 7                                            # mm of steel over the mouth of the scabbard from the click on

# ---- the first phase -------------------------------------------------------------------------------------------------------------------------------
QUIET = pose(START, spine=IDLE['bend']['Spine'], hands='ready', right='loose')
CLOSED = (-14,-66)                                   # her right arm with the hand on the grip: the elbow up, so that the guard under it is seen
COIL = pose(START, **IN, r=CLOSED, legs=(41.5,foot(-21,-14),foot(18)), open=(28,8), spine=9)
SUNK = pose(START, **IN, r=CLOSED, legs=(33,foot(-23,-34),foot(24)), open=(24,2), spine=20)
WOUND = pose(START, **IN, r=CLOSED, legs=(39.5,foot(-24,-18),foot(15)), open=(12,-20), spine=0)                                 # for a cut upward: wound to the back, upright
FLAT_OUT = pose(START, carry='back', off_carry='hand', hands='draw', r=CLOSED, legs=(27.5,foot(-22,-54),foot(24)), open=(26,2), spine=38, l=(-58,-22), saya=(-179,14))   # for a cut along the deck
SINKING = pose(FLAT_OUT, legs=(37,foot(-20,-28),foot(20)), open=(38,16), spine=17, l=(-88,-32), saya=(-164,7))          # half way down to it, on the click
PUSHED = pose(COIL, legs=(45.5,foot(-17,-7),foot(16)), open=(38,24), spine=-1, bared=OPEN)                           # two frames after her stance, on the click
SPENT = pose(START, **CUT, legs=(37.5,foot(-25,-26),foot(27)), open=(2,-12), spine=9, r=(-62,-18), sword=(-30,0))
TURNED = pose(START, **CUT, legs=(43,foot(-19,-8),foot(21)), open=(30,20), spine=2, r=(-84,-4), sword=(-128,0))        # the point back at the scabbard's mouth
GOING = pose(START, **IN, legs=(46,foot(-16.5,-3),foot(17)), open=(42,32), spine=0, bared=15)                         # and in


def home(turned, end):
    """The way home of every draw: the point goes round under her hand to the mouth of the scabbard, the blade in, her hand off it."""
    return [(turned,TURNED), (turned+(end-turned)*.32,GOING,dict(ease='even')), (turned+(end-turned)*.74,pose(QUIET,hands='draw',right='fist')), (end,QUIET)]


CLIPS = {
    # Slow Hand. Her hand stays open over the grip while the front foot feels its way out, and nothing comes of it. Then it closes, and the guard clicks.
    'sayoSlowHand': art(72, [(42,45)], [
        (0,QUIET),
        hold(7,21,pose(QUIET,legs=(47.5,foot(-17,-3),foot(17)),spine=-9,open=(46,34))),
        (23.7,COIL,dict(ease='out')), (24,pose(COIL,bared=OPEN)),
        (38,pose(COIL,bared=OPEN,legs=(38.5,foot(-24,-24),foot(14)),spine=15,open=(26,0)),dict(ease='even')), (40,pose(COIL,bared=9,legs=(37,foot(-23,-26),foot(26,8,2)),spine=15,open=(12,-8))),
        (42,pose(COIL,**CUT,legs=(34.5,foot(-33,-40),foot(33)),open=(-12,-24),spine=11,r=(-24,2),sword=(2,4),bared=30)),
        (45,pose(COIL,**CUT,legs=(34,foot(-34,-42),foot(33)),open=(-16,-30),spine=12,r=(-18,2),sword=(10,-6))),
        hold(51,55,pose(SPENT,legs=(36,foot(-32,-36),foot(32)),open=(-6,-20),r=(-50,-12),sword=(-26,-4)),ease='out'),
        home(62,72)], [(35,42,.34),(54,68,-.28)], [3.,3.4]),
    # Overhead. Out of the end of Slow Hand, or straight up at a guard: both hands over her head, her heels off the deck, and all of her comes down with it.
    'sayo.overhead': art(60, [(24,28)], [
        (0,pose(START,**CUT,legs=(41,foot(-24,-20),foot(23)),open=(20,8),spine=4,r=(-34,4),sword=(14,0))),
        (5,pose(START,**TWO,legs=(47,foot(-18,-16),foot(18)),open=(26,30),spine=-6,near=4,r=(60,76),sword=(84,0)),dict(ease='even')),
        hold(10,20,pose(START,**TWO,legs=(52.6,foot(-12,-34),foot(14,-12)),open=(28,34),spine=-13,near=6,r=(104,116),sword=(128,0)),ease='out'),
        (22,pose(START,**TWO,legs=(48,foot(-16,-34),foot(21,6,3)),open=(16,22),spine=-10,near=6,r=(96,112),sword=(134,0))),
        (24,pose(START,**TWO,legs=(37,foot(-21,-38),foot(32)),open=(-10,-14),spine=16,r=(-4,2),sword=(16,6))),
        (26.5,pose(START,**TWO,legs=(33,foot(-22,-48),foot(33)),open=(-16,-22),spine=26,r=(-36,-24),sword=(-26,8))),
        hold(30,38,pose(START,**TWO,legs=(32,foot(-23,-52),foot(33)),open=(-16,-22),spine=29,r=(-46,-34),sword=(-34,8)),ease='out'),
        (39.5,pose(START,**{**TWO,'hands':'right'},legs=(32.6,foot(-23,-50),foot(33)),open=(-15,-20),spine=28,r=(-47,-34),l=(-42,-32),sword=(-36,8))),
        home(50,60)], [(16,24,.3),(42,56,-.24)], [3.,3.2], still=5, enter=False),
    # Half Fang. Low on the back heel with the sword under her, for a long time. Then up through him, the arm goes on over her head, and the same way down.
    'halfFang': art(84, [(35,38),(53,56)], [
        (0,QUIET),
        hold(9,16.6,SUNK,ease='out'), (17,pose(SUNK,bared=OPEN)), (27,pose(SUNK,bared=OPEN,legs=(31,foot(-24,-38),foot(24)),spine=25,open=(24,-4)),dict(ease='even')), (30,pose(SUNK,bared=OPEN,legs=(32,foot(-33,-50),foot(11)),spine=27,open=(22,-6)),dict(ease='in')),
        (32.5,pose(SUNK,bared=11,legs=(33.5,foot(4,-24,3),foot(-1,-6)),spine=24,open=(14,-8))),
        (35,pose(START,**CUT,legs=(36.5,foot(30),foot(-20,-30)),open=(-12,-22),spine=12,r=(-22,6),roll=180,sword=(6,4))),
        (37,pose(START,**CUT,legs=(39,foot(29),foot(-22,-34)),open=(-10,-22),spine=5,r=(2,34),roll=180,sword=(38,-6))),
        hold(44,49,pose(START,**CUT,legs=(41.5,foot(26),foot(-20,-32)),open=(6,14),spine=-10,near=6,r=(110,118),l=(-96,-20),sword=(126,-10)),ease='out'),
        (53,pose(START,**CUT,legs=(37.5,foot(30),foot(-26,-40)),open=(-14,-28),spine=13,r=(4,12),sword=(18,2))),
        (55,pose(START,**CUT,legs=(35,foot(33),foot(-28,-44)),open=(-18,-34),spine=19,r=(-22,-8),sword=(-12,8))),
        hold(62,66,pose(SPENT,legs=(36,foot(31),foot(-26,-36)),open=(-10,-24),spine=16,r=(-52,-22),sword=(-34,6)),ease='out'),
        (74,pose(TURNED,legs=(43,foot(12,0,2),foot(-6,-10)))), (77.5,pose(GOING,legs=(46,foot(-4,-6,2.5),foot(7))),dict(ease='even')),
        (81,pose(QUIET,hands='draw',right='fist')), (84,QUIET)], [(27,35,.95),(47,53,.22),(67,80,-.2)], [2.92,3.,3.2]),
    # Dash Cut. Her head goes first, the feet after it, and the sword is still in the scabbard when she is nearly there.
    'sayo.dashCut': art(58, [(26,29)], [
        (0,QUIET),
        hold(6,7.8,pose(COIL,spine=16,legs=(39,foot(-24,-24),foot(20)))),
        (7.9,pose(COIL,spine=17,legs=(39,foot(-24,-24),foot(20)))), (8,pose(COIL,bared=OPEN,spine=17,legs=(39,foot(-24,-24),foot(20)))), (10,pose(COIL,bared=OPEN,spine=22,legs=(36,foot(-26,-34),foot(22)),open=(24,2))), (13,pose(COIL,bared=OPEN,spine=30,legs=(33.5,foot(-27,-42),foot(20)),open=(20,0))),
        (18,pose(COIL,bared=OPEN,spine=36,legs=(33,foot(-15,-52,2.5),foot(-1)),open=(16,-2)),dict(ease='even')),
        (22.5,pose(COIL,bared=10,spine=33,legs=(32.5,foot(27,4,1.8),foot(-23,-34)),open=(8,-10)),dict(ease='even')),
        (26,pose(START,**CUT,legs=(30.5,foot(35),foot(-37,-52)),open=(-18,-32),spine=19,r=(-24,0),sword=(-2,4),bared=30)),
        (28,pose(START,**CUT,legs=(30,foot(35.5),foot(-38,-54)),open=(-22,-38),spine=18,r=(-16,4),sword=(8,-6))),
        hold(35,40,pose(START,**{**CUT,'hands':'right'},legs=(31,foot(36),foot(-36,-50)),open=(-20,-36),spine=15,r=(-10,16),l=(-128,-150),sword=(26,-14)),ease='out'),
        (47,pose(TURNED,legs=(41,foot(22),foot(-16,-20)))), (51,pose(GOING,legs=(45,foot(2,-6,3),foot(4))),dict(ease='even')),
        (55,pose(QUIET,hands='draw',right='fist')), (58,QUIET)], [(13,26,1.4)], [2.,3.2], gust=.7),
    # Pocket Cuts. The hilt goes up under his chin, sword and scabbard as one; back to the hip, the click, and the shortest draw she has.
    'sayo.pocketCuts': art(68, [(19,22),(37,40)], [
        (0,QUIET),
        hold(7,14,pose(START,**{**IN,'off_carry':'hand','limb':HILT},legs=(39,foot(-20,-16),foot(18)),open=(40,30),spine=14,l=(-150,-62),r=(-6,-86),saya=(-160,14)),ease='out'),
        (16.5,pose(START,**{**IN,'off_carry':'hand','limb':HILT},legs=(37,foot(-22,-24),foot(24)),open=(30,22),spine=16,l=(-146,-50),r=(-4,-84),saya=(-156,12))),
        (19,pose(START,**{**IN,'off_carry':'hand','limb':HILT},legs=(44,foot(-22,-22),foot(25)),open=(6,0),spine=2,l=(-76,26),r=(-38,41),bared=OPEN,saya=(-122,6))),
        (21,pose(START,**{**IN,'off_carry':'hand','limb':HILT},legs=(47,foot(-21,-26),foot(24)),open=(0,-4),spine=-5,l=(-58,48),r=(-18,60),bared=OPEN,saya=(-112,4))),
        (23,pose(COIL,legs=(43,foot(-21,-18),foot(23)),spine=2,open=(14,4),bared=OPEN)), (28,pose(COIL,bared=OPEN,legs=(41,foot(-20,-10),foot(22)))), (33,pose(COIL,bared=OPEN,legs=(39,foot(-21,-16),foot(22)),spine=13,open=(24,2)),dict(ease='even')),
        (37,pose(START,**CUT,legs=(36,foot(-27,-32),foot(27)),open=(2,-6),spine=19,r=(-92,30),sword=(-24,8),bared=30)),
        (39,pose(START,**CUT,legs=(36,foot(-28,-34),foot(27)),open=(-8,-22),spine=20,r=(-66,40),sword=(30,-10))),
        (43,pose(START,**CUT,legs=(39.5,foot(-29,-34),foot(24)),open=(-16,-31),spine=9,r=(-44,0),sword=(-10,0))),
        hold(47,50,pose(SPENT,legs=(38,foot(-27,-28),foot(26)),open=(-6,-20),r=(-58,-12),sword=(-24,0)),ease='out'),
        home(58,68)], [(10,18,.28),(30,36,.1),(50,64,-.24)], [3.2,3.,3.2]),
    # Rising Cut. Folded over the sword, and then straight up out of it, over her own head, until she stands on her toes.
    'sayo.risingCut': art(56, [(20,25)], [
        (0,QUIET),
        (2,pose(PUSHED,open=(30,10),neck=-4),dict(ease='even')), (6,pose(WOUND,bared=OPEN,neck=-9),dict(ease='out')), (14,pose(WOUND,bared=OPEN,neck=-14,legs=(37,foot(-26,-26),foot(16)),spine=-3,open=(8,-26)),dict(ease='even')), (17,pose(WOUND,bared=11,neck=-14,legs=(38,foot(-26,-30),foot(18)),spine=-3,open=(10,-18))),
        (20,pose(START,**CUT,legs=(42,foot(-24,-30),foot(22)),open=(0,-8),spine=2,r=(4,32),roll=180,sword=(40,4),bared=30)),
        (23,pose(START,**CUT,legs=(52.5,foot(-13,-44),foot(13,-20)),open=(6,6),neck=-10,spine=-7,r=(50,72),near=6,roll=180,sword=(62,2))),
        hold(30,36,pose(START,**CUT,legs=(56,foot(-8,-52),foot(10,-32)),open=(12,16),neck=-12,spine=-14,near=6,r=(110,104),sword=(102,0)),ease='out'),
        (45,pose(TURNED,legs=(45,foot(-17,-10),foot(18)))), (49,GOING,dict(ease='even')), (53,pose(QUIET,hands='draw',right='fist')), (56,QUIET)], [(14,20,.22),(38,52,-.22)], [2.,3.1]),
    # Mist Sweep. Under a standing guard: down on the back knee as she comes, and the draw goes along the deck.
    'sayo.mistSweep': art(56, [(22,26)], [
        (0,QUIET),
        (3.9,SINKING,dict(ease='even')), (4,pose(SINKING,bared=OPEN)), (8.5,pose(FLAT_OUT,bared=OPEN),dict(ease='out')), (12,pose(FLAT_OUT,bared=OPEN,legs=(25,foot(-22,-62),foot(25)),spine=43,open=(24,-2)),dict(ease='even')),
        (16,pose(FLAT_OUT,bared=OPEN,legs=(28,foot(-6,-42,2),foot(13,-3)),spine=42,open=(18,-6)),dict(ease='even')), (19,pose(FLAT_OUT,bared=11,legs=(28,foot(28,4,1.5),foot(1,-22)),spine=40,open=(6,-14)),dict(ease='even')),
        (22,pose(START,**CUT,legs=(23.5,foot(35),foot(-24,-62)),open=(-20,-38),spine=36,r=(-68,-44),sword=(-8,8),bared=30)),
        (24.5,pose(START,**CUT,legs=(23,foot(36),foot(-26,-64)),open=(-26,-46),spine=36,r=(-64,-40),sword=(-6,-8))),
        hold(31,37,pose(START,**{**CUT,'hands':'right'},legs=(24,foot(35),foot(-25,-62)),open=(-26,-46),spine=30,r=(-30,-8),l=(-140,-160),sword=(4,-22)),ease='out'),
        (46,pose(TURNED,legs=(39,foot(22),foot(-14,-24)),spine=10)), (49.5,pose(GOING,legs=(44,foot(2,-6,3),foot(4))),dict(ease='even')), (53,pose(QUIET,hands='draw',right='fist')), (56,QUIET)], [(13,22,.85),(38,52,-.18)], [2.,3.1], kind='low'),
    # Hilt Check. Sword and scabbard are one stick in both her hands, and the grip of it goes into his chest with her hips behind it.
    'sayo.hiltCheck': art(52, [(20,24)], [
        (0,QUIET),
        hold(7,16,pose(START,**{**IN,'off_carry':'hand'},legs=(39.5,foot(-25,-20),foot(17)),open=(52,56),spine=0,l=(-186,-70),r=(12,-77),saya=(-176,8)),ease='out'),
        (18,pose(START,**{**IN,'off_carry':'hand'},legs=(38,foot(-27,-30),foot(26,8,3)),open=(42,42),spine=4,l=(-184,-62),r=(10,-72),saya=(-176,8))),
        (20,pose(START,**{**IN,'off_carry':'hand'},legs=(37,foot(-34,-40),foot(32)),open=(2,-10),spine=12,l=(-58,16),r=(-16,-8),saya=(-178,4),limb=HILT)),
        (23,pose(START,**{**IN,'off_carry':'hand'},legs=(36,foot(-36,-44),foot(33)),open=(-8,-20),spine=13,l=(-32,18),r=(-8,-2),saya=(-179,4),limb=HILT)),
        hold(30,33,pose(START,**{**IN,'off_carry':'hand'},legs=(37,foot(-35,-40),foot(33)),open=(-4,-14),spine=14,l=(-60,14),r=(-24,-6),saya=(-177,4)),ease='out'),
        (43,pose(COIL,legs=(45,foot(-18,-6),foot(18)),open=(40,28),spine=0)), (52,QUIET)], [(13,20,.35),(33,47,-.25)], [3.,3.2], kind='palm', limb=HILT, moves=['sayo.gripStrike']),
    # Kaeshi. The guard has thrown his blow off. No pause: the click is already in it, and the cut goes past him and stays there, one arm long and one arm back.
    'sayo.kaeshi': art(54, [(20,23)], [
        (0,QUIET),
        (2,PUSHED,dict(ease='even')), (6,pose(COIL,bared=OPEN),dict(ease='out')), (14,pose(COIL,bared=OPEN,legs=(37,foot(-24,-26),foot(16)),spine=18,open=(34,8)),dict(ease='even')), (17,pose(COIL,bared=11,legs=(36,foot(-28,-34),foot(26,8,3)),spine=17,open=(16,-4))),
        (20,pose(START,**CUT,legs=(33,foot(-38,-48),foot(35)),open=(-16,-32),spine=13,r=(-18,4),sword=(6,4),bared=30)),
        (22,pose(START,**CUT,legs=(32.5,foot(-39,-50),foot(35)),open=(-22,-40),spine=12,r=(-10,8),sword=(16,-8))),
        hold(28,36,pose(START,**{**CUT,'hands':'right'},legs=(32.5,foot(-39,-50),foot(35)),open=(-24,-42),spine=8,r=(-2,16),l=(-160,-172),sword=(24,-18)),ease='out'),
        home(44,54)], [(13,20,.45),(36,50,-.28)], [2.,3.2], gust=.5, enter=False),
}

# ---- the second phase ------------------------------------------------------------------------------------------------------------------------------
# The sword over her head and the scabbard reversed in her left hand. An arm or a weapon that has gone right round keeps counting: 390 is 30 again.
ARMED = dict(carry='hand', off_carry='hand', hands='right')
SECOND = pose(START, **ARMED, near=6, legs=(45.9,foot(-22),foot(23)), spine=1, r=UP, l=FORE, sword=(HIGH,TURN), saya=(LOW,OUT))
TAPPED = pose(SECOND, legs=(43.5,foot(-24,-6),foot(22)), spine=-3, open=(54,48), r=(136,66), sword=(38,0), l=(-6,30), saya=(118,0))      # the scabbard laid on the back of the blade
BUTTED = pose(SECOND, legs=(41,foot(-26,-16),foot(19)), spine=2, open=(44,30), l=(-126,22), saya=(9,0))                                    # the scabbard drawn back at her ribs, its end ahead
LAID = pose(SECOND, legs=(31,foot(-25,-38),foot(24)), spine=21, open=(46,20), r=(204,84), sword=(152,0), l=(-128,-150), saya=(214,0))      # low, the scabbard behind her
CRANE = pose(SECOND, legs=(52.8,foot(-4,-2),foot(13,-34,15)), spine=-11, open=(38,40), r=(96,114), sword=(118,0), l=(76,112), saya=(144,0))   # on one leg, sword and scabbard over her


def ready(end, sword=0, saya=0, right=0, left=0, round_her=0):
    """Second Hand again, after so many whole turns of each weapon and each arm (one number, or one for the upper arm and one for the forearm). Her sword arm
    goes home along her ribs, elbow first: straight up it would pass over her face. The scabbard goes round her far hip, out of sight behind the coat."""
    turned = lambda arm, by: tuple(a+360*t for a,t in zip(arm,by if isinstance(by,tuple) else (by,by)))
    return end, pose(SECOND,sword=(HIGH+360*sword,TURN),saya=(LOW+360*saya,OUT+360*round_her),r=turned(UP,right),l=turned(FORE,left))


CLIPS.update({
    # Whole Fang. The scabbard at his shins, the sword up through his belly, the scabbard at his temple. Then she stands on one leg over him and waits.
    'sayo.wholeFang': art(124, [(22,25),(40,43),(58,61),(88,92)], [
        (0,SECOND), (4,TAPPED,dict(ease='out')), hold(11.5,13,LAID), (17,pose(LAID,legs=(30.6,foot(-33,-46),foot(16)),spine=23,open=(47,26))),
        (19.5,pose(LAID,legs=(31,foot(-28,-42),foot(28,8,3)),spine=25,open=(48,34))),
        (22,pose(LAID,legs=(28.5,foot(-37,-52),foot(34)),spine=31,open=(52,68),l=(-58,-40),saya=(336,0))),
        (24.5,pose(LAID,legs=(28.5,foot(-37,-52),foot(34)),spine=31,open=(54,76),l=(-46,-34),saya=(346,8))),
        hold(33,36,pose(LAID,legs=(34,foot(-34,-42),foot(32)),spine=17,open=(48,46),r=(232,218),roll=180,sword=(214,0),l=(-138,-164),saya=(334,-172)),ease='out'),
        (40,pose(LAID,legs=(38,foot(-36,-42),foot(31)),spine=13,open=(-6,-18),r=(322,350),roll=180,sword=(364,0),l=(-150,-170),saya=(332,-176))),
        (42.5,pose(LAID,legs=(41,foot(-35,-42),foot(30)),spine=3,open=(-10,-24),r=(356,384),roll=180,sword=(396,0),l=(-146,-176),saya=(338,-178))),
        hold(50,54,pose(LAID,legs=(43.5,foot(-33,-34),foot(28)),spine=2,open=(0,-16),r=(464,476),sword=(482,0),l=(-62,-210),saya=(372,-192)),ease='out'),
        (58,pose(LAID,legs=(39.5,foot(-38,-42),foot(33)),spine=9,open=(52,68),r=(498,430),sword=(486,0),l=(-4,-356),saya=(368,-360))),
        (60.5,pose(LAID,legs=(38.5,foot(-39,-44),foot(33)),spine=11,open=(58,80),r=(500,428),sword=(488,0),l=(-10,-362),saya=(358,-382))),
        (69,pose(SECOND,legs=(46.5,foot(-17,-14),foot(28)),spine=-6,open=(40,40),r=(466,456),sword=(454,0),l=(34,-288),saya=(478,-360)),dict(ease='out')),
        (70.5,pose(SECOND,legs=(46.5,foot(-17,-14),foot(28)),spine=-6,open=(40,40),r=(466,456),sword=(454,0),l=(42,-278),saya=(500,-360))),
        hold(76,83,pose(SECOND,legs=(47.5,foot(-18,-22),foot(26)),spine=-9,open=(36,38),r=(468,460),sword=(458,0),l=(-16,-312),saya=(450,-360))), (84.5,pose(SECOND,legs=(46.4,foot(-20,-25),foot(28,2,1)),spine=-9,open=(30,32),r=(467,465),sword=(468,0),l=(6,-292),saya=(450,-540))),
        (86,pose(SECOND,legs=(45,foot(-24,-30),foot(31,6,4)),spine=-8,open=(22,24),r=(466,472),sword=(480,0),l=(30,-270),saya=(420,-540))),
        (88,pose(SECOND,legs=(37,foot(-31,-40),foot(33)),spine=17,open=(-14,-26),r=(356,362),sword=(380,4),l=(164,-184),saya=(380,-540))),
        (90.5,pose(SECOND,legs=(31.5,foot(-35,-48),foot(34)),spine=29,open=(-20,-36),r=(322,334),sword=(332,8),l=(170,-194),saya=(388,-540))),
        hold(95,101,pose(SECOND,legs=(30.5,foot(-35,-50),foot(34)),spine=32,open=(-20,-36),r=(312,324),sword=(325,8),l=(170,-198),saya=(392,-540)),ease='out'),
        (113,pose(SECOND,legs=(41,foot(-28,-22),foot(28)),spine=8,open=(26,14),r=(236,372),sword=(376,4),l=(236,-104),saya=(336,-454))), ready(124,1,1,(0,1),(1,0),-1)], [(13,22,.5),(32,39,.16),(50,57,.16),(78,87,.26),(104,119,-.3)],
        [2.75,3.,3.,3.,3.2], blow='both', stance='second'),
    # Counter Stance. The scabbard stands upright between them for him to strike at, the sword drawn back behind her ear. She does not move. Then she lets both down.
    'counterStance': art(68, [], [
        (0,SECOND),
        hold(8,40,pose(SECOND,legs=(42.5,foot(-27,-8),foot(20)),spine=-4,open=(60,56),r=(168,96),sword=(158,0),l=(-24,8),saya=(86,0)),ease='out'),
        hold(52,56,pose(SECOND,legs=(43,foot(-24,-2),foot(22)),spine=11,open=(44,34),r=(258,318),sword=(338,0),l=(-84,-40),saya=(-38,0))),
        ready(68,1,0,(0,1))], (), [3.4], kind='none', blow='off', enter=True, settle=True, stance='second', still=6),
    # Second Kaeshi. The scabbard has turned his blow up and away, and the sword was already over her head.
    'sayo.secondKaeshi': art(56, [(20,23)], [
        (0,pose(SECOND,legs=(42.5,foot(-27,-8),foot(20)),spine=-4,open=(60,56),r=(168,96),sword=(158,0),l=(-24,8),saya=(94,-180))),
        (3,pose(SECOND,legs=(44,foot(-26,-10),foot(21)),spine=3,open=(48,60),r=(140,104),sword=(140,0),l=(6,30),saya=(118,-180)),dict(ease='out')),
        hold(8,14,pose(SECOND,legs=(46,foot(-23,-20),foot(19)),spine=-9,open=(44,52),r=(112,116),sword=(128,0),l=(14,58),saya=(76,-180)),ease='out'),
        (17.5,pose(SECOND,legs=(42,foot(-29,-32),foot(28,8,4)),spine=-7,open=(24,30),r=(106,116),sword=(136,0),l=(0,60),saya=(64,-180))),
        (20,pose(SECOND,legs=(36,foot(-38,-46),foot(34)),spine=14,open=(-14,-28),r=(0,4),sword=(20,4),l=(-172,-150),saya=(8,-180))),
        (22,pose(SECOND,legs=(33.5,foot(-40,-50),foot(35)),spine=20,open=(-20,-38),r=(-26,-14),sword=(-12,6),l=(-176,-172),saya=(20,-180))),
        hold(29,36,pose(SECOND,legs=(33,foot(-40,-50),foot(35)),spine=21,open=(-20,-38),r=(-40,-26),sword=(-28,6),l=(-176,-178),saya=(26,-180)),ease='out'),
        (47,pose(SECOND,legs=(42,foot(-28,-16),foot(28)),spine=6,open=(28,18),r=(-126,12),sword=(16,4),l=(-126,-104),saya=(-22,-96))), ready(56,0,0,(-1,0))], [(13,20,.4),(38,52,-.28)],
        [2.9,3.3], enter=False, stance='second'),
    # Quiet Pierce. Sword and scabbard lie along one line at the height of his heart, and for a breath that line is all there is of her. Then she is at the end of it.
    'sayo.quietPierce': art(66, [(26,31)], [
        (0,SECOND),
        (8,pose(SECOND,legs=(42,foot(-28,-14),foot(19)),spine=-3,open=(62,60),r=(176,-62),sword=(4,0),l=(-58,16),saya=(4,0)),dict(ease='out')),
        hold(11,18,pose(SECOND,legs=(40,foot(-30,-20),foot(19)),spine=-6,open=(64,66),r=(174,-66),sword=(3,0),l=(-60,16),saya=(3,0))),
        (22,pose(SECOND,legs=(35,foot(13,-6,3),foot(-8,-12)),spine=10,open=(44,36),r=(178,-60),sword=(2,0),l=(-66,10),saya=(2,0)),dict(ease='in')),
        (26,pose(SECOND,legs=(32.5,foot(34),foot(-34,-42)),spine=17,open=(-18,-34),r=(-16,-2),sword=(1,0),l=(-184,-176),saya=(2,-180))),
        (29,pose(SECOND,legs=(31.5,foot(34.5),foot(-40,-46)),spine=17,open=(-26,-46),r=(-9,-1),sword=(0,0),l=(-184,-180),saya=(2,-180),slide=1.5)),
        hold(35,42,pose(SECOND,legs=(31.5,foot(34.5),foot(-40,-46)),spine=16,open=(-26,-46),r=(-12,-3),sword=(-3,0),l=(-182,-176),saya=(0,-180)),ease='out'),
        (54,pose(SECOND,legs=(42,foot(12,-4,3),foot(-6,-10)),spine=6,open=(20,8),r=(-112,8),sword=(12,2),l=(-130,-108),saya=(-14,-106))),
        (60,pose(SECOND,legs=(45,foot(-16,-8),foot(20)),r=(-172,38),sword=(24,4),l=(-86,-46),saya=(-42,-42),open=(44,34))), ready(66,0,0,(-1,0))], [(17,27,1.35),(46,60,-.2)],
        [2.9,3.2], kind='thrust', gust=.7, stance='second'),
    # Both Hands. The end of the scabbard into his ribs, the pommel at his jaw, and both of them crossing on their way out.
    'sayo.bothHands': art(90, [(20,23),(38,41),(56,60)], [
        (0,SECOND), hold(6,13,BUTTED,ease='out'), (17.5,pose(BUTTED,legs=(39,foot(-29,-26),foot(26,8,2)),spine=6,open=(40,14))),
        (20,pose(BUTTED,legs=(37.5,foot(-33,-36),foot(30)),spine=8,open=(52,70),l=(-86,14),saya=(4,0))),
        (22.5,pose(BUTTED,legs=(37,foot(-34,-38),foot(30)),spine=10,open=(54,78),l=(-76,14),saya=(3,0))),
        hold(29,32,pose(SECOND,legs=(42,foot(-30,-24),foot(27)),spine=-7,open=(58,66),r=(196,66),sword=(150,8),l=(-148,-122),saya=(-10,-150),limb=HILT),ease='out'),
        (38,pose(SECOND,legs=(41,foot(-34,-34),foot(28)),spine=5,open=(-4,-16),r=(330,26),sword=(172,42),l=(-168,-170),saya=(-14,-180),limb=HILT)),
        (40.5,pose(SECOND,legs=(40.5,foot(-35,-38),foot(28)),spine=8,open=(-12,-26),r=(346,20),sword=(174,44),l=(-170,-168),saya=(-16,-180),limb=HILT)),
        (43,pose(SECOND,legs=(41,foot(-34,-36),foot(28)),spine=4,open=(-4,-12),r=(326,34),sword=(162,26),l=(-160,-166),saya=(-22,-180))),
        hold(48,52,pose(SECOND,legs=(38,foot(-33,-32),foot(28)),spine=12,open=(30,16),r=(196,92),sword=(140,0),l=(-138,-168),saya=(-34,-180))),
        (56,pose(SECOND,legs=(36,foot(-37,-42),foot(33)),spine=14,open=(4,-2),r=(336,-4),sword=(8,4),l=(-64,-20),saya=(14,0))),
        (58.5,pose(SECOND,legs=(34.5,foot(-38,-46),foot(34)),spine=14,open=(8,10),r=(308,-26),sword=(-20,8),l=(-10,28),saya=(44,0))),
        hold(65,71,pose(SECOND,legs=(34.5,foot(-38,-46),foot(34)),spine=12,open=(10,14),r=(298,-36),sword=(-30,8),l=(4,44),saya=(56,0)),ease='out'),
        (81,pose(SECOND,legs=(43,foot(-27,-12),foot(27)),spine=4,open=(40,30),r=(236,14),sword=(12,4),l=(-24,16),saya=(-20,0))), ready(90)], [(10,18,.22),(28,36,.12),(48,55,.14),(70,85,-.36)],
        [2.9,2.7,2.7,3.2], blow='both', stance='second'),
    # Hook and Fall. The scabbard goes in behind his knee and comes back with it. By the time he is down the sword is over his head.
    'sayo.hookAndFall': art(80, [(20,23),(45,49)], [
        (0,SECOND), (3,TAPPED,dict(ease='out')), hold(11,14,pose(LAID,l=(-140,-172),saya=(222,0),r=(150,72),sword=(132,0))),
        (17.5,pose(LAID,legs=(31,foot(-28,-42),foot(28,8,3)),spine=26,open=(48,36),l=(-134,-160),saya=(228,0),r=(150,74),sword=(134,0))),
        (20,pose(LAID,legs=(28,foot(-36,-50),foot(33)),spine=33,open=(54,74),l=(-74,-46),off_near=9,saya=(336,0),r=(152,78),sword=(138,0))),
        (22.5,pose(LAID,legs=(29,foot(-34,-48),foot(33)),spine=29,open=(50,60),l=(-104,-42),off_near=12,saya=(342,-4),r=(152,78),sword=(138,0))),
        (24.4,pose(LAID,legs=(30.5,foot(-32,-44),foot(33)),spine=23,open=(48,52),l=(-104,-36),off_near=13,saya=(344,-6),r=(150,78),sword=(134,0))),
        (27,pose(SECOND,legs=(36,foot(-28,-34),foot(31)),spine=9,open=(50,54),r=(126,84),sword=(112,0),l=(20,70),saya=(464,0)),dict(ease='out')),
        hold(34,40,pose(SECOND,legs=(38,foot(-27,-34),foot(28)),spine=10,open=(44,50),r=(134,92),sword=(158,0),l=(-56,-24),saya=(318,0))),
        (42.5,pose(SECOND,legs=(40,foot(-26,-36),foot(30,8,4)),spine=0,open=(30,34),r=(122,100),sword=(150,0),l=(-72,-48),saya=(320,-24))),
        (45,pose(SECOND,legs=(36,foot(-32,-42),foot(33)),spine=19,open=(-14,-26),r=(-12,-6),sword=(11,4),l=(-140,-160),saya=(334,-150))),
        (47.5,pose(SECOND,legs=(29,foot(-26,-62),foot(33)),spine=30,open=(-18,-34),r=(-38,-26),sword=(-28,8),l=(-164,-176),saya=(354,-180))),
        hold(52,58,pose(SECOND,legs=(27.5,foot(-25,-66),foot(33)),spine=31,open=(-18,-34),r=(-50,-36),sword=(-36,8),l=(-166,-184),saya=(364,-180)),ease='out'),
        (70,pose(SECOND,legs=(41,foot(-27,-20),foot(28)),spine=8,open=(26,14),r=(-124,10),sword=(14,4),l=(-128,-104),saya=(337,-98))), ready(80,0,1,(-1,0))], [(12,20,.34),(36,45,.18),(60,75,-.32)],
        [2.9,2.6,3.2], blow='both', stance='second'),
    # Falling Moon. Both of them go up together, slowly, and she stands on one leg under them. The tap may come whenever it likes.
    'sayo.fallingMoon': art(82, [(42,46)], [
        (0,SECOND), (4,pose(SECOND,legs=(43,foot(-22,-6),foot(23)),spine=5,open=(48,42),r=(132,74),sword=(52,0),l=(-14,18),saya=(0,0)),dict(ease='even')),
        (9,pose(SECOND,legs=(46.5,foot(-5,-8),foot(22)),spine=-3,open=(42,42),r=(112,94),sword=(86,0),l=(46,80),saya=(76,0)),dict(ease='even')),
        (14,pose(CRANE,sword=(98,0),saya=(100,0),l=(74,98),r=(104,106),spine=-7,legs=(51.6,foot(-4),foot(14,-26,10)))),
        (23,pose(CRANE,sword=(106,0),saya=(109,0),l=(82,105),r=(106,111),spine=-12,legs=(53.2,foot(-4,-9),foot(13,-36,16))),dict(ease='even')),
        (24.5,pose(CRANE,sword=(106,0),saya=(122,0),l=(80,114),r=(106,111),spine=-12,legs=(53.2,foot(-4,-9),foot(13,-36,16)))), (27,pose(CRANE,sword=(111,0),saya=(113,0),l=(85,108),r=(107,113),spine=-13,legs=(53.5,foot(-4,-11),foot(13.5,-37,17)))),
        hold(29,30.5,pose(CRANE,sword=(116,0),saya=(118,0),l=(88,112),r=(108,115),spine=-15,legs=(53.8,foot(-4,-12),foot(14,-38,18)))),
        (35,pose(CRANE,sword=(119,0),saya=(121,0),l=(87,112),r=(108,115),spine=-14,legs=(53.4,foot(-12,-16),foot(17,-26,15)),open=(32,36)),dict(ease='even')),
        (39.5,pose(CRANE,legs=(47,foot(-20,-32),foot(27,8,9)),spine=-8,sword=(122,0),saya=(124,0),l=(86,112),r=(107,115),open=(24,26))),
        (42,pose(SECOND,legs=(35.5,foot(-32,-40),foot(34)),spine=20,open=(6,4),r=(-4,0),sword=(20,4),l=(-10,-6),saya=(26,0))),
        (44.5,pose(SECOND,legs=(27.5,foot(-25,-64),foot(34)),spine=35,open=(2,0),r=(-46,-32),sword=(-32,6),l=(-50,-36),saya=(-28,0))),
        hold(48,58,pose(SECOND,legs=(26,foot(-25,-66),foot(34)),spine=39,open=(2,0),r=(-54,-40),sword=(-38,6),l=(-58,-44),saya=(-34,0)),ease='out'),
        (71,pose(SECOND,legs=(41,foot(-27,-18),foot(28)),spine=9,open=(36,28),r=(-124,10),sword=(10,4),l=(-50,-18),saya=(-46,0))), ready(82,0,0,(-1,0))], [(30,42,.55),(62,77,-.25)],
        [2.8,3.3], blow='both', stance='second'),
    # Moonrise. The scabbard lifts him, and the sword goes up past it.
    'sayo.moonrise': art(58, [(20,25)], [
        (0,SECOND), (4,pose(TAPPED,legs=(37,foot(-24,-24),foot(23)),spine=10),dict(ease='out')),
        hold(11,14,pose(SECOND,legs=(29,foot(-24,-44),foot(23)),spine=29,neck=-14,open=(34,8),r=(222,214),roll=180,sword=(226,0),l=(-116,-126),saya=(-114,0))),
        (17.5,pose(SECOND,legs=(29.5,foot(-25,-44),foot(26,6,2)),spine=28,neck=-14,open=(26,2),r=(226,218),roll=180,sword=(230,0),l=(-112,-122),saya=(-110,0))),
        (20,pose(SECOND,legs=(41,foot(-26,-36),foot(25)),spine=4,open=(6,2),r=(352,384),roll=180,sword=(396,0),l=(-6,30),saya=(50,0))),
        (23,pose(SECOND,legs=(52.5,foot(-13,-46),foot(13,-20)),neck=-10,spine=-8,open=(12,14),r=(412,434),roll=180,sword=(414,0),l=(44,66),saya=(84,0))),
        hold(30,36,pose(SECOND,legs=(56.5,foot(-8,-56),foot(10,-34)),neck=-12,spine=-16,open=(18,24),r=(466,460),sword=(424,0),l=(60,84),saya=(120,0)),ease='out'),
        (48,pose(SECOND,legs=(46,foot(-20,-12),foot(21)),spine=-2,open=(40,34),r=(486,430),sword=(410,2),l=(10,40),saya=(20,0))), ready(58,1,0,1)], [(13,20,.24),(38,52,-.24)],
        [2.9,3.2], blow='both', stance='second'),
    # Scabbard Check. All of her behind the end of it.
    'sayo.scabbardCheck': art(54, [(20,24)], [
        (0,SECOND), hold(7,15,pose(BUTTED,near=11,legs=(38.5,foot(-28,-24),foot(17)),spine=4,open=(44,26),l=(-136,20)),ease='out'),
        (17.5,pose(BUTTED,near=12,legs=(37,foot(-31,-34),foot(28,8,3)),spine=7,open=(44,30),l=(-140,22))),
        (20,pose(BUTTED,near=12,legs=(35,foot(-37,-44),foot(33)),spine=12,open=(56,78),l=(-76,8),saya=(1,0))),
        (22.5,pose(BUTTED,near=12,legs=(34,foot(-39,-48),foot(34)),spine=15,open=(60,88),l=(-64,6),saya=(0,0))),
        hold(29,34,pose(BUTTED,near=12,legs=(34.5,foot(-38,-46),foot(34)),spine=12,open=(58,84),l=(-68,7),saya=(1,0)),ease='out'),
        (46,pose(SECOND,near=11,legs=(43.5,foot(-25,-8),foot(25)),spine=3,l=(-70,-10),saya=(-36,0))), ready(54)], [(13,20,.35),(33,48,-.25)],
        [2.9,3.2], kind='palm', blow='off', stance='second', moves=['sayo.buttStrike']),
    # The phase change. She stands up out of it with her hands off the sword, goes down into the draw she always makes, and on the count it goes up and not out.
    # It stays there. The other hand takes the scabbard out of the sash, brings it round and up ahead of her, and lays it on the sword: that is the sound from now on.
    'sayo.secondHand': art(104, [], [
        (0,QUIET), (4,pose(QUIET,hands='right',left='loose',r=(-62,-3))),
        hold(12,15,pose(QUIET,legs=(52.6,foot(-6),foot(8)),spine=-14,neck=-4,open=(54,48),hands='right',left='loose',r=(-62,-36),l=(-84,-44)),ease='even'),
        (18,pose(QUIET,legs=(48,foot(-14,-3),foot(11)),spine=-6,open=(46,34),hands='draw',right='fist')),
        (21.9,COIL), (22,pose(COIL,bared=OPEN)), hold(27,34,pose(COIL,bared=OPEN,legs=(37,foot(-23,-26),foot(20)),spine=17,open=(28,4))),
        (37.5,pose(COIL,bared=11,legs=(39,foot(-22,-26),foot(19)),spine=13,open=(30,10))),
        (40,pose(START,**CUT,legs=(49,foot(-14,-30),foot(12,-8)),open=(34,34),spine=-8,r=(64,84),roll=180,sword=(74,0),bared=30)),
        (42.5,pose(START,**CUT,legs=(56.2,foot(-7,-46),foot(9,-30)),neck=-14,open=(40,46),spine=-15,r=(106,94),near=6,roll=120,sword=(94,0))),
        hold(48,56,pose(START,**CUT,legs=(52.9,foot(-6,-2),foot(9)),neck=-18,open=(46,50),spine=-14,near=6,r=(105,93),sword=(90,0)),ease='out'),
        (58,pose(START,**{**CUT,'off_carry':'hand'},legs=(52.6,foot(-7,-2),foot(9)),neck=-14,open=(46,50),spine=-13,near=6,r=(105,93),sword=(90,0),saya=(-145,30),l=MOUTH)),
        (63,pose(SECOND,legs=(51.6,foot(-10,-3),foot(11)),neck=-4,open=(46,50),spine=-11,r=(104,94),sword=(90,0),l=(-58,0),saya=(-122,16)),dict(ease='even')),
        (68,pose(SECOND,legs=(49.5,foot(-14,-1),foot(13)),open=(47,50),spine=-10,r=(102,92),sword=(89,0),l=(-42,-2),saya=(-52,0)),dict(ease='even')),
        (72,pose(SECOND,legs=(49,foot(-15),foot(14)),open=(48,50),spine=-9,r=(100,90),sword=(88,0),l=(-34,6),saya=(4,0)),dict(ease='even')),
        (79,pose(SECOND,legs=(45.5,foot(-21,-4),foot(20)),open=(50,52),spine=1,r=(-30,36),sword=(66,0),l=(-12,42),saya=(110,0)),dict(ease='in')),
        hold(81,90,pose(SECOND,legs=(44.5,foot(-22,-5),foot(21)),open=(50,52),spine=4,r=(-33,35),sword=(62,0),l=(-15,43),saya=(119,0))),
        ready(104)], (), [2.], kind='none', gust=[(40,0),(43,.4),(50,.25),(58,0)], strikes=[20], stance='second', enter=False, settle=True, still=5),
    # Late Moon. She puts the sword away as if she were done. Nothing moves. Then she is behind him with her back turned, and lets it home a third at a time.
    'sayo.lateMoon': art(238, [(108,111),(128,131),(148,152)], [
        (0,pose(SECOND,r=(UP[0]-360,UP[1]))), (5,pose(SECOND,legs=(47,foot(-20),foot(21)),spine=-3,r=(-184,34),sword=(6,4),l=(-72,-22),saya=(-50,-52))),
        (13,pose(SECOND,legs=(48.6,foot(-17),foot(16)),spine=-5,open=(54,50),r=(-86,-4),sword=(-130,6),l=(-118,-42),saya=(-31,-154))),
        (17,pose(SECOND,carry='back',hands='draw',legs=(49.2,foot(-16),foot(15)),spine=-7,open=(54,50),r=(-10,-6),sword=(-145,6),l=(-118,-42),saya=(-31,-154),bared=17)),
        (26,pose(SECOND,carry='back',hands='draw',legs=(49.4,foot(-15),foot(13)),spine=-10,open=(50,44),r=CLOSED,sword=(-145,4),l=MOUTH,saya=(-33,-150),bared=0),dict(ease='out')),
        (28,pose(QUIET,hands='draw',right='fist',saya=(-33,-150))),
        hold(41,53.6,pose(COIL,legs=(34.5,foot(-24,-30),foot(22)),spine=22,open=(28,4)),ease='out'),
        (54,pose(COIL,bared=OPEN,legs=(34.5,foot(-24,-30),foot(22)),spine=22,open=(28,4))),
        (68,pose(COIL,bared=OPEN,legs=(33.4,foot(-26,-36),foot(23)),spine=28,open=(26,-2)),dict(ease='even')), (70.5,pose(COIL,bared=12,legs=(36.5,foot(-8,-40,5),foot(8,-14,.6)),spine=32,open=(14,-10))),
        (72,pose(START,**CUT,legs=(31,foot(34,10,2),foot(-30,-54)),open=(-14,-28),spine=26,r=(-34,-8),sword=(-4,30),bared=30)),
        (75,pose(START,**{**CUT,'hands':'right'},legs=(27.5,foot(37),foot(-34,-64)),open=(-24,-44),spine=20,r=(-14,0),l=(-150,-164),sword=(2,0))),
        hold(79,82,pose(START,**{**CUT,'hands':'right'},legs=(26.5,foot(37),foot(-32,-66)),open=(-26,-46),spine=16,r=(-8,6),l=(-156,-170),sword=(10,-10)),ease='out'),
        (87,pose(TURNED,legs=(37,foot(26),foot(-18,-36)),spine=9,open=(26,14),sword=(-134,0))),
        (90,pose(GOING,legs=(41,foot(18),foot(-10,-20)),spine=6,bared=20)),
        (98,pose(GOING,legs=(51,foot(2,-3),foot(3)),spine=-6,neck=8,open=(56,50),bared=15,r=(-10,-6))), (105,pose(GOING,legs=(52.8,foot(0),foot(5)),spine=-6,neck=14,open=(58,52),bared=15,r=(-10,-6))),
        (108,pose(GOING,legs=(52.8,foot(0),foot(5)),spine=-3,neck=18,open=(58,52),bared=10,r=(-17,-9),limb=HILT)), (126,pose(GOING,legs=(52.8,foot(0),foot(5)),spine=-4,neck=18,open=(58,52),bared=10,r=(-17,-9),limb=HILT)),
        (128,pose(GOING,legs=(52.8,foot(0),foot(5)),spine=-2,neck=20,open=(58,52),bared=5,r=(-26,-17),limb=HILT)), (146,pose(GOING,legs=(52.8,foot(0),foot(5)),spine=-3,neck=20,open=(58,52),bared=5,r=(-26,-17),limb=HILT)),
        (148,pose(GOING,legs=(52.7,foot(0),foot(5)),spine=0,neck=24,open=(58,52),bared=0,r=(-30,-32),limb=HILT)),
        (158,pose(GOING,legs=(52.7,foot(0),foot(5)),spine=1,neck=26,open=(58,52),bared=0,r=(-30,-32),limb=HILT)),
        hold(172,200,pose(GOING,legs=(52.4,foot(0),foot(5)),spine=5,neck=34,open=(54,46),bared=0,r=(-30,-32),limb=HILT)),
        (208,pose(COIL,legs=(47,foot(-14,-4),foot(14)),spine=2,open=(44,28),bared=16,limb=HILT)),
        (213,pose(START,**{**CUT,'limb':HILT},legs=(48,foot(-15,-6),foot(16)),spine=-6,open=(38,36),r=(20,64),sword=(58,0),bared=30)),
        (219,pose(SECOND,limb=HILT,legs=(48,foot(-17,-4),foot(18)),spine=-8,open=(44,42),r=(102,90),sword=(74,0),l=MOUTH,saya=(-34,-152))),
        (229,pose(SECOND,limb=HILT,legs=(47,foot(-20),foot(21)),spine=-3,r=(120,74),sword=(48,2),l=(-78,-18),saya=(-48,-66))), ready(238)], [(72,79,4.8)],
        [3.,16/6,16/6,85/28], gust=[(71,0),(74,1.),(82,.8),(92,.2),(100,0)], stance='second', still=10),
})
