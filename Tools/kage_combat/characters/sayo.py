"""Sayo, the Quiet Hand, Act II's second sub-boss: a slim, still swordswoman with a high silver ponytail and a silver forelock over a rising white eye. A short
indigo riding coat lined with wine that opens over her forward leg, one silver-laced shoulder plate, one silver shin guard, a wine sash, a scarf in two tails,
and the Quiet Kodachi.

Her models and her costume code are in sayo_parts.py, which also adds the clip fields wind, hands, left, right, slide, roll and off_roll (its first lines
explain them). This file holds her proportions, her paints and her Idle. Her other clips come from the modules named in TABLES, each written on its own: a
table later in the list wins where two name the same clip.

Where her two weapons are, by clip field:
  carry      'hand', 'back' (in the scabbard, wherever that is) or 'none'. A clip with blade has the kodachi in her hand without asking, one without has it sheathed
  off_carry  the scabbard: 'back' (thrust through the sash at her left hip), 'hand' (her left one holds it by the mouth, its capped end is the point) or 'none'.
             It is at her hip unless the clip says off_carry or off_blade
"""
import importlib
from pathlib import Path
from characters import breath

TABLES = ('sayo_states', 'sayo_attacks', 'sayo_arts')

# The kodachi's length. SpriteBridge draws a set at 1.9/2.98 * bodyScale * 1.07/size, and a cell of 172/size mm is 5.12 units, so one metre of the game's
# skeleton is 172 / (5.12 * 1.9/2.98 * 1.07) = 49.24 mm here, whatever the size. Her hit line starts at the guard, .08 from the grip (KageModel.bladeBaseLocal),
# and is KatanaVisual.KodachiLength long: 66 * .75/82 = .60366. So it ends (.08 + .60366) * 49.24 = 33.66 mm from the middle of her right fist. The point
# curves up by TIP[1], so TIP[0] = sqrt(33.66**2 - 1.9**2) = 33.61.
METRE = 172/(5.12*1.9/2.98*1.07)
REACH = (.08+66*.75/82)*METRE
RISE = 1.9
TIP = ((REACH**2-RISE**2)**.5, RISE)
GUARD = .08*METRE       # 3.94
# The scabbard lies in the sword's own axes, so the blade fits it. Her left hand takes it at HOLD, just behind the mouth, and it ends at CAP: held out as a
# weapon it reaches CAP - HOLD = 29.7 mm, .603 m, from her fist.
HOLD = GUARD+4.2
CAP = TIP[0]+4.2

# SayoPalette (sRGB), the darks a step lighter so that the ink still reads on them.
PAINT = dict(
    seam=(5,4,8), face=(10,8,14), rose=(122,96,132), black=(10,8,14), white=(255,255,255), lash=(168,40,88),
    hair=(196,206,226), hairlit=(240,244,248), hairshade=(128,138,170), hairdeep=(84,90,122),
    coat=(54,50,88), coatlit=(86,80,130), coatdark=(35,32,60), lining=(92,20,40),
    wine=(116,24,48), winelit=(164,44,80), winedark=(70,14,33),
    silver=(188,198,218), silverlit=(238,242,246), silvershade=(122,132,160), silverdark=(78,84,110),
    gold=(212,161,136), goldlit=(246,216,196), golddark=(152,104,88),
    glow=(240,52,120), hot=(255,222,236),
    trousers=(42,38,66), trousersdark=(29,26,47), boot=(38,34,58), bootlit=(70,63,100), sole=(22,19,32), under=(24,20,34),
    plate=(46,41,72), platelit=(74,67,108),
    glove=(56,48,74), glovelit=(98,88,122), knuckle=(150,140,178),
    grip=(112,26,50), gripdark=(16,11,20), steel=(104,96,130), steellit=(178,172,204), steeldark=(58,50,78),
    lacquer=(30,20,34), lacquerlit=(128,30,60), cord=(200,150,170))

IDLE = 'Pro Melee Axe Pack/standing idle'
CLIPS = {
    # Quiet Hand: an iai stance. The kodachi is in its scabbard, her left hand holds the mouth with the thumb on the guard, and her right one waits open over the
    # grip. Upright over narrow feet, and all that moves is her breath.
    'Idle': dict(source=IDLE, frames=breath(1,28), loop=True, pendulum=True, calm=.16, fps=12, cancel=0, hands='ready', right='loose',
                 stand=dict(front=13, back=14.5, reach=.972, flat=True), bend=dict(Spine=-11),
                 point=dict(RightArm=(-122,.9),RightForeArm=(-30,.9),LeftArm=(-112,.9),LeftForeArm=(-40,.9))),
}
for name in TABLES:
    if Path(__file__).with_name(name+'.py').exists():
        CLIPS.update(importlib.import_module('characters.'+name).CLIPS)

CHARACTER = dict(
    id='Sayo',
    size=1.07*1.29,     # against Kage, who is 1.07: 1.3803
    canvas=1.6,         # a lunge with the blade ahead of her and the tails behind her, and her hair when she lies on her back
    rate=45,
    anchors=True,       # points for effects in every drawing (README): eyes, hands, guard, scabbard
    game='sayo',
    sub_boss=True,      # asks for a Kneel
    out='sayo-render',
    dest='Roster/Sayo',
    manifest='sayo_anims.json',
    clips=CLIPS,
    dress=('characters.sayo_parts','SayoCostume'),
    weapon=dict(model='kodachi', hilt=(GUARD,0), tip=TIP, hold=(-4.5,-4.1), sling=dict(bone='Hips')),
    offhand=dict(model='scabbard', hilt=(HOLD,0), tip=(CAP,RISE), sling=dict(bone='Hips')),
    portrait=(.06,-.001,.002),
    paint=PAINT,
    head=dict(face='face', offset=(0,-.3,.15), hair='hair'),
    limbs=dict(boot='boot', thigh=3.75, shin=2.35, hand='fist'),
    pads=dict(Hips=7.0, Spine1=6.5, Spine2=7.0, Head=6.8, HeadTop_End=3, RightLeg=4, LeftLeg=4),
    lying=dict(Spine1=6.8, Spine2=7.4, Head=8.2, HeadTop_End=9.3),     # flat on her back: the scarf's knot and the bound hair hold her head up
)
