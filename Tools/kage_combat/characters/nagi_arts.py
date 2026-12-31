"""Nagi's tolls, both signatures and the phase change, from takes of the Combat Library: the moves of docs/act3-sprite-moves/nagi.md that the design sheet shows. The rest is
stage 2 of SAN-345."""
from characters.nagi import AXE, MAGIC, SHORT

CAST = 'Pro Magic Pack/standing 1H cast spell 01'
PALM = MAGIC+'1H Magic Attack 01'
DOWN = MAGIC+'1H Magic Attack 02'
TURN = AXE+'melee attack 360 high'
PITCH = MAGIC+'Idle 04'
GROUND = MAGIC+'2H Magic Area Attack 01'


def limbs(ra, rf, la, lf, w=.96):
    return dict(RightArm=(ra,w),RightForeArm=(rf,w),LeftArm=(la,w),LeftForeArm=(lf,w))


STILL = dict(front=5,back=5,reach=.994,flat=True)
STEP = dict(front=[5,7,9,14,15,14,9,5],back=[5,6,8,12,13,12,8,5],reach=[.994,.99,.98,.965,.96,.97,.985,.994],flat=True)

CLIPS = {
    # Where the bell hangs, the ring goes. Overhead, at the breast, at the shins: the same stroke of the palm three times.
    'nagi.tollHigh': dict(source=CAST, frames=[1,8,12,20,24,30,42,60], kind='palm', strikes=[3], cancel=6, right='open', stand=STEP, loose=[1,.6,0,0,0,0,.6,1], swing=[-90,-90,-90,-72,-68,-78,-90,-90], stance_yaw=44, chest_yaw=[34,30,24,14,14,20,30,34], bend=dict(Spine=[-6,-8,-12,-4,-3,-4,-6,-6]),
        point=limbs([-75,-90,-112,-44,-42,-52,-70,-75],[-24,20,56,36,36,34,4,-24],[-14,10,34,38,38,32,6,-14],[22,40,52,50,50,46,30,22]), near=[0,0,0,1,1,1,.4,0], wind=[.12,.12,.12,.3,.4,.3,.15,.12]),
    'nagi.toll': dict(source=[(1,PALM,1),(38,PALM,38),(68,CAST,1)], frames=[1,10,16,28,32,38,52,68], kind='palm', strikes=[3], cancel=6, right='open', stand=STEP, loose=[1,.6,0,0,0,.3,.8,1], swing=[-90,-90,-90,-70,-64,-76,-90,-90], stance_yaw=44, chest_yaw=[34,46,56,8,6,14,30,34], bend=dict(Spine=[-6,-8,-9,4,6,2,-4,-6]),
        point=limbs([-75,-110,-138,-50,-48,-58,-70,-75],[-24,10,34,-4,-3,-8,-20,-24],[-14,-10,-6,0,0,-4,-10,-14],[22,20,18,8,8,12,20,22]), near=[0,0,0,1,1,1,.4,0], wind=[.12,.12,.12,.4,.5,.3,.15,.12]),
    'nagi.tollLow': dict(source=[(1,DOWN,64),(8,DOWN,8),(36,DOWN,36),(64,DOWN,64)], frames=[1,8,12,21,24,30,46,64], kind='palm', strikes=[3], cancel=6, right='open', stand=dict(front=[5,8,12,20,21,19,10,5],back=[5,8,11,17,18,16,9,5],reach=[.994,.98,.95,.91,.90,.92,.97,.994],flat=True), loose=[1,.6,0,0,0,.3,.8,1], swing=[-90,-90,-90,-80,-78,-84,-90,-90],
        stance_yaw=44, chest_yaw=[34,40,44,16,14,18,30,34], bend=dict(Spine=[-6,2,10,24,26,22,4,-6]),
        point=limbs([-75,-100,-130,-78,-76,-80,-78,-75],[-24,-10,20,-50,-48,-46,-32,-24],[-14,-20,-24,-26,-26,-24,-20,-14],[22,0,-30,-44,-44,-36,0,22]), near=[0,0,0,1,1,1,.4,0], wind=[.12,.12,.12,.35,.45,.3,.15,.12]),
    # Evening Bell: the cord runs out and Nagi turns once round with it, the robe standing out like the bell itself. It comes home to the brow and is struck, sinks to the breast and is struck,
    # sinks to the shins and is struck. Only the turn is a strike here: the game spreads the strikes of a clip over the hit windows of its move, and the rings have none.
    'nagi.eveningBell': dict(source=[(9,TURN,9),(47,TURN,47),(60,TURN,62),(122,TURN,74)], frames=[9,12,15,17,17,20,26,30,32,35,41,47,52,55,60,68,72,77,85,89,95,103,112,122], kind='spin', strikes=[7], cancel=21, right='open', canvas=2.9,
        cord=[SHORT,10,16,22,22,32,52,68,69,62,36,16]+[SHORT]*12, loose=[1,.5]+[0]*18+[.2,.5,.8,1], swing=[-90,-70,-50,-34,-34,-24,-11,-4,-3,-8,-24,-60,-90,-72,-68,-90,-70,-64,-90,-80,-78,-86,-90,-90],
        round=[0,40,110,160,160,214,300,350,366,410,520,670]+[720]*12, near=[0]*12+[0,1,1,.4,1,1,.4,1,1,.8,.3,0],
        stance_yaw=[44]*24, chest_yaw=[34]*11+[30,24,14,14,54,8,6,44,16,14,18,28,34], head_yaw=[2,40,87,130,130,182,257,347,358,362,362]+[362]*13,
        bend=dict(Spine=[-6]*11+[-9,-12,-4,-3,-9,5,6,12,24,26,20,4,-6]), stand=dict(front=[5,6,7,8,8,9,10,11,11,10,9,8,7,14,15,8,14,14,13,20,21,18,10,5],back=[5,6,7,8,8,9,9,10,10,9,8,7,6,12,13,8,12,12,12,17,18,16,9,5],
            reach=[.994,.99,.988,.985,.985,.98,.978,.975,.975,.98,.983,.985,.98,.965,.96,.98,.965,.962,.95,.91,.90,.915,.965,.994],flat=True),
        point=limbs([-75,-70,-70,-70,-70,-90,-120,-150,-156,-140,-120,-112,-114,-44,-42,-136,-50,-48,-134,-78,-76,-80,-80,-75],[-24,-30,-30,-30,-30,-60,-110,-150,-160,-130,-60,20,58,36,36,34,-4,-3,22,-50,-48,-46,-34,-24],
                    [-14,-10,-6,-4,-4,-4,-2,4,4,2,12,26,34,38,38,-6,0,0,-26,-26,-26,-24,-20,-14],[22,14,8,2,2,0,0,4,4,4,28,46,52,50,50,18,8,8,-36,-44,-44,-36,0,22]),
        wind=[.12,.12,.2,.2,.2,.4,.7,.9,.8,.5,.3,.2,.12,.35,.4,.15,.4,.45,.15,.4,.45,.3,.15,.12]),
    # Dead Calm: the bound bell goes once round behind and over without a sound, and is let go along the whole sling at the place of the last noise.
    'nagi.deadCalm': dict(source=PITCH, stance='hush', frames=[104,111,118,122,126,134,141,146,149,153,160,168,174], kind='thrust', strikes=[7], cancel=10, right='fist', left='open', canvas=2.9,
        cord=[30,30,28,26,26,26,34,58,62,60,46,34,30], loose=[1,.4,0,0,0,0,0,0,0,0,.3,.8,1], swing=[-90,-130,-172,-200,-206,-236,-300,-368,-372,-378,-410,-440,-450], round=0, bow=[0,2,3,3,3,4,6,0,0,-3,-5,-2,0],
        point=dict(LeftArm=([-12,-12,-10,-6,-4,-2,-2,-30,-60,-60,-40,-20,-12],[.96,.9,.9,.9,.92,.95,.96,.3,0,0,.3,.7,.96]),LeftForeArm=([14,14,16,18,18,16,8,-30,-60,-60,-30,0,14],[.96,.9,.9,.9,.92,.95,.96,.3,0,0,.3,.7,.96])),
        wind=[.2,.2,.3,.3,.3,.5,.8,1.,.9,.6,.4,.3,.2]),
    # Taking the Vow: the bell goes down on the deck with its mouth on the stone, both palms lie on it and the hush runs out. Then the surplice is wound round it.
    'nagi.vow': dict(source=GROUND, stance='hush', drape=0, frames=[1,8,14,22,30,36,40,42,45,50,55,60,66,74,82,90], kind='burst', strikes=[6], cancel=13, enter=False,
        holds=['left']*12+['right']*4, grip=[0]*12+[1]*4, right=['open']*11+['fist']*5, left=['open']*16,
        bare=[0,0,0,0,0,0,0,0,.35,1,1,1,1,1,1,1], tuck=[0,0,0,0,0,0,0,.1,.4,.8,1,1,1,1,1,1], hood=[1,1,1,.9,.6,.25,0,0,0,0,0,0,0,0,0,0], bound=[0]*8+[.35]+[1]*7,
        cord=[SHORT]*12+[12,20,27,30], loose=1, set=[0,0,0,0,.25,.8,1,1,1,1,1,1,.8,.3,0,0], set_at=24, wind=[.12,.12,.15,.2,.4,.8,1.,.8,.6,.5,.4,.3,.25,.2,.2,.2]),
}
