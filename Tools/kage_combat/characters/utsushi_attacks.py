"""Utsushi's ordinary attacks: everything that comes from UtsushiMoves.cs, and its close quarters (docs/act2-sprite-moves/utsushi.md). Its arts are in
utsushi_arts.py.

Borrowed Face owns nothing: each blow is one of Kage's as a mirror gives it back, struck from the wrong side, and the head arrives late or looks on. Borrowed
Blade wears the body back to front: it winds up by turning its back, and the blow comes round out of that.

Every exposure is a row, and clip() turns the rows into the fields of moves.py and of utsushi_parts.py. The rows carry no times. The game stretches a clip to its
move, so clip() works out on which frame of the fight each exposure is shown (played.py has the sums), and the source, the cloth and the feet go by that:
  source    (frame of the fight, take, source frame), 60 a second
  hold      how many exposures the row stands for. A hold breathes
  by        how far a row is off the stance, instead of a value of its own: see like()
  near far  its right and its left crescent: degrees up from forward, or (degrees, degrees toward the camera). The right hand is the one nearer to us, in the
            ivory bell sleeve. Through a level sweep the second number goes round: 180 behind it, 90 toward us, -90 away from us
  open      how far hips and chest are turned to the camera. Below 0 its right shoulder leads, high it is the left one
  spine     how far it is bowed. Below 0 it leans back
  arm off   the right and the left arm: (upper arm, forearm[, weight]) in degrees
  high      of its hips over the deck, mm
  nf ff     the near and the far foot: a place on the deck, mm ahead of where its hips were as the move began, or foot(place, lean, off the deck). The hips go
            the way the move goes, and a foot that stands stays where it is
  aims      {bone: angle} for a leg that stands on nothing
Any other name is a clip field of that exposure: loll, chin, face, ground, yaw ... yaw turns all of it but the blades, toward us like the other angles, and arms
and legs are aimed in the plane of its own body then. A clip that turns ends at 0: the settling would unwind the rest.

The crescents curve: the point of the right one lies 15 degrees above its aim and that of the left one 15 below, or the other way round behind its back.
A move that gets other frames or another way has to be changed in MOVES too.
"""
from math import acos, atan2, cos, degrees, hypot, radians, sin

from characters.utsushi import CLIPS as HIS     # its two Idles: utsushi.py has them before it asks for this file

SHIELD = 'Pro Sword and Shield Pack/sword and shield '
AXE = 'Pro Melee Axe Pack/standing melee '
MAGIC = 'Pro Magic Pack/Standing '
IDLE = 'Pro Melee Axe Pack/standing idle'
TURNED = SHIELD+'slash (3)',18                 # a trunk whose hips have turned away: with its back to him its left leg reaches a hand further
BROW, KNEE, ELBOW = ('Head',-1), ('RightLeg',0), ('LeftForeArm',0)       # the bone of its head points backwards: this is the front of the mask

# ---- its legs --------------------------------------------------------------------------------------------------------
LEGS = 1.30                                     # UtsushiCostume.legs
THIGH, SHIN, ANKLE = 20.18*LEGS, 18.67, 5.76    # as they are drawn, and how high the ankle is over the sole
SOCKET, FLAT = 2.65, -42.5                      # how far the hip sockets hang below its hips, and where a foot bone points when the sole is on the deck
HEEL, TOE = (-4.8,-ANKLE), (7.8,-ANKLE)
STEPS = 4                                       # of the cloth into a blow
PACE = 49.24/1.32                               # mm in the character file for a metre of the stage, at its size

# How far ahead of its hips a take has the sockets of its left and its right leg, mm: they stay where the take has them however the hips are turned
# (open_stance in render.py). Without this a foot stands up to 8 mm off its place, and slides as the clip settles. A take or a frame used for the first time
# needs its line: the place of its LeftUpLeg and RightUpLeg ahead of its Hips, read from the take in Blender (metres, times 49.24).
SOCKETS = {
    ('Martelo 2',8):(6.0,0.4), ('Martelo 2',15):(7.1,-0.4), ('Martelo 2',22):(6.7,-1.1), (AXE+'attack downward',26):(1.7,4.4),
    (AXE+'attack downward',34):(-1.7,5.7), (IDLE,1):(8.0,-3.8), (IDLE,4):(8.1,-3.9), (IDLE,6):(8.1,-3.9), (IDLE,28):(8.1,-4.1),
    (MAGIC+'2H Cast Spell 01',24):(5.0,1.6), (MAGIC+'2H Cast Spell 01',34):(4.4,2.2), (MAGIC+'2H Cast Spell 01',39):(4.8,2.0),
    (MAGIC+'2H Cast Spell 01',44):(5.6,0.9), (MAGIC+'2H Cast Spell 01',48):(6.6,-0.3), (MAGIC+'2H Magic Area Attack 01',26):(7.6,-7.8),
    (MAGIC+'2H Magic Area Attack 01',31):(8.2,-4.1), (MAGIC+'2H Magic Attack 01',12):(5.1,0.3), (MAGIC+'2H Magic Attack 01',20):(3.3,3.2),
    (MAGIC+'2H Magic Attack 01',40):(1.8,2.3), (SHIELD+'casting (2)',1):(7.3,-2.8), (SHIELD+'casting (2)',4):(6.8,-1.8), (SHIELD+'casting (2)',8):(6.1,-0.7),
    (SHIELD+'casting (2)',10):(6.0,-0.7), (SHIELD+'casting (2)',16):(6.0,-0.7), (SHIELD+'casting (2)',20):(6.0,-0.7), (SHIELD+'casting (2)',22):(6.1,-0.7),
    (SHIELD+'slash (3)',18):(-4.4,7.8), (SHIELD+'slash (5)',10):(6.5,-2.5), (SHIELD+'slash (5)',12):(6.4,-2.0), (SHIELD+'slash (5)',18):(4.9,-0.2),
    (SHIELD+'slash (5)',20):(4.0,-0.1), (SHIELD+'slash',12):(8.0,-4.9), (SHIELD+'slash',19):(2.4,3.2), (SHIELD+'slash',26):(-1.1,3.6)
}


def foot(x, lean=0, up=0):
    """A foot whose flat ankle would stand at x. lean below 0 has it on the ball of the foot, above 0 on the heel. up is how far it is off the deck."""
    return x, lean, up


def ankle(x, lean, up):
    """Where the ankle of such a foot is, and how high."""
    px, pz = HEEL if lean>0 else TOE
    c, s = cos(radians(lean)), sin(radians(lean))
    return x+px-(px*c-pz*s), ANKLE+up+pz-(px*s+pz*c)


def leg(x, z):
    """The angles of thigh and shin that put an ankle x mm ahead of its hip socket and z mm above it, the knee forward."""
    d = min(hypot(x,z),(THIGH+SHIN)*.994)
    aim, knee = atan2(z,x), acos(max(-1,min(1,(THIGH**2+d*d-SHIN**2)/(2*THIGH*d))))
    shin = degrees(atan2(d*sin(aim)-THIGH*sin(aim+knee),d*cos(aim)-THIGH*cos(aim+knee)))
    return degrees(aim+knee), shin-360 if shin>0 else shin         # never across 180, or an in-between swings it round the other way


