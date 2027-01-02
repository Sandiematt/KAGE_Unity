"""Takashi in Infinite Silence, 33 % to the end, with the verdict, and his rage art in both stances it may come in. He is cold here: almost no motion, and then all of it at once.
One line for each moment that counts (takashi_lines.py), from the takes that takashi_contract.py names."""
from characters.takashi_lines import D, DRAW, GS, IDLE, INWARD, MAGIC, OUTWARD, SHEATHE, SS, T, drawn, hand, home, k, tip
from characters.takashi_contract import SPEED
from characters.takashi_timing import TIMING
from characters.takashi_sword import counter, ELBOWS, FIST, FOOT, IAI, TRAIL
from characters.takashi_susanoo import left

PRAY, FLOAT, POINT, STOMP = (D+n for n in ('Praying','Floating','Pointing','Stomp'))
SLASH, RISE, CAST, LEAP = GS+'slash', GS+'slash (2)', GS+'casting', GS+'jump attack'
SPIN, CHOKE, ELBOW, KNEES, HURRICANE, BLOCK = (T+n for n in ('Great Sword High Spin Attack','Superhuman Choke Lift','Illegal Elbow Punch','Knee Jabs To Uppercut','Hurricane Kick','Body Block'))
AREA, SPRINT, CROUCH, PALM = MAGIC+'2H Magic Area Attack 01', MAGIC+'Sprint Forward', MAGIC+'Idle To Crouch', MAGIC+'1H Magic Attack 01'
HEEL, PUNCHES, THRUST, HURT = 'Capoeira/meia lua de compasso', 'Unarmed/Punch To Elbow Combo', 'Agile/Thrust Slash', GS+'impact (3)'
SEAL = dict(**hand(.55,1.33),**left(.33,1.33),l='open',rr='open')           # both palms before his breast
# The burning sword low behind him, and the other arm straight at Kage.
AIMED = dict(ra=-140,rf=-120,b=-150,r=1,la=4,lf=6,l='point')


def clip(name, keys, **more):
    return drawn('takashi.'+name,keys,'domain',**more)


def back(t, **more):
    return home(t,stance='domain',**more)


