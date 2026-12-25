"""Kasane, the Ledger Warden, who keeps the last street before Akari: a heavy brow and a jutting jaw under a helmet with crescent horns, domed shoulders ruled
like a ledger, a sweeping mantle, a pale stole of accounts stamped in red, and the Ledger Kusari: a great sickle whose chain is wound on his left forearm.

His models, his costume code and the clip fields of the chain (cast, swing, bow, taut, coil, whip, land, hooked, before, roll, slide, hands, left, right, air) are in
kasane_parts.py: its first lines explain them. This file holds his proportions, his paints and his Idle. His other clips come from the modules named in TABLES,
each written on its own: a table later in the list wins where two name the same clip.
"""
import importlib
from pathlib import Path
from characters import breath

TABLES = ('kasane_states', 'kasane_attacks', 'kasane_arts')

# The Ledger Kusari's length. One metre of the game's skeleton is 172 / (5.12 * 1.9/2.98 * 1.07) = 49.24 mm here, whatever the size (raikon.py works it out). His
# hit line (Fighter.SetBlade) starts at the pommel ring, .19 m behind the grip (ChainVisual.PommelEnd), and ends .08 m, the guard, plus bladeLength ahead of it.
# bladeLength is the chain family's .5 m times the weapon's reach, 74/74 = 1. So the line ends .58 * 49.24 = 28.56 mm from the grip, and that is how far the point
# of the hook is from it. The hook curls over by CURL: TIP[0] = sqrt(28.56**2 - 17.1**2) = 22.87. The back of the crescent goes on to 34.6 mm, .70 m, as in the game.
METRE = 172/(5.12*1.9/2.98*1.07)
REACH = (.08+.5)*METRE
CURL = 17.1
TIP = ((REACH**2-CURL**2)**.5, -CURL)       # the hook on the -Z side: roll 1 turns it up
RING = -.19*METRE       # -9.36: the far side of the pommel ring
GUARD = 13.8            # the rose-gold collar, where the blade begins
BODY = 1.36             # his body scale in the game: a metre of the street is METRE/BODY = 36.2 mm of his

# From KasanePartSet and the cut-out (sRGB), the blacks a step lighter so that the ink still reads on them.
PAINT = dict(
    seam=(5,3,6), face=(9,7,10), white=(255,255,255),
    shadow=(9,7,10), char=(40,31,39), rose=(120,82,102), rosechar=(120,82,102),      # his skin, the charcoal on it, and the line round either
    helm=(52,42,60), helmlit=(80,66,90), helmdark=(30,23,35),
    iron=(58,50,68), ironlit=(100,89,112), irondark=(34,28,41), aged=(94,83,98), agedlit=(150,138,148), ageddark=(58,49,62),
    bone=(222,206,192), bonelit=(244,233,221), boneshade=(166,146,138), sumi=(38,28,36),
    wine=(92,20,38), winelit=(140,34,64), winedark=(50,12,24),
    gold=(208,156,128), goldlit=(243,211,190), golddark=(140,96,78),
    cloth=(43,34,48), clothlit=(62,50,68), clothdark=(27,20,31), trouser=(58,47,64), trouserdark=(39,31,44), mantle=(66,52,76), mantledark=(45,35,53),
    seal=(196,24,64), accent=(244,48,122), hot=(255,227,240),
    hair=(34,24,36), hairlit=(66,46,66),
    glove=(50,40,56), glovelit=(92,78,102), knuckle=(148,130,152), red=(150,108,92), plate=(58,50,68),
    haft=(44,32,46), haftlit=(74,56,74), blade=(60,44,64), bladelit=(92,70,96), thorn=(44,31,48),
    link=(104,101,124), linklit=(172,169,192), sole=(24,18,27))

IDLE = 'Pro Melee Axe Pack/standing idle'
CLIPS = {
    # The Ledger: squared up on two planted feet, the sickle low in front with its hook up, the chain wound on the left forearm and the weight hanging under that fist.
    'Idle': dict(source=IDLE, frames=breath(1,28), blade=[-20]*32, roll=1, loop=True, pendulum=True, calm=.22, fps=12, cancel=0,
                 weapon_yaw=6, stand=dict(front=26, back=24, reach=.955, flat=True), bend=dict(Spine=-3),
                 point=dict(RightArm=(-88,.94),RightForeArm=(-46,.94),LeftArm=(-45,.95),LeftForeArm=(52,.95))),
}
for name in TABLES:
    if Path(__file__).with_name(name+'.py').exists():
        CLIPS.update(importlib.import_module('characters.'+name).CLIPS)

CHARACTER = dict(
    id='Kasane',
    size=1.07*BODY,     # against Kage, who is 1.07: 1.4552
    canvas=1.8,         # the mantle, the horns and the sickle. A clip that casts the chain further asks for more with its own canvas (kasane_parts.py)
    rate=45,
    anchors=True,       # points for effects in every drawing (README). guard is the seal on the sickle's collar, scabbard the weight at the end of the chain
    game='kasane',
    sub_boss=True,      # asks for a Kneel
    out='kasane-render',
    dest='Roster/Kasane',
    manifest='kasane_anims.json',
    clips=CLIPS,
    dress=('characters.kasane_parts','KasaneCostume'),
    weapon=dict(model='sickle', hilt=(GUARD+1.7,0), tip=TIP, hold=(5.4,10.4), sling=dict(bone='Hips')),
    offhand=dict(model='weight', hilt=(0,0), tip=(0,0)),        # Off_Hilt is his left fist and Off_Tip the weight at the end of the chain, in every drawing
    portrait=(.085,-.004,.002),
    paint=PAINT,
    head=dict(face='face', helmet='helm', crest='crest', offset=(0,-1.0,-2.2)),
    limbs=dict(boot='boot', thigh=5.7, shin=3.9, hand='fist'),
    pads=dict(Hips=9.5, Spine1=9, Spine2=10.5, Head=8.5, HeadTop_End=5, RightLeg=7, LeftLeg=7, RightForeArm=4.6, LeftForeArm=5),
    lying=dict(Spine1=12, Spine2=14, Head=14.5, RightArm=8.5, LeftArm=8.5),     # flat on his back he lies on the mantle, the shoulder domes and the back of the helmet
)
