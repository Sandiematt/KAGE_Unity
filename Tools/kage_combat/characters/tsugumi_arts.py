"""Tsugumi's arts: everything that comes from TsugumiAbilities.cs. The plan of every move is docs/act2-sprite-moves/tsugumi.md.
Fields: moves.py and the first lines of tsugumi_parts.py.

A clip is written as keys in the time of the fight, 60 frames a second, the numbers of the C#. art() lays the exposures where the game will show them: evenly
up to a hit window, two through each window, evenly through the recovery, and evenly over the whole of a move that only throws. So what a key says for
frame 24 is on the screen on frame 24, and cloth and veils swing in that time. Between keys every number runs along one smooth curve. A key is
k(frame, ...), and says only what changes there:
  src         (take, its frame): the trunk, and whatever no other field aims
  R L         her near and her far arm: (upper arm, forearm) in degrees up from ahead. None is the take's own
  rb lb       the angle of the knife in either hand. ry ly turn it toward the camera
  turn        (hips, chest) toward the camera: a high chest has the far shoulder ahead, a low one the near shoulder
  bow nod     how far spine and neck are bowed. Below 0 she leans back
  look gaze   how far her face is bowed, whatever her neck does (below 0 she looks up), and how far it is turned to the camera (2 is at him)
  hip         how high her hips are, mm. near, far: foot(ahead of her hips, lean, off the deck), STAY for a foot that stands where it stood at the key before,
              limb(thigh, shin, foot) for a leg in the air, None for the take's own
  flip        degrees the whole of her has gone over forwards. Arms, legs and knives are then written as if she stood upright
Any other name is a clip field with one number an exposure (wing, lid, roll, off_roll, wind), or one that steps (ground, carry, off_carry, left, right).
go is where the move carries her: [(from, to, metres)]. A foot that stands is held to the deck against it.
"""
from math import acos, atan2, cos, degrees, hypot, radians, sin

from characters.tsugumi import CLIPS as HERS        # tsugumi.py asks for this file last: her Idle is there, and the other stance if her states are

STAND = 'Pro Sword and Shield Pack/sword and shield idle'      # upright and quiet: the keys give the trunk its bow and its turn, the take its breath

METRE = 172/(1.07*1.26*5.12*1.9/2.98)       # millimetres of a metre of the fight, on her sheets
THIGH, SHIN, ANKLE, SOCKET = 20.18*1.34, 18.68, 5.76, 2.6       # her legs as they are drawn, how high the ankle is, and how far her hip sockets hang under her hips
KNEE = 5.2                                  # how high the middle of a knee is that rests on the deck
FLAT = -42.5                                # where the foot bone points when the sole is on the deck
HEEL, TOE = (-4.8,-ANKLE), (7.8,-ANKLE)
STAY = 'stay'


def foot(x, lean=0, up=0):
    """A foot whose flat ankle would stand x mm ahead of her hips. lean below 0 has her on the ball of it, above 0 on the heel. up is off the deck."""
    return x, lean, up


def limb(thigh, shin, sole):
    """A leg in the air: where thigh, shin and foot point, in degrees up from ahead."""
    return 'limb', thigh, shin, sole


def standing(hip, at):
    """Thigh, shin and foot of a leg from her hips to a foot()."""
    x, lean, up = at
    px, pz = HEEL if lean>0 else TOE
    c, s = cos(radians(lean)), sin(radians(lean))
    x, z = x+px-(px*c-pz*s), up-(px*s+pz*c)-(hip-SOCKET)
    d = min(hypot(x,z),(THIGH+SHIN)*.996)
    aim, knee = atan2(z,x), acos(max(-1,min(1,(THIGH**2+d*d-SHIN**2)/(2*THIGH*d))))
    shin = degrees(atan2(d*sin(aim)-THIGH*sin(aim+knee),d*cos(aim)-THIGH*cos(aim+knee)))
    return degrees(aim+knee), shin-360 if shin>60 else shin, FLAT+lean


def k(at, **said):
    return at, said


def curve(keys):
    """A smooth line through {frame: number}. It never overshoots, so what is held stands still."""
    f, v = zip(*sorted(keys.items()))
    d = [(v[i+1]-v[i])/(f[i+1]-f[i]) for i in range(len(f)-1)]
    m = [d[0] if d else 0]+[0 if a*b<=0 else 2*a*b/(a+b) for a,b in zip(d,d[1:])]+[d[-1] if d else 0]

    def at(x):
        if x<=f[0]:
            return v[0]
        for i in range(len(f)-1):
            if x<=f[i+1]:
                h = f[i+1]-f[i]
                t = (x-f[i])/h
                return v[i]*(1+2*t)*(1-t)**2+v[i+1]*t*t*(3-2*t)+h*(m[i]*t*(1-t)**2+m[i+1]*t*t*(t-1))
        return v[-1]
    return at


def exposures(total, hits, counts):
    """The frame of the fight on which each exposure comes up, and the exposures that strike. counts is how many lie before each window and after the last."""
    if not hits:
        return [total*i/counts[0] for i in range(counts[0])], []
    at, strikes, start = [], [], 0
    for (a,b),n in zip(hits,counts):
        at += [start+(a-start)*i/n for i in range(n)]
        strikes.append(len(at))
        at += [a,(a+b+1)/2]
        start = b+1
    n = counts[len(hits)]
    return at+[start+(total-start)*i/n for i in range(n)], strikes


def spread(total, hits):
    """How many exposures each part gets when a clip doesn't say: one for two or three frames of windup, one for three or four of recovery."""
    if not hits:
        return [max(8,round(total/2.6))]
    edges = [0]+[b+1 for _,b in hits]
    return [max(2 if i else 3,round((a-edges[i])/2.6)) for i,(a,_) in enumerate(hits)]+[max(3,round((total-edges[-1])/3.4))]


def legs(spec, said, shown, flip, gone):
    """The point fields of both legs. A foot goes from one place on the deck to the next, and one that stays there stands still against the travel of the move."""
    if not any(any(said(name).values()) for name in LEG):
        return
    high, whole = curve(said('hip')) if said('hip') else lambda f: 0, {}
    for name in LEG:
        place, given = {}, said(name)
        for f in sorted(given):
            if given[f]==STAY:
                place[f] = place[max(g for g in place if g<f)]
            elif given[f] and given[f][0]!='limb':
                place[f] = given[f][0]+gone(f), *given[f][1:]
        whole[name] = place, given

    def at(name, f):
        """Where a foot is at a frame: None while the leg is in the air, or on its way there."""
        place, given = whole[name]
        order = sorted(given)
        i = max((n for n,g in enumerate(order) if g<=f),default=0)
        j = min((n for n,g in enumerate(order) if g>=f),default=len(order)-1)
        if order[i] not in place or order[j] not in place:
            return None
        while i and order[i-1] in place: i -= 1
        while j+1<len(order) and order[j+1] in place: j += 1
        x, lean, up = (curve({g:place[g][n] for g in order[i:j+1]})(f) for n in range(3))
        return x-gone(f), lean, max(0,up)

    def hip(f):
        """Her hips at a frame, no lower than her knees allow: they rest on the deck and don't go into it."""
        z = high(f)
        feet = [spot for spot in (at(name,f) for name in LEG) if spot]
        while any(z-SOCKET+THIGH*sin(radians(standing(z,spot)[0]))<KNEE for spot in feet):
            z += .2
        return z
    for name,bones in LEG.items():
        place, given = whole[name]
        if not any(given.values()):
            continue
        angle = {f:standing(hip(f),at(name,f)) if f in place else given[f][1:] for f in given if given[f]}
        lines = [curve({f:a[i] for f,a in angle.items()}) for i in range(3)]
        on = curve({f:int(bool(v)) for f,v in given.items()})
        rows = [standing(hip(f),at(name,f)) if at(name,f) else tuple(c(f) for c in lines) for f in shown]
        for i,bone in enumerate(bones):
            spec['point'][bone] = [round(r[i]-b,2) for r,b in zip(rows,flip)], [round(on(f),2) for f in shown]