# ---- the moves -------------------------------------------------------------------------------------------------------
# From UtsushiMoves.cs and UtsushiAbilities.cs: frames, hit windows, and the way of its feet (from, to, metres).
MOVES = {
    'utsushi.mirrorCut': (46,[(17,21)],[(10,17,.24),(30,42,-.20)]),
    'utsushi.mirrorThrust': (52,[(18,22)],[(11,18,.66),(32,46,-.36)]),
    'utsushi.mirrorFall': (62,[(24,28)],[(16,24,.30),(44,56,-.26)]),
    'utsushi.mirrorHeel': (44,[(16,20)],[(8,16,.26),(26,38,-.24)]),
    'utsushi.mirrorWheel': (70,[(17,20),(36,40)],[(9,17,.22),(28,36,.20),(50,64,-.30)]),
    'utsushi.mirrorThrow': (66,[],[(12,20,.28),(52,62,-.12)]),
    'utsushi.saidTwice': (68,[(17,21)],[(9,17,.22),(52,64,-.18)]),
    'utsushi.backToFront': (58,[(19,23)],[(5,18,.85),(34,50,-.25)]),
    'utsushi.hemCut': (68,[(17,21)],[(9,17,.20),(52,64,-.16)]),
    'utsushi.curtainRise': (58,[(17,22)],[(11,17,.24),(38,52,-.20)]),
    'utsushi.faceToFace': (84,[(17,21),(34,38),(55,59)],[(9,17,.16),(27,34,.10),(46,54,.08),(64,80,-.32)]),
    'utsushi.insideOut': (84,[(17,21),(34,38),(54,58)],[(9,17,.20),(27,34,.10),(46,54,.10),(64,80,-.34)]),
    'utsushi.emptyHeel': (48,[(17,23)],[(9,17,.20),(29,42,-.20)]),
}


def begins(total, hits, strikes, count):
    """The frame of the fight on which each exposure comes up: SpriteClip.Exposure() the other way round, for a clip with one strike a blow."""
    if not hits:
        return [total*i/count for i in range(count)]
    out, start, at = [], 0, 0
    for (a,b),s in zip(hits,strikes):
        out += [start+(a-start)*i/(s-at) for i in range(s-at)]+[a,a+(b+1-a)/2]
        start, at = b+1, s+2
    return out+[start+(total-start)*i/(count-at) for i in range(count-at)]


def clock(when, times, frame):
    """The time of the clip on a frame of the fight."""
    i = max(i for i,w in enumerate(when[:-1]) if w<=frame)
    while when[i+1]==when[i]:
        i += 1
    return times[i]+(times[i+1]-times[i])*min(1,(frame-when[i])/(when[i+1]-when[i]))


def between(keys, values, t):
    """The value at a time, straight between the keys."""
    i = max([i for i,k in enumerate(keys) if k<=t],default=0)
    if i==len(keys)-1:
        return values[-1]
    return values[i]+(values[i+1]-values[i])*max(0,t-keys[i])/(keys[i+1]-keys[i])


def gone(ways, frame):
    """How far the hips have been carried by a frame, mm."""
    return PACE*sum(d*max(0,min(1,(frame-a)/(b+1-a))) for a,b,d in ways)


# ---- its stances -----------------------------------------------------------------------------------------------------
def carried(idle, open):
    """How a stance holds itself, read from its Idle."""
    first = lambda v: v[0] if isinstance(v,list) else v
    aim = {bone:first(v[0]) for bone,v in idle['point'].items()}
    return dict(near=(first(idle['blade']),first(idle.get('weapon_yaw',0))), far=(first(idle['off_blade']),first(idle.get('off_yaw',0))),
                arm=(aim['RightArm'],aim['RightForeArm']), off=(aim['LeftArm'],aim['LeftForeArm']), open=open, spine=idle.get('bend',{}).get('Spine',0),
                chin=idle.get('chin',0), loll=idle.get('loll',0), roll=idle.get('roll',0), off_roll=idle.get('off_roll',180), feet=idle['stand']['front'],
                high=ANKLE+SOCKET+((idle['stand']['reach']*(THIGH+SHIN))**2-idle['stand']['front']**2)**.5)


FACE = carried(HIS['Idle'],(50,43))
BACK = carried(HIS['Idle@borrowed'],(-50,-46))
# What a row has that doesn't say.
PLAIN = dict(ground='foot', limbs=None, carry='hand', off_carry='hand', yaw=0, head_yaw=2, right='fist', left='fist', slide=0., off_slide=0.)


def e(near=None, far=None, open=None, spine=None, arm=None, off=None, high=None, nf=None, ff=None, hold=1, aims=None, neck=0, by=None, **more):
    return dict(near=near, far=far, open=open, spine=spine, arm=arm, off=off, high=high, nf=nf, ff=ff, hold=hold, aims=aims or {}, neck=neck, by=by or {}, more=more)


def like(nf, ff, **by):
    """Nearly its stance: what is given is by how much it is off, for the last breath of a clip."""
    more = {k:by.pop(k) for k in ('yaw','head_yaw','ground') if k in by}
    return e(nf=nf,ff=ff,by=by,**more)


def clip(name, who, source, strikes, kind, rows, **fields):
    rows = [r for r in rows for _ in range(r['hold'])]
    total, hits, ways = MOVES[name]
    when = begins(total,hits,strikes,len(rows))
    for i in range(1,len(rows)):
        if rows[i] is rows[i-1]:
            when[i] = when[i-1]
    way = [gone(ways,f) for f in when]
    # The time of the clip is the fight's, 30 steps of the cloth a second. Into a blow and through it the cloth gets more of them: silk that has to come round
    # with a whole body in one and a half tears.
    times = [0.]
    for i,(a,b) in enumerate(zip(when,when[1:]),1):
        times.append(times[-1]+(0 if a==b else max((b-a)/2,STEPS if i in strikes else STEPS/2 if i-1 in strikes or i+1 in strikes else 0)))
    times = [0,*(round(t,3) for t in times[1:-1]),round(times[-1])]        # render.py counts whole frames from the first to the last

    def column(name):
        out = []
        for r in rows:
            v = r['more'][name] if name in r['more'] else r.get(name)
            v = who[name] if v is None else v
            if name in ('near','far') and not isinstance(v,tuple):
                v = v, who[name][1]
            by = r['by'].get(name)
            out.append(v if by is None else v+by if not isinstance(v,tuple) else tuple(a+b for a,b in zip(v,by if isinstance(by,tuple) else (by,0))))
        return out
    near, far, open_, spine, high = (column(n) for n in ('near','far','open','spine','high'))
    point = {}
    for side,keys in (('Right',column('arm')),('Left',column('off'))):
        for i,bone in enumerate(('Arm','ForeArm')):
            point[side+bone] = ([k[i] for k in keys],[k[2] if len(k)>2 else .95 for k in keys])
    keys = [clock(when,times,f) for f,*_ in source]
    for side,which,stands in (('Right','nf',-who['feet']),('Left','ff',who['feet'])):
        socket = [between(keys,[SOCKETS[take,frame][side=='Right'] for _,take,frame in source],t) for t in times]
        angles = []
        for r,w,h,k in zip(rows,way,high,socket):
            at = r[which] if r[which] is not None else stands+way[-1]*(r is rows[-1])
            x, lean, up = at if isinstance(at,tuple) else foot(at)
            x, z = ankle((x-w)*cos(radians(r['more'].get('yaw',0))),lean,up)       # a body that has turned round has what was behind it ahead
            angles.append((*leg(x-k,z-(h-SOCKET)),FLAT+lean))
        for i,bone in enumerate(('UpLeg','Leg','Foot')):
            point[side+bone] = ([round(r['aims'].get(side+bone,a[i]),1) for r,a in zip(rows,angles)],1)
    spec = dict(source=[(round(clock(when,times,f),3),*k) for f,*k in source], frames=times, strikes=strikes, kind=kind, breathe=True, enter=True, settle=True, cancel=len(rows)-2,
                blade=[k[0] for k in near], weapon_yaw=[k[1] for k in near], off_blade=[k[0] for k in far], off_yaw=[k[1] for k in far], roll=who['roll'], off_roll=who['off_roll'],
                stance_yaw=[k[0] for k in open_], chest_yaw=[k[1] for k in open_], bend=dict(Spine=spine), point=point)
    if any(r['neck'] for r in rows):
        spec['bend']['Neck'] = [r['neck'] for r in rows]
    for field in ('chin','loll'):
        spec[field] = column(field)
    for field in {n for r in rows for n in r['more']}-{'chin','loll'}:
        spec[field] = [r['more'].get(field,PLAIN.get(field)) for r in rows]
    if 'yaw' in spec:
        spec['yaw'] = [-y for y in spec['yaw']]         # the renderer counts this one away from us, and every other angle toward us
    return {**spec, **(dict(stance='borrowed') if who is BACK else {}), **fields}


