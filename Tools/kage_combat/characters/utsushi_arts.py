"""Utsushi's arts: its abilities in both phases, the counter and its answer, the phase change and the ultimate (UtsushiAbilities.cs; face to face, inside out and the
empty heel are in utsushi_attacks.py). docs/act2-sprite-moves/utsushi.md is the plan of every move. Fields: moves.py and the first lines of utsushi_parts.py.

An actor who plays Kage from memory, and slightly wrong. So the rhythm of every clip is wrong on purpose: a gesture comes a beat too early, a blow a beat too
late, the head arrives after the body, or a motion is run backwards.
Borrowed Face (FACE) shows us its front when it turns, and wheels its arms forward. Borrowed Blade (BACK) shows us its back and goes round the other way, under a
head that stays where it is: the lean face never lets Kage out of its sight.

Every exposure is a row, and clip() turns the rows into those fields. A row is e(time, near, far, arm, off, ...). What it leaves out is as the stance carries it.
  time      on the splice, 30 a second, in the time of the fight. The same time again holds the pose, and a hold breathes
  near far  its right and its left crescent: degrees up from forward, or (degrees, degrees toward the camera). The bell sleeve is on the right arm
  arm off   the right and the left arm: (upper arm, forearm) in degrees. An arm that has gone right round goes on counting: -422 is -62
  open      how far hips and chest are turned to the camera. Below 0 its right shoulder leads, high it is the left one, and -180 has its back to Kage
  spine     how far it is bowed. Below 0 it leans back
  yaw       the whole body turned round under its head: from -360 to 0 it goes round with its back to us first. Arms, legs, spine and crescents of such a row are
            in the plane of its own body, and at -180 that looks away from Kage. The head stays on him
  legs      (height of its hips, near foot, far foot), each foot(place, lean, off the deck). A place is mm ahead of where its hips were as the move began: the
            game carries the hips (went), and a foot that is down stays where it is. footing() lifts the hips where a knee would go through the deck
Any other name is a clip field of that exposure: loll, chin, face, crack, ground, off_carry ...
"""
from math import acos, atan2, cos, degrees, hypot, radians, sin

import played
from characters.utsushi import CLIPS as HIS     # its two Idles: utsushi.py has them before it asks for this file

SHIELD = 'Pro Sword and Shield Pack/sword and shield '
IDLE = 'Pro Melee Axe Pack/standing idle'
CUT, BACKHAND, LUNGES, CHOP = SHIELD+'slash', SHIELD+'slash (3)', SHIELD+'slash (5)', 'Pro Melee Axe Pack/standing melee attack downward'
CROUCH, PUNCH, GUARD = 'Pro Magic Pack/Standing Idle To Crouch', 'Unarmed/Cross Punch', SHIELD+'block'
HANGS, KNEELS, CONDUCTS = 'Pro Melee Axe Pack/unarmed idle', SHIELD+'death (2)', 'Pro Magic Pack/Standing 2H Cast Spell 01'
CARRIED = ('chin','loll','face','roll','off_roll')       # what a stance says of itself beside its limbs
PLAIN = dict(ground='foot', limbs=None, carry='hand', off_carry='hand', crack=0, head_yaw=2, left='fist', yaw=0)      # what a row has that doesn't say

THIGH, SHIN, ANKLE = 20.18*1.30, 18.67, 5.76    # mm: its legs as they are drawn (UtsushiCostume.legs is 1.30), and how high the ankle is over the sole
SOCKET, FLAT = 2.65, -42.5                      # how far the hip sockets hang below its hips, and where a foot bone points when the sole is on the deck
HEEL, TOE = (-4.8,-ANKLE), (7.8,-ANKLE)
KNEE = 5.4                                      # how thick a knee is that lies on the deck


def foot(x, lean=0, up=0):
    """An ankle over a foot whose flat ankle would stand x mm ahead of its hips. lean below 0 has it on the ball of the foot, above 0 on the heel.
    up is how far the foot is off the deck."""
    px, pz = HEEL if lean>0 else TOE
    c, s = cos(radians(lean)), sin(radians(lean))
    return x, px-(px*c-pz*s), up-(px*s+pz*c), lean


def leg(x, z):
    """The angles of thigh and shin that put an ankle x mm ahead of its hip socket and z mm above it, and how far the knee is below that socket."""
    d = min(hypot(x,z),(THIGH+SHIN)*.992)
    aim, knee = atan2(z,x), acos(max(-1,min(1,(THIGH**2+d*d-SHIN**2)/(2*THIGH*d))))
    up, low = degrees(aim+knee), degrees(atan2(d*sin(aim)-THIGH*sin(aim+knee),d*cos(aim)-THIGH*cos(aim+knee)))
    return up, low-360 if low>0 else low, -THIGH*sin(aim+knee)         # never across 180, or an in-between swings it round the other way


def footing(high, near, far):
    """Both legs from (its hips over the deck, near ankle, far ankle), each ankle (ahead of them, over the deck, lean). A knee that would go through the deck
    lifts the hips until it lies on it."""
    while True:
        found = [leg(x,z-(high-SOCKET)) for x,z,_ in (near,far)]
        if min(high-SOCKET-k for _,_,k in found)>=KNEE or high>60:
            return [(up,low,FLAT+lean) for (up,low,_),(_,_,lean) in zip(found,(near,far))]
        high += .2


def e(time, near=None, far=None, arm=None, off=None, open=None, spine=None, legs=None, neck=0, **more):
    return dict(time=time, near=near, far=far, arm=arm, off=off, open=open, spine=spine, legs=legs, neck=neck, more=more)


def hold(count, *args, **fields):
    return [e(*args,**fields)]*count


def carried(idle, open, high, wide):
    """How a stance holds itself, read from its Idle. high: its hips over the deck, wide: each foot from them, mm."""
    first = lambda v: v[0] if isinstance(v,list) else v
    aim = {bone:(first(v[0]),first(v[1])) for bone,v in idle['point'].items()}
    return dict(near=(first(idle['blade']),first(idle.get('weapon_yaw',0))), far=(first(idle['off_blade']),first(idle.get('off_yaw',0))),
                arm=(aim['RightArm'][0],aim['RightForeArm'][0]), off=(aim['LeftArm'][0],aim['LeftForeArm'][0]),
                open=tuple(first(idle.get(k,v)) for k,v in zip(('stance_yaw','chest_yaw'),open)), spine=first(idle.get('bend',{}).get('Spine',0)),
                legs=(high,foot(-wide),foot(wide)), shoulders={bone:v for bone,v in aim.items() if 'Shoulder' in bone}, **{k:first(idle.get(k,0)) for k in CARRIED})


