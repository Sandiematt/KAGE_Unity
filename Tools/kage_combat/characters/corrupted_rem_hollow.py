"""Corrupted Rem, phase III, Full Hollow Singularity (33 to 0 %): he hangs over the deck. There is weight in the blow and none in the body: his feet are loose under him, a blow pulls them along
behind it, and whatever he has done he comes to rest as if somebody had let go of him. One line for each moment that counts (corrupted_rem_lines.py), from the takes that
corrupted_rem_contract.py names. HIGH: how far he hangs over the deck in a blow, mm."""
from characters.corrupted_rem_lines import AXE, D, GS, MAGIC, S, SPELL, SS, T, drawn, home, k
from characters.corrupted_rem_contract import M
from characters.corrupted_rem_timing import TIMING
from characters.corrupted_rem_family import DEAD, FOOT, PALM

POWER, ROAR, REND, FLOAT, LEAP, POUNCE = GS+'power up', S+'Mutant Roaring', GS+'slash (2)', D+'Floating', GS+'jump attack', S+'Mutant Jump Attack'
STRING, WHEEL, SWIPE, SKY, STOMP, THRUST = AXE+'melee combo attack ver. 2', 'Capoeira/chapa giratoria 2', 'Bosses/Mutant Swiping', SS+'casting', D+'Stomp', 'Agile/Thrust Slash'
VOID, KNEE, CAST, RING, DRAW, POINT, KICK = MAGIC+'2H Magic Area Attack 02', T+'Illegal Knee', GS+'casting', SPELL+'1H Magic Attack 02', T+'Withdrawing Sword', D+'Pointing', 'akari:Flying Kick'
HIGH = 6
# His legs: hanging, pulled along behind a blow, drawn up under him, down on one knee, and the take's own.
HANG = dict(lt=-68,ls=-98,lb=-84,rt=-96,rs=-124,rb=-112)
ASIDE = dict(lt=-54,ls=-92,lb=-78,rt=-110,rs=-142,rb=-128)          # as HANG, for when he is seen from the side, where one leg would hide the other
DRAG = dict(lt=-92,ls=-128,lb=-112,rt=-124,rs=-156,rb=-146)
TUCK = dict(lt=-22,ls=-118,lb=-80,rt=-58,rs=-146,rb=-130)
KNEEL = dict(lt=-10,ls=-92,lb=-36,rt=-98,rs=-176,rb=-150)          # one foot before him, the other knee on the deck
OWN = dict.fromkeys(('lt','ls','lb','rt','rs','rb'))
LOOSE = dict(la=-116,lf=-96,l='loose')


def clip(name, keys, **more):
    return drawn('rem.p3.'+name,keys,'hollow',**more)


