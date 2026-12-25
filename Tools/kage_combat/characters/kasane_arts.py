"""Kasane's arts: his abilities, what follows their catches, his counter, the phase change and the ultimate: everything that comes from KasaneAbilities.cs.
The list is docs/act2-sprite-moves/kasane.md. Fields: moves.py, and the first lines of kasane_parts.py for the chain (cast, swing, bow, taut, coil, whip, roll).

Every exposure is a row, and clip() turns the rows into those fields. MOVES holds the move each clip is made for, as the C# has it: its frames, its hit windows and
the keys of its chain. From them clip() works out at which frame the game brings each exposure on show, and that gives
- the time of the exposure (half the frame: a take counts 30 a second), so that cloth and chain swing as long as he stands
- how far out the weight is, in which direction, and how the chain bends: the drawn chain is the gameplay chain, in every exposure.
A row is e(blade, hook, ...):
  blade   the angle of the sickle's handle, 0 ahead and 90 up. The game's hit line runs to the point of the hook, 37 degrees lower with hook 0 (the hook on the
          lower side) and 37 higher with hook 1
  open    how far hips and chest are turned to the camera. A high chest brings the left shoulder, the casting one, forward
  spine   how far he is bowed. Below 0 he leans back. neck the same for his head
  arm     his sickle arm: (upper arm, forearm) in degrees. off his chain arm. None is the take's own
  legs    (height of his hips, near foot, far foot): the height in hundredths of his leg, each foot(mm ahead of his hips, lean, off the deck). None is the take's own
  aims    {bone: angle} for a leg that stands on nothing
  src     (take, frame) of the body under it all. A row without one lets the take between its neighbours play on
  hold    so many exposures in this one pose, which breathes
  chain   (length, angle, bow) of the weight where the move's own keys don't say it, in metres, degrees and metres, or 'hang': it hangs from his fist and swings
  land    True: the weight is where the game has it, whatever his fist does. For the blow of a cast and for as long as it lies there
  whip    1 in both exposures of a cast's blow and in the one after, or its last drawing would name the sickle as what strikes
  turned  how far he has turned about himself, toward the camera
Any other name is a clip field of that exposure.
"""
from math import acos, atan2, cos, degrees, hypot, radians, sin

from characters.kasane import CLIPS as HIS_OWN      # his two stances are in it by now: kasane.py asks for this file last

BODY = 1.36                                     # his body scale: a hit point in metres of the street is one of the skeleton's times this
METRE = 49.24                                   # mm here to one metre of the game's skeleton (kasane.py)
THIGH, SHIN, ANKLE = 20.18*1.22, 18.69, 5.9          # his legs as they are drawn, and how high the ankle is over the sole
SOCKET, FLAT = 2.8, -42.8                       # his hip sockets hang this far below his hips. FLAT: where the foot bone points on a flat sole
HEEL, TOE = (-4.8,-ANKLE), (7.8,-ANKLE)
CUP = 7.6                                       # his knee is this thick with its cup: as low as it goes when he kneels

HIS = 'Pro Melee Axe Pack/standing idle'
AXE = 'Pro Melee Axe Pack/standing melee attack '
JUMP = 'Pro Melee Axe Pack/standing jump'
GUARD = 'Pro Melee Axe Pack/standing block idle'
CHOP = 'Pro Melee Axe Pack/standing melee combo attack ver. 2'
CRY = 'Pro Melee Axe Pack/standing taunt battlecry'
HOP = 'Agile/Standing Dodge Backward'
KICK = AXE+'kick ver. 2'
MAGIC = 'Pro Magic Pack/Standing '
GREAT = 'Great Sword Pack/great sword '

# The moves of KasaneAbilities.cs: frames, hit windows, and for a cast the keys of its chain (frame, metres, angle, bow, spin, ease) and where the skeleton
# has the casting fist, by frame (work/46-kasane-finish/fists.py: the game counts the chain from the fist, not from the wrist).
MOVES = {
    'kasaneChain': (79, [(30, 35)], [
        (6,0.46,-90,0.1,0,'OutQuad'), (27,0.5,-90,0.12,-540,'Linear'), (30,1.52,-4,0,-720,'OutExpo'), (35,1.52,-5,0,-720,'OutQuad'), (46,0.95,-38,-0.12,-720,'InQuad'), (56,0.36,-60,0,-720,'OutQuad'), (79,0.2,-90,0,-720,'OutQuad')],
        {30:(0.489,0.625), 33:(0.489,0.625), 36:(0.489,0.625), 39:(0.487,0.626), 42:(0.478,0.664), 45:(0.429,0.767), 48:(0.342,0.9)}),
    'kasane.weightFlick': (51, [(19, 23)], [
        (5,0.3,-90,0.06,0,'OutQuad'), (16,0.34,-90,0.08,-170,'InQuad'), (19,1.14,0,0,-360,'OutExpo'), (24,1.14,0,0,-360,'OutQuad'), (32,0.7,-34,-0.08,-360,'InQuad'), (40,0.3,-60,0,-360,'OutQuad'), (51,0.2,-90,0,-360,'OutQuad')],
        {19:(0.614,1.157), 22:(0.614,1.157), 25:(0.614,1.157), 28:(0.576,1.141), 31:(0.462,1.093), 34:(0.324,1.034), 37:(0.26,1.007)}),
    'kasane.criticalReap': (59, [(22, 27)]),
    'kasane.overheadHook': (63, [(24, 29)]),
    'ledgerFang': (79, [(30, 34), (46, 50)]),
    'kasane.ledgerSweep': (57, [(21, 26)], [
        (6,0.42,-100,0.1,0,'OutQuad'), (18,0.46,-150,0.12,0,'OutQuad'), (21,1.22,-14,-0.05,0,'OutExpo'), (26,1.22,-14,0,0,'OutQuad'), (38,0.7,-32,-0.06,0,'InQuad'), (48,0.32,-62,0,0,'OutQuad'), (57,0.2,-90,0,0,'OutQuad')],
        {21:(0.571,0.49), 24:(0.571,0.49), 27:(0.571,0.49), 30:(0.565,0.515), 33:(0.509,0.634), 36:(0.383,0.836), 39:(0.273,0.978)}),
    'kasane.contraEntry': (66, []),
    'kasane.auditSlam': (79, [(34, 39)], [
        (6,0.44,-90,0.12,0,'OutQuad'), (30,0.56,-90,0.16,-540,'Linear'), (34,1.04,-32,0,-720,'OutExpo'), (46,1.04,-33,0,-720,'OutQuad'), (60,0.7,-50,-0.08,-720,'InQuad'), (79,0.4,-90,0,-720,'OutQuad')],
        {34:(0.532,0.699), 37:(0.532,0.699), 40:(0.532,0.699), 43:(0.532,0.699), 46:(0.532,0.699), 49:(0.528,0.703), 52:(0.517,0.715)}),
    'ledgerStep': (97, [(62, 67)]),
    'kasane.garnish': (86, [(22, 27), (48, 53)], [
        (5,0.44,-90,0.1,0,'OutQuad'), (18,0.5,-156,0.14,0,'OutQuad'), (22,1.3,-13,-0.05,0,'OutExpo'), (27,1.3,-13,0,0,'OutQuad'), (38,0.56,-34,0,0,'InOutQuad'), (45,0,-60,0,0,'OutQuad')],
        {22:(0.564,0.493), 25:(0.564,0.493), 28:(0.564,0.493), 31:(0.403,0.654), 34:(-0.008,1.006), 37:(-0.131,1.054), 40:(-0.176,1.015)}),
    'kasane.doubleEntry': (112, [(21, 26), (42, 47), (70, 76)], [
        (5,0.4,-90,0.1,0,'OutQuad'), (17,0.44,-90,0.12,-180,'InQuad'), (21,1.06,0,0,-360,'OutExpo'), (27,1.06,0,0,-360,'OutQuad'), (37,0.34,-56,0,-360,'InOutQuad'), (112,0.38,-90,0,-360,'OutQuad')],
        {21:(0.614,1.157), 24:(0.614,1.157), 27:(0.614,1.157), 30:(0.544,1.108), 33:(0.391,1.004), 36:(0.358,0.982), 39:(0.358,0.982)}),
    'kasane.lateFee': (81, [(41, 46)], [
        (18,0.3,-90,0.08,0,'OutQuad'), (37,0.48,-90,0.12,-540,'InQuad'), (41,1.36,-4,0,-720,'OutExpo'), (46,1.36,-5,0,-720,'OutQuad'), (60,0.8,-40,-0.1,-720,'InQuad'), (81,0.38,-90,0,-720,'OutQuad')],
        {41:(0.489,0.625), 44:(0.489,0.625), 47:(0.489,0.625), 50:(0.488,0.626), 53:(0.483,0.635), 56:(0.471,0.656), 59:(0.452,0.688)}),
    'kasane.closedAccount': (228, [(46, 51), (74, 79), (102, 107)], [
        (8,0.46,-90,0.1,0,'OutQuad'), (42,0.86,-90,0.16,-900,'Linear'), (46,1.5,0,0,-1080,'OutExpo'), (52,1.5,0,0,-1080,'OutQuad'), (62,0.6,-110,0.1,-1080,'InOutQuad'), (70,0.52,-156,0.12,-1080,'OutQuad'), (74,1.5,-11,-0.05,-1080,'OutExpo'), (79,1.5,-11,0,-1080,'OutQuad'), (88,0.5,-90,0.1,-1080,'InOutQuad'), (98,0.56,-90,0.12,-1260,'Linear'), (102,1.56,-4,0,-1440,'OutExpo'), (107,1.56,-4,0,-1440,'OutQuad'), (124,0.8,-44,-0.1,-1440,'InQuad'), (154,0.36,-80,0,-1440,'OutQuad'), (228,0.38,-90,0,-1440,'OutQuad')],
        {46:(0.614,1.157), 49:(0.614,1.157), 52:(0.614,1.157), 55:(0.559,1.135), 58:(0.291,1.007), 61:(-0.047,0.805), 64:(-0.174,0.733), 74:(0.571,0.49), 77:(0.571,0.49), 80:(0.571,0.49), 83:(0.54,0.599), 86:(0.234,1.12), 89:(-0.079,1.532), 92:(-0.107,1.64), 102:(0.489,0.625), 105:(0.489,0.625), 108:(0.489,0.625), 111:(0.488,0.629), 114:(0.475,0.683), 117:(0.44,0.813), 120:(0.359,0.998)}),
    'kasane.execution': (128, [(24, 28), (42, 46), (78, 84)]),
    'kasane.balance': (108, []),
}
# How the takes turn his pelvis, by frame, and where his hip sockets are on it: as in kasane_attacks.py, which explains it (work/46-kasane-finish/sockets.py writes it).
HIPS = (3.00,-3.02,7.70), (3.00,-3.02,-7.70)
TAKES = {
    'Agile/Standing Dodge Backward': {3:(.838,.019,-.543,.050), 6:(.814,.066,-.575,.053), 9:(.820,.118,-.556,.065), 12:(.881,.083,-.455,.104), 14:(.883,.013,-.464,.075)},
    'Great Sword Pack/great sword casting': {12:(.994,.024,-.107,.020), 15:(.992,.023,-.088,.090), 18:(.994,.011,-.087,.072), 21:(.996,.011,-.040,.073), 24:(.994,.020,-.049,.100), 27:(.993,.020,-.061,.100), 30:(.993,.022,-.045,.104), 33:(.994,.021,-.045,.100), 36:(.994,.018,-.045,.102), 39:(.992,.015,-.044,.114), 42:(.990,.012,-.065,.128), 43:(.988,.012,-.075,.132)},
    'Great Sword Pack/great sword crouching': {4:(.941,-.036,-.337,-.004), 7:(.949,-.038,-.309,-.042), 9:(.934,-.040,-.348,-.063)},
    'Great Sword Pack/great sword slash (3)': {11:(.940,.075,.316,.106), 14:(.862,.074,.495,.080), 17:(.721,.051,.691,.015), 20:(.646,.027,.761,-.061), 23:(.750,-.017,.657,-.067), 26:(.871,-.039,.490,-.010), 29:(.908,-.034,.416,.031), 30:(.913,-.034,.405,.039)},
    'Pro Magic Pack/Standing 1H Magic Attack 01': {9:(.789,.022,-.607,.094), 12:(.765,.030,-.637,.086), 15:(.797,.026,-.601,.059), 17:(.842,.019,-.538,.046)},
    'Pro Magic Pack/Standing 1H Magic Attack 02': {9:(.894,-.005,-.444,.056)},
    'Pro Magic Pack/Standing 2H Magic Area Attack 01': {6:(.755,.052,-.651,.061), 9:(.628,.086,-.772,.051), 12:(.482,.082,-.872,.030), 15:(.339,.078,-.937,-.011), 18:(.345,.038,-.938,-.010), 21:(.513,-.023,-.858,.023), 24:(.627,-.075,-.774,.050), 26:(.705,-.103,-.698,.072)},
    'Pro Magic Pack/Standing 2H Magic Area Attack 02': {47:(.988,.005,-.034,.153), 50:(.993,.008,.014,.119), 53:(.996,.030,.087,.015), 56:(.999,-.033,.012,.027), 59:(.997,-.032,.036,.064)},
    'Pro Magic Pack/Standing 2H Magic Attack 05': {20:(.987,.043,-.127,-.083), 23:(.993,.043,-.074,-.077), 26:(.992,.048,-.079,-.085), 29:(.995,.039,-.077,-.057), 32:(.997,.036,-.070,-.016), 35:(.997,.032,-.058,.024), 38:(.996,.030,-.051,.064), 41:(.993,.026,-.044,.104), 44:(.989,.022,-.036,.144), 46:(.986,.020,-.030,.163)},
    'Pro Melee Axe Pack/standing block idle': {3:(.902,.011,-.431,.030), 6:(.899,.011,-.436,.030), 9:(.895,.011,-.445,.027), 12:(.893,.013,-.450,.024), 15:(.891,.014,-.453,.022), 16:(.890,.015,-.454,.022)},
    'Pro Melee Axe Pack/standing idle': {1:(.904,.014,-.427,.029), 4:(.903,.012,-.429,.032), 7:(.899,.012,-.437,.030), 8:(.897,.012,-.440,.030)},
    'Pro Melee Axe Pack/standing jump': {24:(.912,.120,-.378,.105), 27:(.923,.092,-.336,.161), 30:(.944,.092,-.311,.056), 33:(.972,.057,-.227,.006), 36:(.975,.083,-.187,-.083), 39:(.952,.140,-.238,-.132), 40:(.946,.145,-.258,-.132)},
    'Pro Melee Axe Pack/standing melee attack 360 low': {8:(.809,-.094,-.580,-.027), 10:(.764,-.105,-.631,-.089)},
    'Pro Melee Axe Pack/standing melee attack backhand': {7:(.799,.001,-.601,.017), 10:(.667,-.005,-.745,-.017), 13:(.626,.016,-.777,-.066), 16:(.642,.047,-.758,-.111), 19:(.739,.081,-.651,-.153), 22:(.875,.101,-.456,-.131), 25:(.974,.095,-.203,-.012), 28:(.986,.106,.105,.070), 31:(.892,.135,.406,.144), 34:(.715,.111,.661,.201), 36:(.618,.108,.763,.153)},
    'Pro Melee Axe Pack/standing melee attack downward': {9:(.857,.005,-.501,.120), 12:(.899,.016,-.417,.132), 15:(.957,.016,-.268,.112), 18:(.995,.007,-.075,.064), 21:(.996,-.004,.085,-.013), 24:(.988,-.003,.154,.020), 27:(.997,-.002,.072,-.002), 30:(.982,.006,.180,-.051), 33:(.966,-.003,.241,-.092), 34:(.963,-.008,.251,-.098)},
    'Pro Melee Axe Pack/standing melee attack horizontal': {12:(.811,.049,-.583,.012), 15:(.834,.063,-.548,-.018), 18:(.894,.083,-.437,-.052)},
    'Pro Melee Axe Pack/standing melee attack kick ver. 2': {12:(.942,-.030,-.334,.022), 15:(.967,-.070,-.210,.129), 18:(.970,-.038,.079,.225), 19:(.963,-.048,.118,.237)},
    'Pro Melee Axe Pack/standing melee combo attack ver. 2': {62:(.800,-.051,-.598,.020), 65:(.862,-.068,-.496,.074), 68:(.913,-.060,-.394,.086), 71:(.978,-.050,-.183,.081), 74:(.991,-.063,.117,.013), 77:(.933,-.062,.350,-.061), 80:(.885,-.073,.410,-.206), 83:(.877,-.108,.361,-.297), 86:(.885,-.085,.353,-.291), 89:(.900,-.031,.366,-.234), 92:(.919,-.004,.352,-.179), 95:(.950,-.010,.272,-.155), 98:(.976,-.010,.177,-.128), 101:(.994,-.029,.032,-.098), 104:(.989,-.050,-.122,-.072)},
    'Pro Melee Axe Pack/standing taunt battlecry': {6:(.915,.018,-.402,.031), 9:(.909,.027,-.414,.039), 12:(.906,.008,-.402,.134), 15:(.930,-.039,-.308,.196), 18:(.934,-.055,-.314,.162), 20:(.942,-.048,-.291,.162)},
}
EASE = dict(Linear=lambda t: t, InQuad=lambda t: t*t, OutQuad=lambda t: 1-(1-t)**2, InOutQuad=lambda t: 2*t*t if t<.5 else 1-(2-2*t)**2/2,
            InCubic=lambda t: t**3, OutCubic=lambda t: 1-(1-t)**3, OutExpo=lambda t: 1 if t>=1 else 1-2**(-10*t))


