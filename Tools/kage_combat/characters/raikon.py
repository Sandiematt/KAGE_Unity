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
    seam=(4,3,4), face=(26,20,25), mask=(29,22,28), eye=(255,250,248), facelit=(55,46,57), facedark=(19,14,19), rose=(64,49,61), black=(9,7,10), white=(255,250,248), ember=(255,24,34), core=(255,150,140),
    skin=(29,22,28), skinlit=(64,53,65), skindark=(20,15,20),
    red=(244,8,28), redlit=(255,58,70), reddark=(160,6,24), wine=(98,10,22), flame=(247,12,34), flamedark=(184,8,30),
    cloth=(33,24,31), shin=(36,27,35), clothlit=(52,40,50), clothdark=(18,12,16), plate=(42,31,40), platelit=(66,50,63), glove=(38,28,36), glovelit=(66,50,62), knuckle=(74,57,70), hat=(44,32,41), under=(9,5,8),
    cape=(66,17,38), capedark=(44,13,28), capelow=(94,19,48), capelit=(104,23,56), lining=(58,14,34),
    hair=(212,195,208), hairlit=(236,224,233), hairshade=(170,147,165), fur=(212,196,208), furlit=(236,225,233), furshade=(180,158,174),
    rope=(222,206,210), ropeshade=(172,150,160), wrap=(222,208,211), wrapshade=(170,150,158),
    iron=(152,138,154), ironlit=(218,209,221), irondark=(96,82,98), cloud=(162,142,160), sole=(222,14,30),
    gold=(246,182,112), goldlit=(255,220,166), golddark=(192,124,70),
    lacquer=(22,16,22), lacquerlit=(58,46,58), cord=(198,16,32),
    blade=(196,16,36), bladedark=(136,4,20), bladelit=(246,86,100), edge=(255,238,230), vein=(255,176,176))

# How deep and how bright each paint goes: he is painted in soft gradients (RaikonCostume.brush), dark in the creases and light on what stands out.
DEPTH = {'face':((7,4,6),(66,50,62)), 'skin':((2,1,2),(98,75,93)), **dict.fromkeys(('cloth','clothdark'),((4,1,3),(82,63,78))), 'shin':((5,2,4),(112,90,108)),      # the blacks as they are measured in the painting
         'plate':((4,1,3),(76,58,72)), 'glove':((4,1,3),(86,65,80)), 'hat':((8,4,7),(74,56,70)),
         **dict.fromkeys(('red','redlit','reddark'),((138,3,20),(255,84,92))), **dict.fromkeys(('flame','flamedark'),((168,4,24),(255,40,56))),
         **dict.fromkeys(('hair','hairlit','fur','furlit'),((132,108,128),(255,252,255))), **dict.fromkeys(('hairshade','furshade'),((98,76,94),(236,222,234))),
         **dict.fromkeys(('iron','ironlit','irondark'),((74,62,78),(244,240,248))), **dict.fromkeys(('gold','goldlit','golddark'),((150,86,44),(255,236,196))),
         'cape':((26,7,17),(124,30,70)), 'capedark':((16,5,11),(84,22,50)), 'capelow':((44,9,24),(148,34,82)), 'capelit':((66,13,36),(176,44,100)),
         'cloud':((104,88,104),(224,212,226)), 'under':((3,2,3),(26,18,24))}

IDLE = 'Pro Melee Axe Pack/standing idle'
CLIPS = {
    # Kage's stance at his own height: hips and chest open to the camera, feet far apart, weight low, the tachi a rising diagonal in front of him. The far
    # hand hangs ready ahead of him.
    'Idle': dict(source=IDLE, frames=breath(1,28), blade=[40]*32, loop=True, pendulum=True, calm=.22, fps=12, cancel=0, hands='right', left='loose',
                 weapon_yaw=8, stand=dict(front=17.5, back=35, reach=.99, flat=True, splay=(66,80)), nod=0, bend=dict(Spine=-14),
                 point=dict(LeftShoulder=(-55,.6),RightArm=(-124,.9),RightForeArm=(-52,.9),LeftArm=(-56,.95),LeftForeArm=(-62,.95))),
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
    head=dict(face='face', offset=(0,-.1,.3)),
    limbs=dict(boot='boot', thigh=5.7, shin=3.6, hand='fist'),
    pads=dict(Hips=8.5, Spine1=8, Spine2=9.5, Head=6.5, HeadTop_End=5, RightLeg=5, LeftLeg=5),
    lying=dict(Spine1=9.5, Spine2=11, Head=9),     # flat on his back he lies on the fur mantle and the hat
)
