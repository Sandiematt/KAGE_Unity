"""Kasane's ordinary attacks: his normal moves, his close quarters and his two shoves. The list is docs/act2-sprite-moves/kasane.md, the rows marked `attacks`.
Fields: moves.py, and the first lines of kasane_parts.py for the chain (cast, swing, bow, taut, coil, whip, roll).

Every exposure is a row, as in kasane_arts.py, and clip() turns the rows into those fields. MOVES holds the move each clip is made for, as the C# has it: its frames,
its hit windows, how far it carries him, and for the one cast the keys of its chain. From them clip() works out at which frame the game brings each exposure on show,
and that gives
- the time of the exposure (half the frame: a take counts 30 a second), so that cloth and chain swing as long as he stands
- where his feet are. on() says where a foot stands on the street, in mm from his hips on frame 0, and what the move has carried him by then comes off it: a foot
  that keeps its number keeps its place on the deck
A row is e(blade, hook, yaw, ...):
  blade   the angle of the sickle's handle, 0 ahead and 90 up. The game's hit line runs to the point of the hook, 37 degrees lower with hook 0 (the hook on the
          lower side) and 37 higher with hook 1
  yaw     how far the handle is turned toward the camera: 180 has it behind him, and on the way there it passes in front of us
  open    how far hips and chest are turned to the camera. A high chest brings the left shoulder, the casting one, forward
  spine   how far he is bowed. Below 0 he leans back. neck the same for his neck. He looks level all the while
  nod     a clip with a nod in it bows the head by itself, so many degrees down whatever his back does (0 is level, below 0 is up), and gaze turns it to the camera
  arm     his sickle arm: (upper arm, forearm) in degrees. off his chain arm. None is the take's own
  push    (right, left): how far each shoulder is thrust ahead, 0 to 1. The last hand's breadth of a blow
  legs    (height of his hips, near foot, far foot): the height in hundredths of his leg, each foot on(mm, lean, off the deck). None is the take's own
  aims    {bone: angle} for a leg that stands on nothing
  src     (take, frame) of the body under it all. A row without one lets the take between its neighbours play on
  hold    so many exposures in this one pose, which breathes
  chain   (length, angle, bow) of the weight, in metres of the skeleton and degrees, or 'hang': it hangs from his fist and swings. Left out it is what the move's
          keys say, and without keys it hangs: wound up in The Ledger, on LET metres of chain in Balanced Accounts
  land    True: the weight is where the game has it, whatever his fist does. For the blow of a cast and for as long as it flies
Any other name is a clip field of that exposure.
"""
from math import acos, atan2, cos, degrees, hypot, radians, sin

from characters.kasane import CLIPS as FIGURE           # his Idle: kasane.py asks for this file after it
from characters.kasane_states import CLIPS as STATES     # and the other stance

BODY = 1.36                                     # his body scale: a hit point in metres of the street is one of the skeleton's times this
METRE = 49.24                                   # mm here to one metre of the game's skeleton (kasane.py)
STREET = METRE/BODY                             # and to one metre of the street
THIGH, SHIN, ANKLE = 20.18*1.22, 18.69, 5.9     # his legs as they are drawn, and how high the ankle is over the sole
SOCKET, FLAT = 2.8, -42.8                       # his hip sockets hang about this far below his hips. FLAT: where the foot bone points on a flat sole
HEEL, TOE = (-4.8,-ANKLE), (7.8,-ANKLE)

HIS = 'Pro Melee Axe Pack/standing idle'
AXE = 'Pro Melee Axe Pack/standing melee attack '
KICK = AXE+'kick ver. 2'
MAGIC = 'Pro Magic Pack/Standing '
GREAT = 'Great Sword Pack/great sword '

