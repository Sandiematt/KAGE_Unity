"""Tsugumi's ordinary attacks: everything that comes from TsugumiMoves.cs, and her two shoves. The plan of every move is docs/act2-sprite-moves/tsugumi.md.
Fields: moves.py and the first lines of tsugumi_parts.py.

A clip is written in the time of the fight, 60 frames a second, with the numbers of the C#: what a key says for frame 24 is on the screen on frame 24,
and her cloth swings in that time. blow() lays the exposures where the game shows them (played.exposure): evenly up to a hit window, two through each
window, evenly through the recovery. Between keys every number runs along one smooth curve that never overshoots, so a hold that should live needs two
keys a little apart. A key is k(frame, ...), and says only what changes there:
  src        (take, its frame): the trunk, and whatever no other field aims
  R L        her near and her far arm: (upper arm, forearm), degrees up from ahead. None gives it back to the take
  rb lb      the angle of the knife in either hand. ry ly turn it toward the camera
  turn       (hips, chest) toward the camera. A high chest has the far shoulder ahead, a low one the near shoulder
  lean bow   how far her trunk leans forward from upright, degrees (below 0 back), and how much more its upper half than its lower one
  nod tilt   how far her neck and her head lean forward from upright. The head goes a fifth of the way with the trunk where no tilt is given, so that
             the hat never hides her eye. None gives trunk or neck back to the take
  hip        the height of her hips, mm
  near far   a leg: on(ahead of her hips, lean, off the deck), STAY where it stood at the key before, air(thigh, shin, foot), or None for the take's own
  yaw        degrees the whole of her has turned away from the camera. Her eyes stay on him as long as her neck allows
Any other name is a field of the clip, a number (wing, lid, roll, off_roll, wind) or one that steps (ground, left, right, carry, off_carry, limbs).
go is where the move carries her, [(from, to, metres)]. A foot that stands is held to the deck against it.
"""
from math import acos, atan2, cos, degrees, hypot, radians, sin

from characters.tsugumi import CLIPS as HERS         # tsugumi.py asks for this file last: her Idle is there, and the other stance with her states

