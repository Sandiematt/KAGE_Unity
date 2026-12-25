"""Hollow Ward, the Hollows' memory of a door that stays shut: a square guardian under a gate's ridge beam, two plank door leaves for shoulders, and a bare
temple staff held between it and him.

Its models and costume code are in hollow_ward_parts.py, which also reads the clip fields slide, hands and palm (Kuroe's, kuroe_parts.py).
This file holds its proportions, its paints and its Idle. Every other clip comes from hollow_ward_clips.py: a clip named there wins.
"""
import importlib
from pathlib import Path
from characters import breath
from characters.hollow_parts import PAINT

# The staff's length. SpriteBridge draws a set at 1.9/2.98 * bodyScale * 1.07/size, and a cell of 172/size mm is 5.12 units, so one metre of the game's
# skeleton is 172 / (5.12 * 1.9/2.98 * 1.07) = 49.24 mm here, whatever the size (raikon.py). The family's hit line starts .08 from the leading grip and is
# BladeLength = 1.45 long (SpearMoves.cs), so it ends (.08 + 1.45) * 49.24 = 75.34 mm from the hand: that is the staff's end with slide 0. The butt is
# .70 behind the hand (SpearVisual.Butt), 34.47 mm. BUTT and TIP in hollow_ward_parts.py say the same.
METRE = 172/(5.12*1.9/2.98*1.07)
TIP = (.08+1.45)*METRE          # 75.34
BUTT = -.70*METRE               # -34.47

# The shared violet, and what this one alone has: weathered planks, their iron, the staff's ash and the paper of its seals.
OWN = dict(
    visor=(50,43,66), plank=(84,76,106), plank_lit=(116,106,142), plank_dark=(52,46,68), iron=(44,37,58), iron_lit=(142,130,172),
    bind=(92,82,114), bind_dark=(62,54,80),
    ash=(74,66,94), ash_lit=(124,113,150), rope=(128,117,152), rope_lit=(172,160,198), rope_dark=(76,67,96),
    paper=(228,222,246), paper_shade=(158,148,188))

CLIPS = {
    # It stands like a gatepost: feet wide, the staff out between it and him with the point at his face, the rear hand by its hip (the stance of
    # docs/act2-sprite-moves/hollow_ward.md: 18 degrees up).
    'Idle': dict(source='Pro Melee Axe Pack/standing idle', frames=breath(1,28,24), blade=[18]*24, loop=True, pendulum=True, calm=.22, fps=12, cancel=0,
                 weapon_yaw=-7, stand=dict(front=24,back=23,reach=.955,flat=True), bend=dict(Spine=-4),
                 point=dict(RightArm=(-106,.92),RightForeArm=(0,.92),LeftArm=(-46,.9),LeftForeArm=(12,.9))),
}
for name in ('hollow_ward_clips',):
    if Path(__file__).with_name(name+'.py').exists():
        CLIPS.update(importlib.import_module('characters.'+name).CLIPS)

CHARACTER = dict(
    id='HollowWard', game='hollow_ward', size=1.07*1.04, clips=CLIPS,
    canvas=1.75,        # the staff
    anchors=True,
    out='ward-render', dest='Roster/HollowWard', manifest='hollow_ward_anims.json',
    dress=('characters.hollow_ward_parts','WardCostume'),
    paint=dict(PAINT, **OWN, dark=PAINT['shadow'], lacquer=PAINT['mid'], sole=PAINT['wrap'],
               rose=PAINT['rim'], crimson=PAINT['deep'], guard=PAINT['steel_dark']),
    head=dict(face='door_mask', helmet='gate_hood', crest='gate_roof', offset=(0,-1.4,-1.9)),
    limbs=dict(boot='ward_boot', thigh=6.0, shin=4.2, sleeve=4.2, forearm=3.5),
    weapon=dict(model='temple_staff', hilt=(8,0), tip=(TIP,0), hold=(8,30)),
    portrait=(.06,-.006,.004),
    pads=dict(Hips=8.8,Spine1=8,Spine2=9,Head=10.2,RightLeg=5.4,LeftLeg=5.4),
)