CLIPS = {
    # The giant falls in on him. His palms meet, he leaves the deck, and when he stands again it is his.
    'takashi.domainExpansion': clip('domainExpansion',[k(0,src=(IDLE,1)), k(10,src=(PRAY,1),ra=-130,rf=-20,la=-50,lf=10,L=4,C=46,F=21,B=24,R=.96,w=1.1), k(22,hold=True), k(34,src=(PRAY,8),**SEAL,F=15,B=18,R=.985,L=-9,C=48,nod=0,w=.15), k(78,hold=True), k(86,src=(FLOAT,26),p=0,g='body',air=1,H=40,C=44,L=-11,w=.5), k(90,src=(FLOAT,28),e='out',L=-13,nod=-4,w=.35), k(104,hold=True),
        k(109,src=(FLOAT,33),**hand(.30,1.16),la=-70,lf=-20,l='loose',rr='grip',L=-10), k(114,src=(FLOAT,38),e='in',rr='fist',ra=40,rf=66,b=66,c='hand',L=-9,w=.8), k(120,src=(IDLE,1),p=1,g='foot',air=0,H=50,F=22,B=25,R=.955,ra=10,rf=40,b=40,L=-4,w=.6), back(137)],start='susanoo',look=True),
    'takashi.solarCuts': clip('solarCuts',[k(0,src=(IDLE,1)), k(8,src=(INWARD,5),ra=164,rf=100,b=126,la=-24,lf=14,H=54,C=62,L=-10,F=25,B=30,R=.955,w=.5), k(12,src=(INWARD,8),e='out',ra=160,rf=106,b=134,C=66,L=-13), k(17,src=(INWARD,14),e='in',**tip(2.4,1.36,4),**TRAIL,H=42,C=10,L=8,F=31,B=36,R=.985,w=1.3), k(19.5,src=(INWARD,16),e='lin',**tip(2.4,1.08,-10),C=0,L=11), k(25,src=(INWARD,23),e='out',ra=-46,rf=-70,b=-32,C=-8,L=12,w=.8),
        k(31,src=(OUTWARD,22),ra=-66,rf=-130,b=-10,y=-176,r=1,C=-24,L=8,F=26,B=31,R=.955,w=.5), k(36,src=(OUTWARD,26),e='in',**tip(2.6,1.3,3),y=-24,r=.1,**TRAIL,H=46,C=24,L=10,F=32,B=37,R=.985,w=1.4), k(38.5,src=(OUTWARD,28),e='lin',**tip(2.72,1.3,0),y=2,r=0,C=34,L=10), k(46,src=(OUTWARD,31),ra=150,rf=150,b=60,y=10,C=66,L=-4,w=.8),
        k(52,src=(SLASH,14),ra=128,rf=104,b=118,y=0,h='both',la=90,lf=100,C=54,H=46,L=-15,F=27,B=32,R=.955,w=.5), k(58,src=(SLASH,18),e='in',h='right',**tip(2.05,1.05,-10),**TRAIL,H=44,C=26,L=9,F=34,B=39,R=.965,w=1.6), k(61.5,src=(SLASH,21),e='lin',**tip(2.23,0.69,-22),C=20,L=6), k(69,src=(SLASH,24),e='out',ra=-50,rf=-60,b=-31,C=18,L=-5,R=.95,w=.6), k(76,hold=True), back(94)]),
    # He points, and is still. Where he has pointed it opens.
    'takashi.infiniteCuts': clip('infiniteCuts',[k(0,src=(IDLE,1)), k(12,src=(POINT,14),ra=-160,rf=-100,b=-60,la=-120,lf=50,l='point',F=17,B=20,R=.985,L=-8,C=44,w=.35), k(24,src=(POINT,30),e='out',**AIMED,C=66,L=-10,w=.2), k(62,hold=True), k(69,src=(POINT,48),la=-44,lf=-30,ra=-150,rf=-110,b=-110,L=-8,C=54,w=.5), k(76,src=(POINT,60),la=-70,lf=-60,l='fist',ra=-170,rf=-70,b=-30,r=0,C=46), back(86), k(98,hold=True)]),
    'takashi.fracturedHorizon': clip('fracturedHorizon',[k(0,src=(IDLE,1)), k(8,src=(STOMP,10),p=.3,ra=-170,rf=-120,b=196,r=1,la=-30,lf=10,H=20,C=14,L=-4,w=.4), k(18,src=(STOMP,18),p=0,ra=-170,rf=-140,b=190,la=-10,lf=30,l='open',H=-24,C=-24,L=-10,K=0), k(24,src=(STOMP,20),e='out',H=-34,C=-33,L=-12), k(30,src=(STOMP,25),e='in',ra=-150,rf=-140,la=-140,lf=-120,l='fist',H=-50,C=-44,L=4,nod=8,w=1.5), k(34,src=(STOMP,28),e='out',L=6,nod=10,w=.8), k(68,hold=True),
        k(78,src=(STOMP,42),p=.4,H=22,C=17,ra=-160,rf=-60,b=30,r=0,la=-70,lf=-60,L=-4,nod=0,K=2), back(94)]),
    'takashi.flashStep': clip('flashStep',[k(0,src=(DRAW,10),**IAI), k(10,src=(DRAW,11),e='out',L=17,R=.935,C=20,nod=8), k(18,hold=True), k(22,src=(SPRINT,3),p=.2,L=14,C=10,H=30,bd=3,w=1.9), k(26,src=(SPRINT,4),p=.3,L=12), k(30,src=(DRAW,19),e='in',p=1,c='hand',bd=10,**tip(2.5,1.24,4),y=-34,**TRAIL,H=46,L=14,C=16,F=36,B=41,R=.985,w=1.9), k(33,src=(DRAW,21),e='lin',**tip(2.64,1.3,0),y=-2,C=32,L=14),
        k(41,src=(DRAW,24),e='out',ra=-18,rf=8,b=6,y=36,C=68,L=5,nod=0,w=1.), back(85)]),
    'takashi.solarCleave': clip('solarCleave',[k(0,src=(IDLE,1)), k(10,src=(SPIN,1),p=.6,ra=176,rf=196,b=8,y=168,la=-10,lf=30,H=40,C=62,L=4,w=.6), k(16,src=(SPIN,2),e='out',C=66,y=174), k(22,src=(SPIN,5),e='in',p=.35,**tip(2.3,.98,3),y=24,**TRAIL,H=-6,C=12,L=8,w=1.3), k(25.5,src=(SPIN,7),e='lin',p=.15,**tip(2.28,.9,-4),y=-10,H=-23,C=-14),
        k(31,src=(SPIN,16),p=0,ra=-40,rf=-60,b=6,y=-130,H=-89,C=-76,L=0,K=-64), k(34.5,src=(SPIN,24),e='lin',ra=-10,rf=0,y=-230,b=10,H=-212,C=-215,K=-205,L=-2), k(38,src=(SPIN,29),e='lin',**tip(2.5,1.1,6),y=-338,H=-292,C=-326,K=-340,L=2), k(41,src=(SPIN,31),e='lin',**tip(2.4,1.18,6),y=-364,H=-318,C=-350,K=-358),
        k(50,src=(SPIN,31.5),ra=128,rf=104,b=112,y=-360,h='both',H=-320,C=-312,L=-14,w=.8), k(54,e='out',src=(SPIN,32),b=120,ra=132,rf=108,L=-16), k(60,src=(SPIN,35),e='in',h='right',**tip(2.2,.94,-10),H=-349,C=-350,L=0,w=1.6), k(63.5,src=(SPIN,38),e='lin',**tip(2.24,.52,-22),C=-340,L=-5), k(72,src=(SPIN,41),e='out',b=-31,ra=-50,rf=-60,C=-332,L=-11,w=.7),
        back(101,H=-310,C=-317,K=-358,y=-360)]),
    # Out of the sun.
    'takashi.sunfall': clip('sunfall',[k(0,src=(IDLE,1)), k(12,src=(LEAP,14),p=.5,ra=110,rf=80,b=80,la=-20,lf=10,H=-20,C=0,L=8,F=22,B=25,R=.90,w=.2), k(18,src=(LEAP,17),e='in',p=0,g='body',air=1,ra=118,rf=98,b=104,H=-198,C=-205,K=-190,L=-4,w=.7), k(30,src=(LEAP,24),e='lin',ra=130,rf=106,b=120,h='both',la=100,lf=100,H=-290,C=-274,K=-280,L=-8,w=1.), k(42,src=(LEAP,28),e='out',ra=136,rf=110,b=134,H=-338,C=-314,K=-358,L=-16),
        k(50,src=(LEAP,33),e='in',h='right',air=0,g='foot',p=.8,F=32,B=36,R=.965,**tip(1.85,.86,-14,near=(.1,1.3)),**TRAIL,H=-364,C=-350,L=12,w=1.9), k(53.5,src=(LEAP,35),e='lin',**tip(2.05,.44,-25,near=(.1,1.25)),p=1,C=-346,L=14,R=.945), k(61,src=(SLASH,24),e='out',p=1,ra=-52,rf=-62,b=-30,H=-320,C=-342,L=-5,R=.94,w=.7), k(78,hold=True), back(113,H=-310,C=-317,K=-358)]),
    # The elbow, and the heel that follows it over his own head.
    'takashi.voidHeel': clip('voidHeel',[k(0,src=(IDLE,1)), k(9,src=(PUNCHES,34),p=.9,ra=150,rf=-10,b=-8,y=172,la=-20,lf=50,C=60,H=46,L=-4,F=23,B=28,R=.97), k(18,src=(ELBOW,19),e='in',p=1,ra=6,rf=172,b=-14,y=180,la=-110,lf=-140,C=-14,H=40,L=8,F=31,B=34,R=.985,w=1.), k(20.5,src=(ELBOW,21),e='lin',ra=14,rf=176,C=-34,L=10),
        k(28,src=(HEEL,24),p=.3,H=74,C=46,K=20,ra=-150,rf=-170,b=-4,y=184,la=-60,lf=-10,L=6,w=.6), k(35,src=(HEEL,31),p=0,H=154,C=172,K=150,b=10,y=180,L=44), k(42,src=(HEEL,35.5),e='lin',H=218,C=235,K=236,L=62,rt=28,rs=28,la=-80,lf=-40,w=1.3), k(45,src=(HEEL,37),e='lin',H=236,C=247,K=260,rt=31,rs=31,L=62), k(53,src=(HEEL,42),e='lin',H=306,C=273,K=330,rt=None,rs=None,L=30,y=200,w=.9), k(60,src=(HEEL,47),H=365,C=331,K=362,y=270,ra=-130,rf=-110,L=8), k(68,src=(HEEL,51),p=.6,H=400,C=380,ra=-150,rf=-60,y=340,la=-70,lf=-60,L=0), back(78,H=410,C=403,K=362,y=360), k(90,hold=True)],limbs={0:ELBOWS,1:FOOT}),
    # The sword over his head, and into the mirror.
    'takashi.kneelingSun': clip('kneelingSun',[k(0,src=(IDLE,1)), k(12,src=(CAST,16),p=.4,ra=40,rf=70,b=40,la=30,lf=60,h='both',L=-4,C=40,H=36,w=.3), k(18,src=(CAST,26),p=.2,ra=62,rf=80,b=-30,la=58,lf=78,L=-8), k(22,src=(CAST,40),e='out',p=0,ra=68,rf=86,b=-84,la=64,lf=84,L=-10,C=36,H=30,nod=-6,w=.5), k(32,src=(CAST,50),ra=74,rf=92,b=-86,L=-14,nod=-8),
        k(40,src=(AREA,41),e='in',g='body',**hand(.58,.98,near=(.16,1.02)),la=-40,lf=10,b=-86,st=1,L=-22,C=30,H=34,nod=10,w=1.8), k(44,src=(AREA,44),e='out',nod=16,L=-20), k(74,hold=True,w=.4), k(82,src=(AREA,54),st=0,g='foot',ra=-30,rf=20,b=-62,h='right',L=-8,nod=6), k(89,src=(AREA,64),p=.5,ra=-80,rf=-20,b=-30,L=-4,C=40,H=44,w=.5), back(99), k(106,hold=True)]),
    # The burning sword up at the sky in one hand, the other low and open: all of it is his. Then down, level, at Kage, and he holds it there until the last has fallen.
    'takashi.swordRush': clip('swordRush',[k(0,src=(IDLE,1)), k(9,src=(CAST,14),p=.7,ra=24,rf=64,b=58,la=-60,lf=-10,l='loose',F=20,B=24,R=.97,L=-3,C=42,H=40,w=.3), k(18,src=(CAST,40),e='out',p=1,ra=70,rf=86,b=87,la=-74,lf=-34,l='open',F=18,B=21,R=.99,L=-13,C=38,H=36,nod=-9,w=.7),
        k(40,hold=True,w=.9), k(44,src=(CAST,46),ra=78,rf=98,b=104,L=-16,nod=-10), k(49,src=(SLASH,20),e='in',**tip(2.72,1.46,2),la=-128,lf=-70,l='loose',H=48,C=24,L=8,F=33,B=38,R=.965,nod=0,w=1.6), k(54,e='out',src=(SLASH,21),**tip(2.66,1.42,1),L=6,w=.8), k(146,hold=True,w=.5),
        k(152,ra=-30,rf=6,b=-8,L=2,w=.9), back(164)]),
    'takashi.palm': clip('palm',[k(0,src=(IDLE,1)), k(8,src=(PALM,16),ra=-166,rf=-140,b=-168,r=1,la=-150,lf=40,l='open',C=14,L=-6,F=23,B=28,R=.97), k(17,src=(PALM,26),e='in',b=-160,**left(.70,1.34),C=66,H=52,L=8,F=31,B=35,R=.985,w=1.2), k(19.5,src=(PALM,28),e='lin',**left(.73,1.34),C=70,L=10), k(28,src=(PALM,34),e='out',C=66,L=8,w=.6), k(40,src=(PALM,52),b=-60,r=0,C=50,L=0), back(52)],limbs={0:('LeftHand',.8)},kind='palm'),
    'takashi.risingSun': clip('risingSun',[k(0,src=(IDLE,1)), k(8,src=(RISE,68),ra=-140,rf=-150,b=-24,y=172,la=-10,lf=10,H=48,C=60,L=14,F=29,B=33,R=.945,nod=-4,w=.4), k(13,e='out',src=(RISE,72),L=16,b=-28,y=176), k(17,src=(RISE,76),e='in',ra=-60,rf=-30,b=-4,y=40,**TRAIL,C=40,L=8,R=.97,w=1.2),
        k(19,src=(RISE,78),e='lin',**tip(1.46,2.42,47),y=0,C=30,L=-2,nod=-10,F=30,B=31,R=.985), k(22.5,src=(RISE,81),e='lin',**tip(1.45,2.72,58),C=38,L=-8,nod=-14), k(30,src=(RISE,85),e='out',ra=62,rf=84,b=84,C=52,L=-14,nod=-16,w=.9), k(42,hold=True), back(70)]),
    'takashi.lastClick': clip('lastClick',[k(0,src=(IDLE,1)), k(7,src=(SHEATHE,12),ra=10,rf=70,b=104,C=44,L=-6,la=-60,lf=-30), k(14,src=(SHEATHE,18),ra=-50,rf=20,b=190,l='saya',C=40,L=-3,nod=6), k(20,src=(SHEATHE,25),ra=-6,rf=8,b=197,C=18,L=2,nod=8), k(24,src=(SHEATHE,29),c='back',rr='grip',bd=11,b=196,C=20,L=3), k(40,src=(SHEATHE,36),e='lin',bd=3,C=30,L=0,nod=8), k(43,src=(SHEATHE,38),e='in',bd=0,C=32,L=-2,nod=4),
        k(49,src=(DRAW,10),**IAI), k(55,src=(DRAW,11),L=16,R=.94,nod=7), k(74,hold=True), k(80,src=(DRAW,14),bd=11,C=18,L=8,R=.955), k(82,src=(DRAW,18),c='hand',rr='fist',l='fist',ra=-4,rf=8,b=196,bd=0,la=-80,lf=-70), k(86,src=(DRAW,24),ra=70,rf=92,b=88,C=46,L=-4,F=25,B=28,nod=0), back(91)]),

    # ---- the verdict
    'takashi.verdict': clip('verdict',[k(0,src=(IDLE,1)), k(16,src=(FLOAT,18),p=.6,ra=-160,rf=-110,b=-70,la=-110,lf=-90,l='loose',F=16,B=18,R=.95,L=2,C=44,w=.15,sm=.8), k(24,src=(FLOAT,24),p=0,g='body',air=1,H=38,C=42,L=-8,b=-100,w=.3,sm=.6), k(48,src=(FLOAT,31),ra=-150,rf=-130,b=-122,r=1,la=-120,lf=-100,L=-13,nod=6,w=.2,sm=.35), k(72,hold=True), k(78,src=(FLOAT,36),la=-96,lf=30,l='point',C=52,nod=4), k(84,src=(FLOAT,37),e='out',**AIMED,C=66,L=-11,nod=5), k(110,hold=True)],settle=False),
    # His finger goes across five times.
    'takashi.verdictCuts': clip('verdictCuts',[k(0,src=(FLOAT,37),p=0,g='body',air=1,H=38,**AIMED,C=66,L=-11,nod=5,w=.2,sm=.35), k(34,hold=True), *(x for t,a in ((42,-30),(60,30),(75,-30),(88,30),(100,-40)) for x in (k(t-4,la=4-a*1.1,lf=6-a*1.5,L=-14,C=60), k(t,e='in',la=4+a*.8,lf=6+a*1.1,L=-7,C=72), k(t+4,e='out',la=4+a*.9,lf=6+a*1.25), *([k(t+7,hold=True)] if t<100 else [])))],enter=False,settle=False),
    'takashi.erasure': clip('erasure',[k(0,src=(DRAW,10),**{**IAI,'w':.15}), k(8,src=(DRAW,11),e='out',L=17,R=.93,C=20,nod=9), k(28,hold=True), k(32,src=(DRAW,13),L=24,C=10,F=38,B=31,R=.95,bd=4,w=2.), k(40,src=(DRAW,19),e='in',c='hand',bd=10,**tip(2.6,1.24,4),y=-34,**TRAIL,L=14,C=16,F=36,B=41,R=.985,w=2.), k(43,src=(OUTWARD,28),e='lin',**tip(2.75,1.34,0),y=-2,C=32,L=14),
        k(52,src=(OUTWARD,32),e='out',ra=-18,rf=8,b=6,y=36,C=68,L=5,nod=0,w=1.), k(76,hold=True,w=.4), back(98)]),
    'takashi.verdictBroken': clip('verdictBroken',[k(0,src=(HURT,12),p=0,g='body',air=1,H=40,C=44,ra=-20,rf=20,b=30,la=-10,lf=40,l='loose',L=-6,nod=-14,w=-.8), k(7,src=(CROUCH,12),air=0,ra=10,rf=40,b=-50,L=6,nod=6,w=.9), k(14,src=(CROUCH,27),e='in',**hand(.56,.92,near=(.14,1.0)),b=-84,st=1,la=-50,lf=0,h='both',L=6,C=34,nod=24,w=.6), k(20,src=(CROUCH,30),e='out',L=10,nod=32,w=.25), k(92,hold=True), k(102,src=(CROUCH,16),p=.3,st=0,g='foot',h='right',ra=-20,rf=20,b=-56,la=-70,lf=-60,L=2,nod=12,C=40,H=46), back(118)],enter=False),
}


