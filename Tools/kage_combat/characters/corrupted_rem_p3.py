"""Corrupted Rem, phase III, Hollow Eclipse (30 to 0 %): he hangs over the deck like a puppet. There is weight in the blow and none in the body: his legs are loose, a blow draws them along behind it, and when
it is over he hangs as if somebody had let go of him. One line for each moment that counts (corrupted_rem_lines.py), from the takes that corrupted_rem_contract.py names.

How high the game carries him is `lift` in the contract: no drawing has him up there. While he is gone (cut=True) nothing is drawn, and the new place begins on the exposure he comes back on. Arms of ink,
spears, rings, rifts and threads are live: here he is alone, and his hands command them.

Two of his moves are cut together from what is drawn here (SpriteSplices.ActFour.cs): eclipseDomain, whose first half is rem.eclipseDomain.dark on the body of phase II, and tenfoldBeats, whose ten falls of an
arm are two and a last one.
"""
from characters.corrupted_rem_contract import M
from characters.corrupted_rem_lines import AAP, AGILE, AK, B, D, MAGIC, S, T, U, again, drawn, home, k
from characters.corrupted_rem_timing import TIMING

SWIPE, DODGE, LEAP, ROAR, PUNCH, WIDE = B+'Mutant Swiping', AGILE+'Dodging', S+'Mutant Jump Attack', S+'Mutant Roaring', S+'Mutant Punch', S+'Wide Arm Spell Casting'
FLOAT, POINT, STOMP, PRAY = D+'Floating', D+'Pointing', D+'Stomp', D+'Praying'
WHEEL, FLY, JUMP, RUN, FLYK = T+'Hurricane Kick', AK+'Flying Kick', AK+'Jump', AK+'Run Forward', U+'Flying Knee Punch Combo'
QUAD, MMA, AXE, OVER, BACK = U+'Quad Punch', B+'Mma Kick(1)', B+'Flip Kick', B+'Flip Kick(1)', U+'Back Flip To Uppercut'
ONE, SKY, RINGS, DRINK, LAND, STRUCK = MAGIC+'1H cast spell 01', MAGIC+'2H Cast Spell 01', MAGIC+'2H Magic Attack 01', MAGIC+'2H Magic Attack 03', AAP+'hard landing', MAGIC+'React Large From Front'
LEFT, RIGHT, FOOT, KNEE = ('LeftHand',.5), ('RightHand',.5), 'foot', 'knee'
HIGH = 6                # how far he hangs over the deck in a blow, mm
# His legs, toes down. HANG: loose. ASIDE: the same from the side, where one would hide the other. LONG: as a hanged man's. DRAG: drawn along behind a blow. FLAT: he lies in the air. TUCK: drawn up under
# him. KNEEL: one knee down. KNEES: both. OWN: as the take has them.
HANG = dict(lt=-66,ls=-112,lb=-104,rt=-82,rs=-134,rb=-126)
ASIDE = dict(lt=-48,ls=-104,lb=-96,rt=-94,rs=-150,rb=-140)
LONG = dict(lt=-80,ls=-94,lb=-98,rt=-91,rs=-106,rb=-108)
DRAG = dict(lt=-102,ls=-138,lb=-130,rt=-130,rs=-164,rb=-156)
FLAT = dict(lt=-148,ls=-172,lb=-170,rt=-164,rs=-188,rb=-186)
TUCK = dict(lt=-16,ls=-114,lb=-92,rt=-46,rs=-138,rb=-124)
KNEEL = dict(lt=-10,ls=-92,lb=-10,rt=-98,rs=-176,rb=-150)
KNEES = dict(lt=-72,ls=-172,lb=-160,rt=-88,rs=-180,rb=-168)
OWN = dict.fromkeys(('lt','ls','lb','rt','rs','rb'))
TAKEN = dict.fromkeys(('ra','rf','la','lf'))
CLAWS, OPEN, SHUT = dict(l='hook',r='hook'), dict(l='open',r='open'), dict(l='fist',r='fist')


def spin(f):
    """How far the hurricane has turned him at its frame f: hips and chest."""
    return dict(H=-339-26.2*(f-15),C=-396-26.2*(f-15))


# What the ten are made of: the left arm up and the right one hanging; the left one down and the right one up; the right one down; and both.
LEFT_UP = dict(la=74,lf=112,ra=-112,rf=-84,C=40,H=44,L=-8,N=8,nod=20,K=14,l='open',r='hook')
LEFT_DOWN = dict(la=-28,lf=-42,ra=52,rf=72,C=82,H=60,L=18,N=-2,nod=14,K=8,l='hook',r='open')
RIGHT_UP = dict(la=-62,lf=-70,ra=84,rf=126,C=62,H=54,L=-4,N=8,nod=18,K=14,l='hook',r='open')
RIGHT_DOWN = dict(la=46,lf=70,ra=-26,rf=-40,C=-4,H=26,L=20,N=-2,nod=14,K=8,l='open',r='hook')
BOTH_UP = dict(la=82,lf=126,ra=100,rf=140,C=52,H=48,L=-22,N=-10,nod=-14,K=20,**OPEN)
BOTH_DOWN = dict(la=-34,lf=-50,ra=-52,rf=-66,C=50,H=46,L=36,N=4,nod=12,K=6,**CLAWS)

