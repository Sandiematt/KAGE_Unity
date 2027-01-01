"""Takashi with the ring-guard sword in his hand: the Master's Flow, 80 to 66 %. One line for each moment that counts (takashi_lines.py), from the takes that takashi_contract.py names."""
from characters.takashi_lines import AXE, DRAW, GS, IDLE, INWARD, OUTWARD, SHEATHE, SS, T, drawn, hand, home, k, tip

SPIN, KICK, SWEEP, HURRICANE, ELBOW = T+'Great Sword High Spin Attack', T+'Side Kick', T+'Leg Sweep', T+'Hurricane Kick', T+'Illegal Elbow Punch'
SLASH, RISE, SLIDE, BUTT = GS+'slash', SS+'slash (3)', GS+'slide attack', GS+'attack'
THRUST, TURN, LEAP = 'Agile/Thrust Slash', SS+'attack (2)', SS+'attack'
# Low, the sword asleep, the right hand on its grip and the left round the mouth of the scabbard.
IAI = dict(c='back',rr='grip',l='saya',F=31,B=34,R=.95,L=12,H=46,C=28,nod=5,b=196,w=.25)
TRAIL = dict(la=-150,lf=-172,l='fist')      # the left arm thrown back by the cut
ELBOWS, FOOT, FIST = ('RightForeArm',0.), 'foot', ('RightHand',.6)

def counter(stance):
    """His answer to whoever struck the empty stance: out of the scabbard and up. In the domain the sword comes out on fire."""
    return drawn('takashi.sheathCounter',[k(0,src=(DRAW,10),**IAI), k(8,src=(DRAW,13),L=19,C=14,R=.935,bd=6,w=.5), k(14,src=(DRAW,18),e='in',c='hand',bd=10,**tip(2.6,1.1,-4),y=-36,**TRAIL,L=14,C=14,F=34,B=39,R=.985,w=1.5), k(17,src=(DRAW,21),e='lin',**tip(2.72,1.18,4),y=0,C=28,L=12,nod=0),
        k(25,src=(SS[:-len('sword and shield ')]+'draw sword 2',9),e='out',ra=64,rf=88,b=76,C=72,L=-10,nod=-6,w=1.), k(36,hold=True), home(70,stance=stance)],stance)


