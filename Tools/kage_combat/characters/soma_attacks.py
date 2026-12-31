"""Soma's blows, from takes of the Combat Library: the draw over the shoulder and the cuts of the Great Sword Pack. These are the lie and the
true cut beside it, the signature of each phase and the phase change. The others are in soma_one.py and soma_two.py. The moves are in docs/act3-sprite-moves/soma.md."""
from characters.soma import DRAW1, DRAW2, GREAT, SAYA, TWO
from characters.soma_keys import STILL, drawn, k

CAST = 'Great Sword Pack/spell cast'
POWER, SLASH, STRING = GREAT+'power up', GREAT+'slash', GREAT+'slash (2)'
OVER, AHEAD = TWO['blade'], TWO['off_blade']


def planted(front, back, reach):
    return dict(front=front, back=back, reach=reach, flat=True)


def limbs(ra, rf, la, lf, weight=.95):
    return dict(RightArm=(ra,weight), RightForeArm=(rf,weight), LeftArm=(la,weight), LeftForeArm=(lf,weight))


CLIPS = {
    # Nothing: the lie. The shoulder drops, the hand is on the grip. His feet have not parted, and nothing else on him moves.
    'soma.nothing': drawn([k(0,src=(DRAW1,1)), k(5,src=(DRAW1,9),ra=96,rf=146,C=46,L=-6,r='grip'), k(9,src=(DRAW1,14),ra=112,rf=152,C=52,L=0), k(9), k(9), k(9), k(16,src=(DRAW1,8),ra=60,rf=100,C=47,L=-4,r='loose'), k(24,src=(DRAW1,1),ra=-97,rf=-90,C=43,L=-8)],
        STILL, kind='none', strikes=[2], cancel=6, settle=True, breathe=True, limb=('LeftHand',.6)),
    # Plumb Line: the truth. The same hand, and with it his feet come apart. Then straight down through whoever is still there.
    'soma.plumbLine': dict(source=[(0,DRAW1,1),(5,DRAW1,9),(9,DRAW1,14),(13,DRAW1,16),(16,DRAW2,6),(18,DRAW2,9),(21,SLASH,19),(23,SLASH,22),(26,SLASH,24),(44,SLASH,27),(58,DRAW2,2),(70,DRAW1,14),(82,DRAW1,1)], frames=[0,5,9,13,13,13,17,20,22,26,34,44,58,70,82],
        kind='slash', strikes=[7], cancel=12, settle=True, blade=[SAYA,SAYA,SAYA,SAYA,SAYA,SAYA,150,60,-14,-17,-17,-10,120,SAYA,SAYA], carry=['back']*6+['hand']*7+['back']*2, right=['loose','loose']+['grip']*12+['loose'], hands=['right']*7+['both']*5+['right']*3,
        stand=planted([3.5,4,10,20,22,22,22,24,24,24,24,23,14,6,3.5],[3.5,4,10,19,21,21,24,30,32,32,32,29,13,6,3.5],[.997,.997,.99,.97,.965,.965,.98,.985,.985,.985,.985,.985,.97,.99,.997]),
        stance_yaw=[50,50,48,44,44,44,40,34,34,34,34,36,42,48,50], chest_yaw=[43,46,50,50,50,50,40,26,22,22,22,26,36,42,43], bend=dict(Spine=[-8,-6,-4,-4,-4,-4,-2,10,18,19,19,14,0,-5,-8]), head_yaw=2,
        point=limbs([-97,20,96,112,112,112,116,60,-16,-20,-20,-16,96,112,-97],[-86,120,146,152,152,152,132,40,-14,-20,-20,-14,130,152,-86],[-86,-80,-70,-50,-48,-48,-10,30,-24,-28,-28,-24,-60,-80,-86],[-70,-60,-40,-10,-8,-8,20,40,-6,-10,-10,-8,-30,-50,-70]),
        wind=[.05,.05,.1,.15,.15,.15,.6,1.1,.9,.6,.3,.1,.1,.05,.05]),
    # The Held Breath, signature of One Cut. He stands with his hand on the grip until everything else has stopped. One foot, one level cut, the longest he has.
    'soma.heldBreath': dict(source=[(0,DRAW1,1),(5,DRAW1,9),(9,DRAW1,14),(20,DRAW1,16),(23,DRAW2,5),(26,STRING,48),(28,STRING,52),(30,STRING,55),(40,STRING,57),(62,DRAW2,2),(74,DRAW1,14),(86,DRAW1,1)], frames=[0,5,9,14,14,14,20,24,27,30,33,42,62,74,86], breathe=True,
        kind='slash', strikes=[8], cancel=12, settle=True, blade=[SAYA,SAYA,SAYA,SAYA,SAYA,SAYA,SAYA,-46,-4,0,1,2,120,SAYA,SAYA], weapon_yaw=[0,0,0,0,0,0,0,180,96,0,-10,-12,0,0,0], carry=['back']*7+['hand']*6+['back']*2, right=['loose','loose']+['grip']*12+['loose'], hands='right',
        stand=planted([3.5,3.5,3.5,3.5,3.5,3.5,16,23,27,28,28,26,15,6,3.5],[3.5,3.5,3.5,3.5,3.5,3.5,15,26,31,32,32,30,14,6,3.5],[.997,.997,.997,.997,.997,.997,.975,.99,.995,.995,.995,.99,.965,.99,.997]),
        stance_yaw=[50,50,50,50,50,50,46,30,24,22,22,24,42,48,50], chest_yaw=[43,46,52,54,54,54,56,48,4,-22,-24,-16,36,42,43], bend=dict(Spine=[-8,-6,-3,-2,-2,-2,2,6,-6,-15,-15,-12,-2,-5,-8]), nod=[0,0,0,0,0,0,0,0,-4,-8,-8,-6,0,0,0], head_yaw=2,
        point=limbs([-97,20,96,112,112,112,114,150,34,-6,-7,-7,96,112,-97],[-86,120,146,152,152,152,152,160,16,1,0,0,130,152,-86],[-86,-86,-86,-86,-86,-86,-70,-60,-130,-158,-160,-150,-70,-80,-86],[-70,-70,-70,-70,-70,-70,-40,-20,-150,-172,-174,-164,-40,-50,-70]),
        left=['loose']*8+['open']*4+['loose']*3, wind=[.05,.05,.05,.02,.02,.02,.1,.6,1.3,1.4,1.0,.4,.1,.05,.05]),

    # The Swallow Turns, signature of Two Breaths. Down on the place where he stands; the blade stops a hand over the deck, turns over, and goes back up the line it came by.
    'soma.swallow': dict(source=[(0,SLASH,3),(6,SLASH,12),(10,SLASH,15),(16,SLASH,16),(19,SLASH,20),(21,SLASH,23),(30,SLASH,25),(33,STRING,75),(36,STRING,80),(39,STRING,83),(48,STRING,88),(62,SLASH,1)], frames=[0,6,10,16,16,19,21,27,27,30,34,37,40,48,62], breathe=True, stance='two',
        kind='slash', strikes=[5,10], cancel=13, blade=[OVER,120,112,114,114,20,-24,-26,-26,-26,20,54,64,86,OVER], spin=[0,0,0,0,0,0,0,0,60,180,180,180,180,120,0], off_blade=[AHEAD,30,40,42,42,150,196,200,200,190,-8,-14,-10,0,AHEAD], hands='right',
        stand=planted([28,24,22,22,22,24,26,26,26,26,27,28,28,28,28],[25,22,20,20,20,31,34,34,34,32,28,25,25,25,25],[.93,.95,.96,.96,.96,.98,.985,.985,.985,.98,.96,.965,.97,.95,.93]),
        stance_yaw=[36,40,42,42,42,34,30,30,30,28,22,18,20,28,36], chest_yaw=[22,34,40,42,42,18,4,2,2,4,-14,-24,-18,4,22], bend=dict(Spine=[4,-2,-6,-7,-7,14,24,25,25,18,-4,-14,-14,-6,4]), head_yaw=2,
        point=limbs([122,120,112,112,112,40,-30,-34,-34,-34,10,40,52,96,122],[100,100,104,104,104,24,-26,-30,-30,-30,24,50,64,90,100],[-34,10,24,26,26,-110,-150,-154,-154,-140,-40,-30,-30,-32,-34],[2,30,44,46,46,-140,-176,-178,-178,-160,-6,-4,-2,0,2]),
        wind=[.5,.4,.3,.3,.3,1.2,1.1,.6,.4,.5,1.3,1.3,1.,.7,.5]),

    # The Empty Scabbard. The odachi is out; the scabbard comes off his back and goes along the deck at Kage's shins. The cord goes round his sleeves. And the hand that has
    # never touched the short sword takes it.
    'soma.emptyScabbard': dict(source=[(0,DRAW1,1),(5,DRAW1,14),(9,DRAW2,5),(14,POWER,13),(20,CAST,3),(25,CAST,9),(28,CAST,14),(40,POWER,30),(52,POWER,60),(64,POWER,80),(74,POWER,94)], frames=[0,5,10,14,20,20,25,28,34,42,50,58,64,74], breathe=True, stance='two',
        kind='none', strikes=[6], cancel=12, settle=True, limb=('LeftHand',.6), blade=[SAYA,SAYA,120,124,150,150,160,164,140,128,126,130,136,OVER], carry=['back','back']+['hand']*12, off_blade=[AHEAD]*11+[-20,20,AHEAD], off_carry=['back']*11+['hand']*3, hands='right',
        saya=['back']*3+['left']*4+['gone']*7, saya_aim=[252,252,252,236,196,196,-8,-4,0,0,0,0,0,0], tied=[0,0,0,0,0,0,0,0,.1,.9,1,1,1,1], left=['loose']*3+['fist']*4+['open','open','fist','fist','fist','fist','fist'],
        stand=planted([3.5,3.5,5,8,21,21,26,27,22,9,8,16,24,28],[3.5,3.5,5,8,27,27,35,35,25,8,8,15,22,25],[.997,.997,.995,.99,.98,.98,.985,.985,.93,.99,.992,.975,.95,.93]),
        stance_yaw=[50,50,50,50,60,60,30,28,40,50,50,42,38,36], chest_yaw=[43,46,44,46,74,76,0,-6,24,40,40,46,30,22], bend=dict(Spine=[-8,-6,-8,-6,14,15,24,24,8,-9,-10,0,4,4]), head_yaw=2,
        point=limbs([-97,112,120,124,140,142,160,162,134,122,120,120,121,122],[-86,152,110,104,150,150,168,170,130,104,102,100,100,100],[-86,-86,-80,-110,-150,-152,-30,-24,-60,10,20,-40,-30,-34],[-70,-60,20,-60,-164,-166,-24,-18,-30,120,130,-30,0,2]),
        wind=[.05,.05,.1,.1,.3,.3,1.2,1.,.4,.2,.2,.6,.6,.5]),
}
