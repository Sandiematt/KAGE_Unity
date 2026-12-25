"""Utsushi, the Borrowed Face, Act II's third sub-boss: two faces on one head, a full-cheeked smiling mask and a lean one that looks the other way, under a
plum hood gathered in a bun; one great ivory bell sleeve, a plum and wine theatre robe over loose trousers, a rounded train, and the Echo Crescents.

The models and the costume code are in utsushi_parts.py, which also adds the clip fields face, chin, loll, crack, roll, off_roll and wind (its first lines
explain them). This file holds the proportions, the paints and the Idle. The other clips come from the modules named in TABLES, each written on its own:
a table later in the list wins where two name the same clip.

A clip of the second stance, one named <clip>@borrowed or with stance='borrowed', has the lean face ahead without asking (face=180).
"""
import importlib
from pathlib import Path
from characters import breath
from stance import KAGE

TABLES = ('utsushi_states', 'utsushi_attacks', 'utsushi_arts')

# How long the crescents are. SpriteBridge draws a set at 1.9/2.98 * bodyScale * 1.07/size and a cell of 172/size mm is 5.12 units, so one metre of the
# game's skeleton is 172 / (5.12 * 1.9/2.98 * 1.07) = 49.24 mm here, whatever the size. The hit line of the right one starts at the guard, .08 from the
# grip, and is bladeLength long: .42 (TwinMoves.BladeLength, times the reach of echo_crescents, which is 1). It ends .50 * 49.24 = 24.62 mm from the grip.
# The point curves up by RISE, so TIP[0] = sqrt(24.62**2 - 6.6**2) = 23.72.
# The left one's line starts only .05 past the fist (Fighter.NearBladeBaseLocal) and ends .47 from it, 23.14 mm: the same blade is 1.5 mm (3 cm) longer
# there, which is within what the eye and MaxSlide forgive. Both hands hold one model.
METRE = 172/(5.12*1.9/2.98*1.07)
BLADE = .42             # metres. If the character ever sets a bladeLength of its own, this number is all that has to follow
GUARD = .08*METRE       # 3.94
REACH = (.08+BLADE)*METRE
RISE = 6.6
TIP = ((REACH**2-RISE**2)**.5, RISE)

# From UtsushiPartSet (sRGB): its silk, lacquer, brass and pearl, a step lighter where the ink would swallow them.
PAINT = dict(
    seam=(5,3,6), face=(15,11,17), facelit=(40,31,42), crease=(104,78,98), rose=(150,104,130), white=(255,250,246), crack=(214,204,255),
    robe=(70,50,80), robedark=(44,31,53), robelit=(104,78,106), robedeep=(27,19,34),
    wine=(108,46,68), winedark=(70,29,47), winelit=(158,80,100), winedeep=(42,18,31),
    hood=(76,53,84), hooddark=(46,32,54), hoodlit=(118,88,118), lining=(38,24,36),
    pearl=(232,212,199), pearllit=(250,236,216), pearlshade=(178,152,150),
    brass=(196,152,108), brasslit=(243,216,168), brassdark=(128,90,66),
    trouser=(52,38,62), trouserdark=(33,24,41), trouserlit=(74,56,84),
    sock=(44,32,50), sockdark=(27,20,32), sole=(196,176,164), wrap=(214,194,184), wrapshade=(160,136,138),
    glove=(56,43,62), glovelit=(98,80,104), knuckle=(150,120,146), plate=(56,43,62), red=(108,46,68),
    steel=(206,212,224), steelshade=(150,156,172), spine=(116,120,140), grip=(44,38,46), cyan=(56,200,255), hot=(226,248,255), engraved=(126,98,60),
    mirror=(30,22,38))

IDLE = 'Pro Melee Axe Pack/standing idle'
CLIPS = {
    # Borrowed Face. Kage's own stance as a mirror gives it back: the same feet, the same hang of the arms, his rising diagonal in the hand at the hip. What
    # is off: a second blade gives the diagonal back downwards, and the head leans over a little, as if it listened for how he does it.
    'Idle': dict(source=IDLE, frames=breath(1,28), loop=True, pendulum=True, calm=.22, fps=12, cancel=0,
                 blade=[40]*32, weapon_yaw=8, roll=0, off_blade=[-38]*32, off_yaw=6, off_roll=180, chin=-7, loll=6,
                 stand=dict(front=26, back=26, reach=.965, flat=True), bend=dict(Spine=-4),
                 point=dict(LeftShoulder=(-55,.6),RightArm=(-122,.9),RightForeArm=(-34,1.),LeftArm=(-62,.95),LeftForeArm=(-40,.95))),
}
for name in TABLES:
    if Path(__file__).with_name(name+'.py').exists():
        CLIPS.update(importlib.import_module('characters.'+name).CLIPS)
for name,clip in CLIPS.items():
    if name.endswith('@borrowed') or clip.get('stance')=='borrowed':
        clip.setdefault('face',180)

ARMS = dict(hilt=(GUARD,0), tip=TIP)
CHARACTER = dict(
    id='Utsushi',
    size=1.07*1.32,     # against Kage, who is 1.07: 1.4124
    canvas=1.75,        # the train, and the crescents overhead
    rate=45,
    anchors=True,       # points for effects in every drawing (README): eyes (of the face that looks ahead), hands, guard and the rest
    # Borrowed Face opens to the camera as Kage does and is held to his numbers. Borrowed Blade wears the body back to front: it stands with its back half to
    # us, on numbers of its own. In both the head stays in profile, so the face that looks ahead looks at Kage.
    stance={**KAGE, 'Idle@borrowed':(-50,-46,1), 'Walk@borrowed':(-8,-30,3), 'Run@borrowed':(-20,-40,2), 'Block@borrowed':(-66,-58,7)},
    game='utsushi',
    sub_boss=True,      # asks for a Kneel
    out='utsushi-render',
    dest='Roster/Utsushi',
    manifest='utsushi_anims.json',
    clips=CLIPS,
    dress=('characters.utsushi_parts','UtsushiCostume'),
    weapon=dict(model='crescent', **ARMS),
    offhand=dict(model='crescent', **ARMS),
    portrait=(.05,-.002,.002),
    paint=PAINT,
    head=dict(face='core', offset=(0,-.3,.3)),
    limbs=dict(boot='tabi', thigh=4.6, shin=2.8, hand='fist'),
    pads=dict(Hips=8.5, Spine1=7.5, Spine2=8.5, Head=8, HeadTop_End=6, RightLeg=5, LeftLeg=5),
    lying=dict(Hips=8.5, Spine1=8.5, Spine2=9, Head=9.5, HeadTop_End=6),        # flat on its back it lies on the train and on the other face
)