SPLIT = dict(R=('RightArm','RightForeArm'), L=('LeftArm','LeftForeArm'))
LEG = dict(near=('RightUpLeg','RightLeg','RightFoot'), far=('LeftUpLeg','LeftLeg','LeftFoot'))
NAMES = dict(rb='blade', lb='off_blade', ry='weapon_yaw', ly='off_yaw', gaze='head_yaw')
STEPS = ('ground','carry','off_carry','left','right')
FIRST = dict(ground='foot', carry='hand', off_carry='hand')      # what a step field is before the first key that names it
BACK = dict(Spine=.5, Spine1=.3, Spine2=.2)      # a bow bends the whole of her back
UPRIGHT = 86.4                              # where the axis of her head points when she looks level
FLICK = 4                                   # frames a knife takes to turn over in her hand: edge-on it is a needle
LEAD = dict(hips=1.6, chest=.8)     # frames her hips and her chest are ahead of the hands


def carried(idle):
    """What a key says for the stance of an idle."""
    of = lambda name, side: tuple(idle['point'][side+bone][0] for bone in ('Arm','ForeArm'))
    first = lambda v: v[0] if isinstance(v,list) else v
    return dict(R=of('R','Right'), L=of('L','Left'), rb=first(idle['blade']), lb=first(idle['off_blade']), ry=first(idle.get('weapon_yaw',0)), ly=first(idle.get('off_yaw',0)),
                turn=(first(idle.get('stance_yaw',50)),first(idle.get('chest_yaw',43))), bow=sum(first(idle.get('bend',{}).get(b,0)) for b in BACK), nod=first(idle.get('bend',{}).get('Neck',0)),
                wing=first(idle.get('wing',0)), roll=first(idle.get('roll',0)), off_roll=first(idle.get('off_roll',0)), lid=first(idle.get('lid',0)))


def on_feet(idle):
    s, aimed = idle['stand'], idle['point']
    if 'LeftUpLeg' in aimed:        # legs that are aimed, the far sole flat: so high are her hips over it
        thigh, shin = (aimed['Left'+bone][0] for bone in ('UpLeg','Leg'))
        thigh, shin = (v[0] if isinstance(v,list) else v for v in (thigh,shin))
        high = ANKLE-THIGH*sin(radians(thigh))-SHIN*sin(radians(shin))+SOCKET
    else:
        high = ANKLE+SOCKET+(((THIGH+SHIN)*s['reach'])**2-max(s['front'],s['back'])**2)**.5
    return dict(hip=high, near=foot(-s['back'],s.get('lean',0)), far=foot(s['front']))


def rest(at, stance=None, **more):
    """Her stance: where a clip leaves from and settles. Its angles are read the way round that is nearest to the key beside it."""
    idle = HERS.get('Idle@'+stance if stance else 'Idle') or HERS['Idle']
    return at, dict(carried(idle), **on_feet(idle), src=(idle['source'],1), rests=True, **more)


def art(total, hits, keys, go=(), counts=None, **fields):
    """The fields of a clip from its keys, for a move of so many frames with these hit windows [(from, to)]."""
    shown, strikes = exposures(total,hits,counts or spread(total,hits))
    keys = sorted(((f,dict(s)) for f,s in keys),key=lambda key:key[0])
    gone = lambda f: METRE*sum(m*max(0,min(1,(f-a)/(b-a))) for a,b,m in go)
    for i in (0,len(keys)-1):
        if keys[i][1].pop('rests',None):
            if any('look' in key for _,key in keys):
                keys[i][1].setdefault('look',0)
            turn_to(keys,i,1 if i==0 else -1)
    times = [round(f/2,2) for f in shown]
    times[-1] = float(int(times[-1])+(times[-1]%1>0))
    times = [int(t) if t==int(t) else t for t in times]
    shown = [2*t for t in times]
    said = lambda name: {f:s[name] for f,s in keys if name in s}
    spec = dict(source=[(f/2,*s['src']) for f,s in keys if 'src' in s], frames=times, point={}, bend={})
    if strikes:
        spec['strikes'] = strikes

    def line(given, ahead=0):
        c = curve(given)
        return [round(c(f+ahead),2) for f in shown]
    flip = line(said('flip')) if said('flip') else [0]*len(shown)
    for name,bones in SPLIT.items():
        given = said(name)
        known = {f:v for f,v in given.items() if v}
        if not known:
            continue
        on = line({f:(v[2] if len(v)>2 else .95) if v else 0 for f,v in given.items()})
        for i,bone in enumerate(bones):
            spec['point'][bone] = [round(a-b,2) for a,b in zip(line({f:v[i] for f,v in known.items()}),flip)], on
    legs(spec,said,shown,flip,gone)
    for i,(name,field) in enumerate((('hips','stance_yaw'),('chest','chest_yaw'))):
        spec[field] = line({f:v[i] for f,v in said('turn').items()},LEAD[name])
    for name,bones in (('bow',BACK),('nod',dict(Neck=1))):
        if any(said(name).values()):
            for bone,share in bones.items():
                spec['bend'][bone] = [round(v*share,2) for v in line(said(name),LEAD['chest'] if name=='bow' else 0)]
    if said('look'):
        spec['point']['Head'] = [round(UPRIGHT-v,2) for v in line(said('look'))], 1
    if any(flip):
        spec['bend'] = {'Hips':flip, **spec['bend']}
    for name in dict.fromkeys(n for _,s in keys for n in s):
        if name in STEPS:
            given = said(name)
            if name in FIRST:
                given.setdefault(0,FIRST[name])
            spec[name] = [given[max((g for g in given if g<=f+.6),default=min(given))] for f in shown]
        elif name in NAMES or name not in ('src','R','L','turn','bow','nod','hip','near','far','flip','look'):
            if any(said(name).values()):
                if name in ('roll','off_roll'):
                    turned = sorted(said(name).items())
                    flick = {b-FLICK:u for (a,u),(b,v) in zip(turned,turned[1:]) if u!=v and b-a>FLICK}
                    spec[name] = line({**flick,**dict(turned)})
                    continue
                spec[NAMES.get(name,name)] = [round(a-b,2) if name in ('rb','lb') else a for a,b in zip(line(said(name)),flip)]
    spec.setdefault('ground','foot')
    return {**spec, **fields}


def turn_to(keys, i, step):
    """Write the angles of a stance the way round that is nearest to what the next key that names them says."""
    here = keys[i][1]
    for name in ('R','L','rb','lb','roll','off_roll'):
        j = i+step
        while 0<=j<len(keys) and not keys[j][1].get(name):
            j += step
        if not 0<=j<len(keys):
            continue
        other = keys[j][1][name]
        near = lambda a, b: a+360*round((b-a)/360)
        here[name] = tuple(near(a,b) for a,b in zip(here[name],other)) if isinstance(here[name],tuple) else near(here[name],other)


