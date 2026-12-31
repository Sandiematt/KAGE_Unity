"""Soma's blows in Two Breaths, one line an exposure (soma_keys.py). The Swallow Turns and The Empty Scabbard are in soma_attacks.py. The moves are in docs/act3-sprite-moves/soma.md, and their hit
points in soma_reach.json."""
from characters.soma import DRAW2, GREAT, IDLE
from characters.soma_keys import OPEN, drawn, k

STAB = 'Polearm/Bayonet Stab'
CAST = 'Great Sword Pack/spell cast'
SHIELD = 'Pro Sword and Shield Pack/sword and shield '
FALL, STRING, REAP, SPIN, RUN = GREAT+'slash', GREAT+'slash (2)', GREAT+'slash (3)', GREAT+'high spin attack', GREAT+'run (2)'
TWO = dict(stance='two', settle=True, enter=True, blow='both')
# The odachi kept out of the way while the short one works, and the short one while the odachi does.
KEPT, TUCKED = dict(b=142,ra=126,rf=104), dict(o=170,la=-140,lf=-168)


def back(t):
    """The last line of every pair: his stance."""
    return k(t,src=(IDLE,1),y=0,oy=0,s=0,**OPEN)


CLIPS = {
    # A flat jab of the short one, for a guard. The long one onto the guard, with everything he has.
    'soma.shorterWord': drawn([k(0,src=(IDLE,1)), k(4,src=(CAST,3),**KEPT,o=4,F=20,B=22,R=.955,C=30,L=0,la=-118,lf=10,w=.4), k(8,src=(CAST,5),o=2,la=-126,lf=14,C=28), k(8),
        k(11,src=(CAST,10),o=0,F=26,B=30,R=.985,H=34,C=66,L=6,la=2,lf=2,w=1.1), k(13,src=(CAST,14),o=0,C=70,la=0,lf=0,w=.9), k(20,src=(FALL,10),b=116,ra=118,rf=104,o=26,F=20,B=20,R=.97,H=40,C=40,L=-6,la=-20,lf=40,w=.4),
        k(27,src=(FALL,15),b=113,o=30,L=-9,C=42,la=-14,lf=44), k(27), k(30,src=(FALL,19),b=30,F=25,B=29,R=.98,H=34,C=16,L=10,ra=36,rf=20,o=172,la=-120,lf=-150,w=1.3), k(32,src=(FALL,22),b=-16,F=27,B=32,R=.975,H=30,C=4,L=20,ra=-24,rf=-24,**TUCKED,w=1.1),
        k(36,src=(FALL,24),b=-18,w=.6), k(46,src=(FALL,25),L=17,w=.4), back(62)], OPEN, kind='slash', strikes=[4,9], cancel=13, **TWO),
    # At the shins; and the short one straight up, for whoever jumped it.
    'soma.stepAndSky': drawn([k(0,src=(IDLE,1)), k(5,src=(REAP,16),b=-10,y=180,o=18,ra=150,rf=168,F=27,B=28,R=.95,H=46,C=52,L=6,la=-46,lf=-12,w=.4), k(9,src=(REAP,22),b=-16,C=56,L=9), k(9),
        k(12,src=(REAP,28),b=-13,y=70,F=26,B=33,R=.97,H=34,C=14,L=20,ra=-40,rf=-34,**TUCKED,w=1.1), k(14,src=(REAP,31),b=-18,y=0,F=27,B=34,R=.97,H=30,C=2,L=26,ra=-36,rf=-28,w=.9),
        k(20,src=(REAP,34),b=-20,o=-24,F=26,B=30,R=.96,H=34,C=16,L=22,ra=-44,rf=-34,la=-86,lf=-50,w=.4), k(26,src=(REAP,35),o=-20,L=20,la=-90,lf=-46), k(26),
        k(29,src=(SHIELD+'slash (3)',22),b=-46,o=52,F=26,B=26,R=.98,H=40,C=60,L=-4,ra=-70,rf=-50,la=46,lf=58,w=1.2), k(32,src=(SHIELD+'slash (3)',27),b=-50,o=80,C=66,L=-12,la=74,lf=80,w=1.), k(37,src=(SHIELD+'slash (3)',30),o=84,w=.6),
        k(46,src=(SHIELD+'slash (3)',34),b=10,ra=20,rf=40,o=60,la=40,lf=60,L=-6,C=44,w=.5), back(62)], OPEN, kind='low', strikes=[4,9], cancel=13, nod=[0,4,6,6,8,8,-6,-14,-14,-20,-24,-22,-6,0], **TWO),
    # Both points come up under him.
    'soma.underTheEaves': drawn([k(0,src=(IDLE,1)), k(4,src=(STRING,62),b=-28,o=-20,F=25,B=26,R=.945,L=10,C=34,ra=-70,rf=-30,la=-80,lf=-40,w=.3), k(9,src=(STRING,72),b=-32,o=-24,L=14), k(9),
        k(12,src=(STRING,79),b=46,o=42,F=26,B=28,R=.985,H=34,C=20,L=-2,ra=30,rf=44,la=36,lf=46,w=1.3), k(14,src=(STRING,82),b=78,o=70,C=16,L=-12,ra=66,rf=74,la=66,lf=74,w=1.1), k(18,src=(STRING,85),b=84,o=74,w=.7), k(26,src=(STRING,90),b=96,o=60,la=40,lf=60,w=.5), back(42)],
        OPEN, kind='slash', strikes=[4], cancel=7, nod=[0,-12,-20,-20,-20,-24,-22,-10,0], **TWO),
    # Level at his head; and the short one along the deck, for whoever stays down there.
    'soma.reedAndRoot': drawn([k(0,src=(IDLE,1)), k(4,src=(STRING,16),b=4,y=180,o=14,F=24,B=22,R=.95,H=46,C=48,L=0,ra=166,rf=182,la=-26,lf=14,w=.4), k(9,src=(STRING,20),b=2,C=52), k(9),
        k(12,src=(STRING,24),b=1,y=80,F=25,B=28,R=.985,H=34,C=10,L=0,ra=20,rf=12,**TUCKED,w=1.2), k(14,src=(STRING,26),b=0,y=0,F=26,B=30,R=.985,H=28,C=-12,L=-2,ra=11,rf=6,w=1.),
        k(20,src=(SHIELD+'slash (5)',14),b=104,ra=114,rf=100,o=-14,oy=180,F=26,B=30,R=.93,H=30,C=0,L=20,la=-130,lf=-150,w=.4), k(24,src=(SHIELD+'slash (5)',17),b=112,ra=118,rf=104,L=24,la=-134,lf=-154), k(24),
        k(27,src=(SHIELD+'slash (5)',21),b=130,ra=118,rf=120,o=-6,oy=60,F=29,B=34,R=.925,H=42,C=60,L=40,la=-56,lf=-46,w=1.1), k(29,src=(SHIELD+'slash (5)',24),b=136,o=-8,oy=0,H=46,C=72,L=43,la=-50,lf=-34,w=.9), k(34,src=(SHIELD+'slash (5)',27),w=.5),
        k(44,src=(SHIELD+'slash (5)',31),o=0,L=22,C=50,R=.945,B=29,la=-36,lf=-16), back(60)], OPEN, kind='slash', strikes=[4,9], cancel=13, **TWO),
    # A long thrust; and the short one out behind his own back, without turning round.
    'soma.throughAndBack': drawn([k(0,src=(IDLE,1)), k(4,src=(STAB,14),b=8,o=40,F=22,B=22,R=.955,H=48,C=58,L=-2,ra=-172,rf=16,la=0,lf=40,w=.4), k(9,src=(STAB,19),b=4,o=46,C=62,ra=-168,rf=14), k(9),
        k(12,src=(STAB,31),b=2,F=28,B=33,R=.985,H=32,C=-6,L=4,ra=6,rf=2,**TUCKED,w=1.3), k(14,src=(STAB,35),b=0,F=29,B=34,R=.985,H=26,C=-22,L=2,ra=0,rf=0,w=1.1),
        k(21,src=(STAB,38),b=-8,o=174,F=27,B=28,R=.97,H=40,C=30,L=2,ra=-40,rf=12,la=-70,lf=20,w=.5), k(27,src=(STAB,40),b=-9,o=176,C=34,la=-60,lf=30), k(27),
        k(30,src=(CAST,10),b=-10,o=180,F=24,B=29,R=.985,H=56,C=92,L=-12,ra=-20,rf=-12,la=176,lf=180,w=.8), k(32,src=(CAST,14),b=-10,o=180,C=100,L=-16,la=178,lf=181,w=.6), k(37,src=(CAST,18),w=.4),
        k(47,src=(CAST,24),b=20,ra=30,rf=30,o=120,la=-120,lf=120,C=60,L=-4,H=44), back(62)], OPEN, kind='thrust', strikes=[4,9], cancel=13, **TWO),
    # Down where he stands; the point stops at the height of a knee, and runs on after whoever stepped back.
    'soma.doorAndWall': drawn([k(0,src=(IDLE,1)), k(5,src=(FALL,12),b=112,o=34,F=22,B=20,R=.96,H=42,C=40,L=-6,ra=112,rf=104,la=10,lf=40,w=.4), k(10,src=(FALL,15),b=116,o=38,L=-9,C=42), k(10),
        k(13,src=(FALL,19),b=34,F=25,B=29,R=.98,H=34,C=16,L=8,ra=40,rf=22,o=150,la=-110,lf=-140,w=1.2), k(15,src=(FALL,21),b=-10,F=26,B=31,R=.985,H=32,C=8,L=14,ra=-16,rf=-14,**TUCKED,w=1.),
        k(22,src=(STAB,24),b=2,o=20,F=26,B=28,R=.945,H=46,C=52,L=10,ra=-150,rf=-10,la=-40,lf=-4,w=.4), k(28,src=(STAB,27),b=3,L=12,C=56), k(28), k(31,src=(STAB,32),b=3,F=29,B=33,R=.98,H=30,C=-4,L=14,ra=-10,rf=-4,**TUCKED,w=1.4),
        k(33,src=(STAB,36),b=1,F=30,B=35,R=.985,H=26,C=-20,L=14,ra=-10,rf=-6,w=1.2), k(38,src=(STAB,38),w=.6), k(48,src=(STAB,42),b=6,o=120,C=8,L=8,la=-90,lf=-60), back(64)], OPEN, kind='slash', strikes=[4,9], cancel=13, **TWO),
    # His back, and both blades out: the long one at a head, the short one at an ankle.
    'soma.twoShores': drawn([k(0,src=(IDLE,1)), k(5,src=(SPIN,6),b=4,y=180,o=-10,oy=180,F=25,B=24,R=.95,H=70,C=96,L=4,ra=166,rf=182,la=-150,lf=-160,w=.4), k(11,src=(SPIN,12),b=2,H=76,C=108,L=6), k(11),
        k(14,src=(SPIN,24),b=1,y=80,o=-24,oy=100,F=26,B=29,R=.965,H=40,C=30,L=8,ra=22,rf=14,la=-86,lf=-70,w=1.3), k(16,src=(SPIN,29),b=0,y=0,o=-12,oy=50,F=27,B=31,R=.965,H=36,C=24,L=12,ra=14,rf=8,la=-64,lf=-50,w=1.2),
        k(18,src=(SPIN,30),b=-1,o=-10,oy=0,L=16,C=30,la=-36,lf=-24,w=1.), k(20,src=(SPIN,31),b=-2,o=-13,L=17,w=.7), k(28,src=(SPIN,33),b=-26,y=-10,o=-26,oy=-10,C=34,L=10,ra=-20,rf=-16,la=-56,lf=-36,w=.5), k(36,src=(SPIN,34),b=-28), back(52)],
        OPEN, kind='spin', strikes=[4,6], cancel=9, head_yaw=[2,-30,-50,-50,2,2,2,2,2,2,2], **TWO),
    # He runs with the odachi trailing, cuts as he goes by, and the short one goes back under his arm.
    'soma.downTheStair': drawn([k(0,src=(IDLE,1)), k(4,src=(RUN,2),b=-8,y=180,o=20,ra=156,rf=172,la=-30,lf=10,H=30,C=30,L=14,w=.9), k(10,src=(RUN,8),w=1.2), k(16,src=(RUN,14)), k(20,src=(RUN,18)),
        k(23,src=(STRING,50),b=4,y=70,F=28,B=32,R=.985,H=30,C=0,L=6,ra=2,rf=2,**TUCKED,w=1.5), k(25,src=(STRING,54),b=-2,y=0,F=29,B=34,R=.985,H=26,C=-16,L=4,ra=-4,rf=-4,w=1.3),
        k(32,src=(STAB,38),b=-14,o=174,F=27,B=28,R=.97,H=40,C=30,L=2,ra=-20,rf=-14,la=-70,lf=20,w=.6), k(38,src=(STAB,40),o=176,C=34,la=-60,lf=30), k(38),
        k(41,src=(CAST,10),b=-14,o=180,F=24,B=29,R=.985,H=56,C=92,L=-12,ra=-24,rf=-16,la=175,lf=179,w=.8), k(43,src=(CAST,14),o=180,C=100,L=-16,la=177,lf=180,w=.6), k(48,src=(CAST,18),w=.4),
        k(56,src=(CAST,24),b=20,ra=30,rf=30,o=120,la=-120,lf=120,C=60,L=-4,H=44), back(70)], OPEN, kind='slash', strikes=[5,10], cancel=13, **{**TWO,'stand':None}),
    # The short one across the long one before his breast.
    'soma.crossed': drawn([k(0,src=(IDLE,1)), k(3,src=(SHIELD+'block idle',1),b=58,o=118,F=24,B=22,R=.95,H=46,C=44,L=-2,ra=-46,rf=30,la=-10,lf=54,w=.2), k(8,src=(SHIELD+'block idle',6)), k(8), k(8), k(20,src=(SHIELD+'block idle',14),w=.4), back(30)],
        OPEN, kind='none', strikes=[1], cancel=5, breathe=True, stance='two', settle=True, enter=True),
    # His blade goes one way and the short sword the other.
    'soma.crossedAnswer': drawn([k(0,src=(SHIELD+'block idle',1),b=58,o=118,F=24,B=22,R=.95,H=46,C=44,L=-2,ra=-46,rf=30,la=-10,lf=54), k(4,src=(SHIELD+'slash (2)',26),b=108,o=-8,oy=180,ra=112,rf=102,la=-140,lf=-164,H=30,C=6,L=0,w=.5), k(8,src=(SHIELD+'slash (2)',29),b=114,C=0), k(8),
        k(11,src=(SHIELD+'slash (2)',33),**KEPT,o=2,oy=60,F=26,B=30,R=.985,H=40,C=66,L=4,la=-4,lf=2,w=1.1), k(13,src=(SHIELD+'slash (2)',36),o=-4,oy=0,C=82,L=5,la=-2,lf=-2,w=.9), k(17,src=(SHIELD+'slash (2)',38),w=.6), k(25,src=(SHIELD+'slash (2)',40),o=-8,C=60,la=-20,lf=-6), back(38)],
        OPEN, kind='slash', strikes=[4], cancel=7, stance='two', settle=True, blow='off'),

    # ---- chest to chest
    # The pommel of the short one up under the jaw, and the blade across the belly he has left there.
    'soma.shortAnswer': drawn([k(0,src=(IDLE,1)), k(4,src=(STAB,14),**KEPT,o=40,F=18,B=20,R=.955,H=46,C=42,L=-6,la=-120,lf=40,w=.3), k(8,src=(STAB,18),o=44,la=-126,lf=46,C=40), k(8),
        k(11,src=(STAB,32),o=118,F=22,B=25,R=.985,H=38,C=70,L=-2,la=8,lf=60,w=1.), k(13,src=(STAB,35),o=124,C=76,L=-6,la=14,lf=66,w=.8), k(19,src=(SHIELD+'slash (2)',27),o=-10,oy=180,F=20,B=22,R=.965,H=32,C=10,L=0,la=-136,lf=-160,w=.4), k(23,src=(SHIELD+'slash (2)',29),C=4), k(23),
        k(26,src=(SHIELD+'slash (2)',33),o=2,oy=60,F=25,B=29,R=.985,H=40,C=64,L=6,la=-14,lf=-4,w=1.), k(28,src=(SHIELD+'slash (2)',36),o=-3,oy=0,C=78,L=8,la=-12,lf=-8,w=.8), k(33,src=(SHIELD+'slash (2)',38),w=.5), k(40,src=(SHIELD+'slash (2)',40),C=50,la=-26,lf=-4), back(52)],
        OPEN, kind='palm', strikes=[4,9], cancel=13, **{**TWO,'blow':'off'}),
    # The blades cross before his throat, and open.
    'soma.bothDoors': drawn([k(0,src=(IDLE,1)), k(5,src=(SHIELD+'power up',9),b=62,o=116,F=20,B=18,R=.965,H=46,C=46,L=-6,ra=4,rf=50,la=10,lf=52,w=.3), k(10,src=(SHIELD+'power up',14),b=58,o=121,L=-9,C=48,ra=2,rf=56,la=8,lf=58), k(10),
        k(13,src=(SHIELD+'power up',18),b=96,o=62,F=25,B=28,R=.98,H=40,C=42,L=4,ra=16,rf=26,la=16,lf=26,w=1.1), k(15,src=(SHIELD+'power up',21),b=132,o=14,F=26,B=29,R=.98,C=52,L=6,ra=104,rf=60,la=14,lf=16,w=1.), k(20,src=(SHIELD+'power up',24),b=138,o=6,ra=116,rf=84,w=.7),
        k(30,src=(SHIELD+'power up',30),o=4,C=40,L=4,ra=116,rf=90,la=0,lf=8), back(46)], OPEN, kind='slash', strikes=[4], cancel=7, **{**TWO,'blow':'off'}),
    # Both guards against his chest, and out.
    'soma.noRoom': drawn([k(0,src=(IDLE,1)), k(4,src=(GREAT+'attack',4),b=94,o=82,F=17,B=19,R=.96,H=46,C=46,L=-6,ra=-110,rf=40,la=-104,lf=44,w=.3), k(9,src=(GREAT+'attack',8),b=97,o=84,F=18,B=21,L=-8), k(9),
        k(12,src=(GREAT+'attack',14),b=90,o=78,F=25,B=28,R=.985,H=36,C=30,L=6,ra=0,rf=10,la=0,lf=8,w=1.1), k(14,src=(GREAT+'attack',18),b=88,o=76,F=26,B=30,L=8,ra=2,rf=2,la=2,lf=0,w=1.), k(18,src=(GREAT+'attack',22),w=.6), k(27,src=(GREAT+'attack',28),b=110,o=50,L=2,C=26,ra=50,rf=70,la=-20,lf=14), back(40)],
        OPEN, kind='palm', strikes=[4], cancel=7, limb=[('RightHand',.6),('LeftHand',.6)], **{f:v for f,v in TWO.items() if f!='blow'}),

    # ---- The Last Stair
    # Both swords lowered. He breathes in. The foot, and he goes through Kage with everything he has.
    'soma.lastStair': drawn([k(0,src=(IDLE,1)), k(5,src=(GREAT+'power up',14),b=-66,o=-50,F=9,B=8,R=.99,H=48,C=42,L=-8,ra=-76,rf=-60,la=-70,lf=-54,w=.2), k(12,src=(GREAT+'power up',20),L=-11,w=.05), k(12), k(18,src=(GREAT+'power up',22),L=-12),
        k(23,src=(STRING,46),b=-8,y=180,o=20,F=20,B=20,R=.96,H=44,C=52,L=2,ra=158,rf=176,la=-34,lf=6,w=.4), k(28,src=(STRING,48),F=22,B=22,C=56), k(28), k(31,src=(STRING,52),b=3,y=70,o=-4,F=28,B=33,R=.985,H=30,C=0,L=6,ra=4,rf=3,la=-20,lf=-12,w=1.7),
        k(33,src=(STRING,55),b=0,y=0,F=30,B=35,R=.985,H=26,C=-16,L=4,ra=-3,rf=0,la=-26,lf=-14,w=1.6), k(38,src=(STRING,57),w=1.), k(48,src=(STRING,58),w=.4)], OPEN, kind='slash', strikes=[8], cancel=11, stance='two', settle=False, enter=True, breathe=True, nod=[0,6,10,10,10,2,0,0,0,0,0,0]),
    # He stands where it has left him, and turns his head.
    'soma.lastLook': drawn([k(0,src=(STRING,58),b=0,F=30,B=35,R=.985,H=26,C=-16,L=4,ra=-3,rf=0,la=-26,lf=-14,o=-4,w=.3), k(4,src=(IDLE,3),b=-12,o=-14,F=26,B=28,R=.97,C=0,L=0,ra=-20,rf=-10,la=-40,lf=-20), k(8,src=(IDLE,6)), k(8), k(14,src=(IDLE,10),b=40,o=10,F=26,B=25,R=.95,H=36,C=22,L=2,ra=30,rf=50,la=-34,lf=0)],
        OPEN, kind='none', strikes=[1], cancel=4, stance='two', settle=False, enter=False, head_yaw=[2,24,60,60,2]),
    # Over him, near him, or after him.
    'soma.last.above': drawn([k(0,src=(IDLE,10),b=40,o=10,ra=30,rf=50), k(6,src=(STRING,66),b=-32,o=-24,F=26,B=27,R=.94,L=14,C=34,ra=-70,rf=-30,la=-80,lf=-40,w=.2), k(14,src=(STRING,73),b=-36,o=-28,L=17), k(14), k(17,src=(STRING,79),b=50,o=46,F=26,B=28,R=.985,H=34,C=20,L=-4,ra=34,rf=48,la=40,lf=50,w=1.5),
        k(19,src=(STRING,82),b=84,o=78,C=16,L=-14,ra=72,rf=80,la=72,lf=80,w=1.3), k(24,src=(STRING,85),b=88,o=78,w=.8), k(34,src=(STRING,90),b=104,o=60,la=40,lf=60,w=.5), back(50)], OPEN, kind='slash', strikes=[4], cancel=7, nod=[0,-16,-26,-26,-24,-28,-24,-10,0], stance='two', settle=True, blow='both', breathe=True),
    'soma.last.near': drawn([k(0,src=(IDLE,10),b=40,o=10,ra=30,rf=50), k(6,src=(FALL,23),b=-28,s=180,F=26,B=33,R=.975,H=30,C=4,L=24,ra=-62,rf=-34,**TUCKED,w=.2), k(14,src=(FALL,25),b=-32,L=27), k(14), k(17,src=(STRING,76),b=10,F=27,B=32,R=.985,H=26,C=-10,L=10,ra=-4,rf=10,o=-8,la=-40,lf=-8,w=1.5),
        k(19,src=(STRING,81),b=50,F=28,B=29,R=.985,H=20,C=-20,L=-6,ra=38,rf=48,la=-32,lf=-4,w=1.3), k(24,src=(STRING,84),b=70,ra=60,rf=68,L=-12,w=.8), k(34,src=(STRING,88),b=100,s=60,ra=96,rf=90,C=0,w=.5), back(50)], OPEN, kind='slash', strikes=[4], cancel=7, stance='two', settle=True, breathe=True),
    'soma.last.far': drawn([k(0,src=(IDLE,10),b=40,o=10,ra=30,rf=50), k(6,src=(FALL,12),b=112,F=20,B=19,R=.965,H=42,C=40,L=-7,ra=112,rf=104,la=-20,lf=20,w=.2), k(14,src=(FALL,15),b=116,L=-11), k(14), k(17,src=(FALL,19),h='both',b=34,F=27,B=31,R=.98,H=36,C=24,L=8,ra=30,rf=18,la=16,lf=18,w=1.6),
        k(19,src=(FALL,22),b=-16,F=29,B=34,R=.975,H=34,C=18,L=18,ra=-20,rf=-20,la=-26,lf=-12,w=1.4), k(24,src=(FALL,24),b=-19,w=.8), k(36,src=(FALL,25),L=16,w=.4), back(52)], OPEN, kind='slash', strikes=[4], cancel=7, stance='two', settle=True, breathe=True,
        off_carry=['hand']+['back']*7+['hand']),
    # The odachi in the deck, both hands on it, and he on one knee.
    'soma.lastSpent': dict(drawn([k(0,src=('Pro Magic Pack/Standing Idle To Crouch',1),b=60,o=10,ra=30,rf=50), k(6,src=('Pro Magic Pack/Standing Idle To Crouch',7),h='both',b=-60,ra=-30,rf=10,la=-20,lf=10,H=40,C=34,L=4), k(13,src=('Pro Magic Pack/Standing Idle To Crouch',15),b=-60,ra=-36,rf=-26,la=-40,lf=-20,H=38,C=30,L=8,w=.15),
        k(18,src=('Pro Magic Pack/Standing Idle To Crouch',17),b=-60,L=11), k(18), k(18), k(18), k(26,src=('Pro Magic Pack/Standing Idle To Crouch',9),b=-40,L=2,ra=0,rf=40,h='right'), back(38)], OPEN, kind='none', strikes=[2], cancel=7, stance='two', settle=True, breathe=True, nod=[0,8,18,24,24,24,24,8,0],
        ground=['foot','foot','body','body','body','body','body','foot','foot'], off_carry=['hand']+['back']*7+['hand']), stand=None, laid=0),
}
# Where a blow lands that is neither the odachi's nor the furthest point of him: the hand of the short sword behind his back, and its pommel.
for name,first,count in (('soma.throughAndBack',9,2),('soma.downTheStair',10,2),('soma.shortAnswer',4,2),('soma.stepAndSky',9,2)):
    CLIPS[name]['limbs'] = [('LeftHand',.6) if first<=i<first+count else None for i in range(len(CLIPS[name]['frames']))]
KNEE = dict(RightUpLeg=(-102,.97),RightLeg=(-190,.97),RightFoot=(-108,.95),LeftUpLeg=(-11,.97),LeftLeg=(-89,.97),LeftFoot=(-44,1.))
CLIPS['soma.lastSpent']['point'] = {**CLIPS['soma.lastSpent']['point'],**{bone:([a]*9,[0,.4,w,w,w,w,w,.4,0]) for bone,(a,w) in KNEE.items()}}
for clip in CLIPS.values():
    for name in [n for n,v in clip.items() if v is None]:
        del clip[name]
