"""Phase 3, Lightning Ascendant, and the phase shifts (SAN-207): the same swordsman beyond his limits. The plan of every move is docs/raikon-sprite-moves.md.
Fields: moves.py and the first lines of raikon_parts.py.

Here every exposure is a row, and clip() turns the rows into those fields. A row is e(time, blade, yaw, ...):
  time    on the splice, 30 a second, in the time of the fight. The same time again holds the pose, and a hold breathes: a part of the way in, out and
          back. So the row before a hold sets how deep the breath is
  open    how far hips and chest are turned to the camera
  spine   how far he is bowed. Below 0 he leans back. neck the same for his head, in a clip with head='free'
  arm     his sword arm, off the other one: (upper arm, forearm[, weight]) in degrees. None is the take's own, and IDLE that of his stance
  legs    (height of his hips, near foot, far foot), each foot(ahead of his hips, lean, off the deck). None is the take's own
  aims    {bone: angle} for a leg that is not standing on anything
Any other name is a clip field of that exposure.
A cast without a blow (kind 'none') leaves his stance and comes back to it only if it says so: enter, settle.
"""
from characters.raikon_states import BLADE, CARRY, TURN
from characters.raikon_storm import aim, foot, footing

HIS = 'Pro Melee Axe Pack/standing idle'
S = 'raikon:Great Sword Slash'
S2 = 'raikon:Great Sword Slash(2)'
S4 = 'raikon:Great Sword Slash(4)'
CAST = 'raikon:Great Sword Casting'
LEAP = 'raikon:Great Sword Jump Attack'
POWER = 'raikon:Great Sword Power Up'
SLIDE = 'raikon:Great Sword Slide Attack'
R_ELBOW = 'raikon:Elbow Punching'
FLYING_KNEE = 'raikon:Flying Knee Punch Combo'
FLYING_KICK = 'raikon:Flying Shoulder Throw'
DASH = 'raikon:Punch To Elbow Combo'
CROSS = 'raikon:Punching'

IDLE = tuple(CARRY[bone][0] for bone in ('RightArm','RightForeArm'))
STANCE = (44,foot(-26),foot(27))
LUNGE = (36,foot(-36,-38),foot(33))
KNEEL = (32,foot(-14,-42),foot(23))
AT_SCABBARD = (-20,-120)
OUT_BEHIND = (-148,-168)
KICKING = dict(LeftUpLeg=-29,LeftLeg=-54,LeftFoot=20,RightUpLeg=-88,RightLeg=-152,RightFoot=-172)     # foot first out of the air, the other leg trailing
FLYING = dict(RightUpLeg=-104,RightLeg=-168,RightFoot=-176,LeftUpLeg=-6,LeftLeg=-112,LeftFoot=-70)      # in the air with the front knee up
ELBOW = ('RightForeArm',0)
PLAIN = dict(ground='foot', hands='right', left='fist', carry='hand', slide=0, limbs=None)      # what a row has that doesn't say


def e(time, blade, yaw=0, open=(50,43), spine=0, neck=0, arm=None, off=None, legs=None, aims=None, **more):
    return dict(time=time, blade=blade, yaw=yaw, open=open, spine=spine, neck=neck, arm=arm, off=off, legs=legs, aims=aims or {}, more=more)


def stand(time, yaw=TURN, blade=BLADE, arm=IDLE, **more):
    """His stance: where a clip leaves from and settles."""
    return e(time,blade,yaw,(50,43),-6,arm=arm,legs=STANCE,**more)


def clip(source, strikes, kind, rows, **fields):
    column = lambda name: [r[name] for r in rows]
    point = {}
    for side,name in (('Right','arm'),('Left','off')):
        if any(column(name)):
            point.update(aim(side,*column(name)))
    if any(column('legs')):
        point.update(footing(*column('legs')))
    for i,row in enumerate(rows):
        for bone,angle in row['aims'].items():
            angles, on = point.setdefault(bone,([angle]*len(rows),[0]*len(rows)))
            angles[i], on[i] = angle, 1
    spec = dict(source=source, frames=column('time'), strikes=strikes, kind=kind, blade=column('blade'), weapon_yaw=column('yaw'), breathe=True,
                stance_yaw=[r['open'][0] for r in rows], chest_yaw=[r['open'][1] for r in rows], bend=dict(Spine=column('spine')),
                point={bone:v for bone,v in point.items() if any(v[1])})
    if any(column('neck')):
        spec['bend']['Neck'] = column('neck')
    for name in {name for r in rows for name in r['more']}:
        spec[name] = [r['more'].get(name,PLAIN.get(name)) for r in rows]
    spec.setdefault('hands','right')
    return {**dict(stance='storm',wind='gale'), **spec, **fields}


