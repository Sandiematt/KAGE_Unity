"""The Silent War Hero: Takashi's seventeen moves with his bare hands, one line an exposure (takashi_hands.py). Frames, reach and height are in takashi_contract.py.

Every blow comes from the take the owner chose for it. What is aimed here is what the take lacks: the height of the fist, the knee that goes further, the weight on the front foot.
"""
from characters.takashi_hands import drawn, even, k

T, UNARMED, CAPOEIRA = 'Takashi/', 'Unarmed/', 'Capoeira/'
JAB, ELBOW, KNEE, CLINCH, BROW = (T+n for n in ('Body Jab Cross','Illegal Elbow Punch','Illegal Knee','Knee Jabs To Uppercut','Headbutt'))
COVER, SIDE, CRESCENT, WHIRL, MMA, SWEEP, CHOKE = (T+n for n in ('Body Block','Side Kick','Inside Crescent Kick','Hurricane Kick','Mma Kick','Leg Sweep','Superhuman Choke Lift'))
HEEL, TURN, FLY, FLIP = CAPOEIRA+'meia lua de compasso', CAPOEIRA+'chapa giratoria 2', UNARMED+'Flying Knee Punch Combo', UNARMED+'Back Flip To Uppercut'
SHIELD = 'Pro Sword and Shield Pack/sword and shield '
THROW = 'Bosses/Flying Shoulder Throw'
NEAR, FAR = ('RightHand',.5), ('LeftHand',.5)
BLOW = dict(kind='punch', settle=True, enter=True)
KICK = dict(kind='kick', limb='foot', settle=True, enter=True)

