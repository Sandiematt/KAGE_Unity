"""Takashi inside his Susanoo, 66 to 33 %. His own sword sleeps in its scabbard, and he moves as if the giant's arms were hung on his own: slowly into a blow, and then with the weight of all of it.
The giant is not drawn here. One line for each moment that counts (takashi_lines.py), from the takes that takashi_contract.py names."""
from characters.takashi_lines import D, IDLE, S, T, drawn, hand, home, k

ROAR, FLEX, SWING, PUNCH, LEAP, CAST = (S+n for n in ('Mutant Roaring','Mutant Flexing Muscles','Heavy Weapon Swing','Mutant Punch','Mutant Jump Attack','Wide Arm Spell Casting'))
CHOKE, ELBOW, SWIPE = T+'Superhuman Choke Lift', T+'Illegal Elbow Punch', 'Bosses/Mutant Swiping'
FISTS, OPEN = dict(l='fist',rr='fist'), dict(l='open',rr='open')
WIDE = dict(F=31,B=35,R=.97)


def left(x, z, **more):
    return hand(x,z,side='l',**more)


def clip(name, keys, **more):
    return drawn('takashi.'+name,keys,'susanoo',**more)


def back(t):
    return home(t,stance='susanoo')


CLIPS = {
    # He folds over what is in him, and it throws him open.
    'takashi.awakening': clip('awakening',[k(0,src=(IDLE,1)), k(20,src=(ROAR,18),**FISTS,**hand(.40,1.12),**left(.46,1.20),F=15,B=18,R=.955,L=24,C=40,nod=34,w=.15), k(28,src=(ROAR,20),e='out',**hand(.34,1.05),**left(.42,1.12),L=29,nod=42,R=.93), k(56,hold=True),
        k(62,src=(ROAR,39),e='in',ra=152,rf=122,la=24,lf=46,**OPEN,**WIDE,L=-18,C=62,nod=-22,w=1.9), k(70,src=(ROAR,42),e='out',ra=148,rf=116,la=30,lf=54,L=-22,nod=-28), k(100,hold=True), k(113,src=(ROAR,64),ra=-140,rf=-30,la=-54,lf=-10,**FISTS,F=28,B=32,R=.97,L=4,C=46,nod=8,w=.6), back(146)]),
    # Both fists in against his breast, and out.
    'takashi.sovereignPressure': clip('sovereignPressure',[k(0,src=(IDLE,1)), k(10,src=(FLEX,46),ra=168,rf=140,la=8,lf=36,F=27,B=31,R=.975,L=-8,C=54,l='fist'), k(20,src=(FLEX,56),**hand(.34,1.36),**left(.44,1.32),F=22,B=26,R=.945,L=12,C=44,nod=18,w=.3), k(28,src=(FLEX,58),e='out',L=17,nod=24,R=.93), k(34,src=(FLEX,70),e='in',ra=-160,rf=-122,la=-20,lf=-50,**WIDE,L=-12,C=56,nod=-10,w=1.7),
        k(38,src=(FLEX,74),e='out',L=-15,nod=-15), k(66,hold=True), back(86)]),
    # Both hands on a weapon that is not in them. It goes back, it gathers, and it comes round with him behind it.
    'takashi.tsunami': clip('tsunami',[k(0,src=(IDLE,1)), k(8,src=(SWING,44),**FISTS,ra=-160,rf=-140,la=-120,lf=-140,F=26,B=30,R=.97,L=-4,C=60,w=.5), k(28,src=(SWING,55),ra=162,rf=172,la=80,lf=150,F=27,B=34,R=.95,L=-16,C=68,H=58,nod=-2,w=.3), k(44,hold=True), k(48,src=(SWING,57),e='out',ra=156,rf=162,L=-20,R=.94),
        k(54,src=(SWING,74),e='in',ra=16,rf=2,la=0,lf=-4,F=34,B=36,R=.975,L=6,C=28,H=44,nod=0,w=1.9), k(62,src=(SWING,85),e='lin',ra=-30,rf=-60,la=-60,lf=-100,L=4,C=12,H=42), k(70,src=(SWING,89),e='out',ra=-46,rf=-84,la=-80,lf=-130,L=-6,C=14,nod=10,w=.8), k(104,hold=True), back(125)]),
    # His own fist. He leaves it standing there, and the other one comes after it.
    'takashi.titanGauntlet': clip('titanGauntlet',[k(0,src=(IDLE,1)), k(9,src=(PUNCH,5),**FISTS,ra=-166,rf=-10,la=0,lf=30,F=25,B=31,R=.965,L=-4,C=62,w=.4), k(13,src=(PUNCH,6),e='out',ra=-160,rf=-4,L=-6,C=66), k(18,src=(PUNCH,9),e='in',**hand(.68,1.26),la=-130,lf=-60,F=31,B=35,R=.985,C=8,H=44,L=8,w=1.3), k(20.5,src=(PUNCH,10),e='lin',**hand(.69,1.22),C=2,L=10),
        k(27,src=(PUNCH,11),e='out',ra=4,rf=2,C=4,w=.8), k(35,src=(PUNCH,10.5),ra=-14,rf=18,C=14,L=6), k(40,src=(PUNCH,10),e='in',ra=6,rf=4,C=-4,L=13,F=35,B=38,R=.985,w=1.8), k(88,hold=True), back(108)],limbs={0:('RightHand',.6)},kind='palm'),
    # Up, with both arms over his head, and down on both hands. What he holds goes into the deck before him.
    'takashi.heavenSplitter': clip('heavenSplitter',[k(0,src=(IDLE,1)), k(12,src=(LEAP,13),p=.5,**FISTS,ra=-150,rf=-130,la=-130,lf=-120,F=22,B=24,R=.90,L=14,C=36,H=40,w=.2), k(18,src=(LEAP,18),e='in',p=0,g='body',air=1,ra=40,rf=70,la=36,lf=64,L=0,C=24,H=24,w=.6), k(38,src=(LEAP,31),e='out',ra=56,rf=80,la=48,lf=72,L=-12,nod=8,C=14,H=14,w=.9),
        k(46,src=(LEAP,36),ra=66,rf=92,la=58,lf=84,L=-16,nod=10), k(54,src=(LEAP,43),e='in',ra=50,rf=30,la=36,lf=18,L=4,w=1.7), k(60,src=(LEAP,51),e='lin',air=0,ra=-44,rf=-42,la=-30,lf=-36,L=6,nod=16,w=1.8), k(64,src=(LEAP,54),e='out',L=8,nod=22), k(112,hold=True,w=.5), k(124,src=(LEAP,82),p=.6,g='foot',ra=-110,rf=-30,la=-80,lf=-40,L=2,nod=2,C=38,H=42,F=22,B=25,R=.965,w=.5), back(138)],cancel=70),
    # Open to both sides, and then whatever is between his hands.
    'takashi.eclipseBeam': clip('eclipseBeam',[k(0,src=(IDLE,1)), k(9,src=(CAST,24),e='out',**OPEN,ra=158,rf=136,la=10,lf=26,F=28,B=32,R=.975,L=-12,C=58,nod=-6,w=.9), k(18,src=(CAST,28),ra=166,rf=144,la=6,lf=22,L=-15,w=.5), k(24,hold=True), k(34,src=(CAST,38),**hand(.44,1.02),**left(.58,1.52),L=2,C=46,nod=4,F=28,B=33,R=.955,w=-.5), k(50,hold=True), k(56,src=(CAST,36),e='out',**hand(.24,1.08),**left(.38,1.46),L=-6,C=56,nod=2,w=-.8),
        k(62,src=(CAST,33),e='in',**hand(.68,1.40),**left(.68,1.50),F=34,B=37,R=.985,L=9,C=24,H=46,nod=0,w=2.), k(66,src=(CAST,32),e='out',**hand(.66,1.40),**left(.66,1.50),L=7), k(80,hold=True), k(90,src=(CAST,48),ra=-50,rf=-26,la=-36,lf=-20,L=8,C=30,nod=12,F=27,B=30,R=.96,w=.6), back(136)]),
    # He takes hold of the air, lifts it, and throws it down. The great hand does what his does.
    'takashi.titanGrasp': clip('titanGrasp',[k(0,src=(IDLE,1)), k(12,src=(CHOKE,43),e='out',**OPEN,**hand(.64,1.56),la=-130,lf=-70,F=29,B=33,R=.98,L=2,C=18,w=.6), k(26,src=(CHOKE,46),**hand(.50,1.50),L=-5,C=30,R=.965), k(36,src=(CHOKE,51),e='in',**hand(.68,1.48),rr='open',la=-150,lf=-130,F=33,B=37,R=.985,L=10,C=4,H=42,w=1.5), k(41,src=(CHOKE,52),rr='fist',l='fist',**hand(.62,1.48),L=7), k(48,src=(CHOKE,56),ra=-16,rf=36,L=6,C=14,F=29,B=34,R=.95,w=.5), k(54,hold=True),
        k(68,src=(CHOKE,88),ra=14,rf=56,la=-140,lf=-130,L=-13,C=22,nod=-16,F=28,B=31,R=.985,w=.6), k(88,hold=True), k(92,src=(CHOKE,96),e='out',ra=20,rf=66,L=-17,nod=-18), k(100,src=(CHOKE,118),e='in',ra=-34,rf=-44,la=-160,lf=-150,L=15,C=10,nod=18,F=34,B=36,R=.965,w=1.8), k(114,hold=True), back(137)]),
    # An elbow, and behind the elbow the other one.
    'takashi.colossalTrap': clip('colossalTrap',[k(0,src=(IDLE,1)), k(9,src=(ELBOW,13),**FISTS,ra=-160,rf=-10,la=-10,lf=50,F=24,B=29,R=.965,L=-5,C=62,w=.4), k(17,src=(ELBOW,19),e='in',ra=4,rf=166,la=-110,lf=-90,F=31,B=34,R=.985,C=-10,H=42,L=7,w=1.2), k(19,src=(ELBOW,21),e='lin',ra=12,rf=170,C=-26,L=9), k(26,src=(ELBOW,24),e='out',ra=6,rf=160,C=-20,L=8,w=.7),
        k(34,src=(ELBOW,27),ra=-20,rf=120,C=0,L=3), k(38,src=(ELBOW,24),e='in',**hand(.69,1.46),C=-4,L=13,F=35,B=38,R=.985,w=1.8), k(56,hold=True), k(82,src=(ELBOW,39),ra=-110,rf=-10,la=-90,lf=-40,C=32,L=0,F=27,B=30,R=.98,w=.9), back(106)],limbs={0:('RightForeArm',0.)},kind='palm'),
    # The far hand across, and the near one back.
    'takashi.titanSwipe': clip('titanSwipe',[k(0,src=(IDLE,1)), k(16,src=(SWIPE,20),**OPEN,la=66,lf=92,ra=-120,rf=-60,F=27,B=32,R=.97,L=-8,C=20,H=46,w=.4), k(25,src=(SWIPE,24),e='out',la=74,lf=102,L=-12,C=14), k(32,src=(SWIPE,38),e='in',la=0,lf=-10,ra=-140,rf=-90,F=33,B=36,R=.975,L=9,C=60,H=50,w=1.7), k(38,src=(SWIPE,41),e='out',la=-34,lf=-56,L=12,C=66),
        k(49,src=(SWIPE,46),ra=150,rf=112,la=-70,lf=-90,L=-4,C=66,w=.5), k(53,src=(SWIPE,49),e='out',ra=154,rf=118,L=-8), k(58,src=(SWIPE,57),e='in',ra=8,rf=-4,la=-120,lf=-130,F=35,B=37,R=.975,L=10,C=14,H=42,w=1.8), k(66,src=(SWIPE,62),e='out',ra=-36,rf=-62,C=2,L=14,nod=10,w=.8), k(80,hold=True), back(102)]),
}
# Not drawn twice: the elbow of Iron Collarbone and the second blow of Titan Gauntlet, cut together by the game (SpriteSplices.cs).
del CLIPS['takashi.colossalTrap']
SPLICES = {'takashi.colossalTrap':([('takashi.collarbone',0,4),*[('takashi.collarbone',5,5)]*4,('takashi.titanGauntlet',16,54)],[3])}
