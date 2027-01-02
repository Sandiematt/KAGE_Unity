"""Corrupted Rem, phase II, Arise: what he does with his own body, and what he has from phase I, drawn again on this one. His four calls are in corrupted_rem_states.py. Lines as in corrupted_rem_lines.py."""
from characters import corrupted_rem_p1
from characters.corrupted_rem_p1 import steady
from characters.corrupted_rem_lines import AK, B, MAGIC, S, again, drawn, home, k

SWIPE, STAB, FLEX, ROAR = B+'Mutant Swiping', AK+'Double Dagger Stab', S+'Mutant Flexing Muscles', S+'Mutant Roaring'
PUNCH, LEAP = S+'Mutant Punch', S+'Mutant Jump Attack'
ONE, TWO, THREE, BOTH, PRESS, PUSH = (MAGIC+n for n in ('1H Magic Attack 01','1H Magic Attack 02','1H Magic Attack 03','2H Magic Attack 01','2H Magic Attack 02','2H Magic Attack 04'))
LEFT, RIGHT = ('LeftHand',.5), ('RightHand',.5)
LINES = {
    # The claw from over his shoulder, the other hand under it, both up through a chin. Then both are out behind him like wings, and he does not breathe.
    'rem.twinImpale': ([k(0,src=(STAB,13)), k(5,src=(STAB,20),la=150,lf=168,C=8,H=28,L=8,R=.92,F=15,B=18,nod=6,l='hook',ra=-50,rf=10,w=.1), k(10,src=(STAB,26),la=154,lf=162,C=-14,H=16,L=18,R=.87,nod=-6,ra=-16,rf=22,w=0),
        k(13,src=(STAB,38),e='in',claw=(1.35,1.25),C=88,H=64,L=18,R=.97,F=22,B=26,nod=4,w=1.1,ra=-160,rf=-30,l='open'), k(16,src=(STAB,41),e='lin',L=21,C=92), k(20,src=(STAB,44),la=-118,lf=-10,C=46,H=44,L=24,R=.88,F=19,B=22,ra=-164,rf=-40,w=.3,r='open'),
        k(23,src=(STAB,48),e='in',rend=(1.40,1.05),C=-18,H=14,L=32,R=.91,F=23,B=27,w=1.,la=-172,lf=-150,nod=0), k(25.5,e='lin',L=35,C=-22), k(29,src=(STAB,53),ra=-96,rf=-70,la=-84,lf=-60,C=34,H=38,L=46,R=.82,F=19,B=21,nod=-4,w=.2),
        k(33,src=(STAB,40),e='in',claw=(1.40,1.45),rend=(1.30,1.62),C=62,H=54,L=2,R=.985,F=17,B=21,nod=-16,w=.9), k(35.5,e='lin',L=-4,la=38,lf=50,ra=52,rf=66), k(42,src=(STAB,24),la=164,lf=172,ra=204,rf=216,C=-16,H=14,L=42,R=.82,F=21,B=24,nod=-16,w=.1,l='open'), k(51,hold=True),
        k(56,src=(STAB,41),e='in',claw=(1.85,1.20),rend=(1.85,1.05),C=50,H=42,L=45,R=.98,F=24,B=31,fw=8,nod=-8,w=1.3), k(60,src=(STAB,44),e='lin',L=47,la=4,lf=2), k(67,src=(STAB,48),e='out',la=-26,lf=-44,ra=-40,rf=-58,L=46,R=.9,w=.5,nod=-2,fw=4), home(90)],
        dict(limbs={0:LEFT,1:RIGHT,2:LEFT,3:LEFT})),
    # He folds over himself until there is no face left, trembles, and is thrown open.
    'rem.voidRoar': ([k(0,src=(FLEX,50)), k(5,src=(FLEX,56),la=40,lf=100,ra=30,rf=96,C=50,L=10,R=.93,nod=18,w=.1), k(13,src=(FLEX,70),la=-58,lf=112,ra=-66,rf=118,C=36,H=40,L=58,N=14,R=.82,F=16,B=18,nod=46,l='hook',w=-.1), k(16,C=40,L=61,R=.80), k(18,C=33,L=59), k(20,C=40,L=63,R=.79,nod=50),
        k(22,src=(ROAR,36),e='in',palm=(1.10,1.15),ra=154,rf=166,C=90,H=70,L=20,R=.97,F=25,B=28,fw=8,nod=-14,w=-1.1,l='open',r='open'), k(25.5,src=(ROAR,40),e='lin',L=14,nod=-24), k(31,src=(ROAR,43),e='out',la=16,lf=32,ra=166,rf=142,L=-10,N=-8,R=.98,nod=-36,w=-.6,fw=2), k(36,src=(ROAR,45),L=-7,nod=-32,la=12,lf=26),
        k(42,src=(ROAR,57),la=-50,lf=-20,ra=-128,rf=-100,L=18,N=4,C=66,R=.92,F=18,B=20,fw=0,nod=12,w=.4), home(60)], dict(limbs={0:LEFT})),
    # He goes down into his own shadow as if the deck were water, comes out of somebody's back still folded up, and opens.
    'rem.goblinBlink': ([k(0,src=(TWO,10)), k(6,src=(TWO,15),e='in',L=60,N=12,R=.78,F=15,B=17,la=-98,lf=-76,ra=-106,rf=-84,C=34,H=36,nod=40,w=-.4), k(12,src=(TWO,16),L=82,N=20,R=.72,nod=66,la=-104,lf=-60,ra=-112,rf=-70,w=-.8),
        k(26,src=(SWIPE,20),cut=True,L=78,N=14,R=.73,F=16,B=18,C=18,H=26,la=-118,lf=-30,ra=-126,rf=-40,nod=30,l='hook',w=.9), k(29,L=66,nod=-22,C=6,w=.5), k(33,src=(SWIPE,25),e='out',la=166,lf=150,C=-34,H=10,L=24,N=0,R=.92,F=18,B=22,nod=-10,ra=-36,rf=8,w=.1), k(37,la=170,lf=156,L=28,C=-38,w=0),
        k(40,src=(SWIPE,38),e='in',claw=(1.75,1.15),C=88,H=68,L=36,R=.975,F=24,B=30,fw=8,nod=0,ra=-160,rf=-184,l='open',w=1.3), k(43,src=(SWIPE,38.8),e='lin',la=6,lf=2,L=38,fw=8), k(47,src=(SWIPE,43),e='lin',la=-6,lf=-28,L=22,C=94), k(53,src=(SWIPE,46),e='out',la=-10,lf=-38,L=25,R=.93,nod=-10,w=.5,fw=3,l='hook'), home(78)], dict(limbs={0:LEFT})),
    # One is let go with the claw, one with the other hand, and the last with everything he has.
    'rem.wispVolley': ([k(0,src=(ONE,4)), k(10,src=(ONE,13),la=66,lf=98,C=72,H=58,L=-10,R=.97,F=16,B=19,nod=-18,ra=-112,rf=-96,l='hook',w=.1), k(19,src=(ONE,17),la=72,lf=108,L=-13,nod=-22), k(23,la=110,lf=150,C=50,L=-15,nod=-4,w=0),
        k(26,src=(ONE,30),e='in',palm=(.86,1.22),C=90,H=64,L=22,R=.965,F=23,B=26,fw=5,nod=2,l='open',ra=-150,rf=-164,w=.9), k(29,e='lin',L=25), k(35,src=(THREE,17),la=-96,lf=-50,ra=-178,rf=-150,C=34,H=36,L=30,R=.88,F=19,B=22,fw=2,nod=-8,r='hook',w=.2),
        k(40,src=(THREE,29),e='in',fist=(.84,1.42),C=-22,H=18,L=18,R=.97,F=22,B=26,fw=6,nod=-6,r='open',la=-160,lf=-140,w=.9), k(43,src=(THREE,31),e='lin',ra=34,rf=48,L=15), k(50,src=(BOTH,29),la=104,lf=136,ra=112,rf=146,C=44,H=42,L=-18,R=.985,F=15,B=20,fw=0,nod=-24,l='hook',w=-.1),
        k(54,src=(BOTH,40),e='in',palm=(.92,1.32),fist=(.84,1.20),C=52,H=46,L=36,R=.95,F=25,B=29,fw=7,nod=-8,l='open',w=1.2), k(58,src=(BOTH,43),e='lin',L=40,la=-14,lf=-22,ra=-20,rf=-28), k(67,src=(BOTH,52),e='out',la=-36,lf=-30,ra=-60,rf=-50,L=36,R=.91,nod=4,fw=4,w=.4), home(84)], {}),
    # What is between his hands does not want to be there. He bends over it and presses, and his face is lit from below.
    'rem.wispMaw': ([k(0,src=(PRESS,4)), k(5,src=(PRESS,11),la=24,lf=6,ra=-178,rf=-170,C=70,H=56,L=-4,R=.95,nod=8,l='open',r='open',w=.2), k(12,src=(PUSH,14),la=-34,lf=14,ra=-78,rf=-26,C=56,H=48,L=20,R=.91,F=18,B=20,nod=16,w=.1), k(20,src=(PUSH,17),la=-42,lf=4,ra=-74,rf=-16,L=28,R=.88,nod=26), k(24,la=-38,lf=10,ra=-76,rf=-22,L=25),
        k(30,la=-50,lf=-4,ra=-72,rf=-8,L=36,N=6,R=.85,nod=32), k(34,la=-45,lf=4,ra=-74,rf=-15,L=33,w=.2), k(38,src=(PUSH,20),la=-58,lf=-12,ra=-70,rf=-2,L=41,R=.82,nod=30,C=52), k(43,src=(PRESS,24),la=-172,lf=-190,ra=-166,rf=-178,C=-24,H=12,L=34,N=0,R=.82,nod=-14,l='hook',r='hook',w=0),
        k(46,src=(PUSH,34),e='in',la=-22,lf=-26,ra=-28,rf=-32,C=54,H=46,L=46,R=.90,F=27,B=31,fw=9,nod=-12,l='open',r='open',w=1.2), k(50,src=(PUSH,38),e='lin',L=49), k(60,src=(PUSH,60),e='out',L=46,nod=-18,w=.3), home(86)], {}),
    # He leans away from it. The arm lies along the deck behind him, and then it is two metres on the other side.
    'rem.mutantPunch': ([k(0,src=(PUNCH,3)), k(8,src=(PUNCH,9),la=-120,lf=-128,C=14,H=26,L=-4,R=.97,F=15,B=18,nod=4,ra=-60,rf=40,r='fist',w=.1), k(16,src=(PUNCH,16),la=-142,lf=-130,C=-34,H=8,L=-30,R=.965,F=24,B=14,nod=10,ra=10,rf=20,w=.05), k(25,src=(PUNCH,18),la=-148,lf=-134,C=-46,H=0,L=-38,R=.95,nod=-12,F=27,B=13,w=0), k(28,C=-50,L=-41),
        k(30,src=(SWIPE,38),e='in',claw=(1.95,1.20),C=92,H=72,L=40,R=.975,F=25,B=31,fw=8,nod=-2,ra=-166,rf=-186,r='open',w=1.3), k(34,src=(SWIPE,38.8),e='lin',la=6,lf=2,L=42), k(37,src=(SWIPE,41),e='lin',L=28,la=-6,lf=-12), k(46,src=(SWIPE,46),e='out',la=-24,lf=-28,ra=-96,rf=-84,L=40,R=.88,F=24,B=28,fw=5,C=70,nod=-16,w=.3), home(70)], dict(limbs={0:LEFT})),
    # On all fours, and gone upwards. Over the man's head he opens, and comes down with both hands first.
    'rem.shadowLeap': ([k(0,src=(LEAP,6)), k(7,src=(LEAP,11),L=20,R=.76,F=15,B=19,la=-50,lf=-58,ra=-92,rf=-80,C=34,H=34,nod=-26,w=.1), k(12,src=(LEAP,13),L=26,R=.75,la=-36,lf=-38,nod=-32,w=0), k(16,src=(LEAP,19),e='in',p=0,g='body',la=70,lf=76,ra=62,rf=70,L=2,C=30,H=24,nod=-24,w=-.9), k(22,src=(LEAP,24),la=96,lf=112,ra=88,rf=106,L=-10,nod=-8,w=-.5),
        k(30,src=(LEAP,31),la=116,lf=142,ra=108,rf=136,L=-22,N=8,nod=30,l='hook',r='hook',w=0), k(36,src=(LEAP,38),la=122,lf=150,ra=114,rf=144,L=-20,nod=34,w=.5), k(42,src=(LEAP,50),e='in',p=1,g='foot',la=-12,lf=-26,ra=-26,rf=-36,L=18,N=0,R=.80,F=23,B=26,fw=13,C=64,H=54,nod=4,l='open',r='open',w=-1.1), k(48,src=(LEAP,54),e='lin',L=23,R=.78,la=-12,lf=-16),
        k(60,src=(LEAP,64),e='out',L=27,nod=-26,la=-20,lf=-20,ra=-80,rf=-46,w=.2), home(88)], dict(limbs={0:LEFT})),
}
CLIPS = {name:steady(drawn(name,keys,'arise',**more)) for name,(keys,more) in LINES.items()}


def other(**lines):
    """The same lines with other values on some of them: other(f37=dict(la=-50)). The claw of this phase is a hand longer, and low down it would go through the deck."""
    lines = {int(f[1:]):more for f,more in lines.items()}
    return lambda keys: [(frame,{**fields,**lines.get(frame,{})}) for frame,fields in keys]


CHANGES = {
    'rem.clawRend': other(f32=dict(la=-30,lf=-34),f37=dict(la=-50,lf=-38)),
    'rem.quadFlurry': other(f62=dict(la=-10,lf=-48)),
    'rem.chokeHold': other(f66=dict(la=-8,lf=-34),f70=dict(la=-12,lf=-38)),
    'rem.spiderSweep': other(f32=dict(la=-124,lf=-172),f37=dict(la=-124,lf=-170),f54=dict(la=-130,lf=-176)),
    'rem.flyingKnee': other(f33=dict(la=-12,lf=-34)),
    'rem.backflipUpper': other(f25=dict(la=-14,lf=-36)),
    'rem.phantomStep': other(f6=dict(la=-72,lf=-38),f28=dict(la=-62,lf=-28)),
}
CLIPS.update({name:steady(clip) for name,clip in again('arise',corrupted_rem_p1.LINES,CHANGES).items()})
