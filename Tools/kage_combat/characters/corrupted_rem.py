"""Corrupted Rem, the boss of Act IV, Kage's brother or what the Core made of its memory of him: ivory hair and shawl, a violet headband with a crescent, a black face with two white eyes, and a left hand that
is no hand any more. He has no sword (the owner, 2027-01-02). How he looks is settled by the owner's pictures (docs/reference/corrupted-rem-ivory-*.png) and drawn by corrupted_rem_parts.py. His moves
are in corrupted_rem_contract.py, their clips in the modules of TABLES: a later one wins.

Three stances, one for each phase, and each on a body of its own. The clip field phase (1, 2, 3) says whose.
  Idle             phase I, the Hollow Predator: low, his weight forward, the claw ahead of him and the other arm hanging
  Idle@arise       phase II: lower, his head on one side, the long claw almost on the deck. The three wisps are the game's
  Idle@eclipse     phase III: he hangs a hand over the deck like a puppet, both great claws open. The halo with its three eyes is the game's

What floats about him (wisps, halo) and every light of his is made live by the game and is in no drawing.
"""
import importlib
import os
from math import cos, tau
from pathlib import Path
from characters import breath
from stance import KAGE
from characters.corrupted_rem_contract import D, MAGIC
from characters.corrupted_rem_timing import TIMING

TABLES = ('corrupted_rem_states', 'corrupted_rem_p1', 'corrupted_rem_p2', 'corrupted_rem_p3')
# KAGE_TABLES=corrupted_rem_states,corrupted_rem_p1 draws with those alone, while somebody else is in the middle of his.
TABLES = tuple(n for n in TABLES if n in os.environ.get('KAGE_TABLES',','.join(TABLES)).split(','))

BODY = 1.                               # his body scale in the game
METRE = 172/(5.12*1.9/2.98*1.07)        # 49.24: a metre of the game's skeleton in mm of these files


def arms(right, left, weight=.96):
    """Upper arm and forearm of each side, degrees up from forward."""
    return dict(RightArm=(right[0],weight),RightForeArm=(right[1],weight),LeftArm=(left[0],weight),LeftForeArm=(left[1],weight))


def wave(low, high, turns=1, count=32):
    """From low to high and back, turns times over a loop that goes out and comes back the same way (pendulum): every source frame is passed twice and has one value."""
    return [round(low+(high-low)*(1-cos(tau*turns*min(k,count-k)/count))/2,2) for k in range(count)]


CALM = dict(loop=True, pendulum=True, fps=12, cancel=0, frames=breath(1,28))
GLOVE = (-.45,-.9,0)                    # the back of his gloved hand faces ahead and out, as in the front picture (corrupted_rem_parts.palm_about)
# He breathes through his whole back, and the claw never quite stands still.
PREDATOR = dict(phase=1, stance_yaw=52, chest_yaw=wave(54,60), head_yaw=8, toes=(24,8), stand=dict(front=14,back=15,reach=wave(.972,.958),flat=True,splay=(18,44)), bend=dict(Spine=wave(2,7)), nod=wave(4,8),
                point=dict(RightArm=(wave(-128,-122),.96),RightForeArm=(wave(-96,-88),.96),LeftArm=(wave(-52,-44),.96),LeftForeArm=(wave(0,12),.96)), right='open', left='hook', palm=GLOVE, wind=wave(.32,.42))
ARISE = dict(phase=2, stance_yaw=52, chest_yaw=wave(56,62,2), head_yaw=16, toes=(30,8), stand=dict(front=17,back=18,reach=wave(.945,.925),flat=True,splay=(14,46)), bend=dict(Spine=wave(9,15)), nod=wave(10,17),
             point=dict(RightArm=(wave(-142,-136),.96),RightForeArm=(wave(-104,-94),.96),LeftArm=(wave(-66,-58),.96),LeftForeArm=(wave(-44,-30,2),.96)), right='hook', left='open', palm=GLOVE, wind=wave(.42,.56,2), stance='arise')
ECLIPSE = dict(phase=3, stance_yaw=52, chest_yaw=60, head_yaw=18, toes=(38,26), bend=dict(Hips=-4,Spine=wave(-6,-1)), nod=wave(0,-5), ground=wave(5,7.2),
               point=dict(RightArm=(wave(-136,-129),.96),RightForeArm=(wave(-98,-88),.96),LeftArm=(wave(-36,-29),.96),LeftForeArm=(wave(-8,2),.96),
                          RightUpLeg=(wave(-98,-103),.95),RightLeg=(wave(-120,-126),.95),RightFoot=(wave(-76,-70),.9),LeftUpLeg=(wave(-68,-63),.95),LeftLeg=(wave(-102,-108),.95),LeftFoot=(wave(-66,-60),.9)),
               right='open', left='open', wind=wave(.52,.64), stance='eclipse')
CLIPS = {
    'Idle': dict(CALM, source=MAGIC+'Idle 03', calm=.2, **PREDATOR),
    'Idle@arise': dict(CALM, source=MAGIC+'Idle 03', calm=.35, **ARISE),
    'Idle@eclipse': dict(CALM, source=D+'Floating', calm=.3, **ECLIPSE),
}
for name in TABLES:
    if Path(__file__).with_name(name+'.py').exists():
        CLIPS.update(importlib.import_module('characters.'+name).CLIPS)

CHARACTER = dict(
    id='CorruptedRem',
    size=1.07*BODY,
    canvas=1.9,         # the great claws ahead of him and his shawl behind
    rate=45,
    anchors=True,
    stance={**KAGE, 'Idle':(52,57,8), 'Idle@arise':(52,59,16), 'Idle@eclipse':(52,60,18),
            'Walk':(6,34,8), 'Walk@arise':(6,38,16), 'Walk@eclipse':(42,50,14), 'Run':(6,22,4), 'Run@arise':(6,30,10), 'Run@eclipse':(20,36,8), 'Block':(45,39,9), 'Block@arise':(45,39,9), 'Block@eclipse':(46,40,10)},
    game='corrupted_rem',
    sub_boss=True,
    played=TIMING,
    switches=dict(maskless=(False,True)),       # the mask may come off within a clip: one value for each exposure
    out='corrupted-rem-render',
    dest='Roster/CorruptedRem',
    manifest='corrupted_rem_anims.json',
    clips=CLIPS,
    dress=('characters.corrupted_rem_parts','RemCostume'),
    weapon=None,
    paint={},
    kit=None,
    portrait=(.075,-.004,.0),
)
