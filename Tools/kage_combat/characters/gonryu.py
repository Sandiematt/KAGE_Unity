"""Gonryu, the Gate Warden, first sub-boss of Act III: a guardian as broad as the gate he keeps, shut in behind its iron boards, with the gate's own bar in his hands.

His models, his costume code and the clip fields of the boards and the bar (fallen, slide, hands, left, right, spin, air) are in gonryu_parts.py: its first lines explain
them. This file holds his proportions, his paints and his two stances. His other clips come from the modules named in TABLES: a table later in the list wins.
"""
import importlib
from pathlib import Path
from characters import breath
from characters.gonryu_timing import TIMING

TABLES = ('gonryu_states', 'gonryu_shut', 'gonryu_broken')

BODY = 1.42                             # his body scale in the game
METRE = 172/(5.12*1.9/2.98*1.07)        # 49.24: a metre of the game's skeleton (raikon.py works it out)
STREET = METRE/BODY                     # 34.7: mm of his to a metre of the street
BUTT, TIP = -44., 84.                   # the bar behind and ahead of his right hand, mm: 3.7 m of the street, two men long
GRIP = (-17., 25.)                      # the part of it that is bound with cord

# Ochre #B8862B is his cloth, and nobody else's in the act but the sub-bosses' is yellow. All that lies over it is iron, a step above black, so that he is a dark mass
# with ochre in it before a pale yellow sky. Gold is for studs and edges alone.
PAINT = dict(
    seam=(6,4,4), white=(255,255,255), face=(26,21,20), skin=(44,35,31),
    cloth=(184,134,43), umber=(70,42,20),
    iron=(48,45,50), ironlit=(70,66,72), irondark=(28,26,30),
    gold=(218,160,58), goldlit=(250,212,128), golddark=(150,98,34),
    wood=(88,57,35), hair=(98,92,92), sole=(24,20,21),
    glove=(46,36,31), glovelit=(66,53,44))
# How deep and how bright each paint goes (RaikonCostume.brush).
DEPTH = dict(
    face=((8,5,5),(104,82,68)), skin=((8,5,5),(158,126,100)), glove=((6,4,4),(118,92,70)),
    cloth=((98,62,16),(236,190,96)), umber=((32,18,9),(120,78,40)),
    iron=((15,14,17),(108,103,110)), ironlit=((26,24,28),(158,150,154)), irondark=((8,7,9),(66,62,68)),
    gold=((112,70,20),(255,234,168)), golddark=((84,50,16),(214,160,74)), goldlit=((190,136,50),(255,246,206)),
    wood=((36,21,13),(152,108,68)), hair=((34,30,33),(186,178,170)), sole=((10,8,9),(58,50,50)))

IDLE = 'Pro Melee Axe Pack/standing idle'
STANCE = dict(front=24, back=23, reach=.97, flat=True)         # how he stands in The Shut Gate
# How he carries the bar in each stance: its angle, and the upper arm and forearm of his right and his left.
SHUT = dict(blade=3., arms=((-112,-22),(-62,-6)))
OPEN = dict(blade=166., arms=((-168,98),(-58,8)))


def held(way):
    right, left = way['arms']
    return dict(blade=[way['blade']]*32, point=dict(RightArm=(right[0],.94),RightForeArm=(right[1],.94),LeftArm=(left[0],.94),LeftForeArm=(left[1],.94)))


CLIPS = {
    # The Shut Gate: squared up on two planted feet, the bar level before him as it lay across the gate.
    'Idle': dict(source=IDLE, frames=breath(1,28), loop=True, pendulum=True, calm=.22, fps=12, cancel=0, stand=dict(STANCE), bend=dict(Spine=2), **held(SHUT)),
    # The Broken Gate: the bar over his near shoulder, one hand on it, the other ahead of him, his chest open.
    'Idle@broken': dict(source=IDLE, frames=breath(1,28), loop=True, pendulum=True, calm=.3, fps=12, cancel=0, stand=dict(front=28,back=25,reach=.965,flat=True), bend=dict(Spine=-3),
                        stance='broken', hands='right', behind=1., **held(OPEN)),
}
for name in TABLES:
    if Path(__file__).with_name(name+'.py').exists():
        CLIPS.update(importlib.import_module('characters.'+name).CLIPS)

CHARACTER = dict(
    id='Gonryu',
    size=1.07*BODY,     # against Kage, who is 1.07: 1.5194
    canvas=2.0,         # the bar
    rate=45,
    anchors=True,       # points for effects in every drawing (README). guard is where the bound part of the bar ends, scabbard its far end
    game='gonryu',
    sub_boss=True,      # asks for a Kneel
    out='gonryu-render',
    dest='Roster/Gonryu',
    manifest='gonryu_anims.json',
    clips=CLIPS,
    played=TIMING,
    dress=('characters.gonryu_parts','GonryuCostume'),
    weapon=dict(model='gate_bar', hilt=(GRIP[1],0), tip=(TIP,0), hold=(11,20)),
    portrait=(.085,-.004,.0),
    paint=PAINT,
    head=dict(face='face', offset=(0,-1.0,-1.4)),
    limbs=dict(boot='boot', thigh=8.4, shin=4.7, sleeve=5.6, forearm=4.7, hand='fist'),
    pads=dict(Hips=11, Spine1=11, Spine2=13, Head=9, HeadTop_End=5, RightLeg=8, LeftLeg=8, RightForeArm=6, LeftForeArm=6),
    lying=dict(Spine1=12, Spine2=14, Head=10),
)