CLIPS = {
    # The three go out. He puts both hands to his face, and the one who takes them away again is not he.
    'rem.t3.hollow': drawn('rem.t3.hollow',[k(0,src=(POWER,1)), k(9,src=(POWER,9),ra=-70,rf=-30,b=-50,h='right',**LOOSE,L=12,C=44,nod=12,w=.2), k(14,src=(POWER,13),e='in',ra=-46,rf=-20,b=-36,la=-170,lf=-196,l='claw',L=-14,nod=-16,C=52,w=1.2), k(24,src=(POWER,28),ra=-92,rf=-78,b=-80,la=-84,lf=-70,L=20,nod=26,F=15,B=17,R=.965,w=.1),
        k(36,src=(POWER,45),ra=-195,rf=46,b=-128,palm=(.34,1.50),l='claw',L=8,nod=10,C=40,H=44,w=.2), k(46,hold=True), k(54,src=(POWER,49),e='out',ra=-205,rf=30,L=32,nod=30,R=.935,F=18,B=21,w=.05), k(58,src=(ROAR,33),e='in',ra=-136,rf=-150,b=-158,la=34,lf=66,l='claw',L=16,nod=-26,C=50,H=50,F=19,B=22,R=.985,w=1.3),
        k(62,src=(ROAR,37),e='out',L=10,nod=-32,la=40,lf=74,w=1.1), k(75,hold=True,w=.8), home(84)],stance='hollow',start='siphon',enter=True),
    # All of it in one arc from behind his back to the deck, and the deck carries it on.
    'rem.p3.riftRend': clip('riftRend',[k(0,src=(REND,8)), k(8,src=(REND,15),ra=168,rf=140,b=172,h='right',la=-30,lf=6,l='claw',C=66,H=48,L=2,**HANG,up=HIGH,w=.3), k(15,src=(REND,18),e='out',ra=174,rf=150,b=184,C=74,L=-2,up=HIGH+2,w=.1), k(20,src=(REND,23.5),e='in',tip=(1.86,1.66,14),la=-150,lf=-164,H=14,C=4,L=12,**DRAG,up=HIGH,w=1.5),
        k(23,src=(REND,25.5),e='lin',tip=(1.94,1.24,-2),H=2,C=-14,L=17), k(27,src=(REND,28),e='lin',ra=-40,rf=-30,b=-32,H=-16,C=-44,L=18,up=HIGH-3,w=1.1), k(33,src=(REND,30),e='out',ra=-66,rf=-84,b=-58,C=-52,L=14,**ASIDE,w=.4), k(37,hold=True), home(52)]),
    # Three places at once, or nearly. From the left the sword, from the right the foot, and from above all he has.
    'rem.p3.phantomPredation': clip('phantomPredation',[k(0,src=(LEAP,1)), k(5,src=(LEAP,4),ra=-60,rf=-10,b=20,h='right',**LOOSE,L=8,C=20,H=0,**ASIDE,up=HIGH,w=.6), k(9,src=(LEAP,5),L=16,C=10,ra=-40,rf=20,b=50,w=.9), k(12,cut=True,src=(LEAP,26.5),ra=166,rf=112,b=150,la=-20,lf=20,C=64,H=42,L=-6,up=HIGH+4,w=.42), k(15,src=(LEAP,28),e='out',b=158,C=68,L=-8,w=.1),
        k(18,src=(LEAP,32),e='in',tip=(1.84,1.42,6),**DEAD,H=-20,C=-10,L=12,**DRAG,up=HIGH,w=1.5), k(20,src=(LEAP,33),e='lin',tip=(1.94,1.16,-5),H=-32,C=-26,L=14), k(24,src=(LEAP,35.5),e='out',ra=-56,rf=-90,b=-52,C=-50,H=-50,L=8,w=.8), k(28,hold=True),
        k(30,cut=True,src=(KICK,5),p=0,ra=-150,rf=-60,b=150,la=0,lf=50,l='fist',H=70,C=30,L=2,**{**OWN,'lt':34,'ls':-98,'rt':-110,'rs':-136},up=HIGH+3,w=.34), k(33,src=(KICK,7),e='out',L=-4,lt=40,ls=-104), k(36,src=(KICK,10.5),e='in',H=90,C=58,L=12,lt=9,ls=7,lb=60,rt=-112,rs=-158,rb=-150,la=-20,lf=10,ra=-160,rf=-130,up=HIGH+2,w=1.4), k(38,src=(KICK,13),e='lin',H=97,C=64,lt=10,ls=8),
        k(43,src=(KICK,19),e='out',lt=-30,ls=-60,L=6,w=.6), k(46,hold=True), k(49,cut=True,src=(POUNCE,28),g='body',air=1,up=0,ra=122,rf=140,b=156,h='both',hd=-6,H=-8,C=0,L=-8,K=2,**{**OWN,'lt':-34,'ls':-104,'lb':-70,'rt':-122,'rs':-176,'rb':-166},nod=8,w=.77), k(56,src=(POUNCE,38),e='out',ra=128,rf=152,b=170,L=-14,w=.42),
        k(60,src=(POUNCE,45.5),e='in',g='foot',air=0,tip=(1.56,.96,-10),**KNEEL,L=4,nod=4,w=1.02,sh=(.16,1.02)), k(63,src=(POUNCE,48.5),e='lin',tip=(1.62,.48,-22),L=4,nod=0,sh=(.28,.90)), k(68,src=(POUNCE,52),e='out',tip=(1.42,.08,-33),L=-16,sh=(.34,.82),w=.1), k(84,hold=True), home(106)],limbs={1:FOOT}),
    # Everything he knows, without a breath between. Four can be answered.
    'rem.p3.zeroPointFlurry': clip('zeroPointFlurry',[k(0,src=(STRING,10)), k(6,src=(STRING,17),ra=170,rf=150,b=150,**DEAD,H=50,C=62,L=-2,**HANG,up=HIGH,w=.4), k(10,e='out',src=(STRING,21),b=158,C=68,w=.2), k(14,src=(STRING,27),e='in',tip=(1.82,1.40,8),H=6,C=-12,L=14,**DRAG,w=1.3), k(16,src=(STRING,28.5),e='lin',tip=(1.92,1.18,-4),H=-6,C=-24,L=17),
        k(21,src=(WHEEL,40),ra=-130,rf=-150,b=-176,la=-20,lf=20,H=100,C=66,K=2,L=4,**OWN,up=HIGH-1,w=.8), k(25,src=(WHEEL,49),e='lin',H=166,C=212,K=180,la=-150,lf=-170,L=20,w=1.1), k(28,src=(WHEEL,54),e='lin',H=235,C=276,K=362,L=34,rt=17,rs=15,rb=72,w=1.3), k(30,src=(WHEEL,56),e='lin',H=244,C=268,K=362,rt=20,rs=18),
        k(32,src=(WHEEL,59),e='lin',H=272,C=276,L=26,rt=-2,rs=-22,rb=40,w=1.1), k(36,src=(STRING,69),e='out',H=322,C=300,K=362,rt=-130,rs=-156,rb=-150,L=12,ra=-190,rf=-210,b=164,w=.7), k(40,src=(STRING,72),H=366,C=386,K=362,ra=-196,rf=-236,b=146,la=-60,lf=-20,L=8,**ASIDE,up=HIGH-2,w=.2), k(44,src=(STRING,80),e='in',tip=(1.78,.52,-377),H=330,C=336,**LOOSE,**KNEEL,L=-4,up=1.5,w=1.3,sh=(.26,.92)), k(46,src=(STRING,82),e='lin',tip=(1.88,.28,-380),L=-6,C=326,sh=(.32,.84)), k(50,src=(STRING,85),e='out',ra=-416,rf=-440,b=-392,C=318,w=.6),
        k(53,cut=True,src=(STRING,40),ra=-74,rf=-140,b=-14,y=-172,r=1,**DEAD,H=10,C=-44,K=2,L=10,**ASIDE,up=HIGH+2,w=.34), k(58,src=(STRING,38),e='out',C=-50,L=14,w=.1), k(62,src=(STRING,30),e='in',tip=(1.86,1.24,4),y=-24,r=.1,C=-38,H=-20,L=27,**DRAG,up=HIGH,w=1.5), k(64,src=(STRING,29),e='lin',tip=(1.94,1.22,2),y=0,r=0,C=-34,L=31),
        k(69,src=(SWIPE,24),ra=-20,rf=10,b=10,la=-168,lf=-184,l='claw',C=-14,H=10,L=6,**ASIDE,w=.5), k(76,src=(SWIPE,32),e='out',ra=-54,rf=-20,b=-24,la=-190,lf=-206,C=-34,L=2,up=HIGH+3,w=.1), k(82,src=(SWIPE,38.5),e='in',ra=-144,rf=-156,b=-170,claw=(1.60,1.18),C=60,H=50,L=22,**DRAG,up=HIGH-1,w=1.5),
        k(85,src=(SWIPE,41),e='lin',claw=(1.60,1.05),C=76,L=26), k(92,src=(SWIPE,46),e='out',la=-62,lf=-96,C=82,L=26,**HANG,up=HIGH-3,w=.5), k(106,hold=True), home(126)],limbs={1:FOOT,4:PALM}),
    # Up, without a sound. And then only the hand comes down, and brings him with it.
    'rem.p3.corruptionCrush': clip('corruptionCrush',[k(0,src=(FLOAT,1)), k(6,src=(FLOAT,10),ra=-104,rf=-92,b=-92,h='right',la=-60,lf=-40,l='claw',L=12,nod=10,**TUCK,up=3,w=.1), k(11,src=(FLOAT,20),e='in',la=-20,lf=40,L=-4,nod=-4,**DRAG,up=HIGH,air=1,w=.77), k(20,src=(SKY,24),ra=-118,rf=-102,b=-108,la=70,lf=86,L=-12,C=40,H=30,**HANG,w=.26),
        k(28,src=(SKY,36),la=100,lf=112,L=-20,C=28,nod=6,w=.1), k(32,src=(SKY,40),e='out',la=116,lf=146,L=-26,C=8,**TUCK,w=.2), k(36,src=(CAST,71.5),e='in',up=0,g='body',air=0,ra=-188,rf=-206,b=-214,palm=(.84,.20),sh=(.46,.66),C=34,H=14,L=16,nod=4,**OWN,w=1.1,ln=38), k(38.5,src=(CAST,74),e='lin',palm=(.88,.08),sh=(.50,.60),L=18,C=38), k(45,src=(CAST,76),e='out',L=16,nod=14,w=.1), k(58,hold=True), home(74)],limbs={0:PALM}),
    # What is drawn of it begins where the blow before began (SPLICES), and is gone again.
    'rem.p3.hollowRewind': clip('hollowRewind',[k(0,src=(REND,15),ra=168,rf=140,b=172,h='right',la=-30,lf=6,l='claw',C=66,H=48,L=2,**HANG,up=HIGH,w=.26), k(4,src=(THRUST,9),e='lin',ra=170,rf=58,b=40,la=-14,lf=7,l='open',C=64,H=45,w=.15), k(6,src=(THRUST,11),e='out',ra=-176,rf=14,b=4,la=6,lf=8,l='open',C=62,H=44,L=2,w=.1), k(9,src=(THRUST,15),e='out',C=68,L=6,up=HIGH+1,w=.1),
        k(14,src=(THRUST,24),e='in',tip=(2.06,1.26,1),la=-142,lf=-154,l='claw',H=-50,C=-42,L=36,**DRAG,up=HIGH,w=1.8), k(16.5,src=(THRUST,28),e='lin',tip=(2.14,1.20,0),H=-60,C=-56,L=46), k(23,src=(THRUST,32),e='out',L=30,C=-44,ra=-20,rf=-8,b=-8,**ASIDE,w=.7), k(32,hold=True), home(50)],move=M('',50,[(14,18,'Mid',11,'Blade',2.05,1.20)]),enter=False),
    'rem.p3.voidShove': clip('voidShove',[k(0,src=(VOID,9)), k(4,src=(VOID,22),e='out',ra=-130,rf=-40,b=-60,h='right',palm=(.30,1.16),l='claw',L=22,ln=-16,C=40,H=40,nod=8,**TUCK,up=4,w=.1), k(8,src=(KNEE,15),ra=-150,rf=-110,b=-140,palm=(.36,1.28),L=20,ln=-22,C=26,H=14,w=.1), k(12,src=(KNEE,20),e='in',ra=-160,rf=-140,b=-166,la=-130,lf=-120,rt=-9,rs=-120,rb=-70,lt=-104,ls=-120,lb=-110,L=20,C=26,H=-4,up=HIGH,nod=0,w=1.4),
        k(14.5,src=(KNEE,22),e='lin',rt=-6,rs=-124,L=19), k(21,src=(KNEE,30),e='out',**ASIDE,L=20,C=36,H=20,w=.4), home(38)],limbs={0:'knee'}),
    # He calls them one after another, in the voice he has left. Raikon's sword to the sky, Akari's hand, Takashi's silence.
    'rem.p3.chorus': clip('chorus',[k(0,src=(CAST,1)), k(6,src=(CAST,8),ra=-90,rf=-70,b=-76,h='right',**LOOSE,L=10,nod=14,w=.1), k(19,src=(CAST,20),ra=70,rf=94,b=92,h='both',hd=-6,L=-6,C=34,H=34,nod=-8,**HANG,up=HIGH+2,w=.5), k(44,hold=True,w=.3), k(50,src=(CAST,56),ra=86,rf=130,b=152,L=-12,nod=-2,w=.1),
        k(54,src=(CAST,69),e='in',tip=(1.40,.44,-26),L=-10,C=4,H=10,nod=4,**DRAG,up=3,w=1.02,ln=42), k(58,src=(CAST,71),e='out',tip=(1.34,.26,-32),L=-14,w=.26,ln=54), k(64,hold=True), k(73,src=(RING,5),ra=-128,rf=-112,b=-52,y=-180,h='right',l='open',palm=(.44,1.36),C=54,H=46,L=-6,nod=-4,**HANG,up=HIGH+2,w=.3), k(78,src=(RING,12),palm=(.04,1.48),C=16,L=-8,w=.1),
        k(84,src=(RING,20),e='in',la=6,lf=12,C=76,L=2,nod=0,w=.9), k(90,src=(RING,15),la=-110,lf=-70,C=34,L=10,nod=6,w=.3), k(96,src=(RING,22),e='in',la=6,lf=42,C=74,L=-4,nod=-4,w=.9), k(101,src=(RING,12),la=84,lf=140,C=32,L=-8,w=.3), k(106,src=(RING,21),e='in',la=2,lf=4,C=82,L=6,nod=2,w=1.1), k(110,hold=True),
        k(117,src=(DRAW,8),fist=(.50,1.06),b=52,la=-60,lf=-20,C=44,H=46,L=0,w=.3), k(124,src=(DRAW,12),fist=(.22,1.15),h='both',hd=10,b=-16,l='fist',L=12,C=60,nod=8,**TUCK,up=HIGH-1,w=0.), k(135,hold=True), k(140,src=(DRAW,19),e='in',h='right',hd=3.9,tip=(1.98,1.30,6),y=-30,la=-140,lf=-152,l='loose',L=34,C=-20,H=20,nod=0,**DRAG,up=HIGH,w=1.6),
        k(142.5,src=(DRAW,21),e='lin',tip=(2.04,1.46,10),y=0,C=-19,L=37), k(151,src=(DRAW,24),e='out',ra=22,rf=44,b=50,C=14,H=36,L=6,**HANG,w=.5), k(160,src=(POINT,24),ra=-120,rf=-100,b=-100,la=-60,lf=40,l='point',L=0,C=44,H=46,w=.2), k(168,src=(POINT,34),e='in',la=4,lf=6,C=66,L=2,w=.5), k(171,hold=True)]),
    # And then his own: both hands, once round, and down with all there is.
    'rem.p3.clash': clip('clash',[k(0,src=(LEAP,2)), k(8,src=(LEAP,6),ra=-130,rf=-110,b=-150,h='both',hd=-6,H=-44,C=-50,K=2,L=10,lt=-34,ls=-104,lb=-76,rt=-112,rs=-170,rb=-158,up=2,w=.1), k(14,src=(LEAP,13),e='in',ra=-160,rf=-180,b=-196,H=-140,C=-134,K=-178,L=6,**DRAG,g='body',air=1,up=0,w=1.1), k(20,src=(LEAP,18.5),e='lin',ra=-222,rf=-262,b=-242,H=-218,C=-228,K=-178,**{**OWN,'lb':-110,'rb':-120},L=0), k(27,src=(LEAP,25),e='lin',ra=-266,rf=-284,b=-236,H=-304,C=-284,K=-358,L=-8,w=.6),
        k(32,src=(LEAP,28.5),e='out',ra=-232,rf=-218,b=-196,H=-352,C=-350,K=-358,L=-14,w=.1), k(36,src=(LEAP,32.5),e='in',g='foot',air=0,p=.6,lb=None,rb=None,F=27,B=30,R=.95,tip=(1.66,.96,-368),H=-380,C=-366,L=20,w=1.1), k(39,src=(LEAP,34),e='lin',p=1,tip=(1.72,.70,-376),H=-372,C=-372,L=25), k(45,src=(LEAP,34.5),e='out',tip=(1.56,.10,-391),L=27,w=.1), k(50,hold=True), home(64,round=-1)]),
}
# The renderer spreads the drawings of hollowRewind by these frames: only what is drawn of it, from frame 16 on.
TIMING['moves']['rem.p3.hollowRewind'] = [50,[[14,18]]]
# Not drawn twice: what runs backwards is cut from the clip before (SpriteSplices.ActFour.cs). (clip, its exposures in their order, each one picture), and then all of the clip itself.
# After a Corruption Crush it is the crush that runs backwards, and his own clip comes in at its exposure 2: 'rem.p3.hollowRewind.crush'.
BACKWARDS = {'rem.p3.hollowRewind':('rem.p3.riftRend',(14,13,12,11,10,9,7,5)), 'rem.p3.hollowRewind.crush':('rem.p3.corruptionCrush',(22,19,18,17,16,15,13,11))}