def chain_at(keys, f):
    """MoveDef.ChainAt: (metres, degrees with the spin in it, bow in metres) at a frame."""
    before, now = 0, (0,keys[0][2],0,0)
    for frame, metres, angle, bow, spin, ease in keys:
        to = metres, angle, bow, spin
        if f<frame:
            u = EASE[ease](max(0,(f-before)/max(1,frame-before)))
            now = tuple(a+(b-a)*u for a,b in zip(now,to))
            break
        before, now = frame, to
    return now[0], now[1]+now[3], now[2]


def hand_at(hands, f):
    """Where the skeleton's casting fist is at a frame."""
    at = sorted(hands.items())
    for (a,p),(b,q) in zip(at,at[1:]):
        if a<=f<=b:
            return tuple(u+(v-u)*(f-a)/(b-a) for u,v in zip(p,q))
    return at[0][1] if f<at[0][0] else at[-1][1]


def shown_at(k, total, hits, strikes, count):
    """The frame of the move at which the game brings exposure k on show: exposure() of played.py turned round."""
    if not hits:
        return k*total/count
    start = at = 0
    for (a,b),s in zip(hits,strikes):
        if k<s:
            return start+(a-start)*(k-at)/(s-at)
        if k<s+2:
            return a+(b+1-a)*(k-s)/2
        start, at = b+1, s+2
    return start+(total-start)*(k-at)/(count-at)


def stance(clip):
    """How he stands in one of his idles."""
    spec = HIS_OWN[clip]
    first = lambda v: v[0] if isinstance(v,list) else v
    arm = lambda side: tuple(first(spec['point'][side+bone][0]) for bone in ('Arm','ForeArm'))
    return dict(arm=arm('Right'), off=arm('Left'), blade=first(spec['blade']), hook=first(spec.get('roll',0)), yaw=first(spec.get('weapon_yaw',0)))


LEDGER, BALANCED = stance('Idle'), stance('Idle@balanced')


def leg(x, z):
    """The angles of thigh and shin that put an ankle x mm ahead of its hip socket and z mm above it, the knee forward."""
    d = min(hypot(x,z),(THIGH+SHIN)*.994)
    at, knee = atan2(z,x), acos(max(-1,min(1,(THIGH**2+d*d-SHIN**2)/(2*THIGH*d))))
    shin = degrees(atan2(d*sin(at)-THIGH*sin(at+knee),d*cos(at)-THIGH*cos(at+knee)))
    return degrees(at+knee), shin-360 if shin>0 else shin


def foot(x, lean=0, up=0):
    """An ankle over a foot whose flat ankle would stand x mm ahead of his hips. lean below 0 has him on the ball of the foot, above 0 on the heel."""
    px, pz = HEEL if lean>0 else TOE
    c, s = cos(radians(lean)), sin(radians(lean))
    return x+px-(px*c-pz*s), up-(px*s+pz*c), lean


def under(source, time):
    """The takes under a moment of a splice, as [(take, frame, share)]: one, or the two it blends (Splice in render.py)."""
    i = max(k for k,key in enumerate(source) if key[0]<=time)
    now, path, frame = source[i]
    if i==len(source)-1:
        return [(path,frame+time-now,1)]
    then, other, there = source[i+1]
    t = (time-now)/(then-now)
    return [(path,frame+(there-frame)*t,1)] if other==path else [(path,frame,1-t),(other,there,t)]


def between(p, q, t):
    """The turn a share t of the way from one quaternion to another, the shorter way."""
    c = sum(a*b for a,b in zip(p,q))
    q, c = (q,c) if c>=0 else ([-b for b in q],-c)
    if c>.9995:
        r = [a+(b-a)*t for a,b in zip(p,q)]
    else:
        a = acos(c)
        r = [(sin((1-t)*a)*u+sin(t*a)*v)/sin(a) for u,v in zip(p,q)]
    size = sum(v*v for v in r)**.5
    return [v/size for v in r]


def sockets(source, time, turned=0):
    """Where his hip sockets are at a moment of a splice: (near ahead, near up, far ahead, far up), mm from his hips. turned: how far he has turned to the camera."""
    turns = []
    for path,frame,share in under(source,time):
        at = sorted(TAKES.get(path,{0:(1,0,0,0)}).items())
        pair = next(((a,b) for a,b in zip(at,at[1:]) if a[0]<=frame<=b[0]),(at[0],at[0]) if frame<at[0][0] else (at[-1],at[-1]))
        (a,p), (b,q) = pair
        turns.append((between(p,q,(frame-a)/max(1,b-a)),share))
    w, x, y, z = turns[0][0] if len(turns)==1 else between(turns[0][0],turns[1][0],turns[1][1])
    ahead, up, right = (1-2*(y*y+z*z),2*(x*y-w*z),2*(x*z+w*y)), (2*(x*y+w*z),1-2*(x*x+z*z),2*(y*z-w*x)), (2*(x*z-w*y),2*(y*z+w*x),1-2*(x*x+y*y))
    c, s = cos(radians(turned)), sin(radians(turned))
    ahead = [a*c-r*s for a,r in zip(ahead,right)]
    return tuple(sum(a*b for a,b in zip(way,socket)) for socket in HIPS for way in (ahead,up))


