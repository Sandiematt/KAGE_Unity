"""Raikon, the boss of Act I: a wide cracked kasa over a face that is all shadow and two red eyes, a storm of white hair through its crown, a white fur mantle,
black and crimson plates, a torn cape with a flame for an edge, and the crimson lightning tachi.

His models and his costume code are in raikon_parts.py, which also adds the clip fields wind, hands, left, right, slide, roll and saya (its first lines explain them).
This file holds his proportions, his paints and his Idle. His other clips come from the modules named in TABLES, each written on its own:
a table later in the list wins where two name the same clip.
"""
import importlib
from pathlib import Path
from characters import breath

TABLES = ('raikon_states', 'raikon_samurai', 'raikon_storm', 'raikon_ascendant', 'raikon_tachi')

# The tachi's length. SpriteBridge draws a set at 1.9/2.98 * bodyScale * 1.07/size, and a cell of 172/size mm is 5.12 units, so one metre of the game's
# skeleton is 172 / (5.12 * 1.9/2.98 * 1.07) = 49.24 mm here, whatever the size. His hit line starts at the guard, .08 from the grip, and is
# .87721705 long (RaikonPartSet.PaintedBladeLength): it ends .95721705 * 49.24 = 47.13 mm from the grip. The point curves up by TIP[1], so
# TIP[0] = sqrt(47.13**2 - 5.2**2) = 46.85.
METRE = 172/(5.12*1.9/2.98*1.07)
REACH = (.08+.87721705)*METRE
RISE = 5.2
TIP = ((REACH**2-RISE**2)**.5, RISE)
GUARD = .08*METRE       # 3.94

# Sampled from the owner's sheet (sRGB), the blacks a step lighter so that the ink still reads on them.
PAINT = dict(
    seam=(4,3,4), face=(9,7,10), rose=(214,140,152), black=(9,7,10), white=(255,246,244), ember=(255,34,40), core=(255,150,140),
    red=(231,14,31), redlit=(248,54,62), reddark=(150,18,32), wine=(98,10,22), flame=(228,14,30),
    cloth=(43,34,43), clothlit=(60,49,60), clothdark=(27,20,27), plate=(38,30,38), platelit=(66,54,66), glove=(58,49,63), glovelit=(96,82,100), knuckle=(172,146,162), hat=(33,26,33), under=(16,10,14),
    cape=(43,29,40), capedark=(29,19,27), capelow=(76,17,32), lining=(38,20,30),
    hair=(222,206,212), hairlit=(238,226,230), hairshade=(176,152,164), fur=(222,205,210), furlit=(238,226,229), furshade=(180,156,167),
    rope=(222,206,210), ropeshade=(172,150,160), wrap=(222,208,211), wrapshade=(170,150,158),
    iron=(98,86,99), ironlit=(150,130,143), cloud=(150,116,132), sole=(222,14,30),
    gold=(226,176,104), goldlit=(250,216,150), golddark=(164,112,58),
    lacquer=(22,16,22), lacquerlit=(58,46,58), cord=(198,16,32),
    blade=(168,12,28), bladedark=(74,6,16), edge=(255,226,220), vein=(255,132,120))

IDLE = 'Pro Melee Axe Pack/standing idle'
CLIPS = {
    # Kage's stance at his own height: hips and chest open to the camera, feet far apart, weight low, the tachi a rising diagonal in front of him. The far
    # hand hangs ready ahead of him.
    'Idle': dict(source=IDLE, frames=breath(1,28), blade=[40]*32, loop=True, pendulum=True, calm=.22, fps=12, cancel=0, hands='right', left='loose',
                 weapon_yaw=8, stand=dict(front=27, back=26, reach=.965, flat=True), bend=dict(Spine=-6),
                 point=dict(LeftShoulder=(-55,.6),RightArm=(-124,.9),RightForeArm=(-52,.9),LeftArm=(-62,.95),LeftForeArm=(-48,.95))),
}
for name in TABLES:
    if Path(__file__).with_name(name+'.py').exists():
        CLIPS.update(importlib.import_module('characters.'+name).CLIPS)

CHARACTER = dict(
    id='Raikon',
    size=1.07*1.24,     # against Kage, who is 1.07: 1.3268
    canvas=1.75,        # the hat, the cape and the tachi
    rate=45,
    anchors=True,       # points for effects in every drawing (README): eyes, hands, guard, scabbard
    game='raikon',
    sub_boss=True,      # asks for a Kneel
    out='raikon-render',
    dest='Roster/Raikon',
    manifest='raikon_anims.json',
    clips=CLIPS,
    dress=('characters.raikon_parts','RaikonCostume'),
    weapon=dict(model='tachi', hilt=(GUARD,0), tip=TIP, hold=(-7.5,-5.4), sling=dict(bone='Hips')),
    portrait=(.075,-.004,.002),
    paint=PAINT,
    head=dict(face='face', offset=(0,-.3,.15)),
    limbs=dict(boot='boot', thigh=4.7, shin=2.9, hand='fist'),
    pads=dict(Hips=8.5, Spine1=8, Spine2=9.5, Head=6.5, HeadTop_End=5, RightLeg=5, LeftLeg=5),
    lying=dict(Spine1=9.5, Spine2=11, Head=9),     # flat on his back he lies on the fur mantle and the hat
)