METRE = 172/(1.07*1.26*5.12*1.9/2.98)       # a metre of the fight on her sheets, mm
THIGH, SHIN, ANKLE = 27.05, 18.68, 5.82     # her legs as they are drawn, and how high the ankle is over the deck, mm
FLAT = -42.5                                # where the foot bone points when the sole is on the deck
HEEL, BALL = (-4.8,-ANKLE), (7.8,-ANKLE)    # where a foot rolls, from its ankle
STAY = 'stay'
# What a take does itself, by the frames used here: how far its hip sockets are ahead of its hips and over them (near, far), mm. The renderer leaves them
# where the take has them. A key with a take that is not listed works too, but her feet may then stand up to 9 mm from where on() puts them.
TAKES = {
    ('Pro Sword and Shield Pack/sword and shield jump',24): (1.1,-3.5,4.5,-2.7),
    ('Agile/Flying Knee Punch Combo',20): (6.7,-2.4,0.0,-1.7),
    ('Agile/Flying Knee Punch Combo',26): (6.6,-2.1,-0.4,-2.9),
    ('Agile/Flying Knee Punch Combo',30): (6.5,-3.3,-1.3,-2.6),
    ('Agile/Flying Knee Punch Combo',40): (3.1,-3.0,2.5,-3.4),
    ('Agile/Stabbing',18): (-3.0,-2.7,7.9,-2.4),
    ('Agile/Stabbing',20): (-0.8,-3.0,6.8,-2.1),
    ('Agile/Stabbing',30): (4.3,-2.6,3.3,-1.2),
    ('Agile/Stabbing',31): (4.5,-2.5,3.1,-1.3),
    ('Agile/Stabbing',32): (4.5,-2.6,3.0,-1.4),
    ('Agile/Stabbing',33): (4.4,-2.6,3.0,-1.4),
    ('Agile/Stabbing',34): (4.3,-2.7,3.1,-1.5),
    ('Agile/Stabbing',35): (4.2,-2.7,3.2,-1.5),
    ('Agile/Stabbing',37): (4.1,-2.7,3.3,-1.6),
    ('Agile/Stabbing',40): (3.8,-2.6,3.5,-1.6),
    ('Pro Magic Pack/Standing 2H Magic Attack 01',16): (2.3,-2.1,3.7,-3.8),
    ('Pro Magic Pack/Standing 2H Magic Attack 01',20): (3.2,-2.2,3.3,-3.3),
    ('Pro Magic Pack/Standing 2H Magic Attack 01',24): (3.3,-1.6,4.2,-2.3),
    ('Pro Magic Pack/Standing 2H Magic Attack 01',26): (3.1,-1.3,4.9,-1.6),
    ('Pro Magic Pack/Standing 2H Magic Attack 01',28): (2.9,-1.2,5.1,-1.2),
    ('Pro Magic Pack/Standing 2H Magic Attack 01',31): (3.0,-1.7,5.0,-1.2),
    ('Pro Magic Pack/Standing 2H Magic Attack 01',39): (2.3,-3.7,1.9,-3.7),
    ('Pro Magic Pack/Standing 2H Magic Attack 01',42): (2.2,-3.6,1.9,-3.9),
    ('Pro Magic Pack/Standing 2H Magic Attack 01',44): (2.1,-3.5,2.1,-3.9),
    ('Pro Magic Pack/Standing 2H Magic Attack 01',45): (2.0,-3.4,2.2,-4.0),
    ('Pro Magic Pack/Standing 2H Magic Attack 01',46): (2.0,-3.3,2.3,-4.0),
    ('Pro Magic Pack/Standing 2H Magic Attack 01',54): (-1.8,-3.3,6.4,-3.3),
    ('Pro Magic Pack/Standing 2H Magic Attack 01',58): (-4.0,-3.2,8.0,-2.8),
    ('Pro Magic Pack/Standing 2H Magic Attack 01',64): (-4.3,-3.0,8.4,-2.0),
    ('Pro Melee Axe Pack/standing melee attack kick ver. 1',14): (2.5,-1.6,5.2,-1.8),
    ('Pro Melee Axe Pack/standing melee attack kick ver. 1',17): (3.6,-0.6,4.6,-1.6),
    ('Pro Melee Axe Pack/standing melee attack kick ver. 1',22): (4.9,0.5,3.5,-1.5),
    ('Pro Melee Axe Pack/standing melee attack kick ver. 1',23): (4.9,0.4,3.5,-1.6),
    ('Pro Melee Axe Pack/standing melee attack kick ver. 1',28): (3.5,-1.5,4.4,-1.7),
    ('Pro Sword and Shield Pack/sword and shield attack',22): (3.0,-2.3,4.1,-2.4),
    ('Pro Sword and Shield Pack/sword and shield attack',28): (2.3,-2.8,4.2,-2.7),
    ('Pro Sword and Shield Pack/sword and shield attack',42): (3.7,-3.0,1.8,-3.5),
    ('Pro Sword and Shield Pack/sword and shield attack',46): (5.5,-2.6,0.7,-2.8),
    ('Pro Sword and Shield Pack/sword and shield attack',58): (0.5,-2.4,5.4,-3.3),
    ('Pro Sword and Shield Pack/sword and shield idle',1): (-4.5,-2.9,8.0,-3.1),
    ('Pro Sword and Shield Pack/sword and shield idle',4): (-4.2,-2.9,7.9,-3.0),
    ('Pro Sword and Shield Pack/sword and shield idle',8): (-3.0,-3.0,7.5,-2.9),
    ('Pro Sword and Shield Pack/sword and shield idle',10): (-2.3,-3.0,7.2,-2.9),
    ('Pro Sword and Shield Pack/sword and shield idle',12): (-1.8,-3.0,6.9,-2.8),
    ('Pro Sword and Shield Pack/sword and shield idle',14): (-1.4,-3.0,6.7,-2.8),
    ('Pro Sword and Shield Pack/sword and shield idle',16): (-1.1,-3.0,6.5,-2.8),
    ('Pro Sword and Shield Pack/sword and shield idle',18): (-1.0,-3.0,6.5,-2.8),
    ('Pro Sword and Shield Pack/sword and shield idle',20): (-0.8,-3.0,6.4,-2.8),
    ('Pro Sword and Shield Pack/sword and shield idle',21): (-0.8,-3.0,6.3,-2.8),
    ('Pro Sword and Shield Pack/sword and shield idle',23): (-0.6,-3.1,6.2,-2.8),
    ('Pro Sword and Shield Pack/sword and shield idle',24): (-0.5,-3.1,6.2,-2.8),
    ('Pro Sword and Shield Pack/sword and shield idle',26): (-0.4,-3.1,6.1,-2.8),
    ('Pro Sword and Shield Pack/sword and shield slash',12): (-4.9,-3.9,8.0,-2.9),
    ('Pro Sword and Shield Pack/sword and shield slash',14): (-3.5,-3.2,7.2,-3.5),
    ('Pro Sword and Shield Pack/sword and shield slash',19): (3.2,-3.6,2.4,-2.8),
    ('Pro Sword and Shield Pack/sword and shield slash',21): (4.0,-4.0,0.8,-2.9),
    ('Pro Sword and Shield Pack/sword and shield slash (5)',4): (-2.6,-3.7,7.5,-2.3),
    ('Pro Sword and Shield Pack/sword and shield slash (5)',6): (-2.6,-3.5,7.4,-2.6),
    ('Pro Sword and Shield Pack/sword and shield slash (5)',8): (-2.5,-3.6,6.9,-3.0),
    ('Pro Sword and Shield Pack/sword and shield slash (5)',10): (-2.5,-3.9,6.5,-3.2),
    ('Pro Sword and Shield Pack/sword and shield slash (5)',12): (-2.0,-4.4,6.4,-2.6),
    ('Pro Sword and Shield Pack/sword and shield slash (5)',18): (-0.2,-4.1,4.9,-2.9),
    ('Pro Sword and Shield Pack/sword and shield slash (5)',20): (-0.1,-3.8,4.0,-3.7),
    ('Pro Sword and Shield Pack/sword and shield slash (5)',22): (0.1,-3.6,3.4,-4.1),
    ('Pro Sword and Shield Pack/sword and shield slash (5)',28): (-1.0,-3.3,4.2,-4.4),
    ('Pro Sword and Shield Pack/sword and shield slash (5)',34): (-3.4,-4.0,7.0,-3.2),
}
STILL = 0, -2.7, 0, -2.7


def on(x, lean=0, up=0):
    """A foot whose flat ankle would stand x mm ahead of her hips, or that stays where it stood when x is STAY. lean: degrees she is up on the ball of it
    (below 0) or back on the heel (above 0)."""
    return 'on', x, lean, up


def air(thigh, shin, sole):
    """A leg in the air: where thigh, shin and foot point, degrees up from ahead."""
    return 'air', thigh, shin, sole


def k(at, **says):
    return at, says


def curve(keys):
    """A smooth line through {frame: number}. It never overshoots."""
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


def leg(hip, socket, stands):
    """Thigh, shin and foot of a leg from her hips, hip mm up, to a foot that is on() the deck."""
    x, lean, up = stands
    px, pz = HEEL if lean>0 else BALL
    c, s = cos(radians(lean)), sin(radians(lean))
    x, z = x+px-(px*c-pz*s)-socket[0], up-(px*s+pz*c)-(hip+socket[1])
    d = min(hypot(x,z),(THIGH+SHIN)*.997)
    aim, knee = atan2(z,x), acos(max(-1,min(1,(THIGH**2+d*d-SHIN**2)/(2*THIGH*d))))
    shin = degrees(atan2(d*sin(aim)-THIGH*sin(aim+knee),d*cos(aim)-THIGH*cos(aim+knee)))
    return degrees(aim+knee), shin-360 if shin>60 else shin, FLAT+lean


def timed(total, hits, counts=None):
    """The frame of the fight on which each exposure comes up, and the exposures that strike. counts: how many lie before each window, and after the last."""
    edges = [0]+[b+1 for _,b in hits]
    counts = counts or [max(3,round((a-e)/2.5)) for (a,_),e in zip(hits,edges)]+[max(4,round((total-edges[-1])/3.3))]
    at, strikes = [], []
    for (a,b),e,n in zip(hits,edges,counts):
        at += [e+(a-e)*i/n for i in range(n)]
        strikes.append(len(at))
        at += [a,(a+b+1)/2]
    at += [edges[-1]+(total-edges[-1])*i/counts[-1] for i in range(counts[-1])]
    return at, strikes