FACE = carried(HIS['Idle'],(50,43),42.4,26)
BACK = carried(HIS.get('Idle@borrowed',HIS['Idle']),(-50,-46),39.2,28)


def plain(time, **more):
    """The stance of the first phase in a clip that ends in the second."""
    near, far = ((FACE[n][0],FACE[n][1]-more.get('yaw',0)) for n in ('near','far'))
    return e(time,near,far,FACE['arm'],FACE['off'],FACE['open'],FACE['spine'],FACE['legs'],**{**{k:FACE[k] for k in CARRIED},**more})


def home(time, turned=0, near=0, far=0, arm=0, off=0, **more):
    """The stance again, at the end of a clip whose body, crescents and arms have gone round by so many degrees."""
    return dict(e(time,**more), round=dict(open=turned,near=near,far=far,arm=arm,off=off))


METRE = 49.24/1.32      # mm here for a metre in the game


def clip(who, source, strikes, kind, rows, total=None, hits=(), went=(), **fields):
    """A clip that belongs to the stance who, FACE or BACK, from its rows. For a move that carries it: how many frames it has, on which it hits, and how it goes,
    [(from, to, metres)], as in UtsushiAbilities.cs."""
    round_ = rows[-1].get('round',{})
    gone = [0.]*len(rows)
    if went:
        shown = [int(played.exposure(len(rows),strikes,total,hits,f/4)) for f in range(4*total)]
        for i in range(len(rows)):
            f = next((k for k,at in enumerate(shown) if at>=i),4*total)/4
            gone[i] = sum(m*min(1,max(0,(f-a)/(b-a))) for a,b,m in went)*METRE

    def value(r, name):
        if r[name] is not None:
            return (r[name],who[name][1]-r['more'].get('yaw',0)) if name in ('near','far') and not isinstance(r[name],tuple) else r[name]
        v = who[name]
        if name in ('near','far'):
            v = v[0], v[1]-r['more'].get('yaw',0)
        if r is not rows[-1] or not round_.get(name):
            return v
        more = round_[name]
        return (v[0]+more,v[1]) if name in ('near','far') else tuple(a+b for a,b in zip(v,more if isinstance(more,tuple) else (more,)*2))
    yaw = [r['more'].get('yaw',0) for r in rows]
    near, far, arm, off, open_, legs, spine = ([value(r,n) for r in rows] for n in ('near','far','arm','off','open','legs','spine'))
    # A shoulder is held as the stance has it only where the arm under it is, too.
    point = {bone:(angle,[weight if r['off'] is None else 0 for r in rows]) for bone,(angle,weight) in who['shoulders'].items()}
    for side,keys in (('Right',arm),('Left',off)):
        point.update({side+bone:([k[i] for k in keys],.94) for i,bone in enumerate(('Arm','ForeArm'))})
    stood = []
    for r,k,far_on in zip(rows,legs,gone):
        across = cos(radians(r['more'].get('yaw',0)))
        place = lambda x, by, z, lean: ((x-(far_on if r['legs'] is not None else 0))*across+by,z,lean)
        stood.append(footing(k[0],place(*k[1]),place(*k[2])))
    for which,side in enumerate(('Right','Left')):
        point.update({side+bone:([round(k[which][i],1) for k in stood],1) for i,bone in enumerate(('UpLeg','Leg','Foot'))})
    spec = dict(source=source, frames=[r['time'] for r in rows], strikes=strikes, kind=kind, breathe=True, blade=[k[0] for k in near], weapon_yaw=[k[1] for k in near],
                off_blade=[k[0] for k in far], off_yaw=[k[1] for k in far], stance_yaw=[k[0] for k in open_], chest_yaw=[k[1] for k in open_],
                bend=dict(Spine=spine), point=point)
    if any(r['neck'] for r in rows):
        spec['bend']['Neck'] = [r['neck'] for r in rows]
    for name in sorted({name for r in rows for name in r['more']}|set(CARRIED)):
        spec[name] = [r['more'].get(name,who[name] if name in CARRIED else PLAIN.get(name)) for r in rows]
    if any(yaw):
        spec.update(centre='still', head_yaw=[2+a for a in yaw])
    if who is BACK:
        spec['stance'] = 'borrowed'
    return {**spec, **fields}


FACED = {k:FACE[k] for k in ('face','roll','off_roll')}
EMPTY = dict(off_carry='none', left='open')