def caught(stance):
    """Coiled over the sword in its scabbard, and then his shoulder, with three metres of deck behind it."""
    return drawn('takashi.rageCatch',[k(0,src=(DRAW,10),**IAI), k(6,src=(DRAW,11),e='out',L=17,R=.925,F=29,B=38,C=14,nod=10,w=.4), k(20,hold=True), k(24,src=(BLOCK,20),e='in',bd=0,ra=-80,rf=10,rr='fist',la=-6,lf=118,l='fist',C=62,H=52,L=20,F=26,B=40,R=.985,nod=2,w=2.), k(29.5,src=(BLOCK,24),e='lin',C=66,L=24,la=0,lf=122), k(36,src=(BLOCK,26),e='out',C=64,L=20,w=1.),
        k(54,src=(BLOCK,46),ra=-80,rf=-30,la=-70,lf=-20,C=56,H=50,L=12,F=30,B=33,R=.94,nod=14,w=.4), k(76,hold=True), k(83,src=(DRAW,13),rr='grip',l='saya',L=4,C=30,nod=6,F=26,B=29,R=.965,bd=8), k(86,src=(DRAW,18),c='hand',rr='fist',l='fist',ra=-4,rf=8,b=196,bd=0,la=-80,lf=-70), k(90,src=(DRAW,24),ra=70,rf=92,b=88,C=46,L=-4,nod=0), home(95,stance=stance)],stance,limbs={0:('LeftForeArm',0.)},kind='palm')