ARMS = dict(R=('RightArm','RightForeArm'), L=('LeftArm','LeftForeArm'))
LEGS = dict(near=('RightUpLeg','RightLeg','RightFoot'), far=('LeftUpLeg','LeftLeg','LeftFoot'))
NAMES = dict(rb='blade', lb='off_blade', ry='weapon_yaw', ly='off_yaw')
STEPS = ('ground','carry','off_carry','left','right','limbs')
AHEAD = dict(hips=1.6, chest=.8)            # frames her hips and her chest are ahead of her hands


def first(v):
    return v[0] if isinstance(v,list) else v


def rest(at, stance=None, **more):
    """Her stance, which a clip leaves and settles into."""
    idle = HERS.get('Idle@'+stance if stance else 'Idle') or HERS['Idle']
    aimed = lambda side: tuple(first(idle['point'][side+bone][0]) for bone in ('Arm','ForeArm'))
    s, bend = idle['stand'], idle.get('bend',{})
    own, legs = TAKES.get((idle['source'],1),STILL), [first(idle['point'].get(bone,(0,))[0]) for bone in ('LeftUpLeg','LeftLeg')]
    high = ANKLE-own[1]+(((THIGH+SHIN)*s['reach'])**2-max(s['front'],s['back'])**2)**.5
    if any(legs):           # a stance that aims its legs itself: the front sole is flat
        high = ANKLE-own[3]-THIGH*sin(radians(legs[0]))-SHIN*sin(radians(legs[1]))
    says = dict(src=(idle['source'],1), R=aimed('Right'), L=aimed('Left'), rb=first(idle['blade']), lb=first(idle['off_blade']),
                ry=first(idle.get('weapon_yaw',0)), ly=first(idle.get('off_yaw',0)), turn=(first(idle.get('stance_yaw',50)),first(idle.get('chest_yaw',43))),
                lean=None, nod=None, spine=first(bend.get('Spine',0)), neck=first(bend.get('Neck',0)), hip=high, near=on(-s['back'],s.get('lean',0)), far=on(s['front']),
                **{n:first(idle.get(n,0)) for n in ('wing','lid','roll','off_roll')})
    return at, dict(says, rests=True, **more)


def nearest(keys, i, step):
    """Write the angles of a stance the way round that is nearest to the next key that has them."""
    here = keys[i][1]
    for name in ('R','L','rb','lb','roll','off_roll'):
        j = i+step
        while 0<=j<len(keys) and not keys[j][1].get(name):
            j += step
        if 0<=j<len(keys):
            turn = lambda a, b: a+360*round((b-a)/360)
            other = keys[j][1][name]
            here[name] = tuple(turn(a,b) for a,b in zip(here[name],other)) if isinstance(other,tuple) else turn(here[name],other)


def blow(total, hits, keys, go=(), counts=None, **fields):
    """The fields of a clip from its keys, for a move of so many frames with these hit windows [(from, to)]."""
    at, strikes = timed(total,hits,counts)
    keys = sorted(((f,dict(s)) for f,s in keys),key=lambda key:key[0])
    for i,step in ((0,1),(len(keys)-1,-1)):
        if keys[i][1].pop('rests',None):
            nearest(keys,i,step)
    at = [2*round(f/2,2) for f in at]
    at[-1] = 2*round(at[-1]/2)          # the last one is where she begins to settle, and her cloth is known on whole frames of a take
    said = lambda name: {f:s[name] for f,s in keys if name in s}
    line = lambda given, ahead=0: [round(curve(given)(f+ahead),2) for f in at]
    spec = dict(source=[(f/2,*s['src']) for f,s in keys if 'src' in s], frames=[int(f/2) if f%2==0 else round(f/2,2) for f in at],
                strikes=strikes, point={}, bend={})

    for name,bones in ARMS.items():
        aims = {f:v for f,v in said(name).items() if v}
        if aims:
            held = line({f:.95 if v else 0. for f,v in said(name).items()})
            for i,bone in enumerate(bones):
                spec['point'][bone] = line({f:v[i] for f,v in aims.items()}), held

    gone = lambda f: METRE*sum(m*max(0,min(1,(f-a)/(b-a))) for a,b,m in go)
    hip = curve(said('hip')) if said('hip') else None
    own = {f:TAKES.get(s['src'],STILL) for f,s in keys if 'src' in s}
    socket = [curve({f:v[i] for f,v in own.items()}) for i in range(4)]
    for n,(name,bones) in enumerate(LEGS.items()):
        place, order = {}, sorted(said(name))
        if not any(said(name).values()):
            continue
        for f in order:             # where a standing foot is on the deck, whatever carries her over it
            v = said(name)[f]
            if v==STAY:
                place[f] = place[max(g for g in place if g<f)]
            elif v and v[0]=='on':
                place[f] = (place[max(g for g in place if g<f)][0] if v[1]==STAY else v[1]+gone(f)), v[2], v[3]
        stood = lambda f, p: leg(hip(f),(socket[2*n](f),socket[2*n+1](f)),(p[0]-gone(f),p[1],max(0,p[2])))
        angles = {f:stood(f,place[f]) if f in place else said(name)[f][1:] for f in order if said(name)[f]}
        lines = [curve({f:a[i] for f,a in angles.items()}) for i in range(3)]
        rows = []
        for f in at:
            a, b = max((g for g in order if g<=f),default=order[0]), min((g for g in order if g>=f),default=order[-1])
            if a in place and b in place:
                i = j = order.index(a)
                while i and order[i-1] in place: i -= 1
                while j+1<len(order) and order[j+1] in place: j += 1
                rows.append(stood(f,[curve({g:place[g][m] for g in order[i:j+1]})(f) for m in range(3)]))
            else:
                rows.append([c(f) for c in lines])
        held = line({f:1. if v else 0. for f,v in said(name).items()})
        for i,bone in enumerate(bones):
            spec['point'][bone] = [round(r[i],2) for r in rows], held

    for i,(name,field) in enumerate((('hips','stance_yaw'),('chest','chest_yaw'))):
        spec[field] = line({f:v[i] for f,v in said('turn').items()},AHEAD[name])
    for name,bone in (('spine','Spine'),('neck','Neck')):         # as her stance bends them
        if any(said(name).values()):
            spec['bend'][bone] = line({**dict.fromkeys((f for f,_ in keys),0),**said(name)})
    trunk = {}
    for name,bones in (('nod',(('Neck',0),)),('lean',(('Spine',-.5),('Spine1',.5)))):
        aims = {f:v for f,v in said(name).items() if v is not None}
        if aims:
            held, bow = line({f:0. if v is None else .9 for f,v in said(name).items()}), curve(said('bow') or {0:0})
            for bone,more in bones:
                trunk[bone] = [round(90-a-more*bow(f),2) for f,a in zip(at,line(aims,AHEAD['chest']))], held
            if name=='lean':
                tilt = {f:max(-9,min(13,a*.22)) for f,a in aims.items()}
                trunk['Head'] = [round(90-a,2) for a in line({**tilt,**said('tilt')})], held
    # from the waist up: turning a bone takes everything over it along
    spec['point'] = {**{b:trunk[b] for b in ('Spine','Spine1','Neck','Head') if b in trunk}, **spec['point']}
    for name in dict.fromkeys(n for _,s in keys for n in s):
        given = said(name)
        if name in STEPS:
            spec[name] = [given[max((g for g in given if g<=f+.01),default=min(given))] for f in at]
        elif name=='yaw':
            spec['yaw'] = line(given)
            # her eyes stay on him while the rest of her turns, as long as her neck allows
            spec['head_yaw'] = [round(max(-70,min(70,(y+180)%360-180)),1) for y in spec['yaw']]
        elif name not in ('src','R','L','turn','lean','bow','nod','tilt','spine','neck','hip','near','far') and any(given.values()):
            spec[NAMES.get(name,name)] = line(given)
    return {**dict(kind='slash',ground='foot',cancel=strikes[-1]+4), **spec, **fields}


