"""Corrupted Rem, phase II, Borrowed Scars (66 to 33 %): each of the three bosses again for one blow, and time that stutters. Whose scar it is has to be seen from how he moves:
  Raikon   both hands on the sword, all of him upright under it, a long stillness, and then the whole weight; a kick that leads with the hip
  Akari    deep light lunges, the sword forgotten behind him, and an open hand that gives each ring away with a flick
  Takashi  low over a sword that sleeps, the back of the blade in his left fist (he has no scabbard), one cut, the click, and a leg along the deck
One line for each moment that counts (corrupted_rem_lines.py), from the takes that corrupted_rem_contract.py names."""
from characters.corrupted_rem_lines import AXE, GS, IDLE, MAGIC, SPELL, SS, T, drawn, home, k
from characters.corrupted_rem_timing import TIMING
from characters.corrupted_rem_contract import M
from characters.corrupted_rem_family import DEAD, FOOT, PALM

GATHER, ONE, TWO, PUSH, RINGS = (SPELL+n for n in ('2H Magic Area Attack 02','1H Magic Attack 02','1H Magic Attack 03','2H Magic Attack 01','2H Magic Attack 03'))
THRUST, CAST, DASH, KICK, LEVEL = 'Agile/Thrust Slash', GS+'casting', 'Unarmed/Punch To Elbow Combo', GS+'kick (2)', AXE+'melee attack horizontal'
OVER, HEEL = 'akari:Backflip', 'akari:Hurricane Kick'
DRAW, INWARD, SHEATHE, REAP, OUTWARD, SPIN, ELBOW = (T+n for n in ('Withdrawing Sword','Stable Sword Inward Slash','Sheathing Sword','Leg Sweep','Stable Sword Outward Slash','Great Sword High Spin Attack','Illegal Elbow Punch'))
BACK, LOW, AREA = SS+'slash (3)', GS+'slash (5)', MAGIC+'2H Magic Area Attack 01'
# Takashi's coil: the blade asleep along his left hip, its back in his left fist.
IAI = dict(fist=(.19,.80),b=-16,y=-180,r=0,h='both',hd=10,l='fist',F=25,B=29,R=.95,L=14,H=52,C=60,nod=6,w=.2)
LONG = dict(la=-138,lf=-152,l='loose')                  # the left arm thrown back by the cut
# Akari's hands: the sword hangs behind him and is nobody's business.
AWAY = dict(ra=-128,rf=-112,b=-128,h='right')


def clip(name, keys, **more):
    return drawn('rem.p2.'+name,keys,'siphon',**more)