CLIPS = {
    # ================ Borrowed Face: the six
    # Kage's draw from the hip, by one who has a second blade for a scabbard. It lies back along the other crescent, his elbow across the belly, and the hips are
    # away before anything else moves.
    'utsushi.mirrorCut': clip('utsushi.mirrorCut',FACE,[(0,IDLE,1),(14,SHIELD+'slash',12),(17,SHIELD+'slash',19),(30,SHIELD+'slash',26),(43,IDLE,1)], [6], 'slash', [
        e(),
        e((26,-30),(-96,4),(54,54),4,(-88,-84),(-88,-70),40,-26,26,loll=0),
        e((-12,-152),(-146,0),(52,62),12,(-62,-132),(-124,-80),37,foot(-26,-6),26,loll=-6,chin=0),
        e((-14,-172),(-158,0),(46,66),18,(-50,-150),(-146,-70),35.8,foot(-26,-14),26,loll=-10,chin=2),
        e((-15,-175),(-160,0),(36,68),21,(-47,-153),(-150,-66),34.6,foot(-26,-22),foot(28,8,1),loll=-12,chin=2),
        e((-12,-168),(-164,0),(2,56),18,(-30,-140),(-150,-80),34.4,foot(-27,-20),foot(42,12,2),loll=-8,chin=0),
        e((-9,0),(-184,0),(-22,-36),20,(-6,-3),(-150,-172),35,foot(-31,-10),46,loll=0,chin=0),
        e((3,16),(-190,0),(-28,-44),16,(6,14),(-156,-182),35.5,foot(-31,-10),46,loll=2),
        e((14,26),(-192,0),(-28,-44),14,(14,26),(-156,-186),36,foot(-31,-10),46,loll=6),
        e((18,28),(-192,0),(-27,-42),13,(16,28),(-154,-186),36,foot(-31,-10),46,loll=12,hold=2),
        e((30,26),(-176,0),(-16,-26),8,(4,34),(-140,-160),38,foot(-30,-10),foot(45,4),loll=18),
        e((46,18),(-140,2),(10,2),2,(-40,20),(-112,-110),41,foot(-26,-10,1),foot(37,0,3),loll=18),
        e((46,12),(-90,4),(34,28),-3,(-92,-14),(-84,-66),42.6,foot(-25,-8),foot(28,0,1),loll=14),
        like(-24.5,27.5,near=3,far=-11,open=(-2,-1),arm=(4,4),off=(-4,-4),high=-.4,loll=4),
        e()], moves=['utsushi.maskCut']),
    # The near hand goes out to him as a sight, blade upright, and the far point lies behind it, level. Then one step, and it is one line from the heel to the point.
    'utsushi.mirrorThrust': clip('utsushi.mirrorThrust',FACE,[(0,IDLE,1),(6,SHIELD+'casting (2)',1),(15,SHIELD+'casting (2)',4),(18,SHIELD+'casting (2)',10),(34,SHIELD+'casting (2)',20),(49,IDLE,1)], [6], 'thrust', [
        e(),
        e((66,4),(-14,4),(36,22),-4,(-60,-6),(-104,-36),41,foot(-23,-20,2),26,loll=2),
        e((80,0),(6,0),(6,-18),-14,(2,16),(-120,-28),38.5,-19,foot(29,8,1),loll=-4,chin=-4),
        e((82,0),(10,0),(-6,-32),-18,(16,22),(-122,-20),37.8,-19,foot(31,10),loll=-10,chin=-6),
        e((84,0),(11,0),(-10,-36),-21,(19,24),(-124,-18),36.8,-19,foot(33,12,1),loll=-13,chin=-6),
        e((86,0),(10,0),(28,-8),-4,(-8,10),(-128,-14),35.4,foot(-19,-30),foot(50,14,4),loll=-8,chin=-2),
        e((150,0),(8,0),(60,72),22,(-154,-164),(-3,1),33.5,foot(-16,-12),foot(64,6),loll=0),
        e((166,0),(8,0),(64,80),25,(-166,-178),(-4,0),32,foot(-16,-12),64,loll=0),
        e((168,0),(8,0),(64,80),26,(-167,-180),(-5,-1),31.5,foot(-16,-12),64,loll=4,hold=3),
        e((150,2),(4,0),(62,74),20,(-158,-150),(-14,-6),33,foot(-16,-12),64,loll=14),
        e((112,4),(-10,2),(58,62),10,(-142,-104),(-34,-16),36.5,foot(-16,-12),foot(61,8),loll=18),
        e((78,6),(-26,4),(54,52),2,(-130,-68),(-50,-30),40,foot(-15,-10),foot(48,4,4),loll=16),
        e((54,8),(-36,6),(51,45),-4,(-124,-48),(-60,-40),42.4,foot(-15,-8),foot(38,0,1),loll=12),
        like(-15,37,near=4,far=-1,spine=-2,arm=(1,0),off=(-1,-2),high=-.4,loll=3),
        e(nf=-15,ff=37)], blow='off', moves=['utsushi.maskThrust']),
    # Up on its toes with both crescents over its head, bent back like a bow, and it lets him look. Then all of it comes down at once, on to its knee.
    'utsushi.mirrorFall': clip('utsushi.mirrorFall',FACE,[(0,IDLE,1),(9,MAGIC+'2H Magic Area Attack 01',26),(21,MAGIC+'2H Magic Area Attack 01',31),(24,AXE+'attack downward',26),(42,AXE+'attack downward',34),(58,IDLE,1)], [8], 'slash', [
        e(),
        e((2,6),(-64,4),(48,44),10,(-104,-40),(-78,-44),39.5,-26,26,loll=0,chin=6),
        e((64,4),(30,4),(44,42),-2,(-30,34),(-10,50),44,-26,foot(20,-8,3),loll=2,chin=0),
        e((122,2),(104,2),(40,44),-14,(104,102),(74,98),49.5,foot(-20,-14,2),foot(14,-20),loll=8,chin=-10),
        e((136,0),(118,0),(38,48),-22,(132,114),(104,108),52,foot(-14,-24),foot(13,-24),loll=14,chin=-14),
        e((139,0),(121,0),(38,50),-24,(136,117),(108,111),52.6,foot(-14,-27),foot(13,-27),loll=18,chin=-16,hold=2),
        e((156,0),(140,0),(24,36),-10,(136,140),(112,132),48,foot(-14,-30),foot(31,6,5),loll=10,chin=-8),
        e((-19,0),(-12,0),(2,-4),22,(-2,-6),(-6,-12),33.5,foot(-24,-22),46,loll=0,chin=0),
        e((-46,0),(-27,0),(4,4),40,(-30,-34),(-38,-42),31.4,foot(-24,-40),46,loll=2,ground='body'),
        e((-50,0),(-30,0),(5,6),45,(-40,-42),(-46,-48),30.4,foot(-24,-42),46,loll=6,chin=2,hold=4,ground='body'),
        e((-40,2),(-34,2),(12,14),38,(-58,-44),(-58,-50),31,foot(-24,-40),46,loll=14,chin=4,ground='body'),
        e((-12,4),(-40,4),(28,28),24,(-88,-44),(-62,-48),34,foot(-24,-28),foot(44,6),loll=18,chin=0),
        e((26,6),(-42,6),(42,38),8,(-110,-44),(-64,-44),38.5,foot(-24,-20,1),foot(34,2,3),loll=16,chin=-6),
        like(-24.5,foot(28,0,1),far=-1,spine=1,arm=(1,-2),off=(-1,-1),high=-.6,loll=5),
        like(-24.5,27.5,high=-.5,loll=2),
        e()], blow='both', moves=['utsushi.maskFall']),
    # His round kick with the other leg. The knee comes up beside the ribs and waits, the body is long gone the other way, both blades trail like wings.
    'utsushi.mirrorHeel': clip('utsushi.mirrorHeel',FACE,[(0,IDLE,1),(11,'Martelo 2',8),(16,'Martelo 2',15),(24,'Martelo 2',22),(41,IDLE,1)], [6], 'kick', [
        e(),
        e((62,8),(-64,6),(56,50),-2,(-128,-70),(-84,-70),41.5,foot(-10,-20,5),foot(26,-6),loll=0),
        e((96,6),(-104,4),(62,58),-8,(-138,-110),(-112,-112),45,foot(5,6,1),foot(26,-26),loll=-6),
        e((128,4),(-134,2),(68,64),-16,(-148,-140),(-138,-146),48,5,aims=dict(LeftUpLeg=36,LeftLeg=-92,LeftFoot=-70),loll=-12,chin=-4),
        e((146,2),(-150,0),(74,68),-16,(-154,-156),(-150,-164),49,5,aims=dict(LeftUpLeg=72,LeftLeg=-66,LeftFoot=-46),loll=-16,chin=-6),
        e((150,0),(-154,0),(80,74),-4,(-156,-160),(-152,-168),49.5,foot(5,-6),aims=dict(LeftUpLeg=54,LeftLeg=-58,LeftFoot=-10),loll=-18,chin=-6),
        e((156,0),(-162,0),(92,82),14,(-162,-168),(-158,-174),45.4,foot(5,-6),aims=dict(LeftUpLeg=10,LeftLeg=-36,LeftFoot=46),loll=-14,chin=-4),
        e((158,0),(-164,0),(92,84),16,(-162,-170),(-158,-176),44.8,foot(5,-6),aims=dict(LeftUpLeg=-2,LeftLeg=-30,LeftFoot=48),loll=-12,chin=-4),
        e((156,0),(-162,0),(90,82),17,(-160,-168),(-156,-174),44.8,5,aims=dict(LeftUpLeg=-5,LeftLeg=-33,LeftFoot=42),loll=-10,chin=-4),
        e((142,2),(-22,0),(82,74),14,(-152,-150),(-112,-104),46.8,5,aims=dict(LeftUpLeg=34,LeftLeg=-58,LeftFoot=-50),loll=0,chin=-4),
        e((118,18),(-28,2),(72,64),8,(-142,-122),(-98,-92),46.6,5,aims=dict(LeftUpLeg=24,LeftLeg=-96,LeftFoot=-60),loll=10,chin=-4),
        e((92,28),(-36,4),(62,54),4,(-134,-90),(-88,-74),45,foot(5,-10),foot(32,10,5),loll=16),
        e((64,24),(-40,6),(56,48),-2,(-128,-62),(-78,-58),42,foot(2,-26,1),27,loll=17),
        e((48,8),(-46,6),(52,45),-3,(-124,-46),(-68,-48),41.5,foot(-13,-14,4),27,loll=13),
        like(foot(-24,-4,1),27,near=2,far=-2,high=-.4,loll=3),
        e()], limb='foot', moves=['utsushi.maskHeel']),
    # On its haunches with one crescent far back along the floor. It comes round at his ankles, and the body goes on round after it, once, under a head that never
    # takes its eyes off him. There it waits a breath with the other crescent behind it, and that one comes at his ribs.
    'utsushi.mirrorWheel': clip('utsushi.mirrorWheel',FACE,[(0,IDLE,1),(11,SHIELD+'slash (5)',12),(17,SHIELD+'slash (5)',18),(24,IDLE,1),(33,IDLE,4),(36,SHIELD+'casting (2)',8),(48,SHIELD+'casting (2)',16),(66,IDLE,1)], [6,14], 'low', [
        e(yaw=360,head_yaw=-358),
        e((18,34),(16,4),(56,56),8,(-124,-92),(-52,6),38,-26,26,yaw=360,head_yaw=-358,loll=0,chin=2),
        e((-20,150),(48,2),(58,64),16,(-136,-130),(-34,36),34.6,foot(-26,-16),26,yaw=360,head_yaw=-358,loll=-6,chin=2),
        e((-26,168),(60,0),(56,68),24,(-142,-142),(-24,48),34,foot(-26,-22),26,yaw=360,head_yaw=-358,loll=-10,chin=2),
        e((-28,180),(62,0),(48,68),28,(-145,-146),(-20,52),33.6,foot(-26,-22),foot(27,8,1),yaw=360,head_yaw=-358,loll=-12,chin=2),
        e((-22,176),(80,0),(12,52),26,(-132,-134),(-40,40),32.8,foot(-28,-18),foot(41,10,2),yaw=360,head_yaw=-358,loll=-8,chin=0),
        e((-27,0),(168,0),(-18,-32),30,(-43,-39),(-144,-160),29,foot(-32,-10),45,yaw=360,head_yaw=-358,loll=0,chin=0),
        e((-27,-28),(170,0),(-26,-42),30,(-45,-41),(-146,-164),29,foot(-32,-10),45,yaw=360,head_yaw=-358,loll=0,chin=0),
        e((10,-76),(134,-24),(-30,-46),14,(-26,-4),(-118,-60),34.6,foot(-28,-24),foot(40,-10),yaw=326,head_yaw=-324,loll=2),
        e((62,-138),(92,-104),(-35,-40),4,(-52,44),(-62,52),40,foot(-24,-22,3),foot(38,-26),yaw=256,head_yaw=-254,loll=4),
        e((86,-190),(38,-176),(-24,-16),2,(-62,62),(-46,8),39,foot(-16,-10,1),foot(39,-28),yaw=196,head_yaw=-194,loll=4),
        e((92,-270),(6,-182),(-40,-20),5,(-68,66),(-26,-6),36,-15,foot(40,-24),yaw=181,head_yaw=-179,loll=0),
        e((94,-352),(-4,-184),(-54,-24),8,(-72,64),(-16,-6),34,-15,foot(41,-26),yaw=176,head_yaw=-174,loll=-6),
        e((128,-354),(-2,-268),(10,46),12,(-118,-60),(-12,-5),33,-17,46,aims=dict(RightUpLeg=-34,RightLeg=-144,RightFoot=-42,LeftUpLeg=-30,LeftLeg=-140,LeftFoot=-42),yaw=84,head_yaw=-82,loll=-4),
        e((166,-354),(9,-360),(60,72),18,(-152,-168),(-8,-5),34,foot(-21,-10),foot(53,4),yaw=0,head_yaw=2,loll=0),
        e((170,-354),(18,-374),(64,82),14,(-156,-174),(2,8),35,foot(-21,-10),53,yaw=0,head_yaw=2,loll=2),
        e((172,-354),(24,-380),(66,84),13,(-157,-176),(8,16),35.5,foot(-21,-10),53,yaw=0,head_yaw=2,loll=8,hold=2),
        e((160,-354),(18,-372),(64,78),10,(-154,-160),(4,10),36.5,foot(-21,-10),53,yaw=0,head_yaw=2,loll=14),
        e((124,-354),(-8,-362),(60,66),4,(-144,-116),(-20,-6),39.5,foot(-21,-14),foot(51,6),yaw=0,head_yaw=2,loll=18),
        e((84,-353),(-26,-356),(55,54),0,(-132,-74),(-46,-26),41.5,foot(-21,-10,1),foot(38,2,4),yaw=0,head_yaw=2,loll=17),
        e((56,-352),(-36,-354),(51,46),-4,(-124,-46),(-59,-38),42.6,-21.5,foot(31,0,1),yaw=0,head_yaw=2,loll=12),
        like(-21.5,30.5,near=(4,-360),far=(-1,-360),high=-.4,loll=2),
        like(-21.5,30.5,near=(0,-360),far=(0,-360))], blow='both', centre='still', moves=['utsushi.maskWheel']),
    # It shows him two empty hands. They close on him, or on nothing, and it turns in under whatever they hold and heaves it over its back. The bow at the end is
    # the same for both.
    'utsushi.mirrorThrow': clip('utsushi.mirrorThrow',FACE,[(0,IDLE,1),(10,MAGIC+'2H Magic Attack 01',12),(16,MAGIC+'2H Magic Attack 01',20),(20,MAGIC+'2H Magic Attack 01',40),(26,IDLE,1),(60,IDLE,1)], [6], 'palm', [
        e(yaw=-360),
        e((66,-34),(-72,-40),(56,54),6,(-138,-66),(-104,-110),40,-26,26,yaw=-360,loll=2,chin=4),
        e((30,-90),(-20,-90),(58,54),6,(-112,-50),(-116,-152),39,-26,26,yaw=-360,loll=6,chin=6,carry='none',off_carry='none',right='loose',left='loose'),
        e((130,4),(-104,0),(50,44),-2,(-50,20),(-30,40),41,-26,26,yaw=-360,loll=12,chin=-2,carry='none',off_carry='none',right='open',left='open'),
        e((140,2),(-104,0),(44,38),-10,(-30,36),(4,58),42,foot(-25,-6),26,yaw=-360,loll=18,chin=-8,carry='none',off_carry='none',right='open',left='open'),
        e((140,0),(-104,0),(36,32),-8,(-34,42),(0,66),39,foot(-24,-20),foot(34,10,4),yaw=-360,loll=16,chin=-6,carry='none',off_carry='none',right='open',left='open'),
        e((140,0),(-104,0),(20,20),10,(-6,8),(2,12),36.5,foot(-24,-14),42,yaw=-360,loll=0,chin=0,carry='none',off_carry='none',right='open',left='open'),
        e((140,0),(-104,0),(40,40),8,(-20,22),(12,54),36,foot(2,-20,3),foot(40,-14),yaw=-324,loll=0,chin=0,carry='none',off_carry='none',right='fist',left='fist'),
        e((140,0),(-104,0),(20,20),8,(16,58),(58,100),34,foot(12,-10),foot(28,-24,3),yaw=-248,loll=0,chin=4,carry='none',off_carry='none',right='fist',left='fist'),
        e((140,0),(-104,0),(0,0),4,(66,108),(92,112),36,foot(-2,-6),foot(18,-24),yaw=-192,loll=0,chin=8,carry='none',off_carry='none',right='fist',left='fist'),
        e((140,0),(-104,0),(0,0),16,(78,74),(88,80),45.5,-4,foot(20,-22),yaw=-180,loll=0,chin=8,carry='none',off_carry='none',right='fist',left='fist'),
        e((140,0),(-104,0),(0,0),38,(26,4),(34,8),46.5,-4,foot(20,-26),yaw=-180,loll=0,chin=12,carry='none',off_carry='none',right='fist',left='fist'),
        e((140,0),(-104,0),(0,0),56,(-24,-46),(-16,-42),45.5,-4,foot(20,-26),yaw=-180,loll=0,chin=16,carry='none',off_carry='none',right='open',left='open'),
        e((140,0),(-104,0),(4,4),66,(-68,-84),(-62,-80),44,-4,foot(20,-24),yaw=-180,loll=4,chin=18,carry='none',off_carry='none',right='open',left='open'),
        e((140,0),(-104,0),(4,4),70,(-80,-94),(-74,-90),43,-4,foot(20,-24),yaw=-180,loll=8,chin=20,carry='none',off_carry='none',right='loose',left='loose',hold=2),
        e((60,-260),(-60,-260),(10,6),44,(-84,-60),(-80,-56),42,-6,foot(20,-20),yaw=-164,loll=10,chin=10,carry='none',off_carry='none',right='loose',left='loose'),
        e((44,-120),(-44,-120),(24,16),14,(-96,-40),(-72,-44),42.5,foot(-14,-12,2),foot(26,-14),yaw=-98,loll=12,chin=2),
        e((42,-30),(-40,-30),(44,36),0,(-116,-40),(-64,-42),42.6,foot(-20,-8),foot(31,0,1),yaw=-26,loll=12,chin=-4),
        e()], limb=[('LeftHand',.27),('RightHand',.27)], centre='still', moves=['utsushi.mirrorThrow.whiff']),
    # Its smile in his face, and nothing else of it moves. Then the knee under his ribs, and while he folds the far elbow goes up, waits, and comes down.
    'utsushi.faceToFace': clip('utsushi.faceToFace',FACE,[(0,IDLE,1),(84,IDLE,28)], [6,12,19], 'palm', [
        e(),
        e((66,6),(-60,4),(52,48),-8,(-128,-70),(-86,-66),42.5,-26,foot(18,-6,2),loll=2,chin=-10),
        e((104,4),(-100,2),(48,46),-16,(-138,-112),(-112,-104),42,-26,14,loll=0,chin=-16),
        e((128,2),(-126,0),(46,46),-21,(-146,-136),(-126,-128),41.5,-26,14,loll=0,chin=-20),
        e((132,2),(-130,0),(45,46),-24,(-149,-140),(-129,-132),41,foot(-26,-4),14,loll=0,chin=-22),
        e((138,0),(-138,0),(34,30),-8,(-152,-148),(-136,-140),40.5,foot(-27,-14),14,loll=0,chin=-12),
        e((158,0),(-158,0),(14,6),50,(-160,-164),(-152,-160),41,foot(-30,-28),16,neck=12,loll=0,chin=-6),
        e((162,0),(-162,0),(12,4),54,(-162,-168),(-154,-164),40.4,foot(-30,-30),16,neck=14,loll=0,chin=-6),
        e((160,0),(-150,0),(16,12),47,(-158,-164),(-140,-130),40.4,foot(-29,-28),16,neck=10,loll=6,chin=-4),
        e((158,0),(60,0),(28,26),28,(-150,-164),(-60,20),42,foot(-20,-34,1),16,loll=8,chin=0),
        e((158,0),(108,0),(34,34),12,(-146,-166),(-24,30),44,foot(-12,-40,3),foot(16,-4),loll=6,chin=2),
        e((160,0),(114,0),(30,28),6,(-144,-168),(-8,34),46,foot(-4,-50,8),foot(16,-10),loll=4,chin=2),
        e((164,0),(108,0),(12,14),-10,(-146,-172),(-76,6),48,nf=0,ff=foot(16,-16),aims=dict(RightUpLeg=0,RightLeg=-112,RightFoot=-128),loll=0,chin=4),
        e((166,0),(110,0),(8,12),-13,(-148,-174),(-84,-2),48.6,nf=0,ff=foot(16,-18),aims=dict(RightUpLeg=8,RightLeg=-108,RightFoot=-122),loll=0,chin=4),
        e((166,0),(114,0),(14,20),-8,(-147,-174),(-70,20),47.5,nf=0,ff=foot(16,-8),aims=dict(RightUpLeg=-16,RightLeg=-112,RightFoot=-110),loll=2,chin=2),
        e((165,0),(126,0),(26,40),-4,(-146,-172),(-6,80),44.5,foot(-8,-30,3),foot(15,-6),loll=4,chin=0),
        e((164,0),(136,-14),(34,58),-8,(-145,-170),(42,138),43.5,foot(-15,-14),16,loll=0,chin=-4),
        e((164,0),(143,-20),(38,64),-12,(-145,-170),(64,158),44,-15,foot(22,8,2),loll=-6,chin=-8),
        e((164,0),(146,-22),(38,64),-14,(-145,-170),(70,164),44,foot(-15,-6),foot(31,12,3),loll=-8,chin=-8),
        e((168,0),(184,-4),(58,86),28,(-150,-172),(-14,176),36,foot(-17,-12),foot(43,4),loll=0,chin=6),
        e((170,0),(187,-4),(60,88),35,(-152,-174),(-24,172),35.6,foot(-17,-12),43,loll=0,chin=8),
        e((170,0),(188,-4),(60,88),36,(-152,-174),(-26,170),35.6,foot(-17,-12),43,loll=6,chin=8,hold=2),
        e((160,0),(234,-2),(56,72),24,(-150,-160),(-42,238),36,foot(-17,-12),43,loll=14,chin=4),
        e((128,4),(286,2),(54,56),10,(-140,-116),(-56,292),39.5,foot(-20,-10,2),foot(41,2),loll=17,chin=-2),
        e((78,8),(312,4),(52,48),0,(-129,-62),(-62,314),42.4,-25,foot(33,2,3),loll=15,chin=-6),
        like(-25.2,foot(27,0,1),near=4,far=(357,0),high=-.5,arm=(1,-2),off=(-1,357),loll=5),
        like(-25.2,26.8,near=1,far=(359,0),off=(0,360),high=-.3,loll=2),
        like(-25.2,26.8,far=(360,0),off=(0,360))], limbs=[BROW]*8+[KNEE]*7+[ELBOW]*14),

    # ================ Borrowed Blade: the body worn back to front
    # It turns its back on him, all but the face, with the far crescent wrapped round behind it. The arm unrolls and the body comes after. Then it stands there
    # with its arm out and its head on one side, and listens for the cut to say itself again.
    'utsushi.saidTwice': clip('utsushi.saidTwice',BACK,[(0,IDLE,1),(14,SHIELD+'casting (2)',1),(17,SHIELD+'casting (2)',8),(38,SHIELD+'casting (2)',22),(58,IDLE,1)], [6], 'slash', [
        e(),
        e((62,0),(106,-26),(-72,-78),4,(-50,40),(-118,60),39,-28,28,loll=-4),
        e((60,0),(16,-166),(-94,-110),8,(-40,52),(-148,-156),37,foot(-28,-8),28,loll=2),
        e((60,0),(5,-178),(-106,-128),12,(-32,66),(-158,-172),35,foot(-28,-14),28,loll=8),
        e((62,0),(0,-182),(-110,-134),14,(-30,72),(-160,-180),34,foot(-28,-18),foot(30,8,1),loll=10),
        e((74,0),(0,-168),(-46,-112),12,(-52,40),(-152,-176),33.5,foot(-28,-20),foot(42,10,2),loll=6),
        e((158,0),(9,0),(18,8),26,(-150,-166),(-10,-7),34,foot(-31,-10),46,loll=0),
        e((166,0),(15,14),(34,40),20,(-156,-174),(0,6),34.6,foot(-31,-10),46,loll=0),
        e((168,0),(19,20),(38,54),16,(-157,-176),(8,14),35.6,foot(-31,-10),46,loll=5),
        e((168,0),(20,21),(38,56),13,(-156,-176),(10,16),36.6,foot(-31,-10),46,loll=13,chin=0),
        e((168,0),(20,21),(38,56),12,(-156,-176),(9,15),36.8,foot(-31,-10),46,loll=18,chin=-2,hold=2),
        e((167,0),(17,20),(38,55),12,(-155,-175),(7,13),36.6,foot(-31,-10),46,loll=21,chin=-3,hold=2),
        e((166,0),(15,19),(37,54),12,(-155,-174),(6,12),36.6,foot(-31,-10),46,loll=22,chin=-3),
        e((160,0),(12,16),(32,44),12,(-150,-162),(4,10),37,foot(-31,-10),46,loll=2,chin=9),
        e((140,0),(8,8),(20,26),9,(-140,-140),(-14,0),38,foot(-31,-10),46,loll=4,chin=11),
        e((112,0),(26,4),(0,0),5,(-112,-84),(-44,14),39.6,foot(-30,-8,1),foot(45,4),loll=4,chin=7),
        e((84,0),(58,2),(-24,-24),2,(-82,-30),(-72,42),40.4,foot(-27,-4),foot(37,0,3),loll=0,chin=3),
        e((70,0),(90,0),(-42,-40),1,(-64,8),(-90,70),40.2,-26.5,foot(30,0,1),loll=-6),
        like(-26.5,29.5,near=3,far=-6,spine=-2,arm=(-2,-6),off=(3,-6),high=-.4,loll=-4),
        like(-26.5,29.5,near=1,far=1,spine=-1,high=-.3,loll=-2),
        e()], blow='off'),
    # Round it goes, and comes at him with its back, two steps, the blades upright before its belly where he can't see them. Then both arms go the wrong way.
    'utsushi.backToFront': clip('utsushi.backToFront',BACK,[(0,IDLE,1),(8,*TURNED),(36,*TURNED),(46,IDLE,1)], [7], 'thrust', [
        e(far=-246),
        e((26,0),(-206,0),(-50,-50),2,(-72,0),(-100,20),40,foot(-24,-14,2),foot(28,-10),yaw=-54,head_yaw=55),
        e((-52,0),(-160,0),(-26,-26),6,(-98,-12),(-104,-4),39.5,foot(-22,-6),foot(26,-6),yaw=-146,head_yaw=147,loll=-2),
        e((-104,0),(-134,0),(-6,-6),6,(-112,-12),(-112,-4),42.5,foot(-8,-34,10),26,yaw=-180,head_yaw=181,loll=6),
        e((-108,0),(-130,0),(0,0),2,(-113,-10),(-113,-2),42.6,foot(12,-22,4),foot(26,8),yaw=-180,head_yaw=181,loll=10),
        e((-110,0),(-128,0),(4,4),8,(-114,-12),(-114,-4),40.5,10,foot(38,-34,10),yaw=-180,head_yaw=181,loll=4),
        e((-100,0),(-118,0),(4,4),20,(-104,-40),(-102,-34),37,foot(8,-4),foot(59,-28,4),yaw=-180,head_yaw=181,loll=2),
        e((-6,0),(1,0),(0,0),-38,(-172,-174),(-166,-169),35.5,4,foot(64,-20),slide=.5,off_slide=4.,yaw=-180,head_yaw=181,loll=0),
        e((-5,0),(0,0),(0,0),-41,(-173,-175),(-167,-170),34.5,4,foot(64,-20),slide=.5,off_slide=4.,yaw=-180,head_yaw=181,loll=0),
        e((-5,0),(-1,0),(0,0),-40,(-172,-174),(-165,-169),34.3,4,foot(64,-20),slide=.5,off_slide=4.,yaw=-180,head_yaw=181,loll=8,hold=3),
        e((8,0),(6,0),(0,0),-24,(-170,-166),(-156,-158),35,4,foot(64,-18),yaw=-180,head_yaw=181,loll=12),
        e((44,0),(26,0),(-6,-6),4,(-140,-110),(-130,-104),37.5,2,foot(62,-14),yaw=-170,head_yaw=171,loll=12),
        e((98,0),(108,0),(-20,-20),4,(-100,-50),(-110,-40),39.5,foot(-1,-6,2),foot(58,-10),yaw=-130,head_yaw=131,loll=8),
        e((84,0),(116,0),(-40,-38),2,(-76,0),(-104,30),40.2,foot(-4,-6),foot(54,-4,2),yaw=-70,head_yaw=71,loll=2),
        e((70,0),(116,0),(-50,-46),1,(-62,18),(-102,70),40.2,-5.6,foot(51,0,1),yaw=-22,head_yaw=23,loll=-6),
        like(-5.6,50.4,near=3,far=-2,spine=-1,arm=(-2,-4),off=(1,-6),high=-.4,loll=-4),
        like(-5.6,50.4,near=1,spine=-1,high=-.3,loll=-2),
        e()], blow='both'),
    # Folded down over its front thigh with both crescents swept back along the floor like a train, and they come round from either side as shears close.
    'utsushi.hemCut': clip('utsushi.hemCut',BACK,[(0,IDLE,1),(11,SHIELD+'slash (5)',10),(17,SHIELD+'slash (5)',18),(37,SHIELD+'slash (5)',20),(58,IDLE,1)], [6], 'low', [
        e(),
        e((70,38),(104,-30),(-62,-66),16,(-96,-20),(-118,10),37.5,-28,28,loll=-2),
        e((14,152),(22,-160),(-78,-90),28,(-130,-126),(-138,-134),35,foot(-28,-14),28,loll=2,chin=-2),
        e((-14,174),(-14,-176),(-84,-98),35,(-144,-150),(-150,-158),34.8,foot(-28,-20),28,loll=6,chin=-8),
        e((-14,180),(-14,-181),(-86,-102),38,(-148,-154),(-154,-162),34.4,foot(-28,-22),foot(29,8,1),loll=8,chin=-10),
        e((-13,158),(-13,-158),(-44,-74),35,(-136,-140),(-142,-146),33.4,foot(-29,-18),foot(41,10,2),loll=4),
        e((-25,12),(4,-10),(-6,0),38,(-46,-41),(-60,-52),29,foot(-32,-8),44,loll=0),
        e((-25,-18),(4,16),(-2,4),38,(-45,-40),(-60,-52),28.6,foot(-32,-8),44,loll=0),
        e((-26,-34),(3,30),(0,6),38,(-46,-41),(-61,-53),28.4,foot(-32,-8),44,loll=-8),
        e((-26,-36),(3,32),(0,6),39,(-46,-41),(-61,-53),28.2,foot(-32,-8),44,loll=-18,chin=0,hold=2),
        e((-28,-37),(1,33),(0,6),39,(-46,-42),(-62,-54),28,foot(-32,-8),44,loll=-26,chin=-1,hold=2),
        e((-27,-36),(2,32),(0,6),38,(-47,-42),(-61,-52),28.2,foot(-32,-8),44,loll=-28,chin=-1),
        e((-18,-30),(6,26),(-2,2),34,(-50,-39),(-58,-46),29,foot(-32,-8),44,loll=-20,chin=1),
        e((10,-16),(14,14),(-10,-8),22,(-56,-28),(-58,-10),32,foot(-32,-8),44,loll=-8,chin=7),
        e((34,-6),(44,6),(-24,-22),12,(-60,-6),(-74,24),36,foot(-31,-8),foot(43,4),loll=2,chin=7),
        e((54,0),(80,0),(-38,-36),5,(-60,14),(-90,60),39.4,foot(-28,-6,1),foot(35,2,3),loll=2),
        e((64,0),(104,0),(-47,-44),1,(-58,24),(-98,78),40,-26.5,foot(30,0,1),loll=-4),
        like(-26.5,29.5,near=3,far=-2,spine=-1,arm=(-2,-3),off=(1,-4),high=-.2,loll=-3),
        like(-26.5,29.5,near=1,spine=-1,high=-.3,loll=-1),
        e()], blow='both'),
    # The curtain is down: the crescents crossed on the floor, its head bowed behind the sleeve. It goes up all at once, and there it hangs in the opening as
    # if by its strings, arms wide, everything bare.
    'utsushi.curtainRise': clip('utsushi.curtainRise',BACK,[(0,IDLE,1),(8,MAGIC+'2H Cast Spell 01',24),(14,MAGIC+'2H Cast Spell 01',34),(17,MAGIC+'2H Cast Spell 01',39),(23,MAGIC+'2H Cast Spell 01',44),(35,MAGIC+'2H Cast Spell 01',48),(50,IDLE,1)], [6], 'slash', [
        e(),
        e((14,0),(30,0),(-42,-40),10,(-62,-6),(-60,16),36.5,foot(-20,-14),foot(20,0,3),loll=0,chin=10),
        e((-46,0),(4,0),(-28,-28),24,(-52,-24),(-72,-40),31,foot(-12,-34),15,loll=4,chin=24,ground='body'),
        e((-68,0),(14,0),(-20,-22),30,(-46,-16),(-78,-52),28.4,foot(-9,-44),15,loll=8,chin=34,ground='body'),
        e((-70,0),(16,0),(-18,-20),33,(-45,-15),(-79,-54),27.6,foot(-9,-46),15,loll=10,chin=37,ground='body'),
        e((-70,0),(13,0),(-14,-16),28,(-50,-22),(-76,-52),29.6,foot(-9,-44),foot(26,8,3),loll=6,chin=26,ground='body'),
        e((1,0),(47,0),(4,4),8,(-18,-4),(2,18),39,foot(-16,-30),40,loll=0,chin=0),
        e((52,0),(70,0),(24,30),-6,(38,54),(48,62),48,foot(-12,-40),foot(33,-12),loll=0,chin=-6),
        e((104,0),(70,0),(38,50),-10,(112,122),(42,54),51.5,foot(-8,-34),foot(31,-22),loll=6,chin=-10),
        e((124,0),(58,0),(44,58),-12,(166,150),(24,36),51.8,foot(-8,-32),foot(31,-24),loll=14,chin=-12),
        e((126,0),(54,0),(44,58),-12,(175,152),(19,31),51.2,foot(-8,-31),foot(31,-23),loll=18,chin=-12,hold=3),
        e((124,0),(52,0),(40,54),-9,(180,160),(12,26),49.8,foot(-8,-28),foot(31,-18),loll=20,chin=-6),
        e((112,0),(66,0),(20,26),-2,(198,208),(-24,24),46,foot(-10,-18),foot(31,-8),loll=14,chin=8),
        e((94,0),(94,0),(-12,-8),3,(236,300),(-62,48),42.4,foot(-20,-10,2),foot(31,-4),loll=4,chin=10),
        e((76,0),(112,0),(-36,-32),2,(278,364),(-88,74),40.6,foot(-26,-4,1),30,loll=-2,chin=6),
        like(-26.5,29.5,near=3,arm=(358,357),off=(1,-3),spine=-2,high=-.4,loll=-3),
        like(-26.5,29.5,near=1,arm=(360,360),spine=-1,high=-.3,loll=-2),
        like(-26.5,29.5,arm=(360,360))], blow='both'),
    # Chest to chest with its back to him. The elbow goes back into his jaw, the heel down his shin, and both pommels come out where nobody has hands.
    'utsushi.insideOut': clip('utsushi.insideOut',BACK,[(0,IDLE,1),(8,*TURNED),(62,*TURNED),(75,IDLE,1)], [6,12,19], 'palm', [
        e(),
        e((26,0),(108,0),(-54,-54),4,(-74,0),(-92,70),39.5,foot(-24,-14,2),foot(26,-8),yaw=-60,head_yaw=61,loll=-4),
        e((-60,0),(126,0),(-10,0),10,(-98,-10),(-34,56),40.5,foot(-20,-4),foot(14,-8,1),yaw=-150,head_yaw=151,loll=0),
        e((-106,0),(142,0),(12,30),20,(-108,-14),(6,58),41,-20,foot(12,-6),yaw=-180,head_yaw=181,loll=8),
        e((-110,0),(146,0),(14,38),24,(-110,-16),(14,62),41,-20,foot(12,-10),yaw=-180,head_yaw=181,loll=12),
        e((-112,0),(142,0),(-20,16),8,(-110,-16),(-40,54),39.5,foot(-20,-6),foot(22,-14,3),yaw=-180,head_yaw=181,loll=6),
        e((-118,0),(152,0),(-46,-62),-32,(-104,-10),(-172,24),36.5,foot(-20,-10),foot(34,-8),yaw=-180,head_yaw=181,loll=0),
        e((-120,0),(158,0),(-50,-68),-36,(-106,-12),(-180,16),35.8,foot(-20,-12),foot(34,-8),yaw=-180,head_yaw=181,loll=0),
        e((-120,0),(152,0),(-44,-58),-28,(-106,-12),(-172,26),36.4,foot(-20,-10),foot(34,-8),yaw=-180,head_yaw=181,loll=-4),
        e((-118,0),(136,0),(-24,-32),-4,(-106,-12),(-128,40),40,foot(-4,-18,5),foot(33,-20),yaw=-180,head_yaw=181,loll=-8),
        e((-116,0),(126,0),(-12,-14),8,(-104,-10),(-84,46),44,8,foot(30,-38),yaw=-180,head_yaw=181,loll=-10),
        e((-114,0),(122,0),(-8,-10),14,(-100,-8),(-70,48),46,8,aims=dict(LeftUpLeg=-24,LeftLeg=-138,LeftFoot=-160),yaw=-180,head_yaw=181,loll=-10),
        e((-122,0),(132,0),(-10,-14),6,(-98,-4),(-84,30),39.5,8,foot(44,16),yaw=-180,head_yaw=181,loll=0),
        e((-126,0),(136,0),(-10,-14),4,(-100,-6),(-88,26),38.5,8,foot(44,4),yaw=-180,head_yaw=181,loll=0),
        e((-150,0),(146,0),(-6,-8),12,(-80,4),(-70,24),38.6,8,44,yaw=-180,head_yaw=181,loll=6),
        e((-190,0),(166,0),(2,2),22,(-40,10),(-36,24),39,8,44,yaw=-180,head_yaw=181,loll=10),
        e((-186,0),(182,0),(6,8),27,(-24,8),(-16,22),39,8,foot(44,-6),yaw=-180,head_yaw=181,loll=12),
        e((-184,0),(186,0),(8,10),29,(-20,10),(-12,24),38.8,8,foot(44,-8),yaw=-180,head_yaw=181,loll=13),
        e((-184,0),(188,0),(4,4),16,(-60,-20),(-54,-10),37.5,8,foot(45,-14),yaw=-180,head_yaw=181,loll=6),
        e((-182,0),(190,0),(0,0),-43,(-178,-181),(-168,-173),35.5,8,foot(45,-20),yaw=-180,head_yaw=181,loll=0),
        e((-181,0),(191,0),(0,0),-46,(-180,-183),(-169,-174),34.6,8,foot(45,-20),yaw=-180,head_yaw=181,loll=0),
        e((-181,0),(190,0),(0,0),-44,(-180,-182),(-168,-173),34.6,8,foot(45,-20),yaw=-180,head_yaw=181,loll=8,hold=2),
        e((-200,0),(172,0),(0,0),-6,(-160,-140),(-150,-130),36.4,6,foot(45,-14),yaw=-172,head_yaw=173,loll=12),
        e((-242,0),(142,0),(-18,-18),4,(-110,-50),(-116,-40),39,foot(-4,-12,2),foot(45,-8),yaw=-134,head_yaw=135,loll=10),
        e((-274,0),(122,0),(-38,-36),3,(-74,6),(-102,40),40.2,foot(-20,-8,2),foot(42,-6),yaw=-72,head_yaw=73,loll=2),
        e((-290,0),(116,0),(-49,-46),1,(-60,22),(-101,76),40,-25.8,foot(33,0,2),yaw=-20,head_yaw=21,loll=-6),
        like(-25.8,30.2,near=(-358,0),far=1,spine=-1,arm=(-1,-3),off=(1,-3),high=-.3,loll=-3),
        like(-25.8,30.2,near=(-360,0))], limbs=[ELBOW]*9+[('LeftFoot',0)]*6+[[('RightHand',.9),('LeftHand',.9)]]*14),
    # It turns its back and folds the leg up under it. Then the whole body goes one way and the heel the other.
    'utsushi.emptyHeel': clip('utsushi.emptyHeel',BACK,[(0,IDLE,1),(14,IDLE,6),(19,*TURNED),(33,*TURNED),(41,IDLE,1)], [6], 'kick', [
        e(),
        e((80,0),(106,0),(-54,-54),4,(-54,34),(-104,70),40.5,foot(-12,-16,4),foot(28,-8),yaw=-60,head_yaw=61,loll=-4),
        e((120,0),(80,0),(-14,-10),6,(-20,30),(-150,-210),44.5,4,foot(26,-26),yaw=-150,head_yaw=151,loll=2),
        e((142,0),(48,0),(0,0),2,(14,40),(-176,-222),48.4,5,aims=dict(LeftUpLeg=26,LeftLeg=-92,LeftFoot=-96),yaw=-180,head_yaw=181,loll=10),
        e((146,0),(42,0),(4,4),4,(22,46),(-182,-226),49.4,foot(5,-6),aims=dict(LeftUpLeg=58,LeftLeg=-88,LeftFoot=-100),yaw=-180,head_yaw=181,loll=16),
        e((150,0),(66,0),(2,2),20,(4,26),(-196,-250),48.6,foot(5,-4),aims=dict(LeftUpLeg=8,LeftLeg=-136,LeftFoot=-150),yaw=-180,head_yaw=181,loll=8),
        e((158,0),(158,0),(-10,-6),32,(-40,-10),(-352,-342),48,foot(5,-6),aims=dict(LeftUpLeg=-132,LeftLeg=-206,LeftFoot=-160),yaw=-180,head_yaw=181,loll=0),
        e((196,0),(162,0),(-16,-10),42,(-44,-30),(-368,-350),48.5,foot(5,-8),aims=dict(LeftUpLeg=-184,LeftLeg=-187,LeftFoot=-116),yaw=-180,head_yaw=181,loll=0),
        e((200,0),(164,0),(-16,-10),45,(-48,-34),(-370,-352),48.2,foot(5,-6),aims=dict(LeftUpLeg=-185,LeftLeg=-189,LeftFoot=-114),yaw=-180,head_yaw=181,loll=6,hold=2),
        e((186,0),(156,0),(-12,-8),34,(-52,-26),(-376,-346),47.8,5,aims=dict(LeftUpLeg=-160,LeftLeg=-206,LeftFoot=-150),yaw=-180,head_yaw=181,loll=10),
        e((150,0),(132,0),(-10,-10),22,(-62,0),(-400,-330),47,5,aims=dict(LeftUpLeg=-116,LeftLeg=-176,LeftFoot=-160),yaw=-178,head_yaw=179,loll=12),
        e((114,0),(118,0),(-20,-20),14,(-68,14),(-436,-316),44.5,5,foot(22,-30,4),yaw=-150,head_yaw=151,loll=10),
        e((88,0),(114,0),(-38,-36),6,(-64,22),(-454,-294),42,foot(3,-12),foot(26,-14),yaw=-90,head_yaw=91,loll=4),
        e((72,0),(114,0),(-49,-46),3,(-58,24),(-460,-280),40.6,foot(-14,-14,3),28,yaw=-34,head_yaw=35,loll=-4),
        like(foot(-27,-2,1),28,near=3,far=-1,spine=-1,arm=(-1,-3),off=(-359,-363),high=-.2,loll=-4),
        like(-28,28,off=(-360,-360))], limb=('LeftFoot',0)),
}