def launched(stance):
    """A throat in his right hand; the elbow, two knees, the uppercut that lifts Kage off his feet, and the kick that is waiting for him up there."""
    return drawn('takashi.rageLaunch',[k(0,src=(CHOKE,40),c='back',rr='open',l='fist',**hand(.66,1.42),la=-120,lf=-60,F=34,B=36,R=.97,L=8,C=-4,H=42,w=.6,b=196), k(4,src=(CHOKE,46),rr='fist',L=5), k(10,src=(ELBOW,15),ra=-160,rf=0,**left(.52,1.40),C=58,L=-3,F=27,B=32,R=.96), k(16,src=(ELBOW,21),e='in',ra=10,rf=168,la=-60,lf=40,C=-28,H=40,L=10,F=34,B=36,R=.98,w=1.1),
        k(22,src=(KNEES,46),p=.3,**hand(.55,1.50),**left(.58,1.44),H=8,C=9,L=4), k(30,src=(KNEES,54),e='in',p=0,H=-18,C=-8,L=-6,rt=18,rs=-112,w=1.), k(36,src=(KNEES,61),rt=-96,rs=-120,H=-8,C=-12,L=6), k(42,src=(KNEES,67),e='in',rt=20,rs=-110,H=-2,C=8,L=-8), k(48,src=(KNEES,100),p=.8,rt=None,rs=None,ra=-120,rf=-20,la=-10,lf=40,H=50,C=62,L=12,F=28,B=32,R=.90,w=.5),
        k(54,src=(KNEES,113),e='in',ra=72,rf=90,la=-110,lf=-40,H=20,C=-20,L=-12,nod=-16,F=24,B=22,R=.99,w=1.5), k(60,src=(HURRICANE,10),p=0,g='body',air=1,ra=None,rf=None,la=None,lf=None,H=-209,C=-265,K=-230,L=0,nod=0,w=1.3), k(66,src=(HURRICANE,15),e='lin',H=-339,C=-396,K=-350,lt=20,ls=20), k(70,src=(HURRICANE,16.5),e='lin',H=-378,C=-430,K=-358), k(76,src=(HURRICANE,20),e='lin',H=-470,C=-500,K=-460,lt=None,ls=None),
        k(82,src=(IDLE,1),p=1,g='foot',air=0,**FISTS_DOWN,H=-670,C=-677,K=-718,L=8,F=27,B=31,R=.92,w=.5), k(85,e='out',L=6)],stance,enter=False,settle=False,cancel=42)


