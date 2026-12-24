"""Raikon's ordinary attacks and his throw (SAN-206): what he does between his great moves, in every phase. The plan is docs/raikon-sprite-moves.md.
Fields: moves.py and the first lines of raikon_parts.py. aim() and footing() are raikon_storm.py's.

In 526 attacks of the pressure fights he threw tachi.cut1 106 times, tachi.pommel 17, tachi.hiltRise 4 and tachi.kick twice; cut2, overhead, thrust and
tameCut once each. No book of his asks for heelDrop, lowKick, lowPommel or airHilt:
they show the clip of the nearest blow (moves).
How they are made:
- A splice runs in the time of the fight, 30 a second, so that hair, cape and skirt swing as long as he stands.
- The sword is heavy. It drops and drags before it goes back, it stays behind while his hips are already in the blow, and it carries on past the foe and
  has to be hauled home. Hilt and boot are the opposite: hardly a windup, and out.
- A blade behind him is written from behind (weapon_yaw 180) only where it goes round him level. Where it comes back over his shoulder it is one above 90,
  and every clip ends on the very numbers of his Idle, or the last drawings would turn the blade the other way round.
"""
from characters.raikon_states import BLADE, CARRY, TURN
from characters.raikon_storm import aim, foot, footing

HIS = 'Pro Melee Axe Pack/standing idle'
JUMP = 'Pro Magic Pack/Standing Jump'
S = 'raikon:Great Sword Slash'
S1 = 'raikon:Great Sword Slash(1)'
S2 = 'raikon:Great Sword Slash(2)'
S3 = 'raikon:Great Sword Slash(3)'
S4 = 'raikon:Great Sword Slash(4)'
CAST = 'raikon:Great Sword Casting'
HILT_STRIKE = 'raikon:Great Sword Attack'
UPPERCUT = 'raikon:Elbow Uppercut Combo'
FRONT_KICK = 'raikon:Kicking'
FLIP_KICK = 'raikon:Flip Kick(1)'
THRUST = 'Thrust Slash'
GRAB = 'Pro Magic Pack/Standing 2H Magic Attack 02'

IDLE = tuple(CARRY[bone][0] for bone in ('RightArm','RightForeArm'))       # his sword arm in his Idle
LOOSE = (-62,-48)                                                          # and the other one
STAND = (44,foot(-26),foot(27))                                            # his feet in his Idle
WIND = .3                                                                  # between the calm of his first phase and the gust of his second


def air(*keys):
    """The point fields of both legs off the deck, from (near thigh, near shin, far thigh, far shin) in degrees, one an exposure. None is the take's own."""
    given = [i for i,k in enumerate(keys) if k]
    full = [keys[min(given,key=lambda g:(abs(g-i),g))] for i in range(len(keys))]
    return {bone:([k[i] for k in full],[int(bool(k)) for k in keys]) for i,bone in enumerate(('RightUpLeg','RightLeg','LeftUpLeg','LeftLeg'))}


