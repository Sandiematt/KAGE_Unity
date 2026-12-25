"""Sayo's ordinary moves in both of her stances: everything SayoMoves.cs starts. The plan of every move is docs/act2-sprite-moves/sayo.md. Clip fields: moves.py
and the first lines of sayo_parts.py.

How they are written. A clip is keyed on the frames of the fight, the same ones the C# and the sheet count, so a pose stands on the frame of its cue:
    strike(total frames, [(first, last) frame of each hit window], {frame: dict(...)}, travel=[(from, to, metres)], ...)
A key names only what it sets, and every name runs through its own keys: the hips may turn two frames before the shoulders, and the sword last.
  hips chest   how far they are turned to the camera. A high chest brings her left shoulder to Kage, a low one the right
  spine neck   degrees she is bowed. Below 0 she leans back
  high         how high her hips are, mm
  near far     her right and her left foot: (where it stands, lean of the sole, how far it is off the deck). The place is in mm ahead of where her hips were on
               frame 0 and does not move with her, so a planted foot keeps its number while the game carries her on. lean below 0 is on the ball, above 0 on the heel
  ra la        her right and her left arm: (upper arm, forearm) in degrees, 0 ahead, 90 up
  src          (take, frame) the trunk is from at this moment
  any other    a field of the clip. A number runs through its keys, a word holds until the next one. The field near of sayo_parts.py is given for a whole clip,
               since the name is taken here
There is about one exposure for each drawing of a windup, so what is written is what is seen.
"""
from math import acos, atan2, cos, degrees, hypot, radians, sin

from characters.sayo import CLIPS as HERS       # her Idle, and what sayo_states.py has added to it: sayo.py asks for this file after it

METRE = 38.17           # mm of a metre of the fight, for her size
DRAWN = 45/60           # drawings in a frame of the fight

BODY = HERS['Idle']['source']
DOWN = 'Pro Melee Axe Pack/standing melee attack downward'      # 19 overhead, 26 ahead, 28 down
STAB = 'Polearm/Bayonet Stab'                           # 19 coiled over the back leg, 33 to 37 the lunge
CROSS = 'Unarmed/Cross Punch'                           # 30 to 36 her right shoulder goes ahead
# Where the hip sockets of a take are, (ahead of the hips, up) of the near and of the far one: her feet are placed from them. A frame between two of these is
# between them.
SOCKETS = {
    BODY: {1:(-3.84,-3.28,8.03,-2.51)},
    STAB: {1:(.74,-3.5,5.08,-2.58), 19:(-2.72,-4.28,6.67,-2.93), 27:(-2.63,-4.28,7.3,-2.24), 33:(-3.61,-3.46,7.19,-3.43), 37:(-3.56,-3.11,6.92,-3.85), 45:(-3.54,-2.97,7.24,-3.57), 56:(.15,-4,5.81,-1.9)},
    CROSS: {30:(1.07,-1.07,4.06,-5.13), 31:(1.96,-1.63,3.31,-4.81), 33:(2.81,-2.25,2.72,-4.18), 35:(3.38,-2.27,2.29,-4.08), 36:(3.2,-2.1,2.55,-4.16), 38:(1.58,-1.57,4.17,-4.35)},
    DOWN: {13:(-2.45,-3.21,8.07,-1.28), 19:(3,-2.83,3.44,-2.74), 21:(4.18,-3.05,1.58,-3.15), 23:(5.06,-2.82,.75,-3.22), 26:(4.45,-2.93,1.68,-2.87), 28:(4.46,-3.13,1.18,-3.14), 31:(5.4,-3.67,-.75,-3.09),
           37:(5.59,-3.27,-.86,-3.52)},
}

# ---- her legs --------------------------------------------------------------------------------------------------------
THIGH, SHIN, ANKLE = 20.184*1.28, 18.694, 5.76      # as they are drawn (legs in sayo_parts.py), and how high the ankle is over the sole
FLAT = -42.5                                        # where the foot bone points when the sole is on the deck
HEEL, TOE = (-4.8,-ANKLE), (7.8,-ANKLE)             # from the ankle, what the foot turns on


def leg(x, z):
    """The angles of thigh and shin that put an ankle x mm ahead of its hip socket and z mm above it, the knee forward."""
    d = min(hypot(x,z),(THIGH+SHIN)*.994)
    aim, knee = atan2(z,x), acos((THIGH**2+d*d-SHIN**2)/(2*THIGH*d))
    shin = degrees(atan2(d*sin(aim)-THIGH*sin(aim+knee),d*cos(aim)-THIGH*cos(aim+knee)))
    return degrees(aim+knee), shin-360 if shin>0 else shin         # never across 180, or an in-between swings it round the other way