SHIELD, MAGIC, AXE = 'Pro Sword and Shield Pack/sword and shield ', 'Pro Magic Pack/Standing ', 'Pro Melee Axe Pack/'
STAND, STAB, LEAP = SHIELD+'idle', 'Agile/Stabbing', 'Agile/Flying Knee Punch Combo'
KICK = AXE+'standing melee attack kick ver. 1'          # 17 the knee is up, 22 the leg is straight
CUT, LOW, PALMS = SHIELD+'slash', SHIELD+'slash (5)', MAGIC+'2H Magic Attack 01'
HEEL_OF, KNEE_OF, ELBOW_OF, RINGS = ('RightFoot',.7), ('RightLeg',0), ('RightArm',1.), [('RightHand',.9),('LeftHand',.9)]

# ---- Delivery -------------------------------------------------------------------------------------------------------
CLIPS = {
    # The far knife goes to her near shoulder like a letter into a sleeve, her elbow at him. Then the arm opens, level across him, off one long step.
    'tsugumi.slit': blow(44,[(18,21)],[
        rest(0),
        k(4, src=(STAND,4), L=(-56,34), lb=14, ly=56, R=(-120,-106), rb=-144, turn=(56,66), lean=2, hip=44.5, near=STAY, far=STAY),
        k(9, src=(STAND,8), L=(-14,168), lb=4, ly=150, R=(-128,-108), rb=-146, turn=(68,118), lean=-4, hip=41.5, near=STAY, far=STAY),
        k(15, src=(STAND,12), L=(-2,177), lb=0, ly=164, R=(-136,-118), rb=-154, turn=(76,130), lean=-9, hip=39.5, near=STAY, far=on(19,0,3), lid=.3),
        k(16.3, L=(0,179), lb=-1, ly=166, R=(-137,-121), rb=-156, turn=(75,132), lean=-8, hip=39, near=STAY, far=on(23,0,4)),
        k(18, src=(STAB,33), L=(-6,-4), lb=6, ly=2, R=(-150,-164), rb=-170, turn=(34,70), lean=36, hip=39, near=on(-27,-34), far=on(29.5), wing=.5, lid=0),
        k(22, src=(STAB,35), L=(-34,-34), lb=-28, ly=-14, R=(-156,-172), rb=-176, turn=(26,54), lean=39, hip=36, near=on(STAY,-42), far=STAY, wing=.6),
        k(27, src=(STAB,37), L=(-44,-44), lb=-40, ly=-14, R=(-152,-168), rb=-176, turn=(26,42), lean=34, hip=35, near=on(STAY,-46), far=STAY, wing=.4),
        k(34, src=(STAND,16), L=(-54,-10), lb=-24, ly=-6, R=(-122,-112), rb=-150, turn=(44,44), lean=0, hip=45, near=on(-16,-14), far=on(15,-10,4), wing=.1),
        k(39, src=(STAND,20), L=(-46,24), lb=0, ly=4, R=(-113,-105), rb=-147, turn=(50,43), lean=-3, hip=47, near=on(-13), far=on(20.5), wing=0),
        rest(44)], go=[(8,19,.32),(27,39,-.32)], kind='slash', blow='off'),

    # She gets small and turns a shoulder to him, the near knee drawn up. The heel goes round along the deck and stays there, and she leans away from it.
    'tsugumi.doorstep': blow(48,[(20,25)],[
        rest(0),
        k(8, src=(STAND,8), L=(-14,64), lb=74, R=(-122,-112), rb=-144, turn=(46,40), lean=12, hip=36.5, near=on(-8,-24,3), far=on(12,-8), wing=.05, yaw=16),
        k(16, src=(STAND,14), L=(-4,80), lb=94, R=(-130,-130), rb=-154, turn=(40,30), lean=22, hip=25.5, near=air(30,-118,-62), far=on(4,-48), wing=.1, yaw=30, lid=.3),
        k(20, src=(STAND,18), L=(-10,78), lb=90, R=(-142,-160), rb=-172, turn=(30,40), lean=-18, bow=-6, tilt=-4, hip=22.5, near=on(39,20), far=on(5,-54), wing=.6, yaw=2, lid=0),
        k(25, src=(STAND,20), L=(0,80), lb=94, R=(-148,-168), rb=-178, turn=(30,40), lean=-24, bow=-6, tilt=-4, hip=22, near=on(39.5,14), far=on(5,-54), wing=.75, yaw=-9),
        k(30, src=(STAND,21), L=(-6,74), lb=90, R=(-146,-164), rb=-176, turn=(32,40), lean=-16, tilt=-2, hip=22.5, near=on(39,10), far=on(5,-53), wing=.5, yaw=-14),
        k(36, src=(STAND,23), L=(-20,58), lb=62, R=(-130,-128), rb=-160, turn=(40,42), lean=12, hip=34, near=air(-20,-92,-42), far=on(5,-28), wing=.3, yaw=-7),
        k(42, src=(STAND,26), L=(-28,48), lb=34, R=(-116,-108), rb=-148, turn=(48,43), lean=4, hip=43, near=on(-9,-20,2), far=on(15,-4), wing=.1, yaw=-1),
        rest(48)], go=[(8,21,.34),(30,43,-.34)], kind='kick', limb=HEEL_OF),

    # Up on her toes with both knives over her hat and the mantle lifting. A short hop at him, and she comes down on the two points with all of herself.
    'tsugumi.waxSeal': blow(68,[(26,30)],[
        rest(0),
        k(5, src=(PALMS,16), L=(-20,60), lb=60, R=(-142,-140), rb=-160, turn=(48,44), lean=12, hip=41, near=on(-9,-10,3), far=on(16,0), wing=.1),
        k(4.5, roll=180),        # a knife turns over in her hand in one exposure: slower, it is on edge for three and looks like a needle
        k(7, roll=0),
        k(12, src=(PALMS,28), L=(76,106), lb=124, R=(-262,-236), rb=-222, turn=(44,40), lean=-8, bow=8, tilt=-10, hip=55, near=on(-3,-40), far=on(5,-36), wing=.7),
        k(22, src=(PALMS,31), L=(84,116), lb=140, R=(-266,-234), rb=-206, turn=(42,38), lean=-14, bow=14, tilt=-12, hip=56.5, near=STAY, far=STAY, wing=1, lid=.3),
        k(26, src=(PALMS,39), L=(-8,-14), lb=-18, R=(-378,-384), rb=-390, turn=(24,34), lean=42, tilt=6, hip=39.5, near=on(-30,-46), far=on(26), wing=.6, lid=0),
        k(30, src=(PALMS,42), L=(-54,-46), lb=-42, R=(-422,-412), rb=-412, turn=(20,32), lean=56, tilt=10, hip=32.5, near=STAY, far=STAY, wing=.3),
        k(42, src=(PALMS,45), L=(-57,-48), lb=-45, R=(-425,-414), rb=-415, turn=(20,30), lean=59, tilt=12, hip=31.5, near=STAY, far=STAY, wing=.05),
        k(50, roll=0, src=(PALMS,54), L=(-46,-14), lb=-6, R=(-434,-400), rb=-404, turn=(32,36), lean=36, hip=36, near=on(-24,-34), far=STAY, wing=.05),
        k(58, roll=0, src=(PALMS,64), L=(-40,20), lb=10, R=(-464,-444), rb=-472, turn=(44,40), lean=14, hip=42, near=on(-14,-12), far=on(21,0,3), wing=.1),
        k(61, roll=180),
        rest(68)], go=[(16,27,.46),(46,61,-.40)], kind='slash', blow='off', moves=['tsugumi.waxSeal.air']),

    # He has come to the door himself: her elbow under his chin, her heel on his foot, and the rings of both knives in his middle, which throws her back too.
    'tsugumi.coldCall': blow(85,[(18,21),(35,39),(54,58)],[
        rest(0, limbs=ELBOW_OF),
        k(2.5, off_roll=0),
        k(5, off_roll=180),
        k(8, src=(STAB,18), R=(-116,22), rb=214, L=(-100,-40), lb=170, turn=(56,66), lean=-2, hip=41, near=STAY, far=STAY),
        k(14, src=(STAB,20), R=(-122,38), rb=222, L=(-114,-56), lb=172, turn=(60,72), lean=-8, nod=10, hip=38.5, near=STAY, far=on(21,0,3), lid=.25),
        k(18, src=(STAB,32), R=(28,178), rb=200, L=(-122,-70), lb=178, turn=(0,-86), lean=42, nod=-36, tilt=-14, hip=42.5, near=on(-27,-44), far=on(28), wing=.4, lid=0),
        k(22, src=(STAB,34), R=(36,184), rb=204, L=(-126,-76), lb=180, turn=(-2,-88), lean=39, nod=-38, tilt=-16, hip=44, near=STAY, far=STAY, wing=.3, limbs=HEEL_OF),
        k(29, src=(STAND,10), R=(-96,-10), rb=210, nod=8, L=(-104,-40), lb=184, turn=(26,20), lean=-2, hip=46, near=air(52,-74,-10), far=on(1), wing=.35),
        k(32, src=(STAND,12), R=(-110,-30), rb=208, L=(-108,-46), lb=184, turn=(26,20), lean=-8, hip=47, near=air(60,-62,0), far=on(-1), wing=.4),
        k(35, src=(STAND,14), R=(-130,-70), rb=202, L=(-116,-56), lb=182, turn=(16,10), lean=24, hip=38.5, near=on(26), far=on(-16,-36), wing=.2),
        k(40, src=(STAND,16), R=(-132,-60), rb=196, L=(-118,-50), lb=180, turn=(14,8), lean=30, hip=36.5, near=STAY, far=STAY, wing=.1, limbs=RINGS),
        k(49, src=(PALMS,26), R=(-138,20), rb=176, L=(-130,28), lb=172, turn=(36,34), lean=0, hip=39, near=on(20), far=on(-17,-24), lid=.3),
        k(54, src=(PALMS,39), R=(-12,-10), rb=172, L=(-6,-6), lb=174, turn=(16,30), lean=42, hip=37, near=on(24), far=on(-28,-46), wing=.6, lid=0),
        k(59, off_roll=180, src=(PALMS,42), R=(-10,-8), rb=174, L=(-4,-4), lb=176, turn=(14,30), lean=45, hip=36, near=STAY, far=STAY, wing=.7),
        k(64, src=(PALMS,46), R=(-60,-20), rb=200, L=(-40,20), lb=100, turn=(26,34), lean=16, hip=43, near=on(12,-20), far=on(-14,-30), wing=.95),
        k(65.5, off_roll=180),
        k(68.5, off_roll=0),
        k(71, src=(STAND,20), R=(-110,-90), rb=212, L=(-30,44), lb=40, turn=(42,40), lean=6, hip=44, near=air(-96,-140,-90), far=air(-40,-100,-40), wing=1),
        k(77, src=(STAND,24), R=(-112,-104), rb=214, L=(-34,40), lb=28, turn=(48,42), lean=12, hip=38, near=on(-14,-10), far=on(20), wing=.5),
        rest(85)], go=[(9,18,.24),(27,35,.10),(44,54,.18),(61,77,-.62)], kind='palm'),

    # Return to sender, unopened: her knee stands between them for as long as he cares to look at it, and then the heel goes straight out at his chest.
    'tsugumi.returned': blow(52,[(17,23)],[
        rest(0),
        k(6, src=(KICK,14), R=(-108,-90), rb=-150, L=(-40,42), lb=36, turn=(40,36), lean=0, hip=47.5, near=air(16,-108,-50), far=on(6), wing=.1),
        k(15, src=(KICK,17), R=(-104,-80), rb=-154, L=(-46,46), lb=46, turn=(36,32), lean=8, hip=46.5, near=air(44,-92,-16), far=on(4), wing=.1, lid=.3),
        k(19, src=(KICK,22), R=(-136,-150), rb=-176, L=(-60,20), lb=70, turn=(16,24), lean=-26, bow=8, hip=48, near=air(-3,-9,62), far=on(-4,-8), wing=.7, lid=0),
        k(24, src=(KICK,23), R=(-140,-158), rb=-180, L=(-64,16), lb=74, turn=(14,22), lean=-28, bow=8, hip=48, near=air(-5,-11,60), far=on(-4,-10), wing=.8),
        k(29, src=(KICK,28), R=(-130,-136), rb=-168, L=(-54,30), lb=60, turn=(26,30), lean=-12, hip=48, near=air(26,-70,-10), far=on(0), wing=.5),
        k(38, src=(STAND,20), R=(-114,-104), rb=-150, L=(-34,44), lb=32, turn=(44,40), lean=2, hip=46, near=air(-52,-122,-70), far=on(10), wing=.2),
        k(44, src=(STAND,24), R=(-112,-104), rb=-147, L=(-30,46), lb=26, turn=(49,43), lean=2, hip=45, near=on(-13,-6), far=on(17), wing=.05),
        rest(52)], go=[(9,18,.20),(29,41,-.20)], kind='kick', limb=HEEL_OF),
}