LINES = {
    # ---------------------------------------------------------------- Raikon's
    # Lying in the air along the deck, then level with the other hand, and then from above with both. Between them there is nobody.
    'rem.voidBlinkFlurry': ([k(0,src=(DODGE,10)), k(4,src=(DODGE,18),e='in',ra=-112,rf=-70,la=-104,lf=-60,L=18,N=18,nod=26,C=34,H=40,**ASIDE,up=5,w=.1), k(8,cut=True,src=(SWIPE,29),la=-206,lf=-172,ra=-70,rf=-30,C=22,H=26,L=46,N=-16,nod=-14,**FLAT,**CLAWS,up=3,w=.3), k(16,hold=True),
        k(20,src=(SWIPE,37),e='in',la=-30,lf=-20,ra=-176,rf=-164,C=78,H=50,L=50,nod=-8,up=3,w=1.3), k(24,src=(SWIPE,42),e='lin',la=6,lf=22,C=90,L=42,up=4), k(31,src=(SWIPE,46),e='out',la=58,lf=-36,ra=-118,rf=-92,C=66,L=12,N=14,nod=18,**ASIDE,up=7,w=.3),
        k(40,cut=True,src=(SWIPE,60),ra=-206,rf=-150,la=-40,lf=-96,C=34,H=40,L=-12,N=16,nod=14,K=10,**LONG,up=9,w=.2), k(47,hold=True), k(52,src=(SWIPE,68),e='in',rend=(1.75,1.25),la=-158,lf=-132,C=-24,H=2,L=30,N=-6,nod=4,K=2,**DRAG,up=HIGH,w=1.3), k(56,src=(SWIPE,70),e='lin',ra=24,rf=40,C=-34,L=20),
        k(64,src=(SWIPE,74),e='out',ra=66,rf=-28,la=-112,lf=-90,C=14,H=30,L=-4,N=12,nod=18,**HANG,up=8,w=.3), k(72,cut=True,src=(LEAP,36),ra=112,rf=138,la=98,lf=126,C=46,H=40,L=-16,N=20,nod=24,**TUCK,up=HIGH,w=.2), k(80,hold=True),
        k(88,src=(LEAP,45),e='in',claw=(1.15,.50),rend=(1.05,.62),L=38,N=-8,nod=-6,**DRAG,up=5,w=1.3), k(94,src=(LEAP,50),e='lin',la=-52,lf=-34,ra=-60,rf=-40,L=46,up=3), k(102,src=(LEAP,56),e='out',la=-66,lf=-58,ra=-80,rf=-72,L=30,N=18,nod=22,**HANG,up=4,w=.2), home(124)],
        dict(limbs={0:LEFT,1:RIGHT,2:LEFT})),
    # One hand for each rift, both for what falls out of them. And then he himself, his heel first.
    'rem.eclipseVerdict': ([k(0,src=(SKY,1)), k(7,src=(SKY,4),la=-70,lf=-30,ra=-112,rf=-80,L=8,nod=18,**HANG,w=.3), k(12,src=(SKY,9),e='in',la=70,lf=88,l='point',C=66,L=-8,N=-6,nod=-12,K=16,up=8,w=.6), k(18,hold=True), k(24,src=(SKY,12),e='in',ra=78,rf=96,r='point',la=20,lf=104,l='hook',C=18,L=-10,w=.4), k(30,hold=True),
        k(36,src=(SKY,43),e='in',la=62,lf=84,ra=116,rf=98,**OPEN,C=52,L=-20,N=-10,nod=-22,**LONG,up=9,w=.2), k(44,hold=True), k(50,src=(SKY,54),e='in',la=-26,lf=-44,ra=-150,rf=-132,**SHUT,C=70,L=18,N=4,nod=8,K=4,**ASIDE,up=5,w=1.), k(54,src=(SKY,56),e='out',L=12), k(68,hold=True),
        k(74,src=(FLY,1),la=-60,lf=20,ra=-130,rf=-40,L=24,C=44,H=60,nod=8,**TUCK,**CLAWS,up=3,w=.2), k(80,src=(FLY,7),e='out',lt=36,ls=-104,lb=-60,rt=-96,rs=-130,rb=-120,H=76,C=40,L=0,la=70,lf=110,ra=-150,rf=-70,up=14,w=.6),
        k(88,src=(FLY,11),e='in',lt=12,ls=9,lb=62,rt=-112,rs=-160,rb=-150,H=92,C=58,L=-14,K=2,nod=4,la=142,lf=158,ra=-164,rf=-136,up=18,w=1.4), k(93,src=(FLY,14),e='lin',lt=14,ls=10,up=17), k(101,src=(FLY,19),e='out',lt=-44,ls=-84,lb=-60,rt=-98,rs=-130,rb=-116,H=70,C=62,L=4,la=100,lf=40,ra=-130,rf=-110,up=9,w=.5),
        k(110,src=(FLOAT,10),**HANG,la=-88,lf=-70,ra=-112,rf=-94,H=54,L=10,N=12,nod=22,up=6,w=.2), home(132)],dict(limbs={0:FOOT})),
    # The one time he needs the floor. The first time through the cage with the back of a hand, the second time with both, as jaws shut.
    'rem.voidSpearCage': ([k(0,src=(STOMP,6)), k(9,src=(STOMP,18),rt=22,rs=-104,rb=-40,lt=-88,ls=-106,lb=-96,L=-12,N=6,nod=4,C=44,H=46,K=14,la=-128,lf=-70,ra=36,rf=84,**OPEN,up=7,w=.2), k(14,hold=True), k(18,src=(STOMP,24),e='in',rt=-54,rs=-88,rb=-2,lt=-112,ls=-150,lb=-140,up=0,L=20,nod=2,C=36,K=4,la=-146,lf=-128,ra=-132,rf=-112,**CLAWS,w=1.1),
        k(22,src=(STOMP,26),e='out',L=24,ra=-120,rf=-92), k(36,hold=True), k(43,src=(FLOAT,15),**ASIDE,L=10,N=18,nod=26,la=-110,lf=-80,ra=-112,rf=-82,up=6,w=.2), k(50,cut=True,src=(SWIPE,20),ra=14,rf=158,la=-96,lf=-60,C=74,H=54,L=4,N=0,nod=6,**HANG,up=8,w=.2), k(54,hold=True),
        k(58,src=(SWIPE,30),e='in',rend=(1.70,1.20),la=-140,lf=-110,C=-36,H=-2,L=24,**DRAG,up=HIGH,w=1.3), k(63,src=(SWIPE,32),e='lin',ra=8,rf=14,C=-46,L=18), k(70,src=(SWIPE,34),e='out',ra=14,rf=-50,la=-112,lf=-90,C=-6,H=24,L=-4,N=14,nod=20,**ASIDE,up=8,w=.2),
        k(84,cut=True,src=(WIDE,26),la=84,lf=40,ra=-122,rf=-56,**OPEN,C=52,H=46,L=-8,N=-4,nod=-4,K=12,**TUCK,up=7,w=.1), k(88,hold=True), k(92,src=(WIDE,33),e='in',claw=(1.70,1.34),rend=(1.70,1.04),**CLAWS,C=56,H=46,L=46,N=-14,nod=-8,K=2,**FLAT,up=20,w=1.4), k(97,src=(WIDE,35),e='lin',la=-22,lf=-30,ra=14,rf=24,L=50),
        k(106,src=(WIDE,40),e='out',la=-64,lf=-40,ra=-84,rf=-50,L=16,N=14,nod=22,**HANG,up=6,w=.3), home(136)],dict(limbs={0:RIGHT,1:LEFT})),
    # Jerked up by one wrist, without a sound. He comes back with his hands first.
    'rem.abyssalGuillotine': ([k(0,src=(JUMP,1)), k(8,src=(JUMP,2),e='out',ra=-120,rf=-96,la=-110,lf=-84,L=20,N=10,nod=18,**TUCK,**CLAWS,up=2,w=.1), k(14,src=(JUMP,6),e='in',ra=84,rf=92,la=-96,lf=-100,L=-8,N=20,nod=32,**LONG,up=8,w=-.9), k(18,src=(JUMP,7),e='lin'),
        k(70,cut=True,src=(LEAP,40),ra=106,rf=128,la=96,lf=118,C=52,H=40,L=-14,N=16,nod=20,**FLAT,up=6,w=-1.0), k(74,hold=True), k(78,src=(LEAP,47),e='in',claw=(1.0,.40),rend=(.95,.46),C=44,H=40,L=40,N=-10,nod=-8,**KNEEL,up=0,g='body',w=.6), k(84,src=(LEAP,52),e='lin',la=-36,lf=-8,ra=-48,rf=-16,L=42,w=1.0),
        k(92,src=(LEAP,56),e='out',L=36,N=-12,nod=-16,K=16,w=.2), k(106,hold=True), home(124)],dict(limbs={0:LEFT})),
    # He folds aside and looks at you, out of two bodies. A finger sends the one without eyes. Then a hand as a spear.
    'rem.hollowMirage': ([k(0,src=(DODGE,10)), k(5,src=(DODGE,14),L=-14,N=-10,nod=-10,C=30,la=-70,lf=-20,ra=-120,rf=-60,w=.1), k(12,src=(DODGE,21),e='in',L=18,N=0,nod=-12,K=46,H=66,C=84,la=-58,lf=-88,ra=-104,rf=-86,**OPEN,**ASIDE,up=4,w=.7), k(24,hold=True),
        k(30,src=(DODGE,24),e='in',la=4,lf=0,l='point',K=14,C=74,H=56,L=8,nod=4,ra=-116,rf=-90,**HANG,up=7,w=.6), k(36,hold=True), k(44,src=(DODGE,30),la=-60,lf=-88,l='open',C=54,L=6,N=18,nod=26,w=.1), k(52,cut=True,src=(SWIPE,27),la=176,lf=184,l='open',ra=-58,rf=10,r='hook',C=14,H=30,L=26,N=-12,nod=-12,K=6,**TUCK,up=4,w=.1), k(64,hold=True),
        k(70,src=(SWIPE,39),e='in',claw=(1.75,1.20),ra=-166,rf=-150,C=92,H=66,L=46,N=-12,nod=-4,K=2,**FLAT,up=23,w=1.5), k(75,src=(SWIPE,41),e='lin',C=96,L=50), k(83,src=(SWIPE,46),e='out',la=2,lf=-40,ra=-116,rf=-96,C=78,L=8,N=12,nod=16,**ASIDE,up=7,w=.3), home(100)],dict(limbs={0:LEFT})),
    # ---------------------------------------------------------------- Akari's
    # His hands close round something that is not there, three times, and between them he strikes: a fist, a heel, and over himself.
    'rem.eclipsePrison': ([k(0,src=(RINGS,4)), k(10,src=(RINGS,16),la=30,lf=84,ra=56,rf=104,**OPEN,C=58,L=-6,nod=2,K=12,**HANG,up=8,w=.2), k(20,src=(RINGS,38),e='in',palm=(.66,1.18),fist=(.60,1.42),C=48,L=10,nod=2,K=6,w=.8), k(36,hold=True), k(44,src=(RINGS,46),la=14,lf=-6,ra=34,rf=14,L=4,w=.3), k(48,src=(RINGS,50),e='in',la=-16,lf=34,ra=-4,rf=52,**SHUT,L=-6,nod=10,w=.1), k(54,hold=True),
        k(60,src=(QUAD,18),ra=-176,rf=-30,la=10,lf=60,C=66,H=54,L=2,nod=6,**ASIDE,up=6,w=.2), k(66,src=(QUAD,22),e='in',fist=(.95,1.30),la=-76,lf=40,C=-26,H=8,L=18,K=2,**DRAG,up=HIGH,w=1.2), k(70,src=(QUAD,24),e='lin',C=-32,L=22), k(78,src=(QUAD,27),e='out',ra=-20,rf=-76,la=14,lf=92,C=30,H=40,L=2,N=10,nod=14,**HANG,up=8,w=.3), k(84,hold=True),
        k(92,src=(MMA,12),H=10,C=10,K=2,L=6,N=4,nod=10,la=-90,lf=-40,ra=20,rf=70,lt=-82,ls=-104,lb=-94,rt=-118,rs=-156,rb=-140,up=5,w=.2), k(102,src=(MMA,19.5),e='in',H=-104,C=-62,L=-4,N=0,nod=0,rt=20,rs=15,rb=72,lt=-96,ls=-122,lb=-110,la=-130,lf=-90,ra=60,rf=20,up=12,w=1.2), k(106,src=(MMA,22),e='lin',H=-116,C=-84),
        k(114,src=(MMA,30),e='out',H=-20,C=0,L=6,N=8,nod=14,rt=-50,rs=-110,rb=-90,la=-20,lf=70,ra=10,rf=90,**OPEN,up=8,w=.3), k(120,src=(FLOAT,6),e='in',**SHUT,H=20,C=24,L=16,nod=20,la=-30,lf=60,ra=-20,rf=70,**TUCK,up=3,w=.1),
        k(126,src=(AXE,42),**OWN,**CLAWS,H=5,C=-9,L=0,N=0,nod=40,la=None,lf=None,ra=None,rf=None,up=4,w=.6), k(130,src=(AXE,38),e='lin',H=-15,C=-28,nod=100), k(135,src=(AXE,33),e='lin',H=-42,C=-24,nod=196,up=6), k(140,src=(AXE,28.5),e='lin',H=-38,C=-29,nod=268,rt=-18,rs=-22,rb=40,up=24,w=1.2),
        k(146,src=(AXE,26),e='lin',H=-26,C=-20,nod=300,rt=-36,rs=-46,rb=0,up=14), k(154,src=(AXE,20),e='out',H=20,C=20,nod=378,**HANG,la=-70,lf=-20,ra=-112,rf=-70,L=14,N=12,up=6,w=.3), home(172,nod=373)],dict(limbs={0:RIGHT,1:FOOT,2:('RightFoot',.84)})),
    # Three times somebody throws him through Kage. What he is thrown with comes second: a knee, a claw, a heel.
    'rem.voidNodeBlitz': ([k(0,src=(RUN,2)), k(4,src=(RUN,3),L=30,la=-130,lf=-110,ra=-120,rf=-90,nod=10,**ASIDE,up=5,w=.2), k(8,src=(RUN,5),e='in',L=56,N=-20,nod=-10,**FLAT,la=-172,lf=-182,ra=-164,rf=-174,C=30,H=30,up=12,w=1.4), k(12,src=(FLYK,24),e='out',L=-8,N=10,nod=14,rt=-64,rs=-140,rb=-120,lt=-96,ls=-116,lb=-104,la=-60,lf=10,ra=-130,rf=-60,H=20,C=34,up=10,w=.3),
        k(18,src=(FLYK,28),e='in',rt=24,rs=-112,rb=-66,lt=-104,ls=-136,lb=-124,H=-30,C=10,L=-12,N=6,nod=2,la=20,lf=60,ra=-150,rf=-110,up=16,w=1.2), k(23,src=(FLYK,31),e='lin',rt=30,rs=-106,L=-16), k(30,src=(FLYK,34),e='out',rt=-60,rs=-130,rb=-110,lt=-84,ls=-106,lb=-94,H=20,C=40,L=10,nod=16,la=-100,lf=-50,up=8,w=.3),
        k(36,src=(RUN,13),e='in',L=58,N=-20,nod=-10,**FLAT,la=8,lf=-10,l='hook',ra=-170,rf=-184,C=70,H=40,up=12,w=1.4), k(41,src=(SWIPE,30),e='out',L=8,N=0,nod=4,**ASIDE,la=158,lf=120,ra=-90,rf=-40,C=20,H=30,up=8,w=.2), k(46,src=(SWIPE,39),e='in',claw=(1.55,1.20),ra=-150,rf=-130,C=80,H=60,L=18,**DRAG,up=HIGH,w=1.2), k(51,src=(SWIPE,42),e='lin',la=-24,lf=-34,C=90,L=22),
        k(58,src=(SWIPE,46),e='out',la=-80,lf=-50,ra=-104,rf=-70,C=50,H=40,L=22,N=10,nod=20,**TUCK,up=3,w=.2), k(64,src=(OVER,19),**OWN,H=-10,C=-12,L=0,N=0,nod=24,**TAKEN,up=5,w=-.6), k(69,src=(OVER,26.5),e='lin',H=-6,C=4,nod=160,up=6), k(76,src=(OVER,39),e='lin',H=-37,C=-41,nod=338,rt=24,rs=20,rb=78,up=26,w=1.1), k(82,src=(OVER,41.5),e='lin',H=-60,C=-62,nod=346,rt=16,rs=10,up=22),
        k(91,src=(FLOAT,43),e='out',**HANG,H=30,C=34,la=-60,lf=-90,ra=-110,rf=-90,L=8,N=12,nod=380,up=7,w=.3), home(126,nod=373)],dict(limbs={0:KNEE,1:LEFT,2:('RightFoot',.84)})),
    # A top that somebody has wound up. His head stays on Kage as long as it can, and then it is round.
    'rem.voidCyclone': ([k(0,src=(WHEEL,1)), k(8,src=(WHEEL,3),e='out',la=-30,lf=40,ra=-150,rf=-110,C=104,H=78,L=12,N=8,nod=14,**TUCK,up=3,w=.1), k(14,src=(WHEEL,8),e='in',**OWN,**TAKEN,**spin(8),K=2,L=0,N=0,nod=4,up=24,w=.9), k(20,src=(WHEEL,14.7),e='lin',**spin(14.7),K=-358,up=28,w=1.), k(22,src=(WHEEL,15.9),e='lin',**spin(15.9)), k(32,src=(WHEEL,28.2),e='lin',**spin(28.2),K=-718,up=29),
        k(34,src=(WHEEL,29.4),e='lin',**spin(29.4)), k(44,src=(WHEEL,41.7),e='lin',**spin(41.7),K=-1078,up=30), k(46,src=(WHEEL,42.9),e='lin',**spin(42.9)), k(58,src=(WHEEL,55.3),e='lin',**spin(55.3),K=-1438,lt=18,ls=18,L=-10,up=32,w=1.2), k(64,src=(WHEEL,56),e='lin',H=-1416,C=-1470,lt=14,ls=10,up=30),
        k(72,src=(FLOAT,29),e='out',**LONG,H=-1370,C=-1352,la=12,lf=22,ra=166,rf=154,**OPEN,L=-14,N=-6,nod=-10,up=14,w=.8), k(82,hold=True), k(92,src=(FLOAT,34),**HANG,la=-70,lf=-50,ra=-112,rf=-94,L=12,N=14,nod=24,H=-1386,C=-1384,up=5,w=.1), home(110,round=-4)],dict(limbs={0:FOOT,1:FOOT,2:FOOT,3:FOOT})),
    # Over backwards, down on all fours like a thing that was dropped, and up by one claw, which the rest of him hangs from.
    'rem.hollowUpper': ([k(0,src=(BACK,34)), k(2,src=(BACK,39),e='lin',**OWN,**TAKEN,H=0,C=0,L=0,N=0,nod=-10,g='body',up=0,w=.3), k(6,src=(BACK,47),e='lin',nod=-70,C=8), k(13,src=(BACK,55.5),e='lin',nod=-176,C=-2), k(20,src=(BACK,64),e='lin',nod=-292,C=-20), k(24,src=(BACK,68),e='out',nod=-338,H=10,C=0,w=-.3),
        k(27,src=(BACK,69),e='out',K=34,nod=-376,w=.1), k(34,hold=True), k(39,src=(BACK,106),la=-164,lf=-130,l='hook',ra=-20,rf=30,C=10,H=24,L=26,N=-8,nod=-364,K=6,**TUCK,up=3,g='foot',w=.4), k(46,src=(BACK,121),e='in',claw=(1.35,1.70),ra=-150,rf=-120,C=82,H=60,L=-8,N=0,nod=-372,K=2,**DRAG,up=HIGH,w=-1.2),
        k(52,src=(BACK,123),e='lin',la=76,lf=90,C=74,L=-14,**LONG,up=9), k(60,src=(BACK,126),e='out',la=86,lf=74,ra=-104,rf=-98,C=56,H=50,L=-4,N=20,nod=-330,**LONG,up=10,w=.2), home(80,nod=-347)],dict(limbs={0:LEFT})),
    # He shuts himself round the thing in his breast, and holds it. And then he does not hold it any more.
    'rem.eclipseCollapse': ([k(0,src=(DRINK,4)), k(8,src=(DRINK,12),la=26,lf=10,ra=158,rf=170,**OPEN,L=-10,nod=-8,C=66,H=58,K=14,**LONG,up=7,w=.3), k(16,src=(DRINK,18),L=-16,nod=-18,la=34,lf=22,ra=150,rf=156,w=.6), k(24,src=(DRINK,26),e='in',la=-62,lf=38,ra=48,rf=-30,**CLAWS,L=14,N=8,nod=20,C=44,H=46,K=6,**TUCK,up=5,w=-.5), k(32,src=(DRINK,28),e='out',la=-70,lf=44,ra=54,rf=-42,L=22,N=14,nod=26,w=-.3),
        k(60,hold=True), k(64,src=(DRINK,29),e='out',la=-64,lf=40,ra=50,rf=-34,L=18,nod=4,K=26,N=-4), k(84,hold=True), k(90,src=(DRINK,28),la=-82,lf=56,ra=64,rf=-62,L=28,N=14,nod=26,K=4), k(104,hold=True), k(108,src=(DRINK,33),e='in',la=26,lf=40,ra=150,rf=136,**OPEN,L=-26,N=-14,nod=-30,C=88,H=74,K=20,lt=-70,ls=-84,lb=-92,rt=-106,rs=-126,rb=-122,up=10,w=-1.3), k(114,src=(DRINK,35),e='out',la=32,lf=52,ra=144,rf=124,L=-30,w=-.8),
        k(126,hold=True), k(136,src=(FLOAT,20),**HANG,la=-80,lf=-60,ra=-106,rf=-88,L=14,N=16,nod=26,C=58,H=52,K=4,up=6,w=.1), home(156)],{}),
    # ---------------------------------------------------------------- Takashi's
    # He points, and nothing else of him moves. Then the hand shuts.
    'rem.voidThreads': ([k(0,src=(POINT,1)), k(5,src=(POINT,8),la=-64,lf=-20,C=56,L=4,**ASIDE,up=7), k(10,src=(POINT,15),e='out',la=4,lf=1,ra=-118,rf=-96,l='point',C=72,H=56,L=-6,N=14,nod=12,K=6,**ASIDE,up=8,w=.4), k(20,src=(POINT,18),la=6,lf=4,L=-8,w=.3), k(36,hold=True), k(44,src=(POINT,18.5),N=4,nod=2,K=24,w=.1), k(56,hold=True), k(60,src=(ONE,20),e='in',la=30,lf=88,l='fist',C=84,H=62,L=-14,N=-8,nod=-8,K=10,**LONG,up=6,w=.9),
        k(66,src=(ONE,23),e='out',la=24,lf=94,L=-10,w=.5), k(78,hold=True), k(90,src=(ONE,40),la=-50,lf=-76,l='open',C=54,L=6,N=12,nod=20,**HANG,w=.2), home(112)],{}),
    # The other foot, from as high as it goes. And then a hand for each: what stands up under Kage stands up because he lifts it.
    'rem.shatteredAbyss': ([k(0,src=(STOMP,3)), k(12,src=(STOMP,18),lt=46,ls=-62,lb=-20,rt=-94,rs=-110,rb=-100,L=-22,N=-8,nod=-12,K=14,C=70,H=62,la=116,lf=84,ra=-140,rf=-90,up=9,w=.2), k(16,hold=True), k(20,src=(STOMP,24),e='in',lt=-66,ls=-90,lb=-2,rt=-118,rs=-168,rb=-156,up=0,L=30,N=-6,nod=-2,K=4,C=60,la=-96,lf=-62,ra=-150,rf=-122,**CLAWS,w=1.2), k(24,src=(STOMP,26),e='out',L=34,w=.6),
        k(40,hold=True), k(44,src=(STOMP,30),la=-70,lf=-20,l='open',C=40,L=30,w=.2), k(48,src=(WIDE,24),e='in',la=54,lf=84,l='hook',C=76,L=2,nod=-6,**DRAG,up=4,w=-.8), k(58,hold=True), k(62,ra=-76,rf=-26,r='open',C=60,L=12,src=(WIDE,26)), k(66,src=(WIDE,29),e='in',ra=70,rf=100,r='hook',la=-36,lf=20,C=6,L=-2,**ASIDE,up=6,w=-.8), k(76,hold=True),
        k(80,src=(WIDE,31),la=-60,lf=-10,ra=-50,rf=0,**OPEN,C=40,L=18,nod=8), k(84,src=(WIDE,33),e='in',la=72,lf=96,ra=104,rf=84,**CLAWS,C=54,L=-20,N=-10,nod=-20,K=16,**LONG,up=8,w=-1.), k(90,src=(WIDE,35),hold=True), home(104)],{}),
    # He hangs them up in the sky with both hands, and points. The last one he throws himself.
    'rem.voidRain': ([k(0,src=(SKY,24)), k(9,src=(SKY,32),la=-64,lf=-20,ra=-80,rf=-30,L=18,nod=18,**ASIDE,up=4,w=.1), k(18,src=(SKY,43),e='in',la=70,lf=92,ra=106,rf=86,**OPEN,L=-16,N=-10,nod=-24,K=14,**LONG,up=8,w=-.8), k(24,src=(SKY,45),e='out',la=74,lf=98,ra=102,rf=80,L=-20,w=.2), k(42,hold=True),
        k(48,src=(SKY,54),e='in',la=4,lf=0,l='point',ra=-112,rf=-84,C=74,H=56,L=10,N=4,nod=6,K=4,**DRAG,up=HIGH,w=1.), k(54,src=(SKY,56),e='out',**ASIDE,L=4,w=.4), k(84,hold=True), k(90,src=(SKY,58),N=12,nod=4,K=32,L=0,w=.2), k(122,hold=True), k(134,src=(SKY,41),ra=84,rf=128,r='open',la=-40,lf=-66,l='open',C=56,H=46,L=-14,N=-4,nod=-6,K=10,**HANG,up=8,w=.1), k(152,hold=True),
        k(158,src=(SKY,52),e='in',ra=-20,rf=-34,r='hook',la=-146,lf=-124,C=-12,H=22,L=28,N=-4,nod=6,K=2,**DRAG,up=5,w=1.2), home(168)],{}),
    # Drawn up on a string from his breast. He judges from up there, one hand and then the other, and the fifth with both; and is dropped.
    'rem.fivefoldVerdict': ([k(0,src=(FLOAT,1)), k(10,src=(FLOAT,10),L=22,N=10,nod=22,la=-100,lf=-70,ra=-110,rf=-80,**TUCK,up=2,w=.1), k(18,src=(FLOAT,15),e='in',L=-20,N=14,nod=-30,**LONG,la=-112,lf=-118,ra=-120,rf=-124,up=7,w=-.9), k(36,src=(FLOAT,24),e='out',L=-6,N=6,nod=12,K=10,**ASIDE,la=-50,lf=-10,ra=-130,rf=-104,w=.3), k(42,hold=True),
        k(48,src=(POINT,18),e='in',la=-14,lf=-18,l='point',C=74,H=56,L=6,nod=14,ra=-112,rf=-84,w=.6), k(56,hold=True), k(60,src=(POINT,30),la=64,lf=104,l='open',ra=-60,rf=-50,C=40,L=-6), k(64,src=(POINT,34),e='in',la=-30,lf=-44,l='hook',ra=-130,rf=-60,r='open',C=82,H=60,L=18,**DRAG,w=1.), k(72,hold=True), k(77,src=(FLOAT,34),ra=70,rf=110,la=-64,lf=-40,C=54,H=50,L=-8,**HANG,w=.1),
        k(82,src=(FLOAT,36),e='in',ra=-28,rf=-42,r='hook',la=-120,lf=-60,C=-10,H=20,L=20,**ASIDE,w=1.), k(88,hold=True), k(92,src=(FLOAT,38),la=18,lf=134,l='hook',C=30,L=0), k(97,src=(FLOAT,40),e='in',la=-8,lf=-14,ra=-140,rf=-110,C=88,H=64,L=12,**DRAG,w=1.), k(102,hold=True), k(106,src=(FLOAT,42),ra=10,rf=140,C=60,L=0), k(110,src=(FLOAT,43),e='in',ra=-6,rf=-10,la=-130,lf=-100,C=-20,H=10,L=14,**HANG,w=1.),
        k(116,src=(FLOAT,45),la=80,lf=124,ra=98,rf=136,**OPEN,C=50,H=46,L=-20,N=-6,nod=-8,**TUCK,w=.1), k(122,src=(FLOAT,47),e='in',la=-36,lf=-52,ra=-52,rf=-66,**CLAWS,L=30,N=0,nod=10,**DRAG,up=5,w=1.2), k(128,hold=True), k(134,src=(LAND,3),la=40,lf=70,ra=60,rf=96,**OPEN,L=10,N=14,nod=30,**LONG,w=-1.1),
        k(140,src=(LAND,7),e='in',la=-76,lf=-42,ra=-92,rf=-56,L=36,N=14,nod=26,lt=-36,ls=-112,lb=-62,rt=-78,rs=-150,rb=-120,up=1,w=.5), k(146,hold=True), k(154,L=31,nod=20,w=.1), k(160,L=35,nod=25), home(176)],dict(frozen=True)),
    # His own claw first. Then he lifts both arms, and what stands behind him lifts both of its. One falls, the other sweeps.
    'rem.shadowTitanClaw': ([k(0,src=(PUNCH,2)), k(14,src=(PUNCH,7),ra=-188,rf=-150,la=10,lf=50,C=66,H=56,L=6,nod=8,**ASIDE,**CLAWS,up=5,w=.1), k(22,hold=True), k(28,src=(PUNCH,10),e='in',rend=(1.60,1.20),la=-130,lf=-80,C=-34,H=-4,L=24,nod=4,**DRAG,up=HIGH,w=1.3), k(33,src=(PUNCH,12),e='lin',ra=-16,rf=-22,C=-46,L=28),
        k(40,src=(WIDE,24),e='in',la=58,lf=84,ra=120,rf=96,**OPEN,C=58,H=52,L=-22,N=-8,nod=-16,K=16,**LONG,up=9,w=-.9), k(54,hold=True), k(62,src=(WIDE,31),e='in',ra=-24,rf=-28,r='fist',la=76,lf=112,C=-2,H=26,L=26,N=0,nod=6,K=4,**TUCK,up=4,w=1.1), k(70,hold=True), k(77,src=(WIDE,36),la=-176,lf=-146,l='open',ra=-96,rf=-50,r='hook',C=8,H=20,L=30,N=-6,nod=-4,**ASIDE,up=4,w=.2),
        k(84,src=(WIDE,40),e='in',la=-24,lf=-16,ra=-160,rf=-130,C=92,H=70,L=44,N=-10,**FLAT,up=5,w=1.3), k(89,src=(WIDE,42),e='lin',la=10,lf=24,C=100,L=34,up=7), home(110)],dict(limbs={0:RIGHT})),
    # ---------------------------------------------------------------- once, at 15 %
    'rem.tenfoldEclipse': ([k(0,src=(FLOAT,1)), k(9,src=(FLOAT,6),e='out',L=34,N=16,nod=28,la=-40,lf=100,ra=-50,rf=110,**TUCK,up=2,w=.1), k(13,hold=True), k(20,src=(FLOAT,15),e='in',L=-22,N=10,nod=-32,la=-112,lf=-120,ra=-124,rf=-130,**LONG,**OPEN,up=7,w=-1.2), k(30,src=(FLOAT,20),e='out',L=-10,N=4,nod=-6,la=20,lf=50,ra=160,rf=134,K=12,w=-.2),
        k(36,src=(FLOAT,24),e='in',la=76,lf=98,ra=96,rf=80,**SHUT,L=-16,nod=-16,w=.3), k(44,hold=True), k(56,src=(FLOAT,30),**LEFT_UP,**HANG,w=.1), k(90,hold=True)],dict(settle=False)),
    'rem.tenfoldSpent': ([k(0,src=(LAND,1),**BOTH_DOWN,**DRAG,up=HIGH), k(6,src=(LAND,3),la=50,lf=80,ra=70,rf=104,**OPEN,L=8,N=16,nod=32,**LONG,w=-1.3), k(14,src=(LAND,8),e='in',**KNEEL,g='body',up=0,L=20,N=6,nod=14,la=-46,lf=-10,ra=-66,rf=-18,**CLAWS,w=.8), k(19,src=(LAND,11),e='out',L=26,N=14,nod=26,w=.2), k(34,hold=True), k(42,src=(LAND,14),L=20,N=4,nod=8,K=14), k(60,hold=True),
        k(74,src=(LAND,42),L=6,N=22,nod=34,**ASIDE,up=3,g='foot',la=-82,lf=-70,ra=-104,rf=-90,w=.1), k(98,src=(FLOAT,20),**HANG,L=-4,N=8,nod=16,up=7,w=.3), home(110)],dict(enter=False)),
    # There is a face under it. He looks for whoever that was. As he is pulled up again, his head hanging, the mask has closed over it (his Idle has it).
    'rem.tenfoldBroken': ([k(0,src=(STRUCK,5),**BOTH_DOWN,**DRAG,up=HIGH), k(4,src=(STRUCK,10),e='out',L=-26,N=-16,nod=-46,K=10,la=34,lf=70,ra=130,rf=104,**OPEN,lt=-58,ls=-84,lb=-70,rt=-104,rs=-126,rb=-112,up=8,w=-1.3), k(14,src=(STRUCK,12),e='out',L=-32,nod=-54,la=20,lf=44,ra=140,rf=126,w=-.3), k(23,src=(LAND,3),L=-6,N=14,nod=10,la=60,lf=96,ra=84,rf=112,**LONG,up=6,w=-1.3),
        k(30,src=(LAND,8),e='in',**KNEES,g='body',up=0,L=14,N=10,nod=24,C=62,H=54,la=-62,lf=-8,ra=-90,rf=-22,w=.9), k(36,src=(LAND,11),e='out',L=20,N=14,nod=32,la=-70,lf=-12,ra=-98,rf=-26,w=.1), k(56,hold=True), k(68,src=(LAND,14),L=2,N=-4,nod=-4,K=38), k(92,hold=True), k(104,src=(LAND,36),L=-4,N=-6,nod=-14,K=8,la=-80,lf=-32), k(126,hold=True), k(136,src=(LAND,14),L=14,N=12,nod=24,K=16,la=-72,lf=-20), k(150,hold=True), home(170)],
        dict(enter=False,maskless=[False]+[True]*76+[False]*8)),
}
CLIPS = {name:drawn(name,keys,'eclipse',still=True,**more) for name,(keys,more) in LINES.items()}