# The moves of the C#: frames, hit windows, where it carries him (first frame, last, metres of the street), and for a cast the keys of its chain (frame, metres,
# angle, bow, spin, ease) and where the skeleton has the casting fist, by frame.
MOVES = {
    'kasane.tally': (49, [(19,24)], [(9,18,.42),(32,44,-.10)]),
    'kasane.upstroke': (57, [(19,25)], [(12,18,.26),(36,50,-.16)]),
    'kasane.finalNotice': (57, [(19,25)], [(10,18,.20),(34,46,-.20)]),
    'kasane.countersign': (73, [(19,23),(36,41)], [(10,18,.28),(28,35,.14),(48,64,-.30)]),
    'kasane.dottedLine': (81, [(19,23),(44,49)], [(10,18,.24),(32,43,.18),(57,73,-.30)]),
    'kasane.debit': (53, [(20,25)], [(8,19,.56),(35,47,-.10)]),
    'kasane.collateral': (77, [(20,24),(39,45)], [(10,19,.36),(32,39,.16),(54,70,-.32)]),
    'kasane.deadWeight': (84, [(20,24),(46,52)], [(10,19,.34),(34,45,.18),(60,76,-.32)]),
    'kasane.foreclosure': (59, [(20,26)], [(12,20,.26),(34,48,-.24)]),
    'kasane.strungUp': (62, [(20,27)], [], [
        (5,.42,-90,.1,0,'OutQuad'), (17,.46,-150,.12,0,'OutQuad'), (20,1.14,0,0,0,'OutExpo'), (22,1.16,8,0,0,'OutQuad'), (27,1.2,62,0,0,'Linear'), (40,.8,20,-.12,0,'OutQuad'), (54,.38,-70,0,0,'OutQuad')],
        {20:(.59,1.157), 22:(.59,1.157), 24:(.538,1.245), 26:(.414,1.499), 27:(.274,1.626), 36:(.256,1.646), 40:(.267,1.625), 48:(.311,1.395), 57:(.26,1.0)}),
}
# How the takes turn his pelvis, by frame, as quaternions over (ahead, up, to his right), and where his hip sockets are on it, mm: the near one, then the far one. The
# renderer leaves the sockets where the take has them however far hips and chest are turned (open_stance), so his feet are aimed from there.
HIPS = (3.00,-3.02,7.70), (3.00,-3.02,-7.70)
TAKES = {
    'Great Sword Pack/great sword attack': {8:(.903,-.075,-.393,.156), 11:(.901,-.098,-.397,.148), 14:(.956,-.057,-.271,.095), 17:(.961,-.021,-.273,.038), 18:(.965,-.031,-.257,.031)},
    'Great Sword Pack/great sword crouching': {5:(.937,-.034,-.346,-.020)},
    'Great Sword Pack/great sword slash': {10:(.976,.042,-.204,.056), 13:(.985,.037,-.158,.054), 16:(.984,-.026,-.141,.103), 19:(.992,-.029,.057,.111), 22:(.972,.033,.225,.051), 25:(.968,.042,.246,.029), 28:(.982,.030,.178,.053)},
    'Pro Melee Axe Pack/standing idle': {1:(.904,.014,-.427,.029), 4:(.903,.012,-.429,.032), 7:(.899,.012,-.437,.030), 8:(.897,.012,-.440,.030)},
    'Pro Melee Axe Pack/standing melee attack backhand': {7:(.799,.001,-.601,.017), 10:(.667,-.005,-.745,-.017), 13:(.626,.016,-.777,-.066), 16:(.642,.047,-.758,-.111), 19:(.739,.081,-.651,-.153), 22:(.875,.101,-.456,-.131), 25:(.974,.095,-.203,-.012), 26:(.989,.096,-.106,.022)},
    'Pro Melee Axe Pack/standing melee attack downward': {12:(.899,.016,-.417,.132), 15:(.957,.016,-.268,.112), 18:(.995,.007,-.075,.064), 21:(.996,-.004,.085,-.013), 24:(.988,-.003,.154,.020), 27:(.997,-.002,.072,-.002)},
    'Pro Melee Axe Pack/standing melee attack horizontal': {12:(.811,.049,-.583,.012), 15:(.834,.063,-.548,-.018), 18:(.894,.083,-.437,-.052), 21:(.968,.094,-.231,-.040), 24:(.996,.082,.016,.035), 27:(.932,.104,.319,.135), 30:(.903,.149,.372,.154), 33:(.870,.171,.445,.124), 35:(.859,.171,.467,.119)},
    'Pro Melee Axe Pack/standing melee attack kick ver. 2': {17:(.979,-.038,.003,.202), 20:(.960,-.074,.116,.246), 23:(.939,-.124,.153,.282), 26:(.967,-.086,.084,.225), 28:(.985,-.047,-.010,.165)},
    'Unarmed/Uppercut': {16:(.660,-.192,-.686,.239)},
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


def carried(travel, f):
    """How far the move has carried him by a frame, mm (MoveDef.Travel)."""
    return STREET*sum(metres*min(1,max(0,(f-a+1)/(b-a+1))) for a,b,metres in travel)


def shown_at(k, total, hits, strikes, count):
    """The frame of the move at which the game brings exposure k on show: exposure() of played.py turned round."""
    start = at = 0
    for (a,b),s in zip(hits,strikes):
        if k<s:
            return start+(a-start)*(k-at)/(s-at)
        if k<s+2:
            return a+(b+1-a)*(k-s)/2
        start, at = b+1, s+2
    return start+(total-start)*(k-at)/(count-at)


def carry(idle, hips):
    """How he stands in one of his stances, from its idle: sickle arm, chain arm, blade, hook, yaw and spine. hips: their height, in hundredths of his leg."""
    first = lambda v: v[0] if isinstance(v,list) else v
    arms = {side:tuple(first(idle['point'][side+bone][0]) for bone in ('Arm','ForeArm')) for side in ('Right','Left')}
    return dict(arm=arms['Right'], off=arms['Left'], blade=first(idle['blade']), hook=first(idle['roll']), yaw=first(idle['weapon_yaw']), spine=first(idle['bend']['Spine']),
                legs=(hips,-idle['stand']['back'],idle['stand']['front']))


LEDGER, BALANCED = carry(FIGURE['Idle'],76), carry(STATES['Idle@balanced'],79)
LET = .63           # metres of chain under his fist in Balanced Accounts


def leg(x, z):
    """The angles of thigh and shin that put an ankle x mm ahead of its hip socket and z mm above it, the knee forward."""
    d = min(hypot(x,z),(THIGH+SHIN)*.994)
    at, knee = atan2(z,x), acos(max(-1,min(1,(THIGH**2+d*d-SHIN**2)/(2*THIGH*d))))
    shin = degrees(atan2(d*sin(at)-THIGH*sin(at+knee),d*cos(at)-THIGH*cos(at+knee)))
    return degrees(at+knee), shin-360 if shin>0 else shin


def on(x, lean=0, up=0):
    """A foot whose flat ankle stands x mm ahead of where his hips were on frame 0. lean below 0 has him on the ball of the foot, above 0 on the heel."""
    px, pz = HEEL if lean>0 else TOE
    c, s = cos(radians(lean)), sin(radians(lean))
    return x+px-(px*c-pz*s), up-(px*s+pz*c), lean


def filled(keys):
    """The keys with every None replaced by the nearest one given, so that an angle does not wander while its weight is 0."""
    given = [i for i,k in enumerate(keys) if k is not None]
    return [keys[min(given,key=lambda g:(abs(g-i),g))] for i in range(len(keys))]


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


def sockets(source, time):
    """Where his hip sockets are at a moment of a splice: (near ahead, near up, far ahead, far up), mm from his hips."""
    turns = []
    for path,frame,share in under(source,time):
        at = sorted(TAKES.get(path,{0:(1,0,0,0)}).items())
        pair = next(((a,b) for a,b in zip(at,at[1:]) if a[0]<=frame<=b[0]),(at[0],at[0]) if frame<at[0][0] else (at[-1],at[-1]))
        (a,p), (b,q) = pair
        turns.append((between(p,q,(frame-a)/max(1,b-a)),share))
    w, x, y, z = turns[0][0] if len(turns)==1 else between(turns[0][0],turns[1][0],turns[1][1])
    ahead, up = (1-2*(y*y+z*z),2*(x*y-w*z),2*(x*z+w*y)), (2*(x*y+w*z),1-2*(x*x+z*z),2*(y*z-w*x))
    return tuple(sum(a*b for a,b in zip(way,socket)) for socket in HIPS for way in (ahead,up))


STRETCH = .985*(THIGH+SHIN)     # as long as a leg he stands on gets
KNEE_UP = 7.6       # mm a knee keeps over the deck: the cup on it is that thick


def reached(foot, high, ahead, up):
    """A foot he stands on, dragged in under him as far as its leg needs. ahead and up are its hip socket, from his hips, which are high over the deck."""
    most = max(0,STRETCH**2-(foot[1]-high-up)**2)**.5
    return (max(ahead-most,min(ahead+most,foot[0])),*foot[1:])


def footing(keys, gone, hips):
    """The point fields of both legs from the rows' legs. gone is how far the move has carried him at each, hips where his sockets are. A crouch goes no lower than
    his rear knee lets it, and a foot is no further from him than its leg reaches."""
    rows = []
    for (high,*feet),g,at in zip(keys,gone,hips):
        feet, at = [f and (f[0]-g,*f[1:]) for f in feet], (at[:2],at[2:])
        h = high/100*(THIGH+SHIN)+ANKLE+SOCKET
        aimed = lambda: [f and (*leg(f[0]-x,f[1]-h-z),f[2]) for f,(x,z) in zip([f and reached(f,h,*a) for f,a in zip(feet,at)],at)]
        while any(a and h+z+THIGH*sin(radians(a[0]))<KNEE_UP for a,(_,z) in zip(aimed(),at)):
            h += .1
        rows.append(aimed())
    out = {}
    for w,side in enumerate(('Right','Left')):
        own = [row[w] for row in rows]
        used = [int(bool(k)) for k in own]
        for i,bone in enumerate(('UpLeg','Leg')):
            out[side+bone] = [round(k[i],1) for k in filled(own)],used
        out[side+'Foot'] = [round(FLAT+k[2],1) for k in filled(own)],used
    return out


def aim(side, keys, weight=.94):
    used = [(k[2] if len(k)>2 else weight) if k else 0 for k in keys]
    return {side+bone:([k[i] for k in filled(keys)],used) for i,bone in enumerate(('Arm','ForeArm'))}


def e(blade, hook=0, yaw=0, open=(50,43), spine=0, neck=0, nod=0, gaze=2, arm=None, off=None, legs=None, aims=None, src=None, hold=1, chain=None, push=(0,0), **more):
    return dict(push=push, blade=blade, roll=hook, yaw=yaw, open=open, spine=spine, neck=neck, nod=nod, gaze=gaze, arm=arm, off=off, legs=legs, aims=aims or {}, src=src, hold=hold, chain=chain, more=more)


def stand(how=LEDGER, gone=0, src=(HIS,1), arm=None, off=None, blade=None, **more):
    """His stance: where a clip leaves from and settles. gone: metres the whole move has carried him. arm, off, blade: the same angles, counted on from where they are."""
    high, near, far = how['legs']
    return e(blade if blade is not None else how['blade'],how['hook'],how['yaw'],spine=how['spine'],arm=arm or how['arm'],off=off or how['off'],
             legs=(high,on(near+gone*STREET),on(far+gone*STREET)),src=src,**more)


LEVEL = 80          # where his crown points while he looks level
PLAIN = dict(ground='foot', whip=0, taut=0, limbs=None, coil=None, before=0, slide=0, left='fist')          # what a row has that doesn't say


def clip(id, strikes, kind, rows, **fields):
    total, hits, travel, keys, hands = (*MOVES[id],None,None)[:5]
    balanced = fields.get('stance')=='balanced'
    count = sum(r['hold'] for r in rows)
    rows = [r for r in rows for _ in range(r['hold'])]
    first = [i for i,r in enumerate(rows) if not i or rows[i-1] is not r]
    seen, times = [], []
    for i,r in enumerate(rows):
        if i in first:
            now = shown_at(i,total,hits,strikes,count)
        seen.append(now)
        times.append(round(now/2,2))
    times[0], times[-1] = 0, round(times[-1])        # the renderer counts the cloth in whole frames from the first exposure to the last
    source = [(times[i],*rows[i]['src']) for i in first if rows[i]['src']]
    column = lambda name: [r[name] for r in rows]
    point = {**aim('Right',column('arm')), **aim('Left',column('off')), **footing(column('legs'),[carried(travel,f) for f in seen],[sockets(source,t) for t in times])}
    for i,row in enumerate(rows):
        for bone,angle in row['aims'].items():
            angles, used = point.setdefault(bone,([angle]*len(rows),[0]*len(rows)))
            angles[i], used[i] = angle, 1
    spec = dict(source=source, frames=times, strikes=strikes, kind=kind, blade=column('blade'), weapon_yaw=column('yaw'), roll=column('roll'), breathe=True,
                stance_yaw=[r['open'][0] for r in rows], chest_yaw=[r['open'][1] for r in rows], bend=dict(Spine=column('spine')),
                point={bone:v for bone,v in point.items() if any(v[1])})
    if any(any(p) for p in column('push')):
        spec['point'] = {**{side+'Shoulder':(0,[p[i] for p in column('push')]) for i,side in enumerate(('Right','Left'))}, **spec['point']}
    if any(column('nod')):
        # the head by itself: how far it is bowed, whatever his back does, and where it looks
        spec.update(head='free',head_yaw=column('gaze'))
        spec['point']['Head'] = [LEVEL-n for n in column('nod')],1
    if any(column('neck')):
        spec['bend']['Neck'] = column('neck')
    if balanced or any(column('chain')):
        flight, land = [], []
        for r,f in zip(rows,seen):
            c = r['chain'] or (chain_at(keys,f) if keys else (LET,-90,0) if balanced else None)
            flight.append(None if c=='hang' else c)
            at = r['more'].get('land')
            if at is True:
                # where the game has the weight: the fist of the skeleton and the chain from it
                (x,y), (metres,angle,_) = hand_at(hands,f), chain_at(keys,f)
                at = x+metres*cos(radians(angle)), max(.05/BODY,y+metres*sin(radians(angle)))
            land.append(at and (round(at[0]*BODY,3),round(at[1]*BODY,3)))
        spec.update(cast=[c and round(c[0]*METRE,1) for c in flight], swing=[c and round(c[1],1) for c in flight], bow=[c and round(c[2]*METRE,1) for c in flight])
        spec['mean'] = None         # render.py takes a clip with a swing for a loop, and would turn him by its average instead of to his open
        if any(land):
            spec['land'] = land
    for name in sorted({name for r in rows for name in r['more']}-{'land'}):
        spec[name] = [r['more'].get(name,PLAIN.get(name)) for r in rows]
    if balanced:
        spec.setdefault('coil',0)
    return {**spec, **fields}


# What lands
FOREARM, RING, ELBOW, STAMP = ('LeftForeArm',.72), ('RightHand',.83), ('LeftArm',1.), ('LeftFoot',.5)
KNEE, HORNS, IRON = ('RightUpLeg',1.22), ('HeadTop_End',-1.6), ('LeftHand',.9)
BOTH = [('LeftHand',.8),('RightHand',.8)]

CLIPS = {
    # ==== The Ledger ================================================================================================================================
    # He sinks onto the back foot behind the wound arm, and the sickle goes out of sight past his hip. A step, and it comes round level at the belt, his chest open
    # and the wound arm across it, and on to the far side of him.
    'kasane.tally': clip('kasane.tally', [6], 'slash', [
        stand(),
        e(-14,.8,60,open=(48,42),spine=4,arm=(-126,-66),off=(-40,44),legs=(70,on(-27,-6,1.5),on(26))),
        e(-4,.3,142,open=(54,58),spine=5,arm=(-144,-136),off=(-30,30),legs=(64,on(-30),on(26)),src=(AXE+'horizontal',12)),
        e(-8,0,168,open=(58,70),spine=4,arm=(-154,-164),off=(-22,28),legs=(60,on(-30),on(26,4))),
        e(-10,0,174,open=(60,76),spine=5,arm=(-158,-172),off=(-16,26),legs=(58,on(-30,-4),on(34,14,2))),
        e(-11,0,178,open=(60,80),spine=8,arm=(-162,-178),off=(-12,22),legs=(55,on(-30,-14),on(42,18,2.5)),src=(AXE+'horizontal',18)),
        e(21,0,6,open=(24,-10),push=(.6,0),spine=20,arm=(7,10),slide=4,off=(-86,26),legs=(56,on(-21,-42),on(44)),src=(AXE+'horizontal',27)),
        e(26,0,-28,open=(16,-20),push=(.6,0),spine=20,arm=(12,20),slide=4,off=(-94,18),legs=(56,on(-21,-43),on(44))),
        e(20,0,-54,open=(10,-26),push=(.3,0),spine=18,arm=(3,18),off=(-108,6),legs=(57,on(-21,-42),on(44)),src=(AXE+'horizontal',35)),
        e(6,.1,-62,open=(10,-28),spine=16,arm=(-24,10),off=(-116,-8),legs=(59,on(-20,-36),on(44))),
        e(4,.5,-46,open=(24,-4),spine=9,arm=(-58,0),off=(-104,-10),legs=(65,on(-18,-24,1),on(44))),
        e(-2,.9,-20,open=(38,24),spine=4,arm=(-86,-22),off=(-66,32),legs=(71,on(-15,-10,1),on(41.5,4,.8))),
        e(-16,1,2,open=(48,39),spine=-1,arm=(-87,-41),off=(-48,48),legs=(75,on(-12.4),on(37.6))),
        stand(gone=.32,src=(HIS,8))], cancel=9),
    # Down over the back leg, his forearm before his face and the hook behind his knee with its edge up. Then he stands up through it, on to his toes.
    'kasane.upstroke': clip('kasane.upstroke', [6], 'slash', [
        stand(),
        e(-14,1,50,open=(48,40),spine=13,arm=(-122,-62),off=(-36,56),legs=(62,on(-29,-10,2),on(26))),
        e(-6,1,126,open=(52,54),spine=24,neck=-6,arm=(-132,-120),off=(-24,58),legs=(50,on(-34,-18),on(26)),src=(GREAT+'crouching',5)),
        e(-10,1,160,open=(56,64),spine=30,neck=-9,arm=(-140,-148),off=(-14,66),legs=(43,on(-35,-23),on(26))),
        e(-14,1,172,open=(58,70),spine=35,neck=-12,arm=(-147,-160),off=(-8,71),legs=(39,on(-35,-26),on(30,8,1))),
        e(-17,1,180,open=(60,76),spine=40,neck=-15,arm=(-154,-170),off=(-2,76),legs=(36,on(-35,-30),on(37,10,1.5))),
        e(-31,1,4,open=(10,-20),spine=14,arm=(-16,-8),off=(-138,-110),legs=(58,on(-32,-44),on(41)),src=(AXE+'backhand',26)),
        e(-20,1,2,open=(4,-26),spine=6,arm=(4,14),off=(-142,-116),legs=(70,on(-27,-46),on(41))),
        e(44,1,-6,open=(24,32),spine=-10,arm=(98,100),off=(-134,-108),legs=(84,on(-19,-48),on(40,-8)),src=(HIS,4)),
        e(54,1,-10,open=(28,40),spine=-14,neck=-4,arm=(108,109),off=(-130,-104),legs=(86,on(-17,-50),on(40,-12))),
        e(52,1,-8,open=(28,38),spine=-13,neck=-4,arm=(105,107),off=(-126,-94),legs=(84,on(-18,-46),on(40,-8))),
        e(40,1,-2,open=(32,30),spine=-5,arm=(48,78),off=(-104,-34),legs=(80,on(-20,-30),on(39))),
        e(8,1,4,open=(36,26),spine=2,arm=(-50,4),off=(-66,30),legs=(74,on(-22,-10),on(35,4,.8))),
        e(-13,1,6,open=(47,40),spine=0,arm=(-84,-38),off=(-48,49),legs=(74,on(-20.4),on(29.6))),
        stand(gone=.10,src=(HIS,8))], cancel=10),
    # The front foot draws in under him, the sickle out of the way behind his hip, and the knee comes up behind the wound arm and on up, like a stamp over the paper.
    # Then the heel, and all of him behind it.
    'kasane.finalNotice': clip('kasane.finalNotice', [6], 'kick', [
        stand(),
        e(-46,1,2,open=(46,36),spine=6,arm=(-134,-72),off=(-42,58),legs=(70,on(-24,-10),on(18,8,2.5))),
        e(-108,1,0,open=(36,28),spine=-2,arm=(-150,-110),off=(-34,62),legs=(82,None,on(12)),aims=dict(RightUpLeg=0,RightLeg=-104,RightFoot=-44),src=(KICK,17)),
        e(-122,1,0,open=(30,24),spine=-6,arm=(-154,-120),off=(-28,66),legs=(83,None,on(12)),aims=dict(RightUpLeg=24,RightLeg=-102,RightFoot=-18)),
        e(-128,1,0,open=(26,20),spine=-10,arm=(-156,-126),off=(-23,69),legs=(80,None,on(12)),aims=dict(RightUpLeg=36,RightLeg=-106,RightFoot=-8),src=(KICK,19)),
        e(-134,1,0,open=(22,16),spine=-15,arm=(-159,-132),off=(-17,73),legs=(76,None,on(12)),aims=dict(RightUpLeg=46,RightLeg=-110,RightFoot=2)),
        e(-120,1,0,open=(4,-8),spine=-22,arm=(-160,-136),off=(-60,40),legs=(88,None,on(12,-10)),aims=dict(RightUpLeg=-10,RightLeg=-14,RightFoot=66),src=(KICK,25)),
        e(-116,1,0,open=(0,-12),spine=-25,arm=(-160,-138),off=(-64,36),legs=(87,None,on(12,-14)),aims=dict(RightUpLeg=-11,RightLeg=-15,RightFoot=64)),
        e(-110,1,0,open=(4,-6),spine=-22,arm=(-156,-128),off=(-60,40),legs=(84,None,on(12,-6)),aims=dict(RightUpLeg=-7,RightLeg=-26,RightFoot=56),src=(KICK,28)),
        e(-86,1,0,open=(18,12),spine=-10,arm=(-146,-100),off=(-46,54),legs=(83,None,on(12)),aims=dict(RightUpLeg=14,RightLeg=-94,RightFoot=-28)),
        e(-46,1,2,open=(36,28),spine=4,arm=(-130,-66),off=(-46,54),legs=(76,on(-14,-30,4),on(12))),
        e(-26,1,4,open=(46,38),spine=5,arm=(-98,-52),off=(-47,50),legs=(70,on(-24,-4),on(20,10,2.5))),
        stand(src=(HIS,8))], limb=('RightFoot',.8), cancel=9),
    # Countersigned: the forearm with the iron on it folded up into the jaw, and the ring of the sickle into the ribs behind it.
    'kasane.countersign': clip('kasane.countersign', [5,10], 'palm', [
        stand(limbs=FOREARM),
        e(-40,1,4,open=(47,46),spine=3,arm=(-126,-64),off=(-50,92),legs=(70,on(-27,-8,1.5),on(26)),limbs=FOREARM),
        e(-92,1,2,open=(46,47),spine=0,arm=(-140,-94),off=(-45,118),legs=(65,on(-30,-4),on(26,6)),limbs=FOREARM),
        e(-108,1,0,open=(45,48),spine=-2,arm=(-145,-104),off=(-41,130),legs=(62,on(-31,-6),on(29,12,1.5)),limbs=FOREARM,src=(AXE+'backhand',7)),
        e(-114,1,0,open=(45,50),spine=-3,arm=(-147,-108),off=(-37,138),legs=(59,on(-31,-14),on(36,14,1.5)),limbs=FOREARM),
        e(-122,1,0,open=(60,76),push=(0,.5),spine=10,arm=(-150,-114),off=(-42,64),legs=(66,on(-29,-30),on(42)),limbs=FOREARM,src=(HIS,3)),
        e(-126,1,0,open=(64,84),push=(0,.5),spine=14,arm=(-152,-116),off=(-32,52),legs=(64,on(-29,-34),on(42)),limbs=FOREARM),
        e(-140,1,0,open=(58,72),spine=7,arm=(-160,-126),off=(-34,54),legs=(65,on(-28,-26),on(42)),limbs=RING),
        e(-154,1,0,open=(54,70),spine=-1,arm=(-172,-142),off=(-26,50),legs=(63,on(-25,-12,.6),on(43,8,.6)),limbs=RING),
        e(-164,1,0,open=(52,72),spine=-5,arm=(-182,-154),off=(-32,48),legs=(61,on(-23,-14),on(46,12,1)),limbs=RING,src=(AXE+'horizontal',18)),
        e(-166,1,-14,open=(2,-26),push=(.7,0),spine=22,arm=(-10,2),off=(-140,-110),legs=(58,on(-21,-40),on(46)),limbs=RING,src=(AXE+'horizontal',27)),
        e(-163,1,-16,open=(-6,-36),push=(.7,0),spine=26,arm=(-4,4),off=(-150,-120),legs=(56,on(-20,-42),on(46)),limbs=RING),
        e(-168,1,-14,open=(0,-28),push=(.4,0),spine=21,arm=(-16,2),off=(-146,-112),legs=(58,on(-20,-40),on(46)),limbs=RING),
        e(-130,1,-10,open=(18,2),spine=6,arm=(-60,4),off=(-120,-50),legs=(66,on(-19,-22,1),on(47)),limbs=RING),
        e(-62,1,0,open=(40,28),spine=4,arm=(-92,-40),off=(-68,30),legs=(71,on(-20,-4),on(39,4,1)),limbs=RING),
        e(-27,1,4,open=(48,39),spine=1,arm=(-89,-46),off=(-48,49),legs=(75,on(-19.7),on(30.3)),limbs=RING),
        stand(gone=.12,src=(HIS,8),limbs=RING)], moves=['kasane.contraEntry.answer'], cancel=12),
    # Sign here: his heel on the foot, and while the man looks down at it an elbow with the whole trunk on top.
    'kasane.dottedLine': clip('kasane.dottedLine', [5,10], 'palm', [
        stand(limbs=STAMP),
        e(-46,1,2,open=(48,40),spine=2,arm=(-134,-72),off=(-38,62),legs=(76,on(-22),on(22,-14,4)),limbs=STAMP),
        e(-106,1,0,open=(46,40),spine=-6,arm=(-150,-110),off=(-30,62),legs=(84,on(-15),None),aims=dict(LeftUpLeg=14,LeftLeg=-90,LeftFoot=-24),limbs=STAMP,src=(KICK,17)),
        e(-120,1,0,open=(46,42),spine=-10,arm=(-154,-120),off=(-24,65),legs=(86,on(-16,-4),None),aims=dict(LeftUpLeg=30,LeftLeg=-92,LeftFoot=-16),limbs=STAMP),
        e(-126,1,0,open=(45,44),spine=-15,arm=(-157,-126),off=(-18,68),legs=(88,on(-16,-14),None),aims=dict(LeftUpLeg=42,LeftLeg=-96,LeftFoot=-8),limbs=STAMP),
        e(-116,1,0,open=(40,30),spine=14,arm=(-150,-112),off=(-46,44),legs=(66,on(-16,-26),on(39)),limbs=STAMP,src=(HIS,3)),
        e(-114,1,0,open=(38,28),spine=18,arm=(-149,-110),off=(-50,42),legs=(62,on(-16,-28),on(39)),limbs=STAMP),
        e(-114,1,0,open=(46,46),spine=8,arm=(-149,-110),off=(-4,84),legs=(70,on(-16,-20),on(39)),limbs=ELBOW),
        e(-118,1,0,open=(50,56),spine=-8,arm=(-151,-114),off=(36,92),legs=(81,on(-15,-24),on(39)),limbs=ELBOW,src=(AXE+'downward',12)),
        e(-122,1,0,open=(52,60),spine=-15,arm=(-153,-118),off=(50,98),legs=(84,on(-14,-34),on(39)),limbs=ELBOW,src=(AXE+'downward',14)),
        e(-132,1,0,open=(58,80),spine=22,arm=(-160,-132),off=(-14,84),legs=(60,on(-14,-36),on(39)),limbs=ELBOW,src=(AXE+'downward',27)),
        e(-136,1,0,open=(62,86),spine=33,arm=(-162,-136),off=(-36,72),legs=(52,on(-14,-40),on(39)),limbs=ELBOW),
        e(-130,1,0,open=(60,82),spine=32,arm=(-160,-132),off=(-41,70),legs=(52,on(-14,-40),on(39)),limbs=ELBOW),
        e(-90,1,0,open=(55,62),spine=22,arm=(-146,-98),off=(-44,68),legs=(59,on(-15,-26),on(39)),limbs=ELBOW),
        e(-38,1,4,open=(48,40),spine=9,arm=(-106,-58),off=(-46,56),legs=(68,on(-18,-8,1),on(35,4,.8)),limbs=ELBOW),
        stand(gone=.12,src=(HIS,8),limbs=ELBOW)], cancel=13),

    # ==== Balanced Accounts =========================================================================================================================
    # The sickle goes on over his shoulder until it hangs down his back, the bare arm reaching for the man. A long stride, and it falls from the shoulder across the
    # chest to the knee, the weight streaming out behind him, and goes on round by the deck until it is over his shoulder again.
    'kasane.debit': clip('kasane.debit', [6], 'slash', [
        stand(BALANCED),
        e(150,0,0,open=(50,50),spine=-6,arm=(180,92),off=(-36,-4),legs=(77,on(-24),on(24)),chain=(LET,-76,0)),
        e(186,0,-6,open=(54,62),spine=-9,arm=(146,150),off=(-18,6),legs=(76,on(-24),on(25,8,.6)),chain=(LET,-64,.02),src=(GREAT+'slash',10)),
        e(212,0,-10,open=(56,70),spine=-12,arm=(124,186),off=(-6,12),legs=(74,on(-24),on(30,16,2.5)),chain=(LET,-78,.03)),
        e(222,0,-12,open=(57,74),spine=-14,arm=(116,196),off=(-2,14),legs=(71,on(-20,-12),on(37,18,3)),chain=(LET,-100,.03)),
        e(230,0,-12,open=(56,78),spine=-15,arm=(108,204),off=(2,14),legs=(66,on(-18,-28),on(45,16,2.5)),chain=(LET,-112,.02),src=(GREAT+'slash',17)),
        e(43,0,10,open=(10,-16),spine=22,neck=-4,arm=(15,14),off=(-172,-160),legs=(50,on(-18,-46),on(50)),chain=(LET,-206,-.06),src=(GREAT+'slash',23)),
        e(18,0,22,open=(10,-16),spine=32,neck=-6,arm=(-12,-9),off=(-176,-170),legs=(43,on(-18,-46),on(50)),chain=(LET,-172,-.06)),
        e(-10,0,30,open=(13,-10),spine=42,neck=-8,arm=(-44,-40),off=(-170,-164),legs=(39,on(-18,-46),on(50)),chain=(.56,-138,-.04),src=(GREAT+'slash',28)),
        e(-16,0,28,open=(17,-4),spine=42,neck=-8,arm=(-54,-44),off=(-160,-146),legs=(39,on(-18,-46),on(50)),chain=(.48,-114,.02)),
        e(-48,0,16,open=(24,8),spine=27,neck=-4,arm=(-84,-34),off=(-128,-86),legs=(57,on(-16,-34,1),on(50)),chain=(.36,-84,.02)),
        e(-116,0,6,open=(34,18),spine=15,arm=(-130,-106),off=(-90,-40),legs=(66,on(-11,-22,2),on(48)),chain=(.46,-66,0)),
        e(-184,0,0,open=(46,37),spine=2,arm=(-158,-200),off=(-58,-20),legs=(74,on(-7.3,-2),on(43,6,1)),chain=(.56,-84,-.02)),
        stand(BALANCED,gone=.46,src=(HIS,8),arm=(-162,-294),blade=-232)], stance='balanced', cancel=8),
    # The weight falls behind him to the deck and he after it, the sickle still over his shoulder. It comes out level at the height of a head and runs on up into the sky.
    'kasane.strungUp': clip('kasane.strungUp', [6], 'thrust', [
        stand(BALANCED,chain=(LET,-90,0)),
        e(130,0,open=(44,34),spine=6,arm=(197,70),off=(-84,-46),legs=(62,on(-29,-8,2),on(24)),chain=(.42,-98,.03)),
        e(133,0,open=(36,14),spine=13,neck=-4,arm=(196,74),off=(-148,-146),legs=(50,on(-34,-16),on(24)),chain=(.50,-124,.06),src=(GREAT+'crouching',5)),
        e(135,0,open=(30,2),spine=17,neck=-6,arm=(196,76),off=(-164,-168),chain=(.58,-138,.06),legs=(43,on(-35,-21),on(24,4))),
        e(136,0,open=(26,-6),spine=21,neck=-8,arm=(195,78),off=(-172,-178),chain=(.62,-145,.06),legs=(39,on(-35,-25),on(25,10,1))),
        e(137,0,open=(22,-14),spine=26,neck=-10,arm=(194,80),off=(-178,-186),chain=(.63,-151,.05),legs=(36,on(-35,-30),on(26,14,1))),
        e(140,0,open=(58,70),spine=2,arm=(204,96),off=(6,15),legs=(62,on(-34,-40),on(29)),whip=1,land=True,src=(HIS,3)),
        e(142,0,open=(60,72),spine=-5,arm=(206,104),off=(30,38),legs=(77,on(-31,-40),on(29)),whip=1,land=True),
        e(146,0,open=(58,68),spine=-14,neck=-6,arm=(208,112),off=(80,84),legs=(86,on(-26,-42),on(29,-4)),land=True,src=(HIS,5)),
        e(147,0,open=(57,66),spine=-16,neck=-7,arm=(208,113),off=(84,90),legs=(87,on(-25,-40),on(29,-6)),land=True),
        e(143,0,open=(55,62),spine=-13,neck=-5,arm=(206,104),off=(72,84),legs=(85,on(-25,-30),on(29)),land=True),
        e(138,0,open=(53,56),spine=-9,arm=(204,92),off=(38,62),legs=(83,on(-25,-14,1),on(27,4,.6))),
        e(134,0,open=(52,50),spine=-4,arm=(202,80),off=(-4,28),legs=(80,on(-24),on(24))),
        e(130,0,open=(51,46),spine=-4,arm=(199,70),off=(-34,-2),legs=(77,on(-24),on(24)),chain=(.56,-76,-.03)),
        stand(BALANCED,src=(HIS,8),chain=(LET,-90,0))], stance='balanced', canvas=2.7, cancel=11),
    # He takes hold of him and sinks, and the knee goes in under the ribs as he pulls him down on it. Then the horns go back, and the whole of his back brings them
    # down on what he holds.
    'kasane.collateral': clip('kasane.collateral', [5,10], 'palm', [
        stand(BALANCED,limbs=KNEE),
        e(130,0,open=(54,52),spine=1,arm=(198,70),off=(-28,12),legs=(75,on(-24,-4),on(24)),chain=(LET,-72,0),limbs=KNEE),
        e(132,0,open=(60,68),spine=8,arm=(198,74),off=(2,22),legs=(68,on(-26,-14,.6),on(24)),chain=(LET,-70,.02),limbs=KNEE),
        e(134,0,open=(62,74),spine=13,arm=(198,78),off=(12,18),legs=(63,on(-28,-26),on(24)),chain=(LET,-86,.02),limbs=KNEE),
        e(136,0,open=(56,70),spine=17,arm=(198,81),off=(14,8),legs=(59,on(-26,-42,.6),on(24)),chain=(LET,-98,0),limbs=KNEE,src=(HIS,4)),
        e(142,0,open=(-18,2),spine=-17,nod=6,arm=(196,98),off=(-40,-18),legs=(82,None,on(24,-10)),aims=dict(RightUpLeg=3,RightLeg=-134,RightFoot=-98),chain=(LET,-78,0),limbs=KNEE,src=(KICK,20)),
        e(146,0,open=(-24,-4),spine=-23,nod=8,arm=(194,104),off=(-42,-26),legs=(86,None,on(24,-16)),aims=dict(RightUpLeg=8,RightLeg=-130,RightFoot=-94),chain=(LET,-70,0),limbs=KNEE,src=(KICK,21)),
        e(146,0,open=(12,22),spine=-9,arm=(198,100),off=(-34,4),legs=(82,on(6,-40,6),on(24)),chain=(LET,-84,0),limbs=HORNS),
        e(149,0,open=(40,42),spine=-16,nod=-14,arm=(197,102),off=(-12,26),legs=(75,on(-11,-14),on(25,4,.5)),chain=(LET,-104,.02),limbs=HORNS,src=(HIS,5)),
        e(153,0,open=(44,48),spine=-25,nod=-26,arm=(193,108),off=(0,34),legs=(72,on(-14,-18),on(37,14,3)),chain=(LET,-96,.02),limbs=HORNS),
        e(162,0,open=(30,26),spine=46,nod=28,gaze=16,arm=(186,148),off=(-22,14),legs=(60,on(-15,-44),on(50)),chain=(LET,-70,0),limbs=HORNS),
        e(167,0,open=(28,24),spine=54,nod=33,gaze=20,arm=(182,156),off=(-34,12),legs=(56,on(-15,-46),on(50)),chain=(LET,-90,0),limbs=HORNS),
        e(164,0,open=(30,28),spine=51,nod=31,gaze=18,arm=(184,152),off=(-38,6),legs=(57,on(-15,-45),on(50)),chain=(LET,-108,0),limbs=HORNS),
        e(155,0,open=(38,36),spine=28,nod=14,gaze=8,arm=(190,124),off=(-48,-6),legs=(62,on(-15,-30),on(49)),chain=(LET,-98,0),limbs=HORNS),
        e(142,0,open=(46,42),spine=9,nod=3,arm=(196,90),off=(-52,-12),legs=(70,on(-16,-12,1),on(41,8,1.5)),chain=(LET,-80,0),limbs=HORNS),
        e(132,0,open=(49,43),spine=-2,arm=(198,72),off=(-47,-14),legs=(77,on(-16.8),on(31.2)),chain=(LET,-86,0),limbs=HORNS),
        stand(BALANCED,gone=.20,src=(HIS,8),limbs=HORNS)], stance='balanced', cancel=13),
    # The weight is closed in his left fist: once into the ribs from below, and once from over the helmet with both hands behind it. The sickle falls on forward and
    # goes back to his shoulder round by the deck, clear of his face.
    'kasane.deadWeight': clip('kasane.deadWeight', [5,10], 'palm', [
        stand(BALANCED,limbs=IRON),
        e(130,0,open=(44,32),spine=4,arm=(198,70),off=(-78,-24),legs=(70,on(-27,-8,1.5),on(24)),chain=(.3,-96,0),limbs=IRON),
        e(132,0,open=(34,10),spine=10,arm=(198,74),off=(-122,-70),legs=(62,on(-30,-6),on(24)),chain=(.09,-70,0),limbs=IRON,src=(AXE+'backhand',7)),
        e(134,0,open=(28,-6),spine=14,arm=(198,76),off=(-150,-98),legs=(56,on(-31,-10),on(27,10,1.5)),chain=(.09,-90,0),limbs=IRON),
        e(135,0,open=(24,-16),spine=19,arm=(197,78),off=(-164,-114),legs=(51,on(-32,-20),on(37,14,2)),chain=(.09,-110,0),limbs=IRON),
        e(140,0,open=(60,78),spine=6,arm=(202,92),off=(-54,-9),legs=(62,on(-30,-36),on(42.5)),chain=(.09,-9,0),limbs=IRON,src=('Unarmed/Uppercut',16)),
        e(142,0,open=(64,84),spine=4,arm=(204,96),off=(-45,3),legs=(64,on(-30,-38),on(42.5)),chain=(.09,3,0),limbs=IRON),
        e(148,0,open=(56,66),spine=-2,arm=(176,100),off=(26,80),legs=(78,on(-28,-28),on(42.5)),chain=(.09,84,0),limbs=BOTH),
        e(158,0,open=(50,50),spine=-11,arm=(120,98),off=(70,92),legs=(81,on(-17,-24,.6),on(42.5)),chain=(.09,90,0),limbs=BOTH,src=(AXE+'downward',12)),
        e(168,0,open=(50,48),spine=-18,arm=(100,100),off=(84,100),legs=(85,on(-14,-34),on(42.5,-6)),chain=(.09,100,0),limbs=BOTH,src=(AXE+'downward',14)),
        e(44,0,open=(30,28),spine=24,arm=(-2,-4),off=(0,-4),legs=(58,on(-16,-38),on(42.5)),chain=(.09,-30,0),limbs=BOTH,src=(AXE+'downward',27)),
        e(35,0,open=(30,28),spine=36,arm=(-24,-22),off=(-22,-24),legs=(51,on(-17,-42),on(42.5)),chain=(.09,-50,0),limbs=BOTH),
        e(28,0,2,open=(32,30),spine=38,arm=(-34,-28),off=(-34,-28),legs=(50,on(-17,-42),on(42.5)),chain=(.09,-60,0),limbs=BOTH),
        e(4,0,8,open=(36,32),spine=31,arm=(-58,-34),off=(-46,-26),legs=(53,on(-17,-32),on(42.5)),chain=(.3,-76,0),limbs=BOTH),
        e(-46,0,12,open=(40,34),spine=20,arm=(-94,-56),off=(-54,-20),legs=(61,on(-18,-18),on(42.5)),chain=(.5,-70,0),limbs=BOTH),
        e(-114,0,8,open=(45,38),spine=10,arm=(-130,-108),off=(-54,-16),legs=(69,on(-18,-8,1),on(39,8,1.5)),chain=(LET,-84,0),limbs=BOTH),
        e(-184,0,0,open=(49,43),spine=-1,arm=(-158,-200),off=(-48,-15),legs=(77,on(-16.8),on(31.2)),chain=(LET,-98,0),limbs=BOTH),
        stand(BALANCED,gone=.20,src=(HIS,8),arm=(-162,-294),blade=-232,limbs=BOTH)], stance='balanced', cancel=13),
    # Both fists to the chest with a span of chain drawn tight between them, folding over it until his rear knee is nearly down, and out with it off the back leg.
    # The chain between his hands keeps the length it has in the first exposure (Chain in costume.py), so it is taut there already: with the stance's slack in it, it
    # would hang in a knot.
    'kasane.foreclosure': clip('kasane.foreclosure', [6], 'palm', [
        stand(BALANCED,taut=1),
        e(148,.3,open=(47,46),spine=4,arm=(206,30),off=(-30,56),legs=(70,on(-26,-6,1),on(24)),chain=(.34,-86,0),taut=1),
        e(170,.7,-6,open=(46,46),spine=10,arm=(220,-10),off=(-26,68),legs=(64,on(-29,-6),on(24)),chain=(.09,70,0),taut=1,src=(GREAT+'attack',8)),
        e(184,1,-10,open=(45,48),spine=16,neck=-3,arm=(228,-34),off=(-23,68),legs=(57,on(-31,-14),on(24)),chain=(.09,78,0),taut=1),
        e(191,1,-12,open=(44,51),spine=23,neck=-6,arm=(233,-46),off=(-25,68),legs=(48,on(-33,-22),on(30,12,1.5)),chain=(.09,84,0),taut=1),
        e(196,1,-12,open=(43,54),spine=31,neck=-10,arm=(237,-54),off=(-28,66),legs=(41,on(-35,-30),on(36,12,1.5)),chain=(.09,88,0),taut=1,src=(GREAT+'attack',12)),
        e(188,1,-14,open=(30,32),push=(.5,.5),spine=24,arm=(324,-34),off=(50,62),legs=(57,on(-32,-42),on(42)),chain=(.09,60,0),taut=1,src=(GREAT+'attack',18)),
        e(190,1,-14,open=(28,30),push=(.5,.5),spine=28,arm=(327,-31),off=(53,62),legs=(55,on(-30,-44),on(42)),chain=(.09,60,0),taut=1),
        e(189,1,-14,open=(30,32),push=(.4,.4),spine=26,arm=(325,-34),off=(50,62),legs=(56,on(-29,-42),on(42)),chain=(.09,60,0),taut=1),
        e(194,1,-10,open=(34,34),spine=17,arm=(318,-32),off=(16,54),legs=(61,on(-28,-32),on(42)),chain=(.09,56,0),taut=1),
        e(170,.7,-4,open=(40,38),spine=6,arm=(276,10),off=(-20,34),legs=(68,on(-26,-14,.6),on(38)),chain=(.3,-70,0),taut=1),
        e(142,.2,open=(47,42),spine=-1,arm=(226,54),off=(-44,-4),legs=(75,on(-23.3),on(30,6,1)),chain=(.54,-96,0),taut=.4),
        stand(BALANCED,gone=.02,src=(HIS,8))], stance='balanced', limb=BOTH, cancel=9),
}
