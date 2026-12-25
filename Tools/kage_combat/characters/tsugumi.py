"""Tsugumi, the Memory Courier, Act II's first sub-boss: tall and light as a crane, with a long hooked nose and one round white eye under a wide travelling
hat hung with glass soul vials and wine cloth, an ivory mantle that folds over her shoulders like a pair of wings, a black court coat with swallow tails,
and a Courier Kunai in each hand.

Her models and her costume code are in tsugumi_parts.py, which also adds the clip fields wing, wind, lid, left, right, roll and off_roll (its first lines
explain them). This file holds her proportions, her paints and her Idle. Her other clips come from the modules named in TABLES, each written on its own:
a table later in the list wins where two name the same clip.
"""
import importlib
from pathlib import Path
from characters import breath

TABLES = ('tsugumi_states', 'tsugumi_attacks', 'tsugumi_arts')

# The length of her knives. SpriteBridge draws a set at 1.9/2.98 * bodyScale * 1.07/size, and a cell of 172/size mm is 5.12 units, so one metre of the
# game's skeleton is 172 / (5.12 * 1.9/2.98 * 1.07) = 49.24 mm here, whatever the size. The twin family's hit lines are .42 long (TwinMoves.BladeLength;
# the Courier Kunai's reach is 1).
#   right hand, Blade:   the line starts .08 from the grip (KageModel.bladeBaseLocal) and its .42 run 2.4 degrees off the grip's axis:
#                        hypot(.08 + .42 * cos 2.4, .42 * sin 2.4) = .49995, so the point is .5 * 49.24 = 24.62 mm from the middle of her fist
#   left hand, BladeN:   it starts .05 past the fist (Fighter.NearBladeBaseLocal): (.05 + .42) * 49.24 = 23.14 mm
METRE = 172/(5.12*1.9/2.98*1.07)
GUARD, REACH = .08*METRE, .5*METRE              # 3.94 and 24.62
OFF_GUARD, OFF_REACH = .05*METRE, .47*METRE     # 2.46 and 23.14

# From TsugumiPartSet and TsugumiPalette (sRGB), the blacks and wines a step lighter so that the ink still reads on them.
PAINT = dict(
    seam=(5,3,5), face=(11,8,12), cheek=(33,25,34), rose=(224,128,164), white=(255,250,252), halo=(245,125,176),
    hair=(26,18,27), hairlit=(98,32,58), hairdark=(13,9,14),
    cloth=(42,32,44), clothlit=(66,50,66), clothdark=(25,18,27), hem=(32,24,34),
    wine=(108,24,46), winelit=(152,42,74), winedark=(66,13,30), lining=(84,18,38),
    ivory=(232,221,210), ivorylit=(248,241,233), ivoryshade=(196,181,173), bone=(150,132,127),
    gold=(218,166,140), goldlit=(248,214,192), golddark=(140,95,78),
    gi=(108,24,46), gidark=(66,13,30), gilight=(140,36,66), trim=(218,166,140),       # the pleated skirt (gown.py)
    hat=(30,20,29), hatlit=(48,33,45), under=(48,12,25),
    lacquer=(25,17,25), lacquerlit=(66,46,62), wrap=(56,43,57), wrapdark=(33,25,35), sole=(30,21,29),
    glass=(124,28,66), glassdark=(66,14,36), soul=(240,48,124), hot=(255,226,240), blush=(250,132,184),
    steel=(66,54,68), steellit=(110,92,112), steeldark=(33,24,36), edge=(255,96,160), edgehot=(255,226,240),
    # what Raikon's hand (raikon_parts.py) is painted with: the glove, its light, and the plate on its back
    glove=(50,38,52), glovelit=(88,68,90), knuckle=(172,128,150), red=(218,166,140), plate=(108,24,46))

IDLE = 'Pro Sword and Shield Pack/sword and shield idle'
CLIPS = {
    # Delivery: poised at throwing distance, her weight on the back foot. The far hand holds a knife out at the height of her chin, the near one keeps the
    # other low behind her hip, where a throw comes from.
    'Idle': dict(source=IDLE, frames=breath(1,28), loop=True, pendulum=True, calm=.22, fps=12, cancel=0,
                 blade=[-146]*32, roll=180, weapon_yaw=10, off_blade=[24]*32, off_yaw=6,
                 stand=dict(front=21, back=13, reach=.955, flat=True), bend=dict(Spine=-5),
                 point=dict(RightArm=(-112,.93),RightForeArm=(-104,.93),LeftArm=(-30,.95),LeftForeArm=(46,.95))),
}
for name in TABLES:
    if Path(__file__).with_name(name+'.py').exists():
        CLIPS.update(importlib.import_module('characters.'+name).CLIPS)

CHARACTER = dict(
    id='Tsugumi',
    size=1.07*1.26,     # against Kage, who is 1.07: 1.3482
    canvas=1.75,        # the hat, the open wings and the coat tails
    rate=45,
    anchors=True,       # points for effects in every drawing (README). Her scabbard is the satchel at her hip, where fresh knives come from
    game='tsugumi',
    sub_boss=True,
    out='tsugumi-render',
    dest='Roster/Tsugumi',
    manifest='tsugumi_anims.json',
    clips=CLIPS,
    dress=('characters.tsugumi_parts','TsugumiCostume'),
    weapon=dict(model='kunai', hilt=(GUARD,0), tip=(REACH,0)),
    offhand=dict(model='off_kunai', hilt=(OFF_GUARD,0), tip=(OFF_REACH,0)),
    portrait=(.075,-.002,-.002),
    paint=PAINT,
    head=dict(face='face', hair='hair', offset=(0,-.9,1.0)),
    limbs=dict(boot='boot', thigh=4.1, shin=2.5, hand='fist'),
    pads=dict(Hips=7.5, Spine1=7, Spine2=8, Head=6.5, HeadTop_End=5, RightLeg=4, LeftLeg=4),
    lying=dict(Spine1=8, Spine2=9, Head=8),     # flat on her back she lies on the mantle, and the hat is pushed over her face
)