CLIPS = {
    # The sword goes home, and with each flash of his eyes he drops lower over it. Then it is out at the shins, on one knee, and he is through.
    'raikon.blinkFlurry': clip([(0,HIS,1),(16,HIS,5),(17,S4,17),(23,S4,20),(25,S4,21)], [8], 'low', [
        stand(0,180+TURN,180-BLADE),
        e(2,84,200,(46,38),0,arm=(-6,22),legs=(41,foot(-28),foot(28))),
        e(4,-8,250,(40,28),10,arm=(-10,-50),legs=(36.5,foot(-31,-10),foot(30))),
        e(6.5,-8,250,(36,18),18,arm=(-20,-110),legs=(33,foot(-32,-22),foot(31)),carry='back',hands='draw'),
        e(8.5,-8,250,(35,16),19,arm=AT_SCABBARD,legs=(32.5,foot(-32,-24),foot(31)),carry='back',hands='draw'),
        e(10.5,-8,250,(34,14),20,arm=AT_SCABBARD,legs=(32,foot(-32,-24),foot(31)),carry='back',hands='draw',ground='body'),
        e(12.5,-8,250,(33,12),24,arm=AT_SCABBARD,legs=(28.5,foot(-32,-36),foot(30)),carry='back',hands='draw',ground='body'),
        e(15,-8,250,(18,2),26,arm=(-10,-60),legs=(28.5,foot(-37,-46),foot(28)),carry='back',hands='draw',ground='body'),
        e(17,-3,364,(-20,-34),22,arm=(-42,-16),legs=(27.5,foot(-39,-44),foot(33)),slide=2),
        e(23,7,355,(-28,-42),16,arm=(-38,-14),legs=(28.5,foot(-39,-42),foot(34,4)),slide=2),
        e(25,14,350,(-30,-44),13,arm=(-36,-8),legs=(30,foot(-38,-36),foot(33,6)),slide=1)], settle=False),
    # He has turned on his heel with the sword still out behind him, and goes back through at the height of the chest, one arm at full length.
    'raikon.blinkFlurry2': clip([(0,S2,20),(2,S2,24),(7,S2,26)], [1], 'spin', [
        e(0,3,186,(56,64),2,arm=OUT_BEHIND,off=(-30,-10),legs=(37,foot(-19),foot(33,10))),
        e(2,0,8,(-22,-32),15,arm=(-18,-4),off=(-168,-160),legs=(37.5,foot(-34,-40),foot(32)),slide=6),
        e(5.8,9,-6,(-28,-40),15,arm=(-14,2),off=(-168,-160),legs=(37,foot(-35,-38),foot(34,4)),slide=7),
        e(7,13,-9,(-26,-36),15,arm=(-18,0),off=(-160,-140),legs=(35,foot(-30,-28),foot(32,6)),slide=5)], enter=False, settle=False),
    # Off both feet with the sword coming over from behind, folded back in the air, and down behind it. It is stuck. He hangs on it, gets his breath, and
    # needs two pulls to have it out.
    'raikon.blinkFlurry3': clip([(0,FLYING_KNEE,17),(3,FLYING_KNEE,20),(7,FLYING_KNEE,28),(9,FLYING_KNEE,36),(10,FLYING_KNEE,46),(12,FLYING_KNEE,49),(14,SLIDE,33),(22,SLIDE,35),(28,HIS,1)], [6], 'slash', [
        e(0,168,0,(44,50),20,arm=(-140,-164),off=(-60,-20),legs=(33,foot(-20,-28),foot(25)),ground='body'),
        e(1.7,122,0,(20,24),-4,arm=(44,84),legs=(50,foot(-12,-48),foot(9,-40)),hands='both'),
        e(3.5,140,0,(12,16),-10,arm=(84,124),hands='both',ground='body'),
        e(5.2,150,0,(12,18),-14,arm=(88,130),hands='both',ground='body'),
        e(7,158,0,(10,18),-16,arm=(90,134),hands='both',ground='body'),
        e(8.5,128,0,(0,4),2,arm=(74,100),hands='both',ground='body'),
        e(10,-36,10,(-20,-26),24,arm=(-20,-26),hands='both',ground='body'),
        e(11.7,-56,16,(-10,-16),28,arm=(-42,-36),legs=(32,foot(-18,-44),foot(26)),hands='both'),
        e(13.5,-74,10,(16,14),28,arm=(-36,-6),legs=(28.5,foot(-18,-48),foot(25)),hands='both'),
        e(16,-76,4,(28,26),8,arm=(-32,2),legs=(34,foot(-16,-42),foot(24)),hands='both'),
        *[e(18.5,-77,0,(32,30),24,arm=(-34,0),legs=(31,foot(-16,-44),foot(24)),hands='both')]*9,
        e(21.5,-68,0,(36,32),2,arm=(-24,16),legs=(38,foot(-23,-28),foot(26)),hands='both'),
        e(25.5,-6,4,(42,36),0,arm=(-70,-20),legs=(42.5,foot(-26,-8),foot(27)),hands='both'),
        stand(28)], enter=False),
    # He calls the bolts down with his whole body: one arm to the sky and the open hand on his man, then the fist and the blade torn down together, and at once
    # up again for the next. Out of the second he runs, and flies at him foot first. The third he calls with both hands and brings to the deck himself.
    'raikon.heavensVerdict': clip([(0,CAST,8),(4.5,CAST,16),(10,CAST,26),(21.5,CAST,40),(24,FLYING_KICK,12),(26,FLYING_KICK,14),(28.5,FLYING_KICK,18),(30.5,FLYING_KICK,22),(32.5,FLYING_KICK,25),(37,FLYING_KICK,31),
            (41,CAST,18),(46,CAST,30),(48,CAST,66),(50,CAST,69),(53,CAST,112),(56,CAST,120),(60,CAST,133)], [20], 'kick', [
        stand(0),
        e(2.2,-24,4,(40,30),14,arm=(-84,-52),off=(-70,-30),legs=(37.5,foot(-28),foot(28))),
        e(4.5,88,0,(30,44),-8,arm=(74,88),off=(-20,-6),legs=(49,foot(-16,-20),foot(17)),left='open'),
        *[e(10,97,0,(28,50),-14,arm=(114,92),off=(0,8),legs=(51,foot(-14,-30),foot(15)),left='open')]*6,
        e(12,62,0,(30,20),24,arm=(6,60),off=(-70,40),legs=(39,foot(-27),foot(27))),
        e(14,34,0,(32,18),30,arm=(-44,24),off=(-90,20),legs=(37,foot(-28),foot(28))),
        e(16,92,0,(28,46),-10,arm=(80,92),off=(-14,-2),legs=(49.5,foot(-15,-24),foot(16)),left='open'),
        *[e(21.5,99,0,(28,52),-16,arm=(116,93),off=(4,12),legs=(51,foot(-14,-32),foot(15)),left='open')]*4,
        e(24,150,0,(20,10),14,arm=(20,70),off=(-60,30),legs=(41,foot(-31,-36),foot(24))),
        e(26,172,0,(14,20),18,arm=(-148,-160),off=(-40,20),legs=(38,foot(-36,-56),foot(23,0,3))),
        e(28.5,178,0,(10,14),10,arm=(-152,-168),off=(-30,24),legs=(47,foot(-22,-58),foot(12)),aims=dict(LeftUpLeg=4,LeftLeg=-96,LeftFoot=-46)),
        e(30.5,182,0,(16,24),-8,arm=(-154,-172),off=(-20,30),aims=dict(LeftUpLeg=26,LeftLeg=-58,LeftFoot=0,RightUpLeg=-62,RightLeg=-156,RightFoot=-172),ground='body'),
        e(32.5,184,0,(28,40),-24,arm=(-156,-174),off=(-34,26),aims=KICKING,ground='body'),
        e(37,184,0,(28,40),-22,arm=(-154,-172),off=(-34,20),aims=KICKING,ground='body'),
        e(39,156,0,(30,26),18,arm=(-130,-190),off=(-40,-10),legs=(33.5,foot(-26,-36),foot(29))),
        e(41,112,0,(28,24),0,arm=(40,84),legs=(45,foot(-20,-20),foot(22)),hands='both'),
        e(43.5,101,0,(20,30),-16,arm=(86,100),legs=(51,foot(-14,-34),foot(15,-8)),hands='both'),
        e(46,112,0,(16,18),-8,arm=(80,116),legs=(47,foot(-18,-30),foot(22)),hands='both'),
        e(48,-40,18,(-16,-22),26,arm=(-34,-28),legs=(32.5,foot(-18,-44),foot(27)),hands='both',ground='body'),
        e(50,-50,18,(-14,-20),16,arm=(-44,-36),legs=(30.5,foot(-17,-46),foot(26)),hands='both',ground='body'),
        e(53,-44,14,(-2,-6),12,arm=(-52,-36),legs=(34,foot(-19,-40),foot(26)),hands='both',ground='body'),
        e(56,-6,8,(24,20),6,arm=(-84,-34),legs=(40.5,foot(-24,-18),foot(27)),hands='both'),
        stand(60)], limb='foot'),
    # Five blows that follow each other like steps: the elbow, the foot at the knee, the same foot up under the chin, the sword level in the air, and all
    # of him down behind it.
    'raikon.ascendantRush': clip([(0,R_ELBOW,5),(8,R_ELBOW,12),(10.5,R_ELBOW,19),(11.5,R_ELBOW,21),(13,HIS,3),(21,HIS,6),
            (22.5,S2,19),(24,S2,24),(26.5,S2,24.5),(28.5,LEAP,27),(29.8,LEAP,31),(31,LEAP,34),(32.7,LEAP,36),(35,LEAP,37),(47,HIS,1)], [4,7,10,13,17], 'kick', [
        stand(0,180+TURN,180-BLADE,limbs=ELBOW),
        e(2.5,60,182,(58,60),0,arm=(-126,-70),off=(-50,0),legs=(41.5,foot(-25),foot(25)),limbs=ELBOW),
        e(5,22,180,(64,72),-5,arm=(-150,14),off=(-36,6),legs=(38.5,foot(-22),foot(20,-14)),limbs=ELBOW),
        e(8,16,180,(66,76),-8,arm=(-156,20),off=(-30,10),legs=(37,foot(-21),foot(18,-20)),limbs=ELBOW),
        e(10.5,20,180,(-6,-20),14,arm=(6,150),off=(-150,-120),legs=(38,foot(-33,-36),foot(32)),limbs=ELBOW),
        e(11.5,20,180,(-10,-26),16,arm=(10,154),off=(-152,-124),legs=(37.5,foot(-34,-38),foot(33)),limbs=ELBOW),
        e(13,18,180,(34,42),2,arm=(-150,-164),off=(-40,20),legs=(42.5,foot(18,-14,11),foot(-1)),limbs='foot'),
        e(15,14,180,(10,20),-12,arm=OUT_BEHIND,off=(-30,30),legs=(39.5,foot(41,24,8),foot(-3)),limbs='foot'),
        e(16.3,12,180,(8,18),-14,arm=OUT_BEHIND,off=(-34,30),legs=(38.5,foot(42,26,9),foot(-3)),limbs='foot'),
        e(18,8,180,(14,24),-6,arm=(-146,-160),off=(-50,10),legs=(46,foot(20,-20,24),foot(-3)),limbs='foot'),
        e(19.5,-4,180,(20,30),-18,arm=(-140,-150),off=(-90,-20),legs=(43,foot(2),foot(-3)),aims=dict(RightUpLeg=17,RightLeg=17,RightFoot=74),limbs='foot'),
        e(21,-8,180,(22,32),-22,arm=(-138,-146),off=(-96,-26),legs=(46.5,foot(2),foot(-4,-14)),aims=dict(RightUpLeg=24,RightLeg=24,RightFoot=82),limbs='foot'),
        e(22.5,4,184,(30,38),2,arm=(-144,-160),off=(-30,0),legs=(50,foot(12,-30,18),foot(-11,-62)),ground='body'),
        e(24,4,6,(-14,-24),12,arm=(-6,4),off=(-164,-150),aims=FLYING,ground='body',slide=6),
        e(26.5,0,-4,(-18,-28),10,arm=(-8,2),off=(-160,-146),aims=FLYING,ground='body',slide=6),
        e(28.5,96,0,(8,12),-12,arm=(70,104),hands='both',ground='body'),
        e(29.8,138,0,(12,18),-16,arm=(88,128),hands='both',ground='body'),
        e(31,-34,18,(-30,-38),24,arm=(-26,-22),legs=(36,foot(-33,-40),foot(33)),hands='both'),
        e(32.7,-46,24,(-36,-42),28,arm=(-40,-32),legs=(33.5,foot(-33,-42),foot(33)),hands='both'),
                *[e(37.5,-46,22,(-30,-36),25,arm=(-46,-38),legs=(33.5,foot(-32,-40),foot(33)),hands='both')]*8,
        e(43,-4,12,(10,6),8,arm=(-94,-40),legs=(41.5,foot(-27,-12),foot(28)),hands='both'),
        stand(47)]),
    # He leaves himself standing there and is gone, low and long. On the far side he skids round on the back foot, sword already up, and cuts.
    'raikon.afterimageFeint': clip([(0,HIS,1),(2,DASH,20),(4,DASH,24),(6,DASH,30),(9,DASH,33),(11,DASH,35),(20,DASH,58),(25,HIS,1)], [5], 'slash', [
        stand(0),
        e(2.2,150,0,(26,30),24,arm=(-140,-190),off=(-50,-10)),
        e(4.4,178,0,(14,16),28,arm=OUT_BEHIND,off=(-60,-20)),
        e(7.2,140,0,(50,58),-4,arm=(-240,-232),off=(-30,-10),legs=(37.5,foot(-17),foot(33,14))),
        e(9.2,148,0,(44,60),-10,arm=(-244,-214),off=(-8,4),legs=(36.5,foot(-18),foot(30,8)),left='open'),
        e(11,-18,8,(-18,-28),18,arm=(-376,-370),off=(-160,-140),legs=(36,foot(-36,-38),foot(33)),slide=3),
        e(12.4,-34,0,(-24,-36),22,arm=(-394,-388),off=(-166,-150),legs=(34.5,foot(-37,-42),foot(34)),slide=4),
        e(14.6,-40,-4,(-24,-36),22,arm=(-402,-394),off=(-160,-140),legs=(34,foot(-36,-40),foot(34)),slide=3),
        e(17.4,-34,-2,(-14,-24),16,arm=(-412,-396),off=(-140,-110),legs=(36,foot(-34,-34),foot(32)),slide=1),
        e(20.5,4,2,(20,16),6,arm=(-450,-404),off=(-90,-60),legs=(40.5,foot(-29,-18),foot(29))),
        stand(25,arm=(IDLE[0]-360,IDLE[1]-360))]),
    # The hilt goes up, point down, and all of him comes down with it. When the spears stand he tears it out and coils, and from there crosses the ring twice:
    # one arm level, then turned about and with both hands from over the shoulder.
    'raikon.tempestCage': clip([(0,POWER,3),(5,POWER,14),(7.5,SLIDE,22),(14.5,SLIDE,30),(17,HIS,4),(20,HIS,5),(22,CROSS,14),(25.5,CROSS,16),(27,CROSS,14),(33,CROSS,18),(50,HIS,1)], [9,13], 'spin', [
        stand(0),
        e(2.5,-46,2,(34,34),-2,arm=(20,56),legs=(47,foot(-22),foot(24)),hands='both'),
        e(5,-90,0,(26,30),-14,arm=(62,84),legs=(51.5,foot(-14,-36),foot(16,-16)),hands='both'),
        e(7.5,-90,184,(28,24),42,arm=(-14,4),legs=(30,foot(-17,-46),foot(25)),hands='both'),
        e(9.7,-90,184,(28,24),38,arm=(-17,7),legs=(28.5,foot(-17,-48),foot(25)),hands='both'),
        e(12,-90,184,(30,26),22,arm=(-14,4),legs=(31,foot(-17,-45),foot(25)),hands='both'),
        e(14.5,-88,184,(38,40),-8,arm=(-8,22),legs=(41,foot(-23,-20),foot(25)),hands='both'),
        e(17,-44,184,(50,58),6,arm=(-112,-110),off=(-60,-10),legs=(39,foot(-25,-14),foot(26))),
        e(20,-4,184,(56,64),18,arm=(-146,-166),off=(-50,-6),legs=(33.5,foot(-28,-34),foot(28))),
        e(22,8,8,(-20,-32),16,arm=(-10,2),off=(-166,-154),legs=(36.5,foot(-36,-40),foot(34)),slide=6),
        e(23.5,12,0,(-26,-38),16,arm=(-8,4),off=(-170,-158),legs=(36,foot(-37,-42),foot(35)),slide=6),
        e(25.5,40,-4,(-6,-14),4,arm=(-20,30),off=(-120,-90),legs=(37,foot(-26,-20),foot(35,12)),slide=2),
        e(27,136,0,(16,26),-8,arm=(60,112),legs=(36,foot(-22,-14),foot(30,4)),hands='both'),
        e(29,12,10,(-6,10),18,arm=(-16,4),legs=(35.5,foot(-36,-40),foot(34)),hands='both'),
        e(30.5,4,4,(-14,6),21,arm=(-19,0),legs=(34,foot(-37,-42),foot(35)),hands='both'),
        e(32.5,-7,2,(-18,4),23,arm=(-23,-6),legs=(32.5,foot(-37,-44),foot(35)),hands='both'),
        *[e(36,-31,4,(-18,2),21,arm=(-41,-31),legs=(34,foot(-36,-41),foot(34)),hands='both')]*7,
        e(41,-2,8,(10,8),7,arm=(-84,-36),legs=(40.5,foot(-29,-18),foot(29)),hands='both'),
        e(46,26,8,(36,30),0,arm=(-110,-46),legs=(43,foot(-27,-6),foot(28))),
        stand(50)]),
    # He sinks with the blade before his eyes and goes straight up after it. What comes back is the point first, and he rides it into the deck. He is bent
    # over it when the storm he left up there goes out through him.
    'raikon.zenithGuillotine': clip([(0,HIS,1),(7,HIS,3),(10,LEAP,24),(11,HIS,4),(40,HIS,1)], [9], 'slash', [
        stand(0),
        e(2.3,92,0,(32,26),20,arm=(-52,30),legs=(31,foot(-25,-34),foot(25)),hands='both',ground='body'),
        e(4.5,92,0,(24,26),-10,arm=(84,92),legs=(52,foot(-7,-60),foot(5,-62)),hands='both'),
        *[e(6.5,90,0,(22,24),-6,arm=(88,91),legs=(52,foot(-10,-76),foot(-4,-78)),hands='both',ground='body')]*5,
        e(10,-86,0,(26,18),40,arm=(-26,-40),hands='both',ground='natural',aims=dict(RightUpLeg=-112,RightLeg=-196,RightFoot=-196,LeftUpLeg=-84,LeftLeg=-176,LeftFoot=-176)),
        e(11,-42,16,(-8,-16),26,arm=(-32,-26),legs=(32,foot(-18,-44),foot(27)),hands='both',ground='body'),
        e(12.4,-54,22,(-14,-22),32,arm=(-46,-38),legs=(29.5,foot(-17,-46),foot(26)),hands='both',ground='body'),
        e(14.5,-56,22,(-12,-20),35,arm=(-50,-38),legs=(28.5,foot(-17,-48),foot(26)),hands='both',ground='body'),
        e(17,-56,20,(-10,-16),33,arm=(-50,-38),legs=(29,foot(-17,-47),foot(26)),hands='both',ground='body'),
        e(19.5,-66,12,(24,38),-14,arm=(-46,-14),off=(-40,-10),legs=(40.5,foot(-21,-26),foot(25)),hands='both'),
        *[e(23.5,-57,13,(16,20),16,arm=(-52,-26),legs=(34,foot(-20,-41),foot(25)),hands='both')]*9,
        e(30,-26,12,(28,24),8,arm=(-74,-32),legs=(39.5,foot(-24,-22),foot(26)),hands='both'),
        e(35,12,10,(42,36),0,arm=(-102,-42),legs=(43,foot(-26,-8),foot(27))),
        stand(40)]),
    # He draws himself up and stands there, the sword hanging behind him, quite still. One of the two who stand there falls forward and is gone, and comes out
    # behind his man already turning into the cut.
    'raikon.mirageSeverance': clip([(0,HIS,1),(14,HIS,4),(18,CROSS,12),(19.5,CROSS,14),(25,CROSS,20),(33,HIS,1)], [10], 'slash', [
        stand(0,180+TURN,180-BLADE),
        e(2.5,40,184,(48,44),2,arm=(-122,-90),off=(-84,-70),legs=(49,foot(-15,-14),foot(14)),left='loose'),
        *[e(5,-38,181,(46,40),-4,arm=(-108,-104),off=(-94,-90),legs=(53.8,foot(-6),foot(6)),left='loose')]*6,
        e(7.4,-10,181,(26,24),30,arm=(-136,-160),off=(-60,-20),legs=(36,foot(-34,-48),foot(26))),
        e(12,-6,184,(60,72),14,arm=OUT_BEHIND,off=(-30,-4),legs=(34.5,foot(-21,-22),foot(30))),
        e(18,-14,8,(-16,-28),18,arm=(-16,-10),off=(-162,-146),legs=(35.5,foot(-36,-38),foot(33)),slide=4),
        e(19.5,-32,-4,(-26,-38),22,arm=(-36,-30),off=(-168,-152),legs=(34,foot(-37,-42),foot(34)),slide=4),
        *[e(22,-38,-6,(-26,-38),22,arm=(-42,-36),off=(-164,-146),legs=(33.5,foot(-37,-42),foot(34)),slide=2)]*5,
        e(28,-4,2,(12,6),9,arm=(-76,-38),off=(-104,-80),legs=(39,foot(-30,-24),foot(30))),
        stand(33)]),
    # The blade to the sky with both hands, and then all of it pointed along the floor. He leans on that line until the last bolt has walked down it.
    'raikon.thunderProcession': clip([(0,CAST,8),(4,CAST,16),(6.5,CAST,26),(10,CAST,34),(12.5,CROSS,13),(16,CROSS,16),(28,CROSS,17),(35,HIS,1)], [6], 'none', [
        stand(0),
        e(2,-10,4,(40,30),14,arm=(-86,-44),legs=(38,foot(-28),foot(28)),hands='both'),
        e(4,90,0,(26,28),-8,arm=(74,90),legs=(49,foot(-16,-20),foot(17)),hands='both'),
        *[e(6.5,99,0,(22,30),-15,arm=(110,90),legs=(50.5,foot(-14,-30),foot(16)),hands='both')]*2,
        e(10,124,0,(20,28),-20,arm=(92,118),legs=(46,foot(-20,-16),foot(24,10)),hands='both'),
        e(12.5,-8,8,(-14,-24),16,arm=(-14,-8),legs=(37,foot(-34,-36),foot(32)),hands='both',slide=4),
        e(14.5,-13,2,(-20,-30),22,arm=(-20,-14),legs=(34.5,foot(-37,-42),foot(34)),hands='both',slide=5),
        *[e(26,-11,2,(-16,-26),15,arm=(-16,-9),legs=(36,foot(-36,-39),foot(33)),hands='both',slide=5)]*15,
        e(29,22,8,(36,32),-1,arm=(-104,-44),legs=(43,foot(-27,-8),foot(28)),hands='both'),
        e(32,31,8,(44,38),-4,arm=(-115,-49),legs=(43.6,foot(-26,-3),foot(27))),
        stand(35)], enter=True, settle=True, cloth_hold=(8,20), wind=[1.]*6+[.76,.58]+[1.25]*15+[1.]*3),
    # The point into the deck with both fists, and he leans on it until the cloud is there. Then he tears it out and holds it up to the bolt. It drives him into
    # his knees, and he straightens under it, the storm in the steel and in his hair.
    'raikon.stormKindling': clip([(0,POWER,4),(4,POWER,14),(10.5,POWER,30),(14.7,POWER,58),(27.5,POWER,64),(34,POWER,98)], [2], 'none', [
        stand(0),
        e(2,-52,2,(38,36),-4,arm=(14,46),legs=(47.5,foot(-22),foot(24)),hands='both'),
        e(4,-88,0,(34,28),18,arm=(-6,6),legs=(35,foot(-26,-26),foot(27)),hands='both'),
        e(6.2,-88,0,(34,28),25,arm=(-14,2),legs=(32.5,foot(-27,-32),foot(27)),hands='both',ground='body'),
        e(8.4,-88,0,(34,28),22,arm=(-10,4),legs=(33.5,foot(-27,-30),foot(27)),hands='both',ground='body'),
        e(10.5,-88,0,(34,30),14,arm=(-6,8),legs=(36,foot(-26,-22),foot(27)),hands='both'),
        e(12.7,24,0,(32,36),0,arm=(30,54),off=(-70,-30),legs=(45,foot(-23,-12),foot(25))),
        e(14.7,94,0,(30,48),-13,arm=(98,97),off=(-120,-96),legs=(51,foot(-14,-28),foot(16))),
        e(16.8,100,0,(34,44),2,arm=(74,112),off=(-100,-40),legs=(38,foot(-27),foot(28))),
        *[e(27.5,94,0,(40,58),-18,arm=(100,98),off=(-134,-120),legs=(48,foot(-24),foot(25)))]*9,
        e(30.5,-22,8,(44,40),6,arm=(-84,-46),off=(-80,-60),legs=(41,foot(-27),foot(28))),
        stand(34)], enter=True, settle=True, stance=None, wind=[.12]*5+[.2,.34]+[.5]*13),
    # Curled over the sword on one knee, smaller and smaller, until it bursts out of him: chest open, both arms thrown wide, the sword one way and the bare
    # hand the other. He stands in it like that.
    'raikon.ascension': clip([(0,HIS,1),(2,CAST,64),(4.2,CAST,72),(6.4,CAST,76),(8.4,POWER,56),(10.4,POWER,60),(19.8,POWER,66),(29,POWER,98)], [4], 'none', [
        stand(0),
        e(2,-34,4,(42,32),16,6,arm=(-76,-38),legs=(37,foot(-24,-20),foot(26)),hands='both'),
        e(4.2,-78,2,(36,26),12,14,arm=(-56,-12),legs=(29.5,foot(-15,-46),foot(22)),hands='both',ground='body'),
        e(6.4,-80,2,(34,22),14,20,arm=(-64,-16),legs=(27.5,foot(-14,-48),foot(21)),hands='both',ground='body'),
        e(8.4,146,0,(48,62),-16,-16,arm=(150,146),off=(20,30),legs=(46,foot(-25),foot(26)),left='open'),
        e(10.4,156,0,(52,70),-24,-24,arm=(162,158),off=(30,44),legs=(48,foot(-24,-10),foot(26)),left='open'),
        e(12.4,150,0,(52,68),-18,-16,arm=(158,152),off=(24,36),legs=(45.5,foot(-26),foot(27)),left='open'),
        *[e(19.8,152,0,(52,68),-21,-20,arm=(160,154),off=(26,38),legs=(46.5,foot(-26),foot(27)),left='open')]*12,
        e(22.8,120,0,(48,54),-2,0,arm=(110,130),off=(-20,-8),legs=(43,foot(-27),foot(28)),left='loose'),
        e(25.8,58,6,(48,46),0,0,arm=(-40,20),off=(-56,-40),legs=(42.5,foot(-27),foot(28)),left='loose'),
        stand(29,left='loose')], enter=False, settle=True, head='free', head_yaw=2, wind=[.12,.3,.5,.5]+[1.]*18),
    # He draws the whole storm into the blade, and it is so much that he goes down under it before he can throw it: both waves. Up, the sword home, and stillness.
    # Then across the arena in one line. After it there is nothing left in him: a knee, the point in the deck, and breath.
    'raikon.finalOverload': clip([(0,CAST,8),(4.4,CAST,16),(10,CAST,26),(13,CAST,40),(15,CAST,50),(17,CAST,69),(18.2,CAST,72),(22.5,CAST,76),(27.2,HIS,3),(39,HIS,8),(41,S,54),(46,S,58),(50,CAST,64),(52,CAST,72),
            (63.5,CAST,80),(70,CAST,122),(74,CAST,133)], [14,32], 'spin', [
        stand(0,left='loose'),
        e(2,-20,4,(40,30),12,10,arm=(-84,-50),off=(-90,-60),legs=(37,foot(-28),foot(28)),hands='both'),
        e(4.4,92,0,(28,46),0,-4,arm=(84,92),off=(10,30),legs=(49.5,foot(-16,-24),foot(17)),left='open'),
        *[e(10,97,0,(30,54),-5,-8,arm=(100,98),off=(34,58),legs=(51,foot(-15,-30),foot(16)),left='open')]*9,
        e(13,104,0,(30,36),18,8,arm=(66,112),off=(-20,70),legs=(38.5,foot(-28),foot(29))),
        e(15,134,0,(20,26),-10,-14,arm=(90,126),legs=(48,foot(-18,-26),foot(23,6)),hands='both'),
        e(17,-40,16,(-14,-22),0,4,arm=(-32,-26),legs=(32,foot(-19,-45),foot(28)),hands='both',ground='body'),
        e(18.2,-52,22,(-20,-28),-12,8,arm=(-46,-38),legs=(29,foot(-18,-48),foot(27)),hands='both',ground='body'),
        e(20,-54,22,(-18,-26),-18,12,arm=(-50,-40),legs=(28,foot(-18,-49),foot(27)),hands='both',ground='body'),
        e(22.5,-52,24,(-12,-18),-33,4,arm=(-52,-38),legs=(30.5,foot(-19,-45),foot(27)),hands='both',ground='body'),
        e(25,-6,60,(12,10),-10,0,arm=(-60,-10),legs=(37.5,foot(-24,-24),foot(27))),
        e(27.2,84,170,(40,32),2,-4,arm=(-4,30),legs=(43,foot(-27),foot(28))),
        e(29.4,-8,250,(40,28),10,-2,arm=(-10,-50),legs=(38.5,foot(-31,-6),foot(30))),
        *[e(33.5,-8,250,(35,15),20,-6,arm=AT_SCABBARD,legs=(33,foot(-37,-18),foot(33)),carry='back',hands='draw')]*10,
        e(38.6,-8,250,(16,0),29,-12,arm=(-10,-60),legs=(30,foot(-41,-42),foot(30)),carry='back',hands='draw'),
        e(41,2,364,(-22,-34),7,-10,arm=(-24,6),off=(-170,-160),legs=(34,foot(-40,-46),foot(35)),slide=7),
        e(45.5,8,356,(-30,-42),11,-10,arm=(-21,8),off=(-172,-162),legs=(33.4,foot(-41,-46),foot(37,4)),slide=8),
        e(47.5,14,356,(-22,-34),10,-4,arm=(-20,2),off=(-150,-130),legs=(36.5,foot(-34,-34),foot(36,10)),slide=5),
        e(50,-14,360,(4,0),16,10,arm=(-56,-30),off=(-110,-80),legs=(38.5,foot(-24,-30),foot(28)),slide=1),
        e(52,-66,360,(26,24),-6,26,arm=(-50,-14),legs=(31.5,foot(-14,-44),foot(23)),hands='both'),
        e(54.5,-78,360,(36,32),-38,4,arm=(-36,2),legs=(37.5,foot(-13,-36),foot(21)),hands='both'),
        *[e(57,-77,360,(36,32),-28,26,arm=(-46,-4),legs=(33.4,foot(-13,-41),foot(21)),hands='both')]*7,
        e(60,-74,360,(34,30),-38,14,arm=(-46,-4),legs=(35,foot(-13,-39),foot(21)),hands='both'),
        *[e(63.5,-75,360,(34,29),-20,40,arm=(-56,-8),legs=(30.8,foot(-13,-45),foot(21)),hands='both')]*8,
        e(66.5,-70,360,(40,36),-15,2,arm=(-54,-14),legs=(38,foot(-19,-28),foot(24)),hands='both'),
        e(70,-8,364,(46,40),-5,0,arm=(-92,-40),off=(-70,-50),legs=(42.5,foot(-25,-8),foot(26)),left='loose'),
        stand(74,360+TURN,left='loose')], head='free', head_yaw=2),
}