CLIPS = {
    # The jab is out before one has seen his shoulder move, and the cross comes up from his back foot.
    'takashi.flurry': drawn([k(0,src=(JAB,1)), k(2.5,src=(JAB,7),w=.3), k(5,src=(JAB,9),w=.2,L=-4,la=-70,lf=70,aw=.5), k(7.5,src=(JAB,12.5),w=1.,down=3,ahead=3,L=5,la=-4,lf=0,aw=.9,ra=-80,rf=60), k(9,src=(JAB,14),w=.9,L=6), k(11,src=(JAB,17),w=.3,L=6,la=-50,lf=40,ra=-96,rf=10),
        k(12.5,src=(JAB,19.5),w=1.1,down=5,ahead=5,L=12,ra=-24,rf=-14,la=-70,lf=60), k(14,src=(JAB,21),L=14), k(17,src=(JAB,23),w=.7,L=10,aw=.6), k(20,src=(JAB,27),w=.4,down=2,ahead=2,L=4,aw=.2), k(24,src=(JAB,34),w=.35,down=0,ahead=0,L=0,aw=0.), k(28,src=(JAB,42))],
        strikes=[3,6], limb=NEAR, limbs=[FAR]*6+[NEAR]*6, cancel=9, **BLOW),
    'takashi.collarbone': drawn([k(0,src=(ELBOW,1),C=43), k(3,src=(ELBOW,11),w=.3,C=62,L=-5,ra=-150,rf=40,aw=.6), k(6,src=(ELBOW,15),w=.2,C=66,L=-8,ra=-170,rf=60,aw=.9), k(8.5,src=(ELBOW,20),w=1.2,down=5,ahead=5,C=-14,L=16,ra=10,rf=158,la=-100,lf=-30,aw=.95),
        k(10,src=(ELBOW,22),C=-24,L=20,ra=-2,rf=160), k(13,src=(ELBOW,25),w=.6,C=-16,L=17,ra=-20,rf=130), k(17,src=(ELBOW,31),w=.4,down=2,ahead=3,C=14,L=6,aw=.5), k(21,src=(ELBOW,38),down=0,ahead=0,w=.35,C=36,L=0,aw=0.), k(26,src=(ELBOW,45),C=43)], strikes=[3], limb=('RightForeArm',0), cancel=6, **BLOW),
    'takashi.ribBreaker': drawn([k(0,src=(KNEE,1)), k(3,src=(KNEE,12),w=.3,ra=10,rf=30,la=10,lf=34,aw=.8), k(6,src=(KNEE,16),w=.5,L=6,ra=4,rf=20,la=6,lf=24,aw=.9), k(8.5,src=(KNEE,21),w=1.1,L=26,ru=-21,rl=-130,rt=-90,rw=.95,ra=-60,rf=-6,la=-50,lf=0), k(10.5,src=(KNEE,24),L=30),
        k(13,src=(KNEE,29),w=.6,L=22,rw=.5,aw=.6), k(17,src=(KNEE,34),w=.4,L=10,rw=0.,aw=.3), k(21,src=(KNEE,40),w=.35,L=2,aw=0.), k(27,src=(KNEE,48),L=0)], strikes=[3], limb='knee', cancel=6, **{**BLOW,'kind':'kick'}),
    'takashi.clinch': drawn([k(0,src=(CLINCH,16)), k(3,src=(CLINCH,23),w=.3), k(6,src=(CLINCH,31),w=.8), k(8.5,src=(CLINCH,40),w=.4), k(10.5,src=(CLINCH,50),w=.9,ru=-19,rl=-128,rt=-90,rw=.9,ra=-34,rf=10,la=-26,lf=16,aw=.8,L=14), k(12,src=(CLINCH,52),L=16),
        k(15,src=(CLINCH,60),w=.3,rw=0.,aw=0.,L=6), k(18,src=(CLINCH,72),L=2), k(21,src=(CLINCH,81),w=.9,rw=.9,aw=.8,L=16), k(22.5,src=(CLINCH,83),L=18), k(26,src=(CLINCH,90),w=.3,rw=0.,aw=0.,L=6), k(29,src=(CLINCH,98),L=8),
        k(33,src=(CLINCH,104),w=.2,L=14,ra=-130,rf=-60,aw=.7), k(36,src=(CLINCH,110),w=1.3,L=-8,ra=16,rf=52,la=-110,lf=-40,aw=.95), k(38.5,src=(CLINCH,111),L=-12,ra=28,rf=60), k(43,src=(CLINCH,114),w=.6,L=-8,ra=34,rf=70), k(49,src=(CLINCH,125),w=.4,L=0,aw=.3), k(58,src=(CLINCH,136),w=.35,aw=0.)],
        strikes=[4,8,13], limb=NEAR, limbs=['knee']*11+[NEAR]*7, cancel=16, **BLOW),
    'takashi.headbutt': drawn([k(0,src=(BROW,1)), k(3,src=(BROW,9),w=.3,nod=-4,ra=0,rf=24,la=6,lf=28,aw=.8), k(6,src=(BROW,14),w=.1,L=-8,nod=-20), k(9.5,src=(BROW,17),w=-.2,L=-13,nod=-28), k(12,src=(BROW,21.5),w=1.3,L=34,nod=34,down=7,ahead=5,ra=-50,rf=0,la=-44,lf=6), k(14,src=(BROW,24),L=38,nod=38,down=8),
        k(18,src=(BROW,27),w=.5,L=32,nod=30,aw=.5), k(22,src=(BROW,32),w=.4,L=18,nod=16,down=3,ahead=3,aw=0.), k(27,src=(BROW,39),w=.35,L=4,nod=4,down=0,ahead=0), k(33,src=(BROW,47),L=0,nod=0)], strikes=[4], limb=[('HeadTop_End',0),('Head',0)], cancel=7, **BLOW),
    # His shoulder first, and all of him behind it.
    'takashi.shoulder': drawn([k(0,src=(COVER,28),C=43,H=50), k(3,src=(COVER,38),C=20,L=4,w=.3), k(6,src=(SHIELD+'run (2)',4),C=64,H=30,L=18,w=.9,la=-70,lf=60,ra=-50,rf=70,aw=.9), k(9.5,src=(JAB,19),C=86,H=64,L=44,w=1.3,down=6,ahead=12,la=-38,lf=72), k(13.5,src=(JAB,21.5),L=47,ahead=13),
        k(17,src=(JAB,23),L=36,ahead=8,w=.6), k(22,src=(COVER,58),C=60,H=58,L=10,down=2,ahead=2,w=.4,aw=.3), k(30,src=(COVER,76),C=43,H=50,L=0,down=0,ahead=0,w=.35,aw=0.)], strikes=[3], limb=('LeftForeArm',.25), cancel=6, **BLOW),
    'takashi.gateKicker': drawn([k(0,src=(SIDE,1)), k(3,src=(SIDE,10),w=.3), k(5,src=(SIDE,14),w=.2), k(7,src=(SIDE,17.5),w=.4), k(9,src=(SIDE,22),w=1.3,ru=-11,rl=-8,rt=64,rw=.95,L=16), k(11,src=(SIDE,25),w=1.1,ru=-9,rl=-6,L=18), k(14,src=(SIDE,30),w=.5,rw=.4,L=10), k(17,src=(SIDE,35),w=.4,rw=0.,L=4), k(19,L=0),
        k(21,src=(SIDE,41)), k(25,src=(SIDE,46),w=.35), k(29,src=(SIDE,52))], strikes=[4], cancel=7, **KICK),
    'takashi.crescent': drawn([k(0,src=(CRESCENT,8)), k(3.5,src=(CRESCENT,18),w=.3), k(6.5,src=(CRESCENT,26),w=.1), k(9,src=(CRESCENT,36),w=.3), k(11,src=(CRESCENT,41),w=1.2,g=6,ru=64,rl=60,rt=84,rw=.95), k(13.5,src=(CRESCENT,42),g=6,ru=42,rl=38,rt=70), k(16,src=(CRESCENT,43.5),g=3,w=.9,ru=-4,rl=-12,rt=40,rw=.9),
        k(19,src=(CRESCENT,51),g=0,w=.4,rw=0.), k(23,src=(CRESCENT,57),g='foot'), k(28,src=(CRESCENT,65),w=.35), k(34,src=(CRESCENT,74))], strikes=[4], cancel=8, **KICK),
    # He coils on the spot, and then there is only the leg.
    'takashi.whirlwind': drawn([k(0,src=(TURN,20)), k(3.5,src=(TURN,26),w=.2), k(7,src=(TURN,38),w=.5), k(8.5,src=(WHIRL,10),g=10,w=.8), k(10,src=(WHIRL,14),g=18,w=1.), k(11.5,src=(WHIRL,17)), k(13.5,src=(WHIRL,23)), k(15.5,src=(WHIRL,27)),
        k(17,src=(WHIRL,30)), k(19,src=(WHIRL,37)), k(21,src=(WHIRL,41.5)), k(22.5,src=(WHIRL,44)), k(24.5,src=(WHIRL,50)), k(27,src=(WHIRL,54.5),g=16), k(29,src=(WHIRL,55),g=10), k(31,src=(TURN,62),g='foot',w=.3), k(36,src=(TURN,66),w=.4),
        k(44,src=(TURN,70),w=.35)], strikes=[4,7,10,13], cancel=16, stance_yaw=None, chest_yaw=None, **KICK),
    # The take kicks at a head. His goes in under the ribs.
    'takashi.snapKick': drawn([k(0,src=(MMA,9)), k(2.5,src=(MMA,20),w=.3), k(5,src=(MMA,25),w=.4,L=10), k(7.5,src=(MMA,28.5),w=1.2,L=26,ru=-35,rl=-30,rt=36,rw=.95), k(9,src=(MMA,30)), k(12,src=(MMA,36),w=.5,rw=0.), k(15,src=(MMA,40),L=10), k(19,src=(MMA,45),L=0,w=.35),
        k(24,src=(MMA,52))], strikes=[3], cancel=5, **KICK),
    'takashi.reaping': drawn([k(0,src=(SWEEP,1)), k(3,src=(SWEEP,13),w=.3), k(6,src=(SWEEP,20),w=.2,down=8,ahead=0,L=8), k(8,src=(SWEEP,26),w=.5,down=17,ahead=0,L=22,ra=-150,rf=-170,la=-20,lf=20,aw=.8), k(9.5,src=(SWEEP,30.5),w=1.1,down=19,ahead=1,L=26), k(11.5,src=(SWEEP,32)), k(15,src=(SWEEP,37),w=.5,down=13,ahead=0,L=20,aw=.4), k(19,src=(SWEEP,42),w=.4,down=5,ahead=0,L=8,aw=0.),
        k(24,src=(SWEEP,49),w=.35,down=0,L=0), k(31,src=(SWEEP,58))], strikes=[4], cancel=7, **{**KICK,'kind':'low'}),
    'takashi.oldHeel': drawn([k(0,src=(HEEL,1)), k(3,src=(HEEL,10),w=.3), k(6,src=(HEEL,21),w=.3), k(8.5,src=(HEEL,28),w=.5), k(10.5,src=(HEEL,33),w=.8), k(12,src=(HEEL,36.5),w=1.2), k(14.5,src=(HEEL,38)), k(18,src=(HEEL,42),w=.7), k(22,src=(HEEL,46),w=.5),
        k(27,src=(HEEL,50),w=.4), k(33,src=(HEEL,51),w=.35)], strikes=[5], cancel=8, head='free', **KICK),
    'takashi.flyingKnee': drawn([k(0,src=(FLY,1)), k(4,src=(FLY,12),w=.5), k(7,src=(FLY,16),w=.2), k(10,src=(FLY,22),g=6,w=1.), k(12.5,src=(FLY,27),g=4,w=1.2,ru=-8,rl=-118,rt=-90,rw=.9,L=8), k(14.5,src=(FLY,30),g=3,L=10), k(17,src=(FLY,46),g=0,w=.5,rw=0.,L=12), k(19,src=(JAB,16),g='foot',w=.3,L=8,ra=-150,rf=30,la=-10,lf=30,aw=.8,C=54,H=50),
        k(21,src=(JAB,19.5),w=1.2,down=5,ahead=5,C=-20,H=30,L=12,ra=-2,rf=0,la=-120,lf=-10,aw=.95), k(23,src=(JAB,21),L=14,C=-24), k(27,src=(JAB,24),w=.6,L=10,aw=.5,C=0,H=40), k(31,src=(JAB,32),w=.4,down=0,ahead=0,L=3,aw=.1,C=36,H=48), k(37,src=(JAB,42),w=.35,L=0,aw=0.,C=43,H=50)], strikes=[4,8], limb=NEAR, limbs=['knee']*7+[NEAR]*6, cancel=10, **BLOW),
    # Backwards over his own head, low where he lands, and up through a jaw. nod goes once round with him.
    'takashi.backFlip': drawn([k(0,src=(FLIP,20),nod=0), k(2.5,src=(FLIP,40),w=.2,nod=-24), k(4.5,src=(FLIP,48),g=4,w=-.8,nod=-84), k(6.5,src=(FLIP,55),g=12,w=-1.,nod=-172), k(8.5,src=(FLIP,60),g=10,nod=-214), k(10.5,src=(FLIP,66),g=3,w=-.6,nod=-272), k(13,src=(FLIP,76),g='foot',w=.2,nod=-336),
        k(16,src=(FLIP,81),nod=-346), k(19,src=(CLINCH,104),w=.4,nod=-350,L=16,ra=-130,rf=-60,aw=.7,down=6), k(22,src=(CLINCH,110),w=1.3,nod=-376,L=-8,ra=16,rf=52,la=-110,lf=-40,aw=.95,down=0), k(24.5,src=(CLINCH,111),L=-12,ra=28,rf=60,nod=-378), k(29,src=(CLINCH,114),w=.6,L=-8,ra=34,rf=70,nod=-372),
        k(35,src=(CLINCH,125),w=.4,L=0,aw=.3,nod=-362), k(44,src=(CLINCH,136),w=.35,aw=0.,nod=-360)], strikes=[9], limb=NEAR, cancel=12, **BLOW),
}
# These hold him or wait for him, and no frame of theirs is a blow: written by frame of the move.
CLIPS.update({
    # His open hand, a throat, and a man at arm's length over the deck, looked at. Then the deck.
    'takashi.grip': even(132,[k(0,src=(CHOKE,26),r='open'), k(10,src=(CHOKE,35),ra=-40,rf=30,aw=.7,L=-4,w=.3), k(17,src=(CHOKE,38),ra=-90,rf=10,aw=.8,L=-6), k(22,src=(CHOKE,44),ra=-8,rf=-8,aw=.95,L=10,down=3,ahead=3,w=1.1), k(27,src=(CHOKE,46),r='fist',ra=-8,rf=-6),
        k(36,src=(CHOKE,54),ra=10,rf=18,L=4,down=4,w=.5), k(52,src=(CHOKE,84),ra=31,rf=34,L=-7,nod=-16,down=0,ahead=0,w=.35), k(70,src=(CHOKE,92),ra=32,rf=35,L=-8,nod=-18), k(88,src=(CHOKE,101),ra=38,rf=42,L=-11,nod=-16), k(98,src=(CHOKE,117),ra=-52,rf=-44,L=40,nod=18,down=12,ahead=6,w=1.1),
        k(108,src=(CHOKE,120),ra=-58,rf=-50,L=42,nod=22,w=.4), k(122,src=(CHOKE,134),ra=-100,rf=-60,aw=.4,L=8,nod=4,down=2,ahead=1,r='fist',w=.35), k(132,src=(CHOKE,144),aw=0.,L=0,nod=0,down=0,ahead=0)],
        strikes=[6], limb=NEAR, cancel=28, steps=True, **BLOW),
    # Both palms, and nothing else. Whoever strikes at them is in the air a moment later.
    'takashi.openHand': even(62,[k(0,src=(SHIELD+'block idle',1),C=43,H=50), k(5,src=(SHIELD+'block idle',6),l='open',r='open',ra=6,rf=34,la=-14,lf=34,aw=.95,C=30,L=0,w=.3), k(20,src=(SHIELD+'block idle',16),ra=8,rf=36,la=-12,lf=36), k(36,src=(SHIELD+'block idle',28)),
        k(46,src=(COVER,62),ra=-50,rf=20,la=-50,lf=10,aw=.6,C=38,l='fist',r='fist',w=.35), k(62,src=(COVER,76),aw=0.,C=43)], strikes=[1], limb=NEAR, cancel=10, **BLOW),
    # The arm that struck, a turn under it, and over the shoulder.
    'takashi.shoulderThrow': even(96,[k(0,src=(THROW,110),C=43,H=50), k(8,src=(THROW,3),ra=0,rf=6,la=8,lf=12,aw=.95,L=6,C=10,H=30,w=.9), k(17,src=(JAB,16),ra=44,rf=96,la=30,lf=80,C=104,H=96,L=14,down=10,ahead=3,w=.5), k(26,src=(JAB,17),ra=78,rf=42,la=70,lf=34,C=96,H=90,L=8,nod=6,down=3,ahead=1,w=.7),
        k(36,src=(JAB,20),ra=-44,rf=-40,la=-40,lf=-34,C=8,H=36,L=46,nod=24,down=13,ahead=6,w=1.3), k(50,src=(JAB,22),ra=-50,rf=-44,la=-46,lf=-40,L=44,nod=20,w=.4), k(72,src=(JAB,30),aw=.4,C=36,H=48,L=10,nod=4,down=3,ahead=2,w=.35), k(96,src=(JAB,42),aw=0.,C=43,H=50,L=0,nod=0,down=0,ahead=0)],
        strikes=[2], limb=NEAR, cancel=14, **BLOW),
})