CLIPS = {
    # He folds over the hand that did this to him. Three times something goes into it. Then he is too small for what he holds.
    'rem.t2.siphon': drawn('rem.t2.siphon',[k(0,src=(GATHER,1)), k(8,src=(GATHER,19),ra=-130,rf=-112,b=-62,y=-180,palm=(.43,1.02),h='right',l='claw',L=26,F=18,B=20,R=.955,C=40,H=46,nod=20,w=.3), k(22,src=(GATHER,26),L=33,R=.94,nod=26,w=.1),
        k(28,src=(GATHER,30),e='in',L=20,palm=(.47,1.14),nod=6,w=.9), k(34,src=(GATHER,34),L=34,palm=(.42,.96),nod=26,w=.2), k(38,src=(GATHER,36),e='in',L=18,palm=(.49,1.17),C=34,nod=2,w=1.), k(44,src=(GATHER,40),L=37,palm=(.41,.93),C=44,nod=30,w=.2),
        k(48,src=(GATHER,42),e='in',L=16,palm=(.50,1.20),C=32,nod=-2,w=1.1), k(55,src=(GATHER,48),L=42,palm=(.38,.84),ra=-128,rf=-104,b=-66,C=48,F=19,B=23,R=.925,nod=34,w=.1), k(62,src=(GATHER,56),e='in',ra=-172,rf=-180,b=8,la=14,lf=30,l='open',L=-12,C=56,H=52,F=17,B=20,R=.988,nod=-22,w=1.3),
        k(65,e='out',src=(GATHER,58),ra=-176,rf=-186,b=13,la=18,lf=38,L=-15,w=.9), k(68,hold=True), home(74)],stance='siphon',start=None,enter=True),

    # ---- Raikon's
    'rem.p2.violetSkyfall': clip('violetSkyfall',[k(0,src=(THRUST,1)), k(8,src=(THRUST,10),p=.5,ra=-174,rf=18,b=6,h='right',la=6,lf=8,l='open',C=62,H=46,L=-4,F=18,B=22,R=.965,w=.4), k(14,src=(THRUST,16),e='out',ra=-178,rf=10,b=3,C=68,L=6,F=20,B=25,R=.95,w=.2),
        k(18,src=(THRUST,24),e='in',p=0,tip=(2.02,1.42,1),**LONG,H=-54,C=-42,L=31,w=1.7), k(20.5,src=(THRUST,28),e='lin',tip=(2.10,1.38,1),H=-62,C=-54,L=35), k(25,src=(THRUST,31),e='out',L=24,C=-34,ra=-6,rf=2,b=4,w=.8),
        k(31,src=(CAST,18),e='out',p=1,ra=66,rf=92,b=90,h='both',hd=-6,L=-4,C=34,H=36,F=16,B=19,R=.985,nod=-6,w=.6), k(36,src=(CAST,26),ra=72,rf=96,b=94,L=-8,nod=-9,w=.3), k(54,hold=True), k(59,src=(CAST,56),ra=84,rf=128,b=150,L=-10,nod=-2,w=.2),
        k(64,src=(CAST,69),e='in',p=0,g='body',tip=(1.42,.42,-26),H=10,C=0,L=-4,nod=4,w=1.1,ln=42), k(67,src=(CAST,72),e='lin',tip=(1.34,.10,-34),L=-14,nod=8,ln=60), k(70,e='out',src=(CAST,74),L=-18,w=.17), k(82,hold=True), home(100)]),
    'rem.p2.thunderStep': clip('thunderStep',[k(0,src=(DASH,8)), k(6,src=(DASH,15),ra=-130,rf=-10,b=158,h='right',l='loose',la=0,lf=40,C=50,H=46,L=14,F=20,B=24,R=.93,w=.4), k(11,src=(KICK,14),e='in',p=0,H=80,C=58,L=6,ra=-150,rf=-60,b=150,la=-10,lf=30,w=1.1),
        k(16,src=(KICK,22),e='in',H=112,C=84,K=2,L=16,lt=-5,ls=-8,lb=62,rt=-96,rs=-104,w=1.5), k(18.5,src=(KICK,25),e='lin',H=122,C=92,L=18,lt=-4,ls=-7), k(25,src=(LEVEL,14),p=.9,lt=None,ls=None,lb=None,rt=None,rs=None,ra=168,rf=172,b=10,y=172,la=-6,lf=12,H=70,C=76,K=2,L=2,F=22,B=25,R=.965,w=.6),
        k(30,src=(LEVEL,19),e='out',p=1,C=80,y=178,L=4,w=.2), k(34,src=(LEVEL,26),e='in',tip=(1.96,1.26,3),y=26,**LONG,H=10,C=-34,L=33,F=27,B=31,R=.985,w=1.5), k(37,src=(LEVEL,27),e='lin',tip=(2.06,1.22,0),y=-6,C=-46,H=0,L=37), k(44,src=(LEVEL,31),e='out',ra=-40,rf=-70,b=-4,y=-70,C=-50,L=16,w=.9), k(49,hold=True), home(66)],limbs={0:FOOT}),

    # ---- Akari's
    'rem.p2.memoryShards': clip('memoryShards',[k(0,src=(ONE,1)), k(9,src=(ONE,6),p=.5,**AWAY,l='open',palm=(.44,1.30),C=52,H=48,L=-6,F=17,B=21,R=.985,nod=-4,w=.3), k(17,hold=True), k(22,src=(ONE,12),p=.3,palm=(.02,1.42),C=14,H=40,L=-8,w=.2,g='body'),
        k(26,src=(ONE,20),e='in',p=0,la=6,lf=12,C=76,H=50,L=4,nod=0,w=1.), k(29,src=(ONE,23),e='out',la=2,lf=-14,C=80), k(34,src=(TWO,20),la=-122,lf=-84,C=36,L=12,nod=6,w=.3), k(38,src=(TWO,28),e='in',la=2,lf=34,C=74,L=-4,nod=-4,w=1.), k(40.5,src=(TWO,32),e='out',la=24,lf=72,C=78,L=-10),
        k(45,src=(PUSH,27),la=84,lf=140,C=34,L=-4,nod=-8,w=.3), k(48,src=(PUSH,37),g='foot',e='in',la=2,lf=6,C=82,H=54,L=2,nod=2,w=1.3), k(51,src=(PUSH,41),e='out',la=-2,lf=-8,C=86,L=5,w=.8), k(57,hold=True), home(76)]),
    # Both hands out, wrists together, and the sword between them straight up like a candle.
    'rem.p2.sakuraGlitch': clip('sakuraGlitch',[k(0,src=(RINGS,1)), k(4,src=(RINGS,36),e='out',p=.3,fist=(.52,1.20),palm=(.58,1.24),b=86,h='right',l='open',C=46,H=48,L=2,F=19,B=23,R=.97,nod=-2,w=.9), k(7,src=(RINGS,42),e='out',p=0,C=50,L=4,w=.5), k(20,hold=True,w=.4),
        k(27,src=(RINGS,106),p=.6,fist=(.40,1.00),palm=(.30,1.02),b=24,L=2,w=.3), home(40)]),
    # Backwards over the head of whoever struck the rings, and the heel comes round before he has turned.
    'rem.p2.reversalHeel': clip('reversalHeel',[k(0,src=(OVER,37),p=0,g='body',air=1,up=2,ra=30,rf=60,b=60,la=60,lf=80,h='right',l='open',H=17,C=5,K=2,nod=-15,L=0,rt=-36,rs=-58,rb=-30,lt=-92,ls=-112,lb=-90,w=.51),
        k(3,src=(OVER,43.5),e='lin',ra=95,rf=112,b=120,la=80,lf=110,H=7,C=1,L=-8,nod=-60,rt=10,rs=6,rb=18,lt=-76,ls=-98,lb=-96,w=.85), k(5,src=(OVER,47.5),e='lin',ra=150,rf=164,b=152,la=225,lf=258,H=-4,C=-5,L=-12,nod=-114,rt=62,rs=57,rb=68,lt=-32,ls=-56,lb=-62),
        k(7,src=(OVER,52),e='lin',ra=176,rf=182,b=184,la=270,lf=272,H=-8,C=8,L=-10,nod=-196,rt=146,rs=142,rb=150,lt=48,ls=24,lb=16,w=.42), k(9,src=(OVER,60),e='lin',up=0,g='foot',air=0,p=.9,F=15,B=20,R=.84,ra=210,rf=220,b=214,la=290,lf=300,l='loose',H=0,C=-2,L=-34,nod=-350,**dict.fromkeys(('rt','rs','rb','lt','ls','lb')),w=.5),
        k(12,src=(HEEL,11),e='in',p=0,H=128,C=66,K=2,L=2,nod=-356,ra=205,rf=226,b=196,lt=-10,ls=-60,rt=-92,rs=-98,w=.9), k(14,src=(HEEL,13),e='lin',H=88,C=24,K=2,L=-14,la=230,lf=222,lt=29,ls=27,lb=80,w=1.3), k(16.5,src=(HEEL,15),e='lin',H=50,C=-16,lt=30,ls=28),
        k(22,src=(HEEL,18),e='out',p=.3,H=10,C=-40,lt=-40,ls=-90,lb=-20,L=6,F=18,B=20,R=.95,w=.7), k(28,src=(IDLE,1),p=1,lt=None,ls=None,lb=None,rt=None,rs=None,H=46,C=30,K=2,L=10,F=21,B=25,R=.94,ra=222,rf=250,b=206,la=256,lf=262,w=.3), k(33,hold=True), home(48,nod=-355,b=322)],
        limbs={0:FOOT},enter=False),

    # ---- Takashi's
    'rem.p2.hollowEchoCut': clip('hollowEchoCut',[k(0,src=(DRAW,8)), k(4,src=(DRAW,11),e='out',**IAI), k(11,src=(DRAW,13),L=22,C=54,F=27,B=29,R=.935,nod=10,w=.1), k(16,src=(DRAW,19),e='in',h='right',hd=3.9,tip=(1.94,1.44,8),y=-34,**LONG,L=36,C=-18,F=27,B=32,R=.985,nod=0,w=1.6), k(18.5,src=(DRAW,21),e='lin',tip=(2.00,1.62,12),y=0,C=-16,L=39),
        k(24,src=(DRAW,23),e='out',ra=18,rf=34,b=38,C=26,L=8,w=.5), k(30,src=(SHEATHE,17),ra=34,rf=86,b=30,y=-180,la=-70,lf=-20,C=40,H=48,L=-4,F=19,B=23,R=.975,w=.2), k(36,src=(SHEATHE,35),e='in',**{**IAI,'fist':(.21,1.06),'F':16,'B':19,'R':.985,'L':-4,'C':62,'nod':10,'w':0.}), k(39,hold=True),
        k(43,src=(REAP,22),p=0,e='in',h='right',hd=3.9,H=105,C=100,K=2,L=8,nod=6,b=10,ra=-130,rf=-150,la=-150,lf=-170,w=.7), k(46,src=(REAP,29.5),e='lin',H=226,C=216,K=180,L=10,dn=8,rt=-34,rs=-32,w=1.2), k(48.5,src=(REAP,31.5),e='lin',H=262,C=250,K=362,rt=-33,rs=-31), k(55,src=(REAP,37),e='out',H=321,C=305,K=362,rt=None,rs=None,dn=2,L=6,w=.7),
        k(62,src=(REAP,44),p=.7,H=384,C=385,K=362,dn=0,L=4,F=20,B=24,R=.96,b=-16,w=.3), home(80,H=410,C=403,K=362)],limbs={1:FOOT}),

    # ---- time that stutters
    # He is stuck fast in the cut that has just missed. When the chime has gone he is somewhere else, and already half way through the next.
    'rem.p2.blinkCancel': clip('blinkCancel',[k(0,src=(OUTWARD,10)), k(6,src=(OUTWARD,21),ra=-62,rf=-150,b=-8,y=-176,r=1,**DEAD,C=-34,H=40,L=8,F=20,B=24,R=.955,w=.4), k(10,src=(OUTWARD,23),e='out',C=-42,L=10,w=.2), k(14,src=(OUTWARD,24.5),e='in',tip=(1.90,1.26,4),y=-24,r=.1,H=20,C=-24,L=19,F=25,B=29,R=.985,w=1.4),
        k(16,src=(OUTWARD,25.5),e='lin',tip=(1.98,1.22,2),y=0,r=0,C=-22,L=22), k(24,hold=True), k(26,cut=True,src=(BACK,15),ra=158,rf=104,b=140,y=0,la=-20,lf=20,l='loose',C=58,H=46,L=-4,F=18,B=22,R=.97,w=.34), k(33,src=(BACK,19),e='out',ra=164,rf=112,b=148,C=66,L=-7,w=.2),
        k(37,src=(BACK,24),e='in',tip=(1.86,1.42,7),**DEAD,H=40,C=-6,L=19,F=26,B=30,R=.985,w=1.5), k(39.5,src=(BACK,25),e='lin',tip=(1.92,1.16,-5),C=-18,L=22), k(46,src=(BACK,21),e='out',ra=-52,rf=-84,b=-50,C=-30,L=16,w=.8), k(52,hold=True), home(68)]),
    'rem.p2.memoryRewind': clip('memoryRewind',[k(0,src=(CAST,1)), k(7,src=(CAST,14),e='out',p=.6,ra=30,rf=76,b=70,h='both',hd=-6,L=-4,C=36,H=40,F=17,B=21,R=.975,w=.4), k(10,src=(CAST,44),e='out',p=1,ra=82,rf=122,b=142,L=-8,nod=-6,w=.5), k(20,src=(CAST,56),e='out',ra=90,rf=134,b=158,L=-13,nod=-4,F=18,B=23,R=.965,w=.15),
        k(26,src=(CAST,68),e='in',p=.4,tip=(1.74,1.02,-5),H=24,C=2,L=2,nod=4,F=28,B=31,R=.94,w=1.02,ln=36), k(29,src=(CAST,70),e='lin',p=.3,tip=(1.80,.52,-17),L=-4,ln=50), k(35,src=(CAST,72),e='out',tip=(1.56,.10,-32),L=-10,w=.17,ln=54), k(48,hold=True), home(66)]),
    # What is drawn of the second run begins where the first one began (SPLICES): he is already on his way down.
    'rem.p2.rewound': clip('rewound',[k(0,src=(CAST,56),ra=90,rf=134,b=158,h='both',hd=-6,L=-13,nod=-4,F=18,B=23,R=.965,C=36,H=40,w=.3), k(4,src=(LOW,2),e='in',p=1,ra=164,rf=190,b=6,y=170,h='right',l='claw',la=-60,lf=-50,H=48,C=56,L=6,F=24,B=27,R=.90,nod=4,w=.5), k(11,src=(LOW,6),e='out',R=.875,ra=170,rf=184,b=4,y=176,C=62,L=10,w=.1),
        k(16,src=(LOW,12),e='in',F=28,B=32,R=.93,tip=(1.84,.46,-13),la=-136,lf=-148,H=-12,C=-20,L=14,y=14,nod=0,w=1.4), k(18.5,src=(LOW,14),e='lin',tip=(1.90,.36,-15),H=-24,C=-34,L=16,y=-8), k(25,src=(LOW,17),e='out',ra=-58,rf=-82,b=-16,y=-60,C=-50,H=-40,L=12,w=.8), k(34,hold=True), home(56)],
        move=M('',56,[(16,20,'Low',10,'Blade',1.75,.25)]),enter=False),
    # Two of him stand across the arena with the blow already struck. Then he goes through both.
    'rem.p2.corruptedFrames': clip('corruptedFrames',[k(0,src=(SPIN,1)), k(5,src=(SPIN,2),ra=150,rf=130,b=110,**DEAD,C=50,H=46,L=-2,F=18,B=22,R=.965,w=.3), k(8,src=(SPIN,34),e='in',tip=(1.80,1.40,8),H=40,C=-6,L=14,F=26,B=30,R=.985,w=1.2), k(12,hold=True), k(16,src=(SPIN,9),e='in',ra=-172,rf=-178,b=-8,y=180,la=6,lf=10,l='claw',C=66,H=50,L=16,F=29,B=26,R=.965,w=1.), k(18,hold=True),
        k(21,src=(SPIN,2),e='out',ra=174,rf=190,b=8,y=168,la=-60,lf=-30,C=60,H=44,L=20,F=24,B=29,R=.93,nod=4,w=.2), k(28,src=(SPIN,3),C=66,L=23,F=24,B=30,R=.925,w=.1), k(32,src=(SPIN,7),e='in',tip=(1.84,1.24,3),y=24,**DEAD,H=30,C=-12,L=17,F=28,B=33,R=.985,nod=0,w=1.9), k(34,src=(SPIN,9),e='lin',tip=(1.90,1.20,0),y=-4,C=-26,L=19),
        k(40,src=(SPIN,12),e='out',ra=-64,rf=-140,b=-8,y=-172,r=1,C=-44,L=14,F=22,B=27,R=.95,w=.6), k(46,src=(SPIN,30),e='out',C=-50,L=18,F=22,B=29,R=.93,w=.2), k(50,src=(SPIN,34),e='in',tip=(1.84,1.20,2),y=-24,r=.1,C=-8,L=17,F=28,B=33,R=.985,w=1.9), k(52,src=(SPIN,35),e='lin',tip=(1.90,1.22,2),y=0,r=0,C=4,L=18),
        k(59,src=(SPIN,38),e='out',ra=6,rf=34,b=30,C=24,L=4,w=.9), k(66,hold=True), home(86)]),
    'rem.p2.glitchPush': clip('glitchPush',[k(0,src=(AREA,1)), k(4,src=(AREA,12),e='out',ra=-140,rf=-126,b=-150,h='right',l='open',palm=(.02,1.20),C=6,H=36,L=4,F=17,B=23,R=.95,w=.3), k(9,src=(ELBOW,16),palm=(-.06,1.20),C=-4,L=2,w=.1), k(13,src=(ELBOW,22),e='in',palm=(.86,1.27),C=72,H=52,L=14,F=25,B=30,R=.985,w=1.3),
        k(15.5,src=(ELBOW,24),e='lin',palm=(.90,1.27),C=78,L=17), k(22,src=(ELBOW,28),e='out',palm=(.66,1.20),C=70,L=10,w=.6), home(40)],limbs={0:PALM}),
}
# The renderer spreads the drawings of `rewound` by these frames: only what is drawn of it, from frame 18 on.
TIMING['moves']['rem.p2.rewound'] = [56,[[16,20]]]
# Not drawn twice: the game cuts what runs backwards out of the clip before (SpriteSplices.ActFour.cs). (clip, its exposures in their order, each one picture), and then all of the clip itself.
BACKWARDS = {'rem.p2.rewound':('rem.p2.memoryRewind',(18,17,16,15,14,13,12,11,10))}