SENDER = dict(stance='sender')
PLANT = foot(-16,-40)       # the ball of the near foot behind her, for a crouch


def thrown(total, throws, keys, count, **fields):
    """A move that strikes nobody itself: its exposures lie evenly over all of it. The strikes the contract asks for are those on which a knife leaves her."""
    spec = art(total,[],keys,counts=[count],**fields)
    spec['strikes'] = [min(range(count),key=lambda i:abs(2*spec['frames'][i]-f)) for f in throws]
    return spec


CLIPS = {
    # ---- Delivery ----
    # Three knives at three heights from the near hand, and with each she is lower: over her shoulder off a lifted foot, from the hip with her elbow behind
    # it, and along the deck out of a crouch. In between the hand draws the next one from the satchel. The far knife is her sight.
    'tsugumiFan': thrown(78,[24,39,55],[
        rest(0, rb=-34, ry=190),
        k(8, src=(STAND,5), R=(-166,-188), rb=6, ry=188, L=(-36,62), lb=58, turn=(50,58), bow=-2, hip=46.5, near=STAY, far=STAY, wing=.1, lid=0),
        k(17, src=(STAND,10), R=(-205,-262), rb=52, ry=184, roll=0, L=(-24,58), lb=48, turn=(48,68), bow=-14, nod=4, hip=46, near=foot(-13), far=foot(22,14,9), wing=.35),
        k(21, src=(STAND,12), R=(-210,-271), rb=58, ry=188, L=(-20,56), lb=46, turn=(47,70), bow=-18, nod=6, hip=46.4, near=STAY, far=foot(22,18,12), wing=.4, lid=.3, carry='hand'),
        k(24, src=(STAND,13), R=(-365,-375), rb=-8, ry=360, L=(-126,-16), lb=96, turn=(26,-14), bow=18, nod=-4, hip=43, near=foot(-18,-34), far=foot(28), wing=.6, lid=0, carry='none', right='open'),
        k(28, src=(STAND,15), R=(-388,-410), rb=-26, ry=360, L=(-134,-28), lb=100, turn=(18,-28), bow=24, nod=-6, hip=41, near=STAY, far=STAY, wing=.4),
        k(33, src=(STAND,17), R=(-505,-420), rb=-40, ry=360, L=(-70,40), lb=70, turn=(44,44), bow=12, nod=-2, hip=40.5, near=STAY, far=STAY, wing=.3, carry='hand'),
        k(36, src=(STAND,18), R=(-521,-391), rb=-14, ry=360, L=(-46,50), lb=54, turn=(52,64), bow=3, hip=39.5, near=STAY, far=STAY, wing=.3),
        k(39, src=(STAND,20), R=(-388,-394), rb=-18, ry=360, L=(-132,-24), lb=100, turn=(12,-26), bow=32, nod=-8, hip=36.4, near=foot(-30,-52), far=foot(29), wing=.6, carry='none'),
        k(43, src=(STAND,22), R=(-382,-384), rb=-14, ry=360, L=(-138,-34), lb=104, turn=(8,-32), bow=34, nod=-9, hip=35.6, near=STAY, far=STAY, wing=.4),
        k(49, src=(STAND,25), R=(-512,-528), rb=-172, ry=360, L=(-60,24), lb=30, turn=(48,56), bow=44, nod=-14, hip=30, near=foot(-34,-56), far=foot(31), wing=.15, carry='hand'),
        k(52, src=(STAND,26), R=(-522,-540), rb=-184, ry=360, L=(-56,28), lb=28, turn=(52,64), bow=48, nod=-16, hip=28.6, near=foot(-38,-58), far=foot(32), wing=.1, lid=.3),
        k(54, src=(STAND,28), R=(-430,-410), rb=-28, ry=360, L=(-146,-156), lb=-136, turn=(16,-20), bow=90, nod=-38, hip=27.4, near=foot(-47,-60), far=foot(34), wing=.7, lid=0, carry='none'),
        k(61, src=(STAND,31), R=(-424,-400), rb=-20, ry=360, L=(-150,-164), lb=-144, turn=(14,-24), bow=86, nod=-36, hip=27.8, near=STAY, far=STAY, wing=.6),
        k(69, src=(STAND,35), R=(-440,-430), rb=-110, ry=364, roll=0, L=(-100,-40), lb=-40, turn=(36,20), bow=20, nod=-4, hip=40, near=foot(-16,-24), far=foot(24), wing=.25, carry='hand'),
        rest(78, ry=370)], 26, kind='thrust'),
    # As low as she gets, both knives laid back and no eye left under the hat. Then she is through him, low and flat, both points ahead and the mantle open, and skids to
    # a stop on the far side with her wings for a brake. Forwarded, the answer of Undelivered, is the same step.
    'courierStep': art(77,[(34,53)],[
        rest(0, wind=0.12),
        k(12, look=20, src=(STAND,7), R=(-150,-158), rb=200, L=(-132,-146), lb=-152, ly=0, turn=(48,44), bow=46, nod=-2, hip=31, near=foot(-15,-40), far=foot(20,-6), wing=.05, lid=.5, wind=0.12),
        k(20, look=32, src=(STAND,11), R=(-162,-172), rb=190, L=(-146,-160), lb=-164, turn=(46,42), bow=60, nod=2, hip=27, near=foot(-15,-50), far=foot(18,-16), wing=0, lid=.8, wind=0.12),
        k(29, look=36, src=(STAND,15), R=(-168,-180), rb=184, L=(-152,-168), lb=-172, turn=(44,40), bow=67, nod=4, hip=24.6, near=foot(-15,-56), far=foot(17,-24), wing=0, lid=.9, wind=0.12),
        k(31.4, look=10, src=(STAND,16), R=(-130,-120), rb=230, L=(-90,-80), lb=-100, turn=(34,42), bow=54, nod=-8, hip=31, near=foot(-34,-62), far=foot(14,-52), wing=.5, lid=.4, wind=0.45),
        k(34, look=2, src=(STAND,18), R=(-46,-26), rb=340, roll=360, L=(4,8), lb=0, turn=(22,58), bow=48, nod=-16, hip=36, near=limb(-150,-166,-150), far=limb(-8,-92,-50), wing=1, lid=0, wind=0.55),
        k(44, look=2, src=(STAND,23), R=(-58,-34), rb=334, L=(0,4), lb=-2, turn=(16,52), bow=52, nod=-18, hip=36, near=limb(-146,-176,-160), far=limb(-24,-108,-64), wing=1, wind=0.55),
        k(53, look=2, src=(STAND,27), R=(-100,-90), rb=280, roll=360, L=(-34,-34), lb=-30, turn=(30,44), bow=44, nod=-12, hip=31, near=foot(-30,-54), far=foot(33,16), wing=1, wind=0.4),
        k(58, src=(STAND,30), R=(-140,-150), rb=226, roll=180, L=(-46,-30), lb=-34, turn=(44,50), bow=38, nod=-10, hip=29.4, near=foot(-28,-54), far=foot(31,6), wing=.9, wind=0.2),
        k(68, look=0, src=(STAND,34), R=(-122,-118), rb=218, L=(-46,6), lb=0, turn=(48,46), bow=16, hip=39, near=foot(-15,-18), far=foot(24), wing=.35, wind=0.12),
        rest(77, wind=0.12)], go=[(31,54,6.8)], kind='thrust', blow='both', moves=['tsugumi.undelivered.answer']),
    # The far knife goes back level behind her, the near arm lies across her body. Three strides, and it comes out in front in one line. Dart is the same,
    # shorter.
    'tsugumi.dashCut': art(52,[(22,29)],[
        rest(0, wind=0.12),
        k(8, src=(STAND,6), R=(-86,-20), rb=206, L=(-118,-140), lb=-150, ly=0, turn=(38,14), bow=14, hip=38, near=foot(-18,-22), far=foot(21), wing=.05, wind=0.12),
        k(13, src=(STAND,9), R=(-74,-4), rb=202, L=(-130,-156), lb=-176, turn=(28,-16), bow=28, nod=-8, hip=32.5, near=foot(-22,-42), far=foot(21), wing=0, lid=.35, wind=0.12),
        k(16, src=(STAND,9), R=(-80,-14), rb=204, L=(-138,-162), lb=-180, turn=(26,-18), bow=38, nod=-14, hip=34, near=limb(-8,-112,-70), far=foot(-26,-60), wing=.3, lid=.3, wind=0.4),
        k(19, src=(STAND,11), R=(-100,-60), rb=230, L=(-130,-140), lb=-160, turn=(34,20), bow=40, nod=-15, hip=35, near=foot(-24,-64), far=limb(2,-98,-56), wing=.6, lid=.15, wind=0.45),
        k(22, src=(STAND,12), R=(-122,-116), rb=214, L=(0,4), lb=2, turn=(42,72), bow=39, nod=-14, hip=35, near=limb(-140,-164,-150), far=foot(37,16), wing=.9, lid=0, wind=0.45),
        k(26, src=(STAND,14), R=(-146,-162), rb=194, L=(-2,0), lb=0, turn=(46,84), bow=39, nod=-13, hip=33.5, near=foot(-46,-58), far=foot(36), wing=1, wind=0.35),
        k(29, src=(STAND,16), R=(-150,-168), rb=186, L=(-18,-22), lb=-22, turn=(46,86), bow=40, nod=-12, hip=33, near=foot(-46,-58), far=foot(35), wing=.9, wind=0.25),
        k(35, src=(STAND,19), R=(-148,-164), rb=188, L=(-28,-34), lb=-32, turn=(46,82), bow=38, nod=-10, hip=33, near=STAY, far=STAY, wing=.7, wind=0.15),
        k(44, src=(STAND,23), R=(-124,-124), rb=204, L=(-46,14), lb=2, turn=(50,54), bow=12, hip=42.5, near=foot(-15,-24,3), far=foot(23), wing=.25, wind=0.12),
        rest(52, wind=0.12)], go=[(15,28,2.3)], kind='thrust', blow='off', moves=['tsugumi.dart']),
    # Down until the point of the far knife touches the deck, and up out of it off the toes of one foot, wings and all.
    'tsugumi.risingKnife': art(48,[(18,24)],[
        rest(0),
        k(7, look=-20, src=(STAND,5), R=(-138,-120), rb=-150, L=(-50,-20), lb=-40, ly=0, turn=(50,58), bow=26, nod=-18, hip=33, near=foot(-18,-36), far=foot(17), wing=.05),
        k(15, look=-30, src=(STAND,9), R=(-152,-142), rb=-156, L=(-50,-18), lb=-58, turn=(54,66), bow=36, nod=-30, hip=28.4, near=foot(-21,-54), far=foot(15), wing=0, lid=.2),
        k(18, look=-24, src=(STAND,10), R=(-140,-150), rb=-160, L=(-2,28), lb=40, turn=(34,66), bow=10, nod=-14, hip=45, near=foot(-18,-56), far=foot(11,-14), wing=.6, lid=0),
        k(21, look=-28, src=(STAND,12), R=(-136,-150), rb=-164, L=(26,52), lb=58, turn=(30,64), bow=-2, nod=-14, hip=50, near=limb(-70,-128,-90), far=foot(6,-26), wing=1),
        k(25, look=-32, src=(STAND,14), R=(-130,-150), rb=-168, L=(64,82), lb=78, turn=(32,60), bow=-12, nod=-14, hip=54, near=limb(-26,-116,-64), far=foot(0,-42), wing=1),
        k(31, look=-28, src=(STAND,17), R=(-128,-146), rb=-168, L=(72,92), lb=88, turn=(34,58), bow=-12, nod=-10, hip=52, near=limb(-34,-116,-66), far=foot(-1,-30), wing=.85),
        k(40, look=-6, src=(STAND,21), R=(-120,-120), rb=-154, L=(0,76), lb=64, turn=(46,50), bow=10, hip=40, near=foot(-15,-20), far=foot(21), wing=.35),
        rest(48)], go=[(12,19,.32),(32,42,-.24)], kind='slash', blow='off'),
    # One beat of her wings and she is out of reach, both feet off the deck. She lands on her back foot, and the knife is already on its way.
    'tsugumi.backstepToss': thrown(54,[26],[
        rest(0),
        k(4, src=(STAND,3), R=(-126,-96), rb=-140, L=(-20,62), lb=60, turn=(50,44), bow=24, hip=35, near=foot(-13,-26), far=foot(19,-20), wing=.2),
        k(10, src=(STAND,6), R=(-150,-80), rb=-110, L=(14,80), lb=82, turn=(52,56), bow=-20, nod=10, hip=44, near=limb(-14,-150,-160), far=limb(2,-30,26), wing=1, ground='natural'),
        k(15, src=(STAND,8), hip=33.6, near=foot(-13,-40,3), far=limb(-18,-60,4), ground='natural'),
        k(17, src=(STAND,9), R=(-158,-34), rb=-14, roll=0, L=(-6,64), lb=66, turn=(54,60), bow=-6, nod=4, hip=35, near=foot(-14,-36), far=foot(21,10,7), wing=1, ground='foot'),
        k(23, src=(STAND,12), R=(-164,-28), rb=-8, L=(-16,56), lb=54, turn=(56,68), bow=-10, nod=6, hip=36, near=foot(-13,-24), far=foot(24,14,2), wing=.6, lid=.3),
        k(26, src=(STAND,13), R=(-27,-34), rb=-16, L=(-128,-20), lb=96, turn=(16,-24), bow=26, nod=-6, hip=37, near=foot(-16,-28), far=foot(28), wing=.7, lid=0, carry='none', right='open'),
        k(33, src=(STAND,17), R=(-22,-24), rb=-12, L=(-134,-30), lb=100, turn=(12,-30), bow=27, nod=-7, hip=37, near=STAY, far=STAY, wing=.45),
        k(42, src=(STAND,21), R=(-96,-70), rb=-110, roll=0, L=(-84,20), lb=50, turn=(38,24), bow=-8, nod=6, hip=46.5, near=foot(-12), far=foot(23,14), wing=.3, carry='hand'),
        rest(54, ground='foot')], 27, go=[(4,17,-1.6)], kind='thrust'),
    # She puts the near knife away, her heels together, bows, and holds a vial out to him on her open palm, the other knife behind her back. She waits. Then it goes
    # back where it hung, on the brim of her hat, and the hand comes down with a knife.
    'tsugumi.undelivered': thrown(68,[14],[
        rest(0),
        k(5, look=4, src=(STAND,3), R=(-112,-60), rb=-140, L=(-80,-40), lb=-80, turn=(46,34), bow=6, nod=4, hip=48, near=foot(-10,-10), far=foot(15,-10,2), wing=.05, carry='none', right='loose'),
        k(11, look=20, src=(STAND,6), R=(-60,-32), L=(-134,-172), lb=-196, ly=0, turn=(34,0), bow=26, nod=14, hip=50, near=foot(-7), far=foot(8), wing=0, lid=.5, right='open'),
        k(17, look=12, src=(STAND,9), R=(-45,-22), L=(-140,-180), lb=-204, turn=(30,-8), bow=20, nod=8, hip=50.6, near=STAY, far=STAY, wing=0, lid=.25),
        k(30, look=3, src=(STAND,15), R=(-40,-18), L=(-143,-185), lb=-209, turn=(28,-12), bow=15, nod=2, hip=51.4, near=STAY, far=STAY, wing=.05, lid=.1),
        k(44, look=9, src=(STAND,22), R=(-44,-22), L=(-140,-181), lb=-204, turn=(30,-8), bow=19, nod=7, hip=50.6, near=STAY, far=STAY, wing=0, lid=.2),
        k(52, look=-8, src=(STAND,26), R=(24,42), L=(-128,-140), lb=-170, turn=(38,16), bow=4, nod=-2, hip=50.6, near=STAY, far=STAY, wing=.05, lid=0),
        k(57, look=-10, src=(STAND,28), R=(30,48), L=(-110,-90), lb=-130, turn=(42,22), bow=2, nod=-3, hip=50, near=foot(-8), far=foot(9), wing=.05, right='loose'),
        k(63, look=-2, src=(STAND,31), R=(-84,-30), rb=-140, L=(-60,10), lb=-20, turn=(47,36), bow=-3, hip=48, near=foot(-11), far=foot(16,-8,2), wing=.05, carry='hand'),
        rest(68)], 26, kind='palm', limb=('RightHand',.9)),
    # ---- Return to Sender ----
    # Quite still on one leg like a heron over the water, the far knife drawn back past her ear and the near hand laid along it. Then all of her goes at him in
    # one line behind the point.
    'tsugumi.lunge': art(69,[(26,39)],[
        rest(0,'sender', wind=0.12),
        k(9, src=(STAND,6), R=(-70,-10), rb=230, L=(-160,14), lb=366, ly=0, turn=(36,8), bow=2, nod=2, hip=50, near=limb(-36,-118,-70), far=foot(1), wing=.7, wind=0.12),
        k(20, src=(STAND,12), R=(-46,8), rb=236, L=(-174,6), lb=362, turn=(32,-4), bow=-12, nod=8, hip=52.6, near=limb(4,-106,-58), far=foot(0,-10), wing=1, lid=.45, wind=0.12),
        k(23, src=(STAND,13), R=(-60,-10), rb=232, L=(-176,2), lb=360, turn=(30,4), bow=10, nod=0, hip=47, near=limb(2,-66,-20), far=foot(-12,-34), wing=0.9, lid=.2, wind=0.3),
        k(26, src=(STAND,14), R=(-140,-150), rb=196, L=(2,4), lb=360, turn=(26,78), bow=40, nod=-14, hip=37, near=foot(39,12), far=foot(-40,-54), wing=1, lid=0, wind=0.5),
        k(32, src=(STAND,17), R=(-164,-178), rb=174, L=(0,2), lb=359, turn=(24,82), bow=44, nod=-16, hip=33.5, near=foot(38), far=foot(-46,-58), wing=1.1, wind=0.5),
        k(39, src=(STAND,21), R=(-166,-182), rb=170, L=(-4,-2), lb=356, turn=(24,82), bow=46, nod=-16, hip=32.8, near=foot(37), far=foot(-46,-58), wing=1, wind=0.35),
        k(48, src=(STAND,25), R=(-158,-168), rb=178, L=(-20,-14), lb=346, turn=(26,76), bow=48, nod=-14, hip=31.5, near=STAY, far=STAY, wing=0.6, wind=0.15),
        k(58, src=(STAND,30), R=(-150,-90), rb=180, L=(-34,10), lb=290, turn=(40,54), bow=36, nod=-12, hip=35, near=foot(4,-30,7), far=foot(-8,-24), wing=0.5, wind=0.12),
        rest(69,'sender', wind=0.12)], go=[(23,39,3.9)], kind='thrust', blow='off', **SENDER),
    # Both arms wide, one knife high and one low, like shears held open. The high one goes across him first; then she steps through and shuts them.
    'tsugumi.glassScissor': art(71,[(20,23),(37,41)],[
        rest(0,'sender'),
        k(8, src=(STAND,5), R=(-160,-172), rb=188, L=(66,96), lb=150, ly=0, turn=(50,48), bow=4, nod=-2, hip=48, near=foot(-9,-8), far=foot(10), wing=.8),
        k(17, src=(STAND,10), R=(-166,-180), rb=182, L=(76,94), lb=138, turn=(44,26), bow=-10, nod=4, hip=52, near=foot(-7,-22), far=foot(7,-18), wing=1, lid=.35),
        k(20, src=(STAND,12), R=(-166,-180), rb=182, L=(0,-2), lb=-6, turn=(32,74), bow=36, nod=-14, hip=37, near=foot(-38,-52), far=foot(33,4), wing=.6, lid=0),
        k(23, src=(STAND,14), R=(-164,-178), rb=186, L=(-18,-24), lb=-24, turn=(32,78), bow=40, nod=-14, hip=35, near=STAY, far=foot(33), wing=.45),
        k(28, src=(STAND,17), R=(-150,-164), rb=200, L=(50,96), lb=100, turn=(38,40), bow=8, nod=-4, hip=45, near=foot(-4,-40,8), far=foot(9), wing=.8),
        k(34, src=(STAND,20), R=(-142,-158), rb=214, L=(80,98), lb=144, turn=(34,18), bow=-10, nod=4, hip=50, near=limb(-14,-98,-40), far=foot(-6,-22), wing=1, lid=.35),
        k(37, src=(STAND,21), R=(-30,2), rb=376, roll=360, L=(12,-2), lb=-12, turn=(10,30), bow=38, nod=-14, hip=36, near=foot(36,6), far=foot(-38,-53), wing=.6, lid=0),
        k(41, src=(STAND,23), R=(-4,20), rb=392, L=(-18,-26), lb=-30, turn=(6,26), bow=43, nod=-16, hip=33, near=foot(35), far=foot(-43,-56), wing=.4),
        k(50, src=(STAND,28), R=(-2,22), rb=394, L=(-22,-30), lb=-34, turn=(8,26), bow=42, nod=-15, hip=32.5, near=STAY, far=STAY, wing=.35),
        k(60, src=(STAND,33), R=(-96,-10), rb=290, roll=360, L=(-20,14), lb=-80, turn=(32,36), bow=30, nod=-12, hip=37, near=foot(2,-28,7), far=foot(0,-14), wing=.5),
        rest(71,'sender')], go=[(12,21,.85),(31,38,.62)], kind='slash', blow='both', **SENDER),
    # A knife at his head like a stone from a sling: she winds up with the arm at full length, turned right away from him. Out of the same turn one at his ankles
    # with the other hand. She stays down with both hands empty, and only then draws again.
    'tsugumi.returnPost': thrown(74,[24,42],[
        rest(0,'sender', rb=8, ry=190),
        k(9, src=(STAND,5), R=(-190,-198), rb=26, ry=186, roll=0, L=(-20,54), lb=226, turn=(56,76), bow=6, nod=-4, hip=46, near=foot(-12), far=foot(10,-14,2), wing=.6),
        k(20, src=(STAND,11), R=(-208,-220), rb=50, ry=192, L=(-12,60), lb=222, turn=(66,100), bow=-18, nod=6, hip=51, near=foot(-5), far=limb(-14,-84,-20), wing=1, lid=.35),
        k(24, src=(STAND,13), R=(-369,-381), rb=-12, ry=360, L=(-110,-40), lb=220, turn=(16,-30), bow=24, nod=-6, hip=44, near=foot(-17,-34), far=foot(23), wing=.7, lid=0, carry='none', right='open'),
        k(28, src=(STAND,15), R=(-388,-410), rb=-28, ry=360, L=(-134,-110), lb=206, turn=(6,-44), bow=28, nod=-10, hip=42, near=STAY, far=foot(25), wing=.5),
        k(35, src=(STAND,18), R=(-420,-340), rb=-60, ry=360, L=(-156,-174), lb=190, turn=(2,-48), bow=42, nod=-16, hip=32, near=foot(-28,-54), far=foot(29), wing=.3),
        k(39, src=(STAND,20), R=(-426,-346), rb=-70, ry=360, L=(-160,-183), lb=184, turn=(2,-50), bow=45, nod=-18, hip=30.5, near=STAY, far=STAY, wing=.3, lid=.3),
        k(42, src=(STAND,22), R=(-480,-500), rb=-150, ry=360, L=(-38,-27), lb=340, turn=(34,80), bow=88, nod=-38, hip=28.4, near=foot(-44,-61), far=foot(44,14), wing=.8, lid=0, off_carry='none', left='open'),
        k(52, src=(STAND,26), R=(-494,-524), rb=-176, ry=360, L=(-35,-24), lb=346, turn=(32,84), bow=83, nod=-35, hip=28.8, near=STAY, far=STAY, wing=.6),
        k(63, src=(STAND,31), R=(-506,-420), rb=-184, ry=364, roll=0, L=(-50,10), lb=290, turn=(46,52), bow=34, nod=-14, hip=36, near=foot(-27,-24), far=foot(18), wing=.5, carry='hand', off_carry='hand'),
        rest(74,'sender', ry=370)], 25, kind='thrust', blow='both', **SENDER),
    # Down with her arms and wings back, and off. She lies flat on the air over his head, one knife under her, and lands behind him already turning: the game
    # turns the picture round on frame 39, and there she faces us. Then both knives from the hip.
    'tsugumi.overflight': art(85,[(25,29),(57,61)],[
        rest(0,'sender', gaze=2, flip=0, ground='foot'),
        k(6, look=-22, src=(STAND,4), R=(-160,-168), rb=190, L=(-130,-150), lb=206, ly=0, turn=(44,44), bow=46, nod=-24, hip=28, near=foot(-19,-44), far=foot(12,-14), wing=.8),
        k(14, look=-34, src=(STAND,8), R=(-174,-188), rb=178, L=(-158,-176), lb=188, turn=(42,42), bow=54, nod=-32, hip=24, near=foot(-18,-56), far=foot(12,-28), wing=1.1, lid=.25, flip=0),
        k(18, look=-8, src=(STAND,10), R=(-120,30), rb=300, L=(-60,-40), lb=230, turn=(30,40), bow=20, nod=-10, hip=50, near=limb(-104,-134,-130), far=limb(-70,-124,-110), wing=.3, lid=0, flip=24, ground='natural'),
        k(22, look=4, src=(STAND,12), R=(-116,74), rb=340, roll=360, L=(-116,-112), lb=244, turn=(22,32), bow=8, nod=-24, near=limb(-92,-112,-130), far=limb(-74,-126,-140), wing=1, flip=50),
        k(25, look=12, src=(STAND,13), R=(-110,34), rb=321, L=(-122,-118), lb=234, turn=(20,28), bow=8, nod=-26, near=limb(-92,-108,-128), far=limb(-74,-126,-140), wing=1.1, flip=57),
        k(29, look=14, src=(STAND,15), R=(-102,10), rb=318, L=(-124,-120), lb=234, turn=(20,30), bow=10, nod=-24, near=limb(-88,-112,-124), far=limb(-68,-124,-130), wing=1.1, flip=55, gaze=2),
        k(34, look=10, src=(STAND,18), R=(-120,-20), rb=310, L=(-110,-90), lb=240, turn=(52,60), bow=20, nod=-10, hip=44, near=limb(-52,-118,-80), far=limb(-34,-104,-60), wing=.9, flip=24, gaze=30, ground='natural'),
        k(39, look=6, src=(STAND,20), R=(-130,-70), rb=290, L=(-70,-30), lb=260, turn=(90,92), bow=34, nod=-4, hip=27.5, near=foot(-14,-30), far=foot(14,-6), wing=.7, flip=0, gaze=88, ground='foot'),
        k(46, look=2, src=(STAND,23), R=(-156,-50), rb=322, L=(-128,-30), lb=310, turn=(66,60), bow=22, nod=-6, hip=33, near=foot(-19,-30), far=foot(16), wing=.8, gaze=16),
        k(54, look=0, src=(STAND,27), R=(-162,-26), rb=348, L=(-154,-12), lb=350, turn=(48,40), bow=2, nod=0, hip=44, near=foot(-12,-10), far=foot(12,8,2), wing=1, gaze=2, lid=.35),
        k(57, src=(STAND,28), R=(-36,-20), rb=356, L=(-6,-4), lb=357, turn=(18,40), bow=42, nod=-16, hip=41, near=foot(-38,-54), far=foot(28,3), wing=.6, lid=0),
        k(61, src=(STAND,30), R=(-34,-22), rb=354, L=(-8,-7), lb=354, turn=(16,38), bow=48, nod=-18, hip=38.6, near=foot(-40,-56), far=foot(28), wing=.45),
        k(67, src=(STAND,33), R=(-38,-26), rb=350, L=(-13,-11), lb=350, turn=(18,40), bow=49, nod=-18, hip=38, near=STAY, far=STAY, wing=.4),
        k(76, src=(STAND,37), R=(-110,-20), rb=270, roll=360, L=(-24,14), lb=290, turn=(42,44), bow=34, nod=-14, hip=38, near=foot(-27,-30), far=foot(18), wing=.5),
        rest(85,'sender', gaze=2, flip=0, ground='foot')], go=[(50,57,.3)], kind='thrust', blow='both', **SENDER),
    # ---- the change and the ultimate ----
    # She stops as if somebody had called her name. She folds up over it, knees, back, both arms round herself, the mantle shut and no eye under the hat; she
    # shakes once and is still. Then all of it is thrown open, on her toes with her arms wide and her face to the sky, two wings behind her. She comes down out
    # of it, turns both knives round in her hands, and is somebody else.
    'tsugumi.unsealed': thrown(118,[54],[
        rest(0, gaze=2, wind=.12),
        k(6, look=-8, src=(STAND,4), R=(-106,-88), rb=-110, L=(-60,-30), lb=-40, turn=(50,46), bow=-8, nod=-12, hip=47, near=STAY, far=STAY, wing=0, lid=0, wind=.12),
        k(13, look=-20, src=(STAND,7), R=(-98,-84), rb=-98, L=(-84,-76), lb=-88, turn=(52,48), bow=-12, nod=-20, hip=47.4, near=STAY, far=STAY, wing=0, lid=.1, wind=.12),
        k(24, look=18, src=(STAND,12), R=(-92,14), rb=-140, roll=180, L=(-78,4), lb=-140, turn=(54,54), bow=26, nod=16, hip=38, near=foot(-13,-20), far=foot(16), wing=-.5, lid=.7, wind=.12),
        k(33, look=36, src=(STAND,17), R=(-88,34), rb=-146, L=(-76,26), lb=-150, turn=(56,56), bow=48, nod=34, hip=31, near=foot(-13,-42), far=foot(14), wing=-1, lid=1, wind=.12),
        k(36, look=30, src=(STAND,18), R=(-83,42), rb=-140, L=(-72,33), lb=-145, turn=(56,58), bow=43, nod=28, hip=32.6, near=STAY, far=STAY, wing=-.9, lid=1, wind=.12),
        k(39, look=39, src=(STAND,20), R=(-90,36), rb=-146, L=(-78,27), lb=-151, turn=(56,56), bow=51, nod=36, hip=30, near=STAY, far=STAY, wing=-1, lid=1, wind=.12),
        k(50, look=43, src=(STAND,24), R=(-94,32), rb=-149, L=(-82,23), lb=-154, turn=(57,55), bow=57, nod=41, hip=28.4, near=STAY, far=STAY, wing=-1, lid=1, wind=.12),
        # thrown open, a wing on either side of her
        k(53.5, look=-14, src=(STAND,27), R=(-150,-160), rb=-168, L=(-38,-24), lb=-28, turn=(66,82), bow=-5, nod=-6, hip=54, near=foot(-8,-48), far=foot(6,-46), wing=2, lid=0, wind=.3),
        k(58, look=-20, src=(STAND,29), R=(-158,-170), rb=-178, L=(-28,-12), lb=-16, turn=(68,86), bow=-11, nod=-10, hip=55.4, near=foot(-8,-54), far=foot(6,-52), wing=2, lid=0, wind=.3),
        # she rises on the breath, and the wings beat once, slowly
        k(64, look=-14, src=(STAND,32), R=(-150,-158), rb=-166, L=(-40,-28), lb=-32, turn=(66,83), bow=-6, nod=-6, hip=52.6, near=foot(-8,-34), far=foot(6,-32), wing=1.75, lid=.15, wind=.2),
        k(72, look=-20, src=(STAND,36), R=(-160,-174), rb=-182, L=(-25,-8), lb=-12, turn=(69,87), bow=-12, nod=-10, hip=55, near=foot(-8,-52), far=foot(6,-50), wing=2, lid=0, wind=.25),
        k(80, look=-12, src=(STAND,40), R=(-146,-154), rb=-162, L=(-42,-30), lb=-34, turn=(62,76), bow=-5, nod=-5, hip=52, near=foot(-8,-26), far=foot(6,-24), wing=1.9, lid=0, wind=.2),
        # down into the new stance with a step of either foot
        k(84, near=foot(-18,-34,4), far=foot(6,-16)),
        k(88, look=24, src=(STAND,44), R=(-104,10), rb=-60, L=(-62,30), lb=40, turn=(52,54), bow=14, nod=14, hip=43, near=foot(-25,-24), far=foot(6,-10), wing=1, lid=.3, wind=.15),
        k(92, near=foot(-25,-24), far=foot(12,-12,3.5)),
        k(96, look=10, src=(STAND,48), R=(-104,10), rb=166, L=(-52,26), lb=214, turn=(48,46), bow=42, nod=-4, hip=33, near=foot(-26,-24), far=foot(17), wing=.4, lid=.5, wind=.12),
        k(103, look=6, src=(STAND,51), R=(-128,-8), rb=170, L=(-34,32), lb=220, turn=(48,44), bow=44, nod=-12, hip=31.6, near=foot(-26,-20), far=foot(17), wing=.55, lid=.3, wind=.12),
        rest(118,'sender', gaze=2, wind=.12)], 39, kind='burst', enter=False, limb=('LeftHand',.7), **SENDER),
    # Dead Letters, her ultimate. She gathers everything in, and then the whole of the mantle stands open and she under it on her toes with her arms thrown
    # wide. A breath. Down, and straight up out of the picture.
    'tsugumi.deadLetters': thrown(64,[24],[
        rest(0,'sender'),
        k(6, look=10, src=(STAND,4), R=(-106,-20), rb=206, L=(-74,-6), lb=234, turn=(52,50), bow=40, nod=4, hip=34, near=foot(-20,-28), far=foot(16), wing=-.6, lid=.6, ground='foot'),
        k(14, look=38, src=(STAND,8), R=(-96,28), rb=212, L=(-80,24), lb=208, turn=(56,56), bow=56, nod=22, hip=29, near=foot(-13,-48), far=foot(11,-6), wing=-1, lid=1),
        k(17.5, look=30, src=(STAND,10), R=(-104,10), rb=204, L=(-72,14), lb=214, turn=(56,60), bow=50, nod=14, hip=29.6, near=foot(-16,-46), far=foot(13,-6), wing=-.8, lid=.8),
        k(22, look=0, src=(STAND,13), R=(-172,-180), rb=180, L=(-10,2), lb=360, turn=(66,84), bow=10, nod=-8, hip=38, near=foot(-31,-16), far=foot(31), wing=2, lid=0),
        k(32, look=-4, src=(STAND,17), R=(-181,-190), rb=171, L=(-3,8), lb=366, turn=(69,88), bow=4, nod=-6, hip=36, near=STAY, far=STAY, wing=2, lid=.1),
        k(42, look=1, src=(STAND,21), R=(-175,-183), rb=178, L=(-7,3), lb=361, turn=(66,84), bow=11, nod=-8, hip=37.8, near=STAY, far=STAY, wing=2, lid=0),
        k(48, look=-18, src=(STAND,24), R=(-176,-194), rb=172, L=(-154,-172), lb=188, turn=(46,46), bow=50, nod=-24, hip=28, near=foot(-13,-46), far=foot(13,-38), wing=1.1, lid=.4),
        k(52, look=-20, src=(STAND,26), R=(-226,-246), rb=134, L=(40,60), lb=70, turn=(32,36), bow=0, nod=-16, hip=52, near=foot(-7,-66), far=foot(6,-64), wing=.9, lid=0, ground='foot'),
        # off the deck: the knees come up under her and the wings go down for the beat
        k(56, look=-24, src=(STAND,28), R=(-262,-268), rb=94, L=(80,86), lb=86, turn=(26,28), bow=-2, nod=-14, near=limb(-34,-150,-130), far=limb(-4,-132,-96), wing=.3, ground='body'),
        k(63, look=-26, src=(STAND,31), R=(-266,-272), rb=90, L=(86,92), lb=92, turn=(22,24), bow=8, nod=-18, near=limb(-10,-150,-130), far=limb(18,-128,-90), wing=.1, ground='body')],
        26, kind='burst', settle=False, limb=('LeftHand',.7), **SENDER),
    # She rises out of the last dive with both hands empty and holds them open. One by one she calls her knives, high, belt, ankles, and one by one takes them
    # out of the air. The third has her off her feet: down on one knee over both points, and there is nothing left in her but breath.
    'tsugumi.deadLetters.recall': thrown(206,[36,58,80],[
        rest(0,'sender', ground='foot'),
        k(10, look=4, src=(STAND,5), R=(-110,-60), rb=190, L=(-60,-20), lb=240, turn=(50,48), bow=36, nod=-8, hip=32, near=foot(-24,-36), far=foot(18), wing=.4, carry='none', off_carry='none', right='loose', left='loose'),
        # upright, both hands open to him
        k(24, look=-2, src=(STAND,12), R=(-170,-178), L=(-16,10), turn=(54,64), bow=-6, nod=2, hip=48, near=foot(-11), far=foot(12), wing=.8, right='open', left='open'),
        # the high one: up on her toes, the near arm over her head behind the hat, the far palm to the sky
        k(34, look=-20, src=(STAND,17), R=(-214,-244), L=(30,58), turn=(58,78), bow=-14, nod=4, hip=54, near=foot(-8,-36), far=foot(7,-32), wing=1.1, lid=.1),
        k(39, look=-6, src=(STAND,20), R=(-196,-206), L=(6,36), turn=(50,52), bow=-2, nod=-2, hip=49.4, near=foot(-10,-14), far=foot(11,-8), wing=.8, lid=0),
        k(47, look=0, src=(STAND,24), R=(-176,-180), L=(-14,6), turn=(50,56), bow=2, nod=0, hip=46, near=foot(-14,-6), far=foot(15), wing=.8),
        # the one for his belt: both arms level, a wide stand
        k(56, look=0, src=(STAND,28), R=(-172,-180), L=(-12,-6), turn=(58,80), bow=2, nod=0, hip=42, near=foot(-22,-6), far=foot(22), wing=1.1, lid=.2),
        k(61, look=2, src=(STAND,31), R=(-150,-150), L=(-40,18), turn=(48,40), bow=12, nod=-6, hip=41, near=foot(-22,-12), far=STAY, wing=.75, lid=0),
        k(69, look=6, src=(STAND,35), R=(-138,-140), L=(-46,-10), turn=(50,50), bow=22, nod=-8, hip=37, near=foot(-22,-24), far=STAY, wing=.7),
        # and the low one: sunk to the deck, the near arm low behind her, the far palm over the boards
        k(78, look=12, src=(STAND,39), R=(-140,-152), L=(-62,-44), turn=(54,66), bow=46, nod=-14, hip=30.6, near=foot(-24,-48), far=foot(22), wing=1, lid=.2),
        k(83, look=6, src=(STAND,42), R=(-128,-128), L=(-54,-10), turn=(46,40), bow=38, nod=-12, hip=33, near=foot(-24,-40), far=STAY, wing=.7, lid=0),
        # the first is there: out of the air before her throat, and it takes hand, shoulders and hat back with it
        k(89, look=-2, src=(STAND,45), R=(-96,4), rb=40, L=(-30,20), lb=0, turn=(38,14), bow=8, nod=-4, hip=43, near=foot(-18,-12), far=foot(17), wing=.7, right='open'),
        k(92, look=-4, src=(STAND,46), R=(-70,34), rb=60, roll=0, L=(-44,14), lb=0, turn=(30,2), bow=2, nod=0, hip=44, near=STAY, far=STAY, wing=.8, carry='hand', right='fist'),
        k(95, look=-18, src=(STAND,48), R=(-150,-172), rb=196, L=(-70,-14), lb=0, turn=(56,74), bow=-20, nod=8, hip=43, near=foot(-24,-16,2), far=foot(12,20,7), wing=1.1),
        k(100, look=-2, src=(STAND,50), R=(-160,-180), rb=184, L=(-44,14), lb=4, turn=(54,64), bow=-6, nod=0, hip=40.6, near=foot(-27,-10), far=foot(12,6,1), wing=.95, lid=.2),
        k(107, look=2, src=(STAND,54), R=(-150,-164), rb=196, L=(-34,16), lb=6, turn=(46,38), bow=8, nod=-4, hip=41, near=foot(-26,-10), far=foot(14), wing=.8, lid=0),
        # the second at her belt, in the far hand: her elbow flies back and it turns her half round
        k(113.5, look=4, src=(STAND,57), R=(-146,-158), rb=200, L=(-70,-14), lb=-10, turn=(52,60), bow=14, nod=-8, hip=39, near=STAY, far=STAY, wing=.8, off_carry='hand', left='fist'),
        k(117, look=-16, src=(STAND,59), R=(-156,-176), rb=186, L=(-150,-12), lb=-8, turn=(28,-16), bow=-18, nod=8, hip=38.6, near=foot(-31,-22,2), far=foot(9,20,7), wing=1.15, lid=.35),
        k(122, look=4, src=(STAND,61), R=(-146,-160), rb=198, L=(-128,4), lb=6, turn=(38,14), bow=4, nod=-2, hip=36, near=foot(-34,-16), far=foot(9,8,1), wing=.85, lid=.4),
        k(129, look=6, src=(STAND,65), R=(-128,-126), rb=232, L=(-76,-6), lb=-8, turn=(42,32), bow=24, nod=-10, hip=35.6, near=foot(-33,-28), far=foot(12), wing=.7, lid=.1),
        # the third, at her ankles: both knives down on it, it throws her chest up once, and the leg goes from under her
        k(134, look=14, src=(STAND,67), R=(-78,-62), rb=296, L=(-62,-48), lb=-38, turn=(34,28), bow=54, nod=-14, hip=31, near=foot(-32,-44), far=foot(15), wing=.8, lid=0),
        k(138, look=-14, src=(STAND,69), R=(-116,-96), rb=262, L=(-92,-62), lb=-60, turn=(40,44), bow=8, nod=6, hip=36, near=foot(-34,-50,3), far=foot(7,24,9), wing=1.15, lid=.6),
        k(144, look=22, src=(STAND,72), R=(-76,-60), rb=272, L=(-38,-40), lb=-84, turn=(36,28), bow=66, nod=10, hip=29, near=foot(-13,-58), far=foot(23), wing=.75, lid=.8),
        k(150, look=32, src=(STAND,75), R=(-74,-62), rb=272, L=(-30,-36), lb=-85, turn=(36,26), bow=76, nod=14, hip=27, near=foot(-8,-60), far=foot(25), wing=.72, lid=.9),
        # nothing left but breath
        k(159, look=20, src=(STAND,79), R=(-76,-66), rb=272, L=(-33,-42), lb=-85, turn=(36,28), bow=67, nod=7, hip=28.2, near=STAY, far=STAY, wing=.88, lid=.6),
        k(168, look=31, src=(STAND,84), R=(-74,-62), rb=272, L=(-30,-36), lb=-85, turn=(36,26), bow=76, nod=14, hip=27, near=STAY, far=STAY, wing=.74, lid=.9),
        k(177, look=19, src=(STAND,88), R=(-76,-66), rb=272, L=(-33,-42), lb=-85, turn=(36,28), bow=67, nod=6, hip=28.2, near=STAY, far=STAY, wing=.88, lid=.6),
        k(183, look=23, src=(STAND,91), R=(-75,-64), rb=272, L=(-31,-39), lb=-85, turn=(36,27), bow=72, nod=10, hip=27.6, near=STAY, far=STAY, wing=.8, lid=.7),
        k(194, look=2, src=(STAND,97), R=(-116,-40), rb=226, roll=0, L=(-30,10), lb=-114, turn=(44,42), bow=40, nod=-4, hip=34, near=foot(-24,-36), far=foot(17), wing=.65, lid=.1),
        rest(206,'sender', ground='foot')], 69, kind='burst', limb=('LeftHand',.7), **SENDER),
}