REACH = .985*(THIGH+SHIN)       # as long as a leg he stands on gets


def kneeling(high, ankle, ahead, up):
    """An ankle further back where that knee would be nearer to the deck than its cup is thick: he kneels on it, he doesn't sink through. And no further from him
    than its leg reaches. high is how high his hips are, ahead and up where that hip socket is from them."""
    x, z, lean = ankle
    socket = high+up
    most = max(0,REACH**2-(z-socket)**2)**.5
    x = max(ahead-most,min(ahead+most,x))
    if x-ahead>0 or socket+THIGH*sin(radians(leg(x-ahead,z-socket)[0]))>=CUP:
        return x, z, lean
    knee = ahead-max(0,THIGH**2-(socket-CUP)**2)**.5
    return min(x,knee-max(0,SHIN**2-(z-CUP)**2)**.5), z, lean


def filled(keys):
    """The keys with every None replaced by the nearest one given, so that an angle does not wander while its weight is 0."""
    given = [i for i,k in enumerate(keys) if k is not None]
    return [keys[min(given,key=lambda g:(abs(g-i),g))] for i in range(len(keys))]


def footing(keys, hips):
    """The point fields of both legs from the rows' legs. hips: where his hip sockets are in each exposure."""
    out = {}
    for side,which in (('Right',1),('Left',2)):
        own = [k if k and k[which] else None for k in keys]
        on = [int(bool(k)) for k in own]
        if not any(on):
            continue
        found = []
        for k,at in zip(filled(own),hips):
            h, (ahead,up) = k[0]/100*(THIGH+SHIN)+ANKLE+SOCKET, at[2*which-2:2*which]
            x, z, lean = kneeling(h,k[which],ahead,up)
            found.append((*leg(x-ahead,z-h-up),FLAT+lean))
        for i,bone in enumerate(('UpLeg','Leg','Foot')):
            out[side+bone] = [round(f[i],1) for f in found],on
    return out


def aim(side, keys, weight=.94):
    on = [(k[2] if len(k)>2 else weight) if k else 0 for k in keys]
    return {side+bone:([k[i] for k in filled(keys)],on) for i,bone in enumerate(('Arm','ForeArm'))}


def e(blade, hook=0, yaw=0, open=(50,43), spine=0, neck=0, arm=None, off=None, legs=None, aims=None, src=None, hold=1, chain=None, **more):
    return dict(blade=blade, roll=hook, yaw=yaw, open=open, spine=spine, neck=neck, arm=arm, off=off, legs=legs, aims=aims or {}, src=src, hold=hold, chain=chain, more=more)


STANCE = (76,foot(-24),foot(26))


def stand(how=LEDGER, turn=0, off_turn=0, src=(HIS,1), **more):
    """His stance: where a clip leaves from and settles. turn: the degrees the sickle and the arm that holds it have gone round on the way, 0, 360 or -360 each."""
    blade, arm = turn if isinstance(turn,tuple) else (turn,turn)
    return e(how['blade']+blade,how['hook'],how['yaw'],spine=-3,arm=tuple(a+arm for a in how['arm']),off=tuple(a+off_turn for a in how['off']),legs=STANCE,src=src,**more)


PLAIN = dict(ground='foot', whip=0, taut=0, limbs=None, shoulder=0, air=0, before=0, hands='right', left='fist', turned=0, hooked=0)          # what a row has that doesn't say


def stood(turn=0, **more):
    """The other stance, Balanced Accounts."""
    return stand(BALANCED,turn,**more)


def clip(id, strikes, kind, rows, **fields):
    total, hits, keys, hands = (*MOVES[id],None,None)[:4]
    count = sum(r['hold'] for r in rows)
    rows = [r for r in rows for _ in range(r['hold'])]
    first = [i for i,r in enumerate(rows) if not i or rows[i-1] is not r]
    seen, times = [], []
    for i,r in enumerate(rows):
        if i in first:
            now = shown_at(i,total,hits,strikes,count)
        seen.append(now)
        times.append(round(now/2,2))
    times[0], times[-1] = 0, round(times[-1])       # the renderer counts the cloth in whole frames from the first exposure to the last
    source = [(times[i],*rows[i]['src']) for i in first if rows[i]['src']]
    plain = dict(PLAIN, coil=0 if fields.get('stance') else 1)      # in the second stance the chain is let out for good
    column = lambda name: [r[name] for r in rows]
    point = {}
    for side,name in (('Right','arm'),('Left','off')):
        if any(column(name)):
            point.update(aim(side,column(name)))
    if any(column('legs')):
        point.update(footing(column('legs'),[sockets(source,t,r['more'].get('turned',0)) for t,r in zip(times,rows)]))
    for i,row in enumerate(rows):
        for bone,angle in row['aims'].items():
            angles, on = point.setdefault(bone,([angle]*len(rows),[0]*len(rows)))
            angles[i], on[i] = angle, 1
    spec = dict(source=source, frames=times, strikes=strikes, kind=kind, blade=column('blade'), weapon_yaw=column('yaw'), roll=column('roll'), breathe=True,
                stance_yaw=[r['open'][0] for r in rows], chest_yaw=[r['open'][1] for r in rows], bend=dict(Spine=column('spine')),
                point={bone:v for bone,v in point.items() if any(v[1])})
    if any(column('neck')):
        spec['bend']['Neck'] = column('neck')
    if keys or any(column('chain')):
        flight, land = [], []
        for i,(r,f) in enumerate(zip(rows,seen)):
            c = r['chain'] or (chain_at(keys,f) if keys else None)
            if c=='hang' or c is None or not r['chain'] and f>hits[-1][1] and c[0]<HANG+.02:
                c = None
            flight.append(c and (max(HANG,c[0]),*c[1:]))
            at = r['more'].get('land')
            if at is True:
                # where the game has the weight: the hand of the skeleton and the chain from it
                x, y = hand_at(hands,f)
                metres, angle, _ = chain_at(keys,f)
                at = x+metres*cos(radians(angle)), max(.05/BODY,y+metres*sin(radians(angle)))
            land.append(at and (round(at[0]*BODY,3),round(at[1]*BODY,3)))
        # mean: render.py takes a clip with a field swing for a loop that keeps its sway, and would turn him by its average. None says no.
        spec['mean'] = None
        spec.update(cast=[c and round(c[0]*METRE,1) for c in flight], swing=[c and round(c[1],1) for c in flight], bow=[c and round(c[2]*METRE,1) for c in flight])
        if any(land):
            spec['land'] = land
    for name in sorted({name for r in rows for name in r['more']}-{'land'}):
        spec[name] = [r['more'].get(name,plain.get(name)) for r in rows]
    if 'turned' in spec:
        # he turns about himself, toward the camera. The sickle hardly does: its crescent would be edge on, a thin blade
        round_ = spec.pop('turned')
        spec.update(yaw=[-t for t in round_], weapon_yaw=[y+.25*t for y,t in zip(spec['weapon_yaw'],round_)])
    if fields.get('stance') and 'coil' not in spec:
        spec['coil'] = 0
    if 'shoulder' in spec:
        # the chain arm's shoulder pushed forward: the last hand's breadth of a cast
        spec['point'] = {'LeftShoulder':(0,spec.pop('shoulder')), **spec['point']}
    return {**spec, **fields}


HOOKED = (.12,-10,0)         # the weight is on Kage (hooked=1 leaves it out), his end of the chain is closed in the fist
HANG = .3           # metres of chain that hang from his fist with the rest of it wound on his arm

FULL = 2.05         # the picture of a cast, in cells
FOREARM, KNEE = ('LeftHand',.3), ('RightLeg',0)         # what lands, or parries

