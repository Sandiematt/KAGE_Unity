"""Akari, the Memory Blade. Left leads, right nearest the camera. akari_parts.py puts her costume together.

rings, off_rings: hoops on the right and left forearms, 0 to 5. The one at the wrist leaves first.
mask: 1 wears the Hannya. Plain has five a side, crimson three, demon none and the mask.
right, left: fist or palm. wind: how hard it blows from ahead. Each takes one value or one per exposure.
Only the design proofs set phase. AkariPaint repaints the game sprites.
See docs/act2-sprite-moves/akari.md.
"""
import importlib
import sys
from pathlib import Path
from stance import KAGE

TABLES = ('akari_states', 'akari_duelist', 'akari_orbit', 'akari_demon', 'akari_finale')
METRE = 172/(5.12*1.9/2.98*1.07)/1.40       # a metre of the fight on her sheets, mm: 35.17

# ---- sizes everything leans on ---------------------------------------------------------------------------------------
BODY_SCALE = 1.40       # Akari.BodyScale in the game
LEGS = 1.19             # how much longer her thighs are drawn than the rig's (render.py)

# From the painting (sRGB).
PAINT = dict(
    seam=(8,4,7), face=(14,9,13), rose=(70,30,42), white=(255,255,255), lash=(226,34,96), glowdim=(62,20,38), glow=(160,54,100), glowlit=(255,184,214), brow=(128,52,74), lips=(112,40,62),
    hair=(27,10,15), hairlit=(112,24,60),
    sumi=(62,33,52), sumilit=(98,58,84), sumidark=(26,14,21), silk=(64,34,54), silkdark=(27,14,22), leg=(54,29,45), legdark=(22,12,18), boot=(54,28,43), bootlit=(96,56,82), sole=(20,11,16),
    wine=(100,18,48), winelit=(128,22,60), winedark=(66,14,38), crimson=(190,20,74), crimsonlit=(222,34,92), pink=(242,46,110),
    gold=(246,198,116), goldlit=(255,220,150), golddark=(186,126,66),
    trim=(246,198,116), trimdark=(196,140,78), robe=(98,17,49), robelit=(134,26,64), robehot=(188,22,74), robedark=(42,14,26), robeback=(112,20,55),
    sakura=(252,104,166), petal=(252,104,166), sakuralit=(255,164,204), sakuradeep=(206,34,104), pollen=(255,220,150),
    ringgold=(240,158,34), ringlit=(255,208,84), bronze=(142,70,32), lacquer=(58,18,22),
    bone=(240,222,204), boneshade=(196,162,154),
    glove=(42,23,34), glovelit=(92,54,78), knuckle=(116,74,100))

# What changes with her phase. Nothing else does: the drawing is the same.
PHASES = {
    2: dict(lash=(255,44,84), glow=(196,40,74), glowlit=(255,160,180), hairlit=(168,22,58), robe=(120,14,43), robelit=(162,21,57), robehot=(214,18,60), robeback=(138,17,49), wine=(124,14,44), winelit=(158,20,56), crimson=(216,18,60), crimsonlit=(246,40,80), pink=(255,58,104),
            sakura=(255,84,138), petal=(255,84,138)),
    3: dict(white=(255,238,240), lash=(255,24,40), glowdim=(74,14,22), glow=(214,28,44), glowlit=(255,140,146), hairlit=(180,16,34), sumi=(48,20,32), silk=(52,20,32), robe=(96,8,24), robelit=(138,12,34), robehot=(204,12,36), robedark=(32,6,14), robeback=(114,9,28), wine=(98,8,24), winelit=(134,12,34), winedark=(52,6,18),
            crimson=(206,12,36), crimsonlit=(250,34,52), pink=(255,44,62), sakura=(255,72,96), petal=(255,72,96), sakuradeep=(150,8,30), gold=(255,186,92), trim=(255,186,92), trimdark=(202,128,60)),
}

CLIPS = {}
for name in TABLES:
    if Path(__file__).with_name(name+'.py').exists():
        CLIPS.update(importlib.import_module('characters.'+name).CLIPS)

# The design proof and the paint table use stills. Only load a still when it is named on the command line.
def still(suffix='', phase=1):
    return dict(CLIPS['Idle'+suffix], frames=[1,1], phase=phase, stance_yaw=50, chest_yaw=43, head_yaw=1)


UPRIGHT = dict(source='akari:Female Standing Pose',frames=[1,1],loop=True,stand=dict(front=4,back=4,reach=.999,flat=True),
               pendulum=True,calm=0.,fps=12,cancel=0,wind=0.,stance_yaw=0,chest_yaw=0,head_yaw=0,swing=False)
POSES = {
    'Look': still(), 'Look@crimson': still('@crimson',2), 'Look@demon': still('@demon',3),
    'TurnFront': dict(UPRIGHT,yaw=-90), 'TurnThree': dict(UPRIGHT,yaw=-45), 'TurnSide': UPRIGHT, 'TurnBack': dict(UPRIGHT,yaw=90),
    'TestWalk': dict(CLIPS['Walk'],stance_yaw=3,chest_yaw=18,head_yaw=3),
    'TestKick': dict(source='Capoeira/martelo 2',frames=[4,10,14,17,20,24,30,38],fps=15,cancel=8,wind=.12),
    'TestSpin': dict(source='Capoeira/armada',frames=[8,14,19,23,26,29,33,40],fps=15,cancel=8,centre='still',wind=.12,stance='demon'),
    **{f'Paint{phase}{kit}': still(suffix,phase) for phase in (1,2,3) for kit,suffix in (('Rings',''),('Mask','@demon'))},
}
CLIPS.update({name:spec for name,spec in POSES.items() if name in sys.argv})

CHARACTER = dict(
    id='Akari',
    size=1.07*BODY_SCALE,   # against Kage, who is 1.07: 1.498
    canvas=1.7,             # the ponytail and her outstretched arms
    rate=45,
    anchors=True,           # points for effects in every drawing: eyes, elbows and hands
    game='akari',
    sub_boss=True,          # she kneels before the after-scene
    stance=KAGE,
    out='akari-render',
    dest='Roster/Akari',
    manifest='akari_anims.json',
    clips=CLIPS,
    dress=('characters.akari_parts','AkariCostume'),
    weapon=None,
    switches=dict(rings=range(6),off_rings=range(6),mask=(0,1),right=('fist','palm','open'),left=('fist','palm','open')),
    portrait=(.06,-.001,.002),
    paint=PAINT,
    head=dict(face='face', offset=(0,-.35,-1.15), hair='hair'),
    limbs=dict(boot='boot', thigh=3.5, shin=2.2, hand='fist'),
    pads=dict(Hips=6.5, Spine1=5.5, Spine2=6.0, Head=6.8, HeadTop_End=3, RightLeg=3.4, LeftLeg=3.4),
    lying=dict(Spine1=6.0, Spine2=6.6, Head=8.2, HeadTop_End=9.3),
)
