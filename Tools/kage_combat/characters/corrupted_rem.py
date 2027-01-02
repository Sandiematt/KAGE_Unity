"""Corrupted Rem, the boss of Act IV, Kage's brother or what the Core made of its memory of him: spiked hair in a high tail, a violet headband with a crescent, a black face
with two white eyes, a sleeveless coat with torn violet hems over wide blue sleeves, one shoulder plate, wrapped arms and shins, and Zankyo, the sword with the open slot.
How he looks is settled by the owner's pictures (docs/reference/hollow-rem*.png). His moves are in corrupted_rem_contract.py, their clips in the modules of TABLES: a later one wins.

Three stances, one for each phase, on one and the same body: the claw, the wisps and the mask of light are the game's and in no drawing.
  Idle             phase I: both hands on the sword, its point low ahead of him
  Idle@siphon      phase II: the same, restless, his weight forward and the sword lifted
  Idle@hollow      phase III: he hangs a hand over the deck, his arms fallen open

The sword, +X from the middle of his right hand, edge below, mm. SETTLED, every attack clip leans on it: BUTT, COLLAR and TIP below. From fist to long point it is 1.05 m of the game.
With both hands on it his left one is ahead of the right, by the guard, as the owner's picture has it.
"""
import importlib
import os
from math import cos, tau
from pathlib import Path
from characters import breath
from stance import KAGE
from characters.corrupted_rem_timing import TIMING

TABLES = ('corrupted_rem_states', 'corrupted_rem_family', 'corrupted_rem_siphon', 'corrupted_rem_hollow')
# KAGE_TABLES=corrupted_rem_states,corrupted_rem_family draws with those alone, while somebody else is in the middle of his.
TABLES = tuple(n for n in TABLES if n in os.environ.get('KAGE_TABLES',','.join(TABLES)).split(','))

BODY = 1.                               # his body scale in the game
METRE = 172/(5.12*1.9/2.98*1.07)        # 49.24: a metre of the game's skeleton in mm of these files
SHEET = 51.7/1040                       # mm to a pixel of the sword on hollow-rem-parts.png, whose fist is at x 370
BUTT, COLLAR, TIP = -10.4, 4.6, (51.7,2.0)
HOLD = (-7.,-5.)                        # where on the grip his left hand may be
BEHIND, AHEAD = -6., 3.9                # where it is: ahead of the right one by itself. A clip that wants it behind asks for hold=BEHIND

# What the wardrobe asks for. He is drawn with the flat tones of the sheets his parts lie in: TONE in corrupted_rem_trace.py, sampled from the owner's pictures.
PAINT = dict(seam=(17,12,17), white=(250,248,250), body=(74,62,74), cloth=(93,81,95))


def arms(right, left, weight=.96):
    """Upper arm and forearm of each side, degrees up from forward."""
    return dict(RightArm=(right[0],weight),RightForeArm=(right[1],weight),LeftArm=(left[0],weight),LeftForeArm=(left[1],weight))


def wave(low, high, turns=1, count=32):
    """From low to high and back, turns times over a loop that goes out and comes back the same way (pendulum): every source frame is passed twice and has one value."""
    return [round(low+(high-low)*(1-cos(tau*turns*min(k,count-k)/count))/2,2) for k in range(count)]


GREAT, SHIELD, CAST = 'Great Sword Pack/great sword ', 'Pro Sword and Shield Pack/sword and shield ', 'Takashi/Domain Expansion Cast/'
CALM = dict(loop=True, pendulum=True, fps=12, cancel=0)
# The family form, as the owner's picture has it: nearly upright over feet that are hardly apart, his head bowed, both hands on the sword and its point low ahead.
# His left hand is the one by the guard there, so the grip has slid through the right one.
FAMILY = dict(stance_yaw=43, chest_yaw=34, toes=(30,6), stand=dict(front=7.5,back=6.5,reach=.992,flat=True,splay=(20,40)), bend=dict(Spine=-6), nod=1.5,
              point=arms((-71,-66),(-70,-66)), hands='both', left='fist', right='fist', hold=AHEAD, slide=2., wind=.3)
