"""Corrupted Rem, phase I, Half-Corrupted (100 to 66 %): the spar from their childhood, grown up. His right side is lean and quick and school-clean. His left is heavier than it: the arm hangs,
the shoulder goes down with it, and it comes late. One line for each moment that counts (corrupted_rem_lines.py), from the takes that corrupted_rem_contract.py names."""
from characters.corrupted_rem_lines import AXE, GS, IDLE, MAGIC, SS, drawn, home, k

CUT, LOW, THRUST, BACKHAND, SWIPE = SS+'slash (2)', SS+'slash', 'Agile/Thrust Slash', AXE+'melee attack backhand', 'Bosses/Mutant Swiping'
WHEEL, FLIP, FALL, MEIA, RISE = 'Capoeira/au', 'Bosses/Flip Kick(1)', AXE+'melee run jump attack', 'Capoeira/meia lua de compasso', GS+'slash (4)'
ONE, TWO, BUTT, KNEE, GUARD, STAB = MAGIC+'1H Magic Attack 01', MAGIC+'2H Magic Attack 02', GS+'attack', 'Unarmed/Flying Knee Punch Combo', GS+'blocking', 'Agile/Stabbing'
DEAD = dict(h='right',l='claw',la=-112,lf=-98)          # the left arm hangs behind him, heavy
FREE = dict(ra=None,rf=None,la=None,lf=None)            # the take has both arms
FOOT, FIST, PALM = 'foot', ('RightHand',.6), ('LeftHand',.8)
# The family's Kasumi: the sword level at his temple, its edge to the sky.
KASUMI = dict(b=-1,r=1,h='both',H=52,C=52,F=21,B=26,R=.945,L=-3,w=.25)