def ankle(x, lean, up):
    """An ankle over a foot whose flat ankle would stand at x."""
    px, pz = HEEL if lean>0 else TOE
    c, s = cos(radians(lean)), sin(radians(lean))
    return x+px-(px*c-pz*s), up+ANKLE+pz-(px*s+pz*c)


# ---- keys into exposures ---------------------------------------------------------------------------------------------
def track(keys):
    """A value through its keys, {frame: number or tuple}: smooth, at rest at both ends, and never past a key."""
    f = sorted(keys)
    rows = [keys[k] if isinstance(keys[k],tuple) else (keys[k],) for k in f]
    single = not isinstance(keys[f[0]],tuple)

    def one(v):
        d = [(b-a)/(q-p) for a,b,p,q in zip(v,v[1:],f,f[1:])]
        m = [0]+[0 if a*b<=0 else 2*a*b/(a+b) for a,b in zip(d,d[1:])]+[0]

        def at(t):
            if t<=f[0] or len(f)==1:
                return v[0]
            if t>=f[-1]:
                return v[-1]
            i = max(k for k,p in enumerate(f) if p<=t)
            h = f[i+1]-f[i]
            u = (t-f[i])/h
            return v[i]*(1+2*u)*(1-u)**2+m[i]*h*u*(1-u)**2+v[i+1]*u*u*(3-2*u)-m[i+1]*h*u*u*(1-u)
        return at
    lines = [one([float(r[i]) for r in rows]) for i in range(len(rows[0]))]
    return lambda t: lines[0](t) if single else tuple(line(t) for line in lines)


def shown(total, windows, lead, tail):
    """The frame of the fight each exposure begins on, and the exposures that strike: played.exposure() the other way round."""
    frames, strikes, start = [], [], 0
    for (a,b),n in zip(windows,lead):
        frames += [start+(a-start)*k/n for k in range(n)]
        strikes.append(len(frames))
        frames += [a,a+(b+1-a)/2]
        start = b+1
    return frames+[start+(total-start)*k/tail for k in range(tail)], strikes


WORDS = dict(carry='back', off_carry='back', hands='draw', left='fist', right='fist', ground='foot')
NUMBERS = dict(wind=0, blade=0, weapon_yaw=0, off_blade=0, off_yaw=0, off_roll=0, off_near=0, roll=0, slide=0, bared=0, yaw=0, head_yaw=2)
TRUNK = dict(hips='stance_yaw', chest='chest_yaw')
RENAMED = dict(turn='weapon_yaw', off='off_blade')


def strike(total, windows, keys, travel=(), lead=None, tail=None, grab=None, hold=.94, **fields):
    """The fields of a clip from its keys. grab: the frame a throw takes hold on. A throw has no window, and the game spreads its exposures evenly."""
    if grab is not None:
        count = total//2
        times, strikes = [total*k/count for k in range(count)], [round(grab*count/total)]
    else:
        starts = [0]+[b+1 for _,b in windows]
        lead = lead or [max(2,round((a-s)*DRAWN)) for (a,_),s in zip(windows,starts)]
        times, strikes = shown(total,windows,lead,tail or round((total-starts[-1])*DRAWN*.62))
    gone = lambda f: METRE*sum(m*min(1,max(0,(f-a+1)/(b-a+1))) for a,b,m in travel)        # how far the game has carried her
    given = {}
    for f,key in keys.items():
        for name,v in key.items():
            given.setdefault(RENAMED.get(name,name),{})[f] = v
    # The clip's own clock is the fight's: 30 a second against 60. Its last exposure has to be on a whole frame.
    clock = max(1,round(times[-1]/2))/times[-1]
    seconds = lambda f: round(f*clock,3)
    spec = dict(source=[(seconds(f),*v) for f,v in sorted(given['src'].items())], frames=[0]+[seconds(f) for f in times[1:-1]]+[round(times[-1]*clock)],
                strikes=strikes, point={}, bend={})
    each = lambda name: [round(track(given[name])(f),2) for f in times]
    # ---- feet and arms
    socket = track({f:track(SOCKETS[take])(frame) for f,(take,frame) in given['src'].items()})
    high = track(given['high'])
    for i,(side,name) in enumerate((('Right','near'),('Left','far'))):
        place = track({f:(*v,0,0)[:3] for f,v in given[name].items()})
        rows = []
        for f in times:
            x, lean, up = place(f)
            sx, sz = socket(f)[2*i:2*i+2]
            ax, az = ankle(x-gone(f),lean,up)
            rows.append((*leg(ax-sx,az-high(f)-sz),FLAT+lean))
        for j,bone in enumerate(('UpLeg','Leg','Foot')):
            spec['point'][side+bone] = [round(r[j],2) for r in rows],1
    for side,name in (('Right','ra'),('Left','la')):
        if name in given:
            arm = [track(given[name])(f) for f in times]
            for j,bone in enumerate(('Arm','ForeArm')):
                spec['point'][side+bone] = [round(a[j],2) for a in arm],hold
    # ---- the rest
    for name in ('spine','neck'):
        if name in given:
            spec['bend'][name.capitalize()] = each(name)
    for name,field in TRUNK.items():
        spec[field] = each(name)
    for name,table in given.items():
        if name in NUMBERS:
            spec[name] = each(name)
        elif name in WORDS:
            spec[name] = [next((table[k] for k in sorted(table,reverse=True) if k<=f+1e-6),WORDS[name]) for f in times]
    spec['_at'], spec['_go'] = [round(f,2) for f in times], [round(gone(f),2) for f in times]     # for whoever reads the table: the frame of the fight, and her travel
    return {**spec, **fields}