CLIPS = {
    # ==== The Ledger ================================================================================================================================
    # The weight let down off his arm, one slow wheel and a half over his head, and out at the height of a hip with all of him behind it. Nobody on it: he is
    # left bent over his own forearm, picking the chain off it with the hand that holds the sickle.
    'kasaneChain': clip('kasaneChain', [8], 'thrust', [
        stand(),
        e(-2,1,4,open=(44,28),spine=5,arm=(-104,-26),off=(-34,58),legs=(66,foot(-26),foot(27)),coil=.7),
        e(2,1,open=(38,16),spine=2,arm=(-84,-10),off=(14,72),legs=(72,foot(-25),foot(25)),coil=.4,src=(MAGIC+'1H Magic Attack 01',9)),
        e(6,1,open=(32,8),spine=-3,arm=(-66,2),off=(66,98),legs=(80,foot(-23,-10),foot(21)),coil=.2),
        e(8,1,open=(30,4),spine=-1,arm=(-60,4),off=(82,92),legs=(83,foot(-21,-14),foot(20)),coil=0),
        e(8,1,open=(28,0),spine=-5,arm=(-58,6),off=(84,100),legs=(82,foot(-23,-12),foot(22,4)),chain=(.62,-383,.1),coil=0),
        e(6,1,open=(26,-4),spine=-9,arm=(-56,4),off=(92,112),legs=(78,foot(-26,-8),foot(26,12)),coil=0,src=(MAGIC+'1H Magic Attack 01',17)),
        e(2,1,open=(24,-8),spine=-13,arm=(-58,0),off=(100,126),legs=(74,foot(-29,-2),foot(32,18,1.5)),coil=0),
        e(-176,1,open=(58,72),spine=20,arm=(-146,-164),off=(-52,-26),legs=(58,foot(-39,-40),foot(31)),coil=0,whip=1,land=True,src=(HIS,3)),
        e(-180,1,open=(60,74),spine=24,arm=(-150,-168),off=(-55,-26),legs=(55,foot(-40,-42),foot(31)),coil=0,whip=1,land=True),
        e(-172,1,open=(58,68),spine=22,arm=(-144,-160),off=(-57,-22),legs=(57,foot(-39,-40),foot(31)),coil=.1,land=True,whip=1),
        e(-110,1,open=(52,46),spine=20,arm=(-124,-110),off=(-72,10),legs=(62,foot(-33,-22),foot(30)),coil=.3,land=True),
        e(-20,1,open=(46,28),spine=18,neck=10,arm=(-96,-30),off=(-58,44),legs=(62,foot(-28,-4),foot(28)),coil=.6),
        e(26,1,open=(44,26),spine=20,neck=16,arm=(-82,14),off=(-60,56),legs=(60,foot(-27),foot(28)),coil=.8),
        e(34,1,4,open=(44,28),spine=17,neck=14,arm=(-86,20),off=(-56,50),legs=(61,foot(-27),foot(28)),coil=.9),
        e(-4,1,5,open=(48,38),spine=6,neck=4,arm=(-90,-32),off=(-50,48),legs=(67,foot(-25),foot(27)),coil=1),
        stand(src=(HIS,8))], canvas=FULL, cancel=12),
    # Half a turn of the wrist by his ear, and it is out at the height of a head. Hardly anything of him moves before it: that is what makes it quick.
    'kasane.weightFlick': clip('kasane.weightFlick', [5], 'thrust', [
        stand(),
        e(10,1,4,open=(50,42),spine=1,arm=(-108,-24),off=(2,80),legs=(68,foot(-25),foot(26)),coil=.7),
        e(12,1,2,open=(52,44),spine=-5,arm=(-104,-20),off=(46,132),legs=(65,foot(-26),foot(27,6)),coil=.5,src=(MAGIC+'1H Magic Attack 01',9)),
        e(12,1,open=(50,40),spine=-9,arm=(-102,-18),off=(54,142),legs=(62,foot(-28),foot(29,12)),coil=.3),
        e(12,1,open=(48,36),spine=-12,arm=(-101,-17),off=(58,150),legs=(61,foot(-29),foot(31,16,1)),coil=.2),
        e(-6,1,open=(60,74),spine=8,arm=(-122,-66),off=(16,10),legs=(64,foot(-34,-32),foot(29)),coil=0,whip=1,land=True,src=(HIS,3)),
        e(-10,1,open=(62,76),spine=11,arm=(-124,-70),off=(18,13),legs=(62,foot(-35,-34),foot(29)),coil=0,whip=1,land=True),
        e(-6,1,open=(58,62),spine=10,arm=(-120,-60),off=(-5,3),legs=(63,foot(-33,-28),foot(29)),coil=.1,land=True,whip=1),
        e(8,1,open=(50,38),spine=8,arm=(-110,-34),off=(-70,-6),legs=(64,foot(-28,-8),foot(28)),coil=.5),
        e(26,1,3,open=(46,32),spine=12,neck=8,arm=(-96,-4),off=(-64,40),legs=(64,foot(-26),foot(27)),coil=.9),
        e(-4,1,5,open=(49,40),spine=3,arm=(-90,-32),off=(-50,48),legs=(68,foot(-24),foot(26)),coil=1),
        stand(src=(HIS,8))], canvas=1.8, cancel=9),
    # It has bitten. He sets his heels, and the arm that threw goes back past his hip with the whole man on the end of it, twice; then the sickle comes up out
    # of the same turn to meet him. The weight is on the man: drawn is the chain between his own fists, and what runs out to the catch is an effect.
    'kasane.criticalReap': clip('kasane.criticalReap', [6], 'slash', [
        e(-178,1,open=(60,74),spine=24,arm=(-150,-168),off=(-52,-16),legs=(55,foot(-40,-42),foot(31)),chain=HOOKED,hooked=1,taut=1,coil=0,src=(HIS,3)),
        e(-182,1,open=(56,60),spine=2,arm=(-146,-164),off=(-30,-8),legs=(60,foot(-36,-10),foot(36,16)),chain=HOOKED,hooked=1,taut=1,coil=0,src=(MAGIC+'2H Magic Attack 05',20)),
        e(-186,1,open=(42,28),spine=-11,arm=(-140,-160),off=(-92,-14),legs=(60,foot(-32),foot(38,24)),chain=HOOKED,hooked=1,taut=1,coil=.1),
        e(-192,1,open=(30,0),spine=-18,arm=(-136,-158),off=(-140,-6),legs=(57,foot(-31),foot(40,28)),chain=HOOKED,hooked=1,taut=1,coil=.3,src=(MAGIC+'2H Magic Attack 05',36)),
        e(-198,1,open=(38,20),spine=-2,arm=(-134,-160),off=(-88,0),legs=(55,foot(-33),foot(37,12)),chain=HOOKED,hooked=1,taut=1,coil=.5),
        e(-206,1,open=(24,-12),spine=0,arm=(-130,-164),off=(-146,2),legs=(48,foot(-34,-10),foot(37,8)),chain=HOOKED,hooked=1,taut=.7,coil=.8,src=(MAGIC+'2H Magic Attack 05',46)),
        e(-28,1,open=(6,-22),spine=17,arm=(-41,-21),off=(-160,-140),legs=(54,foot(-36,-40),foot(31)),chain=(.3,-96,.03),coil=1,src=(AXE+'backhand',24)),
        e(-2,1,open=(-2,-30),spine=10,arm=(-20,7),off=(-158,-134),legs=(65,foot(-33,-44),foot(29)),chain=(.3,-104,.04),coil=1),
        e(64,1,open=(26,24),spine=-3,neck=4,arm=(-24,40),off=(-150,-116),legs=(87,foot(-25,-45),foot(23)),chain=(.3,-108,.04),coil=1,src=(AXE+'backhand',36)),
        e(80,1,open=(28,26),spine=-6,neck=5,arm=(-20,46),off=(-140,-84),legs=(86,foot(-23,-34),foot(22)),chain=(.3,-98,.02),coil=1),
        e(56,1,2,open=(34,28),spine=0,arm=(-32,34),off=(-104,-20),legs=(77,foot(-24,-12),foot(25)),chain=(.3,-90,0),coil=1),
        e(-4,1,5,open=(42,34),spine=2,arm=(-90,-32),off=(-50,48),legs=(73,foot(-24),foot(26)),chain=(.3,-88,0),coil=1),
        stand(src=(HIS,8),chain=(.3,-90,0),coil=1)], enter=False, cancel=9, moves=['kasane.flickReap']),
    # The hook hung over his own head, still, for as long as it takes to be seen. Then he lets himself fall after it, and it is in the boards.
    'kasane.overheadHook': clip('kasane.overheadHook', [7], 'slash', [
        stand(),
        e(34,1,4,open=(46,34),spine=8,arm=(-120,-20),off=(-46,40),legs=(63,foot(-25),foot(25))),
        e(70,0,open=(56,58),spine=-1,arm=(60,86),off=(-40,20),legs=(76,foot(-23),foot(22)),src=(AXE+'downward',9)),
        e(98,0,open=(56,62),spine=-6,arm=(110,84),off=(-42,2),legs=(88,foot(-19,-12),foot(19)),src=(AXE+'downward',14)),
        e(106,0,open=(56,63),spine=-9,neck=2,arm=(118,86),off=(-40,-4),legs=(90,foot(-18,-14),foot(20,8,2))),
        e(110,0,open=(55,64),spine=-12,neck=3,arm=(121,89),off=(-38,-6),legs=(88,foot(-20,-8),foot(24,14,5))),
        e(116,0,open=(54,65),spine=-15,neck=4,arm=(124,93),off=(-36,-8),legs=(84,foot(-24),foot(31,18,6)),src=(AXE+'downward',18)),
        e(16,0,open=(8,-20),spine=17,arm=(-4,2),off=(-140,-110),legs=(64,foot(-38,-42),foot(32)),src=(AXE+'downward',27),taut=.5),
        e(4,0,open=(4,-26),spine=24,arm=(-28,-14),off=(-152,-134),legs=(50,foot(-40,-46),foot(32)),taut=.5),
        e(-11,0,open=(2,-30),spine=29,neck=-4,arm=(-56,-40),off=(-152,-134),legs=(38,foot(-37,-50),foot(31)),src=(AXE+'downward',34),taut=.5),
        e(-13,0,open=(6,-24),spine=28,neck=-4,arm=(-58,-40),off=(-146,-120),legs=(38,foot(-36,-50),foot(31)),ground='body',taut=.5),
        e(-4,0,open=(20,0),spine=26,arm=(-70,-34),off=(-120,-60),legs=(52,foot(-33,-24),foot(31))),
        e(-4,1,3,open=(42,32),spine=8,arm=(-90,-32),off=(-50,48),legs=(65,foot(-26,-4),foot(28))),
        stand(src=(HIS,8))], cancel=11),
    # Up by his ear with a glint, and level through the belt on a long step. It drops on behind his knee, glints again, and takes the ankle.
    'ledgerFang': clip('ledgerFang', [7,12], 'slash', [
        stand(),
        e(30,1,60,open=(48,46),spine=4,arm=(-150,-60),off=(-46,42),legs=(70,foot(-25),foot(26))),
        e(34,0,140,open=(52,62),spine=-3,arm=(-212,-262),off=(-28,40),legs=(72,foot(-26),foot(24)),src=(AXE+'horizontal',12)),
        e(30,0,164,open=(54,68),spine=-5,arm=(-216,-266),off=(-20,36),legs=(70,foot(-27),foot(24,4))),
        e(26,0,170,open=(56,71),spine=-7,arm=(-218,-264),off=(-16,34),legs=(68,foot(-28),foot(26,10,1))),
        e(23,0,174,open=(56,73),spine=-6,arm=(-220,-258),off=(-14,32),legs=(66,foot(-30,-6),foot(30,14,2))),
        e(20,0,174,open=(54,72),spine=-2,arm=(-198,-208),off=(-20,24),legs=(64,foot(-34,-20),foot(33,16,2)),src=(AXE+'horizontal',18)),
        e(31,0,6,open=(12,-20),spine=13,arm=(-8,0),off=(-140,-120),chain=(.3,-116,.02),legs=(64,foot(-37,-40),foot(32)),src=(HIS,3),taut=.6),
        e(33,0,-24,open=(4,-32),spine=16,arm=(-18,-4),off=(-150,-134),chain=(.3,-124,.02),legs=(62,foot(-37,-42),foot(32)),taut=.6),
        e(20,0,36,open=(22,4),spine=18,arm=(-52,-38),off=(-110,-60),chain=(.3,-112,0),legs=(56,foot(-34,-30),foot(30)),src=(HIS,5)),
        e(16,0,140,open=(44,46),spine=20,arm=(-114,-152),off=(-60,20),chain=(.3,-92,0),legs=(45,foot(-31,-22),foot(28,6)),src=(GREAT+'crouching',5)),
        e(14,0,172,open=(50,58),spine=22,arm=(-126,-172),off=(-40,24),chain=(.3,-84,0),legs=(40,foot(-32,-30),foot(30,14,2))),
        e(17,0,6,open=(10,-22),spine=27,arm=(-44,-34),off=(-150,-16),chain=(.3,-118,.02),legs=(40,foot(-39,-46),foot(33)),src=(GREAT+'crouching',9),taut=.6),
        e(24,0,-28,open=(0,-34),spine=30,arm=(-56,-42),off=(-156,-20),chain=(.3,-126,.02),legs=(37,foot(-40,-47),foot(33)),taut=.6),
        e(26,0,-32,open=(0,-32),spine=28,arm=(-56,-40),off=(-150,-16),chain=(.3,-104,0),legs=(41,foot(-39,-46),foot(33)),taut=.6),
        e(24,1,-10,open=(20,4),spine=24,arm=(-76,-32),off=(-112,4),chain=(.3,-90,0),legs=(54,foot(-33,-24),foot(31))),
        e(-4,1,4,open=(42,34),spine=8,arm=(-90,-32),off=(-50,48),chain=(.3,-88,0),legs=(70,foot(-26),foot(28))),
        stand(src=(HIS,8))], cancel=15),
    # Down on his back leg with the weight behind him on the boards, and out along the deck.
    'kasane.ledgerSweep': clip('kasane.ledgerSweep', [6], 'low', [
        stand(),
        e(4,1,4,open=(46,28),spine=16,arm=(-100,-14),off=(-90,-20),legs=(52,foot(-26,-6),foot(27)),coil=.7,chain=(.26,-84,0)),
        e(14,1,2,open=(38,8),spine=20,arm=(-86,4),off=(-140,-124),legs=(50,foot(-27,-20),foot(27)),chain=(.7,-124,.05),coil=.3,src=(GREAT+'crouching',5)),
        e(18,1,open=(32,-6),spine=26,arm=(-80,10),off=(-168,-160),legs=(44,foot(-30,-36),foot(28,4)),chain=(.98,-138,.06),coil=0,ground='body'),
        e(20,1,open=(28,-14),spine=30,arm=(-76,14),off=(-176,-170),legs=(39,foot(-31,-43),foot(30,12,1)),chain=(1.1,-143,.06),coil=0,ground='body'),
        e(18,1,open=(28,-14),spine=33,arm=(-78,12),off=(-174,-168),legs=(36,foot(-34,-46),foot(33,18,1.5)),chain=(1.16,-146,.04),coil=0,ground='body'),
        e(-184,1,open=(58,70),spine=28,arm=(-144,-164),off=(-44,-30),legs=(42,foot(-39,-46),foot(31)),coil=0,whip=1,land=True,src=(GREAT+'crouching',9)),
        e(-188,1,open=(60,72),spine=31,arm=(-148,-168),off=(-46,-32),legs=(39,foot(-40,-47),foot(31)),coil=0,whip=1,land=True),
        e(-182,1,open=(58,66),spine=29,arm=(-142,-162),off=(-48,-26),legs=(40,foot(-39,-46),foot(31)),coil=.1,land=True,whip=1),
        e(-110,1,open=(52,46),spine=30,arm=(-120,-104),off=(-76,-2),legs=(50,foot(-34,-34),foot(30)),coil=.4,land=True),
        e(-10,1,open=(46,30),spine=26,neck=10,arm=(-94,-20),off=(-62,44),legs=(50,foot(-29,-14),foot(28)),coil=.8),
        e(-4,1,4,open=(46,32),spine=16,neck=8,arm=(-90,-32),off=(-50,48),legs=(59,foot(-26,-2),foot(27)),coil=.9),
        stand(src=(HIS,8))], canvas=1.8, cancel=10),
    # The chain snapped tight from fist to fist in front of him, and he stands behind it like a gate.
    'kasane.contraEntry': clip('kasane.contraEntry', [1], 'none', [
        stand(),
        e(-150,1,open=(58,60),spine=-5,arm=(-90,-46),off=(46,60),legs=(75,foot(-25),foot(23)),taut=1,coil=0,src=(GUARD,3)),
        e(-164,1,open=(60,64),spine=0,arm=(-99,-58),off=(48,60),legs=(70,foot(-26),foot(24)),taut=1,coil=0,src=(GUARD,6)),
        e(-161,1,open=(62,67),spine=2,arm=(-97,-56),off=(51,62),legs=(67,foot(-27),foot(24)),taut=1,coil=0),
        e(-165,1,open=(59,62),spine=1,arm=(-101,-60),off=(48,59),legs=(68.5,foot(-26),foot(24)),taut=1,coil=0,src=(GUARD,11)),
        e(-161,1,open=(62,68),spine=4,arm=(-98,-57),off=(51,61),legs=(65,foot(-27),foot(25)),taut=1,coil=0),
        e(-166,1,open=(59,63),spine=3,arm=(-102,-61),off=(47,58),legs=(66,foot(-27),foot(25)),taut=1,coil=0,src=(GUARD,16)),
        e(-96,1,open=(52,42),spine=10,neck=4,arm=(-100,-40),off=(-14,60),legs=(63,foot(-26),foot(25)),taut=.2,coil=.4,src=(HIS,1)),
        e(20,1,open=(50,34),spine=19,neck=14,arm=(-84,10),off=(-56,52),legs=(63,foot(-26),foot(27)),coil=.9),
        e(24,1,3,open=(48,34),spine=17,neck=12,arm=(-90,8),off=(-56,50),legs=(64,foot(-25),foot(27)),coil=1),
        e(-4,1,5,open=(50,41),spine=2,arm=(-90,-32),off=(-50,48),legs=(73,foot(-24),foot(26)),coil=1),
        stand(src=(HIS,8))], enter=True, settle=True, cancel=7, limb=FOREARM),

    # ==== Between them ==============================================================================================================================
    # He looks at the coil on his arm and shakes it off, turn after turn, until the weight is on the boards. One slow wheel of it over his crest, and both arms go
    # out: the weight hangs from one fist, the sickle lies across the other, and he stands between them like the beam of a scale until it is level.
    'kasane.balance': clip('kasane.balance', [9], 'none', [
        stand(chain=(.3,-90,0),coil=1),
        e(-6,1,4,open=(50,44),spine=6,neck=14,arm=(-108,-40),off=(-52,40),legs=(72,foot(-24),foot(26)),chain=(.3,-92,0),coil=1),
        e(-30,1,2,open=(48,42),spine=14,neck=24,arm=(-104,-58),off=(-46,36),legs=(66,foot(-24),foot(26)),chain=(.3,-88,0),coil=.95,src=(CRY,6)),
        e(-40,1,open=(46,36),spine=11,neck=22,arm=(-106,-64),off=(-70,-6),legs=(64,foot(-25),foot(26)),chain=(.46,-104,.05),coil=.6),
        e(-44,1,open=(48,40),spine=7,neck=16,arm=(-108,-68),off=(-24,20),legs=(70,foot(-25),foot(27)),chain=(.8,-84,-.04),coil=.2,src=(CRY,12)),
        e(-50,1,open=(44,30),spine=0,neck=6,arm=(-112,-72),off=(-34,-18),legs=(74,foot(-25),foot(26)),chain=(.86,-126,.08),coil=0),
        e(-60,1,open=(38,14),spine=-6,arm=(-118,-80),off=(40,76),legs=(82,foot(-23,-6),foot(22)),chain=(.8,-212,.12),coil=0,src=(CRY,20)),
        e(-84,1,open=(36,12),spine=-9,arm=(-130,-100),off=(86,96),legs=(88,foot(-20,-12),foot(19)),chain=(.84,-318,.14),coil=0),
        e(-130,0,open=(44,34),spine=-6,arm=(-146,-140),off=(48,54),legs=(86,foot(-22,-6),foot(22)),chain=(.8,-410,.08),coil=0,src=(MAGIC+'2H Magic Area Attack 02',47)),
        e(-184,0,open=(58,58),spine=-4,arm=(-176,-180),off=(8,16),legs=(78,foot(-26),foot(27)),chain=(.56,-468,.04),coil=0),
        e(-190,0,open=(64,66),spine=0,neck=4,arm=(-186,-188),off=(-6,2),legs=(72,foot(-28),foot(29)),chain=(.5,-438,0),coil=0,src=(MAGIC+'2H Magic Area Attack 02',53)),
        e(-176,0,open=(66,70),spine=-5,arm=(-174,-172),off=(14,20),legs=(75,foot(-28),foot(29)),chain=(.5,-459,0),coil=0),
        e(-181,0,open=(66,70),spine=-7,neck=-5,arm=(-181,-180),off=(6,10),legs=(77,foot(-28),foot(29)),chain=(.5,-446,0),coil=0,src=(MAGIC+'2H Magic Area Attack 02',59)),
        e(-180,0,open=(66,70),spine=-8,neck=-7,arm=(-180,-179),off=(7,11),legs=(77.5,foot(-28),foot(29)),chain=(.5,-451,0),coil=0),
        e(-196,0,open=(58,56),spine=-3,arm=(-178,-230),off=(-14,-4),legs=(72,foot(-26),foot(28)),chain=(.42,-448,0),coil=0,src=(HIS,1)),
        e(-232,0,open=(52,46),spine=-1,arm=(-164,-290),off=(-40,-14),legs=(70,foot(-25),foot(27)),chain=(.34,-462,.02),coil=0),
        e(-234,0,open=(50,43),spine=-4,arm=(-161,-296),off=(-47,-17),legs=(75,foot(-24),foot(26)),chain=(.31,-444,0),coil=0),
        stood((-360,-360),chain=(.3,-450,0),coil=0,src=(HIS,8))], stance='balanced', enter=False, settle=True, cancel=16, head='free', head_yaw=2),

    # ==== Balanced Accounts =========================================================================================================================
    # The weight goes up over his crest and round, once, twice, heavier each time, and he grows under it. Then the whole man folds, and it is in the deck.
    'kasane.auditSlam': clip('kasane.auditSlam', [9], 'slash', [
        stood(),
        e(130,0,open=(44,30),spine=7,arm=(204,72),off=(-60,30),legs=(64,foot(-25),foot(27))),
        e(134,0,open=(36,14),spine=-2,arm=(208,78),off=(50,92),legs=(80,foot(-23,-6),foot(23)),src=(GREAT+'casting',12),taut=.7),
        e(136,0,open=(32,8),spine=-7,arm=(210,82),off=(84,94),legs=(90,foot(-17,-20),foot(17)),taut=.7),
        e(138,0,open=(32,10),spine=-4,arm=(210,84),off=(90,90),legs=(92,foot(-15,-24),foot(15,-10)),src=(GREAT+'casting',26),taut=.7),
        e(138,0,open=(30,4),spine=-9,arm=(212,86),off=(88,98),legs=(91,foot(-16,-22),foot(16,-6)),taut=.7),
        e(138,0,open=(30,6),spine=-5,arm=(212,86),off=(94,92),legs=(93,foot(-14,-28),foot(14,-14)),taut=.7),
        e(140,0,open=(28,0),spine=-12,arm=(214,88),off=(94,106),legs=(91,foot(-17,-20),foot(18)),src=(GREAT+'casting',43),taut=.7),
        e(142,0,open=(26,-6),spine=-17,arm=(214,92),off=(104,124),legs=(84,foot(-22,-8),foot(27,18,2)),taut=.7),
        e(166,0,open=(56,66),spine=24,arm=(200,150),off=(-44,-28),legs=(52,foot(-37,-46),foot(31)),whip=1,land=True,src=(HIS,3)),
        e(172,0,open=(58,66),spine=29,neck=-6,arm=(200,160),off=(-50,-34),legs=(46,foot(-36,-48),foot(30)),whip=1,land=True),
        e(174,0,open=(58,66),spine=32,neck=-8,arm=(200,162),off=(-54,-38),legs=(43,foot(-35,-50),foot(30)),land=True,whip=1),
        e(173,0,open=(57,64),spine=30,neck=-7,arm=(200,160),off=(-54,-36),legs=(43.5,foot(-35,-50),foot(30)),land=True),
        e(158,0,open=(44,34),spine=24,arm=(200,130),off=(-120,-36),legs=(48,foot(-34,-34),foot(32,8)),land=True),
        e(150,0,open=(54,54),spine=24,arm=(202,116),off=(-74,-20),legs=(49,foot(-33,-30),foot(31)),src=(HIS,5)),
        e(140,0,open=(38,18),spine=8,arm=(196,92),off=(-128,-30),legs=(62,foot(-29,-10),foot(31,14,1))),
        e(134,0,open=(46,34),spine=8,arm=(198,78),off=(-80,-20),legs=(68,foot(-26),foot(28))),
        e(130,0,open=(49,41),spine=1,arm=(198,68),off=(-52,-16),legs=(74,foot(-24),foot(26))),
        stood(src=(HIS,8))], stance='balanced', canvas=2.0, cancel=14),
    # Down until there is nothing of him but the mantle, and up over Kage's head on all of his weight, turning as he goes. He lands with his back foot under
    # him, comes round, and takes his time to draw the sickle back.
    'ledgerStep': clip('ledgerStep', [14], 'slash', [
        stood(chain='hang'),
        e(126,0,open=(46,34),spine=8,arm=(212,90),off=(-52,-10),legs=(62,foot(-25,-6),foot(26))),
        e(120,0,open=(40,22),spine=15,neck=4,arm=(224,120),off=(-58,0),legs=(56,foot(-27,-34),foot(26)),src=(GREAT+'crouching',4)),
        e(116,0,open=(36,16),spine=21,neck=8,arm=(232,136),off=(-64,2),legs=(48,foot(-34,-46),foot(25))),
        e(114,0,open=(32,10),spine=27,neck=10,arm=(238,146),off=(-72,-6),legs=(41,foot(-38,-50),foot(24))),
        e(112,0,open=(28,4),spine=33,neck=10,arm=(244,156),off=(-82,-22),legs=(34,foot(-40,-54),foot(23)),src=(GREAT+'crouching',9)),
        e(140,0,open=(26,16),spine=6,arm=(204,84),off=(2,24),legs=(98,foot(-24,-58),None),aims=dict(LeftUpLeg=22,LeftLeg=-76,LeftFoot=-30),ground='body',air=1,turned=6,chain=(.32,-112,.04)),
        e(148,0,open=(24,20),spine=16,arm=(190,72),off=(-22,4),aims=dict(RightUpLeg=-52,RightLeg=-154,RightFoot=-120,LeftUpLeg=36,LeftLeg=-88,LeftFoot=-40),ground='body',air=1,turned=26,chain=(.32,-84,.04),src=(JUMP,24)),
        e(150,0,open=(24,24),spine=20,arm=(186,70),off=(-26,2),aims=dict(RightUpLeg=-6,RightLeg=-128,RightFoot=-84,LeftUpLeg=30,LeftLeg=-104,LeftFoot=-56),ground='body',air=1,turned=54,chain=(.33,-36,.03)),
        e(148,0,open=(24,24),spine=12,arm=(190,74),off=(-20,10),aims=dict(RightUpLeg=-40,RightLeg=-108,RightFoot=-60,LeftUpLeg=-34,LeftLeg=-96,LeftFoot=-46),ground='body',air=1,turned=82,chain=(.34,34,-.03),src=(JUMP,32)),
        e(136,0,open=(30,22),spine=26,arm=(206,96),off=(-50,-10),legs=(38,foot(-29,-40),foot(27)),turned=74,chain=(.32,-44,-.03),ground='body',src=(JUMP,40)),
        e(150,0,open=(44,36),spine=22,arm=(214,112),off=(-44,6),legs=(40,foot(-27,-24),foot(28)),turned=30,ground='body',chain=(.3,-106,.02)),
        e(172,0,open=(54,64),spine=10,arm=(222,140),off=(-26,28),legs=(58,foot(-29,-6),foot(26)),turned=0,chain=(.3,-84,0),src=(AXE+'horizontal',12)),
        e(186,0,open=(58,74),spine=4,arm=(226,164),off=(-18,32),legs=(64,foot(-32,-14),foot(31,14,2)),chain=(.3,-90,0),src=(AXE+'horizontal',18)),
        e(29+360,0,4,open=(10,-22),spine=14,arm=(350,360),off=(-142,-122),legs=(62,foot(-38,-41),foot(32)),chain=(.3,-110,.03),src=(HIS,3),taut=.6),
        e(30+360,0,-26,open=(0,-34),spine=17,arm=(340,352),off=(-152,-136),legs=(60,foot(-38,-43),foot(32)),chain=(.3,-118,.03),taut=.6),
        e(34+360,0,-32,open=(0,-32),spine=14,arm=(344,360),off=(-150,-128),legs=(62,foot(-37,-41),foot(32)),chain=(.3,-102,.02),taut=.6),
        e(64+360,0,-16,open=(18,2),spine=8,arm=(376,404),off=(-124,-60),legs=(67,foot(-32,-24),foot(30)),chain=(.3,-84,0),src=(HIS,5)),
        e(110+360,0,-4,open=(38,30),spine=2,arm=(462,424),off=(-76,-24),legs=(72,foot(-26,-4),foot(27)),chain=(.3,-92,0)),
        stood((360,360),chain=(.3,-90,0),src=(HIS,8))], stance='balanced', cancel=17),
    # The weight falls out of its turn and lies behind him. It scoops out along the deck for an ankle, he hauls it home hand over hand whether there is a man on
    # it or not, and the hook is already on its way up.
    'kasane.garnish': clip('kasane.garnish', [6,12], 'slash', [
        stood(),
        e(130,0,open=(44,28),spine=12,arm=(202,72),off=(-86,-40),legs=(58,foot(-26,-8),foot(27)),chain=(.26,-84,0)),
        e(134,0,open=(36,8),spine=17,arm=(206,78),off=(-140,-122),legs=(50,foot(-27,-20),foot(27)),chain=(.7,-124,.05),src=(AXE+'360 low',10)),
        e(136,0,open=(30,-6),spine=22,arm=(208,80),off=(-168,-160),legs=(44,foot(-30,-36),foot(28,4)),chain=(.98,-138,.06),ground='body'),
        e(136,0,open=(27,-14),spine=26,arm=(210,84),off=(-176,-170),legs=(39,foot(-31,-43),foot(30,12,1)),chain=(1.1,-143,.06),ground='body'),
        e(138,0,open=(27,-14),spine=30,arm=(212,86),off=(-176,-170),legs=(36,foot(-34,-46),foot(33,18,1.5)),chain=(1.16,-146,.04),ground='body'),
        e(150,0,open=(58,72),spine=28,arm=(198,96),off=(-42,-30),legs=(42,foot(-39,-46),foot(31)),whip=1,land=True,src=(GREAT+'crouching',9)),
        e(152,0,open=(60,74),spine=30,arm=(198,98),off=(-44,-32),legs=(38,foot(-40,-47),foot(31)),whip=1,land=True),
        e(156,0,open=(52,50),spine=20,arm=(204,120),off=(-76,-14),legs=(48,foot(-37,-26),foot(34,12)),land=True,src=(MAGIC+'2H Magic Attack 05',20),whip=1),
        e(166,1,open=(38,18),spine=-8,arm=(216,166),off=(-104,-16),legs=(56,foot(-32),foot(38,24)),src=(MAGIC+'2H Magic Attack 05',32)),
        e(170,1,open=(28,-4),spine=-17,arm=(220,184),off=(-142,-8),legs=(53,foot(-31),foot(40,28)),src=(MAGIC+'2H Magic Attack 05',42)),
        e(174,1,open=(26,-10),spine=0,arm=(226,192),off=(-128,4),legs=(48,foot(-34,-8),foot(38,12))),
        e(311,1,open=(4,-24),spine=16,arm=(322,339),off=(-162,-142),legs=(54,foot(-37,-41),foot(31)),chain=(.2,-96,.02),src=(AXE+'backhand',24),taut=.6),
        e(354,1,open=(-2,-30),spine=8,arm=(344,372),off=(-158,-134),legs=(65,foot(-34,-46),foot(29)),chain=(.3,-104,.03),taut=.6),
        e(412,1,open=(28,26),spine=-4,neck=4,arm=(336,400),off=(-150,-116),legs=(84,foot(-26,-45),foot(24)),chain=(.3,-108,.03),src=(AXE+'backhand',36)),
        e(450,1,open=(24,18),spine=-9,neck=5,arm=(472,444),off=(-146,-104),legs=(90,foot(-20,-42),foot(20)),chain=(.3,-100,.02)),
        e(454,1,open=(28,22),spine=-8,neck=5,arm=(475,446),off=(-140,-90),legs=(88,foot(-20,-36),foot(21)),chain=(.3,-92,0)),
        e(462,1,open=(34,28),spine=-5,neck=3,arm=(488,440),off=(-112,-50),legs=(82,foot(-23,-20),foot(24)),chain=(.3,-88,0)),
        e(470,0,open=(38,30),spine=-2,arm=(500,432),off=(-74,-24),legs=(75,foot(-25,-4),foot(26)),chain=(.3,-92,0)),
        e(484,0,open=(48,40),spine=-1,arm=(546,426),off=(-50,-16),legs=(73,foot(-24),foot(26)),chain=(.3,-89,0)),
        stood((360,360),chain=(.3,-90,0),src=(HIS,8))], stance='balanced', canvas=2.0, cancel=16),
    # Every entry has its opposite: the weight at the head, the sickle at the ankle, and the sum of both from above with both hands.
    'kasane.doubleEntry': clip('kasane.doubleEntry', [6,11,17], 'slash', [
        stood(),
        e(130,0,open=(50,42),spine=0,arm=(200,68),off=(2,76),legs=(68,foot(-25),foot(26))),
        e(132,0,open=(50,42),spine=-7,arm=(202,70),off=(46,130),legs=(66,foot(-26),foot(27,6)),src=(MAGIC+'1H Magic Attack 02',9)),
        e(134,0,open=(48,38),spine=-10,arm=(203,72),off=(54,140),legs=(64,foot(-28),foot(29,12))),
        e(134,0,open=(47,35),spine=-12,arm=(204,73),off=(58,148),legs=(63,foot(-30,-6),foot(32,16,1.5))),
        e(136,0,open=(47,35),spine=-10,arm=(204,74),off=(60,152),legs=(63,foot(-33,-16),foot(34,16,1.5))),
        e(146,0,open=(60,74),spine=8,arm=(200,86),off=(14,14),legs=(62,foot(-37,-38),foot(31)),whip=1,land=True,src=(HIS,3)),
        e(148,0,open=(62,76),spine=11,arm=(200,88),off=(20,8),legs=(60,foot(-37,-40),foot(31)),whip=1,land=True),
        e(100,0,60,open=(56,64),spine=16,arm=(214,130),off=(-8,2),legs=(54,foot(-34,-30),foot(30)),src=(GREAT+'slash (3)',11),whip=1),
        e(40,0,130,open=(52,60),spine=20,arm=(232,180),off=(-44,-4),legs=(44,foot(-32,-28),foot(28,6))),
        e(14,0,172,open=(52,60),spine=22,arm=(236,190),off=(-44,4),legs=(39,foot(-33,-32),foot(30,14,2)),src=(GREAT+'slash (3)',17)),
        e(17,0,6,open=(10,-22),spine=27,arm=(318,328),off=(-150,-16),legs=(40,foot(-39,-46),foot(33)),src=(GREAT+'slash (3)',24),taut=.6,chain=(.3,-476,.02)),
        e(24,0,-28,open=(0,-34),spine=30,arm=(306,320),off=(-156,-20),legs=(37,foot(-40,-47),foot(33)),taut=.6,chain=(.3,-486,.02)),
        e(34,0,-20,open=(6,-22),spine=28,arm=(322,336),off=(-110,4),legs=(48,foot(-36,-38),foot(31)),src=(GREAT+'slash (3)',30),taut=.6,chain=(.3,-458,0)),
        e(90,0,0,open=(24,14),spine=8,arm=(390,420),off=(-20,40),legs=(68,foot(-29,-14),foot(27)),hands='both',src=(CHOP,62)),
        e(148,0,0,open=(44,44),spine=-7,arm=(482,456),off=(84,92),legs=(88,foot(-18,-18),foot(18)),hands='both',src=(CHOP,68)),
        e(158,0,0,open=(48,50),spine=-14,neck=4,arm=(486,460),off=(96,102),legs=(91,foot(-16,-26),foot(22,10,3)),hands='both'),
        e(24,0,0,open=(8,-14),spine=13,arm=(326,408),off=(-44,36),legs=(64,foot(-37,-40),foot(32)),hands='both',src=(CHOP,82)),
        e(4,0,0,open=(6,-15),spine=25,arm=(328,342),off=(-34,-26),legs=(46,foot(-39,-47),foot(33)),hands='both'),
        e(-7,0,0,open=(4,-18),spine=30,neck=-4,arm=(302,318),off=(-56,-46),legs=(37,foot(-37,-50),foot(32)),hands='both',ground='body',src=(CHOP,88)),
        e(-9,0,0,open=(7,-14),spine=32,neck=-5,arm=(299,316),off=(-60,-48),legs=(34,foot(-36,-51),foot(32)),hands='both',ground='body'),
        e(-11,0,0,open=(16,0),spine=20,neck=-6,arm=(294,318),off=(-72,-42),legs=(42,foot(-36,-44),foot(34,10,1)),hands='both'),
        e(40,0,0,open=(30,18),spine=18,arm=(346,366),off=(-70,-30),legs=(58,foot(-31,-22),foot(30)),src=(CHOP,104)),
        e(92,0,0,open=(42,34),spine=6,arm=(470,410),off=(-56,-22),legs=(68,foot(-26,-6),foot(28))),
        e(120,0,0,open=(48,40),spine=0,arm=(540,420),off=(-48,-17),legs=(73,foot(-24),foot(26))),
        stand(BALANCED,(0,360),chain=(.3,-450,0),src=(HIS,8))], stance='balanced', canvas=2.0, cancel=20),
    # Gone over the blow in one long hop, all of him, knees up and the mantle under him. He comes down low, the weight goes up behind him, and it is sent to
    # where he stood.
    'kasane.lateFee': clip('kasane.lateFee', [11], 'thrust', [
        stood(),
        e(130,0,open=(48,38),spine=14,arm=(204,72),off=(-50,-4),legs=(48,foot(-26,-16),foot(26)),src=(HOP,3)),
        e(138,0,open=(44,34),spine=8,arm=(200,72),off=(-4,24),aims=dict(RightUpLeg=-38,RightLeg=-120,RightFoot=-90,LeftUpLeg=-12,LeftLeg=-52,LeftFoot=-20),ground='body',air=1,src=(HOP,8)),
        e(142,0,open=(42,32),spine=14,arm=(196,70),off=(18,40),aims=dict(RightUpLeg=6,RightLeg=-104,RightFoot=-70,LeftUpLeg=28,LeftLeg=-70,LeftFoot=-30),ground='body',air=1),
        e(140,0,open=(42,32),spine=16,arm=(198,72),off=(10,36),aims=dict(RightUpLeg=0,RightLeg=-112,RightFoot=-76,LeftUpLeg=26,LeftLeg=-80,LeftFoot=-34),ground='body',air=1,src=(HOP,14)),
        e(136,0,open=(44,34),spine=12,arm=(202,74),off=(-16,22),aims=dict(RightUpLeg=-72,RightLeg=-116,RightFoot=-70,LeftUpLeg=0,LeftLeg=-62,LeftFoot=-24),ground='body',air=1),
        e(132,0,open=(46,36),spine=24,arm=(208,82),off=(-54,-4),legs=(36,foot(-30,-24),foot(26,6)),src=(HIS,3)),
        e(134,0,open=(40,20),spine=12,arm=(208,80),off=(-10,60),legs=(54,foot(-29,-10),foot(26)),taut=.7),
        e(136,0,open=(34,8),spine=-2,arm=(208,82),off=(64,96),legs=(70,foot(-27),foot(24)),src=(MAGIC+'1H Magic Attack 01',9),taut=.7),
        e(138,0,open=(30,0),spine=-9,arm=(210,84),off=(86,104),legs=(78,foot(-27,-4),foot(26,6)),taut=.7),
        e(140,0,open=(28,-6),spine=-13,arm=(212,86),off=(96,122),legs=(76,foot(-29),foot(32,18,2)),src=(MAGIC+'1H Magic Attack 01',17),taut=.7),
        e(156,0,open=(58,72),spine=18,arm=(200,96),off=(-51,-28),legs=(60,foot(-39,-40),foot(31)),whip=1,land=True,src=(HIS,3)),
        e(160,0,open=(60,74),spine=23,arm=(200,100),off=(-55,-27),legs=(56,foot(-40,-42),foot(31)),whip=1,land=True),
        e(158,0,open=(58,68),spine=21,arm=(200,98),off=(-57,-22),legs=(58,foot(-39,-40),foot(31)),land=True,whip=1),
        e(150,0,open=(50,44),spine=16,arm=(200,90),off=(-78,2),legs=(62,foot(-33,-24),foot(30)),land=True),
        e(140,0,open=(38,16),spine=0,arm=(198,78),off=(-140,-40),legs=(66,foot(-29,-4),foot(31,12))),
        e(134,0,open=(46,34),spine=7,arm=(198,72),off=(-70,-4),legs=(68,foot(-26),foot(28))),
        e(130,0,open=(48,40),spine=3,arm=(198,68),off=(-54,-14),legs=(73,foot(-24),foot(26))),
        e(128,0,open=(50,43),spine=-2,arm=(198,66),off=(-47,-16),legs=(75.5,foot(-24),foot(26))),
        stood(src=(HIS,8))], stance='balanced', canvas=FULL, cancel=15),
    # The Account Is Closed. The wheel opens over his head until it is as wide as he is tall. High, low, at the hip, with a stride before the second and the third;
    # then his heel comes up, hangs there, and closes the book under Kage. When nothing was on the hook he has all of that chain round himself.
    'kasane.closedAccount': clip('kasane.closedAccount', [10,16,22], 'slash', [
        stood(),
        e(150,0,open=(46,34),spine=12,arm=(212,130),off=(-66,20),legs=(58,foot(-27,-8),foot(28)),src=(MAGIC+'2H Magic Area Attack 01',6)),
        e(196,0,open=(36,12),spine=0,arm=(232,196),off=(56,92),legs=(74,foot(-26),foot(26)),src=(MAGIC+'2H Magic Area Attack 01',12),taut=.7),
        e(232,0,open=(28,0),spine=-5,arm=(246,240),off=(90,96),legs=(90,foot(-21,-20),foot(20)),taut=.7),
        e(214,0,open=(44,34),spine=-13,arm=(238,222),off=(72,82),legs=(80,foot(-27),foot(28,14,1)),src=(MAGIC+'2H Magic Area Attack 01',16),taut=.7),
        e(258,0,open=(24,-8),spine=5,arm=(262,268),off=(92,104),legs=(82,foot(-27,-22),foot(24)),src=(MAGIC+'2H Magic Area Attack 01',20),taut=.7),
        e(238,0,open=(26,-2),spine=-6,arm=(250,246),off=(92,98),legs=(92,foot(-19,-24),foot(18,-8)),taut=.7),
        e(212,0,open=(46,38),spine=-16,arm=(236,218),off=(70,80),legs=(78,foot(-28),foot(30,18,2)),src=(MAGIC+'2H Magic Area Attack 01',24),taut=.7),
        e(262,0,open=(22,-12),spine=6,arm=(266,272),off=(94,108),legs=(81,foot(-28,-26),foot(25)),taut=.7),
        e(226,0,open=(22,-14),spine=-17,arm=(244,236),off=(104,122),legs=(82,foot(-27,-6),foot(33,20,3)),src=(MAGIC+'2H Magic Area Attack 01',26),taut=.7),
        e(178,0,open=(62,78),spine=10,arm=(194,182),off=(8,16),legs=(60,foot(-39,-40),foot(32)),whip=1,land=True,shoulder=.5,src=(HIS,3)),
        e(180,0,open=(64,82),spine=14,arm=(196,186),off=(11,18),legs=(57,foot(-40,-42),foot(32)),whip=1,land=True,shoulder=.5),
        e(176,0,open=(56,60),spine=11,arm=(198,176),off=(-5,6),legs=(62,foot(-34,-40),foot(24)),land=True,src=(HIS,5),whip=1),
        e(168,0,open=(34,24),spine=16,arm=(202,160),off=(-104,-60),legs=(66,foot(-4,-24,6),foot(4)),src=(AXE+'360 low',8),chain=(.84,-1119,0)),
        e(162,0,open=(14,-4),spine=20,arm=(206,150),off=(-162,-152),legs=(52,foot(24,12,1),foot(-22,-26)),chain=(.92,-1216,.06),src=(AXE+'360 low',10)),
        e(160,0,open=(8,-16),spine=29,arm=(208,150),off=(-176,-170),legs=(41,foot(29),foot(-31,-42)),chain=(1.14,-1225,.04)),
        e(172,0,open=(48,66),spine=28,arm=(198,168),off=(-44,-32),legs=(42,foot(31),foot(-39,-46)),whip=1,land=True,src=(GREAT+'crouching',9)),
        e(174,0,open=(50,68),spine=31,arm=(198,172),off=(-46,-34),legs=(39,foot(31),foot(-40,-47)),whip=1,land=True),
        e(170,0,open=(46,50),spine=28,arm=(202,160),off=(-70,-16),legs=(48,foot(26),foot(-36,-44)),land=True,src=(HIS,5),whip=1),
        e(160,0,open=(38,24),spine=12,arm=(204,150),off=(-20,60),legs=(66,foot(4),foot(-2,-22,6))),
        e(160,0,open=(32,8),spine=-4,arm=(204,152),off=(66,98),legs=(76,foot(-20,-6),foot(24,14,1)),src=(MAGIC+'1H Magic Attack 01',9),taut=.7),
        e(164,0,open=(24,-8),spine=-17,arm=(204,160),off=(102,128),legs=(74,foot(-28),foot(33,20,3)),src=(MAGIC+'1H Magic Attack 01',17),taut=.7),
        e(180,0,open=(62,78),spine=24,arm=(196,186),off=(-52,-26),legs=(54,foot(-41,-43),foot(32)),whip=1,land=True,src=(HIS,3)),
        e(182,0,open=(64,82),spine=28,arm=(198,190),off=(-55,-27),legs=(50,foot(-42,-45),foot(32)),whip=1,land=True),
        e(180,0,open=(62,78),spine=27,arm=(198,188),off=(-57,-24),legs=(51,foot(-42,-44),foot(32)),land=True,whip=1),
        e(170,0,open=(54,54),spine=16,arm=(200,160),off=(-74,0),legs=(62,foot(-32,-32),foot(27)),src=(KICK,12)),
        e(146,0,open=(40,34),spine=-4,arm=(202,96),off=(-44,40),legs=(84,None,foot(8)),aims=dict(RightUpLeg=-8,RightLeg=-104,RightFoot=-46),src=(KICK,17)),
        e(138,0,open=(32,30),spine=-14,arm=(202,82),off=(-14,64),legs=(92,None,foot(-2)),aims=dict(RightUpLeg=44,RightLeg=-88,RightFoot=-14),src=(KICK,19)),
        e(136,0,open=(30,30),spine=-18,arm=(202,80),off=(0,72),legs=(94,None,foot(-4)),aims=dict(RightUpLeg=58,RightLeg=-78,RightFoot=-4)),
        e(136,0,open=(30,30),spine=-20,arm=(202,80),off=(4,74),legs=(95,None,foot(-5,-4)),aims=dict(RightUpLeg=62,RightLeg=-76,RightFoot=0)),
        e(150,0,open=(26,20),spine=24,neck=6,arm=(204,110),off=(-70,-20),legs=(48,foot(29),foot(-31,-46)),chain=(.46,-62,.03),src=(GREAT+'crouching',9)),
        e(154,0,open=(26,18),spine=30,neck=8,arm=(206,118),off=(-76,-34),legs=(38,foot(29),foot(-32,-49)),chain=(.5,-40,.05),ground='body'),
        e(152,0,open=(28,20),spine=28,neck=8,arm=(206,114),off=(-74,-32),legs=(39,foot(29),foot(-32,-48)),chain=(.5,-42,.05),ground='body',coil=.4),
        e(110,0,open=(40,30),spine=22,neck=12,arm=(236,150),off=(-40,56),legs=(58,foot(26),foot(-28,-36)),chain=(.5,176,-.9),before=1,taut=.3,coil=.9,src=(HIS,2)),
        e(30,1,open=(46,34),spine=27,neck=20,arm=(262,344),off=(-33,10),legs=(56,foot(25),foot(-26,-30)),chain=(0.79,159,-1.15),before=1,taut=.5,coil=1),
        e(14,1,open=(30,10),spine=31,neck=24,arm=(272,340),off=(-38,14),legs=(52,foot(26),foot(-27,-34)),chain=(0.77,167,-1.2),before=1,taut=.8,coil=1),
        e(4,1,open=(56,58),spine=13,neck=0,arm=(256,330),off=(-6,88),legs=(63,foot(23,8),foot(-26,-24)),chain=(.62,186,-.8),before=1,taut=1,coil=1,src=(HIS,4)),
        e(16,1,open=(28,4),spine=33,neck=28,arm=(274,342),off=(-42,12),legs=(51,foot(26),foot(-27,-34)),chain=(0.76,164,-1.2),before=1,taut=.7,coil=1),
        e(2,1,open=(58,62),spine=8,neck=-6,arm=(254,328),off=(8,98),legs=(66,foot(21,10),foot(-25,-20)),chain=(.62,190,-.7),before=1,taut=1,coil=.9,src=(HIS,6)),
        e(20,1,open=(38,22),spine=22,neck=14,arm=(272,352),off=(14,40),legs=(58,foot(25),foot(-26,-28)),chain=(.54,74,-.2),before=1,taut=.4,coil=.8),
        e(106,1,open=(48,34),spine=17,neck=10,arm=(254,330),off=(-50,20),legs=(62,foot(20),foot(-22,-20)),chain=(.46,-50,.06),before=.4,taut=.2,coil=.5),
        e(118,0,open=(48,40),spine=10,neck=6,arm=(222,414),off=(-58,0),legs=(68,foot(4,-14,4),foot(2)),chain=(.36,-104,.03),coil=.2,src=(HIS,1)),
        e(122,0,open=(49,42),spine=3,neck=2,arm=(206,426),off=(-50,-12),legs=(72,foot(-20,-10),foot(24)),chain=(.32,-84,.02),coil=0),
        e(128,0,spine=-3,arm=(198,426),off=BALANCED['off'],legs=STANCE,chain=(.3,-90,0),coil=0,src=(HIS,8))], stance='balanced', canvas=2.3, cancel=33),
    # Paid in Full. He hauls the man in, a knee as he arrives, the iron forearm across his jaw. Then he stands up to his full height with everything he has over
    # his head and waits, long enough for a guard; and brings it down.
    'kasane.execution': clip('kasane.execution', [6,11,18], 'slash', [
        e(150,0,open=(60,74),spine=20,arm=(200,96),off=(-50,-14),legs=(57,foot(-40,-42),foot(31)),chain=HOOKED,hooked=1,taut=.6,limbs=KNEE,src=(HIS,3)),
        e(140,0,open=(56,60),spine=2,arm=(204,88),off=(-30,-8),legs=(62,foot(-36,-10),foot(35,16)),chain=HOOKED,hooked=1,taut=.8,limbs=KNEE,src=(MAGIC+'2H Magic Attack 05',20)),
        e(136,0,open=(42,28),spine=-12,arm=(208,84),off=(-94,-14),legs=(62,foot(-32),foot(38,24)),chain=HOOKED,hooked=1,taut=1,limbs=KNEE),
        e(136,0,open=(30,0),spine=-20,arm=(210,84),off=(-142,-6),legs=(59,foot(-31),foot(40,28)),chain=HOOKED,hooked=1,taut=1,limbs=KNEE,src=(MAGIC+'2H Magic Attack 05',36)),
        e(136,0,open=(36,16),spine=-6,arm=(210,86),off=(-104,2),legs=(62,foot(-31,-6),foot(34,12)),chain=HOOKED,hooked=1,taut=1,limbs=KNEE),
        e(134,0,open=(26,2),spine=2,arm=(210,84),off=(-138,6),legs=(66,foot(-29,-36),foot(21)),chain=HOOKED,hooked=1,taut=.6,limbs=KNEE,src=(KICK,14)),
        e(138,0,open=(12,8),spine=-6,arm=(206,86),off=(-120,14),legs=(84,None,foot(-6,-8)),aims=dict(RightUpLeg=0,RightLeg=-112,RightFoot=-64),chain=(.2,-80,.02),limbs=KNEE,src=(KICK,18)),
        e(140,0,open=(8,2),spine=-13,arm=(206,88),off=(-126,10),legs=(87,None,foot(-7,-16)),aims=dict(RightUpLeg=9,RightLeg=-108,RightFoot=-60),chain=(.24,-100,.02),limbs=KNEE),
        e(136,0,open=(20,8),spine=-3,arm=(208,86),off=(-120,30),legs=(84,None,foot(-6)),aims=dict(RightUpLeg=-14,RightLeg=-100,RightFoot=-52),chain=(.28,-96,.02),limbs=KNEE),
        e(134,0,open=(22,-6),spine=3,arm=(208,84),off=(-172,66),legs=(68,foot(18,6),foot(-20,-20)),chain=(.3,-88,0),limbs=KNEE,src=(AXE+'backhand',7)),
        e(136,0,open=(18,-14),spine=-3,arm=(210,86),off=(-188,78),legs=(64,foot(23),foot(-26,-26)),chain=(.3,-92,0),limbs=KNEE),
        e(146,0,open=(56,76),spine=10,arm=(200,96),off=(-54,60),legs=(64,foot(27),foot(-33,-40)),chain=(.3,-70,.02),limbs=FOREARM,src=(HIS,3)),
        e(148,0,open=(60,84),spine=14,arm=(200,98),off=(-48,50),legs=(62,foot(27),foot(-34,-42)),chain=(.3,-60,.02),limbs=FOREARM),
        e(146,0,open=(52,62),spine=9,arm=(198,96),off=(-38,40),legs=(66,foot(22),foot(-28,-36)),chain=(.3,-78,0),limbs=None),
        e(140,0,open=(46,46),spine=-1,arm=(176,94),off=(30,74),legs=(80,foot(-4),foot(2,-16,6)),chain=(.3,-92,0),limbs=None,hands='both',src=(CHOP,62),taut=1),
        e(150,0,open=(46,46),spine=-7,arm=(140,96),off=(84,92),legs=(90,foot(-18,-16),foot(18,6)),chain=(.3,-94,0),limbs=None,hands='both',src=(CHOP,66),taut=1),
        e(156,0,open=(48,50),spine=-12,neck=2,arm=(128,96),off=(98,102),legs=(94,foot(-16,-24),foot(18)),chain=(.3,-88,0),limbs=None,hands='both',src=(CHOP,70),taut=1),
        e(161,0,open=(48,52),spine=-16,neck=5,arm=(126,102),off=(102,106),legs=(93,foot(-18,-20),foot(26,16,5)),chain=(.3,-92,0),limbs=None,hands='both',taut=1),
        e(24,0,open=(8,-14),spine=12,arm=(-34,48),off=(-40,42),legs=(63,foot(-39,-43),foot(33)),chain=(.3,-60,.03),limbs=None,hands='both',src=(CHOP,82)),
        e(4,0,open=(6,-15),spine=25,arm=(-33,-18),off=(-36,-28),legs=(45,foot(-40,-47),foot(33)),chain=(.3,-100,.02),limbs=None,hands='both'),
        e(-7,0,open=(4,-18),spine=30,neck=-4,arm=(-60,-44),off=(-58,-48),legs=(36,foot(-37,-51),foot(32)),chain=(.24,-50,0),limbs=None,hands='both',ground='body',src=(CHOP,88)),
        e(-9,0,open=(5,-17),spine=32,neck=-6,arm=(-62,-44),off=(-60,-48),legs=(33,foot(-36,-52),foot(32)),chain=(.24,-44,0),limbs=None,hands='both',ground='body'),
        e(-8,0,open=(7,-14),spine=29,neck=-4,arm=(-61,-43),off=(-60,-46),legs=(35,foot(-36,-51),foot(32)),chain=(.24,-48,0),limbs=None,hands='both',ground='body'),
        e(-6,0,open=(18,2),spine=22,neck=-6,arm=(-64,-36),off=(-70,-38),legs=(44,foot(-35,-42),foot(32)),chain=(.28,-70,0),limbs=None,hands='both',src=(CHOP,100)),
        e(50,0,open=(36,26),spine=15,arm=(10,30),off=(-60,-26),legs=(60,foot(-30,-20),foot(30)),chain=(.3,-94,0),limbs=None),
        e(98,0,open=(46,38),spine=4,arm=(124,54),off=(-52,-20),legs=(70,foot(-26,-4),foot(27)),chain=(.3,-88,0),limbs=None),
        stand(BALANCED,chain=(.3,-90,0),limbs=None,src=(HIS,8))], stance='balanced', enter=False, cancel=21),
}