CLIPS = {
    # Two cuts in two steps, and the third he keeps, drawn like a bow, until Kage has answered it too soon.
    'rem.p1.swallowRush': drawn('rem.p1.swallowRush',[k(0,src=(CUT,1)), k(7,src=(CUT,12),ra=160,rf=104,b=134,y=0,**DEAD,H=46,C=58,L=-6,F=17,B=20,R=.97,w=.4), k(11,e='out',src=(CUT,16),b=140,C=64,L=-8),
        k(14,src=(CUT,21),e='in',p=0,tip=(1.76,1.46,9),H=14,C=-10,L=8,w=1.2), k(16,src=(CUT,23),e='lin',tip=(1.86,1.24,-5),C=-18,L=10), k(21,src=(CUT,29),e='out',ra=-60,rf=-112,b=-60,C=-30,H=6,L=8,w=.9),
        k(24,src=(CUT,32),ra=-70,rf=-150,b=-12,y=-176,r=1,C=-40,H=-14,L=4,w=.4), k(28,src=(CUT,35),e='in',tip=(1.80,1.28,6),y=-22,r=.1,C=-4,H=-24,L=12,w=1.2), k(30,src=(CUT,37),e='lin',tip=(1.86,1.24,3),y=0,r=0,C=8,H=-20,L=14),
        k(34,src=(CUT,40),e='out',ra=10,rf=44,b=38,C=34,L=2,w=.8), k(38,src=(THRUST,13),p=.9,ra=-174,rf=22,b=12,la=-6,lf=10,l='open',H=44,C=62,L=-4,F=17,B=22,R=.965,w=.3), k(46,e='out',src=(THRUST,15),L=-7,C=66,b=10,w=.15),
        k(50,src=(THRUST,25),e='in',p=0,tip=(1.86,1.66,13),**DEAD,H=-34,C=-26,L=27,w=1.4), k(52,src=(THRUST,28),e='lin',tip=(1.98,1.70,13),H=-44,C=-38,L=30), k(60,src=(THRUST,34),e='out',ra=-10,rf=4,b=-8,C=-16,L=10,w=.7), k(64,hold=True), home(80)]),
    # Two cuts from the school's book. Then his left hand, which was never in it.
    'rem.p1.splitDiscipline': drawn('rem.p1.splitDiscipline',[k(0,src=(LOW,1)), k(6,src=(LOW,10),ra=160,rf=100,b=130,**DEAD,H=46,C=58,L=-6,F=18,B=21,R=.965,w=.5), k(9,e='out',src=(LOW,13),b=138,C=64), k(12,src=(LOW,18),e='in',tip=(1.76,1.52,10),H=36,C=-2,L=8,F=25,B=29,R=.985,w=1.2),
        k(14,src=(LOW,20),e='lin',tip=(1.86,1.32,-3),C=-12,L=10), k(19,src=(LOW,25),e='out',ra=-62,rf=-104,b=-56,C=-26,L=6,w=.8), k(23,src=(BACKHAND,27.5),ra=-74,rf=-136,b=-30,y=-170,r=1,C=-34,H=14,L=12,F=20,B=24,R=.94,w=.4),
        k(26,src=(BACKHAND,29),e='in',tip=(1.84,1.44,10),y=-20,r=.2,C=-28,H=8,L=28,F=25,B=29,R=.98,w=1.2), k(28,src=(BACKHAND,30),e='lin',tip=(1.94,1.58,14),y=0,r=0,C=-26,L=32),
        k(34,src=(SWIPE,25),ra=-20,rf=30,b=28,la=-166,lf=-176,l='claw',C=-22,H=24,L=2,F=19,B=24,R=.95,nod=2,w=.6), k(43,src=(SWIPE,32),e='out',ra=-58,rf=-10,b=-14,la=-188,lf=-204,C=-38,L=8,F=18,B=25,R=.925,nod=6,w=.2), k(47,hold=True),
        k(52,src=(SWIPE,39),e='in',ra=-148,rf=-160,b=-172,claw=(1.75,.30),C=64,H=56,L=30,F=27,B=31,R=.93,nod=0,w=1.5), k(54.5,src=(SWIPE,42),e='lin',claw=(1.75,.20),C=76,L=33), k(62,src=(SWIPE,46),e='out',la=-48,lf=-66,C=66,L=27,w=.7), k(70,hold=True), home(88)],limbs={2:PALM}),
    # A wheel over Kage's head on one hand that is not on the deck, tucked at the top of it, and down behind him with the sword already falling.
    'rem.p1.crescentVault': drawn('rem.p1.crescentVault',[k(0,src=(IDLE,1)), k(4,src=(WHEEL,14),p=.3,ra=-150,rf=-130,b=-170,h='right',l='open',la=-10,lf=20,H=0,C=0,K=2,L=4,nod=10,F=18,B=20,R=.9,w=.3),
        k(8,src=(WHEEL,27),e='in',p=0,g='body',air=1,up=2,ra=-140,rf=-122,b=-176,la=10,lf=24,H=-30,C=-45,L=-6,nod=40,rt=-178,rs=-182,rb=-190,lt=-98,ls=-106,lb=-84,w=.9), k(10,src=(FLIP,23),e='lin',ra=-112,rf=-124,b=-172,la=-46,lf=-62,H=-22,C=-20,L=-10,nod=80,rt=-232,rs=-228,rb=-236,lt=-134,ls=-152,lb=-160),
        k(12,src=(FLIP,25.5),e='lin',ra=-150,rf=-160,b=-178,la=-80,lf=-88,H=-15,C=-6,nod=128,rt=-284,rs=-279,rb=-286,lt=-184,ls=-206,lb=-214), k(14,src=(FLIP,27.3),e='lin',ra=-182,rf=-187,b=-187,la=-100,lf=-92,H=14,C=22,nod=172,rt=-322,rs=-317,rb=-324,lt=-222,ls=-246,lb=-254),
        k(16,src=(FLIP,30),e='lin',ra=-205,rf=-208,b=-202,la=-132,lf=-114,H=28,C=26,nod=226,rt=-372,rs=-374,rb=-374,lt=-274,ls=-298,lb=-304), k(18,src=(FLIP,33),e='lin',ra=-226,rf=-232,b=-220,la=-178,lf=-166,H=22,C=17,nod=270,rt=-412,rs=-418,rb=-412,lt=-318,ls=-342,lb=-346),
        k(20,src=(FLIP,37),e='lin',ra=-242,rf=-258,b=-238,la=-216,lf=-236,H=-10,C=-15,L=-6,nod=316,rt=-440,rs=-448,rb=-436,lt=-384,ls=-412,lb=-400,w=.4), k(22,src=(FALL,48),e='lin',up=0,g='foot',air=0,ra=-250,rf=-276,b=-252,h='both',H=0,C=6,L=-4,nod=362,**dict.fromkeys(('rt','rs','rb','lt','ls','lb')),w=.42),
        k(24,src=(FALL,51),e='lin',p=1,F=25,B=28,R=.93,tip=(1.52,.92,-372),H=4,C=-10,L=6,nod=366,w=.85,sh=(.26,1.0)), k(26.5,src=(FALL,53),e='lin',R=.90,tip=(1.56,.70,-381),C=-14,sh=(.34,.86),L=-4), k(33,src=(FALL,57),e='out',ra=-400,rf=-394,b=-394,h='right',l='claw',la=-420,lf=-440,L=-8,nod=372,w=.5), k(40,hold=True), home(56,nod=366)]),
    # The sword is only in the way: his weight is all in the hand that he draws back along the deck.
    'rem.p1.hollowSnare': drawn('rem.p1.hollowSnare',[k(0,src=(ONE,1)), k(8,src=(ONE,13),ra=-24,rf=26,b=34,h='right',l='claw',la=-148,lf=-166,C=-26,H=30,L=16,F=20,B=27,R=.91,nod=4,w=.5), k(20,e='out',src=(ONE,18),la=-156,lf=-182,C=-38,L=22,F=19,B=29,R=.88,nod=8,w=.2),
        k(26,src=(ONE,28),e='in',ra=-146,rf=-164,b=-176,claw=(2.4,.10),C=78,H=58,L=30,F=29,B=33,R=.92,nod=0,w=1.5), k(30,src=(ONE,32),e='lin',claw=(2.4,.02),L=33,C=82), k(36,src=(ONE,42),e='out',la=-36,lf=-22,l='open',L=29,C=74,w=.6), k(42,src=(ONE,44),la=-52,lf=-44,l='claw',L=25,C=64,w=.3), k(50,hold=True), home(66)]),
    # He has him: in, up, over his own head and down on the other side.
    'rem.p1.snareThrow': drawn('rem.p1.snareThrow',[k(0,src=(TWO,44),ra=-146,rf=-164,b=-176,h='right',l='claw',claw=(2.4,.02),C=78,H=58,L=32,F=29,B=33,R=.92,w=.8), k(4,src=(TWO,42),e='in',la=-40,lf=-4,L=24,C=64), k(11,src=(TWO,32),e='out',la=-60,lf=40,L=-2,C=36,H=50,F=24,B=30,R=.93,ra=-120,rf=-140,b=-150,w=.59),
        k(20,src=(TWO,26),la=78,lf=100,L=-14,C=58,H=54,F=20,B=27,R=.965,nod=-12,w=.6), k(28,src=(TWO,20),e='in',la=150,lf=164,L=-20,C=104,H=76,K=178,nod=0,w=1.), k(32,src=(TWO,16),e='lin',la=206,lf=226,L=-20,C=136,H=92,K=178,F=18,B=33,R=.89,nod=10,b=-176,w=1.3), k(38,e='out',src=(TWO,14),la=212,lf=232,nod=14,w=.5), k(42,hold=True), home(56,la=282,lf=308)],enter=False),
    # The wheel he learnt before he could hold a sword. The heel goes along the deck, and the sword comes up out of the same turn.
    'rem.p1.armadaSweep': drawn('rem.p1.armadaSweep',[k(0,src=(IDLE,1)), k(4,src=(MEIA,19),p=.4,ra=-130,rf=-150,b=-170,h='right',l='open',la=-10,lf=20,H=60,C=40,K=2,L=6,F=16,B=18,R=.94,w=.4), k(8,src=(MEIA,27),p=0,H=100,C=100,K=2,la=-70,lf=-70,ra=-170,rf=-180,b=-184,L=0,w=.7), k(12,src=(MEIA,33),e='lin',H=184,C=200,K=180,la=-130,lf=-112,lt=-20,ls=-134,rt=-140,rs=-150,L=30,w=1.),
        k(14,src=(MEIA,36),e='lin',H=227,C=240,K=362,rt=-25,rs=-23,rb=-50,lt=-12,ls=-138,L=46,la=-160,lf=-118,w=1.3), k(16.5,src=(MEIA,38),e='lin',H=246,C=255,K=362,rt=-24,rs=-22), k(19,src=(MEIA,39.5),e='lin',H=276,C=270,K=362,L=40,rt=-34,rs=-30,rb=-58,la=-140,lf=-116,b=-182), k(21,src=(RISE,7),e='out',H=320,C=292,K=362,L=46,rt=-164,rs=-174,rb=-156,lt=-30,ls=-116,lb=-16,la=-80,lf=-60,l='open',ra=-172,rf=-178,b=-190,w=.9), k(22.75,src=(RISE,9),e='out',H=332,C=302,K=362,L=40,rt=-158,rs=-168,rb=-140,lt=-34,ls=-112,lb=-14,la=-60,lf=-40,l='open',ra=-168,rf=-176,b=-196,w=.8), k(28,src=(RISE,13),p=.8,lt=None,ls=None,lb=None,H=380,C=320,K=362,ra=-128,rf=-150,b=-134,rt=None,rs=None,rb=None,la=-112,lf=-98,l='claw',L=14,F=21,B=26,R=.92,w=.3),
        k(34,src=(RISE,24),e='in',p=1,tip=(1.66,1.80,26),H=388,C=346,L=19,F=22,B=25,R=.985,w=1.3), k(37,src=(RISE,27),e='lin',tip=(1.60,2.14,36),C=348,L=18,nod=-6), k(44,src=(RISE,33),e='out',ra=66,rf=88,b=92,C=396,L=-8,nod=-10,F=19,B=22,R=.98,w=.8), k(48,hold=True), home(64,H=410,C=403,K=362)],limbs={0:FOOT}),
    # The end of the grip under the chin, and the knee where the chin goes.
    'rem.p1.hiltCheck': drawn('rem.p1.hiltCheck',[k(0,src=(BUTT,1)), k(6,src=(BUTT,10),ra=-140,rf=24,b=118,**DEAD,C=60,H=48,L=-6,F=16,B=21,R=.965,w=.3), k(11,src=(BUTT,16),e='in',fist=(.74,1.17),b=152,C=-6,H=36,L=12,F=24,B=29,R=.985,w=1.1), k(13,src=(BUTT,18),e='lin',fist=(.80,1.18),b=156,C=-14,L=14),
        k(18,src=(KNEE,18),p=.5,ra=70,rf=100,b=140,C=20,H=20,L=6,F=18,B=18,R=.93,w=.5), k(24,src=(KNEE,25),e='in',p=0,up=6,ra=60,rf=96,b=134,C=-14,H=-30,L=-4,rt=14,rs=-112,rb=-60,w=1.1), k(26.5,src=(KNEE,28),e='lin',rt=17,rs=-118,H=-36,L=-6), k(32,src=(KNEE,46),e='out',p=.6,up=0,rt=None,rs=None,rb=None,C=20,H=20,L=8,F=18,B=22,R=.93,ra=30,rf=70,b=70,w=.5), home(46)],limbs={0:FIST,1:'knee'}),
    # Nothing he was taught: the whole left side thrown across whoever stands too near.
    'rem.p1.clawRiposte': drawn('rem.p1.clawRiposte',[k(0,src=(SWIPE,11)), k(5,src=(SWIPE,22),ra=-40,rf=20,b=20,h='right',l='claw',la=150,lf=130,C=-30,H=26,L=-4,F=18,B=23,R=.95,w=.4), k(10,src=(SWIPE,32),e='out',la=166,lf=142,C=-46,L=-8,w=.2), k(14,src=(SWIPE,38),e='in',ra=-140,rf=-150,b=-164,claw=(1.30,1.06),C=52,H=46,L=10,F=23,B=27,R=.985,w=1.3),
        k(16.5,src=(SWIPE,40.5),e='lin',claw=(1.30,1.34),C=72,H=52,L=13), k(23,src=(SWIPE,46),e='out',la=-52,lf=-96,C=84,L=17,w=.8), k(28,hold=True), home(44)],limbs={0:PALM}),
    # He stands as their father stood, and waits.
    'rem.p1.brothersCounter': drawn('rem.p1.brothersCounter',[k(0,src=(GUARD,1)), k(4,src=(GUARD,7),e='out',fist=(.06,1.60),**KASUMI), k(24,hold=True), k(27.5,src=(GUARD,6),fist=(.40,1.30),b=-14,r=0,L=0,w=.2), k(31,src=(GUARD,5),fist=(.30,1.02),b=-24,r=0,L=2,F=18,B=21,R=.965,w=.2), k(40,src=(GUARD,2),ra=-70,rf=-34,b=-34), home(54)]),
    # And out of it, before the blow he caught has come to rest.
    'rem.p1.counterStab': drawn('rem.p1.counterStab',[k(0,src=(GUARD,7),fist=(.06,1.60),**KASUMI), k(6,src=(STAB,20),fist=(-.10,1.52),b=-3,L=-5,C=66,F=19,B=26,R=.93,w=.2), k(10,src=(STAB,25),e='in',h='right',tip=(2.10,1.42,-2),la=-140,lf=-150,l='claw',r=1,H=30,C=-46,L=64,F=28,B=33,R=.985,w=1.5), k(12,src=(STAB,28),e='lin',tip=(2.10,1.40,-2),C=-52,L=67),
        k(19,src=(STAB,33),e='out',C=-36,L=40,w=.6), k(23,hold=True), home(40)],enter=False),
}