# The domain. Until the world goes dark he is still the one of phase II, in prayer; who hangs there when it is light again is this one.
CLIPS['rem.eclipseDomain.dark'] = drawn('rem.eclipseDomain.dark',[k(0,src=(PRAY,1)), k(10,src=(PRAY,8),palm=(.30,1.20),fist=(.29,1.22),**OPEN,L=12,N=8,nod=28,F=11,B=11,R=.97,H=66,C=76,K=22,w=.1), k(22,hold=True), k(32,src=(PRAY,20),L=20,N=12,nod=40,R=.95), k(36,hold=True), k(40,src=(FLOAT,10),p=0,**LONG,L=-14,N=-6,nod=-22,up=5,w=-.5),
    k(50,src=(FLOAT,15),la=-96,lf=-100,ra=-110,rf=-112,L=-20,N=6,nod=-34,up=8,w=.1), k(72,hold=True)],'arise',move=M('',74),still=True,settle=False)
CLIPS['rem.eclipseDomain'] = drawn('rem.eclipseDomain',[k(0,src=(WIDE,24),la=16,lf=26,ra=164,rf=154,**OPEN,**LONG,L=-22,N=-6,nod=-8,K=40,H=78,C=92,up=10,w=1.2), k(4,src=(WIDE,26),e='out',L=-26,la=20,lf=34,w=.6), k(14,hold=True), k(18,src=(ROAR,22),la=-50,lf=104,ra=-62,rf=114,L=34,N=10,nod=26,K=14,C=46,H=48,**TUCK,up=4,w=-.4),
    k(22,src=(ROAR,35),e='in',la=8,lf=40,ra=158,rf=128,L=6,N=-12,nod=-26,K=24,C=80,H=66,**DRAG,up=8,w=1.3), k(27,src=(ROAR,39),e='out',L=-6,nod=-36,la=16,lf=52,w=1.), k(32,src=(ROAR,42),L=0,nod=-32,w=1.2), k(37,src=(ROAR,44),L=-8,nod=-38,w=.9), k(42,hold=True), k(54,src=(FLOAT,20),**HANG,L=8,N=14,nod=24,la=-76,lf=-58,ra=-108,rf=-90,K=2,C=58,H=52,up=6,w=.1), home(76)],
    'eclipse',move=M('',76),still=True,enter=False)