# ---- Quiet Hand ------------------------------------------------------------------------------------------------------
_IDLE, _FIRST = HERS['Idle'], HERS['Idle']['point']
OVER, MOUTH = ((_FIRST[s+'Arm'][0],_FIRST[s+'ForeArm'][0]) for s in ('Right','Left'))      # her hand over the grip, and the one at the scabbard's mouth
BACK, AHEAD = -_IDLE['stand']['back'], _IDLE['stand']['front']                              # her feet
STOOD = dict(src=(BODY,1), hips=50, chest=43, spine=_IDLE['bend']['Spine'], high=48.7, ra=OVER, la=MOUTH, hands='ready', right='loose', carry='back', off_carry='back', bared=0)
QUIET = dict(STOOD, near=(BACK,), far=(AHEAD,))
SWORD = dict(blade=-20, turn=360, roll=180, wind=0)       # in the scabbard its edge is up
# The one windup every draw of hers has but the low ones, as sayo_arts.py draws it: the hand closed on the grip, the hips wound back over the scabbard.
COIL = dict(hips=28, chest=8, spine=9, high=41.5)
# The end of First Draw's cut. Low Return begins on it: her feet are said from her hips here.
OUT = dict(src=(CROSS,36), hips=-17, chest=-32, spine=3, high=41, ra=(-29,4), blade=-6, turn=358, carry='hand')
STRIDE = -29.4, 23.6                                                                        # her near foot on its ball, and the far one, in it

# ---- Second Hand -----------------------------------------------------------------------------------------------------
_SECOND = HERS.get('Idle@second',{})
_ARMS = _SECOND.get('point',dict(RightArm=(142,0),RightForeArm=(66,0),LeftArm=(-44,0),LeftForeArm=(-4,0)))
UP, FORE = ((_ARMS[s+'Arm'][0],_ARMS[s+'ForeArm'][0]) for s in ('Right','Left'))           # the sword over her head, the scabbard ahead of her
HIGH, LOW = (_SECOND.get(name,[angle])[0] for name,angle in (('blade',30),('off_blade',-64)))
REAR, FORTH = -_SECOND.get('stand',{}).get('back',22), _SECOND.get('stand',{}).get('front',23)
ABOVE = dict(wind=0, src=(BODY,1), hips=50, chest=43, spine=_SECOND.get('bend',{}).get('Spine',1), high=43.6, ra=UP, la=FORE, blade=HIGH, turn=4, off=LOW, off_yaw=0,
             hands='right', carry='hand', off_carry='hand')