FISTS_DOWN = dict(ra=-118,rf=-40,la=-70,lf=-30)
for of in ('drawn','domain'):
    at = '@domain' if of=='domain' else ''
    CLIPS['takashi.rageCatch'+at], CLIPS['takashi.rageLaunch'+at] = caught(of), launched(of)
CLIPS['takashi.sheathCounter@domain'] = counter('domain')
# A blow drawn for a second stance is played as the first one is: without an entry of its own the renderer would spread its drawings evenly, three times as many.
for key in ('takashi.rageCatch','takashi.rageLaunch','takashi.sheathCounter'):
    TIMING['moves'][key+'@domain'] = TIMING['moves'][key]
    TIMING['speeds'][key+'@domain'] = 1. if 'rage' in key else SPEED['domain']
# The domain is his from the moment the sky breaks.
spec = CLIPS['takashi.domainExpansion']
spec['look'] = ['susanoo' if i<42 else 'domain' for i in range(len(spec['frames']))]
# Not drawn twice: the game cuts it out of Between Two Breaths (SpriteSplices.cs), which has the same coil, draw and cut. Exposures of it, first and last, and where the blow is among them.
#   SPLICES: {move: ([(clip, first, last), ...], strikes)}
del CLIPS['takashi.erasure']
SPLICES = {'takashi.erasure':([('takashi.flashStep',0,9),('takashi.flashStep',5,9),('takashi.flashStep',10,14),('takashi.flashStep',15,42)],[20])}