# The ten: exposures 0 the left arm up, 1 and 2 it falls, 3 the right one up, 4 and 5 it falls, 6 the left one up again; 7 is 3 once more, 8 and 9 both rise, 10 and 11 they fall, 12 and on they have fallen.
CLIPS['rem.tenfoldBeats'] = drawn('rem.tenfoldBeats',[k(0,src=(FLOAT,30),**LEFT_UP,**HANG,up=HIGH,w=.1), k(4,src=(FLOAT,33),e='in',**LEFT_DOWN,**DRAG,w=1.2), k(6,src=(FLOAT,35),**RIGHT_UP,**ASIDE,w=.2), k(10,src=(FLOAT,38),e='in',**RIGHT_DOWN,**DRAG,w=1.2), k(12,src=(FLOAT,40),**LEFT_UP,**HANG,w=.2), k(14,cut=True,src=(FLOAT,35),**RIGHT_UP,**ASIDE,w=.1),
    k(18,src=(FLOAT,44),**BOTH_UP,**TUCK,w=-.3), k(22,src=(FLOAT,47),e='in',**BOTH_DOWN,**DRAG,w=1.4), k(24,src=(FLOAT,48),L=40,w=.5), k(28,hold=True)],'eclipse',move=M('',28),still=True,frozen=True,enter=False,settle=False)