CLIPS = {
    # Down across him from over his shoulder, and the same way back, level, from behind his left hip.
    'takashi.masterCut': drawn('takashi.masterCut',[k(0,src=(IDLE,1)), k(8,src=(INWARD,5),ra=164,rf=100,b=126,la=-24,lf=14,H=54,C=64,L=-10,F=25,B=30,R=.955,w=.5), k(12,src=(INWARD,8),ra=160,rf=106,b=134,C=68,L=-13,e='out'),
        k(18,src=(INWARD,14),e='in',**tip(2.5,1.34,4),**TRAIL,H=42,C=8,L=10,F=31,B=36,R=.985,w=1.2), k(20.5,src=(INWARD,16),e='lin',**tip(2.36,1.14,-10),C=0,L=12), k(27,src=(INWARD,24),e='out',ra=-46,rf=-70,b=-34,C=-8,L=13,w=.8),
        k(34,src=(OUTWARD,22),ra=-66,rf=-130,b=-10,y=-176,r=1,C=-30,L=9,F=26,B=31,R=.955,w=.5), k(40,src=(OUTWARD,26),e='in',**tip(2.6,1.3,3),y=-24,r=.1,**TRAIL,H=46,C=18,L=11,F=32,B=37,R=.985,w=1.3), k(42.5,src=(OUTWARD,28),e='lin',**tip(2.72,1.3,0),y=2,r=0,C=34,L=10),
        k(51,src=(OUTWARD,32),e='out',ra=-26,rf=6,b=6,y=38,C=68,L=0,w=.9), k(58,hold=True), home(88)]),
    # He takes it out to show it: the hand on the grip, a hand's breadth of steel, and all of it in one ring.
    'takashi.unsheathe': drawn('takashi.unsheathe',[k(0,src=(DRAW,1)), k(6,src=(DRAW,10),e='out',rr='grip',l='saya',C=34,L=-3,nod=5), k(28,src=(DRAW,13),C=30,L=0,nod=8,F=25,B=28,R=.975), k(38,src=(DRAW,15),e='in',bd=11,C=18,L=2,nod=4,w=.5),
        k(41,src=(DRAW,19),e='lin',c='hand',ra=-4,rf=8,b=196,C=34,L=0), k(44,src=(DRAW,24),e='lin',ra=60,rf=84,b=78,C=50,L=-10,nod=0,w=1.2,l='fist',la=-100,lf=-96), k(50,src=(DRAW,27),e='out',ra=66,rf=90,b=84,C=54), k(60,src=(DRAW,34),ra=-4,rf=2,b=-2,C=34,L=-4,w=.6), k(74,hold=True), home(94)],start='one'),
    # He is low and the sword is asleep. Then he has gone by, and it is out.
    'takashi.iaiFlash': drawn('takashi.iaiFlash',[k(0,src=(DRAW,10),**IAI), k(8,src=(DRAW,11),e='out',L=17,R=.935,C=22,nod=8), k(22,hold=True), k(28,src=(DRAW,13),L=26,C=12,F=38,B=30,R=.955,bd=4,w=1.5), k(32,src=(DRAW,19),e='in',c='hand',bd=10,**tip(2.6,1.2,4),y=-34,**TRAIL,L=14,C=16,F=35,B=40,R=.985,w=1.8),
        k(34.6,src=(DRAW,21),e='lin',**tip(2.7,1.26,0),y=-2,C=32,L=14), k(43,src=(DRAW,24),e='out',ra=-18,rf=8,b=6,y=36,C=68,L=5,w=1.2), home(92)]),
    # The back of the blade along the mouth of the scabbard, the click, and the hand that stays on the grip.
    'takashi.zanshin': drawn('takashi.zanshin',[k(0,src=(IDLE,1)), k(8,src=(SHEATHE,12),ra=10,rf=70,b=104,C=44,L=-6,la=-60,lf=-30), k(16,src=(SHEATHE,18),ra=-50,rf=20,b=190,l='saya',C=40,L=-3,nod=6), k(24,src=(SHEATHE,25),ra=-6,rf=8,b=197,C=18,L=2,nod=8),
        k(28,src=(SHEATHE,29),c='back',rr='grip',bd=11,b=196,C=20,L=3), k(38,src=(SHEATHE,36),e='lin',bd=3.5,C=30,L=0,nod=8), k(41,src=(SHEATHE,38),e='in',bd=0,C=32,L=-2,nod=4), k(47,src=(DRAW,10),**IAI), k(54,src=(DRAW,11),L=16,R=.94,nod=7), k(74,hold=True),
        k(80,src=(DRAW,14),bd=11,C=18,L=8,R=.955), k(82,src=(DRAW,18),c='hand',rr='fist',l='fist',ra=-4,rf=8,b=196,bd=0,la=-80,lf=-70), k(86,src=(DRAW,24),ra=70,rf=92,b=88,C=46,L=-4,F=25,B=28,nod=0), home(91)]),
    'takashi.sheathCounter': counter('drawn'),
    # A whole turn on his heel: level, level a hand higher, and the third from over his head.
    'takashi.eclipseCleave': drawn('takashi.eclipseCleave',[k(0,src=(IDLE,1)), k(10,src=(SPIN,1),p=.6,ra=176,rf=196,b=8,y=168,la=-10,lf=30,H=40,C=62,L=4,w=.6), k(16,src=(SPIN,2),e='out',C=66,y=174), k(22,src=(SPIN,5),e='in',p=.35,**tip(2.3,.98,3),y=24,**TRAIL,H=-6,C=12,L=8,w=1.3), k(25.5,src=(SPIN,7),e='lin',p=.15,**tip(2.28,.9,-4),y=-10,H=-23,C=-14),
        k(31,src=(SPIN,16),p=0,ra=-40,rf=-60,b=6,y=-130,H=-89,C=-76,L=0,K=-64), k(34.5,src=(SPIN,24),e='lin',ra=-10,rf=0,y=-230,b=10,H=-212,C=-215,K=-205,L=-2), k(38,src=(SPIN,29),e='lin',**tip(2.5,1.1,6),y=-338,H=-292,C=-326,K=-340,L=2), k(41,src=(SPIN,31),e='lin',**tip(2.4,1.18,6),y=-364,H=-318,C=-350,K=-358),
        k(50,src=(SPIN,31.5),ra=128,rf=104,b=112,y=-360,h='both',H=-320,C=-312,L=-14,w=.8), k(54,e='out',src=(SPIN,32),b=120,ra=132,rf=108,L=-16), k(60,src=(SPIN,35),e='in',h='right',**tip(2.2,.94,-10),H=-349,C=-350,L=0,w=1.5), k(63.5,src=(SPIN,38),e='lin',**tip(2.24,.52,-22),C=-340,L=-5), k(72,src=(SPIN,41),e='out',b=-31,ra=-50,rf=-60,C=-332,L=-11,w=.7),
        home(104,H=-310,C=-317,K=-358,y=-360)]),
    # The sole of his foot, and where it has set him down the cut from the hip.
    'takashi.kickDraw': drawn('takashi.kickDraw',[k(0,src=(IDLE,1)), k(6,src=(KICK,10),p=.4,H=26,C=18,ra=-176,rf=-150,b=196,la=-10,lf=40,L=-4), k(12,src=(KICK,17),p=0,H=-72,C=-55,K=-20,ra=None,rf=None,la=None,lf=None,b=178,L=0,w=.6), k(18,src=(KICK,22),e='in',H=-157,C=-156,K=-40,b=172,w=1.,rt=-7,rs=-5,L=0),
        k(20.5,src=(KICK,24),e='lin',H=-160,C=-161,rt=-6,rs=-4), k(27,src=(KICK,30),H=-145,C=-120,rt=None,rs=None,L=0), k(34,src=(KICK,37),H=-30,C=-28,K=0,b=186), k(42,src=(DRAW,12),p=1,ra=-66,rf=-130,b=-10,y=-178,r=1,H=44,C=-20,K=2,L=12,F=27,B=32,R=.95,la=-60,lf=-60,w=.6),
        k(48,src=(DRAW,18),e='in',**tip(2.55,1.22,3),y=-26,r=.1,**TRAIL,H=46,C=20,L=12,F=34,B=39,R=.985,w=1.5), k(51,src=(DRAW,20),e='lin',**tip(2.7,1.28,0),y=4,r=0,C=36,L=10), k(60,src=(DRAW,24),e='out',ra=-22,rf=10,b=6,y=38,C=68,L=2,w=.9), k(68,hold=True), home(100)],limbs={0:FOOT}),
    # The point of his elbow, and round after it the sword.
    'takashi.elbowTurn': drawn('takashi.elbowTurn',[k(0,src=(IDLE,1)), k(9,src=(ELBOW,13),ra=150,rf=-10,b=-8,y=172,la=-20,lf=50,C=60,L=-4,F=23,B=28,R=.96), k(17,src=(ELBOW,19),e='in',ra=6,rf=172,b=-14,y=180,la=-110,lf=-140,C=-14,H=40,L=6,F=31,B=34,R=.985,w=1.), k(19,src=(ELBOW,21),e='lin',ra=14,rf=176,C=-34,L=8),
        k(26,src=(TURN,6),p=.5,ra=-30,rf=-150,b=4,y=150,H=100,C=70,K=20,L=2,w=.6), k(32,src=(TURN,9.5),p=0,ra=-160,rf=-176,b=6,y=200,H=152,C=138,K=120), k(37,src=(TURN,13),e='lin',ra=-170,rf=-180,y=268,H=213,C=204,K=240,w=1.), k(42,src=(TURN,16.5),e='lin',**tip(2.2,1.05,2),y=336,H=302,C=296,K=350,la=-150,lf=-170,L=8,w=1.5),
        k(45.5,src=(TURN,18),e='lin',**tip(2.2,1.1,0),y=362,H=325,C=320,K=362,L=8), k(54,src=(TURN,21),e='out',ra=-30,rf=-20,b=-6,y=392,H=340,C=346,L=8,w=.8), home(94,H=410,C=403,K=362,y=360)],limbs={0:ELBOWS}),
    # His leg along the deck, and then the sword from over his head on whoever lies there.
    'takashi.reapAndFall': drawn('takashi.reapAndFall',[k(0,src=(IDLE,1)), k(8,src=(SWEEP,17),p=.3,H=58,C=44,ra=-170,rf=-150,b=176,la=0,lf=20,L=6), k(13,src=(SWEEP,23),p=0,H=120,C=119,K=40,b=150,la=None,lf=None,L=8,dn=4), k(19,src=(SWEEP,29),e='lin',H=220,C=211,K=180,b=110,ra=-140,rf=-170,w=.9,dn=4,L=14), k(22,src=(SWEEP,31.5),e='lin',H=260,C=246,K=280),
        k(30,src=(SWEEP,37),dn=2,L=6,H=321,C=305,K=362,b=60,ra=20,rf=60), k(40,src=(SWEEP,44),p=.5,dn=0,L=-4,H=384,C=384,ra=100,rf=96,b=100), k(48,src=(SLASH,14),p=1,h='both',ra=128,rf=104,b=118,la=90,lf=100,H=404,C=412,L=-14,F=25,B=30,R=.96,w=.5), k(52,e='out',src=(SLASH,15),b=124,L=-17),
        k(56,src=(SLASH,18),e='in',h='right',**tip(2.05,1.05,-10),**TRAIL,H=398,C=384,L=9,F=34,B=39,R=.965,w=1.5), k(59.5,src=(SLASH,21),e='lin',**tip(2.23,0.67,-22),C=378,L=6), k(68,src=(SLASH,24),e='out',ra=-50,rf=-60,b=-31,C=376,L=-5,R=.95,w=.6), k(78,hold=True), home(106,H=410,C=403,K=362)],limbs={0:FOOT}),
    # Two turns in the air, and he comes down behind the edge.
    'takashi.whirlwindFall': drawn('takashi.whirlwindFall',[k(0,src=(IDLE,1)), k(8,src=(IDLE,4),F=25,B=28,R=.90,L=8,C=60,ra=170,rf=150,b=150,la=-20,lf=10,w=.3), k(14,src=(HURRICANE,4),p=0,g='body',air=1,H=-51,C=-90,K=-40,L=0,ra=130,rf=110,b=118,la=None,lf=None,w=.8), k(20,src=(HURRICANE,14),e='lin',H=-313,C=-352,K=-330,w=1.2,lt=17,ls=19), k(23.5,src=(HURRICANE,16),e='lin',H=-365,C=-414,K=-380), k(27,src=(HURRICANE,20.5),e='lin',H=-483,C=-540,K=-500,lt=None,ls=None),
        k(32,src=(HURRICANE,27.5),e='lin',H=-666,C=-712,K=-690,lt=17,ls=19), k(35,src=(HURRICANE,30),e='lin',H=-732,C=-790,K=-745), k(40,src=(HURRICANE,33),e='lin',H=-811,C=-850,K=-840,lt=None,ls=None), k(46,src=(HURRICANE,36),e='lin',H=-888,C=-905,K=-920,ra=128,rf=104,b=112,h='both'), k(54,src=(SLASH,15),p=1,g='foot',air=0,b=122,H=-1034,C=-1024,K=-1078,L=-14,F=27,B=32,R=.96,la=90,lf=100,w=.6),
        k(60,src=(SLASH,18),e='in',h='right',**tip(2.05,1.1,-10),**TRAIL,H=-1040,C=-1056,L=9,F=34,B=39,R=.965,w=1.6), k(63.5,src=(SLASH,21),e='lin',**tip(2.20,0.75,-21),C=-1062,L=6), k(71,src=(SLASH,24),e='out',ra=-50,rf=-60,b=-31,C=-1064,L=-5,R=.95,w=.6), k(80,hold=True), home(108,H=-1030,C=-1037,K=-1078)],limbs={0:FOOT,1:FOOT}),
    # From the deck to the sky.
    'takashi.risingCut': drawn('takashi.risingCut',[k(0,src=(IDLE,1)), k(8,src=(RISE,14),ra=-140,rf=-150,b=-24,y=172,la=-10,lf=10,H=48,C=60,L=16,F=29,B=33,R=.945,nod=-4,w=.4), k(13,e='out',src=(RISE,16),L=19,b=-28,y=176), k(17,src=(RISE,21),e='in',ra=-60,rf=-30,b=-4,y=40,**TRAIL,C=40,L=8,R=.97,w=1.2),
        k(19,src=(RISE,23),e='lin',**tip(1.75,2.38,42),y=0,C=30,L=-2,nod=-10,F=30,B=31,R=.985), k(22.5,src=(RISE,25),e='lin',**tip(1.45,2.72,58),C=38,L=-8,nod=-14), k(30,src=(RISE,27),e='out',ra=62,rf=84,b=84,C=52,L=-14,nod=-16,w=.9), k(42,hold=True), home(70)]),
    # On one knee under everything he could be struck with, the edge at the height of an ankle.
    'takashi.lowCut': drawn('takashi.lowCut',[k(0,src=(IDLE,1)), k(8,src=(SLIDE,7),p=.4,ra=168,rf=180,b=6,y=168,la=0,lf=30,H=36,C=56,L=6,w=.6), k(15,src=(SLIDE,15),p=0,g='body',H=10,C=62,L=10,y=176,b=2,w=1.3), k(23,src=(SLIDE,26),e='in',**tip(2.4,.22,-13,near=(.14,1.2)),y=18,**TRAIL,H=20,C=24,L=14,w=1.5), k(27.5,src=(SLIDE,29),e='lin',**tip(2.5,.12,-14,near=(.14,1.2)),y=-8,H=20,C=4),
        k(36,src=(SLIDE,32),e='out',ra=-60,rf=-100,b=-13,y=-44,C=-16,L=10,w=.8), k(54,hold=True), k(63,src=(IDLE,1),p=1,g='foot',H=46,C=20,L=6,F=30,B=33,R=.95,b=-8,y=-10,ra=-60,rf=-40,w=.5), home(76), k(82,hold=True)]),
    # One long thrust through the guard, and once more before the first has gone home.
    'takashi.lungeThrust': drawn('takashi.lungeThrust',[k(0,src=(IDLE,1)), k(8,src=(THRUST,9),p=.3,ra=-176,rf=14,b=6,la=8,lf=6,H=46,C=66,L=-4,l='open'), k(16,src=(THRUST,16),p=0,ra=-172,rf=10,b=2,H=34,C=60,L=0,w=.8), k(24,src=(THRUST,24),e='in',**tip(2.75,1.24,-3,near=(.14,1.34)),**TRAIL,H=-54,C=-34,L=14,w=1.7), k(27,src=(THRUST,28),e='lin',**tip(2.84,1.2,-4,near=(.14,1.34)),H=-66,C=-58,L=16),
        k(38,src=(THRUST,38),ra=-150,rf=-4,b=3,la=-20,lf=20,l='open',H=-60,C=-16,L=2,w=.6), k(46,src=(THRUST,43),e='in',**tip(2.3,1.0,-1),**TRAIL,H=-40,C=-40,L=8,w=1.4), k(49,src=(THRUST,44),e='lin',**tip(2.34,.96,-2),C=-50,L=10), k(55,src=(THRUST,46),e='out',H=-22,C=-40,L=9,w=.6), k(68,hold=True), k(78,src=(THRUST,68),ra=-130,rf=-30,b=8,la=-70,lf=-60,H=10,C=10,L=-2), k(85,src=(THRUST,76),p=.6,H=46,C=40), home(93)],kind='thrust'),
    # The pommel under the jaw.
    'takashi.pommel': drawn('takashi.pommel',[k(0,src=(IDLE,1)), k(8,src=(BUTT,10),ra=-150,rf=30,b=112,la=-20,lf=40,C=62,L=-8,F=23,B=28,R=.96), k(17,src=(BUTT,16),e='in',**hand(.68,1.28),b=150,**TRAIL,H=40,C=2,L=12,F=33,B=36,R=.985,w=1.1), k(19.5,src=(BUTT,18),e='lin',**hand(.72,1.30),b=154,C=-10,L=14), k(27,src=(BUTT,22),e='out',b=140,C=-4,L=10,w=.6), home(54)],limbs={0:FIST},kind='palm'),
    # Over Kage's head, both hands on the sword, and down with all he weighs.
    'takashi.leapExecution': drawn('takashi.leapExecution',[k(0,src=(IDLE,1)), k(10,src=(LEAP,11),p=.2,ra=120,rf=100,b=70,h='both',la=70,lf=70,H=20,C=20,L=14,w=.3), k(16,src=(LEAP,16),e='in',p=0,g='body',air=1,ra=126,rf=104,b=112,la=100,lf=100,H=1,C=6,L=-8,w=.7), k(30,src=(LEAP,26),e='lin',ra=134,rf=112,b=132,L=-16,w=1.), k(38,src=(LEAP,35),b=126,L=-12,H=10,C=10),
        k(42,src=(LEAP,39),e='in',air=0,g='foot',h='right',**tip(2.1,.85,-12,near=(.2,1.05)),**TRAIL,H=6,C=-10,L=12,w=1.7), k(45.5,src=(LEAP,41),e='lin',**tip(2.27,.53,-22,near=(.24,.9)),C=-20,L=18), k(54,src=(LEAP,44),e='out',ra=-50,rf=-60,b=-26,H=-20,C=-26,L=14,w=.7), k(76,hold=True), k(86,src=(LEAP,58),p=.2,H=20,C=14,L=6,ra=-90,rf=-50,b=-6), home(100), k(108,hold=True)]),
}