CLIPS = {
    # ================ Borrowed Face
    # Up goes the bell sleeve, as an actor hides his face, and it sinks away behind it. It comes out from behind the same sleeve where the mark is, the gesture runs
    # backwards, and there it stands with the crescent over its shoulder for a beat too long. Then the cut.
    'stolenBlink': clip(FACE,[(0,IDLE,1),(13,IDLE,8),(14,CUT,8),(22,CUT,16),(23.5,CUT,20),(27,CUT,24),(37,IDLE,1)], [12], 'slash', [
        e(0),
        e(2,-24,-60,(-34,-36),(-84,-60),(48,46),2,(42,foot(-27),foot(25)),loll=6,chin=-2),
        e(4,-84,-108,(38,-42),(-124,-92),(40,46),-6,(43,foot(-27),foot(25,-20)),loll=8,chin=2),
        e(6,-96,-124,(50,-50),(-138,-116),(36,46),-6,(42,foot(-27,-4),foot(25,-26)),loll=14,chin=4),
        e(8,-98,-124,(55,-52),(-134,-118),(32,40),10,(37,foot(-27,-18),foot(25,-6)),loll=8,chin=14),
        e(10,-100,-140,(57,-53),(-130,-134),(30,32),20,(32,foot(-27,-34),foot(25)),loll=4,chin=22),
        e(12,-100,-150,(58,-53),(-134,-146),(28,24),26,(29,foot(-27,-42),foot(25)),loll=4,chin=28),
        e(14,-98,-136,(57,-50),(-126,-124),(20,22),22,(31,foot(-26,-36),foot(26)),loll=8,chin=24),
        e(16,74,-112,(82,66),(-112,-96),(30,40),6,(38,foot(-26,-14),foot(26)),loll=16,chin=4),
        e(18,164,-98,(104,148),(-104,-84),(40,54),-6,(42,foot(-26),foot(26)),loll=22),
        e(20,176,-92,(120,164),(-100,-80),(42,58),-12,(43,foot(-26),foot(26)),loll=26,chin=-8),
        e(22,180,-88,(126,168),(-98,-76),(44,60),-15,(41.5,foot(-26,-12),foot(31,-12,4)),loll=20,chin=-6),
        e(23.5,-8,-100,(-10,-6),(-150,-128),(-18,-32),16,(35,foot(-26,-38),foot(41)),loll=0,chin=0),
        e(25,-36,-120,(-36,-28),(-156,-140),(-24,-38),22,(33.5,foot(-26,-42),foot(41.5)),loll=0,chin=2),
        e(27,-42,-122,(-44,-34),(-155,-141),(-23,-37),23,(33.3,foot(-26,-43),foot(41.5)),loll=10,chin=1),
        e(30,-52,-124,(-54,-42),(-152,-138),(-20,-34),20,(33.8,foot(-26,-40),foot(41.5)),loll=18,chin=0),
        e(33,8,-80,(-100,-40),(-104,-80),(20,14),8,(39,foot(-26,-20),foot(35,-10,4)),loll=16),
        home(37)], total=74, hits=[(47,50)], went=[(41,47,.24),(60,70,-.20)]),
    # Both crescents low behind it. One is torn up from the floor, and it stands on its toes under it for longer than anybody would. Then the other one comes down.
    'utsushi.mirrorCrescent': clip(FACE,[(0,IDLE,1),(4,CROUCH,14),(7.5,CROUCH,18),(9,BACKHAND,20),(11,BACKHAND,22),(17.5,CHOP,20),(19,CHOP,26),(24,CHOP,28),(34,IDLE,1)], [5,12], 'slash', [
        e(0),
        e(2,-60,-100,(-122,-92),(-104,-98),(46,44),16,(36.5,foot(-27,-16),foot(26)),loll=10),
        e(4,-138,-128,(-138,-160),(-126,-150),(40,34),32,(29,foot(-27,-40),foot(26)),loll=14,ground='body',roll=180,off_roll=360),
        e(5.8,-146,-134,(-142,-166),(-130,-156),(38,30),35,(27.5,foot(-27,-44),foot(26)),loll=18,ground='body',roll=180,off_roll=360),
        e(7.4,-142,-138,(-138,-160),(-134,-160),(34,24),32,(28.5,foot(-27,-42),foot(30,-8,3)),loll=6,ground='body',roll=180,off_roll=360),
        e(9,34,-160,(-14,16),(-150,-178),(-10,-24),8,(38,foot(-27,-44),foot(38)),loll=-4,chin=0,roll=180,off_roll=360),
        e(10.4,74,-196,(44,70),(-186,-206),(-4,-14),-10,(45,foot(-14,-46,5),foot(38,-14)),loll=4,chin=-8,roll=180,off_roll=360),
        e(12,124,-226,(82,116),(-222,-224),(14,22),-20,(47,foot(-4,-44),foot(38,-28)),loll=10,chin=-8,roll=180,off_roll=360),
        e(13.6,142,-250,(96,132),(-246,-242),(24,34),-24,(47.5,foot(-4,-46),foot(38,-32)),loll=16,chin=-8,roll=180,off_roll=360),
        e(15.2,150,-260,(102,140),(-254,-250),(28,40),-25,(47,foot(-4,-44),foot(38,-28)),loll=20,chin=-8,roll=180,off_roll=360),
        e(16.4,156,-264,(106,146),(-256,-254),(30,44),-28,(47.8,foot(-4,-47),foot(38,-34)),loll=22,chin=-8,roll=180,off_roll=360),
        e(17.6,166,-262,(116,158),(-258,-246),(34,50),-18,(45,foot(-4,-40),foot(44,-8,5)),loll=8,chin=-4,roll=180,off_roll=360),
        e(19,200,-380,(150,196),(-376,-384),(52,68),24,(33.5,foot(-4,-40),foot(50)),loll=0,chin=0,roll=360,off_roll=360),
        e(20.6,214,-404,(166,204),(-396,-402),(56,74),32,(30,foot(-4,-45),foot(50)),loll=2,chin=4,roll=360,off_roll=360),
        e(22,214,-407,(168,204),(-399,-405),(56,73),34,(29.3,foot(-4,-46),foot(50)),loll=8,chin=4,roll=360,off_roll=360),
        e(23.6,215,-410,(168,205),(-402,-408),(56,72),34,(29.2,foot(-4,-46),foot(50)),loll=15,chin=3,roll=360,off_roll=360),
        e(25.4,218,-414,(170,208),(-406,-411),(56,70),31,(29.8,foot(-4,-45),foot(50)),loll=20,chin=1,roll=360,off_roll=360),
        e(27.6,250,-404,(184,226),(-404,-404),(54,60),18,(35,foot(-11,-30,4),foot(49)),loll=20,roll=360,off_roll=360),
        e(30.6,330,-402,(212,276),(-412,-402),(52,50),4,(40.5,foot(-20,-10),foot(38,-10,4)),loll=12,roll=360,off_roll=540),
        home(34,near=360,far=-360,arm=360,off=-360,roll=360,off_roll=540)], blow='both', total=68, hits=[(18,21),(38,42)], went=[(12,18,.26),(31,38,.18),(52,64,-.26)]),
    # The left hand goes up and takes something out of the air, holds it to the light and tips its head at it. Echo Step fades in the middle of this and is there again
    # with its hand still up.
    'utsushi.borrowedCut': clip(FACE,[(0,IDLE,1),(13,IDLE,8)], [1], 'none', [
        e(0),
        e(1.8,18,-86,(-116,-34),(-30,46),(54,56),-3,(42.8,foot(-26),foot(25,-6)),loll=16,chin=-4),
        e(3.6,4,-104,(-120,-52),(22,78),(60,68),-9,(43.3,foot(-26),foot(25,-18)),loll=30,chin=-6),
        e(5.4,0,-100,(-122,-56),(28,86),(62,70),-11,(43.4,foot(-26),foot(25,-21)),loll=36,chin=-6),
        e(7.2,2,-106,(-122,-54),(20,80),(62,70),-9,(43.1,foot(-26),foot(25,-18)),loll=34,chin=-4),
        e(9,4,-98,(-121,-52),(30,90),(61,68),-11,(43.3,foot(-26),foot(25,-19)),loll=22,chin=-6),
        e(11,24,-72,(-120,-44),(-32,16),(55,54),-4,(42.6,foot(-26),foot(26,-4)),loll=6,chin=-6),
        home(13)], moves=['utsushi.echoStep','utsushi.betweenMasks'], enter=True, settle=True),
    # A sleight of hand: the great sleeve passes over the left crescent, and there is an empty hand. It shows it to him. Then it puts it on his chest.
    'utsushi.emptyPalm': clip(FACE,[(0,IDLE,1),(5,PUNCH,40),(8,PUNCH,44),(10,PUNCH,46),(23,IDLE,1)], [5], 'palm', [
        e(0),
        e(1.6,14,-164,(-58,-12),(-112,-34),(48,40),8,(40.5,foot(-27),foot(26)),loll=4),
        e(3.2,-24,-164,(-112,-44),(-46,84),(52,52),-6,(42,foot(-27),foot(25)),loll=18,chin=-6,**EMPTY),
        e(4.8,-40,-164,(-124,-72),(-50,94),(48,46),-12,(41.5,foot(-27),foot(25,-16)),loll=28,chin=-6,**EMPTY),
        e(6.4,-46,-164,(-130,-90),(-132,36),(22,6),-2,(37,foot(-27,-14),foot(28,-4,3)),loll=12,chin=-2,**EMPTY),
        e(8,-50,-164,(-140,-112),(-12,-6),(62,80),30,(34.5,foot(-27,-40),foot(38)),loll=0,chin=0,**EMPTY),
        e(9.4,-60,-164,(-146,-120),(-10,-4),(64,84),34,(33.5,foot(-27,-43),foot(39)),loll=4,chin=2,**EMPTY),
        e(11.4,-62,-164,(-146,-122),(-10,-3),(64,84),35,(33.3,foot(-27,-43),foot(39)),loll=12,chin=2,**EMPTY),
        e(13.4,-64,-164,(-144,-120),(-14,0),(62,80),32,(33.8,foot(-27,-42),foot(39)),loll=22,chin=0,**EMPTY),
        e(15.4,-30,-164,(-126,-70),(-40,6),(56,62),14,(37.5,foot(-27,-30),foot(38.5)),loll=18,**EMPTY),
        e(17.6,10,-164,(-64,-14),(-108,-30),(48,42),8,(40.5,foot(-27,-14),foot(32,-8,4)),loll=10,**EMPTY),
        e(20,28,-110,(-84,-20),(-96,-44),(48,42),2,(42,foot(-26,-2),foot(27)),loll=6),
        home(23)], total=46, hits=[(16,22)], went=[(12,18,.20),(28,40,-.20)], limb=('LeftHand',.8)),

    # ================ Borrowed Blade
    # The same sleeve, but the body goes on turning under the face. It comes out with its back to his and looks at him over it, a beat too long, and comes round.
    'stolenBlink.borrowed': clip(BACK,[(0,IDLE,1),(13,IDLE,8),(21,BACKHAND,14),(23,BACKHAND,20),(26,BACKHAND,24),(38,IDLE,1)], [12], 'slash', [
        e(0,yaw=-360),
        e(1.9,0,116,(-26,-20),(-112,40),(-56,-54),0,(40.5,foot(-28),foot(27)),loll=2,off_roll=360,yaw=-360),
        e(3.8,-80,100,(38,-42),(-118,-10),(-54,-56),-5,(42,foot(-28),foot(26,-20)),loll=6,chin=0,off_roll=360,yaw=-354),
        e(5.8,-96,76,(50,-50),(-116,-40),(-46,-52),-8,(41,foot(-28,-4),foot(26,-24)),loll=10,chin=4,off_roll=360,yaw=-340),
        e(7.7,-98,50,(55,-52),(-104,-40),(-34,-40),8,(37,foot(-28,-18),foot(26,-8)),loll=6,chin=14,off_roll=360,yaw=-306),
        e(9.6,-99,26,(55,-52),(-84,-24),(-22,-26),18,(32,foot(-27,-24),foot(25,-22)),loll=2,chin=20,off_roll=360,yaw=-256),
        e(11.5,-98,10,(50,-46),(-60,-4),(-14,-18),20,(30,foot(-27,-10),foot(24,-34)),loll=2,chin=14,off_roll=360,yaw=-216),
        e(13.4,-96,4,(18,-50),(-36,6),(-10,-12),14,(31,foot(-26),foot(23,-36)),loll=6,chin=6,off_roll=360,yaw=-200),
        e(15.3,-90,8,(-44,-54),(-6,14),(-8,-14),2,(38,foot(-26),foot(23,-22)),loll=12,chin=0,off_roll=360,yaw=-194),
        e(17.2,-84,14,(-88,-60),(22,20),(-8,-18),-6,(42,foot(-26),foot(23,-10)),loll=18,chin=-4,off_roll=360,yaw=-192),
        e(19.2,-78,18,(-100,-68),(30,24),(-10,-24),-9,(42.6,foot(-26),foot(23,-12)),loll=24,chin=-6,off_roll=360,yaw=-194),
        e(21.1,-74,22,(-110,-80),(34,28),(-12,-30),-4,(41,foot(-26,-6),foot(25,-18,3)),loll=18,chin=-4,off_roll=360,yaw=-204),
        e(23,-168,2,(-146,-150),(-8,-4),(54,70),18,(35,foot(-26,-38),foot(40)),loll=0,off_roll=360),
        e(24.5,-162,-20,(-150,-156),(-26,-22),(58,76),25,(33.5,foot(-26,-42),foot(40.5)),loll=2,chin=2,off_roll=360),
        e(26.6,-160,-25,(-150,-156),(-30,-26),(57,74),26,(33.3,foot(-26,-43),foot(40.5)),loll=10,chin=2,off_roll=360),
        e(29.6,-158,-34,(-148,-154),(-38,-32),(52,66),22,(33.8,foot(-26,-40),foot(40.5)),loll=18,chin=0,off_roll=360),
        e(32.5,-44,40,(-98,-46),(-72,16),(8,12),8,(37.5,foot(-26,-18),foot(36,-8,4)),loll=10,off_roll=360),
        home(38,off_roll=540)], blow='off', total=76, hits=[(46,50)], went=[(40,46,.20),(62,72,-.16)]),
    # The same two cuts from the end to the beginning. High on its toes with its back to us, one falls, and out of the fall it folds up and tears the other one out of
    # the floor, right round.
    'utsushi.mirrorCrescent.borrowed': clip(BACK,[(0,IDLE,1),(5,CHOP,16),(9,CHOP,20),(11,CHOP,26),(13,CHOP,28),(16,CROUCH,18),(20,CROUCH,20),(21,BACKHAND,20),(23,BACKHAND,22),(36,IDLE,1)], [6,12], 'slash', [
        e(0),
        e(1.8,86,112,(14,60),(0,88),(-70,-66),-8,(43,foot(-28,-8),foot(26,-8)),chin=-8,off_roll=360),
        e(3.7,78,120,(56,74),(84,110),(-92,-88),-14,(44.5,foot(-20,-30,4),foot(26,-20)),loll=4,chin=-8,off_roll=360),
        e(5.5,74,140,(62,80),(110,130),(-102,-100),-21,(46.5,foot(-12,-42),foot(26,-32)),loll=10,chin=-8,off_roll=360),
        e(7.4,72,148,(64,80),(118,138),(-106,-106),-25,(47,foot(-12,-44),foot(26,-35)),loll=16,chin=-8,off_roll=360),
        e(9.2,104,142,(86,104),(112,136),(-34,-32),-12,(45,foot(-12,-36),foot(34,-10,5)),loll=6,chin=-4,off_roll=360),
        e(11,196,-20,(160,200),(-16,-24),(52,68),24,(33.5,foot(-12,-38),foot(43)),loll=0,off_roll=360),
        e(12.4,214,-42,(186,214),(-34,-42),(58,76),32,(30,foot(-12,-43),foot(43)),loll=2,chin=4,roll=0,off_roll=360),
        e(13.6,222,-74,(202,216),(-64,-84),(54,60),36,(28.5,foot(-12,-43),foot(43)),loll=8,ground='body',roll=0,off_roll=360),
        e(15.4,224,-118,(212,206),(-114,-146),(46,42),38,(27,foot(-12,-44),foot(43)),loll=14,ground='body',roll=180,off_roll=360),
        e(17.2,226,-130,(216,202),(-126,-156),(42,34),39,(26.5,foot(-12,-45),foot(43)),loll=20,ground='body',roll=180,off_roll=360),
        e(19.2,224,-136,(218,200),(-132,-160),(38,26),36,(27.5,foot(-12,-43),foot(43)),loll=8,ground='body',roll=180,off_roll=360),
        e(21,392,-162,(346,376),(-152,-178),(-10,-24),8,(38,foot(-12,-42),foot(44)),loll=-4,roll=180,off_roll=360),
        e(22.6,436,-190,(404,430),(-184,-202),(-14,-28),-10,(45,foot(-3,-48,5),foot(44,-18)),loll=4,chin=-8,roll=180,off_roll=360),
        e(24.6,452,-198,(420,442),(-192,-208),(-22,-32),-17,(47,foot(3,-45),foot(44,-30)),loll=8,chin=-8,roll=180,off_roll=360),
        e(26.4,456,-202,(423,446),(-196,-212),(-25,-35),-19,(47.4,foot(3,-46),foot(44,-32)),loll=16,chin=-8,roll=180,off_roll=360),
        e(28.4,460,-208,(424,450),(-194,-214),(-27,-36),-17,(46.6,foot(3,-44),foot(44,-28)),loll=22,chin=-6,roll=180,off_roll=360),
        e(30.6,444,-216,(394,428),(-166,-230),(-34,-36),-8,(44,foot(-6,-26,4),foot(44,-10)),loll=10,chin=-8,roll=180,off_roll=360),
        e(33,434,-236,(340,404),(-126,-258),(-44,-42),0,(41,foot(-18,-8),foot(40,-6,4)),loll=0,roll=360,off_roll=540),
        home(36,near=360,far=-360,arm=360,off=(0,-360),roll=360,off_roll=540)], blow='both', total=72, hits=[(22,26),(42,46)], went=[(15,22,.28),(36,42,.16),(56,68,-.26)]),
    # Its signature. The left crescent is a tooth behind its head, and the head ticks from side to side under it, out of time. Ribs. Head, a step further in. Then it is on
    # the floor with its back to him, holds its breath, and comes round at the ankles.
    'stolenFang': clip(BACK,[(0,IDLE,1),(13,IDLE,8),(15.5,BACKHAND,20),(18,BACKHAND,24),(21.5,PUNCH,46),(24,PUNCH,50),(28,CROUCH,18),(31,CROUCH,20),(33,LUNGES,18),(38,LUNGES,21),(48,IDLE,1)], [8,12,20], 'slash', [
        e(0,yaw=-360),
        e(1.9,128,110,(-92,-50),(-4,96),(-28,-18),2,(39.5,foot(-28),foot(27)),yaw=-360),
        e(3.9,190,118,(-132,-136),(66,118),(10,20),-6,(39,foot(-28,-4),foot(26,-8)),loll=10,chin=-4,yaw=-360),
        e(5.8,210,128,(-144,-156),(92,142),(32,46),-12,(37.5,foot(-28,-8),foot(26,-20)),loll=24,chin=-10,yaw=-360),
        e(7.8,208,130,(-146,-158),(96,146),(36,52),-14,(37,foot(-28,-10),foot(26,-8)),loll=26,chin=-10,yaw=-360),
        e(9.7,210,128,(-144,-156),(94,144),(36,52),-12,(37.4,foot(-28,-8),foot(26,-22)),loll=2,chin=-8,yaw=-360),
        e(11.6,206,132,(-146,-160),(98,148),(38,54),-10,(36,foot(-28,-22),foot(36,10,3)),loll=0,chin=-8,yaw=-360),
        e(13.6,200,136,(-146,-160),(100,150),(38,46),6,(33.5,foot(-17,-42,3),foot(52,12)),loll=20,yaw=-360),
        e(15.5,356,142,(-14,-6),(104,150),(-20,-36),14,(35,foot(-9,-39),foot(58)),loll=0,yaw=-360),
        e(17,372,146,(-4,6),(108,152),(-26,-42),16,(34.5,foot(-9,-40),foot(58)),loll=0,yaw=-360),
        e(18.2,432,148,(-50,20),(108,154),(10,18),4,(38,foot(-9,-30),foot(58)),loll=4,yaw=-360),
        e(20,490,150,(-112,-56),(110,154),(40,54),-4,(38,foot(-7,-36),foot(62,10,3)),loll=8,yaw=-360),
        e(21.5,528,4,(-152,-142),(10,4),(64,84),16,(35,foot(-7,-41),foot(64)),loll=0,yaw=-360),
        e(23,532,-4,(-154,-146),(4,-2),(66,88),20,(34,foot(-7,-43),foot(64)),loll=2,yaw=-360),
        e(24.4,572,-14,(-128,-118),(-20,-26),(24,26),22,(34,foot(-7,-42),foot(64)),loll=6,yaw=-346),
        e(26.2,640,-12,(-90,-78),(-40,-42),(-8,-6),32,(30,foot(-2,-30,3),foot(63,-20)),loll=4,chin=4,yaw=-286,ground='body'),
        e(28,694,-10,(-58,-46),(-48,-46),(-14,-16),40,(27,foot(2),foot(62,-40)),loll=6,chin=4,yaw=-222,ground='body'),
        e(29.8,706,-8,(-48,-36),(-42,-36),(-10,-18),42,(26,foot(2),foot(62,-44)),loll=14,chin=2,yaw=-192,ground='body'),
        e(31.4,702,-12,(-52,-40),(-46,-40),(-8,-22),46,(25,foot(2),foot(62,-46)),loll=20,chin=0,yaw=-202,ground='body'),
        e(32,705,-13,(-58,-41),(-57,-44),(4,2),48,(24.5,foot(-6,-24),foot(74,-24)),loll=8,yaw=-98,ground='body'),
        e(32.5,708,-14,(-64,-42),(-68,-48),(34,44),58,(24.5,foot(2,-47),foot(67)),loll=0,ground='body'),
        e(34.3,708,-14,(-62,-42),(-66,-46),(26,32),62,(24,foot(2,-48),foot(68)),loll=0,ground='body'),
        e(36.6,706,-16,(-63,-43),(-67,-48),(25,30),61,(24,foot(2,-48),foot(68)),loll=12,ground='body'),
        e(38.8,704,-19,(-65,-46),(-69,-51),(24,30),58,(24.4,foot(2,-47),foot(68)),loll=20,ground='body'),
        e(41,734,30,(-50,-14),(-54,2),(8,12),30,(31,foot(2,-36),foot(67)),loll=20),
        e(42.8,758,72,(-56,8),(-76,44),(-16,-12),12,(36,foot(-4,-24,4),foot(65)),loll=12),
        e(45.4,776,100,(-58,22),(-94,74),(-40,-36),1,(38.4,foot(-3,-8),foot(57,-8,4)),loll=-2),
        home(48,near=720)], blow='both', total=95, hits=[(31,34),(43,46),(65,69)], went=[(22,31,.70),(37,43,.14),(59,65,.14),(79,91,-.40)]),
    # The wrists cross high, a blade stands on each side of the lean face, and it is dead still. Nobody strikes it, and everything falls open at once, like a puppet whose
    # hand has let go.
    'utsushi.borrowedCounter': clip(BACK,[(0,IDLE,1),(3,GUARD,13),(16,GUARD,18),(20,CROUCH,6),(28,IDLE,1)], [1], 'none', [
        e(0),
        e(1.7,104,76,(-84,34),(-104,60),(-4,-10),2,(39.5,foot(-28),foot(27)),loll=0,chin=2,roll=180,off_roll=360),
        e(3.6,121,59,(-98,52),(-96,54),(26,20),-6,(39,foot(-28,-2),foot(27)),loll=0,chin=4,roll=180,off_roll=360),
        *hold(6,12,122,58,(-100,53),(-94,55),(28,22),-5,(38.6,foot(-28,-3),foot(27)),loll=0,chin=5,roll=180,off_roll=360),
        e(16.6,123,57,(-98,55),(-92,57),(28,22),-8,(39.2,foot(-28,-2),foot(27)),loll=0,chin=4,roll=180,off_roll=360),
        e(18.4,50,6,(-94,-4),(-84,0),(18,8),8,(38.6,foot(-28,-6),foot(27)),loll=12,chin=10,roll=360,off_roll=540),
        e(20.2,-58,-52,(-94,-74),(-86,-64),(-8,-12),20,(37,foot(-28,-12),foot(27)),loll=26,chin=20,roll=360,off_roll=540),
        e(23,-64,-58,(-96,-80),(-90,-72),(-12,-14),22,(36.6,foot(-28,-14),foot(27)),loll=30,chin=22,roll=360,off_roll=540),
        e(25.6,10,40,(-74,-14),(-96,16),(-32,-30),8,(38.5,foot(-28,-6),foot(27)),loll=10,chin=8,roll=360,off_roll=540),
        home(28,roll=360,off_roll=540)], enter=True, settle=True),
    # The answer. It gives way under his blow, takes both crescents back over the left shoulder with it, and gives it back twice at once, one high and one low.
    'utsushi.reflectedCut': clip(BACK,[(0,GUARD,18),(3,BACKHAND,14),(7,BACKHAND,17),(8,LUNGES,18),(16,LUNGES,20),(30,IDLE,1)], [5], 'slash', [
        e(0,122,58,(-100,53),(-94,55),(28,22),-5,(38.6,foot(-28,-3),foot(27)),loll=0,chin=5,roll=180,off_roll=360),
        e(1.6,148,100,(-54,90),(-60,98),(-20,-34),-17,(38.6,foot(-29,-6),foot(26,-18)),loll=10,chin=-6,roll=180,off_roll=360),
        e(3.2,164,144,(4,142),(-40,136),(-58,-74),-10,(35,foot(-29,-26),foot(26,-8)),loll=12,roll=360,off_roll=360),
        e(5,172,156,(12,156),(-50,146),(-68,-90),-2,(32,foot(-29,-34),foot(26)),loll=14,chin=2,roll=360,off_roll=360),
        e(6.6,176,162,(16,160),(-54,150),(-68,-94),2,(32.6,foot(-29,-36),foot(34,-8,4)),loll=10,chin=2,roll=360,off_roll=360),
        e(8,16,-10,(6,12),(-24,-22),(10,-6),20,(34,foot(-27,-44),foot(47)),loll=0,roll=360,off_roll=360),
        e(9.6,48,-44,(34,44),(-46,-46),(16,2),14,(33,foot(-27,-45),foot(47.5)),loll=0,chin=-2,roll=360,off_roll=360),
        e(12,54,-51,(40,50),(-52,-52),(17,4),12,(32.8,foot(-27,-45),foot(47.5)),loll=8,chin=-2,roll=360,off_roll=360),
        e(14.4,58,-54,(44,55),(-54,-55),(17,4),10,(33,foot(-27,-45),foot(47.5)),loll=16,chin=-4,roll=360,off_roll=360),
        e(16.6,55,-58,(38,52),(-57,-57),(14,2),12,(33.4,foot(-27,-44),foot(47.5)),loll=22,chin=-2,roll=360,off_roll=360),
        e(19,46,-34,(16,44),(-66,-30),(4,-6),8,(36,foot(-27,-38),foot(47)),loll=20,roll=360,off_roll=540),
        e(21.4,48,20,(-18,36),(-80,14),(-18,-22),4,(38,foot(-26,-26),foot(43,-8,4)),loll=10,roll=360,off_roll=540),
        e(24.2,56,74,(-42,32),(-92,56),(-38,-38),2,(38.8,foot(-25,-10),foot(37)),loll=0,roll=360,off_roll=540),
        e(27,63,104,(-53,29),(-99,80),(-47,-44),2,None,loll=-6,roll=360,off_roll=540),
        home(30,roll=360,off_roll=540)], total=60, hits=[(16,21)], went=[(9,16,.34),(40,54,-.24)], blow='both', enter=False),
    # The curtain call before the play. A deep bow with the right hand and the sleeve swept back behind it, both arms up like a conductor's, and with each downbeat a mask
    # rises: right hand, left hand, both. It holds the last beat with the whole house. Then the sleeve goes over the face and there is nobody behind it.
    'utsushi.masquerade': clip(BACK,[(0,IDLE,1),(4,CROUCH,6),(8,CROUCH,8),(11,CONDUCTS,38),(23,CONDUCTS,44),(29,CONDUCTS,46),(36,IDLE,8)], [1], 'none', [
        e(0),
        e(1.9,66,40,(-60,14),(-60,24),(4,16),-10,(45,foot(-26),foot(18,-8)),loll=0,chin=-10),
        e(3.8,176,-14,(-166,-176),(-50,-36),(26,34),46,(38,foot(-22),foot(33,12)),loll=6,chin=8),
        *hold(2,8,196,-30,(-176,-190),(-42,-50),(32,40),60,(36,foot(-22),foot(34,14)),loll=14,chin=4),
        e(9.6,170,30,(-206,-208),(-20,16),(50,58),22,(41,foot(-23,-8),foot(26,6)),loll=4,chin=0),
        e(11.4,114,72,(-246,-252),(58,76),(80,92),-10,(47.5,foot(-23,-20),foot(23,-18)),loll=0,chin=-12),
        e(13.3,134,66,(-196,-238),(62,80),(82,98),-4,(43,foot(-23),foot(23)),loll=22,chin=-4),
        e(15.4,112,66,(-250,-254),(60,78),(80,92),-12,(47,foot(-23,-18),foot(23,-18)),loll=6,chin=-14),
        e(17,112,66,(-250,-254),(60,78),(80,90),-12,(47,foot(-23,-18),foot(23,-18)),loll=0,chin=-14),
        e(19,112,46,(-248,-252),(10,58),(76,80),-4,(43,foot(-23),foot(23)),loll=4,chin=-4),
        e(20.8,114,68,(-248,-254),(62,80),(80,92),-12,(47,foot(-23,-18),foot(23,-18)),loll=8,chin=-14),
        e(22.8,140,40,(-192,-234),(4,52),(80,92),6,(39,foot(-23),foot(23)),loll=0,chin=10),
        e(24.6,108,72,(-252,-262),(66,86),(82,96),-18,(50.5,foot(-23,-38),foot(23,-38)),loll=0,chin=-10),
        *hold(3,29,106,74,(-254,-264),(68,88),(82,96),-20,(51,foot(-23,-42),foot(23,-42)),loll=0,chin=-12),
        e(30.6,44,60,(-288,-330),(-20,30),(50,50),-6,(44,foot(-23,-8),foot(22,-10)),loll=4,chin=-4),
        e(32.6,-74,-20,(-306,-412),(-90,-50),(24,20),8,(38,foot(-23,-20),foot(22)),loll=4,chin=12),
        e(36,-98,-60,(-302,-412),(-120,-100),(10,4),20,(30,foot(-23,-38),foot(22)),loll=4,chin=24,ground='body')], enter=True, settle=False),
    # Every mask is broken, and it looks round for them. Then the one it wears goes. It holds the halves together with both wrists, and they won't hold, and the knees go.
    # It kneels there under a broken smile, and after a long time the other face comes round and gets up.
    'utsushi.unmasked': clip(BACK,[(0,IDLE,1),(8,GUARD,13),(18,GUARD,18),(24,KNEELS,50),(41,KNEELS,58),(50,CROUCH,20),(62,IDLE,1)], [1], 'none', [
        plain(0),
        e(2.2,34,-12,(-104,-20),(-44,4),(54,60),-10,(43.5,foot(-26),foot(24,-10)),loll=10,chin=-8,**FACED,head_yaw=40),
        e(4.4,24,-30,(-120,-36),(-70,-10),(30,20),-4,(43,foot(-26),foot(24)),loll=16,chin=-6,**FACED,head_yaw=-26),
        e(6.6,124,50,(-60,74),(-52,70),(34,30),6,(41,foot(-26),foot(24)),loll=4,chin=6,**FACED,head_yaw=2),
        e(8.8,138,42,(-56,92),(-46,84),(30,24),10,(39,foot(-26,-2),foot(24)),loll=4,chin=8,**FACED),
        e(11,196,-4,(-110,-170),(-30,20),(46,48),-16,(42.5,foot(-26),foot(24,-20)),loll=12,chin=-8,crack=.35,**FACED),
        e(13.2,150,30,(-74,100),(-52,80),(28,20),12,(38,foot(-26,-6),foot(24)),loll=16,chin=10,crack=.55,**FACED),
        e(15.4,142,38,(-58,90),(-46,84),(32,28),-3,(39.5,foot(-26,-4),foot(24,-10)),loll=6,chin=0,crack=.75,**FACED),
        e(17.6,140,40,(-66,84),(-54,78),(28,22),15,(37,foot(-26,-10),foot(24)),loll=16,chin=14,crack=.9,**FACED),
        e(19.8,24,-14,(-84,0),(-72,10),(28,24),20,(34.5,foot(-26,-24),foot(24)),loll=14,chin=16,crack=1,**FACED),
        e(22,-36,-36,(-86,-50),(-78,-42),(30,26),30,(30,foot(-25,-40),foot(24)),loll=10,chin=22,crack=1,**FACED,ground='body'),
        e(24.2,-48,-40,(-90,-72),(-82,-62),(32,28),38,(28,foot(-24,-48),foot(24)),loll=6,chin=30,crack=1,**FACED,ground='body'),
        e(26.4,-44,-37,(-87,-66),(-79,-57),(32,30),28,(28.6,foot(-24,-47),foot(24)),loll=14,chin=22,crack=1,**FACED,ground='body'),
        e(28.6,-47,-40,(-89,-70),(-81,-61),(32,30),35,(28,foot(-24,-48),foot(24)),loll=18,chin=29,crack=1,**FACED,ground='body'),
        e(30.8,-47,-40,(-89,-71),(-81,-62),(32,30),37,(28,foot(-24,-48),foot(24)),loll=20,chin=32,crack=1,**FACED,ground='body'),
        e(33,-44,-37,(-87,-66),(-79,-57),(32,31),29,(28.6,foot(-24,-47),foot(24)),loll=20,chin=27,crack=1,**FACED,ground='body'),
        e(35.2,-46,-39,(-88,-69),(-80,-60),(32,30),33,(28.2,foot(-24,-48),foot(24)),loll=21,chin=31,crack=1,**FACED,ground='body'),
        e(37.4,-48,-41,(-90,-72),(-82,-63),(32,30),38,(28,foot(-24,-48),foot(24)),loll=22,chin=35,crack=1,**FACED,ground='body'),
        e(39.6,-47,-40,(-89,-71),(-81,-62),(32,30),37,(28,foot(-24,-48),foot(24)),loll=23,chin=36,crack=1,**FACED,ground='body'),
        e(41.8,-44,-37,(-87,-67),(-79,-58),(32,31),31,(28.5,foot(-24,-47),foot(24)),loll=24,chin=33,crack=1,**FACED,ground='body'),
        e(44,-46,-40,(-89,-70),(-81,-61),(32,30),35,(28.1,foot(-24,-48),foot(24)),loll=25,chin=36,crack=1,**FACED,ground='body'),
        e(46.2,-49,-42,(-91,-73),(-83,-64),(31,28),39,(28,foot(-24,-48),foot(24)),loll=24,chin=39,crack=1,**FACED,ground='body'),
        e(48,-48,-41,(-90,-72),(-82,-63),(30,26),38,(28,foot(-24,-48),foot(24)),loll=16,chin=36,face=20,crack=1,ground='body'),
        e(50,-44,-34,(-88,-64),(-83,-54),(22,16),34,(28.4,foot(-24,-47),foot(24)),loll=8,chin=26,face=96,crack=1,ground='body'),
        e(52,-34,-16,(-84,-46),(-87,-34),(8,0),26,(30,foot(-24,-44),foot(25)),loll=0,chin=12,face=160,crack=.7,ground='body'),
        e(54.2,-6,24,(-78,-22),(-93,0),(-14,-20),16,(32.5,foot(-25,-38),foot(26)),loll=-2,chin=2,crack=.35,ground='body'),
        e(56.6,30,68,(-68,4),(-98,44),(-32,-36),8,(36,foot(-27,-20),foot(27)),loll=-4,crack=.1),
        e(59.2,56,102,(-59,21),(-100,76),(-45,-44),3,(38.6,foot(-28,-4),foot(28)),loll=-6),
        home(62)], enter=False, settle=True),
    # The strings are cut and it hangs by the last one. In three jerks the smile is turned away and the lean face comes round, and the eyes open. Then the body is thrown
    # round under it in one, and stands there the wrong way about.
    'utsushi.faceTurned': clip(BACK,[(0,IDLE,1),(4,HANGS,20),(18,HANGS,40),(22,IDLE,8),(24,IDLE,6),(29,IDLE,1),(46,IDLE,12)], [1], 'none', [
        plain(0,yaw=360),
        e(2,-30,-70,(-100,-78),(-86,-74),(46,38),14,(40,foot(-25,-6),foot(23)),loll=0,chin=18,**FACED,yaw=360),
        e(4,-80,-86,(-94,-90),(-88,-88),(40,32),32,(35.5,foot(-24,-26),foot(21,-4)),loll=12,chin=34,**FACED,yaw=360),
        e(6,-86,-84,(-92,-94),(-90,-92),(40,30),36,(34.5,foot(-24,-30),foot(21,-6)),loll=20,chin=40,**FACED,yaw=360),
        e(8,-82,-86,(-94,-90),(-88,-90),(42,32),34,(35,foot(-24,-28),foot(21,-6)),loll=26,chin=38,**FACED,yaw=360),
        e(10,-88,-80,(-88,-96),(-92,-86),(42,28),28,(36,foot(-24,-26),foot(21,-8)),loll=4,chin=24,face=62,yaw=360),
        e(12,-84,-84,(-92,-92),(-90,-90),(42,28),29,(35.8,foot(-24,-26),foot(21,-8)),loll=0,chin=28,face=60,yaw=360),
        e(14,-80,-90,(-98,-86),(-86,-96),(44,20),18,(39,foot(-24,-22),foot(21,-10)),loll=20,chin=10,face=123,yaw=360),
        e(16,-84,-86,(-94,-90),(-88,-92),(44,20),19,(38.7,foot(-24,-22),foot(21,-10)),loll=24,chin=14,face=120,yaw=360),
        e(18,-92,-80,(-86,-98),(-94,-84),(48,8),4,(43,foot(-24,-22),foot(21,-18)),loll=2,chin=-6,face=183,yaw=360),
        e(20,-88,-84,(-88,-94),(-92,-88),(54,0),-6,(46,foot(-24,-32),foot(21,-32)),loll=0,chin=-4,yaw=360),
        *hold(2,24,-86,-86,(-90,-92),(-90,-90),(58,-6),-10,(47.5,foot(-24,-38),foot(21,-38)),loll=0,chin=0,yaw=360),
        e(29,58,122,(-36,40),(-96,86),(-44,-36),12,(32.5,foot(-33,-32),foot(33)),loll=0,chin=4),
        e(31,66,124,(-50,34),(-104,94),(-38,-38),14,(31.5,foot(-33,-33),foot(33)),loll=2,chin=6),
        e(33,58,108,(-60,24),(-96,80),(-54,-52),-2,(38,foot(-30,-8),foot(30)),loll=0,chin=0),
        e(35,62,116,(-52,32),(-102,88),(-49,-45),-4,(40.4,foot(-28),foot(28)),loll=-3),
        e(37,63,116,(-52,31),(-102,88),(-49,-45),-4,(41,foot(-28),foot(28)),loll=-4),
        e(39,62,115,(-53,31),(-101,88),(-49,-45),-3,(40.9,foot(-28),foot(28)),loll=-4),
        e(41,63,115,(-55,29),(-101,86),(-50,-46),-1,(40.3,foot(-28),foot(28)),loll=-5),
        e(43,64,114,(-56,28),(-100,86),(-50,-46),1,(39.7,foot(-28),foot(28)),loll=-6),
        home(46)], enter=False, settle=True),
}