CLIPS = {
    # Broad Cut. The point drops and drags round him while he sits back over the near leg. The front foot lands, his hips go, and the blade comes round after them.
    'tachi.cut1': dict(source=[(0,S,8),(3,S,14),(5.5,S,17),(8,S,24),(10,S,26),(12,S,28),(22,S,30)], frames=[0,1.3,2.7,4.2,5.5,6.8,8,10,12,14.5,17.5,22], strikes=[6], kind='spin',
        hands=['right']*5+['both']*5+['right']*2, blade=[BLADE,14,-6,-12,-14,-12,3,5,8,6,20,BLADE], weapon_yaw=[TURN,80,168,186,190,150,6,-10,-42,-30,-4,TURN],
        stance_yaw=[48,54,60,62,60,34,2,-14,-22,-16,10,44], chest_yaw=[42,52,64,70,72,56,-4,-28,-40,-30,4,40], bend=dict(Spine=[-4,2,4,3,2,6,12,14,13,9,2,-5]),
        point={**aim('Right',None,(-118,-70),(-132,-140),(-140,-160),(-142,-164),(-124,-116),(-36,-4,.85),(-40,-6,.8),(-46,-10,.6),None,(-88,-24,.7),IDLE),
               **footing(STAND,(42.5,foot(-24),foot(26)),(40.5,foot(-21),foot(23,-10)),(39,foot(-20),foot(21,-18)),(38.4,foot(-20),foot(22,-16,3)),(37.5,foot(-25,-14),foot(32,10)),
                         (35.5,foot(-31,-34),foot(33)),(34.5,foot(-32,-38),foot(34)),(34.8,foot(-32,-38),foot(34)),(37,foot(-31,-30),foot(33)),(41,foot(-28,-12),foot(30)),STAND)}, wind=WIND),
    # Kesa Cut. The front knee comes up under the raised sword, stamps down, and the blade goes from his shoulder through to the far knee.
    'tachi.cut2': dict(source=[(0,S3,2),(3,S3,9),(5.5,S3,14),(6.8,S3,16),(8,S3,20),(10,S3,22),(12,S3,23.5),(22,S3,37)], frames=[0,1.5,3,4.3,5.5,6.8,8,10,12,15,18.5,22], strikes=[6], kind='slash',
        hands=['right']+['both']*10+['right'], blade=[BLADE,84,120,136,142,136,-6,-34,-40,-32,6,BLADE], weapon_yaw=[TURN,4,0,0,0,0,4,20,26,24,14,TURN],
        stance_yaw=[46,38,32,30,28,14,-12,-24,-28,-24,8,44], chest_yaw=[42,40,40,40,38,20,-12,-30,-36,-30,8,40], bend=dict(Spine=[-4,-6,-9,-11,-12,-6,10,16,18,15,5,-5]),
        point={**aim('Right',None,None,None,None,None,None,None,(-34,-22),(-40,-28),(-46,-30),(-92,-36,.8),IDLE),
               **footing(STAND,(44.5,foot(-23),foot(23,-12)),(45,foot(-18),foot(17,-26,9)),(45,foot(-16),foot(17,-22,13)),(44,foot(-17,-6),foot(22,-4,11)),(40.5,foot(-24,-18),foot(31,10,2)),
                         (36,foot(-30,-34),foot(33)),(34.6,foot(-31,-38),foot(34)),(34.4,foot(-31,-38),foot(34)),(36.5,foot(-30,-32),foot(33)),(41,foot(-28,-12),foot(30)),STAND)}, wind=WIND),
    # Thunder Fall. Both arms to the sky and his chest thrown open under the sword; then all of his weight comes down behind it.
    'tachi.overhead': dict(source=[(0,CAST,8),(4,CAST,16),(7,CAST,26),(8.6,CAST,34),(10,S1,28),(12,S1,31),(15,S1,31.6),(27,S1,51)],
        frames=[0,2,4,5.7,7.2,8.6,10,12,15,18.5,22.5,27], strikes=[6], kind='slash', hands=['right']+['both']*10+['right'],
        blade=[BLADE,76,104,112,116,110,-20,-36,-38,-26,4,BLADE], weapon_yaw=[TURN,4,0,0,0,2,16,24,26,22,14,TURN],
        stance_yaw=[46,34,22,16,14,4,-30,-40,-40,-32,2,45], chest_yaw=[42,36,28,24,22,6,-30,-42,-42,-32,4,41], bend=dict(Spine=[-4,-5,-8,-10,-12,-8,0,2,3,3,2,-5]),
        point={**aim('Right',None,None,None,None,None,None,(-24,-16),(-34,-24),(-38,-28),(-52,-30),(-92,-36),IDLE),
               **footing(STAND,(45,foot(-22),foot(24)),(46.5,foot(-18,-8),foot(20)),(47.5,foot(-17,-16),foot(18,-6)),(47.8,foot(-17,-20),foot(18,-12)),(44,foot(-22,-26),foot(27,6,3)),
                         (35,foot(-29,-34),foot(32)),(32.5,foot(-31,-40),foot(33)),(32.6,foot(-31,-40),foot(33)),(35.5,foot(-30,-32),foot(32)),(41,foot(-28,-12),foot(29)),STAND)}, wind=WIND),
    # Lightning Thrust. The hilt at his hip, the open hand measuring the distance; then one arm, one leg and the tachi in a single line.
    'tachi.thrust': dict(source=[(0,THRUST,13),(3,THRUST,18),(6,THRUST,21),(7.5,THRUST,29),(9.2,THRUST,31.5),(11,THRUST,33),(22,THRUST,71)], frames=[0,1.6,3.2,4.7,6.1,7.5,9.2,11,14,17.5,22], blend=[7,8,9], strikes=[5], kind='thrust',
        hands='right', left=['loose','open','open','open','open','fist','fist','fist','fist','loose','loose'], blade=[BLADE,6,2,2,2,4,3,3,10,26,BLADE], weapon_yaw=[TURN,4,0,0,0,0,0,0,2,6,TURN],
        slide=[0,-1,-2.5,-3,-3.5,4,5,5,3,1,0], stance_yaw=[48,50,54,56,54,4,-6,-6,6,28,45], chest_yaw=[42,46,54,58,58,-10,-24,-24,-6,20,41],
        bend=dict(Spine=[-4,0,2,1,0,12,15,15,9,2,-5]),
        point={**aim('Right',None,(-134,-50),(-152,-26),(-158,-18),(-162,-14),(-26,2),(-20,2),(-20,2),(-52,-8,.8),(-96,-34),IDLE),
               **aim('Left',LOOSE,(-30,-8),(-10,2),(-6,4),(-4,6),(-120,-90,.7),(-130,-110,.7),(-130,-110,.7),(-110,-70,.7),(-76,-56,.8),LOOSE),
               **footing(STAND,(42,foot(-24),foot(25)),(39.5,foot(-21),foot(22,-8)),(38.4,foot(-20),foot(21,-14)),(38,foot(-20),foot(22,-14,2)),(35,foot(-33,-36),foot(34)),
                         (33,foot(-35,-42),foot(35)),(33,foot(-35,-42),foot(35)),(36,foot(-33,-32),foot(34)),(41,foot(-28,-12),foot(30)),STAND)}, wind=WIND),
    # Tempest Coil. Round at the shins from one knee, up with the blade over his shoulder, and level through the chest on the next step.
    'tachi.crownWheel': dict(source=[(0,S4,5),(3.4,S4,13),(5,S4,18),(7.5,S4,21),(11,S3,12),(14,S3,16),(15.5,S3,20),(18,S3,23),(27,S3,37)], frames=[0,1.7,3.4,5,7.5,9.3,11,12.6,14,15.5,18,20.5,23.5,27], strikes=[3,9], kind='spin', ground=['foot','foot','body','body','body','body']+['foot']*8,
        hands=['right']+['auto']*2+['both']*10+['right'], blade=[BLADE,8,-4,-8,-10,60,118,138,142,4,0,-8,20,BLADE], weapon_yaw=[TURN,90,176,6,-14,0,0,0,0,0,2,4,6,TURN],
        stance_yaw=[46,46,40,4,-20,-4,20,28,20,-6,-20,-20,10,45], chest_yaw=[42,50,50,-10,-34,-10,24,36,26,-8,-28,-28,8,41], bend=dict(Spine=[-4,4,8,10,8,2,-6,-10,-10,8,12,11,2,-5]),
        point={**aim('Right',None,(-116,-70),(-126,-130),None,None,None,None,None,None,None,(-22,-4),(-32,-12),(-92,-34,.8),IDLE),
               **footing(STAND,(36,foot(-28,-16),foot(27)),(29,foot(-32,-34),foot(27)),(27.5,foot(-33,-40),foot(29)),(28,foot(-33,-40),foot(29)),(35,foot(-28,-30),foot(26)),(42,foot(-21,-10),foot(20,-6)),
                         (43.5,foot(-19),foot(17,-16)),(42,foot(-20),foot(20,-12,4)),(36,foot(-30,-32),foot(33)),(35,foot(-31,-36),foot(34)),(36.2,foot(-30,-32),foot(33)),(41,foot(-28,-12),foot(30)),STAND)}, wind=WIND),
    # Thunder Poise. The hilt over his brow and the blade lying level behind it, long enough to be afraid of. It stops dead at the chest.
    'tachi.tameCut': dict(source=[(0,CAST,8),(4,CAST,17),(8,CAST,28),(13.5,CAST,40),(15,S3,20),(17.5,S3,21.5),(27,S3,37)], frames=[0,2,4,6.2,8.4,10,11.4,12.6,13.6,15,17.5,20.5,23.5,27], strikes=[9], kind='slash',
        hands=['right']+['both']*12+['right'], blade=[BLADE,70,112,150,163,167,170,172,170,14,8,8,22,BLADE], weapon_yaw=[TURN,4]+[0]*10+[4,TURN],
        stance_yaw=[46,40,36,34,33,33,33,33,26,-4,-14,-14,12,45], chest_yaw=[42,42,42,42,42,42,42,42,32,-8,-22,-22,10,41], bend=dict(Spine=[-4,-4,-7,-9,-11,-13,-15,-16,-13,8,10,9,2,-5]),
        point={**aim('Right',None,(-50,20,.7),(28,96),(50,110),(56,116),(59,120),(62,123),(64,125),(60,120),(-12,4),(-18,2),(-22,-2),(-88,-32),IDLE),
               **footing(STAND,(44,foot(-23),foot(24)),(43,foot(-19),foot(19,-10)),(42,foot(-17),foot(17,-22)),(41.4,foot(-17),foot(16,-24)),(40.8,foot(-16.5),foot(15.5,-26)),(40.2,foot(-16),foot(15,-28)),(39.8,foot(-16),foot(15,-28)),
                         (41,foot(-18,-6),foot(21,-6,5)),(37,foot(-29,-32),foot(32)),(36,foot(-30,-34),foot(33)),(37,foot(-30,-30),foot(33)),(41.5,foot(-28,-12),foot(30)),STAND)}, wind=WIND),
    # Earthsplit. The hilt goes up beside his hat, and he leans the point into what lies before him.
    'tachi.groundStab': dict(source=[(0,S1,6),(3,S1,13),(5.6,S1,20),(7,S1,28),(9,S1,31),(11,S1,31.6),(18,S1,51)], frames=[0,1.5,3,4.4,5.7,7,9,11,14.5,18], strikes=[5], kind='slash', hands=['right']+['both']*8+['right'],
        blade=[BLADE,66,86,94,92,-30,-40,-40,-8,BLADE], weapon_yaw=[TURN,4,0,0,2,20,28,28,16,TURN], stance_yaw=[46,38,32,30,22,-20,-26,-26,-4,45], chest_yaw=[42,40,36,36,28,-18,-22,-22,0,41],
        bend=dict(Spine=[-4,-4,-6,-7,-6,2,5,5,2,-5]),
        point={**aim('Right',None,None,None,None,None,(-28,-14),(-32,-20),(-34,-22),(-76,-32),IDLE),
               **footing(STAND,(45,foot(-22),foot(24)),(46,foot(-18),foot(19,-8)),(46,foot(-17),foot(18,-14)),(44,foot(-19,-8),foot(23,-4,4)),(35,foot(-30,-34),foot(32)),(32.5,foot(-31,-40),foot(33)),(32.5,foot(-31,-40),foot(33)),(39,foot(-29,-20),foot(31)),STAND)}, wind=WIND),
    # The hilt into the teeth: both fists cocked at his ribs, one hard half step, and out.
    'tachi.pommel': dict(source=[(0,HILT_STRIKE,1),(2,HILT_STRIKE,7),(4,HILT_STRIKE,12),(5,HILT_STRIKE,16.5),(7,HILT_STRIKE,18),(8,HILT_STRIKE,18.6),(15,HILT_STRIKE,35)], frames=[0,1,2,3,4,5,7,8.5,11,15], strikes=[5], moves=['tachi.stepPommel','tachi.airHilt'], kind='palm',
        limb=('RightHand',.5), hands=['right']+['both']*8+['right'], blade=[BLADE,74,122,164,180,182,182,168,92,BLADE], weapon_yaw=[TURN,2,-8,-16,-24,-34,-36,-32,-8,TURN],
        stance_yaw=[48,48,52,56,50,12,2,12,32,46], chest_yaw=[42,46,56,62,58,2,-12,2,28,41], bend=dict(Spine=[-4,-6,-8,-9,-4,13,17,8,0,-5]),
        point={**aim('Right',None,(-110,-14),(-134,-6),(-142,-4),(-138,-2),(2,14),(6,18),(-34,16),(-88,-14),IDLE),
               **footing(STAND,(43,foot(-24),foot(25)),(41.5,foot(-21),foot(22,-10)),(41,foot(-20),foot(21,-16,2)),(41,foot(-22,-8),foot(27,4,3)),(40,foot(-29,-28),foot(30)),
                         (39.5,foot(-30,-34),foot(30)),(40.5,foot(-29,-28),foot(30)),(43,foot(-27,-10),foot(28)),STAND)}, wind=WIND),
    # Down over the near knee with the hilt beside it, and up through his chin with both legs.
    'tachi.hiltRise': dict(source=[(0,UPPERCUT,1),(2,UPPERCUT,23),(4,UPPERCUT,30),(5,UPPERCUT,36),(7.5,UPPERCUT,42),(10,UPPERCUT,45),(17,UPPERCUT,62)], frames=[0,1.3,2.6,3.9,5,7.5,9.5,13,17], strikes=[4], moves=['tachi.lowPommel'], kind='palm',
        limb=('RightHand',.5), hands='right', blade=[BLADE,92,148,180,188,210,212,96,BLADE], weapon_yaw=[TURN,2,-10,-18,-28,-36,-36,-8,TURN],
        stance_yaw=[48,52,54,50,22,2,0,28,46], chest_yaw=[42,54,62,58,14,-14,-16,22,41], bend=dict(Spine=[-4,8,16,17,8,-8,-10,-6,-5]),
        point={**aim('Right',None,(-120,-40),(-126,-34),(-118,-24),(-48,16),(26,64),(30,70),(-70,0),IDLE), **aim('Left',LOOSE,(-60,-30),(-52,-14),(-60,-10),(-100,-50),(-124,-70),(-124,-70),(-90,-60),LOOSE),
               **footing(STAND,(37,foot(-26,-10),foot(26)),(31,foot(-26,-24),foot(26)),(30,foot(-26,-28),foot(26)),(39,foot(-27,-34),foot(27)),(47.5,foot(-24,-42),foot(22,-6)),(48,foot(-24,-42),foot(22,-10)),(45.5,foot(-25,-12),foot(25)),STAND)}, wind=WIND),
    # The front boot, knee first, and stamped down where the man stood.
    'tachi.kick': dict(source=[(0,FRONT_KICK,17),(2,FRONT_KICK,24),(4,FRONT_KICK,30),(5,FRONT_KICK,38),(7,FRONT_KICK,39.5),(10,FRONT_KICK,45),(14,FRONT_KICK,55)], frames=[0,1.2,2.4,3.7,5,7,8.6,11,14], strikes=[4], moves=['tachi.pushKick','tachi.heelDrop','tachi.lowKick'], kind='kick',
        limb='foot', hands='right', blade=[BLADE,104,156,168,176,176,168,100,BLADE], weapon_yaw=[TURN,4,0,0,0,0,0,2,TURN],
        stance_yaw=[48,46,42,38,26,22,28,40,46], chest_yaw=[42,42,42,42,36,32,34,40,41], bend=dict(Spine=[-4,2,-2,-8,-14,-13,-2,4,-5]),
        point={**aim('Right',None,(-120,-70),(-136,-130),(-142,-150),(-148,-160),(-146,-158),(-138,-140),(-124,-76),IDLE), **aim('Left',LOOSE,(-60,-10),(-50,20),(-56,30),(-90,-30),(-94,-40),(-80,-40),(-66,-46),LOOSE),
               'LeftUpLeg':([-60,-20,26,34,3,1,-24,-50,-60],[0,.9,1,1,1,1,.9,.3,0]),'LeftLeg':([-60,-84,-84,-70,-10,-22,-52,-90,-90],[0,.9,1,1,1,1,.9,.3,0]),
               **{k:v for k,v in footing(STAND,(43,foot(-19),foot(20)),(43,foot(-9),foot(20)),(43.5,foot(-5),foot(20)),(43,foot(-9,-16),foot(20)),(42.5,foot(-10,-18),foot(20)),(41.5,foot(-17,-20),foot(20)),(42,foot(-25,-14),foot(28)),STAND).items() if k[0]=='R'}}, wind=WIND),
    # Out of the top of his jump with one leg straight at the foe and the other drawn up under him.
    'tachi.airKick': dict(source=[(0,JUMP,23),(3,FLIP_KICK,38),(9,FLIP_KICK,40),(15,FLIP_KICK,43)], frames=[0,1.5,3,9,9,9,9,12,15], strikes=[2,4], breathe=True, kind='kick', limb='foot', enter=False, settle=False, hands='right', ground='body', head='level',
        blade=[26,100,168,172,172,172,172,166,150], weapon_yaw=[TURN,4]+[0]*7, stance_yaw=[44,30,16,10,10,10,10,14,20], chest_yaw=[40,36,30,26,26,26,26,29,32], bend=dict(Spine=[-4,-6,-10,-12,-12,-12,-12,-9,-4]),
        point={**aim('Right',IDLE,(-130,-100),(-146,-160),(-150,-166),(-150,-166),(-150,-166),(-150,-166),(-147,-158),(-140,-140)),
               'RightUpLeg':([-60,-6,2,0,0,0,0,-14,-34],1),'RightLeg':([-110,-90,-56,-61,-61,-61,-61,-76,-92],1),'LeftUpLeg':([-40,-46,-58,-62,-62,-62,-62,-58,-50],1),'LeftLeg':([-120,-140,-152,-154,-154,-154,-154,-140,-120],1)}, wind=WIND),
    # Falling Thunder: raised as he hangs there, brought down as he drops.
    'tachi.airCleave': dict(source=[(0,JUMP,23),(3,S2,37),(4,S2,39),(5,S2,42),(8,S2,44.5),(11,S2,46),(17,S2,52)], frames=[0,1.5,3,4,5,11,11,11,11,14,17], strikes=[4,6], breathe=True, kind='slash', enter=False, ground='body', hands=['right']+['both']*9+['right'],
        stance_yaw=[44,38,32,26,10,-2,-2,-2,-2,22,45], chest_yaw=[40,40,36,28,0,-14,-14,-14,-14,18,41], blade=[26,86,124,130,-14,-38,-38,-38,-38,0,BLADE], weapon_yaw=[TURN,4,0,0,4,20,20,20,20,12,TURN],
        bend=dict(Spine=[-4,-6,-13,-15,8,18,18,18,18,8,-5]),
        point={**aim('Right',IDLE,None,None,None,(-22,-8),(-40,-32),(-40,-32),(-40,-32),(-40,-32),(-84,-32),IDLE),
               **air(None,(-60,-120,-32,-98),(-52,-132,-20,-104),(-52,-134,-18,-106),(-72,-134,-16,-88),(-80,-130,-24,-90),(-80,-130,-24,-90),(-80,-130,-24,-90),(-80,-130,-24,-90),(-98,-114,-50,-100),None)}, wind=WIND),
    # One hand in the collar. He turns his back on us, heaves him over his own shoulder and flings him down behind him. The tachi hangs out of the way, and
    # comes round low ahead of him as he turns.
    'throw': dict(source=[(0,GRAB,41),(4,GRAB,45),(8,GRAB,47),(15,GRAB,49),(23,GRAB,75)], frames=[0,1.5,3,5,7,9,11,13,15,17.5,20,23], strikes=[2], kind='palm', limb=('LeftHand',.27), hands='right', left=['loose','open']+['fist']*6+['open']*2+['loose']*2,
        blade=[BLADE,-20,-34,-36,-34,-26,-22,-24,-26,-18,14,BLADE], weapon_yaw=[TURN,90,172,180,166,110,50,20,10,8,8,TURN], head_yaw=[2,2,2,0,-8,-30,-52,-64,-60,-34,-6,2],
        stance_yaw=[48,40,34,24,6,-18,-40,-52,-50,-30,10,46], chest_yaw=[42,30,20,8,-16,-48,-78,-94,-92,-58,0,41], bend=dict(Spine=[-4,8,14,12,4,-8,-20,-30,-28,-12,0,-5]),
        point={**aim('Right',None,(-120,-80),(-132,-126),(-136,-130),(-130,-112),(-112,-84),(-88,-58),(-76,-46),(-74,-44),(-84,-44),(-108,-48),IDLE),
               **aim('Left',LOOSE,(-30,-6),(-8,8),(-4,26),(26,54),(64,88),(108,130),(152,170),(190,204),(226,238),(268,284),(298,312)),
               **footing(STAND,(41,foot(-28,-16),foot(31)),(39,foot(-30,-26),foot(31)),(36.5,foot(-28,-20),foot(29)),(37,foot(-25,-10),foot(27)),(42,foot(-24),foot(25)),(44,foot(-25),foot(23,-10)),(40,foot(-29),foot(24,-22)),
                         (37,foot(-31),foot(25,-28)),(39,foot(-30),foot(26,-16)),(42.5,foot(-27),foot(27)),STAND)}, wind=WIND),
    # The same hand, closed on nothing.
    'throwWhiff': dict(source=[(0,GRAB,41),(4,GRAB,45),(8,GRAB,53),(15,GRAB,75)], frames=[0,1.5,3,5.5,8,10,12.5,15], strikes=[2], kind='palm', limb=('LeftHand',.27), hands='right', left=['loose','open','fist','fist','fist','loose','loose','loose'],
        blade=[BLADE,-20,-34,-36,-32,-14,16,BLADE], weapon_yaw=[TURN,90,172,180,164,110,40,TURN], stance_yaw=[48,40,34,24,28,36,44,46], chest_yaw=[42,30,20,8,14,28,40,41], bend=dict(Spine=[-4,8,13,16,13,8,0,-5]),
        point={**aim('Right',None,(-120,-80),(-132,-126),(-136,-130),(-130,-116),(-124,-84),(-122,-60),IDLE), **aim('Left',LOOSE,(-30,-6),(-8,8),(-22,50),(-46,30),(-64,-10),(-66,-40),LOOSE),
               **footing(STAND,(41,foot(-28,-16),foot(31)),(39,foot(-30,-26),foot(31)),(38,foot(-31,-32),foot(32)),(39,foot(-30,-26),foot(31)),(41.5,foot(-28,-12),foot(30)),(43.5,foot(-26),foot(28)),STAND)}, wind=WIND),
}
