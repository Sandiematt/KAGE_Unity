"""Soma's blows in One Cut, one line an exposure (soma_keys.py). Plumb Line, The Held Breath and the lie are in soma_attacks.py. The moves are in docs/act3-sprite-moves/soma.md, and their hit
points in soma_reach.json."""
from characters.soma import DRAW1, DRAW2, GREAT, IDLE, SAYA
from characters.soma_keys import STILL, draw, drawn, home, k

STAB = 'Polearm/Bayonet Stab'
FALL, STRING, REAP = GREAT+'slash', GREAT+'slash (2)', GREAT+'slash (3)'
CUT = dict(kind='slash', cancel=12, settle=True, enter=True)

CLIPS = {
    # His elbow goes out wide of his ear, and a slant from Kage's shoulder to his hip.
    'soma.fallingSleeve': drawn([*draw(la=-30,lf=10,C=40), k(17,src=(DRAW2,8),b=128,c='hand',ra=112,rf=118,la=0,lf=30,w=.5),
        k(20,src=(FALL,19),b=26,h='both',F=26,B=30,R=.98,H=36,C=24,L=8,ra=26,rf=14,la=14,lf=16,w=1.1), k(22,src=(FALL,21),b=-12,F=27,B=32,R=.985,H=34,C=18,L=14,ra=-10,rf=-10,la=-18,lf=-4,w=.9),
        k(26,src=(FALL,23),b=-19,ra=-18,rf=-18,la=-26,lf=-10,w=.5), k(40,src=(FALL,25),L=12,w=.2), *home(54)], STILL, strikes=[6], **CUT),
    # He sinks with the foot, the blade goes out behind him and not over him, and round at the shins.
    'soma.lowWater': drawn([*draw(foot=25,back=27,reach=.955,L=6,la=-44,lf=-14), k(17,src=(REAP,22),b=-14,y=180,c='hand',C=54,H=48,ra=152,rf=170,la=-50,lf=-20,w=.4),
        k(20,src=(REAP,28),b=-12,y=70,h='both',F=26,B=33,R=.97,H=34,C=14,L=20,ra=-40,rf=-34,la=-50,lf=-20,w=1.), k(22,src=(REAP,31),b=-16,y=0,F=27,B=34,R=.97,H=30,C=4,L=26,ra=-36,rf=-28,la=-46,lf=-18,w=.9),
        k(26,src=(REAP,33),b=-18,y=-10,w=.5), k(40,src=(REAP,35),L=22,w=.2), *home(54)], STILL, strikes=[6], **{**CUT,'kind':'low'}),
    # He looks up, and the odachi comes straight out over his own head.
    'soma.birdOverTheStair': drawn([*draw(foot=17,back=17,reach=.97,L=-10,la=-40,lf=6), k(16,src=(DRAW2,8),b=112,c='hand',ra=104,rf=104,la=-90,lf=-60,L=-12,w=.8),
        k(18,src=(DRAW2,10),b=78,ra=78,rf=76,la=-120,lf=-140,L=-10,C=20,H=36,w=1.), k(20,src=(DRAW2,12),b=44,ra=50,rf=40,L=-4,C=8,w=.9), k(24,src=(DRAW2,13),b=18,ra=24,rf=14,w=.5),
        k(34,src=(DRAW2,14),b=10,ra=14,rf=6,w=.2), *home(48)], STILL, strikes=[6], nod=[0,-10,-18,-20,-20,-20,-18,-8,0,0,0,0,0], **CUT),
    # The blade level behind his neck, and level across at the height of a head.
    'soma.reed': drawn([*draw(la=-14,lf=30,C=34), k(17,src=(STRING,20),b=4,y=180,c='hand',C=52,H=46,ra=166,rf=184,la=-10,lf=30,w=.4),
        k(20,src=(STRING,24),b=1,y=80,F=25,B=28,R=.985,H=34,C=10,L=0,ra=20,rf=12,la=-110,lf=-140,w=1.2), k(22,src=(STRING,26),b=0,y=0,F=26,B=30,R=.985,H=28,C=-12,L=-2,ra=11,rf=6,la=-146,lf=-166,w=1.1),
        k(26,src=(STRING,28),b=-2,y=-10,w=.6,l='open'), k(38,src=(STRING,29),b=-8,ra=4,rf=-2,w=.2), *home(52)], STILL, strikes=[6], **CUT),
    # The point comes over his head and straight out: for whoever waits at three metres.
    'soma.threshold': drawn([*draw(foot=20,back=19,la=-40,lf=0), k(17,src=(STAB,20),b=14,c='hand',h='both',C=60,H=48,L=-2,ra=62,rf=20,la=30,lf=20,w=.5),
        k(20,src=(STAB,31),b=2,h='right',F=28,B=33,R=.985,H=32,C=-6,L=4,ra=8,rf=2,la=-140,lf=-160,w=1.3), k(22,src=(STAB,35),b=0,F=29,B=34,R=.985,H=26,C=-24,L=2,ra=-2,rf=0,la=-158,lf=-172,w=1.2),
        k(26,src=(STAB,37),w=.6,l='open'), k(38,src=(STAB,39),b=2,ra=0,rf=2,w=.2), *home(52)], STILL, strikes=[6], **{**CUT,'kind':'thrust'}),
    # The back foot goes, as if he left. He stops, and cuts where one would have followed him to.
    'soma.stepNotTaken': drawn([k(0,src=(DRAW1,1)), k(5,src=(DRAW1,9),ra=96,rf=146,C=50,L=-9,F=8,B=17,R=.98,r='grip',w=-.3), k(9,src=(DRAW1,14),F=11,B=25,R=.965,ra=112,rf=152,C=56,H=54,L=-12,la=-60,lf=-30,w=-.4),
        k(15,src=(DRAW1,16),F=13,B=27,R=.955,w=0.), k(15), k(18,src=(DRAW2,8),b=122,c='hand',ra=112,rf=112,la=0,lf=30,L=-8,w=.5),
        k(21,src=(FALL,19),b=34,h='both',F=26,B=30,R=.98,H=36,C=24,L=8,N=0,ra=30,rf=18,la=16,lf=18,w=1.1), k(23,src=(FALL,21),b=-6,F=27,B=32,R=.985,H=34,C=18,L=13,ra=-10,rf=-10,la=-18,lf=-4,w=.9),
        k(27,src=(FALL,23),b=-15,ra=-18,rf=-16,la=-24,lf=-8,w=.5), k(41,src=(FALL,25),w=.2), *home(55)], STILL, strikes=[6], **CUT),
    # Both hands hang, the white goes out of his face, and he listens.
    'soma.eyesShut': drawn([k(0,src=(IDLE,1)), k(3,src=(IDLE,3),nod=8,L=-7), k(8,src=(IDLE,6),nod=12,L=-6), k(8), k(8), k(8), k(16,src=(IDLE,10),nod=6), k(24,src=(IDLE,14),nod=0,L=-8)], {**STILL,'nod':0},
        kind='none', strikes=[1], cancel=6, settle=True, breathe=True, dies=1, wake=9, limb=('LeftHand',.6)),
    # And opened. No draw to be seen: the odachi is over his head already.
    'soma.eyesOpen': drawn([k(0,src=(DRAW1,12),ra=104,rf=150,r='grip'), k(3,src=(DRAW2,5),b=196,c='hand',F=14,B=14,R=.975,H=44,C=46,ra=118,rf=128,la=-20,lf=20,w=.5),
        k(7,src=(DRAW2,8),b=126,F=18,B=20,R=.97,H=42,C=42,ra=112,rf=116,la=0,lf=30,w=.7), k(7), k(10,src=(STRING,23),b=22,h='both',F=26,B=30,R=.985,H=34,C=14,L=4,ra=20,rf=12,la=6,lf=14,w=1.3),
        k(12,src=(STRING,26),b=-9,F=27,B=32,R=.985,H=30,C=2,L=8,ra=-6,rf=-6,la=-14,lf=-2,w=1.), k(16,src=(STRING,28),b=-14,ra=-12,rf=-12,la=-20,lf=-6,w=.5), k(28,src=(STRING,29),w=.2), *home(40)], STILL, strikes=[4], **{**CUT,'cancel':8}),

    # ---- chest to chest. The sword stays where it is.
    # His face turns away, and then the rest of him: the end of the scabbard comes round at Kage's ankles.
    'soma.turnedAway': drawn([k(0,src=(IDLE,1)), k(5,src=(IDLE,3),H=66,C=64,L=-8), k(9,src=(IDLE,5),H=84,C=92,L=-4,F=8,B=8,R=.985), k(9), k(12,src=(IDLE,7),H=132,C=150,L=-5,F=16,B=16,R=.97,la=-60,lf=-40,w=.8),
        k(14,src=(IDLE,8),H=150,C=172,L=-3,F=17,B=17,R=.965,w=.7), k(18,src=(IDLE,9),w=.4), k(26,src=(IDLE,11),H=110,C=110,L=-2,F=12,B=12,R=.98,w=.2), k(38,src=(IDLE,14),**{n:v for n,v in STILL.items() if n not in ('c','b')})], STILL,
        kind='kick', strikes=[4], cancel=7, settle=True, head_yaw=[2,-20,-40,-40,-30,-20,-10,0,2], kick=[0,0,-8,-8,2,6,4,0,0]),
    # His weight on the back leg; the elbow of the empty hand up under the jaw.
    'soma.stairKnee': drawn([k(0,src=('Unarmed/Elbow Uppercut Combo',1)), k(5,src=(STAB,12),F=9,B=15,R=.975,H=56,C=62,L=-12,la=-130,lf=-60,w=.2), k(9,src=(STAB,17),F=10,B=17,R=.96,H=58,C=68,L=-14,la=-140,lf=-40), k(9),
        k(12,src=(STAB,32),F=22,B=24,R=.98,H=38,C=74,L=0,la=22,lf=150,w=.9), k(14,src=(STAB,35),F=23,B=26,R=.985,H=36,C=80,L=-4,la=52,lf=164,w=.8), k(18,src=(STAB,37),w=.4), k(26,src=(STAB,44),F=16,B=17,R=.985,C=60,la=0,lf=100,w=.2),
        k(38,src=(STAB,57),**{n:v for n,v in STILL.items() if n not in ('c','b')})], {**STILL,'l':'fist'}, kind='palm', strikes=[4], cancel=7, settle=True, limb=('LeftArm',1.)),
    # The open left hand between them, slowly, and out.
    'soma.makeRoom': drawn([k(0,src=('Great Sword Pack/spell cast',1)), k(5,src=('Great Sword Pack/spell cast',4),la=-20,lf=60,F=6,B=7,R=.985,C=48), k(9,src=('Great Sword Pack/spell cast',6),la=-46,lf=78,F=9,B=13,R=.975,C=54,L=-9), k(9),
        k(12,src=('Great Sword Pack/spell cast',10),la=6,lf=14,F=22,B=25,R=.985,H=38,C=80,L=2,w=.9), k(14,src=('Great Sword Pack/spell cast',14),la=8,lf=8,F=23,B=27,R=.985,H=36,C=88,L=4,w=.8),
        k(18,src=('Great Sword Pack/spell cast',18),w=.4), k(26,src=('Great Sword Pack/spell cast',24),la=-10,lf=20,F=14,B=15,R=.985,C=66,L=-4,w=.2), k(38,src=('Great Sword Pack/spell cast',30),**{n:v for n,v in STILL.items() if n not in ('c','b')})],
        {**STILL,'l':'open'}, kind='palm', strikes=[4], cancel=7, settle=True, limb=('LeftHand',.6)),
}