CLIPS = {
    # First Draw. The hand closes, the thumb pushes the guard open, and then nothing moves but her weight, sinking. The leading foot glides out, and the sword has gone
    # level through his middle before the hair knows. She lets the point sink, looks at him along it, and takes it home.
    'sayo.firstDraw': strike(54, [(22,25)], {
        0: dict(QUIET, **SWORD),
        2.4: dict(hands='draw', right='fist'),
        3.9: dict(bared=0),
        4: dict(bared=7),       # the click: at once, and big enough to see
        5: dict(COIL, near=(-21,-14), far=(18,), ra=(-116,-28)),
        16: dict(near=(-21,-17), far=(18.5,)),
        18: dict(src=(BODY,9), hips=26, chest=2, spine=14, high=39.8, bared=7, far=(20,3,.8), ra=(-104,-24)),
        19.3: dict(src=(BODY,10), hips=15, chest=-2, spine=16, high=39.6, near=(-21,-24), far=(27,7,1.6), bared=11),
        22.1: dict(wind=0),
        20.6: dict(src=(CROSS,31), hips=0, chest=-12, spine=7, high=40.2, bared=24, carry='hand', ra=(-87,-18), turn=318, blade=-4, roll=180),
        22: dict(src=(CROSS,33), hips=-14, chest=-26, spine=2, high=41, near=(-21,-34), far=(33,), ra=(-61,-14), turn=360, blade=-2, roll=16),
        24.5: dict(src=(CROSS,35), hips=-19, chest=-37, spine=2, high=41, ra=(-60,-6), turn=371, blade=5, roll=0, wind=.45),
        27: dict(OUT, near=(-21,-34), far=(33,), wind=.45),
        32: dict(src=(CROSS,37), hips=-10, chest=-24, spine=8, high=41, ra=(-64,-59), blade=-32, turn=360, near=(-21,-30), bared=24, wind=.32),
        36: dict(src=(CROSS,38), hips=-4, chest=-14, spine=10, high=41.8, ra=(-67,-62), blade=-36, near=(-21,-28), far=(33,)),
        41: dict(src=(BODY,1), hips=24, chest=16, spine=4, high=43.6, ra=(-61,-14), blade=-118, far=(22,4,1.8), wind=0),
        43.8: dict(ra=(-23,-18), blade=-150, bared=24),
        44: dict(hips=38, chest=30, spine=-2, high=45.8, far=(AHEAD,), near=(-21,-14), ra=(-60,8), blade=-154, carry='back', bared=17),
        48: dict(hips=48, chest=41, spine=-8, high=48, near=(BACK,-3), bared=0),
        51: dict(hands='ready', right='loose'),
        54: dict(QUIET, src=(BODY,5), blade=-154, wind=0)},
        travel=[(16,22,.24),(38,50,-.24)], kind='slash', cancel=20),
    # Low Return. Never a first blow: the sword is still out from the draw. The point drops, she lets herself fall after it, the hand rolls over beside her front knee
    # and lies back past it, and the blade goes across his shins from the other side.
    'sayo.lowReturn': strike(46, [(14,17)], {
        0: dict(STOOD, **{**OUT,'hands':'draw','right':'fist'}, near=(STRIDE[0],-34), far=(STRIDE[1],), roll=0, wind=.4),
        4: dict(src=(BODY,2), hips=-4, chest=-6, spine=17, high=35.6, ra=(-79,-51), blade=-22, turn=376, roll=40, near=(STRIDE[0],-42)),
        5.6: dict(ra=(-96,-56), blade=-19, turn=396, wind=0),
        7: dict(ra=(-100,-72), blade=-14, turn=426),
        8.4: dict(src=(BODY,3), hips=16, chest=30, spine=23, high=31.4, ra=(-99,-87), blade=-10, turn=482, roll=170),
        9.8: dict(ra=(-99,-94), blade=-8, turn=500),
        11: dict(src=(BODY,4), hips=20, chest=38, spine=26, high=31.6, ra=(-102,-97), blade=-7, turn=504, roll=180, near=(STRIDE[0],-54), far=(STRIDE[1],), la=MOUTH),
        12.6: dict(src=(DOWN,23), hips=4, chest=10, spine=30, high=30, ra=(-82,-77), blade=-9, turn=424, wind=0, far=(29,6,1.2)),
        14: dict(src=(DOWN,25), hips=-14, la=(-74,-128), chest=-28, spine=24, high=28.4, ra=(-67,-62), blade=-12, turn=368, near=(STRIDE[0]-3,-58), far=(39,)),
        16: dict(src=(DOWN,27), hips=-19, chest=-38, spine=22, high=27.8, ra=(-61,-56), blade=-9, turn=352, wind=.45, near=(STRIDE[0]-5,-60)),
        20: dict(src=(DOWN,28), hips=-20, chest=-40, spine=22, high=28.2, ra=(-75,-43), blade=-6, turn=330, roll=180, wind=.45),
        27: dict(src=(DOWN,29), hips=-8, chest=-22, spine=13, high=34, ra=(-117,-20), blade=-30, turn=356, near=(STRIDE[0]-5,-38), far=(39,), roll=0, wind=.2, la=(-80,-120)),
        33: dict(src=(BODY,1), hips=20, chest=12, spine=9, high=41.4, ra=(-70,-9), blade=-116, turn=360, wind=0, la=MOUTH, near=(STRIDE[0]-2,-24), far=(30,5,2)),
        36.2: dict(ra=(-22,-17), blade=-150, bared=24),
        36.4: dict(hips=36, chest=28, spine=1, high=44.8, ra=(-60,8), blade=-154, carry='back', bared=17, far=(AHEAD,)),
        38: dict(near=(-24,-18,1.6)),
        40.5: dict(hips=48, chest=41, spine=-7, high=47.8, near=(BACK,-3), bared=0),
        43: dict(hands='ready', right='loose'),
        46: dict(QUIET, src=(BODY,5), blade=-154, turn=360, wind=0)},
        travel=[(8,14,.16),(28,42,-.16)], kind='low', enter=False),
    # Second Cut. The scabbard comes up under the blade: tap. It goes on out at him, a finger along which she looks, while the sword sinks back behind her head. Then
    # it is snatched in to her ribs and the sword comes over the top of it.
    'sayo.secondCut': strike(56, [(22,25)], {
        0: dict(ABOVE, near=(REAR,), far=(FORTH,)),
        3.8: dict(hips=54, chest=48, spine=-3, high=44, ra=(147,49), blade=38, turn=2, la=(-13,32), off=118, off_yaw=0),
        6: dict(ra=(142,53), blade=46, la=(-10,24), off=108),
        12: dict(hips=56, chest=60, spine=-8, high=43, ra=(131,74), blade=104, la=(-1,4), off=44, near=(REAR,-2), far=(FORTH,)),
        17: dict(src=(DOWN,13), hips=57, chest=66, spine=-10, high=42.2, ra=(136,72), blade=117, turn=0, la=(-13,5), off=14, off_yaw=0, far=(FORTH-3,4,.6)),
        19.4: dict(src=(DOWN,19), hips=36, chest=48, spine=-3, high=42.2, ra=(145,74), blade=116, la=(-38,34), off=6, off_yaw=-12, far=(FORTH+4,9,2)),
        20.7: dict(src=(DOWN,22), hips=12, chest=14, spine=1, high=40.8, ra=(18,117), blade=80, la=(-92,32), off=-2, off_yaw=-58, near=(REAR,-24)),
        22: dict(src=(DOWN,25), hips=-6, chest=-18, spine=3, high=38.8, ra=(-75,51), blade=16, la=(-143,-5), off=-8, off_yaw=-128, near=(REAR,-36), far=(38,), wind=0),
        24: dict(wind=.45),
        24.6: dict(src=(DOWN,27), hips=-14, chest=-34, spine=3, high=37.4, ra=(-74,-4), blade=-11, turn=-4, la=(-183,-45), off=-9, off_yaw=-164),
        28: dict(src=(DOWN,28), hips=-16, chest=-38, spine=6, high=36.8, ra=(-83,-33), blade=-30, turn=-4, la=(-188,-61), off=-8, off_yaw=-172, wind=.45),
        35: dict(src=(DOWN,30), hips=-14, chest=-34, spine=4, high=37.2, ra=(-92,-34), blade=-34, turn=0, la=(-184,-70), off=-8, off_yaw=-172, wind=.2, near=(REAR,-34), far=(38,)),
        40: dict(src=(BODY,1), hips=16, chest=4, spine=10, high=40.4, ra=(-84,-8), blade=-4, la=(-177,-51), off=-20, off_yaw=-128, wind=0, far=(32,6,2)),
        44.5: dict(hips=30, chest=20, spine=6, high=42.4, ra=(-126,16), blade=30, turn=4, la=(-136,-21), off=-38, off_yaw=-70, near=(REAR+1.5,-10), far=(FORTH+1.5,)),
        46.6: dict(ra=(-152,36), blade=86),
        48.5: dict(hips=42, chest=36, spine=2, high=43.4, ra=(-176,54), blade=94, la=(-84,-6), off=-56, off_yaw=-18),       # home along her ribs, elbow first: not past her face
        52: dict(ra=(-208,65), blade=62, off=LOW, off_yaw=0),
        56: dict(ABOVE, src=(BODY,6), ra=(UP[0]-360,UP[1]), near=(REAR+1.5,), far=(FORTH+1.5,))},
        travel=[(15,22,.28),(38,50,-.24)], kind='slash', cancel=22, stance='second', near=6),       # near, the field: her sword hand passes before her hair
    # Scabbard Throw. Her hands come off the grip and take the scabbard like a bar. She walks it past his head, has it behind his neck, and turns under him: he goes
    # over her hip and down before her, and she is bowed over him with the bar across his throat. Then she goes on round and thrusts it back in the sash. The wind is
    # the street's and not hers: below 0 it blows from ahead of her while she is turned about. Her feet and hands are said the way she faces, the
    # scabbard the way it points in the street: through both her fists.
    'sayo.scabbardThrow': strike(70, [], {
        0: dict(QUIET, yaw=360, off=-26, off_yaw=229, wind=0),
        3: dict(hands='right', right='fist', la=(-161,-41), ra=(-136,-29)),
        3.4: dict(off_carry='hand'),
        7: dict(hips=52, chest=50, spine=4, high=43.4, la=(-139,-24), ra=(-134,-33), off=-4, off_yaw=138, near=(-20,-6), far=(15,)),
        15: dict(src=(BODY,6), hips=54, chest=54, spine=9, high=41.6, la=(-159,-32), ra=(-149,-40), off=-4, off_yaw=140, near=(-20,-10), far=(16,3,.6)),
        18: dict(off=-13, off_yaw=124),
        19: dict(hips=36, chest=32, spine=11, high=41, la=(-96,31), ra=(-89,5), off=-5, off_yaw=114, far=(30,8,2)),
        22: dict(src=(STAB,30), hips=16, chest=10, spine=17, high=41.6, la=(-19,26), ra=(8,14), off=30, off_yaw=99, near=(-20,-30), far=(33,), yaw=360),
        25: dict(hips=12, chest=8, spine=11, high=39.8, la=(-3,27), ra=(20,25), off=27, off_yaw=115, yaw=346, near=(-18,-34)),
        28: dict(off=10, off_yaw=155),
        30: dict(src=(BODY,8), hips=12, chest=10, spine=0, high=38.4, la=(77,84), ra=(79,84), off=4, off_yaw=181, yaw=278, near=(-6,-30,2.5), far=(16,-10)),
        34: dict(hips=10, chest=8, spine=6, high=42.4, la=(52,57), ra=(33,83), off=10, off_yaw=243, yaw=226, near=(14,4,1.5), far=(-8,-20), wind=0),
        36: dict(spine=11, high=43.4, la=(30,50), ra=(5,77), off=12, off_yaw=267),
        38: dict(hips=8, chest=6, spine=17, high=42.6, wind=-.3, la=(-6,50), ra=(-38,63), off=12, off_yaw=285, yaw=194, near=(24,), far=(-17,-30)),
        40: dict(off=11, off_yaw=293),
        42: dict(src=(STAB,33), hips=8, chest=4, spine=26, high=36.6, wind=-.5, la=(-73,11), ra=(-110,-26), off=4, off_yaw=310, yaw=182, near=(28,)),
        46: dict(src=(STAB,37), hips=8, chest=4, spine=29, high=32.4, la=(-72,-24), ra=(-77,-72), off=7, off_yaw=317, yaw=180, near=(28,), far=(-22,-42)),
        49: dict(spine=26, high=33.2, la=(-72,-20), ra=(-76,-70)),
        53: dict(src=(STAB,40), hips=8, chest=4, spine=27, high=33, wind=-.5, la=(-76,-23), ra=(-77,-72), off=4, off_yaw=316, yaw=180, near=(28,), far=(-22,-40)),
        58: dict(src=(BODY,1), hips=24, chest=20, spine=20, high=42, wind=-.15, la=(-127,-18), ra=(-134,-58), off=-9, off_yaw=360, yaw=128, near=(12,6,2), far=(-6,-16)),
        62: dict(hips=40, chest=34, spine=2, high=46.2, la=(-161,-41), ra=(-110,-20), off=-26, off_yaw=540, yaw=49, near=(-8,-10,1.6), far=(8,)),
        63: dict(off_carry='back', hands='draw', wind=0),
        66: dict(hands='ready', right='loose', yaw=8, spine=-7, near=(BACK,), far=(AHEAD,), off=-26, off_yaw=581),
        70: dict(QUIET, src=(BODY,6), yaw=0, off=-26, off_yaw=589)},
        kind='palm', grab=22, cancel=30, moves=['sayo.scabbardThrow.miss'], limb=[('RightHand',.8),('LeftHand',.8)]),
}
