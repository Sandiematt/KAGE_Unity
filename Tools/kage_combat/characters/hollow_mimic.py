"""Hollow Mimic, the memory of Kage's own throw: it wears his shape and gets it wrong.

His hair, but only out of the torn back of a hood with two unequal ears. His scarf, bled to ash. His hakama without the bands that tie it, so that it
hangs in rags over his laced shins. Half a pale mask over his black face. A crescent in each hand where he has one sword, and his kunai on a strap.

Its models and costume are in hollow_mimic_parts.py, which also reads these clip fields (all may be one value or one per exposure):
  roll, off_roll     degrees a crescent is turned about its grip. 180 has the cutting edge up
  kunai              'Right' or 'Left': that empty hand holds a kunai. '' is none
  kunai_aim          where its point looks, degrees as blade. 0 by default
  flick              0 to 1: how far the bent ear is laid back
  lift, tie          how much of its speed lifts the scarf, 1 by default; how far the scarf may hang behind its place, mm at the tip, free by default
  open_hand          'Right', 'Left' or 'Both': an empty hand is held open, for a shove, a grab or the moment a kunai has left it
A hand is empty while its crescent is away: carry (right) and off_carry (left) 'back' hangs it on the sash behind, 'none' leaves it out.
Its other clips come from hollow_mimic_clips.py.
"""
import importlib
from math import cos, tau
from pathlib import Path
from characters import breath
from characters.hollow_parts import PAINT

# One metre of the game's skeleton is 49.24 mm here, whatever the size (raikon.py has the sum). The twin family's hit line starts at the guard, .08 from
# the grip, and is .42 long (TwinMoves.BladeLength): it ends .50 * 49.24 = 24.62 mm from the grip. The point stands RISE above the grip's axis, so
# TIP[0] = sqrt(24.62**2 - 5.6**2) = 23.97. The left hand's line starts at .05 in the game, 1.5 mm sooner: one crescent serves for both.
METRE = 172/(5.12*1.9/2.98*1.07)
REACH = (.08+.42)*METRE
RISE = 5.6
TIP = ((REACH**2-RISE**2)**.5, RISE)
GUARD = .08*METRE       # 3.94

SHIELD = 'Pro Sword and Shield Pack/sword and shield '

# One breath out and back over 24 exposures: 0, up to 1 and down again. At the top of it the bent ear twitches, as if it had heard him breathe too.
AIR = [round((1-cos(tau*k/24))/2,3) for k in range(24)]
swell = lambda low, high: [round(low+(high-low)*w,2) for w in AIR]

CLIPS = {
    # Off its front foot and leaning away: it wants the distance a kunai needs. The far crescent stands up before its eyes like a gauge, the near one
    # waits low, so that the two close like jaws.
    'Idle': dict(source=SHIELD+'idle', frames=breath(1,13,24), loop=True, pendulum=True, calm=.8, fps=12, cancel=0,
                 blade=swell(14,11), off_blade=swell(72,77), flick=[round(max(0,w-.88)/.12,2) for w in AIR],
                 stand=dict(front=24, back=16, reach=.985, flat=True), bend=dict(Spine=swell(-6,-7.5), Neck=swell(6,9)),
                 point=dict(RightArm=(-112,.95), RightForeArm=(swell(-24,-27),.95), LeftArm=(swell(-30,-28),.95), LeftForeArm=(swell(24,27),.95))),
}
if Path(__file__).with_name('hollow_mimic_clips.py').exists():
    CLIPS.update(importlib.import_module('characters.hollow_mimic_clips').CLIPS)

SLING = dict(bone='Hips', flip=True)
CHARACTER = dict(
    id='HollowMimic', game='hollow_mimic', size=1.07*.96, clips=CLIPS, anchors=True,
    out='mimic-render', dest='Roster/HollowMimic', manifest='hollow_mimic_anims.json',
    dress=('characters.hollow_mimic_parts','MimicCostume'),
    # The ash of its scarf and mask is the Husk's bandage, a shade colder.
    paint=dict(PAINT, dark=PAINT['shadow'], face=(12,10,18), ash=(130,120,158), ash_lit=(170,160,200), ash_dark=(84,76,108), lace=(120,78,200), sole=(46,40,60)),
    head=dict(face='echo_face', helmet='hood', offset=(0,-1.4,-.7)),
    limbs=dict(boot='tabi', thigh=5, shin=2.35, forearm=2.0),
    weapon=dict(model='crescent', hilt=(GUARD,0), tip=TIP, sling=dict(SLING, at=(-3.2,8.4,1.6), along=(.42,.2,-.9))),
    offhand=dict(model='crescent', hilt=(GUARD,0), tip=TIP, sling=dict(SLING, at=(3.2,8.4,1.6), along=(-.42,.2,-.9))),
    portrait=(.056,-.004,.004),
    pads=dict(Hips=7.6, Spine1=6.6, Spine2=7.6, Head=10.8, RightLeg=5, LeftLeg=5),
)