# Three strangers in him: he cannot stand still. Lower and leaning in, the sword in one hand, the other one hooked and away from him.
SIPHON = dict(stance_yaw=40, chest_yaw=wave(24,32,2), toes=(40,8), stand=dict(front=14,back=15,reach=wave(.972,.95,2),flat=True,splay=(14,46)), bend=dict(Spine=wave(4,8.5)), nod=wave(5,11,3),
              point=dict(RightArm=(wave(-111,-104),.96),RightForeArm=(wave(-51,-43,2),.96),LeftArm=(wave(-56,-63),.96),LeftForeArm=(wave(-25,-12,2),.96)),
              hands='right', left='claw', right='fist', wind=wave(.34,.48,2), stance='siphon')
# Nothing holds him down: he hangs a hand over the deck, his feet pointing at it, his arms fallen open, and everything that is loose on him rises.
HOLLOW = dict(stance_yaw=40, chest_yaw=30, bend=dict(Spine=wave(-9,-5)), nod=wave(16,10),
              point=dict(RightArm=(wave(-122,-116),.96),RightForeArm=(wave(-92,-84),.96),LeftArm=(wave(-60,-52),.96),LeftForeArm=(wave(-50,-40),.96),
                         RightUpLeg=(wave(-97,-101),.95),RightLeg=(wave(-116,-122),.95),RightFoot=(wave(-76,-70),.9),
                         LeftUpLeg=(wave(-72,-67),.95),LeftLeg=(wave(-100,-106),.95),LeftFoot=(wave(-66,-60),.9)),
              ground=wave(4.2,6.2), hands='right', left='open', right='fist', wind=wave(.50,.60), stance='hollow')
CLIPS = {
    'Idle': dict(CALM, source=GREAT+'idle', frames=breath(1,28), calm=.2, blade=[-45]*32, **FAMILY),
    'Idle@siphon': dict(CALM, source=SHIELD+'idle (4)', frames=breath(1,28), calm=.35, blade=wave(-16,-9,2), **SIPHON),
    'Idle@hollow': dict(CALM, source=CAST+'Floating', frames=breath(1,28), calm=.3, blade=wave(-60,-53), **HOLLOW),
}
for name in TABLES:
    if Path(__file__).with_name(name+'.py').exists():
        CLIPS.update(importlib.import_module('characters.'+name).CLIPS)

CHARACTER = dict(
    id='CorruptedRem',
    size=1.07*BODY,
    canvas=1.9,         # the sword ahead of him and the coat tails behind
    rate=45,
    anchors=True,
    # The painting is the measure of how he stands: less open to us than Kage.
    stance={**KAGE, 'Idle':(43,34,1), 'Idle@siphon':(40,28,1), 'Idle@hollow':(40,30,1)},
    game='corrupted_rem',
    sub_boss=True,
    played=TIMING,
    out='corrupted-rem-render',
    dest='Roster/CorruptedRem',
    manifest='corrupted_rem_anims.json',
    clips=CLIPS,
    dress=('characters.corrupted_rem_parts','RemCostume'),
    weapon=dict(model='zankyo', hilt=(COLLAR,0), tip=TIP, hold=HOLD),
    portrait=(.075,-.004,.0),
    paint=PAINT,
    head=dict(face='face', offset=(0,-2.3,6.6)),
    limbs=dict(boot='boot', thigh=7.0, shin=4.2, sleeve=4.6, forearm=3.4),
    pads=dict(Hips=8, Spine1=7, Spine2=8, Head=8.5, HeadTop_End=5, RightLeg=4.5, LeftLeg=4.5),
    lying=dict(Hips=8.5, Spine1=8.5, Spine2=10, Head=9, HeadTop_End=8),
)