# ---- Return to Sender -----------------------------------------------------------------------------------------------
SENDER = dict(stance='sender')
CLIPS.update({
    # A claw over the brim of her hat, its point at him. It rakes down his face, and the other knife comes up under his ribs out of the crouch.
    'tsugumi.talon': blow(63,[(19,22),(36,40)],[
        rest(0,'sender'),
        k(2.5, roll=180),
        k(5, roll=0),
        k(9, src=(CUT,12), R=(96,128), rb=-104, L=(-36,34), lb=214, turn=(44,40), lean=6, hip=40, near=STAY, far=STAY, wing=.6),
        k(15, src=(CUT,14), R=(110,140), rb=-112, L=(-44,30), lb=212, turn=(48,46), lean=-2, hip=41, near=STAY, far=on(17,0,3), wing=.8, lid=.3),
        k(19, src=(CUT,19), R=(2,-4), rb=-40, L=(-96,-30), lb=200, turn=(14,-14), lean=34, hip=38, near=on(-34,-36), far=on(22), wing=.5, lid=0),
        k(22, roll=0, src=(CUT,21), R=(-26,-24), rb=-62, L=(-104,-50), lb=196, turn=(8,-22), lean=42, hip=35, near=STAY, far=STAY, wing=.3),
        k(26.5, roll=0),
        k(29, roll=180, src=(LOW,10), R=(-104,-84), rb=-128, L=(-74,-74), lb=-58, turn=(18,16), lean=48, hip=34, near=on(-33,-52), far=STAY, wing=.1),
        k(32, roll=180, src=(LOW,12), R=(-124,-118), rb=-146, L=(-60,-70), lb=-46, turn=(22,24), lean=50, hip=33.5, near=STAY, far=STAY, wing=.1, lid=.2),
        k(36, src=(STAB,32), R=(-128,-140), rb=-150, L=(-8,2), lb=8, turn=(40,78), lean=38, hip=38, near=on(-30,-44), far=on(25), wing=.6, lid=0),
        k(41, src=(STAB,34), R=(-134,-150), rb=-160, L=(8,34), lb=36, turn=(38,80), lean=18, hip=43, near=STAY, far=STAY, wing=.9),
        k(47, src=(STAB,37), R=(-140,-154), rb=-168, L=(26,60), lb=70, turn=(42,70), lean=6, hip=44.5, near=on(STAY,-40), far=STAY, wing=.7),
        k(54, src=(STAND,20), R=(-142,-100), rb=-176, L=(6,48), lb=-30, turn=(46,54), lean=14, hip=42, near=on(-28,-42), far=on(18), wing=.6),
        rest(63,'sender')], go=[(9,20,.34),(28,37,.26)], kind='slash', blow='both', **SENDER),

    # Neck out and both wings laid back, she glides in along the deck and cuts from under them at his ankles.
    'tsugumi.skim': blow(52,[(20,25)],[
        rest(0,'sender'),
        k(8, src=(LOW,6), R=(-160,-172), rb=-166, L=(-190,-202), lb=-186, turn=(26,18), lean=60, hip=33, near=on(STAY,-45), far=STAY, wing=.9),
        k(13, src=(LOW,8), R=(-164,-178), rb=-170, L=(-196,-208), lb=-192, turn=(18,10), lean=64, hip=33.5, near=on(4,-30,5), far=on(3,-26), wing=1.1),
        k(17, src=(LOW,10), R=(-160,-174), rb=-168, L=(-194,-206), lb=-190, turn=(10,0), lean=66, hip=32, near=on(26,14,3), far=on(-23,-56), wing=1, lid=.3),
        k(20, src=(LOW,18), R=(-46,-30), rb=-20, L=(-192,-204), lb=-188, turn=(-4,-24), lean=64, hip=29, near=on(32), far=on(-35,-60), wing=.8, lid=0),
        k(25, src=(LOW,20), R=(-46,-32), rb=-8, L=(-194,-206), lb=-190, turn=(-10,-34), lean=63, hip=28.5, near=STAY, far=STAY, wing=.8),
        k(31, src=(LOW,22), R=(-22,0), rb=10, L=(-190,-200), lb=-188, turn=(-8,-30), lean=60, hip=29, near=STAY, far=STAY, wing=.5),
        k(38, src=(LOW,28), R=(-56,-26), rb=-24, L=(-120,-60), lb=-150, turn=(14,4), lean=46, hip=33, near=STAY, far=on(15,0,2), wing=.4),
        k(45, src=(LOW,34), R=(-110,-60), rb=-120, L=(-60,10), lb=-138, turn=(36,30), lean=36, hip=37, near=on(-8,-34,7), far=on(17), wing=.5),
        rest(52,'sender')], go=[(9,21,1.05),(21,27,.14)], kind='slash', **SENDER),

    # She dips straight down with both forearms before her, and nothing goes behind. Then she is in the air behind her knee, arms thrown back like wings.
    'tsugumi.flyingKnee': blow(58,[(20,26)],[
        rest(0,'sender'),
        k(8, src=(STAND,8), R=(-84,10), rb=200, L=(-56,24), lb=212, turn=(40,34), lean=34, hip=33, near=on(-30,-40,1), far=STAY, wing=.3),
        k(14, src=(STAND,12), R=(-76,2), rb=196, L=(-56,14), lb=206, turn=(38,30), lean=46, bow=10, hip=32.5, near=on(-34,-54), far=STAY, wing=.1, lid=.3),
        k(17, src=(LEAP,20), R=(-110,-60), rb=210, L=(-80,-10), lb=214, turn=(16,10), lean=20, hip=42, near=air(-40,-130,-70), far=on(-14,-50), wing=.6, ground='foot'),
        k(20, src=(LEAP,26), R=(-146,-166), rb=190, L=(-164,-130), lb=230, turn=(8,-2), lean=-2, hip=44, near=air(16,-104,-60), far=air(-128,-162,-146), wing=1, lid=0, ground='body'),
        k(26, src=(LEAP,30), R=(-152,-176), rb=182, L=(-174,-144), lb=222, turn=(4,-8), lean=-8, hip=44, near=air(24,-110,-66), far=air(-134,-172,-154), wing=1.1),
        k(29.5, near=air(-4,-116,-66), far=air(-94,-180,-160)),
        k(33, src=(LEAP,40), R=(-140,-130), rb=196, L=(-110,-50), lb=224, turn=(20,16), lean=14, hip=40, near=air(-58,-142,-94), far=air(-38,-120,-72), wing=1),
        k(37, src=(LOW,8), R=(-128,-50), rb=196, L=(-60,-22), lb=206, turn=(34,30), lean=42, hip=33.5, near=on(-32,-50), far=on(19), wing=.8, ground='foot'),
        k(43, src=(LOW,6), R=(-134,-44), rb=190, L=(-56,-16), lb=208, turn=(38,34), lean=40, hip=34, near=STAY, far=STAY, wing=.5),
        rest(58,'sender')], go=[(16,28,1.45)], kind='kick', limb=KNEE_OF, moves=['tsugumi.risingKnife.sender'], **SENDER),

    # Straight up off the spot, a hang with the mantle wide open and both points down, and then she falls on him like a hawk.
    'tsugumi.stoop': blow(72,[(32,36)],[
        rest(0,'sender'),
        k(6, src=(LOW,4), R=(-138,-122), rb=-176, L=(-128,-110), lb=-164, turn=(44,40), lean=26, hip=34, near=on(-30,-44,1), far=STAY, wing=.15),
        k(11, roll=180, off_roll=180, src=(LOW,6), R=(-150,-138), rb=-184, L=(-140,-126), lb=-172, turn=(44,40), lean=30, bow=-10, hip=33.5, near=on(-34,-52), far=STAY, wing=0, lid=.2),
        k(14, roll=0, off_roll=0, src=(STAND,8), R=(-228,-226), rb=-226, L=(-226,-230), lb=-232, turn=(44,50), lean=0, hip=52, near=on(-16,-50), far=on(4,-46), wing=.9, ground='foot'),
        k(19, src=(SHIELD+'attack',22), R=(-248,-276), rb=-228, L=(-292,-262), lb=-304, turn=(60,75), lean=-8, tilt=4, hip=44, near=air(-30,-150,-120), far=air(-54,-160,-126), wing=2, ground='body'),
        k(28, src=(SHIELD+'attack',28), R=(-242,-268), rb=-220, L=(-298,-270), lb=-312, turn=(62,73), lean=-12, tilt=8, hip=44, near=air(-20,-146,-114), far=air(-44,-152,-118), wing=2, lid=.3),
        k(32, src=(SHIELD+'jump',24), R=(-410,-418), rb=-420, L=(-402,-410), lb=-414, turn=(16,20), lean=98, nod=70, tilt=34, hip=44, near=air(-186,-214,-200), far=air(-96,-232,-214), wing=.45, lid=0, ground='natural'),
        k(34, ground='foot'),
        k(35, src=(SHIELD+'attack',42), R=(-404,-404), rb=-424, L=(-398,-398), lb=-416, turn=(22,28), lean=56, hip=32.5, near=on(-32,-54), far=on(17), wing=.9, ground='foot'),
        k(48, roll=0, off_roll=0, src=(SHIELD+'attack',46), R=(-408,-408), rb=-428, L=(-402,-402), lb=-420, turn=(24,30), lean=58, hip=31.5, near=STAY, far=STAY, wing=.4),
        k(57, roll=0, off_roll=0),
        k(60, roll=180, off_roll=180, src=(SHIELD+'attack',58), R=(-440,-400), rb=-480, L=(-400,-350), lb=-450, turn=(34,36), lean=36, hip=32, near=on(-26,-44), far=STAY, wing=.4),
        rest(72,'sender')], kind='slash', blow='both', 
        moves=['tsugumi.stoop.air','tsugumi.falseAddress.answer','tsugumi.deadLetters.dive1','tsugumi.deadLetters.dive2','tsugumi.deadLetters.dive3'], **SENDER),

    # Ribs, throat, thigh, and both at once. Each stab comes from another side and at another height.
    'tsugumi.express': blow(102,[(18,20),(33,35),(50,53),(69,73)],[
        rest(0,'sender'),
        k(2.5, roll=180, off_roll=180),
        k(5, roll=0, off_roll=0),
        k(8, src=(STAB,18), R=(-136,-20), rb=-20, L=(-40,60), lb=250, turn=(50,64), lean=16, hip=37, near=STAY, far=STAY, wing=.3),
        k(14, src=(STAB,20), R=(-144,-16), rb=-8, L=(-36,66), lb=256, turn=(52,70), lean=14, hip=36, near=STAY, far=on(16,-8,4), wing=.2, lid=.3),
        k(18, src=(STAB,32), R=(-20,-12), rb=-2, L=(-110,0), lb=-60, turn=(14,-16), lean=34, hip=37, near=on(-33,-40), far=on(23), wing=.4, lid=0),
        k(21, src=(STAB,34), R=(-22,-14), rb=-3, L=(-114,-6), lb=-50, turn=(12,-18), lean=36, hip=36.5, near=STAY, far=STAY, wing=.35),
        k(27, src=(STAB,40), R=(-90,-10), rb=-30, L=(-104,50), lb=30, turn=(24,24), lean=18, hip=39, near=on(-27,-46,4), far=STAY, wing=.2),
        k(33, src=(STAB,30), R=(-130,-60), rb=-70, L=(2,18), lb=10, turn=(42,78), lean=16, tilt=-2, hip=44, near=on(-23,-40), far=on(20), wing=.5),
        k(36, src=(STAB,31), R=(-132,-64), rb=-74, L=(4,20), lb=12, turn=(42,80), lean=16, tilt=-2, hip=44.5, near=STAY, far=STAY, wing=.45),
        k(42, src=(LOW,8), R=(-134,-60), rb=-70, L=(-40,50), lb=70, turn=(44,58), lean=28, hip=38, near=on(-27,-44), far=on(18,-14,4), wing=.2),
        k(47, src=(LOW,10), R=(-134,-70), rb=-62, L=(-40,50), lb=76, turn=(42,56), lean=44, hip=33, near=on(-33,-54), far=on(22,0,3), wing=.3, lid=.2),
        k(50, src=(STAB,33), R=(-46,-38), rb=-28, L=(-150,-160), lb=-160, turn=(10,-24), lean=66, tilt=16, hip=30, near=on(-37,-60), far=on(29), wing=.7, lid=0),
        k(54, src=(STAB,35), R=(-45,-34), rb=-20, L=(-154,-166), lb=-164, turn=(8,-28), lean=68, tilt=16, hip=29.5, near=STAY, far=STAY, wing=.6),
        k(60, src=(PALMS,20), R=(-116,-50), rb=-46, L=(-124,-60), lb=-40, turn=(30,24), lean=26, hip=36, near=on(-28,-44,4), far=STAY, wing=.3),
        k(64, src=(PALMS,26), R=(-154,-20), rb=-12, L=(-148,-14), lb=-6, turn=(42,42), lean=-6, hip=40, near=on(-20,-22), far=on(18,-10,4), wing=.1, lid=.3),
        k(69, src=(PALMS,39), R=(-26,-14), rb=2, L=(-20,-6), lb=-4, turn=(16,30), lean=36, hip=37, near=on(-32,-46), far=on(26), wing=.6, lid=0),
        k(74, src=(PALMS,42), R=(-36,-22), rb=-12, L=(-14,12), lb=16, turn=(14,30), lean=40, hip=35, near=STAY, far=STAY, wing=.9),
        k(82, src=(PALMS,45), R=(-42,-26), rb=-18, L=(-12,18), lb=22, turn=(18,32), lean=38, hip=34.5, near=STAY, far=STAY, wing=.8),
        k(91, roll=0, off_roll=0),
        k(94, roll=180, off_roll=180),
        rest(102,'sender')], go=[(9,18,.20),(26,33,.08),(42,50,.10),(60,69,.16)], kind='thrust', blow='both', **SENDER),

    # Shut wings, her forearms crossed inside them and her eyes over the edge. They burst open in his face with both arms and a shoulder behind them.
    # The burst is on exposure 11 of 17: False Address has no blow, so its 68 frames run evenly over the clip, and its wings may not open before frame 43.
    'tsugumi.wingbeat': blow(53,[(18,23)],[
        rest(0,'sender'),
        k(6, src=(PALMS,20), R=(-62,34), rb=214, L=(-62,108), lb=286, turn=(42,38), lean=14, hip=38.5, near=STAY, far=STAY, wing=-.9),
        k(15, src=(PALMS,24), R=(-72,42), rb=222, L=(-74,122), lb=300, turn=(48,46), lean=16, bow=4, nod=-6, tilt=-5, hip=34.5, near=on(-31,-42), far=on(16,-6,2), wing=-1, lid=.35),
        k(16.5, R=(-72,40), rb=220, L=(-72,118), lb=294, turn=(47,45), lean=20, nod=-6, tilt=-5, hip=34, near=on(STAY,-44), far=on(18,-6,3), wing=-1),
        k(18, src=(PALMS,39), R=(-24,-8), rb=186, L=(0,12), lb=196, turn=(12,26), lean=50, tilt=8, hip=36.5, near=on(-37,-54), far=on(27), wing=1, lid=0),
        k(23, src=(PALMS,42), R=(-28,-18), rb=192, L=(8,26), lb=208, turn=(8,24), lean=54, tilt=8, hip=35.5, near=STAY, far=STAY, wing=1.15),
        k(30, src=(PALMS,44), R=(-38,-26), rb=198, L=(6,32), lb=212, turn=(12,26), lean=50, hip=35.5, near=STAY, far=STAY, wing=1),
        k(42, src=(PALMS,58), R=(-110,-26), rb=184, L=(-10,40), lb=220, turn=(38,36), lean=30, hip=38, near=on(-28,-42), far=on(18,0,3), wing=.6),
        rest(53,'sender')], go=[(12,20,.20),(32,45,-.20)], counts=[11,4], kind='palm', limb=RINGS, moves=['tsugumi.falseAddress'], **SENDER),
})