# The renderer spreads the drawings by these: what is drawn of a move that is cut together, and not how long the move is.
TIMING['moves'].update({'rem.eclipseDomain.dark':[74,[]],'rem.eclipseDomain':[76,[]],'rem.tenfoldBeats':[28,[]]})


# What he has from the phases before, out of Amma's lines: the same blows, and nothing under his feet. AFTER: what this body does with a line of hers, by its frame. His legs, how high he hangs, and a hand that
# was not a claw then.
PLANTED = ('F','B','R','p','fw','dn')
AFTER = {
    'rem.clawRend': {0:dict(**HANG), 5:dict(**ASIDE,up=5,L=16), 9:dict(**TUCK,up=4,L=24), 13:dict(**DRAG,up=HIGH), 21:dict(**LONG,up=9), 25:dict(**TUCK,up=9), 28:dict(**FLAT,up=20,L=34,N=-8,sh=(.35,.95)), 32:dict(up=17,L=38,la=-18,lf=-20), 37:dict(**ASIDE,up=5,L=22,N=10,nod=14)},
    'rem.twinImpale': {0:dict(**HANG), 5:dict(**ASIDE,up=7), 13:dict(**DRAG,up=HIGH), 20:dict(**TUCK,up=5,L=12), 23:dict(**DRAG,up=5,L=22), 29:dict(**TUCK,up=3,L=30), 33:dict(**LONG,up=12), 42:dict(**TUCK,up=4,L=26), 56:dict(**FLAT,up=14,L=32), 67:dict(**ASIDE,up=6,L=16,N=12,nod=16)},
    'rem.voidRoar': {0:dict(**HANG), 5:dict(**ASIDE), 13:dict(**TUCK,up=3,L=40,nod=30), 16:dict(L=43), 18:dict(L=41), 20:dict(L=45,nod=34), 22:dict(lt=-70,ls=-84,lb=-92,rt=-106,rs=-126,rb=-122,up=10,L=10), 25.5:dict(L=4), 31:dict(L=-16), 36:dict(L=-12), 42:dict(**HANG,L=10,N=14,nod=20,up=6)},
}


def afloat(name):
    """Her lines on this body. Each change of AFTER goes to the line nearest its frame, so that she may move a line by a little."""
    def change(keys):
        laid = {}
        for frame,fields in AFTER[name].items():
            laid.setdefault(min((f for f,_ in keys),key=lambda f: abs(f-frame)),{}).update(fields)
        return [(frame,{**{a:v for a,v in fields.items() if a not in PLANTED and a not in OWN},**laid.get(frame,{})}) for frame,fields in keys]
    return change


from characters import corrupted_rem_p1, corrupted_rem_p2
CLIPS.update(again('eclipse',{**corrupted_rem_p1.LINES,**corrupted_rem_p2.LINES},{name:afloat(name) for name in AFTER}))
